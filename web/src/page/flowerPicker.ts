import type { PlantPicture } from '../drawing/picture';
import type { Flower, Plant } from './api';
import { eligible, flowerName, keyOf, pollenLink, withinReach, type Target } from './flowers';
import { make, setText } from './html';

function flowerOf(head: SVGGElement): Flower {
  return { isOnBranch: head.dataset.branchHead !== undefined, number: Number(head.dataset.branchHead ?? head.dataset.head) };
}

/** One control shared by the live plant and pollen form. The SVG is replaced
 * during growth, so keep identities rather than references to painted heads. */
export class FlowerPicker {
  readonly list = make('select', { id: 'flower-choice' });
  private readonly nearby = make('div', { class: 'nearby', role: 'group', 'aria-label': 'Nearby flowers', hidden: true });
  private readonly report = make('p', { role: 'status', class: 'only-spoken' });
  private readonly link = make('a', {}, 'Choose pollen');
  readonly element = make('section', { class: 'flower-picker' },
    make('label', { for: this.list.id }, 'Inspect a flower'), this.list, this.nearby, this.report, this.link);
  private plant!: Plant;
  private options = new Map<string, Target>();
  private selection?: Target;
  private signature = '';

  constructor(private readonly picture: PlantPicture, private readonly onRecipient?: (target?: Target) => void) {
    if (onRecipient) this.element.querySelector('label')!.textContent = 'Which flower gets the pollen?';
    this.list.addEventListener('change', () => this.choose(this.options.get(this.list.value)));
    picture.element.addEventListener('click', event => {
      if (event.cancelBubble) return; // Dry pods handle their own taps.
      const heads = this.heads().flatMap(head => {
        const rect = head.getBoundingClientRect();
        if (!withinReach(rect, event.clientX, event.clientY)) return [];
        const distance = Math.hypot(event.clientX - rect.x - rect.width / 2, event.clientY - rect.y - rect.height / 2);
        return [{ head, distance }];
      }).sort((a, b) => a.distance - b.distance);
      if (!heads.length) return;
      event.stopPropagation();
      // A new head may have appeared partway through a growth animation.
      if (heads.some(({ head }) => !this.options.has(keyOf(flowerOf(head))))) this.sync();
      const matches = heads.map(({ head }) => this.options.get(keyOf(flowerOf(head)))!);
      if (matches.length === 1) {
        this.choose(matches[0]);
      } else {
        this.choose(undefined);
        this.link.hidden = true;
        this.showNearby(matches, 0);
        return;
      }
      this.element.scrollIntoView({ block: 'nearest' });
    });
    picture.onRedraw = settled => {
      if (settled) this.sync();
      else this.highlight();
    };
  }

  // Keep the nearest candidates in reach without discarding any overlap.
  private showNearby(matches: Target[], first: number): void {
    const limit = 4;
    const next = Math.min(matches.length, first + limit);
    const title = matches.length <= limit ? 'Which nearby flower?'
      : `Nearest flowers · ${first + 1}–${next} of ${matches.length}`;
    const choices = matches.slice(first, next).map(f => make('button', {
      type: 'button',
      onfocus: () => this.highlight(f),
      onmouseenter: () => this.highlight(f),
      onblur: () => this.highlight(),
      onmouseleave: () => this.highlight(),
      onclick: () => {
        this.choose(f);
        this.list.focus({ preventScroll: true });
      },
    }, this.description(f)));
    this.nearby.hidden = false;
    this.nearby.replaceChildren(make('p', {}, title), ...choices);
    if (matches.length > limit) {
      const step = (label: string, index: number) => make('button', {
        type: 'button', disabled: index < 0 || index >= matches.length,
        onclick: () => this.showNearby(matches, index),
      }, label);
      this.nearby.append(make('div', { class: 'flower-pages' },
        step('Previous', first - limit), step('Next', next)));
    }
    choices[0]?.focus({ preventScroll: true });
    this.nearby.scrollIntoView({ block: 'nearest' });
  }

  show(plant: Plant, looks = plant.looks): void {
    this.plant = plant;
    this.picture.show(looks, plant.id, plant.weather);
    this.sync();
  }

  private heads(): SVGGElement[] {
    return [...this.picture.element.querySelectorAll<SVGGElement>('.head[data-head], .head[data-branch-head]')]
      .filter(head => !head.closest('.falling'));
  }

  private sync(): void {
    const { id, flowering, openFlowers } = this.plant;
    const options = new Map<string, Target>();
    for (const f of [...this.heads().map(flowerOf), ...openFlowers.forPollen]) {
      options.set(keyOf(f), { ...f, id, flowering });
    }
    const sorted = [...options.values()].sort((a, b) => Number(a.isOnBranch) - Number(b.isOnBranch) || a.number - b.number);
    const labels = sorted.map(f => this.description(f));
    const signature = JSON.stringify([id, flowering, labels]);
    if (signature === this.signature) {
      this.highlight();
      return;
    }
    this.signature = signature;
    this.options = options;
    this.element.hidden = !options.size;
    this.list.replaceChildren(make('option', { value: '' }, 'Tap a flower or choose here'),
      ...sorted.map((f, i) => make('option', { value: keyOf(f) }, labels[i]!)));
    const old = this.selection;
    this.choose(old?.id === id && old.flowering === flowering ? options.get(keyOf(old)) : undefined);
    if (old && !this.selection) setText(this.report, 'That flower is no longer here.');
  }

  private description(f: Target): string {
    const pod = this.plant.pods.some(p => p.flowering === f.flowering && p.flower && keyOf(p.flower) === keyOf(f));
    return flowerName(f) + (eligible(this.plant, f) ? ' · Ready for pollen' : pod ? ' · Has a pod' : ' · Cannot receive pollen');
  }

  choose(target?: Target): void {
    this.nearby.hidden = true;
    this.nearby.replaceChildren();
    this.selection = target;
    this.list.value = target ? keyOf(target) : '';
    const recipient = target && eligible(this.plant, target) ? target : undefined;
    this.link.hidden = !!this.onRecipient || !this.plant.openFlowers.forPollen.length || (!!target && !recipient);
    setText(this.link, recipient ? 'Choose pollen for ' + flowerName(recipient).toLowerCase() : 'Put pollen on it');
    if (!this.link.hidden) this.link.href = recipient ? pollenLink(recipient) : '#pollen-' + this.plant.id;
    else this.link.removeAttribute('href');
    setText(this.report, target ? this.description(target) : '');
    this.highlight();
    this.onRecipient?.(recipient);
  }

  private highlight(f = this.selection): void {
    const svg = this.picture.element;
    svg.querySelector('.selected-flower')?.classList.remove('selected-flower');
    if (f) svg.querySelector(`.head[data-${f.isOnBranch ? 'branch-' : ''}head="${f.number}"]`)?.classList.add('selected-flower');
  }
}
