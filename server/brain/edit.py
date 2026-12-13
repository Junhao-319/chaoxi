from pathlib import Path
p=Path('chat_bridge.py')
s=p.read_text(encoding='utf8')
def splice(a,b,v):
    global s
    i=s.index(a); j=s.index(b,i)
    s=s[:i]+v+'\n\n'+s[j:]
splice('def _daily_wardrobe()', 'def outfit_line()', '''def today_outfit():
    import daily_wardrobe as wear
    cat = wear.read_catalog(CATALOG_HOST).get('outfits') or []
    return wear.daily_state(BRAIN_HOST, WUMO, cat)[1]
''')
s=s.replace("if not bits:\n        return ''\n    name = str(cur", "if not bits and cur.get('name'):\n        bits.append(cur['name'])\n    if not bits:\n        return ''\n    name = str(cur")
splice('def life_line():','def body_line():','''import continuity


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
''')
s=s.replace('def body_line():','def body_line(n=None):').replace('lf = life_line()', 'lf = life_line(n)')
s=s.replace("    mins = int((now - last_ts)", "    n = _body_now()\n    if n.get('asleep'):\n        return None\n    mins = int((now - last_ts)")
s=s.replace("    moodtxt = str((_current_slot() or {}).get('mood') or '')", """    n = _body_now()
    if n.get('asleep') or re.search('睡觉|入睡|午睡|熟睡|睡着', doing):
        return None
    moodtxt = life_line(n)""").replace('当时的心情：','此刻的感受：').replace('你刚换了场景——','当前计划可能有变化，没确认的事别当成已发生——')
splice('def day_line():','def _day_line_raw():',"""def day_line():
    return _day_line_raw()
""")
s=s.replace('[你今天大概的样子]', '[今日计划，穿着以衣柜为准，未确认的事不要当成经历]')
splice('def scene_line():','def _life_state():',"""def scene_line(n=None):
    return continuity.scene(_current_slot(), _body_now() if n is None else n)
""")
s=s.replace("    if _LS['d'] and now - _LS['ts'] < 120:\n        return _LS['d']\n",'').replace("    _LS['d'] = d\n    _LS['ts'] = now\n",'')
s=s.replace('s0, s1 = _hm(a), _hm(b)',"""s0, s1 = _hm(a, -1), _hm(b, -1)
        if not (0 <= s0 < 1440 and 0 <= s1 <= 1440) or s0 == s1:
            continue""")
splice('def slot_tone(hour=None):','def today_stats():',"""def slot_tone(hour=None):
    h = time.localtime().tm_hour if hour is None else int(hour)
    return '[夜里] 说话可以轻一些，是否困倦看身体状态。' if h >= 23 or h < 6 else ''
""")
for k in ['_state','state']:
    s=s.replace('            '+k+' = body_line()', '            snapshot = _body_now()\n            '+k+' = body_line(snapshot)')
s=s.replace('            _scene = scene_line()', '            _scene = scene_line(snapshot)').replace('            scene = scene_line()', '            scene = scene_line(snapshot)')
p.write_text(s,encoding='utf8')
p=Path('server.py')
s=p.read_text(encoding='utf8').replace('import base64','import base64',1)
s=s.replace('只读 AstrBot 的数据，不改一个字节。','日常穿搭与聊天共用衣柜记录。')
splice('def today_outfit(db, umo):','    hist = list(reversed((st',"""import daily_wardrobe as wear


def today_outfit(db, umo):
    if not db:
        return None
    state, current = wear.daily_state(BRAIN, WARDROBE_UMO, load_catalog().get('outfits') or [])
    if current:
        current.pop('seasons', None)
        current['cycle'] = state.get('cycle', 1)
    return current


def api_wardrobe():
    outfits = [dict(o) for o in load_catalog().get('outfits') or []]
    st, cur = wear.daily_state(BRAIN, WARDROBE_UMO, outfits)
""")
s=s.replace("    if db:\n        db.close()\n    for o in outfits:", "    for o in outfits:")
s=s.replace("        key = 'daily_wardrobe:' + umo","        db.execute('begin immediate')\n        db.execute('delete from kv where k=?', ('wardrobe_override:' + umo,))\n        key = 'daily_wardrobe:' + umo")
s=s.replace("        st['history'] = hist[-60:]", """        st['history'] = hist[-400:]
        st['used_ids'] = sorted(set(st.get('used_ids') or []) | {oid})""")
s=s.replace("        notes = []\n        if clean.get('dress')", """            wear.put_value(db, 'wardrobe_override:' + WARDROBE_UMO,
                           {'day': today(), 'outfit': wear.describe_fit(clean, items)})
        notes = []
        if clean.get('dress')""")
p.write_text(s,encoding='utf8')
