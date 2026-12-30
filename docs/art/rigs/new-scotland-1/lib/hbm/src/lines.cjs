'use strict';
/* Harbour Mouth: every line the region is laid out from, in its own metres (x east, y north, centre 0,0, 1900 x 438).
   One source: the ground, the chart, the marks, the ferry's day, the scenes and the checks all read this file. */
const W = 1900, H = 438, X0 = -950, X1 = 950, Y0 = -219, Y1 = 219, RAD = Math.PI / 180;
const clamp = (v, a, b) => v < a ? a : v > b ? b : v, ss = (a, b, v) => { const t = clamp((v - a) / (b - a), 0, 1); return t * t * (3 - 2 * t); }, lerp = (a, b, t) => a + (b - a) * t;
const hash = (a, b, s) => { let h = (Math.imul(a | 0, 374761393) + Math.imul(b | 0, 668265263) + Math.imul(s | 0, 1442695041)) | 0; h = Math.imul(h ^ (h >>> 13), 1274126177); return ((h ^ (h >>> 16)) >>> 0 & 0xffff) / 65536; };
const soft = (x, y, s) => { const i = Math.floor(x), j = Math.floor(y), f = t => t * t * (3 - 2 * t), u = f(x - i), v = f(y - j); return (hash(i, j, s) * (1 - u) + hash(i + 1, j, s) * u) * (1 - v) + (hash(i, j + 1, s) * (1 - u) + hash(i + 1, j + 1, s) * u) * v; };
/* a smooth line through its points, a step about every `st` metres */
const bend = (P, st = 3) => { const o = []; for (let i = 0; i + 1 < P.length; i++) { const a = P[Math.max(0, i - 1)], b = P[i], c = P[i + 1], d = P[Math.min(P.length - 1, i + 2)], n = Math.max(1, Math.round(Math.hypot(c[0] - b[0], c[1] - b[1]) / st)); for (let k = 0; k < n; k++) { const t = k / n, f = q => .5 * (2 * b[q] + (c[q] - a[q]) * t + (2 * a[q] - 5 * b[q] + 4 * c[q] - d[q]) * t * t + (3 * b[q] - a[q] - 3 * c[q] + d[q]) * t * t * t); o.push([f(0), f(1)]); } } o.push(P[P.length - 1].slice()); return o; };
/* nearest point of a line: {d, s, side}; side + on the left hand of the way it runs */
const near = (L, x, y) => { let b = 1e18, s = 0, at = 0, side = 0; for (let i = 0; i + 1 < L.length; i++) { const [ax, ay] = L[i], [bx, by] = L[i + 1], vx = bx - ax, vy = by - ay, l = Math.hypot(vx, vy) || 1e-9, t = clamp(((x - ax) * vx + (y - ay) * vy) / (l * l), 0, 1), d = (x - ax - t * vx) ** 2 + (y - ay - t * vy) ** 2; if (d < b) { b = d; at = s + t * l; side = Math.sign(vx * (y - ay) - vy * (x - ax)); } s += l; } return { d: Math.sqrt(b), s: at, side }; };
const lengthOf = L => { let s = 0; for (let i = 0; i + 1 < L.length; i++) s += Math.hypot(L[i + 1][0] - L[i][0], L[i + 1][1] - L[i][1]); return s; };
/* the place s metres along a line, and the compass bearing it runs on there (0 north, 90 east) */
const along = (L, s) => { for (let i = 0; i + 1 < L.length; i++) { const l = Math.hypot(L[i + 1][0] - L[i][0], L[i + 1][1] - L[i][1]); if (s <= l || i + 2 === L.length) { const t = l ? s / l : 0; return { x: lerp(L[i][0], L[i + 1][0], t), y: lerp(L[i][1], L[i + 1][1], t), brg: (Math.atan2(L[i + 1][0] - L[i][0], L[i + 1][1] - L[i][1]) / RAD + 360) % 360 }; } s -= l; } };
const inside = (P, x, y) => { let c = false; for (let i = 0, j = P.length - 1; i < P.length; j = i++) if ((P[i][1] > y) !== (P[j][1] > y) && x < (P[j][0] - P[i][0]) * (y - P[i][1]) / (P[j][1] - P[i][1]) + P[i][0]) c = !c; return c; };

/* ---- the shoreline: the 0 m line, land on its north. The west one starts on Cumberland's shore and ends on the city's; the east one starts on the city's */
const POINT = bend([[-1010, 153], [-980, 154], [-950, 155], [-905, 158], [-860, 151], [-815, 143], [-770, 147], [-735, 157], [-700, 158], [-668, 146], [-630, 143], [-590, 156], [-556, 177], [-530, 198], [-504.2, 219], [-495.4, 236], [-482, 262]]);
const QUAY = { x: 60, y0: 108, y1: 152, z: 3.4 };          // the bulkhead the span is hinged on
const BANK = [...bend([[72, 262], [65.2, 236], [59.5, 219], [51, 204], [45, 188], [46, 172], [54, 158], [60, 152]]), ...bend([[60, 108], [66, 97], [82, 85], [110, 73], [150, 65], [200, 59], [245, 55], [290, 57], [335, 62], [380, 56], [415, 42], [450, 24], [485, 9], [512, 2], [532, 4], [538, 14], [528, 25], [503, 35], [481, 49], [466, 68], [465, 90], [481, 110], [512, 121], [548, 122], [580, 114], [610, 112], [640, 124], [670, 144], [710, 160], [755, 168], [800, 181], [838, 198], [866, 219], [876, 240], [884, 262]])];
const LAND = { point: [...POINT, [-482, 300], [-1010, 300]], bank: [...BANK, [884, 300], [72, 300]] };
const BEACH = [286, 388], HOOK = [[400, 60], [452, 40], [452, 0], [545, -6], [548, 32], [505, 46], [470, 60]], LANDING = { x: -708, y: 157 };

/* ---- the ways. Ships: in from the east edge, the range leg, a right hand turn of 160 m, out by the mouth */
const arc = (cx, cy, r, a0, a1, n) => [...Array(n + 1)].map((_, i) => { const a = (a0 + (a1 - a0) * i / n) * RAD; return [cx + r * Math.sin(a), cy + r * Math.cos(a)]; });          // angles as compass bearings from the middle
const LEG = 290, T0 = [-195, 1], R = 160, TC = [T0[0] + R * Math.sin((LEG + 90) * RAD), T0[1] + R * Math.cos((LEG + 90) * RAD)];
const TURN = arc(TC[0], TC[1], R, 200, 295, 64), OUT = TURN[TURN.length - 1], OUTB = 25;
const ship = [[950, -100], [83, -100], [-195, 1], ...TURN.slice(1)]; { const t = (219 - OUT[1]) / Math.cos(OUTB * RAD); ship.push([OUT[0] + t * Math.sin(OUTB * RAD), 219]); }
const SHIP = { line: ship, half: 35, bed: -10.2, side: 5, beyond: [[1010, -100], ...ship, [ship[ship.length - 1][0] + 60 * Math.sin(OUTB * RAD), 219 + 60 * Math.cos(OUTB * RAD)]] };
const BERTH = { x: -9, y: 130, pocket: [-49, 117.5, 31, 142.5], side: 3 };
const FERRY = { line: [[-9, 130], [-70, 130], ...arc(-70, 15, 115, 360, 180, 90).slice(1), [950, -100]], half: 25, bed: -10.2, side: 5 };
const SMALL = { line: bend([[-485, -219], [-503, -150], [-546, -88], [-574, -24], [-574, 44], [-545, 92], [-490, 128], [-436, 158], [-392, 190], [-366, 219]], 4), half: 15 };
const LEDGE = { x: -450, y: -40, a: 30, b: 15, top: -1.6 };
const RANGE = { front: [-720, 191.8], rear: [-782, 214.3] };

/* ---- the ground between: roads, the yard, houses. The road keeps the city's line at the edge: (207.4, 219), 18 degrees west of south */
const s18 = [Math.sin(18 * RAD), Math.cos(18 * RAD)], back = m => [207.4 - m * s18[0], 219 - m * s18[1]];
const ROAD = { id: 'road.hbm.east_bank', cls: 'paved', w: 5.6, line: [back(-40), back(-20), back(0), back(12), ...bend([back(24), [193, 178], [187.6, 160], [184, 142], [184, 126], [190, 110], [204, 99], [226, 94.4]]).slice(0)] };
const LANE = { id: 'road.hbm.shore_lane', cls: 'lane', w: 3.6, line: bend([[226, 94.4], [252, 92], [286, 95], [318, 99], [352, 99], [386, 93], [420, 80], [446, 76], [456, 90], [462, 106], [472, 120]]) };
const YARD = [[60, 108], [66, 101], [150, 101], [172, 103], [178, 112], [178, 206], [66, 206], [56, 186], [54, 170], [56, 156], [60, 152]];
const HOUSES = [
  { id: 'lot.hbm_shore_house_1', at: [246, 107], faces: 'S' }, { id: 'lot.hbm_shore_house_2', at: [276, 110], faces: 'S' }, { id: 'lot.hbm_shore_house_3', at: [304, 114], faces: 'S' }, { id: 'lot.hbm_shore_house_4', at: [404, 101], faces: 'S' }];
const FIELDS = [{ id: 'field.hbm_hay', crop: 'hay', poly: [[232, 128], [330, 130], [330, 186], [214, 186], [216, 150]] }, { id: 'field.hbm_far_hay', crop: 'hay', poly: [[350, 118], [440, 112], [452, 150], [440, 180], [350, 182]] }];
const WOODS = [{ id: 'wood.hbm_east_bank', kind: 'spruce and birch, the city’s own wood carried on', poly: [[270, 200], [330, 198], [345, 219], [268, 219]] }, { id: 'wood.hbm_bight', kind: 'spruce', poly: [[500, 136], [560, 140], [622, 134], [690, 172], [780, 196], [810, 219], [480, 219], [470, 160]] }, { id: 'wood.hbm_point', kind: 'spruce, in the lee', poly: [[-880, 196], [-812, 192], [-806, 219], [-890, 219]] }];
const FISH = [
  { id: 'fishing.hbm_mussel_bank', name: 'the mussel bank', at: [-640, 78], r: [34, 17], bed: -3.4, kind: 'musselbed', what: 'mussels on a hard shoal off the red cliff, 60 m from the small-boat way' },
  { id: 'fishing.hbm_middle_gravel', name: 'the gravel inside the ferry’s loop', at: [-62, 44], r: [42, 24], bed: -4.6, kind: 'shingle', what: 'a gravel hump; she goes round it, never over it' },
  { id: 'fishing.hbm_eelgrass', name: 'the eelgrass off the beach', at: [215, 14], r: [60, 15], bed: -2.9, kind: 'eelgrass', what: 'eelgrass on sand along the quiet shore' },
  { id: 'fishing.hbm_soft_hole', name: 'the soft hole', at: [330, -186], r: [52, 20], bed: -5.8, kind: 'mud', what: 'soft mud south of the fairway, on the way in from the East Water' }];
const BIGHT = { at: [536, 66], moorings: [[516, 62], [552, 76]], stage: { from: [484, 111], to: [497, 88] }, lamp: [486, 113] };

/* the neighbours in the shared world, the two proposals applied (docs/architecture/world-frame.md) */
const ORIGIN = [1330, 279];
const WORLD = [['region.nine_mile_creek', 0, 0, 760, 560], ['region.st_peters', 760, -200, 760, 520], ['region.rice_point', -760, -100, 760, 360], ['region.east_water', 1520, -200, 760, 520], ['region.cumberland', 0, 560, 760, 560], ['region.south_water', -820, -880, 2400, 1200], ['region.city', 1020, 858, 1280, 720], ['region.harbour_mouth', ORIGIN[0], ORIGIN[1], W, H]];
module.exports = { W, H, X0, X1, Y0, Y1, RAD, clamp, ss, lerp, hash, soft, bend, near, lengthOf, along, inside, arc, POINT, BANK, QUAY, LAND, BEACH, HOOK, LANDING, SHIP, BERTH, FERRY, SMALL, LEDGE, RANGE, ROAD, LANE, YARD, HOUSES, FIELDS, WOODS, FISH, BIGHT, ORIGIN, WORLD, TIDE: 2.2 };
