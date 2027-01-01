import { expect, test } from 'vitest';
import { inFlower } from '../../../contract/samples/garden';
import type { Environment } from './api';
import { atmosphere, gardenClock, nearestBearing } from './atmosphere';
import { gardenCentre } from './sun';

const env: Environment = inFlower.environment;
const outdoor = env.outdoors!;
const at = '2027-04-06T19:30:00Z';
const centre: [number, number] = [47.65, -122.25];

test('the garden clock uses civil time, including daylight saving, with an explicit fallback', () => {
  const clock = gardenClock(at, 'America/Los_Angeles');
  expect(clock).toContain('12:30');
  expect(gardenClock(at, 'Europe/Oslo')).not.toBe(clock);
  expect(gardenClock(at, 'Missing/Zone')).toBe(gardenClock(at, null));
  expect(gardenClock(at, null)).toMatch(/^Device time /);
});

test('no place has no sky, and a bad cell still allows the clock and weather', async () => {
  expect(atmosphere({ ...env, outdoors: null }, null)).toBeNull();
  expect(await gardenCentre('invalid')).toBeNull();
  const state = atmosphere(env, null);
  expect(state?.sun).toBeNull();
  expect(state?.precipitation).toBe('rain');
});

test('astronomy uses the hexagon even if the zone and biological day differ', async () => {
  const location = await gardenCentre(env.hexagon!);
  const noon = { ...env, worldTime: at };
  const sun = atmosphere(noon, location)?.sun;
  expect(sun?.strength).toBe(1);
  expect(atmosphere({ ...noon, outdoors: { ...outdoor, timeZone: null, isDaylight: true } }, location)?.sun).toEqual(sun);
  expect(atmosphere(env, location)?.sun?.strength).toBe(0);
  expect(atmosphere({ ...env, worldTime: '2027-04-21T06:30Z', moonPhase: 0.5 }, location)?.fraction).toBe(1);
  expect(atmosphere({ ...env, moonPhase: 0 }, location)?.fraction).toBe(0);
});

test('polar summer midnight and winter noon', () => {
  expect(atmosphere({ ...env, worldTime: '2027-06-21T00:00Z' }, [80, 0])?.sun?.strength).toBe(1);
  expect(atmosphere({ ...env, worldTime: '2027-12-21T12:00Z' }, [80, 0])?.sun?.strength).toBe(0);
});

test('unknown observations do not imply clear skies or fog. Layers overlap', () => {
  const sky = { ...outdoor.sky!, cloudCover: null, cloudCoverHigh: 1, cloudCoverMiddle: 1,
    cloudCoverLow: null, humidity: 1, visibilityMetres: null, windFromDegrees: null };
  expect(atmosphere({ ...env, outdoors: { ...outdoor, sky } }, centre)).toMatchObject({
    high: 1, middle: 1, low: 0, haze: 0, transmission: 0, wind: null,
  });
  expect(atmosphere({ ...env, outdoors: { ...outdoor, sky: null } }, centre)).toMatchObject({
    high: 0, middle: 0, low: 0, stars: 0, transmission: 0, wind: null, precipitation: 'rain',
  });
});

test('wind takes the shortest turn across north in either direction', () => {
  expect(nearestBearing(350, 10)).toBe(370);
  expect(nearestBearing(10, 350)).toBe(-10);
  expect(nearestBearing(-710, 350)).toBe(-730);
});

test('wind travels away from the source and visibility controls mist', () => {
  const sky = { ...outdoor.sky!, windFromDegrees: 90, windMetresPerSecond: 3, gustMetresPerSecond: 5, visibilityMetres: 500 };
  expect(atmosphere({ ...env, outdoors: { ...outdoor, sky } }, centre)).toMatchObject({
    wind: { towards: 270, speed: 3, gust: 2 }, haze: 0.95,
  });
});

test.each([[-1, 1, 'snow'], [0, 1, 'rain'], [10, 0, null]] as const)('water wins at %i°C and %i mm', (temperature, rainMillimetres, expected) => {
  const weather = { temperature, rainMillimetres, isReal: false };
  const sky = { ...outdoor.sky!, cloudCover: 0, cloudCoverLow: 0 };
  expect(atmosphere({ ...env, outdoors: { ...outdoor, weather, sky } }, centre)?.precipitation).toBe(expected);
});
