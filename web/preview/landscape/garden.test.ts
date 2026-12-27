import { habit,shrubFrame } from './wood';
import { underGlass,bedsUnderGlass,containers } from './garden';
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

  test('the greenhouse has sixteen distinct root positions', () => {
    const plants = garden(true);
    expect(new Set(plants.map(p => p.position.join(','))).size).toBe(16);
    expect(plants.every(p => p.kind !== 'Tree')).toBe(true);
  });

  test('four pots frame two beds of six, with all roots in soil',()=>{
    const plants=garden(true);
    const shrubs=plants.filter(p=>p.kind==='Shrub');
    const flowers=plants.filter(p=>p.kind==='Annual');
    expect(shrubs).toHaveLength(4);
    expect(shrubs.map(p=>underGlass(p).x)).toEqual(containers.map(p=>p[0]));
    for(const [x,y,width] of bedsUnderGlass){
      const inBed=flowers.map(underGlass).filter(root=>Math.abs(root.y-y)<24);
      expect(inBed).toHaveLength(6);
      expect(inBed.every(root=>root.x>x+32&&root.x<x+width-32)).toBe(true);
    }
  });

  test('woody silhouettes are individual and stable across visits',()=>{
    const plants=garden(false).filter(p=>p.kind!=='Annual');
    expect(new Set(plants.map(p=>habit(p).lean)).size).toBe(plants.length);
    expect(plants.map(habit)).toEqual(garden(false).filter(p=>p.kind!=='Annual').map(habit));
    for(const p of plants.filter(p=>p.kind==='Shrub')){
      const calm=shrubFrame(p,0,0,0),gust=shrubFrame(p,1,1,3);
      expect(calm.stems.map(s=>s[0])).toEqual(gust.stems.map(s=>s[0]));
      expect(calm.twigs).not.toEqual(gust.twigs);
      expect(calm.stems.length).toBe(Math.ceil(p.looks!.bush!.stems));
    }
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
