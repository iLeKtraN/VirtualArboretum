import { css, hsl, mix, rgb } from './colour';
import { headSlots } from './heads';
import type { Flowers, Looks, Part } from './looks';
import {
  along, bud, clamp, flower, followStem, glowColour, leaf, n, Palette, place, pod, seedLeaf, stemOutline, thorns, type StemPoint,
} from './organs';
import type { Variation } from './variation';

/** Tall plants are drawn smaller, so that a seedling can be seen and a giant still fits. */
export const pixels = (cm: number): number => (470 * cm) / (cm + 40);

/** A plant with one green stem, such as every annual. */
export class StemDrawing {
  private readonly slots: (number | null)[];
  protected readonly size: number;
  /** Which side the mutated branch is on, also before there is one. */
  protected readonly branchSide: 1 | -1;
  protected readonly hasPlainLeaves: boolean = false;

  constructor(
    protected readonly looks: Looks,
    protected readonly vary: Variation,
    protected readonly palette: Palette,
  ) {
    this.size = pixels(looks.heightCm);
    this.slots = headSlots(looks.flowers);
    this.branchSide = vary('branch side') < 0 ? -1 : 1;
  }

  draw(): string {
    const { looks, vary, palette, size } = this;
    const lean = vary('lean');
    const wave = vary('wave') * Math.PI;
    const topples = lean < 0 ? -1 : 1;
    const stem = followStem(size, -90 + lean * 2.5, (at) =>
      Math.sin(at * 5 + wave) * 0.8 + topples * looks.droop * at * at * 11, this.shape(looks.plant, topples, true));
    const stemWidth = 2.2 + 7 * (size / 300) ** 1.3;

    let back = '';
    let front = '';
    for (let i = 0; i < looks.leafPairs; i++) {
      // Every second pair is seen end on, so it is smaller and behind the stem.
      const pair = this.drawPair(i, stem);
      if (i % 2 === 1) {
        back += pair;
      } else {
        front += pair;
      }
    }

    const outline = `<path d="${stemOutline(stem, stemWidth)}" fill="${palette.stem(this.browningAt(0.4))}" stroke="${palette.ink(looks.browning)}" stroke-width="1" stroke-linejoin="round"/>`;
    return `<g class="sway">${back}${outline}${this.drawSeedLeaves(stem)}${front}${this.drawShoots(stem)}${this.drawTop(stem)}</g>`;
  }

  // Change the centreline so leaves, thorns, stubs and heads follow their attachments.
  protected shape(part: Part, side: number, leader = false): (at: number) => number {
    const sun = part.followsSun && this.looks.isDaylight ? this.looks.sunTurn ?? 0 : 0;
    return (at) => {
      const turn = sun * at * 12;
      if (part.stemHabit === 'weeping') {
        return turn + side * (leader ? 108 : 119) * at ** (leader ? 4 : 2);
      }
      if (part.stemHabit === 'corkscrew') {
        return turn + side * 37 * Math.sin(at * Math.PI * (leader ? 6 : 4));
      }
      return turn;
    };
  }

  /** Browning starts with the lowest leaves. */
  protected browningAt(height: number): number {
    return clamp(this.looks.browning * (1.7 - height * 0.7) - (1 - this.looks.browning) * this.looks.browning * height * 0.7);
  }

  private drawPair(index: number, stem: readonly StemPoint[]): string {
    const { looks, size } = this;
    const fallen = looks.fallenLeafPairs - index;
    const at = 0.1 + (0.86 * index) / Math.max(1.6, looks.leafPairs);
    const grown = clamp((looks.leafPairs - index) / 1.4, 0.18) ** 0.8;
    const profile = Math.sin(Math.PI * Math.min(0.92, 0.3 + at * 0.62));
    const length = (14 + 82 * (size / 300) ** 0.8) * profile * grown * (index % 2 === 1 ? 0.8 : 1);
    let drawn = '';
    for (const side of [1, -1] as const) {
      const first = this.vary(`first to fall ${index}`) < 0 ? -1 : 1;
      if (fallen >= (side === first ? 0.4 : 0.9)) {
        continue;
      }
      const name = `leaf ${index} ${side}`;
      drawn += this.drawLeaf(name, along(stem, at), looks.plant, length * (1 + 0.09 * this.vary(name)), side, 32 - 14 * at, this.browningAt(at), clamp(fallen + 0.6) * 0.4);
    }
    return drawn;
  }

  /**
   * @param rise How many degrees above level it is held when fresh.
   * @param loose How far it is towards falling off.
   * @param base Where the coordinates of `at` start, if it is on a side shoot.
   * @param palette Another one for a leaf that has turned.
   */
  protected drawLeaf(name: string, at: StemPoint, part: Part, length: number, side: 1 | -1, rise: number, browning: number, loose = 0, base = 0, palette = this.palette, widthRatio?: number): string {
    const droop = clamp(this.looks.droop + loose);
    const arch = part.stemHabit === 'weeping' ? Math.min(38, Math.abs(at.angle + 90) * 0.42) : 0;
    const hanging = rise + (7 + 12 * droop) * this.vary(`${name} angle`) - droop * (64 + rise) - arch * (1 - droop);
    // A low leaf comes to rest on the soil.
    const above = Math.max(hanging, -(at.y + base) > length ? -90 : -Math.asin(clamp(-(at.y + base) / length)) / (Math.PI / 180));
    const angle = side === 1 ? -above : 180 + above;
    const blade = leaf(palette, part, length, side, browning, droop, this.hasPlainLeaves, widthRatio);
    const halo = part.glow === null ? '' : this.drawHalo(part.glow, length);
    const classes = ['leaf', ...(browning > 0.3 ? ['brown'] : []), ...(part.closingSpeed === null ? [] : ['closes'])];
    return place(at.x, at.y, angle, `${halo}<g class="blade">${blade}</g>`, ` class="${classes.join(' ')}"`);
  }

  private drawHalo(glow: NonNullable<Part['glow']>, length: number): string {
    const colour = css(glowColour(glow.hue));
    const middle = `cx="${n(length * 0.5)}" cy="0"`;
    const strength = 0.1 + 0.14 * glow.strength;
    let rings = '';
    for (const reach of [1, 0.78, 0.58]) {
      rings += `<ellipse ${middle} rx="${n(length * 0.85 * reach)}" ry="${n(length * 0.55 * reach)}"/>`;
    }
    return `<g class="glow${glow.isPulsing ? ' pulses' : ''}" fill="${colour}" fill-opacity="${strength.toFixed(2)}">${rings}</g>`;
  }

  // They unfold at the top, are left behind as the stem grows, and wither once there are enough true leaves.
  protected drawSeedLeaves(stem: readonly StemPoint[], nodes = this.looks.leafPairs, fallen = this.looks.fallenLeafPairs): string {
    const { looks, size } = this;
    const length = (4 + Math.min(15, size * 0.5)) * clamp(3 - nodes);
    if (length < 2 || fallen > 0) {
      return '';
    }
    const point = along(stem, 1 - 0.93 * clamp(nodes / 1.5) ** 0.6);
    const shape = seedLeaf(this.palette, length, this.browningAt(0));
    const sink = 95 * looks.droop - 25;
    return place(point.x, point.y, sink, shape) + place(point.x, point.y, -sink, `<g transform="scale(-1 1)">${shape}</g>`);
  }

  private drawShoots(stem: readonly StemPoint[]): string {
    const { looks, branchSide } = this;
    const { flowers, plant } = looks;

    // The mutated branch has a place of its own in the upper half (SPEC §6.2), so that it moves nothing when it comes.
    const places = [[0.44, -1], [0.3, 1], [0.7, -1], [0.82, 1], [0.2, -1], [0.88, -1]] as const;
    const shoots = Math.min(places.length, Math.ceil(looks.sideShoots));
    let drawn = '';
    for (let i = 0; i < shoots; i++) {
      const [at, side] = places[i]!;
      const grown = clamp(looks.sideShoots - i);
      drawn += this.drawShoot(`shoot ${i}`, along(stem, at), plant, (side * branchSide) as 1 | -1, grown, 1.35 - 0.75 * at, at, (place) =>
        this.headAt(flowers, 1 + i + place * shoots));
    }

    // What the shoots have no room for stands around the top.
    for (let i = 1 + 2 * shoots; i < flowers.pruned + flowers.buds; i++) {
      const extra = i - 2 * shoots;
      const side = (extra % 2 === 0 ? -branchSide : branchSide) as 1 | -1;
      drawn += this.drawTwig(this.headAt(flowers, i), along(stem, 0.95 - 0.045 * extra), plant, side, this.size * 0.15, this.browningAt(1));
    }

    if (looks.branch !== null) {
      const at = along(stem, 0.54);
      const { part, size } = looks.branch;
      drawn += part === null
        ? this.drawStub(at)
        : this.drawShoot('branch', at, part, branchSide, 0.15 + 0.85 * size, 1.15, 0.54, (place) => this.branchHead(size, place));
    }
    return drawn;
  }

  private drawShoot(
    name: string, from: StemPoint, part: Part, side: 1 | -1, grown: number, reach: number, height: number, headAt: (place: 0 | 1) => Head,
  ): string {
    const { looks, palette, vary } = this;
    const length = this.size * 0.42 * reach * grown * (1 + 0.1 * vary(name));
    if (length < 3) {
      return '';
    }
    const browning = this.browningAt(height);
    const points = followStem(length, -90 + side * (56 + 6 * vary(`${name} angle`)), (at, angle) =>
      (-90 - angle) * 0.022 + side * looks.droop * at * 13, this.shape(part, side));
    let drawn = `<path d="${stemOutline(points, 1.6 + 2.4 * grown)}" fill="${palette.stem(browning)}" stroke="${palette.ink(browning)}" stroke-width=".9"/>`;
    if (part.thornLength !== null) {
      drawn += thorns(palette, points, part.thornLength, browning);
    }

    const lateral = headAt(1);
    const twig = this.drawTwig(lateral, along(points, 0.5), part, side, length * 0.4, browning);
    const inFront = !lateral.cut && lateral.pod > 0.5 && part.podSound;
    if (!inFront) drawn += twig;

    const fallen = clamp(looks.fallenLeafPairs / Math.max(1, looks.leafPairs)) * 3;
    for (let i = 0; i < 3; i++) {
      if (fallen - i > 0.9) {
        continue;
      }
      for (const leafSide of [1, -1] as const) {
        drawn += this.drawLeaf(`${name} leaf ${i} ${leafSide}`, along(points, [0.36, 0.64, 0.9][i]!), part, (38 - i * 7) * Math.sqrt(grown * (this.size / 300)), leafSide, 22, browning, 0, from.y);
      }
    }
    if (inFront) drawn += twig;
    drawn += this.drawHead(headAt(0), points.at(-1)!, part, 0.8);
    if (part.scent !== null) {
      drawn += this.drawScent(points.at(-1)!, part.scent);
    }
    return place(from.x, from.y, 0, `<g class="sway shoot">${drawn}</g>`, name === 'branch' ? ' class="branch"' : '');
  }

  /** A flower on a short stalk of its own. */
  protected drawTwig(head: Head, from: StemPoint, part: Part, side: 1 | -1, length: number, browning: number): string {
    if (head.cut) {
      return this.cutStalk(from, from.angle + side * 30, 0.68);
    }
    if (head.size <= 0) {
      return '';
    }
    const { palette, looks } = this;
    const points = followStem(length, from.angle + side * 30, () => side * looks.droop * 5);
    return place(from.x, from.y, 0,
      `<path d="${stemOutline(points, 1.8)}" fill="${palette.stem(browning)}" stroke="${palette.ink(browning)}" stroke-width=".7"/>`
      + this.drawHead(head, points.at(-1)!, part, 0.68));
  }

  protected drawStub(from: StemPoint): string {
    const side = this.branchSide;
    const points = followStem(11, -90 + side * 50, () => 0);
    const end = points.at(-1)!;
    return place(from.x, from.y, 0, `<path d="${stemOutline(points, 5)}" fill="${this.palette.stem(0.5)}" stroke="${this.palette.ink()}" stroke-width=".9"/>`
      + place(end.x, end.y, end.angle, `<ellipse rx="1.6" ry="2.6" fill="${this.palette.lit(rgb('#d9c39a'))}" stroke="${this.palette.ink(1)}" stroke-width=".7"/>` + this.crystals()), ' class="stub"');
  }

  // The tip of the main stem: the first flower, or the youngest leaves while there is no bud yet.
  protected drawTop(stem: readonly StemPoint[]): string {
    const { looks } = this;
    const top = stem.at(-1)!;
    const head = this.headAt(looks.flowers, 0);
    if (head.cut || head.size > 0) {
      return this.drawHead(head, top, looks.plant, 0.95);
    }
    if (looks.leafPairs === 0) {
      return '';
    }
    const length = 7 + 13 * clamp(looks.leafPairs / 4);
    const browning = this.browningAt(1);
    return this.drawLeaf('tip 1', top, looks.plant, length, 1, 60, browning) + this.drawLeaf('tip -1', top, looks.plant, length, -1, 60, browning);
  }

  // Slots and variation keep the original number. The counts start at the first surviving head.
  protected headAt({ buds, opened, spent, pods, sites }: Flowers, number: number): Head {
    const index = this.slots[number];
    if (index === null) {
      return { cut: true };
    }
    if (index === undefined) {
      return { cut: false, number, onBranch: false, size: 0, open: 0, wilt: 0, pod: 0, turn: 0 };
    }
    return {
      number,
      onBranch: false,
      cut: false,
      size: clamp(buds - index),
      open: clamp(opened - index),
      wilt: clamp(spent - index),
      pod: sites ? Number(sites.ordinary.includes(number)) : clamp(pods - index),
      turn: 9 * this.vary(`head ${number}`),
    };
  }

  // The flowers on the mutated branch are its own and come on top of the plant's, at the plant's pace.
  protected branchHead(size: number, place: number): Head {
    const { buds, opened, spent, pods, sites } = this.looks.flowers;
    const grown = clamp((size - 0.25 - 0.2 * place) * 3);
    const share = (count: number, of: number) => (of > 0 ? clamp((count / of) * 2 - place) : 0);
    return {
      number: place,
      onBranch: true,
      cut: false,
      size: buds > 0 ? grown : 0,
      open: opened > 0 ? clamp((size - 0.45 - 0.2 * place) * 4) : 0,
      wilt: share(spent, opened),
      pod: sites ? Number(sites.branch.includes(place)) : share(pods, opened),
      turn: 9 * this.vary(`branch head ${place}`),
    };
  }

  private crystals(): string {
    const hue = this.looks.plant.sapHue;
    if (hue === null) return '';
    const tint = (light: number) => this.palette.lit(hsl(360 * hue, 0.88, light));
    return `<g class="crystals" stroke="${tint(0.3)}" stroke-width=".55" stroke-linejoin="round">`
      + `<path d="M0 1L2 -3L7 -5L6 0L2 2Z M1 1L6 1L9 4L4 5Z" fill="${tint(0.52)}"/>`
      + `<path d="M1 1L5 -2L11 0L6 3Z" fill="${tint(0.71)}"/>`
      + `<path d="M2 1L6 0L11 0M2 -2L6 -4" fill="none" stroke="${tint(0.96)}" stroke-width="1"/></g>`;
  }

  private cutStalk(at: StemPoint, angle: number, scale: number): string {
    const { palette } = this;
    return place(at.x, at.y, angle, `<g transform="scale(${n(scale)})" stroke="${palette.ink(0.6)}" stroke-width=".7">`
      + `<path d="M-1 2L8 1.3V-1.3L-1 -2Z" fill="${palette.stem(0.5)}"/>`
      + `<ellipse cx="8" rx=".9" ry="1.4" fill="${palette.lit(rgb('#e4cba2'))}"/>`
      + (this.looks.plant.sapHue === null ? '' : place(8, 0, 0, this.crystals())) + '</g>', ' class="cut-stalk"');
  }

  protected drawHead(head: Head, at: StemPoint, part: Part, scale: number, petals?: number, small = false): string {
    if (head.cut) {
      return this.cutStalk(at, at.angle, scale);
    }
    if (head.size <= 0) {
      return '';
    }
    const { palette } = this;
    const browning = this.browningAt(1);
    const upright = at.angle + 90;
    const identity = head.onBranch ? ` data-branch-head="${head.number}"` : ` data-head="${head.number}"`;
    if (head.pod > 0.5) {
      const shell = pod(palette, 10 * scale * (0.5 + 0.5 * head.pod), browning);
      const motion = part.podSound === 'popping' ? 'popping' : 'rattling';
      const content = part.podSound ? `<g class="dry-pod ${motion}"><circle cy="-8" r="12" fill="transparent"/>${shell}</g>` : shell;
      return place(at.x, at.y, upright, content, ` class="head"${identity} data-pod="true"`);
    }
    if (head.open <= 0) {
      return place(at.x, at.y, upright, bud(palette, part, 8.5 * scale * (0.35 + 0.65 * head.size), browning), ` class="head"${identity}`);
    }
    const wilt = Math.max(head.wilt, browning, head.pod > 0 ? 0.8 : 0);
    if (part.moonBloom?.isOpen === false && wilt <= 0.5 && head.pod === 0) {
      return place(at.x, at.y, upright, bud(palette, part, 13 * scale, browning), ` class="head moon-closed"${identity}`);
    }
    const radius = 27 * scale * (0.4 + 0.6 * head.open) * (1 - 0.3 * wilt) * (1 - head.pod);
    if (small && petals === 5 && part.petalForm === 'single' && !part.iridescence && !part.mimicry) {
      // At garden scale individual veins and anthers are subpixel. Keep the
      // five lobes, a lit rim and a contrasting centre in one local frame.
      const colour = palette.petal(part.flowerColour, wilt);
      const rim = palette.lit(mix(colour, rgb('#fff8cd'), .52));
      return `<g class="head${wilt > .5 ? ' spent' : ''}"${identity} transform="translate(${n(at.x)} ${n(at.y)}) rotate(${n(upright * .6 + head.turn)}) scale(${n(radius / 10)})">`
        + `<path d="M-3 -4C-6 -12 6 -12 3 -4C11 -8 13 2 5 2C11 8 2 12 0 5C-2 12 -11 8 -5 2C-13 2 -11 -8 -3 -4Z" fill="${palette.lit(colour)}" stroke="${palette.ink(wilt)}" stroke-width=".8"/>`
        + `<circle r="3.2" fill="${palette.lit(mix(colour, rgb('#732b0d'), .66))}" stroke="${rim}" stroke-width="1.6"/></g>`;
    }
    return place(at.x, at.y, upright * 0.6 + head.turn, `<g transform="scale(1 .84)">${flower(palette, part, radius, wilt, petals)}</g>`, ` class="head${wilt > 0.5 ? ' spent' : ''}"${identity}`);
  }

  protected drawScent(at: StemPoint, strength: number): string {
    const colour = css(mix(rgb('#cdbfe8'), rgb('#ffffff'), 0.3));
    let curls = '';
    for (let i = 0; i < 3; i++) {
      const x = at.x + (i - 1) * 15;
      const y = at.y - 32 - (i % 2) * 9;
      curls += `<path d="M${n(x)} ${n(y)}c-9 -9 9 -15 0 -25c-7 -9 5 -17 9 -10c2 5 -5 6 -5 2"/>`;
    }
    return `<g class="scent" fill="none" stroke="${colour}" stroke-width="1.5" stroke-linecap="round" opacity="${(0.35 + 0.5 * strength).toFixed(2)}">${curls}</g>`;
  }
}

export type Head = { cut: true } | {
  /** The mutated branch has its own heads, outside the pruning count. */
  onBranch: boolean;
  number: number;
  cut: false;
  size: number;
  open: number;
  wilt: number;
  pod: number;
  /** In degrees. */
  turn: number;
};
