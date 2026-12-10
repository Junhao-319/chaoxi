#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""生命面板：采样 + 曲线。

不是再造一套状态，是把 xyw_panel 的真值定期记下来，
让"她这几天怎么过的"能看见。

只读：对外只有 /api/life（当前）和 /api/life/trend（曲线）。
写入口只有 sample()，由定时器调用。
"""
import json
import os
import sqlite3
import time
import urllib.request

DB = os.environ.get('LIFE_DB', '/opt/fishbook/life.db')
PANEL = os.environ.get('HOUSE_PANEL', 'http://127.0.0.1:8860/physio/api/state')

SCHEMA = '''
create table if not exists sample(
  ts real primary key,
  energy real, hunger real, thirst real, urine real, bowel real,
  fatigue real, cramps real, valence real, arousal real,
  cortisol real, serotonin real, oxytocin real,
  lact_left real, lact_right real, asleep integer
);
create index if not exists idx_sample_ts on sample(ts);
'''

# 展示用的元信息
METRICS = [
    ('energy',    '精力',   '#7ec8ff', False),   # False = 越高越好
    ('hunger',    '饥饿',   '#ffb066', True),
    ('thirst',    '口渴',   '#ffd166', True),
    ('urine',     '尿意',   '#a8d8ff', True),
    ('bowel',     '便意',   '#c9b8ff', True),
    ('fatigue',   '困意',   '#9aa6ff', True),
    ('cramps',    '痛经',   '#ff8fa3', True),
    ('valence',   '情绪',   '#a0e8b8', False),
    ('cortisol',  '压力',   '#e88fb0', True),
]


def init():
    with sqlite3.connect(DB, timeout=10) as c:
        c.executescript(SCHEMA)
    return True


def _pct(d, k, dflt=0.0):
    try:
        return max(0.0, min(1.0, float(d.get(k, dflt * 100)) / 100.0))
    except (TypeError, ValueError):
        return dflt


def _fetch():
    try:
        with urllib.request.urlopen(PANEL, timeout=5) as r:
            return json.load(r)
    except Exception:
        return {}


def collect():
    """把面板当前值抓成一条。"""
    st = _fetch()
    if st.get('version') != 1 or not st.get('needs'):
        return None
    needs = st['needs']
    affect = st.get('affect') or {}
    readings = st.get('readings') or {}
    physiology = st.get('physiology') or {}
    lac = st.get('lactation') or {}
    sides = lac.get('sides') or {}
    try:
        energy = max(0.0, min(1.0, float(st.get('energy', 50)) / 100.0))
    except (TypeError, ValueError):
        energy = 0.5
    try:
        valence = max(-1.0, min(1.0, float(affect.get('valence', 0) or 0)))
    except (TypeError, ValueError):
        valence = 0.0
    try:
        arousal = max(0.0, min(1.0, float(affect.get('arousal', affect.get('energy', 0.5)))))
    except (TypeError, ValueError):
        arousal = 0.5
    def hormone(name, fallback):
        if name in readings:
            return _pct(readings, name, fallback)
        try:
            return max(0.0, min(1.0, float(physiology.get(name, fallback))))
        except (TypeError, ValueError):
            return fallback
    snap = {
        'ts': time.time(),
        'energy': energy,
        'hunger': _pct(needs, 'hunger', 0.30),
        'thirst': _pct(needs, 'thirst', 0.25),
        'urine': _pct(needs, 'urine', 0.24),
        'bowel': _pct(needs, 'bowel', 0.14),
        'fatigue': _pct(needs, 'fatigue', 0.20),
        'cramps': _pct(needs, 'cramps', 0.0),
        'valence': (valence + 1) / 2.0,      # 归一到 0..1 好看曲线
        'arousal': arousal,
        'cortisol': hormone('cortisol', 0.3),
        'serotonin': hormone('serotonin', 0.55),
        'oxytocin': hormone('oxytocin', 0.4),
        'lact_left': float((sides.get('left') or {}).get('level', 0) or 0),
        'lact_right': float((sides.get('right') or {}).get('level', 0) or 0),
        'asleep': 1 if physiology.get('asleep') else 0,
    }
    return snap


def sample():
    init()
    s = collect()
    if not s:
        return None
    c = sqlite3.connect(DB, timeout=10)
    try:
        cols = ','.join(s.keys())
        ph = ','.join('?' * len(s))
        c.execute('insert or replace into sample(%s) values(%s)' % (cols, ph),
                  tuple(s.values()))
        c.commit()
    finally:
        c.close()
    return s


def current():
    s = collect()
    if s is None:
        return {'ok': False, 'now': {}, 'metrics': []}
    return {'ok': True, 'now': s, 'metrics': [
        {'k': k, 'name': n, 'color': c, 'invert': inv,
         'v': round(float(s.get(k, 0)), 3)} for k, n, c, inv in METRICS]}


def trend(hours=24, step_min=10):
    """按时间段取平均，给曲线用。"""
    init()
    cut = time.time() - max(1, min(720, hours)) * 3600
    c = sqlite3.connect(DB, timeout=10)
    c.row_factory = sqlite3.Row
    try:
        rows = [dict(r) for r in c.execute(
            'select * from sample where ts>? order by ts asc', (cut,))]
    finally:
        c.close()
    if not rows:
        return {'ok': True, 'points': [], 'metrics': METRICS, 'span': hours}
    # 分桶
    span = max(60.0, (rows[-1]['ts'] - rows[0]['ts']))
    buckets = max(1, min(120, int(span / (step_min * 60)) or 1))
    w = span / buckets
    out = []
    t0 = rows[0]['ts']
    for i in range(buckets):
        lo = t0 + i * w
        hi = lo + w
        seg = [r for r in rows if lo <= r['ts'] < hi]
        if not seg:
            continue
        pt = {'t': lo, 'hm': time.strftime('%H:%M', time.localtime(lo))}
        for k, _, _, _ in METRICS:
            pt[k] = round(sum(r.get(k) or 0 for r in seg) / len(seg), 3)
        pt['asleep'] = round(sum(r.get('asleep') or 0 for r in seg) / len(seg), 2)
        out.append(pt)
    return {'ok': True, 'points': out, 'metrics': METRICS, 'span': hours}


def stats():
    init()
    c = sqlite3.connect(DB, timeout=10)
    c.row_factory = sqlite3.Row
    try:
        n = c.execute('select count(*) n from sample').fetchone()['n']
        r = c.execute('select min(ts) a, max(ts) b from sample').fetchone()
        return {'samples': n, 'first': r['a'] or 0, 'last': r['b'] or 0,
                'days': round(((r['b'] or 0) - (r['a'] or 0)) / 86400, 1) if n else 0}
    finally:
        c.close()


if __name__ == '__main__':
    print(json.dumps(sample(), ensure_ascii=False)[:300])
    print(json.dumps(stats(), ensure_ascii=False))
