import { describePacket } from '../drawing/describe';
import { PlantPicture } from '../drawing/picture';
import { api, RefusedError, SignedOutError, type BredSeeds, type Seed } from './api';
import { renaming } from './crosses';
import { make, moveTo, once, type View } from './html';
import { belowKind, latin } from './kind';
import { back } from './past';
import { describeOrigin, describeSapling, describeSeed, describeShelfTime, heightRange } from './words';

/** The id of a packet's heading. The same seed can be there twice, once to plant and once to take. */
export const headingId = (seed: Seed, tag: 'form' | 'article'): string => `${tag}-${seed.code}`;

/** A seed's packet: its picture, names and what to expect (SPEC §6.5), with whatever can be done with it. */
export function packet(seed: Seed, tag: 'form' | 'article', attributes: Parameters<typeof make>[1], ...more: (Node | string)[]): HTMLElement {
  const picture = new PlantPicture();
  picture.show(seed.packet.looks, seed.code);
  picture.describeAs(describePacket(seed.packet.looks, heightRange(seed.packet.growsToCm)));
  return make(tag, { ...attributes, class: 'packet' },
    make('div', { class: 'packet-front' }, picture.element),
    make('div', { class: 'packet-back' },
      make('div', {}, make('h3', { id: headingId(seed, tag) }, seed.name), latin(seed.latinName)),
      make('p', {}, describeSeed(seed)),
      ...more));
}

/** What the season brings and what comes next (phase 2, R26 to R28). It keeps itself up to date when a seed is taken. */
export function seasonPart(seeds: readonly Seed[], hasPlace: boolean, onTaken: (seeds: Seed[]) => void, onSignedOut: () => void): HTMLElement {
  const status = make('p', { role: 'status', class: 'status' });
  const packets = make('div');
  const show = (all: readonly Seed[]): void => {
    const now = new Date();
    const seasonal = all.filter(({ season }) => season !== null);
    const next = seasonal.filter(({ comesOn }) => comesOn !== null).sort((one, other) => one.comesOn!.localeCompare(other.comesOn!))[0];
    packets.replaceChildren(
      ...seasonal.filter(({ isOnShelf }) => isOnShelf).map((seed) => {
        const button: HTMLButtonElement = make('button', { type: 'button', 'aria-describedby': headingId(seed, 'article'), onclick: () => void once(button, () => take(seed)) }, 'Take a seed');
        return packet(seed, 'article', {}, make('p', {}, describeShelfTime(seed, now)), seed.isTaken ? '' : button);
      }),
      next === undefined ? '' : make('p', { class: 'next-seed' }, `Next is ${next.name}, `, latin(next.latinName), `. ${describeShelfTime(next, now)}`));
  };

  async function take(seed: Seed): Promise<void> {
    status.textContent = '';
    status.removeAttribute('data-is-problem');
    try {
      const all = await api.takeSeed(seed.code);
      show(all);
      status.textContent = `${seed.name} is in your drawer. It keeps for as long as you like.`;
      onTaken(all);
      moveTo(heading); // the button that was used is gone
    } catch (error) {
      if (error instanceof SignedOutError) {
        onSignedOut();
        return;
      }
      status.toggleAttribute('data-is-problem', true);
      status.textContent = error instanceof RefusedError ? error.message : "Can't reach the arboretum. Try again.";
    }
  }

  const heading = make('h2', {}, 'This season');
  show(seeds);
  return make('section', { class: 'seeds' }, heading, status, packets,
    hasPlace ? '' : make('p', {}, 'These are the seasons north of the equator. ', make('a', { href: '#place' }, 'Set your place'), ' to have your own.'));
}

/** The whole shelf, to look at while a plant is alive too. */
export function shelfView(seeds: readonly Seed[], bred: readonly BredSeeds[], hasPlace: boolean, onSignedOut: () => void): View {
  const drawer = make('section', { class: 'seeds' });
  const showDrawer = (all: readonly Seed[]): void => {
    const kept = all.filter(({ inDrawer }) => inDrawer > 0);
    drawer.replaceChildren(make('h2', {}, 'Your drawer'), kept.length + bred.length === 0
      ? make('p', {}, 'It is empty. Seeds you take or breed are kept here until you plant them.')
      : make('ul', { class: 'drawer' }, ...bred.map(({ origin, inDrawer }) =>
        make('li', {}, origin.kind.name, ', ', belowKind(origin.kind), inDrawer === 1 ? '. ' : `, ${inDrawer} seeds. `, describeOrigin(origin),
          bred.find((other) => other.origin.kind.cross?.id === origin.kind.cross?.id)?.origin === origin ? renaming(origin.kind, onSignedOut) : '')),
      ...kept.map((seed) =>
        make('li', {}, `${seed.name}, `, latin(seed.latinName), seed.inDrawer === 1 ? '' : `, ${seed.inDrawer} seeds`))),
    kept.length + bred.length === 0 ? '' : make('p', {}, 'To plant one, choose a free place in the ', make('a', { href: '#garden' }, 'garden'), '.'));
  };
  showDrawer(seeds);
  return {
    element: make('main', { class: 'reading-page' }, back(), make('h1', {}, 'Seed shelf'),
      seasonPart(seeds, hasPlace, showDrawer, onSignedOut),
      drawer,
      make('section', { class: 'seeds' }, make('h2', {}, 'Always there'),
        ...seeds.filter(({ season }) => season === null).map((seed) => packet(seed, 'article', {}, ...(seed.sapling === null ? [] : [make('p', {}, describeSapling(seed, new Date()))]))))),
  };
}
