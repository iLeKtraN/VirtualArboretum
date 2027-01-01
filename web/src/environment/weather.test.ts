import { expect, test } from 'vitest';
import { inFlower } from '../../../contract/samples/garden';
import { underTheCeiling } from '../../../contract/samples/tree';
import { observation, WeatherField, windResponse } from './weather';

const outside = inFlower.environment.outdoors;
const dry = observation({ ...outside, sky: null, weather: { ...outside.weather, rainMillimetres: 0 } });
const breeze = { ...dry, wind: { towards: 90, speed: 4, gust: 8 } };

function run(field: WeatherField, seconds: number, fps = 30) {
  for (let i = 0; i < seconds * fps; i++) field.advance(1 / fps);
}

test.each([[0, 0, -1], [90, -1, 0], [180, 0, 1], [270, 1, 0]])('wind from %i travels downwind', (from, east, north) => {
  const field = new WeatherField(observation({ ...outside, sky: { ...outside.sky, windFromDegrees: from,
    windMetresPerSecond: 2, gustMetresPerSecond: null } }));
  field.advance(1);
  expect(field.east).toBeCloseTo(east * 2);
  expect(field.north).toBeCloseTo(north * 2);
});

test('a bounded gust reaches a downwind neighbour later, even with different frame rates', () => {
  const a = new WeatherField(breeze);
  const b = new WeatherField(breeze);
  run(a, 5);
  run(b, 5, 60);
  expect(a.east).toBeCloseTo(b.east, 4);
  expect(a.flow().east).toBeCloseTo(12);
  expect(a.flow(4).east).toBeLessThan(a.flow().east);
  a.advance(1);
  expect(a.flow(4).east).toBeCloseTo(12);
  expect(a.flow(4).bendEast).toBeLessThan(1);
});

test('turns through north, then reverses smoothly from the interrupted bearing', () => {
  const field = new WeatherField({ ...breeze, wind: { ...breeze.wind, towards: 350 } });
  field.observe({ ...breeze, wind: { ...breeze.wind, towards: 10 } });
  run(field, 7.5);
  expect(field.current.bearing).toBeCloseTo(0);
  const before = field.north;
  field.observe({ ...breeze, wind: { ...breeze.wind, towards: 270 } });
  expect(field.north).toBe(before);
  expect(field.current.bearing).toBeCloseTo(0);
  run(field, 16);
  expect(field.current.bearing).toBe(-90);
});

test('rain and snow crossfade independently of slower frost, fog and cloud changes', () => {
  const field = new WeatherField({ ...dry, precipitation: 'rain', density: 1 });
  const snow = { ...dry, precipitation: 'snow' as const, frost: true, density: 1, haze: 1, low: 1 };
  field.observe(snow);
  field.advance(3.5);
  expect(field.current.snow).toBeCloseTo(0.5);
  expect(field.current.rain).toBeCloseTo(0.5);
  expect(field.current.frost).toBeLessThan(field.current.snow);
  field.observe(snow);
  run(field, 4);
  expect(field.current.rain).toBe(0);
  expect(field.current.haze).toBeLessThan(1);
  run(field, 28);
  expect(field.current).toMatchObject({ snow: 1, low: 1, frost: 1, haze: 1 });
  field.observe(dry);
  run(field, 36);
  expect(field.moving).toBe(false);
  expect(field.current).toMatchObject({ snow: 0, frost: 0, low: 0, haze: 0 });
});

test('missing direction or speed disables motion. Long suspension settles without a jump', () => {
  for (const missing of [{ windFromDegrees: null }, { windMetresPerSecond: null }]) {
    expect(observation({ ...outside, sky: { ...outside.sky, ...missing } }).wind).toBeNull();
  }
  const field = new WeatherField(breeze);
  field.observe(dry);
  field.advance(90);
  expect(field.moving).toBe(false);
  expect(field.east).toBe(0);
});

test('seasonal response uses observed leaves and dormancy, never changes the specimen', () => {
  const tree = underTheCeiling;
  const full = windResponse(tree);
  const bare = windResponse({ ...tree, looks: { ...tree.looks, fallenLeafPairs: tree.looks.leafPairs } });
  const sleeping = windResponse({ ...tree, winter: { isAsleep: true, sleepsOn: null, wakesOn: null } });
  expect(full).toBeGreaterThan(bare);
  expect(full).toBeGreaterThan(sleeping);
  expect(windResponse({ ...tree, condition: 'dead' })).toBe(0);
  expect(windResponse({ ...tree, looks: { ...tree.looks, heightCm: 0 } })).toBe(0);
  expect(windResponse(tree)).toBe(full);
});

test('frost stiffens the crown without changing wind speed or direction', () => {
  const cold = new WeatherField({ ...breeze, frost: true }).flow();
  const mild = new WeatherField(breeze).flow();
  expect(cold.east).toBe(mild.east);
  expect(cold.bendEast).toBeCloseTo(mild.bendEast * 0.75);
  expect(cold.bendNorth).toBeCloseTo(0);
});
