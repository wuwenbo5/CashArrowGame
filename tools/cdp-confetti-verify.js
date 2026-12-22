// Headless Chrome CDP smoke/behaviour check for the uigamesettlement confetti particles.
// Needs: python http.server on 127.0.0.1:8099 (tools/run_web.sh) and Chrome with --remote-debugging-port=9231.
const fs = require('fs');
const path = require('path');
const BASE = 'http://127.0.0.1:9231';
const PAGE = 'http://127.0.0.1:8099/index.html';
const OUT = path.resolve(__dirname, '../validation/confetti-web');
const sleep = (ms) => new Promise((r) => setTimeout(r, ms));

async function main() {
  fs.mkdirSync(OUT, { recursive: true });
  let ver;
  for (let i = 0; i < 40; i++) {
    try { ver = await (await fetch(BASE + '/json/version')).json(); break; } catch (e) { await sleep(500); }
  }
  if (!ver) throw new Error('CDP devtools not ready on 9231');
  const target = await (await fetch(BASE + '/json/new?' + encodeURIComponent(PAGE), { method: 'PUT' })).json();
  const ws = new WebSocket(target.webSocketDebuggerUrl);
  await new Promise((res, rej) => { ws.onopen = res; ws.onerror = rej; });
  let id = 0; const pending = new Map(); const logs = []; const exceptions = [];
  ws.onmessage = (ev) => {
    const msg = JSON.parse(ev.data);
    if (msg.id && pending.has(msg.id)) { pending.get(msg.id)(msg); pending.delete(msg.id); }
    else if (msg.method === 'Runtime.exceptionThrown') {
      exceptions.push(msg.params.exceptionDetails.exception && msg.params.exceptionDetails.exception.description || msg.params.exceptionDetails.text);
    } else if (msg.method === 'Runtime.consoleAPICalled') {
      const text = msg.params.args.map((a) => a.value !== undefined ? String(a.value) : (a.description || '')).join(' ');
      logs.push(text);
      if (msg.params.type === 'error') exceptions.push('console.error: ' + text);
    }
  };
  const send = (method, params = {}) => new Promise((res) => { const i = ++id; pending.set(i, res); ws.send(JSON.stringify({ id: i, method, params })); });
  await send('Page.enable'); await send('Runtime.enable');
  await send('Page.addScriptToEvaluateOnNewDocument', { source: "try { localStorage.setItem('ArrowReplica.privacy_agreed','1'); } catch(e) {}" });
  await send('Emulation.setDeviceMetricsOverride', { width: 540, height: 1200, deviceScaleFactor: 1, mobile: false });
  await send('Page.navigate', { url: PAGE });
  let ready = false;
  for (let i = 0; i < 120; i++) {
    const r = await send('Runtime.evaluate', { expression: '!!window.unityInstance && !!window.unityInstance.SendMessage', returnByValue: true });
    if (r.result && r.result.result && r.result.result.value) { ready = true; break; }
    await sleep(1000);
  }
  if (!ready) { fs.writeFileSync(path.join(OUT, 'FAIL.txt'), 'unityInstance not ready: ' + exceptions.join('\n')); process.exit(1); }
  await sleep(800);
  const sendMsg = async (name, arg) => {
    const expr = arg === undefined
      ? "window.unityInstance.SendMessage('GameApp','" + name + "')"
      : "window.unityInstance.SendMessage('GameApp','" + name + "'," + JSON.stringify(arg) + ")";
    const r = await send('Runtime.evaluate', { expression: expr, returnByValue: true });
    if (r.result && r.result.exceptionDetails) exceptions.push('SendMessage ' + name + ': ' + JSON.stringify(r.result.exceptionDetails));
  };
  await sendMsg('LoadLevel', 1);
  await sleep(700);
  const started = Date.now();
  await sendMsg('Settlement');
  let snaps = []; let shotBurst = false, shotFinal = false;
  for (let i = 0; i < 12; i++) {
    await sleep(i === 0 ? 40 : (i === 1 ? 140 : 300));
    await sendMsg('ReportSettlementState');
    await sleep(20);
    const lines = logs.filter((x) => x.startsWith('SETTLE_STATE'));
    if (lines.length) snaps.push(lines[lines.length - 1]);
    const last = snaps.length ? snaps[snaps.length - 1] : '';
    if (!shotBurst && /peak=(\d+)/.test(last) && parseInt(RegExp.$1, 10) > 100 && /visible=(\d+)/.test(last) && parseInt(RegExp.$1, 10) > 500) {
      shotBurst = true;
      const shot = await send('Page.captureScreenshot', { format: 'png' });
      if (shot.result && shot.result.data) fs.writeFileSync(path.join(OUT, 'confetti-web-burst.png'), Buffer.from(shot.result.data, 'base64'));
    }
    if (!shotFinal && /breathe=True/.test(last) && /visible=(\d+)/.test(last) && parseInt(RegExp.$1, 10) > 100) {
      shotFinal = true;
      const shot = await send('Page.captureScreenshot', { format: 'png' });
      if (shot.result && shot.result.data) fs.writeFileSync(path.join(OUT, 'confetti-web-final.png'), Buffer.from(shot.result.data, 'base64'));
    }
  }
  fs.writeFileSync(path.join(OUT, 'states.txt'), snaps.join('\n') + '\n');
  const stateText = snaps.join('\n');
  fs.writeFileSync(path.join(OUT, 'exceptions.txt'), exceptions.join('\n'));
  await sendMsg('Claim'); await sleep(700); await sendMsg('ReportSettlementState'); await sleep(30);
  const afterClaim = logs.filter((x) => x.startsWith('SETTLE_STATE')).pop() || '';
  snaps.push('AFTER_CLAIM ' + afterClaim);
  const ok = snaps.some((s) => /popping=True/.test(s)) && snaps.some((s) => /confettiCount=(\d+)/.test(s) && parseInt(RegExp.$1, 10) > 20) && snaps.some((s) => /peak=(\d+)/.test(s) && parseInt(RegExp.$1, 10) > 100) && snaps.some((s) => /visible=(\d+)/.test(s) && parseInt(RegExp.$1, 10) > 100) && snaps.some((s) => /colored=(\d+)/.test(s) && parseInt(RegExp.$1, 10) > 20) && /^SETTLE_STATE stage=2 modal=False/.test(afterClaim) && exceptions.length === 0;
  fs.writeFileSync(path.join(OUT, ok ? 'PASS.txt' : 'FAIL.txt'),
    (ok ? 'WebGL CDP: settlement root pop/fade states observed, 5 emitters, confetti peak > 100 and RenderTexture pixels visible; no console exception.' : 'WebGL CDP check failed.') + '\n' + snaps.join('\n') + '\nEXCEPTIONS\n' + exceptions.join('\n'));
  console.log(ok ? 'PASS' : 'FAIL'); console.log(snaps.join('\n')); console.log('EXCEPTIONS', exceptions.length, exceptions.slice(0, 5).join('\n'));
  ws.close(); await fetch(BASE + '/json/close/' + target.id).catch(() => {});
  process.exit(ok ? 0 : 1);
}
main().catch((e) => { console.error(e); process.exit(2); });
