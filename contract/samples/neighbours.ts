// Real answers of the API, written by the back end's tests. Don't edit this file: see contract/README.md.
import type { Journal } from '../../web/src/page/api';

/** Ada has the trait. It was found when Bo beside it was stressed as a day began. */
export const journalOfWarner = {
  "plant": {
    "id": "00000000-0000-4000-8000-000000000001",
    "name": "Ada",
    "kind": {
      "name": "sample-warns",
      "latinName": null,
      "cross": null,
      "variety": null
    },
    "plantedAt": "2027-03-14T09:00:00+00:00",
    "stage": "vegetative",
    "diedAt": null,
    "causeOfDeath": null,
    "takenOutAt": null,
    "isInGarden": true,
    "isSelfSown": false,
    "hasRotted": false,
    "found": null,
    "isGift": false
  },
  "origin": null,
  "gift": null,
  "canShowTo": null,
  "history": [
    {
      "at": "2027-05-12T00:00:00+00:00",
      "kind": "trait_discovered",
      "care": null,
      "detail": {
        "trait": "WRN",
        "other": "Bo",
        "trait_name": "Warns neighbours"
      }
    },
    {
      "at": "2027-05-11T11:00:00+00:00",
      "kind": "milestone",
      "care": null,
      "detail": {
        "code": "second_leaf_pair"
      }
    },
    {
      "at": "2027-05-11T08:20:00+00:00",
      "kind": "care",
      "care": "water",
      "detail": {}
    },
    {
      "at": "2027-05-10T08:20:00+00:00",
      "kind": "care",
      "care": "water",
      "detail": {}
    },
    {
      "at": "2027-05-09T17:00:00+00:00",
      "kind": "stage_changed",
      "care": null,
      "detail": {
        "from": "seedling",
        "to": "vegetative"
      }
    },
    {
      "at": "2027-05-09T08:20:00+00:00",
      "kind": "care",
      "care": "water",
      "detail": {}
    },
    {
      "at": "2027-05-09T05:00:00+00:00",
      "kind": "milestone",
      "care": null,
      "detail": {
        "code": "true_leaves"
      }
    },
    {
      "at": "2027-05-08T09:00:00+00:00",
      "kind": "stage_changed",
      "care": null,
      "detail": {
        "from": "seed",
        "to": "seedling"
      }
    },
    {
      "at": "2027-05-08T08:20:00+00:00",
      "kind": "care",
      "care": "water",
      "detail": {}
    },
    {
      "at": "2027-03-14T08:20:00+00:00",
      "kind": "planted_in",
      "care": null,
      "detail": {
        "to": "outdoors"
      }
    }
  ],
  "notes": [],
  "guesses": [],
  "questions": [
    "first_flower",
    "greatest_height",
    "days_lived"
  ]
} satisfies Journal;

/** Bo got no water. Ada warned its neighbours of that. */
export const journalOfStressed = {
  "plant": {
    "id": "00000000-0000-4000-8000-000000000002",
    "name": "Bo",
    "kind": {
      "name": "First annual",
      "latinName": "Horanthus primus",
      "cross": null,
      "variety": null
    },
    "plantedAt": "2027-03-14T09:00:00+00:00",
    "stage": "vegetative",
    "diedAt": null,
    "causeOfDeath": null,
    "takenOutAt": null,
    "isInGarden": true,
    "isSelfSown": false,
    "hasRotted": false,
    "found": null,
    "isGift": false
  },
  "origin": null,
  "gift": null,
  "canShowTo": null,
  "history": [
    {
      "at": "2027-05-12T00:00:00+00:00",
      "kind": "neighbour_warned",
      "care": null,
      "detail": {
        "other": "Ada"
      }
    },
    {
      "at": "2027-05-11T14:00:00+00:00",
      "kind": "stressed",
      "care": null,
      "detail": {
        "from": "healthy",
        "to": "stressed"
      }
    },
    {
      "at": "2027-05-11T11:00:00+00:00",
      "kind": "milestone",
      "care": null,
      "detail": {
        "code": "second_leaf_pair"
      }
    },
    {
      "at": "2027-05-10T20:00:00+00:00",
      "kind": "needs_water",
      "care": null,
      "detail": {}
    },
    {
      "at": "2027-05-09T17:00:00+00:00",
      "kind": "stage_changed",
      "care": null,
      "detail": {
        "from": "seedling",
        "to": "vegetative"
      }
    },
    {
      "at": "2027-05-09T05:00:00+00:00",
      "kind": "milestone",
      "care": null,
      "detail": {
        "code": "true_leaves"
      }
    },
    {
      "at": "2027-05-08T09:00:00+00:00",
      "kind": "stage_changed",
      "care": null,
      "detail": {
        "from": "seed",
        "to": "seedling"
      }
    },
    {
      "at": "2027-03-14T08:20:00+00:00",
      "kind": "planted_in",
      "care": null,
      "detail": {
        "to": "outdoors"
      }
    }
  ],
  "notes": [],
  "guesses": [],
  "questions": [
    "first_flower",
    "greatest_height",
    "days_lived"
  ]
} satisfies Journal;
