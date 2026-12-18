(() => {
  const toggle = document.createElement('button');
  toggle.className = 'sound-toggle';
  toggle.type = 'button';
  document.querySelector('#topbar').append(toggle);
  let enabled = true, ctx, bus, lastPress = -Infinity, uiVol = .3, manifest = null;
  let bgmOn = false, bgmVol = 0.18, bgmEl = null;
  const muted=()=>navigator.webdriver||window.tideAudioMuted||window.__desktopSmoke;
  const cooldowns=new Map();
  let limiter, resuming;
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
      if (!entry?.file || !['ui-wood.wav',manifest.events.drop?.file,manifest.events.glass?.file].includes(entry.file)) continue;
      const url = (/^(https?:|data:|\/)/i.test(entry.file) ? entry.file : (manifest.assetBase || 'audio/') + entry.file) + AUDIO_VER;
      if (buffers.has(url)) continue;
      buffers.set(url, 'loading');
      fetch(url).then(r => r.ok ? r.arrayBuffer() : null).then(ab => ab ? decoder.decodeAudioData(ab) : null)
        .then(buf => { if (buf) buffers.set(url, buf); else buffers.delete(url); }).catch(() => buffers.delete(url));
    }
  }
  fetch('audio-manifest.json' + AUDIO_VER).then(r => r.ok ? r.json() : null).then(m => { manifest = m; preloadAll(); }).catch(() => {});
  let pan=0;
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
        preloadAll();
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
      if (ctx.state === 'suspended' && !resuming) {
        resuming = ctx.resume().catch(()=>{}).finally(()=>{ resuming=null; });
      }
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
    press:[[820,620,.065,.25]], release:[[587,740,.08,.16]],
    primary:[[980,520,.135,.26],[1568,1568,.16,.095,.018]],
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
    if(ctx.createStereoPanner){
      const stereo=ctx.createStereoPanner();
      stereo.pan.value=pan;
      group.connect(stereo).connect(bus);
    }else group.connect(bus);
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
  // Strike frequency, resonant partial, decay in seconds.
  const strikes = {
    tap:[3350,1680,.028], primary:[3900,1175,.049], page:[2850,2093,.041],
    drawer:[2700,1470,.037], 'switch-on':[4350,2349,.026],
    'switch-off':[3100,1318,.022], 'try-look':[3750,2637,.055],
    confirm:[4100,1760,.046], hover:[2950,2349,.016]
  };
  function strike(kind){
    const [high,ring,length]=strikes[kind] || strikes.tap;
    const level=kind==='hover' ? .023 : kind==='primary'||kind==='confirm' ? .23 : .16;
    const t=ctx.currentTime;
    for(const [hz,end,duration,amp] of [[high,high*.39,.011,level],[ring,ring*.98,length,level*.58]]){
      const osc=ctx.createOscillator(), env=ctx.createGain();
      osc.frequency.setValueAtTime(hz,t);
      osc.frequency.exponentialRampToValueAtTime(end,t+duration);
      env.gain.setValueAtTime(0,t);
      env.gain.linearRampToValueAtTime(amp,t+.0006);
      env.gain.exponentialRampToValueAtTime(.0001,t+duration);
      osc.connect(env).connect(kind==='hover'?bus:voice);
      osc.start(t); osc.stop(t+duration);
    }
  }
  function tone(name='tap', pitch=1, kind='') {
    if (muted() || !enabled || document.hidden || uiVol <= 0.001) return;
    if (!ctx || ctx.state==='suspended') unlock();
    const resolved = name === 'tap' ? sceneTapName(null) : name;
    if (ctx?.state!=='running') {
      resuming?.then(()=>{
        if(ctx.state==='running') tone(resolved,pitch,kind);
      });
      return;
    }
    const now=performance.now();
    if(kind==='hover'){strike(kind);return;}
    if(kind)lastPress=now;
    const key=kind==='primary'?'primary':signals[resolved]?resolved:'press';
    const ambient=!kind&&(key==='glass'||key==='drop');
    const channel=ambient?'impact':key;
    if(now<(cooldowns.get(channel)||0))return;
    cooldowns.set(channel,now+60);
    nextVoice();
    if(ambient&&playAsset(key,key==="glass"?1.18:.88))return;
    pitch*=2**((Math.random()*60-30)/1200);
    for (const [from,to,length,gain,delay=0] of signals[key]) {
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
  const defaults={ui:.3,bgm:.18,tts:1,ambient:1,steps:.18};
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
    const tiled=['toilet','bath','kitchen','laundry','bathroom'].includes(room);
    const file='ui-wood.wav';
    const buffer=buffers.get((manifest?.assetBase||'audio/')+file+AUDIO_VER);
    if(!buffer?.duration)return;
    const step=ctx.createBufferSource(),gain=ctx.createGain();
    step.buffer=buffer;
    step.playbackRate.value=(tiled?1.12:.96)+Math.random()*.045;
    gain.gain.value=stepLevel*Math.min(1.5,speed)*(tiled?.25:.32);
    nextStep=performance.now()+110;
    step.connect(gain).connect(limiter);
    step.start();
    gain.gain.exponentialRampToValueAtTime(.0001,ctx.currentTime+.145);
    step.stop(ctx.currentTime+.15);
  };
  function bindGestures(doc,frame){
    const opts={capture:true,passive:true};
    const house=()=>frame?.classList.contains('house-frame');
    doc.addEventListener('pointerdown',e=>{
      if(!e.isPrimary || e.button!==0)return;
      unlock();
      pan=.6*Math.min(1,Math.max(0,e.clientX/doc.defaultView.innerWidth))-.3;
      feedback(e,house());
    },opts);
    doc.addEventListener('pointerup',e=>{
      if(e.isTrusted&&e.isPrimary&&e.button===0&&control(e)&&!e.target.closest('.nav-item,.tu-primary,#csend,.primary,summary'))tone('release');
    },opts);
    doc.addEventListener('keydown',e=>{
      if(!e.repeat && ['Enter',' '].includes(e.key) &&
         e.target.matches('button,summary,[role=button],[role=switch],[role=tab],input[type=checkbox],a[href]'))
        feedback(e,house());
    },opts);
    doc.addEventListener('pointerover',e=>{
      if(!e.isTrusted || e.pointerType!=='mouse'||e.buttons||ctx?.state!=='running')return;
      const item=control(e);
      if(!item?.matches('.nav-item,.set-preview,.tu-photo,.tu-primary,.begin-chat,.destinations button,#csend,.wearbtn,.tile') ||
         item.contains(e.relatedTarget))return;
      const now=performance.now();
      if(now-lastHover<220 || now-lastPress<160)return;
      lastHover=now;
      tone('hover',1,'hover');
    },opts);
  }
  let lastHover=-Infinity;
  const controls='button,a[href],.set-preview,.tile,.entry,[role=button],[role=tab],[role=switch],[role=menuitem],[role=option],[role=checkbox],input[type=checkbox],input[type=radio],select,summary,[onclick],#cbox .cav,#cbox .sticker';
  function control(event){
    const target=event.target;
    if(target.closest?.('canvas,[draggable=true],[data-drag],input[type=range],.dragging,:disabled,[aria-disabled=true],[aria-busy=true]'))return;
    return target.closest?.(controls);
  }
  bindGestures(document);
  function feedback(event,house=false){
    if(!event.isTrusted)return;
    const item=control(event);
    if(!item)return;
    if(item.closest('#cbox') && !item.ownerDocument.getSelection()?.isCollapsed)return;
    if(item.matches('.wearbtn,.tu-wspot-actions .tu-primary,.tu-drawer[aria-label="快捷换装"] .tu-choice')){
      tone('tap-wardrobe',1,'confirm');
      return;
    }
    let sound=house?'tap-house':sceneTapName(item);
    if(!house){
      if(item.matches('#stageActions,#stageQuick,#stageDance'))sound='drawer';
      else if(item.matches('.tu-photo,.set-preview,.tu-set-prev')){
        const card=item.closest('.set-preview');
        if(card?.classList.contains('on'))return tone(sound,1,'tap');
        sound=card?.classList.contains('previewing')?'switch-off':'try-look';
      }
      else if(item.matches('[data-k=more],summary'))sound=(item.parentElement?.open||item.getAttribute('aria-expanded')==='true')?'switch-off':'drawer';
      else if(item.matches('.nav-item,a[href],#back,.destinations button,.begin-chat,#expandedNav [data-k],.closet-sections button,.tu-tab'))sound='page';
      else if(item.matches('#expandedNav button'))sound='drawer';
      else if(item.matches('[aria-pressed]'))sound=item.getAttribute('aria-pressed')==='true'?'switch-off':'switch-on';
      else if(item.matches('[role=switch],[role=checkbox],input[type=checkbox]')){
        const on=item.matches('input')?!item.checked:item.getAttribute('aria-checked')!=='true';
        sound=on?'switch-on':'switch-off';
      }
    }
    const primary=item.matches('.tu-primary,.begin-chat,#csend,.primary,.shore-play');
    tone(sound.startsWith('tap')?'press':sound,1,primary?'primary':sound);
  }
  document.addEventListener('contextmenu',event=>{
    if(event.isTrusted && event.target.closest?.('#cbox .msg,#cbox .sticker'))tone('tap-chat');
  },true);
  document.addEventListener('keydown',unlock,true);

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

