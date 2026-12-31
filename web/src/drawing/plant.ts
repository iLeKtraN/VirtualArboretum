import { DnaDrawing } from './dnaDrawing';
import { BushDrawing } from './bush';
import { rgb } from './colour';
import type { Looks } from './looks';
import { dot, Palette, place, shutBud } from './organs';
import { pixels, StemDrawing } from './stem';
import { variationOf } from './variation';

/** The size of the picture. The plant stands on the soil in the middle, near the bottom. */
export const width = 360;
export const height = 520;
export const ground = 450;

/**
 * Draws a plant as the content of an `<svg>` (SPEC §6). The same plant at the same moment always gives the same text,
 * and it holds nothing but shapes, so it needs no escaping.
 *
 * Classes mark what `picture.css` moves and what `PlantPicture` looks for: `sway`, `leaf`, `spent`, `brown`, `closes`,
 * `glow`, `pulses` and `scent`.
 *
 * @param looks What can be seen.
 * @param id The plant's public id, or a seed's code. It settles the small differences between plants.
 * @param night 0 by day and 1 by night.
 * @param isFreezing Whether it is freezing around the plant.
 */
export function drawPlant(looks: Looks, id: string, night = looks.isDaylight ? 0 : 1, isFreezing = false): string {
  return drawSoil(new Palette(night)) + drawPlantAlone(looks, id, night, isFreezing);
}

/** The same without the soil, for a picture that has its own. */
export function drawPlantAlone(looks: Looks, id: string, night: number, isFreezing: boolean, tile = false): string {
  const palette = new Palette(night, isFreezing);
  const dna = looks.dna?.language === 1 ? looks.dna : null;
  const tall = dna ? dna.state.heightCm : looks.heightCm;
  const shapes = tall <= 0 ? drawSeed(palette) : dna
    ? new DnaDrawing(looks, variationOf(id), palette).render(id, dna, tile)
    : shapesOf(looks, id, palette);
  return place(width / 2, ground, 0, shapes);
}

/** A plant pressed for the journal: without soil, and in a frame that fits its size. */
export function drawPressed(looks: Looks, id: string): { frame: string; shapes: string } {
  const tall = Math.max(70, pixels(looks.heightCm) * 1.2 + 25);
  const wide = tall * (looks.bush === null ? 0.85 : 1.1);
  const shapes = place(width / 2, ground, 0, shapesOf(looks, id, new Palette(0)));
  return { frame: [width / 2 - wide / 2, ground + tall * 0.07 - tall, wide, tall].map((value) => Math.round(value)).join(' '), shapes };
}

/** A shut bud, for a plant that hasn't flowered yet, in the same sort of frame. */
export const drawBud = (): { frame: string; shapes: string } => ({ frame: '-42.5 -88 85 100', shapes: shutBud(new Palette(0)) });

const shapesOf = (looks: Looks, id: string, palette: Palette): string =>
  new (looks.bush === null ? StemDrawing : BushDrawing)(looks, variationOf(id), palette).draw();

function drawSoil(palette: Palette): string {
  const line = palette.ink(1);
  return place(width / 2, ground, 0,
    `<path d="M-108 3q22 -10 52 -7q50 -9 98 0q36 -3 64 9q-20 12 -103 13q-92 0 -111 -15z" fill="${palette.lit(rgb('#a78a68'))}" stroke="${line}"/>`
    + `<path d="M-82 8h30M-10 12h42M46 6h26M-46 14h18" stroke="${line}" stroke-width=".7" opacity=".6"/>`);
}

function drawSeed(palette: Palette): string {
  return place(0, -4, -25,
    `<path d="M-9 0C-9 -7 7 -8 11 0C7 7 -9 7 -9 0Z" fill="${palette.lit(rgb('#8a6237'))}" stroke="${palette.ink(1)}"/>`
    + `<path d="M-4 -2q6 -3 11 0" fill="none" stroke="${palette.lit(rgb('#e2c08e'))}"/><path d="${dot(-6, 0, 0.8)}" fill="${palette.ink(1)}"/>`, ' class="seed"');
}
