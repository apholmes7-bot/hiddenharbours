'use strict';
/* world.cjs: the whole world as data, in the shared frame of docs/architecture/world-frame.md. One unit is one metre, x east, y north.
   Every picture, table and check in this folder is made from this one file. A region is a rectangle [x0, y0, x1, y1].

   state  built    a scene the game loads today
          drawn    pictures and ground on main, no scene yet
          ruled    decided by the director, not drawn
          other    another artist's: only its place is shown here
          offered  proposed by this chart
   doors  [side, from, to, the region beyond, by]: from and to are metres along the side (x on n and s, y on e and w).
          Each region states its own doors; checks/world.cjs looks for the partner on the same line. "The whole wall is a door", so a door
          is the whole shared edge; `by` says how it is passed: sea, foot (walked at low water), road; or shut, where the plan of the place
          beyond closes it and the game holds the boat. */

const BOATS = [
  /* metres a second at cruise, metres of draught, metres of range on one tank, the worst sea she is safe in (0 glass .. 7 storm), metres of sea seen top to bottom on the screen */
  { id: 'dory', name: 'dory, rowed', v: 2.03, draught: 0.3, range: null, sea: 4, view: 14 },
  { id: 'skiff', name: 'skiff', v: 2.90, draught: 0.55, range: 10690, sea: 5, view: 18.5 },
  { id: 'cape', name: 'Cape boat', v: 2.94, draught: 1.4, range: 15600, sea: 6, view: 24 },
  { id: 'lobster', name: 'lobster boat', v: 3.04, draught: 1.3, range: 16700, sea: 6, view: 23 },
  { id: 'longliner', name: 'longliner', v: 2.44, draught: 2.9, range: 19240, sea: 7, view: 40 },
  { id: 'packet', name: 'coastal packet', v: 2.22, draught: 5.0, range: 24140, sea: 7, view: 90 },
  { id: 'tanker', name: 'tanker', v: 1.82, draught: 6.5, range: 25150, sea: 7, view: 160 },
];
const TIDE = { high: 2.2, low: -2.2 }, DAY_MINUTES = 30;

const R = {};
const add = (id, o) => { R[id] = Object.assign({ id }, o); };

/* ---------------------------------------------------------------- the eight home areas and New Scotland, as they stand */
add('NMC', { n: 1, name: 'Nine Mile Creek', state: 'built', kind: 'both', rect: [-380, -280, 380, 280], cross: [[380, -200], [250, -60]],
  see: 'the working town, its wharf and its red shore', act: 'sell the catch, buy gear, take work', need: 'the first market and the road home', job: 'done',
  doors: [['w', -280, 80, 'RIC', 'road'], ['n', -380, 380, 'CUM', 'road'], ['e', -280, 60, 'STP', 'sea'], ['e', 60, 280, 'HBM', 'sea'], ['s', -380, 380, 'SOW', 'sea']] });
add('STP', { n: 2, name: 'St Peters Island', state: 'built', kind: 'both', rect: [380, -460, 1140, 60], cross: [[380, -200], [1140, -200]],
  see: 'the first island, its bar, its light', act: 'learn to dig, row and read the tide', need: 'where the game begins', job: 'done',
  doors: [['w', -460, -280, 'SOW', 'sea'], ['w', -280, 60, 'NMC', 'sea'], ['n', 380, 1140, 'HBM', 'sea'], ['e', -460, 60, 'EAW', 'sea'], ['s', 380, 1140, 'SNK', 'sea']] });
add('RIC', { n: 3, name: 'Rice Point', state: 'built', kind: 'both', rect: [-1140, -280, -380, 80], cross: [[-380, -240], [-1140, -240]],
  see: 'red cliffs, fields and a shore road', act: 'dig, walk the shore, drive the road', need: 'the south coast of home', job: 'done',
  doors: [['e', -280, 80, 'NMC', 'road'], ['s', -1140, -380, 'SOW', 'sea']] });
add('CUM', { n: 4, name: 'Cumberland', state: 'built', kind: 'land', rect: [-380, 280, 380, 840], cross: [[0, 280], [0, 840]],
  see: 'a village, a resort and a marina on the point', act: 'rest, guest work, small boats', need: 'the road north', job: 'done',
  doors: [['n', -380, 380, 'WSR', 'road'], ['e', 280, 498, 'HBM', 'sea'], ['e', 498, 840, 'CTY', 'sea'], ['s', -380, 380, 'NMC', 'road']] });
add('EAW', { n: 5, name: 'East Water', state: 'built', kind: 'water', rect: [1140, -460, 1900, 60], cross: [[1140, -200], [1900, -200]],
  see: 'the open east side of the bay', act: 'jig cod, set lobster gear', need: 'the first true fishing water', job: 'done', note: 'shown 40 m south of where it ships, as the Harbour Mouth papers ask',
  doors: [['w', -460, 60, 'STP', 'sea'], ['n', 1140, 1900, 'HBM', 'sea'], ['e', -460, 60, 'EPT', 'sea'], ['s', 1140, 1900, 'SNK', 'sea']] });
add('SOW', { n: 6, name: 'South Water', state: 'built', kind: 'water', rect: [-2020, -1480, 380, -280], cross: [[380, -500], [-2020, -700]],
  see: 'the deep of the bay, whales in summer', act: 'fish the edge, watch whales', need: 'the way west and the way south', job: 'done',
  doors: [['w', -1480, -980, 'DRL', 'sea'], ['w', -980, -280, 'FRE', 'sea'], ['n', -1140, -380, 'RIC', 'sea'], ['n', -380, 380, 'NMC', 'sea'], ['e', -1480, -460, 'SNK', 'sea'], ['e', -460, -280, 'STP', 'sea'], ['s', -2020, -1020, 'RIP', 'sea']] });
add('HBM', { n: 7, name: 'Harbour Mouth', state: 'drawn', kind: 'water', rect: [380, 60, 2280, 498], cross: [[2280, 179], [1330, 183], [780, 498]],
  see: 'two lights, the buoyed way in, all the city\'s ships', act: 'pilot in, meet ships, fish the edges', need: 'every road by sea to the city', job: 'pictures and ground done, scene to build',
  doors: [['w', 60, 280, 'NMC', 'sea'], ['w', 280, 498, 'CUM', 'sea'], ['n', 380, 1660, 'CTY', 'sea'], ['e', 60, 498, 'STW', 'sea'], ['s', 380, 1140, 'STP', 'sea'], ['s', 1140, 1900, 'EAW', 'sea'], ['s', 1900, 2280, 'EPT', 'sea']] });
add('WSR', { n: 8, name: 'West River', state: 'drawn', kind: 'both', rect: [-380, 840, 380, 1400], cross: [[380, 1150], [-380, 1310]],
  see: 'a winding tidal river between farms', act: 'oysters, river fishing, slow boats', need: 'the river road to the city', job: 'pictures and ground done, scene to build',
  doors: [['e', 840, 1218, 'CTY', 'sea'], ['s', -380, 380, 'CUM', 'road']] });
add('CTY', { n: 9, name: 'Finnigan\'s Landing', state: 'drawn', kind: 'both', rect: [380, 498, 1660, 1218], cross: [[780, 498], [900, 760]],
  see: 'the city, its quays and three rivers', act: 'the great market, the big yard', need: 'the late game\'s home port', job: 'plans done, scene to build',
  doors: [['w', 498, 840, 'CUM', 'sea'], ['w', 840, 1218, 'WSR', 'sea'], ['s', 380, 1660, 'HBM', 'sea']] });
add('NSC', { n: 10, name: 'New Scotland', state: 'drawn', kind: 'both', rect: [4360, -1212, 5320, -652], cross: [[4360, -1022], [4720, -900]],
  see: 'grey granite, dark spruce, cranes', act: 'cargo, the great ships\' yard', need: 'the far end of the strait', job: 'pictures and ground done, scene to build',
  doors: [['w', -1180, -652, 'STE', 'sea'], ['n', 4360, 5320, 'NSG', 'road']] });
add('EPT', { n: 11, name: 'East Point', state: 'other', kind: 'both', rect: [1900, -460, 2860, 60], cross: [[2420, 60], [2350, 46], [2260, 32], [2174, 22], [2118, -6], [2088, -50], [2080, -82], [2028, -116], [2016, -152], [2036, -184], [2080, -199], [2146, -200], [2204, -206], [2260, -210]],
  see: 'the fishing port', act: 'land big catches', need: 'the fleet\'s home', job: 'another artist draws it now', note: 'its rectangle, doors, land and soundings are its own artist\'s plan, copied in lib/eastpoint.json; its road runs on east into the rest of its island, which no one has drawn',
  doors: [['w', -460, 60, 'EAW', 'sea'], ['n', 1900, 2280, 'HBM', 'sea'], ['n', 2280, 2860, 'STW', 'sea'], ['s', 1900, 2860, 'SMO', 'shut']] });

/* ---------------------------------------------------------------- the waters between */
add('STW', { n: 12, name: 'Strait West', state: 'ruled', kind: 'water', rect: [2280, 60, 3520, 1100], cross: [[2280, 179], [2400, 179], [3380, 90], [3401.6, 60]],
  see: 'blue water, the light vessel, two ferries', act: 'keep a course, call at the light vessel', need: 'the first half of the strait', job: 'big (the first deep-water scene)', note: 'the decided size, lying on its side so that East Point fits under it',
  doors: [['w', 60, 498, 'HBM', 'sea'], ['n', 2280, 3320, 'SAN', 'sea'], ['n', 3320, 3520, 'IRB', 'sea'], ['e', 60, 1100, 'BNK', 'sea'], ['s', 2280, 2860, 'EPT', 'sea'], ['s', 3320, 3520, 'STE', 'sea']] });
add('STE', { n: 13, name: 'Strait East', state: 'ruled', kind: 'water', rect: [3320, -1180, 4360, 60], cross: [[3401.6, 60], [4180, -1022], [4360, -1022]],
  see: 'the long swell, the far light, granite rising', act: 'fish the drop, find the leading light', need: 'the second half of the strait', job: 'small once Strait West stands',
  doors: [['w', -1180, -460, 'SMO', 'sea'], ['n', 3320, 3520, 'STW', 'sea'], ['n', 3520, 4360, 'BNK', 'sea'], ['e', -1180, -652, 'NSC', 'sea'], ['e', -652, -92, 'NSG', 'sea']] });
add('SNK', { n: 14, name: 'Shag Rocks', was: 'The Sunkers', state: 'offered', kind: 'water', rect: [380, -1480, 1900, -460], cross: [[380, -640], [1330, -1480]],
  see: 'reefs that rise twice a day, seals, one green island', act: 'thread the gut, lift pots, land on Governors Island', need: 'joins the empty middle of the bay, Governors Island and the reef', job: 'big (the seabed is the scene)',
  doors: [['w', -1480, -460, 'SOW', 'sea'], ['n', 380, 1140, 'STP', 'sea'], ['n', 1140, 1900, 'EAW', 'sea'], ['e', -1480, -460, 'SMO', 'sea'], ['s', 380, 1900, 'SSH', 'sea']] });
add('SMO', { n: 15, name: 'Bell Bank', was: 'The Smother', state: 'offered', kind: 'water', rect: [1900, -1480, 3320, -460], cross: [[3320, -1000], [1900, -1000]],
  see: 'nothing; then a bell buoy, close', act: 'steer by ear, fish the cold hole', need: 'the fog that guards the south, and a blind short way home', job: 'small (one ground, much weather)',
  doors: [['w', -1480, -460, 'SNK', 'sea'], ['n', 1900, 2860, 'EPT', 'shut'], ['e', -1180, -460, 'STE', 'sea'], ['s', 1900, 2280, 'SSH', 'sea']] });
add('BNK', { n: 16, name: 'The Banks', state: 'offered', kind: 'water', rect: [3520, 60, 5460, 1100], cross: [[3520, 420], [4000, 1100]],
  see: 'a pale shoal in mid-ocean, a town of boats at night', act: 'work the bank, meet the fleet, watch whales on the edge', need: 'the offshore game; joins the deep edge', job: 'big (the fleet is the scene)',
  doors: [['w', 60, 1100, 'STW', 'sea'], ['n', 3520, 4720, 'IRB', 'sea'], ['s', 3520, 4360, 'STE', 'sea']] });
add('IRB', { n: 17, name: 'Gannet Head', was: 'Ironbound', state: 'offered', kind: 'water', rect: [3320, 1100, 4720, 2200], cross: [[4000, 1100], [4040, 2200]],
  see: 'one black rock, one light, ten thousand birds, ice in spring', act: 'land the keeper\'s stores, follow the leads through the ice', need: 'the road to Hollett\'s Harbour', job: 'big (the rock and the ice)',
  doors: [['w', 1100, 2200, 'SAN', 'sea'], ['n', 3640, 4440, 'OUT', 'sea'], ['s', 3320, 3520, 'STW', 'sea'], ['s', 3520, 4720, 'BNK', 'sea']] });
add('DRL', { n: 18, name: 'Cobb\'s Flats', was: 'The Drownded Lands', state: 'offered', kind: 'water', rect: [-3220, -1980, -2020, -980], cross: [[-2020, -1700], [-3220, -1560]],
  see: 'miles of brown flat, stumps of a drowned wood, old ribs', act: 'walk the sea floor, dig, beat the tide back', need: 'the outer bay of Port Harding', job: 'big (walked and sailed)',
  doors: [['w', -1820, -1260, 'GTD', 'sea'], ['n', -3220, -3060, 'KNG', 'foot'], ['n', -3060, -2020, 'FRE', 'sea'], ['e', -1980, -1480, 'RIP', 'sea'], ['e', -1480, -980, 'SOW', 'sea']] });
add('RIP', { n: 19, name: 'Fraser\'s Passage', was: 'The Rips', state: 'offered', kind: 'water', rect: [-2020, -2280, -1020, -1480], cross: [[-1300, -1480], [-1560, -1880], [-2020, -1720]],
  see: 'two headlands and a river of sea between them', act: 'wait in the eddy for slack water, then go through', need: 'the only deep way to Port Harding', job: 'big for the game (the current), small to draw',
  doors: [['w', -1980, -1480, 'DRL', 'sea'], ['n', -2020, -1020, 'SOW', 'sea']] });
add('FRE', { n: 20, name: 'Timber Bay', was: 'The Freshet', state: 'offered', kind: 'water', rect: [-3060, -980, -2020, 260], cross: [[-2020, -620], [-3060, 40]],
  see: 'brown river water meeting green sea along one line', act: 'take a pilot, dodge logs, net the run', need: 'the mouth of Port St. Aubin', job: 'small',
  doors: [['w', -160, 260, 'RIV', 'sea'], ['w', -980, -160, 'KNG', 'sea'], ['e', -980, -280, 'SOW', 'sea'], ['s', -3060, -2020, 'DRL', 'sea']] });

/* ---------------------------------------------------------------- the south shore and the four far ports */
add('SSH', { n: 21, name: 'Burnt Point Shore', was: 'The South Shore', state: 'offered', kind: 'both', rect: [380, -2000, 2280, -1480], cross: [[1330, -1480], [1330, -1760]],
  see: 'a black wall of forest behind white fog', act: 'land once, find the hermit\'s light, look at the end of the world', need: 'the southern border you can touch', job: 'small (one landing; the rest is a line on the chart)',
  doors: [['n', 380, 1900, 'SNK', 'sea'], ['n', 1900, 2280, 'SMO', 'sea']] });
add('SAN', { n: 22, name: 'Martin Islands', was: 'The Sand Islands', state: 'offered', kind: 'both', rect: [2280, 1100, 3320, 2300], cross: [[2800, 1100], [2800, 1732]],
  see: 'low green hills with red cliffs, on a string of sand', act: 'buy smoked fish, watch the seals, haul the boat up in a gale', need: 'the nearest far port', job: 'big',
  doors: [['e', 1100, 2200, 'IRB', 'sea'], ['s', 2280, 3320, 'STW', 'sea']] });
add('OUT', { n: 23, name: 'Hollett\'s Harbour', was: 'The Northern Outport', state: 'offered', kind: 'both', rect: [3640, 2200, 4440, 2760], cross: [[4040, 2200], [4040, 2452]],
  see: 'bare rock, bright small houses on legs', act: 'dry fish, find the way in through the ice', need: 'the farthest north', job: 'big',
  doors: [['s', 3640, 4440, 'IRB', 'sea']] });
add('GTD', { n: 24, name: 'Port Harding', was: 'The Great Tides', state: 'offered', kind: 'both', rect: [-4020, -1820, -3220, -1260], cross: [[-3220, -1560], [-3600, -1560]],
  see: 'a harbour with no water in it, twice a day', act: 'come on the flood, sit on the mud, leave on the next', need: 'the tide as a clock', job: 'big',
  doors: [['e', -1820, -1260, 'DRL', 'sea']] });
add('RIV', { n: 25, name: 'Port St. Aubin', was: 'The River Port', state: 'offered', kind: 'both', rect: [-4020, -160, -3060, 400], cross: [[-3060, 40], [-3480, 80]],
  see: 'grey quays, steep tin roofs, one silver spire', act: 'load timber, buy a small ship, walk the winter ice', need: 'the river\'s own trade: timber, cheese, a yard for wooden ships', job: 'big',
  doors: [['e', -160, 260, 'FRE', 'sea'], ['s', -4020, -3060, 'KNG', 'road']] });

/* ---------------------------------------------------------------- the two new cities. The director gave each a room to grow in; other artists draw them, and the rectangle inside the room is theirs to propose.
   Kingsbridge is shown with its whole room; New Scotland's city with the part north of the harbour that stands, for a rectangle cannot go round a corner. ROOMS holds the whole of both */
add('NSG', { n: 26, name: 'New Scotland, the city', city: true, state: 'offered', kind: 'both', rect: [4360, -652, 5640, -92], cross: [[4360, -330], [4640, -330]],
  see: 'granite streets, slips and steel hulls, warehouses in rows', act: 'order a big ship, sell to a city, load engines and stone', need: 'the east end of the cities\' trade', job: 'another artist draws it; only its room and its doors are set here',
  doors: [['w', -652, -92, 'STE', 'sea'], ['s', 4360, 5320, 'NSC', 'road']] });
add('KNG', { n: 27, name: 'Kingsbridge', city: true, state: 'offered', kind: 'both', rect: [-4340, -980, -3060, -160], cross: [[-3060, -570], [-3158, -570]],
  see: 'grain towers against the sky, long trains, two big ships at one quay', act: 'load grain for the other cities, send fish inland by rail', need: 'the west end of the cities\' trade, and the railway', job: 'another artist draws it; only its room, its doors and one berth are set here',
  doors: [['n', -4020, -3060, 'RIV', 'road'], ['e', -980, -160, 'FRE', 'sea'], ['s', -3220, -3060, 'DRL', 'foot']] });
const ROOMS = { NSG: [4360, -1212, 5640, -92], KNG: [-4340, -980, -3060, -160] };

/* ---------------------------------------------------------------- places cut, and what became of them */
const CUT = [
  ['West Water', 'the slot of the old plan lies on land and water other regions now hold'],
  ['the middle of the bay', 'empty miles; joined into Shag Rocks'],
  ['Governors Island as a region of its own', 'one small island; it stands inside Shag Rocks'],
  ['the Shipping Lanes as a region', 'a lane is a line of buoys on the chart, not a place to load'],
  ['the deep edge as a region', 'one side of the Banks'],
  ['the coast behind the home island', 'nothing to do there that the bay does not do better'],
  ['the sea east of New Scotland', 'the weather keeps it; it is the world\'s far wall'],
];
/* what the sea is on a fair day and on a hard one (0 glass .. 7 storm), for the regions the ways lead to */
const SEA = { EPT: [1, 4], STW: [2, 5], STE: [3, 6], SNK: [1, 4], SMO: [1, 3], BNK: [3, 7], IRB: [4, 7], DRL: [1, 3], RIP: [4, 6], FRE: [2, 4], SSH: [2, 5], SAN: [2, 5], OUT: [1, 3], GTD: [0, 2], RIV: [0, 2], KNG: [0, 2], NSC: [1, 3], NSG: [1, 3], SOW: [2, 5] };
/* which way leads there, how far along it the place itself stands (metres; null: the way's end), and the last stretch off that way, if it lies off it */
const BY = { EPT: ['strait', 128, [[2420, 60], [2350, 46], [2260, 32], [2174, 22], [2118, -6], [2088, -50], [2080, -82]]], STW: ['strait', 1104], STE: ['strait', 1790], SNK: ['south', 1050], SMO: ['fog', 2250], BNK: ['north', 1800], IRB: ['north', 2590], DRL: ['tides', 3900], RIP: ['tides', 2600], FRE: ['west', 3400], SSH: ['south', null], SAN: ['sand', null], OUT: ['north', null], GTD: ['tides', null], RIV: ['west', null], NSC: ['strait', null], KNG: ['grain', null] };
/* from the wharf at Nine Mile Creek to the Harbour Mouth's east door, where three of the ways begin */
const OUT_OF_HOME = [[300, -60], [440, 120], [1330, 183], [2280, 179]];
/* the outside road, for ships that draw too much for the home bay: round the far end of East Point's island, by Bell Bank, the sound south of the reefs and the deep of South Water */
const OUTSIDE = [[2280, 179], [2400, 179], [3380, 90], [3440, -200], [3330, -620], [2700, -1200], [2300, -1330], [1500, -1420], [380, -1400]];
const BIG_ROAD = { KNG: OUTSIDE.concat([[-1000, -980], [-1900, -450], [-2020, -400], [-2300, -405], [-2860, -560], [-2960, -570], [-3150, -570]]), SNK: OUTSIDE.slice(0, 8), SSH: OUTSIDE.slice(0, 8).concat([[1330, -1480], [1330, -1600]]), FRE: OUTSIDE.concat([[-1900, -700], [-2020, -620], [-2400, -300], [-2700, -60]]), RIV: OUTSIDE.concat([[-1900, -700], [-2020, -620], [-2400, -300], [-2700, -60], [-2940, 60], [-3060, 72], [-3480, 90]]), RIP: OUTSIDE.concat([[-1000, -1300], [-1300, -1480], [-1560, -1840]]), DRL: OUTSIDE.concat([[-1000, -1300], [-1300, -1480], [-1560, -1840], [-1760, -1905], [-1960, -1890], [-2120, -1800], [-2340, -1720], [-2560, -1640]]), GTD: OUTSIDE.concat([[-1000, -1300], [-1300, -1480], [-1560, -1840], [-1760, -1905], [-1960, -1890], [-2120, -1800], [-2340, -1720], [-2560, -1640], [-2820, -1600], [-3060, -1570], [-3230, -1560], [-3600, -1522]]) };
/* the strait's lane, decided: East Point's island lies across the straight line from the Harbour Mouth to New Scotland, so the lane goes round
   it. Metres, and minutes at the tanker's cruise. */
const LANE = { m: 2654, minutes: 24.3 };
module.exports = { ROOMS, LANE, OUTSIDE, SEA, BY, OUT_OF_HOME, BIG_ROAD, BOATS, TIDE, DAY_MINUTES, R, CUT };
