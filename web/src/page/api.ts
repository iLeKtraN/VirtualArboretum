import type { FlowerColour, Looks } from '../drawing/looks';

/** The requests in ADR 0023. Names and codes are as the API sends them. */

export type Stage = 'seed' | 'seedling' | 'vegetative' | 'flowering' | 'seeding' | 'senescent';
export type Condition = 'healthy' | 'stressed' | 'wilting' | 'dying' | 'dormant' | 'dead';
export type Trouble = 'dry' | 'too_wet' | 'hungry' | 'too_much_food' | 'too_cold';
export type CareAction = 'water' | 'feed' | 'prune_spent_flowers' | 'prune_damage' | 'prune_sport' | 'touch';
export type CareOutcome = 'recorded' | 'already_recorded' | 'plant_is_dead' | 'touch_not_recorded' | 'plant_is_resting';
export type CauseOfDeath = 'neglect' | 'frost' | 'old_age';
export type Spot = 'greenhouse' | 'outdoors';

export interface Meter {
  /** 0 is empty and 1 is full. Above 1 is too much. */
  level: number;
  /** Below this the plant suffers. */
  needBelow: number;
  isNeededNow: boolean;
  neededAt: string | null;
}

/** This hour's weather, in °C and millimetres. */
export interface Weather {
  temperature: number;
  /** Rain, or snow as water. */
  rainMillimetres: number;
  /** Whether it comes from the weather service, or is made up because that couldn't be asked. */
  isReal: boolean;
}

/** What kind of plant one is: its common and Latin names, or what its cross is called. */
export interface Kind {
  name: string;
  /** Null for a cross. */
  latinName: string | null;
  cross: Cross | null;
  /** Its name stands in quotes at the end of `name` too. The last two are as for a cross (request 0023). */
  variety: { id: string; name: string; isGiven?: boolean; namedBy?: string | null } | null;
}

/** A cross of two kinds or crosses. The one that bore its first seeds is the first parent. */
export interface Cross {
  id: string;
  /** Without a variety. */
  name: string;
  /** The second one is null until the cross is identified. */
  parents: [string, string | null];
  /** False while only insects have made it. Until then it can't be named. */
  isIdentified: boolean;
  /** Whether it came with a gift, and so keeps its name. Always sent; not yet read by the page (request 0023). */
  isGiven?: boolean;
  /** Who named it, if it came with a gift and its breeder named it. Always sent; not yet read by the page (request 0023). */
  namedBy?: string | null;
}

/** From which the page can build a plant. What everything means stands in `contract/plant-language.md`. */
export interface Dna {
  /** The version of the plant language. */
  language: number;
  genes: ShownGenes;
  state: {
    heightCm: number;
    nodes: number;
    stems: number;
    /** Null until it has grown past that node. */
    branchesFrom: number | null;
    /** Null while there is no head. */
    floweringStems: number | null;
    leafSize: number;
    leavesFallen: number;
    droop: number;
  };
  /** Null if it never had a mutated branch. Its `genes` are null once it is cut. */
  branch: { path: string; size: number; genes: ShownGenes | null } | null;
}

/** By their codes in the plant language, section 2. All are always there; null is not seen yet. */
export interface ShownGenes {
  THK: number; WOD: number; PHY: 'alternate' | 'opposite' | 'whorl';
  BRP: number; BRA: number; BLR: number; API: number; GRV: number; LEN: number;
  LFL: number; LFW: number; LFN: number; LOB: number; LFT: number; LFP: number; LVS: number;
  LCH: number; LCT: number; BKC: number; SWL: number; SWP: number;
  LFC: 'flat' | 'cupped'; GLD: 'plain' | 'glandular'; TRI: number;
  FLN: number | null; FLZ: number | null; PTN: number | null;
  FLC: 'red' | 'yellow' | 'white' | null; FLD: 'single' | 'double' | null;
  ORT: 'flower' | 'none'; ORN: 'none'; ORB: 'none'; ORU: 'none'; ORF: 'none';
  LUM: true | null; LUMH: number | null; LUMI: number | null; LUMP: 'steady' | 'pulsing' | null;
  MIM: 'eye_spots' | 'bee' | 'moth_wing' | null; MIMF: number | null;
  TCH: true | null; TCHS: number | null; NFR: true | null; NFRI: number | null;
  MOOD: true | null; MOODH: number | null; THN: true | null; THNL: number | null;
  IRI: true | null; IRII: number | null; XSP: true | null; XSPH: number | null;
  FRS: true | null; FRSD: number | null; CARN: true | null; MNB: true | null; SUN: true | null;
  POD: 'rattling' | 'popping' | null; FRM: 'weeping' | 'corkscrew' | null;
}

export interface Plant {
  id: string;
  name: string | null;
  kind: Kind | null;
  plantedAt: string;
  /** Whether it came up by itself. Always sent; not yet read by the page (request 0015). */
  isSelfSown?: boolean;
  /** Who gave its seed, while its flower can be shown to them. Always sent; not yet read by the page (request 0024). */
  canShowTo?: string | null;
  seenAt: string;
  stage: Stage;
  condition: Condition;
  troubles: Trouble[];
  water: Meter;
  food: Meter;
  canPrune: { spentFlowers: boolean; damagedGrowth: boolean; branch: boolean };
  discoveries: { code: string; name: string }[];
  spot: Spot;
  /** Which place there, from 1. */
  number: number;
  /** When it freezes next, if that is within two days and would harm it. */
  frostAt: string | null;
  /** Null in the greenhouse. */
  weather: Weather | null;
  /**
   * For a plant that sleeps through the cold: whether it does now, and when it usually falls asleep and wakes where it is, as dates.
   * `sleepsOn` is null where it usually stays awake, and `wakesOn` also where it usually never gets warm enough.
   */
  winter: { isAsleep: boolean; sleepsOn: string | null; wakesOn: string | null } | null;
  /** Only for a seed out of season. `until` is a date such as "2027-05-08", or null if the season never comes. */
  rest: { until: string | null } | null;
  looks: Looks;
  /** The same in the plant language: its genes that show, and how far it has grown. */
  dna: Dna | null;
  /** Which flowers are open: the plant's own and those on its mutated branch. */
  openFlowers: {
    plant: boolean;
    branch: boolean;
    /** The flowers that can get pollen now, one by one. None once the plant bears four pods from this flowering. */
    forPollen: Flower[];
  };
  /** Which of its flowerings it is in, or comes to next, from 1. */
  flowering: number;
  /** In the order the pollen came, those of earlier flowerings too. */
  pods: Pod[];
  /** Only once that was seen. */
  rejectsOwnPollen: boolean;
  diedAt: string | null;
  causeOfDeath: CauseOfDeath | null;
}

/** A plant as another one names it: by its own name, or else its kind. */
export interface PlantLabel {
  id: string;
  name: string | null;
}

/** One flower. Its number counts from 0 in each flowering, apart for the mutated branch (`contract/plant-language.md`). */
export interface Flower {
  isOnBranch: boolean;
  number: number;
}

/** A pod with three seeds. What they will become isn't told. */
export interface Pod {
  id: string;
  /** In which of the plant's flowerings the pollen came. */
  flowering: number;
  /** Whether it can be opened. */
  isRipe: boolean;
  isOnBranch: boolean;
  /** The flower that it grows on, or null for a pod from before that was kept. */
  flower: Flower | null;
  /** Null while a cross that insects made isn't identified. */
  pollen: PlantLabel | null;
  isOwnPollen: boolean;
  isPollenFromBranch: boolean;
  /** Not null if the pollen came from outside the garden. `pollen` is null then. */
  outside?: OutsidePollen | null;
  way: 'by_hand' | 'by_itself' | 'by_insects';
  pollinatedAt: string;
  /** Which of the three were kept, from 1. */
  kept: number[];
  /** Which of those were given to somebody since. Always sent; not yet read by the page (request 0023). */
  given?: number[];
  /** What cross or variety its seeds are called, or null if they are simply of a kind from the shelf. */
  seedsAre: string | null;
}

/** Where a bred seed or plant comes from. */
export interface Origin {
  pod: string;
  kind: Kind;
  /** 1 for a seed of two plants from the shelf. */
  generation: number;
  seedParent: PlantLabel;
  /** Null as for a pod. */
  pollenParent: PlantLabel | null;
  /** As for a pod. */
  outside?: OutsidePollen | null;
  pollinatedAt: string;
}

/** The seeds of one pod in the drawer. */
export interface BredSeeds {
  origin: Origin;
  inDrawer: number;
}

/** Clouds, wind and air in this hour, only for the eye (ADR 0042). A value is null when the weather service doesn't know it. */
export interface Sky {
  /** The share of the sky that clouds cover, 0 to 1. */
  cloudCover: number | null;
  /** Up to 3 km, fog too. */
  cloudCoverLow: number | null;
  /** From 3 to 8 km. */
  cloudCoverMiddle: number | null;
  /** Above 8 km. */
  cloudCoverHigh: number | null;
  /** At 10 m above the ground. */
  windMetresPerSecond: number | null;
  /** Where it blows from: 0 is north and 90 east. Below 360. */
  windFromDegrees: number | null;
  /** The strongest gust within the hour. */
  gustMetresPerSecond: number | null;
  /** Relative humidity, 0 to 1. */
  humidity: number | null;
  /** How far one can see. */
  visibilityMetres: number | null;
}

/** The hour that the plants live in. Day and moon are what the plants go by, which can differ a little from the real sky. */
export interface Environment {
  /** The server's time. */
  worldTime: string;
  /** The number of the gardener's place, an H3 cell of size 4. Null without one. */
  hexagon: string | null;
  /** 0 up to 1: 0 is new and 0.5 is full. */
  moonPhase: number;
  /** Its day has fixed hours, and there is no weather. */
  greenhouse: {
    isDaylight: boolean;
    /** How tall a plant can get there. A taller one can't be moved in. */
    ceilingCm: number;
  };
  /** There without a plant outdoors too. Null without a place. */
  outdoors: {
    isDaylight: boolean;
    weather: Weather;
    /** Null when the forecast doesn't know this hour. It is never made up. */
    sky: Sky | null;
    /** The place's time zone, such as "America/Los_Angeles", only for a clock. Null until it is known. */
    timeZone: string | null;
  } | null;
}

/** The soil of one place outdoors. All but `number` are shares from 0 to 1. */
export interface Soil {
  /** Which place outdoors, from 1. */
  number: number;
  /** With a living plant on it, this is the plant's water, but never above 1. */
  moisture: number;
  /** How much food it holds, of the most it can. */
  food: number;
  /** How much of the ground fallen leaves cover. */
  leafCover: number;
  /** By how much shade, leaves and roots together slow its drying today. */
  slowerDrying: number;
  /** Whether seeds on the ground may come up there when it is free. Always sent; not yet read by the page (request 0015). */
  seedsComeUp?: boolean;
}

/** The seeds of one pod that lie on the ground outdoors, where they can be picked up until they come up or rot (request 0015). */
export interface FallenSeeds {
  origin: Origin;
  /** Their numbers in the pod, from 1 to 3. */
  seeds: number[];
  fellAt: string;
  rotsAt: string;
}

/** What stands in the garden: the greenhouse first, then by place. */
export interface Garden {
  /** All eight places outdoors, or none without a place on the map. Optional only until the page uses it (request 0014): it is always sent. */
  soil?: Soil[];
  plants: Plant[];
  /** Whether there is a place on the map, without which nothing can be outdoors. */
  hasPlace: boolean;
  environment: Environment;
}

/** A place on the map and what is usual there, in °C and millimetres. */
export interface Place {
  /** The number of an H3 cell of size 4. */
  hexagon: string;
  /** January to December. */
  months: { dayTemperature: number; nightTemperature: number; rainMillimetres: number; wetDays: number }[];
  /** Whether a seed planted outdoors now sprouts. If not, `seasonStarts` says from when, or null for never. */
  isGrowingSeason: boolean;
  seasonStarts: string | null;
}

/** The part of the world that gardeners share, about 120 km across. `GET /api/region` answers `{ region }`, null without a place. */
export interface Region {
  /** The number of an H3 cell of size 3. `cellToBoundary` of h3-js gives its outline. */
  code: string;
  /** If false, nobody has opened it yet: what follows is null, and there are no parks. */
  isOpen: boolean;
  name: string | null;
  /** The Monday on which its week began, in its own time. */
  weekStarted: string | null;
  /** When the next one begins. Parks and, later, wild plants change only then. */
  nextWeekAt: string | null;
  /** 3 to 12, best known first. */
  parks: Park[];
}

/** A place where wild plants grow more densely. */
export interface Park {
  /** Stays the same from week to week. */
  id: string;
  name: string;
  /** `glade` is a made-up place, where there are too few real ones. */
  type: 'park' | 'reserve' | 'garden' | 'resort' | 'zoo' | 'aquarium' | 'theme_park' | 'glade';
  /** One point, in degrees north and east, also for a large park. */
  latitude: number;
  longitude: number;
}

/** What grows wild around the gardener this week. `GET /api/region/wild` answers `{ wild }`, null without a place or while the region isn't open. */
export interface Wild {
  /** The Monday on which the week began. `POST /api/region/wild/{number}/take` wants it back as `week`. */
  weekStarted: string;
  /** How many seeds can still be taken this week: 3 to 0. */
  findsLeft: number;
  /** 24 to 36. The same for everybody in the region. */
  plants: WildPlant[];
}

export interface WildPlant {
  /** Names it for this week. */
  number: number;
  /** The `id` of its park, or null for the open country. */
  park: string | null;
  kind: WildKind;
  state: 'leaves' | 'flowers' | 'pods' | 'asleep';
  /** By daylight. The colour and form of its flowers are null while it has none. */
  looks: Looks;
  dna: Dna;
  /** Whether the gardener has taken a seed of it. */
  isTaken: boolean;
  /** Whether it is a cross. Then `kind.name` is the cross's name and `kind.latinName` is null. Always sent; not yet read by the page (request 0027). */
  isCross?: boolean;
  /** Whether its seed came from the region's living park. Always sent; not yet read by the page (request 0027). */
  isFromPark?: boolean;
  /** The region from which a bird brought its seed, such as "Eugene". Null for all but one a week in spring and late summer. Always sent; not yet read by the page (request 0028). */
  broughtFrom?: string | null;
}

export interface WildKind {
  name: string;
  latinName: string | null;
}

/** Where and when a seed was found. `park` is null for the open country. */
export interface FoundAt {
  region: string;
  park: string | null;
  at: string;
  /** The region from which a bird had brought that plant's own seed, such as "Eugene". Null for most. Always sent; not yet read by the page (request 0028). */
  broughtFrom?: string | null;
}

/**
 * Something to see in the region for two weeks, once in each season. `GET /api/region/sighting` answers `{ sighting }`, null most of the time.
 * `PUT /api/region/sighting/note` with `{ text }` notes it in the journal.
 */
export interface Sighting {
  /** `lantern_meadow`, `ember_slope`, `old_goldenbough` or `first_winterwake`. New ones can come. */
  code: string;
  name: string;
  description: string;
  kind: WildKind;
  park: Park;
  startedAt: string;
  endsAt: string;
  /** All to be drawn together, by daylight. */
  plants: { number: number; looks: Looks; dna: Dna }[];
  isNoted: boolean;
}

/** A sighting in the gardener's journal: `GET /api/sightings`, newest first. `PATCH` and `DELETE /api/sightings/{id}` change and remove one. */
export interface SightingNote {
  id: string;
  code: string;
  name: string;
  region: string;
  park: string;
  /** The Monday on which it began. */
  startedOn: string;
  notedAt: string;
  /** Null if it was noted without words. */
  text: string | null;
}

/** A seed from the wild in the drawer. `POST /api/garden` sows it with `find` in place of `seed`. */
export interface Find {
  id: string;
  kind: WildKind;
  found: FoundAt;
  /** As on `WildPlant`. Always sent; not yet read by the page (request 0027). */
  isCross?: boolean;
}

/** What a seed brought along when somebody gave it. It never changes, except that the names of who leaves are taken off. */
export interface Gift {
  id: string;
  kind: Kind;
  /** 0 for a seed that nobody bred. */
  generation: number;
  /** Who gave it. Null once they have left. */
  from: string | null;
  givenAt: string;
  /** Where it came from first: a pod, the wild or the seed shelf. */
  source: 'bred' | 'found' | 'shelf';
  /** Who bred or found it, which can be somebody else than who gave it. Null for one of a season, and once they have left. */
  by: string | null;
  /** When it was bred, or null. */
  pollinatedAt: string | null;
  /** Null for a seed that nobody bred. */
  seedParent: GiftParent | null;
  /** The same one as the other if it was its own pollen. Null if that isn't known, or nobody bred it. */
  pollenParent: GiftParent | null;
  isPollenUnknown: boolean;
  /** For one from the wild. */
  found: FoundAt | null;
  /** The region in whose living park it grew, or null. `by` is null then. Always sent; not yet read by the page (request 0026). */
  livingPark?: string | null;
}

/** A parent on a gift's label. It can't be opened. `looks` is how it was in flower, by daylight, or null if it hadn't flowered. */
export interface GiftParent {
  id: string;
  name: string | null;
  kind: string | null;
  looks: Looks | null;
  /** The hidden traits seen on it. */
  traits: string[];
  /** Whether it was a wild plant, from which an insect brought the pollen. Then only `kind` is known. Always sent; not yet read by the page (request 0025). */
  isWild?: boolean;
  /** Whether it stood in a living park, from which an insect brought the pollen. Then `kind` is its kind, or the name of its cross. Always sent; not yet read by the page (request 0027). */
  isFromPark?: boolean;
}

/** The answer to identifying a cross. `isKindUnknown` is true if one of its parents is a kind that the gardener has never met. Then nothing is identified. */
export interface Identified {
  newCross: { id: string; name: string } | null;
  isKindUnknown?: boolean;
  plant: Plant;
}

/**
 * Pollen that an insect brought from a wild plant or a living park. `kind` and `region` are null until the cross is identified: then say only
 * that it came from outside. Always sent; not yet read by the page (request 0025).
 */
export interface OutsidePollen {
  kind: { code: string; name: string } | null;
  region: string | null;
  /** What the plant was called that it came from, if that was a cross. Then `kind` is null. Always sent; not yet read by the page (request 0027). */
  cross?: string | null;
  /** Whether that grew in the region's living park, and not wild. Always sent; not yet read by the page (request 0027). */
  isFromPark?: boolean;
  /** `kind.name` or `cross`. Always sent; not yet read by the page (request 0027). */
  name?: string | null;
}

/** The seeds of one gift in the drawer: `GET /api/gifts`. `POST /api/garden` sows one with `gift` in place of `seed`. */
export interface Gifts {
  gift: Gift;
  inDrawer: number;
}

/**
 * Somebody who can be given seeds: `GET /api/gifts/people`. `POST /api/gifts` gives them
 * `{ to, requestId, count }` and one of `pod`, `seed`, `find` and `gift`.
 */
export interface SeedTaker {
  id: string;
  name: string;
}

/** Whether others can give one seeds: `GET` and `PUT /api/gifts/taking`. Null until one has chosen. */
export interface Taking {
  isOn: boolean | null;
}

/** In centimetres. */
export interface HeightRange {
  from: number;
  to: number;
}

/** A seed on the shelf, now or later in the year. Dates are such as "2027-06-01". */
export interface Seed {
  code: string;
  name: string;
  latinName: string;
  /** `growsToCm` is how tall such plants can get, in rounded steps. Some flower long before that: `growsOnAfterFlowering`. */
  packet: { looks: Looks; lifeDays: number; growsToCm: HeightRange; growsOnAfterFlowering: boolean };
  /** Null for one that is always there. */
  season: 'spring' | 'summer' | 'autumn' | 'winter' | null;
  isOnShelf: boolean;
  /** Null while it is there. */
  comesOn: string | null;
  /** Its last day, or null if it isn't there or always is. */
  leavesAfter: string | null;
  /** Whether this season's was taken. */
  isTaken: boolean;
  inDrawer: number;
  /** A young plant of it that is there in one season, planted straight from the shelf, or null for never. Dates as above. */
  sapling: { comesOn: string | null; leavesAfter: string | null } | null;
}

export interface PastPlant {
  id: string;
  name: string | null;
  kind: Kind | null;
  plantedAt: string;
  stage: Stage;
  diedAt: string | null;
  causeOfDeath: CauseOfDeath | null;
  /** When the gardener took it out alive, or null. */
  takenOutAt: string | null;
  isInGarden: boolean;
  /** Whether it came up by itself. Always sent; not yet read by the page (request 0015). */
  isSelfSown?: boolean;
  /** Whether it was dead for two weeks and went away by itself. Always sent; not yet read by the page (request 0015). */
  hasRotted?: boolean;
  /** Where its seed was found in the wild, or null. Always sent; not yet read by the page (request 0018). */
  found?: FoundAt | null;
  /** Whether somebody gave its seed. Always sent; not yet read by the page (request 0023). */
  isGift?: boolean;
}

export type SpecimenGroup = 'kind' | 'flower_colour' | 'petal_form' | 'leaf_form' | 'hidden_trait';

/** A pressed plant in the herbarium: the first that showed one thing. */
export interface Specimen {
  group: SpecimenGroup;
  code: string;
  /** For kinds and traits. */
  name: string | null;
  latinName: string | null;
  seenAt: string;
  plant: PastPlant;
  looks: Looks;
}

/** A plant in a family tree. */
export interface Relative {
  plant: PastPlant;
  /** Null for one from the shelf or the wild. `pollen` is null if it isn't known, because insects brought it and the cross isn't identified. */
  parents: { seed: PlantLabel; pollen: PlantLabel | null; isPollenUnknown: boolean; outside?: OutsidePollen | null } | null;
  /** At its best in flower. Null if it hasn't flowered. */
  looks: Looks | null;
  /** The hidden traits seen on it. */
  traits: string[];
  /** The label of its seed, if somebody gave it, with its parents. Always sent; not yet read by the page (request 0023). */
  gift?: Gift | null;
}

/** How far a line is on its way to a name. The numbers are how many plants of each of its two generations were seen in flower. */
export interface Line {
  state: 'growing' | 'not_alike' | 'looks_like_another' | 'not_identified' | 'ready';
  first: number;
  second: number;
  /** The kind or variety that it looks like. */
  like: string | null;
  /** Hidden traits that wait for something, such as frost, and how many of these plants have shown each. */
  waiting: { trait: string; plants: number }[];
}

export interface Family {
  plants: Relative[];
  line: Line | null;
}

export interface HistoryLine {
  at: string;
  /** An event kind, or `care`. */
  kind: string;
  care: CareAction | null;
  detail: Record<string, string>;
}

export interface Note {
  id: string;
  text: string;
  writtenAt: string;
  editedAt: string | null;
}

export type GuessKind = 'first_flower' | 'greatest_height' | 'days_lived' | 'flower_colour';

/** `date`, such as "2027-01-08", is for the first flower. `number` is centimetres or days. */
export interface Guess {
  kind: GuessKind;
  date: string | null;
  number: number | null;
  /** Only for the colour of the flowers. */
  colour: FlowerColour | null;
}

/** What the seed packet said, or null for a bred seed, and how the gardener's last few plants did, newest first. */
export interface GuessHelp {
  growsToCm: HeightRange | null;
  lifeDays: number | null;
  earlier: { name: string | null; plantedAt: string; diedAt: string; firstFlowerAt: string | null; greatestHeightCm: number }[];
}

/** All that is kept about one plant. `history` and `notes` come newest first. */
export interface Journal {
  plant: PastPlant;
  /** Null for a plant from the seed shelf, the wild or somebody else. */
  origin: Origin | null;
  /** The label of its seed, if somebody gave it. Always sent; not yet read by the page (request 0023). */
  gift?: Gift | null;
  /** As for a plant in the garden. Always sent; not yet read by the page (request 0024). */
  canShowTo?: string | null;
  history: HistoryLine[];
  notes: Note[];
  guesses: Guess[];
  /** What can be guessed about it. */
  questions: GuessKind[];
}

/** What could be seen of a plant at one hour, by daylight. */
export interface Moment {
  at: string;
  stage: Stage;
  /** Which of its flowerings it was in, or came to next, from 1. */
  flowering: number;
  looks: Looks;
}

/** A pod in a replay. It counts for the moments of its flowering from `pollinatedAt` on. */
export interface ReplayPod {
  flowering: number;
  pollinatedAt: string;
  /** The flower that it grew on, or null for a pod from before that was kept. */
  flower: Flower | null;
}

/** By the hour, or less often in a life of years. `isExact` is false if the rules have changed since, so that it may differ from what was seen. */
export interface ReplayedLife {
  moments: Moment[];
  /** In the order the pollen came, for past plants too. */
  pods: ReplayPod[];
  isExact: boolean;
}

export interface Notice {
  id: string;
  kind: string;
  level: string;
  title: string;
  body: string;
  occurredAt: string;
  plantId: string | null;
  isRead: boolean;
  /** With `flower_shown`: the flower, to draw. Its plant can't be opened. Always sent; not yet read by the page (request 0024). */
  flower?: { id: string; looks: Looks } | null;
}

/** `unread` counts older ones too, which aren't in the list. */
export interface NoticeList {
  unread: number;
  notices: Notice[];
}

interface Option {
  code: string;
  name: string;
  description: string;
}

/** What there is to choose from. Levels come lowest first. */
export interface NoticeOptions {
  channels: (Option & { defaultMinLevel: string })[];
  levels: Option[];
  categories: Option[];
  kinds: (Option & { category: string; level: string })[];
}

/** The most specific rule counts: kind, then category, then neither. */
export interface NoticeRule {
  channel: string;
  category: string | null;
  kind: string | null;
  minLevel: string;
  isEnabled: boolean;
}

export interface Device {
  id: number;
  label: string | null;
  addedAt: string;
  lastSentAt: string | null;
}

/** Who is signed in. */
export interface Account {
  /** Null for the keeper until they choose one. */
  name: string | null;
  /** Whether they run the arboretum, and have the page for guests. */
  isKeeper: boolean;
}

/** What a link is for. */
export interface LinkPurpose {
  /** Who chooses a new password with it, or null if it is for a new guest, who chooses a name too. */
  name: string | null;
}

/** The keeper's page for guests. */
export interface Guests {
  /** By name. */
  guests: {
    id: string;
    name: string;
    joinedAt: string;
    /** False once the keeper has ended it. Their garden stays. */
    hasAccess: boolean;
    /** When everything of theirs is deleted, or null while they stay. */
    removedAt: string | null;
    /** Whether they left of their own accord. If not, the keeper can still keep their garden. */
    hasLeft: boolean;
  }[];
  /** The links that still work, the newest first. What is in them is told only once, as they are made. */
  invitations: {
    id: string;
    /** The guest whose lost password it replaces, or null if it is for somebody new. */
    guest: string | null;
    createdAt: string;
    expiresAt: string;
  }[];
  /** How many guests there can be: those with access and the links for somebody new. */
  most: number;
}

/** When everything of somebody's is deleted, unless they come back or are kept. */
export interface Removal {
  removedAt: string;
}

/** The gardener has to sign in first. */
export class SignedOutError extends Error {}

/** The server said no, and why. */
export class RefusedError extends Error {
  constructor(message: string, readonly status?: number) { super(message); }
}

/** No usable answer came, so whether the request was carried out isn't known. */
export class UnreachableError extends Error {}

export const api = {
  signIn: async (password: string): Promise<void> => {
    await send('POST', 'session', { password });
  },
  signOut: async (): Promise<void> => {
    await send('DELETE', 'session');
  },
  getGarden: () => read<Garden>('GET', 'garden'),
  getPlant: async (id: string): Promise<Plant> => (await read<{ plant: Plant }>('GET', `garden/${id}`)).plant,
  /** Without a number it gets the first free place in the spot. */
  plant: async (seed: string, name: string, spot: Spot, number: number | null, sapling = false): Promise<Plant> =>
    (await read<{ plant: Plant }>('POST', 'garden', { seed, name, spot, number, sapling })).plant,
  /** Sows a seed from the drawer, which uses it up. */
  sow: async (pod: string, name: string, spot: Spot, number: number | null): Promise<Plant> =>
    (await read<{ plant: Plant }>('POST', 'garden', { pod, name, spot, number })).plant,
  pollinate: (id: string, pollen: { from: string; fromBranch: boolean; onBranch: boolean; flower: number; flowering: number; requestId: string }) =>
    read<{ outcome: 'pollinated' | 'own_pollen_rejected' | 'not_related'; newCross: { id: string; name: string } | null; plant: Plant }>('POST', `garden/${id}/pollen`, pollen),
  /** Only while it is in flower. `newCross` is null if it was identified before. */
  identify: (id: string) => read<Identified>('POST', `garden/${id}/identify`),
  /** Keeping a seed again changes nothing. */
  keepSeeds: async (id: string, pod: string, seeds: number[]): Promise<Plant> =>
    (await read<{ plant: Plant }>('POST', `garden/${id}/pods/${pod}/seeds`, { seeds })).plant,
  /** Without a number it gets the first free place in the spot. A living plant in that place comes to where this one was. */
  move: async (id: string, spot: Spot, number: number | null = null): Promise<Plant> =>
    (await read<{ plant: Plant }>('POST', `garden/${id}/place`, { spot, number })).plant,
  /** For good, dead or alive. */
  clear: async (id: string): Promise<void> => {
    await send('DELETE', `garden/${id}`);
  },
  /** Answers how many plants got some. */
  careForAll: async (action: 'water' | 'feed', requestId: string): Promise<number> =>
    (await read<{ plants: number }>('POST', 'garden/care', { action, requestId })).plants,
  getPlace: async (): Promise<Place | null> => (await read<{ place: Place | null }>('GET', 'place')).place,
  /** A new hexagon's climate has to be looked up first, which takes a while. */
  setPlace: async (hexagon: string): Promise<Place> => (await read<{ place: Place }>('PUT', 'place', { hexagon }, 60_000)).place,
  care: (id: string, action: CareAction, requestId: string) =>
    read<{ outcome: CareOutcome; plant: Plant }>('POST', `garden/${id}/care`, { action, requestId }),
  listSeeds: () => read<Seed[]>('GET', 'seeds'),
  listBred: () => read<BredSeeds[]>('GET', 'seeds/bred'),
  /** Taking it again in the same season changes nothing. */
  takeSeed: (code: string) => read<Seed[]>('POST', `seeds/${code}/take`),
  getHerbarium: () => read<Specimen[]>('GET', 'herbarium'),
  listPastPlants: () => read<PastPlant[]>('GET', 'plants'),
  getJournal: (id: string) => read<Journal>('GET', `plants/${id}`),
  getReplay: (id: string) => read<ReplayedLife>('GET', `plants/${id}/replay`),
  rename: async (id: string, name: string): Promise<void> => {
    await send('PUT', `plants/${id}/name`, { name });
  },
  getFamily: (id: string) => read<Family>('GET', `plants/${id}/family`),
  /** Only when its line is ready. */
  nameLine: async (plantId: string, name: string): Promise<void> => {
    await send('POST', `plants/${plantId}/variety`, { name });
  },
  renameVariety: async (id: string, name: string): Promise<void> => {
    await send('PUT', `varieties/${id}/name`, { name });
  },
  /** Empty gives a cross its made-up name back. */
  nameCross: async (id: string, name: string): Promise<void> => {
    await send('PUT', `crosses/${id}/name`, { name });
  },
  /** `noteId` is made up for each new note, so that sending it again doesn't add another. */
  addNote: async (plantId: string, noteId: string, text: string): Promise<void> => {
    await send('PUT', `plants/${plantId}/notes/${noteId}`, { text });
  },
  editNote: async (plantId: string, noteId: string, text: string): Promise<void> => {
    await send('PATCH', `plants/${plantId}/notes/${noteId}`, { text });
  },
  deleteNote: async (plantId: string, noteId: string): Promise<void> => {
    await send('DELETE', `plants/${plantId}/notes/${noteId}`);
  },
  getGuessHelp: (plantId: string) => read<GuessHelp>('GET', `plants/${plantId}/guess-help`),
  guess: async (plantId: string, guess: Guess): Promise<void> => {
    await send('POST', `plants/${plantId}/guesses`, guess);
  },
  listNotices: () => read<NoticeList>('GET', 'notices'),
  markRead: async (newestSeen: string): Promise<void> => {
    await send('POST', 'notices/read', { newestSeen });
  },
  dismiss: async (id: string): Promise<void> => {
    await send('DELETE', `notices/${id}`);
  },
  getNoticeSettings: () => read<{ options: NoticeOptions; rules: NoticeRule[] }>('GET', 'notices/settings'),
  saveNoticeRules: async (rules: NoticeRule[]): Promise<void> => {
    await send('PUT', 'notices/settings', { rules });
  },
  /** `publicKey` is null if the server can't send to devices. */
  getPush: () => read<{ publicKey: string | null; devices: Device[] }>('GET', 'push'),
  addDevice: async (subscription: PushSubscriptionJSON, label: string): Promise<number> =>
    (await read<{ id: number }>('POST', 'push/devices', { subscription, label })).id,
  removeDevice: async (id: number): Promise<void> => {
    await send('DELETE', `push/devices/${id}`);
  },
};

async function read<T>(method: string, path: string, body?: unknown, patienceMs?: number): Promise<T> {
  const answer = await send(method, path, body, patienceMs);
  try {
    return (await answer.json()) as T;
  } catch {
    throw new UnreachableError('The answer was cut off.');
  }
}

async function send(method: string, path: string, body?: unknown, patienceMs = 20_000): Promise<Response> {
  let answer: Response;
  try {
    answer = await fetch(`/api/${path}`, {
      method,
      signal: AbortSignal.timeout(patienceMs),
      ...(body === undefined ? {} : { body: JSON.stringify(body), headers: { 'Content-Type': 'application/json' } }),
    });
  } catch {
    throw new UnreachableError('No answer.');
  }

  if (answer.ok) {
    return answer;
  }
  if (answer.status === 401) {
    throw new SignedOutError();
  }
  if (answer.status === 429) {
    throw new RefusedError('Too many tries. Wait a minute, then try again.');
  }
  if (answer.status >= 500) {
    throw new UnreachableError(`The server answered ${answer.status}.`);
  }
  const problem = (await answer.json().catch(() => null)) as { title?: string; detail?: string } | null;
  throw new RefusedError(problem?.detail ?? problem?.title ?? `The server answered ${answer.status}.`, answer.status);
}

/** Names one tap or one new note, so that sending it again doesn't count twice. */
export function newRequestId(): string {
  // crypto.randomUUID is missing when the page isn't served over https, as on a phone during development.
  const bytes = crypto.getRandomValues(new Uint8Array(16));
  bytes[6] = (bytes[6]! & 0x0f) | 0x40;
  bytes[8] = (bytes[8]! & 0x3f) | 0x80;
  const hex = Array.from(bytes, (byte) => byte.toString(16).padStart(2, '0')).join('');
  return [hex.slice(0, 8), hex.slice(8, 12), hex.slice(12, 16), hex.slice(16, 20), hex.slice(20)].join('-');
}

/** Whether others can look at the garden. Not yet read by the page (request 0021). */
export interface GardenDoor {
  isOpen: boolean;
}

/** Somebody else's garden that can be visited. */
export interface OpenGarden {
  id: string;
  /** Its owner's name. */
  name: string;
  /** Whether one hears its news. Always sent; not yet read by the page (request 0024). */
  isFollowed?: boolean;
}

/** Somebody's garden as others may see it, by the visitor's own hour and without what its owner hasn't seen yet. */
export interface VisitedGarden {
  /** Its owner's name. Null only for one's own, before the keeper has one. */
  name: string | null;
  /** Whether it is day for the visitor. The whole garden is drawn by that, the greenhouse too. */
  isDaylight: boolean;
  /** The greenhouse first, and then by place. */
  plants: VisitedPlant[];
  /** One for each place outdoors, or none if the garden has no outdoors. */
  soil: {
    number: number;
    /** In steps of a tenth, as is `leafCover`. */
    moisture: number;
    leafCover: number;
  }[];
}

export interface VisitedPlant {
  id: string;
  name: string | null;
  kind: WildKind | null;
  /** Who named its cross or its variety, if that wasn't the garden's owner. Always sent; not yet read by the page (request 0023). */
  crossNamedBy?: string | null;
  varietyNamedBy?: string | null;
  spot: Spot;
  number: number;
  isAlive: boolean;
  /** While its flowers are held back, every head is a bud, and their colour and form are null. */
  looks: Looks;
  dna: Dna;
  /** Where its pods grow. Nothing else is told of them. */
  pods: { flowering: number; isOnBranch: boolean; flower: Flower | null }[];
}

/** A living park that can be looked at, from `GET /api/parks`. It says nothing about who lives there. */
export interface ParkEntry {
  /** The number of its region. `GET /api/parks/{region}` answers with the `LivingPark`. */
  region: string;
  /** What the region is called: "Seattle's living park". */
  name: string;
  /** Whether it is in the gardener's own region. */
  isOwn: boolean;
  /** Whether it is in the gardener's zone: they can water it while they are there. Always sent; not yet read by the page (request 0027). */
  isInZone?: boolean;
  /** Until when the gardener is there today, if they said so with `PUT /api/here`. Always sent; not yet read by the page (request 0027). */
  hereUntil?: string | null;
}

/**
 * A line of a park's journal: `GET /api/parks/{region}/journal`, newest first. What doesn't belong to its sort is null.
 * - `sown`: the park began.
 * - `first_flower`: `kind` flowered there for the first time.
 * - `first_trait`: `traitName` was seen there for the first time, on `kind`.
 * - `dry_spell`: from `at` until `endedAt`, which is null while it lasts.
 * - `care`: who looked after the zone's parks in the week from `week` on.
 * - `identified`: somebody was the first in the zone to identify the cross `kind`. Always sent; not yet read by the page (request 0029).
 */
export interface ParkJournalEntry {
  what: 'sown' | 'first_flower' | 'first_trait' | 'dry_spell' | 'care' | 'identified';
  at: string;
  kind: WildKind | null;
  isCross: boolean;
  trait: string | null;
  traitName: string | null;
  endedAt: string | null;
  /** A Monday, such as "2027-03-01". */
  week: string | null;
  /** In the order of the alphabet. Only who said yes, and only for who lives in the zone. */
  names: string[];
  /** How many more there were. */
  others: number;
}

/** `GET /api/park`. Null without a place, or while the region isn't open. */
export interface CurrentPark {
  park: LivingPark | null;
}

/**
 * A garden that nobody owns. Who lives in its region can water a bed, `POST /api/park/beds/{number}/water`, and take a seed of a pod,
 * `POST /api/park/pods/{id}/take`, both with `{ requestId }`. Both answer with the park as it is then.
 */
export interface LivingPark {
  region: string;
  name: string;
  isOwn: boolean;
  /** Whether it is day for who looks. The park is drawn by that, as on a visit. */
  isDaylight: boolean;
  /** How many seeds can still be taken this week, here and in the wild together. Null in another region's park. */
  findsLeft: number | null;
  /** Four. */
  beds: ParkBed[];
  /** By bed and place. */
  plants: ParkPlant[];
  /** Whether it is in the gardener's zone. Always sent; not yet read by the page (request 0027). */
  isInZone?: boolean;
  /** Whether the gardener can water it now: in their own region always, elsewhere in their zone while they are there. Always sent; not yet read by the page (request 0027). */
  canWater?: boolean;
  /** As on `ParkEntry`. Always sent; not yet read by the page (request 0027). */
  hereUntil?: string | null;
  /** Whether the gardener's name may stand in the journals of their zone's parks: `PUT /api/park/name`. Null until they have chosen. Always sent; not yet read by the page (request 0027). */
  showsName?: boolean | null;
  /** How many regions of its zone are open. With 1, a name there tells the region. Always sent; not yet read by the page (request 0027). */
  regionsInZone?: number;
}

export interface ParkBed {
  /** From 1. */
  number: number;
  /** Whether the stream runs through it, which waters it once a week when it is dry. */
  hasStream: boolean;
  /** It can be watered unless it is moist. */
  state: 'moist' | 'drying' | 'dry';
  /** Its eight places, with numbers as in a garden outdoors. */
  soil: VisitedGarden['soil'];
}

export interface ParkPlant {
  id: string;
  /** What it is called: its kind, or its cross by the name that it has in the zone. */
  kind: WildKind | null;
  bed: number;
  /** From 1 to 8. */
  number: number;
  isAlive: boolean;
  looks: Looks;
  dna: Dna;
  pods: {
    id: string;
    flowering: number;
    isOnBranch: boolean;
    flower: Flower | null;
    isRipe: boolean;
    /** Without the one that always stays. 0 while it isn't ripe, and in another region's park. */
    seedsToTake: number;
  }[];
  /** What is known of its cross, or null for a kind. Always sent; not yet read by the page (request 0029). */
  cross?: ParkCross | null;
  /** Whether the gardener can identify its cross now. Always sent; not yet read by the page (request 0029). */
  canIdentify?: boolean;
}

/** A cross in a living park. All parks of a zone know it by the same name, which is the `kind.name` of its plants (ADR 0053). */
export interface ParkCross {
  /** For `PUT /api/parks/crosses/{id}/name`. */
  id: string;
  /** Whether somebody in the zone has identified it. Until then its name is a made-up one. */
  isIdentified: boolean;
  /** What it is a cross of. Null until it is identified. */
  seedParent: string | null;
  pollenParent: string | null;
  /** Whether its name can still change. */
  isProposed: boolean;
  /** Whether the gardener was the first to identify it. */
  isOwnFind: boolean;
  /** Who was. Null if they don't show their name, have left, or the reader lives in another zone: then it was somebody. */
  foundBy: string | null;
  /** Whether the gardener can name it now. */
  canName: boolean;
}

/** `POST /api/parks/{region}/plants/{id}/identify`, without a body. */
export interface ParkIdentified {
  /** To be named, if the gardener is the first. Null if somebody was before them, or `isKindUnknown`. */
  newCross: { id: string; name: string } | null;
  /** Whether it goes back to a kind that the gardener doesn't know yet. */
  isKindUnknown: boolean;
  /** The park as it is then. */
  park: LivingPark;
}
