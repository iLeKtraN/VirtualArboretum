import type { Dna, ShownGenes } from '../page/api';
import { draw } from './draws';
import { headSlots } from './heads';
import type { Flowers } from './looks';

// Only the structural subset of v1 is needed. The shared examples predate swelling.
type GrowthGenes = Pick<ShownGenes, 'THK' | 'PHY' | 'BRP' | 'BRA' | 'BLR' | 'API' | 'GRV' | 'LEN'
  | 'LVS' | 'LFL' | 'LFP' | 'FLN'> & Partial<Pick<ShownGenes, 'SWL' | 'SWP' | 'ORT'>>;
interface Growth {
  genes: GrowthGenes;
  state: Omit<Dna['state'], 'droop'>;
  branch: { path: string; size: number; genes: GrowthGenes | null } | null;
}

export type Point = [number, number, number];
export interface Shoot {
  path: string;
  points: Point[];
  diameters: number[];
  mutated: boolean;
}
interface Leaf {
  path: string;
  base: Point;
  direction: Point;
  length: number;
  mutated: boolean;
}
interface Site { head: number; path: string; stalk: number }

const up: Point = [0, 1, 0];
const rad = Math.PI / 180;
const clip = (v: number, min: number, max: number) => Math.max(min, Math.min(max, v));
const scale = ([x, y, z]: Point, k: number): Point => [x * k, y * k, z * k];
const add = (a: Point, b: Point): Point => [a[0] + b[0], a[1] + b[1], a[2] + b[2]];
const cross = ([x, y, z]: Point, [u, v, w]: Point): Point => [y*w-z*v, z*u-x*w, x*v-y*u];
const unit = (v: Point) => scale(v, 1 / Math.hypot(...v));
const perpendicular = (v: Point, t: Point) =>
  add(v, scale(t, -(v[0]*t[0] + v[1]*t[1] + v[2]*t[2])));
const rotate = (a: Point, b: Point, angle: number) =>
  add(scale(a, Math.cos(angle)), scale(b, Math.sin(angle)));

const pathParts = (path: string) => path.split(/[/.]/).map(Number);

export function pathOrder(a: string, b: string): number {
  return compareParts(pathParts(a), pathParts(b));
}

function compareParts(left: number[], right: number[]): number {
  // Stem number first within a depth, then numeric node and place pairs.
  if (left.length !== right.length) return left.length - right.length;
  const first = left.findIndex((value, i) => value !== right[i]);
  return first < 0 ? 0 : left[first]! - right[first]!;
}

const arrangement = { opposite: [2, 90], alternate: [1, 137.507764], whorl: [3, 60] } as const;
const branchHeadCount = 2;

/** Plant language v1 §4. All points are in cm at rest, with y up.
 * Children and leaves share their attachment point with the parent. */
export function generate(id: string, dna: Growth, flowers: Flowers) {
  const { genes, state, branch } = dna;
  const shoots: Shoot[] = [];
  const leaves: Leaf[] = [];
  const tips: string[] = [];
  const stubs: { path: string; base: Point }[] = [];
  const xi = (path: string, purpose: string) => 2 * draw(id, path, purpose) - 1;
  const flowering = state.nodes > 0 && state.floweringStems !== null && genes.ORT !== 'none';

  function grow(path: string, g: GrowthGenes, base: Point, t: Point, e: Point,
    length: number, diameter: number, nodes: number, depth: number, bears: boolean, mutated: boolean) {
    const points = [base], diameters = [diameter];
    shoots.push({ path, points, diameters, mutated });
    if (nodes === 0) {
      points.push(add(base, scale(t, length)));
      diameters.push(diameter / 3);
      return;
    }
    const [places, turn] = arrangement[g.PHY];
    const kept = g.LVS * (1 - state.leavesFallen);
    const last = Math.ceil(nodes - 1e-9);
    if (bears && !mutated && draw(id, path, 'flower') < (g.FLN ?? 0)) tips.push(path);

    for (let j = 1; j <= last; j++) {
      const node = path + '/' + j;
      if (j > 1) {
        const bend = add(scale(perpendicular(up, t), rad * 12 * g.GRV), scale(e, rad * 6 * xi(node, 'turn')));
        const angle = Math.min(Math.hypot(...bend), rad * 20);
        if (angle > 1e-9) {
          t = unit(rotate(t, unit(bend), angle));
          e = unit(perpendicular(e, t));
        }
      }
      const remaining = nodes - j + 1;
      const grown = Math.min(1, remaining);
      const u = Math.min(1, j / nodes);
      const at = add(points[j - 1]!, scale(t, length / nodes * grown));
      const swelling = (g.SWL ?? 0) * Math.exp(-(((u - (g.SWP ?? 0)) / 0.2) ** 2));
      const width = diameter * Math.max(0.1, (1 - 2*u/3) * (1 + swelling));
      points.push(at);
      diameters.push(width);

      const f = cross(t, e);
      const radial = (place: number) =>
        rotate(e, f, rad * ((j - 1) * turn + (place === 0 ? 180 : (place - 1) * 360) / places));
      const child = (key: string, r: Point, childGenes: GrowthGenes, size: number, sport: boolean) => {
        const angle = rad * clip(childGenes.BRA + 3 * xi(key, 'angle'), 5, 95);
        grow(key, childGenes, at, rotate(t, r, angle), rotate(r, t, -angle),
          size, width / 2, clip(nodes * size / length, 1, 24), depth + 1, bears, sport);
      };
      if (branch?.path === node + '.0') {
        const bg = branch.genes;
        if (!bg) stubs.push({ path: branch.path, base: at });
        else if (branch.size > 0) {
          child(branch.path, radial(0), bg, length * bg.BLR * Math.max(0.25, 1 - bg.API * u) * branch.size, true);
        }
      }

      const canBranch = depth < 3 && j < last && (depth > 0 || (state.branchesFrom !== null && j >= state.branchesFrom));
      for (let p = 1; p <= places; p++) {
        const key = node + '.' + p;
        const r = radial(p);
        if (canBranch && draw(id, key, 'branch') < g.BRP) {
          const size = length * g.BLR * (1 - g.API * u) * clip((nodes - j) / 3, 0, 1) * (1 + 0.1 * xi(key, 'length'));
          if (size >= state.heightCm * 0.03 && size > 0) {
            child(key, r, g, size, mutated);
            if (depth === 0) continue;
          }
        }
        const size = g.LFL * clip(remaining / 3, 0.35, 1) * grown * state.leafSize;
        if (kept > 0 && j > nodes * (1 - kept) + 1e-9 && size > 0) {
          const angle = rad * clip(g.LFP + 5 * xi(key, 'leaf'), 0, 120);
          leaves.push({ path: key, base: at, direction: rotate(t, r, angle), length: size, mutated });
        }
      }
    }
  }

  for (let b = 1; b <= Math.ceil(state.stems); b++) {
    const path = String(b);
    const grown = Math.min(1, state.stems - b + 1);
    const length = state.heightCm * (b === 1 ? 1 : 0.9 + 0.12 * xi(path, 'length')) * grown;
    const bearing = b === 1 ? 0 : rad * (137.507764 * (b - 2) + 20 * xi(path, 'bearing'));
    const lean = b === 1 ? 0 : rad * clip(genes.LEN * (1 + 0.4 * xi(path, 'lean')), 0, 85);
    const outward: Point = [Math.cos(bearing), 0, Math.sin(bearing)];
    const base = scale(outward, b === 1 ? 0 : state.heightCm * genes.THK);
    const t = rotate(up, outward, lean);
    grow(path, genes, base, t, unit(perpendicular([1, 0, 0], t)), length, length * genes.THK,
      state.nodes * grown, 0, flowering && b <= (state.floweringStems ?? 0), false);
  }

  // Parse each path once. Tips share their numeric sort keys with shoots.
  const parts = new Map(shoots.map(s => [s.path, pathParts(s.path)]));
  shoots.sort((a, b) => compareParts(parts.get(a.path)!, parts.get(b.path)!));
  tips.sort((a, b) => compareParts(parts.get(a)!, parts.get(b)!));
  const heads: Site[] = [], cuts: Site[] = [], branchHeads: Site[] = [];
  if (flowering) {
    const count = tips.length || 1;
    headSlots(flowers).forEach((index, head) => {
      const site = { head, path: tips[head % count] ?? '1', stalk: Math.floor(head / count) + 1 };
      (index === null ? cuts : heads).push(site);
    });
    if (branch?.genes && branch.genes.ORT !== 'none' && branch.size > 0) {
      for (let head = 0; head < branchHeadCount; head++) branchHeads.push({ head, path: branch.path, stalk: head + 1 });
    }
  }
  return { shoots, leaves, tips, heads, cuts, branchHeads, stubs };
}
