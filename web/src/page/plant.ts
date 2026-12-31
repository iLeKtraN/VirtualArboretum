import { describe } from '../drawing/describe';
import { PlantPicture } from '../drawing/picture';
import { api, newRequestId, RefusedError, SignedOutError, UnreachableError, type CareAction, type Meter, type Plant, type Pod, type Spot } from './api';
import { nameNew } from './crosses';
import { askName, askSeeds, confirmClear, confirmCut, confirmTakeOut } from './dialogs';
import { FlowerPicker } from './flowerPicker';
import { resultsSince } from './guesses';
import { go, make, moveTo, setText, setTitle, type View } from './html';
import { kindOf } from './kind';
import { liveLooks } from './liveLooks';
import { noteLook, type LookedBefore } from './lastLook';
import { More, weatherCredits } from './more';
import { podsPart, unopened } from './pods';
import { loadLife, Replay } from './replay';
import { gardenLongitude, sunTurn, tracksSun } from './sun';
import { canIdentify, careDone, count, describeCondition, describeFrost, describeMeter, describeNeed, describePlace, describeStage, describeWeather, describeWinter, formatTime, labelOf, pastDay } from './words';

const refreshMs = 60_000;

/** One plant in the garden and its care (SPEC §7.2 to §7.4). It keeps itself up to date until it is closed. */
export class PlantView implements View {
  readonly element = make('main', { class: 'plant' });

  private readonly picture = new PlantPicture(true);
  private readonly flowers = new FlowerPicker(this.picture);
  private readonly pictureWords = make('p', { id: 'picture-words', class: 'only-spoken' });
  private readonly plate = make('button', { type: 'button', class: 'plate', 'aria-label': 'Touch the plant', 'aria-describedby': 'picture-words', onclick: () => void this.touch() }, this.picture.element);
  private readonly name = make('h1');
  private readonly kind = make('p', { class: 'kind' });
  private readonly identify = make('button', { type: 'button', onclick: () => void this.identifyCross() }, 'Identify');
  private readonly identifying = make('div', { class: 'identify' },
    make('p', {}, 'An insect made this cross, and one of its parents is unknown. Identify it to compare it with the plants you know, and to give it a name.'), this.identify);
  private readonly summary = make('p', { class: 'summary' });
  private readonly moon = make('p', { class: 'moon-note' });
  private readonly tapPods = make('button', { type: 'button', class: 'quiet', onclick: () => this.picture.tapPods() }, 'Tap dry pods');
  private hexagon: string | null = null;
  private longitude: number | null = null;
  private readonly condition = make('p', { class: 'condition' });
  private readonly status = make('p', { class: 'status', role: 'status' });
  private readonly water = new MeterRow('Water', 'water', 'Too wet', () => void this.care('water'));
  private readonly food = new MeterRow('Food', 'food', 'Too much food', () => void this.care('feed'), 'Feed');
  private readonly pruneFlowers = make('button', { type: 'button', onclick: () => void this.care('prune_spent_flowers') }, 'Prune spent flowers');
  private readonly trim = make('button', { type: 'button', onclick: () => void this.care('prune_damage') }, 'Trim damaged growth');
  private readonly cut = make('button', { type: 'button', onclick: () => void this.cutBranch() }, 'Cut the mutated branch');
  private readonly pruneAnyway = make('details', {},
    make('summary', {}, 'Prune anyway'),
    make('p', {}, 'There is nothing that needs pruning. This cuts healthy growth, which weakens the plant and makes it smaller for good.'),
    make('button', { type: 'button', onclick: () => void this.care('prune_damage', 'Cut some healthy growth.') }, 'Cut healthy growth'));
  private readonly discoveries = make('ul');
  private readonly discoveriesPart = make('section', { class: 'discoveries' }, make('h2', {}, 'Discoveries'), this.discoveries);
  private readonly pods = make('section', { class: 'pods' });
  private shownPods = '';
  private readonly caring = make('section', { class: 'care', 'aria-label': 'Care' },
    this.water.element, this.food.element,
    make('div', { class: 'pruning' }, this.pruneFlowers, this.trim, this.cut), this.pruneAnyway);
  private readonly frost = make('p', { class: 'frost', role: 'status' });
  private readonly spot = make('p');
  private readonly winter = make('p');
  private readonly move = make('button', { type: 'button', onclick: () => void this.moveTo(this.plant.spot === 'outdoors' ? 'greenhouse' : 'outdoors') });
  private readonly setPlace = make('a', { href: '#place' }, 'Set your place to move it outdoors');
  private readonly choosePlace = make('a', {}, 'Choose its place');
  private readonly weatherSource = make('div', { class: 'credits' });
  private readonly standing = make('section', { class: 'standing', 'aria-label': 'Where it is' },
    this.frost, this.spot, this.winter, this.move, this.setPlace, this.choosePlace, this.weatherSource);
  private hasPlace = false;
  private readonly journalLink = make('a', {}, 'Journal');
  private readonly familyLink = make('a', {}, 'Family');
  private readonly more: More;
  private readonly clearPlace = make('button', { type: 'button', class: 'main-action', onclick: () => void this.clear() }, 'Clear its place');
  private readonly takeOut = make('button', { type: 'button', class: 'quiet', onclick: () => void this.clear() }, 'Take it out of the garden');
  private readonly stage = make('div', { class: 'stage' }, this.plate, this.pictureWords);
  private readonly lookingBack = make('div', { class: 'looking-back' });

  isDark = false;
  private isClosed = false;
  private isBusy = false;
  private isReachable = true;
  /** Requests that may or may not have arrived. Trying again uses the same id. */
  private readonly unanswered = new Map<CareAction, string>();
  private readonly timer = window.setInterval(() => void this.refresh(), refreshMs);
  private readonly onVisible = () => void this.refresh();

  constructor(private plant: Plant, private readonly onSignedOut: () => void) {
    document.addEventListener('visibilitychange', this.onVisible);
    this.more = new More(onSignedOut, (error) => this.fail(error), make('a', { href: '#garden' }, 'Garden'), this.journalLink, this.familyLink);
    this.layOut(plant);
    this.show(plant);
    void this.more.countUnread();
    void this.askForPlace();
  }

  close(): void {
    this.isClosed = true;
    clearInterval(this.timer);
    document.removeEventListener('visibilitychange', this.onVisible);
  }

  private draw(plant: Plant): void {
    const looks = liveLooks(plant);
    if (tracksSun(plant)) {
      if (this.longitude !== null) {
        looks.sunTurn = sunTurn(plant.seenAt, this.longitude);
      } else if (this.hexagon) {
        void gardenLongitude(this.hexagon).then((longitude) => {
          if (longitude !== null && this.plant === plant && !this.isClosed) {
            this.longitude = longitude;
            this.draw(plant);
          }
        });
      }
    }
    this.flowers.show(plant, looks);
    this.pictureWords.textContent = describe(looks, plant.weather);
    const { plant: main, branch, flowers } = looks;
    this.tapPods.hidden = !(main.podSound && flowers.sites?.ordinary.length || branch?.part?.podSound && flowers.sites?.branch.length);
    const waits = main.moonBloom?.isOpen === false;
    const branchWaits = branch?.part?.moonBloom?.isOpen === false;
    this.moon.hidden = plant.stage !== 'flowering' || !(waits || branchWaits);
    this.moon.textContent = waits && branchWaits ? 'All flowers are waiting for the full moon.'
      : waits ? 'The main flowers are waiting for the full moon.' : 'The branch flowers are waiting for the full moon.';
  }

  private show(plant: Plant): void {
    if (this.isClosed) {
      return; // an answer that came too late
    }
    this.plant = plant;
    this.isReachable = true;

    const place = document.activeElement;
    const now = new Date();
    this.draw(plant);
    this.isDark = !plant.looks.isDaylight;
    document.documentElement.toggleAttribute('data-night', this.isDark);
    this.name.textContent = labelOf(plant);
    setTitle(labelOf(plant));
    this.kind.replaceChildren(...kindOf(plant));
    this.kind.hidden = this.kind.childNodes.length === 0;
    this.identifying.hidden = !canIdentify(plant);
    this.summary.textContent = describeStage(plant, now);
    setText(this.condition, describeCondition(plant));
    this.condition.dataset.condition = plant.condition;
    this.water.show(plant.water, now);
    this.food.show(plant.food, now);
    this.pruneFlowers.hidden = !plant.canPrune.spentFlowers;
    this.trim.hidden = !plant.canPrune.damagedGrowth;
    this.cut.hidden = !plant.canPrune.branch;
    this.pruneAnyway.hidden = plant.canPrune.spentFlowers || plant.canPrune.damagedGrowth;
    this.discoveries.replaceChildren(...plant.discoveries.map((found) => make('li', {}, found.name)));
    this.discoveriesPart.hidden = plant.discoveries.length === 0;
    this.caring.hidden = plant.condition === 'dead' || plant.rest !== null || plant.winter?.isAsleep === true;
    this.clearPlace.hidden = plant.condition !== 'dead';
    this.takeOut.hidden = plant.condition === 'dead';
    this.showPods(plant);
    this.showSpot(plant, now);
    this.enable();
    if (place !== null && this.element.contains(place) && !place.checkVisibility()) {
      moveTo(this.condition); // what was just used is no longer offered
    }

    const lookedBefore = document.hidden ? null : noteLook(plant.id, plant.seenAt);
    if (lookedBefore !== null) {
      void this.offerLookBack(plant, lookedBefore);
    }
  }

  private layOut(plant: Plant): void {
    this.stage.replaceChildren(this.plate, this.pictureWords);
    this.journalLink.href = `#plant-${plant.id}`;
    this.familyLink.href = `#family-${plant.id}`;
    this.choosePlace.href = `#move-${plant.id}`;
    this.element.replaceChildren(
      this.stage,
      make('div', { class: 'tending' },
        make('header', {}, this.name, make('button', { type: 'button', class: 'quiet', onclick: () => void this.rename() }, 'Rename')),
        this.kind, this.summary, this.status, this.flowers.element, this.moon, this.tapPods, this.identifying, this.lookingBack, this.condition, this.clearPlace, this.standing, this.caring, this.pods, this.discoveriesPart, this.takeOut,
        this.more.element));
  }

  private async refresh(): Promise<void> {
    if (document.hidden || this.isBusy) {
      return;
    }
    await this.run(async () => {
      this.show(await api.getPlant(this.plant.id));
      this.unanswered.clear(); // what is on show now says whether they counted
      if (this.status.dataset.isProblem !== undefined) {
        this.say('');
      }
    });
    await this.more.countUnread();
  }

  private showSpot(plant: Plant, now: Date): void {
    const isDead = plant.condition === 'dead';
    setText(this.frost, describeFrost(plant, now));
    this.frost.hidden = plant.frostAt === null;
    this.spot.textContent = isDead ? `It stood ${plant.spot === 'outdoors' ? 'outdoors' : 'in the greenhouse'}.`
      : `${describePlace(plant.spot, plant.number)}.${plant.weather ? ` ${describeWeather(plant.weather)}.` : ''}`;
    this.winter.textContent = describeWinter(plant);
    this.winter.hidden = this.winter.textContent === '';
    this.weatherSource.replaceChildren(isDead || plant.weather === null ? '' : weatherCredits(plant.weather.isReal));
    this.move.textContent = plant.spot === 'outdoors' ? 'Move into the greenhouse' : 'Move outdoors';
    this.move.classList.toggle('main-action', plant.frostAt !== null);
    this.move.hidden = isDead || (plant.spot === 'greenhouse' && !this.hasPlace);
    this.setPlace.hidden = isDead || !this.move.hidden;
    this.choosePlace.hidden = isDead;
  }

  private showPods(plant: Plant): void {
    // Only when something changed, so that the keyboard's place isn't lost every minute.
    const now = JSON.stringify([plant.pods, plant.flowering, plant.openFlowers, plant.rejectsOwnPollen, plant.condition === 'dead']);
    if (now === this.shownPods) {
      return;
    }
    this.shownPods = now;
    const parts = podsPart(plant, this.pods.querySelector('details')?.open === true, (pod) => void this.openPod(pod));
    this.pods.replaceChildren(...parts);
    this.pods.hidden = parts.length === 0;
  }

  private async openPod(pod: Pod): Promise<void> {
    const seeds = this.isReachable ? await askSeeds(pod.kept) : null;
    if (seeds === null || seeds.length === 0) {
      return;
    }
    await this.run(async () => {
      this.show(await api.keepSeeds(this.plant.id, pod.id, seeds));
      this.say(`${count(seeds.length, 'seed')} went into your drawer. Plant ${seeds.length === 1 ? 'it' : 'them'} from any free place.`);
      moveTo(this.status);
    });
  }

  private async identifyCross(): Promise<void> {
    if (!this.isReachable) {
      return;
    }
    await this.run(async () => {
      const { newCross, plant } = await api.identify(this.plant.id);
      const parents = plant.kind?.cross?.parents.join(' and ');
      const words = newCross === null ? 'It was identified before.' : `Its parents are ${parents}. ${await nameNew(newCross, 'You identified a new cross', `Its parents are ${parents}. `)}`;
      this.show(await api.getPlant(this.plant.id));
      this.say(words);
      moveTo(this.status);
    });
  }

  private async askForPlace(): Promise<void> {
    try {
      this.hexagon = (await api.getPlace())?.hexagon ?? null;
      this.hasPlace = this.hexagon !== null;
      if (!this.isClosed) {
        if (tracksSun(this.plant)) this.draw(this.plant);
        this.showSpot(this.plant, new Date());
      }
    } catch {
      // The link to set one stays, which shows the one there is.
    }
  }

  private async moveTo(spot: Spot): Promise<void> {
    if (!this.isReachable) {
      return;
    }
    await this.run(async () => {
      this.show(await api.move(this.plant.id, spot));
      this.say(this.plant.condition === 'dead' ? 'The plant had already died, so it stays where it is.'
        : spot === 'outdoors' ? 'Moved outdoors.' : 'Moved into the greenhouse.');
    });
  }

  private async care(action: CareAction, done = careDone[action]): Promise<void> {
    if (!this.isReachable) {
      return;
    }
    const requestId = this.unanswered.get(action) ?? newRequestId();
    this.unanswered.set(action, requestId);
    await this.run(async () => {
      const { outcome, plant } = await api.care(this.plant.id, action, requestId);
      this.unanswered.delete(action);
      this.show(plant);
      if (outcome === 'plant_is_dead') {
        this.say('The plant had already died, so nothing was recorded.');
      } else if (outcome === 'plant_is_resting') {
        this.say('The seed is resting and needs nothing, so nothing was recorded.');
      } else if (outcome !== 'touch_not_recorded') {
        this.say(done);
      }
    });
  }

  private async cutBranch(): Promise<void> {
    if (this.isReachable && await confirmCut()) {
      await this.care('prune_sport');
    }
  }

  // Leaves known to close do so at once. Any other tap is for the server to judge, since only it knows what is hidden.
  private async touch(): Promise<void> {
    if (this.plant.condition === 'dead' || this.plant.rest !== null || this.plant.winter?.isAsleep) {
      return;
    }
    if (canClose(this.plant)) {
      this.picture.touch();
    } else if (!this.isBusy) {
      await this.care('touch');
      if (canClose(this.plant)) {
        this.picture.touch();
      }
    }
  }

  /** Says what changed while the gardener was away, with a button to watch it (phase 1b, section 1). */
  private async offerLookBack(plant: Plant, { at }: LookedBefore): Promise<void> {
    try {
      const life = await loadLife(plant.id);
      if (life === null || this.isClosed) {
        return;
      }
      const { timeline, isExact, journal } = life;
      const from = at === null ? timeline.start : Math.max(timeline.start, Date.parse(at));
      const changes = at === null ? '' : [timeline.changesSince(from), ...resultsSince(from, journal, timeline)].filter((words) => words !== '').join(' ');
      if (at !== null && changes === '') {
        return;
      }
      const words = at === null ? 'New on this device: its life so far.' : `Since ${pastDay(new Date(at), new Date(plant.seenAt))}: ${changes}`;
      const watch = make('button', { type: 'button', onclick: () => this.watch(new Replay(plant.id, timeline, isExact, from, [this.backToNow])) }, 'Watch');
      this.lookingBack.replaceChildren(make('p', {}, words), watch);
    } catch {
      // It can be played from the journal too. If something is wrong, asking for the plant says so.
    }
  }

  private readonly backToNow = make('button', { type: 'button', onclick: () => this.showNow() }, 'Back to now');

  private watch(replay: Replay): void {
    this.stage.replaceChildren(replay.element);
    this.flowers.element.inert = true;
    this.lookingBack.hidden = true;
    replay.button.focus({ preventScroll: true });
    scrollTo({ top: 0 });
    replay.start();
  }

  private showNow(): void {
    this.stage.replaceChildren(this.plate, this.pictureWords);
    this.flowers.element.inert = false;
    this.lookingBack.hidden = false;
    this.plate.focus({ preventScroll: true });
  }

  private async rename(): Promise<void> {
    const { plant } = this;
    const name = this.isReachable ? await askName(plant.name) : null;
    if (name === null) {
      return;
    }
    await this.run(async () => {
      await api.rename(plant.id, name);
      this.show(await api.getPlant(plant.id));
      this.say('Name saved.');
    });
  }

  // The journal stays, so clearing a dead plant is asked about only if seeds would be lost.
  private confirmClear(plant: Plant): Promise<boolean> {
    const ripe = unopened(plant).filter(({ isRipe }) => isRipe).length;
    return plant.condition !== 'dead' ? confirmTakeOut(labelOf(plant), unopened(plant).length)
      : ripe > 0 ? confirmClear(labelOf(plant), ripe)
      : Promise.resolve(true);
  }

  /** Ends its time in the garden. */
  private async clear(): Promise<void> {
    const { plant } = this;
    if (!this.isReachable || !await this.confirmClear(plant)) {
      return;
    }
    await this.run(async () => {
      await api.clear(plant.id);
      go('#garden', `${labelOf(plant)} is now among your past plants.`);
    });
  }

  /** Does one thing at a time, with the buttons off meanwhile. */
  private async run(work: () => Promise<void>): Promise<void> {
    if (this.isBusy) {
      return;
    }
    this.isBusy = true;
    this.enable();
    try {
      await work();
    } catch (error) {
      this.fail(error);
    } finally {
      this.isBusy = false;
      this.enable();
    }
  }

  private fail(error: unknown): void {
    if (this.isClosed) {
      return;
    }
    if (error instanceof SignedOutError) {
      this.onSignedOut();
    } else if (error instanceof RefusedError) {
      this.say(error.message, true);
    } else {
      this.isReachable = false;
      this.say(`Can't reach the arboretum. This is how it was at ${formatTime(new Date(this.plant.seenAt))}. Trying again every minute.`, true);
      if (!(error instanceof UnreachableError)) {
        console.error(error);
      }
    }
  }

  // Marked as busy or off rather than disabled, so that the keyboard's place isn't lost.
  private enable(): void {
    this.caring.setAttribute('aria-busy', String(this.isBusy));
    for (const button of this.element.querySelectorAll<HTMLButtonElement>('.care button, .standing button, .pods button, .identify button, header button')) {
      button.ariaDisabled = this.isReachable ? null : 'true';
    }
  }

  private say(text: string, isProblem = false): void {
    this.status.textContent = text;
    this.status.toggleAttribute('data-is-problem', isProblem);
  }
}


const canClose = ({ looks }: Plant): boolean => (looks.branch?.part?.closingSpeed ?? looks.plant.closingSpeed) !== null;

class MeterRow {
  readonly element: HTMLElement;
  private readonly fill = make('div', { class: 'fill' });
  private readonly line = make('div', { class: 'line' });
  private readonly level = make('span', { class: 'level' });
  private readonly need = make('p', { class: 'need' });
  private readonly bar: HTMLElement;

  constructor(name: string, private readonly what: string, private readonly tooMuch: string, onCare: () => void, action = name) {
    this.bar = make('div', { class: 'bar', role: 'meter', 'aria-label': name, 'aria-valuemin': 0, 'aria-valuemax': 100 }, this.fill, this.line);
    this.element = make('div', { class: `meter ${what}` },
      make('div', { class: 'reading' }, make('p', {}, `${name} `, this.level), this.bar, this.need),
      make('button', { type: 'button', class: 'main-action', onclick: onCare }, action));
  }

  show(meter: Meter, now: Date): void {
    const [level, need] = [describeMeter(meter, this.tooMuch), describeNeed(meter, this.what, now)];
    this.level.textContent = level;
    this.need.textContent = need;
    this.fill.style.width = `${Math.min(1, meter.level) * 100}%`;
    this.line.style.left = `${meter.needBelow * 100}%`;
    this.bar.setAttribute('aria-valuenow', String(Math.round(Math.min(1, meter.level) * 100)));
    this.bar.setAttribute('aria-valuetext', [level, need].filter((text) => text !== '').join('. '));
    this.element.classList.toggle('is-low', meter.isNeededNow);
    this.element.classList.toggle('is-over', meter.level > 1);
  }
}
