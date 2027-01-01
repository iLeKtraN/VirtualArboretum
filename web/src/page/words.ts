import type { Looks } from '../drawing/looks';
import type { CareAction, CauseOfDeath, HeightRange, HistoryLine, Kind, Meter, Origin, PastPlant, Place, Plant, PlantLabel, Seed, Spot, Stage, Trouble, Weather } from './api';

/** Everything the page says about a plant. Times are in the device's own time zone (SPEC §7.2). */


/** For lists and the garden, where several can have no name: then the kind says which it is. */
export const labelOf = (plant: { name: string | null; kind: Kind | null }): string => plant.name ?? plant.kind?.name ?? 'A plant without a name';

export const stages: Record<Stage, string> = {
  seed: 'A seed in the soil',
  seedling: 'A seedling',
  vegetative: 'Growing',
  flowering: 'In flower',
  seeding: 'Setting seed',
  senescent: 'Growing old',
};

const troubleWords: Record<Trouble, string> = {
  dry: 'too dry',
  too_wet: 'too wet',
  hungry: 'short of food',
  too_much_food: 'overfed',
  too_cold: 'too cold',
};

const deaths: Record<CauseOfDeath, string> = { neglect: 'neglect', frost: 'frost', old_age: 'old age' };

const list = (words: string[]): string => words.join(' and ');

/** The condition in one sentence, with the reason. */
export function describeCondition(plant: Plant): string {
  if (plant.rest) {
    return plant.rest.until === null
      ? "Resting. It never gets warm enough here for it to sprout. In the greenhouse it would."
      : `Resting until about ${formatDate(dayOf(plant.rest.until))}, when it gets warm enough to sprout. It needs nothing until then.`;
  }
  if (plant.winter?.isAsleep) {
    return `Asleep for the winter. It needs nothing. ${wakes(plant)}`;
  }
  const troubles = list(plant.troubles.map((trouble) => troubleWords[trouble]));
  const why = troubles === '' ? '' : ` It is ${troubles}.`;
  switch (plant.condition) {
    case 'healthy':
      return troubles === '' ? 'Healthy.' : `Healthy, but ${troubles}.`;
    case 'stressed':
      return troubles === '' ? 'Stressed, and recovering.' : `Stressed.${why}`;
    case 'wilting':
      return troubles === '' ? 'Wilting, and recovering.' : `Wilting, and no longer growing.${why}`;
    case 'dying':
      return troubles === '' ? 'Very weak, and recovering.' : `Dying.${why}`;
    case 'dormant':
      return 'Dormant. It dried out, and water will wake it.';
    case 'dead':
      return plant.causeOfDeath === null ? 'It has died.' : `It died of ${deaths[plant.causeOfDeath]}.`;
  }
}

const wakes = ({ winter, spot }: Plant): string =>
  winter!.wakesOn !== null ? `Here it usually wakes around ${formatDate(dayOf(winter!.wakesOn))}.`
    : spot === 'greenhouse' ? 'It wakes within the hour.' // just moved there
    : 'Usually it never gets warm enough here for it to wake. In the greenhouse it would.';

/** When a plant that sleeps through the cold usually does so where it is, while it is awake. Empty for any other. */
export function describeWinter({ winter, spot }: Plant): string {
  if (winter === null || winter.isAsleep) {
    return '';
  }
  return spot === 'greenhouse' ? 'It stays awake all year in here. Outdoors it sleeps through the cold.'
    : winter.sleepsOn === null ? 'Usually it never gets cold enough here for it to sleep.'
    : `Here it usually falls asleep around ${formatDate(dayOf(winter.sleepsOn))}${winter.wakesOn === null ? '' : ` and wakes around ${formatDate(dayOf(winter.wakesOn))}`}. The weather decides.`;
}

/** The line under the name: the stage and age, or how far a dead plant got. */
export function describeStage(plant: Plant, now: Date): string {
  if (plant.diedAt === null) {
    return `${plant.winter?.isAsleep ? 'Asleep' : stages[plant.stage]}, ${describeAge(plant, now)}`;
  }
  const days = Math.floor((Date.parse(plant.diedAt) - Date.parse(plant.plantedAt)) / 86_400_000);
  return `${reached[plant.stage]}. It lived ${describeDays(days)}.`;
}

function describeAge(plant: Plant, now: Date): string {
  const days = Math.floor((now.getTime() - Date.parse(plant.plantedAt)) / 86_400_000);
  return days <= 0 ? 'planted today' : `${describeDays(days)} old`;
}

/** How long something took, such as "3 years and 20 days". */
export function describeDays(days: number): string {
  const [years, rest] = [Math.floor(days / 365.25), Math.floor(days % 365.25)];
  return days <= 0 ? 'less than a day'
    : years === 0 ? count(days, 'day')
    : `${count(years, 'year')}${rest === 0 ? '' : ` and ${count(rest, 'day')}`}`;
}

export function describeMeter(meter: Meter, tooMuch: string): string {
  return meter.level > 1 ? tooMuch : `${Math.round(meter.level * 100)}%`;
}

/** When a need comes, such as "Needs water tomorrow afternoon", or nothing if it isn't in sight. */
export function describeNeed(meter: Meter, what: string, now: Date): string {
  if (meter.isNeededNow) {
    return `Needs ${what} now`;
  }
  return meter.neededAt === null ? '' : `Needs ${what} ${partOfDay(new Date(meter.neededAt), now)}`;
}

export const notIdentified = 'Not identified yet';

/** Whether it is a cross that only insects have made, with a flower to tell it by (phase 3, F24). */
export const canIdentify = ({ kind, openFlowers }: Plant): boolean => kind?.cross?.isIdentified === false && (openFlowers.plant || openFlowers.branch);

/** What a plant in the garden asks for or has come to, in a word or two. Empty if all is well. */
export function describeCall(plant: Plant): string {
  if (plant.condition === 'dead') {
    return plant.causeOfDeath === null ? 'Died' : `Died of ${deaths[plant.causeOfDeath]}`;
  }
  if (plant.rest !== null) {
    return 'Resting';
  }
  if (plant.winter?.isAsleep) {
    return 'Asleep';
  }
  const needs = [plant.water.isNeededNow ? 'water' : '', plant.food.isNeededNow ? 'food' : ''].filter((need) => need !== '');
  return plant.troubles.includes('too_cold') ? 'Freezing'
    : needs.length > 0 ? `Needs ${list(needs)}`
    : plant.frostAt !== null ? 'Frost is coming'
    : plant.condition === 'dormant' ? 'Dormant'
    : plant.condition === 'wilting' ? 'Wilting'
    : plant.condition === 'dying' ? 'Dying'
    : canIdentify(plant) ? notIdentified
    : '';
}

/** How many plants got water or food. */
export const describeCareForAll = (action: 'water' | 'feed', plants: number): string =>
  plants === 0 ? (action === 'water' ? 'No plant has room for more water yet.' : 'No plant can take more food yet.')
    : `${action === 'water' ? 'Watered' : 'Fed'} ${count(plants, 'plant')}.`;

export const describePlace = (spot: Spot, number: number): string => `${spots[spot]}, place ${number}`;

export const spots: Record<Spot, string> = { greenhouse: 'In the greenhouse', outdoors: 'Outdoors' };

/** Such as "8 °C, light rain". */
export function describeWeather({ temperature, rainMillimetres }: Weather, region = regionOf(navigator.language)): string {
  const falls = temperature < 0 ? 'snow' : 'rain';
  const sky = rainMillimetres < 0.1 ? 'dry' : rainMillimetres < 2.5 ? `light ${falls}` : rainMillimetres < 7.6 ? falls : `heavy ${falls}`;
  return `${degrees(temperature, region)}, ${sky}`;
}

/** The frost to come, or nothing. */
export function describeFrost({ frostAt }: Plant, now: Date): string {
  if (frostAt === null) {
    return '';
  }
  const at = new Date(frostAt);
  return at.getTime() <= now.getTime() ? 'It is freezing outdoors.' : `Frost is expected ${partOfDay(at, now)}. It harms the plant from the first hour.`;
}

/** The coldest and the warmest month at a place, and how much it rains. */
export function describeClimate({ months }: Place, region = regionOf(navigator.language)): string {
  const warmth = months.map((month) => month.dayTemperature + month.nightTemperature);
  const [coldest, warmest] = [warmth.indexOf(Math.min(...warmth)), warmth.indexOf(Math.max(...warmth))];
  const wetDays = Math.round(months.reduce((sum, month) => sum + month.wetDays, 0));
  const during = (month: number) => `${monthName(month)} it is ${degrees(months[month]!.nightTemperature, region)} at night and ${degrees(months[month]!.dayTemperature, region)} by day`;
  return `In ${during(coldest)}, in ${during(warmest)}. It rains on ${count(wetDays, 'day')} a year.`;
}

/** Whether seeds sprout outdoors now, or from when. */
export function describeSeason({ isGrowingSeason, seasonStarts }: Place, now: Date): string {
  if (isGrowingSeason) {
    return 'It is warm enough now for a seed to sprout outdoors.';
  }
  if (seasonStarts === null) {
    return 'It never gets warm enough there for a seed to sprout outdoors. Use the greenhouse for that.';
  }
  const until = dateFrom(seasonStarts, now);
  return `A seed planted outdoors now rests until about ${until}, when it gets warm enough. In the greenhouse it sprouts at once.`;
}

const monthName = (month: number): string => new Date(2026, month, 15).toLocaleDateString(undefined, { month: 'long' });

/** A date, with its year if that is another one. */
function dateFrom(date: string, now: Date): string {
  const day = dayOf(date);
  return day.getFullYear() === now.getFullYear() ? formatDate(day)
    : formatDateAndYear(day);
}

/** A date without a time, as that day where the device is. */
const dayOf = (date: string): Date => new Date(`${date}T00:00:00`);

const degrees = (celsius: number, region: string | undefined): string =>
  region !== undefined && fahrenheit.has(region) ? `${Math.round(celsius * 1.8 + 32)} °F` : `${Math.round(celsius)} °C`;

const fahrenheit = new Set(['US', 'BS', 'BZ', 'FM', 'KY', 'LR', 'MH', 'PW', 'PR', 'GU', 'VI', 'AS', 'MP']);

const regionOf = (language: string): string | undefined => new Intl.Locale(language).maximize().region;

const parts = ['night', 'morning', 'afternoon', 'evening'] as const;

/** A moment to come, as a part of a day. */
export function partOfDay(at: Date, now: Date): string {
  const part = parts[Math.floor(at.getHours() / 6)]!;
  const days = Math.round((startOfDay(at) - startOfDay(now)) / 86_400_000); // rounded, as a day can have 23 or 25 hours
  if (at.getTime() - now.getTime() < 3_600_000) {
    return 'within the hour';
  }
  if (days <= 0) {
    if (part === parts[Math.floor(now.getHours() / 6)]) {
      return 'in a few hours';
    }
    return part === 'evening' ? 'this evening' : `this ${part}`;
  }
  if (part === 'night') {
    // The small hours belong to the night before.
    return days === 1 ? 'tonight' : days === 2 ? 'tomorrow night' : `on ${weekdayOrDate(new Date(at.getTime() - 6 * 3_600_000), days - 1)} night`;
  }
  return days === 1 ? `tomorrow ${part}` : `on ${weekdayOrDate(at, days)} ${part}`;
}

/** A moment that has been, such as "yesterday", to follow "since". */
export function pastDay(at: Date, now: Date): string {
  const days = Math.round((startOfDay(now) - startOfDay(at)) / 86_400_000);
  return days <= 0 ? 'earlier today' : days === 1 ? 'yesterday' : weekdayOrDate(at, days);
}

export const startOfDay = (at: Date): number => new Date(at.getFullYear(), at.getMonth(), at.getDate()).getTime();

const weekdayOrDate = (at: Date, days: number): string =>
  days < 7 ? at.toLocaleDateString(undefined, { weekday: 'long' }) : formatDate(at);

export const formatDate = (at: Date): string => at.toLocaleDateString(undefined, { day: 'numeric', month: 'long' });

export const formatDateAndYear = (at: Date): string => at.toLocaleDateString(undefined, { day: 'numeric', month: 'long', year: 'numeric' });

export const formatTime = (at: Date): string => at.toLocaleTimeString(undefined, { hour: 'numeric', minute: '2-digit' });

export const careDone: Record<CareAction, string> = {
  water: 'Watered.',
  feed: 'Fed.',
  prune_spent_flowers: 'Pruned the spent flowers.',
  prune_damage: 'Trimmed the damaged growth.',
  prune_sport: 'Cut off the mutated branch.',
  touch: 'The leaves closed.',
};

/** The service has already rounded both ends of the range. */
export function heightRange({ from, to }: HeightRange): string {
  return from >= 200 ? `${from / 100} to ${to / 100} m` : `${from} to ${to} cm`;
}

export function describeSeed({ packet }: Seed): string {
  const { looks, lifeDays, growsToCm, growsOnAfterFlowering } = packet;
  const about = `${flowersOf(looks)}. Grows ${heightRange(growsToCm)} tall.`
    + (growsOnAfterFlowering ? ' It flowers long before reaching its full height.' : '');
  return looks.bush === null ? `${about} Well kept, it lives about ${count(Math.round(lifeDays), 'day')}.`
    : `${about} A woody plant that flowers again and again. Outdoors it sleeps through the cold. Well kept, it lives about ${count(Math.round(lifeDays / 365), 'year')}.`;
}

/** When there is a sapling of a seed too, or nothing if there never is. */
export function describeSapling({ sapling }: Pick<Seed, 'sapling'>, now: Date): string {
  return sapling === null ? ''
    : sapling.leavesAfter !== null ? `Until ${dateFrom(sapling.leavesAfter, now)} there is a sapling too. It has its first leaves and is some weeks ahead of a seed.`
    : `A sapling is available from ${dateFrom(sapling.comesOn!, now)}.`;
}

/** When a seasonal seed leaves the shelf or comes back, or that this season's was taken. */
export function describeShelfTime({ comesOn, leavesAfter, isTaken }: Pick<Seed, 'comesOn' | 'leavesAfter' | 'isTaken'>, now: Date): string {
  if (comesOn !== null) {
    return `It comes on ${dateFrom(comesOn, now)}.`;
  }
  return isTaken ? "You have taken this season's seed. There is another next year."
    : `On the shelf until ${dateFrom(leavesAfter!, now)}, and again every year.`;
}

const flowersOf = ({ plant }: Looks): string => `${plant.flowerColour![0]!.toUpperCase()}${plant.flowerColour!.slice(1)} ${plant.petalForm} flowers`;

export function describePast(plant: PastPlant): string {
  const end = plant.takenOutAt ?? plant.diedAt;
  const planted = dateInLife(plant.plantedAt, end ?? new Date().toISOString());
  if (plant.takenOutAt !== null) {
    return `${planted} to ${dateInLife(plant.takenOutAt, plant.plantedAt)}. ${reached[plant.stage]}, and you took it out.`;
  }
  if (plant.diedAt === null) {
    return `Planted ${planted}`;
  }
  const died = dateInLife(plant.diedAt, plant.plantedAt);
  const cause = plant.causeOfDeath === null ? '' : ` of ${deaths[plant.causeOfDeath]}`;
  return `${planted} to ${died}. ${reached[plant.stage]}, and died${cause}.`;
}

/** A date, with its year if the other end of the life is in another one. */
function dateInLife(at: string, other: string): string {
  const date = new Date(at);
  return date.getFullYear() === new Date(other).getFullYear() ? formatDate(date) : formatDateAndYear(date);
}

/** The size and age of a plant, living or dead, for the head of its journal. */
export function describeSize(plant: PastPlant, greatestHeightCm: number, now: Date): string {
  const end = plant.diedAt ?? plant.takenOutAt;
  const until = end === null ? now.getTime() : Date.parse(end);
  const days = Math.floor((until - Date.parse(plant.plantedAt)) / 86_400_000);
  const age = describeDays(days);
  const height = Math.round(greatestHeightCm);
  return end === null
    ? `It is ${age} old${height < 1 ? '' : `, and ${height} cm at its tallest`}.`
    : `It lived ${age}${height < 1 ? '' : ` and reached ${height} cm`}.`;
}

/** What a pressed drawing shows. */
export const pressedStages: Record<Stage, string> = {
  seed: 'Seed',
  seedling: 'Seedling',
  vegetative: 'In leaf',
  flowering: 'In flower',
  seeding: 'Setting seed',
  senescent: 'In old age',
};

const reached: Record<Stage, string> = {
  seed: 'Never sprouted',
  seedling: 'Got as far as a seedling',
  vegetative: 'Grew, but never flowered',
  flowering: 'Flowered',
  seeding: 'Flowered and set seed',
  senescent: 'Lived to old age',
};

const milestones: Record<string, string> = {
  true_leaves: 'The first true leaves came out.',
  second_leaf_pair: 'A second pair of leaves came out.',
  side_shoots: 'Side shoots appeared.',
  half_height: 'It reached half its height.',
  full_leaf: 'It was in full leaf.',
  buds_forming: 'Buds formed.',
  full_bloom: 'It was in full bloom.',
};

const arrivals: Record<string, string> = {
  seedling: 'It sprouted.',
  vegetative: 'It started to put on leaves.',
  flowering: 'The first flower opened.',
  seeding: 'It began to set seed.',
  senescent: 'It began to grow old.',
};

const careInHistory: Record<CareAction, string> = {
  water: 'You watered it.',
  feed: 'You fed it.',
  prune_spent_flowers: 'You pruned the spent flowers.',
  prune_damage: 'You trimmed damaged growth.',
  prune_sport: 'You cut off the mutated branch.',
  touch: 'You touched its leaves, and they closed.',
};

/** One line of history as a sentence (SPEC §7.5). */
export function describeEvent({ kind, care, detail }: HistoryLine): string {
  if (care !== null) {
    return careInHistory[care];
  }
  switch (kind) {
    case 'needs_water':
      return 'It became thirsty.';
    case 'needs_food':
      return 'It became hungry.';
    case 'stressed':
      return 'It became stressed.';
    case 'wilted':
      return 'It began to wilt and stopped growing.';
    case 'dying':
      return 'It was dying.';
    case 'recovered':
      return detail.to === 'healthy' ? 'It was healthy again.' : `It got better, from ${detail.from} to ${detail.to}.`;
    case 'died':
      return `It died of ${deaths[detail.cause as CauseOfDeath]}.`;
    case 'stage_changed':
      return detail.to === 'vegetative' && (detail.from === 'flowering' || detail.from === 'seeding') ? 'Its flowering was over, and it went back to its leaves.'
        : arrivals[detail.to ?? ''] ?? 'It reached a new stage.';
    case 'milestone':
      return milestones[detail.code ?? ''] ?? 'It grew.';
    case 'pollinated':
      return describePollen(detail);
    case 'planted_in':
      return `You planted ${detail.start === 'sapling' ? 'it as a sapling' : 'it'} ${detail.to === 'outdoors' ? 'outdoors' : 'in the greenhouse'}.`;
    case 'moved':
      return `You moved it ${detail.to === 'outdoors' ? 'outdoors' : 'into the greenhouse'}.`;
    case 'taken_out':
      return 'You took it out.';
    case 'place_changed':
      return 'You changed your place, and it came along.';
    case 'dormant':
      return detail.reason === 'winter' ? 'It fell asleep for the winter.' : 'It dried out and went dormant.';
    case 'revived':
      return detail.reason === 'winter' ? 'It woke from its winter sleep.' : 'It woke up.';
    case 'sport_arose':
      return 'A branch mutated.';
    case 'trait_discovered':
      return `It showed a hidden trait: ${detail.trait_name}${detail.branch_key === undefined ? '' : ', on its mutated branch'}.`;
    default:
      return 'Something happened that this page has no words for.';
  }
}

function describePollen({ way, result, side, other = 'a plant without a name', flower }: Record<string, string>): string {
  const branch = flower === 'branch' ? ', on its mutated branch' : '';
  if (way === 'by_itself') {
    return result === 'pod' ? 'It had no pod when its flowers ended, so it pollinated itself.' : "Its flowers ended without a pod. It doesn't take its own pollen.";
  }
  if (way === 'by_insects') {
    return side === 'unknown' ? `An insect brought pollen from an unknown plant${flower === 'branch' ? ' to its mutated branch' : ''}.`
      : side === 'own' ? `An insect put its own pollen on it${branch}.`
      : side === 'received' ? `An insect brought pollen from ${other}${flower === 'branch' ? ' to its mutated branch' : ''}.`
      : `An insect took pollen from it${flower === 'branch' ? ', from its mutated branch,' : ''} to ${other}.`;
  }
  if (side === 'own') {
    return result === 'pod' ? `You put its own pollen on it${branch}.` : "You put its own pollen on it, but it doesn't take that.";
  }
  if (result === 'not_related') {
    return `${side === 'received' ? `You put pollen from ${other} on it${branch}` : `You took pollen from it for ${other}`}, but the two aren't closely enough related for a pod.`;
  }
  return side === 'received' ? `You put pollen from ${other} on it${branch}.` : `You took pollen from it${flower === 'branch' ? ', from its mutated branch,' : ''} for ${other}.`;
}

/** Where a bred seed or plant comes from (phase 3, F21). */
export function describeOrigin({ seedParent, pollenParent, generation, pollinatedAt }: Origin): string {
  const nameOf = (plant: PlantLabel | null): string => (plant === null ? 'an unknown plant' : plant.name ?? 'a plant without a name');
  const [seed, pollen] = [nameOf(seedParent), nameOf(pollenParent)];
  const parents = seedParent.id === pollenParent?.id ? `A seed of ${seed}, with its own pollen.` : `A seed of ${seed}, with pollen from ${pollen}.`;
  return `${parents} Generation ${generation}, pollinated on ${formatDate(new Date(pollinatedAt))}.`;
}

export const count = (value: number, one: string): string => `${value} ${one}${value === 1 ? '' : 's'}`;
