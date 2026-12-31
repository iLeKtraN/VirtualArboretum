import type { ShownGenes } from '../page/api';
import { hsl, mix, rgb } from './colour';
import { clamp, n, type Palette, type StemPoint } from './organs';

// Group small blades by light and depth. Each subpath still starts at its
// own projected node. Painting the dark layer first keeps the crown legible.
export class Canopy {
  private readonly bands = Array.from({ length: 6 }, () => ({ blades: '', folds: '' }));

  constructor(private readonly genes: ShownGenes, private readonly tile: boolean) {}

  add(at: StemPoint, length: number, angle: number, depth: number) {
    const band = this.bands[Math.floor(clamp(depth, 0, 0.999) * this.bands.length)]!;
    const dx = length * Math.cos(angle), dy = length * Math.sin(angle);
    const width = this.genes.LFW * 0.56;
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
    return this.bands.map(({ blades, folds }, i) => {
      if (!blades || front !== (i >= 2)) return '';
      const light = i / 5;
      const summer = hsl(hue + 18 - 36 * light, 0.32 + light * 0.14, 0.17 + light * 0.34);
      const fall = mix(rgb('#ad4425'), rgb('#ebac38'), light);
      const pigment = mix(mix(summer, fall, autumn), rgb('#86633d'), brown);
      const glint = mix(pigment, rgb('#ffeca4'), 0.16 + light * 0.16);
      const outline = this.tile ? '' : ' stroke="' + palette.lit(mix(pigment, rgb('#172f23'), 0.34)) + '" stroke-width=".38"';
      return `<path class="foliage" d="${blades}" fill="${palette.lit(pigment)}"${outline}/>`
        + (folds ? `<path d="${folds}" fill="${palette.lit(glint)}"/>` : '');
    }).join('');
  }
}
