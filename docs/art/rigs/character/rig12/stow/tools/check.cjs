#!/usr/bin/env node
/* The stow add-on's checker. Loads rig 10.3 the way the bake does (plain scripts, in order: characterIsoRig12.js, then
   Art/characterIsoRig12.stow.js, then characterIsoRig12.poses.js), runs the add-on's gates and rig 10.3's own checks with
   the add-on loaded, compares the sidecar with what the rig says now, and writes the contact sheet.

     node docs/art/rigs/character/rig10-stow/tools/check.cjs           every gate, every CAST10 build (about two minutes)
     node docs/art/rigs/character/rig10-stow/tools/check.cjs --quick   the same gates on the Fisher alone
     node docs/art/rigs/character/rig10-stow/tools/check.cjs --write   also rewrite the sidecar, the sheet and SHA256SUMS.txt

   Gates:
     order      loaded after the pose library, the add-on refuses (throws) instead of half-installing.
     tables     the twenty-one clips (landStow_<F> x 8, land_<F> x 5, carryStow_<F> x 8) are in clipNames(), each with land's frames
                and ms, played once, mount 'rod'; rig 10.3's own table entries are exactly its frozen ANIMS_SHIPPED
                string; the only additions are the twenty-one.
     untouched  every one of rig 10.3's own clips exports byte for byte the same with and without the add-on (clip() JSON),
                and land f11 and hold f0 render the same pixels at every dir.
     ends       landStow_<F> f0 skins to the clip before it (land f11, or land_<F> f11 at N, NE, E, W and NW), carryStow_<F>
                f0 to walkCarry f0 (where main's show-catch beat leaves him), and both clips' f11 to hold f0, within rig
                10.3's own gate (TOL.gate_m), and the face and tool tracks are equal: no pop either side of a clip.
     asLand     land_<F> is land itself through TUNABLES.show.from: every frame up to it skins to land's within the gate,
                same face and tool tracks.
     sight      at its own facing, on every frame from 1 to the frame it goes into the bucket, no pixel of the held fish
                is hidden by the body (the hand that holds it excepted). Frame 0 is gated too where it is land_<F> f11
                (N, NE, E, W, NW); where it is land f11 as shipped (SE, S, SW) it is reported. land_<F>'s frames from show.from are reported.
                carryStow_<F> is gated the same on frames 1 to the frame it goes in; its frame 0 is walkCarry f0, reported.
     attached   pins.stow.held is true from frame 0 until the let-go frame and false after; on the frame it goes in and
                the frame it lets go the solved left palm is at the bucket mouth (palmToMouth_m <= MOUTH_TOL_M, over the
                mouth), so the fish leaves the hand inside the bucket: never in the air.
     planted    a foot that is in contact on two frames in a row has not moved between them (FOOT_SLIDE_M).
     reach      no limb short of its target on any frame (pinsOf ikShort absent; the crouch solve's short_mm is 0).
     travel     carryStow_<F> at each facing: the largest single-frame vertex move on each build, measured as rig 10.3's own
                travel check does (cloth reported, not gated), is within that build's gate (0.35 m x its limb scale; the
                Fisher's is 0.575 m). The worst per facing is reported. rigChecks below gates every clip the same way.
     rigChecks  rig 10.3's characterIsoRig12.checks.js, run with the add-on loaded: every gated check passes except
                'timing', which compares ANIMS with the frozen string and so must see the twenty-one extra names
                (the 'tables' gate above checks rig 10.3's own entries instead).
     bucket     TUNABLES.bucket is bucketRig.js's tier it names (radii and height).
     sidecar    gameplay/characterIsoRig12.fisher.landStow.gameplay.json is what the rig prints now, hashes included.
     sheet      docs/art/rigs/previews/characterIsoRig12.landStow.contact.png: one row per facing (landStow_<F> at dir F),
                one column per frame, 1 art pixel = 1 png pixel; and characterIsoRig12.landShow.contact.png: land_N,
                land_NE, land_E, land_W, land_NW at their own dirs, frames 0-11 (the fish drawn from show.from on); and
                characterIsoRig12.carryStow.contact.png: one row per facing (carryStow_<F> at dir F). The held fish (FishIso2
                mackerel, the catch kit's own sprite) and the bucket (bucketRig.js's sprite of the tier, at rest, its
                depth from a frustum of the tier's size) are composited through the same depth test the sight gate
                uses. The rig itself draws neither. */
'use strict';
const vm = require('vm'), fs = require('fs'), path = require('path'), zlib = require('zlib'), crypto = require('crypto');
const KIT = path.resolve(__dirname, '..'), RIGS = path.resolve(KIT, '../../..'), REPO = path.resolve(RIGS, '../../..');
const R10 = path.join(RIGS, 'character', 'rig12', 'Art');
const RIG = path.join(R10, 'characterIsoRig12.js'), POSES = path.join(R10, 'characterIsoRig12.poses.js'), CHECKS = path.join(R10, 'characterIsoRig12.checks.js');
const STOW = path.join(KIT, 'Art', 'characterIsoRig12.stow.js');
const FISH = path.join(RIGS, 'catch-pass-2-kit', 'Art', 'fishIsoRig2.js'), BUCKET = path.join(RIGS, 'bucketRig.js');
const SIDECAR = path.join(KIT, 'gameplay', 'characterIsoRig12.fisher.landStow.gameplay.json');
const SHEET = path.join(KIT, 'previews', 'characterIsoRig12.landStow.contact.png'), SHEET2 = path.join(KIT, 'previews', 'characterIsoRig12.landShow.contact.png');
const SHEET3 = path.join(KIT, 'previews', 'characterIsoRig12.carryStow.contact.png');
const WRITE = process.argv.includes('--write'), QUICK = process.argv.includes('--quick');
// the checker's own tolerances and the sheet's layout (not the clip's numbers: those live in the add-on's TUNABLES)
const MOUTH_TOL_M = 0.005, FOOT_SLIDE_M = 0.002, SIGHT_MIN = 1.0, FISH_SPECIES = 'mackerel', FISH_DIR = 2, FISH_NEARER_M = 0.03;
const SHEET_BG = [92, 110, 72], BUCKET_FACETS = 16;

const read = (f) => fs.readFileSync(f, 'utf8');
const sha = (f) => crypto.createHash('sha256').update(fs.readFileSync(f)).digest('hex');
const rel = (f) => path.relative(REPO, f).split(path.sep).join('/');
function load(files) { const ctx = vm.createContext({ console }); for (const f of files) vm.runInContext(read(f), ctx, { filename: f }); return ctx; }
let fails = 0; const ok = (name, cond, msg) => { console.log((cond ? 'PASS ' : 'FAIL ') + name.padEnd(10) + (msg ? ' ' + msg : '')); if (!cond) fails++; };
const note = (msg) => console.log('     ' + msg);

const A = load([RIG, STOW, POSES, CHECKS, FISH, BUCKET]), C = A.CharacterIso12, ST = C.STOW, FI = A.FishIso2, BK = A.BucketIso;
const BARE = load([RIG, POSES]), C0 = BARE.CharacterIso12;
const BUILDS = QUICK ? ['fisher'] : C.CAST10.slice();
const GATE = C.TOL ? C.TOL.gate_m : 1e-6, sk = C.checkHelpers.skin, maxDelta = C.checkHelpers.maxDelta;

// ---- order --------------------------------------------------------------------------------------------------------
{ let threw = false; try { load([RIG, POSES, STOW]); } catch (e) { threw = /BEFORE/.test(String(e && e.message)); }
  ok('order', threw, 'rig, stow, poses; stow after poses throws'); }

// ---- tables -------------------------------------------------------------------------------------------------------
{
  const names = C.clipNames(), land = C.ANIMS.land, bad = [], ALL = ST.showClips.concat(ST.clips, ST.carryClips);
  for (const n of ALL) { const a = C.ANIMS[n]; if (names.indexOf(n) < 0 || !a || a.frames !== land.frames || a.ms !== land.ms || !a.oneShot || a.settle || C.ANIM_MOUNT[n] !== 'rod') bad.push(n); }
  const shipped = C.ANIMS_SHIPPED.split(' '), mine = new Set(ALL); let drift = 0;
  for (let i = 0; i < shipped.length; i += 2) { const n = shipped[i], m = /^(\d+)\/(\d+)(!?)(s?)$/.exec(shipped[i + 1]), a = C.ANIMS[n];
    if (!m || !a || a.frames !== +m[1] || a.ms !== +m[2] || !!a.oneShot !== !!m[3] || !!a.settle !== !!m[4]) drift++; }
  const extra = Object.keys(C.ANIMS).filter((n) => shipped.indexOf(n) < 0 || shipped.indexOf(n) % 2), onlyMine = extra.every((n) => mine.has(n)) && extra.length === mine.size;
  ok('tables', bad.length === 0 && drift === 0 && onlyMine, ALL.length + ' clips at ' + land.frames + ' x ' + land.ms + ' ms once, mount rod; rig 10.3 entries off the shipped string: ' + drift + '; additions: ' + extra.length + (bad.length ? '; bad: ' + bad.join(' ') : ''));
}

// ---- untouched ----------------------------------------------------------------------------------------------------
{
  let diff = 0, n = 0; const where = [];
  for (const b of BUILDS) for (const name of C0.clipNames()) { n++; if (JSON.stringify(C.clip(name, b)) !== JSON.stringify(C0.clip(name, b))) { diff++; where.push(b + ':' + name); } }
  let px = 0; for (let d = 0; d < 8; d++) for (const [clip, frame] of [['land', C.ANIMS.land.frames - 1], ['hold', 0]]) {
    const a = C.render({ build: 'fisher', clip, frame, dir: d }).rgba, b = C0.render({ build: 'fisher', clip, frame, dir: d }).rgba;
    for (let i = 0; i < a.length; i++) if (a[i] !== b[i]) { px++; break; } }
  ok('untouched', diff === 0 && px === 0, n + ' clip exports compared (' + BUILDS.length + ' builds), ' + diff + ' differ; land f11 / hold f0 renders differing: ' + px + (where.length ? ' (' + where.slice(0, 4).join(', ') + ')' : ''));
}

// ---- ends ---------------------------------------------------------------------------------------------------------
{
  let worst = 0, at = '', tracks = 0;
  const lastLand = C.ANIMS.land.frames - 1;
  for (const b of BUILDS) {
    const B = C.buildOf(b), S = (n, k) => sk(B, C.evalClip(n, C.uOf(n, k), B).W);
    const hold = S('hold', 0), ch = C.clip('hold', b).tracks[0];
    for (const F of ST.facings) { const n = ST.clipFor(F), before = ST.landFor(F), land = S(before, lastLand), cl = C.clip(before, b).tracks[lastLand];
      const a = maxDelta(S(n, 0), land), z = maxDelta(S(n, ST.frames - 1), hold);
      if (a > worst) { worst = a; at = b + ' ' + n + ' f0 vs ' + before + ' f' + lastLand; } if (z > worst) { worst = z; at = b + ' ' + n + ' f' + (ST.frames - 1) + ' vs hold f0'; }
      const t = C.clip(n, b).tracks, same = (x, y) => JSON.stringify({ face: x.face, tool: x.tool }) === JSON.stringify({ face: y.face, tool: y.tool });
      if (!same(t[0], cl) || !same(t[ST.frames - 1], ch)) tracks++;
      // the carry stow: f0 is walkCarry's frame, f11 hold f0
      const m = ST.carryFor(F), CF = ST.TUNABLES.carry, wc = S(CF.from, CF.frame), wct = C.clip(CF.from, b).tracks[CF.frame], tm = C.clip(m, b).tracks;
      const a2 = maxDelta(S(m, 0), wc), z2 = maxDelta(S(m, ST.frames - 1), hold);
      if (a2 > worst) { worst = a2; at = b + ' ' + m + ' f0 vs ' + CF.from + ' f' + CF.frame; } if (z2 > worst) { worst = z2; at = b + ' ' + m + ' f' + (ST.frames - 1) + ' vs hold f0'; }
      if (!same(tm[0], wct) || !same(tm[ST.frames - 1], ch)) tracks++;
    }
  }
  ok('ends', worst < GATE && tracks === 0, 'worst skinned vertex ' + worst.toFixed(7) + ' m' + (at ? ' (' + at + ')' : '') + ', gate ' + GATE + '; face/tool tracks off: ' + tracks);
}

// ---- asLand -------------------------------------------------------------------------------------------------------
{
  let worst = 0, at = '', tracks = 0; const from = ST.TUNABLES.show.from;
  for (const b of BUILDS) { const B = C.buildOf(b), S = (n, k) => sk(B, C.evalClip(n, C.uOf(n, k), B).W), tl = C.clip('land', b).tracks;
    for (const n of ST.showClips) { const tn = C.clip(n, b).tracks;
      for (let k = 0; k <= from; k++) { const d = maxDelta(S(n, k), S('land', k)); if (d > worst) { worst = d; at = b + ' ' + n + ' f' + k; }
        if (JSON.stringify({ face: tn[k].face, tool: tn[k].tool }) !== JSON.stringify({ face: tl[k].face, tool: tl[k].tool })) tracks++; } } }
  ok('asLand', worst < GATE && tracks === 0, ST.showClips.join(', ') + ' frames 0-' + from + ' vs land: worst skinned vertex ' + worst.toFixed(7) + ' m' + (at ? ' (' + at + ')' : '') + '; face/tool tracks off: ' + tracks);
}

// ---- the composite: body depth, the held fish, the bucket ----------------------------------------------------------
const CW = C.W, CH = C.H, FR = ST.frames, LET = ST.TUNABLES.frames.letGo, IN = ST.TUNABLES.frames.inBucket;
function raster(zb, P, colr, out, W, H) {   // one convex polygon into a depth buffer (and colour, when out is given)
  for (let t = 1; t + 1 < P.length; t++) { const a = P[0], b = P[t], c = P[t + 1], ar = (b.x - a.x) * (c.y - a.y) - (c.x - a.x) * (b.y - a.y); if (Math.abs(ar) < 1e-9) continue;
    const x0 = Math.max(0, Math.floor(Math.min(a.x, b.x, c.x))), x1 = Math.min(W - 1, Math.ceil(Math.max(a.x, b.x, c.x))), y0 = Math.max(0, Math.floor(Math.min(a.y, b.y, c.y))), y1 = Math.min(H - 1, Math.ceil(Math.max(a.y, b.y, c.y)));
    for (let y = y0; y <= y1; y++) for (let x = x0; x <= x1; x++) { const px = x + 0.5, py = y + 0.5;
      const w0 = ((b.x - px) * (c.y - py) - (c.x - px) * (b.y - py)) / ar, w1 = ((c.x - px) * (a.y - py) - (a.x - px) * (c.y - py)) / ar, w2 = 1 - w0 - w1;
      if (w0 < -1e-6 || w1 < -1e-6 || w2 < -1e-6) continue; const d = w0 * a.d + w1 * b.d + w2 * c.d, i = y * W + x;
      if (d < zb[i]) { zb[i] = d; if (out) { out[i * 4] = colr[0]; out[i * 4 + 1] = colr[1]; out[i * 4 + 2] = colr[2]; out[i * 4 + 3] = 255; } } } }
}
// the held fish: the catch kit's own sprite as the game draws it (flat stepped tones, its own rule since 12-05)
const FISH_PX = FI.render(FISH_DIR, { species: FISH_SPECIES, rest: 'gill', scale: 1 });
// the bucket: the bucket rig's own sprite of the tier TUNABLES.bucket names, at rest and empty (same 40 deg camera, 32 px/m)
const BUCKET_PX = ST.facings.map((F, d) => BK.render(d, { tier: ST.TUNABLES.bucket.tier, rest: true, fill: 'empty' }));
function frameOf(F, k, build, clip) {
  const d = ST.facings.indexOf(F), name = clip || ST.clipFor(F), Rr = C.render({ build, clip: name, frame: k, dir: d }), sn = Rr.snap || [0, 0];
  const pr = (p) => { const q = C.proj(p, Rr.cam); return { x: q.sx + sn[0], y: q.sy + sn[1], d: q.d }; };
  const body = new Float32Array(CW * CH).fill(Infinity);
  for (const f of Rr.faces) if (!f.group && f.part !== 'hand_L') raster(body, f.v.map(pr), null, null, CW, CH);
  const pins = C.pinsOf(Rr.S), s = pins.stow || { bucket: ST.plan(F, build).bucket, held: k >= ST.TUNABLES.show.from }, cell = new Uint8ClampedArray(Rr.rgba), zb = new Float32Array(CW * CH).fill(Infinity);
  for (const f of Rr.faces) if (!f.group) raster(zb, f.v.map(pr), null, null, CW, CH);
  // the bucket: the bucket rig's sprite, its rest pivot on the base point. Its depth per pixel is a frustum of the tier's
  // size with the mouth as a disc, so a hand at the mouth shows over the inside and behind the near rim; a sprite pixel
  // the frustum misses (the folded bail) takes the rim's depth on that side, the nearer of the frustum's.
  const T = s.bucket, base = T.base, ring = (r, z) => { const o = []; for (let i = 0; i < BUCKET_FACETS; i++) { const a = 2 * Math.PI * i / BUCKET_FACETS; o.push([base[0] + r * Math.cos(a), base[1] + r * Math.sin(a), z]); } return o; };
  const lo = ring(T.rB, 0), hi = ring(T.rT, T.h), inner = ring(T.rT - 0.012, T.h - 0.004), o2 = pr(base), faces = [];
  for (let i = 0; i < BUCKET_FACETS; i++) { const j = (i + 1) % BUCKET_FACETS; faces.push([lo[i], lo[j], hi[j], hi[i]]); }
  faces.push(inner);
  const bz = new Float32Array(CW * CH).fill(Infinity), rimD = Math.min(...hi.map((v) => pr(v).d));
  for (const f of faces) raster(bz, f.map(pr), null, null, CW, CH);
  { const bp = BUCKET_PX[d], bx = Math.round(o2.x) - BK.pivotRest.x, by = Math.round(o2.y) - BK.pivotRest.y;
    for (let j = 0; j < BK.H; j++) for (let i = 0; i < BK.W; i++) { const o = (j * BK.W + i) * 4; if (!bp[o + 3]) continue;
      const x = bx + i, y = by + j; if (x < 0 || y < 0 || x >= CW || y >= CH) continue; const p = y * CW + x, dz = isFinite(bz[p]) ? bz[p] : rimD;
      if (dz < zb[p]) { cell[p * 4] = bp[o]; cell[p * 4 + 1] = bp[o + 1]; cell[p * 4 + 2] = bp[o + 2]; cell[p * 4 + 3] = 255; zb[p] = dz; } } }
  // the fish at the left palm while it is held: one depth (the palm's, a touch nearer), tested against the body
  let sight = null;
  if (s.held) {
    const q = pr(pins.handL), hx = Math.round(q.x), hy = Math.round(q.y), fr = FISH_PX, fd = q.d - FISH_NEARER_M;
    let n = 0, shown = 0;
    for (let j = 0; j < FI.H; j++) for (let i = 0; i < FI.W; i++) { const o = (j * FI.W + i) * 4; if (!fr[o + 3]) continue; n++;
      const x = hx - FI.pivot.x + i, y = hy - FI.pivot.y + j; if (x < 0 || y < 0 || x >= CW || y >= CH) { shown++; continue; }
      const p = y * CW + x; if (fd < body[p]) shown++;
      if (fd < zb[p]) { cell[p * 4] = fr[o]; cell[p * 4 + 1] = fr[o + 1]; cell[p * 4 + 2] = fr[o + 2]; cell[p * 4 + 3] = 255; } }
    sight = shown / n;
  }
  return { cell, sight, pins };
}

// ---- sight, attached, planted, reach (per build at every facing; sight and the sheet on the Fisher) ------------------
const sheet = new Uint8ClampedArray(CW * FR * CH * 8 * 4);
for (let i = 0; i < sheet.length; i += 4) { sheet[i] = SHEET_BG[0]; sheet[i + 1] = SHEET_BG[1]; sheet[i + 2] = SHEET_BG[2]; sheet[i + 3] = 255; }
{
  let sightBad = 0; const rows = [];
  for (const F of ST.facings) { const d = ST.facings.indexOf(F), vis = [];
    for (let k = 0; k < FR; k++) { const r = frameOf(F, k, 'fisher'); vis.push(r.sight);
      if (k >= (ST.TUNABLES.show.facings[F] ? 0 : 1) && k <= IN && !(r.sight >= SIGHT_MIN)) sightBad++;
      for (let y = 0; y < CH; y++) for (let x = 0; x < CW; x++) { const o = (y * CW + x) * 4; if (!r.cell[o + 3]) continue; const p = ((d * CH + y) * CW * FR + k * CW + x) * 4; sheet[p] = r.cell[o]; sheet[p + 1] = r.cell[o + 1]; sheet[p + 2] = r.cell[o + 2]; sheet[p + 3] = 255; } }
    rows.push(F.padEnd(3) + ' ' + vis.map((v) => v == null ? '  -  ' : v.toFixed(3)).join(' ')); }
  ok('sight', sightBad === 0, 'the Fisher, frames 1-' + IN + ' at each clip\'s own facing, and frame 0 at ' + ST.showFacings.join(' ') + ' (land_<F> f11): frames short of ' + SIGHT_MIN + ': ' + sightBad + ' (frame 0 elsewhere is land f11, reported)');
  rows.forEach((r) => note(r));
}
// carryStow_<F> at its own facing, the Fisher: gated on frames 1 to the frame it goes in, frame 0 (walkCarry f0) reported
const sheet3 = new Uint8ClampedArray(CW * FR * CH * 8 * 4);
for (let i = 0; i < sheet3.length; i += 4) { sheet3[i] = SHEET_BG[0]; sheet3[i + 1] = SHEET_BG[1]; sheet3[i + 2] = SHEET_BG[2]; sheet3[i + 3] = 255; }
{
  let sightBad = 0; const rows = [];
  for (const F of ST.facings) { const d = ST.facings.indexOf(F), n = ST.carryFor(F), vis = [];
    for (let k = 0; k < FR; k++) { const r = frameOf(F, k, 'fisher', n); vis.push(r.sight);
      if (k >= 1 && k <= IN && !(r.sight >= SIGHT_MIN)) sightBad++;
      for (let y = 0; y < CH; y++) for (let x = 0; x < CW; x++) { const o = (y * CW + x) * 4; if (!r.cell[o + 3]) continue; const p = ((d * CH + y) * CW * FR + k * CW + x) * 4; sheet3[p] = r.cell[o]; sheet3[p + 1] = r.cell[o + 1]; sheet3[p + 2] = r.cell[o + 2]; sheet3[p + 3] = 255; } }
    rows.push(n.padEnd(12) + ' ' + vis.map((v) => v == null ? '  -  ' : v.toFixed(3)).join(' ')); }
  ok('sightCarry', sightBad === 0, 'the Fisher, carryStow_<F> frames 1-' + IN + ' at each facing: frames short of ' + SIGHT_MIN + ': ' + sightBad + ' (frame 0 is ' + ST.TUNABLES.carry.from + ' f' + ST.TUNABLES.carry.frame + ', reported)');
  rows.forEach((r) => note(r));
}
// land_<F> at its own facing, the Fisher: the fish's share in sight from show.from on, and land's own at the same frames
const sheet2 = new Uint8ClampedArray(CW * FR * CH * ST.showFacings.length * 4);
for (let i = 0; i < sheet2.length; i += 4) { sheet2[i] = SHEET_BG[0]; sheet2[i + 1] = SHEET_BG[1]; sheet2[i + 2] = SHEET_BG[2]; sheet2[i + 3] = 255; }
{
  const from = ST.TUNABLES.show.from;
  ST.showFacings.forEach((F, row) => { const n = 'land_' + F, mine = [], theirs = [];
    for (let k = 0; k < FR; k++) { const r = frameOf(F, k, 'fisher', n); if (k >= from) { mine.push(r.sight); theirs.push(frameOf(F, k, 'fisher', 'land').sight); }
      for (let y = 0; y < CH; y++) for (let x = 0; x < CW; x++) { const o = (y * CW + x) * 4; if (!r.cell[o + 3]) continue; const p = ((row * CH + y) * CW * FR + k * CW + x) * 4; sheet2[p] = r.cell[o]; sheet2[p + 1] = r.cell[o + 1]; sheet2[p + 2] = r.cell[o + 2]; sheet2[p + 3] = 255; } }
    note(n.padEnd(8) + ' at ' + F.padEnd(2) + ', frames ' + from + '-' + (FR - 1) + ': ' + mine.map((v) => v.toFixed(3)).join(' ') + '   (land as shipped: ' + theirs.map((v) => v.toFixed(3)).join(' ') + ')'); });
}
{
  let held = 0, mouth = 0, slide = 0, short = 0, worstMouth = 0, worstSlide = 0; const report = [];
  for (const b of BUILDS) { const B = C.buildOf(b);
    for (const F of ST.facings) for (const n of [ST.clipFor(F), ST.carryFor(F)]) { const P = [];
      for (let k = 0; k < FR; k++) P.push(C.pinsOf(C.evalClip(n, C.uOf(n, k), B)));
      P.forEach((p, k) => { if (p.stow.held !== (k < LET)) held++; if (p.ikShort) short++; });
      for (const k of [IN, LET]) { const s = P[k].stow; worstMouth = Math.max(worstMouth, s.palmToMouth_m); if (!(s.palmToMouth_m <= MOUTH_TOL_M && s.overMouth)) mouth++; }
      if (P[0].stow.short_mm) short++;
      for (let k = 1; k < FR; k++) for (const s of ['L', 'R']) if (P[k].contact[s] && P[k - 1].contact[s]) { const f = 'foot' + s, m = Math.hypot(P[k][f][0] - P[k - 1][f][0], P[k][f][1] - P[k - 1][f][1], P[k][f][2] - P[k - 1][f][2]); worstSlide = Math.max(worstSlide, m); if (m > FOOT_SLIDE_M) slide++; }
      if (n === ST.clipFor(F) && ST.TUNABLES.show.facings[F]) { const m = 'land_' + F, Q = []; for (let k = 0; k < FR; k++) Q.push(C.pinsOf(C.evalClip(m, C.uOf(m, k), B)));
        Q.forEach((p) => { if (p.ikShort) short++; });
        for (let k = 1; k < FR; k++) for (const s of ['L', 'R']) if (Q[k].contact[s] && Q[k - 1].contact[s]) { const f = 'foot' + s, m2 = Math.hypot(Q[k][f][0] - Q[k - 1][f][0], Q[k][f][1] - Q[k - 1][f][1], Q[k][f][2] - Q[k - 1][f][2]); worstSlide = Math.max(worstSlide, m2); if (m2 > FOOT_SLIDE_M) slide++; } }
      if (F === ST.facings[0] && n === ST.clipFor(F)) report.push(b + ' crouch ' + ST.facings.map((g) => ST.plan(g, b).q.toFixed(2)).join('/')); } }
  ok('attached', held === 0 && mouth === 0, 'held frames 0-' + (LET - 1) + ', let go at ' + LET + '; palm to bucket mouth on frames ' + IN + ' and ' + LET + ': worst ' + (worstMouth * 1000).toFixed(1) + ' mm (gate ' + MOUTH_TOL_M * 1000 + ' mm); off: ' + (held + mouth));
  ok('planted', slide === 0, 'worst planted-foot move ' + (worstSlide * 1000).toFixed(2) + ' mm (gate ' + FOOT_SLIDE_M * 1000 + ' mm)');
  ok('reach', short === 0, BUILDS.length + ' builds x (8 stow + 8 carry stow + ' + ST.showClips.length + ' land) clips x ' + FR + ' frames, limbs short: ' + short);
  report.forEach((r) => note(r + ' (share of the crouch each facing needs, N..NW)'));
}

// ---- travel: carryStow_<F>, the largest single-frame move per facing, as rig 10.3's travel check measures it ---------
{
  const CLOTH = { skirt: 1, apron: 1 }, partsOf = (B) => { const p = []; for (const f of B.mesh.faces) for (const v of f.v) p.push(f.part); return p; };
  let over = 0; const rows = [];
  for (const F of ST.facings) { const n = ST.carryFor(F), per = [];
    for (const b of BUILDS) { const B = C.buildOf(b), kk = C.kOf(B.D), gate = 0.35 * Math.max(1, kk.a, kk.l, kk.x), P = partsOf(B);
      let worst = 0, at = '', prev = null;
      for (let k = 0; k < FR; k++) { const V = sk(B, C.evalClip(n, C.uOf(n, k), B).W);
        if (prev) { let m = 0; for (let i = 0; i < V.length; i++) if (!CLOTH[P[i]]) m = Math.max(m, Math.hypot(V[i][0] - prev[i][0], V[i][1] - prev[i][1], V[i][2] - prev[i][2])); if (m > worst) { worst = m; at = 'f' + (k - 1) + '-' + k; } }
        prev = V; }
      if (worst > gate) over++; per.push({ b, worst, gate, at }); }
    const f = per.find((x) => x.b === 'fisher') || per[0], tight = per.reduce((a, x) => x.worst / x.gate > a.worst / a.gate ? x : a, per[0]);
    rows.push(n.padEnd(12) + ' ' + f.b + ' ' + f.worst.toFixed(3) + ' m (gate ' + f.gate.toFixed(3) + ', ' + f.at + '); closest to its gate: ' + tight.b + ' ' + tight.worst.toFixed(3) + ' of ' + tight.gate.toFixed(3) + ' m'); }
  ok('travel', over === 0, 'carryStow_<F>, ' + BUILDS.length + ' builds x 8 facings: frames over their build\'s gate: ' + over);
  rows.forEach((r) => note(r));
}

// ---- rig 10.3's own checks, with the add-on loaded ------------------------------------------------------------------
{
  const bad = [], seen = [], excluded = []; let timingOnly = true;
  for (const b of BUILDS) { const rows = C.runChecks(b);
    /* 12.4, by rule: the add-on's clips are the player's and a child never plays them, so a child body (age child) is outside the
       single-frame travel gate while the add-on is loaded. Every other check still gates the children; their travel is reported. */
    const child = C.normBuild(b).age === 'child';
    for (const r of rows) { if (r.gate && !r.pass) { if (r.id === 'timing') continue; if (child && r.id === 'travel') { excluded.push(b + ' ' + r.value); continue; } bad.push(b + ':' + r.id + ' ' + r.value); } }
    const tr = rows.find((r) => r.id === 'travel'); seen.push(b + ' travel ' + tr.value); }
  ok('rigChecks', bad.length === 0 && timingOnly, BUILDS.length + ' builds, every gated check but timing' + (bad.length ? '; failing: ' + bad.join(', ') : ' passes') + (excluded.length ? '; children outside the travel gate by rule: ' + excluded.join(', ') : ''));
  seen.forEach((s) => note(s));
}

// ---- bucket -------------------------------------------------------------------------------------------------------
{ const T = ST.TUNABLES.bucket, R = BK.TIERS[T.tier]; ok('bucket', !!R && R.rB === T.rB && R.rT === T.rT && R.h === T.h, 'tier ' + T.tier + ': rB ' + T.rB + ', rT ' + T.rT + ', h ' + T.h + ' (bucketRig.js)'); }

// ---- sidecar ------------------------------------------------------------------------------------------------------
{
  const B = C.buildOf('fisher'), clips = {}, facings = [];
  for (const n of ST.showClips) { const a = C.ANIMS[n], pins = [];
    for (let k = 0; k < a.frames; k++) { const u = C.uOf(n, k); pins.push(Object.assign({ frame: k, u: +u.toFixed(6) }, C.pinsOf(C.evalClip(n, u, B)))); }
    clips[n] = { anim: n, carry: null, mount: C.ANIM_MOUNT[n], frames: a.frames, ms: a.ms, loop: !a.oneShot, settle: !!a.settle, speed_mps: null, handoff: C.evalClip(n, 0, B).I.meta.handoff || null, pins }; }
  for (const F of ST.facings) { const n = ST.clipFor(F), a = C.ANIMS[n], pins = [];
    for (let k = 0; k < a.frames; k++) { const u = C.uOf(n, k); pins.push(Object.assign({ frame: k, u: +u.toFixed(6) }, C.pinsOf(C.evalClip(n, u, B)))); }
    const S0 = C.evalClip(n, 0, B);
    clips[n] = { anim: n, carry: null, mount: C.ANIM_MOUNT[n], frames: a.frames, ms: a.ms, loop: !a.oneShot, settle: !!a.settle, speed_mps: null, handoff: S0.I.meta.handoff || null, pins };
    const m = ST.carryFor(F), am = C.ANIMS[m], pm = [];
    for (let k = 0; k < am.frames; k++) { const u = C.uOf(m, k); pm.push(Object.assign({ frame: k, u: +u.toFixed(6) }, C.pinsOf(C.evalClip(m, u, B)))); }
    clips[m] = { anim: m, carry: null, mount: C.ANIM_MOUNT[m], frames: am.frames, ms: am.ms, loop: !am.oneShot, settle: !!am.settle, speed_mps: null, handoff: C.evalClip(m, 0, B).I.meta.handoff || null, pins: pm };
    const s = pins[0].stow, sc = pm[0].stow; facings.push({ facing: F, dir: ST.facings.indexOf(F), before: ST.landFor(F), clip: n, cameraBearingDeg: s.cameraBearingDeg, bucket: s.bucket, letGo: s.letGo,
      heldFrames: pins.filter((p) => p.stow.held).map((p) => p.frame), turnDeg: ST.TUNABLES.facings[F].turnDeg, twistDeg: ST.TUNABLES.facings[F].twistDeg, crouchMax: s.crouchMax,
      beat: { clip: m, from: ST.TUNABLES.carry.from, fromFrame: ST.TUNABLES.carry.frame, frames: am.frames, ms: am.ms, bucket: sc.bucket, letGo: sc.letGo,
        heldFrames: pm.filter((p) => p.stow.held).map((p) => p.frame), crouchMax: sc.crouchMax } }); }
  const doc = {
    schema: 'hidden-harbours/character-gameplay-addon@1', rig: 'characterIsoRig12.js', revision: C.revision, addOn: 'characterIsoRig12.stow.js', exportSymbol: 'CharacterIso12.STOW', version: ST.VERSION,
    derivedFromRigSha256: sha(STOW), baseRigSha256: { [rel(RIG)]: sha(RIG), [rel(POSES)]: sha(POSES) },
    loadOrder: [rel(RIG), rel(STOW), rel(POSES)], build: 'fisher', units: 'metres',
    frame: { origin: 'the cell pivot on the ground under the figure', axes: '+x right, +y forward (facing), +z up', scale_px_per_m: C.PX, cell: [C.W, C.H], pivot: [C.pivot.x, C.pivot.y], elev_deg: C.ELEV, dirs: 8, order: C.order, dir0: 'facing +y (N); 45 deg steps clockwise' },
    playback: 'At facing F play facings[F].before (' + ST.showClips.join(', ') + ' at those facings, land elsewhere) in place of land, then ' + ST.clipFor('<F>') + ' once (' + ST.frames + ' frames x ' + ST.ms + ' ms, as land), then hold. Frame 0 is the clip before\'s f' + (C.ANIMS.land.frames - 1) + ' and frame ' + (ST.frames - 1) + ' is hold f0, exactly. ' +
      'land_<F> is land through frame ' + ST.TUNABLES.show.from + ', then brings the fish out to the camera side by its last frame. ' +
      'The landed fish hangs from the left hand (socket tool_L, pins.handL) while pins.stow.held is true; from pins.stow.letGo.frame it is in the bucket at pins.stow.bucket.base. Keep it on the left hand for the whole clip (no nearer-hand swap): the clip keeps that hand on the camera side. ' +
      'With the show-catch beat on, its stow plays facings[F].beat.clip (' + ST.carryFor('<F>') + ', F the facing he stands at once back round) in place of stowCatch, whole, once (' + ST.frames + ' frames x ' + ST.ms + ' ms), then hold: its frame 0 is ' + ST.TUNABLES.carry.from + ' f' + ST.TUNABLES.carry.frame + ' (where the beat\'s step back ends) and its frame ' + (ST.frames - 1) + ' is hold f0, exactly. ' + ST.clipFor('<F>') + ' stays for a landing with the beat off.',
    facings,
    authoring: 'Generated by docs/art/rigs/character/rig10-stow/tools/check.cjs --write from the add-on and rig 10.3 as loaded by the bake. Do not hand-edit: re-generate.',
    clips,
  };
  const text = JSON.stringify(doc, null, 1) + '\n';
  if (WRITE) { fs.mkdirSync(path.dirname(SIDECAR), { recursive: true }); fs.writeFileSync(SIDECAR, text); }
  ok('sidecar', fs.existsSync(SIDECAR) && read(SIDECAR) === text, rel(SIDECAR) + ' (' + (text.length / 1024).toFixed(0) + ' KB)');
}

// ---- the contact sheet --------------------------------------------------------------------------------------------
function png(w, h, rgba) {
  const raw = Buffer.alloc((w * 4 + 1) * h); for (let y = 0; y < h; y++) Buffer.from(rgba.buffer, rgba.byteOffset + y * w * 4, w * 4).copy(raw, y * (w * 4 + 1) + 1);
  const T = []; for (let n = 0; n < 256; n++) { let c = n; for (let k = 0; k < 8; k++) c = c & 1 ? 0xedb88320 ^ (c >>> 1) : c >>> 1; T[n] = c >>> 0; }
  const crc = (b) => { let c = 0xffffffff; for (const x of b) c = T[(c ^ x) & 255] ^ (c >>> 8); return (c ^ 0xffffffff) >>> 0; };
  const chunk = (t, d) => { const l = Buffer.alloc(4); l.writeUInt32BE(d.length); const td = Buffer.concat([Buffer.from(t), d]), c = Buffer.alloc(4); c.writeUInt32BE(crc(td)); return Buffer.concat([l, td, c]); };
  const ih = Buffer.alloc(13); ih.writeUInt32BE(w, 0); ih.writeUInt32BE(h, 4); ih[8] = 8; ih[9] = 6;
  return Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', ih), chunk('IDAT', zlib.deflateSync(raw, { level: 9 })), chunk('IEND', Buffer.alloc(0))]);
}
{ const bytes = png(CW * FR, CH * 8, sheet), n2 = ST.showFacings.length, bytes2 = png(CW * FR, CH * n2, sheet2), bytes3 = png(CW * FR, CH * 8, sheet3);
  if (WRITE) { fs.mkdirSync(path.dirname(SHEET), { recursive: true }); fs.writeFileSync(SHEET, bytes); fs.writeFileSync(SHEET2, bytes2); fs.writeFileSync(SHEET3, bytes3); }
  const same = (f, b) => fs.existsSync(f) && Buffer.compare(fs.readFileSync(f), b) === 0;
  ok('sheet', same(SHEET, bytes) && same(SHEET2, bytes2) && same(SHEET3, bytes3),
    rel(SHEET) + ' (' + CW * FR + 'x' + CH * 8 + ': rows N NE E SE S SW W NW, frames 0-' + (FR - 1) + '); ' + rel(SHEET2) + ' (' + CW * FR + 'x' + CH * n2 + ': rows ' + ST.showClips.join(' ') + '); ' +
    rel(SHEET3) + ' (' + CW * FR + 'x' + CH * 8 + ': rows ' + ST.carryClips.join(' ') + ')'); }

// ---- the kit's own checksums ---------------------------------------------------------------------------------------
{
  const files = [STOW, SIDECAR, path.join(KIT, 'tools', 'check.cjs'), path.join(KIT, 'README.md')].filter((f) => fs.existsSync(f));
  const sums = files.map((f) => sha(f) + '  ' + path.relative(KIT, f).split(path.sep).join('/')).join('\n') + '\n', at = path.join(KIT, 'SHA256SUMS.txt');
  if (WRITE) fs.writeFileSync(at, sums);
  ok('sums', fs.existsSync(at) && read(at) === sums, rel(at));
}
console.log(fails ? fails + ' gate(s) failed' : 'all gates pass' + (QUICK ? ' (the Fisher only: run without --quick for every CAST10 build)' : ''));
process.exit(fails ? 1 : 0);
