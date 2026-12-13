// The garden shares the floor plan's metre grid. Static objects are batched by shape.
window.makeGarden=function(root,T,scale,quip){
  const scene=new T.Group();scene.scale.set(scale,1,scale);root.add(scene);
  const compact=matchMedia("(pointer:coarse)").matches;
  const reduced=matchMedia('(prefers-reduced-motion: reduce)');
  let seed=75291;
  const rand=()=>((seed=Math.imul(1664525,seed)+1013904223>>>0)/4294967296);
  const pick=a=>a[Math.floor(rand()*a.length)];
  const wood=0xac6442, cream=0xffdfac, leaf=[0x356b4a,0x598852,0x86aa56,0xbed776];
  const pink=[0xf183a2,0xffb4c5,0xffd3d9,0xffccd2];
  const shapes={twig:new T.CylinderGeometry(.68,1,1,5,1,true),pollen:new T.IcosahedronGeometry(1,0),ball:new T.IcosahedronGeometry(1,1),cube:new T.BoxGeometry(),post:new T.CylinderGeometry(.68,1,1,9),stone:new T.CylinderGeometry(.89,1,1,8)};
  const foliage=new T.BufferGeometry();
  foliage.setAttribute('position',new T.Float32BufferAttribute([0,0,0,-.45,.12,.45,0,.34,.5,.45,.12,.45,0,-.07,1],3));
  foliage.setIndex([0,1,2,0,2,3,1,4,2,2,4,3]);foliage.computeVertexNormals();
  shapes.leaf=foliage;
  // Curved sprigs with tapered blades, midribs and translucent-looking tips.
  // The mask is shared by all instances and clipped in both colour and shadow passes.
  const sprig=new T.BufferGeometry();
  sprig.setAttribute('position',new T.Float32BufferAttribute([
    -.5,0,0,.5,0,0,-.5,.115,.5,.5,.115,.5,-.5,-.05,1,.5,-.05,1],3));
  sprig.setAttribute('uv',new T.Float32BufferAttribute([0,0,1,0,0,.5,1,.5,0,1,1,1],2));
  sprig.setIndex([0,2,1,1,2,3,2,4,3,3,4,5]);sprig.computeVertexNormals();
  shapes.sprig=sprig;
  const branchMap=document.createElement('canvas');branchMap.width=branchMap.height=256;
  const ink=branchMap.getContext('2d');
  ink.strokeStyle='#8c744a';ink.lineWidth=5;ink.beginPath();ink.moveTo(121,256);ink.quadraticCurveTo(141,168,119,64);ink.stroke();
  for(const [x,y,a,len,w] of [[123,243,-.97,128,35],[125,224,1.03,139,37],
      [130,174,-.81,141,34],[130,147,.94,138,32],[126,107,-.63,113,29],[123,99,.22,97,22]]){
    ink.save();ink.translate(x,y);ink.rotate(a);
    const tint=ink.createLinearGradient(0,0,0,-len);
    tint.addColorStop(0,'#696052');tint.addColorStop(.46,'#c2c2ad');tint.addColorStop(1,'#ffffe4');
    ink.fillStyle=tint;ink.beginPath();ink.moveTo(0,0);
    ink.bezierCurveTo(-w,-len*.22,-w,-len*.55,w*.16,-len);
    ink.bezierCurveTo(w*.34,-len*.73,w*1.65,-len*.35,0,0);ink.fill();
    ink.fillStyle='#312a1d2b';ink.beginPath();ink.moveTo(0,0);
    ink.bezierCurveTo(-w,-len*.22,-w,-len*.55,w*.16,-len);
    ink.quadraticCurveTo(-w*.25,-len*.42,0,0);ink.fill();
    ink.lineWidth=2;ink.strokeStyle='#fffcd58a';ink.beginPath();ink.moveTo(0,0);
    ink.quadraticCurveTo(-w*.2,-len*.5,w*.12,-len*.91);ink.stroke();
    ink.restore();
  }
  const leafMap=new T.CanvasTexture(branchMap);
  const canopy=new T.MeshLambertMaterial({map:leafMap,alphaTest:.34,side:T.DoubleSide});
  const cutout=new T.MeshDepthMaterial({depthPacking:T.RGBADepthPacking,map:leafMap,alphaTest:.34,side:T.DoubleSide});
  const batches={},tmp=new T.Object3D(),color=new T.Color();
  // Scale fixtures about their own ground anchors, including hit targets.
  let anchor;
  const put=(k,c,x,y,z,w,h,d,rx=0,ry=0,rz=0)=>{
    // Reserve the exterior wall and window reveals even at maximum wind displacement.
    if(!anchor&&['leaf','sprig','ball','blade'].includes(k)){
      const margin=Math.max(Math.abs(w),Math.abs(h),Math.abs(d))+.12;
      if(x>-margin&&x<15+margin&&z>-margin&&z<10+margin)return;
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
      const blend=Math.max(0,Math.min(1,(distance-6)/17));
      mesh.count=Math.ceil(total*(1-blend*(coarse==='blade'?.72:.57)));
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
    mesh.castShadow=k!=='blade';mesh.receiveShadow=true;scene.add(mesh);
    return mesh;
  }
  // A gently mottled lawn, with low banks beyond the playable strip.
  const lawn=new T.PlaneGeometry(105,105,100,100);
  lawn.rotateX(-Math.PI/2);
  const pos=lawn.attributes.position, colors=[];
  for(let i=0;i<pos.count;i++){
    const x=pos.getX(i),z=pos.getZ(i),edge=Math.max(0,Math.abs(x-7)-13,Math.abs(z-2)-11);
    pos.setY(i,-.105+Math.min(4,edge*.23)*(1+.43*Math.sin(.6*x+.2*z)+.28*Math.sin(z)));
    color.setHex(0x79bf80).lerp(new T.Color(0xd4e483),.35+.18*Math.sin(z*1.3+x*.52)+rand()*.19);
    color.convertSRGBToLinear().multiplyScalar(.72);
    colors.push(color.r,color.g,color.b);
  }
  lawn.setAttribute('color',new T.Float32BufferAttribute(colors,3));lawn.computeVertexNormals();
  const turf=document.createElement('canvas');turf.width=turf.height=512;
  const ctx=turf.getContext('2d');ctx.fillStyle='#dfefdd';ctx.fillRect(0,0,512,512);
  for(let i=0;i<28000;i++){
    ctx.fillStyle=pick(['#23472f44','#fff6bf77','#72ad5455','#ffffff77']);
    const x=rand()*512,y=rand()*512;
    ctx.beginPath();ctx.moveTo(x,y);ctx.lineTo(x+rand()*5-2,y-2-rand()*6);ctx.lineTo(x+1.6,y);ctx.fill();
  }
  const groundMap=new T.CanvasTexture(turf);groundMap.wrapS=groundMap.wrapT=T.RepeatWrapping;groundMap.repeat.set(23,23);groundMap.anisotropy=4;
  const grass=new T.Mesh(lawn,new T.MeshLambertMaterial({vertexColors:true,map:groundMap}));grass.receiveShadow=true;scene.add(grass);
  function branch(a,b,r){
    const v=b.clone().sub(a),c=b.clone().lerp(a,.5);
    tmp.quaternion.setFromUnitVectors(new T.Vector3(0,1,0),v.clone().normalize());
    put('post',pick([0x714532,0x8e5841,0x694138]),c.x,c.y,c.z,r,v.length()+.04,r,tmp.rotation.x,tmp.rotation.y,tmp.rotation.z);
  }
  function spray(x,y,z,s,blossom,count){
    const palette=blossom?pink:leaf;
    for(let j=0;j<count;j++){
      const a=rand()*6.283,r=Math.sqrt(rand())*s;
      const reach=s*(.17+rand()*.34);
      const c=palette[Math.min(3,Math.floor((1-r/s)*2.2+rand()*2))];
      put('sprig',c,x+Math.sin(a)*r,y+(1-r/s)*s*.52+rand()*s*.39,z+Math.cos(a)*r,
        reach*(.91+rand()*.44),reach,reach*1.28,rand()*1.22-.46,a,rand()*1.42-.71);
    }
  }
  function tree(x,z,s,blossom){
    const near=x>-5&&x<20&&z>-11&&z<15;
    const base=new T.Vector3(x,-.13,z),fork=new T.Vector3(x+s*.14,s*1.52,z+.04);
    branch(base,fork,.19*s);
    if(near)for(let j=0;j<9;j++){
      const offset=new T.Vector3(Math.sin(j*.698)*s*.14,0,Math.cos(j*.698)*s*.14);
      branch(base.clone().add(offset),fork.clone().add(offset.multiplyScalar(.67)),s*.058);
    }
    for(let j=0;j<5;j++)branch(base.clone().setY(.35*s),base.clone().add(new T.Vector3(.52*s*Math.cos(j*1.26),0,.5*s*Math.sin(j*1.26))),.106*s);
    for(let i=0;i<9;i++){
      const a=i*2.4,b=(.41+rand()*.85)*s,dx=Math.cos(a),dz=Math.sin(a);
      const elbow=fork.clone().add(new T.Vector3(dx*b*.59,(.31+i*.102)*s,dz*b*.59));
      branch(fork,elbow,.103*s);
      for(let j=0;j<3;j++){
        const tip=elbow.clone().add(new T.Vector3(dx*b*.54+(rand()-.5)*s,(rand()*.61+.23)*s,dz*b*.58+(rand()-.5)*s));
        branch(elbow,tip,.048*s);
        spray(tip.x,tip.y-.24*s,tip.z,(.52+rand()*.34)*s,blossom,near?94:46);
        if(!near)continue;
        for(let k=0;k<3;k++){
          const yaw=a+(k-1)*1.7+rand()*.48;
          const bud=tip.clone().add(new T.Vector3(Math.cos(yaw)*.47*s,(rand()-.45)*.75*s,Math.sin(yaw)*.46*s));
          branch(tip,bud,.024*s);
          spray(bud.x,bud.y-.18*s,bud.z,(.32+rand()*.23)*s,blossom,compact?24:49);
          if(blossom)for(let n=0;n<3;n++){
            const xx=bud.x+rand()*.49-.245,zz=bud.z+rand()*.49-.245,yy=bud.y+rand()*.35;
            for(let l=0;l<5;l++)put('leaf',pick([0xffe9ef,0xffb9d7,0xff8cb3]),xx,yy,zz,.089,.104,.106,-.26,l*1.257);
          }
        }
      }
    }
  }
  tree(2.4,-3.5,.92,true);
  for(let i=0;i<10;i++){
    const a=-10+i*3.7+rand(),b=10+rand()*4;
    tree(a,-b-3,.69+rand()*.64,i%4===0);
    tree(-b+3,a,.75+rand()*.77,i%4===2);
    if(a<12)tree(12+b,a,.8+rand(),i%3===0);
    tree(a,8+b,.8+rand(),i%4===1);
  }
  for(const [x,z,s,p] of [[-3,2,1.28,0],[-3.4,9,.9,1],[17.8,1,1.05,1],[1,13,.94,0],[16,13,.84,0],[-4.9,-3,1.34,0],[17.2,-4,1.29,0],[13.6,13,.88,1],[-2.5,5.9,1,0]])tree(x,z,s,p);
  function bush(x,z){
    for(let i=0;i<4;i++)spray(x+rand()-.4,.01,z+rand()-.5,.36+rand()*.35,false,65);
    const c=pick([0xff84ba,0xffffcf,0x9c97fa,0xff9c52]);
    for(let i=0;i<13;i++){
      const xx=x+rand()*1.3-.5,yy=.27+rand()*.35,zz=z+rand()-.5;
      put('post',0x509044,xx,yy*.5,zz,.012,yy,.012);
      for(let k=0;k<5;k++)put('leaf',c,xx,yy,zz,.104,.093,.105,-.48,k*1.257);
      ball(0xffce62,xx,yy+.05,zz,.034,.03,.034);
    }
  }
  for(let i=0;i<18;i++){
    if(i%6!==2)bush(i-1,11.2+rand()*.5);
    bush(i-.5,-6.95);
    if(i<11){bush(-1.5,i+.42);bush(16.1,i+.12);}
  }
  // Blade clusters bend away from their root. One instanced mesh, darker
  // near the ground, with wind weighted by the height of each vertex.
  const blade=new T.BufferGeometry();
  blade.setAttribute('position',new T.Float32BufferAttribute([-.5,0,0,.5,0,0,-.29,.57,.13,.29,.57,.13,0,1,.52],3));
  blade.setAttribute('color',new T.Float32BufferAttribute([.23,.24,.18,.24,.31,.2,.71,.79,.53,.72,.85,.56,1,1,.84],3));
  blade.setIndex([0,1,2,2,1,3,2,3,4]);blade.computeVertexNormals();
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
  ripple(turfMat,'position.y*1.55');
  for(let i=0;i<(compact?3600:7100);i++){
    const x=rand()*25-5,z=rand()*23-9;
    if(x>-.32&&x<15.32&&z>-.25&&z<10.24)continue;
    const path=z<0&&((Math.abs(z+1.9-Math.sin(x*.63)*.32)<.47&&x>-.8&&x<13.46)||(Math.abs(x-5.6)<.65&&z>-2));
    if(path)continue;
    const patch=(1+Math.sin(1.72*x+Math.sin(z*2))*Math.cos(z*2.81))*.5;
    const short=z<0&&z>-5.4&&x>-2&&x<14.4;
    const h=(short?.062:.143)+patch*(short?.149:.31);
    const c=pick([0x75b45c,0x78c471,0x98bf64,0xb5d772,0x63aa58,0x4f985f]);
    for(let j=0;j<8;j++){
      const a=j*2.4+rand();
      put('blade',c,x+Math.sin(a)*rand()*.17,-.114,z+Math.cos(a)*rand()*.17,.015+rand()*.038,h*(.58+rand()*.72),h,rand()*.29,a,.22-rand()*.44);
    }
  }
  for(let i=0;i<185;i++){
    const x=rand()*22-3.5,z=rand()*19-6.7;
    if(x>-.51&&x<15.52&&z>-5.34&&z<10.52)continue;
    const s=.18+rand()*.37;
    ball(pick([0x999b89,0x84776d,0x778177]),x,-.08,z,s,s*.54,s*.74,rand()*.2,rand()*3);
    for(let j=0;j<5;j++){
      const a=j*1.257+rand()*.8,d=Math.sin(a),e=Math.cos(a);
      for(let k=0;k<7;k++)for(const sign of [-1,1]){
        const r=.076*k;
        put('leaf',k<4?0x5e9c45:0x9ac74d,x+.29+d*r,.02+.35*Math.sin(k*.34),z+r*e,.076,.09,.21-k*.014,-.27,a+sign*.96);
      }
    }
  }
  // Flowering vines climb the porch and trail down from the swing beam.
  for(const x of [.33,3.47,9.98,14.72,-1.80,1.0]){
    const swing=x<=1&&x!==.33,z=swing?-3.34:-.118;
    for(let i=0;i<42;i++){
      const y=i*.061,xx=x+Math.sin(y*5)*.099;
      for(const sign of [-1,1])put('leaf',pick(leaf),xx,y,z,.146,.13,.253,.45,3.14+sign*rand()*1.17,0);
      if(i%6===1)for(let k=0;k<6;k++)put('leaf',0xffd8eb,xx,y,z-.16,.098,.11,.107,-.5,k*1.047);
    }
  }
  for(let i=0;i<1700;i++){
    const x=rand()*32-9,z=rand()*26-10;
    if(x>-.3&&x<15.3&&z>-.4&&z<10.35||z<0&&z>-4&&x>0&&x<14)continue;
    for(let j=0;j<4;j++)put('leaf',pick(leaf),x+j*.04,-.11,z,.051,.17,.19+rand()*.19,-1.24+rand()*.49,rand()*6.28);
    if(i%3===0)ball(pick([0xffe869,0xfffbea,0xff89ac]),x,.18,z,.08,.05,.075);
  }
  for(let i=0;i<48;i++){
    const x=i*.5-4.5;
    box(cream,x,.28,-6.22,.14,.79,.1);
    put('post',cream,x,.725,-6.22,.102,.13,.07);
    if(i%4===0)for(const y of [.18,.47])box(0xf3c09d,x+.98,y,-6.16,2,.095,.09);
  }
  for(let i=0;i<22;i++){
    const x=i*.64-.5;
    put('stone',pick([0xc0a98d,0xd5c7ac,0xbca189]),x,-.063,-1.9+Math.sin(x*.63)*.32,.29+rand()*.055,.123,.32+rand()*.19,0,rand()*3);
  }
  for(let i=0;i<3;i++)put('stone',0xffe0be,5.58+rand()*.16,-.06,-.38-i*.55,.51,.12,.28);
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
    const o=new T.Mesh(shapes.cube,new T.MeshStandardMaterial({color:c}));
    o.position.set(x,y,z);o.scale.set(w,h,d);parent.add(o);return o;
  }
  for(const x of [-.75,.75])part(pivot,cream,x,-1,0,.042,2,.042);
  for(let j=-1;j<=1;j++)part(pivot,0xed9e67,0,-2,.19*j,1.69,.117,.18);

  anchor=[8,-3.4];
  const bulbs=[],lights=[];
  for(const x of [7,9]){
    put('post',0x39596b,x,.72,-3.4,.09,1.58,.09);
    put('post',0x39596b,x,1.95,-3.4,.32,.21,.32);
    box(0x436174,x,1.43,-3.4,.43,.08,.43);
    bulbs.push(part(scene,0xffde94,x,1.65,-3.4,.31,.38,.31));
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
  anchor=[12.8,-3.35];
  for(const z of [-3.87,-2.83])box(wood,12.8,.08,z,2.65,.34,.09);
  for(const x of [11.53,14.07])box(wood,x,.08,-3.35,.09,.34,1);
  box(0x714232,12.8,.035,-3.35,2.5,.26,1);
  for(let i=0;i<24;i++){
    const x=11.73+i%8*.303,z=-3.65+Math.floor(i/8)*.3,h=.31+rand()*.46;
    put('flowers',0x498451,x,h/2,z,.022,h/2,.022);
    const col=pick([0xff8f9c,0xffcf42,0xfff7ef,0xb4a1ff]);
    for(let j=0;j<5;j++)put('flowers',col,x+.085*Math.cos(j*1.257),h,z+.085*Math.sin(j*1.257),.073,.077,.073);
    put('flowers',0xffc14f,x,h+.053,z,.06,.064,.06);
  }
  anchor=null;
  const blooms=batches.flowers.map(([m])=>m);
  // Understorey beyond the walking area. Share the existing wind and LOD batches.
  for(const [x,z,s,pinkTips] of [[-5,6,.93,0],[-2,-7,1.04,1],[4.8,-8,.91,0],
      [10.6,-7.8,1.17,0],[15.5,-7,.84,1],[18.1,5,1.19,0],[17.8,9,.88,1],[6.4,13,.97,0],[10,13.7,1.21,1]]){
    const fork=new T.Vector3(x+.13*s,1.1*s,z-.15*s);
    branch(new T.Vector3(x,-.14,z),fork,.12*s);
    for(let i=0;i<11;i++){
      const a=i*2.4+rand()*.4,r=s*(1.08-i*.068);
      const tip=fork.clone().add(new T.Vector3(Math.cos(a)*r,(.32+i*.14)*s,Math.sin(a)*r));
      branch(fork,tip,(.055-i*.002)*s);
      spray(tip.x,tip.y-.2*s,tip.z,.69*s,false,compact?36:62);
      spray(tip.x+.21*s,tip.y+.08*s,tip.z,.46*s,pinkTips&&i>3,compact?18:36);
    }
  }
  // Drift planting, with low grasses nearest the path and taller blooms at the back.
  for(const [cx,cz,width,depth] of [[2,-.88,2.1,.27],[9.4,-.77,2.4,.19],[14,-1,1,.28],
      [4.7,-4.6,1.44,.72],[10.5,-5.1,1.8,.53],[-1.9,5,.42,4.7],[16.7,5,.55,4.9],[7,11.6,6.6,.53]]){
    const tint=pick([0xffd593,0xb9aafa,0xffabc2,0xfff1ce]);
    for(let i=0;i<(compact?65:138);i++){
      const angle=rand()*6.283,r=Math.sqrt(rand());
      const x=cx+Math.cos(angle)*r*width,z=cz+Math.sin(angle)*r*depth;
      if(z<0&&Math.abs(z+1.9-Math.sin(x*.63)*.32)<.65)continue;
      const height=(.24+rand()*.21)*(1-.42*r);
      for(let j=0;j<6;j++){
        const a=j*2.4+rand();
        put('blade',pick([0x629a51,0x85b859,0xabc871]),x+Math.sin(a)*.08,-.115,z+Math.cos(a)*.08,.035,height*(.7+rand()*.55),height,.2,a,.18);
      }
      if(i%3)continue;
      const y=height+.035;
      put('twig',0x538445,x,(y-.12)/2,z,.009,y+.12,.009);
      for(let j=0;j<5;j++)put('leaf',tint,x,y,z,.058,.048,.074,-.26,j*1.257);
      ball(0xffb145,x,y+.013,z,.022,.021,.022);
    }
  }
  const material=new T.MeshLambertMaterial(),leaves=new T.MeshLambertMaterial({side:T.DoubleSide});
  shapes.flowers=shapes.ball;
  ripple(canopy,'position.z*position.z*.105');
  ripple(leaves,'position.z*.092');
  const meshes={};
  for(const [k,items] of Object.entries(batches)){
    const cells=new Map(),chunk=k==='sprig'||k==='leaf'||k==='blade'?5:8;
    for(const item of items){
      const m=item[0].elements;
      const key=k==='flowers'?0:Math.floor(m[12]/chunk)+','+Math.floor(m[14]/chunk);
      if(!cells.has(key))cells.set(key,[]);
      cells.get(key).push(item);
    }
    for(const subset of cells.values())meshes[k]=batch(k,subset,k==='sprig'?canopy:k==='leaf'?leaves:k==='blade'?turfMat:material);
    delete batches[k];
  }
  const halo=document.createElement('canvas');halo.width=halo.height=128;
  const brush=halo.getContext('2d'),falloff=brush.createRadialGradient(64,64,0,64,64,64);
  for(const [at,c] of [[0,'#fffcef'],[.21,'#ffd78582'],[.62,'#ffb25621'],[1,'#ff883300']])falloff.addColorStop(at,c);
  brush.fillStyle=falloff;brush.fillRect(0,0,128,128);
  const glow=new T.SpriteMaterial({map:new T.CanvasTexture(halo),transparent:true,depthWrite:false,blending:T.AdditiveBlending});
  for(const lamp of bulbs){
    const aura=new T.Sprite(glow);
    aura.scale.setScalar(lamp.scale.y*5.8);aura.position.copy(lamp.position);scene.add(aura);
  }
  const sparkle=new T.InstancedMesh(new T.IcosahedronGeometry(1,0),new T.MeshBasicMaterial({color:0xfff289}),33);
  sparkle.frustumCulled=false;scene.add(sparkle);
  const petals=new T.InstancedMesh(shapes.ball,new T.MeshBasicMaterial({color:0xffc5d8,side:T.DoubleSide}),72);
  const drops=new T.InstancedMesh(shapes.ball,new T.MeshBasicMaterial({color:0x9eeaff}),38);
  petals.frustumCulled=drops.frustumCulled=false;scene.add(petals,drops);
  const spots={
    swing:{label:'荡秋千',at:[-.4,-2.32],anchor:[-.4,3.35,-3.21],size:[3.3,3.12,1.2]},
    tree:{label:'摇花树',at:[3.26,-3],anchor:[2.4,4.25,-3.5],size:[2.8,4,2.3]},
    lamp:{label:'庭院灯',at:[8,-2.71],anchor:[8,2.64,-3.4],size:[2.86,2.36,.62]},
    water:{label:'浇花',at:[12.8,-2.32],anchor:[12.8,1.58,-3.35],size:[3.15,1.32,1.42]}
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
        ?quip('等、等下！刚才那下不算！','哎呀我的鞋！…还好还在。','没怕！我就是…想抓紧一点。')
        :quip('刚刚好。再来一次嘛。','你别松手啊，我没偷看。','再高一点点？这次真的就一点点。');
    }
    if(id==='lamp')manual=!lit;
    if(id==='lamp')return manual?quip('嗯？刚刚是不是看见我脸红了…','这下看清你在偷笑了。'):quip('还好你在旁边。','你站近点嘛。');
    if(id==='tree')return quip('快伸手！有一片往你那边飘了。','接一片给我嘛～','哎呀，掉我头发上了没？');
    if(id==='water')return quip('那朵歪脑袋的，我好喜欢。','嘿嘿，咱俩养活了。');
    return quip('再高点，我才不怕。','你推嘛，轻一点点哦。','我抓好啦。三、二…欸还没数完！');
  }
  function tick(t,h){
    wind.value=reduced.matches?0:t;
    const night=h>=19||h<6;
    if(night!==grass.userData.night){
      grass.userData.night=night;
      for(const m of [grass.material,material,leaves,canopy,turfMat])m.color.setHex(night?0x7077ae:0xffffff);
      if(night)grass.material.color.setHex(0x283d74);
    }
    const on=manual??(h>=17||h<7);
    if(lit!==on){
      lit=on;glow.opacity=lit?.87:0;
      for(const l of lights)l.intensity=lit?1.85:0;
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
      meshes.flowers.scale.y=1+bloom*.13;
      for(let i=0;i<blooms.length;i++){
        if(i%7===0)continue;
        const open=Math.min(1,Math.max(0,bloom-Math.floor(i/56)));
        const base=blooms[i-i%7].elements;
        tmp.matrix.copy(blooms[i]);
        const a=tmp.matrix.elements;
        for(const idx of [0,10])a[idx]*=.55+open*.76;
        for(const idx of [12,14])a[idx]=base[idx]+(a[idx]-base[idx])*(.27+open*.94);
        meshes.flowers.setMatrixAt(i,tmp.matrix);
      }
      meshes.flowers.instanceMatrix.needsUpdate=true;
    }
    sparkle.visible=night&&!reduced.matches;
    if(sparkle.visible){
      for(let i=0;i<33;i++){
        tmp.position.set(6.7+9*Math.cos(i*4.1)+Math.sin(t*.44+i)*.54,.49+.4*Math.sin(t*.73+i*7),-5.43+1.12*Math.sin(t*.28+i*5));
        tmp.scale.setScalar(.023*(1+Math.sin(t*2.2+i)));tmp.updateMatrix();sparkle.setMatrixAt(i,tmp.matrix);
      }
      sparkle.instanceMatrix.needsUpdate=true;
    }
    const active=t-shake<4.8;
    petals.count=reduced.matches?0:active?72:10;
    drops.count=dt<2.3&&!reduced.matches?38:0;
    for(let i=0;i<petals.count;i++){
      const p=(t*(active?.33:.17)+i*.618)%1;
      tmp.position.set(2.4+Math.sin(i*1.74)*1.42+p*.72+.29*Math.cos(5*p+i),3.36*(1-p),-3.5+1.4*Math.cos(i*4)+Math.sin(5*p+i)*.32);
      tmp.rotation.set(i+t*4,t+i,t*2);tmp.scale.set(.064,.014,.039);tmp.updateMatrix();petals.setMatrixAt(i,tmp.matrix);
    }
    for(let i=0;i<drops.count;i++){
      const p=(dt*1.38+i*.48)%1;
      tmp.position.set(12.8+Math.sin(i*4)*1.34,1.82-p*p*1.35,-3.4+.43*Math.cos(i));
      tmp.rotation.set(0,0,0);tmp.scale.set(.026,.074,.026);tmp.updateMatrix();drops.setMatrixAt(i,tmp.matrix);
    }
    if(petals.count)petals.instanceMatrix.needsUpdate=true;
    if(drops.count)drops.instanceMatrix.needsUpdate=true;
  }
  return {spots,act,tick,label,updateVisibility,get lit(){return lit;},
    seat:()=>[-.4*scale,1.15*(2.53-2*Math.cos(pivot.rotation.x)),(-3.21-2.3*Math.sin(pivot.rotation.x))*scale],
    pick:ray=>ray.intersectObjects(targets,false)[0]?.object.userData.id};
};
