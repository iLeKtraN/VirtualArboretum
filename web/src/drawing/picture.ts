import './picture.css';
import { describe } from './describe';
import { headSlots } from './heads';
import type { Looks } from './looks';
import { drawPlant, height, width } from './plant';
import { drawWeather, showsFrost, type Weather } from './weather';

const changeMs = 1200;
const staysClosedMs = 6000;

/** What a tap that closes leaves needs to know. */
const closingMs = (speed: number): number => 1800 - 1500 * speed;

/** Shows a plant in an `<svg>` and moves from one state to the next (SPEC §6.4). */
export class PlantPicture {
  readonly element: SVGSVGElement;
  private shown: { id: string; looks: Looks; night: number } | null = null;
  private weather: Weather | null = null;
  private frame = 0;
  /** Restore a live flower selection after replacing the SVG. */
  onRedraw?: (settled: boolean) => void;
  private reopening = 0;
  private readonly stillness = matchMedia('(prefers-reduced-motion: reduce)');

  constructor(interactive = false) {
    this.element = document.createElementNS('http://www.w3.org/2000/svg', 'svg');
    this.element.setAttribute('viewBox', `0 0 ${width} ${height}`);
    this.element.setAttribute('role', 'img');
    this.element.classList.add('picture');
    if (!interactive) return;
    this.element.addEventListener('click', (event) => {
      // A leaf can cross a pod as the shoot sways. Include the pod's hit area under that leaf.
      const shell = document.elementsFromPoint(event.clientX, event.clientY)
        .find((part) => this.element.contains(part) && part.matches('.dry-pod > *'))?.parentElement;
      if (shell) {
        event.stopPropagation();
        this.tapPods([shell]);
      }
    });
  }

  /** A local response only. It never sends a care or seed request. */
  tapPods(shells: Iterable<Element> = this.element.querySelectorAll('.dry-pod')): void {
    for (const shell of shells) {
      if (this.stillness.matches) {
        shell.classList.add('highlight');
        window.setTimeout(() => shell.classList.remove('highlight'), 650);
        continue;
      }
      const pop = shell.classList.contains('popping');
      const poses = pop ? ['scale(1)', 'scale(.8,1.1)', 'scale(1.5,.7)', 'scale(.95,1.05)', 'scale(1)']
        : [0, -18, 16, -14, 11, -7, 4, 0].map((angle) => `rotate(${angle}deg)`);
      shell.animate({ transform: poses }, { duration: pop ? 360 : 540, easing: 'ease-out' });
    }
  }

  /** Shows the plant as it is now. A plant already on show changes gently; another one simply takes its place. */
  show(looks: Looks, id: string, weather: Weather | null = null): void {
    cancelAnimationFrame(this.frame);
    this.element.setAttribute('aria-label', describe(looks, weather));

    const before = this.shown;
    const night = looks.isDaylight ? 0 : 1;
    const isSameWeather = drawWeather(this.weather, night) === drawWeather(weather, night);
    this.weather = weather;
    if (before?.id !== id || this.stillness.matches || document.hidden
      || looks.flowers.sites?.flowering !== before.looks.flowers.sites?.flowering
      || looks.flowers.pruned < before.looks.flowers.pruned) {
      this.element.querySelector('.falling')?.remove();
      this.draw(looks, id, night);
      return;
    }
    if (before.night === night && JSON.stringify(before.looks) === JSON.stringify(looks)) {
      if (!isSameWeather) {
        this.draw(looks, id, night);
      }
      return;
    }

    this.dropCutParts(before.looks, looks);
    if (looks.flowers.pruned !== before.looks.flowers.pruned) {
      this.draw(looks, id, night);
      return;
    }
    const start = performance.now();
    const step = (now: number) => {
      const passed = Math.min(1, Math.max(0, (now - start) / changeMs));
      if (passed === 1) {
        this.draw(looks, id, night);
        return;
      }
      const eased = passed * passed * (3 - 2 * passed);
      this.draw(between(before.looks, looks, eased), id, before.night + (night - before.night) * eased, false);
      this.frame = requestAnimationFrame(step);
    };
    this.frame = requestAnimationFrame(step);
  }

  /** Draws one picture of a replay. What it shows is told by `describeAs`, once it stands still. */
  set(looks: Looks, id: string): void {
    cancelAnimationFrame(this.frame);
    this.element.querySelector('.falling')?.remove();
    this.weather = null; // a replay is of the plant alone
    this.draw(looks, id, looks.isDaylight ? 0 : 1);
  }

  describeAs(words: string): void {
    this.element.setAttribute('aria-label', words);
  }

  /** Folds the leaves that can close and opens them again after a while. Does nothing if none can. */
  touch(): void {
    const speed = this.shown?.looks.branch?.part?.closingSpeed ?? this.shown?.looks.plant.closingSpeed ?? null;
    if (speed === null) {
      return;
    }
    clearTimeout(this.reopening);
    this.element.style.setProperty('--closing-time', `${closingMs(speed)}ms`);
    this.element.classList.add('is-touched');
    this.reopening = window.setTimeout(() => this.element.classList.remove('is-touched'), staysClosedMs);
  }

  private draw(looks: Looks, id: string, night: number, settled = true): void {
    this.shown = { id, looks, night };
    this.element.style.setProperty('--moving-since', `${-performance.now() / 1000}s`);
    const falling = this.element.querySelector('.falling');
    this.element.innerHTML = drawPlant(looks, id, night, showsFrost(this.weather)) + drawWeather(this.weather, night); // only shapes made from numbers, never text from outside
    if (falling !== null) {
      this.element.append(falling);
    }
    this.onRedraw?.(settled);
  }

  // Pruned parts are gone from the next drawing, so copies of them do the falling.
  private dropCutParts(before: Looks, after: Looks): void {
    const slots = after.flowers.pruned > before.flowers.pruned ? headSlots(after.flowers) : null;
    const cut = slots
      ? [...this.element.querySelectorAll<SVGGElement>('.head[data-head]')].filter((head) =>
        slots[Number(head.dataset.head)] === null) : [];
    const parts = [
      ...cut,
      ...(before.browning - after.browning >= 0.1 ? this.element.querySelectorAll('.leaf.brown') : []),
      ...(before.branch?.part && after.branch?.part === null ? this.element.querySelectorAll('.branch') : []),
    ];
    const toPicture = this.element.getScreenCTM()?.inverse();
    if (parts.length === 0 || !toPicture) {
      return;
    }
    this.element.querySelector('.falling')?.remove();
    const falling = document.createElementNS('http://www.w3.org/2000/svg', 'g');
    falling.classList.add('falling');
    for (const part of parts) {
      const at = toPicture.multiply((part as SVGGElement).getScreenCTM()!);
      const holder = document.createElementNS('http://www.w3.org/2000/svg', 'g');
      holder.style.setProperty('--drop', `${Math.max(20, 455 - at.f)}px`);
      const copy = part.cloneNode(true) as SVGGElement;
      copy.removeAttribute('data-head');
      copy.setAttribute('transform', `matrix(${at.a} ${at.b} ${at.c} ${at.d} ${at.e} ${at.f})`);
      holder.append(copy);
      falling.append(holder);
    }
    falling.addEventListener('animationend', (event) => {
      if (event.animationName === 'fall') {
        falling.remove();
      }
    });
    this.element.append(falling);
  }
}

/** A replay can show growth between observations, but a discovery or moon change waits for its recorded hour. */
export function replayFrame(from: Looks, to: Looks, share: number): Looks {
  if (share <= 0) return from;
  if (share >= 1) return to;
  const frame = between(from, to, share);
  frame.plant = from.plant;
  frame.branch = from.branch && frame.branch ? { ...frame.branch, part: from.branch.part } : from.branch;
  return frame;
}

/** A cut or a new flowering changes the starting number and all its counts together. */
export function between(from: Looks, to: Looks, share: number): Looks {
  if (share <= 0) return from;
  if (share >= 1) return to;
  // Only growth changes continuously. Never interpolate language versions, genes or stem eligibility.
  const { dna: previous, ...old } = from;
  const { dna, ...next } = to;
  const frame: Looks = interpolate(old, next, share);
  if (dna?.language === 1 && previous?.language === 1) {
    const state = interpolate(previous.state, dna.state, share);
    state.branchesFrom = dna.state.branchesFrom;
    state.floweringStems = dna.state.floweringStems;
    const branch = dna.branch && previous.branch?.path === dna.branch.path
      ? { ...dna.branch, size: previous.branch.size + (dna.branch.size - previous.branch.size) * share }
      : dna.branch;
    frame.dna = { ...dna, state, branch };
  } else if (dna !== undefined) frame.dna = dna;
  if (from.flowers.pruned !== to.flowers.pruned || from.flowers.sites?.flowering !== to.flowers.sites?.flowering) {
    frame.flowers = from.flowers;
  } else if (from.flowers.sites) {
    frame.flowers.sites = from.flowers.sites;
  }
  return frame;
}

function interpolate<T>(from: T, to: T, share: number): T {
  // Head numbers are identifiers, never values partway between two observations.
  if (Array.isArray(to)) {
    return to;
  }
  if (typeof from === 'number' && typeof to === 'number') {
    return (from + (to - from) * share) as T;
  }
  if (from !== null && to !== null && typeof from === 'object' && typeof to === 'object') {
    const old = from as Record<string, unknown>;
    return Object.fromEntries(Object.entries(to).map(([key, value]) => [key, interpolate(old[key], value, share)])) as T;
  }
  return to;
}
