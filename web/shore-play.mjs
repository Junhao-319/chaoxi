// Local seaside games. All timing uses elapsed visible time, independent of frame rate.
const variants=[['云母贝','#d38375'],['海蓝贝','#50879a'],['日光贝','#c49043'],['紫蝶贝','#90769b'],['薄荷贝','#518a74']];
function shell(index){
 const [name,color]=variants[index];
 const ribs=Array.from({length:9},(_,j)=>`<path d="M50 75Q${32+j*4.5} 56 ${12+j*9} ${13+Math.abs(4-j)**2*1.6}"/>`).join('');
 const shapes=[
  '<path d="M35 68C-2 43 13 7 47 10C85 7 99 47 69 68Q39 87 24 54C9 24 59 10 67 39C76 70 32 68 34 44Q39 27 53 40Q56 49 48 48" fill="none" stroke-width="6"/>',
  '<path d="M51 9Q66 10 71 28L60 74Q48 88 30 75Q7 51 27 25Z"/><path d="M25 44Q59 51 69 30M19 57Q51 66 64 48" fill="none" stroke="#fff9ed" stroke-width="3"/>',
  '<path d="M40 77L9 42Q-1 25 17 23Q19 10 34 13Q50 -4 66 13Q81 10 83 23Q101 25 91 42L60 77Q72 88 50 82Q28 88 40 77Z"/><g fill="none" stroke="#fff8df" stroke-width="1.5">'+ribs+'</g>',
  '<path d="M50 74Q-2 71 12 25Q30 2 50 36Q67 2 88 25Q100 71 50 74"/><path stroke="#fff7da" stroke-width="2" fill="none" d="M20 26L50 69 80 26M50 70V36"/>',
  '<ellipse cx="50" cy="45" rx="36" ry="34"/><path d="M50 19Q61 42 50 45Q39 42 50 19M50 45Q89 26 73 47ZM50 45Q71 73 54 68ZM50 45Q29 73 46 68ZM50 45Q11 26 27 47Z" fill="#f8edce"/>'
 ];
 return `<svg aria-label="${name}" viewBox="0 0 100 90" fill="${color}" stroke="${color}" stroke-linejoin="round">${shapes[index]}</svg>`;
}
export function shells({d,note,log,effect}){
 d.classList.add('shore-table');
 const grid=document.createElement('div'),foot=document.createElement('div');
 grid.className='shells pairs';foot.className='bay-actions';
 const hint=document.createElement('button'),again=document.createElement('button'),score=document.createElement('span');
 hint.textContent='请她回想';again.textContent='重新铺开';
 foot.append(score,hint,again);d.append(grid,foot);
 let timer,deck,found,seen,first,turns,locked;
 function reveal(i){
   const b=grid.children[i];b.innerHTML=shell(deck[i])+variants[deck[i]][0];b.dataset.face='open';
   b.setAttribute('aria-label',variants[deck[i]][0]);
 }
 function cover(i){
   const b=grid.children[i];b.dataset.face='covered';b.innerHTML='<svg viewBox="0 0 100 90" fill="none" stroke="#e5dec5" stroke-width="1.7"><path d="M20 43Q35 36 50 43T80 43M26 50Q38 44 50 50T74 50M44 32l6-8 6 8-6 6Z"/></svg>潮沙';
   b.setAttribute('aria-label','第 '+(i+1)+' 处潮沙');
 }
 function update(){
   score.textContent='成对 '+found.size+' / 5　翻找 '+turns+' 次';
   hint.disabled=locked||first===null||found.size===5;
 }
 function pick(i){
   if(!d.open||locked||first===i||found.has(deck[i]))return;
   reveal(i);seen.add(i);
   if(first===null){first=i;note.textContent='找另一枚'+variants[deck[i]][0]+'。翻过的地方，小鱼丸也记着。';update();return;}
   const a=first;first=null;turns++;
   if(deck[a]===deck[i]){
     found.add(deck[i]);for(const j of [a,i]){
       grid.children[j].dataset.pick='配成一对';
       grid.children[j].disabled=true;
     }
     const name=variants[deck[i]][0];
     try{const key='tide:shells';localStorage.setItem(key,JSON.stringify([...new Set([...JSON.parse(localStorage.getItem(key)||'[]'),name])]));}catch{}
     note.textContent='这一对'+name+'，你一枚，我一枚。';if(found.size<5)window.tideTone?.('drop');
     if(found.size===5){
       note.textContent='五对都找齐了，用了 '+turns+' 次。';
       log('shell','在沙滩上配好了五对贝壳',{picked:name,kept:name});
       effect(note.textContent,'开心','star');
     }
   }else{
     locked=true;note.textContent='这一枚的纹路不一样，记住它在哪儿。';
     timer=setTimeout(()=>{cover(a);cover(i);locked=false;update();},840);
   }
   update();
 }
 function reset(){
   clearTimeout(timer);grid.replaceChildren();deck=[0,1,2,3,4,0,1,2,3,4];
   for(let i=9;i;i--){const j=Math.floor(Math.random()*(i+1));[deck[i],deck[j]]=[deck[j],deck[i]];}
   found=new Set();seen=new Set();first=null;turns=0;locked=false;
   deck.forEach((_,i)=>{const b=document.createElement('button');b.onclick=()=>pick(i);grid.append(b);cover(i);});
   note.textContent='翻开两处潮沙，给五种贝壳各找一个同伴。';update();
 }
 hint.onclick=()=>{
   if(first===null)return;
   const other=[...seen].find(i=>i!==first&&deck[i]===deck[first]);
   if(other!==undefined){pick(other);return;}
   const unknown=deck.map((_,i)=>i).filter(i=>!seen.has(i));
   note.textContent='另一枚我们还没翻过。试试第 '+(unknown[0]+1)+' 处？';
 };
 again.onclick=reset;d.addEventListener('close',()=>clearTimeout(timer));reset();
}

export const waveWindows=[1.95,3.62,5.04,7.06,8.33,9.72];
export function waves({d,note,log,effect,disturb,reduced}){
 d.classList.add('shore-table');
 const board=document.createElement('div');board.className='swell-course';
 board.innerHTML=`<svg viewBox="0 0 640 245" role="img" aria-label="两只纸船从左侧迎浪，浪尖进入竖线区时抬船">
 <path fill="#09263885" d="M0 0H640V245H0Z"/>
 <path d="M0 149Q120 140 240 149T480 149T720 149V245H0Z" fill="#174456c9"/>
 <path d="M90 10V220M184 10V220" stroke="#f5d597aa" stroke-dasharray="3 6"/>
 <rect x="90" y="8" width="94" height="218" fill="#ffdfa50c"/>
 <g class="swells"></g><g class="flotilla">
 ${['#eed19e','#ebece0'].map((c,i)=>`<g fill="${c}"><path d="M-26 0L-5 6L24-2L12 12H-15Z"/><path d="M-13 1L0-19L12 1L-4 5Z"/><path fill="#54474244" d="M0-18V4L12 1ZM-5 6L24-2L12 12Z"/><text x="0" y="-26" text-anchor="middle" font-size="14">${i?'你':'小鱼丸'}</text></g>`).join('')}
 </g></svg>`;
 const sea=board.querySelector('.swells'),boats=board.querySelector('.flotilla').children;
 sea.innerHTML=waveWindows.map(()=>'<g><path d="M-70 0Q-43 0-30-24Q-20-46 8-35Q-7-30 13-15Q29 0 75 0" fill="#559aaa" stroke="#d1ebe5" stroke-width="3"/><path d="M-40 -4Q-20-33-13-19T26 0" fill="none" stroke="#97cfcf" stroke-width="2"/></g>').join('');
 const row=document.createElement('div');row.className='bay-actions';
 const jump=document.createElement('button'),pause=document.createElement('button'),score=document.createElement('span');
 jump.className='accent';jump.textContent='准备出航';pause.textContent='暂停';pause.disabled=true;
 row.append(jump,pause,score);d.append(board,row);
 let t=0,prev=0,frame=0,index=0,hits=0,active=false,hold=false,last=-2;
 function paint(){
   waveWindows.forEach((at,i)=>sea.children[i].setAttribute('transform','translate('+(137+(at-t)*208)+' 161)'));
   for(let i=0;i<2;i++){
     const q=i?t-last+.13:t-(waveWindows[index]??99)+.58;
     const lift=q>0&&q<.64?Math.sin(q/.64*Math.PI):0;
     boats[i].setAttribute('transform','translate('+(i?137:218)+' '+((i?162:137)-lift*54+Math.sin(5*t+i)*2)+') rotate('+(lift*-8)+')');
   }
   score.textContent='越浪 '+hits+' / 6　·　第 '+Math.min(6,index+1)+' 道';
 }
 function resolve(hit){
   if(hit){hits++;disturb(.38,.68,.54);}
   window.tideTone?.(hit?'drop':'tap',hit?1+hits*.045:.78);
   note.textContent=hit?'越过去了。看前面，下一道浪的间隔会变。':'这次碰到浪尖了。等它进两条虚线再抬船。';
   index++;
   if(index===6){
     active=false;pause.disabled=true;jump.textContent='再漂一程';
     log('wave','一起放纸船越过浪尖',{safe:hits>=4});
     note.textContent='六道浪，越过了 '+hits+' 道。'+(hits===6?'一滴水都没进船。':'纸船还在，想再试一次吗？');
     effect(note.textContent,hits>=4?'开心':'脸红',hits>=4?'star':'drop');
   }
 }
 function tick(now){
   if(hold||!active)return;
   if(prev)t+=Math.min(.08,(now-prev)/1000);prev=now;
   if(t>waveWindows[index]+.23)resolve(false);
   paint();if(active)frame=requestAnimationFrame(tick);
 }
 jump.onclick=()=>{
   if(!active){
     t=prev=index=hits=0;last=-2;active=true;hold=false;pause.disabled=reduced.matches;
     jump.textContent=reduced.matches?'跟她抬船':'抬船　空格';
     note.textContent='看金色纸船先跳。浪尖进虚线时，按空格或点抬船。';
     if(reduced.matches){t=waveWindows[0];paint();}else frame=requestAnimationFrame(tick);
   }else if(!hold&&t-last>.4){
     last=t;
     if(Math.abs(t-waveWindows[index])<=.23)resolve(true);
     else note.textContent='早了一点，浪还没到你脚下。';
     if(reduced.matches&&active)t=waveWindows[index];paint();
   }
 };
 pause.onclick=()=>{hold=!hold;prev=0;jump.disabled=hold;pause.textContent=hold?'继续':'暂停';if(hold)cancelAnimationFrame(frame);else frame=requestAnimationFrame(tick);};
 const blur=()=>{if(active&&!hold&&!pause.disabled)pause.click();};
 window.addEventListener('blur',blur);
 d.addEventListener('keydown',e=>{if(e.code==='Space'&&e.target!==pause){e.preventDefault();if(!e.repeat)jump.click();}});
 d.addEventListener('close',()=>{cancelAnimationFrame(frame);window.removeEventListener('blur',blur);});
 paint();
}
