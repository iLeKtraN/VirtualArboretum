import { ground, width } from '../drawing/plant';
import { variationOf } from '../drawing/variation';
import { WeatherField, windResponse, type Observation } from '../environment/weather';
import type { Plant } from './api';
import { make } from './html';

const textures = new Map<string, string>();
function fall(kind: 'rain' | 'snow') {
  const element = make('div', { class: 'fall ' + kind, 'aria-hidden': true });
  if (!textures.has(kind)) {
    const vary = variationOf(kind);
    const canvas = make('canvas', { width: 320, height: 192 });
    const ctx = canvas.getContext('2d');
    if (!ctx) return element;
    ctx.fillStyle = '#fff';
    ctx.strokeStyle = '#678da7';
    for (let i = 0; i < 132; i++) {
      const x = 3 + 314 * Math.abs(vary('x' + i));
      const y = 3 + 174 * Math.abs(vary('y' + i));
      ctx.globalAlpha = 0.65 + 0.35 * vary('alpha' + i);
      ctx.beginPath();
      if (kind === 'snow') {
        ctx.arc(x, y, 1.6 + vary('size' + i), 0, Math.PI * 2);
        ctx.lineWidth = 0.45;
        ctx.fill();
      } else {
        ctx.moveTo(x, y);
        ctx.lineTo(x, y + 9 + 5 * vary('length' + i));
      }
      ctx.stroke();
    }
    textures.set(kind, 'url(' + canvas.toDataURL() + ')');
  }
  element.style.backgroundImage = textures.get(kind)!;
  return element;
}

/** The panorama looks north. Only this adapter knows about tiles and pixels. */
export class GardenMotion {
  readonly fall = [fall('rain'), fall('snow')];
  private readonly foreground = this.fall.map(el => el.cloneNode() as HTMLElement);
  private readonly reduced = window.matchMedia('(prefers-reduced-motion: reduce)');
  private field?: WeatherField;
  private frame = 0;
  private last = 0;
  private roots: { drawing: SVGGElement; east: number; north: number; response: number }[] = [];

  constructor(private high: HTMLElement, private middle: HTMLElement, private low: HTMLElement, private mist: HTMLElement) {}

  show(state: Observation, ease: boolean, bed: HTMLElement, plants: Plant[]) {
    if (!ease || !this.field) this.field = new WeatherField(state);
    else this.field.observe(state);
    if (this.foreground[0]?.parentNode !== bed) bed.append(...this.foreground);
    this.roots = [];
    for (const plant of plants) {
      const drawing = bed.querySelector<SVGGElement>(`[data-number="${plant.number}"] .sunlit`);
      if (!drawing) continue;
      drawing.style.transformOrigin = width / 2 + 'px ' + ground + 'px';
      const index = plant.number - 1;
      this.roots.push({ drawing, east: index % 4 - 1.5, north: 0.5 - Math.floor(index / 4), response: windResponse(plant) });
    }
    if (bed.isConnected) this.reduced.addEventListener('change', this.restart);
    this.restart();
  }

  close() {
    cancelAnimationFrame(this.frame);
    this.reduced.removeEventListener('change', this.restart);
    this.field = undefined;
    this.roots = [];
    for (const el of this.foreground) el.remove();
  }

  private restart = () => {
    cancelAnimationFrame(this.frame);
    this.last = performance.now();
    this.paint();
  };

  private tick = (now: number) => {
    if (!this.field || !this.high.isConnected) return;
    // Cap the small preview at 30 updates per second. No background catch-up.
    if (now - this.last < 32) {
      this.frame = requestAnimationFrame(this.tick);
      return;
    }
    this.field.advance((now - this.last) / 1000);
    this.last = now;
    this.paint();
  };

  private paint() {
    const field = this.field!;
    const c = field.current;
    const still = this.reduced.matches;
    if (still) field.settle();
    this.mist.style.opacity = String(c.haze);
    for (const layer of ['high', 'middle', 'low'] as const) {
      const strip = this[layer];
      strip.style.opacity = String(c[layer] ** 0.73 * (layer === 'high' ? 0.5 : 0.96));
      const rate = layer === 'high' ? 0.23 : layer === 'middle' ? 0.46 : 0.8;
      strip.style.maskPosition = (field.east * rate).toFixed(2) + 'px ' + (-field.north * rate * 0.24).toFixed(2) + 'px';
    }
    for (const { drawing, east, north, response } of this.roots) {
      const { bendEast, bendNorth } = field.flow(east, north);
      // A woody crown can be only 60 CSS pixels tall on a phone. Amplify
      // its projected lean here, keeping flexible stems below nine degrees.
      const lean = Math.min(9, 13 * response);
      drawing.style.transform = still || !response || (!bendEast && !bendNorth) ? '' :
        `skewX(${(-lean * bendEast).toFixed(3)}deg) scaleY(${(1 - 0.055 * response * bendNorth).toFixed(4)})`;
    }
    for (const pair of [this.fall, this.foreground]) {
      const foreground = pair === this.foreground;
      pair.forEach((el, i) => {
        const density = i ? c.snow : c.rain;
        el.style.opacity = String(density * (foreground ? 0.65 : 1));
        if (density === 0) return;
        const x = field.east * (i ? 6 : 10) + (i ? Math.sin(field.time * 1.7) * 6 : 0);
        const y = field.time * (i ? 32 : 210) * (foreground ? 1.2 : 1);
        el.style.backgroundPosition = (x % 320).toFixed(1) + 'px ' + (y % 192).toFixed(1) + 'px';
      });
    }
    if (!still && field.moving && this.high.isConnected) this.frame = requestAnimationFrame(this.tick);
  }
}
