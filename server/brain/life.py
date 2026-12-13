#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""life.py —— 她自己的作息（v2：修 hour 取真实时钟、修午睡区间）。

不是"随叫随到的机器"：她会困、会赖床、会有起床气、会熬夜。
全部按真实时钟走，每天不一样，但当天内稳定（同一天问两次不会变）。

存 kv：life:<umo> = {
    'day': '2026-10-28',
    'sleep_at': ...,   # 昨晚几点睡
    'wake_at': ...,    # 今早几点醒
    'up_at': ...,      # 真正爬起来
    'owl': bool,       # 昨晚熬夜了
    'nap_from': ...,   # 午睡开始
    'nap_to': ...,     # 午睡结束（0 表示没睡）
}
"""
import random
import re
import time
from datetime import datetime, timedelta
from .wardrobe import wardrobe_hint

def dynamic_feeling(snapshot,now=None):
    """Use the saved activity/mood, with a bounded just-awake transition."""
    if 'activity' not in snapshot:return snapshot
    now=time.time() if now is None else now
    s=dict(snapshot);activity=str(s.get('activity') or '');mood=str(s.get('mood') or '')
    start=s.get('phase_started_at');elapsed=max(0,now-float(start)) if start is not None else None
    waking=bool(re.search(r'刚醒|起床|赖床|爬起来|睡醒|午睡醒|闹钟',activity))
    sleeping=bool(re.search(r'已经睡着|睡得.{0,3}(?:沉|香)|熟睡|正在睡|睡眠中|正在午睡|午睡中',activity) or re.fullmatch(r'睡觉|睡眠|午睡',activity.strip()))
    drowsy=bool(re.search(r'困|没睡够|打哈欠|昏昏欲睡|发蔫',activity+' '+mood))
    code='awake';hint='按自己正在做的事和心情聊天，不必向他报日程。'
    if waking and elapsed is not None and elapsed<35*60:
        code='grumpy';hint='刚醒还懒得动，话短一点，有点小脾气；可以不想马上陪玩或被逗，让他等你清醒。'
    elif sleeping:
        code='sleeping';hint='处在睡眠时段，收到消息迷迷糊糊地短回，可以说先睡、明天聊，不必强撑热情。'
    elif drowsy:
        code='drowsy';hint='有点困但还没睡，可以黏糊地说短话、想歇会儿，不把自己说成已经睡醒。'
    elif waking:
        hint='起床后已过一阵，起床气已缓和，正常聊，不再每句话赖床或冲他发小脾气。'
    s.update(code=code,sleepy=code in ('sleeping','drowsy','grumpy'),grumpy=code=='grumpy',energy={'sleeping':.2,'grumpy':.45,'drowsy':.5}.get(code,1.),feeling_hint=hint)
    return s


def _midnight(ts=None):
    d = datetime.fromtimestamp(ts or time.time())
    return d.replace(hour=0, minute=0, second=0, microsecond=0)


class Life:
    def __init__(self, brain, dynamic=None):
        self.brain = brain
        self.dynamic = dynamic

    def dynamic_state(self):
        try:
            plugin = self.dynamic() if self.dynamic else None
            return plugin.current_snapshot() if plugin else None
        except Exception:
            return None

    # ------------------------------------------------------------ 生成当天
    def _gen(self, umo):
        day = datetime.now().strftime('%Y-%m-%d')
        key = 'life:' + umo
        old = self.brain.get(key) or {}
        if old.get('day') == day:
            return old

        rnd = random.Random(int(day.replace('-', '')) + abs(hash(umo)) % 9999)
        mid = _midnight()

        # 昨晚几点睡：65% 22:00~23:59，35% 熬夜到 01:00~02:59
        owl = rnd.random() < 0.35
        if owl:
            sh = rnd.choice([1, 1, 2, 2, 2, 3])
            sm = rnd.randint(0, 59)
            sleep_at = (mid + timedelta(hours=sh, minutes=sm)).timestamp()
        else:
            sh = rnd.choice([22, 23, 23, 23])
            sm = rnd.randint(0, 59)
            sleep_at = (mid - timedelta(days=1)
                        + timedelta(hours=sh, minutes=sm)).timestamp()

        hours = rnd.uniform(8.0, 9.5) if owl else rnd.uniform(6.5, 8.5)
        wake_at = sleep_at + hours * 3600
        up_at = wake_at + rnd.randint(0, 28) * 60

        nap_from = nap_to = 0.0
        if rnd.random() < 0.40:
            f = mid + timedelta(hours=rnd.randint(13, 14),
                                minutes=rnd.randint(0, 59))
            t = f + timedelta(minutes=rnd.randint(25, 70))
            nap_from, nap_to = f.timestamp(), t.timestamp()

        data = {'day': day, 'sleep_at': sleep_at, 'wake_at': wake_at,
                'up_at': up_at, 'owl': owl,
                'nap_from': nap_from, 'nap_to': nap_to}
        self.brain.set(key, data)
        return data

    # ------------------------------------------------------------ 当前状态
    def state(self, umo):
        current = self.dynamic_state()
        if current:
            return dynamic_feeling(current)
        d = self._gen(umo)
        now = time.time()
        # 关键：小时必须从 now 算，不能读 datetime.now()
        h = datetime.fromtimestamp(now).hour

        sleep_at = float(d.get('sleep_at') or 0)
        wake_at = float(d.get('wake_at') or 0)
        up_at = float(d.get('up_at') or 0)
        nap_from = float(d.get('nap_from') or 0)
        nap_to = float(d.get('nap_to') or 0)
        owl = bool(d.get('owl'))

        if sleep_at and sleep_at <= now < wake_at:
            return {'code': 'sleeping', 'label': '睡着', 'energy': 0.15,
                    'grumpy': True, 'sleepy': True,
                    'hint': '这会儿你正在睡，被叫醒会迷糊、话短、带点起床气'}

        if now < up_at:
            return {'code': 'lying', 'label': '赖床', 'energy': 0.4,
                    'grumpy': True, 'sleepy': True,
                    'hint': '你刚醒还没起，在被窝里赖着，说话黏糊、句子短、不想动'}

        if now < up_at + 35 * 60:
            return {'code': 'grumpy', 'label': '起床气', 'energy': 0.55,
                    'grumpy': True, 'sleepy': False,
                    'hint': '你刚爬起来没多久，起床气还没散，语气冲、不耐烦、句子短，但不是真生气'}

        if nap_from and nap_from <= now < nap_to:
            return {'code': 'napping', 'label': '午睡', 'energy': 0.2,
                    'grumpy': True, 'sleepy': True,
                    'hint': '你正在午睡，被吵醒会有点懵、有点小脾气'}

        if 14 <= h < 16:
            return {'code': 'drowsy', 'label': '下午犯困', 'energy': 0.45,
                    'grumpy': False, 'sleepy': True,
                    'hint': '你这个点最困，脑子是浆糊，不想接长话题，说话短'}

        if owl and up_at <= now < up_at + 6 * 3600:
            return {'code': 'drained', 'label': '没睡够', 'energy': 0.5,
                    'grumpy': False, 'sleepy': True,
                    'hint': '你昨晚熬夜了，今天整个人发蔫，容易打哈欠、说话没劲'}

        if h >= 23 or h < 5:
            return {'code': 'late', 'label': '夜里', 'energy': 0.6,
                    'grumpy': False, 'sleepy': True,
                    'hint': '夜深了，人有点软，句子会突然变短，偶尔冒出软话再岔开'}

        if h == 22:
            return {'code': 'drowsy_night', 'label': '快睡了', 'energy': 0.7,
                    'grumpy': False, 'sleepy': True,
                    'hint': '你有点困了，但不至于立刻睡，说话比白天慢一点'}

        return {'code': 'awake', 'label': '清醒', 'energy': 1.0,
                'grumpy': False, 'sleepy': False, 'hint': ''}

    # ------------------------------------------------------------ 给模型看
    def describe(self, umo):
        s = self.state(umo)
        clothes=wardrobe_hint(self.brain,umo)
        if s.get('source') == 'dynamic_life_state':
            return clothes+'\n'+s['hint']+'\n日程只是可调整的背景，具体聊天里刚表达的状态优先；安排未到不抢跑，不反复劝他睡觉，也不把日程当已完成的事实。'+s.get('feeling_hint','')+'他真难过时先关心他的具体事，小脾气收一点；能安慰，也有权说现在不想做某件事，不靠不回消息来拒绝。'
        if not s.get('hint'):
            return clothes
        return clothes+'\n'+'[你自己的身体状态·%s] %s。' % (s['label'], s['hint'])

    # ------------------------------------------------------------ 该睡了吗
    def should_sleep(self, umo):
        d = self._gen(umo)
        sleep_at = float(d.get('sleep_at') or 0)
        if not sleep_at:
            return False
        return time.time() >= sleep_at + 24 * 3600 - 20 * 60
