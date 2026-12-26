import type { FlowerColour } from '../drawing/looks';
import { api, RefusedError, SignedOutError, type Guess, type GuessHelp, type GuessKind, type Journal } from './api';
import { make, moveTo, once } from './html';
import type { Timeline } from './timeline';
import { count, formatDate, startOfDay } from './words';

const dayMs = 86_400_000;

/** As the API takes them. */
const largestNumber = 999;

const kinds: Record<GuessKind, { name: string; question: string; button: string }> = {
  first_flower: { name: 'First flower', question: 'When will the first flower open?', button: 'Guess the day' },
  greatest_height: { name: 'Greatest height', question: 'How many centimetres tall will it get?', button: 'Guess the height' },
  days_lived: { name: 'Days lived', question: 'How many days will it live?', button: 'Guess the lifespan' },
  flower_colour: { name: 'Flower colour', question: 'What colour will its flowers be?', button: 'Guess the colour' },
};

const colours: Record<FlowerColour, string> = { red: 'Red', yellow: 'Yellow', white: 'White' };

const allKinds = Object.keys(kinds) as GuessKind[];

/** A plant from the shelf had its colour on the packet, so that is asked only about a bred one (phase 3, F22). */
const askedAbout = ({ origin }: Journal): GuessKind[] => allKinds.filter((kind) => kind !== 'flower_colour' || origin !== null);

/** Until the first buds form (phase 1b, P12). The server knows best, as the journal can be a little behind. */
export const canGuess = ({ plant, history }: Journal): boolean =>
  plant.diedAt === null && plant.isInGarden && plant.stage !== 'flowering' && !history.some(({ kind, detail }) => kind === 'milestone' && detail.code === 'buds_forming');

/** A guess, and what came of it once that is known (P15, P17). */
export function describeGuess(guess: Guess, { plant, history }: Journal, timeline: Timeline | null): string {
  const hasDied = plant.diedAt !== null;
  const isOver = hasDied || plant.takenOutAt !== null;
  if (guess.kind === 'first_flower') {
    const guessed = localDay(guess.date!);
    const flower = firstFlower(history);
    const words = `You guessed ${formatDate(guessed)}`;
    if (flower === null) {
      return hasDied ? `${words}. It died before it flowered.` : isOver ? `${words}. You took it out before it flowered.` : `${words}.`;
    }
    const off = daysBetween(guessed, flower);
    return off === 0 ? `${words}, and that is the day it opened.` : `${words}. It opened on ${formatDate(flower)}, ${count(Math.abs(off), 'day')} ${off > 0 ? 'later' : 'earlier'}.`;
  }

  if (guess.kind === 'flower_colour') {
    const guessed = `You guessed ${guess.colour!}`;
    const shown = firstFlower(history) === null ? null : timeline?.flowerColour ?? null;
    return shown !== null ? `${guessed}, and ${shown === guess.colour ? 'that is what they are' : `they are ${shown}`}.`
      : isOver && firstFlower(history) === null ? `${guessed}. It ${hasDied ? 'died' : 'was taken out'} before it flowered.`
      : `${guessed}.`;
  }

  const inWords = (value: number): string => (guess.kind === 'greatest_height' ? `${value} cm` : count(value, 'day'));
  const words = `You guessed ${inWords(guess.number!)}`;
  const result = !isOver ? null
    : guess.kind === 'days_lived' ? !hasDied ? null : Math.floor((Date.parse(plant.diedAt!) - Date.parse(plant.plantedAt)) / dayMs)
    : timeline === null ? null : Math.round(timeline.greatestHeightCm);
  if (result === null) {
    return `${words}.`;
  }
  const verb = guess.kind === 'days_lived' ? 'lived' : 'reached';
  const off = result - guess.number!;
  return off === 0 ? `${words}, and that is what it ${verb}.` : `${words}. It ${verb} ${inWords(result)}, ${inWords(Math.abs(off))} ${off > 0 ? 'more' : 'less'}.`;
}

/** What has come of the guesses since a time, for the line about what changed (P16). */
export function resultsSince(time: number, journal: Journal, timeline: Timeline): string[] {
  const flower = firstFlower(journal.history);
  const died = journal.plant.diedAt === null ? null : Date.parse(journal.plant.diedAt);
  return journal.guesses
    .filter(({ kind }) => ((kind === 'first_flower' || kind === 'flower_colour' ? flower?.getTime() : null) ?? died ?? 0) >= time)
    .map((guess) => describeGuess(guess, journal, timeline));
}

/** What helps with a guess: the seed packet and the gardener's own earlier plants (P14). */
export function describeHelp(kind: GuessKind, { heightCm, lifeDays, earlier }: GuessHelp): string {
  if (kind === 'flower_colour') {
    return 'It was bred here, so no packet shows it.';
  }
  const packet = kind === 'first_flower' && heightCm !== null ? "The seed packet didn't say."
    : heightCm === null || lifeDays === null ? 'It was bred here, so it has no seed packet.'
    : `The seed packet said about ${kind === 'greatest_height' ? `${Math.round(heightCm)} cm` : count(Math.round(lifeDays), 'day')}.`;
  return [packet, ...earlier.map((plant) => {
    const name = plant.name ?? `Your plant from ${formatDate(new Date(plant.plantedAt))}`;
    const planted = new Date(plant.plantedAt);
    switch (kind) {
      case 'first_flower':
        return plant.firstFlowerAt === null ? `${name} never flowered.` : `${name} flowered after ${count(daysBetween(planted, new Date(plant.firstFlowerAt)), 'day')}.`;
      case 'greatest_height':
        return `${name} reached ${Math.round(plant.greatestHeightCm)} cm.`;
      case 'days_lived':
        return `${name} lived ${count(Math.floor((Date.parse(plant.diedAt) - planted.getTime()) / dayMs), 'day')}.`;
    }
  })].join(' ');
}

/** The guesses in a journal, and the questions that are still open. Nothing if there are neither. */
export function guessesPart(journal: Journal, timeline: Timeline | null, help: GuessHelp | null, onSignedOut: () => void): HTMLElement | string {
  const isOpen = canGuess(journal);
  if (!isOpen && journal.guesses.length === 0) {
    return '';
  }
  let guesses = journal.guesses;
  const made = make('dl');
  const rule = make('p', {}, "You can guess until the first buds form. A guess can't be changed.");
  const status = make('p', { class: 'problem', role: 'status' });
  const forms = new Map((isOpen ? askedAbout(journal) : []).filter((kind) => !guesses.some((guess) => guess.kind === kind)).map((kind) => [kind, question(kind)]));
  const part = make('section', { class: 'guesses' }, make('h2', {}, 'Your guesses'), made, rule, ...forms.values(), status);
  show();
  return part;

  function show(): void {
    rule.hidden = forms.size === 0;
    made.hidden = guesses.length === 0;
    made.replaceChildren(...allKinds.flatMap((kind) => guesses.filter((guess) => guess.kind === kind)).map((guess) =>
      make('div', { 'data-kind': guess.kind }, make('dt', {}, kinds[guess.kind].name), make('dd', {}, describeGuess(guess, journal, timeline)))));
  }

  function question(kind: GuessKind): HTMLElement {
    const isDay = kind === 'first_flower';
    const isColour = kind === 'flower_colour';
    const input = isColour ? make('select', { id: `guess-${kind}`, 'aria-describedby': `help-${kind}` },
      ...Object.entries(colours).map(([value, words]) => make('option', { value }, words))) : make('input', {
      id: `guess-${kind}`, required: true, 'aria-describedby': `help-${kind}`,
      ...(isDay ? { type: 'date', min: isoDay(new Date()), max: isoDay(new Date(Date.now() + 365 * dayMs)) } : { type: 'number', min: 1, max: largestNumber, step: 1, inputmode: 'numeric' }),
    });
    const button = make('button', {}, kinds[kind].button);
    return make('form', { onsubmit: (event) => {
      event.preventDefault();
      void once(button, () => send({
        kind, date: isDay ? input.value : null, number: isDay || isColour ? null : Number(input.value), colour: isColour ? input.value as FlowerColour : null,
      }));
    } }, make('label', { for: input.id }, kinds[kind].question), make('p', { id: `help-${kind}` }, help === null ? '' : describeHelp(kind, help)), input, button);
  }

  async function send(guess: Guess): Promise<void> {
    status.textContent = '';
    try {
      await api.guess(journal.plant.id, guess);
    } catch (error) {
      if (error instanceof SignedOutError) {
        onSignedOut();
      } else {
        status.textContent = error instanceof RefusedError ? error.message : "Can't reach the arboretum, so your guess wasn't saved. Try again.";
      }
      return;
    }
    guesses = [...guesses, guess];
    forms.get(guess.kind)?.remove();
    forms.delete(guess.kind);
    show();
    moveTo(made.querySelector<HTMLElement>(`[data-kind="${guess.kind}"]`)!);
  }
}

const firstFlower = (history: Journal['history']): Date | null => {
  const line = history.findLast(({ kind, detail }) => kind === 'stage_changed' && detail.to === 'flowering');
  return line === undefined ? null : new Date(line.at);
};

/** Calendar days, rounded because a day can have 23 or 25 hours. */
const daysBetween = (from: Date, to: Date): number => Math.round((startOfDay(to) - startOfDay(from)) / dayMs);

const localDay = (day: string): Date => new Date(`${day}T00:00`);

const isoDay = (at: Date): string => [at.getFullYear(), at.getMonth() + 1, at.getDate()].map((part) => String(part).padStart(2, '0')).join('-');
