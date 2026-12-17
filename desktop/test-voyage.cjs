'use strict';
const assert=require('node:assert/strict');
const fs=require('node:fs');
const data=new Map(),sent=[];
global.localStorage={getItem:k=>data.get(k)??null,setItem:(k,v)=>data.set(k,v),removeItem:k=>data.delete(k)};
const shell=Object.assign(new EventTarget(),{postMessage:s=>sent.push(s)});
global.window={chrome:{webview:shell},tideMix:{level:k=>({ui:.78,bgm:0,ambient:.2,tts:2,steps:NaN})[k]}};
require('../web/voyage.js');
const source=fs.readFileSync(require.resolve('../web/companion.js'),'utf8');
const makeRemember=new Function(source.slice(source.indexOf('  const get='),source.indexOf('  const stage='))+
  source.slice(source.indexOf('  const history='),source.indexOf('  const everyday='))+'return remember;');
const remember=makeRemember(),other=makeRemember();
const panel={open:true,classList:{add(){}},addEventListener(){},append(){},close(){this.open=false;}};
const status={},content={querySelector:()=>status,querySelectorAll:()=>[]};
global.document={createElement:()=>content};
global.Tide={openDialog:()=>panel,stage(){},recall(){},journal(){}};
function click(order){content.onclick({target:{closest:()=>({dataset:{order}})}});}
function reply(request,value){
  const prefix=request.split(':').slice(0,2).join(':')+':';
  shell.dispatchEvent(new MessageEvent('message',{data:prefix+value}));
}
const flush=()=>new Promise(resolve=>setImmediate(resolve));
(async()=>{
  const {chart,nightPassage}=await import('../web/night-passage.mjs');
  function solve(seed){
    const map=chart(seed);let state=map.start,path='';
    while(!state.won&&path.length<12){
      const dir=map.options(state)[0];path+=dir;state=map.step(state,dir);
    }
    assert.ok(state.won);return path;
  }
  for(let seed=0;seed<32;seed++)solve(seed);
  nightPassage({remember:(kind,desc,details)=>remember(kind,details)});
  const key='tide:passage:1',saved=data.get(key);
  click('原生');click('原生');assert.equal(sent.length,1);
  assert.match(sent[0],/^voyage:[a-f0-9]{32}:0\/:78:0:20:100:0$/);
  const yard=window.tideVoyage('yard-night');
  reply(sent[1],'busy');assert.equal(await yard,'busy');assert.equal(content.inert,true);
  reply(sent[0],'exit');await flush();
  assert.match(content.innerHTML,/异常退出/);assert.equal(content.inert,false);
  const post=shell.postMessage;shell.postMessage=()=>{throw Error();};
  click('原生');await flush();assert.match(content.innerHTML,/启动失败/);shell.postMessage=post;
  for(const bad of ['1/北','0/南','0/北/','error']){
    click('原生');reply(sent.at(-1),bad);await flush();assert.equal(data.get(key),saved);
  }
  click('原生');data.set(key,'newer');reply(sent.at(-1),'0/'+solve(0));await flush();
  assert.equal(data.get(key),'newer');data.set(key,saved);
  click('原生');reply(sent.at(-1),'0/'+solve(0));reply(sent.at(-1),'0/');await flush();
  assert.match(content.innerHTML,/收进手账/);click('存');click('存');
  assert.equal(data.has(key),false);
  const entry=JSON.parse(data.get('tide:moments'))[0];
  assert.equal(entry.tripId,JSON.parse(saved).id);
  assert.equal(other('passage',{tripId:entry.tripId}),true);
  assert.deepEqual(JSON.parse(data.get('tide:moments')),[entry]);
  console.log('32 charts, mix, busy isolation, exit, retry, invalid/stale replies and journal dedup passed');
})().catch(e=>{console.error(e);process.exitCode=1;});
