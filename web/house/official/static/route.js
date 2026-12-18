/* Coordinates are metres in the floor plan. Door coordinates mark the first jamb. */
'use strict';
/* Model origins in local garden metres. The plan scales X/Z once, including clearances. */
window.courtyardProps=[
 {key:'garden_bench',x:2.04,z:-4.98,h:.92,yaw:0,w:1.08,d:.46},
 {key:'fire_pit',x:3.86,z:-4.62,h:.42,yaw:0,w:1.14,d:1.14},
 {key:'outdoor_set',x:10.33,z:-3.85,h:.90,yaw:Math.PI/2,w:1.61,d:.70},
 {key:'picnic_table',x:15.95,z:-2.22,h:.82,yaw:.15,w:1.88,d:2.34},
 {key:'planter_box',x:3.52,z:-.82,h:.48,yaw:0,w:1.06,d:.55},
 {key:'lantern',x:.82,z:-4.97,h:.44,yaw:.2,w:.20,d:.20},
 {key:'cat_statue',x:7.18,z:-.9,h:.42,yaw:-.35,w:.21,d:.33}
];

// Local metres. Render batches have no role in movement or pathfinding.
window.gardenBed={key:'raised_bed',x:12.8,z:-3.35,w:1.80,d:1.02};
window.gardenTrees=[[2.4,-3.5,.92,true],[18,-4,1.29,false]];
window.gardenPosts=[[1.2,-2.45],[4.2,-1.35],[7.3,-1.45],[10.4,-2.35],[13.2,-1.55]];
// Stucco inner faces. The path ends on the first slab beyond the gate.
window.gardenBounds=[-4.66,-6.26,24.32,19.72];
window.gardenGate=[4.61,6.59,-6.9];
function inGarden(x,z,scale,margin=0){
  const [a,b,w]=window.gardenBounds,[left,right,end]=window.gardenGate;
  const u=x/scale,v=z/scale,m=margin/scale;
  if(u>-m&&u<15+m&&v> -m&&v<10+m){
    if(v>=0||!margin)return false;
    // Only the entry may approach the north wall within the body radius.
    if(u<0||u>15)return false;
  }
  const dz=Math.abs(v-4.6),dx=Math.abs(u-17.4);
  if(dx<1.8&&dz<.54){
    if(dz>.465-m)return false;
  }else if((dx/1.55)**2+(dz/2.45)**2<1)return false;
  return v<=13.46-m&&x>=a*scale+margin&&x<=(a+w)*scale-margin&&
    (z>=b*scale+margin||(x>=left*scale+margin&&x<=right*scale-margin&&z>=end*scale+margin));
}
window.gardenSolids=[
  ...window.courtyardProps,window.gardenBed,
  ...[[-3,2],[-3.4,9],[17.8,1],[1,13],[16,13],[13.6,13],[17.8,9],[6.4,13]].map(([x,z])=>({x,z,w:.32,d:.32})),
  ...[-1,1].flatMap(i=>[-1,1].map(j=>({x:-2.55+i*1.08,z:6.3+j*1.08,w:.28,d:.28}))),
  ...window.gardenTrees.map(([x,z,s])=>({x:x+.06*s,z,w:.49*s,d:.42*s})),
  ...window.gardenPosts.map(([x,z])=>({x,z,w:.24,d:.24})),
  {x:-2.8,z:-4.1,w:1.44,d:1.44},
  {x:-.4,z:-3.21,w:1.94,d:.68},
  ...[-1.803,1.003].map(x=>({x,z:-3.21,w:.26,d:1.14})),
  ...[6.85,9.15].map(x=>({x,z:-3.4,w:.42,d:.42})),
  ...[4.72,6.48].map(x=>({x,z:-2.15,w:.2,d:.2})),
  {x:15.6,z:-4.8,w:.32,d:.32},
  {x:15.6,z:-5.78,w:2.08,d:.12},
  ...[14.62,16.58].map(x=>({x,z:-3.82,w:.12,d:.12}))
];

const roomGrids=new WeakMap();
function roomRoute(plan,from,to){
  const scale=plan.expansion||1,step=.1*scale;
  const [a,b,w,depth]=window.gardenBounds;
  const west=Math.floor(a),north=Math.floor(window.gardenGate[2]);
  const width=Math.ceil((a+w-west)*10),height=Math.ceil((b+depth-north)*10);
  const size=width*height;
  const point=i=>[(i%width+.5)*step+west*scale,(Math.floor(i/width)+.5)*step+north*scale];
  let grid=roomGrids.get(plan);
  const walker=roomWalker(plan);
  if(!grid){
    const open=new Uint8Array(size);
    for(let i=0;i<size;i++)if(walker.at(...point(i)))open[i]=1;
    grid=open;roomGrids.set(plan,grid);
  }
  function near([x,z]){
    let best=-1,distance=.75**2;
    for(let i=0;i<size;i++){
      if(!grid[i])continue;
      const dx=(i%width+.5)*step+west*scale-x,dz=(Math.floor(i/width)+.5)*step+north*scale-z;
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
      if(!walker.at(a[0]+(b[0]-a[0])*f,a[1]+(b[1]-a[1])*f))return false;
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
  const scale=plan.expansion||1,margin=.2*scale;
  const zones=plan.rooms.filter(r=>r.id!=='hall').concat({id:'garden',name:'花园',rect:window.gardenBounds.map(v=>v*scale)});
  const solids=plan.furniture.filter(o=>o.t!=='rug'&&Array.isArray(o.r)).concat(plan.obstacles||[]);
  const inside=(room,x,z)=>{
    if(room.id==='garden')return inGarden(x,z,scale,margin);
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
    if(room.id==='garden'&&z<0&&z> -margin&&x>=0&&x<=15*scale&&!door('h',0,x))return null;
    if((x<a+margin&&!door('v',a,z))||(x>a+w-margin&&!door('v',a+w,z))||
       (room.id!=='garden'&&z<b+margin&&!door('h',b,x))||(z>b+d-margin&&!door('h',b+d,x)))return null;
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
  // Follow cameras can start inside a bed or chair while the actor is seated.
  // Keep the camera in the same room, independently of the actor's coordinates.
  function viewpoint(x,z){
    if(at(x,z))return [x,z];
    const zone=zones.find(r=>inside(r,x,z));
    if(!zone)return null;
    const [a,b,w,d]=zone.rect;
    let best=null,dist=Infinity;
    for(let u=a+margin;u<a+w;u+=.1)for(let v=b+margin;v<b+d;v+=.1){
      const delta=(u-x)**2+(v-z)**2;
      if(delta<dist&&at(u,v)===zone){best=[u,v];dist=delta;}
    }
    return best;
  }
  return {at,step,viewpoint};
}
