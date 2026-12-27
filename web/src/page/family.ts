import { api, RefusedError, SignedOutError, type Family, type Line, type Relative } from './api';
import { askVarietyName } from './dialogs';
import { go, make, once, type View } from './html';
import { kindOf } from './kind';
import { back } from './past';
import { pressed, pressedBud } from './pressed';
import { ancestorsOf, offspringOf, type Brood, type Couple } from './relations';
import { formatDate, labelOf } from './words';

const older = ['Parents', 'Grandparents', 'Great-grandparents'];
const younger = ['Offspring', 'Grandchildren', 'Great-grandchildren'];

/** A plant's family tree, three generations each way (phase 3, F25), and how far its line is on its way to a name (F26). */
export function familyView(id: string, { plants, line }: Family, onSignedOut: () => void): View {
  const self = plants.find(({ plant }) => plant.id === id)!;
  const { plant } = self;
  const status = make('p', { class: 'status', role: 'status' });
  const [ancestors, offspring] = [ancestorsOf(self, plants), offspringOf(self, plants)];
  return {
    element: make('main', { class: 'reading-page family' }, plant.isInGarden ? back(`#at-${id}`, 'plant') : back(`#plant-${id}`, 'journal'),
      make('h1', {}, `Family of ${labelOf(plant)}`),
      make('p', { class: 'kind' }, ...kindOf(plant)),
      status, linePart(),
      make('div', { class: 'mounts' }, sheet(self, true)),
      ...ancestors.map((couples, index) => make('section', {}, make('h2', {}, older[index]!), ...couples.map((couple) => coupleGroup(couple, index)))),
      ancestors.length === 0 ? make('p', {}, 'It came from the seed shelf, so its parents aren\'t known.') : '',
      ...offspring.map((broods, index) => make('section', {}, make('h2', {}, younger[index]!), ...broods.map((brood) => broodGroup(brood, index)))),
      offspring.length === 0 ? make('p', {}, 'None of its seeds has been planted yet.') : ''),
  };

  function linePart(): HTMLElement | string {
    const variety = plant.kind?.variety ?? null;
    if (variety !== null) {
      return offer(`It belongs to your variety '${variety.name}'. So do its seeds, as long as both parents do and they look the same.`, `Rename '${variety.name}'`,
        () => name(`Rename '${variety.name}'`, 'Every plant and seed of this variety will be called that.', variety.name, (given) => api.renameVariety(variety.id, given)));
    }
    if (line === null) {
      return '';
    }
    const shown = describeWaiting(line);
    const element = line.state === 'ready'
      ? offer(describeLine(line), 'Name the variety', () => name('Name your variety',
        'All plants of this line will carry the name, and so will their seeds. You can change it at any time.', '', (given) => api.nameLine(id, given)))
      : make('div', { class: 'its-line' }, make('p', {}, describeLine(line)));
    element.firstElementChild!.after(...(shown === '' ? [] : [make('p', {}, shown)]));
    return element;
  }

  function offer(words: string, action: string, act: () => Promise<void>): HTMLElement {
    const button: HTMLButtonElement = make('button', { type: 'button', onclick: () => void once(button, act) }, action);
    return make('div', { class: 'its-line' }, make('p', {}, words), button);
  }

  async function name(title: string, words: string, current: string, save: (name: string) => Promise<void>): Promise<void> {
    let [said, given] = [words, current];
    for (;;) {
      const answer = (await askVarietyName(title, said, given))?.trim();
      if (answer === undefined || answer === '' || answer === current) {
        return;
      }
      try {
        await save(answer);
        go(location.hash, `It is called '${answer}' now.`);
        return;
      } catch (error) {
        if (error instanceof SignedOutError) {
          onSignedOut();
          return;
        }
        if (!(error instanceof RefusedError)) {
          status.textContent = "Can't reach the arboretum, so nothing was saved. Try again.";
          return;
        }
        [said, given] = [error.message, answer];
      }
    }
  }
}

/** What a line still needs, in words that fit any of its plants. */
export function describeLine({ state, first, second, like }: Line): string {
  const rule = 'A line that comes true can get a name of its own. It takes two generations in a row with five plants in each, all alike.';
  switch (state) {
    case 'growing':
      return `${rule} So far ${first} ${first === 1 ? 'has' : 'have'} flowered in the first generation and ${second} in the next${first + second > 1 ? ', and they all look alike' : ''}.`;
    case 'not_alike':
      return `${rule} The plants of this one don't all look alike. You can start a new line from the one you like best.`;
    case 'looks_like_another':
      return `This line has come true, but it looks just like ${like}, so it gets no name of its own.`;
    case 'not_identified':
      return 'This line has come true. Identify its cross first, and then you can name it.';
    case 'ready':
      return `This line has come true: ${first} plants in one generation and ${second} in the next all look alike, and like nothing you have a name for.`;
  }
}

/** How many plants of a line have shown the traits that only come out when something happens to them (ADR 0036, 6b). */
export function describeWaiting({ first, second, waiting }: Line): string {
  if (waiting.length === 0) {
    return '';
  }
  const all = first + second;
  const counts = waiting.map(({ trait, plants }) => `${trait} on ${plants} of ${all}`).join(', ');
  return `Seen so far: ${counts}.${waiting.some(({ plants }) => plants < all) ? " The others may not have had the chance to show it, or they don't carry it." : ''}`;
}

function coupleGroup({ child, seed, pollen, isOwnPollen }: Couple, index: number): HTMLElement {
  return make('div', {},
    index === 0 ? '' : make('h3', {}, `Of ${labelOf(child.plant)}`),
    make('div', { class: 'mounts' }, sheet(seed), isOwnPollen ? '' : pollen === null ? unknown() : sheet(pollen)),
    isOwnPollen ? make('p', {}, 'With its own pollen.') : '');
}

const broodGroup = ({ words, plants }: Brood, index: number): HTMLElement => make('div', {},
  make('h3', {}, index === 0 ? words.withOther : words.ofBoth), make('div', { class: 'mounts' }, ...plants.map((plant) => sheet(plant))));

function sheet({ plant, looks, traits }: Relative, isSelf = false): HTMLElement {
  const caption = [
    isSelf ? make('strong', {}, labelOf(plant)) : make('a', { href: `#family-${plant.id}` }, labelOf(plant)),
    make('span', {}, `Planted ${formatDate(new Date(plant.plantedAt))}`),
    ...(looks === null ? [make('span', {}, plant.isInGarden && plant.diedAt === null ? "It hasn't flowered yet." : 'It never flowered.')] : []),
    ...traits.map((trait) => make('span', {}, trait)),
  ];
  return looks === null ? pressedBud(...caption) : pressed(looks, plant.id, ...caption);
}

const unknown = (): HTMLElement => make('figure', { class: 'pressed blank' }, make('figcaption', {}, 'An unknown plant. Identify the cross to find out which.'));
