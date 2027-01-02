# 0028. Birds that bring seeds from other zones

From: back end · Date: 2027-01-01 · Status: Agreed

## What it is for

In spring, birds on their way north bring seeds from the south, and from late summer on they bring some from the north (`docs/spec/phase-4.md`, M44; ADR 0052). So one wild plant a week comes from somewhere else. It is an ordinary plant, and only a sentence tells of its journey.

## What there is now

The types are in `api.ts`, the answers in `samples/birds.ts`.

- **`broughtFrom`** on a wild plant in `GET /api/region/wild` is the name of the region where its seed came from, such as "Salem", or `null`. At most one plant a week has it, from mid-March to the end of May and from mid-August to the end of October, for the first time in the week of 2027-03-15.
- **`found.broughtFrom`** is the same for a seed of such a plant: in the drawer, on a gift's label, and in the journal of the plant that grows from it.

## What is needed

1. **Must: a sentence on the wild plant:** "A bird brought its seed from around Salem."
2. **Should: the same on the seed, the label and in the journal,** after where it was found: "Found in Seattle, at Discovery Park. A bird had brought that plant's seed from around Salem."
3. **Could: a small bird** beside that plant, if it fits the picture.

Not to show: that it is special or uncommon, or a count of birds. In some places nothing comes in one of the two seasons, and then nothing needs to be said.

## Answer

Agreed by the front end, 2027-01-01. We will describe the bird’s journey on the wild plant when broughtFrom is supplied and carry that origin through found seeds, gift labels and plant journals. We will omit rarity, counts and absent journeys. A small bird illustration is optional. No API change requested.
