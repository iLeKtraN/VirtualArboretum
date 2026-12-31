import type { Dna, ShownGenes } from '../page/api';
import { mix, rgb } from './colour';
import { generate, type Point } from './geometry';
import type { Part } from './looks';
import { clamp, dot, n, stemOutline, thorns, type StemPoint } from './organs';
import { pixels, StemDrawing } from './stem';

const rad = Math.PI / 180;
const across = ([x, , z]: Point) => 0.86 * x + 0.51 * z;

// The API retains the observations (glowing now, following the sun now,
// frost, scent, etc.) independently for each part.
function appearance(observed: Part, g: ShownGenes): Part {
  return {
    ...observed, leafForm: g.LFC, hasGlands: g.GLD === 'glandular', hairs: g.TRI,
    flowerColour: g.FLC, petalForm: g.FLD, stemHabit: g.FRM,
  };
}

/** Orthographic view of the same structure in the bed and on the plant page. */
export class DnaDrawing extends StemDrawing {
  render(id: string, dna: Dna): string {
    const { looks, palette } = this;
    const model = generate(id, dna, looks.flowers);
    const main = appearance(looks.plant, dna.genes);
    const sport = dna.branch?.genes && looks.branch?.part ? appearance(looks.branch.part, dna.branch.genes) : null;
    const scale = pixels(dna.state.heightCm) / dna.state.heightCm;
    const nodes = new Map<Point, StemPoint>();
    const tips = new Map<string, StemPoint>();
    let ordinary = '', branch = '';
    let extent = 0, height = 0;
    const append = (mutated: boolean, svg: string) => {
      if (mutated) branch += svg;
      else ordinary += svg;
    };

    // Parent shoots come first. Carry the projected attachment forward so
    // even a weeping or spiralling branch stays joined at the exact node.
    for (const shoot of model.shoots) {
      const { path, points, diameters, mutated } = shoot;
      const part = mutated ? sport : main;
      if (!part) continue;
      const g = mutated ? dna.branch!.genes! : dna.genes;
      const start = points[0]!;
      const end = points.at(-1)!;
      const shape = this.shape(part, across(end) < across(start) ? -1 : 1, !path.includes('/'));
      const projected = [nodes.get(start) ?? { x: across(start) * scale, y: 0, angle: -90 }];
      const widths = [diameters[0]! * scale];
      const steps = part.stemHabit ? Math.max(1, Math.ceil(24 / (points.length - 1))) : 1;
      for (let i = 1; i < points.length; i++) {
        const a = points[i - 1]!, b = points[i]!;
        const dx = across(b) - across(a), dy = a[1] - b[1];
        const distance = Math.hypot(dx, dy) * scale / steps;
        for (let k = 1; k <= steps; k++) {
          const u = (i - 1 + k / steps) / (points.length - 1);
          const angle = Math.atan2(dy, dx) / rad + shape(u) + dna.state.droop * 65 * u ** 2;
          const last = projected.at(-1)!;
          if (projected.length === 1) projected[0] = { ...last, angle };
          const x = last.x + distance * Math.cos(angle * rad);
          const y = last.y + distance * Math.sin(angle * rad);
          projected.push({ x, y, angle });
          widths.push(scale * (diameters[i - 1]! + (diameters[i]! - diameters[i - 1]!) * k / steps));
          extent = Math.max(extent, Math.abs(x));
          height = Math.max(height, -y);
        }
        nodes.set(b, projected.at(-1)!);
      }
      tips.set(path, projected.at(-1)!);
      const brown = this.browningAt(clamp(end[1] / dna.state.heightCm));
      const outline = stemOutline(projected, widths);
      let svg = `<path data-shoot="${path}" d="${outline}" fill="${palette.bark(g.WOD, brown)}" stroke="${palette.ink(brown)}" stroke-width=".7" stroke-linejoin="round"/>`;
      if (part.thornLength !== null) svg += thorns(palette, projected, part.thornLength, brown);
      if (looks.bush?.isAsleep && dna.state.leafSize === 0) {
        const buds = points.slice(1).map(point => {
          const { x, y } = nodes.get(point)!;
          return dot(x - 1.6, y, 1.7) + dot(x + 1.6, y, 1.7);
        }).join('');
        svg += `<path class="winter-buds" d="${buds}" fill="${palette.lit(rgb('#a5532f'))}" stroke="${palette.ink(1)}" stroke-width=".5"/>`;
      }
      if (path === '1' && dna.state.leafSize > 0) {
        const pair = this.drawSeedLeaves(projected, dna.state.nodes, dna.state.leavesFallen);
        if (pair) svg += '<g class="seed-leaves">' + pair + '</g>';
      }
      append(mutated, svg);
    }

    for (const { base, direction, length, path, mutated } of model.leaves) {
      const at = nodes.get(base);
      const part = mutated ? sport : main;
      if (!at || !part) continue;
      const g = mutated ? dna.branch!.genes! : dna.genes;
      const x = across(direction), y = direction[1];
      const size = length * scale * Math.max(0.35, Math.hypot(x, y));
      const autumn = clamp((looks.bush?.autumn ?? 0) * 3 - 1 - this.vary(path));
      const light = autumn ? palette.turned(mix(rgb('#b5402c'), rgb('#dd9434'), clamp(0.5 + this.vary(path + ' colour'))), autumn) : palette;
      const brown = this.browningAt(clamp(base[1] / dna.state.heightCm));
      extent = Math.max(extent, Math.abs(at.x) + size);
      append(mutated, this.drawLeaf(path, at, part, size, x < 0 ? -1 : 1, Math.atan2(y, Math.abs(x)) / rad,
        brown, 0, 0, light, g.LFW));
    }
    for (const stub of model.stubs) ordinary += this.drawStub(nodes.get(stub.base)!);

    const drawSites = (sites: typeof model.heads, part: Part, g: ShownGenes, mutated: boolean) => {
      for (const { path, stalk, head } of sites) {
        const tip = tips.get(path);
        if (!tip) continue;
        const stage = mutated ? this.branchHead(dna.branch!.size, head) : this.headAt(looks.flowers, head);
        const spread = stalk === 1 ? 0 : (stalk % 2 ? -1 : 1) * (45 + 23 * ((Math.floor(stalk / 2) - 1) % 5));
        const angle = tip.angle + spread;
        const reach = stage.cut ? 0 : (stalk === 1 ? 6 : 24 + 6 * Math.floor(stalk / 2)) * stage.size;
        const at = { x: tip.x + reach * Math.cos(angle * rad), y: tip.y + reach * Math.sin(angle * rad), angle };
        const stem = reach ? `<path d="M${n(tip.x)} ${n(tip.y)}L${n(at.x)} ${n(at.y)}" stroke="${palette.stem(looks.browning)}" stroke-width="1.6"/>` : '';
        const size = clamp((g.FLZ ?? 0) * scale / 40, 0.35, 1.1);
        const bloom = this.drawHead(stage, at, part, size, g.PTN ?? undefined);
        const scent = !stage.cut && stage.open > 0 && part.scent !== null ? this.drawScent(at, part.scent) : '';
        append(mutated, `<g data-tip="${path}" data-stalk="${stalk}">${stem}${bloom}${scent}</g>`);
      }
    };
    drawSites([...model.cuts, ...model.heads], main, dna.genes, false);
    if (sport) drawSites(model.branchHeads, sport, dna.branch!.genes!, true);
    const fit = Math.min(1, 144 / (extent + 28), 435 / (height + 50));
    return `<g class="sway"><g transform="scale(${fit})">${ordinary}${branch ? '<g class="branch">' + branch + '</g>' : ''}</g></g>`;
  }
}
