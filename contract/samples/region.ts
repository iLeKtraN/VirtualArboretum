// Real answers of the API, written by the back end's tests. Don't edit this file: see contract/README.md.
import type { Region } from '../../web/src/page/api';

/** A region with its parks. */
export const open = {
  "code": "8328d5fffffffff",
  "isOpen": true,
  "name": "Seattle",
  "weekStarted": "2027-03-15",
  "nextWeekAt": "2027-03-22T07:00:00+00:00",
  "parks": [
    {
      "id": "Q3044487",
      "name": "Seattle Center",
      "type": "park",
      "latitude": 47.6225,
      "longitude": -122.3525
    },
    {
      "id": "Q931881",
      "name": "Olympic National Forest",
      "type": "reserve",
      "latitude": 47.81,
      "longitude": -123.067
    },
    {
      "id": "Q6477630",
      "name": "Lake Sammamish State Park",
      "type": "park",
      "latitude": 47.5601,
      "longitude": -122.0601
    },
    {
      "id": "Q3492331",
      "name": "Billy Frank Jr. Nisqually National Wildlife Refuge",
      "type": "reserve",
      "latitude": 47.0728,
      "longitude": -122.7131
    },
    {
      "id": "Q7208007",
      "name": "Point Defiance Zoo & Aquarium",
      "type": "zoo",
      "latitude": 47.3048,
      "longitude": -122.521
    },
    {
      "id": "Q1250971",
      "name": "Dosewallips State Park",
      "type": "park",
      "latitude": 47.6887,
      "longitude": -122.907
    },
    {
      "id": "Q3568128",
      "name": "Wild Waves Theme Park",
      "type": "theme_park",
      "latitude": 47.2725,
      "longitude": -122.312
    },
    {
      "id": "Q6923714",
      "name": "Mount Skokomish Wilderness",
      "type": "reserve",
      "latitude": 47.5528,
      "longitude": -123.25
    },
    {
      "id": "Q11335164",
      "name": "Bloedel Reserve",
      "type": "garden",
      "latitude": 47.7083,
      "longitude": -122.548
    }
  ]
} satisfies Region;

/** A region that hasn't been opened yet. */
export const notOpen = {
  "code": "830999fffffffff",
  "isOpen": false,
  "name": null,
  "weekStarted": null,
  "nextWeekAt": null,
  "parks": []
} satisfies Region;
