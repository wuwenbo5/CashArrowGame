// Headless Chrome CDP verification for the final WebGL build.
// Needs a running local server on 127.0.0.1:8099 and a Chrome with --remote-debugging-port=9222.
const fs = require('fs');
const path = require('path');

const BASE = 'http://127.0.0.1:9222';
const PAGE = 'http://127.0.0.1:8099/index.html';
const OUT = path.resolve(__dirname, '../validation/withdraw');
const OUT_SUPPORT = path.resolve(__dirname, '../validation/support');

const sleep = (ms) => new Promise((r) => setTimeout(r, ms));

async function main() {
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
  ws.onmessage = (ev) => {
    const msg = JSON.parse(ev.data);
    if (msg.id && pending.has(msg.id)) { pending.get(msg.id)(msg); pending.delete(msg.id); }
    else if (msg.method === 'Runtime.exceptionThrown') {
      exceptions.push(msg.params.exceptionDetails.exception && msg.params.exceptionDetails.exception.description
        ? msg.params.exceptionDetails.exception.description : msg.params.exceptionDetails.text);
    } else if (msg.method === 'Runtime.consoleAPICalled' && msg.params.type === 'error') {
      exceptions.push('console.error: ' + msg.params.args.map((a) => a.value || a.description || '').join(' '));
    }
  };
  const send = (method, params = {}) => new Promise((res) => {
    const i = ++id; pending.set(i, res); ws.send(JSON.stringify({ id: i, method, params }));
  });

  await send('Page.enable');
  await send('Runtime.enable');
  // WebGL build reads privacy consent from localStorage before gameplay starts.
  // Pre-accept it so the privacy gate does not block gameplay initialization.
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
  // Web Audio requires a real user gesture before AudioSource.Play works in a
  // headless browser. Dispatch a real canvas click to unlock the audio context.
  await send('Input.dispatchMouseEvent', { type: 'mousePressed', x: 270, y: 600, button: 'left', clickCount: 1 });
  await send('Input.dispatchMouseEvent', { type: 'mouseReleased', x: 270, y: 600, button: 'left', clickCount: 1 });
  await sleep(600);

  console.log('UNITY_READY=' + ready);
  if (!ready) {
    const diag = await send('Runtime.evaluate', {
      expression: "document.getElementById('error') ? document.getElementById('error').textContent : 'no error box'; 'progress=' + (document.querySelector('progress') ? document.querySelector('progress').value : 'n/a')",
      returnByValue: true,
    });
    console.log('DIAG=' + JSON.stringify(diag.result && diag.result.result ? diag.result.result.value : diag));
    console.log('EXCEPTIONS=' + JSON.stringify(exceptions));
    throw new Error('unityInstance not ready');
  }
  await sleep(1500);

  const invoke = (method) => send('Runtime.evaluate', {
    expression: 'window.unityInstance.SendMessage("GameApp","' + method + '")', returnByValue: true,
  });
  const shot = async (name, dir = OUT) => {
    fs.mkdirSync(dir, { recursive: true });
    const r = await send('Page.captureScreenshot', { format: 'png' });
    const buf = Buffer.from(r.result.data, 'base64');
    fs.writeFileSync(path.join(dir, name), buf);
    console.log('SHOT ' + name);
    return buf;
  };
  // Unity's EventSystem needs a hover (mouseMoved) before press/release,
  // otherwise the click is swallowed and no UI callback fires.
  const click = async (x, y) => {
    await send('Input.dispatchMouseEvent', { type: 'mouseMoved', x, y });
    await send('Input.dispatchMouseEvent', { type: 'mousePressed', x, y, button: 'left', clickCount: 1 });
    await send('Input.dispatchMouseEvent', { type: 'mouseReleased', x, y, button: 'left', clickCount: 1 });
  };

  console.log('send Withdraw:', JSON.stringify(await invoke('Withdraw')));
  await sleep(1200);
  await shot('final-web-withdraw.png');

  console.log('send EnterAccount:', JSON.stringify(await invoke('EnterAccount')));
  await sleep(1200);
  await shot('final-web-account.png');

  // Support is a full-screen page (not a modal): open it, then navigate back
  // via the header back button and assert the screen actually changed.
  console.log('send Withdraw:', JSON.stringify(await invoke('Withdraw')));
  await sleep(1000);
  const before = await shot('01-withdraw-with-support.png', OUT_SUPPORT);
  console.log('send Support:', JSON.stringify(await invoke('Support')));
  await sleep(1200);
  const support = await shot('02-support-page.png', OUT_SUPPORT);
  await click(39, 120);
  await sleep(1200);
  const back = await shot('05-back-to-withdraw.png', OUT_SUPPORT);
  console.log('PAGE_CHANGED=' + !before.equals(support));
  console.log('BACK_WORKED=' + !support.equals(back));
  if (support.equals(back)) throw new Error('Support back button did not navigate to Withdrawal');

  console.log('EXCEPTIONS=' + JSON.stringify(exceptions));
  ws.close();
}

main().catch((e) => { console.error(e); process.exit(1); });
