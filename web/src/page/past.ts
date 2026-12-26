import { type HistoryLine, type PastPlant } from './api';
import { make, type View } from './html';
import { replayOffer } from './replay';
import { describeEvent, describePast, formatDate, formatTime } from './words';

export const back = (): HTMLElement => make('nav', { 'aria-label': 'Back' }, make('a', { href: '#' }, 'Back to the plant'));

export function pastPlantsView(plants: readonly PastPlant[]): View {
  return {
    element: make('main', { class: 'reading-page' }, back(), make('h1', {}, 'Past plants'),
      plants.length === 0
        ? make('p', {}, 'None yet. A plant that has died is kept here with its history.')
        : make('ul', { class: 'past' }, ...plants.map((plant) =>
          make('li', {}, make('a', { href: `#plant-${plant.id}` }, plant.name ?? 'A plant without a name'), make('p', {}, describePast(plant)))))),
  };
}

export function historyView(plant: PastPlant, history: readonly HistoryLine[], onSignedOut: () => void): View {
  const days = Map.groupBy(history, (line) => formatDate(new Date(line.at)));
  return {
    element: make('main', { class: 'reading-page' }, back(), make('h1', {}, `History of ${plant.name ?? 'your plant'}`), make('p', {}, describePast(plant)), replayOffer(plant.id, onSignedOut),
      history.length === 0 ? make('p', {}, 'Nothing has happened yet.') : '',
      ...Array.from(days, ([day, lines]) => make('section', {},
        make('h2', {}, day),
        make('ul', { class: 'history' }, ...lines.map((line) =>
          make('li', { class: line.care === null ? 'event' : 'care-given' }, make('time', { datetime: line.at }, formatTime(new Date(line.at))), ` ${describeEvent(line)}`)))))),
  };
}
