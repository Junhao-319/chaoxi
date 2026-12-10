// Shared authoritative state engine for AstrBot and its panel. No browser drift.
import fs from 'node:fs';import path from 'node:path';import readline from 'node:readline';
import {fresh,restore,setNeed,setCycle,act,advance,cavityEvent,setCavity,setPregnancyWeek,setLactation,lactationAct,converse} from './engine.mjs';
const file=process.argv[2];if(!file)throw Error('State file is required');
const chatReceipts=new Set();
let state;
for(const candidate of [file,file+'.bak']){
 try{
  const saved=JSON.parse(fs.readFileSync(candidate,'utf8'));
  state=restore(saved);state.revision=Number(saved.revision)||0;state.updatedAt=Number(saved.updatedAt)||Date.now();
  if(Array.isArray(saved.chatReceipts)){
   for(const id of saved.chatReceipts.slice(-240)){
    if(typeof id==='string'&&/^[0-9a-f]{64}$/.test(id))chatReceipts.add(id);
   }
  }
  break;
 }catch{}
}
state??=fresh();let last=state.updatedAt||Date.now();let seen=new Map();
function save(){state.updatedAt=last;fs.mkdirSync(path.dirname(file),{recursive:true});if(fs.existsSync(file))fs.copyFileSync(file,file+'.bak');fs.writeFileSync(file+'.tmp',JSON.stringify({...state,chatReceipts:[...chatReceipts]}));fs.renameSync(file+'.tmp',file)}
function drift(){const now=Date.now(),minutes=Math.max(0,Math.min(1440,(now-last)/60000));last=now;if(state.running){advance(state,minutes*state.speed);state.revision=(state.revision||0)+1}}
function dispatch(c){drift();if(c.eventId&&seen.has(c.eventId))return state;
 if(c.op==='chat'){
  if(typeof c.eventId!=='string'||!(/^[0-9a-f]{64}$/).test(c.eventId)||chatReceipts.has(c.eventId))return state;
  if(converse(state,c.text)){
   chatReceipts.add(c.eventId);
   if(chatReceipts.size>240)chatReceipts.delete(chatReceipts.values().next().value);
   state.revision=(state.revision||0)+1;save();
  }
  return state;
 }
 switch(c.op){case 'get':break;case 'need':setNeed(state,c.key,c.value);break;case 'cycle':setCycle(state,c.day);break;case 'action':act(state,c.kind);break;case 'advance':advance(state,c.minutes);break;
 case 'config':if(typeof c.running==='boolean')state.running=c.running;if([1,5,15].includes(c.speed))state.speed=c.speed;if(typeof c.autoCycle==='boolean')state.autoCycle=c.autoCycle;if(Number.isFinite(c.motion))state.motion=Math.max(0,Math.min(1.5,c.motion));if(Number.isFinite(c.cycleLength))state.cycle.length=Math.round(Math.max(21,Math.min(40,c.cycleLength)));if(Number.isFinite(c.bleedDays))state.cycle.bleedDays=Math.round(Math.max(2,Math.min(8,c.bleedDays)));setCycle(state,Math.min(state.cycle.day,state.cycle.length));break;
 case 'cavity':
  if(c.kind)cavityEvent(state,c.kind);
  else if(c.patch&&typeof c.patch==='object')setCavity(state,c.patch);
  else if(Number.isFinite(c.storage)||Number.isFinite(c.desire)||Number.isFinite(c.absorbRate)||typeof c.desireDecay==='boolean')setCavity(state,c);
  break;
 case 'pregnancy':if(Number.isFinite(c.week))setPregnancyWeek(state,c.week);break;
 case 'lactation':
  if(c.action)lactationAct(state,c.action,c.amount||'中',c.side||'双',c.note||'');
  else setLactation(state,c);
  break;
 case 'import':state=restore(c.state);break;
 case 'reset':state=fresh();break;default:throw Error('Unknown operation');}
 if(c.eventId){seen.set(c.eventId,Date.now());if(seen.size>1000)seen.delete(seen.keys().next().value)}
 if(c.op!=='get'){state.revision=(state.revision||0)+1;save();}return state;
}
readline.createInterface({input:process.stdin}).on('line',line=>{try{const c=JSON.parse(line);const result=dispatch(c);process.stdout.write(JSON.stringify({id:c.id,ok:true,state:result})+'\n')}catch{process.stdout.write(JSON.stringify({ok:false,error:'State operation failed'})+'\n')}});
setInterval(()=>{drift();save()},60000).unref();
process.on('SIGTERM',()=>{save();process.exit(0)});
