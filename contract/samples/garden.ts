// Real answers of the API, written by the back end's tests. Don't edit this file: see contract/README.md.
import type { Garden } from '../../web/src/page/api';

/** A plant of five days and three seeds just sown, all in the greenhouse. */
export const sown = {
  "plants": [
    {
      "id": "00000000-0000-4000-8000-000000000001",
      "name": "Bert",
      "kind": {
        "name": "Tall amber",
        "latinName": "Horanthus electrinus",
        "cross": null,
        "variety": null
      },
      "plantedAt": "2027-03-14T09:00:00+00:00",
      "seenAt": "2027-03-19T08:20:00+00:00",
      "stage": "vegetative",
      "condition": "healthy",
      "troubles": [],
      "water": {
        "level": 0.995819,
        "needBelow": 0.35,
        "isNeededNow": false,
        "neededAt": "2027-03-21T11:00:00+00:00"
      },
      "food": {
        "level": 0.468492,
        "needBelow": 0.2,
        "isNeededNow": false,
        "neededAt": "2027-03-21T14:00:00+00:00"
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
      "winter": null,
      "rest": null,
      "looks": {
        "heightCm": 11.9,
        "leafPairs": 0.877,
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
      "openFlowers": {
        "plant": false,
        "branch": false
      },
      "flowering": 1,
      "pods": [],
      "rejectsOwnPollen": false,
      "diedAt": null,
      "causeOfDeath": null
    },
    {
      "id": "00000000-0000-4000-8000-000000000002",
      "name": null,
      "kind": {
        "name": "White button",
        "latinName": "Horanthus candidus",
        "cross": null,
        "variety": null
      },
      "plantedAt": "2027-03-19T09:00:00+00:00",
      "seenAt": "2027-03-19T08:20:00+00:00",
      "stage": "seed",
      "condition": "healthy",
      "troubles": [],
      "water": {
        "level": 1,
        "needBelow": 0.35,
        "isNeededNow": false,
        "neededAt": "2027-03-21T17:00:00+00:00"
      },
      "food": {
        "level": 1,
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
      "number": 2,
      "frostAt": null,
      "weather": null,
      "winter": null,
      "rest": null,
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
      "openFlowers": {
        "plant": false,
        "branch": false
      },
      "flowering": 1,
      "pods": [],
      "rejectsOwnPollen": false,
      "diedAt": null,
      "causeOfDeath": null
    },
    {
      "id": "00000000-0000-4000-8000-000000000003",
      "name": null,
      "kind": {
        "name": "First annual",
        "latinName": "Horanthus primus",
        "cross": null,
        "variety": null
      },
      "plantedAt": "2027-03-19T09:00:00+00:00",
      "seenAt": "2027-03-19T08:20:00+00:00",
      "stage": "seed",
      "condition": "healthy",
      "troubles": [],
      "water": {
        "level": 1,
        "needBelow": 0.35,
        "isNeededNow": false,
        "neededAt": "2027-03-21T20:00:00+00:00"
      },
      "food": {
        "level": 1,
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
      "number": 3,
      "frostAt": null,
      "weather": null,
      "winter": null,
      "rest": null,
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
      "openFlowers": {
        "plant": false,
        "branch": false
      },
      "flowering": 1,
      "pods": [],
      "rejectsOwnPollen": false,
      "diedAt": null,
      "causeOfDeath": null
    },
    {
      "id": "00000000-0000-4000-8000-000000000004",
      "name": null,
      "kind": {
        "name": "First annual",
        "latinName": "Horanthus primus",
        "cross": null,
        "variety": null
      },
      "plantedAt": "2027-03-19T09:00:00+00:00",
      "seenAt": "2027-03-19T08:20:00+00:00",
      "stage": "seed",
      "condition": "healthy",
      "troubles": [],
      "water": {
        "level": 1,
        "needBelow": 0.35,
        "isNeededNow": false,
        "neededAt": "2027-03-21T20:00:00+00:00"
      },
      "food": {
        "level": 1,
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
      "number": 4,
      "frostAt": null,
      "weather": null,
      "winter": null,
      "rest": null,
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
      "openFlowers": {
        "plant": false,
        "branch": false
      },
      "flowering": 1,
      "pods": [],
      "rejectsOwnPollen": false,
      "diedAt": null,
      "causeOfDeath": null
    }
  ],
  "hasPlace": true,
  "environment": {
    "worldTime": "2027-03-19T08:20:00+00:00",
    "hexagon": "8428d55ffffffff",
    "moonPhase": 0.38251,
    "greenhouse": {
      "isDaylight": true
    },
    "outdoors": {
      "isDaylight": false,
      "weather": {
        "temperature": 4,
        "rainMillimetres": 0.2,
        "isReal": true
      }
    }
  }
} satisfies Garden;

/** In flower, one with pollen on it and one with a mutated branch; one dead; outdoors a shrub asleep and a seed out of season. */
export const inFlower = {
  "plants": [
    {
      "id": "00000000-0000-4000-8000-000000000001",
      "name": "Bert",
      "kind": {
        "name": "Tall amber",
        "latinName": "Horanthus electrinus",
        "cross": null,
        "variety": null
      },
      "plantedAt": "2027-03-14T09:00:00+00:00",
      "seenAt": "2027-04-06T10:20:00+00:00",
      "stage": "flowering",
      "condition": "stressed",
      "troubles": [
        "hungry"
      ],
      "water": {
        "level": 0.970731,
        "needBelow": 0.35,
        "isNeededNow": false,
        "neededAt": "2027-04-08T11:00:00+00:00"
      },
      "food": {
        "level": 0,
        "needBelow": 0.2,
        "isNeededNow": true,
        "neededAt": null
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
      "winter": null,
      "rest": null,
      "looks": {
        "heightCm": 131.5,
        "leafPairs": 13.149,
        "fallenLeafPairs": 0,
        "sideShoots": 7.889,
        "flowers": {
          "buds": 20,
          "opened": 20,
          "spent": 13.3,
          "pods": 0,
          "pruned": 0
        },
        "droop": 0.345,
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
      "openFlowers": {
        "plant": true,
        "branch": false
      },
      "flowering": 1,
      "pods": [],
      "rejectsOwnPollen": false,
      "diedAt": null,
      "causeOfDeath": null
    },
    {
      "id": "00000000-0000-4000-8000-000000000002",
      "name": null,
      "kind": {
        "name": "White button",
        "latinName": "Horanthus candidus",
        "cross": null,
        "variety": null
      },
      "plantedAt": "2027-03-19T09:00:00+00:00",
      "seenAt": "2027-04-06T10:20:00+00:00",
      "stage": "flowering",
      "condition": "healthy",
      "troubles": [],
      "water": {
        "level": 0.973146,
        "needBelow": 0.35,
        "isNeededNow": false,
        "neededAt": "2027-04-08T16:00:00+00:00"
      },
      "food": {
        "level": 0.394689,
        "needBelow": 0.2,
        "isNeededNow": false,
        "neededAt": "2027-04-09T06:00:00+00:00"
      },
      "canPrune": {
        "spentFlowers": true,
        "damagedGrowth": false,
        "branch": false
      },
      "discoveries": [],
      "spot": "greenhouse",
      "number": 2,
      "frostAt": null,
      "weather": null,
      "winter": null,
      "rest": null,
      "looks": {
        "heightCm": 35,
        "leafPairs": 3.503,
        "fallenLeafPairs": 0,
        "sideShoots": 2.102,
        "flowers": {
          "buds": 5,
          "opened": 5,
          "spent": 3.175,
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
      "openFlowers": {
        "plant": true,
        "branch": false
      },
      "flowering": 1,
      "pods": [
        {
          "id": "00000000-0000-4000-8000-000000000005",
          "flowering": 1,
          "isRipe": false,
          "isOnBranch": false,
          "pollen": {
            "id": "00000000-0000-4000-8000-000000000001",
            "name": "Bert"
          },
          "isOwnPollen": false,
          "isPollenFromBranch": false,
          "way": "by_hand",
          "pollinatedAt": "2027-04-06T10:20:00+00:00",
          "kept": [],
          "seedsAre": "Evening Lantern"
        }
      ],
      "rejectsOwnPollen": false,
      "diedAt": null,
      "causeOfDeath": null
    },
    {
      "id": "00000000-0000-4000-8000-000000000003",
      "name": null,
      "kind": {
        "name": "First annual",
        "latinName": "Horanthus primus",
        "cross": null,
        "variety": null
      },
      "plantedAt": "2027-03-19T09:00:00+00:00",
      "seenAt": "2027-04-06T10:20:00+00:00",
      "stage": "flowering",
      "condition": "healthy",
      "troubles": [],
      "water": {
        "level": 0.974502,
        "needBelow": 0.35,
        "isNeededNow": false,
        "neededAt": "2027-04-08T19:00:00+00:00"
      },
      "food": {
        "level": 0.269831,
        "needBelow": 0.2,
        "isNeededNow": false,
        "neededAt": "2027-04-07T08:00:00+00:00"
      },
      "canPrune": {
        "spentFlowers": true,
        "damagedGrowth": false,
        "branch": true
      },
      "discoveries": [],
      "spot": "greenhouse",
      "number": 3,
      "frostAt": null,
      "weather": null,
      "winter": null,
      "rest": null,
      "looks": {
        "heightCm": 66.8,
        "leafPairs": 6.747,
        "fallenLeafPairs": 0,
        "sideShoots": 4.048,
        "flowers": {
          "buds": 10,
          "opened": 9.086,
          "spent": 2.635,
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
      },
      "openFlowers": {
        "plant": true,
        "branch": true
      },
      "flowering": 1,
      "pods": [],
      "rejectsOwnPollen": false,
      "diedAt": null,
      "causeOfDeath": null
    },
    {
      "id": "00000000-0000-4000-8000-000000000004",
      "name": null,
      "kind": {
        "name": "First annual",
        "latinName": "Horanthus primus",
        "cross": null,
        "variety": null
      },
      "plantedAt": "2027-03-19T09:00:00+00:00",
      "seenAt": "2027-03-26T09:00:00+00:00",
      "stage": "vegetative",
      "condition": "dead",
      "troubles": [],
      "water": {
        "level": 0,
        "needBelow": 0.35,
        "isNeededNow": false,
        "neededAt": null
      },
      "food": {
        "level": 0.65776,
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
      "number": 4,
      "frostAt": null,
      "weather": null,
      "winter": null,
      "rest": null,
      "looks": {
        "heightCm": 5.1,
        "leafPairs": 0.893,
        "fallenLeafPairs": 0,
        "sideShoots": 0,
        "flowers": {
          "buds": 0,
          "opened": 0,
          "spent": 0,
          "pods": 0,
          "pruned": 0
        },
        "droop": 1,
        "browning": 1,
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
      "openFlowers": {
        "plant": false,
        "branch": false
      },
      "flowering": 1,
      "pods": [],
      "rejectsOwnPollen": false,
      "diedAt": "2027-03-26T08:00:00+00:00",
      "causeOfDeath": "neglect"
    },
    {
      "id": "00000000-0000-4000-8000-000000000006",
      "name": null,
      "kind": {
        "name": "Winterwake",
        "latinName": "Hibernanthus candidus",
        "cross": null,
        "variety": null
      },
      "plantedAt": "2027-04-06T09:00:00+00:00",
      "seenAt": "2027-04-06T10:20:00+00:00",
      "stage": "vegetative",
      "condition": "dormant",
      "troubles": [],
      "water": {
        "level": 1,
        "needBelow": 0.35,
        "isNeededNow": false,
        "neededAt": null
      },
      "food": {
        "level": 1,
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
      "spot": "outdoors",
      "number": 1,
      "frostAt": null,
      "weather": {
        "temperature": 4,
        "rainMillimetres": 0.2,
        "isReal": true
      },
      "winter": {
        "isAsleep": true,
        "sleepsOn": "2027-11-19",
        "wakesOn": "2027-04-17"
      },
      "rest": null,
      "looks": {
        "heightCm": 8.4,
        "leafPairs": 0.455,
        "fallenLeafPairs": 0.455,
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
          "leafSize": 0,
          "autumn": 0,
          "isAsleep": true
        }
      },
      "openFlowers": {
        "plant": false,
        "branch": false
      },
      "flowering": 1,
      "pods": [],
      "rejectsOwnPollen": false,
      "diedAt": null,
      "causeOfDeath": null
    },
    {
      "id": "00000000-0000-4000-8000-000000000007",
      "name": null,
      "kind": {
        "name": "Spring lantern",
        "latinName": "Horanthus vernalis",
        "cross": null,
        "variety": null
      },
      "plantedAt": "2027-04-06T09:00:00+00:00",
      "seenAt": "2027-04-06T10:20:00+00:00",
      "stage": "seed",
      "condition": "healthy",
      "troubles": [],
      "water": {
        "level": 1,
        "needBelow": 0.35,
        "isNeededNow": false,
        "neededAt": null
      },
      "food": {
        "level": 1,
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
      "spot": "outdoors",
      "number": 2,
      "frostAt": null,
      "weather": {
        "temperature": 4,
        "rainMillimetres": 0.2,
        "isReal": true
      },
      "winter": null,
      "rest": {
        "until": "2027-04-11"
      },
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
          "leafForm": "cupped",
          "hasGlands": false,
          "hairs": 0.32,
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
      "openFlowers": {
        "plant": false,
        "branch": false
      },
      "flowering": 1,
      "pods": [],
      "rejectsOwnPollen": false,
      "diedAt": null,
      "causeOfDeath": null
    }
  ],
  "hasPlace": true,
  "environment": {
    "worldTime": "2027-04-06T10:20:00+00:00",
    "hexagon": "8428d55ffffffff",
    "moonPhase": 0.99487,
    "greenhouse": {
      "isDaylight": true
    },
    "outdoors": {
      "isDaylight": false,
      "weather": {
        "temperature": 4,
        "rainMillimetres": 0.2,
        "isReal": true
      }
    }
  }
} satisfies Garden;

/** Five days on: a ripe pod, and the branch cut off. */
export const late = {
  "plants": [
    {
      "id": "00000000-0000-4000-8000-000000000001",
      "name": "Bert",
      "kind": {
        "name": "Tall amber",
        "latinName": "Horanthus electrinus",
        "cross": null,
        "variety": null
      },
      "plantedAt": "2027-03-14T09:00:00+00:00",
      "seenAt": "2027-04-11T10:20:00+00:00",
      "stage": "seeding",
      "condition": "healthy",
      "troubles": [],
      "water": {
        "level": 0.995819,
        "needBelow": 0.35,
        "isNeededNow": false,
        "neededAt": "2027-04-13T13:00:00+00:00"
      },
      "food": {
        "level": 0.238694,
        "needBelow": 0.2,
        "isNeededNow": false,
        "neededAt": "2027-04-11T14:00:00+00:00"
      },
      "canPrune": {
        "spentFlowers": true,
        "damagedGrowth": true,
        "branch": false
      },
      "discoveries": [],
      "spot": "greenhouse",
      "number": 1,
      "frostAt": null,
      "weather": null,
      "winter": null,
      "rest": null,
      "looks": {
        "heightCm": 131.5,
        "leafPairs": 13.149,
        "fallenLeafPairs": 0.338,
        "sideShoots": 7.889,
        "flowers": {
          "buds": 20,
          "opened": 20,
          "spent": 20,
          "pods": 4.11,
          "pruned": 0
        },
        "droop": 0,
        "browning": 0.084,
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
      "openFlowers": {
        "plant": false,
        "branch": false
      },
      "flowering": 1,
      "pods": [
        {
          "id": "00000000-0000-4000-8000-000000000008",
          "flowering": 1,
          "isRipe": true,
          "isOnBranch": false,
          "pollen": {
            "id": "00000000-0000-4000-8000-000000000001",
            "name": "Bert"
          },
          "isOwnPollen": true,
          "isPollenFromBranch": false,
          "way": "by_itself",
          "pollinatedAt": "2027-04-11T06:00:00+00:00",
          "kept": [],
          "seedsAre": null
        }
      ],
      "rejectsOwnPollen": false,
      "diedAt": null,
      "causeOfDeath": null
    },
    {
      "id": "00000000-0000-4000-8000-000000000002",
      "name": null,
      "kind": {
        "name": "White button",
        "latinName": "Horanthus candidus",
        "cross": null,
        "variety": null
      },
      "plantedAt": "2027-03-19T09:00:00+00:00",
      "seenAt": "2027-04-11T10:20:00+00:00",
      "stage": "seeding",
      "condition": "healthy",
      "troubles": [],
      "water": {
        "level": 0.996164,
        "needBelow": 0.35,
        "isNeededNow": false,
        "neededAt": null
      },
      "food": {
        "level": 0.632709,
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
      "number": 2,
      "frostAt": null,
      "weather": null,
      "winter": null,
      "rest": null,
      "looks": {
        "heightCm": 35,
        "leafPairs": 3.503,
        "fallenLeafPairs": 0.857,
        "sideShoots": 2.102,
        "flowers": {
          "buds": 5,
          "opened": 5,
          "spent": 5,
          "pods": 5,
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
      "openFlowers": {
        "plant": false,
        "branch": false
      },
      "flowering": 1,
      "pods": [
        {
          "id": "00000000-0000-4000-8000-000000000005",
          "flowering": 1,
          "isRipe": true,
          "isOnBranch": false,
          "pollen": {
            "id": "00000000-0000-4000-8000-000000000001",
            "name": "Bert"
          },
          "isOwnPollen": false,
          "isPollenFromBranch": false,
          "way": "by_hand",
          "pollinatedAt": "2027-04-06T10:20:00+00:00",
          "kept": [],
          "seedsAre": "Evening Lantern"
        }
      ],
      "rejectsOwnPollen": false,
      "diedAt": null,
      "causeOfDeath": null
    },
    {
      "id": "00000000-0000-4000-8000-000000000003",
      "name": null,
      "kind": {
        "name": "First annual",
        "latinName": "Horanthus primus",
        "cross": null,
        "variety": null
      },
      "plantedAt": "2027-03-19T09:00:00+00:00",
      "seenAt": "2027-04-11T10:20:00+00:00",
      "stage": "seeding",
      "condition": "healthy",
      "troubles": [],
      "water": {
        "level": 0.996358,
        "needBelow": 0.35,
        "isNeededNow": false,
        "neededAt": "2027-04-13T21:00:00+00:00"
      },
      "food": {
        "level": 0.442031,
        "needBelow": 0.2,
        "isNeededNow": false,
        "neededAt": "2027-04-14T08:00:00+00:00"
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
        "heightCm": 64.1,
        "leafPairs": 6.409,
        "fallenLeafPairs": 0.483,
        "sideShoots": 3.846,
        "flowers": {
          "buds": 10,
          "opened": 10,
          "spent": 10,
          "pods": 6.027,
          "pruned": 0
        },
        "droop": 0.027,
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
          "part": null
        },
        "bush": null
      },
      "openFlowers": {
        "plant": false,
        "branch": false
      },
      "flowering": 1,
      "pods": [
        {
          "id": "00000000-0000-4000-8000-000000000009",
          "flowering": 1,
          "isRipe": true,
          "isOnBranch": false,
          "pollen": {
            "id": "00000000-0000-4000-8000-000000000003",
            "name": "First annual"
          },
          "isOwnPollen": true,
          "isPollenFromBranch": false,
          "way": "by_itself",
          "pollinatedAt": "2027-04-10T13:00:00+00:00",
          "kept": [],
          "seedsAre": null
        }
      ],
      "rejectsOwnPollen": false,
      "diedAt": null,
      "causeOfDeath": null
    },
    {
      "id": "00000000-0000-4000-8000-000000000004",
      "name": null,
      "kind": {
        "name": "First annual",
        "latinName": "Horanthus primus",
        "cross": null,
        "variety": null
      },
      "plantedAt": "2027-03-19T09:00:00+00:00",
      "seenAt": "2027-03-26T09:00:00+00:00",
      "stage": "vegetative",
      "condition": "dead",
      "troubles": [],
      "water": {
        "level": 0,
        "needBelow": 0.35,
        "isNeededNow": false,
        "neededAt": null
      },
      "food": {
        "level": 0.65776,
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
      "number": 4,
      "frostAt": null,
      "weather": null,
      "winter": null,
      "rest": null,
      "looks": {
        "heightCm": 5.1,
        "leafPairs": 0.893,
        "fallenLeafPairs": 0,
        "sideShoots": 0,
        "flowers": {
          "buds": 0,
          "opened": 0,
          "spent": 0,
          "pods": 0,
          "pruned": 0
        },
        "droop": 1,
        "browning": 1,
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
      "openFlowers": {
        "plant": false,
        "branch": false
      },
      "flowering": 1,
      "pods": [],
      "rejectsOwnPollen": false,
      "diedAt": "2027-03-26T08:00:00+00:00",
      "causeOfDeath": "neglect"
    },
    {
      "id": "00000000-0000-4000-8000-000000000006",
      "name": null,
      "kind": {
        "name": "Winterwake",
        "latinName": "Hibernanthus candidus",
        "cross": null,
        "variety": null
      },
      "plantedAt": "2027-04-06T09:00:00+00:00",
      "seenAt": "2027-04-11T10:20:00+00:00",
      "stage": "vegetative",
      "condition": "dormant",
      "troubles": [],
      "water": {
        "level": 1,
        "needBelow": 0.35,
        "isNeededNow": false,
        "neededAt": null
      },
      "food": {
        "level": 1,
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
      "spot": "outdoors",
      "number": 1,
      "frostAt": null,
      "weather": {
        "temperature": 4,
        "rainMillimetres": 0.2,
        "isReal": true
      },
      "winter": {
        "isAsleep": true,
        "sleepsOn": "2027-11-19",
        "wakesOn": "2027-04-17"
      },
      "rest": null,
      "looks": {
        "heightCm": 8.4,
        "leafPairs": 0.455,
        "fallenLeafPairs": 0.455,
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
          "leafSize": 0,
          "autumn": 0,
          "isAsleep": true
        }
      },
      "openFlowers": {
        "plant": false,
        "branch": false
      },
      "flowering": 1,
      "pods": [],
      "rejectsOwnPollen": false,
      "diedAt": null,
      "causeOfDeath": null
    },
    {
      "id": "00000000-0000-4000-8000-000000000007",
      "name": null,
      "kind": {
        "name": "Spring lantern",
        "latinName": "Horanthus vernalis",
        "cross": null,
        "variety": null
      },
      "plantedAt": "2027-04-06T09:00:00+00:00",
      "seenAt": "2027-04-11T10:20:00+00:00",
      "stage": "seed",
      "condition": "healthy",
      "troubles": [],
      "water": {
        "level": 1,
        "needBelow": 0.35,
        "isNeededNow": false,
        "neededAt": null
      },
      "food": {
        "level": 1,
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
      "spot": "outdoors",
      "number": 2,
      "frostAt": null,
      "weather": {
        "temperature": 4,
        "rainMillimetres": 0.2,
        "isReal": true
      },
      "winter": null,
      "rest": null,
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
          "leafForm": "cupped",
          "hasGlands": false,
          "hairs": 0.32,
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
      "openFlowers": {
        "plant": false,
        "branch": false
      },
      "flowering": 1,
      "pods": [],
      "rejectsOwnPollen": false,
      "diedAt": null,
      "causeOfDeath": null
    }
  ],
  "hasPlace": true,
  "environment": {
    "worldTime": "2027-04-11T10:20:00+00:00",
    "hexagon": "8428d55ffffffff",
    "moonPhase": 0.164186,
    "greenhouse": {
      "isDaylight": true
    },
    "outdoors": {
      "isDaylight": false,
      "weather": {
        "temperature": 4,
        "rainMillimetres": 0.2,
        "isReal": true
      }
    }
  }
} satisfies Garden;
