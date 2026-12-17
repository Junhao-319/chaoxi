// Local character simulation. Values are game parameters, not medical readings.
import {defaults as physiologyDefaults,ensure,derive,drift,event as physiologicalEvent,cycleProfile,ensurePregnancy,pregnancyDefaults,fertility,pregnancyNote,ovulationDay,cavityDefaults,ensureCavity,cavityZone,bellyAmount,hcgIndex} from './physiology.mjs';
import {interpretConversation} from './conversation.mjs';
import {lacFresh,lacLoad,lacTick,lacAdvance,lacSettle,lacAvgHard,lacAvgFill,lacStage,lacStatus,ensureLactation} from './lactation.mjs';
export {fertility,pregnancyNote,ovulationDay,cavityDefaults,ensureCavity,cavityZone,bellyAmount,ensureLactation,lacAvgHard,lacAvgFill,lacStage,lacStatus,lacSettle,lacAdvance,lacTick};
export const clamp=(x,a=0,b=100)=>Math.min(b,Math.max(a,Number(x)||0));
export const smooth=(a,b,x)=>{const t=clamp((x-a)/(b-a),0,1);return t*t*(3-2*t)};
export const CHANNELS={
 urine:{label:'尿意',unit:'%',color:'#78cfe7'},
 bowel:{label:'便意',unit:'%',color:'#c3a57d'},
 hunger:{label:'饥饿',unit:'%',color:'#e7c17a'},
 thirst:{label:'口渴',unit:'%',color:'#7cbbf1'},
 fatigue:{label:'困倦',unit:'%',color:'#b9a1df'},
 cramps:{label:'经期不适',unit:'%',color:'#ed9dab'},
 shame:{label:'害羞',unit:'%',color:'#dca3c1'},
 tension:{label:'紧张',unit:'%',color:'#d2b780'},
 heart:{label:'心瞳表情',unit:'%',color:'#ed91ad'},
 joy:{label:'愉悦',unit:'%',color:'#87d5bd'},
 pain:{label:'疼痛',unit:'%',color:'#d8969d'},illness:{label:'生病',unit:'%',color:'#a3b393'},
 anger:{label:'生气',unit:'%',color:'#e39a88'},resentment:{label:'记仇',unit:'%',color:'#9aaec8'},
 fear:{label:'害怕',unit:'%',color:'#b4a1cc'},worry:{label:'担心',unit:'%',color:'#c9b38c'},dread:{label:'不安',unit:'%',color:'#aaa8cd'}
};
export function fresh(){const s={version:1,minutes:9*60+20,day:1,running:true,speed:1,
 needs:{urine:24,bowel:14,hunger:25,thirst:28,fatigue:18,cramps:0,shame:0,tension:12,heart:0,joy:38,pain:0,illness:0,anger:0,resentment:0,fear:0,worry:0,dread:0},
 cycle:{day:12,length:28,bleedDays:5},digest:{stomach:52,intestine:34,colon:24,water:12},
 relief:{urine:0,bowel:0,cramps:0},hydration:72,energy:82,sleepHours:7.5,sleepHistory:[[-30,420]],
 events:[],action:null,chatReaction:null,autoCycle:true,skin:'a',motion:1,physiology:physiologyDefaults(),pregnancy:pregnancyDefaults(),cavity:cavityDefaults(),lactation:lacFresh()};derive(s);s.energy=s.affect.energy*100;return s;}
export function restore(raw){
 const s=fresh();if(!raw||raw.version!==1)return s;
 for(const k of Object.keys(CHANNELS))s.needs[k]=clamp(raw.needs?.[k]??s.needs[k]);
 for(const k of Object.keys(s.digest))s.digest[k]=clamp(raw.digest?.[k]??s.digest[k]);
 for(const k of ['hydration','energy'])s[k]=clamp(raw[k]??s[k]);
 s.minutes=clamp(raw.minutes??s.minutes,0,1439.999);s.day=Math.max(1,Math.floor(Number(raw.day)||1));
 s.cycle.length=Math.round(clamp(raw.cycle?.length??28,21,40));
 s.cycle.bleedDays=Math.round(clamp(raw.cycle?.bleedDays??5,2,8));
 s.cycle.day=Math.round(clamp(raw.cycle?.day??12,1,s.cycle.length));
 s.running=raw.running!==false;
 s.speed=[1,5,15].includes(raw.speed)?raw.speed:1;s.motion=clamp(raw.motion??1,0,1.5);
 s.autoCycle=raw.autoCycle!==false;s.events=Array.isArray(raw.events)?raw.events.slice(0,40).filter(e=>typeof e?.text==='string'):[];
 if(raw.physiology){const def=physiologyDefaults();for(const k in def){const val=raw.physiology[k];if(typeof def[k]==='number'&&Number.isFinite(val))s.physiology[k]=k==='core_temp'?clamp(val,34,42):['lastMeal','lastDrink','wakeAt','groggyUntil','napDay'].includes(k)?val:clamp(val,0,1);else if(typeof val===typeof def[k])s.physiology[k]=val;}}
 const now=simulationMinute(s);
 if(typeof raw.chatReaction?.label==='string'&&raw.chatReaction.label.length<=36&&
  Number.isFinite(raw.chatReaction.minute)&&raw.chatReaction.minute<=now&&now-raw.chatReaction.minute<120){
  s.chatReaction={label:raw.chatReaction.label,minute:raw.chatReaction.minute};
 }
 if(Array.isArray(raw.sleepHistory)){
  s.sleepHistory=[];
  for(const interval of raw.sleepHistory.slice(-1440)){
   if(!Array.isArray(interval)||!interval.every(Number.isFinite)||interval.length!==2)continue;
   const [start,end]=interval;
   if(start<end&&end>now-1440&&end<=now&&start>=(s.sleepHistory.at(-1)?.[1]??-Infinity))s.sleepHistory.push([start,end]);
  }
 }else{
  const legacy=clamp(raw.sleepHours??7.5,0,24);
  const duration=(legacy>12?7.5:legacy)*60;
  const end=s.physiology.asleep?now:Math.min(now,(s.day-1)*1440+450);
  s.sleepHistory=duration?[[end-duration,end]]:[];
  // Old saves counted the same drink in both digestive water and this queue.
  s.physiology.fluid_queue=0;
 }
 recordSleep(s,now,now,false);
 if(raw.pregnancy){const def=pregnancyDefaults();ensurePregnancy(s);for(const k in def){const val=raw.pregnancy[k];if(val!==undefined)s.pregnancy[k]=val;}}
 if(raw.cavity){const cav=ensureCavity(s);const def=cavityDefaults();for(const k in def){const val=raw.cavity[k];if(val===undefined)continue;if(k==='events'&&Array.isArray(val))cav.events=val.slice(0,60);else if(typeof def[k]==='number')cav[k]=k==='storage'?clamp(val,0,200):k==='desire'?clamp(val,0,100):k==='absorbRate'?clamp(val,0,40):val;else cav[k]=val;}}
 else ensureCavity(s);
 if(raw.lactation)s.lactation=lacLoad(raw.lactation);else ensureLactation(s);
 s.needs.heart=0;derive(s);s.energy=s.affect.energy*100;return s;
}
export function setLactation(s,{on,left,right,hardnessL,hardnessR,capacity}={}){
 const lac=ensureLactation(s);
 if(on!=null)lac.on=!!on;
 if(capacity!=null)lac.capacity=clamp(capacity,40,150);
 if(left!=null)lac.sides.left.level=clamp(left,0,lac.capacity);
 if(right!=null)lac.sides.right.level=clamp(right,0,lac.capacity);
 if(hardnessL!=null)lac.sides.left.hardness=clamp(hardnessL,0,100);
 if(hardnessR!=null)lac.sides.right.hardness=clamp(hardnessR,0,100);
 lacTick(lac);
 return lac;
}
export function lactationAct(s,action='feel',amount='中',side='双',note=''){
 const lac=ensureLactation(s);
 if(!lac.on)return {lac,msg:'泌乳场景未启用'};
 const {msg}=lacSettle(lac,action,amount,side,note);
 log(s,`泌乳 · ${msg}`);
 return {lac,msg};
}
export function setPregnancyWeek(s,week=1){
 const p=ensurePregnancy(s);
 const requested=Math.round(clamp(week,0,40));
 const w=requested>0?Math.max(3,requested):0;
 if(w<=0){
  Object.assign(p,pregnancyDefaults());
  ensureCavity(s).coreLinked=false;
  log(s,'已清除怀孕');
 }else{
  p.status='pregnant';p.week=w;p.day=w*7;p.implanted=true;p.implantAt=null;
  p.hcg=hcgIndex(p.day);
  p.conceivedOn=simulationMinute(s)-(p.day-14)*1440;
  s.needs.cramps=0;
  log(s,`怀孕第 ${w} 周`);
 }
 derive(s);s.energy=s.affect.energy*100;
 return p;
}
export function setCavity(s,{storage,desire,absorbRate,desireDecay}={}){
 const cav=ensureCavity(s);
 if(storage!==undefined)cav.storage=clamp(storage,0,200);
 if(desire!==undefined)cav.desire=clamp(desire,0,100);
 if(absorbRate!==undefined)cav.absorbRate=clamp(absorbRate,0,40);
 if(desireDecay!==undefined)cav.desireDecay=!!desireDecay;
 derive(s);s.energy=s.affect.energy*100;
 return cav;
}
const CAVITY_KIND={
 intimate:{label:'内射',storage:18,desire:12,heat:25,text:'射进来了，里面还热着'},
 fuck:{label:'操她',storage:45,desire:35,heat:45,text:'操到腿软，里面全是你的'},
 fill:{label:'灌满',storage:200,desire:20,heat:55,absolute:true,text:'灌满了一肚子，一动就往外流'},
 anal:{label:'肛交',storage:0,desire:30,heat:50,text:'后面被撑开了，腿在抖'},
 oral:{label:'口交',storage:0,desire:25,heat:40,text:'含在嘴里，喉咙发酸'},
 ride:{label:'骑乘',storage:22,desire:30,heat:52,text:'骑在上面，腰停不下来'},
 doggy:{label:'后入',storage:25,desire:28,heat:50,text:'趴着被顶，抓不住床单'},
 relief:{label:'释放',storage:-28,desire:-8,heat:-40,text:'放出来了，腿还在抖'},
 soothe:{label:'安抚',storage:0,desire:-18,heat:-50,text:'被哄软了，慢慢贴着你'},
 chat_up:{label:'对话升温',storage:0,desire:10},
 chat_cool:{label:'对话降温',storage:0,desire:-10},
};
export function cavityEvent(s,kind,delta={}){
 const cav=ensureCavity(s);
 const previousStorage=cav.storage,previousDesire=cav.desire,previousHeat=cav.heat||0;
 const base=CAVITY_KIND[kind]||{label:delta.label||String(kind||'事件'),storage:0,desire:0};
 const ds=Number(delta.storage??base.storage)||0;
 const dd=Number(delta.desire??base.desire)||0;
 cav.storage=base.absolute?clamp(200,0,200):clamp(cav.storage+ds,0,200);
 cav.desire=clamp(cav.desire+dd,0,100);
 cav.heat=clamp((cav.heat||0)+(Number(base.heat)||0),0,100);
 if(['anal','oral','ride','doggy'].includes(kind))cav.mode=kind;
 const nowMin=(s.day-1)*1440+s.minutes;
 if(kind==='relief')cav.lastReliefAt=nowMin;
 if(cav.storage>previousStorage)cav.lastIntimateAt=nowMin;
 if(kind==='soothe'){
  physiologicalEvent(s,'calm');
  relaxNeeds(s);
 }
 const text=delta.text||base.text||`${base.label} · 储存${ds>=0?'+':''}${ds||0} 欲望${dd>=0?'+':''}${dd||0}`;
 const entry={time:clock(s),text,kind:kind||'custom',storage:cav.storage-previousStorage,
  desire:cav.desire-previousDesire,heat:cav.heat-previousHeat,storageAfter:cav.storage};
 cav.events.unshift(entry);cav.events.length=Math.min(cav.events.length,60);
 log(s,text);
 derive(s);s.energy=s.affect.energy*100;
 return entry;
}
export function period(s){return (!s.pregnancy?.status||s.pregnancy.status==='none')&&s.cycle.day<=s.cycle.bleedDays;}
function simulationMinute(s){return (s.day-1)*1440+s.minutes;}
function recordSleep(s,start,end,asleep){
 const intervals=s.sleepHistory;
 const last=intervals.at(-1);
 if(asleep){
  if(last&&Math.abs(last[1]-start)<1e-6)last[1]=end;
  else intervals.push([start,end]);
 }
 const cutoff=end-1440;
 while(intervals.length&&intervals[0][1]<=cutoff)intervals.shift();
 s.sleepHours=intervals.reduce((total,[from,to])=>total+to-Math.max(from,cutoff),0)/60;
}
export function phase(s){return cycleProfile(s).phase;}
export function log(s,text){s.events.unshift({time:clock(s),text});s.events.length=Math.min(s.events.length,40);}
export function clock(s){return `${String(Math.floor(s.minutes/60)).padStart(2,'0')}:${String(Math.floor(s.minutes%60)).padStart(2,'0')}`}
export function setNeed(s,key,value){if(!(key in CHANNELS)||key==='heart'||(key==='cramps'&&!period(s)))return;s.needs[key]=clamp(value);if(key==='urine')s.relief.urine=0;if(key==='bowel')s.relief.bowel=0;const f=ensure(s);if(['pain','anger','resentment','fear','worry','dread'].includes(key))f[key]=s.needs[key]/100;if(key==='illness')f.cytokines=s.needs[key]/100;if(key==='fatigue')f.adenosine=s.needs[key]/100;if(key==='joy')f.dopamine=clamp(.3+s.needs[key]*.007,0,1);derive(s);s.energy=s.affect.energy*100;}
export function setCycle(s,day){
 const was=period(s);s.cycle.day=Math.round(clamp(day,1,s.cycle.length));
 if(!period(s))s.needs.cramps=0;
 else if(!was)s.needs.cramps=38;
 log(s,`${phase(s)} · 周期第 ${s.cycle.day} 天`);
 derive(s);s.energy=s.affect.energy*100;
}

const DIALOGUE_EFFECTS={
 repair:{positive_heat:.19,negative_heat:-.17,chatCalm:.25,chatArousal:-.18,chatStress:-.18,joy:6,tension:-14,anger:-15,resentment:-7},
 distress:{negative_heat:.39,chatArousal:.54,chatStress:.47,fear:31,tension:20},
 conflict:{negative_heat:.36,chatArousal:.34,chatStress:.39,anger:23,tension:17,joy:-9},
 comfort:{positive_heat:.22,negative_heat:-.19,chatCalm:.31,chatStress:-.19,chatArousal:-.20,worry:-14,tension:-16,joy:9},
 warmth:{positive_heat:.30,chatArousal:.13,oxytocin:.10,joy:12,tension:-8},
 cheer:{positive_heat:.27,chatArousal:.19,joy:17,tension:-6},
 worry:{negative_heat:.21,chatArousal:.15,chatStress:.23,worry:19,tension:9},
};
function relaxNeeds(s){
 s.needs.tension=clamp(s.needs.tension-30);
 s.needs.shame=clamp(s.needs.shame-18);
}
export function converse(s,text){
 const {action,activity,mood,label}=interpretConversation(text);
 if(!label)return false;
 const f=ensure(s);
 if(action==='fall-asleep'||action==='wake'){
  const asleep=action==='fall-asleep';
  if(f.asleep!==asleep)physiologicalEvent(s,action);
  else if(!mood)return false;
 }else if(action)act(s,action);
 if(mood==='comfort'||mood==='repair'){
  const cavity=ensureCavity(s);
  cavity.heat*=mood==='comfort'?.72:.86;
 }
 for(const [key,delta] of Object.entries(DIALOGUE_EFFECTS[mood]||{})){
  if(key in s.needs){
   s.needs[key]=clamp(s.needs[key]+delta*(delta>0?1-s.needs[key]/100:1));
  }else{
   f[key]=clamp(f[key]+delta*(delta>0?1-f[key]:1),0,1);
  }
 }
 const description=action&&mood?label+' · '+activity:label;
 s.chatReaction={label:description,minute:simulationMinute(s)};
 log(s,'聊天 · '+description);
 derive(s);s.energy=s.affect.energy*100;
 return true;
}
export function act(s,type){
 const n=s.needs;
 const pregBefore=s.pregnancy?.status;
 physiologicalEvent(s,type);
 switch(type){
 case 'drink':s.digest.water=clamp(s.digest.water+25);break;
 case 'eat':{
  const meal=Math.min(40,100-s.digest.stomach);
  s.digest.stomach+=meal;
  n.hunger=clamp(n.hunger-meal*.82);break;
 }
 case 'urinate':s.relief.urine=n.urine/100;n.urine=4;break;
 case 'defecate':s.relief.bowel=n.bowel/100;n.bowel=3;break;
 case 'rest':n.tension=clamp(n.tension-12);break;
 case 'sleep':advance(s,120,true);break;
 case 'warm':if(period(s)){s.relief.cramps=n.cramps/100;n.cramps=clamp(n.cramps-25);}break;
 case 'calm':relaxNeeds(s);break;
 case 'pat':n.joy=clamp(n.joy+8);n.shame=clamp(n.shame+5);break;
 case 'clear-pregnancy':ensureCavity(s).coreLinked=false;break;
 case 'set-pregnant':{
  const cur=s.pregnancy?.status==='pregnant'?(s.pregnancy.week||1):0;
  setPregnancyWeek(s,cur>0?cur:1);
  return;
 }
 case 'intimate':cavityEvent(s,'intimate');derive(s);s.energy=s.affect.energy*100;return;
 case 'cavity-relief':cavityEvent(s,'relief');derive(s);s.energy=s.affect.energy*100;return;
 case 'cavity-soothe':cavityEvent(s,'soothe');derive(s);s.energy=s.affect.energy*100;return;
 case 'greet':case 'stretch':break;
 default:return;
 }
 s.action={type,at:Date.now(),duration:type==='sleep'?4500:type==='stretch'?5000:3600};
 const conceiveMsg=pregBefore==='pregnant'?'已经怀孕了':s.pregnancy?.implantAt!=null?'等待着床':(fertility(s).window?'尝试受孕 · 未确认':'不在易孕窗口');
 const labels={drink:'饮水 300 ml',eat:'进食',urinate:'小便 · 尿意缓解',defecate:'排便 · 腹部放松',rest:'休息',sleep:'睡眠 2 小时',wake:'醒来',warm:'保暖休息',calm:'放松',pat:'摸摸头',greet:'招手',stretch:'伸展',conceive:conceiveMsg,'clear-pregnancy':'清除怀孕状态'};
 log(s,labels[type]||type);
 derive(s);s.energy=s.affect.energy*100;
}
export function advance(s,minutes,sleeping=false){
 // Integrate in short intervals so skip-time matches regular updates.
 let left=clamp(minutes,0,1440);
 while(left>1e-8){
  const dt=Math.min(1,left);left-=dt;const n=s.needs,d=s.digest;
  const start=simulationMinute(s), asleep=sleeping||s.physiology.asleep;
  s.minutes+=dt;if(s.minutes>=1440){s.minutes-=1440;s.day++;if(s.autoCycle&&s.pregnancy?.status==='none')s.cycle.day=s.cycle.day%s.cycle.length+1;}
  const hour=s.minutes/60,night=hour>=23||hour<7;
  const sinceMeal=((s.day-1)*1440+s.minutes-ensure(s).lastMeal)/60;
  const mealFactor=sinceMeal<1.5?.35:sinceMeal<3?.7:sinceMeal>6?1.15:1;
  n.hunger=clamp(n.hunger+dt/60*5.5*mealFactor*Math.max(.25,1-.75*n.hunger/100)*(night?.25:1)*([6,7,11,12,17,18].includes(Math.floor(hour))?1.3:1));
  recordSleep(s,start,simulationMinute(s),asleep);
  const empty=d.stomach*(1-Math.pow(.5,dt/60));d.stomach=clamp(d.stomach-empty);
  const absorbed=d.intestine*(1-Math.pow(.5,dt/160));d.intestine=clamp(d.intestine+empty*.7-absorbed);
  const rectal=d.colon*(1-Math.pow(.5,dt/880));
  d.colon=clamp(d.colon+absorbed*.3-rectal);n.bowel=clamp(n.bowel+rectal*.9);
  const water=d.water*(1-Math.pow(.5,dt/38));d.water=clamp(d.water-water);
  s.hydration=clamp(s.hydration+water*.58-dt*(asleep?.020:.033));
  for(const k of ['shame','heart'])n[k]=clamp(n[k]*Math.exp(-dt/(k==='heart'?14:35)));
  n.joy=clamp(38+(n.joy-38)*Math.exp(-dt/80));n.tension=clamp(12+(n.tension-12)*Math.exp(-dt/100));
  for(const k in s.relief)s.relief[k]*=Math.exp(-dt/(k==='cramps'?65:5));
  drift(s,dt/60,asleep,{water,nutrients:absorbed});
  // 泌乳跟随模拟时间涨（dt 分钟 → 小时）
  try{const lac=ensureLactation(s);if(lac.on)lacAdvance(lac,dt/60)}catch{}
 }
 derive(s);s.energy=s.affect.energy*100;
 if(s.chatReaction&&simulationMinute(s)-s.chatReaction.minute>=120)s.chatReaction=null;
}
export function metrics(s){
 if(!s.readings)derive(s);return s.readings;
}
export function signals(s){
 const n=s.needs;return {
 urine:smooth(28,96,n.urine),bowel:smooth(25,94,n.bowel),hunger:smooth(32,94,n.hunger),thirst:smooth(30,92,n.thirst),
 fatigue:smooth(30,95,n.fatigue),cramps:period(s)?smooth(8,90,n.cramps):0,
 shame:smooth(10,95,n.shame),tension:smooth(20,95,n.tension),heart:smooth(10,95,n.heart),joy:smooth(42,95,n.joy),pain:smooth(10,95,n.pain),illness:smooth(10,95,n.illness),anger:smooth(10,95,n.anger),resentment:smooth(15,95,n.resentment),fear:smooth(10,95,n.fear),worry:smooth(15,95,n.worry),dread:smooth(15,95,n.dread)};
}
export const DESCRIPTIONS={
 idle:'站着发呆，没事',
 urine:'并着腿，有点急',
 bowel:'捂肚子，不太舒服',
 hunger:'肚子空了，想吃东西',
 thirst:'嘴唇干，想喝水',
 fatigue:'眼皮沉，想靠一会儿',
 cramps:'蜷着捂小腹',
 shame:'脸热，眼神躲开',
 tension:'肩膀紧，有点绷',
 heart:'心跳有点乱',
 joy:'嘴角自己翘起来了',
 pain:'皱着眉，护着',
 illness:'没劲，想躺',
 anger:'脸色不好，别凑近',
 resentment:'侧过脸，还在记着',
 fear:'缩了一下肩',
 worry:'眉心拧着，等你开口',
 dread:'心里发毛',
};
export function dominant(s,previous='idle'){
 const v=signals(s),priorities={urine:1.05,bowel:1.08,cramps:1.14,fatigue:.88,hunger:.8,thirst:.82,shame:.78,tension:.76,heart:.75,joy:.5,pain:1.1,illness:.95,anger:.86,resentment:.65,fear:.94,worry:.7,dread:.84};
 const scored=Object.entries(v).map(([k,x])=>[k,x*priorities[k]]).sort((a,b)=>b[1]-a[1]);
 let [best,score]=scored[0];if(score<.10)return 'idle';
 // A small lead is required before switching the primary action.
 const old=(v[previous]||0)*(priorities[previous]||0);
 if(previous!=='idle'&&old>.10&&score-old<.08)return previous;
 return best;
}
export function pose(s,time=0,look={x:0,y:0},actionTime=Date.now()){
 const v=signals(s),pain=Math.max(v.bowel*.8,v.cramps,v.pain*.85),urgent=v.urine,discomfort=Math.max(pain,urgent,v.illness*.6);
 const sleepy=Math.max(v.fatigue,v.illness*.35),shy=v.shame,heart=0,joy=v.joy*(1-discomfort*.8);
 const p={
  ParamAngleX:look.x*(12-discomfort*5)-shy*7-v.resentment*8-v.anger*4,
  ParamAngleY:look.y*6-pain*7-sleepy*5-shy*3-heart*2,
  ParamAngleZ:Math.sin(time*.7)*1.2-shy*3+heart*2,
  ParamBodyAngleX:look.x*2.2,ParamBodyAngleY:pain*6+sleepy*2+heart*1.5,
  ParamBodyAngleZ:0,
  ParamBreath:(Math.sin(time*(1.55+discomfort*.3+heart*.22))+1)*.5,
  ParamEyeBallX:look.x*(.7-heart*.2)-shy*.3,ParamEyeBallY:look.y*.6-sleepy*.15-pain*.15-heart*.12,
  ParamEyeLOpen:1-sleepy*.48-heart*.34-pain*.16,ParamEyeROpen:1-sleepy*.48-heart*.34-pain*.16,
  ParamEyeSmile:0,ParamBrowForm:-Math.max(pain,urgent*.8,shy*.4,v.fear*.8,v.worry*.7,heart*.4)+v.anger*.6,
  ParamMouthOpenY:heart*.18+discomfort*.03,ParamMouthForm:joy*.7+heart*.3-pain*.35,
  ParamMouthVariant:0,ParamCheek:Math.max(shy*.7,heart*.85),ParamHeartEyes:heart,
  ParamShoulder:discomfort*.45+shy*.35+v.fear*.35+heart*.16-sleepy*.25-v.illness*.2,
  ParamCrouch:0,ParamHipShift:0,
  ParamArmL:Math.max(pain*.72,v.hunger*.45,shy*.45,urgent*.30,heart*.3),
  ParamArmR:Math.max(pain*.62,shy*.48,urgent*.42,heart*.32),
  ParamElbowL:Math.max(pain*.8,v.hunger*.65,shy*.35,heart*.45),ParamElbowR:Math.max(pain*.72,shy*.4,urgent*.25,heart*.48),
  ParamLegClose:0,ParamKnee:0,
  ParamSkirtSway:0,ParamTailSway:Math.sin(time*.7-.8)*(.3-discomfort*.14),
 };
 const a=s.action,elapsed=a?(actionTime-a.at)/1000:99;
 if(a&&elapsed>=0&&elapsed<a.duration/1000){
  const env=Math.pow(Math.sin(Math.PI*elapsed/(a.duration/1000)),2),ease=1-discomfort*.7;
  if(a.type==='greet'){p.ParamArmR=-env*.9*ease;p.ParamElbowR=-env*.95*ease;p.ParamAngleZ+=env*2;}
  if(a.type==='drink'){p.ParamArmR=env*.9;p.ParamElbowR=env;p.ParamAngleY+=env*5;p.ParamMouthOpenY=env*.1;}
  if(a.type==='eat'){p.ParamArmL=env*.8;p.ParamElbowL=env*.95;}
  if(a.type==='stretch'){p.ParamArmL=-env*.8*ease;p.ParamArmR=-env*.8*ease;p.ParamShoulder-=env*.4*ease;}
  if(['rest','sleep'].includes(a.type)){p.ParamAngleY-=env*5;p.ParamEyeLOpen*=1-env*.7;p.ParamEyeROpen*=1-env*.7;}
  if(a.type==='pat'){p.ParamAngleZ+=env*3;p.ParamEyeSmile+=env*.4*ease;}
 }
 for(const id of ['ParamHipShift','ParamLegClose','ParamKnee','ParamCrouch','ParamFootLift','ParamBodyAngleZ','ParamSkirtSway'])p[id]=0;
 p.ParamBodyAngleX*=.15;p.ParamBodyAngleY*=.2;p.ParamShoulder*=.25;p.ParamTailSway*=.15;
 for(const id of ['ParamArmL','ParamArmR','ParamElbowL','ParamElbowR','ParamShoulder','ParamBodyAngleX','ParamBodyAngleY','ParamBodyAngleZ','ParamTailSway'])p[id]=0;
 p.ParamBreath=.5;
 return p;
}
// Critically damped springs preserve velocity when a target is interrupted.
export class Springs{
 constructor(){this.values={};this.velocity={};}
 step(target,dt,bounce=0){
  dt=clamp(dt,0,.08);
  for(const [key,goal] of Object.entries(target)){
   if(!(key in this.values)){this.values[key]=goal;this.velocity[key]=0;continue;}
   if(bounce>0&&/^Param(Body)?Angle[XYZ]$/.test(key)){
    // Closed-form damped oscillator, in seconds. Only pose channels overshoot.
    const body=key.startsWith('ParamBody'),w=body?13:21;
    const a=w*clamp(.76-.25*bounce+(body?.055:0),.36,.9);
    const b=Math.sqrt(w*w-a*a),s=Math.sin(b*dt)/b,c=Math.cos(b*dt),e=Math.exp(-a*dt);
    const x=this.values[key]-goal,v=this.velocity[key];
    this.values[key]=goal+e*(x*c+(v+a*x)*s);
    this.velocity[key]=e*(v*c-(w*w*x+a*v)*s);
    continue;
   }
   const omega=key.includes('EyeBall')?44:key.includes('Eye')?15:key.includes('Arm')||key.includes('Elbow')?7:9;
   const x=this.values[key]-goal,v=this.velocity[key],e=Math.exp(-omega*dt),j=v+omega*x;
   this.values[key]=goal+(x+j*dt)*e;this.velocity[key]=(v-omega*j*dt)*e;
  }return this.values;
 }
}
