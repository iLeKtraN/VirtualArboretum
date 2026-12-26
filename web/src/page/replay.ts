import { describe } from '../drawing/describe';
import { between, PlantPicture } from '../drawing/picture';
import { api, SignedOutError } from './api';
import { make, once } from './html';
import { Timeline } from './timeline';

const wholeLifeMs = 30_000;
const hourMs = 3_600_000;
const stillness = matchMedia('(prefers-reduced-motion: reduce)');

/** How long a stretch takes to play: a whole life in 30 seconds, a visit's absence in 5 to 10 (phase 1b, P1). */
export function playingMs(timeline: Timeline, from: number): number {
  if (from <= timeline.start) {
    return wholeLifeMs;
  }
  return Math.min(10_000, Math.max(5000, (timeline.end - from) / (24 * hourMs) * 1500));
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
  private speed: number;
  private frame = 0;
  private isPlaying = false;

  constructor(private readonly plantId: string, private readonly timeline: Timeline, isExact: boolean, private readonly from = timeline.start, extra: Node[] = []) {
    this.time = from;
    this.speed = (timeline.end - from) / playingMs(timeline, from);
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
      this.show(this.time + Math.max(0, now - before) * this.speed);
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
    this.speed = (this.timeline.end - this.timeline.start) / wholeLifeMs;
    this.show(this.timeline.start + Number(this.slider.value) * hourMs);
    this.rest();
  }

  private rest(): void {
    this.isPlaying = false;
    cancelAnimationFrame(this.frame);
    const isOver = this.time >= this.timeline.end;
    this.button.textContent = isOver ? 'Play again' : stillness.matches ? 'Next' : 'Play';
    this.picture.describeAs(describe(this.timeline.looksAt(this.time).to));
  }

  private show(time: number): void {
    this.time = Math.min(this.timeline.end, Math.max(this.timeline.start, time));
    const { from, to, share } = this.timeline.looksAt(this.time);
    this.picture.set(between(from, to, share), this.plantId);
    this.date.textContent = this.timeline.dateAt(this.time);
    this.caption.textContent = this.timeline.captionAt(this.time);
    this.slider.value = String(Math.round((this.time - this.timeline.start) / hourMs));
    this.slider.setAttribute('aria-valuetext', `${this.date.textContent}. ${this.caption.textContent}`);
  }
}

/** Gets what a replay needs, or null while the plant has nothing to show yet. */
export async function loadLife(plantId: string): Promise<{ timeline: Timeline; isExact: boolean } | null> {
  const [{ moments, isExact }, { history }] = await Promise.all([api.getReplay(plantId), api.getHistory(plantId)]);
  return moments.length < 2 ? null : { timeline: new Timeline(moments, history), isExact };
}

/** A button that turns into the replay of a whole life. */
export function replayOffer(plantId: string, onSignedOut: () => void): HTMLElement {
  const status = make('p', { class: 'problem', role: 'status' });
  const button = make('button', { type: 'button', class: 'main-action', onclick: () => void once(button, play) }, 'Play its life');
  const place = make('div', { class: 'replay-place' }, button, status);
  return place;

  async function play(): Promise<void> {
    status.textContent = '';
    try {
      const life = await loadLife(plantId);
      if (life === null) {
        status.textContent = "It has only just been planted, so there's nothing to play yet.";
        return;
      }
      const replay = new Replay(plantId, life.timeline, life.isExact);
      place.replaceChildren(replay.element);
      replay.button.focus();
      replay.start();
    } catch (error) {
      if (error instanceof SignedOutError) {
        onSignedOut();
      } else {
        status.textContent = "The replay didn't load. Try again in a moment.";
      }
    }
  }
}
