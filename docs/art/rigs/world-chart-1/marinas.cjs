'use strict';
/* marinas.cjs: the plan the director chose, as data: where people of the region could lie with their own boats, where large private yachts could, and four rounds they would make over a season.
   Nothing here is drawn by this chart. Berths marked `drawn` stand in the plan of the artist who draws that place; `kept` means that artist keeps the room and has drawn nothing; `new` is in this plan only and not drawn yet.
   Places are metres in the shared frame. A box is a middle, a length along the heading, a breadth. lib/others.cjs sounds every box in the artists' own height pictures (lib/soundings.json);
   lib/water.cjs works out shelter, swinging room and the ways; the map is marinamap.cjs, the proof checks/marinas.cjs, the words docs/design/world-chart.md section 13. */

/* ---------------------------------------------------------------- the boats. The first five are the game's own, with their own length and draught; range is one filling of the tank at full speed, in metres. The three yachts of 58, 78 and 104 m are as their artist has drawn them (docs/design/superyachts.md, on that artist's branch); only their speed is our guess */
const BOATS = {
  sloop: { name: 'a sloop of 9.4 m', L: 9.4, B: 2.98, draught: 1.9, knots: 5.5, keel: .5, range: 175000 }, lobster: { name: 'a lobster boat of 12 m', L: 12, B: 4.32, draught: 1.3, knots: 8, keel: .5, range: 12600 },
  fisher: { name: 'a sport fishing boat of 16.2 m', L: 16.2, B: 5.22, draught: 1.75, knots: 18, keel: .5, range: 31000 }, y37: { name: 'the yacht of 36.75 m', L: 36.75, B: 8.51, draught: 2.75, knots: 6.7, keel: 1 },
  y58: { name: 'a yacht of 58 m', L: 58, B: 10.2, draught: 3.0, knots: 12, keel: 1 }, y78: { name: 'a yacht of 78 m', L: 78, B: 13, draught: 3.8, knots: 12, keel: 1 }, y104: { name: 'a yacht of 104 m', L: 104, B: 15.2, draught: 4.4, knots: 12, keel: 1 },
};
const LARGE = ['y58', 'y78', 'y104'];
const SIZES = {
  quay: { name: 'harbour with a yacht quay', quay: 110 }, small: { name: 'small marina', boats: [10, 24], L: 15 }, buoys: { name: 'guest moorings', boats: [1, 3], L: 25 },
};
/* tied: held by a line from the bow and one from the stern. tide: how high the tide must stand for the largest boat to get in, as a part of its rise: 0 half tide, 1 the top; without it any tide will do.
   together: the boats share one long face. */
/* what ways are reckoned with: a boat to 14 m that draws 1.5 m and wants a metre more, at half tide or better. A fast boat makes 20 knots: the game's fastest make 19. Light from 05:30 to 21:30 is twenty minutes of play */
const TRIP = { need: 2.5, part: 0, slow: 6, fast: 20, light: 20 };

/* ---------------------------------------------------------------- the places. n: the number on the map. door: where a boat's way ends.
   berths: state drawn, kept or new; takes [length, draught]; count; box; want: the water that berth should have at the lowest tide */
const PLACES = {
  CTY: { n: 1, kind: 'quay', town: true, at: [760, 850], door: [697, 836], name: 'Finnigan\'s Landing',
    berths: [
      { id: 'mole', what: 'the ship pier\'s south side, on days without the liner', state: 'drawn', quay: true, count: 1, takes: [104, 4.4], box: { at: [742, 708.5], long: 160, wide: 18, heading: 90 }, want: 5.4 },
      { id: 'outer', what: 'the outside of the great marina, 126 m, when the two yachts drawn there are away: one yacht of 104 m, or two shorter ones together', state: 'drawn', quay: true, together: true, count: 2, takes: [104, 4.4], box: { at: [804, 834], long: 126, wide: 16, heading: 90 }, want: 5.4 },
      { id: 'stern', what: 'berths with the stern to the pier\'s north side', state: 'drawn', count: 17, takes: [50.3, 2.8], box: { at: [737, 779], long: 160, wide: 44, heading: 90 }, want: 3.8 },
      { id: 'great', what: 'the great marina', state: 'drawn', count: 11, takes: [36.75, 2.75], box: { at: [807, 864], long: 116, wide: 32, heading: 90 }, want: 3.75 },
      { id: 'small', what: 'the small marina', state: 'drawn', count: 22, takes: [12, 1.9], box: { at: [697, 868], long: 56, wide: 38, heading: 90 }, want: 2.4 }],
    room: '50 boats, and two long berths for large yachts', day: 'the ships\' marked fairway from the strait, 70 m wide; west at the turning circle, before the working piers. From home, 3.5 m of water all the way without the fairway',
    night: 'lit buoys and two range lamps through the Harbour Mouth, the light on Rocky Point, a green lamp on the ship pier\'s end', land: 'every berth is drawn with a boat in it. One or two boats leave the small marina and one the great one, and those berths are named the guests\' own. The long outside is free only when the two large yachts drawn there, of 75 and 50 m, are away', who: 'the city\'s artist: which boats go, and on which days the liner is in',
    why: 'the great market, the hotel, a floating bar and sea baths, the yacht club, a boat yard; on a liner day a ship of 140 m at the end of the walk', short: '50 berths and two long ones, drawn. Free some for guests.' },
  CUM: { n: 2, kind: 'small', at: [227, 400], door: [227, 390], name: 'Cumberland Cove Marina',
    berths: [
      { id: 'guests', what: 'the visitors\' berth on the outer float, 42 m', state: 'drawn', count: 1, takes: [36.75, 2.75], box: { at: [227, 395], long: 42, wide: 7, heading: 90 }, want: 3.75 },
      { id: 'slips', what: 'four slips of 15 m, four of 8 m, and room for two boats of 12 m along the pier', state: 'drawn', count: 10, takes: [15, 1.9], box: { at: [226, 418], long: 56, wide: 26, heading: 90 }, want: 2.4 },
      { id: 'bar', what: 'an evening berth at the floating bar', state: 'drawn', count: 1, takes: [14, 1.5], box: { at: [266.4, 423], long: 16, wide: 2.5, heading: 0 }, want: 2 }],
    room: '12 boats; the largest 37 m', day: 'north into the mouth, 50 m wide between the crests, 23 m wide where it is deep. A yacht of 37 m goes in bows first and comes out astern: she cannot turn inside',
    night: 'a lamp on the breakwater; the way to it has none', land: 'nothing', who: 'nobody. The small coaster of our cargo roads uses the same outer float: never both',
    why: 'a bar on the water, the inn\'s dining room, golf, a beach. It is the only place on the home bay where a boat with a deep keel lies at a float at any tide', short: 'Drawn already. The bar, the inn, golf and the beach.' },
  EPT: { n: 3, kind: 'small', at: [2485, -215], door: [2452, -224], name: 'East Point',
    berths: [
      { id: 'float', what: 'a plain working float along the empty inner end of the fleet wharf', state: 'new', count: 10, takes: [13, 1.45], box: { at: [2492, -219.5], long: 56, wide: 16, heading: 90 }, want: 1.95 },
      { id: 'side', what: 'alongside, next to it', state: 'new', count: 1, takes: [20, 2.6], box: { at: [2452, -223], long: 24, wide: 6, heading: 90 }, want: 3.1 },
      { id: 'visitor', what: 'the visitor\'s berth at the small boats\' floats', state: 'drawn', count: 1, takes: [13, 1.4], box: { at: [2481.8, -184.2], long: 13, wide: 5, heading: 0 }, want: 1.9 }],
    room: '12 boats; the largest 20 m', day: 'in at the gap, 70 m wide between the heads, and up the inner basin. From the strait by the dug way; from home over the East Water',
    night: 'the lighthouse, a lit bell buoy, a red and a green light on the heads; a horn in fog. All drawn', land: 'a gangway up to the wharf and a painted walk along the lorries\' road, 250 m to the street', who: 'East Point\'s artist. No flags, no white yachts beside the auction hall. From half past two in the afternoon to half past eight in the evening the fleet comes home: no guest leaves her berth then, and one that arrives lets every fishing boat go first',
    why: 'the bell and the dawn sale, a café open at half past four, seals on the ledges; and it lies on the way to New Scotland', short: 'A plain float for guests, on the way to New Scotland.' },
  NSC: { n: 4, kind: 'quay', town: true, at: [5190, -1080], door: [5128, -1090], name: 'New Scotland',
    berths: [
      { id: 'quay', what: 'a yacht quay of 120 m beside the great yard, for one yacht or for two of up to 52 m', state: 'kept', quay: true, count: 1, takes: [104, 4.4], box: { at: [5190.4, -1051.6], long: 119.5, wide: 16, heading: 76.8 }, want: 5.4, piers: [{ at: [5193.5, -1065.2], long: 120, wide: 10, heading: 76.8 }] },
      { id: 'large', what: 'a town marina behind it: two berths for 25 m', state: 'kept', count: 2, takes: [25, 3.2], box: { at: [5163.8, -1080.9], long: 53, wide: 7, heading: 76.8 }, want: 3.7 },
      { id: 'middle', what: 'twelve for 12 m', state: 'kept', count: 12, takes: [12, 2.1], box: { at: [5219.3, -1070.5], long: 55.8, wide: 12, heading: 76.8 }, want: 2.6 },
      { id: 'small', what: 'sixteen for 10 m', state: 'kept', count: 16, takes: [10, 1.7], box: { at: [5218.7, -1096.3], long: 64.8, wide: 10, heading: 76.8 }, want: 2.2 }],
    until: { what: 'until it is built, the south wall of today\'s landing', takes: [78, 3.8], box: { at: [4845, -937.5], long: 110, wide: 17, heading: 90 }, want: 5 },
    room: '30 boats to 25 m, and one yacht to 104 m or two to 52 m', day: 'the ships\' lane due east, 70 m wide, through their turning circle, and on east into the bay; small boats go in round the quay\'s west end',
    night: 'the great light, two leading lamps, four lit buoys, a lamp on the breakwater\'s end; the bay itself needs a lamp', land: 'a path of 230 m on foot to the shore road, the first part on boards, and a floating breakwater against the west', who: 'its own artist, whose plan this is, and the Mi\'kmaw reader who is asked before the first part of the city is built. On a launch day no yacht may come in, turn or leave: the hull goes by 21 m north of her berth, straight through the water she turns in',
    why: 'the grey city that climbs a hill: the yard where your own ship grows, the market hall, the tram on a rope, the walk out to the cliff', short: 'A yacht quay and 30 berths: its artist keeps the room.' },
  KNG: { n: 5, kind: 'quay', at: [-3320, -616], door: [-3392, -624], name: 'Kingsbridge',
    /* who has to get past the quay: the draggers from the fish quay, 25 by 7 m, 2.9 m deep */
    past: { who: 'the draggers', from: [-3475, -651], to: [-3237, -576], need: 3.4, half: 3.5 },
    berths: [
      { id: 'pier', what: 'a yacht quay of 120 m off the park: one ship on its north side, or two yachts of up to 50 m', state: 'kept', quay: true, count: 1, takes: [104, 4.4], box: { at: [-3320, -602.5], long: 116, wide: 16, heading: 90 }, want: 5.4, piers: [{ at: [-3320, -616], long: 120, wide: 10, heading: 90 }, { at: [-3265, -645], long: 48, wide: 10, heading: 0 }] },
      { id: 'behind', what: 'a small marina behind it, in one row: eleven berths for 12 m', state: 'kept', count: 11, takes: [12, 1.9], box: { at: [-3350.4, -627], long: 57.2, wide: 12, heading: 90 }, want: 2.4 },
      { id: 'short', what: 'four for 8 m', state: 'kept', count: 4, takes: [8, 1.2], box: { at: [-3314, -625.3], long: 15.6, wide: 8, heading: 90 }, want: 1.7 },
      { id: 'town', what: 'the town quay at the foot of Main Street, the player\'s own, when it is free', state: 'drawn', count: 1, takes: [44, 3.2], box: { at: [-3498, -553], long: 44, wide: 8, heading: 0 }, want: 4.2 }],
    room: '15 boats to 12 m, and one yacht to 104 m or two to 50 m', day: 'in from Timber Bay between two moles, 70 m wide; the pool where the big ships turn, then south-west into the basin; small boats go in round the quay\'s west end',
    night: 'a lit buoy outside, a lamp on each mole, two green lamps one over the other', land: 'the quay itself, built solid, for it keeps the waves off the small boats; a float along it, a way to the path through the park, a gate, a lamp and a pump for diesel. The berth is dug in its artist\'s ground already', who: 'its own artist, who has taken this into the plan, and the First Nations reader who is asked whether this shore may be built over',
    why: 'to lie across from a big ship under the grain spouts; Saturday market, the band in the park, the steam engine; the only city with a railway', short: 'A yacht quay, 15 small berths: its artist keeps the room.' },
  HBM: { n: 6, kind: 'buoys', at: [1862, 348], door: [1862, 345], name: 'The bight, Harbour Mouth',
    berths: [{ id: 'one', what: 'the inner buoy', state: 'drawn', count: 1, takes: [12, 1.9], tied: true, buoy: [1846, 341] }, { id: 'two', what: 'the outer buoy', state: 'drawn', count: 1, takes: [9, 1.5], tied: true, buoy: [1882, 355] }],
    room: 'two boats, 12 m and 9 m', day: 'off the fairway at the fifth red buoy, round the end of the sand hook, then north-west', night: 'one warm lamp on the shore; the lit pair of buoys in the fairway shows where to turn', land: 'a second small buoy for each boat, so that she is held at both ends and does not swing. Both are drawn with local boats of 12 m on them: keep the inner one free, and put a smaller local boat on the outer one', who: 'nobody',
    why: 'to wait out a blow or a tide in the one calm corner, and watch the ships and ferries go by', short: 'Two buoys, drawn. A calm corner to wait in.' },
  SAN: { n: 7, kind: 'buoys', at: [2838, 1908], door: [2826, 1908], name: 'Martin Islands',
    berths: [{ id: 'one', what: 'a buoy in the quiet east side of the harbour', state: 'new', count: 1, takes: [14, 1.7], tied: true, buoy: [2826, 1910] }, { id: 'two', what: 'a second one beside it', state: 'new', count: 1, takes: [9, 1.4], tied: true, buoy: [2852, 1906] }, { id: 'dragger', what: 'the dragger\'s berth on the wharf, at night, when she is out', state: 'drawn', count: 1, takes: [25, 2.6], box: { at: [2821.5, 1945], long: 27, wide: 5, heading: 90 }, want: 3.6 }],
    room: 'two or three boats; the largest 25 m', day: 'the bar bell, then two boards in line, brush stakes on both hands. Not in a sea from the south', night: 'two pairs of leading lamps, white and amber; the stakes have none', land: 'the two new buoys, and a small second one for each, so that she is held at both ends', who: 'the islands\' artist, and the Mi\'kmaw reader who is asked about the whole place',
    why: 'a way in that has to be read; then a warm green lagoon with bright houses on open hills, seals from the path, smokehouses in spring', short: 'Two buoys in the lagoon. The way in is the adventure.' },
  OUT: { n: 8, kind: 'buoys', at: [4066, 2618], door: [4056, 2606], name: 'Hollett\'s Harbour',
    berths: [{ id: 'one', what: 'a visitors\' buoy', state: 'drawn', count: 1, takes: [10, 1.4], tied: true, buoy: [4084, 2620] }, { id: 'two', what: 'the other one', state: 'drawn', count: 1, takes: [10, 1.4], tied: true, buoy: [4050, 2617] }, { id: 'east', what: 'the wharf\'s east end, any day but the packet\'s', state: 'drawn', count: 1, takes: [25, 2.9], box: { at: [4101.5, 2645.5], long: 27, wide: 4, heading: 90 }, want: 3.9 }],
    room: 'three boats; the largest 25 m', day: 'between the light and a white square on the rock, a gap of 15.5 m, then the second white square until the water opens', night: 'one light, two short and one long; the turn inside is dark', land: 'nothing new, but a boat on a buoy puts out an anchor of her own astern. A visitor\'s punt is drawn on the eastern buoy, and on the packet\'s day the western one is for the player\'s own boat: keep one free', who: 'nobody; but nothing of this place is shown before an Inuit and an Innu reader have answered',
    why: 'the port farthest north: a crack in a black cliff, a corner, and the whole village at once', short: 'Two buoys and the wharf\'s end, all drawn. No more.' },
  RIV: { n: 9, kind: 'buoys', at: [-3363, 24], door: [-3363, 30], name: 'Port St. Aubin',
    berths: [{ id: 'one', what: 'a buoy in the slack water south of the channel', state: 'new', count: 1, takes: [14, 1.9], buoy: [-3390, 25] }, { id: 'two', what: 'a second one', state: 'new', count: 1, takes: [14, 1.9], buoy: [-3335, 22] }, { id: 'quay', what: 'the long quay\'s first berth, from noon until six the next morning, and all Sunday', state: 'drawn', count: 1, takes: [58, 3.3], box: { at: [-3603, 168], long: 64, wide: 8, heading: 90 }, want: 4.3 }],
    room: 'two boats to 14 m, and one yacht of 58 m for a night', day: 'red to starboard and green to port up the river, then the board under the church in line with the belfry; come on the flood', night: 'the pilots\' lamp, and two steady white lamps in line under and in the belfry', land: 'only the two new buoys. They come out of the water by the ninth day of Hard Winter, before the ice', who: 'Port St. Aubin\'s artist: whether a yacht may have the hours kept for the player\'s own ship; and the First Nations reader who is asked about the whole place',
    why: 'a ship in frame, a silver spire, a red hill of maples; bread at five in the morning, cheese and syrup to take home', short: 'Two buoys in slack water. Out before the ice.' },
  RIP: { n: 10, kind: 'buoys', at: [-1928, -1964], door: [-1928, -1964], name: 'Fraser\'s Passage',
    berths: [{ id: 'one', what: 'a waiting buoy in the bight inside the narrows', state: 'new', count: 1, takes: [14, 1.5], buoy: [-1928, -1964] }],
    room: 'one boat to 14 m', day: 'through the passage at slack water, then south off the road', night: 'only Keating\'s Island light, across the water', land: 'only the new buoy: no landing, no lamp', who: 'whoever draws the passage; the current is not drawn yet',
    why: 'to wait for the next slack, or for water over Cobb\'s Flats. Nobody comes here for its own sake', short: 'One buoy, to wait for slack water. Nothing else.' },
  GTD: { n: 11, kind: 'buoys', at: [-3703, -1479], door: [-3694, -1484], name: 'Port Harding', way: { need: 1.7, part: .4 },
    berths: [{ id: 'stage', what: 'the visitors\' stage: she floats six and a half hours of twelve, then sits level on the mud', state: 'drawn', count: 1, takes: [14, 1.45], dries: true, box: { at: [-3703, -1478.7], long: 16, wide: 4, heading: 90 }, want: -9 }, { id: 'hole', what: 'the ships\' deep pool, between its two buoys, when no ship lies there', state: 'drawn', count: 1, takes: [58, 3.3], tied: true, tide: -.28, box: { at: [-3314, -1562], long: 88, wide: 14, heading: 90 }, want: 4.3 }],
    room: 'one boat to 14 m, and one yacht to 58 m afloat outside', day: 'from home through the race at slack water; from Kingsbridge or Port St. Aubin down the west side of Timber Bay when the flood is well up. Then over the flats behind the flood, between brush stakes', night: 'none: the dark there is meant. Come by day', land: 'nothing. One visitor is drawn at the stage already, and it holds only one: she must leave it free at times', who: 'its artist: a cargo ship of 60 m is drawn in the pool in every season but winter, so she would have to be away on some days; and the Mi\'kmaw and Wolastoqey readers who are asked about the whole place',
    why: 'to go to sleep level with the wharf and wake on the sea floor, with the wharf standing high above you, then walk about where you sailed', short: 'One stage, drawn. Wake up on the sea floor.' },
  SSH: { n: 12, kind: 'buoys', at: [1322, -1833], door: [1354, -1800], name: 'Burnt Point Shore', way: { need: 1.7, part: .4 },
    berths: [{ id: 'one', what: 'the keeper\'s one mooring, a line from bow and from stern', state: 'drawn', count: 1, takes: [12, 1.6], tied: true, buoy: [1322, -1833] }],
    room: 'one boat to 12 m', day: 'south from the open sea, the spruce pole on the right hand, then west into the pool', night: 'one lit window. Come by day', land: 'nothing: no second buoy, no sign. She puts out an anchor of her own astern', who: 'nobody; but the shore is not shown before its Mi\'kmaw reader has answered',
    why: 'one lit window in two kilometres of black trees', short: 'One mooring, drawn. One lit window.' },
};

/* ---------------------------------------------------------------- where a large yacht can anchor, or lie to a ship's buoy. takes: the largest that has room to swing: her length and four times the depth at the highest tide. shares: the cargo ships' own waiting place in cargo.cjs, one ship at a time.
   landing: where her tender goes, and at what tide */
const ROADS = {
  home: { n: 'A', name: 'the strait roads', region: 'STW', at: [2850, 575], takes: 'y104', shares: 'strait', landing: { at: [1829, 362], what: 'the landing stage in the bight', when: 'but not at the lowest tides', tide: -.6 }, use: 'to wait for a berth in the city. It is the cargo ships\' own waiting place: one ship at a time, whoever comes first' },
  bowl: { n: 'B', name: 'the city\'s east bowl', region: 'CTY', at: [1381, 657], takes: 'y37', landing: { at: [697, 836], what: 'the city\'s small marina', when: 'any tide' }, use: 'when the city\'s berths are full. Two fishing boats are drawn on moorings here, so a longer yacht waits in the strait roads' },
  bay: { n: 'C', name: 'Cumberland bay', region: 'NMC', at: [332, 192], takes: 'y37', landing: { at: [206, 390], what: 'the marina\'s outer float', when: 'any tide' }, use: 'off the resort. A longer yacht has too little water here at the lowest tides and lies in the city' },
  gov: { n: 'D', name: 'north of Governors Island', region: 'SNK', at: [1640, -740], takes: 'y104', landing: { at: [1318, -852], what: 'the island\'s north-east beach', when: 'any tide' }, use: 'a day and a night in settled weather. Nobody lives there, and nothing is to be built' },
  cove: { n: 'E', name: 'close under Governors Island', region: 'SNK', at: [1260, -720], takes: 'lobster', landing: { at: [1318, -852], what: 'the island\'s north-east beach', when: 'any tide' }, use: 'the same island for small boats' },
  timber: { n: 'F', name: 'Timber Bay, off Kingsbridge\'s shore', region: 'FRE', at: [-2660, -320], takes: 'y104', landing: { at: [-3462, -620], what: 'the visitors\' float at Kingsbridge', when: 'any tide' }, use: 'for Port St. Aubin, 0.9 km by tender to the stone ramp at any tide, and Port Harding, 1.7 km to the visitors\' stage when the flood is well up: a yacht longer than 58 m has no berth in either' },
  hay: { n: 'G', name: 'Timber Bay, under the hayfields', region: 'FRE', at: [-2480, 100], takes: 'y78', landing: { at: [-3432, 150], what: 'Port St. Aubin\'s stone ramp', when: 'any tide' }, use: 'when it blows from the north-east or east' },
  bar: { n: 'H', name: 'off the bar', region: 'SAN', at: [2640, 1180], takes: 'y104', landing: { at: [2860, 1940], what: 'the skiffs\' ladder on the long wharf', when: 'any tide, but not in a sea from the south' }, use: 'for Martin Islands: the lagoon has room for boats to 25 m' },
  gap: { n: 'I', name: 'the ships\' buoy below the gap', region: 'OUT', at: [4302, 2320], takes: 'y104', moored: 118, landing: { at: [4074, 2640], what: 'the wharf\'s ladders', when: 'any tide' }, use: 'for Hollett\'s Harbour: the gap is 15.5 m wide. Not in a southerly gale' },
  head: { n: 'J', name: 'under New Scotland\'s headland', region: 'STE', at: [4300, -860], takes: 'y58', landing: { at: [4586, -802], what: 'the cove\'s wharf', when: 'any tide' }, use: 'in easterly wind, when the quay is taken' },
};

/* ---------------------------------------------------------------- none, and why */
const NONE = {
  NMC: 'the wharf where people work. The three places at its small float belong to people of the creek; a visitor may use the unloading place when nobody lands fish',
  STP: 'its quiet is its worth; and with 1.8 m at the lowest tide it is too shoal',
  RIC: 'every metre of the wharf is the player\'s own to fill. Later a friend may lie at his float, by his leave',
  EAW: 'no shore and no shelter, 1.8 m at the lowest tide',
  SOW: 'open sea: nothing to hide behind when it blows',
  WSR: 'a river of 20 to 30 m, full of mussel lines, and bridges no mast passes. A trip in the tender from the city\'s marina instead',
  NSG: 'a cliff over deep water. Its guests lie in the harbour below',
  SNK: 'an anchorage in fair weather, and an island nobody owns. A buoy would turn a thing you find into a thing you book',
  STW: 'the road between the harbours. An anchorage under the home shore, no buoys',
  STE: 'open sea; you pass through. One anchorage at its east end, under New Scotland\'s headland',
  SMO: 'fog, bells and no landing',
  BNK: 'no land in it at all',
  IRB: 'one bare rock that belongs to the birds',
  DRL: 'the sea goes out, and that is all of it. Under Port Harding\'s great tide the channel keeps 0.4 m, so a dory sits on the mud and nothing larger should stay. Boats for Port Harding cross on the flood and do not stop',
  FRE: 'two anchorages, and an empty shore that is meant to be empty. Kingsbridge is next door',
};
/* if more are wanted: what fits next, in this order, and its price */
const NEXT = [
  ['Twelve berths more at East Point', 'the bend of the long breakwater, 60 by 40 m', 'it takes a corner of the water where the trawlers turn, and guests walk 800 m to the street'],
  ['Sixteen berths more at Kingsbridge', 'in water its artist keeps free: 31 in all, six of them for boats of 25 m', 'some 3,200 m³ to dig, and three new floats take the place of the first row'],
  ['Twelve berths more at New Scotland', 'behind the breakwater, 60 by 40 m, nothing to dig', 'its edge lies 29 m from the middle of the ferry\'s way'],
  ['A small marina at Martin Islands', 'a third of the harbour, 60 by 40 m, nothing to dig', 'a row of lamps where the dark between the houses is meant. We advise against it'],
];

/* ---------------------------------------------------------------- four rounds over one season of 28 days. A stop: [place, berth, nights, what for], or [anchorage, nights, what for], or ['at', [x, y], where: what for] for some hours.
   'night' at the end: the leg to it is longer than a day's light, and she sails part of it in the dark */
const ROUNDS = [
  { id: 'weekend', name: 'The weekend sailor', boat: 'sloop', home: 'CTY', when: 'High Summer and the first half of the Turn', who: 'someone who works in the city all week, with a slip in the small marina. Out on Saturday morning, back on Sunday evening, four weekends, four places. By the end she has seen everything a sail of a quarter of an hour can reach',
    trips: [['The first weekend', ['CTY', 'small'], [['HBM', 'one', 1, 'the calm corner, and the ferry\'s lights going by']]], ['The second', ['CTY', 'small'], [['CUM', 'slips', 1, 'the bar on the water, and a round of golf']]], ['The third', ['CTY', 'small'], [['EPT', 'side', 1, 'the dawn sale, then the lighthouse']]], ['The fourth, if it is calm', ['CTY', 'small'], [['cove', 1, 'at anchor under an island nobody owns, with seals on the ledge']]]] },
  { id: 'couple', name: 'The retired couple', boat: 'lobster', home: 'CUM', when: 'High Summer', who: 'two people with a cottage by the golf course, all the time in the world, and an old lobster boat with two bunks and a stove. They stay where they like it',
    trips: [['One long round', ['CUM', 'slips'], [['CTY', 'small', 3, 'the market, dinner at the hotel'], ['SAN', 'one', 4, 'the lagoon, swimming, the hay on the hills'], ['NSC', 'middle', 5, 'the tram, the tea room, the long walk to the cliff'], ['EPT', 'float', 2, 'breakfast with the crews'], ['CUM', 'slips', 3, 'letters, laundry, the garden'], ['KNG', 'behind', 4, 'the steam engine on Friday, the band in the park on Saturday'], ['RIV', 'one', 3, 'bread, cheese, and somebody to talk French with'], ['GTD', 'stage', 2, 'to see the sea go away'], ['RIP', 'one', 1, 'to wait for slack water in the narrows']]]] },
  { id: 'charter', name: 'The charter boat', boat: 'fisher', home: 'CTY', when: 'High Summer and the Turn, the same week four times', who: 'a skipper, a mate and two to four guests. She has three bunks, so the guests sleep ashore, or two of them aboard',
    trips: [['Monday, the big fish', ['CTY', 'great'], [['at', [3560, 460], 'the west edge of the Banks: tuna to fish for, and whales to watch']]], ['Wednesday, the seals and the inn', ['CTY', 'great'], [['at', [1260, -720], 'off Governors Island: seals on the ledge, watched from the boat; lunch at anchor'], ['CUM', 'guests', 1, 'dinner and a bed at the inn']]], ['Saturday, how fish is sold', ['CTY', 'great'], [['EPT', 'side', 1, 'the café at half past four and the dawn sale']]]] },
  { id: 'yacht', name: 'The large yacht', boat: 'y104', home: 'NSC', when: 'High Summer', who: 'a private yacht of 104 m with her crew, two tenders and people who do not look at prices. Her home is New Scotland\'s quay. Yachts of 58 and 78 m can do the same round and find more places to lie',
    trips: [['One long round', ['NSC', 'quay'], [['home', 1, 'at anchor until the liner has left'], ['CTY', 'mole', 6, 'the city from its best berth'], ['gov', 1, 'an island nobody owns'], ['timber', 3, 'by tender to Port St. Aubin, and with the tide to Port Harding'], ['KNG', 'pier', 5, 'the grain ships by night, the Saturday market'], ['bar', 2, 'the lagoon by tender', 'night'], ['gap', 1, 'the village behind the crack in the cliff'], ['NSC', 'quay', 9, 'her own quay, and the yard']]]] },
];
module.exports = { BOATS, LARGE, SIZES, TRIP, PLACES, ROADS, NONE, NEXT, ROUNDS };
