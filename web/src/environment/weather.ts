import type { Environment, Plant } from '../page/api';

const clamp = (n: number) => Math.min(1, Math.max(0, n));

export function nearestBearing(from: number, towards: number): number {
  return towards + 360 * Math.round((from - towards) / 360);
}

/** Visual targets only. Null observations disable their effects. */
export function observation({ sky, weather }: NonNullable<Environment['outdoors']>) {
  const speed = sky?.windMetresPerSecond;
  const wind = sky?.windFromDegrees == null || speed == null ? null : {
    towards: (sky.windFromDegrees + 180) % 360,
    speed, gust: Math.max(0, (sky.gustMetresPerSecond ?? speed) - speed),
  };
  const frost = weather.temperature < 0;
  return {
    wind, frost,
    high: sky?.cloudCoverHigh ?? 0, middle: sky?.cloudCoverMiddle ?? 0, low: sky?.cloudCoverLow ?? 0,
    haze: sky?.visibilityMetres == null ? 0 : clamp(1 - sky.visibilityMetres / 10000),
    precipitation: weather.rainMillimetres < 0.1 ? null : frost ? 'snow' as const : 'rain' as const,
    density: clamp(0.35 + weather.rainMillimetres / 10),
  };
}

export type Observation = ReturnType<typeof observation>;

function target(o: Observation, bearing: number) {
  return {
    bearing: o.wind ? nearestBearing(bearing, o.wind.towards) : bearing,
    speed: o.wind?.speed ?? 0, gust: o.wind?.gust ?? 0,
    rain: o.precipitation === 'rain' ? o.density : 0,
    snow: o.precipitation === 'snow' ? o.density : 0,
    frost: Number(o.frost), haze: o.haze, high: o.high, middle: o.middle, low: o.low,
  };
}

const seconds = { bearing: 15, speed: 15, gust: 15, rain: 7, snow: 7, frost: 15, haze: 35, high: 35, middle: 35, low: 35 };
type Channel = keyof typeof seconds;
const channels = Object.keys(seconds) as Channel[];

/** World axes in metres, independent of camera, pixel density and renderer.
 * East is +X and north is -Z, as in the spatial garden. */
export class WeatherField {
  private readonly start;
  private readonly end;
  private readonly elapsed = { ...seconds };
  readonly current;
  time = 0;
  east = 0;
  north = 0;

  constructor(o: Observation) {
    this.current = target(o, 0);
    this.start = { ...this.current };
    this.end = { ...this.current };
  }

  observe(o: Observation) {
    const next = target(o, this.current.bearing);
    for (const key of channels) {
      // A minute refresh or a care action must not prolong an unrelated fade.
      if (next[key] === this.end[key]) continue;
      this.start[key] = this.current[key];
      this.end[key] = next[key];
      this.elapsed[key] = 0;
    }
  }

  settle() {
    Object.assign(this.current, this.end);
    Object.assign(this.elapsed, seconds);
  }

  get moving() {
    const c = this.current;
    return !!(c.speed || c.gust || c.rain || c.snow) || channels.some(k => this.elapsed[k] < seconds[k]);
  }

  /** A passing pulse bounded by the hourly peak, not a forecast of gust timing. */
  flow(east = 0, north = 0) {
    const { bearing, speed, gust } = this.current;
    const angle = bearing * Math.PI / 180;
    const x = Math.sin(angle), n = Math.cos(angle);
    const along = x * east + n * north;
    const phase = this.time - along / Math.max(2, speed);
    const pulse = Math.max(0, Math.cos((phase - 5) * Math.PI / 8)) ** 12;
    const strength = speed + gust * pulse;
    const flutter = 0.74 + 0.16 * Math.sin(phase * 2.3) + 0.1 * Math.sin(phase * 4.7);
    const bend = Math.tanh(strength * flutter / 8) * (1 - this.current.frost * 0.25);
    return { east: x * strength, north: n * strength, bendEast: x * bend, bendNorth: n * bend };
  }

  /** Integrate displacement, so turning or slowing never teleports the clouds. */
  advance(dt: number) {
    if (!Number.isFinite(dt) || dt <= 0) return;
    if (dt > 5) {
      this.settle(); // resume without replaying a suspended tab
      return;
    }
    const steps = Math.ceil(dt * 30);
    const step = dt / steps;
    let previous = this.flow();
    for (let i = 0; i < steps; i++) {
      this.time += step;
      for (const key of channels) {
        if (this.elapsed[key] >= seconds[key]) continue;
        this.elapsed[key] = Math.min(seconds[key], this.elapsed[key] + step);
        const t = this.elapsed[key] / seconds[key];
        this.current[key] = t === 1 ? this.end[key]
          : this.start[key] + (this.end[key] - this.start[key]) * t * t * (3 - 2 * t);
      }
      const wind = this.flow();
      this.east += (previous.east + wind.east) * step / 2;
      this.north += (previous.north + wind.north) * step / 2;
      previous = wind;
    }
  }
}

/** The plant supplies its season. A bare, sleeping crown catches less wind. */
export function windResponse({ condition, winter, looks, dna }: Pick<Plant, 'condition' | 'winter' | 'looks' | 'dna'>) {
  if (condition === 'dead' || looks.heightCm <= 0) return 0;
  const leaves = looks.leafPairs > 0 ? clamp(1 - looks.fallenLeafPairs / looks.leafPairs) : 0;
  const leafSize = clamp(dna?.state.leafSize ?? looks.bush?.leafSize ?? 1);
  const stiffness = clamp(dna?.genes.WOD ?? 0);
  return (0.26 + leaves * leafSize * 0.74) * (winter?.isAsleep ? 0.4 : 1) * (1 - stiffness * 0.45);
}
