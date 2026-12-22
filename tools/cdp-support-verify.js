// Headless Chrome CDP verification for the Support page + real submit API.
// Needs a running local server on 127.0.0.1:8099 and Chrome with --remote-debugging-port=9222.
const fs = require('fs');
const path = require('path');

const BASE = 'http://127.0.0.1:9222';
const PAGE = 'http://127.0.0.1:8099/index.html';
const OUT = path.resolve(__dirname, '../validation/support');
const sleep = (ms) => new Promise((r) => setTimeout(r, ms));

async function main() {
  fs.mkdirSync(OUT, { recursive: true });
  let ver;
  for (let i = 0; i < 30; i++) {
    try { ver = await (await fetch(BASE + '/json/version')).json(); break; } catch (e) { await sleep(500); }
  }
  if (!ver) throw new Error('CDP devtools not ready on 9222');

  const target = await (await fetch(BASE + '/json/new?' + encodeURIComponent(PAGE), { method: 'PUT' })).json();
  const ws = new WebSocket(target.webSocketDebuggerUrl);
  await new Promise((res, rej) => { ws.onopen = res; ws.onerror = rej; });

  let id = 0;
  const pending = new Map();
  const exceptions = [];
  const apiLog = [];
  ws.onmessage = (ev) => {
    const msg = JSON.parse(ev.data);
    if (msg.id && pending.has(msg.id)) { pending.get(msg.id)(msg); pending.delete(msg.id); }
    else if (msg.method === 'Runtime.exceptionThrown') {
      exceptions.push(msg.params.exceptionDetails.exception && msg.params.exceptionDetails.exception.description
        ? msg.params.exceptionDetails.exception.description : msg.params.exceptionDetails.text);
    } else if (msg.method === 'Runtime.consoleAPICalled' && msg.params.type === 'error') {
      exceptions.push('console.error: ' + msg.params.args.map((a) => a.value || a.description || '').join(' '));
    } else if (msg.method === 'Network.responseReceived') {
      const u = msg.params.response.url;
      if (u.includes('/api/')) apiLog.push(msg.params.response.status + ' ' + u);
    }
  };
  const send = (method, params = {}) => new Promise((res) => {
    const i = ++id; pending.set(i, res); ws.send(JSON.stringify({ id: i, method, params }));
  });

  await send('Page.enable');
  await send('Runtime.enable');
  await send('Network.enable');
  await send('Page.addScriptToEvaluateOnNewDocument', {
    source: "try { window.localStorage.setItem('ArrowReplica.privacy_agreed', '1'); } catch (e) {}",
  });
  await send('Page.navigate', { url: PAGE });

  let ready = false;
  for (let i = 0; i < 90; i++) {
    const r = await send('Runtime.evaluate', {
      expression: '!!window.unityInstance && !!window.unityInstance.SendMessage', returnByValue: true,
    });
    if (r.result && r.result.result && r.result.result.value) { ready = true; break; }
    await sleep(1000);
  }
  console.log('UNITY_READY=' + ready);
  if (!ready) { console.log('EXCEPTIONS=' + JSON.stringify(exceptions)); throw new Error('unityInstance not ready'); }
  await send('Input.dispatchMouseEvent', { type: 'mousePressed', x: 270, y: 600, button: 'left', clickCount: 1 });
  await send('Input.dispatchMouseEvent', { type: 'mouseReleased', x: 270, y: 600, button: 'left', clickCount: 1 });
  await sleep(1200);

  const invoke = (go, method, arg) => send('Runtime.evaluate', {
    expression: arg === undefined
      ? 'window.unityInstance.SendMessage("' + go + '","' + method + '")'
      : 'window.unityInstance.SendMessage("' + go + '","' + method + '",' + JSON.stringify(arg) + ')',
    returnByValue: true,
  });
  const shot = async (name) => {
    const r = await send('Page.captureScreenshot', { format: 'png' });
    fs.writeFileSync(path.join(OUT, name), Buffer.from(r.result.data, 'base64'));
    console.log('SHOT ' + name);
  };

  // 1) 提现页 + Support 入口
  invoke('GameApp', 'Withdraw');
  await sleep(1000);
  await shot('01-withdraw-with-support.png');

  // 2) 打开 Support 页
  invoke('GameApp', 'Support');
  await sleep(1200);
  await shot('02-support-page.png');

  // 3) 填写并提交（真实接口）
  invoke('SupportView', 'SetEmail', 'unity-replica-probe@example.com');
  await sleep(300);
  invoke('SupportView', 'SetFeedback', 'Support page verification from Unity WebGL replica.');
  await sleep(300);
  await shot('03-support-filled.png');

  invoke('SupportView', 'Submit');
  console.log('submitted, waiting for API...');
  await sleep(6000);
  await shot('04-support-submitted.png');

  console.log('API_LOG=' + JSON.stringify(apiLog));
  console.log('EXCEPTIONS=' + JSON.stringify(exceptions));
  ws.close();
}

main().catch((e) => { console.error(e); process.exit(1); });
