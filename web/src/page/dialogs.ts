import { make } from './html';

/** Asks before something final. */
export function confirmCut(): Promise<boolean> {
  return ask('Cut off the mutated branch?', make('p', {}, "It won't grow back, and what is special about it is gone for good."), 'Cut it off', 'Keep it', () => true, true)
    .then((answer) => answer ?? false);
}

/** Asks before a living plant is taken out (phase 3, F8). */
export function confirmTakeOut(name: string): Promise<boolean> {
  return ask(`Take out ${name}?`, make('p', {}, 'This ends its life for good. Its journal stays with your past plants.'), 'Take it out', 'Keep it', () => true, true)
    .then((answer) => answer ?? false);
}

/** Asks for a name. Null if the gardener changes their mind; empty for no name. */
export function askName(current: string | null): Promise<string | null> {
  const name = make('input', { id: 'plant-name', maxlength: 40, autocomplete: 'off', value: current ?? '' });
  return ask('Name your plant', make('div', {}, make('label', { for: name.id }, 'Name, or leave empty for none'), name), 'Save name', 'Cancel', () => name.value);
}

/** Asks for a note's new text. Null if the gardener changes their mind. */
export function askNote(current: string): Promise<string | null> {
  const text = make('textarea', { id: 'note-text', maxlength: longestNote, rows: 6, required: true }, current);
  return ask('Change your note', make('div', {}, make('label', { for: text.id }, 'Your note'), text), 'Save note', 'Cancel', () => text.value);
}

/** As the API takes it. */
export const longestNote = 1000;

export function confirmDelete(): Promise<boolean> {
  return ask('Delete this note?', make('p', {}, "It can't be brought back."), 'Delete it', 'Keep it', () => true, true).then((answer) => answer ?? false);
}

/** With `isFinal`, the answer that changes nothing has the focus, so that a second Enter can't do harm. */
function ask<T>(title: string, content: HTMLElement, yes: string, no: string, answer: () => T, isFinal = false): Promise<T | null> {
  return new Promise((resolve) => {
    const dialog = make('dialog', { 'aria-labelledby': 'dialog-title' },
      make('form', { method: 'dialog' },
        make('h2', { id: 'dialog-title' }, title),
        content,
        make('div', { class: 'choices' },
          make('button', { class: 'main-action', value: 'yes' }, yes),
          make('button', { type: 'button', autofocus: isFinal, onclick: () => dialog.close() }, no))));
    dialog.addEventListener('close', () => {
      dialog.remove();
      resolve(dialog.returnValue === 'yes' ? answer() : null);
    });
    document.body.append(dialog);
    dialog.showModal();
  });
}
