import type { Kind } from './api';
import { make } from './html';

/** A Latin name, in italics as is usual (ADR 0032, Decision 4). */
export const latin = (name: string): HTMLElement => make('i', { lang: 'la', class: 'latin' }, name);

/** What kind of plant one is, such as "First annual, Horanthus primus". */
export const kindOf = ({ kind }: { kind: Kind | null }): (Node | string)[] =>
  kind === null ? [] : kind.latinName === null ? [kind.name] : [`${kind.name}, `, latin(kind.latinName)];
