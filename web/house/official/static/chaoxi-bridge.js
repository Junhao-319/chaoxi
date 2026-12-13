/* Tide's local interaction adapter for the official Lysmor house UI. AGPL-3.0. */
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
    [/生活阳台|洗衣|晾衣/,'laundry','stand'],
    [/阳台/,'balcony','stand'],
    [/卫生间|洗手间|厕所/,'toilet','stand'],
    [/书桌|书房/,'dad_room','stand']
  ];
  const expansion=1.12;
  const roomIds = {bedroom:'her_room',study:'dad_room'};
  const scale = value => Math.min(1,Math.max(0,Number(value)||0)/100);

  const shared=window.frameElement?(window.frameElement.tideRoom??={}):{};
  let walk, reaction, previous='';
  if(typeof shared.lamp==='boolean')lamp=shared.lamp;
  const actions={
    feed:['吃点东西','我先尝一口…好吃！','这口给你，剩下的我就不客气啦。','啊——嗯？你怎么自己吃了！','我只吃一口哦。大一点的那种。'],
    pet:['眯起眼睛','再往左一点点…嗯，就那儿。','头发都被你揉乱啦，等下你给我梳。','嗯…没说让你停呀。','再摸要收摸头费了。先欠着。'],
    water:['喝了一小口水','刚好有点渴，给你也留了半杯。','你也喝一口，别光顾着我。','咕嘟…嗯，刚好。'],
    play:['和你猜拳','我出石头！你刚才是不是偷偷换手了','剪刀～这次不许耍赖哦。','布！嘿嘿，赢了的话可以点歌嘛']
  };
  function move(x,z){
    const h=snapshot().her;
    if(h.asleep||!h.inHouse)return {ok:false,msg:h.asleep?'她睡着了，先让她休息吧':'她现在不在家'};
    const target=(z<0&&z>-6*expansion&&x>-4*expansion&&x<19*expansion?{id:"garden",name:"花园"}:null)||plan.rooms.find(r=>{const [a,b,w,d]=r.rect;return x>a&&z>b&&x<a+w&&z<b+d;});
    if(!target)return {ok:false,msg:'点一下房间里的地面吧'};
    const now=Date.now()/1000;
    const from=roomPosition(h.route,h.route_at,h.speed,now);
    const path=roomRoute(plan,from,[x,z]);
    if(!path)return {ok:false,msg:'这边走不过去，点一下旁边的空地吧'};
    [x,z]=path[path.length-1];
    const duration=path.slice(1).reduce((n,v,i)=>n+Math.hypot(v[0]-path[i][0],v[1]-path[i][1]),0)/1.65;
    walk={route:path,route_at:now,speed:1.65,pos:[x,z],room:target.id,room_name:target.name,end:now+duration};
    shared.walk=walk;
    shared.place=update.place;
    reaction=null;
    return {ok:true,house:snapshot()};
  }
  function snapshot() {
    const {place='',physio} = update;
    const recognized = rooms.find(([pattern])=>pattern.test(place));
    const room = recognized?.[1] || '';
    const spots = plan?.spots[room];
    const roomPlan = plan?.rooms.find(item=>item.id===room);
    const standing={her_room:[2.89,6.28],living:[6.08,2.2],kitchen:[10.5,5.4],dad_room:[7.54,6.15],toilet:[1.6,2.14],balcony:[10.5,1.44],laundry:[10.43,3.03]};
    const pos = standing[room]?.map(n=>n*1.25*expansion) || spots?.[recognized?.[2]] || (spots && Object.values(spots)[0]) || roomPlan?.labelPos;
    const now = Date.now()/1000;
    const needs = physio?.needs || {};
    const mood = physio?.affect?.labels || [];
    const result={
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
    if(!pos||result.her.asleep){walk=null;reaction=null;}
    if(walk)Object.assign(result.her,walk,{activity:now<walk.end?'走向'+walk.room_name:'在'+walk.room_name+'等你'});
    if(reaction&&reaction.until>now)result.her.activity=reaction.activity;
    return result;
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
        if(room==='kitchen')return {...door,room,x:9,y:4.6,dir:'v'};
        if(room==='hall')return {...door,room,x:4.05,y:0,dir:'h'};
        if(room==='balcony')return {...door,room,y:0.72,sliding:true};
        return {...door,room};
      });
      // Fill the unused bay between the balcony and kitchen. Both entrances
      // share an unobstructed aisle between the machines and drying rack.
      plan.rooms.push({id:'laundry',name:'生活阳台',rect:[9,2,3,2],floor:'tile',labelPos:[10.5,3]});
      plan.spots.laundry={stand:[10.45,3.1]};
      plan.windows=plan.windows.filter(w=>w.a[1]!==2||w.a[0]!==11);
      plan.windows.push({a:[12,2.24],b:[12,3.76],kind:'big'});
      for(const y of [2,4])plan.doors.push({room:'laundry',dir:'h',x:10.03,y,w:.92,no_leaf:true});
    for(const [t,r] of [
      ['rug',[4.3,1.35,3.7,2.2]],['rug',[1.2,6.75,2.45,.94]],['rug',[6.2,5.25,2,1.8]],
      ['plant',[4.77,3.13,.46,.46]],['plant',[.25,7.1,.45,.45]],['plant',[8.15,6.89,.5,.5]],
      ['plant',[10.8,1.3,.5,.5]],['plant',[9.22,.16,.32,.32]],
      ['table',[5.45,4.65,1.48,.76]],['chair',[5.93,5.6,.55,.55]],
      ['counter',[9.25,5.85,.65,1.65]],['sink',[9.25,5.9,.68,.8]],
      ['cabinet',[.24,4.22,.95,.52]],['coffee',[9.6,.5,.75,.53]],['chair',[10.4,.4,.46,.5]],
      ['tub',[.3,2.65,1.8,.89]],['lamp',[8.42,.23,.28,.28]]
    ])plan.furniture.push({t,r});
      for(const item of plan.furniture){
        if(item.t==='sofa')Object.assign(item,{r:[6.65,.62,1,2.4],face:'left',rot:-Math.PI/2});
        if(item.t==='tv')item.r=[3.17,1.15,.48,1.34];
        if(item.t==='table'&&item.r[1]===2.4)Object.assign(item,{t:'coffee',r:[4.75,1.23,.82,1.2]});
        if(item.t==='chair')item.rot=item.r[0]>9?-Math.PI/2:Math.PI;
        if(item.t==='fridge'||item.t==='stove'||item.t==='shelf')item.rot=Math.PI;
        if(item.t==='wash')item.t='vanity';
        // Keep the desk within its bedroom instead of intersecting the partition.
        if(item.t==='desk'&&item.r[0]+item.r[2]>5)item.r[0]=5-item.r[2]-0.16;
      }
      // Enlarge the architecture, not the occupants or furnishings.
      const k=1.25;
      plan.size=plan.size.map(v=>v*k);plan.slab=plan.slab.map(v=>v*k);
      for(const room of plan.rooms){
        room.rect=room.rect.map(v=>v*k);
        if(room.labelPos)room.labelPos=room.labelPos.map(v=>v*k);
      }
      for(const d of plan.doors){d.x*=k;d.y*=k;d.w*=k;d.no_leaf=true;}
      for(const w of plan.windows){w.a=w.a.map(v=>v*k);w.b=w.b.map(v=>v*k);}
      for(const z of plan.zones||[]){z.x*=k;z.y*=k;}
      for(const spots of Object.values(plan.spots))for(const key of Object.keys(spots))spots[key]=spots[key].map(v=>v*k);
      for(const item of plan.furniture){
        if(!Array.isArray(item.r))continue;
        const [x,z,w,d]=item.r;
        item.r=item.t==='rug'?item.r.map(v=>v*k):[(x+w/2)*k-w/2,(z+d/2)*k-d/2,w,d];
        if(item.t==='plant'){
          // The actual crown, including maximum sway, fits inside this footprint.
          const [cx,cz,diameter]=x===11.2?[14.51,.54,.65]:x===4.77?[5.47,3.83,.74]:
            x===.25?[.78,9.39,.69]:x===8.15?[10.54,9.08,.72]:x===10.8?[13.73,2.02,.64]:[11.77,.726,.57];
          item.r=[cx-diameter/2,cz-diameter/2,diameter,diameter];
        }
        if(item.t==='vanity')item.r=[2.16,.12,.9,.56];
        if(item.t==='toilet')item.r=[.72,.12,.70,.8];
        if(item.t==='bed')item.r=[.62,6.24,2.28,2.18];
        if(item.t==='desk')item.r=[4.37,6.16,1.62,.79];
        if(item.t==='chair'&&x===4)item.r=[4.91,7.14,.54,.54];
        if(item.t==='cabinet')item.r=[.28,5.13,1.14,.56];
        if(item.t==='sofa')item.r=[8.52,.82,1.12,2.88];
        if(item.t==='tv')item.r=[3.99,1.59,.5,1.34];
        if(item.t==='coffee'&&x<8)item.r=[6.18,1.55,1,1.46];
        if(item.t==='shelf')item.r=[7.87,9.32,2.15,.54];
        if(item.t==='table')item.r=[6.69,5.48,1.81,.86];
        if(item.t==='chair'&&x===5.93)item.r=[7.32,6.55,.55,.55];
        if(item.t==='fridge')item.r=[14.04,9.05,.8,.8];
        if(item.t==='stove')item.r=[13.03,9.18,.95,.68];
        if(item.t==='counter')item.r=[11.41,7.35,.73,2.33];
        if(item.t==='sink')item.r=[11.43,7.7,.68,.8];
      }
      plan.obstacles=[{r:[2.92,6.38,.42,.42]},{r:[-2,-3.75,3.2,1.08]},{r:[11.26,-4,3.08,1.3]},{r:[2,-3.9,.8,.8]},{r:[6.65,-3.6,.4,.4]},{r:[8.95,-3.6,.4,.4]}];
      plan.expansion=expansion;
      const stretch=a=>a.map(v=>Math.round(v*expansion*1e6)/1e6);
      plan.size=stretch(plan.size);plan.slab=stretch(plan.slab);
      for(const r of plan.rooms){
        r.rect=stretch(r.rect);if(r.labelPos)r.labelPos=stretch(r.labelPos);
      }
      plan.rooms.find(r=>r.id==='her_room').labelPos=[1.35,7.2];
      for(const obj of [...plan.furniture,...plan.obstacles])if(Array.isArray(obj.r))obj.r=stretch(obj.r);
      for(const w of plan.windows){w.a=stretch(w.a);w.b=stretch(w.b);}
      for(const d of plan.doors)[d.x,d.y,d.w]=stretch([d.x,d.y,d.w]);
      for(const z of plan.zones||[])[z.x,z.y]=stretch([z.x,z.y]);
      for(const spots of Object.values(plan.spots))for(const k of Object.keys(spots))spots[k]=stretch(spots[k]);
      // Reserve the clearance for an open fridge door, even while closed.
      plan.obstacles.push({r:[15.68,9.33,.99,.88]},{r:[0,1.73,.38,1.24]});
      const [u,v]=plan.rooms.find(r=>r.id==='laundry').rect;
      for(const [t,x,z,w,d] of [['washer',.13,.35,.77,.76],['linen',.13,1.17,.77,1.27],['flowers',3.59,.48,.46,1.82],['dryer',2.93,.47,.53,1.83]]){
        plan.furniture.push({t,r:[u+x,v+z,w,d]});
      }
      document.documentElement.dataset.roomCount=String(plan.rooms.length);
      return Response.json(plan);
    }
    if(input==='/api/house')return Response.json(snapshot());
    if(input==='/art/index.json')return Response.json([]);
    if(typeof input==='string'&&input.startsWith('/api/house/')){
      if(input==='/api/house/move'){
        const {x,z}=JSON.parse(init?.body||'{}');
        return Response.json(move(x,z));
      }
      if(input==='/api/house/action'){
        const {type}=JSON.parse(init?.body||'{}');
        if(Object.hasOwn(actions,type)){
          const h=snapshot().her;
          if(h.asleep||!h.inHouse)return Response.json({ok:false,msg:h.asleep?'她已经睡着啦':'等她回家再一起玩吧'});
          const [activity,...lines]=actions[type],choices=lines.filter(line=>line!==previous);
          previous=choices[Math.floor(Math.random()*choices.length)];
          reaction={activity,until:Date.now()/1000+5};
          return Response.json({ok:true,msg:previous,house:snapshot()});
        }
        if(type==='lamp_on'||type==='lamp_off'){
          shared.lamp=lamp=type==='lamp_on';
          return Response.json({ok:true,house:snapshot()});
        }
      }
      return Response.json({ok:false,error:'当前为只读房间'}, {status:405});
    }
    return originalFetch(input,init);
  };
  window.addEventListener('message',event=>{
    if(event.source===parent&&event.origin===location.origin&&event.data?.type==='chaoxi-house-place'){
      if(update.place!==event.data.place){
        walk=shared.place===event.data.place?shared.walk:null;reaction=null;
        if(event.data.place&&shared.place!==event.data.place)shared.walk=null;
      }
      if(event.data.physio?.physiology?.asleep)shared.walk=null;
      update={place:typeof event.data.place==='string'?event.data.place:'',physio:event.data.physio};
    }
  });
  if(parent!==window)parent.postMessage({type:'chaoxi-house-ready'},location.origin);
})();
