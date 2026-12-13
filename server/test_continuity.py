import sys, tempfile, sqlite3, json, time
from pathlib import Path
from datetime import datetime, timedelta
from unittest.mock import patch
from concurrent.futures import ThreadPoolExecutor
sys.path.insert(0,str(Path(__file__).parent/'brain'))
import chat_bridge as cb, server as api, daily_wardrobe as w, continuity as c, dialogue as d
from contextlib import ExitStack

def run():
    for t, key in [('我今天好累','不好受'),('我好难受怎么办','选择'),('换个话题','停下'),('我考过了','高兴'),('你喜欢哪个','倾向'),('你误会了','纠正'),('你昨天去哪了','回忆'),('陪陪我','陪他'),('几点了','回答')]:
        assert key in d.direction(t), t
    assert '刚问' in d.direction('嗯','要去吗？',20)
    assert '刚问' not in d.direction('嗯','要去吗？',4000)
    assert '连续' in d.guide('好',[dict(who='her',ts=10,parts=[dict(t='text',v='好？')])]*2,15)
    now=dict(ts=3600,energy=.2,valence=.55,asleep=0,cramps=.61)
    records=[dict(now,ts=i,valence=.3) for i in range(1200,3601,300)]
    assert '松快' in c.feeling(now,records)
    assert '松快' not in c.feeling(now,records[:2])
    assert '小腹' in c.feeling(now,[])
    assert '刚醒' in c.feeling(now,[dict(now,ts=3300,asleep=1)])
    assert not c.scene(dict(schedule='上课'),dict(asleep=1))
    assert '醒着' in c.scene(dict(schedule='午睡'),now)
    assert '吃完' not in cb.slot_tone(12)
    with tempfile.TemporaryDirectory() as tmp, ExitStack() as stack:
        root=Path(tmp)
        db=str(root/'brain.db')
        with sqlite3.connect(db) as conn:
            conn.execute('create table kv(k text primary key,v text)')
        conn.close()
        cat=[dict(id=str(i),name='套装'+str(i),top='上衣'+str(i)) for i in range(3)]
        path=root/'catalog.json'
        path.write_text(json.dumps(dict(outfits=cat)),encoding='utf8')
        def setv(obj,k,v): stack.enter_context(patch.object(obj,k,v))
        for obj,k,v in [(api,'BRAIN',db),(api,'CATALOG',str(path)),(cb,'BRAIN_HOST',db),(cb,'CATALOG_HOST',str(path)),(cb,'DB',str(root/'chat.db')),(cb,'STATE',str(root/'state.json')),(cb,'LIFE_STATE',str(root/'plan.json'))]:
            setv(obj,k,v)
        with ThreadPoolExecutor(6) as pool:
            ids=list(pool.map(lambda _:cb.today_outfit()['id'],range(18)))
        assert len(set(ids))==1 and len(api.api_wardrobe()['history'])==1
        assert api.api_wardrobe()['current']['id']==ids[0]
        setv(api,'load_items',lambda:dict(items=dict(dress=[dict(id='d',name='白裙')])))
        assert api.api_fit_save({'dress':'d'})['ok']
        assert '白裙' in cb.outfit_line() and api.api_wardrobe()['current']['source']=='fit'
        assert api.api_wardrobe_wear(dict(id='2'))['ok'] and '上衣2' in cb.outfit_line()
        tomorrow=datetime.now(w.CST)+timedelta(days=1)
        assert w.daily_state(db,cb.WUMO,cat,tomorrow)[1]['id']!='2'
        setv(cb,'_life_state',lambda:dict(timeline=[dict(time='23:40-01:00',schedule='睡觉')]))
        assert cb._current_slot(0) and not cb._current_slot(60)
        for key,fn in dict(_load=lambda:dict(session_id='fake'),_save=lambda *_:None,_body_now=lambda:now,mood_line=lambda:'',_draw_ok=lambda:True,prune_msgs=lambda *_:None).items():
            setv(cb,key,fn)
        calls=[]
        reply='嗯，我听着呢 (｡･ω･｡)\n\n你接着说'
        def send(t,*a):
            calls.append(t)
            return [dict(t='text',v=reply)],'fake',''
        def stream(url,payload):
            calls.append(payload['message'])
            return [('data:'+json.dumps(dict(type='plain',data=reply))).encode()]
        setv(cb,'send',send)
        setv(cb,'_req_json',stream)
        assert cb.ask('陪陪我')['reply']==reply
        # Compare the two paths from the same conversational state.
        with patch.object(cb,'history',lambda *a,**kw:[]):
            assert list(cb.ask_stream('陪陪我'))[-1][1]['reply']==reply
        assert '表情挺多' in d.delivery('继续',cb.history())
        assert calls[0].split('[舞台ID=')[0]==calls[1].split('[舞台ID=')[0] and '陪他' in calls[0] and calls[0].endswith('</chaoxi_turn_state>')
        setv(cb,'_body_now',lambda:dict(asleep=1))
        setv(cb,'cfg_get',lambda:dict(proactive_enabled=True,proactive_from_hour=0,proactive_to_hour=24))
        setv(cb,'_send_hidden',lambda *_: (_ for _ in ()).throw(AssertionError('unexpected send')))
        assert cb.proactive(0,0) is None
        assert len(cb.history())==4
    print('continuity, dialogue, wardrobe, mock normal + streaming OK')

if __name__=='__main__':
    run()
