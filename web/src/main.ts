import { api, SignedOutError } from './page/api';
import { make, moveTo, setTitle, type View } from './page/html';
import { keepDevice } from './page/device';
import { canGuess } from './page/guesses';
import { journalView } from './page/journal';
import { pastPlantsView } from './page/past';
import { lifeOf } from './page/replay';
import { noticesView } from './page/notices';
import { noticeSettingsView } from './page/noticeSettings';
import { PlantView } from './page/plant';
import { shelfView } from './page/shelf';
import { signInView } from './page/signIn';

const page = document.getElementById('page')!;
let current: View | null = null;
let latest = 0;

function show(view: View): void {
  const isFirst = current === null;
  current?.close?.();
  current = view;
  page.replaceChildren(view.element);
  scrollTo({ top: 0 });
  const heading = view.element.querySelector('h1')!;
  setTitle(heading.textContent);
  if (!isFirst) {
    moveTo(heading);
  }
}

const askToSignIn = (): void => show(signInView(() => void open()));

/** Shows what the address asks for: the plant, `#notices`, `#notice-settings`, `#past`, `#place`, `#seeds`, or `#plant-` and an id for a journal. */
async function open(): Promise<void> {
  const turn = ++latest;
  try {
    const view = await load(location.hash);
    if (turn === latest) {
      show(view);
    } else {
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
        make('p', { role: 'alert' }, "This didn't load. Check your connection and try again."),
        make('button', { type: 'button', class: 'main-action', onclick: () => void open() }, 'Try again'),
        make('nav', {}, make('a', { href: '#' }, 'Back to the plant'))),
    });
  }
}

async function load(hash: string): Promise<View> {
  if (hash === '#past') {
    return pastPlantsView(await api.listPastPlants());
  }
  if (hash === '#notices') {
    return noticesView(await api.listNotices(), askToSignIn);
  }
  if (hash === '#notice-settings') {
    const [{ options, rules }, push] = await Promise.all([api.getNoticeSettings(), api.getPush()]);
    return noticeSettingsView(options, rules, push, askToSignIn);
  }
  if (hash === '#seeds') {
    const [seeds, place] = await Promise.all([api.listSeeds(), api.getPlace()]);
    return shelfView(seeds, place !== null, askToSignIn);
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
  const plant = await api.getPlant();
  void keepDevice();
  return new PlantView(plant, askToSignIn);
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
