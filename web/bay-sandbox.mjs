// 潮汐灯塔 · 星海观澜录 (Living Bay Sandbox & Cinematic Sky/Sea VFX Engine)
// Runs directly over the live Lighthouse Bay scene with real-time Canvas VFX,
// 3 interconnected interactive modes (Stargazing, Tide-Pool Beachcombing, Lighthouse Signal),
// and a persistent Bay Field Guide.

import {breaker,front} from './shore-break.mjs';
const STORE_KEY = 'tide:bay-sandbox-v1';

const CONSTELLATIONS = [
  {
    id: 'whale', name: '鲸落座', subtitle: '深海的温柔回响',
    stars: [[.28,.24],[.36,.20],[.46,.19],[.56,.22],[.65,.18],[.71,.24],[.62,.29],[.49,.31],[.36,.30]],
    edges: [[0,1],[1,2],[2,3],[3,4],[4,5],[5,6],[6,7],[7,8],[8,0],[3,7]],
    lore: '传说每当潮水最安静的时候，会有星光化成的蓝鲸游过灯塔上空。',
    say: '看尾巴那两颗。连上就像鲸了。'
  },
  {
    id: 'lighthouse', name: '灯塔座', subtitle: '永不熄灭的归途',
    stars: [[.47,.12],[.43,.18],[.51,.18],[.44,.27],[.50,.27],[.41,.37],[.53,.37],[.36,.15],[.58,.15]],
    edges: [[0,1],[0,2],[1,2],[1,3],[2,4],[3,5],[4,6],[5,6],[0,7],[0,8]],
    lore: '给迷路的船，也给晚归的人留一盏不会关掉的暖灯。',
    say: '天上那座灯塔比岸上的歪一点。'
  },
  {
    id: 'jellyfish', name: '海月水母座', subtitle: '漂浮在银河里的透明梦',
    stars: [[.42,.20],[.48,.15],[.55,.15],[.61,.20],[.45,.27],[.52,.28],[.58,.27],[.47,.36],[.55,.37]],
    edges: [[0,1],[1,2],[2,3],[0,3],[0,4],[2,5],[3,6],[4,7],[5,8]],
    lore: '随洋流与星风轻轻起伏，透明的伞盖里盛着半勺月光。',
    say: '我以为是把伞，原来是水母。'
  },
  {
    id: 'lyre', name: '潮汐竖琴座', subtitle: '海浪拨动的五声音阶',
    stars: [[.38,.16],[.41,.29],[.48,.36],[.56,.29],[.59,.16],[.45,.20],[.52,.20]],
    edges: [[0,1],[1,2],[2,3],[3,4],[0,5],[5,6],[6,4],[5,2],[6,2]],
    lore: '涨潮是上行的琶音，退潮是轻柔的尾韵。',
    say: '最细的那根弦，差点漏了。'
  },
  {
    id: 'shell', name: '珍珠贝座', subtitle: '藏在星沙里的秘密',
    stars: [[.50,.36],[.38,.26],[.43,.18],[.50,.15],[.57,.18],[.62,.26],[.50,.25]],
    edges: [[0,1],[1,2],[2,3],[3,4],[4,5],[5,0],[0,6],[2,6],[4,6]],
    lore: '把今天没说出口的开心，悄悄收进贝壳里酿成珍珠。',
    say: '中间那颗归我，正好缺颗扣子。'
  },
  {
    id: 'sail', name: '星帆座', subtitle: '驶向拂晓的白帆',
    stars: [[.48,.13],[.48,.31],[.61,.29],[.36,.32],[.42,.38],[.56,.38],[.64,.32]],
    edges: [[0,1],[0,2],[1,2],[3,4],[4,5],[5,6],[6,3],[1,4]],
    lore: '只要风还在吹，小船就能带着愿望去往任何海岸。',
    say: '这船没桨。等风吧。'
  },
  {
    id: 'moonfish', name: '月光鱼座', subtitle: '跃出浪花的银色微光',
    stars: [[.34,.25],[.43,.19],[.54,.21],[.61,.26],[.54,.31],[.43,.32],[.68,.20],[.68,.32]],
    edges: [[0,1],[1,2],[2,3],[3,4],[4,5],[5,0],[3,6],[3,7],[6,7]],
    lore: '小鱼丸说，它长得有点像自己画在茶杯上的那只小鱼。',
    say: '尾巴翘这么高，有点像我。'
  },
  {
    id: 'crown', name: '珊瑚冠座', subtitle: '海神遗落的星环',
    stars: [[.35,.28],[.40,.19],[.46,.25],[.50,.16],[.54,.25],[.60,.19],[.65,.28]],
    edges: [[0,1],[1,2],[2,3],[3,4],[4,5],[5,6],[0,6]],
    lore: '由七颗微暖的星点连成，戴在夜空的额头上。',
    say: '这顶王冠，戴着怕是扎头。'
  },
  {
    id: 'gull', name: '海鸥翼座', subtitle: '掠过金色海面的弧线',
    stars: [[.30,.24],[.39,.18],[.48,.25],[.57,.18],[.66,.24],[.48,.33]],
    edges: [[0,1],[1,2],[2,3],[3,4],[2,5]],
    lore: '张开翅膀就能接住一整片海风。',
    say: '海鸥的翅膀比我想的长。'
  },
  {
    id: 'anchor', name: '北极锚座', subtitle: '稳稳停泊在彼此身旁',
    stars: [[.50,.14],[.50,.22],[.50,.35],[.42,.22],[.58,.22],[.39,.31],[.61,.31]],
    edges: [[0,1],[1,2],[3,4],[5,2],[2,6]],
    lore: '外面的海浪再大，这里永远是可以安心停靠的港湾。',
    say: '就停这儿吧。风小。'
  },
  {
    id: 'bottle', name: '流星瓶座', subtitle: '封存一整个夏夜的愿望',
    stars: [[.47,.14],[.53,.14],[.46,.20],[.54,.20],[.42,.26],[.58,.26],[.43,.37],[.57,.37]],
    edges: [[0,1],[0,2],[1,3],[2,4],[3,5],[4,6],[5,7],[6,7]],
    lore: '瓶口塞着一颗刚落下的小流星，摇一摇会发出清脆的响声。',
    say: '瓶口那颗得塞紧点。'
  },
  {
    id: 'twins', name: '双鱼潮座', subtitle: '一涨一落，彼此追逐',
    stars: [[.34,.21],[.41,.17],[.46,.23],[.40,.29],[.54,.27],[.60,.21],[.66,.27],[.59,.33]],
    edges: [[0,1],[1,2],[2,3],[3,0],[2,4],[4,5],[5,6],[6,7],[7,4]],
    lore: '两条小鱼牵着同一条星光线，在银河里转圈圈。',
    say: '这两条鱼，怎么还游反了。'
  }
];

const RELICS = [
  // 普通 (Common)
  { id:'r_mica', name:'云母薄贝', tier:'common', color:'#ffcbc4', kind:'tap', desc:'阳光下会泛出珍珠母般的虹彩。', say:'薄薄一片，对着光看像小彩虹。' },
  { id:'r_aqua', name:'海蓝玻璃石', tier:'common', color:'#8be6ff', kind:'tap', desc:'被海浪打磨了很久的磨砂海玻璃。', say:'滑溜溜的，像一颗不会化的薄荷糖。' },
  { id:'r_sand_dollar', name:'海钱饼', tier:'common', color:'#f5e2ba', kind:'tap', desc:'表面有天然五角星纹路的白色海胆壳。', say:'正好五个角。你摸摸，有点凸。' },
  { id:'r_spiral', name:'风铃螺', tier:'common', color:'#e5c5ff', kind:'tap', desc:'凑到耳边能听见细小的潮声。', say:'你听，里面真的藏着海浪的声音。' },
  { id:'r_pebble', name:'月牙水漂石', tier:'common', color:'#c2d4e6', kind:'tap', desc:'极其平整的鹅卵石，天生适合打水漂。', say:'这块够扁。留着打水漂。' },
  { id:'r_coral_twig', name:'粉白珊瑚枝', tier:'common', color:'#ffa8ba', kind:'tap', desc:'退潮后留在湿沙上的迷你珊瑚碎片。', say:'像一棵迷你小树，拿回去放书桌边吧。' },
  // 莹光 (Uncommon - Digging / Coaxing)
  { id:'r_hermit', name:'星壳寄居蟹', tier:'uncommon', color:'#ffb37b', kind:'dig', desc:'背着彩色螺壳、探头探脑的小家伙。', say:'它举钳子了。放它走吧。' },
  { id:'r_pearl_clam', name:'微光珍珠蚌', tier:'uncommon', color:'#fff2cc', kind:'dig', desc:'轻轻敲开一条缝，里面躺着温润的小珍珠。', say:'还真有一粒。差点当成沙子。' },
  { id:'r_starfish', name:'荧光海星', tier:'uncommon', color:'#7ef2d4', kind:'dig', desc:'在湿沙下微微发亮的五角海星。', say:'软软的还在轻轻动，像掉进海里的小星星。' },
  { id:'r_amber', name:'海盐琥珀', tier:'uncommon', color:'#ffca63', kind:'dig', desc:'封存着细小气泡的蜂蜜色海琥珀。', say:'透亮亮的金色，握在手里好像带着太阳的温度。' },
  { id:'r_bell_shell', name:'风琴海螺', tier:'uncommon', color:'#a8c7ff', kind:'dig', desc:'吹一口气会发出温柔低鸣的螺旋贝。', say:'呜——吹响了！海鸥都在回头看我们。' },
  { id:'r_glass_float', name:'渔网玻璃浮球', tier:'uncommon', color:'#76d6b8', kind:'dig', desc:'老式淡绿色手工吹制浮球，裹着细麻绳。', say:'里面还有小水珠在晃，不知道漂了多少海里才到这儿。' },
  // 潮汐秘宝 (Rare - Bioluminescence Revealed)
  { id:'r_blue_tear', name:'蓝眼泪结晶', tier:'rare', color:'#56e3ff', kind:'glow', desc:'在夜光藻最盛时凝结的一滴幽蓝星露。', say:'整片手心都被照成蓝色了……像把星空捧在手里。' },
  { id:'r_moon_jelly', name:'袖珍海月灯', tier:'rare', color:'#c7b8ff', kind:'glow', desc:'像迷你水母般缓缓明灭的天然荧光石。', say:'它呼吸一样的亮光，看着看着心就静下来了。' },
  { id:'r_compass', name:'黄铜潮汐罗盘', tier:'rare', color:'#ffd875', kind:'glow', desc:'指针不指北方，而是指向下一次涨潮的方向。', say:'上面刻着小鱼的花纹，说不定是哪位航海家的宝贝。' },
  { id:'r_key', name:'灯塔旧铜钥匙', tier:'rare', color:'#f0b86c', kind:'glow', desc:'带着海盐铜绿的精致钥匙，系着褪色蓝丝带。', say:'会不会是灯塔顶楼观星台的钥匙呀？' },
  { id:'r_bottle_letter', name:'萤火漂流信', tier:'rare', color:'#9ef5ff', kind:'glow', desc:'装着干花与手写诗句的发光玻璃瓶。', say:'信里写着“愿每个守望海面的人，都能等到晴朗的黎明”。' },
  { id:'r_prism', name:'海雾棱镜', tier:'rare', color:'#ffb8f0', kind:'glow', desc:'能把月光折射成七彩微光的透明晶石。', say:'快看，墙上和浪花上都出现了小小彩虹！' },
  // 传说漂流物 (Legendary - High Combo / Special)
  { id:'r_meteor_stone', name:'坠海陨星砂', tier:'legendary', color:'#ffe985', kind:'rare', desc:'落入灯塔湾的流星碎片，至今仍带着微温。', say:'捏一下，还有点温。' },
  { id:'r_whale_bell', name:'鲸歌风铃', tier:'legendary', color:'#8cf0ff', kind:'rare', desc:'微风拂过时会响起深海鲸鸣般空灵的泛音。', say:'挂阳台吧。起风了就能听见。' },
  { id:'r_watch', name:'停在黄昏的怀表', tier:'legendary', color:'#ffc987', kind:'rare', desc:'指针定格在 18:17——太阳刚吻上海平面的那一刻。', say:'六点十七。秒针也不走了。' },
  { id:'r_aurora_shell', name:'极光海螺冠', tier:'legendary', color:'#9affd0', kind:'rare', desc:'流转着绿紫极光的罕见螺壳，百里挑一。', say:'转一下试试，刚才还是绿的。' },
  { id:'r_star_map', name:'羊皮星海航图', tier:'legendary', color:'#ffe1a8', kind:'rare', desc:'绘满十二座海洋星座的防水星图卷轴。', say:'对着这张图，我倒认得出几颗。' },
  { id:'r_heart_pearl', name:'潮汐之心', tier:'legendary', color:'#ff9ec4', kind:'rare', desc:'双生珍珠天然相拥而成的淡粉色心形海珠。', say:'两颗长一块儿了。别掰。' }
];

const ENCOUNTERS = [
  { id:'enc_ferry', name:'夜航邮轮的灯语', pattern:[0,1,0], desc:'远海的夜航船用探照灯向灯塔发来三声问候（短·长·短）。', say:'那艘船也闪了三下。' },
  { id:'enc_whale', name:'月下跃鲸', pattern:null, desc:'灯塔光束照亮深海浪涌时，一头巨大的蓝鲸破水跃出。', say:'是鲸！刚才只看见尾巴。' },
  { id:'enc_jelly', name:'海月水母潮', pattern:null, desc:'被温暖光束吸引，成群发光水母在海湾缓缓升起。', say:'原来是水母。我还以为是灯。' },
  { id:'enc_buoy', name:'守望浮标灯', pattern:[1,0,1], desc:'唤醒沉睡的航道浮标（长·短·长），点亮整条海湾航线。', say:'一盏，两盏。后面还有。' },
  { id:'enc_song', name:'海雾里的旧船歌', pattern:[0,0,1], desc:'穿透海雾的三拍信号（短·短·长），唤来温柔的潮汐回响。', say:'别出声。雾里有人唱歌。' },
  { id:'enc_aurora', name:'海平线极光', pattern:null, desc:'极罕见的海上极光幕在灯塔光束尽头轻轻摇曳。', say:'看海那头，绿的那道在动。' }
];

const TIER_LABEL = { common:'普通', uncommon:'莹光', rare:'潮汐秘宝', legendary:'传说' };
const PENTATONIC = [261.63, 293.66, 329.63, 392.00, 440.00, 523.25, 587.33, 659.25, 783.99];

function loadSave() {
  try {
    const raw = JSON.parse(localStorage.getItem(STORE_KEY) || '{}');
    return {
      stardust: Number(raw.stardust) || 0,
      constellations: Array.isArray(raw.constellations) ? raw.constellations : [],
      relics: raw.relics && typeof raw.relics === 'object' ? raw.relics : {},
      encounters: Array.isArray(raw.encounters) ? raw.encounters : [],
      bestCombo: Number(raw.bestCombo) || 0,
      giftsGiven: Number(raw.giftsGiven) || 0
    };
  } catch {
    return { stardust: 0, constellations: [], relics: {}, encounters: [], bestCombo: 0, giftsGiven: 0 };
  }
}

function writeSave(data) {
  try { localStorage.setItem(STORE_KEY, JSON.stringify(data)); } catch {}
}

export function mountBaySandbox(scene, { on, after, say, react, disturb, remember, reduced, refresh }) {
  const save = loadSave();

  // Playable foreground only. Sky and precipitation share the coastal renderer.
  const canvas = document.createElement('canvas');
  canvas.className = 'bay-fx-canvas';
  canvas.setAttribute('aria-hidden', 'true');
  scene.append(canvas);
  const ctx = canvas.getContext('2d');

  // Sleek translucent HUD for active sandbox modes (hidden in ambient mode)
  const hud = document.createElement('div');
  hud.className = 'bay-sandbox-hud';
  hud.hidden = true;
  hud.innerHTML = `
    <div class="bsh-top">
      <div class="bsh-tabs">
        <button type="button" data-mode="stargaze">星海连星</button>
        <button type="button" data-mode="tidepool">退潮赶海</button>
        <button type="button" data-mode="lighthouse">灯塔信号</button>
        <button type="button" data-mode="journal">海湾手账</button>
      </div>
      <div class="bsh-stats">
        <span class="bsh-dust">✦ <b>0</b></span>
        <span class="bsh-combo" hidden>连击 ×<b>0</b></span>
        <button type="button" class="bsh-action" hidden></button>
        <button type="button" class="bsh-exit">退出玩法</button>
      </div>
    </div>
    <div class="bsh-tip" aria-live="polite"></div>
    <div class="bsh-key" hidden><button data-beat="0">短闪</button><button data-beat="1">长闪</button></div>
  `;
  scene.append(hud);

  // Floating toast for discoveries
  const toast = document.createElement('div');
  toast.className = 'bay-discovery-toast';
  toast.hidden = true;
  scene.append(toast);

  let W = 1, H = 1, DPR = 1;
  function resize() {
    const r = scene.getBoundingClientRect();
    DPR = Math.min(window.devicePixelRatio || 1, localStorage.getItem("tide:quality")==="low"?1:localStorage.getItem("tide:quality")==="high"?2:1.5);
    W = Math.max(1, r.width);
    H = Math.max(1, r.height);
    canvas.width = Math.round(W * DPR);
    canvas.height = Math.round(H * DPR);
    ctx.setTransform(DPR, 0, 0, DPR, 0, 0);
  }
  resize();
  const ro = new ResizeObserver(resize);
  ro.observe(scene);

  // Gentle Web Audio harp/chime synthesizer (pure sine + harmonic overtone, soft ADSR)
  let audioCtx = null;
  function playTone(freq, dur = 0.75, gainPeak = 0.085, type = 'sine') {
    const level=window.tideEffectLevel?.()??.36;
    if(reduced.matches||!level)return;
    gainPeak*=level;
    try {
      audioCtx = audioCtx || new (window.AudioContext || window.webkitAudioContext)();
      if (audioCtx.state === 'suspended') audioCtx.resume();
      const now = audioCtx.currentTime;
      const osc = audioCtx.createOscillator();
      const osc2 = audioCtx.createOscillator();
      const g = audioCtx.createGain();
      osc.type = type;
      osc.frequency.setValueAtTime(freq, now);
      osc2.type = 'triangle';
      osc2.frequency.setValueAtTime(freq * 2, now);
      const g2 = audioCtx.createGain();
      g2.gain.value = 0.18;
      g.gain.setValueAtTime(0.0001, now);
      g.gain.exponentialRampToValueAtTime(gainPeak, now + 0.025);
      g.gain.exponentialRampToValueAtTime(0.0001, now + dur);
      osc.connect(g);
      osc2.connect(g2).connect(g);
      g.connect(audioCtx.destination);
      osc.start(now); osc2.start(now);
      osc.stop(now + dur + 0.04); osc2.stop(now + dur + 0.04);
    } catch {}
  }

  function playChord(indices) {
    indices.forEach((idx, i) => {
      after(() => playTone(PENTATONIC[idx % PENTATONIC.length], 1.1, 0.065), i * 85);
    });
  }

  // ---------------- Cinematic Particle & Meteor Engine ----------------
  const meteors = [];
  const particles = [];
  const bioTrails = [];
  function spawnSparkBurst(px, py, color = '#ffeaa7', count = 16, speed = 120) {
    if (reduced.matches) return;
    for (let i = 0; i < count; i++) {
      const a = Math.random() * Math.PI * 2;
      const v = (0.3 + Math.random() * 0.7) * speed;
      particles.push({
        x: px, y: py, vx: Math.cos(a) * v, vy: Math.sin(a) * v - 18,
        life: 0, maxLife: 0.55 + Math.random() * 0.55,
        size: 1.5 + Math.random() * 2.6, color, gravity: 48
      });
    }
  }

  function spawnMeteor(nx, ny, opts = {}) {
    if (reduced.matches) return;
    // Share the same objects with the sky renderer for wish hit testing.
    const wish=!!opts.wish,bright=wish||opts.bolide;
    const x=nx??.42, y=Math.min(ny??.12,.37);
    const direction=opts.direction??(x>.66?-1:1);
    const speed=(wish?.21:bright?.48:.39)*(.86+.28*Math.random());
    if(meteors.length>=28)meteors.shift();
    meteors.push({
      startX:x,startY:y,vx:direction*speed,vy:speed*(opts.slope??.41),
      life:0,maxLife:wish?1.95:bright?1.32:1.04,
      wish,bright,visible:false
    });
    scene.dispatchEvent(new CustomEvent('bay-sky',{detail:meteors}));
  }

  function triggerMeteorShower(count = 18, withWish = true) {
    if (reduced.matches) return;
    const slope=.34+.12*Math.random();
    for (let i = 0; i < count; i++) {
      const delay = i * 165 + Math.random() * 190;
      after(() => {
        const wish = withWish && (i === 3 || i === 9 || i === 15);
        spawnMeteor(0.06 + Math.random() * 0.68, 0.015 + Math.random() * 0.19, {
          wish, bolide: i % 5 === 0, direction:1, slope:slope+.1*Math.random()
        });
      }, delay);
    }
    playChord([0, 2, 4, 5, 7]);
  }

  // ---------------- Sandbox State ----------------
  let mode = 'ambient'; // 'ambient' | 'stargaze' | 'tidepool' | 'lighthouse'
  let pointer = { x: W * 0.5, y: H * 0.3, down: false, downAt: 0 };
  let combo = 0;
  let toastTimer = 0;

  // Mode 1: Stargaze state
  let curConstIdx = 0;
  let linkedEdges = new Set();
  let draggingStar = -1;
  let completedFlash = 0;

  // Mode 2: Tide-Pool state
  let drawSurf;
  let wavePhase = 0;
  const waterAt=x=>front(x,waveLevel,wavePhase);
  let waveLevel = 0.68; // normalized Y of wave crest (oscillates 0.54..0.88)
  let prevWaveLevel = 0.68;
  let tideItems = [];
  let diggingItem = null;
  let digProgress = 0;
  let tideSpawnTimer = 0;

  // Mode 3: Lighthouse Signal state
  let beamAngle = -.05,aimed=false;
  let beamIntensity = 0.45;
  let beamPulsing = false;
  let curEncounter = null;
  let encounterLock = 0;
  let encounterStage = 'search'; // 'search' | 'listen' | 'reply' | 'spectacle'
  let encounterPos = { x: 0.68, y: 0.50 };
  let patternQueue = [];
  let replyInput = [];
  let flashTimer = 0;
  let spectacleTimer = 0;

  const dustEl = hud.querySelector('.bsh-dust b');
  const comboWrap = hud.querySelector('.bsh-combo');
  const comboEl = hud.querySelector('.bsh-combo b');
  const tipEl = hud.querySelector('.bsh-tip');
  const actionBtn = hud.querySelector('.bsh-action');

  const keys=hud.querySelector('.bsh-key');
  const lantern=()=>{
    const image=scene.querySelector('img');
    const aspect=image.naturalWidth/image.naturalHeight||16/9;
    return [W*.157,H*.5-H*.216/Math.min(1,H*aspect/W)];
  };
  function aimBeam(p){
    const [x,y]=lantern();
    aimed=true;beamAngle=Math.atan2(p.y-y,p.x-x);
  }
  function beats(missed=false){
    const score=curEncounter.pattern.map((v,i)=>(i===replyInput.length?'【'+(v?'长':'短')+'】':v?'长':'短')).join('  ');
    tipEl.textContent=(missed?'再试这一拍，前面都对了。':'给'+curEncounter.name+'回信　')+score;
  }
  function answer(beat){
    if(mode!=='lighthouse'||encounterStage!=='reply')return;
    if(beat!==curEncounter.pattern[replyInput.length]){beats(true);return;}
    replyInput.push(beat);
    playTone(beat?392:523.25,beat?.55:.22,.07);
    flashTimer=beat?.54:.21;
    if(replyInput.length===curEncounter.pattern.length)completeEncounter();
    else beats();
  }
  keys.onclick=e=>{if(e.target.dataset.beat!=null)answer(Number(e.target.dataset.beat));};
  function syncHud() {
    dustEl.textContent = String(save.stardust);
    comboWrap.hidden = combo < 2;
    comboEl.textContent = String(combo);
    for (const b of hud.querySelectorAll('.bsh-tabs button')) {
      b.classList.toggle('active', b.dataset.mode === mode);
    }
  }

  function showToast(title, subtitle, tier = 'common') {
    clearTimeout(toastTimer);
    toast.className = 'bay-discovery-toast tier-' + tier;
    toast.innerHTML = `<strong>${title}</strong><span>${subtitle}</span>`;
    toast.hidden = false;
    toastTimer = setTimeout(() => { toast.hidden = true; }, 3400);
  }

  function pickNextConstellation() {
    const undiscovered = CONSTELLATIONS.map((c, i) => i).filter(i => !save.constellations.includes(CONSTELLATIONS[i].id));
    if (undiscovered.length) {
      curConstIdx = undiscovered[Math.floor(Math.random() * undiscovered.length)];
    } else {
      const id=Tide.pick(CONSTELLATIONS.filter((_,i)=>i!==curConstIdx).map(c=>c.id));
      curConstIdx=CONSTELLATIONS.findIndex(c=>c.id===id);
    }
    linkedEdges.clear();
    draggingStar = -1;
    completedFlash = 0;
    const c = CONSTELLATIONS[curConstIdx];
    tipEl.textContent = `当前星图：${c.name}（${c.subtitle}）— 沿虚线依次点星，或按住拖过相邻的星。`;
  }

  function spawnTideItem(nearX, nearY, forceRare = false) {
    if (tideItems.length >= 7) return;
    const r = Math.random();
    const tier = forceRare
      ? (Math.random() < 0.35 ? 'legendary' : 'rare')
      : combo >= 4 && r < 0.22 ? 'legendary'
      : r < 0.28 ? 'rare' : r < 0.62 ? 'uncommon' : 'common';
    const pool = RELICS.filter(x => x.tier === tier);
    const relic = pool[Math.floor(Math.random() * pool.length)];
    let nx = nearX != null ? Math.max(0.08, Math.min(0.92, nearX + (Math.random() - 0.5) * 0.12)) : 0.10 + Math.random() * 0.80;
    let ny = nearY != null ? Math.max(0.56, Math.min(0.88, nearY + (Math.random() - 0.5) * 0.08)) : 0.58 + Math.random() * 0.27;
    for(let attempt=0;attempt<24;attempt++){
      if(nx>.25&&nx<.69&&!tideItems.some(it=>Math.hypot((nx-it.nx)*W,(ny-it.ny)*H)<60))break;
      nx=.25+Math.random()*.44;ny=.59+Math.random()*.29;
    }
    tideItems.push({
      relic, nx, ny,
      hidden: relic.kind === 'glow', // revealed by bioluminescence trail!
      revealAlpha: relic.kind === 'glow' ? 0.14 : 1,
      life: 0, maxLife: 13 + Math.random() * 5,
      pulse: Math.random() * 6.28
    });
  }

  function spawnEncounter() {
    keys.hidden=true;
    const undiscovered = ENCOUNTERS.filter(e => !save.encounters.includes(e.id));
    const pool = undiscovered.length ? undiscovered : ENCOUNTERS;
    curEncounter = pool[Math.floor(Math.random() * pool.length)];
    encounterPos = { x: 0.34 + Math.random() * 0.28, y: 0.51 + Math.random() * 0.09 };
    encounterLock = 0;
    encounterStage = 'search';aimed=false;beamAngle=-.05;
    replyInput = [];
    spectacleTimer = 0;
    tipEl.textContent = '点一下海面闪光的地方，让塔灯照过去。';
  }

  function collectRelic(relic, px, py) {
    save.relics[relic.id] = (save.relics[relic.id] || 0) + 1;
    const dustGain = relic.tier === 'legendary' ? 8 : relic.tier === 'rare' ? 4 : relic.tier === 'uncommon' ? 2 : 1;
    save.stardust += dustGain;
    combo++;
    if (combo > save.bestCombo) save.bestCombo = combo;
    writeSave(save);
    syncHud();
    spawnSparkBurst(px, py, relic.color, relic.tier === 'legendary' ? 28 : 16, 150);
    playChord(relic.tier === 'legendary' ? [0, 2, 4, 6, 8] : [2, 4, 6]);
    showToast(`发现【${TIER_LABEL[relic.tier]}】${relic.name}  +${dustGain}✦`, relic.desc, relic.tier);
    say(relic.say, relic.tier === 'legendary' ? '脸红' : '开心');
    remember('beachcomb', `在灯塔湾赶海发现了${relic.name}`, { id: relic.id, tier: relic.tier });
    refresh?.();
  }

  function openJournal() {
    const d = Tide.openDialog('灯塔海湾手账');
    const totalRelics = Object.keys(save.relics).length;
    const summary = document.createElement('p');
    summary.className = 'sheet-note';
    summary.textContent = `星尘 ${save.stardust} ✦ · 星座 ${save.constellations.length}/${CONSTELLATIONS.length} · 潮间带图鉴 ${totalRelics}/${RELICS.length} · 远海奇遇 ${save.encounters.length}/${ENCOUNTERS.length} · 最高连击 ${save.bestCombo}`;
    d.append(summary);

    const tabs = document.createElement('div');
    tabs.className = 'bay-actions';
    const body = document.createElement('div');
    body.className = 'bay-journal-grid';

    function renderTab(tab) {
      body.innerHTML = '';
      for (const b of tabs.children) b.setAttribute('aria-pressed', String(b.dataset.tab === tab));
      if (tab === 'stars') {
        for (const c of CONSTELLATIONS) {
          const got = save.constellations.includes(c.id);
          const card = document.createElement('div');
          card.className = 'bj-card' + (got ? ' unlocked' : '');
          card.innerHTML = `<strong>${got ? '✦ ' + c.name : '？ 未点亮星图'}</strong><small>${got ? c.subtitle : '在「星海连星」中发现'}</small><p>${got ? c.lore : '……'}</p>`;
          body.append(card);
        }
      } else if (tab === 'relics') {
        for (const r of RELICS) {
          const cnt = save.relics[r.id] || 0;
          const card = document.createElement('div');
          card.className = 'bj-card tier-' + r.tier + (cnt ? ' unlocked' : '');
          card.innerHTML = `<strong style="color:${cnt ? r.color : ''}">${cnt ? r.name + ' ×' + cnt : '？ 未发现'}</strong><small>${TIER_LABEL[r.tier]}</small><p>${cnt ? r.desc : '在「退潮赶海」中探索'}</p>`;
          if (cnt > 0) {
            const gift = document.createElement('button');
            gift.type = 'button';
            gift.className = 'bj-gift';
            gift.textContent = '送给小鱼丸';
            gift.onclick = () => {
              save.giftsGiven++;
              writeSave(save);
              d.close();
              say(`要把${r.name}送给我吗？${r.say}`, '脸红');
              spawnMeteor(0.45, 0.14, { wish: true });
              playChord([0, 2, 4, 7]);
            };
            card.append(gift);
          }
          body.append(card);
        }
      } else {
        for (const e of ENCOUNTERS) {
          const got = save.encounters.includes(e.id);
          const card = document.createElement('div');
          card.className = 'bj-card' + (got ? ' unlocked' : '');
          card.innerHTML = `<strong>${got ? '🔦 ' + e.name : '？ 远海未知信号'}</strong><p>${got ? e.desc : '在「灯塔信号」中用光束探索海平线'}</p>`;
          body.append(card);
        }
      }
    }

    [['stars', '十二星图'], ['relics', '潮间带图鉴'], ['encounters', '远海奇遇']].forEach(([k, label]) => {
      const b = document.createElement('button');
      b.type = 'button';
      b.dataset.tab = k;
      b.textContent = label;
      b.onclick = () => renderTab(k);
      tabs.append(b);
    });
    d.append(tabs, body);
    renderTab('relics');
  }

  function enterMode(nextMode) {
    if (nextMode === 'journal') {
      openJournal();
      return;
    }
    keys.hidden=true;pointer.down=beamPulsing=false;draggingStar=-1;
    mode = nextMode;
    const active = mode !== 'ambient';
    hud.hidden = !active;
    canvas.classList.toggle('interactive', active);
    scene.classList.toggle('sandbox-active', active);
    combo = 0;
    diggingItem = null;
    digProgress = 0;
    actionBtn.hidden = true;
    actionBtn.onclick = null;

    if (mode === 'stargaze') {
      pickNextConstellation();
      actionBtn.hidden = false;
      actionBtn.textContent = '换一张星图';
      actionBtn.onclick = () => { pickNextConstellation(); playTone(440, 0.4, 0.05); };
      say('你来连，我猜猜是什么。', '开心');
      after(() => spawnMeteor(0.25, 0.12, { wish: true }), 900);
    } else if (mode === 'tidepool') {
      tideItems = [];
      for (let i = 0; i < 4; i++) spawnTideItem();
      tipEl.textContent = '退潮时点击露面贝壳、长按挖出冒泡生物；滑动水面可点亮「蓝眼泪」照出秘宝！小心涨潮浪花！';
      say('等浪退了再下去，沙里藏着东西。', '开心');
    } else if (mode === 'lighthouse') {
      spawnEncounter();
      actionBtn.hidden = false;
      actionBtn.textContent = '搜寻新信号';
      actionBtn.onclick = () => { spawnEncounter(); playTone(329.63, 0.5, 0.05); };
      say('把灯往远处扫扫。刚才有光。', '开心');
    } else {
      tipEl.textContent = '';
    }
    syncHud();
    ensureLoop();
  }

  hud.querySelector('.bsh-tabs').addEventListener('click', e => {
    const b = e.target.closest('button[data-mode]');
    if (b) enterMode(b.dataset.mode);
  });
  hud.querySelector('.bsh-exit').addEventListener('click', () => enterMode('ambient'));
  on(window, 'keydown', e => {
    if (e.key === 'Escape' && mode !== 'ambient') enterMode('ambient');
  });

  // ---------------- Pointer Interaction on Live Canvas ----------------
  function canvasCoords(e) {
    const r = canvas.getBoundingClientRect();
    return { x: e.clientX - r.left, y: e.clientY - r.top };
  }

  function findStarAt(px, py) {
    const c = CONSTELLATIONS[curConstIdx];
    let best = -1, bestD = 34;
    c.stars.forEach(([sx, sy], i) => {
      const d = Math.hypot(sx * W - px, sy * H - py);
      if (d < bestD) { bestD = d; best = i; }
    });
    return best;
  }

  function tryLinkEdge(a, b) {
    if (a < 0 || b < 0 || a === b) return false;
    const c = CONSTELLATIONS[curConstIdx];
    const idx = c.edges.findIndex(([u, v]) => (u === a && v === b) || (u === b && v === a));
    if(idx<0||linkedEdges.has(idx)){
      tipEl.textContent=idx<0?'这两颗星之间没有线。点亮邻近的虚线试试。':'这段已经连好了。';
      return false;
    }
    linkedEdges.add(idx);
    tipEl.textContent=c.name+'　'+linkedEdges.size+' / '+c.edges.length+'　'+
      (linkedEdges.size===c.edges.length?'星图完成':c.edges.some(([u,v],j)=>!linkedEdges.has(j)&&(u===b||v===b))?'顺着亮起来的虚线继续。':'这颗星连好了。选另一处断点继续。');
    const [sx, sy] = c.stars[b];
    spawnSparkBurst(sx * W, sy * H, '#ffeaa7', 14, 95);
    playTone(PENTATONIC[linkedEdges.size % PENTATONIC.length], 0.85, 0.075);

    if (linkedEdges.size === c.edges.length) {
      completedFlash = 1.0;
      const firstTime = !save.constellations.includes(c.id);
      if (firstTime) save.constellations.push(c.id);
      save.stardust += firstTime ? 10 : 4;
      writeSave(save);
      syncHud();
      showToast(`✦ 点亮「${c.name}」 +${firstTime ? 10 : 4}✦`, c.lore, 'legendary');
      say(c.say, '脸红');
      remember('constellation', `在灯塔湾一起点亮了${c.name}`, { id: c.id });
      refresh?.();
      triggerMeteorShower(16, true);
      after(() => { if (mode === 'stargaze') pickNextConstellation(); }, 4600);
    }
    return true;
  }

  on(canvas, 'pointerdown', e => {
    if (mode === 'ambient' || e.button !== 0) return;
    const p = canvasCoords(e);
    pointer.x = p.x; pointer.y = p.y; pointer.down = true; pointer.downAt = performance.now();
    canvas.setPointerCapture?.(e.pointerId);

    if (mode === 'stargaze') {
      // 1) Check catching a glowing Wish-Meteor mid-flight!
      for (const m of meteors) {
        if (m.wish && m.visible && !m.caught && Math.hypot(m.x - p.x, m.y - p.y) < 46) {
          m.caught = true;
          m.life = m.maxLife;
          save.stardust += 3;
          combo++;
          if (combo > save.bestCombo) save.bestCombo = combo;
          writeSave(save);
          syncHud();
          spawnSparkBurst(m.x, m.y, '#ffe680', 30, 180);
          playChord([4, 6, 8]);
          showToast('✦ 捕获流星许愿碎片 +3✦', '星尘化作微光落进你的掌心', 'rare');
          say(Tide.pick(['抓到了。就差一点。','我还在往左看呢。','许好愿了？别告诉我。','这颗尾巴真长。']), '脸红');
          return;
        }
      }
      // 2) Star node selection
      const s = findStarAt(p.x, p.y);
      if (s >= 0) {
        if (draggingStar >= 0 && draggingStar !== s) {
          if (tryLinkEdge(draggingStar, s)) { draggingStar = s; return; }
        }
        draggingStar = s;
        playTone(PENTATONIC[s % PENTATONIC.length], 0.45, 0.055);
      } else {
        draggingStar = -1;
        // Clicking empty sky still launches a gentle personal shooting star
        if (p.y < H * 0.47) {
          spawnMeteor(p.x / W, p.y / H, { bolide: false });
          playTone(PENTATONIC[Math.floor((p.x / W) * 7)], 0.5, 0.04);
        }
      }
    } else if (mode === 'tidepool') {
      disturb(p.x / W, p.y / H, 0.7);
      // Check hitting a tide-pool item
      for (let i = tideItems.length - 1; i >= 0; i--) {
        const it = tideItems[i];
        const ix = it.nx * W, iy = it.ny * H;
        if (Math.hypot(ix - p.x, iy - p.y) < 38 && it.revealAlpha > 0.35) {
          if (it.ny < waterAt(it.nx) - .012) {
            // Underwater!
            tipEl.textContent = '还在海浪下面呢，等潮水退下去一点再捡！';
            return;
          }
          if (it.relic.kind === 'dig') {
            diggingItem = it;
            digProgress = 0;
            tipEl.textContent = `正在轻轻挖出沙下的东西…按住别松手，注意浪花！`;
          } else {
            tideItems.splice(i, 1);
            collectRelic(it.relic, ix, iy);
          }
          return;
        }
      }
    } else if (mode === 'lighthouse') {
      if(encounterStage==='search')aimBeam(p);
      pointer.reply=encounterStage==='reply';
      beamPulsing = true;
      beamIntensity = 1.0;
      playTone(220, 0.3, 0.04, 'triangle');
    }
  });

  on(canvas, 'pointermove', e => {
    if (mode === 'ambient') return;
    const p = canvasCoords(e);
    pointer.x = p.x; pointer.y = p.y;

    if (mode === 'stargaze' && pointer.down && draggingStar >= 0) {
      const s = findStarAt(p.x, p.y);
      if (s >= 0 && s !== draggingStar) {
        if (tryLinkEdge(draggingStar, s)) draggingStar = s;
      }
    } else if (mode === 'tidepool' && pointer.down && p.y > H * 0.49) {
      // Paint glowing bioluminescent plankton (蓝眼泪)
      bioTrails.push({ x: p.x, y: p.y, life: 0, maxLife: 1.6, r: 10 + Math.random() * 14 });
      if (Math.random() < 0.25) disturb(p.x / W, p.y / H, 0.28);
      // Reveal hidden glow items near trail
      for (const it of tideItems) {
        if (it.hidden && Math.hypot(it.nx * W - p.x, it.ny * H - p.y) < 62) {
          it.hidden = false;
          it.revealAlpha = 1;
          spawnSparkBurst(it.nx * W, it.ny * H, '#56e3ff', 10, 70);
          playTone(587.33, 0.5, 0.05);
          tipEl.textContent = '蓝眼泪照出了藏在暗处的潮汐秘宝！快趁退潮捡起来！';
        }
      }
    } else if (mode === 'lighthouse') {
      if(encounterStage==='search')aimBeam(p);
    }
  });

  function onPointerEnd(e) {
    if (!pointer.down) return;
    const heldMs = performance.now() - pointer.downAt;
    pointer.down = false;
    if(mode!=='stargaze'||e.type==='pointercancel')draggingStar=-1;
    diggingItem = null;
    digProgress = 0;

    if (mode === 'lighthouse' && beamPulsing) {
      beamPulsing = false;
      beamIntensity = 0.45;
      if(pointer.reply&&e.type==='pointerup')answer(heldMs>=320?1:0);
    }
  }
  on(canvas, 'pointerup', onPointerEnd);
  on(canvas, 'pointercancel', onPointerEnd);

  function completeEncounter() {
    keys.hidden=true;tipEl.textContent=curEncounter.name+'　·　'+curEncounter.desc;
    encounterStage = 'spectacle';
    spectacleTimer = 4.2;
    const first = !save.encounters.includes(curEncounter.id);
    if (first) save.encounters.push(curEncounter.id);
    save.stardust += first ? 10 : 5;
    writeSave(save);
    syncHud();
    showToast(`解锁远海奇遇「${curEncounter.name}」 +${first ? 10 : 5}✦`, curEncounter.desc, 'legendary');
    say(curEncounter.say, '脸红');
    remember('lighthouse', `用灯塔光束触发了${curEncounter.name}`, { id: curEncounter.id });
    refresh?.();
    playChord([0, 2, 4, 7, 8]);
    disturb(encounterPos.x, 0.64, 1.0);
    spawnSparkBurst(encounterPos.x * W, encounterPos.y * H, '#ffe394', 32, 160);
    if (curEncounter.id === 'enc_aurora') triggerMeteorShower(12, false);
  }

  // ---------------- Main 60fps Render Loop ----------------
  let rafId = 0, lastFrame = 0;
  function ensureLoop() {
    if (!rafId) {
      lastFrame = performance.now();
      rafId = requestAnimationFrame(tick);
    }
  }

  function tick(now) {
    rafId = 0;
    const dt = Math.min(0.05, (now - lastFrame) / 1000);
    lastFrame = now;

    const hasFx = particles.length > 0 || bioTrails.length > 0 || mode !== 'ambient';
    ctx.clearRect(0, 0, W, H);
    if (!hasFx) return;

    const horizonY = H * 0.483;

    // 1) Mode-specific backgrounds & gameplay visuals
    if (mode === 'stargaze') {
      const c = CONSTELLATIONS[curConstIdx];
      // Faint guide lines for unlinked edges when cursor is near
      ctx.lineWidth = 1.2;
      c.edges.forEach(([u, v], idx) => {
        const [x1, y1] = [c.stars[u][0] * W, c.stars[u][1] * H];
        const [x2, y2] = [c.stars[v][0] * W, c.stars[v][1] * H];
        if (linkedEdges.has(idx)) {
          ctx.save();
          ctx.strokeStyle = completedFlash > 0 ? '#fff6cc' : '#8ceaff';
          ctx.shadowColor = '#75aab8'; ctx.shadowBlur = 3;
          ctx.lineWidth = 1.45;
          ctx.beginPath(); ctx.moveTo(x1, y1); ctx.lineTo(x2, y2); ctx.stroke();
          ctx.restore();
        } else {
          const dist = Math.min(Math.hypot(x1 - pointer.x, y1 - pointer.y), Math.hypot(x2 - pointer.x, y2 - pointer.y));
          if (dist < 170||draggingStar===u||draggingStar===v) {
            ctx.strokeStyle = `rgba(170,220,255,${(draggingStar===u||draggingStar===v?.78:(1-dist/170)*.32).toFixed(2)})`;
            ctx.setLineDash([4, 6]);
            ctx.beginPath(); ctx.moveTo(x1, y1); ctx.lineTo(x2, y2); ctx.stroke();
            ctx.setLineDash([]);
          }
        }
      });

      // Active drag thread
      if (pointer.down && draggingStar >= 0) {
        const [sx, sy] = [c.stars[draggingStar][0] * W, c.stars[draggingStar][1] * H];
        ctx.strokeStyle = 'rgba(255,235,160,0.75)';
        ctx.lineWidth = 2;
        ctx.beginPath(); ctx.moveTo(sx, sy); ctx.lineTo(pointer.x, pointer.y); ctx.stroke();
      }

      // Constellation star nodes
      c.stars.forEach(([sx, sy], i) => {
        const px = sx * W, py = sy * H;
        const near = Math.hypot(px - pointer.x, py - pointer.y) < 130;
        const r = (near || draggingStar === i) ? 5.2 : 3.6;
        const g = ctx.createRadialGradient(px, py, 1, px, py, r * 3.8);
        g.addColorStop(0, '#ffffff');
        g.addColorStop(0.35, draggingStar === i ? '#ffe680' : '#9eeeff');
        g.addColorStop(1, 'rgba(140,220,255,0)');
        ctx.fillStyle = g;
        ctx.beginPath(); ctx.arc(px, py, r * 3.8, 0, Math.PI * 2); ctx.fill();
        ctx.fillStyle = '#ffffff';
        ctx.beginPath(); ctx.arc(px, py, r * 0.65, 0, Math.PI * 2); ctx.fill();
      });

      if (completedFlash > 0) {
        completedFlash = Math.max(0, completedFlash - dt * 0.35);
        ctx.save();
        ctx.font = '600 22px "Microsoft YaHei UI", sans-serif';
        ctx.textAlign = 'center';
        ctx.fillStyle = `rgba(255,245,205,${Math.min(1, completedFlash * 1.4).toFixed(2)})`;
        ctx.shadowColor = '#66d9ff'; ctx.shadowBlur = 16;
        ctx.fillText(`✦ ${c.name} · ${c.subtitle} ✦`, W * 0.5, H * 0.42);
        ctx.restore();
      }
    } else if (mode === 'tidepool') {
      // Oscillating tide wave physics
      wavePhase += dt * 0.92;
      prevWaveLevel = waveLevel;
      waveLevel = 0.69 + Math.sin(wavePhase) * 0.14; // recedes to 0.55, surges to 0.83
      const surfEnergy=.73+.21*Math.cos(wavePhase);

      // Bioluminescent plankton trails (蓝眼泪)
      for (let i = bioTrails.length - 1; i >= 0; i--) {
        const b = bioTrails[i];
        b.life += dt;
        if (b.life >= b.maxLife) { bioTrails.splice(i, 1); continue; }
        const a = (1 - b.life / b.maxLife) * 0.55;
        const g = ctx.createRadialGradient(b.x, b.y, 1, b.x, b.y, b.r * 1.8);
        g.addColorStop(0, `rgba(110,245,255,${a.toFixed(2)})`);
        g.addColorStop(1, 'rgba(30,140,255,0)');
        ctx.fillStyle = g;
        ctx.beginPath(); ctx.arc(b.x, b.y, b.r * 1.8, 0, Math.PI * 2); ctx.fill();
      }

      drawSurf??=breaker();
      drawSurf(ctx,W,H,waveLevel,wavePhase,surfEnergy,true);

      // Spawn new tide-pool treasures periodically
      tideSpawnTimer += dt;
      if (tideSpawnTimer > 2.4) {
        tideSpawnTimer = 0;
        spawnTideItem();
      }

      // Update & draw tide items
      for (let i = tideItems.length - 1; i >= 0; i--) {
        const it = tideItems[i];
        it.life += dt;
        if (it.life >= it.maxLife) { tideItems.splice(i, 1); continue; }
        const ix = it.nx * W, iy = it.ny * H;
        const wet = it.ny < waterAt(it.nx);
        const pulse = 0.65 + 0.35 * Math.sin(now * 0.005 + it.pulse);

        ctx.save();
        ctx.globalAlpha = (wet ? 0.32 : 1) * it.revealAlpha;
        if (it.relic.kind === 'dig') {
          // Bubbling sand ring
          ctx.strokeStyle = it.relic.color;
          ctx.lineWidth = 2;
          ctx.beginPath(); ctx.arc(ix, iy, 10 + pulse * 8, 0, Math.PI * 2); ctx.stroke();
          ctx.fillStyle = '#ffffff';
          ctx.beginPath(); ctx.arc(ix - 4, iy - 3, 2.5, 0, Math.PI * 2); ctx.arc(ix + 5, iy + 2, 2, 0, Math.PI * 2); ctx.fill();
        } else {
          // Ink silhouettes stay readable against both moonlight and whitecaps.
          ctx.translate(ix,iy);ctx.rotate(Math.sin(it.pulse)*.45);
          ctx.fillStyle=it.relic.color;ctx.strokeStyle='#253b46';ctx.lineWidth=1.25;
          const id=it.relic.id;
          ctx.beginPath();
          if(id==='r_mica'){
            ctx.moveTo(-4,10);ctx.bezierCurveTo(-34,-14,-5,-14,0,-14);
            ctx.bezierCurveTo(8,-16,32,-10,4,10);ctx.closePath();
            ctx.fill();ctx.stroke();
            for(let x=-12;x<=12;x+=6){
              ctx.beginPath();ctx.moveTo(0,9);ctx.lineTo(x,-12+Math.abs(x)*.38);ctx.stroke();
            }
          }else if(id==='r_coral_twig'){
            ctx.strokeStyle=it.relic.color;ctx.lineWidth=4;ctx.lineCap='round';
            ctx.moveTo(0,12);ctx.lineTo(-3,-10);ctx.moveTo(-1,4);ctx.lineTo(9,-3);ctx.lineTo(10,-12);
            ctx.moveTo(-2,-1);ctx.lineTo(-11,-5);ctx.lineTo(-12,-11);ctx.stroke();
          }else{
            const flat=id==='r_pebble'||id==='r_aqua';
            ctx.ellipse(0,0,14,flat?8:13,0,0,Math.PI*2);ctx.fill();ctx.stroke();
            ctx.beginPath();
            if(id==='r_spiral'){
              for(let a=0;a<14;a+=.24)ctx.lineTo(.78*a*Math.cos(a),.78*a*Math.sin(a));
            }else if(id==='r_sand_dollar'){
              for(let a=0;a<6;a++){ctx.moveTo(0,0);ctx.lineTo(8*Math.cos(a*1.257),8*Math.sin(a*1.257));}
            }else ctx.ellipse(0,0,10,5,0,3.5,5);
            ctx.stroke();
          }
          ctx.fillStyle='rgba(255,254,229,'+pulse+')';ctx.fillRect(-6,-6,4,1.5);
        }
        ctx.restore();
      }

      // Active digging mechanic with wave-splash risk!
      if (diggingItem && pointer.down) {
        const ix = diggingItem.nx * W, iy = diggingItem.ny * H;
        if (diggingItem.ny + .035 < waterAt(diggingItem.nx) && digProgress<.55) {
          // Splashed by incoming wave!
          diggingItem = null; digProgress = 0; syncHud();
          disturb(pointer.x / W, pointer.y / H, 1.1);
          spawnSparkBurst(ix, iy, '#c8f4ff', 22, 140);
          playTone(196, 0.4, 0.07, 'triangle');
          tipEl.textContent = '等这阵浪退下去，再按住气泡。连击还在。';
          say('晚了一步。裤脚湿了吧？', '＞＜');
        } else {
          digProgress += dt * 1.85;
          ctx.save();
          ctx.strokeStyle = '#ffe985';
          ctx.lineWidth = 4;
          ctx.beginPath();
          ctx.arc(ix, iy, 26, -Math.PI / 2, -Math.PI / 2 + Math.PI * 2 * Math.min(1, digProgress));
          ctx.stroke();
          ctx.restore();
          if (digProgress >= 1) {
            const idx = tideItems.indexOf(diggingItem);
            if (idx >= 0) tideItems.splice(idx, 1);
            const r = diggingItem.relic;
            diggingItem = null; digProgress = 0;
            collectRelic(r, ix, iy);
          }
        }
      }
    } else if (mode === 'lighthouse') {
      // Volumetric Lighthouse Beam from exact lighthouse lantern (0.157, 0.284)
      const [lx,ly]=lantern();
      if(encounterStage==='reply')flashTimer=Math.max(0,flashTimer-dt);
      const strength=encounterStage==='reply'&&flashTimer>0?1:beamIntensity;
      const len = Math.max(W, H) * 1.15;
      const spread=beamPulsing?.098:.061;
      ctx.save();
      ctx.translate(lx,ly);
      ctx.rotate(beamAngle);
      // Feather the shaft with nested low-opacity strokes instead of a solid cone.
      const bg=ctx.createLinearGradient(0,0,len,0);
      bg.addColorStop(0,'rgba(255,237,191,.095)');
      bg.addColorStop(.42,'rgba(246,227,188,.042)');
      bg.addColorStop(.83,'rgba(220,221,204,0)');
      ctx.fillStyle=bg;
      ctx.globalAlpha=strength;
      for(let i=1;i<=12;i++){
        const r=len*spread*i/9;
        ctx.beginPath();ctx.moveTo(0,-2);ctx.lineTo(len,-r);ctx.lineTo(len,r);ctx.lineTo(0,2);ctx.fill();
      }
      ctx.restore();

      // Encounter target logic
      if (curEncounter) {
        const ex = encounterPos.x * W, ey = encounterPos.y * H;
        const targetAng = Math.atan2(ey - ly, ex - lx);
        const angDiff = Math.abs(Math.atan2(Math.sin(beamAngle - targetAng), Math.cos(beamAngle - targetAng)));
        const illuminated = aimed&&angDiff<.104;

        if (encounterStage === 'search') {
          // Subtle distant glint even before locked
          const glint = illuminated ? 0.95 : 0.58 + 0.21 * Math.sin(now * 0.004);
          ctx.fillStyle='#ffe6a9';
          for(let row=0;row<6;row++){
            const width=(10-row)*(.6+.38*Math.sin(row*81+now*.004));
            ctx.fillRect(ex-width/2+Math.sin(row+now*.003)*2,ey+4+row*2,width,1);
          }
          ctx.fillRect(ex-2,ey-3,4,4);
          const eg = ctx.createRadialGradient(ex, ey, 2, ex, ey, illuminated ? 34 : 14);
          eg.addColorStop(0, `rgba(255,240,185,${glint.toFixed(2)})`);
          eg.addColorStop(1, 'rgba(140,220,255,0)');
          ctx.fillStyle = eg;
          ctx.beginPath(); ctx.arc(ex, ey, illuminated ? 34 : 14, 0, Math.PI * 2); ctx.fill();

          if (illuminated) {
            encounterLock += dt * 2.6;
            ctx.strokeStyle = '#ffe680'; ctx.lineWidth = 2.5;
            ctx.beginPath(); ctx.arc(ex, ey, 24, -Math.PI / 2, -Math.PI / 2 + Math.PI * 2 * Math.min(1, encounterLock)); ctx.stroke();
            if (encounterLock >= 1) {
              if (curEncounter.pattern) {
                encounterStage = 'listen';
                patternQueue = [...curEncounter.pattern];
                flashTimer = 0.5;
                tipEl.textContent = `发现「${curEncounter.name}」！听完灯号，跟我一起回信。`;
              } else {
                completeEncounter();
              }
            }
          } else {
            encounterLock = Math.max(0, encounterLock - dt * 0.4);
          }
        } else if (encounterStage === 'listen') {
          flashTimer -= dt;
          if(flashTimer>.38&&patternQueue.length<curEncounter.pattern.length){
            ctx.fillStyle='#fff1c4';ctx.beginPath();ctx.arc(ex,ey,4,0,Math.PI*2);ctx.fill();
            ctx.fillRect(ex-7,ey+9,14,1);ctx.fillRect(ex-4,ey+13,8,1);
          }
          if (flashTimer <= 0) {
            if (patternQueue.length) {
              const beat = patternQueue.shift();
              flashTimer = beat ? 1.05 : 0.65;
              tipEl.textContent=curEncounter.name+'　'+curEncounter.pattern.slice(0,curEncounter.pattern.length-patternQueue.length).map(b=>b?'长':'短').join('　');
              playTone(beat ? 392 : 523.25, beat ? 0.55 : 0.22, 0.07);
            } else {
              encounterStage = 'reply';
              replyInput = [];
              keys.hidden=false;beats();
            }
          }
        } else if (encounterStage === 'spectacle') {
          spectacleTimer -= dt;
          // Draw bespoke atmospheric spectacle!
          const p = 1 - Math.max(0, spectacleTimer / 4.2);
          ctx.save();
          if (curEncounter.id === 'enc_whale') {
            // Breaching whale arc
            const wx = ex + (p - 0.5) * 140;
            const wy = ey - Math.sin(p * Math.PI) * 90;
            ctx.fillStyle = 'rgba(190,235,255,0.85)';
            ctx.shadowColor = '#7ce8ff'; ctx.shadowBlur = 18;
            ctx.beginPath();
            ctx.ellipse(wx, wy, 36, 13, (p - 0.5) * 1.4, 0, Math.PI * 2);
            ctx.fill();
          } else if (curEncounter.id === 'enc_aurora') {
            // Shimmering aurora curtain across sky
            const ag = ctx.createLinearGradient(0, H * 0.06, 0, horizonY);
            ag.addColorStop(0, 'rgba(90,255,190,0)');
            ag.addColorStop(0.5, `rgba(90,255,195,${(Math.sin(p * Math.PI) * 0.28).toFixed(2)})`);
            ag.addColorStop(1, 'rgba(130,110,255,0)');
            ctx.fillStyle = ag;
            ctx.fillRect(0, H * 0.06, W, horizonY - H * 0.06);
          } else {
            // Glowing drifting lanterns / jellyfish bloom
            for (let k = 0; k < 7; k++) {
              const jx = ex + Math.sin(k * 1.7 + p * 3) * 85;
              const jy = ey - p * 95 - k * 14;
              const jg = ctx.createRadialGradient(jx, jy, 1, jx, jy, 16);
              jg.addColorStop(0, '#fff7cc'); jg.addColorStop(0.5, '#7de8ff88'); jg.addColorStop(1, 'rgba(125,232,255,0)');
              ctx.fillStyle = jg;
              ctx.beginPath(); ctx.arc(jx, jy, 16, 0, Math.PI * 2); ctx.fill();
            }
          }
          ctx.restore();
          if (spectacleTimer <= 0) spawnEncounter();
        }
      }
    }

    // Local interaction sparks
    for (let i = particles.length - 1; i >= 0; i--) {
      const pt = particles[i];
      pt.life += dt;
      if (pt.life >= pt.maxLife) { particles.splice(i, 1); continue; }
      pt.vy += pt.gravity * dt;
      pt.x += pt.vx * dt;
      pt.y += pt.vy * dt;
      const a = 1 - pt.life / pt.maxLife;
      ctx.fillStyle = pt.color;
      ctx.globalAlpha = a;
      ctx.beginPath(); ctx.arc(pt.x, pt.y, pt.size * a, 0, Math.PI * 2); ctx.fill();
    }
    ctx.globalAlpha = 1;

    rafId = requestAnimationFrame(tick);
  }

  return {
    spawnMeteor,
    triggerMeteorShower,
    enterMode,
    openJournal,
    dispose() {
      cancelAnimationFrame(rafId);
      clearTimeout(toastTimer);
      ro.disconnect();
      canvas.remove();
      hud.remove();
      toast.remove();
    }
  };
}
