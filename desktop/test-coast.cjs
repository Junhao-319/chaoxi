const T=require('../web/house/official/static/vendor/three.min.js'),assert=require('node:assert/strict');
global.window=global.parent=global;require('../web/house/official/static/route.js');
const ctx=new Proxy({}, {get:(t,k)=>()=>ctx});
global.document={createElement:()=>({getContext:()=>ctx}),documentElement:{dataset:{}}};
global.matchMedia=()=>({matches:false});
// Record source paths before compacting the visible particle buffers.
const ids=[];
const src=require('node:fs').readFileSync(require.resolve('../web/house/official/static/garden.js'),'utf8');
new Function('ids',src.replace('for(const [a,b,q,v] of paths){',
 'let pathId=-1;for(const [a,b,q,v] of paths){pathId++;')
 .replace('streaks.setXYZ(n++,x,y,z);','ids[n]=pathId;streaks.setXYZ(n++,x,y,z);')
 .replace('else points.setXYZ(n++,x,y,z);','else {ids[n]=pathId;points.setXYZ(n++,x,y,z);}'))(ids);
const root=new T.Scene(),g=makeGarden(root,T,1.12,()=>0);
const particles=root.children[0].children.filter(x=>x.isLineSegments||x.isPoints);
console.log(particles.map(x=>x.type));
for(const air of ['rain','snow','clear']){
 document.documentElement.dataset.air=air;
 let count=0,prior=new Map(),samples=0;
 for(let i=0;i<30;i++){
 const positions=new Map();
 g.tick(20+i*.03,13);
 for(const p of particles)if(p.visible){
 const a=p.geometry.attributes.position;
 for(let j=0;j<p.geometry.drawRange.count;j+=p.isLineSegments?2:1){
 const x=a.getX(j),y=a.getY(j),z=a.getZ(j);
 if(Math.max(Math.abs(x+2.55),Math.abs(z-6.3))<1.52)assert(y>2.39);
 assert(!(x>-.25&&x<15.25&&z>-.2&&z<10.2));
 if(Math.abs(x-17.4)<1.77&&Math.abs(z-4.6)<.54)assert(y>.067+.32*(1-((x-17.4)/1.72)**2));
 // Match paths by their ground intercept, not by buffer order after culling.
 if(air==='rain'){
   const key=Math.round(z*10000)+'/'+Math.round((x-.095*y)*10000);
   if(prior.has(key)&&Math.abs(y-prior.get(key))<1){assert(y<prior.get(key));samples++;}
   positions.set(key,y);
   assert(a.getY(j+1)>y);
 }else{
   const key=Math.round(x*2)+'/'+Math.round(z*2);
   if(prior.has(key)&&Math.abs(y-prior.get(key))<.06&&y<prior.get(key))samples++;
   positions.set(key,y);
 }
 count++;
 }
 }
 prior=positions;
 }
 if(air!=='clear')assert(samples>10000);
 console.log(air,count,samples);assert(air==='clear'?count===0:count>5000);
}
const camera=new T.PerspectiveCamera(42,16/9,.1,140);
let reverse=0;
for(const [cx,cz,az,el,dist] of [[8.4,5.71,Math.PI/4,Math.PI/4,28.1],[6.83,-3.7,-Math.PI/2,.81,16.37],[7,1,1.13,1.29,8.4],[5,-3,-1.34,.49,9.15]]){
 camera.position.set(cx+dist*Math.cos(el)*Math.cos(az),dist*Math.sin(el),cz+dist*Math.cos(el)*Math.sin(az));
 camera.lookAt(cx,0,cz);camera.updateMatrixWorld();g.updateVisibility(camera);
 for(const air of ['rain','snow']){
  document.documentElement.dataset.air=air;
  let prior=new Map(),up=0,total=0;
  for(let i=0;i<50;i++){
   g.tick(25+i/30,13);
   const next=new Map(),p=particles.find(p=>p.visible),attr=p.geometry.attributes.position;
   for(let j=0;j<p.geometry.drawRange.count;j+=p.isLineSegments?2:1){
    const v=new T.Vector3().fromBufferAttribute(attr,j).multiplyScalar(1.12);
    const y=v.y=attr.getY(j);v.project(camera);
    if(Math.max(Math.abs(v.x),Math.abs(v.y),Math.abs(v.z))>1)continue;
    const old=prior.get(ids[j]);
    if(old&&y<old.y){total++;if(v.y>old.screen+1e-6)up++;}
    next.set(ids[j],{y,screen:v.y});
   }
   prior=next;
  }
  console.log('camera',el,air,up,total);assert(total>100);reverse+=up;
 }
}
assert.equal(reverse,0);
const layer={closest:()=>scene,append(){},clientWidth:960,clientHeight:600,isConnected:true};
const listeners={},frames=[];
const scene={querySelector:()=>null,dataset:{},addEventListener:(n,f)=>listeners[n]=f};
const lines=[],flakes=[];
const brush=new Proxy({moveTo:(x,y)=>lines.push(y),arc:(x,y)=>flakes.push(y)}, {get:(o,k)=>o[k]||(()=>{})});
document.createElement=()=>({getContext:()=>brush,setAttribute(){},style:{}});
document.querySelectorAll=()=>[layer];document.addEventListener=()=>{};
global.devicePixelRatio=1;
global.MutationObserver=class{observe(){}};
global.ResizeObserver=class{constructor(fn){this.observe=fn}};
global.requestAnimationFrame=f=>frames.push(f);
global.matchMedia=()=>({matches:false,addEventListener(){}});
require('../web/coast-air.js');
let time=0,seed=57;
Math.random=()=>((seed=Math.imul(seed,1664525)+1013904223>>>0)/4294967296);
for(const [air,points] of [['rain',lines],['snow',flakes]]){
 document.documentElement.dataset.air=air;
 const track=[];
 for(let i=0;i<20;i++){
   points.length=0;frames.shift()(time+=34);track.push(points[0]);
 }
 const falls=track.slice(1).filter((v,i)=>v>track[i]).length;
 assert(falls>=14,air+' should move down in screen space');
 console.log('bay',air,falls);
}


// Exercise the actual audio graph against a deterministic clock, without a device.
async function testFeedback(){
 const vm=require('node:vm'),fs=require('node:fs');
 const manifest=require('../web/audio-manifest.json');
 const el={append(){},setAttribute(){},addEventListener(){}};
 const doc={createElement:()=>el,querySelector:()=>el,getElementById:()=>el,addEventListener(){},body:{classList:{contains:()=>false}}};
 let now=0,devices=0,starts=0,ceiling;
 const gains=[],sources=[];
 function node(props={}){
   return {...props,connect(next){this.output=next;return next;}};
 }
 class AudioContext{
   constructor(){this.currentTime=0;devices++;this.state='running';this.destination=node();}
   createGain(){const g=node({gain:{exponentialRampToValueAtTime(v,t){this.fade=t;},setTargetAtTime(v){this.value=v;}}});gains.push(g);return g;}
   createDynamicsCompressor(){return node({threshold:{},knee:{},attack:{},release:{},ratio:{}});}
   createWaveShaper(){return ceiling=node();}
   createBufferSource(){const s=node({playbackRate:{},stop(t){this.end=t;},start(){starts++;}});sources.push(s);return s;}
   decodeAudioData(){return {duration:.08};}
 }
 const env={document:doc,location:{hash:'#/sea'},navigator:{webdriver:true},AudioContext,
   Audio:class{constructor(){devices++;}play(){return Promise.resolve()}pause(){}},performance:{now:()=>now},
   fetch:async()=>({ok:true,json:()=>manifest,arrayBuffer:()=>new ArrayBuffer(0)})};
 env.window=env;
 vm.runInNewContext(fs.readFileSync(require.resolve('../web/feedback.js'),'utf8'),env);
 const flush=()=>new Promise(resolve=>setImmediate(resolve));
 await flush();
 env.tideTone('drop');env.tideSetBgm(true,.4);assert.equal(devices,0);
 env.navigator.webdriver=false;env.__desktopSmoke={};env.tideTone('tap');assert.equal(devices,0);
 delete env.__desktopSmoke;
 env.tideSetBgm(false);env.tideSetSoundEnabled(false);
 // Unlock without sending a sample until the manifest buffers have decoded.
 env.tideSetUiVolume(0);env.tideSetSoundEnabled(true);await flush();env.tideSetUiVolume(.5);
 env.tideTone('drop');now=40;env.tideTone('glass');assert.equal(starts,1);
 now=90;env.tideTone('glass');assert.equal(starts,2);
 assert(sources[0].playbackRate.value<sources[1].playbackRate.value);
 assert(Math.max(...ceiling.curve)<=.82&&Math.min(...ceiling.curve)>=-.82);
 env.tideSetUiVolume(0);now=300;env.tideTone('tap');assert.equal(starts,2);
 env.tideStep('toilet',1);env.tideStep('bath',1);assert.equal(starts,3);
 assert(sources[2].playbackRate.value>=1.12&&sources[2].playbackRate.value<1.17);
 assert.equal(sources[2].end,.15);
 assert.equal(sources[2].output.gain.fade,.145);
 assert.equal(sources[2].output.output,gains[0].output);
 assert.equal(gains[0].output.output,ceiling);
 doc.hidden=true;now=500;env.tideStep('bath',1);assert.equal(starts,3);
 doc.hidden=false;now=700;
 const prefs=new Map();
 env.localStorage={getItem:k=>prefs.get(k)??null,setItem:(k,v)=>prefs.set(k,v)};
 const mix=env.tideMix,voice={volume:0},air={gain:{value:0}};
 mix.attach('tts',voice);mix.attach('ambient',air);
 for(const id of Object.keys(mix.defaults))mix.set(id,.35,true);
 assert.equal(voice.volume,.35);assert.equal(air.gain.value,.35);
 for(const id of Object.keys(mix.defaults)){
   mix.set(id,null,false);
   for(const other of Object.keys(mix.defaults))assert.equal(mix.level(other),id===other?0:.35);
   if(id==='tts')assert.equal(voice.volume,0);
   if(id==='ambient')assert.equal(air.gain.value,0);
   if(id==='ui'){const before=starts;env.tideStep('bath',1);assert.equal(starts,before+1);}
   mix.set(id,null,true);assert.equal(mix.level(id),.35);
 }
 assert.equal(prefs.get('tide:uiVolumeV4'),'0.35');
 for(const key of ['uiVolume','bgmVolume','ttsVolume','ambientVolume','steps'])assert.equal(prefs.get('tide:'+key),'0.35');
 console.log('audio: mute, material cooldown, independent steps and ceiling passed');
}
testFeedback().catch(e=>{console.error(e);process.exitCode=1;});
