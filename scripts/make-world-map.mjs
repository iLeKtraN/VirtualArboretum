// Writes web/src/page/world.ts, the outlines on the map for setting a place, from Natural Earth's public domain data.
// The map hardly ever changes, so its outcome is kept in the repository and the source is no dependency:
//   npm pack world-atlas@2.0.2 && tar xf world-atlas-2.0.2.tgz
//   node scripts/make-world-map.mjs package/countries-50m.json
import { readFileSync, writeFileSync } from 'node:fs';

const world = JSON.parse(readFileSync(process.argv[2], 'utf8'));
const { scale, translate } = world.transform;
const arcs = world.arcs.map((arc) => {
  let [x, y] = [0, 0];
  return arc.map(([dx, dy]) => [(x += dx) * scale[0] + translate[0], -((y += dy) * scale[1] + translate[1])]);
});

// Whole numbers, fifty to a degree, and steps from point to point: short to write, and rounding never adds up.
function path(points) {
  const rounded = points.map(([x, y]) => [Math.round(x * 50), Math.round(y * 50)]);
  const steps = rounded.slice(1).map(([x, y], index) => [x - rounded[index][0], y - rounded[index][1]]).filter(([x, y]) => x !== 0 || y !== 0);
  return steps.length === 0 ? '' : `M${rounded[0].join(' ')}l${steps.flat().join(' ').replaceAll(' -', '-')}`;
}

const pointsOf = (ring) => ring.flatMap((index, place) => {
  const arc = index < 0 ? [...arcs[~index]].reverse() : arcs[index];
  return place === 0 ? arc : arc.slice(1);
});

// A coast that crosses the date line goes on beyond 180 degrees rather than back across the whole map, which the page
// allows for by drawing the world more than once. The one that goes all the way round, Antarctica, closes at the pole.
function unwrap(ring) {
  let shift = 0;
  const points = ring.map(([x, y], index) => {
    const step = index === 0 ? 0 : x - ring[index - 1][0];
    shift += step > 180 ? -360 : step < -180 ? 360 : 0;
    return [x + shift, y];
  });
  const [first, last] = [points[0], points.at(-1)];
  return Math.abs(last[0] - first[0]) > 180 ? [...points, [last[0], 90], [first[0], 90]] : points;
}

const land = world.objects.land.geometries.flatMap((shape) => (shape.type === 'Polygon' ? [shape.arcs] : shape.arcs)).flat()
  .map((ring) => path(unwrap(pointsOf(ring)))).filter((ring) => ring !== '').map((ring) => `${ring}z`);

// An arc that two countries have is the border between them.
const uses = new Map();
for (const country of world.objects.countries.geometries) {
  for (const index of (country.arcs ?? []).flat(Infinity)) {
    const arc = index < 0 ? ~index : index;
    uses.set(arc, (uses.get(arc) ?? 0) + 1);
  }
}
const borders = [...uses].filter(([, count]) => count > 1).map(([arc]) => path(unwrap(arcs[arc])));

writeFileSync(new URL('../web/src/page/world.ts', import.meta.url), `/**
 * Coasts and borders for SVG, in fiftieths of a degree, east and south positive. Made with Natural Earth (public domain) by
 * scripts/make-world-map.mjs, so change that and not this.
 */
export const land =
  '${land.join('')}';
export const borders =
  '${borders.join('')}';
`);
