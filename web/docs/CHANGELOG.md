# Visual experiment changelog

Independent UI study history. Dates are local Git author dates for code milestones. The documentation revision is separate from the main product's version. Keep newer entries first.

## 2026-12-27 · Documentation v1.0

Established the [working set](HANDOFF.md), including the retrospective A–F history, evaluation criteria, rendering architecture, decisions, gaps, proposed roadmap and main-team integration questions. Added a web-level discovery pointer for future sessions. Documentation only. No application, simulation or dependency change.

## 2026-12-27 · F · Woody plants and greenhouse · `3c46a5b`

- Introduced distinct crown balance, branch curvature, multi-stem shrubs and bare-branch inspection.
- Replaced the flat greenhouse grid with an open structure, two staggered raised beds and four pots. Added hanging foliage, warm lamps, exterior weather and location-aware selection.
- Verified 196 tests, type checking and both preview builds. See [handoff](HANDOFF.md#verification) for browser coverage and limitations.

## 2026-12-26 · F · Living Botany · `cd5cff2`, `6d89a3b`

Started from the E baseline. Added Ember, Honeycomb and Pearl, seven stage snapshots, paired journal views and links to the pond. Refined stem curves, sides of attachment, leaf angles and early silhouettes. Checked 191 tests initially and 194 after shape refinements.

## 2026-12-26 · E · The Painted Garden · `15f3a3a`

Introduced a staged autumn pond, distant woodland, bridge, water, foreground planting and decorative textures. Added visual tree shelter and a 68-plant outdoor collection. Colin accepted this visual direction. Published branch `ui-trial/e` and preserved [baseline tag](https://github.com/iLeKtraN/VirtualArboretum/tree/ui-trial/baseline-e). The older A–D worktrees were later retired with approval.

## 2026-12-26 · D · Living Landscape · `56f7f17`

Added animated joints, shared wind, precipitation and recovery, lighting, wildlife, a sheltered greenhouse, pause and reduced motion. D is preserved in E's history.

## 2026-12-26 · C · Landscape comparison · `da51ad7`

Explored painterly and solid 3D views with isolated sample plants and a journal fallback. This started the standalone landscape line from the shared main baseline. C is preserved in E's history.

## 2026-12-26 · B · Garden terraces · `e65a180` through `86b45c9`

Separate seven-commit production-page trial. Added illustrated garden areas, lighting, layout choices, contextual care, integrated controls, swipe and split views, and icon navigation. [Draft PR 51](https://github.com/iLeKtraN/VirtualArboretum/pull/51) closed without merging. The [archive tag](https://github.com/iLeKtraN/VirtualArboretum/tree/ui-trial/archive-b) preserves B, including the [comparison images](https://github.com/iLeKtraN/VirtualArboretum/tree/ui-trial/archive-b/web/trial-review). Its changes are outside the C–F ancestry.

## 2026-12-26 · A · Original application · `2a0560a`

Detached comparison checkout of the main baseline with no independent implementation. The production project continues separately.

## Recovering an earlier study

From a checkout root, inspect the exact revision with `git show --stat <revision>` or a file with `git show <revision>:web/preview/landscape/scene.ts`. For B, inspect `git ls-tree -r --name-only ui-trial/archive-b web/trial-review`. Use the tags or the full revision from Git history if an old branch name is absent. Keep the active worktree intact.
