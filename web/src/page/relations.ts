import type { Relative } from './api';

/** The two parents of a plant. */
export interface Couple {
  child: Relative;
  seed: Relative;
  /** Null if it isn't known. */
  pollen: Relative | null;
  isOwnPollen: boolean;
}

/** Plants with the same two parents. */
export interface Brood {
  words: { withOther: string; ofBoth: string };
  plants: Relative[];
}

const generations = 3;

/** The couples in each generation before a plant, its parents first. Nobody is there twice in one generation. */
export function ancestorsOf(self: Relative, plants: readonly Relative[]): Couple[][] {
  const byId = new Map(plants.map((relative) => [relative.plant.id, relative]));
  return follow([self], (children) => {
    const couples = children.flatMap((child): Couple[] => {
      const seed = byId.get(child.parents?.seed.id ?? '');
      const pollen = child.parents?.pollen ?? null;
      return seed === undefined ? [] : [{ child, seed, pollen: (pollen && byId.get(pollen.id)) ?? null, isOwnPollen: pollen?.id === seed.plant.id }];
    });
    return { found: couples, next: couples.flatMap(({ seed, pollen }) => (pollen === null ? [seed] : [seed, pollen])) };
  });
}

/** What was bred from a plant in each generation after it, by parents. */
export function offspringOf(self: Relative, plants: readonly Relative[]): Brood[][] {
  return follow([self], (parents) => {
    const ids = new Set(parents.map(({ plant }) => plant.id));
    const children = plants.filter(({ parents: from }) => from !== null && (ids.has(from.seed.id) || (from.pollen !== null && ids.has(from.pollen.id))));
    const couples = Map.groupBy(children, ({ parents: from }) => [from!.seed.id, from!.pollen?.id ?? 'unknown'].sort().join());
    const broods = [...couples.values()].map((brood) => ({ words: wordsFor(brood[0]!), plants: brood }));
    return { found: broods, next: children };
  });

  function wordsFor({ parents }: Relative): Brood['words'] {
    const nameOf = (label: { name: string | null } | null): string => (label === null ? 'an unknown plant' : label.name ?? 'a plant without a name');
    const { seed, pollen } = parents!;
    if (seed.id === pollen?.id) {
      return { withOther: 'With its own pollen', ofBoth: `Of ${nameOf(seed)}, with its own pollen` };
    }
    const other = pollen?.id === self.plant.id ? seed : pollen;
    return { withOther: `With ${nameOf(other)}`, ofBoth: `Of ${nameOf(seed)} and ${nameOf(pollen)}` };
  }
}

// Goes on for three generations, or until there is nobody left.
function follow<T>(start: Relative[], step: (generation: Relative[]) => { found: T[]; next: Relative[] }): T[][] {
  const all: T[][] = [];
  let generation = start;
  for (let i = 0; i < generations; i++) {
    const { found, next } = step(generation);
    if (found.length === 0) {
      break;
    }
    all.push(found);
    generation = [...new Set(next)];
  }
  return all;
}
