(function () {
  var result = window.__desktopSmoke = {complete:false, checks:[]};
  function delay(ms) { return new Promise(function (resolve) { setTimeout(resolve, ms); }); }
  async function until(read, timeout) {
    var deadline = performance.now() + timeout;
    while (performance.now() < deadline) {
      var value = read();
      if (value) return value;
      await delay(100);
    }
    throw new Error('等待超时 '+String(read).slice(0,120));
  }
  function verify(condition, message) { if (!condition) throw new Error(message); }
  async function check(name, run) {
    try { result.checks.push({name:name, pass:true, details:await run() || ''}); }
    catch (error) { result.checks.push({name:name, pass:false, details:error.message}); }
  }
  async function page(name, hash, selector) {
    location.hash = hash;
    await until(function(){return document.getElementById('ttl').textContent === name;},5000);
    return until(function () {
      var view = document.getElementById('view');
      return view && !view.querySelector('.loading,.sk') && view.querySelector(selector);
    },8000);
  }

  (async function () {
    if(window.__captureActions){
      await check('离线动作预览',async()=>{
        await page('小鱼丸','#/chat','#cin');
        await until(()=>window.stageReady&&window.stageCatalog,30000);
        document.getElementById('stageActions').click();
        const actor=Tide.stage();
        result.previews={};result.missing=[];
        for(const b of document.querySelectorAll('.tu-drawer [data-action]')){
          const id=b.dataset.action,key='tide.ui.preview.'+id;
          localStorage.removeItem(key);
          b.click();
          try{
            await until(()=>localStorage.getItem(key),3500);
            result.previews[id]=JSON.parse(localStorage.getItem(key));
          }catch{result.missing.push(b.textContent);}
          document.querySelector('.tu-playbar button').click();
          await delay(130);
          verify(actor===Tide.stage(),'舞台已更换');
        }
        verify(Object.keys(result.previews).length===52,'未采集全部预览');
      });
      return;
    }
    if(window.__roomUI){await checkRoom();return;}
    await check('Windows EXE 的 WebView2 首屏', async function () {
      var composer = await page('小鱼丸','#/chat','#cin');
      verify(getComputedStyle(document.documentElement).getPropertyValue('--moonlight').trim()==='#b9caff','共享配色未加载');
      verify(composer.getBoundingClientRect().width > 100, '输入框未布局');
      verify(document.getElementById('ver').textContent.includes('2.8.5'), '桌面版本应为 2.8.5');
      verify(document.getElementById('csend').getBoundingClientRect().height > 10, '发送按钮不可见');
      verify(document.querySelector('#topbar #nav [data-k="physio"]'),'生理面板不在顶部');
      verify(!document.querySelector('#side .nav-item'),'左栏仍然包含导航');
      verify(document.querySelector('#topbar').getBoundingClientRect().height <= 70,'导航仍占满窗口高度');
      verify(document.querySelector('#side').getBoundingClientRect().height >= 250,'Live2D 左栏高度不足');
      verify(!/重说|找话|换话题/.test(document.querySelector('#actions').textContent),'聊天工具条仍有已移除按钮');
      var portrait = document.getElementById('chatHeadAvatar');
      await until(function () { return portrait?.naturalWidth === 470 && portrait.naturalHeight === 470; },5000);
      verify(portrait.src.endsWith('/her-temp.webp'),'聊天仍使用旧头像');
      return '新版本、聊天输入框和发送按钮已渲染';
    });
    await check('聊天历史和服务器连接', async function () {
      var response = await fetch('api/chat/boot?n=3');
      verify(response.ok && response.headers.get('X-Source') === 'live','聊天接口没有返回在线数据');
      var data = await response.json();
      verify(data.ok && Array.isArray(data.items),'聊天数据格式不对');
      if (!data.items.length) {
        await until(function(){return !document.querySelector('#cbox .crow') && document.querySelector('#cbox .sys');},5000);
        return '重置后的对话为空且在线';
      }
      await until(function(){return document.querySelectorAll('#cbox .msg').length > 0;},8000);
      return '聊天历史已绘制';
    });
    await check('Live2D', async function () {
      await until(function(){return document.querySelector('#stagePane.ok');},55000);
      var frame=document.getElementById('stageFrame');
      var stage=frame.contentDocument.querySelector('canvas');
      verify(stage.width > 8 && frame.contentDocument.body.dataset.live2d === 'ready','Live2D 未就绪');
      var avatar = frame.contentWindow.PhysioStudio.avatar;
      var rect = avatar.host.getBoundingClientRect();
      var model = avatar.model;
      verify(Math.abs(avatar.app.screen.width-rect.width)<2 && Math.abs(avatar.app.screen.height-rect.height)<2,
        '首帧画布与舞台尺寸不一致');
      verify(Math.abs(model.position.x-rect.width/2)<1 && Math.abs(model.position.y-rect.height/2)<1 &&
        model.internalModel.originalHeight*model.scale.y <= rect.height+1,'首帧模型没有居中完整显示');
      var modelFetch = frame.contentWindow.performance.getEntriesByType('resource')
        .find(function (item) { return item.name.endsWith('.moc3'); });
      verify(!!modelFetch && modelFetch.name.includes('/stage-assets/'),'模型没有从本地包加载');
      var timing = frame.contentWindow.performance;
      var gl = frame.contentWindow.PhysioStudio.avatar.app.renderer.gl;
      var gpuInfo = gl.getExtension('WEBGL_debug_renderer_info');
      result.live2d = {
        fromHomeMs:Math.round(timing.timeOrigin - performance.timeOrigin + (frame.contentWindow.PhysioStudio.readyAt || timing.now())),
        stageMs:Math.round(frame.contentWindow.PhysioStudio.readyAt || timing.now()),
        renderer:gpuInfo ? gl.getParameter(gpuInfo.UNMASKED_RENDERER_WEBGL) : gl.getParameter(gl.RENDERER),
        marks:timing.getEntriesByType('mark').map(function(entry) {
          return {name:entry.name,ms:Math.round(entry.startTime)};
        }),
        resources:timing.getEntriesByType('resource').map(function(entry) {
          return {file:decodeURIComponent(new URL(entry.name).pathname).split('/').pop(),
            start:Math.round(entry.startTime),end:Math.round(entry.responseEnd),bytes:entry.encodedBodySize};
        })
      };
      return '真实模型已渲染，本地 moc3 读取 ' + Math.round(modelFetch.duration) + ' ms';
    });
    if (window.__stageBenchmark) { result.complete = true; return; }
    await check('Live2D 加载占位及窗口缩放',async function () {
      var pane = document.getElementById('stagePane');
      var frame = document.getElementById('stageFrame');
      var avatar = frame.contentWindow.PhysioStudio.avatar;
      pane.classList.remove('ok');
      try { verify(getComputedStyle(frame).visibility === 'hidden','未就绪时仍露出模型画布'); }
      finally { pane.classList.add('ok'); }
      var before = avatar.host.clientHeight;
      try {
        frame.style.height = '63%';
        await until(function () {
          var h = avatar.host.clientHeight;
          return h < before && Math.abs(avatar.app.screen.height-h)<1 && Math.abs(avatar.model.position.y-h/2)<1;
        },3500);
      } finally { frame.style.height = ''; }
      await until(function () { return avatar.app.screen.height === avatar.host.clientHeight && avatar.host.clientHeight === before; },3500);
      return '隐藏未就绪画布，首帧完整居中，缩放时画布与角色同步重排';
    });
    for (var paint = 0; paint < 20 && document.querySelector('#chatskel'); paint++) await delay(120);
    window.chrome.webview.postMessage('chat-preview');
    await delay(500);
    await check('聊天背景持续动效与气泡',async function(){
      const play=document.querySelector('.chat-intro');
      const light=document.querySelector('.chat-reflections');
      verify(light && getComputedStyle(light).pointerEvents==='none' && !document.querySelector('.tide-play'),'背景可交互');
      if(!play)return '已有历史消息，保留阅读区';
      const choose=i=>{Tide.weather();const d=document.querySelector('.tide-sheet[open]');d.querySelector('.tide-choices').children[i].click();d.close()};
      try{
        choose(4);await delay(950);
        window.chrome.webview.postMessage('chat-night-preview');await delay(420);
        if(!matchMedia('(prefers-reduced-motion: reduce)').matches)
          verify(light.getAnimations({subtree:true}).some(a=>a.animationName==='coast-current' && a.playState==='running'),'海面没有持续动态');
        if(!matchMedia('(prefers-reduced-motion: reduce)').matches)
          verify(light.getAnimations({subtree:true}).filter(a=>a.animationName==='bay-meteor').length===2,'夜间流星缺失');
        const status=document.querySelector('#mhead .cctop');
        status.click();
        verify(status.getAttribute('aria-expanded')==='true' && document.querySelector('#ccbody').offsetHeight>0,'状态卡未展开');
        status.click();
        verify(!document.querySelector('.phrase-toggle,#chatPhrases,.cquick,.chat-start'),'聊天页仍有预设短语');
        verify(document.querySelector('.chatbar .voice-ask')?.offsetWidth>0,'语音开关不可见');
        const box=play.closest('#cbox'),intro=play,who=chatLastWho,ts=chatLastTs;
        const sample=[['her','你看右边那艘小船'],['me','白帆那艘？'],['her','嗯！刚才还在灯塔边上呢，扭头跟你说句话的工夫，都快跑出画面了。'],['me','那再坐一会儿，看看它往哪儿去。']];
        try{
          box.replaceChildren(...sample.map(([who,text],i)=>chatMessageEl({who,text,ts:Date.now()/1000-60+i*12},{})));
          for(const [slot,period] of [[4,'night'],[2,'day']]){
            choose(slot);await delay(980);
            verify(light.isConnected && document.elementFromPoint(box.getBoundingClientRect().left+10,box.getBoundingClientRect().top+10)!==light,'背景挡住消息');
            const bubbles=box.querySelectorAll('.crow .msg');
            for (const control of ['#mhead','#ccard','.chatbar']){
              const paint=getComputedStyle(document.querySelector(control)).backgroundImage;
              const stops=[...paint.matchAll(/rgb\((\d+), (\d+), (\d+)\)/g)];
              verify(stops.length>0 && stops.every(stop=>Number(stop[1])<140 && Number(stop[2])<155),control+' 出现亮底 '+paint);
            }
            const bar=document.querySelector('#topbar');
            verify(parseFloat(getComputedStyle(bar,'::before').height)<=6 && bar.querySelector('.tide-ribbon').offsetHeight<=10,'顶栏流光进入文字区');
            verify(bubbles.length>=4 && [...bubbles].every(b=>getComputedStyle(b).backgroundImage.includes('gradient') && b.offsetHeight>20),'气泡样式丢失');
            window.chrome.webview.postMessage('bubble-'+period+'-preview');await delay(480);
          }
        }finally{box.replaceChildren(intro);chatLastWho=who;chatLastTs=ts}
      }finally{choose(0)}
    });
    await delay(230);
    await check('首页、非遮挡抽屉与快捷换装',async()=>{
      const frame=document.getElementById('stageFrame'),actor=Tide.stage();
      const home=await page('首页','#/home','.tu-home');
      await delay(1100);
      window.chrome.webview.postMessage('flow-01');await delay(460);
      verify(home.clientHeight>200&&frame.clientWidth>180,'首页角色或信息未显示');
      await page('小鱼丸','#/chat','#cin');
      await until(()=>!document.getElementById('stageActions').disabled,4500);
      const panel=()=>document.querySelector('.tu-drawer');
      function checkBounds(){
        const a=frame.getBoundingClientRect(),b=panel().getBoundingClientRect();
        verify(a.width>140&&a.height>130&&frame.contentWindow.PhysioStudio.avatar.app.screen.height>120,'角色画布尺寸过小 '+a.width+'×'+a.height);
        verify(a.right<=b.left+1||a.bottom<=b.top+1,'抽屉遮挡立绘');
        verify(b.height>200&&panel().querySelector('.tu-list').clientHeight>60,'内容区高度异常');
      }
      document.getElementById('stageActions').click();await delay(360);checkBounds();
      await until(()=>panel().querySelectorAll('[data-preview] img').length===52&&[...panel().querySelectorAll('[data-preview] img')].every(img=>img.naturalWidth>0),5000);
      verify([...panel().querySelectorAll('[data-preview] img')].every(img=>img.naturalWidth>0),'预览解码失败');
      const search=panel().querySelector('input');
      search.value='举手';search.dispatchEvent(new Event('input'));
      const chosen=panel().querySelector('[data-action]');
      verify(chosen?.textContent==='举手','中文检索失败');
      chosen.click();
      await until(()=>panel().querySelector('.tu-state').textContent.includes('播放中'),4500);
      await delay(460);window.chrome.webview.postMessage('flow-02');await delay(480);
      const savedStars=localStorage.getItem('tide.ui.stars');
      try{
        verify(panel().querySelector('[data-preview] img')?.naturalWidth>0,'未缓存真实动作预览');
        const star=panel().querySelector('.tu-icon');
        if(star.getAttribute('aria-pressed')!=='true')star.click();
        for(const tab of ['收藏','最近']){
          [...panel().querySelectorAll('.tu-tab')].find(b=>b.textContent===tab).click();
          verify(panel().querySelector('[data-action]')?.textContent==='举手',tab+'未显示动作');
        }
      }finally{
        if(savedStars===null)localStorage.removeItem('tide.ui.stars');else localStorage.setItem('tide.ui.stars',savedStars);
      }
      panel().querySelector('.tu-playbar button').click();
      await until(()=>!actor.motionBusy,2000);
      panel().querySelector('.tu-playbar button:last-child').click();
      panel().querySelector('.stage-picker-head button').click();
      document.getElementById('stageQuick').click();await until(()=>panel().querySelector('.tu-tabs'),10000);
      await delay(360);checkBounds();window.chrome.webview.postMessage('flow-03');await delay(450);
      verify(actor===Tide.stage(),'新增了角色实例');
      const tabByName=name=>[...panel().querySelectorAll('.tu-tab')].find(b=>b.textContent===name);
      tabByName('模型部件').click();
      const original=actor.outfit.Clothes5;
      const tail=()=>panel().querySelector('[role=switch]');
      verify(tail()?.textContent==='尾巴','模型部件不存在');
      tail().click();
      await until(()=>Math.abs(actor.outfit.Clothes5-original)>.9,2500);
      tail().click();
      await until(()=>Math.abs(actor.outfit.Clothes5-original)<.1,2500);
      verify(actor.outfit.Clothes1===1&&actor.outfit.Clothes4===1,'尾巴开关改变了短裙或脱鞋');
      tabByName('常用').click();
      verify(!home.textContent.includes('未确认的事'),'首页暴露内部指令');
      const savedFetch=window.fetch,savedCache=cache,oldChoice=outfitChoice;
      const oldStorage=Object.entries(localStorage);
      try{
        const first=panel().querySelector('.tu-choice:enabled');
        if(first){
          let received;
          cache={...cache};
          window.fetch=(url,opts)=>{
            if(String(url).endsWith('wardrobe/wear')){
              received=JSON.parse(opts.body).id;
              return Promise.resolve(Response.json({ok:true,name:'测试换装'}));
            }
            return savedFetch(url,opts);
          };
          first.click();
          await until(()=>received&&document.querySelector('#mhead .cc-outfit').textContent==='测试换装',2500);
          verify(panel().querySelector('.tu-choice[aria-pressed=true]'),'抽屉未同步衣柜状态');
        }
      }finally{
        window.fetch=savedFetch;cache=savedCache;outfitChoice=oldChoice;
        for(const key of ['fb:wardrobe','fb:outfit-choice','tide.ui.worn','tide.ui.wearCounts']){
          const saved=oldStorage.find(([k])=>k===key);
          if(saved)localStorage.setItem(key,saved[1]);else localStorage.removeItem(key);
        }
        refreshOutfitLabels();
      }
      TideUI.close();
      try{
        window.chrome.webview.postMessage('test-narrow');await until(()=>innerWidth===390,3500);
        document.querySelector('.mobile-stage').click();
        document.getElementById('stageActions').click();await delay(450);checkBounds();
        window.chrome.webview.postMessage('flow-04');await delay(550);
        verify(document.querySelector('#nav [data-k=more]').getBoundingClientRect().right<=390,'导航溢出');
      }finally{
        TideUI.close();document.body.classList.remove('show-stage');
        window.chrome.webview.postMessage('test-wide');await until(()=>innerWidth>720,3500);
      }
      await page('控制台','#/console','.mon-console');
      const dev=[...document.querySelectorAll('#actions button')].find(b=>b.textContent==='开发者设置');
      verify(dev,'缺少调试入口');dev.click();await delay(2600);
      const fps=Number(document.querySelector('#tu-dev dd').textContent);
      verify(fps>0&&fps<=1000,'FPS 异常 '+fps);
      const stamp=frame.contentWindow.performance.now();
      const measure=frames=>actor.diagnostics.call({...actor,frames}).averageFPS;
      verify(measure([stamp,stamp])===0&&measure([stamp-.1,stamp])===0,'重复或极短采样异常');
      verify(measure(Array.from({length:61},(_,i)=>stamp-1000+i*1000/60))===60,'正常帧率计算错误');
      window.chrome.webview.postMessage('flow-05');await delay(350);
      document.getElementById('tu-dev').close();
      await page('小鱼丸','#/chat','#cin');
      TideUI.close();
    });
    await check('休息状态与舞台回执恢复',async()=>{
      const original=window.fetch,send=window.sendStageCommand;
      try{
        window.fetch=(url,opts)=>{
          if(url==='api/life')return Promise.resolve(Response.json({now:{asleep:true,activity:'做饭'}}));
          if(url==='api/chat/day')return Promise.resolve(Response.json({activity:'去上课'}));
          return original(url,opts);
        };
        const home=await page('首页','#/home','.tu-home');
        await until(()=>home.textContent.includes('睡着了'),10000);
        verify(!/做饭|去上课/.test(home.textContent),'睡眠时错误显示活动');
        window.fetch=original;
        await page('小鱼丸','#/chat','#cin');
        window.sendStageCommand=()=>{};
        document.getElementById('stageActions').click();
        const action=document.querySelector('.tu-drawer [data-action]');
        action.click();verify(action.disabled,'等待期间未锁定');
        TideUI.receive({type:'chaoxi-dance',playing:true,request:-1});
        verify(action.disabled,'旧回执干扰');
        await until(()=>!action.disabled,11500);
      }finally{window.fetch=original;window.sendStageCommand=send;TideUI.close();await page('小鱼丸','#/chat','#cin');}
    });
    await check('三主题组件状态与跨页单实例舞台',async()=>{
      const savedTheme=document.body.dataset.theme;
      const probe=document.createElement('div');
      probe.style.cssText='position:fixed;left:-9999px;top:0;visibility:hidden';
      document.body.appendChild(probe);
      try{
        const accents=new Set();
        for(const t of ['ocean','hearth','stars']){
          document.body.dataset.theme=t;
          accents.add(getComputedStyle(document.body).getPropertyValue('--tu-accent').trim());
        }
        verify(accents.size===3,'三套主题强调色未区分');
        for(const cls of ['tu-primary','tu-secondary','tu-text','tu-icon','tu-tool','tu-choice','tu-tab','tu-switch','tu-emotion']){
          const b=document.createElement('button');b.className='tu-control '+cls;b.textContent='x';
          probe.appendChild(b);
          b.setAttribute('aria-pressed','true');
          verify(getComputedStyle(b).borderColor!=='rgba(0, 0, 0, 0)','选中态缺少边框 '+cls);
          b.setAttribute('aria-busy','true');
          verify(getComputedStyle(b).pointerEvents==='none'&&getComputedStyle(b).cursor==='progress','加载态异常 '+cls);
          b.removeAttribute('aria-busy');b.disabled=true;
          verify(parseFloat(getComputedStyle(b).opacity)<=0.55&&getComputedStyle(b).cursor==='not-allowed','禁用态异常 '+cls);
        }
        const rng=document.createElement('input');rng.type='range';rng.className='tu-range';rng.disabled=true;
        probe.appendChild(rng);
        verify(parseFloat(getComputedStyle(rng).opacity)<=0.55&&getComputedStyle(rng).cursor==='not-allowed','滑杆禁用态异常');
      }finally{
        probe.remove();
        if(savedTheme)document.body.dataset.theme=savedTheme;
      }
      const actor=Tide.stage();
      verify(actor&&actor.app.ticker.started,'聊天页舞台未运行');
      const btn=document.getElementById('stageActions');
      btn.focus();btn.click();
      verify(!!document.querySelector('.tu-drawer'),'抽屉未打开');
      document.dispatchEvent(new KeyboardEvent('keydown',{key:'Escape',bubbles:true}));
      verify(!document.querySelector('.tu-drawer'),'Esc 未关闭抽屉');
      verify(document.activeElement===btn,'Esc 关闭后未恢复焦点');
      try{
        await page('生理面板','#/physio','.physio-page');
        await delay(300);
        verify(!actor.app.ticker.started,'生理页期间共享舞台未暂停');
        await page('关于','#/about','.ab-foot');
        await delay(250);
        verify(!actor.app.ticker.started,'非舞台页期间共享舞台未暂停');
      }finally{
        await page('小鱼丸','#/chat','#cin');
      }
      await until(()=>actor.app.ticker.started,3000);
      verify(Tide.stage()===actor,'切页返回后舞台实例变化');
      return '3主题+9类控件状态+Esc焦点恢复+跨页单实例通过';
    });
    await check('桌宠和舞台状态',async()=>{
      await page('小鱼丸','#/chat','#cin');
      const actor=Tide.stage();
      const original=actor.outfit.Clothes5;
      try{
        for(const visible of [true,false]){
          actor.setOutfit({tail:visible});
          await until(()=>actor.outfit.Clothes5===Number(visible),3000);
          document.querySelector('.pet-launch').click();
          await until(()=>document.documentElement.classList.contains('desktop-pet'),4000);
          await delay(500);
          const dock=document.querySelector('.pet-dock').getBoundingClientRect();
          const frame=document.getElementById('stageFrame');
          const rect=frame.getBoundingClientRect();
          verify(dock.height>0&&dock.left>=0&&dock.right<=innerWidth&&dock.bottom<=innerHeight,'桌宠缺少返回入口');
          verify(rect.width>0&&rect.height>0&&rect.top>=0&&rect.bottom<=dock.top&&
            document.elementFromPoint(rect.left+rect.width/2,rect.top+rect.height/2)===frame,'桌宠舞台隐藏或被遮挡');
          verify(frame.contentDocument.querySelector('canvas')?.offsetWidth>0,'桌宠画布未展开');
          if(visible)window.chrome.webview.postMessage('flow-08');
          await delay(400);
          verify(Tide.stage()===actor&&actor.app.ticker.started,'桌宠舞台未启动');
          document.querySelector('.pet-dock button:last-child').click();
          await until(()=>!document.documentElement.classList.contains('desktop-pet'),3500);
          verify(actor.outfit.Clothes5===Number(visible)&&actor.outfit.Clothes1===1&&actor.outfit.Clothes4===1,'桌宠改变服装');
        }
      }finally{
        actor.setOutfit({tail:original>.5});
        window.chrome.webview.postMessage('win:restore');
      }
    });
    await check('独立衣柜展台、资源清单与灯塔湾沉浸模式',async()=>{
      const actor=Tide.stage(),savedLooks=localStorage.getItem('tide.ui.looks');
      try{
        const manifest=await TideUI.loadManifest();
        verify(manifest&&Object.keys(manifest.outfits||{}).length===7,'精选衣柜应为七套');
        await page('衣柜','#/wardrobe','.tu-wspot');
        await delay(350);
        verify(document.body.classList.contains('wardrobe-mode'),'衣柜未进入独立展示模式');
        verify(Tide.stage()===actor,'衣柜创建了额外 Live2D 实例');
        if(innerWidth>900)verify(document.getElementById('stageFrame').clientWidth>180,'桌面衣柜未复用 Live2D 展示区');
        verify(document.querySelectorAll('.set-preview').length===7,'精选造型展示不全');
        const cards=[...document.querySelectorAll('.set-preview')];
        if(cards.length>1){
          const other=cards.find(c=>!c.classList.contains('on'))||cards[0];
          other.querySelector('.tu-set-prev').click();
          verify(document.querySelector('.tu-wstatus').textContent.includes('试穿预览中'),'衣柜预览状态未切换');
          document.querySelector('.tu-wspot-actions button:last-child').click();
          verify(document.querySelector('.tu-wstatus').textContent.includes('当前穿着'),'衣柜未恢复当前穿着');
        }
        const firstStar=document.querySelector('.tu-set-star');
        if(firstStar){
          firstStar.click();
          const favBtn=document.querySelector('.tu-wbar .tu-tab');
          favBtn.click();
          verify(document.querySelectorAll('.set-preview').length>=1,'衣柜收藏筛选无结果');
          favBtn.click();
        }
        window.chrome.webview.postMessage('wardrobe-preview');await delay(350);
        const scene=await page('看海','#/sea','.sea-scene');
        await until(()=>scene.querySelector('[data-sea-immersive]')&&scene.querySelector('.shore-extra'),5000);
        scene.querySelector('[data-sea-immersive]').click();
        verify(scene.classList.contains('tu-immersive')&&document.body.classList.contains('sea-immersive'),'灯塔湾沉浸模式未生效');
        verify(!scene.querySelector('.tu-immersive-exit').hidden,'缺少退出沉浸按钮');
        window.dispatchEvent(new KeyboardEvent('keydown',{key:'Escape',bubbles:true}));
        verify(!scene.classList.contains('tu-immersive'),'Esc 未退出沉浸模式');
        scene.querySelector('.shore-bottle').click();
        verify(scene.querySelector('.shore-talk').classList.contains('bottle-mode'),'漂流瓶信件样式未生效');
        scene.querySelector('.shore-bottle').click();
        verify(!scene.querySelector('.shore-talk').classList.contains('bottle-mode'),'漂流瓶取消后未恢复');
        scene.querySelector('.shore-extra').click();
        verify([...scene.querySelectorAll('.play-rack-title')].map(n=>n.textContent).join('/')==='海边随玩/海边互动/回忆与氛围','一起玩分组标题缺失');
        scene.querySelector('.passage-launch').click();
        const order=key=>document.querySelector('.passage [data-order="'+key+'"]');
        const sail=key=>order(key).click();
        window.chrome.webview.postMessage('flow-09');await delay(500);
        sail('北');order('退').click();
        for(const dir of ['北','北','东','东'])sail(dir);
        verify(order('南')?.classList.contains('guide'),'返航缺少灯塔引导');
        document.querySelector('.passage').close();
        scene.querySelector('.passage-launch').click();
        for(const dir of ['南','南','西','西'])sail(dir);
        order('存').click();
        verify(Tide.recall('夜航').turns===8&&document.querySelector('.passage-card'),'夜航存档缺失');
        document.querySelector('dialog[open]').close();
        window.chrome.webview.postMessage('sea-preview');await delay(350);
        return '独立衣柜展台+7套Manifest+单实例Live2D+灯塔湾沉浸与漂流瓶通过';
      }finally{
        if(savedLooks===null)localStorage.removeItem('tide.ui.looks');else localStorage.setItem('tide.ui.looks',savedLooks);
        await page('小鱼丸','#/chat','#cin');
      }
    });
    await check('星海记忆与生活模块重构',async()=>{
      try{
        await page('记忆星图','#/star','#starcanvas');
        const toggle=document.querySelector('[data-star-view]');
        verify(!!toggle,'星图缺少列表切换按钮');
        toggle.click();
        verify(!document.querySelector('.tu-star-list').hidden&&toggle.textContent==='星图','星图列表视图未打开');
        toggle.click();
        verify(document.querySelector('.tu-star-list').hidden,'星图列表视图未收起');
        await page('概览','#/overview','.tiles');
        verify(getComputedStyle(document.querySelector('.tile .tn')).color===getComputedStyle(document.querySelector('.hero .hn')).color,'概览入口与标题色不一致');
        window.chrome.webview.postMessage('overview-preview');await delay(300);
        await page('日记本','#/diary','#view > *');
        if(document.querySelector('.tu-diary-shell')){
          verify(getComputedStyle(document.querySelector('.tu-diary-pages .dgrid')).display==='flex','日记本未切换为单栏阅读流');
        }
        await page('时间线','#/timeline','#view > *');
        if(document.querySelector('.tl')){
          verify(!!document.querySelector('.tu-tl-filters'),'时间线缺少类型筛选条');
        }
        document.querySelector('#nav [data-k=more]').click();
        [...document.querySelectorAll('.tide-menu button')].find(b=>b.textContent.includes('日常小事')).click();
        verify(!!document.querySelector('dialog.tu-daybook[open]'),'日常小事样式未挂载');
        document.querySelector('dialog.tu-daybook[open]').close();
        Tide.journal();
        verify(!!document.querySelector('dialog.tu-seaside-journal[open]'),'海边回忆样式未挂载');
        document.querySelector('dialog.tu-seaside-journal[open]').close();
        return '星图列表切换+概览非对称展板+日记单栏书页+时间线筛选+海边弹窗通过';
      }finally{
        await page('小鱼丸','#/chat','#cin');
      }
    });
    await check('系统设置、天气模式与关于页',async()=>{
      try{
        await page('设置','#/settings','.tu-settings');
        verify(document.querySelectorAll('.tu-set-nav .tu-tab').length===12,'设置分类缺失');
        document.querySelectorAll('.tu-set-nav .tu-tab')[1].click();
        verify(document.querySelector('.tu-set-card h2').textContent==='动效与拖尾','设置分类切换失败');
        Tide.weather();
        verify(!!document.querySelector('.sky-sheet .tu-sky-mode'),'天气弹窗缺少模式标识');
        document.querySelector('.sky-sheet[open]').close();
        window.tidePreferences();
        verify(document.querySelectorAll('.tu-presence-sheet h3').length===2,'提醒与陪伴缺少分组标题');
        document.querySelector('.tu-presence-sheet[open]').close();
        await page('关于','#/about','.about-ver');
        verify(!!document.querySelector('.ab-logo')&&!!document.querySelector('.ab-foot a'),'关于页品牌标识或授权链接缺失');
        return '统一设置4分类+天气模式标识+提醒分组+独立品牌关于页通过';
      }finally{
        await page('小鱼丸','#/chat','#cin');
      }
    });
    await check('跨模块状态同步、音频分层与星尘特效',async()=>{
      const savedTrail=localStorage.getItem('tide.ui.trail'),savedVol=localStorage.getItem('tide:uiVolume');
      try{
        const fx=document.getElementById('tu-fx');
        verify(fx&&getComputedStyle(fx).pointerEvents==='none','星尘特效画布缺失或拦截点击');
        const audioManifest=await fetch('audio-manifest.json').then(r=>r.json());
        verify(Object.keys(audioManifest.events||{}).length>=7,'音效接入清单事件不完整');
        await page('设置','#/settings','.tu-settings');
        document.querySelectorAll('.tu-set-nav .tu-tab')[2].click();
        const slider=document.querySelector('input[aria-label="UI 反馈音量"]');
        verify(!!slider,'缺少 UI 音量分层滑杆');
        slider.value='60';slider.dispatchEvent(new Event('input'));
        verify(localStorage.getItem('tide:uiVolume')==='0.6','UI 音量未持久化');
        return '星尘画布+7类音效Manifest+分层音量+设置同步通过';
      }finally{
        if(savedTrail===null)localStorage.removeItem('tide.ui.trail');else localStorage.setItem('tide.ui.trail',savedTrail);
        if(savedVol===null)localStorage.removeItem('tide:uiVolume');else localStorage.setItem('tide:uiVolume',savedVol);
        await page('小鱼丸','#/chat','#cin');
      }
    });
    if(window.__quickUI){
      await check('打水漂 · 判定和取消',async function(){
        const scene=await page('看海','#/sea','.sea-scene');
        const play=await until(()=>scene.querySelector('.shore-play'),5000);
        const track=scene.querySelector('.shore-meter'),runner=track.firstElementChild;
        play.click();
        if(!matchMedia('(prefers-reduced-motion: reduce)').matches){
          await delay(190);
          const anim=runner.getAnimations()[0],goal=parseFloat(track.style.getPropertyValue('--goal'))/100;
          verify(getComputedStyle(runner).backgroundColor==='rgba(0, 0, 0, 0)','移动层遮住目标');
          const pos=()=> (runner.getBoundingClientRect().left-track.getBoundingClientRect().left)/track.getBoundingClientRect().width;
          const pointer=(type,pointerType)=>play.dispatchEvent(new PointerEvent(type,{pointerId:8,isPrimary:true,pointerType,bubbles:true,button:0}));
          pointer('pointerdown','mouse');await delay(80);const saved=pos();await delay(100);
          verify(Math.abs(saved-pos())<.01,'按下后白点仍移动');
          pointer('pointercancel','mouse');await delay(140);
          verify(anim.playState==='running'&&!track.hidden,'取消操作未恢复');
          anim.pause();anim.currentTime=(2-goal)*1000;
          await delay(80);
          verify(Math.abs(pos()-goal)<.01,'回程和目标位置不匹配');
          window.chrome.webview.postMessage('skip-preview');await delay(450);
          pointer('pointerdown','touch');pointer('pointerup','touch');
          anim.currentTime=0;
          play.dispatchEvent(new MouseEvent('click',{bubbles:true,detail:1}));
        }else play.click();
        verify(track.hidden&&play.disabled,'出手后没有锁定');
        await until(()=>scene.dataset.round==='1',8000);
        if(!matchMedia('(prefers-reduced-motion: reduce)').matches)
          verify(scene.querySelector('.shore-who span').textContent.includes('你 6'),'命中目标没有得到六跳');
        await page('小鱼丸','#/chat','#cin');
      });
      await checkShorePhoto();
      for(const [title,hash,sel] of [['概览','overview','.hero .hn'],['日记本','diary','#view > *'],['衣柜','wardrobe','.wtop']]){
        await check(title+' · 文字对比',async()=>{
          await page(title,'#/'+hash,'*');await delay(650);
          const element=document.querySelector(sel);
          verify(element && element.offsetWidth>0,'缺少正文');
          const color=getComputedStyle(element).color;
          verify(Number(color.match(/\d+/g)?.[1])>=155,'深色文字落在深色面板 '+color);
          if(hash==='overview'){
            verify(getComputedStyle(document.querySelector('.tile .tn')).color===color,'概览入口与标题颜色不一致');
            window.chrome.webview.postMessage('overview-preview');await delay(500);
          }
          return color;
        });
      }
      // Capture only after the functional tests. Wait for the encoder between frames.
      await page('小鱼丸','#/chat','#cin');
      await delay(800);
      for(let n=0;n<24;n++){
        const key='flow-'+String(n).padStart(2,'0');
        window.chrome.webview.postMessage(key);
        await until(()=>window.__lastFrame===key,5000);
        await delay(100);
      }
      return;
    }
    await check('QQ 表情包', async function () {
      document.querySelector('button[aria-label="聊天表情包"]').click();
      var panel = document.querySelector('#cemoji[open]');
      verify(panel.getBoundingClientRect().height >= 380,'表情面板高度不够');
      var tiles = await until(function () {
        var items = panel.querySelectorAll('.sticker-tile');
        return items.length >= 8 && items;
      },10000);
      var top = tiles[0].getBoundingClientRect();
      verify(top.width >= 90 && top.height >= 90,'表情缩略图过小');
      verify(Array.from(tiles).some(function(tile) { return tile.getBoundingClientRect().top > top.top + 70; }),
        '表情包没有展示多行');
      tiles[0].click();
      var preview = await until(function () {
        var image = panel.querySelector('.sticker-preview img');
        return image && image.complete && image.naturalWidth > 0 && image;
      },10000);
      verify(preview.getBoundingClientRect().width >= 120,'预览图过小');
      verify(panel.querySelector('button.sticker-send'),'缺少表情发送');
      var originalFetch = window.fetch;
      var sent = 0;
      var timestamp = Date.now() / 1000;
      var id = chatLastId + 1000;
      window.fetch = function (path, init) {
        if (path === 'api/chat/sticker') {
          verify(init.method === 'POST' && JSON.parse(init.body).name, '没有发送选中的表情');
          sent++;
          return Promise.resolve(Response.json({ok:true}));
        }
        if (path.startsWith('api/chat/history?n=20')) {
          return Promise.resolve(Response.json({items:[
            {id:id,who:'me',ts:timestamp,parts:[{t:'text',v:'试验表情'}]},
            {id:id+1,who:'her',ts:timestamp,parts:[{t:'text',v:'试验回复'}]}
          ]}));
        }
        return originalFetch.call(this,path,init);
      };
      try {
        panel.querySelector('button.sticker-send').click();
        await until(function () { return !pendingSticker && chatLastId === id + 1; },5000);
        verify(sent === 1 && chatItems.filter(function (item) { return item.id === id+1; }).length === 1,
          '表情重复发送或重复显示');
      } finally { window.fetch = originalFetch; }
      return '多行大图、预览、单次发送和消息同步通过';
    });
    await check('Live2D 聊天动作', async function () {
      var stage = document.getElementById('stageFrame').contentWindow;
      var model = stage.PhysioStudio.avatar;
      var played = false;
      var original = model.setExpression;
      model.setExpression = function () {
        played = true;
        return original.apply(this,arguments);
      };
      try {
        stageFace({expr:'脸红'});
        await until(function(){return played;},5000);
      } finally { model.setExpression = original; }
      return '聊天舞台收到了表情指令';
    });
    await check('五种舞蹈及舞曲原声', async function () {
      var frame = document.getElementById('stageFrame');
      var avatar = frame.contentWindow.PhysioStudio.avatar;
      var sound = await frame.contentWindow.eval("import('/stage-assets/voice.mjs')");
      verify(sound.pickPetLine() === '', '触摸语音仍然启用');
      var start = document.querySelector('#stageDance');
      const sky=frame.contentDocument.querySelector('.sky-back');
      const backdrop=()=>frame.contentWindow.getComputedStyle(sky).backgroundImage;
      const before=backdrop();
      verify(before && before!=='none'&&!before.includes('lighthouse')&&!frame.contentDocument.querySelector('.weather-layer'),'舞台背景缺失或重复海景');
      for (var style of ['左右摇','律动','万圣节舞蹈','无名小舞蹈','比心小舞蹈']) {
        start.click();
        var buttons = Array.from(document.querySelectorAll('.stage-picker button'));
        var action = buttons.find(function(b){return b.textContent === style;});
        verify(action,'动作菜单缺少 ' + style);
        action.click();
        await until(function () { return avatar.dancing && start.textContent === '停止跳舞'; },9000);
        if (['万圣节舞蹈','无名小舞蹈','比心小舞蹈'].includes(style)) {
          await until(function () { return avatar.videoEl && avatar.videoEl.currentTime > .05; },5000);
          const clip=avatar.videoEl;
          verify(frame.contentWindow.getComputedStyle(clip).backgroundColor==='rgba(0, 0, 0, 0)',style+' 播放器遮住背景');
          const probe=frame.contentDocument.createElement('canvas');
          probe.width=probe.height=48;
          const ctx=probe.getContext('2d');
          ctx.drawImage(clip,0,0,48,48);
          const pixels=ctx.getImageData(0,0,48,48).data;
          verify(pixels.some((v,i)=>i%4===3&&v<20) && pixels.some((v,i)=>i%4===3&&v>200),style+' 视频透明通道无效');
          if (avatar.videoEl.muted) {
            verify(avatar.danceSoundButton && !avatar.danceSoundButton.hidden,'没有可用的播放舞曲按钮');
          } else {
            verify(avatar.videoEl.volume > 0,'舞曲音量为零');
          }
        }
        verify(before===backdrop() && sky.getClientRects().length,style+' 舞台背景发生变化');
        verify(!Array.from(frame.contentDocument.querySelectorAll('audio')).some(function (media) {
          return !media.muted && !media.paused;
        }), '舞台有未静音的语音播放');
        start.click();
        await until(function () { return !avatar.dancing && start.textContent === '跳舞'; },5000);
      }
      document.querySelector('#stageActions').click();
      verify(Array.from(document.querySelectorAll('.stage-picker h3')).some(function(h){return h.textContent === '手势';}),
        '缺少手势动作列表');
      document.querySelector('.stage-picker-head button').click();
      return '五支舞正常播放，三支视频舞可播放原声，触摸语音仍关闭';
    });
    await check('触摸、悬停和松手恢复', async function () {
      var frame = document.getElementById('stageFrame');
      var subwin = frame.contentWindow;
      var avatar = subwin.PhysioStudio.avatar;
      var stage = frame.contentDocument.getElementById('stage');
      var rect = avatar.host.getBoundingClientRect();
      var point = null;
      for (var y=.07; !point && y<.3; y+=.015) {
        if (avatar.faceHit(.5,y)) point=[rect.left+rect.width*.5,rect.top+rect.height*y];
      }
      verify(point,'未找到模型头部区域');
      function send(type,kind,id,buttons) {
        stage.dispatchEvent(new subwin.PointerEvent(type,{
          pointerType:kind,pointerId:id,clientX:point[0],clientY:point[1],button:0,buttons:buttons
        }));
      }
      send('pointermove','mouse',3,0);
      verify(avatar.pointerPhase === 'idle','鼠标滑过直接触发摸头');
      await until(function(){return avatar.pointerPhase === 'hover';},1500);
      verify(!avatar.pet.active,'静止停留被当成抚摸');
      point[0]+=Math.max(12,rect.width*.05);
      send('pointermove','mouse',3,0);
      verify(avatar.pet.active,'停留后移动没有开始抚摸');
      send('pointerleave','mouse',3,0);
      verify(avatar.pointerPhase==='idle'&&!avatar.pet.active,'移出后未退出摸头');
      send('pointerdown','touch',4,1);
      verify(avatar.pointerPhase==='press'&&!avatar.pet.active,'短点被当作连续触摸');
      send('pointerup','touch',4,0);
      verify(avatar.pointerPhase==='idle'&&!avatar.pet.active,'短点结束后未复位');
      send('pointerdown','touch',5,1);
      await until(function(){return avatar.pointerPhase==='hold'&&avatar.pet.active;},1500);
      send('pointerup','touch',5,0);
      verify(avatar.pointerPhase==='idle'&&!avatar.pet.active&&!!avatar.pet.resetAt,'松手没有进入收尾');
      return '鼠标有悬停门槛，轻点独立，按住才连续摸头';
    });
    await check('动作菜单逐项回归', async function () {
      var frame = document.getElementById('stageFrame');
      var avatar = frame.contentWindow.PhysioStudio.avatar;
      var catalog = avatar.catalog();
      var core = avatar.model.internalModel.coreModel;
      var blocked = /长裙|短裙|裙子切换|穿鞋|脱鞋|^[大中小]号$|体型|换装-[大中小]号/;
      var clips = Object.values(catalog.motions).flat().filter(function (m){return m.group !== 'Dance';});
      verify(!clips.some(function(m){return blocked.test(m.name);}), '未移除指定换装动作');
      verify(!catalog.expressions.some(function(e){return blocked.test(e.name);}), '未移除指定换装表情');
      verify(Math.abs(core.getParameterValueById('Clothes4')-1)<.05,'初始状态没有脱鞋');
      var failures = [];
      for (var clip of clips) {
        var ok = clip.group === 'Idle' ? await avatar.toIdle() :
          await avatar.playMotion(clip.group,clip.index,{replace:true});
        if (!ok) failures.push(clip.name);
      }
      for (var expression of catalog.expressions) {
        if (!(await avatar.previewExpression(expression.name))) failures.push(expression.name);
      }
      verify(failures.length === 0,'这些项目未开始：'+failures.join('、'));
      document.querySelector('#stageActions').click();
      var buttons = Array.from(document.querySelectorAll('.stage-picker button'));
      verify(!buttons.some(function (b){return blocked.test(b.textContent);}), '聊天舞台菜单有被移除的选项');
      var hand = buttons.find(function (b){return b.textContent === '举手';});
      verify(hand,'没有找到举手菜单');
      hand.click();
      await until(function () {
        return document.querySelector('#stageActionFeedback').textContent === '举手';
      },5000);
      await until(function () {return !avatar.motionBusy && core.getParameterValueById('Movement2')>.75;},5000);
      avatar.setOutfit({shoes:true,skirt:'long',size:'small'});
      await delay(450);
      verify(Math.abs(core.getParameterValueById('Clothes4')-1)<.05 &&
        Math.abs(core.getParameterValueById('Clothes1')-1)<.05 &&
        Math.abs(core.getParameterValueById('Clothes2'))<.05,'被移除的参数仍会被旧调用改掉');
      avatar.stopAllActions();
      return clips.length+' 个动作、'+catalog.expressions.length+' 个表情逐项验证启动，举手保持及脱鞋锁定通过';
    });
    await check('消息置顶、收藏、回应和聊天资料', async function () {
      var originalFetch = window.fetch;
      var originalConfirm = window.confirm;
      var oldItems = chatItems.slice();
      var fixture = {id:987653,who:'her',ts:Date.now()/1000,
        parts:[{t:'text',v:'收藏测试 https://example.com/info'},
          {t:'img',id:'qa-photo',local:'her-128.webp'},{t:'img',id:'qa-photo-2',local:'stage-poster.webp'}]};
      window.fetch = function (path,init) {
        if (path === 'api/chat/history?n=60') return Promise.resolve(Response.json({items:[fixture]}));
        if (path === 'api/chat/drop') return Promise.resolve(Response.json({ok:false},{status:503}));
        return originalFetch.call(this,path,init);
      };
      window.confirm = function () { return true; };
      try {
        chatItems = [fixture];
        chatRenderAll();
        function menu(label) {
          document.querySelector('[data-message-id="987653"] .ctm').click();
          var button = Array.from(document.querySelectorAll('.cmenu button')).find(function (item) {
            return item.textContent === label || item.getAttribute('aria-label') === label;
          });
          verify(button,'没有找到操作 '+label);
          button.click();
        }
        menu('置顶消息');
        menu('收藏消息');
        menu('赞');
        menu('多选');
        verify(document.querySelector('#chatSelection span').textContent === '已选 1 条' &&
          document.querySelector('[data-message-id="987653"] .chat-select-one').checked,'多选没有选中消息');
        document.querySelector('#chatSelection button:last-child').click();
        verify(document.querySelector('#chatSelection').hidden,'没有退出多选');
        verify(document.querySelector('#chatPin').textContent.includes('收藏测试'),'没有出现置顶消息');
        verify(chatSaved().favorites[fixture.id] && fixture.react === '👍','收藏或回应未保存');
        document.querySelector('#chatPin .chat-pin-jump').click();
        verify(document.querySelector('[data-message-id="987653"].cflash'),'置顶未跳转');
        menu('删除');
        await delay(100);
        verify(chatItems.some(function (item) { return item.id === fixture.id; }),'服务器拒绝后本地消息消失');
        document.querySelector('#actions [aria-label="聊天资料和收藏"]').click();
        var dialog = document.querySelector('.chat-library');
        verify(dialog.querySelector('.chat-library-record').textContent.includes('收藏测试'),'资料未显示收藏');
        dialog.querySelector('[data-category=photos]').click();
        var tile = await until(function () { return dialog.querySelector('.chat-library-photo'); },3000);
        tile.click();
        var lightbox = document.querySelector('.lb[open]');
        verify(lightbox && lightbox.querySelector('.lb-cap').textContent.includes('1 / 2'),'图片浏览没有显示页码');
        lightbox.dispatchEvent(new KeyboardEvent('keydown',{key:'ArrowRight'}));
        verify(lightbox.querySelector('img').src.endsWith('/stage-poster.webp') &&
          lightbox.querySelector('.lb-next').disabled,'键盘切换图片失败');
        await until(function () { return lightbox.querySelector('img').naturalWidth > 128; },3000);
        lightbox.querySelector('.x').click();
        verify(dialog.open && dialog.querySelectorAll('.chat-library-photo').length === 2,'关闭预览后丢失图库');
        tile.click();
        document.querySelector('.lb[open] .lb-jump').click();
        verify(!dialog.open && document.querySelector('[data-message-id="987653"].cflash'),'图片无法跳回原消息');
        document.querySelector('#actions [aria-label="聊天资料和收藏"]').click();
        dialog = document.querySelector('.chat-library[open]');
        dialog.querySelector('[data-category=links]').click();
        await until(function () { return dialog.querySelector('a[href="https://example.com/info"]'); },3000);
        dialog.close();
        menu('取消收藏');
        menu('取消置顶');
        verify(document.querySelector('#chatPin').hidden && !chatSaved().favorites[fixture.id],'未取消置顶或收藏');
      } finally {
        document.querySelector('.lb[open]')?.close();
        document.querySelector('.chat-library[open]')?.close();
        chatMenuClose();
        window.fetch = originalFetch;
        window.confirm = originalConfirm;
        chatItems = oldItems;
        chatRenderAll();
      }
      return '置顶跳转、收藏、回应、图片和链接分页入口通过，删失败保留消息';
    });
    await check('聊天流式解码', async function () {
      var originalFetch = window.fetch;
      var seen = [];
      var delivered = false;
      var response = {ok:true,parts:[
        {t:'text',v:'第一条'}, {t:'text',v:'第二条'}, {t:'text',v:'第三条'}
      ]};
      var chunks = ['{"d":"第一','条"}\n', '{"i":{"id":"fixture"}}\n',
        JSON.stringify({done:response})+'\n'];
      window.fetch = function (path, init) {
        if (path !== 'api/chat/stream') return originalFetch.call(this,path,init);
        verify(init.method === 'POST', '请求方法不正确');
        return Promise.resolve(new Response(new ReadableStream({
          start:function(controller) {
            var encoder = new TextEncoder();
            chunks.forEach(function(chunk){controller.enqueue(encoder.encode(chunk));});
            controller.close();
          }
        })));
      };
      try {
        var out = await chatStreamOnce({text:'fixture'}, function (part) {
          seen.push(part);
        }, function (image) { delivered = image.id === 'fixture'; });
        verify(seen.join('') === '第一条' && delivered && out.parts.length === 3,
          '分块文字、附件或完成事件未正确解码');
      } finally { window.fetch = originalFetch; }
      return '文字分块、图片事件和完成事件已解析';
    });
    await check('图片草稿、失败后保留和批量发送', async function () {
      var open = function () { return page('小鱼丸','#/chat','#cin'); };
      var input = await open();
      input.value = '图片说明';
      input.dispatchEvent(new Event('input'));
      var canvas = document.createElement('canvas');
      canvas.width = canvas.height = 3;
      var blob = await new Promise(function (resolve) { canvas.toBlob(resolve,'image/png'); });
      chatStageFiles([new File([blob],'one.png',{type:'image/png'}),new File([blob],'two.png',{type:'image/png'})]);
      verify(document.querySelectorAll('#chatAttachments img').length === 2,'没有显示待发图片预览');
      await page('概览','#/overview','#view > *');
      input = await open();
      verify(input.value === '图片说明' && document.querySelectorAll('#chatAttachments img').length === 2,
        '切页后图片或正文草稿消失');
      var original = window.fetch, calls = [], sent = [], failSecond = true;
      window.fetch = function(path, init) {
        if (path === 'api/chat/upload') {
          var body = JSON.parse(init.body);
          calls.push(body.name);
          if (body.name === 'two.png' && failSecond) return Promise.resolve(Response.json({ok:false,error:'测试失败'}));
          return Promise.resolve(Response.json({ok:true,id:body.name,type:'image'}));
        }
        if (path === 'api/chat/stream') {
          sent.push(JSON.parse(init.body));
          return Promise.resolve(new Response(JSON.stringify({done:{ok:true,reply:'收到图片'}})+'\n'));
        }
        return original.call(this,path,init);
      };
      try {
        await chatSendComposer();
        verify(sent.length === 0 && input.value === '图片说明' && chatAttachmentDraft.length === 2,
          '上传失败后丢失草稿或发送了不完整的请求');
        failSecond = false;
        await chatSendComposer();
        await until(function () {return !chatSeq;},5000);
        verify(sent.length === 1 && sent[0].media.length === 2 && sent[0].text === '图片说明',
          '图片和说明没有一起发送');
        verify(calls.join(',') === 'one.png,two.png,two.png','成功的图片被重复上传');
        verify(chatAttachmentDraft.length === 0 && input.value === '','发送后附件和已发送草稿未清理');
      } finally { window.fetch = original; }
      return '切页保留，失败不发送，补传后一次提交';
    });
    await check('引用与断线只发送一次', async function () {
      var input = document.getElementById('cin');
      chatQuoteSet({who:'her',parts:[{t:'text',v:'原消息'}]});
      input.value = '答复';
      input.dispatchEvent(new Event('input'));
      var original = window.fetch, requests = [], fail = false;
      window.fetch = function(path, init) {
        if (path === 'api/chat/stream') {
          requests.push(JSON.parse(init.body));
          if (fail) return Promise.resolve(new Response(''));
          var done = {ok:true,reply:'收到答复'};
          return Promise.resolve(new Response(JSON.stringify({done:done})+'\n'));
        }
        if (path.startsWith('api/chat/history?')) return Promise.resolve(Response.json({ok:true,items:[]}));
        return original.call(this,path,init);
      };
      try {
        await chatSendComposer();
        await until(function(){return !chatSeq;},5000);
        verify(requests[0].text === '> 她：原消息\n\n答复' && !chatQuote,'引用未清理或内容不完整');
        verify(document.querySelector('.chat-quoted-message')?.textContent === '她：原消息',
          '引用没有独立展示');
        fail = true;
        input.value = '断线测试';
        input.dispatchEvent(new Event('input'));
        await chatSendComposer();
        await until(function(){return !chatSeq;},5000);
        window.dispatchEvent(new Event('online'));
        await delay(8250);
        verify(requests.length === 2,'断线或重新联网触发重复发送');
        await page('概览','#/overview','#view > *');
        await page('小鱼丸','#/chat','#cin');
        await until(function () {
          return !document.querySelector('#chatskel') && chatItems.some(function(item) {
            return item.failed && item.resendDraft && item.source === '断线测试';
          });
        },9000);
        fail = false;
        chatRetry(chatItems.find(function (item) { return item.failed && item.source === '断线测试'; }));
        await until(function(){return !chatSeq;},5000);
        verify(requests.length === 3 && requests[2].request_id === requests[1].request_id &&
          requests[2].text === requests[1].text, '断线重试丢失原消息标识或内容');
        chatSend('断线测试',false,[]);
        await until(function(){return !chatSeq;},5000);
        verify(requests.length === 4 && requests[3].request_id !== requests[2].request_id,
          '主动重复发送错误地复用了旧标识');
      } finally { window.fetch = original; }
    });
    await check('连续加载历史和直接跳转搜索结果', async function () {
      var box = chatBox();
      var original = window.fetch, historyCalls = [];
      var now = Date.now()/1000;
      function rows(first,last) {
        return Array.from({length:last-first+1},function(_,i){
          return {id:first+i,who:i%2 ? 'me':'her',ts:now+i,parts:[{t:'text',v:'历史测试'+(first+i)}]};
        });
      }
      chatItems = rows(121,180);
      chatOldest = 121;
      chatOlderAvailable = true;
      chatFollowTail = true;
      chatRenderAll();
      window.fetch = function(path,init) {
        if (!path.includes('&before=')) return original.call(this,path,init);
        var before = Number(path.split('&before=')[1]);
        historyCalls.push(before);
        var items = before === 121 ? rows(61,120) : before === 61 ? rows(1,60) :
          before === 12 ? rows(1,11) : [];
        return Promise.resolve(Response.json({ok:true,items:items}));
      };
      try {
        await chatLoadMore();
        verify(!!box.querySelector('#cmore:not([disabled])') && chatOldest === 61,
          '加载一页后入口丢失');
        await chatLoadMore();
        verify(chatOldest === 1 && box.querySelector('[data-message-id="25"]'),'第二页历史未插入');
        await chatLoadMore();
        verify(box.querySelector('#cmore').disabled,'历史到底时没有停止');
        chatItems = rows(121,180); chatOldest = 121; chatRenderAll();
        await chatJumpTo(11,box);
        verify(box.querySelector('[data-message-id="11"].cflash') && historyCalls.at(-1)===12,
          '远处的搜索结果没有直接定位');
      } finally { window.fetch = original; }
    });
    await check('消息搜索', async function () {
      await page('搜索聊天记录','#/chat-search','input[type=search]');
    });
    await check('自由输入和单条语音切换保留草稿', async function () {
      var composer = await page('小鱼丸','#/chat','#cin');
      var initial = composer.value;
      var sends = 0, original = window.fetch;
      window.fetch = function (path,init) {
        if (path === 'api/chat/stream') { sends++; return Promise.resolve(Response.json({ok:false})); }
        return original.call(this,path,init);
      };
      try {
        composer.focus();composer.value='抱抱';composer.oninput();
        verify(!document.querySelector('.phrase-toggle,#chatPhrases,.cquick,.chat-start') && sends===0,'聊天页存在预设短语或自动发送');
        document.querySelector('.voice-ask').click();
        verify(composer.value === '抱抱' && sends===0 && document.querySelector('.voice-ask[aria-pressed=true]'),'语音按钮污染草稿或自动发出');
        document.querySelector('.voice-ask').click();
        verify(document.querySelector('.voice-ask[aria-pressed=false]') && composer.value==='抱抱','单次语音无法取消');
        var mute=document.querySelector('.sound-toggle');
        mute.click();
        verify(localStorage.getItem('tide:sound')==='off','音效没有静音');
        mute.click();
        verify(mute.getAttribute('aria-pressed')==='true','没有恢复音效');
      } finally { composer.value = initial; composer.oninput(); window.fetch = original; }
    });
    await check('五个主入口、更多、天气和语音输入',async function(){
      verify(document.querySelectorAll('#nav > .nav-item').length===6,'入口数量偏差');
      document.querySelector('#nav [data-k=more]').click();
      var panel=document.querySelector('.tide-menu'),test=panel.querySelector('[data-k=physio]');
      var box=test.getBoundingClientRect();
      await delay(260);
      box=test.getBoundingClientRect();
      const hit=document.elementFromPoint(box.left+8,box.top+7);
      verify(box.width>20 && test.contains(hit),'更多被挡住了 '+hit?.tagName+' '+hit?.className);
      Tide.closeMenu();
      window.tidePreferences();
      verify(document.querySelectorAll('.presence-setting').length===2,'未显示消息和活动开关');
      document.querySelector('.tide-sheet').close();
      verify(window.tideAlert(Number.MAX_SAFE_INTEGER) && !window.tideAlert(Number.MAX_SAFE_INTEGER),'通知没有去重');
      document.getElementById('tide-banner')?.remove();
      Tide.weather();
      var d=document.querySelector('.tide-sheet[open]');
      var choices=d.querySelectorAll('.tide-choices');
      choices[0].lastChild.click();choices[1].children[2].click();
      verify(document.documentElement.dataset.air==='rain' && stageFrame.contentDocument.documentElement.dataset.light==='night','背景没有同步');
      await delay(300);window.chrome.webview.postMessage('weather-preview');await delay(1300);
      choices[0].firstChild.click();choices[1].firstChild.click();d.close();
      document.querySelector('.call-open').click();
      verify(document.querySelector('.mic-action')&&!document.querySelector('.voice-room input').checked,'语音未默认确认草稿');
      await delay(340);
      window.chrome.webview.postMessage('voice-preview');
      await delay(240);
      document.querySelector('.call-end').click();
      verify(!document.querySelector('.voice-room'),'语音面板未回收');
    });
    await check('自主行为、注意力与打断',async function(){
      const frame=document.getElementById('stageFrame'),studio=frame.contentWindow.PhysioStudio;
      const avatar=studio.avatar,b=studio.behavior;
      verify(b && avatar.ready,'自主动作未加载');
      const old=avatar.expressionHold,phys=avatar.getState().physiology,wasAsleep=phys.asleep;
      // This test specifically exercises interruption of an awake idle animation.
      try{
      phys.asleep=false;avatar.expressionHold=null;
      b.start('hair');await delay(850);
      window.chrome.webview.postMessage('habit-preview');
      verify(avatar.habit?.kind==='hair','动作提前结束');
      await delay(320);
      b.attend('typing');
      verify(!avatar.habit,'输入未打断待机');
      }finally{b.attend('idle');avatar.expressionHold=old;phys.asleep=wasAsleep;}
    });
    await check('流式神态选择与去重',async function(){
      var saved=window.fetch,avatar=Tide.stage(),before=avatar.expressionHold;
      var face={origin:'model',cue:'微笑',expr:'smile',turn:'fake-turn-stage'};
      try {
        window.fetch=(url,init)=>String(url).endsWith('chat/stream')?
          Promise.resolve(new Response([{stage:face},{d:'我没哭'},{done:{ok:true,face:face,reply:'我没哭'}}].map(x=>JSON.stringify(x)+'\n').join(''))):saved(url,init);
        chatSend('表情测试');
        await until(()=>!chatSeq && avatar.expressionHold?.turn===face.turn,5500);
        var hold=avatar.expressionHold;
        verify(hold.key==='smile'&& avatar.expression!=='爱心眼','文字关键词覆盖了她自己选的微笑');
        stageFace(face);await delay(600);
        verify(avatar.expressionHold===hold,'完成包重复触发表情');
      }finally{window.fetch=saved;avatar.expressionHold=before;}
    });
    await check('Breeze 首句预合成、打断与取消',async function(){
      var saved=window.fetch,calls=[];
      try{
        window.fetch=function(url,init){
          if(!String(url).includes('chat/tts'))return saved(url,init);
          calls.push([String(url),init.signal]);
          return new Promise((ok,fail)=>init.signal.addEventListener('abort',()=>fail(Error('interrupted'))));
        };
        var turn=Tide.voice.ticket('用语音回我，今天好吗',false,'');
        turn.warm('海风吹过来了。',{cue:'温柔'});
        verify(calls.length===1 && calls[0][0].includes('mood=soft'),'首句没有提前请求');
        turn.play('海风吹过来了。你冷不冷？',{cue:'温柔'});
        document.querySelector('.voice-stop').click();
        verify(calls[0][1].aborted && calls.length===1,'没有打断或首句重复合成');
      }finally{chatSpeakStop();window.fetch=saved;}
    });
    await check('PCM 边合成边播放、奇数字节与立即打断',async function(){
      const original=window.fetch,avatar=Tide.stage();
      let ended=false,aborted=false,cancel;
      try{
        document.querySelector('.call-open').click();
        window.fetch=(url,opts)=>{
          if(!String(url).includes('chat/tts'))return original(url,opts);
          verify(String(url).includes('stream=pcm16'),'没有请求流式音频');
          opts.signal.addEventListener('abort',()=>{aborted=true;});
          const pcm=new Int16Array(24000);
          for(let i=0;i<pcm.length;i++)pcm[i]=Math.sin(i*.08)*4500;
          return Promise.resolve(new Response(new ReadableStream({
            start(controller){
              const buf=new Uint8Array(pcm.buffer);
              controller.enqueue(buf.slice(0,4001));controller.enqueue(buf.slice(4001));
              cancel=setTimeout(()=>{ended=true;controller.close();},2200);
            },
            cancel(){clearTimeout(cancel);}
          }),{headers:{'X-Tide-PCM':'24000'}}));
        };
        const stream=Tide.voice.ticket('语音回我',false,'');
        stream.warm('海水漫上来了。',{cue:'微笑'});
        await until(()=>avatar.voiceLevel>.05,1700);
        verify(!ended,'读到尾才开始播放');
        document.querySelector('.voice-stop').click();
        await delay(120);
        verify(aborted && !avatar.voiceLevel,'打断后口型没有停');
      }finally{
        clearTimeout(cancel);Tide.voice.leave();window.fetch=original;
      }
    });
    await check('语音草稿、连续收音、音量口型和挂断',async function(){
      const ta=document.getElementById('cin'),before=ta.value,send=window.chatSendComposer,fetcher=window.fetch;
      const avatar=Tide.stage();
      const bytes=new ArrayBuffer(8044),v=new DataView(bytes);
      function label(n,s){for(let i=0;i<s.length;i++)v.setUint8(n+i,s.charCodeAt(i));}
      label(0,'RIFF');v.setUint32(4,8036,true);label(8,'WAVEfmt ');v.setUint32(16,16,true);
      v.setUint16(20,1,true);v.setUint16(22,1,true);v.setUint32(24,8000,true);v.setUint32(28,16000,true);
      v.setUint16(32,2,true);v.setUint16(34,16,true);label(36,'data');v.setUint32(40,8000,true);
      for(let i=0;i<4000;i++)v.setInt16(44+i*2,3200*Math.sin(i*.22),true);
      let count=0,finished=false,ttsCount=0;
      try{
        document.hasFocus=()=>true;
        window.fetch=(url,opts)=>String(url).includes('chat/tts')?
          (++ttsCount,Promise.resolve(new Response(bytes,{headers:{'content-type':'audio/wav'}}))):fetcher(url,opts);
        window.chatSendComposer=()=>{
          count++;ta.value='';
          if(count===1){
            const stream=Tide.voice.ticket('模拟海风',false,'');
            stream.warm('听见海浪声了。',{cue:'温柔'});
            setTimeout(()=>{finished=true;stream.play('听见海浪声了。再听一下吧。',{cue:'温柔'});},1200);
          }
        };
        ta.value='';
        document.querySelector('.call-open').click();
        const mic=document.querySelector('.mic-action'),check=document.querySelector('.voice-room input');
        mic.click();
        await until(()=>ta.value==='模拟海风',1500);
        verify(!count,'未经勾选自动发送');
        check.click();mic.click();
        verify(!document.querySelector('.voice-room.listening') && !count,'覆盖了未发草稿');
        ta.value='';mic.click();
        await until(()=>count===1,2000);
        await until(()=>avatar.voiceLevel>.04,1800);
        verify(!finished,'首句等到完整回复才开口');
        await until(()=>count===2,4300);
        verify(ttsCount===2,'分句合成丢失或重播');
        document.querySelector('.call-end').click();
        await delay(850);
        verify(count===2 && !avatar.voiceLevel && !document.querySelector('.voice-room'),'挂断后还在继续');
      }finally{
        Tide.voice.leave();window.chatSendComposer=send;window.fetch=fetcher;
        delete document.hasFocus;ta.value=before;ta.oninput();
      }
    });
    await check('记忆星图', async function () {
      var canvas = await page('记忆星图','#/star','#starcanvas');
      verify(canvas.getBoundingClientRect().height > 300, '画布太小');
      verify(document.getElementById('side').hidden&&!document.getElementById('stageFrame').getClientRects().length,'回忆页仍有立绘');
      verify(!Tide.stage()?.app?.ticker?.started,'回忆页仍在运行立绘动画');
      await until(function () { return document.querySelector('.star-nebula')?.naturalWidth >= 1200; },5000);
      if (!matchMedia('(prefers-reduced-motion: reduce)').matches && !document.hidden) {
        var first = canvas.toDataURL();
        await delay(420);
        verify(canvas.toDataURL() !== first,'星空画面没有更新');
      }
      var before = canvas.toDataURL();
      canvas.dispatchEvent(new KeyboardEvent('keydown',{key:'ArrowRight'}));
      await delay(150);
      verify(canvas.toDataURL()!==before,'相机没有旋转');
      var filter = document.querySelector('[data-star-kind="memory"]');
      verify(document.querySelectorAll('[data-star-kind]').length === 3,'星图缺少分类入口');
      if (filter && !filter.disabled) {
        filter.click();
        verify(filter.getAttribute('aria-pressed') === 'false','筛选未响应');
        filter.click();
        canvas.dispatchEvent(new KeyboardEvent('keydown',{key:'Enter'}));
        verify(!document.querySelector('.star-detail').hidden,'星点详情未打开');
      } else {
        verify(document.querySelector('.star-guidance').textContent.includes('暂无记忆') ||
          document.querySelector('[data-star-kind]:not([disabled])'),'空库没有提示');
      }
      document.querySelector('[data-zoom-in]').click();
      document.querySelector('[data-reset]').click();
      var motion = document.querySelector('[data-motion]');
      if (motion.getAttribute('aria-pressed') === 'true') motion.click();
      motion.click();
      await delay(120);
      var still = canvas.toDataURL();
      await delay(180);
      verify(motion.getAttribute('aria-pressed') === 'true' && still === canvas.toDataURL(),'暂停后星空仍在移动');
      motion.click();
    });
    await check('星点详情与分类在模拟数据中工作', async function () {
      var savedCache = cache;
      try {
        cache = {
          'memory/graph':{nodes:[
            {id:1,title:'海边的晚风',text:'沿着海边走了一会儿。',importance:.96},
            {id:2,title:'雨后散步',importance:.72},{id:3,title:'月光',importance:.55}
          ],edges:[{a:1,b:2}]},
          diary:{items:[{id:4,title:'看海那天',chars:400},{id:5,title:'日常',chars:180}]},
          qzone:{items:[{id:6,title:'今晚的星星'},{id:7,title:'晚安'}]}
        };
        renderStar();
        var sky = await until(function () { return document.querySelector('#starcanvas'); },5000);
        await until(function () { return document.querySelector('.star-nebula')?.naturalWidth > 0; },5000);
        var filter = document.querySelector('[data-star-kind=memory]');
        verify(+sky.dataset.links===4,'三组星点未形成独立星链');
        verify(!filter.disabled && filter.innerText.includes('3'),'记忆星点计数不正确');
        sky.dispatchEvent(new KeyboardEvent('keydown',{key:'Enter'}));
        verify(document.querySelector('.star-title').textContent === '海边的晚风','未显示记忆星点详情');
        filter.click();
        verify(+sky.dataset.links===2,'关闭分类后仍保留隐藏星链');
        verify(document.querySelector('.star-detail').hidden && filter.getAttribute('aria-pressed') === 'false','分类关闭后详情仍显示');
        document.querySelector('.star-find-toggle').click();
        var search = document.querySelector('#starFinder input');
        search.value = '走了一会儿';
        search.dispatchEvent(new Event('input'));
        var found = document.querySelectorAll('.star-finder-result');
        verify(found.length === 1 && found[0].textContent.includes('海边的晚风'),'正文搜索未找到正确星点');
        found[0].click();
        verify(filter.getAttribute('aria-pressed') === 'true' && document.querySelector('#starFinder').hidden &&
          document.querySelector('.star-title').textContent === '海边的晚风','查找结果没有恢复分类并定位');
        await delay(170);
        window.chrome.webview.postMessage('star-preview');
        await delay(300);
      } finally { cache = savedCache; }
    });
    await check('窄屏聊天、星图与监控页布局', async function () {
      var mobile = document.createElement('iframe');
      mobile.style.cssText = 'position:fixed;inset:8px auto auto 8px;width:390px;height:745px;background:#0b131c;z-index:99999;border:0';
      mobile.src = '/#/chat';
      document.body.appendChild(mobile);
      try {
        var doc = await until(function(){return mobile.contentDocument?.getElementById('cin') && mobile.contentDocument;},6000);
        verify(doc.querySelector('#csend').getBoundingClientRect().right <= 390,'发送按钮超出窄屏');
        verify(doc.querySelector('#cin').getBoundingClientRect().width >= 145,'输入区被挤压');
        verify(mobile.contentWindow.getComputedStyle(doc.getElementById('side')).display === 'none','窄屏默认展开舞台');
        mobile.contentWindow.location.hash = '#/star';
        var narrowStar = await until(function(){return doc.getElementById('starcanvas');},8000);
        verify(narrowStar.getBoundingClientRect().right <= 390,'星图超过窄屏宽度');
        verify(doc.querySelector('[data-motion]').getBoundingClientRect().bottom <= 745,'星图操作按钮不可见');
        doc.querySelector('.star-find-toggle').click();
        verify(doc.querySelector('#starFinder').getBoundingClientRect().right <= 390 &&
          doc.querySelector('#starFinder input').getBoundingClientRect().width >= 180,'窄屏找星点面板超出视口');
        mobile.contentWindow.location.hash = '#/sea';
        var narrowSea = await until(function () {
          var bar = doc.querySelector('.sea-controls');
          return bar && !bar.querySelector('[data-sea-motion]').hidden && bar;
        },6000);
        var seaBar = narrowSea.getBoundingClientRect();
        result.mobileSea=seaBar.toJSON();
        await until(()=>doc.getElementById('stageFrame').contentDocument?.body?.dataset.live2d==='ready',9000);
        var inputPos=doc.querySelector('.shore input').getBoundingClientRect();
        verify(doc.elementFromPoint(inputPos.left+7,inputPos.top+7)===doc.querySelector('.shore input'),'窄屏输入栏被遮住');
        window.chrome.webview.postMessage('narrow-preview');
        await delay(300);
        verify(seaBar.left >= 0 && seaBar.right <= 390 && seaBar.bottom <= 745,
          '窄屏看海工具栏被裁切');
        for (var dashboard of ['life','console']) {
          mobile.contentWindow.location.hash = '#/'+dashboard;
          var shell=await until(function () {return doc.querySelector('.mon-'+dashboard+' .mon-hero');},8500);
          verify(shell.getBoundingClientRect().right<=390 &&
            doc.getElementById('view').scrollWidth<=doc.getElementById('view').clientWidth+1,
            '窄屏监控页出现横向裁切');
        }
        mobile.contentWindow.location.hash = '#/physio';
        var panel = await until(function () {
          var child = doc.querySelector('.physio-page')?.contentDocument;
          return child?.getElementById('need-input-thirst') && child;
        },9000);
        panel.querySelector('[data-board=body]').click();
        var slider = panel.getElementById('need-input-thirst').getBoundingClientRect();
        verify(slider.width > 100 && slider.height >= 28 && slider.right <= 390,'窄屏生理滑块被裁切或点击区域太小');
      } finally { mobile.remove(); }
    });
    window.chrome.webview.postMessage('test-desktop');
    await until(()=>innerWidth===1228&&innerHeight===1100,5000);
    await checkRoom();
    async function checkRoom(){
    await check('Lysmor 官方房间 · 3D、第一人称、灯光和 2D 户型', async function () {
      var saved = window.fetch;
      window.fetch = function (path,init) {
        if (path === 'api/chat/boot?n=1') return Promise.resolve(Response.json({place:'宿舍床上'}));
        if(path==='physio/api/state')return saved.call(this,path,init).then(async r=>{
          const snapshot=await r.json();
          return Response.json({...snapshot,physiology:{...snapshot.physiology,asleep:false}});
        });
        return saved.call(this,path,init);
      };
      try {
        await window.ChaoxiPhysio.read(true);
        var frame = await page('小鱼丸的家','#/house','.house-frame');
        var doc = await until(function () { return frame.contentDocument?.getElementById('loading') && frame.contentDocument; },6000);
        frame.contentWindow.addEventListener('error',ev=>result.roomError=ev.message+' '+ev.lineno);
        await until(function () {
          const loading=doc.getElementById('loading');
          if(loading.textContent.includes('失败'))throw new Error(loading.textContent);
          return loading.classList.contains('hide');
        },55000);
        verify(frame.contentWindow.THREE && doc.getElementById('c3d').width > 200 &&
          doc.documentElement.dataset.roomCount === '8','官方场景和发布版户型未加载');
        await until(function () { return doc.getElementById('where').textContent === '宿舍床上'; },3800);
        doc.getElementById('viewbtn').click();
        verify(doc.body.classList.contains('fp') && doc.getElementById('fpbar').style.display === 'flex','第一人称未打开');
        doc.querySelector('[data-room=her_room]').click();
        verify(doc.getElementById('fpbar').querySelector('.tag').textContent.includes('卧室'),'卧室视角名称错误');
        const viewport=doc.getElementById('c3d');
        verify(viewport.dataset.enclosed==='true','室内没有封顶');
        const win=frame.contentWindow;
        const press=(type)=>win.dispatchEvent(new win.KeyboardEvent(type,{key:'w',code:'KeyW',bubbles:true}));
        press('keydown');
        try{await until(()=>result.walk&&Math.hypot(result.walk[0]-result.walk[2],result.walk[1]-result.walk[3])>.0001,25000);}
        finally{press('keyup');}
        doc.querySelector('[data-room=her_room]').click();
        const stick=doc.getElementById('walk-stick'),box=stick.getBoundingClientRect();
        verify(box.width>44,'行走摇杆不可用');
        result.walk=null;
        const touch=type=>stick.dispatchEvent(new win.PointerEvent(type,{pointerId:12,pointerType:'touch',button:0,clientX:box.left+box.width*.5,clientY:box.top+4}));
        touch('pointerdown');
        try{await until(()=>result.walk&&Math.hypot(result.walk[0]-result.walk[2],result.walk[1]-result.walk[3])>.0001,3500);}
        finally{touch('pointercancel');}
        verify(!stick.firstChild.style.transform,'取消触摸后没有复位');
        doc.querySelector('[data-room=her_room]').click();
        for(const [type,y] of [['pointerdown',420],['pointermove',205],['pointerup',205]])
          viewport.dispatchEvent(new frame.contentWindow.PointerEvent(type,{button:0,clientX:182,clientY:y,pointerId:18}));
        await delay(900);window.chrome.webview.postMessage('roof-preview');await delay(540);
        doc.querySelector('[data-room=hall]').click();
        verify(doc.getElementById('fpbar').querySelector('.tag').textContent.includes('玄关'),'玄关视角没有切换');
        var modelEntries = frame.contentWindow.performance.getEntriesByType('resource')
          .filter(function(entry) { return entry.name.includes('/static/models/'); });
        verify(modelEntries.length > 0 && modelEntries.every(function(e) { return !e.responseStatus || e.responseStatus === 200; }), '3D 房间已打包的家具模型加载失败');
        doc.querySelector('[data-fp=exit]').click();
        verify(viewport.dataset.enclosed==='false','俯视仍有屋顶');
        var lamp = doc.querySelector('[data-act=lamp]');
        lamp.click();
        var snap = await frame.contentWindow.fetch('/api/house').then(function(r){return r.json();});
        verify(snap.env.lamp === false,'本地灯光开关没有更新');
        lamp.click();
        await until(()=>!doc.getElementById('location-pin').hidden,12000);
        const tracking=doc.getElementById('track');
        tracking.click();verify(tracking.getAttribute('aria-pressed')==='true','无法开启跟随');tracking.click();
        doc.querySelector('[data-act=pet]').click();
        await until(()=>doc.getElementById('bubble').style.display==='block',1500);
        await until(()=>['shy_surprise','ticklish_giggle'].includes(doc.getElementById('location-pin').dataset.clip)&&doc.querySelector('#location-pin video').currentTime>.1,4500);
        await delay(700);
        window.chrome.webview.postMessage('house-preview');
        await delay(430);
        const visit=doc.getElementById('visit'),pin=doc.getElementById('location-pin');
        verify(pin.classList.contains('depth-actor'),'角色没有进入场景深度渲染');
        // Project physical object centres, send real canvas events and check
        // the mesh hit, rather than invoking the action callbacks directly.
        const T=frame.contentWindow.THREE,rect=viewport.getBoundingClientRect();
        const testCamera=new T.PerspectiveCamera(42,rect.width/rect.height,.1,140);
        testCamera.position.set(8.4+14.05,28.1/Math.SQRT2,5.71+14.05);
        testCamera.lookAt(8.4,0,5.71);testCamera.updateMatrixWorld();
        const layout3d=await frame.contentWindow.fetch('/plan.json').then(r=>r.json());
        const touched=[];
        for(const [kind,y] of [['fridge',1.90],['bed',.65],['sofa',.51],['coffee',.45],['table',.77],['stove',.93]]){
          const [x,z,w,d]=layout3d.furniture.find(f=>f.t===kind).r;
          const ndc=new T.Vector3(x+w/2,y,z+d/2).project(testCamera);
          const init={button:0,clientX:rect.left+(ndc.x+1)*rect.width/2,clientY:rect.top+(1-ndc.y)*rect.height/2,pointerId:22};
          viewport.dispatchEvent(new frame.contentWindow.PointerEvent('pointerdown',init));
          viewport.dispatchEvent(new frame.contentWindow.PointerEvent('pointerup',init));
          if(viewport.dataset.touched===kind)touched.push(kind);
        }
        const invite=doc.getElementById('invite');
        verify(!invite.hidden&&invite.textContent==='一起尝尝味道','炉灶没有出现邀请');
        invite.click();
        await until(()=>pin.dataset.clip==='eating_snacks',18000);
        const tapWorld=(x,y,z)=>{
          const ndc=new T.Vector3(x,y,z).project(testCamera);
          const init={button:0,clientX:rect.left+(ndc.x+1)*rect.width/2,clientY:rect.top+(1-ndc.y)*rect.height/2,pointerId:28};
          for(const type of ['pointerdown','pointerup'])viewport.dispatchEvent(new frame.contentWindow.PointerEvent(type,init));
        };
        for(const [key,snapshot] of [['her_room','bed'],['dad_room','study'],['kitchen','kitchen'],['living','lounge']]){
          const target=layout3d.rooms.find(r=>r.id===key);
          tapWorld(target.labelPos[0],2.62,target.labelPos[1]);
          await until(()=>!doc.getElementById('wide').hidden,2600);
          await delay(1880);window.chrome.webview.postMessage(snapshot+'-preview');await delay(520);
          doc.getElementById('wide').click();await delay(1850);
        }
        const bath=layout3d.rooms.find(r=>r.id==='toilet');
        tapWorld(bath.labelPos[0],2.62,bath.labelPos[1]);
        await until(()=>!doc.getElementById('wide').hidden,2200);
        await delay(1800);
        const [bx,bz,bw,bd]=bath.rect,dst=Math.max(8.4,bd*1.93,bw*1.76/testCamera.aspect);
        const eye=new T.Vector3(bx+bw/2,.53,bz+bd/2),angle=.36*Math.PI;
        testCamera.position.set(Math.cos(angle)*Math.cos(1.29),Math.sin(1.29),Math.sin(angle)*Math.cos(1.29)).multiplyScalar(dst).add(eye);
        testCamera.lookAt(eye);testCamera.updateMatrixWorld();
        const [ux,uz,uw,ud]=layout3d.furniture.find(f=>f.t==='tub').r;
        tapWorld(ux+uw/2,.22,uz+ud/2);
        if(viewport.dataset.touched==='tub')touched.push('tub');
        await delay(620);window.chrome.webview.postMessage('bath-preview');await delay(470);
        doc.getElementById('wide').click();await delay(850);
        result.furniture=touched;
        verify(touched.length===7,'家具点击漏检 '+touched.join(','));
        doc.getElementById('utility').click();await delay(1450);
        const curtains=doc.getElementById('curtains');
        curtains.click();verify(curtains.getAttribute('aria-pressed')==='true','合帘失败');
        await delay(1150);window.chrome.webview.postMessage('curtain-preview');await delay(500);
        curtains.click();doc.getElementById('wash').click();
        await until(()=>doc.getElementById('wash').textContent.includes('洗涤中'),21000);
        await delay(360);window.chrome.webview.postMessage('laundry-preview');await delay(580);
        doc.getElementById('away').click();await delay(800);
        visit.click();await delay(1850);
        await until(()=>doc.querySelector('[data-spot=lamp]').hasAttribute('aria-pressed'),4500);
        const lamps=doc.querySelector('[data-spot=lamp]'),prev=lamps.getAttribute('aria-pressed');
        verify(doc.querySelectorAll('[data-spot]').length===4&&prev!=null,'花园互动未加载');
        lamps.click();await until(()=>lamps.getAttribute('aria-pressed')!==prev,2200);
        lamps.click();await delay(420);
        window.chrome.webview.postMessage('garden-preview');await delay(500);
        doc.querySelector('[data-spot=swing]').click();
        await until(()=>pin.dataset.direction==='right'||pin.dataset.direction==='left',2500);
        const outdoors=await frame.contentWindow.fetch('/api/house').then(r=>r.json());
        verify(outdoors.her.room==='garden'&&outdoors.her.pos[1]<0,'秋千没有触发花园路径');
        await until(()=>Tide.recall('刚才荡秋千')?.dayEvent==='swing',15500);
        await delay(1600);
        const swing=doc.querySelector('[data-spot=swing]');
        verify(swing.textContent==='再推一下'&&!doc.getElementById('wide').hidden,'缺少秋千连推和近景');
        swing.click();await delay(450);
        window.chrome.webview.postMessage('swing-preview');await delay(550);
        verify(!Tide.recall('别提秋千')&&!Tide.recall('会议几点结束'),'错误唤起日常回忆');
        visit.click();await delay(200);
        const q=doc.getElementById('qbtn');q.click();
        verify(q.textContent.includes('高'),'高画质切换失败');
        await delay(1100);
        verify(!result.roomError,'3D 渲染错误 '+result.roomError);
        q.click();q.click();
        const walked=await frame.contentWindow.fetch('/api/house/move',{method:'POST',body:JSON.stringify({x:8.512,z:3.22})}).then(r=>r.json());
        verify(walked.house?.her?.route.length>=3,'房间走动缺少门口路径');
        document.querySelector('#actions button:nth-child(2)').click();
        var floor = await until(function () {
          var sheet=frame.contentDocument;
          return sheet?.getElementById('house') && sheet.documentElement.dataset.roomCount === '8' && sheet;
        },8000);
        await until(()=>floor.getElementById('house').dataset.actor==='ready',6500);
        const flat=await frame.contentWindow.fetch('/api/house').then(r=>r.json());
        verify(flat.her.route_at===walked.house.her.route_at,'切换视角丢失路线');
        window.chrome.webview.postMessage('floor-preview');await delay(400);
        verify(floor.getElementById('house').width > 200,'官方 2D 户型画布没有尺寸');
        var layout = await frame.contentWindow.fetch('/plan.json').then(function(response){return response.json();});
        var balcony = layout.doors.find(function(door){return door.room === 'balcony';});
        verify(balcony.dir === 'v' && balcony.y + balcony.w <= 2.8 && layout.size[0]===16.8 && layout.size[1]===11.2 &&
          layout.furniture.some(function(item){return item.t === 'vanity';}),'门洞和洗手池未按户型对齐');
        await until(function () { return floor.getElementById('where').textContent === '客厅' && floor.getElementById('activity').textContent==='在客厅等你'; },12000);
      } finally { window.fetch = saved; }
    });
    }
    await check('看海 · 点按、拖动、微风、暂停、静音和切页回收', async function () {
      var proto = WebGLRenderingContext.prototype;
      var original = proto.drawArrays, draws = 0;
      var upload = proto.uniform4fv, dropStrengths = [];
      var setFloat = proto.uniform1f, windStrength = 0;
      proto.drawArrays = function () {
        if (this.canvas.classList.contains('sea-surface')) draws++;
        return original.apply(this,arguments);
      };
      proto.uniform4fv = function (location,values) {
        if (this.canvas.classList.contains('sea-surface') && values.length === 24) {
          dropStrengths = [3,7,11,15,19,23].map(function(index) { return values[index]; });
        }
        return upload.apply(this,arguments);
      };
      proto.uniform1f = function (location,value) {
        if (this.canvas.classList.contains('sea-surface') && value === 1.95) windStrength = value;
        return setFloat.apply(this,arguments);
      };
      try {
        var scene = await page('看海','#/sea','.sea-scene');
        await until(function () { return scene.querySelector('img').naturalWidth > 1200 &&
          !scene.querySelector('[data-sea-motion]').hidden; },6000);
        var motion = scene.querySelector('[data-sea-motion]');
        var sound = scene.querySelector('[data-sea-sound]');
        verify(sound.getAttribute('aria-pressed') === 'false','第一次打开海浪声未静音');
        if (scene.dataset.motion === 'paused') motion.click();
        var started = draws;
        await until(function () { return draws >= started+4; },2200);
        scene.querySelector('[data-sea-ripple]').click();
        await until(function () { return dropStrengths.includes(1); },1800);
        var canvas = scene.querySelector('canvas');
        var box = canvas.getBoundingClientRect();
        function move(type,x,y) {
          canvas.dispatchEvent(new PointerEvent(type,{isPrimary:true,pointerId:1,button:0,
            clientX:box.left+x*box.width,clientY:box.top+y*box.height}));
        }
        move('pointerdown',0.25,0.72);
        await delay(150);
        move('pointermove',0.48,0.75);
        await until(function () { return dropStrengths.some(function(x){return x > 0.69 && x < 0.71;}); },1800);
        move('pointerup',0.48,0.75);
        var wind = scene.querySelector('[data-sea-wind]');
        wind.click();
        await until(function () { return windStrength === 1.95 && wind.getAttribute('aria-pressed') === 'true'; },1800);
        motion.click();
        await delay(130);
        var paused = draws;
        await delay(170);
        verify(scene.dataset.motion === 'paused' && draws === paused,'暂停后仍在渲染海面');
        scene.querySelector('input').value = 0;
        sound.click();
        await until(function () { return scene.dataset.sound === 'playing'; },3000);
        verify(sound.getAttribute('aria-pressed') === 'true','海浪声控制未切换');
        sound.click();
        await until(function () { return scene.dataset.sound === 'muted'; },3000);
        verify(sound.getAttribute('aria-pressed') === 'false','海浪声没有关闭');
        motion.click();
        scene.querySelector('[data-sea-ripple]').click();
        await delay(380);
        verify(getComputedStyle(document.querySelector('.shore-talk form')).backgroundPositionY==='100%','看海输入框底线位置异常');
        window.chrome.webview.postMessage('sea-preview');
        await delay(350);
        verify(document.getElementById('stageFrame').contentDocument.body.classList.contains('shore'), '海边模型没接上');
        var shoreInput=scene.querySelector('.shore input'), play=scene.querySelector('.shore-play');
        var pt=shoreInput.getBoundingClientRect();
        verify(document.elementFromPoint(pt.left+8,pt.top+6)===shoreInput,'输入栏被遮住');
        play.click();
        await delay(675);
        play.click();
        var times=[], start=performance.now(), drawBase=draws;
        do {times.push(await new Promise(requestAnimationFrame));} while(performance.now()-start<1800);
        var drawn=draws-drawBase;
        var intervals=times.slice(1).map((v,i)=>v-times[i]).sort((a,b)=>a-b);
        result.shore={samples:intervals.length,drawn,elapsed:performance.now()-start,median:intervals[Math.floor(.5*intervals.length)],p95:intervals[Math.floor(.95*intervals.length)],max:intervals.at(-1),over33:intervals.filter(t=>t>33.5).length};
        await until(()=>scene.dataset.round==='1',5500);
        scene.querySelector('.shore-bottle').click();
        scene.querySelector('.bay-letter').value='拾一枚贝壳';
        scene.querySelector('.sea-send').click();
        scene.querySelector('.shore-bottle').click();
        verify(scene.querySelector('.bay-letter').value==='拾一枚贝壳','漂流瓶丢失');
        scene.querySelector('.shore-bottle').click();
        var realFetch=window.fetch, sent='';
        try {
          window.fetch=function(url,opts) {
            if(!String(url).endsWith('chat/stream')) return realFetch.apply(window,arguments);
            sent=JSON.parse(opts.body);
            return Promise.resolve(new Response(JSON.stringify({d:'听'})+'\n'+JSON.stringify({done:{ok:true,reply:'听到了'}})+'\n'));
          };
          shoreInput.value='听见了吗';
          scene.querySelector('.sea-send').click();
          await until(()=>scene.querySelector('.shore-line').textContent==='听到了',2200);
          verify(sent.moment?.kind==='skip' && sent.moment.mine>0 && sent.moment.hers>0 && sent.text==='听见了吗','看海没有单独携带上下文');
        } finally {window.fetch=realFetch;}
        await delay(280);
        await page('小鱼丸','#/chat','#cin');
        var left = draws;
        await delay(160);
        verify(draws === left && !scene.isConnected,'离开后海面仍在后台绘制');
      } finally {
        proto.drawArrays = original;
        proto.uniform4fv = upload;
        proto.uniform1f = setFloat;
      }
    });
    await checkShorePhoto();
    async function checkShorePhoto(){
    await check('灯塔湾 · 私人愿望、贝壳、相册和回忆',async function(){
      const scene=await page('看海','#/sea','.sea-scene');
      await until(()=>scene.querySelector('.shore-extra'),4500);
      Tide.weather();
      const skySheet=document.querySelector('.tide-sheet[open]');
      const lightRow=skySheet.querySelector('.tide-choices');
      lightRow.children[2].click();
      await until(()=>scene.querySelector('img').src.endsWith('lighthouse-day.png') && scene.dataset.motion!=='static',4500);
      lightRow.lastChild.click();skySheet.close();
      await until(()=>scene.querySelector('img').src.endsWith('lighthouse-night.png') && !scene.querySelector('canvas').hidden,4500);
      await new Promise(resolve=>setTimeout(resolve,400));
      const cta=scene.querySelector('.shore-play');
      verify(getComputedStyle(cta).borderRadius==='6px'&&getComputedStyle(cta).backgroundImage.includes('gradient'),'玩法主按钮缺少琥珀渐变');
      verify(getComputedStyle(scene.querySelector('.shore-talk')).backgroundColor==='rgb(20, 31, 64)','看海对话卡的底色不对');
      verify(!scene.querySelector('.shore-title').textContent.includes('LIGHTHOUSE'),'看海标题仍然显示英文装饰');
      const bounds=document.querySelector('#stageFrame').getBoundingClientRect();
      verify(bounds.bottom<=scene.getBoundingClientRect().bottom+2,'实时舞台超出海景');
      window.chrome.webview.postMessage('night-preview');
      if(!matchMedia('(prefers-reduced-motion: reduce)').matches){
        verify(document.getAnimations().some(a=>a.animationName==='tidal-ribbon'),'没有运行顶部流光');
      }
      await new Promise(resolve=>setTimeout(resolve,450));
      Tide.weather();
      const reset=document.querySelector('.tide-sheet[open]');
      reset.querySelector('.tide-choices').firstChild.click();reset.close();
      function play(name){
        scene.querySelector('.shore-extra').click();
        const list=Array.from(scene.querySelectorAll('.play-rack button'));
        list.find(b=>b.textContent===name).click();
        return document.querySelector('.tide-sheet[open]');
      }
      let d=play('流星许愿');
      d.querySelector('textarea').value='这是测试愿望';
      d.querySelector('.accent').click();
      verify(Tide.recall('上次许愿').kind==='wish' && !JSON.stringify(Tide.recall('许愿')).includes('测试愿望'),'愿望隐私');
      d=play('捡贝壳');
      d.querySelector('.shells button').click();
      verify(d.querySelectorAll('[data-face=open]').length===1&&d.querySelectorAll('.pairs button').length===10,'翻贝壳失败');d.close();
      d=play('追浪花');d.querySelector('.accent').click();d.querySelector('.accent').click();
      verify(d.querySelectorAll('.swells g').length===6,'六道浪花没有加载');d.close();
      d=play('沙滩画画');verify(d.querySelector('canvas').width===840,'沙画板尺寸不对');d.close();
      play('安静陪伴');
      verify(scene.classList.contains('silent-bay') && scene.querySelector('.shore-talk').hidden,'安静模式仍有对话');
      scene.querySelector('.shore-show').click();
      verify(!scene.classList.contains('silent-bay'),'安静模式未退出');
      d=play('海边回忆');verify(d.querySelectorAll('.bay-entry').length>=3 && !d.innerText.includes('测试愿望'),'回忆丢失或泄露愿望');
      d.close();
      d=play('海边合照');
      const beforeZoom=Tide.stage().userScale||1;Tide.stage().setUserScale(1.85);
      Array.from(d.querySelectorAll('.photo-options button')).find(b=>b.textContent==='抬手').click();
      Array.from(d.querySelectorAll('.photo-options button')).find(b=>b.textContent==='落日').click();
      d.querySelector('.accent').click();
      try{await until(()=>document.querySelector('.shore-photos img')?.naturalWidth>200,15000)}
      catch(err){throw Error(err.message+' '+document.querySelector('.tide-sheet[open] .sheet-note')?.textContent)}
      verify(Tide.stage().userScale===1.85,'拍照重置了人物缩放');Tide.stage().setUserScale(beforeZoom);
      window.chrome.webview.postMessage('photo-preview');await delay(600);
      verify(Tide.recall('合照')?.light==='sunset','没有记录拍照光线');
      document.querySelector('.tide-sheet[open]').close();
      await page('小鱼丸','#/chat','#cin');
      verify(Tide.recall('还记得那次捡贝壳吗').kind==='shell'&&!Tide.recall('普通话题'),'共同经历回忆范围不对');
    });
    }
    await check('生理面板', async function () {
      var frame = await page('生理面板','#/physio','.physio-page');
      await until(function(){return frame.contentDocument?.getElementById('model-badge')?.textContent.includes('就绪');},20000);
      verify(frame.getBoundingClientRect().height > 200,'生理面板尺寸过小');
      verify(frame.contentWindow.PhysioStudio?.avatar?.ready,'完整面板模型未就绪');
      verify(frame.contentDocument.querySelectorAll('[data-board]').length >= 6,'完整面板栏目缺失');
      var stageTab=frame.contentDocument.querySelector('[data-board="stage"]');
      stageTab.click();
      await until(function(){return (frame.contentDocument.getElementById('stage-console-inline')?.innerText || '').includes('万圣节');},5000);
      var forbidden=/长裙|短裙|裙子切换|穿鞋|脱鞋|^[大中小]号$|体型|换装-[大中小]号/;
      verify(!Array.from(frame.contentDocument.querySelectorAll('#stage-console-inline button,#stage-console button'))
        .some(function (b){return forbidden.test(b.textContent.trim());}),'生理面板仍有已移除选项');
      var timing=frame.contentWindow.performance.getEntriesByType('resource').find(function(r){return r.name.endsWith('.moc3');});
      verify(timing && timing.name.includes('/stage-assets/'),'生理面板仍远程加载模型');
      return '完整栏目、本地模型、动作面板均已打开';
    });
    await check('生理滑块即时预览、每次修改只提交最终值、对话共用状态', async function () {
      var frame = document.querySelector('.physio-page');
      var child = frame.contentWindow, doc = frame.contentDocument;
      async function phase(name,read,timeout) {
        try { return await until(read,timeout); }
        catch (error) { throw new Error(name+'超时'); }
      }
      await phase('连接共享状态',function () { return doc.getElementById('state-source').textContent === '与聊天同步'; },16000);
      var outerFetch = window.fetch;
      var state = child.PhysioStudio.state;
      var commits = [];
      var previews = new Set();
      var savedDraft = localStorage.getItem('fb:draft');
      window.fetch = function (path,init) {
        if (path === 'physio/api/state') return Promise.resolve(Response.json(state));
        if (path === 'physio/api/event') {
          var event = JSON.parse(init.body);
          commits.push(event);
          return phase('等待即时预览',function () { return previews.has(event.op); },2400).then(function () {
            if (event.op === 'need') {
              state.needs[event.key] = event.value;
              state.energy = 57;
              state.physiology.asleep = false;
            }
            if (event.op === 'config') state.motion = event.motion;
            if (event.op === 'pregnancy') return Response.json({ok:false},{status:503});
            return Response.json(state);
          });
        }
        return outerFetch.call(this,path,init);
      };
      function set(id,value,type) {
        var element=doc.getElementById(id);
        element.value=value;
        element.dispatchEvent(new child.Event(type || 'input',{bubbles:true}));
        return element;
      }
      try {
        doc.querySelector('[data-board=body]').click();
        set('need-input-thirst',40);
        set('need-input-thirst',65);
        set('need-input-thirst',81);
        set('need-input-thirst',81,'change');
        await phase('口渴数值预览',function () { return doc.getElementById('need-output-thirst').textContent === '81'; },1600);
        previews.add('need');
        await phase('口渴保存',function () { return commits.length === 1 && state.needs.thirst === 81; },3000);
        verify(commits[0].op==='need' && commits[0].value===81,'拖动产生了中间值请求');
        doc.getElementById('open-settings').click();
        set('motion',36);
        set('motion',36,'change');
        await phase('跟随幅度预览',function () { return doc.getElementById('motion-output').textContent === '36%'; },1600);
        previews.add('config');
        await phase('跟随幅度保存',function () { return commits.length === 2 && state.motion === .36; },3000);
        verify(commits[1].op === 'config','跟随幅度未同步');
        doc.getElementById('settings-dialog').close();
        doc.querySelector('[data-board=status]').click();
        var previousWeek = doc.getElementById('preg-week-slider').value;
        var currentWeek = Number(previousWeek) === 12 ? 13 : 12;
        set('preg-week-slider',currentWeek);
        set('preg-week-slider',currentWeek,'change');
        await phase('滑块即时预览',function () { return Number(doc.getElementById('preg-week-out').textContent) === currentWeek; },1600);
        previews.add('pregnancy');
        await phase('同步失败回退',function () { return doc.getElementById('preg-week-slider').value === previousWeek &&
          doc.getElementById('toast').textContent.includes('修改未保存'); },3000);
        doc.getElementById('stage-chat-input').value = '面板草稿回归';
        doc.getElementById('stage-chat').requestSubmit();
        var composer = await phase('切回聊天',function () { return document.getElementById('cin'); },4000);
        verify(composer.value.includes('面板草稿回归'),'面板文字未带入对话');
        await phase('对话共用状态显示',function () { return document.querySelector('#ccbody .cc-life')?.textContent.includes('精力 57%') && !sub.textContent.includes('%') && sub.textContent.includes('口渴'); },4000);
      } finally {
        window.fetch = outerFetch;
        if (savedDraft == null) localStorage.removeItem('fb:draft'); else localStorage.setItem('fb:draft',savedDraft);
        if (document.getElementById('cin')) document.getElementById('cin').value = savedDraft || '';
      }
      return '即时读数、联机合并、失败回退、带草稿切页以及聊天状态同步通过';
    });
    await check('人体节律 · 连续模拟、激素反馈和旧存档', async function () {
      var engine = await import('/stage-assets/engine.mjs');
      var dry = engine.fresh();
      dry.digest.water = 0;
      var drink = structuredClone(dry);
      engine.act(drink,'drink');
      verify(drink.needs.urine === dry.needs.urine && drink.hydration === dry.hydration,'喝水瞬间改变膀胱或水合度');
      engine.advance(drink,90);
      engine.advance(dry,90);
      verify(drink.hydration > dry.hydration && drink.needs.urine > dry.needs.urine &&
        drink.needs.thirst < dry.needs.thirst,'饮水后的吸收和排泄顺序错误');
      var meal = engine.fresh();
      var glucose = meal.physiology.glucose;
      engine.act(meal,'eat');
      verify(meal.physiology.glucose === glucose,'尚未消化已升高血糖');
      engine.advance(meal,120);
      verify(meal.physiology.glucose > glucose && meal.physiology.insulin > .12,'吸收后缺少血糖和胰岛素反应');
      var sleep = engine.fresh();
      sleep.sleepHistory = [];
      sleep.minutes = 22*60;
      sleep.physiology.adenosine = .84;
      engine.advance(sleep,1);
      verify(sleep.physiology.asleep,'高睡眠压力下未进入夜睡');
      engine.advance(sleep,570);
      verify(!sleep.physiology.asleep && sleep.sleepHours > 7 && sleep.sleepHours < 10 &&
        sleep.physiology.adenosine < .3,'跨午夜睡眠或睡眠压力未正确累计');
      for (var i=0;i<4;i++) engine.advance(sleep,1440);
      verify(sleep.sleepHours < 12,'睡眠时长累计数天后异常');
      delete sleep.sleepHistory;
      sleep.sleepHours = 24;
      verify(engine.restore(sleep).sleepHours < 12,'旧存档的异常睡眠累计仍被保留');
      var cycle = engine.fresh();
      engine.setCycle(cycle,6);
      var follicularTemperature=Number(engine.metrics(cycle).temperature), baselineMood=cycle.affect.valence;
      engine.setCycle(cycle,13);
      var surge=engine.metrics(cycle).lh;
      engine.setCycle(cycle,21);
      verify(surge>engine.metrics(cycle).lh,'黄体生成素缺少排卵前峰值');
      verify(Number(engine.metrics(cycle).temperature)>follicularTemperature,'黄体期基础体温没有略升');
      verify(cycle.affect.valence===baselineMood,'正常周期切换直接改变了情绪');
      var mid = engine.metrics(cycle).progesterone;
      engine.setCycle(cycle,28);
      verify(engine.metrics(cycle).progesterone < mid,'经前孕激素没有下降');
      engine.setCycle(cycle,14);
      for (var attempt=0;attempt<60 && cycle.pregnancy.implantAt==null;attempt++) {
        engine.act(cycle,'conceive');
        if (cycle.pregnancy.implantAt==null) engine.advance(cycle,1);
      }
      verify(cycle.pregnancy.implantAt!=null && engine.metrics(cycle).hcg === 0 &&
        cycle.pregnancy.status === 'none','未着床就标记妊娠');
      for (var day=0;day<9;day++) engine.advance(cycle,1440);
      verify(cycle.pregnancy.status === 'pregnant' && engine.metrics(cycle).hcg > 0 && !engine.period(cycle),'着床后的激素和周期状态不一致');
      var fasting = engine.fresh();
      fasting.digest.stomach=fasting.digest.intestine=0;
      engine.advance(fasting,720);
      verify(Number(engine.metrics(fasting).bloodSugar)>=3.9,'普通隔夜空腹进入异常低血糖');
      var hydrated=engine.fresh(), dehydrated=structuredClone(hydrated);
      hydrated.digest.water=dehydrated.digest.water=0;
      hydrated.physiology.osmolality=.15;
      dehydrated.physiology.osmolality=.78;
      engine.advance(hydrated,120);engine.advance(dehydrated,120);
      verify(dehydrated.physiology.vasopressin>hydrated.physiology.vasopressin &&
        dehydrated.needs.urine<hydrated.needs.urine,'缺水没有触发保水反馈');
    });
    await check('子宫剖视 · 标签、液面即时预览和同步', async function () {
      var frame = await page('生理面板','#/physio','.physio-page');
      var doc = await until(function () {
        return frame.contentWindow.PhysioStudio && frame.contentDocument;
      },12000);
      await until(function () { return doc.getElementById('state-source').textContent === '与聊天同步'; },12000);
      var child = frame.contentWindow, original = window.fetch, writes = [];
      var state = child.PhysioStudio.state;
      window.fetch = function (path,options) {
        var route = String(path);
        if (route === 'physio/api/event') {
          var patch = JSON.parse(options.body);
          writes.push(patch);
          state.cavity.storage = patch.storage;
          return Promise.resolve(Response.json(state));
        }
        if (route === 'physio/api/state') return Promise.resolve(Response.json(state));
        return original.call(this,path,options);
      };
      try {
        doc.querySelector('[data-board=anatomy]').click();
        var diagram = doc.getElementById('uterus-diagram');
        await until(function () { return diagram.dataset.phase && diagram.getBoundingClientRect().width > 175; },6000);
        doc.querySelector('[data-anatomy=cervix]').click();
        verify(doc.getElementById('uterus-note').textContent.includes('宫颈管'),'解剖标注无法切换');
        var slider = doc.getElementById('cav-storage');
        function change(value,event) {
          slider.value = value;
          slider.dispatchEvent(new child.Event(event,{bubbles:true}));
        }
        function sampleFluid() {
          return diagram.getContext('2d').getImageData(diagram.width/2,diagram.height*.51,1,1).data;
        }
        slider.dispatchEvent(new child.Event('pointerdown',{bubbles:true}));
        change(0,'input');
        await until(function () { return diagram.dataset.level === '0'; },2500);
        var empty = sampleFluid();
        change(184,'input');
        await until(function () { return diagram.dataset.level === '92'; },2500);
        verify(doc.getElementById('cav-storage-intimate').value === '184' &&
          doc.getElementById('womb-store-pct').textContent === '92%','亲密页和剖视图预览未使用同一液位');
        verify(!writes.length,'拖动过程中提交了中间值');
        var filled = sampleFluid();
        verify(filled[2] > empty[2]+45,'滑块读数变化了，剖视液面没有变化');
        verify(filled[0]>220&&filled[1]>220&&filled[2]>220 &&
          Math.max(filled[0],filled[1],filled[2])-Math.min(filled[0],filled[1],filled[2])<24,
          '液位显示颜色不是乳白色');
        change(184,'change');
        await until(function () { return writes.some(function (patch) { return patch.op === 'cavity' && patch.storage === 184; }); },3000);
        verify(doc.getElementById('uterus-level-value').textContent === '92%','图旁液位读数未同步');
        window.chrome.webview.postMessage('uterus-preview');
        await delay(350);
        doc.querySelector('[data-board=status]').click();
        doc.querySelector('[data-board=intimate]').click();
        var mirror=doc.getElementById('cav-storage-intimate');
        mirror.dispatchEvent(new child.Event('pointerdown',{bubbles:true}));
        mirror.value='96';mirror.dispatchEvent(new child.Event('input',{bubbles:true}));
        await page('生命','#/life','.mon-life .mon-hero');
        verify(writes.length===2 && writes[1].storage===96,'切页时丢失正在编辑的液位');
        await page('生理面板','#/physio','.physio-page');
        await until(function () {
          var current=document.querySelector('.physio-page')?.contentDocument;
          return current?.getElementById('cav-storage')?.value==='96';
        },6000);
      } finally { window.fetch = original; }
    });
    await check('亲密联动 · 同页反馈、安抚和跨页摘要', async function () {
      var original=window.fetch, step='准备测试状态';
      var engine=await import('/stage-assets/engine.mjs');
      var state=engine.fresh();
      engine.setCavity(state,{storage:144,desire:53});
      state.cavity.heat=70;
      engine.setNeed(state,'tension',76);
      engine.setNeed(state,'anger',61);
      window.fetch=function(path,options){
        if(path==='physio/api/state')return Promise.resolve(Response.json(state));
        if(path==='physio/api/event'){
          var patch=JSON.parse(options.body);
          if(patch.op!=='cavity')return Promise.resolve(Response.json({ok:false},{status:400}));
          if(patch.kind)engine.cavityEvent(state,patch.kind);else engine.setCavity(state,patch);
          return new Promise(resolve=>setTimeout(()=>resolve(Response.json(state)),280));
        }
        return original.call(this,path,options);
      };
      try {
        await window.ChaoxiPhysio.read(true);
        step='打开亲密页';
        await page('生理面板','#/physio/intimate','.physio-page');
        var doc=await until(function(){
          var current=document.querySelector('.physio-page');
          var active=current?.contentDocument;
          return current?.src.endsWith('?board=intimate') && current.contentWindow?.PhysioStudio && active?.body.dataset.board==='intimate' && active;
        },9000);
        step='初始液位';
        await until(function(){return doc.getElementById('intimacy-overview').textContent.includes('液位 72%');},7000);
        step='滑动即时反馈';
        var desire=doc.getElementById('cav-desire');
        desire.value='91';
        desire.dispatchEvent(new Event('input',{bubbles:true}));
        await until(function(){return doc.getElementById('womb-desire').textContent==='91 / 100';},2600);
        verify(doc.getElementById('intimacy-overview').textContent.includes('欲望 91') &&
          doc.getElementById('uterus-intimacy').textContent.includes('欲望 91'),'欲望滑块和摘要未同步');
        desire.dispatchEvent(new Event('change',{bubbles:true}));
        step='安抚即时反馈';
        doc.querySelector('[data-cavity-act=soothe]').click();
        await until(function(){return doc.getElementById('intimacy-tension').textContent==='46 / 100' &&
          doc.getElementById('womb-heat').textContent==='20 / 100';},3500);
        verify(state.cavity.storage===144,'安抚错误改变液位');
        doc.querySelector('[data-board=body]').click();
        verify(Number(doc.getElementById('need-output-tension').textContent)===46,'身体页没有收到安抚后的紧张值');
        step='概览';
        var overview=await page('概览','#/overview','[data-intimacy-summary]');
        await until(function(){return overview.textContent.includes('液位 72% · 欲望 73 · 热度 20');},6000);
        step='聊天';
        var chat=await page('小鱼丸','#/chat','.cc-intimacy-state');
        await until(function(){return chat.textContent.includes('欲望 73');},5000);
        step='生命';
        var life=await page('生命','#/life','.mon-life');
        var card=Array.from(life.querySelectorAll('.mon-card')).find(c=>c.querySelector('h2')?.textContent==='亲密状态');
        verify(card?.textContent.includes('剧情液位')&&card.textContent.includes('46'),'生命未显示同一份紧张和场景读数');
        step='控制台';
        var console=await page('控制台','#/console','.mon-console');
        verify(console.textContent.includes('亲密状态')&&console.textContent.includes('剧情热度'),'控制台未接入共享场景');
      } catch (error) { throw Error(step+' · '+error.message); }
      finally { window.fetch=original; }
    });
    await check('聊天驱动 · 概念提及、身体事件和延迟应激', async function () {
      var engine = await import('/stage-assets/engine.mjs');
      var baseline=engine.fresh(), changed=structuredClone(baseline);
      ['去喝点水','你喝了水吗？','我刚喝完了一杯水','假设你喝完了一杯水','昨天你喝了水','你没有喝完水'].forEach(function(text){
        verify(!engine.converse(changed,text),'误把普通聊天当成生理事件');
      });
      verify(engine.converse(changed,'突然一声巨响，把你吓坏了。'),'没有识别明确受惊');
      verify(engine.metrics(changed).heartRate>engine.metrics(baseline).heartRate &&
        engine.metrics(changed).breathing>engine.metrics(baseline).breathing,'自主神经反应未同步');
      verify(engine.metrics(changed).cortisol===engine.metrics(baseline).cortisol,'压力激素随话语瞬间跳升');
      verify(changed.cycle.day===baseline.cycle.day && changed.cavity.storage===baseline.cavity.storage &&
        changed.needs.urine===baseline.needs.urine,'情绪变化串入无关器官');
      engine.advance(changed,30);engine.advance(baseline,30);
      verify(engine.metrics(changed).cortisol>engine.metrics(baseline).cortisol,'压力激素没有延迟反馈');
      var tension=changed.needs.tension;
      engine.converse(changed,'对不起，慢慢来，我陪着你。');
      verify(changed.needs.tension<tension && changed.chatReaction.label==='被道歉安抚','安抚没有缓解紧张');
      var beforeWater=changed.digest.water,hydration=changed.hydration;
      engine.converse(changed,'你刚喝完了一杯水。');
      verify(changed.digest.water>beforeWater&&changed.hydration===hydration,'饮水未经过吸收过程');
      engine.advance(changed,130);
      verify(!changed.chatReaction,'过期聊天反应没有回落');
      engine.setPregnancyWeek(changed,40);
      for(var day=0;day<7;day++)engine.advance(changed,1440);
      verify(engine.phase(changed)==='产后恢复'&&!engine.period(changed),'足月后未进入恢复阶段');
      for(var day=0;day<42;day++)engine.advance(changed,1440);
      verify(engine.period(changed)&&!engine.metrics(changed).hcg,'产后恢复后周期未接回');
    });
    await check('聊天反应 · 聊天状态卡与生命读数共用快照', async function () {
      var original=window.fetch;
      var engine=await import('/stage-assets/engine.mjs');
      var state=engine.fresh();
      engine.converse(state,'辛苦了，我陪着你。');
      window.fetch=function(path,options){
        if(path==='physio/api/state')return Promise.resolve(Response.json(state));
        return original.call(this,path,options);
      };
      try{
        await page('小鱼丸','#/chat','#ccard');
        chatStatus(true);
        await until(function(){return document.querySelector('.cc-reaction-state')?.textContent.includes('感到安心');},7000);
        var life=await page('生命','#/life','.mon-life .mon-lead');
        verify(life.textContent.includes('感到安心'),'生命页的状态来自另一份快照');
      }finally{
        window.fetch=original;
      }
    });
    await check('自选搭配、历史套装和跨页着装同步', async function () {
      var original = window.fetch;
      var stored = outfitChoice;
      var paths = ['items','fit','wardrobe','lock','outfit-choice','overview','timeline','qzone'];
      var snapshots = paths.map(function (key) { return localStorage.getItem('fb:'+key); });
      var defaults = {top:'t01',bottom:'b01',dress:'',hosiery:'',panties:'',lingerie:''};
      var currentFit = {...defaults};
      var outfits = [{id:'a',name:'初始套装',monologue:'初始搭配的备注',top:'浅蓝短上衣',bottom:'白色半裙',shoes:'帆布鞋',accessories:'珍珠发夹'},{id:'b',name:'海风套装',dress:'雾蓝色棉布连衣裙',outerwear:'米色薄开衫',hosiery:'白色短袜',shoes:'浅色帆布鞋',accessories:'海星发卡'}];
      var currentPreset = outfits[0], posts = [], reject = false, qzone = [];
      var items = {him:[{id:'m13',name:'测试眼罩'}],lingerie:[{id:'l1',cat:'wear',name:'测试衣装'}],top:[{id:'t01',name:'浅蓝上衣'}],bottom:[{id:'b01',name:'白色半裙'}],
        dress:[{id:'d01',name:'验收连衣裙',detail:'浅蓝裙摆，腰间系一条白色丝带'}]};
      function reply(body,status) { return Promise.resolve(Response.json(body,{status:status||200})); }
      window.fetch = function (path,init) {
        var url = String(path);
        if (init?.method === 'POST') {
          if (/fit|wardrobe|lock|qzone/.test(url)) {
            posts.push(url);
            if (url === 'api/fit') {
              if (reject) return reply({ok:false},500);
              currentFit = JSON.parse(init.body);
              return reply({ok:true,fit:currentFit});
            }
            if (url === 'api/wardrobe/wear') {
              currentPreset = outfits.find(function (o) { return o.id === JSON.parse(init.body).id; });
              return reply({ok:true,name:currentPreset.name});
            }
            if (url === 'api/qzone/post') {
              qzone = [{text:'说说同步验收',ts_cn:'2026-12-10',src:'local'}];
              return reply({ok:true});
            }
            return reply({ok:false},404);
          }
        }
        if (url === 'api/items') return reply({items:items,defaults:defaults});
        if (url === 'api/lock') return reply({ok:true,unlocked:true});
        if (url === 'api/fit') return reply({ok:true,fit:currentFit});
        if (url === 'api/wardrobe') return reply({current:currentPreset,outfits:outfits,history:[{name:'海风套装',outfit_id:'b'}]});
        if (url === 'api/overview') return reply({wardrobe:currentPreset});
        if (url === 'api/qzone') return reply({items:qzone});
        return original.call(this,path,init);
      };
      function textIncludes(selector,text) {
        return until(function () { return document.querySelector(selector)?.textContent.includes(text); },7000);
      }
      try {
        forgetReads(paths);
        outfitChoice = null;
        await page('概览','#/overview','.hero');
        await textIncludes('.hero .hd','初始套装');
        await page('衣柜','#/wardrobe','.wtop .wearbtn');
        Array.from(document.querySelectorAll('.fittabs button')).find(function (b) { return b.textContent === '连衣裙'; }).click();
        document.querySelector('.fitem:not(.fitem-none)').click();
        verify(document.querySelector('.wcurrent').textContent.includes('初始套装'),'选草稿时提前改了当前穿着');
        document.querySelector('.wearbtn').click();
        await textIncludes('.wcurrent','验收连衣裙');
        await page('概览','#/overview','.hero');
        await textIncludes('.hero .hd','验收连衣裙');
        await textIncludes('.tile.c-pink .td','验收连衣裙');
        await page('小鱼丸','#/chat','#ccard');
        await textIncludes('.cc-outfit','验收连衣裙');
        verify(document.querySelector('.ccmono').hidden,'自选搭配沿用了旧套装备注');
        await page('生理面板','#/physio','.physio-page');
        await textIncludes('#sub','验收连衣裙');
        await page('衣柜','#/wardrobe','.wrecent button');
        verify(document.querySelector('.set-preview:last-child').textContent.includes('海星发卡'),'缺少配饰');verify(document.querySelector('.wtop .look-parts').textContent.includes('浅蓝裙摆'),'缺少自选细节');await delay(250);window.chrome.webview.postMessage('wardrobe-preview');await delay(250);
        const pickSlot=async label=>{
          Array.from(document.querySelectorAll('.fittabs button')).find(b=>b.textContent===label).click();
          await delay(120);
          document.querySelector('.fitem:not(.fitem-none)').click();
          await delay(100);
          return document.getElementById('fit-reaction');
        };
        const mask=await pickSlot('给你用');
        verify(mask?.offsetWidth&&mask.textContent.includes('测试眼罩')&&mask.querySelector('video').poster.includes('ticklish_giggle'),'给你用道具反应没显示');
        const first=mask.textContent;
        const again=await pickSlot('给你用');verify(again.textContent!==first,'连续点击重复');
        verify(tidePicked('刚才选的那个').id==='m13'&&!tidePicked('那个'),'道具上下文不正确');
        const wear=await pickSlot('情趣');
        verify(wear?.offsetWidth&&wear.querySelector('video').poster.includes('mirror_check')&&!tidePicked('这件').saved,'情趣衣装预览状态不正确');
        document.querySelector('.wrecent button').click();
        await textIncludes('.wcurrent','海风套装');
        await page('概览','#/overview','.hero');
        await textIncludes('.hero .hd','海风套装');
        await page('衣柜','#/wardrobe','.wtop .wearbtn');
        for(const k of ['情趣','给你用']){
          Array.from(document.querySelectorAll('.fittabs button')).find(b=>b.textContent===k).click();
          document.querySelector('.fitem:not(.fitem-none)').click();
          verify(document.getElementById('fit-reaction')?.textContent.includes('测试'),k+'没有反馈');
        }
        reject = true;
        document.querySelector('.wtop .wearbtn').click();
        await textIncludes('.wtop .wearbtn','再试一次');
        verify(document.querySelector('.wcurrent').textContent.includes('海风套装'),'失败的换衣覆盖了当前穿着');
        await page('说说','#/qzone','.empty');
        Array.from(document.querySelectorAll('#actions button')).find(function (b) { return b.textContent === '让她发一条'; }).click();
        await textIncludes('#view','说说同步验收');
        verify(posts.join(',') === 'api/fit,api/wardrobe/wear,api/fit,api/qzone/post','出现重复提交或错误的 API 路径');
      } finally {
        window.fetch = original;
        outfitChoice = stored;
        forgetReads(paths);
        paths.forEach(function(key,index) {
          if (snapshots[index] == null) localStorage.removeItem('fb:'+key);
          else localStorage.setItem('fb:'+key,snapshots[index]);
        });
      }
    });
    await check('生命 · 当前体征、可切换趋势和历史采样', async function () {
      var root=await page('生命','#/life','.mon-life');
      await until(function () {return root.querySelector('.mon-vitals') && root.querySelector('.mon-sample')?.textContent.includes('精力');},11000);
      verify(root.querySelector('.mon-vitals').textContent.includes('mmHg') &&
        root.querySelector('.mon-vitals').textContent.includes('mmol/L'),'体征读数或单位缺失');
      var chart=root.querySelector('.mon-plot canvas');
      verify(chart.getBoundingClientRect().height > 150,'趋势图没有绘制');
      var range=Array.from(root.querySelectorAll('.mon-segments button')).find(b=>b.textContent==='6 小时');
      range.click();
      await until(function () {return range.getAttribute('aria-pressed')==='true' && !chart.hidden;},7000);
      var metric=root.querySelector('.mon-metric-select select');
      metric.value='thirst';metric.dispatchEvent(new Event('change',{bubbles:true}));
      var timeline=root.querySelector('.mon-inspect input');
      timeline.value='0';timeline.dispatchEvent(new Event('input',{bubbles:true}));
      verify(root.querySelector('.mon-sample').textContent.includes('口渴') &&
        root.querySelector('.mon-trend-summary').textContent.includes('平均'), '采样读数和趋势统计未切换');
      window.chrome.webview.postMessage('life-preview');
      await delay(350);
    });
    await check('控制台 · 服务、读数和备份操作', async function () {
      var root=await page('控制台','#/console','.mon-console');
      await until(function () {return root.querySelector('.mon-service');},9000);
      verify(root.querySelector('.mon-service-list').textContent.includes('潮汐主服务') &&
        root.querySelector('.mon-hero-stats').textContent.includes('在线服务'),'缺少实际服务检测数值');
      verify(root.querySelector('.mon-signals').children.length>=8 && root.textContent.includes('皮质醇'),'控制台身体与激素读数不齐');
      await until(function () {return root.querySelector('.mon-backups') && !root.querySelector('.mon-backups').textContent.includes('正在读取');},7000);
      verify(Array.from(root.querySelectorAll('button')).some(b=>b.textContent==='创建备份'),'创建备份入口缺失');
      window.chrome.webview.postMessage('console-preview');
      await delay(350);
      var original=window.fetch;
      try {
        var checked=false;
        window.fetch=function(path,options){
          if(String(path).startsWith('api/backup/verify?')){
            checked=true;
            return Promise.resolve(Response.json({ok:true,checked:12}));
          }
          return original.call(this,path,options);
        };
        var backup=root.querySelector('.mon-backup');
        if(backup){
          verify(backup.querySelector('a').href.includes('api/backup/download?name=') &&
            backup.querySelector('a').hasAttribute('download'),'备份下载链接不完整');
          backup.querySelector('button').click();
          await until(function () {return checked && backup.querySelector('button').textContent==='已通过';},4000);
        }
      }finally{window.fetch=original}
    });
    for (var item of [
      ['概览','#/overview'],['时间线','#/timeline'],['日记本','#/diary'],['画册','#/album'],
      ['衣柜','#/wardrobe'],['生命','#/life'],['控制台','#/console'],['说说','#/qzone'],['关于','#/about']
    ]) {
      await check(item[0], async function () {
        var content = await page(item[0],item[1],'*');
        var text = document.getElementById('view').innerText;
        verify(!/^(读不到|连接失败|加载失败)/.test(text.trim()),'页面返回加载错误');
        verify(!!content,'页面为空');
        if (item[1]==='#/overview') {
          verify(document.querySelector('a.ovchat[href="#/chat"]') && document.querySelector('a.tile[href="#/diary"]'),
            '概览入口无法通过键盘导航');
          window.chrome.webview.postMessage('overview-preview');
          await delay(650);
        }
      });
    }
    location.hash = '#/chat';
  })().finally(function () { result.complete=true; });
})();
