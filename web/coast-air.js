// A single local clock per visible weather surface. All distances in CSS pixels.
(()=>{
  const motion=matchMedia('(prefers-reduced-motion: reduce)');
  const surfaces=new Map();
  function install(layer){
    const scene=layer.closest('.sea-scene');
    const canvas=document.createElement('canvas');
    canvas.setAttribute('aria-hidden','true');
    layer.append(canvas);
    const ctx=canvas.getContext('2d');
    const drops=[],rings=[];
    let priorAir;
    let w,h,frame=0,prev=0,time=0;
    const poster=scene?.querySelector('.sea-poster');
    let meteors=[],mask,maskKey='';
    function sky(event){meteors=event.detail;wake();}
    scene?.addEventListener('bay-sky',sky);
    // Sample the actual painting only on light changes. Alpha represents open sky.
    function skyMask(light){
      if(!poster)return null;
      const key=poster.currentSrc+light;
      if(maskKey===key)return mask;
      if(!poster.naturalWidth||!poster.complete)return null;
      const map=document.createElement('canvas');
      map.width=512;map.height=288;
      const g=map.getContext('2d',{willReadFrequently:true});
      g.drawImage(poster,0,0,512,288);
      let pixels;
      try{pixels=g.getImageData(0,0,512,288);}catch{return null;}
      const a=pixels.data;
      for(let i=0;i<a.length;i+=4){
        const u=(i/4%512)/512,v=Math.floor(i/2048)/288;
        const opacity=light==='night'?(a[i+1]-20)/45:
          light==='day'?(a[i]-42)/160:light==='sunset'?(a[i]-45)/115:(a[i]-135)/115;
        const blocked=v>.455||(u<.13&&v>.13+.52*u)||(u<.27&&v>.338+.62*(u-.13))||
          (Math.abs(u-.157)<.022&&v>.235);
        a[i+3]=blocked?0:255*(1-Math.min(.54,Math.max(0,opacity)*.42))*Math.min(1,(.455-v)*11);
      }
      g.putImageData(pixels,0,0);
      maskKey=key;mask=map;return map;
    }
    function nightSky(dt,cx,cy,air,light){
      if(!meteors.length)return;
      const map=skyMask(light);
      const opacity=(light==='night'?1:light==='day'?.43:.72)*(air==='rain'?.45:air==='snow'?.52:air==='cloud'?.68:1);
      const horizon=h*(.5-.017/cy);
      ctx.save();
      for(let i=meteors.length-1;i>=0;i--){
        const m=meteors[i];
        m.life+=dt;
        const t=m.life,scale=Math.min(w,h*1.74);
        m.x=m.startX*w+m.vx*t*scale;
        m.y=m.startY*h+m.vy*t*scale;
        if(t>=m.maxLife||m.y>=horizon||m.x>w+scale*.2||m.x<0){meteors.splice(i,1);continue;}
        const fade=Math.sin(Math.PI*t/m.maxLife)*Math.min(1,(horizon-m.y)/(.12*h));
        const tail=Math.min(t,m.wish?.5:.32)*scale;
        const x=m.x-m.vx*tail,y=m.y-m.vy*tail;
        const gradient=ctx.createLinearGradient(0,0,Math.hypot(x-m.x,y-m.y),0);
        gradient.addColorStop(0,m.wish?'#ffdfa2':'#fff8e4');
        gradient.addColorStop(.22,m.wish?'#f7cf8fb0':'#c9dbefa6');
        gradient.addColorStop(1,'#b7cadf00');
        const radius=m.bright?1.05:.63;
        ctx.save();
        ctx.translate(m.x,m.y);ctx.rotate(Math.atan2(y-m.y,x-m.x));
        const length=Math.hypot(x-m.x,y-m.y);
        ctx.fillStyle=gradient;
        for(const width of [6,2.6,1]){
          ctx.globalAlpha=opacity*fade*(width===1?.94:width===6?.052:.17);
          ctx.beginPath();ctx.moveTo(0,-radius*width);
          ctx.lineTo(length,0);ctx.lineTo(0,radius*width);ctx.fill();
        }
        ctx.restore();
        ctx.globalAlpha=opacity*fade;
        
        const r=(m.wish?10:m.bright?6:4)*(.7+.3*opacity);
        const core=ctx.createRadialGradient(m.x,m.y,0,m.x,m.y,r);
        core.addColorStop(0,'#fffef4');core.addColorStop(.2,m.wish?'#ffd492':'#f0f4fa');
        core.addColorStop(1,m.wish?'#ffcf7500':'#cad6e000');
        ctx.fillStyle=core;ctx.fillRect(m.x-r,m.y-r,2*r,2*r);
        m.visible=fade>.05;
      }
      // Clip only the sky pass, before precipitation or surface ripples are painted.
      ctx.globalAlpha=1;ctx.globalCompositeOperation='destination-in';
      if(map)ctx.drawImage(map,w*.157*(1-1/cx),h*.5*(1-1/cy),w/cx,h/cy);
      ctx.restore();
    }
    function size(){
      w=layer.clientWidth;h=layer.clientHeight;
      const k=Math.min(devicePixelRatio,1.4,Math.sqrt(1600000/Math.max(1,w*h)));
      canvas.width=w*k;canvas.height=h*k;
      canvas.style.width=w+'px';canvas.style.height=h+'px';
      ctx.setTransform(k,0,0,k,0,0);
      drops.length=rings.length=0;wake();
    }
    function ripple(x,y,strength){
      if(rings.length>=38)rings.shift();
      rings.push({x,y,strength,t:0});
    }
    function impact({detail:d}){
      if(motion.matches||!d||![d.x,d.y,d.strength].every(Number.isFinite)||d.x<0||d.x>1||d.y<0||d.y>1)return;
      ripple(w*d.x,h*d.y,Math.min(1,Math.max(0,d.strength)));wake();
    }
    scene?.addEventListener('bay-impact',impact);
    function wake(){
      if(frame||!w||!h||document.hidden)return;
      frame=requestAnimationFrame(draw);
    }
    function draw(now){
      frame=0;
      const air=document.documentElement.dataset.air;
      const rain=air==='rain',snow=air==='snow';
      const paused=motion.matches||scene?.dataset.motion==='paused';
      if(!paused&&now-prev<(rain||snow||rings.length||meteors.length?15:32)){wake();return;}
      const dt=paused?0:Math.min(.05,(now-prev)*.001);
      prev=now;time+=dt;
      ctx.clearRect(0,0,w,h);
      if(priorAir!==air){drops.length=0;priorAir=air;}
      const count=rain||snow?Math.min(620,Math.round(w*h/(rain?2050:3700))):0;
      const wind=(-.14+.06*Math.sin(time*.78)+.045*Math.sin(time*1.6))*
        (scene?.querySelector('[data-sea-wind]')?.getAttribute('aria-pressed')==='true'?1.7:1);
      const random=Math.random;
      const aspect=poster?.naturalWidth/poster?.naturalHeight||16/9;
      const cx=Math.min(1,w/h/aspect),cy=Math.min(1,h/w*aspect);
      const photoY=y=>(y-.5)*cy+.5;
      const light=document.documentElement.dataset.light;
      if(scene)nightSky(dt,cx,cy,air,light);
      function surface(x,y){
        const u=(x/w-.157)*cx+.157,v=photoY(y/h);
        if(u<.127&&v>.14+.54*u||Math.abs(u-.157)<.021&&v>.24||u<.228&&v>.374)return 'shore';
        if(v<.483)return 'sky';
        if(u<.34&&v>.48&&v<.635-u*.45||v>.97||v>.88&&u<.23||v>.91&&u>.74)return 'shore';
        return 'water';
      }
      ctx.lineCap='round';
      ctx.fillStyle=ctx.strokeStyle=light==='sunset'?'#ffdfc2':light==='night'?'#bad5ed':'#f1f7fa';
      if(drops.length>count)drops.length=count;
      for(let i=0;i<count;i++){
        let d=drops[i];
        if(!d||d.y>d.end||d.x< -12||d.x>w+12){
          if(d&&rain&&scene&&d.y>d.end&&surface(d.x,d.end)==='water'&&random()<.38)ripple(d.x,d.end,.10+.16*d.depth);
          const depth=random()**1.5;
          drops[i]=d={x:random()*w,y:d?-16:random()*h*(.52+.47*depth),depth,end:h*(.52+.47*depth),phase:random()*6.28};
        }
        const z=d.depth;
        const speed=(rain?410+520*z:22+42*z)*(.91+.14*Math.cos(d.phase));
        const vx=rain?wind*speed:wind*98+Math.sin(d.phase+time*(.6+z))*19;
        d.y+=dt*speed;d.x+=dt*vx;
        if(scene&&surface(d.x,d.y)==='shore'&&z<.72)continue;
        ctx.globalAlpha=((rain?.085:.23)+z*(rain?.24:.51))*Math.min(1,(d.end-d.y+14)/14);
        if(d.y>d.end)continue;
        ctx.beginPath();
        if(rain){
          ctx.lineWidth=.38+z*.72;
          ctx.moveTo(d.x,d.y);ctx.lineTo(d.x-vx*(.008+.009*z),d.y-speed*(.008+.009*z));ctx.stroke();
        }else{
          const r=.45+z*z*1.6;
          ctx.arc(d.x,d.y,r,0,Math.PI*2);ctx.fill();
          if(z>.53){
            ctx.globalAlpha*=.17;ctx.beginPath();ctx.arc(d.x,d.y,r*1.85,0,Math.PI*2);ctx.fill();
          }
        }
      }
      for(let i=rings.length-1;i>=0;i--){
        const r=rings[i],s=r.strength;
        r.t+=dt/(.36+.69*s);
        if(r.t>=1){rings.splice(i,1);continue;}
        const spread=1-(1-r.t)**2;
        ctx.lineWidth=.6+.55*s;
        for(let j=0;j<3;j++){
          const radius=(8+48*s)*(spread-j*.17);
          if(radius<1)continue;
          ctx.globalAlpha=(.11+.40*s)*(1-r.t)**1.6;
          ctx.beginPath();ctx.ellipse(r.x,r.y,radius,radius*(.10+.18*r.y/h),0,j*.8,5.8+j*.8);ctx.stroke();
        }
        if(s>.5&&r.t<.37)for(let j=-3;j<=3;j++){
          const f=r.t/.37;
          ctx.globalAlpha=(1-f)*.74;
          ctx.beginPath();ctx.arc(r.x+j*f*9,r.y-(12+7*Math.cos(j*4))*4*f*(1-f)*s,1.25-f,0,7);ctx.fill();
        }
      }
      ctx.globalAlpha=1;
      if(!paused&&(count||rings.length||meteors.length))wake();
    }
    const resize=new ResizeObserver(size);resize.observe(layer);
    const changed=new MutationObserver(wake);
    if(scene)changed.observe(scene,{attributes:true,attributeFilter:['data-motion']});
    return {wake,dispose(){
      cancelAnimationFrame(frame);resize.disconnect();changed.disconnect();
      scene?.removeEventListener('bay-impact',impact);
      scene?.removeEventListener('bay-sky',sky);
    }};
  }
  function sync(){
    for(const [layer,s] of surfaces)if(!layer.isConnected){s.dispose();surfaces.delete(layer);}
    for(const layer of document.querySelectorAll('.weather-layer')){
      if(!surfaces.has(layer))surfaces.set(layer,install(layer));
      surfaces.get(layer).wake();
    }
  }
  new MutationObserver(records=>{
    if(records.some(r=>[...r.addedNodes,...r.removedNodes].some(n=>n.nodeType===1&&(n.matches('.weather-layer')||n.querySelector('.weather-layer')))))sync();
  }).observe(document.body,{childList:true,subtree:true});
  new MutationObserver(sync).observe(document.documentElement,{attributes:true,attributeFilter:['data-air','data-light']});
  document.addEventListener('visibilitychange',sync);motion.addEventListener('change',sync);sync();
})();
