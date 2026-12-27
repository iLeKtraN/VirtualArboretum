import { api, RefusedError, SignedOutError, type Spot } from './page/api';
import { familyView } from './page/family';
import { GardenView, places } from './page/garden';
import { herbariumView } from './page/herbarium';
import { make, moveTo, setTitle, takeArrival, type View } from './page/html';
import { keepDevice } from './page/device';
import { canGuess } from './page/guesses';
import { journalView } from './page/journal';
import { pastPlantsView } from './page/past';
import { lifeOf } from './page/replay';
import { noticesView } from './page/notices';
import { noticeSettingsView } from './page/noticeSettings';
import { PlantView } from './page/plant';
import { pollenView } from './page/pollen';
import { plantingView } from './page/planting';
import { shelfView } from './page/shelf';
import { signInView } from './page/signIn';

const page = document.getElementById('page')!;
let current: View | null = null;
let latest = 0;
let garden: GardenView | null = null;
let opener: HTMLElement | null = null;
const dismiss = () => { location.hash = '#garden'; };
const closeButton = make('button', { type: 'button', class: 'dismiss', 'aria-label': 'Close', onclick: dismiss }, '×');
const sheet = make('dialog', { class: 'sheet', 'aria-labelledby': 'sheet-title', oncancel: (event) => {
  event.preventDefault();
  dismiss();
} });

function show(view: View): void {
  const isFirst = current === null;
  if (current !== garden) current?.close?.();
  current = view;
  const heading = view.element.querySelector('h1')!;
  const returning = view === garden;
  if (garden && !(view instanceof GardenView) && !view.element.matches('.sign-in')) {
    if (!sheet.open) opener = document.activeElement instanceof HTMLElement ? document.activeElement : null;
    garden.suspended = true;
    heading.id = 'sheet-title';
    sheet.replaceChildren(closeButton, view.element);
    if (!sheet.open) {
      page.append(sheet);
      sheet.showModal();
    }
    sheet.scrollTop = 0;
  } else {
    sheet.close();
    sheet.remove();
    sheet.replaceChildren();
    if (returning) {
      garden?.resume();
    } else {
      garden?.close();
      garden = view instanceof GardenView && !view.element.classList.contains('is-moving') ? view : null;
      page.replaceChildren(view.element);
      scrollTo({ top: 0 });
    }
  }
  document.documentElement.toggleAttribute('data-night', view.isDark ?? garden?.isDark ?? false);
  setTitle(heading.textContent);
  if (returning && opener?.isConnected && opener !== document.body) {
    opener.focus({ preventScroll: true });
  } else if (!isFirst) {
    moveTo(heading);
  }
  const message = takeArrival();
  const status = view.element.querySelector('.status');
  if (message !== '' && status !== null) {
    // A moment later, because a screen reader only reads out words added to something it already knows.
    setTimeout(() => {
      status.textContent = message;
    }, 100);
  }
}

const askToSignIn = (): void => show(signInView(() => void open()));

/**
 * Shows what the address asks for. Without anything that is the garden, or the plant if there is only one (phase 3, F3).
 * `#at-` and an id is a plant in the garden, `#plant-` its journal, `#move-` where to move it, `#pollen-` what to
 * pollinate it with, `#family-` its family tree, and `#new-outdoors-3` plants a seed in that place. The others are `load`'s first lines.
 */
async function open(): Promise<void> {
  const turn = ++latest;
  try {
    const view = location.hash === '#garden' && garden ? garden : await load(location.hash);
    if (turn === latest) {
      show(view);
    } else if (view !== garden) {
      view.close?.();
    }
  } catch (error) {
    if (turn !== latest) {
      return;
    }
    if (error instanceof SignedOutError) {
      askToSignIn();
      return;
    }
    show({
      element: make('main', { class: 'reading-page' }, make('h1', {}, 'Arboretum'),
        make('p', { role: 'alert' }, error instanceof RefusedError ? error.message : "This didn't load. Check your connection and try again."),
        make('button', { type: 'button', class: 'main-action', onclick: () => void open() }, 'Try again'),
        make('nav', {}, make('a', { href: '#' }, 'Back to the arboretum'))),
    });
  }
}

async function load(hash: string): Promise<View> {
  if (hash === '#past') {
    return pastPlantsView(await api.listPastPlants());
  }
  if (hash === '#herbarium') {
    return herbariumView(await api.getHerbarium());
  }
  if (hash === '#notices') {
    return noticesView(await api.listNotices(), askToSignIn);
  }
  if (hash === '#notice-settings') {
    const [{ options, rules }, push] = await Promise.all([api.getNoticeSettings(), api.getPush()]);
    return noticeSettingsView(options, rules, push, askToSignIn);
  }
  if (hash === '#seeds') {
    const [seeds, bred, place] = await Promise.all([api.listSeeds(), api.listBred(), api.getPlace()]);
    return shelfView(seeds, bred, place !== null, askToSignIn);
  }
  if (hash === '#place') {
    // Loaded only when asked for: the map and the arithmetic of hexagons are larger than the rest of the page.
    const [{ placeView }, place] = await Promise.all([import('./page/place'), api.getPlace()]);
    return placeView(place, askToSignIn);
  }
  const id = /^#plant-([0-9a-f-]{36})$/.exec(hash)?.[1];
  if (id !== undefined) {
    // The journal can be read without its pictures, and guesses made without help.
    const [journal, replay] = await Promise.all([api.getJournal(id), api.getReplay(id).catch(() => null)]);
    const help = canGuess(journal) ? await api.getGuessHelp(id).catch(() => null) : null;
    return journalView(journal, replay === null ? undefined : lifeOf(replay, journal.history), help, askToSignIn);
  }
  const relative = /^#family-([0-9a-f-]{36})$/.exec(hash)?.[1];
  if (relative !== undefined) {
    return familyView(relative, await api.getFamily(relative), askToSignIn);
  }
  const at = /^#at-([0-9a-f-]{36})$/.exec(hash)?.[1];
  if (at !== undefined) {
    return new PlantView(await api.getPlant(at), askToSignIn);
  }
  const garden = await api.getGarden();
  void keepDevice();
  const moving = garden.plants.find((plant) => hash === `#move-${plant.id}`);
  if (moving !== undefined) {
    return new GardenView(garden, askToSignIn, moving);
  }
  const receiving = garden.plants.find((plant) => hash === `#pollen-${plant.id}`);
  if (receiving !== undefined) {
    return pollenView(receiving, garden, askToSignIn);
  }
  const place = /^#new-(greenhouse|outdoors)-(\d)$/.exec(hash);
  if (place !== null || hash === '#new' || (hash === '' && garden.plants.length === 0)) {
    const [seeds, bred, home] = await Promise.all([api.listSeeds(), api.listBred(), api.getPlace()]);
    const chosen = place === null ? null : { spot: place[1] as Spot, number: Number(place[2]) };
    return plantingView(seeds, bred, garden, home, chosen !== null && chosen.number <= places[chosen.spot] ? chosen : null, askToSignIn);
  }
  return hash === '' && garden.plants.length === 1 ? new PlantView(garden.plants[0]!, askToSignIn) : new GardenView(garden, askToSignIn);
}

addEventListener('hashchange', () => void open());
// The gardener tapped a notice while the page was open. Browsers have no service workers on an address without https.
if ('serviceWorker' in navigator) {
  navigator.serviceWorker.addEventListener('message', (event) => {
    if (event.data === 'show-plant') {
      location.hash = '';
    }
  });
  navigator.serviceWorker.startMessages();
}
void open();
