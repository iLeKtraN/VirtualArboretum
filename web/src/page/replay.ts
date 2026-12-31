import { describe } from '../drawing/describe';
import { PlantPicture, replayFrame } from '../drawing/picture';
import { api, type HistoryLine, type Journal, type ReplayedLife } from './api';
import { replayMoments } from './liveLooks';
import { make } from './html';
import { Timeline } from './timeline';

const wholeLifeMs = 30_000;
const hourMs = 3_600_000;
const stillness = matchMedia('(prefers-reduced-motion: reduce)');

/** How long a stretch takes to play: a whole life in 30 seconds, a visit's absence in 5 to 10 (phase 1b, P1). A winter's sleep counts little. */
export function playingMs(timeline: Timeline, from: number): number {
  if (from <= timeline.start) {
    return wholeLifeMs;
  }
  return Math.min(10_000, Math.max(5000, (timeline.playedAt(timeline.end) - timeline.playedAt(from)) / 24 * 1500));
}

/** Plays a life back, with a button to pause and a slider to any hour in it (phase 1b, section 1). */
export class Replay {
  readonly element: HTMLElement;
  readonly button = make('button', { type: 'button', class: 'main-action', onclick: () => this.press() });
  private readonly picture = new PlantPicture();
  private readonly date = make('strong');
  private readonly caption = make('span');
  private readonly slider: HTMLInputElement;
  private time: number;
  /** In awake hours for each millisecond, as `Timeline` counts them. */
  private speed: number;
  private frame = 0;
  private isPlaying = false;

  constructor(private readonly plantId: string, private readonly timeline: Timeline, isExact: boolean, private readonly from = timeline.start, extra: Node[] = []) {
    this.time = from;
    this.speed = (timeline.playedAt(timeline.end) - timeline.playedAt(from)) / playingMs(timeline, from);
    this.slider = make('input', {
      type: 'range', min: 0, max: Math.round((timeline.end - timeline.start) / hourMs), step: 1, 'aria-label': 'Moment in its life', oninput: () => this.slide(),
    });
    this.element = make('section', { class: 'replay', 'aria-label': 'Growth replay' },
      make('div', { class: 'screen' }, this.picture.element),
      make('p', { class: 'caption' }, this.date, this.caption),
      this.slider,
      make('div', { class: 'controls' }, this.button, ...extra),
      isExact ? '' : make('p', {}, 'The rules of growth have changed since, so this may differ from what you saw.'));
    this.show(from);
    this.rest();
  }

  /** Starts moving, or stands still at the first step if the device asks for no motion. */
  start(): void {
    if (stillness.matches) {
      this.rest();
      return;
    }
    this.isPlaying = true;
    this.button.textContent = 'Pause';
    let before = performance.now();
    const step = (now: number) => {
      if (!this.isPlaying || !this.element.isConnected) {
        return;
      }
      this.show(this.timeline.timeAt(this.timeline.playedAt(this.time) + Math.max(0, now - before) * this.speed));
      before = now;
      if (this.time >= this.timeline.end) {
        this.rest();
      } else {
        this.frame = requestAnimationFrame(step);
      }
    };
    this.frame = requestAnimationFrame(step);
  }

  private press(): void {
    if (this.isPlaying) {
      this.rest();
      return;
    }
    const isOver = this.time >= this.timeline.end;
    if (stillness.matches) {
      this.show(isOver ? this.from : this.timeline.nextStop(this.time));
      this.rest();
      return;
    }
    if (isOver) {
      this.show(this.from);
    }
    this.start();
  }

  private slide(): void {
    this.rest();
    this.speed = this.timeline.playedAt(this.timeline.end) / wholeLifeMs;
    this.show(this.timeline.start + Number(this.slider.value) * hourMs);
    this.rest();
  }

  private rest(): void {
    this.isPlaying = false;
    cancelAnimationFrame(this.frame);
    const isOver = this.time >= this.timeline.end;
    this.button.textContent = isOver ? 'Play again' : stillness.matches ? 'Next' : 'Play';
    this.picture.describeAs(describe(this.currentLooks()));
  }

  private currentLooks() {
    const { from, to, share } = this.timeline.looksAt(this.time);
    return replayFrame(from, to, share);
  }

  private show(time: number): void {
    this.time = Math.min(this.timeline.end, Math.max(this.timeline.start, time));
    this.picture.set(this.currentLooks(), this.plantId);
    this.date.textContent = this.timeline.dateAt(this.time);
    this.caption.textContent = this.timeline.captionAt(this.time);
    this.slider.value = String(Math.round((this.time - this.timeline.start) / hourMs));
    this.slider.setAttribute('aria-valuetext', `${this.date.textContent}. ${this.caption.textContent}`);
  }
}

export interface Life {
  timeline: Timeline;
  isExact: boolean;
}

/** Null while the plant has nothing to show yet. */
export const lifeOf = (life: ReplayedLife, history: readonly HistoryLine[]): Life | null =>
  life.moments.length < 2 ? null : { timeline: new Timeline(replayMoments(life), history), isExact: life.isExact };

export async function loadLife(plantId: string): Promise<(Life & { journal: Journal }) | null> {
  const [replay, journal] = await Promise.all([api.getReplay(plantId), api.getJournal(plantId)]);
  const life = lifeOf(replay, journal.history);
  return life && { ...life, journal };
}

/** A button that turns into the replay of a whole life. */
export function replayOffer(plantId: string, { timeline, isExact }: Life): HTMLElement {
  const place = make('div', { class: 'replay-place' }, make('button', { type: 'button', class: 'main-action', onclick: () => {
    const replay = new Replay(plantId, timeline, isExact);
    place.replaceChildren(replay.element);
    replay.button.focus();
    replay.start();
  } }, 'Play its life'));
  return place;
}
