"""Offline time travel and privacy regression checks."""
from pathlib import Path
import sys
import tempfile
from unittest.mock import patch
import json
import time
sys.path.insert(0,str(Path(__file__).parent/'brain'))
import tide_memory as mem
import chat_bridge as cb
import dialogue

now=1786248000
def row(line,age=86400,who='me',cue=None):
    p=dict(t='text',v=line)
    if cue:p['stage']=dict(cue=cue)
    return dict(ts=now-age,parts=[p],who=who)

pending=[row('我社团面试的事情，明天继续聊'),row('好，等你回来。',86399,'her')]
assert '社团面试' in mem.context('早安',pending,now)
assert '昨天' in mem.context('昨天没聊完的呢',pending,now)
assert not mem.topic('别提这事',pending,now)
assert not mem.topic('今天吃什么',pending,now)
assert not mem.topic('早安',pending+[row('早啊',100)],now)
assert not mem.topic('早安',[row('我住院的事情，明天继续聊，我在医院')],now)
assert not mem.topic('继续聊',pending+[row('别再提了',500)],now)
assert not mem.topic('继续聊',pending+[row('已经解决了',300)],now)
assert not mem.topic('继续聊',pending,now+9*86400)
assert '海报' in mem.topic('昨天说到哪了',[row('我要改社团招新的海报',86500),row('明天接着讲')],now)
assert not mem.context('好',[],now)
assert '轻快' in mem.nuance('我回来啦',[row('好',20,'her','开心')],now)
assert '轻快' not in mem.nuance('我好难受',[row('好',20,'her','开心')],now)
assert '轻快' not in mem.nuance('好',[row('好',86400,'her','开心')],now)
assert '兴致' in mem.nuance('早呀',[row('好',8*3600,'her','难过'),row('唉',7*3600,'her','难过')],now)
assert '兴致' not in mem.nuance('已经好多了',[row('唉',10,'her','难过')],now)
assert '语气词' in mem.nuance('好',[row('嗯，好呀',1,'her'),row('唔，行呀',2,'her')],now)
assert '安静' in dialogue.direction('安静陪我') and '计划' in dialogue.direction('你在干嘛')
wish=dict(kind='wish',at=(now-86400)*1000,herWish=1,note='私人内容')
assert '昨天' in mem.seaside(wish,now) and '私人内容' not in mem.seaside(wish,now)
assert '贝壳收齐' in mem.seaside(wish,now)
assert not mem.clean(dict(kind='skip',mine=0,hers=5,at=now*1000),now)
assert '私人内容' not in mem.seaside(dict(kind='shell',at=now*1000,gift='私人内容'),now)
assert not mem.clean(dict(kind=['wish'],at=now*1000),now)
assert not mem.clean(dict(kind='wish',at=(now+3600)*1000),now)
with tempfile.TemporaryDirectory() as folder:
    with patch.object(cb,'DB',str(Path(folder)/'chat.db')):
        at=(int(time.time())-86400*4)*1000
        parts=[dict(t='text',v='刚才那个')]
        cb.record_bay(parts,dict(kind='shell',gift='日光贝',at=at,secret='私人内容'),'刚才那个')
        cb.save('me',parts)
        assert '私人内容' not in json.dumps(cb.history(),ensure_ascii=False)
        assert '日光贝' in cb.compose_turn('那次的贝壳还记得吗','')
        assert '日光贝' not in cb.compose_turn('不想聊贝壳了','')
        assert '日光贝' not in cb.compose_turn('今天吃什么','')
        assert '日光贝' not in cb.compose_turn('贝壳呢','','[海边回忆] 新的')
print('Overnight topic, change of mind, mood decay, style, privacy, persisted recall pass')

assert '海报' in mem.topic('昨天说到哪了',[row('我在改社团招新的海报')],now)
assert not mem.topic('昨天说到哪了',pending+[row('别提了',100)],now)
with tempfile.TemporaryDirectory() as folder:
    dbname=str(Path(folder)/'life.db')
    with mem.closing(mem.sqlite3.connect(dbname)) as db:
        db.execute('create table sample(ts real primary key, asleep integer,energy real,fatigue real)')
        morning=mem.datetime(2026,12,12,9,tzinfo=mem.LOCAL).timestamp()
        db.executemany('insert into sample values(?,?,.23,.8)',[(morning-i*300,int(12<i<68)) for i in range(133)])
        db.commit()
        assert '凌晨' in mem.overnight(dbname,morning,'早安')
        assert not mem.overnight(dbname,morning,'中午吃什么')
        db.execute('delete from sample where ts<?',(morning-3600,));db.commit()
        assert not mem.overnight(dbname,morning,'昨晚睡得好吗')
print('Overnight samples and missing data pass')

bag=[row('糯米那张照片我想印在帆布袋上，袋子选杏色，明天接着聊')]
assert '杏色' in mem.context('昨天我说的袋子是什么颜色来着',bag,now)
assert '糯米' in mem.context('我改了袋子以后，图案和底色各是什么？',bag,now)
assert not mem.lookup('昨天的袋子呢',bag+[row('别再提袋子了',80)],now)
assert not mem.lookup('昨天的袋子呢',[row('给你我的密码，袋子')],now)
print('Subject-specific followups pass')
