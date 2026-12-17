'use strict';
window.Tide=(()=>{
  const $=selector=>document.querySelector(selector);
  const make=(tag,name,text)=>{
    const node=document.createElement(tag);
    if(name)node.className=name;
    if(text)node.textContent=text;
    return node;
  };
  const get=(key,fallback)=>{try{return JSON.parse(localStorage.getItem('tide:'+key))??fallback;}catch{return fallback;}};
  const put=(key,value)=>{try{localStorage.setItem('tide:'+key,JSON.stringify(value));return true;}catch{return false;}};
  const stage=()=>$('#stageFrame')?.contentWindow?.PhysioStudio?.avatar;
  // Keep a small shared history across scene changes. When a pool runs
  // out, reopen older choices in random order, keeping the newest out.
  let recent=[];
  try{
    const saved=JSON.parse(sessionStorage.getItem('tide:recent-lines'));
    if(Array.isArray(saved))recent=saved.slice(-18);
  }catch{}
  function pick(lines){
    const pool=[...new Set(lines.filter(Boolean))];
    if(!pool.length)return;
    let choices=pool.filter(s=>!recent.includes(s));
    if(!choices.length){
      const heard=recent.filter(s=>pool.includes(s));
      choices=heard.slice(0,Math.max(1,Math.ceil(pool.length/2)));
    }
    const text=choices[Math.floor(Math.random()*choices.length)];
    recent=recent.filter(s=>s!==text).slice(-17);
    recent.push(text);
    try{sessionStorage.setItem('tide:recent-lines',JSON.stringify(recent));}catch{}
    return text;
  }
  const touches={
    forehead:['刘海又翘起来了。','发卡歪了没？','刚梳好的，轻点。','再往左一点。'],
    cheek:['这边有东西？','痒，别挠。','手指怎么这么凉。','我刚咬到这边了。'],
    shoulder:['叫我？','吓我一跳。','这边正好有点酸。','我还以为是衣带滑了。'],
    hair:['慢点，底下有个结。','是不是勾到你了？','那一绺总是卷回来。','别拽，我自己解。'],
    shy:['好，换我戳你。','这边不给碰了。','你还真戳上瘾了。','我躲开总行了吧。','等会儿，耳朵都热了。'],
    stroke:['就这个力道。','我眯一会儿。','手先别拿走。','有点困了。']
  };
  function touchLine(zone){
    if(!Object.hasOwn(touches,zone))return;
    const {air,light}=document.documentElement.dataset;
    const detail=zone==='hair'?{rain:'沾了雨，梳不开了。',snow:'头发上还有雪吗？'}[air]:
      zone==='stroke'?{dawn:'再睡五分钟。',day:'午觉就差个枕头了。',sunset:'太阳晒得头顶暖暖的。',night:'再摸我真睡了。'}[light]:
      zone==='cheek'&&air==='snow'?'手比我的脸还冰。':'';
    return pick([...touches[zone],detail]);
  }
  let panel,more,dialog;
  function closeMenu(){
    if(!panel)return;
    more.setAttribute('aria-expanded','false');
    panel.hidden=true;
  }
  function openDialog(title){
    closeMenu();
    dialog?.close();
    const opener=document.activeElement;
    const d=dialog=make('dialog','tide-sheet');
    d.setAttribute('aria-label',title);
    const close=make('button','sheet-x','×');
    close.setAttribute('aria-label','关闭');
    close.onclick=()=>d.close();
    d.append(close,make('h2','',title));
    d.onclose=()=>{
      d.remove();if(dialog!==d)return;
      dialog=null;
      const back=opener?.closest?.('#expandedNav')?more:opener;
      if(back?.isConnected&&!document.querySelector('dialog[open]'))back.focus({preventScroll:true});
    };
    d.onclick=e=>{
      const r=d.getBoundingClientRect();
      if(e.target===d && (e.clientX<r.left||e.clientX>r.right||e.clientY<r.top||e.clientY>r.bottom))d.close();
    };
    (document.fullscreenElement || document.body).append(d);
    d.showModal();
    return d;
  }
  function menu(nav,button,items){
    more=button;
    panel=make('section','tide-menu');
    panel.id='expandedNav';
    panel.setAttribute('aria-label','更多功能');
    more.setAttribute('aria-controls',panel.id);
    closeMenu();
    const icons={
      overview:'M3 4h18v16H3zM3 10h18M10 10v10',
      timeline:'M6 3v18M9 6h10M9 12h6M9 18h10',
      wardrobe:'M9 4q3 6 6 0l7 4-3 5-2-1v8H7v-8l-2 1-3-5Z',
      qzone:'M4 4h16v13H10l-6 4ZM8 9h8m-8 4h4',
      diary:'M6 3h13v18H6a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2ZM9 3v18m3-13h4',
      album:'M3 4h18v16H3ZM4 18l6-7 4 5 3-3 4 5M15 8h1',
      日常小事:'M12 20 4 12C-2 5 8 1 12 8 16 1 26 5 20 12Z',
      海边相册:'M3 7h5l2-3h4l2 3h5v13H3ZM16 13a4 4 0 1 1-8 0 4 4 0 1 1 8 0Z',
      海边回忆:'M2 13q3-3 7 0t7 0 6 0M2 18q3-3 7 0t7 0 6 0M7 9a5 5 0 0 1 10 0',
      physio:'M2 12h5l3-8 4 16 3-8h5',life:'M4 19V9m8 10V4m8 15v-6',
      console:'M3 4h18v16H3ZM7 9l3 3-3 3m6 0h4',
      天气与光线:'M7 18a4 4 0 0 1 0-8 6 6 0 0 1 12 1 3.5 3.5 0 1 1 0 7Z',
      提醒与陪伴:'M4 17h16l-2-4V9a6 6 0 1 0-12 0v4ZM10 20q2 2 4 0',
      about:'M21 12a9 9 0 1 1-18 0 9 9 0 0 1 18 0ZM12 11v5m0-9v.5'
    };
    const group=(name,list)=>{
      const area=make('div','menu-area');
      area.append(make('strong','',name));
      for(const k of list){
        const item=items.find(x=>x.key===k);
        const b=make('button','',item?.name || k);
        if(item)b.dataset.k=k;
        else if(k==='设置')b.dataset.k='settings';
        const ns='http://www.w3.org/2000/svg',symbol=document.createElementNS(ns,'svg'),path=document.createElementNS(ns,'path');
        symbol.setAttribute('viewBox','0 0 24 24');symbol.setAttribute('aria-hidden','true');
        path.setAttribute('d',icons[k]||icons.about);symbol.append(path);b.prepend(symbol);
        b.onclick=()=>{
          closeMenu();
          if(item)location.hash='#/'+item.key;
          else if(k==='设置')location.hash='#/settings';
          else if(k==='天气与光线')weather();
          else if(k==='提醒与陪伴')window.tidePreferences();
          else if(k==='海边回忆')journal();
          else if(k==='日常小事')daybook();
          else album();
        };
        area.append(b);
      }
      panel.append(area);
    };
    group('角色生活',['overview','wardrobe','physio','life','qzone']);
    group('情感回忆',['timeline','diary','album','日常小事','海边相册','海边回忆']);
    group('系统服务',['设置','天气与光线','提醒与陪伴','console','about']);
    nav.append(panel);
    const reduced=matchMedia('(prefers-reduced-motion: reduce)');
    const ribbon=make('div','tide-ribbon');ribbon.setAttribute('aria-hidden','true');
    const svgNS='http://www.w3.org/2000/svg';
    for(let i=0;i<3;i++){
      const svg=document.createElementNS(svgNS,'svg');
      svg.setAttribute('viewBox','0 0 1200 64');svg.setAttribute('preserveAspectRatio','none');
      const path=document.createElementNS(svgNS,'path');
      const h=[34,47,26][i],bend=[35,-25,22][i];
      path.setAttribute('d','M0 '+h+' q150 '+bend+' 300 0 t300 0 t300 0 t300 0 V90 H0Z');
      svg.append(path);ribbon.append(svg);
    }
    nav.parentNode.prepend(ribbon);
    // One continuous horizon in the remaining space, outside the navigation hit targets.
    const coast=make('span','coast-etching');
    coast.setAttribute('aria-hidden','true');
    coast.innerHTML=`<svg viewBox="0 0 320 56" fill="none" stroke="currentColor" stroke-linejoin="round" stroke-linecap="round">
      <defs><linearGradient id="horizonBeam"><stop stop-color="currentColor" stop-opacity="0"/><stop offset="1" stop-color="currentColor" stop-opacity=".75"/></linearGradient></defs>
      <g class="etch-water">
        <path opacity=".5" d="M0 43q32-3 59 0t53 0 54 0 51 0 52 0 51 0M48 49h28m60-1h19m41 1h31m11 2h10"/>
        <path opacity=".72" d="M171 42l15-2 9-4 12 1 8-5 16 1 8 4 10 1 7 4 20 1M257 41l17-5 9 1 14-6 23 2"/>
        <path d="M218 33l2-15h6l2 15m-10-15h10m-9-6 4-3 4 3zM220 17v-5m6 5v-5M223 9V6m-16 30v-6l5-4 5 4m-11 0h10"/>
        <path class="beacon-fan" d="M55 2L223 14v2L55 34Z" stroke="none" fill="url(#horizonBeam)"/>
        <path class="etch-lit" d="M222 14h2v2h-2zM211 32h1v2h-1z"/>
        <g class="etch-sail"><path d="M71 38h23l-5 4H76zM83 16v20H72zM86 24l7 12h-7z"/><path opacity=".42" d="M72 45h16m-12 3h7"/></g>
        <path d="M117 16q4-1 7 3 2-4 7-4m5 9q3 0 5 2 2-3 5-3"/>
      </g>
      <g class="etch-home">
        <path opacity=".62" d="M8 45q54-9 95-3t93-2 124 4M41 46h57m97 1h72"/>
        <path d="M136 42V26l18-15 18 15v14m-41-11 23-19 23 19m-9-8v-8h5v12m-2 2h18l10 10h-25m20 0v3m-46 1V31h10v11M129 42h-19m7-1V28m-1 9q-12-2-5-12 7-12 12 0 6 10-4 12m103 5V25m-2 11q-12-2-5-16 7-13 13 0 9 16-4 16"/>
        <path class="etch-lit" d="M141 29h4v6h-4zM162 29h4v6h-4zM152 20h4v4h-4z"/>
        <path class="etch-smoke" d="M170 10q-2-2 3-4t3-4"/>
      </g>
      <g class="etch-stars">
        <path opacity=".65" d="M22 35l49-14 34 10 50-18 30 17 50 11 41-23 30 7m-151-12 2 25 28-8"/>
        <path class="etch-lit" d="m71 15 1 5 5 1-5 1-1 5-1-5-5-1 5-1zM185 24l1 5 5 1-5 1-1 5-1-5-5-1 5-1z"/>
        <g fill="currentColor"><circle cx="105" cy="31" r="2"/><circle cx="155" cy="13" r="2.2"/><circle cx="157" cy="38" r="1.4"/><circle cx="235" cy="41" r="1.7"/><circle cx="276" cy="18" r="2.2"/></g>
      </g>
    </svg>`;
    nav.append(coast);
    const highlight=make('span','nav-glide');
    highlight.setAttribute('aria-hidden','true');nav.append(highlight);
    let over;
    function target(b){
      if(!b)return;
      highlight.style.width=b.offsetWidth+'px';
      highlight.style.height=b.offsetHeight+'px';
      highlight.style.transform='translate3d('+b.offsetLeft+'px,'+b.offsetTop+'px,0)';
    }
    const restore=()=>{over=null;target(nav.querySelector('.on'));};
    new ResizeObserver(restore).observe(nav);
    new MutationObserver(()=>{if(!over)restore();}).observe(nav,{attributes:true,subtree:true,attributeFilter:['aria-current']});
    nav.addEventListener('pointerleave',restore);
    nav.addEventListener('focusout',restore);
    nav.addEventListener('focusin',e=>target(e.target.closest('.nav-item')));
    nav.addEventListener('pointermove',e=>{
      const b=e.target.closest('.nav-item');
      if(!b){if(over)restore();return;}
      if(over!==b){over=b;target(b);}
      const rect=b.getBoundingClientRect();
      highlight.style.setProperty('--spot',Math.round(e.clientX-rect.left)+'px');
    });
    nav.addEventListener('pointerdown',e=>{
      const b=e.target.closest('.nav-item');if(!b||e.button!==0)return;
      target(b);if(reduced.matches)return;
      const rect=b.getBoundingClientRect(), ripple=make('i','nav-wave');
      ripple.style.left=(e.clientX-rect.left)+'px';ripple.style.top=(e.clientY-rect.top)+'px';b.append(ripple);
      const anim=ripple.animate([{transform:'scale(.02)',opacity:.85},{transform:'scale(1)',opacity:0}],{duration:490,easing:'cubic-bezier(.2,.7,.3,1)'});
      anim.onfinish=anim.oncancel=()=>ripple.remove();
    });
    nav.addEventListener('pointercancel',restore);
    nav.addEventListener('click',e=>{
      const b=e.target.closest('.nav-item');if(!b||reduced.matches)return;
      b.querySelector('.ni')?.animate([{transform:'scale(.84)'},{transform:'scale(1.16) translateY(-2px)',offset:.48},{transform:'scale(1)'}],{duration:295,easing:'ease-out'});
    });
    nav.onkeydown=e=>{
      if(e.key==='Escape'&&!panel.hidden){
        e.preventDefault();closeMenu();more.focus();return;
      }
      const inside=panel.contains(e.target);
      if(e.target===more&&e.key==='ArrowDown'){
        e.preventDefault();if(panel.hidden)more.click();panel.querySelector('button').focus();return;
      }
      const keys=inside?['ArrowUp','ArrowDown']:['ArrowLeft','ArrowRight'];
      const dir=keys.indexOf(e.key);
      if(dir<0&&!['Home','End'].includes(e.key))return;
      const buttons=Array.from((inside?panel:nav).querySelectorAll(inside?'button':'.nav-item'));
      const pos=buttons.indexOf(e.target);if(pos<0)return;
      e.preventDefault();
      buttons[e.key==='Home'?0:e.key==='End'?buttons.length-1:(pos+(dir?1:-1)+buttons.length)%buttons.length].focus();
    };
    function position(){
      const rect=more.getBoundingClientRect();
      panel.style.top=($('#topbar').getBoundingClientRect().bottom+6)+'px';
      panel.style.right=Math.max(10,Math.min(innerWidth-panel.offsetWidth-12,innerWidth-rect.right-30))+'px';
    }
    more.onclick=()=>{
      if(!panel.hidden)return closeMenu();
      panel.hidden=false;
      position();
      more.setAttribute('aria-expanded','true');
      panel.querySelector('button').focus({preventScroll:true});
    };
    window.addEventListener('resize',()=>{if(!panel.hidden)position();});
    document.addEventListener('pointerdown',e=>{if(!panel.contains(e.target)&&!more.contains(e.target))closeMenu();},true);
    document.addEventListener('keydown',e=>{
      if(e.key==='Escape' && !panel.hidden){closeMenu();more.focus();}
    });
    nav.addEventListener('focusout',e=>{if(!nav.contains(e.relatedTarget))closeMenu();});
  }

  // Daylight follows the device clock. Weather lookup requires a city chosen by the user.
  let sky=get('sky',{light:'auto',weather:'clear'}),city=get('city',null),revision=0;
  const icon=make('button','tide-clock');
  icon.type='button';icon.onclick=weather;
  icon.title='天气与光线';
  $('#topbar').insertBefore(icon,$('.app-status'));
  const labels={dawn:'晨光',day:'晴昼',sunset:'落日',night:'月夜',rain:'雨',snow:'雪',cloud:'多云',clear:'晴'};
  function landscape(){
    const light=document.documentElement.dataset.light;
    return ['night','day','dawn'].includes(light)?'lighthouse-'+light+'.png':'lighthouse.png';
  }
  function syncSky(){
    const date=new Date(), hour=date.getHours();
    const season=['冬','春','夏','秋'][Math.floor((date.getMonth()+1)%12/3)];
    const [first,daytime,golden,dark]={冬:[6.5,8.5,16,18],春:[5.5,7.5,17.5,19.5],夏:[4.5,6.5,18.5,20.5],秋:[6,8,17,19]}[season];
    const at=hour+date.getMinutes()/60;
    const light=sky.light==='auto'?(at<first||at>=dark?'night':at<daytime?'dawn':at<golden?'day':'sunset'):sky.light;
    const air=city && Date.now()-city.updated<7200000?city.weather:sky.weather;
    const target=$('#stageFrame')?.contentDocument?.documentElement;
    for(const root of [document.documentElement,target,$('.house-frame')?.contentDocument?.documentElement]){
      if(!root)continue;
      if(root.dataset.manualLight!==sky.light)root.dataset.manualLight=sky.light;
      if(root.dataset.light!==light)root.dataset.light=light;
      if(root.dataset.air!==air)root.dataset.air=air;
      if(root.dataset.season!==season)root.dataset.season=season;
    }
    const captionMode='tide:caption:'+(['day','dawn'].includes(light)?'light':'dark')+':'+(matchMedia('(prefers-reduced-motion: reduce)').matches?'still':'flow');
    if(icon.dataset.tint!==captionMode){icon.dataset.tint=captionMode;window.chrome?.webview?.postMessage(captionMode);}

    const skyText=[season,labels[light],labels[air]].join(' · ');
    const info=city&&Date.now()-city.updated<7200000?city.name+' '+city.temp+'° · '+skyText:skyText;
    const clock=date.toTimeString().slice(0,5);
    icon.textContent=clock;icon.title=info+' · 天气与光线';
    icon.setAttribute('aria-label',clock+' '+icon.title);
    const caption=$('.shore-title small');
    if(caption)caption.textContent=skyText;
  }
  async function forecast(place,status){
    const id=++revision;
    try {
      const url='https://api.open-meteo.com/v1/forecast?latitude='+Number(place.latitude)+'&longitude='+Number(place.longitude)+'&current=weather_code,temperature_2m';
      const data=await (await fetch(url,{signal:AbortSignal.timeout(8000)})).json();
      if(id!==revision)return;
      const code=data.current.weather_code;
      if(!Number.isFinite(code))throw Error();
      city={...place,updated:Date.now(),temp:Math.round(data.current.temperature_2m),weather:
        ((code>=71&&code<=77)||code===85||code===86)?'snow':code>=51?'rain':code>=2?'cloud':'clear'};
      put('city',city);syncSky();
      if(status)status.textContent=city.name+' · '+city.temp+'° · '+labels[city.weather];
    }catch{
      if(status && id===revision)status.textContent='天气暂时没连上，可以手动选。';
    }
  }
  function weather(){
    const d=openDialog('天气与光线');
    d.classList.add('sky-sheet');
    const hero=make('div','sky-window'), live=make('strong',''),sub=make('span',''),modeTag=make('i','tu-sky-mode');
    hero.append(make('div','sky-back'),make('div','weather-layer'),modeTag,sub,live);
    d.append(hero);
    function refresh(){
      const {air,light,season}=document.documentElement.dataset;
      const synced=city&&Date.now()-city.updated<7200000;
      modeTag.textContent=synced?'城市实况同步':'手动环境设定';
      sub.textContent=(synced?city.name:season+'日海岸')+'  ·  '+labels[light];
      live.textContent=(synced?city.temp+'°  ':'')+labels[air];
    }
    refresh();
    const observe=new MutationObserver(refresh);
    observe.observe(document.documentElement,{attributes:true,attributeFilter:['data-air','data-light','data-season']});
    d.addEventListener('close',()=>observe.disconnect(),{once:true});
    for(const [name,k,values] of [['光线','light',['auto','dawn','day','sunset','night']],['天气','weather',['clear','cloud','rain','snow']]]){
      const row=make('div','tide-choices');
      d.append(make('h3','',name),row);
      for(const v of values){
        const b=make('button','',labels[v] || '跟随时间');
        if(k==='weather'){
          const paths={clear:'M7 12a5 5 0 1 0 10 0a5 5 0 1 0-10 0 M12 1v2m0 18v2M1 12h2m18 0h2M4 4l2 2m12 12 2 2M4 20l2-2M18 6l2-2',snow:'M12 2v20M3 7l18 10M3 17 21 7M9 4l3 3 3-3M9 20l3-3 3 3',cloud:'M6 18a5 5 0 0 1 0-10 6 6 0 0 1 12 2 4 4 0 0 1 0 8Z',rain:'M6 14a4 4 0 0 1 0-8 6 6 0 0 1 12 2 3 3 0 0 1 0 6ZM8 17l-1 3m6-3-1 5m6-5-1 3'};
          b.insertAdjacentHTML('afterbegin','<svg aria-hidden="true" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.6" stroke-linecap="round"><path d="'+paths[v]+'"/></svg>');
        }
        b.setAttribute('aria-pressed',String(sky[k]===v && !(k==='weather'&&city)));
        b.onclick=()=>{
          if(k==='weather'){revision++;city=null;put('city',null);status.textContent='已切换为手动天气';}
          sky[k]=v;put('sky',sky);syncSky();refresh();
          for(const el of row.children)el.setAttribute('aria-pressed',String(el===b));
        };
        row.append(b);
      }
    }
    const form=make('form','tide-choices');
    const input=make('input');input.placeholder='输入城市名';input.maxLength=48;input.required=true;
    const status=make('p','sheet-note',city?city.name+' · '+labels[city.weather]:'选择城市后每小时更新。手动选择天气可关闭同步。');
    const credit=make('a','sheet-note','天气数据来自 Open-Meteo');
    credit.href='https://open-meteo.com/';credit.target='_blank';credit.rel='noopener';
    form.append(input,make('button','','查找'));
    d.append(make('h3','','同步城市天气'),form,status,credit);
    form.onsubmit=async e=>{
      e.preventDefault();
      const id=++revision;
      status.textContent='正在查找…';
      try {
        const data=await (await fetch('https://geocoding-api.open-meteo.com/v1/search?language=zh&count=4&name='+encodeURIComponent(input.value.trim()),{signal:AbortSignal.timeout(8000)})).json();
        if(id!==revision||!d.open)return;
        status.textContent=data.results?.length?'':'没有找到，试试附近的城市。';
        for(const {name,latitude,longitude,admin1,country} of data.results||[]){
          const b=make('button','place-choice',[name,admin1,country].filter(Boolean).join(' · '));
          b.onclick=()=>{status.textContent='正在同步…'; d.querySelectorAll('.tide-choices')[1].querySelectorAll('button').forEach(el=>el.setAttribute('aria-pressed','false'));void forecast({name,latitude,longitude},status).then(refresh);};
          status.append(b);
        }
      }catch{if(id===revision)status.textContent='暂时无法查询城市，请稍后再试。';}
    };
  }
  let lastCheck=0;
  function tick(){
    if(document.hidden)return;
    syncSky();
    if(city && Date.now()-city.updated>=3600000 && Date.now()-lastCheck>900000){lastCheck=Date.now();void forecast(city);}
  }
  tick();setInterval(tick,30000);
  document.addEventListener('visibilitychange',tick);

  const history=get('moments',[]);
  const memories=Array.isArray(history)?history.filter(x=>Number.isFinite(x?.at)):[];
  let current=null;
  const names={passage:'两个人的灯塔',shell:'捡贝壳',skip:'打水漂',photo:'拍合照',wave:'追浪花',wish:'看流星许愿',quiet:'静静看海',sand:'沙滩画画'};
  function remember(kind,details={}){
    if(details.tripId){
      const latest=get('moments',memories);
      if(Array.isArray(latest))memories.splice(0,memories.length,...latest.filter(x=>Number.isFinite(x?.at)).slice(0,365));
      if(memories.some(m=>m.tripId===details.tripId))return true;
    }
    const entry={kind,at:Date.now(),...details};
    const updated=[entry,...memories.slice(0,364)];
    const saved=put('moments',updated);
    if(!saved&&kind==='passage')return false;
    current=entry;
    memories.splice(0,memories.length,...updated);
    window.StageCues?.note(kind,details);
    return true;
  }
  const everyday={
    petal:['接住了一片花瓣',/接住.*花瓣|花瓣书签/],bloom:['花圃里的花开了',/开花|花开/],
    tree:['在花树下看落花',/花树|落花|花瓣|樱花/],swing:['一起荡秋千',/秋千/],
    lamp:['一起摆弄庭院灯',/庭院灯|花园的灯/],water:['给花圃浇水',/浇水|浇花|花圃/],
    sip:['你给她倒了水',/倒水|喝水/],pet:['你揉了揉她的头发',/摸头|揉头/],
    feed:['你给她分了吃的',/喂饭|喂你|分吃/],play:['一起猜拳',/猜拳|石头剪刀布/],
    look:['一起选好一套搭配',/穿搭|搭配|衣柜/]
  };
  const days=get('days',[]);
  const notes=Array.isArray(days)?days.filter(x=>Number.isFinite(x?.at)&&Object.hasOwn(everyday,x.id)):[];
  function rememberDay(id){
    const at=Date.now();
    if(!Object.hasOwn(everyday,id)||notes.some(n=>n.id===id&&at-n.at<600000))return;
    notes.unshift({id,at});notes.splice(730);put('days',notes);
  }
  function daybook(){
    const d=openDialog('日常小事');
    d.classList.add('tu-daybook');
    d.append(make('p','sheet-note','存在这台设备上。聊天聊到时，只带上相关的一件小事和时间。'));
    const empty=make('p','sheet-note','还没有记下小事。');
    if(!notes.length)d.append(empty);
    for(const n of notes){
      const row=make('div','bay-entry'),forget=make('button','','移除');
      forget.onclick=()=>{notes.splice(notes.indexOf(n),1);put('days',notes);row.remove();if(!notes.length)d.append(empty);};
      row.append(make('time','',new Date(n.at).toLocaleDateString()),make('b','',everyday[n.id][0]),forget);d.append(row);
    }
  }
  function recall(text){
    if(/别提|不想聊|别再|不要提|忘了这事|别记|换个话题/.test(text))return;
    const here=document.body.classList.contains('sea-mode'),now=Date.now();
    const kind=/夜航|两个人的灯塔|灯号|送信返航/.test(text)?'passage':/贝壳|海螺|云母贝|海蓝贝|日光贝|紫蝶贝|薄荷贝/.test(text)?'shell':/水漂|几跳/.test(text)?'skip':/合照|海边拍/.test(text)?'photo':/沙画|沙上|沙滩/.test(text)?'sand':/流星|许愿|愿望/.test(text)?'wish':/躲浪|追浪|浪花/.test(text)?'wave':/安静看海|静静看海/.test(text)?'quiet':null;
    const explicit=kind || /看海|灯塔湾|海边/.test(text);
    let item;
    if(explicit){
      const midnight=new Date().setHours(0,0,0,0);
      const offset=/前天/.test(text)?2:/昨天/.test(text)?1:/今天/.test(text)?0:null;
      item=memories.find(x=>(!kind || x.kind===kind) && (offset===null ||
        (x.at>=midnight-offset*86400000 && x.at<midnight+(1-offset)*86400000)));
    }else if(here)item=current;
    else if(/^(?:有点无聊|聊点什么|周末去哪|想出去玩|想听你讲故事|想做点什么|我们玩什么|想去哪里玩)[？?。！啊呀呢]*$/.test(text) &&
        now-get('lastAside',0)>2*86400000){
      item=memories.find(x=>now-x.at>36*3600000 && now-x.at<30*86400000);
      if(item)put('lastAside',now);
    }
    if(!item&&!here&&!explicit&&!/不要|难过|正事|难受|别闹|烦|生气|累了|停止/.test(text)){
      const match=Object.keys(everyday).find(k=>everyday[k][1].test(text));
      const yard=/花园|院子/.test(text);
      const aside=!match&&!yard&&/^(?:我回来了|随便聊聊|有点无聊|说点什么|聊会儿天)[呀啊啦～~！。？?]*$/.test(text)&&now-get('lastAside',0)>2*86400000;
      if(match||yard||aside){
        const offset=/前天/.test(text)?2:/昨天/.test(text)?1:/今天/.test(text)?0:null;
        const midnight=new Date().setHours(0,0,0,0);
        const n=notes.find(x=>(match?match===x.id:yard?['tree','water','lamp','swing'].includes(x.id):now-x.at>86400000&&now-x.at<30*86400000)&&
          (offset===null||x.at>=midnight-offset*86400000&&x.at<midnight+(1-offset)*86400000));
        if(n){if(aside)put('lastAside',now);return {dayEvent:n.id,at:n.at};}
      }
    }
    if(!item)return here?{kind:'sea',here}:undefined;
    const {kind:k,at,mine,hers,gift,picked,kept,safe,light,herWish}=item;
    return {kind:k,at,signal:item.signal,route:item.route,turns:item.turns,mine,hers,gift,picked,kept,safe,light,herWish,here:here&&item===current};
  }
  function journal(){
    const d=openDialog('我们的灯塔湾');
    d.classList.add('tu-seaside-journal');
    d.append(make('p','sheet-note','按时间倒序，记着一起在海边做过的事。'));
    if(!memories.length)d.append(make('p','sheet-note','还没有海边回忆。'));
    for(const m of memories){
      const row=make('div','bay-entry');
      const detail=m.kind==='passage'?m.turns+' 拍 · '+m.signal+'　'+m.route:m.kind==='skip'?'你 '+m.mine+' 跳 · 她 '+m.hers+' 跳':
        m.gift?'小鱼丸送你一枚'+m.gift:m.picked?'你挑了'+m.picked+'，她留了'+m.kept:
        m.kind==='wave' && typeof m.safe==='boolean'?(m.safe?'一起躲过去了':'浪花追上了你们'):'';
      row.append(make('time','',new Date(m.at).toLocaleDateString()),make('b','',m.kind==='passage'&&m.title?m.title:names[m.kind]||'看海'),make('span','',detail));
      if(m.kind==='passage'){
        row.classList.add('passage-card');
        const replay=make('button','','回看航线');
        const log=make('output');
        const points=m.route.split(' → ');
        let step=0;
        replay.onclick=()=>{
          log.textContent=(step?'第 '+step+' 拍':'出港')+' · '+points[step];
          step=(step+1)%points.length;
          replay.textContent=step?'下一拍':'重新回看';
        };
        row.append(replay,log);
      }
      d.append(row);
    }
  }
  function gallery(){
    return new Promise((resolve,reject)=>{
      const req=indexedDB.open('tide-photos',1);
      req.onupgradeneeded=()=>req.result.createObjectStore('shore',{autoIncrement:true});
      req.onsuccess=()=>resolve(req.result);req.onerror=()=>reject(req.error);
    });
  }
  async function savePhoto(blob){
    const db=await gallery();
    try{await new Promise((resolve,reject)=>{
      const tx=db.transaction('shore','readwrite');
      tx.oncomplete=resolve;tx.onabort=()=>reject(tx.error);
      tx.objectStore('shore').add({at:Date.now(),blob});
    });}finally{db.close();}
    return true;
  }
  async function album(){
    const d=openDialog('海边相册'),photos=[];
    d.classList.add('tu-seaside-album');
    const status=make('p','sheet-note','正在翻开相册…');
    const grid=make('div','shore-photos');
    d.append(status,grid);
    let viewer;
    d.addEventListener('close',()=>{
      viewer?.close();
      photos.forEach(photo=>URL.revokeObjectURL(photo.src));
    },{once:true});
    try{
      const db=await gallery();
      const req=db.transaction('shore').objectStore('shore').openCursor(null,'prev');
      req.onerror=()=>{db.close();status.textContent='照片读取失败。';};
      req.onsuccess=()=>{
        const cursor=req.result;
        if(!cursor || !d.open){
          status.textContent=photos.length ? photos.length+' 张合照 · 仅保存在这台设备上' : '还没有在灯塔湾拍过合照。';
          db.close();return;
        }
        const {at,blob}=cursor.value;
        const src=URL.createObjectURL(blob),date=new Date(at);
        const day=date.toLocaleDateString('sv-SE').replaceAll('-',' / ');
        const hm=date.toLocaleTimeString('zh-CN',{hour:'2-digit',minute:'2-digit',hourCycle:'h23'});
        const caption=day+'  '+hm,download='灯塔湾-'+at+'.jpg';
        const index=photos.push({src,caption,download})-1;
        const print=make('figure','shore-print'),preview=make('button','shore-preview');
        const img=make('img'),link=make('a','','另存'),cap=make('figcaption');
        img.loading=index>1?'lazy':'eager';img.decoding='async';img.src=src;img.alt='灯塔湾合照';
        link.href=src;link.download=download;
        link.setAttribute('aria-label','另存 '+caption+' 的合照');
        preview.setAttribute('aria-label','查看 '+caption+' 的合照');
        preview.onclick=()=>{viewer=lightbox(null,null,photos,index);};
        preview.append(img);
        const time=make('time','',day);
        time.append(make('span','',hm));
        cap.append(time,link);
        print.append(preview,cap);grid.append(print);
        cursor.continue();
      };
    }catch{status.textContent='这台设备暂时无法打开本地相册。';}
  }
  return {pick,touchLine,resetSky(){revision++;city=null;sky={light:"auto",weather:"clear"};syncSky();},menu,closeMenu,syncSky,landscape,weather,openDialog,stage,remember,rememberDay,recall,journal,album,savePhoto,
    leave(){current=null;dialog?.close();this.voice?.leave();}};
})();

