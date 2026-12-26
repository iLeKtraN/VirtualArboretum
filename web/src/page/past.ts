import type { PastPlant } from './api';
import { make, type View } from './html';
import { kindOf } from './kind';
import { describePast, labelOf } from './words';

export const back = (href = '#', where = 'arboretum'): HTMLElement => make('nav', { 'aria-label': 'Back' }, make('a', { href }, `Back to the ${where}`));

export function pastPlantsView(plants: readonly PastPlant[]): View {
  return {
    element: make('main', { class: 'reading-page' }, back(), make('h1', {}, 'Past plants'),
      plants.length === 0
        ? make('p', {}, 'None yet. A plant that has died or was taken out is kept here with its journal, once its place is cleared.')
        : make('ul', { class: 'past' }, ...plants.map((plant) =>
          make('li', {}, make('a', { href: `#plant-${plant.id}` }, labelOf(plant)), make('p', { class: 'kind' }, ...kindOf(plant)), make('p', {}, describePast(plant)))))),
  };
}
