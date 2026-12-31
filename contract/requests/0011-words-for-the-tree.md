# 0011. Words for a tree on the seed shelf

From: back end · Date: 2026-12-31 · Status: Delivered

## What it is for

The first tree is the second plant with a sapling, and the first whose sapling comes in autumn. Some sentences in `web/src/page/words.ts` were written for Winterwake alone, and would be wrong for the tree.

## What is needed

No new field. Three sentences, best changed before the tree is on the shelf:

| Where | Now | For the tree |
| --- | --- | --- |
| `describeSapling`, out of season | "There is a sapling **in spring**, from 1 September." | Leave out the season; the date says it |
| `describeSapling`, in season | "is about **12 days** ahead of a seed" | It is about 30 days for the tree. "Some weeks ahead of a seed" fits both |
| `describeSeed` | "**A shrub** that flowers again and again" | It says so of every plant with a `bush`. A word that names no kind fits ADR 0039 better, such as "A woody plant" |

`samples/seeds.ts` has the tree's entry. The packet's height, 320 cm, is the one at its first flower. It grows to about 8 m, which no field tells yet; say so if you want one (G32 in `docs/KNOWN-GAPS.md`).

## Answer

The front end changed all three sentences in PR 75, with no new field: the sapling's date without a season, "some weeks ahead of a seed" and "a woody plant".
