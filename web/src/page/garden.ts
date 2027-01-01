import { drawPlace, placeFrame } from '../drawing/garden';
import { drawWeather, showsRain } from '../drawing/weather';
import { api, newRequestId, RefusedError, SignedOutError, UnreachableError, type Garden, type Plant, type Spot } from './api';
import { go, make, once, setText, type View } from './html';
import { liveLooks } from './liveLooks';
import { More, weatherCredits } from './more';
import { GardenSky } from './sky';
import { gardenCentre, sunTurn, tracksSun } from './sun';
import { describeCall, describeCareForAll, describeWeather, labelOf, notIdentified, spots, stages } from './words';

const refreshMs = 60_000;

/** How many places each spot has (phase 3, F1). */
export const places: Record<Spot, number> = { outdoors: 8, greenhouse: 4 };

/**
 * The whole garden, every plant small in its place (phase 3, F3 and F4). With `moving` it asks where that plant should
 * go (F6). It keeps itself up to date until it is closed.
 */
export class GardenView implements View {
  readonly element: HTMLElement;
  isDark = false;
  private readonly status = make('p', { class: 'status', role: 'status' });
  private readonly waterAll: HTMLButtonElement = make('button', { type: 'button', class: 'main-action', onclick: () => void once(this.waterAll, () => this.careForAll('water')) }, 'Water all');
  private readonly feedAll: HTMLButtonElement = make('button', { type: 'button', class: 'main-action', onclick: () => void once(this.feedAll, () => this.careForAll('feed')) }, 'Feed all');
  private readonly beds: Record<Spot, Bed> = { outdoors: new Bed('outdoors'), greenhouse: new Bed('greenhouse') };
  private readonly more: More | null;
  private isClosed = false;
  /** Requests that may or may not have arrived. Trying again uses the same id. */
  private readonly unanswered = new Map<'water' | 'feed', string>();
  private readonly timer = window.setInterval(() => void this.refresh(), refreshMs);
  private readonly onVisible = () => void this.refresh();

  constructor(garden: Garden, private readonly onSignedOut: () => void, private readonly moving: Plant | null = null) {
    document.addEventListener('visibilitychange', this.onVisible);
    this.more = moving === null ? new More(onSignedOut, (error) => this.fail(error)) : null;
    this.element = make('main', { class: moving === null ? 'garden' : 'garden is-moving' },
      make('h1', {}, moving === null ? 'Garden' : `Where should ${labelOf(moving)} go?`),
      moving === null ? '' : make('p', {}, 'Choose a free place, or another plant to change places with. ', make('a', { href: `#at-${moving.id}` }, 'Leave it where it is')),
      this.status,
      moving === null ? make('div', { class: 'for-all' }, this.waterAll, this.feedAll) : '',
      this.beds.outdoors.element, this.beds.greenhouse.element,
      this.more?.element ?? '');
    this.show(garden);
    void this.more?.countUnread();
  }

  close(): void {
    this.isClosed = true;
    clearInterval(this.timer);
    document.removeEventListener('visibilitychange', this.onVisible);
  }

  private latest?: Garden;

  private show(garden: Garden): void {
    if (this.isClosed) {
      return; // an answer that came too late
    }
    this.latest = garden;
    const { hexagon } = garden.environment;
    const outdoors = (centre: [number, number] | null) =>
      this.beds.outdoors.show(garden, (number, plant) => this.fill('outdoors', number, plant), centre);
    if (hexagon && garden.environment.outdoors) {
      void gardenCentre(hexagon).then((centre) => {
        if (this.latest === garden && !this.isClosed) {
          outdoors(centre);
        }
      });
    } else {
      outdoors(null);
    }
    this.beds.greenhouse.show(garden, (number, plant) => this.fill('greenhouse', number, plant));
    this.isDark = !(garden.environment.outdoors ?? garden.environment.greenhouse).isDaylight;
    document.documentElement.toggleAttribute('data-night', this.isDark);
    this.waterAll.hidden = this.feedAll.hidden = garden.plants.every(({ condition }) => condition === 'dead');
  }

  // What a tap on a place does, and what it says.
  private fill(spot: Spot, number: number, plant: Plant | null): Place {
    if (this.moving === null) {
      return plant === null
        ? { href: `#new-${spot}-${number}`, name: 'Plant here', call: '', isFree: true }
        : { href: `#at-${plant.id}`, name: labelOf(plant), call: describeCall(plant), about: plant.condition === 'dead' ? '' : stages[plant.stage], isCalm: describeCall(plant) === notIdentified || plant.winter?.isAsleep === true };
    }
    const { moving } = this;
    if (plant === null) {
      return { onTap: () => this.move(moving, spot, number), name: 'Move here', call: '', isFree: true };
    }
    return plant.id === moving.id ? { name: labelOf(plant), call: 'It is here' }
      : plant.condition === 'dead' ? { name: labelOf(plant), call: 'Not cleared yet' }
      : { onTap: () => this.move(moving, spot, number), name: labelOf(plant), call: 'Swap' };
  }

  private async move(plant: Plant, spot: Spot, number: number): Promise<void> {
    try {
      const { condition } = await api.move(plant.id, spot, number);
      go('#garden', condition === 'dead' ? `${labelOf(plant)} had already died, so it stays where it was.` : `${labelOf(plant)} has moved.`);
    } catch (error) {
      this.fail(error);
    }
  }

  private async careForAll(action: 'water' | 'feed'): Promise<void> {
    const requestId = this.unanswered.get(action) ?? newRequestId();
    this.unanswered.set(action, requestId);
    try {
      const plants = await api.careForAll(action, requestId);
      this.unanswered.delete(action);
      this.show(await api.getGarden());
      this.say(describeCareForAll(action, plants));
    } catch (error) {
      this.fail(error);
    }
  }

  private async refresh(): Promise<void> {
    if (document.hidden) {
      return;
    }
    try {
      this.show(await api.getGarden());
      if (this.status.hasAttribute('data-is-problem')) {
        this.say('');
      }
      await this.more?.countUnread();
    } catch (error) {
      this.fail(error);
    }
  }

  private fail(error: unknown): void {
    if (this.isClosed) {
      return;
    }
    if (error instanceof SignedOutError) {
      this.onSignedOut();
    } else if (error instanceof RefusedError) {
      this.say(error.message, true);
    } else {
      this.say("Can't reach the arboretum. Trying again every minute.", true);
      if (!(error instanceof UnreachableError)) {
        console.error(error);
      }
    }
  }

  private say(text: string, isProblem = false): void {
    setText(this.status, text);
    this.status.toggleAttribute('data-is-problem', isProblem);
  }
}

interface Place {
  /** Where a tap leads, or what it does. With neither it is only shown. */
  href?: string;
  onTap?: () => Promise<void>;
  name: string;
  /** What the plant asks for. */
  call: string;
  /** Only spoken. */
  about?: string;
  isFree?: boolean;
  /** Whether the call isn't about a need. */
  isCalm?: boolean;
}

/** The picture of one spot: rows of four places, in its own weather and time of day. */
class Bed {
  readonly element: HTMLElement;
  private readonly weather = make('p', { class: 'weather' });
  private readonly picture = make('div', { class: 'bed' });
  private readonly credits = make('div');
  private shown = '';
  private readonly drawings = new Map<number, { key: string; image: SVGSVGElement }>();

  private sky?: GardenSky;

  constructor(private readonly spot: Spot) {
    this.element = make('section', { class: spot, 'aria-label': spots[spot] },
      make('header', {}, make('h2', {}, spot === 'outdoors' ? 'Outdoors' : 'Greenhouse'), this.weather), this.picture, this.credits);
  }

  show({ plants, environment }: Garden, fill: (number: number, plant: Plant | null) => Place, centre: [number, number] | null = null): void {
    const outside = this.spot === 'outdoors' ? environment.outdoors : null;
    if (outside && !this.sky) {
      this.sky = new GardenSky();
      this.weather.after(this.sky.clock);
      this.picture.before(this.sky.element);
    }
    this.sky?.show(environment, centre, this.picture);
    const turn = centre ? sunTurn(environment.worldTime, centre[1]) : undefined;
    const here = plants.filter(({ spot }) => spot === this.spot).map((plant) => {
      const looks = liveLooks(plant);
      if (tracksSun(plant)) looks.sunTurn = turn;
      return { ...plant, looks };
    });
    const weather = outside?.weather ?? null;
    setText(this.weather, weather === null ? '' : describeWeather(weather));
    this.credits.replaceChildren(weather === null ? '' : weatherCredits(weather.isReal));
    if (this.spot === 'outdoors' && !outside) {
      this.shown = '';
      this.drawings.clear();
      this.picture.removeAttribute('data-night');
      this.picture.className = '';
      this.picture.replaceChildren(make('p', {}, 'With the real sun and weather of your place. ', make('a', { href: '#place' }, 'Set your place'), ' to plant outdoors.'));
      return;
    }

    // Drawing twelve plants takes a phone a moment, so only when something can be seen of it.
    const isNight = !(outside ?? environment.greenhouse).isDaylight;
    const now = JSON.stringify([weather, isNight, here.map((plant) => [plant.id, plant.number, plant.name, plant.looks, describeCall(plant)])]);
    if (now === this.shown) {
      return;
    }
    this.shown = now;
    const held = this.picture.contains(document.activeElement) ? (document.activeElement as HTMLElement).dataset.number : undefined;
    this.picture.toggleAttribute('data-night', isNight);
    const tiles = Array.from({ length: places[this.spot] }, (_, index) => {
      const plant = here.find(({ number }) => number === index + 1) ?? null;
      return this.tile(index + 1, plant, fill(index + 1, plant), isNight ? 1 : 0, weather);
    });
    this.picture.className = 'bed';
    this.picture.replaceChildren(...tiles);
    if (weather !== null && showsRain(weather)) {
      const rain = svg('0 60 360 390', drawWeather(weather, isNight ? 1 : 0));
      rain.setAttribute('preserveAspectRatio', 'xMidYMid slice');
      rain.classList.add('picture', 'rain-over-all');
      this.picture.append(rain);
    }
    if (held !== undefined) {
      this.picture.querySelector<HTMLElement>(`[data-number="${held}"]`)?.focus({ preventScroll: true });
    }
  }

  private tile(number: number, plant: Plant | null, { href, onTap, name, call, about, isFree, isCalm }: Place, night: number, weather: Plant['weather']): HTMLElement {
    // Rebuild labels and actions from the current observation, but keep
    // unchanged SVGs when another plant in the bed changes.
    const key = JSON.stringify([plant?.id, plant?.looks, weather, night]);
    const previous = this.drawings.get(number);
    const image = previous?.key === key ? previous.image : svg(placeFrame, drawPlace(this.spot, plant, weather, night));
    this.drawings.set(number, { key, image });
    const inside = [
      image,
      make('span', { class: 'name' }, name), ' ',
      make('span', { class: isCalm ? 'call is-calm' : 'call' }, call), ' ',
      make('span', { class: 'only-spoken' }, `${about === undefined || about === '' ? '' : `${about}, `}place ${number}`),
    ];
    const attributes = { class: isFree ? 'place is-free' : 'place', 'data-number': number };
    if (href !== undefined) {
      return make('a', { ...attributes, href }, ...inside);
    }
    if (onTap === undefined) {
      return make('div', attributes, ...inside);
    }
    const button: HTMLButtonElement = make('button', { ...attributes, type: 'button', onclick: () => void once(button, onTap) }, ...inside);
    return button;
  }
}

function svg(viewBox: string, shapes: string): SVGSVGElement {
  const element = document.createElementNS('http://www.w3.org/2000/svg', 'svg');
  element.setAttribute('viewBox', viewBox);
  element.setAttribute('aria-hidden', 'true');
  element.innerHTML = shapes; // only shapes made from numbers, never text from outside
  return element;
}
