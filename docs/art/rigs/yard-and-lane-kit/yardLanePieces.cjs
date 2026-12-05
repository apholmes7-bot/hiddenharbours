'use strict';
/* YARD AND LANE PIECES: ground and yard pieces that run both ways (east-west AND north-south), for house yards and
   residential lanes. Plan metres in (e east, n north, z up), pictures out at 32 px a metre, the 40 degree camera.
   Node 18+, built-ins only. Every piece is a function of nothing but the constants below, so a bake is byte for byte.

   Families
     flagPath   1 m wide flagstone footpath: straight EW / NS bays (1 m), four corners, four tees, four ends, a cross
     lane       3 m wide gravel residential lane: straight EW / NS bays (3 m), four bends, four tees, four ends, a cross,
                and a parking pad 3 x 5 m (both ways round)
     picket     white picket fence: EW / NS bays (1 m), the same bays with a post in the middle (every second bay), a post
                (corners, ends, gate posts), a gate leaf EW / NS
     hedge      clipped privet 1.5 m high, 0.9 m deep: EW / NS bays (1 m), four corners, a south end
     hedgeLow   clipped box 1.0 m high, 0.7 m deep: the same set
     mailbox    single post box turned to a north-south lane (door east, door west) in white, black, cedar; the three-box
                plank on posts turned the same way

   East-west pieces stand upright, drawn exactly as the Shore Lane rows (picket fence, privet hedge) and the town rows (box
   hedge) are, so a run can turn from one of those rows into these pieces: same heights, same build, same tones (read off
   their pictures; see README). North-south pieces lean (LEAN below). Faces are flat; the only texture is flat cells of one
   tone up or down, each a block several pixels across. */
const R = require('./lib/raster.cjs');
const { hex, hsh, DEPTH, PPM, canvas, floorFrame } = R;

// ---- tones ---------------------------------------------------------------------------------------------------------------
const T = {
  // flagstone: the plaza kit's 'tile' ramp (nmcStores.js RAMP.tile), one flat tone a slab
  slab: ['#b5b2a7', '#a29f95', '#8e8b82'].map(hex),
  // gravel: the lane, light stones, dark stones, the wheel tracks
  gBase: hex('#9e9481'), gLight: hex('#b4ab97'), gDark: hex('#7f7564'), gTrack: hex('#8f8573'),
  // picket (Shore Lane picketFence, trimW, as baked): face, shaded face, cap rim, cap top, the lit east face of a NS bay
  pkFace: hex('#a1aaab'), pkRail: hex('#8a9293'), pkTop: hex('#ceccc3'), pkCap: hex('#f0ede3'), pkLit: hex('#b4babb'), iron: hex('#585c5b'),
  // privet (Shore Lane hedge, as baked): top, south face, east face (one step lighter: the lit face), the ledge under the
  // clipped top and the mulch foot
  privet: { top: ['#587b59', '#698f68', '#7a9f77'].map(hex), s: ['#294533', '#31513a', '#3b6043'].map(hex), e: ['#31513a', '#3b6043', '#4c6a4d'].map(hex),
    ledge: hex('#21392d'), mulch: hex('#302821') },
  // box hedge (town props hedge, as baked)
  box: { top: ['#425b44', '#4f6c4f', '#5e7e5b'].map(hex), s: ['#25412f', '#2d4f36', '#385d3e'].map(hex), e: ['#2d4f36', '#385d3e', '#425b44'].map(hex) },
  // post boxes (town props mailbox, as baked): face, top, shade
  mail: {
    white: { face: hex('#a0a69e'), top: hex('#d7d8cd'), mid: hex('#bfc2b7'), shade: hex('#848c87'), post: 'white' },
    black: { face: hex('#2f3538'), top: hex('#585c5b'), mid: hex('#474c4d'), shade: hex('#23292d'), post: 'white' },
    cedar: { face: hex('#816142'), top: hex('#b79266'), mid: hex('#9f7c56'), shade: hex('#685139'), post: 'cedar' },
    galv: { face: hex('#8c8f87'), top: hex('#ced0cb'), mid: hex('#979fa1'), shade: hex('#757973') },
    navy: { face: hex('#35496d'), top: hex('#64799e'), mid: hex('#4d6085'), shade: hex('#2a3a58') },
    barn: { face: hex('#813e38'), top: hex('#bc6d5e'), mid: hex('#9c5248'), shade: hex('#6a322d') },
  },
  postW: { face: hex('#a0a69e'), top: hex('#d7d8cd'), shade: hex('#848c87') }, postC: { face: hex('#816142'), top: hex('#b79266'), shade: hex('#685139') },
  drift: { face: hex('#787b74'), top: hex('#abaa9f'), shade: hex('#656863') }, flag: { face: hex('#b02b2c'), top: hex('#c9403d') },
};

/* ---- THE SHARED LEAN ------------------------------------------------------------------------------------------------------
   One value for every north-south standing piece, fence and hedge alike, offered to every kit whose north-south pieces must
   meet these: the top leans WEST 10 px for every metre of height,   x = 32 e - 10 (z - hinge),   so the run's east face
   shows beside its top. East-west pieces do not lean: they stand upright, as the Shore Lane and town rows do. The hinge is
   the height that stands straight over the ground point: the ground for a hedge, 0.5 m (the rails' mid height) for a fence,
   so a north-south fence's rails land on its upright posts. Posts and mailboxes always stand upright. */
const LEAN = { px: 10, hinge: { hedge: 0, fence: 0.5 } };

const mod = (a, m) => ((a % m) + m) % m, clamp = (v, a, b) => Math.max(a, Math.min(b, v));

// ---- a cleanup every picture gets: a pixel with no neighbour of its own tone takes its neighbours' tone (the no-noise rule) -----
function settle(pic) {
  // a pixel with no neighbour (left, right, up, down) of its own tone is a speck: it takes the tone most of its neighbours
  // have (empty counts as a tone, so a speck standing off a silhouette is cleared; a tie keeps the pixel filled). Repeats
  // until nothing changes. Neighbours outside the picture are not counted.
  const { w, h, rgba } = pic; let changed = true, guard = 0;
  const val = (x, y) => { const i = (y * w + x) * 4; return rgba[i + 3] ? (rgba[i] << 16) | (rgba[i + 1] << 8) | rgba[i + 2] : -1; };
  while (changed && guard++ < 12) { changed = false;
    for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const c = val(x, y); if (c < 0) continue;
      const nb = []; if (x > 0) nb.push(val(x - 1, y)); if (x < w - 1) nb.push(val(x + 1, y)); if (y > 0) nb.push(val(x, y - 1)); if (y < h - 1) nb.push(val(x, y + 1));
      if (!nb.length || nb.includes(c)) continue;
      const count = new Map(); for (const v of nb) count.set(v, (count.get(v) || 0) + 1);
      let best = null, bn = 0; for (const [v, k] of count) if (k > bn || (k === bn && best === -1 && v >= 0)) { best = v; bn = k; }
      const i = (y * w + x) * 4;
      if (best < 0) rgba[i + 3] = 0, rgba[i] = rgba[i + 1] = rgba[i + 2] = 0; else { rgba[i] = best >> 16; rgba[i + 1] = (best >> 8) & 255; rgba[i + 2] = best & 255; }
      changed = true; } }
  return pic;
}
/* texture shapes are at least two pixels each way: a pixel of one of `tones` that no 2 x 2 square of its own tone holds takes
   the tone most of its filled neighbours have. Repeats until none is left. */
function thicken(pic, tones, fallback) {   // fallback: tone -> the tone a sliver with no other neighbour takes (its face's base)
  const { w, h, rgba } = pic, set = new Set(tones.map(c => (c[0] << 16) | (c[1] << 8) | c[2])), fb = fallback || new Map();
  const val = (x, y) => (x < 0 || y < 0 || x >= w || y >= h || !rgba[(y * w + x) * 4 + 3]) ? -1 : (rgba[(y * w + x) * 4] << 16) | (rgba[(y * w + x) * 4 + 1] << 8) | rgba[(y * w + x) * 4 + 2];
  for (let pass = 0; pass < 8; pass++) { let changed = false;
    for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const c = val(x, y); if (c < 0 || !set.has(c)) continue;
      let held = false; for (const [dx, dy] of [[0, 0], [-1, 0], [0, -1], [-1, -1]]) if (val(x + dx, y + dy) === c && val(x + dx + 1, y + dy) === c && val(x + dx, y + dy + 1) === c && val(x + dx + 1, y + dy + 1) === c) held = true;
      if (held) continue;
      const count = new Map(); for (const v of [val(x - 1, y), val(x + 1, y), val(x, y - 1), val(x, y + 1)]) if (v >= 0 && v !== c) count.set(v, (count.get(v) || 0) + 1);
      let best = -1, bn = 0; for (const [v, k] of count) if (k > bn || (k === bn && v < best)) { best = v; bn = k; }
      if (best < 0) best = fb.has(c) ? fb.get(c) : -1;
      if (best < 0) continue; const i = (y * w + x) * 4; rgba[i] = best >> 16; rgba[i + 1] = (best >> 8) & 255; rgba[i + 2] = best & 255; changed = true; }
    if (!changed) break; }
  return pic;
}

// =========================================================================================================================
// FLAGSTONE FOOTPATH. Every piece is one 1 m x 1 m module: 32 px across, 21 rows up (20.57 px a metre north, rounded up so
// pieces laid at their true spacing overlap by under a row and never gap). Ground point = the module's centre: column 16,
// row 11. Row 0 is always clear (the joint above). Slabs are hand-laid rectangles, each one flat tone, with their corner
// pixels chipped and their outer edges notched in runs of 4 px / 3 rows. An open side keeps a straight joint where the next
// module starts; a closed side is the path's ragged edge. A joint is a clear pixel: the grass shows between slabs.
// =========================================================================================================================
const FP = { w: 32, h: 21, px: 16, py: 11 };
function flagModule(open, slabs, seed) {
  // open: { n, e, s, w } booleans. slabs: [x0, y0, x1, y1] inclusive, laid before edges are cut
  const { w, h } = FP, id = new Int16Array(w * h).fill(-1);
  slabs.forEach((r, k) => { for (let y = r[1]; y <= r[3]; y++) for (let x = r[0]; x <= r[2]; x++) id[y * w + x] = k; });
  const clear = (x, y) => { if (x >= 0 && y >= 0 && x < w && y < h) id[y * w + x] = -1; };
  for (let x = 0; x < w; x++) clear(x, 0);                         // the joint row above every module
  if (open.w) for (let y = 0; y < h; y++) clear(0, y);             // the joint column where the module west of it ends
  // ragged outer edges: a notch in runs (4 px along a north / south edge, 3 rows along an east / west edge)
  const notchX = (x, side) => hsh((x >> 2) & 7, side, 31) < 0.4, notchY = (y, side) => hsh(Math.floor(y / 3), side, 37) < 0.4;
  if (!open.n) for (let x = 0; x < w; x++) if (notchX(x, 1)) clear(x, 1);
  if (!open.s) for (let x = 0; x < w; x++) if (notchX(x, 2)) clear(x, h - 1);
  if (!open.w) for (let y = 0; y < h; y++) if (notchY(y, 3)) clear(0, y);
  if (!open.e) for (let y = 0; y < h; y++) if (notchY(y, 4)) clear(w - 1, y);
  // rounded outer corners where two closed sides meet (a three-pixel stair)
  const stair = (cx, cy, dx, dy) => { for (const [a, b] of [[0, 0], [1, 0], [2, 0], [0, 1], [1, 1], [0, 2]]) clear(cx + a * dx, cy + b * dy); };
  if (!open.n && !open.w) stair(0, 1, 1, 1); if (!open.n && !open.e) stair(w - 1, 1, -1, 1);
  if (!open.s && !open.w) stair(0, h - 1, 1, -1); if (!open.s && !open.e) stair(w - 1, h - 1, -1, -1);
  // chip each slab's own corners
  const chips = [];
  slabs.forEach((r, k) => { for (const [x, y] of [[r[0], r[1]], [r[2], r[1]], [r[0], r[3]], [r[2], r[3]]]) if (id[y * w + x] === k) chips.push([x, y]); });
  for (const [x, y] of chips) clear(x, y);
  // tone: each slab one of three flat tones, no lip, no edge line
  const rgba = new Uint8ClampedArray(w * h * 4);
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const k = id[y * w + x]; if (k < 0) continue;
    const c = T.slab[Math.floor(hsh(k, seed, 53) * 3)], i = (y * w + x) * 4;
    rgba[i] = c[0]; rgba[i + 1] = c[1]; rgba[i + 2] = c[2]; rgba[i + 3] = 255; }
  return settle({ w, h, rgba, px: FP.px, py: FP.py });
}
// junction slabs: a 2 x 2 lay with its joints moved a little per piece; the west column starts at 1 when the west is open
function junctionSlabs(open, seed) {
  const jc = 13 + Math.floor(hsh(seed, 1, 3) * 5), jr = 8 + Math.floor(hsh(seed, 2, 3) * 4), x0 = open.w ? 1 : 0, y1 = 1;
  return [[x0, y1, jc - 1, jr - 1], [jc + 1, y1, 31, jr + 2], [x0, jr + 1, jc - 1, 20], [jc + 1, jr + 4, 31, 20]];
}
const FLAG = {};
FLAG.flagPathEW = () => flagModule({ e: true, w: true }, [[1, 1, 17, 8], [1, 10, 17, 20], [19, 1, 31, 13], [19, 15, 31, 20]], 1);
FLAG.flagPathNS = () => { const p = flagModule({ n: true, s: true }, [[0, 1, 13, 9], [15, 1, 31, 9], [0, 11, 20, 19], [22, 11, 31, 19]], 2);
  return p; };  // row 20 is left clear by its slabs (the joint below), row 0 by the module rule
const SIDES = { N: 'n', E: 'e', S: 's', W: 'w' };
for (const [nm, arms] of [['CornerNE', 'NE'], ['CornerSE', 'SE'], ['CornerSW', 'SW'], ['CornerNW', 'NW'],
  ['TeeN', 'EWN'], ['TeeE', 'NSE'], ['TeeS', 'EWS'], ['TeeW', 'NSW'], ['EndN', 'S'], ['EndE', 'W'], ['EndS', 'N'], ['EndW', 'E'], ['Cross', 'NESW']]) {
  const open = {}; for (const ch of arms) open[SIDES[ch]] = true; const seed = 10 + Object.keys(FLAG).length;
  FLAG['flagPath' + nm] = () => flagModule(open, junctionSlabs(open, seed), seed);
  FLAG['flagPath' + nm].arms = arms;
}

// =========================================================================================================================
// GRAVEL LANE. A 3 m module: 96 px across, 62 rows up; bays and junctions are the same size, so a lane is laid on a 3 m
// grid. The shape is a distance field in plan metres (d > 0 inside); its edge is pushed in and out by a stepped noise that
// repeats every 3 m both ways, so the gravel meets the grass in a soft, irregular, stepped edge of its own tone (no darker
// verge, no rim). Two wheel tracks run as flat bands 0.75 m either side of the middle. The rest is one flat gravel tone
// with a few STONES: blocks of 2x2, 3x2 or 4x2 px one tone lighter or darker, each whole inside the plain gravel with a
// pixel of gravel round it, so a stone never touches the grass. A stone's cell is 6 px across and 3/16 m up, 16 cells each
// way in 3 m, so cells meet the module's edges and stones never cross them; the hash repeats every 3 m, so neighbouring
// modules carry on the same pattern.
// =========================================================================================================================
const LN = { half: 1.5, track: 0.75, tw: 0.21, amp: 0.1 };
const STONE = { cells: 16, cellN: 3 / 16, cellPx: 6, p: 0.27, light: 0.55,
  shapes: [[3, 2], [4, 2], [3, 2], [4, 2], [2, 2]] };   // [w px, h rows]: few, calm stones, most 3 or 4 px across
function noise3(e, n) { // stepped value noise, period 3 m, 0.15 m cells, quantised to quarters, in [-1, 1]
  const N = 20, c = 3 / N, x = e / c, y = n / c, ix = Math.floor(x), iy = Math.floor(y), fx = x - ix, fy = y - iy;
  const v = (i, j) => hsh(((i % N) + N) % N, ((j % N) + N) % N, 71) * 2 - 1;
  const a = v(ix, iy) * (1 - fx) + v(ix + 1, iy) * fx, b = v(ix, iy + 1) * (1 - fx) + v(ix + 1, iy + 1) * fx, r = a * (1 - fy) + b * fy;
  return Math.round(r * 4) / 4;
}
function laneModule(frame, shape) {
  // shape(e, n) -> { d, track } in metres. Pass 1: the flat gravel and tracks; pass 2: the stones.
  const { x0, y0, w, h } = frame, rgba = new Uint8ClampedArray(w * h * 4);
  // kind, one pixel beyond the frame each way (what the next module has there): 0 grass, 3 track, 4 gravel
  const W2 = w + 2, kind = new Uint8Array(W2 * (h + 2)), K = (x, y) => kind[(y + 1) * W2 + (x + 1)];
  for (let y = -1; y <= h; y++) for (let x = -1; x <= w; x++) {
    const e = (x0 + x + 0.5) / PPM, n = -(y0 + y + 0.5) / DEPTH, s = shape(e, n), d = s.d + LN.amp * noise3(e, n);
    kind[(y + 1) * W2 + (x + 1)] = d < 0 ? 0 : s.track ? 3 : 4;
  }
  const put = (x, y, c) => { const i = (y * w + x) * 4; rgba[i] = c[0]; rgba[i + 1] = c[1]; rgba[i + 2] = c[2]; rgba[i + 3] = 255; };
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const k = K(x, y); if (k) put(x, y, k === 3 ? T.gTrack : T.gBase); }
  const N = STONE.cells, ci0 = Math.floor(x0 / STONE.cellPx), ci1 = Math.ceil((x0 + w) / STONE.cellPx);
  const cj0 = Math.floor(-(y0 + h) / DEPTH / STONE.cellN) - 1, cj1 = Math.ceil(-y0 / DEPTH / STONE.cellN) + 1;
  for (let j = cj0; j <= cj1; j++) for (let i = ci0; i < ci1; i++) {
    const a = ((i % N) + N) % N, b = ((j % N) + N) % N;
    if (hsh(a, b, 131) >= STONE.p) continue;
    const [sw, sh] = STONE.shapes[Math.floor(hsh(a, b, 132) * STONE.shapes.length)];
    const top = Math.round(-DEPTH * (j + 1) * STONE.cellN), rows = Math.round(-DEPTH * j * STONE.cellN) - top;   // the cell's rows
    const jx = Math.floor(hsh(a, b, 133) * (STONE.cellPx - sw)), jy = Math.floor(hsh(a, b, 134) * Math.max(1, rows - sh));
    const sx = i * STONE.cellPx + jx - x0, sy = top + jy - y0, c = hsh(a, b, 135) < STONE.light ? T.gLight : T.gDark;
    let whole = jy + sh <= rows - 1;   // the cell's last row stays plain, so a stone never touches the next cell's
    for (let yy = -1; whole && yy <= sh; yy++) for (let xx = -1; whole && xx <= sw; xx++) { const X = sx + xx, Y = sy + yy, inner = yy >= 0 && yy < sh && xx >= 0 && xx < sw;
      if (inner) whole = X >= 0 && X < w && Y >= 1 && Y < h - 1 && K(X, Y) === 4;   // the stone: plain gravel
      else whole = K(X, Y) >= 3; }                                                  // its ring: gravel or track, never grass
    if (whole) for (let yy = 0; yy < sh; yy++) for (let xx = 0; xx < sw; xx++) put(sx + xx, sy + yy, c);
  }
  return settle({ w, h, rgba, px: -x0, py: -y0 });
}
const H5 = LN.half, tracksAt = (v) => Math.abs(Math.abs(v) - LN.track) < LN.tw;
const LANE = {}, LF = floorFrame(-H5, H5, -H5, H5);
LANE.laneEW = () => laneModule(LF, (e, n) => ({ d: H5 - Math.abs(n), track: tracksAt(n) }));
LANE.laneNS = () => laneModule(LF, (e, n) => ({ d: H5 - Math.abs(e), track: tracksAt(e) }));
// bends: the arc's centre is the frame corner between the two arms; d = min(r, 3 - r) meets the straight arms exactly at the frame edge
for (const [nm, ce, cn] of [['BendNE', 1, 1], ['BendSE', 1, -1], ['BendSW', -1, -1], ['BendNW', -1, 1]]) {
  LANE['lane' + nm] = () => laneModule(LF, (e, n) => { const r = Math.hypot(e - ce * H5, n - cn * H5); return { d: Math.min(r, 2 * H5 - r), track: Math.abs(r - (H5 - LN.track)) < LN.tw || Math.abs(r - (H5 + LN.track)) < LN.tw }; });
  LANE['lane' + nm].arms = nm.slice(4);
}
// tees: the through lane, and the stem's strip up to the middle; the stem's tracks run in to the through lane's near track
for (const [nm, axis, sg] of [['TeeN', 'ew', 1], ['TeeS', 'ew', -1], ['TeeE', 'ns', 1], ['TeeW', 'ns', -1]]) {
  LANE['lane' + nm] = () => laneModule(LF, (e, n) => { const u = axis === 'ew' ? e : n, v = axis === 'ew' ? n : e; // u along the through lane, v across (+ toward the stem)
    const dThrough = H5 - Math.abs(v), dStem = Math.min(H5 - Math.abs(u), sg * v);
    const track = tracksAt(v) || (sg * v > LN.track && tracksAt(u));
    return { d: Math.max(dThrough, dStem), track }; });
  LANE['lane' + nm].arms = axis === 'ew' ? 'EW' + nm.slice(3) : 'NS' + nm.slice(3);
}
// ends: the lane comes in from one side and stops in a half round; its tracks stop short
for (const [nm, de, dn] of [['EndN', 0, 1], ['EndE', 1, 0], ['EndS', 0, -1], ['EndW', -1, 0]]) {
  LANE['lane' + nm] = () => laneModule(LF, (e, n) => { const a = e * de + n * dn, b = e * dn - n * de; // a: toward the dead end, b: across
    const d = a <= 0 ? H5 - Math.abs(b) : H5 - Math.hypot(a, b); return { d, track: tracksAt(b) && a < 0.35 }; });
  LANE['lane' + nm].arms = { EndN: 'S', EndE: 'W', EndS: 'N', EndW: 'E' }[nm];
}
LANE.laneCross = () => laneModule(LF, (e, n) => ({ d: Math.max(H5 - Math.abs(n), H5 - Math.abs(e)), track: tracksAt(n) || tracksAt(e) }));
LANE.laneCross.arms = 'NESW';
function roundRect(e, n, a, b, r) { const qx = Math.abs(e) - (a - r), qy = Math.abs(n) - (b - r); return r - (Math.hypot(Math.max(qx, 0), Math.max(qy, 0)) + Math.min(Math.max(qx, qy), 0)); }
LANE.gravelPadNS = () => laneModule(floorFrame(-1.5, 1.5, -2.5, 2.5), (e, n) => ({ d: roundRect(e, n, 1.5, 2.5, 0.45), track: Math.abs(n) < 1.9 && tracksAt(e) }));
LANE.gravelPadEW = () => laneModule(floorFrame(-2.5, 2.5, -1.5, 1.5), (e, n) => ({ d: roundRect(e, n, 2.5, 1.5, 0.45), track: Math.abs(e) < 1.9 && tracksAt(n) }));

// =========================================================================================================================
// PICKET FENCE, built as the Shore Lane kit's picketFence is: pickets 2 px (1/16 m) wide from 0.08 to 0.94 m, the top row
// (the tip) in the shaded tone, every 1/6 m (the Shore Lane run spaces them 0.16 m; a 1 m bay needs a whole number); rails 0.08 m deep at 0.25 and
// 0.72 m behind them; posts 0.1 m square to 1.05 m under a 0.14 m cap to 1.10 m (rim and top as baked), a post every
// second bay (the Shore Lane run puts one every 2.0 to 2.7 m). Pickets, rails and posts take the one face tone, as there.
// The EW bay stands upright; the NS bay and the NS gate lean (LEAN, hinged at 0.5 m) so their pickets show their lit east
// faces over a shaded backing, and their rails land on the upright posts.
// =========================================================================================================================
const PK = { h: 0.95, pitch: 1 / 6, rails: [0.25, 0.72], rail: 0.08, pw: 1 / 16, tip: [0.90, 0.94],
  post: { hw: 0.05, n0: 0.01, n1: 0.11, top: 1.05 }, cap: { hw: 0.07, n0: -0.01, n1: 0.13, top: 1.10 },
  nudge: 1 / 64 };   // a post stands half a pixel east of its point, so it is 3 px wide under a 5 px cap, as the Shore Lane posts are
/* an upright box on any canvas: its points are moved east by the canvas's lean so the lean takes them back */
function ubox(C, e0, e1, n0, n1, z0, z1, cols, hinge) {
  const L = C.lean / PPM, s = (z) => L * (z - (hinge || 0)), Pz = (e, n, z) => [e + s(z), n, z];
  if (cols.top) C.face([Pz(e0, n0, z1), Pz(e1, n0, z1), Pz(e1, n1, z1), Pz(e0, n1, z1)], cols.top, { normal: [0, 0, 1], bias: cols.bias || 0 });
  if (cols.s) C.face([Pz(e0, n0, z0), Pz(e1, n0, z0), Pz(e1, n0, z1), Pz(e0, n0, z1)], cols.s, { normal: [0, -1, 0], bias: cols.bias || 0 });
}
/* a post: its cap's top is the light cap tone inside a rim of the cap edge tone along its north, west and east sides */
function picketPost(C, e, n, hinge) {
  const P = PK.post, Q = PK.cap, x = e + PK.nudge;
  ubox(C, x - P.hw, x + P.hw, n + P.n0, n + P.n1, 0, P.top, { s: T.pkFace }, hinge);
  ubox(C, x - Q.hw, x + Q.hw, n + Q.n0, n + Q.n1, P.top, Q.top, { s: T.pkFace, top: T.pkTop }, hinge);
  ubox(C, x - Q.hw + 1 / PPM, x + Q.hw - 1 / PPM, n + Q.n0, n + Q.n1 - 1 / DEPTH, Q.top, Q.top, { top: T.pkCap, bias: 0.001 }, hinge);
}
function picketRun(C, run, s0, s1, o) {
  o = o || {}; const A = (s, c) => run === 'ew' ? [s, c] : [c, s];
  const bx = (a0, a1, c0, c1, z0, z1, cols) => { const p = A(a0, c0), q = A(a1, c1); C.box(Math.min(p[0], q[0]), Math.max(p[0], q[0]), Math.min(p[1], q[1]), Math.max(p[1], q[1]), z0, z1, cols); };
  // the rails behind the pickets: north of an EW fence, west of a NS one (the camera side is south / east)
  const ext = o.ext || 0;
  for (const z of PK.rails) if (run === 'ew') bx(s0 - ext, s1 + ext, 0.02, 0.06, z, z + PK.rail, { top: T.pkFace, s: T.pkFace });
  else bx(s0 - ext, s1 + ext, -0.06, -0.02, z, z + PK.rail, { top: T.pkFace, e: T.pkRail });
  // a NS bay is seen almost along its run, so its pickets close up: the gaps show a shaded backing
  if (run === 'ns') C.face([[-0.01, s0 - ext, 0.08], [-0.01, s1 + ext, 0.08], [-0.01, s1 + ext, PK.h - 0.06], [-0.01, s0 - ext, PK.h - 0.06]], T.pkRail, { normal: [1, 0, 0], bias: -0.01 });
  const n = Math.round((s1 - s0) / PK.pitch);
  for (let k = 0; k < n; k++) { const s = s0 + (k + 0.5) * (s1 - s0) / n;
    // a picket 2 px wide, its top row (the tip) in the shaded tone: the Shore Lane pickets exactly
    const p0 = s - PK.pw / 2, p1 = s + PK.pw / 2;
    if (run === 'ew') { bx(p0, p1, 0, 0.02, 0.08, PK.tip[0], { s: T.pkFace }); bx(p0, p1, 0, 0.02, PK.tip[0], PK.tip[1], { s: T.pkRail }); }
    // seen along its run, a north-south picket shows its lit east face, 0.08 m deep, to the same height
    else bx(s - 0.04, s + 0.04, 0, 0.02, 0.08, PK.tip[1], { e: T.pkLit, s: T.pkRail }); }
  if (o.post) picketPost(C, 0, 0, run === 'ns' ? LEAN.hinge.fence : 0);
}
function gateLeaf(C, run) {
  // the Shore Lane gate in a 1 m opening between post centres: two rails on the camera side, six pickets in front of them
  // with flat tops rising in an arch to 0.16 m above the fence, a latch
  const A = (s, c) => run === 'ew' ? [s, c] : [c, s], sg = run === 'ew' ? -1 : 1;   // the camera side: south (-n) or east (+e)
  const bx = (a0, a1, c0, c1, z0, z1, cols) => { const p = A(a0, sg * c0), q = A(a1, sg * c1); C.box(Math.min(p[0], q[0]), Math.max(p[0], q[0]), Math.min(p[1], q[1]), Math.max(p[1], q[1]), z0, z1, cols); };
  const face = run === 'ew' ? (c) => ({ s: c, top: c }) : (c) => ({ e: c, top: c }), lit = run === 'ew' ? T.pkFace : T.pkLit;
  const g0 = -0.5, g1 = 0.5, n = Math.max(2, Math.round((g1 - g0) / 0.16));
  for (const z of PK.rails) bx(g0 + 0.04, g1 - 0.04, 0.02, 0.06, z, z + PK.rail, run === 'ew' ? { s: T.pkFace, top: T.pkFace } : { e: T.pkRail, top: T.pkFace });
  for (let k = 0; k < n; k++) { const e = g0 + 0.04 + (g1 - g0 - 0.08) * (k + 0.5) / n, t = (k + 0.5) / n, zt = PK.h + 0.16 * Math.sin(Math.PI * t);
    bx(e - 0.04, e + 0.04, 0.06, 0.08, 0.1, zt, face(lit)); }
  bx(g1 - 0.14, g1 - 0.08, 0.08, 0.1, 0.7, 0.76, face(T.iron));
}
const PICKET = {};
const fenceCanvas = () => canvas(LEAN.px, LEAN.hinge.fence);
PICKET.picketEW = () => { const C = canvas(0); picketRun(C, 'ew', -0.5, 0.5, { ext: 0.02 }); return trimX(settle(C.picture()), -16, 32); };
PICKET.picketNS = () => { const C = fenceCanvas(); picketRun(C, 'ns', -0.5, 0.5, { ext: 0.03 }); return settle(C.picture()); };
PICKET.picketPostBayEW = () => { const C = canvas(0); picketRun(C, 'ew', -0.5, 0.5, { ext: 0.02, post: true }); return trimX(settle(C.picture()), -16, 32); };
PICKET.picketPostBayNS = () => { const C = fenceCanvas(); picketRun(C, 'ns', -0.5, 0.5, { ext: 0.03, post: true }); return settle(C.picture()); };
PICKET.picketPost = () => { const C = canvas(0); picketPost(C, 0, 0); return settle(C.picture()); };
PICKET.picketGateEW = () => { const C = canvas(0); gateLeaf(C, 'ew'); return settle(C.picture()); };
PICKET.picketGateNS = () => { const C = fenceCanvas(); gateLeaf(C, 'ns'); return settle(C.picture()); };
/* an EW bay is cut to exactly its 32 px so bays laid every metre butt */
function trimX(p, x0, w) { const out = new Uint8ClampedArray(w * p.h * 4); for (let y = 0; y < p.h; y++) for (let x = 0; x < w; x++) { const sx = x + x0 + p.px; if (sx < 0 || sx >= p.w) continue; for (let c = 0; c < 4; c++) out[(y * w + x) * 4 + c] = p.rgba[(y * p.w + sx) * 4 + c]; }
  return { w, h: p.h, rgba: out, px: -x0, py: p.py }; }

// =========================================================================================================================
// HEDGES, built as the delivered rows are. The privet (Shore Lane hedge): a mulch foot 0.7 m deep to 0.12 m, the hedge body
// 0.9 m deep from 0.12 to 1.36 m, a clipped top 0.76 m deep from 1.36 to 1.5 m, so a dark ledge shows under the top. The
// box (town props hedge): one block 0.7 m deep, 1.0 m high. Texture is flat CELLS: the faces and tops are cut into
// rectangles in plan metres (a third of a metre by 0.2 m on a privet face, as the Shore Lane hedge has them; a quarter by
// a quarter on the box, as the town hedge has them since its flat-tone bake, with 18% of cells a step down and 10% a step
// up), and a few cells take the tone one step down or up. The cells are
// measured from the run's vertex and repeat every metre, so bays, corners and the bays that cross at a corner agree.
// An east-west bay stands upright. A north-south bay leans (LEAN, hinged at the ground). A CORNER turns one into the
// other: it draws the north-south metre next to the vertex (fully leaned) and the corner square, whose lean runs down to
// none where it meets the upright east-west row, so the run turns without a seam. A corner stands where that metre's bay
// would: half a metre north or south of the vertex. An end (EndS) is a north-south run's south face; the other ends show
// nothing a bay does not draw.
// =========================================================================================================================
const HG = {
  hedge: { h: 1.5, d: 0.9, pal: T.privet, seed: 1, ledge: [0.38, 0.45, 1.36],
    layers: [{ a: 0.35, z0: 0, z1: 0.12, side: 'mulch' }, { a: 0.45, z0: 0.12, z1: 1.36, side: 'tex' }, { a: 0.38, z0: 1.36, z1: 1.5, top: true, side: 'plain' }],
    cell: { top: [1 / 3, 1 / 6], s: [1 / 3, 0.2], e: [1 / 3, 0.62] }, p: { top: [0.24, 0], s: [0.18, 0.12], e: [0.18, 0.12] } },
  hedgeLow: { h: 1.0, d: 0.7, pal: T.box, seed: 2, ledge: null,
    layers: [{ a: 0.35, z0: 0, z1: 1.0, top: true, side: 'tex' }],
    cell: { top: [1 / 4, 1 / 4], s: [1 / 4, 1 / 4], e: [1 / 4, 0.5] }, p: { top: [0.18, 0.1], s: [0.18, 0.1], e: [0.18, 0.1] } },
};
const FACE_SEED = { top: 1, s: 2, e: 3 };
/* the tone of a face's cell: u along the run from the vertex (repeats every metre), v the other way (plan metres north on a
   top, repeating; height on a side) */
function cellTone(G, face, u, v) {
  const [cu, cv] = G.cell[face], [pd, pl] = G.p[face], tones = G.pal[face];
  const iu = Math.floor(u / cu + 1e-7), iv = Math.floor(v / cv + 1e-7);
  const k = hsh(mod(iu, Math.round(1 / cu)), face === 'top' ? mod(iv, Math.round(1 / cv)) : iv, G.seed * 16 + FACE_SEED[face]);
  return k < pd ? tones[0] : k < pd + pl ? tones[2] : tones[1];
}
/* a layer's face colours, from points given in plan metres from the vertex */
function layerCols(G, Ly) {
  // an east face's cells are cut along screen rows (n + z x LIFT / DEPTH), so on a leaned face they are upright rectangles
  const side = (face) => Ly.side === 'tex' ? (p) => cellTone(G, face, face === 's' ? p[0] : p[1] + p[2] * R.LIFT / DEPTH, p[2]) : Ly.side === 'plain' ? G.pal[face][1] : G.pal.mulch;
  return { top: Ly.top ? (p) => cellTone(G, 'top', p[0], p[1]) : null, s: side('s'), e: side('e') };
}
/* every hedge picture: texture cells at least 2 px each way, no patch under 3 px, no speck */
function cleanHedge(pic, G) {
  const bases = new Set(['top', 's', 'e'].map(f => G.pal[f][1].join(',')));
  const blocks = ['top', 's', 'e'].flatMap(f => [G.pal[f][0], G.pal[f][2]]).filter(c => !bases.has(c.join(',')));
  const int = (c) => (c[0] << 16) | (c[1] << 8) | c[2], fb = new Map();
  for (const f of ['top', 's', 'e']) for (const k of [0, 2]) if (!bases.has(G.pal[f][k].join(',')) && !fb.has(int(G.pal[f][k]))) fb.set(int(G.pal[f][k]), int(G.pal[f][1]));
  return settle(absorb(thicken(pic, blocks, fb), 3));
}
/* a patch of one tone smaller than min pixels (4-connected) takes the tone that borders it most. Repeats until none is
   left; empty pixels are never filled and never counted as a tone. */
function absorb(pic, min) {
  const { w, h, rgba } = pic, val = (i) => rgba[i * 4 + 3] ? (rgba[i * 4] << 16) | (rgba[i * 4 + 1] << 8) | rgba[i * 4 + 2] : -1;
  for (let pass = 0; pass < 8; pass++) {
    const seen = new Uint8Array(w * h); let changed = false;
    for (let i0 = 0; i0 < w * h; i0++) { if (seen[i0] || val(i0) < 0) continue;
      const c = val(i0), part = [i0], st = [i0]; seen[i0] = 1; const border = new Map();
      while (st.length) { const j = st.pop(), x = j % w, y = (j / w) | 0;
        for (const [dx, dy] of [[-1, 0], [1, 0], [0, -1], [0, 1]]) { const X = x + dx, Y = y + dy; if (X < 0 || Y < 0 || X >= w || Y >= h) continue; const k = Y * w + X, v = val(k);
          if (v === c) { if (!seen[k]) { seen[k] = 1; part.push(k); st.push(k); } } else if (v >= 0) border.set(v, (border.get(v) || 0) + 1); } }
      if (part.length >= min || !border.size) continue;
      let best = -1, bn = 0; for (const [v, n] of border) if (n > bn || (n === bn && v < best)) { best = v; bn = n; }
      for (const k of part) { rgba[k * 4] = best >> 16; rgba[k * 4 + 1] = (best >> 8) & 255; rgba[k * 4 + 2] = best & 255; } changed = true; }
    if (!changed) break;
  }
  return pic;
}
/* clip a flat polygon (3D points) to g0 <= n <= g1 */
function clipN(P, g0, g1) {
  const cut = (Q, keep, at) => { const out = []; for (let i = 0; i < Q.length; i++) { const a = Q[i], b = Q[(i + 1) % Q.length], ka = keep(a), kb = keep(b);
    if (ka) out.push(a); if (ka !== kb) { const t = (at - a[1]) / (b[1] - a[1]); out.push([a[0] + (b[0] - a[0]) * t, at, a[2] + (b[2] - a[2]) * t]); } } return out; };
  return cut(cut(P, (p) => p[1] >= g0 - 1e-9, g0), (p) => p[1] <= g1 + 1e-9, g1);
}
/* a hedge drawn with its own lean per point: shear(n) is the share of the full lean at plan n from the vertex (1 in a
   north-south run, 0 in an east-west row). Points are given from the vertex; the picture's ground point is (ge, g) from it.
   A face is cut into strips 1/20 m deep so each strip is flat on the screen. */
function hedgeDraw(shear, ge, g) {
  const C = canvas(0), L = LEAN.px / PPM, z0 = LEAN.hinge.hedge;
  const gq = Math.round(g * DEPTH) / DEPTH;   // a ground point g north of the vertex lands a whole number of rows from it
  const W = (p) => [p[0] - shear(p[1]) * L * (p[2] - z0) - ge, p[1] - gq, p[2]];                     // vertex -> leaned picture frame
  const V = (p) => { const n = p[1] + gq; return [p[0] + ge + shear(n) * L * (p[2] - z0), n, p[2]]; };   // back again
  function face(P, col, o) {
    const ns = P.map(p => p[1]), n0 = Math.min(...ns), n1 = Math.max(...ns), cf = typeof col === 'function' ? (pt) => col(V(pt)) : col;
    if (n1 - n0 < 1e-9) { C.face(P.map(W), cf, o); return; }
    const K = Math.ceil((n1 - n0) / 0.05 - 1e-9);
    for (let k = 0; k < K; k++) { const Q = clipN(P, n0 + (n1 - n0) * k / K, n0 + (n1 - n0) * (k + 1) / K); if (Q.length >= 3) C.face(Q.map(W), cf, o); }
  }
  return { C, face };
}
/* a hedge piece from plan pieces: tops (polygons in e, n at the layer's top), south faces (n, e0..e1), east faces (e, n0..n1),
   ledge strips (polygons at the ledge height), and the outer west triangle of a north-arm corner */
function hedgePiece(kind, shear, ge, g, parts) {
  const G = HG[kind], D = hedgeDraw(shear, ge, g);
  G.layers.forEach((Ly, li) => { const c = layerCols(G, Ly), P = parts(Ly.a, li);
    for (const poly of (Ly.top ? P.tops || [] : [])) D.face(poly.map(([e, n]) => [e, n, Ly.z1]), c.top);
    for (const [n, e0, e1] of P.south || []) D.face([[e0, n, Ly.z0], [e1, n, Ly.z0], [e1, n, Ly.z1], [e0, n, Ly.z1]], c.s);
    // on the east side the body's face runs down to the ground over the mulch foot: set back as it is on the south, the
    // foot's leaned face would leave a gap, and flush it would draw a dark line down the run's edge
    const PE = Ly.side === 'mulch' ? parts(G.layers[1].a, li) : P, ce = Ly.side === 'mulch' ? layerCols(G, G.layers[1]).e : c.e;
    for (const [e, n0, n1] of PE.east || []) D.face([[e, n0, Ly.z0], [e, n1, Ly.z0], [e, n1, Ly.z1], [e, n0, Ly.z1]], ce);
    for (const [e, n0, n1] of P.west || []) D.face([[e, n0, Ly.z0], [e, n1, Ly.z0], [e, n1, Ly.z1], [e, n0, Ly.z1]], c.s); });
  if (G.ledge) { const [ai, ao, z] = G.ledge; for (const poly of parts(ao, -1, ai).ledge || []) D.face(poly.map(([e, n]) => [e, n, z]), G.pal.ledge); }
  return cleanHedge(D.C.picture(), G);
}
const HEDGE = {}, EXT = 0.025, SEAM = 1 / 64;   // SEAM: half a pixel more top where a corner in front meets the row behind it
for (const kind of Object.keys(HG)) {
  const G = HG[kind], hd = G.d / 2;
  // bays: an east-west bay's ground point is half a metre east of the vertex west of it, a north-south bay's half a metre north
  HEDGE[kind + 'EW'] = () => hedgePiece(kind, () => 0, 0.5, 0, (a, li, ai) => ({ tops: [[[0, -a], [1, -a], [1, a], [0, a]]], south: [[-a, 0, 1]],
    ledge: [[[0, -a], [1, -a], [1, -ai], [0, -ai]]] }));
  HEDGE[kind + 'NS'] = () => hedgePiece(kind, () => 1, 0, 0.5, (a, li, ai) => ({ tops: [[[-a, -EXT], [a, -EXT], [a, 1 + EXT], [-a, 1 + EXT]]], east: [[a, -EXT, 1 + EXT]],
    ledge: [[[ai, -EXT], [a, -EXT], [a, 1 + EXT], [ai, 1 + EXT]]] }));
  /* corners, named like the path and lane junctions by the ways the hedge leaves the vertex (CornerNE: runs north and east).
     A north-arm corner leans fully from the vertex north and not at all at the row's south face (n = -hd); a south-arm
     corner leans fully up to the row's south face and not at all at its north face (n = +hd). Where the corner meets the
     upright row, its edge follows a diagonal in plan (e = n + hd and its mirrors) whose leaned picture is the row's own
     straight end, within a pixel, at every height: that is how the lean of 10 px a metre and the hedges' depths agree. */
  const north = (n) => clamp((n + hd) / hd, 0, 1), south = (n) => clamp((hd - n) / (2 * hd), 0, 1), M = 1 + EXT;
  HEDGE[kind + 'CornerNE'] = () => hedgePiece(kind, north, 0, 0.5, (a, li, ai) => ({
    tops: [[[-a, -a], [hd - a, -a], [a, a - hd], [a, M], [-a, M]]], south: [[-a, -a, hd - a]], east: [[a, 0, M]], west: [[-a, -a, 0]],
    ledge: [[[-ai, -a], [0, -a], [hd - ai, -ai], [-ai, -ai]], [[-a, -a], [-ai, -a], [-ai, 0], [-a, 0]], [[ai, 0], [a, 0], [a, M], [ai, M]]] }));
  HEDGE[kind + 'CornerNW'] = () => hedgePiece(kind, north, 0, 0.5, (a, li, ai) => ({
    tops: [[[a - hd, -a], [a, -a], [a, M], [-a, M], [-a, a - hd]]], south: [[-a, a - hd, a]], east: [[a, -a, M]],
    ledge: [[[0, -a], [a, -a], [a, -ai], [ai - hd, -ai]], [[ai, -ai], [a, -a], [a, M], [ai, M]]] }));
  HEDGE[kind + 'CornerSE'] = () => hedgePiece(kind, south, 0, -0.5, (a, li, ai) => ({
    tops: [[[-a, -M], [a, -M], [a, -hd], [a + SEAM, hd - 2 * a], [(hd - a) / 2 + SEAM, a], [-a, a]]], east: [[a, -M, Math.max(-a, hd - 2 * a)]],
    ledge: [[[ai, -M], [a, -M], [a, hd - 2 * ai], [ai, hd - 2 * ai]]] }));
  HEDGE[kind + 'CornerSW'] = () => hedgePiece(kind, south, 0, -0.5, (a, li, ai) => ({
    tops: [[[-a, -M], [a, -M], [a, a], [-(hd - a) / 2, a], [-a, hd - 2 * a]]], east: [[a, -M, a]],
    ledge: [[[ai, -M], [a, -M], [a, a], [ai, ai]]] }));
  for (const c of ['CornerNE', 'CornerNW', 'CornerSE', 'CornerSW']) HEDGE[kind + c].arms = c.slice(6);
  // a north-south run's south end: each layer's south face, set in as far as the layer's sides are, and the ledge between
  HEDGE[kind + 'EndS'] = () => hedgePiece(kind, () => 1, 0, 0, (a, li, ai) => ({ south: [[hd - a, -a, a]], ledge: [[[-a, 0], [a, 0], [ai, a - ai], [-ai, a - ai]]] }));
}

// =========================================================================================================================
// MAILBOXES turned to a north-south lane. Upright, drawn straight on (no lean), like the delivered post boxes. A box is
// 0.5 m long, 0.22 m wide, 0.2 m to the shoulder with a half-round lid; its door is the end toward the lane, its red flag
// on the door's right-hand side as you face it.
// =========================================================================================================================
function mailBox(C, ce, cn, z, dir, P) { // dir +1 door east, -1 door west; box long axis along e
  const e0 = ce - 0.25, e1 = ce + 0.25, n0 = cn - 0.11, n1 = cn + 0.11, zr = z + 0.2, r = 0.11;
  C.box(e0, e1, n0, n1, z, zr, { s: P.face, top: P.top });
  // the lid: a half round along e, as four flat facets
  const K = 4; for (let i = 0; i < K; i++) { const a0 = Math.PI * i / K, a1 = Math.PI * (i + 1) / K, p = (a) => [cn - r * Math.cos(a), zr + r * Math.sin(a)];
    const [y0, z0] = p(a0), [y1, z1] = p(a1), nrm = [0, -Math.cos((a0 + a1) / 2), Math.sin((a0 + a1) / 2)], tone = nrm[2] > 0.85 ? P.top : nrm[2] > 0.3 ? P.mid : P.face;
    C.face([[e0, y0, z0], [e1, y0, z0], [e1, y1, z1], [e0, y1, z1]], tone, { normal: nrm }); }
  // the door: a frame proud of the box at the lane end, its south edge showing as a lit strip
  const de = dir > 0 ? e1 : e0, dd = dir > 0 ? [de - 0.03, de + 0.01] : [de - 0.01, de + 0.03];
  C.box(dd[0], dd[1], n0 - 0.01, n1 + 0.01, z - 0.01, zr + 0.02, { s: P.mid, top: P.top });
  // the flag: on the door's right as you face it (door east -> north side; door west -> south side), raised
  const fn = dir > 0 ? n1 + 0.01 : n0 - 0.03, fe = ce - dir * 0.12;
  C.box(fe - 0.02, fe + 0.02, fn, fn + 0.02, z + 0.08, zr + 0.22, { s: T.flag.face, top: T.flag.top });
  C.box(fe - dir * 0.0 - 0.09, fe + 0.0, fn, fn + 0.02, zr + 0.14, zr + 0.22, { s: T.flag.face, top: T.flag.top });
}
const MAIL = {};
for (const colour of ['white', 'black', 'cedar']) for (const [side, dir] of [['East', 1], ['West', -1]]) {
  MAIL['mailbox' + side + colour[0].toUpperCase() + colour.slice(1)] = () => { const P = T.mail[colour], PO = P.post === 'cedar' ? T.postC : T.postW, C = canvas(0);
    C.box(-0.05, 0.05, -0.05, 0.05, 0, 1.0, { s: PO.face, top: PO.top }); mailBox(C, 0, 0, 1.0, dir, P); return settle(C.picture()); };
}
for (const [side, dir] of [['East', 1], ['West', -1]]) {
  MAIL['mailboxes' + side] = () => { const C = canvas(0);
    for (const n of [-0.8, 0.8]) C.box(-0.055, 0.055, n - 0.055, n + 0.055, 0, 1.0, { s: T.drift.face, top: T.drift.top });
    C.box(-0.14, 0.14, -1.0, 1.0, 1.0, 1.06, { s: T.drift.face, top: T.drift.top });
    [['barn', 0.62], ['navy', 0], ['galv', -0.62]].forEach(([m, n]) => mailBox(C, dir * 0.0, n, 1.06, dir, T.mail[m]));
    return settle(C.picture()); };
}

module.exports = { T, LEAN, FP, LN, PK, HG, FLAG, LANE, PICKET, HEDGE, MAIL, settle, thicken };
