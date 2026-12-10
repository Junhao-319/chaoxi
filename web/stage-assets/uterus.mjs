const outline = 'M255 61 C218 60 186 70 181 91 C175 110 189 143 208 165 C223 183 237 199 237 213 C236 230 241 239 253 241 C266 241 273 229 273 213 C273 197 287 184 302 165 C321 141 335 111 329 90 C322 70 293 61 255 61 Z';
const cavity = 'M199 102 C215 105 233 98 255 97 C277 98 295 105 311 102 C291 115 276 137 269 155 C262 175 259 191 257 211 Q255 216 253 211 C251 191 248 175 241 155 C234 137 219 115 199 102 Z';
const tubes = [
 'M185 92 C157 80 150 64 124 64 C92 64 71 83 74 102 C75 111 80 116 86 121',
 'M325 92 C353 80 360 64 386 64 C418 64 439 83 436 102 C435 111 430 116 424 121',
];
const regions = {
 body:{name:'子宫肌层',detail:'平滑肌组成的外壁，包围子宫腔。',point:[283,148],label:[396,169]},
 lining:{name:'子宫内膜',detail:'覆盖子宫腔内表面，随周期增厚、分泌或脱落。',point:[222,113],label:[114,31]},
 cervix:{name:'宫颈',detail:'位于子宫下端，宫颈管连通子宫腔与下方通道。',point:[261,220],label:[354,230]},
 ovary:{name:'卵巢',detail:'两侧各有一枚，卵泡在卵巢内发育，黄体在排卵后形成。',point:[112,126],label:[75,183]},
 tube:{name:'输卵管',detail:'从子宫上缘向两侧延伸，伞端靠近卵巢。',point:[386,65],label:[441,30]},
};
const folds = [
 'M91 113 Q88 119 84 122 M95 114 Q92 121 87 127 M99 115 Q99 120 94 124',
 'M419 113 Q412 119 415 123 M415 112 Q408 115 408 120 M423 115 Q422 122 426 125'
];

export function mountUterus(canvas,buttons,note) {
 const ctx=canvas.getContext('2d');
 if(!ctx)return ()=>{};
 const paths=[new Path2D(outline),new Path2D(cavity)];
 const tubePaths=tubes.map(value=>new Path2D(value));
 const fimbriae=folds.map(value=>new Path2D(value));
 let model,selected='lining',lastKey='';
 function draw(){
  if(!model||!canvas.clientWidth)return;
  const {stage,day,bleedDays,ovulation,level}=model;
  const width=canvas.clientWidth;
  const ratio=Math.min(window.devicePixelRatio||1,2);
  const key=[stage,day,bleedDays,ovulation,level,width,selected,ratio].join('|');
  if(key===lastKey)return;
  lastKey=key;
  canvas.width=Math.round(width*ratio);
  canvas.height=Math.round(width*.55*ratio);
  ctx.setTransform(canvas.width/510,0,0,canvas.height/280,0,0);
  const backdrop=ctx.createRadialGradient(255,130,4,255,130,240);
  backdrop.addColorStop(0,'#3a282b');backdrop.addColorStop(.52,'#252328');backdrop.addColorStop(1,'#111b24');
  ctx.fillStyle=backdrop;ctx.fillRect(0,0,510,280);
  ctx.lineCap='round';ctx.lineJoin='round';
  function stroke(path,color,width){
   ctx.strokeStyle=color;ctx.lineWidth=width;ctx.stroke(path);
  }
  ctx.save();
  ctx.strokeStyle='#d1a59620';ctx.lineWidth=.7;ctx.setLineDash([1,5]);
  for(const radius of [78,106,134]) {
   ctx.beginPath();ctx.ellipse(255,138,radius,radius*.81,0,0,Math.PI*2);ctx.stroke();
  }
  ctx.restore();
  const tubal=ctx.createLinearGradient(255,64,255,129);
  tubal.addColorStop(0,'#edb1a0');tubal.addColorStop(.43,'#c37973');tubal.addColorStop(1,'#89505b');
  for(const tube of tubePaths){
   stroke(tube,'#643b48',13);
   stroke(tube,selected==='tube'?'#f8caad':tubal,10);
   stroke(tube,'#f9c2a786',2.2);
  }
  for (const fold of fimbriae) stroke(fold,selected==='tube'?'#f8caad':'#c88581',3.4);
  for(const x of [105,405]){
   ctx.beginPath();ctx.ellipse(x,132,21,13,x<255?-.33:.33,0,Math.PI*2);
   const ovary=ctx.createRadialGradient(x-8,126,2,x,134,24);
   ovary.addColorStop(0,'#efb294');ovary.addColorStop(.63,'#be7c72');ovary.addColorStop(1,'#7a4758');
   ctx.fillStyle=ovary;ctx.fill();
   ctx.strokeStyle=selected==='ovary'?'#ffd6ad':'#c68f87';ctx.lineWidth=1.3;ctx.stroke();
   for(const [dx,dy,r] of [[-11,1,2.4],[-4,4,3],[6,-5,2.8],[11,2,2]]){
    ctx.beginPath();ctx.arc(x+dx,132+dy,r,0,Math.PI*2);
    ctx.fillStyle='#6c3e4e80';ctx.fill();
    ctx.strokeStyle='#ffdbc067';ctx.lineWidth=.7;ctx.stroke();
   }
   if(stage==='卵泡期'||(stage==='排卵期'&&x<255)){
    ctx.beginPath();ctx.arc(x,130,stage==='排卵期'?5:3,0,Math.PI*2);
    ctx.fillStyle='#ffe0aa';ctx.fill();
   }
  }
  const wall=ctx.createRadialGradient(253,79,8,255,156,110);
  wall.addColorStop(0,'#e2a695');wall.addColorStop(.42,'#b97673');wall.addColorStop(.77,'#874d57');wall.addColorStop(1,'#52323f');
  ctx.fillStyle=wall;ctx.fill(paths[0]);
  ctx.save();ctx.clip(paths[0]);
  for(let row=0;row<17;row++){
   const y=67+row*10;
   ctx.beginPath();
   ctx.moveTo(173,y+13);
   ctx.bezierCurveTo(211,y-20,239,y-14,255,y-8);
   ctx.bezierCurveTo(282,y-18,308,y-12,338,y+12);
   ctx.lineWidth=row%3===0?1.4:.75;ctx.strokeStyle=row%2===0?'#ffd5b938':'#542d403a';ctx.stroke();
  }
  ctx.restore();
  stroke(paths[0],selected==='body'?'#ffd5b1':'#d7a79c',1.45);
  const thickness=stage==='经期'?Math.max(3,9-(day-1)*6/Math.max(1,bleedDays-1))
   :stage==='卵泡期'?4+4*(day-bleedDays)/Math.max(1,ovulation-bleedDays)
   :stage==='怀孕'?12:stage==='产后恢复'?5:stage==='经前期'?9:10;
  ctx.fillStyle='#311e2a';ctx.fill(paths[1]);
  if(level>0){
   const surface=204-107*level;
   ctx.save();ctx.clip(paths[1]);
   const fluid=ctx.createLinearGradient(0,surface,0,213);
   fluid.addColorStop(0,'#fffdf5');fluid.addColorStop(.34,'#f8f7ef');fluid.addColorStop(1,'#dcded8');
   ctx.fillStyle=fluid;
   ctx.beginPath();ctx.moveTo(194,surface);ctx.quadraticCurveTo(254,surface+4,318,surface);
   ctx.lineTo(318,216);ctx.lineTo(194,216);ctx.closePath();ctx.fill();
   ctx.strokeStyle='#fffefa';ctx.lineWidth=1.7;
   ctx.beginPath();ctx.moveTo(194,surface);ctx.quadraticCurveTo(254,surface+4,318,surface);ctx.stroke();
   ctx.restore();
  }
  stroke(paths[1],'#633949',thickness+2.7);
  stroke(paths[1],selected==='lining'?'#f6d29e':'#e1a28c',thickness*.69);
  stroke(paths[1],'#fff0c651',1.15);
  const canal=new Path2D('M255 207 Q254 220 255 231');
  stroke(canal,selected==='cervix'?'#ffe0a8':'#f1a2a8',4);
  for(const [id,region] of Object.entries(regions)){
   const [x,y]=region.point,[lx,ly]=region.label;
   ctx.beginPath();ctx.moveTo(x,y);ctx.lineTo(lx+(lx<x?26:-26),ly);
   ctx.lineWidth=1;ctx.strokeStyle=id===selected?'#f2d29d':'#c7a59e99';ctx.stroke();
   ctx.beginPath();ctx.arc(x,y,id===selected?3.2:2.4,0,Math.PI*2);
   ctx.fillStyle=id===selected?'#f9dab0':'#e5c6be';ctx.fill();
   ctx.font='600 15px "Microsoft YaHei UI",sans-serif';ctx.textAlign='center';ctx.textBaseline='middle';
   ctx.fillText(region.name,lx,ly);
  }
  canvas.dataset.phase=stage;
  canvas.dataset.level=String(Math.round(level*100));
 }
 for(const button of buttons)button.addEventListener('click',()=>{
  selected=button.dataset.anatomy;
  for(const item of buttons)item.setAttribute('aria-pressed',String(item===button));
  note.textContent=regions[selected].detail;
  draw();
 });
 const observer=new ResizeObserver(draw);
 observer.observe(canvas);
 return next=>{model=next;draw()};
}
