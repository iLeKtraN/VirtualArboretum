/** Small, locally drawn line icons. The accompanying text supplies the name. */
const paths = {
  menu: 'M3 6h18M3 12h18M3 18h18',
  water: 'M12 2C9 7 5 11 5 15a7 7 0 0 0 14 0c0-4-4-8-7-13ZM8.5 15a3.5 3.5 0 0 0 3 3.5',
  feed: 'M3 21 15 9M7 17Q1 5 14 5q4 0 7-3c1 12-4 19-14 15Z',
  notices: 'M5 11a7 7 0 0 1 14 0q0 4 2 6H3q2-2 2-6ZM10 20q2 3 4 0M12 2v2',
  herbarium: 'M5 3h15v18H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2ZM7 3v18M11 16l5-8m-3 5q-3-5 4-6 .5 6-4 6Z',
  seeds: 'M4 3h16v18H4ZM4 7h16M9 16q-2-5 6-6 1 7-6 6Zm0 0-1 2',
  past: 'M3 4v6h6M3 10a9 9 0 1 1 1 7M12 7v6l4 2',
  place: 'M12 22S4 14 4 9a8 8 0 1 1 16 0c0 5-8 13-8 13ZM15 9a3 3 0 1 1-6 0 3 3 0 1 1 6 0',
  exit: 'M10 3H4v18h6M9 12h12m-5-5 5 5-5 5',
  info: 'M22 12a10 10 0 1 1-20 0 10 10 0 1 1 20 0ZM12 11v6m0-10v.5',
  weather: 'M7 17a4 4 0 0 1-.5-8A6 6 0 0 1 18 10a3.5 3.5 0 1 1 0 7Z',
  sun: 'M17 12a5 5 0 1 1-10 0 5 5 0 1 1 10 0ZM12 2v2m0 16v2M2 12h2m16 0h2M5 5l1 1m12 12 1 1M5 19l1-1M18 6l1-1',
  house: 'M2 10 12 2l10 8M4 9v12h16V9M12 21v-5m0 0q-5 0-5-4 5 0 5 4Zm0 0q0-5 5-5 0 5-5 5Z',
};

export function icon(name: keyof typeof paths): SVGSVGElement {
  const ns = 'http://www.w3.org/2000/svg';
  const svg = document.createElementNS(ns, 'svg');
  svg.setAttribute('viewBox', '0 0 24 24');
  svg.setAttribute('aria-hidden', 'true');
  svg.classList.add('icon');
  const path = document.createElementNS(ns, 'path');
  path.setAttribute('d', paths[name]);
  svg.append(path);
  return svg;
}
