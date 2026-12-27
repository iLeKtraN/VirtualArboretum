import { describe, expect, test } from 'vitest';
import { drawPressed } from '../../src/drawing/plant';
import { garden, path } from './garden';

describe('standalone landscape fixtures', () => {
  test('the same garden is available on repeat visits and across rendering styles', () => {
    const plants = garden(false);
    expect(plants).toEqual(garden(false));
    expect(plants).toHaveLength(52);
    expect(new Set(plants.map(p => p.seed)).size).toBe(plants.length);
    expect(new Set(plants.map(p => p.kind))).toEqual(new Set(['Annual', 'Shrub', 'Tree']));
    for (const { position: [x, , z] } of plants) {
      expect(Math.abs(x - path(z))).toBeGreaterThanOrEqual(1.15);
    }
  });

  test('the greenhouse has sixteen distinct pot positions', () => {
    const plants = garden(true);
    expect(new Set(plants.map(p => p.position.join(','))).size).toBe(16);
    expect(plants.every(p => p.kind !== 'Tree')).toBe(true);
  });

  test('each supported specimen can be drawn by the existing journal renderer', () => {
    for (const plant of [...garden(false), ...garden(true)]) {
      if (plant.kind === 'Tree') continue;
      expect(plant.looks?.heightCm).toBeCloseTo(plant.height * 100);
      const plate = drawPressed(plant.looks!, String(plant.seed));
      expect(plate.shapes).toContain('<path');
      expect(plate.shapes).not.toMatch(/undefined|NaN/);
    }
  });
});
