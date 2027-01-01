import { describe as describePicture, describePacket } from '../drawing/describe';
import { shelf } from '../../../contract/samples/seeds';
import { describe, expect, test } from 'vitest';
import { newRequestId, type HistoryLine, type Meter, type PastPlant, type Place, type Plant } from './api';
import { describeCall, describeCareForAll, describeClimate, describeCondition, describeEvent, describeFrost, describeMeter, describeOrigin, describeSeason, describeNeed, describePast, describeShelfTime, describeSize, describeStage, describeWeather, describeWinter, describeSeed, describeSapling, formatDateAndYear, heightRange, partOfDay } from './words';

// A Thursday, in the time zone of whoever runs the tests.
const at = (day: number, hour: number, minute = 0) => new Date(2026, 11, day, hour, minute);
const now = at(24, 14, 30);

describe('when a need comes', () => {
  test.each([
    [at(24, 15, 10), 'within the hour'],
    [at(24, 17), 'in a few hours'],
    [at(24, 20), 'this evening'],
    [at(25, 3), 'tonight'],
    [at(25, 13), 'tomorrow afternoon'],
    [at(26, 2), 'tomorrow night'],
    [at(27, 8), 'on Sunday morning'],
    [at(28, 1), 'on Sunday night'],
  ])('%s', (time, words) => expect(partOfDay(time, now)).toBe(words));

  test('a week or more away has a date', () => expect(partOfDay(at(31, 20), now)).toMatch(/^on .*31.* evening$/));

  test('is left out when it is not in sight', () => {
    const meter: Meter = { level: 0.8, needBelow: 0.35, isNeededNow: false, neededAt: null };
    expect(describeNeed(meter, 'water', now)).toBe('');
    expect(describeNeed({ ...meter, neededAt: at(25, 13).toISOString() }, 'water', now)).toBe('Needs water tomorrow afternoon');
    expect(describeNeed({ ...meter, isNeededNow: true }, 'food', now)).toBe('Needs food now');
  });
});

test('a meter above full says so', () => {
  const meter: Meter = { level: 1.2, needBelow: 0.35, isNeededNow: false, neededAt: null };
  expect(describeMeter(meter, 'Too wet')).toBe('Too wet');
  expect(describeMeter({ ...meter, level: 0.642 }, 'Too wet')).toBe('64%');
});

test.each([
  ['healthy', [], 'Healthy.'],
  ['healthy', ['dry'], 'Healthy, but too dry.'],
  ['stressed', ['dry', 'too_much_food'], 'Stressed. It is too dry and overfed.'],
  ['wilting', [], 'Wilting, and recovering.'],
] as const)('%s with %s', (condition, troubles, words) =>
  expect(describeCondition({ condition, troubles, causeOfDeath: null } as unknown as Plant)).toBe(words));

test.each([
  ['stage_changed', { from: 'seed', to: 'seedling' }, 'It sprouted.'],
  ['milestone', { code: 'full_bloom' }, 'It was in full bloom.'],
  ['recovered', { from: 'dying', to: 'wilting' }, 'It got better, from dying to wilting.'],
  ['died', { cause: 'old_age' }, 'It died of old age.'],
  ['died', { cause: 'frost' }, 'It died of frost.'],
  ['planted_in', { to: 'outdoors' }, 'You planted it outdoors.'],
  ['planted_in', { to: 'outdoors', start: 'sapling' }, 'You planted it as a sapling outdoors.'],
  ['dormant', { reason: 'winter' }, 'It fell asleep for the winter.'],
  ['dormant', { reason: 'drought' }, 'It dried out and went dormant.'],
  ['revived', { reason: 'winter' }, 'It woke from its winter sleep.'],
  ['revived', {}, 'It woke up.'],
  ['stage_changed', { from: 'seedling', to: 'vegetative' }, 'It started to put on leaves.'],
  ['stage_changed', { from: 'seeding', to: 'vegetative' }, 'Its flowering was over, and it went back to its leaves.'],
  ['pollinated', { way: 'by_hand', result: 'not_related', side: 'received', other: 'Rosa' }, "You put pollen from Rosa on it, but the two aren't closely enough related for a pod."],
  ['pollinated', { way: 'by_hand', result: 'not_related', side: 'gave', other: 'Rosa' }, "You took pollen from it for Rosa, but the two aren't closely enough related for a pod."],
  ['moved', { to: 'greenhouse' }, 'You moved it into the greenhouse.'],
  ['place_changed', { to: 'outdoors' }, 'You changed your place, and it came along.'],
  ['trait_discovered', { trait: 'LUM', trait_name: 'Bioluminescence', branch_key: 'sport-1' }, 'It showed a hidden trait: Bioluminescence, on its mutated branch.'],
] as [string, Record<string, string>, string][])('history of %s', (kind, detail, words) => {
  const line: HistoryLine = { at: now.toISOString(), kind, care: null, detail };
  expect(describeEvent(line)).toBe(words);
});

test.each([
  [{}, ''],
  [{ water: { isNeededNow: true } }, 'Needs water'],
  [{ water: { isNeededNow: true }, food: { isNeededNow: true }, condition: 'wilting' }, 'Needs water and food'],
  [{ frostAt: now.toISOString() }, 'Frost is coming'],
  [{ frostAt: now.toISOString(), troubles: ['too_cold'] }, 'Freezing'],
  [{ kind: { cross: { isIdentified: false } } }, 'Not identified yet'],
  [{ kind: { cross: { isIdentified: false } }, water: { isNeededNow: true } }, 'Needs water'],
  [{ kind: { cross: { isIdentified: false } }, openFlowers: { plant: false, branch: false } }, ''],
  [{ rest: { until: null }, water: { isNeededNow: true } }, 'Resting'],
  [{ condition: 'dead', causeOfDeath: 'old_age' }, 'Died of old age'],
])('in the garden, %o', (changes, words) => expect(describeCall({
  condition: 'healthy', troubles: [], water: { isNeededNow: false }, food: { isNeededNow: false }, frostAt: null, rest: null, kind: null, openFlowers: { plant: true, branch: false }, ...changes,
} as unknown as Plant)).toBe(words));

test('care for all says how many', () => {
  expect(describeCareForAll('water', 1)).toBe('Watered 1 plant.');
  expect(describeCareForAll('feed', 7)).toBe('Fed 7 plants.');
  expect(describeCareForAll('water', 0)).toBe('No plant has room for more water yet.');
});

test('a resting seed says until when', () => {
  const plant = { condition: 'healthy', troubles: [], causeOfDeath: null, rest: { until: '2027-05-08' } } as unknown as Plant;
  expect(describeCondition(plant)).toMatch(/^Resting until about .*8.*, when it gets warm enough to sprout\. It needs nothing until then\.$/);
  expect(describeCondition({ ...plant, rest: { until: null } })).toMatch(/^Resting\. It never gets warm enough/);
});

test('frost is announced, and then it is there', () => {
  const frost = (frostAt: string | null) => describeFrost({ frostAt } as Plant, now);
  expect(frost(null)).toBe('');
  expect(frost(at(25, 3).toISOString())).toBe('Frost is expected tonight. It harms the plant from the first hour.');
  expect(frost(at(24, 14).toISOString())).toBe('It is freezing outdoors.');
});

test.each([
  [8.4, 0, '8 °C, dry'],
  [8.4, 0.3, '8 °C, light rain'],
  [15, 3, '15 °C, rain'],
  [28, 12, '28 °C, heavy rain'],
  [-0.4, 1, '0 °C, light snow'],
])('weather of %s degrees with %s mm', (temperature, rainMillimetres, words) => {
  expect(describeWeather({ temperature, rainMillimetres, isReal: true }, 'NO')).toBe(words);
  expect(describeWeather({ temperature: 10, rainMillimetres: 0, isReal: true }, 'US')).toBe('50 °F, dry');
});

test('a seasonal seed says when it comes and goes', () => {
  const seed = { comesOn: null, leavesAfter: '2027-02-28', isTaken: false };
  expect(describeShelfTime(seed, now)).toMatch(/^On the shelf until .*28.*2027, and again every year\.$/);
  expect(describeShelfTime(seed, new Date(2027, 1, 3))).not.toContain('2027');
  expect(describeShelfTime({ ...seed, isTaken: true }, now)).toBe("You have taken this season's seed. There is another next year.");
  expect(describeShelfTime({ comesOn: '2027-03-01', leavesAfter: null, isTaken: false }, now)).toMatch(/^It comes on .*1.*2027\.$/);
});

describe('a place', () => {
  // January is the coldest month and July the warmest.
  const months = Array.from({ length: 12 }, (_, month) => {
    const warmth = 6 - Math.abs(month - 6);
    return { dayTemperature: 5 + (3 * warmth), nightTemperature: 3 * warmth, rainMillimetres: 60, wetDays: 10 };
  });
  const place: Place = { hexagon: '8428d55ffffffff', months, isGrowingSeason: false, seasonStarts: '2027-04-12' };

  test('has its climate in the degrees people use there', () => {
    expect(describeClimate(place, 'NO')).toBe('In January it is 0 °C at night and 5 °C by day, in July it is 18 °C at night and 23 °C by day. It rains on 120 days a year.');
    expect(describeClimate(place, 'US')).toMatch(/^In January it is 32 °F at night and 41 °F by day/);
  });

  test('says when seeds sprout outdoors', () => {
    expect(describeSeason(place, now)).toMatch(/^A seed planted outdoors now rests until about .*12.*2027, when it gets warm enough\./);
    expect(describeSeason({ ...place, isGrowingSeason: true }, now)).toMatch(/^It is warm enough now/);
    expect(describeSeason({ ...place, seasonStarts: null }, now)).toMatch(/^It never gets warm enough/);
  });
});

test('a dead plant says how far it got and how long it lived', () => {
  const plant = { stage: 'flowering', plantedAt: '2026-12-01T12:00:00Z', diedAt: '2026-12-23T18:00:00Z' } as Plant;
  expect(describeStage(plant, now)).toBe('Flowered. It lived 22 days.');
  expect(describeStage({ ...plant, diedAt: null }, new Date('2026-12-04T13:00:00Z'))).toBe('In flower, 3 days old');
});

test('request ids are UUIDs, each different', () => {
  const ids = Array.from({ length: 50 }, newRequestId);
  expect(new Set(ids).size).toBe(50);
  ids.forEach((id) => expect(id).toMatch(/^[0-9a-f]{8}-[0-9a-f]{4}-4[0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$/));
});

test('the head of a journal tells age and height', () => {
  const plant: PastPlant = { id: '', name: null, kind: null, plantedAt: at(4, 14).toISOString(), stage: 'flowering', diedAt: null, causeOfDeath: null, takenOutAt: null, isInGarden: true };
  expect(describeSize(plant, 44.6, now)).toBe('It is 20 days old, and 45 cm at its tallest.');
  expect(describeSize({ ...plant, diedAt: at(5, 15).toISOString() }, 0.2, now)).toBe('It lived 1 day.');
  expect(describeSize({ ...plant, diedAt: at(20, 15).toISOString() }, 70, now)).toBe('It lived 16 days and reached 70 cm.');
  const takenOut = { ...plant, takenOutAt: at(14, 15).toISOString() };
  expect(describeSize(takenOut, 30, now)).toBe('It lived 10 days and reached 30 cm.');
  expect(describePast(takenOut)).toMatch(/ to .+\. Flowered, and you took it out\.$/);
});

test.each([
  [{ way: 'by_hand', result: 'pod', side: 'received', other: 'Bert' }, 'You put pollen from Bert on it.'],
  [{ way: 'by_hand', result: 'pod', side: 'received', other: 'Bert', flower: 'branch' }, 'You put pollen from Bert on it, on its mutated branch.'],
  [{ way: 'by_hand', result: 'pod', side: 'gave', other: 'Bert' }, 'You took pollen from it for Bert.'],
  [{ way: 'by_hand', result: 'pod', side: 'own' }, 'You put its own pollen on it.'],
  [{ way: 'by_hand', result: 'rejected', side: 'own' }, "You put its own pollen on it, but it doesn't take that."],
  [{ way: 'by_itself', result: 'pod', side: 'own' }, 'It had no pod when its flowers ended, so it pollinated itself.'],
  [{ way: 'by_insects', result: 'pod', side: 'unknown' }, 'An insect brought pollen from an unknown plant.'],
  [{ way: 'by_insects', result: 'pod', side: 'own' }, 'An insect put its own pollen on it.'],
  [{ way: 'by_insects', result: 'pod', side: 'received', other: 'Bert', flower: 'branch' }, 'An insect brought pollen from Bert to its mutated branch.'],
  [{ way: 'by_insects', result: 'pod', side: 'gave', other: 'Bert' }, 'An insect took pollen from it to Bert.'],
  [{ way: 'by_itself', result: 'rejected', side: 'own' }, "Its flowers ended without a pod. It doesn't take its own pollen."],
])('pollen in the journal: %o', (detail, words) => {
  expect(describeEvent({ at: '', kind: 'pollinated', care: null, detail: detail as unknown as Record<string, string> })).toBe(words);
});

test('a bred seed names its parents', () => {
  const [seed, pollen] = [{ id: 'a', name: 'White button' }, { id: 'b', name: 'Bert' }];
  const origin = { pod: '', kind: { name: '', latinName: null, cross: null, variety: null }, generation: 1, seedParent: seed, pollenParent: pollen, pollinatedAt: at(24, 12).toISOString() };
  expect(describeOrigin(origin)).toBe('A seed of White button, with pollen from Bert. Generation 1, pollinated on December 24.');
  expect(describeOrigin({ ...origin, pollenParent: null })).toBe('A seed of White button, with pollen from an unknown plant. Generation 1, pollinated on December 24.');
  expect(describeOrigin({ ...origin, pollenParent: seed })).toBe('A seed of White button, with its own pollen. Generation 1, pollinated on December 24.');
});

describe('a shrub in winter', () => {
  const shrub = (winter: Plant['winter'], spot = 'outdoors') =>
    ({ winter, spot, condition: winter?.isAsleep ? 'dormant' : 'healthy', troubles: [], diedAt: null, rest: null, stage: 'vegetative', plantedAt: at(1, 12).toISOString() }) as unknown as Plant;

  test('sleeps and needs nothing', () => {
    const asleep = shrub({ isAsleep: true, sleepsOn: '2027-11-14', wakesOn: '2027-04-19' });
    expect(describeCondition(asleep)).toMatch(/^Asleep for the winter\. It needs nothing\. Here it usually wakes around .*19.*\.$/);
    expect(describeCall(asleep)).toBe('Asleep');
    expect(describeStage(asleep, now)).toBe('Asleep, 23 days old');
    expect(describeWinter(asleep)).toBe('');
    expect(describeCondition(shrub({ isAsleep: true, sleepsOn: '2027-11-14', wakesOn: null }))).toContain('never gets warm enough');
  });

  test('says when it usually sleeps while it is awake', () => {
    expect(describeWinter(shrub({ isAsleep: false, sleepsOn: '2027-11-14', wakesOn: '2028-04-19' }))).toMatch(/^Here it usually falls asleep around .*14.* and wakes around .*19.*\. The weather decides\.$/);
    expect(describeWinter(shrub({ isAsleep: false, sleepsOn: null, wakesOn: null }))).toContain('never gets cold enough');
    expect(describeWinter(shrub({ isAsleep: false, sleepsOn: null, wakesOn: null }, 'greenhouse'))).toContain('stays awake all year');
    expect(describeWinter(shrub(null))).toBe('');
  });
});

test('a life of years is told in years', () => {
  const past = { plantedAt: new Date(2027, 3, 25).toISOString(), diedAt: new Date(2032, 4, 5).toISOString(), causeOfDeath: 'old_age', takenOutAt: null, stage: 'senescent' } as PastPlant;
  expect(describePast(past)).toMatch(/2027.* to .*2032/);
  expect(describeSize(past, 120, now)).toMatch(/^It lived 5 years and 1?\d days and reached 120 cm\.$/);
});

test.each(['2027-03-01', '2027-09-01'])('sapling availability uses the date %s without assuming a season', comesOn => {
  const date = new Date(comesOn + 'T00:00:00');
  const words = describeSapling({ sapling: { comesOn, leavesAfter: null } }, now);
  expect(words).toBe(`A sapling is available from ${formatDateAndYear(date)}.`);
});

test('saplings have a head start that varies by plant', () => {
  expect(describeSapling({ sapling: null }, now)).toBe('');
  const words = describeSapling({ sapling: { comesOn: null, leavesAfter: '2026-12-31' } }, now);
  expect(words).toMatch(/^Until .*31.* there is a sapling too\. It has its first leaves and is some weeks ahead of a seed\.$/);
});

test.each(shelf)('the packet for $name distinguishes woody plants from annuals', seed => {
  const words = describeSeed(seed);
  expect(words.includes('A woody plant that flowers again and again.')).toBe(seed.packet.looks.bush !== null);
  expect(words).not.toMatch(/shrub/i);
  const { growsToCm, growsOnAfterFlowering, looks } = seed.packet;
  const range = heightRange(growsToCm);
  expect(words).toContain(`Grows ${range} tall.`);
  expect(words.includes('flowers long before')).toBe(growsOnAfterFlowering);
  const label = describePacket(looks, range);
  expect(label).toContain(`grows ${range} tall`);
  expect(label).toContain('flowers');
  const exact = `about ${Math.round(looks.heightCm)} cm tall`;
  expect(label).not.toContain(exact);
  expect(words).not.toContain(exact);
  expect(describePicture(looks)).toContain(exact);
});

test('packet units preserve the supplied limits, including a range crossing two metres', () => {
  expect(heightRange({ from: 28, to: 42 })).toBe('28 to 42 cm');
  expect(heightRange({ from: 175, to: 220 })).toBe('175 to 220 cm');
  expect(heightRange({ from: 200, to: 305 })).toBe('2 to 3.05 m');
  expect(heightRange({ from: 650, to: 950 })).toBe('6.5 to 9.5 m');
});
