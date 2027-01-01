import { css, mix, rgb } from './colour';
import type { Looks } from './looks';
import { place } from './organs';
import { drawPlantAlone, ground, height, width } from './plant';
import { drawWeather, showsFrost, type Weather } from './weather';

/** The part of a plant's picture that a place in the garden shows. Plants may reach over their neighbours. */
export const placeFrame = `30 0 ${width - 60} ${height}`;

/**
 * Draws a place in the garden: a pot in the greenhouse, or a stretch of bed that joins up with the ones beside it, and
 * the plant in it if there is one. Rain is left to the whole picture.
 */
export function drawPlace(spot: 'greenhouse' | 'outdoors', plant: { id: string; looks: Looks } | null, weather: Weather | null, night: number): string {
  const drawing = plant && drawPlantAlone(plant.looks, plant.id, night, showsFrost(weather), true);
  return (spot === 'greenhouse' ? drawPot(night) : drawBed(night))
    + (drawing && spot === 'outdoors' ? '<g class="sunlit">' + drawing + '</g>' : drawing ?? '')
    + (showsFrost(weather) ? drawWeather(weather, night) : '');
}

const ink = (night: number): string => css(mix(rgb('#3b4a3c'), rgb('#aab6b0'), night));
const shade = (day: string, dark: string, night: number): string => css(mix(rgb(day), rgb(dark), night));

function drawPot(night: number): string {
  const [clay, rim, soil, line] = [shade('#c58158', '#7b5146', night), shade('#d49469', '#8d6050', night), shade('#8d7152', '#4e4540', night), ink(night)];
  return place(width / 2, ground, 0,
    `<path d="M-46 14h92l-11 50q-1 4 -6 4h-58q-5 0 -6 -4z" fill="${clay}" stroke="${line}" stroke-width="2"/>`
    + `<ellipse cx="0" cy="2" rx="47" ry="6" fill="${soil}" stroke="${line}" stroke-width="2"/>`
    + `<path d="M-52 1q52 14 104 0v13q-52 13 -104 0z" fill="${rim}" stroke="${line}" stroke-width="2"/>`);
}

function drawBed(night: number): string {
  const line = ink(night);
  return `<path d="M29 ${ground + 6}q40 -9 78 -7t74 -4t78 5t72 6V${height}H29z" fill="${shade('#a78a68', '#5b5048', night)}"/>`
    + `<path d="M29 ${ground + 6}q40 -9 78 -7t74 -4t78 5t72 6" fill="none" stroke="${line}" stroke-width="2"/>`
    + `<path d="M60 ${ground + 26}h34M150 ${ground + 38}h46M236 ${ground + 22}h30M104 ${ground + 54}h22" stroke="${line}" stroke-width="1.6" opacity=".5"/>`;
}
