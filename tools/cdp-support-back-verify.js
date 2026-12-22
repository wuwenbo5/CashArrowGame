// Small CDP check: Support page uses the new purple rounded back button.
// Needs Chrome --remote-debugging-port=9222 and the local server on 8099.
const fs = require('fs'); const path = require('path');
const BASE='http://127.0.0.1:9222', PAGE='http://127.0.0.1:8099/index.html';
const OUT=path.resolve(__dirname,'../validation/withdraw-back-button');
const sleep=(ms)=>new Promise(r=>setTimeout(r,ms));
(async()=>{
  const target=await (await fetch(BASE+'/json/new?'+encodeURIComponent(PAGE),{method:'PUT'})).json();
  const ws=new WebSocket(target.webSocketDebuggerUrl); await new Promise((r,j)=>{ws.onopen=r;ws.onerror=j;});
  let id=0; const pending=new Map(); const exceptions=[];
  ws.onmessage=(ev)=>{const m=JSON.parse(ev.data);if(m.id&&pending.has(m.id)){pending.get(m.id)(m);pending.delete(m.id);}else if(m.method==='Runtime.exceptionThrown')exceptions.push(m.params.exceptionDetails.text);else if(m.method==='Runtime.consoleAPICalled'&&m.params.type==='error')exceptions.push('console.error '+m.params.args.map(a=>a.value||a.description||'').join(' '));};
  const send=(method,params={})=>new Promise(res=>{const i=++id;pending.set(i,res);ws.send(JSON.stringify({id:i,method,params}));});
  await send('Page.enable'); await send('Runtime.enable');
  await send('Page.addScriptToEvaluateOnNewDocument',{source:"try{localStorage.setItem('ArrowReplica.privacy_agreed','1');}catch(e){}"});
  await send('Emulation.setDeviceMetricsOverride',{width:540,height:1200,deviceScaleFactor:1,mobile:false});
  await send('Page.navigate',{url:PAGE});
  let ready=false; for(let i=0;i<120;i++){const r=await send('Runtime.evaluate',{expression:'!!window.unityInstance && !!window.unityInstance.SendMessage',returnByValue:true}); if(r.result&&r.result.result&&r.result.result.value){ready=true;break;} await sleep(1000);}
  if(!ready) throw new Error('unityInstance not ready');
  await sleep(3000);
  const ev=async(expr)=>send('Runtime.evaluate',{expression:expr,returnByValue:true});
  await ev('window.unityInstance.SendMessage("UpdatePrompt","TryClose")'); await sleep(600);
  await ev('window.unityInstance.SendMessage("GameApp","Withdraw")'); await sleep(800);
  await ev('window.unityInstance.SendMessage("GameApp","Support")'); await sleep(1000);
  const shot=await send('Page.captureScreenshot',{format:'png'}); fs.writeFileSync(path.join(OUT,'support-after.png'),Buffer.from(shot.result.data,'base64'));
  console.log('support-after.png saved; EXCEPTIONS='+JSON.stringify(exceptions));
  fs.writeFileSync(path.join(OUT,'support-exceptions.txt'),exceptions.join('\n'));
  ws.close(); await fetch(BASE+'/json/close/'+target.id).catch(()=>{});
})().catch(e=>{console.error(e);process.exit(1);});
