# 0009. How tall a plant fits in the greenhouse

From: back end · Date: 2026-12-31 · Status: Asked

## What it is for

The greenhouse gets a ceiling (ADR 0043, Decision 8, D; Colin's idea). A gardener whose plant comes near it is told to move it outdoors. At the ceiling the plant gets no taller, but is never harmed, and it grows on once it is outdoors. A plant above it can't be moved in.

Colin's 3 m was a guess, so the real number should come from you. The first tree is about 3.2 m at its first flower and 8 m when full-grown.

## What is needed

**The number:** the greatest `heightCm` that fits in one of the four places without being cut off, in the greenhouse that you mean to keep. If today's picture has no fixed scale, tell us what you want it to be.

Please think of these when you measure:

- **What stands above `heightCm`.** It is measured from the soil to the top of the first stem. A pot, upright leaves and flowers come on top. A leaf of the tree is 55 cm long and a flower 14 cm wide.
- **Droop and wind** only ever make it lower or move it sideways.
- **Width.** The tree is about 2.5 m wide in our sketch when it is 3.2 m tall. Tell us if that is what clips first, or if it would cover its neighbours.
- **One number for all four places** is best. If they differ, tell us the lowest.

Please also say if you want a certain margin before the notice. We mean to send it at five sixths of the ceiling, which is 2.5 m of 3.

It can be raised later but not lowered: a plant that already stands there could then be too tall. So better a careful number now.

## What we will send

The ceiling itself, in cm, in the answer of `GET /api/garden`, so that you needn't keep a copy of it. The notice comes like all others, with its text. A refused move is status 409 with a sentence to show. The exact names follow in `CHANGES.md` when it is built.

## Answer

