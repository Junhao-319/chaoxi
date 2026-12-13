const fs=require('fs'),vm=require('vm'),assert=require('node:assert/strict');
const dir=__dirname+'/../web/house/official/';
const context={document:{documentElement:{dataset:{}}},Response,URL,location:new URL('http://localhost/house/official/static/three.html'),addEventListener(){},fetch:async()=>Response.json(JSON.parse(fs.readFileSync(dir+'plan.json','utf8').replace(/^\uFEFF/,'')))};
context.window=context.parent=context;
for(const file of ['route.js','chaoxi-bridge.js'])vm.runInNewContext(fs.readFileSync(dir+'static/'+file,'utf8'),context);
(async()=>{
 const plan=await (await context.fetch('/plan.json')).json();
 const walking=context.roomWalker(plan);
 for(const d of plan.doors){
   const h=d.dir==='h',dx=h?0:.35,dz=h?.35:0;
   const pos={x:d.x+(h?d.w/2:0)-dx,z:d.y+(h?0:d.w/2)-dz};
   const from=walking.at(pos.x,pos.z);
   assert(from,'blocked approach '+d.room);
   const to=walking.step(pos,dx*2,dz*2);
   assert(to&&to.id!==from.id,'blocked door '+d.room);
   assert.equal(walking.step(pos,-dx*2,-dz*2).id,from.id);
 }
 const wall={x:5,z:-1};
 assert.equal(walking.step(wall,0,5).id,'garden');
 for(const {r:[x,z,w,d]} of plan.obstacles)assert(!walking.at(x+w/2,z+d/2));
 const points=[[2.89,6.28],[6.08,2.2],[10.5,5.4],[7.54,6.15],[1.6,2.14],[10.5,1.44],[10.45,3.1],[4.5,.3]].map(p=>p.map(v=>v*1.25));points.push([-.4,-2.45],[12.8,-2.3],[3,-3]);
 for(const pt of points){pt[0]*=plan.expansion;pt[1]*=plan.expansion;}
 const room=([x,z])=>z<0?"garden":plan.rooms.find(({rect:[u,v,w,h]})=>x>=u&&x<u+w&&z>=v&&z<v+h)?.id;
 let total=0;
 for(const a of points)for(const b of points){
   if(a===b)continue;
   const route=context.roomRoute(plan,a,b);
   assert(route,'unreachable '+a+' to '+b);
   const actor={route,route_at:0,end:99,speed:1.65};
   const length=route.slice(1).reduce((n,v,i)=>n+Math.hypot(v[0]-route[i][0],v[1]-route[i][1]),0);
   const at=t=>context.roomPosition(route,0,actor.speed,t);
   const mid=at(length/actor.speed*.53);
   const interrupted=context.roomRoute(plan,mid,a);
   assert(interrupted&&interrupted[0].every((v,k)=>v===mid[k]),'jump on redirect');
   const finish=at(length/actor.speed+.001);
   assert(finish.every((v,k)=>v===route.at(-1)[k]),'arrival drift');
   assert(Math.hypot(...at(.04).map((v,k)=>v-a[k]))<.03,'abrupt acceleration');
   const forward=context.roomFacing(actor,.06,(x,z)=>x*100,'idle');
   const mirror=context.roomFacing(actor,.06,(x,z)=>-x*100,'idle');
   if(forward!=='idle')assert.notEqual(forward,mirror);
   assert.equal(room(route.at(-1)),room(b));
   let previous=a;
   for(let i=1;i<route.length;i++){
     const start=route[i-1],end=route[i],n=Math.ceil(Math.hypot(start[0]-end[0],start[1]-end[1])/.02);
     for(let j=1;j<=n;j++){
       const p=start.map((v,k)=>v+(end[k]-v)*j/n);
       assert(room(p));
       if(room(previous)!==room(p))assert(plan.doors.some(d=>{
         const [wall,axis,offset]=d.dir==='h'?[d.y,p[1],p[0]-d.x]:[d.x,p[0],p[1]-d.y];
         return Math.abs(wall-axis)<.03&&offset>.1&&offset<d.w-.1;
       }),'wall '+p);
       for(const f of plan.furniture.concat(plan.obstacles)){
         if(f.t==='rug'||!Array.isArray(f.r))continue;
         const [x,z,w,h]=f.r;
         assert(p[0]<=x||p[0]>=x+w||p[1]<=z||p[1]>=z+h,'collision '+f.t+' '+p);
       }
       previous=p;
     }
   }
   total++;
 }
 console.log(total,'routes, mirror, redirected starts and ramped stops passed');
 const T=require(dir+'static/vendor/three.min.js'),store=new Map(),nodes={};
 let time=1700000000000;
 Object.assign(context,{
   Date:{now:()=>time},matchMedia:()=>({matches:false}),
   localStorage:{getItem:k=>store.get(k),setItem:(k,v)=>store.set(k,v)}
 });
 context.document.getElementById=k=>nodes[k]??={setAttribute(key,val){this[key]=val;}};
 vm.runInNewContext(fs.readFileSync(dir+'static/interior.js','utf8'),context);
 const mat=c=>new T.MeshStandardMaterial({color:c});
 const mock=(w,h,d,m)=>new T.Mesh(new T.BoxGeometry(w,h,d),m);
 for(const file of ['craft.js','plumbing.js'])vm.runInNewContext(fs.readFileSync(dir+'static/'+file,'utf8'),context);
 const helpers={mat,rbox:(w,h,d,r,m,x,y,z)=>{const o=mock(w,h,d,m);o.position.set(x,y,z);return o;},
   cyl:mock,weave:null,night:{value:0},reducedMotion:{matches:false}};
 const craft=context.furnitureCraft(T,helpers),plumbing=context.makePlumbing(T,helpers);
 let plants=0;
 for(const f of plan.furniture){
   const [x,z,w,d]=f.r,g=new T.Group();
   g.position.set(x+w/2,0,z+d/2);
   if(f.t==='plant'){
     plants++;craft(g,f.t,w,d);
     for(let t=0;t<=1.78;t+=.061){
       g.userData.fx(1,t);g.updateMatrixWorld();
       // Measure posed vertices. Transforming the unposed bounding box also includes empty corners.
       const bounds=new T.Box3(),vertex=new T.Vector3();
       g.traverse(o=>{
         if(!o.isMesh)return;
         const p=o.geometry.attributes.position;
         for(let n=0;n<p.count;n++)bounds.expandByPoint(vertex.fromBufferAttribute(p,n).applyMatrix4(o.matrixWorld));
       });
       assert(bounds.min.x>=x&&bounds.max.x<=x+w&&bounds.min.z>=z&&bounds.max.z<=z+d,'plant escaped '+x+','+z);
     }
     for(const item of plan.furniture){
       if(item===f||item.t==='rug')continue;
       const [a,b,c,e]=item.r;
       assert(x>=a+c||z>=b+e||x+w<=a||z+d<=b,'plant touched '+item.t+' at '+[x,z]);
     }
     for(const win of plan.windows){
       const [a,b]=win.a,[c,e]=win.b;
       assert(x>Math.max(a,c)+.385||z>Math.max(b,e)+.385||x+w<Math.min(a,c)-.385||z+d<Math.min(b,e)-.385,'plant near curtain '+[x,z]);
     }
   }
   if(['vanity','sink','tub'].includes(f.t)){
     plumbing.build(g,f.t,w,d);
     const liquids=g.children.filter(o=>o.material?.isShaderMaterial);
     assert.equal(liquids.length,1);
     const pool=liquids[0],low=pool.position.y;
     g.userData.fx(.5,.5);
     assert(pool.position.y>low&&pool.material.uniforms.flow.value>0);
     g.userData.fx(0,4);
     assert.equal(pool.position.y,low);
     assert.equal(pool.material.uniforms.flow.value,0);
   }
 }
 assert.equal(plants,6);console.log('6 plant envelopes, curtain clearance, sink, basin and bath passed');
 const build=()=>{
   const scene=new T.Scene();
   const api=context.makeInterior(scene,T,plan,{mat,box:mock,rbox:(w,h,d,r,m)=>mock(w,h,d,m),cyl:mock,weave:null,quip:(...v)=>v[0]});
   return {api,scene};
 };
 let {api,scene}=build();
 api.tick(1,true);const light=scene.children[0].children.find(o=>o.isSpotLight);
 const daylight=light.intensity;
 nodes.curtains.onclick();for(let i=0;i<60;i++)api.tick(i,true);
 assert(light.intensity<daylight*.1);
 assert.equal(api.stage(),0);api.apply('wash');assert.equal(api.stage(),1);
 time+=45001;api=build().api;assert.equal(api.stage(),2);
 api.apply('wash');assert.equal(api.stage(),3);
 time+=90001;api=build().api;assert.equal(api.stage(),4);
 api.apply('wash');assert.equal(api.stage(),0);
 api.apply('tend');assert(store.has('tide:home:watered'));
 console.log('Curtain light attenuation, wash/dry/fold, reload and plants passed');
})().catch(e=>{console.error(e);process.exitCode=1});
