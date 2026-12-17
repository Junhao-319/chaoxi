const fs=require('node:fs'),assert=require('node:assert/strict'),vm=require('node:vm');
const source=fs.readFileSync(__dirname+'/../web/presence.js','utf8').replace(/\r\n/g,'\n');
for(const block of ['asleep','focus','fullscreen','voice','hidden']){
 let time=0,tick,note,voice=false;
 const store={'coast:sip':'yes'};
 const context={
  window:{chatPhysio:{}},navigator:{userAgent:''},
  localStorage:{getItem:k=>store[k]??null,setItem:(k,v)=>store[k]=v},
  Date:{now:()=>time},setInterval(fn,ms){if(ms===15000)tick=fn},setTimeout(){},
  document:{documentElement:{classList:{contains:()=>false},dataset:{}},
   querySelector:s=>voice&&s.includes('voice-room'),getElementById:()=>note,
   createElement:()=>({children:[],append(item){this.children.push(item)},setAttribute(){},remove(){note=null}}),
   body:{append:item=>note=item}}
 };
 vm.runInNewContext(source.slice(0,source.indexOf('setInterval(()=>{\n  if(!deferred'))+'})();',context);
 function silence(active){
   context.window.chatPhysio.asleep=block==='asleep'&&active;
   context.document.hidden=block==='hidden'&&active;
   voice=block==='voice'&&active;
   context.document.documentElement.dataset.power=block==='fullscreen'&&active?'fullscreen':'';
   store['coast:quietUntil']=block==='focus'&&active?time+300000:0;
 }
 time=3600000;silence(true);tick();assert(!note,block);
 silence(false);time+=15000;tick();assert(!note,block);
 time+=3600000;tick();assert.equal(note.id,'sip-note');
 note.children[2].onclick();time+=590000;tick();assert(!note);
 time+=10000;tick();assert(note);
}
console.log('5 quiet modes and snooze passed');

