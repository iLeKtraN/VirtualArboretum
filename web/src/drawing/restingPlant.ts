import type { Dna } from '../page/api';
import type { Flowers } from './looks';
import { generate } from './geometry';

// Hold only a few recent observations. A pose, weather or petal change
// doesn't alter attachments. Branch growth and protected cuts do.
type Model = ReturnType<typeof generate>;
const recent = new Map<string, Model>();

export function restingPlant(id: string, dna: Dna, flowers: Flowers): Model {
  const { droop: _pose, ...growth } = dna.state;
  const key = JSON.stringify([id, dna.genes, growth, dna.branch,
    Math.ceil(flowers.buds), flowers.pruned, flowers.sites?.flowering, flowers.sites?.ordinary]);
  const previous = recent.get(key);
  if (previous) return previous;

  const model = generate(id, dna, flowers);
  if (recent.size >= 6) recent.delete(recent.keys().next().value!);
  recent.set(key, model);
  return model;
}
