import {intimacyStatus} from './stage-assets/intimacy.mjs';
const METRICS = [
  ['energy','精力','#87ded0'], ['hunger','饥饿','#e9b97f'],
  ['thirst','口渴','#86bcea'], ['urine','尿意','#96aacd'],
  ['bowel','便意','#b7a4df'], ['fatigue','疲劳','#b7a4df'],
  ['cramps','经期不适','#ea9eaa'], ['valence','情绪','#a8d6a4'], ['cortisol','皮质醇','#e9b97f']
];
const ENDOCRINE = [
  ['cortisol','皮质醇','#efbf99'], ['adrenaline','肾上腺素','#efbf99'],
  ['melatonin','褪黑素','#cab9ea'], ['estrogen','雌激素','#e9a8b7'],
  ['progesterone','孕激素','#cab9ea'], ['lh','黄体生成素','#b9caff'],
  ['fsh','卵泡刺激素','#9bdecf'], ['serotonin','血清素','#b9caff'], ['oxytocin','催产素','#9bdecf']
];
const TIMES = [[6,'6 小时'],[24,'24 小时'],[72,'3 天'],[168,'7 天']];
const minute = new Intl.DateTimeFormat('zh-CN',{hour:'2-digit',minute:'2-digit',hourCycle:'h23'});
const dateTime = new Intl.DateTimeFormat('zh-CN',{month:'numeric',day:'numeric',hour:'2-digit',minute:'2-digit',hourCycle:'h23'});
const number = new Intl.NumberFormat('zh-CN',{maximumFractionDigits:1});
const finite = value => value != null && value !== '' && Number.isFinite(Number(value));
const limit = value => Math.max(0,Math.min(100,value));
const display = value => finite(value) ? number.format(value) : '—';
const percent = value => finite(value) ? Math.round(limit(Number(value))) : null;
const asPercent = value => finite(value) ? percent(Number(value)*100) : null;
function currentSignal(snapshot,key) {
  if(key==='energy')return percent(snapshot.energy);
  if(key==='valence')return finite(snapshot.affect?.valence)?percent(50+Number(snapshot.affect.valence)*50):null;
  return percent(snapshot.readings?.[key]??snapshot.needs?.[key]);
}
const array = value => Array.isArray(value) ? value : [];
const unixDate = value => new Date(Number(value)*(Number(value)<1e12?1000:1));
const clock = (value,format=dateTime) => finite(value) && !Number.isNaN(unixDate(value).valueOf()) ? format.format(unixDate(value)) : '—';

function el(tag,classes,text) {
  const node = document.createElement(tag);
  if (classes) node.className = classes;
  if (text != null) node.textContent = text;
  return node;
}
function button(text,handler) {
  const node = el('button','mon-button',text);
  node.type = 'button';
  node.addEventListener('click',handler);
  return node;
}
function section(title,detail) {
  const card = el('section','mon-card');
  const heading = el('header','mon-card-head');
  heading.append(el('h2','',title));
  if (detail) heading.append(el('span','mon-meta',detail));
  card.append(heading);
  return card;
}
function readout(label,value,unit,tone) {
  const item = el('div','mon-reading');
  if (tone) item.style.setProperty('--reading-accent',tone);
  const fig = el('div','mon-value');
  fig.append(el('strong','',value == null ? '—' : value));
  if (unit && value != null) fig.append(el('small','',unit));
  item.append(el('span','mon-label',label),fig);
  return item;
}
function statusLine(label,value,unit) {
  const row = el('div','mon-status-line');
  row.append(el('span','',label),el('b','',value == null ? '—' : unit ? value+' '+unit : value));
  return row;
}
function status(label,tone) {
  const node = el('span','mon-badge',label);
  if (tone) node.dataset.tone = tone;
  return node;
}
async function request(url,options) {
  const response = await fetch(url,{cache:'no-store',signal:AbortSignal.timeout(9000),...options});
  if (!response.ok) throw Error('HTTP '+response.status);
  return response.json();
}
async function sharedState() {
  const state = await (window.ChaoxiPhysio?.read() || request('physio/api/state'));
  return state?.version === 1 && state.needs && state.readings ? state : null;
}
function watchState(root,paint) {
  const update=event=>{if(root.isConnected&&event.detail?.readings)paint(event.detail)};
  window.addEventListener('chaoxi-physio-change',update);
  root.addEventListener('monitor-close',()=>window.removeEventListener('chaoxi-physio-change',update),{once:true});
  const current=window.ChaoxiPhysio?.current();
  if(current?.readings)paint(current);
}
function intimacyPanel(root,initial) {
  const card=section('亲密状态');
  const link=el('a','mon-button','打开亲密面板');
  link.href='#/physio/intimate';
  card.firstElementChild.append(link);
  const values=el('div','mon-signals');
  card.append(values);
  function paint(state) {
    const reading=intimacyStatus(state);
    if(!reading){values.replaceChildren(el('p','mon-empty','状态暂不可用'));return}
    const items=[
      readout('剧情液位',reading.level,'%'),readout('欲望',reading.desire,'/ 100'),readout('剧情热度',reading.heat,'/ 100'),
      readout('紧张',percent(state.needs?.tension),'/ 100')
    ];
    if(reading.lactation)items.push(readout('左侧充盈',reading.lactation.left,'%'),readout('右侧充盈',reading.lactation.right,'%'));
    values.replaceChildren(...items);
  }
  paint(initial);
  watchState(root,paint);
  return card;
}
function normalizePoint(point) {
  return finite(point.t) ? {...point,epoch:unixDate(point.t).valueOf()} : null;
}

function trendPanel(load,root) {
  const card = section('状态趋势','历史采样');
  const toolbar = el('div','mon-trend-tools');
  const metricLabel = el('label','mon-metric-select','指标');
  const select = el('select');
  METRICS.forEach(([key,label]) => select.add(new Option(label,key)));
  metricLabel.append(select);
  const windows = el('div','mon-segments');
  windows.setAttribute('aria-label','时间范围');
  const summary = el('div','mon-trend-summary');
  const legend = el('span','mon-sleep-key','阴影为睡眠时段');
  const graph = el('div','mon-plot');
  const canvas = el('canvas');
  canvas.setAttribute('aria-hidden','true');
  const msg = el('div','mon-plot-message','正在加载采样…');
  msg.setAttribute('role','status');
  graph.append(canvas,msg);
  const inspect = el('label','mon-inspect');
  const readout = el('output','mon-sample');
  const slider = el('input');
  slider.type='range'; slider.min='0'; slider.step='1';
  inspect.append(el('span','','查看采样'),slider,readout);
  inspect.hidden=true;
  toolbar.append(metricLabel,windows);
  card.append(toolbar,summary,graph,inspect,legend);
  let points = [], range = 24, active = 0, ticket = 0, failed = false, pending = true;
  let summarizedPoints,summarizedMetric;
  let positionAt = () => 0;
  const geometry = {left:37,right:16,top:16,bottom:32};

  function paint() {
    const width = graph.clientWidth;
    if (!width) return;
    const height = graph.clientHeight;
    const dpr = Math.min(window.devicePixelRatio||1,2);
    const [key,label,color] = METRICS.find(item => item[0] === select.value) || METRICS[0];
    if (summarizedPoints!==points || summarizedMetric!==key) {
      const values=points.flatMap(point=>finite(point[key])?[asPercent(point[key])]:[]);
      summary.replaceChildren(
        statusLine('最低',values.length?Math.min(...values):null),
        statusLine('平均',values.length?Math.round(values.reduce((sum,v)=>sum+v,0)/values.length):null),
        statusLine('最高',values.length?Math.max(...values):null),
        statusLine('有效采样',values.length,'条')
      );
      canvas.hidden=points.length<2 || !values.length;
      summarizedPoints=points;summarizedMetric=key;
    }
    msg.hidden = !canvas.hidden;
    inspect.hidden = canvas.hidden;
    legend.hidden = canvas.hidden;
    if (canvas.hidden) {
      msg.textContent = pending?'正在加载采样…':failed?'趋势暂不可用，可切换范围或刷新。':'这个时段的有效采样不足。';
      return;
    }
    canvas.width = Math.round(width*dpr);
    canvas.height = Math.round(height*dpr);
    const ctx=canvas.getContext('2d');
    ctx.setTransform(dpr,0,0,dpr,0,0);
    const {left,right,top,bottom}=geometry;
    const x0=left,x1=width-right,y0=top,y1=height-bottom;
    const first=points[0].epoch,last=points.at(-1).epoch;
    const x=point=>x0+(point.epoch-first)/Math.max(1,last-first)*(x1-x0);
    const y=point=>y1-point/100*(y1-y0);
    positionAt=offset=>points.reduce((best,point,i)=>Math.abs(x(point)-offset)<Math.abs(x(points[best])-offset)?i:best,0);
    ctx.font='11px system-ui,sans-serif';
    ctx.fillStyle='#95aab9';
    ctx.textBaseline='middle';
    for (const pct of [0,25,50,75,100]) {
      const py=y(pct);
      ctx.strokeStyle='#243b49';
      ctx.beginPath();ctx.moveTo(x0,py);ctx.lineTo(x1,py);ctx.stroke();
      ctx.textAlign='right';ctx.fillText(String(pct),x0-7,py);
    }
    ctx.fillStyle='#819cf128';
    for (let i=0;i<points.length-1;i++) {
      if (Number(points[i].asleep)>.5) ctx.fillRect(x(points[i]),y0,x(points[i+1])-x(points[i]),y1-y0);
    }
    const tickCount = width<440?3:5;
    ctx.fillStyle='#95aab9';
    for (let i=0;i<tickCount;i++) {
      ctx.textAlign=i===0?'left':i===tickCount-1?'right':'center';
      const fraction=i/(tickCount-1);
      const epoch=first+(last-first)*fraction;
      ctx.fillText(clock(epoch,last-first>86400000?dateTime:minute),x0+(x1-x0)*fraction,y1+17);
    }
    ctx.lineWidth=2.3;
    ctx.strokeStyle=color;
    ctx.lineJoin='round';ctx.lineCap='round';
    let connected=false;
    ctx.beginPath();
    points.forEach(point=>{
      if(!finite(point[key])){connected=false;return}
      if(connected)ctx.lineTo(x(point),y(asPercent(point[key])));
      else ctx.moveTo(x(point),y(asPercent(point[key])));
      connected=true;
    });
    ctx.stroke();
    const point=points[active];
    const px=x(point);
    ctx.strokeStyle='#bdd3dd88';ctx.lineWidth=1;
    ctx.beginPath();ctx.moveTo(px,y0);ctx.lineTo(px,y1);ctx.stroke();
    const val=asPercent(point[key]);
    if(val!=null){
      ctx.fillStyle=color;
      ctx.beginPath();ctx.arc(px,y(val),4,0,Math.PI*2);ctx.fill();
    }
    readout.textContent=clock(point.epoch)+' · '+label+' '+(val??'—');
    slider.setAttribute('aria-valuetext',readout.textContent);
  }
  function pick(index) {
    if (index===active) return;
    active=index;slider.value=String(index);paint();
  }
  slider.addEventListener('input',()=>pick(Number(slider.value)));
  select.addEventListener('change',paint);
  canvas.addEventListener('pointerdown',event=>pick(positionAt(event.offsetX)));
  canvas.addEventListener('pointermove',event=>{
    if(event.pointerType==='mouse')pick(positionAt(event.offsetX));
  });
  async function choose(hours) {
    range=hours;
    const attempt=++ticket;
    Array.from(windows.children).forEach((item,index)=>item.setAttribute('aria-pressed',String(TIMES[index][0]===range)));
    pending=true;failed=false;points=[];paint();
    try {
      const sample=await load('life/trend?h='+hours,true);
      if(attempt!==ticket||!root.isConnected)return;
      if(sample?.ok===false)throw Error();
      points=array(sample?.points).map(normalizePoint).filter(Boolean).sort((a,b)=>a.epoch-b.epoch);
      active=Math.max(0,points.length-1);
      slider.max=String(active);slider.value=String(active);
    } catch {
      if(attempt!==ticket)return;
      failed=true;
    }
    pending=false;paint();
  }
  TIMES.forEach(([hours,label])=>windows.append(button(label,()=>void choose(hours))));
  const observer=new ResizeObserver(paint);
  observer.observe(graph);
  root.addEventListener('monitor-close',()=>observer.disconnect(),{once:true});
  void choose(range);
  return card;
}

export async function renderLifeMonitor(root,load) {
  const [snapshot,history]=await Promise.all([
    sharedState().catch(()=>null),load('life',true).catch(()=>null)
  ]);
  if (!root.isConnected) return;
  const legacy=history?.now || {};
  const fields=snapshot?.readings || {};
  const asleep=snapshot ? snapshot.physiology?.asleep : legacy.asleep;
  const energy=snapshot ? percent(snapshot.energy) : asPercent(legacy.energy);
  const hero=el('section','mon-hero');
  const lead=el('div','mon-lead');
  lead.append(
    status(asleep==null?'状态未同步':asleep?'正在睡眠':'清醒',asleep?'sleep':'good'),
    el('h2','','当前生命状态'),
    el('p','mon-meta',snapshot?'与生理面板同步 · '+clock(snapshot.updatedAt):history?'上次生命采样 · '+clock(legacy.ts || history.stats?.last):'当前状态暂不可用')
  );
  if(snapshot?.chatReaction?.label)lead.append(el('p','mon-meta','最近聊天 · '+snapshot.chatReaction.label));
  const stats=el('div','mon-hero-stats');
  stats.append(readout('精力',energy,'/ 100','#87ded0'),readout('水合度',percent(snapshot?.hydration),'%','#86bcea'),
    readout('近 24 小时睡眠',finite(snapshot?.sleepHours)?Number(snapshot.sleepHours).toFixed(1):null,'小时','#b7a4df'));
  hero.append(lead,stats);
  const vitals=section('当前体征','角色模拟');
  const vitalGrid=el('div','mon-readings mon-vitals');
  for (const [label,key,unit] of [
    ['心率','heartRate','次/分'],['呼吸','breathing','次/分'],['体温','temperature','℃'],
    ['血压','pressure','mmHg'],['血糖','bloodSugar','mmol/L'],['血氧','oxygen','%']
  ]) {
    vitalGrid.append(readout(label,fields[key] ?? null,unit));
  }
  vitals.append(vitalGrid);
  const needs=section('感受与激素','相对指数 / 100');
  const signals=el('div','mon-signals');
  METRICS.slice(1).forEach(([key,label,color])=>{
    const value=snapshot?currentSignal(snapshot,key):asPercent(legacy[key]);
    const reading=readout(label,value,null,color);
    const meter=el('span','mon-meter');
    const fill=el('i');
    fill.style.width=(value??0)+'%';
    meter.append(fill);
    reading.append(meter);
    signals.append(reading);
  });
  needs.append(signals);
  const endocrine=section('激素与神经信号','模拟指数 / 100');
  const hormoneGrid=el('div','mon-signals');
  ENDOCRINE.forEach(([key,label,color])=>hormoneGrid.append(readout(label,percent(fields[key]),'/ 100',color)));
  endocrine.append(hormoneGrid);
  const coverage=el('div','mon-foot');
  const count=history?.stats?.samples;
  const days=history?.stats?.days;
  coverage.append(el('span','',finite(count)?'累计采样 '+display(count)+' 条':'累计采样暂不可用'));
  if (finite(days)) coverage.append(el('span','','覆盖 '+display(days)+' 天'));
  root.replaceChildren(hero,vitals,trendPanel(load,root),needs,endocrine,intimacyPanel(root,snapshot),coverage);
  watchState(root,s=>{
    const asleepNow=!!s.physiology?.asleep;
    lead.firstElementChild.replaceWith(status(asleepNow?'正在睡眠':'清醒',asleepNow?'sleep':'good'));
    lead.children[2].textContent='与生理面板同步 · '+clock(s.updatedAt);
    if(lead.children[3])lead.children[3].remove();
    if(s.chatReaction?.label)lead.append(el('p','mon-meta','最近聊天 · '+s.chatReaction.label));
    const values=[s.energy,s.hydration,s.sleepHours];
    values.forEach((value,i)=>{stats.children[i].querySelector('strong').textContent=
      finite(value)?((i===2)?Number(value).toFixed(1):String(percent(value))):'—'});
    ['heartRate','breathing','temperature','pressure','bloodSugar','oxygen'].forEach((key,i)=>{
      vitalGrid.children[i].querySelector('strong').textContent=s.readings[key] ?? '—';
    });
    METRICS.slice(1).forEach(([key],i)=>{
      const n=currentSignal(s,key);
      signals.children[i].querySelector('strong').textContent=n??'—';
      signals.children[i].querySelector('.mon-meter i').style.width=(n??0)+'%';
    });
    ENDOCRINE.forEach(([key],i)=>{
      hormoneGrid.children[i].querySelector('strong').textContent=percent(s.readings[key])??'—';
    });
  });
}

function memoryPanel(memory,mood) {
  const card=section('记忆与关系');
  const grid=el('div','mon-ledger');
  [
    ['记忆',memory.docs,'条'],['关联',memory.links,'条'],['归档',memory.archived,'条'],
    ['记忆 Token',memory.tokens],['待兑现承诺',mood.promises_open,'条'],['未兑现承诺',mood.promises_broken,'条'],
    ['情绪痕迹',mood.scars,'条']
  ].forEach(([label,value,unit])=>grid.append(readout(label,finite(value)?display(value):null,unit)));
  card.append(grid);
  return card;
}
function activityPanel(entries) {
  const card = section('最近动态');
  const list=el('div','mon-activity');
  if(!entries.length)list.append(el('p','mon-empty','暂无动态'));
  const kinds={memory:'记忆',mood:'情绪',action:'活动'};
  entries.forEach(event=>{
    const row=el('div','mon-event');
    row.append(el('time','',event.when || clock(event.t)),status(kinds[event.kind] || '动态'),el('span','',TideUI.redact(event.text || '—')));
    list.append(row);
  });
  card.append(list);
  return card;
}
function backupsPanel(notify) {
  const card=section('备份');
  const list=el('div','mon-backups');
  const msg=el('p','mon-empty','正在读取备份目录…');
  list.append(msg);
  const create=button('创建备份',async()=>{
    create.disabled=true;create.textContent='正在创建…';
    try {
      const data=await request('api/backup/build',{method:'POST',signal:AbortSignal.timeout(90000)});
      if(!data?.ok)throw Error();
      notify('备份已创建'+(finite(data.packed)?' · '+display(data.packed)+' MB':''));
      if(card.isConnected) await load();
    } catch { notify('备份创建失败','bad'); }
    finally { create.disabled=false;create.textContent='创建备份'; }
  });
  card.firstElementChild.append(create);
  card.append(list);
  async function load(){
    try {
      const data=await request('api/backup/list');
      if(!card.isConnected)return;
      if(data?.ok===false)throw Error();
      list.replaceChildren();
      const items=array(data?.items);
      if(!items.length)list.append(el('p','mon-empty','还没有备份'));
      items.forEach(item=>{
        if (typeof item.name!=='string') return;
        const row=el('div','mon-backup');
        const name=el('div','mon-backup-name');
        name.append(el('b','',item.name.replace(/^lifekit-/,'').replace(/.tar.gz$/,'')),el('span','mon-meta',item.when||clock(item.mtime)));
        const size=el('span','mon-meta',finite(item.size)?display(item.size)+' MB':'—');
        const verify=button('校验',async()=>{
          verify.disabled=true;verify.textContent='校验中…';
          try {
            const result=await request('api/backup/verify?name='+encodeURIComponent(item.name));
            if(!result?.ok)throw Error();
            verify.textContent='已通过';
            notify('备份完整 · 已校验 '+display(result.checked)+' 个文件');
          } catch {
            verify.textContent='重试校验';
            notify('备份校验未通过','bad');
          } finally { verify.disabled=false; }
        });
        const download=el('a','mon-button','下载');
        download.href='api/backup/download?name='+encodeURIComponent(item.name);
        download.download=item.name;
        row.append(name,size,verify,download);
        list.append(row);
      });
    } catch { list.replaceChildren(el('p','mon-empty','备份目录暂不可用')); }
  }
  return {card,load};
}

export async function renderConsoleMonitor(root,load,notify) {
  const [data,snapshot]=await Promise.all([load('console',true).catch(()=>null),sharedState().catch(()=>null)]);
  if(!root.isConnected)return;
  const services=array(data?.services);
  const online=services.filter(service=>service.ok===true);
  const serviceTimes=online.filter(service=>finite(service.ms)).map(service=>Number(service.ms));
  const latency=serviceTimes.length?Math.max(...serviceTimes):null;
  const hero=el('section','mon-hero');
  const lead=el('div','mon-lead');
  lead.append(
    status(!services.length?'服务状态未返回':online.length===services.length?'服务正常':'部分服务异常',
      !services.length||online.length!==services.length?'warn':'good'),
    el('h2','','运行状态'),
    el('p','mon-meta',data?.ts?'最近检测 · '+clock(data.ts):'最近检测时间未返回')
  );
  const stats=el('div','mon-hero-stats');
  stats.append(readout('在线服务',services.length?online.length+' / '+services.length:null,null,'#87ded0'),
    readout('检测最长耗时',latency,'ms','#e9b97f'),readout('记忆库',finite(data?.memory?.docs)?display(data.memory.docs):null,'条','#86bcea'));
  hero.append(lead,stats);
  const checks=section('服务检查','检测耗时');
  const table=el('div','mon-service-list');
  if(!services.length)table.append(el('p','mon-empty','服务检查暂不可用'));
  services.forEach(service=>{
    const row=el('div','mon-service');
    const name=el('div','mon-service-name');
    name.append(el('b','',service.label || service.name || '服务'));
    if(!service.ok&&service.error) name.append(el('small','mon-meta',TideUI.redact(service.error)));
    row.append(name,status(service.ok?'在线':'异常',service.ok?'good':'warn'),
      el('span','mon-service-value',service.ok&&finite(service.ms)?display(service.ms)+' ms':'—'));
    table.append(row);
  });
  checks.append(table);
  const house=data?.house||{}, scene=section('她此刻',house.clock||'');
  scene.append(statusLine('状态',house.activity||(snapshot?snapshot.physiology?.asleep?'睡眠中':'清醒':null)),
    statusLine('位置',house.room||window.__chatPlace||null),
    statusLine('精力',percent(snapshot?.energy),'/ 100'),
    statusLine('水合度',percent(snapshot?.hydration),'%'),
    statusLine('近 24 小时睡眠',finite(snapshot?.sleepHours)?snapshot.sleepHours.toFixed(1):null,'小时'));
  if(snapshot?.chatReaction?.label)scene.append(statusLine('最近聊天',snapshot.chatReaction.label));
  const detailed=el('div','mon-columns');
  detailed.append(checks,scene);
  const details=el('div','mon-columns');
  const endocrine=section('激素与节律','相对指数 / 100');
  const legacy=data?.mood?.endo || {};
  const readings=snapshot?.readings || {};
  ENDOCRINE.forEach(([key,label])=>{
    endocrine.append(statusLine(label,percent(readings[key])??asPercent(legacy[key])));
  });
  details.append(memoryPanel(data?.memory||{},data?.mood||{}),endocrine);
  const body=section('身体读数',snapshot?'与生理面板同步':'最近采样');
  const bodyGrid=el('div','mon-signals');
  const legacyMetrics=array(data?.life);
  for (const [key,label,color] of METRICS) {
    if(key==='cortisol')continue;
    const old=legacyMetrics.find(item=>item.k===key||item.name===label);
    const value=snapshot?currentSignal(snapshot,key):asPercent(old?.v);
    bodyGrid.append(readout(label,value,'/ 100',color));
  }
  body.append(bodyGrid);
  const backups=backupsPanel(notify);
  root.replaceChildren(hero,detailed,body,intimacyPanel(root,snapshot),details,activityPanel(array(data?.activity)),backups.card);
  watchState(root,s=>{
    const rows=[
      statusLine('状态',house.activity||(s.physiology?.asleep?'睡眠中':'清醒')),
      statusLine('位置',house.room||window.__chatPlace||null),
      statusLine('精力',percent(s.energy),'/ 100'),statusLine('水合度',percent(s.hydration),'%'),
      statusLine('近 24 小时睡眠',finite(s.sleepHours)?Number(s.sleepHours).toFixed(1):null,'小时'),
    ];
    if(s.chatReaction?.label)rows.push(statusLine('最近聊天',s.chatReaction.label));
    scene.replaceChildren(scene.firstElementChild,...rows);
    ENDOCRINE.forEach(([key],i)=>{
      endocrine.children[i+1].querySelector('b').textContent=percent(s.readings[key])??'—';
    });
    METRICS.filter(([key])=>key!=='cortisol').forEach(([key],i)=>{
      bodyGrid.children[i].querySelector('strong').textContent=currentSignal(s,key)??'—';
    });
  });
  void backups.load();
}
