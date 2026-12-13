from pathlib import Path
p=Path('chat_bridge.py')
s=p.read_text(encoding='utf8')
def change(a,b,v):
    global s
    i=s.index(a); j=s.index(b,i)
    s=s[:i]+v+'\n\n'+s[j:]
change('        _style = (','        parts, sid2, err = send(','''        _send_text = compose_turn(text, _media_hint, _ctx, _state, _day, _scene, _tone, _cap)''')
change("        facts = '；'.join(x for x in (ctx, state, day, scene, tone)",'        _prov = (',"""        send_text = compose_turn(text, media_hint, ctx, state, day, scene, tone)""")
s=s.replace("def ask(text, media=None):",'''def compose_turn(text, media_hint, *facts):
    import dialogue
    try:
        rows = history(10)
    except (OSError, sqlite3.Error):
        rows = []
    guide = dialogue.guide(text, rows, time.time())
    state = '；'.join(x for x in (*facts, guide) if x).replace('<', '＜').replace('>', '＞')
    return '\\n\\n'.join(x for x in (text, media_hint, '<chaoxi_turn_state>'+state+'</chaoxi_turn_state>') if x)


def ask(text, media=None):''')
change('def _two_lines(t):','QZONE_STORE =',"""def _apply_two(parts):
    # Keep deliberate pauses and media boundaries intact.
    for part in parts or []:
        if isinstance(part, dict) and part.get('t') == 'text':
            part['v'] = _tidy(part.get('v'))
    return parts
""")
s=s.replace("    t = '\\n'.join(line for line in t.split('\\n') if line.strip() or True)\n",'')
s=s.replace('你要不要自己开口说一句？用你平时的口吻，一到两句，','有具体想分享的事，或之前聊到的事有下文，才自然开口。不因为他没回就催他，')
s=s.replace('可以带一点你此刻的状态（困、饿、在忙什么），别问"在吗"，别像客服。','别重复报状态，别问在吗，也别编进展。')
s=s.replace('用一句短话把这层变化带出来（比如下课了、到哪了、饿不饿），','只在这件事确实让你有话想说时，分享自己的感受，')
s=s.replace("_DAY_CACHE = {'ts': 0.0, 'v': ''}",'').replace("_SCENE_CACHE = {'ts': 0.0, 'v': ''}",'')
s=s.replace("    if not sch:\n", "    if not sch:\n")
s=s.replace("        if _in_class():","        if _in_class():")
p.write_text(s,encoding='utf8')
