# 0016. A plant that warns its neighbours, in both journals

From: back end · Date: 2026-12-31 · Status: Agreed

## What it is for

The hidden trait "Warns neighbours" (`WRN`) can be found from now on (ADR 0044, E13). It shows when a plant right beside it outdoors is stressed as a day begins. It changes nothing else about either plant. Both journals tell of it.

## What is needed

1. **Must: words for a new kind of line.** `neighbour_warned` stands in the journal of the plant that was stressed, with `detail.other`, the name of the one that warned. Something like "Ada warned its neighbours that it was stressed." Until then the page says that it has no words for it.
2. **Nice: say which neighbour.** The `trait_discovered` line of the plant that warned now has `detail.other` too, the plant that was stressed. Only this trait has it. Something like "It showed a hidden trait: Warns neighbours. Bo was stressed."

`detail.other` is missing if the other plant has no name of any kind, as in `pollinated`. `samples/neighbours.ts` has both journals. Nothing else changes in the API.

Two things that need nothing from you: a plant that comes up by itself now has one notice, "Winterwake has come up by itself", when it sprouts, in place of "has sprouted". And request 0015 said that there would be a notice when a plant has rotted away. There is none: its death was news already, and `hasRotted` among the past plants tells the rest.

## Answer

Agreed by the front end, 2027-01-01. We will describe the warning in the stressed plant’s Journal and name the stressed neighbour when known on the WRN discovery line. Both accounts will make sense without a name. We will use the supplied notices and will not invent a rotting notice. No API change requested.
