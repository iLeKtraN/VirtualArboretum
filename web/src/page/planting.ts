import { api, RefusedError, SignedOutError, type Garden, type Place, type Seed, type Spot } from './api';
import { places } from './garden';
import { go, make, once, type View } from './html';
import { More } from './more';
import { back } from './past';
import { headingId, packet, seasonPart } from './shelf';
import { describePlace, describeSeason, spots } from './words';

/** A place chosen in the garden. */
export interface ChosenPlace {
  spot: Spot;
  number: number;
}

/**
 * Planting a seed (SPEC §6.5, §7.4): in the place that was chosen in the garden, or else in the first free one of a spot
 * to choose here (phase 2, R5; phase 3, F1).
 */
export function plantingView(seeds: readonly Seed[], garden: Garden, place: Place | null, chosen: ChosenPlace | null, onSignedOut: () => void): View {
  const isFirst = garden.plants.length === 0 && chosen === null;
  const status = make('p', { class: 'status', role: 'status' });
  const onProblem = (error: unknown): void => {
    if (error instanceof SignedOutError) {
      onSignedOut();
      return;
    }
    status.toggleAttribute('data-is-problem', true);
    status.textContent = error instanceof RefusedError ? error.message : "Can't reach the arboretum, so nothing was planted. Try again.";
    status.scrollIntoView({ block: 'center' });
  };
  return {
    element: make('main', { class: 'reading-page planting' }, isFirst ? '' : back('#garden', 'garden'),
      make('h1', {}, isFirst ? 'Arboretum' : 'Plant a seed'), status,
      seedPackets(seeds, garden, place, chosen, onProblem, onSignedOut),
      isFirst ? new More(onSignedOut, onProblem, make('a', { href: '#garden' }, 'Garden')).element : ''),
  };
}

function seedPackets(
  seeds: readonly Seed[], garden: Garden, place: Place | null, chosen: ChosenPlace | null, onProblem: (error: unknown) => void, onSignedOut: () => void,
): HTMLElement {
  const isFull = (value: Spot): boolean => garden.plants.filter((plant) => plant.spot === value).length >= places[value];
  let spot: Spot = chosen?.spot ?? (isFull('greenhouse') && place !== null ? 'outdoors' : 'greenhouse');
  const about: Record<Spot, (Node | string)[]> = {
    greenhouse: ['The same every day: 12 hours of light, no rain and no frost.'],
    outdoors: place === null
      ? ['With the real sun and weather of your place. ', make('a', { href: '#place' }, 'Set your place'), ' first.']
      : [`With the real sun and the weather of your place. ${describeSeason(place, new Date())}`],
  };
  const choice = (value: Spot): HTMLElement => {
    const button = make('input', { type: 'radio', name: 'spot', id: `spot-${value}`, value, checked: value === spot,
      disabled: isFull(value) || (value === 'outdoors' && place === null), 'aria-describedby': `about-${value}`, onchange: () => {
        spot = value;
      } });
    return make('div', { class: 'spot' }, button, make('label', { for: button.id }, spots[value]),
      make('p', { id: `about-${value}` }, ...about[value], isFull(value) ? ' Every place is taken.' : ''));
  };
  const plantable = (seed: Seed): HTMLElement => {
    const name = make('input', { id: `name-${seed.code}`, maxlength: 40, autocomplete: 'off' });
    const button = make('button', { class: 'main-action', 'aria-describedby': headingId(seed, 'form') }, 'Plant this seed');
    const plant = async () => {
      try {
        const plant = await api.plant(seed.code, name.value, spot, chosen?.number ?? null);
        go(`#at-${plant.id}`, 'Planted.');
      } catch (error) {
        onProblem(error);
      }
    };
    return packet(seed, 'form', {
      onsubmit: (event) => {
        event.preventDefault();
        void once(button, plant);
      },
    },
      seed.season === null ? '' : make('p', {}, seed.inDrawer === 1 ? 'From your drawer.' : `From your drawer, where you have ${seed.inDrawer}.`),
      make('label', { for: name.id }, 'Name your plant, if you like'),
      name,
      button);
  };
  const isKept = ({ inDrawer }: Seed) => inDrawer > 0;
  const drawer = make('div', {}, ...seeds.filter(isKept).map(plantable));

  return make('div', {}, make('section', { class: 'seeds' },
    make('h2', {}, 'Choose a seed to plant'),
    chosen !== null
      ? make('p', {}, `${describePlace(chosen.spot, chosen.number)}. `, ...about[chosen.spot])
      : make('fieldset', { class: 'spots' },
        make('legend', {}, 'Where to plant it'),
        choice('greenhouse'), choice('outdoors'),
        make('p', {}, 'You can move the plant later, as often as you like.')),
    drawer,
    ...seeds.filter(({ season }) => season === null).map(plantable)),
  seasonPart(seeds, place !== null, (all) => drawer.replaceChildren(...all.filter(isKept).map(plantable)), onSignedOut));
}
