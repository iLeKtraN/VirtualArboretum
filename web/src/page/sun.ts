import type { Plant } from './api';

export const tracksSun = ({ spot, looks }: Plant): boolean =>
  spot === 'outdoors' && looks.isDaylight && (looks.plant.followsSun || !!looks.branch?.part?.followsSun);

/** Horizontal east-west component of the mean solar hour angle. Morning is left. */
export function sunTurn(at: string, longitude: number): number {
  const day = Date.parse(at) / 86_400_000;
  return -Math.sin(2 * Math.PI * (day % 1 + longitude / 360));
}

/** Use the centre of the garden cell. The map library is only needed for a daylight tracker. */
export async function gardenLongitude(hexagon: string): Promise<number | null> {
  try {
    const { cellToLatLng } = await import('h3-js');
    return cellToLatLng(hexagon)[1];
  } catch {
    return null;
  }
}
