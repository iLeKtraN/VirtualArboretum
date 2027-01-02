# The contract between the two teams

What the back end promises and the page can count on (ADR 0038). `main` holds the only copy that counts. If the contract and the program differ, one of them has a mistake: say so in a request.

| Team | Owns |
| --- | --- |
| **Back end** | How plants live, their genes, the database, the API, hosting: everything outside `web/` |
| **Front end** | Everything in `web/`: the page, how all plants are drawn (the Journal's drawings too, whose style stays), `api.ts`, the service worker |
| **Both** | This folder. The back end writes it, and nothing in it changes without the other team knowing |

## What is here

| File | Holds |
| --- | --- |
| `README.md` | What holds for every answer, and how to ask for a change |
| `CHANGES.md` | Every change to what the API sends, newest first |
| `samples/` | Real answers of the API, as TypeScript |
| `scenery.json` | Example plants for the scenery around the garden (request 0013). Its `revision` goes up when a plant in it changes |
| `plant-language.md` | What a plant's genes mean and how it is built from them, version 1. `plant-language-examples.json` has what both teams' tests must reproduce. The API sends it as `dna` |
| `requests/` | What one team asks of the other |
| `drafts/` | Proposals that aren't agreed yet. Build nothing on them |

What each field means stands beside it in `web/src/page/api.ts` and `web/src/drawing/looks.ts`. SPEC §6.1 and §7 say why.

## What holds for every answer

- **Units.** Centimetres, millimetres of rain, °C. A moment is ISO 8601 with an offset, in UTC. A date without a time (`"2027-05-08"`) is a day at the gardener's place. A share goes from 0 to 1 unless its comment says otherwise.
- **`null` means "nothing to tell"**, for a reason the field's comment gives. A field is never left out: a missing one is a mistake.
- **Hidden stays hidden.** What nobody could have seen on the plant isn't sent: silent genes, a trait that isn't discovered, the flower colour of a bred plant without buds, the full genome, a random seed, stress as a number. The page never guesses at them and may say "not seen yet".
- **Counts have fractions.** 3.4 pairs of leaves are three full ones and a fourth that is 40% grown.
- **Parts are numbered from the oldest**, and a part keeps its number for life. Counts of parts go down only when something happened that the answer also tells. For flowers, `pruned` tells how many of the oldest were cut (ADR 0040).
- **New words can appear.** The page copes with a trait, notice, event or trouble it doesn't know, by leaving it out or by showing the name the API sends with it.
- **The page doesn't work out how a plant lives.** It can compute what is only for the eye, such as the sky. When a plant's own day and the sky differ, `looks.isDaylight` decides what the plant does.

## Sample answers

`samples/*.ts` are answers of the real program with a real database. They show a plant as a seed, in flower, with a ripe pod, with a mutated branch and after it was cut, dead, asleep for the winter and out of season. `tree.ts` shows the first tree in the greenhouse, and `ground.ts` seeds on the ground and a plant that came up by itself. `region.ts` shows a region with its parks and one that isn't open yet, and `wild.ts` what grows wild there, a seed taken home and the plant sown from it. `sighting.ts` shows something to see for two weeks, and the journal's note of it. `account.ts` shows who is signed in and what a link is for, and `guests.ts` the keeper's page for guests. `leaving.ts` shows what leaving answers, and a guest who is being removed. `visit.ts` shows somebody else's garden by night, before and after its owner has seen its surprises. `gifts.ts` shows a gift in the drawer and the plant sown from it, also as a visitor sees it. `following.ts` shows a garden that is followed, and the notices of a follower and of a flower that somebody shows. `outside.ts` shows a pod with pollen from a wild plant, before and after its cross is identified. `park.ts` shows a living park as one of its gardeners and somebody from elsewhere see it, a seed from there, its journal, another park of the zone, and a wild plant that came from it. `names.ts` shows a cross in a park as it is identified and once it has a name, and the journal's line about it. `birds.ts` shows a wild plant whose seed a bird brought, and a seed of it. `neighbours.ts` shows the journals of a plant that warned its neighbours and of the one that was stressed.

- `dotnet test` fails when the API no longer answers so. It needs the test database (`AGENTS.md`).
- `npm run typecheck` in `web/` fails when `api.ts` doesn't describe an answer.
- The page's tests and previews can import them.

They aren't edited by hand. The back end writes them anew after an intended change, and adds the change to `CHANGES.md`:

```
VIRTUALARBORETUM_WRITE_SAMPLES=1 dotnet test --project tests/VirtualArboretum.Api.Tests -- --filter-method "*TheContractsSamples*"
```

`scenery.json` is written and checked in the same way, without a database:

```
VIRTUALARBORETUM_WRITE_SAMPLES=1 dotnet test --project tests/VirtualArboretum.Environment.World.Tests -- --filter-method "*SceneryTests*"
```

Numbers in the samples also change when a plant's rules do. That needs no work on the page.

## Changing something

**Adding** is free: the back end adds a field, writes the samples and `CHANGES.md`, and tells the front end in the pull request. `npm run typecheck` then fails until `api.ts` has the field, so the same pull request adds that line to `api.ts`. It is the one change the back end makes in `web/`.

**Removing or renaming** takes two steps, so that neither side waits for the other:

1. The new field comes beside the old one, and `CHANGES.md` says that the old one will go.
2. When the page on `main` no longer reads the old one, it goes.

**Asking for something:** copy `requests/0000-template.md`, give it the next number, and open a small pull request with only that file. The other team answers there. Colin's merge means yes. The team that owns the work then builds it, and updates the request's status in the same pull request.

**A new trait:** the back end sends its data, what it means and a sample; the front end draws it. Until then the page shows it in words.
