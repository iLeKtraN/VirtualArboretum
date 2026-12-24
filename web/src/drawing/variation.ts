/** Gives the same number from -1 to 1 for the same name every time. */
export type Variation = (name: string) => number;

/**
 * The small differences between plants (ADR 0024, D1). They come from the plant's public id and each is asked for by
 * name, so a plant keeps its shape while parts are added.
 */
export function variationOf(id: string): Variation {
  return (name) => {
    let hash = 0x811c9dc5; // FNV-1a, then a final mix so that similar names give unrelated numbers
    for (const character of `${id}/${name}`) {
      hash = Math.imul(hash ^ character.codePointAt(0)!, 0x01000193);
    }
    hash = Math.imul(hash ^ (hash >>> 15), 0x2c1b3c6d);
    hash = Math.imul(hash ^ (hash >>> 12), 0x297a2d39);
    return ((hash ^ (hash >>> 15)) >>> 0) / 0x7fffffff - 1;
  };
}
