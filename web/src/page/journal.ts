import { api, newRequestId, RefusedError, SignedOutError, type GuessHelp, type HistoryLine, type Journal, type Moment, type Note } from './api';
import { renaming } from './crosses';
import { askNote, confirmDelete, longestNote } from './dialogs';
import { guessesPart } from './guesses';
import { make, moveTo, once, type View } from './html';
import { kindOf } from './kind';
import { back } from './past';
import { pressed as pressedPicture } from './pressed';
import { replayOffer, type Life } from './replay';
import { describeEvent, describeOrigin, describePast, describeSize, formatDate, formatTime, labelOf, pressedStages } from './words';

/**
 * A plant's journal: its replay, and by day its pressed drawings, the gardener's notes, and what happened (phase 1b,
 * section 2). `life` is null while there is nothing to show, and missing if it didn't load.
 */
export function journalView(journal: Journal, life: Life | null | undefined, help: GuessHelp | null, onSignedOut: () => void): View {
  const { plant, history } = journal;
  let notes = [...journal.notes]; // newest first
  let newId = newRequestId();
  const pressings = life?.timeline.pressings(plant.diedAt !== null) ?? [];
  const status = make('p', { class: 'problem', role: 'status' });
  const days = make('div', { class: 'days' });

  const text = make('textarea', { id: 'new-note', rows: 3, maxlength: longestNote });
  const save = make('button', { class: 'main-action' }, 'Save note');
  const form = make('form', { class: 'new-note', onsubmit: (event) => {
    event.preventDefault();
    void once(save, add);
  } }, make('label', { for: text.id }, 'Write a note'), text, save);

  show();
  return {
    element: make('main', { class: 'reading-page journal' },
      plant.isInGarden ? back(`#at-${plant.id}`, 'plant') : back('#past', 'past plants'),
      make('h1', {}, `Journal of ${labelOf(plant)}`),
      make('p', { class: 'kind' }, ...kindOf(plant)),
      journal.origin === null ? '' : make('p', {}, describeOrigin(journal.origin)),
      make('p', {}, make('a', { href: `#family-${plant.id}` }, 'Its family')),
      plant.kind === null ? '' : renaming(plant.kind, onSignedOut),
      make('p', {}, describePast(plant), ...(life ? [make('br'), describeSize(plant, life.timeline.greatestHeightCm, new Date())] : [])),
      life ? replayOffer(plant.id, life) : life === undefined ? make('p', {}, "The replay and drawings didn't load. Open the journal again to retry.") : '',
      guessesPart(journal, life?.timeline ?? null, help, onSignedOut), form, status, days),
  };

  async function add(): Promise<void> {
    const words = text.value.trim();
    if (words === '') {
      say('There is nothing to save yet.');
      text.focus();
      return;
    }
    if (await attempt(() => api.addNote(plant.id, newId, words))) {
      notes = [{ id: newId, text: words, writtenAt: new Date().toISOString(), editedAt: null }, ...notes];
      newId = newRequestId();
      text.value = '';
      show();
      say('Note saved.', false);
    }
  }

  async function edit(note: Note): Promise<void> {
    const words = (await askNote(note.text))?.trim();
    if (words === undefined || words === '' || words === note.text) {
      return;
    }
    if (await attempt(() => api.editNote(plant.id, note.id, words))) {
      notes = notes.map((other) => (other.id === note.id ? { ...note, text: words, editedAt: new Date().toISOString() } : other));
      show();
      days.querySelector<HTMLElement>(`[data-note="${note.id}"] button`)?.focus();
      say('Note changed.', false);
    }
  }

  async function remove(note: Note): Promise<void> {
    if (await confirmDelete() && await attempt(() => api.deleteNote(plant.id, note.id))) {
      const place = notes.indexOf(note);
      notes = notes.filter((other) => other !== note);
      show();
      const next = notes[place] ?? notes.at(-1);
      moveTo((next && days.querySelector<HTMLElement>(`[data-note="${next.id}"] p`)) ?? form);
      say('Note deleted.', false);
    }
  }

  async function attempt(work: () => Promise<void>): Promise<boolean> {
    say('');
    try {
      await work();
      return true;
    } catch (error) {
      if (error instanceof SignedOutError) {
        onSignedOut();
      } else {
        say(error instanceof RefusedError ? error.message : "Can't reach the arboretum, so nothing was saved. Try again.");
      }
      return false;
    }
  }

  function say(words: string, isProblem = true): void {
    status.className = isProblem ? 'problem' : 'status';
    status.textContent = words;
  }

  function show(): void {
    const entries: { at: Date; pressed?: Moment; note?: Note; line?: HistoryLine }[] = [
      ...pressings.map((pressed) => ({ at: new Date(pressed.at), pressed })).reverse(),
      ...notes.map((note) => ({ at: new Date(note.writtenAt), note })),
      ...history.map((line) => ({ at: new Date(line.at), line })),
    ];
    const byDay = [...Map.groupBy(entries, ({ at }) => new Date(at).setHours(0, 0, 0, 0))].sort(([one], [other]) => other - one);
    if (byDay.length === 0) {
      days.replaceChildren(make('p', {}, 'Nothing has happened yet.'));
      return;
    }

    // With a heading for each year once there is more than one (F35).
    const years = [...Map.groupBy(byDay, ([day]) => new Date(day).getFullYear())];
    const hasYears = years.length > 1;
    days.replaceChildren(...years.flatMap(([year, its]) => [
      hasYears ? make('h2', { class: 'year' }, String(year)) : '',
      ...its.map(([day, things]) => daySection(day, things, hasYears ? 'h3' : 'h2')),
    ]));

    function daySection(day: number, things: typeof entries, heading: 'h2' | 'h3'): HTMLElement {
      const lines = things.flatMap(({ line }) => line ?? []);
      return make('section', { class: 'day' }, make(heading, {}, formatDate(new Date(day))),
        ...things.flatMap(({ pressed }) => (pressed ? pressedSheet(pressed) : [])),
        ...things.flatMap(({ note }) => (note ? noteEntry(note) : [])),
        lines.length === 0 ? '' : make('ul', { class: 'history' }, ...lines.map((line) =>
          make('li', { class: line.care === null ? 'event' : 'care-given' }, make('time', { datetime: line.at }, formatTime(new Date(line.at))), ` ${describeEvent(line)}`))));
    }
  }

  function noteEntry(note: Note): HTMLElement {
    const change = make('button', { type: 'button', class: 'quiet', onclick: () => void once(change, () => edit(note)) }, 'Edit note');
    const drop = make('button', { type: 'button', class: 'quiet', onclick: () => void once(drop, () => remove(note)) }, 'Delete note');
    return make('article', { class: 'note', 'data-note': note.id }, make('p', {}, note.text),
      make('footer', {}, make('time', { datetime: note.writtenAt }, `${formatTime(new Date(note.writtenAt))}${note.editedAt === null ? '' : ', edited'}`), change, drop));
  }

  function pressedSheet({ at, stage, looks }: Moment): HTMLElement {
    return pressedPicture(looks, plant.id, `${pressedStages[stage]}, ${Math.round(looks.heightCm)} cm, ${formatDate(new Date(at))}`);
  }
}
