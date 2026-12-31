/**
 * What can be seen of a plant, as `GET /api/garden` sends it (`PlantLooks` in the plant core, SPEC §6.1).
 *
 * Counts can have a fraction: 3.4 pairs of leaves are three full pairs and a fourth that is 40% grown.
 */
export interface Looks {
  /** Added by the page for live pictures only. */
  dna?: import('../page/api').Dna | null;
  heightCm: number;
  /** Pairs of true leaves grown so far, the fallen ones included. */
  leafPairs: number;
  /** How many of those have dropped, from the lowest up. */
  fallenLeafPairs: number;
  /** Without the mutated branch. */
  sideShoots: number;
  flowers: Flowers;
  /** 0 is upright and 1 is hanging down. */
  droop: number;
  /** 0 is fresh and 1 is brown all over. */
  browning: number;
  isDaylight: boolean;
  /** East to west projection when the observation has a place and time. */
  sunTurn?: number;
  plant: Part;
  /** The mutated branch, or null if there never was one. */
  branch: Branch | null;
  /** What a plant with several woody stems shows besides, or null for one with a single green stem. */
  bush: Bush | null;
}

export interface Bush {
  /** Woody stems from the ground, more each year. */
  stems: number;
  /** 0 to 1. After a winter all its leaves come out again at once, small at first. */
  leafSize: number;
  /** 0 is green and 1 is red and gold all over. */
  autumn: number;
  /** It rests, with bare twigs. */
  isAsleep: boolean;
}

/** Each number counts from the oldest head up: of the buds formed some have opened, and of those some are spent or are pods. Pruned heads are in none of them. */
export interface Flowers {
  buds: number;
  opened: number;
  spent: number;
  pods: number;
  /** How many of the oldest ordinary heads without a pod have been cut in this flowering. */
  pruned: number;
  /** Added by the page from the plant's pods. Absent in historical pictures that have only aggregate counts. */
  sites?: { flowering: number; ordinary: number[]; branch: number[] };
}

export interface Branch {
  /** 0 to 1, where 1 is a full-grown side shoot. */
  size: number;
  /** Null once it is cut and only a stub is left. */
  part: Part | null;
}

/** How the leaves and petals of the plant, or of its mutated branch, look. Hidden traits are null or false until seen. */
export interface Part {
  leafForm: 'flat' | 'cupped';
  hasGlands: boolean;
  hairs: number;
  /** Null while nobody can have seen it, on a bred plant without buds. */
  flowerColour: FlowerColour | null;
  petalForm: 'single' | 'double' | null;
  hasStickyTraps: boolean;
  glow: { hue: number; strength: number; isPulsing: boolean } | null;
  mimicry: Mimicry | null;
  closingSpeed: number | null;
  scent: number | null;
  moodHue: number | null;
  thornLength: number | null;
  /** How densely frost flowers cover the leaves. */
  frostPattern: number | null;
  /** How strongly the petals shimmer. */
  iridescence: number | null;
  /** Its flowers open for the full moon only: while `isOpen` is false, those counted as opened are closed. */
  moonBloom: { isOpen: boolean } | null;
  /** Crystal hue at a cut is 360° × sapHue. Both 0 and 1 are red. The first pruning shows them and they stay. */
  sapHue: number | null;
  /** It turns after the sun now. False at rest. */
  followsSun: boolean;
  /** What its dry pods do, from its first seeding on. */
  podSound: 'rattling' | 'popping' | null;
  /** How its stems grow, if not upright. */
  stemHabit: 'weeping' | 'corkscrew' | null;
}

export type FlowerColour = 'red' | 'yellow' | 'white';

export interface Mimicry {
  pattern: 'eye_spots' | 'bee' | 'moth_wing';
  fidelity: number;
}
