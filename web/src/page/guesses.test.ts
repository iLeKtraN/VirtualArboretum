import { expect, test } from 'vitest';
import type { Guess, HistoryLine, Journal, Moment } from './api';
import { canGuess, describeGuess, describeHelp, resultsSince } from './guesses';
import { Timeline } from './timeline';

const at = (day: number, hour = 12): string => new Date(2027, 0, day, hour).toISOString();
const line = (day: number, kind: string, detail: Record<string, string>): HistoryLine => ({ at: at(day), kind, care: null, detail });
const flowered = line(10, 'stage_changed', { to: 'flowering' });
const buds = line(9, 'milestone', { code: 'buds_forming' });
const timeline = new Timeline([1, 69.6, 40].map((heightCm, index) => ({ at: at(1 + index), stage: 'seed', looks: { heightCm } }) as unknown as Moment), []);
const flower: Guess = { kind: 'first_flower', date: '2027-01-08', number: null, colour: null };
const number = (kind: 'greatest_height' | 'days_lived', value: number): Guess => ({ kind, date: null, number: value, colour: null });
const journal = (history: HistoryLine[], diedOn: number | null = null, guesses: Guess[] = []): Journal => ({
  plant: { id: '', name: null, kind: null, plantedAt: at(1), stage: 'seedling', diedAt: diedOn === null ? null : at(diedOn), causeOfDeath: null, takenOutAt: null, isInGarden: true }, origin: null, history, notes: [], guesses, questions: [],
});

test('guesses close when buds form or the plant dies', () => {
  expect(canGuess(journal([]))).toBe(true);
  expect(canGuess(journal([buds]))).toBe(false);
  expect(canGuess(journal([], 5))).toBe(false);
});

test.each([
  [flower, journal([]), 'You guessed January 8.'],
  [flower, journal([flowered, buds]), 'You guessed January 8. It opened on January 10, 2 days later.'],
  [{ ...flower, date: '2027-01-11' }, journal([flowered]), 'You guessed January 11. It opened on January 10, 1 day earlier.'],
  [{ ...flower, date: '2027-01-10' }, journal([flowered]), 'You guessed January 10, and that is the day it opened.'],
  [flower, journal([], 5), 'You guessed January 8. It died before it flowered.'],
  [number('greatest_height', 65), journal([flowered]), 'You guessed 65 cm.'],
  [number('greatest_height', 65), journal([flowered], 21), 'You guessed 65 cm. It reached 70 cm, 5 cm more.'],
  [number('greatest_height', 70), journal([flowered], 21), 'You guessed 70 cm, and that is what it reached.'],
  [number('days_lived', 21), journal([], 21), 'You guessed 21 days. It lived 20 days, 1 day less.'],
])('a guess and what came of it: %#', (guess, about, words) => {
  expect(describeGuess(guess, about, timeline)).toBe(words);
});

test('a height that could not be worked out is left open', () => {
  expect(describeGuess(number('greatest_height', 65), journal([], 21), null)).toBe('You guessed 65 cm.');
});

test('only what came out since the last look is told', () => {
  const guesses = [flower, number('days_lived', 20)];
  const time = (day: number): number => Date.parse(at(day));
  expect(resultsSince(time(2), journal([], null, guesses), timeline)).toEqual([]);
  expect(resultsSince(time(9), journal([flowered], null, guesses), timeline)).toEqual(['You guessed January 8. It opened on January 10, 2 days later.']);
  expect(resultsSince(time(12), journal([flowered], 21, guesses), timeline)).toEqual(['You guessed 20 days, and that is what it lived.']);
  expect(resultsSince(time(4), journal([], 5, guesses), timeline)).toHaveLength(2);
});

test('help comes from the packet and earlier plants', () => {
  const help = { growsToCm: { from: 55, to: 75 }, lifeDays: 24.4, earlier: [
    { name: 'Clover', plantedAt: at(1), diedAt: at(26, 11), firstFlowerAt: at(18, 1), greatestHeightCm: 69.8 },
    { name: null, plantedAt: at(1), diedAt: at(9), firstFlowerAt: null, greatestHeightCm: 12 }] };
  expect(describeHelp('first_flower', help)).toBe("The seed packet didn't say. Clover flowered after 17 days. Your plant from January 1 never flowered.");
  expect(describeHelp('greatest_height', help)).toBe('The seed packet said 55 to 75 cm. Clover reached 70 cm. Your plant from January 1 reached 12 cm.');
  expect(describeHelp('days_lived', help)).toBe('The seed packet said about 24 days. Clover lived 24 days. Your plant from January 1 lived 8 days.');
});

test('the height hint uses mature height even while the old field is still sent', () => {
  const help = { heightCm: 320, growsToCm: { from: 650, to: 950 }, lifeDays: 3533, earlier: [] };
  expect(describeHelp('greatest_height', help)).toBe('The seed packet said 6.5 to 9.5 m.');
});

test('the colour of the flowers comes out with the first one', () => {
  const guess: Guess = { kind: 'flower_colour', date: null, number: null, colour: 'red' };
  const life = new Timeline([0, 0, 3].map((opened, index) => (
    { at: at(8 + index), stage: 'seed', looks: { heightCm: 1, flowers: { opened }, plant: { flowerColour: opened > 0 ? 'yellow' : null } } }) as unknown as Moment), []);
  expect(describeGuess(guess, journal([buds]), life)).toBe('You guessed red.');
  expect(describeGuess(guess, journal([flowered]), life)).toBe('You guessed red, and they are yellow.');
  expect(describeGuess({ ...guess, colour: 'yellow' }, journal([flowered]), life)).toBe('You guessed yellow, and that is what they are.');
  expect(describeGuess(guess, journal([], 9), life)).toBe('You guessed red. It died before it flowered.');
  expect(resultsSince(Date.parse(at(9)), journal([flowered], null, [guess]), life)).toEqual(['You guessed red, and they are yellow.']);
});

test('nothing is told about the packet of a bred seed', () => {
  const help = { growsToCm: null, lifeDays: null, earlier: [] };
  expect(describeHelp('greatest_height', help)).toBe('It was bred here, so it has no seed packet.');
  expect(describeHelp('first_flower', help)).toBe('It was bred here, so it has no seed packet.');
});
