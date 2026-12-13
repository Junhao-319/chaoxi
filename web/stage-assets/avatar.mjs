import {posture} from './presence.mjs';
import {Springs,clamp} from './engine.mjs';
import {EXPRESSIONS,autoExpression} from './expressions.mjs';
import {speakLine,pickPetLine,PET_LINES,TAP_LINES} from './voice.mjs';
import {intimacyDrive} from './intimacy.mjs';

const GAZE={
 natural:{headX:23,headY:18,bodyX:10,bodyY:4,z:10},
 head:{headX:28,headY:18,bodyX:4.5,bodyY:3,z:12},
 full:{headX:14.6,headY:16,bodyX:30,bodyY:10,z:8},
};

const OUTFIT_OPTIONS = {
 '放出尾巴': {tail:true}, '尾巴开关': {tail:false},
 '胸口衣服': {chest:true}, '换回胸口衣服': {chest:false},
 '全部还原': {chest:false,tail:false}
};
const UNAVAILABLE_EXPRESSIONS = new Set([
 'neutral','smile','angry','troubled','blush','大号','中号','小号','默认体型',
 '体型1','体型2','裙子切换','脱鞋','穿鞋'
]);
const outfitName = name => name.replace(/^换装-/,'');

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
  this.spring=new Springs();this.look={x:0,y:0};this.eyeLook={x:0,y:0};this.pointer={x:0,y:0};
  this.frames=[];this.time=0;this.blinkAt=2.4;this.blink=0;this.ready=false;
  this.ids=new Set();this.ranges={};this.bounds=host.getBoundingClientRect();
  this.expression=null;this.busyUntil=0;this.dancing=false;this.reactUntil=0;
  this.speaking=false;this.mouth=0;this.outfitApplied=false;
  this.motionBusy=false;this.videoEl=null;this.outfitLocked=true;
  this.belly=0;this.baseScale=1;this.heat=0;
  this.gazeMode='natural';
  this.physicsEnabled=true;
  this.physicsStrength=50;
  this.physicsWind=0;
  this._physics=null;
  this.pet={
   active:false,region:null,since:0,lastMove:0,lastPos:null,lastWince:0,lastSpeak:0,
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
  try{model.internalModel.on('afterMotionUpdate',sticky)}catch{}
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
  document.addEventListener('visibilitychange',()=>{this.last=0;if(document.hidden)app.stop();else app.start()});
  try{if(app.ticker)app.ticker.maxFPS=40}catch{}
  model.update(16);
  performance.mark('live2d-render-start');
  app.render();
  performance.mark('live2d-first-frame');
  app.view.classList.add('live2d-ready');
  app.view.style.opacity='1';
  this.ready=true;
  stage?.classList.remove('loading');
  if(!document.hidden)app.start();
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
   clearTimeout(hoverTimer);hoverTimer=0;hoverEvent=null;
   if(this.pointerPhase==='hover'){this.pointerPhase='idle';this.endPetSoon()}
  };
  const settle=()=>{
   stopHover();
   clearTimeout(holdTimer);
   press=null;
   this.pointerPhase='idle';
   this.endPetSoon();
  };
  this.releaseStagePointer=settle;
  const gaze=(e,r)=>{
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
    if(this.pointerPhase==='hold'){
     if(onFace)this.handlePetMove(e,r,true);
     else this.endPetSoon();
    }
    return;
   }
   if(e.pointerType!=='mouse'||e.buttons||!onFace||performance.now()<hoverAfter){
    stopHover();return;
   }
   if(this.pointerPhase==='hover'){this.handlePetMove(e,r,true);return}
   hoverEvent=e;
   if(!hoverTimer)hoverTimer=setTimeout(()=>{
    hoverTimer=0;
    if(!press&&hoverEvent&&!this.dancing&&hit(hoverEvent,refreshBounds())){
     this.pointerPhase='hover';
     this.handlePetMove(hoverEvent,refreshBounds(),true);
    }
   },180);
  },{passive:true});
  stage.addEventListener('pointerleave',()=>{
   this.pointer={x:0,y:0};
   stopHover();
   if(!press)this.endPetSoon();
  });
  window.addEventListener('blur',()=>{this.pointer={x:0,y:0};settle()});
  stage.addEventListener('pointerdown',e=>{
   if(e.button!==0||press||this.dancing)return;
   e.preventDefault();
   stopHover();
   try{stage.setPointerCapture?.(e.pointerId)}catch{}
   press={id:e.pointerId,x:e.clientX,y:e.clientY,t:performance.now(),latest:e};
   this.pointerPhase='press';
   gaze(e,refreshBounds());
   if(hit(e,refreshBounds()))holdTimer=setTimeout(()=>{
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
   if(hit(e,refreshBounds())){
    if(document.body.classList.contains('shore')) parent.postMessage({type:'chaoxi-shore-touch'},location.origin);
    this.reactFaceTap(e);
    this.endPetSoon();
   }else this.reactZone(e);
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
 /** Face hit-test — full-body canvas, head sits in upper band. */
 faceHit(nx,ny){
  if(nx<.22||nx>.78||ny<.02||ny>.30)return null;
  const localY=(ny-.02)/(.30-.02);
  const localX=(nx-.22)/(.78-.22);
  if(localY<.30)return 'forehead';
  if(localY>.70)return 'chin';
  return localX<.5?'cheekL':'cheekR';
 }
 /** Body tap zones for 7-region reactions (desk-pet layout). */
 bodyZone(nx,ny){
  if(ny<.30&&nx>.22&&nx<.78){
   if(ny<.12)return 'forehead';
   return 'cheek';
  }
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
  const region=this.faceHit(nx,ny);
  const now=performance.now();
  const pos={x:e.clientX,y:e.clientY};
  if(!region){
   if(this.pet.active)this.endPetSoon();
   this.pet.lastPos=pos;
   return;
  }
  const last=this.pet.lastPos;
  const moved=last?Math.hypot(pos.x-last.x,pos.y-last.y):0;
  this.pet.lastPos=pos;
  // 悬停滑过脸即摸头（无需点击）；按下脸也立刻开始
  if(!this.pet.active){
   if(!holding&&moved<0.8)return;
   this.pet.active=true;
   this.pet.since=now;
   this.pet.lastWince=0;
   this.pet.resetAt=0;
   this.setExpression('脸红');
   this.expressionHold={key:'脸红',until:now+1e12};
   this.maybePetSpeak(true);
  }else if(now-this.pet.since>3800&&now-(this.pet.lastSpeak||0)>3800){
   this.pet.lastSpeak=now;
   this.maybePetSpeak(true);
  }
  this.pet.region=region;
  this.pet.lastMove=now;
  this.pet.resetAt=0;
  // 360° follow: pointer offset inside face → head angles (snappy).
  const faceCx=.5,faceCy=.16;
  const fx=clamp((nx-faceCx)/.26,-1,1);
  const fy=clamp((faceCy-ny)/.12,-1,1);
  let ax=fx*30,ay=fy*24,az=-fx*20;
  if(region==='cheekL'){az=Math.max(az,18);ax=Math.min(ax,-8)}
  if(region==='cheekR'){az=Math.min(az,-18);ax=Math.max(ax,8)}
  if(region==='forehead')ay=Math.min(ay,-16)-Math.abs(fy)*10;
  if(region==='chin')ay=Math.max(ay,14)+Math.abs(fy)*8;
  const follow=.62;
  this.pet.angleX+=(ax-this.pet.angleX)*follow;
  this.pet.angleY+=(ay-this.pet.angleY)*follow;
  this.pet.angleZ+=(az-this.pet.angleZ)*follow;
  this.pet.eyeClose+=(1-this.pet.eyeClose)*.28;
  if(now-this.pet.since>5000)this.pet.leanTarget=1;
  if(now-this.pet.lastWince>1800&&Math.random()<.3){
   this.pet.lastWince=now;
   this.setExpression('＞＜');
   this.expressionHold={key:'＞＜',until:now+900};
   setTimeout(()=>{
    if(!this.pet.active)return;
    this.setExpression('脸红');
    this.expressionHold={key:'脸红',until:performance.now()+1e12};
   },700);
  }
 }
 endPetSoon(){
  if(!this.pet.active&&!(this.pet.lean>0.01))return;
  if(!this.pet.resetAt)this.pet.resetAt=performance.now()+140;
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
  if(!width||!height||(width===this._fitW&&height===this._fitH))return;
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
 maybePetSpeak(force=false){
  if(!force&&Math.random()>.30)return;
  const text=pickPetLine(PET_LINES,{force});
  if(!text)return;
  this.showBubble(text);
  this.speaking=true;this.mouth=.3;
  speakLine(text,{
   emotion:1,tier:'mild',style:'shy',
   onBoundary:()=>{this.mouth=.45+Math.random()*.35},
   onEnd:()=>{this.speaking=false;this.mouth=0},
  });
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
 setExpression(name){
  if(!this.model)return;
  const manager=this.model.internalModel.motionManager.expressionManager;
  if(!name||name==='neutral'){
   if(manager){
    manager.reserveExpressionIndex=-1;
    manager.resetExpression();
   }
   this.expression=null;return true;
  }
  const file=EXPRESSIONS[name]?.file||name;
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
 async previewExpression(name, holdMs=4200){
  if(!this.ready||UNAVAILABLE_EXPRESSIONS.has(name))return false;
  this.releaseStagePointer?.();
  this.stopAllActions();
  const options=OUTFIT_OPTIONS[name];
  if(name==='尾巴开关'){this.setOutfit({tail:(this.outfit?.Clothes5||0)<.5});return true}
  if(options){this.setOutfit(options);return true}
  if(name==='竖食指开'||name==='竖食指关'){
   return this.playMotion('Hand',name==='竖食指开'?4:5,{replace:true});
  }
  this.expressionHold={key:name,until:performance.now()+holdMs};
  const accepted=await this.setExpression(name);
  if(!accepted&&this.expressionHold?.key===name)this.expressionHold=null;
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
 /** 脸点击：摸头动作一次；日常摸头靠悬停，不靠连点 */
 reactFaceTap(e){
  const now=performance.now();
  if(now<this.reactUntil)return;
  this.reactUntil=now+900;
  if(!this.pet.active){
   const r=this.bounds||(this.bounds=this.host.getBoundingClientRect());
   this.handlePetMove(e,r,true);
  }
  this.expressionHold={key:'脸红',until:now+1e12};
  this.setExpression('脸红');
  void this.playMotion('Tap',0,{holdMs:2400});
  const r=this.bounds||this.host.getBoundingClientRect();
  const nx=(e.clientX-r.left)/Math.max(1,r.width);
  const ny=(e.clientY-r.top)/Math.max(1,r.height);
  this.speakZone(this.bodyZone(nx,ny)==='forehead'?'forehead':'cheek',true);
 }
 reactZone(e){
  const now=performance.now();
  if(now<this.reactUntil)return;
  const r=this.bounds||(this.bounds=this.host.getBoundingClientRect());
  const nx=(e.clientX-r.left)/Math.max(1,r.width);
  const ny=(e.clientY-r.top)/Math.max(1,r.height);
  const zone=this.bodyZone(nx,ny);
  // 脸走悬停摸头；侧面空白不触发
  if(zone==='forehead'||zone==='cheek'||zone==='side')return;
  this.reactUntil=now+900;
  this.pointer.x=clamp((e.clientX-(r.left+r.width*.5))/Math.max(40,r.width*.32),-1,1);
  this.pointer.y=clamp(((r.top+r.height*.22)-e.clientY)/Math.max(36,r.height*.28),-1,1);
  this.look.x=this.pointer.x;this.eyeLook.x=this.pointer.x;
  this.look.y=this.pointer.y;this.eyeLook.y=this.pointer.y;
  this.tapBoostUntil=now+1400;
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
 tick(){
  const now=performance.now(),dt=this.last?Math.min(.05,(now-this.last)/1000):0;this.last=now;
  if(document.hidden)return;
  this.frames.push(dt);if(this.frames.length>240)this.frames.shift();
  const state=this.getState(),motion=state.motion??1;this.time+=dt;
  const heatTarget=intimacyDrive(state.cavity)/100;
  this.heatMode=state.cavity?.mode||'';
  this.heat+=(heatTarget-this.heat)*Math.min(1,dt*1.6);
  const reduced=matchMedia('(prefers-reduced-motion: reduce)').matches;
  const petting=this.pet.active||(this.pet.resetAt&&now<this.pet.resetAt)||this.pet.lean>.01;

  // Soft reset after leave face ~1.2s
  if(this.pet.resetAt&&now>=this.pet.resetAt&&!this.pet.active){
   this.pet.angleX*=.85;this.pet.angleY*=.85;this.pet.angleZ*=.85;
   this.pet.eyeClose*=.85;
   if(Math.abs(this.pet.angleX)+Math.abs(this.pet.angleY)+this.pet.eyeClose<.05){
    this.pet.angleX=this.pet.angleY=this.pet.angleZ=0;
    this.pet.eyeClose=0;this.pet.resetAt=0;this.pet.region=null;
    if(this.expressionHold?.until>1e11)this.expressionHold=null;
   }
  }
  // Lean eases in after 5s, out ~0.8s
  const leanSpeed=this.pet.leanTarget>this.pet.lean?(dt/.6):(dt/.8);
  this.pet.lean=clamp(this.pet.lean+(this.pet.leanTarget-this.pet.lean)*Math.min(1,leanSpeed*3),0,1);

  const drifting=this.idleLook && now<this.idleLook.until && !reduced &&
   !this.pointer.x && !this.pointer.y && !this.motionBusy && !state.physiology?.asleep;
  const lookTarget=petting?{x:0,y:0}:drifting?this.idleLook:this.pointer;
  this.eyeLook.x+=(lookTarget.x-this.eyeLook.x)*(1-Math.exp(-dt*28));
  this.eyeLook.y+=(lookTarget.y-this.eyeLook.y)*(1-Math.exp(-dt*28));
  this.look.x+=(lookTarget.x-this.look.x)*(1-Math.exp(-dt*12));
  this.look.y+=(lookTarget.y-this.look.y)*(1-Math.exp(-dt*12));

  const driving=this.dancing||this.motionBusy||now<(this.busyUntil||0);
  const g=GAZE[this.gazeMode]||GAZE.natural;
  const p={
   ParamEyeBallX:this.eyeLook.x*1.05,
   ParamEyeBallY:this.eyeLook.y*.95,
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
    Object.assign(p,{
     ParamAngleX:this.pet.angleX*motion,
     ParamAngleY:this.pet.angleY*motion,
     ParamAngleZ:this.pet.angleZ*motion,
     ParamBodyAngleX:this.pet.angleX*.15*motion,
     ParamBodyAngleY:this.pet.angleY*.1*motion,
     ParamBodyAngleZ:this.pet.angleZ*.2*motion,
     ParamMouthOpenY:this.speaking?this.mouth:0,
     ParamMouthForm:.25,
     ParamBreath:.5+Math.sin(this.time*1.15)*.1,
     EyeSmile:.55,MouthSmile_L:.35,MouthSmile_R:.35,
     ParamEyeLOpen:1-this.pet.eyeClose*.98,
     ParamEyeROpen:1-this.pet.eyeClose*.98,
    });
   }else{
    Object.assign(p,{
     ParamAngleX:this.look.x*g.headX*motion,
     ParamAngleY:this.look.y*g.headY*motion,
     ParamAngleZ:-this.look.x*g.z*motion,
     ParamBodyAngleX:this.look.x*g.bodyX*motion,
     ParamBodyAngleY:this.look.y*g.bodyY*motion,
     ParamBodyAngleZ:0,
     ParamMouthOpenY:this.speaking?this.mouth:0,
     ParamMouthForm:0,
     ParamBreath:.5+Math.sin(this.time*1.15)*.1,
     EyeSmile:0,MouthSmile_L:0,MouthSmile_R:0,
    });
   }
  }else if(this.speaking){
   p.ParamMouthOpenY=this.mouth;
  }
  if(this.ids.has('LeanInput')){
   const leaning=this.expressionHold?.key==='前倾'&&now<this.expressionHold.until;
   p.LeanInput=leaning?(this.ranges.LeanInput?.[0]||-1):this.pet.lean;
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
   this.blinkAt-=dt;
   if(this.blinkAt<0){this.blink+=dt;if(this.blink>.18){this.blink=0;this.blinkAt=2.2+Math.random()*3.2}}
   const close=this.blink?Math.pow(Math.sin(Math.PI*this.blink/.18),2):0;
   if(!petting){p.ParamEyeLOpen=1-close;p.ParamEyeROpen=1-close}
   if(this.speaking)this.mouth+=(Math.random()*.5+.2-this.mouth)*.25;
  }

  const hold=this.expressionHold&&now<this.expressionHold.until?this.expressionHold.key:null;
  const manual=state.expression&&Date.now()<state.expression.until?state.expression.key:null;
  const expression=hold||manual||autoExpression(state)||'neutral';
  // Gentle chat expressions use face parameters. Keep the large Cubism effects separate.
  const file=this.onChatStage && ['smile','angry','troubled'].includes(expression) ? 'neutral' : expression;
  if(file!==this.expression && !(file==='neutral'&&!this.expression))this.setExpression(file==='neutral'?null:file);

  if(!driving&&!petting){
   if(expression==='爱心眼'||expression==='smile'||now<(this.tapBoostUntil||0)){p.EyeSmile=.9;p.MouthSmile_L=.55;p.MouthSmile_R=.55;p.ParamMouthForm=.35}
   if(expression==='＞＜'||expression==='troubled'){p.ParamBrowLY=.45;p.ParamBrowRY=.45;p.ParamMouthForm=-.25}
   if(expression==='黑脸'||expression==='angry'){p.ParamBrowLAngle=-.55;p.ParamBrowRAngle=-.55;p.ParamMouthForm=-.4}
   if(expression==='脸红'||expression==='blush'){p.EyeSmile=.35;p.MouthSmile_L=.25;p.MouthSmile_R=.25}
  }

  if(this.onChatStage && this.habit && !driving && !petting && !reduced && !state.physiology?.asleep &&
     !Number.isFinite(this.voiceLevel) && !hold && !this._handHold?.Movement1 && !this._handHold?.Movement2 && !this._handHold?.Movement3)
    posture(this.habit,p,now,Math.min(1,motion));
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
  if(state.physiology?.asleep&&!driving&&!this.speaking) {
   p.ParamEyeLOpen=p.ParamEyeROpen=0;
   p.ParamEyeBallX=p.ParamEyeBallY=0;
  }
  const voiced=Number.isFinite(this.voiceLevel);
  if(voiced)p.ParamMouthOpenY=this.voiceLevel;
  const values=this.spring.step(p,dt),c=this.model.internalModel.coreModel;
  // Outfit unlocked during Outfit motions — do not stomp Clothes*.
  const stickyIds=new Set(['NoseNeer','LeanInput']);
  if(this.outfitLocked!==false){
   for(const id of ['Clothes1','Clothes2','Clothes3','Clothes4','Clothes5'])stickyIds.add(id);
  }
  if(this.speaking||voiced)stickyIds.add('ParamMouthOpenY');
  if(voiced) values.ParamMouthOpenY=this.voiceLevel;
  // Keep default hand pose sticky except while a Hand/Tap clip is playing.
  const holdingHands=!!(this._handHold&&!(this.motionBusy&&!this.dancing));
  if(holdingHands){
   for(const id of Object.keys(this._handHold))stickyIds.add(id);
  }
  const danceWrite=this.dancing&&this._danceProc;
  for(const id of Object.keys(values)){
   if(!this.ids.has(id))continue;
   const [min,max]=this.ranges[id]||[-1,1];
   if(danceWrite){
    if(!stickyIds.has(id)&&!/^Param(Angle|BodyAngle|Breath|Mouth|Eye)/.test(id)&&!['EyeSmile','MouthSmile_L','MouthSmile_R'].includes(id))continue;
   }else if(driving&&!stickyIds.has(id))continue;
   else if(petting&&!stickyIds.has(id)&&!/^Param(Angle|BodyAngle|Eye|Breath)/.test(id)&&!['EyeSmile','MouthSmile_L','MouthSmile_R','MouthSmile','ParamMouthForm','ParamBrowLY','ParamBrowRY','ParamBrowLAngle','ParamBrowRAngle'].includes(id))continue;
   c.setParameterValueById(id,clamp(values[id],min,max));
  }
  for(const part of ['Part10','Part46']){try{c.setPartOpacityById?.(part,0)}catch{}}
 }
 diagnostics(){
  const sx=this.model?.scale?.x,sy=this.model?.scale?.y;
  return {
   ready:this.ready,count:this.ids.size,
   averageFPS:this.frames.length?Math.round(1/(this.frames.reduce((a,b)=>a+b,0)/this.frames.length)):0,
   expression:this.expression,dancing:this.dancing,speaking:this.speaking,
   look:{...this.look},belly:this.belly,baseScale:this.baseScale,scaleX:sx,scaleY:sy,
   gaze:this.gazeMode,physics:{enabled:this.physicsEnabled,strength:this.physicsStrength,wind:this.physicsWind},
   pet:{active:this.pet.active,region:this.pet.region,lean:this.pet.lean},
  };
 }
}
