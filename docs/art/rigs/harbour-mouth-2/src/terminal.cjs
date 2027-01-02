'use strict';
/* THE FERRY TERMINAL, one plan for both shores. The hinge frame: origin on the span's hinge line at its middle, x inland (east), y north, z above mean water.
   Here the hinge stands at region (60, 130). The far shore lays the same plan with its own hinge; there her stern meets the shore and her port side faces south,
   so the span's foot way is the south one (footSide 'S') and the waiting room, the walk and the lanes are the same plan turned over (y -> -y). */
const L = require('./lines.cjs'), { bend, arc, RAD } = L, HINGE = [60, 130, 3.4], T = L.TIDE;
const SPAN = { len: 37, z: 3.4, car: 6.8, foot: 1.5, gap: .3, rail: 1.1, toe: 1.055, th: .9, lift: 'towers', tower: { x: -33.4, yCar: -5.0, yFoot: 7.0, top: 11.2, beam: 9.6 }, steps: 9 };
/* the span at any tide: the hinge pin slides, so the lip always ends 37.0 m out in plan */
const spanAt = tide => { const lip = SPAN.toe + tide, drop = SPAN.z - lip; return { tide, lip, drop, slope: drop / SPAN.len, oneIn: drop ? SPAN.len / Math.abs(drop) : Infinity, deg: Math.atan2(drop, SPAN.len) / RAD, z: x => SPAN.z + drop * x / SPAN.len }; };
const TIDES = [...Array(9)].map((_, i) => +(T - i * T / 4).toFixed(3));          // 0 high .. 8 low
const SHIP = { x: -69, y: 0, half: 7.6, len: 58, toe: 32.17, bollards: [[27.3, 4.25], [16, 6.05], [-16, 6.05], [-27.3, 4.25]] };
const DOLPHINS = [
  { id: 'south_inner', kind: 'breasting', at: [-49, -9.35] }, { id: 'south_mid', kind: 'breasting', at: [-69, -9.35] }, { id: 'south_outer', kind: 'breasting', at: [-89, -9.35] },
  { id: 'north_inner', kind: 'breasting', at: [-49, 9.35] }, { id: 'north_outer', kind: 'breasting', at: [-89, 9.35], lamp: 'red' },
  { id: 'west_north', kind: 'mooring', at: [-106, 14] }, { id: 'west_south', kind: 'mooring', at: [-106, -14], lamp: 'green' }];
const WALL = { x0: -86, x1: -52, y: 7.85, z0: -1.6, z1: 4.6 }, CATWALK = { z: 4.0, w: 1.2, line: [[0, 11.4], [-46.6, 11.4], [-91.4, 11.4]], spurs: [] };
const LINES = [['stern head', [-96.3, 4.25], 'west_north'], ['stern head', [-96.3, -4.25], 'west_south'], ['stern quarter', [-85, 6.05], 'north_outer'], ['stern quarter', [-85, -6.05], 'south_outer'], ['bow quarter', [-53, 6.05], 'north_inner'], ['bow quarter', [-53, -6.05], 'south_inner'], ['bow head', [-41.7, 4.25], 'quay_north'], ['bow head', [-41.7, -4.25], 'quay_south']];
const QUAYBOLL = [{ id: 'quay_north', at: [-1.2, 10] }, { id: 'quay_south', at: [-1.2, -9.4] }];
const TRUCK = { id: 'truck', n: 0, y: 3.25, w: 3.5, x0: 36, len: 50 }, LANES = [TRUCK, ...[1, 2, 3, 4, 5, 6].map((n) => ({ id: 'lane_' + n, n, y: 3.5 + 3 * n, w: 3, x0: 36, len: 42 }))];
const BOOTH = { at: [99, 1.55], size: [3.2, 2.2], sill: 1.15, truckSill: 2.0, z: 3.4 }, ROOM = { at: [15, 32], size: [18, 10], wall: 3.4, doors: { yard: [24, 31], walk: [6, 29] } };
const ENTRY = 5.5, EXIT = -4.5, LOOP = { n: 69.5, s: 36.5, y: 53, cx: 51, r: 16.5, w: 7.4, apron: 6.4 };
/* the ways a wheel follows: the guide of the leading axle's middle, in the hinge frame */
const road = m => { const p = L.along(L.ROAD.line, m); return [p.x - 60, p.y - 130, p.brg]; }, roadLen = L.lengthOf(L.ROAD.line);
const side = (m, off) => { const [x, y, b] = road(m); return [x + off * Math.cos(b * RAD), y - off * Math.sin(b * RAD)]; };          // off > 0: the right hand going out from the city
const inbound = []; for (let m = 22; m < 200; m += 4) { const p = side(m, 1.5); if (p[1] < 23) break; inbound.push(p); }
const WAYS = {
  in: [...inbound, ...arc(108, 20.5, 15, 90, 180, 14), [100, 5.5], [92, 5.5]],
  outEnd: [[4, -1.7], [14, -4.5], [30, -4.5], [106, -4.5], ...arc(106, 14.5, 19, 180, 90, 16).slice(1)],
};
const smooth = (P, st) => bend(P, st || 2);
WAYS.inLine = smooth(WAYS.in.filter((p, i, a) => !i || Math.hypot(p[0] - a[i - 1][0], p[1] - a[i - 1][1]) > 1.5));
WAYS.toLane = n => { const l = LANES[n], tail = l.x0 + l.len; return smooth([[100, ENTRY], [94, ENTRY + (l.y - ENTRY) * .04], [tail + (94 - tail) * .5, ENTRY + (l.y - ENTRY) * .5], [tail - 1, l.y - (l.y - ENTRY) * .02], [tail - 9, l.y], [l.x0 + 2, l.y]]); };
WAYS.aboard = (n, deckX = 0) => { const l = LANES[n]; return smooth([[l.x0 + 6, l.y], [l.x0, l.y], [22, l.y * .56 + .7], [9, 1.2], [0, .8], [-12, deckX * .4], [-37, deckX * .9], [-46, deckX], [-100, deckX]]); };
WAYS.off = smooth([[-100, 0], [-46, 0], [-37, -.4], [-10, -.9], [8, -1], [20, -3.4], [32, EXIT], [60, EXIT], [106, EXIT], ...arc(106, 14.5, 19, 180, 90, 16).slice(2)]); { const e = []; for (let m = 200; m > 10; m -= 4) { if (m > roadLen) continue; const p = side(m, -1.5); if (p[1] > 20) e.push(p); } WAYS.off.push(...e); }
/* two straight lines joined by a turn of r metres */
const fillet = (A, C, B, r) => { const u = [A[0] - C[0], A[1] - C[1]], v = [B[0] - C[0], B[1] - C[1]], a = Math.hypot(...u), b = Math.hypot(...v), th = Math.acos((u[0] * v[0] + u[1] * v[1]) / a / b), t = r / Math.tan(th / 2), p = [C[0] + u[0] / a * t, C[1] + u[1] / a * t], q = [C[0] + v[0] / b * t, C[1] + v[1] / b * t], m = [(u[0] / a + v[0] / b), (u[1] / a + v[1] / b)], ml = Math.hypot(...m), o = [C[0] + m[0] / ml * r / Math.sin(th / 2), C[1] + m[1] / ml * r / Math.sin(th / 2)], a0 = Math.atan2(p[1] - o[1], p[0] - o[0]); let d = Math.atan2(q[1] - o[1], q[0] - o[0]) - a0; while (d > Math.PI) d -= 2 * Math.PI; while (d < -Math.PI) d += 2 * Math.PI; return [...Array(11)].map((_, i) => [o[0] + r * Math.cos(a0 + d * i / 10), o[1] + r * Math.sin(a0 + d * i / 10)]); };
WAYS.loop = smooth([[128, LOOP.n + 1], [110, LOOP.n], [LOOP.cx, LOOP.n], ...arc(LOOP.cx, LOOP.y, LOOP.r, 0, -180, 16).slice(1), [80, LOOP.s], [112, LOOP.s]]);
const FOOT = [[84, 28.4], [60, 28.4], [40, 28.4], [26.5, 29], [24, 31], [15, 31], [6, 29], [2.4, 28], [2.2, 16], [2, 6.2], [0, 4.45], [-33, 4.45], [-36.6, 2.7], [-40, 2.6]], FOOTW = 3.0;
const CROSS = [{ id: 'crossing_loop', at: [54, 36.5], along: 'y', len: 7.4, w: 3 }, { id: 'crossing_mouth', at: [121, 36.5], along: 'y', len: 7.4, w: 3 }];
const PARK = [...Array(6)].map((_, i) => ({ id: 'bay_' + (i + 1), at: [68 + i * 2.8, 62.6], size: [2.8, 5.4], dir: 4 }));
const W = 'warm', LAMPS = [
  ...[[2.8, 9.4], [2.8, 22.5], [32, 26], [48, 26], [64, 26], [80, 26]].map((p, i) => ({ id: 'walk_' + (i + 1), kind: 'pole', at: p, h: 4.2, colour: W, reach: 9 })),
  ...[[32, -9], [58, -9], [84, -9], [104, 12.6], [118, -9], [118, 31], [118, 60], [92, 75], [60, 75], [29.6, 64], [47, 11], [73, 11]].map((p, i) => ({ id: 'yard_' + (i + 1), kind: 'mast', at: p, h: 7.5, colour: W, reach: 14 })),
  { id: 'span_in_n', kind: 'span', at: [-1, 5.3], h: 3.6, colour: W, reach: 8 }, { id: 'span_mid', kind: 'span', at: [-12, 5.3], h: 3.4, colour: W, reach: 8 }, { id: 'span_mid_2', kind: 'span', at: [-23, 5.3], h: 3.4, colour: W, reach: 8 }, { id: 'span_out', kind: 'tower', at: [-33.4, 7.0], h: 8.2, colour: W, reach: 12 }, { id: 'span_out_s', kind: 'tower', at: [-33.4, -5.0], h: 8.2, colour: W, reach: 12 },
  { id: 'booth', kind: 'eave', at: [99, 3], h: 2.7, colour: W, reach: 6 }, { id: 'room_yard', kind: 'eave', at: [24.4, 31], h: 2.7, colour: W, reach: 6 }, { id: 'room_walk', kind: 'eave', at: [5.6, 29], h: 2.7, colour: W, reach: 6 }, { id: 'room_front', kind: 'eave', at: [15, 26.6], h: 2.9, colour: W, reach: 6 },
  { id: 'dolphin_red', kind: 'mark', at: [-89, 9.35], h: 6.4, z: 0, colour: 'red', reach: 5 }, { id: 'dolphin_green', kind: 'mark', at: [-106, -14], h: 5.8, z: 0, colour: 'green', reach: 5 }, { id: 'catwalk_1', kind: 'span', at: [-20, 12.1], h: 3.2, colour: W, reach: 7 }, { id: 'catwalk_2', kind: 'span', at: [-70, 12.1], h: 3.2, colour: W, reach: 7 }];
/* this shore's own two, on the road down from the city; the far shore sets its own */
const APPROACH = [[152.6, 86], [144, 62], [133.6, 36]].map((p, i) => ({ id: 'road_' + (i + 1), kind: 'mast', at: p, h: 7.5, colour: W, reach: 14 }));
const SMALL = [{ id: 'chock_rack', at: [31, -7.6] }, { id: 'chain_box', at: [29, -7.6] }, { id: 'salt_box', at: [27.6, 25] }, { id: 'ring_1', at: [.6, 8.2] }, { id: 'ring_2', at: [.6, 20] }, { id: 'ring_3', at: [.6, -7] }, { id: 'bench_1', at: [70, 30.4] }, { id: 'bench_2', at: [44, 30.4] }, { id: 'shelter', at: [74, 30.8] }];
const toRegion = ([x, y]) => [HINGE[0] + x, HINGE[1] + y];
/* the ground of the yard: what lies at a point of the hinge frame. Painted by scenes/yard.cjs, one rule at both scales */
/* nothing of the yard lies beyond the road: its asphalt ends with the road */
const ROADX = (() => { const P = require('./lines.cjs').ROAD.line; return y => { const Y = y + 130; for (let i = 0; i + 1 < P.length; i++) if ((P[i][1] - Y) * (P[i + 1][1] - Y) <= 0 && P[i][1] !== P[i + 1][1]) return P[i][0] + (P[i + 1][0] - P[i][0]) * (Y - P[i][1]) / (P[i + 1][1] - P[i][1]) - 60; return 1e9; }; })();
/* the road is wider where the longest lorry swings out of the loop */
const WIDE = 3.5;
function surface(x, y) { if (x > 110 && y > 18 && y < 90) { const e = x - ROADX(y), g = Math.exp(-(((y - 50) / 15) ** 2)); if (Math.abs(e) < 3 + WIDE * g) return 'road'; if (e > 0) return null; } else if (x > 110 && x > ROADX(y) + 3.4) return null;
  if (x < 0 || x > 150 || y < -26) return null;
  if (x < 6 && y > -14 && y < 25.6) return x < 4 && y > 4.6 ? 'walk' : 'apron';
  if (y > 25.6 && y < 32.8 && x < 116) return x > 24 || y < 27 ? 'walk' : null;
  const lx = LOOP, dx = Math.min(0, x - lx.cx), rr = Math.hypot(dx, y - lx.y), e = Math.abs(rr - lx.r), u = x - (y > lx.y ? 121 : 110), fl = u > 0 ? .055 * u * u : 0; if ((y > 32.6 || x > 116) && y > 24 && x < 150) { if (e < lx.w / 2 + Math.min(11, fl)) return 'road'; if (x < lx.cx + 14 && rr > lx.apron && rr < lx.r) return 'apronstone'; if (e < lx.w / 2 + Math.min(11, fl) + .35 && x < 140) return 'kerb'; }
  if (x > 66.4 && x < 83.6 && y > 59.8 && y < 66) return 'bay';
  if (x < 38 && y > -8 && y < 25) return 'yard'; if (y > -8 && y < 23.2 && x < 88) return 'yard'; if (y > -8 && y < 14 && x < 112) return 'yard'; if (x < 124 && y > -8 && y < 24 && (y < 4 || Math.hypot(x - 106, y - 22) > 9)) return 'yard';
  return null; }
/* the whole round, from the road and back to it, for the longest lorry */
{ const a = side(24, .8), b = side(52, .8), d = [(b[0] - a[0]) / 28, (b[1] - a[1]) / 28], k = (LOOP.n + .4 - a[1]) / d[1], X = [a[0] + d[0] * k, LOOP.n + .4], e = side(92, -1.6), f = side(64, -1.6), g = [(f[0] - e[0]), (f[1] - e[1])], q = (LOOP.s - .6 - e[1]) / g[1], Z = [e[0] + g[0] * q, LOOP.s - .6]; WAYS.round = smooth([a, side(27, .8), side(30, .8), side(33, .8), ...fillet(a, X, [100, LOOP.n + .4], 15), [112, LOOP.n], ...[80], ].filter(Array.isArray).concat([[80, LOOP.n], [LOOP.cx, LOOP.n], ...arc(LOOP.cx, LOOP.y, LOOP.r, 0, -180, 16).slice(1), [80, LOOP.s], [104, LOOP.s - .4], ...fillet([90, LOOP.s - .6], Z, side(46, -1.6), 17), side(43, -1.6), side(40, -1.6), side(37, -1.6), side(34, -1.6)])); }
module.exports = { HINGE, SPAN, spanAt, TIDES, SHIP, DOLPHINS, WALL, CATWALK, LINES, QUAYBOLL, LANES, TRUCK, BOOTH, ROOM, ENTRY, EXIT, LOOP, WAYS, FOOT, FOOTW, CROSS, PARK, LAMPS, APPROACH, SMALL, toRegion, surface };
