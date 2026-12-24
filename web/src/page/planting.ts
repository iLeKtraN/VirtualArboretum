import { PlantPicture } from '../drawing/picture';
import { api, type Plant, type Seed } from './api';
import { make } from './html';
import { describeSeed } from './words';

/** The seeds on offer, each with its packet (SPEC §6.5, §7.4). */
export function seedPackets(seeds: readonly Seed[], onPlanted: (plant: Plant) => void, onProblem: (error: unknown) => void): HTMLElement {
  return make('section', { class: 'seeds' },
    make('h2', {}, seeds.length === 1 ? 'Plant a seed' : 'Choose a seed to plant'),
    ...seeds.map((seed) => {
      const picture = new PlantPicture();
      picture.show(seed.packet.looks, seed.code);

      const name = make('input', { id: `name-${seed.code}`, maxlength: 40, autocomplete: 'off' });
      const button = make('button', { class: 'main-action' }, 'Plant this seed');
      const plant = async (event: Event) => {
        event.preventDefault();
        button.disabled = true;
        try {
          onPlanted(await api.plant(seed.code, name.value));
        } catch (error) {
          onProblem(error);
        } finally {
          button.disabled = false;
        }
      };
      return make('form', { class: 'packet', onsubmit: plant },
        make('div', { class: 'packet-front' }, picture.element),
        make('div', { class: 'packet-back' },
          make('h3', {}, seed.name),
          make('p', {}, describeSeed(seed)),
          make('label', { for: name.id }, 'Name your plant, if you like'),
          name,
          button));
    }));
}
