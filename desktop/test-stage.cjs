'use strict';
// Run in its own Node process. Use the bundled moc and Core, simulate Pixi's
// motion/save/render/restore order and advance the clock without a WebView.
const assert=require('node:assert/strict');
const fs=require('node:fs');
const path=require('node:path');
const root=path.join(__dirname,'../web/stage-assets');
const source=fs.readFileSync(path.join(root,'original/vendor/live2dcubismcore.min.js'),'utf8');
const sdk=new Function('require','__dirname',source+'\nreturn Live2DCubismCore')(require,root);
const bytes=fs.readFileSync(path.join(root,'model/deepseek/大肥鱼.moc3'));
const tap=require('../web/stage-assets/model/deepseek/Animation/摸头.motion3.json');
const blush=tap.Curves.find(c=>c.Id==='key7').Segments;
const clipWeight=blush.find((v,i)=>i>=4&&(i-4)%3===0&&v===1);
assert.equal(clipWeight,1);
async function run(){
 for(let attempt=0;attempt<200;attempt++){
  try{if(sdk.Version.csmGetVersion())break}catch{}
  await new Promise(resolve=>setTimeout(resolve,10));
 }
 // Run the unmodified Pixi adapter with rendering classes stubbed out.
 const vm=require('node:vm');
 const PIXI={utils:{EventEmitter:require('node:events')},Container:class{},Transform:class{},Matrix:class{},Point:class{},Rectangle:class{}};
 const context={PIXI,Live2DCubismCore:sdk,window:{Live2DCubismCore:sdk,PIXI},console,performance,setTimeout,clearTimeout};
 vm.runInNewContext(fs.readFileSync(path.join(root,'original/vendor/live2d.min.js'),'utf8'),context,{filename:'live2d.min.js'});
 const physics=()=>PIXI.live2d.CubismPhysics.create(require('../web/stage-assets/model/deepseek/大肥鱼.physics3.json'));
 const {Avatar}=await import('../web/stage-assets/avatar.mjs');
 const {fresh}=await import('../web/stage-assets/engine.mjs');
 const moc=sdk.Moc.fromArrayBuffer(bytes.buffer.slice(bytes.byteOffset,bytes.byteOffset+bytes.byteLength));
 const model=sdk.Model.fromMoc(moc),p=model.parameters;
 const index=new Map(p.ids.map((k,i)=>[k,i]));
 const get=id=>p.values[index.get(id)];
 const core={getParameterValueById:get,setParameterValueById(id,v){
  assert(index.has(id)&&Number.isFinite(v),id);
  p.values[index.get(id)]=v;
 }};
 let now=1000,reduced=false;
 global.document={hidden:false};
 global.matchMedia=()=>({matches:reduced});
 global.performance={now:()=>now};
 const bounds={left:0,top:0,width:400,height:800};
 const samples=[];
 global.window=new EventTarget();
 global.parent={document:{body:{matches:()=>false}}};
 document.body={classList:{contains:()=>false}};
 for(const fps of [15,30,60]){
  const state=fresh();
  state.autoReaction=false;
  state.needs.shame=85;
  const host=new EventTarget();
  host.getBoundingClientRect=()=>bounds;
  const a=new Avatar(host,()=>state);
  a.ready=true;
  a.model={internalModel:{coreModel:core,motionManager:{stopAllMotions(){}}}};
  a.ids=new Set(p.ids);
  for(const [id,i] of index)a.ranges[id]=[p.minimumValues[i],p.maximumValues[i]];
  a.applyOutfit();
  let saved=p.defaultValues.slice();
  const step=(frames=1,clip=false)=>{
   for(let i=0;i<frames;i++){
    now+=1000/fps;
    p.values.set(saved);
    if(clip)core.setParameterValueById('key7',clipWeight);
    a.captureMotionFace(core);
    saved.set(p.values);
    assert.equal(saved[index.get('key7')],0);
    a.tick();
    assert(!(get('key4')&&get('key5')));
    if(i===frames-1)model.update();
   }
  };
  step();
  await a.previewExpression('爱心眼');
  step(Math.ceil(.2*fps));
  assert(get('key4')>0&&get('key4')<1);
  await a.previewExpression('＞＜');
  step(Math.ceil(.4*fps));
  assert.equal(get('key5'),1);
  await a.previewExpression('脸红',600);
  step(Math.ceil(.4*fps));
  assert.equal(get('key7'),1);
  step(fps);
  assert.equal(a.expressionHold,null);
  assert.equal(get('key7'),0);
  a.motionBusy=true;a.voiceLevel=.6;
  step(fps,true);
  assert(Math.abs(get('ParamMouthOpenY')-.6)<.001);
  assert.equal(get('key7'),1);
  await a.previewExpression('neutral');
  step(fps,true);
  assert.equal(get('key7'),0);
  a.motionBusy=false;a.voiceLevel=null;
  step(fps);
  assert.equal(get('key7'),0);
  assert(Math.abs(get('ParamBrowLY'))<.001);
  state.autoReaction=true;
  step(fps);
  assert.equal(get('key7'),1);
  a.setExpression(null);
  step(fps);
  assert.equal(get('key7'),0);
  state.needs.shame=0;step();
  state.needs.shame=85;step(fps);
  assert.equal(get('key7'),1);
  state.autoReaction=false;step(fps);
  assert.equal(get('key7'),0);
  a.pointer.x=1;a.lastGazeAt=now;
  step(Math.round(fps*2/15));
  const eye=get('ParamEyeBallX')/1.16,head=get('ParamAngleX')/29,body=get('ParamBodyAngleX')/16;
  assert(eye>head&&head>body&&body>0,[eye,head,body].join());
  assert(Math.abs(head-.66)<.03&&Math.abs(body-.38)<.03,[eye,head,body].join());
  a.handlePetMove({clientX:240,clientY:120},bounds,true);
  step(2*fps);
  assert(get('ParamEyeLOpen')>.23&&get('ParamEyeLOpen')<.68);
  const phase=a.breathPhase;
  step(4*fps);
  assert(a.breathPhase-phase<3.65&&get('LeanInput')<-5);
  assert.equal(a.poseInput.ParamBreath,get('ParamBreath'));
  assert(a.pet.lean>.95&&get('ParamEyeLOpen')>.3&&get('ParamEyeLOpen')<.48);
  a.endPetSoon();
  step(1);
  a.handlePetMove({clientX:190,clientY:120},bounds,true);
  step(fps);
  assert.equal(get('key7'),1);
  a.endPetSoon();
  step(3*fps);
  assert(!a.pet.resetAt&&!a.expressionHold&&!get('key7'));
  a.outfit.Clothes5=1;
  a.kick(now,1.32);
  const keys=['FrontHairX4','SideHairX4','LateHairX5','SkirtLayerX5','Param_Angle_Rotation89'];
  const peaks=keys.map(()=>0);
  for(let i=0;i<fps;i++){
   step();
   keys.forEach((id,j)=>peaks[j]=Math.max(peaks[j],Math.abs(get(id))));
  }
  assert(peaks.every(v=>v>.03),peaks.join());
  assert.equal(get('Clothes1'),1);
  assert.equal(get('Clothes4'),1);
  a.bindPointer();
  const pointer=(type,x=200,y=120)=>host.dispatchEvent(Object.assign(new Event(type),{
   clientX:x,clientY:y,pointerId:1,pointerType:'mouse',button:0,buttons:type==='pointerdown'?1:0
  }));
  const tapAt=(x,y)=>{pointer('pointerdown',x,y);pointer('pointerup',x,y)};
  step(2*fps);
  for(const [zone,x,y] of [['forehead',200,120],['shoulder',253,230],['hair',300,310],['cheek',232,178]]){
   tapAt(x,y);
   assert.equal(a.contact?.zone,zone);
   step(.4*fps);
   const yaw=get('ParamAngleX'),look=get('ParamEyeBallX');
   assert(get('key7')>0&&get('key7')<.6);
   if(zone==='forehead')assert(get('ParamAngleY')<-7&&get('ParamEyeBallY')>0);
   if(zone==='shoulder')assert(yaw>10&&get('ParamBodyAngleX')>5);
   if(zone==='hair')assert(look>.78&&Math.abs(get('LateHairX5'))>.02);
   if(zone==='cheek'){
    assert(yaw>6&&look>.5);
    tapAt(x,y);step(.2*fps);
    assert.equal(a.contact.zone,'cheek');
    const before=get('ParamAngleX');
    tapAt(x,y);
    assert.equal(a.contact.zone,'shy');
    assert.equal(get('ParamAngleX'),before);
    step(.4*fps);
    const shy=['ParamAngleX','ParamEyeBallX','key7','Param_Angle_Rotation89'].map(get);
    assert(shy[0]<-10&&shy[1]<-.6&&shy[2]>.6&&Math.abs(shy[3])>.2,shy.join());
    samples.push([...peaks,...shy]);
    console.log(fps,'FPS shy head/eye/blush/tail',...shy.map(x=>x.toFixed(3)));
    tapAt(x,y);
    assert.equal(a.contact.zone,'shy');
   }
   step(3*fps);
   assert(!a.contact&&!get('key7')&&Math.abs(get('ParamAngleX'))<.01);
  }
  // Also evaluate the bundled 131-chain solver before beforeModelUpdate.
  let solver=physics();
  assert.equal(solver._physicsRig.subRigCount,131);
  a.bindPhysics(solver);
  core.getModel=()=>model;
  core.getParameterIndex=k=>index.get(k)??-1;
  let reference,referenceSolver,rest;
  const physicsStep=()=>{
   now+=1000/fps;
   if(reference){
    p.values.set(saved);
    referenceSolver.evaluate(core,1/fps);
    reference.tick();
    rest=keys.map(get);
   }
   p.values.set(saved);
   solver.evaluate(core,1/fps);
   a.tick();
   model.update();
  };
  a.pointer.x=0;a.lastGazeAt=0;
  for(let i=0;i<2*fps;i++)physicsStep();
  const stats=keys.map(()=>0),base=keys.map(get);
  for(let i=0;i<2*fps;i++){
   if(i===0||i===fps/5||i===fps*2/5)tapAt(232,178);
   physicsStep();
   keys.forEach((id,j)=>stats[j]=Math.max(stats[j],Math.abs(get(id)-base[j])));
  }
  assert(stats.every(v=>Number.isFinite(v)&&v>.05));
  assert(stats[4]<15&&stats.slice(0,4).every(v=>v<1),stats.join());
  samples.at(-1).push(...stats);
  console.log(fps,'FPS physics3 peaks',...stats.map(x=>x.toFixed(3)));
  // Exercise the actual Core after physics3, with identical wall-clock input.
  const physicsFor=seconds=>{for(let i=0;i<Math.round(fps*seconds);i++)physicsStep()};
  physicsFor(3);
  a.attendChat('typing',.32);
  a.chatLook.tilt=-1;a.chatLook.next=1.7;
  physicsFor(2/15);
  const glance=get('ParamEyeBallX'),turn=get('ParamAngleX');
  assert(glance>.18&&glance<.336&&turn>1&&turn<7,[glance,turn].join());
  physicsFor(13/15);
  assert(get('ParamEyeBallY')<-.22&&get('ParamAngleY')<-4);
  const roll=get('ParamAngleZ');
  physicsFor(2);
  assert(get('ParamAngleZ')<roll-2);
  a.attendChat('thinking',.32);
  a.chatLook.tilt=1;
  a.blink=0;a.blinkAt=2;
  const before=get('ParamAngleZ');
  physicsStep();
  assert(Math.abs(get('ParamAngleZ')-before)<4.5);
  physicsFor(1-1/fps);
  assert(Math.abs(a.blinkAt-1.19)<.001&&get('ParamAngleZ')>2);
  physicsFor(4);
  assert(get('ParamAngleZ')>1.8&&get('ParamAngleZ')<4);
  a.attendChat('idle');
  a.onChatStage=true;
  a.expressionHold={key:'smile',until:now+800};
  physicsFor(.4);
  assert(get('EyeSmile')>.55&&get('ParamMouthForm')>.2);
  physicsFor(2);
  assert(!a.expressionHold&&Math.abs(get('EyeSmile'))<.001&&Math.abs(get('ParamEyeBallY'))<.001);
  a.habit={kind:'aside',start:now,duration:1850};
  physicsFor(1);
  assert(get('EyeSmile')>.25&&get('ParamMouthForm')>.15);
  physicsFor(2);
  assert(Math.abs(get('EyeSmile'))<.001&&Math.abs(get('ParamMouthForm'))<.001);
  a.habit=null;a.onChatStage=false;
  // Compare each sample with an undragged rig breathing at the same phase.
  // A frozen baseline would count breathing and residual sway as drag.
  physicsFor(2);
  solver.release();
  solver=physics();a.bindPhysics(solver);
  reference=new Avatar(host,()=>state);
  Object.assign(reference,{ids:a.ids,ranges:a.ranges,model:a.model,ready:true,last:now,
    outfit:{...a.outfit},breathPhase:0,poseInput:{...a.poseInput}});
  a.breathPhase=0;
  referenceSolver=physics();reference.bindPhysics(referenceSolver);
  physicsFor(2);
  const drift=keys.map(()=>0);
  let lastRoll=0,maxRate=0;
  for(let i=0;i<fps*2;i++){
   if(i<fps*.6)a.moveWindow(2400,1000);
   if(i===fps*.6)a.moveWindow(0,0);
   physicsStep();
   const angle=get('ParamAngleZ');
   maxRate=Math.max(maxRate,Math.abs(angle-lastRoll)*fps);
   lastRoll=angle;
   assert(Math.abs(angle)<2.6&&Math.abs(get('ParamBodyAngleZ'))<1.8);
   if(i===fps*.6)assert(angle>1.6&&get('ParamAngleY')>.4&&a.carry.x<-.5,[angle,get('ParamAngleY'),a.carry.x].join());
   keys.forEach((id,j)=>drift[j]=Math.max(drift[j],Math.abs(get(id)-rest[j])));
  }
  console.log(fps,'FPS glance/head, carry peaks, max deg/s',...[glance,turn,...drift,maxRate].map(x=>x.toFixed(3)));
  assert(maxRate<24&&Math.abs(lastRoll)<.01);
  assert(drift.every(v=>v>.015)&&drift.slice(0,4).every(v=>v<.55)&&drift[4]<9);
  physicsFor(1);
  assert(keys.every((id,j)=>Math.abs(get(id)-rest[j])<drift[j]*.1+.005),keys.map((id,j)=>get(id)-rest[j]).join());
  samples.at(-1).push(glance,turn,...drift);
  for(let i=0;i<fps*.6;i++){a.moveWindow(-650,-400);physicsStep()}
  assert(get('ParamAngleZ')<-.8&&get('ParamAngleZ')>-1.2&&get('ParamAngleY')<-.35);
  physicsFor(2); // lost release event
  assert(Math.abs(get('ParamAngleZ'))<.01&&Math.abs(get('ParamBodyAngleY'))<.01);
  referenceSolver.release();solver.release();
  step(3*fps);
  assert(!get('key7')&&!a.contact);
  a.outfit.Clothes5=0;
  step();
  assert.equal(get('Param_Angle_Rotation89'),0);
  tapAt(172,176);step(.4*fps);
  assert(get('ParamAngleX')<0&&!get('Param_Angle_Rotation89'));
  step(2*fps);
  reduced=true;
  a.moveWindow(1900,350);a.attendChat('typing',.35);
  step(fps);
  assert(!a.carry.x&&!a.carry.y&&Math.abs(get('ParamEyeBallX'))<.001);
  a.attendChat('thinking');step(fps);
  assert(Math.abs(get('ParamAngleZ'))<.001);
  a.attendChat('idle');
  tapAt(232,178);tapAt(232,178);tapAt(232,178);
  step(.4*fps);
  assert(!a.impulses.length&&get('key7')>.6&&get('ParamAngleX')>=0);
  step(3*fps);assert(!get('key7'));
  a.kick(now,1);step();
  assert(!a.impulses.length);
  reduced=false;
  a.physicsEnabled=false;
  a.moveWindow(-1600,300);step(fps);
  assert(!a.carry.x&&!a.carry.y);
  a.kick(now,1);step();
  assert(keys.every(id=>get(id)===0));
  if(fps===60){
   const wait=ms=>new Promise(resolve=>setTimeout(resolve,ms));
   pointer('pointermove');
   assert.equal(a.pointerPhase,'idle');
   await wait(550);
   assert.equal(a.pointerPhase,'hover');
   assert(!a.pet.active);
   pointer('pointermove',225);
   assert(a.pet.active);
   pointer('pointerleave');
   assert(!a.pet.active);
   pointer('pointerdown');pointer('pointermove',230);
   await wait(270);
   assert(!a.pet.active);
   pointer('pointerup',230);
   assert.equal(a.contact,null);
   pointer('pointerdown');pointer('pointerup');
   assert.equal(a.contact.zone,'forehead');
   step(.4*fps);assert(get('ParamAngleY')<-6);
   pointer('pointerdown');await wait(270);
   assert(a.pet.active);
   step(fps);
   pointer('pointercancel');
   step(2*fps);
   assert(!a.pet.active&&!a.expressionHold&&!get('key7'));
   const swipe=(type,x)=>host.dispatchEvent(Object.assign(new Event(type),{
    clientX:x,clientY:120,pointerId:2,pointerType:'touch',button:0
   }));
   swipe('pointerdown',185);swipe('pointermove',215);
   assert(a.pet.active);
   swipe('pointerup',215);step(2*fps);
   assert(!a.pet.active&&!a.expressionHold&&!get('key7'));
  }
  a.physicsEnabled=true;
  a.windowGaze=true;
  for(const sign of [-1,1]){
   a.trackPointer(sign,-sign);
   pointer('pointerleave');
   step(Math.round(.6*fps));
   for(const id of ['ParamEyeBallX','ParamAngleX','ParamBodyAngleX'])assert(get(id)*sign>.85,id);
   for(const id of ['ParamEyeBallY','ParamAngleY','ParamAngleZ','ParamBodyAngleY','ParamBodyAngleZ'])
    assert(get(id)*sign<-.85,id);
  }
  a.motionBusy=true;
  a.trackPointer(-1,1);
  step(Math.round(.6*fps));
  assert(a.motionBusy&&get('ParamEyeBallX')<-.85&&get('ParamEyeBallY')>.85,'gaze during clip');
  a.motionBusy=false;
  step(3*fps);
  assert(Math.abs(get('ParamAngleX'))<.01&&Math.abs(get('ParamBodyAngleZ'))<.01);
  console.log(fps,'FPS eye/head/body',...[eye,head,body].map(v=>v.toFixed(3)),'peaks',...peaks.map(v=>v.toFixed(3)));
 }
 // Compare the actual Core outputs, including delayed chain peaks.
 for(const row of samples.slice(1))row.forEach((v,i)=>{
  assert(Math.abs(v-samples[0][i])<.015+Math.abs(samples[0][i])*.12,'FPS drift '+i+' '+v+' vs '+samples[0][i]);
 });
 model.release();moc._release();
}
// Core initializes its embedded WebAssembly asynchronously.
run().catch(e=>{console.error(e);process.exitCode=1});
