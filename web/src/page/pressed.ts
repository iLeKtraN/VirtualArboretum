import { describe } from '../drawing/describe';
import type { Looks } from '../drawing/looks';
import { drawBud, drawPressed } from '../drawing/plant';
import { make } from './html';

/** A plant pressed on an old sheet of paper, with what is written under it. */
export function pressed(looks: Looks, plantId: string, ...caption: (Node | string)[]): HTMLElement {
  return sheet(drawPressed(looks, plantId), describe(looks), ...caption);
}

/** The same for a plant that hasn't flowered (phase 3, F25). */
export const pressedBud = (...caption: (Node | string)[]): HTMLElement => sheet(drawBud(), 'A shut bud.', ...caption);

function sheet({ frame, shapes }: { frame: string; shapes: string }, words: string, ...caption: (Node | string)[]): HTMLElement {
  const picture = document.createElementNS('http://www.w3.org/2000/svg', 'svg');
  picture.setAttribute('viewBox', frame);
  picture.setAttribute('role', 'img');
  picture.setAttribute('aria-label', words);
  picture.innerHTML = shapes; // only shapes made from numbers, never text from outside
  return make('figure', { class: 'pressed' }, picture, make('figcaption', {}, ...caption));
}
