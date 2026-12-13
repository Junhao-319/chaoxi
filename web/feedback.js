(() => {
  const toggle = document.createElement('button');
  toggle.className = 'sound-toggle';
  toggle.type = 'button';
  document.querySelector('#topbar').append(toggle);
  let enabled = true, ctx, bus, last = 0;
  try { enabled = localStorage.getItem('tide:sound') !== 'off'; } catch {}
  function update() {
    const label = enabled ? '关闭界面音效' : '开启界面音效';
    toggle.setAttribute('aria-pressed', String(enabled));
    toggle.setAttribute('aria-label',label);
    toggle.title = label;
    toggle.innerHTML = '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-linecap="round" stroke-linejoin="round" stroke-width="1.8"><path d="M3 9v6h4l5 4V5L7 9Z"/><path d="' +
      (enabled ? 'M16 8q3 4 0 8M19 5q5 7 0 14' : 'M16 10l5 5m0-5-5 5') + '"/></svg>';
  }
  function unlock() {
    if (!enabled || !window.AudioContext) return;
    try {
      if (!ctx) {
        ctx = new AudioContext({latencyHint:'interactive'});
        bus = ctx.createGain();
        bus.gain.value = .42;
        bus.connect(ctx.destination);
      }
      if (ctx.state === 'suspended') ctx.resume().catch(()=>{});
    } catch {}
  }
  const signals = {
    tap:[[810,580,.057,.105]], page:[[630,755,.096,.14],[960,1030,.12,.08,.042]],
    send:[[400,815,.14,.16]], reply:[[830,790,.14,.15],[1190,1180,.23,.115,.08]],
    drop:[[300,850,.14,.21],[510,1150,.085,.09,.04]],
    star:[[784,784,.24,.14],[988,988,.3,.13,.08],[1175,1175,.36,.12,.16]],
    glass:[[1100,1020,.18,.15],[1470,1440,.33,.085,.05]]
  };
  function tone(name='tap', pitch=1) {
    if (!enabled || !ctx || !bus || document.hidden) return;
    if (name==='tap' && performance.now()-last < 55) return;
    last=performance.now();
    for (const [from,to,length,gain,delay=0] of signals[name] || signals.tap) {
      const osc=ctx.createOscillator(), env=ctx.createGain(), t=ctx.currentTime+delay;
      osc.frequency.setValueAtTime(from*pitch,t);
      osc.frequency.exponentialRampToValueAtTime(to*pitch,t+length*.8);
      env.gain.setValueAtTime(0,t);
      env.gain.linearRampToValueAtTime(gain,t+.006);
      env.gain.exponentialRampToValueAtTime(.0001,t+length);
      osc.connect(env).connect(bus);
      osc.start(t); osc.stop(t+length+.01);
    }
  }
  toggle.onclick=()=>{
    enabled=!enabled;
    try { localStorage.setItem('tide:sound',enabled?'on':'off'); } catch {}
    update(); unlock();
    if (bus) bus.gain.setTargetAtTime(enabled ? .42 : 0,ctx.currentTime,.008);
    if (enabled) tone('reply');
  };
  update();
  window.tideTone=tone;
  document.addEventListener('pointerdown',unlock,{capture:true,passive:true});
  document.addEventListener('keydown',unlock,true);
  document.addEventListener('click',event=>{
    const target=event.target.closest('button,a[href],.tile,.entry,[role=button]');
    if (!target || target.disabled || target===toggle || !event.isTrusted) return;
    unlock();
    if (!target.matches('#csend,.sea-send,.cspeak,[data-sea-ripple],.shore-play')) {
      tone(target.matches('.nav-item,a[href],#back')?'page':'tap');
    }
  },true);
  // The house, body panels and avatar have separate documents.
  document.addEventListener('load',event=>{
    const frame=event.target;
    if (!(frame instanceof HTMLIFrameElement) || !frame.matches('#stageFrame,.house-frame,.physio-page')) return;
    const doc=frame.contentDocument;
    if (!doc) return;
    doc.addEventListener('pointerdown',unlock,{capture:true,passive:true});
    doc.addEventListener('click',e=>{
      if(!e.isTrusted) return;
      if (e.target.closest('button:not(:disabled),[role=button],a[href]')) tone('tap');
      else if (frame.id==='stageFrame' && !document.body.classList.contains('sea-mode')) tone('glass',.85);
    },true);
  },true);
  const nav=document.getElementById('nav');
  nav.addEventListener('wheel',event=>{
    if (event.deltaX || !event.deltaY || nav.scrollWidth<=nav.clientWidth) return;
    event.preventDefault();
    nav.scrollLeft+=event.deltaY;
  },{passive:false});
  document.addEventListener('visibilitychange',()=>{
    if (document.hidden && ctx?.state==='running') ctx.suspend().catch(()=>{});
    else if (ctx && !document.hidden) unlock();
  });
})();
