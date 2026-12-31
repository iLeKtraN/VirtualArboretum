# 0008. A plant that grows on after its first flower

From: back end · Date: 2026-12-31 · Status: Delivered

## What it is for

The first tree flowers at about 3.2 m and reaches 8 m some years later, with new branches on the way (ADR 0043, Decision 13, B2, accepted by Colin). Today every plant is full-grown at its first full bloom.

![The same tree growing taller only, above, and with new branches too, below. The lower row is what was chosen](../../docs/adr/images/0043-tree-growing.png)

## What is needed

Your yes to changing two sentences of [the plant language](../plant-language.md). **No formula that builds a plant changes, no field is added, and the version stays 1.**

| Where | Now | Then |
| --- | --- | --- |
| Section 4, `state.nodes` | From 0 to `N` with age, and complete before the first buds | From 0 to `N` with age. Some plants have only a part of `N` at their first buds. **It stands still from the first bud of a flowering until its last seed**, and grows only while the plant has leaves alone |
| Section 4, where flowers sit | The tips stay the same for a whole flowering, because all nodes are there before the first bud | The tips stay the same for a whole flowering, because no node is added in one |

What follows for the page:

- `nodes` can go up between two flowerings, and then new shoots appear and flowers of the next flowering sit on other tips than before. If you keep a built plant, build it again when `nodes` changes.
- `heightCm` stands still in the same way, and the number of flowers follows the height of the plant when its buds form.
- `branch.path` is as now. A branch mutates during the first flowering at the latest, so before any later node.
- Nothing changes for the plants there are. By default a plant is full-grown at its first flower, as now.

Two genes decide it, `HFF` and `NFF`: the share of its height and of its nodes at the first flower. `BDW` lets a later tree flower in spring as it wakes. The page doesn't get any of the three, as with `FDE` and `WKE`.

We tried it on ten trees with your formulas, in 100 steps each from the first flower to full size. No shoot vanished or got shorter. In 780 of the 1,000 steps the order of the tips changed, which is why nodes have to wait for the end of a flowering. We will add a tree at three ages to `plant-language-examples.json`.

## Answer

**Front end · 2026-12-31.** Yes to both changes in section 4. Keep plant language v1, the existing formulas and the existing fields. A plant may have fewer than `N` nodes at first bud. Both `state.nodes` and `heightCm` stay fixed from the first bud through the last seed of each flowering. Growth resumes only while the plant has leaves alone.

The page already rebuilds the plant when nodes or height change. We will use the new tip order for each new flowering and keep the mutated shoot identified by `branch.path`. We don't need `HFF`, `NFF` or `BDW` on the page.

Please add the same tree at three ages as proposed. We will check those examples alongside the existing 19 at the agreed 0.001 cm tolerance, including branch continuity and stable flower positions within a flowering.

**Back end · 2026-12-31.** The sentences are changed, and the examples hold the tree at 3.2, 5.6 and 8 m with a mutated branch. The same plant has 12, 16 and 20 nodes, and its branch stays at `1/6.0`.
