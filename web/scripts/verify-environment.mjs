// Run from web/. Pass the path to an installed playwright-core/index.mjs.
import assert from 'node:assert/strict';
import { mkdirSync, readFileSync, writeFileSync } from 'node:fs';
import { pathToFileURL } from 'node:url';
import { build } from 'vite';

const { chromium } = await import(pathToFileURL(process.argv[2]).href);
const out = 'node_modules/.cache/environment';
mkdirSync(out, { recursive: true });
// Use external assets and the real API policy. Vite library mode inlines
// images, which would hide differences between the fixture and production.
const policy = readFileSync('../src/VirtualArboretum.Api/PageFiles.cs', 'utf8')
  .match(/SecurityPolicy = "([^"]+)"/)?.[1];
assert(policy, 'Could not read the API security policy');
const bundle = await build({ configFile: false, logLevel: 'error', build: {
  write: false, assetsInlineLimit: 0, rolldownOptions: { input: 'scripts/environment-fixture.js' },
} });
const js = bundle.output.find(o => o.type === 'chunk' && o.isEntry).fileName;
const css = bundle.output.find(o => o.fileName.endsWith('.css')).fileName;
const origin = 'https://fixture.invalid';
const html = `<meta name="viewport" content="width=device-width,initial-scale=1">
  <link rel="stylesheet" href="/${css}"><script type="module" src="/${js}"></script><body></body>`;
const browser = await chromium.launch({ channel: process.env.CHANNEL || 'msedge', headless: true });
const report = { browser: browser.version(), samples: [] };
const errors = [];

async function open(width, reducedMotion) {
  const page = await browser.newPage({ viewport: { width, height: width === 360 ? 740 : 900 },
    hasTouch: width === 360, isMobile: width === 360, reducedMotion });
  page.on('pageerror', e => errors.push(e.message));
  await page.addInitScript(() => {
    window.policyErrors = [];
    document.addEventListener('securitypolicyviolation', event => {
      window.policyErrors.push([event.effectiveDirective, event.blockedURI.slice(0, 80)]);
    });
  });
  await page.route('**/*', route => {
    const url = new URL(route.request().url());
    if (url.origin !== origin) return route.abort();
    if (url.pathname === '/') return route.fulfill({ contentType: 'text/html', body: html,
      headers: { 'Content-Security-Policy': policy } });
    const asset = bundle.output.find(o => '/' + o.fileName === url.pathname);
    if (!asset) return route.abort();
    if (asset.type === 'chunk') return route.fulfill({ contentType: 'text/javascript', body: asset.code });
    return route.fulfill({ contentType: asset.fileName.endsWith('.css') ? 'text/css' : 'image/png',
      body: Buffer.from(asset.source) });
  });
  await page.goto(origin);
  return page;
}

async function verify(width) {
  const page = await open(width, 'reduce');
  for (const scene of ['dawn', 'day', 'fog', 'rain', 'moon', 'snow', 'unknown']) {
    await page.evaluate(scene => window.enter('mixed', scene), scene);
    assert.equal(await page.locator('.greenhouse :is(.fall,.sky,.frost-on-ground)').count(), 0);
    assert.equal(await page.locator('.greenhouse .place').count(), 4);
    assert(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth));
    const state = await page.evaluate(() => {
      const opacity = key => +getComputedStyle(document.querySelector('.sky .' + key)).opacity;
      return ['sun', 'moon', 'mist', 'rain', 'snow'].map(opacity);
    });
    console.log(width, scene, state);
    const [sun, moon, mist, rain, snow] = state;
    if (scene === 'unknown') assert(!sun && !moon && rain);
    if (scene === 'moon') assert(moon > 0 && !sun);
    if (scene === 'fog') assert(mist > .9);
    if (scene === 'snow') assert(snow && !rain);
    if (scene === 'rain') assert(rain && !snow);
    if (['day', 'dawn'].includes(scene)) assert(sun > 0);
    if (scene === 'rain' || scene === 'snow') {
      const sizes = await page.evaluate(async kind => {
        const textures = ['high', 'middle', 'low', kind];
        return Promise.all(textures.map(async key => {
          const style = getComputedStyle(document.querySelector('.sky .' + key));
          const url = (key === kind ? style.backgroundImage : style.maskImage).match(/^url\("(.+)"\)$/)?.[1];
          if (!url || new URL(url).origin !== location.origin) throw Error('Invalid texture for ' + key);
          const image = new Image();
          image.src = url;
          await image.decode();
          return [image.naturalWidth, image.naturalHeight];
        }));
      }, scene);
      assert.deepEqual(sizes, [[512, 112], [512, 112], [512, 112], [320, 192]]);
    }
    await page.locator('.outdoors').screenshot({ path: out + '/' + width + '-' + scene + '.png' });
  }
  assert.deepEqual(await page.evaluate(() => window.policyErrors), []);
  await page.evaluate(() => window.enter('empty', 'rain'));
  assert.equal(await page.locator('.outdoors .is-free').count(), 8);
  assert.equal(await page.locator('.sky').count(), 1);
  await page.evaluate(() => window.finish());
  await page.close();
}

function percentile(samples, p) {
  const values = [...samples].sort((a, b) => a - b);
  const n = values.length;
  if (p === .5 && n % 2 === 0) return (values[n / 2 - 1] + values[n / 2]) / 2;
  return values[Math.ceil(n * p) - 1];
}
// Freezing changes the SVG palette and soil crust. Measure this separately
// from sky-only refresh and sample the interrupted fades in the real view.
async function crossing(width, load) {
  const page = await open(width, 'no-preference');
  await page.evaluate(load => window.enter(load, 'rain'), load);
  const sample = await page.evaluate(async () => {
    const frame = () => new Promise(resolve => requestAnimationFrame(resolve));
    const bed = document.querySelector('.greenhouse .bed');
    const glass = bed.innerHTML;
    const ice = () => document.querySelectorAll('.outdoors .frost-on-ground').length;
    const counts = [], times = [];
    const focus = () => document.querySelector('.outdoors a.place');
    focus().focus({ preventScroll: true });
    for (let i = 0; i < 14; i++) {
      await frame();
      const ms = await window.update(i % 2 ? 'rain' : 'snow');
      if (i >= 2) times.push(ms);
      counts.push(ice());
      if (focus() !== document.activeElement || bed.innerHTML !== glass) throw Error('Focus or shelter changed');
    }
    const read = () => ['rain', 'snow'].map(key => +document.querySelector('.sky .' + key).style.opacity);
    await window.update('snow');
    await new Promise(resolve => setTimeout(resolve, 1200));
    const before = read();
    await window.update('calm');
    const after = read();
    return { times, counts, before, after };
  });
  assert(sample.counts.every((n, i) => n === (i % 2 ? 0 : 8)), JSON.stringify(sample.counts));
  assert(sample.before.every(n => n > 0 && n < 1));
  assert.deepEqual(sample.before, sample.after);
  await page.emulateMedia({ reducedMotion: 'reduce' });
  await page.waitForFunction(() => ['rain', 'snow'].every(k => document.querySelector('.sky .' + k).style.opacity === '0'));
  await page.close();
  console.log('freeze/thaw', width, load, sample);
  return { width, load, ...sample };
}

async function bench(width, load) {
  const cold = [], refresh = [];
  for (let run = 0; run < 3; run++) {
    const page = await open(width, 'no-preference');
    cold.push(await page.evaluate(load => window.enter(load, 'gusts'), load));
    refresh.push(...await page.evaluate(() => window.refreshes()));
    if (run === 2 && !process.argv.includes('--layout')) {
      for (const scene of ['gusts', 'rain', 'still']) {
        if (scene === 'still') await page.emulateMedia({ reducedMotion: 'reduce' });
        await page.evaluate(([load, scene]) => window.enter(load, scene === 'still' ? 'rain' : scene), [load, scene]);
        await page.waitForTimeout(400);
        const sample = await page.evaluate(ms => window.motion(ms), scene === 'still' ? 2000 : 17000);
        const { gaps, elapsed, updates } = sample;
        console.log(width, load, scene, 'callbacks/s', gaps.length * 1000 / elapsed,
          'updates/s', updates * 1000 / elapsed, 'p95', percentile(gaps, .95), 'over 34ms', gaps.filter(x => x > 34).length);
        assert(scene === 'still' ? updates === 0 : updates > 0);
        report.samples.push({ width, load, scene, ...sample });
      }
    }
    await page.evaluate(() => window.finish());
    await page.close();
  }
  report.samples.push({ width, load, cold, refresh });
  console.log(width, load, 'entry', cold, 'refresh', percentile(refresh, .5), percentile(refresh, .95));
  const file = process.argv.includes('--layout') ? 'layout.json' : 'results.json';
  writeFileSync(out + '/' + file, JSON.stringify(report));
}

try {
  if (process.argv.includes('--diagnose')) {
    for (const load of ['empty', 'mixed', 'dense']) {
      const page = await open(360, 'reduce');
      console.log(load, await page.evaluate(async load => {
        const first = await window.enter(load, 'day');
        const repeat = await window.enter(load, 'day');
        const drawings = [...document.querySelectorAll('.outdoors .sunlit')];
        await window.update('snow');
        const after = [...document.querySelectorAll('.outdoors .sunlit')];
        return { first, repeat, plants: drawings.length,
          replaced: drawings.filter(p => !p.isConnected).length,
          identical: drawings.filter((p, i) => p.innerHTML === after[i].innerHTML).length };
      }, load));
      await page.close();
    }
  } else if (process.argv.includes('--crossing')) {
    const results = [];
    for (const width of [360, 1366]) for (const load of ['mixed', 'dense']) results.push(await crossing(width, load));
    writeFileSync(out + '/crossing.json', JSON.stringify(results));
  } else {
    for (const width of [360, 1366]) await verify(width);
    if (!process.argv.includes('--visual')) {
      for (const width of [360, 1366]) for (const load of ['mixed', 'dense']) await bench(width, load);
    }
  }
  assert.deepEqual(errors, []);
} finally {
  await browser.close();
}
