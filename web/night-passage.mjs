// Board coordinates are nautical chart squares. The log is the only persisted state.
const moves={北:[0,1],东:[1,0],南:[0,-1],西:[-1,0],漂:[0,0],锚:[0,0]};
const titles=['借一盏灯回家','雾里的回信','晚一点也没关系'];
const signals=['两短一长','一长两短','三短一长'];
const storageKey='tide:passage:1';
const squares=Array.from({length:25},(_,i)=>'ABCDE'[i%5]+(5-Math.floor(i/5)));
function shift(square,dir){
  const [dx,dy]=moves[dir];
  return String.fromCharCode(square.charCodeAt(0)+dx)+(Number(square[1])+dy);
}
export function chart(seed){
  const mirror=seed%2;
  const west=mirror?'D':'B',east=mirror?'B':'D';
  const port=west+'1',goal=east+'5';
  const reefs=new Set(['C3',mirror?'E2':'A2',mirror?'A4':'E4']);
  if(!(seed&2))reefs.add('C2');
  if(!(seed&4))reefs.add('C4');
  const phase=(seed>>3)%4;
  const start={pos:port,t:0,oil:8,sent:false};
  const valid=p=>squares.includes(p)&&!reefs.has(p);
  function current(p,t){
    if(!'BD'.includes(p[0])||p[1]==='1'||p[1]==='5')return '静';
    return ((t+phase)%4<2)===(p[0]===west)?'北':'南';
  }
  function step(s,dir){
    const oil=s.oil-Number(dir!=='漂');
    if(oil<0||s.t>=12||s.won)return null;
    const mid=shift(s.pos,dir);
    if(!valid(mid))return null;
    const flow=dir==='锚'?'静':current(mid,s.t);
    const dest=flow==='静'?mid:shift(mid,flow);
    const pos=valid(dest)?dest:mid;
    const sent=s.sent||pos===goal;
    return {pos,mid,flow,t:s.t+1,oil,sent,won:sent&&pos===port};
  }
  const memo=new Map();
  function cost(s){
    if(!s)return Infinity;
    if(s.won)return 0;
    const key=[s.pos,s.oil,s.t,s.sent].join('/');
    if(!memo.has(key)){
      let best=Infinity;
      for(const dir of Object.keys(moves)){
        const next=step(s,dir);
        if(next)best=Math.min(best,1+cost(next));
      }
      memo.set(key,best);
    }
    return memo.get(key);
  }
  function options(s){
    return Object.keys(moves).filter(dir=>step(s,dir)).sort((a,b)=>cost(step(s,a))-cost(step(s,b)));
  }
  return {port,goal,reefs,start,current,step,cost,options};
}
function newTrip(first){
  const seeds=Array.from({length:32},(_,i)=>i);
  let seed=0;
  while(!first&&seeds.length){
    seed=seeds.splice(Math.floor(Math.random()*seeds.length),1)[0];
    const map=chart(seed);
    const viable=map.options(map.start).filter(d=>'北东西'.includes(d)&&Number.isFinite(map.cost(map.step(map.start,d))));
    if(viable.length>=2)break;
    seed=0;
  }
  return {seed,id:crypto.randomUUID(),orders:[],signal:0,rewound:false};
}
function readTrip(){
  try{
    const trip=JSON.parse(localStorage.getItem(storageKey));
    if(!trip||!Number.isInteger(trip.seed)||trip.seed<0||trip.seed>31||!signals[trip.signal]||
      !Array.isArray(trip.orders)||trip.orders.length>12||!trip.orders.every(d=>Object.hasOwn(moves,d)))return;
    const map=chart(trip.seed);
    if(!Number.isInteger(trip.signal)||typeof trip.id!=='string')return;
    if(!Number.isInteger(trip.title)||trip.title<0||trip.title>=titles.length)trip.title=0;
    if(trip.orders.reduce((s,d)=>s&&map.step(s,d),map.start))return trip;
  }catch{}
}
export function nightPassage({react,disturb,remember}){
  const panel=Tide.openDialog('两个人的灯塔');
  panel.classList.add('passage');
  const saved=Tide.recall('双人夜航');
  const last=signals.includes(saved?.signal)&&/^[A-E][1-5]( → [A-E][1-5]){1,12}$/.test(saved.route)?saved:null;
  const pending=readTrip();
  let trip=pending||newTrip(!last);
  if(!pending&&last)trip.signal=signals.indexOf(last.signal);
  const stage=Tide.stage();
  function lookAtChart(){
    if(stage?.ready&&!stage.motionBusy&&!matchMedia('(prefers-reduced-motion: reduce)').matches)
      stage.idleLook={x:-.54,y:-.28,until:performance.now()+1800};
  }
  lookAtChart();
  panel.addEventListener('close',()=>{if(stage?.idleLook?.x===-.54)stage.idleLook=null;},{once:true});
  let map=chart(trip.seed),warning='',reply='',moving=false;
  const content=document.createElement('div');
  panel.append(content);
  const shell=window.chrome?.webview;
  let sailing=false,snapshot;
  function unchanged(){
    try{return !!snapshot&&localStorage.getItem(storageKey)===snapshot;}
    catch{return false;}
  }
  function stale(){
    content.querySelectorAll('button').forEach(button=>button.disabled=true);
    content.querySelector('[role=status]').textContent='进度已变更或无法读取，请重新打开海图。';
  }
  async function launch(){
    if(!shell||sailing)return;
    const original=trip.orders.join('');
    if(!unchanged())return stale();
    sailing=true;
    content.inert=true;
    content.querySelector('[role=status]').textContent='正在打开夜航，关闭航行窗口后回到这里。';
    const result=await window.tideVoyage(trip.seed+'/'+original);
    sailing=false;content.inert=false;
    if(!unchanged())return stale();
    const [seed,path]=result.split('/');
    if(seed===String(trip.seed)&&typeof path==='string'&&result===seed+'/'+path&&
       /^[北东南西漂锚]{0,12}$/.test(path)&&[...path].reduce((s,d)=>s&&map.step(s,d),map.start)){
      trip.rewound||=!path.startsWith(original);
      trip.orders=[...path];reply='';persist();
    }else warning=result==='busy'?'夜航或庭院已打开，请关闭后重试。':
      (result==='exit'?'夜航异常退出':result==='start'?'夜航启动失败':'航程回传无效')+'，可在这里继续或重试。';
    if(panel.open)render();
  }
  panel.addEventListener('cancel',event=>{if(sailing)event.preventDefault();});
  const point=p=>[58+64*'ABCDE'.indexOf(p[0]),49+64*(5-Number(p[1]))];
  const label=d=>({漂:'随潮漂流',锚:'抛锚等潮'}[d]||'向'+d);
  function sea(track,choices,suggest){
    const s=track.at(-1);
    const [x,y]=point(s.pos),[px,py]=point(map.port),[bx,by]=point(map.goal);
    const path=track.flatMap(v=>v.mid?[point(v.mid),point(v.pos)]:[point(v.pos)]);
    const dots=squares.map(p=>{
      const [a,b]=point(p),f=map.current(p,s.t);
      if(map.reefs.has(p))return `<g transform="translate(${a} ${b})">
        <path d="M-23 6l7-11 8-4 6 5 7-11 7 3 8 15 4 5-15 4-15-2-9 4Z" fill="#374f50"/>
        <path d="M-25 8l10-15 6-3 6 6 8-12 7 4 10 16M-25 13q8 4 15 1t18 2 18-3" fill="none" stroke="#d4dcc5"/>
        <path d="M-16 3l6-9-2 8M0 4l6-15 2 11" fill="#93a598"/></g>`;
      return `<circle cx="${a}" cy="${b}" r="1.7" fill="#d1e2dd88"/>`+
        (f==='静'?'':`<path transform="translate(${a+22} ${b}) scale(1 ${f==='北'?1:-1})" d="M0 10V-9M-4-4l4-6 4 6" stroke="#a0dbce" stroke-width="1.5" fill="none"/>`);
    }).join('');
    const voyage=moving&&!window.matchMedia?.('(prefers-reduced-motion: reduce)').matches?
      `<animateMotion dur=".43s" fill="freeze" path="M${path.slice(-3).map(([a,b])=>[a-x,b-y]).join(' L')}"/>`:'';
    return `<div class="chart"><svg viewBox="0 0 372 360" aria-label="海图，船在 ${s.pos}">
      <defs><pattern id="soundings" width="64" height="64" x="26" y="17" patternUnits="userSpaceOnUse"><path d="M64 0H0V64" fill="none" stroke="#b2d2cc" stroke-opacity=".23"/></pattern></defs>
      <rect x="26" y="17" width="320" height="320" fill="url(#soundings)" stroke="#a4c1b44d"/>
      ${Array.from('ABCDE',(c,i)=>`<text x="${54+i*64}" y="355">${c}</text><text x="7" y="${54+i*64}">${5-i}</text>`).join('')}
      ${dots}
      <polyline points="${path.join(' ')}" stroke="#f0ce91" stroke-width="1.8" fill="none" stroke-dasharray="3 4"/>
      <g transform="translate(${px-28} ${py+9})">
        <path d="M-5-27L84-54 82-28Z" fill="#ffe4a31c"/>
        <path fill="#e2d6b8" d="M-10 8L-6-21H6L10 8ZM-10-22V-25H10V-22ZM-9-34L0-41 9-34Z"/>
        <path fill="#bb6145" d="M-8-6L7-13 8-6-9 2Z"/>
        <path fill="#ffd685" d="M-6-33H6V-26H-6Z"/>
        <path d="M-24 10Q0-2 27 10L44 17H-28Z" fill="#72887a"/>
        <text x="15" y="21">灯塔</text>
      </g>
      <g transform="translate(${bx+20} ${by})"><path d="M0 12V-23M-6 10H7L3 16H-4Z M0-23L17-17 0-10" fill="#ef937b" stroke="#ffb29a"/><text x="-33" y="-20">${s.sent?'已投信':'信箱'}</text></g>
      <g transform="translate(${x} ${y})"><g>${voyage}<path d="M-14 6H15L8 12H-9Z M-1 3V-17L-12 3Z M2-11V3H11Z" fill="#ffdda0" stroke="#2f4349"/><path d="M-16 14Q-5 17 16 14" fill="none" stroke="#ecdfbb"/></g></g>
      <polyline id="bearing" fill="none" stroke="#b4f1df" stroke-width="2.2" stroke-dasharray="4 3"/></svg>
      ${choices.filter(d=>'北东西南'.includes(d)).map(d=>{
        const n=map.step(s,d),[a,b]=point(n.mid);
        return `<button style="left:${a/3.72}%;top:${b/3.6}%" class="bearing ${d===suggest?'guide':''}" data-order="${d}" aria-label="${label(d)}，抵达${n.pos}">${{北:'↑',东:'→',西:'←',南:'↓'}[d]}</button>`;
      }).join('')}</div>`;
  }
  function persist(){
    try{
      const value=JSON.stringify(trip);
      localStorage.setItem(storageKey,value);
      snapshot=value;warning='';
    }
    catch{snapshot=null;warning='本机无法保存进度，请保持窗口打开。';}
  }
  function render(){
    const track=[map.start];
    for(const d of trip.orders)track.push(map.step(track.at(-1),d));
    const s=track.at(-1),lost=!Number.isFinite(map.cost(s)),end=lost||s.won;
    const safe=end?[]:map.options(s).filter(d=>Number.isFinite(map.cost(map.step(s,d))));
    const signal=signals[trip.signal],title=titles[trip.title]||titles[0];
    const route=track.map(v=>v.pos).join(' → ');
    const act=(key,text)=>`<button data-order="${key}">${text}</button>`;
    const guide=s.sent?safe[0]:null;
    const line=s.won?'信送到了。我一直看着你的帆，从海平线那头慢慢变大。':lost?'潮退了，我们往回走一步吧。':
      reply||(!s.t?'你掌舵，我来看潮水。把信捎到红旗那儿，我在灯塔等你。':'这边水浅。沿着亮起来的航线走。');
    content.innerHTML=`<figure>${sea(track,safe,guide)}<figcaption>小船 ${s.pos}　 /　信箱 ${map.goal}　 /　灯塔 ${map.port}</figcaption></figure>
      <section><small>第 ${s.t} 拍　·　余 ${12-s.t} 拍　·　灯油 ${s.oil} / 8</small>
      <h3>${s.won?title:lost?'等下一班潮':s.sent?'循灯归港':'往红旗送信'}</h3>
      <blockquote aria-live="polite">${line}</blockquote>
      ${end?s.won?`<p class="course">${route}</p>`+act('存','收进手账')+act('题','换个题名'):act('重试','重新出港'):
      `<p class="forecast">${guide?'小鱼丸指灯　'+label(guide)+'，到 '+map.step(s,guide).pos:'点海图的圆圈出发。水流会顺着细箭头再推一格。'}</p>
      ${safe.includes('漂')?act('漂','漂流 · 不耗油'):''}${safe.includes('锚')?act('锚','抛锚'):''}
      ${act('问',guide?'跟着她的灯走':'让她带一步')}${!s.t?act('号','约定灯号　'+signal):''}`}
      ${s.t&&!s.won?act('退','退一步'):''}${end?act('新','换张海图'):''}
      ${shell&&!end?act('原生','在独立窗口航行'):''}
      <small role="status">${warning||(end?'':'只标可返航的路线　·　自动续航')}</small></section>`;
    moving=false;
    const forecast=content.querySelector('.forecast'),initial=forecast?.textContent;
    function preview(e){
      if(!forecast)return;
      const k=e.target.closest('[data-order]')?.dataset.order;
      const d=k==='问'?safe[0]:k;
      const next=safe.includes(d)&&map.step(s,d);
      content.querySelector('#bearing').setAttribute('points',next?[s.pos,next.mid,next.pos].map(point).join(' '):'');
      forecast.textContent=next?label(d)+'　'+s.pos+' → '+next.mid+(next.mid===next.pos?'':'　顺潮到 '+next.pos):initial;
    }
    content.onmouseover=content.onfocusin=preview;
    content.onmouseleave=()=>preview({target:content});
    content.onclick=e=>{
      if(sailing||!panel.open)return;
      if(snapshot&&!unchanged())return stale();
      const key=e.target.closest('[data-order]')?.dataset.order;
      if(!key)return;
      if(key==='原生'){launch();return;}
      reply='';
      if(key==='题')trip.title=((trip.title||0)+1)%titles.length;
      else if(key==='新'){
        trip=newTrip(false);
        if(last)trip.signal=signals.indexOf(last.signal);map=chart(trip.seed);
      }else if(key==='号')trip.signal=(trip.signal+1)%signals.length;
      else if(key==='退'&&s.t){trip.rewound=true;trip.orders.pop();}
      else if(key==='重试')trip.orders=[];
      else if(key==='存'&&s.won){
        const details={route,signal,title,tripId:trip.id,turns:s.t};
        if(remember('passage',`我们用${s.t}拍送信回港，灯号是${signal}`,details)===false){
          warning='保存失败，请重试。';render();return;
        }
        try{if(readTrip()?.id===trip.id)localStorage.removeItem(storageKey);}catch{}
        panel.close();Tide.journal();return;
      }else{
        const d=key==='问'?safe[0]:key;
        if(!safe.includes(d))return;
        const next=map.step(s,d);
        trip.orders.push(d);moving=true;
        reply=!s.sent&&next.sent?'红旗动了，信到了！我给你指灯，跟着金色的圈回来吧。':
          next.sent?'看见了，是我们约好的「'+signal+'」。我把灯转向你了。':
          next.pos===next.mid?'现在在 '+next.pos+'。红旗还在前面。':'潮水把船从 '+next.mid+' 推到了 '+next.pos+'。';
        lookAtChart();
        if(next.won||next.sent!==s.sent)react('脸红');
        window.tideTone?.(next.won?'star':'drop');
      }
      persist();render();
      if(e.detail===0)(content.querySelector('[data-order="'+key+'"]')||content.querySelector('button'))?.focus({preventScroll:true});
    };
  }
  persist();render();
}
