// All weather values are local art controls. No biological state is advanced here.
export type Light = 'Day' | 'Dusk' | 'Night';
export const rainfall = [0, .2, .55, 1] as const;

export class Climate {
  time = 0;
  light: Light = 'Day';
  rain = 0;
  wind = .44;
  clouds = .36;
  direction = 1;
  litter = true;
  wildlife = true;
  shelter = true;
  inside = false;

  // Keep the atmosphere continuous when sliders change or the wind reverses.
  air = 0;
  water = 0;
  dark = 0;
  amber = 0;
  speed = this.wind;
  private outdoorWet = 0;
  get wet() { return this.inside ? 0 : this.outdoorWet; }
  private lastGust = -100;

  gust() {
    this.lastGust = this.time;
  }

  advance(dt: number, snap = false) {
    const blend = snap ? 1 : 1 - Math.exp(-dt * 2);
    this.time += dt;
    this.water += (this.rain - this.water) * blend;
    this.dark += ((this.light === 'Night' ? 1 : 0) - this.dark) * blend;
    this.amber += ((this.light === 'Dusk' ? 1 : 0) - this.amber) * blend;
    this.speed += (this.wind * this.direction - this.speed) * blend;
    this.air += dt * this.speed;
    const load = this.water ** 2;
    const response = load > this.outdoorWet ? 1.7 : 4.5;
    this.outdoorWet += (load - this.outdoorWet) * (snap ? 1 : 1 - Math.exp(-dt / response));
  }

  // Wind travels across roots in world space. Samples at neighbouring plants
  // share the same passing front, with a lag for stiff, heavier branches.
  flow(x: number, z: number, lag = 0) {
    const t = this.time - lag;
    const phase = x * .47 + z * .17 - this.air * 3 + lag * this.speed * 3;
    const pulse = Math.max(0, Math.cos(phase * .4)) ** 6;
    const local = .47 + .19 * Math.sin(phase) + .12 * Math.sin(phase * 2.7 + t) + pulse * .63;
    const surge = (t - this.lastGust) * 6 - x * this.direction - 4 - z * .32;
    const gust = Math.exp(-surge * surge / 10) * this.direction;
    return (this.inside ? .055 : 1) * (this.speed * local + gust);
  }

  // A value of one is a variable breeze. Avoid unbounded deflection in a gust.
  bend(x: number, z: number, height: number, seed: number) {
    const sway = this.flow(x, z, height * .075);
    const flutter = Math.sin(this.time * 4.3 + seed) * Math.abs(sway) * .09;
    return Math.tanh(sway + flutter);
  }

  get cover() {
    return Math.min(1, this.clouds * .73 + this.water * .83);
  }
}
