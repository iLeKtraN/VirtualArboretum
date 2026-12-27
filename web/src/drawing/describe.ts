import type { Looks, Mimicry, Part } from './looks';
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
  const glitter = isFreezing && looks.heightCm > 0 && parts.some((part) => part && part.frostPattern !== null) ? ' Its frost patterns shine in the cold.' : '';
  return describePlant(looks) + rain + (isFreezing ? ' There is frost on the ground.' : '') + glitter;
}

function describePlant(looks: Looks): string {
  if (looks.heightCm <= 0) {
    return 'A seed on the soil.';
  }

  const { flowers, plant } = looks;
  const pods = Math.round(flowers.pods);
  const spent = Math.max(0, Math.round(flowers.spent) - pods);
  const open = Math.max(0, Math.floor(flowers.opened) - pods - spent);
  const buds = Math.max(0, Math.floor(flowers.buds) - Math.floor(flowers.opened));
  const pairs = Math.max(0, Math.ceil(looks.leafPairs) - Math.round(looks.fallenLeafPairs));

  const parts = [
    looks.heightCm < 1 ? 'A plant less than 1 cm tall' : `A plant about ${Math.round(looks.heightCm)} cm tall`,
    looks.leafPairs === 0 ? 'two seed leaves' : count(pairs, 'pair of leaves', 'pairs of leaves'),
  ];
  const add = (value: number, one: string, many?: string) => value > 0 && parts.push(count(value, one, many));
  add(buds, 'bud');
  add(open, `${flowerWords(plant)} flower`);
  add(spent, 'spent flower');
  add(pods, 'seed pod');
  if (plant.hasGlands && !plant.hasStickyTraps && pairs > 0) {
    parts.push('glands on its leaves');
  }
  parts.push(...hiddenTraits(plant, open > 0));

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

function describeBranch({ branch, plant, flowers }: Looks): string {
  if (branch === null) {
    return '';
  }
  if (branch.part === null) {
    return ' A stub where a branch was cut.';
  }

  const { part } = branch;
  const inFlower = flowers.opened > 0;
  const common = hiddenTraits(plant, inFlower);
  const differences = [
    inFlower && flowerWords(part) !== flowerWords(plant) && `${flowerWords(part)} flowers`,
    part.leafForm !== plant.leafForm && `${part.leafForm} leaves`,
    !part.hasStickyTraps && part.hasGlands && !plant.hasGlands && 'glands on its leaves',
    ...hiddenTraits(part, inFlower).filter((words) => !common.includes(words)),
  ].filter((words) => typeof words === 'string');
  return ` One branch is different${differences.length > 0 ? `: ${differences.join(', ')}` : ''}.`;
}

/** What a plant or a branch has shown of its hidden traits. */
const hiddenTraits = (part: Part, inFlower: boolean): string[] => [
  part.hasStickyTraps && 'sticky traps on its leaves',
  part.glow && 'glowing leaves',
  inFlower && part.mimicry && likeness[part.mimicry.pattern],
  part.scent !== null && 'scented flowers',
  part.moodHue !== null && 'leaves in another colour',
  part.frostPattern !== null && 'frost patterns on its leaves',
  part.thornLength !== null && 'thorns',
  part.closingSpeed !== null && 'leaves that close when touched',
].filter((words) => typeof words === 'string');

const flowerWords = (part: Part): string => `${part.petalForm === 'double' ? 'double ' : ''}${part.flowerColour ?? ''}`; // never null in flower
