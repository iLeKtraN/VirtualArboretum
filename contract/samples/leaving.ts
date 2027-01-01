// Real answers of the API, written by the back end's tests. Don't edit this file: see contract/README.md.
import type { Guests, Removal } from '../../web/src/page/api';

/** What leaving, and removing a guest, answer. */
export const removal = {
  "removedAt": "2027-03-21T08:20:00+00:00"
} satisfies Removal;

/** A guest whom the keeper removes. */
export const guests = {
  "guests": [
    {
      "id": "00000000-0000-4000-8000-000000000001",
      "name": "Zoë",
      "joinedAt": "2027-01-01T00:00:00+00:00",
      "hasAccess": false,
      "removedAt": "2027-03-21T08:20:00+00:00",
      "hasLeft": false
    }
  ],
  "invitations": [],
  "most": 10
} satisfies Guests;
