// 泌乳系统（从 AstrBot qqfish_social/lactation.py 移植）
const CAP_START=100,CAP_MAX=150;
const FLOW_TIERS=[5,15,30];
const HARD_RISE=.35,HARD_FILL=1.6,HARD_RISE_STALE=1.6,STALE_HOURS=6;
const TAKE_RATIO={少:.12,中:.22,多:.35,空:.5};
const EMPTY_HINT=/软下去|软了|空了|吸干|没力气|硬块没了|不胀了|瘪了/;

export function lacFresh(cap){
 const c=Math.max(1,Math.floor(cap||CAP_START));
 const now=Date.now()/1000;
 return{
  on:false,capacity:c,
  sides:{left:{level:0,hardness:0},right:{level:0,hardness:0}},
  flow:1,sensitivity:0,shame:40,emptyCount:0,emptyTimes:[],
  totalFed:0,suckCount:0,lastDrainRatio:1,lastEmptyAt:0,lastSuckAt:0,
  inflamed:false,inflamedAt:0,fever:0,
  startedAt:now,lastSettleAt:now,lastTickAt:now,log:[],
 };
}
export function lacLoad(raw){
 try{
  const d=typeof raw==='string'?JSON.parse(raw||'{}'):(raw||{});
  if(d&&typeof d==='object'&&d.sides){
   const base=lacFresh(d.capacity);
   Object.assign(base,d);
   base.sides={
    left:{level:Number(base.sides?.left?.level)||0,hardness:Number(base.sides?.left?.hardness)||0},
    right:{level:Number(base.sides?.right?.level)||0,hardness:Number(base.sides?.right?.hardness)||0},
   };
   return base;
  }
 }catch{}
 return lacFresh();
}
const clamp=(v,lo,hi)=>Math.max(lo,Math.min(hi,Number(v)||0));
function fill(st,side){return clamp(st.sides[side].level/Math.max(1,st.capacity),0,1)}
export function lacAvgFill(st){return(fill(st,'left')+fill(st,'right'))/2}
export function lacAvgHard(st){return(Number(st.sides.left.hardness)+Number(st.sides.right.hardness))/2}

function rate(st,now){
 const days=Math.max(1,(now-Number(st.startedAt||now))/86400+1);
 const base=Math.min(14,8+.6*(days-1));
 const drain=clamp(st.lastDrainRatio??1,.6,1);
 const h=new Date(now*1000).getHours();
 const night=(h>=22||h<6)?1.4:1;
 const dawn=(h>=8&&h<13)?1.2:1;
 const mins=(now-Number(st.lastEmptyAt||0))/60;
 const refr=mins<15?.5:mins<45?.8:mins<150?.95:1;
 const recent=(st.emptyTimes||[]).filter(t=>now-Number(t)<=86400);
 const supply=recent.length>=3?1.25:1;
 return base*(.6+.8*drain)*night*dawn*refr*supply;
}
function checkInflamed(st,now){
 const lastEmpty=Number(st.lastEmptyAt||0);
 const worst=Math.max(Number(st.sides.left.hardness),Number(st.sides.right.hardness));
 if(worst>=90&&(now-lastEmpty)>8*3600&&!st.inflamed){
  st.inflamed=true;st.inflamedAt=now;st.fever=37.5;
 }else if(st.inflamed){
  if(worst<70){st.inflamed=false;st.fever=0}
  else st.fever=Math.min(38.8,37.5+(now-Number(st.inflamedAt||now))/(6*3600)*.3);
 }
}
function updateFlow(st){
 let flow=1;
 const n=Number(st.emptyCount||0);
 FLOW_TIERS.forEach((g,i)=>{if(n>=g)flow=i+2});
 if(Math.max(fill(st,'left'),fill(st,'right'))>=.85)flow=Math.max(flow,3);
 st.flow=flow;
}
export function lacAdvance(st,hours,now=Date.now()/1000){
 if(!st||st.on===false)return st;
 hours=Math.max(0,Number(hours)||0);
 if(hours<=0){st.lastTickAt=now;return st}
 const r=rate(st,now),cap=Math.max(1,Number(st.capacity));
 const stale=hours>=STALE_HOURS;
 for(const side of['left','right']){
  const s=st.sides[side];
  let lv=Number(s.level),f=clamp(lv/cap,0,1);
  s.level=clamp(lv+hours*r*(1-Math.pow(f,.6)),0,cap);
  const f2=clamp(s.level/cap,0,1);
  s.hardness=clamp(Number(s.hardness)+hours*(HARD_RISE+HARD_FILL*f2)*(stale?HARD_RISE_STALE:1),0,100);
  if(f2>=.5&&(now-Number(st.lastEmptyAt||0))>40*60)
   s.hardness=Math.max(s.hardness,Math.min(75,45+(f2-.5)*60));
  s.hardness=Math.min(s.hardness,20+f2*80);
 }
 checkInflamed(st,now);
 st.lastTickAt=now;
 return st;
}
export function lacTick(st,now=Date.now()/1000){
 const last=Number(st.lastTickAt||now);
 return lacAdvance(st,Math.max(0,(now-last)/3600),now);
}
function markDrained(st,now){
 st.emptyCount=Number(st.emptyCount||0)+1;
 const times=(st.emptyTimes||[]).map(Number);
 const prev=Number(st.lastEmptyAt||0);
 times.push(now);st.emptyTimes=times.slice(-30);
 if(prev&&(now-prev)<=86400)st.capacity=Math.min(CAP_MAX,Number(st.capacity||CAP_START)+2);
 st.lastEmptyAt=now;
}
function sidePhrase(st){
 const l=fill(st,'left'),r=fill(st,'right');
 if(Math.max(l,r)<.15)return '两边都空得差不多了';
 if(Math.abs(l-r)<.12)return '两边差不多';
 return l>r?'左边更满':'右边更满';
}
export function lacStatus(st){
 return`左 ${Math.round(fill(st,'left')*100)}% 右 ${Math.round(fill(st,'right')*100)}%，胀感 ${Math.round(lacAvgHard(st))}，出奶 ${st.flow||1} 档`;
}
export function lacStage(st){
 const h=lacAvgHard(st);
 const stages=[[20,'平静'],[45,'有点胀'],[70,'发胀有硬块'],[85,'胀得难受'],[101,'硬块堵着']];
 for(const[g,n]of stages)if(h<=g)return n;
 return'硬块堵着';
}
export function lacSettle(st,action='feel',amount='中',side='双',note=''){
 const now=Date.now()/1000;
 lacTick(st,now);
 st.lastSettleAt=now;
 const act=String(action||'').toLowerCase();
 const sides=(!side||side==='双'||side==='both')?['left','right']:side==='左'||side==='left'?['left']:['right'];
 if(act==='status')return{st,msg:lacStatus(st)};
 if(act==='suck'){
  const dry=EMPTY_HINT.test(String(note||''));
  if(dry)amount='空';
  if(!(amount in TAKE_RATIO))amount='中';
  const cap=Number(st.capacity);
  let drained=0;
  for(const sd of sides){
   const s=st.sides[sd];
   const lv=Number(s.level);
   let want;
   if(dry)want=lv;
   else{
    const f=clamp(lv/cap,0,1);
    want=Math.min(cap*TAKE_RATIO[amount]*(.7+.3*f),Math.max(1,lv*.6));
   }
   const after=Math.max(0,lv-want);
   s.level=after;
   s.hardness=clamp(Number(s.hardness)*(lv>0?after/lv:0),0,100);
   drained+=want;
  }
  st.suckCount=Number(st.suckCount||0)+1;
  st.lastSuckAt=now;
  st.sensitivity=clamp(Number(st.sensitivity||0)+3,0,100);
  st.shame=clamp(Number(st.shame||0)-2,0,100);
  const ratio=drained/Math.max(1,cap*sides.length);
  st.lastDrainRatio=ratio;
  if(drained>=Math.max(25,cap*.35)&&(amount==='空'||ratio>=.9))markDrained(st,now);
  updateFlow(st);
  return{st,msg:`吸出约 ${Math.round(drained)}ml，${sidePhrase(st)}`};
 }
 if(act==='drink'||act==='nurse'){
  for(const sd of sides){
   st.sides[sd].level=Math.max(0,Number(st.sides[sd].level)-25);
   st.sides[sd].hardness=clamp(Number(st.sides[sd].hardness)-15,0,100);
  }
  st.totalFed=Number(st.totalFed||0)+1;
  st.lastDrainRatio=Math.max(Number(st.lastDrainRatio||0),.7);
  markDrained(st,now);updateFlow(st);
  return{st,msg:'喝掉了，'+sidePhrase(st)};
 }
 if(act==='rub'){
  for(const sd of sides){
   st.sides[sd].level=Math.min(Number(st.capacity),Number(st.sides[sd].level)+4);
   st.sides[sd].hardness=clamp(Number(st.sides[sd].hardness)-6,0,100);
  }
  return{st,msg:'揉开了，'+sidePhrase(st)};
 }
 if(act==='feel'||act==='squeeze'){
  const n=String(note||'');
  let delta=0;
  if(/硬|胀|堵|沉|坠/.test(n))delta=4;
  else if(/软|空|舒服|松|轻/.test(n))delta=-4;
  else delta=2;
  for(const sd of sides)st.sides[sd].hardness=clamp(Number(st.sides[sd].hardness)+delta,0,100);
  return{st,msg:lacStatus(st)};
 }
 return{st,msg:'不认识的动作'};
}
export function ensureLactation(s){
 if(!s.lactation||!s.lactation.sides)s.lactation=lacFresh();
 return s.lactation;
}
