// Shows the drawing with made-up looks, without the API: `npm run dev`, then open /preview/.
import { PlantPicture } from '../src/drawing/picture';
import type { Weather } from '../src/drawing/weather';
import { largeSpecimens, samples, specimens } from './samples';

const get = <T extends HTMLElement>(id: string) => document.getElementById(id) as T;
const [stage, sample, plantId] = [get('stage'), get<HTMLSelectElement>('sample'), get<HTMLInputElement>('plant-id')];
const weather = get<HTMLSelectElement>('weather');
const weathers: Record<string, Weather | null> = {
  None: null,
  'Light rain': { temperature: 12, rainMillimetres: 1 },
  'Heavy rain': { temperature: 12, rainMillimetres: 12 },
  Frost: { temperature: -3, rainMillimetres: 0 },
};

const picture = new PlantPicture(true);
stage.append(picture.element);
sample.append(...Object.keys(samples).map((name) => new Option(name)));
sample.value = 'Full bloom';
weather.append(...Object.keys(weathers).map((name) => new Option(name)));

function show(): void {
  const looks = samples[sample.value]!;
  picture.show(looks, plantId.value, weathers[weather.value]);
  get('tap-pods').hidden = !(looks.plant.podSound || looks.branch?.part?.podSound);
  stage.classList.toggle('is-night', !looks.isDaylight);
  get('words').textContent = picture.element.getAttribute('aria-label');
}

sample.addEventListener('change', () => {
  const specimen = specimens[sample.value] ?? largeSpecimens.find(s => s.name === sample.value);
  if (specimen) plantId.value = specimen.id;
  show();
});
weather.addEventListener('change', show);
plantId.addEventListener('input', show);
get('touch').addEventListener('click', () => picture.touch());
get('tap-pods').addEventListener('click', () => picture.tapPods());
picture.element.addEventListener('click', () => picture.touch());
show();
