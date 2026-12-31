import { expect, test } from 'vitest';
import { inFlower, late, sown } from '../../../contract/samples/garden';
import { twoFlowerings } from '../../../contract/samples/replay-pods';
import { outgrowing, underTheCeiling } from '../../../contract/samples/tree';
import { discovered } from '../../../contract/samples/plant';
import { Canopy } from './canopy';
import { Palette } from './organs';
import { describe } from './describe';
import { liveLooks, replayMoments } from '../page/liveLooks';
import { drawPlace } from './garden';
import { generate } from './geometry';
import { largeSpecimens } from '../../preview/samples';
import { restingPlant } from './restingPlant';
import { between } from './picture';
import { drawPlant, drawPlantAlone, drawPressed } from './plant';

test.each([...sown.plants, ...inFlower.plants, ...late.plants, discovered, outgrowing, underTheCeiling])('live $stage $id', plant => {
  const looks = liveLooks(plant);
  const svg = drawPlantAlone(looks, plant.id, 0, false);
  expect(svg).not.toMatch(/NaN|Infinity|undefined/);
  const tile = drawPlace(plant.spot, { looks, id: plant.id }, null, 0);
  expect(tile).not.toMatch(/NaN|Infinity|undefined/);
  const identities = (s: string) => s.match(/data-(?:shoot|tip|stalk|head|branch-head)="[^"]+"/g);
  expect(identities(tile)).toEqual(identities(svg));
  expect(drawPlant(looks, plant.id, 0)).toContain(svg);
  if (!plant.dna.state.heightCm) {
    expect(svg).toContain('class="seed"');
    return;
  }
  const model = generate(plant.id, plant.dna, looks.flowers);
  for (const shoot of model.shoots) expect(svg).toContain(`data-shoot="${shoot.path}"`);
  for (const site of [...model.heads, ...model.cuts, ...model.branchHeads]) {
    expect(svg).toContain(`data-tip="${site.path}" data-stalk="${site.stalk}"`);
  }
  if (plant.dna.branch?.genes) expect(svg).toContain('class="branch"');
  if (plant.dna.branch?.genes === null) expect(svg).toContain('class="stub"');
});

test('seed leaves are separate from the generated foliage and absent in winter', () => {
  const young = inFlower.plants[3]!, resting = inFlower.plants[4]!;
  expect(drawPlant(liveLooks(young), young.id)).toContain('class="seed-leaves"');
  const winter = drawPlant(liveLooks(resting), resting.id);
  expect(winter).not.toContain('class="seed-leaves"');
  expect(winter).toContain('class="winter-buds"');
});

test('two flowerings reuse the protected sites when given the same DNA', () => {
  // Replay supplies historical counts and assignments only. Hold geometry fixed for this check.
  const { id, dna } = discovered;
  const cuts = replayMoments(twoFlowerings).filter(m => m.looks.flowers.pruned === 2);
  expect(cuts.map(m => m.flowering)).toEqual([1, 1, 2, 2]);
  const before = generate(id, dna, { buds: 5, opened: 4, spent: 2, pods: 2, pruned: 0 });
  for (const { looks } of cuts) {
    const model = generate(id, dna, looks.flowers);
    expect(model.cuts).toEqual([before.heads[1], before.heads[3]]);
    expect(model.heads.slice(0, 3)).toEqual([before.heads[0], before.heads[2], before.heads[4]]);
  }
});

test('unknown and missing languages and pressed drawings preserve the original illustration', () => {
  const { id, dna, looks } = discovered;
  const original = drawPlant(looks, id);
  expect(drawPlant({ ...looks, dna: null }, id)).toBe(original);
  expect(drawPlant({ ...looks, dna: { ...dna, language: 2 } }, id)).toBe(original);
  expect(drawPressed({ ...looks, dna }, id)).toEqual(drawPressed(looks, id));
});

test.each(largeSpecimens)('$name keeps every shoot and flower at both drawing sizes', ({ looks, id }) => {
  const model = generate(id, looks.dna!, looks.flowers);
  const close = drawPlant(looks, id);
  const tile = drawPlace('outdoors', { looks, id }, null, 0);
  expect(close).not.toEqual(tile);
  for (const svg of [close, tile]) {
    expect(svg).not.toMatch(/NaN|Infinity|undefined/);
    const paths = [...svg.matchAll(/data-shoot="([^"]+)"/g)].map(m => m[1]);
    expect(paths.sort()).toEqual(model.shoots.map(s => s.path).sort());
    const sites = [...svg.matchAll(/data-tip="([^"]+)" data-stalk="(\d+)"[^]*?data-(branch-)?head="(\d+)"/g)];
    expect(sites.map(([, path, stalk, branch, head]) => ({ path, stalk: Number(stalk), head: Number(head), branch: !!branch })))
      .toEqual([...model.heads.map(s => ({ ...s, branch: false })), ...model.branchHeads.map(s => ({ ...s, branch: true }))]);
    const bands = [...svg.matchAll(/class="foliage" d="([^"]+)"/g)];
    expect(bands.flatMap(b => b[1]!.match(/M/g) ?? [])).toHaveLength(model.leaves.filter(l => !l.mutated).length);
  }
});

test('Goldenbough previews retain each age and the same mutated branch', () => {
  const trees = largeSpecimens.filter(s => s.name.startsWith('Goldenbough'));
  expect(new Set(trees.map(t => t.name)).size).toBe(3);
  expect(trees.map(t => t.looks.heightCm)).toEqual([320, 560, 800]);
  for (const { id, looks } of trees) {
    const dna = looks.dna!;
    expect(dna.genes).toMatchObject({ FLC: 'yellow', FLZ: 14, LFN: 9 });
    expect(dna.branch?.genes?.GRV).toBe(-0.6);
    expect(restingPlant(id, dna, looks.flowers).branchHeads.map(h => h.path)).toEqual(['1/6.0', '1/6.0']);
  }
});

test.each([2, 8, 9, 41])('a close compound leaf has %i leaflets, including a terminal only for odd counts', LFN => {
  const canopy = new Canopy({ ...outgrowing.dna.genes, LFN }, false);
  canopy.add({ x: 0, y: 0, angle: 0 }, 70, 0, .7);
  const d = canopy.paint(new Palette(0), 0, 0, true).match(/class="foliage" d="([^"]+)"/)?.[1];
  // Two quadratic sides per blade. The tip of the terminal blade is at 70 px.
  expect(d?.match(/Q/g)).toHaveLength(2 * LFN);
  expect(d?.includes(' 700 0Q')).toBe(LFN % 2 === 1);
});

test('compound foliage keeps its branch and refreshes with light, pose, flower state and detail', () => {
  const { id, looks } = largeSpecimens.find(s => s.looks.heightCm === 800)!;
  const dna = looks.dna!;
  const close = drawPlant(looks, id);
  expect(describe(looks)).toContain('nine leaflets');
  expect(close).toContain('sport-foliage');
  expect(drawPlant(structuredClone(looks), id)).toBe(close);
  expect(drawPlant(looks, id, 1)).not.toBe(close);
  expect(drawPlant({ ...looks, dna: { ...dna, state: { ...dna.state, droop: .15 } } }, id)).not.toBe(close);
  expect(drawPlant({ ...looks, flowers: { ...looks.flowers, opened: 0 } }, id)).not.toBe(close);
  const tile = drawPlantAlone(looks, id, 0, false, true);
  expect(tile).not.toBe(drawPlantAlone(looks, id, 0, false));
  expect(drawPlant(looks, id)).toBe(close);
});

test('an emerging stem below the first node tolerance has no invalid projection', () => {
  const { id, dna } = discovered;
  const looks = liveLooks(discovered);
  const state = { ...dna.state, stems: 1 + Number.EPSILON };
  expect(drawPlant({ ...looks, dna: { ...dna, state } }, id)).not.toMatch(/NaN|Infinity|undefined/);
});

test('only pose and appearance changes can reuse the same geometry', () => {
  const { id, dna } = discovered;
  const { flowers } = liveLooks(discovered);
  const model = restingPlant(id, dna, flowers);
  expect(restingPlant(id, { ...dna, state: { ...dna.state, droop: 1 } }, { ...flowers, opened: 0 })).toBe(model);
  expect(restingPlant(id, dna, { ...flowers, sites: { flowering: 1, ordinary: [0], branch: [] } })).not.toBe(model);
  expect(restingPlant(id, dna, { ...flowers, pruned: 0 })).not.toBe(model);
  expect(restingPlant(id, { ...dna, state: { ...dna.state, nodes: 2 } }, flowers)).not.toBe(model);
  const [early, late] = largeSpecimens;
  expect(restingPlant(id, early!.looks.dna!, flowers)).not.toBe(restingPlant(id, late!.looks.dna!, flowers));
});

test('the broad tree shows lobes in close-up and simplifies them in the bed', () => {
  const { id, looks } = largeSpecimens.find(s => !s.looks.branch)!;
  const dna = looks.dna!;
  const smooth = { ...looks, dna: { ...dna, genes: { ...dna.genes, LOB: 0 } } };
  expect(drawPlant(looks, id)).not.toBe(drawPlant(smooth, id));
  expect(drawPlace('outdoors', { looks, id }, null, 0)).toBe(drawPlace('outdoors', { id, looks: smooth }, null, 0));
});

test('DNA alone changes the drawing, and discovery alone does not switch on a glow', () => {
  const { id, dna } = discovered;
  const looks = liveLooks(discovered);
  const first = drawPlant(looks, id);
  expect(dna.genes.LUM).toBe(true);
  expect(first).not.toContain('class="glow');
  const next = { ...looks, dna: { ...dna, genes: { ...dna.genes, BRP: 0, LFL: 9 } } };
  expect(drawPlant(next, id)).not.toBe(first);
  expect(between(looks, next, 0.5).dna?.genes).toEqual(next.dna.genes);
  expect(drawPlant(looks, id)).toBe(first);
});
