import type { Environment, Plant } from './api';
import { variationOf } from '../drawing/variation';
import { GardenMotion } from './gardenMotion';
import { atmosphere, gardenClock } from './atmosphere';
import { make, setText } from './html';
import './sky.css';

const vary = variationOf('sky');
const width = 512;
const height = 112;

// Paint each strip once. Stretch the upper clouds into fine streaks.
// Coarser washes underneath give the low clouds their weight.
const strips = new Map<string, HTMLDivElement>();

function clouds(layer: string, stretch: number) {
  const cached = strips.get(layer);
  if (cached) return cached.cloneNode() as HTMLDivElement;
  const strip = make('div', { class: 'vapour ' + layer });
  const mask = paintMask(layer, stretch);
  if (mask) strip.style.maskImage = mask;
  else strip.hidden = true;
  strips.set(layer, strip);
  return strip.cloneNode() as HTMLDivElement;
}

function paintMask(layer: string, stretch: number) {
  const canvas = make('canvas', { width, height });
  const context = canvas.getContext('2d');
  if (!context) return null;
  const pixels = context.createImageData(width, height);
  const field = new Float32Array(width * height);
  for (let scale = 64; scale >= 2; scale /= 2) {
    const rows = Math.ceil((height * stretch + 10) / scale) + 1;
    const columns = width / scale + 1;
    // Seed a short numerical sequence for this octave, avoiding a string hash per pixel.
    let seed = Math.floor(vary(layer + scale) * 0x7fffffff);
    const noise = Float32Array.from({ length: rows * columns }, () => {
      seed = (Math.imul(1664525, seed) + 1013904223) >>> 0;
      return seed / 0x80000000 - 1;
    });
    for (let y = 0; y < height; y++) {
      // Compress the washes toward the horizon and soften the lattice edges.
      const depth = y / height;
      const row = y * stretch * (0.58 + 0.42 * depth);
      for (let x = 0; x < width; x++) {
        const v = (row + 5 + 5 * Math.sin(x / 52 + depth * 4)) / scale;
        const u = x / scale;
        const f = (v % 1) ** 2 * (3 - 2 * (v % 1));
        const g = (u % 1) ** 2 * (3 - 2 * (u % 1));
        const i = Math.floor(v) * columns + Math.floor(u);
        const a = noise[i]! * (1 - g) + noise[i + 1]! * g;
        const b = noise[i + columns]! * (1 - g) + noise[i + columns + 1]! * g;
        const index = y * width + x;
        field[index] = field[index]! + (a * (1 - f) + b * f) * Math.sqrt(scale / 64);
      }
    }
  }
  for (let i = 0; i < field.length; i++) {
    const depth = i / field.length;
    const wash = field[i]! + (layer === 'low' ? depth - 0.65 : -0.04 - depth * 0.58);
    pixels.data[i * 4 + 3] = 255 * (0.28 + wash * (layer === 'high' ? 0.65 : 1.32));
  }
  // Feather the far edges into the start of the next tile for continuous drift.
  for (let y = 0; y < height; y++) {
    for (let x = 0; x < width; x++) {
      const i = (y * width + x) * 4 + 3;
      const a = Math.max(0, 1 - (width - 1 - x) / 48);
      pixels.data[i] = pixels.data[i]! * (1 - a) + pixels.data[i - x * 4]! * a;
      const b = Math.max(0, 1 - (height - 1 - y) / 18);
      pixels.data[i] = pixels.data[i]! * (1 - b) + pixels.data[x * 4 + 3]! * b;
    }
  }
  context.putImageData(pixels, 0, 0);
  return 'url(' + canvas.toDataURL() + ')';
}

const silhouettes: string[] = [];

function hills(depth: number) {
  const ridge = make('div', { class: 'ridge' });
  ridge.style.clipPath = silhouettes[depth] ??= silhouette(depth);
  return ridge;
}

function silhouette(depth: number) {
  const points = Array.from({ length: 401 }, (_, i) => {
    const peak = Math.abs(Math.sin(i / (38 + depth * 9) + depth * 2));
    const y = 91 + depth * 4 - (18 - depth * 3) * peak
      + 5 * Math.sin(i / 49 + depth) + 3 * Math.cos(i / 11 + depth * 3)
      + 1.7 * Math.sin(i / 3) + (1 + depth) * vary('rock' + depth + '/' + i);
    return i / 4 + '% ' + y.toFixed(1) + '%';
  });
  return 'polygon(0 100%, ' + points.join(',') + ', 100% 100%)';
}

function stars() {
  const canvas = make('canvas', { width, height });
  const ctx = canvas.getContext('2d');
  if (ctx) {
    ctx.fillStyle = 'white';
    for (let i = 0; i < 160; i++) {
      ctx.globalAlpha = 0.5 + vary('light' + i) / 2;
      ctx.fillRect(width * Math.abs(vary('x' + i)), height * Math.abs(vary('y' + i)), 1, 1);
    }
  }
  return canvas;
}

function phase(disc: HTMLElement, fraction: number, waxing: boolean) {
  const edge = Array.from({ length: 33 }, (_, i) => {
    const y = i / 16 - 1;
    const x = (waxing ? 1 : -1) * (1 - 2 * fraction) * Math.sqrt(1 - y * y);
    return (50 + 50 * x) + '% ' + (50 + 50 * y) + '%';
  });
  const side = waxing ? '100%' : '0%';
  disc.style.clipPath = 'polygon(' + side + ' 0%, ' + edge.join(',') + ', ' + side + ' 100%)';
}

export class GardenSky {
  readonly clock = make('time');
  private readonly stars = stars();
  private readonly sun = make('div', { class: 'sun' });
  private readonly moon = make('div', { class: 'moon' });
  private readonly high = clouds('high', 8);
  private readonly middle = clouds('middle', 4);
  private readonly low = clouds('low', 2.9);
  private readonly mist = make('div', { class: 'mist' });
  private readonly motion = new GardenMotion(this.high, this.middle, this.low, this.mist);
  readonly element = make('div', { class: 'sky', 'aria-hidden': true, hidden: true },
    this.stars, make('div', { class: 'aureole' }), this.sun, this.moon, this.high, this.middle, this.low, hills(0), hills(1), hills(2), this.mist, ...this.motion.fall);
  private previous?: Environment;
  close() {
    this.motion.close();
  }

  show(env: Environment, centre: [number, number] | null, bed: HTMLElement, plants: Plant[] = []) {
    const state = atmosphere(env, centre);
    const previous = this.previous;
    this.previous = env;
    this.clock.hidden = this.element.hidden = !state;
    if (!state || !env.outdoors) {
      this.close();
      bed.style.removeProperty('--light');
      bed.style.removeProperty('--beam');
      bed.style.removeProperty('--bed-source');
      bed.style.removeProperty('--direction');
      bed.style.removeProperty('--warmth');
      bed.style.removeProperty('--moonlight');
      return;
    }
    const gap = previous ? Date.parse(env.worldTime) - Date.parse(previous.worldTime) : Infinity;
    const ease = previous?.outdoors && previous.hexagon === env.hexagon && gap >= 0 && gap < 300_000;
    this.element.classList.toggle('ease', !!ease);
    this.clock.dateTime = env.worldTime;
    setText(this.clock, gardenClock(env.worldTime, env.outdoors.timeZone));
    const style = this.element.style;
    style.backgroundColor = state.top;
    style.color = state.horizon;
    style.setProperty('--cloud-light', state.cloudLight);
    style.setProperty('--cloud-shade', state.cloudShade);
    style.setProperty('--glow', state.glow);
    style.setProperty('--source', state.source + '%');
    style.setProperty('--elevation', state.elevation + '%');
    style.setProperty('--power', String(state.power));
    this.mist.style.color = state.mist;
    bed.style.setProperty('--light', state.horizon);
    bed.style.setProperty('--bed-source', state.source + '%');
    bed.style.setProperty('--direction', String((state.source - 50) / 50 * state.power));
    bed.style.setProperty('--beam', state.glow + Math.round(state.power * 108).toString(16).padStart(2, '0'));
    bed.style.setProperty('--warmth', String(state.warmth));
    bed.style.setProperty('--moonlight', String(state.moonlight));
    for (const ridge of this.element.querySelectorAll<HTMLElement>('.ridge')) ridge.style.backgroundColor = state.ridge;
    this.stars.style.opacity = String(state.stars);
    for (const key of ['sun', 'moon'] as const) {
      const body = state[key];
      const disc = this[key];
      disc.style.opacity = String(body ? body.strength * state.transmission : 0);
      if (body) {
        disc.style.left = body.x + '%';
        disc.style.top = body.y + '%';
      }
    }
    this.moon.hidden = state.fraction < 0.001;
    phase(this.moon, state.fraction, env.moonPhase < 0.5);
    this.motion.show(state, !!ease, bed, plants);
  }
}
