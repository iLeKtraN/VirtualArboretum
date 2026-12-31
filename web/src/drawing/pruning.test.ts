import { expect, test } from 'vitest';
import { samples } from '../../preview/samples';
import { describe } from './describe';
import type { Looks } from './looks';
import { between } from './picture';
import { drawPlant, drawPlantAlone, drawPressed } from './plant';

const heads = (svg: string) => new Map(Array.from(
  svg.matchAll(/<g transform="([^"]*)" class="head(?: spent)?" data-head="(\d+)">/g),
  ([, transform, number]) => [Number(number), transform],
));

test.each(['Full bloom', 'Shrub in bloom'])('%s keeps surviving heads in place through repeated cuts and regrowth', (name) => {
  const plant = samples[name]!;
  const total = plant.bush ? 26 : 12; // includes the extra stalks beyond the tips
  const stage = (pruned: number, buds: number): Looks => ({
    ...plant, flowers: { pruned, buds, opened: total - pruned, spent: Math.max(0, total - 2 - pruned), pods: 0 },
  });
  for (const draw of [
    (looks: Looks) => drawPlant(looks, 'a'),
    (looks: Looks) => drawPlantAlone(looks, 'a', 0, false),
    (looks: Looks) => drawPressed(looks, 'a').shapes,
  ]) {
    const original = heads(draw(stage(0, total)));
    expect(original.size).toBe(total);
    for (const cut of [2, total - 2, total - 1, total]) {
      const svg = draw(stage(cut, total - cut + 0.4));
      const remaining = heads(svg);
      expect(svg.match(/class="cut-stalk"/g)).toHaveLength(cut);
      expect(remaining.size).toBe(total - cut + 1);
      for (let i = 0; i < total; i++) {
        expect(remaining.get(i)).toBe(i < cut ? undefined : original.get(i));
      }
      expect(remaining.has(total)).toBe(true);
    }
  }
});

test('remaining counts start at the oldest uncut head, including pods and partial buds', () => {
  const plant = samples['Full bloom']!;
  const draw = (pruned: number, buds: number) => drawPlant({
    ...plant, flowers: { pruned, buds, opened: 3, spent: 2, pods: 1 },
  }, 'a');
  const svg = draw(2, 3.4);
  expect([...heads(svg).keys()].sort()).toEqual([2, 3, 4, 5]);
  expect(svg).toContain('class="head spent" data-head="3"');
  expect(svg).not.toEqual(draw(2, 4));
  expect(heads(draw(3, 3.4)).has(6)).toBe(true);
});

test('replay holds the whole flower state until the cut or reset, then resumes growth', () => {
  const before = samples['Spent flowers']!;
  const cut = samples['After pruning']!;
  const growing = samples['Replacement buds']!;
  for (const [from, to] of [[before, cut], [growing, before]] as const) {
    expect(between(from, to, 0.99).flowers).toEqual(from.flowers);
    expect(between(from, to, 1).flowers).toEqual(to.flowers);
  }
  expect(between(cut, growing, 0.5).flowers.buds).toBeCloseTo(4.7);
  expect(describe(cut)).toContain('six cut flower stalks');
  expect(describe(before)).not.toContain('cut flower stalk');
});
