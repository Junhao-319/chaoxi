'use strict';
(()=>{
  const reduced=matchMedia('(prefers-reduced-motion: reduce)');
  const paths={
    call:'M8 3H5a2 2 0 0 0-2 2c.5 8.4 7.6 15.5 16 16a2 2 0 0 0 2-2v-3l-5-2-2 2a16 16 0 0 1-6-6l2-2z',
    search:'M17 10.5a6.5 6.5 0 1 1-13 0 6.5 6.5 0 1 1 13 0M16 16l5 5',
    profile:'M16 8a4 4 0 1 1-8 0 4 4 0 1 1 8 0M4 21c0-8 16-8 16 0',
    bay:'M2 14q2-2 5 0t5 0 5 0 5 0M2 19q2-2 5 0t5 0 5 0 5 0M7 10a5 5 0 1 1 10 0',
    pause:'M8 5v14m8-14v14'
  };
  Tide.icon=(b,key)=>{
    const wrap=document.createElement('span');
    wrap.className='coast-icon';
    wrap.innerHTML='<svg width="18" height="18" viewBox="0 0 24 24" aria-hidden="true" stroke="currentColor" stroke-width="1.8" fill="none" stroke-linejoin="round" stroke-linecap="round"><path d="'+paths[key]+'"/></svg>';
    b.prepend(wrap);
  };
  const frame=document.getElementById('stageFrame');
  let lastRect, move, crossing, pass=0;
  reduced.addEventListener('change',()=>{
    if(reduced.matches){pass++;move?.cancel();crossing?.cancel();}
  });
  Tide.captureStage=()=>{
    lastRect=frame.getBoundingClientRect();
    crossing?.cancel();
  };
  Tide.move=(from,to)=>{
    move?.cancel();
    const id=++pass;
    if(!from || reduced.matches)return;
    const sign=from.offsetLeft<=to.offsetLeft ? 1 : -1;
    const v=document.getElementById('view');
    const axis=innerWidth<=720?'translateY':'translateX';
    move=v.animate([
      {opacity:.78,transform:axis+'('+sign*(innerWidth<=720?8:16)+'px) scale(.992)'},
      {opacity:1,transform:axis+'('+sign*-.6+'px)',offset:.78},
      {opacity:1,transform:'none'}
    ],{duration:210,easing:'cubic-bezier(.2,.74,.22,1)'});
    const before=lastRect;
    requestAnimationFrame(()=>{
      if(document.body.classList.contains("reading-mode") || id!==pass || !before?.width || innerWidth<=720)return;
      const after=frame.getBoundingClientRect();
      if(!after.width || Math.abs(after.left-before.left)<40)return;
      const dx=before.left+before.width/2-after.left-after.width/2;
      const dy=before.top+before.height/2-after.top-after.height/2;
      crossing=frame.parentElement.animate([
        {transform:'translate3d('+dx+'px,'+dy+'px,0) scale('+before.height/after.height+')'},
        {transform:'translate3d('+(-dx*.009)+'px,0,0)',offset:.82},
        {transform:'none'}
      ],{duration:250,easing:'cubic-bezier(.24,.71,.23,1)'});
    });
  };
  // Add momentum only to discrete mouse wheel steps. Precision trackpads retain native scrolling.
  let wheelFrame=0,velocity=0,scroller,clock;
  function halt(){cancelAnimationFrame(wheelFrame);wheelFrame=velocity=0;}
  function coast(t){
    const dt=Math.min(42,Math.max(1,t-clock));clock=t;
    const step=velocity*(1-Math.exp(-dt/54));
    scroller.scrollTop+=step;velocity-=step;
    if(Math.abs(velocity)<1 || !scroller.isConnected || reduced.matches)return halt();
    wheelFrame=requestAnimationFrame(coast);
  }
  document.addEventListener('wheel',e=>{
    if(e.ctrlKey||e.shiftKey||e.deltaX||e.defaultPrevented||reduced.matches||!e.deltaY)return;
    const s=e.target.closest('#view,.tide-menu,.tide-sheet');
    if(!s || e.target.closest('.chatwrap,textarea,input,.sea-scene,canvas,.gallery,[contenteditable]') ||
       s.scrollHeight<=s.clientHeight || getComputedStyle(s).overflowY==='hidden')return;
    if(e.deltaMode===0 && (Math.abs(e.deltaY)<95 || !Number.isInteger(e.deltaY)))return halt();
    if(s!==scroller || velocity*e.deltaY<0)halt();
    e.preventDefault();
    scroller=s;velocity=Math.max(-490,Math.min(490,velocity+e.deltaY*(e.deltaMode?32:1)));
    if(!wheelFrame){clock=performance.now();wheelFrame=requestAnimationFrame(coast);}
  },{passive:false});
  for(const ev of ['keydown','pointerdown','hashchange'])window.addEventListener(ev,halt,true);
})();

;(()=>{
  const root=document.documentElement, reduced=matchMedia('(prefers-reduced-motion: reduce)');
  Tide.quality=()=>{
    root.dataset.quality=localStorage.getItem('tide:quality')||'auto';
    dispatchEvent(new Event('qualitychange'));
  };
  Tide.quality();
  // Analytic damped spring, k=400, c=32, m=.9
  const a=32/(2*.9), w=Math.sqrt(400/.9-a*a);
  Tide.slider=(nav,selector)=>{
    let last,active;
    function update(){
      const item=nav.querySelector(selector);
      if(!item||item===last)return;
      const old=last?.getBoundingClientRect(), now=item.getBoundingClientRect();
      last=item;
      active?.cancel();
      if(!old||!now.width||reduced.matches)return;
      const frames=Array.from({length:43},(_,i)=>{
        const t=i/100, f=i===42?0:Math.exp(-a*t)*(Math.cos(w*t)+a/w*Math.sin(w*t));
        return {transform:'translate('+((old.left-now.left)*f)+'px,'+((old.top-now.top)*f)+'px) scaleX('+(1+(old.width/now.width-1)*f)+')'};
      });
      active=item.animate(frames,{duration:420,pseudoElement:'::before'});
    }
    new MutationObserver(update).observe(nav,{subtree:true,attributes:true,attributeFilter:['aria-current','aria-pressed']});
    update();
  };
  Tide.slider(document.querySelector('#nav'),'.nav-item.on');
  const reveal=new IntersectionObserver(entries=>{
    let index=0;
    for(const entry of entries)if(entry.isIntersecting){
      reveal.unobserve(entry.target);
      if(!reduced.matches)entry.target.animate([{opacity:0,transform:'translateY(12px)'},{opacity:1,transform:'none'}],
        {duration:220,delay:Math.min(6,index++)*40,fill:'backwards'});
    }
  });
  addEventListener('hashchange',()=>reveal.disconnect());
  Tide.appear=node=>reveal.observe(node);
})();
