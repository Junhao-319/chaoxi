'use strict';
// One shared stage survives route changes. Only the latest unsaid moment lives
// here, never in the chat transcript or in the request sent to the server.
window.StageCues=(()=>{
  const pet=()=>document.documentElement.classList.contains('desktop-pet');
  const here=()=>document.body.matches('.home-mode,.chat-mode');
  let composing=false,waiting=false,restTimer,waitTimer,lastPhase='',lastActor;
  function sync(){
    const a=stageReady?Tide.stage():null;
    const input=document.getElementById('cin');
    const visible=a?.app?.ticker?.started&&!document.hidden;
    const phase=visible&&here()&&waiting?'thinking':
      visible&&!pet()&&composing&&input&&document.activeElement===input?'typing':'idle';
    if(!visible){lastActor=null;return}
    if(lastActor===a&&lastPhase===phase)return;
    lastActor=a;lastPhase=phase;
    const box=phase!=='idle'&&input?.getBoundingClientRect();
    const frame=stageFrame.getBoundingClientRect();
    const x=box?.width?(box.left+box.width*.35-frame.left-frame.width/2)/Math.max(1,innerWidth)*.75:.28;
    sendStageCommand({kind:'attention',phase,x});
  }
  function typing(active){
    clearTimeout(restTimer);
    composing=active;
    if(active){
      // Let her look up during a pause, even if Enter left focus in the field.
      restTimer=setTimeout(()=>typing(false),4500);
      dismiss();
    }
    sync();
  }
  function wait(active){
    if(waiting===active)return;
    waiting=active;
    clearTimeout(waitTimer);
    if(active){
      dismiss();
      typing(false);
      // A stalled transport must not hold the pose indefinitely.
      waitTimer=setTimeout(()=>wait(false),180000);
    }else sync();
  }

  let moment,echoTimer,captionTimer,caption,echoAt=-Infinity,remarkAt=-Infinity,rollAt=-Infinity;
  function note(kind,d={}){
    const lines={
      skip:d.mine===d.hers?['两块石头都跳了'+d.mine+'下，真巧。','平局这事，咱俩得再比一次。']:
        d.mine>d.hers?['你那块跳了'+d.mine+'下。下回教教我？','我还在琢磨你甩手那一下。']:
          ['刚才那块石头，真想捞回来再扔一遍。','下回我给你挑块一样薄的。'],
      shell:d.gift?['刚给你的'+d.gift+'，别跟钥匙放一块儿。','那枚'+d.gift+'，对着光看看？']:
        ['你留的那枚'+d.kept+'，我也喜欢。','五对贝壳，我差点记混了。'],
      wave:d.safe?['那条纸船，比我想的稳。','浪头过去了，小船还在。']:
        ['下次把船头再折高一点。','我还想再折一条船。'],
      passage:[d.signal+'。我还在跟着敲。','闭上眼还是刚才回港的灯。'],
      house:['下次来我家，咱俩挑个地方坐坐。','刚才在我家，你最喜欢哪儿？'],
      look:['刚挑的这身，我想多穿两天。','这身去海边拍张照，怎么样？'],
      tail:['尾巴放出来，转身得当心点了。','这下尾巴总算能伸个懒腰了。'],
      photo:['刚才那张合照，给我也留一份。','照片里能看出风有多大吗？'],
      beachcomb:['潮水退下去，沙子里还真藏着东西。','下次赶海，我要带个小桶。'],
      sand:['不知道沙上那幅画还在不在。','刚才在沙上画的，舍不得让浪冲掉。'],
      wish:['刚才那颗流星，我差点就眨眼了。','我的愿望先保密。'],
      constellation:['一闭眼，星星还是连着的。','刚连的那片星，我好像能画出来了。'],
      lighthouse:['刚才那束灯光，照得真远。','你说，海那边也看得见咱们的灯吗？'],
      quiet:['耳边还留着刚才的浪声。','刚才那样坐一会儿，挺好。']
    }[kind];
    moment=lines?{lines,at:performance.now()}:null;
  }
  function dismiss(){
    clearTimeout(captionTimer);
    if(caption?.dataset.aside){caption.hidden=true;delete caption.dataset.aside;}
  }
  function available(){
    const a=Tide.stage(),input=document.getElementById('cin');
    const box=document.getElementById('stageActionFeedback');
    return here()&&!document.hidden&&stageReady&&a?.app.ticker.started&&box?.hidden&&stageFrame.clientWidth&&
      !document.fullscreenElement&&document.documentElement.dataset.power!=='fullscreen'&&
      !document.body.matches('.tu-open')&&!document.querySelector('dialog[open],.voice-room:not([hidden]),#tide-banner,#sip-note')&&
      !chatSeq&&!chatUploading&&!pendingSticker&&!waiting&&!composing&&!input?.value&&
      !document.activeElement?.matches('input,textarea,[contenteditable=true]')&&
      !chatPhysio?.asleep&&!a.getState().physiology?.asleep&&!a.dancing&&!a.motionBusy&&!a.expressionHold&&
      !a.contact&&!a.pet.active&&!a.pet.resetAt&&!a.speaking&&!Number.isFinite(a.voiceLevel)&&a.pointerPhase==='idle';
  }
  function show(lines){
    caption=document.getElementById('stageActionFeedback');
    caption.dataset.aside='1';
    caption.textContent=Tide.pick(lines);
    caption.hidden=false;
    captionTimer=setTimeout(dismiss,3400);
    sendStageCommand({kind:'aside'});
  }
  function route(){
    dismiss();
    clearTimeout(echoTimer);
    typing(false);
    if(!here()||!moment)return;
    const item=moment,arrival=performance.now();
    function tryEcho(){
      const now=performance.now();
      if(moment!==item||!here()||now-item.at>240000||now-arrival>25000)return;
      if(now-echoAt<120000||now-remarkAt<20000){moment=null;return}
      if(pet()||!available()){echoTimer=setTimeout(tryEcho,1200);return}
      moment=null;echoAt=now;
      show(item.lines);
    }
    echoTimer=setTimeout(tryEcho,1600+Math.random()*1100);
  }
  window.chrome?.webview?.addEventListener('message',({data})=>{
    if(typeof data!=='string'||!data.startsWith('move:')||!stageReady)return;
    const [,x,y]=data.split(':');
    if(x!=='end'&&x!=='large'){
      sendStageCommand({kind:'move',vx:Number(x),vy:Number(y)});
      return;
    }
    sendStageCommand({kind:'move',vx:0,vy:0});
    const now=performance.now();
    if(x!=='large'||now-rollAt<18000||now-remarkAt<150000||now-echoAt<20000||!available())return;
    rollAt=now;
    if(Math.random()>=.22)return;
    remarkAt=now;
    show(['慢点晃。','拎稳点。','等会儿，我站稳了再走。','刘海都甩歪了。']);
  });
  return {sync,typing,wait,note,route,dismiss};
})();
