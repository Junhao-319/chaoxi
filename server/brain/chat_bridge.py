#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""chat_bridge.py —— 让「潮汐」直接跟小鱼丸说话，不经过 QQ。

走 AstrBot 自己的 webchat 通道（dashboard /api/chat/send，SSE），
所以人设、衣柜、情绪层、记忆这些插件钩子全都照旧生效。

能力：
  * 文字收发；流式事件拼成有序 parts（文字段 + 图片段）
  * 她发的图/表情包按 attachment_id 反代成 /api/chat/img
  * 他发的图：先传到 AstrBot 附件库，再作为 message part 一起发
  * 历史落 sqlite（chat.db），三个客户端共用一段对话

零依赖，只用标准库。
"""
import base64
import hashlib
import hmac
import json
import os
import re
import sqlite3
import threading
import time
import urllib.error
import urllib.parse
import urllib.request
from tide_stage import StageTurn, recall
import tide_memory
from pathlib import Path

CFG = os.environ.get('ASTRBOT_CFG', '/opt/astrbot/data/cmd_config.json')
BASE = os.environ.get('ASTRBOT_BASE', 'http://127.0.0.1:6185')
STATE = os.environ.get('CHAT_STATE', '/opt/fishbook/chat_state.json')
DB = os.environ.get('CHAT_DB', '/opt/fishbook/chat.db')
USER = os.environ.get('ASTRBOT_USER', 'yujirrrr')
PLATFORM = os.environ.get('CHAT_PLATFORM', 'webchat')

_MARK = re.compile(r'\[(IMAGE|RECORD|FILE|VIDEO)\]')
_TOOLJSON = re.compile(r'\{"id":\s*"call_[^"]*"[^{}]*\}(?:\s*\{[^{}]*\})*')
_LOCK = threading.Lock()
_TOK = {'v': '', 'ts': 0.0}


# ---------------------------------------------------------------- 基础
def _b64(b):
    return base64.urlsafe_b64encode(b).rstrip(b'=')


def token():
    now = time.time()
    if _TOK['v'] and now - _TOK['ts'] < 300:
        return _TOK['v']
    cfg = json.load(open(CFG, encoding='utf-8'))
    sec = cfg['dashboard']['jwt_secret'].encode()
    h = _b64(json.dumps({'alg': 'HS256', 'typ': 'JWT'},
                        separators=(',', ':')).encode())
    p = _b64(json.dumps({'username': USER, 'exp': int(now) + 86400 * 365},
                        separators=(',', ':')).encode())
    sig = _b64(hmac.new(sec, h + b'.' + p, hashlib.sha256).digest())
    _TOK['v'] = (h + b'.' + p + b'.' + sig).decode()
    _TOK['ts'] = now
    return _TOK['v']


def _req(path, data=None, timeout=180, raw=False, ctype=None):
    r = urllib.request.Request(BASE + path, data=data)
    t = token()
    r.add_header('Cookie', 'astrbot_token=' + t)
    r.add_header('Authorization', 'Bearer ' + t)
    if data is not None:
        r.add_header('Content-Type', ctype or 'application/json')
    return urllib.request.urlopen(r, timeout=timeout)


# ---------------------------------------------------------------- 历史库
def init_db():
    c = sqlite3.connect(DB, timeout=10)
    try:
        c.execute('''create table if not exists msg(
            id integer primary key autoincrement,
            ts real not null,
            who text not null,
            parts text not null)''')
        c.execute('create index if not exists idx_msg_ts on msg(ts)')
        c.commit()
    finally:
        c.close()


def save(who, parts):
    try:
        init_db()
        c = sqlite3.connect(DB, timeout=10)
        try:
            c.execute('insert into msg(ts,who,parts) values(?,?,?)',
                      (time.time(), who, json.dumps(parts, ensure_ascii=False)))
            c.commit()
        finally:
            c.close()
    except Exception:
        pass


def history(n=120, before=None, after=None):
    init_db()
    c = sqlite3.connect(DB, timeout=10)
    c.row_factory = sqlite3.Row
    try:
        if after:
            rows = c.execute('select id,ts,who,parts from msg where id>? '
                             'order by id asc limit ?',
                             (int(after), int(n))).fetchall()
        elif before:
            rows = c.execute('select id,ts,who,parts from msg where id<? '
                             'order by id desc limit ?',
                             (int(before), int(n))).fetchall()
        else:
            rows = c.execute('select id,ts,who,parts from msg '
                             'order by id desc limit ?', (int(n),)).fetchall()
    finally:
        c.close()
    out = []
    for r in reversed(rows):
        try:
            parts = json.loads(r['parts'])
        except Exception:
            parts = []
        out.append({'id': r['id'], 'ts': r['ts'], 'who': r['who'],
                    'parts': parts})
    return out


# ---------------------------------------------------------------- 会话
def _load():
    try:
        return json.load(open(STATE, encoding='utf-8'))
    except Exception:
        return {}


def _save(d):
    try:
        tmp = STATE + '.tmp'
        with open(tmp, 'w', encoding='utf-8') as f:
            json.dump(d, f, ensure_ascii=False)
        os.replace(tmp, STATE)
    except Exception:
        pass


def new_session():
    s = json.load(_req('/api/chat/new_session?platform_id=' + PLATFORM))
    data = s.get('data') if isinstance(s, dict) else None
    sid = None
    if isinstance(data, dict):
        sid = data.get('session_id') or data.get('id')
    if not sid and isinstance(s, dict):
        sid = s.get('session_id')
    return sid


def _clean(txt):
    t = _TOOLJSON.sub('', str(txt or ''))
    t = _MARK.sub('', t)
    t = re.sub(r'\n{3,}', '\n\n', t)
    return t.strip()


# ---------------------------------------------------------------- 上传
def upload(name, blob, ctype='image/png'):
    """把一张图塞进 AstrBot 附件库，返回 {id, type}。"""
    name = re.sub(r'[^\w.\-]', '_', str(name or 'upload.png'))[:80] or 'upload.png'
    boundary = '----fishbook%d' % int(time.time() * 1000)
    head = ('--%s\r\nContent-Disposition: form-data; name="file"; '
            'filename="%s"\r\nContent-Type: %s\r\n\r\n'
            % (boundary, name, ctype)).encode('utf-8')
    tail = ('\r\n--%s--\r\n' % boundary).encode('utf-8')
    body = head + blob + tail
    try:
        r = _req('/api/v1/files', body, timeout=120,
                 ctype='multipart/form-data; boundary=' + boundary)
        d = json.load(r)
    except urllib.error.HTTPError as e:
        try:
            return {'ok': False, 'error': e.read()[:200].decode('utf-8', 'replace')}
        except Exception:
            return {'ok': False, 'error': 'HTTP %s' % e.code}
    except Exception as e:
        return {'ok': False, 'error': _err_cn(e)}
    data = (d or {}).get('data') or {}
    aid = data.get('attachment_id')
    if not aid:
        return {'ok': False, 'error': 'no attachment_id: %s' % str(d)[:160]}
    try:
        note_image(aid, blob)
    except Exception:
        pass
    return {'ok': True, 'id': aid, 'type': data.get('type') or 'image',
            'name': data.get('filename') or name,
            'desc': image_note(aid)}


# ---------------------------------------------------------------- 收发
def send(text, sid, media=None):
    """发一句（可带附件），读 SSE，返回 (parts, session_id, error)。"""
    media = media or []
    # 带图时走能看图的模型，纯文字走听话的那个
    _prov = (os.environ.get('CHAT_PROVIDER_MEDIA', 'deepseek/deepseek-flash')
             if media else os.environ.get('CHAT_PROVIDER', 'deepseek/deepseek-flash'))
    if media:
        msg = []
        if text:
            msg.append({'type': 'plain', 'text': text})
        for m in media:
            msg.append({'type': m.get('type') or 'image',
                        'attachment_id': m.get('id')})
        payload = {'message': msg, 'session_id': sid, 'enable_streaming': True,
                   'selected_provider': _prov}
    else:
        payload = {'message': text, 'session_id': sid, 'enable_streaming': True,
                   'selected_provider': _prov}
    try:
        resp = _req_json('/api/chat/send', payload)
    except urllib.error.HTTPError as e:
        try:
            body = e.read()[:300].decode('utf-8', 'replace')
        except Exception:
            body = ''
        return [], sid, 'HTTP %s %s' % (e.code, body)
    except Exception as e:
        return [], sid, _err_cn(e)

    parts = []
    buf = []
    complete_text = ''
    new_sid = sid
    err = ''

    def flush():
        t = _clean(''.join(buf))
        del buf[:]
        if t:
            parts.append({'t': 'text', 'v': t})

    for raw in resp:
        line = raw.decode('utf-8', 'replace').strip()
        if not line.startswith('data:'):
            continue
        blob = line[5:].strip()
        if not blob or blob == '[DONE]':
            continue
        try:
            ev = json.loads(blob)
        except Exception:
            continue
        t = ev.get('type')
        d = ev.get('data')
        ct = str(ev.get('chain_type') or '')
        if t == 'plain':
            if ct in ('tool_call', 'tool_call_result'):
                continue
            buf.append(str(d or ''))
        elif t == 'attachment_saved':
            ids = d or {}
            if ids.get('id'):
                flush()
                parts.append({'t': 'img', 'id': str(ids.get('id')),
                              'kind': str(ids.get('type') or 'image')})
        elif t == 'complete':
            complete_text = str(d or '')
        elif t == 'error':
            err = str(d or ev)[:200]
        for k in ('session_id', 'session'):
            if isinstance(ev, dict) and ev.get(k):
                new_sid = ev[k]
    flush()

    if not parts and complete_text:
        c = _clean(complete_text)
        if c:
            parts = [{'t': 'text', 'v': c}]
    return parts, new_sid, err


def _req_json(path, payload, timeout=180):
    return _req(path, json.dumps(payload).encode(), timeout=timeout)


def _plain(parts):
    return '\n'.join(p.get('v', '') for p in parts if p.get('t') == 'text')


ACTIVITIES={'work':'办公或编程','game':'游戏','art':'绘图或建模','music':'音乐','video':'视频','read':'阅读'}
_activity=('',0)
_topic_lock=threading.Lock()
_last_topic_attempt=0

def _topic_greeting():
    global _last_topic_attempt
    if not _topic_lock.acquire(False):return
    try:
        now=time.time()
        if now-_last_topic_attempt<1200 or not activity_hint():return
        _last_topic_attempt=now
        proactive(activity=True)
    finally:
        _topic_lock.release()

def note_activity(category):
    global _activity
    if not isinstance(category,str) or (category and category not in ACTIVITIES):return False
    _activity=(category,time.time())
    if category:threading.Thread(target=_topic_greeting,daemon=True).start()
    return True

def activity_hint():
    kind,at=_activity
    if kind not in ACTIVITIES or not 0<=time.time()-at<900:return ''
    return ('他最近打开过'+ACTIVITIES[kind]+'类应用，仅知道类别。可以自然聊一点相关的事，'
            '不猜具体内容、进度或输赢，不说看见了屏幕。不打断正忙的他。')

def accessory_hint(moment,text):
    picked=moment.get('pickedItem') if isinstance(moment,dict) else None
    if not isinstance(picked,dict) or not re.search('刚才|刚刚|这个|那个|这件|那件|这套|那套|道具|衣柜|挑的|选的|害羞|换上|穿上|喜欢吗|好看吗|试试|你敢|你怕',text):return ''
    ident=picked.get('id')
    if not isinstance(ident,str) or not re.fullmatch('[lm][0-9]{2,3}',ident):return ''
    slot='him' if ident.startswith('m') else 'lingerie'
    try:
        with open(os.environ.get('FISHBOOK_ITEMS','/opt/fishbook/wardrobe_items.json'),encoding='utf-8') as f:data=json.load(f)
        item=next(x for x in data.get('items',data).get(slot,[]) if x.get('id')==ident)
    except (OSError,ValueError,StopIteration,TypeError,AttributeError):return ''
    status='刚才只预览过'
    if slot=='lingerie' and picked.get('saved') is True:status='刚在搭配里保存了'
    return ('[衣柜近况]'+status+str(item.get('name',''))[:30]+('，是给他的' if slot=='him' else '，是给你的')+
            '。选择不代表同意或已经使用。只在问起时接梗，别把预览说成事实。')

_DAILY_ACTIONS={
    'swing':'你们一起荡秋千','tree':'你们在花树下看落花','petal':'一起接住了一片花瓣',
    'lamp':'你们摆弄过庭院灯','water':'一起给花圃浇水','bloom':'一起看到花圃的花开了',
    'sip':'他给你倒水','pet':'他揉了揉你的头发','feed':'他分了吃的给你',
    'play':'你们玩过猜拳','look':'你们一起选好过一套搭配'
}

def daily_hint(moment,text):
    if not isinstance(moment,dict) or tide_memory.SENSITIVE.search(text):return ''
    event,at=moment.get('dayEvent'),moment.get('at')
    if not isinstance(event,str) or event not in _DAILY_ACTIONS or type(at) not in (int,float):return ''
    now=time.time()
    if not 1_000_000_000_000<=at<=(now+300)*1000:return ''
    ago=(tide_memory.day(now)-tide_memory.day(at/1000)).days
    if ago<0:return ''
    when=['今天','昨天','前天'][ago] if ago<3 else str(ago)+'天前'
    return '[日常小事]'+when+_DAILY_ACTIONS[event]+'。仅在话题吻合时顺口提一句，不补编细节或原话。'

def moment_line(moment,text):
    if tide_memory.STOP.search(text):
        return ''
    sea=tide_memory.seaside(moment,time.time()) or recall(moment)
    v=moment.get('vitals') if isinstance(moment,dict) else None
    if re.search('难受|不舒服|心烦|别闹|不要|不想|正事|开会|生气|伤心|焦虑|认真|别撩|累了',text):return sea
    sea=' '.join(filter(None,[sea,accessory_hint(moment,text),daily_hint(moment,text) if not sea else ""]))
    if not isinstance(v,dict):return sea
    def pct(x):
        return x if type(x) in (float,int) and 0<=x<=100 else 0
    heat,desire=pct(v.get('heat')),pct(v.get('desire'))
    drive=max(heat,(desire-65)*1.1)
    note='日常自在，不主动调情' if drive<15 else '更想亲近，语气软一点' if drive<35 else '容易心动，顺着两人的玩笑轻轻回撩，被反逗会害羞'
    if desire>=85:note+='，比平常更想黏他'
    lac=v.get('lactation')
    if isinstance(lac,dict) and max(pct(lac.get('left')),pct(lac.get('right')))>=80:
        note+='，胸口有些胀，身体话题才提'
    if drive>=35:
        note+='。只有和他私聊且气氛合适，偶尔开一点双关玩笑。他喜欢脚和丝袜，真实穿搭吻合时很偶尔逗他一下，近期提过就换话题'
    return ' '.join(filter(None,[sea,'[此刻底色]'+note+'。只影响语气，尊重当下话题和意愿，不报数值。']))


def record_bay(mine,moment,text):
    if mine and not tide_memory.STOP.search(text):
        item=tide_memory.clean(moment,time.time())
        if item:
            mine[0]['bay']=item


def compose_turn(text, media_hint, *facts):
    import dialogue
    try:
        rows = history(5000 if tide_memory.RECALL.search(text) else 64)
    except (OSError, sqlite3.Error):
        rows = []
    now = time.time()
    guide = dialogue.guide(text, rows[-12:], now)
    # Don't let an unrelated future plan compete with the current topic.
    if not re.search(r'你.*(?:干嘛|做|忙|打算|安排|哪|课|吃|计划|今天|明天|怎么过)|说说你|今天.*(?:课|安排)|下课',text):
        facts=tuple(x for x in facts if not (x or '').startswith(('[这段时间的安排]', '[今日计划','[原定休息]')))
    try:
        has_memory = any(isinstance(x,str) and x.startswith(('[共同经历]', '[海边回忆]')) for x in facts)
        extra = tide_memory.context(text, rows, now, has_memory)
        if extra:
            guide += ' ' + extra
        import life_panel
        night=tide_memory.overnight(life_panel.DB,now,text)
        if night:
            guide += ' ' + night
    except (TypeError, ValueError, KeyError, OverflowError, ImportError):
        pass
    focus=dialogue.delivery(text,rows)
    if has_memory and re.search('什么|记得|送我|许愿|愿望|上次|之前|哪',text):
        focus+=' [回忆问答] 仅复述海边记录里能核实的那一个事实。只有物品名就只答物品名，物主、大小、对方的感想和原话都需另有依据。没有分享的愿望只有他自己知道。'
    state = '；'.join(x for x in (*facts, guide,focus) if x).replace('<', '＜').replace('>', '＞')
    return '\n\n'.join(x for x in (text, media_hint, '<chaoxi_turn_state>'+state+'</chaoxi_turn_state>') if x)


def ask(text, media=None, moment=None):
    """对外入口：自动续会话，出错重建一次；成功时落库。"""
    text = str(text or '').strip()
    media = media or []
    if not text and not media:
        return {'ok': False, 'error': 'empty'}
    _mark_incoming()
    with _LOCK:
        st = _load()
        sid = st.get('session_id') or ''
        if not sid:
            try:
                sid = new_session()
            except Exception as e:
                return {'ok': False, 'error': _err_cn(e)}
            st['session_id'] = sid
            st['created'] = time.time()
            _save(st)

        _ctx = ''
        try:
            _ctx = outfit_line()
        except Exception:
            _ctx = ''
        _media_hint = ''
        if media:
            _bits = []
            for _i, _m in enumerate(media, 1):
                _d = ''
                try:
                    _d = image_note(_m.get('id'))
                except Exception:
                    _d = ''
                _bits.append('第%d张%s' % (_i, '：' + _d if _d else ''))
            _media_hint = ('（他刚发来 %d 张图。' % len(media) +
                           '；'.join(_bits) +
                           '。你看不到画面细节，只能按这些线索说话——'
                           '别猜具体内容，也别否认他发了图。）')
        _state = ''
        try:
            snapshot = _body_now()
            _state = body_line(snapshot)
        except Exception:
            _state = ''
        _day = ''
        try:
            _day = day_line()
        except Exception:
            _day = ''
        _scene = ''
        try:
            _scene = scene_line(snapshot)
        except Exception:
            _scene = ''
        _tone = ''
        try:
            _tone = slot_tone()
        except Exception:
            _tone = ''
        _cap = ''
        try:
            if not _draw_ok():
                _cap = '[你现在画不了图] 画图的机器没连上，他让你画就直接说现在画不了，别答应。'
        except Exception:
            _cap = ''
        stage = StageTurn()
        _send_text = stage.envelope(compose_turn(text, _media_hint, _ctx, _state, _day, _scene, _tone, _cap, moment_line(moment,text)))

        parts, sid2, err = send(_send_text, sid, media)
        if not parts:
            # 空回复（刚重启、会话失效、模型只吐了工具调用）→ 换新会话重试一次
            try:
                sid2 = new_session()
                st['session_id'] = sid2
                _save(st)
                parts, sid2, err2 = send(_send_text, sid2, media)
                err = err2 or err
            except Exception as e:
                return {'ok': False, 'error': _err_cn(e)}
        if not parts:
            return {'ok': False,
                    'error': err or '她这次没说出话来，再说一遍试试'}

        if sid2 and sid2 != st.get('session_id'):
            st['session_id'] = sid2
        st['last'] = time.time()
        _save(st)

        mine = []
        if text:
            mine.append({'t': 'text', 'v': text})
        for m in media:
            if m.get('id'):
                mine.append({'t': 'img', 'id': m['id'],
                             'kind': m.get('type') or 'image'})
        _face = stage.finish(parts)
        if not parts:
            return {'ok':False,'error':'empty reply'}
        parts = _apply_two(parts)
        _prov = (os.environ.get('CHAT_PROVIDER_MEDIA', 'deepseek/deepseek-flash')
                 if media else os.environ.get('CHAT_PROVIDER', 'deepseek/deepseek-flash'))
        record_bay(mine,moment,text)
        save('me', mine)
        save('her', parts)
        try:
            prune_msgs(int(os.environ.get('CHAT_KEEP', '5000')))
        except Exception:
            pass
        return {'ok': True, 'parts': parts, 'reply': _plain(parts), 'provider': _prov,
                'face': _face,
                'session_id': st.get('session_id')}


def reset():
    with _LOCK:
        try:
            sid = new_session()
        except Exception as e:
            return {'ok': False, 'error': _err_cn(e)}
        _save({'session_id': sid, 'created': time.time()})
        try:
            init_db()
            c = sqlite3.connect(DB, timeout=10)
            c.execute('delete from msg')
            c.commit()
            c.close()
        except Exception:
            pass
        return {'ok': True, 'session_id': sid}


# ---------------------------------------------------------------- 附件
def _orig_cache_path(aid):
    import os
    safe = re.sub(r'[^\w\-]', '', str(aid))[:48]
    return os.path.join(CACHE_DIR, 'orig_' + safe)


def fetch_attachment(aid):
    """返回 (bytes, content_type)。原图也落盘，换宽度时不再重复下载。"""
    _p = _orig_cache_path(aid)
    _ctp = _p + '.ct'
    try:
        import os
        if os.path.exists(_p) and os.path.getsize(_p) > 0:
            with open(_p, 'rb') as f:
                _data = f.read()
            _ct = 'image/jpeg'
            if os.path.exists(_ctp):
                _ct = open(_ctp, encoding='utf-8').read().strip() or _ct
            return _data, _ct
    except Exception:
        pass
    aid = urllib.parse.quote(str(aid))
    for path in ('/api/v1/files/%s/content' % aid,
                 '/api/files/%s/content' % aid,
                 '/api/chat/get_attachment?attachment_id=%s' % aid):
        try:
            r = _req(path, timeout=30)
            data = r.read()
            ct = r.headers.get('Content-Type') or 'application/octet-stream'
            if data:
                try:
                    import os
                    os.makedirs(os.path.dirname(_p), exist_ok=True)
                    with open(_p, 'wb') as f:
                        f.write(data)
                    with open(_ctp, 'w', encoding='utf-8') as f:
                        f.write(ct)
                except Exception:
                    pass
                return data, ct
        except Exception:
            continue
    return None, None


if __name__ == '__main__':
    import sys
    print(json.dumps(ask(' '.join(sys.argv[1:]) or '在吗'),
                     ensure_ascii=False)[:800])


# ---------------------------------------------------------------- 缩略图
CACHE_DIR = '/opt/fishbook/cache/img'


def fetch_attachment_sized(aid, w=0):
    """取附件；w>0 时按宽度缩放并落盘缓存（表情包动辄 3MB，手机上遭不住）。"""
    data, ct = fetch_attachment(aid)
    if not data or not w:
        return data, ct
    try:
        w = max(64, min(int(w), 1600))
    except Exception:
        return data, ct
    if 'gif' in str(ct).lower():
        return data, ct
    try:
        import os
        safe = re.sub(r'[^\w\-]', '', str(aid))[:40]
        key = '%s_%d.webp' % (safe, w)
        path = os.path.join(CACHE_DIR, key)
        if os.path.exists(path) and os.path.getsize(path) > 0:
            with open(path, 'rb') as f:
                return f.read(), 'image/webp'
        from PIL import Image
        import io as _io
        im = Image.open(_io.BytesIO(data))
        im = im.convert('RGBA') if im.mode in ('RGBA', 'LA', 'P') else im.convert('RGB')
        if im.width > w:
            im = im.resize((w, max(1, round(im.height * w / im.width))),
                           Image.LANCZOS)
        buf = _io.BytesIO()
        im.save(buf, 'WEBP', quality=82, method=4)
        out = buf.getvalue()
        try:
            os.makedirs(CACHE_DIR, exist_ok=True)
            tmp = path + '.tmp'
            with open(tmp, 'wb') as f:
                f.write(out)
            os.replace(tmp, path)
        except Exception:
            pass
        return out, 'image/webp'
    except Exception:
        return data, ct


# ---------------------------------------------------------------- 语音
TTS_CACHE = '/opt/fishbook/cache/tts'
TTS_VOICE = os.environ.get('TTS_VOICE', 'zh-CN-XiaoyiNeural')
TTS_VOICES = ['zh-CN-XiaoyiNeural', 'zh-CN-XiaoxiaoNeural', 'zh-CN-XiaoxuanNeural']
TTS_VOICE_CN = {'zh-CN-XiaoyiNeural': '小忆',
                'zh-CN-XiaoxiaoNeural': '晓晓',
                'zh-CN-XiaoxuanNeural': '晓萱'}
TTS_RATE = os.environ.get('TTS_RATE', '+4%')


def tts(text, voice=None, rate=None):
    """把一句话合成 mp3；同文本走缓存。返回 (bytes, content_type)。"""
    text = re.sub(r'\[.*?\]', '', str(text or '')).strip()
    if not text:
        return None, None
    if not voice:
        try:
            voice = cfg_get().get('tts_voice') or TTS_VOICE
        except Exception:
            voice = TTS_VOICE
    if not rate:
        try:
            rate = cfg_get().get('tts_rate') or TTS_RATE
        except Exception:
            rate = TTS_RATE
    rate = rate or TTS_RATE
    key = hashlib.sha1(('%s|%s|%s' % (voice, rate, text)).encode('utf-8')).hexdigest()
    path = os.path.join(TTS_CACHE, key + '.mp3')
    try:
        if os.path.exists(path) and os.path.getsize(path) > 0:
            with open(path, 'rb') as f:
                return f.read(), 'audio/mpeg'
    except Exception:
        pass
    try:
        import asyncio
        _cfg = {}
        try:
            _cfg = cfg_get() or {}
        except Exception:
            _cfg = {}
        if (_cfg.get('tts_backend') or 'edge') == 'luoxi':
            got = _tts_luoxi(text, _cfg, cache_path)
            if got:
                return got
        import edge_tts
    except Exception:
        return None, None

    async def _go(tmp):
        c = edge_tts.Communicate(text[:320], voice, rate=rate)
        await c.save(tmp)

    try:
        os.makedirs(TTS_CACHE, exist_ok=True)
        tmp = path + '.tmp'
        asyncio.run(_go(tmp))
        os.replace(tmp, path)
        _prune_tts()
        with open(path, 'rb') as f:
            return f.read(), 'audio/mpeg'
    except Exception:
        return None, None


# ---------------------------------------------------------------- 搜索 / 导出
def search(q, n=60):
    q = str(q or '').strip()
    if not q:
        return []
    init_db()
    c = sqlite3.connect(DB, timeout=10)
    c.row_factory = sqlite3.Row
    try:
        rows = c.execute(
            "select id,ts,who,parts from msg where parts like ? "
            "order by id desc limit ?", ('%' + q + '%', int(n))).fetchall()
    finally:
        c.close()
    out = []
    for r in rows:
        try:
            parts = json.loads(r['parts'])
        except Exception:
            parts = []
        item = {'id': r['id'], 'ts': r['ts'], 'who': r['who'], 'parts': parts}
        ctx = _neighbors(r['id'])
        if ctx:
            item.update(ctx)
        out.append(item)
    return out



def export_text(limit=3000):
    init_db()
    c = sqlite3.connect(DB, timeout=10)
    c.row_factory = sqlite3.Row
    try:
        rows = c.execute('select ts,who,parts from msg order by id asc limit ?',
                         (int(limit),)).fetchall()
    finally:
        c.close()
    lines = []
    for r in rows:
        try:
            parts = json.loads(r['parts'])
        except Exception:
            parts = []
        body = []
        for p in parts:
            if p.get('t') == 'text' and p.get('v'):
                body.append(p['v'])
            elif p.get('t') == 'img':
                body.append('[图片]')
        t = time.strftime('%Y-%m-%d %H:%M', time.localtime(r['ts']))
        who = '我' if r['who'] == 'me' else '小鱼丸'
        lines.append('%s  %s：%s' % (t, who, ' '.join(body)))
    return '\n'.join(lines)


def drop(mid):
    try:
        init_db()
        c = sqlite3.connect(DB, timeout=10)
        n = c.execute('delete from msg where id=?', (int(mid),)).rowcount
        c.commit()
        c.close()
        return {'ok': True, 'removed': n}
    except Exception as e:
        return {'ok': False, 'error': _err_cn(e)}


# ---------------------------------------------------------------- 她主动说话
SENTINEL = ('。', '.', '…', '', '不想', '不说话')


def _send_hidden(text, sid):
    """发一句「只给她看」的提示，不写进她的对话历史（_skip_user_history）。"""
    payload = {'message': text, 'session_id': sid,
               'enable_streaming': True, '_skip_user_history': True,
               'selected_provider': 'deepseek/deepseek-flash'}
    try:
        resp = _req_json('/api/chat/send', payload)
    except Exception as e:
        return '', _err_cn(e)
    out = []
    for raw in resp:
        line = raw.decode('utf-8', 'replace').strip()
        if not line.startswith('data:'):
            continue
        blob = line[5:].strip()
        if not blob or blob == '[DONE]':
            continue
        try:
            ev = json.loads(blob)
        except Exception:
            continue
        if str(ev.get('chain_type') or '') in ('tool_call', 'tool_call_result'):
            continue
        if ev.get('type') == 'plain':
            out.append(str(ev.get('data') or ''))
        elif ev.get('type') == 'complete':
            full = str(ev.get('data') or '')
            if full:
                out = [full]
    return _clean(''.join(out)), ''


def _items():
    try:
        with open(ITEMS_HOST, encoding='utf-8') as f:
            return json.load(f) or {}
    except Exception:
        return {}


def _fit():
    """她身上那套（潮汐衣柜里挑的），从 brain.sqlite3 的 kv 读。"""
    keys = ['wardrobe_fit:' + UMO_KEY, 'wardrobe_fit:webchat:FriendMessage:yujirrrr']
    try:
        c = sqlite3.connect('file:%s?mode=ro' % BRAIN_HOST, uri=True, timeout=3)
        try:
            rows = c.execute('select k,v from kv where k like ?',
                             ('wardrobe_fit:%',)).fetchall()
        finally:
            c.close()
    except Exception:
        return {}
    got = {}
    for k, v in rows:
        try:
            got[k] = json.loads(v)
        except Exception:
            continue
    for k in keys:
        if got.get(k):
            return got[k]
    for k, v in got.items():
        if v:
            return v
    return {}


CATALOG_HOST = '/opt/astrbot/data/plugins/astrbot_plugin_fishgirl_brain/wardrobe_catalog.json'
WUMO = 'qq:FriendMessage:1758850869'


CABINET_DB = '/opt/fishbook/cabinet.db'
BRAIN_HOST = '/opt/astrbot/data/plugin_data/fishgirl_brain/brain.sqlite3'


def today_outfit():
    import daily_wardrobe as wear
    cat = wear.read_catalog(CATALOG_HOST).get('outfits') or []
    return wear.daily_state(BRAIN_HOST, WUMO, cat)[1]


def outfit_line():
    cur = today_outfit()
    if not cur:
        return ''
    bits = []
    if cur.get('dress'):
        bits.append(str(cur['dress']))
    else:
        tb = [str(x) for x in (cur.get('top'), cur.get('bottom')) if x]
        if tb:
            bits.append('，'.join(tb))
    if cur.get('outerwear'):
        bits.append('外面：' + str(cur['outerwear']))
    if cur.get('hosiery'):
        bits.append('腿上：' + str(cur['hosiery']))
    if cur.get('accessories'):
        bits.append('头发：' + str(cur['accessories']))
    if not bits and cur.get('name'):
        bits.append(cur['name'])
    if not bits:
        return ''
    name = str(cur.get('name') or '').strip()
    head = '[你现在身上穿的，只有这一套' + ('（' + name + '）' if name else '') + '：'
    return ('[系统事实·优先级高于记忆] 你现在穿的只有：' + '；'.join(bits) +
            '。只有这一套，别编。')


def mood_line():
    try:
        import mood_layer as _ml
        return _ml.describe() or ''
    except Exception:
        return ''


# ---------------------------------------------------------------- 可调参数
CHAT_CFG = '/opt/fishbook/chat_cfg.json'
CFG_DEFAULT = {
    'proactive_enabled': True,
    'proactive_min_idle': 40,
    'proactive_max_gap': 90,
    'proactive_dice': 0.45,
    'proactive_from_hour': 8,
    'proactive_to_hour': 23,
    'tts_auto': False,
    'tts_voice': 'zh-CN-XiaoyiNeural',
    'tts_rate': '+4%',
    'tts_backend': 'edge',
    'tts_luoxi_url': 'http://127.0.0.1:9880',
    'tts_luoxi_ref': '/opt/luoxi-cpu-test/reference.wav',
    'tts_luoxi_prompt': '',
    'tts_luoxi_prompt_lang': 'zh',
}


def cfg_get():
    out = dict(CFG_DEFAULT)
    try:
        with open(CHAT_CFG, encoding='utf-8') as f:
            d = json.load(f) or {}
        if isinstance(d, dict):
            out.update(d)
    except Exception:
        pass
    return out


def cfg_set(patch):
    cur = cfg_get()
    if isinstance(patch, dict):
        for k, v in patch.items():
            if k in CFG_DEFAULT:
                if isinstance(CFG_DEFAULT[k], bool):
                    cur[k] = bool(v)
                elif isinstance(CFG_DEFAULT[k], (int, float)):
                    try:
                        cur[k] = type(CFG_DEFAULT[k])(v)
                    except Exception:
                        continue
                else:
                    cur[k] = v
    try:
        tmp = CHAT_CFG + '.tmp'
        with open(tmp, 'w', encoding='utf-8') as f:
            json.dump(cur, f, ensure_ascii=False, indent=1)
        os.replace(tmp, CHAT_CFG)
    except Exception:
        pass
    return cur


def _mark_incoming():
    # The timer and HTTP bridge run in separate processes. A received message
    # takes priority even while it is waiting for its first token.
    try:
        Path(str(DB)+'.incoming').touch()
    except OSError:
        pass


def _incoming_after(ts):
    try:
        return os.path.getmtime(str(DB)+'.incoming')>=ts
    except OSError:
        return False


def _quiet_requested():
    try:
        last = next((r for r in reversed(history(16)) if r['who'] == 'me'), None)
        if not last:return False
        import dialogue
        return dialogue.give_space(_plain(last['parts']),time.time()-last['ts'])
    except (OSError,sqlite3.Error):
        return True


def _outreach(hint,sid,st,now,context=''):
    import dialogue
    if _quiet_requested() or _incoming_after(now-180):return None
    try:
        recent=history(12)
        last_id=recent[-1]['id'] if recent else 0
        if recent and recent[-1]['ts']>now:return None
        if st.get('proactive_ts') and not any(r['who']=='me' and r['ts']>st['proactive_ts'] for r in recent):
            return None
        avoid=list(st.get('proactive_recent') or [])[-4:]+[_plain(r['parts']) for r in recent if r['who']=='her'][-2:]
        hint+=' 这是隔了一段时间以后你主动发起的新对话。旧对话已结束。只选眼下有根据的一点感受，或你此刻真想做的事。计划和猜测用将来时。没有新内容时只输出一个句号「。」。'
        txt,err=_send_hidden(hint,sid)
        if err:return None
        txt=(txt or '').strip()
        if context and context!=activity_hint():return None
        if txt in SENTINEL or not dialogue.outreach_ok(txt,avoid):return None
        if _quiet_requested() or (_load().get('session_id') or '')!=sid or not cfg_get().get('proactive_enabled',True):return None
        state=_load()
        with sqlite3.connect(DB,timeout=2) as conn:
            conn.execute('begin immediate')
            if _incoming_after(now) or (conn.execute('select max(id) from msg').fetchone()[0] or 0)!=last_id:return None
            conn.execute('insert into msg(ts,who,parts) values(?,?,?)',(time.time(),'her',json.dumps([{'t':'text','v':txt}],ensure_ascii=False)))
        state['proactive_ts']=time.time()
        state['proactive_recent']=(list(st.get('proactive_recent') or [])+[txt[:60]])[-6:]
        _save(state)
        return txt
    except (OSError,sqlite3.Error):
        return None


def proactive(min_idle=None, max_gap=None, activity=False):
    """她隔了一阵子没人说话，自己开口的判定（阈值来自 chat_cfg.json）。"""
    cf = cfg_get()
    if not cf.get('proactive_enabled', True):
        return None
    min_idle = cf.get('proactive_min_idle', 40) if min_idle is None else min_idle
    max_gap = cf.get('proactive_max_gap', 90) if max_gap is None else max_gap
    st = _load()
    sid = st.get('session_id') or ''
    if not sid:
        return None
    now = time.time()
    try:
        init_db()
        c = sqlite3.connect(DB, timeout=10)
        row = c.execute('select max(ts) from msg').fetchone()
        c.close()
    except Exception:
        return None
    last_ts = float(row[0] or 0)
    if last_ts and now - last_ts < float(min_idle) * 60:
        return None
    if st.get('proactive_ts') and now - float(st['proactive_ts']) < float(max_gap) * 60:
        return None
    hour = time.localtime().tm_hour
    try:
        if _in_class():
            return None
    except Exception:
        pass
    if hour < int(cf.get('proactive_from_hour', 8)) or hour >= int(cf.get('proactive_to_hour', 23)):
        return None
    n = _body_now()
    if n.get('asleep') or _quiet_requested():
        return None
    mins = int((now - last_ts) / 60) if last_ts else 999
    _state = ''
    try:
        _bits = []
        lf = life_line(n)
        if lf:
            _bits.append(lf)
        md = mood_line()
        if md:
            md = md.replace('[你此刻的情绪底子]', '').replace('用语气体现，不要说出来。', '')
            if md.strip('  。'):
                _bits.append(md.strip('  。'))
        of = outfit_line()
        if of:
            _bits.append('你身上穿的：' + of.split('：', 1)[-1].split('。')[0])
        try:
            _pl = place_now() or {}
            if _pl.get('place'):
                _bits.append('安排中的地点是' + str(_pl['place']))
        except Exception:
            pass
        dy = day_line()
        if dy:
            dy = dy.replace('[今日计划，穿着以衣柜为准，未确认的事不要当成经历]', '')
            dy = dy.replace('被问到就说具体一点，没被问就别念日程。', '')
            dy = dy.strip('  。')
            if dy:
                _bits.append('今天大概：' + dy)
        if _bits:
            _state = ' 你现在的状态——' + '；'.join(_bits) + '。'
    except Exception:
        _state = ''
    _recent = st.get('proactive_recent') or []
    _avoid = ''
    if _recent:
        _avoid = ' 别和这几句撞（换角度、换事）：' + ' ／ '.join(
            str(x)[:30] for x in _recent[-3:])
    if hour < 10:
        _when = '早上'
    elif hour < 14:
        _when = '中午'
    elif hour < 18:
        _when = '下午'
    elif hour < 22:
        _when = '晚上'
    else:
        _when = '深夜'
    hint = ('（内部提示，他不会看到这段：现在是%s，他已经 %d 分钟没说话了。%s'
            '有具体想分享的事，或之前聊到的事有下文，才自然开口。不因为他没回就催他，'
            '别重复报状态，别问在吗，也别编进展。'
            '不想说就只输出一个句号「。」，那就什么都不发。%s）'
            % (_when, mins, _state, _avoid))
    if activity:
        context=activity_hint()
        if not context:return None
        hint+=' '+context+' 这次如果没有和此相关又自然的话题就不发。'
        return _outreach(hint,sid,st,now,context)
    return _outreach(hint,sid,st,now)


def export_md(limit=4000, base=''):
    """导出成 Markdown：按天分节，图片给可点链接。"""
    init_db()
    c = sqlite3.connect(DB, timeout=10)
    c.row_factory = sqlite3.Row
    try:
        rows = c.execute('select ts,who,parts from msg order by id asc limit ?',
                         (int(limit),)).fetchall()
    finally:
        c.close()
    if not rows:
        return '# 潮汐 · 和小鱼丸的聊天\n\n（还没有记录）\n'
    lines = ['# 潮汐 · 和小鱼丸的聊天', '']
    try:
        _arch = _archive_rows()
    except Exception:
        _arch = []
    if _arch:
        rows = [{'ts': a['ts'], 'who': a['who'], 'parts': a['parts']}
                for a in _arch] + list(rows)
    try:
        _st = today_stats()
        if _st.get('total'):
            lines.append('> 今天共 %d 句（你 %d / 她 %d），%d 字，%s–%s'
                         % (_st['total'], _st['mine'], _st['hers'],
                            _st['words'], _st['first'], _st['last']))
            lines.append('')
    except Exception:
        pass
    day = ''
    for r in rows:
        d = time.strftime('%Y-%m-%d', time.localtime(r['ts']))
        if d != day:
            day = d
            lines.append('## ' + d)
            lines.append('')
        try:
            _raw = r['parts']
            parts = json.loads(_raw) if isinstance(_raw, str) else (_raw or [])
        except Exception:
            parts = []
        who = '我' if r['who'] == 'me' else '小鱼丸'
        hm = time.strftime('%H:%M', time.localtime(r['ts']))
        body = []
        for p in parts:
            if p.get('t') == 'text' and p.get('v'):
                body.append(p['v'].strip())
            elif p.get('t') == 'img' and p.get('id'):
                url = (base or '') + '/api/chat/img?id=' + str(p['id'])
                body.append('![](' + url + ')')
        if not body:
            continue
        text = '\n\n'.join(body)
        if text.count('\n') == 0:
            lines.append('**%s** `%s`　%s' % (who, hm, text))
        else:
            lines.append('**%s** `%s`' % (who, hm))
            lines.append('')
            lines.append(text)
        lines.append('')
    return '\n'.join(lines)


def regen():
    """让她把最后一句重说一遍：删掉最后一条她的回复，再发一次你上一句话。"""
    init_db()
    c = sqlite3.connect(DB, timeout=10)
    c.row_factory = sqlite3.Row
    try:
        rows = c.execute('select id,who,parts from msg order by id desc limit 6').fetchall()
    finally:
        c.close()
    if not rows:
        return {'ok': False, 'error': '还没有聊天记录'}
    last = rows[0]
    text = ''
    for r in rows:
        if r['who'] == 'me':
            try:
                parts = json.loads(r['parts'])
            except Exception:
                parts = []
            text = '\n'.join(p.get('v', '') for p in parts
                             if p.get('t') == 'text').strip()
            if text:
                break
    if not text:
        return {'ok': False, 'error': '找不到你上一句话'}
    if last['who'] == 'her':
        try:
            c2 = sqlite3.connect(DB, timeout=10)
            c2.execute('delete from msg where id=?', (last['id'],))
            c2.commit()
            c2.close()
        except Exception:
            pass
    st = _load()
    sid = st.get('session_id') or ''
    if not sid:
        return {'ok': False, 'error': '没有会话'}
    ctx = ''
    try:
        ctx = outfit_line()
    except Exception:
        pass
    send_text = (text + '\n\n' + ctx).strip() if ctx else text
    parts, sid2, err = send(send_text, sid)
    if not parts:
        return {'ok': False, 'error': err or '她没接上'}
    if sid2 and sid2 != sid:
        st['session_id'] = sid2
        _save(st)
    save('her', parts)
    return {'ok': True, 'parts': parts,
            'reply': '\n'.join(p.get('v', '') for p in parts if p.get('t') == 'text'),
            'source': text}


# ---------------------------------------------------------------- 图片速写
IMG_DESC_PATH = '/opt/fishbook/cache/img_desc.json'
_IMG_DESC = {}
_ANCHORS = {
    '红': (200, 45, 45), '橙': (232, 140, 45), '黄': (228, 205, 70),
    '绿': (60, 170, 85), '青': (60, 180, 180), '蓝': (62, 112, 200),
    '紫': (130, 82, 190), '粉': (232, 150, 182), '棕': (122, 82, 52),
    '灰': (140, 140, 140), '黑': (22, 22, 22), '白': (240, 240, 240),
}


def _load_desc():
    global _IMG_DESC
    if _IMG_DESC:
        return
    try:
        with open(IMG_DESC_PATH, encoding='utf-8') as f:
            _IMG_DESC = json.load(f) or {}
    except Exception:
        _IMG_DESC = {}


def _save_desc():
    try:
        os.makedirs(os.path.dirname(IMG_DESC_PATH), exist_ok=True)
        tmp = IMG_DESC_PATH + '.tmp'
        with open(tmp, 'w', encoding='utf-8') as f:
            json.dump(_IMG_DESC, f, ensure_ascii=False)
        os.replace(tmp, IMG_DESC_PATH)
    except Exception:
        pass


def describe_image(blob):
    """不依赖视觉模型，用像素给出一句人话：形状 / 尺寸 / 主色 / 明暗。"""
    try:
        from PIL import Image
        import io as _io
        im = Image.open(_io.BytesIO(blob))
        w, h = im.size
        im2 = im.convert('RGB').resize((24, 24))
        px = list(im2.getdata())
        n = max(1, len(px))
        r = sum(p[0] for p in px) / n
        g = sum(p[1] for p in px) / n
        b = sum(p[2] for p in px) / n
        name, best = '灰', 1e9
        for k, (ar, ag, ab) in _ANCHORS.items():
            d = (r - ar) ** 2 + (g - ag) ** 2 + (b - ab) ** 2
            if d < best:
                best, name = d, k
        luma = (0.299 * r + 0.587 * g + 0.114 * b) / 255.0
        if w > h * 1.25:
            shape = '横图'
        elif h > w * 1.25:
            shape = '竖图'
        else:
            shape = '方图'
        bright = '很暗' if luma < 0.22 else ('偏暗' if luma < 0.42 else
                                            ('偏亮' if luma > 0.78 else '亮度正常'))
        extra = ''
        if im.size[0] >= 1000 and im.size[1] >= 1000:
            extra = '，尺寸不小'
        if abs(w - h) <= max(4, w * 0.03) and w <= 512:
            extra += '，像张表情包'
        return '%s %d×%d · 主色%s · %s%s' % (shape, w, h, name, bright, extra)
    except Exception:
        return ''


def note_image(aid, blob):
    _load_desc()
    d = describe_image(blob)
    if d:
        _IMG_DESC[str(aid)] = d
        _save_desc()
    return d


def image_note(aid):
    _load_desc()
    return _IMG_DESC.get(str(aid), '')


import continuity


def _body_now():
    try:
        with urllib.request.urlopen('http://127.0.0.1:8860/api/life', timeout=4) as r:
            data = json.load(r)
        return data.get('now') or {}
    except Exception:
        return {}


def life_line(n=None):
    import life_panel
    n = _body_now() if n is None else n
    if not n:
        return ''
    return continuity.feeling(n, continuity.recent(life_panel.DB, n['ts']))


def body_line(n=None):
    """她此刻的身体和情绪，短一句，和衣柜事实一起塞进消息尾部。"""
    parts = []
    try:
        lf = life_line(n)
        if lf:
            parts.append(lf)
    except Exception:
        pass
    try:
        md = mood_line()
        if md:
            md = md.replace('[你此刻的情绪底子]', '')
            md = md.replace('用语气体现，不要说出来。', '').strip(' 。')
            if md:
                parts.append(md)
    except Exception:
        pass
    if not parts:
        return ''
    return '[你此刻的状态] ' + '；'.join(parts) + ' 用语气带出来，不要一条条汇报。'


LIFE_STATE = '/opt/astrbot/data/plugin_data/astrbot_plugin_dynamic_life_state/life_state.json'





def day_line():
    return _day_line_raw()


def _day_line_raw():
    try:
        with open(LIFE_STATE, encoding='utf-8') as f:
            d = json.load(f) or {}
    except Exception:
        return ''
    day = time.strftime('%Y-%m-%d', time.localtime())
    if str(d.get('date') or '') and str(d.get('date')) != day:
        return ''
    sch = str(d.get('schedule_summary') or '').strip()
    if not sch:
        return ''
    if len(sch) > 110:
        sch = sch[:110] + '…'
    return '[今日计划，穿着以衣柜为准，未确认的事不要当成经历] ' + sch + ' 被问到就说具体一点，没被问就别念日程。'





def _hm(txt, default=0):
    try:
        h, m = str(txt).split(':')
        return int(h) * 60 + int(m)
    except Exception:
        return default


def scene_line(n=None):
    return continuity.scene(_current_slot(), _body_now() if n is None else n)


def _life_state():
    now = time.time()
    d = {}
    try:
        with open(LIFE_STATE, encoding='utf-8') as f:
            d = json.load(f) or {}
        day = time.strftime('%Y-%m-%d', time.localtime())
        if str(d.get('date') or '') and str(d.get('date')) != day:
            d = {}
    except Exception:
        d = {}
    return d


def _current_slot(at=None):
    d = _life_state()
    lt = time.localtime()
    cur = (lt.tm_hour * 60 + lt.tm_min) if at is None else int(at) % (24 * 60)
    for slot in (d.get('timeline') or []):
        rng = str(slot.get('time') or '')
        if '-' not in rng:
            continue
        a, b = rng.split('-', 1)
        s0, s1 = _hm(a, -1), _hm(b, -1)
        if not (0 <= s0 < 1440 and 0 <= s1 <= 1440) or s0 == s1:
            continue
        if s1 <= s0:
            s1 += 24 * 60
        t = cur if cur >= s0 else cur + 24 * 60
        if s0 <= t < s1:
            return slot
    return None


def slot_tone(hour=None):
    h = time.localtime().tm_hour if hour is None else int(hour)
    return '[夜里] 说话可以轻一些，是否困倦看身体状态。' if h >= 23 or h < 6 else ''


def today_stats():
    """今天聊了多少。"""
    init_db()
    day = time.strftime('%Y-%m-%d', time.localtime())
    start = time.mktime(time.strptime(day, '%Y-%m-%d'))
    c = sqlite3.connect(DB, timeout=10)
    c.row_factory = sqlite3.Row
    try:
        rows = c.execute('select ts,who,parts from msg where ts>=? order by id asc',
                         (start,)).fetchall()
    finally:
        c.close()
    n = len(rows)
    mine = sum(1 for r in rows if r['who'] == 'me')
    hers = n - mine
    words = 0
    for r in rows:
        try:
            for p in json.loads(r['parts']):
                if p.get('t') == 'text':
                    words += len(p.get('v') or '')
        except Exception:
            pass
    first = time.strftime('%H:%M', time.localtime(rows[0]['ts'])) if rows else ''
    last = time.strftime('%H:%M', time.localtime(rows[-1]['ts'])) if rows else ''
    return {'ok': True, 'total': n, 'mine': mine, 'hers': hers,
            'words': words, 'first': first, 'last': last}


def place_now(at=None):
    """她现在在哪儿 + 这一格叫什么，给界面上的小标签用。"""
    slot = _current_slot(at) or {}
    return {'place': str(slot.get('location') or '').strip(),
            'when': str(slot.get('time') or '').strip(),
            'doing': str(slot.get('schedule') or '').strip()[:40]}


def slot_key(at=None):
    s = _current_slot(at) or {}
    return str(s.get('time') or '')


def proactive_transition(min_gap_min=8, force=False):
    """场景刚变（下课/回宿舍/到食堂）时，她主动接一句。"""
    cf = cfg_get()
    if not cf.get('proactive_enabled', True):
        return None
    key = slot_key()
    if not key:
        return None
    st = _load()
    prev = str(st.get('slot_key') or '')
    if not prev:
        st['slot_key'] = key
        _save(st)
        return None
    if prev == key:
        return None
    st['slot_key'] = key
    _save(st)
    now = time.time()
    if not force and st.get('proactive_ts') and now - float(st['proactive_ts']) < float(cf.get('proactive_max_gap',90)) * 60:
        return None
    try:
        init_db()
        c = sqlite3.connect(DB, timeout=10)
        row = c.execute('select max(ts) from msg').fetchone()
        c.close()
        if not force and row and row[0] and now - float(row[0]) < max(min_gap_min,float(cf.get('proactive_min_idle',40))) * 60:
            return None
    except Exception:
        return None
    pl = place_now() or {}
    doing = str(pl.get('doing') or '')
    place = str(pl.get('place') or '')
    # trans_hour_guard: 深夜/清早不主动（原来只有 proactive 检查过时段）
    if not force:
        try:
            _cf = cfg_get()
            _h = time.localtime().tm_hour
            if _h < int(_cf.get('proactive_from_hour', 8)) or \
                    _h >= int(_cf.get('proactive_to_hour', 23)):
                return None
        except Exception:
            pass
    if not force:
        try:
            if _in_class():
                return None
        except Exception:
            pass
    sid = st.get('session_id') or ''
    if not sid:
        return None
    n = _body_now()
    if n.get('asleep') or _quiet_requested() or re.search('睡觉|入睡|午睡|熟睡|睡着', doing):
        return None
    moodtxt = life_line(n)
    hint = ('（内部提示，他不会看到这段：当前计划可能有变化，没确认的事别当成已发生——%s%s%s。'
            '只在这件事确实让你有话想说时，分享自己的感受，'
            '别像播报，也别解释你在汇报。不想说就只输出一个句号「。」。）'
            % ('原定地点是' + place + '，' if place else '', doing,
               ('，此刻的感受：' + moodtxt) if moodtxt else ''))
    return _outreach(hint,sid,st,now)


# ---------------------------------------------------------------- 流式
def ask_stream(text, media=None, moment=None):
    """流式版本：先逐个吐文字增量，最后给完整 parts。

    生成器 yield ("delta", 文字) 与 ("done", {'parts':..., 'reply':...})。
    """
    text = str(text or '').strip()
    media = media or []
    if not text and not media:
        yield ('done', {'ok': False, 'error': 'empty'})
        return
    _mark_incoming()
    _t_wait = time.time()
    with _LOCK:
        _waited = time.time() - _t_wait
        st = _load()
        sid = st.get('session_id') or ''
        if not sid:
            try:
                sid = new_session()
            except Exception as e:
                yield ('done', {'ok': False, 'error': 'new_session: %s' % e})
                return
            st['session_id'] = sid
            _save(st)

        ctx = ''
        try:
            ctx = outfit_line()
        except Exception:
            pass
        state = ''
        try:
            snapshot = _body_now()
            state = body_line(snapshot)
        except Exception:
            pass
        day = ''
        try:
            day = day_line()
        except Exception:
            pass
        scene = ''
        try:
            scene = scene_line(snapshot)
        except Exception:
            pass
        tone = ''
        try:
            tone = slot_tone()
        except Exception:
            pass
        media_hint = ''
        if media:
            media_hint = '（他刚发来 %d 张图。）' % len(media)
        if _waited > 2.0:
            media_hint = (media_hint + '（他刚才连着发了好几条，这一条是其中之一。）').strip()
        stage = StageTurn()
        send_text = stage.envelope(compose_turn(text, media_hint, ctx, state, day, scene, tone, moment_line(moment,text)))

        _prov = (os.environ.get('CHAT_PROVIDER_MEDIA', 'deepseek/deepseek-flash')
                 if media else os.environ.get('CHAT_PROVIDER', 'deepseek/deepseek-flash'))
        if media:
            msg = []
            if send_text:
                msg.append({'type': 'plain', 'text': send_text})
            for m in media:
                msg.append({'type': m.get('type') or 'image',
                            'attachment_id': m.get('id')})
            payload = {'message': msg, 'session_id': sid, 'enable_streaming': True,
                       'selected_provider': _prov}
        else:
            payload = {'message': send_text, 'session_id': sid,
                       'enable_streaming': True, 'selected_provider': _prov}
        try:
            resp = _req_json('/api/chat/send', payload)
        except Exception as e:
            yield ('done', {'ok': False, 'error': _err_cn(e)})
            return

        parts = []
        buf = []
        acc = ''
        complete_text = ''
        new_sid = sid
        err = ''

        for raw in resp:
            line = raw.decode('utf-8', 'replace').strip()
            if not line.startswith('data:'):
                continue
            blob = line[5:].strip()
            if not blob or blob == '[DONE]':
                continue
            try:
                ev = json.loads(blob)
            except Exception:
                continue
            t = ev.get('type')
            d = ev.get('data')
            ct2 = str(ev.get('chain_type') or '')
            if t == 'plain':
                if ct2 in ('tool_call', 'tool_call_result'):
                    continue
                piece = stage.feed(str(d or ''))
                if not stage.sent and (piece or stage.choice):
                    choice = stage.face()
                    if choice:
                        yield ('stage',choice)
                    stage.sent = True
                if piece:
                    acc += piece
                    yield ('delta', piece)
            elif t == 'attachment_saved':
                ids = d or {}
                if ids.get('id'):
                    extra = stage.feed(final=True)
                    if extra:
                        acc += extra
                        yield ('delta',extra)
                    body = _clean(acc)
                    if body:
                        parts.append({'t': 'text', 'v': body})
                    acc = ''
                    img_part = {'t': 'img', 'id': str(ids.get('id')),
                                'kind': str(ids.get('type') or 'image')}
                    parts.append(img_part)
                    yield ('img', img_part)
            elif t == 'complete':
                complete_text = str(d or '')
            elif t == 'error':
                err = str(d or ev)[:200]
            for k in ('session_id', 'session'):
                if isinstance(ev, dict) and ev.get(k):
                    new_sid = ev[k]

        extra = stage.feed(final=True)
        if extra:
            acc += extra
            yield ('delta',extra)
        tail = _clean(acc)
        if tail:
            parts.append({'t': 'text', 'v': tail})
        if not parts and complete_text:
            c = _clean(complete_text)
            if c:
                parts = [{'t': 'text', 'v': c}]
        _face = stage.finish(parts)
        parts = _apply_two(parts)
        if new_sid and new_sid != st.get('session_id'):
            st['session_id'] = new_sid
        st['last'] = time.time()
        _save(st)
        if parts:
            mine = []
            if text:
                mine.append({'t': 'text', 'v': text})
            for m in media:
                if m.get('id'):
                    mine.append({'t': 'img', 'id': m['id'],
                                 'kind': m.get('type') or 'image'})
            record_bay(mine,moment,text)
            save('me', mine)
            save('her', parts)
            yield ('done', {'ok': True, 'parts': parts, 'provider': _prov,
                            'face': _face,
                            'reply': '\n'.join(p.get('v', '') for p in parts
                                                if p.get('t') == 'text')})
        else:
            yield ('done', {'ok': False, 'error': err or 'empty reply'})


def _err_cn(e):
    """把底层错误翻成人话，界面上直接显示这句。"""
    msg = str(e)
    low = msg.lower()
    if 'connection refused' in low or 'errno 111' in low:
        return '她那边暂时没连上（服务正在重启？）等十几秒再试'
    if 'timed out' in low or 'timeout' in low:
        return '她想太久了，没等到回话，再说一句试试'
    if 'network is unreachable' in low or 'name or service' in low:
        return '服务器网络断了，检查一下'
    if 'no such file' in low:
        return '她那边数据文件不见了，需要人来看一下'
    return '出了点问题：' + msg[:80]


def _neighbors(mid, span=2):
    """给搜索结果补上前后各一句，方便判断语境。"""
    try:
        c = sqlite3.connect(DB, timeout=10)
        c.row_factory = sqlite3.Row
        try:
            before = c.execute('select who,parts from msg where id<? order by id desc limit 1',
                               (int(mid) - span,)).fetchone()
            b2 = c.execute('select who,parts from msg where id<? order by id desc limit 1',
                           (int(mid),)).fetchone()
            after = c.execute('select who,parts from msg where id>? order by id asc limit 1',
                              (int(mid),)).fetchone()
        finally:
            c.close()
    except Exception:
        return {}

    def txt(row, n=70):
        if not row:
            return ''
        try:
            parts = json.loads(row['parts'])
        except Exception:
            return ''
        t = ' '.join(p.get('v', '') for p in parts if p.get('t') == 'text')
        return t.replace('\n', ' ')[:n]

    return {'ctx_before': txt(b2), 'ctx_after': txt(after)}


def _prune_tts(keep=400):
    try:
        files = [os.path.join(TTS_CACHE, f) for f in os.listdir(TTS_CACHE)
                 if f.endswith('.mp3')]
        if len(files) <= keep:
            return
        files.sort(key=os.path.getmtime)
        for f in files[:len(files) - keep]:
            try:
                os.remove(f)
            except Exception:
                pass
    except Exception:
        pass


ARCHIVE_DIR = '/opt/fishbook/chat-archive'


def prune_msgs(keep=5000):
    """库太大时，把最老的那些按月落到 jsonl 归档，再从库里删掉。一条不丢。"""
    try:
        init_db()
        c = sqlite3.connect(DB, timeout=15)
        c.row_factory = sqlite3.Row
        try:
            total = c.execute('select count(*) from msg').fetchone()[0]
            if total <= keep:
                return {'ok': True, 'archived': 0, 'left': total}
            over = total - keep
            rows = c.execute('select id,ts,who,parts from msg order by id asc limit ?',
                             (over,)).fetchall()
            if not rows:
                return {'ok': True, 'archived': 0, 'left': total}
            os.makedirs(ARCHIVE_DIR, exist_ok=True)
            buckets = {}
            for r in rows:
                day = time.strftime('%Y-%m', time.localtime(r['ts']))
                buckets.setdefault(day, []).append(
                    {'ts': r['ts'], 'who': r['who'],
                     'parts': json.loads(r['parts'] or '[]')})
            for day, items in buckets.items():
                path = os.path.join(ARCHIVE_DIR, 'chat-%s.jsonl' % day)
                with open(path, 'a', encoding='utf-8') as f:
                    for it in items:
                        f.write(json.dumps(it, ensure_ascii=False) + '\n')
            ids = [r['id'] for r in rows]
            c.executemany('delete from msg where id=?', [(i,) for i in ids])
            c.commit()
            left = c.execute('select count(*) from msg').fetchone()[0]
            return {'ok': True, 'archived': len(ids), 'left': left}
        finally:
            c.close()
    except Exception as e:
        return {'ok': False, 'error': '%s: %s' % (type(e).__name__, e)}


def _archive_rows(limit=2000):
    """读 chat-archive/*.jsonl 里的老记录（比库里最早的还早的那些）。"""
    out = []
    try:
        if not os.path.isdir(ARCHIVE_DIR):
            return out
        files = sorted(f for f in os.listdir(ARCHIVE_DIR) if f.endswith('.jsonl'))
        for fn in files:
            try:
                with open(os.path.join(ARCHIVE_DIR, fn), encoding='utf-8') as f:
                    for line in f:
                        line = line.strip()
                        if not line:
                            continue
                        try:
                            d = json.loads(line)
                        except Exception:
                            continue
                        out.append({'ts': d.get('ts') or 0,
                                    'who': d.get('who') or 'her',
                                    'parts': d.get('parts') or []})
            except Exception:
                continue
    except Exception:
        pass
    out.sort(key=lambda x: float(x.get('ts') or 0))
    return out[-limit:] if limit else out


def _in_class(at=None):
    """这个时间点她是不是在课堂上（用于"别在上课时主动找人"）。"""
    try:
        slot = _current_slot(at) or {}
        return '上课' in str(slot.get('schedule') or '')
    except Exception:
        return False


def context_all():
    """把她这一轮拿到的所有上下文拼成一份，便于一眼看清"她现在知道什么"。"""
    out = {}
    for name, fn in (('衣柜', outfit_line), ('身体', body_line),
                     ('日程', day_line), ('场景', scene_line),
                     ('语气', slot_tone), ('地点', lambda: str((place_now() or {}).get('place') or '')),
                     ('在教室', lambda: '是' if _in_class() else '否')):
        try:
            v = fn()
        except Exception as e:
            v = 'ERR %s' % type(e).__name__
        if isinstance(v, str):
            v = v.replace('[系统事实·优先级高于记忆]', '').strip()
        out[name] = v or ''
    return out


def _tts_luoxi(text, cfg, cache_path=None):
    """走本地 GPT-SoVITS（洛溪）。失败返回 None，调用方自动退回 Edge-TTS。"""
    import urllib.parse
    import urllib.request as _u
    base = str(cfg.get('tts_luoxi_url') or 'http://127.0.0.1:9880').rstrip('/')
    ref = str(cfg.get('tts_luoxi_ref') or '')
    prompt = str(cfg.get('tts_luoxi_prompt') or '')
    lang = str(cfg.get('tts_luoxi_prompt_lang') or 'zh')
    q = {'text': text[:200], 'text_language': 'zh'}
    if ref:
        q['refer_wav_path'] = ref
    if prompt:
        q['prompt_text'] = prompt
        q['prompt_language'] = lang
    url = base + '/?' + urllib.parse.urlencode(q)
    try:
        req = _u.Request(url, headers={'Accept': 'audio/*'})
        with _u.urlopen(req, timeout=90) as r:
            data = r.read()
        if not data or len(data) < 800:
            return None
        if b'<html' in data[:200].lower():
            return None
        return data, 'audio/wav'
    except Exception:
        return None


BANNED_WORDS = ('反正',)


def _tidy(t):
    """规整空白：不可见空格、行尾空格、多余空行。"""
    t = (t or '').replace('\u00a0', ' ').replace('\u3000', ' ').strip()
    if not t:
        return t
    t = '\n'.join(line.rstrip() for line in t.split('\n'))
    # 硬禁：这几个词一个都不许出现（模型偶尔不听话，这里兜底）
    for _w in BANNED_WORDS:
        if _w in t:
            t = t.replace(_w, '')
    # 删词之后可能出现「，。」「，，」这类，收拾一下
    for _bad, _good in (('，。', '。'), ('，，', '，'), ('、，', '，'),
                        ('。，', '。'), ('，！', '！'), ('，？', '？'),
                        ('  ', ' ')):
        while _bad in t:
            t = t.replace(_bad, _good)
    t = t.strip('，,、 ')
    while '\n\n\n' in t:
        t = t.replace('\n\n\n', '\n\n')
    return t


def _apply_two(parts):
    # Keep deliberate pauses and media boundaries intact.
    for part in parts or []:
        if isinstance(part, dict) and part.get('t') == 'text':
            part['v'] = _tidy(part.get('v'))
    return parts


QZONE_STORE = '/opt/fishbook/qzone_posts.json'


def qzone_posts():
    try:
        with open(QZONE_STORE, encoding='utf-8') as f:
            return json.load(f) or []
    except Exception:
        return []


def _qzone_save(items):
    tmp=QZONE_STORE+'.next'
    with open(tmp,'w',encoding='utf-8') as f:
        json.dump(items[-200:],f,ensure_ascii=False)
    os.replace(tmp,QZONE_STORE)


def qzone_write():
    import fcntl
    with open(QZONE_STORE+'.lock','a') as lock:
        fcntl.flock(lock,fcntl.LOCK_EX)
        today=time.localtime()[:3]
        if any(time.localtime(float(x.get('ts') or 0))[:3]==today for x in qzone_posts()):
            return {'ok':False,'error':'今天已经写过啦'}
        return _write_post()


def _write_post():
    # Keep daily writing apart from the chat. Never replace a user's session.
    cache=Path(QZONE_STORE+'.session')
    sid=cache.read_text().strip() if cache.is_file() else ''
    if not sid:
        sid=new_session()
        if not sid:return {'ok':False,'error':'暂时连不上，等会儿再试'}
        cache.write_text(str(sid))
        cache.chmod(0o600)
    bits = []
    for fn in (scene_line,):
        try:
            v = fn() or ''
            if v:
                bits.append(v.split('：', 1)[-1] if '：' in v else v)
        except Exception:
            pass
    hint = ('（内部提示，他不会看到这段。现在不是聊天，是让你发一条说说——'
            '像QQ空间、朋友圈那种，别人都能看见的。'
            '只输出正文本身：一到两句，第一人称，写你自己此刻的心情或刚做的小事。'
            '整条里不许出现「你」这个字，也不要问句结尾，别写话题标签和日期。'
            '像随手打出来的口语。挑一个具体的小细节，吐槽半句也行，别总结人生或编造经历。不提私密身体、偏好或关系细节。'
            '不要说话、不要解释、不要写「好的」「写完了」，也别评论「该我发说说了」这种。'
            '别引用聊天里的原话，也别提什么测试、验收。'
            + ('（你现在的状态：' + '；'.join(bits)[:110] + '）' if bits else '') + '）')

    txt, err = _send_hidden(hint, sid)
    txt = (txt or '').strip()
    if err or not txt:
        if err and ('404' in err or '会话不存在' in err):
            cache.write_text('')
        return {'ok': False, 'error': err or '她这次没写出来'}
    if txt in SENTINEL or any(x in txt for x in ('内部提示','提示词','说说正文','调用工具')):
        return {'ok':False,'error':'这次写跑题了，等下再试'}
    try:
        if '你' in txt:txt = _strip_second_person(txt)
    except Exception:
        pass
    txt = (txt or '').strip()
    if not txt:
        return {'ok': False, 'error': '这次写跑题了，等下再试'}
    txt = txt.replace('\n\n', '\n').strip()
    if len(txt) > 200:
        txt = txt[:200]
    items = qzone_posts()
    item = {'ts': time.time(),
            'ts_cn': time.strftime('%m-%d %H:%M', time.localtime()),
            'text': txt}
    items.append(item)
    _qzone_save(items)
    return {'ok': True, 'item': item}


_DRAW = {'t': 0.0, 'ok': None}


def _draw_ok():
    """画图机器通不通（缓存 120 秒）。"""
    import urllib.request as _u
    now = time.time()
    if _DRAW['ok'] is not None and now - _DRAW['t'] < 120:
        return _DRAW['ok']
    ok = False
    for url in ('http://127.0.0.1:8188/system_stats',
                'http://172.17.0.1:8188/system_stats'):
        try:
            with _u.urlopen(url, timeout=2) as r:
                if r.status == 200:
                    ok = True
                    break
        except Exception:
            continue
    _DRAW['ok'] = ok
    _DRAW['t'] = now
    return ok


STICKER_DIRS = [
    '/opt/astrbot/data/plugin_data/fishgirl_brain/stickers/files',
    '/opt/astrbot/data/plugin_data/meme_manager/packs',
]


def _sticker_path(name):
    import os as _os
    import re as _re
    name = _os.path.basename(str(name or ''))
    if not _re.match(r'^[\w.\-]{1,80}\.(webp|png|jpg|jpeg|gif)$', name, _re.I):
        return None
    for d in STICKER_DIRS:
        p = _os.path.join(d, name)
        if _os.path.isfile(p) and _os.path.getsize(p) > 0:
            return p
    return None


def send_sticker(name):
    """他挑一张表情包发给她（发原图，不重新压缩，保住透明通道）。"""
    p = _sticker_path(name)
    if not p:
        return {'ok': False, 'error': '没有这张'}
    try:
        with open(p, 'rb') as f:
            blob = f.read()
    except Exception as e:
        return {'ok': False, 'error': str(e)[:60]}
    ext = p.rsplit('.', 1)[-1].lower()
    ct = 'image/gif' if ext == 'gif' else ('image/png' if ext == 'png' else 'image/webp')
    try:
        up = upload(os.path.basename(p), blob, ct)
    except Exception as e:
        return {'ok': False, 'error': _err_cn(e)}
    if not up.get('ok'):
        return {'ok': False, 'error': up.get('error') or '上传失败'}
    media = [{'id': up.get('id'), 'type': 'image'}]
    try:
        return ask('', media)
    except Exception as e:
        return {'ok': False, 'error': _err_cn(e)}


def qzone_tick():
    if not cfg_get().get('qzone_auto',True) or time.localtime().tm_hour<17:
        return None
    result=qzone_write()
    return (result.get('item') or {}).get('text')


def _strip_second_person(t):
    """说说里不该对着谁说，含「你」的句子直接去掉。"""
    import re as _re
    t = str(t or '').strip()
    if not t:
        return ''
    parts = [x for x in _re.split(r'(?<=[。！？!?…~，,\n])', t) if x.strip()]
    keep = []
    for seg in parts:
        if '你' in seg:
            continue
        seg = seg.strip('，, ')
        if seg:
            keep.append(seg)
    out = '，'.join(x.rstrip('，,。') for x in keep).strip('，, ')
    # 行首逗号、逗号接换行这类，清掉
    lines = []
    for ln in out.split('\n'):
        ln = ln.strip().lstrip('，,。').strip()
        if ln:
            lines.append(ln)
    out = '\n'.join(lines)
    out = out.replace('，\n', '\n').replace('\n，', '\n')
    out = out.replace('\n\n', '\n').strip()
    return out
