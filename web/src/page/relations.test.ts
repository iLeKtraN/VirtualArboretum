import { expect, test } from 'vitest';
import type { Relative } from './api';
import { describeLine, describeWaiting } from './family';
import { ancestorsOf, offspringOf } from './relations';

const relative = (id: string, seed?: string, pollen: string | null = seed ?? null): Relative => ({
  plant: { id, name: id, kind: null, plantedAt: '', stage: 'flowering', diedAt: null, causeOfDeath: null, takenOutAt: null, isInGarden: true },
  parents: seed === undefined ? null : { seed: { id: seed, name: seed }, pollen: pollen === null ? null : { id: pollen, name: pollen }, isPollenUnknown: pollen === null && seed !== undefined },
  looks: null, traits: [],
});

// Amber and White had Child; Child had Own by itself and Back with White; Own had Last with an unknown one.
const all = [relative('Amber'), relative('White'), relative('Child', 'White', 'Amber'), relative('Own', 'Child'), relative('Back', 'White', 'Child'), relative('Last', 'Own', null)];
const find = (id: string) => all.find(({ plant }) => plant.id === id)!;
const ids = (relatives: (Relative | null)[]) => relatives.map((one) => one?.plant.id ?? null);

test('ancestors come in couples, generation by generation', () => {
  const [parents, grandparents, before, ...more] = ancestorsOf(find('Last'), all);
  expect(parents!.map(({ seed, pollen, isOwnPollen }) => [...ids([seed, pollen]), isOwnPollen])).toEqual([['Own', null, false]]);
  expect(grandparents!.map(({ seed, pollen, isOwnPollen }) => [...ids([seed, pollen]), isOwnPollen])).toEqual([['Child', 'Child', true]]);
  expect(before!.map(({ child, seed, pollen }) => ids([child, seed, pollen]))).toEqual([['Child', 'White', 'Amber']]);
  expect(more).toEqual([]);
  expect(ancestorsOf(find('Amber'), all)).toEqual([]);
});

test('offspring come by parents', () => {
  const [children, grandchildren, ...more] = offspringOf(find('White'), all);
  expect(children!.map(({ words, plants }) => [words.withOther, ids(plants)])).toEqual([['With Amber', ['Child']], ['With Child', ['Back']]]);
  expect(grandchildren!.map(({ words, plants }) => [words.ofBoth, ids(plants)])).toEqual([['Of Child, with its own pollen', ['Own']], ['Of White and Child', ['Back']]]);
  expect(more.flat().map(({ words }) => words.ofBoth)).toEqual(['Of Own and an unknown plant']);
  expect(offspringOf(find('Last'), all)).toEqual([]);
});

test.each([
  ['growing', 3, 0, 'So far 3 have flowered in the first generation and 0 in the next, and they all look alike.'],
  ['growing', 1, 0, 'So far 1 has flowered in the first generation and 0 in the next.'],
  ['ready', 5, 6, 'This line has come true: 5 plants in one generation and 6 in the next all look alike'],
  ['looks_like_another', 5, 6, 'it looks just like White button'],
] as const)('a line that is %s', (state, first, second, words) => {
  expect(describeLine({ state, first, second, like: 'White button', waiting: [] })).toContain(words);
});

test('a line tells how many of its plants have shown the traits that wait for something', () => {
  const line = { state: 'growing', first: 6, second: 4, like: null } as const;
  expect(describeWaiting({ ...line, waiting: [] })).toBe('');
  expect(describeWaiting({ ...line, waiting: [{ trait: 'Touch-closing leaves', plants: 10 }] })).toBe('Seen so far: Touch-closing leaves on 10 of 10.');
  expect(describeWaiting({ ...line, waiting: [{ trait: 'Frost-patterned leaves', plants: 6 }] }))
    .toBe("Seen so far: Frost-patterned leaves on 6 of 10. The others may not have had the chance to show it, or they don't carry it.");
});
