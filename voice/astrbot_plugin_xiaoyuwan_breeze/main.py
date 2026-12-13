import asyncio
import base64
import json
import re
from pathlib import Path
from urllib.request import Request, urlopen

from astrbot.api import logger
from astrbot.api.event import AstrMessageEvent, MessageChain, filter
from astrbot.api.message_components import Plain, Record
from astrbot.api.star import Context, Star, register
from astrbot.core.message.message_event_result import ResultContentType

KEY = Path(__file__).resolve().parents[2] / 'plugin_data/xiaoyuwan_breeze_link.key'
URL = 'http://172.17.0.1:18769/speak'
ASK = re.compile(r'(?:^|[，。！？\n])\s*(?:请|可以|能不能)?(?:用语音|语音)(?:回(?:复|答)?我?|说)(?:一下|吧|呀)?(?=$|[\s，。！？：!?:])')


def split_reply(text):
    rest = text.strip()
    parts = []
    while rest:
        target = 40 if not parts else 120
        if parts and len(rest) <= target:
            parts.append(rest)
            break
        strong = list(re.finditer(r'[。！？!?\n]+', rest[:target]))
        soft = list(re.finditer(r'[，、；：,; ]', rest[:target]))
        boundaries = [m.end() for m in strong if m.end() >= 8]
        if not boundaries and len(rest) > target:
            boundaries = [m.end() for m in soft if m.end() >= 12]
        if boundaries:
            split_at = boundaries[0] if not parts and strong and strong[0].end() == boundaries[0] else boundaries[-1]
        elif len(rest) <= 180:
            split_at = len(rest)
        else:
            split_at = target
        parts.append(rest[:split_at].strip())
        rest = rest[split_at:].strip()
    return parts


def synthesize(text):
    token = KEY.read_text(encoding='ascii').strip()
    request = Request(URL, json.dumps({'text': text}).encode(),
                      {'Authorization': 'Bearer ' + token, 'Content-Type': 'application/json'})
    with urlopen(request, timeout=35) as response:
        data = response.read(4_000_001)
    if not 44 < len(data) <= 4_000_000 or data[:4] != b'RIFF' or data[8:12] != b'WAVE':
        raise ValueError('Breeze did not return WAV')
    return Record.fromBase64(base64.b64encode(data).decode('ascii'), text=text)


@register('astrbot_plugin_xiaoyuwan_breeze', 'Codex', '小鱼丸 BreezeTTS2 按需语音', '1.0.0')
class XiaoyuwanBreeze(Star):
    def __init__(self, context: Context):
        super().__init__(context)
        self.busy = asyncio.Lock()

    @filter.on_llm_request(priority=-20)
    async def voice_request(self, event: AstrMessageEvent, req):
        if event.get_group_id() or not event.unified_msg_origin.startswith('qq:') or not ASK.search(event.message_str or ''):
            return
        plugin = self.context.get_registered_star('astrbot_plugin_fishgirl_brain')
        brain = getattr(plugin, 'star_cls', None)
        owner = str(brain.cfg('owner_qq', '')).strip() if brain and plugin.activated else ''
        if not owner or str(event.get_sender_id()) != owner:
            return
        event.set_extra('xiaoyuwan_breeze_requested', True)
        req.system_prompt += '\n本轮对方请求语音。直接用自然的口语回答，优先一两句。语音由系统合成，不用额外工具，也不必在回复里说明。'

    @filter.on_decorating_result(priority=-200)
    async def deliver_voice(self, event: AstrMessageEvent):
        if not event.get_extra('xiaoyuwan_breeze_requested', False) or event.get_extra('fish_provider_failure', False):
            return
        result = event.get_result()
        if not result or not result.is_llm_result() or any(not isinstance(p, Plain) for p in result.chain):
            return
        if result.result_content_type in (ResultContentType.STREAMING_RESULT, ResultContentType.STREAMING_FINISH):
            return
        text = '\n'.join(p.text for p in result.chain).strip()
        if not text or len(text) > 480 or re.search(r'https?://', text) or chr(96)*3 in text or self.busy.locked():
            return
        async with self.busy:
            pieces = split_reply(text)
            sent = 0
            pending = None
            try:
                pending = asyncio.create_task(asyncio.to_thread(synthesize, pieces[0]))
                for index in range(len(pieces)):
                    record = await pending
                    pending = None
                    if index + 1 < len(pieces):
                        pending = asyncio.create_task(asyncio.to_thread(synthesize, pieces[index+1]))
                    if await event.send(MessageChain(chain=[record])) is False:
                        raise RuntimeError('Voice send failed')
                    sent += 1
                result.chain = []
            except Exception as exc:
                if sent:
                    result.chain = [Plain('\n'.join(pieces[sent:]))]
                logger.info('小鱼丸语音回退到文字（%s）', type(exc).__name__)
            finally:
                if pending is not None:
                    await asyncio.gather(pending, return_exceptions=True)

