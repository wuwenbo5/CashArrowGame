// Focused CDP check for the top/bottom WithdrawWaitView layout (color-only panels, SP_SUBMIT green Pay button).
// Loads the real game, goes Withdraw -> Fee -> Wait via the normal public entry methods,
// waits for the real game-order/goods response, then captures validation/withdraw-v2/05-cash-wait.png.
const fs=require('fs'), path=require('path');
const BASE='http://127.0.0.1:9222', PAGE='http://127.0.0.1:8099/index.html';
const OUT=path.resolve(__dirname,'../validation/withdraw-v2');
const sleep=ms=>new Promise(r=>setTimeout(r,ms));
(async()=>{
  const target=await (await fetch(BASE+'/json/new?'+encodeURIComponent(PAGE),{method:'PUT'})).json();
  const ws=new WebSocket(target.webSocketDebuggerUrl); await new Promise((r,j)=>{ws.onopen=r;ws.onerror=j;});
  let id=0; const pending=new Map(), exceptions=[], logs=[], api=[], goodsReq=[], submitReq=[];
  ws.onmessage=ev=>{const m=JSON.parse(ev.data);
    if(m.id&&pending.has(m.id)){pending.get(m.id)(m);pending.delete(m.id);}
    else if(m.method==='Runtime.exceptionThrown')exceptions.push(m.params.exceptionDetails.exception?.description||m.params.exceptionDetails.text);
    else if(m.method==='Runtime.consoleAPICalled'){const t=m.params.args.map(a=>a.value??a.description??'').join(' '); logs.push(t); if(m.params.type==='error')exceptions.push('console.error '+t);}
    else if(m.method==='Network.responseReceived'&&m.params.response.url.includes('/api/')){api.push(m.params.response.status+' '+m.params.response.url.split('?')[0]); if(m.params.response.url.includes('game-order/goods')) goodsReq.push(m.params.requestId); if(m.params.response.url.includes('game-order/submit')) submitReq.push(m.params.requestId);}
  };
  const send=(method,params={})=>new Promise(res=>{const i=++id;pending.set(i,res);ws.send(JSON.stringify({id:i,method,params}));});
  const evaljs=expr=>send('Runtime.evaluate',{expression:expr,returnByValue:true});
  const invoke=(go,method,arg)=>evaljs(arg===undefined?`window.unityInstance.SendMessage("${go}","${method}")`:`window.unityInstance.SendMessage("${go}","${method}",${JSON.stringify(String(arg))})`);
  const shot=async name=>{const r=await send('Page.captureScreenshot',{format:'png'});fs.writeFileSync(path.join(OUT,name),Buffer.from(r.result.data,'base64'));console.log('SHOT '+name);};
  await send('Page.enable');await send('Runtime.enable');await send('Network.enable');await send('Network.setCacheDisabled',{cacheDisabled:true});
  await send('Page.addScriptToEvaluateOnNewDocument',{source:"try{localStorage.setItem('ArrowReplica.privacy_agreed','1');}catch(e){}"});
  await send('Page.navigate',{url:PAGE});
  let ready=false; for(let i=0;i<120;i++){const r=await evaljs('!!window.unityInstance && !!window.unityInstance.SendMessage'); if(r.result?.result?.value){ready=true;break;} await sleep(1000);}
  console.log('UNITY_READY='+ready); if(!ready)throw new Error('unity not ready: '+JSON.stringify(exceptions).slice(0,500));
  await sleep(3000);
  await evaljs('window.unityInstance.SendMessage("UpdatePrompt","TryClose")'); await sleep(600);
  await invoke('GameApp','Withdraw'); await sleep(1000);
  await invoke('WithdrawView','SetMethod','PayPal'); await sleep(200);
  await invoke('WithdrawView','SetAccount','replica-verify@example.com'); await sleep(200);
  await invoke('WithdrawView','SetBalance','2000'); await sleep(200);
  await invoke('WithdrawView','ChooseTier','1000'); await sleep(300);
  await invoke('WithdrawView','Confirm'); await sleep(1200);
  await shot('04-cash-fee.png');
  await invoke('WithdrawFeeView','Next');
  console.log('waiting for game-order/goods...');
  for(let i=0;i<30;i++){await sleep(500); if(logs.some(l=>l.includes('[WithdrawWait] goods ok'))||logs.some(l=>l.includes('goods failed')))break;}
  await sleep(600); await shot('05-cash-wait.png');
  const goodsBodies=[]; for(const rid of [...new Set(goodsReq)]){const rb=await send('Network.getResponseBody',{requestId:rid}); if(rb.result&&rb.result.body)goodsBodies.push(rb.result.body);}
  fs.writeFileSync(path.join(OUT,'wait-page-goods-response.json'),goodsBodies.join('\n')); console.log('GOODS_BODY='+JSON.stringify(goodsBodies).slice(0,1000));
  // Real Pay Now: this is the first run that actually calls game-order/submit (with the test account).
  await invoke('WithdrawWaitView','Pay'); console.log('PAY_CLICKED');
  for(let i=0;i<60;i++){await sleep(500); if(logs.some(l=>l.includes('order created'))||logs.some(l=>l.includes('submit failed')))break;}
  await sleep(1200); await shot('06-pay-submitted.png');
  const submitBodies=[]; for(const rid of [...new Set(submitReq)]){const rb=await send('Network.getResponseBody',{requestId:rid}); if(rb.result&&rb.result.body)submitBodies.push(rb.result.body);}
  fs.writeFileSync(path.join(OUT,'wait-pay-submit-response.json'),submitBodies.join('\n'));
  console.log('SUBMIT_BODY='+JSON.stringify(submitBodies).slice(0,1800));
  console.log('PAY_LOG='+JSON.stringify(logs.filter(l=>l.includes('WithdrawWait'))));
  fs.writeFileSync(path.join(OUT,'wait-pay-verify.txt'),'PAY_CLICKED=true\nPAY_LOG='+JSON.stringify(logs.filter(l=>l.includes('WithdrawWait')))+'\nSUBMIT_BODY='+JSON.stringify(submitBodies)+'\nAPI_LOG='+JSON.stringify(api)+'\nEXCEPTIONS='+JSON.stringify(exceptions)+'\n');
  console.log('WAIT_LOG='+JSON.stringify(logs.filter(l=>l.includes('WithdrawWait'))));
  console.log('API_LOG='+JSON.stringify(api));
  console.log('EXCEPTIONS='+JSON.stringify(exceptions));
  fs.writeFileSync(path.join(OUT,'wait-page-verify.txt'),
    'UNITY_READY='+ready+'\nWAIT_LOG='+JSON.stringify(logs.filter(l=>l.includes('WithdrawWait')))+'\nAPI_LOG='+JSON.stringify(api)+'\nEXCEPTIONS='+JSON.stringify(exceptions)+'\n');
  ws.close(); await fetch(BASE+'/json/close/'+target.id).catch(()=>{});
  if(exceptions.length)process.exitCode=1;
})().catch(e=>{console.error(e);process.exit(1);});
