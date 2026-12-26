import { api, RefusedError, SignedOutError, type Kind } from './api';
import { askCrossName } from './dialogs';
import { go, make, once } from './html';

const later = 'You can change it at any time.';

/** Offers to name a cross that the gardener has just come to know (phase 3, F24). Returns what to say about it. */
export async function nameNew({ id, name }: { id: string; name: string }, title = 'You made a new cross', found = ''): Promise<string> {
  let words = `${found}Name it if you like. Leave the name empty to call it ${name}. ${later}`;
  let given = '';
  for (;;) {
    const answer = (await askCrossName(title, words, given))?.trim();
    if (answer === undefined || answer === '') {
      return `It is a new cross, called ${name}.`;
    }
    try {
      await api.nameCross(id, answer);
      return `It is a new cross, called ${answer}.`;
    } catch (error) {
      if (error instanceof SignedOutError) {
        throw error;
      }
      if (!(error instanceof RefusedError)) {
        return `It is a new cross. Your name for it couldn't be saved, so it is called ${name} for now.`;
      }
      [words, given] = [error.message, answer];
    }
  }
}

/** A button to rename a cross, for wherever its name stands. Nothing for a kind from the shelf, or a cross that isn't identified yet. */
export function renaming({ cross }: Kind, onSignedOut: () => void): Node | string {
  if (cross === null || !cross.isIdentified) {
    return '';
  }
  const { id, name } = cross;
  const status = make('span', { class: 'problem', role: 'status' });
  const button: HTMLButtonElement = make('button', { type: 'button', class: 'quiet', onclick: () => void once(button, rename) }, `Rename ${name}`);
  return make('span', { class: 'renaming' }, button, status);

  async function rename(): Promise<void> {
    status.textContent = '';
    const answer = (await askCrossName(`Rename ${name}`, `Every plant and seed of this cross will be called that. Leave the name empty for a made-up one. ${later}`, name))?.trim();
    if (answer === undefined || answer === name) {
      return;
    }
    try {
      await api.nameCross(id, answer);
      go(location.hash, 'Name saved.');
    } catch (error) {
      if (error instanceof SignedOutError) {
        onSignedOut();
        return;
      }
      status.textContent = error instanceof RefusedError ? error.message : "Can't reach the arboretum, so nothing was saved. Try again.";
    }
  }
}
