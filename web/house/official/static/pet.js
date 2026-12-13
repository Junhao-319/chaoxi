// Local transparent clips from @luweiyabo/dsh-whale-pet. Credits in ../../whale/THIRD_PARTY_ASSETS.md.
const roomPet=(()=>{
  const reduced=matchMedia('(prefers-reduced-motion: reduce)');
  const poster=new Image();
  poster.src='../../whale/breathing.webp';
  const video=document.createElement('video');
  video.muted=true;video.playsInline=true;video.loop=true;video.preload='auto';
  const slot=document.getElementById('location-pin');
  if(slot)slot.replaceChildren(poster,video);
  let key='',forced='',until=0,started=0,locationKey='',idleAt=0,previous='';
  const scenes={
    her_room:['mirror_check','big_stretch','outfit_color_try_on','sleepy_yawn'],
    kitchen:['eating_snacks','attentive_listening'],
    living:['petting_a_cat','cheerful_wave','three_ball_juggling','playing_gomoku'],
    dad_room:['desk_tap','attentive_listening'],
    balcony:['carefree_humming','gentle_spin','maid_curtsy'],
    laundry:['carefree_humming','attentive_listening'],garden:['carefree_humming','cheerful_wave'],toilet:['morning_brushing','mirror_check']
  };
  function choose(list){
    const choices=list.filter(x=>x!==previous);
    previous=choices[Math.floor(Math.random()*choices.length)]||list[0];return previous;
  }
  function play(next){
    if(key===next)return;
    key=next;
    video.pause();video.playbackRate=1;video.hidden=true;poster.hidden=false;
    if(slot)slot.dataset.clip=key;
    if(!key||document.hidden)return;
    poster.src='../../whale/'+key+'.webp';
    if(reduced.matches)return;
    video.src='../../whale/'+key+'.webm';
    if(key==='target_point_run')video.currentTime=.78;
    video.play().catch(()=>{if(next===key){video.hidden=true;poster.hidden=false;}});
  }
  video.onplaying=()=>{if(key&&!reduced.matches){poster.hidden=true;video.hidden=false;}};
  video.onerror=()=>{poster.hidden=false;video.hidden=true;};
  function react(action){
    const hour=new Date().getHours();
    const choices={snack:['eating_snacks'],rest:['sleepy_yawn'],read:['attentive_listening'],mirror:['mirror_check'],tea:['carefree_humming'],swing:['carefree_humming'],tree:['gentle_spin','happy_hop'],lamp:['cheerful_wave'],flowers:['whale_bubbles'],pet:['ticklish_giggle','shy_surprise'],play:['happy_hop','tsundere_pout','three_ball_juggling'],water:['whale_bubbles'],feed:[hour<10?'eating_breakfast':hour<15?'eating_lunch':hour<21?'eating_dinner':'eating_snacks'],greet:['cheerful_wave','maid_curtsy']};
    if(!choices[action])return;
    forced=choose(choices[action]);until=performance.now()+5200;play(forced);
  }
  function tick(h,t,enabled=true){
    const at=performance.now();
    if(!h?.inHouse||!enabled||document.hidden){play('');return;}
    if(!started){started=at;idleAt=at+23000;}
    if(h.asleep){forced='';return play('quick_nap');}
    if(t<h.end){
      forced='';idleAt=at+14000;
      play('target_point_run');
      // The original starts and ends standing still. Loop only the running cycle.
      if(video.currentTime>=7.08&&!video.seeking)video.currentTime=.89;
      const rate=h.end-t<.27?.82:t-h.route_at<.2?.89:1.08;
      if(video.playbackRate!==rate)video.playbackRate=rate;
      return;
    }
    if(forced&&at<until)return play(forced);
    if(at-started<3600&&!forced&&!h.end)return play('arrival_wave');
    if(locationKey!==h.room){locationKey=h.room;idleAt=at+18000;}
    if(at>=idleAt){
      forced=choose(scenes[h.room]||['big_stretch','gentle_spin']);
      until=at+6000;idleAt=at+27000+Math.random()*20000;return play(forced);
    }
    play('breathing');
  }
  document.addEventListener('visibilitychange',()=>{if(document.hidden)play('');});
  reduced.addEventListener?.('change',()=>play(''));
  return {tick,react,frame:()=>!video.hidden&&video.readyState>=2?video:poster.complete&&poster.naturalWidth?poster:null};
})();
