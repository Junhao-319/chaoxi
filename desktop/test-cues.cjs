'use strict';
const assert=require('node:assert/strict');
const fs=require('node:fs'),vm=require('node:vm');
const source=file=>fs.readFileSync(require.resolve('../web/'+file),'utf8');
const messages=[],timers=new Map(),bridge=new EventTarget();
let now=0,pet=false,here=true,id=0,random=0;
const actor={app:{ticker:{started:true}},getState:()=>({}),pet:{},pointerPhase:'idle'};
const input={matches:()=>true,value:'',getBoundingClientRect:()=>({left:500,width:400})};
const caption={hidden:true,dataset:{}};
const document={
  documentElement:{classList:{contains:()=>pet},dataset:{}},
  body:{matches:q=>q.includes('home-mode')&&here},
  getElementById:key=>({cin:input,stageActionFeedback:caption})[key],
  querySelector:()=>null
};
const ctx=vm.createContext({
  window:{chrome:{webview:bridge}},document,innerWidth:1100,stageReady:false,
  stageFrame:{clientWidth:380,getBoundingClientRect:()=>({left:0,width:380})},
  chatSeq:0,chatUploading:false,pendingSticker:null,chatPhysio:{},
  Tide:{stage:()=>actor},sendStageCommand:msg=>messages.push(msg),
  performance:{now:()=>now},Math:Object.assign(Object.create(Math),{random:()=>random}),
  clearTimeout:key=>timers.delete(key),
  setTimeout(fn,ms){timers.set(++id,{at:now+ms,fn});return id}
});
const companion=source('companion.js');
vm.runInContext(companion.slice(companion.indexOf('  let recent='),companion.indexOf('  const touches='))+'Tide.pick=pick;',ctx);
vm.runInContext(source('stage-cues.js'),ctx);
const cues=ctx.window.StageCues;
function advance(ms){
  const end=now+ms;
  while(timers.size){
    const [key,{at,fn}]=[...timers].sort((a,b)=>a[1].at-b[1].at)[0];
    if(at>end)break;
    now=at;timers.delete(key);fn();
  }
  now=end;
}
const send=data=>bridge.dispatchEvent(new MessageEvent('message',{data:'move:'+data}));
const last=()=>messages.at(-1);
cues.route();
document.activeElement=input;cues.typing(true);
assert(!messages.length);
ctx.stageReady=true;cues.sync();
assert.equal(last().phase,'typing');assert(last().x>0);
advance(3000);cues.typing(true);advance(3000);assert.equal(messages.length,1);
cues.wait(true);assert.equal(last().phase,'thinking');
cues.typing(true);assert.equal(last().phase,'thinking');
actor.app.ticker.started=false;cues.sync();
actor.app.ticker.started=true;cues.sync();assert.equal(last().phase,'thinking');
advance(6000);cues.wait(false);assert.equal(last().phase,'idle');
cues.wait(true);advance(180001);assert.equal(last().phase,'idle');
here=false;cues.note('skip',{mine:7,hers:3});cues.note('shell',{kept:'紫蝶贝'});
here=true;cues.route();advance(3000);assert(caption.hidden);
document.activeElement=null;input.value='还没写完';advance(2000);assert(caption.hidden);
input.value='';advance(1300);assert.match(caption.textContent,/紫蝶贝/);
assert(!caption.hidden&&last().kind==='aside');
cues.typing(true);assert(caption.hidden);
cues.route();advance(5000);assert(caption.hidden);
cues.note('look');cues.route();advance(3000);assert(caption.hidden);
advance(130000);cues.route();advance(3000);assert(caption.hidden);
cues.note('passage',{signal:'两短一长'});cues.route();advance(3000);
assert.match(caption.textContent,/两短一长/);
advance(30000);pet=true;
send('-1000:540');assert.equal(last().vx,-1000);assert.equal(last().vy,540);
send('end');assert.equal(last().vx,0);assert(caption.hidden);
random=.8;send('large');assert(caption.hidden);
random=0;send('large');assert(caption.hidden);
advance(19000);send('large');assert(!caption.hidden);
const first=caption.textContent;
advance(20000);send('large');assert(caption.hidden);
advance(140000);send('large');assert(!caption.hidden&&caption.textContent!==first);
advance(155000);ctx.chatPhysio.asleep=true;send('large');assert(caption.hidden);
console.log('Stage cues passed: delayed mount, focus, pending, timeout, one-shot recall, draft, drag, cooldown, dedup and sleep');

// Feed the production stream parser in chunks, including the non-stream fallback.
async function checkChat(){
  const app=source('app.js'),noop=()=>{},flush=()=>new Promise(resolve=>setImmediate(resolve));
  pet=false;ctx.chatPhysio={};ctx.window.TextDecoder=TextDecoder;
  ctx.Tide.recall=noop;
  ctx.Tide.voice={ticket:()=>({play:noop,cancel:noop,warm:noop})};
  const replies=[];
  Object.assign(ctx,{TextDecoder,StageCues:cues,API:'api/',readIntimacy:null,chatStreamRow:null,
    chatAuto:false,chatVoice:false,chatBox:noop,chatSetBusy:noop,chatHeadTyping:noop,
    chatTyping:noop,chatNotify:noop,chatStatus:noop,stageFace:noop,chatPush:m=>replies.push(m)});
  vm.runInContext(app.slice(app.indexOf('function chatStreamOnce('),app.indexOf("window.addEventListener('online'",app.indexOf('function chatSend('))),ctx);
  const start=()=>{
    ctx.chatSend('回来啦',{requestId:'test'});
    assert.equal(last().phase,'thinking');
  };
  for(const first of [{d:'刚才'},{i:{id:'photo'}},{stage:{expr:'smile'}}]){
    let writer;
    ctx.fetch=async()=>new Response(new ReadableStream({start(stream){writer=stream}}));
    start();
    const sendLine=obj=>writer.enqueue(new TextEncoder().encode(JSON.stringify(obj)+'\n'));
    sendLine({d:' '});await flush();assert.equal(last().phase,'thinking');
    sendLine(first);await flush();assert.equal(last().phase,'idle');assert(ctx.chatSeq);
    sendLine({done:{ok:true,reply:'我还在数。'}});writer.close();
    await flush();assert.equal(ctx.chatSeq,0);assert(!replies.at(-1).failed);
  }
  ctx.fetch=async url=>url.endsWith('/stream')?new Response(null,{status:404}):Response.json({ok:true,reply:'在呢。'});
  start();await flush();assert.equal(last().phase,'idle');assert.equal(replies.at(-1).parts[0].v,'在呢。');
  ctx.fetch=async()=>{throw Error('offline')};
  start();await flush();assert.equal(last().phase,'idle');assert(replies.at(-1).failed);
  console.log('Chat stream text, image, face, HTTP fallback and disconnect passed');
}
checkChat().catch(err=>{console.error(err);process.exitCode=1});
