import os,sys,tempfile,time
from pathlib import Path
from unittest.mock import patch
sys.path.insert(0,str(Path(__file__).parent/'brain'))
import chat_bridge as cb
from tide_context import sections
assert '七分娇' in sections('## 她是谁\n## 核心性格','','晚安')[1]
low=cb.moment_line({'vitals':{'heat':0,'desire':0}},'早呀')
v={'vitals':{'heat':85,'desire':90,'lactation':{'right':91}}}
assert '胀' in cb.moment_line(v,'早呀') and '胀' not in low
assert not cb.moment_line(v,'今天难受')
assert '恶意' not in cb.moment_line({'vitals':{'heat':'恶意'}},'你好')
with tempfile.TemporaryDirectory() as tmp, patch.multiple(cb,DB=str(Path(tmp)/'test.db'),QZONE_STORE=str(Path(tmp)/'posts.json'),new_session=lambda:'daily-test',_load=lambda:{'session_id':'a'},_save=lambda x:None,_quiet_requested=lambda:False,cfg_get=lambda:{},scene_line=lambda:''):
    cb.init_db()
    def interrupt(*args):
        cb._mark_incoming()
        return '刚刚想起一件怪好笑的事',''
    with patch.object(cb,'_send_hidden',interrupt):
        assert cb._outreach('','a',{},time.time()-1) is None
        assert not cb.history(1)
    import gc
    gc.collect()
    if os.name=='posix':
        with patch.object(cb,'_send_hidden',return_value=('今天想早点睡啦','')) as gen:
            with patch.object(cb,'_load',return_value={}):
                assert cb.qzone_write()['ok'] and not cb.qzone_write()['ok']
                assert gen.call_args.args[1]=='daily-test'
            assert len(cb.qzone_posts())==gen.call_count==1
print('Daily, state and interruption checks passed')
