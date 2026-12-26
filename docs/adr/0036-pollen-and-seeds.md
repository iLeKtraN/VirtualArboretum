# 0036. Pollen, insects and seeds

Date: 2026-12-26 · Status: **Accepted** by Colin 2026-12-26 (1A, 2A, 3B, 4B with the gene of C1, B1 to B9; then 5a A, 5b A, 5c D and B10 to B15). B16 to B20 are proposed

The Phase 3 spec (`docs/spec/phase-3.md`, F14 to F29) says what breeding does. This asks how it is worked out and kept, and two things the spec left open: how busy the insects are, and how often a plant pollinates itself. Decisions 1 to 3 weren't built when this was written. How a seed gets its genes is built (the last section), because the spec had settled it.

## Decision 1. When the insects' visits are worked out

Plants live alone and are caught up when somebody looks, or when something is due. An insect needs two flowers at once, so visits have to be worked out for the garden together.

| Option | For | Against |
| --- | --- | --- |
| **A. After the catch-up of the outdoor plants, for every hour that is settled for all of them (recommended)** | Nothing runs when nobody looks. The hour, the weather and the garden's fixed seed decide each visit, so it comes out the same whenever anyone looks (C5). A plant's own life isn't touched | The outdoor plants have to be brought up to date together before pollen is put on by hand |
| B. A job that runs every hour | Simple to picture | Visits are missed while the program is off, unless it also does what A does |
| C. Worked out again each time the page asks, and never stored | No table | Seeds that were picked could change if a rule changes later |

## Decision 2. When a seed's genes are settled

| Option | For | Against |
| --- | --- | --- |
| **A. At pollination, by a hidden number kept with the pod. The genes are written down when the seed is kept (recommended)** | Nobody can try again for a better seed. Seeds that are left behind take no room | If the way genes are drawn ever changed, pods that aren't opened yet would change too. A test stops that from happening by accident |
| B. At pollination, all three written down at once | Nothing can change later | Three genomes for every pod, most of them never planted |
| C. When the seed is planted | Least to keep | Two seeds of a pod wouldn't differ until planted, so choosing between them would mean nothing |

## Decision 3. How busy the insects are

A plant flowers for about three to six days. That is some 35 hours of daylight that are warm and dry enough, fewer in cold or wet weather. A plant bears up to four pods (F16).

| Option | Visits to a plant | For | Against |
| --- | --- | --- | --- |
| A. Rare: 1 hour in 100 | About 1 plant in 3 gets one | Nearly every cross is the gardener's own | A garden left alone hardly mixes, which part 4 needs |
| **B. Now and then: 1 hour in 20 (recommended)** | About 2 pods; 1 plant in 6 gets none | Surprises, with room left for the gardener's own crosses | A gardener who wants all four pods has to start in the first days, or use the greenhouse |
| C. Busy: 1 hour in 5 | All four pods in under two days | The liveliest garden | Outdoors there is hardly time to cross by hand |

It is a number in the rules file, so it can be changed later for hours that haven't happened yet.

## Decision 4. How often a plant pollinates itself

Raised by Colin's notes on self-pollination, 2026-12-26. Real plants do it in two ways: inside one flower, or from one flower to another on the same plant. Many others can't, because they reject their own pollen or because their flowers' shape or timing prevents it. The spec already has the first way as a last resort: a plant without a pod when its flowers end bears one of its own (F16). It also lets a gardener do it by hand (F14).

| Option | For | Against |
| --- | --- | --- |
| A. Only as a last resort. Insects bring a plant's own pollen only if nothing else is in flower outdoors | The most crosses, so the most surprises | Not how insects behave: they mostly go on to the next flower of the same plant |
| **B. As A, and half of the insects' visits bring pollen from another flower of the same plant (recommended)** | Both ways exist, as in nature. With Decision 3 B a plant has about one pod of its own and one cross. Lines come true more easily, which varieties need (F26) | Fewer surprise crosses |
| C. As B, and some kinds reject their own pollen, by a gene | The most realistic. A reason to grow two plants | The seven kinds are fixed, and F16 promises each a pod, so the spec would change. A plant alone would leave no seeds |
| D. As B, and lines that pollinate themselves for generations grow weaker | True of many plants that normally cross | Works against naming a variety, which needs two generations bred within a line. Annuals that often pollinate themselves suffer little from it |

### The gene for it

Colin asked whether rejecting its own pollen could be in a plant's genes. It can: one gene, *Own pollen* (`SLF`), with the forms Accepted and Rejected. Rejected is hidden, so a plant rejects only with a copy from both parents. Real plants use many forms of such a gene, by which close relatives reject each other too; two forms are enough to feel the difference.

| Option | For | Against |
| --- | --- | --- |
| **C1. The gene now, and the seven kinds accept (recommended)** | It is in the first catalogue that seeds are bred under. It comes up by mutation, as a hidden copy in about 1 seed in 250. The shrub and later kinds can have it from the start | Rarely seen among today's annuals |
| C2. The gene now, and one or two kinds reject from the start | Noticed at once, and a reason to grow two kinds | New versions of those kinds, and one growing alone leaves no seeds |
| C3. With the shrub | Less to do now | Another catalogue version, and seeds bred before then have no such gene |

**Colin chose 4B with C1.** Rule F16 now says that a plant that rejects its own pollen bears no pod by itself. The seven kinds were written before the gene existed and accept their own pollen.

## Small rules

- **B1.** A plant has an open flower from its first flower until its seeding stage begins, while it is alive and in its place.
- **B2.** Half of the visits bring the plant's own pollen (Decision 4). The others bring it from any other outdoor plant with an open flower, each with the same chance. If there is no other, it is the plant's own too. On a plant that rejects its own pollen those visits do nothing.
- **B3.** A mutated branch with a flower counts like a flower of its own, for insects too. The rest of the plant has three times its share.
- **B4.** Pods are filled in the order the pollen came, by hand or by insect. When there are four, no more pollen is taken.
- **B5.** The plant's page shows how many pods it has and which plant each pollen came from. The pods in the drawing stay as they are, so that no picture of a past life changes.
- **B6.** A pod has a parent even if that plant is cleared later. Clearing a plant with ripe pods that weren't opened asks first, because its seeds are lost.
- **B7.** For F23, a plant that reached its seeding stage before this part gets one pod of its own pollen, straight into the drawer, when the program first starts with it.
- **B8.** Sowing a bred seed uses it up, as with seasonal seeds.
- **B9.** Own pollen by hand on a plant that rejects it is tried and fails, and takes no pod. The page and the journal then say that the plant doesn't take its own pollen, and so does the journal of one that ends without a pod. Until something like that happens, nothing says so.

### Added while building step 1 (accepted 2026-12-26)

- **B10.** Seeds that aren't kept when a pod is opened stay in it, and can still be taken until the plant is cleared. *Instead:* they are lost when the pod is opened, which would punish a slip.
- **B11.** The question about the flower colour closes when the first buds form, like the other three. Buds show the colour already. *Instead:* until the first flower opens, when the answer is in the picture.
- **B12.** The colour and form of a bred plant's flowers aren't sent to the page before it has buds, so they can't be found by looking behind the page. *Instead:* send them as for the seven kinds, whose packets show them.
- **B13.** The drawer shows the seeds of one pod together, since nothing tells them apart. Sowing takes the first that is left. *Instead:* a line for each seed.
- **B14.** Names of crosses: see Decision 5, which replaced the first idea.
- **B15.** A mutated branch can give or get pollen once it has grown to more than half its size, which is when the drawing shows flowers on it. *Instead:* as soon as the branch appears, before there is a flower to see.

### Added while building the insects (proposed, waits for Colin)

- **B16.** Insects start in the hour in which the program first runs with them. *Instead:* from the day each plant was planted, so that pods would appear in a past that was already seen.
- **B17.** An insect's visit sends no notice. The pod shows on the plant's page and in both journals. *Instead:* a notice for each pod, or only for a new cross.
- **B18.** A cross can be identified only on a plant in flower. Making the same cross by hand identifies it too, and asks for a name. *Instead:* identify it at any stage, before there is anything to tell it by.
- **B19.** (Colin's idea, 2026-12-26) The plant that bears a pod is always known. Which other plant an insect brought the pollen from stays unknown until the cross is identified: on the pod, the seeds, the plants grown from them and in the journals. Identifying compares the cross with the plants of the garden and names the other parent. In a garden it always finds it, because insects only fly between its own plants. If the same cross came about both ways round, the two pods together give the answer away, which is a clue to find. *Instead:* show both parents at once; or let the gardener pick the other parent from a list first, which can still be added.
- **B20.** The insects' numbers are in a file of their own, `rules/garden-rules.json`, without versions. What has happened is stored, so a new number counts only for hours that weren't worked out yet, and no plant's own life or replay changes. *Instead:* a new version of the plants' rules for each change.

## Decision 5. What a cross is called

At first a cross of two kinds was to be named after both, and any later generation "Horanthus hybrid" (F24). Colin asked on 2026-12-26 for names of their own: given by the gardener who made the cross, and otherwise made up.

| Question | Options | For | Against |
| --- | --- | --- | --- |
| **5a. Which plants share a name?** | **A. Every seed of the same two kinds of parent, either way round, and what is bred within the cross (built)** | As orchid growers do it (a *grex*). Few names, and each means something | Plants of one name can look different |
| | B. Every pod | Each pollination feels special | The same cross is named again and again, and a line changes its name each generation |
| | C. Every plant | The most variety | Says nothing about the family; plants can be named already |
| **5b. Can the name be changed?** | **A. At any time (built)** | Mistakes can be corrected | Older journal entries show the new name |
| | B. Until the first seed is sown | Steady names | Typos stay too |
| | C. Never | Simplest | Harshest |
| **5c. What counts as spotting an insects' cross?** (step 2) | A. Looking at the first one in flower | Named by how it looks | Nothing to do for it |
| | B. Opening its pod | Quick | Named before it is seen |
| | C. A tap on "Identify" | The gardener's own find | Easy to miss |
| | **D. As C, with a mark on a cross in flower that nobody has identified (Colin's idea, recommended)** | Can't be missed, and still a find | One more tap |

- A made-up name is two ordinary words, such as "Quiet Harbour". It never repeats in a garden and hints at nothing: no colours, no hidden traits, no words from the seven kinds.
- No two crosses of a gardener share a name, and none is called like one of the seven kinds. An empty name gives the made-up one back.
- The two parents stand below the name: "White button × Tall amber", or "White button × unknown" while the cross isn't identified (B19). A cross has no Latin name.
- Until an insects' cross is identified it keeps its made-up name. It can't be renamed before that. Identifying gives it its first name, and renaming corrects it later.
- Names belong to the gardener's own garden. In Phase 4 whoever first identifies an unknown cross in a park or another place that no gardener owns may suggest its name, and a community poll settles the official one. In a gardener's own garden only they may, even if they haven't yet (Colin, 2026-12-26; W15).

Colin asked for the names and 5c D came from Colin. 5a A and 5b A were accepted with the rest of step 1 on 2026-12-26.

## Tables (migration 0018)

| Table | Holds |
| --- | --- |
| `pollination` | Pollen that reached a flower: the plant that got it, and its branch if it is on one; the plant and branch it came from; when; by hand or by itself; which pod it became, or none if the plant rejected its own pollen; the generation of its seeds, and their kind or cross; its hidden number |
| `bred_cross` | A cross of a gardener: its two parents, each a kind or another cross; its made-up name; what it is called now |
| `bred_seed` | One row for each seed kept: its pod, its number in the pod, its genome, and the plant it became |
| `plant` gains | The pollination it came from, so that its kind is read without touching other plants' rows |
| `pollination_way`, `flower_colour` | Lookups. `guess_kind` gains the flower colour |

## Tables (migration 0019)

| Table | Holds |
| --- | --- |
| `garden` | One row for each gardener: the garden's fixed seed, never sent out, and until when the insects are worked out. It is apart from `gardener`, so that working them out doesn't hold up signing in |
| `pollination_way` gains | "By insects" |
| `bred_cross` gains | When it was identified. Empty for a cross that only insects made |

## How the insects are worked out

1. After a plant is caught up or cared for, and before pollen is put on by hand, the garden is locked and all its living outdoor plants are brought to the same moment.
2. Every whole hour since the last time is gone through in order. A plant takes part if it was in flower and outdoors for the whole hour, also if it has died, moved or been cleared since.
3. The garden's fixed seed, the hour and the plant's number (the order it was planted in) decide whether an insect comes and from which flower. The pollen counts from the end of that hour.
4. A plant whose flowers ended without a pod then uses its own pollen (F16). This was part of a plant's own catch-up before. It has to wait for the insects now, because one may have come in the last hour of its flowers.

A test keeps two gardens with the same seeds, one looked at every few hours and the other only cared for, and they get the same pods (C5).

Varieties (F26) and the family tree (F25) need no more than this and one table for names, which comes with them.

## In what order

1. **Pods and seeds (built 2026-12-26):** migration 0018, pollen by hand, opening pods, the drawer, sowing bred seeds, their names (F14, F16 to F24).
2. **Insects (built 2026-12-26):** migration 0019, visits, and identifying a cross (F15, Decision 5c).
3. **Families:** the family tree, varieties and frost-patterned leaves (F25 to F29). Split from the insects so that each can be reviewed by itself.

## Already built: how a seed gets its genes

`Inheritance.Cross` in the plant core, and version 2 of the gene catalogue with Colin's choices (spec Q1 B and Q2 D).

- Every seed is written under version 2, also when its parents are older. Living plants and the seven kinds keep version 1, where sticky traps ask for hairs of 0.70.
- A trait that is awake doesn't fall asleep again by mutation. It can still be lost by not being passed on.
- The growth form and the pace never change.
- Mimicry has three patterns, which share one sleeping trait's chance.

Tried with 20,000 to 100,000 seeds for each check: the shares match the expected ones, First annual's own seedlings have sticky traps in fewer than 1 in 800, and hidden traits show in about 1 in 100 plants after six generations of random crosses.
