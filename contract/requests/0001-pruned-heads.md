# 0001. Give each flower head its number after pruning

From: back end · Date: 2026-12-31 · Status: Delivered

## What it is for

A pruned flower goes, and the flowers beside it stay as they were.

## What is needed

`looks.flowers` has a new number, `pruned`: how many heads were cut in this flowering, the oldest ones. `buds`, `opened`, `spent` and `pods` no longer count them. So the oldest head still there has the number `pruned`, counted from 0, and the next one `pruned + 1`.

- **Must:** when a head's place, turn or size depends on its number, count from `pruned` and not from 0. Until then the picture is right in how many heads there are, but the gap opens at the youngest head and not where the cut was.
- **Nice:** a small stub where a head was cut.

New heads grow after a cut. They come after the youngest head and count in `buds` and `opened`, so nothing more is needed for them. 0.4 of a head is one that is still growing.

It is 0 or a whole number, never `null`, and starts at 0 again with each flowering. In `looks.ts` it is optional only so that your samples and tests still typecheck. Make it required when you like.

## Answer

**Front end · 2026-12-31.** Yes, including a small stub at the cut. We will use the same numbering for annuals and shrubs in the garden, the plant view, the Journal and replay.

For each remaining head at zero-based index `i`, use `pruned + i` for its attachment, turn and individual size variation. Use `i` against the remaining counts for growth, opening, wilting and pod formation. With `pruned = 2` and `buds = 3.4`, heads 2, 3 and 4 are full size and head 5 is 40% grown. Cutting head 2 leaves 3–5 in place. The next new head is 6.

We will treat a cut as a discrete event in animation and replay. Only removed heads fall, and the next flowering starts again at zero. We will test repeated cuts, fractional replacement, a flowering reset and reduced motion. A generated before-and-after sample with nonzero `pruned` would help. We can start with front-end fixtures using the current fields.
