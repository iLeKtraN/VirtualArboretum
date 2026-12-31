import type { ShownGenes } from '../page/api';
import { hsl, mix, rgb } from './colour';
import { clamp, n, type Palette, type StemPoint } from './organs';

// Precompute a unit outline for each observed leaflet count and detail level.
// Trace the two sides of the midrib in opposite directions. Odd counts have
// a terminal leaflet. The tile uses a single serrated outline per leaf.
type Step = [command: string, u: number, v: number];
function pinnate(count: number, fine: boolean) {
  const blades: Step[] = [], folds: Step[] = [];
  const pairs = Math.floor(count / 2);
  const end = count % 2 ? .73 : .91;
  const step = (end - .12) / pairs;
  blades.push(['L', .12, .027]);
  if (fine) folds.push(['M', 0, 0], ['L', .65, .035], [' ', 1, 0]);
  for (const side of [1, -1]) {
    for (let j = 0; j < pairs; j++) {
      const i = side === 1 ? j : pairs - j - 1;
      const start = .12 + step * i;
      const tip = start + step * .72 + .09;
      const span = side * (.64 + .28 * Math.sin(Math.PI * (i + .5) / pairs));
      const next = side === 1 ? start + step : start;
      if (fine) {
        const foot = start + step * .28;
        const a: Step = ['Q', start + step * .14, span * .91];
        const b: Step = ['Q', start + step * 1.24, span * .56];
        if (side < 0) blades.push(['L', foot, -.027]);
        blades.push(side > 0 ? a : b, [' ', tip, span], side > 0 ? b : a,
          [' ', side > 0 ? foot : start, side * .027]);
        if (side > 0) blades.push(['L', next, .027]);
        folds.push(['M', start, 0], ['Q', start + step * .23, span * .81], [' ', tip, span]);
      } else {
        blades.push(['L', tip, span], [' ', next, side * .027]);
      }
    }
    if (side === 1) {
      if (count % 2) blades.push(['Q', .84, .4], [' ', 1, 0], ['Q', .84, -.4], [' ', end, -.027]);
      else blades.push(['L', end, -.027]);
    }
  }
  return { blades, folds };
}

const distant: Step[] = [['L', .36, .86], [' ', .45, .48], [' ', .73, .68],
  [' ', 1, 0], [' ', .65, -.75], [' ', .4, -.48], [' ', .3, -.75]];

// Group small blades by light and depth. Each subpath still starts at its
// own projected node. Painting the dark layer first keeps the crown legible.
export class Canopy {
  private readonly bands = Array.from({ length: 6 }, () => ({ blades: '', folds: '' }));

  private readonly compound;
  constructor(private readonly genes: ShownGenes, private readonly tile: boolean, private readonly sport = false) {
    this.compound = genes.LFN > 1 ? [pinnate(genes.LFN, false), pinnate(genes.LFN, true)] as const : null;
  }

  add(at: StemPoint, length: number, angle: number, depth: number) {
    const band = this.bands[Math.floor(clamp(depth, 0, 0.999) * this.bands.length)]!;
    const dx = length * Math.cos(angle), dy = length * Math.sin(angle);
    const width = this.genes.LFW * 0.56;
    if (this.compound) {
      // Use integer tenths in the path to avoid formatting and parsing
      // decimal coordinates for every leaflet on every animation frame.
      const x = at.x * 10, y = at.y * 10;
      const ux = dx * 10, uy = dy * 10, vx = -uy * width, vy = ux * width;
      const project = (steps: Step[]) => {
        let d = '';
        for (const [op, u, v] of steps) {
          d += op + Math.round(x + u * ux + v * vx) + ' ' + Math.round(y + u * uy + v * vy);
        }
        return d;
      };
      const detail = this.tile || length < 15 ? null : this.compound[length >= 36 ? 1 : 0];
      band.blades += 'M' + Math.round(x) + ' ' + Math.round(y) + project(detail?.blades ?? distant) + 'Z';
      if (detail?.folds.length) band.folds += project(detail.folds);
      return;
    }
    const p = (u: number, v: number) =>
      n(at.x + u * dx - v * dy * width) + ' ' + n(at.y + u * dy + v * dx * width);
    const base = 'M' + n(at.x) + ' ' + n(at.y);
    const tip = p(1, 0);
    if (this.genes.LOB > 0 && !this.tile && length >= 5) {
      const notch = 1 - 0.72 * this.genes.LOB;
      const side = (s: number) => [p(0.22, s * 0.85), p(0.38, s * notch),
        p(0.58, s), p(0.64, s * notch), p(0.81, s * 0.55), p(0.8, s * 0.25 * notch)];
      band.blades += base + 'L' + [...side(1), tip, ...side(-1).reverse()].join(' ') + 'Z';
    } else {
      band.blades += base + 'Q' + p(0.35, 1.48) + ' ' + tip + 'Q' + p(0.61, -1.6) + ' ' + n(at.x) + ' ' + n(at.y) + 'Z';
    }
    if (!this.tile && length >= 5) band.folds += base + 'Q' + p(0.45, -0.9) + ' ' + tip + 'Z';
  }

  paint(palette: Palette, brown: number, autumn: number, front: boolean): string {
    const { LCH, LCT } = this.genes;
    const arc = (LCT - LCH + 540) % 360 - 180;
    const hue = (LCH + (arc === -180 ? 180 : arc) / 2 + 360) % 360;
    const paths = this.bands.map(({ blades, folds }, i) => {
      if (!blades || front !== (i >= 2)) return '';
      const light = i / 5;
      const compound = this.genes.LFN > 1;
      const summer = compound
        ? hsl(hue + 41 - light * 48 - (this.sport ? 22 : 0), .35 + light * .13, .18 + .31 * light + (this.sport ? .1 : 0))
        : hsl(hue + 18 - 36 * light, 0.32 + light * 0.14, 0.17 + light * 0.34);
      const fall = mix(rgb('#ad4425'), rgb('#ebac38'), light);
      const pigment = mix(mix(summer, fall, autumn), rgb('#86633d'), brown);
      const glint = mix(pigment, rgb('#ffeca4'), 0.16 + light * 0.16);
      const outline = this.tile || (compound && i < 3) ? ''
        : ` stroke="${palette.lit(mix(pigment, rgb('#172f23'), 0.34))}" stroke-width="${compound ? 3.8 : .38}"`;
      return `<path class="${this.sport ? 'sport-foliage' : 'foliage'}" d="${blades}" fill="${palette.lit(pigment)}"${outline}/>`
        + (folds ? `<path d="${folds}" fill="${palette.lit(glint)}"/>` : '');
    }).join('');
    return paths && this.compound ? `<g transform="scale(.1)">${paths}</g>` : paths;
  }
}
