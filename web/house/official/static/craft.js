'use strict';
// Detail meshes use local furniture coordinates. Static fine geometry is packed
// into a single indexed draw per object. Animated pieces keep their own pivots.
function furnitureCraft(T,{mat,rbox,weave,grain}){
  const tau=Math.PI*2,ivory=0xffefd7,walnut=0x77412a,oak=0xa37b59,brass=0xcf9342,teal=0x53766e;
  const metal=new T.MeshStandardMaterial({vertexColors:true,roughness:.51,metalness:.13});
  if(grain)Object.assign(metal,{roughnessMap:grain,bumpMap:grain,bumpScale:.004});
  const cache=new Map();
  function geo(id,create){
    if(!cache.has(id))cache.set(id,create());return cache.get(id);
  }
  const cube=geo('box',()=>new T.BoxGeometry()),orb=geo('ball',()=>new T.SphereGeometry(1,16,11));
  const round=geo('cyl',()=>new T.CylinderGeometry(1,1,1,20));
  const temp=new T.Object3D(),v=new T.Vector3(),matrix=new T.Matrix3(),paint=new T.Color();
  function details(g,kind,w,d,layout){
    // Translate both packed vertices and standalone rounded meshes together.
    function mount(room,axis,width,x,z,ratio,draw){
      const [a,b,w,h]=layout.plan.rooms.find(r=>r.id===room).rect;
      const horizontal=axis==='h',wall=horizontal?b:a,start=horizontal?a:b,end=start+(horizontal?w:h);
      const preferred=start+(end-start)*ratio;
      let center;
      for(const span of layout.spans){
        if(span.axis!==axis||Math.abs(span.at-wall)>.025)continue;
        const lo=Math.max(start,span.a)+width/2+.14,hi=Math.min(end,span.b)-width/2-.14;
        if(lo>hi)continue;
        const candidate=Math.max(lo,Math.min(hi,preferred));
        if(center==null||Math.abs(candidate-preferred)<Math.abs(center-preferred))center=candidate;
      }
      if(center==null)return;
      const dx=(horizontal?center:wall+.05)-x,dz=(horizontal?wall+.05:center)-z;
      const first=points.length,child=g.children.length;
      draw();
      for(let i=first;i<points.length;i+=3){points[i]+=dx;points[i+2]+=dz;}
      for(const mesh of g.children.slice(child)){mesh.position.x+=dx;mesh.position.z+=dz;}
    }
    const points=[],uv=[],normals=[],shades=[],indices=[];
    function pack(shape,c,x,y,z,sx=1,sy=1,sz=1,rx=0,ry=0,rz=0){
      const start=points.length/3;
      temp.position.set(x,y,z);temp.rotation.set(rx,ry,rz);temp.scale.set(sx,sy,sz);temp.updateMatrix();
      matrix.getNormalMatrix(temp.matrix);
      paint.setHex(c).convertSRGBToLinear();
      const {position,normal}=shape.attributes;
      for(let i=0;i<position.count;i++){
        v.fromBufferAttribute(position,i).applyMatrix4(temp.matrix);points.push(v.x,v.y,v.z);
        const px=v.x,py=v.y,pz=v.z;
        v.fromBufferAttribute(normal,i).applyMatrix3(matrix).normalize();
        uv.push(Math.abs(v.x)>.7?pz:px,Math.abs(v.y)>.7?pz:py);normals.push(v.x,v.y,v.z);
        shades.push(paint.r,paint.g,paint.b);
      }
      if(shape.index)for(const j of shape.index.array)indices.push(start+j);
      else for(let i=0;i<position.count;i++)indices.push(start+i);
    }
    const block=(...args)=>pack(cube,...args);
    const bead=(...args)=>pack(orb,...args);
    const disk=(c,x,y,z,r,h,angle=0)=>pack(round,c,x,y,z,r,h,r,angle);
    function ring(c,x,y,z,r,b,angle=Math.PI/2){
      pack(geo('r'+r+'_'+b,()=>new T.TorusGeometry(r,b,6,36)),c,x,y,z,1,1,1,angle);
    }
    function lathe(c,x,y,z,outline){
      const mesh=new T.LatheGeometry(outline.map(p=>new T.Vector2(...p)),32);
      pack(mesh,c,x,y,z);
    }
    function pipe(c,path,r){
      const curve=new T.CatmullRomCurve3(path.map(p=>new T.Vector3(...p)));
      pack(new T.TubeGeometry(curve,Math.max(12,path.length*4),r,8,false),c,0,0,0);
    }
    function herb(x,y,z,s){
      lathe(0xcf7858,x,y,z,[[0,0],[.068*s,0],[.099*s,.14*s],[.109*s,.15*s],[.083*s,.159*s],[.078*s,.12*s],[0,.12*s]]);
      disk(0x493220,x,y+.131*s,z,.08*s,.012);
      for(let i=0;i<13;i++){
        const a=i*2.4,r=s*(.04+(i%5)*.012);
        bead([0x6eaf63,0x45905b,0x33735c][i%3],x+Math.cos(a)*r,y+(.22+i*.006)*s,z+Math.sin(a)*r,.044*s,.12*s,.02*s,0,-a,-.39-i*.055);
      }
    }
    function linen(c,x,y,z,width,height,depth,tilt=0){
      const form=new T.SphereGeometry(1,32,22),pos=form.attributes.position;
      const curve=a=>Math.sign(a)*Math.abs(a)**.49;
      for(let i=0;i<pos.count;i++){
        const u=curve(pos.getX(i)),v=curve(pos.getY(i)),p=curve(pos.getZ(i));
        const fold=.022*Math.sin(19*u+3*p)*Math.abs(u)**4;
        pos.setXYZ(i,u*width/2,(v+fold)*height/2,p*depth/2);
      }
      form.computeVertexNormals();
      const fabric=mat(c,{rough:.96});fabric.map=weave;fabric.bumpMap=weave;fabric.bumpScale=.008;
      const cushion=new T.Mesh(form,fabric);cushion.position.set(x,y,z);cushion.rotation.z=tilt;
      cushion.castShadow=cushion.receiveShadow=true;g.add(cushion);return cushion;
    }
    if(kind==='bath-details'){
      mount('toilet','v',1.24,.053,2.348,.46,()=>{
      // Towel rail, folded linen and toiletries use only the wall zone.
      const shelf=gY=>g.add(rbox(.296,.044,1.19,.02,mat(oak),.201,gY,2.348));
      for(const end of [1.883,2.815]){
        block(brass,.102,1.575,end,.048,.873,.034);
        for(const y of [1.253,1.817])block(brass,.202,y,end,.283,.024,.033);
      }
      shelf(1.284);shelf(1.849);
      for(let i=0;i<3;i++){
        const towel=mat([0xf9f3e7,0xe6b69a,0x73a9ad][i],{rough:.93});towel.map=weave;
        g.add(rbox(.254,.081,.45,.039,towel,.206,1.348+i*.082,2.1));
      }
      for(let j=0;j<3;j++){
        const z=2.456+j*.162,h=.154+.054*(j%2);
        lathe([ivory,teal,0xcc805e][j],.186,1.31,z,[[0,0],[.058,0],[.069,.043],[.062,h-.019],[.034,h],[.034,h+.03],[0,h+.03]]);
        disk(brass,.186,1.348+h,z,.034,.027);
        block(ivory,.251,1.387,z,.006,.049,.076);
      }
      herb(.203,1.872,2.686,1.13);
      for(let i=0;i<2;i++){
        const z=2.016+i*.226;
        disk(i?ivory:teal,.174,1.964,z,.084,.176);disk(oak,.174,2.067,z,.092,.032);
      }
      pipe(brass,[[.067,1.037,1.937],[.242,1.037,1.937],[.242,1.037,2.728],[.067,1.037,2.728]],.013);
      for(let j=0;j<2;j++){
        const z=2.157+j*.351,cloth=mat(j?0xffd8b4:0x4c9592,{rough:.91});cloth.map=weave;
        g.add(rbox(.065,.585,.289,.032,cloth,.257,.782,z));
        for(let i=0;i<2;i++)block(ivory,.292,.544+.021*i,z,.005,.009,.279);
      }
      });
      // A small oval woven bath mat, flush with the tile.
      for(const [r,y,c] of [[1,.016,teal],[.941,.023,ivory],[.884,.027,0x6aa4a8]]){
        pack(round,c,1.354,y,3.206,.689*r,.013,.288*r);
      }
      for(let i=0;i<15;i++)block(0x94c4b5,.832+i*.074,.035,3.206,.012,.004,.377*Math.sin((i+1)*Math.PI/16));
      mount('toilet','h',1.4,1.34,.06,.31,()=>{
      // Paper roll and a recessed timber ledge over the cistern.
      block(oak,1.17,1.424,.183,.952,.057,.245);
      for(const x of [.82,1.497])block(brass,x,1.325,.119,.042,.188,.127);
      herb(.916,1.455,.177,.96);
      disk(ivory,1.326,1.531,.18,.083,.157);disk(oak,1.326,1.624,.18,.09,.025);
      block(brass,1.811,.714,.161,.038,.038,.22);
      pack(round,ivory,1.727,.719,.263,.088,.168,.088,0,0,Math.PI/2);
      block(ivory,1.727,.639,.349,.166,.168,.008);
      });
    }
    if(kind==='kitchen-details'){
      // A woven runner in front of the worktop, with both doorways clear.
      const cotton=mat(0x5a9190,{rough:.96});cotton.map=weave;
      g.add(rbox(.756,.018,1.892,.008,cotton,13.988,.016,9.45));
      for(const sign of [-1,1]){
        for(const step of [.68,.728,.81])block(ivory,13.988,.027,9.45+step*sign,.709,.004,.015);
        for(let i=-8;i<=8;i++)block(0xdbc6a5,13.988+i*.041,.018,9.45+sign*.963,.017,.009,.066);
      }
      mount('kitchen','h',1.08,16.04,5.657,.83,()=>{
      // Breakfast shelf beside the laundry doorway.
      block(oak,16.04,1.733,5.808,1.076,.051,.282);
      for(const x of [15.636,16.442])block(brass,x,1.601,5.709,.035,.238,.108);
      herb(16.362,1.761,5.797,.936);
      for(let i=0;i<3;i++){
        const x=15.659+i*.16;
        disk([0xb1d4c3,ivory,0xf2a65e][i],x,1.874,5.787,.071,.222);
        disk(walnut,x,2.001,5.787,.076,.034);
        block(ivory,x,1.874,5.861,.076,.051,.009);
      }
      pipe(brass,[[15.604,1.465,5.657],[15.657,1.465,5.803],[16.409,1.465,5.803],[16.46,1.465,5.657]],.014);
      for(let i=0;i<3;i++){
        const x=15.837+i*.206;
        ring(brass,x,1.443,5.823,.038,.006,0);
        ring(walnut,x,1.384,5.819,.035,.012,0);
        disk(walnut,x,1.256,5.822,.014,.219);
        if(i===1)block(oak,x,1.101,5.821,.087,.119,.026);
        else bead(i?0x637587:oak,x,1.091,5.818,.056,.083,.023);
      }
      });
    }
    if(kind==='room-details'){
      mount('living','h',1.16,7.78,.049,.41,()=>{
      // Hall hooks, mail ledge and two keys. Anchor everything above walking clearance.
      block(oak,7.78,1.222,.148,1.151,.052,.198);
      for(let j=0;j<3;j++){
        block(0xe8d7bc,7.628+j*.045,1.265+j*.015,.148,.284,.013,.148,0,.041*j);
        block(walnut,7.397+j*.367,1.035,.124,.051,.052,.121);
        bead(brass,7.397+j*.367,1.035,.194,.041,.042,.027);
      }
      ring(brass,7.397,1.011,.204,.047,.006,0);
      block(brass,7.408,.919,.206,.017,.11,.012,0,0,.17);
      herb(8.117,1.251,.161,.78);
      });
      mount('dad_room','h',1.72,8.621,5.643,.28,()=>{
      // The study's book rail is narrow enough to leave the chair clear.
      block(oak,8.621,1.572,5.786,1.709,.056,.286);
      for(let j=0;j<6;j++){
        const h=.235+.042*(j%3);
        block([0x255161,ivory,0xb27653,0x4a988a][j%4],8.014+j*.091,1.602+h/2,5.761,.085,h,.184);
        block(brass,8.014+j*.091,1.684,5.856,.063,.009,.01);
      }
      for(const x of [7.993,9.243])block(walnut,x,1.443,5.72,.045,.221,.114);
      herb(9.158,1.603,5.775,1);
      });
      mount('her_room','h',1.4,.9625,5.6585,.43,()=>{
      // Small warm frames and abstract layered coastal print on bedroom wall.
      for(let i=0;i<2;i++){
        const x=.584+i*.757,y=1.679+i*.14;
        block(walnut,x,y,5.687,.632,.791,.057);
        block(ivory,x,y,5.72,.568,.718,.014);
        block(i?0xd79377:0x499799,x,y,5.733,.452,.586,.008);
        disk(0xffdda3,x+.063,y+.102,5.742,.091,.005,Math.PI/2);
        for(let j=0;j<3;j++)bead([0x9fc7c7,0x508594,0x304868][j],x,y-.113-j*.058,5.748+j*.005,.223,.061,.008,0,0,.095*(1-j));
      }

      });
    }
    if(kind==='wall'){
      for(const side of [-1,1]){
        block(0x51493e,0,.109,side*.061,w,.016,.022);
        if(d>2)block(0x827766,0,2.506,side*.066,w,.026,.032);
      }
    }
    if(kind==='portal'){
      for(const side of [-1,1]){
        const x=side*w/2;
        for(const face of [-1,1]){
          block(0xf4cf9f,x,.128,face*.113,.133,.238,.037);
          block(0x9d5f37,x,.259,face*.113,.14,.024,.044);
          block(0xf2c591,x,1.209,face*.112,.097,1.88,.029);
          for(const edge of [-1,1])block(0x9d673d,x+.035*edge,1.203,face*.13,.008,1.85,.01);
          block(0xdeb37f,x,2.169,face*.108,.14,.092,.054);
          block(brass,x,2.139,face*.133,.148,.014,.017);
        }
      }
      block(0xe9b881,0,2.219,0,w+.216,.076,.253);
      block(0xffe3bb,0,2.275,0,w+.271,.039,.28);
      block(walnut,0,2.301,0,w+.218,.014,.232);
      for(const side of [-1,1])block(brass,0,.032,side*.103,w,.005,.009);
    }
    if(kind==='sash'){
      for(const side of [-1,1]){
        block(0xffe0b3,side*(w/2+.008),1.555,.069,.085,1.326,.061);
        block(0xb57940,side*(w/2-.035),1.555,.101,.01,1.274,.014);
        block(0x99562b,side*(w/2-.1),2.302,.161,.043,.056,.218);
        block(brass,side*(w/2-.1),2.314,.243,.076,.071,.039);
        block(ivory,side*w*.244,1.926,.03,w*.476,.027,.041);
        disk(brass,side*.055,1.478,.112,.021,.052,Math.PI/2);
        block(brass,side*.061,1.423,.144,.022,.123,.025);
      }
      block(ivory,0,1.554,.044,.054,1.305,.066);
      block(oak,0,.865,.035,w+.19,.065,.216);
      block(ivory,0,.898,.038,w+.229,.026,.242);
      block(0xf9d4a3,0,2.211,.056,w+.16,.069,.08);
    }
    if(kind==='plant'){
      // Fit the whole crown, including sway, to the navigation footprint.
      const r=Math.min(w,d)*.465,drum=r*.54,h=r*1.11;
      lathe(g.position.z>6?0xb6704c:0xe7c595,0,0,0,[[0,.009],[drum*.7,.012],[drum*.83,.06],[drum,h-.04],[drum,h],[drum*.89,h],[drum*.89,h-.05],[0,h-.05]]);
      ring(brass,0,h-.023,0,drum,.006);disk(0x533629,0,h-.024,0,drum*.92,.022);
      for(let i=0;i<24;i++){
        const a=i*tau/24;
        pipe(0xf1d6b2,[[drum*.82*Math.cos(a),.062,drum*.82*Math.sin(a)],[drum*.94*Math.cos(a),h*.64,drum*.94*Math.sin(a)],[drum*Math.cos(a),h-.05,drum*Math.sin(a)]],.004);
      }
      const coords=[],colors=[],idx=[];
      for(let j=0;j<19;j++){
        const a=j*2.4+g.position.x,c=Math.cos(a),s=Math.sin(a),length=r*(.89-j*.021),rise=r*(.62+j*.087);
        const base=coords.length/3;
        for(let k=0;k<=13;k++){
          const u=k/13,shape=Math.pow(Math.sin(u*Math.PI),.8);
          for(let i=-2;i<=2;i++){
            const off=i*shape*r*.101,rad=length*Math.pow(u,1.35);
            coords.push(rad*c-s*off,u*rise+r*.56*Math.sin(u*2.65)-Math.abs(off)*.34,rad*s+c*off);
            paint.setHex(i===0?0xa3c56b:[0x388164,0x75aa54,0x236957,0x55a46d][j%4]).convertSRGBToLinear().multiplyScalar(.48+u*.65);
            colors.push(paint.r,paint.g,paint.b);
            if(k&&i>-2){const p=base+k*5+i+2;idx.push(p-6,p-1,p,p-6,p,p-5);}
          }
        }
      }
      const geoLeaves=new T.BufferGeometry();
      geoLeaves.setAttribute('position',new T.Float32BufferAttribute(coords,3));
      geoLeaves.setAttribute('color',new T.Float32BufferAttribute(colors,3));
      geoLeaves.setIndex(idx);geoLeaves.computeVertexNormals();
      const leaves=new T.Mesh(geoLeaves,new T.MeshStandardMaterial({vertexColors:true,side:T.DoubleSide,roughness:.55}));
      leaves.position.y=h-.028;leaves.castShadow=leaves.receiveShadow=true;g.add(leaves);
      g.userData.fx=(u,t)=>{leaves.rotation.y=.24*u*Math.sin(t*7);leaves.rotation.x=.061*u*Math.sin(t*10)*Math.exp(-t);};
    }
    if(kind==='bed'){
      const pieces=[];
      for(const sign of [-1,1]){
        linen(ivory,sign*w*.21,.71,-d/2+.405,w*.385,.263,.53,sign*.038);
        pieces.push(linen(sign===1?0xda978c:0xffc99a,sign*.278,.817,-d/2+.602,.48,.416,.246,sign*-.155));
      }
      for(let i=0;i<7;i++){
        const px=w*(i-3)/7;
        const h=1.18-.14*((i-3)/3)**2;
        const board=rbox(w/7-.006,h,.147,.071,mat(i%2?0xf2e5d6:0xe8d7c5,{rough:.86}),px,h/2,-d/2+.085);
        board.material.map=weave;g.add(board);
        bead(brass,px,h-.152,-d/2+.163,.022,.022,.012);
      }
      // Cross-section over the mattress: roll at both edges, drape down the sides.
      const nx=66,ny=42;
      const quilt=new T.PlaneGeometry(1,1,nx,ny),coords=quilt.attributes.position,colors=[];
      for(let j=0;j<=ny;j++)for(let i=0;i<=nx;i++){
        const u=i/nx*2-1,v=j/ny,s=Math.abs(u);
        const hem=Math.max(0,(s-.78)/.22);
        const px=Math.sign(u)*(Math.min(s,.78)/.78*(w/2-.115)+Math.sin(hem*1.57)*.143);
        const pz=d*(-.174+.687*v);
        const puff=.037*(Math.sin(i*Math.PI/6)**2)*(Math.sin(j*Math.PI/7)**2)
          +.015*Math.sin(17*u+7*v)*Math.cos(9*v+u)+.013*Math.sin(46*u-7*v)*s**3;
        const y=.696+puff-.475*hem**2-.124*Math.max(0,(v-.93)/.07)**2+.014*Math.sin(px*11+v*6);
        coords.setXYZ(j*(nx+1)+i,px,y,pz);
        paint.setHex(j<6?ivory:j===6||j===27||j===38?0xffc485:j>27&&j<38?0xe78c86:0x6595bb).convertSRGBToLinear();
        const stitch=i%6===0||j%7===0?.83:1;
        colors.push(paint.r*stitch,paint.g*stitch,paint.b*stitch);
      }
      quilt.setAttribute('color',new T.Float32BufferAttribute(colors,3));quilt.computeVertexNormals();
      const cover=new T.Mesh(quilt,new T.MeshStandardMaterial({vertexColors:true,side:T.DoubleSide,roughness:.93,map:weave,bumpMap:weave,bumpScale:.013}));
      cover.castShadow=cover.receiveShadow=true;g.add(cover);
      const rest=coords.array.slice();
      g.userData.fx=(u,t)=>{
        for(let i=0;i<coords.count;i++){
          const k=i*3;
          coords.setY(i,rest[k+1]+u*(.075+.068*Math.sin(rest[k+2]*5-t*5))*Math.max(0,1-(rest[k]/(w*.46))**4));
        }
        coords.needsUpdate=true;quilt.computeVertexNormals();
        pieces.forEach((p,i)=>p.rotation.z=(i?-.155:.155)+Math.sin(t*5)*u*.13);
      };
    }
    if(kind==='sofa'){
      const edge=0x486b73;
      for(const sign of [-1,1]){
        linen(0x446e78,sign*(w/2-.10),.608,.03,.23,.188,d*.844);
        block(walnut,sign*(w/2-.047),.24,.05,.105,.046,d*.88);
        const x=sign*w*.218,a=w*.215,b=d*.351;
        linen(0x83abb0,x,.394,d*.05,a*2,.212,b*2);
        const seam=[];
        for(let j=0;j<=32;j++){
          const u=j*Math.PI/16,curve=n=>Math.sign(n)*Math.pow(Math.abs(n),.47);
          seam.push([x+a*curve(Math.sin(u)),.398,d*.05+b*curve(Math.cos(u))]);
        }
        pipe(edge,seam,.006);
      }
      for(const i of [-1,0,1]){
        const x=i*w*.284,z=-d*.5+.26;
        const pad=linen(0x8cabb0,x,.655,z,w*.281,.569,.264);
        pad.rotation.x=-.135;
        for(const j of [-1,1])bead(0x547983,x+.125*j,.69,z+.128,.016,.016,.012);
      }
      // Drape a throw across the seat, then over its lip with a rolled hem.
      const nx=28,ny=26,cloth=new T.PlaneGeometry(1,1,nx,ny),v=cloth.attributes.position,tones=[];
      const fringe=[];
      for(let j=0;j<=ny;j++)for(let i=0;i<=nx;i++){
        const u=i/nx,t=j/ny,fall=Math.max(0,(t-.62)/.38);
        const wave=Math.sin(u*20+1.4*t)*.005+Math.cos(u*9-t)*.004;
        const x=w*.17+.42*u-.045*t;
        const z=t<.62?-.055+(d*.37+.055)*t/.62:d*.37+.062*Math.sin(Math.min(1,fall*1.9)*1.571)+wave;
        const y=.528+wave-.008*u-.125*(1-Math.cos(Math.min(1,fall*1.9)*1.571))-.24*Math.max(0,fall-.52);
        v.setXYZ(j*(nx+1)+i,x,y,z);
        paint.setHex([2,3,20,23,24].includes(j)?0xf5ddad:0xbd7652).convertSRGBToLinear();
        tones.push(paint.r,paint.g,paint.b);
        if(j===ny)fringe.push([x,y,z]);
      }
      cloth.setAttribute('color',new T.Float32BufferAttribute(tones,3));cloth.computeVertexNormals();
      const blanket=new T.Mesh(cloth,new T.MeshStandardMaterial({map:weave,side:T.DoubleSide,vertexColors:true,roughness:.98}));
      blanket.receiveShadow=blanket.castShadow=true;g.add(blanket);
      for(const [x,y,z] of fringe)block(ivory,x,y-.026,z,.005,.058,.005);
    }
    if(kind==='fridge'){
      for(const sign of [-1,1]){
        for(const end of [-1,1])disk(walnut,sign*w*.382,.035,end*d*.366,.047,.059);
        for(let j=0;j<8;j++)block(0x63797c,sign*(w/2+.001),.149+.016*j,-.167,.009,.007,d*.32);
      }
    }
    if(kind==='cabinet'){
      for(const side of [-1,1]){
        for(let j=-5;j<6;j++)disk(0x76a297,side*w*.246+j*.036,.361,d/2+.023,.009,.453);
        for(const end of [-1,1])disk(walnut,side*w*.428,.041,end*d*.32,.036,.077);
      }
    }
    if(kind==='rug'){
      for(let i=0;i<Math.floor(w/.041);i++)for(const side of [-1,1]){
        block(i%3?0xe4c9a6:0xba8b63,-w*.49+i*.04,.022,side*(d*.5+.026),.021,.007,.07+(i%4)*.005);
      }
    }
    if(kind==='desk'){
      herb(-w*.374,.772,-.145,.83);
      for(let j=0;j<4;j++)for(let i=0;i<13;i++)block(i%5===0?0xb7c8c0:ivory,-.159+i*.035,.813,.145+j*.036,.031,.008,.032);
      bead(0x6b89a5,.404,.798,.201,.048,.032,.067);
      block(walnut,0,.624,-.018,w*.91,.147,d*.66);
      for(const sign of [-1,1]){
        block(oak,sign*w*.229,.631,d*.318,w*.44,.139,.028);
        block(brass,sign*w*.229,.65,d*.349,.164,.024,.048);
      }
    }
    if(kind==='table'||kind==='coffee'){
      const y=kind==='table'?.78:.46;
      const x=kind==='table'?-.52:.16, z=kind==='table'?-.17:.112;
      disk(ivory,x,y,z,.14,.015);ring(brass,x,y+.011,z,.121,.006);
      for(let i=0;i<3;i++){
        const a=i*tau/3;
        bead([0xe7764e,0xffac42,0xbace65][i],x+.064*Math.cos(a),y+.059,z+.064*Math.sin(a),.056,.061,.053);
        bead(0x5a9855,x+.064*Math.cos(a)+.016,y+.119,z+.064*Math.sin(a),.024,.007,.014);
      }
      pipe(0xf3d5b8,[[-.222,y+.077,0],[-.17,y+.078,0],[-.17,y+.032,0],[-.23,y+.02,0]],.008);
    }
    if(kind==='tv'){
      for(let i=0;i<3;i++){
        block(oak,.181,.181,(i-1)*.382,.038,.252,.364);
        block(brass,.207,.219,(i-1)*.382,.017,.018,.115);
      }
      for(const side of [-1,1])block(0x3e434d,.013,.565,side*.323,.037,.372,.058);
      for(const z of [-.475,.475])disk(walnut,.146,.056,z,.04,.096);
    }
    if(kind==='cabinet'||kind==='shelf'){
      const h=kind==='cabinet'?.922:2.041;
      g.add(rbox(w+.038,.047,d+.042,.021,mat(oak),0,h,0));herb(w*.294,h+.026,0,.91);
      for(let i=0;i<4;i++){
        block([teal,0xe87972,ivory,0xf7bd64][i],-w*.27,h+.048+i*.04,0,.258,.038,.183,0,i*.065);
      }
      if(kind==='shelf'){
        for(let j=0;j<4;j++){
          const sx=j%2?-.686:.683;
          block(0xcc975e,sx,.204+j*.485,.06,.612,.246,.32);
          block(ivory,sx,.217+j*.485,.227,.176,.069,.009);
          block(walnut,sx,.226+j*.485,.236,.1,.023,.01);
        }
      }
    }
    if(kind==='chair'){
      for(const side of [-1,1])for(const edge of [-1,1])disk(brass,side*w*.355,.065,edge*d*.352,.029,.057);
      for(const sign of [-1,1])bead(0x2b645b,sign*.089,.821,-d*.35+.055,.018,.018,.012);
    }
    if(kind==='stove'){
      block(0x182437,0,.399,d*.5+.012,w*.81,.469,.032);
      block(0x345066,0,.41,d*.5+.033,w*.74,.378,.018);
      for(let i=0;i<4;i++)disk(brass,(i-1.5)*.18,.82,d/2+.031,.048,.061,Math.PI/2);
      for(const sign of [-1,1])block(walnut,.14+sign*.178,1.073,-.12,.082,.036,.062);
      block(0x577585,0,1.892,-.082,w*.95,.114,d*.65);
      block(0x819498,0,2.211,-d*.263,w*.44,.54,.28);
      block(ivory,0,1.829,-.092,w*.66,.016,.146);
    }
    if(kind==='counter'){
      for(let i=0;i<4;i++){
        const z=(i-1.5)*d/4;
        for(const side of [-1,1])block(0x54786d,w/2+.024,.416,z+side*(d*.12-.04),.008,.561,.015);
        for(const y of [.138,.696])block(0x54786d,w/2+.024,y,z,.008,.014,d*.24-.068);
        disk([0xffc98c,0xa6d6c9,0xeb9991,0xf1e8c9][i],-.32,1.005,.316+i*.18,.061,.16);
        disk(walnut,-.32,1.101,.316+i*.18,.066,.032);
      }
      block(0x8bb2a5,-w*.519,1.286,0,.066,.738,d);
      for(let j=0;j<4;j++)block(ivory,-w*.473,1.031+j*.177,0,.005,.006,d);
      for(let j=0;j<4;j++)for(let i=0;i<7;i++)
        block(ivory,-w*.474,1.115+j*.177,-d*.466+i*d/7+(j%2)*d/14,.006,.177,.005);
      for(let i=0;i<3;i++){
        const x=-.098+i*.138,z=.424+(i%2)*.06;
        bead(i===1?0xe28536:0xe5442d,x,1.029,z,.061,.062,.057);
        bead(0x50855a,x+.012,1.095,z,.031,.006,.017);
      }
    }
    if(kind==='vanity'){
      for(const x of [-.21,.21]){
        g.add(rbox(.392,.65,.032,.015,mat(0xc99565),x,.452,d/2-.025));
        for(let i=-6;i<=6;i++)disk(0xe0b889,x+i*.027,.45,d/2-.008,.008,.545);
        disk(brass,x*.45,.644,d/2+.012,.026,.054,Math.PI/2);
      }
      ring(brass,0,1.562,-d/2+.042,.358,.022,0);
      disk(0xb0ced6,0,1.562,-d/2+.033,.342,.019,Math.PI/2);
      for(const side of [-1,1]){
        bead(0xffdda4,.466*side,1.6,-d/2+.05,.055,.122,.055);
        block(brass,.466*side,1.58,-d/2,.03,.058,.128);
      }
      herb(-.368,.846,.026,.55);
    }
    if(kind==='tub'){

      disk(brass,w*.325,.058,-d*.433,.076,.075);
      for(const side of [-1,1])block(walnut,-w*.248,.624,d*.397*side,.28,.034,.046);
      for(let j=0;j<6;j++)block(j%2?0xb37952:0xcd9867,-w*.248+(j-2.5)*.047,.653,0,.042,.032,d*.99);
      for(let i=0;i<3;i++){
        const x=-w*.248,z=i*.187-.183;
        if(i===1){
          lathe(teal,x,.67,z,[[0,0],[.061,0],[.061,.112],[.052,.136],[.02,.143],[.02,.18],[0,.18]]);
          disk(brass,x,.851,z,.026,.018);block(brass,x+.02,.867,z,.075,.012,.013);
          block(ivory,x+.059,.738,z,.005,.041,.046);
        }else{
          const h=i?.105:.073;
          disk(i?0xa9633c:ivory,x,.67+h/2,z,.062,h);
          disk(i?walnut:0xeee1c2,x,.67+h,z,.065,.013);
          ring(brass,x,.68+h,z,.055,.003);
        }
      }
    }
    if(kind==='toilet'){
      pipe(brass,[[-.18,.665,-.22],[-.26,.665,-.22],[-.26,.23,-.22],[-.26,.18,-.37]],.012);
    }
    if(kind==='lamp'){
      const h=1.42;
      ring(brass,0,h,0,.232,.009);ring(brass,0,1.7,0,.128,.007);
      for(let i=0;i<28;i++){
        const a=i*tau/28,c=Math.cos(a),s=Math.sin(a);
        pipe(ivory,[[.231*c,1.42,.231*s],[.18*c,1.56,.18*s],[.124*c,1.7,.124*s]],.0034);
      }
      pipe(brass,[[.155,1.49,0],[.155,1.318,0],[.155,1.209,0]],.004);
      bead(brass,.155,1.2,0,.019,.03,.019);
    }
    if(!points.length)return;
    const finish=new T.BufferGeometry();
    for(const [name,data] of [['position',points],['normal',normals],['color',shades]])finish.setAttribute(name,new T.Float32BufferAttribute(data,3));
    finish.setIndex(indices);
    finish.setAttribute('uv',new T.Float32BufferAttribute(uv,2));
    const mesh=new T.Mesh(finish,metal);mesh.castShadow=mesh.receiveShadow=true;g.add(mesh);
  }
  return details;
}
