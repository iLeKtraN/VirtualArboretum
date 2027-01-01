// Real answers of the API, written by the back end's tests. Don't edit this file: see contract/README.md.
import type { Account, LinkPurpose } from '../../web/src/page/api';

/** The keeper of the arboretum. */
export const account = {
  "name": "Ada",
  "isKeeper": true
} satisfies Account;

/** What a link for a new guest is for. */
export const linkToJoin = {
  "name": null
} satisfies LinkPurpose;
