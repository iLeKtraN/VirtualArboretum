import { make } from './html';
import { count } from './words';

/** Asks before something final. */
export function confirmCut(): Promise<boolean> {
  return ask('Cut off the mutated branch?', make('p', {}, "It won't grow back, and what is special about it is gone for good."), 'Cut it off', 'Keep it', () => true, true)
    .then((answer) => answer ?? false);
}

/** Asks before a living plant is taken out (phase 3, F8). Pods that weren't opened are lost with it. */
export function confirmTakeOut(name: string, pods: number): Promise<boolean> {
  const lost = pods === 0 ? '' : ` ${pods === 1 ? 'Its pod is' : `Its ${count(pods, 'pod')} are`} lost with it.`;
  return ask(`Take out ${name}?`, make('p', {}, `This ends its life for good.${lost} Its journal stays with your past plants.`), 'Take it out', 'Keep it', () => true, true)
    .then((answer) => answer ?? false);
}

/** Asks before a dead plant is cleared that still has ripe pods nobody opened (ADR 0036, B6). */
export function confirmClear(name: string, pods: number): Promise<boolean> {
  return ask(`Clear ${name}'s place?`, make('p', {}, `It still has ${count(pods, 'ripe pod')} that you haven't opened. The seeds are lost if you clear it now.`),
    'Clear its place', 'Keep it', () => true, true).then((answer) => answer ?? false);
}

/** Asks which seeds of a pod to keep. Null if the gardener changes their mind. Those that were kept before aren't asked about. */
export function askSeeds(kept: readonly number[]): Promise<number[] | null> {
  const boxes = ['First seed', 'Second seed', 'Third seed'].map((words, index) => ({
    words, number: index + 1, box: make('input', { type: 'checkbox', id: `seed-${index + 1}`, checked: true }),
  })).filter(({ number }) => !kept.includes(number));
  return ask('Which seeds do you want to keep?', make('div', { class: 'options' },
    make('p', {}, 'They look alike. What each will become shows only when it grows. The others stay in the pod until you clear the plant.'),
    ...boxes.map(({ words, box }) => make('div', {}, box, make('label', { for: box.id }, words)))),
  'Keep these', 'Cancel', () => boxes.filter(({ box }) => box.checked).map(({ number }) => number));
}

/** Asks for a name. Null if the gardener changes their mind; empty for no name. */
export function askName(current: string | null): Promise<string | null> {
  const name = make('input', { id: 'plant-name', maxlength: 40, autocomplete: 'off', value: current ?? '' });
  return ask('Name your plant', make('div', {}, make('label', { for: name.id }, 'Name, or leave empty for none'), name), 'Save name', 'Cancel', () => name.value);
}

/** Asks what to call a cross (phase 3, F24). Null if the gardener changes their mind; empty for its made-up name. */
export function askCrossName(title: string, words: string, current: string): Promise<string | null> {
  const name = make('input', { id: 'cross-name', maxlength: 40, autocomplete: 'off', value: current });
  return ask(title, make('div', {}, make('p', {}, words), make('label', { for: name.id }, 'Name of the cross'), name),
    'Save name', current === '' ? 'Not now' : 'Cancel', () => name.value);
}

/** Asks what to call a variety, which needs a name (phase 3, F26). Null if the gardener changes their mind. */
export function askVarietyName(title: string, words: string, current: string): Promise<string | null> {
  const name = make('input', { id: 'variety-name', maxlength: 40, autocomplete: 'off', required: true, value: current });
  return ask(title, make('div', {}, make('p', {}, words), make('label', { for: name.id }, 'Name of the variety'), name), 'Save name', 'Cancel', () => name.value);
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
