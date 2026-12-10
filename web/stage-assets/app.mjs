import {CHANNELS,fresh,restore,clock,setNeed,setCycle,period,phase,act,advance,metrics,signals,dominant,DESCRIPTIONS,log,clamp,fertility,pregnancyNote,ensureCavity,setCavity,cavityEvent,cavityZone,bellyAmount,setPregnancyWeek,ensureLactation,setLactation,lactationAct,lacAvgHard,lacStage,lacStatus} from './engine.mjs';
import {Avatar} from './avatar.mjs';
import {thirstyNote} from './physiology.mjs';
import {buildNeedReaction,buildActionReaction,buildInteractReaction,pickHeatLine} from './lines.mjs';
window.addEventListener('error',e=>{try{const t=document.getElementById('toast');if(t){t.textContent='脚本错误: '+(e.message||'unknown');t.classList.add('visible')}}catch{}});
const $=id=>document.getElementById(id),STORE='xyw-physio-studio-v1';
let state;try{state=restore(JSON.parse(localStorage.getItem(STORE)))}catch{state=fresh()}
ensureCavity(state);ensureLactation(state);
let serverState=false,remoteQueue=Promise.resolve(),expressionOverride=null,avatar;
let confirmedState=null,remotePending=0,readingState=false,renderFrame=0,writeGeneration=0;
const rangeEdits=new Map();
const embedded=parent!==window;
function repaint(){
 if(!renderFrame)renderFrame=requestAnimationFrame(()=>{renderFrame=0;render()});
}
function applyServerState(s){
 if(s?.version!==1||!s.needs)return false;
 confirmedState=s;
 state=structuredClone(s);
 for(const edit of rangeEdits.values())edit.apply(state,edit.value);
 serverState=true;
 text('state-source','与聊天同步');
 if(embedded)parent.postMessage({type:'chaoxi-physio-state',state:s},location.origin);
 repaint();
 return true;
}
async function readServerState(){
 if(readingState||remotePending)return;
 readingState=true;
 const generation=writeGeneration;
 const ac=new AbortController();
 const timer=setTimeout(()=>ac.abort(),3200);
 try{
  const r=await fetch('../physio/api/state',{cache:'no-store',signal:ac.signal});
  if(!r.ok)throw Error();
  const s=await r.json();
  if(!remotePending&&generation===writeGeneration)applyServerState(s);
 }catch{
  if(serverState)text('state-source','暂时离线');
 }finally{clearTimeout(timer);readingState=false}
}
function remote(op,data={},finish){
 remotePending++;
 writeGeneration++;
 remoteQueue=remoteQueue.then(async()=>{
  const r=await fetch('../physio/api/event',{method:'POST',headers:{'Content-Type':'application/json'},keepalive:true,
   signal:AbortSignal.timeout(6500),body:JSON.stringify({op,eventId:crypto.randomUUID(),...data})});
  if(!r.ok)throw Error();
  const incoming=await r.json();
  if(incoming?.version!==1||!incoming.needs)throw Error();
  finish?.();
  applyServerState(incoming);
 }).catch(()=>{
  finish?.();
  if(confirmedState)applyServerState(confirmedState);
  text('state-source','同步失败');
  toast('修改未保存，连接恢复后可重试');
 }).finally(()=>remotePending--);
 return remoteQueue;
}
function bindRange(input,apply,op,payload,react){
 if(!input)return;
 let timer=0,lastSent=null;
 function commit(){
  clearTimeout(timer);
  const edit=rangeEdits.get(input.id);
  if(!edit||edit===lastSent)return;
  lastSent=edit;
  remote(op,payload(edit.value),()=>{
   if(rangeEdits.get(input.id)===edit)rangeEdits.delete(input.id);
  });
 }
 input.oninput=()=>{
  const value=Number(input.value);
  apply(state,value);
  repaint();
  react?.(value);
  if(serverState){
   rangeEdits.set(input.id,{apply,value});
   clearTimeout(timer);
   timer=setTimeout(commit,240);
  }else{
   clearTimeout(saveTimer);
   saveTimer=setTimeout(persist,300);
  }
 };
 input.onchange=()=>{if(rangeEdits.has(input.id)){clearTimeout(timer);timer=setTimeout(commit,100)}};
}
let main='idle',saveTimer,toastTimer,saveFailed=false,needSpeakTimer=null;
const row=(name,value,max=100,color='#89d4cf',unit='')=>`<div class="data-row"><span>${name}</span><div class="meter" style="--meter-color:${color};--meter-value:${clamp(Number(value)/max,0,1)}"><span></span></div><b>${value}${unit}</b></div>`;
function toast(text){$('toast').textContent=text;$('toast').classList.add('visible');clearTimeout(toastTimer);toastTimer=setTimeout(()=>$('toast').classList.remove('visible'),2800)}
function persist(){clearTimeout(saveTimer);try{localStorage.setItem(STORE,JSON.stringify(state));saveFailed=false;$('save-status').textContent=`已保存 ${new Date().toLocaleTimeString('zh-CN',{hour:'2-digit',minute:'2-digit'})}`;}catch{saveFailed=true;$('save-status').textContent='保存失败';}}
function changed(){render();clearTimeout(saveTimer);saveTimer=setTimeout(persist,300)}
function sayNeed(key,value,opts={}){
 clearTimeout(needSpeakTimer);
 const delay=opts.force?0:420;
 needSpeakTimer=setTimeout(()=>{
  const reaction=buildNeedReaction(key,value,opts);
  if(reaction){avatar?.perform(reaction);toast(`${reaction.expression} · ${reaction.text}`)}
 },delay);
}
function sayAction(kind){
 if(['conceive','clear-pregnancy','set-pregnant'].includes(kind))return;
 runHeatScene(kind);
 const reaction=buildActionReaction(kind);
 if(reaction){avatar?.perform(reaction);toast(`${reaction.expression} · ${reaction.text}`)}
}
function sayInteract(kind){
 const reaction=buildInteractReaction(kind);
 if(reaction){avatar?.perform(reaction);toast(`${reaction.expression} · ${reaction.text}`)}
}
function withOutfit(fn,kind){
 fn();
 sayInteract(kind);
}
function action(type){
 if(type==='warm'&&!period(state))return;
 if(serverState){remote('action',{kind:type});sayAction(type);return}
 act(state,type);changed();sayAction(type);
}
function formatCavityLog(list){
 if(!list?.length)return '暂无事件';
 return list.slice(0,40).map(e=>`<div><time>${e.time||''}</time> ${e.text||''}</div>`).join('');
}
function renderWomb(){
 const cav=ensureCavity(state),preg=state.pregnancy||{};
 const pct=clamp(cav.storage/200,0,1);
 const tier=pct<.35?0:pct<.75?1:2;
 text('womb-tier',['渴求','满足','满溢'][tier]);
 text('womb-store-text',`${cav.storage.toFixed(1)} / 200`);
 text('womb-store-pct',`${Math.round(pct*100)}%`);
 const bar=$('womb-store-bar');if(bar?.parentElement)bar.parentElement.style.setProperty('--fill',String(pct));
 text('womb-desire',`${Math.round(cav.desire)} / 100`);
 let since='—';
 if(cav.lastIntimateAt){
  const now=(state.day-1)*1440+state.minutes;
  since=`${Math.max(0,(now-cav.lastIntimateAt)/60).toFixed(1)} 小时`;
 }
 text('womb-since',since);
 document.querySelectorAll('[data-womb]').forEach(b=>b.classList.toggle('active',Number(b.dataset.womb)===tier));
 const list=(cav.events||[]).slice(0,8).map(e=>{
  const d=Number(e.storage||0);
  return `<div><time>${e.time||''}</time><span>${e.text||''}</span><em>${d?`+${d}`:''}</em></div>`;
 }).join('');
 const ev=$('womb-events');
 if(ev&&ev.dataset.html!==list){ev.dataset.html=list;ev.innerHTML=list||'暂无事件'}
 const img=$('womb-img');
 if(img){
  const fade=Number($('womb-fade')?.value??60);
  img.style.opacity=String(0.25+fade/100*0.75);
  img.style.filter=`saturate(${1+fade/220}) contrast(${1+fade/500})`;
 }
}
function renderCavity(){
 renderWomb();
 const cav=ensureCavity(state),preg=state.pregnancy||{},m=metrics(state);
 const zone=cavityZone(cav.storage);
 const storePct=clamp(cav.storage/200,0,1);
 const desirePct=clamp(cav.desire/100,0,1);
 text('cav-storage-text',`${cav.storage.toFixed(1)} / 200`);
 text('cav-desire-text',`${Math.round(cav.desire)} / 100`);
 const sBar=$('cav-storage-bar'),dBar=$('cav-desire-bar');
 if(sBar?.parentElement)sBar.parentElement.style.setProperty('--fill',String(storePct));
 if(dBar?.parentElement)dBar.parentElement.style.setProperty('--fill',String(desirePct));
 const sIn=$('cav-storage'),dIn=$('cav-desire');
 setRangeValue(sIn,cav.storage);
 setRangeValue(dIn,cav.desire);
 document.querySelectorAll('#cav-zones li').forEach(li=>li.classList.toggle('active',Number(li.dataset.z)===zone.id));
 const pct=Math.round(storePct*100);
 text('cav-label-store',`${pct}%`);
 text('cav-label-core',cav.coreLinked||preg.status==='pregnant'?'已连接':'未连接');
 text('cav-core-status',cav.coreLinked||preg.status==='pregnant'?'已连接':'未连接');
 text('cav-core-note',preg.status==='pregnant'?`怀孕第 ${preg.week||0} 周 · 核心链接中`:'怀孕后自动链接核心。');
 text('cav-label-duct',cav.desire>70?'导管高负荷':cav.desire>35?'导管传导中':'导管待机');
 text('cav-label-outline',zone.label);
 text('cav-absorb-readout',`${Number(cav.absorbRate)||0} /h`);
 text('cav-heat',`${Math.round(35+storePct*8+desirePct*4)}%`);
 const nowMin=(state.day-1)*1440+state.minutes;
 const fmtDur=at=>{
  if(!at)return '—';
  const diff=Math.max(0,nowMin-at);
  return `${String(Math.floor(diff/60)).padStart(2,'0')}:${String(Math.floor(diff%60)).padStart(2,'0')}`;
 };
 text('cav-since-relief',fmtDur(cav.lastReliefAt));
 text('cav-maintain',fmtDur(cav.lastIntimateAt||cav.lastReliefAt));
 const mini=formatCavityLog(cav.events);
 const miniEl=$('cav-mini-log');
 if(miniEl&&miniEl.dataset.html!==mini){miniEl.dataset.html=mini;miniEl.innerHTML=mini}
 const abs=$('cav-absorb'),dec=$('cav-desire-decay');
 if(abs&&document.activeElement!==abs)abs.value=cav.absorbRate;
 if(dec&&document.activeElement!==dec)dec.checked=cav.desireDecay!==false;
 avatar?.setPregnancyBelly?.(0);
 renderLactation();
}
function renderLactation(){
 const lac=ensureLactation(state);
 // 显示层不改写权威状态；涨奶由 worker/advance 驱动
 const cap=Math.max(1,Number(lac.capacity)||100);
 const leftPct=Math.round((lac.sides.left.level/cap)*100);
 const rightPct=Math.round((lac.sides.right.level/cap)*100);
 const hard=Math.round(lacAvgHard(lac));
 text('lac-stage',lac.on?lacStage(lac):'关闭');
 text('lac-left',`${leftPct}%`);
 text('lac-right',`${rightPct}%`);
 text('lac-hard',String(hard));
 text('lac-flow',`${lac.flow||1} 档`);
 text('lac-status',lacStatus(lac));
 text('lac-left-out',String(Math.round(lac.sides.left.level)));
 text('lac-right-out',String(Math.round(lac.sides.right.level)));
 text('lac-hard-out',String(hard));
 const on=$('lac-on'),ls=$('lac-left-slider'),rs=$('lac-right-slider'),hs=$('lac-hard-slider');
 if(on&&document.activeElement!==on)on.checked=!!lac.on;
 setRangeValue(ls,lac.sides.left.level,cap);
 setRangeValue(rs,lac.sides.right.level,cap);
 setRangeValue(hs,hard);
}
$('needs-grid').innerHTML=Object.entries(CHANNELS).filter(([key])=>key!=='heart').map(([key,c])=>`<div class="need" id="need-${key}" style="--need-color:${c.color}"><label for="need-input-${key}">${c.label}<output id="need-output-${key}">0</output></label><input id="need-input-${key}" data-need="${key}" type="range" min="0" max="100" step="1" value="${state.needs[key]}" aria-label="${c.label}"><span class="level" id="need-level-${key}">·</span></div>`).join('');
document.querySelectorAll('[data-need]').forEach(el=>{
 const key=el.dataset.need;
 bindRange(el,(s,v)=>setNeed(s,key,v),'need',value=>({key,value}),v=>sayNeed(key,v));
});
function changeWeek(week){
 if(serverState)return remote('pregnancy',{week});
 setPregnancyWeek(state,week);changed();
}
document.querySelectorAll('[data-action]').forEach(el=>el.addEventListener('click',()=>{
 if(el.dataset.action==='set-pregnant'){
  const onCavity=document.body.dataset.view==='cavity';
  const slider=$(onCavity?'cav-preg-week':'preg-week-slider')||$('preg-week-slider')||$('cav-preg-week');
  const w=Number(slider?.value||0)||1;
  changeWeek(w);return;
 }
 if(el.dataset.action==='clear-pregnancy'){
  changeWeek(0);return;
 }
 action(el.dataset.action);
}));
let bubbleTimer=0;
function showSpeechBubble(text,ms=2200){
 const el=$('speech-bubble');if(!el||!text)return;
 el.textContent=text;el.classList.remove('hidden');
 clearTimeout(bubbleTimer);bubbleTimer=setTimeout(()=>el.classList.add('hidden'),ms);
}
window.addEventListener('physio-line',e=>{
 if(!e.detail?.text)return;
 if(e.detail.bubble)showSpeechBubble(e.detail.text,e.detail.ms||2200);
 else toast(e.detail.text);
});
function hideStageContext(){$('stage-context')?.remove()}
function openStageContext(x,y){
 hideStageContext();
 if(!avatar?.ready)return toast('模型未就绪');
 const menu=document.createElement('div');
 menu.id='stage-context';menu.className='stage-context';
 menu.style.left=Math.min(x,innerWidth-180)+'px';
 menu.style.top=Math.min(y,innerHeight-280)+'px';
 const items=[
  ['表情动作面板',()=>$('open-stage-console').click()],
  ['说句话…',()=>promptSay()],
  ['万圣节舞蹈',()=>avatar.dance('halloween')],
  ['无名小舞蹈',()=>avatar.dance('wuming')],
  ['比心小舞蹈',()=>avatar.dance('bixin')],
  ['左右摇',()=>avatar.dance('sway')],
  ['律动',()=>avatar.dance('beat')],
  ['消除动作',()=>{avatar.stopAllActions();expressionOverride=null;sayInteract('stop_actions')}],
  ['清除表情',()=>{expressionOverride=null;avatar.expressionHold=null;avatar.setExpression(null)}],
  ['消除舞蹈',()=>avatar.stopDance()],
 ];
 for(const [label,fn] of items){
  const b=document.createElement('button');b.type='button';b.textContent=label;
  b.onclick=()=>{hideStageContext();fn();toast(label)};
  menu.append(b);
 }
 document.body.append(menu);
 const closer=ev=>{if(!menu.contains(ev.target)){hideStageContext();removeEventListener('pointerdown',closer)}};
 setTimeout(()=>addEventListener('pointerdown',closer),0);
}
function promptSay(){
 const input=$('stage-chat-input');
 if(input){input.focus();input.select?.();return}
 const text='';
 if(!text?.trim())return;
 showSpeechBubble(text.trim(),2600);
 avatar.speaking=true;avatar.mouth=.35;
 avatar.expressionHold={key:'爱心眼',until:performance.now()+2600};
 avatar.setExpression('爱心眼');
 import('./lines.mjs').then(({speakLine})=>{
  speakLine(text.trim(),{emotion:0,tier:'mid',onBoundary:()=>{avatar.mouth=.5+Math.random()*.35},onEnd:()=>{avatar.speaking=false;avatar.mouth=0}});
 });
}
function sendStageChat(text){
 const t=(text||'').trim();if(!t)return;
 showSpeechBubble(t,2800);
 avatar.speaking=true;avatar.mouth=.35;
 avatar.expressionHold={key:'爱心眼',until:performance.now()+2800};
 avatar.setExpression('爱心眼');
 import('./lines.mjs').then(({speakLine})=>speakLine(t,{emotion:0,tier:'mid',onBoundary:()=>{avatar.mouth=.5+Math.random()*.35},onEnd:()=>{avatar.speaking=false;avatar.mouth=0}}));
}
$('stage-chat')?.addEventListener('submit',async e=>{
 e.preventDefault();
 const input=$('stage-chat-input');const v=input?.value||'';
 if(!v.trim())return;
 if(embedded){
  const button=e.currentTarget.querySelector('button');
  button.disabled=true;
  try{
   await remoteQueue;
   parent.postMessage({type:'chaoxi-chat-draft',text:v.trim()},location.origin);
  }finally{button.disabled=false}
 }
 else{input.value='';sendStageChat(v)}
});
if(embedded){
 const form=$('stage-chat');
 form.querySelector('button').textContent='去聊天';
 const reference=document.createElement('button');
 reference.type='button';
 reference.textContent='引用状态';
 reference.title='把状态填进聊天草稿';
 reference.onclick=()=>{
  const parts=[`精力 ${Math.round(state.energy)}%`];
  if(state.needs.thirst>65)parts.push('口渴');
  if(state.needs.hunger>62)parts.push('饿了');
  if(state.needs.fatigue>62)parts.push('很困');
  if(period(state)&&state.needs.cramps>45)parts.push('经期不适');
  const draft=$('stage-chat-input').value.trim();
  parent.postMessage({type:'chaoxi-chat-draft',text:[`【小鱼丸当前状态】${parts.join('，')}`,draft].filter(Boolean).join('\n')},location.origin);
 };
 form.appendChild(reference);
}
window.addEventListener('physio-context',e=>openStageContext(e.detail.x,e.detail.y));
window.addEventListener('physio-say-prompt',()=>promptSay());
document.addEventListener('keydown',e=>{
 if(e.ctrlKey&&e.key==='/'){e.preventDefault();promptSay()}
});
const tools=$('stage-tools');
[['stop-actions','消除动作'],['quick-reset-expr','清除表情']].forEach(([id,label])=>{
 const b=document.createElement('button');b.id=id;b.textContent=label;tools.append(b);
});
function addConsoleSection(body,title,buttons){
 const sec=document.createElement('section');
 sec.innerHTML=`<h3>${title}</h3>`;
 const grid=document.createElement('div');grid.className='console-grid';
 for(const item of buttons){
  const b=document.createElement('button');b.type='button';b.textContent=item.label;
  b.onclick=item.onClick;
  grid.append(b);
 }
 sec.append(grid);body.append(sec);
}
function buildStageConsole(host){
 const body=host||$('console-body');if(!body)return;
 if(!avatar?.ready){body.innerHTML='<p class="muted" style="padding:14px">模型加载中，稍后自动出现动作列表…</p>';return}
 const cat=avatar.catalog();
 const motionMap=(Object.keys(cat.motions||{}).length?cat.motions:null)||avatar._motionFallback||{};
 const expList=(cat.expressions?.length?cat.expressions:null)||(avatar._expressionFallback||[]).filter(e=>e?.Name&&!['neutral','smile','angry','troubled','blush'].includes(e.Name)).map((e,i)=>({name:e.Name,index:i}));
 body.replaceChildren();

 addConsoleSection(body,'装扮',[
  {label:'露胸口',onClick:()=>withOutfit(()=>avatar.setOutfit({chest:false}),'chest_open')},
  {label:'盖胸口',onClick:()=>withOutfit(()=>avatar.setOutfit({chest:true}),'chest_close')},
  {label:'出尾巴',onClick:()=>withOutfit(()=>avatar.setOutfit({tail:true}),'tail_on')},
  {label:'收尾巴',onClick:()=>withOutfit(()=>avatar.setOutfit({tail:false}),'tail_off')},
  {label:'全部还原',onClick:()=>withOutfit(()=>avatar.setOutfit({chest:false,tail:false}),'reset_outfit')},
 ]);

 addConsoleSection(body,'跳舞',[
  {label:'万圣节舞蹈',onClick:async()=>{const ok=await avatar.dance('halloween');toast(ok===false?'跳舞失败':'万圣节舞蹈')}},
  {label:'无名小舞蹈',onClick:async()=>{const ok=await avatar.dance('wuming');toast(ok===false?'缺少 dance-wuming.webm':'无名小舞蹈')}},
  {label:'比心小舞蹈',onClick:async()=>{const ok=await avatar.dance('bixin');toast(ok===false?'缺少 dance-bixin.webm':'比心小舞蹈')}},
  {label:'左右摇',onClick:async()=>{const ok=await avatar.dance('sway');toast(ok===false?'跳舞失败':'左右摇')}},
  {label:'律动',onClick:async()=>{const ok=await avatar.dance('beat');toast(ok===false?'跳舞失败':'律动')}},
  {label:'消除舞蹈',onClick:()=>{avatar.stopDance();toast('已停舞')}},
 ]);
 addConsoleSection(body,'视线跟随',[
  {label:'自然',onClick:()=>{avatar.setGazeMode('natural');const s=$('gaze-mode');if(s)s.value='natural';toast('视线 · 自然')}},
  {label:'头为主',onClick:()=>{avatar.setGazeMode('head');const s=$('gaze-mode');if(s)s.value='head';toast('视线 · 头为主')}},
  {label:'全身',onClick:()=>{avatar.setGazeMode('full');const s=$('gaze-mode');if(s)s.value='full';toast('视线 · 全身')}},
 ]);
 addConsoleSection(body,'物理',[
  {label:'物理开',onClick:()=>{const c=$('physics-enabled');if(c)c.checked=true;applyAvatarLive();toast('物理已开')}},
  {label:'全部冻结',onClick:()=>{const c=$('physics-enabled');if(c)c.checked=false;applyAvatarLive();toast('物理已冻')}},
  {label:'强度 50',onClick:()=>{const s=$('physics-strength');if(s){s.value=50;text('physics-strength-out','50')}applyAvatarLive()}},
  {label:'强度 85',onClick:()=>{const s=$('physics-strength');if(s){s.value=85;text('physics-strength-out','85')}applyAvatarLive();toast('摸脸更跟手')}},
  {label:'风力 0',onClick:()=>{const s=$('physics-wind');if(s){s.value=0;text('physics-wind-out','0')}applyAvatarLive()}},
  {label:'风力 60',onClick:()=>{const s=$('physics-wind');if(s){s.value=60;text('physics-wind-out','60')}applyAvatarLive();toast('发丝有风')}},
  {label:'缩放复位',onClick:()=>{avatar.setUserScale(1);toast('缩放 100%')}},
 ]);
 const saySec=document.createElement('section');
 saySec.innerHTML='<h3>说句话</h3>';
 const sayRow=document.createElement('div');sayRow.className='stage-say';
 const sayInput=document.createElement('input');sayInput.placeholder='回车发送，她头顶冒气泡';
 const sayBtn=document.createElement('button');sayBtn.type='button';sayBtn.textContent='发送';
 const sendSay=()=>{const t=sayInput.value.trim();if(!t)return;sayInput.value='';showSpeechBubble(t,2600);avatar.speaking=true;avatar.mouth=.35;avatar.expressionHold={key:'爱心眼',until:performance.now()+2600};avatar.setExpression('爱心眼');import('./lines.mjs').then(({speakLine})=>speakLine(t,{emotion:0,tier:'mid',onBoundary:()=>{avatar.mouth=.5+Math.random()*.35},onEnd:()=>{avatar.speaking=false;avatar.mouth=0}}));toast('已发送')};
 sayBtn.onclick=sendSay;sayInput.addEventListener('keydown',e=>{if(e.key==='Enter'){e.preventDefault();sendSay()}});
 sayRow.append(sayInput,sayBtn);saySec.append(sayRow);body.append(saySec);

 const expSec=document.createElement('section');
 expSec.innerHTML='<h3>全部表情</h3>';
 const expGrid=document.createElement('div');expGrid.className='console-grid';
 for(const item of expList){
  const b=document.createElement('button');b.type='button';b.textContent=item.name;
  b.onclick=async()=>{
   expressionOverride=null;
   const ok=await avatar.previewExpression(item.name,30000);
   toast(ok?'表情 · '+item.name:'表情播放失败 · '+item.name);
  };
  expGrid.append(b);
 }
 expSec.append(expGrid);body.append(expSec);

 const groupOrder=['Outfit','Emotion','Talk','Hand','Dance','Tap','Idle','Custom'];
 const skipGroups=new Set(['Dance','Outfit','Hand','Tap']);
 const groups=[...groupOrder.filter(g=>!skipGroups.has(g)&&motionMap[g]?.length),...Object.keys(motionMap).filter(g=>!groupOrder.includes(g)&&!skipGroups.has(g))];
 for(const group of groups){
  const list=motionMap[group]||[];if(!list.length)continue;
  if(group==='Idle'){
   const sec=document.createElement('section');
   sec.innerHTML='<h3>待机</h3>';
   const grid=document.createElement('div');grid.className='console-grid';
   const b=document.createElement('button');b.type='button';b.textContent='回到待机';
   b.onclick=async()=>{const ok=await avatar.toIdle();toast(ok===false?'待机恢复失败':'已回到待机')};
   grid.append(b);sec.append(grid);body.append(sec);
   continue;
  }
  const sec=document.createElement('section');
  sec.innerHTML=`<h3>动作 ${group}</h3>`;
  const grid=document.createElement('div');grid.className='console-grid';
  for(const m of list){
   const b=document.createElement('button');b.type='button';b.textContent=m.name;
   b.onclick=async()=>{
    if(group==='Dance'){
     const which=/比心/.test(m.name)?'bixin':/无名/.test(m.name)?'wuming':/万圣|halloween/i.test(m.name)?'halloween':/律动/.test(m.name)?'beat':'sway';
     const ok=await avatar.dance(which);
     toast(ok===false?`动作失败 · ${m.name}`:`Dance · ${m.name}`);
     return;
    }
    const ok=await avatar.playMotion(group,m.index,{loop:group==='Idle',priority:3,replace:true});
    toast(ok===false?`动作失败 · ${m.name}`:`${group} · ${m.name}`);

   };
   grid.append(b);
  }
  sec.append(grid);body.append(sec);
 }
}
bindRange($('cycle-slider'),setCycle,'cycle',day=>({day}),()=>{
 const f=fertility(state);sayNeed('fertility',f.window?80:f.score*100||10);
});
$('period-preview').onclick=()=>{if(serverState){remote('cycle',{day:2});return remote('need',{key:'cramps',value:65})}setCycle(state,2);setNeed(state,'cramps',65);changed();toast('经期第 2 天')};
$('toggle-time').onclick=()=>{if(serverState)return remote('config',{running:!state.running});state.running=!state.running;changed()};
$('skip-time').onclick=()=>{if(serverState)return remote('advance',{minutes:30});advance(state,30);log(state,'时间推进 30 分钟');changed()};
$('speed').onchange=e=>{if(serverState)return remote('config',{speed:Number(e.target.value)});state.speed=Number(e.target.value);changed()};
$('save').onclick=()=>{persist();toast(saveFailed?'保存失败':'已保存')};
$('clear-log').onclick=()=>{if(serverState){toast('连接模式保留记录');return;}state.events=[];changed()};
$('reset').onclick=()=>{if(!confirm('重置所有模拟数值？'))return;if(serverState)return remote('reset');state=fresh();log(state,'已恢复初始状态');changed()};
$('open-settings').onclick=()=>$('settings-dialog').showModal();
bindRange($('motion'),(s,v)=>{s.motion=v/100},'config',v=>({motion:v/100}));
const applyAvatarLive=()=>{
 if(!avatar)return;
 avatar.setGazeMode?.($('gaze-mode')?.value||'natural');
 avatar.setPhysics?.({
  enabled:$('physics-enabled')?.checked!==false,
  strength:Number($('physics-strength')?.value??50),
  wind:Number($('physics-wind')?.value??0),
 });
};
$('gaze-mode')?.addEventListener('change',()=>{applyAvatarLive();toast('视线 · '+($('gaze-mode').selectedOptions[0]?.textContent||''))});
$('physics-enabled')?.addEventListener('change',()=>{applyAvatarLive();toast($('physics-enabled').checked?'物理已开':'物理已冻')});
$('physics-strength')?.addEventListener('input',e=>{text('physics-strength-out',e.target.value);applyAvatarLive()});
$('physics-wind')?.addEventListener('input',e=>{text('physics-wind-out',e.target.value);applyAvatarLive()});
$('cycle-length').onchange=e=>{if(serverState)return remote('config',{cycleLength:Number(e.target.value)});state.cycle.length=Math.round(clamp(e.target.value,21,40));state.cycle.day=Math.min(state.cycle.day,state.cycle.length);changed()};
$('bleed-days').onchange=e=>{if(serverState)return remote('config',{bleedDays:Number(e.target.value)});state.cycle.bleedDays=Math.round(clamp(e.target.value,2,8));if(!period(state))state.needs.cramps=0;changed()};
$('auto-cycle').onchange=e=>{if(serverState)return remote('config',{autoCycle:e.target.checked});state.autoCycle=e.target.checked;changed()};
$('export-state').onclick=()=>{const blob=new Blob([JSON.stringify(state,null,2)],{type:'application/json'}),url=URL.createObjectURL(blob),a=document.createElement('a');a.href=url;a.download='小鱼丸-身体状态.json';a.click();setTimeout(()=>URL.revokeObjectURL(url),1000)};
$('import-state').onchange=async e=>{const file=e.target.files[0];if(!file)return;try{const j=JSON.parse(await file.text());if(j.version!==1||!j.needs)throw new Error();if(serverState){await remote('import',{state:j});return;}state=restore(j);log(state,'已导入状态');changed();toast('状态已导入')}catch{toast('文件格式不正确')}e.target.value=''};
for(const dialog of document.querySelectorAll('dialog'))dialog.addEventListener('click',e=>{if(e.target!==dialog)return;const r=dialog.getBoundingClientRect();if(e.clientX<r.left||e.clientX>r.right||e.clientY<r.top||e.clientY>r.bottom)dialog.close()});
function text(id,value){const el=$(id);if(!el)return;const s=String(value);if(el.textContent!==s)el.textContent=s}
function setRangeValue(input,value,max){
 if(!input)return;
 if(max!=null&&Number(input.max)!==max)input.max=String(max);
 if(Math.abs(Number(input.value)-value)>.0001)input.value=String(value);
}
function setMeter(id,value,max=100){const el=$(id);if(!el)return;const row=el.closest('.data-row');if(!row)return;const meter=row.querySelector('.meter');if(meter)meter.style.setProperty('--meter-value',String(clamp(Number(value)/max,0,1)));}
let lastHeavy='',heavyAt=0,lastChips='';
function fillRows(el,html){if(!el)return;if(el.dataset.html===html)return;el.dataset.html=html;el.innerHTML=html}
function render(forceHeavy=false){
 main=dominant(state,main);const m=metrics(state),v=signals(state),name=CHANNELS[main]?.label||'平静';
 const fert=fertility(state),preg=state.pregnancy||{};
 text('day',`DAY ${String(state.day).padStart(2,'0')}`);text('clock',clock(state));
 text('primary-state',name);text('main-feeling',name);text('pose-description',DESCRIPTIONS[main]);
 text('feeling-note',main==='idle'?'放松站立':DESCRIPTIONS[main]);
 text('comfort-label',Math.max(v.urine,v.bowel,v.cramps)>.65?'不适':'平稳');
 text('energy',`${Math.round(state.energy)}`);text('hydration',`${Math.round(state.hydration)}%`);text('sleep',`${state.sleepHours.toFixed(1)}h`);
 text('phase-tag',phase(state));text('cycle-phase',phase(state));text('cycle-day',state.cycle.day);text('cycle-total',`/ ${state.cycle.length}`);
 $('cycle-ring').style.setProperty('--progress',`${state.cycle.day/state.cycle.length*100}%`);
 setRangeValue($('cycle-slider'),state.cycle.day,state.cycle.length);
 text('cycle-output',state.cycle.day);
 text('cyc-estrogen',m.estrogen);text('cyc-progesterone',m.progesterone);
 text('cycle-note',preg.status==='pregnant'?'怀孕中 · 周期暂停':(period(state)?'经期中':fert.window?'易孕窗口':'周期中'));
 $('warm-button').disabled=!period(state);
 text('anger-val',m.anger);text('resent-val',m.resentment);
 setMeter('anger-val',m.anger);setMeter('resent-val',m.resentment);
 $('anger-flame').style.setProperty('--anger',String(clamp(m.anger/100,0,1)));
 text('anger-label',m.anger>60?'火大':m.resentment>40?'记仇中':'平静');
 text('preg-status',preg.status==='pregnant'?'怀孕中':fert.window?'易孕中':'未孕');
 const pregWeek=preg.status==='pregnant'?(preg.week||0):0;
 text('preg-week',pregWeek);
 text('preg-week-out',pregWeek);
 text('preg-note',pregnancyNote(state));
 text('fertile-val',m.fertile);text('hcg-val',m.hcg);
 $('preg-ring').style.setProperty('--progress',preg.status==='pregnant'?`${Math.min(100,pregWeek/40*100)}%`:`${m.fertile}%`);
 $('conceive-button').disabled=preg.status==='pregnant'||!fert.window;
 const weekSlider=$('preg-week-slider');
 setRangeValue(weekSlider,pregWeek);
 for(const key of Object.keys(CHANNELS)){
  if(key==='heart')continue;
  const value=Math.round(state.needs[key]);text(`need-output-${key}`,`${value}`);
  text(`need-level-${key}`,key==='thirst'?thirstyNote(value).slice(0,8):key==='cramps'&&!period(state)?'—':value<8?'无':value<35?'轻':value<70?'中':'强');
  const input=$(`need-input-${key}`);setRangeValue(input,value);
  if(key==='cramps'){input.disabled=!period(state);$(`need-${key}`).classList.toggle('disabled',!period(state));}
 }
 const chipKey=Object.entries(v).filter(([,x])=>x>.15).sort((a,b)=>b[1]-a[1]).slice(0,4).map(([k])=>k).join(',');
 if(chipKey!==lastChips){
  lastChips=chipKey;
  $('signal-chips').innerHTML=chipKey?chipKey.split(',').map(k=>`<span style="color:${CHANNELS[k].color}">${CHANNELS[k].label}</span>`).join(''):'<span>放松</span>';
 }
 text('heart-rate',m.heartRate);text('temperature',m.temperature);text('breathing',m.breathing);text('pressure',m.pressure);
 text('blood-sugar',m.bloodSugar);text('metabolism',`${m.metabolism}x`);
 text('toilet-note',`代谢 ${m.metabolism}x · 血容量 ${m.bloodVolume}%`);
 const heavyKey=`${Math.round(state.digest.stomach)}|${Math.round(state.digest.intestine)}|${Math.round(state.digest.colon)}|${Math.round(state.needs.urine)}|${Math.round(state.needs.bowel)}|${m.bloodVolume}|${m.sleepPressure}|${m.estrogen}|${m.progesterone}|${m.dopamine}|${m.cortisol}|${m.hcg}|${Math.round(state.physiology.crh*20)}`;
 const now=Date.now();
 if(forceHeavy||heavyKey!==lastHeavy||now-heavyAt>2000){
  lastHeavy=heavyKey;heavyAt=now;
  const level=100-state.needs.thirst;
  const steps=[['胃',state.digest.stomach,'#d1b375'],['小肠',state.digest.intestine,'#d8c88d'],['结肠',state.digest.colon,'#b299d1'],['水',level,'#38BDF8'],['膀胱',state.needs.urine,'#7cc6de'],['便',state.needs.bowel,'#c3a57d'],['血容',m.bloodVolume,'#e08a8a']];
  fillRows($('digestive-flow'),steps.map(([label,value,color],i)=>`${i?'<span class="flow-arrow">→</span>':''}<div class="digest-step" style="--fill-color:${color}"><div class="digest-vessel"><span style="--amount:${clamp(value,0,100)/100}"></span></div><small>${label}</small><strong>${Math.round(value)}</strong></div>`).join(''));
  fillRows($('environment'),row('睡眠压',m.sleepPressure,100,'#b9a1df')+row('体温',m.temperature,42,'#d993a0','°')+row('免疫',m.immune,100,'#a3b393')+row('疼痛',m.pain,100,'#d8969d')+row('雌激素',m.estrogen,100,'#ed9dab')+row('孕激素',m.progesterone,100,'#b39cd0')+row('血糖',m.bloodSugar,10,'#d9bd84'));
  fillRows($('neuro'),row('多巴胺',m.dopamine,100,'#d4b57c')+row('催产素',m.oxytocin,100,'#7fcaad')+row('皮质醇',m.cortisol,100,'#cf9aa9')+row('血清素',m.serotonin,100,'#8dadd2')+row('去甲肾',m.noradrenaline,100,'#96c9c5')+row('内啡肽',m.endorphin,100,'#d0af7a')+row('褪黑素',m.melatonin,100,'#b39cd0'));
  const f=state.physiology;
  fillRows($('regulation'),row('CRH',Math.round(f.crh*100),100,'#d49fb9')+row('ACTH',Math.round(f.acth*100),100,'#af9dd0')+row('肾上腺素',Math.round(f.adrenaline*100),100,'#d0af7a')+row('副交感',Math.round(f.acetylcholine*100),100,'#89d4cf')+row('胰岛素',Math.round(f.insulin*100),100,'#b1c1df')+row('胰高血糖素',Math.round(f.glucagon*100),100,'#d0af7a')+row('hCG',m.hcg,100,'#ed9dab'));
 }
 text('regulation-state',state.needs.tension>65?'应激':'稳定');
 const history=$('history');
 const hist=state.events.length?state.events.slice(0,3).map(e=>`${e.time} ${e.text}`).join(' · '):'暂无事件';
 if(history.textContent!==hist)history.textContent=hist;
 text('toggle-time',state.running?'暂停':'继续');
 if(document.activeElement!==$('speed'))$('speed').value=state.speed;
 setRangeValue($('motion'),state.motion*100);
 text('motion-output',`${Math.round(state.motion*100)}%`);
 if(document.activeElement!==$('cycle-length'))$('cycle-length').value=state.cycle.length;
 if(document.activeElement!==$('bleed-days'))$('bleed-days').value=state.cycle.bleedDays;
 if(document.activeElement!==$('auto-cycle'))$('auto-cycle').checked=state.autoCycle;
 renderCavity();
}
render(true);
$('womb-fade')?.addEventListener('input',()=>{text('womb-fade-out',`${$('womb-fade').value}%`);renderWomb()});
document.querySelectorAll('[data-womb]').forEach(b=>b.addEventListener('click',()=>{
 const target=[0,.5,1][Number(b.dataset.womb)]*200;
 // 渴求/满足/满溢：改储存量并出 storage 语音
 if(serverState){remote('cavity',{storage:target});sayNeed('storage',target/2,{force:true});return}
 setCavity(state,{storage:target});changed();sayNeed('storage',target/2,{force:true});
}));
bindRange($('cav-storage'),(s,storage)=>setCavity(s,{storage}),'cavity',storage=>({storage}),v=>sayNeed('storage',v/2));
bindRange($('cav-desire'),(s,desire)=>setCavity(s,{desire}),'cavity',desire=>({desire}),v=>sayNeed('desire',v));
function lacRemoteOrLocal(patch,speakHard){
 if(serverState){remote('lactation',patch);if(speakHard!=null)sayNeed('lactation',speakHard);return}
 setLactation(state,patch);changed();if(speakHard!=null)sayNeed('lactation',speakHard);
}
$('lac-on')?.addEventListener('change',e=>lacRemoteOrLocal({on:e.target.checked}));
bindRange($('lac-left-slider'),(s,left)=>setLactation(s,{left}),'lactation',left=>({left}));
bindRange($('lac-right-slider'),(s,right)=>setLactation(s,{right}),'lactation',right=>({right}));
const hardness=v=>({hardnessL:v,hardnessR:v});
bindRange($('lac-hard-slider'),(s,v)=>setLactation(s,hardness(v)),'lactation',hardness,v=>sayNeed('lactation',v));
document.querySelectorAll('[data-lac-act]').forEach(btn=>btn.addEventListener('click',()=>{
 const kind=btn.dataset.lacAct;
 if(serverState){remote('lactation',{action:kind});sayAction(kind==='squeeze'?'squeeze':kind);return}
 const {msg}=lactationAct(state,kind);changed();sayAction(kind);toast(msg);
}));
window.addEventListener('physio-lac',ev=>{
 const {action='feel',note=''}=ev.detail||{};
 if(serverState){remote('lactation',{action,note});sayNeed('lactation',lacAvgHard(ensureLactation(state)));return}
 lactationAct(state,action,'中','双',note);changed();sayNeed('lactation',lacAvgHard(ensureLactation(state)));
});
function changeCavity(patch){
 if(serverState)return remote('cavity',patch);
 setCavity(state,patch);changed();
}
$('cav-absorb')?.addEventListener('change',e=>changeCavity({absorbRate:Number(e.target.value)}));
$('cav-desire-decay')?.addEventListener('change',e=>changeCavity({desireDecay:e.target.checked}));
bindRange($('preg-week-slider'),setPregnancyWeek,'pregnancy',week=>({week}));
let heatTimer=null;
function runHeatScene(kind){
 if(heatTimer){clearInterval(heatTimer);heatTimer=null}
 if(!['intimate','fuck','fill','anal','oral','ride','doggy'].includes(kind))return;
 let left=2;
 const tick=()=>{
  if(left--<=0){clearInterval(heatTimer);heatTimer=null;return}
  const line=pickHeatLine?.();
  if(line&&avatar?.ready){
   avatar.perform({text:line,expression:'爱心眼',emotion:6,tier:'high'});
  }
 };
 setTimeout(tick,900);
 heatTimer=setInterval(tick,6000);
}
document.querySelectorAll('[data-cavity-act]').forEach(btn=>btn.addEventListener('click',()=>{
 const kind=btn.dataset.cavityAct;
 if(serverState)remote('cavity',{kind});
 else{cavityEvent(state,kind);changed()}
 const label={intimate:'内射',fuck:'操她',fill:'灌满',anal:'肛交',oral:'口交',ride:'骑乘',doggy:'后入',relief:'释放',soothe:'安抚'}[kind]||kind;
 runHeatScene(kind);
 const reaction=buildActionReaction(kind);
 if(reaction){avatar?.perform(reaction);toast(reaction.text)}
 else toast(label);
}));
requestAnimationFrame(()=>avatar?.fit?.());
void readServerState();
let last=performance.now(),saveElapsed=0,uiAccum=0,nextRead=performance.now()+3000;
setInterval(()=>{
 const now=performance.now(),dt=Math.min((now-last)/1000,2);last=now;
 if(document.hidden)return;
 if(now>=nextRead){nextRead=now+(serverState?3000:12000);void readServerState()}
 if(serverState)return;
 if(state.running)advance(state,dt*state.speed/60);
 saveElapsed+=dt;uiAccum+=dt;
 // UI ~2fps is enough; Live2D runs on its own ticker.
 if(uiAccum>=0.45){uiAccum=0;render()}
 if(saveElapsed>20){persist();saveElapsed=0}
},250);
document.addEventListener('visibilitychange',()=>{last=performance.now();if(document.hidden)persist();else void readServerState()});
window.addEventListener('pagehide',persist);
// board tabs
const boardTabs=document.querySelectorAll('.board-tab');
function setBoard(name){
 document.body.dataset.board=name;
 boardTabs.forEach(b=>b.classList.toggle('active',b.dataset.board===name));
 try{localStorage.setItem('xyw-board',name)}catch{}
 if(name==='stage'&&avatar?.ready)buildStageConsole($('stage-console-inline'));
 const grid=document.querySelector('.board-grid');if(grid)grid.scrollTop=0;
}
boardTabs.forEach(b=>b.addEventListener('click',()=>{
 setBoard(b.dataset.board);
 if(matchMedia('(max-width: 760px)').matches){
  const workspace=b.closest('.workspace');
  const board=b.closest('.dashboard');
  if(workspace&&board)workspace.scrollTop+=board.getBoundingClientRect().top-workspace.getBoundingClientRect().top;
 }
}));
try{const saved=localStorage.getItem('xyw-board');if(saved&&[...boardTabs].some(b=>b.dataset.board===saved))setBoard(saved);else setBoard('status')}catch{setBoard('status')}
avatar=new Avatar($('avatar'),()=>({...state,expression:expressionOverride}),(kind)=>{action(kind)});
$('stop-actions').onclick=()=>{avatar.stopAllActions();expressionOverride=null;toast('已消除动作')};
$('quick-reset-expr').onclick=()=>{expressionOverride=null;avatar.expressionHold=null;avatar.setExpression(null);toast('已清除表情')};
$('open-stage-console').onclick=async()=>{
 if(!avatar.ready)return toast('模型未就绪');
 if(!avatar._motionFallback)await avatar.loadCatalogFallback();
 setBoard('stage');
};
$('console-stop-actions').onclick=()=>{avatar.stopAllActions();expressionOverride=null;toast('已消除动作')};
$('console-reset-expr').onclick=()=>{expressionOverride=null;avatar.expressionHold=null;avatar.setExpression(null);toast('已清除表情')};
// 表情相关一律静音（清表情 / Emotion 已不绑语音）
$('console-stop-motion').onclick=()=>{avatar.stopDance();toast('已消除舞蹈')};
$('console-short-skirt')?.remove();
$('console-long-skirt')?.remove();
$('console-stop-actions')?.addEventListener('click',()=>sayInteract('stop_actions'));
$('period-preview').addEventListener('click',()=>sayNeed('cramps',65));
// Static PNG shows immediately; Live2D fades in after first painted frame (moc ~16MB).
text('model-badge','加载中…');
$('reference-avatar')?.classList.remove('hidden');
$('stage')?.classList.add('loading');
const bootAvatar=()=>avatar.mount().then(async()=>{
 $('reference-avatar')?.classList.add('hidden');
 $('stage')?.classList.remove('loading');
 text('model-badge','LIVE2D · 就绪');
 avatar.applyOutfit();
 applyAvatarLive();
 render();
 if(document.body.dataset.board==='stage')buildStageConsole($('stage-console-inline'));
 queueMicrotask(()=>avatar.loadCatalogFallback());
}).catch(e=>{
 console.error(e);
 $('stage')?.classList.remove('loading');
 text('model-badge','加载失败');
 toast(String(e.message||e));
});
bootAvatar();
window.PhysioStudio={
 get state(){return structuredClone(state)},
 setNeed:(k,v)=>{setNeed(state,k,v);changed();sayNeed(k,v)},
 setCycle:d=>{setCycle(state,d);changed()},
 action,
 advance:m=>{advance(state,m);changed()},
 diagnostics:()=>avatar.diagnostics(),
 render,
 avatar,
 cavityAdjust:(patch={})=>{setCavity(state,patch);changed();return ensureCavity(state)},
 cavityLog:(kind='chat_up',delta={})=>{const e=cavityEvent(state,kind,delta);changed();return e},
 setPregnancyWeek:w=>{setPregnancyWeek(state,w);changed();return state.pregnancy},
 belly:()=>bellyAmount(state),
};
