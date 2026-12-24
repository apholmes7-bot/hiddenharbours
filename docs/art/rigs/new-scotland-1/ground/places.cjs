'use strict';
/* NEW SCOTLAND, the plan as data. Region metres: x east, y north, centre (0, 0). Heights in metres about mean sea level.
   build.cjs makes the ground files and plan.json from this; the scenes, the pictures and the checks read the same numbers. */
const P = module.exports = {};
P.SIZE = [960, 560]; P.X0 = -480; P.Y1 = 280; P.PER = 2; P.RANGE = [-24, 24]; P.TIDE = 2.2; P.PICTURE_TIDE = 1.1;
P.setting = { word: 'New Scotland lies south-east of the home region, across a large ocean strait (the director, 2026-12-23).', means: ['home lies to the north-west, out of sight: no shore of home is drawn, and none is seen from the hill', 'the west edge is open ocean along its whole length, and every ship comes in from there', 'the crossing is a voyage of its own and is not in this region'] };
/* the shore at mean water, the land on its left hand going round; walls are steps, the rest is boulders and ledge */
P.coast = [[-358, 300], [-362, 250], [-357, 214], [-361, 182], [-360, 140], [-355.5, 112], [-358, 88], [-300, 88], [-297, 104], [-291, 118], [-290, 142], [-219, 142], [-212, 118], [-215, 96], [-209, 76], [-190, 71], [-168, 76], [-140, 73], [-112, 77], [-86, 72], [-60, 74], [-60, 5], [85, 5], [85, 0], [340, 0], [340, -60], [441, -60],
  [462, -66], [473, -92], [470, -132], [444, -160], [404, -176], [352, -186], [304, -201], [252, -224], [206, -252], [168, -300], [520, -300], [520, 300]];
P.quays = [ // true steps: a wall face from a to b, water on its right hand
  { id: 'wall.nsc_landing_west', a: [-60, 74], b: [-60, 5], top: 3.4 }, { id: 'wall.nsc_landing_south', a: [-60, 5], b: [85, 5], top: 3.4 }, { id: 'wall.nsc_quay_step', a: [85, 5], b: [85, 0], top: 3.4 },
  { id: 'wall.nsc_cargo_quay', a: [85, 0], b: [340, 0], top: 3.4 }, { id: 'wall.nsc_yard_west', a: [340, 0], b: [340, -60], top: 3.4 }, { id: 'wall.nsc_yard_south', a: [340, -60], b: [441, -60], top: 3.4 }, { id: 'wall.nsc_cove_wharf', a: [-290, 142], b: [-219, 142], top: 3.4 }];
/* offshore: metres from the shore, bed */
P.steepTo = [[0, 0], [3, -1.6], [7, -3.6], [13, -6.4], [22, -10], [36, -13], [60, -15.5], [95, -18.2], [130, -20], [9999, -20]];
P.headland = { poly: [[-358, 300], [-362, 250], [-357, 214], [-361, 182], [-360, 140], [-355.5, 112], [-358, 88], [-300, 88], [-300, 128], [-304, 170], [-296, 215], [-300, 300]], top: 12, cliffs: [[[-358, 88], [-300, 88]], [[-358, 300], [-358, 88]]] };
P.breakwater = { id: 'breakwater.nsc', pts: [[-352, 88], [-351, 50], [-348, 14], [-345, -18]], crest: 4.5, half: 3, side: 1.35, what: 'granite armour; its head carries a light; closed in a blow' };
P.ledges = { id: 'shoal.nsc_ledges', at: [-330, -190], across: 40, top: -1.0, what: 'awash at half tide, hidden at high: the teeth', buoy: [-326, -158] };
/* water kept or made deep. bed: at or below, in metres */
P.fairway = { y: [-125, -55], x: [-480, -70], bed: -10.4 };
P.circle = { at: [40, -135], r: 110, bed: -10.4 };
P.quayBerth = { box: [85, 340, -36, 0], bed: -10.4 };
P.dredges = [ // polygons, dredged to bed with a side of 1 in 2.5 outside
  { id: 'dredge.nsc_ferry_pocket', poly: [[-196, 27], [-60, 27], [-60, 53], [-196, 53]], bed: -10.4 },
  { id: 'dredge.nsc_quay_berth', poly: [[85, -40], [340, -40], [340, 0], [85, 0]], bed: -10.4 },
  { id: 'dredge.nsc_quay_way', poly: [[60, -150], [180, -110], [336, -52], [336, -30], [85, -20], [40, -60]], bed: -10.4 },
  { id: 'dredge.nsc_dock_way', poly: [[250, -80], [340, -52], [340, -22], [250, -10]], bed: -10.4 },
  { id: 'dredge.nsc_cove', poly: [[-284, 60], [-221, 60], [-221, 137], [-284, 137]], bed: -5.2, side: 1.6 }];
/* the ferry: hull x -158 to -100 at y 40. In from the west on y -90, round the breakwater's head in two bends of 100 m, 130 m north, then straight in */
const R = 100, th = Math.acos(1 - 130 / (2 * R)), sx = R * Math.sin(th), way = [], xe = -190; way.push([-480, -90], [xe - 2 * sx, -90]);
for (let i = 1; i <= 16; i++) { const a = th * i / 16; way.push([xe - 2 * sx + R * Math.sin(a), -90 + R * (1 - Math.cos(a))]); }
for (let i = 15; i >= 0; i--) { const a = th * i / 16; way.push([xe - R * Math.sin(a), 40 - R * (1 - Math.cos(a))]); } way.push([-129, 40]);
P.ferry = { id: 'berth.nsc_ferry', hull: { x: [-158, -100], y: 40, length: 58, overRamps: 64.34, beam: 15 }, way: way.map(p => p.map(v => +v.toFixed(3))), wayWidth: 50, radius: R, pocket: [-180, -100, 27.5, 52.5],
  hinge: { x: -60, y: 40, z: 3.4 }, bridge: { length: 37, x: [-97, -60], lane: 6.8, foot: 1.5, footSide: 'south' }, kit: { from: 'docs/art/rigs/harbour-mouth-1/terminal/terminal-kit.json, commit 880bb24ced024087a5f45c5c241cd4f19a949424', hinge: [-60, 40], rule: 'the kit\'s frame: region point = (-60, 40) + (x, y). Only the foot way turns to the south side. The lanes, the booth, the way off, the fender wall and the dolphins keep the kit\'s own sides: turned over with the rest, vehicles would come ashore on the left' }, ramp: { toeAboveWater: 1.055, fromMiddle: 32.17, width: 6.8 }, deckAboveWater: 1.5, bed: -10.2,
  lanes: { cars: 6, carLane: [3, 42], carBox: [-24, 18, 45, 63], trucks: 1, truckLane: [3.5, 50], truckBox: [-24, 26, 41.5, 45], stopLine: -24, run: 'west to the bridge; vehicles leaving her keep south of the lanes and turn up at x 64.6, outside the way in' }, sisters: 'two sister ships, one leaving each shore every morning; one sleeps here every night, comes in towards evening and leaves in the morning, and the two are never here together: one berth', dropOff: [-13, 9, 84, 97], arrivals: [{ id: 'ferry', at: [-46, 33], what: 'where the foot way comes ashore, south side of the bridge' }],
  sides: 'She does not turn: her stern lies to the land here, so the walkers\' stair in her port casing is on the south side, and so is the foot way.' };
P.quay = { id: 'quay.nsc_cargo', face: { y: 0, x: [90, 315] }, length: 225, top: 3.4, bed: -10.4, berths: [{ id: 'berth.nsc_cargo_west', x: [92, 202], length: 110 }, { id: 'berth.nsc_cargo_east', x: [212, 302], length: 90 }], cranes: { track: [[96, -0], [312, 0]], y: [3, 13.5], at: [150, 262] }, sheds: 3,
  out: ['granite blocks and kerbs', 'sawn spruce', 'rope and warp'], in: ['salt fish and potatoes from home', 'fuel', 'flour and hardware'], trade: 'Granite, spruce and rope leave; home sends potatoes, salt fish, flour and hardware.' };
P.dock = { id: 'dock.nsc_dry', inside: [345, 416, -47, -27], length: 70.8, width: 19.8, floor: -5.8, gate: 'west', keelBlocks: 2.3, sill: -5.8, ground: 3.4, takes: 'the coastal packet (5.0 m): she clears the blocks only near the top of the big tides' };
P.mole = null;
/* benches cut in the rock: level ground, a wall on the south side */
P.benches = [
  { id: 'terrace.nsc_lower', poly: [[-54, 146], [104, 146], [104, 196], [-54, 196]], z: 9, foot: 4, wall: [[-54, 146], [104, 146]] },
  { id: 'terrace.nsc_upper', poly: [[-54, 196], [104, 196], [104, 242], [-54, 242]], z: 14, foot: 9, wall: [[-54, 196], [104, 196]] },
  { id: 'court.nsc_street_head', poly: [[18, 228], [62, 228], [62, 256], [18, 256]], z: 16, foot: 14.5, wall: [[18, 228], [62, 228]] },
  { id: 'shelf.nsc_step_1w', shelf: 1, poly: [[21, 126], [36, 126], [36, 146], [21, 146]], z: 7, foot: 4, wall: [[21, 126], [36, 126]] },
  { id: 'shelf.nsc_step_1e', shelf: 1, poly: [[44, 126], [60, 126], [60, 146], [44, 146]], z: 7, foot: 4, wall: [[44, 126], [60, 126]] },
  { id: 'shelf.nsc_step_2w', shelf: 1, poly: [[21, 176], [36, 176], [36, 196], [21, 196]], z: 12, foot: 9, wall: [[21, 176], [36, 176]] },
  { id: 'shelf.nsc_step_2e', shelf: 1, poly: [[44, 176], [60, 176], [60, 196], [44, 196]], z: 12, foot: 9, wall: [[44, 176], [60, 176]] },
  { id: 'shelf.nsc_market', poly: [[106, 108], [156, 108], [156, 140], [106, 140]], z: 4.4 },
  { id: 'shelf.nsc_rope', poly: [[208, 142], [292, 142], [292, 164], [208, 164]], z: 6, wall: [[208, 142], [292, 142]], foot: 4.5 }];
/* granite bluffs: natural steps that face the player */
P.bluffs = [
  { id: 'bluff.nsc_shore_road', line: [[-196, 118], [-168, 121], [-132, 117], [-100, 121], [-66, 118]], foot: 4.6, top: 9.1 },
  { id: 'bluff.nsc_hill', line: [[118, 226], [140, 229], [168, 227], [186, 231]], foot: 13.5, top: 18.5 },
  { id: 'bluff.nsc_rope', line: [[204, 176], [232, 179], [262, 176], [300, 180]], foot: 6.4, top: 10.4 },
  { id: 'bluff.nsc_east', line: [[338, 126], [372, 122], [404, 126]], foot: 5.4, top: 9.4 }];
/* outcrops: the bedrock left standing in yards and heath, a step of one to three metres that faces the player and runs back level behind. line, height */
P.outcrops = [[[-51, 131], [-42, 134], [-31, 132], 2.2], [[-10, 133], [2, 136], [15, 133], 2.4], [[66, 133], [78, 136], [92, 134], 2.2], [[-46, 173], [-34, 177], [-18, 174], 2.6], [[-4, 180], [8, 182], [19, 179], 2.2], [[63, 178], [78, 181], [97, 177], 2.8], [[-50, 222], [-36, 226], [-22, 223], 3], [[-10, 224], [2, 228], [14, 225], 2.8], [[66, 222], [80, 226], [100, 222], 3],
  [[28, 73], [40, 76], [55, 74], 2.0], [[-178, 156], [-160, 160], [-140, 157], 3], [[-104, 158], [-88, 162], [-72, 158], 2.8], [[-196, 196], [-180, 200], [-166, 196], 3], [[-94, 204], [-80, 208], [-68, 204], 3], [[-346, 146], [-336, 149], [-324, 146], 2.2], [[-268, 184], [-254, 188], [-240, 185], 2.6], [[116, 142], [134, 146], [154, 143], 2.6], [[160, 128], [176, 132], [194, 128], 2.6], [[306, 122], [318, 126], [332, 122], 2.6], [[352, 152], [370, 156], [390, 152], 3], [[112, 168], [128, 172], [150, 169], 3], [[166, 186], [184, 190], [202, 186], 3]].map((o, i) => ({ id: 'outcrop.nsc_' + (i + 1), line: o.slice(0, 3), h: o[3] }));
P.islands = [{ id: 'island.nsc_landing', poly: [[24, 67], [57, 67], [57, 93], [24, 93]], what: 'bedrock left standing between the way in and the way off' }];
P.hill = { id: 'hill.nsc', at: [150, 250], top: 22, r: [10, 34], at0: 14, what: 'a bench, the storm mast, and over the roofs the open ocean she came across; home is too far off to be seen' };
P.roads = [
  { id: 'road.nsc.shore', name: 'the shore road', cls: 'route', surface: 'asphalt', width: 5.8, pts: [[-252, 160], [-222, 149], [-207, 141], [-207, 124], [-191, 106.5], [-170, 100], [-60, 100], [320, 100], [372, 98], [420, 86], [452, 74], [480, 70]], z: [5, 5, 4.6, 4.4, 4.2, 4, 4, 4, 4.6, 5.4, 6, 6] },
  { id: 'road.nsc.main_street', name: 'Main Street', cls: 'town', surface: 'setts', width: 5, pts: [[40, 100], [40, 226]], z: [4, 16], grade: 0.1, steps: 'a stair and a handrail on the east side; lorries stay below' },
  { id: 'road.nsc.landing', name: 'the way off the ferry', cls: 'route', surface: 'asphalt', width: 6, pts: [[-60, 39], [-40, 36.6], [-28, 35.5], [46, 35.5], [54, 37.2], [60, 42], [63.8, 49], [64.6, 56], [64.6, 97]], on: 'the landing and quay ground' },
  { id: 'road.nsc.landing_in', name: 'the way to the lanes, past the booth', cls: 'route', surface: 'asphalt', width: 4.6, pts: [[60.6, 97], [60.6, 60], [59.4, 53.6], [55.6, 48.6], [50, 46], [44, 45.5], [32, 45.5]], on: 'the landing and quay ground' },
  { id: 'road.nsc.quay', name: 'the quay road', cls: 'route', surface: 'asphalt', width: 5.8, pts: [[204, 100], [204, 24]], on: 'the landing and quay ground' },
  { id: 'road.nsc.yard', name: 'the dock road', cls: 'route', surface: 'asphalt', width: 5, pts: [[362, 98], [362, 4], [362, -14]], z: [4.4, 3.4, 3.4] }];
P.lanes = [
  { id: 'lane.nsc_lower', name: 'the lower terrace', surface: 'setts', width: 3.6, pts: [[-50, 151], [102, 151]], z: 9 },
  { id: 'lane.nsc_upper', name: 'the upper terrace', surface: 'setts', width: 3.6, pts: [[-50, 201], [102, 201]], z: 14 },
  { id: 'lane.nsc_rope', name: 'Rope Walk', surface: 'gravel', width: 3.5, pts: [[212, 100], [212, 146], [288, 146]], z: [4, 6, 6] },
  { id: 'lane.nsc_light', name: 'the light\'s road', surface: 'gravel', width: 3, pts: [[-252, 160], [-272, 166], [-296, 172], [-318, 156], [-332, 138]], z: [5, 6.5, 10, 12, 12] }];
P.paths = [
  { id: 'path.nsc_lookout', name: 'to the whale look-out', width: 1.5, pts: [[-332, 138], [-342, 150], [-354, 160]] },
  { id: 'path.nsc_breakwater', name: 'the breakwater walk', width: 2, pts: [[-338, 124], [-345, 106], [-351, 94], [-351, 82], [-351, 50], [-348, 14], [-345, -14]] },
  { id: 'path.nsc_hill', name: 'the hill steps', width: 1.8, pts: [[52, 236], [92, 240], [116, 240], [132, 244], [148, 249]] },
  { id: 'path.nsc_quay_walk', name: 'the walk off the ferry', width: 3, pts: [[-60, 35], [-57.8, 34.4], [-57.8, 66.4], [-45, 66.6], [-32, 67], [-15.5, 74], [-15.5, 106]] },
  { id: 'path.nsc_harbour_walk', name: 'the dry way round, crossing no traffic', width: 2.4, pts: [[-57.8, 33], [-46, 31.4], [48, 31.2], [58, 33.6], [66, 40.6], [69.4, 50], [69.4, 97.4]] }];
P.ponds = [{ id: 'pond.nsc_heath', c: [-128, 206], r: [22, 13], surface: 9.8, bed: 8.4 }, { id: 'pond.nsc_east', c: [390, 196], r: [18, 11], surface: 8.6, bed: 7.3 }];
P.brook = { id: 'stream.nsc_brook', pts: [[400, 188], [420, 160], [436, 124], [444, 92], [447, 60], [452, 20], [456, -24], [458, -62]], z: [8.5, 7.4, 6, 4.6, 3.9, 3.2, 2.6, 1.4], half: .9, sea: [[458, -62], [446, -88], [420, -104], [396, -112]] };
{ /* it winds: the line above, a point every four metres, set to and fro */ const L = P.brook.pts, Z = P.brook.z, o = [], v = []; let s = 0; for (let i = 1; i < L.length; i++) { const [a, b] = [L[i - 1], L[i]], n = Math.hypot(b[0] - a[0], b[1] - a[1]), k = Math.round(n / 4); for (let j = i > 1 ? 1 : 0; j <= k; j++) { const t = j / k, d = s + n * t, e = Math.min(1, d / 12, (190 + 80 - d) / 14 > 0 ? (270 - d) / 14 : 0), q = (Math.sin(d / 8.5) * 2.8 + Math.sin(d / 3.7 + 1) * .9) * Math.max(0, e); o.push([+(a[0] + (b[0] - a[0]) * t - (b[1] - a[1]) / n * q).toFixed(2), +(a[1] + (b[1] - a[1]) * t + (b[0] - a[0]) / n * q).toFixed(2)]); v.push(+(Z[i - 1] + (Z[i] - Z[i - 1]) * t).toFixed(3)); } s += n; } P.brook.pts = o; P.brook.z = v; }
P.leading = [{ id: 'mark.nsc_lead_front', at: [395, -90], h: 9 }, { id: 'mark.nsc_lead_rear', at: [455, -90], h: 14 }];
P.light = { seen: 'the first thing a sailor sees: alone, before the town. Clear over open water from the south round by west to north-west; nothing on the headland stands between it and the strait', id: 'light.nsc', at: [-338, 130], h: 17, flash: 'two white flashes every ten seconds (proposed): her own, not used by any other light' };
P.lookout = { id: 'lookout.nsc_whales', at: [-357, 160], rail: [[-356.6, 152], [-356.6, 168]], window: [25, 14] };
P.woods = [
  { id: 'wood.nsc_headland', kind: 'spruce', poly: [[-340, 180], [-302, 190], [-306, 280], [-350, 280], [-350, 210]] }, { id: 'wood.nsc_west', kind: 'spruce', poly: [[-296, 196], [-240, 186], [-200, 190], [-172, 236], [-160, 280], [-306, 280]] },
  { id: 'wood.nsc_middle', kind: 'spruce', poly: [[-96, 226], [-60, 214], [-60, 262], [14, 262], [14, 280], [-150, 280], [-124, 238]] }, { id: 'wood.nsc_north', kind: 'spruce', poly: [[196, 232], [300, 200], [340, 180], [360, 222], [420, 210], [430, 150], [480, 140], [480, 280], [196, 280]] },
  { id: 'wood.nsc_east', kind: 'spruce', poly: [[464, 56], [480, 56], [480, -280], [320, -280], [250, -262], [276, -226], [330, -204], [404, -186], [452, -168], [478, -136], [478, -88], [466, -54]] }];
P.heaths = [{ id: 'heath.nsc_shore', poly: [[-206, 78], [-62, 77], [-62, 96], [-172, 96], [-196, 102]] }, { id: 'heath.nsc_west', poly: [[-196, 124], [-66, 122], [-60, 210], [-100, 226], [-176, 232], [-206, 186]] }, { id: 'heath.nsc_headland', poly: [[-354, 92], [-303, 92], [-304, 186], [-354, 200]] }, { id: 'heath.nsc_hill', poly: [[108, 232], [192, 234], [190, 276], [108, 276]] }, { id: 'heath.nsc_east', poly: [[330, 128], [424, 128], [420, 204], [360, 216], [320, 186]] }];
P.gardens = [{ id: 'garden.nsc_cove', poly: [[-236, 166], [-222, 164], [-220, 174], [-234, 176]] }, { id: 'garden.nsc_terrace', poly: [[-50, 176], [-38, 176], [-38, 186], [-50, 186]] }];
/* buildings. at: the middle of the front wall's foot. size: true metres, width and depth; the footprint on the map is width by depth x 0.643 (ADR 0042) */
const L = (id, what, x, y, w, d, z, o) => Object.assign({ id: 'lot.nsc_' + id, what, at: [x, y], size: [w, d], z, faces: 'S' }, o);
P.lots = [
  L('seafarers', 'the seafarers\' house: beds, a hot meal, a letter box', -46, 107, 14, 9, 4), L('outfitter', 'boots and oilskins', -31, 107, 8, 9, 4), L('lunch', 'the lunch counter, opened by somebody who came in on a ship', -18.5, 107, 9, 9, 4),
  L('baker', 'the baker', -6.5, 107, 7.6, 9, 4), L('grocer', 'the grocer', 14, 107, 11, 9, 4), L('bank', 'the savings bank on the corner', 29, 107, 10, 9.5, 4),
  L('chandler', 'the ship chandler', 51.5, 107, 10, 9.5, 4), L('post', 'the post office', 64, 107, 8.6, 9, 4), L('pilots', 'the pilots\' and customs office', 78, 107, 11, 9, 4), L('house_a', 'a house', 93, 107, 8, 8.5, 4),
  L('street_1w', 'a house on the climb, its foot stepped', 28.5, 130, 8.4, 8.5, 7, { stepped: 1 }), L('street_1e', 'the school over the street', 52, 130, 11, 9, 7, { stepped: 1 }),
  L('t1_a', 'a house', -45, 157, 8, 8.5, 9), L('t1_b', 'a house', -30, 157, 7.4, 8, 9), L('t1_c', 'net and sail loft', -9, 157, 11.4, 9, 9), L('t1_d', 'a house', 9, 157, 8.6, 8.5, 9), L('t1_e', 'the barber and a flat', 28.5, 157, 9, 9, 9),
  L('t1_f', 'a house', 52, 157, 9.4, 9, 9), L('t1_g', 'a house', 68, 157, 8, 8.5, 9), L('t1_h', 'a house', 90, 157, 8.6, 8.5, 9),
  L('street_2w', 'a house on the climb', 28.5, 180, 8, 8.5, 12, { stepped: 1 }), L('street_2e', 'a house on the climb', 51.5, 180, 8.4, 8.5, 12, { stepped: 1 }),
  L('t2_a', 'a house', -36, 207, 8, 8.5, 14), L('t2_b', 'a house', -14, 207, 8.6, 8.5, 14), L('t2_c', 'a house, the lending library in its front room', 27, 207, 9, 9, 14), L('t2_d', 'a house', 53, 207, 8.4, 8.5, 14), L('t2_e', 'a house, the nurse in its front room', 72, 207, 10, 9, 14),
  L('meeting', 'the meeting house at the street\'s head', 40, 238, 12, 14, 16),
  L('market', 'the market hall', 130, 117, 36, 16, 4.4, { door: [130, 116.4] }), L('ropeworks', 'the rope works', 250, 149, 72, 8, 6, { door: [222, 148.4] }),
  L('shed_1', 'the granite shed', 112, 44, 26, 14, 3.4), L('shed_2', 'the spruce shed', 158, 44, 30, 14, 3.4), L('shed_3', 'the transit shed', 244, 44, 30, 14, 3.4), L('coldstore', 'the cold store', 290, 44, 22, 14, 3.4),
  L('pumphouse', 'the dock\'s pump house', 428, -30, 9, 8, 3.4), L('yardshed', 'the yard\'s shop', 386, 6, 24, 12, 3.4),
  L('waiting', 'the waiting room and tickets', -45, 69, 18, 10, 3.4), L('booth', 'the lanes\' ticket booth', 39, 40.8, 3.2, 2.2, 3.4),
  L('cove_a', 'one of the oldest houses', -276, 158, 8, 7, 5.6), L('cove_b', 'one of the oldest houses', -262, 170, 7, 6.5, 6.6), L('cove_c', 'one of the oldest houses', -240, 178, 7.6, 7, 7), L('cove_d', 'one of the oldest houses', -222, 158, 7, 6.5, 5.6), L('cove_shed_a', 'a gear shed on the wharf', -282, 144, 5, 4, 3.5), L('cove_shed_b', 'a gear shed', -230, 144.5, 5.5, 4, 3.5),
  L('keeper', 'the keeper\'s house', -322, 132, 9, 7.5, 12), L('fog', 'the fog signal house', -348, 116, 5, 4, 12)];
/* seventeen mini regions, and the last 28 m of B1 and C1 */
P.cell = (c, r) => [-480 + (c - 1) * 120, 280 - 112 * ('ABCDE'.indexOf(r) + 1), -480 + c * 120, 280 - 112 * 'ABCDE'.indexOf(r)];
P.cells = ['A5', 'A6', 'B2', 'B3', 'B4', 'B5', 'B6', 'B7', 'B8', 'C2', 'C3', 'C4', 'C5', 'C6', 'C7', 'C8', 'D8'];
P.strips = { B1e: [-388, 56, -360, 168], C1e: [-388, -56, -360, 56] };
P.scenes = [
  { id: 'keyscene.nsc_ferry', name: 'the ferry landing', box: [-200, 80, 2, 96] }, { id: 'keyscene.nsc_main_street', name: 'Main Street', box: [10, 85, 96, 232] }, { id: 'keyscene.nsc_cargo_quay', name: 'the cargo quay', box: [88, 326, -24, 92] }, { id: 'keyscene.nsc_cove', name: 'the fishing cove', box: [-335, -186, 62, 176] },
  { id: 'keyscene.nsc_light', name: 'the light and the breakwater', box: [-388, -290, -30, 168] }, { id: 'keyscene.nsc_market', name: 'the market hall and the rope works', box: [90, 300, 104, 170] }, { id: 'keyscene.nsc_hill', name: 'the hill', box: [100, 210, 215, 278] }, { id: 'keyscene.nsc_dry_dock', name: 'the dry dock', box: [328, 440, -56, 60] }];
