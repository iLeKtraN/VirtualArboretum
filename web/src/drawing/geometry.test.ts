import { expect, test } from 'vitest';
import reference from '../../../contract/plant-language-examples.json';
import { discovered } from '../../../contract/samples/plant';
import { liveLooks } from '../page/liveLooks';
import { draw } from './draws';
import { generate, pathOrder } from './geometry';

test.each(reference.draws)('GL-1 $part $purpose', ({ part, purpose, first4Bytes }) => {
  expect(draw(reference.id, part, purpose) * 2 ** 32).toBe(first4Bytes);
});

function structuralGenes(genes: typeof reference.examples[number]['genes']) {
  const { PHY } = genes;
  if (PHY !== 'opposite' && PHY !== 'alternate' && PHY !== 'whorl') throw Error(PHY);
  return { ...genes, PHY } as const;
}

test.each(reference.examples)('$title', ({ id, genes, state, branch, flowers, expected }) => {
  const dna = {
    genes: structuralGenes(genes), state,
    branch: branch && { ...branch, genes: branch.genes && structuralGenes(branch.genes) },
  };
  const model = generate(id, dna, {
    buds: flowers?.count ?? 0, opened: 0, spent: 0, pods: flowers?.pods.length ?? 0, pruned: flowers?.pruned ?? 0,
    sites: { flowering: 1, ordinary: flowers?.pods ?? [], branch: [] },
  });
  expect(model.shoots).toHaveLength(expected.shootCount);
  expect(model.leaves).toHaveLength(expected.leaves);
  expect(model.tips).toEqual(expected.tips);
  expect(model.heads).toEqual(expected.heads);
  expect(model.branchHeads).toEqual(expected.branchHeads);
  expect(model.stubs.map(s => s.path)).toEqual(expected.stub ? [expected.stub] : []);
  expected.shoots?.forEach(({ path, base, tip, thickness, internodes }, i) => {
    const { points, path: actual, diameters } = model.shoots[i]!;
    expect(actual).toBe(path);
    expect(points).toHaveLength(internodes + 1);
    const measured = [...points[0]!, ...points.at(-1)!, diameters[0]!];
    [...base, ...tip, thickness].forEach((value, j) => {
      expect(Math.abs(measured[j]! - value), path + ' coordinate ' + j).toBeLessThanOrEqual(0.001);
    });
  });
});

test('depth precedes numeric stem, node and place', () => {
  expect(['1/10.1', '10', '1/2.2', '2', '1/2.1/1.1'].sort(pathOrder))
    .toEqual(['2', '10', '1/2.2', '1/10.1', '1/2.1/1.1']);
});

test('no head fallback while asleep or without flower organs', () => {
  const { dna, id } = discovered;
  for (const input of [
    { ...dna, state: { ...dna.state, floweringStems: null } },
    { ...dna, genes: { ...dna.genes, ORT: 'none' as const } },
  ]) {
    expect(generate(id, input, liveLooks(discovered).flowers)).toMatchObject({ tips: [], heads: [], branchHeads: [] });
  }
});
