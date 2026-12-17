'use strict';
/* 潮汐 · 界面 */

var API = 'api/';
var view = document.getElementById('view');
var ttl = document.getElementById('ttl');
var sub = document.getElementById('sub');
var backBtn = document.getElementById('back');
var navEl = document.getElementById('nav');
var netEl = document.getElementById('netstat');
var actions = document.getElementById('actions');

var cache = {};
var reads = new Map();
var netState = '';

var NAV = [
  { key: 'chat', name: '聊天' },
  { key: 'physio', name: '生理面板' },
  { key: 'star', name: '记忆星图' },
  { key: 'house', name: '小鱼丸的家' },
  { key: 'sea', name: '看海' },
  { key: 'overview', name: '概览' },
  { key: 'timeline', name: '时间线' },
  { key: 'diary', name: '日记本' },
  { key: 'album', name: '画册' },
  { key: 'wardrobe', name: '衣柜' },
  { key: 'life', name: '生命' },
  { key: 'console', name: '控制台' },
  { key: 'qzone', name: '说说' },
  { sep: 1 },
  { key: 'about', name: '关于' }
];

/* ---------------- 基础 ---------------- */
function el(tag, cls, txt) {
  var d = document.createElement(tag);
  if (cls) d.className = cls;
  if (txt != null) d.textContent = txt;
  return d;
}
function esc(s) {
  return String(s == null ? '' : s)
    .replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;');
}
function setNet(st) {
  if (st === netState) return;
  netState = st;
  netEl.className = 'netstat ' + st;
  netEl.title=st==='live'?'已连上她的服务器':st==='cache'?'离线 · 显示上次的数据':'连接中…';
  netEl.setAttribute('role','status');
  netEl.setAttribute('aria-label',netEl.title);
  netEl.replaceChildren(el('span','dot'),el('span','status-label',netEl.title));
}
function rememberRead(path, data) {
  cache[path] = data;
  try { localStorage.setItem('fb:' + path, JSON.stringify(data)); } catch (e) {}
  return data;
}
function forgetReads(paths) {
  paths.forEach(function (path) {
    delete cache[path];
    reads.delete(path);
  });
}
function storedRead(path) {
  try { return JSON.parse(localStorage.getItem('fb:' + path)); } catch (e) { return null; }
}
function get(path, force) {
  var previous = reads.get(path);
  if (previous && previous.cache === cache) return previous.promise;
  if (!force && cache[path]) return Promise.resolve(cache[path]);
  var request = { cache: cache };
  function stale() { return request.cache !== cache || reads.get(path) !== request; }
  request.promise = fetch(API + path, { cache: 'no-store', signal:AbortSignal.timeout(8000) })
    .then(async function (r) {
      if (!r.ok) throw new Error(r.status);
      return {data:await r.json(),source:r.headers.get('X-Source')};
    }).then(function (result) {
      if (stale()) return get(path);
      setNet(result.source === 'cache' ? 'cache' : 'live');
      return rememberRead(path, result.source === 'cache' ? storedRead(path) || result.data : result.data);
    }, function (error) {
      if (stale()) return get(path);
      setNet('cache');
      var backup = storedRead(path);
      if (backup) return rememberRead(path, backup);
      throw error;
    }).finally(function () {
      if (reads.get(path) === request) reads.delete(path);
    });
  reads.set(path, request);
  return request.promise;
}
function listSkeleton(n, kind) {
  var box = document.createElement('div');
  box.className = 'lskeleton';
  for (var i = 0; i < (n || 4); i++) {
    var c = document.createElement('div');
    c.className = 'skel-card';
    if (kind === 'grid') {
      c.style.height = '104px';
      c.style.width = 'calc(33.3% - 8px)';
      c.style.display = 'inline-block';
      c.style.margin = '0 8px 8px 0';
    } else {
      c.style.height = (i % 2 ? 62 : 84) + 'px';
      c.style.marginBottom = '10px';
    }
    box.appendChild(c);
  }
  return box;
}

function loadingList(n, kind) {
  view.innerHTML = '';
  view.appendChild(listSkeleton(n, kind));
}

function loading() {
  view.innerHTML = '<div class="loading"><div class="spin"></div>正在翻她的抽屉…</div>';
}
function head(t, s, showBack) {
  ttl.textContent = t;
  delete sub.dataset.outfitCurrent;
  sub.removeAttribute('title');
  sub.textContent = s || '';
  backBtn.hidden = !showBack;
}
function setActions(list) {
  actions.innerHTML = '';
  var sb = el('button', 'abtn', '搜索');
  sb.setAttribute('aria-label', '搜索');
  sb.title='搜索';
  sb.onclick = function () {
    if (document.body.classList.contains('chat-mode')) chatSearch();
    else location.hash = '#/search';
  };
  Tide.icon(sb,'search');
  actions.appendChild(sb);
  (list || []).forEach(function (a) {
    var b = el('button', 'abtn', a.label);
    b.onclick = a.on;
    if(a.label==='资料')Tide.icon(b,'profile');
    actions.appendChild(b);
  });
}

/* ---------------- 导航 ---------------- */
function buildNav() {
  navEl.innerHTML = '';
  var paths={
    home:'M3 20h18M6 20l2-10h8l2 10M7 10h10M9 10V6l3-3 3 3v4M12 16v4M3 6l2 1m16-1-2 1',
    chat:'M20 12a8 8 0 1 1-15-4 8 8 0 0 1 15 4ZM8 19l-4 2 1-5m4-5h6m-6 4h3',
    physio:'M2 12h5l3-8 4 16 3-8h5',
    star:'M12 2Q11 11 3 12q8 1 9 10 1-9 9-10-8-1-9-10ZM19 2v5m-2.5-2.5h5',
    house:'M3 10l9-7 9 7v9q0 2-2 2h-5v-7h-4v7H5q-2 0-2-2Z',
    sea:'M2 14q2-2 5 0t5 0 5 0 5 0M2 19q2-2 5 0t5 0 5 0 5 0M7 10a5 5 0 1 1 10 0'
  };
  paths.more='M5 5h5v5H5zM14 5h5v5h-5zM5 14h5v5H5zM14 14h5v5h-5z';
  var groups=[['home','首页'],['chat','聊天'],['sea','陪伴'],['house','她的家'],['star','回忆'],['more','更多']];
  groups.forEach(function (pair) {
    var key=pair[0], tab=el('button','nav-item');
    tab.type='button';
    tab.dataset.k=key;
    var symbol=el('span','ni');
    symbol.innerHTML='<svg width="19" height="19" viewBox="0 0 24 24" aria-hidden="true" fill="none" stroke="currentColor" stroke-linejoin="round" stroke-linecap="round" stroke-width="1.5"><path d="'+paths[key]+'"/></svg>';
    tab.append(symbol,el('span','',pair[1]));
    navEl.append(tab);
    if (key==='more') Tide.menu(navEl,tab,NAV.filter(n=>!n.sep && !groups.some(p=>p[0]===n.key)));
    else tab.onclick=function(){location.hash='#/'+key;};
  });
}
function moveNavLight() {
  var tab = navEl.querySelector('.on');
  if (!tab) return;
  navEl.style.setProperty('--tab-x',tab.offsetLeft+'px');
  navEl.style.setProperty('--tab-w',tab.offsetWidth+'px');
}
new ResizeObserver(moveNavLight).observe(navEl);

function markNav(k) {
  Tide.closeMenu();
  navEl.querySelectorAll('.tide-menu [data-k]').forEach(function(b){b.classList.toggle('selected',b.dataset.k===k);});
  k=['home','chat','sea','house','star'].includes(k) ? k : 'more';
  var oldTab = navEl.querySelector('.on');
  Array.prototype.forEach.call(navEl.querySelectorAll('.nav-item'), function (n) {
    n.classList.toggle('on', n.dataset.k === k);
    if (n.dataset.k === k) n.setAttribute('aria-current', 'page');
    else n.removeAttribute('aria-current');
  });
  var current = navEl.querySelector('.on');
  if (!current) return;
  moveNavLight();
  Tide.move(oldTab,current);
  var tab = current.getBoundingClientRect(), bar = navEl.getBoundingClientRect();
  if (tab.left < bar.left) navEl.scrollLeft += tab.left-bar.left;
  else if (tab.right > bar.right) navEl.scrollLeft += tab.right-bar.right;
}

/* ---------------- 概览 ---------------- */
// Calendar dates use local time, including on days with a DST change.
function recordDay(value) {
  if (typeof value==='string') {
    const m=value.match(/^(\d{4})[-/年](\d{1,2})[-/月](\d{1,2})/);
    if(m)return [m[1],m[2].padStart(2,'0'),m[3].padStart(2,'0')].join('-');
  }
  const d=value instanceof Date?value:new Date(value>0?value*(value<1e12?1000:1):NaN);
  return Number.isFinite(d.getTime())?d.toLocaleDateString('sv-SE'):'';
}
function sparkline(series,label,energy=false) {
  const points=series.filter(p=>Number.isFinite(p.x)&&Number.isFinite(p.y)).sort((a,b)=>a.x-b.x);
  if(points.length<2||points.at(-1).x===points[0].x)return null;
  const values=points.map(p=>p.y),lo=Math.min(...values),hi=Math.max(...values);
  const box=el('span','record-spark');
  box.setAttribute('role','img');
  box.setAttribute('aria-label',box.title=label+' · 最低 '+lo+' · 最高 '+hi);
  const xy=points.map(p=>[3+114*(p.x-points[0].x)/(points.at(-1).x-points[0].x),hi===lo?16:28-24*(p.y-lo)/(hi-lo)]);
  box.innerHTML='<svg viewBox="0 0 120 32" aria-hidden="true"><polyline fill="none" stroke="currentColor" stroke-width="1.5" stroke-linejoin="round" points="'+xy.join(' ')+'"/></svg>';
  if(energy&&lo<=20&&lo<hi){
    const [x,y]=xy[values.indexOf(lo)];
    box.firstChild.insertAdjacentHTML('beforeend','<circle cx="'+x+'" cy="'+y+'" r="3" fill="var(--ui-focus)"/>');
  }
  return box;
}
function activityChart(label,records,days=28,end=recordDay(new Date())) {
  const box=el('section','record-chart'),counts=new Map();
  for(const r of records){
    const day=recordDay(r.day);
    if(day && r.count>0)counts.set(day,(counts.get(day)||0)+r.count);
  }
  const date=new Date(end+'T12:00:00');
  date.setDate(date.getDate()-days+1);
  const rows=Array.from({length:days},(_,x)=>{
    const day=recordDay(date);
    date.setDate(date.getDate()+1);
    return {day,x,y:counts.get(day)||0};
  });
  const max=Math.max(...rows.map(r=>r.y));
  const info=el('div','record-info');
  info.append(el('strong','',label+' · '+days+' 天'),el('span','',rows[0].day.slice(5)+' 至 '+end.slice(5)));
  const grid=el('div','record-grid');
  const note=el('output','record-note');
  const summary=max?'已载入 '+rows.reduce((n,r)=>n+r.y,0)+' 条 · 颜色越浓记录越多':'这段时间没有载入记录';
  note.textContent=summary;
  if(max)info.append(sparkline(rows,label+'每日条数'));
  for(const r of rows){
    const cell=el('button','');
    cell.type='button';
    cell.title=r.day+' · '+r.y+' 条';
    cell.setAttribute('aria-label',cell.title);
    cell.style.setProperty('--density',r.y?60+Math.ceil(4*r.y/max)*10+'%':'0%');
    cell.onfocus=cell.onpointerenter=cell.onclick=()=>note.textContent=cell.title;
    cell.onblur=cell.onpointerleave=()=>note.textContent=grid.querySelector(':focus')?.title||summary;
    grid.append(cell);
  }
  box.append(info,grid,note);
  return box;
}
function readingRing(host,value) {
  const n=Number(value);
  const ring=host.querySelector('.reading-ring')||el('span','reading-ring');
  if(!Number.isFinite(n)||value==null||value===''||n<0||n>100){ring.remove();return;}
  ring.setAttribute('aria-hidden','true');
  if(!ring.parentNode){
    ring.innerHTML='<svg viewBox="0 0 36 36" fill="none" stroke="currentColor" stroke-width="1.5"><circle cx="18" cy="18" r="16" opacity=".2"/><circle cx="18" cy="18" r="16" pathLength="100" transform="rotate(-90 18 18)"/></svg>';
    host.append(ring);
  }
  ring.querySelector('circle:last-child').setAttribute('stroke-dasharray',n+' 100');
}
function enhanceLife(root) {
  const stats=root.querySelectorAll('.mon-hero-stats .mon-reading');
  const signals=root.querySelectorAll('.mon-signals .mon-reading');
  const paint=()=>{
    for(const item of [...stats].slice(0,2).concat([...signals].slice(0,6))){
      const value=item.querySelector('strong').textContent;
      if(item.closest('.mon-hero-stats'))readingRing(item,value);
      const alert=value.trim()!==''&&(item.closest('.mon-hero-stats')?Number(value)<=20:Number(value)>=80);
      item.dataset.alert=alert?(Number(value)<=20?'偏低':'偏高'):'';
    }
  };
  const observer=new MutationObserver(paint);
  root.querySelectorAll('.mon-reading strong').forEach(n=>observer.observe(n,{childList:true}));
  root.addEventListener('monitor-close',()=>observer.disconnect(),{once:true});
  paint();
  get('life/trend?h=24',true).then(data=>{
    if(!root.isConnected||!Array.isArray(data.points))return;
    const spark=sparkline(data.points.filter(p=>p.t>0&&Number.isFinite(p.energy)).map(p=>({x:p.t,y:Math.round(p.energy*100)})),'近 24 小时精力',true);
    if(spark){
      const line=el('div','record-info','近 24 小时精力');
      line.append(spark);
      const lead=root.querySelector('.mon-lead');
      const group=el('div','life-summary');
      lead.replaceWith(group);
      group.append(lead,line);
    }
  }).catch(()=>{});
}

function renderOverview() {
  head('概览', '今天她什么样', false);
  setActions([{ label: '刷新', on: function () { cache = {}; route(); } }]);
  loading();
  var placeholder = view.firstElementChild;
  get('overview',true).then(function (o) {
    if (view.firstElementChild !== placeholder) return;
    var w = o.wardrobe || {};
    var aff = o.aff || {};
    var mood = (o.mood && o.mood.state) || '';
    var dn = o.counts?.diary ?? '—';
    var mn = o.counts?.memory ?? '—';
    var ld = o.last_diary;

    var MOOD_CN = {
      happy: '开心', prickly: '别扭', jealous: '吃醋', clingy: '想黏你',
      sleepy: '困', hungry: '饿', angry: '不高兴', soft: '心疼',
      down: '闷闷的', sulk: '赌气', sad: '难过',
      calm: '平静', shy: '害羞', excited: '兴奋', tired: '有点累',
      neutral: '没什么'
    };

    view.innerHTML = '';
    var ovc = el('a', 'ovchat');
    ovc.id = 'ovchat';
    ovc.href = '#/chat';
    ovc.innerHTML = '<div class="ovc-l">今天和她聊了 <b>—</b> 句</div>' +
      '<div class="ovc-b">去聊天 ›</div>';
    fetch(API + 'chat/stats', { cache: 'no-store' })
      .then(function (r) { return r.json(); })
      .then(function (d) {
        if (!d || !d.ok) return;
        ovc.querySelector('.ovc-l').innerHTML =
          '今天和她聊了 <b>' + esc(d.total??'—') + '</b> 句 · 你 ' + esc(d.mine??'—') + ' / 她 ' + esc(d.hers??'—') +
          ' · 最后 <b>' + esc(d.last || '—') + '</b>';
      }).catch(function () {});
    var hero = el('div', 'hero');
    hero.innerHTML =
      '<div class="hi">' + esc(o.today || '') + '</div>' +
      '<div class="hn">' + esc(mood ? (MOOD_CN[mood] || mood) : '安安静静的') + '</div>' +
      '<div class="hd" data-outfit-current="今天这一身 · ">' +
      (w.name ? ('今天这一身 · ' + esc(w.name)) : '还没翻衣柜') + '</div>';
    var ch = el('div', 'chips');
    if (aff.level != null) ch.appendChild(el('span', 'chip', '好感 Lv.' + aff.level));
    if (aff.today != null) ch.appendChild(el('span', 'chip', '今天 ' + aff.today));
    ch.appendChild(el('span', 'chip', dn + ' 篇日记'));
    ch.appendChild(el('span', 'chip', mn + ' 条记忆'));
    hero.appendChild(ch);
    view.appendChild(hero);
    view.appendChild(ovc);
    get('timeline',true).then(data=>{
      if(!ovc.isConnected||!Array.isArray(data.groups))return;
      ovc.after(activityChart('时间线',data.groups.map(g=>({day:g.day,count:g.items?.length})),28,recordDay(o.today)||recordDay(new Date())));
    }).catch(()=>{});

    var tiles = el('div', 'tiles');
    function tile(opt) {
      var t = el('a', 'tile c-' + opt.color);
      t.href = '#/' + opt.key;
      t.innerHTML = '<div class="tn">' + opt.name + '</div>' +
        '<div class="td">' + esc(opt.desc) + '</div>' +
        (opt.num != null ? '<div class="tnum">' + opt.num + '</div>' : '');
      tiles.appendChild(t);
    }
    tile({
      key: 'timeline', name: '时间线', color: 'indigo',
      desc: '一天一天挤在一起的样子'
    });
    tile({
      key: 'diary', name: '日记本', color: 'blue', num: dn,
      desc: ld ? (ld.day + ' · ' + ld.title) : '还没写'
    });
    tile({
      key: 'star', name: '记忆星图', color: 'indigo', num: null,
      desc: '记住的东西会亮起来'
    });
    tile({
      key: 'wardrobe', name: '衣柜', color: 'pink',
      desc: w.name ? ('今天这一身 · ' + w.name) : '今天还没选'
    });
    tiles.lastElementChild.querySelector('.td').dataset.outfitCurrent = '今天这一身 · ';
    tile({key:'physio/intimate',name:'亲密状态',color:'pink',desc:'查看当前场景'});
    tiles.lastElementChild.querySelector('.td').dataset.intimacySummary='';
    tile({
      key: 'album', name: '画册', color: 'teal', desc: '存下来的图，有的忘了哪来的'
    });
    tile({
      key: 'qzone', name: '说说', color: 'purple', desc: '发出去的那种，跟私下说的不一样'
    });
    view.appendChild(tiles);
    refreshOutfitLabels();
    if(sharedPhysio.current()) {
      paintOverviewPhysio(sharedPhysio.current());
      paintIntimacySummary(sharedPhysio.current());
    }
    sharedPhysio.read().catch(function () {});
  }).catch(function () {
    if (view.firstElementChild !== placeholder) return;
    view.innerHTML = '<div class="empty"><b>连不上</b>先看离线缓存里有什么，或者检查网络。</div>';
  });
}

/* ---------------- 写一条 ---------------- */
function openEditor(opt) {
  var mask = el('div', 'mask');
  var box = el('div', 'modal');
  var h = el('div', 'mh', opt.title);
  var ta = document.createElement('textarea');
  ta.className = 'mta';
  ta.placeholder = opt.placeholder || '';
  ta.rows = 6;
  var row = el('div', 'mrow');
  var cancel = el('button', 'abtn', '取消');
  var ok = el('button', 'abtn primary', '保存');
  var tip = el('div', 'mtip');
  row.appendChild(cancel);
  row.appendChild(ok);
  box.appendChild(h);
  box.appendChild(ta);
  box.appendChild(tip);
  box.appendChild(row);
  mask.appendChild(box);
  document.body.appendChild(mask);
  setTimeout(function () { ta.focus(); }, 60);

  function close() { mask.remove(); }
  cancel.onclick = close;
  mask.onclick = function (e) { if (e.target === mask) close(); };
  document.addEventListener('keydown', function esc2(e) {
    if (e.key === 'Escape') { close(); document.removeEventListener('keydown', esc2); }
  });

  ok.onclick = function () {
    var v = ta.value.trim();
    if (!v) { tip.textContent = '还没写字'; return; }
    ok.disabled = true;
    ok.textContent = '保存中';
    fetch(opt.url, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(opt.build(v))
    }).then(function (r) { return r.json(); }).then(function (d) {
      if (d.ok) {
        var activeEditor = mask.isConnected;
        forgetReads([opt.refresh === 'memory' ? 'memory/graph' : opt.refresh,'overview','timeline']);
        close();
        if (activeEditor) route();
      } else {
        tip.textContent = d.error || '没保存上';
        ok.disabled = false;
        ok.textContent = '保存';
      }
    }).catch(function () {
      tip.textContent = '连不上，等会儿再试';
      ok.disabled = false;
      ok.textContent = '保存';
    });
  };
}

/* ---------------- 搜索 ---------------- */
function renderSearch(q) {
  q = q ? decodeURIComponent(q) : '';
  head('搜索', '想找哪句话', true);
  actions.innerHTML = '';
  view.innerHTML = '';

  var box = el('div', 'searchbox');
  var inp = document.createElement('input');
  inp.type = 'search';
  inp.placeholder = '搜一句话，比如 游戏、白色、上课…';
  inp.value = q;
  inp.onkeydown = function (e) {
    if (e.key === 'Enter' && inp.value.trim()) {
      location.hash = '#/search/' + encodeURIComponent(inp.value.trim());
    }
  };
  box.appendChild(inp);
  view.appendChild(box);

  if (!q) {
    view.appendChild(el('div', 'note', '在她写过、记住、说过的所有东西里找。'));
    return;
  }

  var out = el('div');
  view.appendChild(out);
  out.innerHTML = '<div class="loading"><div class="spin"></div>正在翻…</div>';

  fetch('api/search?q=' + encodeURIComponent(q), { cache: 'no-store' })
    .then(function (r) { return r.json(); })
    .then(function (d) {
      out.innerHTML = '';
      if (!d.items || !d.items.length) {
        out.innerHTML = '<div class="empty"><b>没找到</b>换个词试试。</div>';
        return;
      }
      out.appendChild(el('div', 'sect-h', '共 ' + d.total + ' 条'));
      var C = {
        diary: '#4a7ff5', qzone: '#c084fc', memory: '#22b8a6',
        chat: '#7aa2ff'
      };
      d.items.forEach(function (it) {
        var e = el('a', 'entry');
        e.href = '#/diary/' + encodeURIComponent(a.id);
        e.style.cursor = 'default';
        var c = C[it.kind] || '#98a2b3';
        e.innerHTML =
          '<div class="etop"><span class="tag" style="background:' + c +
          '1a;color:' + c + '">' + esc(it.kind_cn) + '</span>' +
          '<span class="etitle">' + esc(it.ts_cn || '') + '</span></div>' +
          '<div class="ebody">' + esc(it.text || it.title) + '</div>' +
          (it.extra ? '<div class="emeta"><span>' + esc(it.extra) + '</span></div>' : '');
        out.appendChild(e);
      });
    })
    .catch(function () {
      out.innerHTML = '<div class="empty"><b>搜不了</b></div>';
    });
}

/* ---------------- 时间线 ---------------- */
function pageDate(value) {
  const heading = el('h2', 'sect-h page-date');
  const day = recordDay(value);
  const date = new Date(day + 'T12:00:00');
  if (!day || !Number.isFinite(date.getTime())) {
    heading.textContent = value || '日期未记';
    return heading;
  }
  const stamp = el('time', '', day.slice(-2));
  stamp.dateTime = day;
  const month = el('span', '', day.slice(0, 7).replace('-', ' / '));
  month.append(el('small', '', date.toLocaleDateString('zh-CN', {weekday:'long'})));
  heading.append(stamp, month);
  heading.setAttribute('aria-label', day + ' ' + month.lastChild.textContent);
  return heading;
}

function renderTimeline() {
  head('时间线', '', true);
  setActions([]);
  loadingList(4, 'tl');
  var placeholder = view.firstElementChild;
  get('timeline').then(function (d) {
    if (view.firstElementChild !== placeholder) return;
    view.innerHTML = '';
    if (!d.items || !d.items.length) {
      view.innerHTML = '<div class="empty">时间线上还没有记录。</div>';
      return;
    }
    var curKind = 'all';
    var kindMap = new Map();
    d.items.forEach(function (it) { if (it.kind && !kindMap.has(it.kind)) kindMap.set(it.kind, it.kind_cn || it.kind); });
    var filterBar = el('div', 'tu-tl-filters');
    var listHost = el('div', 'tu-tl-host');
    for (const [key, label] of [['all', '全部'], ...kindMap]) {
      const button = el('button', 'tu-control tu-tab', label);
      button.type = 'button';
      button.dataset.kind = key;
      button.onclick = () => { curKind = key; drawTimeline(); };
      filterBar.append(button);
    }
    function drawTimeline() {
      for (const button of filterBar.children) {
        button.setAttribute('aria-pressed', String(button.dataset.kind === curKind));
      }
      listHost.replaceChildren();
      var shown = 0;
      d.groups.forEach(function (g) {
        var rows = curKind === 'all' ? g.items : g.items.filter(function (it) { return it.kind === curKind; });
        if (!rows.length) return;
        shown += rows.length;
        var s = el('div', 'sect');
        s.append(pageDate(g.day));
        var list = el('div', 'tl');
        rows.forEach(function (it) {
          var row = el('div', 'tl-row');
          row.innerHTML =
            '<time class="tl-time">' + esc(it.hm) + '</time>' +
            '<div class="tl-body">' +
            '<div class="tl-head"><span class="tl-kind">' + esc(it.kind_cn) + '</span>' +
            (it.extra && it.kind !== 'memory'
              ? '<span class="tl-extra">' + esc(it.extra) + '</span>' : '') +
            '</div>' +
            '<div class="tl-text">' + esc(it.text || it.title) + '</div>' +
            (it.extra && it.kind === 'memory'
              ? '<div class="tl-extra tl-reason">' + esc(it.extra) + '</div>' : '') +
            '</div>';
          list.appendChild(row);
        });
        s.appendChild(list);
        listHost.appendChild(s);
      });
      if (!shown) listHost.appendChild(el('div', 'empty', '这一类还没有记录。'));
    }
    var sheet = el('div', 'timeline-sheet');
    sheet.append(filterBar, listHost);
    view.append(sheet);
    drawTimeline();
  }).catch(function () {
    if (view.firstElementChild === placeholder) view.innerHTML = '<div class="empty"><b>读不到</b></div>';
  });
}

/* ---------------- 日记 ---------------- */
function renderDiary() {
  head('日记本', '', true);
  setActions([{
    label: '写一篇',
    on: function () {
      openEditor({
        title: '替她写一篇',
        placeholder: '写点什么…',
        url: 'api/diary/add',
        refresh: 'diary',
        build: function (v) { return { body: v, kind: 'note' }; }
      });
    }
  }]);
  loadingList(4, 'diary');
  var placeholder = view.firstElementChild;
  get('diary').then(function (d) {
    if (view.firstElementChild !== placeholder) return;
    view.innerHTML = '';
    if (!d.items || !d.items.length) {
      view.innerHTML = '<div class="empty">日记本还是空的。</div>';
      return;
    }
    var shell = el('div', 'tu-diary-shell');
    var navCol = el('aside', 'tu-diary-index');
    navCol.setAttribute('aria-label', '日记日期目录');
    var pagesCol = el('div', 'tu-diary-pages');
    d.groups.forEach(function (g, idx) {
      var secId = 'diary-day-' + idx;
      var navBtn = el('button', 'tu-diary-date', g.day || '日期未记');
      navBtn.setAttribute('aria-controls', secId);
      navBtn.type = 'button';
      navBtn.append(el('small', '', g.items.length + ' 篇'));
      navBtn.onclick = function () {
        var target = document.getElementById(secId);
        if (!target) return;
        setDate(navBtn);
        target.focus({preventScroll:true});
        const still = matchMedia('(prefers-reduced-motion: reduce)').matches;
        target.scrollIntoView({ behavior: still ? 'instant' : 'smooth', block: 'start' });
        if (!still) target.animate([{opacity:.65, transform:'translateX(4px)'}, {opacity:1,transform:'none'}], {duration:210,easing:'ease-out'});
      };
      navCol.appendChild(navBtn);
      var s = el('div', 'sect');
      s.id = secId;
      s.tabIndex = -1;
      s.append(pageDate(g.day));
      var grid = el('div', 'dgrid');
      g.items.forEach(function (a) {
        var e = el('article', 'entry');
        e.innerHTML =
          '<div class="etop">' +
          '<span class="tag k-' + esc(a.kind_base || 'note') + '">' + esc(a.kind_cn) + '</span>' +
          '<a class="etitle" href="#/diary/' + encodeURIComponent(a.id) + '">' + esc(a.title) + '</a></div>' +
          '<div class="ebody">' + esc(a.body) + '</div>' +
          '<div class="emeta"><span>' + esc(String(a.ts_cn || '').replace(g.day || '', '').trim()) + '</span><span>' + esc(a.chars) + ' 字</span></div>';
        grid.appendChild(e);
      });
      s.appendChild(grid);
      pagesCol.appendChild(s);
    });
    shell.append(navCol, pagesCol);
    view.appendChild(shell);
    // Locate the date at the top of the reading area without scanning every entry.
    let active;
    function syncIndex() {
      const narrow = matchMedia('(max-width:760px)').matches;
      const top = (narrow ? navCol : view).getBoundingClientRect()[narrow ? 'bottom' : 'top'] + 32;
      let low = 0, high = pagesCol.childElementCount - 1;
      if (view.scrollTop > 0 && view.scrollTop + view.clientHeight >= view.scrollHeight - 1) low = high;
      while (low < high) {
        const mid = Math.ceil((low + high) / 2);
        if (pagesCol.children[mid].getBoundingClientRect().top <= top) low = mid;
        else high = mid - 1;
      }
      setDate(navCol.children[low]);
    }
    function setDate(next) {
      const narrow = matchMedia('(max-width:760px)').matches;
      if (!next || next === active) return;
      active?.removeAttribute('aria-current');
      active = next;
      active.setAttribute('aria-current', 'date');
      if (narrow) navCol.scrollLeft = active.offsetLeft - (navCol.clientWidth - active.offsetWidth) / 2;
      else navCol.scrollTop = active.offsetTop - (navCol.clientHeight - active.offsetHeight) / 2;
    }
    view.addEventListener('scroll', syncIndex, {passive:true, signal:readingEvents.signal});
    window.addEventListener('resize', syncIndex, {signal:readingEvents.signal});
    syncIndex();
  }).catch(function () {
    if (view.firstElementChild === placeholder) view.innerHTML = '<div class="empty"><b>读不到</b></div>';
  });
}

function renderArticle(id) {
  head('日记', '', true);
  setActions([]);
  loading();
  var placeholder = view.firstElementChild;
  get('diary').then(function (d) {
    if (view.firstElementChild !== placeholder) return;
    var a = (d.items || []).filter(function (x) { return String(x.id) === String(id); })[0];
    if (!a) { view.innerHTML = '<div class="empty"><b>没找到这篇</b></div>'; return; }
    head('日记', a.day || '', true);
    view.innerHTML =
      '<div class="article"><div class="ahd">' +
      '<span class="tag k-' + esc(a.kind_base || 'note') + '">' + esc(a.kind_cn) + '</span>' +
      '<h2>' + esc(a.title) + '</h2>' +
      '<div class="awhen">' + esc(a.ts_cn) + ' · ' + esc(a.chars) + ' 字</div></div>' +
      '<div class="acontent">' + esc(a.body) + '</div></div>';
    const index = d.items.indexOf(a);
    const turns = el('nav', 'page-turns');
    turns.setAttribute('aria-label', '翻阅日记');
    for (const [label, item] of [['上一篇', d.items[index + 1]], ['目录', null], ['下一篇', d.items[index - 1]]]) {
      const link = el('a', '', label);
      if (item) {
        link.href = '#/diary/' + encodeURIComponent(item.id);
        link.title = item.title || label;
      } else if (label === '目录') link.href = '#/diary';
      else link.setAttribute('aria-disabled', 'true');
      turns.append(link);
    }
    view.querySelector('.article').append(turns);
    view.scrollTop = 0;
  }).catch(function () {
    if (view.firstElementChild === placeholder) view.innerHTML = '<div class="empty"><b>读不到</b></div>';
  });
}

/* ---------------- 记忆 ---------------- */
/* ── 记忆页 v2：检索 + 图统计 ── */
function renderMemory() {
  head('记忆', '她记着的事', true);
  setActions([{
    label: '记一条',
    on: function () {
      openEditor({
        title: '让她记住一件事',
        placeholder: '比如：我不吃香菜',
        url: 'api/memory/add',
        refresh: 'memory',
        build: function (v) { return { text: v }; }
      });
    }
  }]);
  loadingList(4, 'mem');
  const signal = readingEvents.signal;
  Promise.all([get('memory/graph'), get('overview').catch(() => null)]).then(function (res) {
    if (signal.aborted) return;
    var g = res[0] || {};
    var ov = res[1] || {};
    var stats = g.stats || {};
    view.innerHTML = '';

    const book = el('div','memory-book');
    view.append(book);
    if (!stats.docs && !g.nodes?.length) {
      book.append(el('div','empty','还没有记下的回忆。'));
      return;
    }
    const details = el('details','memory-history');
    const count = stats.docs ?? g.nodes?.length;
    details.append(el('summary','', count + ' 条回忆'));
    const totals = [];
    if (stats.links != null) totals.push(stats.links + ' 条关联');
    if (stats.days != null) totals.push('跨度 ' + stats.days + ' 天');
    if (totals.length) details.append(el('p','',totals.join(' · ')));
    details.ontoggle = () => {
      if (details.open && g.nodes?.length && !details.querySelector('.record-chart')) {
        details.append(activityChart('记忆',g.nodes.map(n=>({day:n.day||n.created_at,count:1}))));
      }
    };
    book.append(details);

    // 搜索
    var sw = el('div', 'memsearch');
    var inp = document.createElement('input');
    inp.type = 'search';
    inp.placeholder = '搜索回忆';
    inp.setAttribute('aria-label', '搜索回忆');
    inp.className = 'ms-inp';
    sw.appendChild(inp);
    book.appendChild(sw);

    var list = el('div', 'memlist');
    book.appendChild(list);

    var hint = el('details', 'memhint');
    var h = ov.memory_health;
    if (h) {
      hint.innerHTML = '<summary>记忆摘要</summary>' + esc(h.hint) +
        '<span class="mh-num">已记对话 ' + h.turns + ' 条 / 满 ' +
        h.need_for_summary + ' 条触发整理 · 已归档 ' + h.archive +
        ' · 摘要 ' + h.summaries + '</span>';
    }
    if (h) book.appendChild(hint);

    function draw(items) {
      list.innerHTML = '';
      if (!items || !items.length) {
        list.innerHTML = '<div class="empty">没有找到相关回忆。</div>';
        return;
      }
      items.forEach(function (m) {
        var c = el('div', 'memcard');
        var tags = (m.tags || []).slice(0, 3).map(function (t) {
          return '<span class="mtag">' + esc(t) + '</span>';
        }).join('');
        const day = m.day || recordDay(m.created_at);
        if (day) c.append(el('time','mc-day',day));
        c.append(el('div','mc-text',m.text || m.title));
        if (tags) {
          const labels = el('div','mc-tags');
          labels.innerHTML = tags;
          c.append(labels);
        }
        const scores = [];
        if (m.importance != null) scores.push('重要度 ' + Math.round(m.importance * 100));
        if (m.score != null) scores.push('相关度 ' + m.score);
        if (scores.length || m.reasoning) {
          const more = el('details','mc-details');
          more.append(el('summary','',m.reasoning ? '记下的缘由' : '记录详情'));
          if (m.reasoning) more.append(el('div','mc-why',m.reasoning));
          if (scores.length) more.append(el('span','mc-score',scores.join(' · ')));
          c.append(more);
        }
        list.appendChild(c);
      });
    }

    // 默认全部（按重要度）
    var all = (g.nodes || []).slice().sort(function (a, b) {
      return (b.importance || 0) - (a.importance || 0);
    }).map(function (n) {
      return { text: n.text || n.title, tags: n.tags, importance: n.importance,
               created_at: n.created_at,
               day: recordDay(n.day||n.created_at) };
    });
    draw(all);

    var timer = null;
    let searchId = 0;
    signal.addEventListener('abort', () => clearTimeout(timer), {once:true});
    inp.oninput = function () {
      clearTimeout(timer);
      const id = ++searchId;
      var q = inp.value.trim();
      if (!q) { draw(all); return; }
      timer = setTimeout(async function () {
        try {
          const r = await fetch(API + 'memory/recall?q=' + encodeURIComponent(q) + '&n=12',{signal});
          if (!r.ok) throw Error();
          const d = await r.json();
          if (!signal.aborted && id === searchId) draw(d.items || []);
        } catch {
          if (!signal.aborted && id === searchId) list.replaceChildren(el('p','empty','没能读取搜索结果。'));
        }
      }, 200);
    };
  }).catch(function () {
    if (!signal.aborted) view.innerHTML = '<div class="empty">回忆读取失败。</div>';
  });
}

function renderAlbum() {
  head('画册', '', true);
  setActions([]);
  loadingList(4, 'grid');
  var placeholder = view.firstElementChild;
  get('album').then(function (d) {
    if (view.firstElementChild !== placeholder) return;
    view.innerHTML = '';
    var order = (d.order || []).filter(k => d.groups?.[k]?.items?.length);
    if (!order.length) { view.innerHTML = '<div class="empty">画册里还没有图片。</div>'; return; }
    var all = [];
    order.forEach(function (k) {
      var gg = d.groups[k];
      if (gg && gg.items) all = all.concat(gg.items);
    });
    var totalSz = all.reduce(function (a, x) { return a + (x.size || 0); }, 0);
    var ts = all.map(function (x) { return x.mtime || 0; }).filter(Boolean);
    var days = ts.length ? Math.max(1, Math.round((Math.max.apply(null, ts) - Math.min.apply(null, ts)) / 86400)) : 0;
    var stat = el('div', 'astat');
    stat.innerHTML =
      '<span><b>' + all.length + '</b> 张</span>' +
      '<span><b>' + (totalSz / 1048576).toFixed(1) + '</b> MB</span>' +
      '<span>跨 <b>' + days + '</b> 天</span>';
    const sheet = el('div', 'album-sheet');
    view.append(sheet);
    sheet.append(stat);

    var tabs = el('div', 'tabs');
    var body = el('div');
    var active = order[0];

    function paint() {
      body.innerHTML = '';
      var g = d.groups[active];
      if (!g || !g.items.length) { body.innerHTML = '<div class="empty">这里还空着</div>'; return; }
      var grid = el('div', 'agrid agrid-m');
      var ALB_STEP = 60;
      var albShown = Math.min(ALB_STEP, g.items.length);
      const photos = g.items.map(it => ({
        src: 'img/' + encodeURIComponent(it.name),
        caption: [it.mtime_cn, it.size != null ? Math.round(it.size / 1024) + ' KB' : ''].filter(Boolean).join(' · ')
      }));
      function paintGrid() {
        for (let i = grid.childElementCount; i < albShown; i++) {
          const photo = photos[i];
          const print = el('button', 'ph');
          const im = el('img');
          im.loading = 'lazy';
          im.decoding = 'async';
          im.src = photo.src + '?w=360';
          im.dataset.full = photo.src;
          im.alt = '查看图片';
          print.onclick = () => lightbox(null,null,photos,i);
          print.append(im, el('span', 'ph-cap', g.items[i].mtime_cn || ''));
          print.title = photo.caption;
          grid.append(print);
        }
      }
      paintGrid();
      body.appendChild(grid);
      if (albShown < g.items.length) {
        var moreBtn = el('button', 'abtn album-more',
          '再看 ' + Math.min(ALB_STEP, g.items.length - albShown) + ' 张（共 ' + g.items.length + '）');
        moreBtn.onclick = function () {
          albShown = Math.min(albShown + ALB_STEP, g.items.length);
          paintGrid();
          if (albShown >= g.items.length) moreBtn.remove();
          else moreBtn.textContent = '再看 ' + Math.min(ALB_STEP,g.items.length - albShown) + ' 张（共 ' + g.items.length + '）';
        };
        body.appendChild(moreBtn);
      }
      Array.prototype.forEach.call(tabs.children, function (b) {
        b.className = 'tab' + (b.dataset.k === active ? ' on' : '');
        b.setAttribute('aria-pressed',String(b.dataset.k === active));
      });
    }
    order.forEach(function (k) {
      var g = d.groups[k];
      var _n = (g.items || []).length;
      var b = el('button', 'tab', g.label + ' ' + (g.total ?? _n) +
        (g.total > _n ? '（显示 ' + _n + '）' : ''));
      b.dataset.k = k;
      b.onclick = function () { active = k; paint(); };
      tabs.appendChild(b);
    });
    sheet.append(tabs,body);
    paint();
  }).catch(function () {
    if (view.firstElementChild === placeholder) view.innerHTML = '<div class="empty">画册读取失败。</div>';
  });
}

function lightbox(src, caption, photos, startAt) {
  var list = photos?.length ? photos : [{src,caption}];
  var index = startAt || 0;
  var lb = el('dialog', 'lb');
  lb.setAttribute('aria-label','图片浏览');
  var im = el('img');
  im.alt = '聊天图片';
  im.draggable = false;
  var x = el('button', 'x', '×');
  x.setAttribute('aria-label','关闭图片');
  x.autofocus = true;
  var saveA = el('a', 'lb-save', '保存');
  saveA.target = '_blank';
  saveA.onclick = function (e) { e.stopPropagation(); };
  var cap = el('div','lb-cap');
  cap.setAttribute('aria-live','polite');
  var prev = el('button','lb-step lb-prev','‹');
  var next = el('button','lb-step lb-next','›');
  prev.setAttribute('aria-label','上一张');
  next.setAttribute('aria-label','下一张');
  var jump = el('button','lb-jump','查看原消息');
  var error = el('button','lb-error','图片加载失败 · 点击重试');
  error.hidden = true;
  error.onclick = function () { var url = im.src; im.removeAttribute('src'); im.src = url; error.hidden = true; };
  im.onerror = function () { error.hidden = false; };
  im.onload = function () { error.hidden = true; im.classList.add('ready'); apply(); };
  lb.append(im,x,saveA,cap,prev,next,jump,error);
  const sizeWatch = new ResizeObserver(() => apply());
  sizeWatch.observe(im);
  lb.addEventListener('close',function () { sizeWatch.disconnect(); lb.remove(); });
  function dismiss() {
    if (matchMedia('(prefers-reduced-motion: reduce)').matches) return lb.close();
    if (lb.classList.contains('closing')) return;
    lb.classList.add('closing');
    setTimeout(() => lb.close(), 170);
  }
  x.onclick = dismiss;
  lb.oncancel = e => { e.preventDefault(); dismiss(); };
  lb.onclick = e => { if (e.target === lb) dismiss(); };

  // Coordinates stay in screen pixels. Keep the image under the pointer or pinch centre.
  let lbZoom = 1, lbX = 0, lbY = 0, swipe = null;
  const touches = new Map();
  function apply() {
    const bound = (offset, dim, space) => {
      const limit = Math.max(0, (dim * lbZoom - space) / 2);
      return Math.max(-limit, Math.min(limit, offset));
    };
    lbX = bound(lbX, im.offsetWidth, lb.clientWidth);
    lbY = bound(lbY, im.offsetHeight, lb.clientHeight);
    im.style.transform = 'translate3d(' + lbX + 'px,' + lbY + 'px,0) scale(' + lbZoom + ')';
    im.style.cursor = lbZoom > 1 ? 'grab' : 'zoom-in';
  }
  function zoomTo(scale, x = 0, y = 0, dx = 0, dy = 0) {
    const next = Math.min(5, Math.max(1, scale));
    const k = 1 - next / lbZoom;
    lbX += (x - lb.clientWidth/2 - lbX)*k + dx;
    lbY += (y - lb.clientHeight/2 - lbY)*k + dy;
    lbZoom = next;
    apply();
  }
  function show() {
    var photo = list[index];
    touches.clear();
    swipe = null;
    im.classList.remove('ready','dragging');
    zoomTo(1);
    error.hidden = true;
    im.src = photo.src;
    if (im.complete && im.naturalWidth) im.classList.add('ready');
    im.alt = photo.caption || '图片';
    saveA.href = photo.src;
    saveA.download = photo.download || 'xiaoyuwan-' + Date.now();
    cap.textContent = [photo.caption,list.length > 1 ? (index+1)+' / '+list.length : ''].filter(Boolean).join(' · ');
    cap.hidden = !cap.textContent;
    prev.hidden = next.hidden = list.length < 2;
    prev.disabled = index === 0;
    next.disabled = index === list.length-1;
    jump.hidden = !photo.jump;
    jump.onclick = function () { lb.close(); photo.jump(); };
  }
  function step(delta) {
    var target = index+delta;
    if (target < 0 || target >= list.length) return;
    index = target;
    show();
  }
  prev.onclick = function () { step(-1); };
  next.onclick = function () { step(1); };
  lb.onkeydown = function (event) {
    if (event.key === 'ArrowLeft' || event.key === 'ArrowRight') {
      event.preventDefault();
      step(event.key === 'ArrowLeft' ? -1 : 1);
    }
  };
  im.ondblclick = e => zoomTo(lbZoom > 1 ? 1 : 2.5, e.clientX, e.clientY);
  lb.addEventListener('wheel', e => {
    e.preventDefault();
    const delta = e.deltaY * (e.deltaMode === 1 ? 16 : e.deltaMode === 2 ? lb.clientHeight : 1);
    zoomTo(lbZoom * Math.exp(-Math.max(-200,Math.min(200,delta))/450), e.clientX, e.clientY);
  }, {passive:false});
  lb.addEventListener('keydown', e => {
    if (!['+', '=', '-', '0'].includes(e.key) || e.ctrlKey || e.metaKey) return;
    e.preventDefault();
    zoomTo(e.key === '0' ? 1 : lbZoom*(e.key === '-' ? .8 : 1.25),lb.clientWidth/2,lb.clientHeight/2);
  });
  im.onpointerdown = e => {
    if (e.button !== 0 || touches.size >= 2) return;
    im.setPointerCapture(e.pointerId);
    touches.set(e.pointerId,e);
    swipe = touches.size === 1 && lbZoom === 1 && e.pointerType !== 'mouse' ? e : null;
    im.classList.add('dragging');
  };
  im.onpointermove = e => {
    const prev = touches.get(e.pointerId);
    if (!prev) return;
    const other = [...touches.values()].find(p => p.pointerId !== e.pointerId);
    const dx = e.clientX - prev.clientX, dy = e.clientY - prev.clientY;
    if (other) {
      const distance = p => Math.hypot(p.clientX - other.clientX,p.clientY - other.clientY);
      zoomTo(lbZoom*distance(e)/Math.max(1,distance(prev)),(prev.clientX+other.clientX)/2,
        (prev.clientY+other.clientY)/2,dx/2,dy/2);
    } else if (lbZoom > 1) {
      lbX += dx; lbY += dy; apply();
    }
    touches.set(e.pointerId,e);
  };
  im.onpointerup = im.onpointercancel = im.onlostpointercapture = e => {
    if (!touches.delete(e.pointerId)) return;
    if (!touches.size) im.classList.remove('dragging');
    if (e.type === 'pointerup' && swipe && Math.abs(e.clientX-swipe.clientX)>45 &&
        Math.abs(e.clientY-swipe.clientY)<55) step(e.clientX > swipe.clientX ? -1 : 1);
    swipe = null;
  };

  document.body.appendChild(lb);
  show();
  lb.showModal();
  return lb;
}

/* ---------------- 衣柜 ---------------- */
var OUTFIT_SLOTS = ['top','bottom','dress','hosiery','panties','lingerie'];
var outfitRevision = 0;
var outfitSaving = false;
var outfitChoice = storedRead('outfit-choice');

function fitSelection(fit) {
  return Object.fromEntries(OUTFIT_SLOTS.map(function (slot) {
    return [slot,typeof fit?.[slot] === 'string' ? fit[slot] : ''];
  }));
}
function fitKey(fit) { return JSON.stringify(Object.values(fitSelection(fit))); }

function customOutfit(fit, catalog, detail) {
  function name(slot) {
    if (!fit[slot]) return '';
    return detail?.[slot]?.name ||
      catalog?.items?.[slot]?.find(function (item) { return item.id === fit[slot]; })?.name || '';
  }
  var visible = fit.dress ? [name('dress')] : [name('top'),name('bottom')];
  visible.push(name('hosiery'));
  var parts={};
  for(const slot of ['dress','top','bottom','hosiery','panties','lingerie']){
    if(!fit[slot])continue;
    const it=catalog?.items?.[slot]?.find(i=>i.id===fit[slot]);
    parts[slot]=[name(slot),detail?.[slot]?.detail||it?.detail].filter(Boolean).join(' · ');
  }
  return {...parts,name:visible.filter(Boolean).join(' / ') ||
    (fit.panties || fit.lingerie ? '只穿着内搭' : Object.values(fit).some(Boolean) ? '自选搭配' : '什么都没穿')};
}

function outfitData() {
  return Promise.all([
    get('fit',true).catch(function () { return null; }),
    get('wardrobe',true).catch(function () { return null; }),
    get('items').catch(function () { return null; })
  ]).then(function (results) {
    var fitting = results[0], wardrobe = results[1], catalog = results[2];
    var fit = fitSelection(fitting?.fit || catalog?.defaults);
    var preferred = outfitChoice?.fitKey === fitKey(fit) ? outfitChoice.kind : null;
    var defaults = catalog?.defaults;
    var hasCustom = fitting?.fit && (preferred === 'fit' ||
      (preferred !== 'preset' && defaults && fitKey(fit) !== fitKey(defaults)));
    var current = wardrobe?.current?.source ? wardrobe.current : hasCustom ? customOutfit(fit,catalog,fitting.detail) : wardrobe?.current;
    if(current?.source==='fit' && fitting?.fit)current={...current,...customOutfit(fit,catalog,fitting.detail)};
    return {fit:fit,wardrobe:wardrobe,catalog:catalog,current:current};
  });
}

  function renderPieces(box,outfit){
    box.replaceChildren();
    for(const [key,label] of Object.entries({outerwear:'外套',dress:'连衣裙',top:'上衣',bottom:'下装',hosiery:'袜子',shoes:'鞋履',accessories:'配饰',panties:'内搭',lingerie:'贴身'})){
      const value=[outfit[key],outfit[key+'_detail']].filter(x=>typeof x==='string'&&x.trim());
      if(!value.length)continue;
      const row=el('div','look-row');
      row.append(el('span','',label),el('span','',[...new Set(value)].join(' · ')));
      box.append(row);
    }
    if(outfit.monologue && box.closest('.wtop'))box.append(el('p','look-aside',outfit.monologue));
  }
function paintOutfitLabels(outfit) {
  if (!outfit?.name) return;
  document.querySelectorAll('[data-outfit-current]').forEach(function (label) {
    label.textContent = label.dataset.outfitCurrent + outfit.name;
    label.title = outfit.name;
  });
  document.querySelectorAll('.look-parts').forEach(box=>renderPieces(box,outfit));
  var monologue = document.querySelector('#ccard .ccmono');
  if (monologue) {
    monologue.textContent = outfit.monologue || '';
    monologue.hidden = !outfit.monologue;
  }
}

function refreshOutfitLabels() {
  var revision = outfitRevision;
  return outfitData().then(function (state) {
    if (revision === outfitRevision) paintOutfitLabels(state.current);
  });
}

async function changeOutfit(path, payload, state) {
  var response = await fetch(API + path, {
    method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify(payload),
    signal:AbortSignal.timeout(12000)
  });
  if (!response.ok) throw Error('换衣未成功');
  var result = await response.json();
  if (!result?.ok) throw Error('换衣未成功');

  outfitRevision++;
  forgetReads(['fit','wardrobe','overview','timeline']);
  var preset = path === 'wardrobe/wear';
  var fit = fitSelection(result.fit || (preset ? state.fit : payload));
  outfitChoice = rememberRead('outfit-choice',{kind:preset ? 'preset' : 'fit',fitKey:fitKey(fit)});
  var outfit;
  if (preset) {
    var item = state.wardrobe?.outfits?.find(function (option) { return option.id === payload.id; });
    outfit = {...item,id:payload.id,name:result.name || item?.name || payload.id};
    // 与服务端一致，同一天只保留最后一次换装。
    var day = recordDay(result.day || new Date());
    var previous = (state.wardrobe?.history || []).filter(h=>h.day !== day);
    state.wardrobe = {...state.wardrobe,current:outfit,
      history:[{day,outfit_id:outfit.id,name:outfit.name,manual:true},...previous.slice(0,13)]};
    rememberRead('wardrobe',state.wardrobe);
    TideUI.rememberLook(payload.id);
  } else {
    rememberRead('fit',{ok:true,fit:fit,detail:result.detail});
    outfit = customOutfit(fit,state.catalog,result.detail);
  }
  window.tideWorn?.(preset?'':fit.lingerie);
  if(preset||(!fit.lingerie&&!fit.him&&Object.values(fit).some(Boolean)))Tide.rememberDay('look');
  if(preset?state.current?.id!==payload.id:
    ['dress','top','bottom','hosiery'].some(key=>fit[key]&&fit[key]!==state.fit?.[key])){
    StageCues.note('look');
  }
  paintOutfitLabels(outfit);
  return {outfit:outfit,fit:fit,note:result.note};
}

/* ── 搭配 v3：tab 分类 + 网格 + 情境锁 ── */
var FIT_TABS = [
  { k: 'dress', n: '连衣裙' },
  { k: 'top', n: '上衣' },
  { k: 'bottom', n: '下装' },
  { k: 'hosiery', n: '袜' },
  { k: 'panties', n: '内裤' },
  { k: 'lingerie', n: '情趣' },
  { k: 'him', n: '给你用' }
];

function renderFit() { return renderWardrobe(); }

/* ── 衣柜：一进来就能挑 ── */
function syncOpenWardrobe(state) {
  view.querySelector('.closet')?.dispatchEvent(new CustomEvent('outfit-worn',{detail:state}));
}

function renderWardrobe(initialTab = 'model') {
  TideUI.cancelFitting();
  head('衣柜', '今天穿什么', true);
  setActions([]);
  loading();
  var placeholder = view.firstElementChild;
  var revision = outfitRevision;

  Promise.all([outfitData(), get('lock',true).catch(()=>null), TideUI.loadManifest()])
    .then(function (r) {
      if (view.firstElementChild !== placeholder) return;
      if (revision !== outfitRevision) return renderWardrobe();
      var state = r[0];
      var items = state.catalog?.items;
      var unlocked = !!r[1]?.unlocked;
      var manifest = r[2];

      var cur = {...state.fit};
      var previewOutfit = null;
      var setSearch = '';
      var onlyFavs = false;

      var tab = initialTab;
      view.innerHTML = '';

      /* ── 顶部：无重复框的编辑风展台 + 内联立绘部件 + 紧凑自选条 ── */
      var top = el('div', 'wtop');
      var topBar = el('div', 'tu-whead-row');
      var worn = el('div','wcurrent');
      worn.dataset.outfitCurrent = '当前穿着 · ';
      topBar.append(worn);

      var spotlight = el('div','tu-wspot');
      top.append(topBar,spotlight,el('div','look-parts'));

      var customBox = el('div','tu-wcustom');
      var customHead = el('div','tu-wcustom-head');
      customHead.appendChild(el('div','sect-h','自选搭配'));
      var nudeRow = el('label', 'nuderow');
      var nudeCk = document.createElement('input');
      nudeCk.type = 'checkbox';
      nudeRow.appendChild(nudeCk);
      nudeRow.appendChild(el('span', 'nr-t', '什么都不穿'));
      customHead.appendChild(nudeRow);
      customBox.appendChild(customHead);

      var sum = el('div', 'wsum');
      customBox.appendChild(sum);

      var acts = el('div', 'wacts');
      var save = el('button', 'wearbtn');
      save.type = 'button';
      save.textContent = '就穿这套';
      const revert=el('button','tu-control','取消更改');
      revert.onclick=()=>{cur={...state.fit};drawSum();drawList();};
      if(state.catalog?.defaults){
        const reset=el('button','tu-control','恢复默认');
        reset.onclick=()=>{cur=fitSelection(state.catalog.defaults);drawSum();drawList();};
        acts.append(reset);
      }
      acts.append(revert,save);
      customBox.appendChild(acts);
      top.appendChild(customBox);

      function drawRecent() {
        top.querySelector('.wrecent')?.remove();
        var recent = (state.wardrobe?.history || []).slice(0,6);
        if (!recent.length) return;
        var rw = el('div', 'wrecent');
        rw.appendChild(el('div', 'sect-h', '最近穿过'));
        var rr = el('div', 'chiprow');
        recent.forEach(function (h) {
          var b = el('button', 'chip');
          b.type = 'button';
          b.textContent = (h.name || h.outfit_id) + (h.day ? ' · ' + h.day.slice(5) : '');
          b.onclick = async function () {
            if (outfitSaving) return;
            outfitSaving = b.disabled = true;
            try {
              var result = await changeOutfit('wardrobe/wear',{id:h.outfit_id},state);
              toast('她换回了「' + result.outfit.name + '」');
              if (b.isConnected) renderWardrobe('sets');
            } catch (e) {
              toast('换衣没保存，请重试','bad');
            } finally { outfitSaving = b.disabled = false; }
          };
          rr.appendChild(b);
        });
        rw.appendChild(rr);
        top.appendChild(rw);
      }

      drawRecent();
      var closet=el('div','closet');
      var rack=el('div','look-rack');
      const title=el('h2','closet-title','小鱼丸的衣柜');
      const modelRoom=el('section','model-room');
      const sections=el('div','closet-sections');
      closet.addEventListener('outfit-worn',({detail})=>{
        state.current=detail.current;
        state.fit=detail.fit;
        state.wardrobe=detail.wardrobe||state.wardrobe;
        if(state.wardrobe)state.wardrobe.current=detail.current;
        previewOutfit=null;
        cur={...state.fit};
        drawRecent();drawSpotlight();drawSum();drawTabs();drawList();
      });
      closet.append(title,sections,modelRoom,top,rack);view.append(closet);
      TideUI.fittingRoom(modelRoom,manifest);
      function section(label,key,enabled){
        const b=el('button','',label);
        b.disabled=!enabled;
        b.onclick=()=>{
          if(tab===key)return;
          TideUI.cancelFitting();previewOutfit=null;tab=key;
          updateSections();drawSpotlight();drawSum();drawTabs();drawList();
        };
        b.dataset.section=key;sections.append(b);
      }
      section('立绘造型','model',!!manifest?.model);
      section('整套搭配','sets',!!state.wardrobe?.outfits?.length);
      section('自选单品',cur.dress?'dress':'top',!!items);
      if(tab==='sets'&&!state.wardrobe?.outfits?.length)tab='model';
      function updateSections(){
        const model=tab==='model',sets=tab==='sets';
        for(const b of sections.children)b.setAttribute('aria-pressed',String(b.dataset.section===tab));
        modelRoom.hidden=!model;top.hidden=rack.hidden=model;
        customBox.hidden=sets;spotlight.hidden=!sets;
        top.classList.toggle('custom-mode',!sets);
      }
      updateSections();
      if(!items&&!state.wardrobe?.outfits?.length){
        const retry=el('button','catalog-retry','搭配目录暂不可用，点此重试');
        retry.onclick=()=>renderWardrobe();closet.append(retry);
      }
      items ||= {};
      paintOutfitLabels(state.current);

      function drawSpotlight() {
        top.querySelector('.look-parts').hidden=!!previewOutfit;
        var target = previewOutfit || state.current;
        if (tab!=='sets'||!target) { spotlight.hidden = true; return; }
        spotlight.hidden = false;
        var meta = TideUI.outfitMeta(target, manifest);
        var isPreview = !!(previewOutfit && previewOutfit.id !== state.current?.id);
        spotlight.style.setProperty('--outfit-accent', meta.accentColor);
        document.body.style.setProperty('--tu-wardrobe-accent', meta.accentColor);
        spotlight.replaceChildren();
        if (meta.posterUrl) {
          var poster = el('img', 'tu-wposter');
          poster.onerror=()=>poster.remove();
          poster.src = meta.posterUrl; poster.alt = meta.displayName + ' 主题海报';
          spotlight.append(poster);
        }
        var headRow = el('div', 'tu-wspot-head');
        if (meta.portraitUrl) {
          var portrait = el('img', 'tu-wportrait');
          portrait.onerror=()=>portrait.remove();
          portrait.src = meta.portraitUrl; portrait.alt = meta.displayName;
          headRow.append(portrait);
        }
        var info = el('div', 'tu-wspot-info');
        var badgeRow = el('div', 'tu-wspot-badges');
        badgeRow.append(el('span', 'tu-wtag', meta.themeTag));
        badgeRow.append(el('span', 'tu-wstatus', isPreview ? '搭配预览 · 立绘不变' : '当前穿着'));
        info.append(badgeRow, el('h3', 'tu-wtitle', meta.displayName));
        if (meta.description) info.append(el('p', 'tu-wdesc', meta.description));
        headRow.append(info);
        spotlight.append(headRow);
        if (isPreview) {
          var previewPieces = el('div', 'tu-wspot-parts');
          renderPieces(previewPieces, target);
          var bar = el('div', 'tu-wspot-actions');
          var confirmBtn = el('button', 'tu-control tu-primary', '确认换上这套');
          confirmBtn.type = 'button';
          confirmBtn.onclick = async function () {
            if (outfitSaving) return;
            outfitSaving = confirmBtn.disabled = true;
            confirmBtn.setAttribute('aria-busy', 'true');
            try {
              await changeOutfit('wardrobe/wear', { id: target.id }, state);
              if (spotlight.isConnected) renderWardrobe('sets');
            } catch (e) {
              toast('换衣没保存，请重试', 'bad');
            } finally {
              outfitSaving = confirmBtn.disabled = false;
              confirmBtn.removeAttribute('aria-busy');
            }
          };
          var cancelBtn = el('button', 'tu-control tu-text', '恢复当前');
          cancelBtn.type = 'button';
          cancelBtn.onclick = function () { previewOutfit = null; drawSpotlight(); drawList(); };
          bar.append(confirmBtn, cancelBtn);
          spotlight.append(previewPieces, bar);
        }
      }
      drawSpotlight();

      /* ── 分类 tab ── */
      var tabs = el('div', 'fittabs');
      rack.appendChild(tabs);
      var listBox = el('div', 'fitlist');
      rack.appendChild(listBox);

      function findItem(slot, id) {
        var l = items[slot] || [];
        for (var i = 0; i < l.length; i++) if (l[i].id === id) return l[i];
        return null;
      }

      function drawSum() {
        sum.innerHTML = '';
        var pair = [];
        if (cur.dress) {
          var dr = findItem('dress', cur.dress);
          if (dr) pair.push(['连衣裙', dr.name, 'dress']);
        } else {
          var t = cur.top ? findItem('top', cur.top) : null;
          var b = cur.bottom ? findItem('bottom', cur.bottom) : null;
          if (t) pair.push(['上衣', t.name, 'top']);
          if (b) pair.push(['下装', b.name, 'bottom']);
        }
        var h = cur.hosiery ? findItem('hosiery', cur.hosiery) : null;
        var p = cur.panties ? findItem('panties', cur.panties) : null;
        var l = cur.lingerie ? findItem('lingerie', cur.lingerie) : null;
        if (h) pair.push(['袜', h.name, 'hosiery']);
        if (p) pair.push(['内裤', p.name, 'panties']);
        if (l) pair.push(['情趣', l.name, 'lingerie']);

        nudeCk.checked = (pair.length === 0);
        if (!pair.length) {
          sum.innerHTML = '<div class="fs-none">她什么都没穿</div>';
          return;
        }
        pair.forEach(function (x) {
          var d = el('div', 'fs-item');
          d.innerHTML = '<span class="fs-k">' + esc(x[0]) + '</span>' +
                        '<span class="fs-v">' + esc(x[1]) + '</span>';
          var desc=findItem(x[2],cur[x[2]])?.detail;
          if(desc)d.querySelector('.fs-v').append(el('small','',desc));
          var x2 = el('button', 'fs-x', '×');
          x2.type = 'button';
          x2.onclick = function (ev) {
            ev.stopPropagation();
            cur[x[2]] = '';
            drawSum(); drawList();
          };
          d.appendChild(x2);
          sum.appendChild(d);
        });
      }

      function drawTabs() {
        document.getElementById('fit-reaction')?.remove();
        tabs.innerHTML = '';
        tabs.hidden=tab==='sets'||tab==='model';
        if(tabs.hidden)return;
        FIT_TABS.forEach(function (t) {
          var locked = t.lock && !unlocked;
          var b = el('button', 'ftab' + (tab === t.k ? ' on' : '') + (locked ? ' lock' : ''));
          b.type = 'button';
          b.textContent = t.n + (locked ? '（未解锁）' : '');
          b.onclick = function () {
            if (t.lock && !unlocked) { drawLock(); return; }
            tab = t.k;
            drawTabs(); drawList();
          };
          tabs.appendChild(b);
        });
      }

      function drawList() {
        listBox.innerHTML = '';
        if(tab==='model')return;
        if(tab==='sets'){
          listBox.className='fitlist';
          const filterBar=el('div','tu-wbar');
          const searchInp=el('input','tu-control tu-input tu-wsearch');
          searchInp.type='search';searchInp.placeholder='搜索套装或主题…';searchInp.value=setSearch;
          searchInp.setAttribute('aria-label','搜索套装或主题');
          const favBtn=el('button','tu-control tu-tab',onlyFavs?'★ 仅看收藏':'☆ 收藏');
          favBtn.type='button';favBtn.setAttribute('aria-pressed',String(onlyFavs));
          favBtn.onclick=()=>{onlyFavs=!onlyFavs;drawList();};
          searchInp.oninput=()=>{setSearch=searchInp.value.trim();drawGrid();};
          filterBar.append(searchInp,favBtn);
          const grid=el('div','fitems');
          function drawGrid(){
            grid.replaceChildren();
            const q=setSearch;
            const list=state.wardrobe.outfits.filter(outfit=>{
              if(onlyFavs&&!TideUI.isLookStarred(outfit.id))return false;
              if(!q)return true;
              const meta=TideUI.outfitMeta(outfit,manifest);
              return (outfit.name+meta.themeTag+meta.description).includes(q);
            });
            if(!list.length){grid.append(el('p','tu-note',onlyFavs?'还没有收藏套装，点卡片右上角星标即可收藏。':'没找到匹配的套装。'));return;}
            for(const outfit of list){
              const meta=TideUI.outfitMeta(outfit,manifest);
              const active=outfit.id===state.current?.id;
              const previewing=previewOutfit?.id===outfit.id;
              const starred=TideUI.isLookStarred(outfit.id);
              const card=el('article','fitem set-preview'+(active?' on':'')+(previewing?' previewing':''));
              card.style.setProperty('--outfit-accent',meta.accentColor);
              const cover=el('div','tu-set-cover'+(meta.portraitUrl||meta.thumbUrl?' has-img':''));
              if(meta.portraitUrl||meta.thumbUrl){
                const img=el('img');img.onerror=()=>{img.remove();cover.classList.remove('has-img');};img.src=meta.portraitUrl||meta.thumbUrl;img.alt=meta.displayName;img.loading='lazy';
                cover.append(img);
              }else{
                cover.append(el('span','set-category',outfit.dress?'连衣裙':'组合搭配'));
              }
              const coverTop=el('div','tu-set-top');
              coverTop.append(el('span','tu-wtag',meta.themeTag));
              const starBtn=el('button','tu-control tu-icon tu-set-star',starred?'★':'☆');
              starBtn.type='button';starBtn.setAttribute('aria-pressed',String(starred));
              starBtn.setAttribute('aria-label',(starred?'取消收藏':'收藏')+meta.displayName);
              starBtn.onclick=ev=>{ev.stopPropagation();TideUI.toggleLookStar(outfit.id);drawGrid();};
              coverTop.append(starBtn);
              cover.append(coverTop,el('div','fi-n',meta.displayName));
              const details=el('div','set-parts');
              renderPieces(details,outfit);
              const foot=el('div','tu-set-foot');
              const prevBtn=el('button','tu-control tu-text tu-set-prev',active?'当前穿着':previewing?'取消试穿':'试穿搭配');
              prevBtn.disabled=active;
              foot.append(prevBtn);
              card.onclick=()=>{
                if(active||outfitSaving)return;
                previewOutfit=previewing?null:outfit;
                drawSpotlight();drawGrid();
                if(previewOutfit){
                  spotlight.scrollIntoView({block:'nearest'});
                  spotlight.querySelector('button')?.focus({preventScroll:true});
                }
              };
              card.append(cover,details,foot);
              grid.append(card);
            }
          }
          drawGrid();
          listBox.append(filterBar,grid);
          return;
        }
        var list = items[tab] || [];
        var isL = (tab === 'lingerie');
        var isH = (tab === 'him');
        listBox.classList.toggle('lb-lingerie', isL);
        listBox.classList.toggle('lb-him', isH);
        var none = el('div', 'fitem fitem-none' + (!cur[tab] ? ' on' : ''));
        none.innerHTML = '<div class="fi-n">这一件不穿</div><div class="fi-d">移除这件单品</div>';
        none.onclick = function () {
          document.getElementById('fit-reaction')?.remove();
          if(isL||isH)window.tideWorn?.('');
          cur[tab] = '';
          if (tab === 'dress') { cur.top = ''; cur.bottom = ''; }
          drawSum(); drawList();
        };
        var g = el('div', 'fitems');
        g.appendChild(none);

        var CAT_CN = { restraint: '拘束', insert: '深入', clamp: '夹持',
                       stim: '刺激', wear: '穿戴' };
        list.forEach(function (it) {
          var c = el('div', 'fitem' + (cur[tab] === it.id ? ' on' : '') +
                     (isL ? ' fitem-l' : (isH ? ' fitem-h' : '')));
          if (isH) {
            var canBy = (it.who === 'her');
            c.innerHTML = '<div class="fh-top"><span class="fh-n">' + esc(it.name) + '</span>' +
              '<span class="fh-c' + (canBy ? ' free' : '') + '">' +
              (canBy ? '她直接就能用' : '要你同意') + '</span></div>' +
              '<div class="fh-d">' + esc(it.detail || '') + '</div>';
          } else if (isL) {
            c.innerHTML = '<div class="fl-top"><span class="fl-n">' + esc(it.name) + '</span>' +
              (it.cat ? '<span class="fl-c">' + esc(CAT_CN[it.cat] || it.cat) + '</span>' : '') +
              '</div><div class="fl-d">' + esc(it.detail || '') + '</div>';
          } else {
            c.innerHTML = '<div class="fi-n">' + esc(it.name) + '</div>' +
                          '<div class="fi-d">' + esc(it.detail || '') + '</div>';
          }
          c.onclick = function () {
            if(isL || isH)window.tideAccessory(it,isH);
            cur[tab] = it.id;
            if (tab === 'dress') {
              cur.top = ''; cur.bottom = '';
              if (it.force_no_panties) {
                cur.panties = '';
                toast('睡裙，下面不穿');
              }
            }
            if (tab === 'top' || tab === 'bottom') cur.dress = '';
            if (tab === 'hosiery') {
              var kind = it.kind || '';
              if (kind === 'tights') { cur.panties = ''; toast('穿连裤袜，里面不穿'); }
              else if (!cur.panties && Math.random() < (kind === 'thigh_high' ? 0.75 : 0.5)) {
                var pl = items.panties || [];
                if (pl.length) {
                  cur.panties = pl[Math.floor(Math.random() * pl.length)].id;
                  toast('她今天自己挑了条内裤');
                }
              }
            }
            if (tab === 'lingerie' && it.cat === 'wear') {
              cur.dress = ''; cur.top = ''; cur.bottom = '';
              toast('这套占着身子，外面的穿不上');
            }
            drawSum(); drawList();
          };
          g.appendChild(c);
        });
        listBox.appendChild(g);
      }

      function drawLock() {
        listBox.innerHTML = '';
        var box = el('div', 'lockbox');
        box.innerHTML = '<div class="lk-t">这格锁着</div>' +
          '<div class="lk-d">跟她要一个六位数，输进来</div>';
        var line = el('div', 'lk-line');
        var codeBox = el('div', 'lk-code');
        var inp = document.createElement('input');
        inp.type = 'tel'; inp.maxLength = 6;
        inp.placeholder = '· · · · · ·'; inp.className = 'lk-inp';
        codeBox.appendChild(inp);
        var ok = el('button', 'chip on');
        ok.type = 'button'; ok.textContent = '开';
        codeBox.appendChild(ok);
        box.appendChild(line);
        box.appendChild(codeBox);
        listBox.appendChild(box);
        setTimeout(function () { try { inp.focus(); } catch (e) {} }, 60);

        function submit() {
          var v = (inp.value || '').replace(/\D/g, '').slice(0, 6);
          inp.value = v;
          if (v.length !== 6) { line.textContent = '要六位'; inp.focus(); return; }
          ok.disabled = true;
          fetch(API + 'lock/check', {
            method: 'POST', headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ code: v })
          }).then(function (x) {
            if (!x.ok) throw Error('打不开');
            return x.json();
          }).then(function (d) {
            ok.disabled = false;
            if (d && d.ok) {
              forgetReads(['lock']);
              rememberRead('lock',{ok:true,unlocked:true});
              unlocked = true;
              tab = 'lingerie';
              drawTabs(); drawList();
              toast(d.line || '开了');
            } else {
              line.textContent = (d && d.line) || '不对';
              inp.value = ''; inp.focus();
            }
          }).catch(function () { ok.disabled = false; line.textContent = '暂时打不开，请重试'; });
        }
        ok.onclick = submit;
        inp.onkeydown = function (e) { if (e.key === 'Enter') submit(); };
      }

      nudeCk.onchange = function () {
        if (nudeCk.checked) {
          cur = { top: '', bottom: '', dress: '', hosiery: '', panties: '', lingerie: '' };
          drawSum(); drawList();
          toast('什么都没穿');
        }
      };

      save.onclick = async function () {
        if (outfitSaving) return;
        outfitSaving = save.disabled = true;
        save.textContent = '穿着…';
        var submitted = fitSelection(cur);
        try {
          var result = await changeOutfit('fit',submitted,state);
          state.fit = result.fit;state.current=result.outfit;
          if (save.isConnected && fitKey(cur) === fitKey(submitted)) {
            cur = {...result.fit};
            save.textContent = '穿好了';
            drawSum(); drawList();
          } else save.textContent = '就穿这套';
          toast(result.note || '她换上了「' + result.outfit.name + '」');
        } catch (e) {
          save.textContent = '再试一次';
          toast('换衣没保存，请重试','bad');
        } finally { outfitSaving = save.disabled = false; }
      };

      drawSum();
      drawTabs();
      drawList();
    })
    .catch(function () {
      if (view.firstElementChild === placeholder) view.innerHTML = '<div class="empty">拿不到数据</div>';
    });
}

function openAvatarOnly() {
  var w = window.open(PHYSIO + '/avatar.html', 'fish_avatar',
    'width=520,height=760,menubar=no,toolbar=no,location=no,status=no');
  if (!w) toast('被拦了，允许弹窗再试');
}

const sharedPhysio = (() => {
  let current = null, reading = null, revision = 0, queued = 0, refreshedAt = 0;
  let writes = Promise.resolve();
  function accept(state) {
    if (state?.version !== 1 || !state.needs) throw Error('生理状态暂不可用');
    current = state;
    refreshedAt = performance.now();
    window.dispatchEvent(new CustomEvent('chaoxi-physio-change',{detail:state}));
    return state;
  }
  function read(force = false) {
    if (queued) return writes.then(() => read(force));
    if (reading) return reading;
    if (!force && current && performance.now()-refreshedAt < 900) return Promise.resolve(current);
    const started = revision;
    reading = fetch('physio/api/state',{cache:'no-store',signal:AbortSignal.timeout(4200)})
      .then(response => { if(!response.ok)throw Error();return response.json(); })
      .then(state => started===revision ? accept(state) : writes.then(() => current))
      .finally(() => { reading = null; });
    return reading;
  }
  function write(payload) {
    queued++;
    revision++;
    const operation = writes.then(async () => {
      const response = await fetch('physio/api/event',{
        method:'POST',headers:{'Content-Type':'application/json'},keepalive:true,
        signal:AbortSignal.timeout(6500),body:JSON.stringify(payload)
      });
      if(!response.ok)throw Error();
      return accept(await response.json());
    }).finally(() => { queued--; });
    writes = operation.catch(() => {});
    return operation;
  }
  return {read,write,current:() => current};
})();
window.ChaoxiPhysio = sharedPhysio;
var readIntimacy = null;
import('./stage-assets/intimacy.mjs').then(function (module) {
  readIntimacy=module.intimacyStatus;
  if(sharedPhysio.current())paintIntimacySummary(sharedPhysio.current());
}).catch(function () {});
window.addEventListener('chaoxi-physio-change',function (event) {
  setChatPhysio(event.detail);
  showHousePhysio(event.detail);
  paintOverviewPhysio(event.detail);
  paintIntimacySummary(event.detail);
});
function paintIntimacySummary(state) {
  var reading=readIntimacy?.(state);
  if(!reading)return;
  document.querySelectorAll('[data-intimacy-summary]').forEach(function (label) {
    label.textContent=reading.summary;
  });
}
function paintOverviewPhysio(state) {
  var label=view.querySelector('.hero .hn');
  if(!label)return;
  var mood=state.affect?.labels?.[0];
  if(state.physiology?.asleep)label.textContent='睡着了';
  else if(mood)label.textContent=mood;
}
setInterval(function () {
  if (document.hidden || !/^#\/?(?:physio|body|life|console|house)(?:\/|$)/.test(location.hash)) return;
  sharedPhysio.read().catch(function () {});
},1400);

var closeMonitor = null;
function openMonitor(title, subtitle, name, render) {
  if (closeMonitor) closeMonitor();
  head(title,subtitle,true);
  var root=el('div','monitor-shell mon-'+name);
  root.append(el('div','loading','正在读取状态…'));
  closeMonitor=function () {
    root.dispatchEvent(new Event('monitor-close'));
    closeMonitor=null;
  };
  view.replaceChildren(root);
  setActions([{label:'刷新',on:function () { openMonitor(title,subtitle,name,render); }}]);
  if(name==='console'){ TideUI.diagnostics(actions); TideUI.telemetry(root); }
  import('./monitoring.mjs').then(function (module) {
    if (root.isConnected) return Promise.resolve(module[render](root,get,toast)).then(()=>{
      if(name==='life'&&root.isConnected)enhanceLife(root);
    });
  }).catch(function () {
    if (root.isConnected) root.replaceChildren(el('div','empty','状态暂时无法显示，请刷新重试。'));
  });
}
function renderConsole() { openMonitor('控制台','服务、状态与备份','console','renderConsoleMonitor'); }
function renderLife() { openMonitor('生命','当前读数与历史趋势','life','renderLifeMonitor'); }

function renderPhysio(board) {
  // Pause the shared stage before the studio iframe starts mounting.
  syncStage();
  head('生理面板', '', true);
  sub.dataset.outfitCurrent = '当前穿着 · ';
  refreshOutfitLabels();
  setActions([]);
  view.innerHTML = '';
  var frame = el('iframe', 'physio-page');
  frame.title = '生理面板';
  frame.addEventListener('load',()=>{
    const doc=frame.contentDocument;
    if(!doc?.querySelector('.vital-grid'))return;
    const style=doc.createElement('style');
    const theme=()=>{
      const colors=getComputedStyle(document.documentElement);
      const ink=colors.getPropertyValue('--ui-ink'),sub=colors.getPropertyValue('--ui-sub');
      style.textContent=`
        body .panel.vitals,body .mini-vitals{background:${colors.getPropertyValue('--ui-panel')}!important;color:${ink}!important;border:1px solid ${colors.getPropertyValue('--ui-line')}!important;border-radius:12px!important;box-shadow:none!important}
        body .panel.vitals .panel-heading{background:transparent!important;border-bottom:1px solid ${colors.getPropertyValue('--ui-line')}!important}
        body .mini-vitals>div{padding-inline:4px!important}
        body :is(.vital-grid,.mini-vitals)>div{background:none!important;border:0!important;box-shadow:none!important}
        body :is(.vital-grid,.mini-vitals) strong{font-family:monospace!important;font-variant-numeric:tabular-nums;color:${ink}!important}
        body :is(.vital-grid,.mini-vitals) small,body .panel.vitals .panel-heading *{color:${sub}!important}
        body .mini-vitals .low-reading :is(strong,.reading-ring){color:${colors.getPropertyValue('--ui-focus')}!important}
        body .mini-vitals .low-reading small::after{content:' ↓'}
        .mini-vitals .reading-ring{display:inline-block;width:16px;height:16px;vertical-align:middle;margin-left:4px;color:${sub}}
      `;
    };
    doc.head.append(style);theme();
    const light=new MutationObserver(theme);
    light.observe(document.documentElement,{attributes:true,attributeFilter:['data-light']});
    const update=()=>{
      for(const id of ['energy','hydration']){
        const node=doc.getElementById(id);
        if(node)readingRing(node.parentNode,node.textContent.replace('%',''));
        if(node)node.parentNode.classList.toggle('low-reading',parseFloat(node.textContent)<=20);
      }
    };
    const observer=new MutationObserver(update);
    doc.querySelectorAll('.mini-vitals strong').forEach(n=>observer.observe(n,{childList:true}));
    update();
    frame.contentWindow.addEventListener('pagehide',()=>{light.disconnect();observer.disconnect();},{once:true});
  });
  frame.src = 'stage-assets/studio.html'+(board==='intimate'?'?board=intimate':'');
  frame.allow = 'fullscreen';
  view.appendChild(frame);
}
window.addEventListener('message',function (event) {
  var panel = view.querySelector('.physio-page');
  if (!panel || event.source !== panel.contentWindow || event.origin !== location.origin) return;
  if (event.data?.type !== 'chaoxi-chat-draft' || typeof event.data.text !== 'string') return;
  try {
    var current = localStorage.getItem('fb:draft') || '';
    localStorage.setItem('fb:draft',[current,event.data.text].filter(Boolean).join('\n'));
  } catch (e) {
    toast('无法保存聊天草稿','bad');
    return;
  }
  location.hash = '#/chat';
});
function renderHouse() {
  head('小鱼丸的家', '', true);
  sub.dataset.outfitCurrent = '当前穿着 · ';
  refreshOutfitLabels();
  var backToChat = el('button','abtn','回到聊天');
  backToChat.onclick = function () { location.hash = '#/chat'; };
  var frame = el('iframe','house-frame');
  frame.title = '小鱼丸的家';
  var directory = 'house/official/static/';
  frame.src = directory+'three.html';
  var view3d = el('button','abtn','3D');view3d.setAttribute('aria-pressed','true');
  var view2d = el('button','abtn','2D');
  view2d.setAttribute('aria-pressed','false');
  const modes=el('div','house-modes');
  modes.setAttribute('role','group');
  modes.setAttribute('aria-label','家园视图');
  modes.append(view3d,view2d);
  function changeRoomMode(flat){
    const src=directory+(flat?'index.html':'three.html');
    if(!frame.src.endsWith(src)){frame.src=src;}
    view3d.setAttribute('aria-pressed',String(!flat));view2d.setAttribute('aria-pressed',String(flat));
  }
  view3d.onclick=()=>changeRoomMode(false);
  view2d.onclick=()=>changeRoomMode(true);
  var source = el('a','abtn','来源');
  source.href = 'house/source.html';
  source.target = '_blank';
  source.classList.add('house-source');
  backToChat.classList.add('house-return');
  actions.replaceChildren(modes,source,backToChat);
  const desktopShell=window.chrome?.webview;
  if(desktopShell){
    const yard=el('button','abtn yard-native','庭院实景');
    yard.title='打开 Unity 庭院，拖动转动视角，滚轮调整远近';
    yard.onclick=async ()=>{
      if(yard.disabled)return;
      yard.disabled=true;yard.textContent='正在打开庭院';
      const night=document.documentElement.dataset.light==='night';
      const result=await window.tideVoyage(night?'yard-night':'yard');
      yard.disabled=false;
      yard.textContent=result==='yard'||result==='busy'?'庭院实景':'重试庭院';
      if(result!=='yard')toast(result==='busy'?'夜航或庭院已打开，请关闭后重试。':
        result==='exit'?'庭院异常退出，可重新打开。':'庭院启动失败，请重试。','bad');
    };
    modes.after(yard);
  }
  frame.addEventListener('load',()=>{
    const flat=frame.contentWindow.location.pathname.endsWith('/index.html');
    view3d.setAttribute('aria-pressed',String(!flat));
    view2d.setAttribute('aria-pressed',String(flat));
  });
  view.replaceChildren(frame);
}
function showHousePhysio(physio) {
  var frame = view.querySelector('.house-frame');
  if(frame) frame.contentWindow.postMessage({
    type:'chaoxi-house-place',place:window.__chatPlace||'',physio:physio
  },location.origin);
}
window.addEventListener('message',function (event) {
  var frame = view.querySelector('.house-frame');
  if (!frame || event.source !== frame.contentWindow || event.origin !== location.origin ||
      event.data?.type !== 'chaoxi-house-ready') return;
  showHousePhysio(sharedPhysio.current());
  if(!frame.dataset.visited){
    frame.dataset.visited='1';
    setTimeout(()=>{
      if(frame.isConnected&&!document.hidden)StageCues.note('house');
    },5000);
  }
  fetch(API+'chat/boot?n=1',{cache:'no-store',signal:AbortSignal.timeout(4000)})
    .then(function (r) { return r.ok ? r.json() : null; })
    .then(function (data) { if (frame.isConnected && typeof data?.place === 'string') { window.__chatPlace=data.place; showHousePhysio(sharedPhysio.current()); } })
    .catch(function () {});
  sharedPhysio.read().catch(function () {});
});

function renderQzone() {
  head('说说', '她发出来的', true);
  setActions([{
    label: '让她发一条',
    on: function (ev) {
      ev.stopPropagation();
      var btn = ev.currentTarget || ev.target;
      if (btn) { btn.disabled = true; btn.textContent = '她在想…'; }
      fetch(API + 'qzone/post', { method: 'POST', body: '' })
        .then(function (r) {
          if (!r.ok) throw Error('发布失败');
          return r.json();
        })
        .then(function (d) {
          if (d && d.ok) {
            forgetReads(['qzone','timeline']);
            if (btn?.isConnected) renderQzone();
          }
          else if (btn) { toast(d?.error||'稍后再试');btn.disabled = false; btn.textContent = '让她发一条'; }
        })
        .catch(function () { if (btn) { btn.disabled = false; btn.textContent = '让她发一条'; } });
    }
  }]);
  loading();
  var placeholder = view.firstElementChild;
  get('qzone').then(function (d) {
    if (view.firstElementChild !== placeholder) return;
    view.innerHTML = '';
    if (!d.items || !d.items.length) {
      view.innerHTML = '<div class="empty"><b>还没发过</b></div>';
      return;
    }
    if (d.fetched_at) {
      var age = Math.round((Date.now() / 1000 - d.fetched_at) / 60);
      var ageTxt = age < 60 ? (age + ' 分钟前')
        : (age < 1440 ? (Math.round(age / 60) + ' 小时前')
          : (Math.round(age / 1440) + ' 天前'));
      var tip = el('div', 'qzage', '最后更新：' + ageTxt + '（QQ 那边断了就不会再刷新）');
      view.appendChild(tip);
    }
    var qzDayGroup = function (q) {
      if (q.ts) {
        var dd = new Date(q.ts * 1000);
        return (dd.getMonth() + 1) + ' 月 ' + dd.getDate() + ' 日';
      }
      var m = String(q.ts_cn || '').match(/^(\d{2})-(\d{2})/);
      if (m) return parseInt(m[1], 10) + ' 月 ' + parseInt(m[2], 10) + ' 日';
      return '以前发的（QQ 空间）';
    };
    var curDay = '';
    var sect = null;
    d.items.forEach(function (q) {
      var day = qzDayGroup(q);
      if (day !== curDay) {
        curDay = day;
        sect = el('div', 'sect');
        sect.appendChild(el('div', 'sect-h tl-day', day));
        view.appendChild(sect);
      }
      var e = el('div', 'mem');
      e.innerHTML = '<div style="font-size:14.5px;line-height:1.85;white-space:pre-wrap">' +
        esc(q.text) + '</div><div class="mm"><span>' + esc(q.ts_cn || '') + '</span>' +
        (q.src === 'local' ? '<span class="qznew">刚写</span>' : '') + '</div>';
      sect.appendChild(e);
    });
  }).catch(function () {
    if (view.firstElementChild === placeholder) view.innerHTML = '<div class="empty"><b>读不到</b></div>';
  });
}

/* ---------------- 记忆星图 ---------------- */
var stopSea = null;
function renderSea(openPassage) {
  head('看海','',true);
  if (!chatItems.length) chatItems = chatCacheLoad();
  var returnButton = el('button','abtn','回到聊天');
  returnButton.onclick = function () { location.hash = '#/chat'; };
  actions.replaceChildren(returnButton);

  var scene = el('section','sea-scene');
  scene.setAttribute('aria-label','灯塔湾海景');
  var poster = el('img','sea-poster');
  poster.src = Tide.landscape();
  poster.alt = '海浪拍打礁石，左边的山崖上有座灯塔';
  var canvas = el('canvas','sea-surface');
  canvas.hidden = true;
  canvas.setAttribute('aria-hidden','true');
  var hint = el('p','sea-hint','点按或拖过水面，泛起涟漪');
  hint.hidden = true;
  var controls = el('div','sea-controls');
  var ripple = el('button','sea-button','拨一下水');
  ripple.dataset.seaRipple = '';
  ripple.hidden = true;
  var wind = el('button','sea-button','微风');
  wind.dataset.seaWind = '';
  wind.hidden = true;
  wind.setAttribute('aria-pressed','false');
  var motion = el('button','sea-button','暂停海浪');
  motion.dataset.seaMotion = '';
  motion.hidden = true;
  motion.setAttribute('aria-pressed','false');
  var sound = el('button','sea-button','开启海浪声');
  sound.dataset.seaSound = '';
  sound.setAttribute('aria-pressed','false');
  sound.disabled = true;
  var volume = el('label','sea-volume','音量');
  var slider = el('input','tu-range');
  slider.type = 'range';
  slider.min = '0';
  slider.max = '100';
  slider.value = '35';
  volume.appendChild(slider);
  var immersive = el('button','sea-button','沉浸');
  immersive.dataset.seaImmersive = '';
  immersive.setAttribute('aria-pressed','false');
  var fullscreen = el('button','sea-button','全屏');
  fullscreen.dataset.seaFullscreen = '';
  fullscreen.hidden = true;
  var exitImmersive = el('button','tu-control tu-glass tu-immersive-exit','退出沉浸');
  exitImmersive.type = 'button';
  exitImmersive.hidden = true;
  var status = el('p','sea-status');
  status.setAttribute('role','status');
  controls.append(ripple,wind,motion,sound,volume,immersive,fullscreen);
  scene.append(poster,canvas,el('div','weather-layer'),hint,status,controls,exitImmersive);
  view.replaceChildren(scene);
  import('./sea.mjs').then(function (module) {
    if (!scene.isConnected) return;
    stopSea = module.mountSea(scene, {
      send: function (text, receive) {
        if (chatSeq || chatUploading || (pendingSticker && !pendingSticker.submitted)) return false;
        chatSend(text, null, [], undefined, receive);
        return true;
      },
      react: function (name) { sendStageCommand({kind:'manual',name:name}); }
    });
    sound.disabled = false;
    if(openPassage){
      history.replaceState(history.state,'','#/sea');
      scene.querySelector('.shore-passage').click();
    }
  }).catch(function () {
    if(scene.isConnected)status.textContent=openPassage?'夜航加载失败，请重新打开陪伴页':'静态海景';
  });
}

function renderStar() {
  head('记忆星图', '', true);
  setActions([]);
  loading();
  var currentRoute = location.hash;
  var renderId = renderStar.renderId = (renderStar.renderId || 0) + 1;
  Promise.allSettled([get('memory/graph'), get('diary'), get('qzone')]).then(function (res) {
    if (renderId !== renderStar.renderId || location.hash !== currentRoute) return;
    var graph = res[0].value || {}, diary = res[1].value || {}, qzone = res[2].value || {};
    var pts = [], edges = [];
    var groups = [
      ['memory', '记忆', graph.nodes || []],
      ['diary', '日记', diary.items || []],
      ['qzone', '说说', qzone.items || []]
    ];
    groups.forEach(function ([kind, label, entries]) {
      entries.forEach(function (item, index) {
        var rawTime = Number(item.created_at || item.ts);
        var time = rawTime < 1e12 ? rawTime * 1000 : rawTime;
        var date = new Date(time);
        var day = date.getTime() > 0 ? date.toLocaleDateString('zh-CN') : '';
        var weight = kind === 'memory' ? Number(item.importance != null ? item.importance * 4 : item.size) :
          kind === 'diary' ? Number(item.chars) / 60 : 1.6;
        pts.push({
          kind: kind, t: time || 0, title: item.title || label, text: item.text || item.body,
          day: item.day || item.ts_cn || day, weight: Math.max(1, Math.min(5, weight || 1.8)),
          _id: kind + ':' + (item.id != null ? item.id : index)
        });
      });
    });
    var ids = new Set(pts.map(function (entry) { return entry._id; }));
    (graph.edges || []).forEach(function (edge) {
      var a = 'memory:' + (edge.a ?? edge.source), b = 'memory:' + (edge.b ?? edge.target);
      if (ids.has(a) && ids.has(b)) edges.push({a: a, b: b, w: Number(edge.w ?? edge.weight) || 1});
    });

    view.innerHTML = '';
    if (res.every(function (result) { return result.status === 'rejected'; })) {
      view.appendChild(el('div', 'empty', '暂时没能读取星图数据。'));
      setActions([{label:'刷新',on:route}]);
      return;
    }

    var wrap = el('div', 'starwrap');
    wrap.id = 'starwrap';
    var nebula = el('img','star-nebula');
    nebula.src = 'galaxy-nebula.webp';
    nebula.alt = '';
    nebula.decoding = 'async';
    var backdrop = el('div', 'star-backdrop');
    backdrop.append(nebula);
    wrap.appendChild(backdrop);
    var cv = document.createElement('canvas');
    cv.id = 'starcanvas';
    cv.tabIndex = 0;
    cv.setAttribute('aria-label', '记忆星图。拖动或方向键旋转，滚轮或正负号缩放，回车切换星点。');
    wrap.appendChild(cv);
    var legend = el('div', 'star-legend');
    legend.setAttribute('aria-label', '按类型筛选');
    groups.forEach(function ([kind, label, entries]) {
      var button = el('button', 'star-filter');
      button.append(el('span','',label),el('b','',String(entries.length)));
      button.type = 'button';
      button.dataset.starKind = kind;
      button.disabled = !entries.length;
      button.setAttribute('aria-pressed', String(!!entries.length));
      legend.appendChild(button);
    });
    wrap.appendChild(legend);
    var guidance = el('p','star-guidance', pts.length ? '拖动旋转 · 滚轮或双指缩放' : '暂无记忆，星图还是空的。');
    wrap.appendChild(guidance);
    function updateGuidance() {
      const none = !legend.querySelector('button[aria-pressed="true"]');
      guidance.classList.toggle('empty-sky',none);
      if (pts.length) guidance.textContent = none ? '选一个分类，看看其中的星点。' : '拖动旋转 · 滚轮或双指缩放';
    }
    updateGuidance();
    if (res.some(function (result) { return result.status === 'rejected'; })) {
      setActions([{label: '刷新', on: route}]);
    }
    var detail = el('aside', 'star-detail');
    detail.hidden = true;
    detail.setAttribute('aria-live', 'polite');
    detail.innerHTML = '<button type="button" class="star-close" aria-label="关闭详情">×</button>' +
      '<div class="star-type"></div><h2 class="star-title"></h2><div class="star-copy"></div>';
    wrap.appendChild(detail);
    var controls = el('div', 'star-controls');
    controls.innerHTML = '<button type="button" data-star-view aria-pressed="false">列表</button>' +
      '<button type="button" data-motion aria-pressed="false">暂停星流</button>' +
      '<button type="button" data-zoom-out aria-label="缩小">−</button>' +
      '<button type="button" data-reset>复位</button><button type="button" data-zoom-in aria-label="放大">+</button>';
    wrap.appendChild(controls);
    var starList = el('div', 'tu-star-list');
    starList.hidden = true;
    wrap.appendChild(starList);
    view.appendChild(wrap);
    var focusStar = StarMap(cv, pts, detail, edges);
    var viewToggle = controls.querySelector('[data-star-view]');
    var types = Object.fromEntries(groups.map(function (group) { return [group[0],group[1]]; }));
    function locate(entry) {
      starList.hidden = true;
      viewToggle.setAttribute('aria-pressed', 'false');
      viewToggle.textContent = '列表';
      focusStar(entry);
      updateGuidance();
      cv.focus({preventScroll:true});
    }
    function appendBatch(host, entries, count, render) {
      let shown = 0;
      const more = el('button', 'star-more', '继续查看');
      more.type = 'button';
      function append(focus) {
        more.remove();
        const start = shown;
        shown = Math.min(entries.length, shown + count);
        entries.slice(start, shown).forEach(render);
        if (shown < entries.length) host.append(more);
        if (focus) host.children[start]?.focus();
      }
      more.onclick = () => append(true);
      append(false);
    }
    function paintStarList() {
      starList.replaceChildren();
      var activeKinds = new Set(Array.from(legend.querySelectorAll('[data-star-kind]'))
        .filter(function (b) { return b.getAttribute('aria-pressed') === 'true'; })
        .map(function (b) { return b.dataset.starKind; }));
      var rows = pts.filter(function (p) { return activeKinds.has(p.kind); })
        .sort(function (a,b) { return b.t - a.t || b.weight - a.weight; });
      var header = el('div', 'tu-star-list-head');
      header.append(el('strong', '', '星点索引'), el('span', '', rows.length + ' 条'));
      starList.appendChild(header);
      if (!rows.length) { starList.appendChild(el('p', 'tu-note', pts.length ? '选一个分类，看看其中的星点。' : '还没有星点。')); return; }
      var body = el('div', 'tu-star-list-body');
      appendBatch(body, rows, 80, function (entry) {
        var row = el('button', 'tu-star-row');
        row.type = 'button';
        row.dataset.starKind = entry.kind;
        row.append(
          el('span', 'tu-star-kind', types[entry.kind] || '记忆'),
          el('strong', '', entry.title),
          el('span', 'tu-star-excerpt', String(entry.text || '').slice(0, 72)),
          el('time', '', entry.day || '')
        );
        row.onclick = () => locate(entry);
        body.appendChild(row);
      });
      starList.appendChild(body);
    }
    viewToggle.onclick = function () {
      if (!finder.hidden) closeFinder(viewToggle);
      var open = starList.hidden;
      starList.hidden = !open;
      viewToggle.setAttribute('aria-pressed', String(open));
      viewToggle.textContent = open ? '星图' : '列表';
      if (open) paintStarList();
    };
    legend.addEventListener('click', function () { updateGuidance(); if (!starList.hidden) paintStarList(); });
    var finderButton = el('button','star-find-toggle','找星点');
    finderButton.setAttribute('aria-expanded','false');
    finderButton.setAttribute('aria-controls','starFinder');
    var finder = el('form','star-finder');
    finder.id = 'starFinder';
    finder.hidden = true;
    var input = el('input');
    input.type = 'search';
    input.placeholder = '搜索标题、正文或日期';
    input.setAttribute('aria-label','搜索星点');
    var results = el('div','star-finder-results');
    var status = el('p','star-finder-status');
    status.setAttribute('role','status');
    var index = pts.slice().sort(function (a,b) { return b.t-a.t || b.weight-a.weight; })
      .map(function (entry) {
        return {entry, title:String(entry.title).toLowerCase(),
          searchable:[entry.title,entry.text,entry.day,recordDay(entry.day)||recordDay(entry.t),types[entry.kind]].join(' ').toLowerCase()};
      });
    function closeFinder(nextFocus) {
      finder.hidden = true;
      finderButton.setAttribute('aria-expanded','false');
      nextFocus.focus();
    }
    function search() {
      var query = input.value.trim().toLowerCase();
      var matches = query ? index.filter(function (item) { return item.searchable.includes(query); }) : index;
      if (query) matches.sort(function (a,b) { return Number(b.title.includes(query))-Number(a.title.includes(query)); });
      results.replaceChildren();
      status.textContent = !index.length ? '星图还没有可查找的内容' : !matches.length ? '没有找到匹配的星点' :
        query ? matches.length+' 个结果' : '最近的星点';
      appendBatch(results, matches, 24, function (item) {
        var entry = item.entry;
        var result = el('button','star-finder-result');
        result.type = 'button';
        result.dataset.starKind = entry.kind;
        result.append(el('strong','',entry.title),el('span','',[types[entry.kind],entry.day].filter(Boolean).join(' · ')));
        const body = String(entry.text || '');
        const hit = body.toLowerCase().indexOf(query);
        if (query && hit >= 0 && !item.title.includes(query)) {
          result.append(el('span','star-match',(hit > 12 ? '…' : '') + body.slice(Math.max(0,hit-12),hit+query.length+28)));
        }
        result.onclick = function () {
          closeFinder(cv);
          locate(entry);
        };
        results.appendChild(result);
      });
    }
    finderButton.onclick = function () {
      if (!finder.hidden) return closeFinder(finderButton);
      if (!starList.hidden) viewToggle.click();
      finder.hidden = false;
      finderButton.setAttribute('aria-expanded','true');
      search();
      input.focus();
    };
    finder.onsubmit = function (event) { event.preventDefault(); results.firstElementChild?.click(); };
    finder.onkeydown = function (event) {
      if (event.key === 'Escape') {
        event.preventDefault();
        closeFinder(finderButton);
      }
    };
    input.oninput = search;
    finder.append(input,status,results);
    wrap.append(finderButton,finder);
  });
}
/* ---------------- 聊天 v4（不经过 QQ，直连 /api/chat） ---------------- */
var CHATKEY = 'fb:chatlog2';
var EMOJIS = ['( ˘•ω•˘ )', '(๑´ω`๑)', '(￣^￣)', '(´,,•ω•,,)', '(>_<)',
  '(・ω・)', '(｡･ω･｡)', '(*/ω＼*)', '(´-ω-`)', '(๑•̀ㅂ•́)و✧',
  '( ￣ー￣)', '(づ￣ 3￣)づ', '(๑•́ ₃ •̀๑)', '(눈_눈)', 'ヽ(ˋДˊ)ノ'];
var EMOJIS2 = ['😊', '😳', '😤', '🥺', '😴', '😭', '😏', '🤍',
  '🍜', '🍙', '☕', '🌙', '✨', '🐟', '💤', '🎧'];

var chatSeq = 0;
var chatItems = [];
var chatRows = new WeakMap();
var chatAuto = false;
try { chatAuto = localStorage.getItem('fb:tts') === '1'; } catch (e) {}
var chatAudio = null;
function chatSpeakStop() {
  Tide.voice.stop();
  const audio = chatAudio;
  chatAudio = null;
  if (audio) {
    audio.pause();
    audio.removeAttribute('src');
    audio.load();
  }
}
function chatSpeak(txt, btn, requestedVoice, face) {
  txt = String(txt || '').trim();
  if (!txt || Tide.voice.silent()) return;
  chatSpeakStop();
  try {
    var voice = requestedVoice || chatVoice;
    if (voice === 'breeze-r03-v2') {
      Tide.voice.read(txt,btn,face);
      return;
    }
    var u = API + 'chat/tts?t=' + encodeURIComponent(txt.slice(0, 220));
    if (voice) u += '&v=' + encodeURIComponent(voice);
    if (chatRate) u += '&r=' + encodeURIComponent(chatRate);
    const audio = chatAudio = new Audio(u);
    Tide.voice.follow(audio,face,btn);
    const finish = () => { if (chatAudio === audio) chatSpeakStop(); };
    audio.addEventListener('ended',finish,{once:true});
    audio.addEventListener('error',finish,{once:true});
    audio.play()?.catch(finish);
  } catch (e) { chatSpeakStop(); }
}
function chatActions() {
  return [];
}

function chatToggleAuto() {
  chatAuto = !chatAuto;
  try { localStorage.setItem('fb:tts', chatAuto ? '1' : '0'); } catch (e) {}
  renderChatActions();
  try {
    fetch(API + 'chat/cfg', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ tts_auto: chatAuto })
    }).catch(function () {});
  } catch (e) {}
}
function cfgSyncTts() {
  fetch(API + 'chat/cfg', { cache: 'no-store' })
    .then(function (r) { return r.json(); })
    .then(function (d) {
      if (!d || !d.cfg) return;
      if (d.cfg.tts_voice) syncVoice(d.cfg.tts_voice);
      if (d.cfg.tts_rate) chatRate = d.cfg.tts_rate;
      var rl = document.getElementById('cratelab');
      if (rl) rl.textContent = '语速 ' + chatRateName();
      var lab2 = document.getElementById('cvoicelab');
      if (lab2) lab2.textContent = '音色 ' + chatVoiceName();
      var srv = !!d.cfg.tts_auto;
      var local = false;
      try { local = localStorage.getItem('fb:tts') === '1'; } catch (e) {}
      if (srv !== local) {
        chatAuto = srv;
        try { localStorage.setItem('fb:tts', srv ? '1' : '0'); } catch (e) {}
        renderChatActions();
      }
    }).catch(function () {});
}

function chatCacheSave() {
  try { localStorage.setItem(CHATKEY, JSON.stringify(chatItems.slice(-200))); } catch (e) {}
}
function chatCacheLoad() {
  try { return JSON.parse(localStorage.getItem(CHATKEY)) || []; } catch (e) { return []; }
}
function chatHm(ts) {
  var d = new Date((ts || 0) * 1000);
  var h = d.getHours(), m = d.getMinutes();
  return (h < 10 ? '0' : '') + h + ':' + (m < 10 ? '0' : '') + m;
}
function chatDay(ts) {
  var d = new Date((ts || 0) * 1000);
  return d.getFullYear() + '-' + (d.getMonth() + 1) + '-' + d.getDate();
}
function chatDayName(ts) {
  var d = new Date((ts || 0) * 1000);
  var now = new Date();
  if (chatDay(ts) === chatDay(now.getTime() / 1000)) return '今天';
  var y = new Date(now.getTime() - 86400000);
  if (chatDay(ts) === chatDay(y.getTime() / 1000)) return '昨天';
  return (d.getMonth() + 1) + '月' + d.getDate() + '日';
}
function chatBox() { return document.getElementById('cbox'); }
function chatScroll() {
  var b = chatBox();
  if (b) { chatFollowTail = true; b.scrollTop = b.scrollHeight; chatShowJump(false); }
}
function chatNearBottom() {
  var b = chatBox();
  if (!b) return true;
  return b.scrollHeight - b.scrollTop - b.clientHeight < 36;
}
var chatFollowFrame = 0;
function chatMaybeScroll() {
  if (chatFollowFrame) return;
  var box = chatBox();
  if (!box) return;
  chatFollowFrame = requestAnimationFrame(function () {
    chatFollowFrame = 0;
    if (box !== chatBox()) return;
    if (chatFollowTail) chatScroll();
    else chatShowJump(true);
  });
}
function chatShowJump(on) {
  var j = document.getElementById('cjump');
  if (j) j.style.display = on ? 'block' : 'none';
}

function chatImgParts(m) {
  var box = document.getElementById('cbox');
  return box || null;
}

function chatDelete(m) {
  if (!window.confirm('删掉这条？')) return;
  function done() {
    chatItems = chatItems.filter(function (x) { return m.id ? x.id !== m.id : x !== m; });
    if (m.id) {
      var saved = chatSaved();
      if (saved.pin?.id === m.id) saved.pin = null;
      delete saved.favorites[m.id];
      chatSaveBookmarks(saved);
    }
    chatCacheSave();
    chatLocalCache.save(chatItems);
    chatRenderAll();
  }
  if (m.id) {
    fetch(API + 'chat/drop', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ id: m.id })
    }).then(async function (response) {
      if (!response.ok || (await response.json()).ok === false) throw new Error('删除失败');
      done();
    }).catch(function () { toast('未能删除，请检查连接后重试','bad'); });
  } else {
    done();
  }
}

function chatReactKey(m) {
  return String(m.id || ('t' + Math.round((m.ts || 0) * 1000)));
}
function chatReacts() {
  try { return JSON.parse(localStorage.getItem('fb:reacts')) || {}; } catch (e) { return {}; }
}
function chatReactSave(d) {
  try { localStorage.setItem('fb:reacts', JSON.stringify(d)); } catch (e) {}
}
function chatToggleReact(m, reaction) {
  var d = chatReacts();
  var k = chatReactKey(m);
  if (d[k] === reaction) { delete d[k]; m.react = ''; } else { d[k] = reaction; m.react = reaction; }
  chatReactSave(d);
  var row = chatRows.get(m);
  var button = row?.querySelector('.creact');
  if (button) button.textContent = m.react || '♡';
  var badge = row?.querySelector('.crbadge');
  if (badge) { badge.hidden = !m.react; badge.textContent = m.react || ''; }
}

function chatSaved() {
  try { return JSON.parse(localStorage.getItem('fb:bookmarks')) || {pin:null,favorites:{}}; }
  catch (e) { return {pin:null,favorites:{}}; }
}
function chatSaveBookmarks(saved) {
  try {
    localStorage.setItem('fb:bookmarks',JSON.stringify(saved));
    chatRenderPin();
  } catch (e) { toast('本机存储不足，未能保存','bad'); }
}
function chatMessageSummary(m) {
  return (m.parts || []).map(function (p) { return p.t === 'img' ? '[图片]' : p.v || ''; })
    .filter(Boolean).join(' ').slice(0,160) || m.text || '消息';
}
function chatLinkify(node, text) {
  var pattern = /https?:\/\/[^\s<>"，。！？]+/gi;
  var offset = 0;
  for (const match of text.matchAll(pattern)) {
    var raw = match[0].replace(/[)\]，。！？,.!?;]+$/u,'');
    var url;
    try { url = new URL(raw); } catch (e) { continue; }
    var link = el('a','chat-link',raw);
    link.href = url.href;
    link.target = '_blank';
    link.rel = 'noopener noreferrer';
    node.append(text.slice(offset,match.index), link);
    offset = match.index + raw.length;
  }
  node.append(text.slice(offset));
}
function chatBookmark(m, type) {
  var saved = chatSaved();
  var entry = {id:m.id, text:chatMessageSummary(m), who:m.who, ts:m.ts};
  if (type === 'pin') saved.pin = saved.pin?.id === m.id ? null : entry;
  else if (saved.favorites[m.id]) delete saved.favorites[m.id];
  else saved.favorites[m.id] = entry;
  chatSaveBookmarks(saved);
}
function chatRenderPin() {
  var bar = document.getElementById('chatPin');
  if (!bar) return;
  var pin = chatSaved().pin;
  bar.replaceChildren();
  bar.hidden = !pin;
  if (!pin) return;
  var jump = el('button','chat-pin-jump');
  jump.append(el('strong','','置顶消息'),el('span','',pin.text));
  jump.onclick = function () { void chatJumpTo(pin.id,chatBox()); };
  var clear = el('button','chat-pin-clear','×');
  clear.setAttribute('aria-label','取消置顶');
  clear.onclick = function () { chatBookmark(pin,'pin'); };
  bar.append(jump,clear);
}

/* Paste, drop and file picker use the same attachment draft. */
var chatAttachmentDraft = [];
var chatUploading = false;
var chatScrollMemo = 0;
var chatFollowTail = true;
var chatChange = 0;
var chatStreamRow = null;
var chatViewportObserver = null;

function chatStageFiles(files) {
  if (chatUploading) return;
  var images = Array.from(files || []).filter(function (file) { return file?.type.startsWith('image/'); });
  if (!images.length) { toast('请选择图片','bad'); return; }
  images.forEach(function (file) {
    chatAttachmentDraft.push({file:file,url:URL.createObjectURL(file),uploaded:null});
  });
  chatRenderAttachments();
}

function chatRenderAttachments() {
  var tray = document.getElementById('chatAttachments');
  if (!tray) return;
  tray.replaceChildren();
  tray.hidden = !chatAttachmentDraft.length;
  chatAttachmentDraft.forEach(function (item) {
    var cell = el('div','chat-attachment');
    var picture = el('img');
    picture.src = item.url;
    picture.alt = item.file.name || '待发图片';
    picture.title = picture.alt;
    var remove = el('button','','×');
    remove.type = 'button';
    remove.disabled = chatUploading;
    remove.setAttribute('aria-label','移除 ' + picture.alt);
    remove.onclick = function () {
      chatAttachmentDraft = chatAttachmentDraft.filter(function (entry) { return entry !== item; });
      URL.revokeObjectURL(item.url);
      chatRenderAttachments();
      chatMaybeScroll();
    };
    cell.append(picture,remove);
    tray.appendChild(cell);
  });
  if (chatUploading) tray.appendChild(el('span','chat-upload-status','正在上传图片…'));
}

function chatPasteImage(event) {
  var images = Array.from(event.clipboardData?.items || [])
    .filter(function (item) { return item.type.startsWith('image/'); })
    .map(function (item) { return item.getAsFile(); }).filter(Boolean);
  if (!images.length) return;
  event.preventDefault();
  chatStageFiles(images);
}

function chatDropImage(event) {
  if (!event.dataTransfer?.files.length) return;
  event.preventDefault();
  chatStageFiles(event.dataTransfer.files);
}

/* 首屏只做「把消息画出来」，其它请求等空闲再发 */
function chatAfterPaint(fn) {
  var run = function () { try { fn(); } catch (e) {} };
  if (window.requestIdleCallback) {
    requestIdleCallback(run, { timeout: 800 });
  } else {
    setTimeout(run, 260);
  }
}

/* 本地缓存最近 40 条：再打开时先秒画出来，再和服务器对齐 */
var chatLocalCache = {
  key: 'fb:msgs',
  save: function (items) {
    try {
      var tail = (items || []).slice(-40).map(function (m) {
        return { id: m.id, who: m.who, ts: m.ts, parts: m.parts };
      });
      localStorage.setItem(this.key, JSON.stringify(tail));
    } catch (e) {}
  },
  load: function () {
    try {
      var raw = localStorage.getItem(this.key);
      if (!raw) return [];
      var arr = JSON.parse(raw);
      return Array.isArray(arr) ? arr : [];
    } catch (e) { return []; }
  }
};

function chatSkeleton(on) {
  var box = chatBox();
  if (!box) return;
  var old = document.getElementById('chatskel');
  if (!on) { if (old) old.remove(); return; }
  if (old) return;
  var w = document.createElement('div');
  w.id = 'chatskel';
  w.innerHTML = '<div class="skel" style="width:58%"></div>' +
    '<div class="skel" style="width:44%;margin-left:auto"></div>' +
    '<div class="skel" style="width:66%"></div>';
  box.appendChild(w);
}

/* ===== Live2D 舞台：左侧一小块，动作由她说的话驱动 ===== */
var stageFrame = null;
var stageReady = false;
var stageCatalog = null;
var lastStageTurn, waitingStage;

function stageMount() {
  var side = document.getElementById('side');
  if (!side || stageFrame) return;

  var box = document.getElementById('stagePane');
  var f = document.getElementById('stageFrame');
  var poster = document.getElementById('stagePoster');
  var controls = el('div', 'stage-controls');
  var dance = el('button', 'stage-dance', '跳舞');
  dance.id = 'stageDance';
  dance.disabled = true;
  var manual = el('button','stage-dance','动作与表情');
  manual.id = 'stageActions';
  manual.disabled = true;
  var quick=el('button','stage-dance','快捷换装');
  quick.id='stageQuick';
  quick.onclick=()=>TideUI.open('换装');
  controls.append(dance,manual,quick);
  var retry = el('button','stage-dance','重试加载');
  retry.hidden = true;
  controls.appendChild(retry);
  var actionFeedback = el('div','stage-action-feedback');
  actionFeedback.id = 'stageActionFeedback';
  actionFeedback.setAttribute('role','status');
  actionFeedback.hidden = true;
  var actionFeedbackTimer = 0;
  var startupTimer = 0;
  box.append(actionFeedback, controls);
  stageFrame = f;

  dance.onclick = function () {
    if (dance.getAttribute('aria-pressed') === 'true') sendStageCommand({kind:'dance',style:'stop'});
    else stagePicker(true);
  };
  manual.onclick = function () { stagePicker(false); };
  retry.onclick = function () {
    retry.hidden = true;
    stageReady=false;stageCatalog=null;dance.disabled=manual.disabled=true;
    TideUI.close();
    f.src = 'live2d-stage.html';
    startupTimer = setTimeout(function () { receive({type:'chaoxi-unavailable'}); },12000);
  };
  function receive(data) {
    TideUI.receive(data);
    if (data?.type === 'chaoxi-ready') {
      clearTimeout(startupTimer);
      retry.hidden = true;
      stageReady = true;
      if (waitingStage && performance.now()-waitingStage.at<4500) stageFace(waitingStage.face);
      waitingStage=null;
      box.classList.add('ok');
      poster.remove();
      syncStage();
      if (chatPhysio) sendStageCommand({kind:'physio',state:chatPhysio});
    } else if (data?.type === 'chaoxi-catalog') {
      stageCatalog = data;
      dance.disabled = manual.disabled = false;
    } else if (data?.type === 'chaoxi-touch') {
      if(!document.body.matches('.home-mode,.chat-mode') || document.hidden ||
         document.querySelector('dialog[open],.tu-drawer') || document.getElementById('cin')?.value ||
         chatSeq || Tide.stage()?.speaking) return;
      const line=Tide.touchLine(data.zone);
      if(!line)return;
      StageCues.dismiss();
      actionFeedback.textContent=line;
      actionFeedback.hidden=false;
      clearTimeout(actionFeedbackTimer);
      actionFeedbackTimer=setTimeout(()=>{actionFeedback.hidden=true;},2800);
    } else if (data?.type === 'chaoxi-action-result') {
      StageCues.dismiss();
      actionFeedback.textContent = TideUI.title(data.label);
      actionFeedback.hidden = false;
      clearTimeout(actionFeedbackTimer);
      actionFeedbackTimer = setTimeout(function () { actionFeedback.hidden = true; },1800);
    } else if (data?.type === 'chaoxi-action-error') {
      toast('这次没能播放，请重试','bad');
    } else if (data?.type === 'chaoxi-dance') {
      dance.textContent = data.playing ? '停止跳舞' : '跳舞';
      dance.setAttribute('aria-pressed', String(data.playing));
    } else if (data?.type === 'chaoxi-unavailable') {
      clearTimeout(startupTimer);
      retry.hidden = false;
    }
  }
  window.addEventListener('message', function (event) {
    if (event.source === f.contentWindow && event.origin === location.origin) receive(event.data);
  });
  startupTimer = setTimeout(function () { receive({type:'chaoxi-unavailable'}); },12000);
  if (!f.hasAttribute('src')) f.src = 'live2d-stage.html';
  else if (f.contentWindow.PhysioStudio?.catalog) {
    receive({type:'chaoxi-ready'});
    receive(f.contentWindow.PhysioStudio.catalog);
  } else if (f.contentDocument?.body?.dataset.live2d === 'error') receive({type:'chaoxi-unavailable'});
}

function sendStageCommand(command) {
  if (!stageReady || !stageFrame) return;
  stageFrame.contentWindow.postMessage({type:'chaoxi',...command},location.origin);
}

function stagePicker(danceOnly) {
  if (stageCatalog) TideUI.open(danceOnly?'舞蹈':'全部');
}

function stageFace(face) {
  if (!face || !(face.group || face.expr) || (face.turn && face.turn===lastStageTurn)) return;
  if (!stageReady || !stageFrame) { waitingStage={at:performance.now(),face:face}; return; }
  if (face.turn) lastStageTurn=face.turn;
  sendStageCommand({kind:'reaction',group:face.group,index:face.index || 0,name:face.expr,turn:face.turn,cue:face.cue});
}

// The same boundaries apply to local sends, history pages and live replies.
function appendChatRow(host, message, previous, unread, reactions) {
  const dated = message.ts > 0 && Number.isFinite(new Date(message.ts*1000).getTime());
  const newDay = dated && (!previous?.ts || chatDay(previous.ts) !== chatDay(message.ts));
  const gap = dated && previous?.ts ? message.ts - previous.ts : Infinity;
  if (newDay || (dated && gap >= 600)) {
    const label = newDay ? chatDayName(message.ts) : chatHm(message.ts);
    const time = el('time', newDay ? 'cday' : 'cday time-gap', label);
    time.dateTime = new Date(message.ts*1000).toISOString();
    host.append(time);
  }
  if (unread) host.append(el('div', 'cunread', '以下是新消息'));
  const continued = !newDay && !unread && gap >= 0 && gap < 180 &&
    previous?.who === message.who && !previous.failed && !message.failed;
  const row = chatMessageEl(message,reactions,continued);
  host.append(row);
  return row;
}

var chatAnimReady = 0;
function chatMarkReady() {
  requestAnimationFrame(function () { chatAnimReady = 1; });
}

function chatPhoto(message, part, jump) {
  return {
    src:part.local || (API+'chat/img?id='+encodeURIComponent(part.id)+'&w=1400'),
    caption:chatDayName(message.ts)+' '+chatHm(message.ts),
    jump:message.id > 0 ? function () { jump(message.id); } : null
  };
}
function chatOpenPhoto(message, part) {
  var photos = [], selected = -1;
  var box = chatBox();
  function jump(id) { void chatJumpTo(id,box); }
  chatItems.forEach(function (item) {
    (item.parts || []).forEach(function (media) {
      if (media.t !== 'img' || !(media.id || media.local)) return;
      if (item === message && media === part) selected = photos.length;
      photos.push(chatPhoto(item,media,jump));
    });
  });
  if (selected < 0) lightbox(null,null,[chatPhoto(message,part,jump)],0);
  else lightbox(null,null,photos,selected);
}

/* 图片消息：右键/长按给「保存」「看大图」 */
function chatMenuImage(ev, m, p, full) {
  ev.preventDefault();
  ev.stopPropagation();
  var items = [
    ['保存图片', function () {
      var a = document.createElement('a');
      a.href = full || (API + 'chat/img?id=' + encodeURIComponent(p.id));
      a.download = 'xiaoyuwan-' + Date.now() + '.jpg';
      a.target = '_blank';
      document.body.appendChild(a);
      a.click();
      a.remove();
    }],
    ['看大图', function () { chatOpenPhoto(m,p); }]
  ];
  chatMenu(ev,m,'',items);
}

var chatMenuEl = null;
var chatSelection = null;
function chatRenderSelection() {
  var box = chatBox();
  var toolbar = document.getElementById('chatSelection');
  if (!box || !toolbar) return;
  toolbar.hidden = !chatSelection;
  var count = chatSelection?.size || 0;
  toolbar.querySelector('span').textContent = '已选 '+count+' 条';
  toolbar.querySelector('.chat-copy-selected').disabled = count === 0;
  box.classList.toggle('chat-selecting',!!chatSelection);
  box.querySelectorAll('.chat-select-one').forEach(function (input) {
    input.checked = chatSelection?.has(Number(input.value)) || false;
  });
}
function chatSelectMessage(id) {
  if (!chatSelection) chatSelection = new Set();
  if (chatSelection.has(id)) chatSelection.delete(id);
  else chatSelection.add(id);
  chatRenderSelection();
}
function chatMenuClose() {
  if (chatMenuEl && chatMenuEl.parentNode) chatMenuEl.remove();
  chatMenuEl = null;
}
function chatMenu(ev, m, text, mediaItems) {
  ev.preventDefault();
  chatMenuClose();
  var box = document.createElement('div');
  box.className = 'cmenu';
  var items = (mediaItems || []).slice();
  if (text) items.push(['复制', function () { chatCopy(text); }]);
  items.push(['引用回复', function () { chatQuoteSet(m); }]);
  if (m.id) {
    var saved = chatSaved();
    items.push([saved.pin?.id === m.id ? '取消置顶' : '置顶消息',function () { chatBookmark(m,'pin'); }]);
    items.push([saved.favorites[m.id] ? '取消收藏' : '收藏消息',function () { chatBookmark(m,'favorite'); }]);
    items.push(['多选',function () { chatSelectMessage(m.id); }]);
  }
  items.push(['删除',function () { chatDelete(m); }]);
  if (m.who !== 'me' && !m.failed) {
    var reacts = el('div','chat-reaction-menu');
    for (const [emoji,label] of [['❤','喜欢'],['👍','赞'],['😂','笑哭'],['😮','惊讶'],['😢','难过']]) {
      var reaction = el('button','',emoji);
      reaction.setAttribute('aria-label',label);
      reaction.setAttribute('aria-pressed',String(chatReacts()[chatReactKey(m)] === emoji));
      reaction.onclick = function (e) { e.stopPropagation(); chatMenuClose(); chatToggleReact(m,emoji); };
      reacts.appendChild(reaction);
    }
    box.appendChild(reacts);
  }
  items.forEach(function (it) {
    var b = document.createElement('button');
    b.textContent = it[0];
    b.onclick = function (e) { e.stopPropagation(); chatMenuClose(); it[1](); };
    box.appendChild(b);
  });
  var point = ev.touches?.[0] || ev;
  var anchor = ev.currentTarget?.getBoundingClientRect?.();
  var x = point.clientX || anchor?.left || 40;
  var y = point.clientY || anchor?.bottom || 40;
  document.body.appendChild(box);
  box.style.left = Math.max(6,Math.min(x,innerWidth - box.offsetWidth - 6)) + 'px';
  box.style.top = Math.max(6,Math.min(y,innerHeight - box.offsetHeight - 6)) + 'px';
  chatMenuEl = box;
  if (ev.type === 'click' && ev.detail === 0) box.querySelector('button')?.focus();
}
document.addEventListener('click',function (event) { if (!chatMenuEl?.contains(event.target)) chatMenuClose(); },true);
document.addEventListener('scroll', chatMenuClose, true);
document.addEventListener('keydown',function (event) { if (event.key === 'Escape') chatMenuClose(); });

function chatMessageEl(m, savedReactions, continued = false) {
  var row = el('div', 'crow ' + (m.who === 'me' ? 'me' : 'her') +
    (continued ? ' cont' : '') + (chatAnimReady ? ' new' : ''));
  if (m.id) {
    row.dataset.messageId = m.id;
    var select = el('input','chat-select-one');
    select.type = 'checkbox';
    select.value = m.id;
    select.checked = chatSelection?.has(m.id) || false;
    select.setAttribute('aria-label','选择 '+chatHm(m.ts)+' 的消息');
    select.onchange = function () { chatSelectMessage(m.id); };
    row.appendChild(select);
  }
  const playing = chatRows.get(m)?.querySelector('.cspeak.playing');
  chatRows.set(m,row);
  var av = el('div','cav' + (m.who === 'me' ? '' : ' her has-img'),m.who === 'me' ? '我' : '');
  if (m.who !== 'me') {
    av.style.backgroundImage = 'url(her-temp.webp)';
    av.setAttribute('aria-label','小鱼丸');
  }
  var col = el('div', 'ccol');
  var parts = m.parts || (m.text ? [{ t: 'text', v: m.text }] : []);
  parts.forEach(function (p, partIndex) {
    if (p.t === 'img') {
      var im = document.createElement('img');
      im.className = 'sticker';
      im.alt=p.desc||'聊天图片';
      im.loading = 'lazy';
      im.decoding = 'async';
      var full = p.local || (API + 'chat/img?id=' + encodeURIComponent(p.id) + '&w=1400');
      im.src = p.local || (API + 'chat/img?id=' + encodeURIComponent(p.id) + '&w=520');
      im.dataset.full = full;
      im.tabIndex = 0;
      im.setAttribute('role','button');
      im.onkeydown = function (event) {
        if (event.key === 'Enter' || event.key === ' ') { event.preventDefault(); im.click(); }
      };
      im.onclick = function () { chatOpenPhoto(m,p); };
      im.oncontextmenu = function (ev) { chatMenuImage(ev, m, p, im.dataset.full); };
      (function (node, part, full) {
        var timer = null;
        node.addEventListener('touchstart', function (ev) {
          timer = setTimeout(function () { chatMenuImage(ev, m, part, full); }, 520);
        }, { passive: true });
        node.addEventListener('touchend', function () { clearTimeout(timer); }, { passive: true });
        node.addEventListener('touchmove', function () { clearTimeout(timer); }, { passive: true });
      })(im, p, im.dataset.full);
      im.onload = chatMaybeScroll;
      col.appendChild(im);
      if (p.desc) {
        col.appendChild(el('div', 'imgdesc', p.desc));
      }
    } else if (p.v) {
      /* 她一段话里用空行分段时，拆成多个气泡 —— 像真人一条条发 */
      var segs = String(p.v).split(/\n{2,}/).map(function (x) { return x.trim(); })
        .filter(function (x) { return x; });
      if (!segs.length) segs = [String(p.v)];
      segs.forEach(function (seg, si) {
        var b = el('div', 'msg ' + (m.who === 'me' ? 'me' : 'her') +
          (si ? ' msg2' : ''));
        if (m.who === 'me' && si === 0 && /^> (?:我|她)：/.test(seg)) {
          b.classList.add('chat-quoted-message');
          b.textContent = seg.slice(2);
        } else chatLinkify(b,seg);
        b.oncontextmenu = function (ev) { chatMenu(ev, m, seg); };
        (function (node, segText) {
          var timer = null;
          node.addEventListener('touchstart', function (ev) {
            timer = setTimeout(function () {
              chatMenu(ev, m, segText);
            }, 520);
          }, { passive: true });
          node.addEventListener('touchend', function () { clearTimeout(timer); }, { passive: true });
          node.addEventListener('touchmove', function () { clearTimeout(timer); }, { passive: true });
        })(b, seg);
        col.appendChild(b);
      });
      if (m.who !== 'me') {
        if (playing?.dataset.part === String(partIndex)) {
          col.append(playing);
          return;
        }
        var sp = el('button', 'cspeak');
        sp.dataset.part = partIndex;
        sp.innerHTML = '<span class="sp-ico">▶</span>' +
          '<span class="sp-bars"><i></i><i></i><i></i><i></i></span>' +
          '<span class="sp-prog"></span>';
        sp.setAttribute('aria-pressed','false');
        sp.title = '听她念';
        sp.setAttribute('aria-label','播放或停止这条语音');
        sp.onclick = function () {
          if (sp.classList.contains('playing')) { chatSpeakStop(); return; }
          chatSpeak(p.v, sp, undefined, m.parts?.[0]?.stage);
        };
        col.appendChild(sp);
      }
    }
  });
  if (m.failed) {
    var r = el('button', 'cretry', '重发');
    r.onclick = function () { chatRetry(m); };
    col.appendChild(r);
  }
  if (m.who === 'me' && !m.failed) {
    col.appendChild(el('span', 'ctick', '✓'));
  }
  var reacts = savedReactions || chatReacts();
  var rk = chatReactKey(m);
  if (!m.react && reacts[rk]) m.react = reacts[rk];
  if (m.who !== 'me') {
    var rb = el('button', 'creact', m.react || '♡');
    rb.title = '回应消息';
    rb.onclick = function (ev) { chatMenu(ev,m,chatMessageSummary(m)); };
    col.appendChild(rb);
  }
  var badge = el('div', 'crbadge', m.react);
  badge.hidden = !m.react;
  col.appendChild(badge);
  var t = el('button', 'ctm');
  t.append(el('time','',m.ts ? chatHm(m.ts) : ''));
  t.appendChild(el('span','message-options-dot','···'));
  t.title = (m.ts ? chatHm(m.ts)+' ' : '') + '消息选项';
  t.setAttribute('aria-label', t.title);
  t.onclick = function (ev) { chatMenu(ev,m,chatMessageSummary(m)); };
  var meta=el('div','message-meta');
  col.querySelectorAll('.cspeak,.creact,.ctick,.crbadge').forEach(function(item){meta.appendChild(item);});
  meta.appendChild(t);
  col.appendChild(meta);
  av.onclick = function () { chatStatus(); };
  if (m.partial) col.appendChild(el('span','chat-partial-note','回复未收完整'));
  row.appendChild(av);
  row.appendChild(col);
  return row;
}

function chatRenderAll() {
  var box = chatBox();
  if (!box) return;
  var anchor;
  if (!chatFollowTail) {
    var rect = box.getBoundingClientRect();
    var first = document.elementsFromPoint(rect.left+rect.width/2,rect.top+13)
      .map(function (node) { return node.closest('.crow[data-message-id]'); })
      .find(function (node) { return node?.parentNode === box; });
    if (first) anchor = {id:first.dataset.messageId,top:first.getBoundingClientRect().top};
  }
  var updated = document.createDocumentFragment();
  if (chatOldest) {
    var older = el('button','cmore',chatOlderAvailable ? '↑ 加载更早' : '没有更早的消息');
    older.id = 'cmore';
    older.disabled = !chatOlderAvailable || chatLoadingOlder;
    older.onclick = chatLoadMore;
    updated.appendChild(older);
  }
  if (!chatItems.length) {
    var intro = el('div','msg sys chat-intro');
    intro.setAttribute('aria-hidden','true');
    intro.setAttribute('role','presentation');
    updated.appendChild(intro);
  }
  const composer=document.getElementById('cin');
  if(composer&&!composer.disabled)composer.placeholder=chatItems.length?'和她说点什么…':'今天想和小鱼丸聊什么？';
  var lineDrawn = false;
  chatAnimReady = 0;
  var savedReactions = chatReacts();
  chatItems.forEach(function (m, index) {
    const unread = m.unread && !lineDrawn;
    if (unread) lineDrawn = true;
    appendChatRow(updated,m,chatItems[index-1],unread,savedReactions);
  });
  if (pendingSticker?.preview) updated.appendChild(pendingSticker.preview);
  if (chatStreamRow) updated.appendChild(chatStreamRow);
  box.replaceChildren(updated);
  chatMarkReady();
  if (!chatFollowTail) {
    box.scrollTop = chatScrollMemo;
    var match = anchor && box.querySelector('[data-message-id="'+anchor.id+'"]');
    if (match) box.scrollTop += match.getBoundingClientRect().top-anchor.top;
    chatShowJump(!chatNearBottom());
    return !!match;
  } else {
    chatScroll();
  }
}

function chatPush(m, alreadyAnnounced=false) {
  if (!alreadyAnnounced && !m.failed) window.tideTone?.(m.who === 'me' ? 'send' : 'reply');
  chatChange++;
  chatItems.push(m);
  if (chatItems.length > 400) chatItems = chatItems.slice(-300);
  chatCacheSave();
  var box = chatBox();
  if (!box) return;
  box.querySelector('.msg.sys')?.remove();
  var prev = chatItems[chatItems.length - 2];
  const row = appendChatRow(box,m,prev,false);
  chatMaybeScroll();
  return row;
}

function chatTyping(on) {
  var box = chatBox();
  if (!box) return;
  var old = document.getElementById('ctyping');
  if (old) old.remove();
  if (!on) return;
  var row = el('div', 'crow her');
  row.id = 'ctyping';
  row.appendChild(el('div', 'cav', '鱼'));
  var col = el('div', 'ccol');
  var b = el('div', 'msg her');
  b.innerHTML = '<span class="tdots"><i></i><i></i><i></i></span>';
  col.appendChild(b);
  row.appendChild(col);
  box.appendChild(row);
  chatMaybeScroll();
}

function chatSetBusy(on) {
  var btn = document.getElementById('csend');
  var att = document.getElementById('catt');
  if (btn) btn.disabled = on;
  if (att) att.disabled = on;
}

/* 流式收取：一边吐字一边显示 */
function chatStreamOnce(body, onDelta, onImage, onStage) {
  return fetch(API + 'chat/stream', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(body)
  }).then(function (r) {
    if (!r.ok) {
      var error = new Error('聊天请求失败（' + r.status + '）');
      error.streamUnsupported = r.status === 404 || r.status === 405 || r.status === 501;
      throw error;
    }
    if (!r.body || !r.body.getReader) throw new Error('当前客户端无法读取流式回复');
    var rd = r.body.getReader();
    var dec = window.TextDecoder ? new TextDecoder('utf-8') : null;
    var buf = '';
    return new Promise(function (resolve, reject) {
      function pump() {
        rd.read().then(function (o) {
          if (o.done) { resolve(null); return; }
          buf += dec ? dec.decode(o.value, { stream: true }) : String(o.value);
          var idx;
          while ((idx = buf.indexOf('\n')) >= 0) {
            var line = buf.slice(0, idx);
            buf = buf.slice(idx + 1);
            if (!line.trim()) continue;
            var ev;
            try { ev = JSON.parse(line); } catch (e) { continue; }
            if (ev.stage && onStage) onStage(ev.stage);
            if (ev.d !== undefined && onDelta) onDelta(ev.d);
            if (ev.i && onImage) onImage(ev.i);
            if (ev.done) { resolve(ev.done); return; }
          }
          pump();
        }).catch(reject);
      }
      pump();
    });
  });
}

function chatSend(text, retryOf, media, composerDraft, receive) {
  text = String(text || '').trim();
  media = media || [];
  if (!text && !media.length) return;
  if (chatSeq || chatUploading || (pendingSticker && !pendingSticker.submitted)) return;
  var ta = document.getElementById('cin');
  var requestId = retryOf?.requestId || Array.from(crypto.getRandomValues(new Uint8Array(16)),
    function (byte) { return byte.toString(16).padStart(2, '0'); }).join('');
  var body = {text:text,request_id:requestId};
  var moment = Tide.recall(text);
  if(moment?.kind==='passage')delete moment.route;
  var status=readIntimacy?.(sharedPhysio.current());
  const pickedItem=window.tidePicked?.(text);
  if(moment || status || pickedItem) body.moment={...moment,...(status?{vitals:status}:{}),...(pickedItem?{pickedItem}:{})};
  if (!retryOf && chatQuote && composerDraft !== undefined) {
    body.text = '> ' + (chatQuote.who === 'me' ? '我' : '她') + '：' +
      chatQuote.text.slice(0,60).replace(/\s+/g,' ') + '\n\n' + text;
    chatQuoteClear();
  }
  if (!retryOf) {
    if (composerDraft !== undefined && ta?.value === composerDraft) {
      ta.value = ''; ta.style.height = 'auto';
      try { localStorage.removeItem('fb:draft'); } catch (e) {}
    }
    var mine = body.text ? [{t:'text',v:body.text}] : [];
    media.forEach(function (m) {
      mine.push({t:'img',id:m.id,kind:m.type || 'image'});
    });
    chatPush({who:'me',ts:Date.now()/1000,parts:mine});
    chatScroll();
  }
  chatSetBusy(true);
  var seq = ++chatSeq;
  const once=composerDraft!==undefined && document.querySelector('.voice-ask[aria-pressed=true]');
  if(once){
    once.setAttribute('aria-pressed','false');
    once.textContent='语音回我';
  }
  var voiceTicket=Tide.voice.ticket(text,chatAuto,chatVoice,!!once);
  var selectedFace=null;
  StageCues.wait(true);
  if (media.length) {
    body.media = media.map(function (m) { return { id: m.id, type: m.type || 'image' }; });
  }
  var boxNow = chatBox();
  var live = null;
  var liveTxt = '';
  if (boxNow) {
    live = chatStreamRow = el('div', 'crow her chat-stream-row');
    live.appendChild(el('div', 'cav her has-img'));
    var lc = el('div', 'ccol');
    var lb = el('div', 'msg her');
    lb.innerHTML = '<span class="tdots"><i></i><i></i><i></i></span>';
    lc.appendChild(lb);
    live.appendChild(lc);
    boxNow.appendChild(live);
    chatMaybeScroll();
    live._body = lb;
    live._col = lc;
    var _t1 = setTimeout(function () {
      if (lb.querySelector('.tdots') && !liveTxt) {
        lb.innerHTML = '<span class="thinking">她在想</span><span class="tdots"><i></i><i></i><i></i></span>';
        chatMaybeScroll();
      }
    }, 2600);
    live._timers = [_t1];
  }
  function finishLive(parts) {
    if (live) {
      (live._timers || []).forEach(function (t) { clearTimeout(t); });
    }
    if (live && live.parentNode) live.remove();
    if (chatStreamRow === live) chatStreamRow = null;
  }
  var announced=false;
  function announceReply() {
    if(seq===chatSeq)StageCues.wait(false);
    if(announced || seq!==chatSeq || !live?.isConnected || document.hidden)return;
    announced=true;
    window.tideTone?.('reply');
  }
  var liveImages = [];
  function onImage(p) {
    if (!p || !p.id) return;
    announceReply();
    liveImages.push({t:'img',id:p.id,kind:p.kind || 'image'});
    if (!live) return;
    var b0 = live._body;
    if (b0 && b0.querySelector && b0.querySelector('.typing')) b0.innerHTML = '';
    if (b0) b0.textContent = liveTxt;
    var im = document.createElement('img');
    im.className = 'sticker';
    im.src = API + 'chat/img?id=' + encodeURIComponent(p.id) + '&w=520';
    im.loading = 'lazy';
      im.decoding = 'async';
    im.onload = chatMaybeScroll;
    live._col.appendChild(im);
    chatMaybeScroll();
  }
  var liveDirty = false;
  function liveFlush() {
    if (!liveDirty) return;
    liveDirty = false;
    if (receive && seq === chatSeq) receive(liveTxt, false);
    if (!live) return;
    var body2 = live._body;
    if (body2) {
      if (body2.querySelector && body2.querySelector('.typing')) body2.innerHTML = '';
      body2.textContent = liveTxt;
    }
    chatMaybeScroll();
  }
  function onDelta(piece) {
    liveTxt += piece;
    if(piece?.trim())announceReply();
    if (seq===chatSeq) voiceTicket.warm(liveTxt,selectedFace);
    if (!live && !receive) return;
    if (!liveDirty) {
      liveDirty = true;
      requestAnimationFrame(liveFlush);
    }
  }
  var reqBody = body;
  chatHeadTyping(true);
  chatStreamOnce(reqBody, onDelta, onImage, function (face) {
    if(seq!==chatSeq) return;
    selectedFace=face;
    StageCues.wait(false);
    stageFace(face);
  }).then(function (d) {
    if (!d) throw new Error('回复连接断开');
    return d;
  }).catch(function (err) {
    if (err.streamUnsupported) {
      return fetch(API + 'chat', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(reqBody)
      }).then(function (r) { return r.json(); });
    }
    if (liveTxt || liveImages.length) {
      var partial = liveTxt ? [{t:'text',v:liveTxt}] : [];
      return {ok:true,partial:true,parts:partial.concat(liveImages),reply:liveTxt};
    }
    return { ok: false, reconnect: true, error: err.message || '连接中断，请稍后再试' };
  }).finally(function () {
    if(seq===chatSeq)StageCues.wait(false);
    finishLive();
  }).then(function (d) {
    chatHeadTyping(false);
    if (seq !== chatSeq) return;
    if (d?.ok) stageFace(d.face);
    chatSeq = 0;
    chatTyping(false);
    chatSetBusy(false);
    if (!d?.ok || d.partial) voiceTicket.cancel();
    if (d && d.ok) {
      var hparts = (d.parts && d.parts.length) ? d.parts : [{ t: 'text', v: d.reply || '…' }];
      const replyRow = chatPush({who:'her',ts:Date.now()/1000,parts:hparts,partial:!!d.partial},announced);
      if (receive) receive(d.reply || hparts.map(function (p) { return p.v || '［图片］'; }).join(''), true);
      if (d.partial) {
        toast('回复中途断开，已保留收到的内容');
        chatSyncHistory().catch(function () {});
      } else {
        chatNotify(d.reply || (hparts.length ? '[图片]' : ''));
        voiceTicket.play(d.reply || '',d.face || selectedFace,replyRow?.querySelector?.('.cspeak'));
        chatStatus(true);
      }
    } else {
      if (receive) receive('', true, true);
      chatPush({ who: 'her', ts: Date.now() / 1000, failed: 1, resendDraft: true,
                 source: body.text || '(图)', media: media, requestId: d?.reconnect ? requestId : null,
                 parts: [{ t: 'text', v: '（没接上她：' + ((d && d.error) || '未知') + '）' }] });
    }
  }).catch(function (e) {
    if (seq !== chatSeq) return;
    chatSeq = 0;
    chatTyping(false);
    chatSetBusy(false);
    voiceTicket.cancel();
    if (receive) receive('', true, true);
    chatPush({ who: 'her', ts: Date.now() / 1000, failed: 1, resendDraft: true,
               source: body.text || '(图)', media: media, requestId: requestId,
               parts: [{ t: 'text', v: '（网络断了：' + (e && e.message ? e.message : e) + '）' }] });
  });
}

window.addEventListener('online', function () {
  if (chatBox() && !chatSeq) chatSyncHistory().catch(function () {});
});

function chatRetry(m) {
  if (chatSeq || chatUploading || (pendingSticker && !pendingSticker.submitted)) return;
  var src = m.source || '';
  chatItems = chatItems.filter(function (x) { return x !== m; });
  chatCacheSave();
  chatRenderAll();
  chatSend(src === '(图)' ? '' : src, m, m.media || []);
}

function chatRegen() {
  if (chatSeq) return;
  chatSetBusy(true);
  chatTyping(true);
  fetch(API + 'chat/regen', { method: 'POST' })
    .then(function (r) { return r.json(); })
    .then(function (d) {
      chatTyping(false);
      chatSetBusy(false);
      if (!d || !d.ok) {
        chatPush({ who: 'her', ts: Date.now() / 1000,
                   parts: [{ t: 'text', v: '（重说不成：' + ((d && d.error) || '未知') + '）' }] });
        return;
      }
      for (var i = chatItems.length - 1; i >= 0; i--) {
        if (chatItems[i].who === 'her') { chatItems.splice(i, 1); break; }
      }
      chatCacheSave();
      chatRenderAll();
      chatPush({ who: 'her', ts: Date.now() / 1000,
                 parts: (d.parts && d.parts.length) ? d.parts : [{ t: 'text', v: d.reply || '…' }] });
    })
    .catch(function (e) {
      chatTyping(false);
      chatSetBusy(false);
      chatPush({ who: 'her', ts: Date.now() / 1000,
                 parts: [{ t: 'text', v: '（重说失败：' + (e && e.message ? e.message : e) + '）' }] });
    });
}

function chatReset() {
  if (!window.confirm('换一段新对话？这边的记录会清空，她也会从头开始聊。')) return;
  fetch(API + 'chat/reset', { method: 'POST' }).then(async function (response) {
    if (!response.ok || (await response.json()).ok === false) throw new Error('重置失败');
    chatItems = [];
    chatOldest = chatLastId = 0;
    chatOlderAvailable = false;
    chatLocalCache.save([]);
    try {
      for (const key of [CHATKEY,'fb:lastid','fb:bookmarks','fb:reacts']) localStorage.removeItem(key);
    } catch (e) {}
    chatRenderPin();
    chatRenderAll();
  }).catch(function () { toast('未能清空聊天，请检查连接后重试','bad'); });
}

function chatInsert(txt) {
  var ta = document.getElementById('cin');
  if (!ta) return;
  var s = ta.selectionStart || 0;
  var e = ta.selectionEnd || 0;
  var v = ta.value || '';
  ta.value = v.slice(0, s) + txt + v.slice(e);
  ta.selectionStart = ta.selectionEnd = s + txt.length;
  ta.focus();
  ta.oninput && ta.oninput();
}

function chatToggleEmoji(event) {
  event.stopPropagation();
  var panel = document.getElementById('cemoji');
  if (!panel) return;
  if (panel.open) { panel.close(); return; }
  panel.showModal();
  if (!panel.dataset.loaded) {
    panel.dataset.loaded = 'yes';
    var stickers = panel.querySelector('.sticker-page');
    chatStickerSection(stickers);
  }
}

/* 表情包面板：分页加载 + 最近用过 + 点一下直接发出去 */
var chatStk = { off: 0, total: 0, loading: 0, done: 0, grid: null };

function chatStkRecentKey() { return 'fb:stk:recent'; }

function chatStkRecent() {
  try {
    var s = localStorage.getItem(chatStkRecentKey());
    return s ? JSON.parse(s) : [];
  } catch (e) { return []; }
}

function chatStkTouch(name) {
  try {
    var list = chatStkRecent().filter(function (x) { return x !== name; });
    list.unshift(name);
    localStorage.setItem(chatStkRecentKey(), JSON.stringify(list.slice(0, 24)));
  } catch (e) {}
}

function chatStkImage(name, label) {
  var tile = el('button', 'sticker-tile');
  tile.type = 'button';
  tile.title = label || name;
  tile.setAttribute('aria-label', label || name);
  var im = document.createElement('img');
  im.className = 'cestki';
  im.loading = 'lazy';
  im.decoding = 'async';
  im.src = 'img/' + encodeURIComponent(name) + '?w=300';
  im.alt = '';
  tile.appendChild(im);
  tile.onclick = function () {
    var panel = document.getElementById('cemoji');
    var preview = panel.querySelector('.sticker-preview');
    panel.querySelector('.sticker-browser').classList.add('has-preview');
    preview.hidden = false;
    preview.querySelector('img').src = 'img/' + encodeURIComponent(name) + '?w=640';
    preview.querySelector('strong').textContent = label || name;
    preview.querySelector('.sticker-send').onclick = function () { chatSendSticker(name); };
    panel.querySelectorAll('.sticker-tile[aria-pressed="true"]').forEach(function (item) {
      item.setAttribute('aria-pressed', 'false');
    });
    tile.setAttribute('aria-pressed','true');
  };
  return tile;
}

function chatStkLoadMore(host) {
  if (chatStk.loading || chatStk.done) return;
  chatStk.loading = 1;
  fetch(API + 'sticker/list?offset=' + chatStk.off + '&limit=60', { cache: 'no-store' })
    .then(function (r) { return r.json(); })
    .then(function (d) {
      chatStk.loading = 0;
      if (!d || !d.ok) throw new Error('读取表情包失败');
      chatStk.total = d.total;
      chatStk.off = d.offset + (d.items || []).length;
      chatStk.done = !d.has_more;
      (d.items || []).forEach(function (it) {
        host.appendChild(chatStkImage(it.name, it.label || '表情包'));
      });
      var tip = document.getElementById('cestktip');
      if (tip) {
        tip.textContent = chatStk.done
          ? ('共 ' + chatStk.total + ' 张，到底了')
          : ('已显示 ' + chatStk.off + ' / ' + chatStk.total + '，往下滑继续');
      }
    }).catch(function () {
      chatStk.loading = 0;
      var tip = document.getElementById('cestktip');
      if (tip) {
        var retry = el('button', 'abtn', '加载失败，重试');
        retry.onclick = function () { chatStkLoadMore(host); };
        tip.replaceChildren(retry);
      }
    });
}

function chatStickerSection(host) {
  var scroll = el('div', 'sticker-scroll');
  var grid = el('div', 'cestk');
  var tip = el('div', 'cestktip', '正在加载表情包…');
  tip.id = 'cestktip';
  var recent = chatStkRecent();
  if (recent.length) {
    scroll.appendChild(el('h3', 'sticker-heading', '最近使用'));
    var recentGrid = el('div', 'cestk');
    recent.slice(0, 6).forEach(function(name) { recentGrid.appendChild(chatStkImage(name, '最近使用')); });
    scroll.appendChild(recentGrid);
  }
  scroll.append(grid, tip);
  var preview = el('aside', 'sticker-preview');
  preview.hidden = true;
  preview.innerHTML = '<img alt="表情包预览"><strong></strong><button type="button" class="sticker-send">发送表情</button>';
  var browser = el('div', 'sticker-browser');
  browser.append(scroll, preview);
  host.appendChild(browser);
  chatStk = {off:0,total:0,loading:0,done:0,grid:grid};
  chatStkLoadMore(grid);
  scroll.addEventListener('scroll', function () {
    if (scroll.scrollTop + scroll.clientHeight >= scroll.scrollHeight - 100) chatStkLoadMore(grid);
  },{passive:true});
}

var pendingSticker = null;

async function chatSendSticker(name) {
  if (chatSeq || chatUploading || pendingSticker) return;
  var panel = document.getElementById('cemoji');
  if (panel?.open) panel.close();
  var box = chatBox();
  var preview = chatMessageEl({
    who:'me', ts:Date.now()/1000, parts:[{
      t:'img', kind:'image', local:'img/' + encodeURIComponent(name) + '?w=360'
    }]
  });
  pendingSticker = {preview:preview, submitted:false};
  if (box) { box.appendChild(preview); chatScroll(); }
  chatSetBusy(true);
  chatTyping(true);
  StageCues.wait(true);
  try {
    var response = await fetch(API + 'chat/sticker', {
      method:'POST',
      headers:{'Content-Type':'application/json'},
      body:JSON.stringify({name:name})
    });
    var data = await response.json();
    if (!response.ok || !data.ok) throw new Error(data.error || '表情包没有发出去');
    pendingSticker.submitted = true;
    StageCues.wait(false);
    chatStkTouch(name);
    stageFace(data.face);
    await chatSyncHistory().catch(function () { toast('表情已提交，正在等待聊天记录同步'); });
    chatStatus();
  } catch (error) {
    preview.remove();
    pendingSticker = null;
    toast(error.message || '表情包没有发出去','bad');
  } finally {
    if(!chatSeq)StageCues.wait(false);
    chatTyping(false);
    chatSetBusy(false);
  }
}

function chatBuildEmoji() {
  var panel = el('dialog', 'cemoji sticker-dialog');
  panel.id = 'cemoji';
  panel.setAttribute('aria-labelledby','sticker-title');
  var header = el('header', 'sticker-dialog-head');
  var title = el('h2', '', '表情');
  title.id = 'sticker-title';
  var close = el('button', 'sticker-close', '×');
  close.type = 'button';
  close.setAttribute('aria-label', '关闭表情面板');
  close.onclick = function () { panel.close(); };
  header.append(title,close);
  var tabs = el('div', 'sticker-tabs');
  var stickers = el('section','sticker-page');
  var keyboard = el('section','sticker-keyboard');
  panel.append(header,tabs,stickers,keyboard);
  var imageTab = el('button','', 'QQ 表情包');
  var textTab = el('button','', '颜文字与表情');
  function open(images) {
    stickers.hidden = !images;
    keyboard.hidden = images;
    imageTab.setAttribute('aria-pressed',String(images));
    textTab.setAttribute('aria-pressed',String(!images));
  }
  imageTab.onclick = function () { open(true); };
  textTab.onclick = function () { open(false); };
  tabs.append(imageTab,textTab);
  open(true);
  [['颜文字',EMOJIS],['表情',EMOJIS2]].forEach(function ([label,items]) {
    keyboard.appendChild(el('h3','sticker-heading',label));
    var row = el('div','sticker-keys');
    items.forEach(function (value) {
      var button = el('button','',value);
      button.onclick = function () { panel.close(); chatInsert(value); };
      row.appendChild(button);
    });
    keyboard.appendChild(row);
  });
  return panel;
}

function chatPreparePhoto(file) {
  function read(blob) {
    return new Promise(function (resolve,reject) {
      var reader = new FileReader();
      reader.onload = function () { resolve(reader.result); };
      reader.onerror = function () { reject(new Error('图片读取失败')); };
      reader.readAsDataURL(blob);
    });
  }
  if (file.type === 'image/gif') return read(file);
  return createImageBitmap(file).then(function (image) {
    try {
      var scale = Math.min(1,1280/Math.max(image.width,image.height));
      var canvas = document.createElement('canvas');
      canvas.width = Math.max(1,Math.round(image.width*scale));
      canvas.height = Math.max(1,Math.round(image.height*scale));
      canvas.getContext('2d').drawImage(image,0,0,canvas.width,canvas.height);
      return canvas.toDataURL(file.type === 'image/png' ? 'image/png' : 'image/jpeg',.84);
    } finally { image.close(); }
  }).catch(function () { return read(file); });
}

async function chatSendComposer() {
  if (chatSeq || chatUploading || (pendingSticker && !pendingSticker.submitted)) return;
  var draft = document.getElementById('cin')?.value || '';
  var files = chatAttachmentDraft.slice();
  if (!files.length) { chatSend(draft,false,[],draft); return; }
  chatUploading = true;
  chatSetBusy(true);
  chatRenderAttachments();
  try {
    for (var entry of files) {
      if (entry.uploaded) continue;
      var encoded = await chatPreparePhoto(entry.file);
      var split = encoded.indexOf(',');
      var mime = /^data:([^;,]+);base64,/.exec(encoded)?.[1];
      if (!mime?.startsWith('image/') || split < 0) throw new Error('读不了这张图片');
      var uploadBody = JSON.stringify({name:entry.file.name || '图片',ctype:mime,data:encoded.slice(split+1)});
      if (new TextEncoder().encode(uploadBody).byteLength > 24*1024*1024) {
        throw new Error('这张图片超出了服务器的上传大小限制');
      }
      var response = await fetch(API + 'chat/upload',{
        method:'POST',headers:{'Content-Type':'application/json'},body:uploadBody
      });
      var data = await response.json();
      if (!response.ok || !data.ok || !data.id) throw new Error(data.error || '上传失败');
      entry.uploaded = {id:data.id,type:data.type || 'image'};
    }
  } catch (error) {
    toast((error.message || '上传失败') + '，图片和草稿还在','bad');
    return;
  } finally {
    chatUploading = false;
    chatSetBusy(false);
    chatRenderAttachments();
  }
  chatAttachmentDraft = [];
  files.forEach(function (entry) { URL.revokeObjectURL(entry.url); });
  chatRenderAttachments();
  chatSend(draft,false,files.map(function (entry) { return entry.uploaded; }),draft);
}

function chatAttach() {
  var input = document.getElementById('cfil');
  if (input) { input.value = ''; input.click(); }
}

var chatOldest = 0, chatOlderAvailable = true, chatLoadingOlder = false;
function chatHeadTyping(on) {
  if (!chatBox()) return;
  var s = document.getElementById('sub');
  if (!s) return;
  if (on) {
    if (!s.dataset.orig) s.dataset.orig = s.textContent || '';
    s.textContent = '正在输入…';
    s.classList.add('typing-sub');
  } else if (s.dataset.orig) {
    s.textContent = s.dataset.orig;
    delete s.dataset.orig;
    s.classList.remove('typing-sub');
  }
}

function chatHeadAvatar(on) {
  var hd = document.querySelector('#mhead .ht');
  if (!hd) return;
  var old = document.getElementById('chatHeadAvatar');
  if (!on) { if (old) old.remove(); return; }
  if (old) return;
  var im = document.createElement('img');
  im.id = 'chatHeadAvatar';
  im.src = 'her-temp.webp';
  im.alt = '';
  hd.parentNode.insertBefore(im, hd);
}

var chatPhysio = null, chatLife = null, chatStatusPending = false, chatStatusQueued = false, chatPhysioGeneration = 0;
function setChatPhysio(state) {
  if (state?.version !== 1 || !state.needs || !state.cycle || !Number.isFinite(state.energy)) return;
  chatPhysioGeneration++;
  chatPhysio = {
    needs:state.needs, cycle:state.cycle, energy:state.energy, motion:state.motion,
    autoReaction:state.autoReaction!==false,
    valence:state.affect?.valence, asleep:!!state.physiology?.asleep,
    reaction:state.chatReaction?.label || '', readings:state.readings || {},
    cavity:state.cavity?{heat:state.cavity.heat,desire:state.cavity.desire,mode:state.cavity.mode}:{heat:0,desire:0,mode:''}
  };
  sendStageCommand({kind:'physio',state:chatPhysio});
  paintChatStatus();
}
function paintChatStatus() {
  if (!chatBox() || (!chatPhysio && !chatLife)) return;
  var n = chatLife || {};
  var phys = chatPhysio;
  var asleep = phys ? phys.asleep : n.asleep;
  var energy = phys ? phys.energy : Number(n.energy || 0)*100;
  var valence = phys ? .5+(Number(phys.valence)||0)*.5 : n.valence ?? .5;
  var bits = asleep ? ['她睡着了'] : ['精力 '+Math.round(energy)+'%'];
  if (!asleep) {
    if ((phys?.needs.hunger ?? (n.hunger||0)*100) > 62) bits.push('有点饿');
    if ((phys?.needs.thirst ?? (n.thirst||0)*100) > 66) bits.push('口渴');
    bits.push(valence > .62 ? '心情不错' : valence < .36 ? '心情不好' : '心情一般');
  }
  var place = String(window.__chatPlace || '').trim();
  // A schedule may list several places without saying where she is now.
  var where = place && !/[和与、或到→，,\/]/.test(place) ? place.replace(/^在/,'') : '';
  var headline = asleep ? '睡着了' : [
    where ? '在'+where : '',
    bits.includes('口渴') ? '有点口渴' : bits.includes('有点饿') ? '有点饿' :
      energy < 30 ? '有点累' : valence > .62 ? '心情不错' : valence < .36 ? '心情不太好' : ''
  ].filter(Boolean).join(' · ') || '在线';
  if (where) bits.push('在'+where);
  var detail = bits.join(' · ');
  if (chatSeq) sub.dataset.orig = headline;
  else if (sub.textContent !== headline) sub.textContent = headline;
  var card = document.querySelector('#ccard .cc-life');
  if (card) card.textContent = detail;
  var reaction = document.querySelector('#ccard .cc-reaction-state');
  if (reaction) {
    reaction.textContent = phys?.reaction ? '最近聊天 · '+phys.reaction : '';
    reaction.hidden = !phys?.reaction;
  }
  document.querySelectorAll('#ccard [data-life-metric]').forEach(function (cell) {
    var key = cell.dataset.lifeMetric;
    var current = phys?.needs[key] ?? phys?.readings[key];
    if (key === 'energy') current = energy;
    if (key === 'valence') current = valence*100;
    if (!Number.isFinite(current) && Number.isFinite(n[key])) current = n[key]*100;
    cell.textContent = Math.round(Number.isFinite(current) ? current : Number(cell.dataset.lifeFallback)) + '%';
  });
}
function chatStatus(refresh) {
  var viewAtRequest = chatBox();
  paintChatStatus();
  if (!viewAtRequest) return;
  if (chatStatusPending) {
    if (refresh === true) chatStatusQueued = true;
    return;
  }
  chatStatusPending = true;
  var generation = chatPhysioGeneration;
  sharedPhysio.read(refresh === true)
    .then(function (state) {
      if (state?.version !== 1 || !state.needs) throw Error();
    }).catch(function () {
      if (generation !== chatPhysioGeneration) return;
      chatPhysio = null;
      return fetch(API+'life',{cache:'no-store',signal:AbortSignal.timeout(5000)})
        .then(function (r) { return r.json(); }).then(function (data) {
          if (data?.now) chatLife=data.now;
          paintChatStatus();
        }).catch(function () {});
    }).finally(function () {
      chatStatusPending = false;
      if (chatStatusQueued) {
        chatStatusQueued = false;
        chatStatus(true);
      }
    });
}
function chatAskNotify() {
  try {
    if (window.Notification && Notification.permission === 'default') return Notification.requestPermission();
  } catch (e) {}
}
var chatUnread = 0;
function chatTitle(n) {
  try { document.title = n > 0 ? '(' + n + ') 小鱼丸' : '潮汐 · 小鱼丸'; } catch (e) {}
}
function chatNotify(txt, id) {
  if(window.tideAlert?.(id)&&document.hidden)chatTitle(++chatUnread);
}
function chatCopy(txt) {
  if (!txt) return;
  try {
    if (navigator.clipboard && navigator.clipboard.writeText) {
      navigator.clipboard.writeText(txt);
      return;
    }
  } catch (e) {}
  try {
    var ta = document.createElement('textarea');
    ta.value = txt;
    document.body.appendChild(ta);
    ta.select();
    document.execCommand('copy');
    ta.remove();
  } catch (e) {}
}
function chatServerItem(item) {
  return {id:item.id,who:item.who === 'me' ? 'me' : 'her',ts:item.ts,parts:item.parts};
}

async function chatLoadMore() {
  var box = chatBox();
  if (!box || !chatOldest || !chatOlderAvailable || chatLoadingOlder) return;
  chatLoadingOlder = true;
  var button = document.getElementById('cmore');
  if (button) { button.disabled = true; button.textContent = '正在加载…'; }
  try {
    var response = await fetch(API + 'chat/history?n=60&before=' + chatOldest,{cache:'no-store'});
    var data = await response.json();
    if (!response.ok || !data.ok || !Array.isArray(data.items)) throw new Error('读取失败');
    if (chatBox() !== box) return;
    var alreadyLoaded = new Set(chatItems.map(function(m){return m.id;}));
    var older = data.items.filter(function(m){return !alreadyLoaded.has(m.id);}).map(chatServerItem);
    var top = box.scrollTop, height = box.scrollHeight;
    chatOlderAvailable = data.items.length === 60 && older.length > 0;
    if (older.length) {
      chatOldest = older[0].id;
      chatItems = older.concat(chatItems);
      chatChange++;
    }
    chatLoadingOlder = false;
    chatFollowTail = false;
    if (!chatRenderAll() && older.length) box.scrollTop = top + Math.max(0,box.scrollHeight-height);
  } catch (error) {
    if (button?.isConnected) { button.disabled = false; button.textContent = '重试加载'; }
  } finally { chatLoadingOlder = false; }
}

var CHAT_FONTS = [['s', '小'], ['m', '标准'], ['l', '大']];
function chatFont() {
  var f = 'm';
  try { f = localStorage.getItem('fb:font') || 'm'; } catch (e) {}
  return f;
}
function chatFontName() {
  var f = chatFont();
  for (var i = 0; i < CHAT_FONTS.length; i++) {
    if (CHAT_FONTS[i][0] === f) return CHAT_FONTS[i][1];
  }
  return '标准';
}
function chatApplyFont() {
  var f = chatFont();
  document.body.classList.remove('fs-s', 'fs-m', 'fs-l');
  document.body.classList.add('fs-' + f);
}
function chatCycleFont() {
  var cur = chatFont();
  var idx = 0;
  for (var i = 0; i < CHAT_FONTS.length; i++) {
    if (CHAT_FONTS[i][0] === cur) idx = i;
  }
  var nxt = CHAT_FONTS[(idx + 1) % CHAT_FONTS.length][0];
  try { localStorage.setItem('fb:font', nxt); } catch (e) {}
  chatApplyFont();
  var lab = document.getElementById('cfontlab');
  if (lab) lab.textContent = '字号 ' + chatFontName();
}

var chatQuote = null;

function chatQuoteSet(m) {
  var txt = (m.parts || []).filter(function (p) { return p.t === 'text'; })
    .map(function (p) { return p.v; }).join(' ') || '[图片]';
  chatQuote = { who: m.who, text: txt };
  chatQuoteBar();
}

function chatQuoteClear() {
  chatQuote = null;
  chatQuoteBar();
}

function chatQuoteBar() {
  var bar = document.getElementById('cqbar');
  if (!bar) return;
  if (!chatQuote) { bar.style.display = 'none'; bar.innerHTML = ''; return; }
  bar.style.display = 'flex';
  bar.innerHTML = '';
  bar.appendChild(el('span', 'cqwho', chatQuote.who === 'me' ? '引用我' : '引用她'));
  bar.appendChild(el('span', 'cqtext', chatQuote.text.slice(0, 60)));
  var x = el('button', 'cqx', '×');
  x.onclick = chatQuoteClear;
  bar.appendChild(x);
}

function chatToggleProactive(ev) {
  ev.stopPropagation();
  fetch(API + 'chat/cfg', { cache: 'no-store' })
    .then(function (r) { return r.json(); })
    .then(function (d) {
      var cur = (d && d.cfg && d.cfg.proactive_enabled) !== false;
      return fetch(API + 'chat/cfg', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ proactive_enabled: !cur })
      });
    })
    .then(function (r) { return r.json(); })
    .then(function (d) {
      var on = (d && d.cfg && d.cfg.proactive_enabled) !== false;
      var lab = document.getElementById('cprolab');
      if (lab) lab.textContent = '主动 ' + (on ? '开' : '关');
    })
    .catch(function () {});
}

var PRO_PROFILES = [
  { name: '少', min_idle: 90, max_gap: 240, dice: 0.25 },
  { name: '中', min_idle: 40, max_gap: 90, dice: 0.45 },
  { name: '多', min_idle: 20, max_gap: 45, dice: 0.75 }
];

function chatProName(cfg) {
  var mi = Number(cfg.proactive_min_idle || 40);
  for (var i = 0; i < PRO_PROFILES.length; i++) {
    if (Math.abs(PRO_PROFILES[i].min_idle - mi) < 6) return PRO_PROFILES[i].name;
  }
  return '中';
}

function chatCycleProactive(ev) {
  ev.stopPropagation();
  fetch(API + 'chat/cfg', { cache: 'no-store' })
    .then(function (r) { return r.json(); })
    .then(function (d) {
      var cfg = (d && d.cfg) || {};
      var cur = chatProName(cfg);
      var idx = 0;
      for (var i = 0; i < PRO_PROFILES.length; i++) {
        if (PRO_PROFILES[i].name === cur) idx = i;
      }
      var nx = PRO_PROFILES[(idx + 1) % PRO_PROFILES.length];
      return fetch(API + 'chat/cfg', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({
          proactive_enabled: true,
          proactive_min_idle: nx.min_idle,
          proactive_max_gap: nx.max_gap,
          proactive_dice: nx.dice
        })
      });
    })
    .then(function (r) { return r.json(); })
    .then(function (d) {
      var lab = document.getElementById('cfreqlab');
      if (lab) lab.textContent = '频繁 ' + chatProName((d && d.cfg) || {});
    })
    .catch(function () {});
}

var CHAT_VOICES = [
  ['zh-CN-XiaoyiNeural', '小忆'],
  ['zh-CN-XiaoxiaoNeural', '晓晓'],
  ['zh-CN-XiaoxuanNeural', '晓萱']
];
if (navigator.userAgent.includes('ChaoxiWindows')) CHAT_VOICES.unshift(['breeze-r03-v2', '小鱼丸']);
var chatVoice = '';
function syncVoice(id) {
  if (chatVoice === 'breeze-r03-v2') return;
  chatVoice = CHAT_VOICES.some(function (entry) { return entry[0] === id; }) ? id : 'zh-CN-XiaoyiNeural';
}
try {
  if (navigator.userAgent.includes('ChaoxiWindows') && localStorage.getItem('tide:breeze') === '1') chatVoice='breeze-r03-v2';
} catch {}

function chatVoiceName(v) {
  v = v || chatVoice;
  for (var i = 0; i < CHAT_VOICES.length; i++) {
    if (CHAT_VOICES[i][0] === v) return CHAT_VOICES[i][1];
  }
  return '小忆';
}

function chatCycleVoice(ev) {
  ev.stopPropagation();
  var idx = 0;
  for (var i = 0; i < CHAT_VOICES.length; i++) {
    if (CHAT_VOICES[i][0] === chatVoice) idx = i;
  }
  var nx = CHAT_VOICES[(idx + 1) % CHAT_VOICES.length][0];
  chatVoice = nx;
  var lab = document.getElementById('cvoicelab');
  if (lab) lab.textContent = '音色 ' + chatVoiceName();
  try { localStorage.setItem('tide:breeze',nx === 'breeze-r03-v2' ? '1' : '0'); } catch {}
  if (nx === 'breeze-r03-v2') return;
  fetch(API + 'chat/cfg', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ tts_voice: nx })
  }).catch(function () {});
}

var CHAT_RATES = [['-10%', '慢'], ['+4%', '正常'], ['+18%', '快']];
var chatRate = '+4%';

function chatRateName(r) {
  r = r || chatRate;
  for (var i = 0; i < CHAT_RATES.length; i++) {
    if (CHAT_RATES[i][0] === r) return CHAT_RATES[i][1];
  }
  return '正常';
}

function chatCycleRate(ev) {
  ev.stopPropagation();
  var idx = 0;
  for (var i = 0; i < CHAT_RATES.length; i++) {
    if (CHAT_RATES[i][0] === chatRate) idx = i;
  }
  var nx = CHAT_RATES[(idx + 1) % CHAT_RATES.length][0];
  chatRate = nx;
  var lab = document.getElementById('cratelab');
  if (lab) lab.textContent = '语速 ' + chatRateName();
  fetch(API + 'chat/cfg', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ tts_rate: nx })
  }).catch(function () {});
}

function chatCardExpand() {
  var box = document.getElementById('ccbody');
  var car = document.getElementById('ccard');
  if (!box || !car) return;
  var on = box.style.display !== 'block';
  box.style.display = on ? 'block' : 'none';
  document.querySelector('#mhead .cctop')?.setAttribute('aria-expanded',String(on));
  car.className = 'ccard' + (on ? ' open' : '');
}

function appendVoiceReply(composer) {
  if (navigator.userAgent.includes('ChaoxiWindows')) {
    var voice = el('button','cq voice-ask','语音回我');
    voice.title='请小鱼丸用 BreezeTTS2 回复这条消息';
    voice.setAttribute('aria-pressed','false');
    voice.onclick=function () {
      const active=voice.getAttribute('aria-pressed')!=='true';
      voice.setAttribute('aria-pressed',String(active));
      voice.textContent=active?'本条用语音 ✓':'语音回我';
      document.getElementById('cin')?.focus();
    };
    voice.setAttribute('aria-label','语音回我');
    voice.type='button';
    composer.appendChild(voice);
  }
}

function chatExport() {
  window.location.href = API + 'chat/export?md=1';
}
function chatSearch() {
  location.hash = '#/chat-search';
}
function chatOpenLibrary() {
  var box = chatBox();
  var dialog = el('dialog','chat-library');
  dialog.setAttribute('aria-label','聊天资料');
  var header = el('header');
  var close = el('button','abtn','关闭');
  close.onclick = function () { dialog.close(); };
  header.append(el('h2','','聊天资料'),close);
  var tabs = el('div','chat-library-tabs');
  var list = el('div','chat-library-list');
  var more = el('button','abtn chat-library-more','加载更早');
  var status = el('p','chat-library-status');
  status.setAttribute('role','status');
  var active, before, generation = 0;
  var batch = 60;
  var tabButtons = [];
  var photos = [];

  function jump(id) {
    dialog.close();
    void chatJumpTo(id,box);
  }
  function addRecord(item, text, href) {
    var row = el('div','chat-library-record');
    var label = el('button','chat-library-record-text',text);
    label.onclick = function () { jump(item.id); };
    row.append(label,el('time','',chatDayName(item.ts)+' '+chatHm(item.ts)));
    if (href) {
      var link = el('a','abtn','打开链接');
      link.href = href;
      link.target = '_blank';
      link.rel = 'noopener noreferrer';
      row.appendChild(link);
    }
    list.appendChild(row);
  }
  async function load() {
    if (more.disabled) return;
    var request = generation;
    var category = active;
    more.disabled = true;
    status.textContent = '正在读取…';
    try {
      var response = await fetch(API+'chat/history?n='+batch+(before ? '&before='+before : ''),{cache:'no-store'});
      if (!response.ok) throw new Error('读取失败');
      var data = await response.json();
      if (!dialog.open || request !== generation) return;
      if (!Array.isArray(data.items)) throw new Error('历史格式错误');
      data.items.slice().sort(function (a,b) { return b.id-a.id; }).forEach(function (item) {
        (item.parts || []).forEach(function (part) {
          if (category === 'photos' && part.t === 'img' && part.id) {
            var tile = el('button','chat-library-photo');
            var thumb = el('img');
            thumb.alt = '查看聊天图片';
            thumb.loading = 'lazy';
            thumb.src = part.local || (API+'chat/img?id='+encodeURIComponent(part.id)+'&w=240');
            tile.appendChild(thumb);
            var photoIndex = photos.length;
            photos.push(chatPhoto(item,part,jump));
            tile.onclick = function () { lightbox(null,null,photos,photoIndex); };
            list.appendChild(tile);
          }
          if (category === 'links' && part.t === 'text') {
            var links = String(part.v || '').match(/https?:\/\/[^\s<>"，。！？]+/gi) || [];
            new Set(links).forEach(function (raw) {
              try {
                var url = new URL(raw.replace(/[)\]，。！？,.!?;]+$/u,''));
                if (url.protocol === 'https:' || url.protocol === 'http:') addRecord(item,url.href,url.href);
              } catch (e) {}
            });
          }
        });
      });
      var oldest = Math.min(...data.items.map(function (item) { return item.id; }));
      more.hidden = data.items.length < batch || !(oldest > 0 && (!before || oldest < before));
      before = oldest;
      status.textContent = list.childElementCount ? '' : more.hidden ? '没有找到相关消息' : '这段记录没有相关消息，可以继续往前查';
    } catch (e) {
      if (request === generation) status.textContent = '读取失败，可以重试';
    } finally {
      if (request === generation) more.disabled = false;
    }
  }
  function select(category) {
    active = category;
    ++generation;
    before = 0;
    photos = [];
    tabButtons.forEach(function (button) { button.setAttribute('aria-pressed',String(button.dataset.category === category)); });
    list.replaceChildren();
    list.classList.toggle('chat-library-grid',category === 'photos');
    more.disabled = false;
    more.hidden = category === 'favorites';
    status.textContent = '';
    if (category !== 'favorites') return void load();
    var favorites = Object.values(chatSaved().favorites).sort(function (a,b) { return b.ts-a.ts; });
    favorites.forEach(function (item) { addRecord(item,item.text); });
    if (!favorites.length) status.textContent = '还没有收藏。打开一条消息的菜单即可收藏。';
  }
  for (const [category,label] of [['favorites','收藏'],['photos','图片'],['links','链接']]) {
    var tab = el('button','abtn',label);
    tab.dataset.category = category;
    tab.onclick = function () { select(category); };
    tabButtons.push(tab);
    tabs.appendChild(tab);
  }
  more.onclick = load;
  dialog.addEventListener('close',function () { dialog.remove(); });
  dialog.append(header,tabs,list,status,more);
  document.body.appendChild(dialog);
  dialog.showModal();
  select('favorites');
}
function searchChatHistory(query) {
  var keyword = query ? decodeURIComponent(query) : '';
  renderChatSearch(keyword, null);
  if (!keyword) return;
  var routeAtRequest = location.hash;
  fetch(API + 'chat/search?q=' + encodeURIComponent(keyword), {cache:'no-store'})
    .then(function (response) { if (!response.ok) throw new Error(response.status); return response.json(); })
    .then(function (data) {
      if (routeAtRequest === location.hash) renderChatSearch(keyword, data.items || []);
    }).catch(function () {
      if (routeAtRequest === location.hash) {
        var message = document.querySelector('.csrch');
        if (message) message.textContent = '聊天记录暂时搜不到，请重试。';
      }
    });
}
function chatHi(txt, kw) {
  var t = String(txt || '');
  var k = String(kw || '');
  if (!k) return esc(t);
  var out = '';
  var i = 0;
  var lt = t.toLowerCase();
  var lk = k.toLowerCase();
  while (i < t.length) {
    var p = lt.indexOf(lk, i);
    if (p < 0) { out += esc(t.slice(i)); break; }
    out += esc(t.slice(i, p)) + '<mark class="chm">' +
      esc(t.slice(p, p + k.length)) + '</mark>';
    i = p + k.length;
  }
  return out;
}

function renderChatSearch(kw, items) {
  head('搜索聊天记录', items ? items.length + ' 条结果' : '', true);
  actions.innerHTML = '';
  var returnButton = el('button','abtn','回聊天');
  returnButton.onclick = function () { location.hash = '#/chat'; };
  actions.appendChild(returnButton);
  view.innerHTML = '';
  var form = el('form','searchbox direct-search');
  var input = document.createElement('input');
  input.type = 'search';
  input.placeholder = '搜索你们的聊天记录';
  input.value = kw;
  var submit = el('button','abtn','搜索');
  submit.type = 'submit';
  form.onsubmit = function (event) {
    event.preventDefault();
    if (input.value.trim()) location.hash = '#/chat-search/' + encodeURIComponent(input.value.trim());
  };
  form.append(input,submit);
  view.appendChild(form);
  if (!kw) requestAnimationFrame(function () { input.focus(); });
  var wrap = el('div', 'csrch');
  if (kw && (!items || !items.length)) {
    wrap.appendChild(el('div', 'msg sys', items ? '没有找到匹配的消息' : '正在搜索…'));
  }
  (items || []).forEach(function (m) {
    var row = el('div', 'csrow2');
    row.appendChild(el('div', 'cstime', chatDayName(m.ts) + ' ' + chatHm(m.ts)));
    var txt = (m.parts || []).filter(function (p) { return p.t === 'text'; })
      .map(function (p) { return p.v; }).join(' ');
    var imgN = (m.parts || []).filter(function (p) { return p.t === 'img'; }).length;
    if (m.ctx_before) {
      var cb = el('div', 'csctx');
      cb.textContent = '↑ ' + m.ctx_before;
      row.appendChild(cb);
    }
    var line = el('div', 'cstxt');
    line.innerHTML = esc(m.who === 'me' ? '我：' : '她：') + chatHi(txt, kw) +
      (imgN ? ' [图x' + imgN + ']' : '');
    row.appendChild(line);
    if (m.ctx_after) {
      var ca = el('div', 'csctx');
      ca.textContent = '↓ ' + m.ctx_after;
      row.appendChild(ca);
    }
    row.onclick = function () {
      location.hash = m.id ? ('#/chat/' + m.id) : '#/chat';
    };
    wrap.appendChild(row);
  });
  view.appendChild(wrap);
}

function chatSyncHistory() {
  return fetch(API + 'chat/history?n=20' +
        (chatLastId ? ('&after=' + chatLastId) : ''), { cache: 'no-store' })
        .then(function (r) { if (!r.ok) throw new Error(r.status); return r.json(); })
        .then(function (d) {
          var items = ((d && d.items) || []).slice().sort(function(a,b){return a.id-b.id;});
          if (!items.length) return;
          if (pendingSticker && pendingSticker.submitted && items.some(function(x) { return x.who === 'me'; })) {
            pendingSticker.preview.remove();
            pendingSticker = null;
          }
          var have = {};
          chatItems.forEach(function (m) { if (m.id) have[m.id] = 1; });
          var add = items.filter(function (x) { return x.id && !have[x.id]; });
          if (!add.length) return;
          var newest = add[add.length - 1];
          var contentKey = function (parts) {
            return JSON.stringify((parts || []).map(function (p) { return [p.t, p.v || p.id || '']; }));
          };
          var hasNewReply = false;
          add.forEach(function (x) {
            var who = x.who === 'me' ? 'me' : 'her';
            var key = contentKey(x.parts);
            var existing = chatItems.find(function (m) {
              if (m.id || m.who !== who || Math.abs(m.ts-x.ts) >= 180) return false;
              if (contentKey(m.parts) === key) return true;
              if (!m.partial) return false;
              var text = function(parts) { return (parts || []).filter(function(part){return part.t==='text';})
                .map(function(part){return part.v;}).join('').replace(/\s+/g,''); };
              var prefix = text(m.parts);
              return !!prefix && text(x.parts).startsWith(prefix);
            });
            if (existing) {
              existing.id = x.id;
              var row = chatRows.get(existing);
              if (existing.partial) {
                existing.partial = false;
                existing.parts = x.parts;
                if (row?.isConnected) row.replaceWith(chatMessageEl(existing,null,row.classList.contains('cont')));
              } else if (row) row.dataset.messageId = x.id;
            }
            else {
              chatPush({ id: x.id, who: who, ts: x.ts, parts: x.parts });
              if (x === newest && who === 'her') hasNewReply = true;
            }
          });
          if (hasNewReply && chatLastId > 0) {
            chatNotify('',newest.id);
            stageFace(newest.parts?.[0]?.stage);
          }
          chatLastId = Math.max(chatLastId, newest.id);
          try { localStorage.setItem('fb:lastid', String(chatLastId)); } catch (e) {}
          chatCacheSave();
          chatMaybeScroll();
        });
}
var chatTimer = null;
function chatStartPoll() {
  if (chatTimer) clearInterval(chatTimer);
  chatTimer = setInterval(function () {
    if (document.hidden || chatSeq || (pendingSticker && !pendingSticker.submitted) || !chatBox()) return;
    chatSyncHistory().catch(function () {});
  },15000);
}

/* 全局未读：不在聊天页也能知道她又说话了 */
var chatLastId = 0;
try { chatLastId = parseInt(localStorage.getItem('fb:lastid') || '0', 10) || 0; } catch (e) {}

function chatBadge(on) {
  var it = null;
  Array.prototype.forEach.call(document.querySelectorAll('.nav-item'), function (n) {
    if (n.dataset.k === 'chat') it = n;
  });
  if (!it) return;
  var dot = it.querySelector('.nbadge');
  if (on) {
    if (!dot) {
      dot = el('span', 'nbadge', '');
      it.appendChild(dot);
    }
  } else if (dot) {
    dot.remove();
  }
}

function startGlobalPoll() {
  window.tideCheckInbox=function () {
    try {
      if (chatSeq || window.tidePolling) return;
      var onChat = !!chatBox();
      if (onChat && !document.hidden) return;
      window.tidePolling=true;
      return fetch(API + 'chat/history?n=2', { cache: 'no-store',signal:AbortSignal.timeout(8500) })
        .then(function (r) { return r.json(); })
        .then(function (d) {
          var items = (d && d.items) || [];
          if (!items.length) return;
          var last = items[items.length - 1];
          if (!last || !last.id) return;
          if(chatSeq)return;
          if(last.who==='her' && chatItems.some(row=>!row.id && row.who==='her' && Math.abs(last.ts-row.ts)<180 &&
            (row.parts||[]).map(p=>p.v||p.id).join('')===(last.parts||[]).map(p=>p.v||p.id).join('')))return;
          if (last.id > chatLastId && onChat) {
            if(last.who==='her' && chatLastId>0)chatNotify('',last.id);
            return;
          }
          if (last.id > chatLastId) {
            var fresh = last.who === 'her' && chatLastId > 0;
            chatLastId = last.id;
            try { localStorage.setItem('fb:lastid', String(chatLastId)); } catch (e) {}
            if (fresh) {chatBadge(true);chatNotify('',last.id);}
          }

        }).catch(function () {}).finally(()=>{window.tidePolling=false;});
    } catch (e) {window.tidePolling=false;}
  };
  setInterval(()=>{if(!document.hidden || (!window.chrome?.webview&&!/Android/i.test(navigator.userAgent)))window.tideCheckInbox();},18000);
}

function chatFillStats() {
  fetch(API + 'chat/stats', { cache: 'no-store' })
    .then(function (r) { return r.json(); })
    .then(function (d) {
      var n = document.getElementById('ccstat');
      if (!n || !d || !d.ok) return;
      n.textContent = '今天 ' + d.total + ' 句 · 你 ' + d.mine +
        ' / 她 ' + d.hers + ' · ' + d.words + ' 字 · ' + d.first + '–' + d.last;
    }).catch(function () {});
}

function chatCard() {
  var wrap = document.querySelector('.chatwrap');
  if (!wrap) return;
  var car = el('div', 'ccard');
  car.id = 'ccard';
  document.querySelector('#mhead .cctop')?.remove();
  var top = el('div', 'cctop');
  var txt = el('span', 'cctxt');
  var clothing = el('span','cc-outfit');
  clothing.dataset.outfitCurrent = '';
  txt.append(clothing);
  var arrow = el('span', 'ccarrow');
  arrow.innerHTML='<svg width="14" height="14" viewBox="0 0 16 16" aria-hidden="true"><path d="m4 6 4 4 4-4" fill="none" stroke="currentColor" stroke-width="1.5" stroke-linecap="round"/></svg>';
  top.appendChild(txt);
  top.appendChild(arrow);
  top.setAttribute('role','button');
  top.setAttribute('aria-expanded','false');
  top.setAttribute('aria-controls','ccbody');
  top.tabIndex=0;
  top.onkeydown=function(e){if(e.key==='Enter' || e.key===' '){e.preventDefault();chatCardExpand();}};
  top.onclick = chatCardExpand;
  var body = el('div', 'ccbody');
  body.append(el('div','look-parts'));
  body.id = 'ccbody';
  var dayEl = el('div', 'ccday', '');
  dayEl.id = 'ccday';
  body.append(el('div','ccstat cc-life'),dayEl);
  var statEl = el('div', 'ccstat', '');
  statEl.id = 'ccstat';
  body.appendChild(statEl);
  var recentReaction = el('div','ccstat cc-reaction-state');
  recentReaction.hidden = true;
  body.appendChild(recentReaction);
  var intimacyLink=el('a','ccstat cc-intimacy-state');
  intimacyLink.href='#/physio/intimate';
  intimacyLink.dataset.intimacySummary='';
  intimacyLink.textContent='查看亲密状态';
  body.appendChild(intimacyLink);
  var mono = el('div','ccmono');
  mono.hidden = true;
  body.appendChild(mono);
  chatFillStats();
  fetch(API + 'chat/day', { cache: 'no-store' })
    .then(function (r) { return r.json(); })
    .then(function (d) {
      if (d && d.ok && d.day) dayEl.textContent = '今日安排 · ' + TideUI.schedule(d.day);
      if (d && d.place) { window.__chatPlace = d.place; chatStatus(); }
    }).catch(function () {});
  top.title='查看穿搭和状态';
  top.setAttribute('aria-label','查看穿搭和状态');
  document.querySelector('#mhead .ht').appendChild(top);
  car.appendChild(body);
  wrap.insertBefore(car, wrap.firstChild);
  refreshOutfitLabels();
  paintChatStatus();
  if(sharedPhysio.current())paintIntimacySummary(sharedPhysio.current());

  get('life',true).then(function (d) {
    if (!car.isConnected) return;
    if (d?.now && !chatPhysio) {
      chatLife = d.now;
      paintChatStatus();
    }
    var grid = el('div', 'ccgrid');
    ((d && d.metrics) || []).forEach(function (m) {
      var cell = el('div', 'cccell');
      cell.appendChild(el('span', 'cck', m.name));
      var reading = el('span','ccv',Math.round((m.v || 0)*100) + '%');
      reading.dataset.lifeMetric = m.k || '';
      reading.dataset.lifeFallback = (m.v || 0)*100;
      cell.appendChild(reading);
      grid.appendChild(cell);
    });
    body.appendChild(grid);
    paintChatStatus();
    var tools = el('div', 'ctools');
    var fb = el('button', 'ctool', '字号 ' + chatFontName());
    fb.id = 'cfontlab';
    fb.onclick = chatCycleFont;
    var eb = el('button', 'ctool', '导出记录');
    eb.onclick = chatExport;
    var pb = el('button', 'ctool', '主动 …');
    pb.id = 'cprolab';
    pb.onclick = chatToggleProactive;
    var qb = el('button', 'ctool', '频繁 …');
    qb.id = 'cfreqlab';
    qb.onclick = chatCycleProactive;
    var vb = el('button', 'ctool', '音色 ' + chatVoiceName());
    vb.id = 'cvoicelab';
    vb.onclick = chatCycleVoice;
    var rb = el('button', 'ctool', '语速 ' + chatRateName());
    rb.id = 'cratelab';
    rb.onclick = chatCycleRate;
    tools.appendChild(fb);
    tools.appendChild(eb);
    tools.appendChild(pb);
    tools.appendChild(qb);
    tools.appendChild(vb);
    tools.appendChild(rb);
    fetch(API + 'chat/cfg', { cache: 'no-store' })
      .then(function (r) { return r.json(); })
      .then(function (d) {
        var on = (d && d.cfg && d.cfg.proactive_enabled) !== false;
        pb.textContent = '主动 ' + (on ? '开' : '关');
        qb.textContent = '频繁 ' + chatProName(d.cfg || {});
      }).catch(function () {});
    if (window.tidePreferences) {
      const alerts=el('button','ctool','提醒与陪伴');alerts.onclick=window.tidePreferences;tools.append(alerts);
    } else if (window.Notification) {
      var notifications = el('button','ctool',Notification.permission === 'granted' ? '通知已开启' : '开启桌面通知');
      notifications.disabled = Notification.permission === 'granted' || Notification.permission === 'denied';
      if (Notification.permission === 'denied') notifications.textContent = '通知已关闭';
      notifications.onclick = async function () {
        var permission = await chatAskNotify();
        if (permission === 'granted') { notifications.textContent = '通知已开启'; notifications.disabled = true; }
      };
      tools.appendChild(notifications);
    }
    body.appendChild(tools);
  }).catch(function () {});
}

async function chatJumpTo(mid, box) {
  mid = Number(mid);
  if (!mid || !box) return;
  function reveal() {
    var row = box.querySelector('[data-message-id="' + mid + '"]');
    if (!row) return false;
    chatFollowTail = false;
    row.scrollIntoView({block:'center'});
    row.classList.add('cflash');
    setTimeout(function () { row.classList.remove('cflash'); },1600);
    history.replaceState(null,'','#/chat');
    return true;
  }
  if (chatBox() !== box || reveal()) return;
  try {
    var response = await fetch(API + 'chat/history?n=35&before=' + (mid + 1),{cache:'no-store'});
    if (!response.ok) throw new Error('读取失败');
    var data = await response.json();
    if (chatBox() !== box) return;
    var existing = new Set(chatItems.map(function (item) { return item.id; }));
    var older = (data.items || []).filter(function (item) { return !existing.has(item.id); });
    chatItems = older.map(chatServerItem).concat(chatItems).sort(function (a,b) {
      return a.id && b.id ? a.id - b.id : a.ts - b.ts;
    });
    if (older.length) { chatOldest = older[0].id; chatOlderAvailable = older.length >= 35; }
    chatRenderAll();
    if (!reveal()) toast('这条消息可能已被删除','bad');
  } catch (error) {
    if (chatBox() === box) toast('暂时打不开这条历史消息','bad');
  }
}

function renderChatActions() {
  if (!document.body.classList.contains('chat-mode')) return;
  setActions(chatActions());
  Tide.voice.button(actions);
  var library = el('button','abtn','资料');
  Tide.icon(library,'profile');
  library.setAttribute('aria-label','聊天资料和收藏');
  library.title='聊天资料和收藏';
  library.onclick = chatOpenLibrary;
  actions.appendChild(library);
  var mobileStage = el('button','abtn mobile-stage','Live2D');
  mobileStage.setAttribute('aria-pressed',String(document.body.classList.contains('show-stage')));
  mobileStage.onclick = function () {
    var open = document.body.classList.toggle('show-stage');
    if (!open) TideUI.close();
    mobileStage.setAttribute('aria-pressed',String(open));
    syncStage();
  };
  actions.appendChild(mobileStage);
}

function renderChat() {
  head('小鱼丸', '她在等你说话', false);
  renderChatActions();
  view.innerHTML = '';
  var wrap = el('div', 'chatwrap');
  var box = el('div', 'chatbox');
  box.id = 'cbox';
  chatSelection = null;
  box.addEventListener('click',function (event) {
    if (!chatSelection || event.target.closest('.chat-select-one')) return;
    var id = Number(event.target.closest('.crow')?.dataset.messageId);
    if (!id) return;
    event.preventDefault();
    event.stopPropagation();
    chatSelectMessage(id);
  },true);
  var jump = el('button', 'cjump', '↓');
  jump.id = 'cjump';
  jump.setAttribute('aria-label','回到最新消息');
  jump.onclick = function () { chatScroll(); chatShowJump(false); };
  box.onscroll = function () {
    chatFollowTail = chatNearBottom();
    chatShowJump(!chatFollowTail);
    chatScrollMemo = box.scrollTop;
  };
  var bar = el('div', 'chatbar');
  var ep = chatBuildEmoji();
  var file = document.createElement('input');
  file.type = 'file';
  file.accept = 'image/*';
  file.multiple = true;
  file.id = 'cfil';
  file.style.display = 'none';
  file.onchange = function () { chatStageFiles(file.files); file.value = ''; };
  var attBtn = el('button', 'cemo');
  attBtn.innerHTML = '<svg width="19" height="19" fill="none" viewBox="0 0 24 24" stroke="currentColor" stroke-width="1.5" stroke-linecap="round"><rect x="3" y="3" width="18" height="18" rx="4"/><circle cx="9" cy="9" r="2"/><path d="m4 18 5-4 3 2 4-5 5 5"/></svg>';
  attBtn.setAttribute('aria-label','发图');
  attBtn.id = 'catt';
  attBtn.title = '发图';
  attBtn.onclick = chatAttach;
  var emoBtn = el('button', 'cemo');
  emoBtn.innerHTML = '<svg width="19" height="19" fill="none" viewBox="0 0 24 24" stroke="currentColor" stroke-width="1.5" stroke-linecap="round"><circle cx="12" cy="12" r="9"/><path d="M9 9v1m6-1v1m-7 4q4 5 8 0"/></svg>';
  emoBtn.title = '聊天表情包';
  emoBtn.setAttribute('aria-label', '聊天表情包');
  emoBtn.onclick = chatToggleEmoji;
  var ta = document.createElement('textarea');
  ta.id = 'cin';
  ta.rows = 1;
  ta.placeholder = '跟她说点什么…';
  ta.setAttribute('aria-label','消息输入');
  var taAutoGrow = function () {
    ta.style.height = 'auto';
    ta.style.overflowY='hidden';
    const height=ta.scrollHeight+ta.offsetHeight-ta.clientHeight;
    ta.style.height=Math.min(120,height)+'px';
    if(height>120)ta.style.overflowY='auto';
  };
  ta.setAttribute('enterkeyhint', 'send');
  try { ta.value = localStorage.getItem('fb:draft') || ''; } catch (e) {}
  var growFrame;
  ta.onfocus = () => StageCues.typing(true);
  ta.onblur = () => StageCues.typing(false);
  ta.oninput = function () {
    StageCues.typing(true);
    if (!growFrame) growFrame = requestAnimationFrame(function () {
      growFrame = 0;
      if (ta.isConnected) taAutoGrow();
    });
    try { localStorage.setItem('fb:draft', ta.value); } catch (e) {}
  };
  ta.onkeydown = function (e) {
    // 中文输入法正在选词时按回车只是上屏，不能当发送
    if (e.isComposing || e.keyCode === 229 || e.key === 'Process') return;
    if (e.key === 'Enter' && !e.shiftKey) { e.preventDefault(); void chatSendComposer(); }
  };
  ta.addEventListener('paste', chatPasteImage);
  box.addEventListener('dragover', function (e) { e.preventDefault(); });
  box.addEventListener('drop', function (e) { e.stopPropagation(); chatDropImage(e); });
  var btn = el('button', 'cbtn', '发送');
  btn.id = 'csend';
  btn.onclick = function () { void chatSendComposer(); };
  bar.appendChild(attBtn);
  bar.appendChild(emoBtn);
  bar.appendChild(ta);
  appendVoiceReply(bar);
  bar.appendChild(btn);
  var pin = el('section','chat-pin');
  pin.id = 'chatPin';
  pin.hidden = true;
  wrap.appendChild(pin);
  const shore=el('div','chat-shore');
  const light=el('div','chat-reflections');
  light.setAttribute('aria-hidden','true');
  light.append(el('div','weather-layer'),el('div','chat-meteors'));
  shore.append(light,box);
  wrap.appendChild(shore);
  var selection = el('div','chat-selection');
  selection.id = 'chatSelection';
  selection.hidden = true;
  var copySelected = el('button','abtn chat-copy-selected','复制所选');
  copySelected.onclick = function () {
    var text = chatItems.filter(function (item) { return chatSelection?.has(item.id); })
      .map(function (item) {
        var content = (item.parts || []).map(function (part) { return part.t === 'img' ? '[图片]' : part.v || ''; }).join('\n');
        return (item.who === 'me' ? '我' : '小鱼丸')+' · '+chatHm(item.ts)+'\n'+content;
      }).join('\n\n');
    if (text) chatCopy(text);
  };
  var cancelSelect = el('button','abtn','退出多选');
  cancelSelect.onclick = function () { chatSelection = null; chatRenderSelection(); };
  selection.append(el('span'),copySelected,cancelSelect);
  wrap.appendChild(selection);
  wrap.appendChild(jump);
  wrap.appendChild(ep);
  var qbar = el('div', 'cqbar');
  qbar.id = 'cqbar';
  qbar.style.display = 'none';
  wrap.appendChild(qbar);
  setTimeout(chatQuoteBar, 10);
  var attachmentTray = el('div','chat-attachments');
  attachmentTray.id = 'chatAttachments';
  attachmentTray.hidden = true;
  wrap.append(attachmentTray,bar,file);
  view.appendChild(wrap);
  if (ta.value) taAutoGrow();
  chatViewportObserver?.disconnect();
  chatViewportObserver = new ResizeObserver(function () {
    if (chatFollowTail && chatBox() === box) chatMaybeScroll();
  });
  chatViewportObserver.observe(box);
  chatRenderPin();
  chatRenderAttachments();
  chatSetBusy(!!(chatSeq || chatUploading || (pendingSticker && !pendingSticker.submitted)));

  chatHeadAvatar(true);
  if (chatSeq) chatHeadTyping(true);
  chatCard();
  chatBadge(false);
  chatStartPoll();
  chatMarkReady();
  var _want = (location.hash.split('/')[2] || '');
  chatItems = chatCacheLoad();
  chatOldest = chatItems.find(function (item) { return !!item.id; })?.id || 0;
  chatOlderAvailable = chatOldest > 0;
  chatRenderAll();
  chatStatus();
  if (window.__chatStatusTimer) clearInterval(window.__chatStatusTimer);
  window.__chatStatusTimer = setInterval(function () {
    if (document.hidden) return;
    if (!document.getElementById('ccard')) {
      clearInterval(window.__chatStatusTimer);
      return;
    }
    chatStatus();
    chatFillStats();
  }, 60000);
  chatAfterPaint(cfgSyncTts);
  var _cached = chatItems.length ? [] : chatLocalCache.load();
  if (!_cached.length && !chatItems.length && !chatSeq) chatSkeleton(true);
  if (_cached.length && !chatItems.length) {
    chatItems = _cached;
    chatRenderAll();
    chatScroll();
  }
  var openingChange = chatChange;
  fetch(API + 'chat/boot?n=60', { cache: 'no-store' })
    .then(function (r) {
      if (!r.ok) throw new Error(r.status);
      setNet(r.headers.get('X-Source') === 'cache' ? 'cache' : 'live');
      return r.json();
    })
    .then(function (d) {
      if (chatBox() !== box || !d || !d.ok || !Array.isArray(d.items)) return;
      if (openingChange !== chatChange || chatSeq || chatUploading) {
        chatSkeleton(false);
        return;
      }
      var unsent = chatItems.filter(function (item) { return item.failed && item.resendDraft; });
      if (!d.items.length) {
        chatItems = unsent;
        chatOldest = chatLastId = 0;
        try { localStorage.removeItem('fb:lastid'); } catch (e) {}
        chatLocalCache.save(chatItems);
        chatCacheSave();
        chatSkeleton(false);
        chatRenderAll();
        if (_want) void chatJumpTo(_want,box);
        return;
      }
      var previousItems = chatItems;
      chatItems = d.items.map(chatServerItem).concat(unsent);
      if (chatLastId > 0) {
        for (var ui = 0; ui < chatItems.length; ui++) {
          if (chatItems[ui].id && chatItems[ui].id > chatLastId) {
            chatItems[ui].unread = true;
            break;
          }
        }
      }
      var maxId = 0;
      chatItems.forEach(function (m) { if (m.id && m.id > maxId) maxId = m.id; });
      if (maxId > chatLastId) {
        chatLastId = maxId;
        try { localStorage.setItem('fb:lastid', String(chatLastId)); } catch (e) {}
      }
      chatOldest = d.items[0].id || 0;
      chatOlderAvailable = d.items.length >= 60;
      chatLocalCache.save(chatItems);
      chatSkeleton(false);
      if (d.stats && d.stats.ok) {
        var _n = document.getElementById('ccstat');
        if (_n) {
          _n.textContent = '今天 ' + d.stats.total + ' 句 · 你 ' + d.stats.mine +
            ' / 她 ' + d.stats.hers + ' · ' + d.stats.words + ' 字 · ' +
            d.stats.first + '–' + d.stats.last;
        }
      }
      if (d.place) { window.__chatPlace = d.place; }
      if (d.cfg && d.cfg.tts_voice) { syncVoice(d.cfg.tts_voice); }
      if (d.cfg && d.cfg.tts_rate) { chatRate = d.cfg.tts_rate; }
      chatCacheSave();
      if (previousItems.length === chatItems.length && JSON.stringify(previousItems) === JSON.stringify(chatItems)) {
        chatItems = previousItems;
        var more = document.getElementById('cmore');
        if (more) {
          more.disabled = !chatOlderAvailable || chatLoadingOlder;
          more.textContent = chatOlderAvailable ? '↑ 加载更早' : '没有更早的消息';
        }
      } else chatRenderAll();
      if (_want) void chatJumpTo(_want,box);
    }).catch(function () {
      if (chatBox() !== box) return;
      chatSkeleton(false);
      setNet('cache');
      if (_want) void chatJumpTo(_want,box);
    });
}

/* ---------------- 关于 ---------------- */
var APP_VERSION = '2.8.5';

function renderAbout() {
  head('关于', '潮汐 · 小鱼丸', true);
  setActions([]);
  var rows = [
    ['海边回忆', '从「更多」或「一起玩」打开。最近 365 件海边小事保存在本机，聊天提及时会带入活动的日期和结果。你的愿望原文、画布和照片留在本机。'],
    ['安静陪伴', '在「陪伴」的「一起玩」里点「安静陪伴」。小鱼丸会安静待着，停留一分钟后记下这次看海。'],
    ['灯塔湾', '打开「陪伴」，在「一起玩」里捡贝壳、拍合照或一起画画。打水漂时等白点进入金色区域再出手，下一轮轮到小鱼丸。'],
    ['海边聊天', '输入框下方会显示随消息发送的场景。发出去的对话也能在聊天页看到。漂流瓶里的纸条只留在本机。'],
    ['语音', 'Windows 上先打开小鱼丸语音连接器，再点「语音回我」并发送消息。只对这条生效，再点一次取消。展开聊天页的「查看状态」可以换音色。'],
    ['连续对话', '在 Windows 聊天页打开「语音」，点「说一句」可用本机识别中文。勾选连续对话后，识别的文字会自动发送，每次语音播完会再听下一句。切页或挂断即可退出。'],
    ['神态', '聊天时小鱼丸自己选神态。你也能在舞台上点「动作与表情」，手动动作优先。'],
    ['天气与光线', '默认跟随本机时间。点「更多」可选择城市同步天气，或单独切换晴昼、落日和月夜。'],
    ['音效', '顶栏的扬声器控制切页、消息和互动提示音。设置里的「音频与语音」可以单独调节界面、音乐、语音、环境和脚步。'],
    ['消息', '双击消息可以引用。按 Enter 发送，Shift + Enter 换行。'],
    ['图片', '点输入框旁边的图片按钮，也可以从剪贴板粘贴或拖入图片。发送前能预览和移除。'],
    ['回忆', '在聊天页点「搜索」找以前说过的话，点「资料」查看收藏和图片。'],
    ['日常', '展开聊天页顶部的穿搭栏，查看今天的安排和身体状态，也能设置字号和主动聊天频率。']
  ];
  view.innerHTML = '';
  var ver = el('div', 'about-ver tu-art');
  ver.innerHTML = '<img class="ab-logo" src="icon-192.png" alt="潮汐">' +
    '<div class="ab-brand"><b>潮汐 ' + APP_VERSION + '</b>' +
    '<span>海洋情感陪伴桌面软件 · 潮汐 3.0 品质重构进行中</span></div>';
  view.appendChild(ver);
  var wrap = el('div', 'about');
  var head1 = el('div', 'ab-h', '她能做什么');
  wrap.appendChild(head1);
  var grid = el('div', 'ab-grid');
  rows.forEach(function (r) {
    var box = el('div', 'ab-row');
    box.appendChild(el('div', 'ab-k', r[0]));
    box.appendChild(el('div', 'ab-v', r[1]));
    grid.appendChild(box);
  });
  wrap.appendChild(grid);
  var foot = el('div', 'ab-foot');
  foot.innerHTML = '<span>潮汐 · 私有部署</span><a href="house/source.html" target="_blank" rel="noopener">家园源码与资源授权说明</a>';
  wrap.appendChild(foot);
  view.appendChild(wrap);
}

var readingEvents = new AbortController();
function route() {
  readingEvents.abort();
  readingEvents = new AbortController();
  try { view.querySelector('.physio-page')?.contentWindow?.PhysioStudio?.flushPending(); } catch (e) {}
  if (closeMonitor) closeMonitor();
  TideUI.leave();
  Tide.captureStage();
  document.querySelector('#mhead .cctop')?.remove();
  Tide.leave();
  var h = location.hash.replace(/^#\/?/, '');
  var seg = h.split('/').filter(Boolean);
  var k = seg[0] || 'home';
  document.body.classList.toggle('home-mode',k==='home');
  document.body.classList.toggle('wardrobe-mode',k==='wardrobe'||k==='fit');
  document.body.dataset.theme=k==='house'?'hearth':['star','diary','timeline','album','memory'].includes(k)?'stars':'ocean';
  document.body.dataset.scene=k||'chat';
  const reading=document.body.dataset.theme==='stars';
  document.body.classList.toggle('reading-mode',reading);
  const dock=document.getElementById('side');
  dock.hidden=reading;dock.inert=reading;
  document.body.classList.toggle('sea-mode', k === 'sea');
  if (k !== 'chat' && k !== '' && window.__chatStatusTimer) clearInterval(window.__chatStatusTimer);
  if (k !== 'chat' && k !== '' && chatTimer) {clearInterval(chatTimer);chatTimer=null;}
  markNav(k === '' ? 'chat' : k);
  document.body.classList.remove('mode-full');
  if (StarMap && StarMap.stop) StarMap.stop();
  if (stopSea) { stopSea(); stopSea = null; }
  document.body.classList.toggle('chat-mode', k === '' || k === 'chat');
  StageCues.route();
  if (k === '' || k === 'chat') return renderChat();
  chatMenuClose();
  chatViewportObserver?.disconnect();
  delete sub.dataset.orig;
  sub.classList.remove('typing-sub');
  chatHeadAvatar(false);
  if (k === 'home') return TideUI.home();
  if (k === 'overview') return renderOverview();
  if (k === 'timeline') return renderTimeline();
  if (k === 'search') return renderSearch(seg[1]);
  if (k === 'chat-search') return searchChatHistory(seg[1]);
  if (k === 'diary' && seg[1]) return renderArticle(seg[1]);
  if (k === 'diary') return renderDiary();
  if (k === 'star') return renderStar();
  if (k === 'sea') return renderSea(seg[1]==='passage');
  if (k === 'house') return renderHouse();
  if (k === 'memory') return renderMemory();
  if (k === 'album') return renderAlbum();
  if (k === 'wardrobe') return renderWardrobe();
  if (k === 'fit') return renderFit();
  if (k === 'body' || k === 'physio') return renderPhysio(seg[1]);

  if (k === 'life') return renderLife();
  if (k === 'console') return renderConsole();
  if (k === 'settings') return TideUI.settings();
  if (k === 'qzone') return renderQzone();
  if (k === 'about') return renderAbout();
  return renderOverview();
}

backBtn.onclick = function () {
  if (history.length > 1) history.back();
  else location.hash = '#/';
};
window.addEventListener('hashchange', route);
document.addEventListener('visibilitychange', function () {
  if (!document.hidden) { chatUnread = 0; chatTitle(0); }
});

chatApplyFont();
buildNav();
route();
startGlobalPoll();
function syncStage() {
  if(innerWidth<=720&&document.body.matches('.chat-mode.tu-open')){
    document.body.classList.add('show-stage');
    document.querySelector('.mobile-stage')?.setAttribute('aria-pressed','true');
  }
  var shore = document.body.classList.contains('sea-mode');
  var petMode=document.documentElement.classList.contains('desktop-pet');
  var chatVisible = !document.hidden && document.documentElement.dataset.power !== "fullscreen" && (petMode || shore || document.body.classList.contains('home-mode') ||
    document.body.classList.contains('wardrobe-mode') ||
    (document.body.classList.contains('chat-mode') && (window.innerWidth > 720 || document.body.classList.contains('show-stage'))));
  var stageDocBody = stageFrame?.contentDocument?.body;
  if (stageDocBody) {
    stageDocBody.classList.toggle('shore', shore || document.body.classList.contains('wardrobe-mode'));
    stageDocBody.classList.toggle('open-stage', petMode || !shore && (document.body.classList.contains('home-mode') || document.body.classList.contains('chat-mode')));
  }
  Tide.syncSky();
  var avatar = stageReady && stageFrame?.contentWindow?.PhysioStudio?.avatar;
  var ticker = avatar?.app?.ticker;
  if (!chatVisible) {
    if (ticker?.started) {stageFrame.contentWindow.PhysioStudio.behavior?.attend('away');ticker.stop();}
    StageCues.sync();
    if (avatar?.videoEl && !avatar.videoEl.paused) {
      avatar.dancePausedOffstage = true;
      avatar.videoEl.pause();
    }
    return;
  }
  if (ticker && !ticker.started) {ticker.start();stageFrame.contentWindow.PhysioStudio.behavior?.attend('back');}
  if (avatar?.dancePausedOffstage) {
    avatar.dancePausedOffstage = false;
    avatar.resumeDanceVideo().catch(function () {});
  }
  stageMount();
  StageCues.sync();
}
window.addEventListener('hashchange', syncStage);
window.addEventListener('resize', syncStage);
document.addEventListener('visibilitychange', syncStage);
requestAnimationFrame(syncStage);

(function () {
  var el2 = document.getElementById('ver');
  if (el2) el2.textContent = 'v' + APP_VERSION + ' · web';
  if (window.fishapp && window.fishapp.info) {
    window.fishapp.info().then(function (i) {
      if (el2) el2.textContent = 'v' + i.version + ' · app';
    }).catch(function () {});
  }
})();


/* llbot-offline-banner */
(function () {
  function el() { return document.getElementById('lb-banner'); }
  function show(txt, href) {
    var d = el();
    if (!d) {
      d = document.createElement('div');
      d.id = 'lb-banner';
      d.style.cssText = 'position:fixed;left:0;right:0;top:0;z-index:99999;background:#7a1f2b;color:#ffe9ec;' +
        'font:13px/1.55 -apple-system,"PingFang SC","Microsoft YaHei",sans-serif;padding:8px 12px;' +
        'display:flex;gap:12px;align-items:center;justify-content:center;box-shadow:0 2px 14px #0008';
      document.body.appendChild(d);
      document.body.style.paddingTop = '36px';
    }
    d.innerHTML = '<span>小鱼丸的 QQ 掉线了 · ' + txt + '</span>' +
      (href ? '<a href="' + href + '" style="color:#fff;font-weight:600;text-decoration:none;' +
        'border-bottom:1px solid #ffffff99;white-space:nowrap">去扫码 ›</a>' : '');
  }
  function hide() {
    var d = el();
    if (d) { d.remove(); document.body.style.paddingTop = ''; }
  }
  function poll() {
    if (document.hidden) return;
    fetch('api/console', { cache: 'no-store' }).then(function (r) { return r.json(); }).then(function (d) {
      var s = (d.services || []).filter(function (x) { return x.name === 'llbot'; })[0];
      if (s && !s.ok) { show(s.error || '待扫码', 'qr.html'); } else { hide(); }
    }).catch(function () {});
  }
  setTimeout(poll, 1200);
  setInterval(poll, 15000);
})();

/* The top navigation remains available on narrow windows. */
document.addEventListener('keydown', function (event) {
  if (!(event.ctrlKey || event.metaKey) || event.key.toLowerCase() !== 'f') return;
  event.preventDefault();
  if (document.body.classList.contains('chat-mode')) chatSearch();
  else location.hash = '#/search';
});

/* 轻提示：操作成功/失败的即时反馈，2.4 秒自己消失 */
var toastTimer = null;
function toast(msg, kind) {
  var t = document.getElementById('toast');
  if (!t) {
    t = document.createElement('div');
    t.id = 'toast';
    document.body.appendChild(t);
  }
  t.textContent = msg;
  t.className = 'toast show' + (kind ? ' ' + kind : '');
  if (toastTimer) clearTimeout(toastTimer);
  toastTimer = setTimeout(function () { t.className = 'toast'; }, 2400);
}

/* 任何没被 catch 的请求失败，都给她一句人话，而不是静默 */
window.addEventListener('unhandledrejection', function (e) {
  var r = e && e.reason;
  var m = (r && (r.message || r)) || '';
  m = String(m);
  if (/Failed to fetch|NetworkError|load failed/i.test(m)) {
    toast('网络不太顺，等两秒再试', 'bad');
  } else if (m) {
    toast('没成功：' + m.slice(0, 24), 'bad');
  }
});
