// Real answers of the API, written by the back end's tests. Don't edit this file: see contract/README.md.
import type { Plant } from '../../web/src/page/api';

/** In flower with spent ones cut and a pod on one flower, and a hidden trait that was found. */
export const discovered = {
  "id": "00000000-0000-4000-8000-000000000001",
  "name": null,
  "kind": {
    "name": "sample-traits",
    "latinName": null,
    "cross": null,
    "variety": null
  },
  "plantedAt": "2027-04-11T11:00:00+00:00",
  "seenAt": "2027-05-03T10:20:00+00:00",
  "stage": "flowering",
  "condition": "healthy",
  "troubles": [],
  "water": {
    "level": 0.996358,
    "needBelow": 0.35,
    "isNeededNow": false,
    "neededAt": "2027-05-05T21:00:00+00:00"
  },
  "food": {
    "level": 0.591213,
    "needBelow": 0.2,
    "isNeededNow": false,
    "neededAt": null
  },
  "canPrune": {
    "spentFlowers": false,
    "damagedGrowth": false,
    "branch": false
  },
  "discoveries": [
    {
      "code": "LUM",
      "name": "Bioluminescence"
    }
  ],
  "spot": "greenhouse",
  "number": 4,
  "frostAt": null,
  "weather": null,
  "winter": null,
  "rest": null,
  "looks": {
    "heightCm": 63,
    "leafPairs": 6.305,
    "fallenLeafPairs": 0,
    "sideShoots": 3.783,
    "flowers": {
      "buds": 2.09,
      "opened": 2.09,
      "spent": 0.045,
      "pods": 0,
      "pruned": 7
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
      "LFC": "cupped",
      "LFL": 6,
      "LFN": 1,
      "LFP": 60,
      "LFT": 0,
      "LFW": 0.45,
      "LOB": 0,
      "LUM": true,
      "LUMH": 0.525,
      "LUMI": 0.45,
      "LUMP": "steady",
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
      "TRI": 0.76,
      "WOD": 0,
      "XSP": null,
      "XSPH": null
    },
    "state": {
      "heightCm": 63,
      "nodes": 6.5,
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
        "number": 7
      }
    ]
  },
  "flowering": 1,
  "pods": [
    {
      "id": "00000000-0000-4000-8000-000000000002",
      "flowering": 1,
      "isRipe": false,
      "isOnBranch": false,
      "flower": {
        "isOnBranch": false,
        "number": 8
      },
      "pollen": {
        "id": "00000000-0000-4000-8000-000000000001",
        "name": "sample-traits"
      },
      "isOwnPollen": true,
      "isPollenFromBranch": false,
      "way": "by_hand",
      "pollinatedAt": "2027-05-03T10:20:00+00:00",
      "kept": [],
      "given": [],
      "seedsAre": null,
      "outside": null
    }
  ],
  "rejectsOwnPollen": false,
  "isSelfSown": false,
  "canShowTo": null,
  "diedAt": null,
  "causeOfDeath": null
} satisfies Plant;
