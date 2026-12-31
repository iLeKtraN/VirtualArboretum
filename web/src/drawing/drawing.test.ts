import { describe as group, expect, test } from 'vitest';
import { samples } from '../../preview/samples';
import { describe } from './describe';
import type { Looks } from './looks';
import { drawPlant } from './plant';
import { variationOf } from './variation';
import { drawWeather } from './weather';

const bloom = samples['Full bloom']!;
const count = (drawing: string, part: string) => drawing.split(part).length - 1;

group('the drawing', () => {
  test.each(Object.entries(samples))('%s can be drawn', (_, looks) => {
    for (const id of ['a', 'b', 'c']) {
      expect(drawPlant(looks, id)).not.toMatch(/NaN|undefined|Infinity/);
    }
  });

  test('is the same for the same plant and different for another', () => {
    expect(drawPlant(bloom, 'a')).toBe(drawPlant(bloom, 'a'));
    expect(drawPlant(bloom, 'a')).not.toBe(drawPlant(bloom, 'b'));
  });

  test('shows as many flowers and pods as there are', () => {
    expect(count(drawPlant(bloom, 'a'), 'class="head')).toBe(10);
    expect(count(drawPlant(samples['Spent flowers']!, 'a'), 'class="head spent')).toBe(5);
  });

  test('gives the mutated branch a place without moving the rest', () => {
    const alone = drawPlant({ ...bloom, branch: null }, 'a');
    const branch = { size: 0.5, part: bloom.plant };
    const without = drawPlant({ ...bloom, branch }, 'a').replace(/<g transform="[^"]*" class="branch">/, '|').split('|')[0]!;
    expect(alone.startsWith(without)).toBe(true);
    expect(count(drawPlant({ ...bloom, branch: { size: 1, part: null } }, 'a'), 'class="stub"')).toBe(1);
  });

  test('shows every flower of a bush, and gives new stems a place without moving the others', () => {
    for (const name of ['Shrub in bloom', 'Shrub, third year', 'Shrub with pods']) {
      expect(count(drawPlant(samples[name]!, 'a'), 'class="head'), name).toBe(samples[name]!.flowers.buds);
    }
    const stems = (many: number) => {
      const looks = samples['Shrub between flowers']!;
      return [...drawPlant({ ...looks, bush: { ...looks.bush!, stems: many } }, 'a').matchAll(/<g transform="([^"]*)"><g class="sway shoot">/g)].map((match) => match[1]);
    };
    expect(stems(9)).toHaveLength(9);
    expect(stems(9).slice(-5)).toEqual(stems(5)); // the newest are drawn first, behind the others
  });

  test('lets a bush turn in autumn, stand bare in winter and leaf out in spring', () => {
    const leaves = (name: string) => count(drawPlant(samples[name]!, 'a'), 'class="leaf');
    const full = leaves('Shrub between flowers');
    expect(leaves('Shrub, leaves turning')).toBe(full);
    expect(leaves('Shrub, late autumn') / full).toBeCloseTo(0.5, 0.7);
    expect(leaves('Shrub asleep')).toBe(0);
    expect(count(drawPlant(samples['Shrub asleep']!, 'a'), 'winter-buds')).toBeGreaterThan(5);
    expect(leaves('Shrub in spring')).toBe(full);
  });

  // Positions of the leaves' stalks: a step in growth must not make any of them jump.
  test('grows without jumps', () => {
    let before = positions(growing(0));
    for (let i = 1; i <= 400; i++) {
      const now = positions(growing(i / 400));
      before.forEach(([x, y], leaf) => {
        const [newX, newY] = now[leaf] ?? [x, y];
        expect(Math.hypot(newX - x, newY - y), `leaf ${leaf} at ${i}`).toBeLessThan(6);
      });
      before = now;
    }
  });
});

function growing(share: number): Looks {
  return {
    ...bloom, heightCm: 1 + 64 * share, leafPairs: 6.5 * share, sideShoots: 0, flowers: { pruned: 0, buds: 0, opened: 0, spent: 0, pods: 0 },
  };
}

// By pair, though every second one is drawn first. The two at the tip come last and are left out.
function positions(looks: Looks): [number, number][] {
  const drawn = [...drawPlant(looks, 'a').matchAll(/translate\((\S+) (\S+)\) rotate\(\S+\)" class="leaf/g)];
  const pairs = Math.ceil(looks.leafPairs);
  expect(drawn.length).toBe(pairs === 0 ? 0 : 2 * pairs + 2);
  return Array.from({ length: 2 * pairs }, (_, leaf) => {
    const pair = Math.floor(leaf / 2);
    const place = pair % 2 === 1 ? (pair - 1) / 2 : Math.floor(pairs / 2) + pair / 2;
    const match = drawn[2 * place + (leaf % 2)]!;
    return [Number(match[1]), Number(match[2])];
  });
}

group('the words', () => {
  test.each([
    ['Seed', 'A seed on the soil.'],
    ['Sprout', 'A plant about 2 cm tall, two seed leaves.'],
    ['Full bloom', 'A plant about 65 cm tall, seven pairs of leaves, ten red flowers.'],
    ['Setting seed', 'A plant about 65 cm tall, six pairs of leaves, one red flower, three spent flowers, six seed pods.'],
    ['Stressed', 'A plant about 65 cm tall, seven pairs of leaves, three buds, seven red flowers, leaves drooping.'],
    ['Double white branch', 'A plant about 65 cm tall, seven pairs of leaves, three buds, seven red flowers. One branch is different: double white flowers.'],
    ['Cut branch', 'A plant about 65 cm tall, seven pairs of leaves, three buds, seven red flowers. A stub where a branch was cut.'],
    ['Frost patterns', 'A plant about 65 cm tall, seven pairs of leaves, three buds, seven red flowers. One branch is different: frost patterns on its leaves.'],
    ['Frost patterns all over', 'A plant about 65 cm tall, seven pairs of leaves, ten red flowers, frost patterns on its leaves.'],
    ['Shrub, seedling', 'A plant about 5 cm tall, one pair of leaves.'],
    ['Shrub in bloom', 'A shrub about 130 cm tall, six woody stems, full of leaves, 22 white flowers.'],
    ['Shrub, leaves turning', 'A shrub about 130 cm tall, six woody stems, leaves turning red and gold.'],
    ['Shrub, late autumn', 'A shrub about 130 cm tall, six woody stems, red and gold leaves, many of them fallen.'],
    ['Shrub asleep', 'A shrub about 130 cm tall, six woody stems, bare twigs with winter buds.'],
    ['Shrub in spring', 'A shrub about 130 cm tall, six woody stems, new leaves coming out.'],
    ['Shrub, dead', 'A shrub about 130 cm tall, six woody stems, full of leaves, hanging down, brown all over.'],
    ['Shrub with a red branch', 'A shrub about 130 cm tall, six woody stems, full of leaves, 22 white flowers. One branch is different: double red flowers.'],
  ])('%s', (name, words) => expect(describe(samples[name]!)).toBe(words));
});

group('the weather', () => {
  const at = (temperature: number, rainMillimetres: number) => ({ temperature, rainMillimetres });

  test('shows rain and frost, and snow only as frost', () => {
    expect(drawWeather(null, 0) + drawWeather(at(8, 0), 0)).toBe('');
    expect(count(drawWeather(at(8, 5), 0), 'l-1.6 16')).toBeGreaterThan(count(drawWeather(at(8, 1), 0), 'l-1.6 16'));
    expect(drawWeather(at(-2, 1), 1)).toMatch(/frost-on-ground(?!.*class="rain")/);
    expect(drawWeather(at(-2, 9), 0.5) + drawWeather(at(2, 9), 0.5)).not.toMatch(/NaN|undefined/);
  });

  test('is in the words', () => {
    expect(describe(samples.Seed!, at(8, 1))).toBe('A seed on the soil. It is raining.');
    expect(describe(samples.Seed!, at(-1, 0))).toBe('A seed on the soil. There is frost on the ground.');
    expect(describe(samples.Seed!, at(8, 0))).toBe('A seed on the soil.');
  });

  test('brings out frost patterns while it freezes, and leaves them faint after that', () => {
    const patterned = samples['Frost patterns all over']!;
    const frost = (freezing: boolean) => Number(/class="frost"[^>]*opacity="([^"]*)"/.exec(drawPlant(patterned, 'a', 1, freezing))![1]);
    expect(frost(true)).toBeGreaterThan(frost(false) + 0.3);
    expect(drawPlant(samples['Full bloom']!, 'a', 1, true)).toBe(drawPlant(samples['Full bloom']!, 'a', 1, false));
    expect(describe(patterned, at(-1, 0))).toMatch(/frost patterns on its leaves\. There is frost on the ground\. Its frost patterns shine in the cold\.$/);
    expect(describe(patterned, at(3, 0))).not.toContain('shine');
  });
});

test('variation is spread evenly from -1 to 1', () => {
  const values = Array.from({ length: 2000 }, (_, i) => variationOf('plant')(`leaf ${i}`));
  expect(Math.min(...values)).toBeGreaterThanOrEqual(-1);
  expect(Math.max(...values)).toBeLessThanOrEqual(1);
  expect(values.filter((value) => value < -0.5).length / 2000).toBeCloseTo(0.25, 1);
  expect(values.reduce((sum, value) => sum + value) / 2000).toBeCloseTo(0, 1);
});
