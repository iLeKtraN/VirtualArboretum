import { api, type Place, type Plant, type Seed, type Spot } from './api';
import { make, once } from './html';
import { headingId, packet, seasonPart } from './shelf';
import { describeSeason } from './words';

/** The seeds that can be planted, each with its packet (SPEC §6.5, §7.4), where to plant one (phase 2, R5), and the season's. */
export function seedPackets(
  seeds: readonly Seed[], place: Place | null, onPlanted: (plant: Plant) => void, onProblem: (error: unknown) => void, onSignedOut: () => void,
): HTMLElement {
  let spot: Spot = 'greenhouse';
  const choice = (value: Spot, name: string, ...about: (Node | string)[]) => {
    const button = make('input', { type: 'radio', name: 'spot', id: `spot-${value}`, value, checked: value === spot,
      disabled: value === 'outdoors' && place === null, 'aria-describedby': `about-${value}`, onchange: () => {
        spot = value;
      } });
    return make('div', { class: 'spot' }, button, make('label', { for: button.id }, name), make('p', { id: `about-${value}` }, ...about));
  };
  const plantable = (seed: Seed): HTMLElement => {
    const name = make('input', { id: `name-${seed.code}`, maxlength: 40, autocomplete: 'off' });
    const button = make('button', { class: 'main-action', 'aria-describedby': headingId(seed, 'form') }, 'Plant this seed');
    const plant = async () => {
      try {
        onPlanted(await api.plant(seed.code, name.value, spot));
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
    make('fieldset', { class: 'spots' },
      make('legend', {}, 'Where to plant it'),
      choice('greenhouse', 'In the greenhouse', 'The same every day: 12 hours of light, no rain and no frost.'),
      choice('outdoors', 'Outdoors', ...(place === null
        ? ['With the real sun and weather of your place. ', make('a', { href: '#place' }, 'Set your place'), ' first.']
        : [`With the real sun and the weather of your place. ${describeSeason(place, new Date())}`])),
      make('p', {}, 'You can move the plant later, as often as you like.')),
    drawer,
    ...seeds.filter(({ season }) => season === null).map(plantable)),
  seasonPart(seeds, place !== null, (all) => drawer.replaceChildren(...all.filter(isKept).map(plantable)), onSignedOut));
}
