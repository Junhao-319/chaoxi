(() => {
  const toggle = document.createElement('button');
  toggle.className = 'sound-toggle';
  toggle.type = 'button';
  document.querySelector('#topbar').append(toggle);
  let enabled = true, ctx, bus, last = -Infinity, uiVol = 0.78, manifest = null;
  let bgmOn = false, bgmVol = 0.18, bgmEl = null;
  const muted=()=>navigator.webdriver||window.tideAudioMuted||window.__desktopSmoke;
  const cooldowns=new Map();
  let limiter,requests=0;
  const buffers = new Map();
  const AUDIO_VER = '?v=8';
  try {
    enabled = localStorage.getItem('tide:sound') !== 'off';
    bgmOn = localStorage.getItem('tide:bgm') === 'on';
    const rawVol = localStorage.getItem('tide:uiVolumeV4') ?? localStorage.getItem('tide:uiVolume');
    if (rawVol !== null && rawVol !== '') {
      const savedVol = Number(rawVol);
      if (Number.isFinite(savedVol) && savedVol >= 0 && savedVol <= 1) uiVol = savedVol;
    }
    const rawBgm = localStorage.getItem('tide:bgmVolume');
    if (rawBgm !== null && rawBgm !== '') {
      const savedBgm = Number(rawBgm);
      if (Number.isFinite(savedBgm) && savedBgm >= 0 && savedBgm <= 1) bgmVol = savedBgm;
    }
  } catch {}
  function syncBgm() {
    if (muted() || !bgmOn || document.hidden || bgmVol <= 0.001) {
      if (bgmEl && !bgmEl.paused) bgmEl.pause();
      return;
    }
    if (!bgmEl) {
      bgmEl = new Audio('audio/ambient-sea-piano.wav');
      bgmEl.loop = true;
      bgmEl.preload = 'none';
    }
    bgmEl.volume = Math.max(0, Math.min(1, bgmVol));
    bgmEl.play().catch(() => {});
  }
  window.tideSetBgm = (onState, vol) => {
    if (typeof onState === 'boolean') {
      bgmOn = onState;
      try { localStorage.setItem('tide:bgm', bgmOn ? 'on' : 'off'); } catch {}
    }
    if (vol != null) {
      const c = Math.max(0, Math.min(1, Number(vol)));
      if (Number.isFinite(c)) {
        bgmVol = c;
        try { localStorage.setItem('tide:bgmVolume', String(bgmVol)); } catch {}
      }
    }
    syncBgm();
  };
  function preloadAll() {
    if (muted() || !manifest?.events) return;
    // Decode before the first gesture, without opening a playback device.
    const decoder=ctx || (window.OfflineAudioContext && new OfflineAudioContext(2,1,48000));
    if (!decoder) return;
    for (const entry of Object.values(manifest.events)) {
      if (!entry?.file) continue;
      const url = (/^(https?:|data:|\/)/i.test(entry.file) ? entry.file : (manifest.assetBase || 'audio/') + entry.file) + AUDIO_VER;
      if (buffers.has(url)) continue;
      buffers.set(url, 'loading');
      fetch(url).then(r => r.ok ? r.arrayBuffer() : null).then(ab => ab ? decoder.decodeAudioData(ab) : null)
        .then(buf => { if (buf) buffers.set(url, buf); else buffers.delete(url); }).catch(() => buffers.delete(url));
    }
  }
  fetch('audio-manifest.json' + AUDIO_VER).then(r => r.ok ? r.json() : null).then(m => { manifest = m; preloadAll(); }).catch(() => {});
  function update() {
    const label = enabled ? '关闭界面音效' : '开启界面音效';
    toggle.setAttribute('aria-pressed', String(enabled));
    toggle.setAttribute('aria-label',label);
    toggle.title = label;
    toggle.innerHTML = '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-linecap="round" stroke-linejoin="round" stroke-width="1.8"><path d="M3 9v6h4l5 4V5L7 9Z"/><path d="' +
      (enabled ? 'M16 8q3 4 0 8M19 5q5 7 0 14' : 'M16 10l5 5m0-5-5 5') + '"/></svg>';
  }
  function unlock() {
    if (muted() || !window.AudioContext) return;
    try {
      if (!ctx) {
        ctx = new AudioContext({latencyHint:'interactive'});
        bus = ctx.createGain();
        bus.gain.value = enabled ? uiVol : 0;
        limiter=ctx.createDynamicsCompressor();
        limiter.threshold.value=-7;
        limiter.knee.value=3;
        limiter.ratio.value=12;
        limiter.attack.value=.002;
        limiter.release.value=.08;
        // A compressor alone lets through short attacks. Bound the shared output too.
        const ceiling=ctx.createWaveShaper();
        ceiling.curve=Float32Array.from({length:1025},(_,i)=>.82*Math.tanh((i/512-1)/.82));
        bus.connect(limiter).connect(ceiling).connect(ctx.destination);
      }
      if (ctx.state === 'suspended') ctx.resume().catch(()=>{});
      preloadAll();
    } catch {}
  }
  function sceneTapName(target) {
    const b = document.body.classList;
    const h = (location.hash || '').toLowerCase();
    if (b.contains('wardrobe-mode') || h.startsWith('#/wardrobe')) {
      return 'tap-wardrobe';
    }
    if (b.contains('house-mode') || h.startsWith('#/house')) return 'tap-house';
    if (b.contains('chat-mode')) return 'tap-chat';
    if (b.contains('home-mode')) return 'tap-home';
    if (b.contains('sea-mode') || h === '' || h === '#/' || h.startsWith('#/chat') || h.startsWith('#/sea')) return 'tap-sea';
    if (b.contains('star-mode') || /^#\/(star|diary|timeline|album|seaside|daybook)/.test(h)) return 'tap-star';
    return 'tap-soft';
  }
  const signals = {
    'switch-on':[[660,782,.067,.16],[1175,1175,.065,.045,.016]],
    'switch-off':[[698,523,.082,.14],[1046,784,.05,.04]],
    'try-look':[[587,622,.095,.14],[880,932,.112,.075,.027]],
    'wear-ok':[[659,659,.115,.16],[988,988,.15,.11,.047],[1318,1318,.098,.04,.052]],
    drawer:[[392,523,.114,.125],[784,880,.088,.054,.022]],
    'tap-home':[[740,510,.082,.28],[1360,890,.048,.09]],
    tap:[[810,580,.066,.22]], page:[[630,755,.096,.14],[960,1030,.12,.08,.042]],
    send:[[400,815,.14,.16]], reply:[[830,790,.14,.15],[1190,1180,.23,.115,.08]],
    drop:[[300,850,.14,.21],[510,1150,.085,.09,.04]],
    star:[[784,784,.24,.14],[988,988,.3,.13,.08],[1175,1175,.36,.12,.16]],
    glass:[[1100,1020,.18,.15],[1470,1440,.33,.085,.05]]
  };
  // One envelope per gesture, including all partials. Fade the old tail before a new attack.
  let voice;
  function nextVoice(){
    const now=ctx.currentTime;
    if(voice){
      voice.gain.setTargetAtTime(0,now,.0015);
      for(const source of voice.sources)source.stop?.(now+.008);
    }
    const group=ctx.createGain();
    group.sources=[];
    group.connect(bus);
    voice=group;
  }
  function playAsset(name, pitch) {
    const entry = manifest?.events?.[name];
    if (!entry?.file) return false;
    const url = (/^(https?:|data:|\/)/i.test(entry.file) ? entry.file : (manifest.assetBase || 'audio/') + entry.file) + AUDIO_VER;
    const cached = buffers.get(url);
    if (cached && cached !== 'loading') {
      const src = ctx.createBufferSource(), g = ctx.createGain();
      src.buffer = cached; src.playbackRate.value = Math.max(.75, Math.min(1.35, pitch || 1));
      // UI samples peak near -6 dBFS. Keep music, speech and footsteps on their own levels.
      g.gain.value = Math.min(1.15,(Number.isFinite(entry.gain) ? entry.gain : .45)*1.72);
      voice.sources.push(src);
      src.connect(g).connect(voice); src.start();
      return true;
    }
    if (!cached) {
      buffers.set(url, 'loading');
      fetch(url).then(r => r.ok ? r.arrayBuffer() : null).then(ab => ab ? ctx.decodeAudioData(ab) : null)
        .then(buf => { if (buf) buffers.set(url, buf); else buffers.delete(url); }).catch(() => buffers.delete(url));
    }
    return false;
  }
  function tone(name='tap', pitch=1) {
    requests++;
    if (muted() || !enabled || document.hidden || uiVol <= 0.001) return;
    if (!ctx || ctx.state==='suspended') unlock();
    if (!ctx || !bus) return;
    if(ctx.state!=='running')return;
    const resolved = name === 'tap' ? sceneTapName(null) : name;
    const now=performance.now(), tap=resolved.startsWith('tap');
    const material=manifest?.events?.[resolved]?.file || resolved;
    if(now-last<55 || (tap && now-last<75) || now<(cooldowns.get(material)??0))return;
    last=now;
    nextVoice();
    cooldowns.set(material,now+(tap?80:resolved==='drop'?85:140));
    pitch=Number.isFinite(pitch)?Math.max(.65,Math.min(1.5,pitch)):1;
    if(resolved==='glass')pitch*=1.18;
    if(resolved==='drop')pitch*=.88;
    const jitter = resolved.startsWith('tap') ? (0.955 + Math.random() * 0.09) : 1;
    if (playAsset(resolved, (pitch || 1) * jitter)) return;
    if (resolved !== name && playAsset(name, (pitch || 1) * jitter)) return;
    for (const [from,to,length,gain,delay=0] of signals[resolved] || (resolved==='tap-sea'?signals.drop:signals.tap)) {
      const osc=ctx.createOscillator(), env=ctx.createGain(), t=ctx.currentTime+delay;
      osc.frequency.setValueAtTime(from*pitch,t);
      osc.frequency.exponentialRampToValueAtTime(to*pitch,t+length*.8);
      env.gain.setValueAtTime(0,t);
      env.gain.linearRampToValueAtTime(gain,t+.006);
      env.gain.exponentialRampToValueAtTime(.0001,t+length);
      voice.sources.push(osc);
      osc.connect(env).connect(voice);
      osc.start(t); osc.stop(t+length+.01);
    }
  }
  window.tideSetSoundEnabled = next => {
    enabled = !!next;
    try { localStorage.setItem('tide:sound', enabled ? 'on' : 'off'); } catch {}
    update(); unlock();
    if (bus) bus.gain.setTargetAtTime(enabled ? uiVol : 0, ctx.currentTime, .008);
    if (enabled) tone('reply',1.08);
  };
  toggle.onclick = () => window.tideSetSoundEnabled(!enabled);
  window.tideSetUiVolume = v => {
    const clamped = Math.max(0, Math.min(1, Number(v)));
    if (!Number.isFinite(clamped)) return;
    uiVol = clamped;
    try { localStorage.setItem('tide:uiVolumeV4', String(uiVol)); localStorage.setItem('tide:uiVolume', String(uiVol)); } catch {}
    if (bus && enabled) bus.gain.setTargetAtTime(uiVol, ctx.currentTime, .02);
  };
  update();
  window.tideTone=tone;
  window.tideUiVolume=()=>uiVol;
  window.tideEffectLevel=()=>!muted()&&enabled&&!document.hidden?uiVol:0;
  // Reuse the bundled short wood and porcelain transients, separately from UI clicks.
  let stepLevel=.18;
  try{stepLevel=Number(localStorage.getItem('tide:steps')??.18);}catch{}
  stepLevel=Number.isFinite(stepLevel)?Math.min(1,Math.max(0,stepLevel)):.18;
  let nextStep=0;
  window.tideStepLevel=value=>{
    if(!Number.isFinite(Number(value)))return;
    stepLevel=Math.min(1,Math.max(0,value));
    try{localStorage.setItem('tide:steps',String(stepLevel));}catch{}
  };

  // Keep existing storage keys and separate mute from the saved fader.
  const defaults={ui:.78,bgm:.18,tts:1,ambient:1,steps:.18};
  const outputs=new Set(),channels={};
  for(const id of ['ambient','tts','steps']){
    const channel=channels[id]={on:true,value:defaults[id]};
    try{
      channel.on=localStorage.getItem('tide:'+id+'Muted')!=='1';
      const raw=localStorage.getItem('tide:'+id+'Volume');
      if(raw&&Number(raw)>=0&&Number(raw)<=1)channel.value=Number(raw);
    }catch{}
  }
  const mix=window.tideMix={
    defaults,
    value(id){
      if(id==='ui')return uiVol;
      if(id==='bgm')return bgmVol;
      if(id==='steps')return stepLevel;
      return channels[id].value;
    },
    on(id){
      return id==='ui'?enabled:id==='bgm'?bgmOn:channels[id].on;
    },
    level(id){return !muted()&&this.on(id)?this.value(id):0;},
    set(id,value,on){
      if(id==='ui'){
        if(value!=null)window.tideSetUiVolume(value);
        if(on!=null)window.tideSetSoundEnabled(on);
      }else if(id==='bgm')window.tideSetBgm(on,value);
      else{
        if(value!=null){
          if(id==='steps')window.tideStepLevel(value);
          else if(Number.isFinite(value)){
            channels[id].value=Math.min(1,Math.max(0,value));
            try{localStorage.setItem('tide:'+id+'Volume',String(channels[id].value));}catch{}
          }
        }
        if(on!=null){
          channels[id].on=on;
          try{localStorage.setItem('tide:'+id+'Muted',on?'0':'1');}catch{}
        }
        for(const refresh of outputs)refresh();
      }
    },
    attach(id,node){
      const ref=new WeakRef(node);
      const refresh=()=>{
        const output=ref.deref();
        if(!output){outputs.delete(refresh);return;}
        if(output.gain)output.gain.value=this.level(id);
        else output.volume=this.level(id);
      };
      for(const update of outputs)update();
      outputs.add(refresh);refresh();
      return ()=>outputs.delete(refresh);
    }
  };
  window.tideStep=(room,speed)=>{
    if(muted()||!Number.isFinite(speed)||speed<=0||performance.now()<nextStep||!mix.level("steps")||!ctx||ctx.state!=='running'||document.hidden)return;
    const tiled=['bath','kitchen','laundry','bathroom'].includes(room);
    const file=tiled?'ui-drop.wav':'ui-wood.wav';
    const buffer=buffers.get((manifest?.assetBase||'audio/')+file+AUDIO_VER);
    if(!buffer?.duration)return;
    const step=ctx.createBufferSource(),gain=ctx.createGain();
    step.buffer=buffer;
    step.playbackRate.value=(tiled?.66:.45)+Math.random()*.045;
    gain.gain.value=stepLevel*Math.min(1.5,speed)*.54;
    nextStep=performance.now()+110;
    step.connect(gain).connect(limiter);
    step.start();
  };
  function bindGestures(doc,frame){
    let start,dragged=false;
    const opts={capture:true,passive:true};
    doc.addEventListener('pointerdown',e=>{
      if(!e.isPrimary)return;
      start={pointerId:e.pointerId,clientX:e.clientX,clientY:e.clientY};dragged=false;unlock();
    },opts);
    const track=e=>{
      if(start && start.pointerId===e.pointerId && Math.hypot(e.clientX-start.clientX,e.clientY-start.clientY)>8)dragged=true;
    };
    doc.addEventListener('pointermove',track,opts);
    doc.addEventListener('pointerup',e=>{track(e);start=null;},opts);
    doc.addEventListener('pointercancel',()=>{start=null;dragged=true;},opts);
    doc.addEventListener('click',e=>{
      if(e.detail && dragged)return;
      feedback(e,frame?.classList.contains('house-frame'));
    },opts);
  }
  bindGestures(document);
  const controls='button,a[href],.set-preview,.tile,.entry,[role=button],[role=tab],[role=switch],[role=menuitem],[role=option],[role=checkbox],input,select,summary,[onclick],#cin,#cbox .cav,#cbox .sticker,#cbox .msg:not(.sys)';
  function feedback(event,house=false){
    if(!event.isTrusted||event.button!==0)return;
    const item=event.target.closest?.(controls);

    if(!item||item.matches(':disabled,[aria-disabled=true],[aria-busy=true],.sound-toggle,input[type=range]'))return;
    if(item.closest('#cbox') && !item.ownerDocument.getSelection()?.isCollapsed)return;
    unlock();
    // Confirmation belongs to the successful save, including quick changes.
    if(item.matches('.wearbtn,.tu-wspot-actions .tu-primary,.tu-drawer[aria-label="快捷换装"] .tu-choice'))return;
    let sound=house?'tap-house':sceneTapName(item);
    if(!house){
      if(item.matches('#stageActions,#stageQuick,#stageDance'))sound='drawer';
      else if(item.matches('.tu-photo,.set-preview,.tu-set-prev')){
        const card=item.closest('.set-preview');
        if(card?.classList.contains('on'))return;
        sound=card?.classList.contains('previewing')?'switch-off':'try-look';
      }
      else if(item.matches('[data-k=more],summary'))sound=(item.open||item.getAttribute('aria-expanded')==='true')?'switch-off':'drawer';
      else if(item.matches('.nav-item,a[href],#back,.destinations button,.begin-chat,#expandedNav [data-k],.closet-sections button,.tu-tab'))sound='page';
      else if(item.matches('#expandedNav button'))sound='drawer';
      else if(item.matches('[role=switch],[role=checkbox],input[type=checkbox]')){
        const on=item.matches('input')?item.checked:item.getAttribute('aria-checked')!=='true';
        sound=on?'switch-on':'switch-off';
      }
    }
    if(['page','try-look','drawer','switch-off','switch-on'].includes(sound)){tone(sound);return;}
    const before=requests;
    setTimeout(()=>{if(requests===before)tone(sound);},0);
  }
  document.addEventListener('contextmenu',event=>{
    if(event.isTrusted && event.target.closest?.('#cbox .msg,#cbox .sticker'))tone('tap-chat');
  },true);
  document.addEventListener('keydown',unlock,true);
  // Only completed activations produce UI sounds, never a camera drag.
  document.addEventListener('load',event=>{
    const frame=event.target;
    if (!(frame instanceof HTMLIFrameElement) || !frame.matches('#stageFrame,.house-frame,.physio-page')) return;
    const doc=frame.contentDocument;
    if (!doc) return;
    bindGestures(doc,frame);
  },true);
  const nav=document.getElementById('nav');
  nav.addEventListener('wheel',event=>{
    if (event.deltaX || !event.deltaY || nav.scrollWidth<=nav.clientWidth) return;
    event.preventDefault();
    nav.scrollLeft+=event.deltaY;
  },{passive:false});
  document.addEventListener('visibilitychange',()=>{
    syncBgm();
    if (document.hidden && ctx?.state==='running') ctx.suspend().catch(()=>{});
    else if (ctx && !document.hidden) unlock();
  });
  document.addEventListener('pointerdown',()=>{ if (bgmOn) syncBgm(); },{capture:true,passive:true});
})();

