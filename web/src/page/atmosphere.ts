import { getMoonPosition, getPosition } from 'suncalc';
import { css, mix, rgb } from '../drawing/colour';
import type { Environment } from './api';

// Reuse only the active garden's formatter. Recheck the device zone on fallback.
let clock: Intl.DateTimeFormat | undefined;
let clockZone: string | undefined;

export function gardenClock(at: string, zone: string | null) {
  const options: Intl.DateTimeFormatOptions = { hour: 'numeric', minute: '2-digit', timeZoneName: 'short' };
  const date = new Date(at);
  if (zone) {
    try {
      if (!clock || zone !== clockZone) {
        clock = new Intl.DateTimeFormat(undefined, { ...options, timeZone: zone });
        clockZone = zone;
      }
      return 'Garden time ' + clock.format(date);
    } catch (error) {
      if (!(error instanceof RangeError)) throw error;
    }
  }
  return 'Device time ' + new Intl.DateTimeFormat(undefined, options).format(date);
}

const clamp = (x: number) => Math.max(0, Math.min(x, 1));
export function nearestBearing(from: number, towards: number): number {
  const delta = ((towards - from) % 360 + 540) % 360 - 180;
  return from + delta;
}

const radians = Math.PI / 180;

// Compress the sky into an east (left) to west (right) panorama.
// Keep the disc within the frame at the zenith and hide it below the horizon.
function project({ altitude, azimuth }: { altitude: number; azimuth: number }) {
  return {
    x: 50 - 43 * Math.sin(azimuth * radians) * Math.cos(altitude * radians),
    y: 77 - 65 * Math.sin(altitude * radians),
    strength: clamp(altitude / 2),
  };
}

export function atmosphere(env: Environment, centre: [number, number] | null) {
  if (!env.outdoors) return null;
  const { sky, weather, isDaylight } = env.outdoors;
  const at = new Date(env.worldTime);
  const solar = centre && getPosition(at, ...centre);
  const lunar = centre && getMoonPosition(at, ...centre);
  const altitude = solar?.altitude ?? (isDaylight ? 45 : -18);
  const dusk = clamp((2 - altitude) / 12);
  const dark = dusk * dusk * (3 - 2 * dusk);
  const warmth = Math.exp(-(((altitude - 2) / 12) ** 2));
  const wet = weather.rainMillimetres >= 0.1;
  const cover = sky?.cloudCover;
  const low = sky?.cloudCoverLow ?? 0;
  const haze = sky?.visibilityMetres == null ? 0 : clamp(1 - sky.visibilityMetres / 10000);
  // A neutral wash when total cover is unknown. Never manufacture a clear disc.
  const high = sky?.cloudCoverHigh ?? 0;
  const middle = sky?.cloudCoverMiddle ?? 0;
  // High cirrus scatters the light. A lower bank at the same cover blocks it.
  // Only discount the part of the veil unsupported by a lower observation.
  const thin = high * (1 - Math.max(low, middle));
  const veil = Math.max((cover ?? 0.75) * (1 - thin * 0.48), low, middle * 0.8, wet ? 0.76 : 0);
  const transmission = cover == null ? 0 : (1 - veil ** 2) * (1 - haze);
  const fraction = (1 - Math.cos(2 * Math.PI * env.moonPhase)) / 2;
  const moonlight = fraction * dark * transmission * clamp((lunar?.altitude ?? 0) / 9);
  const sunlight = transmission * clamp(altitude / 5) * Number(!!solar);
  const key = moonlight > sunlight ? lunar : solar;
  const power = Math.max(sunlight, moonlight * 0.65);
  const source = key && power > 0 ? project(key) : { x: 50, y: 50 };
  function paint(day: string, amber: string, grey: string, night: string) {
    const skyColour = mix(mix(rgb(day), rgb(amber), warmth), rgb(grey), cover == null ? 1 : veil * 0.8);
    return css(mix(skyColour, mix(rgb(night), rgb('#7293b5'), moonlight * 0.32), dark));
  }
  const speed = sky?.windMetresPerSecond;
  const wind = sky?.windFromDegrees == null || !speed ? null : {
    towards: (sky.windFromDegrees + 180) % 360,
    speed, gust: Math.max(0, (sky.gustMetresPerSecond ?? speed) - speed),
  };
  return {
    top: paint('#397fb9', '#b8bdb8', '#627582', '#09132e'),
    horizon: paint('#ecf7f0', '#ffb57e', '#d5dbd9', '#485a78'),
    ridge: paint('#335d54', '#80765b', '#4a6065', '#0c1629'),
    mist: paint('#edf7f8', '#ffe2bf', '#dae0df', '#516889'),
    cloudLight: paint('#fffef6', '#ffebca', '#edf0ef', '#748bad'),
    cloudShade: paint('#99aec1', '#b9988a', '#637482', '#17213c'),
    glow: paint('#fff6cd', '#ffcc91', '#cdd6db', '#a7d9ff'),
    source: source.x, elevation: source.y, power, warmth: warmth * sunlight, moonlight,
    high, middle, low,
    haze, wind, transmission, stars: dark * transmission,
    sun: solar && project(solar), moon: lunar && project(lunar), fraction,
    precipitation: wet ? weather.temperature < 0 ? 'snow' : 'rain' : null,
    density: clamp(0.35 + weather.rainMillimetres / 10),
  };
}
