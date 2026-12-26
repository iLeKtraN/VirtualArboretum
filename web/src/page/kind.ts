import type { Kind } from './api';
import { make } from './html';

/** A Latin name, in italics as is usual (ADR 0032, Decision 4). */
export const latin = (name: string): HTMLElement => make('i', { lang: 'la', class: 'latin' }, name);

/** What stands below the name of a kind or cross: its Latin name, or its two parents (phase 3, F24). */
export const belowKind = ({ latinName, cross }: Kind): Node | string =>
  cross !== null ? `${cross.parents[0]} × ${cross.parents[1] ?? 'unknown'}${cross.isIdentified ? '' : ', not identified yet'}` : latinName === null ? '' : latin(latinName);

/** What kind of plant one is, such as "First annual, Horanthus primus". A plant without a name goes by its kind already. */
export const kindOf = ({ name, kind }: { name: string | null; kind: Kind | null }): (Node | string)[] =>
  kind === null ? [] : [...(name === null ? [] : [`${kind.name}, `]), belowKind(kind)];
