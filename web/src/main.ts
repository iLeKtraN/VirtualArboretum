import { api, SignedOutError } from './page/api';
import { make, type View } from './page/html';
import { historyView, pastPlantsView } from './page/past';
import { PlantView } from './page/plant';
import { signInView } from './page/signIn';

const page = document.getElementById('page')!;
let current: View | null = null;
let latest = 0;

function show(view: View): void {
  current?.close?.();
  current = view;
  page.replaceChildren(view.element);
  scrollTo({ top: 0 });
}

const askToSignIn = (): void => show(signInView(() => void open()));

/** Shows what the address asks for: the plant, `#past`, or `#plant-` and an id for a history. */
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
  const id = /^#plant-([0-9a-f-]{36})$/.exec(hash)?.[1];
  if (id !== undefined) {
    const { plant, history } = await api.getHistory(id);
    return historyView(plant, history);
  }
  return new PlantView(await api.getPlant(), askToSignIn);
}

addEventListener('hashchange', () => void open());
void open();
