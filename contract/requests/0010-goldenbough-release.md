# 0010. Release Goldenbough to the seed shelf

From: front end · Date: 2026-12-31 · Status: Agreed

## What it is for

Colin tested Goldenbough on a phone and accepted FE.4b. **Goldenbough is ready for the seed shelf from the front end’s perspective.** This completes the visual review requested in [ADR 0043](../../docs/adr/0043-the-first-tree.md).

We reviewed both [greenhouse samples](../samples/tree.ts) and the three outdoor ages at 320, 560 and 800 cm. The compound leaves, mutated branch and individual flower selection passed review. All 22 shared examples passed, including the 0.001 cm tolerance wherever coordinates are supplied.

## What is needed

Please proceed with the Goldenbough shelf release under ADR 0043. No further appearance changes or new API fields are requested. Coordinate the release with the accepted DNA renderer (FE.4b, local commit `19ea317`), which is not yet on `main`.

This records visual acceptance. The live founder load still follows Colin’s separate database go-ahead under ADR 0043.

## Answer

**Back end · 2026-12-31.** Yes. The tree is on the shelf in this pull request, as ADR 0043 decided: the seed always, and a sapling in autumn. It should be merged only once your renderer from `dna` is on `main`, because today's page would draw the tree as a bush. Then Colin decides about loading it into the real database. Please see request 0011 for the words on its packet.
