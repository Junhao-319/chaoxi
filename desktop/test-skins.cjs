'use strict';
// Node harness for the production wardrobe, Avatar and Pixi Live2D binding loop.
// The WebGL device and DOM are test doubles. Pillow checks the actual decoded pixels.
const fs=require('node:fs'),path=require('node:path'),vm=require('node:vm'),assert=require('node:assert/strict');
const web=path.join(__dirname,'../web'),read=file=>fs.readFileSync(path.join(web,file),'utf8');
const manifest=JSON.parse(read('outfit-manifest.json'));
const PIXI=global.PIXI={
 utils:{EventEmitter:require('node:events')},Container:class{},Transform:class{},Point:class{},Rectangle:class{},
 Matrix:class{copyFrom(){return this}append(){return this}},
 Texture:{from:canvas=>texture(canvas.layers.join('+'))}
};
function texture(name){
 return {valid:true,baseTexture:{resource:{source:name},realWidth:name.includes('01')?1024:2048,realHeight:2048,_glTextures:{}},destroy(){this.valid=false}};
}
const sdk=new Function('require','__dirname',read('stage-assets/original/vendor/live2dcubismcore.min.js')+'\nreturn Live2DCubismCore')(require,__dirname);
const context={PIXI,Live2DCubismCore:sdk,window:{Live2DCubismCore:sdk,PIXI},console,performance,setTimeout,clearTimeout,WebGLRenderingContext:{}};
vm.runInNewContext(read('stage-assets/original/vendor/live2d.min.js'),context);
global.Image=class{
 width=2048;height=2048;
 async decode(){assert.equal(fs.readFileSync(path.resolve(web,'stage-assets',this.src)).toString('ascii',8,12),'WEBP')}
};
global.document={createElement:()=>({layers:[],getContext(){return {drawImage:img=>this.layers.push(img.src||img)}}})};
async function test(){
 const {Avatar}=await import('../web/stage-assets/avatar.mjs');
 const a=new Avatar({getBoundingClientRect:()=>({})},()=>({}));
 const originals=Array.from({length:5},(_,i)=>texture('texture_0'+i));
 const bound=[],noop=()=>{},reset={reset:noop};
 const device={plugins:{},batch:reset,geometry:reset,shader:reset,state:reset,gl:{pixelStorei:noop},CONTEXT_UID:1,
  texture:{...reset,bind:b=>b._glTextures[1]={texture:b.resource.source}},textureGC:{count:0},framebuffer:{viewport:{}},globalUniforms:{uniforms:{}}};
 const model=a.model={textures:originals,registerInteraction:noop,internalModel:{updateWebGLContext:noop,bindTexture:(i,t)=>bound[i]=t,updateTransform:noop,draw:noop}};
 a.ready=true;a.app={ticker:{started:true}};
 const render=()=>PIXI.live2d.Live2DModel.prototype._render.call(model,device);
 const src=read('tide-ui.js'),store=new Map(),ui=vm.runInNewContext('(()=>{'+src.slice(src.indexOf('  function read('),src.indexOf('  let homeTimer'))+
 src.slice(src.indexOf('  let savedSkin'),src.indexOf('  function fittingRoom'))+
 'return {curated,trySkin,wearSkin,cancelFitting,recentLooks,rememberLook}})()',
 {avatar:()=>a,localStorage:{getItem:k=>store.get(k),setItem:(k,v)=>store.set(k,v)}});
 const old={id:'xyw-outfit-37'},raw={outfits:Array.from({length:50},(_,i)=>({id:i})),history:[{outfit_id:old.id}]};
 const {wardrobe,current}=ui.curated(raw,old,manifest,true);
 assert.equal(wardrobe.outfits.length,7);assert.equal(current.name,'经典日常');
 const settle=()=>new Promise(r=>setImmediate(r));
 for(const {id,name} of wardrobe.outfits){
  assert(fs.statSync(path.join(web,'outfits',manifest.outfits[id].portrait3x4)).size>10000);
  ui.trySkin(id);await settle();render();
  assert.equal(a.model,model);
  for(let i=0;i<5;i++){
   const base='texture_0'+i;
   assert.equal(bound[i],manifest.outfits[id].textures.includes(i)?base+'+../outfits/skins/'+id+'/'+base+'.webp':base);
  }
  console.log(name,bound[1]);
 }
 ui.cancelFitting();await settle();render();assert.deepEqual(model.textures,originals);
 ui.trySkin('xyw-outfit-01');ui.wearSkin('xyw-outfit-02');ui.rememberLook('xyw-outfit-02');
 await settle();render();assert.equal(a.skinId,'xyw-outfit-02');
 assert.equal(ui.recentLooks(raw).length,1);assert.equal(ui.recentLooks(raw)[0].name,'春樱微风');
 ui.trySkin('xyw-outfit-04');ui.cancelFitting();await settle();assert.equal(a.skinId,'xyw-outfit-02');
 ui.wearSkin(current.id);await settle();render();assert.deepEqual(model.textures,originals);
}
test().catch(e=>{console.error(e);process.exitCode=1});
