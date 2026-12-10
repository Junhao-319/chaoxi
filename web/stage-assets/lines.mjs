// 生理面板台词（无语音版）：仅气泡文字 + 表情，不播放任何音频 / TTS
let lastLine = '';

// Emotion：0开心 1害羞 3生气 4惊讶 6心动 9温柔 10难过 11尴尬
export const REACTIONS={
 urine:{
  none:{lines:["刚去过啦，你还问这个。","还不急，手别往下面摸啦。"],expression:'流冷汗',emotion:11},
  mild:{lines:["有一点点了，你再按小腹我会夹紧的。","我先忍着，你是不是想看我忍多久。"],expression:'流冷汗',emotion:11},
  mid:{lines:["有点急了，你要看我漏出来吗。","夹着腿呢，别凑这么近啦。"],expression:'＞＜',emotion:11},
  high:{lines:["要漏了，你还盯着看。","涨得好难受，带我去，或者就在这。","别看啦，我真的夹不住了。"],expression:'＞＜',emotion:4},
 },
 bowel:{
  none:{lines:["肚子挺老实的，别瞎猜。","没事啦，别老盯着后面。"],expression:'流冷汗',emotion:11},
  mild:{lines:["咕了一下，还忍得住。","肚子有点怪，你别晃我。"],expression:'流冷汗',emotion:11},
  mid:{lines:["想去一下，你别拦着玩我。","后面有点坠，再闹我要出丑了。"],expression:'＞＜',emotion:10},
  high:{lines:["快夹不住了，别让我站着。","难受，想蹲下来，你别笑。","后面坠得发慌，快点啦。"],expression:'＞＜',emotion:10},
 },
 hunger:{
  none:{lines:["不饿啦，刚吃过。","别硬塞，我现在不想吃。"],expression:'流冷汗',emotion:10},
  mild:{lines:["肚子空空的，喂我一口嘛。","有点饿了，你手伸过来。"],expression:'流冷汗',emotion:10},
  mid:{lines:["肚子在叫，先喂我再想别的。","没力气了，给我吃的好不好。"],expression:'＞＜',emotion:10},
  high:{lines:["饿得腿软，先吃饭啦。","再不给，我就咬你手指。","胃在抽，喂完我随你。"],expression:'流泪',emotion:10},
 },
 thirst:{
  none:{lines:["不渴，嘴唇倒是可以亲。","水放着，你先过来。"],expression:'流冷汗',emotion:11},
  mild:{lines:["嗓子有点干，想含着点什么。","抿一口嘛，用你的嘴也行。"],expression:'流冷汗',emotion:11},
  mid:{lines:["喂我喝，别洒出来。","嘴都干了，亲一下润润。"],expression:'＞＜',emotion:11},
  high:{lines:["渴得说不出话，先喂我。","舌头黏住了，伸进来给我润。","求你啦，水，或者你。"],expression:'黑脸',emotion:3},
 },
 fatigue:{
  none:{lines:["还精神着呢，你倒是可以累我。","不困啦，别哄我睡。"],expression:'流冷汗',emotion:9},
  mild:{lines:["眼皮沉了一下，靠你身上好不好。","打了个哈欠，被你看见了。"],expression:'流冷汗',emotion:9},
  mid:{lines:["想靠一下，就一下。","有点困，让我趴你身上。"],expression:'＞＜',emotion:10},
  high:{lines:["站不住了，抱我。","意识要飘了，随便你摆。","让我睡会儿，醒来再继续。"],expression:'流泪',emotion:10},
 },
 cramps:{
  none:{lines:["今天不疼，小腹软软的。","肚子乖乖的，你可以按。"],expression:'流冷汗',emotion:11},
  mild:{lines:["小腹坠坠的，轻点揉。","一阵一阵的，用手捂着我。"],expression:'流冷汗',emotion:11},
  mid:{lines:["经期好难受，还是想被抱着。","疼得想蜷起来，你捂着。"],expression:'＞＜',emotion:10},
  high:{lines:["好痛，别往最里面顶。","热敷一下，再用你的手捂。","疼得想哭，抱紧我。"],expression:'流泪',emotion:10},
 },
 pain:{
  none:{lines:["不痛啦，刚才那下刚好。","过了，还可以再重点。"],expression:'流冷汗',emotion:11},
  mild:{lines:["有点疼，就是那种舒服的疼。","别乱按，按对地方我会叫。"],expression:'流冷汗',emotion:11},
  mid:{lines:["疼了，轻一点，别停。","再重一点，我会叫给你听。"],expression:'＞＜',emotion:10},
  high:{lines:["停一下，真的吃不消。","再弄我就哭着求你。","先别动，让我含着缓一缓。"],expression:'流泪',emotion:10},
 },
 illness:{
  none:{lines:["没事啦，热是因为你。","身子轻飘飘的，抱起来也行。"],expression:'流冷汗',emotion:11},
  mild:{lines:["有点沉，想被搂着。","提不起劲，只能躺着给你。"],expression:'流冷汗',emotion:11},
  mid:{lines:["头好重，想趴着。","想躺平，你陪着我。"],expression:'＞＜',emotion:10},
  high:{lines:["全身发软，别走。","难受，插着陪我也行。","想躺着被你捂热。"],expression:'流泪',emotion:10},
 },
 shame:{
  none:{lines:["才不害臊，你才脸红。","脸很正常，不许笑我。"],expression:'脸红',emotion:1},
  mild:{lines:["别一直看，脸好烫。","有点不好意思，讨厌。"],expression:'脸红',emotion:1},
  mid:{lines:["你这样盯着我受不了，好害羞。","别再说了，再亲一下倒是可以。"],expression:'脸红',emotion:1},
  high:{lines:["羞死了，想躲进你怀里。","脸烫得难受，别看太久。","别看我啦，看也行啦。"],expression:'脸红',emotion:11},
 },
 tension:{
  none:{lines:["我很松，你可以靠近。","放松了，别装正经。"],expression:'流冷汗',emotion:11},
  mild:{lines:["心口有点紧，像要被拆开。","别突然靠近，我会抖。"],expression:'流冷汗',emotion:11},
  mid:{lines:["靠这么近，呼吸都喷过来了。","别突然摸，我会叫出来。"],expression:'＞＜',emotion:11},
  high:{lines:["手在抖，想抓你。","心跳好吵，里面也在跳。","让我缓一缓，缓完继续。"],expression:'＞＜',emotion:4},
 },
 anger:{
  none:{lines:["没气了，用身体罚你也行。","气消了，可以亲。"],expression:'黑脸',emotion:3},
  mild:{lines:["有点火，用嘴哄哄我。","那种语气，今晚你自己看着办。"],expression:'黑脸',emotion:3},
  mid:{lines:["滚远点，再过来我就不依。","我在生气，越气越想咬你。"],expression:'黑脸',emotion:3},
  high:{lines:["再惹我，今晚你求饶。","气得发抖，下面却不听话。","别说话，过来道歉。"],expression:'黑脸',emotion:3},
 },
 resentment:{
  none:{lines:["忘了啦，今晚随便你。","不记了，亲一下抵掉。"],expression:'黑脸',emotion:3},
  mild:{lines:["这事我记着，哄一次不够。","账还在，再补偿一次。"],expression:'黑脸',emotion:3},
  mid:{lines:["两次也不行，今晚用身体还。","账记下了，你自己清楚。"],expression:'黑脸',emotion:3},
  high:{lines:["一笔一笔都记着。","以后你会求我夹紧。","我不吵，我含着算账。"],expression:'黑脸',emotion:3},
 },
 worry:{
  none:{lines:["没什么好担心的，过来。","过了啦，亲我一下。"],expression:'流冷汗',emotion:11},
  mild:{lines:["心里挂着事，摸摸我分分心。","你说清楚，说完再碰我。"],expression:'流冷汗',emotion:11},
  mid:{lines:["你瞒我，我就不让你走。","越想越乱，进来让我闭嘴。"],expression:'＞＜',emotion:11},
  high:{lines:["越想越怕，抱着做到我不怕。","别绕弯，贴着我证明你在。","实话给我，你也给我。"],expression:'流泪',emotion:10},
 },
 fear:{
  none:{lines:["胆子大着呢，深一点也不怕。","不怕，你倒是可以狠一点。"],expression:'流冷汗',emotion:4},
  mild:{lines:["别突然吓我，我会缩。","背后发凉，用胸贴上来。"],expression:'流冷汗',emotion:4},
  mid:{lines:["过来，含着你才安心。","别出声，用嘴堵我。"],expression:'＞＜',emotion:4},
  high:{lines:["我怕，抱紧，别拿出去。","别放手，里面还含着你。","抖成这样，你还想笑着顶。"],expression:'流泪',emotion:4},
 },
 joy:{
  none:{lines:["一般般啦，再夸我嘛。","没那么开心，抱一下就好。"],expression:'爱心眼',emotion:0},
  mild:{lines:["还行吧，别得意。","嘴角自己翘起来了，好甜。"],expression:'爱心眼',emotion:0},
  mid:{lines:["被你说得有点开心，再夸一句。","开心，想贴着你。"],expression:'爱心眼',emotion:0},
  high:{lines:["开心得想贴着你，心里软软的。","心里痒痒的，下面也是。","再抱一下，不要松。"],expression:'爱心眼',emotion:6},
 },
 desire:{
  none:{lines:["现在不想，骗人的。","别闹，再靠近一点嘛。","嘴上说不要，身体在听你的。"],expression:'爱心眼',emotion:0},
  mild:{lines:["你手放哪儿呢，好烫。","有点热，好害羞。","再碰一下，我会自己贴上来。"],expression:'脸红',emotion:1},
  mid:{lines:["别磨了，有点难受，想要你。","你这样我会湿的。","内裤都要透了，还装没事。","进来一点就好，求你。"],expression:'爱心眼',emotion:6},
  high:{lines:["想要，快点，好害羞可是想要。","我自己都湿了，进来嘛。","进来，别让我说第二遍。","腿分开了，还等什么。","含着你才安心，快点。"],expression:'爱心眼',emotion:6},
 },
 storage:{
  none:{lines:["里面干干净净，正好让你灌。","空的，射进来才算满。"],expression:'爱心眼',emotion:0},
  mild:{lines:["有点满了，精在往外顶。","别压小腹，会挤出来。"],expression:'＞＜',emotion:11},
  mid:{lines:["一动就往外涌，你听得到吧。","夹不住了，会顺着腿流。"],expression:'＞＜',emotion:11},
  high:{lines:["装不下了，拔出来会漏一地。","走路就往下淌，你的味道。","再射我就含不住，流给你看。"],expression:'＞＜',emotion:10},
 },
 fertility:{
  none:{lines:["今天安全，内射随便你。","射深点也没事，尽管灌。"],expression:'爱心眼',emotion:0},
  mild:{lines:["危险期呢，你还顶这么深。","想清楚，射里面我会夹紧。"],expression:'流冷汗',emotion:11},
  mid:{lines:["别射太深，会中的，你偏要。","今天不安全，你还往最里面顶。"],expression:'＞＜',emotion:11},
  high:{lines:["今天最容易怀，你还在灌。","有了你养，先别停。","真要种进来吗，那别拔。"],expression:'流泪',emotion:4},
 },
 lactation:{
  none:{lines:["胸口软软的，摸摸也行。","还没涨，含着也温柔点。","奶还没满，你可以先玩。"],expression:'脸红',emotion:1},
  mild:{lines:["有点胀，尖有点痒。","乳尖立了，用舌头轻一点。","隔着衣服吸，也会有声音。"],expression:'脸红',emotion:1},
  mid:{lines:["涨奶了，帮我吸一下。","有硬块，揉开，我会叫。","在往外渗，舔掉。","吸出来，别浪费。"],expression:'＞＜',emotion:6},
  high:{lines:["胀得发疼，快吸，轻一点也行。","一碰就出来，别笑我。","堵着，用力一点，抱着吸。","喷到你脸上也没关系，接着。"],expression:'流泪',emotion:4},
 },
};

export const ACTION_REACTIONS={
 drink:{lines:["咕嘟，舒服了。","嗓子活过来了，嘴还闲着。"],expression:'爱心眼',emotion:0},
 eat:{lines:["吃饱了，脾气都好了。","胃暖暖的，人开始发软。"],expression:'爱心眼',emotion:0},
 urinate:{lines:["呼，憋死我了。","轻多了，里面倒是还想被填。"],expression:'爱心眼',emotion:9},
 defecate:{lines:["肚子松下来了。","好多了，你别盯着看。"],expression:'爱心眼',emotion:9},
 rest:{lines:["眯一下，别吵我。","缓过来了，还能再来。"],expression:'脸红',emotion:9},
 sleep:{lines:["晚安，抱着睡。","睡一会儿，醒来继续。"],expression:'脸红',emotion:9},
 warm:{lines:["热乎乎的，好多了。","捂着，连胸口都热。"],expression:'脸红',emotion:9},
 calm:{lines:["绷着的劲散了，还可以碰。","心跳慢了，可以乖乖给你。"],expression:'爱心眼',emotion:9},
 pat:{lines:["头被摸了，有点痒，好舒服。","再摸一下嘛。"],expression:'脸红',emotion:1},
 intimate:{lines:["嗯，好烫。","你手一碰我就软了。","再进去一点，好害羞。"],expression:'脸红',emotion:1},
 relief:{lines:["空了，正好重新灌满。","轻松了，还想被你弄脏。"],expression:'爱心眼',emotion:9},
 fuck:{lines:["再深一点，顶到最里面。","别停，撞出声音来。","腿软了，抱起来。","再用力，我喜欢这样。"],expression:'爱心眼',emotion:6},
 fill:{lines:["灌满了，在往外挤。","别拔，堵着让我含。","涨得难受，还想要。","射深一点，让我含一夜。"],expression:'＞＜',emotion:6},
 anal:{lines:["后面慢点，太紧会咬你。","撑开了，好满。","要被弄松了，你还在顶。","后面也可以，轻一点。"],expression:'爱心眼',emotion:6},
 oral:{lines:["唔，含到喉咙了。","太深了，口水顺着下巴。","别按头，我会自己吞。","含着你，眼睛看着你。"],expression:'爱心眼',emotion:6},
 ride:{lines:["我自己坐，吞到底。","腰停不下来，水声好响。","坐到底了，你顶着。","让我动，你看着就好。"],expression:'爱心眼',emotion:6},
 doggy:{lines:["后面进得好深，抓床单。","这个姿势顶到最里面。","别拉头发太狠，继续撞。","从后面看我，好害羞。"],expression:'爱心眼',emotion:6},
 soothe:{lines:["乖一点了，还可以再给。","再抱一下，让它沉下去。"],expression:'爱心眼',emotion:9},
 suck:{lines:["嗯，轻点吸，我会叫。","别漏出来，用嘴接着。","好麻，再一下。","吸出声音来也没关系。"],expression:'脸红',emotion:6},
 rub:{lines:["揉开了，硬块散了。","继续揉，揉到喷你手上。","手好会，都给你了。"],expression:'脸红',emotion:1},
 nurse:{lines:["喝吧，吸空我才舒服。","来了，接住。","当我是你的，吸干。","看着我吸，好害羞。"],expression:'爱心眼',emotion:6},
 squeeze:{lines:["一挤就出来，你看。","对着你了。","别浪费，舔干净。"],expression:'＞＜',emotion:1},
};

export const INTERACT_LINES={
 short_skirt:{lines:["短裙哦，小心走光。","故意的，怎样。"],expression:'屑屑眼',emotion:1},
 long_skirt:{lines:["长裙也挡不住手。","掀开就能进，别装。"],expression:'脸红',emotion:9},
 size_large:{lines:["变大了，抱起来更软。","手能陷进去呢。"],expression:'爱心眼',emotion:0},
 size_mid:{lines:["这样刚好，腰正好被你握住。","抱在怀里刚刚好。"],expression:'脸红',emotion:1},
 size_small:{lines:["缩小了，整个人能被你捧着。","方便抱去墙上。"],expression:'脸红',emotion:1},
 shoes_off:{lines:["鞋子脱了，脚给你，想舔吗。","脚趾夹着你，轻轻的。","味道还热，你要不要。"],expression:'流冷汗',emotion:1},
 shoes_on:{lines:["穿上了，味道还在。","等会儿还是要脱给你。"],expression:'屑屑眼',emotion:11},
 chest_open:{lines:["露出来了，要吸吗。","含住，轻一点。","给你看，不许只看。"],expression:'脸红',emotion:6},
 chest_close:{lines:["盖上了，手照样伸进去。","隔着布也能玩硬。"],expression:'脸红',emotion:1},
 tail_on:{lines:["尾巴出来了，根部别乱抠。","抓尾巴我会夹得更紧。"],expression:'爱心眼',emotion:0},
 tail_off:{lines:["收起来了，专心前面。","别分心，往最里面。"],expression:'屑屑眼',emotion:9},
 reset_outfit:{lines:["衣服装乖了，里面还记得你。","衣服回来了，身体可没老实。"],expression:'爱心眼',emotion:9},
 clear_expr:{lines:["表情收了，下面还在流水。","别盯着笑我。"],expression:'流冷汗',emotion:11},
 stop_actions:{lines:["停了，别急着拔。","手拿开，我还张着。"],expression:'流冷汗',emotion:11},
};

function pick(list){
  if(!list?.length)return '';
  if(list.length===1){lastLine=list[0];return list[0]}
  let t=list[0];
  for(let i=0;i<8;i++){
    t=list[Math.floor(Math.random()*list.length)];
    if(t!==lastLine)break;
  }
  lastLine=t;return t;
}
function band(v){
  const x=Number(v)||0;
  if(x<8)return 'none';
  if(x<35)return 'mild';
  if(x<70)return 'mid';
  return 'high';
}

let lastKey='',lastAt=0,recentSigs=[];

export const PET_LINES=[
 "嗯，好舒服。","别一直摸啦，会痒。","有点痒，再摸一下嘛。","再摸我就咬你，轻轻咬。","唔，脸好烫。","手拿开一点，好害羞。","舒服是舒服，讨厌。","讨厌，可是不要停。","再往下试试，我会叫出来的。","你这样摸我会有反应，别看我。",
 "再摸一会儿，身体会自己打开。","嗯，再往下一点也没关系。",
];
export const TAP_LINES={
 forehead:["手好凉，好舒服。","别一直按脑袋啦。","闭眼给你看，好害羞。","按着我，好像在检查有多色。"],
 cheek:["摸一下就够了，再摸我会亲你。","手心好热，贴着好甜。","再揉我就咬手指，轻轻的。","脸这么近，要亲到舌头了。"],
 chest:["碰一下就够了吧，好敏感。","别揉，声音会漏出来。","涨的话你吸一下，求你。","手伸进来干嘛，可以，轻点。","奶头立了，含住好不好。","隔着衣服揉不够，伸进来。","一吸我就会软，你试啊。"],
 waist:["腰好痒，唔。","一按就软，抱住我。","再摸下去就不只是腰了。","从后面抱着，手可以再往下。"],
 legs:["腿而已，摸就摸。","分开一点也可以，不要看太久。","再往上就不礼貌了，你偏要的话。","夹紧你的手，想象夹别的。"],
 feet:["想舔吗，可以是可以。","脚趾夹着你，别笑。","鞋刚脱，味道给你。","脚心痒，用嘴，轻一点。","踩你还是你舔，你选。","你是不是就喜欢这个。","脚心给你亲，别装正经。","含住大拇指，看我反应。"],
 crotch:["手放这儿太熟练了，好烫。","别往里，会湿的。","会湿的，别怪我。","轻一点，重了我会叫。","已经湿了，手指进来也行。","别只贴着，往里一点。","再按那里，我会夹你。","想看我流水的话，再摸。"],
 side:["耳朵不行，会酥。","脖子别按，我会软掉。","别吹气，我会夹紧。","从侧面抱，正好顶上。"],
};

let petLineCooldown=[],petBusyUntil=0;
export function pickPetLine(pool,opts={}){
 const list=pool?.length?pool:PET_LINES;
 const now=Date.now();
 if(!opts.force&&now<petBusyUntil)return null;
 const avail=list.filter(t=>!petLineCooldown.includes(t));
 const text=pick(avail.length?avail:list);
 petLineCooldown.push(text);if(petLineCooldown.length>2)petLineCooldown.shift();
 petBusyUntil=now+(opts.force?450:900);
 return text;
}
export function speakLine(text,opts={}){
  const {onBoundary,onEnd}=opts;
  // 无语音：立刻结束，不做 Audio / speechSynthesis
  queueMicrotask(()=>{ onBoundary?.(); onEnd?.(); });
  return {text,emotion:opts.emotion,tier:opts.tier,style:opts.style};
}

export function buildNeedReaction(key,value,opts={}){
  const pack=REACTIONS[key];if(!pack)return null;
  const tier=band(value);
  const now=Date.now();
  const bucket=Math.round(value/20);
  const sig=`${key}:${tier}:${bucket}`;
  if(!opts.force&&sig===lastKey&&now-lastAt<900)return null;
  lastKey=sig;lastAt=now;
  recentSigs.push(sig);if(recentSigs.length>6)recentSigs.shift();
  const item=pack[tier]||pack.mild;
  return {text:pick(item.lines),expression:item.expression,emotion:item.emotion,tier,key};
}

export function buildActionReaction(kind){
  const item=ACTION_REACTIONS[kind];if(!item)return null;
  const now=Date.now();
  if(`act:${kind}`===lastKey&&now-lastAt<1600)return null;
  lastKey=`act:${kind}`;lastAt=now;
  return {text:pick(item.lines),expression:item.expression,emotion:item.emotion,key:kind};
}

export function buildInteractReaction(kind){
  const item=INTERACT_LINES[kind];if(!item)return null;
  const now=Date.now();
  if(`ix:${kind}`===lastKey&&now-lastAt<1200)return null;
  lastKey=`ix:${kind}`;lastAt=now;
  return {text:pick(item.lines),expression:item.expression,emotion:item.emotion,key:kind};
}

export function reactNeed(key,value){return buildNeedReaction(key,value)}
export function reactAction(kind){return buildActionReaction(kind)}
export function reactInteract(kind){return buildInteractReaction(kind)}

export const HEAT_LINES=[
 '啊，好深，好舒服。','再用力，嗯。','太快了，等一下。','射进来，好害羞。',
 '不行了，还是别停。','里面在抖，咬着你。','腰抬不起来，抱着我。','哈啊，别停。',
 '再深一点，求你。','别拔出去。','我还想要，再一下。','声音收不住，别笑。',
 '顶那里，就是那里。','再灌一点，含得住。','看着我，不要停。','好满，还想要你。',
];
export function pickHeatLine(){
 if(!HEAT_LINES.length)return '';
 return HEAT_LINES[Math.floor(Math.random()*HEAT_LINES.length)];
}
