/** When the gardener last looked at a plant on this device (phase 1b, P6). */

const key = 'last-look';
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
    storage.setItem(key, JSON.stringify({ plantId, at: seenAt })); // first, so that something spoilt is replaced
    const before = read(stored);
    if (before?.plantId !== plantId) {
      return { at: null };
    }
    return Date.parse(seenAt) - Date.parse(before.at) > awayMs ? { at: before.at } : null;
  } catch {
    return null; // the device keeps nothing, as in some private windows
  }
}

function read(stored: string | null): { plantId: string; at: string } | null {
  const value = stored === null ? null : (JSON.parse(stored) as { plantId?: unknown; at?: unknown } | null);
  return typeof value?.plantId === 'string' && typeof value.at === 'string' && !Number.isNaN(Date.parse(value.at)) ? { plantId: value.plantId, at: value.at } : null;
}

function deviceStorage(): Storage | null {
  try {
    return localStorage;
  } catch {
    return null;
  }
}
