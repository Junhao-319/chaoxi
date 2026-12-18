// The garden shares the floor plan's metre grid. Static objects are batched by shape.
window.makeGarden=function(root,T,scale,quip,finish={grain:null,timber:null,stoneTop:null,ripples:null}){
  const props=window.courtyardProps;
  const hearth=props.find(p=>p.key==='fire_pit');
  const bed=window.gardenBed,planter=props.find(p=>p.key==='planter_box');
  const reserved=[...props,bed,{x:15.6,z:-4.8,w:2.2,d:2.2}];
  const paved=(x,z,m=0)=>reserved.some(p=>Math.abs(x-p.x)<p.w/2+.09+m&&Math.abs(z-p.z)<p.d/2+.09+m);
  const scene=new T.Group();scene.scale.set(scale,1,scale);root.add(scene);
  const compact=matchMedia("(pointer:coarse)").matches;
  const reduced=matchMedia('(prefers-reduced-motion: reduce)');
  let seed=75291;
  const rand=()=>((seed=Math.imul(1664525,seed)+1013904223>>>0)/4294967296);
  const pick=a=>a[Math.floor(rand()*a.length)];
  const wood=0x79573f, cream=0xf7e3be, leaf=[0x295238,0x426f43,0x678f4d,0x9fb865];
  const blossomColors=[0xbc9483,0xd9c6ae];
  const pink=[0x596044,0x737b59,0x89916d,0xa59c83];
  const shapes={twig:new T.CylinderGeometry(.68,1,1,5,1,true),pollen:new T.IcosahedronGeometry(1,0),ball:new T.IcosahedronGeometry(1,1),cube:new T.BoxGeometry(),post:new T.CylinderGeometry(.68,1,1,9),stone:new T.CylinderGeometry(.89,1,1,8)};
  const foliage=new T.BufferGeometry();
  foliage.setAttribute('position',new T.Float32BufferAttribute([0,0,0,-.45,.12,.45,0,.34,.5,.45,.12,.45,0,-.07,1],3));
  foliage.setIndex([0,1,2,0,2,3,1,4,2,2,4,3]);foliage.computeVertexNormals();
  shapes.leaf=foliage;
  // Curved botanical sprigs with 3D V-cup and 512px high-detail foliage texture.
  const sprig=new T.BufferGeometry();
  sprig.setAttribute('position',new T.Float32BufferAttribute([
    -.52,.04,0, .52,.04,0, 0,.13,.5, -.46,-.02,1, .46,-.02,1],3));
  sprig.setAttribute('uv',new T.Float32BufferAttribute([0,0,1,0,.5,.5,0,1,1,1],2));
  sprig.setIndex([0,2,1,1,2,4,4,2,3,3,2,0]);sprig.computeVertexNormals();
  shapes.sprig=sprig;
  // Sculpted cupped sakura petal geometry (not spheres!).
  const petalGeo=new T.BufferGeometry();
  petalGeo.setAttribute('position',new T.Float32BufferAttribute([
    0,0,-.55, -.42,.08,-.05, 0,.14,.02, .42,.08,-.05,
    -.34,.04,.48, 0,.05,.36, .34,.04,.48, -.12,.01,.62, .12,.01,.62],3));
  petalGeo.setAttribute('uv',new T.Float32BufferAttribute([
    .5,0, .1,.45, .5,.5, .9,.45,
    .18,.88, .5,.78, .82,.88, .38,1, .62,1],2));
  petalGeo.setIndex([0,1,2,0,2,3,1,4,2,2,4,5,2,5,6,2,6,3,4,7,5,5,8,6]);petalGeo.computeVertexNormals();
  shapes.petal=petalGeo;
  const branchMap=document.createElement('canvas');branchMap.width=branchMap.height=512;
  const ink=branchMap.getContext('2d');
  ink.strokeStyle='#7a6342';ink.lineWidth=7;ink.lineCap='round';
  ink.beginPath();ink.moveTo(256,512);ink.quadraticCurveTo(272,330,248,92);ink.stroke();
  const leafList=[
    [254,475,-1.08,185,48],[258,448,1.06,192,50],[262,400,-.95,198,46],[264,370,.98,195,46],
    [264,315,-.84,190,44],[262,286,.88,186,44],[258,236,-.74,174,40],[256,210,.76,170,40],
    [252,162,-.58,150,36],[250,145,.56,146,35],[248,108,-.32,124,30],[248,102,.28,118,29],
    [214,342,-1.28,125,32],[298,322,1.25,125,32],[216,228,-1.12,115,30],[292,216,1.10,115,30]
  ];
  for(const [x,y,a,len,w] of leafList){
    ink.save();ink.translate(x,y);ink.rotate(a);
    const tint=ink.createLinearGradient(0,0,0,-len);
    tint.addColorStop(0,'#7b9468');tint.addColorStop(.48,'#c6d8b4');tint.addColorStop(1,'#f8ffe8');
    ink.fillStyle=tint;ink.beginPath();ink.moveTo(0,0);
    ink.bezierCurveTo(-w*.95,-len*.25,-w*1.05,-len*.62,0,-len);
    ink.bezierCurveTo(w*1.05,-len*.62,w*.95,-len*.25,0,0);ink.fill();
    ink.fillStyle='#2a3b2226';ink.beginPath();ink.moveTo(0,0);
    ink.bezierCurveTo(-w*.95,-len*.25,-w*1.05,-len*.62,0,-len);
    ink.quadraticCurveTo(-w*.12,-len*.48,0,0);ink.fill();
    ink.lineWidth=2.2;ink.strokeStyle='#f7ffe094';ink.beginPath();ink.moveTo(0,0);
    ink.quadraticCurveTo(0,-len*.5,0,-len*.92);ink.stroke();
    ink.restore();
  }
  const leafMap=new T.CanvasTexture(branchMap);
  leafMap.anisotropy=4;
  const canopy=new T.MeshLambertMaterial({map:leafMap,alphaTest:.32,side:T.DoubleSide});
  const cutout=new T.MeshDepthMaterial({depthPacking:T.RGBADepthPacking,map:leafMap,alphaTest:.32,side:T.DoubleSide});
  shapes.floret=new T.OctahedronGeometry(1,0);
  // Tapered blade with a curled edge and raised central vein.
  const verts=[],faces=[];
  for(let i=0;i<=8;i++){
    const t=i/8,width=.46*Math.sin(Math.PI*t)**.72;
    for(const side of [-1,0,1])verts.push(width*side,.19*Math.sin(Math.PI*t)-.1*t*t-.19*Math.abs(side)*width,t);
    if(i)for(let j=0;j<2;j++){
      const a=(i-1)*3+j;
      faces.push(a,a+3,a+1,a+1,a+3,a+4);
    }
  }
  shapes.ivy=new T.BufferGeometry();
  shapes.ivy.setAttribute('position',new T.Float32BufferAttribute(verts,3));
  shapes.ivy.setIndex(faces);shapes.ivy.computeVertexNormals();
  shapes.bark=shapes.post;
  shapes.timber=shapes.soil=shapes.slab=shapes.cube;
  const batches={},tmp=new T.Object3D(),color=new T.Color();
  // Scale fixtures about their own ground anchors, including hit targets.
  let anchor,inPlanter=false;
  const isPath=(x,z)=>z<0&&((Math.abs(z+1.9-Math.sin(x*.63)*.32)<.47&&x>-.8&&x<13.46)||(Math.abs(x-5.6)<.65&&z>-2));
  const onWalkway=(x,z)=>isPath(x,z)||Math.abs(x-5.6)<.68&&z<0&&z>-6.4||
    z<=-6.4&&z>-18&&Math.abs(x-laneX(z))<.72;
  const put=(k,c,x,y,z,w,h,d,rx=0,ry=0,rz=0)=>{
    // Reserve the exterior wall and window reveals even at maximum wind displacement.
    if(!anchor&&['twig','post'].includes(k)&&w<.044&&y<.9&&paved(x,z,.17))return;
    if(!anchor&&['leaf','sprig','ball','blade','floret','ivy'].includes(k)){
      const margin=Math.max(Math.abs(w),Math.abs(h),Math.abs(d))+.12;
      if(x>-margin&&x<15+margin&&z>-margin&&z<10+margin)return;
      if(!inPlanter&&y<1.25&&paved(x,z,k==='blade'?Math.max(.16,d*.8):margin))return;
      if(!inPlanter&&y<1.25&&(k==='floret'||k==='ivy')&&onWalkway(x,z))return;
      if(k==='blade'){
        w*=.48;h*=.63;d*=.55;
        if(Math.hypot((x-17.4)/1.8,(z-4.6)/2.7)<1||Math.hypot(x+2.55,z-6.3)<1.9)return;
        if(onWalkway(x,z))return;
        y=groundY(x,z)-.022;
      }
    }
    if(k==='post'&&w<.044)k='twig';
    if(k==='ball'&&Math.max(w,h,d)<.09)k='pollen';
    if(anchor){
      const [cx,cz]=anchor;
      x=cx+(x-cx)*1.15;z=cz+(z-cz)*1.15;y*=1.15;
      w*=1.15;d*=1.15;h*=1.15;
    }
    tmp.position.set(x,y,z);tmp.scale.set(w,h,d);tmp.rotation.set(rx,ry,rz);tmp.updateMatrix();
    (batches[k]??=[]).push([tmp.matrix.clone(),c]);
  };
  const box=(...args)=>put('cube',...args), ball=(...args)=>put('ball',...args);
  // Bound small groves separately. This Three build tests geometry.boundingSphere,
  // not the transformed instances. Include every leaf tip plus wind displacement.
  const clusters=[];
  const gardenFrustum=new T.Frustum(),projection=new T.Matrix4(),lastProjection=new T.Matrix4();
  function updateVisibility(camera){
    projection.multiplyMatrices(camera.projectionMatrix,camera.matrixWorldInverse);
    if(lastProjection.equals(projection))return;
    lastProjection.copy(projection);
    gardenFrustum.setFromProjectionMatrix(projection);
    for(const cluster of clusters){
      const {box,mesh,total,coarse}=cluster;
      mesh.visible=gardenFrustum.intersectsBox(box);
      if(!mesh.visible||!coarse)continue;
      // Prefixes are interleaved over the whole cell, so distant trees keep their silhouettes.
      const distance=box.distanceToPoint(camera.position);
      const isGrass=coarse==='blade';
      const blend=Math.max(0,Math.min(1,(distance-5)/(isGrass?15:22)));
      // Overhead views need coverage even when the camera is high above the lawn.
      const thinning=isGrass?(Math.abs(camera.matrixWorld.elements[6])>.55?.68:.94):.68;
      mesh.count=Math.ceil(total*(1-blend*thinning));
    }
  }
  function batch(k,items,material){
    const shape=shapes[k].clone();
    shape.computeBoundingSphere();
    const coarse=(k==='blade'||k==='leaf'||k==='sprig')&&items.length>90?k:null;
    if(coarse){
      let seed=173;
      for(let i=items.length-1;i>0;i--){
        seed=(Math.imul(seed,1664525)+1013904223)>>>0;
        const j=seed%(i+1);[items[i],items[j]]=[items[j],items[i]];
      }
    }
    const mesh=new T.InstancedMesh(shape,material,items.length);
    const bounds=new T.Box3(),sphere=new T.Sphere(),origin=shape.boundingSphere.clone();
    items.forEach(([m,c],i)=>{
      mesh.setMatrixAt(i,m);mesh.setColorAt(i,color.setHex(c).convertSRGBToLinear());
      sphere.copy(origin).applyMatrix4(m);bounds.expandByPoint(sphere.center);
      bounds.expandByPoint(tmp.position.copy(sphere.center).addScalar(sphere.radius));
      bounds.expandByPoint(tmp.position.copy(sphere.center).addScalar(-sphere.radius));
    });
    bounds.expandByScalar(.26).getBoundingSphere(shape.boundingSphere);
    mesh.boundingSphere=shape.boundingSphere;
    if(k!=='flowers'){
      const box=bounds.clone();
      box.min.x*=scale;box.max.x*=scale;box.min.z*=scale;box.max.z*=scale;
      clusters.push({mesh,box,total:items.length,coarse});
    }
    mesh.frustumCulled=k!=='flowers';
    if(k==='sprig')mesh.customDepthMaterial=cutout;
    // Distant groves outside the wall receive light but need no shadow pass.
    const distant=(k==='sprig'||k==='bark')&&
      (bounds.max.x<-6||bounds.min.x>21||bounds.max.z<-8||bounds.min.z>15);
    mesh.castShadow=!distant&&!['blade','pollen','twig','leaf','ivy','floret','flowers','stem'].includes(k);
    mesh.receiveShadow=true;scene.add(mesh);
    return mesh;
  }
  // A gently mottled lawn, with low banks beyond the playable strip.
  // Keep the outer footpath level and blend its shoulders into the dunes.
  const laneX=z=>5.6+.55*Math.sin((-6.9-z)*.42/.82);
  const lawn=new T.PlaneGeometry(105,105,100,100);
  lawn.rotateX(-Math.PI/2);
  const pos=lawn.attributes.position, colors=[];
  for(let i=0;i<pos.count;i++){
    const x=pos.getX(i),z=pos.getZ(i),edge=Math.max(0,Math.abs(x-7)-13,Math.abs(z-3.6)-10.7);
    const bank=Math.min(1,Math.max(0,(Math.abs(x-laneX(z))-1.8)/2.6,(z+5)/3,(-z-18)/3));
    pos.setY(i,-.105+bank*Math.min(4,edge*.23)*(1+.43*Math.sin(.6*x+.2*z)+.28*Math.sin(z)));
    color.setHex(0x4e7c52).lerp(new T.Color(0x9fb664),.35+.18*Math.sin(z*1.3+x*.52)+rand()*.19);
    color.convertSRGBToLinear().multiplyScalar(.74);
    colors.push(color.r,color.g,color.b);
  }
  // Interpolate the same diagonal as PlaneGeometry, including its sloped banks.
  function groundY(x,z){
    const u=x/1.05+50,v=z/1.05+50;
    const i=Math.floor(u),j=Math.floor(v),k=i+j*101;
    const a=u-i,b=v-j;
    if(a+b<=1)return pos.getY(k)*(1-a-b)+pos.getY(k+1)*a+pos.getY(k+101)*b;
    return pos.getY(k+102)*(a+b-1)+pos.getY(k+1)*(1-b)+pos.getY(k+101)*(1-a);
  }
  lawn.setAttribute('color',new T.Float32BufferAttribute(colors,3));lawn.computeVertexNormals();
  const turf=document.createElement('canvas');turf.width=turf.height=512;
  const ctx=turf.getContext('2d');ctx.fillStyle='#8db874';ctx.fillRect(0,0,512,512);
  for(let i=0;i<36000;i++){
    ctx.fillStyle=pick(['#2a5c3266','#b9d97c66','#4b8a4268','#dceba855']);
    const x=rand()*512,y=rand()*512;
    ctx.beginPath();ctx.moveTo(x,y);ctx.lineTo(x+rand()*5-2,y-2-rand()*7);ctx.lineTo(x+1.8,y);ctx.fill();
  }
  const groundMap=new T.CanvasTexture(turf);groundMap.wrapS=groundMap.wrapT=T.RepeatWrapping;groundMap.repeat.set(23,23);groundMap.anisotropy=4;
  const grass=new T.Mesh(lawn,new T.MeshLambertMaterial({vertexColors:true,map:groundMap}));grass.receiveShadow=true;scene.add(grass);
  function branch(a,b,r){
    const v=b.clone().sub(a),c=b.clone().lerp(a,.5);
    tmp.quaternion.setFromUnitVectors(new T.Vector3(0,1,0),v.clone().normalize());
    put(r>.043?'bark':'twig',pick([0x695546,0x745d47,0x554435]),c.x,c.y,c.z,r,v.length()+.04,r,tmp.rotation.x,tmp.rotation.y,tmp.rotation.z);
  }
  function spray(x,y,z,s,blossom,count){
    const palette=blossom?pink:leaf;
    for(let j=0;j<count;j++){
      const a=rand()*6.283,r=Math.sqrt(rand())*s;
      const reach=s*(.22+rand()*.44);
      const c=palette[Math.min(3,Math.floor((1-r/s)*2.2+rand()*2))];
      put('sprig',c,x+Math.sin(a)*r,y+(1-r/s)*s*.52+rand()*s*.39,z+Math.cos(a)*r,
        reach*(.91+rand()*.44),reach,reach*1.28,rand()*1.22-.46,a,rand()*1.42-.71);
    }
  }
  function tree(x,z,s,blossom){
    const near=x>-5&&x<20&&z>-11&&z<15;
    const ground=groundY(x,z);
    const base=new T.Vector3(x,ground-.045,z),fork=new T.Vector3(x+s*.14,ground+s*1.52,z+.04);
    branch(base,fork,.19*s);
    if(near)for(let j=0;j<9;j++){
      const offset=new T.Vector3(Math.sin(j*.698)*s*.14,0,Math.cos(j*.698)*s*.14);
      branch(base.clone().add(offset),fork.clone().add(offset.multiplyScalar(.67)),s*.058);
    }
    for(let j=0;j<5;j++)branch(base.clone().setY(ground+.35*s),base.clone().add(new T.Vector3(.52*s*Math.cos(j*1.26),0,.5*s*Math.sin(j*1.26))),.106*s);
    for(let i=0;i<9;i++){
      const a=i*2.4,b=(.41+rand()*.85)*s,dx=Math.cos(a),dz=Math.sin(a);
      const elbow=fork.clone().add(new T.Vector3(dx*b*.59,(.31+i*.102)*s,dz*b*.59));
      branch(fork,elbow,.103*s);
      for(let j=0;j<3;j++){
        const tip=elbow.clone().add(new T.Vector3(dx*b*.54+(rand()-.5)*s,(rand()*.61+.23)*s,dz*b*.58+(rand()-.5)*s));
        branch(elbow,tip,.048*s);
        spray(tip.x,tip.y-.24*s,tip.z,(.52+rand()*.34)*s,blossom,near?42:13);
        if(!near)continue;
        for(let k=0;k<3;k++){
          const yaw=a+(k-1)*1.7+rand()*.48;
          const bud=tip.clone().add(new T.Vector3(Math.cos(yaw)*.47*s,(rand()-.45)*.75*s,Math.sin(yaw)*.46*s));
          branch(tip,bud,.024*s);
          spray(bud.x,bud.y-.18*s,bud.z,(.32+rand()*.23)*s,blossom,compact?15:26);
          if(blossom)floret(bud.x,bud.y,bud.z,pick(blossomColors),.044);
        }
      }
    }
  }
  function floret(x,y,z,c,r){
    for(let i=0;i<5;i++){
      const a=i*1.25664;
      put('floret',c,x+Math.sin(a)*r*.52,y,z+Math.cos(a)*r*.52,r*.37,r*.23,r*.62,-.36,a);
    }
    put('floret',0xb29455,x,y+.008,z,r*.35,r*.32,r*.35);
  }
  for(const args of window.gardenTrees)tree(...args);
  for(let i=0;i<10;i++){
    const a=-10+i*3.7+rand(),b=10+rand()*4;
    tree(a,-b-3,.69+rand()*.64,i%4===0);
    tree(-b+3,a,.75+rand()*.77,i%4===2);
    if(a<12)tree(12+b,a,.8+rand(),i%3===0);
    tree(a,8+b,.8+rand(),i%4===1);
  }
  for(const [x,z,s,p] of [
    [-3,2,1.28,0],[-3.4,9,.96,1],[17.8,1,1.1,1],[1,13,.98,0],[16,13,.92,0],[-4.9,-3,1.34,0],[13.6,13,.94,1],[-2.5,5.9,1.06,0],
    [-6.8,-5.5,1.22,1],[21.2,-5.2,1.18,0],[-6.4,4.2,1.15,0],[21.5,5.8,1.12,1],[6.5,15.2,1.18,0],[10.8,15.4,1.05,1],[-1.8,-8.8,1.12,1],[11.6,-8.6,1.24,0],[16.4,-8.2,1.08,1],[21.0,11.6,1.22,0],[-6.2,12.2,1.16,1]
  ])tree(x,z,s,p);
  function bush(x,z){
    // Keep east koi pond, west gazebo, and north gate footpath completely clear & unobstructed!
    if(Math.hypot((x-17.4)/2.2,(z-4.6)/3.0)<1)return;
    if(Math.hypot(x+2.55,z-6.3)<2.1)return;
    if(paved(x,z,.75)||z<-5.8&&Math.abs(x-5.6)<1.85)return;
    for(let i=0;i<5;i++)spray(x+rand()-.4,.01,z+rand()-.5,.24+rand()*.28,false,44);
    const c=pick([0xe4a493,0xfff6df,0x969dd1,0xe0c7a2,0xacc9d6]);
    for(let i=0;i<16;i++){
      const xx=x+rand()*1.35-.55,yy=.25+rand()*.38,zz=z+rand()-.5;
      if(paved(xx,zz,.21))continue;
      const base=groundY(xx,zz);
      put('twig',0x52603e,xx,(yy+base)/2,zz,.008,yy-base,.008);
      floret(xx,yy,zz,c,.046);
    }
  }
  for(let i=0;i<22;i++){
    if(i%6!==2)bush(i-2,11.4+rand()*.6);
    if(i<20&&Math.abs(i-7.6)>2.8)bush(i-2,-6.95);
    if(i%2===0&&i<18 && Math.abs(i-7.1)>2.2)bush(i-1.5,-5.75);
    if(i<13){bush(-1.6,i+.3);bush(16.2,i+.1);bush(-4.1,i-2.5);bush(19.1,i-2.5);}
  }
  // Multi-blade 3D grass tuft (3 fanned curved blades per instance) so grass looks lush from both top-down and first-person.
  const blade=new T.BufferGeometry();
  const bPos=[],bCol=[],bIdx=[];
  const tuftAngles=[0,2.094,4.189];
  const tuftHeights=[1.0,0.84,0.92];
  const tuftBends=[0.52,0.44,0.48];
  tuftAngles.forEach((ang,ti)=>{
    const ca=Math.cos(ang),sa=Math.sin(ang),th=tuftHeights[ti],tb=tuftBends[ti];
    const ox=sa*0.18,oz=ca*0.18;
    const pts=[
      [-.55,0,0],[.55,0,0],
      [-.34,.55*th,.14*tb],[.34,.55*th,.14*tb],
      [0,th,tb]
    ];
    const base=ti*5;
    for(const [px,py,pz] of pts){
      bPos.push(px*ca-pz*sa+ox,py,px*sa+pz*ca+oz);
    }
    bCol.push(.20,.29,.16,.21,.34,.18,.62,.80,.46,.66,.86,.50,.96,1,.78);
    bIdx.push(base,base+1,base+2,base+2,base+1,base+3,base+2,base+3,base+4);
  });
  blade.setAttribute('position',new T.Float32BufferAttribute(bPos,3));
  blade.setAttribute('color',new T.Float32BufferAttribute(bCol,3));
  blade.setIndex(bIdx);blade.computeVertexNormals();
  const turfMat=new T.MeshLambertMaterial({side:T.DoubleSide,vertexColors:true});
  const wind={value:0};
  const ripple=(m,amount)=>{m.onBeforeCompile=shader=>{
    shader.uniforms.tideWind=wind;
    shader.vertexShader='uniform float tideWind;\n'+shader.vertexShader.replace('#include <begin_vertex>',
      '#include <begin_vertex>\n'+
      'vec3 root=instanceMatrix[3].xyz; float phase=dot(root.xz,vec2(.8,.61));'+
      'transformed.x+= '+amount+'*(sin(tideWind*1.58+phase)+.3*sin(tideWind*3.37+phase*2.18));');
  };m.customProgramCacheKey=()=>amount;};
  shapes.blade=blade;
  ripple(turfMat,'position.y*.54');
  const grassPalette=[0x668550,0x7d985a,0x9aa760,0xb4b572,0x557849,0x527658,0x819758];
  // 1) Ultra-dense courtyard lawn carpet inside the perimeter walls (zero bald patches)
  const yardTufts=compact?6800:14800;
  for(let i=0;i<yardTufts;i++){
    const x=rand()*24.4-4.7;
    const z=rand()*19.8-6.3;
    if(x>-.25&&x<15.25&&z>-.20&&z<10.20)continue;
    if(isPath(x,z))continue;
    const patch=(1+Math.sin(1.72*x+Math.sin(z*2))*Math.cos(z*2.81))*.5;
    const short=z<0&&z>-5.4&&x>-2&&x<14.4;
    const h=(short?.15:.22)+patch*(short?.18:.26);
    const c=pick(grassPalette);
    for(let j=0;j<3;j++){
      const a=j*2.1+rand()*1.4;
      put('blade',c,x+Math.sin(a)*rand()*.18,-.108,z+Math.cos(a)*rand()*.18,.045+rand()*.048,h*(.76+rand()*.48),h*(.85+rand()*.3),rand()*.18,a,.14-rand()*.28);
    }
  }
  // 2) Lush surrounding meadow outside the courtyard
  for(let i=0;i<(compact?5200:8500);i++){
    const fringe=i%2===0;
    const x=fringe?rand()*33-9:rand()*48-16;
    const z=fringe?rand()*29-11:rand()*46-21;
    if(x>-4.6&&x<19.6&&z>-6.2&&z<13.4)continue;
    const patch=(1+Math.sin(1.4*x+Math.sin(z*1.7))*Math.cos(z*2.1))*.5;
    const h=.22+patch*.23;
    const c=pick(grassPalette);
    for(let j=0;j<2;j++){
      const a=j*3.14+rand()*1.5;
      put('blade',c,x+Math.sin(a)*rand()*.24,-.108,z+Math.cos(a)*rand()*.24,.055+rand()*.055,h*(.78+rand()*.5),h,.2*rand(),a,.18-rand()*.36);
    }
  }
  for(let i=0;i<185;i++){
    const x=rand()*22-3.5,z=rand()*19-6.7;
    if(x>-.51&&x<15.52&&z>-5.34&&z<10.52)continue;
    if(z<0&&Math.abs(x-5.6)<1.45)continue;
    const s=.11+rand()*.22;
    ball(pick([0x999b89,0x84776d,0x778177]),x,-.08,z,s,s*.54,s*.74,rand()*.2,rand()*3);
    for(let j=0;j<5;j++){
      const a=j*1.257+rand()*.8,d=Math.sin(a),e=Math.cos(a);
      for(let k=0;k<7;k++)for(const sign of [-1,1]){
        const r=.054*k;
        put('leaf',k<4?0x5e9c45:0x9ac74d,x+.29+d*r,.02+.35*Math.sin(k*.34),z+r*e,.076,.09,.21-k*.014,-.27,a+sign*.96);
      }
    }
  }
  for(let i=0;i<1700;i++){
    const x=rand()*32-9,z=rand()*26-10;
    if(x>-.3&&x<15.3&&z>-.4&&z<10.35||z<0&&z>-4&&x>0&&x<14)continue;
    for(let j=0;j<4;j++)put('leaf',pick(leaf),x+j*.04,-.11,z,.051,.17,.19+rand()*.19,-1.24+rand()*.49,rand()*6.28);
    if(i%3===0)ball(pick([0xffe869,0xfffbea,0xff89ac]),x,.18,z,.08,.05,.075);
  }
  // Sea thrift, oxeye daisies and seed heads grow in separate drifts.
  const bronze=0x594435;
  for(let i=0;i<105;i++){
    const cx=rand()*30-7,cz=rand()*25-9;
    if(cx>-1&&cx<16&&cz>-5&&cz<11)continue;
    const species=i%3,petalColor=pick([0xf2cfca,0xc78286,0xd793a9]);
    for(let j=0;j<(compact?6:13);j++){
      const x=cx+rand()*1.9-.95,z=cz+rand()-.5;
      if(paved(x,z,.21)||Math.abs(x-5.6)<1.3||Math.hypot(x-17.4,z-4.6)<3||Math.hypot(x+2.55,z-6.3)<2.4)continue;
      const y=groundY(x,z),height=.28+rand()*.24+(species===2?.24:0);
      put('twig',0x78804e,x,y+height/2,z,.007,height,.007);
      if(species===2){
        for(let n=0;n<5;n++)put('leaf',0xd6bd87,x,y+height-.1+n*.025,z,.027,.035,.088,-.99,n*2.4);
      }else{
        floret(x,y+height,z,species===0?0xe4dbc6:petalColor,.041);
      }
    }
  }
  // Full 4-sided coastal villa courtyard perimeter wall (stone plinth + cream stucco + cedar cap + corner/gate lantern pillars)
  const wMinX=-4.8,wMaxX=19.8,wMinZ=-6.4,wMaxZ=13.6;
  const plinthC=0x9c9281,stuccoC=0xeadfc7,pillarCapC=0xbeb3a1;
  // A chamfered coping, recessed joints and broken courses give the wall a readable profile.
  const section=new T.Shape();
  section.moveTo(-.5,0);section.lineTo(.5,0);section.lineTo(.5,.68);
  section.lineTo(.39,1);section.lineTo(-.39,1);section.lineTo(-.5,.68);section.closePath();
  shapes.ashlar=new T.ExtrudeGeometry(section,{depth:1,bevelEnabled:false});
  shapes.ashlar.translate(0,0,-.5);
  const addWallSeg=(cx,cz,len,horiz)=>{
    const course=(kind,c,offset,y,w,h,d)=>put(kind,c,cx+(horiz?offset:0),y,cz+(horiz?0:offset),d,h,w,0,horiz?Math.PI/2:0);
    course('cube',stuccoC,0,.76,len,.90,.28);
    course('cube',0x716e64,0,.105,len,.44,.32);
    for(let row=0;row<2;row++){
      let start=-len/2;
      while(start<len/2){
        const end=Math.min(len/2,start+.48+rand()*.46);
        course('ashlar',pick([0x9c9486,0xb6ab98,0xbdb19d,0xa39b89]),(start+end)/2,row*.21-.1,end-start-.009,.207,.36+rand()*.026);
        start=end;
      }
    }
    course('ashlar',pillarCapC,0,.315,len,.065,.4);
    course('cube',bronze,0,1.21,len,.048,.34);
    const tiles=Math.ceil(len/.8);
    for(let i=0;i<tiles;i++)course('ashlar',pick([0x6e716e,0x686c6d,0x7b7e79]),len*((i+.5)/tiles-.5),1.23,len/tiles-.006,.088,.41);
  };
  const addPillar=(px,pz,withLamp)=>{
    box(plinthC,px,.17,pz,.48,.54,.48);
    put('ashlar',pillarCapC,px,.42,pz,.51,.077,.51);
    box(stuccoC,px,.90,pz,.40,1.02,.40);
    box(pillarCapC,px,1.45,pz,.50,.10,.50);
    if(withLamp){
      box(0x3a4c5a,px,1.56,pz,.22,.10,.22);
      const gl=part(scene,0xffe4a3,px,1.72,pz,.20,.22,.20);
      gl.material.emissive=new T.Color(0xffc76e);gl.material.emissiveIntensity=1.25;
      box(0x3a4c5a,px,1.86,pz,.28,.06,.28);
    }
  };
  // North (garden front) wall with welcoming gate opening at x = 4.3 .. 6.9
  addWallSeg((wMinX+4.3)/2,wMinZ,4.3-wMinX,true);
  addWallSeg((6.9+wMaxX)/2,wMinZ,wMaxX-6.9,true);
  // South (rear) wall
  addWallSeg((wMinX+wMaxX)/2,wMaxZ,wMaxX-wMinX,true);
  // West & East side walls
  addWallSeg(wMinX,(wMinZ+wMaxZ)/2,wMaxZ-wMinZ,false);
  addWallSeg(wMaxX,(wMinZ+wMaxZ)/2,wMaxZ-wMinZ,false);
  // Pillars along north/south & west/east + grand gate pillars with warm lanterns
  for(const px of [wMinX,-.4,4.3,6.9,11.2,15.5,wMaxX])addPillar(px,wMinZ,px===wMinX||px===wMaxX||px===4.3||px===6.9);
  for(const px of [wMinX,-.2,4.6,9.4,14.6,wMaxX])addPillar(px,wMaxZ,px===wMinX||px===wMaxX);
  for(const pz of [-2.2,2.2,6.4,10.2]){addPillar(wMinX,pz,false);addPillar(wMaxX,pz,false);}
  // Timber gate lintel over front courtyard entrance
  for(const side of [-1,1]){
    const x=5.6+side*1.08;
    box(bronze,x,1.01,wMinZ,.15,2.22,.21);
    box(0x39413f,x,.1,wMinZ,.17,.4,.23);
    box(wood,x-side*.22,1.86,wMinZ,.094,.66,.13,0,0,side*.785);
    for(const y of [.45,1.68,2.04])box(0x9e8155,x,y,wMinZ,.17,.042,.23);
  }
  box(wood,5.6,2.15,wMinZ,3.1,.14,.22);
  for(const side of [-1,1])box(0x44534e,5.6,2.27,wMinZ+side*.13,3.3,.05,.31,side*.28);
  for(let j=0;j<8;j++)put('stone',0xc1b49c,5.6,-.057,-2.52-j*.51,.53,.115,.31,0,rand()*.22);
  for(let k=0;k<10;k++)spray(4.2+k*.31,2.24,wMinZ,.20,k%2===0,18);
  // Vine centreline follows the inner stucco face. Each folded leaf starts on a stem.
  for(const cx of [-3.2,1.5,12.9,18.3]){
    for(let j=0;j<6;j++){
      const x=cx+j*.16,z=wMinZ+.156;
      let last=new T.Vector3(x,.32,z);
      for(let n=1;n<=10;n++){
        const tip=new T.Vector3(x+.046*Math.sin(j+n),.32+n*(.068+.019*Math.cos(j)),z);
        branch(last,tip,.009);
        put('ivy',pick(leaf),tip.x,tip.y,z,.105,.065,.136,.89,n%2?1.21:-1.21);
        last=tip;
      }
    }
  }
  for(let i=0;i<22;i++){
    const x=i*.64-.5,pz=-1.9+Math.sin(x*.63)*.32;
    put('stone',pick([0xc0a98d,0xd5c7ac,0xbca189]),x,-.063,pz,.29+rand()*.055,.123,.32+rand()*.19,0,rand()*3);
    // Warm pebble edging along the stepping-stone path
    for(const s of [-1,1])if(i%2===0)put('stone',pick([0xb39f86,0xc9bba2]),x+.18*s,-.075,pz+s*(.42+rand()*.09),.11,.08,.09,0,rand()*3);
  }
  for(let i=0;i<3;i++)put('stone',0xffe0be,5.58+rand()*.16,-.06,-.38-i*.55,.51,.12,.28);
  // Entrance wooden floral pergola archway over the stepping-stone doorway
  for(const sx of [-1,1]){
    put('post',wood,5.6+sx*.88,1.18,-2.15,.10,2.45,.10);
    for(let k=0;k<12;k++)spray(5.6+sx*.86,.3+k*.18,-2.15,.18,k%3===0,18);
  }
  box(wood,5.6,2.42,-2.15,2.15,.12,.14);
  for(let k=0;k<10;k++)spray(4.65+k*.21,2.52,-2.15,.22,k%2===0,24);
  // Stone pads meet the lawn at -0.105 and the model feet at zero.
  for(const p of props){
    const nx=Math.ceil(p.w/.48),nz=Math.ceil(p.d/.48);
    const dx=(p.w+.18)/nx,dz=(p.d+.18)/nz;
    for(let i=0;i<nx;i++)for(let j=0;j<nz;j++)
      put('slab',[0x97877a,0xaf9e88,0xa39486][(i+2*j)%3],p.x+(i-(nx-1)*.5)*dx,-.063,p.z+(j-(nz-1)*.5)*dz,dx-.006,.126,dz-.006);
  }
  // Low stone path bollards with warm glowing lantern cores
  for(const [lx,lz] of window.gardenPosts){
    put('post',0x465864,lx,.22,lz,.12,.46,.12);
    put('post',0x364652,lx,.54,lz,.18,.06,.18);
    const glow=part(scene,0xffe19c,lx,.46,lz,.11,.13,.11);
    glow.material.emissive=new T.Color(0xffc76e);glow.material.emissiveIntensity=1.2;
  }
  // Solid timber frame and pendulum, sharing a pivot with the seated actor.
  anchor=[-.4,-3.21];
  for(const x of [-1.62,.82])for(const sign of [-1,1])
    put('post',wood,x,1.23,-3.21+sign*.2,.112,2.69,.112,-sign*.15);
  box(wood,-.4,2.52,-3.21,2.92,.19,.2);
  for(let i=0;i<18;i++)spray(i*.15-1.68,2.58,-3.23,.19,i%4===0,39);
  for(const x of [-1.62,.82]){
    for(let j=0;j<15;j++)spray(x+Math.sin(j)*.09,.13+j*.17,-3.21-.4+j*.026,.135,j%6===2,23);
  }
  const pivot=new T.Group();pivot.position.set(-.4,2.49*1.15,-3.21);pivot.scale.setScalar(1.15);scene.add(pivot);
  function part(parent,c,x,y,z,w,h,d){
    const o=new T.Mesh(shapes.cube,new T.MeshStandardMaterial({color:new T.Color(c).convertSRGBToLinear(),roughness:.81}));
    o.receiveShadow=true;
    o.position.set(x,y,z);o.scale.set(w,h,d);parent.add(o);return o;
  }
  for(const x of [-.75,.75]){
    for(const sign of [-1,1]){
      const rope=part(pivot,0xbba278,x,-1,.105*sign,.023,2.03,.023);
      rope.rotation.x=-sign*.106;
      part(pivot,bronze,x,-1.93,.20*sign,.057,.12,.055);
    }
    part(pivot,bronze,x,-2.055,0,.082,.09,.61);
  }
  for(let j=-2;j<=2;j++)part(pivot,j%2?0x985832:0xb77744,0,-2,.118*j,1.69,.07,.11);

  anchor=[8,-3.4];
  const bulbs=[],lights=[];
  for(const x of [7,9]){
    put('post',0x39596b,x,.72,-3.4,.09,1.58,.09);
    put('post',0x39596b,x,1.95,-3.4,.32,.21,.32);
    box(0x436174,x,1.43,-3.4,.43,.08,.43);
    bulbs.push(part(scene,0xffde94,x,1.65,-3.4,.31,.38,.31));
    for(const side of [-1,1])for(const edge of [-1,1])
      box(0x3b3931,x+side*.158,1.66,-3.4+edge*.158,.026,.4,.026);
    const light=new T.PointLight(0xffc577,1.8,4.2,1.6);
    light.position.set(8+(x-8)*1.15,1.41,-3.4);scene.add(light);lights.push(light);
  }
  for(let i=0;i<12;i++){
    const x=7+i/5.5,y=1.62+.26*((x-8)**2);
    box(0x70503c,x,y,-3.4,.202,.018,.018,0,0,(x-8)*.5);
    if(i%2)bulbs.push(part(scene,0xffeac0,x,y-.068,-3.4,.082,.111,.082));
  }
  for(const bulb of bulbs){
    bulb.position.x=8+(bulb.position.x-8)*1.15;bulb.position.y*=1.15;bulb.scale.multiplyScalar(1.15);
  }
  anchor=null;
  const {x:bx,z:bz,w:bw,d:bd}=bed;
  for(const sign of [-1,1]){
    put('timber',0xf6e3cd,bx,.135,bz+sign*(bd-.064)/2,bw,.48,.064);
    put('timber',0xe3cfb8,bx+sign*(bw-.064)/2,.135,bz,.064,.48,bd-.128);
  }
  function plantBox(p,soil,rows,cols,interactive){
    put('soil',0x493628,p.x,soil-.07,p.z,p.w-.13,.14,p.d-.13);
    for(let i=0;i<rows*cols;i++){
      const x=p.x+((i%cols+.5)/cols-.5)*(p.w-.21)+.048*(rand()-.5);
      const z=p.z+((Math.floor(i/cols)+.5)/rows-.5)*(p.d-.21)+.058*(rand()-.5);
      const h=.17+rand()*.25,top=soil+h;
      put('stem',0x566340,x,soil+h/2-.005,z,.008,h+.01,.008);
      for(let j=0;j<6;j++)put('ivy',pick([0x45583b,0x63734a,0x788455]),x,soil+h*(.08+j*.13),z,.078,.063,.119,-.46,j*2.4+i);
      const tint=pick([0xbd9982,0xdbccb1,0x997676]);
      if(!interactive){floret(x,top,z,tint,.05);continue;}
      put('flowers',0xb59853,x,top,z,.021,.019,.021);
      for(let j=0;j<5;j++){
        const a=j*1.25664;
        put('flowers',tint,x+.028*Math.sin(a),top,z+.028*Math.cos(a),.021,.014,.034,-.37,a);
      }
    }
  }
  shapes.stem=shapes.twig;
  inPlanter=true;
  plantBox(planter,planter.h-.064,2,5,false);
  plantBox(bed,.326,3,8,true);
  inPlanter=false;
  const blooms=batches.flowers.map(([m])=>m);
  // Understorey beyond the walking area. Share the existing wind and LOD batches.
  for(const [x,z,s,pinkTips] of [[-5,6,.93,0],[-2,-7,1.04,1],[3.25,-9,.71,0],
      [10.6,-7.8,1.17,0],[15.5,-7,.84,1],[18.1,5,1.19,0],[17.8,9,.88,1],[6.4,13,.97,0],[10,13.7,1.21,1]]){
    const fork=new T.Vector3(x+.13*s,1.1*s,z-.15*s);
    branch(new T.Vector3(x,-.14,z),fork,.12*s);
    for(let i=0;i<11;i++){
      const a=i*2.4+rand()*.4,r=s*(1.08-i*.068);
      const tip=fork.clone().add(new T.Vector3(Math.cos(a)*r,(.32+i*.14)*s,Math.sin(a)*r));
      branch(fork,tip,(.055-i*.002)*s);
      spray(tip.x,tip.y-.2*s,tip.z,.69*s,false,compact?25:40);
      spray(tip.x+.21*s,tip.y+.08*s,tip.z,.46*s,pinkTips&&i>3,compact?14:24);
    }
  }
  // Drift planting, with low grasses nearest the path and taller blooms at the back.
  for(const [cx,cz,width,depth] of [[2,-.88,2.1,.27],[9.4,-.77,2.4,.19],[14,-1,1,.28],
      [4.7,-4.6,1.44,.72],[10.5,-5.1,1.8,.53],[-1.9,5,.42,4.7],[16.7,5,.55,4.9],[7,11.6,6.6,.53]]){
    const tint=pick([0xcbad80,0x968c99,0xb68f86,0xe0d3b8]);
    for(let i=0;i<(compact?65:138);i++){
      const angle=rand()*6.283,r=Math.sqrt(rand());
      const x=cx+Math.cos(angle)*r*width,z=cz+Math.sin(angle)*r*depth;
      if(paved(x,z,.2)||z<0&&Math.abs(z+1.9-Math.sin(x*.63)*.32)<.65)continue;
      const height=(.24+rand()*.21)*(1-.42*r);
      for(let j=0;j<6;j++){
        const a=j*2.4+rand();
        put('blade',pick([0x629a51,0x85b859,0xabc871]),x+Math.sin(a)*.08,-.115,z+Math.cos(a)*.08,.035,height*(.7+rand()*.55),height,.2,a,.18);
      }
      if(i%3)continue;
      const y=height+.035;
      put('twig',0x538445,x,(y-.12)/2,z,.009,y+.12,.009);
      floret(x,y,z,tint,.04);
    }
  }

  // ── 1. 东侧锦鲤莲花池塘 + 暖木拱桥（阳台与客厅窗外美景） ──
  const pondX=17.4,pondZ=4.6;
  const pondWater=new T.Mesh(new T.CircleGeometry(1,28),
    new T.MeshStandardMaterial({color:0x416364,bumpMap:finish.ripples,bumpScale:.008,envMapIntensity:.62,roughness:.21,metalness:.12,emissive:0x103542,emissiveIntensity:.28}));
  pondWater.rotation.x=-Math.PI/2;pondWater.scale.set(1.55,2.45,1);pondWater.position.set(pondX,-.04,pondZ);
  pondWater.receiveShadow=true;scene.add(pondWater);
  for(let i=0;i<28;i++){
    const a=i/28*6.283;
    put('stone',pick([0x9f998c,0xb8b0a0,0x857f74]),pondX+Math.cos(a)*1.58,-.05,pondZ+Math.sin(a)*2.46,.28+rand()*.16,.14+rand()*.08,.26+rand()*.14,0,rand()*3);
  }
  for(const [lx,lz,r,fl] of [[-.55,-.9,.24,1],[.45,-.6,.22,0],[-.3,.4,.26,1],[.6,.7,.2,1],[-.6,1.1,.23,0],[.2,-1.3,.19,0],[.15,1.25,.24,1],[-.1,-.2,.18,0]]){
    put('stone',0x3d7c48,pondX+lx,-.025,pondZ+lz,r,.022,r,0,rand()*3);
    if(fl)for(let k=0;k<6;k++)put('leaf',pick([0xffd7e5,0xfff6f8,0xffa8c5]),pondX+lx,.02,pondZ+lz,.068,.062,.082,-.35,k*1.047);
  }
  const koiMeshes=[];
  for(const [kx,kz,ka,kc] of [[.1,-.45,.5,0xff7638],[-.4,.85,2.1,0xffe4c4],[.35,.2,-1.2,0xff592b]]){
    const km=new T.Group();
    const body=new T.Mesh(shapes.ball,new T.MeshStandardMaterial({color:kc,roughness:.42}));
    body.scale.set(.048,.036,.145);
    km.add(body);
    const finMat=new T.MeshLambertMaterial({color:0xf8d7b6,side:T.DoubleSide});
    const tail=new T.Group();
    tail.position.z=-.107;
    km.add(tail);
    for(const side of [-1,1]){
      const fluke=new T.Mesh(shapes.leaf,finMat);
      fluke.scale.set(.054,.025,.098);fluke.rotation.y=Math.PI+side*.42;tail.add(fluke);
      const fin=new T.Mesh(shapes.leaf,finMat);
      fin.position.set(.028*side,0,.026);fin.scale.set(.045,.018,.071);fin.rotation.y=side*2.16;
      km.add(fin);
    }
    km.userData.tail=tail;
    km.position.set(pondX+kx,-.022,pondZ+kz);km.rotation.y=ka;
    scene.add(km);koiMeshes.push({m:km,ph:ka,rx:.55+rand()*.35,rz:1.05+rand()*.45,sp:.38+rand()*.22});
  }
  // 星空篝火石灶动态跳动火焰（西侧草坪）
  const fx0=hearth.x,fz0=hearth.z,flames=[];
  for(let i=0;i<6;i++){
    const a=i*Math.PI/3;
    put('post',i%2?0x4d291d:0x362322,fx0+.07*Math.cos(a),.123+.014*i,fz0+.07*Math.sin(a),.045,.46,.045,0,-a,1.43);
  }
  const firelight=new T.PointLight(0xff983d,2,5.8,1.65);
  scene.add(firelight);
  let fed=-100;
  // Bend tapered rings independently, keeping the roots anchored to the logs.
  for(let i=0;i<9;i++){
    const geo=new T.CylinderGeometry(.004,1,1,9,8);
    geo.translate(0,.5,0);
    const mesh=new T.Mesh(geo,new T.MeshBasicMaterial({
      color:i<5?0xff5514:0xffdf76,transparent:true,opacity:i<5?.68:.95,depthWrite:false
    }));
    const a=i*2.4,r=i===0?0:i<5?.13:.086;
    mesh.position.set(fx0+r*Math.cos(a),.22,fz0+r*Math.sin(a));
    mesh.renderOrder=i<5?2:1;
    scene.add(mesh);flames.push({mesh,base:geo.attributes.position.array.slice()});
  }
  const embers=new T.InstancedMesh(new T.OctahedronGeometry(1),new T.MeshBasicMaterial({color:0xffb339}),72);
  embers.frustumCulled=false;scene.add(embers);
  function burn(t){
    const age=Math.max(0,t-fed),boost=Math.exp(-age*1.18);
    const clock=reduced.matches?0:t;
    flames.forEach(({mesh,base},i)=>{
      const phase=clock*(6+i*.37)+i*2.4;
      const radius=(i<5?.145:.094)*(1+.18*boost);
      mesh.scale.set(radius,(i===0?.72:i<5?.48:.37)*(1+.95*boost+.14*Math.sin(phase)),radius);
      const p=mesh.geometry.attributes.position;
      for(let j=0;j<p.count;j++){
        const y=p.getY(j),bend=y*y;
        p.setX(j,base[j*3]+bend*.66*Math.sin(phase-y*4));
        p.setZ(j,base[j*3+2]+bend*.48*Math.cos(phase*.83-y*3));
      }
      p.needsUpdate=true;
    });
    firelight.position.set(fx0+.047*Math.sin(clock*8),.68+.3*boost,fz0);
    firelight.intensity=(2.3+.24*Math.sin(clock*13)+.15*Math.cos(clock*19))*(1+2*boost);
    firelight.color.setRGB(1,.32-.11*boost,.065-.04*boost);
    embers.visible=!reduced.matches;
    embers.count=age<1.4?72:24;
    for(let i=0;i<embers.count;i++){
      const burst=i>=24,u=burst?age/1.4:(clock*(.51+i*.013)+i*.618)%1;
      const a=i*2.4+u*1.7,r=.08+u*(burst?.71:.29);
      tmp.position.set(fx0+r*Math.sin(a),.36+u*(1+i%7*.14)+(burst?.52*Math.sin(u*3.14):0),fz0+r*Math.cos(a));
      tmp.rotation.set(0,a,.28*Math.sin(a));
      tmp.scale.set(.012,.032,.012).multiplyScalar(1-u);
      tmp.updateMatrix();embers.setMatrixAt(i,tmp.matrix);
    }
    embers.instanceMatrix.needsUpdate=true;
  }
  // 跨池小拱桥
  const arc=t=>.035+.32*(1-t*t);
  for(let i=0;i<=16;i++){
    const t=(i-8)/8,bx=pondX+t*1.72,by=arc(t),slope=Math.atan(-.64*t/1.72);
    box(pick([0x855237,0x946343,0x8b593c]),bx,by,pondZ,.208/Math.cos(slope),.064,1.08,0,0,slope);
    for(const side of [-1,1]){
      const z=pondZ+side*.465;
      if(i%4===0){
        put('post',wood,bx,by+.32,z,.047,.84,.047);
        put('post',0x48554f,bx,by+.75,z,.059,.064,.059);
      }
      if(i%4!==0)put('post',wood,bx,by+.36,z,.019,.67,.019);
      if(i===16)continue;
      const mid=t+1/16,angle=Math.atan(-.64*mid/1.72);
      for(const level of [-.08,.42,.69])
        box(level<0?bronze:wood,bx+.1075,arc(mid)+level,z,.22/Math.cos(angle),level<0?.115:.045,.068,0,0,angle);
    }
  }

  // ── 2. 西侧藤蔓木凉亭（卧室西窗外童话观景角） ──
  const gzX=-2.55,gzZ=6.3;
  box(0xd9cdb8,gzX,-.055,gzZ,2.55,.19,2.55);
  for(let i=-5;i<=5;i++)box(i%2?0xc6a77e:0xd0b58e,gzX+i*.22,.054,gzZ,.214,.03,2.43);
  for(const side of [-1,1]){
    box(wood,gzX,.055,gzZ+side*1.24,2.5,.05,.067);
    box(wood,gzX+side*1.24,.055,gzZ,.067,.05,2.43);
    box(0xb6ac99,gzX+side*1.42,-.049,gzZ,.29,.118,1.35);
  }
  for(const sx of [-1,1])for(const sz of [-1,1]){
    put('post',wood,gzX+sx*1.08,1.15,gzZ+sz*1.08,.095,2.35,.095);
    for(let k=0;k<8;k++)spray(gzX+sx*1.08,.35+k*.22,gzZ+sz*1.08,.18,k%3===0,14);
  }
  shapes.hipRoof=new T.CylinderGeometry(.085,1,1,4,1,false,Math.PI/4);
  for(const side of [-1,1]){
    box(wood,gzX,2.32,gzZ+side*1.08,2.72,.16,.14);
    box(wood,gzX+side*1.08,2.32,gzZ,.14,.16,2.72);
    for(const end of [-1,1]){
      box(bronze,gzX+side*.86,2.10,gzZ+end*1.08,.10,.64,.096,0,0,side*.78);
      put('ashlar',0xbeb6a4,gzX+side*1.08,.03,gzZ+end*1.08,.28,.24,.28);
    }
  }
  put('hipRoof',0x485b5b,gzX,2.93,gzZ,2.16,1.07,2.16);
  for(const side of [-1,1])for(const end of [-1,1])
    branch(new T.Vector3(gzX+side*1.53,2.398,gzZ+end*1.53),new T.Vector3(gzX+side*.13,3.47,gzZ+end*.13),.045);
  put('post',bronze,gzX,3.51,gzZ,.18,.088,.18);
  for(const s of [-1,1])box(wood,gzX+s*.57,.215,gzZ-.62,.095,.36,.39);
  for(let plank=-1;plank<=1;plank++)box(0xab734d,gzX,.42,gzZ-.62+plank*.14,1.45,.063,.126);
  const gzLamp=part(scene,0xffe4a0,gzX,2.02,gzZ,.2,.24,.2);
  gzLamp.material.emissive=new T.Color(0xffc970);gzLamp.material.emissiveIntensity=1.2;
  bulbs.push(gzLamp);

  // ── 3. 北门外石板林荫大道 + 奶油蓝复古邮箱 + 路灯 + 指路牌 ──
  for(let i=0;i<14;i++){
    const z=-6.9-i*.82,x=laneX(z),base=groundY(x,z);
    put('stone',pick([0xcabaa0,0xd9ccb4,0xb7a68e ]),x,base+.043,z,.48+rand()*.14,.11,.36+rand()*.1,0,rand()*2);
    if(i%3===1){
      const side=i%2?1:-1,lx=x+side*1.55;
      put('post',0x364a59,lx,1.05,z,.075,2.15,.075);
      box(0x2c3c49,lx,2.15,z,.28,.07,.28);
      const sl=part(scene,0xffe6a8,lx,1.98,z,.20,.26,.20);
      sl.material.emissive=new T.Color(0xffc76e);sl.material.emissiveIntensity=1.15;
      bulbs.push(sl);
    }
  }
  // 门旁奶油蓝海边复古邮箱
  put('post',wood,7.55,.52,-6.85,.07,1.08,.07);
  box(0x6c9eb8,7.55,1.08,-6.85,.34,.26,.48);
  box(0xf4ead8,7.55,1.22,-6.85,.36,.06,.50);
  // 门旁木质指路牌
  put('post',wood,3.65,.78,-6.95,.075,1.6,.075);
  box(0xf4ead8,3.92,1.38,-6.95,.72,.22,.05,0,.15);
  box(0xe6c387,3.45,1.12,-6.95,.64,.20,.05,0,-.18);

  // ── 4. 多层次不同树种：地中海高挑丝柏 + 金秋银杏树（打破单一圆树） ──
  const cypress=(cx,cz,h)=>{
    put('post',0x624030,cx,h*.2,cz,.12,h*.45,.12);
    for(let k=0;k<7;k++){
      const t=k/6,r=(.58-t*.44)*h*.28;
      spray(cx,h*(.26+t*.68),cz,Math.max(.18,r),false,compact?18:32);
    }
  };
  for(const [cx,cz,h] of [[-5.6,-6.2,4.4],[20.4,-6.1,4.6],[2.1,-7.6,2.6],[9.1,-7.6,2.8],[-5.5,13.4,4.5],[20.3,13.5,4.3],[20.8,0.6,4.2],[-5.8,1.2,4.0]]){
    cypress(cx,cz,h);
  }
  const goldLeaf=[0xd99b38,0xebb74e,0xf7cf6b,0xffe28a];
  for(const [gx,gz,gs] of [[18.6,-7.4,1.08],[-7.6,8.2,1.15],[15.2,14.8,1.05],[-2.2,14.6,1.12]]){
    put('post',0x6e4734,gx,gs*.85,gz,.16*gs,gs*1.75,.16*gs);
    for(let b=0;b<6;b++){
      const a=b*1.05,rx=gx+Math.cos(a)*.75*gs,rz=gz+Math.sin(a)*.75*gs,ry=(1.65+rand()*.65)*gs;
      for(let j=0;j<42;j++){
        const aa=rand()*6.283,rr=Math.sqrt(rand())*.72*gs;
        put('sprig',pick(goldLeaf),rx+Math.cos(aa)*rr,ry+rand()*.45*gs,rz+Math.sin(aa)*rr,.34*gs,.34*gs,.42*gs,rand()-.4,aa,rand()-.5);
      }
    }
  }

  // ── 5. 南侧后院阳光菜园 + 薰衣草紫与天蓝绣球花海带 ──
  for(const px of [4.2,10.2]){
    box(0x8e5739,px,.22,12.15,2.2,.44,.92);
    box(0x4b3526,px,.42,12.15,2.0,.06,.74);
    for(let r=0;r<2;r++)for(let c=0;c<6;c++){
      const vx=px-.8+c*.32,vz=11.98+r*.34;
      spray(vx,.48,vz,.16,false,10);
      if((r+c)%2===0)ball(pick([0xffd966,0xff829c,0xb89eff]),vx,.60,vz,.055,.05,.055);
    }
  }
  for(const [lx,lz,w,d,col] of [[1.4,12.6,3.2,.7,0x9d86e8],[7.2,12.7,3.0,.6,0x86c8f5],[13.6,12.5,3.2,.7,0xf59cc0],[-3.8,2.5,.7,4.2,0xa28ef0],[18.6,9.2,.7,3.5,0x8cccf5]]){
    for(let i=0;i<60;i++){
      const fx=lx+(rand()-.5)*w,fz=lz+(rand()-.5)*d,fy=.14+rand()*.24;
      put('twig',0x46783d,fx,(fy-.12)*.5,fz,.01,fy+.12,.01);
      floret(fx,fy,fz,col,.04);
    }
  }

  // ── 6. 远方海湾水天一线 + 远景海岸小灯塔剪影 + 童话许愿井 + 海边观星望远镜木台 ──
  // 西北庭院童话石砌许愿井（带木桶与斜顶瓦棚）
  const wx=-2.8,wz=-4.1;
  put('stone',0xc5b8a3,wx,.32,wz,.72,.68,.72);
  put('stone',0x3d8299,wx,.62,wz,.56,.06,.56);
  for(const s of [-1,1])put('post',wood,wx+s*.62,1.02,wz,.075,1.42,.075);
  box(0x9a563c,wx,1.76,wz,1.65,.12,.92,.28,0,0);
  box(0x8a4a33,wx,1.88,wz,1.52,.10,.46);
  put('post',0xb67b4d,wx,1.22,wz,.035,1.18,.035,0,0,Math.PI/2);
  put('stone',0x8c5636,wx,.92,wz,.16,.24,.16);
  // 东北花园观星望远镜木露台（面向大海与远方灯塔）
  const tx=15.6,tz=-4.8;
  for(let i=0;i<14;i++)put('timber',i%3?0xc1ab97:0xbda18b,tx,.012,tz+(i-6.5)*2.2/14,2.2,.236,2.2/14-.005);
  for(const sx of [-1,1])for(const sz of [-1,1])put('post',wood,tx+sx*.98,.48,tz+sz*.98,.06,.78,.06);
  box(0xc88d5c,tx,.82,tz-.98,2.04,.06,.06);
  put('post',0x2c3844,tx,.52,tz,.04,1.05,.04);
  put('post',0xe6c37a,tx,1.08,tz,.065,.95,.065,1.15,0,0);
  const baySea=new T.Mesh(new T.PlaneGeometry(110,24),
    new T.MeshStandardMaterial({color:0x4b8fb8,roughness:.22,metalness:.28,emissive:0x133552,emissiveIntensity:.22}));
  baySea.rotation.x=-Math.PI/2;baySea.position.set(7.5,.12,-40);scene.add(baySea);
  put('post',0xf7f2e8,22,2.4,-33,.65,5.2,.65);
  box(0xc9524c,22,4.8,-33,1.5,.55,1.5);
  const farBeacon=part(scene,0xfff0b0,22,5.3,-33,.75,.75,.75);
  farBeacon.material.emissive=new T.Color(0xffd275);farBeacon.material.emissiveIntensity=1.6;
  bulbs.push(farBeacon);
  const paving=new T.MeshStandardMaterial({map:finish.stoneTop,bumpMap:finish.grain,bumpScale:.017,roughnessMap:finish.grain,roughness:.86});
  const boards=new T.MeshStandardMaterial({map:finish.timber,bumpMap:finish.timber,bumpScale:.012,roughness:.74});
  const bark=new T.MeshStandardMaterial({map:finish.grain,bumpMap:finish.grain,bumpScale:.026,roughness:.93});
  const surfaces={bark,timber:boards,soil:new T.MeshStandardMaterial({map:finish.grain,bumpMap:finish.grain,bumpScale:.045}),slab:paving,stone:paving,ashlar:paving,sprig:canopy,blade:turfMat};
  const material=new T.MeshLambertMaterial(),leaves=new T.MeshLambertMaterial({side:T.DoubleSide});
  shapes.flowers=shapes.floret;
  ripple(canopy,'position.z*position.z*.105');
  ripple(leaves,'position.z*.092');
  const meshes={};
  for(const [k,items] of Object.entries(batches)){
    const cells=new Map(),chunk=k==='sprig'||k==='leaf'||k==='blade'?7:12;
    for(const item of items){
      const m=item[0].elements;
      const key=k==='flowers'?0:Math.floor(m[12]/chunk)+','+Math.floor(m[14]/chunk);
      if(!cells.has(key))cells.set(key,[]);
      cells.get(key).push(item);
    }
    for(const subset of cells.values())meshes[k]=batch(k,subset,surfaces[k]||(['leaf','ivy'].includes(k)?leaves:material));
    delete batches[k];
  }
  const halo=document.createElement('canvas');halo.width=halo.height=128;
  const brush=halo.getContext('2d'),falloff=brush.createRadialGradient(64,64,0,64,64,64);
  for(const [at,c] of [[0,'#fffcef'],[.21,'#ffd78582'],[.62,'#ffb25621'],[1,'#ff883300']])falloff.addColorStop(at,c);
  brush.fillStyle=falloff;brush.fillRect(0,0,128,128);
  const glow=new T.SpriteMaterial({map:new T.CanvasTexture(halo),transparent:true,depthWrite:false,blending:T.AdditiveBlending});
  for(const lamp of bulbs){
    const aura=new T.Sprite(glow);
    aura.scale.setScalar(lamp.scale.y*3.4);aura.position.copy(lamp.position);scene.add(aura);
  }
  const sparkle=new T.InstancedMesh(new T.IcosahedronGeometry(1,0),new T.MeshBasicMaterial({color:0xfff289}),33);
  sparkle.frustumCulled=false;scene.add(sparkle);
  const petalMat=new T.MeshLambertMaterial({color:0xffffff,side:T.DoubleSide});
  const petals=new T.InstancedMesh(shapes.petal,petalMat,72);
  for(let i=0;i<72;i++)petals.setColorAt(i,color.setHex(pick(blossomColors)).convertSRGBToLinear());
  const drops=new T.InstancedMesh(shapes.ball,new T.MeshBasicMaterial({color:0x9eeaff}),38);
  petals.frustumCulled=drops.frustumCulled=false;scene.add(petals,drops);
  const spots={
    swing:{label:'荡秋千',at:[-.4,-2.32],anchor:[-.4,3.35,-3.21],size:[3.3,3.12,1.2]},
    tree:{label:'摇花树',at:[3.26,-3],anchor:[2.4,4.25,-3.5],size:[2.8,4,2.3]},
    lamp:{label:'庭院灯',at:[8,-2.71],anchor:[8,2.64,-3.4],size:[2.86,2.36,.62]},
    water:{label:'浇花',at:[bx,bz+1.03],anchor:[bx,1.58,bz],size:[bw,1.05,bd]}
  };
  for(const obj of Object.values(spots)){
    obj.at=obj.at.map(v=>v*scale);
    for(const i of [0,2]){obj.anchor[i]*=scale;obj.size[i]*=scale;}
  }
  const targets=Object.entries(spots).map(([id,{anchor:[x,,z],size:[w,h,d]}])=>{
    const o=new T.Mesh(shapes.cube);o.position.set(x,h/2,z);o.scale.set(w,h,d);
    o.updateMatrixWorld();o.userData.id=id;return o;
  });
  let lit=null,manual=null,shake=-10,water=-20,push=-20;
  let phase=0,velocity=0,last=performance.now()/1000,stage=0,bloom=-.01,caught=false;
  const canCatch=t=>!caught&&t-shake<5;
  function label(id){
    if(id==='tree'&&canCatch(performance.now()/1000))return '接花瓣';
    if(id==='water'&&stage)return ['','再浇一点','最后一点','看看花'][stage];
    if(id==='swing'&&performance.now()/1000-push<18)return '再推一下';
    return spots[id].label;
  }
  function act(id){
    const t=performance.now()/1000;
    if(id==='tree'){
      if(canCatch(t)){
        caught=true;
        parent.Tide?.rememberDay('petal');
        return quip('接到了！给我，我帮你夹书里。','这片归你。下一片…我要那片粉的！','嘿，我还以为你接不到呢。');
      }
      caught=false;shake=t;
    }
    if(id==='water'){
      if(stage===3)return quip('停停停，再浇就能养我啦。','够啦，放过我的花嘛。','你是真想在这儿养鱼啊？');
      if(t-water<.6)return '慢一点，让它喝完这一口～';
      water=t;stage++;
      if(stage===1)return quip('旁边那朵小的也要哦。','诶，往左一点，那边还没浇到。');
      if(stage===2)return quip('动了动了，你看见没？','它是不是偷偷开了一点呀。');
      parent.Tide?.rememberDay('bloom');
    }
    if(id==='swing'){
      const again=t-push<18;
      push=t;velocity=Math.sign(velocity||1)*Math.min(.99,Math.abs(velocity)+.63);
      if(again)return Math.abs(velocity)>.87
        ?quip('等、等下！刚才那下不算！','脚尖都快碰到花了，再轻一点。','没怕！我就是…想抓紧一点。')
        :quip('刚刚好。再来一次嘛。','你别松手啊，我没偷看。','再高一点点？这次真的就一点点。');
    }
    if(id==='lamp')manual=!lit;
    if(id==='lamp')return manual?quip('嗯？刚刚是不是看见我脸红了…','这下看清你在偷笑了。'):quip('还好你在旁边。','你站近点嘛。');
    if(id==='tree')return quip('快伸手！有一片往你那边飘了。','接一片给我嘛～','哎呀，掉我头发上了没？');
    if(id==='water')return quip('那朵歪脑袋的，我好喜欢。','嘿嘿，咱俩养活了。');
    return quip('再高点，我才不怕。','你推嘛，轻一点点哦。','我抓好啦。三、二…欸还没数完！');
  }
  // One draw call for precipitation. Positions are in the same local metres as
  // the deck and walls. Reject the roof footprint for the open dollhouse view.
  const capacity=compact?630:1550;
  const paths=Array.from({length:capacity},()=>[rand()*26-5.5,rand()*22-6.5,rand(),rand()]);
  const field=new T.BufferGeometry(),flakes=new T.BufferGeometry();
  const streaks=new T.BufferAttribute(new Float32Array(capacity*6),3);
  const points=new T.BufferAttribute(new Float32Array(capacity*3),3);
  field.setAttribute('position',streaks);flakes.setAttribute('position',points);
  // Bright leading drop and dim trailing tip make the direction legible at low FPS.
  const trail=new Float32Array(capacity*6);
  for(let i=0;i<trail.length;i+=6)trail.set([1,1,1,.12,.14,.19],i);
  field.setAttribute('color',new T.BufferAttribute(trail,3));
  const rain=new T.LineSegments(field,new T.LineBasicMaterial({color:0xc0deec,vertexColors:true,transparent:true,opacity:.36,depthWrite:false}));
  const flakeSprite=document.createElement('canvas');flakeSprite.width=flakeSprite.height=48;
  const flakeBrush=flakeSprite.getContext('2d'),flakeHalo=flakeBrush.createRadialGradient(24,24,0,24,24,24);
  flakeHalo.addColorStop(0,'white');flakeHalo.addColorStop(.37,'#ffffffea');flakeHalo.addColorStop(1,'#ffffff00');
  flakeBrush.fillStyle=flakeHalo;flakeBrush.fillRect(0,0,48,48);
  const snow=new T.Points(flakes,new T.PointsMaterial({color:0xf1f6fe,map:new T.CanvasTexture(flakeSprite),size:.078,transparent:true,opacity:.79,depthWrite:false}));
  rain.frustumCulled=snow.frustumCulled=false;
  scene.add(rain,snow);
  let previousTime,weatherTime=0,priorAir;
  const previousDrop=new Float64Array(capacity*3);
  function screenY(x,y,z){
    const m=projection.elements;
    const w=m[3]*x*scale+m[7]*y+m[11]*z*scale+m[15];
    return w>0?(m[1]*x*scale+m[5]*y+m[9]*z*scale+m[13])/w:NaN;
  }
  function precipitation(now,air){
    const dt=air===priorAir?Math.min(.1,Math.max(0,now-previousTime)):0;
    previousTime=now;priorAir=air;
    const t=weatherTime+=dt;
    rain.visible=air==='rain'&&!reduced.matches;
    snow.visible=air==='snow'&&!reduced.matches;
    if(!rain.visible&&!snow.visible)return;
    const wet=rain.visible;
    let n=0,index=0;
    for(const [a,b,q,v] of paths){
      // Three.js is Y-up. Spawn at the top and wrap only after ground contact.
      const age=q+t*(wet?.72+.26*v:.103+.07*v);
      const cycle=Math.floor(age),phase=age-cycle;
      const y=8*(1-phase);
      // Start each new fall in a different column, never jump straight back up.
      const x=(a+5.5+cycle*9.87)%26-5.5+(wet?.095*y:.15*Math.sin(t*1.31+q*77)+.05*y);
      const z=(b+6.5+cycle*8.31)%22-6.5+(wet?0:.08*Math.cos(t+v*36));
      // Reproject both samples through the current camera to isolate precipitation
      // from camera motion. Steep views can turn lateral wind into upward motion.
      const k=index++*3;
      const px=previousDrop[k],py=previousDrop[k+1],pz=previousDrop[k+2];
      previousDrop[k]=x;previousDrop[k+1]=y;previousDrop[k+2]=z;
      if(dt && y<py && screenY(x,y,z)>screenY(px,py,pz))continue;
      if(x>-.38&&x<15.38&&z>-.38&&z<10.38)continue;
      const u=(x-pondX)/1.72,d=Math.abs(z-pondZ);
      let floor=Math.max(.045,groundY(x,z)+.012);
      const roof=Math.max(Math.abs(x-gzX),Math.abs(z-gzZ));
      if(roof<1.54)floor=Math.min(3.56,2.41+(1.54-roof)*.77);
      if(Math.abs(u)<1.08&&d<.59)floor=arc(u)+.075+(Math.abs(d-.465)<.09?.83:0);
      if(y<floor)continue;
      if(wet){
        // Match streak length to frame travel at 15–60 fps. Suppress inverted
        // or near-plane crossing trails even on the first frame after respawn.
        const len=Math.max(.14+.14*v,dt*8*(.72+.26*v));
        if(!(screenY(x+.095*len,y+len,z)>screenY(x,y,z)))continue;
        streaks.setXYZ(n++,x,y,z);
        streaks.setXYZ(n++,x+.095*len,y+len,z);
      }else points.setXYZ(n++,x,y,z);
    }
    (wet?streaks:points).needsUpdate=true;
    (wet?field:flakes).setDrawRange(0,n);
  }
  function tick(t,h){
    wind.value=reduced.matches?0:t;
    const air=parent.document.documentElement.dataset.air;
    precipitation(t,air);
    const night=h>=19||h<6;
    if(paving.userData.air!==air){
      paving.userData.air=air;
      paving.roughness=air==='rain'?.32:.86;
      paving.color.setHex(air==='rain'?0xaebac0:0xffffff);
    }
    if(night!==grass.userData.night||air!==grass.userData.air){
      grass.userData.air=air;
      grass.userData.night=night;
      for(const m of [grass.material,material,leaves,canopy,turfMat])m.color.setHex(night?0x969fb6:0xffffff);
      if(night)grass.material.color.setHex(0x858fa7);
      for(const m of new Set([grass.material,material,leaves,canopy,turfMat])){
        if(air==='rain')m.color.multiplyScalar(.74);
        if(air==='snow')m.color.lerp(new T.Color(0xc8d8e5),.4);
      }
    }
    const on=manual??(h>=17||h<7);
    if(lit!==on){
      lit=on;glow.opacity=lit?.38:0;
      for(const l of lights)l.intensity=lit?1.02:0;
      for(const o of bulbs)o.material.emissive.setHex(lit?0xffbd4a:0x000000);
    }
    const dt=t-water,elapsed=Math.min(.125,Math.max(0,t-last));last=t;
    for(let i=0;i<5;i++){
      velocity-=elapsed*.2*(4.28*Math.sin(phase)+.36*velocity);
      phase=Math.max(-.51,Math.min(.51,phase+velocity*elapsed*.2));
    }
    pivot.rotation.x=reduced.matches?0:phase;
    if(bloom!==stage){
      bloom=Math.min(stage,bloom+(reduced.matches?1:elapsed*1.15));

      for(let i=0;i<blooms.length;i++){
        if(i%6===0)continue;
        const open=Math.min(1,Math.max(0,bloom-Math.floor(i/48)));
        const base=blooms[i-i%6].elements;
        tmp.matrix.copy(blooms[i]);
        const a=tmp.matrix.elements;
        for(const idx of [0,1,2,6,7,8])a[idx]*=.55+open*.76;
        for(const idx of [12,14])a[idx]=base[idx]+(a[idx]-base[idx])*(.44+open*.67);
        meshes.flowers.setMatrixAt(i,tmp.matrix);
      }
      meshes.flowers.instanceMatrix.needsUpdate=true;
    }
    sparkle.visible=night&&!reduced.matches&&air==='clear';
    if(sparkle.visible){
      for(let i=0;i<33;i++){
        tmp.position.set(6.7+9*Math.cos(i*4.1)+Math.sin(t*.44+i)*.54,.49+.4*Math.sin(t*.73+i*7),-5.43+1.12*Math.sin(t*.28+i*5));
        tmp.scale.setScalar(.023*(1+Math.sin(t*2.2+i)));tmp.updateMatrix();sparkle.setMatrixAt(i,tmp.matrix);
      }
      sparkle.instanceMatrix.needsUpdate=true;
    }
    const active=t-shake<4.8;
    petals.count=reduced.matches||air==='rain'||air==='snow'?0:active?24:0;
    drops.count=dt<2.3&&!reduced.matches?38:0;
    for(let i=0;i<petals.count;i++){
      const p=(t*(active?.33:.17)+i*.618)%1;
      tmp.position.set(2.4+Math.sin(i*1.74)*1.42+p*.72+.29*Math.cos(5*p+i),3.36*(1-p),-3.5+1.4*Math.cos(i*4)+Math.sin(5*p+i)*.32);
      tmp.rotation.set(i+t*4,t+i,t*2);tmp.scale.set(.031,.009,.019);tmp.updateMatrix();petals.setMatrixAt(i,tmp.matrix);
    }
    for(let i=0;i<drops.count;i++){
      const p=(dt*1.38+i*.48)%1;
      tmp.position.set(bx+Math.sin(i*4)*(bw/2-.12),1.82-p*p*1.35,bz+(bd/2-.14)*Math.cos(i));
      tmp.rotation.set(0,0,0);tmp.scale.set(.026,.074,.026);tmp.updateMatrix();drops.setMatrixAt(i,tmp.matrix);
    }
    if(petals.count)petals.instanceMatrix.needsUpdate=true;
    if(drops.count)drops.instanceMatrix.needsUpdate=true;
    if(!reduced.matches){
      // 池塘微光波纹 + 锦鲤悠闲巡游 + 篝火暖焰轻跳
      pondWater.material.emissiveIntensity=.24+.08*Math.sin(t*1.9);
      for(const k of koiMeshes){
        const a=k.ph+t*k.sp;
        const nx=pondX+Math.cos(a)*k.rx,nz=pondZ+Math.sin(a)*k.rz;
        k.m.rotation.y=Math.atan2(-Math.sin(a)*k.rx,Math.cos(a)*k.rz);
        k.m.userData.tail.rotation.y=Math.sin(t*5+k.ph)*.42;
        k.m.position.set(nx,-.022,nz);
      }
    }
    burn(t);
  }
  return {stoke(t){fed=t;},spots,act,tick,label,updateVisibility,get lit(){return lit;},
    seat:()=>[-.4*scale,1.15*(2.53-2*Math.cos(pivot.rotation.x)),(-3.21-2.3*Math.sin(pivot.rotation.x))*scale],
    pick:ray=>ray.intersectObjects(targets,false)[0]?.object.userData.id};
};
