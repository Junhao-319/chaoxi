"""Private per-turn stage cues. The model chooses during its normal reply."""
import json
import os
from pathlib import Path
import re
import secrets

# Names and indices correspond to this app's Cubism manifest, never arbitrary actions.
CUES = {
    '自然': ('neutral', None), '微笑': ('smile', None),
    '开心': ('smile', 0), '害羞': ('脸红', 1), '生气': ('angry', 2),
    '惊讶': ('neutral', 4), '尴尬': ('流冷汗', 5), '心动': ('脸红', 6),
    '调皮': ('屑屑眼', 7), '温柔': ('neutral', 9), '难过': ('troubled', 10),
    '流泪': ('流泪', None), '眯眼': ('＞＜', None), '脸红': ('脸红', None),
    '喜欢': ('爱心眼', None), '发懵': ('圈圈眼', None),
}
INSTRUCTION = ('\n仅本轮潮汐的舞台信号：在回复开头写一个【神态:名称】，紧接着正常说话。'
               '名称只能选：' + '、'.join(CUES) + '。看你自己此刻的语气、对方的处境和前文来选。'
               '多数日常聊天选自然或很轻的表情，不必每次表演。别照搬对方的情绪或展示说明。'
               '不要在正文里写动作旁白。对方说的是哪件事就接哪件事，不用总结复述或例行追问。')
ID = re.compile(r'\s*\[舞台ID=([a-f0-9]{24})\]\s*$')
TAG = re.compile(r'[【\[]\s*神态\s*[:：]\s*([^】\]\n]{0,16})[】\]]\s*')
HOST = Path('/opt/astrbot/data/plugin_data/fishgirl_brain/tide_stage.json')
CONTAINER = Path('/AstrBot/data/plugin_data/fishgirl_brain/tide_stage.json')


def publish(turn, text, target=CONTAINER):
    """Strip before plugin postprocessing. Hold only one nonce and cue in the shared mount."""
    if not turn or not text:
        return text
    found = TAG.search(text)
    if not found:
        return text
    choice = found[1].strip()
    if choice in CUES and re.fullmatch('[a-f0-9]{24}',turn):
        try:
            temp = target.with_suffix('.'+turn+'.tmp')
            temp.write_text(json.dumps([turn, choice]),encoding='utf8')
            os.replace(temp, target)
        except OSError:
            pass  # The bridge also filters raw streaming chunks.
    return TAG.sub('',text).strip()


def recall(moment):
    # Device supplies event types and scores only, never arbitrary text or private wishes.
    if not isinstance(moment,dict):
        return ''
    facts={'passage':'一起夜航送信，轮流掌舵和指灯','sand':'一起在沙上画了画','shell':'一起捡到了贝壳','wish':'看流星时各自许过愿，愿望内容没有分享',
           'photo':'在灯塔湾拍了合照','wave':'在潮线边一起躲浪花','sea':'正在灯塔湾看海'}
    kind=moment.get('kind')
    if not isinstance(kind,str):
        return ''
    action=facts.get(kind)
    if kind=='skip' and all(type(moment.get(k)) is int and 1<=moment[k]<=6 for k in ('mine','hers')):
        action='打水漂时他扔了%d跳，你扔了%d跳'%(moment['mine'],moment['hers'])
    if not action:
        return ''
    return ('[共同经历] '+('此刻在灯塔湾，' if moment.get('here') else '曾经在灯塔湾，')+
            action+'。只在话题相关时自然提起，不用复述，不补编地点、日期和细节。')


class StageTurn:
    def __init__(self):
        self.id = secrets.token_hex(12)
        self.choice = ''
        self.buf = ''
        self.sent = False

    def envelope(self, prompt):
        return prompt.removesuffix('</chaoxi_turn_state>')+' [舞台ID='+self.id+']</chaoxi_turn_state>'

    def consume(self, match):
        value = match[1].strip()
        if value in CUES and not self.choice:
            self.choice = value
        return ''

    def feed(self, piece='', final=False):
        # Keep just the possible incomplete prefix. Unrelated brackets pass through.
        text = TAG.sub(self.consume,self.buf+piece)
        self.buf = ''
        start = max(text.rfind('【'),text.rfind('['))
        if start >= 0:
            tail = text[start+1:].lstrip()
            if len(tail)<=24 and not re.search(r'[\]】\n]', tail) and (
                    '神态'.startswith(tail) or re.match(r'神态\s*[:：]',tail)):
                if not final:
                    self.buf = text[start:]
                    text = text[:start]
                elif tail.startswith('神态'):
                    text = text[:start]
        return text

    def face(self, source=HOST):
        if not self.choice:
            try:
                turn, choice = json.loads(source.read_text(encoding='utf8'))
                if turn == self.id and choice in CUES:
                    self.choice = choice
            except (OSError, TypeError, ValueError):
                pass
        if not self.choice:
            return None
        expr, index = CUES[self.choice]
        result = dict(expr=expr, cue=self.choice, origin='model', turn=self.id)
        if index is not None:
            result.update(group='Emotion', index=index)
        return result

    def finish(self, parts):
        for part in parts:
            if part.get('t')=='text':
                part['v']=self.feed(part.get('v',''),final=True).strip()
        parts[:]=[p for p in parts if p.get('t')!='text' or p.get('v')]
        face = self.face()
        if face and parts:
            parts[0]['stage']=face
        return face

