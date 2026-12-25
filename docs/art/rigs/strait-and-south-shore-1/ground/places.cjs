'use strict';
/* places.cjs: the whole plan as data. Everything else in this folder (soundings, pictures, lists, checks, sheets) reads this one file.
   Positions are metres in the shared frame of docs/architecture/world-frame.md: x east, y north, Nine Mile Creek's middle at (0, 0).
   Heights are metres about mean sea; the tide goes 2.2 up and 2.2 down. Every id and every name is a proposal until the game side takes it in. */
const P = module.exports = {};
P.DEPTH = .643; P.UP = .766;                             // the map is 32 px a metre both ways; only what is drawn on it is squashed: a house 5 m deep covers 3.2 m of map
P.TIDE = { high: 2.2, low: -2.2, pictures: 1.1 };

/* ------------------------------------------------------------ the regions, where the world chart has them */
P.regions = {
  stw: { id: 'region.strait_west', name: 'Strait West', rect: [2280, 60, 3520, 1100], chart: 'STW' },
  ste: { id: 'region.strait_east', name: 'Strait East', rect: [3320, -1180, 4360, 60], chart: 'STE' },
  bbk: { id: 'region.bell_bank', name: 'Bell Bank', rect: [1900, -1480, 3320, -460], chart: 'SMO', once: 'region.smother in the East Point papers' },
  bps: { id: 'region.burnt_point_shore', name: 'Burnt Point Shore', rect: [380, -2000, 2280, -1480], chart: 'SSH' },
};
/* a door is a whole shared edge; the neighbour's bed at the edge is the authority where the neighbour stands or is drawn. 'will meet ours': the neighbour grows along this edge later (New Scotland, north and east into a
   city, settled 25 December 2026) and takes our bed as it stands in seams.json; until then the side is open sea and turns a boat back like the stretch north of it */
P.doors = [
  ['stw', 'w', 60, 498, 'region.harbour_mouth', 'sea', 'drawn'], ['stw', 's', 2280, 2860, 'region.east_point', 'sea', 'drawn'], ['stw', 's', 3320, 3520, 'ste', 'sea', 'ours'],
  ['stw', 'n', 2280, 3320, 'region.martin_islands', 'sea', 'chart only', 'drawn since on a branch of its own (its commit 05d51f33, 25 December 2026): its south edge meets ours to within 1.5 cm'], ['stw', 'n', 3320, 3520, 'region.gannet_head', 'sea', 'chart only'], ['stw', 'e', 60, 1100, 'region.the_banks', 'sea', 'chart only'],
  ['ste', 'n', 3520, 4360, 'region.the_banks', 'sea', 'chart only'], ['ste', 'e', -1180, -652, 'region.new_scotland', 'sea', 'drawn'], ['ste', 'e', -652, -92, 'region.new_scotland', 'sea', 'will meet ours'], ['ste', 'w', -1180, -460, 'bbk', 'sea', 'ours'],
  ['bbk', 'w', -1480, -460, 'region.shag_rocks', 'sea', 'chart only'], ['bbk', 's', 1900, 2280, 'bps', 'sea', 'ours'], ['bbk', 'n', 1900, 2860, 'region.east_point', 'shut: cliffs, no landing', 'drawn'],
  ['bps', 'n', 380, 1900, 'region.shag_rocks', 'sea', 'chart only'],
];

/* water of ours that a neighbour may build into: nothing of ours stands there, and the ships' ways keep off it. East Point may get a cargo pier; its north side must not stand farther north than y 75, so that the largest ship,
   110 m long and 17.4 m wide, lies alongside inside this box */
P.kept = [{ id: 'kept.east_point_pier', for: 'region.east_point', at: [2711, 72], box: [2641, 60, 2781, 95], pierNorthAtMost: 75, ship: { long: 110, wide: 17.4, needs: 7.5 }, what: 'water kept free for a cargo pier that East Point may build, and for one ship along its north side' }];
/* the edges: on a marked way (quiet: metres each side of its middle) and on the waiting ground no sign is given. The gap behind East Point is shut by its own ground; a race sets a boat back from `race` metres before it */
P.edge = { quiet: 45, race: 8, gap: [2860, -460, 3320, 60] };

/* ------------------------------------------------------------ the lane: decided, 2,654 m, bent round East Point */
P.lane = { id: 'lane.strait', pts: [[2280, 179], [2400, 179], [3380, 90], [3401.6, 60], [4180, -1022], [4360, -1022]], metres: 2654, half: 45,
  keep: 'two ways, one each side of the middle, passing port side to port side. The middle of each way lies 12 m off at both doors, where the neighbours set it, and 26 m off between metre 250 and metre 2450, so that a ferry of 15 m beam clears a buoy that stands in the middle' };
P.lane.off = d => { const s = (a, b, v) => { v = Math.max(0, Math.min(1, (v - a) / (b - a))); return v * v * (3 - 2 * v); }; return 12 + 14 * s(80, 250, d) * s(2580, 2450, d); };

/* who sails it, and how fast (metres a real second at cruise), and how many metres of sea the screen shows from top to bottom */
P.boats = { tanker: { v: 1.82, view: 160, draught: 6.5 }, packet: { v: 2.22, view: 90, draught: 5 }, longliner: { v: 2.44, view: 40, draught: 2.9 }, cape: { v: 2.94, view: 24, draught: 1.4 }, skiff: { v: 2.9, view: 18.5, draught: .55 }, dory: { v: 2.03, view: 14, draught: .3 } };

/* ------------------------------------------------------------ the marks. side: what a skipper keeps it on, coming home from the landfall bell to the Harbour Mouth.
   One rule for the whole crossing: going home, red cones are on your right hand and green cans on your left. At the landfall bell the two ports' buoys meet:
   from there New Scotland's own colours count. kind: fairway (red and white, stands in the middle), cone (red), can (green), bell, whistle, perch.
   A light has a colour and a beat: [seconds on, seconds off, ...], one round. No two lights that can be seen from one place are alike;
   `text` is the way the game's own reader of lights takes it (Fl 1 second on, LFl 2, one round in so many seconds). */
P.marks = [
  { id: 'mark.stw_lane_1', name: 'lane buoy 1', kind: 'fairway', piece: 'lane_lit', at: [2728.6, 149.2], light: { colour: 'white', text: 'LFl W 10s', beat: [2, 8], say: 'one long white flash every 10 seconds', sees: 700 } },
  { id: 'mark.stw_gate_can', name: 'the far-end can', kind: 'can', piece: 'lane_can', at: [3017, 78], why: 'foul ground off the north side of East Point\'s far end' },
  { id: 'mark.stw_gate_cone', name: 'the far-end cone', kind: 'cone', piece: 'lane_cone', at: [3021, 169], why: 'the south edge of the waiting ground' },
  { id: 'mark.ste_wreck', name: 'the wreck buoy', kind: 'danger', piece: 'wreck_buoy', at: [3366, 14], why: 'the schooner on the bottom; her mast shows only at low water', light: null },
  { id: 'mark.stw_north_road', name: 'the north road buoy', kind: 'fairway', piece: 'lane_lit', at: [3508, 452], light: { colour: 'white', text: 'Fl+LFl W 8s', beat: [1, 1, 2, 4], say: 'white, a short flash and a long one, every 8 seconds', sees: 700 }, chart: 'bank_w' },
  { id: 'mark.ste_outside_road', name: 'the outside road buoy', kind: 'fairway', piece: 'lane_lit', at: [3418, -284], light: { colour: 'white', text: 'LFl W 10s', beat: [2, 8], say: 'one long white flash every 10 seconds', sees: 700 } },
  { id: 'mark.ste_lane_2', name: 'lane buoy 2, the rock buoy', kind: 'cone', piece: 'lane_lit_cone', at: [3614, -157], why: 'the bird rock', light: { colour: 'red', text: 'Fl(2) R 6s', beat: [1, 1, 1, 3], say: 'two red flashes every 6 seconds', sees: 600 }, moved: 'the chart has it in the middle of the lane; a red light belongs on a side mark, so it stands 46 m north-east of there, before the rock' },
  { id: 'mark.ste_rock_can', name: 'the can across from the rock', kind: 'can', piece: 'lane_can', at: [3539, -210], why: 'the far side of the rock\'s narrow place' },
  { id: 'mark.ste_whistle', name: 'the whistle buoy', kind: 'fairway', piece: 'lane_whistle', at: [3757.2, -434.4], sound: 'a low moan each time the swell lifts her' },
  { id: 'mark.ste_lane_3', name: 'lane buoy 3', kind: 'fairway', piece: 'lane_lit', at: [3938.3, -686], light: { colour: 'white', text: 'Fl+LFl W 8s', beat: [1, 1, 2, 4], say: 'white, a short flash and a long one, every 8 seconds', sees: 700 } },
  { id: 'mark.ste_landfall', name: 'the landfall bell', kind: 'fairway', piece: 'lane_bell', at: [4113.5, -929.5], sound: 'a slow bell, four clappers, no two strokes alike' },
  { id: 'mark.bbk_edge', name: 'the edge buoy', kind: 'fairway', piece: 'lane_whistle', at: [3230, -1016], sound: 'a short high whistle: here the fog begins' },
  { id: 'mark.bbk_cold_hole', name: 'the cold-hole whistle', kind: 'fairway', piece: 'lane_whistle', at: [2700, -1030], sound: 'two notes, low then high' },
  { id: 'mark.bbk_bell', name: 'Bell Bank\'s bell', kind: 'fairway', piece: 'bank_bell', at: [2140, -1010], sound: 'one deep note, and the sea decides when' },
  { id: 'mark.bps_perch', name: 'the perch', kind: 'perch', piece: 'perch', at: [1344, -1800], why: 'the ledge off Burnt Point\'s tip', keep: 'a spruce pole with its top left on. Keep it on your right hand going in' },
];
/* ------------------------------------------------------------ what stands, floats or lies there */
P.lightvessel = { id: 'ship.stw_light_vessel', at: [3420, 150], length: 35, swing: 8, head: 'into the wind; two anchors hold her so that she hardly moves', lies: 28.7,
  light: { colour: 'white', text: 'Fl(3) W 20s', beat: [1, 1, 1, 1, 1, 15], say: 'a slow turning lamp: three white flashes every 20 seconds', sees: 1400, heightM: 11 }, horn: 'two deep blasts every minute in fog', crew: 'six: the master, the mate, the lamp man, the engine man, the cook, and a deckhand who fishes over the stern', moved: 'ten metres from the chart\'s point, so that she lies clear of both ways at the bend' };
P.birdrock = { id: 'rock.ste_bird', at: [3667, -155], size: [38, 14], top: 13, sizeSays: 'on the map; she is 22 m deep, and depth is drawn at 0.643', why: 'the only dry thing in Strait East; gannets, kittiwakes, murres; white ledges' };
P.wreck = { id: 'wreck.ste_schooner', at: [3352, 30], lies: 'on her side, in 21 m', mast: { top: -.5, says: 'stands 1.7 m out at the lowest tide, is awash at half tide and gone at high water' } };
P.anchorage = { id: 'anchorage.stw_waiting', name: 'the waiting ground', at: [3120, 316], radius: 150, bed: -19.6, bottom: 'blue mud, good holding', for: 'ships that wait for their tide: the bar at the Martin Islands, the dry dock at New Scotland, the flats before Port Harding',
  ship: { id: 'ship.stw_sleeper', length: 88, lights: 'a white light forward and one aft, a lamp over the ladder; no bow wave, no smoke but the galley\'s' } };
P.danbuoys = [
  { id: 'gear.ste_long_string', at: [[3700, -640], [3738, -668], [3774, -699], [3808, -732], [3841, -768], [3872, -806]], what: 'a longline on the shell bottom: six flag buoys, one at each end with two flags' },
  { id: 'gear.bbk_nets', at: [[2360, -900], [2392, -906], [2424, -909], [2456, -910]], what: 'four flag buoys on a string of gill nets at the thin edge of the fog' },
];
/* where two waters meet: weed, foam, feathers, driftwood. They drift 15 m either way with the tide */
P.driftlines = [
  { id: 'drift.stw_tide_line', pts: [[3064, 86], [3078, 118], [3086, 150], [3102, 200], [3110, 262], [3140, 330], [3150, 410]], what: 'the tide line: green water meets blue; weed, feathers, a log, a lost hatch board' },
  { id: 'drift.stw_sand_seam', pts: [[2560, 850], [2660, 866], [2770, 858], [2860, 880]], what: 'the seam on the sand run' },
  { id: 'drift.bbk_edge', pts: [[3190, -700], [3206, -780], [3196, -870], [3214, -950]], what: 'a line of weed along the foot of the fog' },
];
P.whales = [ { id: 'watch.ste_deep', at: [3800, -560], radius: 120, what: 'minke and humpback whales over the deepest water, High Summer and the Turn' }, { id: 'watch.stw_porpoise', at: [3080, 140], radius: 90, what: 'porpoise at the tide line, all year but for the ice' }, { id: 'watch.ste_seals', at: [3653, -160], radius: 22, what: 'seals on the rock\'s low ledge' } ];

/* ------------------------------------------------------------ where the roads part: at the light vessel. Ships sail rounds with many calls, so they turn here */
P.roads = [
  { id: 'road.harbour_mouth', to: 'the Harbour Mouth and the city', pts: [[3380, 90], [2400, 179], [2280, 179]], mark: 'mark.stw_lane_1', who: 'every ship, both ferries' },
  { id: 'road.new_scotland', to: 'New Scotland', pts: [[3380, 90], [3401.6, 60], [4180, -1022], [4360, -1022]], mark: 'mark.ste_lane_2', who: 'tankers, cargo ships, both ferries' },
  { id: 'road.north', to: 'the Banks, Gannet Head and Hollett\'s Harbour', pts: [[3380, 90], [3440, 230], [3520, 420], [3780, 790], [4000, 1100]], mark: 'mark.stw_north_road', who: 'cargo ships, draggers, longliners' },
  { id: 'road.outside', to: 'Port Harding and Port St. Aubin, by the deep water south of everything', pts: [[3401.6, 60], [3440, -200], [3330, -620], [2700, -1200], [2300, -1330], [1900, -1377]], mark: 'mark.ste_outside_road', who: 'cargo ships too deep for the bay' },
];
P.smallroads = [
  { id: 'road.sand_run', to: 'the Martin Islands', pts: [[2280, 179], [2400, 190], [2720, 640], [2790, 1100]], who: 'boats under 40 m' },
  { id: 'road.fog', to: 'home by Bell Bank', pts: [[4360, -1022], [3320, -1000], [2650, -1000], [2140, -980], [1900, -960]], who: 'boats that steer by ear' },
  { id: 'road.burnt_point', to: 'Burnt Point Shore', pts: [[2140, -980], [2000, -1200], [1900, -1420], [1560, -1545], [1338, -1590], [1336, -1690], [1350, -1762], [1354, -1802], [1343, -1828], [1312, -1834]], who: 'anything that floats in 1.7 m at the lowest tide' },
];

/* ------------------------------------------------------------ the fog on Bell Bank: a wall with a face, a thin edge and a lid */
P.fog = { id: 'fog.bell_bank', face: [[3180, -440], [3232, -560], [3246, -720], [3226, -880], [3244, -1016], [3262, -1180], [3236, -1330], [3190, -1500]], back: [[1880, -440], [1864, -700], [1890, -1000], [1850, -1250], [1880, -1500]], thickOver: 70, lid: 18,
  hours: [[0, .9], [5, 1], [9, 1], [12, .72], [14, .55], [17, .7], [20, .9], [24, .9]], say: 'thickest from five to nine in the morning, thinnest about two in the afternoon. A south-west wind feeds it; a north-west wind lifts it to a low grey lid; winter mornings turn it to smoke on the water',
  sight: 'thick: 18 m. thin: 60 m. in the face: 35 m' };

/* ============================================================ Burnt Point Shore: the landing. The land lies south of the water, so its own woods would hide it from the camera.
   So the cove hooks in behind a tongue of rock: the house, the slip and the burnt trunks stand on that tongue and look south across the cove, full face to the player. */
P.cove = { id: 'cove.bps', window: [1180, -1960, 1460, -1720], sayWidth: 'the pool is 33 to 36 m across, the way in 32 m, between the high-water lines',
  /* the high-water line, west to east: the outer shore, round the tip, back along the inside, round the pool, and out along the east shore */
  shore: [[1100, -1798], [1140, -1802], [1172, -1799], [1204, -1804], [1230, -1801], [1254, -1794], [1276, -1790], [1300, -1788], [1322, -1792], [1337, -1799], [1342, -1806], [1336, -1812], [1322, -1815], [1306, -1816], [1290, -1817], [1274, -1820], [1262, -1827], [1257, -1835], [1260, -1843], [1272, -1848], [1290, -1850], [1306, -1849], [1318, -1852], [1330, -1850], [1343, -1847], [1355, -1842], [1363, -1834], [1367, -1824], [1368, -1812], [1375, -1801], [1393, -1793], [1424, -1788], [1450, -1786], [1480, -1782], [1540, -1772], [1590, -1768]],
  tip: [1342, -1806], pool: [1312, -1833],
  /* the way in, dug by the brook when the sea stood lower */
  way: { pts: [[1332, -1560], [1336, -1690], [1350, -1762], [1354, -1802], [1343, -1828], [1312, -1834], [1288, -1834]], half: 6, bed: -4.4, side: 2.2 },
  brook: { id: 'brook.bps', pts: [[1320, -1851], [1325, -1870], [1335, -1892], [1327, -1916], [1312, -1940], [1310, -1962]], width: 2.6, z: [2.3, 2.9, 3.7, 4.4, 5, 5.5], says: 'brown as tea, and never dry' },
  slip: { id: 'slip.bps', head: [1296, -1812.5], foot: [1296, -1832], width: 3.4, top: 2.9, low: -2.5, says: 'spruce poles on a rock bed; any boat to 12 m may be winched up it, and a skiff finds water at its foot at the lowest tide' },
  mooring: { id: 'mooring.bps', at: [1322, -1833], bed: -4.4, takes: 'one boat to 14 m' },
  house: { id: 'lot.bps_keeper', what: 'the keeper\'s house: one and a half rooms, squared logs, one lit window', at: [1280, -1806.5], size: [7.2, 5.2], z: 3.6, door: [1281.4, -1806.5] },
  shed: { id: 'lot.bps_store', what: 'the boat shed: nets, oil, rope, dry wood', at: [1306.5, -1806], size: [4.6, 3.8], z: 3.4, door: [1306.5, -1806] },
  privy: { id: 'lot.bps_privy', what: 'the outhouse', at: [1269.4, -1803], size: [1.3, 1.3], z: 3.9, door: [1269.4, -1803] },
  paths: [
    { id: 'path.bps_slip', name: 'house to slip', width: 1.4, pts: [[1281.4, -1807.4], [1284, -1809.4], [1290, -1811], [1296, -1811.6]] },
    { id: 'path.bps_shed', name: 'slip to shed', width: 1.2, pts: [[1296, -1811.6], [1301, -1809.4], [1306.5, -1807]] },
    { id: 'path.bps_tip', name: 'out among the burnt trunks to the tip', width: .9, pts: [[1306.5, -1807], [1313, -1805.6], [1322, -1803.4], [1331, -1803.6], [1336.5, -1804.4]] },
    { id: 'path.bps_privy', name: 'to the outhouse', width: .8, pts: [[1281.4, -1807.4], [1275, -1807.6], [1269.4, -1804.2]] },
    { id: 'path.bps_water', name: 'round the head of the pool to the brook', width: .8, pts: [[1266, -1822], [1254.4, -1831], [1254.6, -1844], [1266, -1852.6], [1290, -1854.6], [1308, -1853.8], [1316.5, -1855.6]] },
  ],
  /* the wood road: a cart's two ruts, in under the trees and to its end */
  road: { id: 'road.bps_wood', name: 'the wood road', width: 2.6, pts: [[1284, -1811.6], [1274, -1812.2], [1264, -1813.6], [1252, -1816.6], [1238, -1821], [1224, -1827], [1212, -1834.6], [1206, -1842]], under: [1258, -1815], end: [1206, -1842], says: 'it goes in under the trees, bends twice, and stops at a spruce that stands in the middle of the ruts and is older than the road' },
  /* the point that was struck: lightning, long ago */
  burnt: { id: 'wood.bps_burnt', poly: [[1300, -1797], [1312, -1794], [1326, -1796], [1335, -1801], [1337, -1807], [1326, -1810], [1312, -1809.6], [1311, -1802]], says: 'old trunks, silver and black, moss to the knee, fireweed between them, young birch coming' },
  clearing: [[1262, -1800], [1276, -1794], [1300, -1792], [1320, -1796], [1336, -1801], [1341, -1806], [1336, -1812], [1300, -1816], [1274, -1820], [1262, -1827], [1258, -1821], [1259, -1810]],
};
/* the forest: everything south and west of the shore that is not the clearing. The wall steps up from the rock: wind-cropped spruce by the ledge, taller behind */
P.forest = { id: 'wood.bps_wall', from: 380, to: 2280, steps: [[3.2, 1.6], [6.5, 3.4], [11, 6.4], [17, 10.5], [26, 14.5]], say: 'metres behind the high-water line, height of the tallest tree allowed there' };
P.scenes = [];
