import type { FlowerColour, Looks } from '../drawing/looks';
import type { HistoryLine, Moment } from './api';
import { describeEvent, formatDate, formatDateAndYear, stages } from './words';

const dayMs = 86_400_000;
const captionMs = 20 * 3_600_000;

/** How fast a winter's sleep is played, compared to the rest of a life: five months of it as a week (F35). */
const asleepPace = 20;

/** Two pictures next to each other and how far it is from one to the next. */
export interface Between {
  from: Looks;
  to: Looks;
  share: number;
}

/** A life as it is played back: what it looked like and what had happened at any time in it. */
export class Timeline {
  readonly start: number;
  readonly end: number;
  private readonly times: number[];
  /** For each of the times, how long a replay takes to get there, in hours of the plant being awake. */
  private readonly played: number[];
  /** Oldest first. */
  private readonly lines: { at: number; line: HistoryLine }[];

  /** Needs at least two moments. `history` comes newest first, as the API sends it. */
  constructor(private readonly moments: readonly Moment[], history: readonly HistoryLine[]) {
    this.times = moments.map((moment) => Date.parse(moment.at));
    this.start = this.times[0]!;
    this.end = this.times.at(-1)!;
    this.played = [0];
    for (let index = 1; index < moments.length; index++) {
      const isAsleep = asleep(moments[index - 1]!) && asleep(moments[index]!);
      this.played.push(this.played[index - 1]! + (this.times[index]! - this.times[index - 1]!) / hourMs / (isAsleep ? asleepPace : 1));
    }
    this.lines = history.map((line) => ({ at: Date.parse(line.at), line })).reverse();
  }

  /** How much of the replay lies before a time. */
  playedAt(time: number): number {
    return through(this.times, this.played, time);
  }

  /** The time that a replay has got to. */
  timeAt(played: number): number {
    return through(this.played, this.times, played);
  }

  looksAt(time: number): Between {
    const next = nextOf(this.times, time);
    const [before, after] = [this.times[next - 1]!, this.times[next]!];
    return {
      from: this.moments[next - 1]!.looks,
      to: this.moments[next]!.looks,
      share: Math.min(1, Math.max(0, (time - before) / (after - before))),
    };
  }

  /** The date, counting the day it was planted as the first. With its year, unless that is the one it was planted in. */
  dateAt(time: number): string {
    const date = new Date(time);
    const isSameYear = date.getFullYear() === new Date(this.start).getFullYear();
    return `Day ${Math.round((midnight(time) - midnight(this.start)) / dayMs) + 1}, ${isSameYear ? formatDate(date) : formatDateAndYear(date)}`;
  }

  /** The last thing that happened in the hours before, or else the stage it was in. */
  captionAt(time: number): string {
    const last = this.lines.findLast(({ at, line }) => at <= time && time - at < captionMs && !isOnlyANeed(line));
    if (last !== undefined) {
      return describeEvent(last.line);
    }
    const moment = this.moments[Math.max(0, this.times.findLastIndex((at) => at <= time))]!;
    return asleep(moment) ? 'Asleep for the winter.' : `${stages[moment.stage]}.`;
  }

  /** The next notable event after a time, for stepping, or the end. */
  nextStop(time: number): number {
    // A picture shows an event once its hour is over.
    const next = this.lines.map(({ at, line }) => (isNotable(line) ? at + 3_600_000 : 0)).find((at) => at > time);
    return Math.min(next ?? this.end, this.end);
  }

  /** The colour of its own flowers, or null if none opened. */
  get flowerColour(): FlowerColour | null {
    return this.moments.find(({ looks }) => looks.flowers.opened >= 1)?.looks.plant.flowerColour ?? null;
  }

  get greatestHeightCm(): number {
    return Math.max(...this.moments.map((moment) => moment.looks.heightCm));
  }

  /**
   * The plant as pressed for the journal, once for each stage that is over: with the most open flowers for flowering, and
   * in its last hour for any other. The seed has none (phase 1b, P8). A plant that comes to a stage more than once is pressed once in each
   * year for it (ADR 0037, S11).
   */
  pressings(hasDied: boolean): Moment[] {
    const alive = hasDied ? this.moments.slice(0, -1) : this.moments;
    const runs: Moment[][] = [];
    for (const moment of alive) {
      if (runs.at(-1)?.[0]!.stage === moment.stage) {
        runs.at(-1)!.push(moment);
      } else {
        runs.push([moment]);
      }
    }
    if (!hasDied) {
      runs.pop(); // it isn't over
    }
    const byYear = Map.groupBy(runs.filter(([first]) => first!.stage !== 'seed'), (run) => `${new Date(run.at(-1)!.at).getFullYear()} ${run[0]!.stage}`);
    return [...byYear.values()].map((same) => {
      const during = same.flat();
      return during[0]!.stage !== 'flowering' ? during.at(-1)! : during.reduce((best, moment) => (openFlowers(moment) > openFlowers(best) ? moment : best));
    }).sort((one, other) => one.at.localeCompare(other.at));
  }

  /** What changed since a time, in a sentence or two, or nothing if nothing much did. */
  changesSince(time: number): string {
    const grown = Math.round(this.looksAt(this.end).to.heightCm - looks(this.looksAt(time)).heightCm);
    const events = this.lines.filter(({ at, line }) => at >= time && isNotable(line)).slice(-2).map(({ line }) => describeEvent(line));
    return [...(grown >= 1 ? [`${grown} cm taller.`] : []), ...events].join(' ');
  }
}

const looks = ({ from, to, share }: Between): Looks => (share < 0.5 ? from : to);

const hourMs = 3_600_000;

const asleep = ({ looks: { bush } }: Moment): boolean => bush?.isAsleep === true;

/** The place of the first number that is no less than a value, but never the first or beyond the last. They must be in order. */
function nextOf(numbers: readonly number[], value: number): number {
  let [low, high] = [1, numbers.length - 1];
  while (low < high) {
    const middle = Math.floor((low + high) / 2);
    if (numbers[middle]! < value) {
      low = middle + 1;
    } else {
      high = middle;
    }
  }
  return low;
}

/** Reads a value of one list off at the same place in the other, in between too. */
function through(from: readonly number[], to: readonly number[], value: number): number {
  const next = nextOf(from, value);
  const share = Math.min(1, Math.max(0, (value - from[next - 1]!) / (from[next]! - from[next - 1]!)));
  return to[next - 1]! + share * (to[next]! - to[next - 1]!);
}

const midnight = (time: number): number => new Date(time).setHours(0, 0, 0, 0);

const openFlowers = ({ looks: { flowers } }: Moment): number => flowers.opened - Math.max(flowers.spent, flowers.pods);

const isOnlyANeed = ({ kind }: HistoryLine): boolean => kind === 'needs_water' || kind === 'needs_food';

/** Like care, a move and pollen by hand are the gardener's own doing and no news to them. */
const isTheirDoing = ({ kind, detail }: HistoryLine): boolean =>
  kind === 'planted_in' || kind === 'moved' || kind === 'place_changed' || (kind === 'pollinated' && detail.way === 'by_hand');

const isNotable = (line: HistoryLine): boolean => line.care === null && !isOnlyANeed(line) && !isTheirDoing(line);
