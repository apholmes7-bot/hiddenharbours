'use strict';
/* The lie of the land of the West River, 760 x 560 m, in its own ground metres: x -380..380 east, y -280..280 north, heights about
   mean sea. Everything else (the pictures of the ground, the plan, the scenes, the checks) reads this one file.
     LINE        the river's deepest line, sampled about every metre: { x, y, s, z }
     heightAt    the ground, texel by texel, built once by build()
     kindAt      what the ground is: one of KINDS, and how full it is (0..1)
   The seam rows are not drawn, they are given: Cumberland's row 0 (+6.00 throughout) and ground/seam-east.json. */
const X0 = -380, Y1 = 280, W = 1520, H = 1120, PM = 2;
const clamp = (v, a, b) => v < a ? a : v > b ? b : v, lerp = (a, b, t) => a + (b - a) * t, ss = (a, b, v) => { const t = clamp((v - a) / (b - a), 0, 1); return t * t * (3 - 2 * t); };
const hash = (a, b, s) => { let h = (Math.imul(a | 0, 374761393) + Math.imul(b | 0, 668265263) + Math.imul(s | 0, 1442695041)) | 0; h = Math.imul(h ^ (h >>> 13), 1274126177); return ((h ^ (h >>> 16)) >>> 0 & 0xffff) / 65536; };
const soft = (x, y, s) => { const i = Math.floor(x), j = Math.floor(y), f = (t) => t * t * (3 - 2 * t), u = f(x - i), v = f(y - j); return (hash(i, j, s) * (1 - u) + hash(i + 1, j, s) * u) * (1 - v) + (hash(i, j + 1, s) * (1 - u) + hash(i + 1, j + 1, s) * u) * v; };
/* patches that lie across the grid, never along it */
const patch = (x, y, s) => { const u = x * .765 + y * .644, v = y * .765 - x * .644; return .6 * soft(u, v, s) + .4 * soft(v * 1.9 + 5, u * 1.9, s + 31); };
/* a curve through the points, about one step to `step` metres */
const bend = (P, step = 1) => { const o = []; for (let i = 0; i + 1 < P.length; i++) { const a = P[Math.max(0, i - 1)], b = P[i], c = P[i + 1], d = P[Math.min(P.length - 1, i + 2)], n = Math.max(1, Math.round(Math.hypot(c[0] - b[0], c[1] - b[1]) / step));
  for (let k = 0; k < n; k++) { const t = k / n; o.push(b.map((_, m) => m < 2 ? .5 * (2 * b[m] + (c[m] - a[m]) * t + (2 * a[m] - 5 * b[m] + 4 * c[m] - d[m]) * t * t + (3 * b[m] - a[m] - 3 * c[m] + d[m]) * t * t * t) : lerp(b[m], c[m], t))); } } o.push(P[P.length - 1].slice()); return o; };
const segD = (px, py, a, b) => { const vx = b[0] - a[0], vy = b[1] - a[1], t = clamp(((px - a[0]) * vx + (py - a[1]) * vy) / (vx * vx + vy * vy || 1e-9), 0, 1); return [Math.hypot(px - a[0] - t * vx, py - a[1] - t * vy), t]; };
const lineD = (px, py, L) => { let b = 1e9, at = 0; for (let i = 0; i + 1 < L.length; i++) { const [d, t] = segD(px, py, L[i], L[i + 1]); if (d < b) { b = d; at = i + t; } } return [b, at]; };
const inPoly = (x, y, P) => { let c = false; for (let i = 0, j = P.length - 1; i < P.length; j = i++) if ((P[i][1] > y) !== (P[j][1] > y) && x < (P[j][0] - P[i][0]) * (y - P[i][1]) / (P[j][1] - P[i][1]) + P[i][0]) c = !c; return c; };
/* metres inside a closed outline (+) or outside it (-) */
const polyD = (x, y, P) => { let b = 1e9; for (let i = 0; i < P.length; i++) b = Math.min(b, segD(x, y, P[i], P[(i + 1) % P.length])[0]); return inPoly(x, y, P) ? b : -b; };
const table = (T) => (s) => { if (s <= T[0][0]) return T[0].slice(1); for (let i = 0; i + 1 < T.length; i++) if (s <= T[i + 1][0]) { const t = ss(T[i][0], T[i + 1][0], s); return T[i].slice(1).map((v, k) => lerp(v, T[i + 1][k + 1], t)); } return T[T.length - 1].slice(1); };

/* ==================================================================== THE RIVER */
const DEEP = [[380, -206, -4.9], [300, -206, -4.5], [250, -176, -4.4], [205, -130, -4.2], [120, -74, -3.9], [75, -94, -3.8], [35, -132, -3.7], [-60, -172, -3.5], [-150, -98, -3.4], [-213, -62, -3.4], [-280, -30, -3.1], [-302, 20, -3], [-242, 112, -2.8], [-262, 160, -2.7], [-380, 190, -2.605]];
const LINE = bend([[430, -206, -4.9], ...DEEP, [-440, 200, -2.605]]).filter(p => p[0] < 392 && p[0] > -392).map(([x, y, z]) => ({ x, y, z, s: 0 }));
for (let i = 1; i < LINE.length; i++) LINE[i].s = LINE[i - 1].s + Math.hypot(LINE[i].x - LINE[i - 1].x, LINE[i].y - LINE[i - 1].y);
{ let k = 0; while (LINE[k].x > 380) k++; const s0 = LINE[k].s; for (const p of LINE) p.s -= s0; }        // s is metres up the river from the seam
const sOf = (x, y) => { let b = 1e9, s = 0; for (const p of LINE) { const d = Math.hypot(p.x - x, p.y - y); if (d < b) { b = d; s = p.s; } } return s; };
const S = DEEP.map(([x, y]) => sOf(x, y)), SW = S[14];
/* metres from the deepest line to the top of the bank on the north side (the right going up, `r`) and the south (`l`), then half the width of the bottom at its
   full depth, how far out the channel's side runs up to the shelf, and the shelf's height. The three reaches are the brief's */
const SIZE = table([[S[0], 38.75, 48.75, 6, 12, -1.5], [S[0] + 45, 55, 56, 7, 14, -1.6], [S[1], 55, 59, 8, 15, -1.65], [S[2], 53, 60, 8, 15, -1.65], [S[3], 44, 50, 8, 14, -1.65], [S[4], 27, 51, 7, 13, -1.45], [S[5], 36, 47, 6, 13, -1.0],
  [S[6], 38, 38, 6, 12.6, -.77], [S[7], 35, 34, 6, 12.4, -.77], [S[8], 31, 31, 6, 12.2, -.77], [S[9], 27, 27, 5.6, 12, -.7], [S[10], 24, 25, 4.4, 10.5, -.4], [S[11], 21, 23, 3.8, 9.4, -.33], [S[12], 15, 17, 3.6, 7.6, -.33], [S[13], 12.4, 13, 3.4, 6.6, -.33], [SW, 8, 8, 3.2, 5.6, -.33]]);
/* where the bank is not a red bank: [x, y, radius] of graded shore on the north side; all of the south side is graded, for it looks north */
const SOFT = [[-50, -137, 34], [36, -86, 24], [64, -76, 14], [139, -52, 4], [-228, 116, 13], [-190, -68, 6], [-236, -40, 6], [-345, 205, 30], [-262, 172, 20], [-305, 190, 30], [84, -58, 12]];
const HARD_L = [[-268, 104, 18]];                                             // the west bank of the head looks east and may stand
const BARS = [[-118, -140, 13, 5, .28, -40], [6, -166, 12, 5, .22, 20], [-176, -100, 10, 4, .18, -30], [160, -134, 14, 5, -.55, -32], [196, -158, 12, 5, -.7, -40], [-250, -58, 9, 3.4, .3, -25], [-287, 44, 8, 3, .34, 60], [-255, 84, 7, 2.6, .3, 55], [340, -238, 16, 5, .1, 0], [62, -70, 10, 4, -.35, 40], [-96, -122, 9, 4, .12, -40]];
const REEF = [[52, -152, 11], [22, -170, 9], [-86, -186, 10], [-128, -146, 8], [128, -122, 10]];
const POOL = [[-290, 20, 8, 5, -3.5]];                                                       // the pool to fish, off the deepest line
const LEASE = { mussels: [[262, -168], [320, -190], [320, -168], [262, -146]], oysters: [[95, -104], [150, -114], [150, -134], [95, -121]] };
const BERTH = [113, -69, 127, -62.4];                                                         // 14 by 6 m and its fenders, before the pier's head

/* ==================================================================== BROOKS, PONDS AND THE MARSH */
const CREEK = { id: 'stream.wsr_marsh_creek', name: 'the marsh creek', pts: [[57, -113.5], [64, -122], [74, -136], [98, -152], [126, -156], [150, -166]], w: [8, 8, 7.6, 7.2, 6.6, 6], z: -.77 };
const GULLIES = [[[74, -136], [66, -152], [58, -170]], [[98, -152], [104, -172], [98, -194]], [[126, -156], [136, -176], [130, -200]], [[112, -154], [120, -140], [134, -139]], [[86, -146], [98, -136]]];
const BROOKS = [
  { id: 'stream.wsr_mill_brook', name: 'Mill Brook', pts: [[62, 284], [66, 236], [56, 196], [63, 158], [58, 120], [52, 82], [55, 40], [50, 0], [44, -34]], z: [4.7, 4.4, 4.05, 3.75, 3.5, 3.15, 2.75, 2, 1.9], w: [2.4, 2.6, 2.8, 3, 3.2, 3.4, 3.4, 4, 4], depth: .3, from: 'the farms north of the region', to: 'pond.wsr_mill_pond' },
  { id: 'stream.wsr_mill_race', name: 'Mill Brook below the dam', pts: [[44, -41], [41, -52], [40, -62], [37, -76], [34, -96], [30, -118]], z: [.7, .4, .1, -.3, -.8, -1.6], w: [6, 5.4, 5, 6, 7, 8], depth: 0, tidal: true, from: 'dam.wsr_mill', to: 'the river' },
  { id: 'stream.wsr_beaver_brook', name: 'the beaver brook', pts: [[-168, 183], [-184, 170], [-196, 150], [-212, 134], [-228, 116], [-238, 113]], z: [3.35, 3, 2.6, 1.7, .2, -1], w: [2, 2.2, 2.4, 2.8, 3.6, 4], depth: .25, from: 'pond.wsr_beaver_pond', to: 'the river' },
  { id: 'stream.wsr_marsh_brook', name: 'the marsh brook', pts: [[204, -262], [196, -246], [184, -226], [172, -206], [160, -186], [150, -166]], z: [4.4, 3.4, 2.3, 1, .1, -.6], w: [1.6, 1.8, 2, 2.4, 3, 4], depth: .22, from: 'a spring under the wood', to: 'stream.wsr_marsh_creek' }];
const PONDS = [
  { id: 'pond.wsr_mill_pond', name: 'the mill pond', kind: 'mill pond', poly: [[35.6, -38.4], [52.4, -38.4], [60, -26], [66, -10], [66, 8], [61, 22], [57.4, 34.6], [52.6, 34.6], [42, 20], [34, 6], [32, -12], [33, -26]], level: 3, bed: 1.7 },
  { id: 'pond.wsr_beaver_pond', name: 'the beaver pond', kind: 'beaver pond', poly: [[-172, 184], [-166, 199], [-150, 203], [-134, 200], [-128, 190], [-136, 179], [-152, 177], [-166, 178]], level: 4.1, bed: 3 }];
const DAMS = [{ id: 'dam.wsr_mill', a: [35, -38], b: [53, -38], half: 1.1, z: 3.45 }, { id: 'dam.wsr_beaver', a: [-174, 178], b: [-168, 190], half: 1, z: 4.35 }];
const MARSH = [
  { id: 'marsh.wsr_great_marsh', name: 'the great marsh', z: 1.62, poly: [[44, -164], [58, -150], [88, -142], [118, -140], [152, -150], [178, -166], [204, -186], [216, -208], [196, -228], [120, -238], [52, -224], [18, -204], [22, -180]] },
  { id: 'marsh.wsr_head_marsh', name: 'the head marsh', z: 1.55, poly: [[-332, -28], [-312, -2], [-326, 26], [-316, 56], [-340, 66], [-356, 30], [-350, -16]] },
  { id: 'marsh.wsr_north_marsh', name: 'the marsh in the river\'s elbow', z: 1.6, poly: [[-300, 176], [-268, 178], [-258, 196], [-290, 212], [-336, 206], [-340, 194]] },
  { id: 'marsh.wsr_seam_marsh', name: 'the thin marsh at the seam', z: 1.5, poly: [[384, -254], [384, -262], [330, -272], [300, -268], [320, -264]] }];

/* ==================================================================== ROADS, LANES, PATHS. Roads stay lines: they are never paint */
const ROAD = [
  { id: 'road.wsr.route_91', name: 'Route 91', cls: 'route', surface: 'asphalt', width: 5.8, pts: [[-213, -292], [-213, -92], [-213, -31], [-213, 2], [-209, 17], [-198, 29], [-181, 36.5], [-158, 40], [-120, 41.5], [-60, 42], [0, 41], [55, 40], [90, 37], [125, 33], [180, 31], [250, 31.2], [320, 31.2], [392, 31.2]], z: [6, 6, 6, 3.36, 3.25, 3.2, 3.2, 3.3, 3.5, 3.6, 3.8, 3.9, 3.5, 3.25, 3.2, 3.2, 3.2, 3.2], bed: 4.6, side: 2 }];
const LANE = [
  { id: 'lane.wsr_landing_lane', name: 'the landing lane', width: 4, surface: 'gravel', pts: [[125, 30], [126, 12], [123, -8], [120, -24], [120, -36]], z: [3.25, 3.3, 3.25, 3.2, 3.2], leaves: 'road.wsr.route_91', to: 'yard.wsr_landing' },
  { id: 'lane.wsr_mill_lane', name: 'the mill lane', width: 3.4, surface: 'gravel', pts: [[121, -20], [104, -14], [84, -24], [68, -46], [56, -59], [44, -62], [36, -62], [24, -60], [4, -48], [-14, -32], [-34, -26], [-50, -26], [-78, -24], [-108, -16], [-134, -12], [-150, -10], [-160, 6], [-162, 24], [-162, 38]], z: [3.2, 3.2, 3.2, 3.2, 3.3, 3.3, 3.3, 3.3, 3.3, 3.3, 3.3, 3.3, 3.3, 3.3, 3.3, 3.3, 3.3, 3.3, 3.3], leaves: 'lane.wsr_landing_lane', to: 'road.wsr.route_91' },
  { id: 'lane.wsr_camp_lane', name: 'the camp lane', width: 3.2, surface: 'gravel', pts: [[-56, 39], [-54, 10], [-50, -26], [-48, -54], [-50, -82]], z: null, leaves: 'road.wsr.route_91', to: 'yard.wsr_camp' },
  { id: 'lane.wsr_upper_farm_lane', name: 'the upper farm lane', width: 3.4, surface: 'gravel', pts: [[-70, 45], [-72, 74], [-68, 104], [-62, 118]], z: null, leaves: 'road.wsr.route_91', to: 'lot.wsr_upper_farmhouse' },
  { id: 'lane.wsr_river_farm_lane', name: 'the river farm\'s lane', width: 3.4, surface: 'gravel', pts: [[262, 34], [263, 56], [262, 82], [266, 100]], z: null, leaves: 'road.wsr.route_91', to: 'lot.wsr_river_farmhouse' }];
const PATH = [
  { id: 'path.wsr_beaver_path', name: 'the beaver path', width: 1.4, pts: [[-72, 74], [-96, 92], [-118, 122], [-130, 150], [-134, 171]], surface: 'trodden' },
  { id: 'path.wsr_beach_path', name: 'the beach path', width: 1.4, pts: [[-50, -92], [-49, -108], [-51, -124], [-51, -141]], surface: 'trodden' },
  { id: 'path.wsr_bank_walk', name: 'the bank walk', width: 1.3, pts: [[-207, -96], [-198, -104], [-184, -118], [-160, -142], [-130, -176], [-98, -204], [-60, -222], [-20, -226], [20, -226], [70, -240], [120, -243], [152, -238], [152, -214]], surface: 'trodden' },
  { id: 'path.wsr_plank_way', name: 'the plank way', width: 1.1, pts: [[152, -238], [151, -214], [153, -192], [150, -171]], surface: 'planks' },
  { id: 'path.wsr_pull_off_path', name: 'down to the bridge\'s south bank', width: 1.3, pts: [[-222, -108], [-226, -98], [-224, -92]], surface: 'trodden' },
  { id: 'path.wsr_landing_walk', name: 'the walk to the landing\'s bank', width: 1.3, pts: [[126, -36], [150, -42], [178, -56], [206, -70], [236, -90], [262, -104], [300, -126]], surface: 'trodden' }];
const YARD = [
  { id: 'yard.wsr_landing', name: 'the landing yard', surface: 'gravel', poly: [[96, -20], [146, -20], [148, -43], [133, -45], [110, -45], [96, -42]], z: 3.2 },
  { id: 'yard.wsr_pull_off', name: 'the pull-off', surface: 'gravel', poly: [[-228, -122], [-216.5, -128], [-216.5, -100], [-228, -104]], z: 6 },
  { id: 'yard.wsr_camp', name: 'the camp', surface: 'gravel', poly: [[-60, -82], [-40, -82], [-40, -91], [-60, -91]], z: null },
  { id: 'yard.wsr_mill', name: 'the mill yard', surface: 'gravel', poly: [[17, -40.6], [33, -40.6], [33, -49], [30, -57], [14, -55]], z: 3.3 },
  { id: 'yard.wsr_stand', name: 'the stand\'s lay-by', surface: 'gravel', poly: [[238, 35], [258, 35], [258, 42], [238, 42]], z: 3.25 },
  { id: 'yard.wsr_river_farm', name: 'the farm yard', surface: 'gravel', poly: [[254, 98], [284, 98], [286, 116], [256, 116]], z: null },
  { id: 'yard.wsr_upper_farm', name: 'the upper farm\'s yard', surface: 'gravel', poly: [[-68, 116], [-46, 116], [-44, 128], [-68, 128]], z: null }];
/* bridge and slip: the ground under a deck stays the river's, the slip is ground */
const BRIDGE = { id: 'bridge.wsr_route_91', x: -213, y0: -92, y1: -31, deck: 6, under: 5.3, half: 4.7, piers: [-80, -46] };
const COVERED = { id: 'bridge.wsr_covered', x0: 34.6, x1: 45.4, y: -62, deck: 3.3, half: 2.2 };
const SLIP = { id: 'slip.wsr_landing', x0: 136.4, x1: 141.6, y0: -43, y1: -61, z0: 3.2, z1: -1.1 };

/* ==================================================================== FIELDS, WOODS, HOUSES */
const box = (x0, y0, x1, y1) => [[x0, y0], [x1, y0], [x1, y1], [x0, y1]];
const FIELD = [
  ['field.wsr_potatoes', 'the potato field', 'drill', [[-376, -276], [-224, -276], [-224, -188], [-376, -176]]], ['field.wsr_south_pasture', 'the south pasture', 'pasture', [[-376, -170], [-232, -182], [-232, -132], [-262, -96], [-330, -64], [-376, -60]]],
  ['field.wsr_west_hay', 'the west hay', 'hay', [[-376, 76], [-352, 76], [-322, 84], [-286, 122], [-296, 150], [-376, 164]]],
  ['field.wsr_north_west_field', 'the north-west field', 'hay', [[-376, 216], [-300, 222], [-252, 206], [-246, 274], [-376, 274]]],
  ['field.wsr_road_hay', 'the road hay', 'hay', [[-196, 48], [-82, 50], [-84, 84], [-124, 112], [-140, 134], [-190, 130], [-210, 96]]], ['field.wsr_house_field', 'the field by the houses', 'pasture', [[-196, -14], [-172, -28], [-166, 22], [-190, 26]]],
  ['field.wsr_camp_hay', 'the camp hay', 'hay', [[-142, 34], [-62, 35], [-60, -18], [-106, -8], [-142, -2]]], ['field.wsr_low_drills', 'the low drills', 'drill', [[-140, -20], [-106, -24], [-62, -32], [-66, -62], [-110, -58], [-140, -42]]],
  ['field.wsr_mill_field', 'the mill field', 'pasture', [[-44, 34], [26, 33], [24, 8], [20, -30], [4, -40], [-14, -24], [-42, -18]]],
  ['field.wsr_upper_hay', 'the upper hay', 'hay', [[-56, 154], [42, 150], [40, 214], [-40, 216], [-60, 196]]], ['field.wsr_upper_drills', 'the upper drills', 'drill', [[-40, 56], [40, 54], [42, 110], [-36, 112]]], ['field.wsr_top_pasture', 'the top pasture', 'pasture', [[-84, 224], [42, 222], [44, 274], [-88, 274]]],
  ['field.wsr_brook_hay', 'the brook hay', 'hay', [[78, 52], [176, 48], [178, 118], [80, 122]]], ['field.wsr_brook_drills', 'the brook drills', 'drill', [[84, 134], [178, 130], [176, 196], [86, 200]]], ['field.wsr_top_hay', 'the top hay', 'hay', [[86, 212], [240, 208], [240, 274], [84, 274]]],
  ['field.wsr_farm_pasture', 'the farm pasture', 'pasture', [[296, 106], [374, 106], [374, 192], [262, 194], [262, 128], [296, 124]]], ['field.wsr_farm_hay', 'the farm hay', 'hay', [[280, 42], [380, 42], [380, 98], [280, 96]]], ['field.wsr_farm_top', 'the farm\'s top hay', 'hay', [[252, 206], [374, 204], [374, 274], [252, 274]]],
  ['field.wsr_stand_garden', 'the stand\'s garden', 'garden', [[194, 48], [232, 48], [232, 74], [194, 76]]], ['field.wsr_farm_orchard', 'the farm orchard', 'orchard', [[194, 86], [238, 86], [238, 124], [194, 124]]],
  ['field.wsr_seam_drills', 'the seam drills', 'drill', [[262, 16], [380, 16], [380, -32], [262, -32]]], ['field.wsr_seam_pasture', 'the seam pasture', 'pasture', [[222, -40], [380, -40], [380, -88], [238, -88], [222, -72]]], ['field.wsr_seam_hay', 'the seam hay', 'hay', [[300, -96], [380, -96], [380, -142], [330, -140], [300, -122]]],
  ['field.wsr_landing_hay', 'the landing hay', 'hay', [[186, 22], [250, 22], [250, -30], [212, -34], [186, -20]]]].map(([id, name, crop, poly]) => ({ id, name, crop, poly }));
const WOOD = [
  ['wood.wsr_road_wood', 'the wood by Route 91', 'mixed: maple, birch, fir', [[-204, -276], [-150, -276], [-120, -246], [-96, -226], [-128, -196], [-160, -158], [-188, -128], [-204, -122]]],
  ['wood.wsr_south_wood', 'the back of the course', 'spruce and birch in rough grass', [[-86, -276], [20, -276], [60, -262], [40, -244], [-20, -238], [-70, -236]]],
  ['wood.wsr_spring_wood', 'the spring wood', 'spruce and alder', [[164, -276], [262, -276], [250, -262], [224, -240], [200, -238], [172, -252]]],
  ['wood.wsr_beaver_wood', 'the beaver wood', 'alder, birch, drowned spruce', [[-212, 158], [-184, 142], [-150, 150], [-104, 160], [-100, 216], [-104, 274], [-236, 274], [-240, 206], [-222, 184]]],
  ['wood.wsr_camp_wood', 'the camp wood', 'birch and pine', [[-96, -76], [-66, -72], [-62, -96], [-74, -122], [-100, -112]]], ['wood.wsr_camp_wood_e', 'the camp wood, east', 'birch and pine', [[-34, -66], [-6, -62], [2, -84], [-12, -106], [-32, -104]]],
  ['wood.wsr_west_thicket', 'the west thicket', 'alder and thorn', [[-380, -58], [-364, -54], [-362, 70], [-380, 74]]], ['wood.wsr_keeper_trees', 'the keeper\'s shelter', 'spruce', [[168, 24], [182, 22], [182, -22], [172, -18]]],
  ['wood.wsr_bank_wood', 'the bank wood', 'maple and birch', [[190, -50], [214, -48], [232, -78], [214, -76], [196, -64]]]].map(([id, name, kind, poly]) => ({ id, name, kind, poly }));
/* a lot is its building's footprint [w across, d deep] about `at`, its facing and its pad */
const LOT = [
  ['lot.wsr_grading_shed', 'the grading shed', [104.5, -34], [10, 7], 'S', 3.2, 'landing', 'the shellfish grading shed: its wide door to the yard'], ['lot.wsr_mill', 'the old mill', [27, -36], [9, 7], 'S', 3.3, 'mill', 'a shut grist mill of two storeys, its wheel race dry'],
  ['lot.wsr_river_farmhouse', 'the river farmhouse', [248, 108], [8.4, 9], 'S', null, 'farm', 'a farmhouse'], ['lot.wsr_river_barn', 'the river barn', [288, 128], [25, 10], 'S', null, 'farm', 'a hay and cattle barn'], ['lot.wsr_stand', 'the farm stand', [248, 43.6], [3.2, 2], 'S', 3.25, 'farm', 'a roadside stand: eggs and vegetables'],
  ['lot.wsr_upper_farmhouse', 'the upper farmhouse', [-62, 136], [8.4, 9], 'S', null, 'farm', 'a farmhouse'], ['lot.wsr_upper_barn', 'the upper barn', [-34, 140], [23, 10], 'S', null, 'farm', 'a barn'],
  ['lot.wsr_house_a', 'the first house', [-150, 2], [11, 8], 'S', null, 'house', 'a small house'], ['lot.wsr_house_b', 'the second house', [-126, 6], [11, 8], 'S', null, 'house', 'a small house'], ['lot.wsr_keeper_house', 'the lease keeper\'s house', [158, -2], [11, 8], 'S', null, 'house', 'the lease keeper\'s house, over the landing'],
  ['lot.wsr_camp_privy', 'the privy', [-68, -86], [1.8, 1.8], 'S', null, 'camp', 'a privy'], ['lot.wsr_hide', 'the plank hide', [-134, 174], [3.2, 2.2], 'N', null, 'hide', 'a plank hide on the pond\'s south side']].map(([id, name, at, size, faces, z, use, kind]) => ({ id, name, at, size, faces, z, use, kind }));

/* ==================================================================== THE SEAMS */
const SEAM_EAST = [[280, 4.4], [200, 3.9], [98, 3.2], [-167.25, 3.2], [-169.5, 1.3], [-173.5, .9], [-176.5, .5], [-189.5, .5], [-194, -2.6], [-198, -3.2], [-202, -4], [-206, -4.9], [-210, -4.5], [-214, -1.2], [-218, .2], [-221.5, .3], [-233, .4], [-245.5, .5], [-247.5, .9], [-254.75, 1.3], [-262, 1.75], [-279.5, 6], [-280, 6]];
const seamEast = (y) => { const T = SEAM_EAST; if (y >= T[0][0]) return T[0][1]; for (let i = 0; i + 1 < T.length; i++) if (y >= T[i + 1][0]) return lerp(T[i][1], T[i + 1][1], (T[i][0] - y) / (T[i][0] - T[i + 1][0])); return 6; };

const code = (h) => clamp(Math.round((h + 6) / 12 * 65535), 0, 65535), decode = (c) => -6 + 12 * c / 65535;
let G = null;
function blur(a, w, h, r) { const t = new Float32Array(a.length); for (const [n, m, st, sn] of [[h, w, 1, w], [w, h, w, 1]]) { for (let j = 0; j < n; j++) { let q = 0; const o = j * sn; for (let k = -r; k <= r; k++) q += a[o + clamp(k, 0, m - 1) * st]; for (let i = 0; i < m; i++) { t[o + i * st] = q / (2 * r + 1); q += a[o + Math.min(m - 1, i + r + 1) * st] - a[o + Math.max(0, i - r) * st]; } } a.set(t); } return a; }
/* the build takes a few seconds, so its result is kept in the system's temporary folder under the hash of this very file */
const fs = require('fs'), path = require('path'), KEEP = path.join(require('os').tmpdir(), 'wsr-land-' + require('crypto').createHash('sha256').update(fs.readFileSync(__filename)).digest('hex').slice(0, 16)), PARTS = { h: Uint16Array, still: Uint16Array, d: Float32Array, bank: Float32Array, side: Int8Array, hard: Float32Array, marsh: Float32Array, at: Int16Array };
function build() {
  if (G) return G; if (!process.env.FRESH && fs.existsSync(KEEP + '.json')) { G = {}; for (const k in PARTS) { const b = fs.readFileSync(KEEP + '.' + k); G[k] = new PARTS[k](b.buffer.slice(b.byteOffset, b.byteOffset + b.length)); } const j = JSON.parse(fs.readFileSync(KEEP + '.json')); j.yard.forEach((z, i) => YARD[i].z = z); j.lot.forEach((z, i) => LOT[i].z = z); j.lines.forEach((l, i) => [...ROAD, ...LANE, ...PATH, ...BROOKS][i].line = l); return G; }
  const N = W * H, d = new Float32Array(N).fill(1e9), at = new Int16Array(N), side = new Int8Array(N), xs = (i) => X0 + (i + .5) / PM, ys = (j) => Y1 - (j + .5) / PM;
  /* how far to the deepest line, where along it, and on which side */
  const R = 92; for (let k = 0; k < LINE.length; k++) { const p = LINE[k], i0 = Math.max(0, Math.floor((p.x - R - X0) * PM)), i1 = Math.min(W - 1, Math.ceil((p.x + R - X0) * PM)), j0 = Math.max(0, Math.floor((Y1 - p.y - R) * PM)), j1 = Math.min(H - 1, Math.ceil((Y1 - p.y + R) * PM));
    for (let j = j0; j <= j1; j++) { const dy = ys(j) - p.y, o = j * W; for (let i = i0; i <= i1; i++) { const dx = xs(i) - p.x, q = dx * dx + dy * dy; if (q < d[o + i]) { d[o + i] = q; at[o + i] = k; } } } }
  const wb = new Float32Array(N), hd = new Float32Array(N), zs = new Float32Array(N), c0 = new Float32Array(N), c1 = new Float32Array(N), zb = new Float32Array(N);
  for (let j = 0; j < H; j++) for (let i = 0; i < W; i++) { const q = j * W + i, k = at[q], x = xs(i), y = ys(j); if (d[q] > 1e8) { d[q] = 200; const p = y > -150 || x < -300 && y > -100 ? 1 : -1; side[q] = (x < -320 && y < 180) || (y < -100 && x < 200 && y < -60 - .2 * x) || y < -240 ? -1 : p; wb[q] = 50; hd[q] = 0; continue; }
    const p = LINE[k], a = LINE[Math.max(0, k - 2)], b = LINE[Math.min(LINE.length - 1, k + 2)], ux = b.x - a.x, uy = b.y - a.y, l = Math.hypot(ux, uy); d[q] = Math.abs(((x - p.x) * uy - (y - p.y) * ux) / l) < 1.2 && Math.sqrt(d[q]) < 1.5 ? Math.abs(((x - p.x) * uy - (y - p.y) * ux) / l) : Math.sqrt(d[q]);
    const right = (x - p.x) * uy - (y - p.y) * ux > 0; side[q] = right ? 1 : -1; const z = SIZE(p.s); wb[q] = right ? z[0] : z[1]; c0[q] = z[2]; c1[q] = z[3]; zs[q] = z[4]; zb[q] = p.z;
    /* a red bank stands only where the shore looks west, south or east */
    const nx = (p.x - x), ny = (p.y - y), n = Math.hypot(nx, ny) || 1, face = -ny / n; let h = right ? ss(-.25, .05, face) : 0; for (const [a, b, r] of right ? SOFT : []) h = Math.min(h, ss(r, r + 8, Math.hypot(x - a, y - b)));
    if (!right) for (const [a, b, r] of HARD_L) h = Math.max(h, (1 - ss(r, r + 9, Math.hypot(x - a, y - b))) * ss(-.3, 0, face)); hd[q] = h; }
  blur(wb, W, H, 9); blur(hd, W, H, 5); blur(zs, W, H, 9);
  const h = new Float32Array(N), still = new Float32Array(N).fill(-99), bank = new Float32Array(N), wet = new Float32Array(N);
  const marshAt = (x, y) => { let m = 0, z = 0; for (const M of MARSH) { if (x < M.b[0] - 16 || x > M.b[2] + 16 || y < M.b[1] - 16 || y > M.b[3] + 16) continue; const v = ss(-14, 1, polyD(x, y, M.poly) + (patch(x / 11, y / 9, 61) - .5) * 9); if (v > m) { m = v; z = M.z; } } return [m, z]; };
  for (const M of MARSH.concat(PONDS)) M.b = [Math.min(...M.poly.map(p => p[0])), Math.min(...M.poly.map(p => p[1])), Math.max(...M.poly.map(p => p[0])), Math.max(...M.poly.map(p => p[1]))];
  for (let j = 0; j < H; j++) for (let i = 0; i < W; i++) { const q = j * W + i, x = xs(i), y = ys(j), t = 1 - ss(352, 378, x);
    /* the bank's own line wanders: wide on a graded shore, little on a bank, not at all on the seam */
    const wan = ((patch(x / 13, y / 11, 81) - .5) * 9 * (1 - .55 * hd[q]) + (soft(x / 3.1, y / 2.7, 82) - .5) * 2.2) * t * clamp(wb[q] / 34, .3, 1), B = wb[q] + wan, dB = d[q] - B; bank[q] = dB;
    /* the land */
    let L; if (side[q] < 0) { const dS = Math.max(0, y + 280), nearRoad = 1 - ss(30, 110, Math.abs(x + 230)), far = lerp(96, 40, nearRoad), room = Math.max(6, dB + dS), k = nearRoad * ss(0, 40, dS); const a = ss(0, Math.min(far, room), dB), b = 1 - ss(0, Math.min(90, room), dS); L = 3.2 + 2.8 * Math.max(b, a * k, x < -250 ? a * .55 * (1 - ss(-60, 60, y)) : 0); }
    else L = 3.2 + 1.5 * ss(60, 270, y) * (1 - .55 * ss(300, 378, x)) + .5 * ss(20, 90, dB) * ss(40, 120, y);
    const quiet = ss(0, 30, dB) * ss(2, 34, y + 280) * t; L += ((patch(x / 47, y / 41, 11) - .45) * .9 + (patch(x / 15, y / 13, 12) - .5) * .22) * quiet * ss(3, 40, Math.min(Math.abs(y - 31), 40)); 
    const [m, mz] = marshAt(x, y); wet[q] = m; if (m > 0) L = lerp(L, Math.min(L, mz + (patch(x / 9, y / 7, 62) - .5) * .5 + (soft(x / 2.6, y / 2.3, 63) - .5) * .18), m); L = Math.min(L, 6);
    let z = L; const inn = -dB;
    if (inn > 0) { const k = clamp(B / 30, .3, 1), rough = (patch(x / 12, y / 9, 71) - .5) * .3 + (patch(x / 4, y / 3.2, 72) - .5) * .12;
      let sh = zs[q] + rough * ss(0, 6, inn) ; /* gullies: thin crooked drains across the shelf */ const g = Math.abs(patch(x / 17 + 3, y / 15, 73) - .5) + Math.abs(patch(x / 6, y / 6, 74) - .5) * .16; sh -= .32 * (1 - ss(.012, .05, g)) * ss(2, 10, inn);
      for (const [a, b, r] of REEF) { const v = 1 - ss(r * .5, r, Math.hypot(x - a, y - b) + (soft(x / 3, y / 3, 75) - .5) * 5); if (v > 0) sh = lerp(sh, Math.max(sh, zs[q] + .26), v); }
      for (const [a, b, p, w, top, deg] of BARS) { const c = Math.cos(deg * Math.PI / 180), s = Math.sin(deg * Math.PI / 180), u = (x - a) * c + (y - b) * s, v = (y - b) * c - (x - a) * s, e = Math.hypot(u / p, v / w) + (soft(x / 5, y / 4, 76) - .5) * .4; if (e < 1.7) sh = Math.max(sh, lerp(sh, top, 1 - ss(.35, 1.7, e))); }
      const hard = L + 0, red = inn < 2.2 * k ? lerp(hard, 1.3, clamp(inn / (2.2 * k), 0, 1)) : inn < 6.2 * k ? lerp(1.3, .9, (inn - 2.2 * k) / (4 * k)) : lerp(.9, sh, ss(6.2 * k, 14.5 * k, inn));
      const G0 = lerp(19, 7, m) * k, u = clamp(inn / G0, 0, 1), graded = lerp(L, sh, u < .5 ? 2 * u * u * .92 + .08 * u : 1 - 2 * (1 - u) * (1 - u) * .92 - .08 * (1 - u)); z = lerp(graded, red, hd[q]);
      const cw = c1[q] + (patch(x / 19, y / 16, 78) * 9 + (soft(x / 4.4, y / 3.8, 77) - .5) * 3) * clamp(B / 34, .12, 1); if (d[q] < cw) { const v = ss(Math.min(c0[q], cw - 2), cw, d[q]); z = Math.min(z, lerp(zb[q], Math.min(z, sh), v)); } }
    h[q] = z; }
  /* the pocket the mussel lines hang in, the berth, the pool */
  const cutTo = (x0, y0, x1, y1, f) => { for (let j = Math.max(0, Math.floor((Y1 - y1) * PM)); j < Math.min(H, Math.ceil((Y1 - y0) * PM)); j++) for (let i = Math.max(0, Math.floor((x0 - X0) * PM)); i < Math.min(W, Math.ceil((x1 - X0) * PM)); i++) f(j * W + i, xs(i), ys(j)); };
  /* f(q, x, y, distance, where along) for every texel within `reach` of a line, each segment stamped once */
  const near = (line, reach, f) => { const D = new Map(); for (let k = 0; k + 1 < line.length; k++) { const a = line[k], b = line[k + 1]; cutTo(Math.min(a[0], b[0]) - reach, Math.min(a[1], b[1]) - reach, Math.max(a[0], b[0]) + reach, Math.max(a[1], b[1]) + reach, (q, x, y) => { const [e, t] = segD(x, y, a, b); if (e > reach) return; const o = D.get(q); if (!o) D.set(q, [e, k + t, x, y]); else if (e < o[0]) { o[0] = e; o[1] = k + t; } }); } for (const [q, [e, k, x, y]] of D) f(q, x, y, e, k); };
  cutTo(244, -212, 340, -126, (q, x, y) => { const v = ss(-9, -1.4, polyD(x, y, LEASE.mussels) + soft(x / 13, y / 11, 79) * 9 + (soft(x / 4, y / 3, 80) - .5) * 1.6 + 1); if (v > 0) h[q] = Math.min(h[q], lerp(h[q], -3.98, v)); });
  /* the bench the oyster rows stand on */
  cutTo(82, -144, 164, -94, (q, x, y) => { const v = ss(-6, 0, polyD(x, y, LEASE.oysters) + (soft(x / 4, y / 3, 70) - .5) * 1.6); if (v > 0) h[q] = Math.min(h[q], lerp(h[q], -.92 + (patch(x / 7, y / 6, 71) - .5) * .24, v)); });
  cutTo(96, -86, 144, -50, (q, x, y) => { const e = Math.max(BERTH[0] - x, x - BERTH[2], y - BERTH[3], 0); if (y < BERTH[3] + 8) h[q] = Math.min(h[q], lerp(-3.9, h[q], ss(.1, 7, e))); });
  cutTo(120, -70, 142, -50, (q, x, y) => { const e = Math.max(125 - x, x - 135.2, y + 57.6, -64 - y, 0); h[q] = Math.min(h[q], lerp(-1.35, h[q], ss(0, 4, e))); });          // where the float lies
  for (const [a, b, r, w, z] of POOL) cutTo(a - 14, b - 14, a + 14, b + 14, (q, x, y) => { h[q] = Math.min(h[q], lerp(z, h[q], ss(.35, 1.3, Math.hypot((x - a) / r, (y - b) / w)))); });
  /* the marsh creek and its gullies */
  { const L = bend(CREEK.pts.map((p, i) => [...p, CREEK.w[i]]), 1.5); near(L, 12, (q, x, y, e, k) => { const w = L[Math.min(L.length - 1, Math.round(k))][2] / 2, z = CREEK.z - .01; const bk = e < w - 1.5 ? z : lerp(z, Math.max(h[q], z), ss(w - 1.5, w + 1.6 + (soft(x / 2.4, y / 2.2, 64) - .5) * 1.6, e)); if (e < w + 3 && bk < h[q]) h[q] = bk; });
    for (const g of GULLIES) { const l = bend(g, 1.5), n = l.length; near(l, 6, (q, x, y, e, k) => { const t = k / n, w = lerp(1.6, .5, t), z = lerp(-.4, 1.1, t); if (e < w + 2) h[q] = Math.min(h[q], lerp(z, h[q], ss(w, w + 2, e))); }); } }
  /* roads and yards are graded into the land; nothing is graded inside the river's banks or under a deck */
  const grade = (R, line, zs, bed, sd) => { const reach = 26; near(line, reach, (q, x, y, e, k) => { const i = Math.min(line.length - 2, Math.floor(k)), z = lerp(zs[i], zs[i + 1], k - i); if (bank[q] < 0 && !R.over) return;
    if (R.gap && R.gap(x, y)) return; if (e <= bed) { h[q] = z; return; } const lim = (e - bed) / sd; h[q] = h[q] > z ? Math.min(h[q], z + lim) : Math.max(h[q], z - lim); }); };
  const smoothZ = (l) => { const raw = l.map(([x, y]) => h[clamp(Math.floor((Y1 - y) * PM), 0, H - 1) * W + clamp(Math.floor((x - X0) * PM), 0, W - 1)]); return raw.map((_, i) => { let s = 0, n = 0; for (let k = Math.max(0, i - 8); k <= Math.min(raw.length - 1, i + 8); k++) { s += raw[k]; n++; } return s / n; }); };
  for (const Y of YARD) { const c = Y.poly.reduce((a, p) => [a[0] + p[0] / Y.poly.length, a[1] + p[1] / Y.poly.length], [0, 0]); if (Y.z == null) Y.z = +h[Math.floor((Y1 - c[1]) * PM) * W + Math.floor((c[0] - X0) * PM)].toFixed(2); cutTo(Math.min(...Y.poly.map(p => p[0])) - 12, Math.min(...Y.poly.map(p => p[1])) - 12, Math.max(...Y.poly.map(p => p[0])) + 12, Math.max(...Y.poly.map(p => p[1])) + 12, (q, x, y) => { const e = -polyD(x, y, Y.poly); if (bank[q] < 0 && e > 0) return; if (e <= .5) h[q] = Y.z; else { const l = (e - .5) / 3; h[q] = clamp(h[q], Y.z - l, Y.z + l); } }); }
  for (const l of LOT) { const [a, b] = l.at; if (l.z == null) l.z = +h[Math.floor((Y1 - b) * PM) * W + Math.floor((a - X0) * PM)].toFixed(2); cutTo(a - l.size[0] / 2 - 8, b - l.size[1] / 2 - 8, a + l.size[0] / 2 + 8, b + l.size[1] / 2 + 8, (q, x, y) => { const e = Math.max(Math.abs(x - a) - l.size[0] / 2 - 1, Math.abs(y - b) - l.size[1] / 2 - 1, 0); const v = e / 3; if (bank[q] >= 0) h[q] = clamp(h[q], l.z - v, l.z + v); }); }
  for (const r of LANE) { r.line = bend(r.pts.map((p, i) => r.z ? [...p, r.z[i]] : p), 2); grade(Object.assign(r, { gap: r.id === 'lane.wsr_mill_lane' ? (x, y) => x > COVERED.x0 && x < COVERED.x1 && Math.abs(y + 62) < 14 : null, over: false }), r.line, r.z ? r.line.map(p => p[2]) : smoothZ(r.line), r.width / 2 + .7, 3); }
  for (const r of PATH) r.line = bend(r.pts, 2);
  for (const r of ROAD) { /* straight over the bridge, bent elsewhere */ r.line = bend(r.pts.map((p, i) => [...p, r.z[i]]), 2).map(p => p[1] > -96 && p[1] < 0 && p[0] < -200 ? [-213, p[1], p[1] < -31 ? 6 : Math.max(3.2, 6 - .08 * (p[1] + 31))] : p[1] <= -96 && p[0] < -200 ? [-213, p[1], 6] : p);
    grade(Object.assign(r, { over: true, gap: (x, y) => y > BRIDGE.y0 && y < BRIDGE.y1 && x < -190 && x > -236 }), r.line, r.line.map(p => p[2]), r.bed, r.side); }
  /* the abutments: the ground comes up to the deck at both ends and falls away to the river in stone */
  cutTo(-226, -94, -200, -29, (q, x, y) => { const e = y < -62 ? y - BRIDGE.y0 : BRIDGE.y1 - y, a = Math.max(0, Math.abs(x - BRIDGE.x) - 5); if (e < 0) return; h[q] = Math.max(h[q], 6 - e / 1.3 - a / 1.3); });
  /* the slip: made ground from the yard down into the river */
  cutTo(SLIP.x0 - 3, SLIP.y1 - 1, SLIP.x1 + 3, SLIP.y0 + 1, (q, x, y) => { const t = clamp((SLIP.y0 - y) / (SLIP.y0 - SLIP.y1), 0, 1), z = lerp(SLIP.z0, SLIP.z1, t), e = Math.max(SLIP.x0 - x, x - SLIP.x1, 0); if (e === 0) h[q] = z; else h[q] = clamp(h[q], z - e, z + e); });
  /* ponds and brooks: the bed is cut, and above the tide the still water stands over it */
  for (const p of PONDS) cutTo(p.b[0] - 14, p.b[1] - 14, p.b[2] + 14, p.b[3] + 14, (q, x, y) => { const e = polyD(x, y, p.poly) + (soft(x / 5, y / 4, 65) - .5) * 1.6; if (e > 0) { h[q] = Math.min(p.level - .02, lerp(p.level, p.bed, ss(0, 7, e))); still[q] = p.level; } else { h[q] = Math.max(h[q], p.level + Math.min(.35, -e * .22)); if (-e < 12) h[q] = Math.min(h[q], p.level + .3 + -e * .16); } });
  for (const b of BROOKS) { const L = bend(b.pts.map((p, i) => [...p, b.z[i], b.w[i]]), 1.5); b.line = L; near(L, 18, (q, x, y, e, k) => { const i = Math.min(L.length - 2, Math.floor(k)), f = k - i, z = lerp(L[i][2], L[i + 1][2], f), w = lerp(L[i][3], L[i + 1][3], f) / 2 + (soft(x / 2.2, y / 2, 66) - .5) * .7; if (e > 18 || (b.id === 'stream.wsr_mill_brook' && Math.abs(y - 40) < 5.2) || still[q] > -9 && b.depth) return;
      const v = e < w ? z : z + b.depth + .08 + (e - w) * (b.tidal ? .62 : .3) ; if (b.tidal ? v < h[q] : e < w || v < h[q]) h[q] = Math.min(h[q], v); if (b.depth && e < w + .4 && z + b.depth > 2.2) { h[q] = Math.min(h[q], z); still[q] = z + b.depth; } }); }
  for (const a of DAMS) cutTo(Math.min(a.a[0], a.b[0]) - 3, Math.min(a.a[1], a.b[1]) - 3, Math.max(a.a[0], a.b[0]) + 3, Math.max(a.a[1], a.b[1]) + 3, (q, x, y) => { const e = segD(x, y, a.a, a.b)[0]; if (e < a.half) { h[q] = Math.max(h[q], a.z); still[q] = -99; } });
  /* the seams: the east column is the city's, out of which the ground eases over 40 m; the south row is Cumberland's +6.00 */
  for (let j = 0; j < H; j++) { const y = ys(j), e = seamEast(y); for (let i = W - 82; i < W; i++) { const q = j * W + i, x = xs(i), v = ss(340, 379.3, x); h[q] = lerp(h[q], e, v); if (i === W - 1) { h[q] = e; still[q] = -99; } } }
  for (let j = H - 24; j < H; j++) for (let i = 0; i < W; i++) { const q = j * W + i, v = ss(-268.5, -279.4, ys(j)); h[q] = j === H - 1 ? 6 : lerp(h[q], 6, v); if (j === H - 1) still[q] = -99; }
  /* the deepest line itself is kept as given, but for the seam's own column */
  for (let j = 0; j < H; j++) for (let i = 0; i < W - 1; i++) { const q = j * W + i; if (d[q] < 1.1) h[q] = Math.min(h[q], zb[q] - .004); }
  const hc = new Uint16Array(N), sc = new Uint16Array(N); for (let q = 0; q < N; q++) { hc[q] = code(h[q]); sc[q] = still[q] > -9 ? code(still[q]) : 0; }
  G = { h: hc, still: sc, d, bank, side, hard: hd, marsh: wet, at };
  if (!process.env.FRESH) { const tmp = '.' + process.pid; for (const k in PARTS) { fs.writeFileSync(KEEP + tmp + k, Buffer.from(G[k].buffer)); fs.renameSync(KEEP + tmp + k, KEEP + '.' + k); } fs.writeFileSync(KEEP + tmp, JSON.stringify({ yard: YARD.map(y => y.z), lot: LOT.map(l => l.z), lines: [...ROAD, ...LANE, ...PATH, ...BROOKS].map(r => r.line) })); fs.renameSync(KEEP + tmp, KEEP + '.json'); }
  return G; }
/* the game's read: codes filtered, then decoded */
const sample = (a, x, y) => { const u = clamp((x - X0) * PM - .5, 0, W - 1.001), v = clamp((Y1 - y) * PM - .5, 0, H - 1.001), i = Math.floor(u), j = Math.floor(v), f = u - i, g = v - j, q = j * W + i; return (a[q] * (1 - f) + a[q + 1] * f) * (1 - g) + (a[q + W] * (1 - f) + a[q + W + 1] * f) * g; };
const heightAt = (x, y) => decode(sample(build().h, x, y));
const stillAt = (x, y) => { const g = build(), i = clamp(Math.floor((x - X0) * PM), 0, W - 1), j = clamp(Math.floor((Y1 - y) * PM), 0, H - 1), c = g.still[j * W + i]; return c ? decode(c) : null; };
const bankAt = (x, y) => sample(build().bank, x, y), hardAt = (x, y) => sample(build().hard, x, y), deepD = (x, y) => sample(build().d, x, y);
const sideAt = (x, y) => build().side[clamp(Math.floor((Y1 - y) * PM), 0, H - 1) * W + clamp(Math.floor((x - X0) * PM), 0, W - 1)];

/* ==================================================================== WHAT THE GROUND IS */
const KINDS = ['grass', 'marram', 'sand', 'shingle', 'ripple', 'shelf', 'silt', 'dirt', 'marsh', 'sedge', 'foreshore', 'talus', 'ledge', 'rockweed', 'musselbed', 'oysterreef', 'eelgrass', 'irishmoss', 'lawn', 'mud', 'path', 'woodsfloor', 'heath', 'tilled'];
for (const Y of YARD) Y.c = Y.poly.reduce((a, p) => [a[0] + p[0] / Y.poly.length, a[1] + p[1] / Y.poly.length], [0, 0]);
for (const p of FIELD.concat(WOOD)) p.b = [Math.min(...p.poly.map(q => q[0])), Math.min(...p.poly.map(q => q[1])), Math.max(...p.poly.map(q => q[0])), Math.max(...p.poly.map(q => q[1]))];
const find = (list, x, y) => { for (const p of list) if (x >= p.b[0] && x <= p.b[2] && y >= p.b[1] && y <= p.b[3] && inPoly(x, y, p.poly)) return p; return null; };
const K = { k: '', v: 0 }, put = (k, v) => { K.k = k; K.v = clamp(v, 0, .999); return K; };
const BEACH = [[-50, -139, 26, 8], [-32, -141, 12, 6]];
/* z is the ground's height there; the reader passes it so that a picture and the paint agree on the shore */
function kindAt(x, y, z) {
  const b = bankAt(x, y), mm = sample(build().marsh, x, y), hd = hardAt(x, y) * (1 - mm), n1 = patch(x / 9, y / 7, 136), n2 = patch(x / 3.4, y / 2.9, 137); const st = stillAt(x, y); if (st != null) return put('mud', .5);
  if (z < 2.45 + (n2 - .5) * .3 && !(mm > .35 && b > -4 && z > .95 + ss(330, 362, x) * .4) && (b < 3 || z < 2.2)) { const deep = deepD(x, y), up = sOf2(x, y);
    for (const [a, c, r, w] of BEACH) { const e = Math.hypot((x - a) / r, (y - c) / w) + (n2 - .5) * .35; if (e < 1 && z > -.7) return z > 1.8 ? put('marram', .3 + n1 * .5) : put('sand', .3 + n1 * .4); }
    if (hd > .45 && z > .75) return z > 2.2 ? put('grass', .5) : n2 > .8 && n1 > .5 ? put('shingle', .4) : n1 > .6 ? put('foreshore', .1 + .3 * n2) : n1 > .36 ? put('mud', .2 + .5 * n2) : put('silt', .3 + n2 * .5);
    if (z > .78 + (n1 - .5) * .7 + ss(330, 362, x) * .55 && hd < .6) return up > 900 && n1 > .5 ? put('sedge', .3 + n2 * .6) : put('marsh', clamp((z - .6) / 1.3, .05, .95) + (n2 - .5) * .3);
    if (z > .3 + (n2 - .5) * .5) return put(n1 > .55 ? 'mud' : 'silt', .4 + n2 * .4);
    for (const [a, c, r] of REEF) if (Math.hypot(x - a, y - c) + (n2 - .5) * 9 < r * .72) return put('oysterreef', .3 + n1 * .6);
    if (up > 330 && up < 760 && z > -1.1 && n1 > .7 && n2 > .42) return put(n2 > .62 ? 'musselbed' : 'rockweed', .3 + n2 * .5);
    if (z < -1.2 && z > -2.7 && up < 420 && n1 > .5 && n2 > .34) return put('eelgrass', .2 + (n1 - .5) * 1.4);
    for (const [a, c, p, w, , deg] of BARS) { const t = deg * Math.PI / 180, u = (x - a) * Math.cos(t) + (y - c) * Math.sin(t), v = (y - c) * Math.cos(t) - (x - a) * Math.sin(t); if (Math.hypot(u / p, v / w) + (n2 - .5) * .5 < 1.15) return put('ripple', .3 + n2 * .5); }
    if (z < -2.3) return put(deep < 9 ? 'ripple' : 'silt', .3 + n1 * .5);
    return n1 > .62 ? put('ripple', .2 + n2 * .5) : n1 < .27 ? put('silt', .4 + n2 * .4) : put('mud', .2 + n2 * .7); }
  const m = mm; if (m > .35 && z < 2.7) return z > 2.25 ? put('sedge', .3 + n2 * .6) : put('marsh', .3 + n1 * .6);
  if (hd > .5 && b < 2.4) return put('grass', .9);
  for (const Y of YARD) if (Math.abs(x - Y.c[0]) < 40 && Math.abs(y - Y.c[1]) < 40) { const e = polyD(x, y, Y.poly) + (n1 - .5) * 5 + (n2 - .5) * 2.4; if (e > .4) return put(e > 1.6 || n2 > .5 ? 'path' : 'dirt', n1 > .62 ? .1 : .35 + n2 * .3); if (e > -.9) return put('grass', .1); }
  const wx = x + (patch(x / 11, y / 9, 141) - .5) * 9 + (n2 - .5) * 4, wy = y + (patch(x / 10, y / 12, 143) - .5) * 9 + (n2 - .5) * 4;
  const w = find(WOOD, wx, wy); if (w) return w.id === 'wood.wsr_south_wood' && n1 < .55 ? put('grass', .5 + n2 * .4) : put('woodsfloor', .15 + .8 * n1);
  const f = find(FIELD, x + (n2 - .5) * 1.6, y + (n1 - .5) * 1.6); if (f) { if (f.crop === 'hay') return put('grass', .8 + .18 * n1); if (f.crop === 'pasture') return n1 > .74 ? put('grass', .85) : put('grass', .16 + .4 * n1); if (f.crop === 'orchard') return put('grass', .3 + .3 * n1);
    const e = Math.min(x - f.b[0], f.b[2] - x, y - f.b[1], f.b[3] - y); return e < 1 ? put('grass', .5) : put('tilled', Math.abs(((y - f.b[1]) % .9 + .9) % .9 - .45) < .24 ? .5 : .16); }
  for (const l of LOT) if (l.use !== 'hide' && l.use !== 'landing' && l.use !== 'mill') { const e = Math.max(Math.abs(x - l.at[0]) - l.size[0] / 2, Math.abs(y - l.at[1]) - l.size[1] / 2) + (n1 - .5) * 7; if (e < (l.use === 'camp' ? 3 : 8)) return put('lawn', .2 + .6 * n2); }
  if (y > -84 && y < -84 + 0) return K; if (Math.hypot(x + 50, (y + 104) * 1.2) + (n1 - .5) * 8 < 20) return put('lawn', .1 + .5 * n2);
  if (y < -236 && x > -90 && n1 > .7) return put('heath', .3 + n2 * .4);
  return put('grass', .28 + .6 * n1); }
let SG = null; function sOf2(x, y) { const g = build(), q = clamp(Math.floor((Y1 - y) * PM), 0, H - 1) * W + clamp(Math.floor((x - X0) * PM), 0, W - 1); return g.d[q] >= 199 ? 9999 : LINE[g.at[q]].s; }

/* no ice here: the bridge, the landing with its berth, float and slip, and the moorings */
const openInWinter = (x, y) => (x > -228 && x < -198 && y > -96 && y < -28) || (x > 100 && x < 144 && y < -40 && y > -90) || (x > -66 && x < -2 && y < -138 && y > -166);
module.exports = { openInWinter, X0, Y1, W, H, PM, clamp, lerp, ss, hash, soft, patch, bend, segD, lineD, inPoly, polyD, DEEP, LINE, S, SIZE, sOf, CREEK, GULLIES, BROOKS, PONDS, DAMS, MARSH, ROAD, LANE, PATH, YARD, BRIDGE, COVERED, SLIP, BERTH, LEASE, REEF, BARS, POOL, FIELD, WOOD, LOT, SEAM_EAST, seamEast, code, decode, build, sample, heightAt, stillAt, bankAt, hardAt, deepD, sideAt, sOf2, KINDS, kindAt, SOFT };
