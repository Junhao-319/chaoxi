'use strict';

var StarMap = (function () {
  const kinds = {
    memory: {label: '记忆', color: '124, 239, 222', angle: -2.43},
    diary: {label: '日记', color: '255, 201, 157', angle: -.62},
    qzone: {label: '说说', color: '183, 172, 255', angle: 1.4}
  };
  const turn = Math.PI * 2;
  let dispose = () => {};

  function random(seed) {
    return () => {
      seed = (Math.imul(1664525, seed) + 1013904223) >>> 0;
      return seed / 4294967296;
    };
  }

  function starSprite(color, diffraction = false) {
    const sprite = document.createElement('canvas');
    sprite.width = sprite.height = 64;
    const light = sprite.getContext('2d');
    const halo = light.createRadialGradient(32, 32, 0, 32, 32, 32);
    halo.addColorStop(0, '#fff');
    halo.addColorStop(.064, 'rgba(249, 253, 255, .97)');
    halo.addColorStop(.13, `rgba(${color}, .81)`);
    halo.addColorStop(.23, `rgba(${color}, .34)`);
    halo.addColorStop(.48, `rgba(${color}, .085)`);
    halo.addColorStop(1, `rgba(${color}, 0)`);
    light.fillStyle = halo;
    light.fillRect(0, 0, 64, 64);
    if (diffraction) {
      light.translate(32, 32);
      light.rotate(-.25);
      const streak = light.createLinearGradient(-30, 0, 30, 0);
      streak.addColorStop(0, `rgba(${color}, 0)`);
      streak.addColorStop(.34, `rgba(${color}, .24)`);
      streak.addColorStop(.5, 'rgba(230, 248, 255, .74)');
      streak.addColorStop(.66, `rgba(${color}, .24)`);
      streak.addColorStop(1, `rgba(${color}, 0)`);
      light.fillStyle = streak;
      light.fillRect(-30, -.65, 60, 1.3);
      light.rotate(Math.PI / 2);
      light.scale(.62, 1);
      light.fillRect(-30, -.65, 60, 1.3);
    }
    return sprite;
  }

  function mount(canvas, entries, detail, edges) {
    dispose();
    const ctx = canvas.getContext('2d');
    const wrap = canvas.parentElement;
    const nebula = wrap.querySelector('.star-nebula');
    const pointers = new Map();
    const enabled = new Set(Object.keys(kinds));
    const sprites = Object.fromEntries(Object.entries(kinds).map(([key, kind]) => [key, {
      small: starSprite(kind.color), bright: starSprite(kind.color, true)
    }]));
    const haze = ['167, 205, 255','226, 244, 255','255, 218, 164'].map(color => ({
      small: starSprite(color), bright: starSprite(color, true)
    }));
    const byId = new Map();
    let width, height, dpr, frame = 0, zoom = 1, panX = 0, panY = 0;
    let yaw = -.22, pitch = .21, yawSpeed = 0, pitchSpeed = 0;
    let selected = null, hover = null, gestureMoved = false, projected = [], focusKey = null;
    let gestureStart = null, lastDrag = 0;
    let nebulaTransform = '';

    // Stable local chains. They are display geometry only, never saved as memory links.
    const links=[];
    function connect(members,spread,limit){
      const nodes=members.map(e=>byId.get(e._id));
      const pair=[],parent=new Map(),degree=new Map();
      const root=n=>{
        let r=n;
        while(parent.has(r))r=parent.get(r);
        return r;
      };
      const add=(a,b,w=0)=>{
        const distance=Math.hypot(a.x-b.x,a.y-b.y,(a.z-b.z)*.48);
        if(distance<spread*1.32)pair.push({a,b,score:distance/(1+Math.min(2,w)*.48)});
      };
      if(members[0]?.kind==='memory')for(const e of edges){
        const a=byId.get(e.a),b=byId.get(e.b);
        if(a&&b&&a.entry.kind===b.entry.kind)add(a,b,e.w);
      }
      // Limit candidate work on large archives. Every selected star can still reveal its neighbours.
      const sample=nodes.length<=64?nodes:Array.from({length:64},(_,i)=>nodes[Math.floor(i*nodes.length/64)]);
      for(let i=0;i<sample.length;i++)for(let j=0;j<i;j++)add(sample[i],sample[j]);
      for(const {a,b} of pair.sort((a,b)=>a.score-b.score)){
        if(root(a)===root(b)||degree.get(a)===2||degree.get(b)===2)continue;
        parent.set(root(a),root(b));
        for(const v of [a,b])degree.set(v,(degree.get(v)||0)+1);
        links.push([a.entry,b.entry]);
        if(--limit===0)break;
      }
    }

    function layout() {
      links.length=0;
      byId.clear();
      const compact = width < 600;
      const categories = Object.keys(kinds).filter(key => enabled.has(key) && entries.some(entry => entry.kind === key));
      categories.forEach((key, group) => {
        const members = entries.filter(entry => entry.kind === key).sort((a, b) => b.weight - a.weight || a.t - b.t);
        const orbit = categories.length === 1 ? 0 : 1;
        const angle = compact ? -Math.PI / 2 + group * turn / categories.length : kinds[key].angle;
        const centerX = width * (.5 + Math.cos(angle) * (compact ? .24 : .28) * orbit);
        const centerY = height * (.49 + Math.sin(angle) * (compact ? .24 : .25) * orbit);
        const spread = Math.min(width * (compact ? .23 : .20), height * .24);
        members.forEach((entry, index) => {
          const radius = Math.sqrt(index / Math.max(1, members.length - 1)) * spread;
          const phase = index * 2.39996323 + group;
          byId.set(entry._id, {
            entry,
            x: centerX + Math.cos(phase) * radius,
            y: centerY + Math.sin(phase) * radius * .76,
            z: Math.sin(phase * 1.7) * spread * .58
          });
        });
        connect(members,spread,Math.floor((compact?18:36)/categories.length));
      });
      canvas.dataset.links=String(links.length);
    }

    const reduced = matchMedia('(prefers-reduced-motion: reduce)');
    const drift = random(1724);
    const field = Array.from({length: 255}, () => {
      const depth = drift();
      const luminosity = Math.pow(drift(), 4);
      return {
        phase: drift() * turn, orbit: .10 + drift() * .99,
        depth: (depth - .55) * .86, speed: .027 + drift() * .072 + depth * .032,
        brightness: .14 + luminosity * .72, radius: 2 + 7 * luminosity + depth * 2,
        sprite: haze[Math.floor(drift()*haze.length)][luminosity > .90 ? 'bright' : 'small']
      };
    });
    let lastFrame = 0, seconds = 0, paused = reduced.matches;

    function nextFrame(now) {
      frame = 0;
      const moving = !paused && !document.hidden;
      if (now - lastFrame >= 31 || !moving) {
        if (moving && pointers.size === 0) {
          yaw += yawSpeed;
          pitch = Math.max(-1.42, Math.min(1.42, pitch + pitchSpeed));
          yawSpeed *= .81;
          pitchSpeed *= .81;
        }
        if (moving && lastFrame) seconds += Math.min(70, now - lastFrame) / 1000;
        lastFrame = now;
        draw(seconds);
      }
      if (moving && !frame) frame = requestAnimationFrame(nextFrame);
    }

    function draw(seconds) {
      ctx.clearRect(0, 0, width, height);
      const orbitWidth = Math.min(width * .72, height * 1.2);
      const tilt = width < 620 ? -.87 : -.42;
      const cos = Math.cos(tilt), sin = Math.sin(tilt);
      const cy = Math.cos(yaw), sy = Math.sin(yaw), cp = Math.cos(pitch), sp = Math.sin(pitch);
      const cx = width/2, centerY = height/2;
      const focal = Math.max(width,height) * 1.28;
      function project(x,y,z) {
        const turnX = cx + (x-cx)*cy + z*sy;
        const depth = z*cy - (x-cx)*sy;
        const turnY = centerY + (y-centerY)*cp - depth*sp;
        const cameraZ = (y-centerY)*sp + depth*cp;
        const size = focal / Math.max(focal*.35, focal - cameraZ);
        return {x:cx+(turnX-cx)*size*zoom+panX, y:centerY+(turnY-centerY)*size*zoom+panY, size};
      }
      function projectNode(node) {
        const phase = node.x * .045 + node.y * .013;
        const t = seconds * .42 + phase;
        const amplitude = Math.min(19, width * .031);
        return {entry:node.entry,...project(node.x+Math.sin(t)*amplitude,
          node.y+Math.cos(t*.8)*amplitude*.7,node.z)};
      }
      if (focusKey) {
        const node = byId.get(focusKey);
        if (node) {
          const target = projectNode(node);
          panX += width * (width < 620 ? .5 : .43) - target.x;
          panY += height * .43 - target.y;
        }
        focusKey = null;
      }
      const transform = 'translate(' + (Math.sin(yaw) * 15 + Math.tanh(panX / width) * 13).toFixed(2) +
        'px,' + (Math.sin(pitch) * 12 + Math.tanh(panY / height) * 12).toFixed(2) + 'px) scale(1.16)';
      if (transform !== nebulaTransform) {
        nebula.style.transform = transform;
        nebulaTransform = transform;
      }
      const ring = Math.min(width*.42,height*.58);
      ctx.setLineDash([2,6]);
      [0.67,1,1.36].forEach((ratio,index) => {
        ctx.beginPath();
        for (let i=0;i<=72;i++) {
          const a = turn*i/72;
          const r = ring*ratio;
          const dot = project(cx+Math.cos(a)*r,centerY+Math.sin(a)*r*.36,Math.sin(a)*r*.47);
          if (i === 0) ctx.moveTo(dot.x,dot.y);
          else ctx.lineTo(dot.x,dot.y);
        }
        ctx.strokeStyle = index === 1 ? 'rgba(142,210,226,.17)' : 'rgba(142,177,221,.07)';
        ctx.lineWidth = 1;
        ctx.stroke();
      });
      ctx.setLineDash([]);
      for (const star of field) {
        const angle = star.phase + seconds * star.speed;
        const trackX = Math.cos(angle) * star.orbit * orbitWidth;
        const trackY = Math.sin(angle) * star.orbit * orbitWidth * .48 + star.depth * height;
        const {x,y,size} = project(width*.51+trackX*cos-trackY*sin, height*.49+trackX*sin+trackY*cos,
          Math.sin(angle)*star.orbit*orbitWidth*.37 + star.depth*height*.38);
        if (x < -22 || x > width+22 || y < -22 || y > height+22) continue;
        const radius = star.radius * Math.min(2,size) * Math.min(1.5,Math.sqrt(zoom));
        ctx.globalAlpha = Math.min(1,star.brightness * size * (.89 + .11 * Math.cos(star.phase + seconds*.65)));
        ctx.drawImage(star.sprite,x-radius,y-radius,radius*2,radius*2);
      }
      ctx.globalAlpha = 1;
      const screen = new Map();
      projected = Array.from(byId.values(), node => {
        const p = projectNode(node);
        screen.set(p.entry._id, p);
        return p;
      });
      const target=hover||selected, drawn=[];
      const reach=Math.min(width*.34,height*.36)*Math.min(1.6,Math.sqrt(zoom));
      const side=(a,b,c)=>(b.x-a.x)*(c.y-a.y)-(b.y-a.y)*(c.x-a.x);
      const line=(left,right,active)=>{
        const a=screen.get(left._id),b=screen.get(right._id);
        if(!a||!b||left.kind!==right.kind)return;
        const d=Math.hypot(a.x-b.x,a.y-b.y);
        if(d<12||d>=reach)return;
        if(drawn.some(([u,v])=>side(u,v,a)*side(u,v,b)<0&&side(a,b,u)*side(a,b,v)<0))return;
        const strength=Math.min(1,(reach-d)/(reach*.32),(d-12)/15);
        ctx.strokeStyle='rgba('+kinds[left.kind].color+','+strength*(active?.83:target?.105:.36)+')';
        ctx.lineWidth=active?1.35:.9;
        ctx.beginPath();ctx.moveTo(a.x,a.y);ctx.lineTo(b.x,b.y);ctx.stroke();
        drawn.push([a,b]);
      };
      if(target&&screen.has(target._id)){
        const a=screen.get(target._id);
        const near=projected.filter(b=>b.entry!==target&&b.entry.kind===target.kind)
          .map(b=>({entry:b.entry,d:Math.hypot(b.x-a.x,b.y-a.y)})).sort((a,b)=>a.d-b.d);
        for(const [l,r] of links)if(l===target||r===target)line(l,r,true);
        for(const {entry} of near){
          if(drawn.length>=2)break;
          if(!drawn.some(([u,v])=>u.entry===entry||v.entry===entry))line(target,entry,true);
        }
      }
      for(const [a,b] of links)if(a!==target&&b!==target)line(a,b,false);
      projected.sort((a,b) => a.size-b.size).forEach(({entry, x, y, size}) => {
        if (x < -60 || x > width+60 || y < -60 || y > height+60) return;
        const focus = entry === selected || entry === hover;
        const core = Math.min(6, 2 + entry.weight*.72) * (focus ? 1.24 : 1) * Math.min(1.7,size);
        const radius = core * (focus ? 7 : 6);
        const sprite = sprites[entry.kind][focus || entry.weight > 3.4 ? 'bright' : 'small'];
        ctx.drawImage(sprite, x-radius, y-radius, radius*2, radius*2);
        if (focus) {
          ctx.strokeStyle = `rgba(${kinds[entry.kind].color}, .57)`;
          ctx.beginPath();
          ctx.arc(x,y,core*2.15,0,turn);
          ctx.stroke();
        }
      });
    }

    function redraw() {
      if (!frame) frame = requestAnimationFrame(nextFrame);
    }
    function resize() {
      const bounds = canvas.getBoundingClientRect();
      width = bounds.width || 320;
      height = bounds.height || 480;
      dpr = Math.min(window.devicePixelRatio || 1, 2);
      canvas.width = Math.round(width*dpr);
      canvas.height = Math.round(height*dpr);
      ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
      layout();
      redraw();
    }

    function pick(x, y) {
      let best = null, distance = 22;
      for (const node of projected) {
        const current = Math.hypot(x-node.x, y-node.y);
        if (current < distance) { best = node.entry; distance = current; }
      }
      return best;
    }

    function select(entry) {
      selected = entry;
      detail.hidden = !entry;
      if (entry) {
        detail.querySelector('.star-type').textContent = [kinds[entry.kind].label, entry.day].filter(Boolean).join(' · ');
        detail.querySelector('.star-title').textContent = entry.title;
        detail.querySelector('.star-copy').textContent = entry.text || '这颗星没有正文。';
        detail.scrollTop = 0;
      }
      redraw();
    }

    function point(event) {
      const rect = canvas.getBoundingClientRect();
      return {x:event.clientX - rect.left, y:event.clientY - rect.top};
    }
    function zoomAt(factor, x = width/2, y = height/2) {
      const next = Math.min(4.5, Math.max(.55, zoom*factor));
      const ratio = next/zoom;
      panX = x-width/2 - (x-width/2-panX)*ratio;
      panY = y-height/2 - (y-height/2-panY)*ratio;
      zoom = next;
      redraw();
    }
    function reset() {
      focusKey = null;
      zoom = 1;
      panX = panY = yawSpeed = pitchSpeed = 0;
      yaw = -.22; pitch = .21;
      redraw();
    }

    function down(event) {
      if (event.button !== 0) return;
      if (pointers.size === 0) {
        gestureMoved = false;
        yawSpeed = pitchSpeed = 0;
        gestureStart = point(event);
      } else {
        gestureMoved = true;
      }
      pointers.set(event.pointerId, point(event));
      canvas.setPointerCapture(event.pointerId);
    }
    function move(event) {
      const p = point(event), previous = pointers.get(event.pointerId);
      if (!previous) {
        hover = pick(p.x, p.y);
        canvas.style.cursor = hover ? 'pointer' : '';
        redraw();
        return;
      }
      const other = Array.from(pointers).find(([id]) => id !== event.pointerId);
      if (other) {
        const anchor = other[1];
        const distance = Math.hypot(previous.x-anchor.x, previous.y-anchor.y);
        if (distance > 1) {
          zoomAt(Math.hypot(p.x-anchor.x,p.y-anchor.y)/distance,(previous.x+anchor.x)/2,(previous.y+anchor.y)/2);
          panX += (p.x-previous.x)/2;
          panY += (p.y-previous.y)/2;
        }
        gestureMoved = true;
      } else {
        if (!gestureMoved && gestureStart && Math.hypot(p.x-gestureStart.x,p.y-gestureStart.y) < (event.pointerType==='touch'?10:5)) return;
        gestureMoved = true;
        const dx = p.x-previous.x, dy = p.y-previous.y;
        lastDrag = performance.now();
        if (event.shiftKey) {
          panX += dx;
          panY += dy;
        } else {
          yawSpeed = dx * .0021;
          pitchSpeed = dy * .0018;
          yaw += dx * .009;
          pitch = Math.max(-1.42,Math.min(1.42,pitch + dy*.008));
        }
      }
      pointers.set(event.pointerId, p);
      redraw();
    }
    function up(event) {
      if (!pointers.delete(event.pointerId))return;
      if (event.type !== 'pointerup' || performance.now()-lastDrag > 110) yawSpeed=pitchSpeed=0;
      if (gestureMoved || event.type !== 'pointerup')return;
      const p = point(event);
      if(gestureStart&&Math.hypot(p.x-gestureStart.x,p.y-gestureStart.y)>(event.pointerType==='touch'?10:5))return;
      select(pick(p.x,p.y));
    }
    function wheel(event) {
      event.preventDefault();
      const p = point(event);
      const pixels = event.deltaY * (event.deltaMode === 1 ? 16 : event.deltaMode === 2 ? height : 1);
      zoomAt(Math.exp(-Math.max(-190,Math.min(190,pixels))/530),p.x,p.y);
    }

    const listeners = new AbortController();
    const on = (target, type, handler, options = {}) =>
      target.addEventListener(type, handler, {...options, signal:listeners.signal});
    on(canvas,'pointerdown',down);
    on(canvas,'pointermove',move);
    on(canvas,'pointerup',up);
    on(canvas,'pointercancel',up);
    on(canvas,'lostpointercapture',up);
    on(canvas,'pointerleave',() => { hover = null; redraw(); });
    on(canvas,'wheel',wheel,{passive:false});
    on(canvas,'keydown',event => {
      const steps = {ArrowLeft:[35,0],ArrowRight:[-35,0],ArrowUp:[0,35],ArrowDown:[0,-35]};
      if (steps[event.key]) {
        const [dx,dy] = steps[event.key];
        if (event.shiftKey) { panX += dx; panY += dy; }
        else { yaw += dx*.007; pitch = Math.max(-1.42,Math.min(1.42,pitch+dy*.006)); }
        redraw();
      } else if (event.key === '+' || event.key === '=') zoomAt(1.25);
      else if (event.key === '-') zoomAt(.8);
      else if (event.key === '0') reset();
      else if (event.key === 'Escape') select(null);
      else if (event.key === 'Enter') {
        const list = Array.from(byId.values(), node => node.entry);
        select(list[(list.indexOf(selected)+1)%list.length]);
      } else return;
      event.preventDefault();
    });

    wrap.querySelectorAll('[data-star-kind]').forEach(button => on(button,'click',() => {
      const kind = button.dataset.starKind;
      if (enabled.has(kind)) enabled.delete(kind);
      else enabled.add(kind);
      button.setAttribute('aria-pressed', String(enabled.has(kind)));
      if (selected && !enabled.has(selected.kind)) select(null);
      hover = null;
      layout();
      reset();
    }));
    on(wrap.querySelector('[data-zoom-in]'),'click',() => zoomAt(1.25));
    on(wrap.querySelector('[data-zoom-out]'),'click',() => zoomAt(.8));
    on(wrap.querySelector('[data-reset]'),'click',reset);
    on(detail.querySelector('button'),'click',() => select(null));
    const motion = wrap.querySelector('[data-motion]');
    function setPaused(value) {
      paused = value;
      motion.textContent = paused ? '播放星流' : '暂停星流';
      motion.setAttribute('aria-pressed', String(paused));
      lastFrame = 0;
      redraw();
    }
    on(motion,'click',() => setPaused(!paused));
    on(document,'visibilitychange',() => { lastFrame = 0; redraw(); });
    on(reduced,'change',() => setPaused(reduced.matches));
    setPaused(reduced.matches);
    const observer = new ResizeObserver(resize);
    observer.observe(canvas);
    resize();
    dispose = () => {
      observer.disconnect();
      listeners.abort();
      cancelAnimationFrame(frame);
    };
    return function focus(entry) {
      if (!enabled.has(entry.kind)) {
        enabled.add(entry.kind);
        wrap.querySelector('[data-star-kind="'+entry.kind+'"]').setAttribute('aria-pressed','true');
        layout();
      }
      yawSpeed = pitchSpeed = 0;
      focusKey = entry._id;
      select(entry);
    };
  }

  mount.stop = () => { dispose(); dispose = () => {}; };
  return mount;
})();
