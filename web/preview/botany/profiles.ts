import type { Looks, Part } from '../../src/drawing/looks';
import { samples } from '../samples';

export const stages = ['Sprout','Leaves','Shoots','Buds','Bloom','Pods','Autumn'] as const;
const frames = ['Sprout','Second pair','Full leaf','Buds','Full bloom','Setting seed','Growing old'];
export type Profile = {
  name:string; id:number; height:number; pairs:number; shoots:number; heads:number;
  traits:Pick<Part,'leafForm'|'hairs'|'flowerColour'|'petalForm'>;
};

// Three imagined individuals of the same annual. Only visible features are
// modelled here. No allele inference, care rules or biological timekeeping.
export const profiles:Profile[]=[
  {name:'Ember',id:89,height:60,pairs:6,shoots:3,heads:6,
    traits:{leafForm:'cupped',hairs:.8,flowerColour:'red',petalForm:'single'}},
  {name:'Honeycomb',id:90,height:78,pairs:8,shoots:5,heads:9,
    traits:{leafForm:'flat',hairs:.14,flowerColour:'yellow',petalForm:'double'}},
  {name:'Pearl',id:91,height:51,pairs:5,shoots:4,heads:5,
    traits:{leafForm:'flat',hairs:.66,flowerColour:'white',petalForm:'single'}},
];

export function snapshot(p:Profile,stage:number):Looks {
  const base=samples[frames[stage]!]!;
  const mature=stage>=4;
  const ageing=stage>4;
  const pairs=stage<2 ? base.leafPairs : p.pairs;
  return {...base,
    heightCm:stage<2 ? base.heightCm : Math.round(p.height*base.heightCm/65),
    leafPairs:pairs, fallenLeafPairs:Math.round(base.fallenLeafPairs*pairs/6.5),
    sideShoots:stage<2 ? 0 : stage===2 ? p.shoots-1 : p.shoots,
    plant:{...base.plant,...p.traits,...(stage<3 ? {flowerColour:null,petalForm:null} : {})},
    flowers:{buds:stage<3?0:p.heads,opened:mature?p.heads:0,
      spent:ageing?p.heads:0,pods:ageing?Math.floor(p.heads*.8):0},
  };
}

export function flowerState(l:Looks,index:number){
  if(index<l.flowers.pods) return 'pod';
  if(index<l.flowers.spent) return 'spent';
  if(index<l.flowers.opened) return 'flower';
  return 'bud';
}
