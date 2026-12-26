import { PlantPicture } from '../drawing/picture';
import { api, type Place, type Plant, type Seed, type Spot } from './api';
import { make, once } from './html';
import { describeSeason, describeSeed } from './words';

/** The seeds on offer, each with its packet (SPEC §6.5, §7.4), and where to plant one (phase 2, R5). */
export function seedPackets(
  seeds: readonly Seed[], place: Place | null, onPlanted: (plant: Plant) => void, onProblem: (error: unknown) => void,
): HTMLElement {
  let spot: Spot = 'greenhouse';
  const choice = (value: Spot, name: string, ...about: (Node | string)[]) => {
    const button = make('input', { type: 'radio', name: 'spot', id: `spot-${value}`, value, checked: value === spot,
      disabled: value === 'outdoors' && place === null, 'aria-describedby': `about-${value}`, onchange: () => {
        spot = value;
      } });
    return make('div', { class: 'spot' }, button, make('label', { for: button.id }, name), make('p', { id: `about-${value}` }, ...about));
  };
  return make('section', { class: 'seeds' },
    make('h2', {}, seeds.length === 1 ? 'Plant a seed' : 'Choose a seed to plant'),
    make('fieldset', { class: 'spots' },
      make('legend', {}, 'Where to plant it'),
      choice('greenhouse', 'In the greenhouse', 'The same every day: 12 hours of light, no rain and no frost.'),
      choice('outdoors', 'Outdoors', ...(place === null
        ? ['With the real sun and weather of your place. ', make('a', { href: '#place' }, 'Set your place'), ' first.']
        : [`With the real sun and the weather of your place. ${describeSeason(place, new Date())}`])),
      make('p', {}, 'You can move the plant later, as often as you like.')),
    ...seeds.map((seed) => {
      const picture = new PlantPicture();
      picture.show(seed.packet.looks, seed.code);

      const name = make('input', { id: `name-${seed.code}`, maxlength: 40, autocomplete: 'off' });
      const button = make('button', { class: 'main-action' }, 'Plant this seed');
      const plant = async () => {
        try {
          onPlanted(await api.plant(seed.code, name.value, spot));
        } catch (error) {
          onProblem(error);
        }
      };
      return make('form', {
        class: 'packet',
        onsubmit: (event) => {
          event.preventDefault();
          void once(button, plant);
        },
      },
        make('div', { class: 'packet-front' }, picture.element),
        make('div', { class: 'packet-back' },
          make('h3', {}, seed.name),
          make('p', {}, describeSeed(seed)),
          make('label', { for: name.id }, 'Name your plant, if you like'),
          name,
          button));
    }));
}
