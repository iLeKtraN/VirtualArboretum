import { describe } from '../drawing/describe';
import type { Looks } from '../drawing/looks';
import { drawPressed } from '../drawing/plant';
import { make } from './html';

/** A plant pressed on an old sheet of paper, with what is written under it. */
export function pressed(looks: Looks, plantId: string, ...caption: (Node | string)[]): HTMLElement {
  const { frame, shapes } = drawPressed(looks, plantId);
  const picture = document.createElementNS('http://www.w3.org/2000/svg', 'svg');
  picture.setAttribute('viewBox', frame);
  picture.setAttribute('role', 'img');
  picture.setAttribute('aria-label', describe(looks));
  picture.innerHTML = shapes; // only shapes made from numbers, never text from outside
  return make('figure', { class: 'pressed' }, picture, make('figcaption', {}, ...caption));
}
