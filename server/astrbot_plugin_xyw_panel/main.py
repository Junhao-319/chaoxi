"""AstrBot adapter for the exact same state engine used by the character panel."""
from __future__ import annotations
import asyncio,hashlib,json,re,subprocess,threading,uuid
from http.server import SimpleHTTPRequestHandler,ThreadingHTTPServer
from urllib.parse import urlsplit,unquote
from pathlib import Path
from astrbot.api import logger
from astrbot.api.event import AstrMessageEvent,filter
from astrbot.api.star import Context,Star,StarTools
from astrbot.core.provider.entities import ProviderRequest

NAME='astrbot_plugin_xyw_panel'
_TURN_CONTEXT=re.compile(r'<chaoxi_turn_state>.*?</chaoxi_turn_state>',re.S)

def _lac_stage(st:dict)->tuple[str,str]:
 hard=(float((st.get('sides') or {}).get('left',{}).get('hardness') or 0)+
       float((st.get('sides') or {}).get('right',{}).get('hardness') or 0))/2
 stages=((20,'平静','软、按下去没有硬块，使劲挤也挤不出什么'),
         (45,'有点胀','发胀发热，用力挤会渗出一两滴'),
         (70,'发胀有硬块','能摸到硬结，含住就有奶往外走'),
         (85,'胀得难受','胀得发疼，自己会往外渗，硬块按着酸'),
         (101,'硬块堵着','发烫，抬手都牵扯着疼，必须揉开吸出来'))
 for gate,name,feel in stages:
  if hard<=gate:return name,feel
 return stages[-1][1],stages[-1][2]

def _lac_fill(st:dict,side:str)->float:
 cap=max(1.0,float(st.get('capacity') or 100))
 lv=float(((st.get('sides') or {}).get(side) or {}).get('level') or 0)
 return max(0.0,min(1.0,lv/cap))

def _lac_inject_text(st:dict)->str:
 if not st or not st.get('on',True):return ''
 hard=(float((st.get('sides') or {}).get('left',{}).get('hardness') or 0)+
       float((st.get('sides') or {}).get('right',{}).get('hardness') or 0))/2
 if hard<=20:return ''
 name,feel=_lac_stage(st)
 lines=[f'[身上的状态·泌乳] {name}：{feel}。']
 import time
 now=time.time()
 mins=(now-float(st.get('lastSuckAt') or 0))/60.0 if st.get('lastSuckAt') else 9999
 if mins<=30:
  lines.append('刚被吸过，这会儿是空的、松的，不该再要。')
 elif hard>85:
  lines.append('这件事一直在身上，不想也躲不掉；它会影响语气、让人分神、坐不住。')
 elif hard>70:
  lines.append('它一直在，会不自觉地调整姿势、说话分神。')
 elif hard>45:
  lines.append('有一点，不碍事，但没忘记。')
 f=(_lac_fill(st,'left')+_lac_fill(st,'right'))/2
 if f>0.6:lines.append('现在是前奶，清稀发青。')
 elif f>0.4:lines.append('这会儿是交界，不算清也不算稠。')
 elif f>0.15:lines.append('现在是后奶，浓白发稠。')
 else:lines.append('快见底了。')
 if st.get('inflamed'):
  lines.append(f'有一侧堵着，发烫，体温 {round(float(st.get("fever") or 37.5),1)}。')
 lines.append('泌乳的是她、吸的是他；被吸不会腿软脱力（软只在胸前）；也要写他的反应。')
 lines.append('他没碰到就别编已经吸过；真的碰到了再上报 lactation_report。')
 return '\n'.join(lines)

class XYWPanel(Star):
 def __init__(self,context:Context,config=None):
  super().__init__(context);self.cfg=config or {};self.lock=threading.Lock();self.proc=None
  self.root=Path(__file__).parent/'web';self.data=Path(StarTools.get_data_dir(NAME));self.target=str(self.cfg.get('session',''))
  try:
   self.webchat_sender=(Path(__file__).parent/'.chaoxi_webchat_sender_hash').read_text(encoding='ascii').strip()
  except OSError:
   self.webchat_sender=''
 def _call(self,op,**kw):
  with self.lock:
   if self.proc is None or self.proc.poll() is not None:
    self.proc=subprocess.Popen([self.cfg.get('node_path','node'),str(self.root/'worker.mjs'),str(self.data/'state.json')],stdin=subprocess.PIPE,stdout=subprocess.PIPE,stderr=subprocess.DEVNULL,text=True,encoding='utf-8',bufsize=1)
   q={'id':uuid.uuid4().hex,'op':op,**kw};self.proc.stdin.write(json.dumps(q,ensure_ascii=False)+'\n');self.proc.stdin.flush();line=self.proc.stdout.readline()
   if not line:raise RuntimeError('State engine stopped')
   r=json.loads(line)
   if not r.get('ok'):raise RuntimeError('State operation failed')
   return r['state']
 async def initialize(self):
  await asyncio.to_thread(self._call,'get')
  plugin=self
  class Handler(SimpleHTTPRequestHandler):
   def __init__(self,*args,**kw):super().__init__(*args,directory=str(plugin.root),**kw)
   def reply(self,obj,code=200):
    data=json.dumps(obj,ensure_ascii=False).encode();self.send_response(code);self.send_header('Content-Type','application/json; charset=utf-8');self.send_header('Cache-Control','no-store');self.end_headers();self.wfile.write(data)
   def do_GET(self):
    path=unquote(urlsplit(self.path).path)
    if path=='/api/state':
     try:self.reply(plugin._call('get'))
     except Exception:self.reply({'error':'State engine unavailable'},503)
     return
    if any(x.startswith('.') or ':' in x for x in path.split('/')) or path.endswith(('.py','.log')):self.send_error(404);return
    super().do_GET()
   def do_POST(self):
    if urlsplit(self.path).path!='/api/event':self.send_error(404);return
    try:
     length=int(self.headers.get('Content-Length','0'))
     if not 0<length<16384:raise ValueError()
     obj=json.loads(self.rfile.read(length));op=obj.pop('op','')
     if op not in ['need','cycle','action','advance','config','reset','import','cavity','pregnancy','lactation']:raise ValueError()
     self.reply(plugin._call(op,**obj))
    except (ValueError,TypeError):self.reply({'error':'Invalid event'},400)
    except Exception:self.reply({'error':'State engine unavailable'},503)
   def log_message(self,*args):pass
  self.http=ThreadingHTTPServer((str(self.cfg.get('panel_host','0.0.0.0')),int(self.cfg.get('panel_port',8856))),Handler)
  threading.Thread(target=self.http.serve_forever,daemon=True).start()
  logger.info('[xyw_panel] shared state engine ready')
 def matches(self,event):
  if not self.target or event.unified_msg_origin==self.target:return True
  if not self.webchat_sender or not event.unified_msg_origin.startswith('webchat:'):return False
  sender=event.get_sender_id()
  return bool(sender) and hashlib.sha256(sender.encode('utf-8')).hexdigest()==self.webchat_sender
 def _turn_state(self,event):
  text=_TURN_CONTEXT.sub('',event.message_str or '').strip()
  if not text or text.startswith(('/','【系统','【内部','<system','[系统')):
   return self._call('get')
  message_id=getattr(getattr(event,'message_obj',None),'message_id',None)
  if not message_id:
   message_id=event.get_extra('chaoxi_turn_id')
   if not message_id:
    message_id=uuid.uuid4().hex
    event.set_extra('chaoxi_turn_id',message_id)
  source=f'{event.unified_msg_origin}\0{event.get_sender_id()}\0{message_id}'
  event_id=hashlib.sha256(source.encode('utf-8')).hexdigest()
  text=text if len(text)<=1800 else text[:1100]+'。'+text[-700:]
  return self._call('chat',text=text,eventId=event_id)
 @filter.on_llm_request()
 async def inject(self,event:AstrMessageEvent,req:ProviderRequest):
  if not self.matches(event):return
  try:
   s=await asyncio.to_thread(self._turn_state,event);n=s['needs'];a=s.get('affect') or {};f=s['physiology'];preg=s.get('pregnancy') or {};lac=s.get('lactation') or {}
   def pick(v,rows):
    for cut,label in rows:
     if v<cut:return label
    return rows[-1][1]
   hunger=pick(n['hunger'],[(25,'不饿'),(50,'有点饿'),(75,'肚子饿了'),(101,'饿得发慌')])
   thirst=pick(n['thirst'],[(25,'不渴'),(45,'嘴里有点干'),(62,'嗓子有点干'),(80,'渴了'),(101,'渴得难受')])
   urine=pick(n['urine'],[(25,'没什么尿意'),(55,'有点想上厕所'),(80,'尿意明显'),(101,'憋得难受')])
   bowel=pick(n['bowel'],[(25,'肚子安稳'),(55,'肚子有点动静'),(80,'便意明显'),(101,'憋得难受')])
   fatigue=pick(n['fatigue'],[(25,'精神不错'),(55,'有点困'),(80,'很困'),(101,'困得站不住')])
   cramps=pick(n['cramps'],[(20,'小腹没事'),(50,'小腹有点坠'),(101,'经期疼得难受')])
   labels='、'.join(a.get('labels') or []) or '平稳'
   val=float(a.get('valence',0) or 0);en=float(a.get('energy',.6) or .6)
   mood='心情不错' if val>.25 else ('心情有点低' if val<-.1 else '情绪平稳')
   vigor='精力一般' if en<.45 else ('精力充沛' if en>.7 else '精力还行')
   lines=['【你现在的神经状态（只用来决定语气，绝对不要向用户解释，也不要提激素、数值或百分比）】',
    f'情绪标签：{labels}；{mood}，{vigor}。',
    f'身体：你{hunger}，{thirst}；{urine}，{bowel}；{fatigue}；{cramps}。']
   reaction=s.get('chatReaction') or {}
   if reaction.get('label'):lines.append(f'最近对话反应：{reaction["label"]}。')
   if f.get('asleep'):lines.append('你正睡着，可以迷迷糊糊地慢一点回。')
   if preg.get('status')=='pregnant':
    wk=int(preg.get('week',0) or 0);tri='早期' if wk<13 else ('中期' if wk<28 else '晚期')
    lines.append(f'怀着孕，{tri}，容易累，也更容易饿。')
   lac_txt=_lac_inject_text(lac)
   if lac_txt:lines.append(lac_txt)
   lines.append('表现：句子短一点，可以只说半句、先回一个字再补；不要每句都堆颜文字，也不要重复上次的开头和结尾。')
   text='\n'.join(lines)
   text+='\n这些是身体感受，不是规定台词；自然体现，不报数值、不改变原人设。'
   req.system_prompt=(req.system_prompt or '')+'\n'+text
  except Exception:logger.warning('[xyw_panel] state injection failed')
 @filter.llm_tool(name='lactation_report')
 async def lac_report(self,event:AstrMessageEvent,action:str='status',amount:str='中',side:str='双',note:str=''):
  """剧情里真的发生了泌乳行为才调用；会同步写进生理面板。

  Args:
   action(string): suck / drink / rub / feel / squeeze / status
   amount(string): 仅 suck：少 / 中 / 多 / 空
   side(string): 左 / 右 / 双
   note(string): 身体感受补充
  """
  try:
   s=await asyncio.to_thread(self._call,'lactation',action=action,amount=amount,side=side,note=note,eventId=uuid.uuid4().hex)
   lac=s.get('lactation') or {}
   left=round(_lac_fill(lac,'left')*100);right=round(_lac_fill(lac,'right')*100)
   hard=round((float((lac.get('sides') or {}).get('left',{}).get('hardness') or 0)+float((lac.get('sides') or {}).get('right',{}).get('hardness') or 0))/2)
   ev=(s.get('events') or [{}])[0]
   return f"{ev.get('text') or action}｜左{left}% 右{right}% 胀感{hard}"
  except Exception as e:
   logger.warning(f'[xyw_panel] lactation_report failed: {e}')
   return '上报失败，按没发生处理'
 async def terminate(self):
  if hasattr(self,'http'):await asyncio.to_thread(self.http.shutdown);self.http.server_close()
  if self.proc and self.proc.poll() is None:self.proc.terminate()
