import { describe, expect, test } from 'vitest';
import { drawPressed } from '../../src/drawing/plant';
import { garden, ground, shelter } from './garden';

describe('standalone landscape fixtures', () => {
  test('the same garden is available on repeat visits and across rendering styles', () => {
    const plants = garden(false);
    expect(plants).toEqual(garden(false));
    expect(plants).toHaveLength(68);
    expect(new Set(plants.map(p => p.seed)).size).toBe(plants.length);
    expect(new Set(plants.map(p => p.kind))).toEqual(new Set(['Annual', 'Shrub', 'Tree']));
    for (const plant of plants) {
      const {x,y}=ground(plant);
      expect(x).toBeGreaterThan(0);
      expect(x).toBeLessThan(1800);
      expect(y).toBeLessThan(1000);
      expect(x>790 && x<950 && y<845).toBe(false);
    }
  });

  test('a taller crown shelters shorter neighbours from rain and downwind gusts', () => {
    const plants=garden(false);
    const tree=plants[0]!;
    const plant={...plants.at(-1)!,position:[...tree.position] as typeof tree.position};
    expect(shelter(plant,[tree],1).rain).toBeLessThan(.4);
    plant.position[0]+=tree.height;
    const lee=shelter(plant,[tree],1);
    expect(lee.rain).toBe(1);
    expect(lee.wind).toBeLessThan(shelter(plant,[tree],-1).wind);
    expect(shelter(tree,[plant],1)).toEqual({wind:1,rain:1});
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
