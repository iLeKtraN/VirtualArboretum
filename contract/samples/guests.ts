// Real answers of the API, written by the back end's tests. Don't edit this file: see contract/README.md.
import type { Guests } from '../../web/src/page/api';

/** A guest with a link for a new password, and a link for somebody new. */
export const guests = {
  "guests": [
    {
      "id": "00000000-0000-4000-8000-000000000001",
      "name": "Zoë",
      "joinedAt": "2027-03-14T08:20:00+00:00",
      "hasAccess": true,
      "removedAt": null,
      "hasLeft": false
    }
  ],
  "invitations": [
    {
      "id": "00000000-0000-4000-8000-000000000002",
      "guest": "00000000-0000-4000-8000-000000000001",
      "createdAt": "2027-03-14T08:20:00+00:00",
      "expiresAt": "2027-03-21T08:20:00+00:00"
    },
    {
      "id": "00000000-0000-4000-8000-000000000003",
      "guest": null,
      "createdAt": "2027-03-14T08:20:00+00:00",
      "expiresAt": "2027-03-21T08:20:00+00:00"
    }
  ],
  "most": 10
} satisfies Guests;
