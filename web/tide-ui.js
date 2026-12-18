'use strict';
const TideUI=(()=>{
  const $=id=>document.getElementById(id);
  const button=(label,run,kind='secondary')=>{
    const b=el('button','tu-control tu-'+kind,label);
    b.type='button'; b.onclick=run;return b;
  };
  function read(k,fallback=[]){
    try{return JSON.parse(localStorage.getItem('tide.ui.'+k))??fallback;}catch{return fallback;}
  }
  function save(k,value){
    try{localStorage.setItem('tide.ui.'+k,JSON.stringify(value));}catch{}
  }
  function remember(k,id){save(k,[id,...read(k).filter(x=>x!==id)].slice(0,12));}
  let homeTimer,weatherObserver,drawer,restoreFocus,dispose,playing,pending,serial=0,captureTimer;
  const reducedUI=matchMedia('(prefers-reduced-motion: reduce)');
  let entrance;
  reducedUI.addEventListener('change',()=>entrance?.cancel());
  function reveal(node){
    entrance?.cancel();
    if(reducedUI.matches || !node?.animate)return;
    entrance=node.animate([{opacity:.65,translate:'0 8px'},{opacity:1,translate:'0 0'}],
      {duration:200,easing:'cubic-bezier(.2,.8,.24,1)'});
  }
  function close(focus=true){
    if(!drawer)return;
    dispose?.();dispose=null;drawer.remove();drawer=null;
    document.body.classList.remove('tu-open');
    if(focus)restoreFocus?.focus({preventScroll:true});
  }
  function leave(){outfitSaving=false;cancelFitting();refreshFitting=null;clearTimeout(captureTimer);pending=playing=null;clearInterval(homeTimer);weatherObserver?.disconnect();close(false);$('tu-dev')?.close();}
  function schedule(day){
    return String(day||'').replace(/^\s*\[[^\]]+\]\s*/,'').replace(/被问到就说具体一点，没被问就别念日程。$/,'').trim();
  }
  function home(){
    head('首页','',false);actions.replaceChildren();
    const hero=el('section','tu-home');
    hero.innerHTML='<div class="tu-almanac"><time></time><span></span></div>'+
      '<div class="tu-greeting"><h2>小鱼丸</h2><p role="status">正在读取近况…</p><div class="tu-day"></div>'+
      '<div class="tu-worn" data-outfit-current="今日穿搭 · "></div></div>';
    const links=el('nav','destinations');
    links.append(button('和她聊天',()=>location.hash='#/chat','primary'),
      button('双人夜航',()=>location.hash='#/sea/passage','passage'),
      button('一起看海',()=>location.hash='#/sea'),button('去她的家',()=>location.hash='#/house','text'));
    const greeting=hero.querySelector('.tu-greeting');
    const subtitle=el('div','harbor-period');
    greeting.prepend(subtitle);
    const icons=['M3 5h18v12H9l-5 4V5M8 11h.2M12 11h.2M16 11h.2',
      'M12 2v14H3l9-14m3 5 5 7h-5zM2 18h20l-4 4H6z',
      'M2 15q3-3 6 0t6 0t7 0M2 20q3-3 6 0t6 0t7 0M6 11a6 6 0 0 1 12 0M12 1v1M2 5l1 1M21 5l-1 1',
      'M2 11 12 2l10 9M5 10v11h5v-7h4v7h5V10'];
    Array.from(links.children).forEach((b,i)=>{
      b.insertAdjacentHTML('afterbegin','<svg width="22" height="22" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-linecap="round" stroke-linejoin="round" stroke-width="1.5" aria-hidden="true"><path d="'+icons[i]+'"/></svg>');
    });
    const almanac=hero.firstElementChild;
    const talk=links.firstElementChild;
    talk.classList.add('begin-chat');
    links.setAttribute('aria-label','一起去');
    greeting.append(talk);
    hero.append(links);
    view.replaceChildren(hero);
    function clock(){
      const date=new Date();
      const hour=date.getHours();
      subtitle.textContent=hour<5?'深夜好':hour<11?'早上好':hour<14?'中午好':hour<18?'下午好':'晚上好';
      almanac.querySelector('time').textContent=date.toTimeString().slice(0,5);
      almanac.querySelector('span').textContent=date.toLocaleDateString('zh-CN',{month:'long',day:'numeric',weekday:'short'})+'  ·  '+
       (document.querySelector('.tide-clock')?.title||'').replace(/ · 天气与光线$/,'');
    }
    const weather=button('天气与光线',Tide.weather,'text');almanac.append(weather);
    let loading=false;
    async function refresh(){
      if(loading||document.hidden)return;
      loading=true;
      const readNow=async path=>{
        const r=await fetch(API+path,{cache:'no-store',signal:AbortSignal.timeout(8000)});
        if(!r.ok)return null;
        const data=await r.json();return data.ok===false?null:data;
      };
      const revision=outfitRevision;
      const [day,life,look]=await Promise.all([readNow('chat/day').catch(()=>null),readNow('life').catch(()=>null),outfitData().catch(()=>null)]);
      loading=false;
      if(!hero.isConnected)return;
      const now=life?.now;
      const state=[day?.place,now?.asleep?'睡着了':now?.activity,Number.isFinite(now?.energy)?'精力 '+Math.round(now.energy*100)+'%':''].filter(Boolean);
      hero.querySelector('p').textContent=state.join('  ·  ')||'暂时离线，仍可以去灯塔湾走走。';
      const activity=hero.querySelector('.tu-day');
      const plan=schedule(day?.activity||day?.day);
      activity.textContent=!now?.asleep&&plan&&plan!==now?.activity?'今日安排  '+plan:'';
      activity.title=activity.textContent;
      if(revision===outfitRevision)hero.querySelector('.tu-worn').textContent=look?.current?.name?'今日穿搭 · '+look.current.name:'';
    }
    clock();refresh();
    weatherObserver=new MutationObserver(clock);
    const clockNode=document.querySelector('.tide-clock');
    if(clockNode)weatherObserver.observe(clockNode,{attributes:true,attributeFilter:['title']});
    homeTimer=setInterval(()=>{clock();refresh();},30000);
  }

  const names={
    'IDLE':'回到待机','＞＜':'眯眼笑','屑屑眼':'得意眼神','加载':'思考中','钢盆':'顶钢盆',
    '竖食指开':'竖起食指','竖食指关':'收起食指','默认手切举手':'举手','举手切默认手':'放下手',
    '狗尾草切换出来':'拿起狗尾草','狗尾草切回默认手':'收起狗尾草','竖手指切出来动画':'伸出食指','竖手指切回默认':'收回食指',
    '情绪-生气-2':'气鼓鼓','情绪-生气-3':'闹别扭','情绪-尴尬-2':'不知所措',
    '脱捕':'挣脱','换装-尾巴开关':'收起尾巴','胸口衣服':'调整领口','换回胸口衣服':'还原领口',
    '全部还原':'还原配饰','放出尾巴':'展开尾巴','尾巴开关':'切换尾巴'
  };
  function title(raw=''){
    const short=raw.replace(/^(情绪|换装|正常说话)-/,'').replace(/-\d+$/,'');
    return names[raw]||names[short]||short;
  }
  function catalog(){
    if(!stageCatalog)return [];
    const list=[],add=(group,name,cmd)=>list.push({id:JSON.stringify(cmd),group,name:title(name),cmd});
    for(const [style,name] of stageCatalog.dances)add('舞蹈',name,{kind:'dance',style});
    for(const {name} of stageCatalog.expressions)add('角色表情',name,{kind:'manual',name});
    const groups={Hand:'手势',Emotion:'情绪',Talk:'说话',Outfit:'装扮动作',Tap:'互动',Custom:'其他',Idle:'待机'};
    for(const [group,label] of Object.entries(groups))
      for(const {index,name} of stageCatalog.motions[group]||[])add(label,name,{kind:'manual',group,index});
    return list;
  }
  const avatar=()=>Tide.stage();
  function capture(item){
    const a=avatar();
    if((item.cmd.group==='Idle'?playing||pending||serial!==item.request:playing!==item)||!a?.ready||document.hidden||!a.app.ticker.started)return;
    const source=a.videoEl&&!a.videoEl.paused?a.videoEl:a.app.view;
    try{
      const c=el('canvas'); c.width=88;c.height=112;
      if(source===a.app.view)a.app.render();
      const w=source.videoWidth||source.width,h=source.videoHeight||source.height;
      const scale=Math.min(c.width/w,c.height/h);
      c.getContext('2d').drawImage(source,(c.width-w*scale)/2,0,w*scale,h*scale);
      const url=c.toDataURL('image/webp',.78);
      if(url.length<300)return;
      save('preview.'+item.id,url);
      drawer?.querySelectorAll('[data-preview]').forEach(slot=>{
        if(slot.dataset.preview===item.id)showImage(slot,url);
      });
    }catch{} // A video frame may not yet be readable on a suspended WebView.
  }
  function showImage(slot,url){
    const img=el('img');img.alt='';img.src=url;slot.replaceChildren(img);
  }
  function launch(item){
    if(!stageReady||pending)return;
    pending={...item,request:++serial};
    const request=serial;
    setTimeout(()=>{
      if(pending?.request!==request)return;
      pending=playing=null;
      sendStageCommand({kind:'manual',command:'halt'});
      updatePlaying();toast('动作没有响应，可以再试一次','bad');
    },9000);
    sendStageCommand({...item.cmd,request:pending.request});
    updatePlaying();
  }
  function updatePlaying(){
    if(!drawer?.querySelector('.tu-state'))return;
    const a=avatar();
    if(playing&&!pending&&performance.now()-playing.started>650&&!a?.motionBusy&&!a?.dancing&&
      !(a?.expressionHold?.until>performance.now()))playing=null;
    const current=pending||playing;
    const label=pending?'加载中 · '+pending.name:playing?'播放中 · '+playing.name:'待机';
    const state=drawer.querySelector('.tu-state');
    if(state.textContent!==label)state.textContent=label;
    for(const b of drawer.querySelectorAll('[data-action]')){
      const on=b.dataset.action===current?.id;
      if(b.getAttribute('aria-pressed')!==String(on))b.setAttribute('aria-pressed',String(on));
      if(b.disabled!==!!pending)b.disabled=!!pending;
    }
  }
  function receive(data){
    if(data?.type==='chaoxi-ready'){const parts=read('parts',null);if(parts)avatar()?.setOutfit(parts);refreshFitting?.();applySkin();}
    if(data?.request!=null&&data.request!==pending?.request)return;
    if(data?.type==='chaoxi-action-error'||data?.type==='chaoxi-unavailable'){
      pending=playing=null;updatePlaying();return;
    }
    if(data?.type==='chaoxi-dance'&&!data.playing){if(pending?.cmd.kind==='dance'&&data.request===pending.request)pending=null;playing=null;updatePlaying();return;}
    if(!pending)return;
    if((data?.type==='chaoxi-action-result'&&pending.request===data.request)||
       (data?.type==='chaoxi-dance'&&data.playing&&data.request===pending.request&&pending.cmd.kind==='dance')){
      const item=pending;pending=null;
      if(item.cancel){sendStageCommand({kind:'manual',command:item.cancel});delete item.cancel;playing=null;updatePlaying();return;}
      playing=item.cmd.group==='Idle'?null:item;item.started=performance.now();
      remember('recent',item.id);clearTimeout(captureTimer);
      captureTimer=setTimeout(()=>capture(item),item.cmd.kind==='dance'?620:360);
      updatePlaying();
    }
  }
  function favorite(key,item,render){
    const saved=read(key).includes(item.id);
    const b=button(saved?'★':'☆',()=>{
      const ids=read(key).filter(id=>id!==item.id);
      save(key,saved?ids:[item.id,...ids]);render();
    },'icon');
    b.setAttribute('aria-label',(saved?'取消收藏':'收藏')+item.name);
    b.setAttribute('aria-pressed',String(saved));return b;
  }
  function tabs(labels,current,set){
    const bar=el('div','tu-tabs');
    for(const label of labels){
      const b=button(label,()=>set(label),'tab');
      b.setAttribute('aria-pressed',String(label===current));bar.append(b);
    }
    return bar;
  }
  let bundled;
  function fillPreviews(panel){
    bundled??=fetch('tide-previews.json').then(r=>r.json()).catch(()=>{bundled=null;return {}});
    bundled.then(images=>{
      if(!panel.isConnected)return;
      for(const slot of panel.querySelectorAll('[data-preview]:empty')){
        const src=images[slot.dataset.preview];
        if(src?.startsWith('data:image/webp;base64,'))showImage(slot,src);
      }
    });
  }
  function open(kind){
    cancelFitting();
    close(false);restoreFocus=document.activeElement;
    const panel=drawer=el('aside','tu-drawer stage-picker tu-glass');
    panel.setAttribute('role','region');
    const outfits=kind==='换装',heading=outfits?'快捷换装':'动作与角色表情';
    panel.setAttribute('aria-label',heading);
    const top=el('header','stage-picker-head');
    top.append(el('h2','',heading),button('关闭',()=>close(),'text'));
    panel.append(top);
    $('main').append(panel);document.body.classList.add('tu-open');
    if(typeof syncStage==='function')syncStage();
    $('view').inert=true;$('mhead').inert=true;
    const events=new AbortController();
    document.addEventListener('keydown',e=>{if(e.key==='Escape'&&drawer===panel){e.preventDefault();close();}},{signal:events.signal});
    const timer=outfits?0:setInterval(updatePlaying,300);
    dispose=()=>{clearInterval(timer);events.abort();$('view').inert=false;$('mhead').inert=false;};
    if(outfits){wardrobe(panel);top.lastChild.focus();return;}
    const search=el('input','tu-control tu-input');
    search.type='search';search.placeholder='搜索动作、舞蹈或角色表情';search.setAttribute('aria-label',search.placeholder);
    const nav=el('div'),list=el('div','tu-list'),playbar=el('footer','tu-playbar'),all=catalog();
    const state=el('span','tu-state');state.setAttribute('role','status');
    const stop=command=>{
      if(pending?.cmd.kind==='dance'){pending.cancel=command;return;}
      pending=playing=null;clearTimeout(captureTimer);
      sendStageCommand({kind:'manual',command});updatePlaying();
    };
    playbar.append(state,button('停止',()=>stop('halt'),'secondary'),button('恢复待机',()=>stop('stop'),'text'));
    panel.append(search,nav,list,playbar);
    function render(){
      const q=search.value.trim();
      nav.replaceChildren(tabs(['全部','最近','收藏',...new Set(all.map(i=>i.group))],kind,label=>{
        kind=label;render();list.scrollTop=0;
      }));
      const ids=read(kind==='最近'?'recent':'stars');
      const items=(['最近','收藏'].includes(kind)?ids.map(id=>all.find(i=>i.id===id)).filter(Boolean):
        all.filter(i=>kind==='全部'||kind===i.group)).filter(i=>(i.name+i.group).includes(q));
      list.replaceChildren();
      if(!items.length)list.append(el('p','tu-note',q?'没找到，换个词试试。':kind==='最近'?'播放后会出现在这里。':'点星标收藏喜欢的动作。'));
      let last='';
      for(const item of items){
        if(kind==='全部'&&item.group!==last){last=item.group;list.append(el('h3','',last));}
        const row=el('div','tu-row'),slot=el('span','tu-preview');slot.dataset.category=item.group.slice(0,2);
        slot.dataset.preview=item.id;
        const url=read('preview.'+item.id,null);
        if(url)showImage(slot,url);else slot.title='首次播放后保存预览';
        const b=button(item.name,()=>launch(item),'choice');
        if(item.name==='调整领口')b.append(el('small','',item.group));
        b.dataset.action=item.id;b.prepend(slot);
        row.append(b,favorite('stars',item,render));list.append(row);
      }
      fillPreviews(panel);updatePlaying();
    }
    search.oninput=()=>{kind='全部';render();list.scrollTop=0;};
    render();
    (matchMedia('(pointer:coarse)').matches?top.lastChild:search).focus({preventScroll:true});
  }
  async function wardrobe(panel){
    const note=el('p','tu-note','正在读衣柜…'),nav=el('div'),list=el('div','tu-list');
    note.setAttribute('role','status');panel.append(note,nav,list);
    const revision=outfitRevision;
    let state=await outfitData();
    if(revision!==outfitRevision)state=await outfitData();
    if(!panel.isConnected)return;
    const options=state.wardrobe?.outfits||[];
    let tab=options.length?'常用':'模型部件';
    const recent=recentLooks(state.wardrobe).map(h=>h.outfit_id);
    function render(){
      nav.replaceChildren(tabs(['常用','最近','收藏','全部','模型部件'],tab,label=>{tab=label;render();reveal(list);}));
      list.replaceChildren();
      if(tab==='模型部件'){
        note.textContent='只调整当前立绘的可用部件。';
        const a=avatar();
        if(!a?.ready){list.append(button('模型加载后重试',render));return;}
        for(const [key,id,label] of [['tail','Clothes5','尾巴'],['chest','Clothes3','领口装饰']]){
          if(!a.ids.has(id))continue;
          const on=(a._outfitTarget||a.outfit)[id]>.5;
          const b=button(label,()=>{cancelFitting();a.setOutfit({[key]:!on});save('parts',{...read('parts',{}),[key]:!on});refreshFitting?.();render();list.querySelectorAll('button')[key==='tail'?0:1]?.focus();},'switch');
          b.setAttribute('role','switch');b.setAttribute('aria-checked',String(on));list.append(b);
        }
        return;
      }
      note.textContent=(state.current?.name?'当前穿着 · '+state.current.name:'暂未读到当前穿着')+'。换装后同步到衣柜。';
      const ids=tab==='最近'?recent:tab==='收藏'?read('looks'):null;
      const count=read('wearCounts',{});
      const historyCounts={};
      for(const h of state.wardrobe?.history||[]){
        const id=h.outfit_id;
        historyCounts[id]=(historyCounts[id]||0)+1;
        count[id]=Math.max(count[id]||0,historyCounts[id]);
      }
      if(tab==='常用'&&!options.some(o=>count[o.id]))note.textContent+=' 暂无穿着记录，展示全部精选。'
      const rows=ids?ids.map(id=>options.find(o=>o.id===id)).filter(Boolean):tab==='常用'?
        [...options].sort((a,b)=>(count[b.id]||0)-(count[a.id]||0)):options;
      if(!rows.length)list.append(el('p','tu-note',!options.length?'没有可用套装，请检查衣柜连接。':tab==='最近'?'暂无穿着记录':'还没有收藏套装。'));
      for(const item of rows){
        const row=el('div','tu-row'),active=state.current?.id===item.id;
        const b=button(item.name,async()=>{
          if(outfitSaving)return;
          outfitSaving=true;b.setAttribute('aria-busy','true');b.disabled=true;
          try{
            const result=await changeOutfit('wardrobe/wear',{id:item.id},state);
            state.current=result.outfit;state.fit=result.fit;
            syncOpenWardrobe(state);
            count[item.id]=(count[item.id]||0)+1;
            if(recent.includes(item.id))recent.splice(recent.indexOf(item.id),1);
            recent.unshift(item.id);
            if(panel.isConnected)render();
            else if(drawer?.getAttribute('aria-label')==='快捷换装')open('换装');
          }catch{
            if(panel.isConnected){
              note.textContent='正在重新核对穿搭…';
              const fresh=await outfitData().catch(()=>null);
              if(!panel.isConnected)return;
              if(fresh?.current){
                state.current=fresh.current;syncOpenWardrobe(fresh);paintOutfitLabels(state.current);render();
                if(fresh.current.id===item.id){window.tideTone?.('wear-ok');note.textContent='已确认换上 · '+fresh.current.name;return;}
              }
              note.textContent='未收到换装确认，请检查网络后重新打开衣柜核对。';
            }
          }
          finally{outfitSaving=false;b.disabled=false;b.removeAttribute('aria-busy');}
        },'choice');
        b.disabled=active;b.setAttribute('aria-pressed',String(active));
        b.append(el('small','',active?'正在穿':'换上'));
        row.append(b,favorite('looks',item,render));list.append(row);
      }
    }
    render();
  }
  // Only retain safe diagnostic fields. Never persist URLs, request headers or raw exceptions.
  const events=[];
  function redact(detail){
    const safe=String(detail)
      .replace(/(?:[a-z]:[\\/]|\\\\|\/)[^\r\n]*/gi,'[路径已隐藏]')
      .replace(/(?:api[-_ ]?key|token|authorization|bearer|sk-|eyJ[\w-]+\.).*/gi,'***');
    return safe;
  }
  function record(kind,detail){
    const safe=redact(detail);
    events.unshift(new Date().toLocaleTimeString()+'  '+kind+'  '+safe);
    events.length=Math.min(events.length,12);
  }
  window.addEventListener('error',e=>{
    if(e.target!==window)record('加载失败',e.target.tagName||'资源');
    else record('脚本错误','行 '+e.lineno);
  },true);
  window.addEventListener('unhandledrejection',()=>record('异步任务失败','未处理的拒绝'));
  function telemetry(root){
    const panel=el('section','perf');
    panel.innerHTML='<h2>实时性能</h2><div class="perf-grid"></div><p></p><details><summary>资源加载与脱敏日志</summary><pre></pre></details>';
    root.before(panel);
    const grid=panel.querySelector('.perf-grid');
    const svgNS='http://www.w3.org/2000/svg';
    function trend(label,limit,bad){
      const group=el('div'),value=el('strong','','采样中'),svg=document.createElementNS(svgNS,'svg');
      svg.setAttribute('viewBox','0 0 240 44');svg.setAttribute('aria-hidden','true');
      group.append(el('span','',label),value,svg);grid.append(group);
      const history=[];
      return n=>{
        history.push(n);if(history.length>61)history.shift();
        value.textContent=n.toFixed(1);value.classList.toggle('slow',bad(n));
        const ceiling=Math.max(limit,...history);
        const points=history.map((v,i)=>[history.length===1?120:i*240/(history.length-1),41-v/ceiling*38]);
        const line=document.createElementNS(svgNS,'polyline');
        line.setAttribute('points',points.join(' '));svg.replaceChildren(line);
        history.forEach((v,i)=>{
          if(!bad(v)&&i!==history.length-1)return;
          const dot=document.createElementNS(svgNS,'circle');
          if(!bad(v))dot.style.fill='currentColor';
          dot.setAttribute('cx',points[i][0]);dot.setAttribute('cy',points[i][1]);dot.setAttribute('r',2);
          svg.append(dot);
        });
      };
    }
    const fps=trend('帧率 · FPS',60,n=>n<50),ms=trend('峰值帧时间 · ms',40,n=>n>33.33);
    let prev,span=0,count=0,peak=0,raf;
    const resources=performance.getEntriesByType('resource').slice(-8);
    function report(r){
      const code=r.responseStatus;
      const status=code?'HTTP '+code:'已结束 · 状态不可见';
      const url=new URL(r.name,location.href);
      const file=url.pathname.split('/').pop();
      const label=/^(?:app|feedback|tide-ui|companion|voice|pcm|monitoring|sea|bay-sandbox|presence)\.(?:css|m?js)$/.test(file)?file:r.initiatorType;
      return label+'  '+status+'  '+r.duration.toFixed(1)+' ms';
    }
    const observer=new PerformanceObserver(list=>{
      for(const entry of list.getEntries()){
        resources.push(entry);if(resources.length>8)resources.shift();
        if(entry.responseStatus>=400)record('HTTP '+entry.responseStatus,entry.initiatorType);
      }
    });
    observer.observe({entryTypes:['resource']});
    record('控制台','开始采样');
    function frame(now){
      if(!panel.isConnected)return;
      if(prev!=null&&now>prev){
        const dt=now-prev;span+=dt;count++;peak=Math.max(peak,dt);
        if(span>=1000){
          fps(1000*count/span);ms(peak);
          const heap=performance.memory?.usedJSHeapSize;
          panel.querySelector('p').textContent='平均帧时间 '+(span/count).toFixed(1)+' ms · JS 堆 '+(Number.isFinite(heap)?(heap/1048576).toFixed(1)+' MiB':'不支持')+' · 显存不支持';
          panel.querySelector('pre').textContent=[...resources.map(report),'',...events].join('\n');
          count=span=peak=0;
        }
      }
      prev=now;raf=requestAnimationFrame(frame);
    }
    const reset=()=>{prev=undefined;count=span=peak=0;};
    document.addEventListener('visibilitychange',reset);
    raf=requestAnimationFrame(frame);
    root.addEventListener('monitor-close',()=>{
      cancelAnimationFrame(raf);observer.disconnect();document.removeEventListener('visibilitychange',reset);
    },{once:true});
  }
  function diagnostics(host){
    host.append(button('开发者设置',()=>{
      const panel=el('dialog','tu-matte tu-dev');panel.id='tu-dev';panel.setAttribute('aria-label','性能监测');
      panel.innerHTML='<h2>性能监测</h2><dl></dl>';
      const fields={};
      for(const name of ['界面 FPS','帧耗时 P95','GPU 渲染器','系统 CPU','服务检测延迟']){
        const value=fields[name]=el('dd','','暂不可用');
        panel.querySelector('dl').append(el('dt','',name),value);
      }
      panel.append(button('关闭',()=>panel.close()));document.body.append(panel);panel.showModal();
      const bridge=window.chrome?.webview;
      const gl=avatar()?.app?.renderer?.gl,ext=gl?.getExtension('WEBGL_debug_renderer_info');
      if(ext)fields['GPU 渲染器'].textContent=gl.getParameter(ext.UNMASKED_RENDERER_WEBGL);
      let prior,raf,prev,span=0,samples=[];
      const cpu=e=>{
        if(typeof e.data!=='string'||!e.data.startsWith('tide:cpu:'))return;
        const [idle,total]=e.data.split(':').slice(2).map(Number);
        if(prior&&total>prior.total&&idle>=prior.idle&&idle-prior.idle<=total-prior.total)
          fields['系统 CPU'].textContent=Math.round(100*(1-(idle-prior.idle)/(total-prior.total)))+'%';
        prior={idle,total};
      };
      const measure=now=>{
        const dt=now-prev;
        if(!prev||dt>1000||document.hidden){
          samples=[];span=0;prior=null;
          if(document.hidden){fields['界面 FPS'].textContent='已暂停';fields['帧耗时 P95'].textContent='已暂停';}
        }
        else if(dt>=1){samples.push(dt);span+=dt;}
        prev=now;
        if(span>=1000){
          fields['界面 FPS'].textContent=String(Math.round(samples.length*1000/span));
          fields['帧耗时 P95'].textContent=samples.sort((a,b)=>a-b)[Math.ceil(samples.length*.95)-1].toFixed(1)+' ms';
          samples=[];span=0;bridge?.postMessage('tide:cpu');
        }
        raf=requestAnimationFrame(measure);
      };
      bridge?.addEventListener('message',cpu);bridge?.postMessage('tide:cpu');
      const sampling=()=>{
        cancelAnimationFrame(raf);
        prev=0;samples=[];span=0;prior=null;
        if(document.hidden||document.documentElement.dataset.power==='fullscreen'){
          fields['界面 FPS'].textContent=fields['帧耗时 P95'].textContent='已暂停';
          return;
        }
        raf=requestAnimationFrame(measure);
      };
      document.addEventListener('visibilitychange',sampling);
      window.addEventListener('tide-display',sampling);
      sampling();
      get('console',true).then(data=>{
        const times=(data?.services||[]).filter(s=>s.ok&&Number.isFinite(s.ms)).map(s=>s.ms);
        if(times.length)fields['服务检测延迟'].textContent=Math.max(...times)+' ms（最长）';
      }).catch(()=>{});
      panel.onclose=()=>{
        document.removeEventListener('visibilitychange',sampling);
        window.removeEventListener('tide-display',sampling);
        cancelAnimationFrame(raf);bridge?.removeEventListener('message',cpu);panel.remove();
      };
    },'text'));
  }
  let manifestPromise;
  function loadManifest(){
    manifestPromise??=fetch('outfit-manifest.json?v=31').then(r=>r.ok?r.json():null).catch(()=>{manifestPromise=null;return null;});
    return manifestPromise;
  }
  let savedSkin,trialSkin,skinCatalog;
  function applySkin(){
    const id=trialSkin||savedSkin;
    if(!skinCatalog?.[id]||!avatar()?.ready)return;
    avatar().setSkin(id,skinCatalog[id].textures).catch(()=>toast('服装贴图加载失败，请重试','bad'));
  }
  function wearSkin(id){
    savedSkin=skinCatalog?.[id]?id:Object.keys(skinCatalog||{})[0];
    trialSkin=null;
    applySkin();
  }
  function trySkin(id){
    trialSkin=id;
    applySkin();
  }
  function recentLooks(wardrobe){
    const history=wardrobe?.history||[];
    const ids=new Set([...read('worn'),...history.map(h=>h.outfit_id)]);
    return [...ids].filter(id=>skinCatalog?.[id]).map(id=>({
      outfit_id:id,name:skinCatalog[id].displayName,day:history.find(h=>h.outfit_id===id)?.day
    }));
  }
  function curated(wardrobe,current,manifest,active){
    if(!manifest?.outfits)return {wardrobe:null,current};
    skinCatalog=manifest.outfits;
    const outfits=Object.entries(skinCatalog).map(([id,m])=>({id,name:m.displayName}));
    const chosen=current?.source==='fit'?current:outfits.find(o=>o.id===current?.id)||outfits[0];
    if(active){
      savedSkin=skinCatalog[chosen.id]?chosen.id:outfits[0].id;
      if(!trialSkin)applySkin();
    }
    return {wardrobe:{...wardrobe,outfits,current:chosen},current:chosen};
  }
  function outfitMeta(outfit,manifest){
    const entry=manifest?.outfits?.[outfit?.id]||{};
    const base=manifest?.assetBase||'outfits/';
    const resolve=p=>!p?'':/^(https?:|data:|\/)/i.test(p)?p:base+p;
    const name=entry.displayName||outfit?.name||outfit?.id||'未命名穿搭';
    const isDress=name.startsWith('裙·')||!!outfit?.dress;
    return {
      displayName:name,textures:entry.textures,
      themeTag:entry.themeTag||(isDress?'连衣裙装':'日常穿搭'),
      description:entry.description||outfit?.monologue||'',
      accentColor:entry.accentColor||(isDress?'#C2AFD9':'#A8BCE0'),
      portraitUrl:resolve(entry.portrait3x4),
      posterUrl:resolve(entry.poster16x9),
      detailUrl:resolve(entry.detail1x1),
      thumbUrl:resolve(entry.live2dThumb)
    };
  }
  function rememberLook(id){
    const counts=read('wearCounts',{});
    counts[id]=(counts[id]||0)+1;save('wearCounts',counts);
    remember('worn',id);
  }
  function isLookStarred(id){return read('looks').includes(id);}
  function toggleLookStar(id){
    const ids=read('looks'),has=ids.includes(id);
    save('looks',has?ids.filter(x=>x!==id):[id,...ids]);
    return !has;
  }
  let refreshFitting,rollback;
  function cancelFitting(){
    if(trialSkin)trySkin(null);
    rollback?.();
    rollback=null;
  }
  function fittingRoom(host,manifest){
    cancelFitting();
    refreshFitting=()=>{
      cancelFitting();
      if(!host.isConnected)return;
      host.replaceChildren();
      const a=avatar(),model=manifest?.model;
      if(!a?.ready||!model?.looks?.length||!['tail','chest'].every(k=>a.ids.has(model.bindings?.[k]))){
        host.append(button('重新载入立绘造型',async()=>fittingRoom(host,await loadManifest()),'secondary'));
        return;
      }
      const values=a._outfitTarget||a.outfit;
      let saved={tail:values[model.bindings.tail]>.5,chest:values[model.bindings.chest]>.5};
      const grid=el('div','photo-grid'),bar=el('div','fitting-bar'),status=el('p','fit-status');
      status.setAttribute('role','status');
      const cards=model.looks.map(look=>{
        const card=button(look.name,()=>preview(look),'photo');
        const img=el('img');img.alt='';
        img.onerror=()=>img.remove();img.src=manifest.assetBase+look.live2dThumb;
        card.prepend(img);grid.append(card);return card;
      });
      const reset=button('恢复默认',()=>preview({...saved,chest:false}),'text');
      reset.title='恢复默认领口，保留已保存的尾巴选择';
      const cancel=button('取消试穿',cancelFitting,'secondary');
      const confirm=button('确认保存',()=>{
        try{localStorage.setItem('tide.ui.parts',JSON.stringify(draft));}
        catch{toast('保存失败，请检查本地存储','bad');return;}
        StageCues.note(draft.tail&&!saved.tail?'tail':'look');
        saved=draft;rollback=null;paint();window.tideTone?.('wear-ok');toast('造型已保存');
      },'primary');
      bar.append(reset,cancel,confirm);host.append(status,grid,bar);
      let draft=saved;
      function paint(){
        const active=model.looks.findIndex(l=>l.tail===draft.tail&&l.chest===draft.chest);
        cards.forEach((c,i)=>c.setAttribute('aria-pressed',String(active===i)));
        status.textContent=(rollback?'试穿中':'当前造型')+'  ·  '+(model.looks[active]?.name||'自选部件');
        cancel.disabled=confirm.disabled=!rollback;
      }
      function preview({tail,chest}){
        draft={tail,chest};a.setOutfit(draft);
        rollback=tail===saved.tail&&chest===saved.chest?null:()=>{
          rollback=null;draft=saved;a.setOutfit(saved);paint();
        };
        paint();
      }
      paint();
    };
    refreshFitting();
  }
  function renderModelParts(host){
    host.replaceChildren();
    const a=avatar();
    if(!a?.ready){
      const retry=button('立绘就绪后调整部件',()=>renderModelParts(host),'text');
      host.append(retry);return;
    }
    let count=0;
    for(const [key,id,label] of [['tail','Clothes5','尾巴'],['chest','Clothes3','领口装饰']]){
      if(!a.ids.has(id))continue;
      count++;
      const on=(a._outfitTarget||a.outfit)[id]>.5;
      const b=button(label,()=>{
        a.setOutfit({[key]:!on});
        save('parts',{...read('parts',{}),[key]:!on});
        renderModelParts(host);
      },'switch');
      b.setAttribute('role','switch');b.setAttribute('aria-checked',String(on));
      host.append(b);
    }
    if(!count)host.append(el('p','tu-note','当前模型无独立可调部件'));
  }
  function settings(){
    head('设置','本机偏好与系统工具',true);
    actions.replaceChildren();
    const wrap=el('div','tu-settings');
    const nav=el('nav','tu-set-nav');nav.setAttribute('aria-label','设置分类');
    const body=el('div','tu-set-body');
    const sections=[
      {id:'appearance',label:'外观',render(box){
        box.append(el('h3','','光线与天气'));
        const wRow=el('div','tu-set-row');
        wRow.append(el('span','','调整时段氛围、手动天气或同步城市实况天气。'),button('打开天气与光线',()=>Tide.weather(),'secondary'));
        box.append(wRow);
      }},
      {id:'motion',label:'动效与拖尾',render(box){
        box.append(el('h3','','月光星尘鼠标拖尾'));
        const curTrail=read('trail','soft');
        const trailRow=el('div','tu-set-seg');
        for(const [k,name] of [['off','关闭'],['soft','淡雅（默认）'],['normal','清晰']]){
          const b=button(name,()=>{save('trail',k);window.dispatchEvent(new CustomEvent('tide-trail-change',{detail:k}));draw('motion');},'tab');
          b.setAttribute('aria-pressed',String(curTrail===k));trailRow.append(b);
        }
        box.append(trailRow,el('p','tu-note','在文本输入、第一人称镜头操作及低性能模式下自动减弱或关闭。'));
        box.append(el('h3','','Q 版小鱼丸鼠标装饰'));
        const curChibi=read('chibiCursor',true);
        const chibiRow=el('div','tu-set-seg');
        for(const [val,name] of [[true,'开启（默认）'],[false,'关闭']]){
          const b=button(name,()=>{save('chibiCursor',val);window.dispatchEvent(new CustomEvent('tide-chibi-cursor-change',{detail:val}));draw('motion');},'tab');
          b.setAttribute('aria-pressed',String(curChibi===val));chibiRow.append(b);
        }
        box.append(chibiRow,el('p','tu-note','仅在潮汐窗口内显示 Q 版小鱼丸跟随挂件，点击时会轻弹互动；移出窗口或进入她的家/桌宠模式时自动隐去。'));
        box.append(el('h3','','减弱动效'));
        const reduced=matchMedia('(prefers-reduced-motion: reduce)').matches;
        box.append(el('p','tu-note','当前系统偏好：'+(reduced?'已开启减弱动效（自动跳过非必要过渡动画）':'标准动效')+'。'));
      }},

      {id:'audio',label:'音频与语音',render(box){
        const mix=window.tideMix;
        for(const [id,name] of Object.entries({ui:'界面',bgm:'音乐',tts:'语音',ambient:'环境',steps:'脚步与材质'})){
          const row=el('div','mix-row'),label=el('label','',name),value=el('output');
          const slider=el('input','tu-range');
          slider.type='range';slider.id='mix-'+id;label.htmlFor=slider.id;
          slider.setAttribute('aria-label',id==='ui'?'UI 反馈音量':name+'音量');
          slider.value=Math.round(mix.value(id)*100);
          value.textContent=slider.value+'%';
          slider.oninput=()=>{
            value.textContent=slider.value+'%';
            mix.set(id,slider.valueAsNumber/100);
          };
          slider.onchange=()=>window.tideTone('tap-home');
          const mute=button('',()=>{mix.set(id,null,!mix.on(id));sync();});
          function sync(){
            mute.textContent=mix.on(id)?'静音':'取消静音';
            mute.setAttribute('aria-label',name+' · '+mute.textContent);
            mute.setAttribute('aria-pressed',String(!mix.on(id)));
          }
          sync();row.append(label,slider,value,mute);box.append(row);
          if(id==='ui')document.querySelector('.sound-toggle').addEventListener('click',sync,{signal:controls.signal});
        }
        box.append(el('p','tu-note','松开滑块时播放一次界面提示音。环境音量控制看海时的海浪和风声。'));
      }},
      {id:'character',label:'角色',render(box){
        const parts=el('div','tu-set-seg');box.append(parts);renderModelParts(parts);
        jump(box,'更换当前穿搭，管理收藏和最近搭配。','打开衣柜','wardrobe');
      }},
      {id:'chat',label:'聊天',render(box){
        box.append(el('h3','','聊天正文字号'));
        const curFont=localStorage.getItem('fb:font')||'m';
        const fontRow=el('div','tu-set-seg');
        for(const [k,name] of [['s','小 · 15px'],['m','中 · 16px'],['l','大 · 17px']]){
          const b=button(name,()=>{
            try{localStorage.setItem('fb:font',k);}catch{}
            if(typeof chatApplyFont==='function')chatApplyFont();
            draw('chat');toast('聊天字号已调整为'+name);
          },'tab');
          b.setAttribute('aria-pressed',String(curFont===k));fontRow.append(b);
        }
        box.append(fontRow,el('p','tu-note','立即生效，不影响原有聊天记录。'));

      }},
      {id:'alerts',label:'通知与提醒',render(box){
        box.append(button('提醒与陪伴',()=>window.tidePreferences()));
      }},
      {id:'house',label:'家园',render(box){
        jump(box,'进入家园调整视角与房间布置。','进入她的家','house');
        box.append(button('调整脚步与材质音量',()=>{draw('audio');$('mix-steps').focus();}));
      }},
      {id:'quality',label:'画质',render(box){
        const row=el('div','tu-set-seg');
        for(const [key,name] of [['low','流畅'],['auto','均衡'],['high','极致']]){
          const b=button(name,()=>{localStorage.setItem('tide:quality',key);Tide.quality();draw('quality');},'tab');
          b.setAttribute('aria-pressed',String((localStorage.getItem('tide:quality')||'auto')===key));row.append(b);
        }
        box.append(row,el('p','tu-note','拖尾与背景模糊立即调整。海景分辨率在进入场景时更新。'));
      }},
      {id:'data',label:'数据',render(box){
        jump(box,'查看记忆统计和备份记录。','查看数据与备份','console');
      }},
      {id:'network',label:'网络',render(box){
        jump(box,$('netstat').textContent,'检查服务连接','console');
      }},
      {id:'keys',label:'快捷键',render(box){
        const dl=el('dl','tu-keys');
        for(const [k,v] of [['Ctrl + F','全局搜索日记、记忆与聊天'],['Enter / Shift+Enter','发送消息 / 换行'],['Esc','关闭弹窗、抽屉或退出灯塔湾沉浸模式'],['F（她的家）','切换第一人称 / 俯瞰视角']]){
          dl.append(el('dt','',k),el('dd','',v));
        }
        box.append(dl);
      }},
      {id:'advanced',label:'高级',render(box){
        box.append(button('恢复默认设置',()=>{
          const d=Tide.openDialog('恢复默认设置？');
          d.append(el('p','','将重置天气与城市、聊天字号、动效、画质、五轨音量、海浪与风声、通知和喝水提醒。保留角色穿搭、活动观察授权、账号配置、聊天、记忆和存档。'));
          const row=el('div','tu-set-seg'),cancel=button('取消',()=>d.close());
          row.append(cancel,button('确认恢复',()=>{
            for(const key of ['fb:font','tide.ui.trail','tide:quality','tide:sky','tide:city','tide:surf','tide:wind','coast:alerts','coast:sip','coast:sipMinutes','coast:sipPause','coast:quietUntil'])localStorage.removeItem(key);
            for(const [id,v] of Object.entries(window.tideMix.defaults))window.tideMix.set(id,v,id!=='bgm');
            Tide.resetSky();Tide.quality();chatApplyFont();
            window.dispatchEvent(new CustomEvent('tide-trail-change',{detail:'soft'}));
            d.close();toast('已恢复默认设置');
          },'primary'));
          d.append(row);cancel.focus();
        }));

        const aRow=el('div','tu-set-row');
        aRow.append(el('span','','查看服务状态、数据备份及实时性能与诊断日志。'),button('打开控制台',()=>location.hash='#/console','secondary'));
        box.append(aRow);
      }}
    ];
    function jump(box,text,action,page){
      const row=el('div','tu-set-row');
      row.append(el('span','',text),button(action,()=>location.hash='#/'+page));box.append(row);
    }
    let controls;
    for(const section of sections){
      nav.append(button(section.label,()=>draw(section.id),'tab'));
    }
    function draw(active){
      controls?.abort();controls=new AbortController();
      window.addEventListener('hashchange',()=>controls.abort(),{once:true,signal:controls.signal});
      const focusIndex=[...body.querySelectorAll('button')].indexOf(document.activeElement);
      sections.forEach((section,index)=>{
        nav.children[index].setAttribute('aria-pressed',String(section.id===active));
      });
      body.replaceChildren();
      const card=el('section','tu-matte tu-set-card');
      const sec=sections.find(s=>s.id===active)||sections[0];
      card.append(el('h2','',sec.label));
      sec.render(card);
      body.append(card);
      if(focusIndex>=0)card.querySelectorAll('button')[focusIndex]?.focus({preventScroll:true});
    }
    wrap.append(nav,body);view.replaceChildren(wrap);
    draw('appearance');Tide.slider(nav,'[aria-pressed=true]');
  }
  /* ── 五场景独立鼠标拖尾（丝带 + 星芒/水沫/星轨）+ 差异化点击触点特效（单层 Canvas，空闲零开销） ── */
  (function initFX(){
    const reduced=matchMedia('(prefers-reduced-motion: reduce)');
    const canvas=document.createElement('canvas');
    canvas.id='tu-fx';canvas.setAttribute('aria-hidden','true');
    canvas.style.cssText='position:fixed;inset:0;width:100vw;height:100vh;pointer-events:none;z-index:9998';
    document.body.appendChild(canvas);
    const ctx=canvas.getContext('2d');
    if(!ctx)return;
    let dpr=1,w=0,h=0,raf=0,lastMove=0,trailMode=read('trail','soft'),chibiOn=read('chibiCursor',true);
    const particles=[],ripples=[],ribbon=[];
    // Q-version XiaoYuWan cursor mascot (only inside Tide window)
    const chibiEl=document.createElement('div');
    chibiEl.id='tu-chibi-cursor';
    chibiEl.setAttribute('aria-hidden','true');
    chibiEl.style.cssText='position:fixed;left:0;top:0;width:40px;height:40px;pointer-events:none;z-index:9999;opacity:0;will-change:transform,opacity;transition:opacity .18s ease;filter:drop-shadow(0 2px 8px rgba(125,211,252,.28));transform-origin:50% 60%;';
    const chibiImg=document.createElement('img');
    chibiImg.src='chibi-cursor.png';
    chibiImg.alt='';
    chibiImg.draggable=false;
    chibiImg.style.cssText='width:100%;height:100%;object-fit:contain;display:block;pointer-events:none;user-select:none;';
    chibiEl.appendChild(chibiImg);
    document.body.appendChild(chibiEl);
    const chibiState={active:false,tx:0,ty:0,x:0,y:0,vx:0,vy:0,squish:0,visible:false};
    const THEMES={
      wardrobe:{
        ribbon:'250,224,162',
        palette:['255,235,180','242,202,130','255,248,236','235,198,214'],
        ripple:'246,216,148',shape:'diamond',spin:true,ringStyle:'double-gold'
      },
      sea:{
        ribbon:'166,214,248',
        palette:['168,216,252','137,208,204','243,221,163'],
        ripple:'154,208,248',shape:'droplet',spin:false,ringStyle:'water'
      },
      star:{
        ribbon:'204,186,244',
        palette:['212,194,250','184,212,255','252,232,188'],
        ripple:'206,188,248',shape:'cross',spin:true,ringStyle:'celestial'
      },
      house:{
        ribbon:'232,204,158',
        palette:['244,218,166','215,197,170','174,218,196'],
        ripple:'236,208,154',shape:'mote',spin:false,ringStyle:'warm'
      },
      soft:{
        ribbon:'210,222,242',
        palette:['228,236,250','240,222,184'],
        ripple:'216,228,246',shape:'mote',spin:false,ringStyle:'soft'
      }
    };
    function currentTheme(){
      const b=document.body.classList,h=(location.hash||'').toLowerCase();
      if(b.contains('wardrobe-mode')||h.startsWith('#/wardrobe'))return THEMES.wardrobe;
      if(b.contains('house-mode')||h.startsWith('#/house'))return THEMES.house;
      if(b.contains('star-mode')||/^#\/(star|diary|timeline|album|seaside|daybook)/.test(h))return THEMES.star;
      if(b.contains('sea-mode')||b.contains('home-mode')||b.contains('chat-mode')||h===''||h==='#/'||h.startsWith('#/chat')||h.startsWith('#/sea'))return THEMES.sea;
      return THEMES.soft;
    }
    function resize(){
      dpr=Math.min(window.devicePixelRatio||1,2);
      w=window.innerWidth;h=window.innerHeight;
      canvas.width=Math.max(1,Math.round(w*dpr));
      canvas.height=Math.max(1,Math.round(h*dpr));
      ctx.setTransform(dpr,0,0,dpr,0,0);
    }
    resize();
    window.addEventListener('resize',resize,{passive:true});
    window.addEventListener('qualitychange',()=>{particles.length=ribbon.length=0;});
    window.addEventListener('tide-trail-change',e=>{trailMode=e.detail||read('trail','soft');});
    window.addEventListener('tide-chibi-cursor-change',e=>{
      chibiOn=typeof e.detail==='boolean'?e.detail:read('chibiCursor',true);
      if(!chibiOn){chibiState.active=false;chibiState.visible=false;chibiEl.style.opacity='0';}
    });
    function drawParticle(pt,alpha){
      ctx.save();ctx.translate(pt.x,pt.y);
      if(pt.rot)ctx.rotate(pt.rot);
      const r=pt.r,rgb=pt.rgb;
      if(pt.shape==='droplet'){
        const g=ctx.createRadialGradient(0,0,0,0,0,r*2.8);
        g.addColorStop(0,`rgba(240,252,255,${alpha})`);
        g.addColorStop(.4,`rgba(${rgb},${alpha*.72})`);
        g.addColorStop(1,`rgba(${rgb},0)`);
        ctx.fillStyle=g;ctx.beginPath();ctx.arc(0,0,r*2.8,0,Math.PI*2);ctx.fill();
        ctx.strokeStyle=`rgba(255,255,255,${alpha*.55})`;ctx.lineWidth=.8;
        ctx.beginPath();ctx.arc(0,0,r*1.15,0,Math.PI*2);ctx.stroke();
      }else if(pt.shape==='diamond'||pt.shape==='cross'){
        const g=ctx.createRadialGradient(0,0,0,0,0,r*3.4);
        g.addColorStop(0,`rgba(255,253,246,${alpha})`);
        g.addColorStop(.35,`rgba(${rgb},${alpha*.72})`);
        g.addColorStop(1,`rgba(${rgb},0)`);
        ctx.fillStyle=g;ctx.beginPath();ctx.arc(0,0,r*3.4,0,Math.PI*2);ctx.fill();
        const arm=pt.shape==='diamond'?r*2.5:r*2.9;
        ctx.fillStyle=`rgba(255,252,242,${alpha*.95})`;
        ctx.beginPath();
        ctx.moveTo(0,-arm);ctx.quadraticCurveTo(0,0,arm,0);
        ctx.quadraticCurveTo(0,0,0,arm);ctx.quadraticCurveTo(0,0,-arm,0);
        ctx.quadraticCurveTo(0,0,0,-arm);ctx.fill();
      }else{
        const g=ctx.createRadialGradient(0,0,0,0,0,r*2.6);
        g.addColorStop(0,`rgba(255,252,244,${alpha})`);
        g.addColorStop(.45,`rgba(${rgb},${alpha*.65})`);
        g.addColorStop(1,`rgba(${rgb},0)`);
        ctx.fillStyle=g;ctx.beginPath();ctx.arc(0,0,r*2.6,0,Math.PI*2);ctx.fill();
      }
      ctx.restore();
    }
    let prevT=0,slowStreak=0,degradedUntil=0;
    function chibiAllowed(){
      if(!chibiOn||reduced.matches||document.hidden)return false;
      if(document.documentElement.classList.contains('desktop-pet'))return false;
      if(document.body.dataset.scene==='house')return false;
      return true;
    }
    function loop(now){
      raf=0;
      if(document.hidden){particles.length=0;ripples.length=0;ribbon.length=0;ctx.clearRect(0,0,w,h);chibiEl.style.opacity='0';chibiState.visible=false;return;}
      const rawDt=prevT?now-prevT:16;
      if(rawDt>45&&rawDt<250){
        if(++slowStreak>=12){degradedUntil=now+4000;slowStreak=0;particles.length=0;}
      }else slowStreak=0;
      const dt=prevT?Math.min(.045,rawDt/1000):.016;prevT=now;
      ctx.clearRect(0,0,w,h);
      // 1. Silky continuous tapered cursor ribbon (smooth quadratic segments)
      for(let i=ribbon.length-1;i>=0;i--){
        ribbon[i].age+=dt;
        if(ribbon[i].age>=ribbon[i].life)ribbon.splice(i,1);
      }
      if(ribbon.length>=2){
        ctx.save();
        ctx.lineCap='round';ctx.lineJoin='round';
        for(let i=1;i<ribbon.length;i++){
          const a=ribbon[i-1],b=ribbon[i];
          if(b.brk)continue;
          const dx=b.x-a.x,dy=b.y-a.y;
          if(dx*dx+dy*dy>22500)continue;
          const p=1-(b.age/b.life);
          if(p<=0)continue;
          ctx.strokeStyle=`rgba(${b.rgb},${p*b.alpha})`;
          ctx.lineWidth=Math.max(.6,p*b.w);
          ctx.beginPath();
          if(i>=2 && !a.brk && ((a.x-ribbon[i-2].x)**2+(a.y-ribbon[i-2].y)**2)<=22500){
            const mx1=(ribbon[i-2].x+a.x)*.5,my1=(ribbon[i-2].y+a.y)*.5;
            const mx2=(a.x+b.x)*.5,my2=(a.y+b.y)*.5;
            ctx.moveTo(mx1,my1);ctx.quadraticCurveTo(a.x,a.y,mx2,my2);
          }else{
            ctx.moveTo(a.x,a.y);ctx.lineTo(b.x,b.y);
          }
          ctx.stroke();
        }
        ctx.restore();
      }
      // 2. Scene-differentiated click ripples
      for(let i=ripples.length-1;i>=0;i--){
        const rp=ripples[i];rp.age+=dt;
        const p=rp.age/rp.life;
        if(p>=1){ripples.splice(i,1);continue;}
        const ease=1-Math.pow(1-p,3);
        const radius=rp.r0+(rp.r1-rp.r0)*ease;
        const alpha=(1-p)*rp.alpha;
        ctx.save();
        ctx.translate(rp.x,rp.y);
        if(rp.style==='double-gold'||rp.style==='celestial'){
          ctx.strokeStyle=`rgba(${rp.rgb},${alpha})`;
          ctx.lineWidth=1.4*(1-p*.45);
          ctx.beginPath();ctx.arc(0,0,radius,0,Math.PI*2);ctx.stroke();
          // Rotating 4-point star flare inside the ring
          ctx.rotate(ease*0.65);
          const sr=radius*.52*(1-p*.35);
          ctx.fillStyle=`rgba(255,248,225,${alpha*.85})`;
          ctx.beginPath();
          ctx.moveTo(0,-sr);ctx.quadraticCurveTo(0,0,sr,0);
          ctx.quadraticCurveTo(0,0,0,sr);ctx.quadraticCurveTo(0,0,-sr,0);
          ctx.quadraticCurveTo(0,0,0,-sr);ctx.fill();
        }else if(rp.style==='water'){
          ctx.strokeStyle=`rgba(${rp.rgb},${alpha})`;
          ctx.lineWidth=1.5*(1-p*.5);
          ctx.beginPath();ctx.arc(0,0,radius,0,Math.PI*2);ctx.stroke();
          if(p<.72){
            ctx.strokeStyle=`rgba(235,248,255,${alpha*.62})`;
            ctx.lineWidth=1;
            ctx.beginPath();ctx.arc(0,0,radius*.58,0,Math.PI*2);ctx.stroke();
          }
        }else{
          ctx.strokeStyle=`rgba(${rp.rgb},${alpha*.85})`;
          ctx.lineWidth=1.2*(1-p*.5);
          ctx.beginPath();ctx.arc(0,0,radius,0,Math.PI*2);ctx.stroke();
        }
        ctx.restore();
      }
      // 3. Particles
      for(let i=particles.length-1;i>=0;i--){
        const pt=particles[i];pt.age+=dt;
        const p=pt.age/pt.life;
        if(p>=1){particles.splice(i,1);continue;}
        pt.x+=pt.vx*dt;pt.y+=pt.vy*dt;pt.vx*=.94;pt.vy*=.94;
        if(pt.spin)pt.rot=(pt.rot||0)+pt.spin*dt;
        const alpha=Math.sin(Math.min(1,p*3)*Math.PI/2)*(1-p)*pt.alpha;
        drawParticle({...pt,r:pt.r*(1-p*.32)},alpha);
      }
      // 4. Q-version XiaoYuWan spring cursor mascot
      let chibiMoving=false;
      if(chibiState.active && chibiAllowed()){
        const goalX=Math.min(w-54,Math.max(4,chibiState.tx+18));
        const goalY=Math.min(h-54,Math.max(4,chibiState.ty+20));
        const k=210,damp=22;
        const ax=(goalX-chibiState.x)*k - chibiState.vx*damp;
        const ay=(goalY-chibiState.y)*k - chibiState.vy*damp;
        chibiState.vx+=ax*dt;chibiState.vy+=ay*dt;
        chibiState.x+=chibiState.vx*dt;chibiState.y+=chibiState.vy*dt;
        chibiState.squish=Math.max(0,chibiState.squish-dt*4.5);
        const bob=Math.sin(now*0.0042)*2.2;
        const tilt=Math.max(-14,Math.min(14,chibiState.vx*0.022));
        const sx=1+chibiState.squish*0.16,sy=1-chibiState.squish*0.13;
        chibiEl.style.transform=`translate3d(${chibiState.x.toFixed(1)}px,${(chibiState.y+bob).toFixed(1)}px,0) rotate(${tilt.toFixed(1)}deg) scale(${sx.toFixed(3)},${sy.toFixed(3)})`;
        const ae=document.activeElement;
        const typing=ae&&(ae.tagName==='INPUT'||ae.tagName==='TEXTAREA'||ae.isContentEditable);
        chibiEl.style.opacity=typing?'0.42':'0.96';
        chibiState.visible=true;
        chibiMoving=Math.abs(goalX-chibiState.x)>0.35||Math.abs(goalY-chibiState.y)>0.35||Math.abs(chibiState.vx)>1||Math.abs(chibiState.vy)>1||chibiState.squish>0.01;
      }else if(chibiState.visible){
        chibiState.visible=false;
        chibiEl.style.opacity='0';
      }
      if(particles.length||ripples.length||ribbon.length||chibiMoving)raf=requestAnimationFrame(loop);
      else prevT=0;
    }
    function wake(){if(!raf&&!document.hidden)raf=requestAnimationFrame(loop);}
    const control='button,a[href],input,select,textarea,summary,[contenteditable],[role=button],[role=tab],[role=switch],.tile,.house-modes';
    // Reading, image inspection and star picking need an unobstructed pointer.
    function quietSurface(target){
      return document.body.dataset.theme==='stars' ||
        !!target?.closest?.('#cbox,.chatbar,.lb,.tu-seaside-journal,.tu-daybook,.tu-seaside-album');
    }
    function isTypingOrHouse(){
      const ae=document.activeElement;
      if(ae&&(ae.tagName==='INPUT'||ae.tagName==='TEXTAREA'||ae.isContentEditable))return true;
      return document.body.dataset.scene==='house';
    }
    function handleMove(cx,cy,target){
      const now=performance.now();
      if(chibiAllowed()){
        if(!chibiState.active){
          chibiState.x=Math.min(w-54,Math.max(4,cx+18));
          chibiState.y=Math.min(h-54,Math.max(4,cy+20));
          chibiState.vx=chibiState.vy=0;
          chibiState.active=true;
        }
        chibiState.tx=cx;chibiState.ty=cy;
      }
      if(!reduced.matches&&document.documentElement.dataset.quality!=='low'&&trailMode!=='off'&&now>=degradedUntil){
        const quiet=quietSurface(target)||!!target?.closest?.(control);
        const dim=(isTypingOrHouse()?.24:1)*(quiet?.55:1);
        const th=currentTheme();
        const last=ribbon[ribbon.length-1];
        const brk=!last||(now-last.ts>140)||((cx-last.x)**2+(cy-last.y)**2>22500);
        ribbon.push({x:cx,y:cy,age:0,life:.30,ts:now,brk,rgb:th.ribbon,alpha:(trailMode==='normal'?.42:.28)*dim,w:trailMode==='normal'?2.6:1.9});
        if(ribbon.length>28)ribbon.shift();
        const gap=trailMode==='normal'?18:30;
        if(!quiet&&now-lastMove>=gap){
          lastMove=now;
          const maxP=document.documentElement.dataset.quality==='high'?60:30;
          if(particles.length<maxP){
            particles.push({
              x:cx+(Math.random()-.5)*5,y:cy+(Math.random()-.5)*5,
              vx:(Math.random()-.5)*16,vy:6+Math.random()*14,
              r:trailMode==='normal'?1.5+Math.random()*1.2:1.2+Math.random()*.9,
              age:0,life:.5+Math.random()*.32,
              alpha:(trailMode==='normal'?.8:.56)*dim,
              rgb:th.palette[Math.floor(Math.random()*th.palette.length)],
              shape:th.shape,rot:Math.random()*Math.PI,spin:th.spin?(Math.random()-.5)*3.2:0
            });
          }
        }
      }
      wake();
    }
    window.tideStagePointer=(cx,cy)=>{
      if(document.hidden||!Number.isFinite(cx+cy))return;
      handleMove(cx,cy,document.body);
    };
    document.addEventListener('pointermove',e=>{
      if(e.pointerType!=='mouse'||document.hidden)return;
      handleMove(e.clientX,e.clientY,e.target);
    },{capture:true,passive:true});
    const hideChibi=()=>{chibiState.active=false;chibiState.visible=false;chibiEl.style.opacity='0';};
    document.addEventListener('mouseleave',hideChibi,{passive:true});
    window.addEventListener('blur',hideChibi,{passive:true});
    document.addEventListener('pointerdown',e=>{
      if(chibiState.active&&chibiAllowed()&&e.pointerType==='mouse'&&e.button===0){
        chibiState.squish=1;wake();
      }
      if(reduced.matches||!e.isTrusted||e.button!==0||document.hidden)return;
      if(quietSurface(e.target)||e.target.closest(control))return;
      const th=currentTheme();
      const primary=!!e.target.closest('.tu-primary,.wearbtn,#csend,.shore-play,.chip:not(:disabled)');
      ripples.push({
        x:e.clientX,y:e.clientY,r0:4,r1:primary?46:32,
        age:0,life:.48,alpha:primary?.82:.56,
        rgb:primary?'248,220,152':th.ripple,
        style:primary?'double-gold':th.ringStyle
      });
      const limit=({low:0,auto:30,high:60})[document.documentElement.dataset.quality]??30;
      const sparks=Math.min(limit-particles.length,primary?8:5);
      for(let i=0;i<sparks;i++){
        const ang=(Math.PI*2*i/sparks)+(Math.random()-.5)*.38;
        const spd=28+Math.random()*42;
        particles.push({
          x:e.clientX,y:e.clientY,vx:Math.cos(ang)*spd,vy:Math.sin(ang)*spd,
          r:primary?1.9+Math.random()*.9:1.4+Math.random()*.7,
          age:0,life:.44+Math.random()*.24,alpha:.88,
          rgb:primary?'252,228,166':th.palette[i%th.palette.length],
          shape:primary?'diamond':th.shape,
          rot:ang,spin:th.spin||primary?(Math.random()-.5)*4.5:0
        });
      }
      wake();
    },{capture:true,passive:true});
    // The active nav item owns its underline, including keyboard navigation.
    window.addEventListener('hashchange',()=>{
      const view=document.getElementById('view');
      if(!view || reduced.matches)return;
      view.classList.remove('tu-page-enter');
      void view.offsetWidth;
      view.classList.add('tu-page-enter');
    });

    // Native borderless game window controls integrated directly into #topbar (no double Win32 title bar!)
    const topbar = document.getElementById('topbar');
    const wv = window.chrome?.webview;
    if (topbar && wv && navigator.userAgent.includes('ChaoxiWindows')) {
      const box = document.createElement('div');
      box.className = 'tu-win-ctrls';
      const mk = (sym, title, cmd, cls = '') => {
        const b = document.createElement('button');
        b.type = 'button'; b.className = 'tu-win-btn ' + cls; b.title = title; b.setAttribute('aria-label', title);
        b.innerHTML = sym;
        b.onclick = e => { e.stopPropagation(); wv.postMessage(cmd); };
        return b;
      };
      const pet=mk('<svg viewBox="0 0 16 16"><path d="M2 8Q7 1 12 7L15 4V12L12 9Q7 15 2 8Z" fill="none" stroke="currentColor" stroke-width="1.5"/><circle cx="6" cy="7.5" r="1" fill="currentColor"/></svg>','桌宠模式','win:pet','pet-launch');
      const dock=document.createElement('div');
      dock.className='pet-dock';
      const grip=document.createElement('button');
      grip.textContent='移动';
      grip.onpointerdown=e=>{if(e.button===0)wv.postMessage('win:drag');};
      const restore=document.createElement('button');
      restore.textContent='返回潮汐';
      restore.onclick=()=>wv.postMessage('win:restore');
      dock.append(grip,restore);
      document.body.append(dock);
      const syncPetPointer=()=>wv.postMessage(!reducedUI.matches && !document.hidden &&
        document.documentElement.classList.contains('desktop-pet')?'pet:track':'pet:stop');
      reducedUI.addEventListener('change',syncPetPointer);
      document.addEventListener('visibilitychange',syncPetPointer);
      wv.addEventListener('message',e=>{
        if(typeof e.data==='string' && e.data.startsWith('pet:cursor:')){
          if(!reducedUI.matches && document.documentElement.classList.contains('desktop-pet')){
            const [,,x,y,w,h]=e.data.split(':').map(Number);
            if(w>0 && h>0) window.stagePointer?.(x*innerWidth/w,y*innerHeight/h);
          }
        }else if(typeof e.data==='string' && e.data.startsWith('display:')){
          document.documentElement.dataset.power=e.data.slice(8);
          window.dispatchEvent(new Event('tide-display'));
          window.syncStage?.();
        }else if(e.data==='pet:on'||e.data==='pet:off'){
          document.documentElement.classList.toggle('desktop-pet',e.data==='pet:on');
          window.syncStage?.();
          syncPetPointer();
          window.dispatchEvent(new Event('tide-display'));
          requestAnimationFrame(()=>{
            window.syncStage?.();
            Tide.stage()?.fit?.();
          });
        }else if(e.data==='tide:open')wv.postMessage('win:restore');
      });
      const leavePet=()=>{
        if(document.documentElement.classList.contains('desktop-pet'))wv.postMessage('win:restore');
      };
      window.addEventListener('hashchange',leavePet);
      window.addEventListener('keydown',e=>{if(e.key==='Escape')leavePet();});
      box.append(pet,
        mk('<svg viewBox="0 0 12 12"><path d="M2 6h8" stroke="currentColor" stroke-width="1.5" stroke-linecap="round"/></svg>', '最小化', 'win:min'),
        mk('<svg viewBox="0 0 12 12"><rect x="2.2" y="2.2" width="7.6" height="7.6" rx="1.2" fill="none" stroke="currentColor" stroke-width="1.5"/></svg>', '最大化 / 还原', 'win:max'),
        mk('<svg viewBox="0 0 12 12"><path d="M2.6 2.6l6.8 6.8M9.4 2.6l-6.8 6.8" stroke="currentColor" stroke-width="1.5" stroke-linecap="round"/></svg>', '关闭', 'win:close', 'tu-win-close')
      );
      topbar.appendChild(box);
      topbar.addEventListener('pointerdown', e => {
        if (e.button !== 0 || e.target.closest('button,a,input,select,.nav-item')) return;
        wv.postMessage('win:drag');
      });
      topbar.addEventListener('dblclick', e => {
        if (e.target.closest('button,a,input,select,.nav-item')) return;
        wv.postMessage('win:max');
      });
    }
  })();
  return {home,reveal,open,close,receive,title,leave,redact,telemetry,diagnostics,schedule,loadManifest,curated,trySkin,wearSkin,recentLooks,outfitMeta,isLookStarred,toggleLookStar,rememberLook,fittingRoom,cancelFitting,renderModelParts,settings};
})();
