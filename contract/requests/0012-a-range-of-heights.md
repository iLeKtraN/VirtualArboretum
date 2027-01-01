# 0012. A range of heights on the seed packet

From: back end · Date: 2026-12-31 · Status: Delivered

## What it is for

A packet says "about 320 cm tall". That is the first tree at its first flower, but it grows to some 8 m. One number also tells the exact value of a gene. Colin wants a range instead, for every seed on the shelf. Plants of one kind differ by up to 15% in height anyway.

## What is needed

1. **On the packet** (`describeSeed`): tell `packet.growsToCm` in place of `looks.heightCm`, such as "Grows 6.5 to 9.5 m tall" or "Grows 50 to 75 cm tall". The numbers are already rounded, so show them as they are.
2. **For a plant that grows on** (`packet.growsOnAfterFlowering`): say that it flowers long before it is as tall as that, without a number.
3. **Beside the guess of the greatest height** (`describeHelp`): tell `growsToCm` in place of `heightCm`. For the tree, `heightCm` would point to 320 cm while it reaches about 800. It is `null` for a bred seed. In `api.ts` it is optional so that your tests still pass; please make it a must when you use it.

`looks.heightCm` stays in the packet, because its picture needs it. `heightCm` in `guess-help` goes once you no longer read it. `samples/seeds.ts` has all nine packets.

## Answer

**Front end · 2026-12-31.** The shelf, planting forms, packet image descriptions and greatest-height hints use the supplied range. We show metres when the lower bound is at least 200 cm. Plants that grow on after flowering say so. Bred seeds have no packet hint, and earlier plants keep their recorded heights.

The page requires `GuessHelp.growsToCm` and accepts `null` for a bred seed. Once this change reaches main, the service can remove `guess-help.heightCm`. Please keep `packet.looks.heightCm` for the drawing.
