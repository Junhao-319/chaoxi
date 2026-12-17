'use strict';
Tide.voice=(()=>{
  const desktop=navigator.userAgent.includes('ChaoxiWindows');
  const bridge=window.chrome?.webview;
  const voiceId='breeze-r03-v2';
  let clockTimer,ctx, frame, detach, current, call, holding=false, speechId=0, rearm=0, activeWatch=0;
  const interrupt=document.createElement('button');
  interrupt.className='voice-stop';
  interrupt.textContent='Ⅱ　打断';
  interrupt.hidden=true;
  interrupt.onclick=()=>chatSpeakStop();
  document.body.append(interrupt);
  // Smoke checks may feed PCM through an inaudible mixer to test the actual analyser.
  const silent=()=>!!(window.tideAudioMuted || navigator.webdriver || !window.tideMix?.on('tts') ||
    window.tideMix.value('tts')<=0);
  function init(){
    if(silent())return;
    if(!ctx && window.AudioContext)ctx=new AudioContext({latencyHint:'interactive'});
    if(ctx?.state==='suspended')ctx.resume().catch(()=>{});
  }
  function status(msg){
    if(call)call.querySelector('output').textContent=msg;
  }
  function resumeConversation(){
    if(!call || !call.querySelector('input').checked)return;
    clearTimeout(rearm);
    rearm=setTimeout(()=>{
      if(!call || !call.querySelector('input').checked || document.hidden || !document.hasFocus() ||
          holding || current || chatSeq || chatUploading || document.querySelector('dialog[open]'))return;
      call.querySelector('.mic-action').click();
    },750);
  }
  function playing(btn,active){
    if(!btn)return;
    btn.classList.toggle('playing',active);
    btn.setAttribute('aria-pressed',String(active));
    btn.querySelector('.sp-ico').textContent=active?'Ⅱ':'▶';
    if(!active)btn.querySelector('.sp-prog').style.width='0';
  }
  // A short history of measured energy travels across the bars. No idle oscillator.
  const reduced=matchMedia('(prefers-reduced-motion: reduce)');
  function meter(owner,cue){
    const history=[0,0,0,0,0];
    let last=-Infinity,avatar;
    function clear(){
      if(avatar)delete avatar.voiceLevel;
      avatar=null;
      call?.classList.remove('speaking');
      for(const target of [call,owner.btn]){
        if(!target)continue;
        for(let i=0;i<5;i++)target.style.removeProperty('--sample-'+i);
      }
    }
    function update(power){
      if(power==null || silent()){clear();return;}
      const actor=Tide.stage();
      if(avatar && actor!==avatar)delete avatar.voiceLevel;
      avatar=actor;
      if(avatar?.app?.ticker?.started){
        avatar.voiceLevel=power;
        if(cue?.turn && avatar.expressionHold?.turn===cue.turn){
          const clock=document.getElementById('stageFrame')?.contentWindow?.performance;
          if(clock)avatar.expressionHold.until=clock.now()+850;
        }
      }
      const now=performance.now();
      if(reduced.matches || now-last<40)return;
      last=now;
      history.shift();history.push(power);
      for(const target of [call,owner.btn]){
        if(!target)continue;
        history.forEach((v,i)=>target.style.setProperty('--sample-'+i,(.16+v*.84).toFixed(2)));
      }
    }
    return {update,clear};
  }
  function follow(audio,cue,btn,run){
    detach?.();
    try{init();}catch{}
    const owner=run||{btn};
    const levels=meter(owner,cue);
    if(!run)playing(btn,true);
    let release=window.tideMix.attach('tts',audio);
    let input,analyser,gain,measure;
    function update(){
      if(audio.paused || audio.ended)return;
      frame=requestAnimationFrame(update);
      if(measure)levels.update(measure());
    }
    function begin(){
      status('小鱼丸在说话');call?.classList.add('speaking');
      cancelAnimationFrame(frame);
      if(ctx?.state==='running' && !input){
        try{
          analyser=ctx.createAnalyser();
          measure=Tide.speechMeter(analyser);
          gain=ctx.createGain();
          input=ctx.createMediaElementSource(audio);
          // Measure before the mixer so changing volume cannot exaggerate a syllable.
          release();
          release=window.tideMix.attach('tts',gain);
          input.connect(analyser).connect(gain).connect(ctx.destination);
          audio.volume=1;
        }catch{measure=null;}
      }
      update();
    }
    function end(){
      cancelAnimationFrame(frame);
      levels.clear();
    }
    function done(){
      if(!run)interrupt.hidden=true;
      detach?.();
    }
    function progress(){
      if(!run && btn && audio.duration>0)
        btn.querySelector('.sp-prog').style.width=(audio.currentTime/audio.duration*100)+'%';
    }
    interrupt.hidden=false;
    const events={playing:begin,pause:end,waiting:end,ended:done,error:done,timeupdate:progress};
    for(const [type,fn] of Object.entries(events))audio.addEventListener(type,fn);
    detach=()=>{
      detach=null;end();
      if(!run)playing(btn,false);
      for(const [type,fn] of Object.entries(events))audio.removeEventListener(type,fn);
      input?.disconnect();analyser?.disconnect();gain?.disconnect();release();
    };
  }
  function stop(){
    clearTimeout(rearm);
    const previous=current;
    current=null;
    previous?.abort.abort();
    previous?.notify?.();
    previous?.levels?.clear();
    call?.classList.remove('speaking');
    detach?.();
    if(previous?.audio){
      previous.audio.pause();
      previous.audio.removeAttribute('src');
      previous.audio.load();
    }
    if(previous?.url)URL.revokeObjectURL(previous.url);
    playing(previous?.btn,false);
    interrupt.hidden=true;
    if(call&&!holding)status('轮到你了');
  }
  const soft=new Set(['温柔','害羞','难过','流泪','脸红']);
  const bright=new Set(['开心','调皮','惊讶','心动']);
  function mood(face){
    return ['脸红','害羞'].includes(face?.cue)?'shy':face?.cue==='调皮'?'playful':soft.has(face?.cue)?'soft':bright.has(face?.cue)?'bright':'natural';
  }
  function split(text,first,done){
    const limit=first?30:62;
    const head=text.slice(0,limit);
    const match=Array.from(head.matchAll(/[。！？!?\n]+/g)).find(m=>m.index>=4);
    if(first && !match && text.length>=12){
      const softBreak=Array.from(head.matchAll(/[，；、,; ]/g)).find(m=>m.index>=9);
      if(softBreak)return head.slice(0,softBreak.index+1);
    }
    if(match)return head.slice(0,match.index+match[0].length);
    if(text.length<limit)return done?text:'';
    const cut=Math.max(head.lastIndexOf('，'),head.lastIndexOf('、'),head.lastIndexOf(' '));
    return head.slice(0,cut>=10?cut+1:limit);
  }
  function start(btn){
    chatSpeakStop();
    const run=current={abort:new AbortController(),btn,manual:!!btn};
    interrupt.hidden=false;
    playing(btn,true);
    try{init();}catch{}
    status('在等小鱼丸开口…');
    return run;
  }
  async function synth(run,line,face){
    try{
      const spoken=line.replace(/[（(][^()（）\n]{0,19}[◡ω▽‿Д∀˘つ๑╥￣¬≧≦][^()（）\n]{0,19}[）)]/g,'').trim();
      if(!/[\p{L}\p{N}]/u.test(spoken))return 'silent';
      const query=ctx?.state==='running'?'stream=pcm16&':'';
      const response=await fetch('api/chat/tts?'+query+'t='+encodeURIComponent(spoken)+'&v='+voiceId+'&mood='+mood(face),{signal:run.abort.signal,cache:'no-store'});
      if(!response.ok)throw Error();
      if(response.body && response.headers.get('X-Tide-PCM'))return response;
      return await response.blob();
    }catch{return null;}
  }
  function pause(run,ms){
    return new Promise(done=>{
      const finish=()=>{clearTimeout(timer);run.abort.signal.removeEventListener('abort',finish);done();};
      const timer=setTimeout(finish,ms);
      run.abort.signal.addEventListener('abort',finish,{once:true});
    });
  }
  function nextLine(run){
    const tail=run.text.slice(run.offset);
    const text=tail.trimStart();
    const line=split(text,!run.offset,run.final);
    if(!line)return;
    const end=run.offset+tail.length-text.length+line.length;
    return {line,end,job:synth(run,line,run.face)};
  }
  async function play(run){
    while(current===run){
      const pending=run.pending||nextLine(run);
      if(!pending){
        if(run.final)break;
        await new Promise(resolve=>run.notify=resolve);
        continue;
      }
      run.pending=pending;
      const {line:clip,end,job}=pending;
      const blob=await job;
      if(current!==run)return;
      if(run.pending!==pending)continue;
      if(!blob)throw Error();
      const face=run.face;
      run.offset=end;
      run.pending=nextLine(run);
      if(blob==='silent')continue;
      const speed=chatRate==='-10%' ? .9 : chatRate==='+18%' ? 1.14 : 1;
      const rate=speed*(['shy','soft'].includes(mood(face)) ? .94 : mood(face)==='bright' ? 1.055 : 1);
      if(blob instanceof Response){
        run.streaming=true;
        const levels=run.levels=meter(run,face);
        call?.classList.add('speaking');status('小鱼丸在说话');
        await Tide.playPCM(ctx,blob,run,rate,(power,fraction)=>{
          if(current!==run)return;
          levels.update(power);
          if(run.btn)run.btn.querySelector('.sp-prog').style.width=100*(end-clip.length*(1-fraction))/run.text.length+'%';
        });
      }else{
        const audio=run.audio=new Audio(run.url=URL.createObjectURL(blob));
        follow(audio,face,null,run);
        audio.playbackRate=rate;
        audio.ontimeupdate=()=>{
          if(run.btn&&current===run&&audio.duration>0)run.btn.querySelector('.sp-prog').style.width=100*(end-clip.length*(1-audio.currentTime/audio.duration))/run.text.length+'%';
        };
        await new Promise((resolve,reject)=>{
          const finish=()=>{run.abort.signal.removeEventListener('abort',finish);resolve();};
          run.abort.signal.addEventListener('abort',finish,{once:true});
          audio.onended=finish;
          audio.onerror=reject;
          audio.play().catch(reject);
        });
        URL.revokeObjectURL(run.url);
        run.url=null;
      }
      if(current===run && (!run.final||run.offset<run.text.length)){
        const gap=['shy','soft'].includes(mood(face))?185:['playful','bright'].includes(mood(face))?55:100;
        await pause(run,/[。！？!?…]$/.test(clip)?gap:38);
      }
    }
    if(current===run){stop();if(!run.manual)resumeConversation();}
  }
  function perform(run,text,face,final=true){
    if(run!==current)return;
    text=text.trimStart();
    if(run.offset && !text.startsWith(run.text.slice(0,run.offset))){
      // A corrected final transcript must never replay already spoken words.
      stop();status('回复有更新，请看文字');return;
    }
    if(run.pending && !text.startsWith(run.text.slice(0,run.pending.end)))run.pending=null;
    run.text=text;run.face=face||run.face;run.final=final;
    if(run.started){
      if((run.audio||run.streaming)&&!run.pending)run.pending=nextLine(run);
      run.notify?.();run.notify=null;
      return;
    }
    run.started=true;run.offset=0;
    play(run).catch(()=>{
      if(current!==run)return;
      stop();
      if(silent()||window.__desktopSmoke)return;
      status('语音未连接，文字已保留');
      toast('请先打开小鱼丸语音连接器');
    });
  }
  function ticket(text,auto,voice,once=false){
    const requested=/(?:^|[，。！？\n])\s*(?:请|可以|能不能)?(?:用语音|语音)(?:回(?:复|答)?我?|说)(?:一下|吧|呀)?(?=$|[\s，。！？：!?:])/.test(text);
    if(silent())return {warm(){},cancel(){},play(){}};
    const use=desktop&&(call||once||requested||(auto&&voice===voiceId));
    if(!use)return {warm(){},cancel(){},play(reply,face,btn){if(auto)chatSpeak(reply,btn,voice,face);}};
    if(holding)cancelMic();
    const run=start();
    return {
      warm(partial,face){perform(run,partial,face,false);},
      cancel(){if(current===run)stop();},
      play(reply,face,btn){
        if(current!==run)return;
        if(btn){run.btn=btn;playing(btn,true);}
        perform(run,reply,face);
      }
    };
  }
  function cancelMic(){
    clearTimeout(rearm);clearTimeout(activeWatch);
    if(holding)bridge?.postMessage('mic:cancel:'+speechId);
    holding=false;
    call?.classList.remove('listening');
    if(call)call.querySelector('.mic-action').textContent='说一句';
  }
  function leave(){
    if(!call)return;
    clearInterval(clockTimer);cancelMic();call.remove();call=null;chatSpeakStop();
  }
  bridge?.addEventListener('message',e=>{
    if(!call || typeof e.data!=='string')return;
    if(e.data==='speech:inactive'){
      const check=call.querySelector('input');
      if(holding || check.checked){
        check.checked=false;
        cancelMic();status('语音输入已暂停');
      }
      return;
    }
    if(!holding)return;
    const prefix='speech:'+speechId+':';
    if(!e.data.startsWith(prefix))return;
    const content=e.data.slice(prefix.length);
    cancelMic();
    if(content.startsWith('!')){status(content.slice(1));return;}
    const ta=document.getElementById('cin');
    if(!ta)return;
    ta.value+=content;ta.oninput();
    if(call.querySelector('input').checked && document.hasFocus() && !document.hidden && !document.querySelector("dialog[open]") && ta.value===content && !chatQuote && !chatAttachmentDraft.length && !chatSeq && !chatUploading){
      status('等她回复…');void chatSendComposer();
    }else{ta.focus();status('可以改好再发送');}
  });
  function button(actions){
    if(!desktop || !bridge)return;
    const b=document.createElement('button');
    b.className='abtn call-open';b.textContent='语音';
    Tide.icon(b,'call');
    actions.append(b);
    b.onclick=()=>{
      if(call)return leave();
      init();
      call=document.createElement('div');
      call.className='voice-room';
      call.setAttribute('aria-label','和小鱼丸语音对话');
      call.innerHTML='<div class="voice-portrait"><img src="her-temp.webp" alt=""></div>'+
        '<div class="voice-detail"><strong>小鱼丸</strong><time>00:00</time><output>本机识别，发送前可修改</output></div>'+
        '<div class="voice-bars" aria-hidden="true"><i></i><i></i><i></i><i></i><i></i></div>'+
        '<div class="voice-actions"><label><input type="checkbox"> 连续对话 · 自动发送</label><button class="mic-action">说一句</button><button class="call-end">挂断</button></div>';
      Tide.icon(call.querySelector('.call-end'),'call');
      const since=performance.now();
      clockTimer=setInterval(()=>{
        if(!call)return;
        const t=Math.floor((performance.now()-since)/1000);
        call.querySelector('time').textContent=[Math.floor(t/60),t%60].map(x=>String(x).padStart(2,'0')).join(':');
      },1000);
      document.querySelector('.chatbar').before(call);
      call.querySelector('.call-end').onclick=leave;
      call.querySelector('input').onchange=e=>{
        clearTimeout(rearm);
        if(holding)cancelMic();
        status(e.target.checked?'点「说一句」开始，每轮播完再听':'确认草稿后再发送');
      };
      call.querySelector('.mic-action').onclick=e=>{
        if(holding){cancelMic();status('已取消');return;}
        chatSpeakStop();
        if(chatSeq){status('已打断，上一条文字还在接收');return;}
        if(call.querySelector('input').checked && (document.getElementById('cin').value || document.querySelector('.chatbar-preview') || chatQuote || chatAttachmentDraft.length)){
          status('请先处理输入框里的草稿');return;
        }
        holding=true;speechId++;
        call.classList.add('listening');
        activeWatch=setTimeout(()=>{if(holding){cancelMic();status('已停止收音');}},30000);
        e.currentTarget.textContent='取消';
        status('正在听…');
        bridge.postMessage('mic:start:'+speechId);
      };
    };
  }
  document.addEventListener('pointerdown',()=>{if(!ctx||ctx.state==='suspended')try{init();}catch{}},{capture:true,passive:true});
  document.addEventListener('keydown',e=>{if(e.key==='Escape' && call)leave();});
  document.addEventListener('visibilitychange',()=>{if(document.hidden)leave();});
  window.addEventListener('pagehide',leave);
  return {ticket,stop,button,leave,follow,silent,read(txt,btn,face){if(!silent())perform(start(btn),txt,face);}};
})();

