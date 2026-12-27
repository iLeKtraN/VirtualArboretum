import { describe,expect,test } from 'vitest';
import { along,architecture } from './architecture';
import { profiles,snapshot,stages } from './profiles';

describe('individual annual shapes',()=>{
  test('the first leaves and stem distinguish individuals even at the same height',()=>{
    const plants=profiles.map(p=>architecture(snapshot(p,1),String(p.id),0,0));
    expect(new Set(plants.map(p=>p.stem[1].x)).size).toBe(plants.length);
    for(const plant of plants){
      const [left,right]=plant.nodes[0]!.blades;
      expect(left!.angle).not.toEqual(right!.angle);
      expect(left!.length).not.toEqual(right!.length);
    }
  });

  test('forming buds preserves the existing shoot scaffold and leaves',()=>{
    for(const p of profiles){
      const before=architecture(snapshot(p,2),String(p.id),0,0);
      const after=architecture(snapshot(p,3),String(p.id),0,0);
      expect(after.stem).toEqual(before.stem);
      expect(after.nodes).toEqual(before.nodes);
      expect(after.shoots.slice(0,before.shoots.length)).toEqual(before.shoots);
      expect(architecture(snapshot(p,2),String(p.id),0,0)).toEqual(before);
    }
  });

  test('gusts bend the stem without moving roots or separating shoots from nodes',()=>{
    for(const p of profiles) for(const [stage] of stages.entries()){
      const l=snapshot(p,stage);
      for(const wind of [-1,0,1]){
        const {stem,nodes,shoots}=architecture(l,String(p.id),wind,1);
        expect(along(stem,0)).toEqual({x:0,y:0});
        for(const node of nodes)expect(node.point).toEqual(along(stem,node.u));
        for(const shoot of shoots)expect(nodes.map(n=>n.point)).toContainEqual(shoot.axis[0]);
      }
    }
  });
});
