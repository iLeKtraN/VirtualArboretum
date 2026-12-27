import { describe, expect, test } from 'vitest';
import { Climate } from './weather';
import { garden } from './garden';

describe('visual weather', () => {
  test('a gust crosses separated roots instead of moving everything at once', () => {
    const climate = new Climate();
    climate.wind = 0;
    climate.advance(0, true);
    climate.gust();
    expect(climate.flow(-4, 0)).toBeGreaterThan(.95);
    expect(climate.flow(8, 0)).toBeLessThan(.01);
    climate.advance(2);
    expect(climate.flow(8, 0)).toBeGreaterThan(.95);
    expect(climate.flow(-4, 0)).toBeLessThan(.01);
  });

  test('rain loads gradually, drains after clearing and cannot wet sheltered plants', () => {
    const climate = new Climate();
    climate.rain = 1;
    climate.advance(.2);
    expect(climate.wet).toBeLessThan(.1);
    climate.advance(8);
    expect(climate.wet).toBeGreaterThan(.95);
    climate.rain = 0;
    climate.advance(.5);
    expect(climate.wet).toBeGreaterThan(.6);
    climate.advance(30);
    expect(climate.wet).toBeLessThan(.01);
    climate.inside = true;
    climate.rain = 1;
    climate.advance(5);
    expect(climate.wet).toBe(0);
    expect(climate.water).toBeGreaterThan(.95);
    climate.inside = false;
    expect(climate.wet).toBeGreaterThan(.8);
  });

  test('wind is attenuated under glass, including during a gust', () => {
    const climate = new Climate();
    climate.gust();
    const outside = climate.flow(-4, 0);
    climate.inside = true;
    expect(climate.flow(-4, 0)).toBeCloseTo(outside * .055);
  });

  test('paused previews can change weather without advancing wind or clock', () => {
    const climate = new Climate();
    climate.rain = 1;
    climate.light = 'Night';
    climate.advance(0, true);
    expect([climate.time, climate.air, climate.dark, climate.wet]).toEqual([0, 0, 1, 1]);
  });

  test('branch displacement stays bounded in strong winds', () => {
    const climate = new Climate();
    climate.wind = 1;
    climate.advance(0, true);
    climate.gust();
    for (const p of garden(false)) {
      expect(Math.abs(climate.bend(p.position[0], p.position[2], p.height, p.seed))).toBeLessThanOrEqual(1);
    }
  });
});
