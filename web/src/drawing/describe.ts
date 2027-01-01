import type { Bush, Looks, Mimicry, Part } from './looks';
import { headSlots } from './heads';
import { showsFrost, showsRain, type Weather } from './weather';

const numbers = ['no', 'one', 'two', 'three', 'four', 'five', 'six', 'seven', 'eight', 'nine', 'ten'];
const count = (value: number, one: string, many = `${one}s`): string => `${numbers[value] ?? value} ${value === 1 ? one : many}`;

const likeness: Record<Mimicry['pattern'], string> = {
  eye_spots: 'flowers with eye-spots',
  bee: 'flowers with a lip like a bee',
  moth_wing: 'flowers patterned like moth wings',
};

/** The picture in words (SPEC §6.7), for those who can't see it. */
export function describe(looks: Looks, weather: Weather | null = null): string {
  const rain = weather !== null && showsRain(weather) ? ' It is raining.' : '';
  const isFreezing = showsFrost(weather);
  const parts = [looks.plant, looks.branch?.part];
  const glitter = isFreezing && looks.heightCm > 0 && hasLeaves(looks) && parts.some((part) => part && part.frostPattern !== null) ? ' Its frost patterns shine in the cold.' : '';
  return describePlant(looks) + rain + (isFreezing ? ' There is frost on the ground.' : '') + glitter;
}

/** On packets the illustration shows first bloom, while the range describes full growth. */
export function describePacket(looks: Looks, range: string): string {
  return describePlant(looks, range);
}

function describePlant(looks: Looks, range?: string): string {
  if (looks.heightCm <= 0) {
    return 'A seed on the soil.';
  }

  const { flowers, plant } = looks;
  const pods = flowers.sites?.ordinary.length ?? Math.round(flowers.pods);
  const slots = headSlots(flowers);
  const spentWithPods = flowers.sites?.ordinary.filter((number) => {
    const index = slots[number];
    return index !== null && index !== undefined && index < Math.round(flowers.spent);
  }).length ?? pods;
  const spent = Math.max(0, Math.round(flowers.spent) - spentWithPods);
  const open = Math.max(0, Math.floor(flowers.opened) - pods - spent);
  const buds = Math.max(0, Math.floor(flowers.buds) - Math.floor(flowers.opened));
  const pairs = Math.max(0, Math.ceil(looks.leafPairs) - Math.round(looks.fallenLeafPairs));
  const isBushy = looks.bush !== null && looks.bush.stems > 1;
  const leaflets = looks.dna?.genes.LFN ?? 1;
  const tree = looks.bush?.stems === 1 && looks.dna?.genes.WOD === 1;
  const kind = isBushy ? 'A shrub' : tree ? 'A tree' : 'A plant';

  const parts = [
    range ? `${kind} that grows ${range} tall`
      : looks.heightCm < 1 ? `${kind} less than 1 cm tall` : `${kind} about ${Math.round(looks.heightCm)} cm tall`,
    ...(isBushy ? [count(Math.ceil(looks.bush!.stems), 'woody stem'), foliage(looks, looks.bush!)]
      : looks.bush?.isAsleep ? ['bare, with winter buds']
      : leaflets > 1 && hasLeaves(looks) ? ['compound leaves with ' + count(leaflets, 'leaflet') + ' each']
      : [looks.leafPairs === 0 ? 'two seed leaves' : count(pairs, 'pair of leaves', 'pairs of leaves')]),
  ];
  const add = (value: number, one: string, many?: string) => value > 0 && parts.push(count(value, one, many));
  add(buds, 'bud');
  const closed = plant.moonBloom?.isOpen === false;
  add(open, `${closed ? 'closed ' : ''}${flowerWords(plant)} flower`);
  add(spent, 'spent flower');
  add(pods, 'seed pod');
  add(flowers.pruned, 'cut flower stalk');
  if (plant.sapHue !== null && (flowers.pruned > 0 || looks.branch?.part === null)) {
    parts.push('crystals of sap at the cuts');
  }
  if (plant.podSound && pods) parts.push(`pods that ${plant.podSound === 'popping' ? 'pop' : 'rattle'} when tapped`);
  if (plant.followsSun && looks.isDaylight && looks.sunTurn !== undefined) parts.push('turning towards the sun');
  if (plant.hasGlands && !plant.hasStickyTraps && pairs > 0 && hasLeaves(looks)) {
    parts.push('glands on its leaves');
  }
  parts.push(...hiddenTraits(plant, open > 0, hasLeaves(looks)));

  if (looks.droop >= 0.75) {
    parts.push('hanging down');
  } else if (looks.droop >= 0.15) {
    parts.push('leaves drooping');
  }
  if (looks.browning >= 0.95) {
    parts.push('brown all over');
  } else if (looks.browning >= 0.2) {
    parts.push('turning brown');
  }
  return `${parts.join(', ')}.${describeBranch(looks)}`;
}

const hasLeaves = ({ bush }: Looks): boolean => bush === null || bush.leafSize > 0;

/** The leaves of a bush, which are too many to count. */
function foliage({ leafPairs, fallenLeafPairs, browning }: Looks, { leafSize, autumn, isAsleep }: Bush): string {
  if (isAsleep) {
    return 'bare twigs with winter buds';
  }
  if (leafSize < 0.9) {
    return 'new leaves coming out';
  }
  const isThin = fallenLeafPairs >= 0.2 * leafPairs;
  if (autumn < 0.25 || browning >= 0.95) {
    return isThin ? 'some leaves fallen' : 'full of leaves';
  }
  return isThin ? 'red and gold leaves, many of them fallen' : 'leaves turning red and gold';
}

function describeBranch(looks: Looks): string {
  const { branch, plant, flowers } = looks;
  if (branch === null) {
    return '';
  }
  if (branch.part === null) {
    return ' A stub where a branch was cut.';
  }

  const { part } = branch;
  const inFlower = flowers.opened > 0;
  const inLeaf = hasLeaves(looks);
  const common = hiddenTraits(plant, inFlower, inLeaf);
  const differences = [
    flowers.sites?.branch.length && count(flowers.sites.branch.length, 'seed pod'),
    part.podSound && (flowers.sites?.branch.length ?? flowers.pods) > 0 && `pods that ${part.podSound === 'popping' ? 'pop' : 'rattle'} when tapped`,
    part.followsSun && looks.isDaylight && looks.sunTurn !== undefined && 'turning towards the sun',
    inFlower && flowerWords(part) !== flowerWords(plant) && `${flowerWords(part)} flowers`,
    inLeaf && part.leafForm !== plant.leafForm && `${part.leafForm} leaves`,
    inLeaf && !part.hasStickyTraps && part.hasGlands && !plant.hasGlands && 'glands on its leaves',
    ...hiddenTraits(part, inFlower, inLeaf).filter((words) => !common.includes(words)),
  ].filter((words) => typeof words === 'string');
  return ` One branch is different${differences.length > 0 ? `: ${differences.join(', ')}` : ''}.`;
}

/** What a plant or a branch has shown of its hidden traits. */
const hiddenTraits = (part: Part, inFlower: boolean, inLeaf: boolean): string[] => [
  inLeaf && part.hasStickyTraps && 'sticky traps on its leaves',
  part.glow && 'glowing leaves',
  part.stemHabit === 'weeping' && 'arching, weeping stems',
  part.stemHabit === 'corkscrew' && 'corkscrew stems',
  inFlower && part.moonBloom?.isOpen === false && 'flowers waiting for the full moon',
  inFlower && part.moonBloom?.isOpen === true && 'flowers open for the full moon',
  inFlower && part.moonBloom?.isOpen !== false && !!part.iridescence && 'shimmering petals',
  inFlower && part.moonBloom?.isOpen !== false && part.mimicry && likeness[part.mimicry.pattern],
  part.scent !== null && 'scented flowers',
  part.moodHue !== null && 'leaves in another colour',
  inLeaf && part.frostPattern !== null && 'frost patterns on its leaves',
  part.thornLength !== null && 'thorns',
  part.closingSpeed !== null && 'leaves that close when touched',
].filter((words) => typeof words === 'string');

const flowerWords = (part: Part): string => `${part.petalForm === 'double' ? 'double ' : ''}${part.flowerColour ?? ''}`; // never null in flower
