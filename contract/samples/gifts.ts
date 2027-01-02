// Real answers of the API, written by the back end's tests. Don't edit this file: see contract/README.md.
import type { Family, Gifts, Journal, SeedTaker, Taking, VisitedPlant } from '../../web/src/page/api';

/** Two seeds that a friend bred, in the drawer. */
export const gifts = [
  {
    "gift": {
      "id": "00000000-0000-4000-8000-000000000001",
      "kind": {
        "name": "Harbour Light",
        "latinName": null,
        "cross": {
          "id": "00000000-0000-4000-8000-000000000002",
          "name": "Harbour Light",
          "parents": [
            "White button",
            "Tall amber"
          ],
          "isIdentified": true,
          "isGiven": true,
          "namedBy": "Ada"
        },
        "variety": null
      },
      "generation": 1,
      "from": "Ada",
      "givenAt": "2027-04-07T20:20:00+00:00",
      "source": "bred",
      "by": "Ada",
      "pollinatedAt": "2027-04-04T20:20:00+00:00",
      "seedParent": {
        "id": "00000000-0000-4000-8000-000000000003",
        "name": "Old White",
        "kind": "White button",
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
        "isWild": false,
        "isFromPark": false
      },
      "pollenParent": {
        "id": "00000000-0000-4000-8000-000000000004",
        "name": null,
        "kind": "Tall amber",
        "looks": {
          "heightCm": 125.1,
          "leafPairs": 12.511,
          "fallenLeafPairs": 0,
          "sideShoots": 7.507,
          "flowers": {
            "buds": 19,
            "opened": 19,
            "spent": 7.125,
            "pods": 0,
            "pruned": 0
          },
          "droop": 0,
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
        "isWild": false,
        "isFromPark": false
      },
      "isPollenUnknown": false,
      "found": null,
      "livingPark": null
    },
    "inDrawer": 2
  }
] satisfies Gifts[];

/** Who can be given seeds. */
export const people = [
  {
    "id": "00000000-0000-4000-8000-000000000005",
    "name": "Guest"
  }
] satisfies SeedTaker[];

/** Whether others can give one seeds. */
export const taking = {
  "isOn": false
} satisfies Taking;

/** The journal of a plant from a gift, just after it was sown. */
export const journal = {
  "plant": {
    "id": "00000000-0000-4000-8000-000000000006",
    "name": "From Ada",
    "kind": {
      "name": "White button",
      "latinName": "Horanthus candidus",
      "cross": {
        "id": "00000000-0000-4000-8000-000000000002",
        "name": "Harbour Light",
        "parents": [
          "White button",
          "Tall amber"
        ],
        "isIdentified": true,
        "isGiven": true,
        "namedBy": "Ada"
      },
      "variety": null
    },
    "plantedAt": "2027-04-07T21:00:00+00:00",
    "stage": "seed",
    "diedAt": null,
    "causeOfDeath": null,
    "takenOutAt": null,
    "isInGarden": true,
    "isSelfSown": false,
    "hasRotted": false,
    "found": null,
    "isGift": true
  },
  "origin": null,
  "gift": {
    "id": "00000000-0000-4000-8000-000000000001",
    "kind": {
      "name": "Harbour Light",
      "latinName": null,
      "cross": {
        "id": "00000000-0000-4000-8000-000000000002",
        "name": "Harbour Light",
        "parents": [
          "White button",
          "Tall amber"
        ],
        "isIdentified": true,
        "isGiven": true,
        "namedBy": "Ada"
      },
      "variety": null
    },
    "generation": 1,
    "from": "Ada",
    "givenAt": "2027-04-07T20:20:00+00:00",
    "source": "bred",
    "by": "Ada",
    "pollinatedAt": "2027-04-04T20:20:00+00:00",
    "seedParent": {
      "id": "00000000-0000-4000-8000-000000000003",
      "name": "Old White",
      "kind": "White button",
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
      "isWild": false,
      "isFromPark": false
    },
    "pollenParent": {
      "id": "00000000-0000-4000-8000-000000000004",
      "name": null,
      "kind": "Tall amber",
      "looks": {
        "heightCm": 125.1,
        "leafPairs": 12.511,
        "fallenLeafPairs": 0,
        "sideShoots": 7.507,
        "flowers": {
          "buds": 19,
          "opened": 19,
          "spent": 7.125,
          "pods": 0,
          "pruned": 0
        },
        "droop": 0,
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
      "isWild": false,
      "isFromPark": false
    },
    "isPollenUnknown": false,
    "found": null,
    "livingPark": null
  },
  "canShowTo": null,
  "history": [],
  "notes": [],
  "guesses": [],
  "questions": [
    "first_flower",
    "greatest_height",
    "days_lived",
    "flower_colour"
  ]
} satisfies Journal;

/** Its family, which ends at the label. */
export const family = {
  "plants": [
    {
      "plant": {
        "id": "00000000-0000-4000-8000-000000000006",
        "name": "From Ada",
        "kind": {
          "name": "White button",
          "latinName": "Horanthus candidus",
          "cross": {
            "id": "00000000-0000-4000-8000-000000000002",
            "name": "Harbour Light",
            "parents": [
              "White button",
              "Tall amber"
            ],
            "isIdentified": true,
            "isGiven": true,
            "namedBy": "Ada"
          },
          "variety": null
        },
        "plantedAt": "2027-04-07T21:00:00+00:00",
        "stage": "seed",
        "diedAt": null,
        "causeOfDeath": null,
        "takenOutAt": null,
        "isInGarden": true,
        "isSelfSown": false,
        "hasRotted": false,
        "found": null,
        "isGift": true
      },
      "parents": null,
      "looks": null,
      "traits": [],
      "gift": {
        "id": "00000000-0000-4000-8000-000000000001",
        "kind": {
          "name": "Harbour Light",
          "latinName": null,
          "cross": {
            "id": "00000000-0000-4000-8000-000000000002",
            "name": "Harbour Light",
            "parents": [
              "White button",
              "Tall amber"
            ],
            "isIdentified": true,
            "isGiven": true,
            "namedBy": "Ada"
          },
          "variety": null
        },
        "generation": 1,
        "from": "Ada",
        "givenAt": "2027-04-07T20:20:00+00:00",
        "source": "bred",
        "by": "Ada",
        "pollinatedAt": "2027-04-04T20:20:00+00:00",
        "seedParent": {
          "id": "00000000-0000-4000-8000-000000000003",
          "name": "Old White",
          "kind": "White button",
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
          "isWild": false,
          "isFromPark": false
        },
        "pollenParent": {
          "id": "00000000-0000-4000-8000-000000000004",
          "name": null,
          "kind": "Tall amber",
          "looks": {
            "heightCm": 125.1,
            "leafPairs": 12.511,
            "fallenLeafPairs": 0,
            "sideShoots": 7.507,
            "flowers": {
              "buds": 19,
              "opened": 19,
              "spent": 7.125,
              "pods": 0,
              "pruned": 0
            },
            "droop": 0,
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
          "isWild": false,
          "isFromPark": false
        },
        "isPollenUnknown": false,
        "found": null,
        "livingPark": null
      }
    }
  ],
  "line": null
} satisfies Family;

/** The same plant as a visitor sees it. */
export const visited = {
  "id": "00000000-0000-4000-8000-000000000006",
  "name": "From Ada",
  "kind": {
    "name": "White button",
    "latinName": "Horanthus candidus"
  },
  "crossNamedBy": "Ada",
  "varietyNamedBy": null,
  "spot": "greenhouse",
  "number": 1,
  "isAlive": true,
  "looks": {
    "heightCm": 0,
    "leafPairs": 0,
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
    "isDaylight": false,
    "plant": {
      "leafForm": "flat",
      "hasGlands": false,
      "hairs": 0.21,
      "flowerColour": null,
      "petalForm": null,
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
      "FLC": null,
      "FLD": null,
      "FLN": null,
      "FLZ": null,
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
      "PTN": null,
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
      "heightCm": 0,
      "nodes": 0,
      "stems": 1,
      "branchesFrom": null,
      "floweringStems": null,
      "leafSize": 1,
      "leavesFallen": 0,
      "droop": 0
    },
    "branch": null
  },
  "pods": []
} satisfies VisitedPlant;
