import { mix, rgb } from './colour';
import type { Bush, Part } from './looks';
import { along, clamp, dot, followStem, place, stemOutline, thorns, type StemPoint } from './organs';
import { StemDrawing, type Head } from './stem';

/** Where each stem leaves the ground, in degrees, and how long it is. A new one never moves the others. */
const stems = [[-92, 1], [-70, 0.93], [-114, 0.9], [-56, 0.76], [-125, 0.74], [-80, 0.86], [-103, 0.88], [-62, 0.8], [-119, 0.79]] as const;
const firstStems = 5; // as many as there are at its first flower
const twigPlaces = [[0.44, 1], [0.62, -1], [0.8, 1]] as const;
const headsPerStem = 1 + twigPlaces.length;
const mostPairs = 7;

const red = rgb('#b5402c');
const gold = rgb('#dd9434');

/** A bush of several woody stems (ADR 0037, Decision 7). It turns red and gold in autumn and is bare while it rests. */
export class BushDrawing extends StemDrawing {
  protected override readonly hasPlainLeaves = true;
  private readonly bush: Bush = this.looks.bush!;
  /** How many of its leaves have dropped. They fall here and there, not from the lowest up. */
  private readonly fallen = this.looks.leafPairs > 0 ? this.looks.fallenLeafPairs / this.looks.leafPairs : 0;
  private readonly wood = clamp((this.bush.stems - 1) / 3);
  private winterBuds = '';
  /** How high the twig being drawn starts, as leaves rest on the soil. */
  private base = 0;

  override draw(): string {
    const { bush } = this;
    const count = Math.min(stems.length, Math.ceil(bush.stems));
    let drawn = '';
    for (let i = count - 1; i >= 0; i--) {
      drawn += this.drawStem(i, clamp(bush.stems - i));
    }
    return `<g class="sway">${drawn}</g>`;
  }

  private drawStem(index: number, grown: number): string {
    const { looks, palette, size, vary, wood } = this;
    const name = `stem ${index}`;
    const [angle, share] = stems[index]!;
    const length = size * share * (index === 0 ? 1 : 0.25 + 0.75 * grown) * (1 + 0.04 * vary(name));
    const side = angle < -90 ? -1 : 1;
    const stem = followStem(length, angle + 4 * vary(`${name} angle`), (at, now) =>
      (-90 - now) * 0.018 + 1.1 * vary(`${name} bend ${Math.floor(at * 4)}`) + side * looks.droop * at * at * 5, this.shape(looks.plant, side, true));
    const thickness = (2 + 5 * (size / 300) ** 1.2) * (0.8 + 0.03 * this.bush.stems) * (0.45 + 0.55 * grown);

    this.winterBuds = '';
    const browning = this.browningAt(0.5);
    let drawn = `<path d="${stemOutline(stem, thickness)}" fill="${palette.bark(wood * grown, browning)}" stroke="${palette.ink(Math.max(wood, browning))}" stroke-width="1" stroke-linejoin="round"/>`;
    if (index === 0) {
      drawn += this.drawSeedLeaves(stem);
    }

    // The lower part of an old stem is bare wood.
    const pairs = Math.min(mostPairs, looks.leafPairs * 0.6) * grown;
    const from = 0.1 + 0.22 * wood;
    for (let i = 0; i < pairs; i++) {
      drawn += this.drawPairAt(`${name} pair ${i}`, along(stem, from + ((0.97 - from) * i) / Math.max(1.4, pairs)), looks.plant, clamp(pairs - i, 0.15) ** 0.7, 1);
    }

    twigPlaces.forEach(([at, twigSide], i) => {
      const twig = clamp(looks.sideShoots / 2.2 - i) * grown;
      drawn += this.drawBushTwig(`${name} twig ${i}`, along(stem, at), looks.plant, (index % 2 === 0 ? twigSide : -twigSide) as 1 | -1, length * 0.34 * twig, twig, [
        this.headAt(looks.flowers, headNumber(index, i + 1)),
      ]);
    });
    if (index === 0) {
      drawn += this.drawMutation(stem, length);
    }

    const top = stem.at(-1)!;
    const tip = this.headAt(looks.flowers, headNumber(index, 0));
    if (tip.cut || tip.size > 0) {
      drawn += this.drawHead(tip, top, looks.plant, 0.56);
    } else if (looks.leafPairs > 0) {
      drawn += this.drawPairAt(`${name} tip`, top, looks.plant, 0.6 * grown, 1, 48);
    }
    drawn += this.drawMoreHeads(index, stem);

    if (looks.plant.scent !== null && index < 3) {
      drawn += this.drawScent(top, looks.plant.scent);
    }
    return place(this.stemBase(index), 0, 0, `<g class="sway shoot">${drawn}${this.drawWinterBuds()}</g>`);
  }

  private stemBase = (index: number): number => (stems[index]![0] + 90) * 0.2 * clamp(this.size / 250);

  /** Two leaves on a stem or twig, or the winter buds in their place once they have dropped. */
  private drawPairAt(name: string, at: StemPoint, part: Part, grown: number, scale: number, rise = 24): string {
    const { bush, vary } = this;
    const length = (11 + 14 * (this.size / 300) ** 0.6) * scale * grown;
    let drawn = '';
    for (const side of [1, -1] as const) {
      const leafName = `${name} ${side}`;
      const isGone = this.fallen >= 1 || (vary(`${leafName} falls`) + 1) / 2 < this.fallen;
      if (isGone || bush.leafSize < 0.15) {
        this.winterBuds += dot(at.x + side * 1.6, at.y, 1.7);
        continue;
      }
      // Each leaf turns in its own time, some red and some gold.
      const turned = clamp(bush.autumn * 3 - 1 - vary(`${leafName} turns`));
      const palette = turned > 0 ? this.palette.turned(mix(red, gold, clamp(0.5 + 0.9 * vary(`${leafName} colour`))), turned) : this.palette;
      drawn += this.drawLeaf(leafName, at, part, length * bush.leafSize * (1 + 0.12 * vary(leafName)), side, rise, this.browningAt(0.6), 0, this.base, palette);
    }
    return drawn;
  }

  private drawBushTwig(name: string, from: StemPoint, part: Part, side: 1 | -1, length: number, grown: number, heads: Head[]): string {
    if (length < 3) {
      return '';
    }
    const { looks, palette, vary, wood } = this;
    const browning = this.browningAt(0.7);
    // A twig that points outwards stays closer to its stem, so that the bush doesn't grow too wide for its picture.
    const outwards = Math.max(0, side * (from.angle + 90));
    const points = followStem(length * (1 - outwards * 0.006), from.angle + side * (36 - outwards * 0.55 + 8 * vary(`${name} angle`)), (at, now) =>
      (-90 - now) * 0.02 + side * looks.droop * at * 8, this.shape(part, side));

    // Its own winter buds have to be placed where it is, and then drawn with those of the stem.
    const outer = this.winterBuds;
    this.winterBuds = '';
    this.base = from.y;
    let drawn = `<path d="${stemOutline(points, 1.4 + 1.6 * grown)}" fill="${palette.bark(wood * 0.8, browning)}" stroke="${palette.ink(Math.max(wood, browning))}" stroke-width=".9"/>`;
    if (part.thornLength !== null) {
      drawn += thorns(palette, points, part.thornLength * 0.5, browning);
    }
    for (const at of [0.4, 0.68, 0.94]) {
      drawn += this.drawPairAt(`${name} pair ${at}`, along(points, at), part, grown, 0.82);
    }
    heads.forEach((head, i) => {
      drawn += i === 0 ? this.drawHead(head, points.at(-1)!, part, 0.48) : this.drawTwig(head, along(points, 0.5), part, side, 14, browning);
    });
    drawn += this.drawWinterBuds();
    this.winterBuds = outer;
    this.base = 0;
    return place(from.x, from.y, 0, drawn);
  }

  private drawWinterBuds(): string {
    return this.winterBuds === '' ? '' : `<path class="winter-buds" d="${this.winterBuds}" fill="${this.palette.lit(rgb('#a5532f'))}" stroke="${this.palette.ink(1)}" stroke-width=".5"/>`;
  }

  // On the tallest stem, longer than the other twigs, so that it is found again every year.
  private drawMutation(stem: readonly StemPoint[], length: number): string {
    const { branch } = this.looks;
    if (branch === null) {
      return '';
    }
    const at = along(stem, 0.53);
    if (branch.part === null) {
      return this.drawStub(at);
    }
    const grown = 0.15 + 0.85 * branch.size;
    const twig = this.drawBushTwig('branch', at, branch.part, this.branchSide, length * 0.44 * grown, grown, [
      this.branchHead(branch.size, 0), this.branchHead(branch.size, 1),
    ]);
    return `<g class="branch">${twig}</g>`;
  }

  // What the tips have no room for stands on short stalks near the top of the first stems.
  private drawMoreHeads(index: number, stem: readonly StemPoint[]): string {
    const { looks } = this;
    const room = Math.max(firstStems, Math.min(stems.length, Math.ceil(this.bush.stems))) * headsPerStem;
    let drawn = '';
    for (let number = room + index; index < firstStems && number < looks.flowers.pruned + looks.flowers.buds; number += firstStems) {
      const row = Math.floor((number - room) / firstStems);
      drawn += this.drawTwig(this.headAt(looks.flowers, number), along(stem, 0.9 - 0.09 * row), looks.plant, row % 2 === 0 ? 1 : -1, 22, this.browningAt(1));
    }
    return drawn;
  }
}

/** Which flower stands on a tip: those of the first stems open before those of later ones, tips before twigs. */
const headNumber = (stem: number, tip: number): number =>
  stem < firstStems ? tip * firstStems + stem : firstStems * headsPerStem + (stem - firstStems) * headsPerStem + tip;
