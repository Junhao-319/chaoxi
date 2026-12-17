'use strict';
// The legacy player reads UI volume from --tide or --volume.
window.tideVoyage=async function(route){
  const shell=window.chrome?.webview;
  if(!shell)return 'start';
  try{
    const prefix='voyage:'+crypto.randomUUID().replaceAll('-','')+':';
    const levels=['ui','bgm','ambient','tts','steps'].map(track=>{
      const value=window.tideMix?.level?.(track)??(track==='ui'?(window.tideEffectLevel?.()??.78):0);
      return Number.isFinite(value)?Math.round(100*Math.max(0,Math.min(1,value))):0;
    });
    return await new Promise(resolve=>{
      function receive({data}){
        if(typeof data!=='string'||!data.startsWith(prefix))return;
        shell.removeEventListener('message',receive);
        resolve(data.slice(prefix.length));
      }
      shell.addEventListener('message',receive);
      try{shell.postMessage(prefix+route+':'+levels.join(':'));}
      catch{receive({data:prefix+'start'});}
    });
  }catch{return 'start';}
};
