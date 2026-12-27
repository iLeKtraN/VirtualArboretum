import { samples } from '../samples';
import type { Looks, FlowerColour } from '../../src/drawing/looks';

export type Point = [number, number, number]; // horizontal, height, depth in metres
export type Plant = {
  position: Point;
  height: number;
  kind: 'Tree' | 'Shrub' | 'Annual';
  name: string;
  seed: number;
  looks?: Looks;
  foliage: number;
};

export function random(seed: number): () => number {
  let state = seed;
  return () => {
    state = (Math.imul(state, 1664525) + 1013904223) >>> 0;
    return state / 4294967296;
  };
}

export const path = (z: number) => Math.sin(z * .62 + .4) * 1.8;
const treePositions: Point[] = [[-8, 0, -4.4], [-4.6, 0, -3.5], [3.5, 0, -4.6], [7.7, 0, -2], [-9, 0, 2.3], [9, 0, 4]];
const swatches = [0x487440, 0x759748, 0x416c56, 0xa05928, 0x56813c, 0x9b8443];
const colours: FlowerColour[] = ['yellow','white','red'];

// Fixtures, not rules. Both views and the pressed plate refer to one specimen.
export function garden(inside: boolean): Plant[] {
  const rand = random(719);
  const plants: Plant[] = [];
  if (!inside) treePositions.forEach((position, i) => {
    plants.push({position, kind:'Tree', name:['Copper beech','Field maple','Silver birch','Red maple','Hornbeam','Golden ash'][i]!,
      height:[4.4,3.8,4.1,4.6,3.7,3.4][i]!, seed:180+i, foliage:swatches[i]!});
  });

  const count = inside ? 16 : 52;
  for (let i=0; plants.length<count && i<3000; i++) {
    const n = plants.length;
    const x = inside ? (n%4-1.5)*2.1 : (rand()-.5)*19;
    const z = inside ? (Math.floor(n/4)-1.5)*2.35 : (rand()-.5)*12;
    const shrub = inside ? n<4 : n<18;
    if (!inside && (Math.abs(x-path(z)) < 1.15 ||
      plants.some(p => Math.hypot(p.position[0]-x,p.position[2]-z)<(shrub ? 2.45 : p.kind==='Annual' ? 1.12 : 1.48)))) continue;
    const source = samples[shrub ? 'Shrub in bloom' : 'Full bloom']!;
    const flowerColour = colours[n%3]!;
    const height = source.heightCm * (.8+rand()*.42) / 100;
    const looks = {...source, heightCm:height*100, plant:{...source.plant, flowerColour}};
    const common = {red:'Crimson',yellow:'Amber',white:'Ivory'}[flowerColour];
    plants.push({position:[x,0,z], height, looks, kind:shrub?'Shrub':'Annual',
      name:common + (shrub ? ' briar' : ' button') + ' · ' + (n+1), seed:n+40, foliage:swatches[n%3]!});
  }
  return plants;
}
