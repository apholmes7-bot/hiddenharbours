#!/usr/bin/env node
/* Player clip contact sheets for character rig 10.3: the two-hand carry, picking shellfish, the bench. Node 18 or later, built-ins only.

     node docs/art/rigs/previews/player-clips/render-player-sheets.cjs                 every clip, the review builds, 1x and 4x
     node docs/art/rigs/previews/player-clips/render-player-sheets.cjs --builds fisher --clips sitDown --scale 4 --out <dir>

   One sheet per build and clip: rows are the eight facings the rig exports (N NE E SE S SW W NW, the rig's `order`), columns are
   every frame of the clip, each cell `CharacterIso10.render({ build, clip, frame, dir })` exactly as the kit's own renders draw it
   (32 px/m, 40 deg, 80 x 104 cell, contour and head snap on, no keyline, no dither). The 4x sheet is the 1x sheet scaled by 4,
   nearest neighbour, so every art pixel stays one square size.

   Under each figure: a 1 px ground tick under the heel and toe of each foot AS FRAME 0 HAS THEM, two rows below the ground point.
   A foot that slid off its ground point leaves its tick behind. The cell, gutter and tick colours are flat.

   It also prints, per build and clip, what it measured from the solver (not from pixels):
     drift   the largest move of a planted foot's heel or toe ground point from frame 0, in mm, in the world: a foot that has lifted is
             left out from then on, and the walk start's own travel (pins work.travel_m) is added back; the carry walk is not measured
             (its feet run back at the walk speed, as the walk's do, and the contacts gate holds that);
     lift    the highest any heel or toe ground point rises off the ground (z), in mm;
     seam    a one-shot's frame 0 and last frame against the frame 0 of the clips it hands from and to (HANDOFF), a loop's u = 1 against
             u = 0, skinned, worst vertex, in m (the handoffs and loops gates hold these to TOL.gate_m);
     step    the largest joint turn between two neighbouring frames, deg (sockets excluded), the continuity check's number.
   The rig files are loaded as a page loads them: Art/characterIsoRig10.js, .poses.js, .checks.js with vm.runInThisContext. */
'use strict';
const fs = require('fs'), path = require('path'), vm = require('vm'), zlib = require('zlib');
const RIG = path.resolve(__dirname, '../../character/rig10');
for (const f of ['Art/characterIsoRig10.js', 'Art/characterIsoRig10.poses.js', 'Art/characterIsoRig10.checks.js'])
  vm.runInThisContext(fs.readFileSync(path.join(RIG, f), 'utf8'), { filename: f });
const C = globalThis.CharacterIso10, K = require(path.join(RIG, 'tools/kit.js')), H = C.checkHelpers;

const argv = process.argv.slice(2), arg = (k, d) => { const i = argv.indexOf(k); return i >= 0 ? argv[i + 1] : d; };
/* the player clips this pass adds, and what each one-shot hands from and to */
const CLIPS = ['twoHandIdle', 'twoHandStart', 'twoHandWalk', 'twoHandLift', 'twoHandSet', 'pickShell', 'sitDown', 'sitIdle', 'standUp'];
const HANDOFF = { twoHandStart: ['twoHandIdle', 'twoHandWalk'], twoHandLift: ['idle', 'twoHandIdle'], twoHandSet: ['twoHandIdle', 'idle'],
  pickShell: ['idle', 'idle'], sitDown: ['idle', 'sitIdle'], standUp: ['sitIdle', 'idle'] };
/* the review builds: the player, a woman, an elder man in oilskins, an elder woman, the broadest man, a youth, a child */
const REVIEW = ['fisher', 'ginny', 'skipper', 'nan', 'deckboss', 'hand', 'boy'];
const clips = arg('--clips', CLIPS.join(',')).split(',').filter((c) => C.ANIMS[c]);
const builds = arg('--builds', REVIEW.join(',')).split(',').filter((b) => C.CAST.indexOf(b) >= 0);
const scales = arg('--scale', '1,4').split(',').map(Number);
const out = path.resolve(arg('--out', __dirname));

/* flat colours: cell, gutter, the ground tick, the label ink */
const COL = { cell: [78, 93, 97], gutter: [52, 63, 66], tick: [217, 180, 90], ink: [226, 230, 222] };
const LM = 20, TM = 16, GUT = 2;

/* a 3 x 5 pixel font for the labels, rows top to bottom */
const FONT = { A: '010101111101101', B: '110101110101110', C: '011100100100011', D: '110101101101110', E: '111100110100111', F: '111100110100100',
  G: '011100101101011', H: '101101111101101', I: '111010010010111', J: '001001001101010', K: '101101110101101', L: '100100100100111',
  M: '101111111101101', N: '110101101101101', O: '010101101101010', P: '110101110100100', Q: '010101101110011', R: '110101110101101',
  S: '011100010001110', T: '111010010010010', U: '101101101101111', V: '101101101101010', W: '101101111111101', X: '101101010101101',
  Y: '101101010010010', Z: '111001010100111', 0: '111101101101111', 1: '010110010010111', 2: '110001010100111', 3: '110001010001110',
  4: '101101111001001', 5: '111100110001110', 6: '011100110101010', 7: '111001010010010', 8: '010101010101010', 9: '010101011001110',
  ' ': '000000000000000', '-': '000000111000000', '.': '000000000000010', '/': '001001010100100', ':': '000010000010000', '=': '000111000111000' };
function text(img, W, x, y, s, col) { s = String(s).toUpperCase(); for (const ch of s) { const g = FONT[ch] || FONT[' '];
  for (let r = 0; r < 5; r++) for (let c = 0; c < 3; c++) if (g[r * 3 + c] === '1') put(img, W, x + c, y + r, col); x += 4; } }
const textW = (s) => String(s).length * 4 - 1;
function put(img, W, x, y, col) { if (x < 0 || y < 0 || x >= W) return; const i = (y * W + x) * 4; if (i + 3 >= img.length) return; img[i] = col[0]; img[i + 1] = col[1]; img[i + 2] = col[2]; img[i + 3] = 255; }

const sub = (a, b) => [a[0] - b[0], a[1] - b[1], a[2] - b[2]], add = (a, b) => [a[0] + b[0], a[1] + b[1], a[2] + b[2]];
const mV = (R, v) => [R[0] * v[0] + R[3] * v[1] + R[6] * v[2], R[1] * v[0] + R[4] * v[1] + R[7] * v[2], R[2] * v[0] + R[5] * v[1] + R[8] * v[2]];
/* the heel and toe ground points of a foot: the sole runs 0.083 m behind the ankle to 0.178 m ahead of it (the pose library's footPivot) */
function groundPoints(S, B, s) { const W = S.W[B.sk.ix['foot_' + s]], fk = B.D.footK || 1, h = B.D.ankle;
  return [add(W.p, mV(W.R, [0, -0.083 * fk, -h])), add(W.p, mV(W.R, [0, 0.178 * fk, -h]))]; }

function measure(build, clip) { const B = C.buildOf(build), A = C.ANIMS[clip], last = A.frames - 1;
  const S0 = C.evalClip(clip, C.uOf(clip, 0), B), g0 = { L: groundPoints(S0, B, 'L'), R: groundPoints(S0, B, 'R') };
  let drift = 0, lift = 0; const gone = { L: false, R: false }, walks = clip === 'twoHandWalk';
  for (let k = 0; k < A.frames; k++) { const S = C.evalClip(clip, C.uOf(clip, k), B), tr = (S.I.pins.work && S.I.pins.work.travel_m) || 0;
    for (const s of ['L', 'R']) { if (!S.I.plant[s]) gone[s] = true;
      groundPoints(S, B, s).forEach((p, j) => { const q = g0[s][j], z = p[2] - q[2];
        lift = Math.max(lift, z);
        /* a point on the ground must not move; a point lifted by the heel peeling up may swing, its partner holds */
        if (!walks && !gone[s] && z < 0.0005) drift = Math.max(drift, Math.hypot(p[0] - q[0], p[1] + tr - q[1])); }); } }
  const sk = (n, u) => H.skin(B, C.evalClip(n, u, B).W), ho = HANDOFF[clip];
  const seam = ho ? Math.max(H.maxDelta(sk(clip, 0), sk(ho[0], 0)), H.maxDelta(sk(clip, C.uOf(clip, last)), sk(ho[1], 0))) : H.maxDelta(sk(clip, 0), sk(clip, 1));
  const cl = C.clip(clip, B.key); let step = 0, at = '';
  for (let k = 1; k < cl.tracks.length; k++) for (const id of cl.bones) { if (C.SOCKETS[id] != null) continue;
    const a = cl.tracks[k - 1].bones[id].rot, b = cl.tracks[k].bones[id].rot, d = Math.abs(a[0] * b[0] + a[1] * b[1] + a[2] * b[2] + a[3] * b[3]);
    const ang = 2 * Math.acos(Math.min(1, d)) * 180 / Math.PI; if (ang > step) { step = ang; at = 'f' + (k - 1) + '-' + k + ' ' + id; } }
  return { drift_mm: walks ? null : drift * 1000, lift_mm: lift * 1000, seam_m: seam, step_deg: step, stepAt: at, g0, B }; }

function sheet(build, clip, m) { const A = C.ANIMS[clip], cols = A.frames, rows = 8, cw = C.W, ch = C.H;
  const Wd = LM + cols * cw + (cols - 1) * GUT, Hd = TM + rows * ch + (rows - 1) * GUT, img = new Uint8Array(Wd * Hd * 4);
  for (let i = 0; i < Wd * Hd; i++) { img[i * 4] = COL.gutter[0]; img[i * 4 + 1] = COL.gutter[1]; img[i * 4 + 2] = COL.gutter[2]; img[i * 4 + 3] = 255; }
  text(img, Wd, 2, 2, clip + '  ' + A.frames + ' X ' + A.ms + 'MS = ' + (A.frames * A.ms / 1000).toFixed(1) + 'S  ' + (A.oneShot ? 'ONE-SHOT' : 'LOOP') + '  ' + build, COL.ink);
  for (let f = 0; f < cols; f++) { const x0 = LM + f * (cw + GUT); text(img, Wd, x0 + ((cw - textW(f)) >> 1), 9, f, COL.ink); }
  for (let d = 0; d < rows; d++) { const y0 = TM + d * (ch + GUT), lab = C.order[d];
    text(img, Wd, (LM - textW(lab)) >> 1, y0 + (ch >> 1) - 2, lab, COL.ink);
    const cam = { dir: d }, ticks = [];
    for (const s of ['L', 'R']) for (const p of m.g0[s]) { const q = C.project(p, cam); ticks.push([Math.floor(q.x), Math.floor(q.y) + 2]); }
    for (let f = 0; f < cols; f++) { const x0 = LM + f * (cw + GUT), R = C.render({ build, clip, frame: f, dir: d });
      for (let y = 0; y < ch; y++) for (let x = 0; x < cw; x++) put(img, Wd, x0 + x, y0 + y, COL.cell);
      for (const [tx, ty] of ticks) if (tx >= 0 && tx < cw && ty >= 0 && ty < ch) put(img, Wd, x0 + tx, y0 + ty, COL.tick);
      for (let y = 0; y < ch; y++) for (let x = 0; x < cw; x++) { const a = (y * cw + x) * 4; if (R.rgba[a + 3]) put(img, Wd, x0 + x, y0 + y, [R.rgba[a], R.rgba[a + 1], R.rgba[a + 2]]); } } }
  return { W: Wd, H: Hd, rgba: img }; }

function scaled(g, s) { if (s === 1) return g; const W = g.W * s, Hh = g.H * s, o = new Uint8Array(W * Hh * 4);
  for (let y = 0; y < Hh; y++) for (let x = 0; x < W; x++) { const a = (Math.floor(y / s) * g.W + Math.floor(x / s)) * 4, d = (y * W + x) * 4; o[d] = g.rgba[a]; o[d + 1] = g.rgba[a + 1]; o[d + 2] = g.rgba[a + 2]; o[d + 3] = g.rgba[a + 3]; }
  return { W, H: Hh, rgba: o }; }
const png = (g) => Buffer.from(K.pngBytes(g.W, g.H, zlib.deflateSync(Buffer.from(K.scanlines(g.W, g.H, g.rgba)), { level: 9 })));

const report = [];
for (const b of builds) for (const c of clips) { const m = measure(b, c), g = sheet(b, c, m);
  for (const s of scales) { const dir = path.join(out, s + 'x'); fs.mkdirSync(dir, { recursive: true }); fs.writeFileSync(path.join(dir, b + '.' + c + '.png'), png(scaled(g, s))); }
  const row = { build: b, clip: c, frames: C.ANIMS[c].frames, ms: C.ANIMS[c].ms, drift_mm: m.drift_mm == null ? null : +m.drift_mm.toFixed(3), lift_mm: +m.lift_mm.toFixed(1), seam_m: +m.seam_m.toFixed(7), step_deg: +m.step_deg.toFixed(1), stepAt: m.stepAt };
  report.push(row); process.stdout.write(JSON.stringify(row) + '\n'); }
if (!argv.includes('--no-report')) fs.writeFileSync(path.join(out, 'measures.json'), JSON.stringify({ rig: C.rig, revision: C.revision, written_by: 'render-player-sheets.cjs', rows: report }, null, 1) + '\n');
