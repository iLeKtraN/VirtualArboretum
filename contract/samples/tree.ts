// Real answers of the API, written by the back end's tests. Don't edit this file: see contract/README.md.
import type { Plant } from '../../web/src/page/api';

/** The first tree as it gets the notice that it outgrows the greenhouse. */
export const outgrowing = {
  "id": "00000000-0000-4000-8000-000000000001",
  "name": null,
  "kind": {
    "name": "Goldenbough",
    "latinName": "Hibernanthus aureus",
    "cross": null,
    "variety": null
  },
  "plantedAt": "2027-03-14T09:00:00+00:00",
  "seenAt": "2027-07-06T08:20:00+00:00",
  "stage": "vegetative",
  "condition": "healthy",
  "troubles": [],
  "water": {
    "level": 0.694681,
    "needBelow": 0.35,
    "isNeededNow": false,
    "neededAt": "2027-07-09T17:00:00+00:00"
  },
  "food": {
    "level": 0.385289,
    "needBelow": 0.2,
    "isNeededNow": false,
    "neededAt": null
  },
  "canPrune": {
    "spentFlowers": false,
    "damagedGrowth": false,
    "branch": false
  },
  "discoveries": [],
  "spot": "greenhouse",
  "number": 1,
  "frostAt": null,
  "weather": null,
  "winter": {
    "isAsleep": false,
    "sleepsOn": null,
    "wakesOn": null
  },
  "rest": null,
  "looks": {
    "heightCm": 150.1,
    "leafPairs": 7.791,
    "fallenLeafPairs": 0,
    "sideShoots": 2.296,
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
      "hairs": 0.1,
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
    "bush": {
      "stems": 1,
      "leafSize": 1,
      "autumn": 0,
      "isAsleep": false
    }
  },
  "dna": {
    "language": 1,
    "genes": {
      "API": 0.35,
      "BKC": 27,
      "BLR": 0.62,
      "BRA": 52,
      "BRP": 0.85,
      "CARN": null,
      "FLC": "yellow",
      "FLD": "single",
      "FLN": 0.7,
      "FLZ": 14,
      "FRM": null,
      "FRS": null,
      "FRSD": null,
      "GLD": "plain",
      "GRV": 0.45,
      "IRI": null,
      "IRII": null,
      "LCH": 99,
      "LCT": 99,
      "LEN": 28,
      "LFC": "flat",
      "LFL": 55,
      "LFN": 9,
      "LFP": 55,
      "LFT": 0,
      "LFW": 0.5,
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
      "PHY": "alternate",
      "POD": null,
      "PTN": 5,
      "SUN": null,
      "SWL": 0,
      "SWP": 0,
      "TCH": null,
      "TCHS": null,
      "THK": 0.04,
      "THN": null,
      "THNL": null,
      "TRI": 0.1,
      "WOD": 1,
      "XSP": null,
      "XSPH": null
    },
    "state": {
      "heightCm": 150.1,
      "nodes": 7.952,
      "stems": 1,
      "branchesFrom": 6,
      "floweringStems": null,
      "leafSize": 1,
      "leavesFallen": 0,
      "droop": 0
    },
    "branch": null
  },
  "openFlowers": {
    "plant": false,
    "branch": false,
    "forPollen": []
  },
  "flowering": 1,
  "pods": [],
  "rejectsOwnPollen": false,
  "isSelfSown": false,
  "canShowTo": null,
  "diedAt": null,
  "causeOfDeath": null
} satisfies Plant;

/** The same tree in its first flower, held at the ceiling. This is as tall as anything gets there. */
export const underTheCeiling = {
  "id": "00000000-0000-4000-8000-000000000001",
  "name": null,
  "kind": {
    "name": "Goldenbough",
    "latinName": "Hibernanthus aureus",
    "cross": null,
    "variety": null
  },
  "plantedAt": "2027-03-14T09:00:00+00:00",
  "seenAt": "2027-09-29T08:20:00+00:00",
  "stage": "flowering",
  "condition": "healthy",
  "troubles": [],
  "water": {
    "level": 0.897289,
    "needBelow": 0.35,
    "isNeededNow": false,
    "neededAt": "2027-10-04T17:00:00+00:00"
  },
  "food": {
    "level": 0.383969,
    "needBelow": 0.2,
    "isNeededNow": false,
    "neededAt": "2027-10-07T16:00:00+00:00"
  },
  "canPrune": {
    "spentFlowers": true,
    "damagedGrowth": false,
    "branch": false
  },
  "discoveries": [],
  "spot": "greenhouse",
  "number": 1,
  "frostAt": null,
  "weather": null,
  "winter": {
    "isAsleep": false,
    "sleepsOn": null,
    "wakesOn": null
  },
  "rest": null,
  "looks": {
    "heightCm": 180,
    "leafPairs": 11.745,
    "fallenLeafPairs": 0,
    "sideShoots": 7.047,
    "flowers": {
      "buds": 47,
      "opened": 42.158,
      "spent": 12.455,
      "pods": 0,
      "pruned": 0
    },
    "droop": 0,
    "browning": 0,
    "isDaylight": true,
    "plant": {
      "leafForm": "flat",
      "hasGlands": false,
      "hairs": 0.1,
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
    "bush": {
      "stems": 1,
      "leafSize": 1,
      "autumn": 0,
      "isAsleep": false
    }
  },
  "dna": {
    "language": 1,
    "genes": {
      "API": 0.35,
      "BKC": 27,
      "BLR": 0.62,
      "BRA": 52,
      "BRP": 0.85,
      "CARN": null,
      "FLC": "yellow",
      "FLD": "single",
      "FLN": 0.7,
      "FLZ": 14,
      "FRM": null,
      "FRS": null,
      "FRSD": null,
      "GLD": "plain",
      "GRV": 0.45,
      "IRI": null,
      "IRII": null,
      "LCH": 99,
      "LCT": 99,
      "LEN": 28,
      "LFC": "flat",
      "LFL": 55,
      "LFN": 9,
      "LFP": 55,
      "LFT": 0,
      "LFW": 0.5,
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
      "PHY": "alternate",
      "POD": null,
      "PTN": 5,
      "SUN": null,
      "SWL": 0,
      "SWP": 0,
      "TCH": null,
      "TCHS": null,
      "THK": 0.04,
      "THN": null,
      "THNL": null,
      "TRI": 0.1,
      "WOD": 1,
      "XSP": null,
      "XSPH": null
    },
    "state": {
      "heightCm": 180,
      "nodes": 12,
      "stems": 1,
      "branchesFrom": 6,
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
        "number": 12
      },
      {
        "isOnBranch": false,
        "number": 13
      },
      {
        "isOnBranch": false,
        "number": 14
      },
      {
        "isOnBranch": false,
        "number": 15
      },
      {
        "isOnBranch": false,
        "number": 16
      },
      {
        "isOnBranch": false,
        "number": 17
      },
      {
        "isOnBranch": false,
        "number": 18
      },
      {
        "isOnBranch": false,
        "number": 19
      },
      {
        "isOnBranch": false,
        "number": 20
      },
      {
        "isOnBranch": false,
        "number": 21
      },
      {
        "isOnBranch": false,
        "number": 22
      },
      {
        "isOnBranch": false,
        "number": 23
      },
      {
        "isOnBranch": false,
        "number": 24
      },
      {
        "isOnBranch": false,
        "number": 25
      },
      {
        "isOnBranch": false,
        "number": 26
      },
      {
        "isOnBranch": false,
        "number": 27
      },
      {
        "isOnBranch": false,
        "number": 28
      },
      {
        "isOnBranch": false,
        "number": 29
      },
      {
        "isOnBranch": false,
        "number": 30
      },
      {
        "isOnBranch": false,
        "number": 31
      },
      {
        "isOnBranch": false,
        "number": 32
      },
      {
        "isOnBranch": false,
        "number": 33
      },
      {
        "isOnBranch": false,
        "number": 34
      },
      {
        "isOnBranch": false,
        "number": 35
      },
      {
        "isOnBranch": false,
        "number": 36
      },
      {
        "isOnBranch": false,
        "number": 37
      },
      {
        "isOnBranch": false,
        "number": 38
      },
      {
        "isOnBranch": false,
        "number": 39
      },
      {
        "isOnBranch": false,
        "number": 40
      },
      {
        "isOnBranch": false,
        "number": 41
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
} satisfies Plant;
