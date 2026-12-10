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
  vec2 uv = (screen - 0.5) * crop + 0.5;
  float depth = smoothstep(0.431, 0.9, uv.y);
  float t = seconds;
  float swell = sin(uv.y * 48.0 + uv.x * 10.0 - t * 1.4);
  float ripple = sin(uv.y * 121.0 - uv.x * 21.0 - t * 2.6);
  float cross = sin(uv.y * 83.0 + uv.x * 34.0 + t * 1.75);
  vec2 shift = vec2(swell * 0.005 + cross * 0.003, swell * 0.0034 + ripple * 0.0019) * depth * wind;
  float sheen = 0.0;
  for (int i = 0; i < 6; ++i) {
    if (drops[i].w > 0.0) {
      vec2 delta = uv - drops[i].xy;
      float perspective = mix(3.6, 1.85, smoothstep(0.43, 0.92, drops[i].y));
      float radius = length(delta * vec2(1.0, perspective));
      float offset = radius - drops[i].z * mix(0.064, 0.16, drops[i].y);
      float envelope = (1.0 - smoothstep(0.15, 1.65, drops[i].z)) * drops[i].w;
      float ring = sin(offset * 390.0) * (1.0 - smoothstep(0.002, 0.034, abs(offset))) * envelope;
      shift += delta / max(radius, 0.005) * ring * 0.007 * smoothstep(0.431, 0.48, uv.y);
      sheen += ring * 0.14;
    }
  }
  uv += shift;
  vec3 color = texture2D(photo, uv).rgb;
  color *= 1.0 + depth * (ripple * 0.045 + swell * 0.024) * wind;
  color += vec3(0.64, 0.85, 1.0) * sheen * smoothstep(0.431, 0.49, uv.y);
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
    resize(width,height) {
      const resolution = Math.min(devicePixelRatio || 1,1.35,Math.sqrt(1500000/(width*height)));
      canvas.width = Math.max(1,Math.round(width*resolution));
      canvas.height = Math.max(1,Math.round(height*resolution));
      gl.viewport(0,0,canvas.width,canvas.height);
      const ratio = width/height/(image.naturalWidth/image.naturalHeight);
      cropX = Math.min(1,ratio);
      cropY = Math.min(1,1/ratio);
      gl.uniform2f(crop,cropX,cropY);
    },
    photoPoint(x,y) {
      return [(x-0.5)*cropX+0.5,(y-0.5)*cropY+0.5];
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
  const duration = 18;
  const buffer = context.createBuffer(2,context.sampleRate*duration,context.sampleRate);
  const tau = Math.PI*2;
  let seed = 2147;
  for (let channel=0;channel<buffer.numberOfChannels;channel++) {
    const samples = buffer.getChannelData(channel);
    let low = 0, middle = 0;
    for (let i=0;i<samples.length;i++) {
      seed = (Math.imul(seed,1664525)+1013904223)>>>0;
      const noise = seed/2147483648-1;
      low += (noise-low)*0.014;
      middle += (noise-middle)*0.081;
      const p = tau*i/samples.length;
      const wash = Math.pow((1+Math.sin(3*p+0.55*Math.sin(2*p)+channel*0.16))*0.5,2.4);
      const join = Math.min(1,i/800,(samples.length-1-i)/800);
      samples[i] = (low*0.24 + middle*(0.068+0.23*wash))*join;
    }
  }
  const source = context.createBufferSource();
  const volume = context.createGain();
  source.buffer = buffer;
  source.loop = true;
  source.connect(volume).connect(context.destination);
  volume.gain.value = 0;
  source.start();
  return {context,volume};
}

export function mountSea(scene) {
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

  function draw(now) {
    frame = 0;
    if (!surface || stopped || document.hidden) return;
    if (!last || now-last >= 31 || !playing) {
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
    if (playing) frame = requestAnimationFrame(draw);
  }
  function invalidate() {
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
    if (v <= 0.45) return false;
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
  on(ripple,'click',() => disturb(0.5,0.68,1));
  on(wind,'click',() => {
    breezy = !breezy;
    wind.setAttribute('aria-pressed',String(breezy));
    invalidate();
    void updateAudio().catch(()=>{});
  });
  on(canvas,'pointerdown',event => {
    if (!event.isPrimary || event.button !== 0 || !pointerDrop(event,1)) return;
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
      if (document.fullscreenElement === scene) await document.exitFullscreen();
      else await scene.requestFullscreen();
    } catch { if (!stopped) status.textContent = '当前窗口无法进入全屏'; }
  });
  on(document,'fullscreenchange',() => {
    fullscreen.textContent = document.fullscreenElement === scene ? '退出全屏' : '全屏';
  });
  on(document,'visibilitychange',() => { invalidate(); void updateAudio().catch(()=>{}); });
  on(canvas,'webglcontextlost',event => { event.preventDefault(); staticScene(); });
  const observer = new ResizeObserver(size);
  observer.observe(scene);
  image.decode().then(() => {
    if (stopped) return;
    surface = createSurface(canvas,image);
    canvas.hidden = false;
    motion.hidden = false;
    wind.hidden = false;
    status.textContent = '';
    size();
    syncMotion();
  }).catch(() => { if (!stopped) staticScene(); });
  return () => {
    stopped = true;
    listeners.abort();
    observer.disconnect();
    cancelAnimationFrame(frame);
    surface?.dispose();
    if (audio) void audio.context.close().catch(()=>{});
  };
}
