'use strict';

var StarMap = (function () {
  const kinds = {
    memory: {label: '记忆', color: '232, 195, 122', angle: -2.43},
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
    halo.addColorStop(.08, `rgba(${color}, .98)`);
    halo.addColorStop(.18, `rgba(${color}, .86)`);
    halo.addColorStop(.32, `rgba(${color}, .38)`);
    halo.addColorStop(.55, `rgba(${color}, .11)`);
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
    const hint = document.createElement('div');
    hint.className = 'star-hint';
    hint.hidden = true;
    wrap.append(hint);
    let camera = null, pointed = null;
    function moveCamera(to) {
      camera = {from:{zoom,panX,panY}, to, start:performance.now()};
      redraw();
    }
    function advance(now) {
      if (!camera) return;
      const {from,to,start} = camera;
      const t = reduced.matches ? 1 : Math.min(1, Math.max(0,now-start)/420);
      const mix = t===1?1:1-Math.exp(-7.47*t)*(Math.cos(4.75*t)+1.57*Math.sin(4.75*t));
      zoom = Math.max(.6,Math.min(2.2,from.zoom + (to.zoom-from.zoom)*mix));
      panX = from.panX + (to.panX-from.panX)*mix;
      panY = from.panY + (to.panY-from.panY)*mix;
      if (t === 1) camera = null;
    }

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
    const field = Array.from({length: 140}, () => {
      const depth = drift();
      const luminosity = Math.pow(drift(), 4);
      return {
        phase: drift() * turn, orbit: .10 + drift() * .99,
        depth: (depth - .55) * .86, speed: .006 + drift() * .01 + depth * .005,
        brightness: .10 + luminosity * .32, radius: 1 + 3 * luminosity + depth,
        sprite: haze[Math.floor(drift()*haze.length)][luminosity > .90 ? 'bright' : 'small']
      };
    });
    let lastFrame = 0, seconds = 0, paused = reduced.matches;

    function nextFrame(now) {
      frame = 0;
      const power = document.documentElement.dataset.power;
      if (document.hidden || power === 'fullscreen') return;
      const moving = !paused;
      const interactive = camera || pointers.size || focusKey;
      if (interactive || !lastFrame || now - lastFrame >= (power === 'battery' ? 65 : 31) || !moving) {
        if (moving && pointers.size === 0) {
          yaw += yawSpeed;
          pitch = Math.max(-1.42, Math.min(1.42, pitch + pitchSpeed));
          yawSpeed *= .92;
          pitchSpeed *= .92;
        }
        if (moving && lastFrame) seconds += Math.min(70, now - lastFrame) / 1000;
        lastFrame = now;
        advance(now);
        draw(seconds);
      }
      if ((moving || camera) && !frame) frame = requestAnimationFrame(nextFrame);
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
        return {entry:node.entry,...project(node.x,node.y,node.z)};
      }
      if (focusKey) {
        const node = byId.get(focusKey);
        if (node) {
          const target = projectNode(node);
          const compact = width < 620;
          const x = width * (compact ? .5 : .4), y = height * (compact ? .30 : .43);
          moveCamera({zoom,panX:panX+x-target.x,panY:panY+y-target.y});
          if (reduced.matches) advance(0);
        }
        focusKey = null;
      }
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
      hover = pointed && !camera && !pointers.size ? pick(pointed.x,pointed.y) : null;
      const label = hover && hover !== selected ? hover : null;
      if (hint.hidden !== !label) hint.hidden = !label;
      if (label) {
        const star = screen.get(label._id);
        const text = [label.title, label.day].filter(Boolean).join(' · ');
        if (hint.textContent !== text) hint.textContent = text;
        hint.style.left = Math.min(width-8-hint.offsetWidth,Math.max(8,star.x+16))+'px';
        hint.style.top = (star.y < 108 ? star.y+20 : star.y-hint.offsetHeight-16)+'px';
      }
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
        ctx.strokeStyle='rgba('+kinds[left.kind].color+','+strength*(active ? .52 : target ? .09 : .23)+')';
        ctx.lineWidth=active ? 1.1 : .85;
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
      projected.sort((a,b) => Number(a.entry === target)-Number(b.entry === target) || a.size-b.size);
      for (const {entry,x,y,size} of projected) {
        if (x < -48 || x > width+48 || y < -48 || y > height+48) continue;
        const focus = entry === selected || entry === hover;
        const depth = Math.min(1.32,Math.max(.72,1+(size-1)*2));
        const important=entry.kind==='memory' && entry.weight>=3;
        const core=(important?5:3)*(entry===hover?1.6:1);
        const radius = important?24:core*3.4;
        ctx.globalAlpha = focus ? 1 : Math.min(1,depth*.93) * (target ? .78 : 1);
        ctx.drawImage(sprites[entry.kind][focus ? 'bright' : 'small'], x-radius,y-radius,radius*2,radius*2);
        ctx.beginPath();
        ctx.arc(x,y,core,0,turn);
        ctx.fillStyle = important?'#E8C37A':'#B9E1FF';
        ctx.lineWidth = 1.5;
        ctx.strokeStyle = '#09152ba8';
        ctx.stroke(); ctx.fill();
        if (focus) {
          ctx.lineWidth = 1.25;
          ctx.strokeStyle = entry === selected ? '#ffdb99' : '#fff6e8';
          ctx.beginPath();
          ctx.arc(x,y,core+7,0,turn);
          ctx.stroke();
        }
      }
      ctx.globalAlpha = 1;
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
      camera = null;
      if (selected) focusKey = selected._id;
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
        detail.querySelector('.star-copy').textContent = entry.text || '';
        detail.querySelector('details')?.remove();
        const end = recordDay(entry.day) || recordDay(entry.t);
        if (end) {
          const history = document.createElement('details');
          const summary = document.createElement('summary');
          summary.textContent = '查看这一天及此前 27 天的记录';
          history.append(summary);
          history.ontoggle = () => {
            if (!history.open || history.childElementCount > 1) return;
            const records = entries.filter(e => e.kind === entry.kind)
              .map(e => ({day:recordDay(e.day)||recordDay(e.t),count:1}));
            history.append(activityChart(kinds[entry.kind].label,records,28,end));
          };
          detail.append(history);
        }
        detail.scrollTop = 0;
      }
      redraw();
    }

    function point(event) {
      const rect = canvas.getBoundingClientRect();
      return {x:event.clientX - rect.left, y:event.clientY - rect.top};
    }
    function zoomAt(factor, x = width/2, y = height/2, direct = false) {
      const base = camera?.to || {zoom,panX,panY};
      const next = Math.min(2.2, Math.max(.6, base.zoom*factor));
      const ratio = next/base.zoom;
      const px = (x-width/2)*(1-ratio) + base.panX*ratio;
      const py = (y-height/2)*(1-ratio) + base.panY*ratio;
      if (direct) {
        camera = null; zoom = next; panX = px; panY = py;
        redraw();
      } else moveCamera({zoom:next,panX:px,panY:py});
    }
    function reset() {
      camera = pointed = focusKey = null;
      zoom = 1;
      panX = panY = yawSpeed = pitchSpeed = 0;
      yaw = -.22; pitch = .21;
      redraw();
    }

    function down(event) {
      if (event.button !== 0) return;
      if (pointers.size === 0) {
        camera = pointed = null;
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
        pointed = p;
        canvas.style.cursor = pick(p.x,p.y) ? 'pointer' : '';
        redraw();
        return;
      }
      const other = Array.from(pointers).find(([id]) => id !== event.pointerId);
      if (other) {
        const anchor = other[1];
        const distance = Math.hypot(previous.x-anchor.x, previous.y-anchor.y);
        if (distance > 1) {
          zoomAt(Math.hypot(p.x-anchor.x,p.y-anchor.y)/distance,(previous.x+anchor.x)/2,(previous.y+anchor.y)/2,true);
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
    on(canvas,'pointerleave',() => { pointed = null; redraw(); });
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
        if (list.length) focus(list[(list.indexOf(selected)+1)%list.length]);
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
    on(window,'tide-display',() => { lastFrame = 0; redraw(); });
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
      hint.remove();
    };
    return focus;
    function focus(entry) {
      camera = pointed = null;
      if (!enabled.has(entry.kind)) {
        enabled.add(entry.kind);
        wrap.querySelector('[data-star-kind="'+entry.kind+'"]').setAttribute('aria-pressed','true');
        layout();
      }
      yawSpeed = pitchSpeed = 0;
      focusKey = entry._id;
      select(entry);
    }
  }

  mount.stop = () => { dispose(); dispose = () => {}; };
  return mount;
})();
