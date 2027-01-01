// Real answers of the API, written by the back end's tests. Don't edit this file: see contract/README.md.
import type { Notice, OpenGarden } from '../../web/src/page/api';

/** The open gardens, of which one is followed. */
export const gardens = [
  {
    "id": "00000000-0000-4000-8000-000000000001",
    "name": "Ada",
    "isFollowed": true
  }
] satisfies OpenGarden[];

/** The notice with a flower from a seed that one gave. */
export const shown = {
  "id": "00000000-0000-4000-8000-000000000002",
  "kind": "flower_shown",
  "level": "info",
  "title": "Guest shows you a flower from your seed",
  "body": "This is how the White button looks in flower.",
  "occurredAt": "2027-04-22T20:20:00+00:00",
  "plantId": null,
  "isRead": false,
  "flower": {
    "id": "00000000-0000-4000-8000-000000000003",
    "looks": {
      "heightCm": 32.2,
      "leafPairs": 3.503,
      "fallenLeafPairs": 0,
      "sideShoots": 2.102,
      "flowers": {
        "buds": 5,
        "opened": 1.745,
        "spent": 0.131,
        "pods": 0,
        "pruned": 0
      },
      "droop": 0,
      "browning": 0,
      "isDaylight": true,
      "plant": {
        "leafForm": "flat",
        "hasGlands": false,
        "hairs": 0.21,
        "flowerColour": "white",
        "petalForm": "single",
        "hasStickyTraps": false,
        "glow": null,
        "mimicry": null,
        "closingSpeed": null,
        "scent": null,
        "moodHue": null,
        "thornLength": null,
        "frostPattern": null,
        "iridescence": null,
        "moonBloom": null,
        "sapHue": null,
        "followsSun": false,
        "podSound": null,
        "stemHabit": null
      },
      "branch": null,
      "bush": null
    }
  }
} satisfies Notice;

/** The notice that somebody follows one's garden. */
export const followed = {
  "id": "00000000-0000-4000-8000-000000000004",
  "kind": "garden_followed",
  "level": "info",
  "title": "Guest follows your garden",
  "body": "They hear of first flowers, once you have seen them, and of varieties that you name. Closing your garden ends it.",
  "occurredAt": "2027-04-22T20:20:00+00:00",
  "plantId": null,
  "isRead": false,
  "flower": null
} satisfies Notice;
