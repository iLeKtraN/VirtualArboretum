import type { Environment } from './api';
import { variationOf } from '../drawing/variation';
import { atmosphere, gardenClock, nearestBearing } from './atmosphere';
import { make, setText } from './html';
import './sky.css';

const vary = variationOf('sky');
const width = 512;
const height = 112;

// Paint each strip once. Stretch the upper clouds into fine streaks.
// Coarser washes underneath give the low clouds their weight.
const strips = new Map<string, ImageData>();

function clouds(layer: string, stretch: number) {
  const canvas = make('canvas', { width, height, class: 'vapour ' + layer });
  const context = canvas.getContext('2d');
  if (!context) return canvas;
  const cached = strips.get(layer);
  if (cached) {
    context.putImageData(cached, 0, 0);
    return canvas;
  }
  const pixels = context.createImageData(width, height);
  const field = new Float32Array(width * height);
  for (let scale = 64; scale >= 2; scale /= 2) {
    const rows = Math.ceil(height * stretch / scale) + 1;
    const columns = width / scale + 1;
    // Seed a short numerical sequence for this octave, avoiding a string hash per pixel.
    let seed = Math.floor(vary(layer + scale) * 0x7fffffff);
    const noise = Float32Array.from({ length: rows * columns }, () => {
      seed = (Math.imul(1664525, seed) + 1013904223) >>> 0;
      return seed / 0x80000000 - 1;
    });
    for (let y = 0; y < height; y++) {
      const v = y * stretch / scale;
      const f = v % 1;
      for (let x = 0; x < width; x++) {
        const u = x / scale;
        const g = u % 1;
        const i = Math.floor(v) * columns + Math.floor(u);
        const a = noise[i]! * (1 - g) + noise[i + 1]! * g;
        const b = noise[i + columns]! * (1 - g) + noise[i + columns + 1]! * g;
        const index = y * width + x;
        field[index] = field[index]! + (a * (1 - f) + b * f) * Math.sqrt(scale / 64);
      }
    }
  }
  for (let i = 0; i < field.length; i++) {
    const shade = layer === 'low' ? 104 : 255;
    pixels.data.fill(shade, i * 4, i * 4 + 3);
    pixels.data[i * 4 + 3] = 255 * (0.35 + field[i]!);
  }
  context.putImageData(pixels, 0, 0);
  strips.set(layer, pixels);
  return canvas;
}

function hills(depth: number) {
  const ridge = make('div', { class: 'ridge' });
  const points = Array.from({ length: 401 }, (_, i) => {
    const y = 83 + 7 * depth + 5 * Math.sin(i / 21 + depth) + 4 * Math.cos(i / 13 + depth * 4)
      + 2 * Math.sin(i / 4) + 2 * vary('rock' + depth + '/' + i);
    return i / 4 + '% ' + y.toFixed(1) + '%';
  });
  ridge.style.clipPath = 'polygon(0 100%, ' + points.join(',') + ', 100% 100%)';
  return ridge;
}

function precipitation(snow: boolean) {
  const canvas = make('canvas', { width, height, class: snow ? 'snowfall' : 'shower' });
  const ctx = canvas.getContext('2d');
  if (!ctx) return canvas;
  ctx.fillStyle = ctx.strokeStyle = 'white';
  for (let i = 0; i < 180; i++) {
    const x = width * Math.abs(vary('drop' + i));
    const y = height * Math.abs(vary('fall' + i));
    ctx.globalAlpha = 0.6 + 0.4 * vary('alpha' + i);
    ctx.beginPath();
    if (snow) {
      ctx.arc(x, y, 1.4 + vary('radius' + i), 0, Math.PI * 2);
      ctx.fill();
    } else {
      ctx.moveTo(x, y);
      ctx.lineTo(x - 1, y + 9 + 4 * vary('length' + i));
      ctx.stroke();
    }
  }
  return canvas;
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
  private readonly high = clouds('high', 6);
  private readonly middle = clouds('middle', 3);
  private readonly low = clouds('low', 2);
  private readonly mist = make('div', { class: 'mist' });
  private readonly rain = precipitation(false);
  private readonly snow = precipitation(true);
  readonly element = make('div', { class: 'sky', 'aria-hidden': true, hidden: true },
    this.stars, this.sun, this.moon, this.high, this.middle, this.low, hills(0), hills(1), this.mist, this.rain, this.snow);
  private previous?: Environment;
  private bearing = 0;

  show(env: Environment, centre: [number, number] | null, bed: HTMLElement) {
    const state = atmosphere(env, centre);
    const previous = this.previous;
    this.previous = env;
    this.clock.hidden = this.element.hidden = !state;
    if (!state || !env.outdoors) {
      bed.style.removeProperty('--light');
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
    bed.style.setProperty('--light', state.horizon);
    for (const ridge of this.element.querySelectorAll<HTMLElement>('.ridge')) ridge.style.backgroundColor = state.ridge;
    this.mist.style.opacity = String(state.haze);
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
    this.rain.style.opacity = String(state.precipitation === 'rain' ? state.density : 0);
    this.snow.style.opacity = String(state.precipitation === 'snow' ? state.density : 0);
    for (const key of ['low', 'middle', 'high'] as const) {
      this[key].style.opacity = String(state[key] * (key === 'low' ? 0.55 : state.vapourLight));
    }
    const wind = state.wind;
    if (wind) this.bearing = nearestBearing(this.bearing, wind.towards);
    style.setProperty('--bearing', this.bearing + 'deg');
    style.setProperty('--drift', Math.min(8, (wind?.speed ?? 0) * 0.8) + '%');
    style.setProperty('--gust', Math.min(2, (wind?.gust ?? 0) * 0.25) + '%');
  }
}
