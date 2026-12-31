import { PlantPicture } from '../drawing/picture';
import { FlowerPicker } from './flowerPicker';
import { eligible, flowerName, keyOf, pollenRequest, type Target } from './flowers';
import { liveLooks } from './liveLooks';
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
export function pollenView(plant: Plant, garden: Garden, onSignedOut: () => void, initial?: Target): View {
  const status = make('p', { class: 'status', role: 'status' });
  // Its own last, because a cross is what most will be here for.
  const givers = [...garden.plants.filter(({ id }) => id !== plant.id), plant].flatMap((giver) => flowersOf(giver, plant));
  const name = labelOf(plant);
  const attempts = new Map<string, string>();
  let recipient: Target | undefined;
  let from: Giver | undefined;
  let closed = false;
  const button = make('button', { type: 'submit', class: 'main-action', disabled: true }, 'Put the pollen on');
  const picture = new PlantPicture();
  const picker = new FlowerPicker(picture, target => {
    recipient = target;
    update();
  });
  const choicesPanel = make('div', { class: 'pollen-choices' });
  const canPollinate = plant.openFlowers.forPollen.length > 0;
  if (initial && !eligible(plant, initial)) {
    status.textContent = 'That flower can no longer receive pollen. No pollen was sent.';
  }
  return {
    close() { closed = true; },
    isDark: !plant.looks.isDaylight,
    element: make('main', { class: 'reading-page pollen' }, back(`#at-${plant.id}`, 'plant'),
      make('h1', {}, `Put pollen on ${name}`), status,
      make('p', {}, 'Choose a flower and a pollen donor. If a pod forms, each of its three seeds gets half its genes from each parent.'),
      plant.rejectsOwnPollen ? make('p', {}, 'It doesn\'t take its own pollen.') : '',
      !canPollinate ? make('p', {}, 'No flower can receive pollen now.')
        : givers.length ? form() : make('p', {}, 'No other plant is in flower now.')),
  };

  function update(): void {
    button.disabled = !recipient || !from;
    button.textContent = !recipient ? 'Choose a flower first' : !from ? 'Choose a pollen donor'
      : 'Put pollen on ' + flowerName(recipient).toLowerCase();
  }

  function form(): HTMLElement {
    picker.show(plant, liveLooks(plant));
    if (initial && eligible(plant, initial)) picker.choose(initial);
    choicesPanel.append(
      make('button', { type: 'button', class: 'pollen-picture', 'aria-label': 'Choose a flower from the list',
        onclick: () => picker.list.focus() }, picture.element),
      picker.element,
      choices('Where the pollen comes from', 'from', givers.map(({ words }) => words), index => {
        from = givers[index];
        update();
      }));
    return make('form', { onsubmit: event => {
      event.preventDefault();
      void once(button, send);
    } }, choicesPanel, button);
  }

  async function send(): Promise<void> {
    const giver = from;
    if (!recipient || !giver || closed) return;
    // Only an identical retry after an uncertain response shares the request ID.
    const key = JSON.stringify([recipient.flowering, keyOf(recipient), giver.plant.id, giver.isBranch]);
    const requestId = attempts.get(key) ?? newRequestId();
    const request = pollenRequest(plant, recipient, giver.plant.id, giver.isBranch, requestId);
    if (!request) return;
    attempts.set(key, requestId);
    choicesPanel.inert = true;
    status.removeAttribute('data-is-problem');
    status.textContent = '';
    try {
      const { outcome, newCross } = await api.pollinate(plant.id, request);
      if (closed) return;
      const cross = newCross === null ? '' : ` ${await nameNew(newCross)}`;
      if (closed) return;
      go(`#at-${plant.id}`, outcome === 'not_related'
        ? `${labelOf(giver.plant)} and ${name} aren't closely enough related, so no pod forms.`
        : outcome === 'own_pollen_rejected'
        ? `${name} doesn't take its own pollen. It needs another plant's.`
        : `Pollen from ${giver.plant.id === plant.id ? 'the same plant' : labelOf(giver.plant)} is on. A pod is forming.${cross}`);
    } catch (error) {
      if (closed) return;
      if (error instanceof RefusedError && error.status === 409) {
        closed = true;
        go(`#at-${plant.id}`, error.message);
        return;
      }
      if (error instanceof RefusedError) attempts.delete(key);
      choicesPanel.inert = false;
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

/** The gardener chooses the donor explicitly. */
function choices(question: string, name: string, options: string[], onChoice: (index: number) => void): HTMLElement {
  return make('fieldset', { class: 'options' }, make('legend', {}, question),
    ...options.map((words, index) => {
      const id = `${name}-${index}`;
      return make('div', {}, make('input', { type: 'radio', name, id, required: true, onchange: () => onChoice(index) }), make('label', { for: id }, words));
    }));
}
