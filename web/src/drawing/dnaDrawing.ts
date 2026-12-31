import type { Dna, ShownGenes } from '../page/api';
import { mix, rgb } from './colour';
import type { Point } from './geometry';
import { restingPlant } from './restingPlant';
import { Canopy } from './canopy';
import { Stalks } from './stalks';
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

// One recent projection per cached tree. A changed pose, weather, bloom
// stage or view size must still redraw, even if the attachments can be reused.
const projectedTrees = new WeakMap<ReturnType<typeof restingPlant>, { key: string; svg: string }>();

/** Orthographic view of the same structure in the bed and on the plant page. */
export class DnaDrawing extends StemDrawing {
  render(id: string, dna: Dna, tile: boolean): string {
    const { looks, palette } = this;
    const model = restingPlant(id, dna, looks.flowers);
    if (dna.genes.LFN <= 1) return this.project(dna, tile, model);
    const key = JSON.stringify([tile, palette, looks]);
    const previous = projectedTrees.get(model);
    if (previous?.key === key) return previous.svg;
    const svg = this.project(dna, tile, model);
    projectedTrees.set(model, { key, svg });
    return svg;
  }

  private project(dna: Dna, tile: boolean, model: ReturnType<typeof restingPlant>): string {
    const { looks, palette } = this;
    const main = appearance(looks.plant, dna.genes);
    const sport = dna.branch?.genes && looks.branch?.part ? appearance(looks.branch.part, dna.branch.genes) : null;
    const scale = pixels(dna.state.heightCm) / dna.state.heightCm;
    const nodes = new Map<Point, StemPoint>();
    const tips = new Map<string, { tip: StemPoint; rest: StemPoint }>();
    const canopy = new Canopy(dna.genes, tile);
    const dense = model.shoots.length > 40;
    const compound = dna.genes.LFN > 1;
    const sportCanopy = dna.branch?.genes && dna.branch.genes.LFN > 1
      ? new Canopy(dna.branch.genes, tile, true) : null;
    const plain = (part: Part) => part.closingSpeed === null && !part.glow && !part.hasGlands
      && !part.hasStickyTraps && part.frostPattern === null && part.moodHue === null && !part.stemHabit
      && (tile || looks.browning === 0);
    const batchLeaves = (compound || dense || tile || dna.genes.LOB > 0) && plain(main);
    const batchSport = sportCanopy && sport && plain(sport);
    let back = '', front = '', flowers = '';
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
      // A just-emerging stem can have less than the generator's node tolerance.
      const prior = points.at(-2) ?? start;
      const rest = { x: across(end) * scale, y: -end[1] * scale,
        angle: Math.atan2(prior[1] - end[1], across(end) - across(prior)) / rad };
      tips.set(path, { tip: projected.at(-1)!, rest });
      const brown = this.browningAt(clamp(end[1] / dna.state.heightCm));
      const outline = stemOutline(projected, widths);
      let svg = `<path data-shoot="${path}" d="${outline}" fill="${palette.bark(g.WOD, brown)}" stroke="${palette.ink(brown)}" stroke-width="${dense ? 0.38 : 0.65}" stroke-linejoin="round"/>`;
      if (mutated && dense && (!batchSport || path === dna.branch?.path)) {
        svg = `<path d="${outline}" stroke="${palette.lit(rgb('#fbe7a6'))}" stroke-width="3" opacity=".65"/>` + svg;
      }
      if (!tile && widths[0]! > 3) {
        const line = projected.map(({ x, y }, i) => n(x - widths[i]! * 0.2) + ' ' + n(y)).join(' ');
        svg += `<path d="M${line}" fill="none" stroke="#ffe9a9" opacity=".24" stroke-width="${n(widths[0]! * 0.12)}"/>`;
      }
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
      // Foreshorten edge-on leaves less than a line. A blade has width
      // even when its midrib points straight at the viewer.
      const sizeFactor = g.LFN > 1 ? 1 : dense ? 1.55 : 1.65;
      const size = length * scale * Math.max(0.62, Math.hypot(x, y)) * sizeFactor;
      const depth = (0.86 * base[2] - 0.51 * base[0]) / dna.state.heightCm;
      const lightness = clamp(0.45 + depth + (0.86 * direction[2] - 0.51 * direction[0]) * 0.21
        + 0.17 * (base[1] / dna.state.heightCm - 0.5) + 0.14 * this.vary(path));
      const rise = Math.atan2(y, Math.abs(x));
      const angle = -rise + dna.state.droop * (rise + 1.15);
      const bearing = x < 0 ? Math.PI - angle : angle;
      if (g.LFN > 1) {
        // Reserve the blade along its actual axis rather than a full circle.
        const margin = size * g.LFW * .56;
        height = Math.max(height, -at.y - size * Math.sin(bearing) + margin);
        extent = Math.max(extent, Math.abs(at.x + size * Math.cos(bearing)) + margin, Math.abs(at.x) + margin);
      } else extent = Math.max(extent, Math.abs(at.x) + size);
      const layer = mutated ? batchSport && sportCanopy : batchLeaves && canopy;
      if (layer) {
        layer.add(at, size, bearing, lightness);
        continue;
      }
      if (size < 2) continue;
      const autumn = clamp((looks.bush?.autumn ?? 0) * 3 - 1 - this.vary(path));
      const tint = autumn ? mix(rgb('#b5402c'), rgb('#dd9434'), lightness)
        : lightness < 0.5 ? rgb('#153e34') : rgb('#e2df80');
      const light = mutated && dense && !autumn
        ? palette.turned(rgb('#e7e78b'), 0.35)
        : palette.turned(tint, autumn || Math.abs(lightness - 0.5) * 0.9);
      const brown = this.browningAt(clamp(base[1] / dna.state.heightCm));
      const blade = this.drawLeaf(path, at, part, size, x < 0 ? -1 : 1, rise / rad, brown, 0, 0, light, g.LFW);
      if (mutated) branch += blade;
      else if (lightness < 0.4) back += blade;
      else front += blade;
    }
    if (batchLeaves) {
      back += canopy.paint(palette, looks.browning, looks.bush?.autumn ?? 0, false);
      front += canopy.paint(palette, looks.browning, looks.bush?.autumn ?? 0, true);
    }
    if (batchSport) {
      const autumn = looks.bush?.autumn ?? 0;
      branch = sportCanopy.paint(palette, looks.browning, autumn, false) + branch
        + sportCanopy.paint(palette, looks.browning, autumn, true);
    }
    ordinary = back + ordinary + front;
    for (const stub of model.stubs) ordinary += this.drawStub(nodes.get(stub.base)!);

    const layout = new Stalks();
    const crowded = tile || dense || model.heads.length > 40;
    let headExtent = 0, headHeight = 0;
    const drawSites = (sites: typeof model.heads, part: Part, g: ShownGenes, mutated: boolean) => {
      for (const { path, stalk, head } of sites) {
        const target = tips.get(path);
        if (!target) continue;
        const { tip, rest } = target;
        const stage = mutated ? this.branchHead(dna.branch!.size, head) : this.headAt(looks.flowers, head);
        const size = g.LFN > 1 ? clamp((g.FLZ ?? 0) * scale / 42, .36, .68)
          : clamp((g.FLZ ?? 0) * scale / 34, dense ? 0.45 : 0.55, 1.1);
        const at = layout.place(tip, rest, stalk, size * 32, stage.cut ? 0 : stage.size);
        const radius = size * 34;
        headExtent = Math.max(headExtent, Math.abs(at.x) + radius);
        headHeight = Math.max(headHeight, -at.y + radius);
        const stem = stage.cut ? '' : `<path d="M${n(tip.x)} ${n(tip.y)}L${n(at.x)} ${n(at.y)}" stroke="${palette.stem(looks.browning)}" stroke-width="1.6"/>`;
        const bloom = this.drawHead(stage, at, part, tile ? size * 1.22 : size, g.PTN ?? undefined, g.LFN > 1 && crowded);
        const scent = !stage.cut && stage.open > 0 && part.scent !== null ? this.drawScent(at, part.scent) : '';
        const group = `<g data-tip="${path}" data-stalk="${stalk}">${stem}${bloom}${scent}</g>`;
        if (mutated) branch += group;
        else flowers += group;
      }
    };
    drawSites([...model.cuts, ...model.heads].sort((a, b) => a.head - b.head), main, dna.genes, false);
    if (sport) drawSites(model.branchHeads, sport, dna.branch!.genes!, true);
    // Give taller trees more of the same plate, without moving the root.
    const rise = compound ? Math.min(435, 185 + dna.state.heightCm * .22) : 435;
    const halfWidth = compound ? (tile ? 138 : 166) : 144;
    const fit = Math.min(1, halfWidth / Math.max(extent + 16, headExtent), rise / Math.max(height + 34, headHeight));
    return `<g class="sway"><g transform="scale(${fit})">${ordinary}${flowers}${branch ? '<g class="branch">' + branch + '</g>' : ''}</g></g>`;
  }
}
