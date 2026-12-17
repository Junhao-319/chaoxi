#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""小鱼丸 · 物品柜
她的日记本、记忆、画册、衣柜、身体状态。

日常穿搭与聊天共用衣柜记录。绑 127.0.0.1，由 nginx 反代出去。
"""
import base64
import json
import mimetypes
import os
import random
import re
import shutil
import sqlite3
import subprocess
import sys
sys.path.insert(0, "/opt/fishbook")
try:
    import memory_brain as MB
except Exception:
    MB = None
try:
    import life_panel as LP
except Exception:
    LP = None
try:
    import chat_bridge as CB
except Exception:
    CB = None
try:
    import console_hub as CH
except Exception:
    CH = None
try:
    import backup as BK
except Exception:
    BK = None
import time
import urllib.error
import urllib.parse
import urllib.request
from datetime import datetime, timedelta, timezone
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from chat_request_replay import ChatRequestReplay

CHAT_REQUESTS = ChatRequestReplay()

ROOT = os.path.dirname(os.path.abspath(__file__))
WEB = os.path.join(ROOT, 'web')

DATA = '/opt/astrbot/data/plugin_data'
PLUGINS = '/opt/astrbot/data/plugins'
FG = os.path.join(DATA, 'fishgirl_brain')
BRAIN = os.path.join(FG, 'brain.sqlite3')
CATALOG = os.path.join(PLUGINS, 'astrbot_plugin_fishgirl_brain', 'wardrobe_catalog.json')
ITEMS = os.environ.get('FISHBOOK_ITEMS', '/opt/fishbook/wardrobe_items.json')
PANEL = os.path.join(DATA, 'astrbot_plugin_xyw_panel', 'state.json')
STICKERS = os.path.join(FG, 'stickers', 'files')
SHARE = os.path.join(FG, 'share')
DRAW = os.path.join(FG, 'draw')
DRAW_POOL = os.path.join(FG, 'draw', 'pool')

# 画册来源：她自己画的排最前，表情包垫底
ALBUM_SOURCES = (
    ('draw', '她画的', DRAW),
    ('pool', '存着的', DRAW_POOL),
    ('share', '分享过', SHARE),
    ('sticker', '表情包', STICKERS),
)

CST = timezone(timedelta(hours=8))
HOST = '127.0.0.1'
PORT = int(os.environ.get('FISHBOOK_PORT', '8860'))

# 生理面板（astrbot 容器里的 xyw_panel，Live2D + 生理状态机）
# 容器 IP 重启会变，所以每 60 秒问一次 docker，别写死。
PHYSIO_FALLBACK = os.environ.get('PHYSIO_UP', 'http://172.17.0.2:8856')
_PHYSIO = {'up': '', 't': 0.0}


def physio_up():
    now = time.time()
    if _PHYSIO['up'] and now - _PHYSIO['t'] < 60:
        return _PHYSIO['up']
    ip = ''
    try:
        r = subprocess.run(
            ['docker', 'inspect', 'astrbot', '--format',
             '{{(index .NetworkSettings.Networks "bridge").IPAddress}}'],
            capture_output=True, text=True, timeout=5)
        ip = (r.stdout or '').strip()
    except Exception:
        ip = ''
    up = ('http://%s:8856' % ip) if ip else PHYSIO_FALLBACK
    _PHYSIO['up'] = up
    _PHYSIO['t'] = now
    return up

KIND_CN = {
    'note': '随手记',
    'story': '我们的故事',
    'letter': '信',
    'whisper': '悄悄话',
}


# ------------------------------------------------------------------ 数据读取
_SNAP_CACHE = {'t': 0.0, 'path': ''}


def open_db():
    """只读连接：WAL 库可以直接并发读，不必每次复制 3 MB 快照。"""
    if not os.path.exists(BRAIN):
        return None
    try:
        c = sqlite3.connect('file:%s?mode=ro' % BRAIN, uri=True, timeout=3)
        c.execute('pragma query_only=on')
        return c
    except Exception:
        pass
    # 兜底：老办法（快照）
    tmp = '/tmp/fishbook-snap.db'
    try:
        src = sqlite3.connect('file:%s?mode=ro' % BRAIN, uri=True, timeout=3)
        dst = sqlite3.connect(tmp)
        with dst:
            src.backup(dst)
        src.close()
        dst.close()
        return sqlite3.connect(tmp, timeout=3)
    except Exception:
        return None

def write_db():
    """写操作用真实库，不走快照副本。"""
    return sqlite3.connect(BRAIN, timeout=8)


def rows(db, sql, args=()):
    try:
        cur = db.execute(sql, args)
        cols = [d[0] for d in cur.description]
        return [dict(zip(cols, r)) for r in cur.fetchall()]
    except Exception:
        return []


def kv(db, key, default=None):
    try:
        r = db.execute('select v from kv where k=?', (key,)).fetchone()
        if not r or r[0] is None:
            return default
        return json.loads(r[0])
    except Exception:
        return default


# 衣柜永远认这一条：会话 id 会变（webchat 每开一段新对话就换），
# 但"今天穿哪套"必须稳定，否则界面和她说的会打架。
WARDROBE_UMO = 'qq:FriendMessage:1758850869'


def wardrobe_umo(db):
    u = kv(db, 'umo') if db else ''
    return WARDROBE_UMO


def cur_umo(db):
    u = kv(db, 'umo')
    if u:
        return u
    r = rows(db, "select k from kv where k like 'mood:%' limit 1")
    if r:
        return r[0]['k'][5:]
    return 'qq:FriendMessage:1758850869'


def today():
    return datetime.now(CST).date().isoformat()


def fmt_ts(ts):
    try:
        return datetime.fromtimestamp(float(ts), CST).strftime('%Y-%m-%d %H:%M')
    except Exception:
        return ''


# ------------------------------------------------------------------ 各模块
_OV_CACHE = {'t': 0.0, 'd': None}


def api_overview():

    import time as _t
    _now = _t.time()
    if _OV_CACHE['d'] is not None and _now - _OV_CACHE['t'] < 5:
        return _OV_CACHE['d']
    db = open_db()
    if db is None:
        return {'error': 'no brain'}
    umo = cur_umo(db)
    mood = kv(db, 'mood:' + umo, {}) or {}
    aff = kv(db, 'aff:' + umo, {}) or {}
    _dr = rows(db, 'select count(*) c from diary')
    diary_n = _dr[0]['c'] if _dr else 0
    _angel = _angel_memories()
    if _angel:
        mem_n = len(_angel)
    else:
        _mr = rows(db, 'select count(*) c from memories where dead=0')
        mem_n = _mr[0]['c'] if _mr else 0
    out = {
        'umo': umo,
        'mood': mood,
        'aff': aff,
        'counts': {
            'diary': diary_n,
            'memory': mem_n,
        },
        'today': today(),
    }
    # 记忆健康：把「为什么这里是空的」说清楚，别让人以为坏了
    _turns = rows(db, 'select count(*) c from turns')
    _arch = rows(db, 'select count(*) c from turn_archive')
    _sums = rows(db, 'select count(*) c from summaries')
    n_turns = _turns[0]['c'] if _turns else 0
    n_arch = _arch[0]['c'] if _arch else 0
    n_sums = _sums[0]['c'] if _sums else 0
    need = 26          # keep_raw_turns=12 轮，一轮约 2 条
    out['memory_health'] = {
        'turns': n_turns,
        'archive': n_arch,
        'summaries': n_sums,
        'memories': len(_angel) if _angel else 0,
        'need_for_summary': need,
        'left_for_summary': max(0, need - n_turns),
        'hint': ('再聊 %d 轮就会自动压成摘要' % max(0, (need - n_turns) // 2))
                if n_turns < need else '够一轮了，下次整理会压成摘要',
    }
    out['wardrobe'] = today_outfit(db, umo)
    last = rows(db, 'select id,day,title,substr(body,1,60) b,kind,ts from diary '
                    'order by ts desc limit 1')
    if last:
        a = last[0]
        base = str(a.get('kind') or '').split('-')[0]
        _cn = KIND_CN.get(base, base)
        # 标题常常就是「随手记」，跟类型撞了，改用正文首句
        if not str(a.get('title') or '').strip() or str(a.get('title')) == _cn:
            _b = re.sub(r'\s+', ' ', str(a.get('b') or '')).strip()
            a['title'] = (_b[:16] + '…') if len(_b) > 16 else (_b or _cn)
        a['kind_cn'] = _cn
    out['last_diary'] = last[0] if last else None
    db.close()
    return out
    _OV_CACHE['d'] = out
    _OV_CACHE['t'] = _now


def api_diary():
    db = open_db()
    if db is None:
        return {'items': []}
    art = rows(db, 'select id,umo,day,title,body,mood,ts,seen,kind from diary '
                   'order by ts desc, id desc')
    for a in art:
        # kind 实际是 note-0922 这种带时间戳的，取前缀
        base = str(a.get('kind') or 'note').split('-')[0]
        if base not in KIND_CN:
            base = 'note'
        a['kind_base'] = base
        a['kind_cn'] = KIND_CN.get(base, base)
        a['ts_cn'] = fmt_ts(a.get('ts'))
        # 插件写日记时标题常常就直接写「随手记」，和类型标签撞成「随手记随手记」。
        # 撞了就改用正文第一句当标题，读起来才像一篇东西。
        _t = str(a.get('title') or '').strip()
        if not _t or _t == a['kind_cn'] or _t == base:
            _b = re.sub(r'\s+', ' ', str(a.get('body') or '')).strip()
            a['title'] = (_b[:16] + '…') if len(_b) > 16 else (_b or a['kind_cn'])
        try:
            a['chars'] = len(str(a.get('body') or ''))
        except Exception:
            a['chars'] = 0
    db.close()
    # 按天分组，前端直接用
    groups = []
    for a in art:
        d = a.get('day') or ''
        if not groups or groups[-1]['day'] != d:
            groups.append({'day': d, 'items': []})
        groups[-1]['items'].append(a)
    return {'items': art, 'groups': groups, 'total': len(art)}


ANGEL_BAK = os.path.join(DATA, 'astrbot_plugin_angel_memory', 'memory_center', 'backups')

# 记忆生成时写的是「吕归尘（1758850869）怎样怎样」，读起来像档案。
# 展示层把全名+QQ 号统一换成「他」，动的是显示，不动原始数据。
_UIN_NAME = re.compile(r'[^\s（(，,。：:；;]{1,12}[（(]\d{5,}[）)]')


# 他本人的名字。记忆里会直接写名字（"吕归尘上午被问的两套方案…"），
# 展示时统一成「他」，读起来才是她自己的口气。
OWNER_NAMES = [n for n in os.environ.get('FISHBOOK_OWNER_NAMES', '吕归尘').split(',') if n]


def _humanize(text):
    t = _UIN_NAME.sub('他', str(text or ''))
    for n in OWNER_NAMES:
        t = t.replace(n, '他')
    t = re.sub(r'他{2,}', '他', t)
    return t.strip()


_MEM_CACHE = {'t': 0.0, 'data': None}


def _angel_memories():
    """她的真实记忆库。

    fishgirl_brain 自己的 memories 表一直是空的；真正在用的记忆由
    astrbot_plugin_angel_memory 管，按天导出在 memory_center/backups/ 下。
    每条是 judgment（她记住的结论）+ reasoning（他当时原话）。
    """
    now = time.time()
    if _MEM_CACHE['data'] is not None and now - _MEM_CACHE['t'] < 15:
        return _MEM_CACHE['data']
    if not os.path.isdir(ANGEL_BAK):
        return []
    files = sorted([f for f in os.listdir(ANGEL_BAK)
                    if f.startswith('memory_backup_') and f.endswith('.json')],
                   reverse=True)
    for fn in files[:3]:
        try:
            with open(os.path.join(ANGEL_BAK, fn), encoding='utf-8') as f:
                d = json.load(f)
        except Exception:
            continue
        if isinstance(d, list):
            recs = d
        elif isinstance(d, dict):
            recs = d.get('records') or []
        else:
            continue
        if not isinstance(recs, list) or not recs:
            continue
        out = []
        seen_id = set()
        seen_text = set()
        for r in recs:
            if not r.get('is_active', 1):
                continue
            # 备份文件里同一条会导出两次（同 id），按 id 和正文各去一层
            rid = r.get('id')
            key = (r.get('judgment') or '').strip()
            if rid in seen_id or key in seen_text:
                continue
            seen_id.add(rid)
            seen_text.add(key)
            out.append({
                'id': r.get('id'),
                'text': _humanize(r.get('judgment') or ''),
                'reason': _humanize(r.get('reasoning') or ''),
                'kind': r.get('memory_type') or '',
                'tags': [h for h in
                         (_humanize(t) for t in (r.get('tags') or [])
                          if not str(t).isdigit())
                         if h and h != '他'],
                'ts': r.get('created_at') or 0,
                'ts_cn': fmt_ts(r.get('created_at') or 0),
                'strength': r.get('strength'),
                'useful': r.get('useful_count') or 0,
            })
        out = [x for x in out if x['text']]
        out.sort(key=lambda x: x['ts'], reverse=True)
        _MEM_CACHE['data'] = out
        _MEM_CACHE['t'] = now
        return out
    return []


def api_memory():
    db = open_db()
    items = []
    prof = []
    _DROP = ('browse', 'video', 'bili', 'bilibili')
    if db is not None:
        items = rows(db, 'select id,text,kind,source,confidence,ts,hits,last_hit,dead '
                         'from memories order by ts desc')
        for m in items:
            m['ts_cn'] = fmt_ts(m.get('ts'))
        prof = rows(db, 'select umo,slot,value,ts,confidence from profile order by slot')
        db.close()
    angel = _angel_memories()
    src = 'brain'
    if angel:
        items = angel + items
        src = 'angel_memory'
    try:
        items = [x for x in items
                 if str(x.get('source') or '').lower() not in _DROP]
    except Exception:
        pass
    return {'items': items, 'profile': prof, 'total': len(items), 'source': src}


SAFE = re.compile(r'^[A-Za-z0-9._-]+\.(jpg|jpeg|png|gif|webp)$', re.I)


def _album_dirs():
    for key, label, d in ALBUM_SOURCES:
        if os.path.isdir(d):
            yield key, label, d


STICKER_DIRS2 = (
    ('own', '自己攒的', '/opt/astrbot/data/plugin_data/fishgirl_brain/stickers/files'),
    ('pack', '表情库', '/opt/astrbot/data/plugin_data/meme_manager/packs'),
)


def api_sticker_list(q):
    import os as _os
    try:
        off = max(0, int((q.get('offset') or ['0'])[0] or 0))
    except ValueError:
        off = 0
    try:
        lim = min(200, max(1, int((q.get('limit') or ['60'])[0] or 60)))
    except ValueError:
        lim = 60
    items = []
    for key, label, d in STICKER_DIRS2:
        try:
            names = _os.listdir(d)
        except OSError:
            continue
        for n in names:
            if not n.lower().endswith(('.webp', '.png', '.jpg', '.jpeg', '.gif')):
                continue
            p = _os.path.join(d, n)
            try:
                st = _os.stat(p)
            except OSError:
                continue
            items.append({'name': n, 'src': key, 'label': label,
                          'size': st.st_size, 'mtime': st.st_mtime})
    items.sort(key=lambda x: x['mtime'], reverse=True)
    total = len(items)
    page = items[off:off + lim]
    return {'ok': True, 'items': page, 'total': total,
            'offset': off, 'has_more': off + lim < total}


def api_album():
    seen = set()
    groups = {}
    order = []
    for key, label, d in _album_dirs():
        items = []
        try:
            names = sorted(os.listdir(d), reverse=True)
        except Exception:
            names = []
        for n in names:
            if not SAFE.match(n) or n in seen:
                continue
            p = os.path.join(d, n)
            try:
                st = os.stat(p)
            except Exception:
                continue
            seen.add(n)
            items.append({
                'name': n,
                'size': st.st_size,
                'mtime': int(st.st_mtime),
                'mtime_cn': datetime.fromtimestamp(st.st_mtime, CST).strftime('%m-%d %H:%M'),
                'src': key,
            })
        # 「她画的」只算最近的。目录里躺着 10 月的旧测试图，
        # 一直算进来就成了「她有 3 张画」，其实一张都没画过。
        if key == 'draw':
            cutoff = time.time() - 14 * 86400
            items = [x for x in items if x['mtime'] >= cutoff]
        items.sort(key=lambda x: x['mtime'], reverse=True)
        if items:
            groups[key] = {'label': label, 'items': items[:200], 'total': len(items)}
            order.append(key)
    total = sum(g['total'] for g in groups.values())
    return {'groups': groups, 'order': order, 'total': total}


def _thumb_of(p, w, cache_dir='/opt/fishbook/cache/img'):
    """按宽度生成 WebP 缩略图并落盘；失败返回 None。"""
    try:
        import os as _os
        from PIL import Image
        _os.makedirs(cache_dir, exist_ok=True)
        base = _os.path.basename(p)
        key = '%s_%d.webp' % (_os.path.splitext(base)[0][:60], w)
        out = _os.path.join(cache_dir, key)
        if _os.path.exists(out) and _os.path.getsize(out) > 0:
            with open(out, 'rb') as f:
                return f.read()
        im = Image.open(p)
        if im.width > w:
            im = im.resize((w, max(1, round(im.height * w / im.width))), Image.LANCZOS)
        im.convert('RGB').save(out, 'WEBP', quality=82, method=4)
        with open(out, 'rb') as f:
            return f.read()
    except Exception:
        return None

def album_file(name):
    if not SAFE.match(name or ''):
        return None
    for key, label, d in _album_dirs():
        p = os.path.join(d, name)
        if os.path.isfile(p):
            return p
    return None


_CATALOG_CACHE = {'mt': 0, 'data': None}


def load_catalog():
    try:
        mt = os.path.getmtime(CATALOG)
    except OSError:
        return {'outfits': []}
    if _CATALOG_CACHE['data'] is not None and _CATALOG_CACHE['mt'] == mt:
        return _CATALOG_CACHE['data']
    try:
        with open(CATALOG, encoding='utf-8') as f:
            d = json.load(f)
        _CATALOG_CACHE['mt'] = mt
        _CATALOG_CACHE['data'] = d
        return d
    except Exception:
        return {'outfits': []}


import daily_wardrobe as wear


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


    hist = list(reversed((st or {}).get('history') or []))[:14]
    by_id = {o.get('id'): o for o in outfits}
    for h in hist:
        o = by_id.get(h.get('outfit_id')) or {}
        h['name'] = o.get('name')
    for o in outfits:
        o.pop('seasons', None)
        o.pop('source_ids', None)
    return {'current': cur, 'history': hist, 'outfits': outfits,
            'cycle': (st or {}).get('cycle', 1), 'total': len(outfits)}


def api_wardrobe_wear(payload):
    """指定换装：把某一套写进今天的穿着记录。

    面板那边穿的是模型参数（长短裙/大小/脱鞋），和这 50 套文字搭配是两回事。
    这里改的是她「今天穿什么」的记录，聊天时她会照着这套说。
    """
    oid = str(payload.get('id') or '').strip()
    if not oid:
        return {'ok': False, 'error': 'missing id'}
    cat = load_catalog().get('outfits') or []
    by_id = {o.get('id'): o for o in cat}
    if oid not in by_id:
        return {'ok': False, 'error': 'unknown outfit'}
    db = write_db()
    try:
        umo = WARDROBE_UMO
        db.execute('begin immediate')
        db.execute('delete from kv where k=?', ('wardrobe_override:' + umo,))
        key = 'daily_wardrobe:' + umo
        st = kv(db, key, {}) or {}
        hist = [h for h in (st.get('history') or []) if isinstance(h, dict)]
        day = today()
        # 同一天只留最后选的那套
        hist = [h for h in hist if not (h.get('day') == day)]
        hist.append({'day': day, 'outfit_id': oid, 'ts': time.time(), 'manual': True})
        st['history'] = hist[-400:]
        st['used_ids'] = sorted(set(st.get('used_ids') or []) | {oid})
        st['cycle'] = int(st.get('cycle') or 1)
        with db:
            db.execute('insert into kv(k,v) values(?,?) '
                       'on conflict(k) do update set v=excluded.v',
                       (key, json.dumps(st, ensure_ascii=False)))
        o = by_id[oid]
        return {'ok': True, 'id': oid, 'name': o.get('name'),
                'top': o.get('top'), 'bottom': o.get('bottom'),
                'hosiery': o.get('hosiery'), 'shoes': o.get('shoes'),
                'monologue': o.get('monologue')}
    finally:
        db.close()


def load_items():
    try:
        with open(ITEMS, encoding='utf-8') as f:
            return json.load(f)
    except Exception:
        return {'items': {}, 'defaults': {}}


def hosiery_kind(items, hid):
    for it in (items.get('hosiery') or []):
        if it.get('id') == hid:
            return it.get('kind') or ''
    return ''


def panty_rule_for(kind):
    """她的穿着习惯：连裤袜就不穿内裤，小白袜一半一半。

    tights      0%    连裤袜贴得紧，里面再加一层不舒服
    thigh_high  25%   过膝袜多半也不穿
    mid_socks   50%
    ankle_socks 50%   小白袜看当天
    """
    return {'tights': 0.0, 'thigh_high': 0.25,
            'mid_socks': 0.5, 'ankle_socks': 0.5}.get(kind, 0.5)


def api_items():
    d = load_items()
    items = d.get('items') or {}
    return {'ok': True, 'items': items, 'defaults': d.get('defaults') or {},
            'panty_rule': d.get('panty_rule') or {},
            'counts': {k: len(v) for k, v in items.items()}}


def api_fit():
    d = load_items()
    items = d.get('items') or {}
    db = open_db()
    if not db:
        return {'ok': False, 'error': 'db'}
    try:
        umo = cur_umo(db)
        fit = kv(db, 'wardrobe_fit:' + umo, {}) or {}
    finally:
        db.close()
    if not fit:
        fit = dict(d.get('defaults') or {})
    out = {'ok': True, 'fit': fit, 'detail': {}}
    for slot, iid in (fit or {}).items():
        if not iid:
            continue
        for it in items.get(slot) or []:
            if it.get('id') == iid:
                out['detail'][slot] = it
                break
    return out


def api_fit_save(payload):
    d = load_items()
    items = d.get('items') or {}
    clean = {}
    for k in ('top', 'bottom', 'dress', 'hosiery', 'panties', 'lingerie'):
        v = str(payload.get(k) or '').strip()
        if not v:
            clean[k] = ''
            continue
        if not any(it.get('id') == v for it in (items.get(k) or [])):
            return {'ok': False, 'error': 'unknown %s: %s' % (k, v)}
        clean[k] = v
    # ── 互斥规则 ──
    # 连衣裙是一整件，穿了就不能再有上衣和下装
    if clean.get('dress'):
        clean['top'] = ''
        clean['bottom'] = ''
        # 睡裙这类不配内裤，她自己说的
        for it in (items.get('dress') or []):
            if it.get('id') == clean['dress'] and it.get('force_no_panties'):
                clean['panties'] = ''
                break
    # 情趣里的「穿戴类」(真空装/雨衣/链甲/贞操带…) 本身占了身子，
    # 再套外面的衣服会穿不进去。道具类(绳/鞭/塞)不占位置，可以同时存在。
    if clean.get('lingerie'):
        for it in (items.get('lingerie') or []):
            if it.get('id') == clean['lingerie'] and it.get('cat') == 'wear':
                clean['dress'] = ''
                clean['top'] = ''
                clean['bottom'] = ''
                break
    kind = hosiery_kind(items, clean.get('hosiery') or '')
    if kind == 'tights':
        # 连裤袜里面不套内裤，这是她自己的习惯，不给留口子
        clean['panties'] = ''
    db = write_db()
    try:
        umo = cur_umo(db)
        with db:
            db.execute('insert into kv(k,v) values(?,?) '
                       'on conflict(k) do update set v=excluded.v',
                       ('wardrobe_fit:' + umo, json.dumps(clean, ensure_ascii=False)))
            wear.put_value(db, 'wardrobe_override:' + WARDROBE_UMO,
                           {'day': today(), 'outfit': wear.describe_fit(clean, items)})
        notes = []
        if clean.get('dress') and (payload.get('top') or payload.get('bottom')):
            notes.append('穿连衣裙，上下装脱掉了')
        if kind == 'tights':
            notes.append('穿连裤袜，里面不穿')
        return {'ok': True, 'fit': clean, 'note': '；'.join(notes)}
    finally:
        db.close()


def _lock_state(db, umo):
    ok = kv(db, 'lock_ok:' + umo, 0) or 0
    try:
        ok = float(ok)
    except (TypeError, ValueError):
        ok = 0
    return ok, (time.time() - ok < 1800)   # 解锁后 30 分钟有效


LOCK_LINES_ASK = [
    "想看？先说说你想看什么。密码拿去，别弄丢。",
    "这套东西不是随便翻的。给你，用完记得关。",
    "……真要看啊。行吧，就这一次。",
    "你倒是直接。喏，自己记好。",
    "给了你别乱来。我盯着呢。",
]
LOCK_LINES_DENY = [
    "不对。再想。",
    "错了。你是不是根本没记住。",
    "不是这个。……再试一次。",
]


def api_lock_ask():
    """这个接口已经不给外部用了。

    口令只在他明确同意之后由她那边生成；App 这边再能生成就等于绕过了他的同意。
    """
    return {'ok': False, 'line': '这个得你自己跟她说。', 'no_external': True}


def _api_lock_ask_unused():
    db = write_db()
    try:
        umo = cur_umo(db)
        code = '%06d' % random.randint(0, 999999)
        line = random.choice(LOCK_LINES_ASK)
        with db:
            db.execute('insert into kv(k,v) values(?,?) '
                       'on conflict(k) do update set v=excluded.v',
                       ('lock_code:' + umo,
                        json.dumps({'code': code, 'ts': time.time()}, ensure_ascii=False)))
        return {'ok': True, 'code': code, 'line': line, 'ttl': 600}
    finally:
        db.close()


def api_lock_check(payload):
    code = str(payload.get('code') or '').strip()
    if len(code) != 6 or not code.isdigit():
        return {'ok': False, 'error': 'need 6 digits'}
    db = write_db()
    try:
        umo = cur_umo(db)
        rec = kv(db, 'lock_code:' + umo, {}) or {}
        want = str(rec.get('code') or '')
        ts = float(rec.get('ts') or 0)
        if not want:
            return {'ok': False, 'line': '先跟我要密码。'}
        if time.time() - ts > 600:
            return {'ok': False, 'line': '过期了。重新问我要。'}
        if code != want:
            return {'ok': False, 'line': random.choice(LOCK_LINES_DENY)}
        with db:
            db.execute('insert into kv(k,v) values(?,?) '
                       'on conflict(k) do update set v=excluded.v',
                       ('lock_ok:' + umo, json.dumps(time.time())))
        return {'ok': True, 'line': '……开吧。', 'ttl': 1800}
    finally:
        db.close()


def api_lock_status():
    db = open_db()
    if not db:
        return {'ok': False}
    try:
        umo = cur_umo(db)
        _, alive = _lock_state(db, umo)
        return {'ok': True, 'unlocked': alive}
    finally:
        db.close()


def api_lock_shut():
    db = write_db()
    try:
        umo = cur_umo(db)
        with db:
            db.execute('insert into kv(k,v) values(?,?) '
                       'on conflict(k) do update set v=excluded.v',
                       ('lock_ok:' + umo, json.dumps(0)))
        return {'ok': True, 'unlocked': False}
    finally:
        db.close()


def api_memory_recall(q):
    if MB is None:
        return {'ok': False, 'error': 'no engine'}
    try:
        n = int(q.get('n', [8])[0])
    except (TypeError, ValueError):
        n = 8
    kw = (q.get('q') or [''])[0]
    return {'ok': True, 'query': kw, 'items': MB.recall(kw, n)}


def api_memory_graph():
    if MB is None:
        return {'ok': False, 'error': 'no engine'}
    d = MB.graph_data()
    d['ok'] = True
    d['stats'] = MB.stats()
    # 星图库空但记忆库有内容时，用真实记忆兜底（否则一片黑）
    if not (d.get('nodes') or []):
        mem = _angel_memories()
        if mem:
            nodes = []
            for i, m in enumerate(mem[:80]):
                nodes.append({'id': 'a%d' % i,
                              'text': (m.get('text') or '')[:40],
                              'kind': 'memory',
                              'ts': m.get('ts') or 0,
                              'size': 1})
            d['nodes'] = nodes
            d['edges'] = []
            d['stats'] = {'docs': len(nodes), 'links': 0, 'days': 0}
            d['source'] = 'angel'
    return d


def api_memory_rebuild():
    if MB is None:
        return {'ok': False, 'error': 'no engine'}
    return MB.ingest()


_LIFE_CACHE = {'t': 0.0, 'd': None}


_API_CACHE = {}


def _bust(*keys):
    """写操作之后清掉对应 GET 的缓存，页面立刻能刷出新结果。"""
    for k in keys:
        _API_CACHE.pop(k, None)


def _api_cache(key, ttl, fn):
    """GET 接口的小缓存：同一份数据在 ttl 秒内只算一次。"""
    now = time.time()
    hit = _API_CACHE.get(key)
    if hit and now - hit[0] < ttl:
        return hit[1]
    v = fn()
    _API_CACHE[key] = (now, v)
    return v

def api_life():
    if LP is None:
        return {'ok': False, 'error': 'no engine'}
    import time as _t
    now = _t.time()
    if _LIFE_CACHE['d'] is not None and now - _LIFE_CACHE['t'] < 3:
        return _LIFE_CACHE['d']
    d = LP.current()
    d['stats'] = LP.stats()
    _LIFE_CACHE['d'] = d
    _LIFE_CACHE['t'] = now
    return d


def api_life_trend(q):
    if LP is None:
        return {'ok': False, 'error': 'no engine'}
    try:
        h = int((q.get('h') or ['24'])[0])
    except (TypeError, ValueError):
        h = 24
    return LP.trend(h)


def api_console():
    if CH is None:
        return {'ok': False, 'error': 'no engine'}
    return CH.snapshot()


def api_backup_list():
    if BK is None:
        return {'ok': False, 'error': 'no engine'}
    return {'ok': True, 'items': BK.lst()}


def api_backup_build():
    if BK is None:
        return {'ok': False, 'error': 'no engine'}
    return BK.build()


def api_backup_verify(q):
    if BK is None:
        return {'ok': False, 'error': 'no engine'}
    return BK.verify((q.get('name') or [''])[0])


def api_backup_restore(payload):
    if BK is None:
        return {'ok': False, 'error': 'no engine'}
    return BK.restore(str(payload.get('name') or ''))


def api_backup_prune(payload):
    if BK is None:
        return {'ok': False, 'error': 'no engine'}
    try:
        k = int(payload.get('keep') or 7)
    except (TypeError, ValueError):
        k = 7
    return BK.prune(k)


def api_body():
    body = {}
    try:
        with open(PANEL, encoding='utf-8') as f:
            s = json.load(f)
        body = {
            'needs': s.get('needs') or {},
            'cycle': s.get('cycle') or {},
            'digest': s.get('digest') or {},
            'events': (s.get('events') or [])[:24],
            'minutes': round(float(s.get('minutes') or 0), 1),
            'day': s.get('day'),
            'energy': s.get('energy'),
            # 面板 11-29 新增了泌乳，这边跟上，不然物品柜看不到这一块
            'lactation': s.get('lactation') or {},
            'cavity': s.get('cavity') or {},
            'pregnancy': s.get('pregnancy') or {},
        }
    except Exception:
        body = {'error': 'panel state unavailable'}
    db = open_db()
    if db:
        umo = cur_umo(db)
        body['mood'] = kv(db, 'mood:' + umo, {}) or {}
        body['aff'] = kv(db, 'aff:' + umo, {}) or {}
        body['her_world'] = kv(db, 'her_world:' + umo, {}) or {}
        db.close()
    return body


def api_search(q, limit=80):
    """在她所有写过、记住、说过的东西里找一句话。"""
    q = str(q or '').strip()
    out = {'q': q, 'items': [], 'total': 0}
    if not q:
        return out
    low = q.lower()
    hits = []

    db = open_db()
    if db is not None:
        for a in rows(db, 'select id,title,body,kind,ts from diary'):
            blob = (str(a.get('title') or '') + ' ' + str(a.get('body') or '')).lower()
            if low in blob:
                hits.append({'kind': 'diary', 'kind_cn': '日记',
                             'title': a.get('title') or '', 'text': a.get('body') or '',
                             'ts': a.get('ts'), 'ts_cn': fmt_ts(a.get('ts'))})
        _srch = rows(db, 'select id,role,text,ts from turns '
                         'where text not like "（%" order by ts desc limit 400')
        _srch += rows(db, 'select archive_id id,role,text,ts from turn_archive '
                          'where text not like "（%" order by ts desc limit 600')
        for t in _srch:
            if low in str(t.get('text') or '').lower():
                who = '他说' if t.get('role') == 'user' else '我回'
                hits.append({'kind': 'chat', 'kind_cn': who,
                             'title': who, 'text': t.get('text'),
                             'ts': t.get('ts'), 'ts_cn': fmt_ts(t.get('ts'))})
        for t in rows(db, 'select id,text,ts from turns '
                         'where text like "（发了一条说说）%" limit 200'):
            body = str(t.get('text') or '').replace('（发了一条说说）', '').strip()
            if low in body.lower():
                hits.append({'kind': 'qzone', 'kind_cn': '说说', 'title': '说说',
                             'text': body, 'ts': t.get('ts'),
                             'ts_cn': fmt_ts(t.get('ts'))})
        db.close()

    for m in _angel_memories():
        blob = (m.get('text') or '') + ' ' + (m.get('reason') or '')
        if low in blob.lower():
            hits.append({'kind': 'memory', 'kind_cn': '记忆',
                         'title': '记住了', 'text': m.get('text'),
                         'ts': m.get('ts'), 'ts_cn': m.get('ts_cn'),
                         'extra': m.get('reason') or ''})

    _hs = set()
    _uniq = []
    for h in hits:
        k = (h.get('kind'), round(float(h.get('ts') or 0), 2),
             str(h.get('text') or '')[:80])
        if k in _hs:
            continue
        _hs.add(k)
        _uniq.append(h)
    _uniq.sort(key=lambda x: float(x.get('ts') or 0), reverse=True)
    out['items'] = _uniq[:limit]
    out['total'] = len(_uniq)
    return out


KIND_LABEL = {
    'diary': '日记', 'qzone': '说说', 'memory': '记忆',
    'chat': '对话', 'body': '身上', 'note': '随手记',
}


def api_timeline(limit=80):
    """她这一天、这些天到底发生了什么，一条流看完。

    数据散在日记 / 说说 / 记忆 / 对话 / 面板事件五处，
    各自看都要切页面；这里按时间合成一条。
    """
    db = open_db()
    items = []

    seen_at = set()

    def add(ts, kind, title, text, extra=None):
        try:
            ts = float(ts or 0)
        except (TypeError, ValueError):
            return
        if ts <= 0:
            return
        # turns 和 turn_archive 会同时存在同一批消息（折叠过但没删干净），
        # 不去重的话时间线里每句话出现两次。
        _k = (kind, round(ts, 2), str(text or title or '')[:80])
        if _k in seen_at:
            return
        seen_at.add(_k)
        items.append({
            'ts': ts,
            'ts_cn': fmt_ts(ts),
            'day': datetime.fromtimestamp(ts, CST).strftime('%Y-%m-%d'),
            'hm': datetime.fromtimestamp(ts, CST).strftime('%H:%M'),
            'kind': kind,
            'kind_cn': KIND_LABEL.get(kind, kind),
            'title': str(title or '')[:60],
            'text': str(text or '')[:95],
            'extra': extra or '',
        })

    if db is not None:
        for a in rows(db, 'select id,day,title,body,kind,ts from diary'):
            base = str(a.get('kind') or '').split('-')[0]
            add(a.get('ts'), 'diary', a.get('title') or ('第 %d 篇' % (a.get('id') or 0)),
                a.get('body') or '',
                {'note': '随手记', 'story': '我们的故事', 'letter': '信',
                 'whisper': '悄悄话'}.get(base, ''))
        _qzs = rows(db, "select id,text,ts from turns "
                        "where text like '（发了一条说说）%'")
        _qzs += rows(db, "select archive_id id,text,ts from turn_archive "
                         "where text like '（发了一条说说）%'")
        for q in _qzs:
            add(q.get('ts'), 'qzone', '发了一条说说',
                str(q.get('text') or '').replace('（发了一条说说）', '').strip())
        # turns 只留最近二十几条，更早的都在 turn_archive（永不删）。
        # 两段一起读，时间线才是完整的。
        _chat = rows(db, 'select id,role,text,ts from turns '
                         "where text not like '（%' order by ts desc limit 80")
        _chat += rows(db, 'select archive_id id,role,text,ts from turn_archive '
                          "where text not like '（%' order by ts desc limit 300")
        for t in _chat:
            if t.get('role') == 'user':
                add(t.get('ts'), 'chat', '他说', t.get('text'))
            else:
                add(t.get('ts'), 'chat', '我回', t.get('text'))
        db.close()

    for m in _angel_memories():
        add(m.get('ts'), 'memory', '记住了', m.get('text'), m.get('reason') or '')

    items.sort(key=lambda x: float(x.get('ts') or 0), reverse=True)
    items = items[:limit]
    groups = []
    cur = None
    for it in items:
        day = it.get('day') or ''
        if cur is None or cur.get('day') != day:
            cur = {'day': day, 'items': []}
            groups.append(cur)
        cur['items'].append(it)
    return {'items': items, 'groups': groups, 'total': len(items)}


def _umi():
    db = open_db()
    if db is None:
        return 'qq:FriendMessage:1758850869'
    u = cur_umo(db)
    db.close()
    return u


def api_diary_add(payload):
    """他代她补一篇，或者留一段话给她。"""
    body = str(payload.get('body') or '').strip()
    if not body:
        return {'ok': False, 'error': '正文是空的'}
    title = str(payload.get('title') or '').strip()[:80]
    kind = str(payload.get('kind') or 'note').strip()
    kind = re.sub(r'[^a-z]', '', kind.lower()) or 'note'
    # diary 有 UNIQUE(umo, day, kind)，同一天同类只能一条。
    # 带上时分秒，一天写几篇都不会撞。
    # 用毫秒级 + 随机后缀，同一秒连写也不会撞 UNIQUE(umo,day,kind)
    stamp = '%s%03d%02d' % (time.strftime('%H%M%S'),
                            int(time.time() * 1000) % 1000,
                            int(time.time() * 1000000) % 100)
    try:
        db = write_db()
        with db:
            db.execute(
                'INSERT INTO diary(umo,day,title,body,mood,ts,seen,kind) '
                'VALUES(?,?,?,?,?,?,?,?)',
                (_umi(), today(), title or '我写的', body[:4000],
                 '', time.time(), 0, '%s-manual-%s' % (kind, stamp)))
        db.close()
    except Exception as e:
        return {'ok': False, 'error': type(e).__name__}
    return {'ok': True}


def api_memory_add(payload):
    """直接告诉她一件事，让她记住。"""
    text = str(payload.get('text') or '').strip()
    if not text:
        return {'ok': False, 'error': '内容是空的'}
    try:
        db = write_db()
        with db:
            db.execute(
                'INSERT INTO memories(umo,text,kind,source,confidence,ts,hits,last_hit,dead) '
                'VALUES(?,?,?,?,?,?,?,?,?)',
                (_umi(), text[:500], 'manual', 'owner', 1.0, time.time(), 0, 0, 0))
        db.close()
    except Exception as e:
        return {'ok': False, 'error': type(e).__name__}
    return {'ok': True}


def api_qzone():
    """说说：潮汐本地写的 + 以前 QQ 空间抓的，合成一条流。"""
    items = []
    try:
        if CB is not None:
            for x in reversed(CB.qzone_posts()):
                items.append({'ts': x.get('ts'),
                              'ts_cn': x.get('ts_cn') or '',
                              'text': x.get('text') or '',
                              'src': 'local'})
    except Exception:
        pass
    try:
        old = _api_qzone_legacy() or {}
        for x in (old.get('items') or []):
            x = dict(x)
            x['src'] = x.get('src') or 'qzone'
            items.append(x)
    except Exception:
        pass
    items.sort(key=lambda x: float(x.get('ts') or 0), reverse=True)
    return {'items': items, 'total': len(items),
            'source': 'local' if items else 'none'}


def api_qzone_post():
    if CB is None:
        return {'ok': False, 'error': 'no bridge'}
    try:
        return CB.qzone_write()
    except Exception as e:
        return {'ok': False, 'error': str(e)[:80]}


def _api_qzone_legacy():
    # 优先用插件抓到的真实空间说说（跟 QQ 上看到的一致）
    try:
        _p = ('/opt/astrbot/data/plugin_data/astrbot_plugin_fishgirl_brain'
              '/qzone_feed.json')
        with open(_p, encoding='utf-8') as _f:
            _d = json.load(_f)
        _live = []
        for _it in (_d.get('items') or []):
            _txt = str(_it.get('content') or '').strip()
            if not _txt:
                continue
            _live.append({'ts': None, 'ts_cn': '',
                          'text': _txt,
                          'likes': _it.get('likenum') or 0,
                          'cmtnum': _it.get('cmtnum') or 0,
                          'tid': _it.get('tid') or ''})
        if _live:
            return {'items': _live, 'source': 'qzone',
                    'fetched_at': _d.get('ts')}
    except Exception:
        pass
    db = open_db()
    if db is None:
        return {'items': []}
    umo = cur_umo(db)
    # 说说的记录也会被折进 archive，两段都要读
    _qz = rows(db, "select id,role,text,ts from turns "
                    "where text like '（发了一条说说）%' order by ts desc limit 40")
    _qz += rows(db, "select archive_id id,role,text,ts from turn_archive "
                     "where text like '（发了一条说说）%' order by ts desc limit 80")
    out = []
    _seen = set()
    for it in _qz:
        t = str(it.get('text') or '').replace('（发了一条说说）', '').strip()
        k = (round(float(it.get('ts') or 0), 2), t[:80])
        if k in _seen:
            continue
        _seen.add(k)
        out.append({'ts': it.get('ts'), 'ts_cn': fmt_ts(it.get('ts')), 'text': t})
    out.sort(key=lambda x: float(x.get('ts') or 0), reverse=True)
    db.close()
    return {'items': out}


# ------------------------------------------------------------------ HTTP
_HITS = {}


RATE_LIMIT = 1500   # 面板自身每 250ms 轮一次状态，240 太紧会把自己限流


def rate_ok(ip, path=''):
    # 生理面板是本地同源转发，走自己的节奏，不占这个配额
    if path.startswith('/physio/'):
        return True
    slot = int(time.time() // 60)
    key = (ip, slot)
    _HITS[key] = _HITS.get(key, 0) + 1
    if _HITS[key] > RATE_LIMIT:
        return False
    if len(_HITS) > 4000:
        for k in [x for x in list(_HITS) if x[1] < slot - 2]:
            _HITS.pop(k, None)
    return _HITS[key] <= 600



def _llbot_loginfo():
    """从 llbot 的日志里挖掉线信息: 最近一次被踢 / 二维码开刷时间 / 今天被踢几次。"""
    import glob
    d = '/opt/llbot/llbot_config/logs'
    try:
        files = sorted(glob.glob(os.path.join(d, 'llbot-*.log')), key=os.path.getmtime)[-2:]
    except Exception:
        return {}
    first_qr = None
    last_kick = None
    kicks_today = 0
    today = time.strftime('%Y-%m-%d')
    for f in files:
        is_newest = (f == files[-1])
        try:
            with io.open(f, encoding='utf-8', errors='replace') as fh:
                for line in fh:
                    ts = line[:19]
                    if is_newest and first_qr is None and '二维码文件已保存' in line:
                        first_qr = ts
                    if ('Kick' in line and '下线通知' in line) or 'KickNT' in line:
                        last_kick = ts
                        if ts[:10] == today:
                            kicks_today += 1
        except Exception:
            continue
    if last_kick and (first_qr is None or last_kick > first_qr):
        since = last_kick
    else:
        since = first_qr
    return {'last_kick': last_kick, 'qr_since': first_qr,
            'offline_since': since, 'kicks_today': kicks_today}


def api_llbot():
    out = {'ok': True, 'qr_page': '/a/ed1d4aa0dd/qr.html', 'online': False}
    try:
        import console_hub as _ch
        ok, err = _ch._llbot_qq()
        out['online'] = bool(ok)
        out['error'] = err
    except Exception as e:
        out['error'] = type(e).__name__
    try:
        out.update(_llbot_loginfo())
    except Exception:
        pass
    try:
        out['session_file'] = os.path.exists('/opt/llbot/llbot_config/qq-session-3873067597.json')
    except Exception:
        pass
    return out


class Handler(BaseHTTPRequestHandler):
    protocol_version = 'HTTP/1.1'
    server_version = 'FishBook/1.0'

    def ip(self):
        # 经 nginx 反代时 client_address 恒为 127.0.0.1，限流会互相打死
        return (self.headers.get('X-Real-IP')
                or self.headers.get('X-Forwarded-For', '').split(',')[0].strip()
                or self.client_address[0])

    def log_message(self, *a):
        pass


    def _send_cached(self, obj, secs=5):
        return self._send(200, obj, cache_header='private, max-age=%d' % secs)

    def _send(self, code, body, ctype='application/json; charset=utf-8', cache=0,
              cache_header=None, headers=None):
        if isinstance(body, (dict, list)):
            body = json.dumps(body, ensure_ascii=False).encode('utf-8')
        elif isinstance(body, str):
            body = body.encode('utf-8')
        self.send_response(code)
        self.send_header('Content-Type', ctype)
        self.send_header('Content-Length', str(len(body)))
        if cache_header:
            self.send_header('Cache-Control', cache_header)
        else:
            self.send_header('Cache-Control', 'no-store' if not cache else 'max-age=%d' % cache)
        for _k, _v in (headers or []):
            self.send_header(_k, _v)
        self.send_header('Referrer-Policy', 'no-referrer')
        self.send_header('X-Frame-Options', 'SAMEORIGIN')
        self.end_headers()
        try:
            self.wfile.write(body)
        except Exception:
            pass

    def _serve_backup(self, q):
        """整包下载。只允许 backups 目录里的 .tar.gz，防穿越。"""
        name = os.path.basename((q.get('name') or [''])[0])
        if not name.endswith('.tar.gz'):
            return self._send(400, {'error': 'bad name'})
        root = os.path.realpath('/opt/fishbook/backups')
        full = os.path.realpath(os.path.join(root, name))
        if not full.startswith(root + os.sep) or not os.path.isfile(full):
            return self._send(404, {'error': 'not found'})
        size = os.path.getsize(full)
        self.send_response(200)
        self.send_header('Content-Type', 'application/gzip')
        self.send_header('Content-Disposition',
                         'attachment; filename="%s"' % name)
        self.send_header('Content-Length', str(size))
        self.send_header('Cache-Control', 'no-store')
        self.end_headers()
        try:
            with open(full, 'rb') as fp:
                shutil.copyfileobj(fp, self.wfile)
        except Exception:
            pass

    def _static(self, rel):
        rel = rel.lstrip('/')
        if not rel:
            rel = 'index.html'
        p = os.path.normpath(os.path.join(WEB, rel))
        if not p.startswith(WEB) or not os.path.isfile(p):
            self._send(404, {'error': 'not found'})
            return
        ct = mimetypes.guess_type(p)[0] or 'application/octet-stream'
        if p.endswith('.webmanifest'):
            ct = 'application/manifest+json; charset=utf-8'
        if ct.startswith('text/') or ct.startswith('application/json'):
            ct += '; charset=utf-8'
        try:
            _st = os.stat(p)
            et = '"%x-%x"' % (int(_st.st_mtime), _st.st_size)
        except OSError:
            et = '' 
        inm = self.headers.get('If-None-Match') or ''
        if et and inm == et:
            try:
                self.send_response(304)
                self.send_header('ETag', et)
                self.send_header('Cache-Control', 'no-cache')
                self.end_headers()
            except Exception:
                pass
            return
        try:
            with open(p, 'rb') as f:
                data = f.read()
        except Exception:
            self._send(404, {'error': 'not found'})
            return
        _shell = p.endswith(('.html', '.css', '.js', '.webmanifest'))
        _hdrs = [('ETag', et)] if et else []
        if _shell:
            # 外壳不许缓存：改一次就该看到一次，别让旧页面一直挂着
            _hdrs.append(('Clear-Site-Data', '"cache"'))
        self._send(200, data, ct,
                   cache_header='no-store' if _shell else 'no-cache',
                   headers=_hdrs)

    # ---- 生理面板（xyw_panel，容器内 8856）整块转发 ----
    def _physio(self, rest, method='GET'):
        url = physio_up() + '/' + rest
        data = None
        if method == 'POST':
            try:
                n = int(self.headers.get('Content-Length') or 0)
            except (TypeError, ValueError):
                n = 0
            data = self.rfile.read(n) if n > 0 else b''
        req = urllib.request.Request(url, data=data, method=method)
        ct = self.headers.get('Content-Type')
        if ct:
            req.add_header('Content-Type', ct)
        low = rest.lower().split('?')[0]
        _ct = None
        if low.endswith(('.mjs', '.js')):
            _ct = 'text/javascript; charset=utf-8'
        elif low.endswith('.css'):
            _ct = 'text/css; charset=utf-8'
        elif low.endswith('.json'):
            _ct = 'application/json; charset=utf-8'
        elif low.endswith('.moc3'):
            # .moc3 上游给的是 octet-stream，nginx 的 gzip_types 不认，
            # 16.5MB 明文发出去。它其实能压 43%（gzip 后 9.5MB）。
            # 给一个专属类型，让 nginx 只对它压，不牵连 webm 这类已压缩视频。
            _ct = 'application/x-moc3'

        # 分级缓存：模型和贴图是最占带宽的（moc3 16MB + 贴图 8MB），
        # 而且几乎不变；不给长缓存，用户每次进来都要重下 20 多兆。
        # js/css 容易被面板更新，保持 1 小时。
        _ch = None
        if '/api/' not in rest:
            if 'model/' in rest:
                _ch = 'public, max-age=604800'      # 7 天：moc3 / 贴图 / 动作
            elif 'assets/' in rest:
                _ch = 'public, max-age=86400'       # 1 天：界面图
            elif 'audio/' in rest:
                _ch = 'public, max-age=86400'       # 1 天：语音
            elif rest.endswith(('.mjs', '.js', '.css')):
                # 面板代码会改（今天改过 avatar.mjs），1 小时缓存会让改动迟迟不生效。
                # 用 no-cache：浏览器每次带 If-None-Match 来问，没变就是 304，很便宜。
                _ch = 'no-cache'
        elif low.endswith(('.mjs', '.js', '.css')):
            _ch = 'public, max-age=3600'
        try:
            with urllib.request.urlopen(req, timeout=25) as r:
                body = r.read()
                self._send(getattr(r, 'status', 200) or 200, body,
                           _ct or r.headers.get('Content-Type') or 'application/octet-stream',
                           cache_header=_ch)
        except urllib.error.HTTPError as e:
            try:
                body = e.read()
            except Exception:
                body = b''
            self._send(e.code, body, e.headers.get('Content-Type') or 'text/plain')
        except Exception:
            self._send(502, {'error': 'physio upstream down'})

    def _stream_json(self, gen):
        """NDJSON 流式输出：每行一个 JSON，写完关连接。"""
        try:
            self.send_response(200)
            self.send_header('Content-Type', 'application/x-ndjson; charset=utf-8')
            self.send_header('Cache-Control', 'no-cache, no-store')
            self.send_header('X-Accel-Buffering', 'no')
            self.send_header('Connection', 'close')
            self.end_headers()
        except Exception:
            return
        try:
            for item in gen:
                try:
                    payload = json.dumps(item, ensure_ascii=False)
                except Exception:
                    continue
                self.wfile.write((payload + '\n').encode('utf-8'))
                self.wfile.flush()
        except Exception:
            pass
        self.close_connection = True

    def do_POST(self):
        if not rate_ok(self.ip(), urllib.parse.urlsplit(self.path).path):
            return self._send(429, {'error': 'too many requests'})
        path = urllib.parse.urlsplit(self.path).path
        if path.startswith('/physio/'):
            return self._physio(path[len('/physio/'):], 'POST')
        if path == '/api/lock/ask':
            return self._send(200, api_lock_ask())
        if path == '/api/lock/off':
            return self._send(200, api_lock_shut())
        if path == '/api/lock/check':
            try:
                n = int(self.headers.get('Content-Length') or 0)
            except (TypeError, ValueError):
                n = 0
            if n <= 0 or n > 4096:
                return self._send(400, {'ok': False, 'error': 'bad body'})
            try:
                payload = json.loads(self.rfile.read(n) or b'{}')
            except Exception:
                return self._send(400, {'ok': False, 'error': 'bad json'})
            out = api_lock_check(payload if isinstance(payload, dict) else {})
            return self._send(200 if out.get('ok') else 400, out)
        if path == '/api/chat/sticker':
            if CB is None:
                return self._send(500, {'ok': False})
            try:
                n = int(self.headers.get('Content-Length') or 0)
            except (TypeError, ValueError):
                n = 0
            if n <= 0 or n > 4096:
                return self._send(400, {'ok': False, 'error': 'bad body'})
            try:
                payload = json.loads(self.rfile.read(n) or b'{}')
            except Exception:
                return self._send(400, {'ok': False, 'error': 'bad json'})
            return self._send(200, CB.send_sticker((payload or {}).get('name')))
        if path == '/api/qzone/post':
            try:
                n = int(self.headers.get('Content-Length') or 0)
                if n:
                    self.rfile.read(n)
            except Exception:
                pass
            return self._send(200, api_qzone_post())
        if path == '/api/chat/activity':
            try:
                n=int(self.headers.get('Content-Length') or 0)
                if not 0<n<=64:raise ValueError()
                payload=json.loads(self.rfile.read(n))
                if not isinstance(payload,dict) or set(payload)!={'category'}:raise ValueError()
                if not CB.note_activity(payload['category']):raise ValueError()
            except (ValueError,TypeError,AttributeError):
                return self._send(400,{'ok':False})
            return self._send(200,{'ok':True})
        if path == '/api/chat/cfg':
            if CB is None:
                return self._send(500, {'ok': False})
            try:
                n = int(self.headers.get('Content-Length') or 0)
            except (TypeError, ValueError):
                n = 0
            if n <= 0 or n > 8192:
                return self._send(400, {'ok': False, 'error': 'bad body'})
            try:
                payload = json.loads(self.rfile.read(n) or b'{}')
            except Exception:
                return self._send(400, {'ok': False, 'error': 'bad json'})
            return self._send(200, {'ok': True, 'cfg': CB.cfg_set(payload or {})})
        if path == '/api/chat/regen':
            if CB is None:
                return self._send(500, {'ok': False, 'error': 'chat_bridge 没加载'})
            out = CB.regen()
            return self._send(200 if out.get('ok') else 400, out)
        if path == '/api/chat/drop':
            if CB is None:
                return self._send(500, {'ok': False, 'error': 'chat_bridge 没加载'})
            try:
                n = int(self.headers.get('Content-Length') or 0)
            except (TypeError, ValueError):
                n = 0
            if n <= 0 or n > 4096:
                return self._send(400, {'ok': False, 'error': 'bad body'})
            try:
                payload = json.loads(self.rfile.read(n) or b'{}')
            except Exception:
                return self._send(400, {'ok': False, 'error': 'bad json'})
            return self._send(200, CB.drop((payload or {}).get('id') or 0))
        if path == '/api/chat/stream':
            if CB is None:
                return self._send(500, {'ok': False})
            try:
                n = int(self.headers.get('Content-Length') or 0)
            except (TypeError, ValueError):
                n = 0
            if n <= 0 or n > 65536:
                return self._send(400, {'ok': False, 'error': 'bad body'})
            try:
                payload = json.loads(self.rfile.read(n) or b'{}')
            except Exception:
                return self._send(400, {'ok': False, 'error': 'bad json'})
            _pl = payload or {}

            def _gen():
                try:
                    for kind, data in CB.ask_stream(_pl.get('text') or '',
                                                    _pl.get('media') or [], _pl.get('moment')):
                        if kind == 'delta':
                            yield {'d': data}
                        elif kind == 'stage':
                            yield {'stage':data}
                        elif kind == 'img':
                            yield {'i': data}
                        else:
                            yield {'done': data}
                            break
                except Exception as e:
                    yield {'done': {'ok': False,
                                    'error': '%s: %s' % (type(e).__name__, e)}}

            events = CHAT_REQUESTS.stream(_pl.get('request_id'), _pl.get('text') or '', _pl.get('media') or [], _gen)
            return self._stream_json(events)
        if path == '/api/chat/upload':
            if CB is None:
                return self._send(500, {'ok': False, 'error': 'chat_bridge 没加载'})
            try:
                n = int(self.headers.get('Content-Length') or 0)
            except (TypeError, ValueError):
                n = 0
            if n <= 0 or n > 24 * 1024 * 1024:
                return self._send(400, {'ok': False, 'error': 'too big'})
            try:
                payload = json.loads(self.rfile.read(n) or b'{}')
            except Exception:
                return self._send(400, {'ok': False, 'error': 'bad json'})
            raw = (payload or {}).get('data') or ''
            if ',' in raw[:64] and str(raw).startswith('data:'):
                raw = raw.split(',', 1)[1]
            try:
                blob = base64.b64decode(raw)
            except Exception:
                return self._send(400, {'ok': False, 'error': 'bad base64'})
            if not blob:
                return self._send(400, {'ok': False, 'error': 'empty'})
            out = CB.upload(payload.get('name') or 'upload.png', blob,
                            payload.get('ctype') or 'image/png')
            return self._send(200 if out.get('ok') else 400, out)
        if path == '/api/chat':
            if CB is None:
                return self._send(500, {'ok': False, 'error': 'chat_bridge 没加载'})
            try:
                n = int(self.headers.get('Content-Length') or 0)
            except (TypeError, ValueError):
                n = 0
            if n <= 0 or n > 65536:
                return self._send(400, {'ok': False, 'error': 'bad body'})
            try:
                payload = json.loads(self.rfile.read(n) or b'{}')
            except Exception:
                return self._send(400, {'ok': False, 'error': 'bad json'})
            _pl = payload or {}
            out = CB.ask(_pl.get('text') or '', _pl.get('media') or [], _pl.get('moment'))
            return self._send(200 if out.get('ok') else 502, out)
        if path == '/api/chat/reset':
            if CB is None:
                return self._send(500, {'ok': False, 'error': 'chat_bridge 没加载'})
            result = CB.reset()
            if result.get('ok'):
                CHAT_REQUESTS.clear()
            return self._send(200, result)
        if path == '/api/backup/build':
            return self._send(200, api_backup_build())
        if path == '/api/backup/restore':
            return self._send(200, api_backup_restore(body))
        if path == '/api/backup/prune':
            return self._send(200, api_backup_prune(body))
        if path == '/api/memory/rebuild':
            return self._send(200, api_memory_rebuild())
        if path == '/api/fit':
            try:
                n = int(self.headers.get('Content-Length') or 0)
            except (TypeError, ValueError):
                n = 0
            if n <= 0 or n > 8192:
                return self._send(400, {'ok': False, 'error': 'bad body'})
            try:
                payload = json.loads(self.rfile.read(n) or b'{}')
            except Exception:
                return self._send(400, {'ok': False, 'error': 'bad json'})
            out = api_fit_save(payload if isinstance(payload, dict) else {})
            _bust('wardrobe', 'overview')
            return self._send(200 if out.get('ok') else 400, out)
        if path == '/api/wardrobe/wear':
            try:
                n = int(self.headers.get('Content-Length') or 0)
            except (TypeError, ValueError):
                n = 0
            if n <= 0 or n > 8192:
                return self._send(400, {'ok': False, 'error': 'bad body'})
            try:
                payload = json.loads(self.rfile.read(n) or b'{}')
            except Exception:
                return self._send(400, {'ok': False, 'error': 'bad json'})
            out = api_wardrobe_wear(payload if isinstance(payload, dict) else {})
            _bust('wardrobe', 'overview', 'timeline')
            return self._send(200 if out.get('ok') else 400, out)
        if path in ('/api/diary/add', '/api/memory/add'):
            try:
                n = int(self.headers.get('Content-Length') or 0)
            except (TypeError, ValueError):
                n = 0
            if n <= 0 or n > 65536:
                return self._send(400, {'ok': False, 'error': 'bad body'})
            try:
                payload = json.loads(self.rfile.read(n) or b'{}')
            except Exception:
                return self._send(400, {'ok': False, 'error': 'bad json'})
            fn = api_diary_add if path == '/api/diary/add' else api_memory_add
            out = fn(payload if isinstance(payload, dict) else {})
            return self._send(200 if out.get('ok') else 400, out)
        return self._send(404, {'error': 'not found'})

    def do_GET(self):
        if not rate_ok(self.ip(), urllib.parse.urlsplit(self.path).path):
            return self._send(429, {'error': 'too many requests'})
        path = urllib.parse.urlsplit(self.path).path
        if path.startswith('/physio/'):
            return self._physio(path[len('/physio/'):], 'GET')
        if path == '/physio':
            return self._send(302, b'', 'text/plain')
        if path == '/api/overview':
            return self._send(200, api_overview())
        if path == '/api/diary':
            return self._send_cached(_api_cache('diary', 10, api_diary), 3)
        if path == '/api/timeline':
            return self._send_cached(_api_cache('timeline', 10, api_timeline), 3)
        if path == '/api/search':
            q = urllib.parse.parse_qs(urllib.parse.urlsplit(self.path).query).get('q', [''])[0]
            return self._send(200, api_search(q))
        if path == '/api/memory':
            return self._send_cached(_api_cache('memory', 15, api_memory), 3)
        if path == '/api/sticker/list':
            q = urllib.parse.parse_qs(urllib.parse.urlsplit(self.path).query)
            return self._send_cached(api_sticker_list(q), 30)
        if path == '/api/album':
            return self._send_cached(_api_cache('album', 45, api_album), 10)
        if path == '/api/lock':
            return self._send(200, api_lock_status())
        if path == '/api/backup/list':
            return self._send(200, api_backup_list())
        if path == '/api/backup/verify':
            return self._send(200, api_backup_verify(urllib.parse.parse_qs(
                urllib.parse.urlsplit(self.path).query)))
        if path == '/api/backup/download':
            return self._serve_backup(urllib.parse.parse_qs(
                urllib.parse.urlsplit(self.path).query))
        if path == '/api/chat/boot':
            if CB is None:
                return self._send(500, {'ok': False})
            q = urllib.parse.parse_qs(urllib.parse.urlsplit(self.path).query)
            try:
                n = int((q.get('n') or ['60'])[0] or 60)
            except ValueError:
                n = 60
            after = (q.get('after') or [''])[0]
            out = {'ok': True}
            try:
                out['items'] = CB.history(n, None, after or None)
            except Exception as e:
                out['items'] = []
                out['err'] = str(e)[:80]
            try:
                out['stats'] = CB.today_stats()
            except Exception:
                out['stats'] = {}
            try:
                pl = CB.place_now() or {}
                out['place'] = pl.get('place') or ''
                out['slot'] = pl.get('when') or ''
            except Exception:
                pass
            try:
                out['cfg'] = CB.cfg_get()
            except Exception:
                out['cfg'] = {}
            return self._send(200, out)
        if path == '/api/chat/history':
            if CB is None:
                return self._send(500, {'ok': False, 'error': 'chat_bridge 没加载'})
            q = urllib.parse.parse_qs(urllib.parse.urlsplit(self.path).query)
            try:
                n = int((q.get('n') or ['120'])[0] or 120)
            except ValueError:
                n = 120
            before = (q.get('before') or [''])[0]
            after = (q.get('after') or [''])[0]
            return self._send(200, {'ok': True,
                                    'items': CB.history(n, before or None,
                                                        after or None)})
        if path == '/api/chat/cfg':
            if CB is None:
                return self._send(500, {'ok': False})
            return self._send(200, {'ok': True, 'cfg': CB.cfg_get()})
        if path == '/api/chat/stats':
            if CB is None:
                return self._send(500, {'ok': False})
            try:
                return self._send(200, CB.today_stats())
            except Exception as e:
                return self._send(200, {'ok': False, 'error': str(e)})
        if path == '/api/chat/day':
            if CB is None:
                return self._send(500, {'ok': False})
            try:
                line = CB.day_line() or ''
                line = line.replace('[你今天大概的样子]', '').strip()
                if line.endswith('被问到就说具体一点，没被问就别念日程。'):
                    line = line[:-len('被问到就说具体一点，没被问就别念日程。')].strip()
                _pl = {}
                try:
                    _pl = CB.place_now()
                except Exception:
                    _pl = {}
                return self._send(200, {'ok': True, 'day': line,
                                        'activity': _pl.get('doing') or '',
                                        'place': _pl.get('place') or '',
                                        'slot': _pl.get('when') or ''})
            except Exception as e:
                return self._send(200, {'ok': False, 'error': str(e)})
        if path == '/api/chat/ctx':
            if CB is None:
                return self._send(500, {'ok': False})
            try:
                return self._send(200, {'ok': True, 'ctx': CB.outfit_line(),
                                        'ctx_all': CB.context_all()})
            except Exception as e:
                return self._send(200, {'ok': False, 'err': '%s: %s' % (type(e).__name__, e)})
        if path == '/api/chat/search':
            if CB is None:
                return self._send(500, {'ok': False, 'error': 'chat_bridge 没加载'})
            q = urllib.parse.parse_qs(urllib.parse.urlsplit(self.path).query)
            kw = (q.get('q') or [''])[0]
            return self._send(200, {'ok': True, 'items': CB.search(kw)})
        if path == '/api/chat/export':
            if CB is None:
                return self._send(500, {'ok': False, 'error': 'chat_bridge 没加载'})
            _q = urllib.parse.parse_qs(urllib.parse.urlsplit(self.path).query)
            if (_q.get('md') or [''])[0] in ('1', 'true', 'md'):
                _parts = [x for x in path.split('/') if x]
                _pref = ''
                if len(_parts) >= 2 and _parts[0] == 'a':
                    _pref = '/a/' + _parts[1]
                _host = self.headers.get('Host') or '47.117.79.159'
                md = CB.export_md(base='http://' + _host + _pref)
                data = ('\ufeff' + md).encode('utf-8')
                return self._send(200, data, 'text/markdown; charset=utf-8')
            txt = CB.export_text()
            data = ('\ufeff' + txt).encode('utf-8')
            return self._send(200, data, 'text/plain; charset=utf-8')
        if path == '/api/chat/tts':
            if CB is None:
                return self._send(500, {'ok': False, 'error': 'chat_bridge 没加载'})
            q = urllib.parse.parse_qs(urllib.parse.urlsplit(self.path).query)
            txt = (q.get('t') or [''])[0]
            if not txt:
                return self._send(400, {'error': 'no text'})
            _v = (q.get('v') or [''])[0] or None
            _r = (q.get('r') or [''])[0] or None
            data, ct = CB.tts(txt, _v, _r)
            if not data:
                return self._send(502, {'error': 'tts failed'})
            return self._send(200, data, ct, cache=86400)
        if path == '/api/chat/img':
            if CB is None:
                return self._send(500, {'ok': False, 'error': 'chat_bridge 没加载'})
            q = urllib.parse.parse_qs(urllib.parse.urlsplit(self.path).query)
            aid = (q.get('id') or [''])[0]
            if not aid:
                return self._send(400, {'error': 'no id'})
            try:
                w = int((q.get('w') or ['0'])[0] or 0)
            except ValueError:
                w = 0
            data, ct = CB.fetch_attachment_sized(aid, w)
            if not data:
                return self._send(404, {'error': 'not found'})
            return self._send(200, data, ct, cache=86400)
        if path == '/api/console':
            return self._send_cached(_api_cache('console', 5, api_console), 3)
        if path == '/api/llbot':
            return self._send(200, api_llbot())
        if path == '/api/life':
            return self._send(200, api_life())
        if path == '/api/life/trend':
            return self._send(200, api_life_trend(urllib.parse.parse_qs(
                urllib.parse.urlsplit(self.path).query)))
        if path == '/api/memory/graph':
            return self._send(200, api_memory_graph())
        if path == '/api/memory/recall':
            return self._send(200, api_memory_recall(urllib.parse.parse_qs(
                urllib.parse.urlsplit(self.path).query)))
        if path == '/api/items':
            return self._send(200, api_items())
        if path == '/api/fit':
            return self._send(200, api_fit())
        if path == '/api/wardrobe':
            return self._send_cached(_api_cache('wardrobe', 60, api_wardrobe), 10)
        if path == '/api/body':
            return self._send(200, api_body())
        if path == '/api/qzone/post':
            n = int(self.headers.get('Content-Length') or 0)
            if n:
                self.rfile.read(n)
            return self._send(200, api_qzone_post())
        if path == '/api/qzone':
            return self._send_cached(_api_cache('qzone', 60, api_qzone), 10)
        if path.startswith('/img/'):
            name = urllib.parse.unquote(path[5:])
            p = album_file(name)
            if not p:
                return self._send(404, {'error': 'not found'})
            _q = urllib.parse.parse_qs(urllib.parse.urlsplit(self.path).query)
            try:
                _w = int((_q.get('w') or ['0'])[0] or 0)
            except ValueError:
                _w = 0
            if _w:
                _w = max(64, min(_w, 1600))
                _tb = _thumb_of(p, _w)
                if _tb:
                    return self._send(200, _tb, 'image/webp', cache=86400)
            ct = mimetypes.guess_type(p)[0] or 'application/octet-stream'
            try:
                with open(p, 'rb') as f:
                    data = f.read()
            except Exception:
                return self._send(404, {'error': 'not found'})
            return self._send(200, data, ct, cache=86400)
        return self._static(path)


def main():
    srv = ThreadingHTTPServer((HOST, PORT), Handler)
    print('fishbook listening on %s:%d' % (HOST, PORT), flush=True)
    srv.serve_forever()


if __name__ == '__main__':
    main()
