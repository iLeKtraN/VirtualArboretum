import { examples } from '../../contract/plant-language-examples.json';
import type { ShownGenes } from '../src/page/api';
import type { Plant } from '../src/page/api';
import type { Looks, Part } from '../src/drawing/looks';
import { inFlower, late } from '../../contract/samples/garden';
import { outgrowing, underTheCeiling } from '../../contract/samples/tree';
import { discovered } from '../../contract/samples/plant';
import { liveLooks } from '../src/page/liveLooks';

/** Made-up looks for every state worth seeing, close to what the server sends for the first founder. */
const founder: Part = {
  leafForm: 'cupped', hasGlands: false, hairs: 0.76, flowerColour: 'red', petalForm: 'single', hasStickyTraps: false,
  glow: null, mimicry: null, closingSpeed: null, scent: null, moodHue: null, thornLength: null, frostPattern: null,
  iridescence: null, moonBloom: null, sapHue: null, followsSun: false, podSound: null, stemHabit: null,
};

const inBloom: Looks = {
  heightCm: 65, leafPairs: 6.5, fallenLeafPairs: 0, sideShoots: 3.9, flowers: { pruned: 0, buds: 10, opened: 7.4, spent: 0, pods: 0 },
  droop: 0, browning: 0, isDaylight: true, plant: founder, branch: null, bush: null,
};

const bare: Looks = { ...inBloom, heightCm: 0, leafPairs: 0, sideShoots: 0, flowers: { pruned: 0, buds: 0, opened: 0, spent: 0, pods: 0 } };

const withBranch = (change: Partial<Part>, looks: Partial<Looks> = {}): Looks => ({
  ...inBloom, ...looks, branch: { size: 1, part: { ...founder, ...change } },
});

const shrub: Part = { ...founder, leafForm: 'flat', hairs: 0.2, flowerColour: 'white' };

const grown = { stems: 5.6, leafSize: 1, autumn: 0, isAsleep: false };

const shrubInBloom: Looks = {
  ...inBloom, heightCm: 130, leafPairs: 13, sideShoots: 7.8, flowers: { pruned: 0, buds: 22, opened: 22, spent: 0, pods: 0 }, plant: shrub, bush: grown,
};

const shrubInLeaf: Looks = { ...shrubInBloom, flowers: bare.flowers };

const bred = (change: Partial<Part>, state: Partial<Looks> = {}): Looks => ({
  ...inBloom, ...state, plant: { ...founder, ...change },
});
const dry = { pruned: 2, buds: 8, opened: 8, spent: 6, pods: 4 };

const protectedHeads = (plant: Looks, pruned: number, buds: number): Looks => ({
  ...plant,
  flowers: {
    pruned, buds, opened: Math.floor(buds), spent: 4 - pruned, pods: 0,
    sites: { flowering: 1, ordinary: [0, 2], branch: [] },
  },
});

export const specimens: Record<string, Plant> = {
  'Goldenbough · warning (150.1 cm)': outgrowing,
  'Goldenbough · ceiling (180 cm)': underTheCeiling,
  'API sample · pod on 8': discovered,
  'DNA · Tall amber': inFlower.plants[0]!,
  'DNA · mutated branch': inFlower.plants[2]!,
  'DNA · cut branch': late.plants[2]!,
  'DNA · first leaves': inFlower.plants[3]!,
  'DNA · young Winterwake': inFlower.plants[4]!,
};

// Structural fixtures take only missing appearance traits from the API.
const goldenAges = new Set([320, 560, 800]);
export const largeSpecimens = examples.filter(e => !e.expected.shoots).map(e => {
  const golden = goldenAges.has(e.state.heightCm) && e.genes.LFN === 9;
  const appearance = golden ? underTheCeiling.looks : shrubInBloom;
  function complete(genes: typeof e.genes): ShownGenes {
    const { PHY } = genes;
    if (PHY !== 'opposite' && PHY !== 'alternate' && PHY !== 'whorl') throw Error(PHY);
    if (golden) return { ...underTheCeiling.dna.genes, ...genes, PHY };
    return { ...inFlower.plants[4]!.dna.genes, ...genes, PHY, FLC: 'white', FLD: 'single', PTN: 5, FLZ: 3 };
  }
  const buds = e.flowers?.count ?? shrubInBloom.flowers.buds;
  const looks: Looks = {
    ...appearance, heightCm: e.state.heightCm,
    flowers: { ...shrubInBloom.flowers, buds, opened: buds },
    branch: e.branch && { size: e.branch.size, part: appearance.plant },
    dna: {
      language: 1, state: { ...e.state, droop: 0 }, genes: complete(e.genes),
      branch: e.branch && { ...e.branch, genes: e.branch.genes && complete(e.branch.genes) },
    },
  };
  const name = golden ? `Goldenbough · ${e.state.heightCm} cm (structural)`
    : e.branch ? 'DNA · Winterwake ' + Math.round(e.branch.size * 100) + '%' : 'DNA · Broad tree';
  return { name, id: e.id, looks };
});

export const samples: Record<string, Looks> = {
  ...Object.fromEntries(largeSpecimens.map(({ name, looks }) => [name, looks])),
  'Seed': bare,
  'Sprout': { ...bare, heightCm: 1.5 },
  'First true leaves': { ...bare, heightCm: 4.6, leafPairs: 0.5 },
  'Second pair': { ...bare, heightCm: 10, leafPairs: 1.7 },
  'Side shoots': { ...bare, heightCm: 24, leafPairs: 3.4, sideShoots: 0.6 },
  'Full leaf': { ...bare, heightCm: 45, leafPairs: 6.5, sideShoots: 2.9 },
  'Buds': { ...inBloom, heightCm: 57, flowers: { pruned: 0, buds: 8, opened: 0, spent: 0, pods: 0 } },
  'First flower': { ...inBloom, heightCm: 59, flowers: { pruned: 0, buds: 10, opened: 1.4, spent: 0, pods: 0 } },
  'Full bloom': { ...inBloom, flowers: { pruned: 0, buds: 10, opened: 10, spent: 0, pods: 0 } },
  'Weeping stems': bred({ stemHabit: 'weeping' }),
  'Corkscrew stems': bred({ stemHabit: 'corkscrew' }),
  'Shimmering petals': bred({ iridescence: 1 }),
  'Waiting for the full moon': bred({ moonBloom: { isOpen: false }, iridescence: 1 }, { isDaylight: false }),
  'Full moon': bred({ moonBloom: { isOpen: true }, iridescence: 1 }, { isDaylight: false }),
  'Crystal sap': bred({ sapHue: 0.51 }, { flowers: { pods: 0, spent: 0, pruned: 6, buds: 4, opened: 4 }, branch: { size: 1, part: null } }),
  'Following the sun · morning': bred({ followsSun: true }, { sunTurn: -0.9 }),
  'Following the sun · evening': bred({ followsSun: true }, { sunTurn: 0.9 }),
  'Rattling pods': bred({ podSound: 'rattling' }, { flowers: dry }),
  'Popping pods': bred({ podSound: 'popping' }, { flowers: dry }),
  'Moon-sensitive branch': withBranch({ flowerColour: 'white', moonBloom: { isOpen: false }, stemHabit: 'weeping' }),
  'Twisted shrub': { ...shrubInBloom, plant: { ...shrub, stemHabit: 'corkscrew', iridescence: 0.9 } },
  'Bred traits together': withBranch({ stemHabit: 'corkscrew', flowerColour: 'yellow', iridescence: 1 },
    { plant: { ...founder, stemHabit: 'weeping', sapHue: 0.55, podSound: 'popping', iridescence: 0.9 },
      flowers: { ...dry, spent: 2, sites: { flowering: 1, ordinary: [0, 2], branch: [] } } }),
  'Spent flowers': { ...inBloom, flowers: { pruned: 0, buds: 10, opened: 10, spent: 5.5, pods: 0 } },
  'After pruning': { ...inBloom, flowers: { pruned: 6, buds: 4, opened: 4, spent: 0, pods: 0 } },
  'Replacement buds': { ...inBloom, flowers: { pruned: 6, buds: 5.4, opened: 4, spent: 0, pods: 0 } },
  'Pods on 0 and 2': protectedHeads(inBloom, 0, 5),
  'After cutting 1 and 3': protectedHeads(inBloom, 2, 3),
  'Head 5 growing': protectedHeads(inBloom, 2, 3.4),
  ...Object.fromEntries(Object.entries(specimens).map(([name, plant]) => [name, liveLooks(plant)])),
  'Setting seed': { ...inBloom, fallenLeafPairs: 1.2, flowers: { pruned: 0, buds: 10, opened: 10, spent: 9, pods: 6.3 } },
  'Growing old': { ...inBloom, fallenLeafPairs: 2.8, browning: 0.55, flowers: { pruned: 0, buds: 10, opened: 10, spent: 9, pods: 10 } },
  'Dead of old age': { ...inBloom, fallenLeafPairs: 3.9, browning: 1, flowers: { pruned: 0, buds: 10, opened: 10, spent: 9, pods: 10 } },
  'Stressed': { ...inBloom, droop: 0.3 },
  'Wilting': { ...inBloom, droop: 0.65, browning: 0.15 },
  'Dying': { ...inBloom, droop: 0.92, browning: 0.6 },
  'Dead of neglect': { ...inBloom, droop: 1, browning: 1 },
  'Night': { ...inBloom, isDaylight: false },
  'Yellow branch': withBranch({ flowerColour: 'yellow' }),
  'Double white branch': withBranch({ flowerColour: 'white', petalForm: 'double' }),
  'Flat-leaved branch': withBranch({ leafForm: 'flat' }),
  'Sticky traps': withBranch({ hasGlands: true, hasStickyTraps: true }),
  'Glow': withBranch({ glow: { hue: 0.5, strength: 0.5, isPulsing: false } }, { isDaylight: false }),
  'Night scent': withBranch({ scent: 0.5 }, { isDaylight: false }),
  'Eye-spots': withBranch({ mimicry: { pattern: 'eye_spots', fidelity: 0.9 } }),
  'Bee-shaped lip': withBranch({ mimicry: { pattern: 'bee', fidelity: 0.9 } }),
  'Moth wing pattern': withBranch({ mimicry: { pattern: 'moth_wing', fidelity: 0.9 } }),
  'Condition-coloured leaves': withBranch({ moodHue: 0.45 }, { droop: 0.25 }),
  'Stress thorns': withBranch({ thornLength: 0.33 }),
  'Frost patterns': withBranch({ frostPattern: 0.5 }),
  'Frost patterns all over': {
    ...inBloom, flowers: { pruned: 0, buds: 10, opened: 10, spent: 0, pods: 0 }, plant: { ...founder, frostPattern: 0.9 },
  },
  'Closing leaves': withBranch({ closingSpeed: 0.45 }),
  'Cut branch': { ...inBloom, branch: { size: 1, part: null } },
  'Kept badly': { ...inBloom, heightCm: 33, leafPairs: 3.3, sideShoots: 2, flowers: { pruned: 0, buds: 5, opened: 4, spent: 0, pods: 0 } },
  'Shrub, seedling': { ...bare, heightCm: 5, leafPairs: 0.6, plant: shrub, bush: { ...grown, stems: 1 } },
  'Shrub, a month old': { ...bare, heightCm: 45, leafPairs: 6, sideShoots: 1.6, plant: shrub, bush: { ...grown, stems: 2.4 } },
  'Shrub in bloom': shrubInBloom,
  'Shrub with pods on 0 and 2': protectedHeads(shrubInBloom, 0, 5),
  'Shrub after cutting 1 and 3': protectedHeads(shrubInBloom, 2, 3),
  'Shrub head 5 growing': protectedHeads(shrubInBloom, 2, 3.4),
  'Shrub with spent flowers': { ...shrubInBloom, flowers: { pruned: 0, buds: 22, opened: 22, spent: 7, pods: 0 } },
  'Shrub after pruning': { ...shrubInBloom, flowers: { pruned: 7, buds: 15, opened: 15, spent: 0, pods: 0 } },
  'Shrub replacement buds': { ...shrubInBloom, flowers: { pruned: 7, buds: 18.4, opened: 15, spent: 0, pods: 0 } },
  'Shrub with pods': { ...shrubInBloom, flowers: { pruned: 0, buds: 22, opened: 22, spent: 20, pods: 14 } },
  'Shrub between flowers': shrubInLeaf,
  'Shrub, third year': { ...shrubInBloom, flowers: { pruned: 0, buds: 36, opened: 30, spent: 6, pods: 0 }, bush: { ...grown, stems: 9 } },
  'Shrub, leaves turning': { ...shrubInLeaf, bush: { ...grown, autumn: 0.5 } },
  'Shrub, late autumn': { ...shrubInLeaf, fallenLeafPairs: 6.5, bush: { ...grown, autumn: 0.85 } },
  'Shrub asleep': { ...shrubInLeaf, fallenLeafPairs: 13, bush: { ...grown, leafSize: 0, isAsleep: true } },
  'Shrub in spring': { ...shrubInLeaf, bush: { ...grown, leafSize: 0.35 } },
  'Shrub wilting': { ...shrubInBloom, droop: 0.65, browning: 0.15 },
  'Shrub, dead': { ...shrubInLeaf, droop: 1, browning: 1 },
  'Shrub with a red branch': { ...shrubInBloom, branch: { size: 1, part: { ...shrub, flowerColour: 'red', petalForm: 'double' } } },
  'Shrub asleep, cut branch': { ...shrubInLeaf, fallenLeafPairs: 13, bush: { ...grown, leafSize: 0, isAsleep: true }, branch: { size: 1, part: null } },
};
