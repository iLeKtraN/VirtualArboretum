// Fills an empty scratch arboretum with plants of every age and condition, to look at the page with
// (web/docs/WORKING-ON-THE-PAGE.md). It signs in, plants through the API, then moves each plant's planting back in time and
// gives it the care it would have had. The next look lives those days as usual.
//   node scripts/plant-trial-garden.mjs
// It only reaches the SQL Server container and database named below, and refuses a garden that has plants.
import { execFileSync } from 'node:child_process';

const address = 'http://127.0.0.1:5100';
const container = 'arboretum-ui-trial';
const database = 'ArboretumUiTrial';
const password = process.env.TRIAL_PASSWORD ?? 'trial-password';
const place = '84be0e3ffffffff'; // around Sydney, where it is the growing season from October to April

// Care comes every so many days until `careUntil` days ago. 0 is never.
const plants = [
  { name: 'Seedling', seed: 'annual-01', days: 2, water: 1, feed: 0 },
  { name: 'Growing', seed: 'annual-02', days: 9, water: 2, feed: 5 },
  { name: 'In flower', seed: 'annual-03', days: 22, water: 2, feed: 5 },
  { name: 'A plant with a rather long name', seed: 'annual-01', days: 22, water: 2, feed: 5 },
  { name: 'Setting seed', seed: 'annual-02', days: 17, water: 2, feed: 5, spot: 'outdoors' },
  { name: 'Seeding too', seed: 'annual-01', days: 20, water: 2, feed: 5, spot: 'outdoors' },
  { name: 'Neighbour', seed: 'annual-03', days: 21, water: 2, feed: 5, spot: 'outdoors' },
  { name: 'Neglected', seed: 'annual-03', days: 14, water: 2, feed: 5, careUntil: 7, spot: 'outdoors' },
  { name: 'Dead', seed: 'annual-02', days: 20, water: 0, feed: 0, spot: 'outdoors' },
  { seed: 'annual-01', days: 0, water: 0, feed: 0, spot: 'outdoors' }, // just planted, without a name
];

let cookie = '';

async function ask(method, path, body) {
  const answer = await fetch(`${address}/api/${path}`, {
    method,
    headers: { 'Content-Type': 'application/json', Cookie: cookie },
    body: body && JSON.stringify(body),
  });
  if (!answer.ok) {
    throw new Error(`${method} ${path}: ${answer.status} ${await answer.text()}`);
  }
  cookie = answer.headers.getSetCookie()[0]?.split(';')[0] ?? cookie;
  return answer.status === 204 ? null : answer.json();
}

function runSql(sql) {
  // The password stays in the container. -b stops at the first error.
  const command = `/opt/mssql-tools18/bin/sqlcmd -C -b -I -S localhost -U sa -P "$MSSQL_SA_PASSWORD" -d ${database}`;
  execFileSync('docker', ['exec', '-i', container, 'bash', '-c', command], { input: `SET XACT_ABORT ON;\nBEGIN TRAN;\n${sql}\nCOMMIT;\n`, stdio: ['pipe', 'ignore', 'inherit'] });
}

function careSql(action, every, { id, days, careUntil = 0 }) {
  return every === 0 ? '' : `
    INSERT dbo.care_event (plant_id, action, occurred_at)
    SELECT p.plant_id, '${action}', DATEADD(HOUR, 1, DATEADD(DAY, s.value, p.planted_at))
    FROM dbo.plant AS p CROSS JOIN GENERATE_SERIES(${every}, ${Math.max(every, days - careUntil - 1)}, ${every}) AS s
    WHERE p.public_id = '${id}' AND s.value < ${days - careUntil};`;
}

runSql('SELECT 1;'); // the scratch database has to be there before anything is planted
await ask('POST', 'session', { password });
if ((await ask('GET', 'garden')).plants.length > 0) {
  throw new Error('This garden has plants already. Start again with an empty database.');
}
await ask('PUT', 'place', { hexagon: place });

for (const { name, seed, spot = 'greenhouse', ...life } of plants) {
  const { plant: { id } } = await ask('POST', 'garden', { seed, name, spot });
  runSql(`
    UPDATE dbo.plant SET planted_at = DATEADD(DAY, -${life.days}, planted_at), state_as_of = DATEADD(DAY, -${life.days}, state_as_of) WHERE public_id = '${id}';
    UPDATE s SET since = DATEADD(DAY, -${life.days}, since), moved_at = DATEADD(DAY, -${life.days}, moved_at)
    FROM dbo.plant_spot AS s JOIN dbo.plant AS p ON p.plant_id = s.plant_id WHERE p.public_id = '${id}';
    ${careSql('water', life.water, { id, ...life })}${careSql('feed', life.feed, { id, ...life })}`);
}

for (const plant of (await ask('GET', 'garden')).plants) {
  console.log(`${plant.spot} ${plant.number}: ${plant.name ?? '(no name)'}, ${plant.stage}, ${plant.condition}`);
}
