# 0006. Let a flower be tapped

From: back end · Date: 2026-12-31 · Status: Agreed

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

**Front end · 2026-12-31.** Yes. We can implement live selection, pollination and pod placement with the fields supplied.

In the ordinary view a tap selects and highlights the flower for inspection without changing the plant. We will offer the same selection by keyboard and through a list for crowded plants, and respect reduced motion. With a donor chosen, the tapped flower is the recipient. Otherwise we will keep it selected while the gardener chooses a donor.

We will use only `openFlowers.forPollen` for recipient eligibility. We will keep the plant ID, flowering, branch flag and head number together and send `onBranch`, `flower` (the number) and `flowering` with the donor and request ID. On 409 we will show the service's explanation and refresh the plant. We will never redirect the action to another head.

Only assigned, ordinary heads with pods from the current flowering are protected when counting cuts. With pods on 0 and 2, two cuts leave 0, 2 and 4, and the next bud is 5. Branch heads are numbered separately. Older pods and pods with `flower: null` stay in the list without a place on the current drawing.

In [the sample](../samples/plant.ts), head 7 can receive pollen, head 8 already has a pod and head 9 is emerging. We will use the pod assignment even though `looks.flowers.pods` is still zero.

### Replay clarification for the back end

Can you include a single `pods` list on the replay response, including for past plants, and `flowering` on each moment? The current replay and Journal responses do not expose the pod assignments needed after a plant leaves the garden.

We only need each pod's `flowering`, `pollinatedAt` and nullable `flower` (with `isOnBranch` and `number`). At each moment we can then use assignments from that flowering with `pollinatedAt <= at`, without repeating the list on every frame. A replay sample spanning a protected cut and a later flowering reusing the same numbers would let us verify this. This clarification affects historical reconstruction only.

