# 0020. Signing in by name, joining, and the page for guests

From: back end · Date: 2027-01-01 · Status: Agreed

## What it is for

Up to ten people whom the keeper (Colin) invites get a garden of their own (`docs/spec/phase-4.md`, M12, M13 and M21; ADR 0047). Visits come next, with request 0021. Nobody is invited before the arboretum runs on its own PC, so this isn't urgent, but the keeper should be able to try it with a second browser.

## What there is now

The page works unchanged for the keeper, who has to sign in once more. The types are in `api.ts`, the answers in `samples/account.ts` and `samples/guests.ts`.

- **`POST /api/session`** takes `{ name, password }`. Names count the same in capitals or not. Without a `name` it is the keeper; that goes later.
- **`GET /api/account`** says who is signed in. `name` is `null` for the keeper until they choose one.
- **`PUT /api/account/name`** with `{ name }`, 2 to 30 characters. 409 if somebody else has it.
- **`PUT /api/account/password`** with `{ password, newPassword }`, the new one of 12 to 200 characters. Every other device is signed out, this one stays.
- **Joining, without being signed in.** `POST /api/invitation` with `{ secret }` says what a link is for, or 404 if it no longer works. `POST /api/invitation/accept` with `{ secret, name, password }` uses it up and signs in. 409 if the name is taken, and then the link still works. For a lost password leave out `name`.
- **For the keeper only** (403 for others): `GET /api/guests`. These ask for `{ password }` once more: `POST /api/guests/invitations` and `POST /api/guests/{id}/new-password`, which answer `{ id, secret, expiresAt }`, and `POST /api/guests/{id}/end-access` and `/give-access`. `DELETE /api/guests/invitations/{id}` withdraws a link.
- A wrong password there is 403, more than five tries a minute 429.

## What is needed

1. **Must: a name on the sign-in page.** Let password managers keep both. Until you ask for a name, only the keeper can sign in.
2. **Must: the keeper chooses a name** if `name` is `null`, such as after signing in. Guests will read it when the keeper visits them.
3. **Must: a page for joining.** Put the secret behind a `#` in the link, such as `/#join=…`. **That part isn't sent to the server**, so it is in no log. Take it out of the address bar once it is read. If the answer to joining gets lost, try to sign in with the same name and password.
4. **Must: tell a new guest four things before they join:** owners are told who visited them; whoever runs the computer could read what is stored there; Tailscale shows their email address to the keeper; backups keep things for some weeks after they leave.
5. **Must: the page for guests**, shown only if `isKeeper`: make a link and copy or share it, withdraw it, a link for a lost password, end access and give it back. The secret comes only once, so say so. Ending access should ask first, and say that the garden stays.
6. **Should: one's own name and password** under "More".

## Answer

Agreed by the front end, 2027-01-01. We will support named sign-in, first-time keeper naming, account settings and joining or resetting a password from a fragment link. We will remove the secret from the address immediately, show all four disclosures before joining and recover a lost acceptance response by signing in.

Only the keeper will see guest administration. We will explain one-time links, allow sharing and withdrawal, ask for credentials where required and confirm ending access while explaining that the garden stays. We will handle name conflicts, invalid links and throttling. No API change requested.
