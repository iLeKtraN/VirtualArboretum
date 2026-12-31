import type { Looks } from '../drawing/looks';
import type { Moment, Plant, ReplayedLife, ReplayPod } from './api';

/** Keep unplaced and earlier pods in the list only. A branch has its own numbering. */
export function liveLooks({ looks, flowering, pods, dna }: Pick<Plant, 'looks' | 'flowering' | 'pods'> & Partial<Pick<Plant, 'dna'>>): Looks {
  return { ...withPods(looks, flowering, pods), dna };
}

export function replayMoments({ moments, pods }: ReplayedLife): Moment[] {
  return moments.map((moment) => {
    const at = Date.parse(moment.at);
    return { ...moment, looks: withPods(moment.looks, moment.flowering, pods, at) };
  });
}

function withPods(looks: Looks, flowering: number, pods: ReplayPod[], at = Infinity): Looks {
  const ordinary: number[] = [];
  const branch: number[] = [];
  for (const pod of pods) {
    if (pod.flowering === flowering && pod.flower !== null && Date.parse(pod.pollinatedAt) <= at) {
      (pod.flower.isOnBranch ? branch : ordinary).push(pod.flower.number);
    }
  }
  return { ...looks, flowers: { ...looks.flowers, sites: { flowering, ordinary, branch } } };
}
