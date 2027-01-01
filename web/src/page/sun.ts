import type { Plant } from './api';

export const tracksSun = ({ spot, looks }: Plant): boolean =>
  spot === 'outdoors' && looks.isDaylight && (looks.plant.followsSun || !!looks.branch?.part?.followsSun);

/** Horizontal east-west component of the mean solar hour angle. Morning is left. */
export function sunTurn(at: string, longitude: number): number {
  const day = Date.parse(at) / 86_400_000;
  return -Math.sin(2 * Math.PI * (day % 1 + longitude / 360));
}

/** Use the centre of the garden cell. Keep the map library lazy for gardens without a place. */
export async function gardenCentre(hexagon: string): Promise<[number, number] | null> {
  try {
    const { cellToLatLng, isValidCell } = await import('h3-js');
    return isValidCell(hexagon) ? cellToLatLng(hexagon) : null;
  } catch {
    return null;
  }
}

export async function gardenLongitude(hexagon: string): Promise<number | null> {
  return (await gardenCentre(hexagon))?.[1] ?? null;
}
