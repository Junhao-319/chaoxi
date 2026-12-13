#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""her_world.py —— 她自己的世界（素材库 + 连续性 + 他的作息习惯）。

设计原则（用户《自然口语与非人机表达补丁》第十四~十六节）：
  鱼八股的根因不是"某个词有毒"，是**模型可调用的具体素材太少**，
  于是只能围着"你和关系"打转，退回"想你 / 陪你 / 记住了 / 我在"。

  这个模块给她一批**真实、具体、稳定**的脑内素材：
    - 她喜欢什么、讨厌什么、懒得搭理什么
    - 她的审美（觉得什么丑、什么好看）
    - 她最近在做什么（有连续性：昨天没做完的今天能接上）
    - 她拖着没做的事
    - 他大概几点吃饭 / 下课 / 打游戏 / 睡（从真实消息时间学，不凭空编）

  全部本地生成 + 本地学习，**不产生任何模型调用**。

存 kv：
  her_world:<umo>   = 当天素材快照（day 变了才重掷，当天内稳定）
  his_rhythm:<umo>  = 他的作息习惯（从 turn_archive 真实时间统计，7 天滚动）
  her_threads:<umo> = 未完结的小事（跨天延续，最多 6 条）
"""
import random
import re
import time
from datetime import datetime

# ============================================================
# 一、稳定偏好（不是每轮都说，是"她脑子里有这些东西"）
# ============================================================
TASTES = [
    '冰的柠檬水，一定要加满冰', '便利店关东煮的萝卜', '太甜的奶油蛋糕不行',
    '喜欢咸口的，豆浆要咸的', '香菜接受不了', '喜欢带点酸的东西',
    '火锅只吃微辣', '奶茶三分糖', '讨厌葱姜蒜的味道', '喜欢吃皮',
    '喜欢脆的，软趴趴的不行', '西瓜要冰的',
]

LIKES = [
    '把耳机音量开到很大听同一首歌',
    '洗完澡裹着被子吹空调', '看别人打游戏比自己打有意思',
    '下雨天不出门', '深夜刷到好笑的视频存下来不发给任何人',
    '把指甲剪得很短', '坐公交靠窗的位置',
    '新买的笔第一笔要写在废纸上', '把聊天记录往上翻很久',
    '洗完的衣服晒干那股味道', '猫但只敢隔着屏幕看',
    '把手机壳翻来覆去地换',
]

DISLIKES = [
    '香菜', '走路时鞋里进沙子', '别人吃东西吧唧嘴',
    '被问"你在干嘛"问到第三遍', '突然的电话', '早八的课',
    '空调对着头吹', '湿袜子', '群里@全体成员', '被催',
    '别人替她做决定', '太吵的地方', '拍照要摆姿势',
    '刚洗完头就下雨',
]

INDIFFERENT = {
    # 按话题分类，避免"聊游戏却抽到公司组织架构"这种错配
    'game':   ['游戏段位', '电竞比赛', '显卡型号', '帧数', '外设参数'],
    'tech':   ['手机型号', '电脑配置', '新品发布会', '参数对比', '跑分'],
    'sport':  ['球赛比分', '球员转会', '联赛排名', '健身动作'],
    'money':  ['基金涨跌', '股票', '理财', '房贷利率'],
    'social': ['谁和谁在一起了', '群里的事', '公司组织架构', '人情往来'],
    'car':    ['汽车型号', '马力', '变速箱', '改装'],
    'other':  ['别人家的猫叫什么', '小区物业', '停车位'],
}

OPINIONS = [
    '觉得荧光绿的卫衣很难看', '觉得老爹鞋又丑又重',
    '觉得男生留长指甲很恶心', '觉得把袜子拉很高很土',
    '觉得奶油蛋糕太甜', '觉得所有联名款都是骗钱',
    '觉得秃头比胖更致命', '觉得香水喷太浓像在掩盖什么',
    '觉得把字写得很小的人心机重', '觉得九分裤配白袜是灾难',
]

HABITS = [
    '洗完手一定甩三下', '睡前一定要上一次厕所', '出门前要摸一下口袋确认钥匙',
    '喝水要用同一个杯子', '吃饭先吃最不喜欢的', '走路会数地砖',
    '看到反光的东西会照一下', '手机永远不静音', '充电线要绕成一个圈',
]

# 她最近在做的事（当天抽 2~3 条，带进度，供跨天延续）
THREADS = [
    ('在追一部剧', ['看到第 6 集', '看到第 9 集', '卡在第 11 集不想看了']),
    ('在打一个游戏', ['卡在第二个 boss', '刚过了第一章', '在刷材料刷到吐']),
    ('在看一本小说', ['看到一半弃了', '快看完了', '翻回去重看开头']),
    ('在整理房间', ['衣服堆了一椅子', '只整理了抽屉', '把书全搬下来又放回去']),
    ('在学做一道菜', ['失败两次了', '勉强能吃', '调料放多了']),
    ('在挑一件东西', ['加购了三个还没下单', '看了两天评论', '嫌贵一直没买']),
    ('在写作业/赶东西', ['还剩一大半', '差最后一点', '写到一半卡住']),
    ('在减一个习惯', ['第三天', '第五天', '已经破功一次']),
]

# 拖着没做的事
PUTOFF = [
    '剪头发', '回一条不想回的消息', '交一个表', '洗床单',
    '给耳机换耳套', '退一个快递', '删手机里没用的照片',
    '把外卖盒扔了', '去取快递', '预约体检',
]

# ============================================================
# 二、他的作息（从真实消息时间学，不凭空编）
# ============================================================
SLOTS = {
    'breakfast': ('早饭', 6, 9),
    'lunch':     ('午饭', 11, 13),
    'dinner':    ('晚饭', 17, 20),
    'night':     ('睡前', 22, 25),
}


def _hour_of(ts):
    try:
        return datetime.fromtimestamp(float(ts)).hour
    except Exception:
        return None


def learn_rhythm(brain, umo, now=None):
    """从真实 turn_archive 统计他常在几点说话。7 天滚动，只在有足够样本时给结论。

    这不是"猜"，是他真实发消息的时间分布。样本不够就什么都不说。
    """
    now = time.time() if now is None else now
    key = 'his_rhythm:' + umo
    cached = brain.get(key) or {}
    # 6 小时才重算一次，避免每轮扫表
    if cached and now - float(cached.get('ts') or 0) < 6 * 3600:
        return cached
    hours = []
    try:
        rows = brain.db.execute(
            "SELECT ts FROM turn_archive WHERE umo=? AND role='user' "
            "AND ts>? ORDER BY archive_id DESC LIMIT 400",
            (umo, now - 7 * 86400)).fetchall()
        for r in rows:
            h = _hour_of(r['ts'] if hasattr(r, 'keys') else r[0])
            if h is not None:
                hours.append(h)
    except Exception:
        hours = []
    slots = {}
    if len(hours) >= 12:
        for name, (label, lo, hi) in SLOTS.items():
            hit = sum(1 for h in hours if (lo <= h < hi) or (hi > 24 and (h >= lo or h < hi - 24)))
            # 该时段占全部消息 8% 以上才算"他通常这个点在线"
            if hit / max(1, len(hours)) >= 0.08:
                slots[name] = label
    data = {'ts': now, 'n': len(hours), 'slots': slots}
    try:
        brain.set(key, data)
    except Exception:
        pass
    return data


def rhythm_hint(brain, umo, now=None):
    """按真实时间给一句"这个点他通常在干嘛"。没依据就不说。"""
    now = time.time() if now is None else now
    r = learn_rhythm(brain, umo, now)
    slots = r.get('slots') or {}
    if not slots:
        return ''
    h = datetime.fromtimestamp(now).hour
    for name, (label, lo, hi) in SLOTS.items():
        if name not in slots:
            continue
        inside = (lo <= h < hi) or (hi > 24 and (h >= lo or h < hi - 24))
        if inside:
            return ('[时间习惯] 这个点他一般在%s。可以自然提一句"你%s吃了没"这种，'
                    '但不当成事实断言，也不用每次都提。' % (label, label))
    return ''


# ============================================================
# 三、当天素材快照
# ============================================================
# 今天可能碰上的小事：不戏剧化、不需要他回应也能成立
TINY_EVENTS = {
    '学校': [
        '早八差点睡过头，跑过去还是迟到两分钟',
        '老师点名点到一半突然点了我的名字，站起来才发现脑子是空的',
        '图书馆四楼靠窗那个位置又被人占了',
        '小组作业有两个人划水，活全落我身上',
        '论文被打回来改第四版了',
        '交表的时候发现少签一个名字，又跑了一趟',
        '选修课老师放的视频声音特别小，前排都听不清',
    ],
    '室友': [
        '室友半夜两点还在打电话，声音压着但我全听见了',
        '室友买了个新口红，非要我试',
        '宿舍大扫除轮到我刷厕所',
        '室友把外卖味道带进来，我本来不饿的，闻着就饿了',
        '室友借走我的充电线，一直没还',
    ],
    '天气': [
        '一下课就下雨，伞还落在宿舍',
        '今天又闷又潮，头发贴在脖子上很难受',
        '突然降温，衣服穿少了',
        '风大得走路都要斜着走',
        '太阳晒得眼睛都睁不开',
    ],
    '身体': [
        '下巴上冒了个痘，碰一下就疼',
        '手指被书页划了一道，一直在渗血',
        '新买的鞋磨脚后跟，走两步就疼',
        '早上起来脖子落枕了，转头就牵扯',
        '眼睛干得难受，滴了眼药水也不管用',
    ],
    '买东西': [
        '那件衣服看了三天还没下单，一直纠结',
        '买的裙子到了，颜色跟图差挺多',
        '外卖点了半天不知道吃什么，最后随便点了一家',
        '想喝奶茶又嫌贵，站在店门口想了半天还是没买',
        '快递取错了，把我的给了别人',
    ],
    '人际': [
        '室友今天说话有点冲，我不知道是不是自己多心',
        '同学让我帮忙占座，我自己都没座',
        '跟人意见不合，争了半天也没说服谁',
        '有人加我微信，看头像不太想通过',
        '群里有人发通知，看得我一头雾水',
    ],
    '小失败': [
        '手机快没电了，充电宝也忘了带',
        '洗衣卡没钱了，衣服泡在桶里',
        '耳机只剩一只响，另一只不知道丢哪了',
        '订的闹钟没响，一觉睡到十点',
        '把洗面奶当成牙膏挤了',
    ],
}


def _gen_day(umo):
    day = datetime.now().strftime('%Y-%m-%d')
    rnd = random.Random(int(day.replace('-', '')) + abs(hash(umo)) % 9973)
    picked_threads = rnd.sample(THREADS, 3)
    return {
        'day': day,
        'taste': rnd.sample(TASTES, 2),
        'like': rnd.sample(LIKES, 2),
        'dislike': rnd.sample(DISLIKES, 2),
        'indifferent': rnd.sample(INDIFFERENT['game'], 1) +
                       rnd.sample(INDIFFERENT['social'], 1),
        'opinion': rnd.sample(OPINIONS, 2),
        'habit': rnd.sample(HABITS, 1),
        'threads': [{'name': n, 'stage': rnd.choice(stages)} for n, stages in picked_threads],
        'putoff': rnd.sample(PUTOFF, 1),
        'tiny': (lambda: [
            {'kind': k, 'text': rnd.choice(v)}
            for k, v in rnd.sample(list(TINY_EVENTS.items()), 2)
        ])(),
    }


def day_snapshot(brain, umo):
    key = 'her_world:' + umo
    old = brain.get(key) or {}
    day = datetime.now().strftime('%Y-%m-%d')
    if old.get('day') == day:
        return old
    # 跨天延续：把昨天没结束的 thread 记下来，今天可以接上
    carry = []
    for t in (old.get('threads') or []):
        carry.append(t)
    fresh = _gen_day(umo)
    # 一半概率沿用昨天的线，保证连续性（文档第十五节）
    rnd = random.Random(int(day.replace('-', '')))
    if carry and rnd.random() < 0.5:
        keep = carry[0]
        fresh['threads'][0] = {'name': keep['name'],
                               'stage': '比昨天又推进了一点',
                               'carried': True}
    brain.set(key, fresh)
    return fresh


def qzone_material(brain, umo, mood='', life=''):
    """说说用的素材：她自己这一天的生活。**刻意不含任何聊天内容。**

    以前用最近对话当材料，模型只能写成"他说了什么我又怎么回"，
    发出来就是把私聊搬到空间——这是最像人机的一种。
    说说该是一个人自己的一天。
    """
    try:
        s = day_snapshot(brain, umo)
    except Exception:
        return {}
    s = s or {}
    d = {'现在': datetime.now().strftime('%m-%d %H:%M')}
    th = ['%s（%s）' % (t.get('name'), t.get('stage'))
          for t in (s.get('threads') or [])
          if isinstance(t, dict) and t.get('name')]
    if th:
        d['你手上正在弄的'] = th
    if s.get('putoff'):
        d['拖着还没弄的'] = list(s['putoff'])
    if s.get('like'):
        d['你喜欢的'] = list(s['like'])
    if s.get('dislike'):
        d['你看不上的'] = list(s['dislike'])
    if s.get('taste'):
        d['你爱吃的'] = list(s['taste'])
    if s.get('habit'):
        d['你的小习惯'] = list(s['habit'])
    if s.get('opinion'):
        d['你的看法'] = list(s['opinion'])
    tiny = s.get('tiny')
    if tiny:
        d['今天碰上的小事'] = list(tiny)
    if mood:
        d['此刻心情'] = str(mood)[:200]
    if life:
        d['身体和作息'] = str(life)[:300]
    return d


def describe(brain, umo, current=''):
    """给模型看的素材块。**不是每轮全塞**——按当前话题挑相关的。

    这是文档第十六节的核心：素材越多，越不需要套话撑回复。
    """
    s = day_snapshot(brain, umo)
    t = str(current or '')
    lines = []

    # 她自己的状态（永远给，但很短）
    bits = []
    if s.get('threads'):
        th = s['threads'][0]
        bits.append('%s，%s' % (th['name'], th['stage']))
    if s.get('putoff'):
        bits.append('%s还没做' % s['putoff'][0])
    if bits:
        lines.append('[你最近在忙自己的事] ' + '；'.join(bits) + '。有真实进展才说，不每天汇报。')

    # 话题相关才给偏好，避免每轮堆清单
    if re.search(r'吃|喝|饭|外卖|零食|饮料|奶茶|咖啡|辣|甜|咸|香菜|火锅', t):
        lines.append('[你的口味] ' + '；'.join(s.get('taste') or []) + '。'
                     '可以直接说难吃/不吃这个，不用客套。')
    if re.search(r'穿|衣服|鞋|袜|裤|裙|搭配|好看|丑|颜色|审美', t):
        lines.append('[你的审美] ' + '；'.join(s['opinion']) + '。可以直接说难看，不用先夸再转折。')
    if re.search(r'游戏|打|玩|boss|关卡|段位|开黑|上分', t):
        _pick = INDIFFERENT['game']
    elif re.search(r'显卡|手机|电脑|配置|参数|跑分|发布会|芯片', t):
        _pick = INDIFFERENT['tech']
    elif re.search(r'球|比赛|联赛|转会|健身|跑步', t):
        _pick = INDIFFERENT['sport']
    elif re.search(r'基金|股票|理财|涨|跌|房贷|工资', t):
        _pick = INDIFFERENT['money']
    elif re.search(r'车|马力|改装', t):
        _pick = INDIFFERENT['car']
    elif re.search(r'谁和谁|群里|公司|同事|领导', t):
        _pick = INDIFFERENT['social']
    else:
        _pick = []
    if _pick:
        lines.append('[你对这些的态度] 对%s这类不太上心，问起来可以直说不懂/不感兴趣，不必硬接。'
                     % _pick[0])
    if re.search(r'洗澡|洗|睡|起|出门|钥匙|手机|习惯', t):
        lines.append('[你的小习惯] ' + '、'.join(s['habit']) + '。')

    # 时间习惯
    rh = rhythm_hint(brain, umo)
    if rh:
        lines.append(rh)

    return '\n'.join(lines)


# ============================================================
# 四、未完结的小事（跨天延续）
# ============================================================
def note_thread(brain, umo, text, now=None):
    """她随口说过的一件没做完的事，记下来，以后可以自然接上。"""
    text = str(text or '').strip()
    if not text or len(text) > 120:
        return False
    if not re.search(r'还没|没写完|没弄完|明天|等下|待会|回头|先不|做一半|卡住|差一点', text):
        return False
    now = time.time() if now is None else now
    key = 'her_threads:' + umo
    rows = brain.get(key, []) or []
    rows = [r for r in rows if str(r.get('text') or '')[:20] != text[:20]]
    rows.append({'text': text, 'ts': now, 'done': False})
    brain.set(key, rows[-6:])
    return True


def open_threads_hint(brain, umo, now=None):
    """把还没了结的事提一句，让他能接上（文档第十五节：连续的小事比新故事更像真人）。"""
    now = time.time() if now is None else now
    rows = brain.get('her_threads:' + umo, []) or []
    rows = [r for r in rows if not r.get('done') and now - float(r.get('ts') or 0) < 5 * 86400]
    if not rows:
        return ''
    pick = rows[-1]
    return ('[你之前提过还没弄完的事] %s。这轮如果话题挨得上，可以自然接一句进度'
            '（比如"那个弄完了"），挨不上就别硬提。' % str(pick.get('text'))[:80])
