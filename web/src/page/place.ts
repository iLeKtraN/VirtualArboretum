import { cellToBoundary, cellToLatLng, latLngToCell } from 'h3-js';
import { api, RefusedError, SignedOutError, type Place } from './api';
import { make, moveTo, once, type View } from './html';
import { back } from './past';
import { describeClimate, describeSeason } from './words';
import { borders, land } from './world';

/** The size of every hexagon: about 45 km across (phase 2, R2). As in the API. */
const hexagonSize = 4;

/** How many times larger than the whole world. The last is close enough to choose on. */
const zooms = [1, 4, 12, 36];

/**
 * Setting the place where plants grow outdoors (phase 2, section 1). Where the device is, or what is tapped, stays in this
 * file: only the number of the hexagon leaves it.
 */
export function placeView(current: Place | null, onSignedOut: () => void): View {
  const status = make('p', { class: 'problem', role: 'status' });
  const usual = make('div', { class: 'usual' });
  const map = new WorldMap(() => {
    use.hidden = !map.isClose;
    say('');
  });
  const find = make('button', { type: 'button', class: 'main-action', onclick: () => void once(find, locate) }, 'Find where I am');
  const use = make('button', { type: 'button', class: 'main-action', hidden: true, onclick: () => void once(use, () => save(map.hexagon)) }, 'Use the marked place');

  if (current !== null) {
    map.goTo(current.hexagon);
  }
  show(current);
  return {
    element: make('main', { class: 'reading-page' }, back(), make('h1', {}, 'Your place'),
      make('p', {}, 'Plants outdoors live with the sun and the weather of your place. Your device works out which hexagon of the map you are in, about 45 km across, and sends only its number, never where you are.'),
      usual, status, find,
      make('h2', {}, 'Or choose it on the map'),
      map.element, use,
      make('p', { class: 'credits' }, 'Climate from ', make('a', { href: 'https://power.larc.nasa.gov/' }, 'NASA POWER'), ' (CC BY 4.0). Map made with Natural Earth.')),
  };

  async function locate(): Promise<void> {
    say('Looking where you are.', false);
    try {
      const { coords } = await new Promise<GeolocationPosition>((resolve, reject) => {
        // A hexagon is large, so a rough answer will do, and it saves the battery.
        navigator.geolocation.getCurrentPosition(resolve, reject, { enableHighAccuracy: false, timeout: 20_000, maximumAge: 3_600_000 });
      });
      const hexagon = latLngToCell(coords.latitude, coords.longitude, hexagonSize);
      map.goTo(hexagon);
      await save(hexagon);
    } catch {
      say("Your device didn't say where it is. Choose your place on the map instead.");
    }
  }

  async function save(hexagon: string): Promise<void> {
    say('Looking up the climate there. The first time this can take a minute.', false);
    try {
      const place = await api.setPlace(hexagon);
      show(place);
      say('');
      moveTo(usual);
      usual.scrollIntoView({ block: 'center' });
    } catch (error) {
      if (error instanceof SignedOutError) {
        onSignedOut();
      } else {
        say(error instanceof RefusedError ? error.message : "Can't reach the arboretum, so your place wasn't saved. Try again.");
      }
    }
  }

  function show(place: Place | null): void {
    usual.replaceChildren(...(place === null
      ? [make('p', {}, 'You have no place yet. The greenhouse works without one.')]
      : [make('p', {}, 'Your place is set. What is usual there:'), make('p', {}, describeClimate(place)), make('p', {}, describeSeason(place, new Date()))]));
  }

  function say(words: string, isProblem = true): void {
    status.textContent = words;
    status.classList.toggle('problem', isProblem);
  }
}

/** A map to tap or to move with the arrow keys. The hexagon in its middle is the one it stands on. */
class WorldMap {
  readonly element: HTMLElement;
  private readonly svg: SVGSVGElement;
  private readonly mark = shape('path', { class: 'mark' });
  private readonly words = make('p', { id: 'map-words', role: 'status' });
  private readonly closer = make('button', { type: 'button', onclick: () => this.zoomBy(1) }, 'Closer');
  private readonly further = make('button', { type: 'button', onclick: () => this.zoomBy(-1) }, 'Further away');
  private latitude = 20;
  private longitude = 0;
  private zoom = 0;

  constructor(private readonly onChange: () => void) {
    this.svg = shape('svg', { 'aria-hidden': 'true', preserveAspectRatio: 'xMidYMid slice' },
      // The world three times, so that the date line is nowhere special.
      ...[-360, 0, 360].map((shift) => shape('g', { transform: `translate(${shift}) scale(0.02)` },
        shape('path', { class: 'land', d: land }), shape('path', { class: 'borders', d: borders }))),
      this.mark);
    const frame = make('div', { class: 'map', role: 'application', tabindex: 0, 'aria-label': 'Map of the world', 'aria-describedby': 'map-help map-words',
      onclick: (event) => this.tap(event as MouseEvent), onkeydown: (event) => this.press(event as KeyboardEvent) }, this.svg);
    this.element = make('div', { class: 'choose-place' },
      make('p', { id: 'map-help' }, 'Tap near your place to come closer, until the marked hexagon is on it. With a keyboard, use the arrows, plus and minus.'),
      frame, make('div', { class: 'choices' }, this.closer, this.further), this.words);
    this.draw();
  }

  get isClose(): boolean {
    return this.zoom === zooms.length - 1;
  }

  get hexagon(): string {
    return latLngToCell(this.latitude, this.longitude, hexagonSize);
  }

  goTo(hexagon: string): void {
    const [latitude, longitude] = cellToLatLng(hexagon);
    this.zoom = zooms.length - 1;
    this.move(latitude, longitude);
  }

  private tap(event: MouseEvent): void {
    const matrix = this.svg.getScreenCTM();
    if (matrix === null) {
      return;
    }
    const { x, y } = new DOMPoint(event.clientX, event.clientY).matrixTransform(matrix.inverse());
    this.zoom = Math.min(this.zoom + 1, zooms.length - 1);
    this.move(-y, x);
  }

  private press(event: KeyboardEvent): void {
    const step = 20 / zooms[this.zoom]!;
    const moves: Record<string, () => void> = {
      ArrowUp: () => this.move(this.latitude + step, this.longitude),
      ArrowDown: () => this.move(this.latitude - step, this.longitude),
      ArrowLeft: () => this.move(this.latitude, this.longitude - step),
      ArrowRight: () => this.move(this.latitude, this.longitude + step),
      '+': () => this.zoomBy(1),
      '=': () => this.zoomBy(1),
      '-': () => this.zoomBy(-1),
    };
    const move = event.ctrlKey || event.metaKey || event.altKey ? undefined : moves[event.key];
    if (move !== undefined) {
      event.preventDefault();
      move();
    }
  }

  private zoomBy(change: number): void {
    this.zoom = Math.min(Math.max(this.zoom + change, 0), zooms.length - 1);
    this.move(this.latitude, this.longitude);
  }

  private move(latitude: number, longitude: number): void {
    this.latitude = Math.min(Math.max(latitude, -85), 85);
    this.longitude = ((longitude + 540) % 360) - 180;
    this.draw();
    this.onChange();
  }

  private draw(): void {
    const width = 360 / zooms[this.zoom]!;
    const height = width / 1.6;
    // The whole world doesn't fit from pole to pole, so the view stops at its edge.
    const middle = Math.min(Math.max(-this.latitude, -90 + (height / 2)), 90 - (height / 2));
    this.svg.setAttribute('viewBox', `${this.longitude - (width / 2)} ${height > 180 ? -height / 2 : middle - (height / 2)} ${width} ${height}`);

    const corners = cellToBoundary(this.hexagon).map(([latitude, longitude]) => {
      const near = longitude - this.longitude > 180 ? longitude - 360 : longitude - this.longitude < -180 ? longitude + 360 : longitude;
      return `${near.toFixed(3)} ${(-latitude).toFixed(3)}`;
    });
    this.mark.setAttribute('d', this.isClose
      ? `M${corners.join('L')}z`
      : `M${this.longitude - (width / 40)} ${-this.latitude}h${width / 20}M${this.longitude} ${-this.latitude - (width / 40)}v${width / 20}`);
    this.closer.hidden = this.isClose;
    this.further.hidden = this.zoom === 0;
    this.words.textContent = `The mark is at ${Math.abs(Math.round(this.latitude))}° ${this.latitude < 0 ? 'south' : 'north'}, ${Math.abs(Math.round(this.longitude))}° ${this.longitude < 0 ? 'west' : 'east'}.`;
  }
}

function shape<K extends keyof SVGElementTagNameMap>(tag: K, attributes: Record<string, string>, ...children: Node[]): SVGElementTagNameMap[K] {
  const element = document.createElementNS('http://www.w3.org/2000/svg', tag);
  for (const [name, value] of Object.entries(attributes)) {
    element.setAttribute(name, value);
  }
  element.append(...children);
  return element;
}
