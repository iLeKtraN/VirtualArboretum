import { profiles, snapshot } from '../botany/profiles';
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
  form?: 'pine' | 'maple' | 'fan';
};

export function random(seed: number): () => number {
  let state = seed;
  return () => {
    state = (Math.imul(state, 1664525) + 1013904223) >>> 0;
    return state / 4294967296;
  };
}

// The pond is the clearing. Coordinates are measured from its centre in metres.
// u and v mark the root on the 1800 x 1000 landscape study.
export const root = (u:number,v:number):Point => [(u-900)/80,0,(v-700)/40];
export const ground = (p:Plant) => {
  const [x,,z]=p.position;
  const y=700+40*z;
  return {x:900+80*x,y,size:p.height*(50+(y-440)*.205)};
};

const trees = [
  [241,785,4.8,0x3f6143,'pine','Black pine'],
  [1450,715,4.9,0xaf3430,'maple','Japanese maple'],
  [574,573,3.9,0xd87628,'maple','Autumn maple'],
  [1122,550,3.2,0x486437,'pine','Garden pine'],
  [1225,508,5.4,0xd5a429,'fan','Ginkgo'],
  [325,530,5.5,0x8c302a,'maple','Crimson maple'],
  [1570,514,5.6,0x39574b,'pine','Mountain pine'],
  [1055,897,1.6,0x9a3f32,'maple','Laceleaf maple'],
] as const;
const beds = [
  [318,795],[447,831],[588,880],[157,855],[260,888],[712,940],
  [1048,858],[1436,962],[1529,885],[1690,869],[1520,739],
  [1282,695],[1217,630],[1100,605],[641,564],[538,588],
  [455,597],[1620,947],[506,923],[1760,898],
] as const;
// Root locations and projected pixels per metre, shared with the structure.
export const containers=[
  [252,625,220,93],[407,755,186,81],[1250,586,159,75],[1520,713,238,107],
] as const;
export const bedsUnderGlass=[
  [459,552,658],[730,716,635]
] as const;
export function glassRoot(n:number){
  const pot=containers[n];
  if(pot)return {x:pot[0],y:pot[1],scale:pot[2]};
  const index=n-containers.length;
  const [x,y,w]=bedsUnderGlass[Math.floor(index/6)]!;
  const col=index%6;
  return {x:x+71+col*(w-142)/5+8*Math.sin(n*9),y:y+(col%2?7:-15)+4*Math.cos(n),scale:index<6?206:244};
}

export function underGlass(p:Plant){
  const {x,y,scale}=glassRoot(p.seed-40);
  return {x,y,size:p.height*scale};
}
const swatches = [0x487440, 0x759748, 0x416c56, 0xa05928, 0x56813c, 0x9b8443];
const colours: FlowerColour[] = ['yellow','white','red'];

// Fixtures, not rules. Both views and the pressed plate refer to one specimen.
export function garden(inside: boolean, stage=4): Plant[] {
  const rand = random(719);
  const plants: Plant[] = [];
  if(!inside) trees.forEach(([x,y,height,foliage,form,name],i)=>{
    plants.push({position:root(x,y),kind:'Tree',height,foliage,form,name,seed:180+i});
  });

  const count = inside ? 16 : 68;
  while(plants.length<count) {
    const n=plants.length;
    const k=n-trees.length;
    const shrub = inside ? n<4 : k<beds.length;
    const bed=beds[k%beds.length]!;
    const spot=inside?glassRoot(n):undefined;
    const position:Point=spot ? root(spot.x,spot.y) :
      shrub ? root(bed[0],bed[1]) : root(Math.min(1780,bed[0]+(k>=2*beds.length?1:-1)*(27+rand()*34)),Math.min(981,bed[1]+10+rand()*21));
    const source = samples[shrub ? 'Shrub in bloom' : 'Full bloom']!;
    const flowerColour = colours[inside ? [0,1,2,2,1,1,2,0,2,0,2,0,1,2,0,1][n]! : n%3]!;
    const height = source.heightCm * (.8+rand()*.42) / 100 * (inside ? 1 : shrub ? .66 : .64);
    const looks = {...source, heightCm:height*100, plant:{...source.plant, flowerColour}};
    const common = {red:'Crimson',yellow:'Amber',white:'Ivory'}[flowerColour];
    plants.push({position, height, looks, kind:shrub?'Shrub':'Annual',
      name:common + (shrub ? ' briar' : ' button') + ' · ' + (n+1), seed:n+40, foliage:swatches[n%3]!});
  }
  if(!inside) for(const profile of profiles){
    const plant=plants.find(p=>p.seed===profile.id)!;
    const looks=snapshot(profile,stage);
    Object.assign(plant,{name:profile.name,looks,height:looks.heightCm/100});
  }
  return plants;
}

// A visual exposure estimate only. Overhead cover depends on relative height,
// while a windbreak produces a longer, narrower lee on the downwind side.
export function shelter(plant:Plant, neighbours:Plant[], direction:number) {
  let wind=1, rain=1;
  for(const tree of neighbours){
    if(tree.kind!=='Tree'||tree.height<=plant.height) continue;
    const dx=plant.position[0]-tree.position[0], dz=plant.position[2]-tree.position[2];
    const radius=tree.height*(tree.form==='fan' ? .31 : .6);
    const cover=Math.max(0,1-(dx*dx+dz*dz)/(radius*radius));
    rain*=1-.79*cover;
    const along=direction*dx;
    const lee=along<0 ? 0 : Math.max(0,1-along/(tree.height*1.65))*Math.max(0,1-(dz/radius)**2);
    wind*=1-.76*Math.max(cover,lee);
  }
  return {wind:Math.max(.14,wind),rain:Math.max(.16,rain)};
}
