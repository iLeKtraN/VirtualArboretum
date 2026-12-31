# 0041. One flower at a time

Date: 2026-12-31 · Status: **Accepted** by Colin 2026-12-31 as recommended (1A, 2A, 3A, T1 to T6). T3 holds for the start and is to be looked at again (`KNOWN-GAPS.md` G29) · Amends ADR 0036 (B3, B4, B5), ADR 0040 (which heads a cut takes) and F14 to F18 of `../spec/phase-3.md`. Nothing is built

## Context

Today pollen goes to a plant, or to its mutated branch. The plant then has a pod, but nobody knows on which flower: the pods in the drawing are decoration. The new drawing gives every flower a fixed place (`contract/plant-language.md`, "Which tip bears which head"), and Colin wants a tap to act on the flower that was tapped: that one gets the pollen, and its pod grows there.

Heads already have numbers for a whole flowering (ADR 0040). So a pod needs only one thing more: the number of its head.

## Decision 1. Pruning and a flower that bears a pod

A cut takes the oldest spent heads. The oldest are also the likeliest to bear a pod.

| Option | For | Against |
| --- | --- | --- |
| **A. The cut leaves heads with a pod (recommended)** | No seeds are ever lost by care, as now. It is what a gardener does who wants seeds | The plant core has to be told which heads bear a pod |
| B. The cut takes the pod too | Simplest. A real choice between more flowers and seeds | One tap on "cut spent flowers" can lose a cross that took days |
| C. As B, but it asks first | The choice, without the accident | One more question each time, and a replay has to know the answer |

With A nothing new has to be stored about cuts: the heads that were cut are the `pruned` oldest ones that bear no pod from the same flowering.

## Decision 2. Which flower an insect visits

| Option | For | Against |
| --- | --- | --- |
| **A. Any open flower without a pod, drawn from the garden's fixed seed (recommended)** | Pods turn up all over the plant. The same whenever anyone looks | How many heads were open has to be known for each hour, so the plant's life is worked out again from its log, as is done now for mutated branches. How long that takes has to be measured |
| B. Always the oldest open one | A little simpler | Pods always low down in the order. The same work per hour as A |

## Decision 3. How many pods

| Option | For | Against |
| --- | --- | --- |
| **A. One for each flower, and four for each flowering as now (recommended)** | F16 stays, and so does the balance of seeds | A plant in full flower refuses pollen after four |
| B. One for each flower, without another limit | No refusal | An annual of 60 cm has nine flowers, so up to 27 seeds; Winterwake far more. The drawer overflows and crosses lose their weight |

## Small rules

| | Rule | Instead |
| --- | --- | --- |
| **T1.** Which flowers can get pollen | One that is open, isn't more withered than not, and has no pod. The youngest open one always counts, so a plant in flower always has a flower to choose, unless that one bears a pod already | Any that has opened, withered or not |
| **T2.** Where pollen comes from | A plant or its mutated branch, as now. All flowers of a plant have the same genes, so which one gives it makes no difference | The giver's flower is noted too |
| **T3.** The mutated branch | It has two flowers of its own, as in the Journal's drawing, numbered 0 and 1, both on the branch's own tip, so that they stay put while it grows (request 0004). "Cut spent flowers" leaves them | As many as its shape has tips, which the server would have to work out. Or a number that grows with the plant's size. **Still open** (Colin: "Start with 2 but note that it is still an open decision to reconsider later"): two flowers look few on a large shrub or tree |
| **T4.** Pollen of its own at the end (F16) | The pod grows on the youngest flower | The oldest |
| **T5.** Pods from before | They keep their seeds and have no flower. The page lists them, as now | A flower is made up for them |
| **T6.** Full-moon flowers | No change: closed ones can't be chosen (B28) | |

## What changes

- **Database:** migration 0023, one column `head_number` in `pollination`, empty for all rows there are, and a unique index, so that a flower bears one pod. It goes with 0021 and 0022, which wait.
- **API:** `flower` (branch or not, and the number) for every pod, `null` for the ones from before. Pollinating takes a flower's number. Without one the server takes the oldest that can get pollen, so today's page works on.
- **Drawing:** the front end lets a flower be tapped, and draws a pod where one grows. Until the new drawing is there, nothing changes for the gardener.
- **How plants live:** no change to stress, stages or lifespan.

## Order

After the plant core has the new language (ADR 0039, Order 2), and before migration 0021 is applied, so that all of them need one go-ahead. The spec's rules F14 to F18 say it since version 1.3 (Phase 3).
