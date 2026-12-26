import type { Plant, Pod } from './api';
import { make } from './html';
import { count, formatDate } from './words';

export const seedsInAPod = 3;
const mostPods = 4;

/** The pods on a plant and what can be done with them (phase 3, F14 to F20). Nothing if there is nothing to say yet. */
export function podsPart(plant: Plant, onOpen: (pod: Pod) => void): (Node | string)[] {
  const { pods } = plant;
  const isDead = plant.condition === 'dead';
  const canPollinate = (plant.openFlowers.plant || plant.openFlowers.branch) && pods.length < mostPods;
  if (pods.length === 0 && !canPollinate && !plant.rejectsOwnPollen) {
    return [];
  }
  return [
    make('h2', {}, 'Pods'),
    make('p', {}, `${pods.length === 0 ? 'None yet.' : `${count(pods.length, 'pod')} of at most ${mostPods}. ${ripeness(plant, isDead)}`}${plant.rejectsOwnPollen ? " It doesn't take its own pollen." : ''}`),
    pods.length === 0 ? '' : make('ul', {}, ...pods.map((pod) => make('li', {},
      make('p', { id: `pod-${pod.id}` }, describePod(pod)),
      plant.hasRipePods && pod.kept.length < seedsInAPod
        ? make('button', { type: 'button', 'data-pod': pod.id, 'aria-describedby': `pod-${pod.id}`, onclick: () => onOpen(pod) }, pod.kept.length === 0 ? 'Open the pod' : pod.kept.length === seedsInAPod - 1 ? 'Take the last seed' : 'Take the others')
        : ''))),
    canPollinate ? make('a', { href: `#pollen-${plant.id}` }, 'Put pollen on it') : '',
  ];
}

/** Pods that were never opened, whose seeds are lost with the plant (ADR 0036, B6). */
export const unopened = (plant: Plant): number => plant.pods.filter(({ kept }) => kept.length === 0).length;

function ripeness(plant: Plant, isDead: boolean): string {
  const isOne = plant.pods.length === 1;
  return plant.hasRipePods ? (isOne ? 'It is ripe.' : 'They are ripe.')
    : isDead ? (isOne ? 'It never got ripe.' : 'They never got ripe.')
    : `${isOne ? 'It gets' : 'They get'} ripe when the last flowers are over.`;
}

const ways: Record<Pod['way'], string> = { by_hand: 'by hand on ', by_insects: 'brought by insects on ', by_itself: '' };

function describePod(pod: Pod): string {
  const from = `${pod.isOwnPollen ? 'Its own pollen' : `Pollen from ${pod.pollen === null ? 'an unknown plant' : pod.pollen.name ?? 'a plant without a name'}`}${pod.isPollenFromBranch ? ', from its mutated branch' : ''}`;
  const kept = pod.kept.length === 0 ? ''
    : pod.kept.length === seedsInAPod ? ' You kept all three seeds.'
    : ` You kept ${count(pod.kept.length, 'seed')}.`;
  return `${from}, ${ways[pod.way]}${formatDate(new Date(pod.pollinatedAt))}.${pod.isOnBranch ? ' It is on the mutated branch.' : ''}${pod.seedsAre === null ? '' : ` Its seeds are called ${pod.seedsAre}.`}${kept}`;
}
