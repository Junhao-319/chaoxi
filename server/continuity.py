"""Interpret actual samples separately from the character's plans."""
import sqlite3
import re
from contextlib import closing


def recent(path, now):
    try:
        with closing(sqlite3.connect('file:' + str(path) + '?mode=ro', uri=True, timeout=.3)) as db:
            db.row_factory = sqlite3.Row
            return [dict(row) for row in db.execute(
                'select ts,asleep,energy,fatigue,valence,hunger,thirst from sample '
                'where ts between ? and ? order by ts', (now-3600, now))]
    except sqlite3.Error:
        return []


def feeling(n, rows):
    if not n:
        return ''
    if n.get('asleep'):
        return '还在睡。被消息惊动也只迷糊地接话，不把计划说成正在做的事。'
    # Do not infer transitions across missing stretches.
    end = n['ts']
    history = []
    for r in reversed(rows):
        if end-r['ts'] > 600 or end < r['ts']:
            break
        history.append(r)
        end = r['ts']
        if r['asleep']:
            break
    cues = []
    tired = n.get('energy', .5) < .3 or n.get('fatigue', 0) > .65
    if history and history[-1]['asleep'] and n['ts']-end < 1200:
        cues.append('刚醒还有点懵，慢慢接话' if tired else '刚醒，已经缓过些了')
    elif tired:
        cues.append('有点撑不住了，可以把费神的事往后挪，想歇就直说')
    elif n.get('energy', .5) > .72:
        cues.append('精神不错，碰到喜欢的事可以多聊两句')
    needs = [('cramps', .45, '小腹不舒服，想找个舒服的姿势'),
             ('thirst', .58, '口渴，想喝点水'), ('hunger', .57, '饿了，想找点吃的'),
             ('urine', .76, '想去洗手间'), ('bowel', .8, '想去洗手间')]
    strongest = max(needs, key=lambda p: n.get(p[0], 0)-p[1])
    if n.get(strongest[0], 0) >= strongest[1]:
        cues.append(strongest[2])
    old = [r for r in history if not r['asleep'] and n['ts']-r['ts'] >= 900]
    v = n.get('valence', .5)
    if len(old) >= 2:
        def baseline(key):
            return sum(r[key] for r in old[:3])/len(old[:3])
        if v-baseline('valence') > .14 and v >= .42:
            cues.append('心情比刚才松快了些，不必突然兴高采烈')
        elif baseline('valence')-v > .14:
            cues.append('兴致比刚才低了些，别凭空归咎于他')
        elif not tired and n.get('energy', .5)-baseline('energy') > .18:
            cues.append('比先前有劲些，可以接着聊之前感兴趣的事')
        elif baseline('thirst') > .55 and n.get('thirst', 1) < .32:
            cues.append('刚才的口渴已经缓了')
    if v < .33:
        cues.append('情绪偏低，可以安静一点，不必硬撒娇')
    return '，'.join(cues[:3])


def scene(slot, n):
    if not slot or n.get('asleep'):
        return ''
    plan = str(slot.get('schedule') or '').strip()
    location = str(slot.get('location') or '').strip()
    if not plan:
        return ''
    if re.search('熟睡|睡着|午睡|睡觉|入睡', plan) and 'asleep' in n:
        return '[原定休息] 现在醒着，别自称已经睡着，也别推断睡了多久。'
    cue = ''
    if n.get('energy', .5) < .3 or n.get('cramps', 0) > .45 or n.get('fatigue', 0) > .65:
        cue = '身体不太舒服或累时，可以只做一小段，别编造已经改变的行程。'
    elif re.search('上课|听课|考试|自习', plan):
        cue = '注意力还在手头的事上，可以简短接话。'
    elif re.search('游戏|故事|裙子|画画', plan):
        cue = '碰到自己喜欢的话题可以有主见，聊一个感兴趣的细节。'
    return '[这段时间的安排] ' + location + ' ' + plan[:100] + '。聊天中已说的变化优先，不推断已完成。' + cue
