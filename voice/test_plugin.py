import ast, asyncio, re
from pathlib import Path
from types import SimpleNamespace as S
tree=ast.parse(Path('voice/astrbot_plugin_xiaoyuwan_breeze/main.py').read_text(encoding='utf-8-sig'))
klass=next(n for n in tree.body if isinstance(n,ast.ClassDef))
method=next(n for n in klass.body if n.name=='deliver_voice')
method.decorator_list=[]
class Plain:
 def __init__(self,text): self.text=text
class Event:
 def __init__(self):
  self.result=S(chain=[Plain('今天晚上的风可舒服了。你要不要出去走走？')],is_llm_result=lambda:True,result_content_type=1)
  self.sent=[]
 def get_extra(self,k,d): return k=='xiaoyuwan_breeze_requested'
 def get_result(self): return self.result
 async def send(self,m): self.sent.extend(m.chain)
def fail_second(piece):
 if piece.startswith('你'): raise RuntimeError()
 return piece
scope=dict(AstrMessageEvent=Event,Plain=Plain,ResultContentType=S(STREAMING_RESULT=2,STREAMING_FINISH=3),asyncio=asyncio,re=re,
           split_reply=lambda t:['今天晚上的风可舒服了。','你要不要出去走走？'],synthesize=fail_second,
           MessageChain=lambda **kw:S(**kw),logger=S(info=lambda *args:None))
exec(compile(ast.Module(body=[method],type_ignores=[]),'plugin','exec'),scope)
async def test():
 self=S(busy=asyncio.Lock()); event=Event()
 await scope['deliver_voice'](self,event)
 assert event.sent==['今天晚上的风可舒服了。']
 assert [p.text for p in event.result.chain]==['你要不要出去走走？']
 scope['synthesize']=lambda t:t
 event=Event()
 await scope['deliver_voice'](self,event)
 assert len(event.sent)==2 and not event.result.chain
asyncio.run(test())
print('voice send order and text fallback pass')
