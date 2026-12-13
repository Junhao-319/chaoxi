#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""memory_ledger.py —— 记忆账本：证明「没丢过」。

思路来自《记忆系统实施单》§5.2，按小鱼丸的实际表结构改造：

  memories   核心记忆（事实/偏好/承诺/计划…）
  summaries  摘要（折叠后原文会删，摘要就是唯一记录，更要对账）
  events     事件目录

三条纪律：
  init   全量建账本，只做一次
  sync   只补新 id，老记录绝不覆盖
  verify 账本里每个 id 必须仍在表里、且正文哈希一致；不一致就报出来

不碰任何现有数据：只读表、只写自己的 json。
"""
import hashlib
import json
import os
import time

LEDGER_VERSION = 1

# 表名 -> (主键列, 取正文的 SQL 片段, 显示名)
TABLES = {
    'memories': ('id', 'text', '记忆'),
    'summaries': ('id', 'text', '摘要'),
    'events': ('id', "title || ' ｜ ' || detail", '事件'),
}


def _sha(text):
    return hashlib.sha256((text or '').encode('utf-8')).hexdigest()


def _path(brain, custom=None):
    """账本放哪。默认跟 brain.sqlite3 同目录。"""
    if custom:
        return str(custom)
    try:
        db = brain.db.execute('PRAGMA database_list').fetchone()
        dbfile = db[2] if db else ''
    except Exception:
        dbfile = ''
    base = os.path.dirname(os.path.abspath(dbfile)) if dbfile else '.'
    return os.path.join(base, 'memory-ledger.json')


def _load(path):
    try:
        with open(path, encoding='utf-8') as fh:
            d = json.load(fh)
        if isinstance(d, dict) and isinstance(d.get('tables'), dict):
            return d
    except (OSError, ValueError):
        pass
    return {'version': LEDGER_VERSION, 'created': time.time(), 'tables': {}}


def _save(path, data):
    tmp = path + '.tmp'
    with open(tmp, 'w', encoding='utf-8') as fh:
        json.dump(data, fh, ensure_ascii=False, separators=(',', ':'))
    os.replace(tmp, path)


def _snapshot(brain, table):
    """把一张表读成 {id: {sha256, len}}。只读。"""
    pk, expr, _ = TABLES[table]
    out = {}
    try:
        rows = brain.db.execute(
            'SELECT %s AS k, %s AS t FROM %s' % (pk, expr, table)).fetchall()
    except Exception:
        return out
    for r in rows:
        try:
            k = str(r['k'] if hasattr(r, 'keys') else r[0])
            t = r['t'] if hasattr(r, 'keys') else r[1]
        except Exception:
            continue
        out[k] = {'sha256': _sha(t), 'len': len(t or '')}
    return out


def init(brain, path=None):
    """全量建账本。已有账本会被覆盖——只在第一次用。"""
    p = _path(brain, path)
    data = {'version': LEDGER_VERSION, 'created': time.time(), 'tables': {}}
    for t in TABLES:
        data['tables'][t] = _snapshot(brain, t)
    _save(p, data)
    total = sum(len(v) for v in data['tables'].values())
    return p, total


def sync(brain, path=None):
    """只补新 id，老记录不动。返回 (新增条数, 各表统计)。"""
    p = _path(brain, path)
    data = _load(p)
    added = 0
    stats = {}
    for t in TABLES:
        cur = data['tables'].get(t) or {}
        snap = _snapshot(brain, t)
        new_ids = [k for k in snap if k not in cur]
        for k in new_ids:
            cur[k] = snap[k]
        added += len(new_ids)
        data['tables'][t] = cur
        stats[t] = {'total': len(cur), 'added': len(new_ids)}
    data['synced'] = time.time()
    _save(p, data)
    return added, stats


def verify(brain, path=None):
    """对账。返回 (ok, 报告 dict)。

    报告里：
      missing  账本里有、表里没了     ← 真丢了
      changed  两边都有、正文不一样   ← 被改过
      extra    表里有、账本没有       ← 没 sync 过（不算丢）
    """
    p = _path(brain, path)
    data = _load(p)
    if not data['tables']:
        return False, {'error': '账本还没建，先 init', 'path': p}
    rep = {'path': p, 'tables': {}, 'missing': [], 'changed': [], 'extra': []}
    for t in TABLES:
        cur = data['tables'].get(t) or {}
        snap = _snapshot(brain, t)
        miss = [k for k in cur if k not in snap]
        chg = [k for k in cur if k in snap and cur[k]['sha256'] != snap[k]['sha256']]
        ext = [k for k in snap if k not in cur]
        for k in miss:
            rep['missing'].append('%s#%s' % (t, k))
        for k in chg:
            rep['changed'].append('%s#%s' % (t, k))
        for k in ext:
            rep['extra'].append('%s#%s' % (t, k))
        rep['tables'][t] = {'ledger': len(cur), 'now': len(snap),
                            'missing': len(miss), 'changed': len(chg),
                            'extra': len(ext)}
    ok = not rep['missing'] and not rep['changed']
    return ok, rep


def health_line(brain, path=None):
    """一行健康日志。对账 + 计数，出问题一眼能看见。"""
    ok, rep = verify(brain, path)
    if 'error' in rep:
        return '[memory] %s ledger=NOFILE（%s）' % (
            time.strftime('%Y-%m-%d %H:%M'), rep['error'])
    tt = rep['tables']
    total = sum(v['now'] for v in tt.values())
    miss = len(rep['missing'])
    chg = len(rep['changed'])
    ext = len(rep['extra'])
    dead = 0
    try:
        dead = brain.db.execute(
            'SELECT COUNT(*) FROM memories WHERE dead=1').fetchone()[0]
    except Exception:
        pass
    state = 'OK' if ok else ('MISSING=%d' % miss if miss else 'CHANGED=%d' % chg)
    line = ('[memory] %s total=%d（记忆%d 摘要%d 事件%d） dead=%d '
            'extra=%d ledger=%s' % (
                time.strftime('%Y-%m-%d %H:%M'), total,
                tt['memories']['now'], tt['summaries']['now'], tt['events']['now'],
                dead, ext, state))
    if not ok:
        line += ' ← 需要看：%s' % (rep['missing'] + rep['changed'])[:6]
    return line


def append_health(brain, path=None, logfile=None):
    """把健康一行追加到文件（默认账本同目录的 memory-health.log）。"""
    line = health_line(brain, path)
    p = _path(brain, path)
    out = logfile or os.path.join(os.path.dirname(p), 'memory-health.log')
    try:
        with open(out, 'a', encoding='utf-8') as fh:
            fh.write(line + '\n')
    except OSError:
        pass
    return line
