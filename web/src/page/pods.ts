import type { Plant, Pod } from './api';
import { make } from './html';
import { count, formatDate, formatDateAndYear } from './words';

export const seedsInAPod = 3;
const mostPods = 4;

/**
 * The pods on a plant and what can be done with them (phase 3, F14 to F20). Nothing if there is nothing to say yet.
 * @param isListOpen Whether the list of older pods is open, because the gardener opened it before.
 */
export function podsPart(plant: Plant, isListOpen: boolean, onOpen: (pod: Pod) => void): (Node | string)[] {
  // A plant that flowers again keeps its older pods until they are empty.
  const now = plant.pods.filter(({ flowering }) => flowering === plant.flowering);
  const earlier = plant.pods.filter(({ flowering, kept }) => flowering < plant.flowering && kept.length < seedsInAPod);
  const canPollinate = (plant.openFlowers.plant || plant.openFlowers.branch) && now.length < mostPods;
  if (now.length + earlier.length === 0 && !canPollinate && !plant.rejectsOwnPollen) {
    return [];
  }
  const listed = (pods: Pod[]): Node | string => pods.length === 0 ? '' : make('ul', {}, ...pods.map((pod) => make('li', {},
    make('p', { id: `pod-${pod.id}` }, describePod(pod, new Date())),
    pod.isRipe && pod.kept.length < seedsInAPod
      ? make('button', { type: 'button', 'data-pod': pod.id, 'aria-describedby': `pod-${pod.id}`, onclick: () => onOpen(pod) }, pod.kept.length === 0 ? 'Open the pod' : pod.kept.length === seedsInAPod - 1 ? 'Take the last seed' : 'Take the others')
      : '')));
  const words = [
    now.length > 0 ? `${count(now.length, 'pod')} of at most ${mostPods}. ${ripeness(now, plant.condition === 'dead')}` : canPollinate || earlier.length === 0 ? 'None yet.' : '',
    plant.rejectsOwnPollen ? "It doesn't take its own pollen." : '',
  ].filter((sentence) => sentence !== '').join(' ');
  return [
    make('h2', {}, 'Pods'),
    words === '' ? '' : make('p', {}, words),
    listed(now),
    earlier.length === 0 ? '' : make('details', { open: isListOpen },
      make('summary', {}, `From earlier flowers, ${earlier.length === 1 ? 'one ripe pod still has seeds' : `${earlier.length} ripe pods still have seeds`}`),
      listed(earlier.sort((one, other) => Date.parse(other.pollinatedAt) - Date.parse(one.pollinatedAt)))),
    canPollinate ? make('a', { href: `#pollen-${plant.id}` }, 'Put pollen on it') : '',
  ];
}

/** Pods that were never opened, whose seeds are lost with the plant (ADR 0036, B6). */
export const unopened = (plant: Plant): Pod[] => plant.pods.filter(({ kept }) => kept.length === 0);

function ripeness(pods: Pod[], isDead: boolean): string {
  const isOne = pods.length === 1;
  return pods[0]!.isRipe ? (isOne ? 'It is ripe.' : 'They are ripe.')
    : isDead ? (isOne ? 'It never got ripe.' : 'They never got ripe.')
    : `${isOne ? 'It gets' : 'They get'} ripe when the last flowers are over.`;
}

const ways: Record<Pod['way'], string> = { by_hand: 'by hand on ', by_insects: 'brought by insects on ', by_itself: '' };

function describePod(pod: Pod, now: Date): string {
  const at = new Date(pod.pollinatedAt);
  const when = at.getFullYear() === now.getFullYear() ? formatDate(at) : formatDateAndYear(at);
  const from = `${pod.isOwnPollen ? 'Its own pollen' : `Pollen from ${pod.pollen === null ? 'an unknown plant' : pod.pollen.name ?? 'a plant without a name'}`}${pod.isPollenFromBranch ? ', from its mutated branch' : ''}`;
  const kept = pod.kept.length === 0 ? ''
    : pod.kept.length === seedsInAPod ? ' You kept all three seeds.'
    : ` You kept ${count(pod.kept.length, 'seed')}.`;
  return `${from}, ${ways[pod.way]}${when}.${pod.isOnBranch ? ' It is on the mutated branch.' : ''}${pod.seedsAre === null ? '' : ` Its seeds are called ${pod.seedsAre}.`}${kept}`;
}
