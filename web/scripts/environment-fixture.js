// Browser-only benchmark entry, never imported by the page.
import { inFlower } from '../../contract/samples/garden';
import { outgrowing, underTheCeiling } from '../../contract/samples/tree';
import { largeSpecimens } from '../preview/samples';
import { api } from '../src/page/api';
import { GardenView } from '../src/page/garden';
import '../src/page/page.css';

const mature = largeSpecimens.find(p => p.looks.heightCm === 800 && p.name.startsWith('Goldenbough'));
const scenes = {
  // Kyoto, j3e v1.49 opening date. Approximate the local art controls with
  // synthetic observations: civil time, cover, visibility, wind, rain, °C.
  dawn: ['06:29', .22, 6300, 2, 0, 17],
  day: ['13:00', .4, 15000, 4, 0, 23],
  fog: ['09:00', .78, 400, 1, 0, 17],
  rain: ['16:00', .98, 8000, 7, 8, 19],
  moon: ['21:01', .19, 9000, 2, 0, 16],
  snow: ['16:00', .86, 7000, 3, 6, -3],
  calm: ['13:00', .2, 15000, 0, 0, 20],
  gusts: ['13:00', .45, 15000, 5, 0, 14],
  reverse: ['13:00', .5, 15000, 8, 0, 13],
  unknown: ['13:00', null, null, null, 3, 10],
};

let view, garden;
api.listNotices = async () => ({ unread: 0 });
api.getGarden = async () => garden;

function weather(key) {
  const [hour, cloudCover, visibilityMetres, speed, rainMillimetres, temperature] = scenes[key];
  const env = garden.environment;
  env.hexagon = '842e615ffffffff';
  env.worldTime = '2026-08-31T' + hour + ':00+09:00';
  env.moonPhase = .61257;
  env.outdoors = {
    timeZone: 'Asia/Tokyo', isDaylight: key !== 'moon',
    weather: { temperature, rainMillimetres, isReal: false },
    sky: cloudCover == null ? null : {
      cloudCover, cloudCoverHigh: cloudCover * .77, cloudCoverMiddle: cloudCover * .56,
      cloudCoverLow: cloudCover * .82, visibilityMetres, humidity: null,
      windFromDegrees: key === 'reverse' ? 90 : 270, windMetresPerSecond: speed,
      gustMetresPerSecond: key === 'gusts' ? 23 : key === 'reverse' ? 19 : speed * 1.5,
    },
  };
}

// Observe the clock update after the lazy H3 lookup. The microtask runs
// after both beds update. Force layout, excluding the following paint.
function measure(action) {
  return new Promise(resolve => {
    const observer = new MutationObserver(records => {
      if (!records.some(record => record.attributeName === 'datetime')) return;
      observer.disconnect();
      document.querySelector('.outdoors').getBoundingClientRect();
      resolve(performance.now() - start);
    });
    observer.observe(document.body, { attributes: true, attributeFilter: ['datetime'], subtree: true });
    const start = performance.now();
    action();
  });
}

window.enter = (load, scene) => {
  view?.close();
  garden = structuredClone(inFlower);
  const inside = garden.plants.filter(p => p.spot === 'greenhouse');
  const outside = garden.plants.filter(p => p.spot === 'outdoors');
  const tree = (p, number) => ({ ...p, id: 'tree-' + number, spot: 'outdoors', number });
  if (load === 'dense') {
    const specimen = { ...underTheCeiling, looks: mature.looks, dna: mature.looks.dna };
    garden.plants = [...inside, ...Array.from({ length: 8 }, (_, i) => tree(specimen, i + 1))];
  } else {
    garden.plants = load === 'empty' ? [] : [...inside, ...outside, tree(outgrowing, 3), tree(underTheCeiling, 4)];
  }
  weather(scene);
  return measure(() => {
    view = new GardenView(garden, () => { throw Error('Unexpected sign out'); });
    document.body.replaceChildren(view.element);
  });
};

window.update = key => {
  // Use a fresh response and advance by a minute, independently of preset
  // display times. A three-hour jump would skip the normal transition.
  const next = Date.parse(garden.environment.worldTime) + 60_000;
  garden = structuredClone(garden);
  weather(key);
  garden.environment.worldTime = new Date(next).toISOString();
  return measure(() => document.dispatchEvent(new Event('visibilitychange')));
};

const frame = () => new Promise(resolve => requestAnimationFrame(resolve));
window.refreshes = async () => {
  const pictures = [...document.querySelectorAll('.bed .place svg')];
  const focus = document.querySelector('.outdoors a.place');
  focus.focus({ preventScroll: true });
  const samples = [];
  for (let i = 0; i < 28; i++) {
    await frame();
    const ms = await window.update(i % 2 ? 'rain' : 'gusts');
    if (i >= 4) samples.push(ms);
    if (!pictures.every(p => p.isConnected) || document.activeElement !== focus) throw Error('Lost drawing or focus');
  }
  return samples;
};

window.motion = async duration => {
  const cloud = document.querySelector('.sky .low');
  const root = document.querySelector('.outdoors [data-number="4"] .sunlit');
  let last = await frame(), start = last, previous, updates = 0;
  const gaps = [];
  while (last - start < duration) {
    const now = await frame();
    gaps.push(now - last);
    const signature = cloud.style.maskPosition + root.style.transform + document.querySelector('.sky .rain').style.backgroundPosition;
    if (previous !== undefined && signature !== previous) updates++;
    previous = signature;
    last = now;
  }
  return { elapsed: last - start, gaps, updates };
};
window.finish = () => view.close();
