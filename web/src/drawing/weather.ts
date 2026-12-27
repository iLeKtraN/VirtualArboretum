import { css, mix, rgb } from './colour';
import { variationOf } from './variation';

/** What the picture shows of the weather (phase 2, R24), in °C and millimetres an hour. */
export interface Weather {
  temperature: number;
  rainMillimetres: number;
}

const vary = variationOf('weather');

export const showsFrost = (weather: Weather | null): boolean => weather !== null && weather.temperature < 0;

export const showsRain = ({ temperature, rainMillimetres }: Weather): boolean => temperature >= 0 && rainMillimetres >= 0.1;

/** Rain in front of the plant, more of it the harder it falls, or frost on the ground. Always the same for the same weather. */
export function drawWeather(weather: Weather | null, night: number): string {
  if (weather === null) {
    return '';
  }
  return (showsFrost(weather) ? drawFrost(night) : '') + (showsRain(weather) ? drawRain(weather.rainMillimetres, night) : '');
}

function drawRain(millimetres: number, night: number): string {
  const drops = millimetres < 2.5 ? 8 : millimetres < 7.6 ? 16 : 26; // in each of three layers that fall one after the other
  const layers = [0, 1, 2].map((layer) => {
    const lines = Array.from({ length: drops }, (_, drop) => {
      const x = 180 + 175 * vary(`x ${layer} ${drop}`);
      const y = 230 + 195 * vary(`y ${layer} ${drop}`);
      return `M${x.toFixed(1)} ${y.toFixed(1)}l-1.6 16`;
    });
    return `<path d="${lines.join('')}"/>`;
  });
  const colour = css(mix(rgb('#4f7f9e'), rgb('#a9cde2'), night));
  return `<g class="rain" fill="none" stroke="${colour}" stroke-width="1.4" stroke-linecap="round" opacity=".75">${layers.join('')}</g>`;
}

// A white crust along the top of the soil, with needles of ice standing on it.
function drawFrost(night: number): string {
  const needles = Array.from({ length: 34 }, (_, index) => {
    const along = -100 + (index * 200) / 33;
    const top = -4 - 3 * Math.cos((along / 104) * (Math.PI / 2)) + 2 * vary(`frost y ${index}`);
    return `M${(180 + along).toFixed(1)} ${(452 + top).toFixed(1)}l${(2.5 * vary(`frost lean ${index}`)).toFixed(1)} ${(-5 - 2.5 * vary(`frost ${index}`)).toFixed(1)}`;
  });
  const ice = css(mix(rgb('#ffffff'), rgb('#c3d3e6'), night));
  const edge = css(mix(rgb('#8fb0c4'), rgb('#7f98b8'), night));
  return '<g class="frost-on-ground" stroke-linecap="round" stroke-linejoin="round">'
    + `<path d="M74 452q22 -10 52 -7q50 -9 98 0q36 -3 60 8q-34 2 -62 -1q-46 5 -92 1q-30 4 -56 -1z" fill="${ice}" stroke="${edge}" stroke-width=".8"/>`
    + `<path d="${needles.join('')}" fill="none" stroke="${edge}" stroke-width="2.6"/><path d="${needles.join('')}" fill="none" stroke="${ice}" stroke-width="1.4"/></g>`;
}
