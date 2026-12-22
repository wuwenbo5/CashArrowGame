// Headless Chrome CDP verification for the ArrowTrek-style Withdrawal flow.
// Needs local server on 127.0.0.1:8099 and Chrome with --remote-debugging-port=<CDP_PORT|9222>.
// Verifies: page layout, method dropdown, inline account, email validation on submit,
// 8 tiers, CashFee, CashWait + real GET game-order/goods.
// NEVER triggers game-order/submit (real order).
const fs = require('fs');
const path = require('path');

const CDP_PORT = process.env.CDP_PORT || '9222';
const BASE = 'http://127.0.0.1:' + CDP_PORT;
const PAGE = 'http://127.0.0.1:8099/index.html';
const OUT = path.resolve(__dirname, '../validation/withdraw-v2');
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
  const logLines = [];
  ws.onmessage = (ev) => {
    const msg = JSON.parse(ev.data);
    if (msg.id && pending.has(msg.id)) { pending.get(msg.id)(msg); pending.delete(msg.id); }
    else if (msg.method === 'Runtime.exceptionThrown') {
      exceptions.push(msg.params.exceptionDetails.exception && msg.params.exceptionDetails.exception.description
        ? msg.params.exceptionDetails.exception.description : msg.params.exceptionDetails.text);
    } else if (msg.method === 'Runtime.consoleAPICalled') {
      const text = msg.params.args.map((a) => (a.value !== undefined ? a.value : (a.description || ''))).join(' ');
      if (msg.params.type === 'error') exceptions.push('console.error: ' + text);
      else logLines.push(String(text));
    } else if (msg.method === 'Network.responseReceived') {
      const u = msg.params.response.url;
      if (u.includes('/api/')) apiLog.push(msg.params.response.status + ' ' + u.split('?')[0]);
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
  // unityInstance 创建早于 Unity 场景加载完成，过早 SendMessage 会被静默丢弃
  await sleep(3000);
  const invoke = (go, method, arg) => send('Runtime.evaluate', {
    expression: arg === undefined
      ? 'window.unityInstance.SendMessage("' + go + '","' + method + '")'
      : 'window.unityInstance.SendMessage("' + go + '","' + method + '",' + JSON.stringify(String(arg)) + ')',
    returnByValue: true,
  });
  const shot = async (name) => {
    const r = await send('Page.captureScreenshot', { format: 'png' });
    const buf = Buffer.from(r.result.data, 'base64');
    fs.writeFileSync(path.join(OUT, name), buf);
    console.log('SHOT ' + name);
    return buf;
  };
  const hasLog = (s) => logLines.some((l) => l.includes(s));
  const click = async (x, y) => {
    await send('Input.dispatchMouseEvent', { type: 'mouseMoved', x, y });
    await sleep(150);
    await send('Input.dispatchMouseEvent', { type: 'mousePressed', x, y, button: 'left', clickCount: 1 });
    await send('Input.dispatchMouseEvent', { type: 'mouseReleased', x, y, button: 'left', clickCount: 1 });
  };
  // 非强制更新弹窗在网络配置返回后才创建，且会吞掉点击/SendMessage；多轮关闭
  const dismissPrompt = async () => {
    await invoke('UpdatePrompt', 'TryClose');
    await sleep(400);
    await click(270, 755); // "Later"
    await sleep(400);
  };
  for (let k = 0; k < 3; k++) await dismissPrompt();
  await click(270, 600);
  await sleep(1000);

  // 1) 提现主页面（ArrowTrek 布局）——用 CheckEmail 日志确认页面真的打开了
  let pageUp = false;
  for (let k = 0; k < 4 && !pageUp; k++) {
    await invoke('GameApp', 'Withdraw');
    await sleep(900);
    await invoke('WithdrawView', 'CheckEmail', 'page-probe-' + k + '@x.com');
    await sleep(400);
    pageUp = hasLog('EMAIL_CHECK value=page-probe-' + k + '@x.com');
    if (!pageUp) await dismissPrompt();
  }
  console.log('WITHDRAW_PAGE_OPENED=' + pageUp);
  if (!pageUp) throw new Error('Withdrawal page did not open (update prompt or scene-load race)');
  const base = await shot('01-withdraw-page.png');

  // 2) 展开提现方式下拉（真实鼠标点击，需先 mouseMoved 才有 hover）
  await send('Input.dispatchMouseEvent', { type: 'mouseMoved', x: 270, y: 440 });
  await sleep(150);   // EventSystem 需要一帧处理 hover，否则 click 被吞
  await send('Input.dispatchMouseEvent', { type: 'mousePressed', x: 270, y: 440, button: 'left', clickCount: 1 });
  await send('Input.dispatchMouseEvent', { type: 'mouseReleased', x: 270, y: 440, button: 'left', clickCount: 1 });
  await sleep(600);
  const drop = await shot('02-method-dropdown.png');
  console.log('DROPDOWN_OPENED=' + !base.equals(drop));
  // 点空白收起
  await send('Input.dispatchMouseEvent', { type: 'mouseMoved', x: 500, y: 1000 });
  await sleep(150);
  await send('Input.dispatchMouseEvent', { type: 'mousePressed', x: 500, y: 1000, button: 'left', clickCount: 1 });
  await send('Input.dispatchMouseEvent', { type: 'mouseReleased', x: 500, y: 1000, button: 'left', clickCount: 1 });
  await sleep(400);

  // 3) 程序化设置：平台 / 账户 / 余额 / 档位 → 确认 → 费率页
  await invoke('WithdrawView', 'SetMethod', 'PayPal');
  await sleep(200);

  // 3a) 选中渠道后再展开下拉，检查圆角弹窗/圆角 item 与选中效果
  await send('Input.dispatchMouseEvent', { type: 'mouseMoved', x: 270, y: 440 });
  await sleep(150);
  await send('Input.dispatchMouseEvent', { type: 'mousePressed', x: 270, y: 440, button: 'left', clickCount: 1 });
  await send('Input.dispatchMouseEvent', { type: 'mouseReleased', x: 270, y: 440, button: 'left', clickCount: 1 });
  await sleep(600);
  await shot('02b-method-dropdown-selected.png');
  await send('Input.dispatchMouseEvent', { type: 'mouseMoved', x: 500, y: 1000 });
  await sleep(150);
  await send('Input.dispatchMouseEvent', { type: 'mousePressed', x: 500, y: 1000, button: 'left', clickCount: 1 });
  await send('Input.dispatchMouseEvent', { type: 'mouseReleased', x: 500, y: 1000, button: 'left', clickCount: 1 });
  await sleep(400);
  // 3b) 邮箱规则用例（与 ArrowTrek ValidateUtil.isEmail 对齐）
  const emailCases = [
    ['replica-verify@example.com', true],
    ['123@email.com', true], // 纯数字本地段是合法邮箱，不能被误判
    ['123@email.com\u200b', true], // 复制粘贴常带零宽空格，归一化后必须仍通过
    ['\uFEFF123@email.com', true], // BOM 前缀
    ['１２３＠ｅｍａｉｌ.ｃｏｍ', true], // 全角数字/＠/字母
    [' 123@email.com ', true], // 首尾空格
    ['a.b+tag@sub.example.co.uk', true],
    ['plainaddress', false],
    ['a@b', false],
    ['a@@b.com', false],
    ['a..b@example.com', false],
    ['.a@example.com', false],
    ['a@example', false],
    ['a@example.c', false],
    ['a b@example.com', false],
    ['a@-example.com', false],
    ['x'.repeat(95) + '@example.com', false], // 超过 100 字符
  ];
  for (const [v] of emailCases) await invoke('WithdrawView', 'CheckEmail', v);
  await sleep(900);
  const emailFailed = emailCases.filter(([v, want]) => !hasLog('EMAIL_CHECK value=' + v + ' valid=' + want));
  console.log('EMAIL_CASES=' + emailCases.length + ' FAILED=' + JSON.stringify(emailFailed.map(([v]) => v)));
  if (emailFailed.length) throw new Error('email regex cases failed: ' + JSON.stringify(emailFailed));

  // 3c) 提交拦截：非法邮箱 / 空邮箱必须停在提现页，且不能进入费率页
  await invoke('WithdrawView', 'SetAccount', 'bad@@example.com');
  await sleep(200);
  await invoke('WithdrawView', 'Confirm');
  await sleep(700);
  await shot('03a-email-invalid.png');
  const invalidRejected = hasLog('WITHDRAW_REJECT reason=invalid');
  console.log('INVALID_EMAIL_REJECTED=' + invalidRejected);
  if (!invalidRejected) throw new Error('invalid email was not rejected on submit');
  if (hasLog('WITHDRAW_ACCEPT')) throw new Error('accepted before invalid email was fixed');
  // 页面还在：WithdrawView 仍能响应 SendMessage（打一条状态日志）
  await invoke('WithdrawView', 'CheckEmail', 'still-on-page@example.com');
  await sleep(400);
  if (!hasLog('EMAIL_CHECK value=still-on-page@example.com valid=true'))
    throw new Error('WithdrawView page was destroyed by the validation notice');

  await invoke('WithdrawView', 'SetAccount', '');
  await sleep(200);
  await invoke('WithdrawView', 'Confirm');
  await sleep(600);
  const emptyRejected = hasLog('WITHDRAW_REJECT reason=empty');
  console.log('EMPTY_EMAIL_REJECTED=' + emptyRejected);
  if (!emptyRejected) throw new Error('empty email was not rejected on submit');

  // 3d) 余额不足与邮箱无关：合法邮箱 + 余额 0 应被 balance 拦住，而不是 invalid
  const invalidBefore = logLines.filter((l) => l.includes('WITHDRAW_REJECT reason=invalid')).length;
  await invoke('WithdrawView', 'SetAccount', '123@email.com');
  await invoke('WithdrawView', 'SetBalance', '0');
  await sleep(300);
  await invoke('WithdrawView', 'Confirm');
  await sleep(600);
  const balanceRejected = hasLog('WITHDRAW_REJECT reason=balance');
  console.log('BALANCE_REJECTED=' + balanceRejected);
  if (!balanceRejected) throw new Error('insufficient balance was not rejected');
  if (logLines.filter((l) => l.includes('WITHDRAW_REJECT reason=invalid')).length !== invalidBefore)
    throw new Error('valid email 123@email.com was misjudged as invalid');

  // 3e) 真实场景回归：肉眼是 123@email.com、实际夹带零宽空格的粘贴值，提交必须走到费率页
  const acceptBefore = logLines.filter((l) => l.includes('WITHDRAW_ACCEPT')).length;
  const invalidBeforeAccept = logLines.filter((l) => l.includes('WITHDRAW_REJECT reason=invalid')).length;
  await invoke('WithdrawView', 'SetAccount', '123@email.com\u200b');
  await sleep(200);
  await invoke('WithdrawView', 'SetBalance', '2000');
  await sleep(200);
  await invoke('WithdrawView', 'ChooseTier', '1000');
  await sleep(300);
  await shot('03-withdraw-filled.png');
  await invoke('WithdrawView', 'Confirm');
  await sleep(1200);
  await shot('04-cash-fee.png');
  const validAccepted = hasLog('WITHDRAW_ACCEPT email_validated=true')
    && logLines.filter((l) => l.includes('WITHDRAW_ACCEPT')).length > acceptBefore;
  const normalized = hasLog('EMAIL_NORMALIZED');
  console.log('VALID_EMAIL_ACCEPTED=' + validAccepted + ' EMAIL_NORMALIZED=' + normalized);
  if (!validAccepted) throw new Error('valid email did not pass submit validation');
  if (!normalized) throw new Error('invisible characters were not normalized before validation');
  if (logLines.filter((l) => l.includes('WITHDRAW_REJECT reason=invalid')).length !== invalidBeforeAccept)
    throw new Error('123@email.com with invisible chars was rejected as invalid');

  // 4) OK → 等待支付页（真实 3-1 商品接口）
  await invoke('WithdrawFeeView', 'Next');
  console.log('waiting for game-order/goods...');
  await sleep(7000);
  await shot('05-cash-wait.png');

  console.log('VALIDATION_LOG=' + JSON.stringify(
    logLines.filter((l) => l.includes('EMAIL_CHECK') || l.includes('EMAIL_NORMALIZED') || l.includes('WITHDRAW_'))));
  console.log('API_LOG=' + JSON.stringify(apiLog));
  console.log('EXCEPTIONS=' + JSON.stringify(exceptions));
  ws.close();
  if (exceptions.length) process.exitCode = 1;
}

main().catch((e) => { console.error(e); process.exit(1); });
