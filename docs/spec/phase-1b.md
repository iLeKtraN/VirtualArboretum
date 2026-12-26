# Specification: Phase 1b, Looking Back

Version 1.0.2 · Status: **Approved** 2026-12-25 · Owner: Colin

Choices behind it: `../adr/0028-looking-back.md`. It adds to the approved Phase 1 spec (`../SPEC.md`) and keeps the principles in `engagement.md`: it helps the gardener look more closely, never punishes being away, and never hints at a hidden trait.

## 1. Growth replay

- When the last look on this device was more than 6 hours ago, a line above the plant says what changed since, with a button to watch it.
- The whole life of any plant, living or dead, can be played from its journal.

| # | Rule |
| --- | --- |
| P1 | A whole life plays in about 30 seconds. The time since the last look plays in 5 to 10 |
| P2 | It can be paused, and a slider moves to any moment. The date and what happened then are shown in words |
| P3 | The background stays day throughout, so that it doesn't flicker. Leaves that glow only at night therefore don't glow in a replay |
| P4 | A mutated branch and hidden traits appear from the hour they were first seen, not before |
| P5 | With reduced motion, it steps through still pictures, one for each notable event |
| P6 | The time of the last look is kept on the device. Another device has its own, and the first look on a device offers the whole life instead |
| P7 | If the replay doesn't end where the saved plant is, the page says that it may differ from what was seen |

## 2. Field journal

- The history page (SPEC §7.5) becomes the journal, for living and dead plants. Everything on it is kept.
- At the top: the plant's dates, its age, its height or greatest height, the replay and the guesses. Below, newest first, by day: pressed drawings, notes, events and care.

| # | Rule |
| --- | --- |
| P8 | A stage's pressed drawing appears when the stage is over: the plant with the most open flowers for flowering, and as it was in the last hour for every other stage. The seed has none |
| P9 | It is flat, still and in faded colours, with the stage, height and date below it. Small plants are drawn larger. It is worked out like the replay and not stored |
| P10 | A note is plain text of up to 1,000 characters, dated when it was written. There can be several a day, also after the plant has died |
| P11 | A note can be edited, and then says so. Deleting asks first and is final |

## 3. Guesses

- The gardener can guess the day of the first flower, the greatest height in centimetres, and the number of days the plant will live. Each is optional.

| # | Rule |
| --- | --- |
| P12 | A guess can be made until the first buds form. From then on the question isn't asked |
| P13 | One guess for each question. It can't be changed, and the page says so before it is made |
| P14 | Beside the question is what the seed packet said, and what the gardener's own earlier plants did. Nothing else |
| P15 | Once it is known, the journal shows the guess, what happened, and the difference: "You guessed January 8. It opened on January 10, 2 days later." There is no score |
| P16 | It also shows in the line about what changed since the last look. There is no notice for it |
| P17 | If the plant dies before it flowers, the page says only that. Height and days still count |

## 4. Acceptance criteria

| # | Criterion | Proof |
| --- | --- | --- |
| B1 | A replay shows every hour as it was lived, however the visits were spread | Test with random lives |
| B2 | Nothing hidden shows in a replay, a pressed drawing or a guess before it was found | Test |
| B3 | A replay can be paused and moved by keyboard, and stands still with reduced motion | Test, and tried by hand |
| B4 | The first real plant has a journal, with a pressed drawing for each stage it finished | Tried on the real plant |
| B5 | Notes and guesses survive a restore | Restore test |
| B6 | It plays smoothly on Colin's phone | Tried on the phone |

## 5. Build order

1. Replay: no migration. **Built.** B1 is met, and B2 and B3 for the replay.
2. Journal: migration 0013. **Built.** B2 is met for the pressed drawings too. B4 waits for the first real plant, and B5 for the restore test.
3. Guesses: migration 0014. **Built.** B2 is met for guesses too: help comes only from the seed packet and earlier plants.

## Spec changelog

| Version | Date | Change |
| --- | --- | --- |
| 0.1 | 2026-12-25 | First draft |
| 1.0 | 2026-12-25 | Approved by Colin, with every choice as recommended |
| 1.0.1 | 2026-12-25 | §5: the journal is built; no rule changed |
| 1.0.2 | 2026-12-25 | §5: the guesses are built; no rule changed |
