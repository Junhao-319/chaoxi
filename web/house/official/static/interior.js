'use strict';
function makeInterior(scene,T,plan,{mat,box,rbox,cyl,weave,quip,timber,grain,brushed}){
  const folded=[],lights=[],reduced=matchMedia('(prefers-reduced-motion: reduce)');
  const brass=mat(0xb4793c,{metal:.92,rough:.27}),oak=mat(0xe6cfb4,{metal:.06,rough:.58});
  const porcelain=mat(0xf5eee0,{metal:.05,rough:.31}),jade=mat(0x627d77,{rough:.52});
  const read=(k)=>Number(localStorage.getItem('tide:home:'+k))||0;
  const save=(k,v)=>localStorage.setItem('tide:home:'+k,String(v));
  let closed=!!read('curtains'),amount=closed?1:0;
  const cloth=document.getElementById('curtains');
  function caption(){
    cloth.textContent=closed?'拉开窗帘':'合上窗帘';
    cloth.setAttribute('aria-pressed',String(closed));
  }
  caption();
  cloth.onclick=()=>{closed=!closed;caption();save('curtains',+closed);parent.tideTone?.('tap');};

  function curtain(group,length,side,thin,shade){
    const nx=64,ny=32;
    const geo=new T.PlaneGeometry(1,1,nx,ny);
    const fabric=new T.MeshStandardMaterial({map:weave,side:T.DoubleSide,
      color:thin?0xfff8e9:shade,roughness:.89,bumpMap:weave,bumpScale:.008,
      transparent:thin,opacity:thin?.2:1,depthWrite:!thin});
    const panel=new T.Mesh(geo,fabric);panel.castShadow=!thin;panel.receiveShadow=true;
    panel.userData.special='curtain';group.add(panel);
    const coords=geo.attributes.position;
    // Warp the piping with the cloth rather than leaving straight bars at the hem.
    const trim=[];
    if(!thin){
      for(const [row,wide] of [[ny-1,.019],[ny-2,.006],[-1,.013]]){
        const seam=new T.PlaneGeometry(1,1,row<0?ny:nx,1);
        const border=new T.Mesh(seam,new T.MeshStandardMaterial({color:0xffe2af,side:T.DoubleSide,roughness:.69}));
        border.userData.special='curtain';group.add(border);
        trim.push({seam,row,wide});
      }
    }
    const belt=thin?null:cyl(.128,.128,.064,brass,0,1,0,20);
    if(belt)group.add(belt);
    const rings=[];
    if(!thin)for(let i=0;i<6;i++){
      const loop=new T.Mesh(new T.TorusGeometry(.044,.008,6,12),brass);
      loop.rotation.y=Math.PI/2;group.add(loop);rings.push(loop);
    }
    function update(t){
      const outer=length*.5+(thin?.03:.145);
      const width=thin?outer+.015:.28+(outer-.27)*t;
      for(let j=0;j<=ny;j++){
        const v=j/ny,pinch=thin?0:Math.exp(-(((v-.61)*5)**2))*(1-t);
        for(let i=0;i<=nx;i++){
          const u=i/nx,fold=u*Math.PI*10+.25*Math.sin(v*6+u*2);
          const depth=(thin?.157:.259)+Math.cos(fold)*(thin?.018:.048)*(1-pinch*.6)+v*v*.034;
          const x=outer-u*width*(1-.52*pinch+.16*v*v*(1-t)*(thin?0:1))-.08*pinch;
          const y=2.286-v*(thin?1.39:2.14)+v*v*.018*Math.sin(fold+.6);
          coords.setXYZ(j*(nx+1)+i,side*x,y,depth);
        }
      }
      coords.needsUpdate=true;geo.computeVertexNormals();geo.computeBoundingSphere();
      for(const {seam,row,wide} of trim){
        const p=seam.attributes.position,n=row<0?ny:nx;
        for(let i=0;i<=n;i++){
          const q=row<0?i*(nx+1)+nx:row*(nx+1)+i;
          for(let j=0;j<2;j++)p.setXYZ(j*(n+1)+i,coords.getX(q)+(row<0?side*j*wide:0),
            coords.getY(q)-(row<0?0:j*wide),coords.getZ(q)+.003);
        }
        p.needsUpdate=true;seam.computeVertexNormals();seam.computeBoundingSphere();
      }
      if(belt){
        belt.position.set(side*(outer-.145),.987,.26);belt.visible=t<.23;
        rings.forEach((o,i)=>o.position.set(side*(outer-width*i/5),2.305,.26));
      }
    }
    update(amount);if(!thin)folded.push(update);
  }
  for(const win of plan.windows){
    const [ax,az]=win.a,[bx,bz]=win.b,dx=bx-ax,dz=bz-az;
    const len=Math.hypot(dx,dz),frame=new T.Group();
    frame.position.set((ax+bx)/2,0,(az+bz)/2);
    frame.rotation.y=dx?(az===0?0:Math.PI):(ax===0?Math.PI/2:-Math.PI/2);
    scene.add(frame);
    const rod=cyl(.021,.021,len+.48,brass,0,2.322,.26,14);rod.rotation.z=Math.PI/2;frame.add(rod);
    for(const side of [-1,1]){
      const cap=new T.Mesh(new T.SphereGeometry(.049,14,10),brass);
      cap.position.set(side*(len*.5+.239),2.322,.26);frame.add(cap);
      const cord=new T.Group();frame.add(cord);
      cord.position.set(side*(len*.5+.067),.982,.361);
      cord.add(cyl(.009,.009,.168,brass,0,-.078,0,10),cyl(.017,.045,.124,brass,0,-.229,0,14));
      folded.push(t=>cord.visible=t<.23);cord.visible=amount<.23;
      curtain(frame,len,side,true);
      curtain(frame,len,side,false,dx?0xd99376:ax?0x76a69b:0xdf9fa8);
    }
    // Each window faces the local +Z axis, including the west-facing bedroom.
    const sun=new T.SpotLight(0xffdda6,1,6.2,.59,.72,1.35);
    sun.position.set(0,2.03,-.76);sun.target.position.set(.47,0,2.16);
    sun.castShadow=!matchMedia('(pointer:coarse)').matches&&az!==0;
    sun.shadow.mapSize.set(512,512);sun.shadow.camera.near=.28;sun.shadow.camera.far=7;
    sun.shadow.bias=-.0007;sun.shadow.normalBias=.013;
    frame.add(sun,sun.target);lights.push(sun);
  }

  const [x,z]=plan.rooms.find(r=>r.id==='laundry').rect;
  const group=new T.Group();group.position.set(x,0,z);scene.add(group);
  const body=rbox(.75,.944,.75,.057,porcelain,.52,.48,.73);
  const drum=new T.Group();drum.position.set(.906,.435,.73);drum.rotation.y=Math.PI/2;
  body.name='laundry-washer';
  group.add(body,drum);
  if(timber)oak.map=timber;
  if(grain)Object.assign(porcelain,{roughnessMap:grain,bumpMap:grain,bumpScale:.0018,envMapIntensity:.51});
  if(brushed)Object.assign(brass,{roughnessMap:brushed,bumpMap:brushed,bumpScale:.002,envMapIntensity:.69});
  const steel=mat(0x52637b,{metal:.95,rough:.24});
  const face=cyl(.248,.248,.043,mat(0x193047,{metal:.4,rough:.15}),0,0,0,44);
  face.rotation.x=Math.PI/2;drum.add(face);
  for(const [r,t,m] of [[.264,.028,steel],[.22,.012,porcelain]]){
    drum.add(new T.Mesh(new T.TorusGeometry(r,t,10,48),m));
  }
  for(let i=0;i<6;i++){
    const a=i*1.0472;
    const glint=rbox(.128,.058,.025,.012,i%2?jade:mat(0xa5c1e4),.135*Math.cos(a),.135*Math.sin(a),.026);
    glint.rotation.z=a+.65;drum.add(glint);
  }
  const knob=cyl(.061,.061,.047,steel,.916,.812,.84);knob.rotation.z=Math.PI/2;
  group.add(knob,box(.03,.097,.244,steel,.901,.81,.568));
  const led=mat(0x204741,{emissive:0x84ffdb,ei:.15});
  group.add(box(.018,.024,.125,led,.93,.81,.568));
  group.add(rbox(.72,1.61,1.25,.038,jade,.515,.811,1.8));
  for(let i=0;i<3;i++){
    group.add(rbox(.039,.51,1.19,.017,porcelain,.893,.293+i*.525,1.8));
    group.add(box(.059,.032,.286,brass,.943,.406+i*.525,1.8));
  }
  group.add(rbox(.81,.058,1.33,.02,oak,.52,1.65,1.8));
  // 洗衣柜顶常驻藤编脏衣篮 + 柔和折布（即使正在洗衣时台面也不空荡）
  const wicker=mat(0xc9965e,{rough:.88});wicker.map=weave;
  group.add(cyl(.19,.155,.22,wicker,.52,1.79,2.17,22));
  const basketRim=new T.Mesh(new T.TorusGeometry(.188,.018,8,24),oak);
  basketRim.position.set(.52,1.90,2.17);basketRim.rotation.x=Math.PI/2;group.add(basketRim);
  const softCloth=mat(0xf4c7ce,{rough:.95});softCloth.map=weave;
  group.add(rbox(.24,.09,.22,.04,softCloth,.52,1.90,2.17));
  const stacks=new T.Group();group.add(stacks);
  for(let i=0;i<3;i++){
    const y=.293+i*.525;
    group.add(rbox(.018,.418,1.086,.007,jade,.921,y,1.8));
    for(const sign of [-1,1])group.add(cyl(.018,.019,.06,brass,.943,y+.113,1.8+sign*.096).rotateZ(Math.PI/2));
  }
  for(let i=0;i<5;i++)group.add(box(.014,.026,.008,porcelain,.94,.81,.524+i*.021));
  for(let i=0;i<4;i++)stacks.add(rbox(.39,.066,.51,.031,i%2?jade:porcelain,.54,1.709+i*.065,1.65));
  for(let j=0;j<3;j++){
    const h=.18+.054*j;
    group.add(rbox(.118,h,.118,.032,[jade,porcelain,mat(0xe5aa76)][j],.37,.95+h/2,.514+j*.165));
    group.add(cyl(.038,.038,.056,brass,.37,.972+h,.514+j*.165));
  }
  group.add(rbox(.43,.059,1.87,.024,oak,3.81,.78,1.4));
  // Keep sill pots inside the stand even when the full-length curtains close.
  for(const z of [.58,2.22])group.add(rbox(.28,.037,.086,.014,brass,3.765,.708,z));
  for(const a of [.58,2.22])group.add(box(.26,.78,.072,jade,3.73,.39,a));
  const buds=[];
  for(let i=0;i<4;i++){
    const zz=.725+i*.45;
    group.add(cyl(.134,.103,.233,i%2?porcelain:oak,3.687,.923,zz));
    group.add(cyl(.127,.126,.019,mat(0x533623),3.687,1.041,zz));
    for(let k=0;k<7;k++){
      const a=k*2.4;
      const height=.16+.054*Math.sin(2*a);
      const x=3.687+.058*Math.cos(a),z=zz+.065*Math.sin(a);
      const green=mat(k%2?0x445b42:0x788353);
      group.add(cyl(.004,.006,height,green,x,1.046+height/2,z));
      const leaf=new T.Mesh(new T.SphereGeometry(1,9,7),green);
      leaf.scale.set(.023,.076,.012);leaf.position.set(x,1.097,z);
      leaf.rotation.set(0,-a,-.65);group.add(leaf);
      const petal=new T.Mesh(new T.SphereGeometry(.029,10,7),mat(i%2?0xbf887b:0xe2cfaa));
      petal.position.set(x,1.046+height,z);
      buds.push(petal);group.add(petal);
    }
  }
  // 落地北欧橡木+黄铜 A 字型晾衣架（彻底消除无屋顶俯瞰时的浮空晾衣杆！）
  const rack=new T.Group();group.add(rack);
  const rail=cyl(.022,.022,2.08,brass,3.13,1.64,1.4);rail.rotation.x=Math.PI/2;rack.add(rail);
  for(const a of [.44,2.36]){
    for(const sx of [-1,1]){
      const leg=cyl(.020,.024,1.68,oak,3.13+sx*.14,.82,a);leg.rotation.z=sx*.16;rack.add(leg);
    }
    rack.add(rbox(.44,.035,.045,.01,oak,3.13,.16,a));
    rack.add(rbox(.06,.05,.06,.012,brass,3.13,1.64,a));
  }
  for(const dx of [-.12,0,.12])rack.add(rbox(.065,.022,1.94,.006,oak,3.13+dx,.175,1.4));
  const towels=new T.Group();rack.add(towels);
  for(let i=0;i<3;i++){
    const clothMat=mat([0xec969f,0x98c0de,0xffdd9f][i],{rough:.94});clothMat.map=weave;
    const towel=rbox(.052,.84,.50,.024,clothMat,3.13,1.20,.792+i*.612);
    towels.add(towel);
    for(const dz of [-.182,.182])towels.add(box(.075,.10,.034,oak,3.13,1.61,.792+i*.612+dz));
    for(const y of [.82,.85])towels.add(box(.057,.012,.47,porcelain,3.13,y,.792+i*.612));
  }
  group.traverse(o=>{if(o.isMesh){o.userData.special='laundry';o.castShadow=o.receiveShadow=true;}});
  let washed=read('washed'),hung=read('hung'),watered=read('watered');
  const stage=()=>!washed?0:!hung?Date.now()-washed<45000?1:2:Date.now()-hung<90000?3:4;
  const button=document.getElementById('wash');
  function apply(action){
    const s=stage(),now=Date.now();
    if(action==='tend'){
      if(now-watered<60000)return '土还湿着，先让它晒晒太阳吧。';
      watered=now;save('watered',now);return '窗边那盆也浇到了，叶子都精神了。';
    }
    if(s===0){washed=now;save('washed',now);return quip('等会儿晾的时候你也要来帮忙哦。','我赌这回又有一只袜子要落在里面。','嘿嘿，剩下的活儿归它啦。');}
    if(s===1)return quip('你盯着它，它也不会转快一点呀。','还有一会儿，陪我偷个懒嘛。');
    if(s===2){hung=now;save('hung',now);return quip('帮我递个夹子嘛，腾不出手啦。','你拉住那头…对，就那样。');}
    if(s===3)return quip('边上还有点潮，再等等嘛。','先别收，你摸摸这儿。');
    washed=hung=0;save('washed',0);save('hung',0);
    return quip('不许翻乱啊，我好不容易叠齐的。','嗯…闻起来香香的。要不要闻？');
  }
  function tick(t,day){
    if(amount!==+closed){
      amount=reduced.matches?+closed:amount+(+closed-amount)*.15;
      if(Math.abs(amount-Number(closed))<.004)amount=+closed;
      for(const update of folded)update(amount);
    }
    for(const l of lights){
      l.intensity=(day?3.1:.87)*(1-.92*amount);
      l.color.setHex(day?0xffddab:0x7d9eff).convertSRGBToLinear();
    }
    const s=stage(),now=Date.now();
    const remain=s===1?45-(now-washed)/1000:90-(now-hung)/1000;
    const title=['洗衣','洗涤中','去晾衣','晾晒中','收衣叠好'][s]+(s===1||s===3?' '+Math.ceil(remain)+'s':'');
    if(button.textContent!==title)button.textContent=title;
    led.emissiveIntensity=s===1?1:.09;
    if(s===1&&!reduced.matches)drum.rotation.z=t*3.24;
    towels.visible=s>=3;stacks.visible=s===0;
    if(!reduced.matches)towels.rotation.z=.016*Math.sin(t*1.87);
    for(const bud of buds)bud.scale.setScalar(.61+.61*Math.max(0,Math.min(1,(now-watered)/1380,1-(now-watered-60000)/4300)));
  }
  return {apply,tick,stage,center:[x+2.1,z+1.4],point:action=>[x+(action==='tend'||stage()>1&&stage()<4?2.44:1.46),z+(action==='tend'?1.612:stage()===4?1.84:1.013)]};
}
