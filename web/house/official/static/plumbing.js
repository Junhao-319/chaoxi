'use strict';
// Lathed fixtures, a moving meniscus and small ballistic droplets. All dimensions in metres.
function makePlumbing(T,{mat,cyl,rbox,reducedMotion,night}){
  const time={value:0}, china=mat(0xfff7ea,{rough:.19,metal:.02}),gold=mat(0xe1ad61,{metal:.87,rough:.22});
  function vessel(g,material,x,y,z,a,b,profile){
    const geo=new T.LatheGeometry(profile.map(v=>new T.Vector2(...v)),64);
    const mesh=new T.Mesh(geo,material);
    mesh.position.set(x,y,z);mesh.scale.set(a,1,b);mesh.castShadow=mesh.receiveShadow=true;
    g.add(mesh);return mesh;
  }
  function tap(g,path,r){
    const hose=new T.Mesh(new T.TubeGeometry(new T.CatmullRomCurve3(path.map(p=>new T.Vector3(...p))),32,r,10,false),gold);
    hose.castShadow=true;g.add(hose);
    const [x,y,z]=path.at(-1);
    g.add(cyl(r*1.22,r*1.22,.03,gold,x,y,z,18));
  }
  function water(g,bath,a,b,base,x,z,top){
    const uniforms={time,night,flow:{value:0},hit:{value:new T.Vector2(x,z)},radius:{value:new T.Vector2(a,b)}};
    const fluid=new T.ShaderMaterial({uniforms,transparent:true,depthWrite:false,
      vertexShader:`
        varying vec2 planar;
        varying vec3 eye;
        uniform float time,flow;
        uniform vec2 radius,hit;
        void main(){
          planar=position.xy*radius;
          float r=length(planar-hit);
          float h=0.002*sin(time*2.3+planar.x*18.)+0.004*flow*cos(47.*r-time*9.)*exp(-3.*r);
          vec4 world=modelMatrix*vec4(planar.x,h,planar.y,1.);
          eye=cameraPosition-world.xyz;
          gl_Position=projectionMatrix*viewMatrix*world;
        }`,
      fragmentShader:`
        varying vec2 planar;
        varying vec3 eye;
        uniform vec2 radius,hit;
        uniform float time,flow,night;
        void main(){
          vec2 p=planar, uv=p/radius;
          vec2 d=p-hit;
          float r=length(d),edge=length(uv);
          float wave=sin(55.*r-time*9.5)*exp(-2.6*r);
          vec2 tilt=vec2(cos(17.*p.x+time*1.2+sin(8.*p.y)),sin(21.*p.y-time*1.4+cos(11.*p.x)))*.036;
          tilt+=flow*.155*wave*d/(r+.005);
          vec3 N=normalize(vec3(tilt.x,1.,tilt.y));
          vec3 V=normalize(eye);
          float f=pow(1.-clamp(dot(V,N),0.,1.),3.);
          vec3 R=reflect(-V,N);
          vec2 q=uv+tilt*2.9+R.xz*.3;
          float bands=abs(sin(13.*q.x+sin(7.*q.y)+time*.4)+cos(11.*q.y+sin(8.*q.x)-time*.31));
          vec3 c=mix(vec3(.052,.395,.412),vec3(.37,.83,.75),.37+.26*uv.y+.23*edge);
          c+=.128*pow(max(0.,1.-bands*.82),5.);
          vec2 pane=abs(q+vec2(.29,.26));
          float sky=(1.-smoothstep(.34,.45,pane.x))*(1.-smoothstep(.36,.49,pane.y))*smoothstep(.012,.045,min(pane.x,pane.y));
          c+=sky*mix(vec3(.34,.47,.54),vec3(.42,.31,.21),night);
          c+=vec3(.96,.94,.81)*(pow(max(0.,dot(R,normalize(vec3(-.39,1.,-.47)))),72.)+.24*f);
          c+=.17*smoothstep(.92,.998,edge)+flow*(.14*wave+.37*exp(-18.*r));
          gl_FragColor=vec4(c*(1.-.22*night),.77+f*.2);
          #include <tonemapping_fragment>
          #include <encodings_fragment>
        }`,side:T.DoubleSide});
    const pool=new T.Mesh(new T.RingGeometry(0,1,64,bath?24:10),fluid);
    pool.frustumCulled=false;pool.renderOrder=3;g.add(pool);
    const stream=cyl(bath?.022:.011,bath?.015:.007,1,new T.MeshPhysicalMaterial({
      color:0xb2edff,roughness:.1,metalness:.11,transparent:true,opacity:.72,depthWrite:false
    }),x,0,z,12);
    stream.renderOrder=4;stream.castShadow=false;
    const drops=new T.InstancedMesh(new T.SphereGeometry(.0065,6,4),new T.MeshBasicMaterial({color:0xe2ffff,transparent:true,opacity:.83}),17);
    const obj=new T.Object3D();drops.renderOrder=4;g.add(stream,drops);
    let last=0;
    const update=(u,t)=>{
      const depth=bath?.27*u:.018*u;
      pool.position.y=base+depth;
      const scale=bath?.72+.125*u:.8+.082*u;
      uniforms.radius.value.set(a*scale,b*scale);
      const strength=bath?Math.min(1,4*u,6*(1-u)):u;
      const rate=bath&&u<last?0:strength;
      last=u;uniforms.flow.value=rate;
      drops.visible=stream.visible=rate>.01;
      if(!stream.visible)return;
      const height=top-pool.position.y;
      stream.position.y=top-height*.5;
      const k=Math.sqrt(rate)*(1+.05*Math.sin(t*31));
      stream.scale.set(k,height,k);
      for(let i=0;i<17;i++){
        const f=(i*.618+t*(3.1+.13*(i%5)))%1,theta=i*2.4,dist=(.028+.013*(i%6))*f;
        obj.position.set(x+Math.cos(theta)*dist,pool.position.y+.004+.18*f*(1-f),z+Math.sin(theta)*dist);
        obj.scale.setScalar(k*(1-f*.65));obj.updateMatrix();drops.setMatrixAt(i,obj.matrix);
      }
      drops.instanceMatrix.needsUpdate=true;
    };
    update(0,0);g.userData.fx=update;
  }
  function build(g,kind,w,d){
    if(kind==='toilet'){
      g.add(rbox(w*.64,.72,d*.32,.071,china,0,.379,-d*.28));
      g.add(rbox(w*.666,.056,d*.351,.027,china,0,.757,-d*.28));
      g.add(cyl(.041,.043,.014,gold,0,.79,-d*.28));
      vessel(g,china,0,0,.088,.241,.317,[[0,.012],[.69,.012],[.71,.066],[.61,.189],[.902,.29],[1,.389],[.99,.418],[.8,.423],[.64,.304],[0,.282]]);
      const lid=vessel(g,china,0,.429,.088,.242,.311,[[0,0],[.956,0],[1,.015],[.97,.033],[.7,.047],[0,.052]]);
      lid.geometry.translate(0,0,1);lid.position.z-=.311;
      g.userData.fx=u=>{lid.rotation.x=-u*1.21;};
      return;
    }
    if(kind==='tub'){
      vessel(g,china,0,0,0,w*.5,d*.5,[[0,.052],[.58,.045],[.76,.12],[.97,.45],[1,.545],[.99,.585],[.93,.61],[.87,.58],[.76,.264],[.61,.164],[0,.157]]);
      const x=w*.264,z=-.135;
      tap(g,[[w*.325,.026,-d*.47],[w*.325,.734,-d*.47],[w*.293,.87,-.317],[x,.81,z],[x,.766,z]],.023);
      water(g,true,w*.5,d*.5,.227,x,z,.754);
      return;
    }
    const vanity=kind==='vanity',y=vanity?.846:.93;
    if(vanity){
      g.add(rbox(w*.92,.69,d*.92,.061,mat(0x679b91),0,.446,0));
      g.add(rbox(w+.03,.062,d+.036,.029,china,0,y-.034,0));
      for(const side of [-1,1])g.add(cyl(.031,.022,.17,gold,w*.394*side,.089,d*.35));
    }
    const a=vanity?.257:.251,b=vanity?.167:.212;
    vessel(g,vanity?china:mat(0xa0b1bb,{metal:.89,rough:.22}),0,y,0,a,b,
      [[0,0],[.68,0],[.95,.068],[1,.112],[.98,.124],[.924,.124],[.74,.047],[.6,.03],[0,.03]]);
    g.add(cyl(.027,.027,.006,gold,0,y+.032,0));
    const sx=vanity?0:-.283,sz=vanity?-.224:0;
    tap(g,[[sx,y,sz],[sx,y+.276,sz],[sx*.6,y+.357,sz*.6],[0,y+.303,0],[0,y+.26,0]],.016);
    g.add(cyl(.033,.041,.042,gold,sx,y+.021,sz),rbox(.112,.012,.025,.005,gold,sx+.042,y+.135,sz));
    water(g,false,a,b,y+.057,0,0,y+.249);
  }
  return {build,tick(t){time.value=reducedMotion.matches?0:t;}};
}

