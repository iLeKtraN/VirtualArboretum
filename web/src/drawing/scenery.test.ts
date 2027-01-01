import { expect, test } from 'vitest';
import scenery from '../../../contract/scenery.json';
import type { Looks } from './looks';
import { drawPlantAlone } from './plant';

test.each(scenery.templates)('scenery $code can be drawn with stable local variation', ({ code, views }) => {
  const { looks, dna } = views.inLeaf;
  const plant = { ...looks, dna } as Looks;
  const draw = (id: string) => drawPlantAlone(plant, id, 0, false, true);
  const first = draw(code + '/1');
  expect(first).toContain('<path');
  expect(first).not.toMatch(/NaN|Infinity|undefined/);
  expect(draw(code + '/1')).toBe(first);
  expect(draw(code + '/2') === first).toBe(false);
});
