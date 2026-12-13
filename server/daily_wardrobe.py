"""Persist one outfit per Beijing calendar day in the shared wardrobe."""
import json
import random
import sqlite3
from contextlib import closing
from datetime import datetime, timedelta, timezone
from pathlib import Path

CST = timezone(timedelta(hours=8))


def read_catalog(path):
    try:
        return json.loads(Path(path).read_text(encoding='utf-8'))
    except (OSError, ValueError):
        return {}


def get_value(db, key):
    row = db.execute('select v from kv where k=?', (key,)).fetchone()
    try:
        value = json.loads(row[0]) if row else {}
        return value if isinstance(value, dict) else {}
    except (TypeError, ValueError):
        return {}


def put_value(db, key, value):
    db.execute('insert into kv(k,v) values(?,?) on conflict(k) do update set v=excluded.v',
               (key, json.dumps(value, ensure_ascii=False)))


def _existing(history, day, by_id):
    return next((row for row in reversed(history) if row.get('day') == day
                 and row.get('outfit_id') in by_id), None)


def daily_state(path, owner, outfits, now=None):
    date = now.astimezone(CST) if now is not None else datetime.now(CST)
    day = date.date().isoformat()
    by_id = {item['id']: item for item in outfits if item.get('id')}
    if not by_id:
        return {}, None
    key = 'daily_wardrobe:' + owner
    with closing(sqlite3.connect(path, timeout=5)) as db, db:
        state = get_value(db, key)
        history = [row for row in state.get('history', []) if isinstance(row, dict)]
        if not _existing(history, day, by_id):
            db.execute('begin immediate')
            state = get_value(db, key)
            history = [row for row in state.get('history', []) if isinstance(row, dict)]
            if not _existing(history, day, by_id):
                cycle = max(1, int(state.get('cycle') or 1))
                used = set(state.get('used_ids') or ()) & by_id.keys()
                last = history[-1].get('outfit_id') if history else None
                candidates = [item for key_id, item in by_id.items() if key_id not in used]
                if not candidates:
                    used.clear()
                    cycle += 1
                    candidates = list(by_id.values())
                candidates = [item for item in candidates if item['id'] != last] or candidates
                season = ('winter', 'spring', 'summer', 'autumn')[(date.month % 12) // 3]
                seasonal = [item for item in candidates if season in item.get('seasons', ())]
                choice = random.SystemRandom().choice(seasonal or candidates)
                used.add(choice['id'])
                history.append({'day': day, 'outfit_id': choice['id'], 'cycle': cycle})
                state.update(cycle=cycle, used_ids=sorted(used), history=history[-400:])
                put_value(db, key, state)
        row = _existing(history, day, by_id)
        current = {**by_id[row['outfit_id']], 'day': day,
                   'source': 'preset' if row.get('manual') else 'auto'}
        override = get_value(db, 'wardrobe_override:' + owner)
        if override.get('day') == day and isinstance(override.get('outfit'), dict):
            current = {**override['outfit'], 'day': day, 'source': 'fit'}
        return state, current


def describe_fit(fit, items):
    names = {}
    for slot in ('top', 'bottom', 'dress', 'hosiery'):
        item = next((item for item in items.get(slot, ()) if item.get('id') == fit.get(slot)), None)
        if item and item.get('name'):
            names[slot] = item['name']
    visible = [names.get('dress')] if fit.get('dress') else [names.get('top'), names.get('bottom')]
    visible.append(names.get('hosiery'))
    name = ' / '.join(part for part in visible if part)
    if not name:
        name = '只穿着内搭' if fit.get('panties') or fit.get('lingerie') else '什么都没穿'
    return {**names, 'name': name}
