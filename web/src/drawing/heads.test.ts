import { expect, test } from 'vitest';
import { examples } from '../../../contract/plant-language-examples.json';
import { discovered } from '../../../contract/samples/plant';
import { samples } from '../../preview/samples';
import { twoFlowerings } from '../../../contract/samples/replay-pods';
import { liveLooks, replayMoments } from '../page/liveLooks';
import { describe } from './describe';
import { drawPlace } from './garden';
import { headSlots } from './heads';
import { between } from './picture';
import { drawPlant } from './plant';

test.each(examples.filter((example) => example.flowers))('head numbering matches the language: $title', ({ flowers, expected }) => {
  const { pruned, count, pods } = flowers!;
  const slots = headSlots({
    buds: count, pruned, opened: 0, spent: 0, pods: 0,
    sites: { flowering: 1, ordinary: pods, branch: [] },
  });
  expect(slots.flatMap((index, number) => index === null ? [] : [number])).toEqual(expected.heads.map(({ head }) => head));
});

test('the live sample places a pod on 8 in both views even when the aggregate count is zero', () => {
  const looks = liveLooks(discovered);
  expect(looks.flowers.pods).toBe(0);
  expect(describe(looks)).toContain('one seed pod');
  for (const svg of [drawPlant(looks, discovered.id), drawPlace('greenhouse', { looks, id: discovered.id }, null, 0)]) {
    expect(svg.match(/class="cut-stalk"/g)).toHaveLength(7);
    expect(svg.match(/data-pod/g)).toHaveLength(1);
    expect(svg).toContain('data-head="8" data-pod="true"');
    expect(svg).toContain('data-head="7">');
    expect(svg).toContain('data-head="9">');
  }
});

test.each(['Yellow branch', 'Shrub with a red branch'])('%s keeps ordinary and branch pods separate', (name) => {
  const pod = discovered.pods[0]!;
  const plant = samples[name]!;
  const looks = liveLooks({
    looks: { ...plant, flowers: { buds: 3.4, opened: 3, spent: 2, pods: 3, pruned: 2 } },
    flowering: 2,
    pods: [
      { ...pod, flower: { isOnBranch: false, number: 1 } }, // previous flowering
      { ...pod, flowering: 2, flower: null },
      { ...pod, flowering: 2, isOnBranch: true, flower: { isOnBranch: true, number: 0 } },
      { ...pod, flowering: 2, flower: { isOnBranch: false, number: 2 } },
    ],
  });
  expect(headSlots(looks.flowers)).toEqual([null, null, 0, 1, 2, 3]);
  const svg = drawPlant(looks, 'a');
  expect(svg.match(/data-pod/g)).toHaveLength(2);
  expect(svg).toContain('data-branch-head="0" data-pod="true"');
  expect(svg).toContain('data-head="2" data-pod="true"');
  expect(describe(looks)).toContain('one spent flower');
});

test('replay protects the right pods in each flowering, only from pollination onwards', () => {
  const moments = replayMoments(twoFlowerings);
  const cuts = moments.filter((moment) => moment.looks.flowers.pruned === 2);
  expect(cuts.map((moment) => moment.flowering)).toEqual([1, 1, 2, 2]);
  for (const { looks } of cuts) {
    expect(looks.flowers.sites?.ordinary).toEqual([0, 2]);
    expect(headSlots(looks.flowers).slice(0, 5)).toEqual([0, null, 1, null, 2]);
  }
  const [early, later] = replayMoments({ ...twoFlowerings, pods: [{ ...twoFlowerings.pods[0]!, pollinatedAt: moments[1]!.at }] });
  expect(between(early!.looks, later!.looks, 0.99).flowers.sites?.ordinary).toEqual([]);
  expect(later!.looks.flowers.sites?.ordinary).toEqual([0]);
});

test('repeated cuts skip protected heads and the next flowering reuses numbers', () => {
  const after = samples['After cutting 1 and 3']!;
  const next = { ...after, flowers: { ...after.flowers, pruned: 3, buds: 2.4 } };
  expect(headSlots(next.flowers)).toEqual([0, null, 1, null, null, 2]);
  const reset = liveLooks({ looks: { ...after, flowers: { ...after.flowers, pruned: 0 } }, flowering: 2, pods: [] });
  expect(between(next, reset, 0.9).flowers).toEqual(next.flowers);
  expect(headSlots(between(next, reset, 1).flowers)).toEqual([0, 1, 2]);
  expect(between(after, samples['Head 5 growing']!, 0.5).flowers.sites).toEqual(after.flowers.sites);
});
