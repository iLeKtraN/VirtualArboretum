import { api, newRequestId, RefusedError, SignedOutError, type Garden, type Plant } from './api';
import { nameNew } from './crosses';
import { go, make, once, type View } from './html';
import { back } from './past';
import { describePlace, labelOf } from './words';

/** One flower that can give pollen. */
interface Giver {
  plant: Plant;
  isBranch: boolean;
  words: string;
}

/** Putting pollen on a plant by hand, from any plant in flower (phase 3, F14 and F18). */
export function pollenView(plant: Plant, garden: Garden, onSignedOut: () => void): View {
  const status = make('p', { class: 'status', role: 'status' });
  // Its own last, because a cross is what most will be here for.
  const givers = [...garden.plants.filter(({ id }) => id !== plant.id), plant].flatMap((giver) => flowersOf(giver, plant));
  const name = labelOf(plant);
  const requestId = newRequestId(); // for this one try, however often it is sent
  let onBranch = !plant.openFlowers.plant;
  let from = givers[0];

  const button: HTMLButtonElement = make('button', { class: 'main-action' }, 'Put the pollen on');
  const canPollinate = (plant.openFlowers.plant || plant.openFlowers.branch) && from !== undefined;
  return {
    element: make('main', { class: 'reading-page pollen' }, back(`#at-${plant.id}`, 'plant'),
      make('h1', {}, `Put pollen on ${name}`), status,
      make('p', {}, 'A pod forms, with three seeds in it. Each seed gets half of its genes from each parent.'),
      plant.rejectsOwnPollen ? make('p', {}, 'It doesn\'t take its own pollen.') : '',
      canPollinate ? form() : make('p', {}, plant.rejectsOwnPollen ? 'No other plant is in flower now.' : 'It has no open flower now.')),
  };

  function form(): HTMLElement {
    return make('form', { onsubmit: (event) => {
      event.preventDefault();
      void once(button, send);
    } },
      plant.openFlowers.plant && plant.openFlowers.branch
        ? choices('Which flower gets it', 'to', ['One of its own', 'One on its mutated branch'], (index) => {
          onBranch = index === 1;
        })
        : '',
      choices('Where the pollen comes from', 'from', givers.map(({ words }) => words), (index) => {
        from = givers[index];
      }),
      button);
  }

  async function send(): Promise<void> {
    const giver = from!;
    status.removeAttribute('data-is-problem');
    try {
      const { outcome, newCross } = await api.pollinate(plant.id, { from: giver.plant.id, fromBranch: giver.isBranch, onBranch, requestId });
      const cross = newCross === null ? '' : ` ${await nameNew(newCross)}`;
      go(`#at-${plant.id}`, outcome === 'not_related'
        ? `${labelOf(giver.plant)} and ${name} aren't closely enough related, so no pod forms.`
        : outcome === 'own_pollen_rejected'
        ? `${name} doesn't take its own pollen. It needs another plant's.`
        : `Pollen from ${giver.plant.id === plant.id ? 'the same plant' : labelOf(giver.plant)} is on. A pod is forming.${cross}`);
    } catch (error) {
      if (error instanceof SignedOutError) {
        onSignedOut();
        return;
      }
      status.toggleAttribute('data-is-problem', true);
      status.textContent = error instanceof RefusedError ? error.message : "Can't reach the arboretum, so it isn't known whether that worked. Try again.";
      status.scrollIntoView({ block: 'center' });
    }
  }
}

/** Its own flowers and those on its mutated branch. The plant that is to get the pollen comes with its own only if it may take that. */
function flowersOf(giver: Plant, plant: Plant): Giver[] {
  const isOwn = giver.id === plant.id;
  if (isOwn && plant.rejectsOwnPollen) {
    return [];
  }
  const name = isOwn ? 'The same plant' : `${labelOf(giver)}, ${lowerFirst(describePlace(giver.spot, giver.number))}`;
  return [
    ...(giver.openFlowers.plant ? [{ plant: giver, isBranch: false, words: name }] : []),
    ...(giver.openFlowers.branch ? [{ plant: giver, isBranch: true, words: `${name}, its mutated branch` }] : []),
  ];
}

const lowerFirst = (words: string): string => words[0]!.toLowerCase() + words.slice(1);

/** One of several, the first one chosen. */
function choices(question: string, name: string, options: string[], onChoice: (index: number) => void): HTMLElement {
  return make('fieldset', { class: 'options' }, make('legend', {}, question),
    ...options.map((words, index) => {
      const id = `${name}-${index}`;
      return make('div', {}, make('input', { type: 'radio', name, id, checked: index === 0, onchange: () => onChoice(index) }), make('label', { for: id }, words));
    }));
}
