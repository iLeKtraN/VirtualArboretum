import type { StemPoint } from './organs';

const rad = Math.PI / 180;

/** Fan stalks around their assigned tips in permanent head order.
 * Reserve space even for cut or unopened heads. Plan in the resting
 * projection so a change in droop never makes a flower switch sides. */
export class Stalks {
  private readonly occupied: { x: number; y: number; radius: number }[] = [];

  place(tip: StemPoint, rest: StemPoint, number: number, radius: number, growth: number): StemPoint {
    const side = number % 2 ? -1 : 1;
    const spread = number === 1 ? 0 : side * (42 + 17 * (Math.floor(number / 2) % 6));
    const length = number === 1 ? radius * 0.85 : radius * 2 + 5 * Math.floor(number / 2);
    let best = -Infinity, turn = spread, reach = length;
    for (const extra of [0, 1, 2]) {
      for (const offset of [0, 35, -35, 70, -70, 110, -110]) {
        const angle = (rest.angle + spread + offset) * rad;
        const distance = length + radius * extra;
        const x = rest.x + distance * Math.cos(angle), y = rest.y + distance * Math.sin(angle);
        let clearance = 1;
        for (const other of this.occupied) {
          const d = ((x - other.x) ** 2 + (y - other.y) ** 2) / (radius + other.radius) ** 2;
          clearance = Math.min(clearance, d);
        }
        const score = clearance - extra * 0.075 - Math.abs(offset) * 0.001;
        if (score > best) {
          best = score;
          turn = spread + offset;
          reach = distance;
        }
      }
      if (best >= 0.85) break;
    }
    this.occupied.push({
      x: rest.x + reach * Math.cos((rest.angle + turn) * rad),
      y: rest.y + reach * Math.sin((rest.angle + turn) * rad), radius,
    });
    const angle = tip.angle + turn;
    return {
      x: tip.x + reach * growth * Math.cos(angle * rad),
      y: tip.y + reach * growth * Math.sin(angle * rad), angle,
    };
  }
}
