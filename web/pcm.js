'use strict';
// One response curve for both PCM and media elements. Preserve differences
// between stressed syllables instead of clipping the louder ones to full open.
Tide.speechMeter=function(scope){
  scope.fftSize=512;
  const samples=new Float32Array(scope.fftSize);
  let volume=0,last=0;
  return ()=>{
    scope.getFloatTimeDomainData(samples);
    let sum=0;
    for(const v of samples)sum+=v*v;
    const rms=Math.max(0,Math.sqrt(sum/samples.length)-.007);
    const target=.9*Math.tanh(8*rms);
    const now=performance.now(),dt=last?Math.max(1,now-last):16;
    last=now;
    volume+=(target-volume)*(1-Math.exp(-dt/(target>volume?14:35)));
    return volume;
  };
};
// One AudioContext timeline per reply. PCM buffers share a clock, without
// a player restart per network packet. An abort stops even scheduled buffers.
Tide.playPCM=async function(ctx,res,run,rate,level){
  const hz=Number(res.headers.get('X-Tide-PCM'));
  if(!Number.isInteger(hz)||hz<8000||hz>96000)throw Error('Invalid sample rate');
  const reader=res.body.getReader(),nodes=new Set(),scope=ctx.createAnalyser();
  const measure=Tide.speechMeter(scope);
  const gain=ctx.createGain();
  const detach=window.tideMix.attach('tts',gain);
  scope.connect(gain).connect(ctx.destination);
  const signal=run.abort.signal;
  let cursor=0,frame=0,carry=null,total=0,resolveEnd,finished=false;
  const end=new Promise(resolve=>resolveEnd=resolve);
  function release(){
    if(finished && !nodes.size)resolveEnd();
  }
  function stop(){
    for(const node of nodes){node.onended=null;node.stop();node.disconnect();}
    nodes.clear();reader.cancel().catch(()=>{});resolveEnd();
  }
  signal.addEventListener('abort',stop,{once:true});
  function tick(){
    level(measure(),Math.max(0,1-(cursor-ctx.currentTime)*hz*rate/total));
    frame=requestAnimationFrame(tick);
  }
  function append(bytes){
    if(carry!==null){
      const joined=new Uint8Array(bytes.length+1);joined[0]=carry;joined.set(bytes,1);
      bytes=joined;carry=null;
    }
    if(bytes.length%2)carry=bytes[bytes.length-1];
    const n=Math.floor(bytes.length/2);
    if(!n)return;
    const view=new DataView(bytes.buffer,bytes.byteOffset,2*n);
    const audio=ctx.createBuffer(1,n,hz),data=audio.getChannelData(0);
    for(let i=0;i<n;i++)data[i]=view.getInt16(i*2,true)/32768;
    const node=ctx.createBufferSource();
    node.buffer=audio;node.playbackRate.value=rate;
    node.connect(scope);nodes.add(node);
    node.onended=()=>{nodes.delete(node);node.disconnect();release();};
    if(!cursor)cursor=ctx.currentTime+(rate>1.04?.28:.19);
    else if(cursor<ctx.currentTime)cursor=ctx.currentTime+.09;
    node.start(cursor);cursor+=audio.duration/rate;
    total+=n;
    if(!frame)frame=requestAnimationFrame(tick);
  }
  try{
    for(;;){
      const {value,done}=await reader.read();
      if(signal.aborted)return;
      if(done)break;
      append(value);
    }
    if(!total||carry!==null)throw Error('Incomplete PCM');
    finished=true;release();await end;
  }finally{
    signal.removeEventListener('abort',stop);
    cancelAnimationFrame(frame);stop();scope.disconnect();detach();gain.disconnect();
    level(null,1);
  }
};
