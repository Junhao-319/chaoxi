// The same model keeps its gaze and posture while the parent changes rooms.
export function presence(avatar,state,free,boost,reduced){
  const now=()=>performance.now();
  const recent=[];
  let next=Infinity,waiting=false,seen=false,gone=0,returnAt=0,quiet=false;
  let mood;
  try{mood=JSON.parse(localStorage.getItem('tide:afterglow'));}catch{}
  const wake=()=>{
    if(seen && now()-gone<45000)return;
    seen=true;returnAt=now()+720;
    next=now()+9000+Math.random()*9000;
  };
  function clear(){
    avatar.habit=null;avatar.idleLook=null;
    next=now()+15000+Math.random()*16000;returnAt=0;
  }
  function attend(phase,x){
    clear();waiting=phase==='thinking'||phase==='typing';
    avatar.attendChat(phase,x);
    if(phase==='away'){gone=now();waiting=false;avatar.releaseStagePointer?.();}
    if(phase==='back')wake();
  }
  function remember(cue){
    const tone=['喜欢','开心','调皮','微笑','害羞','心动'].includes(cue)?1:
      ['难过','生气','流泪','尴尬'].includes(cue)?-1:0;
    const old=mood?.at && Date.now()-mood.at<6*3600000 ? mood.level : 0;
    mood={at:Date.now(),level:Math.max(-1,Math.min(1,old*.42+tone*.65))};
    try{localStorage.setItem('tide:afterglow',JSON.stringify(mood));}catch{}
  }
  function start(kind){
    const shore=document.body.classList.contains('shore'),dir=shore?-1:1;
    const [x,y,duration]={
      aside:[.075*dir,-.045,1850],welcome:[.16*dir,.04,2400],drowsy:[0,-.42,5200],hair:[-.39,-.12,3900],
      drift:[-.58*dir,.22,6300],listen:[.4*dir,-.19,3200],stretch:[.18,.4,4500],
      breeze:[-.62,.07,5700],nod:[.09,-.14,1600],wave:[.12,.12,2200]
    }[kind];
    recent.push(kind);
    if(recent.length>2)recent.shift();
    avatar.habit={kind,start:now(),duration};
    avatar.idleLook={x,y,until:now()+duration-350};
    if(!quiet)boost();
    next=now()+duration+(quiet?23000:10500)+Math.random()*17500;
  }
  function tick(){
    const t=now();
    if(!avatar.ready || !avatar.app.ticker.started || document.hidden)return;
    if(!seen)wake();
    if(avatar.habit && t>avatar.habit.start+avatar.habit.duration)avatar.habit=null;
    const noticing=avatar.pointerPhase==='hover'&&avatar.habit?.kind==='notice';
    if(reduced.matches||state.physiology.asleep||!free()||(!noticing&&avatar.pointerPhase!=='idle')||
       avatar.contact||avatar.pet?.active||avatar.pet?.resetAt||avatar.motionBusy||avatar.dancing||
       avatar.speaking||Number.isFinite(avatar.voiceLevel)||avatar.expressionHold?.until>t){
      if(avatar.habit)clear();
      return;
    }
    if(waiting||noticing)return;
    if((t<next&&(!returnAt||t<returnAt))||avatar.habit)return;
    const hour=new Date().getHours();
    const {light,air}=document.documentElement.dataset;
    const period=light||(hour<6||hour>=21?'night':hour<10?'dawn':hour<17?'day':'sunset');
    const shore=document.body.classList.contains('shore');
    const age=Date.now()-(mood?.at||0);
    const memory=age>=0&&age<36*3600000?mood.level*Math.exp(-age/28800000):0;
    // Weather biases the next choice. A recent conversation and tiredness
    // still carry across rooms and changes to the lighting controls.
    const level=memory+(state.valence||0)*.55+
      ({dawn:.08,day:.16,sunset:0,night:-.12}[period]||0)+
      ({rain:-.17,snow:.04,cloud:-.07,clear:.09}[air]||0);
    const tired=state.energy<31||period==='night'&&(hour>=23||hour<6);
    const returning=!!returnAt;
    returnAt=0;
    const weather={rain:['listen','drift'],snow:['drift','hair'],cloud:['stretch','drift'],clear:['breeze','nod']}[air]||[];
    const pool=quiet?['breeze','drift','listen','nod']:
      tired?['drowsy','stretch','drift','listen','drowsy',...weather]:
      [
        ...({dawn:['stretch','welcome'],day:['hair','nod'],sunset:['drift','breeze'],night:['listen','drowsy']}[period]||[]),
        ...weather,
        ...(level<-.16?['drift','listen','drowsy']:level>.2?['wave','hair','nod']:['listen','nod']),
        ...(returning?['welcome','welcome']:shore?['breeze']:['hair'])
      ];
    const choices=pool.filter(k=>!recent.includes(k));
    start(choices[Math.floor(Math.random()*choices.length)]);
  }
  setInterval(tick,400);
  for(const name of ['pointerdown','pointerenter'])document.getElementById('stage').addEventListener(name,clear,{passive:true});
  return {attend,remember,clear,start,setQuiet(v){quiet=!!v;clear();}};
}

// Add a short, softly eased movement before the model's springs and hair physics.
export function posture(h,p,t,weight){
  const f=(t-h.start)/h.duration;
  if(f<0||f>=1)return;
  const a=Math.sin(Math.PI*f)**2*weight;
  const s=Math.sin(2*Math.PI*f),b=Math.sin(Math.PI*Math.min(1,f*1.7))**2*weight;
  switch(h.kind){
    case 'aside':
      p.ParamAngleZ+=2.2*a;p.ParamAngleY-=2.5*b;
      p.EyeSmile=.38*a;p.ParamMouthForm=.24*a;break;
    case 'notice':
      p.ParamAngleZ+=7*a;p.ParamAngleY+=3*b;p.ParamBodyAngleZ+=2*a;
      p.EyeSmile=.52*a;p.ParamMouthForm=.32*a;break;
    case 'hair':
      p.ParamAngleZ+=11*a;p.ParamAngleY-=4*a;p.ParamBodyAngleZ+=4*a;
      p.Movement2=a;p.Param59=.48*a;p.Param60=.9*a;p.Param62=.07*a;p.Param61=.18*s*a;
      p.ShoulderY=.22*a;p.FrontHairZ=.22*s*a;
      break;
    case 'wave':
      p.Movement2=a;p.Param59=.45*a;p.Param60=.8*a;p.Param61=.32*a*Math.sin(15*f);
      p.ParamAngleZ-=6*a;p.EyeSmile=.68*a;p.ParamMouthForm=.34*a;break;
    case 'welcome':
    case 'nod':
      p.ParamAngleY+=3*a-8*b;p.ParamAngleZ+=5*a;p.ParamBodyAngleY+=4*b;
      p.EyeSmile=.55*a;p.ParamMouthForm=.28*a;break;
    case 'drowsy':
      p.ParamEyeLOpen*=1-.78*a;p.ParamEyeROpen*=1-.78*a;p.ParamAngleY-=9*a;
      p.ParamAngleZ+=7*a;p.ParamMouthOpenY=.28*b;break;
    case 'stretch':
      p.ParamAngleY+=13*a;p.ParamBodyAngleZ+=5*s*a;p.ShoulderY=.52*a;
      p.ParamEyeLOpen*=1-a;p.ParamEyeROpen*=1-a;break;
    default:
      p.ParamAngleZ+=(h.kind==='listen'?9:-6)*a;p.ParamBodyAngleX-=6*a;
      p.ParamBodyAngleZ+=3*s*a;
  }
}
