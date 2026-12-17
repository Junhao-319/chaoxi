// Breaking water in screen space. Only shade a narrow strip around the front.
// Both gameplay and the foam sample the same moving waterline.
const clamp=x=>Math.max(0,Math.min(1,x));
let texture;
function makeFoam(){
  if(texture)return texture;
  let seed=717;
  const random=()=>((seed=Math.imul(seed,1664525)+1013904223>>>0)/4294967296);
  const grid=Float32Array.from({length:256*256},random);
  function noise(x,y){
    const i=Math.floor(x),j=Math.floor(y),a=x-i,b=y-j;
    const l=(j&255)<<8,h=((j+1)&255)<<8,m=i&255,n=(i+1)&255;
    return (grid[l+m]*(1-a)+grid[l+n]*a)*(1-b)+(grid[h+m]*(1-a)+grid[h+n]*a)*b;
  }
  texture=new Float32Array(512*256);
  for(let y=0;y<256;y++)for(let x=0;x<512;x++){
    const u=x+noise(x/19,y/9)*14,v=y+noise(y/13,x/26)*9;
    texture[(y<<9)+x]=.4*noise(u/28,v/13)+.26*noise(u/10,v/6)+
      .2*noise(u/4,v/3)+.14*random();
  }
  return texture;
}
export function front(u,level,t){
  return level+.015*Math.sin(14*u+t*1.1)+.009*Math.cos(27*u-t*1.9)+
    .004*Math.sin(68*u+t*2.1)+.002*Math.cos(157*u-3*t);
}
export function breaker(){
  const tile=document.createElement('canvas'),g=tile.getContext('2d');
  const foam=makeFoam();
  function sample(x,y){
    const i=Math.floor(x),j=Math.floor(y),a=x-i,b=y-j;
    const l=(j&255)<<9,h=((j+1)&255)<<9,m=i&511,n=(i+1)&511;
    return (foam[l+m]*(1-a)+foam[l+n]*a)*(1-b)+(foam[h+m]*(1-a)+foam[h+n]*a)*b;
  }
  let pixels;
  return function draw(ctx,width,height,level,t,energy=1,openSea=false){
    if(!(width>0&&height>0))return;
    const w=Math.min(1152,Math.ceil(width)),h=Math.min(768,Math.max(32,Math.round(height*w/width*.24)));
    if(!pixels||tile.width!==w||tile.height!==h){
      tile.width=w;tile.height=h;pixels=g.createImageData(w,h);
    }
    const data=pixels.data;
    data.fill(0);
    const {light,air}=document.documentElement.dataset;
    const contrast=air==='rain'?.72:air==='snow'||air==='cloud'?.84:1;
    const tint=light==='night'?[151,181,205]:light==='sunset'?[238,211,186]:[238,248,240];
    const shift=t*11,roll=t*23;
    const y0=level-.17;
    for(let x=0;x<w;x++){
      const u=x/w,peak=(front(u,level,t)-y0)/.24*h;
      const crest=.5+.5*Math.sin(22*u+t*.93+Math.sin(17*u-1.6*t));
      const band=h*(.16+.24*crest);
      const edge=sample(x+shift,roll);
      const top=peak+(edge-.5)*h*.085;
      const shade=energy*(openSea?clamp((u-.12)*8):1);
      if(!shade)continue;
      for(let y=Math.max(0,Math.floor(top-band*1.35));y<Math.min(h,top+h*.09);y++){
        const depth=(top-y)/band;
        const a=sample(x+shift,y-top+roll);
        const b=sample(1.73*x-shift,(y-top)*1.6-roll);
        const turbulence=.61*a+.39*b;
        const d=depth+(turbulence-.5)*.33;
        const i=(y*w+x)*4;
        // Thin shadow on the face, scalloped lace behind the leading lip.
        if(d<-.025){
          const alpha=clamp(1+d*7);
          data[i]=7;data[i+1]=42;data[i+2]=58;data[i+3]=alpha*86*shade;
        }else{
          const lip=clamp(1-Math.abs(d-.035)*8);
          const lace=clamp(1-Math.abs(a-b)*9)*clamp((a-.36)*5);
          const white=clamp((turbulence-.49)*6.8+lip*.79+lace*.52-d*.52);
          const fall=clamp(1-d);
          data[i]=32+(tint[0]-32)*white;data[i+1]=119+(tint[1]-119)*white;
          data[i+2]=139+(tint[2]-139)*white;
          data[i+3]=shade*contrast*fall*(10+white*163+28*lip)*(.74+.26*crest);
        }
      }
    }
    g.putImageData(pixels,0,0);
    ctx.drawImage(tile,0,y0*height,width,height*.24);
  };
}
