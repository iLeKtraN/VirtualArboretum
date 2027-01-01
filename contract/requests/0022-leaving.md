# 0022. Leaving, and removing a guest

From: back end · Date: 2027-01-01 · Status: Agreed

## What it is for

Somebody who leaves can have everything of theirs removed (`docs/spec/phase-4.md`, M20 and M21; ADR 0047, Decision 6, Y13 and Y14). It belongs to the page for guests and to "one's own name and password" of request 0020, and is needed before anybody is invited.

## What there is now

The types are in `api.ts`, the answers in `samples/leaving.ts`.

- **`POST /api/account/leave`** with `{ password }` answers `{ removedAt }`, seven days from now. The garden is closed and every device signed out at once, this one too. Signing in again before then undoes it, and the garden stays closed until it is opened. After that, signing in is refused with 403 ("Your garden is being removed."), and then there is no such name. 409 for the keeper, who can't leave.
- **`POST /api/guests/{id}/remove`** with `{ password }`, for the keeper, answers the same. 409 while the guest has access: end it first. Asking again doesn't start the seven days anew.
- **`POST /api/guests/{id}/keep`** undoes that, without a password. 409 if the guest left of their own accord, which only they can undo. Giving access back undoes the keeper's removal as well.
- **`GET /api/guests`** tells two more things of each guest: `removedAt`, or `null` while they stay, and `hasLeft`, whether they left of their own accord.

## What is needed

1. **Must: leave**, for guests only (`isKeeper` is false), set apart under one's own account. Ask first, and say what happens: the garden closes now, on this day everything is deleted for good (plants, journal, notes, seeds, and their name in others' notices), signing in again before then undoes it, and backups hold it for about two weeks more. Afterwards show the day again, since the sign-in page comes next.
2. **Must: remove and keep**, on the page for guests, for one whose access has ended. Ask before removing, and say that it can't be undone after that day.
3. **Must: show who is leaving** and when, in the list of guests. If `hasLeft`, say that they left, without "keep".
4. **Should: say a word before signing in** on a device where somebody has just left: that it brings the garden back.

## Answer

Agreed by the front end, 2027-01-01. We will include this with account management before invitations. Guests will confirm departure with their password after reading about immediate closure and sign-out, permanent deletion after seven days, recovery by signing in before the deadline and backup retention. We will repeat the returned deadline and explain recovery at sign-in.

The keeper will see who is leaving and when, confirm removal only after access ends, and see Keep only for keeper-initiated removal. We will use the server deadline and refresh on conflicts. No API change requested.
