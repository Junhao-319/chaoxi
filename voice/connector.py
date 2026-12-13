import hmac
import io
import json
import os
from pathlib import Path
import shutil
import subprocess
from threading import Lock, Thread
import tkinter as tk
from urllib.request import Request, urlopen
import uuid
import wave
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer

ROOT = Path(r'E:\qianxia_voice\breeze_tts')
BIN = ROOT / 'bin/breeze-tts-2-v0.1.7-windows-x64-vulkan'
VOICE = 'xiaoyuwan_r03_v2'
BREEZE = 'http://127.0.0.1:8137'
PORT = 18769
SYNTHESIS = Lock()


def voice_ready():
    with urlopen(f'{BREEZE}/v1/voices/{VOICE}', timeout=2) as response:
        return response.status == 200


def speak(text, mood='natural', stream=None):
    boundary = uuid.uuid4().hex
    hz = 24000
    fields = {'text': text, 'voice_id': VOICE, 'cfg_scale': '2.0',
              'temperature': '0.64', 'seed': '3001',
              'instruction': '年轻女性，自然日常口语，贴麦干声，语气随句意轻微变化。'}
    if mood == 'soft':
        fields['instruction'] = '年轻女性，贴麦轻声说话，语速稍缓，句间自然停顿，干声。'
    elif mood == 'shy':
        fields['instruction'] = '年轻女性，像被逗笑后有点不好意思，声音放轻，短暂停顿，尾音自然收住，贴麦干声。'
    elif mood == 'playful':
        fields['instruction'] = '年轻女性，亲近熟人间的玩笑，忍着笑，重音轻巧，不夸张，贴麦干声。'
    elif mood == 'bright':
        fields['instruction'] = '年轻女性，日常聊天，带着笑意，语速轻快，贴麦干声。'
    body = ''.join(f'--{boundary}\r\nContent-Disposition: form-data; name="{key}"\r\n\r\n{value}\r\n'
                   for key, value in fields.items()) + f'--{boundary}--\r\n'
    req = Request(BREEZE + '/v1/audio/speech', body.encode(),
                  {'Content-Type': f'multipart/form-data; boundary={boundary}'})
    with SYNTHESIS, urlopen(req, timeout=45) as response:
        hz = int(response.headers.get('X-Sample-Rate') or hz)
        head = response.read(4096)
        if head and stream and not head.startswith(b'RIFF') and 8000 <= hz <= 96000:
            size = 0
            while head:
                size += len(head)
                if size>4_000_000:
                    raise ValueError('音频超过上限')
                stream(hz,head)
                head = response.read(4096)
            return None
        pcm = head + response.read(4_000_001-len(head))
    if not pcm or len(pcm) > 4_000_000:
        raise ValueError('音频不可用')
    if pcm.startswith(b'RIFF'):
        return pcm
    out = io.BytesIO()
    with wave.open(out, 'wb') as f:
        f.setparams((1, 2, hz, 0, 'NONE', 'NONE'))
        f.writeframes(pcm)
    return out.getvalue()


class Gateway(BaseHTTPRequestHandler):
    def log_message(self, *_):
        pass

    def respond(self, status, data, kind):
        self.send_response(status)
        self.send_header('Content-Type', kind)
        self.send_header('Content-Length', str(len(data)))
        self.end_headers()
        self.wfile.write(data)

    def authorized(self):
        return hmac.compare_digest(self.headers.get('Authorization', ''), 'Bearer ' + self.server.token)

    def do_GET(self):
        if self.path != '/health' or not self.authorized():
            self.send_error(404)
            return
        try:
            ready = voice_ready()
        except Exception:
            ready = False
        self.respond(200 if ready else 503, json.dumps({'ok': ready, 'voice': VOICE}).encode(), 'application/json')

    def do_POST(self):
        if self.path != '/speak' or not self.authorized():
            self.send_error(404)
            return
        try:
            length = int(self.headers.get('Content-Length', '0'))
            if not 0 < length <= 2048:
                raise ValueError()
            payload = json.loads(self.rfile.read(length))
            text = payload['text'].strip()
            if not 0 < len(text) <= 180:
                raise ValueError()
        except (ValueError, TypeError, KeyError, AttributeError):
            self.send_error(400)
            return
        started=False
        def forward(rate,chunk):
            nonlocal started
            if not started:
                self.send_response(200)
                self.send_header('Content-Type','application/octet-stream')
                self.send_header('X-Tide-PCM',str(rate))
                self.send_header('Cache-Control','no-store')
                self.send_header('Connection','close')
                self.end_headers()
                self.close_connection=started=True
            self.wfile.write(chunk)
            self.wfile.flush()
        try:
            stream=forward if self.headers.get('X-Tide-Stream')=='pcm16' else None
            clip = speak(text,payload.get('mood'),stream)
            if clip is not None:self.respond(200, clip, 'audio/wav')
        except Exception:
            if not started:self.send_error(502)
            self.close_connection=True


def main():
    root = tk.Tk()
    root.title('小鱼丸语音连接器')
    root.geometry('440x174')
    root.resizable(False, False)
    status = tk.StringVar(value='正在检查 BreezeTTS2…')
    tk.Label(root, text='小鱼丸 · BreezeTTS2', font=('Microsoft YaHei UI', 15)).pack(pady=(16, 3))
    tk.Label(root, textvariable=status, wraplength=410, font=('Microsoft YaHei UI', 10)).pack(pady=5)
    tk.Label(root, text='使用语音时请保持窗口开启', font=('Microsoft YaHei UI', 9)).pack(pady=3)
    state = {}
    hidden = subprocess.CREATE_NO_WINDOW
    key = Path(os.environ['CHAOXI_CONNECTOR']).with_name('breeze-link.key')

    def check(attempt=0):
        try:
            ready = voice_ready()
        except Exception:
            ready = False
        if not ready:
            if attempt < 85:
                root.after(1000, lambda: check(attempt + 1))
            else:
                status.set('未能加载 r03_v2，请检查 Breeze 服务或音色文件。')
            return
        try:
            state['gateway'] = server = ThreadingHTTPServer(('127.0.0.1', PORT), Gateway)
            server.token = key.read_text(encoding='ascii').strip()
            if len(server.token) < 32:
                raise ValueError('连接密钥无效')
            Thread(target=server.serve_forever, daemon=True).start()
            connect()
        except Exception as exc:
            status.set(f'无法启动连接器：{exc}')

    def connect():
        if state.get('closed'):
            return
        status.set('正在连接 AstrBot…')
        try:
            state['ssh'] = subprocess.Popen([
                shutil.which('ssh') or 'ssh', '-N', '-T', '-o', 'BatchMode=yes',
                '-o', 'StrictHostKeyChecking=yes', '-o', 'ExitOnForwardFailure=yes',
                '-o', 'ConnectTimeout=8', '-o', 'ServerAliveInterval=10', '-o', 'ServerAliveCountMax=2',
                '-i', str(Path.home() / '.ssh/astrbot_repair_42a0e905'),
                '-R', f'172.17.0.1:{PORT}:127.0.0.1:{PORT}', 'root@47.117.79.159',
            ], creationflags=hidden, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
            root.after(2500, watch)
        except OSError as exc:
            status.set(f'启动 SSH 失败：{exc}')

    def watch():
        if state['ssh'].poll() is None:
            status.set('连接已启动 · 音色 r03_v2')
            root.after(3000, watch)
        else:
            status.set('隧道已断开，正在重连…')
            root.after(5000, connect)

    def close():
        state['closed'] = True
        for name in ('ssh', 'breeze'):
            child = state.get(name)
            if child and child.poll() is None:
                child.terminate()
        root.destroy()

    def startup():
        try:
            ready = voice_ready()
        except Exception:
            ready = False
        if not ready:
            try:
                urlopen(BREEZE, timeout=1).close()
            except Exception:
                state['breeze'] = subprocess.Popen([
                    str(BIN / 'breeze-server.exe'), str(ROOT / 'models/breeze-tts-2-q8_0.gguf'),
                    '--host', '127.0.0.1', '--port', '8137', '--webui',
                ], cwd=BIN, creationflags=hidden, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
        check()

    root.protocol('WM_DELETE_WINDOW', close)
    try:
        if not key.is_file():
            raise FileNotFoundError('找不到同目录的 breeze-link.key')
        root.after(100, startup)
    except Exception as exc:
        status.set(str(exc))
    root.mainloop()


if __name__ == '__main__':
    main()

