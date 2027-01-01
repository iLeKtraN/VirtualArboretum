# 0048. Giving seeds and following a garden (Phase 4, part 3)

Date: 2027-01-01 · Status: **Proposed**, with Decision 5 decided by Colin the same day: any seed can go to anybody in any region. Nothing is built until Colin has chosen the rest

How a seed goes from one gardener's drawer to another's, and how somebody follows a garden. The rules are M23 to M29 of `docs/spec/phase-4.md`, which is approved. This asks what they leave open.

Settled and not reopened: a real seed is given, not a code; it is in the other's drawer at once and can't be taken back; a gift says who gave it, its parents and how they looked; it keeps the name of its cross and variety; no asking, trading, price or count; a gift isn't one of the week's finds.

Nothing here depends on outside services, so nothing was looked up.

## What makes it harder than it sounds

- **A bred seed has no facts of its own today.** Its parents, its cross and its generation are read from its parents' plants, and those belong to the giver. When the giver leaves, the plants are deleted (ADR 0047, 6B).
- **Names belong to a garden.** Two gardeners can have bred the same cross and called it by two names.
- **To give, one has to know who is there.** But nobody is told of a closed garden (ADR 0047, 2A), nor of where anybody lives (Z4).

## Decision 1: what a given seed brings along

| Option | For | Against |
| --- | --- | --- |
| A. Nothing: it goes on pointing to its parents in the giver's garden | Nothing to copy | Breaks when the giver leaves. One garden's pages would read another's private plants |
| **B. A label, written as it is given: its two parents with their names and how they looked in flower, its cross, variety, generation and date (recommended)** | Stands by itself whatever becomes of the giver. Says just what M25 asks for | The new owner's family tree ends at these two parents |
| C. The label, and three generations of ancestors | A longer family tree | Much to copy with every seed, and it tells a good deal about the giver's garden |

With B, a label doesn't change later, even if the giver renames a plant.

## Decision 2: hidden traits on the parents' pictures

If the giver has seen a parent's leaves glow, does the label show it? "Nothing hints at what it hides" (M25) can be read either way.

| Option | For | Against |
| --- | --- | --- |
| **A. Yes, the parents as the giver saw them, like in the giver's own family tree (recommended)** | True to how they looked. Breeders know the parents, and the seed still isn't sure to have it. A visitor to an open garden sees the same | The new owner can guess what may turn up |
| B. No, only colour, petals, leaves and height | The surprise is whole | The label leaves out something the giver knows, and the giver would probably tell anyway |

Either way, a trait that the giver hasn't found is never on the label, nor told to the giver.

## Decision 3: when the new owner already has the same cross

Ada calls marigold with winter candle "Quiet Harbour". Ben has bred the same and calls it "Lucky River". Ada gives Ben a seed.

| Option | For | Against |
| --- | --- | --- |
| **A. It stays "Quiet Harbour, named by Ada" in Ben's garden, beside his own (recommended)** | As M26 says. Nobody's names change | One cross under two names in one garden. If Ben crosses the two, that counts as a new cross |
| B. In Ben's garden it becomes a "Lucky River". Only its label remembers the other name | One cross, one name in each garden | The gift loses the name it came with, against M26 |
| C. One name for everybody: whoever makes a cross first names it | As in botany | Takes naming away from everybody else, against a settled choice (ADR 0036, W15). Tells people what others have bred |

The same goes for varieties. Seed that comes back to the gardener who named it is simply their own cross again.

## Decision 4: to whom one can give

| Option | For | Against |
| --- | --- | --- |
| A. Everybody who has joined, by name | Gifts reach everybody | Tells of people who keep their garden closed, which ADR 0047 avoids |
| B. Only those whose garden is open | No new list and no switch | Who is shy about visitors can't be given anything |
| **C. Everybody who allows it, with a switch of their own: "Others can give me seeds" (recommended)** | Works with a closed garden too. Whoever gets too many can switch it off | One more switch, off until chosen. The page has to ask for it once, or nobody finds it |

The list is by name, in alphabetical order. Who has it switched off isn't in it, and nobody is told.

## Decision 5: whether wild finds stay in the region

ADR 0045 (3D) and M24 said that a wild find or a seasonal seed can go only to somebody in the giver's region. Whoever is offered as a recipient is thereby known to live within about 120 km. And since nobody's place is checked (ADR 0045, S6), somebody could change their own place again and again to search for another gardener.

| Option | For | Against |
| --- | --- | --- |
| A. The list for a find shows everybody in the region who takes seeds | Nothing to set | Tells where people live without asking them, and can be used to search |
| B. It shows only those who allow it: "Gardeners in my region may know that I live here". One has to allow it oneself to see others (recommended at first) | Nobody is found who doesn't want to be | A second switch. Few finds are given until both have it on |
| C. Finds and seasonal seeds aren't given at all, only what is bred from them | Nothing to tell, and less to build | Changes M24. A find has to be grown first, which takes weeks |
| **D. No limit: every seed can go to anybody, in any region (Colin, 2027-01-01)** | Somebody who can't travel gets seeds from friends who do. The first guests live from Southern California to British Columbia, and most would have nobody in their region to give a find to. One rule for all seeds, no second switch, and nobody's region can be guessed | Changes 3D and M24. A friend can send what only a traveller could have brought. Regions differ less, as friends share what grows in theirs. Hard to take back later |

**Colin chose D.** Colin's words: not everyone may be in a position to travel, and this lets friends who do travel give seeds from their travels. Gathering stays as it is: three finds a week, in the region where one is. What travellers of Phase 5 do is thereby to gather and bring, for themselves and for friends.

## Decision 6: giving a gift on

| Option | For | Against |
| --- | --- | --- |
| **A. A seed one was given can be given on, by the same rules (recommended)** | A seed that one has no place for finds somebody who has. The label then says who bred it and who gave it last | The first giver may be surprised to see it elsewhere. They aren't told |
| B. Only seeds one has bred or found oneself | Every gift is the giver's own work, as ADR 0045 put it | Gifts pile up in a full drawer. To pass it on, one has to grow it and give its seeds |

## Decision 7: does the giver hear what became of the seed

This isn't in the spec. Without it a giver hears nothing, unless they follow the other's garden.

| Option | For | Against |
| --- | --- | --- |
| A. Nothing | Nothing to build, and nobody feels watched | The nicest moment of a gift goes unseen |
| **B. When it first flowers, the new owner can tap "Show it to Ada", once. Ada gets a notice with the flower's picture (recommended)** | A thank-you without words, and only if one wants to. Works with a closed garden | One more button and notice. It could feel expected, so it is never asked for twice, and the giver isn't told that it is possible for this seed |
| C. The giver is told by itself | Never forgotten | Tells what goes on in a garden that may be closed |

B has no text, so it isn't a way to send messages, which the spec leaves out.

## Decision 8: a drawer without end (W20)

Seeds never spoil, and three finds a week are more than twelve places can hold. Gifts add to it.

| Option | For | Against |
| --- | --- | --- |
| A. Leave it: one can give seeds away | Nothing to build | Helps only if somebody wants them |
| **B. A seed can also be let go: after a question, it is gone from the drawer (recommended)** | Everybody can keep a tidy drawer | Can't be undone |
| C. The drawer holds a fixed number | Never too long | Punishes collecting, and decides for the gardener |

With B the program only marks the seed, so that no record of a pod changes.

## Decision 9: which first flowers a follower hears of

M28 says that news are a first flower and a newly named variety.

| Option | For | Against |
| --- | --- | --- |
| **A. The first flower of every plant, together in at most one notice a day for each garden (recommended)** | Simple, and a new guest's garden has news too. Twelve places give perhaps one or two a week | Plants from the shelf are in it, which everybody knows |
| B. Only of plants that were bred, found or given | More worth a visit | A garden of shelf plants never has news |
| C. Only the first of each kind or cross in that garden | The fewest | Goes quiet after some months, though new varieties still count |

## Small rules

| # | Rule | Why |
| --- | --- | --- |
| G1 | Up to three seeds of one pod can be given at once, with one notice. The page asks once more before it gives | It can't be taken back |
| G2 | Giving is one step in the database, with both gardens locked in a fixed order. The same request sent twice gives once | Z7: a seed is in exactly one drawer |
| G3 | The notice: "Ada gave you a seed of Quiet Harbour". In the list; on a device only if the gardener turns that on | As with visits |
| G4 | The giver's pod then says that the seed was given away, without to whom and without a count | M27 |
| G5 | The label of a wild find keeps the region, the park and the date, and who found it. *(The first G5, that a find could only be given in the region where it was found, fell away with 5D)* | M7. A gift from a journey tells where it is from. It usually also tells in which region the giver lives, so the page shows the label before the seed is given |
| G6 | A cross made by insects and not identified can be given. Its label says that the pollen came with an insect. Once it flowers, the new owner can identify it in the usual way, and the giver isn't told | M25: the giver isn't shown more than they knew |
| G7 | A plant grown from a gift starts a line of its own (F26): its offspring are the first generation. It doesn't bring along the giver's counted plants | The program can count only plants that are in the garden |
| G8 | A given variety keeps its name while its offspring look like it (F27). The new owner can't rename a cross or variety that was named by somebody else | M26 |
| G9 | If the giver later renames the cross, what was given keeps the old name | A label doesn't change |
| G10 | When a giver leaves, their name and the names of their plants go from all labels. The names of crosses and varieties stay, without who gave them | M20. The name of a plant can be personal |
| G11 | Nobody can give to, or be given by, somebody who is leaving or whose access has ended | The garden is closed |
| G12 | Visitors see the name of a cross and who named it, not that the plant was a gift | M16 |
| G13 | **Following:** anybody can follow a garden that is open to them, and stop at any time. The owner is told once, with the name. Following again isn't told again | M28 |
| G14 | News of a first flower waits until the owner has had it on the screen. If the garden is closed, the news end, and opening it again doesn't bring them back: one has to follow again | M28, and the one moment of ADR 0047, 1A |
| G15 | How many follow a garden is shown to nobody | M19 |

## To build, once accepted

Two steps, each a pull request of its own. Each migration is applied to the real database only with Colin's go-ahead.

1. **Giving.** The label, the switch, giving, sowing a gift, giving it on, letting a seed go, and the notice. Migration 0034, request 0023 to the front end. Tests: Z7 with many gifts at the same moment and with lost answers; Z4 and Z5 for every new request; a gift outlives its giver (Z11), which adds the new tables to the procedure that removes a garden; and the plants there are now are unchanged (Z1).
2. **Following,** and "Show it to Ada". Migration 0035, request 0024. Tests: no news before the owner has seen it, and none after the garden is closed.

The plant core isn't touched. A given seed has the same genes as before, and its plant lives by the rules of the garden it is sown in.

As with part 2, this can be built before anybody is invited. Until there is a guest, Colin sees only that a seed can be let go.

## One-person test

- No new dependency, no service, and nothing that runs by itself but the daily notice of news, which the watch for notices can send.
- No by-hand work for Colin. Names can be rude, but everybody is invited and known, and who is bothered can switch gifts off.
- The riskiest part is the label: several pages read a plant's parents and cross from other plants, and each has to work for a plant that has none in the garden. Tests go through every such page with a gift.

## Recommendation

**1B, 2A, 3A, 4C, 6A, 7B, 8B, 9A**, with G1 to G15. Decision 5 is made: 5D.

## Consequences, if accepted

- The Phase 4 spec is changed where this is narrower or wider than it: M23 (only to those who allow it), and "Show it to Ada" as a new rule.
- M24, 3D of ADR 0045 and the row on travellers in `ARCHITECTURE.md` are already changed, with 5D.
- W20 closes with 8B.
- Seeds from one garden then live in another. The rule that nobody writes in somebody else's garden (ADR 0047) gets its one exception: a gift arrives in the other's drawer.
