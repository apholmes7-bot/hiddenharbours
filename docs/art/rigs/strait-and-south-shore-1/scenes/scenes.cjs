'use strict';
/* node scenes/scenes.cjs <n|all> [out.png]    the key scenes, 800 x 448 px = 25 x 14 m, and three seen from farther up. Each is the region as the lists have it at that hour, and what only that moment has:
   a boat under way, a whale, rain, fog, spray. Whatever moves here and is in no list stands in MORE. */
const path = require('path'), St = require('../lib/stage.cjs'), P = require('../ground/places.cjs'), W = require('./world.cjs'), C = require('../lib/cells.cjs'), SEA = require('../lib/sea.cjs'), GR = St.LAND.GR, F = require('../ground/field.cjs'), { vn, h2 } = SEA;
const lane = (d) => { let k = d; for (let i = 0; i + 1 < P.lane.pts.length; i++) { const a = P.lane.pts[i], b = P.lane.pts[i + 1], L = Math.hypot(b[0] - a[0], b[1] - a[1]); if (k <= L) return [a[0] + (b[0] - a[0]) * k / L, a[1] + (b[1] - a[1]) * k / L]; k -= L; } return P.lane.pts[P.lane.pts.length - 1]; };
const box = (x, y, w = 25, h = 14) => [x - w / 2, x + w / 2, y - h / 2, y + h / 2], LIGHT = [2148, -95, 19];
/* a boat that moves: her wake, then herself on the sea */
const sail = (s, now, name, x, y, o = {}) => { const c = typeof name === 'string' ? C.get(name) : name; if (o.L) s.put(SEA.wake({ L: o.L, B: o.B, heading: o.head, speed: o.speed || .8 }), x, y, { flat: true, shadow: false }); s.put(c, x, y, { dy: o.dy == null ? W.heave(x, y, now) : o.dy, shadow: !!o.shadow }); return c; };
const bird = (s, name, x, y, up) => s.put(C.get(name), x, y, { lift: up, dy: -Math.round(up * 24.51), shadow: false, key: y });
const PASS = Object.assign((s, now, n) => { for (const b of BOATS[n] || []) sail(s, now, b.cell, ...b.at, b); }, {}), BOATS = {
  1: [{ cell: 'dory_motor_e', at: [2722.2, 145.2], L: 4.5, B: 1.5, head: 'E', speed: .55, draws: .4 }],
  2: [{ cell: 'dory_motor_e', at: [3405, 139.4], L: 4.5, B: 1.5, head: 'E', speed: .3, draws: .4 }],
  4: [{ cell: 'dory_motor_e_lit', at: [3313.9, 108.7], L: 4.5, B: 1.5, head: 'E', speed: .5, draws: .4 }],
  5: [{ cell: 'dory_row_e', at: [2134.9, -1013.8], L: 4.5, B: 1.5, head: 'E', speed: .22, draws: .3 }],
  6: [{ cell: 'dory_photo_e', at: [3657, -163.4], draws: .3 }],
  7: [{ cell: 'dory_photo_w', at: [3804.6, -565.4], draws: .3 }],
  8: [{ cell: 'hull:cape_islander:W:sage-green:underway', at: [3946.6, -689.2], L: 12.8, B: 4.2, head: 'W', speed: .75, draws: 1.4 }],
    10: [{ cell: 'dory_motor_w_lit', at: [1299.4, -1817], L: 4.5, B: 1.5, head: 'W', speed: .25, draws: .4 }] };
const MORE = {}, FX = {};
/* ---- weather over a finished picture: flat steps, no see-through veils but the fog's own four */
const FOAM = [[139, 160, 164], [176, 194, 196], [212, 224, 224]];
/* long rollers of a gale: dark backs, a lit lip, foam torn off to leeward */
function rollers(v, o = {}) { const { img, W: w, H: h, toMap, hi } = v, c = o.dark || [44, 66, 76]; for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const i = y * w + x; if (hi[i] > .05) continue; const [X, Y] = toMap(x >> 1 << 1, y >> 1 << 1), a = Y * 1 + X * .16 + (vn(X / 5.2, Y / 3, 81) - .5) * 3.2 + (vn(X / 1.7, Y / 1.2, 82) - .5) * .5, k = a / (o.long || 5.6), f = k - Math.floor(k), row = Math.floor(k), q = i * 4, brk = vn(X / 7.5 + row * 7.7, row * 3.1, 83); let t = null, m = 0;
    if (f > .62 && f < .9) { t = c; m = .42; } else if (f >= .9 && f < .97) { t = [96, 128, 134]; m = .55; } if (brk > .54) { const lip = .975 - (brk - .54) * .34 * (.5 + vn(X * 1.3, row, 87)); if (f >= lip && f < 1) { t = FOAM[f > .97 ? 2 : vn(X * 1.4, Y * 5, 84) > .5 ? 2 : vn(X * 1.4, Y * 5, 84) > .3 ? 1 : 0]; m = 1; } else if (f < .5 * (brk - .34) && vn(X / 1.9, Y * 3.4, 85) > .56) { t = FOAM[vn(X / 1.9, Y * 3.4, 85) > .72 ? 1 : 0]; m = .85; } } else if (f < .5 && vn(X / 3.1 + 9, Y * 2.2, 86) > .8) { t = FOAM[0]; m = .5; }
    if (t) for (let e = 0; e < 3; e++) img[q + e] += (t[e] - img[q + e]) * m; } }
/* spray flung from a place, thrown up and blown to leeward (east): solid drops of two and three pixels */
function spray(v, x, y, z, n, o = {}) { const { img, W: w, H: h, toPx } = v, [px, py] = toPx(x, y), R = o.r || 2.4; for (let k = 0; k < n; k++) { const t = h2(k, 1, o.seed || 91), a = h2(k, 2, 91) * Math.PI, r = R * Math.sqrt(t), X = Math.round(px + (Math.cos(a) * r * .8 + r * (o.wind == null ? .7 : o.wind)) * 32), Y = Math.round(py - (z + Math.sin(a) * r) * 24.51), s = t < .35 ? 4 : t < .7 ? 3 : 2, c = FOAM[t < .5 ? 2 : 1]; for (let j = 0; j < s; j++) for (let i = 0; i < s + (t < .4 ? 2 : 0); i++) { const u = X + i, e = Y + j; if (u >= 0 && e >= 0 && u < w && e < h) img.set(c, (e * w + u) * 4); } } }
/* the beam of a far light, swept over the water: a wedge in two flat steps that only lifts the sea a little */
function beam(v, at, bearing, width, k = .16) { const { img, W: w, H: h, toMap } = v, C0 = [255, 240, 196], dir = bearing * Math.PI / 180; for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const [X, Y] = toMap(x, y), a = Math.atan2(X - at[0], Y - at[1]) - dir, e = Math.abs(a) / width + 0; if (e > 1) continue; const m = e < .5 ? k : k * .5, i = (y * w + x) * 4; for (let c = 0; c < 3; c++) img[i + c] += (C0[c] - img[i + c]) * m; } }
/* a star path under a lamp on open water: short level strokes that narrow toward the eye */
function path_(v, x, y, z, col, len = 5, seed = 1) { const { img, W: w, H: h, toPx, hi } = v, [px, py] = toPx(x, y); for (let r = 2; r < len * 32; r += 2) { const f = r / (len * 32), W2 = (3 + 9 * h2(r, seed, 92)) * (1 - f * .55), sh = (h2(r, seed, 93) - .5) * 12 * (.4 + f); if (h2(r, seed, 94) < .25 + f * .45) continue; const Y = Math.round(py + r); for (let i = -W2; i <= W2; i++) { const X = Math.round(px + sh + i); if (X < 0 || Y < 0 || X >= w || Y >= h - 1 || hi[Y * w + X] > .1) continue; const q = (Y * w + X) * 4, m = Math.abs(i) < W2 * .5 && f < .5 ? .7 : .38; for (let c = 0; c < 3; c++) img[q + c] += (col[c] - img[q + c]) * m; } } }
/* ---- 1 last sight of East Point */
MORE[1] = (s) => { bird(s, 'gull_glide_w', 2716.6, 150.2, 2.6); bird(s, 'gull_fly_e', 2714, 147.4, 1.8); bird(s, 'gull_glide_w', 2735.4, 152.9, 1.6); s.put(C.get('gull_float'), 2736.2, 145.1, { shadow: false }); };
FX[1] = (v) => beam(v, LIGHT, Math.atan2(2728 - LIGHT[0], 146.4 - LIGHT[1]) * 180 / Math.PI, .0036, .16);
/* ---- 2 the light vessel close to */
MORE[2] = (s) => { bird(s, 'gull_fly_e', 3429.6, 144.2, 1.2); s.put(C.get('gull_float'), 3428.2, 143.8, { shadow: false }); };
/* ---- 3 two ferries meet: 12:20, 809 m from the harbour's door */
const MEET = (() => { const [x, y] = lane(809), t = Math.atan2(90 - 179, 3380 - 2400); return { out: [x + 4 + 26 * Math.sin(t), y - 26 * Math.cos(t)], home: [x - 4 - 26 * Math.sin(t), y + 26 * Math.cos(t)], mid: [x, y] }; })();
const FERRY = { out: 'ship:ferry_a:W:reverse=true:loadReversed=true', home: 'ship:ferry_b:W' };
MORE[3] = (s, now) => { sail(s, now, FERRY.home, ...MEET.home, { L: 58, B: 15, head: 'W', speed: .55, dy: 0 }); sail(s, now, FERRY.out, ...MEET.out, { L: 58, B: 15, head: 'E', speed: .55, dy: 0 }); const [x, y] = MEET.mid; for (const [n, a, b, u] of [['gull_glide_w', -38, 8, 6], ['gull_fly_e', 30, -4, 4], ['gull_glide_w', 21, 14, 9], ['gull_fly_e', -20, -6, 3]]) bird(s, n, x + a, y + b, u); };
/* ---- 4 a tanker at night from a small boat: she comes home, bow west */
const TANK = [3256, 111.5]; MORE[4] = (s, now) => { sail(s, now, 'ship:tanker:W', ...TANK, { L: 110, B: 17.4, head: 'W', speed: .32, dy: 0 }); };
FX[4] = (v) => { path_(v, 3311, 106.4, .4, [255, 246, 214], 3, 9); for (const x of [3293.8, 3295.9, 3298, 3300]) path_(v, x, 105.6, .2, [255, 205, 128], .9, x | 0); path_(v, 3312.4, 107.8, .9, [255, 240, 200], 2, 5); };
/* ---- 5 fog and a bell */
/* fog near to: level layers, seven thicknesses, each a little lighter; thin where the eye stands */
const inFog = (v, o) => { const { img, W: w, H: h, toMap } = v, C0 = o.colour || [190, 200, 202]; for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const [X, Y] = toMap(x >> 1 << 1, y >> 1 << 1), q = (vn(X / 13 + 1.6 * vn(X / 9, Y / 1.6, 61), Y / 1.5, 62) - .5) * .34 + (vn(X / 4.6, Y / .55, 63) - .5) * .13 + o.thick(X, Y), k = Math.max(0, Math.min(7, Math.floor(q * 9))), i = (y * w + x) * 4, m = [0, .16, .3, .43, .55, .66, .76, .84][k]; for (let c = 0; c < 3; c++) img[i + c] += (C0[c] - img[i + c]) * m; } };
MORE[5] = (s) => { s.put(C.get('loon_float'), 2146.6, -1015.4, { shadow: false }); };
FX[5] = (v) => inFog(v, { thick: (X, Y) => .2 + .062 * Math.max(0, Math.hypot((X - 2137.6) * .72, (Y + 1012) * 1.25) - 3.2) });
/* ---- 6 the rock */
MORE[6] = (s) => { for (const [n, x, y, u] of [['gannet_glide_e', 3655, -161, 5], ['gannet_fly_se', 3674.4, -163.6, 2.2], ['kittiwake_fly', 3668, -163.2, 1.4], ['gannet_glide_w', 3661.4, -163.4, 2], ['kittiwake_glide', 3656, -161, 1.6], ['murre_fly', 3664.6, -164.4, .5], ['murre_fly_w', 3670.6, -162.4, .7], ['kittiwake_fly', 3676, -159.6, 5]]) bird(s, n, x, y, u); s.put(C.get('murre_raft'), 3671.6, -164, { shadow: false }); };
/* ---- 7 a whale to photograph: her pivot 10.5 m from the dory */
const WATER = '#2b5265', beast = (s, c, x, y, q = {}) => { if (c.under && !c.under.empty) s.put(c.under, x, y, { flat: true, shadow: false }); s.put(c, x, y, Object.assign({ shadow: false }, q)); };
MORE[7] = (s) => { const K = require('../lib/wild.cjs'), X = 3793.6, Y = -558.9; beast(s, K.mammal('humpback', 'roll', 4, 'E', { water: WATER }), X, Y); const b = K.rig('humpback').anchor(2, { anim: 'roll', frame: 2 }, 'blowhole'); s.put(K.mark('blow_humpback', 4), X, Y, { shadow: false, key: Y - .1, dx: Math.round(b.dx), dy: Math.round(b.dy) });
  const X2 = 3806.4, Y2 = -558.6; s.put(K.mark('footprint', 3), X2 - 1.4, Y2 - 2.6, { flat: true, shadow: false }); beast(s, K.mammal('humpback', 'tail_up', 4, 'N', { water: WATER, deep: .8 }), X2, Y2); bird(s, 'shearwater_glide', 3796.2, -564.8, .5); bird(s, 'shearwater_glide', 3793.6, -565.9, .4); };
/* ---- 8 a gale in the lane */
MORE[8] = (s) => { bird(s, 'shearwater_glide_w', 3934.6, -690.4, .8); }; FX[8] = (v) => { rollers(v); spray(v, 3940.4, -689.4, .5, 170, { r: 3 }); spray(v, 3941.6, -690.6, .2, 90, { r: 1.7, seed: 93 }); spray(v, 3938, -686.3, .3, 60, { r: 1.5, seed: 94 }); SEA.rain(v, { lean: 1.25, per: 300 }); };
/* ---- 9, 10 the cove */
MORE[9] = (s) => { bird(s, 'gull_glide_w', 1298.6, -1805, 3); };
MORE[10] = () => {}; FX[10] = (v) => { path_(v, 1302.4, -1821.2, 1.6, [255, 240, 200], 2.4, 7); };
/* ---- farther up */
MORE[11] = (s, now) => { sail(s, now, 'ship:coastal_packet:W', 3389, 178.5, { L: 60, B: 10.4, head: 'W', speed: .5, dy: 0 }); PASS(s, now, 2); bird(s, 'gull_glide_w', 3437, 170, 5); bird(s, 'gull_fly_e', 3446, 158, 3); };
MORE[12] = (s, now) => { sail(s, now, 'dory_row_sw', 1330.5, -1829.5, { L: 4.5, B: 1.5, head: 'SW', speed: .2 }); };
MORE[13] = (s, now) => { sail(s, now, 'hull:lobster_inshore:W:pearl:underway', 3262, -1008, { L: 8.6, B: 3.46, head: 'W', speed: .7 }); };
const wall = (x, y) => F.fog ? F.fog(x, y, 9) : 0;
FX[13] = (v) => { const { img, W: w, H: h, toMap } = v, C0 = [[150, 166, 172], [172, 186, 190], [192, 203, 205], [208, 216, 216], [222, 228, 226]]; for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const [X, Y] = toMap(x >> 1 << 1, y >> 1 << 1), f = wall(X, Y) * 1.1 + (vn(X / 11 + vn(X / 6, Y / 4, 61) * 1.6, Y / 4.6, 62) - .5) * .5 + (vn(X / 3.6, Y / 1.5, 63) - .5) * .16; const k = f < .14 ? -1 : f < .3 ? 0 : f < .5 ? 1 : f < .7 ? 2 : f < .9 ? 3 : 4; if (k < 0) continue; const i = (y * w + x) * 4, m = [.4, .62, .8, .92, .97][k]; for (let c = 0; c < 3; c++) img[i + c] += (C0[k][c] - img[i + c]) * m; } };
const NOW = { 1: { t: 19.4, season: 'summer' }, 2: { t: 11, season: 'summer' }, 3: { t: 12.33, season: 'summer', sea: 1 }, 4: { t: 23, season: 'summer' }, 5: { t: 7, season: 'summer', wx: 'fog', lean: '_l' }, 6: { t: 10, season: 'summer' }, 7: { t: 14, season: 'summer' }, 8: { t: 13, season: 'autumn', wx: 'gale', sea: 6 }, 9: { t: 10, season: 'summer' }, 10: { t: 21, season: 'autumn', tide: 2.1 }, 11: { t: 15, season: 'summer' }, 12: { t: 9.5, season: 'autumn' }, 13: { t: 13, season: 'summer' } };
P.scenes = [
  { id: 'scene.strait.last_sight', n: 1, name: 'Last sight of East Point', box: box(2726.2, 147.4), hour: 'dusk' }, { id: 'scene.strait.light_vessel', n: 2, name: 'The light vessel, close to', box: box(3424.7, 153.4), hour: 'breeze' }, { id: 'scene.strait.ferries', n: 3, name: 'Two ferries meet, from farther up', box: box(MEET.mid[0], MEET.mid[1] + 5, 150, 84), hour: 'breeze', half: 3 },
  { id: 'scene.strait.tanker_night', n: 4, name: 'A tanker at night, from a small boat', box: box(3304.5, 112.9), hour: 'night' }, { id: 'scene.bank.bell', n: 5, name: 'Fog, and a bell', box: box(2138.6, -1011.4), hour: 'grey' }, { id: 'scene.strait.bird_rock', n: 6, name: 'The bird rock', box: box(3665.4, -158), hour: 'breeze' },
  { id: 'scene.strait.whale', n: 7, name: 'A whale to photograph', box: box(3799, -561), hour: 'breeze' }, { id: 'scene.strait.gale', n: 8, name: 'A gale in the lane', box: box(3943.4, -688), hour: 'gale' }, { id: 'scene.shore.cove_day', n: 9, name: 'The cove by day', box: box(1286.4, -1806.2), hour: 'breeze' }, { id: 'scene.shore.cove_night', n: 10, name: 'The cove at night, one window', box: box(1289.6, -1811.1), hour: 'night' },
  { id: 'scene.strait.roads_part', n: 11, name: 'Where the roads part, from farther up', box: box(3408, 162, 100, 56), hour: 'breeze', half: 2 }, { id: 'scene.shore.wall', n: 12, name: 'Burnt Point and the wall, from farther up', box: box(1300, -1820, 100, 56), hour: 'breeze', half: 2 }, { id: 'scene.bank.fog_wall', n: 13, name: 'The fog stands as a wall, from farther up', box: box(3250, -1012, 100, 56), hour: 'breeze', half: 2 } ];
/* a picture from farther up is drawn at full size and taken down two or three to one, each pixel the middle of its four or nine */
function half(r, n = 2) { const w = Math.floor(r.w / n), h = Math.floor(r.h / n), px = Buffer.alloc(w * h * 4), d = n * n; for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) for (let c = 0; c < 4; c++) { let t = 0; for (let v = 0; v < n; v++) for (let u = 0; u < n; u++) t += r.px[((y * n + v) * r.w + x * n + u) * 4 + c]; px[(y * w + x) * 4 + c] = Math.round(t / d); } return { w, h, px, lamps: r.lamps }; }
function scene(n, b, o = {}) { const q = P.scenes[n - 1], now = Object.assign({ wx: q.hour }, NOW[n], o.now), s = St.open(b || q.box, o.hour || q.hour, { season: now.season, tide: o.tide == null ? now.tide : o.tide }); W.all(s, now); if (!o.bare) { PASS(s, now, n); if (MORE[n]) MORE[n](s, now); } const r = s.finish(FX[n] && !o.bare && ((v) => FX[n](v, s))); return q.half && !b ? half(r, q.half) : r; }
const file = (n) => path.join(__dirname, `scene-${String(n).padStart(2, '0')}-${P.scenes[n - 1].id.split('.').pop()}.png`);
module.exports = { scene, NOW, MORE, FX, BOATS, MEET, FERRY, TANK, LIGHT, lane, half, file, rollers, spray, path_ };
if (require.main === module) { const [, , n, out, ...b] = process.argv; for (const k of n === 'all' ? P.scenes.map(q => q.n) : n.split(',').map(Number)) { const t = Date.now(), r = scene(k, b.length === 4 ? b.map(Number) : null), f = out || file(k); St.save(f, r); console.log(k, path.basename(f), r.w, r.h, 'lamps ' + r.lamps, Date.now() - t, 'ms'); } }
