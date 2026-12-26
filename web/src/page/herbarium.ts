import type { Specimen, SpecimenGroup } from './api';
import { make, type View } from './html';
import { latin } from './kind';
import { back } from './past';
import { pressed } from './pressed';
import { formatDate, labelOf } from './words';

const headings: [string, SpecimenGroup[]][] = [
  ['Kinds', ['kind']], ['Flowers', ['flower_colour', 'petal_form']], ['Leaves', ['leaf_form']], ['Hidden traits', ['hidden_trait']],
];

const forms: Partial<Record<SpecimenGroup, Record<string, string>>> = {
  flower_colour: { red: 'Red flowers', yellow: 'Yellow flowers', white: 'White flowers' },
  petal_form: { single: 'Single flowers', double: 'Double flowers' },
  leaf_form: { flat: 'Flat leaves', cupped: 'Cupped leaves' },
};

/** Everything the gardener's plants have shown, each with the first that did (phase 3, F11 to F13). It never says what is missing. */
export function herbariumView(specimens: readonly Specimen[]): View {
  const parts = headings
    .map(([heading, groups]) => ({ heading, mounts: specimens.filter(({ group }) => groups.includes(group)).map(mount) }))
    .filter(({ mounts }) => mounts.length > 0);
  const blank = make('figure', { class: 'pressed blank' }, make('figcaption', {}, 'Kept free for the next find.'));
  return {
    element: make('main', { class: 'reading-page herbarium' }, back(), make('h1', {}, 'Herbarium'),
      make('p', {}, 'Each sheet holds the first of your plants that showed something, pressed at its best.'),
      ...parts.map(({ heading, mounts }, index) => make('section', {}, make('h2', {}, heading),
        make('div', { class: 'mounts' }, ...mounts, index === parts.length - 1 ? blank : ''))),
      parts.length === 0 ? make('div', { class: 'mounts' }, blank) : ''),
  };
}

function mount({ group, code, name, latinName, seenAt, plant, looks }: Specimen): HTMLElement {
  return pressed(looks, plant.id,
    make('strong', {}, name ?? forms[group]?.[code] ?? code),
    ...(latinName === null ? [] : [latin(latinName)]),
    make('a', { href: `#plant-${plant.id}` }, labelOf(plant)),
    make('time', { datetime: seenAt }, formatDate(new Date(seenAt))));
}
