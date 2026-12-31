import { css, hsl, mix, rgb, type Colour } from './colour';
import type { FlowerColour, Mimicry, Part } from './looks';

/** Numbers in the picture need no more than a tenth of a pixel. */
export const n = (value: number): string => String(Math.round(value * 10) / 10);

export const place = (x: number, y: number, angle: number, content: string, attributes = ''): string =>
  `<g transform="translate(${n(x)} ${n(y)}) rotate(${n(angle)})"${attributes}>${content}</g>`;

export const clamp = (value: number, low = 0, high = 1): number => Math.min(high, Math.max(low, value));

const brown = rgb('#8a6a3f');
const nightSky = rgb('#16203a');
const petals: Record<FlowerColour, Colour> = { red: rgb('#c8352f'), yellow: rgb('#f0bf2c'), white: rgb('#f6f2e6') };

/** Colours that fade as the plant browns and darken with the night. */
export class Palette {
  /**
   * @param night 0 by day and 1 by night.
   * @param isFreezing Whether frost is on the plant, which brings out its frost patterns.
   */
  constructor(private readonly night: number, readonly isFreezing = false, private readonly autumn: { colour: Colour; share: number } | null = null) {}

  /** The same light, for a leaf that has turned this far towards red or gold. */
  turned(colour: Colour, share: number): Palette {
    return new Palette(this.night, this.isFreezing, { colour, share });
  }

  /** A colour as seen in this light. */
  lit(colour: Colour): string {
    return css(mix(colour, nightSky, 0.42 * this.night));
  }

  ink(browning = 0): string {
    return this.lit(mix(rgb('#33402b'), rgb('#4a3a28'), browning));
  }

  stem(browning: number): string {
    return this.lit(mix(rgb('#6d8d45'), rgb('#80623c'), browning));
  }

  /** A stem that was green and turns to wood. */
  bark(wood: number, browning: number): string {
    return this.lit(mix(mix(rgb('#6d8d45'), rgb('#80623c'), browning), rgb('#7b5b41'), wood));
  }

  leaf(part: Part, browning: number): { blade: string; light: string } {
    let blade = rgb('#5f8f46');
    let light = rgb('#87b25f');
    if (part.moodHue !== null) {
      // From red through violet to blue, well away from the usual green.
      const hue = 360 - 150 * part.moodHue;
      blade = mix(blade, hsl(hue, 0.45, 0.45), 0.8);
      light = mix(light, hsl(hue, 0.5, 0.65), 0.8);
    }
    if (this.autumn !== null) {
      blade = mix(blade, this.autumn.colour, this.autumn.share);
      light = mix(light, mix(this.autumn.colour, rgb('#f0c070'), 0.35), this.autumn.share);
    }
    blade = mix(blade, brown, browning);
    light = mix(light, rgb('#b08d57'), browning);
    if (part.glow === null) {
      return { blade: this.lit(blade), light: this.lit(light) };
    }
    const glow = glowColour(part.glow.hue);
    const share = 0.35 + 0.45 * part.glow.strength;
    return { blade: css(mix(blade, glow, share * 0.7)), light: css(mix(light, glow, share)) };
  }

  /** Only a plant without buds has no colour yet, and then no petals are drawn. */
  petal(colour: FlowerColour | null, wilt: number): Colour {
    return mix(petals[colour ?? 'white'], rgb('#7d5f42'), 0.85 * wilt);
  }
}

export const glowColour = (hue: number): Colour => hsl(130 + 85 * hue, 0.85, 0.62);

/**
 * A leaf pointing right from its stalk at 0,0. `side` is 1 if its lower edge hangs down and -1 if it is mirrored. A plain
 * one has fewer veins and no hairs, for a plant with hundreds of small leaves.
 */
export function leaf(palette: Palette, part: Part, length: number, side: 1 | -1, browning: number, droop: number, isPlain = false, widthRatio = 0.45): string {
  if (length < 2) {
    return '';
  }
  const width = length * (widthRatio / 0.45) * (part.leafForm === 'cupped' ? 0.29 : 0.34);
  const bend = (length * 0.07 + length * 0.22 * droop) * side;
  const { blade, light } = palette.leaf(part, browning);
  const ink = palette.ink(browning);
  const upper = `C${n(length * 0.2)} ${n(-width)} ${n(length * 0.7)} ${n(-width + bend * 0.6)} ${n(length)} ${n(bend)}`;
  const lower = `C${n(length * 0.65)} ${n(width * 0.85 + bend * 0.6)} ${n(length * 0.2)} ${n(width * 0.85)} 0 0Z`;

  let drawn = `<path d="M0 0${upper}${lower}" fill="${blade}" stroke="${ink}" stroke-width="1" stroke-linejoin="round"/>`;
  // The lit hollow of a cupped leaf, or the lit half of a flat one.
  drawn += part.leafForm === 'cupped'
    ? `<path d="M${n(length * 0.06)} 0C${n(length * 0.25)} ${n(-width * 0.5)} ${n(length * 0.7)} ${n(-width * 0.45 + bend * 0.6)} ${n(length * 0.96)} ${n(bend)}C${n(length * 0.65)} ${n(width * 0.3 + bend * 0.6)} ${n(length * 0.2)} ${n(width * 0.25)} ${n(length * 0.06)} 0Z" fill="${light}"/>`
    : `<path d="M${n(length * 0.06)} 0C${n(length * 0.22)} ${n(-width * 0.8)} ${n(length * 0.7)} ${n(-width * 0.8 + bend * 0.6)} ${n(length * 0.95)} ${n(bend)}Q${n(length * 0.5)} ${n(bend * 0.2)} ${n(length * 0.06)} 0Z" fill="${light}"/>`;

  let lines = `M0 0Q${n(length * 0.5)} ${n(bend * 0.2)} ${n(length * 0.95)} ${n(bend)}`;
  if (length > 18) {
    const veins = isPlain ? 2 : 4;
    for (let i = 1; i <= veins; i++) {
      const at = i / (veins + 1.5);
      const start = `M${n(length * at)} ${n(bend * at * at * 0.8)}`;
      lines += `${start}q${n(length * 0.09)} ${n(-width * 0.3)} ${n(length * 0.16)} ${n(-width * 0.42)}`;
      lines += `${start}q${n(length * 0.09)} ${n(width * 0.25)} ${n(length * 0.16)} ${n(width * 0.36)}`;
    }
  }
  drawn += `<path d="${lines}" fill="none" stroke="${ink}" stroke-width=".55" opacity=".65"/>`;

  if (part.frostPattern !== null && length > 12) {
    drawn += frostFlowers(palette, length, width, bend, part.frostPattern, browning);
  }

  const edge = (at: number, high: number): [number, number] => [
    cubic(at, 0, length * 0.2, length * 0.7, length),
    cubic(at, 0, -width * high, -width * high + bend * 0.6, bend),
  ];
  const hairCount = part.hasStickyTraps || isPlain ? 0 : Math.round((length / 5) * part.hairs);
  if (hairCount > 1 && length > 18) {
    let hairs = '';
    for (let i = 1; i < hairCount; i++) {
      const [x, y] = edge(i / hairCount, 1);
      hairs += `M${n(x)} ${n(y)}l1 -3`;
    }
    drawn += `<path d="${hairs}" stroke="${ink}" stroke-width=".45" opacity=".6"/>`;
  }
  if (part.hasStickyTraps) {
    const count = Math.max(4, Math.round(length / 6));
    let stalks = '';
    let drops = '';
    let shine = '';
    const reach = 2.5 + length * 0.08;
    for (let i = 1; i < count; i++) {
      for (const high of [1, 0.35]) {
        const [x, y] = edge((i - (high === 1 ? 0 : 0.4)) / count, high);
        stalks += `M${n(x)} ${n(y)}l1 ${n(-reach)}`;
        drops += dot(x + 1, y - reach, 1.9);
        shine += dot(x + 0.5, y - reach - 0.6, 0.6);
      }
    }
    drawn += `<path d="${stalks}" stroke="${palette.lit(rgb('#b2283f'))}" stroke-width=".9"/>`
      + `<path d="${drops}" fill="${palette.lit(rgb('#e2476a'))}"/><path d="${shine}" fill="${palette.lit(rgb('#fff3f0'))}"/>`;
  } else if (part.hasGlands && length > 18) {
    let glands = '';
    for (let i = 1; i < 7; i++) {
      const [x, y] = edge(i / 7, 0.6);
      glands += dot(x, y, 0.9);
    }
    drawn += `<path d="${glands}" fill="${palette.lit(rgb('#d8c25a'))}" stroke="${ink}" stroke-width=".3"/>`;
  }
  return drawn;
}

/** Fern-like frost flowers on a leaf, as on a cold window: feathers that grow from the midrib to the edge. They are faint unless it freezes. */
function frostFlowers(palette: Palette, length: number, width: number, bend: number, density: number, browning: number): string {
  const count = Math.round(2 + 4 * density);
  let feathers = '';
  for (let i = 0; i < count; i++) {
    const at = 0.14 + (0.62 * i) / count;
    for (const half of [-1, 1] as const) {
      // Longest at the middle of the leaf, and always inside it.
      const reach = width * (half < 0 ? 0.56 : 0.48) * Math.sin(Math.PI * (0.18 + 0.72 * at));
      const [x, y] = [length * at, bend * at * at * 0.8];
      const [dx, dy] = [length * 0.13, half * reach];
      feathers += `M${n(x)} ${n(y)}l${n(dx)} ${n(dy)}`;
      for (const barb of [0.35, 0.6, 0.82]) {
        const size = (1 - barb * 0.6) * length * 0.075;
        const start = `M${n(x + dx * barb)} ${n(y + dy * barb)}`;
        feathers += `${start}l${n(size)} ${n(half * size * 0.15)}${start}l${n(-size * 0.25)} ${n(half * size * 0.85)}`;
      }
    }
  }
  const { isFreezing } = palette;
  const colour = palette.lit(mix(rgb(isFreezing ? '#ffffff' : '#dcebdf'), brown, 0.5 * browning));
  const thickness = (0.7 + length * 0.006) * (isFreezing ? 1.5 : 1);
  const opacity = isFreezing ? 0.85 + 0.15 * density : 0.45 + 0.15 * density;
  return `<path class="frost" d="${feathers}" fill="none" stroke="${colour}" stroke-width="${n(thickness)}" stroke-linecap="round" opacity="${n(opacity)}"/>`;
}

/** A stem as an outline that narrows towards its tip. */
export function stemOutline(points: readonly StemPoint[], width: number | readonly number[]): string {
  let there = '';
  let back = '';
  points.forEach(({ x, y, angle }, i) => {
    const half = (typeof width === 'number' ? width * (1 - (0.65 * i) / (points.length - 1)) : width[i]!) / 2;
    const [dx, dy] = [-Math.sin(radians(angle)) * half, Math.cos(radians(angle)) * half];
    there += `${i === 0 ? 'M' : 'L'}${n(x + dx)} ${n(y + dy)}`;
    back = `L${n(x - dx)} ${n(y - dy)}${back}`;
  });
  return `${there}${back}Z`;
}

export interface StemPoint {
  x: number;
  y: number;
  /** In degrees, -90 is straight up. */
  angle: number;
}

/** Follows a stem from 0,0 in its direction of growth. */
export function followStem(length: number, angle: number, bendAt: (at: number, angle: number) => number,
  shape?: (at: number) => number): StemPoint[] {
  const steps = 24;
  const points: StemPoint[] = [{ x: 0, y: 0, angle }];
  let [x, y] = [0, 0];
  for (let i = 0; i < steps; i++) {
    angle += bendAt(i / steps, angle);
    const direction = angle + (shape?.((i + 1) / steps) ?? 0);
    x += (Math.cos(radians(direction)) * length) / steps;
    y += (Math.sin(radians(direction)) * length) / steps;
    points.push({ x, y, angle: direction });
  }
  return points;
}

/** The place on a stem that is this share of the way up. */
export function along(points: readonly StemPoint[], at: number): StemPoint {
  const exact = clamp(at) * (points.length - 1);
  const [low, high] = [points[Math.floor(exact)]!, points[Math.ceil(exact)]!];
  const share = exact % 1;
  return {
    x: low.x + (high.x - low.x) * share,
    y: low.y + (high.y - low.y) * share,
    angle: low.angle + (high.angle - low.angle) * share,
  };
}

/** Thorns on both sides of a stem. */
export function thorns(palette: Palette, points: readonly StemPoint[], length: number, browning: number): string {
  const reach = 7 + 9 * length;
  let path = '';
  for (let i = 0; i < 9; i++) {
    const { x, y, angle } = along(points, 0.08 + i * 0.1);
    const side = i % 2 === 0 ? 1 : -1;
    const [ux, uy] = [Math.cos(radians(angle)), Math.sin(radians(angle))];
    const [px, py] = [-uy * side, ux * side];
    path += `M${n(x - ux * 2.6)} ${n(y - uy * 2.6)}L${n(x + px * reach + ux * 2)} ${n(y + py * reach + uy * 2)}L${n(x + ux * 2.6)} ${n(y + uy * 2.6)}Z`;
  }
  return `<path d="${path}" fill="${palette.lit(mix(rgb('#c0492f'), brown, browning))}" stroke="${palette.ink(browning)}" stroke-width=".6" stroke-linejoin="round"/>`;
}

/** An open flower facing the viewer, its stalk at 0,0. */
export function flower(palette: Palette, part: Part, radius: number, wilt: number, petals?: number): string {
  if (radius < 1) {
    return '';
  }
  const ink = palette.ink(wilt);
  const colour = palette.petal(part.flowerColour, wilt);
  const vein = palette.lit(mix(colour, rgb('#401010'), 0.45));
  const ring = (count: number, size: number, turn: number, shade: Colour): string => {
    let drawn = '';
    let veins = '';
    let sheen = '';
    let folds = '';
    const strength = (part.iridescence ?? 0) * (1 - wilt) * 0.72;
    for (let i = 0; i < count; i++) {
      const petal = new Turn((360 / count) * i + turn);
      if (petals && radius >= 10) {
        folds += `M${petal.at(0, -size * 0.18)}Q${petal.at(-0.54 * size, -0.88 * size)} ${petal.at(0, -size * 0.95)}Q${petal.at(-0.21 * size, -0.82 * size)} ${petal.at(0, -size * 0.18)}Z`;
      }
      if (strength > 0) {
        const tint = palette.lit(hsl(220 + 60 * Math.sin(i * 2 * Math.PI / count), 0.9, 0.8));
        sheen += `<path fill="${tint}" d="M${petal.at(0, -size * 0.94)}Q${petal.at(size * 0.39, -size * 0.83)} ${petal.at(size * 0.13, -size * 0.36)}Q${petal.at(size * 0.15, -size * 0.77)} ${petal.at(-size * 0.15, -size * 0.83)}Z"/>`;
      }
      drawn += `M0 0C${petal.at(size * 0.5, -size * 0.2)} ${petal.at(size * 0.55, -size * 0.95)} ${petal.at(0, -size)}`
        + `C${petal.at(-size * 0.55, -size * 0.95)} ${petal.at(-size * 0.5, -size * 0.2)} 0 0Z`;
      for (const [near, far] of [[0, 0], [0.1, 0.18], [-0.1, -0.18]] as const) {
        veins += `M${petal.at(size * near, -size * 0.32)}L${petal.at(size * far, -size * 0.76)}`;
      }
    }
    return `<path d="${drawn}" fill="${palette.lit(shade)}" stroke="${ink}" stroke-width="1" stroke-linejoin="round"/>`
      + (folds ? `<path d="${folds}" fill="#fff4c9" opacity=".35"/>` : '')
      + `<path d="${veins}" stroke="${vein}" stroke-width=".5"${petals ? ' opacity=".55"' : ''}/>`
      + (sheen ? `<g opacity="${strength.toFixed(3)}"><g class="sheen">${sheen}</g></g>` : '');
  };

  let drawn: string;
  if (part.petalForm === 'double') {
    const white = rgb('#ffffff');
    drawn = ring(petals ?? 8, radius, 0, colour) + ring(8, radius * 0.8, 22, mix(colour, white, 0.12))
      + ring(7, radius * 0.6, 8, mix(colour, white, 0.2)) + ring(6, radius * 0.4, 20, mix(colour, white, 0.28));
  } else {
    drawn = ring(petals ?? 6, radius * 1.06, 0, colour);
  }

  const heart = part.petalForm === 'double' ? 0.16 : 0.26;
  drawn += `<path d="${dot(0, 0, radius * heart)}" fill="${palette.lit(mix(rgb('#e9b63a'), rgb('#6d5230'), wilt))}" stroke="${ink}"/>`;
  let seeds = '';
  for (let i = 0; i < 9; i++) {
    const reach = radius * heart * 0.24 * Math.sqrt(i);
    seeds += dot(Math.cos(i * 2.4) * reach, Math.sin(i * 2.4) * reach, radius * 0.028);
  }
  drawn += `<path d="${seeds}" fill="${palette.lit(rgb('#7a4a1d'))}"/>`;
  return drawn + (part.mimicry === null ? '' : mimic(palette, part.mimicry, radius, wilt));
}

/** The better the likeness, the clearer it is. */
function mimic(palette: Palette, { pattern, fidelity }: Mimicry, radius: number, wilt: number): string {
  const dark = palette.lit(rgb('#2a1a14'));
  const pale = palette.lit(rgb('#f7e7b0'));
  const r = radius;
  let drawn = '';
  switch (pattern) {
    case 'eye_spots': {
      const layers: [size: number, fill: string][] = [
        [0.2, pale], [0.155, palette.lit(rgb('#3d6fb0'))], [0.095, dark],
      ];
      for (const [size, fill] of layers) {
        let spots = '';
        for (let i = 0; i < 6; i++) {
          const [x, y] = new Turn(60 * i).point(0, -r * 0.68);
          spots += dot(x, y, r * size);
        }
        drawn += `<path d="${spots}" fill="${fill}"/>`;
      }
      let shine = '';
      for (let i = 0; i < 6; i++) {
        const [x, y] = new Turn(60 * i).point(0, -r * 0.68);
        shine += dot(x - r * 0.04, y - r * 0.04, r * 0.03);
      }
      drawn += `<path d="${shine}" fill="${palette.lit(rgb('#ffffff'))}"/>`;
      break;
    }
    case 'bee': {
      const body = (y: number, w: number, h: number, fill: string) =>
        `<ellipse cx="0" cy="${n(y)}" rx="${n(w)}" ry="${n(h)}" fill="${fill}" stroke="${dark}" stroke-width=".7"/>`;
      drawn += `<g fill="${palette.lit(rgb('#e8eef0'))}" fill-opacity=".75" stroke="${dark}" stroke-width=".5">`
        + `<ellipse cx="${n(-r * 0.36)}" cy="${n(r * 0.25)}" rx="${n(r * 0.36)}" ry="${n(r * 0.15)}" transform="rotate(-28 0 ${n(r * 0.25)})"/>`
        + `<ellipse cx="${n(r * 0.36)}" cy="${n(r * 0.25)}" rx="${n(r * 0.36)}" ry="${n(r * 0.15)}" transform="rotate(28 0 ${n(r * 0.25)})"/></g>`;
      drawn += body(r * 0.62, r * 0.27, r * 0.42, palette.lit(rgb('#d99a1e')));
      let stripes = '';
      for (const [y, half] of [[0.48, 0.24], [0.66, 0.26], [0.84, 0.21]] as const) {
        stripes += `M${n(-r * half)} ${n(r * y)}Q0 ${n(r * (y + 0.1))} ${n(r * half)} ${n(r * y)}`;
      }
      drawn += `<path d="${stripes}" fill="none" stroke="${dark}" stroke-width="${n(r * 0.09)}"/>`;
      drawn += body(r * 0.2, r * 0.23, r * 0.2, palette.lit(rgb('#8a5a22')));
      drawn += body(-r * 0.04, r * 0.15, r * 0.12, dark);
      drawn += `<path d="M${n(-r * 0.06)} ${n(-r * 0.13)}l${n(-r * 0.1)} ${n(-r * 0.2)}M${n(r * 0.06)} ${n(-r * 0.13)}l${n(r * 0.1)} ${n(-r * 0.2)}" stroke="${dark}" stroke-width=".9"/>`;
      break;
    }
    case 'moth_wing': {
      // Two upper and two lower wings over the petals, with wavy bands and an eye on each upper one.
      const wing = palette.lit(rgb('#b79468'));
      for (const side of [-1, 1]) {
        const s = r * side;
        drawn += `<path d="M0 0C${n(s * 0.25)} ${n(-r * 0.75)} ${n(s * 0.8)} ${n(-r * 1.02)} ${n(s * 1.08)} ${n(-r * 0.72)}C${n(s * 1.05)} ${n(-r * 0.3)} ${n(s * 0.6)} 0 0 0Z`
          + `M0 0C${n(s * 0.6)} ${n(r * 0.02)} ${n(s * 0.92)} ${n(r * 0.35)} ${n(s * 0.68)} ${n(r * 0.8)}C${n(s * 0.35)} ${n(r * 0.85)} ${n(s * 0.08)} ${n(r * 0.4)} 0 0Z" fill="${wing}" stroke="${dark}" stroke-width=".8"/>`;
        drawn += `<path d="M${n(s * 0.36)} ${n(-r * 0.7)}Q${n(s * 0.55)} ${n(-r * 0.4)} ${n(s * 0.45)} ${n(-r * 0.05)}M${n(s * 0.86)} ${n(-r * 0.88)}Q${n(s * 0.78)} ${n(-r * 0.5)} ${n(s * 0.92)} ${n(-r * 0.32)}M${n(s * 0.3)} ${n(r * 0.6)}Q${n(s * 0.5)} ${n(r * 0.4)} ${n(s * 0.74)} ${n(r * 0.32)}" fill="none" stroke="${palette.lit(rgb('#6a4526'))}" stroke-width="${n(r * 0.055)}"/>`;
        drawn += `<path d="${dot(s * 0.67, -r * 0.55, r * 0.12)}" fill="${pale}" stroke="${dark}" stroke-width=".6"/><path d="${dot(s * 0.67, -r * 0.55, r * 0.06)}" fill="${dark}"/>`;
      }
      drawn += `<ellipse cx="0" cy="${n(r * 0.08)}" rx="${n(r * 0.1)}" ry="${n(r * 0.34)}" fill="${palette.lit(rgb('#7d5a38'))}" stroke="${dark}" stroke-width=".7"/>`;
      break;
    }
  }
  return `<g opacity="${n((0.45 + 0.55 * fidelity) * (1 - 0.6 * wilt))}">${drawn}</g>`;
}

/** A closed bud standing on its stalk at 0,0. */
export function bud(palette: Palette, part: Part, size: number, browning: number): string {
  const s = size;
  const { light } = palette.leaf({ ...part, glow: null, moodHue: null }, browning);
  const line = `stroke="${palette.ink(browning)}" stroke-width=".9" stroke-linejoin="round"`;
  return `<path d="M0 0C${n(s)} ${n(-s * 0.3)} ${n(s * 0.7)} ${n(-s * 1.7)} 0 ${n(-s * 2)}C${n(-s * 0.7)} ${n(-s * 1.7)} ${n(-s)} ${n(-s * 0.3)} 0 0Z" fill="${palette.lit(palette.petal(part.flowerColour, browning))}" ${line}/>`
    + `<path d="M0 0C${n(s * 1.1)} ${n(-s * 0.2)} ${n(s)} ${n(-s)} ${n(s * 0.5)} ${n(-s * 1.2)}L0 ${n(-s * 0.6)}L${n(-s * 0.5)} ${n(-s * 1.2)}C${n(-s)} ${n(-s)} ${n(-s * 1.1)} ${n(-s * 0.2)} 0 0Z" fill="${light}" ${line}/>`;
}

/** A bud on its stalk, still shut, so that it tells no colour. It stands at 0,0. */
export function shutBud(palette: Palette): string {
  const ink = palette.ink(0);
  return `<path d="M0 0Q3 -22 0 -44" fill="none" stroke="${palette.stem(0)}" stroke-width="3.4" stroke-linecap="round"/>`
    + `<path d="M0 -42C15 -46 13 -68 0 -76C-13 -68 -15 -46 0 -42Z" fill="${palette.lit(rgb('#87b25f'))}" stroke="${ink}" stroke-width="1.2" stroke-linejoin="round"/>`
    + `<path d="M0 -76Q-5 -60 0 -42M0 -76Q7 -60 6 -46M0 -76Q-9 -62 -8 -49" fill="none" stroke="${ink}" stroke-width=".7" opacity=".7"/>`;
}

/** A seed pod standing on its stalk at 0,0. */
export function pod(palette: Palette, size: number, browning: number): string {
  const s = size;
  const ink = palette.ink(1);
  return `<path d="M0 0C${n(s * 1.2)} ${n(-s * 0.4)} ${n(s * 0.9)} ${n(-s * 2)} 0 ${n(-s * 2.4)}C${n(-s * 0.9)} ${n(-s * 2)} ${n(-s * 1.2)} ${n(-s * 0.4)} 0 0Z" fill="${palette.lit(mix(rgb('#b8a35e'), rgb('#8a6a3f'), browning))}" stroke="${ink}" stroke-width=".9"/>`
    + `<path d="M0 ${n(-s * 0.2)}V${n(-s * 2.2)}M${n(s * 0.35)} ${n(-s * 0.5)}Q${n(s * 0.55)} ${n(-s * 1.2)} ${n(s * 0.25)} ${n(-s * 1.9)}M${n(-s * 0.35)} ${n(-s * 0.5)}Q${n(-s * 0.55)} ${n(-s * 1.2)} ${n(-s * 0.25)} ${n(-s * 1.9)}" fill="none" stroke="${ink}" stroke-width=".6"/>`;
}

/** One of the two first leaves of a seedling, pointing right. */
export function seedLeaf(palette: Palette, length: number, browning: number): string {
  const l = length;
  const line = `stroke="${palette.ink(browning)}"`;
  const fill = palette.lit(mix(rgb('#8fb565'), brown, browning));
  return `<path d="M0 0C${n(l * 0.3)} ${n(-l * 0.45)} ${n(l)} ${n(-l * 0.45)} ${n(l)} ${n(-l * 0.05)}C${n(l)} ${n(l * 0.3)} ${n(l * 0.3)} ${n(l * 0.3)} 0 0Z" fill="${fill}" ${line} stroke-width=".9"/>`
    + `<path d="M0 0L${n(l * 0.75)} ${n(-l * 0.05)}" ${line} stroke-width=".5" opacity=".6"/>`;
}

export const dot = (x: number, y: number, radius: number): string =>
  `M${n(x - radius)} ${n(y)}a${fine(radius)} ${fine(radius)} 0 1 0 ${fine(radius * 2)} 0a${fine(radius)} ${fine(radius)} 0 1 0 ${fine(-radius * 2)} 0Z`;

const fine = (value: number): string => String(Math.round(value * 100) / 100);

const radians = (degrees: number): number => (degrees * Math.PI) / 180;

function cubic(at: number, a: number, b: number, c: number, d: number): number {
  const rest = 1 - at;
  return rest ** 3 * a + 3 * rest * rest * at * b + 3 * rest * at * at * c + at ** 3 * d;
}

/** Turns points around 0,0, so that a ring of petals can be a single path. */
class Turn {
  private readonly sin: number;
  private readonly cos: number;

  constructor(degrees: number) {
    this.sin = Math.sin(radians(degrees));
    this.cos = Math.cos(radians(degrees));
  }

  point(x: number, y: number): [number, number] {
    return [x * this.cos - y * this.sin, x * this.sin + y * this.cos];
  }

  at(x: number, y: number): string {
    const [turnedX, turnedY] = this.point(x, y);
    return `${n(turnedX)} ${n(turnedY)}`;
  }
}
