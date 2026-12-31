import { expect, test } from 'vitest';
import { discovered } from '../../../contract/samples/plant';
import { samples } from '../../preview/samples';
import { gardenLongitude, sunTurn, tracksSun } from '../page/sun';
import { describe } from './describe';
import type { Looks } from './looks';
import { between, replayFrame } from './picture';
import { drawPlant, drawPressed } from './plant';

const bloom = samples['Full bloom']!;
const draw = (looks: Looks) => drawPlant(looks, 'same plant');
const numbers = (svg: string) => [...svg.matchAll(/data-head="(\d+)"/g)].map((match) => match[1]);

test.each(['weeping', 'corkscrew'] as const)('%s changes growth independently of temporary droop', (stemHabit) => {
  const bent = { ...bloom, plant: { ...bloom.plant, stemHabit } };
  expect(draw(bent)).not.toBe(draw(bloom));
  expect(draw(bent)).not.toBe(draw({ ...bent, droop: 0.5 }));
  expect(numbers(draw(bent))).toEqual(numbers(draw(bloom)));
  expect(describe(bent)).toContain(stemHabit);
});

test('closed moon flowers preserve immature buds, spent heads and pods', () => {
  const looks = { ...samples['Waiting for the full moon']!, flowers: { buds: 6, opened: 5, pods: 1, spent: 2, pruned: 0 } };
  const svg = draw(looks);
  expect(svg.match(/moon-closed/g)).toHaveLength(3);
  expect(svg).toContain('data-head="0" data-pod');
  expect(svg).toContain('class="head spent" data-head="1"');
  expect(svg).toContain('class="head" data-head="5"');
  expect(svg).not.toContain('class="sheen"');
  expect(describe(looks)).toContain('waiting for the full moon');
  expect(draw(samples['Moon-sensitive branch']!).match(/moon-closed/g)).toHaveLength(2);
});

test('replay waits for the recorded moon change and branch discovery', () => {
  const closed = samples['Waiting for the full moon']!;
  const open = samples['Full moon']!;
  expect(draw(replayFrame(closed, open, 0.99))).toContain('moon-closed');
  expect(draw(replayFrame(closed, open, 1))).toContain('class="sheen"');
  const before = samples['Yellow branch']!;
  const after = samples['Moon-sensitive branch']!;
  expect(replayFrame(before, after, 0.99).branch?.part?.moonBloom).toBeNull();
  expect(replayFrame(before, after, 1).branch?.part?.moonBloom?.isOpen).toBe(false);
});

test('petal highlights survive pressing and respond to strength', () => {
  const open = samples['Full moon']!;
  expect(drawPressed(open, 'a').shapes).toContain('class="sheen"');
  expect(draw({ ...open, plant: { ...open.plant, iridescence: 0.4 } })).not.toEqual(draw(open));
  expect(draw(bloom)).not.toContain('class="sheen"');
});

test('sap wraps at red and only grows at assigned wounds', () => {
  const cuts = samples['Crystal sap']!;
  const withHue = (sapHue: number) => draw({ ...cuts, plant: { ...cuts.plant, sapHue } });
  expect(withHue(1)).toBe(withHue(0));
  expect(withHue(0.5)).not.toBe(withHue(0));
  expect(withHue(0).match(/class="crystals"/g)).toHaveLength(7);
  expect(draw({ ...bloom, plant: cuts.plant })).not.toContain('crystals');
});

test('only the assigned branch pod responds when the branch alone has the trait', () => {
  const looks = {
    ...bloom, branch: { size: 1, part: { ...bloom.plant, podSound: 'rattling' as const } },
    flowers: { ...bloom.flowers, sites: { flowering: 1, ordinary: [1], branch: [0] } },
  };
  expect(draw(looks).match(/dry-pod rattling/g)).toHaveLength(1);
  expect(describe(looks)).toContain('pods that rattle');
  expect(draw(samples['Popping pods']!)).toContain('dry-pod popping');
});

test('the sun crosses the drawing by local solar time and needs daylight and outdoor context', async () => {
  expect(await gardenLongitude('8428d55ffffffff')).toBeTypeOf('number');
  expect(sunTurn('2027-04-01T06:00:00Z', 0)).toBeCloseTo(-1);
  expect(sunTurn('2027-04-01T06:00:00Z', 180)).toBeCloseTo(1);
  const east = samples['Following the sun · morning']!;
  const west = samples['Following the sun · evening']!;
  expect(tracksSun({ ...discovered, looks: east, spot: 'outdoors' })).toBe(true);
  expect(tracksSun({ ...discovered, looks: east, spot: 'greenhouse' })).toBe(false);
  expect(draw(east)).not.toBe(draw(west));
  expect(draw({ ...east, isDaylight: false })).toBe(draw({ ...west, isDaylight: false }));
  expect(draw(between(east, west, 0.5))).toBe(draw({ ...east, sunTurn: undefined }));
});
