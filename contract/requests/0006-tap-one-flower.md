# 0006. Let a flower be tapped

From: back end · Date: 2026-12-31 · Status: Asked

## What it is for

A tap on a flower acts on that flower: it gets the pollen, and its pod grows there (ADR 0041). The service does this now. You planned it in request 0004.

## What is needed

1. **Which flowers can be tapped for pollen:** `openFlowers.forPollen` lists them, such as `{ "isOnBranch": false, "number": 7 }`. The numbers are the head numbers of [the language](../plant-language.md). The list is empty once the plant bears four pods from this flowering. Please don't work it out from the counts.
2. **Sending it:** `POST /api/garden/{id}/pollen` takes two new fields beside `onBranch`: `flower`, the number, and `flowering`, the plant's `flowering` when it was tapped. Without `flower` the service takes the oldest that can, so today's page works on. Without `flowering` it isn't checked.
3. **Refusals** are status 409 with a sentence to show, as now: the flower bears a pod already, or can't get pollen any more (it withered, was cut, closed, or belongs to an earlier flowering).
4. **Drawing a pod:** every pod has `flower`, the head it grows on. Draw it there. `null` means a pod from before this: list it without a place, as you wrote. Pods of earlier flowerings stay in the list until the plant is gone; `flowering` tells them apart.
5. **After a cut:** skip the numbers without a pod, as in section 4 of the language. Only pods of the same flowering that aren't on the branch count.

`samples/plant.ts` has a plant with seven heads cut and a pod on head 8.

## In a replay

`moments` have no pods. A pod was there from its `pollinatedAt` on, and that is enough to know which heads were left at any moment. Pods that the plant made itself come at the end of the flowering.

## Answer

