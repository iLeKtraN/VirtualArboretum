import { make } from './html';

/** Asks before something final. */
export function confirmCut(): Promise<boolean> {
  return ask('Cut off the mutated branch?', make('p', {}, "It won't grow back, and what is special about it is gone for good."), 'Cut it off', 'Keep it', () => true)
    .then((answer) => answer ?? false);
}

/** Asks for a name. Null if the gardener changes their mind; empty for no name. */
export function askName(current: string | null): Promise<string | null> {
  const name = make('input', { id: 'plant-name', maxlength: 40, autocomplete: 'off', value: current ?? '' });
  return ask('Name your plant', make('div', {}, make('label', { for: name.id }, 'Name, or leave empty for none'), name), 'Save name', 'Cancel', () => name.value);
}

function ask<T>(title: string, content: HTMLElement, yes: string, no: string, answer: () => T): Promise<T | null> {
  return new Promise((resolve) => {
    const dialog = make('dialog', { 'aria-labelledby': 'dialog-title' },
      make('form', { method: 'dialog' },
        make('h2', { id: 'dialog-title' }, title),
        content,
        make('div', { class: 'choices' },
          make('button', { class: 'main-action', value: 'yes' }, yes),
          make('button', { type: 'button', onclick: () => dialog.close() }, no))));
    dialog.addEventListener('close', () => {
      dialog.remove();
      resolve(dialog.returnValue === 'yes' ? answer() : null);
    });
    document.body.append(dialog);
    dialog.showModal();
  });
}
