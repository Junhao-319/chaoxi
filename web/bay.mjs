import {shells,waves} from './shore-play.mjs';
import {nightPassage} from './night-passage.mjs';
// Small shared activities. Contents of wishes, drawings and photos never leave the device.
// Take a single full-body frame at photo resolution. No live viewport offset
// or zoom is inherited. Restore PIXI synchronously before the next display frame.
function fullFigure(avatar){
  const {app,model}=avatar, {width,height}=app.screen;
  const {originalWidth:w,originalHeight:h}=model.internalModel;
  const pos=model.position.clone(),scale=model.scale.clone();
  const frame=document.createElement('canvas');
  const ctx=frame.getContext('2d',{willReadFrequently:true});
  try{
    app.renderer.resize(1240,1800);
    frame.width=app.view.width;frame.height=app.view.height;
    model.position.set(620,900);
    for(const margin of [.94,.73,.52]){
      model.scale.set(Math.min(1240/w,1800/h)*margin);
      app.render();
      ctx.clearRect(0,0,frame.width,frame.height);ctx.drawImage(app.view,0,0);
      const {data}=ctx.getImageData(0,0,frame.width,frame.height);
      let left=frame.width,top=frame.height,right=-1,bottom=-1;
      for(let y=0,k=3;y<frame.height;y++)for(let x=0;x<frame.width;x++,k+=4){
        if(data[k]<10)continue;
        left=Math.min(left,x);right=Math.max(right,x);
        top=Math.min(top,y);bottom=Math.max(bottom,y);
      }
      if(right<left)throw Error('empty frame');
      if(left>3&&top>3&&right<frame.width-4&&bottom<frame.height-4)
        return {frame,x:left-3,y:top-3,w:right-left+7,h:bottom-top+7};
    }
    throw Error('pose outside frame');
  }finally{
    app.renderer.resize(width,height);model.position.copyFrom(pos);model.scale.copyFrom(scale);app.render();
  }
}
export function activities(scene,{on,after,react,say,spark,disturb,show,refresh,hush,remember,renderWater,reduced,sandbox}) {
  const shell=scene.querySelector('.shore'), tools=shell.querySelector('.shore-tools');
  const make=(tag,cls,text)=>{
    const n=document.createElement(tag); n.className=cls||'';
    if(text)n.textContent=text;
    return n;
  };
  const button=(title,fn,cls='')=>{
    const b=make('button',cls,title);b.type='button';b.onclick=fn;return b;
  };
  const menu=make('div','play-rack');
  const trigger=button('一起玩',()=>{menu.hidden=!menu.hidden;trigger.setAttribute('aria-expanded',String(!menu.hidden));},'shore-extra');
  menu.hidden=true;
  trigger.setAttribute('aria-expanded','false');
  tools.insertBefore(trigger,tools.lastChild);
  shell.querySelector('.shore-talk').prepend(menu);
  on(document,'pointerdown',e=>{
    if(!menu.contains(e.target)&&e.target!==trigger)close();
  });
  function close(){menu.hidden=true;trigger.setAttribute('aria-expanded','false');}
  function heading(label){const h=make('div','play-rack-title',label);menu.append(h);}
  function play(label,fn){menu.append(button(label,()=>{close();fn();}));}
  function launchPassage(){
    close();
    nightPassage({react,disturb,remember});
  }
  const shortcut=button('两个人的灯塔',launchPassage,'shore-passage');
  shortcut.setAttribute('aria-haspopup','dialog');
  const routes=make('nav','bay-routes');
  routes.setAttribute('aria-label','灯塔游戏');
  const signal=button('灯塔信号',()=>{close();sandbox?.enterMode('lighthouse');},'bay-signal');
  routes.append(shortcut,signal);
  const lamp=button('',()=>signal.click(),'bay-lantern');
  lamp.setAttribute('aria-label','从灯室开始灯塔信号');
  lamp.title='灯塔信号';
  shell.querySelector('.shore-title').after(routes,lamp);
  play('两个人的灯塔',launchPassage);
  menu.lastElementChild.className='passage-launch';
  heading('海边随玩');
  play('星海连星',()=>sandbox?.enterMode('stargaze'));
  play('退潮赶海',()=>sandbox?.enterMode('tidepool'));
  play('灯塔信号',()=>sandbox?.enterMode('lighthouse'));
  play('海湾手账',()=>sandbox?.openJournal());
  heading('海边互动');
  function open(title,subtitle){
    const d=Tide.openDialog(title);
    const note=make('p','sheet-note',subtitle);
    d.append(note);
    return {d,note};
  }
  function log(kind,context,details){remember(kind,context,details);refresh();}
  function effect(text,face,sound='glass'){
    window.tideTone?.(sound);
    say(text,face);
  }
  play('沙滩画画',()=>{
    const {d,note}=open('沙滩画画','你先画。留块空地给我，我也想添两笔。');
    const c=make('canvas','sand-pad');
    c.width=840;c.height=530;
    const g=c.getContext('2d');
    const undo=[];
    let owner=null,point=null,marks=0,timer=0,xsum=0,joined=false;
    function reset(){
      cancelAnimationFrame(timer);timer=0;
      undo.length=0;
      g.shadowColor='transparent';
      const sand=g.createLinearGradient(0,0,120,530);
      sand.addColorStop(0,'#b1a58a');sand.addColorStop(.26,'#dfc39b');sand.addColorStop(1,'#f3d9b2');g.fillStyle=sand;g.fillRect(0,0,c.width,c.height);
      for(let n=0;n<7500;n++){
        g.fillStyle=n%2?'#79391728':'#fff8d965';
        g.fillRect(Math.random()*840,Math.random()*530,1+Math.random()*2,2);
      }
      marks=xsum=0;owner=point=null;joined=false;
      note.textContent='你先画。留块空地给我，我也想添两笔。';
    }
    function stroke(a,b,color){
      g.lineCap='round';g.lineWidth=7;g.strokeStyle=color;
      g.shadowOffsetY=3;g.shadowBlur=2;g.shadowColor='#fff3cc';
      g.beginPath();g.moveTo(...a);g.lineTo(...b);g.stroke();
    }
    function coords(e){const r=c.getBoundingClientRect();return [(e.clientX-r.left)*840/r.width,(e.clientY-r.top)*530/r.height];}
    function snapshot(){
      undo.push({pixels:g.getImageData(0,0,840,530),marks,xsum,joined});
      if(undo.length>8)undo.shift();
    }
    c.onpointerdown=e=>{
      if(point||timer||!e.isPrimary||e.button!==0)return;
      owner=e.pointerId;
      c.setPointerCapture(e.pointerId);snapshot();point=coords(e);
      stroke(point,[point[0]+.1,point[1]],'#946943');marks++;xsum+=point[0];
    };
    c.onpointermove=e=>{
      if(!point||owner!==e.pointerId)return;
      const p=coords(e);stroke(point,p,'#9c683e');point=p;xsum+=p[0];marks++;
    };
    c.onpointerup=c.onpointercancel=c.onlostpointercapture=e=>{if(e.pointerId===owner)owner=point=null;};
    function draw(){
      if(!marks){note.textContent='先用手指或鼠标画几笔呀。';return;}
      if(joined||point)return;
      snapshot();joined=true;
      const x=xsum/marks>420?200:640;
      let prev=[x,225],i=0;
      note.textContent='那我在旁边画颗心。';
      const step=()=>{
        for(let j=0;j<(reduced.matches?130:3)&&i<126;j++){
          const t=++i*Math.PI/63;
          const p=[x+120*Math.sin(t)**3,265-8*(13*Math.cos(t)-5*Math.cos(2*t)-2*Math.cos(3*t)-Math.cos(4*t))];
          stroke(prev,p,'#c05455');prev=p;
        }
        if(i<126)timer=requestAnimationFrame(step);
        else{timer=0;log('sand','刚一起在沙滩上画了画');effect('就留在这儿，看看下一波浪能不能把它冲掉。','脸红');}
      };
      step();
    }
    d.addEventListener('close',()=>cancelAnimationFrame(timer));
    const row=make('div','bay-actions');
    row.append(button('撤回一笔',()=>{
      const s=undo.pop();if(!s)return;
      cancelAnimationFrame(timer);timer=0;owner=point=null;g.putImageData(s.pixels,0,0);({marks,xsum,joined}=s);
      note.textContent='再添一笔？';
    }),button('重画',reset),button('换小鱼丸画',draw,'accent'));
    reset();d.append(c,row);
  });
  play('捡贝壳',()=>shells({...open('捡贝壳',''),log,effect}));
  play('追浪花',()=>waves({...open('追浪花','让金色纸船领航。浪尖来到浅色水道时，抬起你的纸船。'),log,effect,disturb,reduced}));
  play('流星许愿',()=>{
    const {d}=open('一起许愿','愿望只有你能看到，保存在这台设备上。');
    const field=make('textarea');field.placeholder='把愿望写在这里…';field.maxLength=250;
    try{field.value=localStorage.getItem('tide:wish')||'';}catch{}
    d.append(field,button('许好了',()=>{
      if(!field.value.trim()){field.focus();return;}
      try{localStorage.setItem('tide:wish',field.value.trim());}catch{field.value=field.value.trim();return;}
      log('wish','刚一起看流星许了愿',{herWish:Math.floor(Math.random()*3)});
      d.close();
      if(sandbox) sandbox.triggerMeteorShower(22,true);
      else spark(.57,.17,'shoot');
      effect('我也许好了。你看，整片海湾都在替我们下流星雨。','脸红','star');
    },'accent'));
  });
  play('海边合照',()=>{
    const {d,note}=open('海边合照','选一个动作。可以加一张你的照片，合照只在本机生成。');
    const row=make('div','bay-actions');
    let expression='',pose='',light='',delay=0;
    function options(title,items,choose){
      const line=make('div','bay-actions photo-options');
      line.append(make('b','',title));
      items.forEach(([text,value],i)=>{
        const b=button(text,()=>{
          for(const o of line.querySelectorAll('button'))o.setAttribute('aria-pressed',String(o===b));
          choose(value);
        });
        b.setAttribute('aria-pressed',String(i===0));line.append(b);
      });
      return line;
    }
    const poses=options('姿势',[['当前',''],['抬手',0],['狗尾草',2],['竖指',4],['开心挥动','E0'],['害羞','E1'],['气鼓鼓','E2'],['惊讶','E4'],['不好意思','E5'],['心动','E6'],['调皮','E7'],['温柔','E9'],['委屈','E10']],v=>pose=v);
    const lights=options('光线',[['当前',''],['晨光','dawn'],['晴昼','day'],['落日','sunset'],['月夜','night']],v=>light=v);
    const timer=options('快门',[['即拍',0],['3 秒',3],['5 秒',5]],v=>delay=v);
    row.append(options('表情',[['当前',''],...['脸红','屑屑眼','爱心眼','＞＜','圈圈眼','兔牙','流泪','流冷汗','黑脸','黑框眼镜','单片眼镜'].map(v=>[v,v])],v=>expression=v));
    const file=make('input','photo-file');file.type='file';file.accept='image/*';
    file.setAttribute('aria-label','选择你的照片');
    const take=button('拍下这一刻',async()=>{
      const avatar=Tide.stage();
      if(!avatar?.ready){note.textContent='小鱼丸还没准备好，再等一下。';return;}
      if(avatar.dancing || avatar.pet?.active){
        note.textContent='等手上的动作结束再拍吧。';return;
      }
      let img,hold,owned=false,previous=avatar.expressionHold;
      const buttons=d.querySelectorAll('.photo-options button,.accent');
      file.disabled=true;for(const b of buttons)b.disabled=true;
      const pause=ms=>new Promise(done=>setTimeout(done,ms));
      const selected=light||document.documentElement.dataset.light;
      try{
        if(avatar.motionBusy){
          note.textContent='等我站稳一下。';
          const deadline=performance.now()+4200;
          while(d.open && avatar.motionBusy && performance.now()<deadline)await pause(80);
          if(!d.open)return;
          if(avatar.motionBusy || avatar.dancing || avatar.pet?.active){
            note.textContent='等手上的动作结束再拍吧。';return;
          }
        }
        let background;
        if(light){
          background=new Image();
          background.src=light==='sunset'?'lighthouse.png':'lighthouse-'+light+'.png';
          await background.decode();
        }
        if(!d.open)return;
        for(let i=delay;i>0 && d.open;i--){
          take.textContent=i+' 秒';window.tideTone?.('tap',1.2);
          await pause(1000);
        }
        if(!d.open)return;
        if(pose!==''){
          note.textContent='等我摆个姿势…';
          const emotion=typeof pose==='string';
          owned=await avatar.playMotion(emotion?'Emotion':'Hand',emotion?Number(pose.slice(1)):pose,{loop:false,priority:3});
          if(!owned)throw Error();
          await pause(900);
        }
        if(!d.open)return;
        if(expression)avatar.expressionHold=hold={key:expression,until:Infinity,photo:true};
        if(expression)await pause(420);
        if(!d.open)return;
        img=file.files[0]?await createImageBitmap(file.files[0]):null;
        if(!d.open||!scene.isConnected)return;
        const area=scene.getBoundingClientRect();
        if(area.width<100||area.height<100)throw Error();
        const output=document.createElement('canvas');
        const scale=Math.min(2,1800/Math.max(area.width,area.height));
        output.width=Math.round(area.width*scale);output.height=Math.round(area.height*scale);
        const g=output.getContext('2d');g.scale(scale,scale);
        if(background){
          const r=Math.max(area.width/background.width,area.height/background.height);
          const w=background.width*r,h=background.height*r;
          g.drawImage(background,(area.width-w)*.157,(area.height-h)*.5,w,h);
        }else renderWater(g,area);
        const person=fullFigure(avatar);
        const fit=Math.min((area.height*.86-36)/person.h,area.width*(img?.49:.74)/person.w);
        const pw=person.w*fit,ph=person.h*fit;
        const center=Math.min(area.width*(img?.721:area.width>area.height?.717:.54),area.width*.96-pw/2);
        const feet=Math.min(area.height*.915,area.height-48);
        g.imageSmoothingQuality='high';
        g.drawImage(person.frame,person.x,person.y,person.w,person.h,center-pw/2,feet-ph,pw,ph);
        person.frame.width=0;
        if(img){
          const wh=Math.min(area.width*.36,area.height*.42),side=Math.min(img.width,img.height);
          g.save();g.beginPath();g.arc(area.width*.26,area.height*.42,wh*.5,0,Math.PI*2);
          g.strokeStyle='#fff';g.lineWidth=7;g.stroke();g.clip();
          g.drawImage(img,(img.width-side)/2,(img.height-side)/2,side,side,area.width*.26-wh/2,area.height*.42-wh/2,wh,wh);
          g.restore();img.close();img=null;
        }
        g.fillStyle='white';g.font='600 17px sans-serif';g.shadowColor='#132855';g.shadowBlur=5;
        g.fillText('灯塔湾   '+new Date().toLocaleDateString(),20,area.height-22);
        const blob=await new Promise(resolve=>output.toBlob(resolve,'image/jpeg',.93));
        if(!d.open)return;
        if(!blob)throw Error();
        await Tide.savePhoto(blob);
        if(d.open)log('photo','刚在灯塔湾拍了合照',{light:selected});
        if(!d.open)return;
        d.close();effect('这张我想留着，光刚好。','脸红');
        Tide.album();
      }catch{note.textContent='没能保存合照，请检查图片格式或剩余空间。';}
      finally{
        img?.close();file.disabled=false;
        if(hold&&avatar.expressionHold===hold)avatar.expressionHold=previous;
        if(owned && !avatar.dancing)avatar.stopAllActions({keepExpression:true});
        for(const b of buttons)b.disabled=false;
        take.textContent='拍下这一刻';
      }
    },'accent');
    d.append(poses,row,lights,timer,file,take);
  });
  heading('回忆与氛围');
  play('海边相册',Tide.album);
  play('海边回忆',Tide.journal);
  play('安静陪伴',()=>hush(true));
  play('光线与天气',Tide.weather);
  play('静静坐会儿',()=>show(false));
}

