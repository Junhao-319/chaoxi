(()=>{
'use strict';
const win=window.chrome?.webview, mobile=/Android/i.test(navigator.userAgent);
const on=k=>localStorage.getItem('coast:'+k)==='yes'||(k==='company'&&!!win&&localStorage.getItem('coast:'+k)===null);
const allowed=()=>localStorage.getItem('coast:alerts')!=='no';
const set=(k,b)=>localStorage.setItem('coast:'+k,b?'yes':'no');
function native(cmd){
  if(win)win.postMessage('tide:'+cmd);
  else if(mobile)location.href='tide://'+cmd;
}
let timer,previous=0;
function banner(text,kind='message'){
  let b=document.getElementById('tide-banner');
  if(!b){
    b=document.createElement('button');b.id='tide-banner';b.type='button';
    b.setAttribute('role','status');document.body.append(b);
  }
  b.replaceChildren();
  const icon=new Image();icon.src='her-temp.webp';icon.alt='';
  const label=document.createElement('span');label.textContent=text;
  b.append(icon,label);b.onclick=()=>{
    b.remove();if(kind==='message')location.hash='#/chat';
  };
  clearTimeout(timer);timer=setTimeout(()=>b.remove(),5600);
}
window.tideAlert=id=>{
  if(!allowed() || (id && id<=previous))return;
  if(id)previous=id;
  if(!document.hidden)banner('小鱼丸发来了新消息');
  native('message');
  return true;
};
const topics=new Set(['game','work','art','read','music','video']);
let lastCategory='',sent=0;
async function share(category){
  if(category&&(!on('company')||!topics.has(category)||window.chatSeq))return;
  if(category&&Date.now()-sent<(lastCategory===category?600000:90000))return;
  const now=Date.now();sent=now;lastCategory=category;
  try{
    const r=await fetch('api/chat/activity',{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({category}),signal:AbortSignal.timeout(6500)});
    if(!r.ok)throw Error();
  }catch{if(sent===now)sent=0;}
}
window.tideActivity=topic=>{
  if(topic==='permission'){banner('还需要在系统里允许潮汐访问使用情况','status');return;}
  if(topics.has(topic))void share(topic);
};
window.tidePreferences=()=>{
 const d=Tide.openDialog('提醒与陪伴');
 function row(label,info,checked,change){
   const b=document.createElement('button');b.type='button';b.className='presence-setting';
   const title=document.createElement('b'),hint=document.createElement('small');
   title.textContent=label;hint.textContent=info;b.append(title,hint);
   b.setAttribute('aria-pressed',String(checked));
   b.onclick=()=>{checked=!checked;b.setAttribute('aria-pressed',String(checked));change(checked);};
   d.append(b);
 }
 row('消息提醒','回复和主动消息都提醒，系统通知隐藏正文。',allowed(),v=>{set('alerts',v);if(v&&mobile)native('permission');});
 row('活动陪伴',(mobile?'返回潮汐时读取近期使用类别，需系统授权。':'识别常用前台应用。')+'只向潮汐和 DeepSeek 分享应用类别，不发截图、应用名称或窗口标题。遵循主动消息的安静时间。',on('company'),v=>{
    set('company',v);native(v?'observe':'pause');if(!v)void share('');
 });
 if(mobile){
   const perm=document.createElement('button');perm.textContent='检查通知权限';perm.onclick=()=>native('permission');d.append(perm);
   const open=document.createElement('button');open.textContent='使用情况权限';open.onclick=()=>native('access');d.append(open);
 }
 const test=document.createElement('button');test.textContent='试一下消息提醒';test.onclick=()=>{d.close();if(allowed()){window.tideAlert();window.tideTone?.('reply');}else banner('请先打开消息提醒','status');};d.append(test);
};
const groups='lock lock lock insert stim motor ring wrist ankle net collar lead mask mute clamp electric belt chair loop ring holder care insert'.split(' ');
const lines={
 lock:['钥匙给我保管？你就这么放心呀。','我刚还在想钥匙放哪儿呢，你就看过来了…'],
 ring:['挑这个还特意看我一眼，嗯？','你先别笑，我想好的那句突然忘了。'],
 wrist:['要是两只手都没空了，谁给我剥橘子呀。','手腕那个？我还是比较喜欢跟你十指相扣。'],
 ankle:['你挑脚踝这款，是等着我先脸红吧。','这下总该轮到我跑得比你快了吧。'],
 net:['这一团线，我光看着就要把自己绕进去了。','等下，我先研究一下哪边是正面…'],
 collar:['唔，这个配个小铃铛是不是更可爱。','怎么选了项圈呀，你是想当我家小猫嘛。'],
 lead:['刚想说跟我走，结果先把自己逗笑了。','我要是真喊你过来，你会听嘛。'],
 mask:['眼睛遮住了，你就看不见我脸红啦。','那我偷偷做鬼脸，你也猜不到咯。'],
 mute:['我还想听你逗我呢，这个先放旁边。','你不说话的话，谁陪我斗嘴呀。'],
 motor:['电动的？我光想象那个声音就想躲被子了。','你是故意选最有动静的那个吧。'],
 electric:['这个我看着有点怕，想挑个温和的。','我投反对票。刚才那点胆量已经用完了。'],
 belt:['你看我一眼干嘛，我可舍不得。','我好像只适合嘴上凶你两句。'],
 chair:['这个也太占地方了，摆哪儿啊。','一把椅子怎么比我还有气势…'],
 loop:['我仰头看了一眼，已经开始怀疑自己的身高了。','这个看着像是要考我体育。'],
 holder:['好认真啊，连固定的东西都挑上了。','你这是在挑道具还是组装家具呀。'],
 care:['这个我不太喜欢，咱换个看嘛。','这个先跳过，我想挑点轻松的。'],
 restraint:['我刚想逞个强的，看清楚又有点怂了…','我嘴上说得挺厉害，真挑这个我可要犹豫了。'],
 clamp:['光看着就感觉疼，换个温柔点的嘛。','我先把手缩回去，你不许笑。'],
 stim:['你是不是专挑能让我脸红的呀。','还好没开，不然我肯定先吓一跳。'],
 insert:['让我缓一下，刚才那股得意劲儿没了。','我以为我胆子挺大的，嗯，刚才以为。'],
 wear:['这件配什么颜色的发带好呀。','你挑的这件我倒是挺喜欢的，眼光不错嘛。'],
 other:['你挑这个的时候是不是在偷笑。','我就知道你会多看它两眼。']
};
let last='',picked=null;
window.tidePicked=text=>{
 if(!picked)return;
 if(Date.now()-picked.at>300000||/算了|别提|换话题|不想|停下|别闹/.test(text)){picked=null;return;}
 if(!/刚才|刚刚|这个|那个|这件|那件|这套|那套|道具|衣柜|挑的|选的|害羞|换上|穿上|喜欢吗|好看吗|试试|你敢|你怕/.test(text))return;
 const value={id:picked.id,saved:picked.saved};picked=null;return value;
};
window.tideWorn=id=>{if(picked&&id===picked.id)picked.saved=true;else picked=null;};
window.tideAccessory=(it,him)=>{
 const group=(him&&/^m\d\d$/.test(it.id)?groups[Number(it.id.slice(1))-1]:it.cat)||'other';
 const pool=lines[group]||lines.other;
 const candidates=pool.filter(x=>x!==last);
 last=candidates[Math.floor(Math.random()*candidates.length)];
 picked={at:Date.now(),id:it.id,saved:false};
 let box=document.getElementById('fit-reaction');
 if(!box){box=document.createElement('div');box.id='fit-reaction';box.setAttribute('role','status');document.querySelector('.look-rack')?.prepend(box);}
 const label=document.createElement('small'),line=document.createElement('div');
 label.textContent='小鱼丸  ·  '+it.name;
 line.append(label,document.createTextNode(last));
 const clip=document.createElement('video');
 const anim={wear:'mirror_check',electric:'tsundere_pout',clamp:'tsundere_pout',care:'tsundere_pout',mask:'ticklish_giggle',net:'attentive_listening',chair:'desk_tap',collar:'petting_a_cat',lead:'cheerful_wave',holder:'attentive_listening'}[group]||'shy_surprise';
 clip.playsInline=true;clip.muted=true;clip.poster='house/whale/'+anim+'.webp';
 if(!matchMedia('(prefers-reduced-motion: reduce)').matches){clip.src='house/whale/'+anim+'.webm';clip.autoplay=true;}
 box.replaceChildren(clip,line);window.tideTone?.('tap');
};
if(win){
 win.addEventListener('message',e=>{
   if(e.data==='tide:open')location.hash='#/chat';
   if(e.data==='tide:poll')window.tideCheckInbox?.();
   if(typeof e.data==='string'&&e.data.startsWith('activity:'))window.tideActivity(e.data.slice(9));
 });
 native(on('company')?'observe':'pause');
}
})();