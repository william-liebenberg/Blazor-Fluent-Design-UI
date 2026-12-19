// Captures full-page screenshots of the demo gallery for the README. No npm dependencies (Node 22+, Edge or Chrome).
// Usage: start the demo, then `node scripts/capture-screenshots.mjs [baseUrl]` (default http://localhost:56292).
// Set BROWSER_PATH to use a specific Chromium-based browser. Images are written to docs/images.
import { spawn } from 'node:child_process';
import { existsSync, mkdirSync, mkdtempSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

const base = new URL(process.argv[2] ?? 'http://localhost:56292/');
const page = new URL('components', base).href;
const out = join(dirname(fileURLToPath(import.meta.url)), '..', 'docs', 'images');
const port = 9339;
const shots = [
  { file: 'components-light.webp', width: 1440, height: 900, scale: 1, dark: false },
  { file: 'components-dark.webp', width: 1440, height: 900, scale: 1, dark: true },
  { file: 'components-mobile-light.webp', width: 390, height: 844, scale: 2, dark: false, mobile: true },
  { file: 'components-mobile-dark.webp', width: 390, height: 844, scale: 2, dark: true, mobile: true },
];

const browserPath = process.env.BROWSER_PATH ?? [
  'C:\\Program Files (x86)\\Microsoft\\Edge\\Application\\msedge.exe',
  'C:\\Program Files\\Microsoft\\Edge\\Application\\msedge.exe',
  'C:\\Program Files\\Google\\Chrome\\Application\\chrome.exe',
  '/Applications/Google Chrome.app/Contents/MacOS/Google Chrome',
  '/Applications/Microsoft Edge.app/Contents/MacOS/Microsoft Edge',
  '/usr/bin/google-chrome', '/usr/bin/chromium', '/usr/bin/microsoft-edge',
].find(existsSync);
if (!browserPath) throw new Error('No Edge or Chrome found; set BROWSER_PATH.');

const sleep = ms => new Promise(r => setTimeout(r, ms));
const profile = mkdtempSync(join(tmpdir(), 'fw-shots-'));
const browser = spawn(browserPath, ['--headless=new', `--remote-debugging-port=${port}`, `--user-data-dir=${profile}`, '--no-first-run', '--hide-scrollbars', 'about:blank'], { stdio: 'ignore' });

// The page fills the whole capture, so pin the viewport-relative parts to the emulated viewport: the sticky sidebar, the calendar scroller
// and the fixed ambient glows (repeated once per screen so every part of the page looks as it does when scrolled into view).
function captureCss(vw, vh) {
  const vmax = Math.max(vw, vh), pages = Math.ceil(document.documentElement.scrollHeight / vh) + 1;
  const glow = (token, rx, ry, x, y) => Array.from({ length: pages }, (_, i) =>
    `radial-gradient(${rx * vmax / 100}px ${ry * vmax / 100}px at ${x}% ${(i + y / 100) * vh}px,var(${token}),transparent 70%)`);
  return `.workspace::before,.workspace::after{inset:0}
.workspace::before{background:${[...glow('--fw-g1', 42, 36, 16, 18), ...glow('--fw-g2', 38, 34, 86, 82)].join(',')}}
.workspace::after{background:${[...glow('--fw-g3', 30, 26, 80, 14), ...glow('--fw-g4', 34, 30, 22, 88)].join(',')}}
@media (min-width:901px){.workspace .sidebar{height:${vh - 40}px}}
@media (min-width:601px) and (max-width:900px){.workspace .sidebar{height:${vh - 24}px}}
.workspace .fw-cal-scroll{max-height:${Math.min(Math.round(vh * .72), 760)}px}`;
}

let ws;
try {
  let targets;
  for (let i = 0; i < 50 && !targets; i++) { try { targets = await (await fetch(`http://127.0.0.1:${port}/json/list`)).json(); } catch { await sleep(200); } }
  ws = new WebSocket(targets.find(t => t.type === 'page').webSocketDebuggerUrl);
  await new Promise((resolve, reject) => { ws.onopen = resolve; ws.onerror = reject; });
  let id = 0; const pending = new Map(); const errors = [];
  ws.onmessage = e => {
    const m = JSON.parse(e.data);
    if (m.id && pending.has(m.id)) { pending.get(m.id)(m); pending.delete(m.id); }
    if (m.method === 'Runtime.exceptionThrown') errors.push(m.params.exceptionDetails.exception?.description ?? m.params.exceptionDetails.text);
  };
  const send = (method, params = {}) => new Promise((resolve, reject) => {
    const i = ++id; pending.set(i, m => m.error ? reject(new Error(`${method}: ${m.error.message}`)) : resolve(m.result));
    ws.send(JSON.stringify({ id: i, method, params }));
  });
  const evaluate = async expression => (await send('Runtime.evaluate', { expression, returnByValue: true, awaitPromise: true })).result.value;
  await send('Runtime.enable'); await send('Page.enable'); await send('Network.enable');
  // Reduced motion shows every chart and card in its final state and stops the ambient drift, so captures are deterministic.
  await send('Emulation.setEmulatedMedia', { features: [{ name: 'prefers-reduced-motion', value: 'reduce' }] });
  mkdirSync(out, { recursive: true });

  for (const shot of shots) {
    await send('Storage.clearDataForOrigin', { origin: base.origin, storageTypes: 'all' });
    await send('Network.clearBrowserCookies');
    await send('Network.setCookie', { name: 'fluent-workspace-theme', value: shot.dark ? '1.1.aurora' : '0.0.aurora', url: base.href });
    const metrics = { width: shot.width, height: shot.height, deviceScaleFactor: shot.scale, mobile: !!shot.mobile };
    await send('Emulation.setDeviceMetricsOverride', metrics);
    await send('Page.navigate', { url: page });
    for (let i = 0; i < 100 && !await evaluate(`!!document.querySelector('.workspace.fw-motion')`); i++) await sleep(200);
    await evaluate('document.fonts.ready.then(() => true)');
    await sleep(2000);
    await evaluate(`(() => { const s = document.createElement('style'); s.textContent = (${captureCss})(${shot.width}, ${shot.height}); document.head.append(s); return true; })()`);
    const height = await evaluate('Math.ceil(document.documentElement.scrollHeight)');
    await send('Emulation.setDeviceMetricsOverride', { ...metrics, height });
    await sleep(800);
    const check = await evaluate(`({ theme: document.querySelector('.workspace').className.replace(/fw-ts-\\w+/, '').replace(/\\s+/g, ' ').trim(),
      overflowX: document.documentElement.scrollWidth - document.documentElement.clientWidth, height: document.documentElement.scrollHeight })`);
    const { data } = await send('Page.captureScreenshot', { format: 'webp', quality: 88 });
    writeFileSync(join(out, shot.file), Buffer.from(data, 'base64'));
    console.log(`${shot.file}: ${shot.width}x${check.height} css px, ${check.theme}, horizontal overflow ${check.overflowX}px, ${Math.round(data.length * .75 / 1024)} KB`);
  }
  if (errors.length) console.log('Page errors:', errors);
} finally {
  ws?.close();
  browser.kill();
  await sleep(500);
  try { rmSync(profile, { recursive: true, force: true }); } catch { /* the browser may still hold the profile briefly */ }
}
