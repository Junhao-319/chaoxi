/* TA · 大平层 3D（Three.js）
 * 立体房间 / 家具；鼠标拖拽平移、滚轮缩放；挡住TA的物体自动变透明；
 * TA用视频通话那套 Live2D（cubism4）叠在 3D 画面上。
 *
 * 边界：这里只是"看"。
 *   - 视角切换、拖拽、第一人称都不会写她的记忆，也不会让她产生"被你看过"的记忆。
 *   - 她去哪（厕所/阳台/客厅）由 houseviz 后台按身体信号和心情自动决定，和观看无关。
 */
(() => {
  'use strict';

  const canvas = document.getElementById('c3d');
  const liveCanvas = document.getElementById('live2d');
  const $ = id => document.getElementById(id);

  const planRequest = fetch('/plan.json', { cache: 'no-store' }).then(r => r.json());
  let plan = null;
  let state = null;
  let skew = 0;

  const renderer = new THREE.WebGLRenderer({ canvas, antialias: true });
  // 平衡方案：DPR 封顶 1.35，保留真实阴影/SSAO，但不超过 2x 超采样。
  const QUALITY = {
    dprCap: 1.35,
    dpr: Math.min(1.35, window.devicePixelRatio || 1),
    // 默认关闭全屏 SSAO/Bloom：这两项最吃性能，保留真实阴影和灯光更划算。
    // 想开高画质时在页面加 ?post=1。
    ssao: false,
    bloom: false,
  };
  // 2026-11-05：触屏 / 小屏自动降一档（以前必须手动加 ?quality=low 才不卡）
  const IS_MOBILE = !!((window.matchMedia && window.matchMedia('(pointer: coarse)').matches)
    || window.innerWidth < 820);
  if (IS_MOBILE) {
    QUALITY.dprCap = 1.0;
    QUALITY.dpr = Math.min(1.0, window.devicePixelRatio || 1);
  }
  renderer.setPixelRatio(QUALITY.dpr);
  renderer.outputEncoding = THREE.sRGBEncoding;
  renderer.toneMapping = THREE.ACESFilmicToneMapping;
  renderer.toneMappingExposure = .95;
  renderer.shadowMap.enabled = true;
  renderer.shadowMap.type = THREE.PCFSoftShadowMap;
  // 场景和太阳几乎静止，阴影贴图按需刷新，不再每帧重画三张阴影图。
  renderer.shadowMap.autoUpdate = false;

  const scene = new THREE.Scene();
  scene.background = new THREE.Color(0x04070b);
  scene.fog = new THREE.FogExp2(0xd8e8f5, 0.0092);

  // 环境反射：让金属、玻璃有东西可反射，不是纯色块
  // Share image data across all rooms and instance batches. Floor and wall UVs are in metres.
  const textures=new THREE.TextureLoader(), surfaces=new Map();
  function pbr(name,u=1,v=1){
    const key=[name,u,v].join('/');
    if(!surfaces.has(key)){
      const load=channel=>{
        const t=textures.load('pbr/'+name+'_'+channel+'.jpg');
        t.wrapS=t.wrapT=THREE.RepeatWrapping;
        t.repeat.set(u,v);
        t.anisotropy=Math.min(8,renderer.capabilities.getMaxAnisotropy());
        if(channel==='diff'){
          if(THREE.SRGBColorSpace)t.colorSpace=THREE.SRGBColorSpace;
          else t.encoding=THREE.sRGBEncoding;
        }
        return t;
      };
      const strength=name==='plaster'?.45:name==='wood'?.73:1.04;
      surfaces.set(key,{map:load('diff'),normalMap:load('nor'),normalScale:new THREE.Vector2(strength,strength),
        roughnessMap:load('rough'),roughness:name==='wood'?.72:name==='stone'?.82:.94,metalness:0,envMapIntensity:.5});
    }
    return surfaces.get(key);
  }

  function makeEnvMap() {
    const c = document.createElement('canvas');
    c.width = 512;
    c.height = 256;
    const g = c.getContext('2d');
    const grad = g.createLinearGradient(0, 0, 0, 256);
    grad.addColorStop(0, '#819fc1');
    grad.addColorStop(0.45, '#dfecfa');
    grad.addColorStop(0.55, '#c6af92');
    grad.addColorStop(1, '#554739');
    g.fillStyle = grad;
    g.fillRect(0, 0, 512, 256);
    const hg = g.createRadialGradient(256, 150, 10, 256, 150, 260);
    hg.addColorStop(0, 'rgba(255,235,193,.65)');
    hg.addColorStop(1, 'rgba(120,220,255,0)');
    g.fillStyle = hg;
    g.fillRect(0, 0, 512, 256);
    const tex = new THREE.CanvasTexture(c);
    tex.encoding=THREE.sRGBEncoding;
    tex.mapping = THREE.EquirectangularReflectionMapping;
    const pmrem = new THREE.PMREMGenerator(renderer);
    const env = pmrem.fromEquirectangular(tex).texture;
    pmrem.dispose();
    tex.dispose();
    return env;
  }


  // 接触阴影 / 地面软阴影贴图
  function makeContactTex() {
    const c = document.createElement('canvas');
    c.width = c.height = 128;
    const g = c.getContext('2d');
    const rad = g.createRadialGradient(64, 64, 4, 64, 64, 64);
    rad.addColorStop(0, 'rgba(0,0,0,.8)');
    rad.addColorStop(0.6, 'rgba(0,0,0,.35)');
    rad.addColorStop(1, 'rgba(0,0,0,0)');
    g.fillStyle = rad;
    g.fillRect(0, 0, 128, 128);
    return new THREE.CanvasTexture(c);
  }
  const CONTACT_TEX = makeContactTex();
  const CONTACT_MAT = new THREE.MeshBasicMaterial({
    map: CONTACT_TEX, transparent: true, opacity: 0.55, depthWrite: false,
  });
  function addContact(x, z, w, d, opacity) {
    const m = new THREE.Mesh(new THREE.PlaneGeometry(w, d), CONTACT_MAT);
    m.rotation.x = -Math.PI / 2;
    m.position.set(x, 0.024, z);
    scene.add(m);
    return m;
  }

  function makeGlowTex() {
    const c = document.createElement('canvas');
    c.width = c.height = 128;
    const g = c.getContext('2d');
    const rad = g.createRadialGradient(64, 64, 2, 64, 64, 64);
    rad.addColorStop(0, 'rgba(255,255,255,.9)');
    rad.addColorStop(0.4, 'rgba(180,240,255,.35)');
    rad.addColorStop(1, 'rgba(180,240,255,0)');
    g.fillStyle = rad;
    g.fillRect(0, 0, 128, 128);
    return new THREE.CanvasTexture(c);
  }
  const GLOW_TEX = makeGlowTex();

  function makeSoftShadowTex() {
    const c = document.createElement('canvas');
    c.width = c.height = 256;
    const g = c.getContext('2d');
    g.fillStyle = 'rgba(0,0,0,0)';
    g.fillRect(0, 0, 256, 256);
    g.shadowColor = 'rgba(0,0,0,.9)';
    g.shadowBlur = 34;
    g.fillStyle = 'rgba(0,0,0,1)';
    g.beginPath();
    g.roundRect ? g.roundRect(48, 48, 160, 160, 28) : g.rect(48, 48, 160, 160);
    g.fill();
    const t = new THREE.CanvasTexture(c);
    return t;
  }
  const SOFT_SHADOW_TEX = makeSoftShadowTex();
  const SOFT_SHADOW_MAT = new THREE.MeshBasicMaterial({
    map: SOFT_SHADOW_TEX, transparent: true, opacity: 0.19, depthWrite: false,
  });
  function addSoftShadow(x, z, w, d) {
    const m = new THREE.Mesh(new THREE.PlaneGeometry(w, d), SOFT_SHADOW_MAT);
    m.rotation.x = -Math.PI / 2;
    m.position.set(x + .104, .027, z + .123);
    scene.add(m);
  }

  const camera = new THREE.PerspectiveCamera(42, 1, 0.1, 140);
  const overview=()=>25.1*(plan?.expansion||1.26);
  const view = {
    target: new THREE.Vector3(7.5*(plan?.expansion||1.26),0,5.1*(plan?.expansion||1.26)),
    dist: overview(),
    az: Math.PI / 4,
    el: Math.PI / 4,
  };

  let composer = null;
  let bloomPass = null;
  let ssaoPass = null;
  let fxaaPass = null;

  function resizePost() {
    if (!composer) return;
    const w = window.innerWidth;
    const h = window.innerHeight;
    const pr = renderer.getPixelRatio();
    composer.setPixelRatio?.(pr);
    composer.setSize(w, h);
    if (fxaaPass) fxaaPass.material.uniforms.resolution.value.set(1 / (w * pr), 1 / (h * pr));
  }

  function applyQuality() {
    renderer.setPixelRatio(QUALITY.dpr);
    if (ssaoPass) ssaoPass.enabled = QUALITY.ssao;
    if (bloomPass) bloomPass.enabled = QUALITY.bloom;
    resizePost();
  }

  function initPostprocessing() {
    if (qs.get('nopost') === '1') return;
    if (!THREE.EffectComposer || !THREE.RenderPass) return;
    composer = new THREE.EffectComposer(renderer);
    renderer.outputEncoding = THREE.LinearEncoding;
    renderer.toneMappingExposure = 1.04;
    composer.addPass(new THREE.RenderPass(scene, camera));
    if (THREE.SSAOPass && qs.get('ssao') !== '0') {
      ssaoPass = new THREE.SSAOPass(scene, camera, window.innerWidth, window.innerHeight);
      ssaoPass.kernelRadius = 15;
      ssaoPass.minDistance = 0.0014;
      ssaoPass.maxDistance = 0.19;
      ssaoPass.output = THREE.SSAOPass.OUTPUT.Default;
      composer.addPass(ssaoPass);
    }
    if (THREE.UnrealBloomPass) {
      bloomPass = new THREE.UnrealBloomPass(
        new THREE.Vector2(window.innerWidth, window.innerHeight), 0.042, 0.25, 0.96);
      composer.addPass(bloomPass);
    }
    if (THREE.FXAAShader && THREE.ShaderPass) {
      fxaaPass = new THREE.ShaderPass(THREE.FXAAShader);
      composer.addPass(fxaaPass);
    }
    // 电影级调色与柔和暗角 Pass（暖高光 + 清透阴影 + 细腻色彩饱和，告别灰白干涩）
    if (THREE.ShaderPass) {
      const gradePass = new THREE.ShaderPass({
        uniforms: { tDiffuse: { value: null } },
        vertexShader: 'varying vec2 vUv;void main(){vUv=uv;gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.0);}',
        fragmentShader: [
          'uniform sampler2D tDiffuse;varying vec2 vUv;',
          'void main(){',
          '  vec4 c=texture2D(tDiffuse,vUv);',
          '  float luma=dot(c.rgb,vec3(0.299,0.587,0.114));',
          '  // Subtle warm sunlit highlights + cool poetic shadows',
          '  vec3 graded=mix(vec3(luma),c.rgb,.93);',
          '  graded=graded*vec3(1.03,1.01,0.985)+vec3(0.012,0.008,0.018)*(1.0-luma);',
          '  // Gentle S-curve contrast',
          '  graded=clamp((graded-0.5)*1.006+0.5,0.0,1.0);',
          '  // Soft cinema vignette',
          '  float d=distance(vUv,vec2(0.5));',
          '  graded*=1.0-0.19*smoothstep(0.36,0.74,d);',
          '  gl_FragColor=vec4(graded,c.a);',
          '}'
        ].join('\n')
      });
      composer.addPass(gradePass);
    }
    if(THREE.GammaCorrectionShader)composer.addPass(new THREE.ShaderPass(THREE.GammaCorrectionShader));
    resizePost();
    applyQuality();
  }

  const hemi = new THREE.HemisphereLight(0xdaf0ff, 0x7c6454, 0.70);
  const amb = new THREE.AmbientLight(0x302826, 0.24);
  const sun = new THREE.DirectionalLight(0xffdfb0, 1.42);
  sun.position.set(8, 13, 10);
  sun.castShadow = true;
  sun.shadow.mapSize.set(2048, 2048);  sun.shadow.camera.left = -15;
  sun.shadow.camera.right = 15;
  sun.shadow.camera.top = 15;
  sun.shadow.camera.bottom = -15;
  sun.shadow.camera.near = 1;
  sun.shadow.camera.far = 50;
  sun.shadow.bias = -0.00028;
  sun.shadow.normalBias = 0.022;
  sun.shadow.radius = 3.2;
  sun.target.position.set(7.5*(plan?.expansion||1.26),0,5.1*(plan?.expansion||1.26));
  scene.add(sun.target);

  const keySpot = new THREE.SpotLight(0xffc98c, 1.65, 20, 0.68, 0.62, 1.15);
  keySpot.position.set(4.6, 7.2, 2.8);
  keySpot.target.position.set(6.2, 0, 4.8);
  keySpot.castShadow = true;
  keySpot.shadow.mapSize.set(1024, 1024);
  keySpot.shadow.camera.near = 1;
  keySpot.shadow.camera.far = 18;
  keySpot.shadow.bias = -0.00035;
  keySpot.shadow.normalBias = 0.022;
  keySpot.shadow.radius = 4;
  scene.add(keySpot, keySpot.target);

  const moonFill = new THREE.DirectionalLight(0x88b0dc, 0.34);
  moonFill.position.set(-8, 12, -8);
  scene.add(moonFill);

  const roomSpot = new THREE.SpotLight(0xffd7a4, 1.35, 13, 0.88, 0.64, 1.15);
  roomSpot.position.set(8.8, 5.2, 1.4);
  roomSpot.target.position.set(10.4, 0, 2.9);
  roomSpot.castShadow = true;
  roomSpot.shadow.mapSize.set(1024, 1024);
  roomSpot.shadow.camera.near = 0.8;
  roomSpot.shadow.camera.far = 13;
  roomSpot.shadow.bias = -0.00035;
  roomSpot.shadow.normalBias = 0.022;
  roomSpot.shadow.radius = 3.5;
  scene.add(roomSpot, roomSpot.target);
  scene.add(hemi, amb, sun);

  const qs = new URLSearchParams(location.search);

  const AZ = Number(qs.get('az'));
  if (Number.isFinite(AZ) && qs.get('az')) view.az = AZ * Math.PI / 180;
  const DS = Number(qs.get('dist'));
  const HR = Number(qs.get('hour'));
  const HOUR_LOCK = Number.isFinite(HR) && qs.get('hour') ? HR : null;
  const SHADOW_TEST = qs.get('shadow') === '1';
  const EXPR_LOCK = qs.get('expr') || '';
  const EL = Number(qs.get('el'));
  const TX = Number(qs.get('tx'));
  const TZ = Number(qs.get('tz'));
  if (Number.isFinite(EL) && qs.get('el')) view.el = EL * Math.PI / 180;
  if (Number.isFinite(DS) && DS > 4 && DS < 40) view.dist = DS;
  if (Number.isFinite(TX) && qs.get('tx')) view.target.x = TX;
  if (Number.isFinite(TZ) && qs.get('tz')) view.target.z = TZ;

  const raycaster = new THREE.Raycaster();
  const faders = [];          // { obj, mats, target }
  const occluderMeshes = [];  // meshes for raycast
  const lamps = [];
  const roomLights = [];
  const windowMats = [];
  const cityMats = [];
  let interior;
  const roomLabels = [];
  let lastWindowDay = null;

  const neon = 0xf0b878;

  // Lightweight bounce shading shared by opaque room surfaces. Never punch
  // holes in walls. The actor is rendered with the same depth buffer.
  const indoorNight={value:0};
  if(window.parent!==window)document.documentElement.dataset.light=parent.document.documentElement.dataset.light||'night';
  function shadeInterior(m){
    if(!m||m.userData.tideShade||!m.isMeshStandardMaterial)return;
    m.userData.tideShade=true;
    m.onBeforeCompile=shader=>{
      shader.uniforms.tideNight=indoorNight;
      shader.vertexShader='varying vec3 tideWorld;\n'+shader.vertexShader.replace(
        '#include <begin_vertex>','#include <begin_vertex>\n tideWorld=(modelMatrix*vec4(transformed,1.)).xyz;');
      shader.fragmentShader='varying vec3 tideWorld; uniform float tideNight;\n'+shader.fragmentShader.replace(
        '#include <tonemapping_fragment>',[
          'float foot=smoothstep(.015,.68,tideWorld.y);',
          'float top=1.-smoothstep(2.18,2.62,tideWorld.y);',
          'vec3 bounce=mix(vec3(.75,.68,.64),vec3(1.),foot)*(.89+.11*top);',
          'gl_FragColor.rgb*=bounce*mix(vec3(1.),vec3(.82,.73,.78),tideNight);',
          '#include <tonemapping_fragment>'
        ].join('\n'));
    };
  }

  // ------------------------------------------------------------ 工具
  const clamp = (v, a, b) => Math.max(a, Math.min(b, v));
  const dist2 = (a, b) => Math.hypot(a[0] - b[0], a[1] - b[1]);

  // ------------------------------------------------------------ 第一人称（TA视角）
  // 站在她所在的位置、用她的眼睛高度看这个家；拖动看四周，房间按钮可切换。
  const GALLERY_VIEWS = {
    "gallery-entry": { label: "入口", pos: [13.55, 7.65], look: [14.65, 6.8] },
    "gallery-west": { label: "西墙", pos: [13.55, 5.0], look: [12.45, 4.8] },
    "gallery-east": { label: "东墙", pos: [13.55, 3.0], look: [14.72, 3.4] },
    "gallery-north": { label: "北墙", pos: [13.55, 2.2], look: [13.4, 0.9] },
  };
  const fp = {
    on: false,
    pos: new THREE.Vector3(6.3, 1.52, 4.4),
    yaw: 0,
    pitch: 0,
    eye: 1.52,
    room: '',
    her: false,
    oldFov: 42,
    savedTarget: null,
    savedDist: 20,
    savedAz: Math.PI / 4,
    savedEl: Math.PI / 4,
  };

  function now() { return Date.now() / 1000 + skew; }

  function hourOf(t) {
    const d = new Date(t * 1000);
    return d.getHours() + d.getMinutes() / 60;
  }

  const routePos=roomPosition;

  function herPos(t) {
    if (!state) return [6.3, 4.4];
    return routePos(state.her.route, state.her.route_at, state.her.speed, t);
  }

  function mat(color, o = {}) {
    return new THREE.MeshStandardMaterial({
      color:new THREE.Color(color).convertSRGBToLinear().lerp(new THREE.Color(color),.24),
      metalness: o.metal != null ? o.metal * .65 : 0,
      roughness: o.rough != null ? o.rough : 0.76,
      emissive: o.emissive != null ? o.emissive : 0x000000,
      emissiveIntensity: o.ei != null ? o.ei : 1,
      transparent: false,
      opacity: 1,
      envMapIntensity: 0.3,
      flatShading: false,
    });
  }

  function box(w, h, d, m, x, y, z) {
    const mesh = new THREE.Mesh(new THREE.BoxGeometry(w, h, d), m);
    mesh.position.set(x, y, z);
    mesh.castShadow = true;
    mesh.receiveShadow = true;
    return mesh;
  }

  function rbox(w, h, d, r, m, x, y, z) {
    const radius = Math.min(r, w * 0.45, d * 0.45, h * 0.45);
    const geo = (THREE.RoundedBoxGeometry && radius > 0.002)
      ? new THREE.RoundedBoxGeometry(w, h, d, 2, radius)
      : new THREE.BoxGeometry(w, h, d);
    const mesh = new THREE.Mesh(geo, m);
    mesh.position.set(x, y, z);
    mesh.castShadow = true;
    mesh.receiveShadow = true;
    return mesh;
  }
  function cyl(rt, rb, h, m, x, y, z, seg = 18) {
    const mesh = new THREE.Mesh(new THREE.CylinderGeometry(rt, rb, h, seg), m);
    mesh.position.set(x, y, z);
    mesh.castShadow = true;
    mesh.receiveShadow = true;
    return mesh;
  }

  function addEdges(mesh, color = neon, opacity = 0.22) {
    const line = new THREE.LineSegments(
      new THREE.EdgesGeometry(mesh.geometry),
      new THREE.LineBasicMaterial({ color, transparent: true, opacity }));
    line.position.copy(mesh.position);
    line.rotation.copy(mesh.rotation);
    line.scale.copy(mesh.scale);
    return line;
  }

  /** 注册可淡出对象（整组/单件），把所有材质收集起来 */
  function registerFade(obj) {
    const mats = [];
    obj.traverse(o => {
      if (o.isMesh && o.material) {
        if (Array.isArray(o.material)) mats.push(...o.material);
        else mats.push(o.material);
        o.userData.fader = obj;
      }
    });
    const rec = { obj, mats: [...new Set(mats)], target: 1 };
    for (const m of rec.mats) shadeInterior(m);
    faders.push(rec);
    obj.userData.fadeRec = rec;
    return rec;
  }

  // ------------------------------------------------------------ 地面
  function makeFloorTexture(base) {
    const c = document.createElement('canvas');
    c.width = c.height = 256;
    const g = c.getContext('2d');
    g.fillStyle = base;
    g.fillRect(0, 0, 256, 256);
    const lg = g.createLinearGradient(0, 0, 256, 256);
    lg.addColorStop(0, 'rgba(140,190,235,.06)');
    lg.addColorStop(1, 'rgba(0,0,0,.18)');
    g.fillStyle = lg;
    g.fillRect(0, 0, 256, 256);
    g.strokeStyle = 'rgba(120,160,200,.35)';
    g.lineWidth = 3;
    g.strokeRect(0, 0, 256, 256);
    g.strokeStyle = 'rgba(103,232,249,.10)';
    g.lineWidth = 1;
    g.strokeRect(10, 10, 236, 236);
    const t = new THREE.CanvasTexture(c);
    t.wrapS = t.wrapT = THREE.RepeatWrapping;
    t.anisotropy = 8;
    return t;
  }

  const FLOOR_TEX = makeFloorTexture('#101a26');

  // Shared material maps. Plank ends and grain wrap across tile boundaries.
  function surface(size,paint){
    const canvas=document.createElement('canvas');
    canvas.width=canvas.height=size;
    const g=canvas.getContext('2d');
    let seed=23481;
    const noise=()=>((seed=Math.imul(seed,1664525)+1013904223>>>0)/4294967296);
    paint(g,noise);
    const t=new THREE.CanvasTexture(canvas);
    t.wrapS=t.wrapT=THREE.RepeatWrapping;t.anisotropy=8;
    t.encoding=THREE.sRGBEncoding;
    return t;
  }
  function makeWoodTexture(shades){
    return surface(1024,(g,r)=>{
      g.fillStyle='#68422e';g.fillRect(0,0,1024,1024);
      for(let i=0;i<12;i++){
        const y=i*1024/12,h=1024/12-2.2;
        for(let j=-1;j<2;j++){
          const x=512*j+(i*161)%512;
          g.fillStyle=shades[Math.floor(r()*shades.length)];
          g.fillRect(x+2,y,510,h);
          for(let k=0;k<52;k++){
            const b=y+5+r()*(h-10);
            g.lineWidth=.6+r()*2;
            g.strokeStyle=k%3?'rgba(80,33,5,.093)':'rgba(255,228,173,.29)';
            g.beginPath();g.moveTo(x+2,b);
            g.bezierCurveTo(x+160,b-12*r(),x+205,b+12*r(),x+511,b+r()*3);
            g.stroke();
          }
          g.fillStyle='#fff8d777';g.fillRect(x+2,y+1,510,1.6);
        }
      }
    });
  }
  const WOOD_TEX=makeWoodTexture(['#e9b17e','#dd9f6c','#eac195','#db9763','#f2c79e']);
  const WOOD_DARK_TEX=makeWoodTexture(['#905741','#8a5845','#a5654c','#a0745d']);
  const STONE_TEX=surface(512,(g,r)=>{
    g.fillStyle='#918776';g.fillRect(0,0,512,512);
    for(let i=0;i<4;i++){
      g.fillStyle=i===1?'#d4dbcf':'#ede3cd';g.fillRect(i%2*256,Math.floor(i/2)*256,252,252);
    }
    for(let j=0;j<2600;j++){
      g.fillStyle=['#81786a30','#ffffff70','#986e5040','#66809151'][j%4];
      g.beginPath();g.ellipse(r()*512,r()*512,r()*5,r()*3,r()*3,0,6.284);g.fill();
    }
  });
  // Shared linear height/roughness fields, separate from sRGB albedo.
  const grain=surface(256,(g,r)=>{
    g.fillStyle='#e1e1e1';g.fillRect(0,0,256,256);
    for(let j=0;j<23000;j++){
      g.fillStyle=j%3?'#ffffff68':'#30303047';g.fillRect(r()*256,r()*256,1.4,1.4);
    }
  });
  const brushed=surface(256,(g,r)=>{
    g.fillStyle='#dbdbdb';g.fillRect(0,0,256,256);
    for(let j=0;j<2400;j++){
      g.fillStyle=j%2?'#ffffff56':'#342c282f';g.fillRect(r()*256,r()*256,8+r()*76,.7);
    }
  });
  const ripples=surface(256,(g,r)=>{
    g.fillStyle='#777';g.fillRect(0,0,256,256);
    for(let j=0;j<460;j++){
      g.strokeStyle=j%2?'#dddddd88':'#35353577';g.beginPath();
      g.ellipse(r()*256,r()*256,4+r()*23,1.8,.08,0,Math.PI);g.stroke();
    }
  });
  for(const t of [grain,brushed,ripples])t.encoding=THREE.LinearEncoding;
  ripples.repeat.set(3,5);
  const plaster=surface(512,(g,r)=>{
    g.fillStyle='#c5c4bc';g.fillRect(0,0,512,512);
    for(const size of [64,16,4,1]){
      for(let j=0;j<512*512/(size*size);j++){
        g.fillStyle=j%2?'#473e3209':'#ffffff15';
        g.fillRect(r()*512,r()*512,size*r()*1.7,size);
      }
    }
    for(let j=0;j<460;j++){
      g.fillStyle='#514e463e';g.beginPath();g.arc(r()*512,r()*512,.3+r()**4*1.8,0,6.284);g.fill();
    }
    for(const x of [0,256]){
      g.fillStyle='#55544e62';g.fillRect(x,0,1,512);
      g.fillStyle='#ffffff60';g.fillRect(x+1,0,1,512);
      for(const y of [74,438])for(const [dy,c] of [[1,'#faf8ed'],[0,'#77746b']]){
        g.fillStyle=c;g.beginPath();g.arc(x+40,y+dy,2.8,0,6.284);g.fill();
      }
    }
  });
  // Bake the tile transform into UVs so all wall spans share one GPU texture.
  function tileUV(geometry, repeatX, repeatY, offsetY=0){
    const uv=geometry.attributes.uv;
    for(let i=0;i<uv.count;i++)uv.setXY(i,uv.getX(i)*repeatX,uv.getY(i)*repeatY+offsetY);
  }
  const timber=surface(512,(g,r)=>{
    g.fillStyle='#c79870';g.fillRect(0,0,512,512);
    for(let j=0;j<820;j++){
      const y=r()*512;
      g.beginPath();g.lineWidth=.35+r()*1.1;
      g.strokeStyle=j%4?'#59301b1a':'#ffebbf4a';
      for(let x=0;x<=512;x+=4)g.lineTo(x,y+Math.sin(x*Math.PI/128+y*.09)*1.2+Math.sin(x*Math.PI/256+y*.042)*4);
      g.stroke();
    }
  });
  const stoneTop=surface(512,(g,r)=>{
    g.fillStyle='#deceba';g.fillRect(0,0,512,512);
    for(let i=0;i<12000;i++){
      g.fillStyle=['#9e7d653d','#faf2de94','#56423a24','#cfaf8d51'][i%4];
      g.fillRect(512*r(),512*r(),.4+r()*2,.4+r()*1.6);
    }
  });
  const weave=surface(256,(g,r)=>{
    g.fillStyle='#f0f1ed';g.fillRect(0,0,256,256);
    for(let i=0;i<256;i+=3){
      g.fillStyle=i%2?'#96847848':'#72585537';
      g.fillRect(i,0,1,256);g.fillRect(0,i,256,1);
    }
  });
  weave.repeat.set(3,2);
  function makeRugTexture(pattern){
    return surface(512,(g,r)=>{
      if(pattern!=='living'){
        const bedroom=pattern==='bed';
        g.fillStyle=bedroom?'#e3c1a1':'#7b9d90';g.fillRect(0,0,512,512);
        const colors=bedroom?['#fff2da','#c1876f','#f6d3ac']:['#abc2a8','#e5cd97','#456f6d'];
        for(let i=0;i<7;i++){
          g.beginPath();g.strokeStyle=colors[i%3];g.lineWidth=i===3?13:4;
          if(bedroom)g.arc(311,544,170+i*32,Math.PI,Math.PI*2);
          else g.strokeRect(18+i*9,18+i*9,476-i*18,476-i*18);
          g.stroke();
        }
        if(bedroom){
          g.fillStyle='#ca886a';g.beginPath();g.ellipse(144,141,28,69,0,0,Math.PI*2);g.fill();
          g.fillStyle='#fff2d8';g.fillRect(0,222,512,6);
        }else for(let j=0;j<5;j++)for(let i=0;i<5;i++){
          g.save();g.translate(98+i*79,98+j*79);g.rotate(Math.PI/4);g.strokeStyle=colors[2];g.lineWidth=2;g.strokeRect(-25,-25,50,50);g.restore();
        }
        return;
      }
      // Faded indigo kilim. Pattern and woven flecks are baked only once.
      g.fillStyle='#486574';g.fillRect(0,0,512,512);
      const diamond=(x,y,a,b,c)=>{
        g.fillStyle=c;g.beginPath();g.moveTo(x-a,y);g.lineTo(x,y-b);g.lineTo(x+a,y);g.lineTo(x,y+b);g.fill();
      };
      for(const [d,col,l] of [[3,'#bba38a',5],[11,'#a19c88',2],[28,'#cfb599',3],[34,'#af9172',1],[48,'#92a8a3',2]]){
        g.lineWidth=l;g.strokeStyle=col;g.strokeRect(d,d,512-2*d,512-2*d);
      }
      for(let side=0;side<4;side++){
        for(let i=0;i<25;i++){
          diamond(28+i*19,19,7,4,i%2?'#c28c72':'#e7ccaa');
          diamond(40+i*18,40,3,2,'#c1b399');
        }
        g.translate(512,0);g.rotate(Math.PI/2);
      }
      for(let j=-5;j<=5;j++)for(let i=-4;i<=4;i++){
        const x=256+i*44,y=256+j*36;
        if(Math.abs(j)*.8+Math.abs(i)<4)continue;
        diamond(x,y,9,8,'#829a9a');diamond(x,y,5,4,'#496576');
      }
      for(const [size,color] of [[158,'#9fb1aa'],[153,'#314e62'],[142,'#cfaa8a'],[138,'#b97e68'],[119,'#b98a72'],[105,'#d7b892'],[100,'#546f76'],[75,'#415f6c'],[64,'#e0b994'],[51,'#a8705d'],[21,'#d6b898']])
        diamond(256,256,size,size*1.13,color);
      for(let i=0;i<512;i+=2){
        g.fillStyle='rgba(255,232,200,'+(.025+r()*.1)+')';g.fillRect(0,i,512,1);
        g.fillStyle='#33211218';g.fillRect(i,0,1,512);
      }
      for(let i=0;i<22000;i++){g.fillStyle=i%2?'#fcdfbe28':'#24192320';g.fillRect(r()*512,r()*512,1+3*r(),1)}
    });
  }

  function makeArtTexture(seed) {
    const c = document.createElement('canvas');
    c.width = 320;
    c.height = 200;
    const g = c.getContext('2d');
    const r = Math.random;
    const bg = g.createLinearGradient(0, 0, 320, 200);
    bg.addColorStop(0, '#0a1826');
    bg.addColorStop(1, '#14324a');
    g.fillStyle = bg;
    g.fillRect(0, 0, 320, 200);
    const px = 90 + r() * 140, py = 85 + r() * 40, rad = 26 + r() * 28;
    const pg = g.createRadialGradient(px - rad * 0.3, py - rad * 0.3, rad * 0.1, px, py, rad);
    pg.addColorStop(0, 'rgba(160,240,255,.9)');
    pg.addColorStop(1, 'rgba(20,80,120,.2)');
    g.fillStyle = pg;
    g.beginPath(); g.arc(px, py, rad, 0, Math.PI * 2); g.fill();
    g.strokeStyle = 'rgba(120,230,255,.55)';
    g.lineWidth = 2;
    g.beginPath(); g.ellipse(px, py, rad * 1.7, rad * 0.45, -0.4, 0, Math.PI * 2); g.stroke();
    for (let i = 0; i < 40; i++) {
      g.fillStyle = 'rgba(200,240,255,' + (0.2 + r() * 0.6) + ')';
      g.fillRect(r() * 320, r() * 200, 1.4, 1.4);
    }
    return new THREE.CanvasTexture(c);
  }

  function addArt(x, y, z, w, h, rotY) {
    const g = new THREE.Group();
    const frame = box(w, h, 0.05, mat(0x0b131b, { metal: 0.6, rough: 0.35 }), 0, 0, 0);
    const art = box(w - 0.08, h - 0.08, 0.02,
      new THREE.MeshBasicMaterial({ map: makeArtTexture(x * 3 + z), color: 0xbfeaff }), 0, 0, 0.035);
    g.add(frame, art);
    const rim = box(w + 0.04, 0.012, 0.02,
      new THREE.MeshBasicMaterial({ color: neon, transparent: true, opacity: 0.35 }), 0, h / 2, 0.03);
    g.add(rim);
    g.position.set(x, y, z);
    g.rotation.y = rotY;
    scene.add(g);
  }

  function addGalleryFrame(x, y, z, w, h, rotY, url) {
    const g = new THREE.Group();
    g.add(box(w + 0.08, h + 0.08, 0.06, mat(0x0a1118, { metal: 0.7, rough: 0.3 }), 0, 0, 0));
    g.add(box(w, h, 0.03, mat(0x1a2733, { metal: 0.4, rough: 0.5 }), 0, 0, 0.03));
    let material;
    if (url) {
      const tex = new THREE.TextureLoader().load(url, undefined, undefined, () => {});
      tex.colorSpace = THREE.SRGBColorSpace;
      material = new THREE.MeshBasicMaterial({ map: tex, side: THREE.DoubleSide });
    } else {
      material = new THREE.MeshStandardMaterial({
        color: 0x1d2a35, metalness: 0.1, roughness: 0.9, emissive: 0x0a151d, emissiveIntensity: 0.6,
      });
    }
    const art = new THREE.Mesh(new THREE.PlaneGeometry(w - 0.10, h - 0.10), material);
    art.position.z = 0.05;
    g.add(art);
    g.add(box(w + 0.12, 0.012, 0.02,
      new THREE.MeshBasicMaterial({ color: neon, transparent: true, opacity: 0.35 }), 0, h / 2, 0.04));
    g.position.set(x, y, z);
    g.rotation.y = rotY;
    scene.add(g);
  }

  async function buildGallery() {
    let items = [];
    try {
      items = await fetch('/art/index.json', { cache: 'no-store' }).then(r => r.json());
      if (!Array.isArray(items)) items = [];
    } catch (e) {}
    const latest = items.slice(-12).reverse(); // 最新的先挂
    const slots = [];
    // 北墙 3 幅
    for (let i = 0; i < 3; i++) slots.push([12.95 + i * 0.62, 1.42, 0.88, 0.46, 0.62, 0]);
    // 西墙 5 幅（避开 z=3 的门）
    for (let i = 0; i < 5; i++) slots.push([12.47, 1.42, 4.15 + i * 0.66, 0.46, 0.62, Math.PI / 2]);
    // 东墙 4 幅
    for (let i = 0; i < 4; i++) slots.push([14.73, 1.42, 1.35 + i * 0.66, 0.46, 0.62, -Math.PI / 2]);
    slots.forEach((s, i) => {
      const it = latest[i];
      let url = null;
      if (it) {
        const name = String(it.image || '').split(/[\\/]/).pop();
        if (name) url = '/art/file/' + encodeURIComponent(name);
      }
      addGalleryFrame(s[0], s[1], s[2], s[3], s[4], s[5], url);
    });
    // 长画廊的两盏顶灯
    for (const z of [3.1, 6.5]) {
      const lamp = new THREE.PointLight(0xffe0b0, 1.25, 5.0);
      lamp.position.set(13.45, 2.25, z);
      scene.add(lamp);
    }
  }
  const FLOOR_COLORS = {
    her_room: 0x9db8d0,
    dad_room: 0x8fa8c0,
    living: 0xa8c0d8,
    kitchen: 0x8090a0,
    toilet: 0x90a8b8,
    balcony: 0x708898,
  };

  let garden,visiting=false,trip=null,cameraMove=null,homeView=null;
  const reducedMotion=matchMedia('(prefers-reduced-motion: reduce)');
  let chore=null;
  let inspecting=false;
  function inspectRoom(room){
    hideInvite();bubble.style.display='none';
    if(room?.id==='laundry'){utility(true);return;}
    tracking(false);inspecting=!!room;$('wide').hidden=!room;
    if(room){
      const [x,z,w,d]=room.rect;
      panGoal.set(x+w/2,.53,z+d/2);
      cameraMove={az:Math.PI*.36,el:room.id==='toilet'?1.29:1.075,dist:Math.min(32,Math.max(8.4,d*1.93,w*1.76/camera.aspect))};
    }else{
      panGoal.set(7.5*(plan?.expansion||1.26),0,5.1*(plan?.expansion||1.26));cameraMove={az:Math.PI/4,el:Math.PI/4,dist:overview()};
    }
    if(reducedMotion.matches)panSmooth.copy(panGoal);
  }
  function ensureInterior(){
    if(interior)return;
    interior=makeInterior(scene,THREE,plan,{mat,box,rbox,cyl,weave,quip,timber,grain,brushed});
    scene.traverse(node=>{if(node.isMesh&&node.userData.special)interactive.push(node);});
  }
  function utility(show){
    if(show)ensureInterior();
    hideInvite();
    if(inspecting)inspectRoom(null);
    tracking(false);
    if(visiting)visitGarden(false);
    $('chores').hidden=!show;
    document.body.classList.toggle('in-utility',show);
    if(!show)chore=null;
    if(show){
      const [x,z]=interior.center;
      panGoal.set(x,.72,z);
      cameraMove={az:Math.PI*.36,el:1.04,dist:Math.max(7.92,6.96/camera.aspect)};
    }else{
      panGoal.set(7.5*(plan?.expansion||1.26),0,5.1*(plan?.expansion||1.26));cameraMove={az:Math.PI/4,el:Math.PI/4,dist:overview()};
    }
    if(reducedMotion.matches)panSmooth.copy(panGoal);
  }
  async function doChore(id){
    holdRoutine();parent.tideTone?.('tap');
    const phase=interior.stage();
    if(id==='wash'&&(phase===1||phase===3)){
      if(state?.her.inHouse&&!state.her.asleep)say(interior.apply(id));return;
    }
    if(await walkTo(...interior.point(id),null)){
      chore={id,end:state.her.end};
      if(now()+1<chore.end&&Math.random()<.48)say(quip('来咯～','给我留个位置呀','你等我一下下'),1600);
    }
  }
  $('utility').onclick=()=>utility($('chores').hidden);
  $('away').onclick=()=>utility(false);
  $('wash').onclick=()=>doChore('wash');
  $('tend').onclick=()=>doChore('tend');
  function visitGarden(value){
    hideInvite();
    if(value&&!$('chores').hidden)utility(false);
    if(inspecting)inspectRoom(null);
    tracking(false);
    if(value&&!visiting)homeView={az:view.az,el:view.el,dist:view.dist,center:panGoal.clone()};
    visiting=value;
    roomLabels.forEach(s=>{s.visible=!value;});
    $('wide').hidden=true;
    document.body.classList.toggle('in-garden',value);
    $('visit').textContent=value?'回家':'花园';
    $('visit').setAttribute('aria-pressed',String(value));
    $('garden-tools').hidden=!value;
    cameraMove=value?{az:-Math.PI/2,el:.81,dist:plan.expansion*Math.min(44,Math.max(15,29/camera.aspect))}:homeView;
    if(value)panGoal.set(7.5*plan.expansion,0,-3.13*plan.expansion);
    else if(homeView)panGoal.copy(homeView.center);
    if(reducedMotion.matches)panSmooth.copy(panGoal);
  }
  async function walkTo(x,z,id){
    hideInvite();invitation=null;
    const d=await postHouse('/api/house/move',{x,z});
    if(!d?.house){say(d?.msg||'暂时走不过去');return;}
    state=d.house;
    trip=id?{id,end:state.her.end,arrived:false}:null;
    updateHud();
    return true;
  }
  async function useGarden(id){
    parent.tideTone?.('tap');
    holdRoutine();
    if(!visiting)visitGarden(true);
    if(id==='lamp'){
      const reply=garden.act(id);
      if(state?.her.inHouse&&!state.her.asleep&&herPos(now())[1]<0){
        if(Math.random()<.57)say(reply);
        parent.Tide?.rememberDay('lamp');
      }
      return;
    }
    const spot=garden.spots[id];
    if(trip?.id===id&&trip.arrived){
      trip.auto=false;focusSpot(id);say(garden.act(id));
      roomPet.react(id==='water'?'flowers':id);return;
    }
    if(trip?.id===id){say(quip('催什么嘛，我腿又没你长。','这就到啦','跑着呢跑着呢…'));return;}
    if(await walkTo(...spot.at,id)){
      if(now()<trip.end-.8&&Math.random()<.64)say(({tree:'等我站好你再摇哦',swing:'嘿嘿，今天归你推。',water:'等下，水壶给我～'})[id],1900);
    }
  }
  function focusSpot(id){
    const spot=garden.spots[id];
    tracking(false);
    panGoal.set(spot.anchor[0],1.02,spot.anchor[2]);
    cameraMove={az:-Math.PI/2+(id==='swing'?-.27:.23),el:.49,dist:Math.min(17,Math.max(9.15,7/camera.aspect))};
    $('wide').hidden=false;
    if(reducedMotion.matches)panSmooth.copy(panGoal);
  }
  function setupGarden(){
    $('wide').onclick=()=>visiting?visitGarden(true):inspectRoom(null);
    $('visit').onclick=()=>{
      parent.tideTone?.('tap');visitGarden(!visiting);
      if(!visiting&&state?.her.room==='garden')walkTo(6.22,1.03);
    };
    for(const [id,spot] of Object.entries(garden.spots)){
      const btn=document.createElement('button');
      btn.textContent=spot.label;btn.dataset.spot=id;
      btn.onclick=()=>useGarden(id);$('garden-tools').append(btn);spot.btn=btn;
    }
  }
  function updateGarden(ts,h){
    if(invitation&&(!state?.her.inHouse||state.her.asleep||state.her.end!==invitation.end))invitation=null;
    if(invitation&&now()>=invitation.end){
      const {action,lines,item}=invitation;
      invitation=null;
      if(!item.on&&['coffee','table','shelf','tv'].includes(item.kind))interact(item,true);
      roomPet.react(action);
      say(quip(...lines),4100);
    }
    if(chore&&(!state?.her.inHouse||state.her.end!==chore.end||state.her.asleep))chore=null;
    if(chore&&now()>=chore.end){
      const {id}=chore;chore=null;
      roomPet.react(id==='wash'?'greet':'flowers');
      say(interior.apply(id));parent.tideTone?.('tap');
    }
    if(trip&&(!state?.her.inHouse||state.her.end!==trip.end||state.her.asleep))trip=null;
    if(trip&&!trip.arrived&&now()>=trip.end){
      trip.arrived=true;
      roomPet.react(trip.id==='water'?'flowers':trip.id);
      const line=garden.act(trip.id);
      if(!trip.auto){
        if(visiting)focusSpot(trip.id);
        say(line);parent.Tide?.rememberDay(trip.id);
      }
    }
    garden.tick(ts/1000,h);
    if(!visiting||fp.on)return;
    for(const [id,spot] of Object.entries(garden.spots)){
      const p=project3(...spot.anchor),btn=spot.btn;
      btn.hidden=!p.visible||p.x<24||p.x>innerWidth-24||p.y<26||p.y>innerHeight-35;
      if(id!=='lamp'&&btn.textContent!==garden.label(id))btn.textContent=garden.label(id);
      const transform='translate3d('+Math.round(p.x)+'px,'+Math.round(p.y)+'px,0) translate(-50%,-100%)';
      if(btn.style.transform!==transform)btn.style.transform=transform;
      if(id==='lamp'&&btn.getAttribute('aria-pressed')!==String(garden.lit)){
        btn.setAttribute('aria-pressed',String(garden.lit));btn.textContent=garden.lit?'关庭院灯':'开庭院灯';
      }
    }
  }
  function buildFloors() {
    const [sx, sy, sw, sh] = plan.slab;
    const base = box(sw, 0.16, sh, mat(0x0b131c, { metal: 0.5, rough: 0.6 }), sx + sw / 2, -0.11, sy + sh / 2);
    scene.add(base);
    for (const room of plan.rooms) {
      const [x, y, w, h] = room.rect;
      if (room.id === 'hall') continue;
      const isWood = room.floor === 'wood';
      const tex = isWood ? WOOD_TEX : (room.id === 'balcony' ? WOOD_DARK_TEX : STONE_TEX);
      const cell = isWood ? 3.1 : 1.22;
      const m = new THREE.MeshStandardMaterial({
        map: tex,
        color: isWood?0xfff2dd:0xc6e1f5,
        bumpMap:tex,bumpScale:isWood?.017:.009,
        metalness: .025,roughnessMap:grain,
        roughness: isWood?.64:.43,
        envMapIntensity: isWood?.36:.48,
      });
      // Bake edge and footprint occlusion in metres. No additional frame passes.
      const geo=new THREE.PlaneGeometry(w,h,Math.ceil(w*13),Math.ceil(h*13));
      tileUV(geo,Math.max(1,w/cell),Math.max(1,h/cell));
      geo.rotateX(-Math.PI/2);
      const points=geo.attributes.position,shading=[];
      const solids=plan.furniture.filter(o=>o.t!=='rug'&&Array.isArray(o.r)&&
        o.r[0]<x+w&&o.r[0]+o.r[2]>x&&o.r[1]<y+h&&o.r[1]+o.r[3]>y);
      for(let i=0;i<points.count;i++){
        const px=points.getX(i),pz=points.getZ(i);
        const edge=Math.min(w/2-Math.abs(px),h/2-Math.abs(pz));
        let shade=(1-.54*Math.exp(-edge*6.4))*(1-.19*Math.exp(-edge*1.4));
        for(const {r:[u,v,c,d]} of solids){
          const dx=Math.max(0,Math.abs(x+w/2+px-u-c/2)-c/2);
          const dz=Math.max(0,Math.abs(y+h/2+pz-v-d/2)-d/2);
          shade*=1-.44*Math.exp(-6.4*Math.hypot(dx,dz));
        }
        shading.push(shade,shade*.98,shade*.96);
      }
      geo.setAttribute('color',new THREE.Float32BufferAttribute(shading,3));
      m.vertexColors=true;m.transparent=false;
      const floor=new THREE.Mesh(geo,m);
      floor.receiveShadow=true;floor.position.set(x+w/2,.02,y+h/2);scene.add(floor);
      if (room.id !== 'balcony'){
        const lamp=new THREE.PointLight(0xffd7a8,0,Math.min(6.4,Math.max(w,h)*.82),1.95);
        lamp.userData.zone=room.id;
        lamp.position.set(x+w*.49,2.17,y+h*.49);
        scene.add(lamp);
        roomLights.push(lamp);
      }
    }
  }

  // ------------------------------------------------------------ 墙
  const WALL_H = 2.55;
  const CURB_H = 0.32;

  function wallSeg(x1, z1, x2, z2, h, yBase = 0) {
    const len = Math.hypot(x2 - x1, z2 - z1);
    if (len < 0.02) return;
    const vertical = Math.abs(z2 - z1) > Math.abs(x2 - x1);
    const m=mat(0xffffff,{metal:.01,rough:.87});
    m.map=plaster;
    // Keep wainscot and crown heights continuous across the cuts at windows.
    m.bumpMap=m.map;m.bumpScale=.015;m.roughnessMap=grain;
    if(h>.81&&!yBase){
      const frame=new THREE.Group();frame.position.set((x1+x2)/2,0,(z1+z2)/2);
      if(vertical)frame.rotation.y=Math.PI/2;
      finishFurniture(frame,'wall',len,h);scene.add(frame);
    }
    const mesh = box(len, h, 0.1, m,
      (x1 + x2) / 2, yBase + h / 2, (z1 + z2) / 2);
    tileUV(mesh.geometry,Math.max(1,Math.round(len/2.3)),h/WALL_H,yBase/WALL_H);
    if (vertical) mesh.rotation.y = Math.PI / 2;
    scene.add(mesh);
    registerFade(mesh);
    occluderMeshes.push(mesh);
    // 踢脚线（只在地面层）
    if (yBase < 0.1 && h > 0.5) {
      const base = box(len, 0.1, 0.14, mat(0x573726, { metal: 0.05, rough: 0.69 }),
        (x1 + x2) / 2, yBase + 0.05, (z1 + z2) / 2);
      if (vertical) base.rotation.y = Math.PI / 2;
      scene.add(base);
    }
    // Maple cap
    const top = box(len,.045,.147,mat(0xefbc85,{rough:.61,metal:.03}),
      (x1 + x2) / 2, yBase + h + 0.006, (z1 + z2) / 2);
    if (vertical) top.rotation.y = Math.PI / 2;
    scene.add(top);
  }

  // Close the cutaway only for eye-level cameras. Solid panels fill the
  // same split wall spans that the overhead view reduces to a low curb.
  const enclosure=new THREE.Group();
  enclosure.visible=false;scene.add(enclosure);
  const ceilingLights=[],hands=[];
  const roof=new THREE.Group(),clouds=new THREE.Group();
  scene.add(roof,clouds);
  const haze=new THREE.ShaderMaterial({
    side:THREE.BackSide,depthWrite:false,
    uniforms:{edge:{value:new THREE.Color()},zenith:{value:new THREE.Color()}},
    vertexShader:`varying float altitude;
      void main(){altitude=normalize(position).y;gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.);}`,
    fragmentShader:`varying float altitude;uniform vec3 edge,zenith;
      void main(){gl_FragColor=vec4(mix(edge,zenith,smoothstep(-.04,.58,altitude)),1.);
      #include <tonemapping_fragment>
      #include <encodings_fragment>
      }`
  });
  const dome=new THREE.Mesh(new THREE.SphereGeometry(115,48,32),haze);
  dome.renderOrder=-10;scene.add(dome);
  const vapor=new THREE.MeshLambertMaterial({color:0xffffff,emissive:0x999999});
  function buildRoof(){
    const [w,d]=plan.size,base=WALL_H+.14,rise=2.38,angle=Math.atan2(rise,d/2);
    const tiles=new THREE.MeshStandardMaterial(pbr('roof',10,4)),trim=mat(0x613e2c);
    for(const side of [-1,1]){
      const slope=box(w+1,.16,(d/2+.54)/Math.cos(angle),tiles,w/2,base+rise/2-.24*Math.tan(angle),d/2+side*(d/4+.24));
      slope.rotation.x=side*angle;
      for(const edge of [-1,1]){
        const fascia=box(.08,.22,d/2/Math.cos(angle)+.57,trim,w/2+edge*(w/2+.5),slope.position.y,slope.position.z);
        fascia.rotation.x=slope.rotation.x;roof.add(fascia);
      }
      roof.add(slope,box(w+1,.23,.13,trim,w/2,base-.24,d/2+side*(d/2+.48)));
      const shape=new THREE.Shape();
      shape.moveTo(0,0);shape.lineTo(d/2,rise);shape.lineTo(d,0);
      const gable=new THREE.Mesh(new THREE.ExtrudeGeometry(shape,{depth:.1,bevelEnabled:false}),mat(0xe4d4bb));
      gable.rotation.y=-Math.PI/2;gable.position.set(side<0?.05:w+.05,base-.03,0);
      gable.castShadow=gable.receiveShadow=true;roof.add(gable);
    }
    roof.add(box(w+1,.18,.28,trim,w/2,base+rise,d/2));
    const bank=new THREE.InstancedMesh(new THREE.SphereGeometry(1,18,12),vapor,240);
    const puff=new THREE.Object3D();
    for(let i=0;i<240;i++){
      const n=Math.floor(i/10),a=n*2.4,r=48+17*(n%3),k=i%10-4.5;
      const h=1.2+(1-Math.abs(k)/5)*(1.4+Math.sin(i*43));
      puff.position.set(Math.cos(a)*r-k*1.8*Math.sin(a),12+n%5*5+h*.56,Math.sin(a)*r+k*1.8*Math.cos(a));
      puff.scale.set(3+h,h,3.5);puff.updateMatrix();bank.setMatrixAt(i,puff.matrix);
    }
    clouds.add(bank);
  }
  function buildCeilings(){
    const finish=surface(512,(g,r)=>{
      g.fillStyle='#fff4e0';g.fillRect(0,0,512,512);
      for(const k of [13,19,22]){
        g.strokeStyle=k===19?'#ffe8b9':'#d4ba98';g.lineWidth=k===19?4:1.3;
        g.strokeRect(k,k,512-2*k,512-2*k);
      }
      for(let i=0;i<12000;i++){g.fillStyle=i%2?'#9e76521a':'#ffffff61';g.fillRect(r()*512,r()*512,1,1);}
    });
    const ceiling=new THREE.MeshStandardMaterial({map:finish,bumpMap:finish,bumpScale:.008,roughness:.92});
    const trim=new THREE.MeshStandardMaterial({color:0xe8b887,roughness:.74});
    for(const room of plan.rooms){
      if(room.id==='hall')continue;
      const [x,z,w,d]=room.rect,cx=x+w/2,cz=z+d/2;
      const panel=box(w+.056,.14,d+.056,ceiling,cx,WALL_H+.067,cz);
      enclosure.add(panel);
      for(const side of [-1,1]){
        enclosure.add(box(w,.085,.115,trim,cx,WALL_H-.042,cz+side*(d/2-.076)));
        enclosure.add(box(.115,.085,d,trim,cx+side*(w/2-.076),WALL_H-.042,cz));
      }
      const shade=new THREE.MeshStandardMaterial({color:0xffeedc,emissive:0xffcc85});
      ceilingLights.push(shade);
      const rings=mat(0xb56f32,{metal:.69,rough:.23});
      for(const radius of [.37,.51,.54]){
        const ring=new THREE.Mesh(new THREE.TorusGeometry(radius,.009,6,56),rings);
        ring.rotation.x=Math.PI/2;ring.position.set(cx,radius===.37?2.47:2.537,cz);enclosure.add(ring);
      }
      enclosure.add(cyl(.37,.37,.073,trim,cx,2.50,cz,36));
      enclosure.add(cyl(.338,.315,.087,shade,cx,2.44,cz,36));
    }
  }
  const solidSpans=[];
  function buildWalls() {
    const lines = new Map();
    function edge(axis, at, start, end, height) {
      const key = axis + at;
      if (!lines.has(key)) lines.set(key, { axis, at, spans: [] });
      lines.get(key).spans.push({ start, end, height });
    }
    for (const room of plan.rooms) {
      if (room.id === 'hall') continue;
      const [x, z, w, d] = room.rect;
      edge('h', z, x, x+w, WALL_H);
      edge('v', x, z, z+d, WALL_H);
      edge('h', z+d, x, x+w, WALL_H);
      edge('v', x+w, z, z+d, WALL_H);
    }
    for (const {axis, at, spans} of lines.values()) {
      const horizontal = axis === 'h';
      const doors = plan.doors.filter(d => d.room !== 'balcony' && d.dir === axis && Math.abs((horizontal ? d.y : d.x) - at) < 0.025)
        .map(d => {
          const start = horizontal ? d.x : d.y;
          return [start, start+d.w];
        });
      const windows = plan.windows.filter(({a,b}) => {
        const fixed = horizontal ? 1 : 0;
        return Math.abs(a[fixed] - at) < 0.025 && Math.abs(b[fixed] - at) < 0.025;
      }).map(({a,b}) => {
        const variable = horizontal ? 0 : 1;
        return [Math.min(a[variable],b[variable]), Math.max(a[variable],b[variable])];
      });
      const cuts = [...new Set([
        ...spans.flatMap(({start,end}) => [start,end]), ...doors.flat(), ...windows.flat(),
      ])].sort((a,b) => a-b);
      const overlaps = (start,end) => ([a,b]) => a < end-0.001 && b > start+0.001;
      const segment = (a,b,height,base=0) => {
        if(!base&&height===CURB_H){
          const m=new THREE.MeshStandardMaterial({map:plaster,roughness:.88});
          const panel=box(b-a+.004,WALL_H+.012,.1,m,horizontal?(a+b)/2:at,WALL_H/2,horizontal?at:(a+b)/2);
          tileUV(panel.geometry,Math.max(1,Math.round((b-a)/2.3)),1);
          if(!horizontal)panel.rotation.y=Math.PI/2;
          enclosure.add(panel);
          const molding=new THREE.Group();molding.position.set(panel.position.x,0,panel.position.z);
          molding.rotation.y=panel.rotation.y;finishFurniture(molding,'wall',b-a,WALL_H);enclosure.add(molding);
        }
        if (horizontal) wallSeg(a,at,b,at,height,base);
        else wallSeg(at,a,at,b,height,base);
      };
      for (let i = 1; i < cuts.length; i++) {
        const a = cuts[i-1], b = cuts[i];
        const covering = spans.filter(({start,end}) => start <= a+0.001 && end >= b-0.001);
        if (!covering.length || b-a < 0.02 || doors.some(overlaps(a,b))) continue;
        if (windows.some(overlaps(a,b))) {
          segment(a,b,0.9);
          segment(a,b,WALL_H-2.2,2.2);
        } else {
          solidSpans.push({axis,at,a,b});
          segment(a,b,Math.max(...covering.map(span =>
            windows.some(overlaps(span.start,span.end)) ? WALL_H : span.height)));
        }
      }
    }
  }

  // ------------------------------------------------------------ 窗 / 门
  function buildWindows() {
    for (const win of plan.windows) {
      const [ax, ay] = win.a;
      const [bx, by] = win.b;
      const len = Math.hypot(bx - ax, by - ay);
      if (len < 0.2) continue;
      const horiz = Math.abs(ay - by) < 0.01;
      const cx = (ax + bx) / 2, cz = (ay + by) / 2;
      // Cantilevered sun screen over the north glazing, clear of the door and walking height.
      if(horiz&&Math.abs(ay)<.01){
        const fascia=mat(0x51493f,{metal:.69,rough:.46});
        const slat=Object.assign(mat(0xf1e0c9),{map:timber});
        for(const side of [-1,1])scene.add(box(.046,.115,.64,fascia,cx+side*(len/2-.023),2.36,-.35));
        for(let i=0;i<6;i++)scene.add(box(len,.057,.064,slat,cx,2.45,-.106-.105*i));
      }
      // 玻璃（城市外景贴图暂不启用，避免窗面像一块海报）
      const glass = box(horiz ? len-.07 : .016, 1.26, horiz ? .016 : len-.07,
        new THREE.MeshStandardMaterial({
          color: 0x9fb8c8, transparent: true, opacity: 0.035,
          metalness: 0.2, roughness: 0.05, emissive: 0x0a1a22, emissiveIntensity: 0.6, envMapIntensity: 0.2,
        }),
        cx, 1.55, cz);
      glass.castShadow = false;
      glass.receiveShadow = false;
      scene.add(glass);
      // 框
      const trim=new THREE.Group();trim.position.set(cx,0,cz);
      trim.rotation.y=horiz?(ay===0?0:Math.PI):(ax===0?Math.PI/2:-Math.PI/2);
      finishFurniture(trim,'sash',len,0);scene.add(trim);
      // The crafted sash already includes jambs, rails, mullion and sill.

    }
  }

  function buildDoors() {
    for (const d of plan.doors) {
      if (d.room === 'balcony') continue;
      const fm=mat(0x855436,{metal:.06,rough:.55});
      const wood = mat(0x2a1c12, { metal: 0.25, rough: 0.7 });
      const brass = mat(0xc8b090, { metal: 0.85, rough: 0.2 });
      const glass = new THREE.MeshStandardMaterial({
        color: 0x9fb8c8, transparent: true, opacity: 0.16, metalness: 0.2, roughness: 0.08,
      });
      const head=mat(0xf3d4ae,{metal:0,rough:.81});
      const v = d.dir === 'v';
      const fx = v ? d.x : d.x + d.w / 2;
      const fz = v ? d.y + d.w / 2 : d.y;

      // 门洞上方的墙头（严格对齐门洞净宽，不伸出墙角）
      scene.add(box(v ? 0.12 : d.w, WALL_H - 2.2, v ? d.w : 0.12,
        head, fx, 2.2 + (WALL_H - 2.2) / 2, fz));

      // 精致内嵌门框 + 门槛（严格控制在门洞 [0, d.w] 范围内，不再叠加外凸装饰柱导致穿墙/重叠）
      const jw = 0.06;
      const jd = 0.155;
      if (v) {
        scene.add(box(jd, 2.2, jw, fm, fx, 1.1, d.y + jw / 2));
        scene.add(box(jd, 2.2, jw, fm, fx, 1.1, d.y + d.w - jw / 2));
        scene.add(box(jd, 0.08, d.w, fm, fx, 2.16, fz));
        scene.add(box(0.18, 0.024, d.w - 0.01, mat(0x2a2622, { metal: 0.4, rough: 0.5 }), fx, 0.012, fz));
      } else {
        scene.add(box(jw, 2.2, jd, fm, d.x + jw / 2, 1.1, fz));
        scene.add(box(jw, 2.2, jd, fm, d.x + d.w - jw / 2, 1.1, fz));
        scene.add(box(d.w, 0.08, jd, fm, fx, 2.16, fz));
        scene.add(box(d.w - 0.01, 0.024, 0.18, mat(0x2a2622, { metal: 0.4, rough: 0.5 }), fx, 0.012, fz));
      }

      // 门扇：严格内嵌于门框净宽内，并根据周边家具净空自动选择平开方向或推拉移门，彻底杜绝穿模
      const insetGap = 0.064;
      const clearW = Math.max(0.45, d.w - insetGap * 2);
      const leafH = 2.08;
      const leafY = 0.028 + leafH / 2;

      // Helper: test whether swinging a door leaf of length clearW into side (+1 or -1) hits any furniture
      const swingHitsFurniture = (side) => {
        const minX = v ? (side > 0 ? fx : fx - clearW) : d.x + insetGap;
        const maxX = v ? (side > 0 ? fx + clearW : fx) : d.x + d.w - insetGap;
        const minZ = v ? d.y + insetGap : (side > 0 ? fz : fz - clearW);
        const maxZ = v ? d.y + d.w - insetGap : (side > 0 ? fz + clearW : fz);
        for (const f of plan.furniture) {
          if (!Array.isArray(f.r) || f.t === 'rug') continue;
          const [rx, rz, rw, rd] = f.r;
          if (rx < maxX - 0.05 && rx + rw > minX + 0.05 && rz < maxZ - 0.05 && rz + rd > minZ + 0.05) {
            return true;
          }
        }
        return false;
      };

      const useSliding = d.sliding || d.room === 'laundry' || (swingHitsFurniture(1) && swingHitsFurniture(-1));
      if (useSliding) {
        const slideMat = new THREE.MeshStandardMaterial({
          color: 0xdbe8f0, transparent: true, opacity: 0.42, metalness: 0.12, roughness: 0.18,
        });
        const frameMat = mat(0x9a6d4b, { metal: 0.05, rough: 0.56 });
        const leaf = new THREE.Group();
        leaf.position.set(fx, leafY, fz);
        const panel = v
          ? box(0.032, leafH, clearW, slideMat, 0, 0, 0)
          : box(clearW, leafH, 0.032, slideMat, 0, 0, 0);
        const railTop = v
          ? box(0.044, 0.05, clearW, frameMat, 0, leafH / 2 - 0.025, 0)
          : box(clearW, 0.05, 0.044, frameMat, 0, leafH / 2 - 0.025, 0);
        const railBot = v
          ? box(0.044, 0.05, clearW, frameMat, 0, -leafH / 2 + 0.025, 0)
          : box(clearW, 0.05, 0.044, frameMat, 0, -leafH / 2 + 0.025, 0);
        const handle = v
          ? box(0.056, 0.24, 0.024, brass, 0, -0.04, clearW * 0.36)
          : box(0.024, 0.24, 0.056, brass, clearW * 0.36, -0.04, 0);
        leaf.add(panel, railTop, railBot, handle);
        // Smooth pocket-slide retract (shrinks cleanly into wall jamb with zero protrusion/clipping)
        const baseX = leaf.position.x, baseZ = leaf.position.z;
        leaf.userData.fx = u => {
          const s = Math.max(0.06, 1 - u * 0.88);
          if (v) {
            leaf.scale.set(1, 1, s);
            leaf.position.z = baseZ - (1 - s) * clearW * 0.5;
          } else {
            leaf.scale.set(s, 1, 1);
            leaf.position.x = baseX - (1 - s) * clearW * 0.5;
          }
        };
        scene.add(leaf);
        leaf.userData.doorCenter = { x: fx, z: fz };
        const dItem = bindObject(leaf, 'door');
        doorItems.push(dItem);
      } else if (d.w <= 1.55) {
        const swingDir = !swingHitsFurniture(1) ? 1 : -1;
        const hinge = new THREE.Group();
        hinge.position.set(v ? fx : d.x + insetGap, 0, v ? d.y + insetGap : fz);
        const leafMat = mat(0xdcc7ad, { metal: 0.03, rough: 0.62 });
        const trimMat = mat(0xc2a889, { metal: 0.04, rough: 0.68 });
        const panel = v
          ? box(0.038, leafH, clearW, leafMat, 0, leafY, clearW / 2)
          : box(clearW, leafH, 0.038, leafMat, clearW / 2, leafY, 0);
        const inset = v
          ? box(0.046, leafH * 0.72, clearW * 0.66, trimMat, 0, leafY + 0.02, clearW / 2)
          : box(clearW * 0.66, leafH * 0.72, 0.046, trimMat, clearW / 2, leafY + 0.02, 0);
        const knob = v
          ? cyl(0.02, 0.02, 0.068, brass, 0, 1.0, clearW - 0.09, 12)
          : cyl(0.02, 0.02, 0.068, brass, clearW - 0.09, 1.0, 0, 12);
        knob.rotation.z = v ? Math.PI / 2 : 0;
        knob.rotation.x = v ? 0 : Math.PI / 2;
        hinge.add(panel, inset, knob);
        // For vertical wall (leaf along +Z), +rotation.y swings toward +X; for horizontal wall (leaf along +X), -rotation.y swings toward +Z
        const rotSign = v ? swingDir : -swingDir;
        hinge.userData.fx = u => {
          hinge.rotation.y = u * rotSign * Math.PI * 0.46;
        };
        scene.add(hinge);
        hinge.userData.doorCenter = { x: fx, z: fz };
        const dItem = bindObject(hinge, 'door');
        doorItems.push(dItem);
      }
    }
  }

  // ------------------------------------------------------------ 家具
  function makeLabel(text) {
    const c = document.createElement('canvas');
    c.width = 512; c.height = 128;
    const g = c.getContext('2d');
    g.fillStyle = 'rgba(36,34,52,.88)';
    g.beginPath();g.roundRect(72,6,368,116,18);g.fill();
    g.font='bold 62px "Microsoft YaHei",sans-serif';
    g.fillStyle='#ffe5c3';
    g.textAlign = 'center';
    g.textBaseline = 'middle';
    g.fillText(text, 256, 68);
    const tex = new THREE.CanvasTexture(c);
    tex.encoding=THREE.sRGBEncoding;
    const m=new THREE.SpriteMaterial({map:tex,transparent:true,depthWrite:false,toneMapped:false});
    const s = new THREE.Sprite(m);
    s.scale.set(1.68,.42,1);
    return s;
  }

  function buildRoomLabels() {
    for (const room of plan.rooms) {
      const [x, y, w, h] = room.rect;
      const [lx,lz] = room.labelPos || [x+w/2,y+h/2];
      const s = makeLabel(room.name);
      s.position.set(lx, room.id === 'hall' ? 2.02 : 2.62, lz);
      scene.add(s);
      s.userData.room=room;roomLabels.push(s);
    }
  }

  const brassHardware=mat(0xba8058,{rough:.26,metal:.88});
  // Merge only rigid, untextured direct children. Retain the parent pivot,
  // original hit target, material response and independent moving parts.
  function packRigid(group){
    const sets=new Map(),v=new THREE.Vector3(),n=new THREE.Matrix3();
    for(const obj of group.children){
      const m=obj.material;
      if(!obj.isMesh||obj.children.length||!obj.visible||obj.userData.moving||
         !m?.isMeshStandardMaterial||m.transparent||m.vertexColors||m.map||m.bumpMap||
         m.emissive.getHex()||m.side!==THREE.FrontSide)continue;
      const key=[m.roughness,m.metalness,obj.castShadow,obj.receiveShadow].join('/');
      if(!sets.has(key))sets.set(key,[]);
      sets.get(key).push(obj);
    }
    for(const objects of sets.values()){
      if(objects.length<2)continue;
      const positions=[],normals=[],rgb=[],indices=[];
      for(const obj of objects){
        obj.updateMatrix();n.getNormalMatrix(obj.matrix);
        const {position,normal}=obj.geometry.attributes,offset=positions.length/3,c=obj.material.color;
        for(let i=0;i<position.count;i++){
          v.fromBufferAttribute(position,i).applyMatrix4(obj.matrix);positions.push(v.x,v.y,v.z);
          v.fromBufferAttribute(normal,i).applyMatrix3(n).normalize();normals.push(v.x,v.y,v.z);
          rgb.push(c.r,c.g,c.b);
        }
        if(obj.geometry.index)for(const j of obj.geometry.index.array)indices.push(j+offset);
        else for(let i=0;i<position.count;i++)indices.push(i+offset);
        group.remove(obj);
      }
      const first=objects[0],geo=new THREE.BufferGeometry(),m=first.material.clone();
      for(const [name,data] of [['position',positions],['normal',normals],['color',rgb]])
        geo.setAttribute(name,new THREE.Float32BufferAttribute(data,3));
      geo.setIndex(indices);m.color.setHex(0xffffff);m.vertexColors=true;
      const packed=new THREE.Mesh(geo,m);
      packed.castShadow=first.castShadow;packed.receiveShadow=first.receiveShadow;
      group.add(packed);
    }
  }
  const finishFurniture=furnitureCraft(THREE,{mat,rbox,weave,grain});
  const plumbing=makePlumbing(THREE,{mat,cyl,rbox,reducedMotion,night:indoorNight});
  // A local souvenir follows the actual squares visited on the latest saved voyage.
  function passageCard(){
    const memory=parent.Tide?.recall('夜航');
    if(!memory?.route)return;
    const points=memory.route.split(' → ');
    if(points.length>13||points.some(p=>!(/^[A-E][1-5]$/).test(p)))return;
    const card=document.createElement('canvas');
    card.width=256;card.height=320;
    const ink=card.getContext('2d');
    ink.fillStyle='#f9ecd0';ink.fillRect(0,0,256,320);
    ink.fillStyle='#235369';ink.fillRect(12,12,232,232);
    ink.strokeStyle='#f7d692';ink.lineWidth=5;
    ink.beginPath();
    for(const p of points)ink.lineTo(44+'ABCDE'.indexOf(p[0])*42,211-(Number(p[1])-1)*42);
    ink.stroke();ink.fillStyle='#254253';ink.font='bold 26px serif';ink.textAlign='center';
    ink.fillText(memory.signal,128,293);
    const map=new THREE.CanvasTexture(card);
    map.encoding=THREE.sRGBEncoding;
    return new THREE.MeshStandardMaterial({map,roughness:.93});
  }

  function buildFurniture() {

    for (const f of plan.furniture) {
      const g = new THREE.Group();
      if(['washer','linen','dryer','flowers'].includes(f.t))continue;
      const r = f.r;
      let cx, cz, w, d;
      if (Array.isArray(r) && r.length === 4) {
        cx = r[0] + r[2] / 2;
        cz = r[1] + r[3] / 2;
        w = r[2]; d = r[3];
      } else {
        cx = f.x; cz = f.y; w = d = 0.3;
      }
      g.position.set(cx, 0, cz);
      if(f.rot)g.rotation.y=f.rot;
      if(Math.abs(Math.sin(f.rot||0))>.99)[w,d]=[d,w];
      const kind = f.t;
      if (kind === 'bed') {
        const oakFrame = Object.assign(mat(0x9b6b49, { metal: 0.03, rough: 0.68 }), { map: timber });
        const base = rbox(w, 0.26, d, 0.04, oakFrame, 0, 0.23, 0);
        for (const lx of [-w / 2 + 0.09, w / 2 - 0.09]) {
          for (const lz of [-d / 2 + 0.09, d / 2 - 0.09]) {
            g.add(cyl(0.038, 0.026, 0.14, oakFrame, lx, 0.07, lz, 10));
            g.add(cyl(0.027, 0.027, 0.03, brassHardware, lx, 0.02, lz, 10));
          }
        }
        const mattress = rbox(w - 0.1, 0.22, d - 0.1, 0.06,
          Object.assign(mat(0xf2ebe0, { metal: 0.01, rough: 0.94 }), { map: weave }), 0, 0.47, 0);
        // Folded blanket edge & bolster accent for close-up FP richness
        const trim = rbox(w - 0.08, 0.06, 0.34, 0.03,
          Object.assign(mat(0xdf9ea8, { metal: 0.01, rough: 0.95 }), { map: weave }), 0, 0.59, -d * 0.18);
        g.add(base, mattress, trim);
      } else if (kind === 'sofa') {
        const linen = Object.assign(mat(0x466d7c, { metal: 0.01, rough: 0.94 }), { map: weave });
        const linenDark = Object.assign(mat(0x365663, { metal: 0.02, rough: 0.95 }), { map: weave });
        const oakLeg = mat(0x7a4e32, { metal: 0.04, rough: 0.62 });
        const base = rbox(w, 0.24, d * 0.82, 0.045, linenDark, 0, 0.21, d * 0.04);
        const back = rbox(w, 0.72, 0.18, 0.06, linen, 0, 0.48, -d / 2 + 0.09);
        const armL = rbox(0.17, 0.54, d * 0.82, 0.06, linen, -w / 2 + 0.085, 0.37, d * 0.04);
        const armR = armL.clone(); armR.position.x = w / 2 - 0.085;
        g.add(base, back, armL, armR);
        const pillows=[];
        for(const side of [-1,1]){
          const cushion=rbox(.43,.40,.19,.09,Object.assign(mat(side>0?0xec8c84:0xffd575,{metal:.01,rough:.95}),{map:weave}),side*w*.31,.615,-d*.155);
          cushion.rotation.set(-.26,side*-.36,side*-.16);g.add(cushion);pillows.push(cushion);
        }
        g.userData.fx=(u,t)=>pillows.forEach((p,i)=>{
          const bounce=u*Math.abs(Math.sin(t*8+i*.65))*Math.exp(-t*2.35);
          p.position.y=.615+.21*bounce;p.rotation.z=(i?-.16:.16)+.38*bounce;
        });
        // Tapered oak sofa legs with brass ferrules
        for (const lx of [-w / 2 + 0.12, w / 2 - 0.12]) {
          for (const lz of [-d / 2 + 0.12, d / 2 - 0.12]) {
            g.add(cyl(0.032, 0.021, 0.11, oakLeg, lx, 0.055, lz, 10));
            g.add(cyl(0.022, 0.021, 0.026, brassHardware, lx, 0.015, lz, 10));
          }
        }
      } else if (kind === 'desk' || kind === 'table') {
        const woodRail = Object.assign(mat(0x9b6442, { metal: 0.02, rough: 0.62 }), { map: timber });
        const top = rbox(w, 0.055, d, 0.022, mat(0xffeccc, { metal: 0.02, rough: 0.52 }), 0, 0.74, 0);
        g.add(top);top.material.map=timber;top.material.metalness=.01;top.material.roughness=.5;
        // Apron frame under desktop for solid joinery in first-person view
        g.add(box(w - 0.2, 0.055, 0.025, woodRail, 0, 0.69, -d / 2 + 0.08));
        g.add(box(w - 0.2, 0.055, 0.025, woodRail, 0, 0.69, d / 2 - 0.08));
        if(kind==='desk'){
          // Felt desk mat + slim display + speakers + mouse + warm desk lamp
          g.add(rbox(0.84, 0.008, 0.36, 0.003, mat(0x2d3b4e, { metal: 0.01, rough: 0.94 }), 0.04, 0.772, 0.14));
          g.add(rbox(.82,.49,.042,.016,mat(0x28354d,{metal:.25,rough:.42}),0,1.14,-.21));
          const monitor=mat(0x071123,{emissive:0x478abb,ei:0});
          g.add(box(.76,.438,.01,monitor,0,1.14,-.182));
          g.add(rbox(.26,.016,.14,.006,mat(0x4b5568,{metal:.65,rough:.3}),0,.778,-.21));
          const stars=new THREE.Group();g.add(stars);
          for(let j=0;j<8;j++)stars.add(box(.052,.016+j*.019,.008,mat(j%2?0xfcbe75:0x71c1ba),-.262+j*.075,1.06+j*.0095,-.173));
          stars.visible=false;
          g.userData.fx=u=>{monitor.emissiveIntensity=u;stars.visible=u>.38;};
          g.add(cyl(.03,.042,.24,mat(0x565d6e,{metal:.65,rough:.32}),0,.88,-.21,12));
          g.add(rbox(.46,.024,.145,.01,mat(0xf2e7d5,{metal:.05,rough:.68}),.02,.786,.18));
          g.add(rbox(.065,.022,.10,.01,mat(0xf2e7d5,{metal:.05,rough:.6}),.34,.785,.19));
          // Warm brass desk lamp on the left corner
          const lx = -w / 2 + 0.24;
          g.add(cyl(0.068, 0.075, 0.022, brassHardware, lx, 0.78, -0.18, 14));
          g.add(cyl(0.01, 0.01, 0.34, brassHardware, lx, 0.95, -0.18, 10));
          g.add(cyl(0.055, 0.11, 0.11, mat(0xfff1d6, { metal: 0.05, rough: 0.55, emissive: 0xffd28e, ei: 0.55 }), lx + 0.04, 1.11, -0.14, 16));
        }else{
          g.add(cyl(.079,.101,.2,mat(0x3564a5,{metal:.08,rough:.26}),.53,.864,.02,16));
          for(let i=0;i<6;i++){
            const a=i*2.4;
            const bud=new THREE.Mesh(new THREE.SphereGeometry(.072,10,8),mat(i%2?0xff93ae:0xffbe53,{rough:.85}));
            bud.position.set(.53+.089*Math.cos(a),1+i*.018,.02+.08*Math.sin(a));g.add(bud);
          }
        }
        g.add(rbox(0.2, 0.026, 0.14, 0.005, mat(0x8a6a3a, { metal: 0.02, rough: 0.88 }), 0.14, 0.784, -0.02));
        g.add(cyl(0.042, 0.034, 0.075, mat(0xe6eef2, { metal: 0.04, rough: 0.2 }), -0.22, 0.805, 0.08, 14));
        for (const [lx, lz] of [[-w / 2 + 0.08, -d / 2 + 0.08], [w / 2 - 0.08, -d / 2 + 0.08],
          [-w / 2 + 0.08, d / 2 - 0.08], [w / 2 - 0.08, d / 2 - 0.08]]) {
          g.add(cyl(.042,.024,.726,woodRail,lx,.375,lz,12),cyl(.025,.025,.048,brassHardware,lx,.038,lz,12));
        }
      } else if (kind === 'chair') {
        const oak=mat(0x84502e,{metal:.04,rough:.65}),fabric=mat(0x64aca5,{rough:.97});
        fabric.map=weave;
        for(const side of [-1,1])for(const end of [-1,1]){
          const leg=cyl(.033,.024,.44,oak,w*.327*side,.231,d*.314*end,14);
          leg.rotation.set(-end*.094,0,side*.093);g.add(leg);
          if(end<0)g.add(cyl(.031,.033,.49,oak,w*.33*side,.678,-d*.335));
        }
        g.add(rbox(w*.87,.071,d*.88,.034,oak,0,.443,0));
        g.add(rbox(w*.84,.089,d*.82,.044,fabric,0,.51,0));
        const back=rbox(w*.834,.256,.092,.045,fabric,0,.821,-d*.353);
        back.rotation.x=-.13;g.add(back);
      } else if (kind === 'shelf' || kind === 'wardrobe' || kind === 'rack') {
        const hh = kind === 'rack' ? 1.7 : 2.0;
        const shBack = Object.assign(mat(0x7d513c, { metal: 0.02, rough: 0.78 }), { map: timber });
        const shSide = Object.assign(mat(0xb87e56, { metal: 0.02, rough: 0.7 }), { map: timber });
        const shBoard = Object.assign(mat(0xd4a076, { metal: 0.02, rough: 0.66 }), { map: timber });
        const body = box(w, hh, .045, shBack, 0, hh / 2, -d*.5+.03);
        for(const x of [-1,1])g.add(rbox(.055,hh,d,.01,shSide,x*(w/2-.028),hh/2,0));
        for(let i=0;i<=4;i++)g.add(rbox(w,.052,d,.009,shBoard,0,.05+i*.485,0));
        g.add(body);
        if (kind === 'shelf') {
          const colors = [0x356e7a, 0x4c628c, 0x7b567f, 0xc7925b, 0x5c856d, 0xd8a89a];
          for (let i = 0; i < 28; i++) {
            const row = Math.floor(i / 7), col = i % 7;
            const bh = 0.22 + ((i * 7) % 5) * 0.028;
            const bw = 0.036 + ((i * 5) % 3) * 0.014;
            const bk = rbox(bw, bh, 0.21, 0.004, mat(colors[i % colors.length], { metal: 0.02, rough: 0.86 }),
              -w/2 + 0.16 + col * 0.11 + (row % 2) * 0.72, 0.08 + bh / 2 + row * 0.485, 0.05);
            if (col === 6) bk.rotation.z = -0.18;
            g.add(bk);
          }
          // Ceramic vase & framed decor on upper shelves
          g.add(cyl(0.045, 0.065, 0.19, mat(0xeae3d5, { metal: 0.05, rough: 0.22 }), w * 0.3, 1.15, 0.04, 14));
          g.add(rbox(0.18, 0.22, 0.025, 0.006, mat(0xd7b884, { metal: 0.5, rough: 0.35 }), -w * 0.28, 1.64, 0.02));
        }
      } else if (kind === 'cabinet') {
        const cabBody = mat(0x527d82, { metal: 0.04, rough: 0.76 });
        const cabDoor = mat(0x6b969a, { metal: 0.03, rough: 0.72 });
        const cabTop = Object.assign(mat(0xe6c39c, { metal: 0.02, rough: 0.52 }), { map: timber });
        g.add(box(w - 0.06, 0.08, d - 0.06, mat(0x2b3e42, { metal: 0.05, rough: 0.85 }), 0, 0.04, 0));
        g.add(rbox(w, 0.78, d, 0.024, cabBody, 0, 0.47, 0));
        g.add(rbox(w + 0.05, 0.045, d + 0.05, 0.014, cabTop, 0, 0.88, 0));
        for (const sx of [-w * 0.24, w * 0.24]) {
          g.add(rbox(w * 0.44, 0.70, 0.022, 0.008, cabDoor, sx, 0.47, d / 2 + 0.01));
          g.add(rbox(0.022, 0.16, 0.028, 0.007, mat(0xd8ba86, { metal: 0.82, rough: 0.22 }), sx - Math.sign(sx) * w * 0.16, 0.48, d / 2 + 0.032));
        }
      } else if (kind === 'counter') {
        const cabMat=mat(0x527b84,{metal:.05,rough:.76}),toeMat=mat(0x283a44,{metal:.06,rough:.85});
        g.add(box(w-.06,.10,d-.08,toeMat,0,.05,-.02));
        g.add(rbox(w,.76,d,.02,cabMat,0,.48,0));
        g.add(rbox(w+.04,.05,d+.04,.018,Object.assign(mat(0xfff4e5,{rough:.42,metal:.02}),{map:stoneTop}),0,.9,0));
        g.add(rbox( .028,.08,d+.04,.008,Object.assign(mat(0xf7ebda,{rough:.46,metal:.02}),{map:stoneTop}),-w/2+.01,.95,0));
      } else if (kind === 'fridge') {
        const enamel=mat(0xb8d4d2,{rough:.26,metal:.12}),white=mat(0xfdf5e8,{rough:.28,metal:.08}),gasket=mat(0x3a4b54,{rough:.82,metal:.05}),vent=mat(0x29363d,{rough:.78,metal:.15});
        const chrome=mat(0xe6ecf2,{rough:.16,metal:.88});
        const inside=mat(0x91b8c1,{emissive:0xffdfbd,ei:0});
        g.add(rbox(w,1.89,d-.164,.085,enamel,0,.963,-.077));
        g.add(rbox(w-.04,.06,d-.20,.028,chrome,0,1.915,-.077));
        // 冰箱顶部藤编收纳篮 + 暖白陶瓷饼干罐（俯瞰与第一人称都富有生活细节）
        const wicker=mat(0xc89660,{rough:.88});wicker.map=weave;
        const rimOak=mat(0x9b5932,{rough:.58});
        g.add(rbox(.36,.16,.28,.045,wicker,-.14,2.02,-.08));
        g.add(rbox(.38,.032,.30,.014,rimOak,-.14,2.095,-.08));
        g.add(cyl(.085,.095,.19,white,.18,2.04,-.06,20));
        g.add(cyl(.092,.092,.028,rimOak,.18,2.145,-.06,20));
        const jarKnob=new THREE.Mesh(new THREE.SphereGeometry(.024,12,10),chrome);jarKnob.position.set(.18,2.17,-.06);g.add(jarKnob);
        g.add(box(w-.08,.07,.02,vent,0,.04,d/2-.06));
        g.add(box(w-.082,1.68,.018,inside,0,.96,d/2-.157));
        g.add(box(w-.04,.028,.035,gasket,0,.655,d/2-.035));
        const door=new THREE.Group();door.position.set(-w*.5,0,d/2-.013);g.add(door);
        door.add(rbox(w,.585,.094,.048,white,w/2,.35,0),rbox(w,1.205,.094,.048,white,w/2,1.272,0));
        // Recessed chilled water/ice dispenser + soft ice-blue LED + retro metallic brand badge
        door.add(rbox(.24,.30,.026,.01,mat(0x22303c,{rough:.42,metal:.45}),w*.36,1.18,.044));
        door.add(box(.16,.018,.012,mat(0x9ee8ff,{emissive:0x66d8ff,ei:1.2}),w*.36,1.30,.056));
        door.add(rbox(.18,.04,.014,.005,chrome,w*.5,1.72,.048));
        for(const y of [.39,1.024]){
          door.add(rbox(.034,.32,.046,.016,chrome,w-.089,y,.068));
          door.add(cyl(.014,.014,.038,chrome,w-.089,y+.12,.046,10),cyl(.014,.014,.038,chrome,w-.089,y-.12,.046,10));
        }
        const postcard=passageCard();
        for(let i=0;i<3;i++){
          const paper=i===0&&postcard?postcard:mat([0xffaa91,0xf1d698,0x8fdad0][i],{rough:.85});
          const note=box(.137,.18,.008,paper,.20+i*.177,1.5-.11*(i%2),.052);
          note.rotation.z=[-.076,.055,-.024][i];
          door.add(note);
          const magnet=cyl(.016,.016,.016,brassHardware,.20+i*.177,1.574-.11*(i%2),.064);
          magnet.rotation.x=Math.PI/2;
          door.add(magnet);
        }
        for(let i=0;i<4;i++){
          const y=.25+i*.38;
          g.add(box(w*.9,.02,.124,white,0,y,d/2-.087));
          for(let j=0;j<3;j++)g.add(cyl(.039,.048,.18,mat([0xffb65a,0x84cd8b,0xf09279][j],{rough:.52}),j*.133-.18,y+.10,d/2-.082));
        }
        packRigid(door);
        g.userData.fx=(u)=>{door.rotation.y=-1.19*u;inside.emissiveIntensity=1.25*u;};
      } else if (kind === 'microwave') {
        // 放在可够到的柜子上（柜面 0.9m），门朝南（+Z）
        const by = 1.12;
        g.add(box(w, 0.38, d, mat(0xd7dee6, { metal: 0.65, rough: 0.35 }), 0, by, 0));
        g.add(box(w * 0.66, 0.26, 0.015,
          new THREE.MeshStandardMaterial({
            color: 0x0a1018, metalness: 0.2, roughness: 0.1,
            emissive: 0x123244, emissiveIntensity: 0.8,
            transparent: true, opacity: 0.92,
          }), 0, by, d / 2 + 0.009));
        g.add(box(0.035, 0.22, 0.03,
          mat(0xc8d8e0, { metal: 0.9, rough: 0.15 }),
          w * 0.34, by, d / 2 + 0.028));
        g.add(box(0.10, 0.10, 0.02,
          mat(0x0a0f16, { metal: 0.3, rough: 0.3 }),
          -w * 0.33, by, d / 2 + 0.022));
      } else if (kind === 'water') {
        // 客厅饮水机：下柜 + 蓝色水桶 + 两个龙头；水一直是满的
        g.add(box(w, 0.9, d, mat(0x2c3846, { metal: 0.6, rough: 0.4 }), 0, 0.45, 0));
        g.add(box(w + 0.02, 0.04, d + 0.02,
          mat(0x3d4c5c, { metal: 0.7, rough: 0.3 }), 0, 0.92, 0));
        const bottle = cyl(w * 0.34, w * 0.34, 0.55,
          new THREE.MeshStandardMaterial({
            color: 0x6fd0ff, metalness: 0.1, roughness: 0.15,
            transparent: true, opacity: 0.6,
            emissive: 0x0a3a55, emissiveIntensity: 0.8,
          }), 0, 1.24, 0, 20);
        g.add(bottle);
        g.add(cyl(0.035, 0.03, 0.12, mat(0xc8d8e0, { metal: 0.9, rough: 0.15 }),
          0, 0.98, d / 2 + 0.03, 10));
        g.add(box(0.14, 0.018, 0.1, mat(0x9fd3ff, { metal: 0.2, rough: 0.2 }),
          0, 0.99, d / 2 + 0.08));
      } else if (['toilet','vanity','tub','sink'].includes(kind)) {
        plumbing.build(g,kind,w,d);
      } else if (kind === 'monitor') {
        // 书桌上的电脑：屏幕落在桌面附近，键盘/鼠标/主机都在
        g.add(box(0.30, 0.02, 0.18, mat(0x0b1016, { metal: 0.4, rough: 0.4 }), 0, 0.74, 0));
        g.add(box(0.035, 0.24, 0.035, mat(0x80543e, { metal: 0.7, rough: 0.4 }), 0, 0.86, 0));
        g.add(box(0.26, 0.02, 0.14, mat(0x80543e, { metal: 0.6, rough: 0.4 }), 0, 0.77, 0.06));
        const screen = box(0.58, 0.34, 0.04,
          mat(0x071019, { metal: 0.25, rough: 0.22, emissive: 0x0b4a5e, ei: 0.9 }),
          0, 1.02, 0);
        g.add(screen);
        g.add(box(0.64, 0.40, 0.05, mat(0x141c24, { metal: 0.5, rough: 0.35 }), 0, 1.02, -0.02));
        g.add(box(0.34, 0.018, 0.13, mat(0x202830, { metal: 0.2, rough: 0.8 }), 0, 0.78, 0.10));
        g.add(box(0.07, 0.02, 0.045, mat(0x202830, { metal: 0.2, rough: 0.8 }), 0.24, 0.78, 0.10));
        const pc = box(0.20, 0.42, 0.24, mat(0x10161d, { metal: 0.5, rough: 0.35 }), 0, 0.21, -0.12);
        g.add(pc);
        g.add(box(0.05, 0.05, 0.01, new THREE.MeshBasicMaterial({ color: 0x67e8f9 }), -0.03, 0.32, 0.012));
        g.add(box(0.05, 0.03, 0.01, new THREE.MeshBasicMaterial({ color: 0xf472b6 }), 0.04, 0.25, 0.012));
        const glow = new THREE.PointLight(0x67e8f9, 0.35, 1.2);
        glow.position.set(0, 1.05, 0.25);
        g.add(glow);
      } else if (kind === 'tv') {
        // 电视靠西墙：薄屏朝东，下面有矮柜和回音壁
        g.add(rbox(0.34, 0.32, 1.18,.038, mat(0x1b211f, { metal: 0.35, rough: 0.55 }), 0, 0.18, 0));
        g.add(rbox(0.48, 0.05, 1.34,.024, mat(0x2a2118, { metal: 0.5, rough: 0.35 }), 0, 0.36, 0));
        g.add(box(0.06, 0.72, 1.14,
          mat(0x03070b, { metal: 0.15, rough: 0.18, emissive: 0x0a131f, ei: .13 }),
          0.02, 1.12, 0));
        g.add(box(0.08, 0.80, 1.22, mat(0x0a0f14, { metal: 0.55, rough: 0.3 }), 0, 1.12, 0));
        g.add(rbox(.083,.056,.935,.027,mat(0x243140),.119,.425,0));
        const tvGlow=new THREE.PointLight(0x67e8f9,0,2.4);
        const screen=new THREE.MeshBasicMaterial({map:makeArtTexture(20)});
        const picture=box(.006,.702,1.125,screen,.054,1.12,0);
        picture.visible=false;g.add(picture);
        g.userData.fx=u=>{picture.visible=u>.25;tvGlow.intensity=u*.91;};
        tvGlow.position.set(0.45, 1.12, 0);
        g.add(tvGlow);
      } else if (kind === 'lamp') {
        const rad = typeof f.r === 'number' ? f.r : 0.14;
        const pole = cyl(0.025, 0.03, 1.5, mat(0x2a3745, { metal: 0.8, rough: 0.3 }), 0, 0.75, 0, 10);
        const bulb = new THREE.Mesh(new THREE.SphereGeometry(Math.max(0.09, rad * 1.0), 16, 12),
          new THREE.MeshBasicMaterial({ color: 0x8fe0f5 }));
        bulb.position.set(0, 1.55, 0);
        g.add(pole,bulb);
        g.add(cyl(.154,.179,.051,brassHardware,0,.048,0));
        const shade=mat(0xfac680,{emissive:0xffbe6d,ei:.23,rough:.83});shade.map=weave;
        g.add(cyl(.124,.231,.281,shade,0,1.56,0,28));
        if (GLOW_TEX) {
          const halo = new THREE.Sprite(new THREE.SpriteMaterial({
            map: GLOW_TEX, color: 0xffc880, transparent: true, opacity: 0.55,
            depthWrite: false, blending: THREE.AdditiveBlending,
          }));
          halo.scale.set(0.6, 0.6, 1);
          halo.position.set(0, 1.55, 0);
          g.add(halo);
        }
        const light = new THREE.PointLight(0xffc58b, 0, 5.6);
        light.position.set(0, 1.55, 0);
        g.add(light);
        lamps.push(light);
        g.userData.fx=u=>{light.userData.off=u>.5;shade.emissiveIntensity=.58*(1-u);};
      } else if (kind === 'rug') {
        const rugMat = new THREE.MeshStandardMaterial({
          map: makeRugTexture(cx<6?'bed':cz>5?'study':'living'), bumpMap:weave, bumpScale:.017, color: 0xffffff, metalness: 0.1, roughness: 0.92, transparent: false, envMapIntensity: 0.25,
        });
        const rug = rbox(w,.024,d,.011,rugMat,0,.023,0);
        g.add(rug);
      } else if (kind === 'stove') {
        g.add(rbox(w, 0.89, d, 0.025, mat(0x202c39, { metal: 0.25, rough: 0.55 }), 0, 0.46, 0));
        g.add(rbox(w+0.03, 0.05, d+0.03, 0.02,
          mat(0x3d4650, { metal: 0.2, rough: 0.72 }), 0, 0.915, 0));
        g.add(box(w*0.38, 0.035, 0.028, mat(0xb0bfc9, { metal: 0.72, rough: 0.35 }), 0, 0.75, d/2+0.015));
        g.add(rbox(w*0.74, 0.03, d*0.88, 0.02,
          mat(0x10161c, { metal: 0.5, rough: 0.3 }), 0, 0.94, 0));
        for (const [bx, bz] of [[-0.14, -0.12], [0.14, -0.12], [-0.14, 0.12], [0.14, 0.12]]) {
          g.add(cyl(0.07, 0.07, 0.015,
            mat(0x222a30, { metal: 0.6, rough: 0.3 }), bx, 0.955, bz, 16));
          g.add(cyl(0.055, 0.055, 0.006,
            mat(0x0a0f14, { metal: 0.3, rough: 0.5 }), bx, 0.965, bz, 16));
        }
      } else if (kind === 'coffee') {
        const top=rbox(w,.066,d,.031,mat(0xf9d7ac,{rough:.48}),0,.42,0);top.material.map=timber;top.material.metalness=.01;top.material.roughness=.47;g.add(top);
        g.add(rbox(w*.83,.045,d*.78,.02,mat(0x8d5735),0,.168,0));
        for(const j of [-1,1])for(const k of [-1,1]){
          g.add(cyl(.036,.024,.4,brassHardware,j*w*.365,.22,k*d*.34,12));
        }
        g.add(box(.21,.039,.28,mat(0x6d9cac),0,.211,.03));
      } else if (kind === 'rail') {
        if (f.a && f.a[1] > 8.5) continue;
        if (f.a && f.b) {
          const len = Math.hypot(f.b[0] - f.a[0], f.b[1] - f.a[1]);
          const rail = box(len, 0.05, 0.05, mat(0x2a3745, { metal: 0.8, rough: 0.3 }), 0, 0.9, 0);
          rail.position.set(cx, 0.9, cz);
          rail.rotation.y = Math.atan2(f.b[1] - f.a[1], f.b[0] - f.a[0]);
          scene.add(rail);
        }
        continue;
      } else if (kind === 'shower') {
        const showerGlass = new THREE.MeshStandardMaterial({
          color: 0x9fc8d8, transparent: true, opacity: 0.16, metalness: 0.2, roughness: 0.08,
        });
        const chrome = mat(0xb8c8d0, { metal: 0.9, rough: 0.2 });
        g.add(rbox(w, 0.08, d, 0.02, mat(0x2a3038, { metal: 0.2, rough: 0.7 }), 0, 0.04, 0));
        g.add(box(w, 0.05, 0.04, mat(0x3a4048, { metal: 0.2, rough: 0.6 }), 0, 0.085, -d / 2 + 0.02));
        const gp = box(0.03, 1.95, d, showerGlass, w / 2, 0.98, 0);
        gp.castShadow = false;
        g.add(gp);
        g.add(cyl(0.018, 0.018, 0.85, chrome, 0, 1.42, d / 2 - 0.06, 8));
        g.add(box(0.04, 0.04, 0.38, chrome, 0, 1.85, d / 2 - 0.22));
        g.add(cyl(0.11, 0.11, 0.018, chrome, 0, 1.85, d / 2 - 0.4, 16));
        g.add(cyl(0.05, 0.05, 0.008, mat(0x0a0f14, { metal: 0.5, rough: 0.4 }), 0, 0.085, 0.1, 12));
      } else if (kind === 'towel' || kind === 'rack') {
        g.add(box(w, 0.5, d, mat(0x3a4a58, { metal: 0.1, rough: 0.9 }), 0, 0.9, 0));
      }

      if(kind==='chair')g.userData.fx=u=>{g.rotation.y=(f.rot||0)+.24*u;};
      if(kind==='coffee'||kind==='table'){
        const china=mat(0xffe1b9,{rough:.23});
        const y=kind==='coffee'?.457:.776;
        g.add(cyl(.093,.074,.012,china,-.273,y,0,24));
        g.add(cyl(.059,.037,.095,china,-.273,y+.053,0,22));
        g.add(cyl(.05,.05,.004,mat(0x6c361f),-.273,y+.101,0,18));
        const vapour=new THREE.Group();g.add(vapour);
        const haze=new THREE.SpriteMaterial({map:GLOW_TEX,opacity:.5,transparent:true,depthWrite:false});
        for(let i=0;i<6;i++)vapour.add(new THREE.Sprite(haze));
        vapour.visible=false;
        g.userData.fx=(u,t)=>{
          vapour.visible=u>.05;haze.opacity=.5*u;
          vapour.children.forEach((o,i)=>{const p=(t*.52+i/6)%1;o.position.set(-.273+.04*Math.sin(6*p+i),y+.126+.43*p,0);o.scale.setScalar(.17*(1-p));});
        };
      }
      if(kind==='stove'){
        const lid=cyl(.138,.162,.047,brassHardware,.14,1.125,-.119,32);
        g.add(cyl(.161,.13,.16,mat(0xbf5a46),.14,1.048,-.119,32),lid);
        const knob=cyl(.035,.025,.039,brassHardware,.14,1.163,-.119);g.add(knob);lid.userData.moving=knob.userData.moving=true;
        g.userData.fx=u=>{lid.position.y=1.125+.12*u;knob.position.y=1.163+.12*u;};
      }
      if(kind==='cabinet'){
        const drawer=rbox(.38,.19,.316,.017,mat(0x99b9ad),0,.654,0);g.add(drawer);
        const pull=box(.16,.021,.048,brassHardware,0,.65,0);g.add(pull);drawer.userData.moving=pull.userData.moving=true;
        g.userData.fx=u=>{
          drawer.position.z=d/2-.117+.146*u;pull.position.z=drawer.position.z+.17;
        };
        g.userData.fx(0);
      }
      if(kind==='shelf'){
        const book=g.children.at(-1);book.userData.moving=true;
        g.userData.fx=u=>{book.position.z=.07+.148*u;book.rotation.x=-.24*u;};
      }
      if (kind === 'plant') {
        const potColors = [0xc97b5d, 0x6f8f86, 0xe2d6c3];
        const potColor = potColors[Math.abs(Math.round(cx * 3 + cz * 5)) % potColors.length];
        const potMat = mat(potColor, { metal: 0.04, rough: 0.62 });
        const soilMat = mat(0x3a281d, { metal: 0.0, rough: 0.96 });
        const leafDark = mat(0x2f6b43, { metal: 0.02, rough: 0.62 });
        const leafLight = mat(0x4b945e, { metal: 0.02, rough: 0.56 });
        const budMat = mat(0xf6b8a8, { metal: 0.02, rough: 0.5 });
        const rad = Math.min(w, d) * 0.38;
        const potH = Math.max(0.24, Math.min(0.42, rad * 1.45));
        g.add(cyl(rad * 0.95, rad * 0.72, potH, potMat, 0, potH / 2, 0, 18));
        g.add(cyl(rad * 1.04, rad * 0.98, 0.045, potMat, 0, potH - 0.015, 0, 18));
        g.add(cyl(rad * 0.88, rad * 0.88, 0.02, soilMat, 0, potH - 0.02, 0, 14));
        const foliage = new THREE.Group();
        foliage.position.set(0, potH - 0.01, 0);
        const leafGeo = new THREE.SphereGeometry(0.11, 8, 6);
        leafGeo.scale(0.45, 0.16, 1.45);
        for (let i = 0; i < 14; i++) {
          const tier = i < 8 ? 0 : 1;
          const a = (i / (tier ? 6 : 8)) * Math.PI * 2 + tier * 0.4;
          const leaf = new THREE.Mesh(leafGeo, i % 2 === 0 ? leafDark : leafLight);
          const tilt = tier ? 0.48 : 0.92;
          const reach = rad * (tier ? 0.65 : 1.05);
          leaf.position.set(Math.sin(a) * reach * 0.55, (tier ? 0.22 : 0.12) + (i % 3) * 0.03, Math.cos(a) * reach * 0.55);
          leaf.rotation.y = a;
          leaf.rotation.x = tilt;
          leaf.castShadow = true;
          foliage.add(leaf);
        }
        for (let i = 0; i < 3; i++) {
          const a = i * 2.1 + 0.5;
          const bud = new THREE.Mesh(new THREE.SphereGeometry(0.026, 8, 6), budMat);
          bud.position.set(Math.sin(a) * rad * 0.38, 0.28 + i * 0.03, Math.cos(a) * rad * 0.38);
          foliage.add(bud);
        }
        g.add(foliage);
        g.userData.fx = (u, elapsed = 0) => {
          const damp = Math.exp(-elapsed * 2.1);
          foliage.rotation.z = Math.sin(elapsed * 9.2) * damp * 0.18 * u;
          foliage.rotation.x = Math.cos(elapsed * 6.8) * damp * 0.11 * u;
        };
      }
      finishFurniture(g,kind,w,d);
      if (g.children.length === 0) continue;
      if(kind==='coffee'||kind==='sofa'){
        const ao=new THREE.Mesh(new THREE.PlaneGeometry(w*1.47,d*1.46),SOFT_SHADOW_MAT);
        ao.rotation.x=-Math.PI/2;ao.position.y=.038;ao.renderOrder=1;ao.raycast=()=>{};g.add(ao);
      }
      if (Array.isArray(f.r) && f.r.length === 4 &&
          ['bed', 'sofa', 'desk', 'table', 'counter', 'cabinet', 'fridge',
            'wardrobe', 'shelf', 'tub', 'toilet', 'vanity', 'coffee'].indexOf(kind) >= 0) {
        addContact(cx,cz,f.r[2]+.42,f.r[3]+.42);
        addSoftShadow(cx,cz,f.r[2]+.72,f.r[3]+.72);
      }
      if(kind==='sofa'||kind==='bed'){
        g.traverse(o=>{
          const m=o.material;
          if(m?.roughness>.81){m.map=weave;m.bumpMap=weave;m.bumpScale=.017;m.metalness=.012;}
        });
      }
      if(kind==='counter'){
        for(let j=0;j<4;j++){
          const z=(j-1.5)*d/4;
          g.add(rbox(.026,.71,d*.24,.01,mat(0x648981,{rough:.67}),w/2,.443,z));
          const inset=mat(0x8ba89a,{rough:.66});
          g.add(rbox(.015,.551,d*.24-.076,.007,inset,w/2+.014,.415,z));
          g.add(box(.061,.026,.18,mat(0xbd7542,{metal:.93}),w/2+.044,.733,z));
        }
      }
      scene.add(g);
      if(['shelf','counter','cabinet','desk','table','coffee','fridge','chair','tv','stove'].includes(kind))packRigid(g);
      f._proc = g;
      if(g.userData.fx)bindObject(g,kind);
      registerFade(g);
      g.traverse(o => { if (o.isMesh) occluderMeshes.push(o); });
    }
  }

  // ------------------------------------------------------------ 成熟模型（Poly Haven, CC0）
  const MODEL_MAP = {
    sofa: 'sofa',
    coffee: 'coffee_table',
    table: 'dining_table',
    chair: 'dining_chair',
    shelf: 'shelf',
    cabinet: 'cabinet',
    desk: 'office_desk',
    stove: 'stove',
  };
  const MODEL_ROT = {
    bed: 0, sofa: -Math.PI / 2, coffee_table: 0, dining_table: 0, dining_chair: 0,
    desk_chair: 0, shelf: -Math.PI / 2, cabinet: 0, office_desk: 0, stove: Math.PI,
    planter: 0, planter_01: 0, planter_small: 0,
  };
  const PLANT_VARIANTS = ['planter', 'planter_small'];
  const gltfPromiseCache = Object.create(null);

  // Bound texture decoding independently of the number of instances.
  const modelJobs = [];
  let activeModels = 0;
  function pumpModels() {
    while (activeModels < 2 && modelJobs.length) {
      activeModels++;
      modelJobs.shift()();
    }
  }
  const nextFrame = () => new Promise(resolve => requestAnimationFrame(resolve));
  let mountTail = Promise.resolve();
  function loadCachedGltf(loader, key) {
    if (!gltfPromiseCache[key]) {
      gltfPromiseCache[key] = new Promise((resolve, reject) => {
        modelJobs.push(() => loader.load('models/' + key + '/model.gltf', resolve, undefined, reject));
        pumpModels();
      }).finally(() => {
        activeModels--;
        pumpModels();
      });
    }
    return gltfPromiseCache[key].then(gltf => {
      // Even cached instances get separate frames for fitting and upload.
      mountTail = mountTail.then(nextFrame);
      return mountTail.then(() => gltf.scene.clone(true));
    });
  }

  function tuneModel(root) {
    root.traverse(o => {
      if (!o.isMesh) return;
      o.castShadow = true;
      o.receiveShadow = true;
      const mats = Array.isArray(o.material) ? o.material : [o.material];
      for (const m of mats) {
        if (!m) continue;
        m.envMapIntensity = m.metalness>.4?.58:.29;
        if (typeof m.roughness === 'number' && m.roughness < 0.28 && (m.metalness || 0) < 0.4) {
          m.roughness = 0.34;
        }
        shadeInterior(m);
      }
      occluderMeshes.push(o);
    });
  }

  function chairRotation(f) {
    const r = f.r;
    const cx = r[0] + r[2] / 2;
    const cz = r[1] + r[3] / 2;
    let bx = null, bz = null, bd = 1e9;
    for (const g of plan.furniture) {
      if (['table', 'desk', 'coffee'].indexOf(g.t) < 0) continue;
      if (!Array.isArray(g.r)) continue;
      const gx = g.r[0] + g.r[2] / 2;
      const gz = g.r[1] + g.r[3] / 2;
      const d = Math.hypot(gx - cx, gz - cz);
      if (d < bd && d < 3.2) { bd = d; bx = gx; bz = gz; }
    }
    if (bx === null) return 0;
    // dining_chair 模型的椅背在 -Z、座位朝 +Z；转到"座位朝向桌子"即可。
    return Math.atan2(bx - cx, bz - cz);
  }

  function placePropModel(loader, key, x, baseY, z, targetH, rotY, maxW, footprint) {
    loadCachedGltf(loader, key).then(root => {
      root.rotation.y = rotY || 0;
      if(footprint){
        // Fit the rotated vertices, not the empty corners of transformed local boxes.
        const frame=new THREE.Group(),bounds=new THREE.Box3(),v=new THREE.Vector3();
        frame.add(root);frame.updateMatrixWorld(true);
        root.traverse(o=>{
          if(!o.isMesh)return;
          const pos=o.geometry.attributes.position;
          for(let i=0;i<pos.count;i++)bounds.expandByPoint(v.fromBufferAttribute(pos,i).applyMatrix4(o.matrixWorld));
        });
        const extent=bounds.getSize(v),sx=footprint.w*plan.expansion/extent.x,sz=footprint.d*plan.expansion/extent.z;
        const sy=targetH/extent.y;
        if(key==='planter_box')frame.scale.set(sx,sy,sz);
        else frame.scale.setScalar(Math.min(sx,sy,sz));
        const center=bounds.getCenter(v);
        frame.position.set(x-center.x*frame.scale.x,baseY-bounds.min.y*frame.scale.y,z-center.z*frame.scale.z);
        frame.name=key;
        if(['garden_bench','outdoor_set','fire_pit'].includes(key)){
          frame.traverse(o=>{
            if(o.isMesh){o.userData.yard=footprint;yardTargets.push(o);}
          });
        }
        if(key==='fire_pit')frame.traverse(o=>{
          if(o.isMesh&&o.geometry.attributes.uv&&o.material.isMeshStandardMaterial){
            o.material=o.material.clone();
            Object.assign(o.material,pbr('stone'));
            o.material.color.setHex(0xffffff);
          }
        });
        tuneModel(frame);registerFade(frame);scene.add(frame);renderer.shadowMap.needsUpdate=true;
        return;
      }
      root.updateMatrixWorld(true);
      let box = new THREE.Box3().setFromObject(root);
      const size = box.getSize(new THREE.Vector3());
      let s = targetH / Math.max(0.01, size.y);
      if (maxW && size.x * s > maxW) s = maxW / Math.max(0.01, size.x);
      if (maxW && size.z * s > maxW) s = Math.min(s, maxW / Math.max(0.01, size.z));
      root.scale.setScalar(s);
      root.updateMatrixWorld(true);
      box = new THREE.Box3().setFromObject(root);
      const c = box.getCenter(new THREE.Vector3());
      root.position.set(x - c.x, baseY - box.min.y, z - c.z);
      tuneModel(root);
      registerFade(root);
      scene.add(root);renderer.shadowMap.needsUpdate=true;
    }).catch(err => {
      console.warn('prop load failed', key, err);
    });
  }

  function loadFurnitureModels() {
    const loader = new THREE.GLTFLoader();
    let plantIdx = 0;
    for (const f of plan.furniture) {
      let key = MODEL_MAP[f.t];
      if (!key) continue;
      let x, z, w, d;
      if (f.t === 'plant' && typeof f.r === 'number') {
        x = f.x; z = f.y; w = d = Math.max(0.28, f.r * 2);
      } else if (Array.isArray(f.r) && f.r.length === 4) {
        x = f.r[0] + f.r[2] / 2;
        z = f.r[1] + f.r[3] / 2;
        w = f.r[2]; d = f.r[3];
      } else {
        continue;
      }
      if (f.t === 'plant') {
        key = PLANT_VARIANTS[plantIdx % PLANT_VARIANTS.length];
        plantIdx++;
      } else if (f.t === 'chair' && x > 11) {
        key = 'rocking_chair';
      } else if (f.t === 'chair' && x < 6.8 && z > 6.5) {
        key = 'desk_chair';
      }
      loadCachedGltf(loader, key).then(root => {
        let rot = typeof f.rot === 'number' && (f.t === 'sofa' || f.t === 'stove')
          ? f.rot
          : (MODEL_ROT[key] || 0);
        if (f.t === 'chair') rot = chairRotation(f);
        if (f.t === 'coffee' && w > d) rot = Math.PI / 2;
        // Scale the already rotated model along the floor plan axes.
        const model=root;
        model.rotation.y=rot;
        root=new THREE.Group();
        root.add(model);
        root.updateMatrixWorld(true);
        let box = new THREE.Box3().setFromObject(root);
        const size = box.getSize(new THREE.Vector3());
        if (f.t === 'plant') {
          const maxH = key === 'planter_small' ? 0.58 : (key === 'planter_01' ? 1.15 : 0.88);
          const s = Math.min((w * .98) / Math.max(0.01, size.x), (d * .98) / Math.max(0.01, size.z), maxH / Math.max(0.01, size.y));
          root.scale.setScalar(s);
        } else if (f.t === 'table' || f.t === 'desk' || f.t === 'coffee') {
          const targetH = f.t === 'coffee' ? 0.43 : (f.t === 'desk' ? 0.74 : 0.75);
          root.scale.set(w / Math.max(0.01, size.x), targetH / Math.max(0.01, size.y), d / Math.max(0.01, size.z));
        } else if (f.t === 'sofa') {
          root.scale.set(w / Math.max(0.01, size.x), 0.90 / Math.max(0.01, size.y), d / Math.max(0.01, size.z));
        } else if (f.t === 'shelf') {
          root.scale.set(w / Math.max(0.01, size.x), 1.72 / Math.max(0.01, size.y), d / Math.max(0.01, size.z));
        } else if (f.t === 'cabinet') {
          root.scale.set(w / Math.max(0.01, size.x), 0.76 / Math.max(0.01, size.y), d / Math.max(0.01, size.z));
        } else if (f.t === 'stove') {
          root.scale.set(w / Math.max(0.01, size.x), 0.88 / Math.max(0.01, size.y), d / Math.max(0.01, size.z));
        } else if (f.t === 'chair') {
          const targetH = key === 'desk_chair' ? 0.94 : 0.92;
          const s = Math.min((w * .99) / Math.max(0.01, size.x), (d * .99) / Math.max(0.01, size.z), targetH / Math.max(0.01, size.y));
          root.scale.setScalar(s);
        } else {
          const s = Math.min(w / Math.max(0.01, size.x), d / Math.max(0.01, size.z));
          root.scale.setScalar(s);
        }
        root.updateMatrixWorld(true);
        box = new THREE.Box3().setFromObject(root);
        const c = box.getCenter(new THREE.Vector3());
        root.position.set(x - c.x, -box.min.y, z - c.z);
        tuneModel(root);
        registerFade(root);
        addContact(x, z, w + 0.35, d + 0.35);
        scene.add(root);
        renderer.shadowMap.needsUpdate=true;
        if (f._proc) {
          let procItem = null;
          f._proc.traverse(o => {
            if (!o.isMesh) return;
            if (!procItem && o.userData?.item) procItem = o.userData.item;
            const i = occluderMeshes.indexOf(o);
            if (i >= 0) occluderMeshes.splice(i, 1);
            const j = interactive.indexOf(o);
            if (j >= 0) interactive.splice(j, 1);
          });
          if (procItem) {
            root.userData.fx = f._proc.userData.fx || (() => {});
            procItem.g = root;
            root.traverse(o => { if (o.isMesh) { o.userData.item = procItem; interactive.push(o); } });
          }
          scene.remove(f._proc);
          f._proc = null;
        }
      }).catch(err => {
        console.warn('model load failed', key, err);
      });
    }

    // 真实生活感高精摆件（Poly Haven CC0，按实际家具坐标精准贴合）
    const findF = (t, pred) => plan.furniture.find(g => g.t === t && Array.isArray(g.r) && (!pred || pred(g)));
    const livCoffee = findF('coffee', g => g.r[0] < 9);
    if (livCoffee) {
      const [x, z, w, d] = livCoffee.r;
      placePropModel(loader, 'tea_set', x + w * 0.5, 0.43, z + d * 0.34, 0.16, 0.3, 0.42);
      placePropModel(loader, 'vase', x + w * 0.52, 0.43, z + d * 0.72, 0.24, 0, 0.22);
    }
    const studyDesk = findF('desk');
    if (studyDesk) {
      const [x, z, w, d] = studyDesk.r;
      placePropModel(loader, 'desk_lamp', x + w * 0.16, 0.74, z + d * 0.26, 0.44, 0.5, 0.38);
      placePropModel(loader, 'books', x + w * 0.80, 0.74, z + d * 0.28, 0.22, -0.15, 0.42);
    }
    const studyTable = findF('table');
    if (studyTable) {
      const [x, z, w, d] = studyTable.r;
      placePropModel(loader, 'desk_lamp', x + w * 0.18, 0.75, z + d * 0.30, 0.42, 0.45, 0.36);
      placePropModel(loader, 'books', x + w * 0.80, 0.75, z + d * 0.28, 0.22, -0.22, 0.42);
      placePropModel(loader, 'tea_set', x + w * 0.50, 0.75, z + d * 0.56, 0.15, 0.2, 0.38);
    }
    const kitStove = findF('stove');
    if (kitStove) {
      const [x, z, w, d] = kitStove.r;
      placePropModel(loader, 'kettle', x + w * 0.34, 0.88, z + d * 0.36, 0.22, 0.4, 0.26);
    }
    const kitCounter = findF('counter');
    if (kitCounter) {
      const [x, z, w, d] = kitCounter.r;
      placePropModel(loader, 'kettle', x + w * 0.5, 0.925, z + .20, 0.24, Math.PI / 2, 0.28);
      placePropModel(loader, 'microwave', x + w * 0.56, 0.925, z + d - .33, 0.30, Math.PI / 2, 0.52);
    }
    const bed = findF('bed');
    if (bed) {
      const [bx, by, bw] = bed.r;
      let nx = bx + bw + 0.25 * (plan.expansion || 1);
      if (nx > plan.slab[0] + plan.slab[2] - 0.2) nx = bx - 0.3;
      const nz = by + 0.35 * (plan.expansion || 1);
      placePropModel(loader, 'alarm_clock', nx + 0.136, 0.44, nz + 0.134, 0.13, -0.25, 0.14);
    }
    const tub = findF('tub');
    if (tub) {
      const [x, z, w, d] = tub.r;
      placePropModel(loader, 'duck', x + w * 0.18, 0.56, z + d * 0.82, 0.11, 0.7, 0.14);
    }
    const balCoffee = findF('coffee', g => g.r[0] >= 9);
    if (balCoffee) {
      const [x, z, w, d] = balCoffee.r;
      placePropModel(loader, 'ukulele', x + .18, 0, z + d + .22, 0.62, 0.6, 0.32);
      placePropModel(loader, 'lantern', x + w * 0.52, 0.43, z + d * 0.5, 0.30, 0.25, 0.26);

    }
    // 玄关门口藤编欢迎地垫（从花园步入室内的温暖过渡）
    const coir=mat(0xc8a477,{rough:.96});coir.map=weave;coir.bumpMap=weave;coir.bumpScale=.014;
    const coirTrim=mat(0x4b7478,{rough:.92});
    scene.add(rbox(1.12,.022,.64,.04,coir,5.58*plan.expansion,.014,.56));
    scene.add(rbox(.96,.024,.48,.025,coirTrim,5.58*plan.expansion,.016,.56));
    scene.add(rbox(.88,.026,.40,.02,coir,5.58*plan.expansion,.017,.56));
    // 花园高精户外创意场景（户外茶桌椅、星空篝火石灶+暖火光、木野餐桌、庭院木长椅、花箱、木灯笼、小猫雕塑）
    const scale=plan.expansion||1;
    for(const item of window.courtyardProps){
      const {key,x,z,h,yaw}=item;
      placePropModel(loader,key,x*scale,0,z*scale,h,yaw,null,item);
    }
    // 室内非重复特色家具与艺术摆件（落地大摆钟、复古座钟、第二款花瓶、单人休闲椅）
    const bedCab = findF('cabinet');
    if (bedCab) {
      const [x, z, w, d] = bedCab.r;
      placePropModel(loader, 'mantel_clock', x + w * 0.35, 0.76, z + d * 0.5, 0.26, 0, 0.30);
      placePropModel(loader, 'vase_02', x + w * 0.75, 0.76, z + d * 0.5, 0.28, 0, 0.22);
    }
    placePropModel(loader, 'grandfather_clock', 4.69*scale, 0, 0.46, 1.98, 0, 0.62);
    placePropModel(loader, 'lounge_chair', 3.53*scale, 0, 8.62*scale, 0.88, Math.PI * 0.82, 0.95);
  }

  // ------------------------------------------------------------ 摆设（复用已有模型）
  function buildBedsideLamps() {
    // 床头柜 + 小灯
    for (const f of plan.furniture) {
      if (f.t !== 'bed' || !Array.isArray(f.r)) continue;
      const [bx, by, bw, bd] = f.r;
      let nx = bx + bw + .25*plan.expansion;
      if (nx > plan.slab[0] + plan.slab[2] - 0.2) nx = bx - 0.3;
      const nz = by + .35*plan.expansion;
      const ns = rbox(0.42, 0.42, 0.42, .035, new THREE.MeshStandardMaterial(pbr('wood')), nx, 0.21, nz);
      scene.add(ns);
      scene.add(rbox(.456,.032,.453,.015,new THREE.MeshStandardMaterial(pbr('wood')),nx,.422,nz));
      for(const y of [.122,.312]){
        scene.add(rbox(.369,.158,.031,.014,mat(0xe7c6a2),nx,y,nz+.216));
        scene.add(rbox(.081,.018,.042,.008,brassHardware,nx,y+.022,nz+.246));
      }
      const bulb = new THREE.Mesh(new THREE.SphereGeometry(0.06, 10, 8),
        new THREE.MeshBasicMaterial({ color: 0xffe0b0 }));
      const lampX=nx-.066,lampZ=nz-.065;
      bulb.position.set(lampX, 0.56, lampZ);
      scene.add(cyl(0.025, 0.035, 0.16, mat(0x2a2622, { metal: 0.6, rough: 0.4 }), lampX, 0.5, lampZ, 8));
      scene.add(bulb);
      scene.add(cyl(.095,.164,.174,mat(0xffd49a,{emissive:0xffb77d,ei:.29}),lampX,.627,lampZ,20));
      const pl = new THREE.PointLight(0xffd8a8, 0.5, 2.2, 1.5);
      pl.position.set(lampX, 0.6, lampZ);
      scene.add(pl);
      lamps.push(pl);
    }
  }

  function buildDetails() {
    for (const f of plan.furniture) {
      if (!Array.isArray(f.r)) continue;
      const [x, y, w, d] = f.r;
      const cx = x + w / 2;
      const cz = y + d / 2;
      if(f.t==='counter'){
        // Upper cupboards face the same way as the worktop drawers.
        const trim=mat(0xb7814b,{metal:.9}),enamel=mat(0xffebc8,{rough:.46});
        scene.add(rbox(.48,.65,d,.025,mat(0x53827b),x+.146,1.955,cz));
        for(let j=0;j<4;j++){
          const at=y+d*(j+.5)/4;
          scene.add(rbox(.033,.60,d*.239,.015,enamel,x+.398,1.95,at));
          scene.add(box(.053,.021,.208,trim,x+.441,1.738,at));
        }
        const led=mat(0xffdea5,{emissive:0xffbe65,ei:.9});
        ceilingLights.push(led);
        scene.add(box(.029,.017,d*.96,led,x+.36,1.624,cz));
      }

    }
  }
  // 楼外：地面 + 街道 + 3D 楼群 + 路灯 + 夜空
  function buildExterior() {
    // 夜空
    const c = document.createElement('canvas');
    c.width = 2048;
    c.height = 1024;
    const g = c.getContext('2d');
    const grad = g.createLinearGradient(0, 0, 0, 1024);
    grad.addColorStop(0, '#04070e');
    grad.addColorStop(0.45, '#0a1828');
    grad.addColorStop(0.62, '#15304a');
    grad.addColorStop(0.72, '#2a4152');
    grad.addColorStop(1, '#0a0f16');
    g.fillStyle = grad;
    g.fillRect(0, 0, 2048, 1024);
    for (let i = 0; i < 900; i++) {
      g.fillStyle = 'rgba(220,240,255,' + (0.15 + Math.random() * 0.7) + ')';
      g.fillRect(Math.random() * 2048, Math.random() * 560, 1.5, 1.5);
    }
    const mg = g.createRadialGradient(1500, 220, 10, 1500, 220, 130);
    mg.addColorStop(0, 'rgba(225,242,255,.9)');
    mg.addColorStop(1, 'rgba(200,230,255,0)');
    g.fillStyle = mg;
    g.beginPath();
    g.arc(1500, 220, 130, 0, Math.PI * 2);
    g.fill();
    scene.background = new THREE.Color(0x0b1624);

    // 地面 + 街道
    const gc = document.createElement('canvas');
    gc.width = gc.height = 512;
    const gg = gc.getContext('2d');
    gg.fillStyle = '#0b0d12';
    gg.fillRect(0, 0, 512, 512);
    gg.strokeStyle = '#1b2430';
    gg.lineWidth = 2;
    for (let i = 0; i <= 512; i += 64) {
      gg.beginPath(); gg.moveTo(i, 0); gg.lineTo(i, 512); gg.stroke();
      gg.beginPath(); gg.moveTo(0, i); gg.lineTo(512, i); gg.stroke();
    }
    gg.strokeStyle = '#3a3f48';
    gg.lineWidth = 3;
    for (let i = 0; i <= 512; i += 256) {
      gg.beginPath(); gg.moveTo(0, i); gg.lineTo(512, i); gg.stroke();
    }
    gg.strokeStyle = 'rgba(240,220,160,.5)';
    gg.lineWidth = 2;
    gg.setLineDash([14, 14]);
    gg.beginPath(); gg.moveTo(0, 256); gg.lineTo(512, 256); gg.stroke();
    gg.setLineDash([]);
    const gt = new THREE.CanvasTexture(gc);
    gt.wrapS = gt.wrapT = THREE.RepeatWrapping;
    gt.repeat.set(18, 18);
    const ground = new THREE.Mesh(new THREE.PlaneGeometry(160, 160),
      new THREE.MeshStandardMaterial({ map: gt, color: 0x55606a, metalness: 0.1, roughness: 0.95, emissive: 0x0a1018, emissiveIntensity: 0.8 }));
    ground.rotation.x = -Math.PI / 2;
    ground.position.set(6.3, -0.45, -20);
    ground.receiveShadow = true;
    scene.add(ground);

    // 楼群
    function makeBuildingTexture() {
      const bc = document.createElement('canvas');
      bc.width = 128;
      bc.height = 256;
      const bg = bc.getContext('2d');
      bg.fillStyle = '#070d16';
      bg.fillRect(0, 0, 128, 256);
      for (let y = 6; y < 250; y += 12) {
        for (let x = 6; x < 122; x += 14) {
          const lit = Math.random() > 0.45;
          bg.fillStyle = lit
            ? 'rgba(255,214,150,' + (0.5 + Math.random() * 0.5) + ')'
            : 'rgba(30,50,70,.5)';
          bg.fillRect(x, y, 7, 6);
        }
      }
      return new THREE.CanvasTexture(bc);
    }
    const bTex = makeBuildingTexture();
    function tower(x, z, w, h) {
      const tex = bTex.clone();
      tex.wrapS = tex.wrapT = THREE.RepeatWrapping;
      tex.repeat.set(Math.max(1, Math.round(w / 2)), Math.max(1, Math.round(h / 3)));
      tex.needsUpdate = true;
      const m = new THREE.MeshBasicMaterial({ map: tex, color: 0x9fb8d0, toneMapped: false, fog: true });
      const b = new THREE.Mesh(new THREE.BoxGeometry(w, h, w * 0.9), m);
      b.position.set(x, h / 2 - 0.4, z);
      scene.add(b);
    }
    for (let i = 0; i < 26; i++) {
      tower(6.3 + (Math.random() - 0.5) * 44, -12 - Math.random() * 18, 2 + Math.random() * 3, 5 + Math.random() * 10);
    }
    for (let i = 0; i < 12; i++) {
      tower(26 + Math.random() * 12, 2 + (Math.random() - 0.5) * 24, 2 + Math.random() * 3, 4 + Math.random() * 8);
    }

    // 路灯
    for (let i = 0; i < 8; i++) {
      const x = -2 + i * 3.0;
      const z = -6;
      scene.add(box(0.07, 3.4, 0.07, mat(0x1a1a1a, { metal: 0.8, rough: 0.3 }), x, 1.7, z));
      const bulb = new THREE.Mesh(new THREE.SphereGeometry(0.1, 8, 6),
        new THREE.MeshBasicMaterial({ color: 0xffd8a0 }));
      bulb.position.set(x, 3.45, z);
      scene.add(bulb);
      scene.add(cyl(.095,.164,.174,mat(0xffd49a,{emissive:0xffb77d,ei:.29}),nx,.627,nz,20));
      const pl = new THREE.PointLight(0xffc880, 0.5, 6, 1.85);
      pl.position.set(x, 3.3, z);
      scene.add(pl);
    }
  }
  function buildFineDetails() {
    // A wall clock above the writing desk and a pair of brass reading sconces.
    const oak=mat(0x956040,{rough:.58}),brass=mat(0xc88b48,{metal:.75,rough:.28});
    const desk=plan.furniture.find(o=>o.t==='desk');
    if(desk){
      const [x,z,w]=desk.r,cx=x+w/2;
      const wall=plan.rooms.find(o=>o.id==='her_room').rect[1];
      const face=cyl(.313,.313,.076,oak,cx,1.83,wall+.11,48);
      face.rotation.x=Math.PI/2;scene.add(face);
      const dial=cyl(.272,.272,.018,mat(0xfff5dc),cx,1.83,wall+.157,48);
      dial.rotation.x=Math.PI/2;scene.add(dial);
      for(let i=0;i<12;i++){
        const a=i*Math.PI/6;
        const tick=box(.012,i%3?.029:.052,.012,oak,cx+Math.sin(a)*.235,1.83+Math.cos(a)*.235,wall+.171);
        tick.rotation.z=-a;scene.add(tick);
      }
      for(const length of [.125,.196]){
        const pivot=new THREE.Group();
        pivot.position.set(cx,1.83,wall+.19);
        pivot.add(box(.018,length,.01,oak,0,length/2,0));scene.add(pivot);hands.push(pivot);
      }
    }
    const bed=plan.furniture.find(o=>o.t==='bed');
    if(bed){
      const [x,z,w]=bed.r;
      for(const dx of [.18,w-.18]){
        const mount=box(.145,.36,.073,oak,x+dx,1.63,z-.05);
        const arm=box(.041,.041,.28,brass,x+dx,1.72,z+.053);
        const shade=mat(0xffcf96,{emissive:0xffa84a,ei:.29,rough:.8});
        ceilingLights.push(shade);
        scene.add(mount,arm,cyl(.105,.174,.18,shade,x+dx,1.627,z+.18,18));
        scene.add(box(.09,1.51,.09,oak,x+dx,.82,z-.05));
      }
    }
    for (const f of plan.furniture) {
      if (!Array.isArray(f.r)) continue;
      const [x, y, w, d] = f.r;
      const cx = x + w / 2;
      const cz = y + d / 2;
      if(f.t==='counter'){
        scene.add(rbox(.45,.042,.32,.019,Object.assign(oak,{map:timber}),cx+.04,.946,cz+.45));
        scene.add(cyl(.095,.08,.17,mat(0xc97553,{rough:.46}),cx+.16,1.01,cz+.775,18));
      }
      if (f.t === 'vanity') {
        const bx=x+w+.32, brass=mat(0xc88f4b,{metal:.58,rough:.32});
        const bar=cyl(.013,.013,.4,brass,bx,1.28,.21,12);
        bar.rotation.z=Math.PI/2;scene.add(bar);
        for(const side of [-1,1])scene.add(rbox(.035,.044,.17,.009,brass,bx+side*.183,1.28,.137));
        const cloth=mat(0x64b3b1,{rough:.95});cloth.map=weave;cloth.bumpMap=weave;cloth.bumpScale=.01;
        scene.add(rbox(.282,.483,.055,.022,cloth,bx,1.06,.224));
        for(const y of [.857,.88])scene.add(box(.28,.008,.006,mat(0xffefd9),bx,y,.252));
        const matIvory=mat(0xf5eee0,{rough:.96});matIvory.map=weave;matIvory.bumpMap=weave;matIvory.bumpScale=.012;
        scene.add(rbox(.96,.022,.56,.09,cloth,cx,.014,y+d+.40));
        scene.add(rbox(.84,.025,.44,.07,matIvory,cx,.017,y+d+.40));
        for(const sx of [-.32,.32])scene.add(box(.028,.006,.40,cloth,cx+sx,.031,y+d+.40));
        for(let i=-4;i<=4;i++){
          for(const sx of [-.49,.49])scene.add(box(.04,.008,.018,matIvory,cx+sx,.012,y+d+.40+i*.048));
        }
      }
      if (f.t === 'wardrobe') {
        scene.add(box(0.025, 1.75, 0.03,
          mat(0x0c1118, { metal: 0.4, rough: 0.5 }), cx, 1.0, y + d + 0.02));
        for (const sx of [cx - w * 0.22, cx + w * 0.22]) {
          scene.add(box(0.03, 0.26, 0.03,
            mat(0xc8b090, { metal: 0.85, rough: 0.2 }), sx, 1.1, y + d + 0.05));
        }
      }
    }
  }
  // ------------------------------------------------------------ TA
  const herRing = new THREE.Mesh(
    new THREE.RingGeometry(0.42, 0.5, 48),
    new THREE.MeshBasicMaterial({ color: neon, transparent: true, opacity: 0.10, side: THREE.DoubleSide }));
  herRing.rotation.x = -Math.PI / 2;
  herRing.position.y = 0.03;
  scene.add(herRing);
  const herLight = new THREE.PointLight(0x67e8f9, 0.35, 3.2);
  herLight.position.set(6.3, 1.0, 4.4);
  scene.add(herLight);

  const herShadow = addContact(6.3,4.4,1.16,.72);
  herShadow.material = CONTACT_MAT.clone();
  herShadow.material.opacity = 0.55;

  const herGlow = new THREE.Sprite(new THREE.SpriteMaterial({
    map: GLOW_TEX, color: 0x67e8f9, transparent: true, opacity: 0.045, depthWrite: false,
  }));
  herGlow.scale.set(1.8, 1.8, 1);
  herGlow.position.set(6.3, 0.95, 4.4);
  scene.add(herGlow);

  // ------------------------------------------------------------ Live2D
  let liveApp = null;
  let liveModel = null;
  let liveHolder = null;

  async function initLive2D() {
    if (!window.PIXI || !PIXI.live2d) return;
    try {
      liveApp = new PIXI.Application({
        view: liveCanvas,
        transparent: true,
        resizeTo: window,
        antialias: true,
        autoDensity: true,
        resolution: Math.min(1.35, window.devicePixelRatio || 1),
      });
      liveModel = await PIXI.live2d.Live2DModel.from('/static/live2d/companion/model3.json');
      liveHolder = new PIXI.Container();
      liveHolder.addChild(liveModel);
      liveApp.stage.addChild(liveHolder);
      liveCanvas.style.display = '';
      liveCanvas.style.visibility = 'visible';
      liveCanvas.style.opacity = '1';
    } catch (e) {
      console.warn('live2d load failed', e);
      liveCanvas.style.display = 'none';
    }
  }

  function project3(x, y, z) {
    const v = new THREE.Vector3(x, y, z).project(camera);
    const w = renderer.domElement.clientWidth;
    const h = renderer.domElement.clientHeight;
    return { x: (v.x * 0.5 + 0.5) * w, y: (-v.y * 0.5 + 0.5) * h, z: v.z, visible: v.z >= -1 && v.z < 1 };
  }

  const bubble = $('bubble');

  // 表情：跟情绪/痛经联动（复用视频通话那套参数）
  const EXPR_PARAMS = {
    exp01_mouth: { PARAM_EXP1: 1 },
    exp02_three_mouth: { PARAM_EXP2: 1 },
    exp02_grit: { PARAM_EXP2: -1 },
    exp03_dark: { PARAM_EXP3: 1 },
    exp04_blush: { PARAM_EXP4: 1 },
    exp05_oo: { PARAM_EXP5: 1 },
    exp05_brackets: { PARAM_EXP5: -1 },
    exp06_xx: { PARAM_EXP6: 1 },
    exp07_drool: { PARAM_EXP7: 1 },
    exp08_omouth: { PARAM_EXP8: 1 },
    exp08_worry: { PARAM_EXP7: -1 },
    exp08_chestnut: { PARAM_EXP8: -1 },
  };
  const EXP_KEYS = ['PARAM_EXP1', 'PARAM_EXP2', 'PARAM_EXP3', 'PARAM_EXP4',
    'PARAM_EXP5', 'PARAM_EXP6', 'PARAM_EXP7', 'PARAM_EXP8',
    'Paramcol_1', 'Paramcol_2', 'Paramcol_3'];
  let lastExpr = '';

  function setExpression(name) {
    if (!liveModel) return;
    const core = liveModel.internalModel && liveModel.internalModel.coreModel;
    if (!core) return;
    for (const key of EXP_KEYS) {
      try { core.setParameterValueById(key, 0); } catch (e) { /* 模型没有这个参数 */ }
    }
    const p = EXPR_PARAMS[name];
    if (!p) return;
    for (const [k, v] of Object.entries(p)) {
      try { core.setParameterValueById(k, v); } catch (e) { /* 忽略 */ }
    }
  }

  function applyExpression() {
    if (!state || !liveModel) return;
    if (EXPR_LOCK) {
      if (EXPR_LOCK !== lastExpr) { lastExpr = EXPR_LOCK; setExpression(EXPR_LOCK); }
      return;
    }
    const m = state.mood || {};
    const emo = m.emotion || '';
    let name = '';
    if (m.period_pain > 0.35 || m.cramps > 0.35) name = 'exp08_worry';
    else if (m.anger > 0.4) name = 'exp06_xx';
    else if (m.sad > 0.4) name = 'exp08_worry';
    else if (emo.indexOf('羞') >= 0) name = 'exp04_blush';
    else if (emo.indexOf('惊') >= 0) name = 'exp05_oo';
    else if (m.valence > 0.35) name = 'exp04_blush';
    else if (m.valence > 0.15) name = 'exp01_mouth';
    if (name === lastExpr) return;
    lastExpr = name;
    setExpression(name);
  }

  // Use WebGL depth for both the walking clip and the poster. Keep the DOM
  // button as the accessible hit target, without drawing over foreground props.
  const actor=new THREE.Sprite(new THREE.SpriteMaterial({transparent:true,alphaTest:.17,toneMapped:false}));
  actor.center.set(.5,.085);actor.renderOrder=-1;actor.visible=false;scene.add(actor);
  // Preserve WebM alpha on WebView2 when uploading frames to the GPU.
  const clipCanvas=document.createElement('canvas');
  clipCanvas.width=640;clipCanvas.height=360;
  const clipCtx=clipCanvas.getContext('2d'),map=new THREE.CanvasTexture(clipCanvas);
  map.encoding=THREE.sRGBEncoding;map.generateMipmaps=false;map.minFilter=THREE.LinearFilter;
  actor.material.map=map;
  let lastFrame=-1,lastSource='';
  function actorFrame(pin,enabled,x,y,z,seated,fpAlpha=1){
    const frame=enabled&&fpAlpha>.02&&roomPet.frame();
    actor.visible=!!frame;
    pin.classList.toggle('depth-actor',!!frame);
    if(!frame)return;
    const current=frame.currentTime||0;
    if(lastSource!==frame.src||lastFrame!==current){
      clipCtx.clearRect(0,0,640,360);clipCtx.drawImage(frame,0,0,640,360);
      map.needsUpdate=true;lastFrame=current;lastSource=frame.src;
    }
    const height=(seated?1.56:1.86)*(fp.on?.92:1);
    const mirror=pin.dataset.direction==='right';
    map.repeat.x=mirror?-1:1;map.offset.x=mirror?1:0;
    actor.material.opacity=fpAlpha;
    actor.scale.set(height*16/9,height,1);
    actor.position.set(x,y+.018,z);
  }
  function opaqueHit({object,face}) {
    const mat=Array.isArray(object.material)?object.material[face?.materialIndex||0]:object.material;
    if(!mat?.visible || (mat.transparent && mat.opacity<.5))return false;
    for(let p=object;p;p=p.parent)if(!p.visible)return false;
    return true;
  }
  function placeLive2D() {
    if (!liveModel) {
      const visible = Boolean(state?.her?.inHouse) && !(fp.on && fp.her);
      herRing.visible=false;herShadow.visible=visible;herLight.intensity=visible?.19:0;
      herGlow.visible=false;
      const pin=$('location-pin');
      const [gx,gz]=visible?herPos(now()):[0,0];
      const seated=trip?.arrived&&trip.id==='swing';
      const [ax,ay,az]=seated?garden.seat():[gx,bridgeHeight(gx,gz)||(inGarden(gx,gz,plan.expansion)?-.06:0),gz];
      const point=project3(ax,ay,az);
      const height=Math.round(clamp(canvas.clientHeight*(seated?1.46:1.65)/(2*Math.tan(camera.fov*Math.PI/360)*Math.max(.2,camera.position.distanceTo(new THREE.Vector3(ax,ay,az)))),38,320));
      pin.hidden=!visible||fp.on||!point.visible;
      // Prevent giant Q-sprite head occlusion at close range in first-person view with smooth depth fade.
      const fpDist=fp.on?Math.hypot(ax-fp.pos.x,az-fp.pos.z):99;
      const fpAlpha=fp.on?clamp((fpDist-1.35)/.7,0,1):1;
      const drawActor=visible&&point.visible&&fpAlpha>.02;
      roomPet.tick(state?.her,now(),drawActor);
      if(!pin.hidden){
        const dir=roomFacing(state.her,now(),(x,z)=>project3(x,0,z).x,pin.dataset.direction||'left');
        if(pin.dataset.direction!==dir)pin.dataset.direction=dir;
        if(pin.heightCache!==height){pin.heightCache=height;pin.style.height=height+'px';}
        pin.style.transform='translate3d('+Math.round(point.x)+'px,'+Math.round(point.y)+'px,0) translate(-50%,-92%)';
      }
      actorFrame(pin,drawActor,ax,ay,az,seated,fpAlpha);
      if(seated)herRing.visible=herShadow.visible=false;
      if(bubble.style.display==='block'){
        const onscreen=!bubble.classList.contains("notice")&&visible&&point.visible&&point.x>0&&point.x<innerWidth&&point.y>0&&point.y<innerHeight;
        bubble.style.left=Math.min(innerWidth*.72,Math.max(innerWidth*.28,onscreen?point.x:innerWidth/2))+'px';
        bubble.style.top=Math.max(110,onscreen?point.y-height*.95:innerHeight*.32)+'px';
      }
      if (visible) {
        const [x,z]=herPos(now());
        herRing.position.set(x,0.03,z);
        herGlow.position.set(x,0.95,z);
        herShadow.position.set(x,ay+.012,z);
        herLight.position.set(x,1,z);
      }
      return;
    }
    if (fp.on && fp.her) {
      // "她此刻"：镜头就是她的眼睛，不能再把她的立绘贴在画面上。
      // 注意用 opacity/visibility 隐藏，不用 display:none —— WebGL canvas 被
      // display:none 后再恢复，部分显卡会把画布顶部（头）裁掉。
      liveCanvas.style.opacity = '0';
      liveCanvas.style.visibility = 'hidden';
      if (herRing) herRing.visible = false;
      if (herShadow) herShadow.visible = false;
      if (herGlow) herGlow.visible = false;
      if (bubble) bubble.style.display = 'none';
      return;
    }
    if (!liveHolder || !liveModel || !state) return;
    // 其它第一人称房间 / 俯瞰：都要正常显示她的 Live2D
    liveCanvas.style.display = '';
    liveCanvas.style.visibility = 'visible';
    liveCanvas.style.opacity = '1';
    const [hx, hz] = herPos(now());
    const feet = project3(hx, 0.02, hz);
    const head = project3(hx, 1.72, hz);
    const pxH = Math.max(30, feet.y - head.y);
    let fpSeen = true;
    if (fp.on) {
      // 房间视角里，只有真的能看见她（中间没有墙/家具）才显示，
      // 否则 2D 立绘会隔墙浮在墙上。
      const chest = new THREE.Vector3(hx, 1.0, hz);
      const dir = chest.clone().sub(camera.position);
      const d = dir.length();
      if (d > 0.05) {
        dir.normalize();
        raycaster.set(camera.position, dir);
        raycaster.far = Math.max(0.05, d - 0.2);
        fpSeen = !raycaster.intersectObjects(occluderMeshes, false).some(opaqueHit)
          && (!enclosure.visible || !raycaster.intersectObjects(enclosure.children, false).some(opaqueHit));
      }
    }
    const s = (pxH * 1.08) / liveModel.height;
    liveHolder.scale.set(s);
    liveHolder.x = feet.x - liveModel.width * s / 2;
    liveHolder.y = feet.y - liveModel.height * s;
    liveHolder.visible = fpSeen && feet.visible && feet.x > -300 && feet.x < window.innerWidth + 300;
    if (fp.on) {
      if (herRing) herRing.visible = false;
      if (herGlow) herGlow.visible = false;
      if (herShadow) herShadow.visible = fpSeen;
    }

    // 只淡脚踝以下：整张画布默认不透明，到脚踝附近才开始透明。
    // 不再用固定高度的 band —— 小窗口/远视角时 band 会把头也裁掉。
    const fadeTop = Math.max(0, feet.y - Math.min(18,pxH*.055));
    const fadeBottom = Math.max(fadeTop + 1, feet.y + 6);
    // 2026-11-05：这几行以前每帧都写一遍（每秒 60 次 style + 字符串拼接 = 每帧一次样式重算）。
    // 只有脚的位置真的变了才重建 mask；其余属性是常量，设一次就够。
    const key = Math.round(fadeTop) + ':' + Math.round(fadeBottom);
    if (key !== maskKey) {
      maskKey = key;
      const fadeMid = fadeTop + (fadeBottom - fadeTop) * 0.55;
      const mask = `linear-gradient(to bottom, #000 0px, #000 ${fadeTop}px, rgba(0,0,0,.55) ${fadeMid}px, transparent ${fadeBottom}px, transparent 100%)`;
      liveCanvas.style.maskImage = mask;
      liveCanvas.style.webkitMaskImage = mask;
      liveCanvas.style.maskSize = '100% 100%';
      liveCanvas.style.webkitMaskSize = '100% 100%';
      liveCanvas.style.maskPosition = '0 0';
      liveCanvas.style.webkitMaskPosition = '0 0';
      liveCanvas.style.maskRepeat = 'no-repeat';
    }
    // 不再给整张全屏 Live2D 画布加 CSS drop-shadow：
    // 那会在每一帧对整屏做离屏滤镜，是本页最大的隐性开销之一。
    if (liveCanvas.style.filter !== 'none') liveCanvas.style.filter = 'none';

    herRing.position.set(hx, 0.03, hz);
    herLight.position.set(hx, 1.0, hz);
    herShadow.position.set(hx, 0.018, hz);
    herGlow.position.set(hx, 0.95, hz);

    const act = state.her.activity;
    if (act && (!fp.on || fpSeen)) {
      bubble.style.display = 'block';
      bubble.textContent = act;
      const b = project3(hx, 1.75, hz);
      bubble.style.left = b.x + 'px';
      bubble.style.top = (b.y - 8) + 'px';
    } else {
      bubble.style.display = 'none';
    }
  }

  // ------------------------------------------------------------ 视角控制
  function applyCamera() {
    if (fp.on) {
      camera.position.copy(fp.pos);
      camera.rotation.order = 'YXZ';
      camera.rotation.set(fp.pitch, fp.yaw, 0, 'YXZ');
      camera.updateMatrixWorld();
      return;
    }
    const t = view.target;
    const d = view.dist;
    camera.position.set(
      t.x + d * Math.cos(view.el) * Math.cos(view.az),
      t.y + d * Math.sin(view.el),
      t.z + d * Math.cos(view.el) * Math.sin(view.az));
    camera.lookAt(t);
  }

  let walker;
  const moveKeys=new Set(),axis={x:0,z:0,vx:0,vz:0,phase:0,id:null};
  const pad=document.createElement('div');
  pad.id='walk-stick';pad.title='拖动行走 · WASD 或方向键';
  const thumb=document.createElement('i');pad.appendChild(thumb);document.body.appendChild(pad);
  function releaseStick(){
    axis.x=axis.z=0;axis.id=null;thumb.style.transform='';
  }
  function stopWalk(){
    moveKeys.clear();releaseStick();axis.vx=axis.vz=0;
  }
  function steer(e){
    if(e.pointerId!==axis.id)return;
    const r=pad.getBoundingClientRect(),dx=e.clientX-r.left-r.width/2,dz=e.clientY-r.top-r.height/2;
    const radius=r.width*.29,len=Math.hypot(dx,dz),m=Math.max(len,radius);
    axis.x=len<5?0:dx/m;axis.z=len<5?0:dz/m;
    thumb.style.transform='translate('+axis.x*30+'px,'+axis.z*30+'px)';
  }
  pad.onpointerdown=e=>{
    if(!fp.on||axis.id!==null||e.button!==0)return;
    e.preventDefault();axis.id=e.pointerId;
    if(e.isTrusted)pad.setPointerCapture(e.pointerId);
    steer(e);
  };
  pad.onpointermove=steer;
  pad.onpointerup=pad.onpointercancel=pad.onlostpointercapture=e=>{if(e.pointerId===axis.id)releaseStick();};
  const controls=['KeyW','KeyS','KeyA','KeyD','ArrowUp','ArrowDown','ArrowLeft','ArrowRight','ShiftLeft','ShiftRight'];
  window.addEventListener('keydown',e=>{
    if(!fp.on||e.ctrlKey||e.altKey||e.metaKey||e.isComposing||!controls.includes(e.code)||
       e.target.closest?.('input,textarea,select,[contenteditable]'))return;
    e.preventDefault();moveKeys.add(e.code);
  });
  window.addEventListener('keyup',e=>moveKeys.delete(e.code));
  window.addEventListener('blur',stopWalk);
  document.addEventListener('visibilitychange',stopWalk);
  const yardTargets=[];
  function bridgeHeight(x,z){
    const u=(x/plan.expansion-17.4)/1.72;
    return Math.abs(z/plan.expansion-4.6)<.54?Math.max(0,.387-.32*u*u):0;
  }
  let seated=null;
  function useYard(p){
    if(!garden||!p)return;
    const k=plan.expansion,x=p.x*k,z=p.z*k;
    if(p.key==='fire_pit'){
      garden.stoke(performance.now()/1000);
      parent.tideTone?.('tap');
      return;
    }
    if(seated)return;
    const bench=p.key==='garden_bench';
    const sx=x+(bench?0:.58),sz=z+(bench?.06:.08);
    const exit=walker.viewpoint(sx,z+p.d*k/2+.42);
    if(!exit)return;
    if(visiting)visitGarden(false);
    cameraMove=null;
    if(!fp.on)setFP(true,'living',false);
    stopWalk();
    fp.eye=1.52;fp.her=false;syncFpAvatar();
    fp.room='garden';
    fp.pos.set(sx,fp.eye,sz);
    const pit=window.courtyardProps.find(v=>v.key==='fire_pit');
    fp.yaw=bench?Math.atan2(sx-pit.x*k,sz-pit.z*k):Math.PI/2;
    fp.pitch=bench?-.24:-.16;
    seated={exit,elapsed:0};
    document.querySelector('#fpbar .tag').textContent='坐在庭院 · WASD / 空格 / Esc 起身';
  }
  function standUp(){
    const [x,z]=seated.exit;
    seated=null;fp.pos.set(x,fp.eye,z);
    document.querySelector('#fpbar .tag').textContent='第一人称 · 花园';
  }
  window.addEventListener('keydown',e=>{
    if(!fp.on||e.ctrlKey||e.metaKey||e.altKey||e.isComposing||
       e.target.closest?.('input,textarea,select,[contenteditable]'))return;
    if(seated&&['KeyW','KeyA','KeyS','KeyD','Space','Escape','ArrowLeft','ArrowRight','ArrowUp','ArrowDown'].includes(e.code)){
      standUp();
      if(e.code==='Escape'||e.code==='Space'){e.preventDefault();e.stopImmediatePropagation();}
      return;
    }
    if(e.code!=='KeyE'||e.repeat||fp.pos.z>=0)return;
    const distance=p=>Math.hypot(fp.pos.x-p.x*plan.expansion,fp.pos.z-p.z*plan.expansion);
    const nearby=window.courtyardProps.filter(p=>['garden_bench','outdoor_set','fire_pit'].includes(p.key)&&
      (!seated||p.key==='fire_pit')&&distance(p)<(seated?2.65:1.9));
    useYard(nearby.sort((a,b)=>distance(a)-distance(b))[0]);
  },true);
  function walkFrame(dt){
    if(!fp.on||fp.her)return;
    if(seated&&(axis.x||axis.z))standUp();
    if(seated){
      seated.elapsed+=dt;
      const u=reducedMotion.matches?1:Math.min(1,seated.elapsed/.25);
      fp.pos.y=fp.eye+(1.09-fp.eye)*u*u*(3-2*u)+(reducedMotion.matches?0:.005*Math.sin(seated.elapsed*1.7));
      return;
    }
    const down=(key,alt)=>Number(moveKeys.has(key)||moveKeys.has(alt));
    const x=axis.x+down('KeyD','ArrowRight')-down('KeyA','ArrowLeft');
    const z=axis.z+down('KeyS','ArrowDown')-down('KeyW','ArrowUp');
    const sprint=(moveKeys.has('ShiftLeft')||moveKeys.has('ShiftRight'))?1.88:1;
    const speed=(1.62*sprint)/Math.max(1,Math.hypot(x,z)),c=Math.cos(fp.yaw),sn=Math.sin(fp.yaw);
    const response=1-Math.exp(-dt*(x||z?14:22));
    axis.vx+=((x*c+z*sn)*speed-axis.vx)*response;
    axis.vz+=((z*c-x*sn)*speed-axis.vz)*response;
    if(Math.abs(axis.vx)+Math.abs(axis.vz)<.002){fp.pos.y=fp.eye+bridgeHeight(fp.pos.x,fp.pos.z);return;}
    const px=fp.pos.x,pz=fp.pos.z;
    const room=walker.step(fp.pos,axis.vx*dt,axis.vz*dt);
    const travelled=Math.hypot(px-fp.pos.x,pz-fp.pos.z);
    const footfall=Math.floor(axis.phase/Math.PI);
    axis.phase+=travelled*6.12;
    if(Math.floor(axis.phase/Math.PI)!==footfall&&!document.hidden)
      parent.tideStep?.(room?.id,Math.min(1,travelled/Math.max(dt,.001)));
    fp.pos.y=fp.eye+bridgeHeight(fp.pos.x,fp.pos.z)+(reducedMotion.matches?0:.009*Math.sin(axis.phase)*Math.min(1,travelled/Math.max(dt,.001)));
    if(room&&room.id!==fp.room){
      fp.room=room.id;document.querySelector('#fpbar .tag').textContent='第一人称 · '+room.name;
      updateFpButtons();
    }
    if(roomBenchmark)parent.__desktopSmoke.walk=[px,pz,fp.pos.x,fp.pos.z];
  }

  function fpRoom(id) {
    if (!plan) return null;
    id=({bedroom:'her_room',study:'dad_room'})[id]||id;
    return plan.rooms.find(r => r.id === id) || plan.rooms[0];
  }

  function fpJump(roomId, useHer) {
    if (!plan) return;
    seated=null;
    const room = fpRoom(roomId);
    if (!room) return;
    const [rx, rz, rw, rh] = room.rect;
    const cx = rx + rw / 2, cz = rz + rh / 2;
    const margin = .46;
    const spots = plan.spots?.[room.id] || {};
    const preferred = spots.mid || spots.stand || room.labelPos || [cx,cz];
    const target = useHer && state?.her.inHouse ? herPos(now()) : preferred;
    const blockers = plan.furniture.filter(item => Array.isArray(item.r)&&item.t!=='rug').concat(plan.obstacles);
    let x = clamp(target[0],rx+margin,rx+rw-margin);
    let z = clamp(target[1],rz+margin,rz+rh-margin);
    let score = Infinity;
    for (const px of [x, rx+margin, cx, rx+rw-margin, rx+rw*0.25, rx+rw*0.75]) {
      for (const pz of [z, rz+margin, cz, rz+rh-margin, rz+rh*0.25, rz+rh*0.75]) {
        const sx = clamp(px,rx+margin,rx+rw-margin);
        const sz = clamp(pz,rz+margin,rz+rh-margin);
        if (blockers.some(({r:[fx,fz,fw,fd]}) =>
          sx > fx-.31 && sx < fx+fw+.31 && sz > fz-.31 && sz < fz+fd+.31)) continue;
        const distance = Math.hypot(sx-target[0],sz-target[1]);
        if (distance < score) { x = sx; z = sz; score = distance; }
      }
    }
    const eye = useHer && state?.her.asleep ? 0.78 : 1.52;
    const look = Math.hypot(cx-x,cz-z) >= 0.32 ? [cx,cz] : [rx+rw-margin,cz+0.12];

    stopWalk();
    if(!useHer&&!walker.at(x,z)){
      let best=Infinity;
      for(let i=rx+.25;i<rx+rw;i+=.12)for(let j=rz+.25;j<rz+rh;j+=.12){
        const delta=Math.hypot(i-target[0],j-target[1]);
        if(delta<best&&walker.at(i,j)){x=i;z=j;best=delta;}
      }
    }
    const views={
      kitchen:[17.38,10.15,14.85,10.82,-.25],
      balcony:[18.19,2.45,15.8,.91,-.24],
      her_room:[4.65,11.63,2.3,8.76,-.19],
      dad_room:[10.9,10.86,9.5,7.29,-.18],
      living:[7.65,5.08,10.45,2.45,-.18]
    };
    const view=!useHer&&views[room.id];
    if(view&&walker.at(view[0],view[1])){
      [x,z,look[0],look[1]]=view;
    }
    const safe=walker.viewpoint(x,z);
    if(!safe)return;
    fp.actorX=fp.actorZ=undefined;
    fp.pos.set(safe[0], eye, safe[1]);
    fp.eye = eye;
    fp.room = room.id;
    fp.her = !!useHer;
    fp.yaw = Math.atan2(-(look[0] - x), -(look[1] - z));
    fp.pitch = view?.[4]||0;
    const tag = document.querySelector('#fpbar .tag');
    if (tag) {
      tag.textContent = useHer
        ? '小鱼丸的视角'
        : '第一人称 · ' + (room.name || room.id);
    }
    updateFpButtons();
    applyCamera();
    if (fp.on) syncFpAvatar();
  }

  function fpGallery(key) {
    const cfg = GALLERY_VIEWS[key];
    if (!cfg) return;
    if (!fp.on) setFP(true);
    const point=walker.viewpoint(...cfg.pos);
    if(!point)return;
    fp.pos.set(point[0], 1.52, point[1]);
    fp.eye = 1.52;
    fp.room = 'gallery';
    fp.her = false;
    fp.yaw = Math.atan2(-(cfg.look[0] - point[0]), -(cfg.look[1] - point[1]));
    fp.pitch = 0;
    const tag = document.querySelector('#fpbar .tag');
    if (tag) tag.textContent = '走进房间 · 画廊·' + cfg.label;
    updateFpButtons();
    applyCamera();
    syncFpAvatar();
  }

  function updateGalleryBar() {
    const bar = document.getElementById('gallerybar');
    if (!bar) return;
    bar.classList.toggle('show', fp.on && fp.room === 'gallery');
  }

  function syncFpAvatar() {
    if (!fp.on) return;
    const hide = fp.her;
    liveCanvas.style.display = '';
    liveCanvas.style.opacity = hide ? '0' : '1';
    liveCanvas.style.visibility = hide ? 'hidden' : 'visible';
    if (herRing) herRing.visible = false;
    if (herGlow) herGlow.visible = false;
    if (herShadow) herShadow.visible = !hide;
    if (hide) {
      if (bubble) bubble.style.display = 'none';
    } else {
      // 其它房间视角：让她在场景里出现；被墙挡住时 placeLive2D 会自己隐藏
      placeLive2D();
      if (liveApp) liveApp.render();

    }
  }

  function updateFpButtons() {
    document.querySelectorAll('#fpbar [data-room]').forEach(b => {
      b.classList.toggle('on', b.dataset.room === fp.room && !fp.her);
    });
    const hb = document.querySelector('#fpbar [data-fp="her"]');
    if (hb) hb.classList.toggle('on', fp.her);
    updateGalleryBar();
  }

  function bindFpEnter() {
    const el = $('fp-enter');
    if (el) el.onclick = (e) => { e.preventDefault(); setFP(true); };
  }

  function setFP(on, roomId, useHer) {
    if (!plan) return;
    if (on === fp.on) {
      if (on && roomId) fpJump(roomId, useHer !== false);
      return;
    }
    seated=null;fp.on = on;stopWalk();
    enclosure.visible=on;
    camera.near=on?.035:.1;
    renderer.shadowMap.needsUpdate=true;
    if(on)bubble.style.display='none';
    canvas.dataset.enclosed=String(enclosure.visible);
    if (on) {
      // 记住进来之前的俯瞰机位，出去时原样还回去，不要硬跳到另一个角度
      fp.savedTarget = view.target.clone();
      fp.savedDist = view.dist;
      fp.savedAz = view.az;
      fp.savedEl = view.el;
      fp.oldFov = camera.fov;
      camera.fov = 58;
      camera.updateProjectionMatrix();
      const rid = roomId || (state && state.her && state.her.room) || 'living';
      fpJump(rid, useHer === true && !!state?.her?.inHouse);
      document.body.classList.add('fp');
      $('fpbar').style.display = 'flex';
      const vb = $('viewbtn');
      if (vb) { vb.textContent = '俯瞰视角'; vb.classList.add('on'); }
      const sub = $('subhint');
      if (sub) sub.textContent = 'WASD 移动 · Shift 加速 · E 拨火或坐下 · 拖动看四周';
      $('hint').innerHTML = '拖动看四周 · 滚轮调视野 · 点房间切换 · <a href="#" id="fp-exit2">F 返回俯瞰</a>';
      $('hint').style.bottom = '58px';
      const ex = $('fp-exit2');
      if (ex) ex.onclick = (e) => { e.preventDefault(); setFP(false); };
      syncFpAvatar();
      roomLabels.forEach(s => { s.visible = false; });
      canvas.style.cursor = 'grab';
    } else {
      document.body.classList.remove('fp');
      $('fpbar').style.display = 'none';
      const vb = $('viewbtn');
      if (vb) { vb.textContent = '走进房间'; vb.classList.remove('on'); }
      $('hint').innerHTML = '拖拽平移 · 滚轮缩放 · <a href="#" id="fp-enter">走进房间</a> · <a href="index.html">回到 2D 平面图</a>';
      $('hint').style.bottom = '';
      bindFpEnter();
      const sub = $('subhint');
      if (sub) sub.textContent = '拖拽平移 · 滚轮缩放 · 遮挡自动透明';
      // 先隐藏一帧，等相机/遮罩切回俯瞰后再显示，避免拿第一人称的旧遮罩画她
      // 仍然不用 display:none，只切 opacity/visibility，避免 WebGL 画布裁头
      liveCanvas.style.display = '';
      liveCanvas.style.opacity = '0';
      liveCanvas.style.visibility = 'hidden';
      if (herRing) herRing.visible = true;
      if (herShadow) herShadow.visible = true;
      if (herGlow) herGlow.visible = true;
      roomLabels.forEach(s=>{s.visible=!visiting;});

      camera.fov = fp.oldFov || 42;
      camera.updateProjectionMatrix();
      if (fp.savedTarget) {
        panGoal.copy(fp.savedTarget);
        panSmooth.copy(fp.savedTarget);
        view.target.copy(fp.savedTarget);
        view.dist = fp.savedDist;
        view.az = fp.savedAz;
        view.el = fp.savedEl;
      } else {
        panGoal.set(7.5*(plan?.expansion||1.26),0,5.1*(plan?.expansion||1.26));
        panSmooth.copy(panGoal);
        view.dist = overview();
      }
      applyCamera();
      liveCanvas.style.opacity = '0';
      requestAnimationFrame(() => {
        liveCanvas.style.display = '';
        liveCanvas.style.visibility = 'visible';
        liveCanvas.style.opacity = '1';
        placeLive2D();
        if (liveApp) {
          liveApp.renderer.resize(window.innerWidth, window.innerHeight);
          liveApp.render();
        }
      });
    }
  }

  function bindGalleryBar() {
    const bar = document.getElementById('gallerybar');
    if (!bar) return;
    bar.addEventListener('click', (e) => {
      const b = e.target.closest('button[data-gview]');
      if (!b) return;
      fpGallery(b.dataset.gview);
    });
  }

  function bindFpBar() {
    const bar = $('fpbar');
    if (!bar) return;
    bar.addEventListener('click', (e) => {
      const b = e.target.closest('button');
      if (!b) return;
      if (b.dataset.gview) { fpGallery(b.dataset.gview); return; }
      if (b.dataset.fp === 'exit') { setFP(false); return; }
      if (b.dataset.fp === 'her') {
        const rid = (state && state.her && state.her.room) || fp.room || 'her_room';
        fpJump(rid, true);
        return;
      }
      if (b.dataset.room) fpJump(b.dataset.room, false);
    });
  }

  let dragging = false;
  let lastX = 0, lastY = 0;
  let pinch = 0;
  let touchLast = null;
  const panGoal = view.target.clone();
  let follow=false;
  function tracking(value){
    follow=value;
    $('track').setAttribute('aria-pressed',String(value));
    $('track').textContent=value?'跟随中':'跟随';
  }
  $('track').onclick=()=>{
    if(!state?.her.inHouse){say('她暂时不在家');return;}
    tracking(!follow);
  };
  const panSmooth = view.target.clone();

  function screenToGround(cx, cy) {
    const rect = canvas.getBoundingClientRect();
    const ndc = new THREE.Vector2(
      ((cx - rect.left) / rect.width) * 2 - 1,
      -((cy - rect.top) / rect.height) * 2 + 1);
    const rc = new THREE.Raycaster();
    rc.setFromCamera(ndc, camera);
    const plane = new THREE.Plane(new THREE.Vector3(0, 1, 0), 0);
    const p = new THREE.Vector3();
    return rc.ray.intersectPlane(plane, p) ? p : null;
  }

  function onDown(e) {
    if (e.button !== 0||e.pointerId!==_pointer) return;
    dragging = true;
    lastX = e.clientX;
    lastY = e.clientY;
    canvas.style.cursor = 'grabbing';
    if(e.isTrusted)canvas.setPointerCapture(e.pointerId);
  }

  function onMove(e) {
    if (!dragging||!_dragged||_pointer!==e.pointerId) return;
    const dx = e.clientX - lastX;
    const dy = e.clientY - lastY;
    lastX = e.clientX;
    lastY = e.clientY;
    if (fp.on) {
      fp.yaw -= dx * 0.0032;
      fp.pitch = clamp(fp.pitch - dy * 0.0026, -1.15, 1.15);
      return;
    }
    if(follow&&_dragged)tracking(false);
    const h = canvas.clientHeight || window.innerHeight || 1;
    const wpp = (2 * view.dist * Math.tan(THREE.MathUtils.degToRad(camera.fov / 2))) / h;
    const right = new THREE.Vector3().setFromMatrixColumn(camera.matrixWorld, 0);
    right.y = 0;
    right.normalize();
    const fwd = new THREE.Vector3().subVectors(panGoal, camera.position);
    fwd.y = 0;
    fwd.normalize();
    panGoal.addScaledVector(right, -dx * wpp);
    panGoal.addScaledVector(fwd, dy * wpp);
    panGoal.x = clamp(panGoal.x, gardenBounds[0]*plan.expansion, (gardenBounds[0]+gardenBounds[2])*plan.expansion);
    panGoal.z = clamp(panGoal.z, gardenGate[2]*plan.expansion, 11.52*plan.expansion);
  }

  function onUp() {
    dragging = false;
    canvas.style.cursor = 'grab';
  }

  function onWheel(e) {
    cameraMove=null;
    e.preventDefault();
    if (fp.on) {
      camera.fov = clamp(camera.fov + e.deltaY * 0.03, 32, 78);
      camera.updateProjectionMatrix();
      return;
    }
    const before = screenToGround(e.clientX, e.clientY);
    view.dist = clamp(view.dist * Math.exp(e.deltaY * 0.0012), 6.5, 44*plan.expansion);
    view.target.copy(panSmooth);
    applyCamera();
    if (before) {
      const after = screenToGround(e.clientX, e.clientY);
      if (after) {
        panGoal.add(before.sub(after));
        panGoal.x = clamp(panGoal.x, gardenBounds[0]*plan.expansion, (gardenBounds[0]+gardenBounds[2])*plan.expansion);
        panGoal.z = clamp(panGoal.z, gardenGate[2]*plan.expansion, 11.52*plan.expansion);
        panSmooth.copy(panGoal);
      }
    }
  }

  // 双指缩放
  function onTouchMove(e) {
    if(fp.on)return; // Look uses pointer events; the other thumb can steer.
    if (e.touches.length === 2) {
      const d = Math.hypot(
        e.touches[0].clientX - e.touches[1].clientX,
        e.touches[0].clientY - e.touches[1].clientY);
      if(pinch)cameraMove=null;
      if (pinch) view.dist = clamp(view.dist * (pinch / d), 6.5, 44*plan.expansion);
      pinch = d;
      e.preventDefault();
    }
  }

  // ------------------------------------------------------------ 遮挡淡出
  let fadeTimer = 0;
  const tmpBox = new THREE.Box3();
  const tmpV = new THREE.Vector3();

  // ------------------------------------------------------------ 光照
  // Keyframes are cyclic, with a separate soft sky fill for overcast weather.
  const lighting=[
    [0,0x91b1ed,.42,1.05],[4.5,0x91b1ed,.42,1.05],[6,0xffad79,.98,.58],
    [8,0xffe4bd,1.47,.14],[12,0xfff1dd,1.62,.06],[16,0xffdda3,1.48,.2],
    [18,0xffb477,1.26,.66],[19,0xff995d,.83,.97],[20,0x90aff2,.46,1.08],
    [24,0x91b1ed,.42,1.05]
  ];
  const fillTint=new THREE.Color();
  function lightHour(t){
    const sceneLight=parent.document.documentElement.dataset;
    return HOUR_LOCK??({day:13,dawn:6.25,sunset:18.25,night:22}[sceneLight.manualLight]??hourOf(t));
  }
  function updateLight(t) {
    const h=lightHour(t);
    const air=parent.document.documentElement.dataset.air;
    const wet=air==='rain'||air==='snow',cloud=wet||air==='cloudy'||air==='cloud';
    const next=Math.max(1,lighting.findIndex(key=>key[0]>=h));
    const [from,color,power,lampsAtStart]=lighting[next-1];
    const [to,tint,endPower,lampsAtEnd]=lighting[next];
    const mix=THREE.MathUtils.smoothstep(h,from,to);
    const sunI=(power+(endPower-power)*mix)*(cloud?.46:1);
    let lampI=lampsAtStart+(lampsAtEnd-lampsAtStart)*mix;
    sun.color.setHex(color).lerp(fillTint.setHex(tint),mix);
    if(cloud)sun.color.lerp(fillTint.setHex(0xbfcfdf),.6);
    const sheAsleep = !!(state && state.her && state.her.asleep);
    if (sheAsleep || state?.env?.lamp===false) lampI = 0;
    else if(state?.env?.lamp)lampI=Math.max(.46,lampI);
    const ang = (h / 24) * Math.PI * 2;
    const altitude=Math.max(0,-Math.cos(ang));
    sun.position.set(8.4+Math.sin(ang)*15,5.2+altitude*9,5.71+Math.cos(ang)*10);

    const sunset=(h>=17&&h<20)||(h>=5&&h<7);
    const night=1-THREE.MathUtils.smoothstep(h,5,7)+THREE.MathUtils.smoothstep(h,17,20);
    indoorNight.value=night;
    hemi.intensity=.67-.26*night+(cloud?.17:0);
    hemi.color.setHex(0xc4e1fc).lerp(fillTint.setHex(0x89abe6),night);
    hemi.groundColor.setHex(0x89715e).lerp(fillTint.setHex(0x404860),night);
    amb.intensity=.045;
    scene.fog.color.setHex(sunset?0xffdbbd:0xc8dce5).lerp(fillTint.setHex(0x202e49),night);
    if(wet)scene.fog.color.lerp(fillTint.setHex(air==='snow'?0xcadbe5:0x728699),.42-.24*night);
    scene.fog.density=(wet?.022:.0085)+(h>=5&&h<8?.004:0);
    haze.uniforms.edge.value.copy(scene.fog.color);
    haze.uniforms.zenith.value.setHex(sunset?0x886eaa:0x4396df).lerp(fillTint.setHex(0x08132f),night);
    vapor.emissive.setHex(sunset?0xffad84:0x98b6d2).lerp(fillTint.setHex(0x182442),night);
    sun.intensity=sunI*1.48;
    moonFill.intensity=.045+.09*night;
    roomSpot.intensity=lampI*.84;
    const day = h >= 7 && h < 18;
    if(hands.length){hands[0].rotation.z=-hourOf(t)*Math.PI/6;hands[1].rotation.z=-hourOf(t)*Math.PI*2;}
    for(const shade of ceilingLights)shade.emissiveIntensity=lampI*1.15;
    for(const l of lamps)l.intensity=l.userData.off?0:lampI*1.65;
    for (const l of roomLights) {
      l.intensity=.14+lampI*(l.userData.zone==='laundry'?1.26:1.03);
      l.color.setHex(day?0xffeac9:l.userData.zone==='kitchen'?0xffe1bd:0xffc48b).convertSRGBToLinear();
    }
    keySpot.intensity=.14+lampI*.71;
    keySpot.color.setHex(0xffb870).convertSRGBToLinear();
    interior?.tick(t,day);
    if (SHADOW_TEST) {
      amb.intensity = 0;
      hemi.intensity = 0;
      sun.intensity = 0;
      keySpot.intensity = 3;
      roomSpot.intensity = 3;
      for (const l of roomLights) l.intensity = 0;
      if(hands.length){hands[0].rotation.z=-h*Math.PI/6;hands[1].rotation.z=-h*Math.PI*2;}
    for(const shade of ceilingLights)shade.emissiveIntensity=lampI*1.15;
    for (const l of lamps) l.intensity = 0;
    }
    if (day !== lastWindowDay) {
      lastWindowDay = day;
      renderer.shadowMap.needsUpdate = true;
      for (const w of windowMats) {
        w.mat.map = day ? w.day : w.night;
        w.mat.needsUpdate = true;
      }
      for (const c of cityMats) {
        c.mat.map = day ? c.day : c.night;
        c.mat.needsUpdate = true;
      }
    }
    if (scene.background && scene.background.setHex) {
      scene.background.setHex(h >= 20 || h < 6 ? 0x243a65 : 0xafe6ff);
    }
  }

  // ------------------------------------------------------------ 数据 / 面板
  function modeName(h) {
    if (h < 5) return '深夜';
    if (h < 7) return '清晨';
    if (h < 11) return '上午';
    if (h < 14) return '中午';
    if (h < 17) return '下午';
    if (h < 20) return '傍晚';
    return '夜里';
  }

  function updateHud() {
    if (!state) return;
    const [px,pz]=herPos(now());
    const current=state.her.end && plan.rooms.find(({rect:[x,z,w,d]})=>px>=x&&px<x+w&&pz>=z&&pz<z+d);
    $('where').textContent = inGarden(px,pz,plan.expansion)?'花园':current?.name || state.her.room_name || '——';
    $('activity').textContent = trip?.arrived?({swing:'在荡秋千',water:'在照料花圃',tree:'在树下看花'})[trip.id]:state.her.activity || '——';
    const switcher=document.querySelector('[data-act=lamp]');
    switcher.classList.toggle('on',!!state.env.lamp);
    switcher.setAttribute('aria-pressed',String(!!state.env.lamp));
    $('emotion').textContent = state.mood.emotion || '平静';
    if ($('fridge')) {
      const n = Number(state.mood && state.mood.fridge || 0);
      $('fridge').textContent = n > 0 ? `${n} 份` : '空';
    }
    const d = new Date(now() * 1000);
    $('clock').textContent = `${String(d.getHours()).padStart(2, '0')}:${String(d.getMinutes()).padStart(2, '0')}`;
    $('mode').textContent = modeName(hourOf(now()));
  }


  // ---------------- 2026-11-12 房间动作 / 点哪去哪 / 电视 / 画质
  async function postHouse(path, body) {
    try {
      const r = await fetch(path, { method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(body || {}) });
      return await r.json();
    } catch (e) { return { ok: false }; }
  }

  const recentRemarks=[];
  function quip(...lines){
    const available=lines.filter(line=>!recentRemarks.includes(line));
    const pool=available.length?available:lines.filter(line=>line!==recentRemarks.at(-1));
    const line=pool[Math.floor(Math.random()*pool.length)];
    if(!line)return '';
    recentRemarks.push(line);if(recentRemarks.length>6)recentRemarks.shift();
    return line;
  }
  function say(text, ms) {
    if(!text)return;
    const el = document.getElementById('bubble');
    if (!el) return;
    const system=!state?.her.inHouse||state.her.asleep||/走不过去|点一下房间|这里走不/.test(text);
    el.classList.toggle('notice',system);
    el.textContent=system?(!state?.her.inHouse?'小鱼丸外出了':state.her.asleep?'小鱼丸在休息':'这里没有落脚的地方'):text;
    el.style.display = 'block';
    if (!system && text && text !== '…') parent.tideSpeakLine?.(text);
    if (houseSayTimer) clearTimeout(houseSayTimer);
    houseSayTimer = setTimeout(() => { el.style.display = 'none'; }, ms || 3200);
  }
  let houseSayTimer = null;

  const interactive=[],running=new Set(),occluders=[],doorItems=[];
  const remarks={
    fridge:['等下，你帮我看看布丁还在不在。','看一眼就好哦，别把冷气都放跑啦。','你也饿啦？我就知道不止我一个。'],
    bed:['喂，我刚铺好的！','行吧…匀你半边。','别掀嘛，里面好暖和的。'],
    sofa:['那只粉的归我，你抱旁边那个。','好软吧？我挑的。','这个往背后一塞，能窝一下午。'],
    tv:['往那边挪挪，给我留点儿位置。','看什么呀？先说好，不许剧透。','零食呢？你不会又藏起来了吧。'],
    desk:['我坐你旁边看一小会儿，就一会儿。','怎么一开电脑就忘了我呀。','给你五分钟，等会儿陪我玩。'],
    coffee:['那杯是我的…算了，分你一口。','先吹一下，有点烫。','嗯？你要偷喝呀。'],
    table:['我也要喝，给我留一口。','闻起来香香的。','杯子放这儿就好。'],
    shelf:['别把我的书签抖掉哦。','这一页我看了三遍，还没看懂。','你念，我听。'],
    chair:['这边，坐我旁边。','你坐呀，我又没占着。'],
    plant:['轻点儿，刚长的嫩叶诶。','你怎么连它都要戳两下呀。'],
    stove:['让我先闻一下嘛。','嘘，别告诉别人我想偷吃。'],
    vanity:['等下，我先把刘海别起来。','给我留条干毛巾呀。'],
    sink:['你洗碗？那我负责在旁边夸你。','说好了啊，我擦你洗。'],
    tub:['我去拿条毛巾。','看好水呀，别光看我。'],
    cabinet:['最上面那层不许偷翻。','怎么啦，找什么呢？'],
    counter:['我记得勺子就在这儿呀。','你找，我可没藏。'],
    lamp:['这个光拍照好看诶。','别晃我眼睛呀。'],
    door:['门开啦，进来坐会儿吧~','小心夹到手哦，我帮你扶着门。']
  };
  let lastComment=0;
  function bindObject(g,kind){
    const item={g,kind,value:0,on:false,start:0,end:0,autoOpen:false};
    g.traverse(node=>{if(node.isMesh){node.userData.item=item;interactive.push(node);}});
    return item;
  }
  const invites={
    coffee:['一起喝茶',8.58,3.04,'tea','我这杯有点烫，先拿你的暖暖手。','你喝一口试试，我这回只放了半勺糖。','杯子上那只歪歪扭扭的鱼是我画的。像吧？'],
    table:['一起吃点心',10.57,7.55,'snack','一人一半。哎，掰歪了……大的给你。','你先挑，草莓那个……算了算了，你挑嘛。'],
    sofa:['一起窝沙发',8.65,3.25,'rest','往那边挪一丢丢……嗯，刚好。','我都坐过来了，你还抱着那个靠垫呀？'],
    tv:['一起看会儿',8.65,3.25,'read','今天你挑。我保证这次不偷偷搜结局。','等下等下，片头这首我会唱！'],
    desk:['陪我坐会儿',4.35,8.81,'read','你忙你的，我就在这儿趴会儿。','你一认真起来，眉毛就会这样……嘿嘿。'],
    bed:['一起歇会儿',4.1,8.83,'rest','就眯五分钟……你可别也睡过去啦。','唔，给你留了半边枕头。'],
    shelf:['一起挑本书',10.22,9.75,'read','这本！我上次看到一半，书签掉哪儿去了……','你念一页，我念一页。旁白也归你，嘿嘿。'],
    fridge:['一起找零食',15.1,8.4,'snack','啊，布丁在牛奶后面！我还以为被你吃了。','最后一盒酸奶，分你两口。大口也行啦。'],
    stove:['一起尝尝味道',15.1,8.4,'snack','先吹一下，刚才我就烫到舌头了。','有点淡嘛？那我再加一小撮盐。'],
    vanity:['一起照镜子',2.98,1.48,'mirror','别动，你头发这边翘起来了……噗，我也是。','你凑这么近干嘛呀，我都看不见自己了。']
  };
  const inviteButton=$('invite');
  let invitation=null,inviteTimer;
  function hideInvite(){
    clearTimeout(inviteTimer);inviteButton.hidden=true;inviteButton.onclick=null;
  }
  function offerInvite(item){
    hideInvite();
    const choice=invites[item.kind];
    if(!choice||!item.on||!state?.her.inHouse||state.her.asleep||fp.on||visiting||!$('chores').hidden)return;
    const [label,x,z,action,...lines]=choice;
    inviteButton.textContent=label;inviteButton.hidden=false;
    inviteButton.onclick=async()=>{
      hideInvite();
      if(!state?.her.inHouse||state.her.asleep||fp.on)return;
      holdRoutine();parent.tideTone?.('tap');
      const balcony=item.kind==='coffee'&&item.g.position.x>12;
      if(await walkTo((balcony?14.74:x)*plan.expansion/1.12,(balcony?2.1:z)*plan.expansion/1.12)){
        invitation={action,lines,end:state.her.end,item};
      }
    };
    inviteTimer=setTimeout(hideInvite,6500);
  }
  function interact(item,arrival=false){
    const {kind,g}=item,t=performance.now()/1000;
    if(t-item.start<.18)return;
    const duration={sofa:1.9,bed:1.62,plant:1.75,chair:1.15,coffee:6,table:6,sink:5,vanity:5,fridge:8,stove:3.2,cabinet:4,shelf:4,counter:4}[kind];
    item.start=t;item.end=duration?t+duration:Infinity;
    item.on=['sofa','plant','bed','chair'].includes(kind)||!item.on;
    running.add(item);parent.tideTone?.('tap');holdRoutine();
    if(arrival)return;
    offerInvite(item);
    canvas.dataset.touched=kind;
    if(!item.on||!state?.her.inHouse||state.her.asleep||!remarks[kind]||t-lastComment<3.4)return;
    const [x,z]=herPos(now());
    if(Math.hypot(x-g.position.x,z-g.position.z)>4.35)return;
    if(Math.random()<.22){roomPet.react('greet');return;}
    lastComment=t;say(quip(...remarks[kind]));
    roomPet.react(kind==='bed'||kind==='sofa'?'pet':'greet');
  }
  function animateObjects(t,dt){
    // Auto-open doors when player (FP) or Xiaoyuwan walks near them, and softly close behind
    const [hx,hz]=state?.her?.inHouse?herPos(now()):[999,999];
    for(const d of doorItems){
      const c=d.g.userData.doorCenter;
      if(!c)continue;
      const nearFp=fp.on&&Math.hypot(fp.pos.x-c.x,fp.pos.z-c.z)<1.55;
      const nearHer=Math.hypot(hx-c.x,hz-c.z)<1.35;
      if((nearFp||nearHer)&&!d.on){
        d.on=true;d.autoOpen=true;d.start=t;d.end=Infinity;running.add(d);
      }else if(!nearFp&&!nearHer&&d.autoOpen&&d.on&&t-d.start>1.8){
        d.on=false;d.autoOpen=false;running.add(d);
      }
    }
    for(const o of running){
      if(t>o.end)o.on=false;
      const target=+o.on;
      const rate=o.kind==='tub'?.72:o.kind==='door'?5.8:11;
      o.value+=(target-o.value)*(reducedMotion.matches?1:1-Math.exp(-rate*dt));
      if(Math.abs(target-o.value)<.002)o.value=target;
      o.g.userData.fx(o.value,reducedMotion.matches?.14:Math.max(0,t-o.start));
      if(o.value===target&&(!o.on||!Number.isFinite(o.end)))running.delete(o);
      if(!running.has(o))renderer.shadowMap.needsUpdate=true;
    }
  }
  function touchAt(ray){
    const hit=ray.intersectObjects(interactive,false)[0];
    if(!hit)return false;
    if(fp.on){
      const obstruction=ray.intersectObjects(occluders.concat(enclosure.children),false)[0];
      if(obstruction&&obstruction.distance+.045<hit.distance)return false;
    }
    const {item,special}=hit.object.userData;
    if(item)interact(item);
    if(special==='curtain')$('curtains').click();
    if(special==='laundry'){if(!fp.on)utility(true);doChore(hit.point.x>15.98?'tend':'wash');}
    return true;
  }
  const ACT_TEXT = {
    pet: '摸头', feed: '喂饭', water: '倒水', play: '陪玩', wake: '叫醒',
  };

  $('location-pin').onclick=()=>{
    if(state?.her.asleep){say('她睡着了');return;}
    if(trip?.arrived&&visiting){useGarden(trip.id);return;}
    roomPet.react('greet');parent.tideTone?.('tap');say(state.mood.energy<.23?quip('唔…再陪我待一会儿','借我靠一下嘛'):quip('嗯？','干嘛一直戳我呀','在呢在呢 (˶˃ ᵕ ˂˶)','哎，我刚也在看你。'));
  };
  document.querySelectorAll('#actbar [data-act]').forEach((btn) => {
    btn.addEventListener('click', async () => {
      const act = btn.dataset.act;
      parent.tideTone?.('tap');
      if(!matchMedia('(prefers-reduced-motion: reduce)').matches)btn.animate([{transform:'scale(.9)'},{transform:'scale(1.04)'},{transform:'none'}],{duration:240});
      if (act === 'lamp') {
        const cur = state && state.env ? state.env.lamp : true;
        const d = await postHouse('/api/house/action', { type: cur ? 'lamp_off' : 'lamp_on' });
        btn.classList.toggle('on', !cur);
        btn.setAttribute('aria-pressed',String(!cur));
        if(state?.her.inHouse&&!state.her.asleep&&Math.random()<.28)
          say(cur?quip('不许趁黑挠我痒痒。','欸，等我眼睛适应一下…'):quip('唔，好亮。','你看我头发是不是又翘了。'));
        if (d && d.house) { state = d.house; updateHud(); }
        return;
      }
      const d = await postHouse('/api/house/action', { type: act });
      if(d?.ok){roomPet.react(act);parent.Tide?.rememberDay(act==='water'?'sip':act);}
      if (d && d.msg) say(d.msg);
      if (d && d.house) { state = d.house; updateHud(); }
    });
  });

  // 点地面 = 让她走过去
  // Ground contact stays attached to the destination during a camera move.
  const destination=new THREE.Mesh(new THREE.RingGeometry(.19,.215,48),
    new THREE.MeshBasicMaterial({color:0xffe2a9,transparent:true,depthWrite:false}));
  destination.rotation.x=-Math.PI/2;
  destination.visible=false;
  scene.add(destination);
  let moveRequest=0,markedAt=0;
  const _ground = new THREE.Plane(new THREE.Vector3(0, 1, 0), 0);
  const _hit = new THREE.Vector3();
  const _ray = new THREE.Raycaster();
  let _downX=0,_downY=0,_pointer=null,_dragged=false,_slop=5;
  const moved=e=>Math.hypot(e.clientX-_downX,e.clientY-_downY)>_slop;
  canvas.addEventListener('pointerdown',e=>{
    if(e.button!==0)return;
    if(_pointer!==null){_pointer=null;_dragged=true;onUp();return;}
    _pointer=e.pointerId;_downX=e.clientX;_downY=e.clientY;_dragged=false;
    _slop=e.pointerType==='touch'?10:5;
  });
  canvas.addEventListener('pointermove',e=>{
    if(_pointer===e.pointerId&&!_dragged&&moved(e)){
      _dragged=true;
      // Consume the dead zone instead of applying it as a first-frame jump.
      const ratio=_slop/Math.hypot(e.clientX-_downX,e.clientY-_downY);
      lastX=_downX+(e.clientX-_downX)*ratio;
      lastY=_downY+(e.clientY-_downY)*ratio;
    }
  });
  for(const type of ['pointercancel','lostpointercapture'])canvas.addEventListener(type,e=>{
    if(_pointer===e.pointerId){_pointer=null;_dragged=true;onUp();}
  });
  canvas.addEventListener('pointerup',async e=>{
    if(e.pointerId!==_pointer)return;
    _pointer=null;
    if(e.button!==0||_dragged||moved(e))return;
    const rect = canvas.getBoundingClientRect();
    const nx = ((e.clientX - rect.left) / rect.width) * 2 - 1;
    const ny = -((e.clientY - rect.top) / rect.height) * 2 + 1;
    _ray.setFromCamera({ x: nx, y: ny }, camera);
    if(!fp.on&&!visiting){
      const label=_ray.intersectObjects(roomLabels,false).find(hit=>hit.object.visible);
      if(label){inspectRoom(label.object.userData.room);parent.tideTone?.('tap');return;}
    }
    const yardHit=_ray.intersectObjects(yardTargets,false)[0];
    if(yardHit&&(!fp.on||(inGarden(fp.pos.x,fp.pos.z,plan.expansion)&&yardHit.distance<3.4))){
      const cover=_ray.intersectObjects(occluders.concat(interactive),false)[0];
      if(!cover||cover.distance>=yardHit.distance-.04){
        useYard(yardHit.object.userData.yard);return;
      }
    }
    if(!visiting&&touchAt(_ray))return;
    if(fp.on)return;
    const spot=garden?.pick(_ray);
    if(spot&&visiting){useGarden(spot);return;}
    if (!_ray.ray.intersectPlane(_ground, _hit)) return;
    if(spot&&_hit.z<0){useGarden(spot);return;}
    const request=++moveRequest;
    markedAt=performance.now();
    destination.position.set(_hit.x,bridgeHeight(_hit.x,_hit.z)+.046,_hit.z);
    destination.visible=true;
    const d = await postHouse('/api/house/move', { x: _hit.x, z: _hit.z, note: '你点到哪，我走到哪' });
    if(request!==moveRequest)return;
    if (d?.house) {
      trip=null;state=d.house;updateHud();parent.tideTone?.('tap');
    }else{
      destination.visible=false;
      say(d?.msg||'刚才没走过去，再点一次试试。');
    }
  });

  // 电视：把浏览器标签页投到房间
  const tvBtn = document.getElementById('tvbtn');
  const tvModal = document.getElementById('tvmodal');
  const tvVideo = document.getElementById('tvvideo');
  let tvStream = null;
  if (tvBtn) {
    tvBtn.addEventListener('click', async () => {
      if (tvStream) { tvModal.classList.add('show'); return; }
      try {
        tvStream = await navigator.mediaDevices.getDisplayMedia({ video: true, audio: false });
        tvVideo.srcObject = tvStream;
        tvModal.classList.add('show');
        tvBtn.classList.add('on');
        tvStream.getVideoTracks()[0].addEventListener('ended', () => {
          tvStream = null; tvVideo.srcObject = null; tvModal.classList.remove('show'); tvBtn.classList.remove('on');
          if (tvAutoTimer) { clearInterval(tvAutoTimer); tvAutoTimer = null; }
        });
        postHouse('/api/house/action', { type: 'tv_on' });
        say('一起看');
        if (tvAutoTimer) clearInterval(tvAutoTimer);
        tvAutoTimer = setInterval(() => lookAtTV(false), 45000);
      } catch (e) { say('没有选屏幕'); }
    });
  }
  const tvLook = document.getElementById('tvlook');
  const tvCanvas = document.createElement('canvas');
  async function lookAtTV(manual) {
    if (!tvStream || !tvVideo.videoWidth) { if (manual) say('电视还没画面'); return; }
    try {
      tvCanvas.width = Math.min(960, tvVideo.videoWidth);
      tvCanvas.height = Math.round(tvCanvas.width * tvVideo.videoHeight / tvVideo.videoWidth);
      tvCanvas.getContext('2d').drawImage(tvVideo, 0, 0, tvCanvas.width, tvCanvas.height);
      const blob = await new Promise((res) => tvCanvas.toBlob(res, 'image/jpeg', 0.72));
      if (!blob) return;
      const r = await fetch('/api/house/tvframe', { method: 'POST', body: blob,
        headers: { 'Content-Type': 'image/jpeg' } });
      const d = await r.json();
      if (d && d.desc) { say(d.desc.slice(0, 80), 6000); if (d.house) state = d.house; }
      else if (manual) say('这次没看清');
    } catch (e) { if (manual) say('看一眼失败'); }
  }
  let tvAutoTimer = null;
  if (tvLook) tvLook.addEventListener('click', () => lookAtTV(true));
  const tvClose = document.getElementById('tvclose');
  if (tvClose) {
    tvClose.addEventListener('click', () => {
      if (tvStream) tvStream.getTracks().forEach((t) => t.stop());
      tvStream = null; tvVideo.srcObject = null;
      tvModal.classList.remove('show'); tvBtn.classList.remove('on');
      if (tvAutoTimer) { clearInterval(tvAutoTimer); tvAutoTimer = null; }
      postHouse('/api/house/action', { type: 'tv_off' });
    });
  }

  // 画质三档
  const qBtn = document.getElementById('qbtn');
  const QLEVELS = [
    { name: '低', dpr: 0.8, ssao: false, bloom: false },
    { name: '中', dpr: 1.15, ssao: false, bloom: false },
    { name: '高', dpr: 1.5, ssao: true, bloom: true },
  ];
  let qIdx = qs.get('quality') === 'low' ? 0 : qs.get('post') === '1' ? 2 : 1;
  function applyQLevel() {
    const q = QLEVELS[qIdx];
    QUALITY.dprCap = Math.min(q.dpr,window.devicePixelRatio || 1);
    QUALITY.dpr = QUALITY.dprCap;
    QUALITY.ssao = q.ssao;
    QUALITY.bloom = q.bloom;
    if(q.ssao&&!composer&&garden)initPostprocessing();
    applyQuality();
    if(qBtn)qBtn.title='高画质启用环境光遮蔽和柔光';
    if (qBtn) qBtn.textContent = '画质：' + q.name;
  }
  if (qBtn) qBtn.addEventListener('click', () => { qIdx = (qIdx + 1) % QLEVELS.length; applyQLevel(); });
  applyQLevel();

  // Only roam while this view is open, awake and undisturbed. The move
  // endpoint starts at the current interpolated position even on interruption.
  let restUntil=performance.now()+72000,previousStop='';
  function holdRoutine(){restUntil=performance.now()+120000;}
  for(const ev of ['pointerdown','keydown','wheel','visibilitychange'])
    document.addEventListener(ev,holdRoutine,{passive:true});
  async function routine(){
    const h=state?.her,m=state?.mood;
    if(!garden||!interior||!h?.inHouse||h.asleep||document.hidden||fp.on||chore||performance.now()<restUntil||now()<h.end)return;
    const hr=hourOf(now()),tired=m.energy<.26||m.cramps>.53||hr>=22||hr<6;
    const stops={laundry:[13.05,3.75],rest:[3.61,7.85],living:[7.63,2.75],books:[9.43,7.62],meal:[13.1,6.7],balcony:[13.15,2.55]};
    const list=tired?['rest','living']:m.hunger>.62||m.thirst>.68?['meal','living']:
      /难过|委屈|低落|焦虑/.test(m.emotion)?['balcony','rest','books']:
      hr<10?['meal','water','balcony','laundry']:hr<19?['swing','books','tree','living','balcony']:['living','books','rest'];
    if(!tired&&(interior.stage()===2||interior.stage()===4)){
      await doChore('wash');return;
    }
    const options=list.filter(k=>k!==previousStop&&Math.hypot(...(garden.spots[k]?.at||stops[k].map(v=>v*plan.expansion)).map((v,i)=>v-h.pos[i]))>.8);
    restUntil=performance.now()+85000+Math.random()*85000;
    if(!options.length)return;
    const key=options[Math.floor(Math.random()*options.length)];
    const spot=garden.spots[key];
    if(await walkTo(...(spot?.at||stops[key].map(v=>v*plan.expansion)),spot?key:null)){
      previousStop=key;
      if(trip)trip.auto=true;
    }
  }
  async function poll() {
    try {
      const r = await fetch('/api/house', { cache: 'no-store' });
      const data = await r.json();
      state = data;
      if(!state.her.inHouse&&follow)tracking(false);
      skew = data.now - Date.now() / 1000;
      await routine();
      updateHud();
      applyExpression();
    } catch (e) { /* keep last */ }
  }

  // ------------------------------------------------------------ resize / 主循环
  function resize() {
    const w = window.innerWidth, h = window.innerHeight;
    renderer.setSize(w, h, false);
    camera.aspect = w / h;
    camera.updateProjectionMatrix();
    resizePost();
    if (liveApp) liveApp.renderer.resize(w, h);
  }

  let last = performance.now();
  let hudTimer = 0;
  let lastShadowHour = -1;
  let qTime = 0;
  let qFrames = 0;
  let goodWin = 0;
  let maskKey = '';

  function adaptQuality(dt) {
    qTime += dt;
    qFrames++;
    if (qTime < 1.5) return;
    const fps = qFrames / qTime;
    qTime = 0;
    qFrames = 0;
    if (fps < 48 && QUALITY.dpr > 0.9) {
      QUALITY.dpr = Math.max(0.9, QUALITY.dpr - 0.15);
      applyQuality();
    } else if (fps < 36 && QUALITY.ssao) {
      QUALITY.ssao = false;
      applyQuality();
    } else if (fps < 30 && QUALITY.bloom) {
      QUALITY.bloom = false;
      applyQuality();
    }
    // 2026-11-05：降下去要能升回来。以前只会往下调，一次卡顿之后永远糊在 0.9。
    if (fps > 55) { goodWin++; } else { goodWin = 0; }
    if (goodWin >= 4 && QUALITY.dpr < QUALITY.dprCap - 0.01) {
      QUALITY.dpr = Math.min(QUALITY.dprCap, QUALITY.dpr + 0.1);
      applyQuality();
      goodWin = 0;
    }
  }

  const roomBenchmark=(()=>{try{return !!parent.__desktopSmoke;}catch{return false;}})();
  let prevRender=0;
  let lastActive=performance.now();
  for(const name of ['pointerdown','pointermove','wheel','keydown','visibilitychange'])document.addEventListener(name,()=>{lastActive=performance.now();},{passive:true});
  function frame(ts) {
    if(document.hidden || (ts-lastActive>12000 && !visiting && !running.size && !fp.on && !cameraMove && !(state?.her.end>now()) && ts-last<32)){
      requestAnimationFrame(frame);return;
    }
    const frameTime = Math.min(.2, (ts-last)/1000);
    const dt = Math.min(0.05, frameTime);
    last = ts;
    const damp = 1 - Math.pow(0.0004, Math.min(.16,dt*1.55));
    if(state?.her.inHouse){
      const [x,z]=herPos(now());
      if(follow&&!fp.on)panGoal.set(x,0,z);
      if(fp.on&&fp.her&&(fp.actorX!==x||fp.actorZ!==z)){
        const point=walker.viewpoint(x,z);
        if(point){fp.pos.x=point[0];fp.pos.z=point[1];}
        fp.actorX=x;fp.actorZ=z;
      }
    }
    if(cameraMove&&!fp.on){
      const step=reducedMotion.matches?1:damp;
      for(const k of ['dist','az','el'])view[k]+=(cameraMove[k]-view[k])*step;
      if(Math.abs(view.dist-cameraMove.dist)+Math.abs(view.az-cameraMove.az)+Math.abs(view.el-cameraMove.el)<.001)cameraMove=null;
    }
    panSmooth.lerp(panGoal, damp);
    view.target.copy(panSmooth);
    walkFrame(frameTime);
    applyCamera();
    // 2026-11-05：去掉每帧手动的 scene.updateMatrixWorld()——renderer.render() 内部会做一遍，
    // 手动再跑一次等于整个场景图每帧遍历两趟。camera 手动更新保留（下面 project3/raycast 要用）。
    camera.updateMatrixWorld();
    if(destination.visible){
      const age=Math.max(0,(ts-markedAt)/770);
      destination.visible=age<1;
      destination.scale.setScalar(.78+.75*(1-(1-age)**3));
      destination.material.opacity=.93*(1-age*age);
    }
    garden?.updateVisibility(camera);
    const labels=!fp.on&&!visiting&&!inspecting&&$('chores').hidden&&view.dist>18;
    for(const label of roomLabels)label.visible=labels;

    const hNow = lightHour(now());
    updateLight(now());
    // 阴影只在太阳真的转过一段时才重画：0.01h ≈ 36 秒的太阳移动，肉眼完全看不出。
    // 以前是每 5 秒无条件重画 4 张阴影图（2048²+1024²+512²+512²），等于每 5 秒一次 GPU 尖峰。
    if (renderer.shadowMap.enabled &&
        (lastShadowHour < 0 || Math.abs(hNow - lastShadowHour) > 0.01)) {
      renderer.shadowMap.needsUpdate = true;
      lastShadowHour = hNow;
    }
    animateObjects(ts/1000,dt);plumbing.tick(ts/1000);
    if(garden)updateGarden(ts,HOUR_LOCK??hNow);
    placeLive2D();
    roof.visible=fp.on||visiting;
    enclosure.visible=roof.visible;
    dome.position.copy(camera.position);
    clouds.position.copy(camera.position);clouds.position.y=0;
    if(!reducedMotion.matches)clouds.rotation.y+=dt*.002;
    const post=!!composer&&(QUALITY.ssao||QUALITY.bloom);
    renderer.outputEncoding=post?THREE.LinearEncoding:THREE.sRGBEncoding;
    if(roomBenchmark){
      renderer.info.autoReset=false;
      renderer.info.reset();
    }
    if(post)composer.render();else renderer.render(scene,camera);
    if (liveApp) liveApp.render();
    if(roomBenchmark){
      const stats=parent.__desktopSmoke;
      const key=fp.on?'inside':visiting?'garden':inspecting?'detail':'overview';
      const counters=(stats.render??={})[key]??={frames:0,calls:0,triangles:0,ms:[]};
      counters.frames++;
      if(renderer.info.render.calls>3)counters.calls=renderer.info.render.calls;
      if(renderer.info.render.calls>3)counters.triangles=renderer.info.render.triangles;
      if(counters.ms.length<100)counters.ms.push(Math.round(ts-prevRender));
      prevRender=ts;
    }
    if(ts-lastActive<12000 || visiting || running.size || fp.on || cameraMove || state?.her.end>now())adaptQuality(frameTime);
    hudTimer += dt;
    if (hudTimer > 0.5) {
      hudTimer = 0;
      updateHud();
    }
    requestAnimationFrame(frame);
  }

  // ------------------------------------------------------------ init
  async function init() {
    renderer.shadowMap.enabled = false;
    plan = await planRequest;
    walker=roomWalker(plan);
    buildFloors();
    const staticStart=scene.children.length;
    buildWalls();buildCeilings();buildRoof();
    for(const mesh of occluderMeshes)if(mesh.isMesh)occluders.push(mesh);
    buildWindows();
    buildDoors();
    // Consolidate the inert trim only. Never merge wall ray targets, doors with
    // glass or the animated curtains and their tracked handles.
    const trim=new THREE.Group();
    for(const m of scene.children.slice(staticStart)){
      if(m.isMesh&&!m.children.length&&!m.userData.fader&&!m.userData.special&&m.material?.isMeshStandardMaterial&&!m.material.transparent&&!m.material.map)trim.add(m);
    }
    packRigid(trim);scene.add(trim);
    buildRoomLabels();

    const living = plan.rooms.find(room => room.id === 'living');
    if (living) {
      const [x,z,w] = living.rect;
      addGalleryFrame(x+w*0.67, 1.62, z+0.066, 0.86, 0.86, 0, '../../../her-temp.webp');
    }
    for (const button of document.querySelectorAll('#fpbar [data-room]')) {
      const room = plan.rooms.find(item => item.id === button.dataset.room);
      button.hidden = !room;
      if (room) button.textContent = room.name;
    }
    if (plan.rooms.some(room => room.id === 'gallery')) void buildGallery();
    resize();
    applyCamera();

    if ((QUALITY.ssao || QUALITY.bloom) && !composer) initPostprocessing();
    applyQuality();
    renderer.shadowMap.needsUpdate = true;

    window.addEventListener('resize', resize);
    canvas.addEventListener('pointerdown', onDown);
    canvas.addEventListener('pointermove', onMove);
    canvas.addEventListener('pointerup', onUp);
    canvas.addEventListener('pointercancel', onUp);
    canvas.style.cursor = 'grab';
    canvas.addEventListener('dblclick', () => {
      if (fp.on) { fp.pitch = 0; return; }
      if(inspecting){inspectRoom(null);return;}
      if(visiting){visitGarden(true);return;}
      if(!$('chores').hidden){utility(false);return;}
      panGoal.set(7.5*(plan?.expansion||1.26),0,5.1*(plan?.expansion||1.26));
      panSmooth.copy(panGoal);
      view.dist = overview();
    });
    canvas.addEventListener('wheel', onWheel, { passive: false });
    canvas.addEventListener('touchmove', onTouchMove, { passive: false });
    canvas.addEventListener('touchend', () => { pinch = 0; touchLast = null; });

    bindFpEnter();
    bindFpBar();
    bindGalleryBar();
    const vb = $('viewbtn');
    if (vb) vb.onclick = () => setFP(!fp.on);
    window.addEventListener('keydown', (e) => {
      if(e.repeat||e.ctrlKey||e.altKey||e.metaKey||e.isComposing)return;
      if (e.key === 'f' || e.key === 'F') {
        e.preventDefault();
        setFP(!fp.on);
      } else if (e.key === 'Escape' && fp.on) {
        setFP(false);
      }
    });

    void poll();
    setInterval(poll, 2000);
    setInterval(() => { $('clock').textContent = new Date(now() * 1000).toLocaleTimeString('zh-CN', { hour: '2-digit', minute: '2-digit' }); }, 1000);

    // The room clips follow floor coordinates independently of the chat model.
    if (qs.get('fp') === '1' || qs.get('view') === 'first') {
      const rid = qs.get('room') || null;
      setFP(true, rid, !rid);
    }
    if (qs.get('autox') === '1') {
      // 调试用：进第一人称 2.5 秒后自动退回俯瞰，方便截图检查
      setTimeout(() => { if (fp.on) setFP(false); }, 2500);
    }
    // Navigation uses the full collision plan from the first frame.
    performance.mark('house-shell');
    frame(await nextFrame());
    $('loading').classList.add('hide');
    performance.mark('house-interactive');
    await nextFrame();
    ensureInterior();
    await nextFrame();
    garden=makeGarden(scene,THREE,plan.expansion,quip,{grain,timber,stoneTop,ripples,pbr});setupGarden();
    if(qs.has('garden'))visitGarden(true);
    await nextFrame();
    buildFurniture();
    buildBedsideLamps();
    loadFurnitureModels();
    Promise.allSettled(Object.values(gltfPromiseCache))
      .then(()=>mountTail).then(nextFrame).then(()=>performance.mark('house-models'));
    await nextFrame();
    buildDetails();
    await nextFrame();
    buildFineDetails();
    for(const kind of ['bath-details','room-details','kitchen-details']){
      await nextFrame();
      const decor=new THREE.Group();finishFurniture(decor,kind,0,0,{plan,spans:solidSpans});scene.add(decor);
    }
    scene.traverse(({material:m,geometry:g})=>{
      if(!m?.isMeshStandardMaterial||!g.attributes.uv||m.normalMap)return;
      const surface=m.map===plaster?'plaster':
        [timber,WOOD_TEX,WOOD_DARK_TEX].includes(m.map)?'wood':null;
      if(surface){
        Object.assign(m,pbr(surface),{bumpMap:null,needsUpdate:true});
        m.color.lerp(new THREE.Color(0xffffff),.65);
        if(surface==='plaster')m.color.setRGB(1.32,1.62,1.98);
      }else if(m.metalness>.38){
        m.roughnessMap=brushed;m.bumpMap=brushed;m.bumpScale=.002;m.envMapIntensity=.62;
      }
    });
    await nextFrame();
    scene.environment = makeEnvMap();
    renderer.shadowMap.enabled = qs.get('noshadow') !== '1';
    renderer.shadowMap.needsUpdate = true;
    performance.mark('house-details');
  }

  init().catch(err => {
    console.error(err);
    $('loading').textContent = '3D 初始化失败：' + err.message;
  });
})();
