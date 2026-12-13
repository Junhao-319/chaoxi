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
uniform vec4 drops[6];
void main() {
  vec2 uv = (screen - vec2(.25,.5)) * crop + vec2(.25,.5);
  vec3 color = texture2D(photo, uv).rgb;
  float t = seconds;
  vec2 light = (uv-vec2(.157,.284))*vec2(1.777,1.);
  color += vec3(1.,.81,.52)*(.5+.45*sin(t*1.55))*(1.-smoothstep(.001,.045,length(light)));
  if (uv.y < .483) { gl_FragColor = vec4(color,1.); return; }
  float depth = smoothstep(.48,.97,uv.y);
  float water = smoothstep(.483,.51,uv.y)*smoothstep(.11,.24,uv.x)*(1.-smoothstep(.84,.98,uv.y));
  float wave = sin(uv.x*42.+uv.y*83.+t*1.35) + sin(uv.x*59.-uv.y*45.-t*1.8);
  float glint = sin(uv.x*143.+wave*2.+t*2.)*sin(uv.y*404.-wave*2.-t*2.3);
  float sparkle = smoothstep(.85,1.,glint)*(.5+.5*sin(uv.x*96.+uv.y*55.+t));
  color += water*wind*(vec3(.065,.16,.23)*sparkle + vec3(.016,.022,.032)*wave*depth);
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
  color += vec3(.78,.96,1.) * sheen * smoothstep(.48,.50,uv.y)*1.45;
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
      const resolution = Math.min(devicePixelRatio || 1,1.35,Math.sqrt(1152000/(width*height)));
      canvas.width = Math.max(1,Math.round(width*resolution));
      canvas.height = Math.max(1,Math.round(height*resolution));
      gl.viewport(0,0,canvas.width,canvas.height);
      const ratio = width/height/(image.naturalWidth/image.naturalHeight);
      cropX = Math.min(1,ratio);
      cropY = Math.min(1,1/ratio);
      gl.uniform2f(crop,cropX,cropY);
    },
    photoPoint(x,y) {
      return [(x-0.25)*cropX+0.25,(y-0.5)*cropY+0.5];
    },
    draw(time,windStrength,disturbances) {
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
  source.connect(filter).connect(wash).connect(volume).connect(context.destination);
  volume.gain.value = 0;
  source.start();
  return {context,volume};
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
  const fullscreen = scene.querySelector('[data-sea-fullscreen]');
  const status = scene.querySelector('[role=status]');
  const reduced = matchMedia('(prefers-reduced-motion: reduce)');
  const listeners = new AbortController();
  const on = (node,event,handler) => node.addEventListener(event,handler,{signal:listeners.signal});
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
    if (!surface) return;
    const {width,height} = scene.getBoundingClientRect();
    if (width && height) {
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
    if (!surface || !playing || x < 0 || x > 1 || y < 0 || y > 1) return false;
    const [u,v] = surface.photoPoint(x,y);
    if (v <= 0.483) return false;
    activeUntil=performance.now()+1500;
    if(idleTimer)invalidate();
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
    audible = !audible;
    sound.textContent = audible ? '关闭海浪声' : '开启海浪声';
    sound.setAttribute('aria-pressed',String(audible));
    try {
      if (audible && !audio) audio = createSurf();
      await updateAudio();
    } catch {
      if (stopped) return;
      audible = false;
      sound.textContent = '开启海浪声';
      sound.setAttribute('aria-pressed','false');
      scene.dataset.sound = 'muted';
      status.textContent = '海浪声播放失败，可以重试';
    }
  });
  on(volume,'input',() => { void updateAudio().catch(()=>{}); });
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
      g.drawImage(image,(area.width-w)*.25,(area.height-h)*.5,w,h);
    }
    g.restore();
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
  const lightObserver=new MutationObserver(loadScene);
  lightObserver.observe(document.documentElement,{attributes:true,attributeFilter:['data-light']});
  void loadScene();
  return () => {
    stopped = true;
    cleanup();
    if (document.fullscreenElement === root) document.exitFullscreen().catch(()=>{});
    listeners.abort();
    observer.disconnect();
    lightObserver.disconnect();
    clearTimeout(idleTimer);idleTimer=0;
    cancelAnimationFrame(frame);
    surface?.dispose();
    if (audio) void audio.context.close().catch(()=>{});
  };
}
