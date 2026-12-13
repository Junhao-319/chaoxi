"""Offline protocol tests. No live requests or user history."""
import json
import sys
from pathlib import Path
from tempfile import TemporaryDirectory
from unittest.mock import patch
sys.path.insert(0,str(Path(__file__).parent/'brain'))
import tide_stage as stage
import chat_bridge as cb

assert '纸条内容' not in stage.recall(dict(kind='wish',note='纸条内容'))
assert not stage.recall(dict(kind='skip',mine=1,hers='9'))
assert '2跳' in stage.recall(dict(kind='skip',mine=2,hers=3))
with TemporaryDirectory() as directory:
    side = Path(directory)/'cue.json'
    a,b=stage.StageTurn(),stage.StageTurn()
    assert stage.publish(a.id,'【神态:温柔】我没哭',side)=='我没哭'
    assert a.face(side)['index']==9 and not b.face(side)
    assert stage.publish('', '【神态:调皮】',side)=='【神态:调皮】'
    for name in stage.CUES:
        message='【神态:'+name+'】其实我没哭 [普通文字] (｡･ω･｡)'
        for pos in range(len(message)):
            a=stage.StageTurn()
            clean=a.feed(message[:pos])+a.feed(message[pos:])+a.feed(final=True)
            assert clean=='其实我没哭 [普通文字] (｡･ω･｡)',repr(clean)
            assert a.face(side)['cue']==name
    assert b.feed('【神态:换装】真的')=='真的' and not b.face(side)
    assert b.feed('【神态:开')+b.feed(final=True)==''
    assert b.feed('我没哭')=='我没哭' and b.face(side) is None
    def stream(url,payload):
        assert '[舞台ID=' in payload['message']
        for piece in ['【','神态','：调','皮】','才','没有']:
            yield ('data:'+json.dumps(dict(type='plain',data=piece))).encode()
    with patch.multiple(cb,DB=str(Path(directory)/'test.db'),_load=lambda:dict(session_id='fake'),_save=lambda *_:None,
                        _req_json=stream,_body_now=lambda:{},day_line=lambda:'',slot_tone=lambda:'',scene_line=lambda *_:'',
                        body_line=lambda *_:'',outfit_line=lambda:'',_draw_ok=lambda:True,
                        send=lambda *_:([dict(t='text',v='【神态:微笑】好哦')],'fake','')):
        resp=cb.ask('测试')
        assert resp['face']['expr']=='smile' and resp['reply']=='好哦'
        output=list(cb.ask_stream('测试'))
        assert output[0][0]=='stage' and output[0][1]['cue']=='调皮'
        assert ''.join(v for k,v in output if k=='delta')=='才没有'
        assert output[-1][1]['face']==output[0][1]
        assert '神态' not in str(cb.history())
        assert cb.history()[-1]['parts'][0]['stage']['cue']=='调皮'
print('Tide stage protocol, nonce isolation, normal/stream and persisted clean text pass')

