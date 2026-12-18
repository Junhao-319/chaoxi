import { mountShore } from './shore.mjs';
const vertex = `
attribute vec2 position;
varying vec2 screen;
void main() {
  screen = vec2(position.x, -position.y) * 0.5 + 0.5;
  gl_Position = vec4(position, 0.0, 1.0);
}`;
const fragment = `
precision mediump float;
varying vec2 screen;
uniform sampler2D photo;
uniform vec2 crop;
uniform float seconds;
uniform float wind;
uniform float wet;
uniform float dusk;
uniform vec4 drops[6];
void main() {
  vec2 uv = (screen - vec2(.157,.5)) * crop + vec2(.157,.5);
  vec3 color = texture2D(photo, uv).rgb;
  float t = seconds;
  vec2 light = (uv-vec2(.157,.284))*vec2(1.777,1.);
  float cone=abs(light.y+light.x*(.04+.10*sin(t*.55)));
  float beam=smoothstep(.012,.042,light.x)*(1.-smoothstep(.08,.55-.22*wet,light.x))
             *(1.-smoothstep(.002,.005+max(0.,light.x)*.10,cone));
  float core=1.-smoothstep(.002,.024,length(light));
  color=mix(color,vec3(1.,.89,.68),dusk*(.66+.24*cos(t*.55))*(.48*core+(.13+.07*wet)*beam));
  if (uv.y < .483) { gl_FragColor = vec4(color,1.); return; }
  float depth = smoothstep(.48,.97,uv.y);
  float water = smoothstep(.483,.51,uv.y)*smoothstep(.11,.24,uv.x)*(1.-smoothstep(.84,.98,uv.y));
  float wave = sin(uv.x*42.+uv.y*83.+t*1.35) + sin(uv.x*59.-uv.y*45.-t*1.8);
  float glint = sin(uv.x*143.+wave*2.+t*2.)*sin(uv.y*404.-wave*2.-t*2.3);
  float sparkle = smoothstep(.85,1.,glint)*(.5+.5*sin(uv.x*96.+uv.y*55.+t));
  sparkle *= 1.0-.76*wet;
  float path=1.-smoothstep(.01,.08+.16*depth,abs(uv.x-.55+.012*wave));
  float crest=smoothstep(.45,.98,sin(uv.y*360.+wave*1.4+t*1.5));
  vec3 reflected=texture2D(photo,uv+vec2(.001,.0025)*wave*depth*wind).rgb;
  color=mix(color,reflected,water*(.12+.22*path));
  vec3 sky=mix(vec3(.90,.94,.91),vec3(.99,.86,.68),dusk);
  color=mix(color,sky,water*(.11*sparkle+.095*path*crest*(1.-.8*wet)));
  color+=water*wind*vec3(.010,.014,.016)*wave*depth;
  float sheen = 0.0;
  for (int i = 0; i < 6; ++i) {
    if (drops[i].w > 0.0) {
      vec2 delta = uv - drops[i].xy;
      float perspective = mix(3.6, 1.85, smoothstep(0.43, 0.92, drops[i].y));
      float radius = length(delta * vec2(1.0, perspective));
      float offset = radius - drops[i].z * mix(0.064, 0.16, drops[i].y);
      float envelope = (1.0 - smoothstep(0.15, 1.65, drops[i].z)) * drops[i].w;
      float ring = sin(offset * 390.0) * (1.0 - smoothstep(0.002, 0.034, abs(offset))) * envelope;
      sheen += ring * 0.14;
    }
  }
  if(abs(sheen)>.0001){
    vec3 bent=texture2D(photo,uv+vec2(.004,.026)*sheen).rgb;
    color+=water*((bent-texture2D(photo,uv).rgb)*.8+vec3(.52,.76,.88)*sheen);
  }
  gl_FragColor = vec4(color, 1.0);
}`;

function createSurface(canvas, image) {
  const gl = canvas.getContext('webgl',{alpha:false,depth:false,antialias:false});
  if (!gl) throw new Error('WebGL unavailable');
  function shader(type, source) {
    const result = gl.createShader(type);
    gl.shaderSource(result,source);
    gl.compileShader(result);
    if (!gl.getShaderParameter(result,gl.COMPILE_STATUS)) throw new Error(gl.getShaderInfoLog(result));
    return result;
  }
  const program = gl.createProgram();
  const vert = shader(gl.VERTEX_SHADER,vertex), frag = shader(gl.FRAGMENT_SHADER,fragment);
  gl.attachShader(program,vert);
  gl.attachShader(program,frag);
  gl.linkProgram(program);
  gl.deleteShader(vert);
  gl.deleteShader(frag);
  if (!gl.getProgramParameter(program,gl.LINK_STATUS)) throw new Error(gl.getProgramInfoLog(program));
  gl.useProgram(program);
  const geometry = gl.createBuffer();
  gl.bindBuffer(gl.ARRAY_BUFFER,geometry);
  gl.bufferData(gl.ARRAY_BUFFER,new Float32Array([-1,-1,1,-1,-1,1,1,1]),gl.STATIC_DRAW);
  const position = gl.getAttribLocation(program,'position');
  gl.enableVertexAttribArray(position);
  gl.vertexAttribPointer(position,2,gl.FLOAT,false,0,0);
  const texture = gl.createTexture();
  gl.bindTexture(gl.TEXTURE_2D,texture);
  gl.texParameteri(gl.TEXTURE_2D,gl.TEXTURE_MIN_FILTER,gl.LINEAR);
  gl.texParameteri(gl.TEXTURE_2D,gl.TEXTURE_MAG_FILTER,gl.LINEAR);
  gl.texParameteri(gl.TEXTURE_2D,gl.TEXTURE_WRAP_S,gl.CLAMP_TO_EDGE);
  gl.texParameteri(gl.TEXTURE_2D,gl.TEXTURE_WRAP_T,gl.CLAMP_TO_EDGE);
  gl.texImage2D(gl.TEXTURE_2D,0,gl.RGBA,gl.RGBA,gl.UNSIGNED_BYTE,image);
  const crop = gl.getUniformLocation(program,'crop');
  const dusk=gl.getUniformLocation(program,'dusk');
  const wet=gl.getUniformLocation(program,'wet');
  const seconds = gl.getUniformLocation(program,'seconds');
  const wind = gl.getUniformLocation(program,'wind');
  const drops = gl.getUniformLocation(program,'drops[0]');
  let cropX = 1, cropY = 1;
  return {
    setImage(next) {
      gl.bindTexture(gl.TEXTURE_2D,texture);
      gl.texImage2D(gl.TEXTURE_2D,0,gl.RGBA,gl.RGBA,gl.UNSIGNED_BYTE,next);
      image=next;
    },
    resize(width,height) {
      const resolution = Math.min(devicePixelRatio || 1,localStorage.getItem("tide:quality")==="low"?.75:localStorage.getItem("tide:quality")==="high"?2:1.35,Math.sqrt(2073600/(width*height)));
      canvas.width = Math.max(1,Math.round(width*resolution));
      canvas.height = Math.max(1,Math.round(height*resolution));
      gl.viewport(0,0,canvas.width,canvas.height);
      const ratio = width/height/(image.naturalWidth/image.naturalHeight);
      cropX = Math.min(1,ratio);
      cropY = Math.min(1,1/ratio);
      gl.uniform2f(crop,cropX,cropY);
    },
    photoPoint(x,y) {
      return [(x-.157)*cropX+.157,(y-0.5)*cropY+0.5];
    },
    draw(time,windStrength,disturbances) {
      const {air,light}=document.documentElement.dataset;
      gl.uniform1f(dusk,canvas.parentElement.classList.contains('sandbox-active')?0:light==='night'?1:light==='sunset'?.62:light==='dawn'?.26:0);
      gl.uniform1f(wet,air==='rain'?1:air==='snow'||air==='cloud'?.68:0);
      gl.uniform1f(seconds,time);
      gl.uniform1f(wind,windStrength);
      gl.uniform4fv(drops,disturbances);
      gl.drawArrays(gl.TRIANGLE_STRIP,0,4);
    },
    dispose() {
      gl.deleteTexture(texture);
      gl.deleteBuffer(geometry);
      gl.deleteProgram(program);
    }
  };
}

function createSurf() {
  const context = new AudioContext();
  const buffer = context.createBuffer(2,context.sampleRate*2,context.sampleRate);
  for (let ch=0; ch<2; ch++) {
    const samples = buffer.getChannelData(ch);
    for (let i=0; i<samples.length; i++) samples[i] = Math.random()*2-1;
  }
  const wash = context.createGain(), swell = context.createOscillator();
  const depth = context.createGain(), filter = context.createBiquadFilter();
  filter.type = 'lowpass';
  filter.frequency.value = 960;
  filter.Q.value = -4;
  swell.frequency.value = .147;
  wash.gain.value = .32;
  depth.gain.value = .19;
  swell.connect(depth).connect(wash.gain);
  swell.start();
  const source = context.createBufferSource();
  const volume = context.createGain();
  source.buffer = buffer;
  source.loop = true;
  const limit=context.createDynamicsCompressor();
  limit.threshold.value=-8;limit.ratio.value=12;limit.knee.value=3;
  // Desktop smoke tests exercise the real controls with a disconnected output.
  const master=context.createGain();
  const detach=window.tideMix.attach('ambient',master);
  limit.connect(master).connect(context.destination);
  source.connect(filter).connect(wash).connect(volume).connect(limit);
  volume.gain.value = 0;
  source.start();
  const windBand=context.createBiquadFilter(),windGain=context.createGain();
  windBand.type='bandpass';
  windBand.frequency.value=420;
  windBand.Q.value=.8;
  windGain.gain.value=0;
  source.connect(windBand).connect(windGain).connect(limit);
  return {context,detach,volume,windGain,windBand};
}

export function mountSea(scene, bridge) {
  const root = document.getElementById('app');
  const image = scene.querySelector('img');
  const canvas = scene.querySelector('canvas');
  const motion = scene.querySelector('[data-sea-motion]');
  const ripple = scene.querySelector('[data-sea-ripple]');
  const wind = scene.querySelector('[data-sea-wind]');
  const hint = scene.querySelector('.sea-hint');
  const sound = scene.querySelector('[data-sea-sound]');
  const volume = scene.querySelector('input');
  const mix=document.createElement('label');
  mix.className='sea-volume';
  mix.textContent='风声';
  const breezeLevel=document.createElement('input');
  breezeLevel.type='range';
  breezeLevel.value='18';
  breezeLevel.setAttribute('aria-label','风声音量');
  mix.append(breezeLevel);
  volume.parentElement.after(mix);
  mix.hidden=true;
  try{
    volume.value=localStorage.getItem('tide:surf')??volume.value;
    breezeLevel.value=localStorage.getItem('tide:wind')??breezeLevel.value;
  }catch{}
  const fullscreen = scene.querySelector('[data-sea-fullscreen]');
  const immersive = scene.querySelector('[data-sea-immersive]');
  const exitImmersive = scene.querySelector('.tu-immersive-exit');
  const status = scene.querySelector('[role=status]');
  const reduced = matchMedia('(prefers-reduced-motion: reduce)');
  const listeners = new AbortController();
  const on = (node,event,handler) => node.addEventListener(event,handler,{signal:listeners.signal});
  const settings=document.createElement('div');
  settings.className='bay-settings';settings.hidden=true;
  const toolbar=immersive.parentElement;
  const adjust=document.createElement('button');
  adjust.className='sea-button';adjust.textContent='海浪与声音';
  settings.append(ripple,wind,motion,sound,volume.parentElement,mix,fullscreen);
  toolbar.prepend(adjust);toolbar.append(settings);
  function expand(open){
    settings.hidden=!open;adjust.setAttribute('aria-expanded',String(open));
  }
  expand(false);
  on(adjust,'click',()=>expand(settings.hidden));
  on(document,'pointerdown',e=>{if(!adjust.contains(e.target)&&!settings.contains(e.target))expand(false);});
  on(document,'keydown',e=>{if(e.key==='Escape'&&!settings.hidden){expand(false);adjust.focus();}});
  let surface, audio, frame = 0, last = 0, time = 0, stopped = false;
  let playing = !reduced.matches, audible = false;
  let breezy = false, pointer = null, lastDrop = null, cursor = 0;
  const disturbances = new Float32Array(24);
  scene.dataset.sound = 'muted';

  let cleanup;
  let activeUntil=0,idleTimer=0;
  function draw(now) {
    frame = 0;
    if (!surface || stopped || document.hidden) return;
    if (!last || now-last >= (now<activeUntil ? 15 : 31) || !playing) {
      if (last && playing) {
        const elapsed = Math.min(78,now-last)/1000;
        time += elapsed;
        for (let i = 0; i < disturbances.length; i += 4) {
          disturbances[i+2] += elapsed;
          if (disturbances[i+2] >= 1.65) {
            disturbances[i+2] = 0;
            disturbances[i+3] = 0;
          }
        }
      }
      last = now;
      surface.draw(time%(40*Math.PI),breezy ? 1.95 : 1,disturbances);
    }
    if (!playing)return;
    if(now<activeUntil)frame=requestAnimationFrame(draw);
    else idleTimer=setTimeout(()=>{
      idleTimer=0;
      if(!stopped && !document.hidden && playing && !frame)frame=requestAnimationFrame(draw);
    },scene.classList.contains('silent-bay')?40:26);
  }
  function invalidate() {
    clearTimeout(idleTimer);idleTimer=0;
    last = 0;
    if (surface && !frame && !document.hidden) frame = requestAnimationFrame(draw);
  }
  function size() {
    const {width,height} = scene.getBoundingClientRect();
    if (width && height) {
      const aspect=image.naturalWidth/image.naturalHeight||16/9;
      scene.style.setProperty('--lamp-y',(height*.5-.216*Math.max(height,width/aspect))+'px');
      if(!surface)return;
      surface.resize(width,height);
      invalidate();
    }
  }
  function syncMotion() {
    motion.textContent = playing ? '暂停海浪' : '播放海浪';
    motion.setAttribute('aria-pressed',String(!playing));
    scene.dataset.motion = surface ? playing ? 'playing' : 'paused' : 'static';
    if (!playing) disturbances.fill(0);
    hint.hidden = ripple.hidden = !surface || !playing;
    invalidate();
  }
  function disturb(x,y,strength) {
    if (!playing || ![x,y,strength].every(Number.isFinite) || x < 0 || x > 1 || y < 0 || y > 1) return false;
    if(!surface){
      if(y<.49)return false;
      scene.dispatchEvent(new CustomEvent('bay-impact',{detail:{x,y,strength}}));
      return true;
    }
    const [u,v] = surface.photoPoint(x,y);
    if (v <= 0.483) return false;
    activeUntil=performance.now()+1500;
    if(idleTimer)invalidate();
    scene.dispatchEvent(new CustomEvent('bay-impact',{detail:{x,y,strength}}));
    disturbances.set([u,v,0,strength],cursor);
    cursor = (cursor+4)%disturbances.length;
    return true;
  }
  function pointerDrop(event,strength) {
    const rect = canvas.getBoundingClientRect();
    return disturb((event.clientX-rect.left)/rect.width,(event.clientY-rect.top)/rect.height,strength);
  }
  function staticScene() {
    surface = null;
    clearTimeout(idleTimer);idleTimer=0;
    cancelAnimationFrame(frame);
    frame = 0;
    canvas.hidden = true;
    motion.hidden = true;
    wind.hidden = true;
    status.textContent = '静态海景';
    syncMotion();
  }
  async function updateAudio() {
    if (!audio || stopped) return;
    const target = audible && !document.hidden;
    if (!target) {
      if (audio.context.state === 'running') await audio.context.suspend();
      scene.dataset.sound = 'muted';
      return;
    }
    if (audio.context.state !== 'running') await audio.context.resume();
    if (stopped) return;
    if (!audible || document.hidden) { await audio.context.suspend(); return; }
    audio.volume.gain.setTargetAtTime(Number(volume.value)/100*(breezy ? 1.28 : 1),audio.context.currentTime,0.12);
    audio.windGain.gain.setTargetAtTime(Number(breezeLevel.value)*.0012,audio.context.currentTime,.35);
    audio.windBand.frequency.setTargetAtTime(breezy?620:350,audio.context.currentTime,.55);
    scene.dataset.sound = 'playing';
  }
  on(motion,'click',() => { playing = !playing; syncMotion(); });
  on(ripple,'click',() => { disturb(0.5,0.68,1); window.tideTone?.('drop'); });
  on(wind,'click',() => {
    breezy = !breezy;
    wind.setAttribute('aria-pressed',String(breezy));
    invalidate();
    void updateAudio().catch(()=>{});
  });
  on(scene,'pointerdown',event=>{
    if(!surface&&event.isPrimary&&event.button===0&&event.target.matches('.sea-scene,.sea-poster')){
      const r=scene.getBoundingClientRect();
      if(disturb((event.clientX-r.left)/r.width,(event.clientY-r.top)/r.height,1))window.tideTone?.('drop');
    }
  });
  on(canvas,'pointerdown',event => {
    if (!event.isPrimary || event.button !== 0 || !pointerDrop(event,1)) return;
    window.tideTone?.('drop',.9+Math.random()*.25);
    pointer = event.pointerId;
    lastDrop = event;
    if (canvas.hasPointerCapture(pointer)) return;
    try { canvas.setPointerCapture(pointer); } catch {}
  });
  on(canvas,'pointermove',event => {
    if (event.pointerId !== pointer || !lastDrop || event.timeStamp-lastDrop.timeStamp < 125) return;
    if (Math.hypot(event.clientX-lastDrop.clientX,event.clientY-lastDrop.clientY) < 13) return;
    if (pointerDrop(event,0.7)) lastDrop = event;
  });
  for (const event of ['pointerup','pointercancel','lostpointercapture']) {
    on(canvas,event,signal => {
      if (signal.pointerId === pointer) { pointer = null; lastDrop = null; }
    });
  }
  on(reduced,'change',() => { playing = !reduced.matches; syncMotion(); });
  on(sound,'click',async () => {
    if((navigator.webdriver || window.tideAudioMuted)&&!window.__desktopSmoke)return;
    audible = !audible;
    mix.hidden=!audible;
    sound.textContent = audible ? '关闭海浪声' : '开启海浪声';
    sound.setAttribute('aria-pressed',String(audible));
    try {
      if (audible && !audio) audio = createSurf();
      await updateAudio();
    } catch {
      if (stopped) return;
      audible = false;
      mix.hidden=true;
      sound.textContent = '开启海浪声';
      sound.setAttribute('aria-pressed','false');
      scene.dataset.sound = 'muted';
      status.textContent = '海浪声播放失败，可以重试';
    }
  });
  for(const [slider,key] of [[volume,'surf'],[breezeLevel,'wind']]){
    on(slider,'input',()=>{
      try{localStorage.setItem('tide:'+key,slider.value);}catch{}
      void updateAudio().catch(()=>{});
    });
  }
  fullscreen.hidden = !document.fullscreenEnabled || typeof scene.requestFullscreen !== 'function';
  on(fullscreen,'click',async () => {
    try {
      if (document.fullscreenElement === root) await document.exitFullscreen();
      else await root.requestFullscreen();
    } catch { if (!stopped) status.textContent = '当前窗口无法进入全屏'; }
  });
  on(document,'fullscreenchange',() => {
    fullscreen.textContent = document.fullscreenElement === root ? '退出全屏' : '全屏';
  });
  let immersed = false, previousFocus;
  immersive.title='沉浸模式（I）';
  immersive.setAttribute('aria-keyshortcuts','I');
  exitImmersive.title='退出沉浸（Esc 或 I）';
  exitImmersive.setAttribute('aria-keyshortcuts','Escape I');
  function setImmersive(onState) {
    if(immersed===onState)return;
    if(onState){
      if(scene.matches('.sandbox-active,.silent-bay')||document.querySelector('dialog[open]'))return;
      previousFocus=document.activeElement;
      expand(false);
      const menu=scene.querySelector('.play-rack');
      if(menu&&!menu.hidden)scene.querySelector('.shore-extra').click();
    }
    immersed = !!onState;
    scene.classList.toggle('tu-immersive', immersed);
    document.body.classList.toggle('sea-immersive', immersed);
    immersive?.setAttribute('aria-pressed', String(immersed));
    exitImmersive.hidden = !immersed;
    if(stopped)return;
    if(immersed)exitImmersive.focus({preventScroll:true});
    else {
      const target=previousFocus?.getClientRects().length && previousFocus!==document.body ? previousFocus : immersive;
      target.focus({preventScroll:true});
    }
  }
  if (immersive) on(immersive,'click',() => setImmersive(!immersed));
  if (exitImmersive) on(exitImmersive,'click',() => setImmersive(false));
  function shortcut(e){
    if(e.defaultPrevented||e.repeat||e.isComposing||e.altKey||e.ctrlKey||e.metaKey||e.shiftKey||document.querySelector('dialog[open]'))return;
    if(e.key==='Escape'&&immersed){e.preventDefault();setImmersive(false);return;}
    if(e.key?.toLowerCase()!=='i'||e.target?.isContentEditable||e.target?.matches?.('input,textarea,select,[role=textbox]'))return;
    if(scene.matches('.sandbox-active,.silent-bay'))return;
    e.preventDefault();setImmersive(!immersed);
  }
  on(window,'keydown',shortcut);
  const stage=document.getElementById('stageFrame');
  if(stage){
    const bind=()=>{if(stage.contentDocument)on(stage.contentDocument,'keydown',shortcut);};
    bind();on(stage,'load',bind);
  }
  on(document,'visibilitychange',() => { invalidate(); void updateAudio().catch(()=>{}); });
  on(canvas,'webglcontextlost',event => { event.preventDefault(); staticScene(); });
  function renderWater(g,area) {
    g.save();
    g.filter=getComputedStyle(image).filter;
    if(surface) {
      surface.draw(time%(40*Math.PI),breezy?1.95:1,disturbances);
      g.drawImage(canvas,0,0,area.width,area.height);
    } else {
      const ratio=Math.max(area.width/image.naturalWidth,area.height/image.naturalHeight);
      const w=ratio*image.naturalWidth,h=ratio*image.naturalHeight;
      g.drawImage(image,(area.width-w)*.157,(area.height-h)*.5,w,h);
    }
    g.restore();
    const weather=scene.querySelector('.weather-layer canvas');
    if(weather?.width&&weather.height)g.drawImage(weather,0,0,area.width,area.height);
  }
  cleanup = mountShore(scene, {on, disturb, reduced, renderWater, ...bridge});
  const observer = new ResizeObserver(size);
  observer.observe(scene);
  let desired='',generation=0;
  async function loadScene(){
    const src=Tide.landscape();
    if(desired===src)return;
    desired=src;
    const id=++generation;
    const next=new Image();
    next.src=src;
    try {
      await next.decode();
      if(stopped || id!==generation)return;
      if(image.getAttribute('src')!==src)image.src=src;
      if(surface)surface.setImage(next);
      else surface=createSurface(canvas,next);
      canvas.hidden=motion.hidden=wind.hidden=false;
      status.textContent='';
      size();
      syncMotion();
    } catch {
      if(stopped || id!==generation)return;
      desired='';
      if(!surface)staticScene();
    }
  }
  const lightObserver=new MutationObserver(()=>{invalidate();void loadScene();});
  lightObserver.observe(document.documentElement,{attributes:true,attributeFilter:['data-light','data-air']});
  void loadScene();
  return () => {
    stopped = true;
    setImmersive(false);
    cleanup();
    if (document.fullscreenElement === root) document.exitFullscreen().catch(()=>{});
    listeners.abort();
    observer.disconnect();
    lightObserver.disconnect();
    clearTimeout(idleTimer);idleTimer=0;
    cancelAnimationFrame(frame);
    surface?.dispose();
    if(audio){audio.detach();void audio.context.close().catch(()=>{});}
  };
}
