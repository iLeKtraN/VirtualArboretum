import type { Kind } from './api';
import { make } from './html';

/** A Latin name, in italics as is usual (ADR 0032, Decision 4). */
export const latin = (name: string): HTMLElement => make('i', { lang: 'la', class: 'latin' }, name);

/** What kind of plant one is, such as "First annual, Horanthus primus". A plant without a name goes by its kind already. */
export const kindOf = ({ name, kind }: { name: string | null; kind: Kind | null }): (Node | string)[] => [
  ...(name === null || kind === null ? [] : [kind.latinName === null ? kind.name : `${kind.name}, `]),
  ...(kind === null || kind.latinName === null ? [] : [latin(kind.latinName)]),
];
