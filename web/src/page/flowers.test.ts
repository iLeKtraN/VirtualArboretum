import { expect, test, vi, afterEach } from 'vitest';
import { discovered } from '../../../contract/samples/plant';
import { inFlower } from '../../../contract/samples/garden';
import { api, RefusedError } from './api';
import { eligible, pollenLink, pollenRequest, pollenRoute, withinReach, type Target } from './flowers';

const { id, flowering } = discovered;
const flower: Target = { id, flowering, isOnBranch: false, number: 7 };

test('only the advertised head can get pollen after pruning, including when aggregate pods are zero', () => {
  expect(discovered.looks.flowers.pods).toBe(0);
  expect(eligible(discovered, flower)).toBe(true);
  for (const change of [{ number: 8 }, { number: 9 }, { number: 0 }, { isOnBranch: true }, { flowering: flowering + 1 }, { id: 'other' }]) {
    expect(pollenRequest(discovered, { ...flower, ...change }, 'giver', true, 'request')).toBeNull();
  }
  expect(eligible({ ...discovered, openFlowers: { ...discovered.openFlowers, forPollen: [] } }, flower)).toBe(false);
});

test('a branch can receive pollen independently of its donor and the main head with the same number', () => {
  const plant = inFlower.plants[2]!;
  const target = { id: plant.id, flowering: plant.flowering, isOnBranch: true, number: 1 };
  expect(pollenRequest(plant, target, id, false, 'try')).toEqual({
    from: id, fromBranch: false, onBranch: true, flower: 1, flowering: plant.flowering, requestId: 'try',
  });
  expect(eligible(plant, { ...target, isOnBranch: false })).toBe(false);
  expect(pollenRequest(discovered, flower, plant.id, true, 'other')).toMatchObject({ fromBranch: true, onBranch: false, flower: 7 });
});

test('a donor-first link has no recipient and selected links preserve all four identifiers, including zero', () => {
  expect(pollenRoute('#pollen-' + id)).toEqual({ id });
  for (const target of [flower, { ...flower, isOnBranch: true, number: 0 }]) {
    expect(pollenRoute(pollenLink(target))).toEqual({ id, target });
  }
  expect(pollenRoute('#pollen-' + id + '?2/branch--1')).toBeNull();
});

test('a tap in two 44px targets retains both candidates, and a large bloom keeps its full bounds', () => {
  const small = { x: 10, y: 10, width: 6, height: 6 };
  expect(withinReach(small, 35, 35)).toBe(true);
  expect(withinReach(small, 35.1, 13)).toBe(false);
  expect([small, { ...small, x: 42 }].filter(rect => withinReach(rect, 29, 14))).toHaveLength(2);
  expect(withinReach({ ...small, width: 80 }, 89, 12)).toBe(true);
});

afterEach(() => vi.unstubAllGlobals());

test('a conflict preserves the service explanation and never sends a fallback request', async () => {
  const fetch = vi.fn(async () => Response.json({ detail: 'That flower has withered.' }, { status: 409 }));
  vi.stubGlobal('fetch', fetch);
  const payload = pollenRequest(discovered, flower, 'donor', true, 'retry')!;
  const error = await api.pollinate(id, payload).catch(e => e);
  expect(error).toBeInstanceOf(RefusedError);
  expect(error).toMatchObject({ status: 409, message: 'That flower has withered.' });
  expect(fetch).toHaveBeenCalledExactlyOnceWith('/api/garden/' + id + '/pollen', expect.objectContaining({
    method: 'POST', body: JSON.stringify(payload),
  }));
});
