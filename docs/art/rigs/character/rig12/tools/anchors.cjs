#!/usr/bin/env node
/* Hidden Harbours — character kit 12.4: tools/anchors.cjs marks the anchors on the ten core bodies and measures them.
     node tools/anchors.cjs     writes renders/proof/anchors.headSize.{1x,3x}.png, anchors.stance.{1x,3x}.png and anchors.json
   Sheet 1 (head size): rows are the ten core bodies, each at regular, large, big, huge (40 rows); columns the 8 headings; idle frame 0,
   the body in its own proposed stance and its own hat. Sheet 2 (stance): rows are the ten core bodies, each in plain, easy, hips, folded,
   stooped (50 rows); columns are 8 frames spread over the idle loop, facing SE, at the big head.
   One game pixel per mark, drawn over the figure:
     red     head      the head bone at the head's middle (D.headMid): where the look-at and the head snap are measured
     white   crown     the top of the head bone's skull at this head size: where a hat's crown starts
     magenta tool_R    right palm: the held item's socket          cyan  tool_L    left palm
     yellow  carry_L, carry_R  the pail / oar sockets              orange carry_mid the tray socket
     blue    back      the slung-rod socket on the chest           green  seat      the pelvis bone: what a seat or a saddle places
   The marks are in the bones, not the mesh: head size scales only what hangs on the head bone, so no socket moves with it. */
'use strict';
const fs = require('fs'), path = require('path'), vm = require('vm'), zlib = require('zlib');
const ROOT = path.resolve(__dirname, '..'), abs = (p) => path.join(ROOT, p);
for (const f of ['Art/characterIsoRig12.js', 'Art/characterIsoRig12.poses.js']) vm.runInThisContext(fs.readFileSync(abs(f), 'utf8'), { filename: f });
const C = globalThis.CharacterIso12, K = require('./kit.js');
const PROP = JSON.parse(fs.readFileSync(abs('data/people.proposal.json'), 'utf8')).people;
const mV = (R, v) => [R[0] * v[0] + R[1] * v[1] + R[2] * v[2], R[3] * v[0] + R[4] * v[1] + R[5] * v[2], R[6] * v[0] + R[7] * v[1] + R[8] * v[2]];
const at = (w, off) => { const q = mV(w.R, off); return [w.p[0] + q[0], w.p[1] + q[1], w.p[2] + q[2]]; };
const MARKS = [['head', [230, 30, 30]], ['crown', [255, 255, 255]], ['tool_R', [255, 0, 255]], ['tool_L', [0, 255, 255]], ['carry_L', [255, 235, 0]], ['carry_R', [255, 235, 0]], ['carry_mid', [255, 140, 0]], ['back', [40, 90, 255]], ['seat', [0, 220, 60]]];
const HEADP = { head: 1, hair: 1, hat: 1, hood: 1, nose: 1, ear: 1, beard: 1, face: 1 };
const CW = 40, CH = 72, OX = 20, OY = 24, GREY = 128;
const DIRS = ['N', 'NE', 'E', 'SE', 'S', 'SW', 'W', 'NW'];
function cell(build, frame, dir) { const r = C.render({ build, clip: 'idle', frame, dir }), S = r.S, B = S.B, ix = B.sk.ix, W = S.W, D = B.D, out = { r, pts: {} };
  const kH = C.HEAD_SIZES[build.headSize || 'regular'], top = D.headTop != null ? D.headTop : null;
  const P = { head: at(W[ix.head], D.headMid), seat: W[ix.pelvis].p };
  /* the crown: the top of the drawn skull on the head bone's own axis */
  let crownUp = 0; for (const f of B.mesh.faces) if (f.part === 'head') for (const p of f.v) crownUp = Math.max(crownUp, p[2] - B.sk.bones[ix.head].p[2]);
  P.crown = at(W[ix.head], [0, 0, crownUp]);
  for (const id of ['tool_R', 'tool_L', 'carry_L', 'carry_R', 'carry_mid', 'back']) P[id] = W[ix[id]].p;
  for (const [id] of MARKS) { const q = C.proj(P[id], r.cam); let sx = q.sx, sy = q.sy; if ((id === 'head' || id === 'crown') && r.snap) { sx += r.snap[0]; sy += r.snap[1]; } out.pts[id] = [Math.floor(sx), Math.floor(sy)]; }
  out.world = P; out.kH = kH; return out; }
function sheet(rows) { const cols = Math.max(...rows.map((r) => r.length)), W = cols * CW, H = rows.length * CH, px = new Uint8Array(W * H * 4).fill(GREY); for (let i = 3; i < px.length; i += 4) px[i] = 255;
  rows.forEach((row, ri) => row.forEach((c, ci) => { const r = c.r; for (let y = 0; y < CH; y++) for (let x = 0; x < CW; x++) { const a = ((y + OY) * r.W + x + OX) * 4; if (!r.rgba[a + 3]) continue; const d = ((ri * CH + y) * W + ci * CW + x) * 4; px[d] = r.rgba[a]; px[d + 1] = r.rgba[a + 1]; px[d + 2] = r.rgba[a + 2]; }
    for (const [id, col] of MARKS) { const [X, Y] = c.pts[id], x = X - OX, y = Y - OY; if (x < 0 || y < 0 || x >= CW || y >= CH) continue; const d = ((ri * CH + y) * W + ci * CW + x) * 4; px[d] = col[0]; px[d + 1] = col[1]; px[d + 2] = col[2]; } }));
  return { W, H, rgba: px }; }
const scale = (img, s) => { const o = new Uint8Array(img.W * s * img.H * s * 4); for (let y = 0; y < img.H * s; y++) for (let x = 0; x < img.W * s; x++) { const a = ((y / s | 0) * img.W + (x / s | 0)) * 4, d = (y * img.W * s + x) * 4; o[d] = img.rgba[a]; o[d + 1] = img.rgba[a + 1]; o[d + 2] = img.rgba[a + 2]; o[d + 3] = 255; } return { W: img.W * s, H: img.H * s, rgba: o }; };
const png = (img, file) => { fs.mkdirSync(path.dirname(abs(file)), { recursive: true }); fs.writeFileSync(abs(file), K.pngBytes(img.W, img.H, zlib.deflateSync(Buffer.from(K.scanlines(img.W, img.H, img.rgba)), { level: 9 }))); };
const dist = (a, b) => Math.hypot(a[0] - b[0], a[1] - b[1], a[2] - b[2]), r5 = (v) => Math.round(v * 1e5) / 1e5;
const report = { schema: 'hidden-harbours/character-anchors@1', rig: 'characterIsoRig12.js', revision: C.revision, marks: Object.fromEntries(MARKS.map(([id, c]) => [id, 'rgb(' + c.join(',') + ')'])),
  note: 'head and crown are measured on the head bone, the six sockets are the rig\'s own, seat is the pelvis bone. There is no separate hat socket: a hat is mesh on the head bone and is scaled with the head.', headSize: {}, stance: {} };

/* ---- sheet 1: every head size ---- */
{ const rows = [];
  for (const k of C.CAST10) { const ref = {};
    for (const hs of C.PERSON_OPTIONS.headSize) { const b = Object.assign(C.normBuild(k, { headSize: hs, stance: PROP[k].stance }), { preset: null }), row = []; let onHead = 0, crownOn = 0, moved = 0;
      for (let d = 0; d < 8; d++) { const c = cell(b, 0, d); row.push(c);
        const hit = (id) => { const [X, Y] = c.pts[id], f = c.r.face[Y * c.r.W + X]; return f >= 0 && HEADP[c.r.faces[f].part] ? 1 : 0; };
        onHead += hit('head');
        /* the crown mark, or the pixel under it, is on the head, the hair or the hat (the crown is the skull's very top: its pixel can be the hat's) */
        { const [X, Y] = c.pts.crown; let ok = 0; for (const dy of [0, 1, 2]) { const f = c.r.face[(Y + dy) * c.r.W + X]; if (f >= 0 && HEADP[c.r.faces[f].part]) ok = 1; } crownOn += ok; }
        for (const id of ['tool_R', 'tool_L', 'carry_L', 'carry_R', 'carry_mid', 'back', 'seat']) { if (!ref[id + d]) ref[id + d] = c.world[id]; moved = Math.max(moved, dist(ref[id + d], c.world[id])); } }
      rows.push(row); (report.headSize[k] = report.headSize[k] || {})[hs] = { hat: b.hat, headMarkOnTheHead: onHead + ' / 8', crownMarkOnHeadHairOrHat: crownOn + ' / 8', socketsMovedFromRegular_m: r5(moved) }; } }
  const img = sheet(rows); png(img, 'renders/proof/anchors.headSize.1x.png'); png(scale(img, 3), 'renders/proof/anchors.headSize.3x.png'); }

/* ---- sheet 2: every stance over the idle loop ---- */
{ const rows = [], N = C.ANIMS[C.clipDef('idle').anim].frames;
  for (const k of C.CAST10) for (const st of C.PERSON_OPTIONS.stance) { const b = Object.assign(C.normBuild(k, { headSize: 'big', stance: st }), { preset: null }), row = []; let slipR = 0, slipL = 0, pxR = 0, n = 0, d0R = null, d0L = null;
    for (let f = 0; f < N; f++) { const c = cell(b, f, 3), S = c.r.S, ix = S.B.sk.ix, hr = S.W[ix.hand_R].p, hl = S.W[ix.hand_L].p, dR = dist(c.world.tool_R, hr), dL = dist(c.world.tool_L, hl);
      if (d0R == null) { d0R = dR; d0L = dL; } slipR = Math.max(slipR, Math.abs(dR - d0R)); slipL = Math.max(slipL, Math.abs(dL - d0L));
      /* at 1x: the palm mark is within 2 px of a pixel of that hand, or the hand is hidden behind the body */
      const [X, Y] = c.pts.tool_R; let near = 0, any = 0; for (let i = 0; i < c.r.face.length; i++) { const fi = c.r.face[i]; if (fi < 0 || c.r.faces[fi].part !== 'hand_R') continue; any = 1; if (Math.abs(i % c.r.W - X) <= 2 && Math.abs((i / c.r.W | 0) - Y) <= 2) { near = 1; break; } }
      pxR += (near || !any) ? 1 : 0; n++;
      if (f % Math.max(1, Math.round(N / 8)) === 0 && row.length < 8) row.push(c); }
    rows.push(row); (report.stance[k] = report.stance[k] || {})[st] = { idleFrames: N, palmToHandBone_change_m: { right: r5(slipR), left: r5(slipL) }, rightPalmMarkWithin2pxOfTheHand: pxR + ' / ' + n }; }
  const img = sheet(rows); png(img, 'renders/proof/anchors.stance.1x.png'); png(scale(img, 3), 'renders/proof/anchors.stance.3x.png'); }

let worstMove = 0, worstSlip = 0, headBad = 0, crownBad = 0, palmBad = 0;
for (const k in report.headSize) for (const hs in report.headSize[k]) { const r = report.headSize[k][hs]; worstMove = Math.max(worstMove, r.socketsMovedFromRegular_m); if (r.headMarkOnTheHead !== '8 / 8') headBad++; if (r.crownMarkOnHeadHairOrHat !== '8 / 8') crownBad++; }
for (const k in report.stance) for (const st in report.stance[k]) { const r = report.stance[k][st]; worstSlip = Math.max(worstSlip, r.palmToHandBone_change_m.right, r.palmToHandBone_change_m.left); const [a, b] = r.rightPalmMarkWithin2pxOfTheHand.split(' / '); if (a !== b) palmBad++; }
report.summary = { socketsMoveWithHeadSize_m: worstMove, headMarkOffTheHead_rows: headBad, crownMarkOffTheHead_rows: crownBad, palmSlipsInAnyStance_m: worstSlip, palmMarkAwayFromHand_rows: palmBad };
fs.writeFileSync(abs('renders/proof/anchors.json'), JSON.stringify(report, null, 1));
console.log('anchors: ' + JSON.stringify(report.summary));
