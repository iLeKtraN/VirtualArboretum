# 0032. Six new annuals for the seed shelf

Date: 2026-12-25 · Status: **Accepted** 2026-12-25 (1A, 2B, 3A, 4A, N1 to N4, and the names)

The Phase 2 spec (`docs/spec/phase-2.md`, R25 to R30) puts seven annuals on the seed shelf: today's founder and two more that are always there, and one for each season. This designs the six new ones from the genes that exist (gene catalogue version 1). It answers the annuals half of W9. Nothing is loaded before Colin accepts it, because a founder can never be changed once it is in the database (ADR 0014).

![The seven annuals in full flower, drawn by the page's own code, at the same scale](images/0032-six-annuals.png)

## What each one is like

| | Name | On the shelf | Flowers | Height | First flower | Life | Water every | Food every | Left alone, it dies after |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| `annual-01` | First annual (today's) | Always | Red, single | 65 cm | day 16 | 27 days | 2.6 days | 9 days | 7.0 days |
| `annual-02` | White button | Always | White, single | 35 cm | day 14 | 24 days | 2.5 days | 12 days | 7.4 days |
| `annual-03` | Tall amber | Always | Yellow, single | 125 cm | day 20 | 32 days | 2.3 days | 6 days | 6.6 days |
| `annual-04` | Spring lantern | Spring | Yellow, double | 26 cm | day 11 | 19 days | 2.3 days | 13 days | 6.9 days |
| `annual-05` | Summer ember | Summer | Red, double | 91 cm | day 17 | 34 days | 3.3 days | 8 days | 7.8 days |
| `annual-06` | Autumn lace | Autumn | White, double | 70 cm | day 15 | 28 days | 2.4 days | 9 days | 6.7 days |
| `annual-07` | Winter candle | Winter | Red, single | 24 cm | day 18 | 33 days | 3.0 days | 11 days | 7.8 days |

Measured with the real engine in the greenhouse, as the average of eight plants each, watered when they got thirsty and fed when hungry.

- **White button** is the easy one: small, frugal, soon in flower.
- **Tall amber** asks the most and gives the most: about 19 flowers, but it is hungry.
- **Spring lantern** is quick and small.
- **Summer ember** stands dryness best, with hairy leaves and a long bloom.
- **Autumn lace** has glossy dots (glands) on its leaves.
- **Winter candle** is tiny and slow, and lives long for its size.

There are only three colours and two flower forms, so six looks. Seven plants must repeat one. Winter candle shares red single flowers with First annual, but is about a third as tall. A fourth colour would need a new version of the gene catalogue and isn't worth it for this.

## Outdoors, in the season they are given

Eight plants each, sown 10 to 80 days into the season, with the made-up weather of each place. All 128 were cared for as above and died of old age, none of frost. Days include rest.

| First flower after | Seattle | Oslo | Phoenix | Singapore |
| --- | --- | --- | --- | --- |
| Spring lantern | 19 days | 32 days | 10 days | 11 days |
| Summer ember | 14 days | 12 days | 15 days | 17 days |
| Autumn lace | 73 days | 158 days | 17 days | 15 days |
| Winter candle | 105 days | 126 days | 22 days | 18 days |

Where winter is cold, an autumn or winter seed sown outdoors mostly rests in the ground until spring (R10). It loses nothing, and in the greenhouse it flowers at once. The page already says so before planting.

## Decision 1: does a seasonal plant do better in its season?

| Option | For | Against |
| --- | --- | --- |
| **A. No. The season decides when its seed is on the shelf, nothing more (recommended)** | Genes and rules stay as they are, as the spec asks. Any seed can be planted whenever the gardener likes | Winter candle has no gift for the cold |
| B. New genes for cold and heat | Truer to nature | A new catalogue version and new rules, and today's plant has no such gene. Better thought through together with shrubs and trees (Phase 3) |

## Decision 2: what the seasonal plants hide

ADR 0009 keeps the rarest hidden traits two steps away: a silent gene must first become primed, which can't be seen, and later active. It asks that founders are silent throughout.

| Option | For | Against |
| --- | --- | --- |
| A. All six silent, like today's founder | Follows ADR 0009 as written | A seasonal seed brings only its looks to later generations |
| **B. Each seasonal one carries a single primed copy of one such trait, the two common ones none (recommended)** | Each season's seed has a distant surprise of its own, one rare change nearer. Nothing shows, and none came up in 16,000 trial plants. It only starts to matter once plants have offspring | A small exception to ADR 0009. Those traits come somewhat sooner in later generations, though still rarely. It can't be added to these plants later |

With B: iridescent petals in Spring lantern, crystal sap in Summer ember, flowers that open at full moon in Autumn lace, and frost-patterned leaves in Winter candle.

## Decision 3: names

| Option | For | Against |
| --- | --- | --- |
| **A. Names as above (recommended)** | Easy to remember and to tell apart. They say what is seen or when, and give nothing hidden away | A name can't be changed later |
| B. "Second annual" to "Seventh annual" | Matches the first | Says nothing |

## Decision 4: a Latin name under the common name (Colin's idea, 2026-12-25)

All seven belong to one invented genus, ***Horanthus***, from the Greek *hora* (season, hour) and *anthos* (flower): a flower of the seasons. They share the same genes and will be able to cross (Phase 3), which is what one genus suggests. Each is a species of its own, because their looks differ steadily.

| | Common name | Latin name | Meaning |
| --- | --- | --- | --- |
| `annual-01` | First annual | *Horanthus primus* | the first |
| `annual-02` | White button | *Horanthus candidus* | shining white |
| `annual-03` | Tall amber | *Horanthus electrinus* | of amber |
| `annual-04` | Spring lantern | *Horanthus vernalis* | of spring |
| `annual-05` | Summer ember | *Horanthus aestivalis* | of summer |
| `annual-06` | Autumn lace | *Horanthus autumnalis* | of autumn |
| `annual-07` | Winter candle | *Horanthus hiemalis* | of winter |

The second words are used for many real plants, as is usual. A web search on 2026-12-25 found no plant or animal called *Horanthus*; the nearest real genus is the Australian *Homoranthus*. The full name registers were not searched one by one.

Where the names are kept:

| Option | For | Against |
| --- | --- | --- |
| **A. In the reviewed file that says which seed is on the shelf when (recommended)** | No database change. A name can be corrected later in that file, with an update of the app. Works for First annual too, which is already loaded | The database alone doesn't show the Latin name |
| B. A column on the `founder` table | Beside the common name | Needs a migration. Founder rows can't be changed, so a name would be fixed for good, and First annual's row would need an exception |

The page shows it in italics under the common name, on the seed packet and with the plant. A name the gardener gives a plant stays the heading. How a cross between two of them is named is left to Phase 3.

## Small rules

| # | Rule |
| --- | --- |
| N1 | Each new plant carries one recessive piece at most, so none of those traits can show in it: sun tracking in White button, weeping form's stem gene in Tall amber, rebloom in Spring lantern, corkscrew form in Summer ember, rattling pods' dry pod in Autumn lace, popping pods in Winter candle. Together with First annual, both pieces of every such trait are now somewhere on the shelf, for breeding later |
| N2 | About 1 plant in 20 grows a mutated branch, as before. In 24,000 trial plants, a hidden trait came up in fewer than 1 in 1,000 |
| N3 | None is close to sticky traps: each lacks at least one of cupped leaves, glands and dense hairs. That stays First annual's own |
| N4 | The founder's description names its hidden genes, so it stays in the repository and the database and is never sent to the page (G17) |

## The genomes

Written as in ADR 0014, one line for each strand.

```
annual-02  White button
PACE=1.00 GF=a MAT=62 LONG=44 HGT=32 VIG=0.75 DRT=0.60 NUT=0.30 FLC=W FLD=S LFC=F GLD=G TRI=0.18 LUM=0 LUMH=0.85 LUMI=0.35 LUMP=s MIM=0 MIMF=0.55 TCH=0 TCHS=0.70 NFR=0 NFRI=0.80 MOOD=0 MOODH=0.10 THN=0 THNL=0.15 IRI=0 IRII=0.40 XSP=0 XSPH=0.55 MNB=0 RES=0 FRS=0 FRSD=0.45 WRN=0 ANT=0 SUN1=S SUN2=s PODA=N PODD=S FRM=N STF=S RBL1=B RBL2=B
PACE=1.00 GF=a MAT=66 LONG=48 HGT=38 VIG=0.70 DRT=0.55 NUT=0.35 FLC=W FLD=S LFC=c GLD=G TRI=0.24 LUM=0 LUMH=0.70 LUMI=0.55 LUMP=s MIM=0 MIMF=0.65 TCH=0 TCHS=0.85 NFR=0 NFRI=0.70 MOOD=0 MOODH=0.30 THN=0 THNL=0.20 IRI=0 IRII=0.30 XSP=0 XSPH=0.40 MNB=0 RES=0 FRS=0 FRSD=0.60 WRN=0 ANT=0 SUN1=S SUN2=S PODA=N PODD=S FRM=N STF=S RBL1=B RBL2=B

annual-03  Tall amber
PACE=1.00 GF=a MAT=92 LONG=54 HGT=120 VIG=0.45 DRT=0.25 NUT=0.75 FLC=Y FLD=S LFC=F GLD=G TRI=0.42 LUM=0 LUMH=0.10 LUMI=0.60 LUMP=p MIM=0 MIMF=0.75 TCH=0 TCHS=0.20 NFR=0 NFRI=0.30 MOOD=0 MOODH=0.90 THN=0 THNL=0.75 IRI=0 IRII=0.55 XSP=0 XSPH=0.05 MNB=0 RES=0 FRS=0 FRSD=0.35 WRN=0 ANT=0 SUN1=S SUN2=S PODA=N PODD=S FRM=N STF=S RBL1=B RBL2=B
PACE=1.00 GF=a MAT=96 LONG=50 HGT=130 VIG=0.50 DRT=0.30 NUT=0.70 FLC=W FLD=S LFC=F GLD=G TRI=0.48 LUM=0 LUMH=0.25 LUMI=0.45 LUMP=s MIM=0 MIMF=0.60 TCH=0 TCHS=0.10 NFR=0 NFRI=0.40 MOOD=0 MOODH=0.80 THN=0 THNL=0.85 IRI=0 IRII=0.70 XSP=0 XSPH=0.20 MNB=0 RES=0 FRS=0 FRSD=0.25 WRN=0 ANT=0 SUN1=S SUN2=S PODA=N PODD=S FRM=N STF=f RBL1=B RBL2=B

annual-04  Spring lantern
PACE=1.00 GF=a MAT=52 LONG=34 HGT=24 VIG=0.60 DRT=0.35 NUT=0.35 FLC=Y FLD=d LFC=c GLD=G TRI=0.30 LUM=0 LUMH=0.30 LUMI=0.75 LUMP=s MIM=0 MIMF=0.20 TCH=0 TCHS=0.60 NFR=0 NFRI=0.55 MOOD=0 MOODH=0.45 THN=0 THNL=0.10 IRI=p IRII=0.85 XSP=0 XSPH=0.70 MNB=0 RES=0 FRS=0 FRSD=0.50 WRN=0 ANT=0 SUN1=S SUN2=S PODA=N PODD=S FRM=N STF=S RBL1=B RBL2=B
PACE=1.00 GF=a MAT=54 LONG=30 HGT=28 VIG=0.65 DRT=0.30 NUT=0.40 FLC=Y FLD=d LFC=c GLD=G TRI=0.34 LUM=0 LUMH=0.20 LUMI=0.65 LUMP=p MIM=0 MIMF=0.35 TCH=0 TCHS=0.75 NFR=0 NFRI=0.65 MOOD=0 MOODH=0.55 THN=0 THNL=0.20 IRI=0 IRII=0.75 XSP=0 XSPH=0.60 MNB=0 RES=0 FRS=0 FRSD=0.40 WRN=0 ANT=0 SUN1=S SUN2=S PODA=N PODD=S FRM=N STF=S RBL1=B RBL2=b

annual-05  Summer ember
PACE=1.00 GF=a MAT=78 LONG=74 HGT=88 VIG=0.55 DRT=0.85 NUT=0.55 FLC=R FLD=d LFC=F GLD=G TRI=0.84 LUM=0 LUMH=0.05 LUMI=0.30 LUMP=p MIM=0 MIMF=0.85 TCH=0 TCHS=0.30 NFR=0 NFRI=0.90 MOOD=0 MOODH=0.00 THN=0 THNL=0.90 IRI=0 IRII=0.45 XSP=p XSPH=0.90 MNB=0 RES=0 FRS=0 FRSD=0.10 WRN=0 ANT=0 SUN1=S SUN2=S PODA=N PODD=S FRM=N STF=S RBL1=B RBL2=B
PACE=1.00 GF=a MAT=82 LONG=70 HGT=94 VIG=0.60 DRT=0.80 NUT=0.50 FLC=Y FLD=d LFC=F GLD=G TRI=0.88 LUM=0 LUMH=0.15 LUMI=0.40 LUMP=p MIM=0 MIMF=0.70 TCH=0 TCHS=0.40 NFR=0 NFRI=0.85 MOOD=0 MOODH=0.10 THN=0 THNL=0.80 IRI=0 IRII=0.60 XSP=0 XSPH=0.80 MNB=0 RES=0 FRS=0 FRSD=0.20 WRN=0 ANT=0 SUN1=S SUN2=S PODA=N PODD=S FRM=k STF=S RBL1=B RBL2=B

annual-06  Autumn lace
PACE=1.00 GF=a MAT=70 LONG=54 HGT=66 VIG=0.50 DRT=0.45 NUT=0.45 FLC=W FLD=d LFC=c GLD=g TRI=0.36 LUM=0 LUMH=0.55 LUMI=0.70 LUMP=s MIM=0 MIMF=0.90 TCH=0 TCHS=0.50 NFR=0 NFRI=0.95 MOOD=0 MOODH=0.60 THN=0 THNL=0.35 IRI=0 IRII=0.80 XSP=0 XSPH=0.30 MNB=p RES=0 FRS=0 FRSD=0.65 WRN=0 ANT=0 SUN1=S SUN2=S PODA=N PODD=S FRM=N STF=S RBL1=B RBL2=B
PACE=1.00 GF=a MAT=74 LONG=58 HGT=74 VIG=0.45 DRT=0.40 NUT=0.50 FLC=W FLD=d LFC=c GLD=g TRI=0.40 LUM=0 LUMH=0.65 LUMI=0.80 LUMP=p MIM=0 MIMF=0.80 TCH=0 TCHS=0.45 NFR=0 NFRI=1.00 MOOD=0 MOODH=0.75 THN=0 THNL=0.30 IRI=0 IRII=0.90 XSP=0 XSPH=0.45 MNB=0 RES=0 FRS=0 FRSD=0.70 WRN=0 ANT=0 SUN1=S SUN2=S PODA=N PODD=d FRM=N STF=S RBL1=B RBL2=B

annual-07  Winter candle
PACE=1.00 GF=a MAT=84 LONG=62 HGT=22 VIG=0.70 DRT=0.70 NUT=0.30 FLC=R FLD=S LFC=F GLD=G TRI=0.92 LUM=0 LUMH=0.95 LUMI=0.90 LUMP=s MIM=0 MIMF=0.10 TCH=0 TCHS=0.15 NFR=0 NFRI=0.20 MOOD=0 MOODH=0.95 THN=0 THNL=0.60 IRI=0 IRII=0.20 XSP=0 XSPH=1.00 MNB=0 RES=0 FRS=p FRSD=0.90 WRN=0 ANT=0 SUN1=S SUN2=S PODA=N PODD=S FRM=N STF=S RBL1=B RBL2=B
PACE=1.00 GF=a MAT=88 LONG=66 HGT=26 VIG=0.65 DRT=0.65 NUT=0.35 FLC=W FLD=S LFC=F GLD=G TRI=0.96 LUM=0 LUMH=0.80 LUMI=0.95 LUMP=s MIM=0 MIMF=0.25 TCH=0 TCHS=0.25 NFR=0 NFRI=0.10 MOOD=0 MOODH=0.85 THN=0 THNL=0.50 IRI=0 IRII=0.10 XSP=0 XSPH=0.95 MNB=0 RES=0 FRS=0 FRSD=0.80 WRN=0 ANT=0 SUN1=S SUN2=S PODA=x PODD=S FRM=N STF=S RBL1=B RBL2=B
```

## One-person test

Pass. Six reviewed files in a format the runner already reads. No new gene, rule, picture or dependency.

## Recommendation

**1A, 2B, 3A, 4A, and N1 to N4.**

## Consequences

If accepted:

- `founders/annual-02.json` to `annual-07.json` are written from this record. The runner loads them together with migration 0016, after a backup and Colin's go-ahead.
- Migration 0016 adds the drawer. A reviewed file says which seed is on the shelf when, and holds the Latin names. Both come with the next pull request, and so does the shelf on the page.
- W9 keeps only its second half: the first shrub or tree (Phase 3).
