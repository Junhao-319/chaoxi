const limit=(value,max=100)=>Math.max(0,Math.min(max,Number(value)||0));
export function intimacyDrive(cavity){
 return Math.max(limit(cavity?.heat),Math.max(0,(limit(cavity?.desire)-65)*1.1));
}

export function intimacyStatus(state) {
 const cavity=state?.cavity;
 if(!cavity)return null;
 const storage=limit(cavity.storage,200);
 const level=Math.round(storage/2);
 const desire=Math.round(limit(cavity.desire));
 const heat=Math.round(limit(cavity.heat));
 const stageDrive=intimacyDrive(cavity);
 const lac=state.lactation;
 const capacity=Math.max(1,Number(lac?.capacity)||100);
 return {
  storage,level,desire,heat,stageDrive,
  summary:`液位 ${level}% · 欲望 ${desire} · 热度 ${heat}`,
  lactation:lac?.on?{
   left:Math.round(limit(lac.sides?.left?.level,capacity)/capacity*100),
   right:Math.round(limit(lac.sides?.right?.level,capacity)/capacity*100),
   comfort:Math.round((limit(lac.sides?.left?.hardness)+limit(lac.sides?.right?.hardness))/2),
  }:null
 };
}
