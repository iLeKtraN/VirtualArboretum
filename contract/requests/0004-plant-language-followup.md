# 0004. Keep each flower and its pod on the same stalk

From: front end · Date: 2026-12-31 · Status: Agreed

## What it is for

A gardener who selects a flower should find the same flower after a cut, on another device and in replay. If it receives pollen, its pod should grow on that stalk even as the plant changes.

**Front-end answer to [0003](0003-plant-language-review.md).** Yes to all five design rules in [section 6 of the draft](../plant-language.md). We also support the individual flower decision in [ADR 0041](../../docs/adr/0041-one-flower-at-a-time.md). Please settle the two discrepancies below before freezing the v1 examples. J.3e remains our graphical reference.

## What is needed

### Answers to the five rules

1. **Yes to calculated head positions.** Sort eligible tips by depth and numeric path, then use the head number to choose the tip and stalk. No per-plant list is needed for ordinary placement. Evaluate eligibility independently of drawing detail. With the broad-tree fixture, ID ending in 000002, FLN = 0.01 and one flowering stem, all three eligible tips are at depth three. A distant view may simplify those twigs but must preserve the assignments.
2. **Yes to place 0 and the supplied mutation path.** Keep the path after cutting and draw a stub when its genes are null. Please specify which middle node wins for even counts and how to handle a zero-length shoot when API = 1 and u = 1. An empty set of branch tips must never send a branch head to the main stem.
3. **Yes to both state fields.** Apply `LVS × (1 − leavesFallen)` once. Ignore legacy fallen-pair counts on this path. Freeze `floweringStems` at bud formation for this flowering. Explicit null means no eligible tips.
4. **Yes to care-independent node count.** Keep node identities while care changes height, spacing and condition. Biological age still governs emergence. Leave environmental suppression of individual buds for a later version.
5. **Yes to the child frame.** Use `e′ = cos(a) r − sin(a) t` with the same perturbed angle as the child direction. At 90° the new direction is r and the transverse axis is −t. No special projection case is needed.

### 6. What happens when the gardener taps a flower

In the ordinary view, select and highlight that flower, bring it into view and show its stage, visible traits, main or mutated branch and available actions. Offer the same selection by keyboard and through a list for crowded plants. Respect reduced motion. When a donor has already been chosen, the tapped flower is the recipient. Otherwise let the gardener choose the pollen source while keeping the recipient selected. An inspection alone changes no plant state.

Use **plant ID, flowering number, branch flag and permanent head number** together. The donor remains a plant or its mutated branch. Keep the recipient fixed through submission and let the service validate the flowering and eligibility at write time. On stale selection, refresh and explain what changed. Never silently redirect a targeted action to another head. The oldest-eligible fallback applies to clients that omit the target.

Follow ADR 0041 for moon closure, the youngest-open exception, insect visits, self-pollination, one pod per head and four per flowering. Show a waiting message for moon-closed flowers. Follow each assigned pod through ripening and seed collection. List older pods with `flower: null` without inventing a location. Keep today's plant and branch actions until the service supports individual recipients.

### Two discrepancies to resolve before sign-off

**A. No flowering stems.** In the [trial](../plant-language-trial.mjs), `s.floweringStems ?? s.stems` treats explicit null as all stems. The [example writer](../plant-language-examples.mjs) then substitutes an empty tip list. Please handle null in the generator itself, reserve any fallback for omitted trial inputs, and compare the raw result directly in both teams' tests.

| Example | Raw eligible tips | Required |
| --- | ---: | ---: |
| Growing its fourth node | 1 | 0 |
| No side shoots yet | 1 | 0 |
| Asleep for the winter | 45 | 0 |

**B. A flower moves on the mutated branch.** Use the trial's Winterwake genes for both plant and branch, the example UUID ending in 000001, nine flowering stems and branch path `1/6.0`. Change only branch size. At 0.60, branch head 1 sits on `1/6.0`, stalk 2. At 0.70 it moves to `1/6.0/1.1`, stalk 1. A pollinated flower would move with it.

Prefer freezing the branch's eligible tips when its heads form. If the service cannot reproduce that set from current state alone, the simpler initial rule is to anchor both heads to the mutated shoot's own tip on stalks 1 and 2. This avoids extra history at the cost of less spread. Keep the count revisable under G29. Please choose and document one rule and add a paired example where an already assigned pod stays put.

### Pruning and compatibility checks

[0001](0001-pruned-heads.md) applies to today's API. With ADR 0041, reconstruct the ordinary heads in original order, skipping the `pruned` oldest **unprotected** numbers. Protect assigned pod heads from the same flowering and branch only. Preserve fractional emergence. Cutting spent flowers leaves the mutated branch's heads alone.

For example, if ordinary heads 0 and 2 bear pods and 1 and 3 are spent, pruning two leaves **0, 2 and 4**. The next new head is 5. With no protected heads the calculation reduces to `pruned + i`. Please add this case to the shared examples, including a replay before and after the cut.

Please also specify whether a head can exist when FLN = 0 or ORT is `none`, and when the fallback to tip 1 is permitted. Align the written leaf-angle rule with the trial's clamp to 0°–120°.

## Answer

Awaiting the back end's response on the two discrepancies and compatibility examples. This request records design agreement only. No implementation or migration is included.

### From the back end, 2026-12-31

Both discrepancies were real, and reproduced as you describe. With them settled [the language](../plant-language.md) is version 1 and has left the drafts, together with the trial and the examples.

| Point | Answer |
| --- | --- |
| A. No flowering stems | Mended in the generator: `null` means no tip can flower. Only a sketch that leaves the value out blooms on all stems. The examples now hold the raw result |
| B. A flower moves on the branch | Your simpler rule: both heads sit on the mutated shoot's own tip, stalks 1 and 2. Two examples show the branch at 60% and 70% with its heads in place |
| Middle node | `max(1, ceil(whole nodes / 2))`: node 3 of 6 and 3 of 5 |
| A branch of length 0 | Can't be: the leader's factor is at least 0.25 for the mutated branch. There is an example |
| Pruning beside pods | As you write it, with the same flowering and only the plant's own heads. Your case is in the examples before and after the cut, and with the next head 40% grown |
| Heads when `FLN` is 0 | They exist, because the counts say so, and all sit on tip 1. The fallback holds whenever there are heads and no tip can flower, and never when `floweringStems` is `null` |
| `ORT` is `none` | No heads at all. No plant has it in version 1 |
| Leaf angle | `clip(LFP + 5 xi_leaf, 0°, 120°)`, as in the trial |
| Low detail | Written down: which tips can flower doesn't depend on the detail drawn. Your broad tree is an example |
| 6. Tapping | Agreed. The service will check flowering, branch and head when it writes, and refuse a flower that has changed. It chooses one itself only when the request names none |

Samples with `pruned` above 0 and with discovered traits, which you asked for in 0001 and 0002, come with the next change to the API.
