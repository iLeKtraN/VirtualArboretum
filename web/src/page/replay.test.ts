import { describe, expect, test, vi } from 'vitest';
import type { HistoryLine, Moment } from './api';
import { noteLook } from './lastLook';
import { Timeline } from './timeline';
import { pastDay } from './words';

vi.stubGlobal('matchMedia', () => ({ matches: false }));
const { playingMs } = await import('./replay');

const hour = 3_600_000;
const start = new Date(2026, 11, 24, 20).getTime(); // in the time zone of whoever runs the tests
const iso = (hours: number) => new Date(start + hours * hour).toISOString();
const line = (hours: number, kind: string, detail: Record<string, string> = {}): HistoryLine =>
  ({ at: iso(hours), kind, care: kind === 'care' ? 'water' : null, detail });

// Ten days, a centimetre every ten hours.
const moments = Array.from({ length: 241 }, (_, hours) =>
  ({ at: iso(hours), stage: hours < 6 ? 'seed' : 'seedling', looks: { heightCm: hours / 10 } }) as Moment);
const history = [line(230, 'needs_water'), line(200, 'stage_changed', { to: 'vegetative' }), line(150, 'care'), line(30, 'milestone', { code: 'true_leaves' }), line(6, 'stage_changed', { to: 'seedling' })];
const life = new Timeline(moments, history);

describe('a life played back', () => {
  test('moves smoothly between two hours', () => {
    const { from, to, share } = life.looksAt(start + 10.25 * hour);
    expect([from.heightCm, to.heightCm, share]).toEqual([1, 1.1, 0.25]);
    expect(life.looksAt(life.end).share).toBe(1);
    expect(life.looksAt(life.start).share).toBe(0);
  });

  test('counts the day it was planted as the first', () => {
    expect(life.dateAt(start)).toMatch(/^Day 1, /);
    expect(life.dateAt(start + 5 * hour)).toMatch(/^Day 2, /);
  });

  test('says what happened last, or else the stage', () => {
    expect(life.captionAt(start + hour)).toBe('A seed in the soil.');
    expect(life.captionAt(start + 7 * hour)).toBe('It sprouted.');
    expect(life.captionAt(start + 100 * hour)).toBe('A seedling.');
    expect(life.captionAt(start + 151 * hour)).toBe('You watered it.');
    expect(life.captionAt(start + 231 * hour)).toBe('A seedling.');
  });

  test('steps from one event to the next, and then to the end', () => {
    const stops = [];
    for (let time = life.start; time < life.end;) {
      time = life.nextStop(time);
      stops.push((time - start) / hour);
    }
    expect(stops).toEqual([7, 31, 201, 240]);
  });

  test('tells what changed since a look', () => {
    expect(life.changesSince(start + 100 * hour)).toBe('14 cm taller. It started to put on leaves.');
    expect(life.changesSince(start + 238 * hour)).toBe('');
  });

  test('is pressed once for each stage that is over', () => {
    const at = (hours: number, stage: string, opened = 0, spent = 0) =>
      ({ at: iso(hours), stage, looks: { heightCm: hours, flowers: { buds: 0, opened, spent, pods: 0 } } }) as unknown as Moment;
    const grown = new Timeline([at(0, 'seed'), at(1, 'seedling'), at(2, 'seedling'), at(3, 'flowering', 2), at(4, 'flowering', 5, 1), at(5, 'flowering', 5, 4), at(6, 'seeding', 5, 5), at(7, 'seeding', 5, 5)], []);
    expect(grown.pressings(false).map((moment) => moment.looks.heightCm)).toEqual([2, 4]);
    expect(grown.pressings(true).map((moment) => moment.looks.heightCm)).toEqual([2, 4, 6]); // dead at 7, so 6 was its last hour
    expect(grown.greatestHeightCm).toBe(7);
  });

  test('takes 30 seconds for a life and 5 to 10 for an absence', () => {
    expect(playingMs(life, life.start)).toBe(30_000);
    expect(playingMs(life, life.end - 8 * hour)).toBe(5000);
    expect(playingMs(life, life.start + hour)).toBe(10_000);
  });
});

describe('the last look on this device', () => {
  const keep = (kept: string | null = null) => ({ getItem: () => kept, setItem: (_: string, value: string) => { kept = value; } });

  test('counts as away after six hours', () => {
    const storage = keep();
    expect(noteLook('a', iso(0), storage)).toEqual({ at: null });
    expect(noteLook('a', iso(5), storage)).toBeNull();
    expect(noteLook('a', iso(10), storage)).toBeNull();
    expect(noteLook('a', iso(17), storage)).toEqual({ at: iso(10) });
    expect(noteLook('b', iso(18), storage)).toEqual({ at: null });
    expect(noteLook('a', iso(24), storage)).toEqual({ at: iso(17) }); // each plant has its own
  });

  test('can be missing or spoilt', () => {
    expect(noteLook('a', iso(0), null)).toBeNull();
    const spoilt = keep('nonsense');
    expect(noteLook('a', iso(0), spoilt)).toEqual({ at: null });
    expect(noteLook('a', iso(7), spoilt)).toEqual({ at: iso(0) });
    expect(noteLook('a', iso(0), keep('{"plantId":"a"}'))).toEqual({ at: null });
    expect(noteLook('a', iso(7), keep(JSON.stringify({ plantId: 'a', at: iso(0) })))).toEqual({ at: iso(0) }); // as it was kept for one plant
  });
});

test('a past day reads after "since"', () => {
  const now = new Date(2026, 11, 24, 14);
  expect(pastDay(new Date(2026, 11, 24, 2), now)).toBe('earlier today');
  expect(pastDay(new Date(2026, 11, 23, 23), now)).toBe('yesterday');
  expect(pastDay(new Date(2026, 11, 21, 9), now)).toBe('Monday');
  expect(pastDay(new Date(2026, 11, 1, 9), now)).toMatch(/1/);
});
