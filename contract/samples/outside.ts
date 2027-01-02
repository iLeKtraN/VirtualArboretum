// Real answers of the API, written by the back end's tests. Don't edit this file: see contract/README.md.
import type { Family, Identified, Journal, Pod } from '../../web/src/page/api';

/** A pod whose pollen an insect brought from a wild plant, before its cross is identified. */
export const podBefore = {
  "id": "00000000-0000-4000-8000-000000000001",
  "flowering": 1,
  "isRipe": true,
  "isOnBranch": false,
  "flower": {
    "isOnBranch": false,
    "number": 3
  },
  "pollen": null,
  "isOwnPollen": false,
  "isPollenFromBranch": false,
  "way": "by_insects",
  "pollinatedAt": "2027-04-04T20:20:00+00:00",
  "kept": [
    1,
    2,
    3
  ],
  "given": [],
  "seedsAre": "Evening Lantern",
  "outside": {
    "kind": null,
    "region": null,
    "cross": null,
    "isFromPark": false,
    "name": null
  }
} satisfies Pod;

/** The same pod afterwards. */
export const podAfter = {
  "id": "00000000-0000-4000-8000-000000000001",
  "flowering": 1,
  "isRipe": true,
  "isOnBranch": false,
  "flower": {
    "isOnBranch": false,
    "number": 3
  },
  "pollen": null,
  "isOwnPollen": false,
  "isPollenFromBranch": false,
  "way": "by_insects",
  "pollinatedAt": "2027-04-04T20:20:00+00:00",
  "kept": [
    1,
    2,
    3
  ],
  "given": [],
  "seedsAre": "Evening Lantern",
  "outside": {
    "kind": {
      "code": "annual-03",
      "name": "Tall amber"
    },
    "region": "Seattle",
    "cross": null,
    "isFromPark": false,
    "name": "Tall amber"
  }
} satisfies Pod;

/** Identifying it is refused, because the gardener has never met that kind. */
export const refused = {
  "newCross": null,
  "isKindUnknown": true,
  "plant": {
    "id": "00000000-0000-4000-8000-000000000002",
    "name": null,
    "kind": {
      "name": "Evening Lantern",
      "latinName": null,
      "cross": {
        "id": "00000000-0000-4000-8000-000000000003",
        "name": "Evening Lantern",
        "parents": [
          "White button",
          null
        ],
        "isIdentified": false,
        "isGiven": false,
        "namedBy": null
      },
      "variety": null
    },
    "plantedAt": "2027-04-07T21:00:00+00:00",
    "seenAt": "2027-04-22T20:20:00+00:00",
    "stage": "flowering",
    "condition": "healthy",
    "troubles": [],
    "water": {
      "level": 0.996164,
      "needBelow": 0.35,
      "isNeededNow": false,
      "neededAt": "2027-04-25T04:00:00+00:00"
    },
    "food": {
      "level": 0.51406,
      "needBelow": 0.2,
      "isNeededNow": false,
      "neededAt": null
    },
    "canPrune": {
      "spentFlowers": true,
      "damagedGrowth": false,
      "branch": false
    },
    "discoveries": [],
    "spot": "greenhouse",
    "number": 3,
    "frostAt": null,
    "weather": null,
    "winter": null,
    "rest": null,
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
      "isDaylight": false,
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
    "dna": {
      "language": 1,
      "genes": {
        "API": 0.5,
        "BKC": 27,
        "BLR": 0.4,
        "BRA": 40,
        "BRP": 0.6,
        "CARN": null,
        "FLC": "white",
        "FLD": "single",
        "FLN": 0.7,
        "FLZ": 5,
        "FRM": null,
        "FRS": null,
        "FRSD": null,
        "GLD": "plain",
        "GRV": 0.25,
        "IRI": null,
        "IRII": null,
        "LCH": 99,
        "LCT": 99,
        "LEN": 20,
        "LFC": "flat",
        "LFL": 6,
        "LFN": 1,
        "LFP": 60,
        "LFT": 0,
        "LFW": 0.45,
        "LOB": 0,
        "LUM": null,
        "LUMH": null,
        "LUMI": null,
        "LUMP": null,
        "LVS": 1,
        "MIM": null,
        "MIMF": null,
        "MNB": null,
        "MOOD": null,
        "MOODH": null,
        "NFR": null,
        "NFRI": null,
        "ORB": "none",
        "ORF": "none",
        "ORN": "none",
        "ORT": "flower",
        "ORU": "none",
        "PHY": "opposite",
        "POD": null,
        "PTN": 5,
        "SUN": null,
        "SWL": 0,
        "SWP": 0,
        "TCH": null,
        "TCHS": null,
        "THK": 0.02,
        "THN": null,
        "THNL": null,
        "TRI": 0.21,
        "WOD": 0,
        "XSP": null,
        "XSPH": null
      },
      "state": {
        "heightCm": 32.2,
        "nodes": 3.5,
        "stems": 1,
        "branchesFrom": 2,
        "floweringStems": 1,
        "leafSize": 1,
        "leavesFallen": 0,
        "droop": 0
      },
      "branch": null
    },
    "openFlowers": {
      "plant": true,
      "branch": false,
      "forPollen": [
        {
          "isOnBranch": false,
          "number": 0
        }
      ]
    },
    "flowering": 1,
    "pods": [],
    "rejectsOwnPollen": false,
    "isSelfSown": false,
    "canShowTo": null,
    "diedAt": null,
    "causeOfDeath": null
  }
} satisfies Identified;

/** Once they have, it is identified. */
export const identified = {
  "newCross": {
    "id": "00000000-0000-4000-8000-000000000003",
    "name": "Evening Lantern"
  },
  "isKindUnknown": false,
  "plant": {
    "id": "00000000-0000-4000-8000-000000000002",
    "name": null,
    "kind": {
      "name": "Evening Lantern",
      "latinName": null,
      "cross": {
        "id": "00000000-0000-4000-8000-000000000003",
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
    "plantedAt": "2027-04-07T21:00:00+00:00",
    "seenAt": "2027-04-22T20:20:00+00:00",
    "stage": "flowering",
    "condition": "healthy",
    "troubles": [],
    "water": {
      "level": 0.996164,
      "needBelow": 0.35,
      "isNeededNow": false,
      "neededAt": "2027-04-25T04:00:00+00:00"
    },
    "food": {
      "level": 0.51406,
      "needBelow": 0.2,
      "isNeededNow": false,
      "neededAt": null
    },
    "canPrune": {
      "spentFlowers": true,
      "damagedGrowth": false,
      "branch": false
    },
    "discoveries": [],
    "spot": "greenhouse",
    "number": 3,
    "frostAt": null,
    "weather": null,
    "winter": null,
    "rest": null,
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
      "isDaylight": false,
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
    "dna": {
      "language": 1,
      "genes": {
        "API": 0.5,
        "BKC": 27,
        "BLR": 0.4,
        "BRA": 40,
        "BRP": 0.6,
        "CARN": null,
        "FLC": "white",
        "FLD": "single",
        "FLN": 0.7,
        "FLZ": 5,
        "FRM": null,
        "FRS": null,
        "FRSD": null,
        "GLD": "plain",
        "GRV": 0.25,
        "IRI": null,
        "IRII": null,
        "LCH": 99,
        "LCT": 99,
        "LEN": 20,
        "LFC": "flat",
        "LFL": 6,
        "LFN": 1,
        "LFP": 60,
        "LFT": 0,
        "LFW": 0.45,
        "LOB": 0,
        "LUM": null,
        "LUMH": null,
        "LUMI": null,
        "LUMP": null,
        "LVS": 1,
        "MIM": null,
        "MIMF": null,
        "MNB": null,
        "MOOD": null,
        "MOODH": null,
        "NFR": null,
        "NFRI": null,
        "ORB": "none",
        "ORF": "none",
        "ORN": "none",
        "ORT": "flower",
        "ORU": "none",
        "PHY": "opposite",
        "POD": null,
        "PTN": 5,
        "SUN": null,
        "SWL": 0,
        "SWP": 0,
        "TCH": null,
        "TCHS": null,
        "THK": 0.02,
        "THN": null,
        "THNL": null,
        "TRI": 0.21,
        "WOD": 0,
        "XSP": null,
        "XSPH": null
      },
      "state": {
        "heightCm": 32.2,
        "nodes": 3.5,
        "stems": 1,
        "branchesFrom": 2,
        "floweringStems": 1,
        "leafSize": 1,
        "leavesFallen": 0,
        "droop": 0
      },
      "branch": null
    },
    "openFlowers": {
      "plant": true,
      "branch": false,
      "forPollen": [
        {
          "isOnBranch": false,
          "number": 0
        }
      ]
    },
    "flowering": 1,
    "pods": [],
    "rejectsOwnPollen": false,
    "isSelfSown": false,
    "canShowTo": null,
    "diedAt": null,
    "causeOfDeath": null
  }
} satisfies Identified;

/** The journal of the plant from such a seed. */
export const journal = {
  "plant": {
    "id": "00000000-0000-4000-8000-000000000002",
    "name": null,
    "kind": {
      "name": "Evening Lantern",
      "latinName": null,
      "cross": {
        "id": "00000000-0000-4000-8000-000000000003",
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
    "plantedAt": "2027-04-07T21:00:00+00:00",
    "stage": "flowering",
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
    "pod": "00000000-0000-4000-8000-000000000001",
    "kind": {
      "name": "Evening Lantern",
      "latinName": null,
      "cross": {
        "id": "00000000-0000-4000-8000-000000000003",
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
      "id": "00000000-0000-4000-8000-000000000004",
      "name": "Old White"
    },
    "pollenParent": null,
    "pollinatedAt": "2027-04-04T20:20:00+00:00",
    "outside": {
      "kind": {
        "code": "annual-03",
        "name": "Tall amber"
      },
      "region": "Seattle",
      "cross": null,
      "isFromPark": false,
      "name": "Tall amber"
    }
  },
  "gift": null,
  "canShowTo": null,
  "history": [
    {
      "at": "2027-04-22T20:20:00+00:00",
      "kind": "care",
      "care": "water",
      "detail": {}
    },
    {
      "at": "2027-04-22T13:00:00+00:00",
      "kind": "stage_changed",
      "care": null,
      "detail": {
        "from": "vegetative",
        "to": "flowering"
      }
    },
    {
      "at": "2027-04-21T20:20:00+00:00",
      "kind": "care",
      "care": "water",
      "detail": {}
    },
    {
      "at": "2027-04-21T11:00:00+00:00",
      "kind": "milestone",
      "care": null,
      "detail": {
        "code": "buds_forming"
      }
    },
    {
      "at": "2027-04-20T20:20:00+00:00",
      "kind": "care",
      "care": "water",
      "detail": {}
    },
    {
      "at": "2027-04-19T20:20:00+00:00",
      "kind": "care",
      "care": "water",
      "detail": {}
    },
    {
      "at": "2027-04-19T12:00:00+00:00",
      "kind": "milestone",
      "care": null,
      "detail": {
        "code": "full_leaf"
      }
    },
    {
      "at": "2027-04-18T20:20:00+00:00",
      "kind": "care",
      "care": "water",
      "detail": {}
    },
    {
      "at": "2027-04-17T20:20:00+00:00",
      "kind": "care",
      "care": "water",
      "detail": {}
    },
    {
      "at": "2027-04-17T06:00:00+00:00",
      "kind": "milestone",
      "care": null,
      "detail": {
        "code": "half_height"
      }
    },
    {
      "at": "2027-04-16T20:20:00+00:00",
      "kind": "care",
      "care": "feed",
      "detail": {}
    },
    {
      "at": "2027-04-16T20:20:00+00:00",
      "kind": "care",
      "care": "water",
      "detail": {}
    },
    {
      "at": "2027-04-15T20:20:00+00:00",
      "kind": "care",
      "care": "water",
      "detail": {}
    },
    {
      "at": "2027-04-14T20:20:00+00:00",
      "kind": "care",
      "care": "water",
      "detail": {}
    },
    {
      "at": "2027-04-14T12:00:00+00:00",
      "kind": "milestone",
      "care": null,
      "detail": {
        "code": "side_shoots"
      }
    },
    {
      "at": "2027-04-13T20:20:00+00:00",
      "kind": "care",
      "care": "water",
      "detail": {}
    },
    {
      "at": "2027-04-12T20:20:00+00:00",
      "kind": "care",
      "care": "water",
      "detail": {}
    },
    {
      "at": "2027-04-12T06:00:00+00:00",
      "kind": "milestone",
      "care": null,
      "detail": {
        "code": "second_leaf_pair"
      }
    },
    {
      "at": "2027-04-11T20:20:00+00:00",
      "kind": "care",
      "care": "water",
      "detail": {}
    },
    {
      "at": "2027-04-10T20:20:00+00:00",
      "kind": "care",
      "care": "water",
      "detail": {}
    },
    {
      "at": "2027-04-10T08:00:00+00:00",
      "kind": "stage_changed",
      "care": null,
      "detail": {
        "from": "seedling",
        "to": "vegetative"
      }
    },
    {
      "at": "2027-04-09T20:20:00+00:00",
      "kind": "care",
      "care": "water",
      "detail": {}
    },
    {
      "at": "2027-04-09T09:00:00+00:00",
      "kind": "milestone",
      "care": null,
      "detail": {
        "code": "true_leaves"
      }
    },
    {
      "at": "2027-04-08T20:20:00+00:00",
      "kind": "care",
      "care": "water",
      "detail": {}
    },
    {
      "at": "2027-04-08T11:00:00+00:00",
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
    "days_lived",
    "flower_colour"
  ]
} satisfies Journal;

/** The journal of the plant that bore the pod. */
export const bearer = {
  "plant": {
    "id": "00000000-0000-4000-8000-000000000004",
    "name": "Old White",
    "kind": {
      "name": "White button",
      "latinName": "Horanthus candidus",
      "cross": null,
      "variety": null
    },
    "plantedAt": "2027-03-17T21:00:00+00:00",
    "stage": "senescent",
    "diedAt": "2027-04-11T13:00:00+00:00",
    "causeOfDeath": "old_age",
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
      "at": "2027-04-11T13:00:00+00:00",
      "kind": "died",
      "care": null,
      "detail": {
        "cause": "old_age"
      }
    },
    {
      "at": "2027-04-10T20:20:00+00:00",
      "kind": "care",
      "care": "water",
      "detail": {}
    },
    {
      "at": "2027-04-10T07:00:00+00:00",
      "kind": "stage_changed",
      "care": null,
      "detail": {
        "from": "seeding",
        "to": "senescent"
      }
    },
    {
      "at": "2027-04-09T20:20:00+00:00",
      "kind": "care",
      "care": "water",
      "detail": {}
    },
    {
      "at": "2027-04-08T20:20:00+00:00",
      "kind": "care",
      "care": "water",
      "detail": {}
    },
    {
      "at": "2027-04-07T20:20:00+00:00",
      "kind": "care",
      "care": "water",
      "detail": {}
    },
    {
      "at": "2027-04-07T13:00:00+00:00",
      "kind": "stage_changed",
      "care": null,
      "detail": {
        "from": "flowering",
        "to": "seeding"
      }
    },
    {
      "at": "2027-04-06T20:20:00+00:00",
      "kind": "care",
      "care": "water",
      "detail": {}
    },
    {
      "at": "2027-04-05T20:20:00+00:00",
      "kind": "care",
      "care": "water",
      "detail": {}
    },
    {
      "at": "2027-04-04T20:20:00+00:00",
      "kind": "pollinated",
      "care": null,
      "detail": {
        "way": "by_insects",
        "result": "pod",
        "side": "outside",
        "other": "Tall amber"
      }
    },
    {
      "at": "2027-04-04T20:20:00+00:00",
      "kind": "care",
      "care": "water",
      "detail": {}
    },
    {
      "at": "2027-04-03T20:20:00+00:00",
      "kind": "care",
      "care": "feed",
      "detail": {}
    },
    {
      "at": "2027-04-03T20:20:00+00:00",
      "kind": "care",
      "care": "water",
      "detail": {}
    },
    {
      "at": "2027-04-03T11:00:00+00:00",
      "kind": "milestone",
      "care": null,
      "detail": {
        "code": "full_bloom"
      }
    },
    {
      "at": "2027-04-02T20:20:00+00:00",
      "kind": "care",
      "care": "water",
      "detail": {}
    },
    {
      "at": "2027-04-01T20:20:00+00:00",
      "kind": "care",
      "care": "water",
      "detail": {}
    },
    {
      "at": "2027-04-01T13:00:00+00:00",
      "kind": "stage_changed",
      "care": null,
      "detail": {
        "from": "vegetative",
        "to": "flowering"
      }
    },
    {
      "at": "2027-03-31T20:20:00+00:00",
      "kind": "care",
      "care": "water",
      "detail": {}
    },
    {
      "at": "2027-03-31T11:00:00+00:00",
      "kind": "milestone",
      "care": null,
      "detail": {
        "code": "buds_forming"
      }
    },
    {
      "at": "2027-03-30T20:20:00+00:00",
      "kind": "care",
      "care": "water",
      "detail": {}
    },
    {
      "at": "2027-03-29T20:20:00+00:00",
      "kind": "care",
      "care": "water",
      "detail": {}
    },
    {
      "at": "2027-03-29T12:00:00+00:00",
      "kind": "milestone",
      "care": null,
      "detail": {
        "code": "full_leaf"
      }
    },
    {
      "at": "2027-03-28T20:20:00+00:00",
      "kind": "care",
      "care": "water",
      "detail": {}
    },
    {
      "at": "2027-03-27T20:20:00+00:00",
      "kind": "care",
      "care": "water",
      "detail": {}
    },
    {
      "at": "2027-03-27T06:00:00+00:00",
      "kind": "milestone",
      "care": null,
      "detail": {
        "code": "half_height"
      }
    },
    {
      "at": "2027-03-26T20:20:00+00:00",
      "kind": "care",
      "care": "feed",
      "detail": {}
    },
    {
      "at": "2027-03-26T20:20:00+00:00",
      "kind": "care",
      "care": "water",
      "detail": {}
    },
    {
      "at": "2027-03-25T20:20:00+00:00",
      "kind": "care",
      "care": "water",
      "detail": {}
    },
    {
      "at": "2027-03-24T20:20:00+00:00",
      "kind": "care",
      "care": "water",
      "detail": {}
    },
    {
      "at": "2027-03-24T12:00:00+00:00",
      "kind": "milestone",
      "care": null,
      "detail": {
        "code": "side_shoots"
      }
    },
    {
      "at": "2027-03-23T20:20:00+00:00",
      "kind": "care",
      "care": "water",
      "detail": {}
    },
    {
      "at": "2027-03-22T20:20:00+00:00",
      "kind": "care",
      "care": "water",
      "detail": {}
    },
    {
      "at": "2027-03-22T06:00:00+00:00",
      "kind": "milestone",
      "care": null,
      "detail": {
        "code": "second_leaf_pair"
      }
    },
    {
      "at": "2027-03-21T20:20:00+00:00",
      "kind": "care",
      "care": "water",
      "detail": {}
    },
    {
      "at": "2027-03-20T20:20:00+00:00",
      "kind": "care",
      "care": "water",
      "detail": {}
    },
    {
      "at": "2027-03-20T08:00:00+00:00",
      "kind": "stage_changed",
      "care": null,
      "detail": {
        "from": "seedling",
        "to": "vegetative"
      }
    },
    {
      "at": "2027-03-19T20:20:00+00:00",
      "kind": "care",
      "care": "water",
      "detail": {}
    },
    {
      "at": "2027-03-19T09:00:00+00:00",
      "kind": "milestone",
      "care": null,
      "detail": {
        "code": "true_leaves"
      }
    },
    {
      "at": "2027-03-18T20:20:00+00:00",
      "kind": "care",
      "care": "water",
      "detail": {}
    },
    {
      "at": "2027-03-18T11:00:00+00:00",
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

/** The family of the plant from such a seed. */
export const family = {
  "plants": [
    {
      "plant": {
        "id": "00000000-0000-4000-8000-000000000004",
        "name": "Old White",
        "kind": {
          "name": "White button",
          "latinName": "Horanthus candidus",
          "cross": null,
          "variety": null
        },
        "plantedAt": "2027-03-17T21:00:00+00:00",
        "stage": "senescent",
        "diedAt": "2027-04-11T13:00:00+00:00",
        "causeOfDeath": "old_age",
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
        "id": "00000000-0000-4000-8000-000000000002",
        "name": null,
        "kind": {
          "name": "Evening Lantern",
          "latinName": null,
          "cross": {
            "id": "00000000-0000-4000-8000-000000000003",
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
        "plantedAt": "2027-04-07T21:00:00+00:00",
        "stage": "flowering",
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
          "id": "00000000-0000-4000-8000-000000000004",
          "name": "Old White"
        },
        "pollen": null,
        "isPollenUnknown": false,
        "outside": {
          "kind": {
            "code": "annual-03",
            "name": "Tall amber"
          },
          "region": "Seattle",
          "cross": null,
          "isFromPark": false,
          "name": "Tall amber"
        }
      },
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
      },
      "traits": [],
      "gift": null
    }
  ],
  "line": null
} satisfies Family;
