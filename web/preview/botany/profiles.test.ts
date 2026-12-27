import { describe, expect, test } from 'vitest';
import { drawPressed } from '../../src/drawing/plant';
import { garden } from '../landscape/garden';
import { flowerState, profiles, snapshot, stages } from './profiles';

describe('living botany study',()=>{
  test('every journal and pond specimen uses the same identity and stage',()=>{
    for(const [stage] of stages.entries()){
      const plants=garden(false,stage);
      for(const profile of profiles){
        const l=snapshot(profile,stage);
        const plant=plants.find(p=>p.seed===profile.id)!;
        expect(plant.name).toBe(profile.name);
        expect(plant.looks).toEqual(l);
        expect(plant.height*100).toBeCloseTo(l.heightCm);
        expect(drawPressed(l,String(plant.seed)).shapes).not.toMatch(/NaN|undefined/);
      }
    }
  });

  test('flower traits stay hidden until buds form',()=>{
    for(const profile of profiles){
      for(const [stage] of stages.entries()){
        const {plant}=snapshot(profile,stage);
        expect(plant.leafForm).toBe(profile.traits.leafForm);
        expect(plant.flowerColour).toBe(stage<3?null:profile.traits.flowerColour);
        expect(plant.petalForm).toBe(stage<3?null:profile.traits.petalForm);
      }
    }
  });

  test('heads progress from buds to flowers and pods without adding extra heads',()=>{
    for(const p of profiles){
      const states=(stage:number)=>Array.from({length:p.heads},(_,i)=>flowerState(snapshot(p,stage),i));
      expect(new Set(states(3))).toEqual(new Set(['bud']));
      expect(new Set(states(4))).toEqual(new Set(['flower']));
      expect(states(5).filter(s=>s==='pod')).toHaveLength(snapshot(p,5).flowers.pods);
      expect(states(6)).toEqual(states(5));
      expect(snapshot(p,6).fallenLeafPairs).toBeGreaterThan(snapshot(p,5).fallenLeafPairs);
    }
  });
});
