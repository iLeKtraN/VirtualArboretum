import { expect, test } from 'vitest';
import { inFlower, late, sown } from '../../../contract/samples/garden';
import { twoFlowerings } from '../../../contract/samples/replay-pods';
import { discovered } from '../../../contract/samples/plant';
import { liveLooks, replayMoments } from '../page/liveLooks';
import { drawPlace } from './garden';
import { generate } from './geometry';
import { between } from './picture';
import { drawPlant, drawPlantAlone, drawPressed } from './plant';

test.each([...sown.plants, ...inFlower.plants, ...late.plants, discovered])('live $stage $id', plant => {
  const looks = liveLooks(plant);
  const svg = drawPlantAlone(looks, plant.id, 0, false);
  expect(svg).not.toMatch(/NaN|Infinity|undefined/);
  expect(drawPlace(plant.spot, { looks, id: plant.id }, null, 0)).toContain(svg);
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
