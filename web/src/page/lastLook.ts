/** When the gardener last looked at each plant on this device (phase 1b, P6). */

const key = 'last-look';
const mostPlants = 40; // more than a garden holds, so that only those long gone are forgotten
export const awayMs = 6 * 3_600_000;

export interface LookedBefore {
  /** Null on the first look at this plant on this device. */
  at: string | null;
}

/** Remembers this look. Returns the one before it if the gardener has been away since, or looks for the first time. */
export function noteLook(plantId: string, seenAt: string, storage: Pick<Storage, 'getItem' | 'setItem'> | null = deviceStorage()): LookedBefore | null {
  if (storage === null) {
    return null;
  }
  try {
    const stored = storage.getItem(key);
    const looks = read(stored);
    const before = looks.get(plantId);
    looks.delete(plantId); // so that the latest look comes last
    looks.set(plantId, seenAt);
    storage.setItem(key, JSON.stringify([...looks].slice(-mostPlants)));
    if (before === undefined) {
      return { at: null };
    }
    return Date.parse(seenAt) - Date.parse(before) > awayMs ? { at: before } : null;
  } catch {
    return null; // the device keeps nothing, as in some private windows
  }
}

/** Until Phase 3 there was one plant, kept as an object. Anything else is spoilt and counts as nothing. */
function read(stored: string | null): Map<string, string> {
  try {
    const value: unknown = JSON.parse(stored ?? '[]');
    const old = value as { plantId?: unknown; at?: unknown } | null;
    const looks: unknown[] = Array.isArray(value) ? value : [[old?.plantId, old?.at]];
    return new Map(looks.filter((look): look is [string, string] =>
      Array.isArray(look) && typeof look[0] === 'string' && typeof look[1] === 'string' && !Number.isNaN(Date.parse(look[1]))));
  } catch {
    return new Map();
  }
}

function deviceStorage(): Storage | null {
  try {
    return localStorage;
  } catch {
    return null;
  }
}
