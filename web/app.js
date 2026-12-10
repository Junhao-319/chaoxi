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
var netState = '';

var NAV = [
  { key: 'chat', name: '聊天', icon: '✉' },
  { key: 'physio', name: '生理面板', icon: '◉' },
  { key: 'star', name: '记忆星图', icon: '✦' },
  { key: 'house', name: '小鱼丸的家' },
  { key: 'sea', name: '看海' },
  { key: 'overview', name: '概览', icon: '◎' },
  { key: 'timeline', name: '时间线', icon: '≡' },
  { key: 'diary', name: '日记本', icon: '✎' },
  { key: 'album', name: '画册', icon: '▣' },
  { key: 'wardrobe', name: '衣柜', icon: '❖' },
  { key: 'life', name: '生命', icon: '◔' },
  { key: 'console', name: '控制台', icon: '▤' },
  { key: 'qzone', name: '说说', icon: '❝' },
  { sep: 1 },
  { key: 'about', name: '关于', icon: 'ⓘ' }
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
  netEl.innerHTML = '<span class="dot"></span>' +
    (st === 'live' ? '已连上她的服务器' : st === 'cache' ? '离线 · 显示上次的数据' : '连接中…');
}
function get(path, force) {
  if (!force && cache[path]) return Promise.resolve(cache[path]);
  return fetch(API + path, { cache: 'no-store' })
    .then(function (r) {
      if (!r.ok) throw new Error(r.status);
      setNet(r.headers.get('X-Source') === 'cache' ? 'cache' : 'live');
      return r.json();
    })
    .then(function (d) {
      cache[path] = d;
      // 落一份到本地，断网时顶上
      try { localStorage.setItem('fb:' + path, JSON.stringify(d)); } catch (e) {}
      return d;
    })
    .catch(function (e) {
      try {
        var c = localStorage.getItem('fb:' + path);
        if (c) {
          var d = JSON.parse(c);
          cache[path] = d;
          setNet('cache');
          return d;
        }
      } catch (e2) {}
      setNet('cache');
      throw e;
    });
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
  sub.textContent = s || '';
  backBtn.hidden = !showBack;
}
function setActions(list) {
  actions.innerHTML = '';
  var sb = el('button', 'abtn', '搜索');
  sb.setAttribute('aria-label', '搜索');
  sb.onclick = function () {
    if (document.body.classList.contains('chat-mode')) chatSearch();
    else location.hash = '#/search';
  };
  actions.appendChild(sb);
  (list || []).forEach(function (a) {
    var b = el('button', 'abtn', a.label);
    b.onclick = a.on;
    actions.appendChild(b);
  });
}

/* ---------------- 导航 ---------------- */
function buildNav() {
  navEl.innerHTML = '';
  NAV.forEach(function (n) {
    if (n.sep) return;
    var d = el('button', 'nav-item');
    d.type = 'button';
    d.dataset.k = n.key;
    if (n.icon) d.appendChild(el('span','ni',n.icon));
    d.appendChild(el('span','',n.name));
    d.onclick = function () { location.hash = '#/' + n.key; };
    navEl.appendChild(d);
  });
}
function markNav(k) {
  Array.prototype.forEach.call(navEl.querySelectorAll('.nav-item'), function (n) {
    n.classList.toggle('on', n.dataset.k === k);
    if (n.dataset.k === k) n.setAttribute('aria-current', 'page');
    else n.removeAttribute('aria-current');
  });
  var current = navEl.querySelector('.on');
  if (!current) return;
  var tab = current.getBoundingClientRect(), bar = navEl.getBoundingClientRect();
  if (tab.left < bar.left) navEl.scrollLeft += tab.left-bar.left;
  else if (tab.right > bar.right) navEl.scrollLeft += tab.right-bar.right;
}

/* ---------------- 概览 ---------------- */
function renderOverview() {
  head('概览', '今天她什么样', false);
  setActions([{ label: '刷新', on: function () { cache = {}; route(); } }]);
  loading();
  get('overview').then(function (o) {
    var w = o.wardrobe || {};
    var aff = o.aff || {};
    var mood = (o.mood && o.mood.state) || '';
    var dn = (o.counts && o.counts.diary) || 0;
    var mn = (o.counts && o.counts.memory) || 0;
    var ld = o.last_diary;

    var MOOD_CN = {
      happy: '开心', prickly: '别扭', jealous: '吃醋', clingy: '想黏你',
      sleepy: '困', hungry: '饿', angry: '不高兴', soft: '心疼',
      down: '闷闷的', sulk: '赌气', sad: '难过',
      calm: '平静', shy: '害羞', excited: '兴奋', tired: '有点累',
      neutral: '没什么'
    };

    view.innerHTML = '';
    var ovc = el('div', 'ovchat');
    ovc.id = 'ovchat';
    ovc.innerHTML = '<div class="ovc-l">今天和她聊了 <b>—</b> 句</div>' +
      '<div class="ovc-b">去聊天 ›</div>';
    ovc.onclick = function () { location.hash = '#/chat'; };
    view.appendChild(ovc);
    fetch(API + 'chat/stats', { cache: 'no-store' })
      .then(function (r) { return r.json(); })
      .then(function (d) {
        if (!d || !d.ok) return;
        ovc.querySelector('.ovc-l').innerHTML =
          '今天和她聊了 <b>' + d.total + '</b> 句 · 你 ' + d.mine + ' / 她 ' + d.hers +
          ' · 最后 <b>' + (d.last || '—') + '</b>';
      }).catch(function () {});
    var hero = el('div', 'hero');
    hero.innerHTML =
      '<div class="hi">' + (o.today || '') + '</div>' +
      '<div class="hn">' + (mood ? (MOOD_CN[mood] || mood) : '安安静静的') + '</div>' +
      '<div class="hd">' + (w.name ? ('今天这一身 · ' + esc(w.name)) : '还没翻衣柜') + '</div>';
    var ch = el('div', 'chips');
    if (aff.level != null) ch.appendChild(el('span', 'chip', '好感 Lv.' + aff.level));
    if (aff.today != null) ch.appendChild(el('span', 'chip', '今天 ' + aff.today));
    ch.appendChild(el('span', 'chip', dn + ' 篇日记'));
    ch.appendChild(el('span', 'chip', mn + ' 条记忆'));
    hero.appendChild(ch);
    view.appendChild(hero);

    var tiles = el('div', 'tiles');
    function tile(opt) {
      var t = el('div', 'tile c-' + opt.color);
      t.innerHTML = '<div class="tn">' + opt.name + '</div>' +
        '<div class="td">' + esc(opt.desc) + '</div>' +
        (opt.num != null ? '<div class="tnum">' + opt.num + '</div>' : '');
      t.onclick = function () { location.hash = '#/' + opt.key; };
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
    tile({
      key: 'album', name: '画册', color: 'teal', desc: '存下来的图，有的忘了哪来的'
    });
    tile({
      key: 'qzone', name: '说说', color: 'purple', desc: '发出去的那种，跟私下说的不一样'
    });
    view.appendChild(tiles);
  }).catch(function () {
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
        cache = {};
        try { localStorage.removeItem('fb:' + opt.refresh); } catch (e) {}
        close();
        route();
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
        var e = el('div', 'entry');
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
var TL_COLOR = {
  chat: '#7aa2ff', diary: '#4a7ff5', qzone: '#c084fc',
  memory: '#5eead4', body: '#f59e0b'
};

function renderTimeline() {
  head('时间线', '这些天挤在一起的样子', true);
  setActions([]);
  loadingList(4, 'tl');
  get('timeline').then(function (d) {
    view.innerHTML = '';
    if (!d.items || !d.items.length) {
      view.innerHTML = '<div class="empty"><b>还没有内容</b></div>';
      return;
    }
    d.groups.forEach(function (g) {
      var s = el('div', 'sect');
      s.appendChild(el('div', 'sect-h tl-day', g.day));
      var list = el('div', 'tl');
      g.items.forEach(function (it) {
        var row = el('div', 'tl-row');
        var c = TL_COLOR[it.kind] || '#98a2b3';
        row.innerHTML =
          '<div class="tl-time">' + esc(it.hm) + '</div>' +
          '<div class="tl-dot" style="background:' + c + '"></div>' +
          '<div class="tl-body">' +
          '<div class="tl-head"><span class="tl-kind" style="color:' + c +
          '">' + esc(it.kind_cn) + '</span>' +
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
      view.appendChild(s);
    });
  }).catch(function () { view.innerHTML = '<div class="empty"><b>读不到</b></div>'; });
}

/* ---------------- 日记 ---------------- */
function renderDiary() {
  head('日记本', '夜里写的，有些没给你看', true);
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
  get('diary').then(function (d) {
    view.innerHTML = '';
    if (!d.items || !d.items.length) {
      view.innerHTML = '<div class="empty"><b>还没写</b>等她心里有点事就有了。</div>';
      return;
    }
    d.groups.forEach(function (g) {
      var s = el('div', 'sect');
      s.appendChild(el('div', 'sect-h', g.day));
      var grid = el('div', 'dgrid');
      g.items.forEach(function (a) {
        var e = el('div', 'entry');
        e.innerHTML =
          '<div class="etop">' +
          '<span class="tag k-' + esc(a.kind_base || 'note') + '">' + esc(a.kind_cn) + '</span>' +
          '<span class="etitle">' + esc(a.title) + '</span></div>' +
          '<div class="ebody">' + esc(a.body) + '</div>' +
          '<div class="emeta"><span>' + esc(a.ts_cn) + '</span><span>' + a.chars + ' 字</span></div>';
        e.onclick = function () { location.hash = '#/diary/' + a.id; };
        grid.appendChild(e);
      });
      s.appendChild(grid);
      view.appendChild(s);
    });
  }).catch(function () { view.innerHTML = '<div class="empty"><b>读不到</b></div>'; });
}

function renderArticle(id) {
  head('日记', '', true);
  setActions([]);
  loading();
  get('diary').then(function (d) {
    var a = (d.items || []).filter(function (x) { return String(x.id) === String(id); })[0];
    if (!a) { view.innerHTML = '<div class="empty"><b>没找到这篇</b></div>'; return; }
    head('日记', a.day || '', true);
    view.innerHTML =
      '<div class="article"><div class="ahd">' +
      '<span class="tag k-' + esc(a.kind_base || 'note') + '">' + esc(a.kind_cn) + '</span>' +
      '<h2>' + esc(a.title) + '</h2>' +
      '<div class="awhen">' + esc(a.ts_cn) + ' · ' + a.chars + ' 字</div></div>' +
      '<div class="acontent">' + esc(a.body) + '</div></div>';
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

  Promise.all([get('memory/graph'), get('overview')]).then(function (res) {
    var g = res[0] || {};
    var ov = res[1] || {};
    var stats = g.stats || {};
    view.innerHTML = '';

    // 统计条
    var bar = el('div', 'membar');
    bar.innerHTML =
      '<div class="mb-cell"><b>' + (stats.docs || 0) + '</b><span>条记忆</span></div>' +
      '<div class="mb-cell"><b>' + (stats.links || 0) + '</b><span>条关联</span></div>' +
      '<div class="mb-cell"><b>' + (stats.days || 0) + '</b><span>天跨度</span></div>';
    view.appendChild(bar);

    if (!(stats.docs || 0)) {
      var em = el('div', 'empty');
      em.innerHTML = '<b>她脑子里是空的</b>聊几天，她会自己攒起来的。';
      view.appendChild(em);
      return;
    }

    // 搜索
    var sw = el('div', 'memsearch');
    var inp = document.createElement('input');
    inp.type = 'search';
    inp.placeholder = '查她记住了什么…';
    inp.className = 'ms-inp';
    sw.appendChild(inp);
    view.appendChild(sw);

    var list = el('div', 'memlist');
    view.appendChild(list);

    var hint = el('div', 'memhint');
    var h = ov.memory_health;
    if (h) {
      hint.innerHTML = '<b>摘要</b> ' + esc(h.hint) +
        '<span class="mh-num">已记对话 ' + h.turns + ' 条 / 满 ' +
        h.need_for_summary + ' 条触发整理 · 已归档 ' + h.archive +
        ' · 摘要 ' + h.summaries + '</span>';
    }
    view.appendChild(hint);

    function draw(items) {
      list.innerHTML = '';
      if (!items || !items.length) {
        list.innerHTML = '<div class="empty"><b>没有匹配的</b>换个词试试。</div>';
        return;
      }
      items.forEach(function (m) {
        var c = el('div', 'memcard');
        var tags = (m.tags || []).slice(0, 3).map(function (t) {
          return '<span class="mtag">' + esc(t) + '</span>';
        }).join('');
        c.innerHTML =
          '<div class="mc-top">' +
            '<span class="mc-imp">' + Math.round((m.importance || 0.5) * 100) + '</span>' +
            '<span class="mc-day">' + esc(m.day || '') + '</span>' +
            (m.score != null ? '<span class="mc-score">' + m.score + '</span>' : '') +
          '</div>' +
          '<div class="mc-text">' + esc(m.text) + '</div>' +
          (m.reasoning ? '<div class="mc-why">' + esc(m.reasoning) + '</div>' : '') +
          (tags ? '<div class="mc-tags">' + tags + '</div>' : '');
        list.appendChild(c);
      });
    }

    // 默认全部（按重要度）
    var all = (g.nodes || []).slice().sort(function (a, b) {
      return (b.importance || 0) - (a.importance || 0);
    }).map(function (n) {
      return { text: n.text, tags: n.tags, importance: n.importance,
               created_at: n.created_at,
               day: n.created_at ? new Date(n.created_at * 1000).toISOString().slice(0, 10) : '' };
    });
    draw(all);

    var timer = null;
    inp.oninput = function () {
      clearTimeout(timer);
      var q = inp.value.trim();
      if (!q) { draw(all); return; }
      timer = setTimeout(function () {
        fetch(API + 'memory/recall?q=' + encodeURIComponent(q) + '&n=12')
          .then(function (r) { return r.json(); })
          .then(function (d) { draw((d && d.items) || []); })
          .catch(function () {});
      }, 280);
    };
  }).catch(function () {
    view.innerHTML = '<div class="empty"><b>读不到</b>记忆库还没建起来。</div>';
  });
}

function renderAlbum() {
  head('画册', '存下来的图', true);
  setActions([]);
  loadingList(4, 'grid');
  get('album').then(function (d) {
    view.innerHTML = '';
    var order = d.order || [];
    if (!order.length) { view.innerHTML = '<div class="empty"><b>还没有画</b>她还没画过。</div>'; return; }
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
    view.appendChild(stat);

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
      var paintGrid = function () {
        grid.innerHTML = '';
        g.items.slice(0, albShown).forEach(function (it) {
        var p = el('div', 'ph');
        var im = el('img');
        im.loading = 'lazy';
        im.decoding = 'async';
        var _full = 'img/' + encodeURIComponent(it.name);
        im.src = _full + '?w=360';
        im.dataset.full = _full;
        im.alt = it.mtime_cn;
        im.onclick = function () {
          lightbox(im.dataset.full || im.src,
                   it.mtime_cn + ' · ' + Math.round((it.size || 0) / 1024) + ' KB');
        };
        p.appendChild(im);
        var cap = el('div', 'ph-cap');
        cap.innerHTML = '<span>' + esc(it.mtime_cn || '') + '</span>' +
          '<span class="ph-sz">' + Math.round((it.size || 0) / 1024) + 'KB</span>';
          p.appendChild(cap);
          grid.appendChild(p);
        });
      };
      paintGrid();
      body.appendChild(grid);
      if (albShown < g.items.length) {
        var moreBtn = el('button', 'abtn album-more',
          '再看 ' + Math.min(ALB_STEP, g.items.length - albShown) + ' 张（共 ' + g.items.length + '）');
        moreBtn.onclick = function () {
          albShown = Math.min(albShown + ALB_STEP, g.items.length);
          paintGrid();
          if (albShown >= g.items.length && moreBtn.parentNode) moreBtn.remove();
        };
        body.appendChild(moreBtn);
      }
      Array.prototype.forEach.call(tabs.children, function (b) {
        b.className = 'tab' + (b.dataset.k === active ? ' on' : '');
      });
    }
    order = order.filter(function (k) {
      var gg = d.groups[k];
      return gg && (gg.items || []).length;
    });
    order.forEach(function (k) {
      var g = d.groups[k];
      var _n = (g.items || []).length;
      var b = el('button', 'tab', g.label + ' ' + g.total +
        (g.total > _n ? '（显示 ' + _n + '）' : ''));
      b.dataset.k = k;
      b.onclick = function () { active = k; paint(); };
      tabs.appendChild(b);
    });
    view.appendChild(tabs);
    view.appendChild(body);
    paint();
  }).catch(function () { view.innerHTML = '<div class="empty"><b>读不到</b></div>'; });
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
  im.onload = function () { error.hidden = true; };
  lb.append(im,x,saveA,cap,prev,next,jump,error);
  lb.addEventListener('close',function () { lb.remove(); });
  x.onclick = function () { lb.close(); };
  lb.onclick = function (e) { if (e.target === lb) lb.close(); };

  /* 缩放 / 拖动：滚轮、双指捏合、双击、鼠标拖 */
  var lbZoom = 1, lbX = 0, lbY = 0, pinch0 = 0, zoom0 = 1;
  var drag = null, swipe = null;
  function apply() {
    im.style.transform = 'scale(' + lbZoom + ') translate(' +
      (lbX / lbZoom) + 'px,' + (lbY / lbZoom) + 'px)';
    im.style.cursor = lbZoom > 1 ? 'grab' : 'zoom-in';
  }
  function reset() { lbZoom = 1; lbX = 0; lbY = 0; apply(); }
  function show() {
    var photo = list[index];
    reset();
    error.hidden = true;
    im.src = photo.src;
    im.alt = photo.caption || '图片';
    saveA.href = photo.src;
    saveA.download = 'xiaoyuwan-' + Date.now();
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
  im.style.transition = 'transform .12s ease-out';
  im.ondblclick = function (e) {
    e.stopPropagation();
    if (lbZoom > 1) { reset(); } else { lbZoom = 2.5; apply(); }
  };
  lb.addEventListener('wheel', function (e) {
    e.preventDefault();
    lbZoom = Math.min(5, Math.max(1, lbZoom * (e.deltaY < 0 ? 1.12 : 0.89)));
    if (lbZoom === 1) { lbX = 0; lbY = 0; }
    apply();
  }, { passive: false });
  im.addEventListener('touchstart', function (e) {
    if (e.touches.length === 2) {
      swipe = null;
      drag = null;
      var dx = e.touches[0].clientX - e.touches[1].clientX;
      var dy = e.touches[0].clientY - e.touches[1].clientY;
      pinch0 = Math.sqrt(dx * dx + dy * dy);
      zoom0 = lbZoom;
    } else if (e.touches.length === 1 && lbZoom > 1) {
      drag = { x: e.touches[0].clientX, y: e.touches[0].clientY, bx: lbX, by: lbY };
    } else if (e.touches.length === 1) {
      swipe = {x:e.touches[0].clientX,y:e.touches[0].clientY};
    }
  }, { passive: true });
  im.addEventListener('touchmove', function (e) {
    if (e.touches.length === 2 && pinch0) {
      var dx = e.touches[0].clientX - e.touches[1].clientX;
      var dy = e.touches[0].clientY - e.touches[1].clientY;
      var d = Math.sqrt(dx * dx + dy * dy);
      lbZoom = Math.min(5, Math.max(1, zoom0 * d / pinch0));
      apply();
      e.preventDefault();
    } else if (drag) {
      lbX = drag.bx + (e.touches[0].clientX - drag.x);
      lbY = drag.by + (e.touches[0].clientY - drag.y);
      apply();
      e.preventDefault();
    }
  }, { passive: false });
  im.addEventListener('touchend', function (e) {
    var finger = e.changedTouches[0];
    if (swipe && finger && Math.abs(finger.clientX-swipe.x) > 45 && Math.abs(finger.clientY-swipe.y) < 55) {
      step(finger.clientX > swipe.x ? -1 : 1);
    }
    drag = swipe = null; pinch0 = 0;
  }, { passive: true });
  im.addEventListener('touchcancel',function () { drag = swipe = null; pinch0 = 0; });
  im.addEventListener('mousedown', function (e) {
    if (lbZoom <= 1) return;
    e.preventDefault();
    drag = { x: e.clientX, y: e.clientY, bx: lbX, by: lbY };
  });
  lb.addEventListener('mousemove', function (e) {
    if (!drag) return;
    lbX = drag.bx + (e.clientX - drag.x);
    lbY = drag.by + (e.clientY - drag.y);
    apply();
  });
  lb.addEventListener('mouseup', function () { drag = null; });

  document.body.appendChild(lb);
  show();
  lb.showModal();
}

/* ---------------- 衣柜 ---------------- */
var SLOTS = [
  { k: 'top', n: '上衣' }, { k: 'bottom', n: '下装' }, { k: 'dress', n: '连衣裙' },
  { k: 'hosiery', n: '丝袜' }, { k: 'panties', n: '内裤' }, { k: 'lingerie', n: '情趣' }
];

var OF_FIELDS = [
  ['top', '上衣'], ['bottom', '下装'], ['dress', '连衣裙'],
  ['outerwear', '外套'], ['hosiery', '袜子'], ['shoes', '鞋'],
  ['accessories', '配饰'], ['panties', '里面']
];

function wearOutfit(o, btn) {
  if (!o || !o.id) return;
  if (btn) { btn.disabled = true; btn.textContent = '换着…'; }
  fetch(API + '/api/wardrobe/wear', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ id: o.id })
  }).then(function (r) { return r.json(); }).then(function (d) {
    if (d && d.ok) {
      if (btn) btn.textContent = '已换上';
      toast('她换上了「' + (d.name || '') + '」');
      setTimeout(function () { go('wardrobe'); }, 900);
    } else {
      if (btn) { btn.disabled = false; btn.textContent = '让她穿这套'; }
      toast('换不了，再试一次');
    }
  }).catch(function () {
    if (btn) { btn.disabled = false; btn.textContent = '让她穿这套'; }
    toast('网络断了');
  });
}

function ofRows(o, cls) {
  var box = el('div', cls || 'ofd');
  OF_FIELDS.forEach(function (f) {
    var v = o[f[0]];
    if (!v) return;
    var r = el('div', 'r');
    r.innerHTML = '<span class="k">' + f[1] + '</span><span class="v">' + esc(v) + '</span>';
    box.appendChild(r);
  });
  var btn = el('button', 'wearbtn');
  btn.type = 'button';
  btn.textContent = '让她穿这套';
  btn.onclick = function (ev) {
    ev.stopPropagation();
    wearOutfit(o, btn);
  };
  box.appendChild(btn);
  return box;
}

/* ── 衣柜 / 搭配：新版 ── */
function fitLoad(cb) {
  Promise.all([get('items'), get('fit'), get('lock')]).then(function (r) {
    cb(null, {
      items: (r[0] && r[0].items) || {},
      fit: (r[1] && r[1].fit) || {},
      unlocked: !!(r[2] && r[2].unlocked)
    });
  }).catch(function (e) { cb(e); });
}

var FIT_SLOTS = [
  { k: 'top', n: '上衣' },
  { k: 'bottom', n: '下装' },
  { k: 'dress', n: '连衣裙' },
  { k: 'hosiery', n: '袜' },
  { k: 'panties', n: '内裤' },
  { k: 'lingerie', n: '情趣' },
  { k: 'him', n: '给你用' }
];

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
function renderWardrobe() {
  head('衣柜', '今天穿什么', true);
  setActions([]);
  loading();

  Promise.all([get('items'), get('fit'), get('lock'), get('wardrobe')])
    .then(function (r) {
      var items = (r[0] && r[0].items) || {};
      var fit = (r[1] && r[1].fit) || {};
      var unlocked = !!(r[2] && r[2].unlocked);
      var recent = ((r[3] && r[3].history) || []).slice(0, 6);

      var cur = {};
      ['top', 'bottom', 'dress', 'hosiery', 'panties', 'lingerie'].forEach(function (k) {
        cur[k] = fit[k] || '';
      });

      if (!cur.top && !cur.bottom && !cur.dress) {
        cur.top = (r[0].defaults || {}).top || '';
        cur.bottom = (r[0].defaults || {}).bottom || '';
      }

      var tab = (cur.dress ? 'dress' : 'top');
      view.innerHTML = '';

      /* ── 顶部 ── */
      var top = el('div', 'wtop');

      var nudeRow = el('label', 'nuderow');
      var nudeCk = document.createElement('input');
      nudeCk.type = 'checkbox';
      nudeRow.appendChild(nudeCk);
      nudeRow.appendChild(el('span', 'nr-t', '什么都不穿'));
      top.appendChild(nudeRow);

      var sum = el('div', 'wsum');
      top.appendChild(sum);

      var acts = el('div', 'wacts');
      var save = el('button', 'wearbtn');
      save.type = 'button';
      save.textContent = '就穿这套';
      acts.appendChild(save);
      top.appendChild(acts);

      if (recent.length) {
        var rw = el('div', 'wrecent');
        rw.appendChild(el('div', 'sect-h', '最近穿过'));
        var rr = el('div', 'chiprow');
        recent.forEach(function (h) {
          var b = el('button', 'chip');
          b.type = 'button';
          b.textContent = (h.name || h.outfit_id) + (h.day ? ' · ' + h.day.slice(5) : '');
          b.onclick = function () {
            fetch(API + '/api/wardrobe/wear', {
              method: 'POST', headers: { 'Content-Type': 'application/json' },
              body: JSON.stringify({ id: h.outfit_id })
            }).then(function (x) { return x.json(); }).then(function (d) {
              if (d && d.ok) { toast('她换回了「' + d.name + '」'); }
            });
          };
          rr.appendChild(b);
        });
        rw.appendChild(rr);
        top.appendChild(rw);
      }

      view.appendChild(top);

      /* ── 分类 tab ── */
      var tabs = el('div', 'fittabs');
      view.appendChild(tabs);
      var listBox = el('div', 'fitlist');
      view.appendChild(listBox);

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
        tabs.innerHTML = '';
        FIT_TABS.forEach(function (t) {
          var locked = t.lock && !unlocked;
          var b = el('button', 'ftab' + (tab === t.k ? ' on' : '') + (locked ? ' lock' : ''));
          b.type = 'button';
          b.textContent = t.n + (locked ? ' 🔒' : '');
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

        var list = items[tab] || [];
        var isL = (tab === 'lingerie');
        var isH = (tab === 'him');
        listBox.classList.toggle('lb-lingerie', isL);
        listBox.classList.toggle('lb-him', isH);
        var none = el('div', 'fitem fitem-none' + (!cur[tab] ? ' on' : ''));
        none.innerHTML = '<div class="fi-n">这一件不穿</div><div class="fi-d">空着，露出来</div>';
        none.onclick = function () {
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
                          '<div class="fi-d">' + esc((it.detail || '').slice(0, 46)) + '</div>';
          }
          c.onclick = function () {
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
          fetch(API + '/api/lock/check', {
            method: 'POST', headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ code: v })
          }).then(function (x) { return x.json(); }).then(function (d) {
            ok.disabled = false;
            if (d && d.ok) {
              unlocked = true;
              tab = 'lingerie';
              drawTabs(); drawList();
              toast(d.line || '开了');
            } else {
              line.textContent = (d && d.line) || '不对';
              inp.value = ''; inp.focus();
            }
          }).catch(function () { ok.disabled = false; });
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

      save.onclick = function () {
        save.disabled = true; save.textContent = '穿着…';
        fetch(API + '/api/fit', {
          method: 'POST', headers: { 'Content-Type': 'application/json' },
          body: JSON.stringify(cur)
        }).then(function (x) { return x.json(); }).then(function (d) {
          save.disabled = false;
          if (d && d.ok) {
            save.textContent = '穿好了';
            if (d.fit) { cur = d.fit; }
            drawSum(); drawList();
            toast(d.note || '她换上了');
          } else { save.textContent = '再试一次'; }
        }).catch(function () { save.disabled = false; save.textContent = '再试一次'; });
      };

      drawSum();
      drawTabs();
      drawList();
    })
    .catch(function () { view.innerHTML = '<div class="empty">拿不到数据</div>'; });
}

function openAvatarOnly() {
  var w = window.open(PHYSIO + '/avatar.html', 'fish_avatar',
    'width=520,height=760,menubar=no,toolbar=no,location=no,status=no');
  if (!w) toast('被拦了，允许弹窗再试');
}

/* ── 生命面板：只读仪表 + 曲线 ── */
/* ── 控制台：一页看全 ── */
function renderConsole() {
  head('控制台', '所有服务和她此刻', true);
  setActions([{ label: '刷新', on: function () { cache = {}; route(); } }]);
  loading();

  get('console').then(function (d) {
    view.innerHTML = '';
    var svc = d.services || [];

    // 服务健康
    var s1 = el('div', 'sect');
    var h1 = el('div', 'sect-h', '服务');
    s1.appendChild(h1);
    var row = el('div', 'csrow');
    svc.forEach(function (s) {
      var c = el('div', 'cscard' + (s.ok ? '' : ' down'));
      c.innerHTML =
        '<span class="csdot"></span>' +
        '<span class="csname">' + esc(s.label) + '</span>' +
        '<span class="csms">' + (s.ok ? s.ms + 'ms' : '停止') + '</span>';
      row.appendChild(c);
    });
    s1.appendChild(row);
    view.appendChild(s1);

    // 她此刻
    var house = d.house || {};
    var s2 = el('div', 'sect');
    s2.appendChild(el('div', 'sect-h', '她此刻'));
    var box = el('div', 'csnow');
    box.innerHTML =
      '<div class="cn-big">' + esc(house.activity || '—') + '</div>' +
      '<div class="cn-sub">' + esc(house.room || '') +
        (house.clock ? ' · ' + esc(house.clock) : '') + '</div>';
    s2.appendChild(box);
    view.appendChild(s2);

    // 生命条
    var life = d.life || [];
    if (life.length) {
      var s3 = el('div', 'sect');
      s3.appendChild(el('div', 'sect-h', '身体'));
      var lg = el('div', 'csbars');
      life.forEach(function (m) {
        var v = Math.max(0, Math.min(1, m.v || 0));
        var good = m.inv ? (1 - v) : v;
        var hue = Math.round(good * 120);
        var b = el('div', 'csbar');
        b.innerHTML =
          '<span class="cb-name">' + esc(m.name) + '</span>' +
          '<span class="cb-track"><i style="width:' + (v * 100) + '%;' +
            'background:hsl(' + hue + ',58%,64%)"></i></span>' +
          '<span class="cb-v">' + Math.round(v * 100) + '</span>';
        lg.appendChild(b);
      });
      s3.appendChild(lg);
      view.appendChild(s3);
    }

    // 数字
    var mem = d.memory || {}, mood = d.mood || {};
    var s4 = el('div', 'sect');
    s4.appendChild(el('div', 'sect-h', '底账'));
    var nums = el('div', 'csnums');
    var endo = mood.endo || {};
    nums.innerHTML =
      '<div class="cn-cell"><b>' + (mem.docs || 0) + '</b><span>记忆</span></div>' +
      '<div class="cn-cell"><b>' + (mem.links || 0) + '</b><span>关联</span></div>' +
      '<div class="cn-cell"><b>' + Math.round((endo.cortisol || 0) * 100) + '</b><span>压力</span></div>' +
      '<div class="cn-cell"><b>' + Math.round((endo.serotonin || 0) * 100) + '</b><span>血清素</span></div>' +
      '<div class="cn-cell"><b>' + Math.round((endo.oxytocin || 0) * 100) + '</b><span>催产素</span></div>' +
      '<div class="cn-cell"><b>' + (mood.scars || 0) + '</b><span>疤痕</span></div>';
    s4.appendChild(nums);
    view.appendChild(s4);

    // 动态
    var act = d.activity || [];
    if (act.length) {
      var s5 = el('div', 'sect');
      s5.appendChild(el('div', 'sect-h', '最近'));
      var list = el('div', 'csact');
      act.forEach(function (a) {
        var r = el('div', 'ca-row');
        r.innerHTML =
          '<span class="ca-when">' + esc(a.when) + '</span>' +
          '<span class="ca-tag ca-' + a.kind + '">' +
            (a.kind === 'memory' ? '记忆' : '情绪') + '</span>' +
          '<span class="ca-text">' + esc(a.text) + '</span>';
        list.appendChild(r);
      });
      s5.appendChild(list);
      view.appendChild(s5);
    }

    // 备份
    var s6 = el('div', 'sect');
    var h6 = el('div', 'sect-h', '备份');
    s6.appendChild(h6);
    var box6 = el('div', 'bkbox');
    box6.innerHTML = '<div class="bk-load">读备份列表…</div>';
    s6.appendChild(box6);
    view.appendChild(s6);

    fetch(API + 'backup/list').then(function (x) { return x.json(); }).then(function (b) {
      var items = (b && b.items) || [];
      box6.innerHTML = '';
      var bar = el('div', 'bkbar');
      var mk = el('button', 'chip on');
      mk.type = 'button'; mk.textContent = '现在打一包';
      mk.onclick = function () {
        mk.disabled = true; mk.textContent = '打包中…';
        fetch(API + 'backup/build', { method: 'POST' }).then(function (x) { return x.json(); })
          .then(function (d) {
            mk.disabled = false; mk.textContent = '现在打一包';
            if (d && d.ok) { toast('打好了 · ' + d.packed + ' MB'); cache = {}; route(); }
            else { toast('打包失败'); }
          }).catch(function () { mk.disabled = false; mk.textContent = '再试'; });
      };
      bar.appendChild(mk);
      box6.appendChild(bar);

      if (!items.length) {
        var e2 = el('div', 'bk-empty', '还没有备份');
        box6.appendChild(e2);
        return;
      }
      var lst = el('div', 'bklist');
      items.slice(0, 7).forEach(function (it) {
        var r = el('div', 'bkrow');
        r.innerHTML = '<span class="bk-name">' + esc(it.name.replace('lifekit-', '').replace('.tar.gz', '')) + '</span>' +
          '<span class="bk-when">' + esc(it.when) + '</span>' +
          '<span class="bk-size">' + it.size + 'MB</span>';
        var vf = el('button', 'bk-btn', '校');
        vf.type = 'button';
        vf.onclick = function () {
          vf.disabled = true; vf.textContent = '…';
          fetch(API + 'backup/verify?name=' + encodeURIComponent(it.name))
            .then(function (x) { return x.json(); }).then(function (d) {
              vf.disabled = false; vf.textContent = '校';
              if (d && d.ok) { toast('完整 · ' + d.checked + ' 个文件'); }
              else { toast('有问题 · ' + (d.bad_count || '?') + ' 个文件坏了'); }
            }).catch(function () { vf.disabled = false; vf.textContent = '校'; });
        };
        var dl = el('a', 'bk-btn', '下');
        dl.href = API + 'backup/download?name=' + encodeURIComponent(it.name);
        dl.setAttribute('download', it.name);
        r.appendChild(vf);
        r.appendChild(dl);
        lst.appendChild(r);
      });
      box6.appendChild(lst);
    }).catch(function () {
      box6.innerHTML = '<div class="bk-empty">读不到备份目录</div>';
    });
  }).catch(function () {
    view.innerHTML = '<div class="empty"><b>读不到</b>控制台还没起来。</div>';
  });
}


function renderLife() {
  head('生命', '她这几天', true);
  setActions([{ label: '刷新', on: function () { cache = {}; route(); } }]);
  loading();

  var hours = 24;
  Promise.all([get('life'), get('life/trend?h=' + hours)]).then(function (res) {
    var now = res[0] || {}, tr = res[1] || {};
    var metrics = now.metrics || [];
    var pts = tr.points || [];
    view.innerHTML = '';

    // 统计
    var st = now.stats || {};
    var bar = el('div', 'lifetop');
    bar.innerHTML =
      '<span>已记 ' + (st.samples || 0) + ' 次采样</span>' +
      '<span>跨度 ' + (st.days || 0) + ' 天</span>' +
      (now.now && now.now.asleep ? '<span class="lp-sleep">睡着了</span>' : '');
    view.appendChild(bar);

    // 仪表卡
    var grid = el('div', 'lifegrid');
    metrics.forEach(function (m) {
      var v = Math.max(0, Math.min(1, m.v || 0));
      // invert=true 表示越高越糟，颜色反过来
      var good = m.invert ? (1 - v) : v;
      var hue = Math.round(good * 120);          // 0 红 → 120 绿
      var c = el('div', 'lifecard');
      c.innerHTML =
        '<div class="lc-name">' + esc(m.name) + '</div>' +
        '<div class="lc-gauge">' +
          '<svg viewBox="0 0 100 56" preserveAspectRatio="none">' +
            '<path d="M6,50 A44,44 0 0,1 94,50" fill="none" stroke="#eef2f8" stroke-width="9" stroke-linecap="round"/>' +
            '<path d="M6,50 A44,44 0 0,1 94,50" fill="none" ' +
              'stroke="hsl(' + hue + ',62%,62%)" stroke-width="9" stroke-linecap="round" ' +
              'stroke-dasharray="' + (v * 138) + ' 999"/>' +
          '</svg>' +
          '<div class="lc-val">' + Math.round(v * 100) + '</div>' +
        '</div>' +
        '<div class="lc-lab">' + (m.invert ? (v > 0.7 ? '偏高' : v > 0.4 ? '有点' : '还行')
                                          : (v > 0.6 ? '不错' : v > 0.3 ? '一般' : '偏低')) + '</div>';
      grid.appendChild(c);
    });
    view.appendChild(grid);

    // 曲线
    var tw = el('div', 'lifetrend');
    var th = el('div', 'sect-h', '最近 ' + hours + ' 小时');
    tw.appendChild(th);
    if (pts.length < 2) {
      var tip = el('div', 'lp-empty');
      tip.textContent = '数据还不够，每 5 分钟采一次，过一会儿再来看。';
      tw.appendChild(tip);
    } else {
      var cv = document.createElement('canvas');
      cv.className = 'lp-canvas';
      tw.appendChild(cv);
      drawLifeChart(cv, pts, metrics);
      // 时间轴
      var axis = el('div', 'lp-axis');
      axis.innerHTML = '<span>' + pts[0].hm + '</span><span>' +
        pts[Math.floor(pts.length / 2)].hm + '</span><span>' +
        pts[pts.length - 1].hm + '</span>';
      tw.appendChild(axis);
    }
    view.appendChild(tw);

    // 图例
    var lg = el('div', 'lp-legend');
    metrics.forEach(function (m) {
      var s = el('span', 'lp-lg');
      s.innerHTML = '<i style="background:' + m.color + '"></i>' + esc(m.name);
      lg.appendChild(s);
    });
    tw.appendChild(lg);
  }).catch(function () {
    view.innerHTML = '<div class="empty"><b>读不到</b>生命面板还没起来。</div>';
  });
}

function drawLifeChart(cv, pts, metrics) {
  var dpr = window.devicePixelRatio || 1;
  var W = cv.clientWidth || 600, H = 220;
  cv.width = W * dpr; cv.height = H * dpr;
  cv.style.height = H + 'px';
  var ctx = cv.getContext('2d');
  ctx.scale(dpr, dpr);
  ctx.clearRect(0, 0, W, H);

  var pad = 8;
  var n = pts.length;

  // 网格
  ctx.strokeStyle = '#f0f4fa';
  ctx.lineWidth = 1;
  for (var g = 0; g <= 4; g++) {
    var y = pad + (H - pad * 2) * g / 4;
    ctx.beginPath(); ctx.moveTo(0, y); ctx.lineTo(W, y); ctx.stroke();
  }

  // 睡着的时段打底
  ctx.fillStyle = 'rgba(140,160,220,.08)';
  for (var i = 0; i < n; i++) {
    if (pts[i].asleep > 0.5) {
      var x0 = (i / Math.max(1, n - 1)) * W;
      ctx.fillRect(x0, 0, Math.max(2, W / n), H);
    }
  }

  metrics.forEach(function (m) {
    ctx.strokeStyle = m.color;
    ctx.lineWidth = 1.6;
    ctx.globalAlpha = 0.9;
    ctx.beginPath();
    for (var i = 0; i < n; i++) {
      var v = Math.max(0, Math.min(1, pts[i][m.k] || 0));
      var x = (i / Math.max(1, n - 1)) * (W - pad * 2) + pad;
      var y = H - pad - v * (H - pad * 2);
      if (i === 0) ctx.moveTo(x, y); else ctx.lineTo(x, y);
    }
    ctx.stroke();
  });
  ctx.globalAlpha = 1;
}


function renderPhysio() {
  head('生理面板', '', true);
  setActions([]);
  view.innerHTML = '';
  var frame = el('iframe', 'physio-page');
  frame.title = '生理面板';
  frame.src = 'stage-assets/studio.html';
  frame.allow = 'fullscreen';
  view.appendChild(frame);
}
window.addEventListener('message',function (event) {
  var panel = view.querySelector('.physio-page');
  if (!panel || event.source !== panel.contentWindow || event.origin !== location.origin) return;
  if (event.data?.type === 'chaoxi-physio-state') setChatPhysio(event.data.state);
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
  var backToChat = el('button','abtn','回到聊天');
  backToChat.onclick = function () { location.hash = '#/chat'; };
  var frame = el('iframe','house-frame');
  frame.title = '小鱼丸的家';
  var directory = 'house/official/static/';
  frame.src = directory+'three.html';
  var view3d = el('button','abtn','3D');
  var view2d = el('button','abtn','2D');
  view3d.onclick = function () { frame.src = directory+'three.html'; };
  view2d.onclick = function () { frame.src = directory+'index.html'; };
  var source = el('a','abtn','来源');
  source.href = 'house/source.html';
  source.target = '_blank';
  actions.replaceChildren(view3d,view2d,source,backToChat);
  view.replaceChildren(frame);
}
window.addEventListener('message',function (event) {
  var frame = view.querySelector('.house-frame');
  if (!frame || event.source !== frame.contentWindow || event.origin !== location.origin ||
      event.data?.type !== 'chaoxi-house-ready') return;
  var place = window.__chatPlace || '';
  var physio;
  function show() {
    if (frame.isConnected) frame.contentWindow.postMessage({type:'chaoxi-house-place',place:place,physio:physio},location.origin);
  }
  show();
  fetch(API+'chat/boot?n=1',{cache:'no-store',signal:AbortSignal.timeout(4000)})
    .then(function (r) { return r.ok ? r.json() : null; })
    .then(function (data) { if (typeof data?.place === 'string') { place=data.place; show(); } })
    .catch(function () {});
  fetch('physio/api/state',{cache:'no-store',signal:AbortSignal.timeout(4000)})
    .then(function (r) { return r.ok ? r.json() : null; })
    .then(function (state) { if(state?.version===1 && state.needs){physio=state;show();} })
    .catch(function () {});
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
        .then(function (r) { return r.json(); })
        .then(function (d) {
          if (d && d.ok) { route(); }
          else if (btn) { btn.disabled = false; btn.textContent = '让她发一条'; }
        })
        .catch(function () { if (btn) { btn.disabled = false; btn.textContent = '让她发一条'; } });
    }
  }]);
  loading();
  get('qzone').then(function (d) {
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
  }).catch(function () { view.innerHTML = '<div class="empty"><b>读不到</b></div>'; });
}

/* ---------------- 记忆星图 ---------------- */
var stopSea = null;
function renderSea() {
  head('看海','',true);
  var returnButton = el('button','abtn','回到聊天');
  returnButton.onclick = function () { location.hash = '#/chat'; };
  actions.replaceChildren(returnButton);

  var scene = el('section','sea-scene');
  scene.setAttribute('aria-label','黄昏海景');
  var poster = el('img','sea-poster');
  poster.src = 'blue-hour-sea.webp';
  poster.alt = '黄昏的海面，远处的晚霞映在水上';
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
  var slider = el('input');
  slider.type = 'range';
  slider.min = '0';
  slider.max = '100';
  slider.value = '35';
  volume.appendChild(slider);
  var fullscreen = el('button','sea-button','全屏');
  fullscreen.dataset.seaFullscreen = '';
  fullscreen.hidden = true;
  var status = el('p','sea-status');
  status.setAttribute('role','status');
  controls.append(ripple,wind,motion,sound,volume,fullscreen);
  scene.append(poster,canvas,hint,status,controls);
  view.replaceChildren(scene);
  import('./sea.mjs').then(function (module) {
    if (!scene.isConnected) return;
    stopSea = module.mountSea(scene);
    sound.disabled = false;
  }).catch(function () { if (scene.isConnected) status.textContent = '静态海景'; });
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
    wrap.appendChild(nebula);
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
    var guidance = el('p','star-guidance', pts.length ? '拖动旋转 · 滚轮或双指缩放' : '暂无记忆 · 可以拖动探索星空');
    wrap.appendChild(guidance);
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
    controls.innerHTML = '<button type="button" data-motion aria-pressed="false">暂停星流</button>' +
      '<button type="button" data-zoom-out aria-label="缩小">−</button>' +
      '<button type="button" data-reset>复位</button><button type="button" data-zoom-in aria-label="放大">+</button>';
    wrap.appendChild(controls);
    view.appendChild(wrap);
    var focusStar = StarMap(cv, pts, detail, edges);
    var finderButton = el('button','star-find-toggle','找星点');
    finderButton.setAttribute('aria-expanded','false');
    finderButton.setAttribute('aria-controls','starFinder');
    var finder = el('form','star-finder');
    finder.id = 'starFinder';
    finder.hidden = true;
    var input = el('input');
    input.type = 'search';
    input.placeholder = '搜索标题或正文';
    input.setAttribute('aria-label','搜索星点');
    var results = el('div','star-finder-results');
    var status = el('p','star-finder-status');
    status.setAttribute('role','status');
    var types = Object.fromEntries(groups.map(function (group) { return [group[0],group[1]]; }));
    var index = pts.slice().sort(function (a,b) { return b.t-a.t || b.weight-a.weight; })
      .map(function (entry) {
        return {entry, title:String(entry.title).toLowerCase(),
          searchable:[entry.title,entry.text,entry.day,types[entry.kind]].join(' ').toLowerCase()};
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
        query ? matches.length+' 个结果'+(matches.length > 24 ? ' · 显示前 24 个' : '') : '最近的星点';
      matches.slice(0,24).forEach(function (item) {
        var entry = item.entry;
        var result = el('button','star-finder-result');
        result.type = 'button';
        result.dataset.starKind = entry.kind;
        result.append(el('strong','',entry.title),el('span','',[types[entry.kind],entry.day].filter(Boolean).join(' · ')));
        result.onclick = function () {
          closeFinder(cv);
          focusStar(entry);
        };
        results.appendChild(result);
      });
    }
    finderButton.onclick = function () {
      if (!finder.hidden) return closeFinder(finderButton);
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
  try { if (chatAudio) chatAudio.pause(); } catch (e) {}
  Array.prototype.forEach.call(document.querySelectorAll('.cspeak.playing'),
    function (n) {
      n.classList.remove('playing');
      var ic = n.querySelector('.sp-ico');
      if (ic) ic.textContent = '▶';
    });
}
function chatSpeak(txt, btn) {
  txt = String(txt || '').trim();
  if (!txt) return;
  chatSpeakStop();
  try {
    var u = API + 'chat/tts?t=' + encodeURIComponent(txt.slice(0, 220));
    if (chatVoice) u += '&v=' + encodeURIComponent(chatVoice);
    if (chatRate) u += '&r=' + encodeURIComponent(chatRate);
    chatAudio = new Audio(u);
    if (btn) {
      btn.classList.add('playing');
      var ic = btn.querySelector('.sp-ico');
      if (ic) ic.textContent = '❚❚';
      var pr0 = btn.querySelector('.sp-prog');
      chatAudio.ontimeupdate = function () {
        try {
          var d = chatAudio.duration || 0;
          if (pr0 && d > 0) pr0.style.width = (chatAudio.currentTime / d * 100) + '%';
        } catch (e) {}
      };
      chatAudio.onended = function () {
        btn.classList.remove('playing');
        if (ic) ic.textContent = '▶';
        if (pr0) pr0.style.width = '0%';
      };
    }
    var pr = chatAudio.play();
    if (pr && pr.catch) pr.catch(function () { chatSpeakStop(); });
  } catch (e) {}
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
      if (d.cfg.tts_voice) chatVoice = d.cfg.tts_voice;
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

var chatLastWho = '', chatLastTs = 0;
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
var stageLastMotion = -Infinity;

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
  controls.append(dance,manual);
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
    f.src = 'live2d-stage.html';
    startupTimer = setTimeout(function () { receive({type:'chaoxi-unavailable'}); },12000);
  };
  function receive(data) {
    if (data?.type === 'chaoxi-ready') {
      clearTimeout(startupTimer);
      retry.hidden = true;
      stageReady = true;
      box.classList.add('ok');
      poster.remove();
      syncStage();
      if (chatPhysio) sendStageCommand({kind:'physio',state:chatPhysio});
    } else if (data?.type === 'chaoxi-catalog') {
      stageCatalog = data;
      dance.disabled = manual.disabled = false;
    } else if (data?.type === 'chaoxi-action-result') {
      actionFeedback.textContent = data.label;
      actionFeedback.hidden = false;
      clearTimeout(actionFeedbackTimer);
      actionFeedbackTimer = setTimeout(function () { actionFeedback.hidden = true; },1800);
    } else if (data?.type === 'chaoxi-action-error') {
      toast(data.message,'bad');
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
  if (!stageCatalog) return;
  var panel = el('dialog','stage-picker');
  var header = el('header','stage-picker-head');
  var title = el('h2','',danceOnly ? '选择舞蹈' : '动作与表情');
  var close = el('button','abtn','关闭');
  close.type = 'button';
  close.onclick = function () { panel.close(); };
  header.append(title,close);
  panel.appendChild(header);
  var body = el('div','stage-picker-body');
  panel.appendChild(body);
  function section(label, choices) {
    if (!choices.length) return;
    body.appendChild(el('h3','',label));
    var row = el('div','stage-picker-grid');
    choices.forEach(function ([name,command]) {
      var button = el('button','abtn',name);
      button.type = 'button';
      button.onclick = function () { sendStageCommand(command); panel.close(); };
      row.appendChild(button);
    });
    body.appendChild(row);
  }
  section('舞蹈',stageCatalog.dances.map(function ([key,name]) { return [name,{kind:'dance',style:key}]; }));
  if (!danceOnly) {
    var groups = {Emotion:'情绪动作',Talk:'说话动作',Hand:'手势',Outfit:'换装动作',Custom:'其他动作',Idle:'待机',Tap:'摸头预览'};
    section('表情',stageCatalog.expressions.map(function (item) {
      return [item.name,{kind:'manual',name:item.name}];
    }));
    Object.keys(groups).forEach(function(group) {
      var items = stageCatalog.motions[group] || [];
      section(groups[group],items.map(function(item) {
        return [item.name,{kind:'manual',group:group,index:item.index}];
      }));
    });
    section('复位',[['回到待机',{kind:'manual',command:'stop'}]]);
  }
  panel.addEventListener('close',function () { panel.remove(); },{once:true});
  document.body.appendChild(panel);
  panel.showModal();
}

function stageFace(face) {
  if (!face || !stageReady || !stageFrame || !(face.group || face.expr) ||
      performance.now() - stageLastMotion < 7000) return;
  stageLastMotion = performance.now();
  stageFrame.contentWindow.postMessage({
    type:'chaoxi', kind:'reaction', group:face.group, index:face.index || 0, name:face.expr
  },location.origin);
}

function chatGroupFirst(m) {
  var ts = m.ts || 0;
  var same = (m.who === chatLastWho) && (Math.abs(ts - chatLastTs) < 180);
  chatLastWho = m.who; chatLastTs = ts;
  return !same;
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

function chatMessageEl(m, savedReactions) {
  var _first = chatGroupFirst(m);
  var row = el('div', 'crow ' + (m.who === 'me' ? 'me' : 'her') +
    (_first ? '' : ' cont') + (chatAnimReady ? ' new' : ''));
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
  chatRows.set(m,row);
  var av = el('div','cav' + (m.who === 'me' ? '' : ' her has-img'),m.who === 'me' ? '我' : '');
  if (m.who !== 'me') {
    av.style.backgroundImage = 'url(her-temp.webp)';
    av.setAttribute('aria-label','小鱼丸');
  }
  var col = el('div', 'ccol');
  var parts = m.parts || (m.text ? [{ t: 'text', v: m.text }] : []);
  parts.forEach(function (p) {
    if (p.t === 'img') {
      var im = document.createElement('img');
      im.className = 'sticker';
      im.loading = 'lazy';
      im.decoding = 'async';
      var full = p.local || (API + 'chat/img?id=' + encodeURIComponent(p.id) + '&w=1400');
      im.src = p.local || (API + 'chat/img?id=' + encodeURIComponent(p.id) + '&w=520');
      im.dataset.full = full;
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
        var sp = el('button', 'cspeak');
        sp.innerHTML = '<span class="sp-ico">▶</span>' +
          '<span class="sp-bars"><i></i><i></i><i></i><i></i></span>' +
          '<span class="sp-prog"></span>';
        sp.title = '听她念';
        sp.onclick = function () {
          if (sp.classList.contains('playing')) { chatSpeakStop(); return; }
          chatSpeak(p.v, sp);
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
  var t = el('button', 'ctm', chatHm(m.ts));
  t.appendChild(el('span','message-options-dot','···'));
  t.title = '消息选项';
  t.setAttribute('aria-label',chatHm(m.ts)+' 消息选项');
  t.onclick = function (ev) { chatMenu(ev,m,chatMessageSummary(m)); };
  col.appendChild(t);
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
    var portrait = el('img');
    portrait.src = 'her-temp.webp';
    portrait.alt = '';
    intro.append(portrait,el('strong','','和小鱼丸聊聊'),el('span','','发条消息，开始你们的对话。'));
    updated.appendChild(intro);
  }
  var lastDay = '';
  var lineDrawn = false;
  chatLastWho = ''; chatLastTs = 0;
  chatAnimReady = 0;
  var savedReactions = chatReacts();
  chatItems.forEach(function (m) {
    var d = chatDay(m.ts);
    if (d !== lastDay) {
      lastDay = d;
      updated.appendChild(el('div', 'cday', chatDayName(m.ts)));
    }
    if (m.unread && !lineDrawn) {
      lineDrawn = true;
      updated.appendChild(el('div', 'cunread', '以下是新消息'));
    }
    updated.appendChild(chatMessageEl(m,savedReactions));
  });
  if (pendingSticker?.preview) updated.appendChild(pendingSticker.preview);
  if (chatStreamRow) updated.appendChild(chatStreamRow);
  box.replaceChildren(updated);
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

function chatPush(m) {
  chatChange++;
  chatItems.push(m);
  if (chatItems.length > 400) chatItems = chatItems.slice(-300);
  chatCacheSave();
  var box = chatBox();
  if (!box) return;
  box.querySelector('.msg.sys')?.remove();
  var prev = chatItems[chatItems.length - 2];
  if (prev && chatDay(prev.ts) !== chatDay(m.ts)) {
    box.appendChild(el('div', 'cday', chatDayName(m.ts)));
  }
  box.appendChild(chatMessageEl(m));
  chatMaybeScroll();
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
function chatStreamOnce(body, onDelta, onImage) {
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

function chatSend(text, retryOf, media, composerDraft) {
  text = String(text || '').trim();
  media = media || [];
  if (!text && !media.length) return;
  if (chatSeq || chatUploading || (pendingSticker && !pendingSticker.submitted)) return;
  var ta = document.getElementById('cin');
  var body = {text:text};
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
  var liveImages = [];
  function onImage(p) {
    if (!p || !p.id) return;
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
    if (!live) return;
    var body2 = live._body;
    if (body2) {
      if (body2.querySelector && body2.querySelector('.typing')) body2.innerHTML = '';
      body2.textContent = liveTxt;
    }
    chatMaybeScroll();
  }
  function onDelta(piece) {
    if (!live) return;
    liveTxt += piece;
    if (!liveDirty) {
      liveDirty = true;
      requestAnimationFrame(liveFlush);
    }
  }
  var reqBody = body;
  chatHeadTyping(true);
  chatStreamOnce(reqBody, onDelta, onImage).then(function (d) {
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
    return { ok: false, error: err.message || '连接中断，请稍后再试' };
  }).finally(function () {
    finishLive();
  }).then(function (d) {
    chatHeadTyping(false);
    try { stageFace(d && d.face); } catch (e) {}
    if (seq !== chatSeq) return;
    chatSeq = 0;
    chatTyping(false);
    chatSetBusy(false);
    if (d && d.ok) {
      var hparts = (d.parts && d.parts.length) ? d.parts : [{ t: 'text', v: d.reply || '…' }];
      chatPush({who:'her',ts:Date.now()/1000,parts:hparts,partial:!!d.partial});
      if (d.partial) {
        toast('回复中途断开，已保留收到的内容');
        chatSyncHistory().catch(function () {});
      } else {
        chatNotify(d.reply || (hparts.length ? '[图片]' : ''));
        if (chatAuto) chatSpeak(d.reply || '');
        chatStatus();
      }
    } else {
      chatPush({ who: 'her', ts: Date.now() / 1000, failed: 1, resendDraft: true,
                 source: body.text || '(图)', media: media,
                 parts: [{ t: 'text', v: '（没接上她：' + ((d && d.error) || '未知') + '）' }] });
    }
  }).catch(function (e) {
    if (seq !== chatSeq) return;
    chatSeq = 0;
    chatTyping(false);
    chatSetBusy(false);
    chatPush({ who: 'her', ts: Date.now() / 1000, failed: 1, resendDraft: true,
               source: body.text || '(图)', media: media,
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
  chatSend(src === '(图)' ? '' : src, true, m.media || []);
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
  try {
    var response = await fetch(API + 'chat/sticker', {
      method:'POST',
      headers:{'Content-Type':'application/json'},
      body:JSON.stringify({name:name})
    });
    var data = await response.json();
    if (!response.ok || !data.ok) throw new Error(data.error || '表情包没有发出去');
    pendingSticker.submitted = true;
    chatStkTouch(name);
    stageFace(data.face);
    await chatSyncHistory().catch(function () { toast('表情已提交，正在等待聊天记录同步'); });
    chatStatus();
  } catch (error) {
    preview.remove();
    pendingSticker = null;
    toast(error.message || '表情包没有发出去','bad');
  } finally {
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

var chatPhysio = null, chatLife = null, chatStatusPending = false, chatPhysioGeneration = 0;
function setChatPhysio(state) {
  if (state?.version !== 1 || !state.needs || !state.cycle || !Number.isFinite(state.energy)) return;
  chatPhysioGeneration++;
  chatPhysio = {
    needs:state.needs, cycle:state.cycle, energy:state.energy, motion:state.motion,
    valence:state.affect?.valence, asleep:!!state.physiology?.asleep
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
  if (window.__chatPlace) bits.push('在'+window.__chatPlace);
  var detail = bits.join(' · ');
  if (chatSeq) sub.dataset.orig = detail;
  else if (sub.textContent !== detail) sub.textContent = detail;
}
function chatStatus() {
  var viewAtRequest = chatBox();
  paintChatStatus();
  if (!viewAtRequest || chatStatusPending) return;
  chatStatusPending = true;
  var generation = chatPhysioGeneration;
  fetch('physio/api/state',{cache:'no-store',signal:AbortSignal.timeout(4200)})
    .then(function (r) { return r.ok ? r.json() : null; })
    .then(function (state) {
      if (state?.version !== 1 || !state.needs) throw Error();
      if (generation === chatPhysioGeneration) setChatPhysio(state);
    }).catch(function () {
      if (generation !== chatPhysioGeneration) return;
      chatPhysio = null;
      return fetch(API+'life',{cache:'no-store',signal:AbortSignal.timeout(5000)})
        .then(function (r) { return r.json(); }).then(function (data) {
          if (data?.now) chatLife=data.now;
          paintChatStatus();
        }).catch(function () {});
    }).finally(function () { chatStatusPending = false; });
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
function chatNotify(txt) {
  try {
    if (!document.hidden) return;
    chatUnread++;
    chatTitle(chatUnread);
    if (!window.Notification || Notification.permission !== 'granted') return;
    var n = new Notification('小鱼丸', { body: String(txt || '').slice(0, 90), silent: false });
    n.onclick = function () {
      try { window.focus(); } catch (e) {}
      try { location.hash = '#/chat'; } catch (e) {}
      try { n.close(); } catch (e) {}
    };
  } catch (e) {}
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
var chatVoice = '';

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
  car.className = 'ccard' + (on ? ' open' : '');
}

var QUICK = ['抱抱', '在干嘛', '晚安', '我回来了', '想你了', '吃了吗'];

function chatQuickBar() {
  var bar = el('div', 'cquick');
  QUICK.forEach(function (t) {
    var b = el('button', 'cq', t);
    b.title = '填入输入框';
    b.onclick = function () { chatInsert(t); };
    bar.appendChild(b);
  });
  return bar;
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
                if (row?.isConnected) row.replaceWith(chatMessageEl(existing));
              } else if (row) row.dataset.messageId = x.id;
            }
            else {
              chatPush({ id: x.id, who: who, ts: x.ts, parts: x.parts });
              if (x === newest && who === 'her') hasNewReply = true;
            }
          });
          if (hasNewReply && chatLastId > 0) {
            stageFaceJS((newest.parts || []).filter(function (p) { return p.t === 'text'; })
              .map(function (p) { return p.v; }).join(''));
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

/* 轮询到的她的新消息（主动发的、别的设备发的）也让舞台动一下 */
var STAGE_WORDS = [
  [['哈哈', '笑', '开心', '喜欢', '可爱', '厉害'], 'Emotion', 0, '\u8138\u7ea2'],
  [['哼', '生气', '讨厌', '烦'], 'Emotion', 2, '\u5c51\u5c51\u773c'],
  [['害羞', '脸红', '别说了'], 'Emotion', 1, '\u8138\u7ea2'],
  [['真的', '什么', '不会吧', '啊？'], 'Emotion', 4, 'neutral'],
  [['哭', '难过', '委屈'], 'Talk', 0, '\u6d41\u6cea'],
  [['抱', '亲', '想你'], 'Emotion', 1, '\u7231\u5fc3\u773c'],
  [['跳', '舞', '律动'], 'Dance', 1, '\u7231\u5fc3\u773c']
];

function stageFaceJS(text) {
  if (!text) return;
  var i;
  for (i = 0; i < STAGE_WORDS.length; i++) {
    var w = STAGE_WORDS[i];
    for (var j = 0; j < w[0].length; j++) {
      if (text.indexOf(w[0][j]) >= 0) {
        stageFace({ group: w[1], index: w[2], expr: w[3] });
        return;
      }
    }
  }

}

function startGlobalPoll() {
  setInterval(function () {
    try {
      if (document.hidden) return;
      var onChat = !location.hash || location.hash === '#/' || location.hash.indexOf('#/chat') === 0;
      if (onChat) return;
      fetch(API + 'chat/history?n=2', { cache: 'no-store' })
        .then(function (r) { return r.json(); })
        .then(function (d) {
          var items = (d && d.items) || [];
          if (!items.length) return;
          var last = items[items.length - 1];
          if (!last || !last.id) return;
          if (last.id > chatLastId) {
            var fresh = last.who === 'her' && chatLastId > 0;
            chatLastId = last.id;
            try { localStorage.setItem('fb:lastid', String(chatLastId)); } catch (e) {}
            if (fresh) chatBadge(true);
          }

        }).catch(function () {});
    } catch (e) {}
  }, 45000);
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
  var top = el('div', 'cctop');
  var txt = el('span', 'cctxt', '她今天…');
  var arrow = el('span', 'ccarrow', '⌄');
  top.appendChild(txt);
  top.appendChild(arrow);
  top.onclick = chatCardExpand;
  var body = el('div', 'ccbody');
  body.id = 'ccbody';
  var dayEl = el('div', 'ccday', '');
  dayEl.id = 'ccday';
  body.appendChild(dayEl);
  var statEl = el('div', 'ccstat', '');
  statEl.id = 'ccstat';
  body.appendChild(statEl);
  chatFillStats();
  fetch(API + 'chat/day', { cache: 'no-store' })
    .then(function (r) { return r.json(); })
    .then(function (d) {
      if (d && d.ok && d.day) dayEl.textContent = '今天：' + d.day;
      if (d && d.place) { window.__chatPlace = d.place; chatStatus(); }
    }).catch(function () {});
  car.appendChild(top);
  car.appendChild(body);
  wrap.insertBefore(car, wrap.firstChild);

  var bits = [];
  get('wardrobe').then(function (w) {
    var cur = (w && w.current) || {};
    if (cur.name) bits.push(cur.name);
    if (cur.monologue) car.dataset.mono = cur.monologue;
    paint();
  }).catch(function () {});

  var lifeBits = {};
  get('life').then(function (d) {
    var n = (d && d.now) || {};
    lifeBits = n;
    if (n.asleep) bits.push('睡着');
    else {
      bits.push('精力 ' + Math.round((n.energy || 0) * 100) + '%');
      var v = n.valence == null ? 0.5 : n.valence;
      bits.push(v > 0.62 ? '心情不错' : v < 0.36 ? '心情不好' : '心情一般');
    }
    var grid = el('div', 'ccgrid');
    ((d && d.metrics) || []).forEach(function (m) {
      var cell = el('div', 'cccell');
      cell.appendChild(el('span', 'cck', m.name));
      cell.appendChild(el('span', 'ccv', Math.round((m.v || 0) * 100) + '%'));
      grid.appendChild(cell);
    });
    body.innerHTML = '';
    body.appendChild(dayEl);
    body.appendChild(statEl);
    if (car.dataset.mono) body.appendChild(el('div', 'ccmono', car.dataset.mono));
    body.appendChild(grid);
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
    if (window.Notification) {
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
    paint();
  }).catch(function () {});

  function paint() {
    if (bits.length) txt.textContent = bits.join(' · ');
  }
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
  var library = el('button','abtn','资料');
  library.setAttribute('aria-label','聊天资料和收藏');
  library.onclick = chatOpenLibrary;
  actions.appendChild(library);
  var mobileStage = el('button','abtn mobile-stage','Live2D');
  mobileStage.setAttribute('aria-pressed',String(document.body.classList.contains('show-stage')));
  mobileStage.onclick = function () {
    var open = document.body.classList.toggle('show-stage');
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
  var attBtn = el('button', 'cemo', '📎');
  attBtn.id = 'catt';
  attBtn.title = '发图';
  attBtn.onclick = chatAttach;
  var emoBtn = el('button', 'cemo', '☺');
  emoBtn.title = '表情';
  emoBtn.setAttribute('aria-label', '表情和表情包');
  emoBtn.onclick = chatToggleEmoji;
  var ta = document.createElement('textarea');
  ta.id = 'cin';
  ta.rows = 1;
  ta.placeholder = '跟她说点什么…';
  ta.setAttribute('aria-label','消息输入');
  var taAutoGrow = function () {
    ta.style.height = 'auto';
    ta.style.height = Math.min(120, ta.scrollHeight) + 'px';
  };
  ta.setAttribute('enterkeyhint', 'send');
  try { ta.value = localStorage.getItem('fb:draft') || ''; } catch (e) {}
  ta.oninput = function () {
    taAutoGrow();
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
  bar.appendChild(btn);
  var pin = el('section','chat-pin');
  pin.id = 'chatPin';
  pin.hidden = true;
  wrap.appendChild(pin);
  wrap.appendChild(box);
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
  wrap.appendChild(chatQuickBar());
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
  var _cached = chatLocalCache.load();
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
      if (d.cfg && d.cfg.tts_voice) { chatVoice = d.cfg.tts_voice; }
      if (d.cfg && d.cfg.tts_rate) { chatRate = d.cfg.tts_rate; }
      chatCacheSave();
      chatRenderAll();
      if (_want) void chatJumpTo(_want,box);
    }).catch(function () {
      if (chatBox() !== box) return;
      chatSkeleton(false);
      setNet('cache');
      if (_want) void chatJumpTo(_want,box);
    });
}

/* ---------------- 关于 ---------------- */
var APP_VERSION = '2.5.8';

function renderAbout() {
  head('关于', '潮汐 · 小鱼丸', true);
  setActions([]);
  var log = el('div', 'about-log');
  log.innerHTML = '<div class="al-h">最近改了什么</div>' +
    '<ul>' +
    '<li>界面整套换成深色 IM 风格，气泡 / 头像 / 输入栏 / 顶栏重做</li>' +
    '<li>图片可先预览、移除，再统一发送</li>' +
    '<li>断线后同步聊天记录，失败消息可以手动重试</li>' +
    '<li>接口提速：overview 72→3 ms，console 144→2 ms，衣柜 62→2 ms</li>' +
    '<li>消息分组、右键菜单、三点打字动画、✓ 已发送</li>' +
    '<li>切后台停轮询、长列表离屏不排版、图片原图落盘</li>' +
    '<li>画册改 360 宽缩略图（最大单张 4.4 MB → 31 KB），分批加载</li>' +
    '<li>时间线瘦身 176 KB → 89 KB，日期吸顶</li>' +
    '<li>记忆星图支持三维旋转、缩放和星点详情</li>' +
    '<li>左边这块是她的 Live2D：会呼吸、会眨眼，你说话她跟着动</li>' +
    '<li>动作由她自己挑：开心、害羞、生气、摸头、跳舞，7 秒内不重复乱动</li>' +
    '<li>表情包面板：420 张，分页加载 + 最近用过</li>' +
    '<li>说说改成她自己在软件里写，不再依赖 QQ 空间</li>' +
    '<li>图片消息右键可保存原图；「反正」这类词在代码层就被拦掉</li>' +
    '</ul>';
  view.appendChild(log);
  var rows = [
    ['聊天', '不经过 QQ，直连她的脑子（AstrBot webchat 通道）。人设、衣柜、情绪层、记忆全部生效。她的话是一个字一个字蹦出来的，不用等整段。'],
    ['表情包 / 图片', '她发的图和表情包会直接显示；点一下能放大、双指或滚轮缩放、放大后拖动。'],
    ['发图给她', '📎 选图、Ctrl+V 粘贴截图、把图片拖进窗口，三种都行，支持多选；发前自动压到 1280px。'],
    ['语音', '每条她的消息下面 ▶ 可以听她念，有声波进度条；标题栏「朗读 开」自动念新消息。状态卡里能换嗓子（小忆 / 晓晓 / 晓萱）。'],
    ['场景', '她按时间表知道自己此刻在哪：早八在教室就回得短、偷偷的；中午会犯困；23 点后短句、会催你睡。刚下课、到食堂这种切换，她还会主动接一句。'],
    ['引用', '双击任意一条消息 → 输入框上方出现引用条 → 发送时带着原文。'],
    ['重说', '标题栏「重说」＝ 让她把最后一句换个说法。'],
    ['找话', '全文搜索聊过的内容，命中处高亮；同一页能导出全部记录（Markdown，带图片链接）。'],
    ['轻回应', '每条她的消息下面 ♡ 点一下变 ❤。'],
    ['她主动说话', '静默一段时间后她会自己开口；状态卡里「主动 开/关」「频繁 少/中/多」可调。'],
    ['状态卡', '顶部一条：今天穿的那套、精力、心情、此刻在哪，点开看今天日程、今日聊了多少句、九项生理数据。'],
    ['字号', '状态卡里「字号」三档。'],
    ['多设备', '聊天记录存在服务器，手机、电脑、网页看到的是同一段对话；15 秒自动同步。'],
    ['快捷键', 'Enter 发送 / Shift+Enter 换行 / 双击引用 / 点时间戳删这条 / 左缘右滑返回。']
  ];
  view.innerHTML = '';
  var ver = el('div', 'about-ver');
  ver.innerHTML = '<b>潮汐 ' + APP_VERSION + '</b>' +
    '<span>2026-12-08 · 界面与性能大版本</span>';
  view.appendChild(ver);
  var wrap = el('div', 'about');
  var head1 = el('div', 'ab-h', '她能做什么');
  wrap.appendChild(head1);
  rows.forEach(function (r) {
    var box = el('div', 'ab-row');
    box.appendChild(el('div', 'ab-k', r[0]));
    box.appendChild(el('div', 'ab-v', r[1]));
    wrap.appendChild(box);
  });
  var foot = el('div', 'ab-foot');
  foot.textContent = '潮汐 · 私有部署 · 数据只存在你自己的服务器上';
  wrap.appendChild(foot);
  view.appendChild(wrap);
}

function route() {
  var h = location.hash.replace(/^#\/?/, '');
  var seg = h.split('/').filter(Boolean);
  var k = seg[0] || '';
  markNav(k === '' ? 'chat' : k);
  document.body.classList.remove('mode-full');
  if (StarMap && StarMap.stop) StarMap.stop();
  if (stopSea) { stopSea(); stopSea = null; }
  document.body.classList.toggle('chat-mode', k === '' || k === 'chat');
  if (k === '' || k === 'chat') return renderChat();
  chatMenuClose();
  chatViewportObserver?.disconnect();
  delete sub.dataset.orig;
  sub.classList.remove('typing-sub');
  chatHeadAvatar(false);
  if (k === 'overview') return renderOverview();
  if (k === 'timeline') return renderTimeline();
  if (k === 'search') return renderSearch(seg[1]);
  if (k === 'chat-search') return searchChatHistory(seg[1]);
  if (k === 'diary' && seg[1]) return renderArticle(seg[1]);
  if (k === 'diary') return renderDiary();
  if (k === 'star') return renderStar();
  if (k === 'sea') return renderSea();
  if (k === 'house') return renderHouse();
  if (k === 'memory') return renderMemory();
  if (k === 'album') return renderAlbum();
  if (k === 'wardrobe') return renderWardrobe();
  if (k === 'fit') return renderFit();
  if (k === 'body' || k === 'physio') return renderPhysio();

  if (k === 'life') return renderLife();
  if (k === 'console') return renderConsole();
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
  var chatVisible = document.body.classList.contains('chat-mode') && !document.hidden &&
    (window.innerWidth > 720 || document.body.classList.contains('show-stage'));
  var avatar = stageReady && stageFrame?.contentWindow?.PhysioStudio?.avatar;
  var ticker = avatar?.app?.ticker;
  if (!chatVisible) {
    if (ticker) ticker.stop();
    if (avatar?.videoEl && !avatar.videoEl.paused) {
      avatar.dancePausedOffstage = true;
      avatar.videoEl.pause();
    }
    return;
  }
  if (ticker) ticker.start();
  if (avatar?.dancePausedOffstage) {
    avatar.dancePausedOffstage = false;
    avatar.resumeDanceVideo().catch(function () {});
  }
  stageMount();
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
