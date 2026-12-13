"""Trim optional reference chapters on Tide turns, never mutate source cards."""
import re

def sections(card,core,query,history=()):
    if '## 她是谁' not in card or '## 核心性格' not in card:
        return card,core
    recent=[s.get('content') for s in (history or [])[-6:] if isinstance(s,dict) and s.get('role')=='user']
    topic=' '.join([s[-160:] for s in recent if isinstance(s,str)]+[query])
    clothes=bool(re.search('穿搭|衣|服装|裙|鞋|袜|外套|发饰|发卡|发夹|头发|长相|打扮|照片|拍照|发图|画你|外貌|身高|好看|脸|自拍',topic))
    close=bool(re.search('亲密|亲我|吻|身材|胸|足|脚|身体|暧昧|撒娇|想摸|腿|内衣|母性|奶|乳',topic))
    selected=[]
    for part in re.split(r'(?m)(?=^## )',card):
        if not part:continue
        if not clothes and part.startswith('## 外貌、发饰与衣橱规则'):continue
        if not close and part.startswith(('## 平胸这件事','## 明明是 A','## 暧昧与脚袜','## 亲密的尺度','## 极重口的玩法','## 对他的那点母性')):continue
        selected.append(part)
    # The card already contains her speech examples. Retain identity, character,
    # capabilities and factual constraints rather than a second bank of lines.
    compact=''.join(p for p in re.split(r'(?m)(?=^\[)',core) if not p.startswith(('[她说过的真话','[exit code:')))
    style='平日三分傲七分娇，轻快，会接梗，喜欢就大方表现。主动逗人很有胆量，真被回撩又容易害羞，反应每次可以不同。偶尔用小颜文字。先听懂对方此刻在说什么，分清人和事的归属。认真或难过时先认真回应。不必每次都嘴硬、反问或讨回应。'
    return ''.join(selected).strip(),compact+'\n'+style
