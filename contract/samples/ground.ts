// Real answers of the API, written by the back end's tests. Don't edit this file: see contract/README.md.
import type { FallenSeeds, Garden, Journal, PastPlant } from '../../web/src/page/api';

/** The seeds of a plant that rotted away, before one was picked up. */
export const ground = [
  {
    "origin": {
      "pod": "00000000-0000-4000-8000-000000000001",
      "kind": {
        "name": "First annual",
        "latinName": "Horanthus primus",
        "cross": null,
        "variety": null
      },
      "generation": 1,
      "seedParent": {
        "id": "00000000-0000-4000-8000-000000000002",
        "name": "First annual"
      },
      "pollenParent": {
        "id": "00000000-0000-4000-8000-000000000002",
        "name": "First annual"
      },
      "pollinatedAt": "2027-04-08T00:00:00+00:00",
      "outside": null
    },
    "seeds": [
      1,
      2,
      3
    ],
    "fellAt": "2027-04-25T18:00:00+00:00",
    "rotsAt": "2029-04-24T18:00:00+00:00"
  }
] satisfies FallenSeeds[];

/** A plant that came up by itself. Seeds may not come up in place 3. */
export const selfSown = {
  "plants": [
    {
      "id": "00000000-0000-4000-8000-000000000003",
      "name": null,
      "kind": {
        "name": "First annual",
        "latinName": "Horanthus primus",
        "cross": null,
        "variety": null
      },
      "plantedAt": "2027-04-26T18:00:00+00:00",
      "seenAt": "2027-04-27T08:20:00+00:00",
      "stage": "seedling",
      "condition": "healthy",
      "troubles": [],
      "water": {
        "level": 0.970875,
        "needBelow": 0.35,
        "isNeededNow": false,
        "neededAt": "2027-05-10T01:00:00+00:00"
      },
      "food": {
        "level": 0.933453,
        "needBelow": 0.2,
        "isNeededNow": false,
        "neededAt": "2027-05-05T07:00:00+00:00"
      },
      "canPrune": {
        "spentFlowers": false,
        "damagedGrowth": false,
        "branch": false
      },
      "discoveries": [],
      "spot": "outdoors",
      "number": 7,
      "frostAt": null,
      "weather": {
        "temperature": 26,
        "rainMillimetres": 0.1,
        "isReal": true
      },
      "winter": null,
      "rest": null,
      "looks": {
        "heightCm": 0.4,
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
        "isDaylight": true,
        "plant": {
          "leafForm": "cupped",
          "hasGlands": true,
          "hairs": 0.76,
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
          "GLD": "glandular",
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
          "PTN": null,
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
          "heightCm": 0.4,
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
      "openFlowers": {
        "plant": false,
        "branch": false,
        "forPollen": []
      },
      "flowering": 1,
      "pods": [],
      "rejectsOwnPollen": false,
      "isSelfSown": true,
      "canShowTo": null,
      "diedAt": null,
      "causeOfDeath": null
    }
  ],
  "hasPlace": true,
  "environment": {
    "worldTime": "2027-04-27T08:20:00+00:00",
    "hexagon": "846520dffffffff",
    "moonPhase": 0.703175,
    "greenhouse": {
      "isDaylight": true,
      "ceilingCm": 180
    },
    "outdoors": {
      "isDaylight": true,
      "weather": {
        "temperature": 26,
        "rainMillimetres": 0.1,
        "isReal": true
      },
      "sky": {
        "cloudCover": 0.7,
        "cloudCoverLow": 0.1,
        "cloudCoverMiddle": 0,
        "cloudCoverHigh": 0.65,
        "windMetresPerSecond": 3.2,
        "windFromDegrees": 225,
        "gustMetresPerSecond": 7.5,
        "humidity": 0.58,
        "visibilityMetres": 24140
      },
      "timeZone": "America/Phoenix"
    }
  },
  "soil": [
    {
      "number": 1,
      "moisture": 1,
      "food": 0.192,
      "leafCover": 0.419,
      "slowerDrying": 0.209,
      "seedsComeUp": true
    },
    {
      "number": 2,
      "moisture": 1,
      "food": 0.06,
      "leafCover": 1,
      "slowerDrying": 0.5,
      "seedsComeUp": true
    },
    {
      "number": 3,
      "moisture": 1,
      "food": 0.192,
      "leafCover": 0.419,
      "slowerDrying": 0.209,
      "seedsComeUp": false
    },
    {
      "number": 4,
      "moisture": 1,
      "food": 0.167,
      "leafCover": 0,
      "slowerDrying": 0,
      "seedsComeUp": true
    },
    {
      "number": 5,
      "moisture": 1,
      "food": 0.167,
      "leafCover": 0,
      "slowerDrying": 0,
      "seedsComeUp": true
    },
    {
      "number": 6,
      "moisture": 1,
      "food": 0.192,
      "leafCover": 0.419,
      "slowerDrying": 0.209,
      "seedsComeUp": true
    },
    {
      "number": 7,
      "moisture": 0.971,
      "food": 0.167,
      "leafCover": 0,
      "slowerDrying": 0,
      "seedsComeUp": true
    },
    {
      "number": 8,
      "moisture": 1,
      "food": 0.167,
      "leafCover": 0,
      "slowerDrying": 0,
      "seedsComeUp": true
    }
  ]
} satisfies Garden;

/** Its journal. */
export const journalOfSelfSown = {
  "plant": {
    "id": "00000000-0000-4000-8000-000000000003",
    "name": null,
    "kind": {
      "name": "First annual",
      "latinName": "Horanthus primus",
      "cross": null,
      "variety": null
    },
    "plantedAt": "2027-04-26T18:00:00+00:00",
    "stage": "seedling",
    "diedAt": null,
    "causeOfDeath": null,
    "takenOutAt": null,
    "isInGarden": true,
    "isSelfSown": true,
    "hasRotted": false,
    "found": null,
    "isGift": false
  },
  "origin": {
    "pod": "00000000-0000-4000-8000-000000000001",
    "kind": {
      "name": "First annual",
      "latinName": "Horanthus primus",
      "cross": null,
      "variety": null
    },
    "generation": 1,
    "seedParent": {
      "id": "00000000-0000-4000-8000-000000000002",
      "name": "First annual"
    },
    "pollenParent": {
      "id": "00000000-0000-4000-8000-000000000002",
      "name": "First annual"
    },
    "pollinatedAt": "2027-04-08T00:00:00+00:00",
    "outside": null
  },
  "gift": null,
  "canShowTo": null,
  "history": [
    {
      "at": "2027-04-27T05:00:00+00:00",
      "kind": "stage_changed",
      "care": null,
      "detail": {
        "from": "seed",
        "to": "seedling"
      }
    },
    {
      "at": "2027-04-26T18:00:00+00:00",
      "kind": "planted_in",
      "care": null,
      "detail": {
        "to": "outdoors",
        "start": "self_sown"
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

/** The plant that rotted away. */
export const past = [
  {
    "id": "00000000-0000-4000-8000-000000000002",
    "name": null,
    "kind": {
      "name": "First annual",
      "latinName": "Horanthus primus",
      "cross": null,
      "variety": null
    },
    "plantedAt": "2027-03-15T09:00:00+00:00",
    "stage": "senescent",
    "diedAt": "2027-04-11T08:00:00+00:00",
    "causeOfDeath": "old_age",
    "takenOutAt": null,
    "isInGarden": false,
    "isSelfSown": false,
    "hasRotted": true,
    "found": null,
    "isGift": false
  }
] satisfies PastPlant[];
