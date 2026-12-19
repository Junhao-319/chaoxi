// 海边小游戏在本机运行。只有主动点击发送时，才把输入和显示的场景带到聊天。
import { activities } from './bay.mjs';
import { mountBaySandbox } from './bay-sandbox.mjs';
export function mountShore(scene,{on,disturb,reduced,send,react,renderWater}) {
  const shell = document.createElement('section');
  shell.className = 'shore';
  shell.innerHTML = '<div class="shore-title"><strong>灯塔湾</strong><button class="bay-weather" aria-label="切换光线与天气"><small></small></button></div>'+
    '<div class="shore-talk"><div class="shore-who">小鱼丸 <span></span></div>'+
    '<div class="shore-line" aria-live="polite"></div>'+
    '<div class="shore-meter" hidden><i></i></div>'+
    '<div class="shore-tools"><button class="shore-play">打水漂</button>'+
    '<button class="shore-bottle">漂流瓶</button><button class="shore-hide" aria-label="收起对话">收起</button></div>'+
    '<form><input aria-label="和小鱼丸说话" placeholder="和她说点什么…" maxlength="500" autocomplete="off">'+
    '<button class="sea-send" aria-label="发送">发送 <svg width="16" height="16" viewBox="0 0 24 24" aria-hidden="true"><path d="M4 12h16m-6-6 6 6-6 6"/></svg></button></form>'+
    '<small class="shore-context"></small></div><button class="shore-show" hidden>和她聊天</button>';
  scene.append(shell);
  Tide.syncSky();
  on(shell.querySelector('.bay-weather'),'click',()=>Tide.weather());
  const $ = selector=>shell.querySelector(selector);
  const talk=$('.shore-talk'), line=$('.shore-line'), input=$('input'), submit=$('.sea-send');
  const letter=document.createElement('textarea');
  letter.className='bay-letter';letter.hidden=true;letter.maxLength=500;
  letter.placeholder='写给下次来海边的自己…';
  letter.setAttribute('aria-label','漂流瓶里的信');
  input.after(letter);
  const sendLabel=submit.firstChild;
  const meter=$('.shore-meter'), play=$('.shore-play'), bottle=$('.shore-bottle');
  const info=$('.shore-context'), score=$('.shore-who span');
  const timers=new Set();
  let last=Date.now(), busy=false, mode='idle', round=0, target=0, pressed=null;
  let context='在灯塔湾一起看海', note='', draft='', savedLine='', ambient=0;
  let quiet=false,quietStart=0,quietElapsed=0;
  const key='tide:shore:message';
  try { note=localStorage.getItem(key)||''; } catch {}
  function after(fn,ms) {
    const id=setTimeout(()=>{timers.delete(id);fn();},ms);
    timers.add(id);
  }
  function say(text,face) {
    last=Date.now();
    line.textContent=text;
    line.scrollTop=0;
    if (!reduced.matches) line.animate([{opacity:.25,transform:'translateY(5px)'},{opacity:1,transform:'none'}],{duration:190,easing:'ease-out'});
    if (face) react(face);
    if (text && text !== '…' && !/没接通|上一条还在发送|这台设备没能保存/.test(text)) {
      window.tideSpeakLine?.(text, face ? {cue: face} : undefined);
    }
  }
  function refresh() {
    const writing=mode==='note', locked=mode==='throw';
    $('.shore-extra').disabled=busy || mode!=='idle';
    for(const b of shell.querySelectorAll('.bay-routes button'))b.disabled=busy || mode!=='idle';
    bottle.disabled=busy || (!writing && mode!=='idle');
    bottle.textContent=writing?'取消':note?'捞起纸条':'漂流瓶';
    play.disabled=busy || writing || locked;
    input.disabled=locked || mode==='aim';
    letter.hidden=!writing;input.hidden=writing;
    sendLabel.nodeValue=writing?'封好':'发送 ';
    input.placeholder=writing?'写张纸条，留给下次来的自己':'和她说点什么…';
    submit.disabled=busy || input.disabled;
    submit.setAttribute('aria-label',writing?'放入漂流瓶':'发送');
    info.textContent=writing?'只保存在本机，不会发到聊天':input.value.trim()?'随消息发送 · '+context:'';
  }
  function spark(x,y,kind) {
    if (reduced.matches) return;
    if(kind==='splash')return;
    if (kind==='shoot' && sandbox) { sandbox.spawnMeteor(x,y); return; }
  }
  function available() {
    return !scene.classList.contains('tu-immersive') && !quiet && !document.hidden && !document.querySelector('.tide-sheet[open]') && !busy && mode==='idle' && !input.value && document.activeElement!==input && !talk.hidden;
  }
  let nextPause=60000+Math.random()*45000;
  const pick=Tide.pick;
  function aside(){
    const {light,air}=document.documentElement.dataset;
    const game=Tide.recall('');
    const thought={
      passage:game?.signal?'还记得我们夜航的灯号吗？'+game.signal+'，就是让我等你一拍。':'',
      skip:game?.mine>game?.hers?'你刚刚扔了'+game.mine+'下对吧？手腕怎么甩的，教教我。':
        game?.mine===game?.hers?'刚才那把打平，我还想再来。':'刚才赢你的那块石头，找不着了。',
      sand:'等会儿潮水上来，咱俩画的就没了。',
      shell:'你挑的那枚贝壳，我想拿来串手链。',
      photo:'刚拍那张……我应该没眨眼吧。',
      wave:'刚才光顾着躲了，脚趾缝里还是沾了点沙。',
      wish:'我差点把刚许的愿说出来了。'
    }[game?.kind];
    const sky={
      rain:['你往里挪挪，伞边上一直在滴水。','雨点落海里，一下就找不到了。'],
      snow:['刚接住一片雪，摊开手就化了。','手有点冰，借我捂一下。'],
      cloud:['刚那片云好像一条趴着的狗。','我想等云散一点再走。']
    }[air] || [];
    const lightLines={
      dawn:['这么早，海边就咱俩。','天快亮了，我倒有点困了。'],
      day:['脚底这块沙好烫，还是水里舒服。','白天看灯塔，倒显得矮了。'],
      sunset:['你看，海面上那一条金色的，好像能一路走过去。','太阳落得好快，刚才还在上面一点。'],
      night:['刚才数到第七颗星，忘了从哪儿开始数的了。','月亮在水里晃得我有点晕。']
    }[light] || [];
    // Overcast weather takes precedence over clear-sky observations.
    const period={
      dawn:'这会儿连沙子都是凉的。',day:'水壶搁哪儿了？我有点渴。',
      sunset:'再坐一会儿就该回去了。',night:'这么晚了，浪声倒比白天清楚。'
    }[light];
    return pick([thought,period,...(sky.length?sky:lightLines),'坐久了，腿有点麻。','给你，刚捡的扁石头。']);
  }
  on(scene.querySelector('[data-sea-wind]'),'click',()=>{
    if (!available()) return;
    const blowing=scene.querySelector('[data-sea-wind]').getAttribute('aria-pressed')==='true';
    say(pick(blowing?['头发吹进嘴里了。','往这边挪点，帮我挡挡风。','我就知道该带根发绳。']:['刚才说什么？','总算听得清了。','耳边一下子静了。']));
  });
  const chatter=setInterval(()=>{
    if(quiet){countTime();return;}
    if (!available() || Date.now()-last<nextPause || ambient>=3) return;
    if(!ambient && Math.random()<.42 && !note && !Tide.recall('')?.gift && Date.now()-lastGift()>86400000){
      offerShell();ambient++;return;
    }
    const text=aside();
    if(!text)return;
    ambient++;
    nextPause=90000+Math.random()*90000;
    say(text);
    window.tideTone?.('reply',.86);
  },18000);
  on(window,'message',event=>{
    if (event.data?.type!=='chaoxi-shore-touch' || event.source!==document.getElementById('stageFrame')?.contentWindow ||
        event.origin!==location.origin || !available() || (event.data.zone!=='shy' && Date.now()-last<1200)) return;
    const text=Tide.touchLine(event.data.zone);
    if(!text)return;
    say(text);
    window.tideTone?.('glass');
  });
  on(scene,'pointerdown',e=>{
    if(!e.target.matches('.sea-surface,.sea-poster,.sea-scene'))return;
    if (quiet || e.button!==0 || !e.isPrimary) return;
    const rect=scene.getBoundingClientRect();
    const x=(e.clientX-rect.left)/rect.width,y=(e.clientY-rect.top)/rect.height;
    if (y<.48) {
      spark(x,y,'shoot');
      window.tideTone?.('star',.92+x*.2);
      if (!reduced.matches && available() && Date.now()-last>5500) say(pick(['刚才那一下，你看见没？','又没来得及许愿。','跑得真快。']));
    } else if (scene.dataset.motion==='playing') {
      if (available() && Date.now()-last>5500) say(pick(['行，站着别动。','溅我一袖子。','我可要泼回去了。']),'屑屑眼');
    }
  });
  on(scene.querySelector('[data-sea-ripple]'),'click',()=>{
    if(quiet)return;
    if (available()) say(pick(['小心裤脚。','这回轮到我了。','你看，水纹碰到一起了。']));
    after(()=>{disturb(.38,.62,1);window.tideTone?.('drop',1.18);},420);
  });
  function show(open) {
    talk.hidden=!open;
    $('.shore-show').hidden=open;
    last=Date.now();
  }
  on($('.shore-hide'),'click',()=>show(false));
  function lastGift(){try{return Number(localStorage.getItem('tide:last-gift'))||0;}catch{return 0;}}
  function offerShell(){
    const gift=['云母贝','海蓝贝','日光贝','紫蝶贝','薄荷贝'][Math.floor(Math.random()*5)];
    try{
      const jar=JSON.parse(localStorage.getItem('tide:shells'))||[];
      localStorage.setItem('tide:shells',JSON.stringify([...new Set([...jar,gift])]));
      localStorage.setItem('tide:last-gift',String(Date.now()));
    }catch{return;}
    Tide.remember('shell',{gift});
    context='小鱼丸刚送我一枚'+gift;
    say('刚才浪退下去，有个地方亮了一下。喏，'+gift+'，给你留着。','脸红');
    window.tideTone?.('glass');
  }
  function countTime(){
    if(quietStart)quietElapsed+=performance.now()-quietStart;
    quietStart=quiet&&!document.hidden?performance.now():0;
    if(quiet && quietElapsed>=60000 && !scene.dataset.quietSaved){
      Tide.remember('quiet');scene.dataset.quietSaved='1';context='在灯塔湾安静待了一会儿';
    }
  }
  function hush(on){
    if(!on)countTime();
    quiet=on;
    if(on){quietElapsed=0;delete scene.dataset.quietSaved;}
    quietStart=on?performance.now():0;
    scene.classList.toggle('silent-bay',on);
    $('.shore-show').textContent=on?'结束安静陪伴':'和她聊天';
    Tide.stage()?.app && document.getElementById('stageFrame').contentWindow.PhysioStudio.behavior?.setQuiet(on);
    show(!on);
  }
  on(document,'visibilitychange',countTime);
  on(window,'pagehide',countTime);
  on(window,'keydown',e=>{if(quiet && e.key==='Escape')hush(false);});
  on($('.shore-show'),'click',()=>quiet?hush(false):show(true));

  // Each impact loses horizontal speed and height. The next arc begins at the previous contact.
  function skip(count,her,done) {
    let i=0, x=her ? .66 : .19,y=.76;
    const stone=document.createElement('i');
    stone.hidden=reduced.matches;
    stone.className='shore-stone'+(her?' pink':'');
    shell.append(stone);
    function arc() {
      const nx=x+(her?-1:1)*.11*.82**i, ny=y-.066*.78**i;
      const duration=Math.round(320*.87**i);
      if(!reduced.matches) {
        const {width,height}=scene.getBoundingClientRect();
        const frames=[];
        for(let step=0;step<=12;step++){
          const f=step/12;
          const dx=(x+(nx-x)*f)*width, dy=(y+(ny-y)*f-.34*.68**i*f*(1-f))*height;
          frames.push({transform:'translate3d('+dx+'px,'+dy+'px,0)'});
        }
        stone.animate(frames,{duration,fill:'forwards'});
      }
      after(()=>{
        x=nx; y=ny; i++;
        disturb(x,y,1);
        window.tideTone?.('drop',(her?1.14:.85)+i*.085);
        score.textContent=(her?'小鱼丸':'你')+'　'+i+' 跳';
        if(i<count) arc();
        else {stone.remove();after(done,360);}
      },duration);
    }
    arc();
  }
  // Score the actual painted dot, including the return trip and scaled layouts.
  const runner=meter.firstElementChild;
  function aimPosition(){
    const track=meter.getBoundingClientRect();
    return track.width ? (runner.getBoundingClientRect().left-track.left)/track.width : target;
  }
  on(play,'pointerdown',e=>{
    if(mode!=='aim'||e.button!==0||e.isPrimary===false)return;
    pressed={id:e.pointerId,x:aimPosition()};
    runner.style.animationPlayState='paused';
  });
  function releaseAim(e){
    if(!pressed||e.pointerId!==pressed.id)return;
    runner.style.animationPlayState='';
    const shot=pressed;
    if(e.type==='pointercancel'||!play.contains(e.target))pressed=null;
    else after(()=>{if(pressed===shot)pressed=null;},500);
  }
  on(window,'pointerup',releaseAim);
  on(window,'pointercancel',releaseAim);
  on(window,'blur',()=>{pressed=null;runner.style.animationPlayState='';});
  const cancel=document.createElement('button');
  cancel.textContent='取消';cancel.hidden=true;play.after(cancel);
  on(cancel,'click',()=>{
    mode='idle';meter.hidden=cancel.hidden=true;pressed=null;runner.style.animationPlayState='';
    play.textContent='打水漂';say('石头先搁在这儿。');refresh();
  });
  on(play,'click',e=>{
    if(e.detail>1)return;
    if (mode==='idle') {
      window.tideTone?.('glass',.81);
      mode='aim';
      target=reduced.matches ? .5 : .57+Math.random()*.25;
      meter.hidden=cancel.hidden=false;
      meter.style.setProperty('--goal',target*100+'%');
      play.textContent='扔出去';
      say(reduced.matches?'挑好了？扔一块试试。':round?'这次我挑了块薄的。你先。':'等白点进了金色那一截再扔。');
      pressed=null;
      refresh();
      return;
    }
    if(mode!=='aim') return;
    const position=e.detail && pressed ? pressed.x : aimPosition();
    pressed=null;
    runner.style.animationPlayState='';
    const miss=Math.abs(position-target);
    const mine=reduced.matches ? 2+Math.floor(Math.random()*5) : miss<=.1 ? 6 : Math.max(1,6-Math.floor(miss*10));
    const hers=2+Math.floor(Math.random()*5);
    mode='throw';
    meter.hidden=cancel.hidden=true;
    refresh();
    say(pick(['我来数。','看落点。','这块能跳几下？']));
    skip(mine,false,()=>{
      say(pick(mine>4?['最后一下差点没看清。','这么远？我得使点劲了。','手腕怎么甩的？']:['看我这块。','我试试贴着水面扔。','这块薄，应该能多跳两下。']));
      skip(hers,true,()=>{
        round++;
        mode='idle';
        score.textContent='你 '+mine+'　·　她 '+hers;
        Tide.remember('skip',{mine,hers});
        context='在灯塔湾打水漂，我打了'+mine+'跳，小鱼丸打了'+hers+'跳';
        say(pick(mine===hers?['平了。再来一把？','怎么连落点都差不多。','这局谁也别赖账。']:
          mine>hers?['下回我先挑石头。','行，算你厉害。','早知道就跟你换了。']:
          ['这局归我。','刚才那一下，你数上了吧？','下把给你也挑块薄的。']),mine>hers?'脸红':'屑屑眼');
        play.textContent='再来一局';
        window.tideTone?.('star',mine>=hers?1:.86);
        scene.dataset.round=round;
        refresh();
      });
    });
  });
  function restore() {
    mode='idle'; input.value=draft;
    talk.classList.remove('bottle-mode');
    $('.shore-who').firstChild.nodeValue='小鱼丸 ';
    refresh();
  }
  on(bottle,'click',()=>{
    if(mode==='note'){restore();say(savedLine);return;}
    savedLine=line.textContent;
    draft=input.value;
    mode='note';
    talk.classList.add('bottle-mode');
    $('.shore-who').firstChild.nodeValue='我的漂流瓶 ';
    say(note?'这是上次留在瓶子里的信。':'封好这封信，下次再一起打开。');
    letter.value=note;
    refresh();letter.focus();
    window.tideTone?.('glass');
  });
  on(input,'input',refresh);
  on($('form'),'submit',e=>{
    e.preventDefault();
    const value=(mode==='note'?letter:input).value.trim();
    if(mode==='note'&&!value){letter.focus();say('先写两句，再把瓶口封好。');return;}
    if(!value || busy || input.disabled) return;
    if(mode==='note') {
      try {localStorage.setItem(key,value);} catch {say('这台设备没能保存纸条，内容还在输入框里。');return;}
      note=value; restore();
      say('我不偷看。等下次来，咱们再把它捞上来。','脸红');
      disturb(.48,.58,.62);
      window.tideTone?.('glass');
      return;
    }
    const accepted=send(value,(text,done,error)=>{
      if(!scene.isConnected)return;
      if(done){
        busy=false;
        if(error&&!input.value) input.value=value;
        say(error?'没接通，消息还在。再试一次？':text);
        refresh();
      } else {line.textContent=text;line.scrollTop=line.scrollHeight;}
    });
    if(!accepted){say('上一条还在发送，稍等一下。');return;}
    score.textContent='你 · '+value;
    busy=true;input.value='';say('…');refresh();
  });
  const rememberFn=(kind,description,details)=>{if(!Tide.remember(kind,details))return false;context=description;return true;};
  // Keep each star path or held signal owned by a single pointer.
  let activePointer=null;
  function sandboxOn(node,type,handler){
    if(!node.classList?.contains('bay-fx-canvas')||!type.startsWith('pointer'))return on(node,type,handler);
    if(type==='pointercancel'){
      const cancelDrag=()=>{
        if(activePointer===null)return;
        activePointer=null;
        handler({type:'pointercancel'});
      };
      on(window,'blur',cancelDrag);
      on(node,'lostpointercapture',e=>{if(e.pointerId===activePointer)cancelDrag();});
    }
    on(node,type,e=>{
      if(e.isPrimary===false||activePointer!==null&&activePointer!==e.pointerId)return;
      if(type==='pointerdown'&&e.button===0&&scene.matches('.sandbox-active'))activePointer=e.pointerId;
      if(type==='pointerup'||type==='pointercancel')activePointer=null;
      handler(e);
    });
  }
  const sandbox=mountBaySandbox(scene,{on:sandboxOn,after,say,react,disturb,remember:rememberFn,reduced,refresh});
  activities(scene,{on,after,react,say,spark,disturb,show,refresh,renderWater,reduced,sandbox,
    hush,remember:rememberFn});
  const greetings=['来，往我这边坐一点。','听，浪打在石头上，声音脆一点。'];
  const light=document.documentElement.dataset.light;
  if(light==='dawn')greetings.push('沙滩上还没几行脚印。');
  if(light==='night')greetings.push('看那盏灯，隔一会儿就亮一下。');
  if(light==='sunset')greetings.push('快看，太阳快挨到海了。');
  if(light==='day')greetings.push('这边的水浅，下来踩踩？');
  if(note)greetings.push('上回那只瓶子还在呢，捞上来看看？');
  const air=document.documentElement.dataset.air;
  if(air==='rain'||air==='snow')greetings.splice(1,greetings.length,air==='rain'?'站近点，伞不大。':'别动，你睫毛上有片雪。');
  say(pick(greetings));
  refresh();
  return ()=>{sandbox.dispose();if(quiet)hush(false);clearInterval(chatter);timers.forEach(clearTimeout);};
}

