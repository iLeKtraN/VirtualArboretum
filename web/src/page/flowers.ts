import type { Flower, Plant } from './api';

export interface Target extends Flower {
  id: string;
  flowering: number;
}

export const keyOf = (flower: Flower): string => (flower.isOnBranch ? 'branch-' : 'plant-') + flower.number;
export const flowerName = (flower: Flower): string => (flower.isOnBranch ? 'Branch flower ' : 'Flower ') + flower.number;

export function eligible(plant: Plant, target: Target): boolean {
  return target.id === plant.id && target.flowering === plant.flowering
    && plant.openFlowers.forPollen.some(f => keyOf(f) === keyOf(target));
}

export function pollenLink(target: Target): string {
  return `#pollen-${target.id}?${target.flowering}/${keyOf(target)}`;
}

export function pollenRoute(hash: string): { id: string; target?: Target } | null {
  const match = /^#pollen-([0-9a-f-]{36})(?:\?(\d+)\/(plant|branch)-(\d+))?$/.exec(hash);
  if (!match) return null;
  const id = match[1]!;
  if (!match[2]) return { id };
  return { id, target: { id, flowering: Number(match[2]), isOnBranch: match[3] === 'branch', number: Number(match[4]) } };
}

// Use viewport coordinates so zoom, sway and resizing move the targets too.
// Keep all matches. Paint order can't disambiguate a crowded cluster.
export function withinReach(rect: Pick<DOMRect, 'x' | 'y' | 'width' | 'height'>, x: number, y: number): boolean {
  return Math.abs(x - rect.x - rect.width / 2) <= Math.max(22, rect.width / 2)
    && Math.abs(y - rect.y - rect.height / 2) <= Math.max(22, rect.height / 2);
}

export function pollenRequest(plant: Plant, target: Target, from: string, fromBranch: boolean, requestId: string) {
  if (!eligible(plant, target)) return null;
  return { from, fromBranch, onBranch: target.isOnBranch, flower: target.number, flowering: target.flowering, requestId };
}
