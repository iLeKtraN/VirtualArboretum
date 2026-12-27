import { drawPlace, placeFrame } from '../drawing/garden';
import { drawPlantAlone } from '../drawing/plant';
import { drawWeather, showsFrost, showsRain } from '../drawing/weather';
import { api, newRequestId, RefusedError, SignedOutError, UnreachableError, type Garden, type Plant, type Spot } from './api';
import { go, make, once, setText, type View } from './html';
import { icon } from './icons';
import { More, weatherCredits } from './more';
import { describeCall, describeCareForAll, describeWeather, labelOf, notIdentified, pressedStages, spots, stages } from './words';

const refreshMs = 60_000;
let collection = false;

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
  suspended = false;
  /** Requests that may or may not have arrived. Trying again uses the same id. */
  private readonly unanswered = new Map<'water' | 'feed', string>();
  private readonly timer = window.setInterval(() => void this.refresh(), refreshMs);
  private readonly onVisible = () => void this.refresh();

  constructor(garden: Garden, private readonly onSignedOut: () => void, private readonly moving: Plant | null = null) {
    document.addEventListener('visibilitychange', this.onVisible);
    this.more = moving === null ? new More(onSignedOut, (error) => this.fail(error)) : null;
    this.element = make('main', { class: moving === null ? 'garden' : 'garden is-moving' },
      make('header', { class: 'garden-head' }, make('h1', {}, moving === null ? 'Garden' : `Where should ${labelOf(moving)} go?`),
        moving === null ? this.switcher() : '', this.more?.menu() ?? ''),
      moving === null ? '' : make('p', {}, 'Choose a free place, or another plant to change places with. ', make('a', { href: `#at-${moving.id}` }, 'Leave it where it is')),
      this.status,
      ...this.scenes(),
      moving === null ? make('div', { class: 'for-all' }, this.waterAll, this.feedAll) : '');
    this.waterAll.prepend(icon('water'));
    this.feedAll.prepend(icon('feed'));
    this.element.classList.toggle('natural', moving === null && !collection);
    this.show(garden);
    void this.more?.countUnread();
  }

  /** Native scrolling handles touch gestures, keyboard focus and cancelled taps.
   * Only the two scenes scroll. Both care buttons still act on the entire garden. */
  private scenes(): HTMLElement[] {
    const { outdoors, greenhouse } = this.beds;
    if (this.moving) {
      return [outdoors.element, greenhouse.element];
    }

    const track = make('div', { class: 'scenes' }, outdoors.element, greenhouse.element);
    const picker = make('div', { class: 'scene-picker', role: 'group', 'aria-label': 'Garden area' });
    const choices = (['outdoors', 'greenhouse'] as const).map((spot, index) => {
      const panel = this.beds[spot].element;
      panel.id = `scene-${spot}`;
      const button = make('button', {
        type: 'button', 'aria-controls': panel.id, 'aria-pressed': String(index === 0),
        onclick: () => track.scrollTo({ left: index * track.clientWidth }),
      }, icon(index === 0 ? 'sun' : 'house'), index === 0 ? 'Outdoors' : 'Greenhouse');
      picker.append(button);
      return button;
    });
    let selected = 0;
    track.addEventListener('scroll', () => {
      const active = track.scrollLeft > track.clientWidth / 2 ? 1 : 0;
      if (selected === active) {
        return;
      }
      selected = active;
      choices.forEach((button, index) => button.setAttribute('aria-pressed', String(index === active)));
    });
    return [picker, outdoors.report, track];
  }

  private switcher(): HTMLElement {
    const group = make('div', { class: 'modes', role: 'group', 'aria-label': 'Garden view' });
    for (const label of ['Natural', 'Collection']) {
      const list = label === 'Collection';
      const button = make('button', { type: 'button', 'aria-pressed': String(list === collection), onclick: () => {
        collection = list;
        this.element.classList.toggle('natural', !collection);
        for (const item of group.children) item.setAttribute('aria-pressed', String(item === button));
      } }, label);
      group.append(button);
    }
    return group;
  }

  resume(): void {
    this.suspended = false;
    void this.refresh();
    void this.more?.countUnread();
  }

  close(): void {
    this.isClosed = true;
    clearInterval(this.timer);
    document.removeEventListener('visibilitychange', this.onVisible);
  }

  private show(garden: Garden): void {
    if (this.isClosed || this.suspended) {
      return; // an answer that came too late
    }
    const outside = garden.plants.find(p => p.spot === 'outdoors' && p.weather)?.weather;
    const rain = outside && showsRain(outside) ? outside.rainMillimetres : 0;
    this.element.dataset.sky = showsFrost(outside ?? null) ? 'frost' : rain >= 7.6 ? 'storm' : rain ? 'rain' : 'dry';
    for (const spot of ['outdoors', 'greenhouse'] as const) {
      this.beds[spot].show(garden, (number, plant) => this.fill(spot, number, plant));
    }
    this.isDark = (garden.plants.find(({ spot }) => spot === 'outdoors') ?? garden.plants[0])?.looks.isDaylight === false;
    document.documentElement.toggleAttribute('data-night', this.isDark);
    this.waterAll.hidden = this.feedAll.hidden = garden.plants.every(({ condition }) => condition === 'dead');
  }

  // What a tap on a place does, and what it says.
  private fill(spot: Spot, number: number, plant: Plant | null): Place {
    if (this.moving === null) {
      return plant === null
        ? { href: `#new-${spot}-${number}`, name: 'Plant here', call: '', isFree: true }
        : { href: `#at-${plant.id}`, name: labelOf(plant), call: describeCall(plant), about: plant.condition === 'dead' ? '' : stages[plant.stage], isOffer: describeCall(plant) === notIdentified };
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
    if (document.hidden || this.isClosed || this.suspended) {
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
  /** Whether the call is good news, not a need. */
  isOffer?: boolean;
}

/** The picture of one spot: rows of four places, in its own weather and time of day. */
class Bed {
  readonly element: HTMLElement;
  private readonly weather = make('span');
  readonly report = make('button', { class: 'weather', type: 'button', popovertarget: 'weather-source', hidden: true },
    icon('weather'), this.weather, icon('info'));
  private readonly picture = make('div', { class: 'bed' });
  private readonly credits = make('div', { id: 'weather-source', popover: 'auto' });
  private shown = '';

  constructor(private readonly spot: Spot) {
    this.element = make('section', { class: spot, 'aria-label': spots[spot] },
      make('header', {}, make('h2', {}, spot === 'outdoors' ? 'Outdoors' : 'Greenhouse'),
        ...(spot === 'outdoors' ? [this.report, this.credits] : [])), this.picture);
  }

  show({ plants, hasPlace }: Garden, fill: (number: number, plant: Plant | null) => Place): void {
    const here = plants.filter(({ spot }) => spot === this.spot);
    const weather = here.find((plant) => plant.weather !== null)?.weather ?? null;
    setText(this.weather, weather === null ? '' : describeWeather(weather));
    this.report.setAttribute('aria-label', `Outdoors, ${this.weather.textContent}. Weather source`);
    this.report.hidden = weather === null;
    this.credits.replaceChildren(weather === null ? '' : weatherCredits(weather.isReal));
    if (this.spot === 'outdoors' && !hasPlace) {
      this.shown = '';
      this.picture.className = 'unplaced';
      this.picture.replaceChildren(make('p', {}, 'With the real sun and weather of your place. ', make('a', { href: '#place' }, 'Set your place'), ' to plant outdoors.'));
      return;
    }

    // Drawing twelve plants takes a phone a moment, so only when something can be seen of it.
    const now = JSON.stringify([weather, here.map((plant) => [plant.id, plant.number, plant.name, plant.looks, describeCall(plant)])]);
    if (now === this.shown) {
      return;
    }
    this.shown = now;
    const held = this.picture.contains(document.activeElement) ? (document.activeElement as HTMLElement).dataset.number : undefined;
    const isNight = here[0]?.looks.isDaylight === false;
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

  private tile(number: number, plant: Plant | null, { href, onTap, name, call, about, isFree, isOffer }: Place, night: number, weather: Plant['weather']): HTMLElement {
    // Share one drawing between modes. Only the rectangular strip of soil is optional.
    const ground = drawPlace(this.spot, null, null, night);
    const shapes = this.spot === 'outdoors' ? `<g class="soil">${ground}</g>` : ground;
    const specimen = plant ? drawPlantAlone(plant.looks, plant.id, night, showsFrost(weather)) : '';
    const frost = showsFrost(weather) ? drawWeather(weather, night) : '';
    const drawing = svg(placeFrame, shapes + specimen + frost);
    drawing.setAttribute('preserveAspectRatio', 'xMidYMax meet');
    const inside = [
      drawing,
      make('span', { class: 'name' }, name), ' ',
      plant?.stage === 'seed' && !call ? make('span', { class: 'seed-marker', 'aria-hidden': 'true' }, pressedStages.seed) : '',
      make('span', { class: isOffer ? 'call is-offer' : 'call' }, call), ' ',
      make('span', { class: 'only-spoken' }, `${about === undefined || about === '' ? '' : `${about}, `}place ${number}`),
    ];
    const attributes = { class: isFree ? 'place is-free' : 'place', 'data-number': number, 'data-dead': plant?.condition === 'dead' };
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
