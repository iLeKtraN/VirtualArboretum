import type { FlowerColour, Looks } from '../drawing/looks';
import type { HistoryLine, Moment } from './api';
import { describeEvent, formatDate, stages } from './words';

const dayMs = 86_400_000;
const captionMs = 20 * 3_600_000;

/** Two hourly pictures and how far it is from one to the next. */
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
  /** Oldest first. */
  private readonly lines: { at: number; line: HistoryLine }[];

  /** Needs at least two moments. `history` comes newest first, as the API sends it. */
  constructor(private readonly moments: readonly Moment[], history: readonly HistoryLine[]) {
    this.times = moments.map((moment) => Date.parse(moment.at));
    this.start = this.times[0]!;
    this.end = this.times.at(-1)!;
    this.lines = history.map((line) => ({ at: Date.parse(line.at), line })).reverse();
  }

  looksAt(time: number): Between {
    const next = Math.min(this.times.length - 1, Math.max(1, this.times.findIndex((at) => at >= time)));
    const [before, after] = [this.times[next - 1]!, this.times[next]!];
    return {
      from: this.moments[next - 1]!.looks,
      to: this.moments[next]!.looks,
      share: Math.min(1, Math.max(0, (time - before) / (after - before))),
    };
  }

  /** The date, counting the day it was planted as the first. */
  dateAt(time: number): string {
    return `Day ${Math.round((midnight(time) - midnight(this.start)) / dayMs) + 1}, ${formatDate(new Date(time))}`;
  }

  /** The last thing that happened in the hours before, or else the stage it was in. */
  captionAt(time: number): string {
    const last = this.lines.findLast(({ at, line }) => at <= time && time - at < captionMs && !isOnlyANeed(line));
    if (last !== undefined) {
      return describeEvent(last.line);
    }
    const moment = this.moments[Math.max(0, this.times.findLastIndex((at) => at <= time))]!;
    return `${stages[moment.stage]}.`;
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
   * in its last hour for any other. The seed has none (phase 1b, P8).
   */
  pressings(hasDied: boolean): Moment[] {
    const alive = hasDied ? this.moments.slice(0, -1) : this.moments;
    const now = hasDied ? null : this.moments.at(-1)!.stage;
    const stagesOver = [...new Set(alive.map((moment) => moment.stage))].filter((stage) => stage !== 'seed' && stage !== now);
    return stagesOver.map((stage) => {
      const during = alive.filter((moment) => moment.stage === stage);
      return stage !== 'flowering' ? during.at(-1)! : during.reduce((best, moment) => (openFlowers(moment) > openFlowers(best) ? moment : best));
    });
  }

  /** What changed since a time, in a sentence or two, or nothing if nothing much did. */
  changesSince(time: number): string {
    const grown = Math.round(this.looksAt(this.end).to.heightCm - looks(this.looksAt(time)).heightCm);
    const events = this.lines.filter(({ at, line }) => at >= time && isNotable(line)).slice(-2).map(({ line }) => describeEvent(line));
    return [...(grown >= 1 ? [`${grown} cm taller.`] : []), ...events].join(' ');
  }
}

const looks = ({ from, to, share }: Between): Looks => (share < 0.5 ? from : to);

const midnight = (time: number): number => new Date(time).setHours(0, 0, 0, 0);

const openFlowers = ({ looks: { flowers } }: Moment): number => flowers.opened - Math.max(flowers.spent, flowers.pods);

const isOnlyANeed = ({ kind }: HistoryLine): boolean => kind === 'needs_water' || kind === 'needs_food';

/** Like care, a move and pollen by hand are the gardener's own doing and no news to them. */
const isTheirDoing = ({ kind, detail }: HistoryLine): boolean =>
  kind === 'planted_in' || kind === 'moved' || kind === 'place_changed' || (kind === 'pollinated' && detail.way === 'by_hand');

const isNotable = (line: HistoryLine): boolean => line.care === null && !isOnlyANeed(line) && !isTheirDoing(line);
