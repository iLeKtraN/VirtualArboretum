import type { Flowers } from './looks';

/** At each permanent head number, the index in the remaining counts, or null for a cut (ADR 0041). */
export function headSlots({ buds, pruned, sites }: Flowers): (number | null)[] {
  const slots: (number | null)[] = [];
  let cuts = 0;
  for (let number = 0; number < pruned + buds; number++) {
    if (cuts < pruned && !sites?.ordinary.includes(number)) {
      slots.push(null);
      cuts++;
    } else {
      slots.push(number - cuts);
    }
  }
  return slots;
}
