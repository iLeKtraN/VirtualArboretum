// Real answers of the API, written by the back end's tests. Don't edit this file: see contract/README.md.
import type { Family, Journal, Specimen } from '../../web/src/page/api';

/** A plant from the shelf that bore a pod. */
export const journal = {
  "plant": {
    "id": "00000000-0000-4000-8000-000000000001",
    "name": null,
    "kind": {
      "name": "White button",
      "latinName": "Horanthus candidus",
      "cross": null,
      "variety": null
    },
    "plantedAt": "2027-03-19T09:00:00+00:00",
    "stage": "seeding",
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
      "at": "2027-04-11T10:20:00+00:00",
      "kind": "care",
      "care": "water",
      "detail": {}
    },
    {
      "at": "2027-04-10T10:20:00+00:00",
      "kind": "care",
      "care": "water",
      "detail": {}
    },
    {
      "at": "2027-04-09T10:20:00+00:00",
      "kind": "care",
      "care": "water",
      "detail": {}
    },
    {
      "at": "2027-04-08T16:00:00+00:00",
      "kind": "stage_changed",
      "care": null,
      "detail": {
        "from": "flowering",
        "to": "seeding"
      }
    },
    {
      "at": "2027-04-08T10:20:00+00:00",
      "kind": "care",
      "care": "water",
      "detail": {}
    },
    {
      "at": "2027-04-07T10:20:00+00:00",
      "kind": "care",
      "care": "feed",
      "detail": {}
    },
    {
      "at": "2027-04-06T10:20:00+00:00",
      "kind": "pollinated",
      "care": null,
      "detail": {
        "way": "by_hand",
        "result": "pod",
        "side": "received",
        "other": "Bert"
      }
    },
    {
      "at": "2027-04-06T08:20:00+00:00",
      "kind": "care",
      "care": "water",
      "detail": {}
    },
    {
      "at": "2027-04-05T08:20:00+00:00",
      "kind": "care",
      "care": "water",
      "detail": {}
    },
    {
      "at": "2027-04-04T14:00:00+00:00",
      "kind": "milestone",
      "care": null,
      "detail": {
        "code": "full_bloom"
      }
    },
    {
      "at": "2027-04-04T08:20:00+00:00",
      "kind": "care",
      "care": "water",
      "detail": {}
    },
    {
      "at": "2027-04-03T08:20:00+00:00",
      "kind": "care",
      "care": "water",
      "detail": {}
    },
    {
      "at": "2027-04-02T16:00:00+00:00",
      "kind": "stage_changed",
      "care": null,
      "detail": {
        "from": "vegetative",
        "to": "flowering"
      }
    },
    {
      "at": "2027-04-02T08:20:00+00:00",
      "kind": "care",
      "care": "water",
      "detail": {}
    },
    {
      "at": "2027-04-01T14:00:00+00:00",
      "kind": "milestone",
      "care": null,
      "detail": {
        "code": "buds_forming"
      }
    },
    {
      "at": "2027-04-01T08:20:00+00:00",
      "kind": "care",
      "care": "water",
      "detail": {}
    },
    {
      "at": "2027-03-31T08:20:00+00:00",
      "kind": "care",
      "care": "water",
      "detail": {}
    },
    {
      "at": "2027-03-30T15:00:00+00:00",
      "kind": "milestone",
      "care": null,
      "detail": {
        "code": "full_leaf"
      }
    },
    {
      "at": "2027-03-30T08:20:00+00:00",
      "kind": "care",
      "care": "water",
      "detail": {}
    },
    {
      "at": "2027-03-29T08:20:00+00:00",
      "kind": "care",
      "care": "water",
      "detail": {}
    },
    {
      "at": "2027-03-28T09:00:00+00:00",
      "kind": "milestone",
      "care": null,
      "detail": {
        "code": "half_height"
      }
    },
    {
      "at": "2027-03-28T08:20:00+00:00",
      "kind": "care",
      "care": "feed",
      "detail": {}
    },
    {
      "at": "2027-03-27T08:20:00+00:00",
      "kind": "care",
      "care": "water",
      "detail": {}
    },
    {
      "at": "2027-03-26T08:20:00+00:00",
      "kind": "care",
      "care": "water",
      "detail": {}
    },
    {
      "at": "2027-03-25T15:00:00+00:00",
      "kind": "milestone",
      "care": null,
      "detail": {
        "code": "side_shoots"
      }
    },
    {
      "at": "2027-03-25T08:20:00+00:00",
      "kind": "care",
      "care": "water",
      "detail": {}
    },
    {
      "at": "2027-03-24T08:20:00+00:00",
      "kind": "care",
      "care": "water",
      "detail": {}
    },
    {
      "at": "2027-03-23T09:00:00+00:00",
      "kind": "milestone",
      "care": null,
      "detail": {
        "code": "second_leaf_pair"
      }
    },
    {
      "at": "2027-03-23T08:20:00+00:00",
      "kind": "care",
      "care": "water",
      "detail": {}
    },
    {
      "at": "2027-03-22T08:20:00+00:00",
      "kind": "care",
      "care": "water",
      "detail": {}
    },
    {
      "at": "2027-03-21T11:00:00+00:00",
      "kind": "stage_changed",
      "care": null,
      "detail": {
        "from": "seedling",
        "to": "vegetative"
      }
    },
    {
      "at": "2027-03-21T08:20:00+00:00",
      "kind": "care",
      "care": "feed",
      "detail": {}
    },
    {
      "at": "2027-03-20T12:00:00+00:00",
      "kind": "milestone",
      "care": null,
      "detail": {
        "code": "true_leaves"
      }
    },
    {
      "at": "2027-03-20T08:20:00+00:00",
      "kind": "care",
      "care": "water",
      "detail": {}
    },
    {
      "at": "2027-03-19T14:00:00+00:00",
      "kind": "stage_changed",
      "care": null,
      "detail": {
        "from": "seed",
        "to": "seedling"
      }
    }
  ],
  "notes": [
    {
      "id": "00000000-0000-4000-8000-000000000002",
      "text": "Three seeds in the first pod.",
      "writtenAt": "2027-04-11T10:20:00+00:00",
      "editedAt": null
    }
  ],
  "guesses": [],
  "questions": [
    "first_flower",
    "greatest_height",
    "days_lived"
  ]
} satisfies Journal;

/** A plant that died of neglect. */
export const journalOfDead = {
  "plant": {
    "id": "00000000-0000-4000-8000-000000000003",
    "name": null,
    "kind": {
      "name": "First annual",
      "latinName": "Horanthus primus",
      "cross": null,
      "variety": null
    },
    "plantedAt": "2027-03-19T09:00:00+00:00",
    "stage": "vegetative",
    "diedAt": "2027-03-26T08:00:00+00:00",
    "causeOfDeath": "neglect",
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
      "at": "2027-03-26T08:00:00+00:00",
      "kind": "died",
      "care": null,
      "detail": {
        "cause": "neglect"
      }
    },
    {
      "at": "2027-03-25T03:00:00+00:00",
      "kind": "dying",
      "care": null,
      "detail": {
        "from": "wilting",
        "to": "dying"
      }
    },
    {
      "at": "2027-03-23T08:00:00+00:00",
      "kind": "wilted",
      "care": null,
      "detail": {
        "from": "stressed",
        "to": "wilting"
      }
    },
    {
      "at": "2027-03-22T14:00:00+00:00",
      "kind": "stressed",
      "care": null,
      "detail": {
        "from": "healthy",
        "to": "stressed"
      }
    },
    {
      "at": "2027-03-21T20:00:00+00:00",
      "kind": "needs_water",
      "care": null,
      "detail": {}
    },
    {
      "at": "2027-03-21T12:00:00+00:00",
      "kind": "stage_changed",
      "care": null,
      "detail": {
        "from": "seedling",
        "to": "vegetative"
      }
    },
    {
      "at": "2027-03-20T13:00:00+00:00",
      "kind": "milestone",
      "care": null,
      "detail": {
        "code": "true_leaves"
      }
    },
    {
      "at": "2027-03-19T14:00:00+00:00",
      "kind": "stage_changed",
      "care": null,
      "detail": {
        "from": "seed",
        "to": "seedling"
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

/** A plant from a bred seed. */
export const journalOfBred = {
  "plant": {
    "id": "00000000-0000-4000-8000-000000000004",
    "name": null,
    "kind": {
      "name": "Evening Lantern",
      "latinName": null,
      "cross": {
        "id": "00000000-0000-4000-8000-000000000005",
        "name": "Evening Lantern",
        "parents": [
          "White button",
          "Tall amber"
        ],
        "isIdentified": true,
        "isGiven": false,
        "namedBy": null
      },
      "variety": null
    },
    "plantedAt": "2027-04-11T11:00:00+00:00",
    "stage": "seed",
    "diedAt": null,
    "causeOfDeath": null,
    "takenOutAt": null,
    "isInGarden": true,
    "isSelfSown": false,
    "hasRotted": false,
    "found": null,
    "isGift": false
  },
  "origin": {
    "pod": "00000000-0000-4000-8000-000000000006",
    "kind": {
      "name": "Evening Lantern",
      "latinName": null,
      "cross": {
        "id": "00000000-0000-4000-8000-000000000005",
        "name": "Evening Lantern",
        "parents": [
          "White button",
          "Tall amber"
        ],
        "isIdentified": true,
        "isGiven": false,
        "namedBy": null
      },
      "variety": null
    },
    "generation": 1,
    "seedParent": {
      "id": "00000000-0000-4000-8000-000000000001",
      "name": "White button"
    },
    "pollenParent": {
      "id": "00000000-0000-4000-8000-000000000007",
      "name": "Bert"
    },
    "pollinatedAt": "2027-04-06T10:20:00+00:00",
    "outside": null
  },
  "gift": null,
  "canShowTo": null,
  "history": [
    {
      "at": "2027-04-11T10:20:00+00:00",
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
    "days_lived",
    "flower_colour"
  ]
} satisfies Journal;

/** The family of the bred plant. */
export const family = {
  "plants": [
    {
      "plant": {
        "id": "00000000-0000-4000-8000-000000000007",
        "name": "Bert",
        "kind": {
          "name": "Tall amber",
          "latinName": "Horanthus electrinus",
          "cross": null,
          "variety": null
        },
        "plantedAt": "2027-03-14T09:00:00+00:00",
        "stage": "seeding",
        "diedAt": null,
        "causeOfDeath": null,
        "takenOutAt": null,
        "isInGarden": true,
        "isSelfSown": false,
        "hasRotted": false,
        "found": null,
        "isGift": false
      },
      "parents": null,
      "looks": {
        "heightCm": 131.5,
        "leafPairs": 13.149,
        "fallenLeafPairs": 0,
        "sideShoots": 7.889,
        "flowers": {
          "buds": 20,
          "opened": 20,
          "spent": 7.8,
          "pods": 0,
          "pruned": 0
        },
        "droop": 0.195,
        "browning": 0,
        "isDaylight": true,
        "plant": {
          "leafForm": "flat",
          "hasGlands": false,
          "hairs": 0.45,
          "flowerColour": "yellow",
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
      },
      "traits": [],
      "gift": null
    },
    {
      "plant": {
        "id": "00000000-0000-4000-8000-000000000001",
        "name": null,
        "kind": {
          "name": "White button",
          "latinName": "Horanthus candidus",
          "cross": null,
          "variety": null
        },
        "plantedAt": "2027-03-19T09:00:00+00:00",
        "stage": "seeding",
        "diedAt": null,
        "causeOfDeath": null,
        "takenOutAt": null,
        "isInGarden": true,
        "isSelfSown": false,
        "hasRotted": false,
        "found": null,
        "isGift": false
      },
      "parents": null,
      "looks": {
        "heightCm": 35,
        "leafPairs": 3.503,
        "fallenLeafPairs": 0,
        "sideShoots": 2.102,
        "flowers": {
          "buds": 5,
          "opened": 5,
          "spent": 1.725,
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
      },
      "traits": [],
      "gift": null
    },
    {
      "plant": {
        "id": "00000000-0000-4000-8000-000000000004",
        "name": null,
        "kind": {
          "name": "Evening Lantern",
          "latinName": null,
          "cross": {
            "id": "00000000-0000-4000-8000-000000000005",
            "name": "Evening Lantern",
            "parents": [
              "White button",
              "Tall amber"
            ],
            "isIdentified": true,
            "isGiven": false,
            "namedBy": null
          },
          "variety": null
        },
        "plantedAt": "2027-04-11T11:00:00+00:00",
        "stage": "seed",
        "diedAt": null,
        "causeOfDeath": null,
        "takenOutAt": null,
        "isInGarden": true,
        "isSelfSown": false,
        "hasRotted": false,
        "found": null,
        "isGift": false
      },
      "parents": {
        "seed": {
          "id": "00000000-0000-4000-8000-000000000001",
          "name": "White button"
        },
        "pollen": {
          "id": "00000000-0000-4000-8000-000000000007",
          "name": "Bert"
        },
        "isPollenUnknown": false,
        "outside": null
      },
      "looks": null,
      "traits": [],
      "gift": null
    }
  ],
  "line": null
} satisfies Family;

/** What was found. */
export const herbarium = [
  {
    "group": "kind",
    "code": "annual-03",
    "name": "Tall amber",
    "latinName": "Horanthus electrinus",
    "seenAt": "2027-03-14T16:00:00+00:00",
    "plant": {
      "id": "00000000-0000-4000-8000-000000000007",
      "name": "Bert",
      "kind": {
        "name": "Tall amber",
        "latinName": "Horanthus electrinus",
        "cross": null,
        "variety": null
      },
      "plantedAt": "2027-03-14T09:00:00+00:00",
      "stage": "seeding",
      "diedAt": null,
      "causeOfDeath": null,
      "takenOutAt": null,
      "isInGarden": true,
      "isSelfSown": false,
      "hasRotted": false,
      "found": null,
      "isGift": false
    },
    "looks": {
      "heightCm": 131.5,
      "leafPairs": 13.149,
      "fallenLeafPairs": 0,
      "sideShoots": 7.889,
      "flowers": {
        "buds": 20,
        "opened": 20,
        "spent": 7.8,
        "pods": 0,
        "pruned": 0
      },
      "droop": 0.195,
      "browning": 0,
      "isDaylight": true,
      "plant": {
        "leafForm": "flat",
        "hasGlands": false,
        "hairs": 0.45,
        "flowerColour": "yellow",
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
  },
  {
    "group": "kind",
    "code": "annual-01",
    "name": "First annual",
    "latinName": "Horanthus primus",
    "seenAt": "2027-03-19T15:00:00+00:00",
    "plant": {
      "id": "00000000-0000-4000-8000-000000000003",
      "name": null,
      "kind": {
        "name": "First annual",
        "latinName": "Horanthus primus",
        "cross": null,
        "variety": null
      },
      "plantedAt": "2027-03-19T09:00:00+00:00",
      "stage": "vegetative",
      "diedAt": "2027-03-26T08:00:00+00:00",
      "causeOfDeath": "neglect",
      "takenOutAt": null,
      "isInGarden": true,
      "isSelfSown": false,
      "hasRotted": false,
      "found": null,
      "isGift": false
    },
    "looks": {
      "heightCm": 4,
      "leafPairs": 0.464,
      "fallenLeafPairs": 0,
      "sideShoots": 0,
      "flowers": {
        "buds": 0,
        "opened": 0,
        "spent": 0,
        "pods": 0,
        "pruned": 0
      },
      "droop": 0,
      "browning": 0,
      "isDaylight": true,
      "plant": {
        "leafForm": "cupped",
        "hasGlands": false,
        "hairs": 0.76,
        "flowerColour": "red",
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
  },
  {
    "group": "kind",
    "code": "annual-02",
    "name": "White button",
    "latinName": "Horanthus candidus",
    "seenAt": "2027-03-19T15:00:00+00:00",
    "plant": {
      "id": "00000000-0000-4000-8000-000000000001",
      "name": null,
      "kind": {
        "name": "White button",
        "latinName": "Horanthus candidus",
        "cross": null,
        "variety": null
      },
      "plantedAt": "2027-03-19T09:00:00+00:00",
      "stage": "seeding",
      "diedAt": null,
      "causeOfDeath": null,
      "takenOutAt": null,
      "isInGarden": true,
      "isSelfSown": false,
      "hasRotted": false,
      "found": null,
      "isGift": false
    },
    "looks": {
      "heightCm": 35,
      "leafPairs": 3.503,
      "fallenLeafPairs": 0,
      "sideShoots": 2.102,
      "flowers": {
        "buds": 5,
        "opened": 5,
        "spent": 1.725,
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
  },
  {
    "group": "kind",
    "code": "shrub-01",
    "name": "Winterwake",
    "latinName": "Hibernanthus candidus",
    "seenAt": "2027-04-06T09:00:00+00:00",
    "plant": {
      "id": "00000000-0000-4000-8000-000000000008",
      "name": null,
      "kind": {
        "name": "Winterwake",
        "latinName": "Hibernanthus candidus",
        "cross": null,
        "variety": null
      },
      "plantedAt": "2027-04-06T09:00:00+00:00",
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
    "looks": {
      "heightCm": 6.5,
      "leafPairs": 0.32,
      "fallenLeafPairs": 0.256,
      "sideShoots": 0,
      "flowers": {
        "buds": 0,
        "opened": 0,
        "spent": 0,
        "pods": 0,
        "pruned": 0
      },
      "droop": 0,
      "browning": 0,
      "isDaylight": true,
      "plant": {
        "leafForm": "flat",
        "hasGlands": false,
        "hairs": 0.2,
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
      "bush": {
        "stems": 1,
        "leafSize": 1,
        "autumn": 1,
        "isAsleep": false
      }
    }
  },
  {
    "group": "flower_colour",
    "code": "yellow",
    "name": null,
    "latinName": null,
    "seenAt": "2027-04-02T15:00:00+00:00",
    "plant": {
      "id": "00000000-0000-4000-8000-000000000007",
      "name": "Bert",
      "kind": {
        "name": "Tall amber",
        "latinName": "Horanthus electrinus",
        "cross": null,
        "variety": null
      },
      "plantedAt": "2027-03-14T09:00:00+00:00",
      "stage": "seeding",
      "diedAt": null,
      "causeOfDeath": null,
      "takenOutAt": null,
      "isInGarden": true,
      "isSelfSown": false,
      "hasRotted": false,
      "found": null,
      "isGift": false
    },
    "looks": {
      "heightCm": 131.5,
      "leafPairs": 13.149,
      "fallenLeafPairs": 0,
      "sideShoots": 7.889,
      "flowers": {
        "buds": 20,
        "opened": 20,
        "spent": 7.8,
        "pods": 0,
        "pruned": 0
      },
      "droop": 0.195,
      "browning": 0,
      "isDaylight": true,
      "plant": {
        "leafForm": "flat",
        "hasGlands": false,
        "hairs": 0.45,
        "flowerColour": "yellow",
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
  },
  {
    "group": "flower_colour",
    "code": "white",
    "name": null,
    "latinName": null,
    "seenAt": "2027-04-02T18:00:00+00:00",
    "plant": {
      "id": "00000000-0000-4000-8000-000000000001",
      "name": null,
      "kind": {
        "name": "White button",
        "latinName": "Horanthus candidus",
        "cross": null,
        "variety": null
      },
      "plantedAt": "2027-03-19T09:00:00+00:00",
      "stage": "seeding",
      "diedAt": null,
      "causeOfDeath": null,
      "takenOutAt": null,
      "isInGarden": true,
      "isSelfSown": false,
      "hasRotted": false,
      "found": null,
      "isGift": false
    },
    "looks": {
      "heightCm": 35,
      "leafPairs": 3.503,
      "fallenLeafPairs": 0,
      "sideShoots": 2.102,
      "flowers": {
        "buds": 5,
        "opened": 5,
        "spent": 1.725,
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
  },
  {
    "group": "flower_colour",
    "code": "red",
    "name": null,
    "latinName": null,
    "seenAt": "2027-04-04T16:00:00+00:00",
    "plant": {
      "id": "00000000-0000-4000-8000-000000000009",
      "name": null,
      "kind": {
        "name": "First annual",
        "latinName": "Horanthus primus",
        "cross": null,
        "variety": null
      },
      "plantedAt": "2027-03-19T09:00:00+00:00",
      "stage": "seeding",
      "diedAt": null,
      "causeOfDeath": null,
      "takenOutAt": null,
      "isInGarden": true,
      "isSelfSown": false,
      "hasRotted": false,
      "found": null,
      "isGift": false
    },
    "looks": {
      "heightCm": 67.5,
      "leafPairs": 6.747,
      "fallenLeafPairs": 0,
      "sideShoots": 4.048,
      "flowers": {
        "buds": 10,
        "opened": 10,
        "spent": 3.3,
        "pods": 0,
        "pruned": 0
      },
      "droop": 0,
      "browning": 0,
      "isDaylight": true,
      "plant": {
        "leafForm": "cupped",
        "hasGlands": false,
        "hairs": 0.76,
        "flowerColour": "red",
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
      "branch": {
        "size": 1,
        "part": {
          "leafForm": "flat",
          "hasGlands": false,
          "hairs": 0.76,
          "flowerColour": "red",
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
        }
      },
      "bush": null
    }
  },
  {
    "group": "petal_form",
    "code": "single",
    "name": null,
    "latinName": null,
    "seenAt": "2027-04-02T15:00:00+00:00",
    "plant": {
      "id": "00000000-0000-4000-8000-000000000007",
      "name": "Bert",
      "kind": {
        "name": "Tall amber",
        "latinName": "Horanthus electrinus",
        "cross": null,
        "variety": null
      },
      "plantedAt": "2027-03-14T09:00:00+00:00",
      "stage": "seeding",
      "diedAt": null,
      "causeOfDeath": null,
      "takenOutAt": null,
      "isInGarden": true,
      "isSelfSown": false,
      "hasRotted": false,
      "found": null,
      "isGift": false
    },
    "looks": {
      "heightCm": 131.5,
      "leafPairs": 13.149,
      "fallenLeafPairs": 0,
      "sideShoots": 7.889,
      "flowers": {
        "buds": 20,
        "opened": 20,
        "spent": 7.8,
        "pods": 0,
        "pruned": 0
      },
      "droop": 0.195,
      "browning": 0,
      "isDaylight": true,
      "plant": {
        "leafForm": "flat",
        "hasGlands": false,
        "hairs": 0.45,
        "flowerColour": "yellow",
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
  },
  {
    "group": "leaf_form",
    "code": "flat",
    "name": null,
    "latinName": null,
    "seenAt": "2027-03-19T14:00:00+00:00",
    "plant": {
      "id": "00000000-0000-4000-8000-000000000007",
      "name": "Bert",
      "kind": {
        "name": "Tall amber",
        "latinName": "Horanthus electrinus",
        "cross": null,
        "variety": null
      },
      "plantedAt": "2027-03-14T09:00:00+00:00",
      "stage": "seeding",
      "diedAt": null,
      "causeOfDeath": null,
      "takenOutAt": null,
      "isInGarden": true,
      "isSelfSown": false,
      "hasRotted": false,
      "found": null,
      "isGift": false
    },
    "looks": {
      "heightCm": 131.5,
      "leafPairs": 13.149,
      "fallenLeafPairs": 0,
      "sideShoots": 7.889,
      "flowers": {
        "buds": 20,
        "opened": 20,
        "spent": 7.8,
        "pods": 0,
        "pruned": 0
      },
      "droop": 0.195,
      "browning": 0,
      "isDaylight": true,
      "plant": {
        "leafForm": "flat",
        "hasGlands": false,
        "hairs": 0.45,
        "flowerColour": "yellow",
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
  },
  {
    "group": "leaf_form",
    "code": "cupped",
    "name": null,
    "latinName": null,
    "seenAt": "2027-03-23T17:00:00+00:00",
    "plant": {
      "id": "00000000-0000-4000-8000-000000000009",
      "name": null,
      "kind": {
        "name": "First annual",
        "latinName": "Horanthus primus",
        "cross": null,
        "variety": null
      },
      "plantedAt": "2027-03-19T09:00:00+00:00",
      "stage": "seeding",
      "diedAt": null,
      "causeOfDeath": null,
      "takenOutAt": null,
      "isInGarden": true,
      "isSelfSown": false,
      "hasRotted": false,
      "found": null,
      "isGift": false
    },
    "looks": {
      "heightCm": 67.5,
      "leafPairs": 6.747,
      "fallenLeafPairs": 0,
      "sideShoots": 4.048,
      "flowers": {
        "buds": 10,
        "opened": 10,
        "spent": 3.3,
        "pods": 0,
        "pruned": 0
      },
      "droop": 0,
      "browning": 0,
      "isDaylight": true,
      "plant": {
        "leafForm": "cupped",
        "hasGlands": false,
        "hairs": 0.76,
        "flowerColour": "red",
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
      "branch": {
        "size": 1,
        "part": {
          "leafForm": "flat",
          "hasGlands": false,
          "hairs": 0.76,
          "flowerColour": "red",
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
        }
      },
      "bush": null
    }
  }
] satisfies Specimen[];
