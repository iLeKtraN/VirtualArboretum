# Visual decisions

Retrospective record · 2026-12-27. These decisions describe the UI experiments. The main team's architecture decisions remain in the repository's [architecture guide](../../docs/ARCHITECTURE.md).

| ID | Status | Choice and reasoning | Tradeoff or revisit condition |
| --- | --- | --- | --- |
| D1 | Approved direction | Use E's layered painterly garden as the reference. The Japanese garden studies give plants a shared setting and leave space for the eye to rest. | C explored a solid 3D alternative. A composed camera restricts rotation. Revisit if changing viewpoints becomes essential for finding plants. |
| D2 | Approved direction | Keep botanical drawings for journal inspection. Interpret the same visible traits in the landscape. | Two renderers can disagree. Review matched individuals at each supported stage and retain the existing [drawing decision](../../docs/adr/0024-drawing-the-plant.md). Replay integration is open. |
| D3 | Approved direction | Use natural groupings outdoors and understated controls. Provide a reliable route to each obscured specimen. | The old equal-spacing layout made selection easier. Collection is F's fallback. Itemized mode and production care controls remain open. |
| D4 | Trial | Keep seven annual samples per individual, with variation keyed by identity. Fixed snapshots make early silhouettes comparable across visits. | Sample progression omits continuous ageing and actual inherited variation. Replace samples only when the visible-state mapping is tested. |
| D5 | Trial | Reuse the projected landscape and animated branches for weather. Estimate shelter locally from relative height, crown extent and wind direction. | No claim of ecological accuracy. Only the main team can make a shelter effect biologically authoritative. Environmental damage is outside the plan. |
| D6 | Trial | Combine an open-sided greenhouse with two raised beds and four framing pots. Colin proposed both ideas. The combined layout provides depth and order while keeping the garden visible. | Panning reveals the far pots on narrow screens. Verify reachability and revisit density with larger collections. |
| D7 | Trial | Use individual woody forms, including a bare-branch inspection view. This allows comparisons even when a crown hides the architecture. | Tree forms are illustrative. Their branch layout does not encode chronological growth or pruning history. |
| D8 | Archived for reuse | Keep B's production-page interaction work separate. Its swipe, split layout, icons and care sheets can be reviewed independently of C–F. | [PR 51](https://github.com/iLeKtraN/VirtualArboretum/pull/51) closed without merging. Check current application behaviour before porting individual pieces. |
| D9 | Approved workflow | Keep visual development and documentation under `web/`. The main team owns rules, data, genetic library and server work. Preserve E and create separately identifiable experimental revisions. | Record external dependencies in [Integration](INTEGRATION.md) and incorporate agreed changes from main. |

For a new decision, append the date, status, alternatives, reasoning, consequences and relevant evidence. If a decision changes, retain its history and link its replacement.
