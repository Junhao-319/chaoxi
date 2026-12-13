"""三层记忆存储：短期原文 / 长期记忆片段 / 实体画像。

对应需求 v5 §6：
- 6.1 三层结构
- 6.2 短期压缩（保留最近 N 轮原文，超阈值折叠成摘要）
- 6.3 异步提炼（带时间戳 + 可信度）
- 6.4 检索（向量召回 3-8 条；实体走精确匹配）
- 6.5 衰减淘汰（90 天未命中且非事实类可淘汰；冲突以最新为准）
"""
import json
import hashlib
import zlib
import math
import re
import sqlite3
import time
from pathlib import Path

from .vec import rank
from .delivery_input import provider_error

# 事实类记忆不过期
FACT_KINDS = {'fact', 'profile', 'preference'}
KINDS = {'fact', 'profile', 'preference', 'promise', 'plan', 'mood', 'event'}


class Brain:
    def __init__(self, path):
        Path(path).parent.mkdir(parents=True, exist_ok=True)
        self.db = sqlite3.connect(str(path), check_same_thread=False, timeout=30)
        self.db.row_factory = sqlite3.Row
        # WAL + 忙等待：她说话、记目录、折叠、看图抽取会并发写同一张表，
        # 不加这个就会 sqlite3.OperationalError: database is locked
        try:
            self.db.execute('PRAGMA busy_timeout=30000')
            self.db.execute('PRAGMA synchronous=NORMAL')
        except Exception:
            pass
        self.db.executescript('''
        PRAGMA journal_mode=WAL;
        CREATE TABLE IF NOT EXISTS turns(
            id INTEGER PRIMARY KEY, umo TEXT NOT NULL, role TEXT NOT NULL,
            text TEXT NOT NULL, ts REAL NOT NULL, mid TEXT);
        CREATE INDEX IF NOT EXISTS turns_session ON turns(umo, id);
        CREATE UNIQUE INDEX IF NOT EXISTS turns_mid ON turns(umo, role, mid)
            WHERE mid IS NOT NULL;

        CREATE TABLE IF NOT EXISTS summaries(
            id INTEGER PRIMARY KEY, umo TEXT NOT NULL, text TEXT NOT NULL,
            covers_to INTEGER NOT NULL, ts REAL NOT NULL);

        CREATE TABLE IF NOT EXISTS memories(
            id INTEGER PRIMARY KEY, umo TEXT NOT NULL, text TEXT NOT NULL,
            kind TEXT NOT NULL DEFAULT 'fact', source TEXT NOT NULL DEFAULT 'auto',
            confidence REAL NOT NULL DEFAULT 0.7,
            ts REAL NOT NULL, hits INTEGER NOT NULL DEFAULT 0,
            last_hit REAL NOT NULL DEFAULT 0, dead INTEGER NOT NULL DEFAULT 0,
            UNIQUE(umo, text));

        CREATE TABLE IF NOT EXISTS profile(
            umo TEXT NOT NULL, slot TEXT NOT NULL, value TEXT NOT NULL,
            ts REAL NOT NULL, confidence REAL NOT NULL DEFAULT 0.8,
            PRIMARY KEY(umo, slot));

        CREATE TABLE IF NOT EXISTS events(
            id INTEGER PRIMARY KEY, umo TEXT NOT NULL, day TEXT NOT NULL,
            title TEXT NOT NULL, detail TEXT NOT NULL, ts REAL NOT NULL,
            covers_to INTEGER NOT NULL DEFAULT 0, hits INTEGER NOT NULL DEFAULT 0);
        CREATE INDEX IF NOT EXISTS events_umo ON events(umo, id);

        CREATE TABLE IF NOT EXISTS turn_archive(
            archive_id INTEGER PRIMARY KEY, source_id INTEGER, umo TEXT, role TEXT,
            text TEXT, ts REAL, mid TEXT, UNIQUE(umo,source_id,ts,role));
        CREATE INDEX IF NOT EXISTS archive_session ON turn_archive(umo,archive_id);
        CREATE TABLE IF NOT EXISTS context_archive(
            umo TEXT,digest TEXT,payload BLOB,ts REAL,PRIMARY KEY(umo,digest));
        CREATE TABLE IF NOT EXISTS kv(k TEXT PRIMARY KEY, v TEXT NOT NULL);
        ''')
        self.db.execute('INSERT OR IGNORE INTO turn_archive(source_id,umo,role,text,ts,mid) '
                        'SELECT id,umo,role,text,ts,mid FROM turns')
        self.db.commit()

    # ---------- 通用 kv ----------
    def get(self, key, default=None):
        row = self.db.execute('SELECT v FROM kv WHERE k=?', (key,)).fetchone()
        return json.loads(row[0]) if row else default

    def set(self, key, value):
        self.db.execute('INSERT OR REPLACE INTO kv VALUES(?,?)',
                        (key, json.dumps(value, ensure_ascii=False)))
        self.db.commit()

    def drop(self, key):
        self.db.execute('DELETE FROM kv WHERE k=?', (key,))
        self.db.commit()

    # ---------- 短期：原文 ----------
    def log(self, umo, role, text, mid=None, ts=None):
        text = (text or '').strip()
        if not text:
            return
        cur = self.db.execute(
            'INSERT OR IGNORE INTO turns(umo,role,text,ts,mid) VALUES(?,?,?,?,?)',
            (umo, role, text, ts or time.time(), str(mid) if mid else None))
        row = self.db.execute('SELECT id,ts FROM turns WHERE id=?',
                              (cur.lastrowid,)).fetchone() if cur.rowcount else None
        if row:
            self.db.execute('INSERT OR IGNORE INTO turn_archive(source_id,umo,role,text,ts,mid) VALUES(?,?,?,?,?,?)',
                            (row['id'],umo,role,text,row['ts'],str(mid) if mid else None))
        self.db.commit()

    def archive_contexts(self, umo, contexts):
        if not isinstance(contexts,list):
            return
        for message in contexts:
            raw = json.dumps(message,ensure_ascii=False,sort_keys=True,default=str).encode()
            digest = hashlib.sha256(raw).hexdigest()
            self.db.execute('INSERT OR IGNORE INTO context_archive VALUES(?,?,?,?)',
                            (umo,digest,zlib.compress(raw),time.time()))
        self.db.commit()

    def search_archive(self, umo, keyword, limit=4, exclude_text=None):
        query = str(keyword or '').strip()
        if len(query)<2:
            return []
        limit=min(6,max(1,int(limit)))
        rows=self.db.execute('SELECT archive_id,text,role,ts FROM turn_archive WHERE umo=? AND instr(text,?)>0 AND text!=? '
                             'ORDER BY archive_id DESC LIMIT ?', (umo,query,exclude_text or '',limit)).fetchall()
        if not rows:
            from .context_budget import query_terms
            terms=query_terms(query)
            if not terms:return []
            condition=' OR '.join('instr(lower(text),?)>0' for _ in terms)
            candidates=self.db.execute('SELECT archive_id,text,role,ts FROM turn_archive WHERE umo=? AND text!=? AND ('+condition+') ORDER BY archive_id DESC LIMIT 200',
                                       (umo,exclude_text or '',*(t.lower() for t in terms))).fetchall()
            indexed={row['archive_id']:row for row in candidates}
            hits=rank(query,[(row['archive_id'],row['text']) for row in candidates],top=limit,floor=.25)
            rows=[indexed[hit[1]] for hit in hits]
        return [{'archive_id':x['archive_id'],'role':x['role'],'text':x['text'],
                 'time':time.strftime('%Y-%m-%d %H:%M',time.localtime(x['ts']))} for x in rows]

    def read_archive(self,umo,archive_id,offset=0,limit=2000):
        row=self.db.execute('SELECT text,role,ts FROM turn_archive WHERE umo=? AND archive_id=?',(umo,int(archive_id))).fetchone()
        if row is None:return None
        offset=max(0,int(offset));limit=min(2400,max(100,int(limit)));end=min(len(row['text']),offset+limit)
        previous=self.db.execute('SELECT archive_id FROM turn_archive WHERE umo=? AND archive_id<? ORDER BY archive_id DESC LIMIT 1',(umo,int(archive_id))).fetchone()
        following=self.db.execute('SELECT archive_id FROM turn_archive WHERE umo=? AND archive_id>? ORDER BY archive_id LIMIT 1',(umo,int(archive_id))).fetchone()
        return {'archive_id':int(archive_id),'role':row['role'],'time':time.strftime('%Y-%m-%d %H:%M',time.localtime(row['ts'])),
                'text':row['text'][offset:end],'offset':offset,'next_offset':end if end<len(row['text']) else None,'total_chars':len(row['text']),
                'previous_archive_id':previous[0] if previous else None,'next_archive_id':following[0] if following else None}

    def recent(self, umo, n=20, after_id=0):
        rows = self.db.execute(
            'SELECT * FROM turns WHERE umo=? AND id>? ORDER BY id DESC LIMIT ?',
            (umo, after_id, min(200, max(1, n)))).fetchall()
        return [dict(r) for r in reversed(rows) if not (r["role"]=="assistant" and provider_error(r["text"]))]

    def turn_count(self, umo):
        return self.db.execute('SELECT COUNT(*) FROM turns WHERE umo=?',
                               (umo,)).fetchone()[0]

    def round_count(self, umo):
        """真实交互轮次：以 user/proactive 消息为界，一条他的消息 + 她的回应算一轮。

        turns 表一行是**一条消息**，不是一轮。用 user 条数当轮次基准，
        再取 max(assistant 数) 兜底（她可能连发多条）。
        """
        row = self.db.execute(
            "SELECT SUM(CASE WHEN role IN ('user','proactive') THEN 1 ELSE 0 END),"
            " COUNT(*) FROM turns WHERE umo=?", (umo,)).fetchone()
        his, total = (row[0] or 0), (row[1] or 0)
        return max(int(his), int(total) // 2)

    def fold(self, umo, keep=8, batch=4, keep_rounds=None):
        """把最老的若干条原文折叠进摘要，返回被折叠的行；不足则不折。

        keep 的单位是**条消息**；keep_rounds 给了就按真实轮次换算成条数，
        这样「保留最近 N 轮」才真的是 N 轮，而不是 N 条消息。

        batch 是**单次折叠上限**，实际折 min(溢出量, batch)。
        只折固定条数会导致：每 4 轮新增 8 条、只折 4 条，表永远清不下去。

        keep_rounds=12（默认配置）：实测 8 轮时「8 轮前」的原文已被折叠，
        用户要求那段必须还能自然接住，所以取 12 轮（≈26 条，占 history 9%）。
        """
        keep = max(2, int(keep))
        batch = max(1, int(batch))
        if keep_rounds is not None:
            try:
                kr = max(2, int(keep_rounds))
                # 一轮≈2 条消息，另留 2 条余量，避免刚说完就折掉
                keep = max(keep, kr * 2 + 2)
            except Exception:
                pass
        total = self.turn_count(umo)
        overflow = total - keep
        if overflow <= 0:
            return []
        take = min(overflow, batch)
        if take <= 0:
            return []
        rows = self.db.execute(
            'SELECT * FROM turns WHERE umo=? ORDER BY id ASC LIMIT ?',
            (umo, take)).fetchall()
        rows = [dict(r) for r in rows]
        if not rows:
            return []
        return rows

    def drop_turns(self, ids):
        if not ids:
            return
        q = ','.join('?' * len(ids))
        self.db.execute('INSERT OR IGNORE INTO turn_archive(source_id,umo,role,text,ts,mid) '
                        f'SELECT id,umo,role,text,ts,mid FROM turns WHERE id IN ({q})',tuple(ids))
        self.db.execute(f'DELETE FROM turns WHERE id IN ({q})', tuple(ids))
        self.db.commit()

    def add_summary(self, umo, text, covers_to):
        self.db.execute(
            'INSERT INTO summaries(umo,text,covers_to,ts) VALUES(?,?,?,?)',
            (umo, text, int(covers_to), time.time()))
        self.db.commit()

    def summaries(self, umo, limit=6):
        rows = self.db.execute(
            'SELECT * FROM summaries WHERE umo=? ORDER BY id DESC LIMIT ?',
            (umo, limit)).fetchall()
        return [dict(r) for r in reversed(rows)]

    # ---------- 长期：记忆片段 ----------
    def count_memories(self, umo, source=None):
        """数一下他名下有几条记忆。source 给了就只数那个来源。"""
        try:
            c = self.db
            if source:
                r = c.execute(
                    'select count(*) from memories where umo=? and source=?',
                    (umo, source)).fetchone()
            else:
                r = c.execute(
                    'select count(*) from memories where umo=?',
                    (umo,)).fetchone()
            return int(r[0]) if r else 0
        except Exception:
            return 0

    def remember(self, umo, text, kind='fact', source='auto', confidence=0.7):
        text = (text or '').strip()
        if len(text) < 3:
            return None
        kind = kind if kind in KINDS else 'fact'
        cur = self.db.execute(
            'INSERT OR IGNORE INTO memories(umo,text,kind,source,confidence,ts)'
            ' VALUES(?,?,?,?,?,?)',
            (umo, text, kind, source, max(0.0, min(1.0, confidence)), time.time()))
        self.db.commit()
        return cur.lastrowid if cur.rowcount else None

    def all_memories(self, umo, include_dead=False):
        sql = 'SELECT * FROM memories WHERE umo=?'
        if not include_dead:
            sql += ' AND dead=0'
        sql += ' ORDER BY id DESC LIMIT 4000'
        return [dict(r) for r in self.db.execute(sql, (umo,)).fetchall()]

    def recall(self, umo, query, top=6, learn_ratio=0.4, exclude_ids=None):
        """向量召回。学来的（source=learn）单独限流，别把私事挤掉。

        exclude_ids：最近已经用过的条目，冷却期内不再召回，
        否则她会对同一件事反复提。
        """
        explicit = bool(re.search(r'记得|上次|之前|以前|那天|约定|答应|忘了|回忆', str(query)))
        rows = self.all_memories(umo, include_dead=explicit)
        if exclude_ids:
            ex = set(exclude_ids)
            kept = [r for r in rows if r['id'] not in ex]
            # 别把记忆饿死：冷却后剩不到 2 条就放弃冷却
            if len(kept) >= 2:
                rows = kept
        own = [r for r in rows if r.get('source') != 'learn']
        learned = [r for r in rows if r.get('source') == 'learn']

        out = []
        now = time.time()
        # 他自己的事优先，最多占 6 成
        quota = max(1, int(round(top * (1 - learn_ratio))))
        for group, cap in ((own, quota), (learned, top - quota)):
            if not group or cap <= 0:
                continue
            docs = [(r['id'], r['text']) for r in group]
            candidates = rank(query, docs, top=max(cap * 4, cap))
            by_id = {r['id']: r for r in group}
            candidates.sort(key=lambda h: h[0] * (0.35 + 0.65 * self.memory_strength(by_id[h[1]], now)), reverse=True)
            for score, mid, text in candidates[:cap]:
                self.db.execute(
                    'UPDATE memories SET hits=hits+1, last_hit=?, dead=0 WHERE id=?',
                    (now, mid))
                row = self.db.execute(
                    'SELECT * FROM memories WHERE id=?', (mid,)).fetchone()
                if row:
                    d = dict(row)
                    d['score'] = round(score, 4)
                    out.append(d)
        self.db.commit()
        # 去重：同一条内容被两路召回只留一次
        seen, uniq = set(), []
        for d in out:
            key = d['text'][:24]
            if key in seen:
                continue
            seen.add(key)
            uniq.append(d)
        return uniq

    # ---------- 记忆维护 ----------
    def prune_learned(self, umo, keep=200, stale_days=30):
        """学来的记忆：只留最近常被用的 keep 条，超期没用过的直接删。"""
        n0 = self.db.execute(
            "SELECT COUNT(*) FROM memories WHERE umo=? AND source='learn'",
            (umo,)).fetchone()[0]
        if n0 <= keep:
            return 0
        # stale_days 至少按 7 天算，避免手滑把刚学的全删了
        stale_days = max(7, int(stale_days))
        cut = time.time() - stale_days * 86400
        # 只删：从没被命中过、且确实超过 stale_days 的
        cur = self.db.execute(
            "DELETE FROM memories WHERE umo=? AND source='learn'"
            " AND hits=0 AND ts<?", (umo, cut))
        removed = cur.rowcount
        left = self.db.execute(
            "SELECT COUNT(*) FROM memories WHERE umo=? AND source='learn'",
            (umo,)).fetchone()[0]
        if left > keep:
            # 还超就按"命中次数升序 + 最后命中时间升序"淘汰
            ids = [r[0] for r in self.db.execute(
                "SELECT id FROM memories WHERE umo=? AND source='learn'"
                " ORDER BY hits ASC, last_hit ASC, ts ASC LIMIT ?",
                (umo, left - keep)).fetchall()]
            if ids:
                q = ','.join('?' * len(ids))
                cur2 = self.db.execute(
                    'DELETE FROM memories WHERE id IN (%s)' % q, tuple(ids))
                removed += cur2.rowcount
        self.db.commit()
        return removed

    def dedupe(self, umo):
        """同一条内容只留最新一条。"""
        cur = self.db.execute(
            'DELETE FROM memories WHERE id NOT IN ('
            ' SELECT MAX(id) FROM memories WHERE umo=? GROUP BY text)'
            ' AND umo=?', (umo, umo))
        self.db.commit()
        return cur.rowcount

    def forget_keyword(self, umo, keyword):
        n = 0
        for table in ('memories', 'turns', 'turn_archive', 'summaries'):
            cur = self.db.execute(
                f'DELETE FROM {table} WHERE umo=? AND instr(text,?)>0', (umo, keyword))
            n += cur.rowcount
        self.db.commit()
        return n

    def clear(self, umo):
        for t in ('turns', 'summaries', 'memories', 'profile', 'events', 'turn_archive', 'context_archive'):
            self.db.execute(f'DELETE FROM {t} WHERE umo=?', (umo,))
        self.db.commit()

    def decay(self, umo, days=90, cap=320):
        """遗忘曲线。

        旧版形同虚设：要「90 天没命中 + hits=0 + 置信度<0.75」三条同时
        成立才淘汰，实测 203 条记忆一条都没淘汰过。

        现在按艾宾浩斯那套来：
        1. 强度 = 命中次数带来的加成 × 时间衰减。hits 越多忘得越慢，
           刚记住的也先留一段时间（前 3 天不掉）。
        2. 强度低于阈值的标 dead，但**不删**，还在库里，关键词能翻回来。
        3. 事实类（学校、专业、名字）永不过期。
        4. 兜底：总数超过 cap 时，从最弱的一批里按强度从低到高淘汰，
           保证记忆不会无限膨胀。
        """
        now = time.time()
        horizon = days * 86400
        try:
            rows = self.db.execute(
                'SELECT id, text, kind, hits, ts, last_hit, confidence'
                ' FROM memories WHERE umo=? AND dead=0', (umo,)).fetchall()
        except Exception:
            return 0
        kill = []
        for r in rows:
            kind = (r['kind'] or 'fact')
            if kind in FACT_KINDS or kind in ('promise','plan') or float(r['confidence'] or 0) >= 0.9:
                continue
            last = max(float(r['ts'] or 0), float(r['last_hit'] or 0))
            age = max(0.0, now - last)
            if age < 3 * 86400:
                continue
            hits = int(r['hits'] or 0)
            conf = float(r['confidence'] or 0.7)
            # 强度：命中次数抬升记忆强度，时间按指数衰减
            strength = (1.0 + 0.8 * hits) * conf * pow(0.5, age / (horizon / 4.0))
            if strength < 0.12:
                kill.append((strength, r['id']))
        # 兜底：超容量就从最弱的淘汰
        live = len(rows) - len(kill)
        if live > cap:
            rest = []
            for r in rows:
                if (r['kind'] or 'fact') in FACT_KINDS or r['kind'] in ('promise','plan') or float(r['confidence'] or 0) >= 0.9:
                    continue
                if any(r['id'] == i for _, i in kill):
                    continue
                last = max(float(r['ts'] or 0), float(r['last_hit'] or 0))
                age = max(0.0, now - last)
                hits = int(r['hits'] or 0)
                conf = float(r['confidence'] or 0.7)
                strength = (1.0 + 0.8 * hits) * conf * pow(
                    0.5, age / (horizon / 4.0))
                rest.append((strength, r['id']))
            rest.sort()
            need = live - cap
            kill.extend(rest[:max(0, need)])
        if not kill:
            return 0
        ids = [i for _, i in kill]
        try:
            self.db.executemany(
                'UPDATE memories SET dead=1 WHERE id=?',
                [(i,) for i in ids])
            self.db.commit()
        except Exception:
            return 0
        return len(ids)

    # ---------- 实体画像：精确匹配 ----------
    SLOTS = {
        'name': ('名字', '叫什么'),
        'school': ('学校', '大学', '学院', '在哪读'),
        'major': ('专业', '学什么'),
        'grade': ('年级', '大几', '研几'),
        'city': ('城市', '住在', '在哪'),
        'job': ('工作', '上班', '公司'),
        'birthday': ('生日',),
        'food': ('爱吃', '喜欢吃什么', '口味'),
        'game': ('玩什么游戏', '游戏'),
        'sleep': ('几点睡', '作息'),
    }

    def put_profile(self, umo, slot, value, confidence=0.8):
        value = (value or '').strip()[:200]
        if not value:
            return
        self.db.execute(
            'INSERT INTO profile(umo,slot,value,ts,confidence) VALUES(?,?,?,?,?)'
            ' ON CONFLICT(umo,slot) DO UPDATE SET value=excluded.value,'
            ' ts=excluded.ts, confidence=excluded.confidence',
            (umo, slot, value, time.time(), confidence))
        self.db.commit()

    def profile(self, umo):
        rows = self.db.execute('SELECT * FROM profile WHERE umo=?', (umo,)).fetchall()
        return {r['slot']: {'value': r['value'], 'ts': r['ts'],
                            'confidence': r['confidence']} for r in rows}

    def profile_hit(self, umo, query):
        """实体类问题走这里：命中槽位就返回，不走向量。"""
        q = str(query)
        for slot, words in self.SLOTS.items():
            if any(w in q for w in words):
                row = self.db.execute(
                    'SELECT * FROM profile WHERE umo=? AND slot=?', (umo, slot)).fetchone()
                if row:
                    return slot, dict(row)
        return None, None


    # ---------- 记忆目录：一行一件事 ----------
    def add_event(self, umo, day, title, detail, covers_to=0):
        title = (title or '').strip()[:40]
        detail = (detail or '').strip()
        if len(title) < 2:
            return None
        dup = self.db.execute(
            'SELECT id FROM events WHERE umo=? AND title=?', (umo, title)).fetchone()
        if dup:
            return None
        cur = self.db.execute(
            'INSERT INTO events(umo,day,title,detail,ts,covers_to) VALUES(?,?,?,?,?,?)',
            (umo, day, title, detail, time.time(), int(covers_to)))
        self.db.commit()
        return cur.lastrowid

    def events(self, umo, limit=24):
        """最近的目录条目，新的在后。"""
        rows = self.db.execute(
            'SELECT * FROM events WHERE umo=? ORDER BY id DESC LIMIT ?',
            (umo, max(1, min(200, limit)))).fetchall()
        return [dict(r) for r in reversed(rows)]

    def event_count(self, umo):
        return self.db.execute('SELECT COUNT(*) FROM events WHERE umo=?',
                               (umo,)).fetchone()[0]

    def search_events(self, umo, query, top=3, floor=0.06):
        """按关键词/相似度翻目录，返回带 detail 的完整条目。"""
        rows = [dict(r) for r in self.db.execute('SELECT * FROM events WHERE umo=? ORDER BY id DESC', (umo,)).fetchall()]
        if not rows:
            return []
        docs = [(r['id'], r['day'] + ' ' + r['title'] + ' ' + r['detail']) for r in rows]
        hits = rank(query, docs, top=max(1, top), floor=floor)
        by_id = {r['id']: r for r in rows}
        out = []
        for score, eid, _ in hits:
            r = by_id.get(eid)
            if not r:
                continue
            r = dict(r)
            r['score'] = round(score, 4)
            out.append(r)
            self.db.execute('UPDATE events SET hits=hits+1 WHERE id=?', (eid,))
        self.db.commit()
        return out

    def event_detail(self, umo, day=None, keyword=None, limit=2):
        """按日期或关键词取细节。"""
        if day:
            rows = self.db.execute(
                'SELECT * FROM events WHERE umo=? AND day LIKE ? ORDER BY id ASC LIMIT ?',
                (umo, day + '%', limit)).fetchall()
            return [dict(r) for r in rows]
        if keyword:
            return self.search_events(umo, keyword, top=limit)
        return []

    def close(self):
        self.db.close()

    @staticmethod
    def memory_strength(row, now=None):
        if row.get('kind') in FACT_KINDS or row.get('kind') in ('promise','plan') or float(row.get('confidence') or 0) >= 0.9:
            return 1.0
        now=time.time() if now is None else now
        last=max(float(row.get('ts') or 0),float(row.get('last_hit') or 0))
        age=max(0,now-last)/86400
        half_life=22.5*(1+math.log1p(max(0,int(row.get('hits') or 0))))
        return min(1.0,max(0.0,float(row.get('confidence') or 0.7)*pow(0.5,max(0,age-3)/half_life)))
