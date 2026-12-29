// Runs wwwroot/js/rum.js in Node with a stub browser (no browser, no server).
// Usage: node DineBook.Web.Admin/tools/test-rum.js
// Runs wwwroot/js/rum.js in Node with a small stub browser. Checks behaviour, not the browser's own metrics.
const fs = require('fs');
const path = require('path');
const vm = require('vm');
const assert = require('assert');

function makeEnv({ rate = '1', route = '/Restaurants/Index', dnt = null, hasBody = true, width = 1280, failFetch = false, observers = false, random = null } = {}) {
  const listeners = {};
  const sent = [];
  const fetches = [];
  let fetchImpl = null;
  const body = hasBody ? {
    hasAttribute: (n) => n === 'data-rum-rate',
    getAttribute: (n) => (n === 'data-rum-rate' ? rate : n === 'data-rum-route' ? route : null)
  } : null;
  const doc = {
    body,
    visibilityState: 'visible',
    addEventListener: (t, f) => { (listeners['doc:' + t] = listeners['doc:' + t] || []).push(f); }
  };
  const win = {
    innerWidth: width,
    doNotTrack: dnt,
    location: { href: 'https://site.test/Restaurants/Index', origin: 'https://site.test' },
    addEventListener: (t, f) => { (listeners['win:' + t] = listeners['win:' + t] || []).push(f); },
    performance: {
      now: () => 1000,
      getEntriesByType: (type) => (type === 'navigation'
        ? [{ type: 'navigate', responseStart: 42.5, loadEventEnd: 900.25 }] : [])
    },
    PerformanceObserver: observers ? FakePO : undefined,
    Request: function Request() {},
    URL,
    Blob: class { constructor(parts, opts) { this.parts = parts; this.type = opts.type; } },
    fetch: async (url, init) => { fetches.push({ url, init }); if (failFetch && !String(url).startsWith('/Telemetry')) throw new TypeError('network'); return { status: 200 }; }
  };
  const nav = {
    doNotTrack: dnt,
    sendBeacon: (url, blob) => { sent.push({ url, json: blob.parts[0], type: blob.type }); return true; }
  };
  FakePO.instances = [];
  const ctx = { window: win, document: doc, navigator: nav, location: win.location, performance: win.performance,
    URL, Blob: win.Blob, Math, JSON, isFinite, parseFloat, Object, String, Number, RegExp, Promise, setInterval: () => 0,
    console };
  ctx.window = win; win.window = win;
  // In a browser window is the global object. In this vm context the globals must be set explicitly.
  ctx.PerformanceObserver = win.PerformanceObserver;
  ctx.fetch = win.fetch;
  ctx.Request = win.Request;
  vm.createContext(ctx);
  vm.runInContext(fs.readFileSync(path.join(__dirname, '..', 'wwwroot', 'js', 'rum.js'), 'utf8'), ctx);
  return { ctx, win, doc, sent, fetches, listeners,
    fire(name, event) { (listeners[name] || []).forEach((f) => f(event)); },
    hide() { doc.visibilityState = 'hidden'; (listeners['doc:visibilitychange'] || []).forEach((f) => f()); } };
}

class FakePO {
  constructor(cb) { this.cb = cb; FakePO.instances.push(this); }
  observe(opts) { this.opts = opts; }
}
FakePO.instances = [];

function feed(e, type, entries) {
  const po = FakePO.instances.find((p) => p.opts && p.opts.type === type);
  assert.ok(po, 'observer for ' + type + ' was registered');
  po.cb({ getEntries: () => entries });
}

let passed = 0;
function test(name, fn) { fn(); passed++; console.log('ok -', name); }

test('does nothing without data-rum-rate', () => {
  const e = makeEnv({ hasBody: false });
  e.hide();
  assert.strictEqual(e.sent.length, 0);
});

test('does nothing when Do Not Track is on', () => {
  const e = makeEnv({ dnt: '1' });
  e.hide();
  assert.strictEqual(e.sent.length, 0);
});

test('rate 0 never samples', () => {
  const e = makeEnv({ rate: '0' });
  e.hide();
  assert.strictEqual(e.sent.length, 0);
});

test('sends one page payload on first hide, with no query string and the route only', () => {
  const e = makeEnv({ route: '/Restaurants/Index' });
  e.hide();
  assert.strictEqual(e.sent.length, 1);
  const payload = JSON.parse(e.sent[0].json);
  assert.strictEqual(e.sent[0].url, '/Telemetry/Collect');
  assert.strictEqual(e.sent[0].type, 'application/json');
  assert.strictEqual(payload.page.route, '/Restaurants/Index');
  assert.strictEqual(payload.page.device, 'desktop');
  assert.strictEqual(payload.page.navigation, 'navigate');
  assert.strictEqual(payload.page.ttfb, 42.5);
  assert.strictEqual(payload.page.navigationMs, 900.25);
  assert.deepStrictEqual(Object.keys(payload.page).sort(),
    ['cls', 'device', 'fcp', 'inp', 'lcp', 'navigation', 'navigationMs', 'route', 'ttfb']);
});

test('the page view is sent once: a second hide sends no page', () => {
  const e = makeEnv();
  e.hide();
  e.hide();
  assert.strictEqual(e.sent.length, 1, 'second hide has nothing buffered, so nothing is sent');
});

test('mobile width is reported as mobile', () => {
  const e = makeEnv({ width: 390 });
  e.hide();
  assert.strictEqual(JSON.parse(e.sent[0].json).page.device, 'mobile');
});

test('same-site API calls are timed and masked; cross-site and telemetry calls are not', async () => {
  const e = makeEnv();
  // Unsampled wrapper check: fetch is wrapped only on sampled pages
  await e.win.fetch('/Customer/Reservations/AB12CD34/Deposit?handler=Pay&secret=1', { method: 'POST' });
  await e.win.fetch('https://other.test/x', { method: 'GET' });
  await e.win.fetch('/Telemetry/Collect', { method: 'POST' });
  e.hide();
  const payload = JSON.parse(e.sent[0].json);
  assert.strictEqual(payload.api.length, 1, 'only the same-site, non-telemetry call is recorded');
  assert.strictEqual(payload.api[0].endpoint, '/Customer/Reservations/:id/Deposit');
  assert.strictEqual(payload.api[0].handler, 'Pay');
  assert.strictEqual(payload.api[0].method, 'POST');
  assert.strictEqual(payload.api[0].status, 200);
  assert.ok(!JSON.stringify(payload).includes('secret'), 'query values other than handler are not sent');
  assert.ok(!JSON.stringify(payload).includes('AB12CD34'), 'booking code is masked');
});

test('a network failure is recorded as status 0 and the error still reaches the caller', async () => {
  const e = makeEnv({ failFetch: true });
  let thrown = null;
  try { await e.win.fetch('/Restaurants/Book?handler=Confirm', { method: 'POST' }); } catch (err) { thrown = err; }
  assert.ok(thrown instanceof TypeError, 'the caller still receives the original rejection');
  e.hide();
  const payload = JSON.parse(e.sent[0].json);
  assert.strictEqual(payload.api.length, 1);
  assert.strictEqual(payload.api[0].status, 0);
  assert.strictEqual(payload.api[0].handler, 'Confirm');
});

test('LCP takes the last candidate, and ignores candidates after the first input', () => {
  const e = makeEnv({ observers: true });
  feed(e, 'largest-contentful-paint', [{ startTime: 500 }, { startTime: 1200 }]);
  e.fire('win:keydown', {});
  feed(e, 'largest-contentful-paint', [{ startTime: 2000 }]);
  e.hide();
  assert.strictEqual(JSON.parse(e.sent[0].json).page.lcp, 1200);
});

test('FCP is taken from the first-contentful-paint entry', () => {
  const e = makeEnv({ observers: true });
  feed(e, 'paint', [{ name: 'first-paint', startTime: 200 }, { name: 'first-contentful-paint', startTime: 310.5 }]);
  e.hide();
  assert.strictEqual(JSON.parse(e.sent[0].json).page.fcp, 310.5);
});

test('CLS is the largest session window and ignores shifts after recent input', () => {
  const e = makeEnv({ observers: true });
  feed(e, 'layout-shift', [
    { startTime: 100, value: 0.05, hadRecentInput: false },
    { startTime: 200, value: 0.10, hadRecentInput: false },
    { startTime: 220, value: 0.90, hadRecentInput: true },   // user input: not counted
    { startTime: 5000, value: 0.20, hadRecentInput: false }  // new window: 4.8 s gap
  ]);
  e.hide();
  assert.strictEqual(JSON.parse(e.sent[0].json).page.cls, 0.2);
});

test('CLS is 0 when the browser reports no shifts', () => {
  const e = makeEnv({ observers: true });
  e.hide();
  assert.strictEqual(JSON.parse(e.sent[0].json).page.cls, 0);
});

test('INP is the slowest interaction, using each interaction once', () => {
  const e = makeEnv({ observers: true });
  feed(e, 'event', [
    { interactionId: 1, duration: 80 },
    { interactionId: 1, duration: 120 },
    { interactionId: 2, duration: 300 },
    { interactionId: 3, duration: 50 },
    { interactionId: 0, duration: 999 }   // no interactionId: not an interaction
  ]);
  e.hide();
  assert.strictEqual(JSON.parse(e.sent[0].json).page.inp, 300);
});

test('script errors are sent once each, without addresses', () => {
  const e = makeEnv();
  e.fire('win:error', { message: 'Cannot read properties of null (reading x) at https://site.test/js/a.js?v=1', filename: 'https://site.test/js/booking.js?v=9', lineno: 3 });
  e.fire('win:error', { message: 'Cannot read properties of null (reading x) at https://site.test/js/a.js?v=1', filename: 'https://site.test/js/booking.js?v=9', lineno: 3 });
  e.fire('win:error', { message: 'Script error.', filename: '', lineno: 0 });
  e.hide();
  const payload = JSON.parse(e.sent[0].json);
  assert.strictEqual(payload.errors.length, 1, 'duplicate and opaque errors are dropped');
  assert.strictEqual(payload.errors[0].source, 'booking.js');
  assert.strictEqual(payload.errors[0].route, '/Restaurants/Index');
  assert.ok(payload.errors[0].message.length <= 300);
});

console.log(`\n${passed} tests passed`);
