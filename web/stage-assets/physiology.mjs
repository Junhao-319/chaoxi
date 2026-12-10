// Equations adapted from the supplied 生命状态·完整实施指南 v2.
// Internal neurohumoral quantities are normalized to [0,1]; UI needs use [0,100].
const unit=x=>Math.max(0,Math.min(1,Number(x)||0));
const follow=(x,t,h,tau)=>unit(x+(t-x)*(1-Math.pow(.5,h/tau)));
export function defaults(){return {dopamine:.5,oxytocin:.45,cortisol:.2,serotonin:.65,noradrenaline:.45,crh:.15,acth:.15,adrenaline:.05,acetylcholine:.45,endorphin:.45,vasopressin:.3,melatonin:0,ghrelin:.3,leptin:.55,glucose:.65,insulin:.12,glucagon:.1,osmolality:.35,blood_volume:.85,angiotensin:.1,fluid_queue:0,adenosine:.2,core_temp:36.55,fever:0,cytokines:0,pain:0,anger:0,resentment:0,soothe:0,fear:0,worry:0,dread:0,positive_heat:0,negative_heat:0,lastMeal:0,lastDrink:0,asleep:false,sleepKind:'',wakeAt:0,groggyUntil:0,napDay:-1};}
export function ensure(s){const d=defaults();s.physiology??={};for(const k in d)if(s.physiology[k]===undefined)s.physiology[k]=d[k];return s.physiology;}
const when=s=>(s.day-1)*1440+s.minutes;
export function ovulationDay(s){return Math.max(s.cycle.bleedDays+2,s.cycle.length-14)}
export function cycleProfile(s){
 const preg=s.pregnancy;
 if(preg?.status==='pregnant'){
  const w=unit((preg.week||0)/40);
  return {phase:'怀孕',estrogen:unit(.55+.35*w),progesterone:unit(.62+.3*w),cramps:w>.7?.15:0,pregnant:true};
 }
 const d=s.cycle.day,b=s.cycle.bleedDays,len=s.cycle.length;
 if(d<=b)return {phase:'经期',estrogen:.18,progesterone:.1,cramps:.75-(d-1)/Math.max(1,b-1)*.6};
 const ov=ovulationDay(s);
 if(d<ov-1)return {phase:'卵泡期',estrogen:.25+.5*unit((d-b)/(ov-b-1)),progesterone:.1,cramps:0};
 if(d<=ov+1)return {phase:'排卵期',estrogen:.86,progesterone:.26,cramps:0};
 if(d<=len-5)return {phase:'黄体期',estrogen:.62,progesterone:.25+.45*unit((d-ov-1)/Math.max(1,len-ov-6)),cramps:0};
 return {phase:'经前期',estrogen:.38,progesterone:.55,cramps:.05};
}
/** 易孕窗口：排卵日前 2 天到后 1 天。数值为模拟参数，不是医学结论。 */
export function fertility(s){
 if(s.pregnancy?.status==='pregnant')return {window:false,score:0,note:'已怀孕，周期暂停',ovulation:ovulationDay(s)};
 const ov=ovulationDay(s),d=s.cycle.day,delta=d-ov;
 if(delta<-2||delta>1)return {window:false,score:0,note:delta<-2?'尚未进入易孕期':'易孕窗口已过',ovulation:ov};
 const score=delta===0?.95:delta===-1||delta===1?.78:.55;
 return {window:true,score,note:delta===0?'排卵日 · 易孕高峰':`易孕窗口 D${d}`,ovulation:ov};
}
export function pregnancyDefaults(){return {status:'none',week:0,day:0,hcg:0,implanted:false,conceivedOn:0}}
export function ensurePregnancy(s){
 s.pregnancy??={};const d=pregnancyDefaults();
 for(const k in d)if(s.pregnancy[k]===undefined)s.pregnancy[k]=d[k];
 return s.pregnancy;
}
/** 孕肚鼓起程度 0..1，随孕周曲线加重（早孕几乎平，中晚期明显）。 */
export function bellyAmount(s){
 const p=ensurePregnancy(s);
 if(p.status!=='pregnant')return 0;
 const w=Math.max(0,Math.min(40,Number(p.week)||0));
 if(w<6)return w/6*.08;
 if(w<12)return .08+(w-6)/6*.14;
 if(w<20)return .22+(w-12)/8*.28;
 if(w<28)return .5+(w-20)/8*.28;
 return Math.min(1,.78+(w-28)/12*.22);
}
export function cavityDefaults(){
 return {storage:51.9,desire:62,heat:0,absorbRate:4,desireDecay:true,lastReliefAt:0,lastIntimateAt:0,coreLinked:false,events:[]};
}
export function ensureCavity(s){
 s.cavity??={};const d=cavityDefaults();
 for(const k in d)if(s.cavity[k]===undefined)s.cavity[k]=d[k];
 if(!Array.isArray(s.cavity.events))s.cavity.events=[];
 s.cavity.coreLinked=s.pregnancy?.status==='pregnant';
 return s.cavity;
}
export function cavityZone(storage){
 const p=Math.max(0,Math.min(100,(Number(storage)||0)/2));
 if(p<25)return {id:1,label:'升温区',pct:p};
 if(p<55)return {id:2,label:'稳定区',pct:p};
 if(p<85)return {id:3,label:'溢出区',pct:p};
 return {id:4,label:'临界区',pct:p};
}
export function pregnancyNote(s){
 const p=ensurePregnancy(s),f=fertility(s);
 if(p.status==='pregnant'){
  const tri=p.week<13?'孕早期':p.week<28?'孕中期':'孕晚期';
  return `${tri} · 第 ${p.week} 周 · hCG ${Math.round(p.hcg*100)}`;
 }
 if(f.window)return `易孕中 · 受孕机会约 ${Math.round(f.score*100)}%`;
 return f.note;
}
export function thirstyNote(value){const x=value/100;return x>.82?'很渴':x>.62?'渴了':x>.45?'嗓子有点干':x>.30?'嘴唇有点干':x<.08?'不渴':x<.25?'还行':'一般';}
export function event(s,type){
 const f=ensure(s),now=when(s);
 if(type==='drink'){s.needs.thirst=Math.max(0,s.needs.thirst-55);f.osmolality=unit(f.osmolality-.3);f.blood_volume=unit(f.blood_volume+.18);f.angiotensin=unit(f.angiotensin-.25);f.fluid_queue=unit(f.fluid_queue+.55);f.dopamine=unit(f.dopamine+.06);f.endorphin=unit(f.endorphin+.05);f.lastDrink=now;}
 if(type==='eat'){const hungry=s.needs.hunger/100;f.glucose=unit(f.glucose+.16+.1*hungry);f.insulin=unit(f.insulin+.2);f.leptin=unit(f.leptin+.22);f.ghrelin=unit(f.ghrelin-.22);f.lastMeal=now;f.endorphin=unit(f.endorphin+.06);}
 if(type==='pat'){f.dopamine=unit(f.dopamine+.08);f.oxytocin=unit(f.oxytocin+.1);f.positive_heat=unit(f.positive_heat+.1);}
 if(type==='calm'){f.soothe=unit(f.soothe+.45);f.anger=unit(f.anger-.4-.25*f.soothe);f.resentment=unit(f.resentment-.3-.25*f.soothe);f.oxytocin=unit(f.oxytocin+.1);f.cortisol=unit(f.cortisol-.06);}
 if(type==='rest')f.adenosine=unit(f.adenosine-.08);
 if(type==='sleep'){f.asleep=true;f.sleepKind='manual';f.wakeAt=now+120;}
 if(type==='wake'){f.asleep=false;f.sleepKind='';f.groggyUntil=now+10;f.wakeAt=0;}
 if(type==='conceive'){
  const p=ensurePregnancy(s),fert=fertility(s);
  if(p.status==='pregnant')return;
  if(!fert.window){p.status='none';return;}
  // Deterministic soft roll from day+minutes so skip-time stays stable.
  const roll=((Math.sin(now*12.9898)*43758.5453)%1+1)%1;
  if(roll<fert.score*.92){
   p.status='pregnant';p.week=0;p.day=0;p.hcg=.35;p.implanted=true;p.conceivedOn=now;
   f.oxytocin=unit(f.oxytocin+.08);f.dopamine=unit(f.dopamine+.05);
  }
 }
 if(type==='clear-pregnancy'){
  const p=ensurePregnancy(s);
  p.status='none';p.week=0;p.day=0;p.hcg=0;p.implanted=false;p.conceivedOn=0;
 }
}
export function drift(s,hours,sleeping=false){
 const f=ensure(s),n=s.needs,h=hours,now=when(s),hour=s.minutes/60,p=ensurePregnancy(s);
 if(p.status==='pregnant'){
  p.day=Math.min(280,(p.day||0)+h/24);
  p.week=Math.floor(p.day/7);
  p.hcg=unit(p.week<10?.35+p.week*.06:Math.max(.2,1.1-p.week*.02));
  n.fatigue=Math.min(100,n.fatigue+h*(p.week<12?2.2:p.week<28?1.2:1.8));
  if(p.week>=6)n.hunger=Math.min(100,n.hunger+h*.8);
  f.oxytocin=follow(f.oxytocin,unit(.5+.2*unit(p.week/40)),h,2);
 }
 const cav=ensureCavity(s);
 cav.coreLinked=p.status==='pregnant';
 // 自然吸收储存；欲望缓慢回落（可关）
 const absorb=Math.max(0,Number(cav.absorbRate)||0)*h;
 if(absorb>0&&cav.storage>0)cav.storage=Math.max(0,cav.storage-absorb);
 if(cav.desireDecay!==false)cav.desire=Math.max(0,cav.desire-h*1.2);
 cav.heat=Math.max(0,(Number(cav.heat)||0)-h*9);
 const night=hour>=23||hour<6?1:hour>=21?.5:hour<7?.6:0;
 const naBase=hour<6?.22:hour<9?.45:hour<12?.72:hour<14?.55:hour<18?.7:hour<22?.6:.35;
 for(const [k,base] of Object.entries({dopamine:.5-.16*night,oxytocin:.45+.04*night,serotonin:.65-.12*night,noradrenaline:naBase-.1*night}))f[k]=follow(f[k],base,h,night>=.6?.45:.75);
 const load=unit(.55*f.cortisol+.25*unit((.42-f.glucose)/.42)+.2*unit((n.hunger/100-.5)/.5)+.15*n.tension/100);
 const feedback=1-.7*unit((f.cortisol-.55)/.45);f.crh=follow(f.crh,unit(load*feedback),h,.15);f.acth=follow(f.acth,f.crh,h,.45);
 const buffer=1-.35*unit((f.oxytocin-.4)/.6);f.cortisol=follow(f.cortisol,unit(.15+.8*f.acth)*buffer,h,1.2);
 f.adrenaline=follow(f.adrenaline,unit(.05+.85*load),h,.06);
 f.acetylcholine=follow(f.acetylcholine,unit(.22+.35*(1-f.adrenaline)+.22*f.leptin+.18*night),h,.55);
 const want=unit(.7*f.dopamine+.3*f.oxytocin-.25*f.cortisol);f.endorphin=follow(f.endorphin,unit(.2+.65*want),h,.8);
 const cling=unit(.2+.75*(f.oxytocin-.3)+.15*(f.endorphin-.4));
 f.vasopressin=follow(f.vasopressin,unit(.16+.58*cling+.35*f.cortisol+.25*Math.max(0,f.osmolality-.4)),h,1.5);
 f.melatonin=follow(f.melatonin,(hour>=21||hour<7)?night:0,h,.7);
 f.ghrelin=follow(f.ghrelin,n.hunger/100,h,.7);f.leptin=follow(f.leptin,s.digest.stomach/100,h,1.2);
 const activity=1+.25*Math.max(0,f.noradrenaline-.5)+.15*Math.max(0,f.adrenaline-.25),loss=.07*h*(night===1?.3:1)*activity;
 f.osmolality=unit(f.osmolality+loss*.55);f.blood_volume=unit(f.blood_volume-loss*.4);
 f.angiotensin=follow(f.angiotensin,unit(.1+.85*Math.max(0,(.85-f.blood_volume)/.45)),h,.7);
 n.thirst=Math.min(100,n.thirst+100*(loss*.6+.05*Math.max(0,f.angiotensin-.35)*h));
 const flow=f.fluid_queue*(1-Math.pow(.5,h/.85));f.fluid_queue=unit(f.fluid_queue-flow);n.urine=Math.min(100,n.urine+flow*52);
 f.insulin=follow(f.insulin,unit(.08+.95*Math.max(0,(f.glucose-.62)/.3)),h,.35);
 f.glucagon=follow(f.glucagon,unit(.08+.95*Math.max(0,(.6-f.glucose)/.3)),h,.55);
 f.glucose=unit(f.glucose+(.01+.03*Math.max(0,n.hunger/100-.6)+.1*f.glucagon-.28*f.insulin)*h);
 const asleep=sleeping||f.asleep;f.adenosine=unit(f.adenosine+(asleep?-(f.sleepKind==='nap'?.35:.22):night===1?.02:.042)*h);
 f.cytokines=unit(n.illness/100);f.fever=follow(f.fever,unit(f.cytokines*.85),h,1);f.core_temp=36.55-.3*night+1.6*f.fever;
 f.pain=unit(n.pain/100);f.anger=unit(n.anger/100);f.resentment=unit(n.resentment/100);f.fear=unit(n.fear/100);f.worry=unit(n.worry/100);f.dread=unit(n.dread/100);
 for(const [k,tau] of [['pain',.5],['anger',.5],['resentment',48],['fear',.0833],['worry',.8],['dread',8]]){f[k]*=Math.pow(.5,h/tau);n[k]=f[k]*100;}
 f.soothe*=Math.pow(.5,h/2);f.positive_heat*=Math.pow(.5,h/1.5);f.negative_heat*=Math.pow(.5,h/3);
 if(f.asleep&&now>=f.wakeAt){f.asleep=false;f.groggyUntil=now+(f.sleepKind==='nap'?5:15);f.sleepKind='';}
 if(!f.asleep&&!sleeping&&(hour>=23||hour<7)&&f.adenosine>.5){f.asleep=true;f.sleepKind='night';f.wakeAt=(Math.floor(now/1440)+(hour>=23?1:0))*1440+450;}
 // One deterministic nap opportunity per simulated day, no tick-rate-dependent randomness.
 if(!f.asleep&&!sleeping&&hour>=12.5&&hour<15&&f.adenosine>.22&&f.napDay!==s.day){f.asleep=true;f.sleepKind='nap';f.napDay=s.day;f.wakeAt=now+30;}
 if(f.asleep)n.fatigue=Math.max(0,n.fatigue-h*22);else n.fatigue=Math.min(100,Math.max(n.fatigue,f.adenosine*70+f.melatonin*25));
}
export function derive(s){
 const f=ensure(s),n=s.needs,cy=cycleProfile(s),men=cy.phase==='经期'?1:0,pre=cy.phase==='经前期'?1:0,cramps=men?n.cramps/100:0;
 const DA=f.dopamine,OT=f.oxytocin,C=f.cortisol,S=f.serotonin,ADR=f.adrenaline,ACh=f.acetylcholine,END=f.endorphin,NA=f.noradrenaline,AVP=f.vasopressin;
 const energy=unit(.2+.5*NA+.25*ADR+.1*DA+.08*ACh-.14*C-.45*f.melatonin-.1*Math.max(0,n.thirst/100-.4)-.22*Math.max(0,f.adenosine-.45)-.2*f.fever-.16*f.cytokines-.15*f.pain-.35*cramps-.06*(pre||cy.phase==='黄体期'));
 const valence=unit(.12+.3*(DA-.5)+.22*(S-.65)-.28*(C-.2)+.12*(END-.4)-.1*Math.max(0,ADR-.2)-.05*Math.max(0,f.crh-.3)+.04*(ACh-.45)-.18*f.dread-.08*f.worry-.06*Math.max(0,n.thirst/100-.6)-.15*f.anger-.14*f.fever-.1*f.cytokines-.08*f.pain-.12*men-.1*pre+.06*(cy.phase==='卵泡期'));
 const irritability=unit(.08+.9*(C-.2)-.2*(S-.65)+.3*Math.max(0,(.35-f.glucose)/.35)+.15*Math.max(0,AVP-.5)+.18*Math.max(0,ADR-.35)+.3*Math.max(0,n.thirst/100-.55)+.45*f.anger+.32*Math.max(0,f.adenosine-.55)+.25*f.pain+.2*Math.max(0,f.core_temp-37.2)+.28*pre+.14*men+.3*cramps);
 const clinginess=unit(.2+.75*(OT-.3)+.15*(END-.4)),loneliness=unit(.15+.7*(OT-.35)+.2*(C-.2)+.15*Math.max(0,AVP-.4)-.1*Math.max(0,END-.55)+.1*f.resentment),dominance=Math.max(-1,Math.min(1,.5+.35*(DA-.5)-.3*(C-.2)+.2*(S-.65)));
 const scores={幸福:.32*DA+.25*OT+.22*S+.16*END-.28*C-.15*ADR+.1*f.positive_heat,开心:.34*DA+.18*OT+.18*S+.12*END-.16*C-.1*ADR,安心:.35*ACh+.28*END+.22*OT+.18*S-.28*C-.18*ADR,满足:.32*END+.24*ACh+.2*OT+.18*f.leptin-.2*C,心动:.3*DA+.22*ADR+.2*OT+.13*S-.12*C,兴奋:.34*DA+.28*ADR+.18*NA-.12*C,害羞:.32*(1-dominance)+.22*OT+.15*ADR+.1*(1-DA),吃醋:.55*Math.max(0,AVP-.45)+.25*OT+.2*C-.15*S+.15*clinginess,委屈:.3*Math.max(0,C-.3)+.25*(1-dominance)+.18*(1-OT)+.16*f.negative_heat-.1*DA,低落:.32*(1-S)+.26*C+.18*(1-OT)-.18*DA,焦虑:.3*f.crh+.28*f.acth+.22*ADR+.18*C+.18*(1-S)-.12*ACh,惊慌:.38*ADR+.28*f.crh+.18*f.acth+.16*NA-.15*ACh,恼火:.3*ADR+.28*C+.24*(1-S)+.12*Math.max(0,AVP-.5)-.12*ACh,饿怒:.42*Math.max(0,f.ghrelin-.45)+.38*Math.max(0,(.42-f.glucose)/.42)+.24*irritability-.1*ACh,困倦:.5*f.melatonin+.28*ACh+.2*(1-energy)-.15*ADR,想哭:.34*(1-S)+.3*C+.18*(1-OT)+.18*f.negative_heat-.15*END,害怕:.85*f.fear+.18*ADR+.1*(1-S)+.05*NA,担心:.8*f.worry+.14*C+.1*f.acth+.08*OT-.08*ACh,恐惧:.85*f.dread+.18*(C-.2)+.12*Math.max(0,AVP-.4)-.06*S,生气:.95*f.anger+.1*ADR,冷战:.75*f.resentment-.35*f.anger,渴:.85*Math.max(0,n.thirst/100-.25)+.1*f.angiotensin,生病:.8*f.cytokines+.3*f.fever,累坏:.6*Math.max(0,f.adenosine-.45)+.25*f.pain-.1*END,经期:.75*cramps+.3*men,经前:.6*pre+.2*cy.progesterone};
 if(f.fear>.45){scores.安心*=.55;scores.幸福*=.8;}if(f.worry>.45){scores.安心*=1-.55*f.worry;scores.开心*=1-.3*f.worry;scores.幸福*=1-.35*f.worry;}if(f.dread>.5){scores.安心*=.5;scores.幸福*=.7;}if(f.anger>.35){scores.安心*=1-.6*f.anger;scores.满足*=1-.4*f.anger;}if(n.thirst>45){scores.安心*=1-.35*n.thirst/100;scores.满足*=1-.25*n.thirst/100;}if(f.cytokines>.35||f.fever>.3){scores.安心*=.65;scores.幸福*=.75;}
 const labels=Object.entries(scores).filter(([,v])=>v>.4).sort((a,b)=>b[1]-a[1]).slice(0,3).map(([k])=>k);
 s.affect={energy,valence,irritability,clinginess,loneliness,dominance,scores,labels};
 const fert=fertility(s),preg=ensurePregnancy(s);
 s.readings={heartRate:Math.round(66+ADR*18+C*12+n.tension*.08+(preg.status==='pregnant'?4:0)),breathing:Math.round(13+ADR*4+n.tension*.025),temperature:f.core_temp.toFixed(1),bloodSugar:(3+f.glucose*4.5).toFixed(1),oxygen:98,pressure:`${Math.round(106+ADR*12)}/${Math.round(68+ADR*8)}`,estrogen:Math.round(cy.estrogen*100),progesterone:Math.round(cy.progesterone*100),dopamine:Math.round(DA*100),serotonin:Math.round(S*100),cortisol:Math.round(C*100),oxytocin:Math.round(OT*100),melatonin:Math.round(f.melatonin*100),gaba:Math.round(ACh*100),noradrenaline:Math.round(NA*100),endorphin:Math.round(END*100),osmolality:Math.round(275+f.osmolality*30),sodium:Math.round(136+f.osmolality*8),ph:(2+s.digest.stomach*.012).toFixed(1),sleepPressure:Math.round(f.adenosine*100),immune:Math.round(f.cytokines*100),pain:Math.round(f.pain*100),anger:Math.round(f.anger*100),resentment:Math.round(f.resentment*100),bloodVolume:Math.round(f.blood_volume*100),metabolism:(1+.15*Math.max(0,NA-.5)+.1*Math.max(0,ADR-.25)).toFixed(2),fertile:Math.round(fert.score*100),hcg:Math.round((preg.hcg||0)*100),pregWeek:preg.week||0,pregDay:Math.round(preg.day||0)};
 return s.affect;
}
