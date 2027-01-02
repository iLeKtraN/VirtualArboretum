// Real answers of the API, written by the back end's tests. Don't edit this file: see contract/README.md.
import type { ParkIdentified, ParkJournalEntry, ParkPlant } from '../../web/src/page/api';

/** A cross in a living park that the gardener was the first to identify, with only that plant. */
export const identified = {
  "newCross": {
    "id": "00000000-0000-4000-8000-000000000001",
    "name": "Quiet Harbour 9"
  },
  "isKindUnknown": false,
  "park": {
    "region": "8328f0fffffffff",
    "name": "Portland",
    "isOwn": true,
    "isDaylight": false,
    "findsLeft": 3,
    "beds": [
      {
        "number": 1,
        "hasStream": true,
        "state": "moist",
        "soil": [
          {
            "number": 1,
            "moisture": 0.6,
            "leafCover": 0.9
          },
          {
            "number": 2,
            "moisture": 0.8,
            "leafCover": 0.6
          },
          {
            "number": 3,
            "moisture": 0.7,
            "leafCover": 0.7
          },
          {
            "number": 4,
            "moisture": 0.4,
            "leafCover": 0.6
          },
          {
            "number": 5,
            "moisture": 0.8,
            "leafCover": 1
          },
          {
            "number": 6,
            "moisture": 0.7,
            "leafCover": 0.9
          },
          {
            "number": 7,
            "moisture": 0.8,
            "leafCover": 0.4
          },
          {
            "number": 8,
            "moisture": 0.6,
            "leafCover": 0.4
          }
        ]
      },
      {
        "number": 2,
        "hasStream": true,
        "state": "moist",
        "soil": [
          {
            "number": 1,
            "moisture": 0.8,
            "leafCover": 1
          },
          {
            "number": 2,
            "moisture": 0.9,
            "leafCover": 1
          },
          {
            "number": 3,
            "moisture": 0.5,
            "leafCover": 0.9
          },
          {
            "number": 4,
            "moisture": 0.7,
            "leafCover": 0.7
          },
          {
            "number": 5,
            "moisture": 0.6,
            "leafCover": 1
          },
          {
            "number": 6,
            "moisture": 0.8,
            "leafCover": 1
          },
          {
            "number": 7,
            "moisture": 0.8,
            "leafCover": 1
          },
          {
            "number": 8,
            "moisture": 0.5,
            "leafCover": 0.9
          }
        ]
      },
      {
        "number": 3,
        "hasStream": false,
        "state": "drying",
        "soil": [
          {
            "number": 1,
            "moisture": 0.5,
            "leafCover": 0.9
          },
          {
            "number": 2,
            "moisture": 0.8,
            "leafCover": 0.6
          },
          {
            "number": 3,
            "moisture": 0.7,
            "leafCover": 0.6
          },
          {
            "number": 4,
            "moisture": 0.4,
            "leafCover": 0.6
          },
          {
            "number": 5,
            "moisture": 0.8,
            "leafCover": 1
          },
          {
            "number": 6,
            "moisture": 0.5,
            "leafCover": 0.9
          },
          {
            "number": 7,
            "moisture": 0.7,
            "leafCover": 0.3
          },
          {
            "number": 8,
            "moisture": 0.6,
            "leafCover": 0.4
          }
        ]
      },
      {
        "number": 4,
        "hasStream": false,
        "state": "moist",
        "soil": [
          {
            "number": 1,
            "moisture": 0.8,
            "leafCover": 1
          },
          {
            "number": 2,
            "moisture": 0.9,
            "leafCover": 1
          },
          {
            "number": 3,
            "moisture": 0.6,
            "leafCover": 0.9
          },
          {
            "number": 4,
            "moisture": 0.7,
            "leafCover": 0.7
          },
          {
            "number": 5,
            "moisture": 0.5,
            "leafCover": 1
          },
          {
            "number": 6,
            "moisture": 0.8,
            "leafCover": 1
          },
          {
            "number": 7,
            "moisture": 0.8,
            "leafCover": 1
          },
          {
            "number": 8,
            "moisture": 0.5,
            "leafCover": 0.9
          }
        ]
      }
    ],
    "plants": [
      {
        "id": "00000000-0000-4000-8000-000000000002",
        "kind": {
          "name": "Quiet Harbour 9",
          "latinName": null
        },
        "bed": 1,
        "number": 1,
        "isAlive": true,
        "looks": {
          "heightCm": 24,
          "leafPairs": 3,
          "fallenLeafPairs": 0,
          "sideShoots": 1.8,
          "flowers": {
            "buds": 4,
            "opened": 4,
            "spent": 2.94,
            "pods": 0,
            "pruned": 0
          },
          "droop": 0.387,
          "browning": 0.279,
          "isDaylight": false,
          "plant": {
            "leafForm": "flat",
            "hasGlands": false,
            "hairs": 0.875,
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
            "FLC": "red",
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
            "TRI": 0.875,
            "WOD": 0,
            "XSP": null,
            "XSPH": null
          },
          "state": {
            "heightCm": 24,
            "nodes": 3,
            "stems": 1,
            "branchesFrom": 2,
            "floweringStems": 1,
            "leafSize": 1,
            "leavesFallen": 0,
            "droop": 0.387
          },
          "branch": null
        },
        "pods": [
          {
            "id": "00000000-0000-4000-8000-000000000003",
            "flowering": 1,
            "isOnBranch": false,
            "flower": {
              "isOnBranch": false,
              "number": 3
            },
            "isRipe": false,
            "seedsToTake": 0
          }
        ],
        "cross": {
          "id": "00000000-0000-4000-8000-000000000001",
          "isIdentified": true,
          "seedParent": "Goldenbough",
          "pollenParent": "Winterwake",
          "isProposed": true,
          "isOwnFind": true,
          "foundBy": null,
          "canName": true
        },
        "canIdentify": false
      }
    ],
    "isInZone": true,
    "canWater": true,
    "hereUntil": null,
    "showsName": null,
    "regionsInZone": 7
  }
} satisfies ParkIdentified;

/** The same plant once its finder has named it, as the finder sees it. */
export const named = {
  "id": "00000000-0000-4000-8000-000000000002",
  "kind": {
    "name": "Evening visitor",
    "latinName": null
  },
  "bed": 1,
  "number": 1,
  "isAlive": true,
  "looks": {
    "heightCm": 24,
    "leafPairs": 3,
    "fallenLeafPairs": 0,
    "sideShoots": 1.8,
    "flowers": {
      "buds": 4,
      "opened": 4,
      "spent": 2.94,
      "pods": 0,
      "pruned": 0
    },
    "droop": 0.387,
    "browning": 0.279,
    "isDaylight": false,
    "plant": {
      "leafForm": "flat",
      "hasGlands": false,
      "hairs": 0.875,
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
      "FLC": "red",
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
      "TRI": 0.875,
      "WOD": 0,
      "XSP": null,
      "XSPH": null
    },
    "state": {
      "heightCm": 24,
      "nodes": 3,
      "stems": 1,
      "branchesFrom": 2,
      "floweringStems": 1,
      "leafSize": 1,
      "leavesFallen": 0,
      "droop": 0.387
    },
    "branch": null
  },
  "pods": [
    {
      "id": "00000000-0000-4000-8000-000000000003",
      "flowering": 1,
      "isOnBranch": false,
      "flower": {
        "isOnBranch": false,
        "number": 3
      },
      "isRipe": false,
      "seedsToTake": 0
    }
  ],
  "cross": {
    "id": "00000000-0000-4000-8000-000000000001",
    "isIdentified": true,
    "seedParent": "Goldenbough",
    "pollenParent": "Winterwake",
    "isProposed": true,
    "isOwnFind": true,
    "foundBy": "Ada",
    "canName": true
  },
  "canIdentify": false
} satisfies ParkPlant;

/** The same, as somebody from another zone sees it. */
export const elsewhere = {
  "id": "00000000-0000-4000-8000-000000000002",
  "kind": {
    "name": "Evening visitor",
    "latinName": null
  },
  "bed": 1,
  "number": 1,
  "isAlive": true,
  "looks": {
    "heightCm": 24,
    "leafPairs": 3,
    "fallenLeafPairs": 0,
    "sideShoots": 1.8,
    "flowers": {
      "buds": 4,
      "opened": 4,
      "spent": 2.94,
      "pods": 0,
      "pruned": 0
    },
    "droop": 0.387,
    "browning": 0.279,
    "isDaylight": true,
    "plant": {
      "leafForm": "flat",
      "hasGlands": false,
      "hairs": 0.875,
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
      "FLC": "red",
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
      "TRI": 0.875,
      "WOD": 0,
      "XSP": null,
      "XSPH": null
    },
    "state": {
      "heightCm": 24,
      "nodes": 3,
      "stems": 1,
      "branchesFrom": 2,
      "floweringStems": 1,
      "leafSize": 1,
      "leavesFallen": 0,
      "droop": 0.387
    },
    "branch": null
  },
  "pods": [
    {
      "id": "00000000-0000-4000-8000-000000000003",
      "flowering": 1,
      "isOnBranch": false,
      "flower": {
        "isOnBranch": false,
        "number": 3
      },
      "isRipe": false,
      "seedsToTake": 0
    }
  ],
  "cross": {
    "id": "00000000-0000-4000-8000-000000000001",
    "isIdentified": true,
    "seedParent": "Goldenbough",
    "pollenParent": "Winterwake",
    "isProposed": true,
    "isOwnFind": false,
    "foundBy": null,
    "canName": false
  },
  "canIdentify": false
} satisfies ParkPlant;

/** The line about it in the park's journal, for somebody from its zone. */
export const journal = {
  "what": "identified",
  "at": "2027-05-03T08:20:00+00:00",
  "kind": {
    "name": "Evening visitor",
    "latinName": null
  },
  "isCross": true,
  "trait": null,
  "traitName": null,
  "endedAt": null,
  "week": null,
  "names": [
    "Ada"
  ],
  "others": 0
} satisfies ParkJournalEntry;
