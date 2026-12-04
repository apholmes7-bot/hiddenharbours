'use strict';
/* YARD AND LANE PIECES: ground and yard pieces that run both ways (east-west AND north-south), for house yards and
   residential lanes. Plan metres in (e east, n north, z up), pictures out at 32 px a metre, the 40 degree camera.
   Node 18+, built-ins only. Every piece is a function of nothing but the constants below, so a bake is byte for byte.

   Families
     flagPath   1 m wide flagstone footpath: straight EW / NS bays (1 m), four corners, four tees, four ends, a cross
     lane       3 m wide gravel residential lane: straight EW / NS bays (3 m), four bends, four tees, four ends, a cross,
                and a parking pad 3 x 5 m (both ways round)
     picket     white picket fence: EW / NS bays (1 m), a post (corners, ends, gate posts), a gate leaf EW / NS
     hedge      clipped privet 1.5 m high, 0.9 m deep: EW / NS bays (1 m), four corner fills, a south and an east end
     hedgeLow   clipped box 1.0 m high, 0.7 m deep: the same set
     mailbox    single post box turned to a north-south lane (door east, door west) in white, black, cedar; the three-box
                plank on posts turned the same way

   Tones are the delivered east-west pieces' own baked colours, read off their pictures (see README): the picket fence
   and the privet hedge from the Shore Lane kit, the low box hedge and the post boxes from the town props, the gravel and
   flagstone from the plaza kit's tile ramp and the road kit's gravel. Faces are flat; the only "texture" is a laid pattern
   (slabs, pebbles, leaf clumps) of flat tones in clusters of two pixels or more. */
const R = require('./lib/raster.cjs');
const { hex, hsh, DEPTH, PPM, canvas, floorFrame } = R;

// ---- tones ---------------------------------------------------------------------------------------------------------------
const T = {
  // flagstone: the plaza kit's 'tile' ramp (nmcStores.js RAMP.tile), slab tops light / mid / dark, each slab's lip one step down
  slab: ['#b5b2a7', '#a29f95', '#8e8b82'].map(hex), lip: ['#a29f95', '#8e8b82', '#7a786f'].map(hex),
  // gravel: worn dirt edge, worn gravel, the lane, light stones, dark stones, the wheel tracks
  gEdge: hex('#6e5f4b'), gWorn: hex('#877c69'), gBase: hex('#9e9481'), gLight: hex('#b4ab97'), gDark: hex('#7f7564'), gTrack: hex('#8f8573'),
  // picket (Shore Lane kit picketFence, trimW, as baked): picket face, rail / shade, deep shade, cap and tops
  pkFace: hex('#a1aaab'), pkRail: hex('#8a9293'), pkDeep: hex('#747d7e'), pkTop: hex('#ceccc3'), pkLit: hex('#b4babb'), iron: hex('#585c5b'),
  // privet (Shore Lane kit hedge): top, south face, east face (one step lighter: the lit face). The delivered hedge's
  // mulch foot is left off: at scale 1 it reads as a dark line under the hedge (a keyline)
  privet: { top: ['#587b59', '#698f68', '#7a9f77'].map(hex), s: ['#294533', '#31513a', '#3b6043'].map(hex), e: ['#31513a', '#3b6043', '#4c6a4d'].map(hex), foot: null },
  // box hedge (town props hedge, boxw / hedgeD as baked)
  box: { top: ['#425b44', '#4f6c4f', '#5e7e5b'].map(hex), s: ['#25412f', '#2d4f36', '#385d3e'].map(hex), e: ['#2d4f36', '#385d3e', '#425b44'].map(hex), foot: null },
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

// ---- lean (see lib/raster.cjs) -------------------------------------------------------------------------------------------
const LEAN = {
  hedge: { px: 8, hinge: 0 },      // both directions: an EW run is unchanged along its length, so EW and NS share one projection
  picketNS: { px: 12, hinge: 0.5 } // NS pieces only; hinged at the rails' mid height so they meet an upright post within a pixel
};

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

// =========================================================================================================================
// FLAGSTONE FOOTPATH. Every piece is one 1 m x 1 m module: 32 px across, 21 rows up (20.57 px a metre north, rounded up so
// pieces laid at their true spacing overlap by under a row and never gap). Ground point = the module's centre: column 16,
// row 11. Row 0 is always clear (the joint above). Slabs are hand-laid rectangles; each slab has its bottom row one tone
// down (its lip, the stone's thickness), its corner pixels chipped, and its outer edges notched in runs of 4 px / 3 rows.
// An open side keeps a straight joint where the next module starts; a closed side is the path's ragged edge.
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
  // tone: each slab one of three tops; its bottom row its lip
  const rgba = new Uint8ClampedArray(w * h * 4);
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const k = id[y * w + x]; if (k < 0) continue;
    const t = Math.floor(hsh(k, seed, 53) * 3), below = y + 1 < h ? id[(y + 1) * w + x] : -1, c = below === k ? T.slab[t] : T.lip[t], i = (y * w + x) * 4;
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
// repeats every 3 m both ways, and steps down onto the grass in two flat tones (worn gravel, then a dirt verge). Two wheel
// tracks run as flat bands 0.75 m either side of the middle. The rest is one flat gravel tone with sparse STONES: small
// pixel clusters (2x1, 2x2, 3x1, 3x2, 4x2 px) one tone lighter or darker, each whole inside the plain gravel or not drawn.
// A stone's cell is 6 px across and 3/16 m up, 16 cells each way in 3 m, so cells meet the module's edges and stones never
// cross them; the hash repeats every 3 m, so neighbouring modules carry on the same pattern.
// =========================================================================================================================
const LN = { half: 1.5, track: 0.75, tw: 0.21, edge: 0.1, worn: 0.2, amp: 0.1 };
const STONE = { cells: 16, cellN: 3 / 16, cellPx: 6, p: 0.62, light: 0.55,
  shapes: [[2, 1], [2, 2], [3, 1], [3, 2], [3, 2], [4, 2], [2, 2]] };   // [w px, h rows]
function noise3(e, n) { // stepped value noise, period 3 m, 0.15 m cells, quantised to quarters, in [-1, 1]
  const N = 20, c = 3 / N, x = e / c, y = n / c, ix = Math.floor(x), iy = Math.floor(y), fx = x - ix, fy = y - iy;
  const v = (i, j) => hsh(((i % N) + N) % N, ((j % N) + N) % N, 71) * 2 - 1;
  const a = v(ix, iy) * (1 - fx) + v(ix + 1, iy) * fx, b = v(ix, iy + 1) * (1 - fx) + v(ix + 1, iy + 1) * fx, r = a * (1 - fy) + b * fy;
  return Math.round(r * 4) / 4;
}
function laneModule(frame, shape) {
  // shape(e, n) -> { d, track } in metres. Pass 1: the flat bands; pass 2: the stones, each whole inside plain gravel.
  const { x0, y0, w, h } = frame, rgba = new Uint8ClampedArray(w * h * 4), kind = new Uint8Array(w * h);   // 0 grass, 1 verge, 2 worn, 3 track, 4 gravel
  const put = (x, y, c) => { const i = (y * w + x) * 4; rgba[i] = c[0]; rgba[i + 1] = c[1]; rgba[i + 2] = c[2]; rgba[i + 3] = 255; };
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) {
    const e = (x0 + x + 0.5) / PPM, n = -(y0 + y + 0.5) / DEPTH, s = shape(e, n), d = s.d + LN.amp * noise3(e, n);
    if (d < 0) continue;
    const k = d < LN.edge ? 1 : d < LN.worn ? 2 : s.track ? 3 : 4; kind[y * w + x] = k;
    put(x, y, [null, T.gEdge, T.gWorn, T.gTrack, T.gBase][k]);
  }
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
    for (let yy = 0; whole && yy < sh; yy++) for (let xx = 0; whole && xx < sw; xx++) { const X = sx + xx, Y = sy + yy; whole = X >= 0 && X < w && Y >= 1 && Y < h - 1 && kind[Y * w + X] === 4; }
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
// PICKET FENCE (Shore Lane kit's picketFence: pickets 0.08 m every 1/6 m, 0.08..0.89 m with a point to 0.97, rails at
// 0.25 and 0.72 behind them, posts 0.12 m to 1.05 with a 0.16 m cap). The EW bay is drawn straight on, as the delivered fence
// is; the NS bay and the NS gate leaf lean 12 px a metre about the rails' mid height (0.5 m), so their pickets show as a
// lit east face closed up over the shaded backs of the pickets beyond, and their rails land on an upright corner post.
// =========================================================================================================================
const PK = { h: 0.95, pitch: 1 / 6, rails: [0.25, 0.72], rail: 0.08 };
function picketRun(C, run, s0, s1, o) {
  o = o || {}; const A = (s, c) => run === 'ew' ? [s, c] : [c, s];
  const bx = (a0, a1, c0, c1, z0, z1, cols, opt) => { const p = A(a0, c0), q = A(a1, c1); C.box(Math.min(p[0], q[0]), Math.max(p[0], q[0]), Math.min(p[1], q[1]), Math.max(p[1], q[1]), z0, z1, cols, opt); };
  // the rails behind the pickets: north of an EW fence, west of a NS one (the camera side is south / east)
  const r0 = run === 'ew' ? 0.02 : -0.06, r1 = run === 'ew' ? 0.06 : -0.02, ext = o.ext || 0;
  if (!o.noRails) for (const z of PK.rails) bx(s0 - ext, s1 + ext, r0, r1, z, z + PK.rail, run === 'ew' ? { top: T.pkFace, s: T.pkRail } : { top: T.pkFace, e: T.pkRail });
  // a NS bay is seen almost along its run, so its pickets close up: the gaps show the shaded backs of the pickets beyond
  if (run === 'ns' && !o.noBack) C.face([[-0.01, s0 - ext, 0.08], [-0.01, s1 + ext, 0.08], [-0.01, s1 + ext, PK.h - 0.06], [-0.01, s0 - ext, PK.h - 0.06]], T.pkRail, { normal: [1, 0, 0], bias: -0.01 });
  const face = run === 'ew' ? 0 : 0.02, n = Math.round((s1 - s0) / PK.pitch);
  for (let k = 0; k < n; k++) { const s = s0 + (k + 0.5) * (s1 - s0) / n;
    bx(s - 0.04, s + 0.04, 0, 0.02, 0.08, PK.h - 0.06, run === 'ew' ? { s: T.pkFace } : { e: T.pkLit, s: T.pkRail });
    const t = (a, z) => { const p = A(a, face); return [p[0], p[1], z]; };
    C.face([t(s - 0.04, PK.h - 0.06), t(s + 0.04, PK.h - 0.06), t(s, PK.h + 0.02)], T.pkFace, { normal: run === 'ew' ? [0, -1, 0] : [1, 0, 0] }); }
}
function gateLeaf(C, run) {
  // a 1 m opening between post centres: the leaf 0.88 m, five pickets, two rails and a brace on the camera side, a latch
  const A = (s, c) => run === 'ew' ? [s, c] : [c, s];
  const bx = (a0, a1, c0, c1, z0, z1, cols) => { const p = A(a0, c0), q = A(a1, c1); C.box(Math.min(p[0], q[0]), Math.max(p[0], q[0]), Math.min(p[1], q[1]), Math.max(p[1], q[1]), z0, z1, cols); };
  const fr = run === 'ew' ? [-0.06, -0.02] : [0.02, 0.06], L0 = -0.44, L1 = 0.44, lit = run === 'ew' ? { s: T.pkLit, top: T.pkTop } : { e: T.pkLit, top: T.pkTop };
  for (const z of PK.rails) bx(L0, L1, fr[0], fr[1], z, z + PK.rail, lit);
  if (run === 'ns') C.face([[-0.01, L0, 0.08], [-0.01, L1, 0.08], [-0.01, L1, PK.h - 0.06], [-0.01, L0, PK.h - 0.06]], T.pkRail, { normal: [1, 0, 0], bias: -0.01 });
  // the brace, hinge foot to latch head, as a flat strip on the rails' face
  const c = run === 'ew' ? fr[0] : fr[1], P = (a, z) => { const p = A(a, c); return [p[0], p[1], z]; };
  C.face([P(L0 + 0.02, PK.rails[0]), P(L0 + 0.14, PK.rails[0]), P(L1 - 0.02, PK.rails[1] + PK.rail), P(L1 - 0.14, PK.rails[1] + PK.rail)], T.pkLit, { normal: run === 'ew' ? [0, -1, 0] : [1, 0, 0], bias: 0.001 });
  const n = 5; for (let k = 0; k < n; k++) { const s = L0 + (k + 0.5) * (L1 - L0) / n;
    bx(s - 0.04, s + 0.04, 0, 0.02, 0.08, PK.h - 0.06, run === 'ew' ? { s: T.pkFace } : { e: T.pkFace, s: T.pkRail });
    const fc = run === 'ew' ? 0 : 0.02, t = (a, z) => { const p = A(a, fc); return [p[0], p[1], z]; };
    C.face([t(s - 0.04, PK.h - 0.06), t(s + 0.04, PK.h - 0.06), t(s, PK.h + 0.02)], T.pkFace, { normal: run === 'ew' ? [0, -1, 0] : [1, 0, 0] }); }
  bx(L1 - 0.1, L1 - 0.02, fr[0] - (run === 'ew' ? 0.03 : 0), fr[1] + (run === 'ew' ? 0 : 0.03), 0.56, 0.64, run === 'ew' ? { s: T.iron, top: T.iron } : { e: T.iron, top: T.iron });
}
const PICKET = {};
PICKET.picketEW = () => { const C = canvas(0); picketRun(C, 'ew', -0.5, 0.5); const p = C.picture(); return trimX(settle(p), -16, 32); };
PICKET.picketNS = () => { const C = canvas(LEAN.picketNS.px, LEAN.picketNS.hinge); picketRun(C, 'ns', -0.5, 0.5, { ext: 0.03 }); return settle(C.picture()); };
PICKET.picketPost = () => { const C = canvas(0); C.box(-0.06, 0.06, -0.06, 0.06, 0, 1.05, { s: T.pkFace, top: T.pkTop }); C.box(-0.08, 0.08, -0.08, 0.08, 1.05, 1.1, { s: T.pkLit, top: T.pkTop }); return settle(C.picture()); };
PICKET.picketGateEW = () => { const C = canvas(0); gateLeaf(C, 'ew'); return settle(C.picture()); };
PICKET.picketGateNS = () => { const C = canvas(LEAN.picketNS.px, LEAN.picketNS.hinge); gateLeaf(C, 'ns'); return settle(C.picture()); };
/* an EW bay is cut to exactly its 32 px so bays laid every metre butt */
function trimX(p, x0, w) { const out = new Uint8ClampedArray(w * p.h * 4); for (let y = 0; y < p.h; y++) for (let x = 0; x < w; x++) { const sx = x + x0 + p.px; if (sx < 0 || sx >= p.w) continue; for (let c = 0; c < 4; c++) out[(y * w + x) * 4 + c] = p.rgba[(y * p.w + sx) * 4 + c]; }
  return { w, h: p.h, rgba: out, px: -x0, py: p.py }; }

// =========================================================================================================================
// HEDGES. One projection for both directions (lean 8 px a metre, hinged at the ground), so a corner joins with no seam.
// Faces carry leaf MASSES, not per-pixel texture: flat blobs 3 to 6 px drawn as pixel shapes, lit masses one tone up (each
// on its own shadow, one tone down, a pixel below and right) and a few shadow pockets, on a flat middle tone. Each mass is placed on a lattice in plan metres that repeats every
// metre and is measured from the run's vertex (a bay's ground point is half a metre from it), so the masses of a bay, its
// neighbours, the corner fills and the bays that cross at a corner land on the same pixels.
// A bay draws its top and its camera faces along its length and never its end faces; ends and corners are their own pieces.
// =========================================================================================================================
const HG = { hedge: { h: 1.5, d: 0.9, pal: T.privet }, hedgeLow: { h: 1.0, d: 0.7, pal: T.box } };
const MASS = {
  cell: 0.2, per: 5,                    // a 0.2 m lattice, 5 cells a metre (period 1 m along a run)
  lit: [['.####.', '######', '######', '.####.'], ['.###.', '#####', '#####', '.###.'], ['.###.', '#####', '.###.'], ['.##.', '####', '.##.']],
  dark: [['####', '.##.'], ['###', '.#.'], ['.#.', '###', '.#.'], ['.##.', '####']],
  pLit: 0.62, pDark: 0.3,
};
const mod = (a, m) => ((a % m) + m) % m;
/* a face's masses: toPoint(u, v) -> the 3D point of lattice coordinate (u, v) on the face; u repeats every metre (from the
   vertex), v is the other way (plan metres on a top, height on a side). Returns col(pt) for canvas.face. */
function massTex(C, tones, toPoint, u0, u1, v0, v1, seed, vPeriodic) {
  const map = new Map(), c = MASS.cell, stamp = (x, y, mask, tone) => mask.forEach((row, j) => { for (let i = 0; i < row.length; i++) if (row[i] === '#') map.set((x + i) + ',' + (y + j), tone); });
  const iu0 = Math.floor(u0 / c) - 2, iu1 = Math.ceil(u1 / c) + 2, iv0 = Math.floor(v0 / c) - 2, iv1 = Math.ceil(v1 / c) + 2;
  const key = (iu, iv, k) => hsh(mod(iu, MASS.per), vPeriodic ? mod(iv, MASS.per) : iv, seed * 16 + k);
  for (const pass of ['dark', 'lit']) for (let iv = iv0; iv <= iv1; iv++) for (let iu = iu0; iu <= iu1; iu++) {
    const lit = pass === 'lit', off = lit ? 0 : 0.5, k0 = lit ? 0 : 4;
    if (key(iu, iv, k0) >= (lit ? MASS.pLit : MASS.pDark)) continue;
    const shapes = MASS[pass], mask = shapes[Math.floor(key(iu, iv, k0 + 1) * shapes.length)];
    const u = (iu + off + 0.15 + 0.5 * key(iu, iv, k0 + 2)) * c, v = (iv + off + 0.15 + 0.5 * key(iu, iv, k0 + 3)) * c;
    const s = C.proj(toPoint(u, v));
    const x = Math.floor(s[0]) - (mask[0].length >> 1), y = Math.floor(s[1]) - (mask.length >> 1);
    if (lit) stamp(x + 1, y + 1, mask, tones[0]);   // a lit mass sits on its own shadow: one step down, a pixel below and right
    stamp(x, y, mask, lit ? tones[2] : tones[0]);
  }
  return (pt) => { const s = C.proj(pt); return map.get(Math.floor(s[0] + 1e-6) + ',' + Math.floor(s[1] + 1e-6)) || tones[1]; };
}
/* the faces of a hedge piece whose ground point sits (oe, on) metres from the vertex the lattice is measured from. The top's
   lattice is (e, n) from the vertex for every piece, so where an east-west and a north-south bay overlap at a corner they
   draw the same masses; a south face's lattice runs along e, an east face's along n. */
function hedgeFaces(kind, C, oe, on) {
  const { h, pal } = HG[kind], R = 1.6, seed = kind === 'hedge' ? 1 : 2;
  return { h,
    top: massTex(C, pal.top, (u, v) => [u - oe, v - on, h], -R, R, -R, R, seed, true),
    s: (nFace) => massTex(C, pal.s, (u, z) => [u - oe, nFace, z], -R, R, 0, h, seed + 4, false),
    e: (eFace) => massTex(C, pal.e, (u, z) => [eFace, u - on, z], -R, R, 0, h, seed + 8, false) };
}
/* a hedge's masses are shapes, not specks: a patch of one tone smaller than min pixels (4-connected) takes the tone that
   borders it most. Repeats until none is left; empty pixels are never filled and never counted as a tone. */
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
function hedgeCanvas() { return canvas(LEAN.hedge.px, LEAN.hedge.hinge); }
const HEDGE = {};
for (const kind of Object.keys(HG)) {
  const { d } = HG[kind], hd = d / 2, ext = 0.025;
  // an east-west bay's ground point is half a metre east of the vertex west of it; a north-south bay's half a metre north
  HEDGE[kind + 'EW'] = () => { const C = hedgeCanvas(), F = hedgeFaces(kind, C, 0.5, 0); C.box(-0.5, 0.5, -hd, hd, 0, F.h, { top: F.top, s: F.s(-hd) }); return settle(absorb(C.picture(), 3)); };
  HEDGE[kind + 'NS'] = () => { const C = hedgeCanvas(), F = hedgeFaces(kind, C, 0, 0.5); C.box(-hd, hd, -0.5 - ext, 0.5 + ext, 0, F.h, { top: F.top, e: F.e(hd) }); return settle(absorb(C.picture(), 3)); };
  // corner fills, named like the path and lane junctions by the ways the hedge leaves the vertex (CornerNE: runs north and
  // east, so it fills the vertex's south-west quadrant): the quadrant the two bays leave open, with only the outside faces
  for (const [nm, qe, qn, faces] of [['CornerSW', 1, 1, 'e'], ['CornerSE', -1, 1, ''], ['CornerNE', -1, -1, 's'], ['CornerNW', 1, -1, 'se']]) {
    HEDGE[kind + nm] = () => { const C = hedgeCanvas(), F = hedgeFaces(kind, C, 0, 0), e0 = Math.min(0, qe * hd), e1 = Math.max(0, qe * hd), n0 = Math.min(0, qn * hd), n1 = Math.max(0, qn * hd);
      C.box(e0, e1, n0, n1, 0, F.h, { top: F.top, s: faces.includes('s') ? F.s(n0) : null, e: faces.includes('e') ? F.e(e1) : null }); return settle(absorb(C.picture(), 3)); };
  }
  // ends: a NS run's south end shows its south face; an EW run's east end shows its east face (north and west ends show nothing)
  HEDGE[kind + 'EndS'] = () => { const C = hedgeCanvas(), F = hedgeFaces(kind, C, 0, 0); C.face([[-hd, 0, 0], [hd, 0, 0], [hd, 0, F.h], [-hd, 0, F.h]], F.s(0), { normal: [0, -1, 0] }); return settle(absorb(C.picture(), 3)); };
  HEDGE[kind + 'EndE'] = () => { const C = hedgeCanvas(), F = hedgeFaces(kind, C, 0, 0); C.face([[0, -hd, 0], [0, hd, 0], [0, hd, F.h], [0, -hd, F.h]], F.e(0), { normal: [1, 0, 0] }); return settle(absorb(C.picture(), 3)); };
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

module.exports = { T, LEAN, FP, LN, PK, HG, FLAG, LANE, PICKET, HEDGE, MAIL, settle };
