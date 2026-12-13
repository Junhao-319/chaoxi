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
      {opacity:.48,transform:axis+'('+sign*(innerWidth<=720?14:34)+'px) scale(.992)'},
      {opacity:1,transform:axis+'('+sign*-1.8+'px)',offset:.78},
      {opacity:1,transform:'none'}
    ],{duration:230,easing:'cubic-bezier(.2,.74,.22,1)'});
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
  let active,box,task=0,px,py;
  function reset(){
    cancelAnimationFrame(task);task=0;
    active?.classList.remove('following');active=null;
  }
  document.addEventListener('pointermove',e=>{
    if(e.pointerType!=='mouse'||reduced.matches||e.buttons)return reset();
    const b=e.target.closest('.abtn,#csend,.shore-play,.sea-send,.tide-sheet .accent,.cq,.cemo');
    if(active!==b){
      reset();
      if(!b || b.disabled)return;
      active=b;box=b.getBoundingClientRect();b.classList.add('following');
    }
    if(!active)return;
    px=e.clientX-box.left;py=e.clientY-box.top;
    if(!task)task=requestAnimationFrame(()=>{
      task=0;
      if(!active)return;
      active.style.setProperty('--dx',((px/box.width-.5)*5).toFixed(1)+'px');
      active.style.setProperty('--dy',((py/box.height-.5)*4).toFixed(1)+'px');
      active.style.setProperty('--shine',Math.round(px)+'px '+Math.round(py)+'px');
    });
  },{passive:true});
  window.addEventListener('blur',reset);
  document.addEventListener('pointerleave',reset);
  document.addEventListener('pointerdown',reset,true);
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
// Anchor a short reflection to the actual contact point, even when navigation replaces the control.
(()=>{
 const reduce=matchMedia('(prefers-reduced-motion: reduce)');
 document.addEventListener('click',e=>{
   const b=e.target.closest('button:not(:disabled),a[href],[role=button]');
   if(!b||!e.isTrusted||reduce.matches||b.matches('.ctm,.creact,.cspeak')||!b.isConnected)return;
   const r=b.getBoundingClientRect(),x=e.detail?e.clientX:r.left+r.width/2,y=r.bottom-2;
   const flare=document.createElement('span');
   flare.className='tide-contact';flare.setAttribute('aria-hidden','true');
   flare.style.left=x+'px';flare.style.top=y+'px';
   (b.closest('dialog[open]')||document.body).append(flare);
   for(let i=0;i<6;i++){
     const grain=document.createElement('i'),theta=(i+.5)*Math.PI/6,dist=10+Math.random()*13;
     flare.append(grain);
     grain.animate([{opacity:1,transform:'scale(.5)'},{opacity:1,offset:.24},{opacity:0,transform:'translate('+Math.cos(theta)*dist+'px,'+(Math.sin(theta)*dist)+'px) scale(.25)'}],{duration:380+Math.random()*220,easing:'cubic-bezier(.1,.62,.33,1)'});
   }
   setTimeout(()=>flare.remove(),620);
 },true);
})();
