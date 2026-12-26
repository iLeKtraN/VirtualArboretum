import type { Looks } from '../drawing/looks';
import type { CareAction, CauseOfDeath, HistoryLine, Meter, PastPlant, Plant, Seed, Stage, Trouble } from './api';

/** Everything the page says about a plant. Times are in the device's own time zone (SPEC §7.2). */

export const nameOf = (plant: { name: string | null }): string => plant.name ?? 'Your plant';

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
};

const deaths: Record<CauseOfDeath, string> = { neglect: 'neglect', old_age: 'old age' };

const list = (words: string[]): string => words.join(' and ');

/** The condition in one sentence, with the reason. */
export function describeCondition(plant: Plant): string {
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

/** The line under the name: the stage and age, or how far a dead plant got. */
export function describeStage(plant: Plant, now: Date): string {
  if (plant.diedAt === null) {
    return `${stages[plant.stage]}, ${describeAge(plant, now)}`;
  }
  const days = Math.floor((Date.parse(plant.diedAt) - Date.parse(plant.plantedAt)) / 86_400_000);
  return `${reached[plant.stage]}. It lived ${days <= 0 ? 'less than a day' : count(days, 'day')}.`;
}

function describeAge(plant: Plant, now: Date): string {
  const days = Math.floor((now.getTime() - Date.parse(plant.plantedAt)) / 86_400_000);
  return days <= 0 ? 'planted today' : `${count(days, 'day')} old`;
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

export const formatTime = (at: Date): string => at.toLocaleTimeString(undefined, { hour: 'numeric', minute: '2-digit' });

export const careDone: Record<CareAction, string> = {
  water: 'Watered.',
  feed: 'Fed.',
  prune_spent_flowers: 'Pruned the spent flowers.',
  prune_damage: 'Trimmed the damaged growth.',
  prune_sport: 'Cut off the mutated branch.',
  touch: 'The leaves closed.',
};

export function describeSeed({ packet }: Seed): string {
  const { looks, lifeDays } = packet;
  return `${flowersOf(looks)}, about ${Math.round(looks.heightCm)} cm tall. Well kept, it lives about ${count(Math.round(lifeDays), 'day')}.`;
}

const flowersOf = ({ plant }: Looks): string => `${plant.flowerColour[0]!.toUpperCase()}${plant.flowerColour.slice(1)} ${plant.petalForm} flowers`;

export function describePast(plant: PastPlant): string {
  const planted = formatDate(new Date(plant.plantedAt));
  if (plant.diedAt === null) {
    return `Planted ${planted}`;
  }
  const died = formatDate(new Date(plant.diedAt));
  const cause = plant.causeOfDeath === null ? '' : ` of ${deaths[plant.causeOfDeath]}`;
  return `${planted} to ${died}. ${reached[plant.stage]}, and died${cause}.`;
}

/** The size and age of a plant, living or dead, for the head of its journal. */
export function describeSize(plant: PastPlant, greatestHeightCm: number, now: Date): string {
  const until = plant.diedAt === null ? now.getTime() : Date.parse(plant.diedAt);
  const days = Math.floor((until - Date.parse(plant.plantedAt)) / 86_400_000);
  const age = days <= 0 ? 'less than a day' : count(days, 'day');
  const height = Math.round(greatestHeightCm);
  return plant.diedAt === null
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
      return arrivals[detail.to ?? ''] ?? 'It reached a new stage.';
    case 'milestone':
      return milestones[detail.code ?? ''] ?? 'It grew.';
    case 'dormant':
      return 'It dried out and went dormant.';
    case 'revived':
      return 'It woke up.';
    case 'sport_arose':
      return 'A branch mutated.';
    case 'trait_discovered':
      return `It showed a hidden trait: ${detail.trait_name}${detail.branch_key === undefined ? '' : ', on its mutated branch'}.`;
    default:
      return 'Something happened that this page has no words for.';
  }
}

export const count = (value: number, one: string): string => `${value} ${one}${value === 1 ? '' : 's'}`;
