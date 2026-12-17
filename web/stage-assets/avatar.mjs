import {posture} from './presence.mjs';
import {Springs,clamp} from './engine.mjs';
import {EXPRESSIONS,autoExpression} from './expressions.mjs';
import {speakLine,pickPetLine,PET_LINES,TAP_LINES} from './voice.mjs';
import {intimacyDrive} from './intimacy.mjs';

const GAZE={
 natural:{headX:29,headY:24,bodyX:16,bodyY:7,z:13},
 head:{headX:30,headY:24,bodyX:6,bodyY:4,z:15},
 full:{headX:21,headY:22,bodyX:30,bodyY:12,z:11},
};

const OUTFIT_OPTIONS = {
 '放出尾巴': {tail:true}, '尾巴开关': {tail:false},
 '胸口衣服': {chest:true}, '换回胸口衣服': {chest:false},
 '全部还原': {chest:false}
};
const UNAVAILABLE_EXPRESSIONS = new Set([
 'neutral','smile','angry','troubled','blush','大号','中号','小号','默认体型',
 '体型1','体型2','裙子切换','脱鞋','穿鞋'
]);
const outfitName = name => name.replace(/^换装-/,'');
// Only facial exp3 channels. Leave wardrobe, props, lip sync and gestures to their owners.
const FACE_KEYS={'黑脸':'key1','流泪':'key2','圈圈眼':'key3','爱心眼':'key4','＞＜':'key5',
 '屑屑眼':'key6','脸红':'key7','加载':'key8','兔牙':'key9','流冷汗':'key13'};
const FACE_IDS=Object.values(FACE_KEYS);
const EYE_EFFECTS=new Set(['key3','key4','key5','key6']);

// Output chains from 大肥鱼.physics3.json. Delays are seconds per root and joint.
const LAYERS=[
 ['FrontHair',4,.012,.018,.21],['SideHair',4,.033,.024,.25],
 ['LateSideHair',5,.048,.028,.27],['LateHair',5,.065,.032,.28],
 ['ShortPonytail',4,.025,.021,.24],['RBow',7,.04,.023,.19],['LBow',7,.04,.023,.19],
 ['Skirt',4,.085,.028,.18],['SkirtLayer',5,.11,.031,.22],
 ['tail',7,.13,.038,.227]
];
const TAIL_IDS=['Param_Angle_Rotation84','Param_Angle_Rotation85','Param_Angle_Rotation86',
 'Param_Angle_Rotation87','Param_Angle_Rotation88','Param52','Param_Angle_Rotation89'];

const TOUCH_POSES={
 forehead:{turn:3,nod:-9,tilt:-5,body:1,roll:-1,eye:.18,down:.46,squint:.48,blush:.27},
 cheek:   {turn:9,nod:2,tilt:-10,body:2,roll:-2,eye:.65,down:-.08,squint:.21,blush:.46},
 shoulder:{turn:13,nod:-5,tilt:4,body:8,roll:5,eye:.76,down:-.48,squint:.06,blush:.14},
 hair:    {turn:6,nod:-6,tilt:-6,body:3,roll:-3,eye:.9,down:-.62,squint:.12,blush:.21},
 shy:     {turn:-16,nod:-7,tilt:11,body:-6,roll:4,eye:-.86,down:-.34,squint:.26,blush:.74}
};
const HAND_END = [
 {Movement2:1,Param62:.034,Param59:.476,Param60:.86,Param61:.002},
 {},
 {Movement1:1,Param36:.04,Param39:.2,Param41:-.732},
 {},
 {Movement3:1,Param40:1,Param39:.322,Param41:.702},
 {}
];
export class Avatar{
 constructor(host,getState,onTouch){
  this.host=host;this.getState=getState;this.onTouch=onTouch;
  this._motionToken=0;this.usingClip=false;this.impulses=[];this.poseTrail=[];
  this.spring=new Springs();
  for(const id of ['ParamBrowLY','ParamBrowRY','ParamBrowLAngle','ParamBrowRAngle']){
   this.spring.values[id]=this.spring.velocity[id]=0;
  }
  this.look={x:0,y:0};this.eyeLook={x:0,y:0};this.pointer={x:0,y:0};
  this.carry={x:0,y:0,vx:0,vy:0,until:0};
  this.frames=[];this.time=0;this.blinkAt=2.4;this.blink=0;this.ready=false;
  this.ids=new Set();this.ranges={};this.bounds=host.getBoundingClientRect();
  this.expression=null;this.busyUntil=0;this.dancing=false;this.reactUntil=0;
  this.speaking=false;this.mouth=0;this.outfitApplied=false;
  this.speechOpen=0;this.speechWeight=0;
  this.motionBusy=false;this.videoEl=null;this.outfitLocked=true;
  this.belly=0;this.baseScale=1;this.heat=0;
  this.gazeMode='natural';
  this.physicsEnabled=true;
  this.physicsStrength=68;
  this.physicsWind=0;
  this._physics=null;
  this.taps=[];this.contact=null;this.breathPhase=0;
  this.pet={
   active:false,region:null,since:0,lastMove:0,lastPos:null,
   angleX:0,angleY:0,angleZ:0,eyeClose:0,lean:0,leanTarget:0,resetAt:0,
  };
  this.userScale=1;
  this._outfitTarget=null;
 }
 async mount(manifest){
  performance.mark('live2d-mount');
  const stage=this.host?.closest?.('.character-stage')||document.getElementById('stage');
  stage?.classList.add('loading');
  const settings=manifest || fetch('model/Model.model3.json').then(async response=>{
   if(!response.ok)throw new Error('Live2D 模型清单读取失败');
   return {...await response.json(),url:response.url};
  });
  settings.catch(()=>{});
  if(!window.Live2DCubismCore)throw new Error('Cubism Core 未加载');
  const P=window.PIXI;
  if(!P?.live2d?.Live2DModel)throw new Error('Pixi Live2D 未加载');
  // Application first so Live2D textures bind to this WebGL context (from()-then-app draws blank).
  const app=this.app=new P.Application({
   width:Math.max(1,this.host.clientWidth),height:Math.max(1,this.host.clientHeight),
   autoStart:false,backgroundAlpha:0,antialias:false,autoDensity:true,
   resolution:Math.min(devicePixelRatio||1,1),powerPreference:'high-performance',
  });
  app.view.style.touchAction='none';
  app.view.style.cursor='pointer';
  app.view.style.opacity='0';
  this.host.append(app.view);
  performance.mark('live2d-renderer');
  const json=await settings;
  if(!json.FileReferences?.Moc)throw new Error('Live2D 模型清单缺少 Moc');
  const model=this.model=await P.live2d.Live2DModel.from(json,{
   autoInteract:false,autoUpdate:false,motionPreload:'NONE',idleMotionGroup:false,
  });
  performance.mark('live2d-model');
  try{model.internalModel.motionManager.stopAllMotions()}catch{}
  this._physics=model.internalModel.physics||null;
  // Cubism restores its saved motion after each frame. Feed the displayed
  // angles into its input rig before hair and shoulders are evaluated.
  if(this._physics)this.bindPhysics(this._physics);
  this.applyPhysicsOptions();
  try{if(model.internalModel.motionManager)model.internalModel.motionManager.playing=true}catch{}
  app.stage.addChild(model);model.anchor.set(.5,.5);
  model.alpha=1;
  const core=model.internalModel.coreModel,params=core.getModel().parameters;
  this.ids=new Set(params.ids);
  params.ids.forEach((id,i)=>{this.ranges[id]=[params.minimumValues[i],params.maximumValues[i]]});
  for(const part of ['Part10','Part46']){
   try{core.setPartOpacityById?.(part,0)}catch{}
  }
  if(this.ids.has('NoseNeer'))core.setParameterValueById('NoseNeer',0);
  const sticky=()=>this.forceOutfit();
  try{model.internalModel.on('afterMotionUpdate',()=>{sticky();this.captureMotionFace(core)})}catch{}
  try{model.internalModel.on('afterModelUpdate',sticky)}catch{}
  this.applyOutfit();
  this.resetHands();
  if (!this.host.clientWidth || !this.host.clientHeight) {
   await new Promise(resolve=>{
    const layout=new ResizeObserver(()=>{
     if(!this.host.clientWidth||!this.host.clientHeight)return;
     layout.disconnect();
     resolve();
    });
    layout.observe(this.host);
   });
  }
  this.fit();
  this.observer=new ResizeObserver(()=>this.fit());
  this.observer.observe(this.host);
  this.bindPointer();
  model.internalModel.on('beforeModelUpdate',()=>this.tick());
  app.ticker.add(()=>model.update(app.ticker.deltaMS));
  document.addEventListener('visibilitychange',()=>{this.frames.length=0;this.last=0;if(document.hidden){this.releaseStagePointer();app.stop();}else if(!this.onChatStage)app.start()});
  try{if(app.ticker)app.ticker.maxFPS=40}catch{}
  model.update(16);
  performance.mark('live2d-render-start');
  app.render();
  performance.mark('live2d-first-frame');
  app.view.classList.add('live2d-ready');
  app.view.style.opacity='1';
  this.ready=true;
  stage?.classList.remove('loading');
  if(!document.hidden&&(!this.onChatStage||this.host.clientWidth>0))app.start();
  if(window.requestIdleCallback)requestIdleCallback(()=>this.warmupInteractAssets(),{timeout:2500});
  else setTimeout(()=>this.warmupInteractAssets(),700);
  return this;
 }
 async warmupInteractAssets(){
  if(!this.model||this._warmed)return;
  this._warmed=true;
  const mm=this.model.internalModel?.motionManager;
  if(!mm?.loadMotion)return;
  const jobs=[mm.loadMotion('Idle',0)];
  const em=mm.expressionManager;
  if(em?.loadExpression){
   for(const name of ['脸红','＞＜','爱心眼']){
    const index=em.getExpressionIndex(name);
    if(index>=0)jobs.push(em.loadExpression(index));
   }
  }
  await Promise.allSettled(jobs);
 }
 // The bundled physics3 rig is authored at 60 Hz. Subdivide long frames
 // and interpolate the pose, restoring Pixi's baseline for each substep so
 // blended outputs never feed back into their own weights.
 bindPhysics(solver){
  const evaluate=solver.evaluate.bind(solver);
  const step=1/60;
  let remainder=0,previous=null,outputs;
  let baseline,rendered,chains;
  solver.evaluate=(core,seconds)=>{
   const pose=this.poseInput;
   if(!pose||this.dancing||this.motionBusy||performance.now()<this.busyUntil){
    previous=null;remainder=0;
    return evaluate(core,seconds);
   }
   const values=core.getModel().parameters.values;
   const dt=Math.min(.08,Math.max(0,seconds));
   if(!baseline){
    baseline=new Float32Array(values.length);
    rendered=new Float32Array(values.length);
   }
   if(dt+remainder+1e-7<step&&outputs&&previous){
    // A slightly early frame must not flash back to the unposed rig.
    for(const i of outputs)values[i]=rendered[i];
    remainder+=dt;
    previous=pose;
    return;
   }
   baseline.set(values);
   let elapsed=step-remainder;
   if(!previous&&dt<step)elapsed=dt;
   while(elapsed<=dt+1e-7){
    values.set(baseline);
    const u=dt>0?Math.min(1,elapsed/dt):1;
    for(const [id,value] of Object.entries(pose)){
     if(!this.ids.has(id))continue;
     const old=previous?.[id]??value;
     core.setParameterValueById(id,old+(value-old)*u);
    }
    evaluate(core,step);
    elapsed+=step;
   }
   if(!outputs)outputs=[...new Set(solver._physicsRig.outputs.map(o=>o.destinationParameterIndex).filter(i=>i>=0))];
   // Amplify only the final displacement. Never feed gain back into substeps.
   if(!chains){
    const ids=core.getModel().parameters.ids;
    chains=outputs.filter(i=>/Hair|Ponytail|Skirt|Bow|Ribbon|Ahoge/i.test(ids[i])||TAIL_IDS.includes(ids[i]))
     .map(i=>[i,...this.ranges[ids[i]],ids[i].includes("Hair")]);
   }
   const gain=this.physicsStrength*.0025;
   for(const [i,lo,hi,hair] of chains){
    // Smooth out tiny strand offsets left by Cubism's particle stop threshold.
    const delta=values[i]-baseline[i];
    const u=hair?Math.min(1,Math.abs(delta)/(.055*(hi-lo))):1;
    values[i]=clamp(baseline[i]+delta*(1+gain)*u*u*(3-2*u),lo,hi);
   }
   rendered.set(values);
   remainder=Math.max(0,dt+step-elapsed);
   previous=pose;
  };
 }
 trackPointer(x,y){
  if(!Number.isFinite(x)||!Number.isFinite(y))return;
  this.pointer.x=clamp(x,-1,1);
  this.pointer.y=clamp(y,-1,1);
  this.lastGazeAt=performance.now();
 }
 bindPointer(){
  let boundsAt=0, press=null, hoverTimer=0, holdTimer=0, hoverEvent=null, hoverAfter=0;
  const stage=this.host.closest?.('.character-stage')||this.host;
  this.pointerPhase='idle';
  const refreshBounds=()=>{
   const now=performance.now();
   if(now-boundsAt>80){this.bounds=this.host.getBoundingClientRect();boundsAt=now}
   return this.bounds;
  };
  const hit=(e,r)=>this.faceHit((e.clientX-r.left)/Math.max(1,r.width),(e.clientY-r.top)/Math.max(1,r.height));
  const stopHover=()=>{
   clearTimeout(this.strokeTimer);clearTimeout(hoverTimer);hoverTimer=0;hoverEvent=null;
   if(this.habit?.kind==='notice')this.habit=null;
   if(this.pointerPhase==='hover'){this.pointerPhase='idle';this.endPetSoon()}
  };
  const settle=()=>{
   stopHover();
   clearTimeout(holdTimer);
   press=null;
   this.pointerPhase='idle';
   this.endPetSoon();
  };
  this.releaseStagePointer=()=>{
   settle();this.contact=null;this.taps.length=0;
  };
  const gaze=(e,r)=>{
   if(this.windowGaze)return;
   this.lastGazeAt=performance.now();
   const cx=r.left+r.width*.5,cy=r.top+r.height*.22;
   this.pointer.x=clamp((e.clientX-cx)/Math.max(40,r.width*.32),-1,1);
   this.pointer.y=clamp((cy-e.clientY)/Math.max(36,r.height*.28),-1,1);
  };
  stage.addEventListener('pointermove',e=>{
   const r=refreshBounds();
   gaze(e,r);
   if(this.dancing)return;
   const onFace=hit(e,r);
   if(press&&press.id===e.pointerId){
    press.latest=e;
    if(this.pointerPhase==='press'&&Math.hypot(e.clientX-press.x,e.clientY-press.y)>=16){
     clearTimeout(holdTimer);
     this.pointerPhase=press.face&&onFace&&e.pointerType==='touch'?'hold':'drag';
    }
    if(this.pointerPhase==='hold'){
     if(onFace)this.handlePetMove(e,r,true);
     else this.endPetSoon();
    }
    return;
   }
   if(e.pointerType!=='mouse'||e.buttons||!onFace||performance.now()<hoverAfter){
    stopHover();return;
   }
   if(this.pointerPhase==='hover'){
    // A stationary pointer is eye contact. Pet only after a deliberate stroke.
    if(this.pet.active||Math.hypot(e.clientX-hoverEvent.clientX,e.clientY-hoverEvent.clientY)>Math.max(9,r.width*.035)){
     this.handlePetMove(e,r,true);
     clearTimeout(this.strokeTimer);
     this.strokeTimer=setTimeout(()=>{
      if(this.pointerPhase==='hover'){this.endPetSoon();hoverEvent=e;}
     },450);
    }
    return;
   }
   hoverEvent=e;
   if(!hoverTimer)hoverTimer=setTimeout(()=>{
    hoverTimer=0;
    if(!press&&hoverEvent&&!this.dancing&&hit(hoverEvent,refreshBounds())){
     this.pointerPhase='hover';
     if(!this.motionBusy&&!this.speaking&&!this.pet.active&&!(this.expressionHold?.until>performance.now()) &&
        !matchMedia('(prefers-reduced-motion: reduce)').matches){
      this.habit={kind:'notice',start:performance.now(),duration:1550};
     }
    }
   },520);
  },{passive:true});
  stage.addEventListener('pointerleave',()=>{
   if(!this.windowGaze)this.pointer={x:0,y:0};
   stopHover();
   if(!press)this.endPetSoon();
  });
  window.addEventListener('blur',()=>{if(!this.windowGaze)this.pointer={x:0,y:0};this.releaseStagePointer()});
  stage.addEventListener('pointerdown',e=>{
   if(e.button!==0||press||this.dancing)return;
   e.preventDefault();
   stopHover();
   try{stage.setPointerCapture?.(e.pointerId)}catch{}
   press={id:e.pointerId,x:e.clientX,y:e.clientY,t:performance.now(),latest:e,face:hit(e,refreshBounds())};
   this.pointerPhase='press';
   gaze(e,refreshBounds());
   if(press.face)holdTimer=setTimeout(()=>{
    if(!press||this.dancing||!hit(press.latest,refreshBounds()))return;
    this.pointerPhase='hold';
    this.handlePetMove(press.latest,refreshBounds(),true);
   },240);
  });
  stage.addEventListener('pointerup',e=>{
   if(!press||press.id!==e.pointerId)return;
   const tap=this.pointerPhase==='press'&&performance.now()-press.t<240&&
    Math.hypot(press.x-e.clientX,press.y-e.clientY)<16;
   settle();
   hoverAfter=performance.now()+440;
   try{stage.releasePointerCapture?.(e.pointerId)}catch{}
   if(!tap||this.dancing)return;
   if(parent.document.body.matches('.chat-mode,.home-mode'))parent.tideTone?.('glass');
   const r=refreshBounds();
   const [x,y]=this.modelPoint((e.clientX-r.left)/r.width,(e.clientY-r.top)/r.height,r);
   const zone=this.touchZone(x,y);
   if(zone)this.touch(zone,x);
   else this.reactZone(e);
  });
  const cancel=e=>{if(press&&press.id===e.pointerId)settle()};
  stage.addEventListener('pointercancel',cancel);
  stage.addEventListener('lostpointercapture',cancel);
  stage.addEventListener('wheel',e=>{
   if(!e.ctrlKey)return;
   e.preventDefault();
   const next=(this.userScale||1)*(e.deltaY<0?1.08:1/1.08);
   this.setUserScale(next);
   window.dispatchEvent(new CustomEvent('physio-line',{detail:{text:`缩放 ${(this.userScale*100)|0}%`}}));
  },{passive:false});
  stage.addEventListener('contextmenu',e=>{
   e.preventDefault();
   window.dispatchEvent(new CustomEvent('physio-context',{detail:{x:e.clientX,y:e.clientY}}));
  });
  stage.addEventListener('dblclick',e=>{
   e.preventDefault();
   window.dispatchEvent(new CustomEvent('physio-say-prompt'));
  });
 }
 // The moc is centered with letterboxing. Undo fit and user zoom before
 // testing the bounds of the face mesh, epaulettes and outer hair strands.
 modelPoint(nx,ny,r=this.bounds){
  const im=this.model?.internalModel,scale=this.model?.scale;
  const w=im?.originalWidth*scale?.x||r.width;
  const h=im?.originalHeight*scale?.y||r.height;
  return [.5+(nx-.5)*r.width/w,.5+(ny-.5)*r.height/h];
 }
 touchZone(x,y){
  const dx=Math.abs(x-.5);
  if(y>=.098&&y<.183&&dx<.14)return 'forehead';
  if(y>=.183&&y<.26&&dx<.116)return 'cheek';
  if(y>=.25&&y<.33&&dx>=.07&&dx<.185)return 'shoulder';
  if(y>=.185&&y<.475&&dx>=.116&&dx<Math.min(.31,.16+(y-.185)*.58))return 'hair';
  return null;
 }
 faceHit(nx,ny){
  const zone=this.touchZone(...this.modelPoint(nx,ny));
  return zone==='cheek'||zone==='forehead'?zone:null;
 }
 bodyZone(nx,ny){
  if(nx<.18||nx>.82||ny>1)return 'side';
  if(ny>=.30&&ny<.46&&nx>.28&&nx<.72)return 'chest';
  if(ny>=.46&&ny<.56&&nx>.26&&nx<.74)return 'waist';
  if(ny>=.56&&ny<.68&&nx>.32&&nx<.68)return 'crotch';
  if(ny>=.68&&ny<.86)return 'legs';
  if(ny>=.86)return 'feet';
  return 'side';
 }
 handlePetMove(e,r,holding=false){
  const nx=(e.clientX-r.left)/Math.max(1,r.width);
  const ny=(e.clientY-r.top)/Math.max(1,r.height);
  const [x,y]=this.modelPoint(nx,ny,r);
  const region=this.touchZone(x,y);
  const now=performance.now();
  const pos={x:e.clientX,y:e.clientY};
  if(!region){
   if(this.pet.active)this.endPetSoon();
   this.pet.lastPos=pos;
   return;
  }
  const last=this.pet.lastPos;
  this.pet.lastPos=pos;
  if(!this.pet.active){
   if(!holding&&(!last||Math.hypot(pos.x-last.x,pos.y-last.y)<.8))return;
   if(this.motionBusy&&this.motionGroup==='Tap')this.stopAllActions({keepExpression:true});
   if(this.touchBlush)this.faceWeights={...this.faceWeights,key7:Math.max(this.touchBlush,this.faceWeights?.key7||0)};
   this.contact=null;
   this.taps.length=0;
   this.pet.active=true;
   this.pet.since=now;
   this.expressionHold={key:'脸红',pet:true,until:Infinity};
   this.setExpression('脸红');
   this.touchLine('stroke');
  }
  const fx=clamp((x-.5)/.12,-1,1),fy=clamp((.19-y)/.09,-1,1);
  // Only change targets. The same springs carry velocity across regions.
  Object.assign(this.pet,{region,lastMove:now,resetAt:0,
   angleX:fx*13,angleY:region==='forehead'?-9:fy*7,angleZ:-fx*11});
 }
 endPetSoon(){
  if(!this.pet.active)return;
  if(performance.now()-this.pet.since>220)
   this.kick(performance.now(),-.58);
  if(!this.pet.resetAt)this.pet.resetAt=performance.now()+140;
  if(this.expressionHold?.pet)this.expressionHold.until=performance.now()+260;
  this.pet.active=false;
  this.pet.leanTarget=0;
  this.pet.lastPos=null;
 }
 applyPhysicsOptions(){
  const model=this.model;
  if(!model)return;
  if(!this.physicsEnabled||this.physicsStrength<=0){
   model.internalModel.physics=undefined;
   return;
  }
  if(this._physics)model.internalModel.physics=this._physics;
  const phy=model.internalModel.physics;
  if(!phy)return;
  // Cubism physics keeps CubismVector2 instances on _options.
  // Replacing them with plain {x,y} via setOptions breaks update (multiplyByScaler) and blanks the canvas.
  const opt=phy._options||phy.getOption?.();
  if(!opt?.wind||!opt?.gravity)return;
  const w=(this.physicsWind/100)*2*(this.physicsStrength/50);
  opt.wind.x=w;
  opt.wind.y=w*.15;
  opt.gravity.x=0;
  opt.gravity.y=-1;
 }
 setGazeMode(mode){
  if(GAZE[mode])this.gazeMode=mode;
 }
 setPhysics({enabled,strength,wind}={}){
  if(enabled!=null)this.physicsEnabled=!!enabled;
  if(strength!=null)this.physicsStrength=clamp(Number(strength),0,100);
  if(wind!=null)this.physicsWind=clamp(Number(wind),0,100);
  this.applyPhysicsOptions();
 }
 // Only swap fully decoded pairs. The Pixi adapter binds model.textures each frame.
 async setSkin(id,slots=[]){
  const token=this.skinRequest=Symbol();
  if(!this.ready||this.skinId===id)return;
  const originals=this.originalTextures??=this.model.textures.slice();
  const images=await Promise.all(slots.map(async index=>{
   const image=new Image();
   image.src='../outfits/skins/'+encodeURIComponent(id)+'/texture_0'+index+'.webp';
   await image.decode();
   if(image.width!==2048||image.height!==2048)throw Error('服装图层尺寸不符');
   return image;
  }));
  if(token!==this.skinRequest)return;
  const next=originals.slice();
  try{
   slots.forEach((index,k)=>{
    const base=originals[index].baseTexture;
    const canvas=document.createElement('canvas');
    canvas.width=base.realWidth;canvas.height=base.realHeight;
    const ctx=canvas.getContext('2d');
    ctx.drawImage(base.resource.source,0,0);
    // Atlas 01 occupies only the left 1024 columns. Keep every original alpha.
    ctx.globalCompositeOperation='source-atop';
    ctx.drawImage(images[k],0,0);
    next[index]=PIXI.Texture.from(canvas,{alphaMode:base.alphaMode});
   });
  }catch(error){
   next.forEach((t,i)=>{if(t!==originals[i])t.destroy(true)});
   throw error;
  }
  const old=this.model.textures;
  this.model.textures=next;
  this.skinId=id;
  old.forEach((t,i)=>{if(t!==originals[i])t.destroy(true)});
  if(!this.app.ticker.started)this.app.render();
 }
 applyOutfit(){
  const prev=this.outfit||{};
  this.outfit={
   Clothes1:1,
   Clothes2:0,
   Clothes3:prev.Clothes3??0,
   Clothes4:1,
   Clothes5:prev.Clothes5??0,
  };
  this.outfitLocked=true;
  this.forceOutfit();
  this.outfitApplied=true;
 }
 forceOutfit(){
  if(!this.model||!this.outfit||this.outfitLocked===false)return;
  const c=this.model.internalModel.coreModel;
  for(const id of ['Clothes1','Clothes2','Clothes3','Clothes4','Clothes5']){
   if(this.ids.has(id)&&this.outfit[id]!=null)c.setParameterValueById(id,this.outfit[id]);
  }
 }
 setOutfit({chest,tail}={}){
  const cur={...(this._outfitTarget||this.outfit),Clothes1:1,Clothes2:0,Clothes4:1};
  // Clothes3: 1 = 盖胸口，0 = 露
  if(chest!=null)cur.Clothes3=chest?1:0;
  if(tail!=null)cur.Clothes5=tail?1:0;
  this._outfitTarget={...cur};
  this._outfitFadeUntil=performance.now()+300;
  if(!this.outfit)this.outfit={...cur};
  this.outfitLocked=true;
 }
 catalog(){
  const mm=this.model?.internalModel?.motionManager;
  const defs=mm?.definitions||{};
  const motions={};
  for(const [group,list] of Object.entries(defs)){
   motions[group]=(list||[]).map((m,i)=>{
    const file=String(m?.File||m?.file||m?.Name||`#${i}`);
    const name=file.split('/').pop().replace(/\.motion3\.json$/i,'');
    return {group,index:i,name,file};
   }).filter(item=>group!=='Outfit'||Object.hasOwn(OUTFIT_OPTIONS,outfitName(item.name)));
  }
  const expressions=[];
  const em=mm?.expressionManager;
  const expDefs=em?.definitions||this._expressionFallback||[];
  for(let i=0;i<expDefs.length;i++){
   const d=expDefs[i];
   const name=d?.Name||d?.name||`expr${i}`;
   if(UNAVAILABLE_EXPRESSIONS.has(name))continue;
   expressions.push({name,index:i});
  }
  return {expressions,motions,outfit:{...this.outfit},gaze:this.gazeMode,physics:{enabled:this.physicsEnabled,strength:this.physicsStrength,wind:this.physicsWind}};
 }
 async loadCatalogFallback(){
  try{
   const r=await fetch('model/Model.full.model3.json',{cache:'no-store'});
   const j=r.ok?await r.json():null;
   const src=j||JSON.parse(await (await fetch('model/Model.model3.json',{cache:'no-store'})).text());
   this._expressionFallback=src.FileReferences?.Expressions||[];
   const motions={};
   for(const [group,list] of Object.entries(src.FileReferences?.Motions||{})){
    motions[group]=(list||[]).map((m,i)=>({group,index:i,name:String(m.File||'').split('/').pop().replace(/\.motion3\.json$/i,''),file:m.File}));
   }
   this._motionFallback=motions;
  }catch{}
 }
 fit(){
  if(!this.model)return;
  const r=this.bounds=this.host.getBoundingClientRect();
  const width=this.host.clientWidth,height=this.host.clientHeight;
  if(!width||!height||(width===this._fitW&&height===this._fitH&&Math.abs(this.app.screen.width-width)<1&&Math.abs(this.app.screen.height-height)<1))return;
  this._fitW=width;this._fitH=height;
  if(this.app.screen.width!==width||this.app.screen.height!==height)this.app.renderer.resize(width,height);
  const im=this.model.internalModel,w=im.originalWidth,h=im.originalHeight;
  // Must fit FULL body (head+feet). Overscale was cropping the feet.
  const scale=Math.min((width*.98)/w,(height*.98)/h);
  this.baseScale=scale;
  this.model.anchor.set(.5,.5);
  this.applyBellyScale();
  // Center in stage so feet sit on the bottom edge, head under the top.
  this.model.position.set(width*.5,height*.5);
  if(this.ready)this.app.render();
 }
 setPregnancyBelly(){
  this.belly=0;
  this.applyBellyScale();
 }
 applyBellyScale(){
  if(!this.model||!this.baseScale)return;
  const s=this.baseScale*(this.userScale||1);
  this.model.scale.set(s,s);
 }
 setUserScale(mult){
  this.userScale=clamp(Number(mult)||1,.55,1.85);
  this.applyBellyScale();
 }
 showBubble(text,ms=2200){
  if(!text)return;
  window.dispatchEvent(new CustomEvent('physio-line',{detail:{text,bubble:true,ms}}));
 }
 speakZone(zone,force=true){
  const text=pickPetLine(TAP_LINES[zone]||PET_LINES,{force});
  if(!text)return;
  this.showBubble(text);
  this.speaking=true;this.mouth=.3;
  const hot=zone==='feet'||zone==='chest'||zone==='crotch';
  speakLine(text,{
   emotion:hot?6:1,tier:hot?'high':'mild',style:hot?'tease':'shy',
   onBoundary:()=>{this.mouth=.5+Math.random()*.3},
   onEnd:()=>{this.speaking=false;this.mouth=0},
  });
 }
 // The SDK saves motion parameters immediately after afterMotionUpdate and
 // restores them after rendering. Isolate animated keys from that saved pose.
 captureMotionFace(core){
  this.clipFace={};
  for(const id of FACE_IDS){
   if(!this.ids.has(id))continue;
   const value=core.getParameterValueById(id);
   if(value&&this.motionBusy)this.clipFace[id]=clamp(value,0,1);
   if(value)core.setParameterValueById(id,0);
  }
 }
 setExpression(name,explicit=true){
  if(!this.model)return;
  if(explicit&&(!name||name==='neutral')){
   this.expressionHold=null;
   this.tapBoostUntil=0;
   this.contact=null;this.taps.length=0;
   this.suppressedAuto=autoExpression(this.getState());
   if(this.motionBusy)this.mutedFaceToken=this._motionToken;
  }
  const manager=this.model.internalModel.motionManager.expressionManager;
  const file=EXPRESSIONS[name]?.file||name;
  const key=FACE_KEYS[file];
  if((file||'neutral')===(this.expression||'neutral'))return true;
  if((key&&this.ids.has(key))||this.faceTarget){
   this.faceTarget=key||null;
   this.faceBlend={start:performance.now(),from:{...this.faceWeights}};
   if(key&&this.ids.has(key)){
    if(manager&&this.expression&&!FACE_KEYS[this.expression]){
     manager.reserveExpressionIndex=-1;
     manager.resetExpression();
    }
    this.expression=file;
    return true;
   }
  }
  if(!name||name==='neutral'){
   if(manager){
    manager.reserveExpressionIndex=-1;
    manager.resetExpression();
   }
   this.expression=null;return true;
  }
  this.expression=file;
  try{
   const index=manager?.getExpressionIndex(file);
   // Cubism remembers the last expression even after resetExpression().
   if(index>=0&&manager.expressions[index]===manager.currentExpression&&manager.currentExpression){
    manager.reserveExpressionIndex=-1;
    manager.restoreExpression();
    return true;
   }
   return Promise.resolve(this.model.expression(file)).then(ok=>{
    return ok!==false;
   }).catch(()=>{
    if(this.expression===file)this.expression=null;
    return false;
   });
  }catch{this.expression=null;return false}
 }
 blendFace(c,now,reduced,allowClip){
  const clip=allowClip&&this.motionBusy&&this.mutedFaceToken!==this._motionToken?this.clipFace:null;
  const goal=this.faceTarget;
  const target=goal?{[goal]:1}:clip||{};
  // When a clip ends, fade from its last displayed sample as well.
  if(this.usingClip!==!!clip){
   this.usingClip=!!clip;
   this.faceBlend={start:now,from:{...this.faceWeights}};
  }
  const {start,from}=this.faceBlend||{start:0,from:{}};
  const progress=reduced||!this.faceBlend?1:clamp((now-start)/(goal?320:380),0,1);
  const incoming=FACE_IDS.find(id=>EYE_EFFECTS.has(id)&&target[id]>0);
  const swap=incoming&&FACE_IDS.some(id=>id!==incoming&&EYE_EFFECTS.has(id)&&from[id]>0);
  const weights={};
  for(const id of FACE_IDS){
   if(!this.ids.has(id))continue;
   const eye=EYE_EFFECTS.has(id);
   const t=swap&&eye?clamp(progress*2-(id===incoming?1:0),0,1):progress;
   const old=from[id]||0,end=eye&&id!==incoming?0:target[id]||0;
   const w=t===1?end:old+(end-old)*t*t*(3-2*t);
   // A touch is a transient layer. Never bake its blush into clip or
   // expression weights, even if a manual expression starts mid-gesture.
   c.setParameterValueById(id,id==='key7'?Math.max(w,this.touchBlush||0):w);
   if(w>0)weights[id]=w;
  }
  this.faceWeights=weights;
  if(progress===1)this.faceBlend=null;
 }
 async previewExpression(name, holdMs=4200){
  if(!this.ready)return false;
  if(name==='neutral'){
   this.releaseStagePointer?.();
   return this.setExpression(null);
  }
  if(UNAVAILABLE_EXPRESSIONS.has(name))return false;
  this.releaseStagePointer?.();
  this.stopAllActions({keepExpression:!!FACE_KEYS[name]});
  const options=OUTFIT_OPTIONS[name];
  if(name==='尾巴开关'){this.setOutfit({tail:(this._outfitTarget?.Clothes5??this.outfit?.Clothes5??0)<.5});return true}
  if(options){this.setOutfit(options);return true}
  if(name==='竖食指开'||name==='竖食指关'){
   return this.playMotion('Hand',name==='竖食指开'?4:5,{replace:true});
  }
  const request=this.expressionHold={key:name,until:performance.now()+holdMs};
  const accepted=await this.setExpression(name);
  if(!accepted&&this.expressionHold===request)this.expressionHold=null;
  return accepted;
 }
 async toIdle(){
  this.stopAllActions({keepExpression:false});
  const mm=this.model?.internalModel?.motionManager;
  if(!mm)return false;
  try{
   if(mm.startRandomMotion)return !!(await mm.startRandomMotion('Idle',1));
   return !!(await this.model.motion('Idle',0,1));
  }catch(e){console.warn('idle resume failed',e);return false}
 }
 async motionDuration(group,index){
  if(!this._durations){
   try{
    const r=await fetch('model/deepseek/motion-durations.json',{cache:'force-cache'});
    this._durations=r.ok?await r.json():{};
   }catch{this._durations={}}
  }
  return Number(this._durations[`${group}/${index}`])||4.2;
 }
 async playMotion(group,index=0,{loop=false,priority=3,holdMs,replace=false}={}){
  if(!this.model)return false;
  if(group==='Dance'||this.videoEl?.style?.display==='block')this.stopVideoDance();
  const defs=this.model.internalModel?.motionManager?.definitions?.[group];
  if(!defs?.length){
   const fb=this._motionFallback?.[group];
   if(fb?.length&&this.model.internalModel?.motionManager){
    this.model.internalModel.motionManager.definitions[group]=fb.map(m=>({File:m.file}));
   }
  }
  const mm=this.model.internalModel?.motionManager;
  const list=mm?.definitions?.[group];
  if(!list?.length){console.warn('no motion group',group);return false}
  if(index<0||index>=list.length){console.warn('bad motion index',group,index);return false}
  if(group==='Outfit'){
   const file=String(list[index]?.File||list[index]?.file||'').split('/').pop()
    .replace(/\.motion3\.json$/i,'').replace(/^换装-/,'');
   if(!Object.hasOwn(OUTFIT_OPTIONS,file))return false;
   this.stopAllActions();
   this.setOutfit(OUTFIT_OPTIONS[file]);
   return true;
  }

  // model.motion() resolves when playback STARTS, not when it ends.
  // Never await it in a restart loop — that restarts every frame (卡顿+不动).
  this._motionToken=(this._motionToken||0)+1;
  const token=this._motionToken;
  clearTimeout(this._motionEndTimer);

  const isDance=group==='Dance'||(!!loop&&group!=='Idle');
  // A new hand/tap clip must own the arm immediately, otherwise the idle-hold
  // pose fights it and the gesture looks stuck.
  if(group==='Hand'||group==='Tap'){
   this._handHold=null;this._handCur=null;this._handFadeUntil=0;
  }
  this.motionBusy=true;
  this.motionGroup=group;
  this.dancing=isDance;
  // Live2D dance needs procedural sway — moc curves alone barely move full-body.
  if(isDance&&this.videoEl?.style?.display!=='block')this._danceProc=true;

  const realDur=await this.motionDuration(group,index);
  if(this._motionToken!==token)return false;
  const duration=holdMs??(isDance?1e12:Math.max(900,realDur*1000+250));
  this.busyUntil=performance.now()+duration;

  try{
   // Resolve the clip before taking over the stage, and ignore obsolete requests.
   const mot=mm?.loadMotion?await mm.loadMotion(group,index):null;
   if(this._motionToken!==token)return false;
   if(mot){
    try{mot.setIsLoop?.(!!loop);mot.setIsLoopFadeIn?.(!!loop)}catch{}
   }
   if(replace)mm.stopAllMotions();
   let ok=await this.model.motion(group,index,priority);
   if(this._motionToken!==token)return false;
   if(!ok&&(group==='Hand'||group==='Tap')){
    // Switching between short hand clips can be refused while the old one fades.
    try{mm.stopAllMotions()}catch{}
    await new Promise(r=>setTimeout(r,30));
    if(this._motionToken!==token)return false;
    ok=await this.model.motion(group,index,priority);
    if(this._motionToken!==token)return false;
   }
   if(!ok){
    console.warn('motion start rejected',group,index);
    this.dancing=false;this.motionBusy=false;this.busyUntil=0;this.outfitLocked=true;
    return false;
   }
   if(isDance||loop)return true;

   // Non-loop: free gaze after holdMs (NOT when startMotion resolves).
   this._motionEndTimer=setTimeout(()=>{
    if(this._motionToken!==token)return;
    // Hand 动作播完必须复位，否则胳膊/手指停在拧着的关键帧。
    if(group==='Tap')this.resetHands();
    if(group==='Hand')this.resetHands(HAND_END[index]);
    this.dancing=false;this.motionBusy=false;this.busyUntil=performance.now()+200;
    this.outfitLocked=true;
   },Math.max(400,duration));
   return true;
  }catch(e){
   if(this._motionToken!==token)return false;
   console.warn('motion fail',group,index,e);
   this.dancing=false;this.motionBusy=false;this.busyUntil=0;this.outfitLocked=true;
   return false;
  }
 }
 async dance(which='sway'){
  this._motionToken=(this._motionToken||0)+1;
  clearTimeout(this._motionEndTimer);
  try{this.model?.internalModel?.motionManager?.stopAllMotions?.()}catch{}
  this.stopVideoDance();
  // 保持短裙脱鞋
  this.setOutfit({});
  // blue-whale：万圣节/比心/无名 → 各自 webm；左右摇/律动 → Cubism Dance（绝不串 dance.webm）
  const webm={
   halloween:'model/deepseek/dance.webm',
   '万圣节舞蹈':'model/deepseek/dance.webm',
   bixin:'model/deepseek/dance-bixin.webm',
   wuming:'model/deepseek/dance-wuming.webm',
   '比心小舞蹈':'model/deepseek/dance-bixin.webm',
   '无名小舞蹈':'model/deepseek/dance-wuming.webm',
  };
  this._danceStyle=which;
  this._danceProc=false;
  const key=which;
  if(webm[key]){
   const ok=await this.playVideoDance(webm[key]);
   if(ok)return true;
   // 比心/无名缺文件：明确失败，绝不拿别的舞顶替
   if(key==='bixin'||key==='wuming'||key==='比心小舞蹈'||key==='无名小舞蹈')return false;
  }
  // 左右摇=Dance0，律动=Dance1；万圣节 webm 失败时也退 Cubism
  this.dancing=true;this.motionBusy=true;this.busyUntil=performance.now()+1e12;
  this._danceProc=true;
  const idx=(key==='beat'||key==='律动')?1:0;
  const ok=await this.playMotion('Dance',idx,{loop:true});
  if(ok===false){
   this.dancing=true;this.motionBusy=true;this.busyUntil=performance.now()+1e12;
   this._danceProc=true;
  }
  return true;
 }
 playVideoDance(src){
  if(!this.host)return Promise.resolve(false);
  this._danceProc=false;
  this.dancing=true;this.motionBusy=true;this.busyUntil=performance.now()+1e12;
  let v=this.videoEl;
  if(!v){
   v=this.videoEl=document.createElement('video');
   v.className='dance-video';
   v.loop=true;v.volume=.8;v.playsInline=true;v.preload='auto';
   Object.assign(v.style,{position:'absolute',inset:'0',width:'100%',height:'100%',objectFit:'contain',zIndex:'5',pointerEvents:'none',background:'transparent'});
   this.host.append(v);
  }
  if(this.model)this.model.visible=false;
  const abs=new URL(src,document.baseURI).href;
  if(v.dataset.src!==abs){v.dataset.src=abs;v.src=abs;v.load()}
  v.style.display='block';
  v.muted=false;
  return this.resumeDanceVideo().catch(error=>{
   console.warn('webm dance failed',error);
   this.stopVideoDance();
   this.dancing=false;this.motionBusy=false;this.busyUntil=0;
   return false;
  });
 }
 async resumeDanceVideo(){
  const video=this.videoEl;
  if(!video||video.style.display!=='block')return false;
  try{
   await video.play();
   return true;
  }catch(error){
   if(error.name!=='NotAllowedError')throw error;
   video.muted=true;
   await video.play();
   if(!this.danceSoundButton){
    const button=this.danceSoundButton=document.createElement('button');
    button.type='button';button.textContent='播放舞蹈音乐';
    Object.assign(button.style,{position:'absolute',right:'12px',top:'12px',zIndex:'6',padding:'8px 12px',
      border:'1px solid #637d98',borderRadius:'9px',background:'#172d43',color:'#eff7ff',cursor:'pointer'});
    button.addEventListener('pointerdown',event=>event.stopPropagation());
    button.onclick=async()=>{
     video.muted=false;
     try{await video.play();button.hidden=true;}catch{video.muted=true;}
    };
    this.host.append(button);
   }
   this.danceSoundButton.hidden=false;
   return true;
  }
 }
 stopVideoDance(){
  const v=this.videoEl;
  if(v){try{v.pause()}catch{}v.style.display='none'}
  if(this.danceSoundButton)this.danceSoundButton.hidden=true;
  this.dancePausedOffstage=false;
  if(this.model)this.model.visible=true;
 }
 /** Reset hand/gesture params left behind by Hand motions (否则手会拧住). */
 resetHands(target={}){
  if(!this.model)return;
  const c=this.model.internalModel.coreModel;
  const zero=['Movement1','Movement2','Movement3','Param36','Param39','Param40','Param41','Param42','Param43','Param59','Param60','Param61','Param62','Param57'];
  // Read the pose the clip left behind, then ease to neutral (~0.28s) instead of snapping.
  const from={};
  for(const id of zero){
   if(!this.ids.has(id))continue;
   try{from[id]=c.getParameterValueById(id)||0}catch{from[id]=0}
  }
  try{if(this.ids.has('Param56'))from.Param56=c.getParameterValueById('Param56')??1}catch{from.Param56=1}
  this._handCur={...from};
  this._handFadeUntil=performance.now()+280;
  for(const id of zero){
   if(this.ids.has(id))try{c.setParameterValueById(id,target[id]??0)}catch{}
  }
  if(this.ids.has('Param56'))try{c.setParameterValueById('Param56',1)}catch{}
  this._handHold={Movement1:0,Movement2:0,Movement3:0,Param36:0,Param39:0,Param40:0,Param41:0,Param42:0,Param43:0,Param57:0,Param59:0,Param60:0,Param61:0,Param62:0,Param56:1};
 }
 stopDance(){
  this.stopAllActions({keepExpression:true});
 }
 /** 消除动作：停舞 + 停 motion + 把手势拧巴复位 */
 stopAllActions({keepExpression=false}={}){
  this._motionToken=(this._motionToken||0)+1;
  clearTimeout(this._motionEndTimer);
  this._danceProc=false;
  this._danceStyle=null;
  this.stopVideoDance();
  if(!this.model)return;
  try{this.model.internalModel.motionManager.stopAllMotions()}catch{}
  this.dancing=false;this.motionBusy=false;this.busyUntil=0;
  this.outfitLocked=true;
  this.resetHands();
  this.forceOutfit();
  if(!keepExpression){
   this.expressionHold=null;
   this.setExpression(null);
  }
 }
 perform(reaction){
  if(!reaction||!this.ready)return;
  const now=performance.now();
  this.expressionHold={key:reaction.expression,until:now+3200};
  try{this.setExpression(reaction.expression)}catch(e){console.warn('expression',e)}
  this.speaking=true;this.mouth=.35;
  speakLine(reaction.text,{
   emotion:reaction.emotion,
   tier:reaction.tier,
   style:reaction.style,
   onBoundary:()=>{this.mouth=.55+Math.random()*.4},
   onEnd:()=>{this.speaking=false;this.mouth=0},
  });
  window.dispatchEvent(new CustomEvent('physio-line',{detail:{text:reaction.text,expression:reaction.expression,emotion:reaction.emotion,tier:reaction.tier}}));
 }
 touchLine(zone){
  if(!this.onChatStage||this.getState().physiology?.asleep||this.motionBusy)return;
  const now=performance.now();
  if(now<(this.nextTouchLine||0)&&zone!=='shy')return;
  this.nextTouchLine=now+3600+Math.random()*2200;
  parent.postMessage({type:document.body.classList.contains('shore')?'chaoxi-shore-touch':'chaoxi-touch',zone},location.origin);
 }
 touch(zone,x){
  const now=performance.now();
  if(this.motionBusy&&this.motionGroup==='Emotion'&&this.expressionHold?.turn!=null)
   this.stopAllActions({keepExpression:true});
  this.taps=this.taps.slice(-2).filter(t=>now-t<1350);
  this.taps.push(now);
  const shy=this.taps.length>=3;
  const prev=this.contact;
  if(shy)zone='shy';
  const side=shy&&prev?.zone==='shy'?prev.side:x<.5?-1:1;
  const reach=shy?1:.68+.32*clamp(Math.abs(x-.5)/(zone==='hair'?.26:zone==='shoulder'?.15:.085),0,1);
  // Retain spring velocity and blush even when the third tap lands
  // before the first recoil has peaked. Never restart a Cubism clip.
  this.contact={zone,side,reach,at:now,from:this.touchBlush||0};
  if(!matchMedia('(prefers-reduced-motion: reduce)').matches){
   this.kick(now,shy?.76:zone==='hair'?.46:zone==='shoulder'?.72:1.32,side,zone);
  }
  if(!shy||prev?.zone!=='shy')this.touchLine(zone);
 }
 applyContact(p,now,motion,reduced){
  this.touchBlush=0;
  const hit=this.contact;
  if(!hit)return;
  const {zone,side,reach,at,from}=hit,t=(now-at)/1000;
  const shy=zone==='shy',duration=shy?1.85:1.12;
  if(t>=duration){this.contact=null;return}
  const smooth=x=>{x=clamp(x,0,1);return x*x*(3-2*x)};
  const release=1-smooth((t/duration-.4)/.6);
  const pose=TOUCH_POSES[zone];
  this.touchBlush=(from+(pose.blush-from)*smooth(t/.22))*release;
  if(reduced||!motion)return;
  // Suppress ordinary cursor follow while looking away, then glance back.
  const a=release*Math.min(1,motion);
  const gaze=a*(shy?1-smooth((t-.72)/.56):1);
  const mix=(key,v,w=a)=>{p[key]+=(v-p[key])*w};
  mix('ParamEyeBallX',pose.eye*side*reach,gaze);
  mix('ParamEyeBallY',pose.down,gaze);
  mix('ParamAngleX',pose.turn*side*reach);
  mix('ParamAngleY',pose.nod);
  mix('ParamAngleZ',pose.tilt*side*reach);
  mix('ParamBodyAngleX',pose.body*side);
  mix('ParamBodyAngleZ',pose.roll*side);
  mix('ParamBodyAngleY',zone==='shoulder'?5:-1);
  p.ParamEyeLOpen*=1-pose.squint*a;
  p.ParamEyeROpen*=1-pose.squint*a;
  mix('ParamMouthForm',shy?-.22:.24);
  mix('EyeSmile',shy?.08:.34);
  if(shy)p[side>0?'ParamBrowLAngle':'ParamBrowRAngle']-=.36*a;
 }
 reactZone(e){
  const now=performance.now();
  if(now<this.reactUntil)return;
  const r=this.bounds||(this.bounds=this.host.getBoundingClientRect());
  const nx=(e.clientX-r.left)/Math.max(1,r.width);
  const ny=(e.clientY-r.top)/Math.max(1,r.height);
  const zone=this.bodyZone(...this.modelPoint(nx,ny,r));
  // 脸走悬停摸头；侧面空白不触发
  if(zone==='side')return;
  this.reactUntil=now+900;
  if(!this.windowGaze)this.trackPointer(
   (e.clientX-(r.left+r.width*.5))/Math.max(40,r.width*.32),
   ((r.top+r.height*.22)-e.clientY)/Math.max(36,r.height*.28));
  this.tapBoostUntil=now+1400;
  this.kick(now,.88);
  const run=()=>{
   try{this.onTouch?.('pat')}catch{}
   this.speakZone(zone,true);
   switch(zone){
    case 'chest':
     this.expressionHold={key:'＞＜',until:now+2800};
     this.setExpression('＞＜');
     void this.playMotion('Talk',1,{holdMs:2600});
     try{window.dispatchEvent(new CustomEvent('physio-lac',{detail:{action:'feel',note:'摸胸口'}}))}catch{}
     break;
    case 'waist':
     this.expressionHold={key:'屑屑眼',until:now+2800};
     this.setExpression('屑屑眼');
     void this.playMotion('Hand',4,{});
     break;
    case 'legs':
     this.expressionHold={key:'流冷汗',until:now+2200};
     this.setExpression('流冷汗');
     break;
    case 'feet':
     this.expressionHold={key:'脸红',until:now+2800};
     this.setExpression('脸红');
     break;
    case 'crotch':
     this.expressionHold={key:'脸红',until:now+2800};
     this.setExpression('脸红');
     break;
   }
  };
  if(typeof requestAnimationFrame==='function')requestAnimationFrame(run);
  else queueMicrotask(run);
 }
 kick(at,power,side=clamp(this.pointer.x*1.55,-1,1),zone){
  this.impulses.push({at,power,side,zone});
  if(this.impulses.length>8)this.impulses.shift();
 }
 attendChat(phase,x){
  if(phase!=='typing'&&phase!=='thinking'){this.chatLook=null;return}
  const typing=phase==='typing';
  const side=Number.isFinite(x)?clamp(x,-.36,.36):.31;
  this.chatLook={phase,start:performance.now(),x:typing?side:side*.32,
   y:typing?-.35:.035,tilt:Math.random()<.5?-1:1,next:1.4+Math.random()*3.6};
 }
 moveWindow(vx,vy){
  if(!Number.isFinite(vx)||!Number.isFinite(vy))return;
  const d=this.carry,now=performance.now();
  if(!vx&&!vy){d.until=Math.min(d.until,Math.max(now,d.until-65));return}
  // Screen pixels per second, opposite the direction of travel. Cap diagonals too.
  const scale=-1/Math.max(1450,Math.hypot(vx,vy));
  d.vx=vx*scale;d.vy=vy*scale;d.until=now+105;
 }
 advanceCarry(now,dt,enabled){
  const d=this.carry;
  if(!enabled||now-d.until>1000){d.x=d.y=d.until=0;return}
  // Split a long frame at release. A monotone envelope keeps the chain tips
  // from receiving a second impulse when the native move loop exits.
  const coast=clamp((now-d.until)/1000,0,dt);
  const follow=1-Math.exp(-12*(dt-coast)),decay=Math.exp(-7*coast);
  d.x=(d.x+(d.vx-d.x)*follow)*decay;
  d.y=(d.y+(d.vy-d.y)*follow)*decay;
 }
 secondaryMotion(core,now,gain){
  const trail=this.poseTrail;
  if(!gain){trail.length=this.impulses.length=0;return}
  while(this.impulses.length&&now-this.impulses[0].at>1550)this.impulses.shift();
  const wave=(delay,hz,damping,sideways,chain)=>{
   let sum=0;
   for(const hit of this.impulses){
    const t=(now-hit.at)/1000-delay;
    if(t<=0)continue;
    // A brushed strand moves farther than the torso. Direction travels
    // down the seven tail joints on a dodge, within the same recoil cap.
    const strand=hit.zone==='hair'&&chain?.includes('Hair');
    const flick=hit.zone==='shy'&&chain==='tail';
    const drive=strand?1.18:flick?1.12:hit.power;
    sum+=drive*(sideways||flick?hit.side:1)*Math.exp(-damping*t)*Math.sin(hz*t);
   }
   return clamp(sum,-1,1);
  };
  const add=(id,value)=>{
   if(!this.ids.has(id))return;
   const [lo,hi]=this.ranges[id];
   core.setParameterValueById(id,clamp(core.getParameterValueById(id)+value,lo,hi));
  };
  const strength=Math.min(1.15,gain*.68);
  add('ParamAngleY',-8*strength*wave(0,19,5.2,false));
  add('ParamAngleZ',-7.5*strength*wave(0,19,5.2,true));
  add('ParamBodyAngleY',-4*strength*wave(.075,14,4.8,false));
  add('ParamBodyAngleZ',-4.5*strength*wave(.075,14,4.8,true));

  // Sample the displayed pose by time, never by frame index. Cubism supplies
  // the baseline each frame, so offsets cannot accumulate across renders.
  const read=id=>this.ids.has(id)?core.getParameterValueById(id):0;
  const pose={at:now,x:read('ParamAngleX')/30,y:read('ParamAngleY')/30,
   bx:read('ParamBodyAngleX')/18,by:read('ParamBodyAngleY')/12,
   dx:this.carry.x,dy:this.carry.y};
  trail.push(pose);
  while(trail.length>2&&trail[1].at<now-400)trail.shift();
  const tail=clamp(this.outfit?.Clothes5,0,1);
  for(const [name,count,delay,step,scale] of LAYERS){
   if(name==='tail'&&!tail)continue;
   const lower=name==='tail'||name.startsWith('Skirt');
   let j=trail.length-1;
   for(let i=0;i<count;i++){
    const lag=delay+i*step,at=now-1000*lag;
    while(j>0&&trail[j-1].at>=at)j--;
    const a=trail[Math.max(0,j-1)],b=trail[j];
    const u=clamp((at-a.at)/(b.at-a.at||1),0,1);
    const amount=scale*strength*(.45+.85*i/(count-1));
    for(const axis of ['X','Y']){
     const id=name==='tail'?TAIL_IDS[i]:name+axis+(name==='Skirt'&&axis==='Y'&&!i?'':i+1);
     const k=(lower?'b':'')+axis.toLowerCase();
     const drag=a[k]+(b[k]-a[k])*u-pose[k];
     const swing=wave(lag,lower?13:18,lower?3.35:4.1,axis==='X'&&name!=='tail',name);
     const dx=a.dx+(b.dx-a.dx)*u,dy=a.dy+(b.dy-a.dy)*u;
     const carry=name==='tail' ? .38*dx-.24*dy : axis==='X' ? .44*dx : .38*dy;
     const offset=amount*clamp(drag+carry+(axis==='Y'?-.85:1)*swing,-1.3,1.3);
     if(name==='tail'){
      const [lo,hi]=this.ranges[id]||[-1,1];
      add(id,offset*tail*(hi-lo)*.5);
      break;
     }
     add(id,offset);
    }
   }
  }
 }
 tick(){
  const now=performance.now(),dt=this.last?Math.min(.08,(now-this.last)/1000):0;this.last=now;
  if(document.hidden)return;
  // Use real frame timestamps, not the capped simulation delta or duplicate ticks.
  const lastFrame=this.frames.at(-1);
  if(lastFrame!=null&&(now<lastFrame||now-lastFrame>1000))this.frames.length=0;
  if(!this.frames.length||now-lastFrame>=1)this.frames.push(now);
  while(this.frames.length>1&&now-this.frames[0]>2000)this.frames.shift();
  const state=this.getState(),motion=state.motion??1;this.time+=dt;
  const heatTarget=intimacyDrive(state.cavity)/100;
  this.heatMode=state.cavity?.mode||'';
  this.heat+=(heatTarget-this.heat)*Math.min(1,dt*1.6);
  const reduced=matchMedia('(prefers-reduced-motion: reduce)').matches;
  if(this.pet.active){
   const held=(now-this.pet.since)/1000;
   const close=.28+.34*clamp(held/3,0,1);
   this.pet.eyeClose+=(close-this.pet.eyeClose)*(1-Math.exp(-dt*7));
   this.pet.leanTarget=reduced?0:clamp((held-.35)/3.8,0,1);
  }
  const petting=this.pet.active||!!this.pet.resetAt||this.pet.lean>.01;

  // Soft reset after leave face ~1.2s
  if(this.pet.resetAt&&now>=this.pet.resetAt&&!this.pet.active){
   const decay=Math.exp(-dt*10);
   this.pet.angleX*=decay;this.pet.angleY*=decay;this.pet.angleZ*=decay;
   this.pet.eyeClose*=decay;
   if(Math.abs(this.pet.angleX)+Math.abs(this.pet.angleY)+this.pet.eyeClose<.05){
    this.pet.angleX=this.pet.angleY=this.pet.angleZ=0;
    this.pet.eyeClose=0;this.pet.resetAt=0;this.pet.region=null;
   }
  }
  // Integrate breathing speed so transitions never jump to a new phase.
  const leanSpeed=this.pet.leanTarget>this.pet.lean?(dt/.6):(dt/.8);
  this.pet.lean=clamp(this.pet.lean+(this.pet.leanTarget-this.pet.lean)*(1-Math.exp(-leanSpeed*3)),0,1);

  this.breathPhase+=dt*(1.15-.44*this.pet.lean);
  const drifting=this.idleLook && now<this.idleLook.until && !reduced && !this.speaking && !Number.isFinite(this.voiceLevel) &&
   now-(this.lastGazeAt??-Infinity)>1600 && !this.motionBusy && !state.physiology?.asleep;
  const age=now-(this.lastGazeAt??-Infinity);
  const attention=reduced?0:clamp(1-(age-950)/650,0,1);
  const driving=this.dancing||this.motionBusy||now<(this.busyUntil||0);
  const free=!reduced&&motion>0&&!petting&&!driving&&!this.contact&&!state.physiology?.asleep;
  this.advanceCarry(now,dt,free&&this.physicsEnabled&&this.physicsStrength>0);
  const chat=free&&!this.speaking&&!Number.isFinite(this.voiceLevel)&&
   (!this.pointerPhase||this.pointerPhase==='idle')&&!this.expressionHold&&this.chatLook;
  const listening=chat?.phase==='thinking';
  let tilt=0;
  if(chat){
   const t=(now-chat.start)/1000;
   if(listening)tilt=3.4+.45*Math.sin(t*1.8);
   else if(t>chat.next+2.6)chat.next=t+5+Math.random()*7;
   else if(t>chat.next)tilt=2.7*Math.sin(Math.PI*(t-chat.next)/2.6)**2;
   tilt*=chat.tilt;
  }
  const lookTarget=petting||state.physiology?.asleep?{x:0,y:0}:(attention>0&&this.windowGaze?null:chat)|| (drifting?this.idleLook:
   {x:this.pointer.x*attention,y:this.pointer.y*attention});
  if(reduced){
   this.eyeLook.x=this.eyeLook.y=this.look.x=this.look.y=0;
   for(const id of Object.keys(this.spring.values)){
    if(/^Param((Body)?Angle|EyeBall)/.test(id))this.spring.values[id]=this.spring.velocity[id]=0;
   }
  }
  // Feed the spring the midpoint of the exponential input, not the end
  // of a long frame (which otherwise advances the head too early at 15 FPS).
  const follow=this.physicsEnabled&&this.physicsStrength>0&&!reduced?14:7.4;
  const advanceGaze=()=>{
   for(const axis of ['x','y']){
    this.eyeLook[axis]+=(lookTarget[axis]-this.eyeLook[axis])*(1-Math.exp(-dt*14));
    this.look[axis]+=(lookTarget[axis]-this.look[axis])*(1-Math.exp(-dt*follow*.5));
   }
  };
  advanceGaze();

  const g=GAZE[this.gazeMode]||GAZE.natural;
  const p={
   ParamEyeBallX:this.eyeLook.x*(chat?1.05:1.16),
   ParamEyeBallY:this.eyeLook.y*1.1,
   ParamEyeLOpen:1,
   ParamEyeROpen:1,
  };
  // Procedural dance: always visibly sway (Cubism Dance curves alone look tiny on full-body).
  if(this.dancing&&this._danceProc){
   const beat=this._danceStyle==='beat';
   const t=this.time*(beat?3.4:2.15);
   const amp=beat?26:18;
   Object.assign(p,{
    ParamAngleX:Math.sin(t)*amp,
    ParamAngleY:Math.sin(t*.5)*6,
    ParamAngleZ:Math.cos(t)*amp*.7,
    ParamBodyAngleX:Math.sin(t)*amp*.7,
    ParamBodyAngleY:Math.sin(t*.5)*4,
    ParamBodyAngleZ:Math.cos(t)*8,
    ParamBreath:.5+Math.sin(t*2)*.35,
    ParamMouthForm:.35,
    EyeSmile:.4,
   });
  }else if(!driving){
   if(petting){
    const petMotion=reduced?0:motion*1.28;
    Object.assign(p,{
     ParamAngleX:this.pet.angleX*petMotion,
     ParamAngleY:this.pet.angleY*petMotion,
     ParamAngleZ:this.pet.angleZ*petMotion,
     ParamBodyAngleX:this.pet.angleX*.15*petMotion,
     ParamBodyAngleY:this.pet.angleY*.1*petMotion,
     ParamBodyAngleZ:this.pet.angleZ*.2*petMotion,
     ParamMouthOpenY:this.speaking?this.mouth:0,
     ParamMouthForm:.25,
     ParamBreath:.5+Math.sin(this.breathPhase)*(reduced?.05:.16),
     EyeSmile:.55,MouthSmile_L:.35,MouthSmile_R:.35,
     ParamEyeLOpen:1-this.pet.eyeClose*.98,
     ParamEyeROpen:1-this.pet.eyeClose*.98,
    });
   }else{
    Object.assign(p,{
     ParamAngleX:this.look.x*g.headX*motion,
     ParamAngleY:(this.look.y*g.headY-2.2*this.carry.y)*motion,
     ParamAngleZ:(-this.look.x*g.z+tilt-2.4*this.carry.x)*motion,
     ParamBodyAngleX:this.look.x*g.bodyX*motion,
     ParamBodyAngleY:(this.look.y*g.bodyY-1.15*this.carry.y)*motion,
     ParamBodyAngleZ:(-this.look.x*3.8+tilt*.32-1.7*this.carry.x)*motion,
     ParamMouthOpenY:this.speaking?this.mouth:0,
     ParamMouthForm:0,
     ParamBreath:.5+Math.sin(this.breathPhase)*(reduced?.05:.16),
     EyeSmile:0,MouthSmile_L:0,MouthSmile_R:0,
    });
   }
  }else if(this.speaking){
   p.ParamMouthOpenY=this.mouth;
  }
  advanceGaze();
  if(this.ids.has('LeanInput')){
   const leaning=this.expressionHold?.key==='前倾'&&now<this.expressionHold.until;
   p.LeanInput=leaning?(this.ranges.LeanInput?.[0]||-1):-7*this.pet.lean*motion;
  }
  if(this.outfit&&this.outfitLocked!==false){
   // Smooth outfit/size/shoes toward target (~0.3s).
   if(this._outfitTarget&&this._outfitFadeUntil&&now<this._outfitFadeUntil){
    const k=Math.min(1,dt/.12);
    for(const id of ['Clothes1','Clothes2','Clothes3','Clothes4','Clothes5']){
     if(this._outfitTarget[id]==null)continue;
     const cur=this.outfit[id]??0;
     this.outfit[id]=cur+(this._outfitTarget[id]-cur)*k;
    }
   }else if(this._outfitTarget){
    Object.assign(this.outfit,this._outfitTarget);this._outfitTarget=null;
   }
   p.Clothes1=this.outfit.Clothes1;p.Clothes2=this.outfit.Clothes2;
   if(this.outfit.Clothes3!=null)p.Clothes3=this.outfit.Clothes3;
   if(this.outfit.Clothes4!=null)p.Clothes4=this.outfit.Clothes4;
   if(this.outfit.Clothes5!=null)p.Clothes5=this.outfit.Clothes5;
  }
  // Hold default hand pose when not playing a Hand/Tap motion; ease back so the arm doesn't snap.
  if(this._handHold&&!(this.motionBusy&&!this.dancing)){
   if(!this._handCur)this._handCur={...this._handHold};
   const fading=!!(this._handFadeUntil&&now<this._handFadeUntil);
   const k=fading?Math.min(1,dt/.26):1;
   for(const id of Object.keys(this._handHold)){
    const target=this._handHold[id]??0;
    const cur=this._handCur[id]??target;
    this._handCur[id]=cur+(target-cur)*k;
   }
   if(!fading)this._handFadeUntil=0;
   Object.assign(p,this._handCur);
  }
  if(this.ids.has('NoseNeer'))p.NoseNeer=0;

  if(!reduced&&motion>0&&!(petting&&this.pet.eyeClose>.5)&&!(this.dancing&&this._danceProc)){
   this.blinkAt-=dt*(listening ? .81 : 1);
   if(this.blinkAt<0){this.blink+=dt;if(this.blink>.18){this.blink=0;this.blinkAt=2.2+Math.random()*3.2}}
   const close=this.blink?Math.pow(Math.sin(Math.PI*this.blink/.18),2):0;
   if(!petting){p.ParamEyeLOpen=1-close;p.ParamEyeROpen=1-close}
   if(this.speaking)this.mouth+=(Math.random()*.5+.2-this.mouth)*(1-Math.exp(-dt*17));
  }

  if(this.expressionHold?.until<=now)this.expressionHold=null;
  const hold=this.expressionHold?.key;
  const manual=state.expression&&Date.now()<state.expression.until?state.expression.key:null;
  const automatic=state.autoReaction===false||state.physiology?.asleep?null:autoExpression(state);
  if(automatic!==this.suppressedAuto)this.suppressedAuto=null;
  const fallback=!driving&&automatic!==this.suppressedAuto?automatic:null;
  const expression=hold||manual||fallback||'neutral';
  // Gentle chat expressions use face parameters. Keep the large Cubism effects separate.
  const file=this.onChatStage && ['smile','angry','troubled'].includes(expression) ? 'neutral' : expression;
  if(file!==this.expression && !(file==='neutral'&&!this.expression))this.setExpression(file==='neutral'?null:file,false);

  p.ParamBrowLY=p.ParamBrowRY=p.ParamBrowLAngle=p.ParamBrowRAngle=0;
  if(!driving&&!petting){
   if(expression==='爱心眼'||expression==='smile'||now<(this.tapBoostUntil||0)){p.EyeSmile=.9;p.MouthSmile_L=.55;p.MouthSmile_R=.55;p.ParamMouthForm=.35}
   if(expression==='＞＜'||expression==='troubled'){p.ParamBrowLY=.45;p.ParamBrowRY=.45;p.ParamMouthForm=-.25}
   if(expression==='黑脸'||expression==='angry'){p.ParamBrowLAngle=-.55;p.ParamBrowRAngle=-.55;p.ParamMouthForm=-.4}
   if(expression==='脸红'||expression==='blush'){p.EyeSmile=.35;p.MouthSmile_L=.25;p.MouthSmile_R=.25}
  }

  if(this.onChatStage && this.habit && !driving && !petting && !reduced && !state.physiology?.asleep &&
     !this.speaking && !Number.isFinite(this.voiceLevel) && !hold && !this._handHold?.Movement1 && !this._handHold?.Movement2 && !this._handHold?.Movement3)
    posture(this.habit,p,now,Math.min(1,motion));
  if(this.onChatStage&&!driving&&!petting&&!reduced&&!state.physiology?.asleep&&!hold&&motion>0){
   const sway=Math.sin(this.time*1.29);
   p.ParamBodyAngleZ=(p.ParamBodyAngleZ||0)+1.15*sway;
   p.ParamAngleZ=(p.ParamAngleZ||0)-.92*sway;
   if(this.physicsEnabled)p.FrontHairZ=(p.FrontHairZ||0)+
    (.045*Math.sin(this.time*2.7)+.23*(this.eyeLook.x-this.look.x))*this.physicsStrength/50;
  }
  const heat=this.heat||0;
  if(heat>.02&&!this.dancing)try{
   const beat=Math.sin(this.time*Math.PI*2*(0.9+heat*1.8));
   const shiver=Math.sin(this.time*27)*2.2*heat;
   p.ParamBodyAngleY=(p.ParamBodyAngleY||0)+beat*10*heat;
   p.ParamAngleY=(p.ParamAngleY||0)-beat*6.5*heat;
   p.ParamAngleZ=(p.ParamAngleZ||0)+shiver;
   p.ParamBodyAngleZ=(p.ParamBodyAngleZ||0)+Math.sin(this.time*2.1)*2.2*heat;
   p.ParamBreath=.5+Math.sin(this.time*(1.1+heat*3.4))*(.1+heat*.28);
   p.ParamEyeLOpen=Math.min(p.ParamEyeLOpen??1,.55+heat*.1);
   p.ParamEyeROpen=Math.min(p.ParamEyeROpen??1,.55+heat*.1);
   p.ParamMouthOpenY=Math.max(p.ParamMouthOpenY||0,.16+heat*.42+Math.abs(beat)*.16*heat);
   if(this.ids.has('ParamLegClose'))p.ParamLegClose=heat*.9;
   const mode=this.heatMode||'';
   if(mode==='anal'){p.ParamBodyAngleX=(p.ParamBodyAngleX||0)+beat*4*heat;p.ParamAngleY=(p.ParamAngleY||0)-2*heat}
   if(mode==='oral'){p.ParamAngleY=(p.ParamAngleY||0)-6*heat;p.ParamMouthOpenY=Math.max(p.ParamMouthOpenY||0,.3+heat*.35)}
   if(mode==='ride'){p.ParamBodyAngleY=(p.ParamBodyAngleY||0)+beat*7*heat}
   if(mode==='doggy'){p.ParamAngleY=(p.ParamAngleY||0)+5*heat;if(this.ids.has('ParamCrouch'))p.ParamCrouch=heat*.5}
   if(this.ids.has('ParamHipShift'))p.ParamHipShift=beat*3*heat;
  }catch(e){console.warn('heat overlay',e)}
  if(driving||state.physiology?.asleep){
   this.contact=null;this.touchBlush=0;
  }else this.applyContact(p,now,motion,reduced);
  if(state.physiology?.asleep&&!driving&&!this.speaking) {
   p.ParamEyeLOpen=p.ParamEyeROpen=0;
   p.ParamEyeBallX=p.ParamEyeBallY=0;
  }
  // Settle the procedural face even while a clip owns the rendered pose.
  if(driving&&!this._danceProc){
   for(const id of ['EyeSmile','MouthSmile_L','MouthSmile_R','ParamMouthForm','ParamMouthOpenY'])
    if(!(id in p))p[id]=0;
  }
  const voiced=Number.isFinite(this.voiceLevel);
  // Follow syllables quickly, then release the jaw over the last few frames.
  // The slower envelope drives a small nod on accents, never a looping gesture.
  const level=voiced?clamp(this.voiceLevel,0,1):0;
  this.speechOpen+=(level-this.speechOpen)*(1-Math.exp(-dt*(level>this.speechOpen?40:19)));
  this.speechWeight+=(level-this.speechWeight)*(1-Math.exp(-dt*8));
  const lipSync=voiced||(!this.speaking&&this.speechOpen>.003);
  if(lipSync)p.ParamMouthOpenY=this.speechOpen;
  if(free&&this.speechWeight>.003&&(!this.pointerPhase||this.pointerPhase==='idle')){
   const accent=this.speechOpen-this.speechWeight;
   p.ParamAngleY=(p.ParamAngleY||0)-(2.7*this.speechWeight+2.1*accent)*motion;
   p.ParamAngleZ=(p.ParamAngleZ||0)+1.35*this.speechWeight*motion;
  }
  const elastic=this.physicsEnabled&&!reduced&&!state.physiology?.asleep&&!this.dancing&&motion>0?
   clamp(this.physicsStrength/50,0,2):0;
  const values=this.spring.step(p,dt,driving?0:elastic),c=this.model.internalModel.coreModel;
  // Outfit unlocked during Outfit motions — do not stomp Clothes*.
  const stickyIds=new Set(['NoseNeer','LeanInput']);
  if(this.outfitLocked!==false){
   for(const id of ['Clothes1','Clothes2','Clothes3','Clothes4','Clothes5'])stickyIds.add(id);
  }
  // Keep the clip's body pose and hold timer while allowing live eye contact.
  if(this.windowGaze&&attention>0&&!this.dancing&&!petting&&!state.physiology?.asleep){
   stickyIds.add('ParamEyeBallX');
   stickyIds.add('ParamEyeBallY');
  }
  if(this.speaking||lipSync)stickyIds.add('ParamMouthOpenY');
  if(lipSync){values.ParamMouthOpenY=this.speechOpen;this.spring.velocity.ParamMouthOpenY=0;}
  // Keep default hand pose sticky except while a Hand/Tap clip is playing.
  const holdingHands=!!(this._handHold&&!(this.motionBusy&&!this.dancing));
  if(holdingHands){
   for(const id of Object.keys(this._handHold))stickyIds.add(id);
  }
  const danceWrite=this.dancing&&this._danceProc;
  for(const id of Object.keys(p)){
   if(!this.ids.has(id))continue;
   const [min,max]=this.ranges[id]||[-1,1];
   if(danceWrite){
    if(!stickyIds.has(id)&&!/^Param(Angle|BodyAngle|Breath|Mouth|Eye)/.test(id)&&!['EyeSmile','MouthSmile_L','MouthSmile_R'].includes(id))continue;
   }else if(driving&&!stickyIds.has(id))continue;
   else if(petting&&!stickyIds.has(id)&&!/^Param(Angle|BodyAngle|Eye|Breath)/.test(id)&&!['EyeSmile','MouthSmile_L','MouthSmile_R','MouthSmile','ParamMouthForm','ParamBrowLY','ParamBrowRY','ParamBrowLAngle','ParamBrowRAngle'].includes(id))continue;
   c.setParameterValueById(id,clamp(values[id],min,max));
  }
  // Resume from the clip's actual pose instead of the last pre-clip spring.
  if(driving&&!danceWrite){
   for(const id of ['ParamAngleX','ParamAngleY','ParamAngleZ','ParamBodyAngleX','ParamBodyAngleY','ParamBodyAngleZ',
    'ParamEyeBallX','ParamEyeBallY','ParamEyeLOpen','ParamEyeROpen','ParamMouthForm','EyeSmile','MouthSmile_L','MouthSmile_R']){
    if(!this.ids.has(id))continue;
    values[id]=c.getParameterValueById(id);
    this.spring.velocity[id]=0;
   }
  }
  this.secondaryMotion(c,now,elastic*Math.min(1,motion));
  this.blendFace(c,now,reduced,!hold&&!manual&&!state.physiology?.asleep);
  this.poseInput=null;
  if(elastic&&!driving){
   this.poseInput={};
   for(const id of ['ParamBreath','LeanInput']){
    if(this.ids.has(id))this.poseInput[id]=c.getParameterValueById(id);
   }
   for(const axis of 'XYZ'){
    this.poseInput['Angle'+axis]=c.getParameterValueById('ParamAngle'+axis);
    this.poseInput['Position'+axis]=c.getParameterValueById('ParamBodyAngle'+axis);
   }
  }
  for(const part of ['Part10','Part46']){try{c.setPartOpacityById?.(part,0)}catch{}}
 }
 diagnostics(){
  const sx=this.model?.scale?.x,sy=this.model?.scale?.y;
  return {
   ready:this.ready,count:this.ids.size,
   averageFPS:this.frames.length>1&&this.frames.at(-1)-this.frames[0]>=500&&performance.now()-this.frames.at(-1)<1000
    ?Math.round(1000*(this.frames.length-1)/(this.frames.at(-1)-this.frames[0])):0,
   expression:this.expression,faceWeights:{...this.faceWeights},dancing:this.dancing,speaking:this.speaking,
   look:{...this.look},belly:this.belly,baseScale:this.baseScale,scaleX:sx,scaleY:sy,
   gaze:this.gazeMode,physics:{enabled:this.physicsEnabled,strength:this.physicsStrength,wind:this.physicsWind},
   pet:{active:this.pet.active,region:this.pet.region,lean:this.pet.lean},
  };
 }
}
