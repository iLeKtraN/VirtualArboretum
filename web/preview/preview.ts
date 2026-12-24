// Shows the drawing with made-up looks, without the API: `npm run dev`, then open /preview/.
import { PlantPicture } from '../src/drawing/picture';
import { samples } from './samples';

const get = <T extends HTMLElement>(id: string) => document.getElementById(id) as T;
const [stage, sample, plantId] = [get('stage'), get<HTMLSelectElement>('sample'), get<HTMLInputElement>('plant-id')];

const picture = new PlantPicture();
stage.append(picture.element);
sample.append(...Object.keys(samples).map((name) => new Option(name)));
sample.value = 'Full bloom';

function show(): void {
  const looks = samples[sample.value]!;
  picture.show(looks, plantId.value);
  stage.classList.toggle('is-night', !looks.isDaylight);
  get('words').textContent = picture.element.getAttribute('aria-label');
}

sample.addEventListener('change', show);
plantId.addEventListener('input', show);
get('touch').addEventListener('click', () => picture.touch());
picture.element.addEventListener('click', () => picture.touch());
show();
