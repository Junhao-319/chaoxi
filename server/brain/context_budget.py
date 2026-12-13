"""Bound request history while keeping the durable source archive untouched."""
import json,re
from .vec import grams

def query_terms(query):
    query=re.sub(r'你还记得|记不记得|还记得|记得|以前|之前|我们|说过|告诉过|有没有|那件|那个|这件|事情','',str(query or ''))
    return sorted(grams(query),key=lambda s:(-len(s),s))[:24]


# The bridge appends these tagged facts after the user message. They describe
# the earlier turn's live state and are already present in the durable archive.
_TURN_STATE = re.compile(r'\n\n<chaoxi_turn_state>[^<>]*</chaoxi_turn_state>$', re.DOTALL)
_LEGACY_STATE_PREFIXES = (
    '[系统事实·优先级高于记忆] 你现在穿的只有：',
    '[你此刻的状态] ',
    '[你今天大概的样子] ',
    '[你此刻正在] ',
    '[现在很晚] ',
    '[半夜] ',
    '[清早] ',
    '[午间] ',
)


def _strip_turn_state(text):
    cooked = _TURN_STATE.sub('', text)
    if cooked != text:
        return cooked
    blocks = cooked.split('\n\n')
    while len(blocks) > 1 and blocks[-1].startswith(_LEGACY_STATE_PREFIXES):
        blocks.pop()
    return '\n\n'.join(blocks)


def _compact_message(message):
    if message.get('role') != 'user':
        return message
    original = message.get('content')
    if isinstance(original, str):
        content = _strip_turn_state(original)
    elif isinstance(original, list):
        content = [
            {**part, 'text': _strip_turn_state(part['text'])}
            if isinstance(part, dict) and part.get('type') == 'text' and isinstance(part.get('text'), str)
            else part
            for part in original
        ]
    else:
        return message
    return {**message, 'content': content} if content != original else message


def bound_history(messages, max_chars=12000, max_messages=24):
    groups = []
    for message in messages or []:
        if not groups or message.get('role') == 'user':
            groups.append([])
        groups[-1].append(_compact_message(message))
    kept, used, count = [], 0, 0
    for group in reversed(groups):
        cost = len(json.dumps(group, ensure_ascii=False, default=str))
        if kept and (used + cost > max_chars or count + len(group) > max_messages):
            break
        kept.insert(0, group)
        used += cost
        count += len(group)
    selected = [m for group in kept for m in group]
    return selected, {'before': len(messages or []), 'after': len(selected),
                      'history_chars': used, 'omitted': len(messages or []) - len(selected),
                      'oversized_latest_group':used>max_chars or count>max_messages}

def memory_excerpt(text,query='',limit=1200):
    text=str(text or '')
    if len(text)<=limit:return text,0
    terms=[query]+query_terms(query)
    positions=[text.lower().find(term.lower()) for term in terms if len(term)>=2]
    position=next((p for p in positions if p>=0),0)
    start=max(0,min(position-100,len(text)-limit))
    return text[start:start+limit],start

def bound_transient_memories(messages,budget=4000,query=''):
    selected=[];remaining=budget;excerpted=0
    for item in messages:
        cost=len(json.dumps(item,ensure_ascii=False,default=str))
        if cost<=remaining:selected.append(item);remaining-=cost;continue
        if not isinstance(item.get('content'),str) or remaining<350:continue
        # This is an excerpt of a durable retrieval, never a rewrite of user dialogue.
        content=re.sub(r'</?(?:system_context|user_profiles|memories|notes)>','',item['content'])
        overhead=len(json.dumps({**item,'content':''},ensure_ascii=False,default=str))
        note='\n[检索摘录；完整长期记忆仍在库中，细节不足用 angel_recall 或 fish_memory 查询，不把摘录当全部事实]'
        room=remaining-overhead-len(note)-20
        if room<150:continue
        body,_=memory_excerpt(content,query,room)
        packet={**item,'content':body+note}
        while len(json.dumps(packet,ensure_ascii=False,default=str))>remaining and body:
            body=body[:-40];packet['content']=body+note
        cost=len(json.dumps(packet,ensure_ascii=False,default=str))
        if cost<=remaining:selected.append(packet);remaining-=cost;excerpted+=1
    return selected,{'excerpted':excerpted,'omitted':len(messages)-len(selected),'chars':budget-remaining}
