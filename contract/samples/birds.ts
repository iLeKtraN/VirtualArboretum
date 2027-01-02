// Real answers of the API, written by the back end's tests. Don't edit this file: see contract/README.md.
import type { Find, WildPlant } from '../../web/src/page/api';

/** A wild plant whose seed a bird brought from another zone. */
export const plant = {
  "number": 15,
  "park": "Q3568128",
  "kind": {
    "name": "Tall amber",
    "latinName": "Horanthus electrinus"
  },
  "state": "leaves",
  "looks": {
    "heightCm": 92.6,
    "leafPairs": 12.55,
    "fallenLeafPairs": 0,
    "sideShoots": 6.408,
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
      "hairs": 0.41,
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
      "TRI": 0.41,
      "WOD": 0,
      "XSP": null,
      "XSPH": null
    },
    "state": {
      "heightCm": 92.6,
      "nodes": 13.5,
      "stems": 1,
      "branchesFrom": 4,
      "floweringStems": null,
      "leafSize": 1,
      "leavesFallen": 0,
      "droop": 0
    },
    "branch": null
  },
  "isTaken": false,
  "isCross": false,
  "isFromPark": false,
  "broughtFrom": "Salem"
} satisfies WildPlant;

/** A seed of it in the drawer. */
export const finds = [
  {
    "id": "00000000-0000-4000-8000-000000000001",
    "kind": {
      "name": "Tall amber",
      "latinName": "Horanthus electrinus"
    },
    "found": {
      "region": "Seattle",
      "park": "Wild Waves Theme Park",
      "at": "2027-03-21T08:20:00+00:00",
      "broughtFrom": "Salem"
    },
    "isCross": false
  }
] satisfies Find[];
