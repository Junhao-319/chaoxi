/* Coordinates are metres in the floor plan. Door coordinates mark the first jamb. */
'use strict';
const roomGrids=new WeakMap();
function roomRoute(plan,from,to){
  const scale=plan.expansion||1,step=.1*scale,clearance=.32*scale;
  const width=230,height=160;
  const size=width*height;
  const point=i=>[(i%width+.5)*step-4*scale,(Math.floor(i/width)+.5)*step-6*scale];
  let grid=roomGrids.get(plan);
  if(!grid){
    const rooms=[...plan.rooms.filter(r=>r.id!=='hall'),{rect:[-4,-6,23,6].map(v=>v*scale)}];
    const obstacles=plan.furniture.filter(f=>f.t!=='rug'&&Array.isArray(f.r)).concat(plan.obstacles||[]);
    const open=new Uint8Array(size);
    const doorAt=(dir,wall,v)=>plan.doors.some(d=>{
      if(d.dir!==dir)return false;
      const [fixed,start]=dir==='h'?[d.y,d.x]:[d.x,d.y];
      return Math.abs(fixed-wall)<.001&&v>start+clearance&&v<start+d.w-clearance;
    });
    for(let i=0;i<size;i++){
      const [x,z]=point(i);
      const room=rooms.find(({rect:[a,b,w,h]})=>x>=a&&z>=b&&x<a+w&&z<b+h);
      if(!room)continue;
      const [a,b,w,h]=room.rect;
      if((x-a<clearance&&!doorAt('v',a,z))||(a+w-x<clearance&&!doorAt('v',a+w,z))||
        (z-b<clearance&&!doorAt('h',b,x))||(b+h-z<clearance&&!doorAt('h',b+h,x)))continue;
      if(obstacles.some(({r:[u,v,w,h]})=>x>u-clearance&&x<u+w+clearance&&z>v-clearance&&z<v+h+clearance))continue;
      open[i]=1;
    }
    grid=open;roomGrids.set(plan,grid);
  }
  function near([x,z]){
    let best=-1,distance=.75**2;
    for(let i=0;i<size;i++){
      if(!grid[i])continue;
      const dx=(i%width+.5)*step-4*scale-x,dz=(Math.floor(i/width)+.5)*step-6*scale-z;
      const d=dx*dx+dz*dz;
      if(d<distance){best=i;distance=d;}
    }
    return best;
  }
  const start=near(from),goal=near(to);
  if(start<0||goal<0)return null;
  const prev=new Int32Array(size).fill(-1),queue=new Int32Array(size);
  let head=0,tail=0;
  queue[tail++]=start;prev[start]=start;
  const dirs=[-1,1,width,-width,width+1,width-1,1-width,-width-1];
  while(head<tail&&prev[goal]<0){
    const i=queue[head++];
    for(const dir of dirs){
      const j=i+dir;
      if(!grid[j]||prev[j]!==-1||Math.abs(j%width-i%width)>1)continue;
      const diff=j%width-i%width;
      if(diff&&Math.abs(dir)>1&&(!grid[i+diff]||!grid[j-diff]))continue;
      prev[j]=i;queue[tail++]=j;
    }
  }
  if(prev[goal]===-1)return null;
  const route=[point(goal)];
  let last=0;
  for(let j=goal;j!==start;j=prev[j]){
    const dir=j-prev[j];
    if(last&&dir!==last)route.push(point(j));
    last=dir;
  }
  route.push(point(start),from);
  // Cut redundant grid turns only when the full swept path remains clear.
  function clear(a,b){
    const n=Math.ceil(Math.hypot(a[0]-b[0],a[1]-b[1])/(step*.24));
    for(let k=0;k<=n;k++){
      const f=n?k/n:0;
      const x=Math.floor((a[0]+(b[0]-a[0])*f+4*scale)/step);
      const z=Math.floor((a[1]+(b[1]-a[1])*f+6*scale)/step);
      if(!grid[z*width+x])return false;
    }
    return true;
  }
  const nodes=route.reverse(),kept=[from];
  for(let i=0;i<nodes.length-1;){
    let next=nodes.length-1;
    while(next>i+1&&!clear(nodes[i],nodes[next]))next--;
    kept.push(nodes[next]);i=next;
  }
  const path=[from];
  const approach=(a,b)=>{
    const length=Math.hypot(a[0]-b[0],a[1]-b[1]);
    const f=Math.min(.38,.37/(length||1));
    return a.map((v,j)=>v+(b[j]-v)*f);
  };
  for(let i=1;i<kept.length-1;i++){
    const b=kept[i],a=approach(b,kept[i-1]),c=approach(b,kept[i+1]);
    const arc=[a];
    for(let k=1;k<=6;k++){
      const t=k/6;
      arc.push(a.map((v,j)=>v*(1-t)**2+2*(1-t)*t*b[j]+c[j]*t*t));
    }
    if(arc.every((p,j)=>!j||clear(arc[j-1],p)))path.push(...arc);
    else path.push(b);
  }
  path.push(kept.at(-1));return path;
}

// A short ease in/out in distance space keeps polling, camera, 2D, 3D and
// interrupted routes on the same clock without stopping at each grid point.
const pathLengths=new WeakMap();
function roomPosition(route,t0,speed,t){
  if(!route?.length)return [0,0];
  if(route.length<2||!speed||t<=t0)return route[0].slice();
  let run=pathLengths.get(route);
  if(!run){
    run=[0];
    for(let i=1;i<route.length;i++){
      const [x,z]=route[i-1];
      run.push(run[i-1]+Math.hypot(route[i][0]-x,route[i][1]-z));
    }
    pathLengths.set(route,run);
  }
  const duration=run.at(-1)/speed,u=t-t0;
  if(u>=duration)return route.at(-1).slice();
  const ramp=Math.min(.265,duration*.3),cruise=run.at(-1)/(duration-ramp);
  const dist=u<ramp?cruise*u*u/(2*ramp):duration-u<ramp?
    run.at(-1)-cruise*(duration-u)**2/(2*ramp):cruise*(u-ramp/2);
  let i=1;
  while(i<run.length-1&&run[i]<=dist)i++;
  const f=(dist-run[i-1])/(run[i]-run[i-1]||1);
  return route[i-1].map((v,j)=>v+(route[i][j]-v)*f);
}
function roomFacing(h,t,projectX,previous){
  if(!h?.end||t>=h.end)return previous;
  const x=at=>projectX(...roomPosition(h.route,h.route_at,h.speed,at));
  const delta=x(t+.13)-x(t-.052);
  return Math.abs(delta)<.55?previous:delta>0?'right':'left';
}

// Continuous eye-level movement. A step is shorter than the collision margin
// even after a slow frame. The entry opens into the navigable garden strip.
function roomWalker(plan){
  const margin=.225,scale=plan.expansion||1;
  const zones=plan.rooms.filter(r=>r.id!=='hall').concat({id:'garden',name:'花园',rect:[-2.8*scale,-5*scale,18*scale,5*scale]});
  const solids=plan.furniture.filter(o=>o.t!=='rug'&&Array.isArray(o.r)).concat(plan.obstacles||[]);
  const inside=(room,x,z)=>{
    const [a,b,w,d]=room.rect;
    return x>=a&&z>=b&&x<=a+w&&z<=b+d;
  };
  const door=(dir,wall,u)=>plan.doors.some(d=>{
    const h=dir==='h',start=h?d.x:d.y;
    return d.dir===dir&&Math.abs(wall-(h?d.y:d.x))<.001&&u>start+margin&&u<start+d.w-margin;
  });
  function at(x,z){
    const room=zones.find(r=>inside(r,x,z));
    if(!room)return null;
    const [a,b,w,d]=room.rect;
    if((x<a+margin&&!door('v',a,z))||(x>a+w-margin&&!door('v',a+w,z))||
       (z<b+margin&&!door('h',b,x))||(z>b+d-margin&&!door('h',b+d,x)))return null;
    if(solids.some(({r:[u,v,width,depth]})=>{
      const dx=Math.max(u-x,0,x-u-width),dz=Math.max(v-z,0,z-v-depth);
      return dx*dx+dz*dz<margin*margin;
    }))return null;
    return room;
  }
  function step(pos,dx,dz){
    const n=Math.max(1,Math.ceil(Math.hypot(dx,dz)/.045));
    dx/=n;dz/=n;
    for(let i=0;i<n;i++){
      if(at(pos.x+dx,pos.z))pos.x+=dx;
      if(at(pos.x,pos.z+dz))pos.z+=dz;
    }
    return at(pos.x,pos.z);
  }
  return {at,step};
}
