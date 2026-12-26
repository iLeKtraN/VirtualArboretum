import type { PastPlant } from './api';
import { make, type View } from './html';
import { kindOf } from './kind';
import { describePast } from './words';

export const back = (): HTMLElement => make('nav', { 'aria-label': 'Back' }, make('a', { href: '#' }, 'Back to the plant'));

export function pastPlantsView(plants: readonly PastPlant[]): View {
  return {
    element: make('main', { class: 'reading-page' }, back(), make('h1', {}, 'Past plants'),
      plants.length === 0
        ? make('p', {}, 'None yet. A plant that has died is kept here with its journal.')
        : make('ul', { class: 'past' }, ...plants.map((plant) =>
          make('li', {}, make('a', { href: `#plant-${plant.id}` }, plant.name ?? 'A plant without a name'), make('p', { class: 'kind' }, ...kindOf(plant)), make('p', {}, describePast(plant)))))),
  };
}
