/* Tide's read-only adapter for the official Lysmor house UI. AGPL-3.0. */
'use strict';
(() => {
  const originalFetch = window.fetch.bind(window);
  const planURL = new URL('../plan.json',location.href);
  const portrait = new URL('../../../her-temp.webp',location.href).href;
  let plan, update = {}, lamp = true;
  const rooms = [
    [/床|卧室|她的房间|宿舍|家中|家里/,'her_room','bed'],
    [/客厅|沙发|电视/,'living','sofa'],
    [/厨房|冰箱/,'kitchen','stand'],
    [/阳台/,'balcony','stand'],
    [/卫生间|洗手间|厕所/,'toilet','stand'],
    [/书桌|书房/,'dad_room','stand']
  ];
  const roomIds = {bedroom:'her_room',study:'dad_room'};
  const scale = value => Math.min(1,Math.max(0,Number(value)||0)/100);

  function snapshot() {
    const {place='',physio} = update;
    const recognized = rooms.find(([pattern])=>pattern.test(place));
    const room = recognized?.[1] || '';
    const spots = plan?.spots[room];
    const roomPlan = plan?.rooms.find(item=>item.id===room);
    const pos = spots?.[recognized?.[2]] || (spots && Object.values(spots)[0]) || roomPlan?.labelPos;
    const now = Date.now()/1000;
    const needs = physio?.needs || {};
    const mood = physio?.affect?.labels || [];
    return {
      now, window:'evening',
      her:{name:'小鱼丸',avatar:portrait,room,room_name:place||'位置未同步',
        activity:place && pos ? physio?.physiology?.asleep ? '休息中' : '在家' : '',
        pos:pos || [6.3,4.4],route:[pos || [6.3,4.4]],route_at:now,speed:0,
        asleep:!!physio?.physiology?.asleep,inHouse:!!pos},
      mood:{emotion:mood[0]||'平静',valence:Number(physio?.affect?.valence)||0,
        energy:scale(physio?.energy),hunger:scale(needs.hunger),thirst:scale(needs.thirst),
        anger:scale(needs.anger),bladder:scale(needs.urine),bowel:scale(needs.bowel),cramps:scale(needs.cramps)},
      env:{lamp,tv:false,video:false,unanswered:0,silence_min:0,dad_talking:false},
      events:[]
    };
  }

  window.fetch = async (input,init) => {
    if(input==='/plan.json') {
      const response=await originalFetch(planURL,init);
      if(!response.ok)return response;
      plan=await response.json();
      // This published layout describes room rectangles with two corners.
      // Both renderers expect a corner followed by width and depth.
      for(const room of plan.rooms){
        const [x,y,right,bottom]=room.rect;
        room.rect=[x,y,right-x,bottom-y];
        room.id=roomIds[room.id]||room.id;
      }
      // The hall is an open zone within the living room. Put the entry
      // along its exterior edge and the balcony door inside the shared wall.
      plan.doors = plan.doors.filter(door=>door.room!=='living').map(door=>{
        const room=roomIds[door.room]||door.room;
        if(room==='hall')return {...door,room,x:4.05,y:0,dir:'h'};
        if(room==='balcony')return {...door,room,y:0.72,sliding:true};
        return {...door,room};
      });
      for(const item of plan.furniture){
        if(item.t==='wash')item.t='vanity';
        // Keep the desk within its bedroom instead of intersecting the partition.
        if(item.t==='desk'&&item.r[0]+item.r[2]>5)item.r[0]=5-item.r[2]-0.16;
      }
      document.documentElement.dataset.roomCount=String(plan.rooms.length);
      return Response.json(plan);
    }
    if(input==='/api/house')return Response.json(snapshot());
    if(input==='/art/index.json')return Response.json([]);
    if(typeof input==='string'&&input.startsWith('/api/house/')){
      if(input==='/api/house/action'){
        const {type}=JSON.parse(init?.body||'{}');
        if(type==='lamp_on'||type==='lamp_off'){
          lamp=type==='lamp_on';
          return Response.json({ok:true});
        }
      }
      return Response.json({ok:false,error:'当前为只读房间'}, {status:405});
    }
    return originalFetch(input,init);
  };
  window.addEventListener('message',event=>{
    if(event.source===parent&&event.origin===location.origin&&event.data?.type==='chaoxi-house-place'){
      update={place:typeof event.data.place==='string'?event.data.place:'',physio:event.data.physio};
    }
  });
  if(parent!==window)parent.postMessage({type:'chaoxi-house-ready'},location.origin);
})();
