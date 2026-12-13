import os,sys,time,tempfile,json
from pathlib import Path
from unittest.mock import patch
sys.path.insert(0,str(Path(__file__).parent/'brain'))
import chat_bridge as c
with patch.object(c.threading,'Thread') as th:
    assert not c.note_activity('private title') and not c.note_activity({})
    assert c.note_activity('game') and '游戏' in c.activity_hint()
    assert th.call_count==1
    with patch.object(c.time,'time',return_value=time.time()+920):assert not c.activity_hint()
    assert c.note_activity('') and not c.activity_hint()
with tempfile.TemporaryDirectory() as tmp:
    dest=Path(tmp)/'items.json'
    dest.write_text(json.dumps({'him':[{'id':'m13','name':'眼罩'}],'lingerie':[{'id':'l02','name':'衣服'}]}))
    with patch.dict(os.environ,FISHBOOK_ITEMS=str(dest)):
        m={'pickedItem':{'id':'m13','saved':True}}
        assert '只预览' in c.moment_line(m,'刚才那个呢')
        assert '眼罩' not in c.moment_line(m,'今天吃什么')
        assert '保存' in c.moment_line({'pickedItem':{'id':'l02','saved':True}},'刚才那个呢')
        assert not c.moment_line({'pickedItem':{'id':'abc'}},'这个呢')
print('Category allowlist, expiry, preview/save and topic scope passed')

event={'dayEvent':'swing','at':int(time.time()*1000)}
assert '今天' in c.moment_line(event,'刚才荡秋千') and '秋千' in c.moment_line(event,'刚才荡秋千')
for invalid in [None, [], '伪造', {'dayEvent':[],'at':event['at']},dict(event,at=10**25),dict(event,dayEvent='other')]:
    assert not c.daily_hint(invalid,'秋千')
assert not c.moment_line(event,'别提秋千')
assert not c.moment_line(event,'今天难受')
assert not c.daily_hint(event,'验证码')
print('Daily recall allowed events, timestamps and topic changes passed')
