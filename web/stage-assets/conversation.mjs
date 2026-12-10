// Chat describes an event or changes how she feels. Mentions alone are not events.
const ACTIONS = [
 ['drink','喝水',/(?:喝完(?:了)?[^。；]{0,12}(?:水|茶)|喝了(?:一杯|一口|几口|点|那杯)?(?:水|茶))/u],
 ['eat','进食',/(?:吃完(?:了)?[^。；]{0,12}(?:饭|早餐|午餐|晚餐|面包)|吃了(?:一顿|些|点|一碗)?(?:饭|早餐|午餐|晚餐|面包))/u],
 ['urinate','排尿',/(?:小便完了|排完尿了|已经小便了)/u],
 ['defecate','排便',/(?:排完便了|排便完了|已经排便了)/u],
 ['fall-asleep','入睡',/(?:已经睡着了|刚(?:刚)?睡着了)/u],
 ['wake','醒来',/(?:已经醒了|刚(?:刚)?睡醒了|刚(?:刚)?醒过来)/u],
];

const RESPONSES = [
 ['repair','被道歉安抚',/(?:对不起|抱歉|是我不对|我(?:刚才)?说重了|我向你道歉)/u],
 ['distress','受惊',/(?:吓到你了|把你吓坏了|突然一声巨响|突然炸响|突然吓你)/u],
 ['conflict','感到紧张',/(?:你(?:真|太|好)烦|你怎么这么烦|我讨厌你|你真没用|别再烦我|不想理你了)/u],
 ['comfort','感到安心',/(?:辛苦了|我在呢|有我在|我陪着你|我会陪你|别怕|别担心|不用着急|慢慢来|安心休息|安慰你)/u],
 ['warmth','感到亲近',/(?:想你了|喜欢你|抱抱你|抱抱[。！!\s]*$|爱你|谢谢你|你真棒|你做得很好)/u],
 ['cheer','心情变轻快',/(?:哈哈哈|太好笑了|好好笑|好可爱|笑死我了|好消息|太好了)/u],
 ['worry','有些担心',/(?:我很难过|我今天很难过|我有点撑不住|我很担心|我不舒服|我发烧了|我心情很差)/u],
];

export function interpretConversation(input) {
 if(typeof input!=='string')return {};
 const trimmed=input.length>1800?input.slice(0,1100)+'。'+input.slice(-700):input;
 const clean=trimmed.normalize('NFKC')
  .replace(/^\s*【小鱼丸当前状态】[^\r\n]*(?:\r?\n|$)/u,'')
  .replace(/“[^”]*”|「[^」]*」|『[^』]*』|«[^»]*»|"[^"\r\n]*"|`[^`\r\n]*`/gu,' ')
  .trim();
 if(!clean)return {};
 const sentences=clean.match(/[^。！!?？；;\n]+[!！?？]?/gu)||[];
 let action;
 let mood;
 for(let i=sentences.length-1;i>=0;i--){
  const sentence=sentences[i];
  if(/(?:如果|要是|假设|比如|例如|假装|举例|引用|一旦|等到|故事里)/u.test(sentence))continue;
  if(!action&&!/[?？]|吗\s*$|是不是|有没有|是否|尚未|还没|没(?:有)?|不要|别|不能|不曾|打算|想要|待会|等会|下次|建议|以为|昨天|前天|上次|上周|以前|曾经/u.test(sentence)){
   const clause=sentence.match(/(?:^|[，,：:\s（(])(?:你|小鱼丸|她)([^，,。！!）)]*)/u)?.[1];
   if(clause)action=ACTIONS.find(([, ,pattern])=>pattern.test(clause));
  }
  if(!mood&&!/(?:没(?:有)?|不曾|别误会)\s*(?:说|骂|吓|道歉|讨厌|喜欢|想)/u.test(sentence)){
   const playful=/只是玩笑|开个玩笑|逗你玩/u.test(sentence);
   mood=RESPONSES.find(([kind, ,pattern])=>
    !(playful&&(kind==='conflict'||kind==='distress'))&&pattern.test(sentence));
  }
  if(action&&mood)break;
 }
 return {action:action?.[0],activity:action?.[1],mood:mood?.[0],label:mood?.[1]||action?.[1]};
}
