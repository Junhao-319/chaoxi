'use strict';
const fs=require('node:fs');
const path=require('node:path');
const root=path.join(__dirname,'../web/stage-assets');
const source=fs.readFileSync(path.join(root,'original/vendor/live2dcubismcore.min.js'),'utf8');
const sdk=new Function('require','__dirname',source+'\nreturn Live2DCubismCore')(require,root);
const bytes=fs.readFileSync(path.join(root,'model/deepseek/大肥鱼.moc3'));
async function run(){
 for(let attempt=0;attempt<200;attempt++){
  try{if(sdk.Version.csmGetVersion())break}catch{}
  await new Promise(resolve=>setTimeout(resolve,10));
 }
const moc=sdk.Moc.fromArrayBuffer(bytes.buffer.slice(bytes.byteOffset,bytes.byteOffset+bytes.byteLength));
const m=sdk.Model.fromMoc(moc),p=m.parameters,d=m.drawables;
for(const [k,v] of Object.entries({Clothes1:1,Clothes2:0,Clothes3:0,Clothes4:1,Clothes5:0,NoseNeer:0}))p.values[p.ids.indexOf(k)]=v;
for(const part of ['Part10','Part46'])m.parts.opacities[m.parts.ids.indexOf(part)]=0;
m.update();

fs.writeFileSync(process.argv[2],JSON.stringify(d.ids.map((id,i)=>({id,i,t:d.textureIndices[i],a:d.opacities[i],z:d.renderOrders[i],f:d.constantFlags[i],mask:[...d.masks[i]],xy:[...d.vertexPositions[i]],uv:[...d.vertexUvs[i]],tri:[...d.indices[i]]}))));
}run()
