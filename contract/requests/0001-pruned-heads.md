# 0001. Give each flower head its number after pruning

From: back end · Date: 2026-12-31 · Status: Asked

## What it is for

A pruned flower goes, and the flowers beside it stay as they were.

## What is needed

`looks.flowers` has a new number, `pruned`: how many heads were cut in this flowering, the oldest ones. `buds`, `opened`, `spent` and `pods` no longer count them. So the oldest head still there has the number `pruned`, counted from 0, and the next one `pruned + 1`.

- **Must:** when a head's place, turn or size depends on its number, count from `pruned` and not from 0. Until then the picture is right in how many heads there are, but the gap opens at the youngest head and not where the cut was.
- **Nice:** a small stub where a head was cut.

New heads grow after a cut. They come after the youngest head and count in `buds` and `opened`, so nothing more is needed for them. 0.4 of a head is one that is still growing.

It is 0 or a whole number, never `null`, and starts at 0 again with each flowering. In `looks.ts` it is optional only so that your samples and tests still typecheck. Make it required when you like.

## Answer
