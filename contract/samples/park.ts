// Real answers of the API, written by the back end's tests. Don't edit this file: see contract/README.md.
import type { CurrentPark, Gifts, LivingPark, ParkEntry, ParkJournalEntry, WildPlant } from '../../web/src/page/api';

/** A line of each sort from the park's journal, as somebody from its zone reads it. */
export const journal = [
  {
    "what": "care",
    "at": "2027-05-03T07:00:00+00:00",
    "kind": null,
    "isCross": false,
    "trait": null,
    "traitName": null,
    "endedAt": null,
    "week": "2027-04-26",
    "names": [
      "Ada"
    ],
    "others": 0
  },
  {
    "what": "first_flower",
    "at": "2027-04-21T16:00:00+00:00",
    "kind": {
      "name": "Spring lantern",
      "latinName": "Horanthus vernalis"
    },
    "isCross": false,
    "trait": null,
    "traitName": null,
    "endedAt": null,
    "week": null,
    "names": [],
    "others": 0
  },
  {
    "what": "sown",
    "at": "2027-03-14T08:20:00+00:00",
    "kind": null,
    "isCross": false,
    "trait": null,
    "traitName": null,
    "endedAt": null,
    "week": null,
    "names": [],
    "others": 0
  }
] satisfies ParkJournalEntry[];

/** Another park of the gardener's zone, where they aren't today, with only three of its plants. */
export const there = {
  "region": "8328f1fffffffff",
  "name": "Astoria",
  "isOwn": false,
  "isDaylight": false,
  "findsLeft": null,
  "beds": [
    {
      "number": 1,
      "hasStream": true,
      "state": "drying",
      "soil": [
        {
          "number": 1,
          "moisture": 0.4,
          "leafCover": 1
        },
        {
          "number": 2,
          "moisture": 0.6,
          "leafCover": 0.7
        },
        {
          "number": 3,
          "moisture": 0.4,
          "leafCover": 1
        },
        {
          "number": 4,
          "moisture": 0,
          "leafCover": 1
        },
        {
          "number": 5,
          "moisture": 0.5,
          "leafCover": 1
        },
        {
          "number": 6,
          "moisture": 0.5,
          "leafCover": 1
        },
        {
          "number": 7,
          "moisture": 0.6,
          "leafCover": 0.6
        },
        {
          "number": 8,
          "moisture": 0.4,
          "leafCover": 0.9
        }
      ]
    },
    {
      "number": 2,
      "hasStream": true,
      "state": "drying",
      "soil": [
        {
          "number": 1,
          "moisture": 0.7,
          "leafCover": 1
        },
        {
          "number": 2,
          "moisture": 0.8,
          "leafCover": 1
        },
        {
          "number": 3,
          "moisture": 0.2,
          "leafCover": 1
        },
        {
          "number": 4,
          "moisture": 0.3,
          "leafCover": 0.7
        },
        {
          "number": 5,
          "moisture": 0.4,
          "leafCover": 1
        },
        {
          "number": 6,
          "moisture": 0.7,
          "leafCover": 1
        },
        {
          "number": 7,
          "moisture": 0.6,
          "leafCover": 1
        },
        {
          "number": 8,
          "moisture": 0.1,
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
          "moisture": 0,
          "leafCover": 1
        },
        {
          "number": 2,
          "moisture": 0.6,
          "leafCover": 1
        },
        {
          "number": 3,
          "moisture": 0.3,
          "leafCover": 0.9
        },
        {
          "number": 4,
          "moisture": 0,
          "leafCover": 1
        },
        {
          "number": 5,
          "moisture": 0.2,
          "leafCover": 1
        },
        {
          "number": 6,
          "moisture": 0,
          "leafCover": 1
        },
        {
          "number": 7,
          "moisture": 0.2,
          "leafCover": 0.6
        },
        {
          "number": 8,
          "moisture": 0.3,
          "leafCover": 0.6
        }
      ]
    },
    {
      "number": 4,
      "hasStream": false,
      "state": "drying",
      "soil": [
        {
          "number": 1,
          "moisture": 0.4,
          "leafCover": 1
        },
        {
          "number": 2,
          "moisture": 0.6,
          "leafCover": 1
        },
        {
          "number": 3,
          "moisture": 0.3,
          "leafCover": 0.7
        },
        {
          "number": 4,
          "moisture": 0.3,
          "leafCover": 1
        },
        {
          "number": 5,
          "moisture": 0,
          "leafCover": 1
        },
        {
          "number": 6,
          "moisture": 0.5,
          "leafCover": 1
        },
        {
          "number": 7,
          "moisture": 0.5,
          "leafCover": 1
        },
        {
          "number": 8,
          "moisture": 0,
          "leafCover": 1
        }
      ]
    }
  ],
  "plants": [
    {
      "id": "00000000-0000-4000-8000-000000000001",
      "kind": {
        "name": "Winter candle",
        "latinName": "Horanthus hiemalis"
      },
      "bed": 1,
      "number": 1,
      "isAlive": true,
      "looks": {
        "heightCm": 25,
        "leafPairs": 3,
        "fallenLeafPairs": 0,
        "sideShoots": 1.8,
        "flowers": {
          "buds": 4,
          "opened": 4,
          "spent": 3.48,
          "pods": 0,
          "pruned": 0
        },
        "droop": 0.544,
        "browning": 0.142,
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
          "heightCm": 25,
          "nodes": 3,
          "stems": 1,
          "branchesFrom": 2,
          "floweringStems": 1,
          "leafSize": 1,
          "leavesFallen": 0,
          "droop": 0.544
        },
        "branch": null
      },
      "pods": [
        {
          "id": "00000000-0000-4000-8000-000000000002",
          "flowering": 1,
          "isOnBranch": false,
          "flower": {
            "isOnBranch": false,
            "number": 1
          },
          "isRipe": false,
          "seedsToTake": 0
        },
        {
          "id": "00000000-0000-4000-8000-000000000003",
          "flowering": 1,
          "isOnBranch": false,
          "flower": {
            "isOnBranch": false,
            "number": 2
          },
          "isRipe": false,
          "seedsToTake": 0
        },
        {
          "id": "00000000-0000-4000-8000-000000000004",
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
      "cross": null,
      "canIdentify": false
    },
    {
      "id": "00000000-0000-4000-8000-000000000005",
      "kind": {
        "name": "Winterwake",
        "latinName": "Hibernanthus candidus"
      },
      "bed": 1,
      "number": 2,
      "isAlive": true,
      "looks": {
        "heightCm": 88.4,
        "leafPairs": 11.131,
        "fallenLeafPairs": 0,
        "sideShoots": 6.447,
        "flowers": {
          "buds": 0,
          "opened": 0,
          "spent": 0,
          "pods": 0,
          "pruned": 0
        },
        "droop": 0.239,
        "browning": 0,
        "isDaylight": false,
        "plant": {
          "leafForm": "flat",
          "hasGlands": false,
          "hairs": 0.18,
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
        "bush": {
          "stems": 4.268,
          "leafSize": 1,
          "autumn": 0,
          "isAsleep": false
        }
      },
      "dna": {
        "language": 1,
        "genes": {
          "API": 0.5,
          "BKC": 27,
          "BLR": 0.4,
          "BRA": 35,
          "BRP": 0.5,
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
          "LEN": 30,
          "LFC": "flat",
          "LFL": 7.5,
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
          "TRI": 0.18,
          "WOD": 1,
          "XSP": null,
          "XSPH": null
        },
        "state": {
          "heightCm": 88.4,
          "nodes": 11.45,
          "stems": 4.268,
          "branchesFrom": 3,
          "floweringStems": null,
          "leafSize": 1,
          "leavesFallen": 0,
          "droop": 0.239
        },
        "branch": null
      },
      "pods": [],
      "cross": null,
      "canIdentify": false
    },
    {
      "id": "00000000-0000-4000-8000-000000000006",
      "kind": {
        "name": "Tall amber",
        "latinName": "Horanthus electrinus"
      },
      "bed": 1,
      "number": 4,
      "isAlive": false,
      "looks": {
        "heightCm": 76.5,
        "leafPairs": 11.287,
        "fallenLeafPairs": 0,
        "sideShoots": 4.92,
        "flowers": {
          "buds": 0,
          "opened": 0,
          "spent": 0,
          "pods": 0,
          "pruned": 0
        },
        "droop": 1,
        "browning": 1,
        "isDaylight": false,
        "plant": {
          "leafForm": "flat",
          "hasGlands": false,
          "hairs": 0.515,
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
          "TRI": 0.515,
          "WOD": 0,
          "XSP": null,
          "XSPH": null
        },
        "state": {
          "heightCm": 76.5,
          "nodes": 12.878,
          "stems": 1,
          "branchesFrom": 4,
          "floweringStems": null,
          "leafSize": 1,
          "leavesFallen": 0,
          "droop": 1
        },
        "branch": null
      },
      "pods": [],
      "cross": null,
      "canIdentify": false
    }
  ],
  "isInZone": true,
  "canWater": false,
  "hereUntil": null,
  "showsName": true,
  "regionsInZone": 7
} satisfies LivingPark;

/** A wild plant whose seed came from there. */
export const child = {
  "number": 2,
  "park": null,
  "kind": {
    "name": "Spring lantern",
    "latinName": "Horanthus vernalis"
  },
  "state": "flowers",
  "looks": {
    "heightCm": 15.6,
    "leafPairs": 3,
    "fallenLeafPairs": 0,
    "sideShoots": 1.8,
    "flowers": {
      "buds": 2,
      "opened": 2,
      "spent": 0.028,
      "pods": 0,
      "pruned": 0
    },
    "droop": 0,
    "browning": 0,
    "isDaylight": true,
    "plant": {
      "leafForm": "cupped",
      "hasGlands": false,
      "hairs": 0.3,
      "flowerColour": "yellow",
      "petalForm": "double",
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
      "FLC": "yellow",
      "FLD": "double",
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
      "LFC": "cupped",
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
      "TRI": 0.3,
      "WOD": 0,
      "XSP": null,
      "XSPH": null
    },
    "state": {
      "heightCm": 15.6,
      "nodes": 3,
      "stems": 1,
      "branchesFrom": 2,
      "floweringStems": 1,
      "leafSize": 1,
      "leavesFallen": 0,
      "droop": 0
    },
    "branch": null
  },
  "isTaken": false,
  "isCross": false,
  "isFromPark": true,
  "broughtFrom": null
} satisfies WildPlant;

/** Every living park there is. */
export const parks = [
  {
    "region": "8328f0fffffffff",
    "name": "Portland",
    "isOwn": false,
    "isInZone": false,
    "hereUntil": null
  }
] satisfies ParkEntry[];

/** The park of the gardener's region, with only three of its plants. */
export const park = {
  "park": {
    "region": "8328f0fffffffff",
    "name": "Portland",
    "isOwn": true,
    "isDaylight": false,
    "findsLeft": 2,
    "beds": [
      {
        "number": 1,
        "hasStream": true,
        "state": "moist",
        "soil": [
          {
            "number": 1,
            "moisture": 1,
            "leafCover": 0.4
          },
          {
            "number": 2,
            "moisture": 1,
            "leafCover": 0.3
          },
          {
            "number": 3,
            "moisture": 1,
            "leafCover": 0.5
          },
          {
            "number": 4,
            "moisture": 0.9,
            "leafCover": 0.4
          },
          {
            "number": 5,
            "moisture": 0.9,
            "leafCover": 0.5
          },
          {
            "number": 6,
            "moisture": 1,
            "leafCover": 0.4
          },
          {
            "number": 7,
            "moisture": 1,
            "leafCover": 0.2
          },
          {
            "number": 8,
            "moisture": 1,
            "leafCover": 0.2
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
            "moisture": 1,
            "leafCover": 0.4
          },
          {
            "number": 2,
            "moisture": 1,
            "leafCover": 0.4
          },
          {
            "number": 3,
            "moisture": 1,
            "leafCover": 0.5
          },
          {
            "number": 4,
            "moisture": 1,
            "leafCover": 0.5
          },
          {
            "number": 5,
            "moisture": 1,
            "leafCover": 0.5
          },
          {
            "number": 6,
            "moisture": 1,
            "leafCover": 0.5
          },
          {
            "number": 7,
            "moisture": 1,
            "leafCover": 0.6
          },
          {
            "number": 8,
            "moisture": 1,
            "leafCover": 0.5
          }
        ]
      },
      {
        "number": 3,
        "hasStream": false,
        "state": "moist",
        "soil": [
          {
            "number": 1,
            "moisture": 0.9,
            "leafCover": 0.5
          },
          {
            "number": 2,
            "moisture": 1,
            "leafCover": 0.4
          },
          {
            "number": 3,
            "moisture": 1,
            "leafCover": 0.4
          },
          {
            "number": 4,
            "moisture": 0.9,
            "leafCover": 0.3
          },
          {
            "number": 5,
            "moisture": 1,
            "leafCover": 0.5
          },
          {
            "number": 6,
            "moisture": 1,
            "leafCover": 0.5
          },
          {
            "number": 7,
            "moisture": 1,
            "leafCover": 0.2
          },
          {
            "number": 8,
            "moisture": 1,
            "leafCover": 0.2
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
            "moisture": 1,
            "leafCover": 0.4
          },
          {
            "number": 2,
            "moisture": 1,
            "leafCover": 0.3
          },
          {
            "number": 3,
            "moisture": 1,
            "leafCover": 0.5
          },
          {
            "number": 4,
            "moisture": 1,
            "leafCover": 0.5
          },
          {
            "number": 5,
            "moisture": 0.9,
            "leafCover": 0.5
          },
          {
            "number": 6,
            "moisture": 1,
            "leafCover": 0.5
          },
          {
            "number": 7,
            "moisture": 1,
            "leafCover": 0.6
          },
          {
            "number": 8,
            "moisture": 0.9,
            "leafCover": 0.5
          }
        ]
      }
    ],
    "plants": [
      {
        "id": "00000000-0000-4000-8000-000000000007",
        "kind": {
          "name": "Spring lantern",
          "latinName": "Horanthus vernalis"
        },
        "bed": 1,
        "number": 5,
        "isAlive": true,
        "looks": {
          "heightCm": 19.5,
          "leafPairs": 3,
          "fallenLeafPairs": 0.21,
          "sideShoots": 1.8,
          "flowers": {
            "buds": 3,
            "opened": 3,
            "spent": 2.16,
            "pods": 1.681,
            "pruned": 0
          },
          "droop": 0,
          "browning": 0,
          "isDaylight": false,
          "plant": {
            "leafForm": "cupped",
            "hasGlands": false,
            "hairs": 0.38,
            "flowerColour": "yellow",
            "petalForm": "double",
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
            "FLC": "yellow",
            "FLD": "double",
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
            "LFC": "cupped",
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
            "TRI": 0.38,
            "WOD": 0,
            "XSP": null,
            "XSPH": null
          },
          "state": {
            "heightCm": 19.5,
            "nodes": 3,
            "stems": 1,
            "branchesFrom": 2,
            "floweringStems": 1,
            "leafSize": 1,
            "leavesFallen": 0.07,
            "droop": 0
          },
          "branch": null
        },
        "pods": [
          {
            "id": "00000000-0000-4000-8000-000000000008",
            "flowering": 1,
            "isOnBranch": false,
            "flower": {
              "isOnBranch": false,
              "number": 0
            },
            "isRipe": true,
            "seedsToTake": 1
          },
          {
            "id": "00000000-0000-4000-8000-000000000009",
            "flowering": 1,
            "isOnBranch": false,
            "flower": {
              "isOnBranch": false,
              "number": 2
            },
            "isRipe": true,
            "seedsToTake": 2
          }
        ],
        "cross": null,
        "canIdentify": false
      },
      {
        "id": "00000000-0000-4000-8000-000000000010",
        "kind": {
          "name": "Winter candle",
          "latinName": "Horanthus hiemalis"
        },
        "bed": 1,
        "number": 1,
        "isAlive": true,
        "looks": {
          "heightCm": 16.2,
          "leafPairs": 2.99,
          "fallenLeafPairs": 0,
          "sideShoots": 1.299,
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
            "hairs": 0.875,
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
            "TRI": 0.875,
            "WOD": 0,
            "XSP": null,
            "XSPH": null
          },
          "state": {
            "heightCm": 16.2,
            "nodes": 2.99,
            "stems": 1,
            "branchesFrom": 2,
            "floweringStems": null,
            "leafSize": 1,
            "leavesFallen": 0,
            "droop": 0
          },
          "branch": null
        },
        "pods": [],
        "cross": null,
        "canIdentify": false
      },
      {
        "id": "00000000-0000-4000-8000-000000000011",
        "kind": {
          "name": "Winterwake",
          "latinName": "Hibernanthus candidus"
        },
        "bed": 1,
        "number": 2,
        "isAlive": true,
        "looks": {
          "heightCm": 11.5,
          "leafPairs": 1.033,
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
            "hairs": 0.18,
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
          "bush": {
            "stems": 1,
            "leafSize": 0.664,
            "autumn": 0,
            "isAsleep": false
          }
        },
        "dna": {
          "language": 1,
          "genes": {
            "API": 0.5,
            "BKC": 27,
            "BLR": 0.4,
            "BRA": 35,
            "BRP": 0.5,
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
            "LEN": 30,
            "LFC": "flat",
            "LFL": 7.5,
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
            "TRI": 0.18,
            "WOD": 1,
            "XSP": null,
            "XSPH": null
          },
          "state": {
            "heightCm": 11.5,
            "nodes": 1.034,
            "stems": 1,
            "branchesFrom": null,
            "floweringStems": null,
            "leafSize": 0.664,
            "leavesFallen": 0,
            "droop": 0
          },
          "branch": null
        },
        "pods": [],
        "cross": null,
        "canIdentify": false
      }
    ],
    "isInZone": true,
    "canWater": true,
    "hereUntil": null,
    "showsName": null,
    "regionsInZone": 7
  }
} satisfies CurrentPark;

/** The same park, seen by somebody from another region. */
export const elsewhere = {
  "region": "8328f0fffffffff",
  "name": "Portland",
  "isOwn": false,
  "isDaylight": true,
  "findsLeft": null,
  "beds": [
    {
      "number": 1,
      "hasStream": true,
      "state": "moist",
      "soil": [
        {
          "number": 1,
          "moisture": 1,
          "leafCover": 0.4
        },
        {
          "number": 2,
          "moisture": 1,
          "leafCover": 0.3
        },
        {
          "number": 3,
          "moisture": 1,
          "leafCover": 0.5
        },
        {
          "number": 4,
          "moisture": 0.9,
          "leafCover": 0.4
        },
        {
          "number": 5,
          "moisture": 0.9,
          "leafCover": 0.5
        },
        {
          "number": 6,
          "moisture": 1,
          "leafCover": 0.4
        },
        {
          "number": 7,
          "moisture": 1,
          "leafCover": 0.2
        },
        {
          "number": 8,
          "moisture": 1,
          "leafCover": 0.2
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
          "moisture": 1,
          "leafCover": 0.4
        },
        {
          "number": 2,
          "moisture": 1,
          "leafCover": 0.4
        },
        {
          "number": 3,
          "moisture": 1,
          "leafCover": 0.5
        },
        {
          "number": 4,
          "moisture": 1,
          "leafCover": 0.5
        },
        {
          "number": 5,
          "moisture": 1,
          "leafCover": 0.5
        },
        {
          "number": 6,
          "moisture": 1,
          "leafCover": 0.5
        },
        {
          "number": 7,
          "moisture": 1,
          "leafCover": 0.6
        },
        {
          "number": 8,
          "moisture": 1,
          "leafCover": 0.5
        }
      ]
    },
    {
      "number": 3,
      "hasStream": false,
      "state": "moist",
      "soil": [
        {
          "number": 1,
          "moisture": 0.9,
          "leafCover": 0.5
        },
        {
          "number": 2,
          "moisture": 1,
          "leafCover": 0.4
        },
        {
          "number": 3,
          "moisture": 1,
          "leafCover": 0.4
        },
        {
          "number": 4,
          "moisture": 0.9,
          "leafCover": 0.3
        },
        {
          "number": 5,
          "moisture": 1,
          "leafCover": 0.5
        },
        {
          "number": 6,
          "moisture": 1,
          "leafCover": 0.5
        },
        {
          "number": 7,
          "moisture": 1,
          "leafCover": 0.2
        },
        {
          "number": 8,
          "moisture": 1,
          "leafCover": 0.2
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
          "moisture": 1,
          "leafCover": 0.4
        },
        {
          "number": 2,
          "moisture": 1,
          "leafCover": 0.3
        },
        {
          "number": 3,
          "moisture": 1,
          "leafCover": 0.5
        },
        {
          "number": 4,
          "moisture": 1,
          "leafCover": 0.5
        },
        {
          "number": 5,
          "moisture": 0.9,
          "leafCover": 0.5
        },
        {
          "number": 6,
          "moisture": 1,
          "leafCover": 0.5
        },
        {
          "number": 7,
          "moisture": 1,
          "leafCover": 0.6
        },
        {
          "number": 8,
          "moisture": 0.9,
          "leafCover": 0.5
        }
      ]
    }
  ],
  "plants": [
    {
      "id": "00000000-0000-4000-8000-000000000007",
      "kind": {
        "name": "Spring lantern",
        "latinName": "Horanthus vernalis"
      },
      "bed": 1,
      "number": 5,
      "isAlive": true,
      "looks": {
        "heightCm": 19.5,
        "leafPairs": 3,
        "fallenLeafPairs": 0.21,
        "sideShoots": 1.8,
        "flowers": {
          "buds": 3,
          "opened": 3,
          "spent": 2.16,
          "pods": 1.681,
          "pruned": 0
        },
        "droop": 0,
        "browning": 0,
        "isDaylight": true,
        "plant": {
          "leafForm": "cupped",
          "hasGlands": false,
          "hairs": 0.38,
          "flowerColour": "yellow",
          "petalForm": "double",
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
          "FLC": "yellow",
          "FLD": "double",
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
          "LFC": "cupped",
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
          "TRI": 0.38,
          "WOD": 0,
          "XSP": null,
          "XSPH": null
        },
        "state": {
          "heightCm": 19.5,
          "nodes": 3,
          "stems": 1,
          "branchesFrom": 2,
          "floweringStems": 1,
          "leafSize": 1,
          "leavesFallen": 0.07,
          "droop": 0
        },
        "branch": null
      },
      "pods": [
        {
          "id": "00000000-0000-4000-8000-000000000008",
          "flowering": 1,
          "isOnBranch": false,
          "flower": {
            "isOnBranch": false,
            "number": 0
          },
          "isRipe": true,
          "seedsToTake": 0
        },
        {
          "id": "00000000-0000-4000-8000-000000000009",
          "flowering": 1,
          "isOnBranch": false,
          "flower": {
            "isOnBranch": false,
            "number": 2
          },
          "isRipe": true,
          "seedsToTake": 0
        }
      ],
      "cross": null,
      "canIdentify": false
    },
    {
      "id": "00000000-0000-4000-8000-000000000010",
      "kind": {
        "name": "Winter candle",
        "latinName": "Horanthus hiemalis"
      },
      "bed": 1,
      "number": 1,
      "isAlive": true,
      "looks": {
        "heightCm": 16.2,
        "leafPairs": 2.99,
        "fallenLeafPairs": 0,
        "sideShoots": 1.299,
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
          "hairs": 0.875,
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
          "TRI": 0.875,
          "WOD": 0,
          "XSP": null,
          "XSPH": null
        },
        "state": {
          "heightCm": 16.2,
          "nodes": 2.99,
          "stems": 1,
          "branchesFrom": 2,
          "floweringStems": null,
          "leafSize": 1,
          "leavesFallen": 0,
          "droop": 0
        },
        "branch": null
      },
      "pods": [],
      "cross": null,
      "canIdentify": false
    },
    {
      "id": "00000000-0000-4000-8000-000000000011",
      "kind": {
        "name": "Winterwake",
        "latinName": "Hibernanthus candidus"
      },
      "bed": 1,
      "number": 2,
      "isAlive": true,
      "looks": {
        "heightCm": 11.5,
        "leafPairs": 1.033,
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
          "leafForm": "flat",
          "hasGlands": false,
          "hairs": 0.18,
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
        "bush": {
          "stems": 1,
          "leafSize": 0.664,
          "autumn": 0,
          "isAsleep": false
        }
      },
      "dna": {
        "language": 1,
        "genes": {
          "API": 0.5,
          "BKC": 27,
          "BLR": 0.4,
          "BRA": 35,
          "BRP": 0.5,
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
          "LEN": 30,
          "LFC": "flat",
          "LFL": 7.5,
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
          "TRI": 0.18,
          "WOD": 1,
          "XSP": null,
          "XSPH": null
        },
        "state": {
          "heightCm": 11.5,
          "nodes": 1.034,
          "stems": 1,
          "branchesFrom": null,
          "floweringStems": null,
          "leafSize": 0.664,
          "leavesFallen": 0,
          "droop": 0
        },
        "branch": null
      },
      "pods": [],
      "cross": null,
      "canIdentify": false
    }
  ],
  "isInZone": false,
  "canWater": false,
  "hereUntil": null,
  "showsName": null,
  "regionsInZone": 7
} satisfies LivingPark;

/** A seed from there in the drawer. */
export const fromPark = {
  "gift": {
    "id": "00000000-0000-4000-8000-000000000012",
    "kind": {
      "name": "Spring lantern",
      "latinName": "Horanthus vernalis",
      "cross": null,
      "variety": null
    },
    "generation": 1,
    "from": null,
    "givenAt": "2027-04-25T08:20:00+00:00",
    "source": "bred",
    "by": null,
    "pollinatedAt": "2027-04-22T03:00:00+00:00",
    "seedParent": {
      "id": "00000000-0000-4000-8000-000000000007",
      "name": null,
      "kind": "Spring lantern",
      "looks": {
        "heightCm": 19.5,
        "leafPairs": 3,
        "fallenLeafPairs": 0,
        "sideShoots": 1.8,
        "flowers": {
          "buds": 3,
          "opened": 3,
          "spent": 0.675,
          "pods": 0,
          "pruned": 0
        },
        "droop": 0,
        "browning": 0,
        "isDaylight": true,
        "plant": {
          "leafForm": "cupped",
          "hasGlands": false,
          "hairs": 0.38,
          "flowerColour": "yellow",
          "petalForm": "double",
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
      "id": "00000000-0000-4000-8000-000000000007",
      "name": null,
      "kind": "Spring lantern",
      "looks": {
        "heightCm": 19.5,
        "leafPairs": 3,
        "fallenLeafPairs": 0,
        "sideShoots": 1.8,
        "flowers": {
          "buds": 3,
          "opened": 3,
          "spent": 0.675,
          "pods": 0,
          "pruned": 0
        },
        "droop": 0,
        "browning": 0,
        "isDaylight": true,
        "plant": {
          "leafForm": "cupped",
          "hasGlands": false,
          "hairs": 0.38,
          "flowerColour": "yellow",
          "petalForm": "double",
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
    "livingPark": "Portland"
  },
  "inDrawer": 1
} satisfies Gifts;
