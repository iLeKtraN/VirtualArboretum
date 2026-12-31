# 0038. Two teams and a contract

Date: 2026-12-30 · Status: **Accepted** by Colin 2026-12-30 (B, C, with the Journal's drawings at the front end) · Amends ADR 0024 (who draws, and in which style)

## Context

A second team tried new designs of the page, and with them new ways to draw the plants. Colin wants to keep the botanical drawings for the Journal, to have the plants in the garden drawn anew, and to split the work: one team for the page and all drawing, one for the data and the API. They then need a way to agree on what goes between them.

## Decision 1. Where the line goes

| Option | For | Against |
| --- | --- | --- |
| A. By feature: each team builds a whole feature | Nobody waits for the other | Both change the same files, and the drawing overhaul touches every feature |
| **B. Page and drawing against data and API** | Follows the folders: `web/` and everything else. The API is already the only way between them | A new trait needs both teams |
| B2. As B, but the back end keeps the Journal's drawings | Their style is settled and the tests exist | Two teams draw plants. Colin decided against it |

**B.** The front end owns all of `web/`. The botanical style of ADR 0024 now holds for the Journal; the herbarium, family tree and replay keep it for now. How plants look in the garden is the front end's to design. The rest of ADR 0024 stays: above all, the server sends only what can be seen.

## Decision 2. How the teams agree

| Option | For | Against |
| --- | --- | --- |
| A. Colin carries documents back and forth | Nothing to set up | Slow, and copies go out of date unnoticed |
| B. A generated API description (OpenAPI) | Machine-checked | Says nothing of meaning, ranges or what is hidden; another tool to look after |
| **C. A folder in the repository: meaning in words, real answers as samples, requests as small pull requests** | One place, with history. Both sides' tests check the same samples. No new dependency | The samples have to be written anew when an answer changes |

**C**, in `contract/`. Its rules are in `contract/README.md`. One person can run it: a request is one file, and Colin's merge is the answer.

## Consequences

- `docs/UI-TRIAL-BRIEF.md`, which forbade most changes to the page, is gone. What it said about the page's code, the server's limits and a scratch garden is now in `web/docs/WORKING-ON-THE-PAGE.md`.
- Short branches from `main` for both teams. The back end's status is in `docs/HANDOFF.md`, the front end's in `web/docs/`.
- The first samples found a difference at once: a field that the API sent and `api.ts` didn't describe.
- The front end's proposal of 2026-12-30 (87 genes, a structure graph, an environment block) was reviewed, and Colin agrees with the review: the page builds a plant from its id and numbered parts, the environment block comes first, and most of the genes wait. What it asked of the genes is taken further in ADR 0039.
