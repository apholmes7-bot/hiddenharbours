#!/usr/bin/env node
/* The closing-up add-on's checker. Loads rig 12 the way the bake does (plain scripts, in order: characterIsoRig12.js, then
   Art/characterIsoRig12.closing.js, then characterIsoRig12.poses.js), runs the add-on's gates and rig 12's own checks with the add-on
   loaded, compares the gameplay sidecars and the proof sheets with what the rig makes now, and (with --write) writes them.

     node docs/art/rigs/character/rig12-closing-clips/tools/check.cjs           every gate, the ten core bodies
     node docs/art/rigs/character/rig12-closing-clips/tools/check.cjs --quick   the same gates on the storekeeper (packer) alone, no sheets
     node docs/art/rigs/character/rig12-closing-clips/tools/check.cjs --write   also rewrite the sidecars, the sheets and SHA256SUMS.txt

   Gates:
     order      loaded after the pose library, the add-on refuses (throws) instead of half-installing.
     tables     every clip is in clipNames() with its CLIPS frames, ms and one-shot flag (rig 12's own carry clip's), mount 'load'; rig
                12's own table entries are exactly its frozen ANIMS_SHIPPED string; the only additions are these clips.
     untouched  every one of rig 12's own clips exports byte for byte the same with and without the add-on (clip() JSON), and idle f0
                renders the same pixels at every dir.
     bodies     every clip poses on every core body; a clip is left off a body only by TUNABLES.notFor (by age).
     slot       while held, the grips are TUNABLES.slot.span apart (within one pixel), level (the same z) and square (the same y); at the
                stand (displayIdle f0) the middle is at x 0, TUNABLES.slot.ahead ahead, the body's hip height; while not held, the grips
                are the rest grips on the ground (TUNABLES.slot.groundZ up, groundAhead ahead, span apart).
     reach      every palm on the piece meets its grip within one pixel (PX_M) on every frame (work.miss_m), and no limb is shorter of
                its target than it is in idle f0 by more than IK_SLACK_M.
     loops      a loop's frame at u = 1 is its frame 0 (skinned vertices within rig 12's gate, the face the same, the grips the same).
     ends       a one-shot's frame 0 is its ends[0] clip's frame 0 and its last frame its ends[1] clip's frame 0 (skinned vertices
                within the gate, the face the same, the grips the same): no pop either side.
     planted    a foot on the ground on two frames in a row has not moved between them (FOOT_SLIDE_M), the first step's travel
                (work.travel_m) taken off; the carry walk's feet are rig 12's twoHandWalk's frame for frame (its skate is gated by rig 12's
                own 'contacts' check, in rigChecks).
     travel     the largest single-frame skinned move (cloth apart) is within rig 12's travel gate for the body.
     cell       the figure stays inside the 80 x 104 cell at every dir on every frame.
     materials  the body's material slots plus the stand-in's one stay within the 32 tone slots.
     rigChecks  rig 12's characterIsoRig12.checks.js, run with the add-on loaded: every gated check passes but 'timing', which compares
                ANIMS with the frozen string and so must see the extra names ('tables' checks rig 12's own entries).
     sidecar    gameplay/*.json are what the rig prints now.
     sheet      previews/*.png and *.gif are what the rig draws now (not with --quick).
     sums       SHA256SUMS.txt is the kit's files as they are.

   The proof sheets draw a STAND-IN for the held piece (STANDIN below: a plain box the slot's width, flat tones, no keyline) so the hold
   can be judged with something in the hands. It is not a prop and is not part of the add-on; the game draws its own pieces. */
'use strict';
const vm = require('vm'), fs = require('fs'), path = require('path'), zlib = require('zlib'), crypto = require('crypto');
const KIT = path.resolve(__dirname, '..'), CHAR = path.resolve(KIT, '..'), REPO = path.resolve(CHAR, '../../../..');
const R12 = path.join(CHAR, 'rig12', 'Art');
const RIG = path.join(R12, 'characterIsoRig12.js'), POSES = path.join(R12, 'characterIsoRig12.poses.js'), CHECKS = path.join(R12, 'characterIsoRig12.checks.js');
const ADD = path.join(KIT, 'Art', 'characterIsoRig12.closing.js');
const KITJS = require(path.join(CHAR, 'rig12', 'tools', 'kit.js'));
const GAME = path.join(KIT, 'gameplay'), PREV = path.join(KIT, 'previews');
const WRITE = process.argv.includes('--write'), QUICK = process.argv.includes('--quick');
// the checker's own tolerances and the sheets' layout (the clips' numbers live in the add-on's TUNABLES)
const FOOT_SLIDE_M = 0.002, IK_SLACK_M = 0.002, SLOTS = 32, GROUND_M = 0.0005, SHEET_BG = [128, 128, 128];
const SHEET_BUILDS = ['packer', 'fisher'], STRIP_BUILD = 'packer', STRIP_DIR = 3, BIG = 3, GIF_SCALE = 3;
/* the stand-in for the held piece in the sheets: the slot's width between the grips, STANDIN.depth deep, from STANDIN.below under the
   grips to STANDIN.above over them; one wood ramp, flat tones, as the rig's own materials take them */
/* the heights under the grips (m) at which the body's front is measured while it carries, for the deepest piece that clears it */
const CLEAR_BELOW = [0.00, 0.05, 0.10, 0.15, 0.20], ARMS = /^(upper|fore|hand)_/;   // the arms hold the piece and are left out of the measure
const STANDIN = { depth: 0.18, below: 0.15, above: 0.03, mat: 'standin_wood', ramp: ['#4a3423', '#634630', '#7d5a3d', '#98714d', '#b18a62'] };

const read = (f) => fs.readFileSync(f, 'utf8');
const sha = (f) => crypto.createHash('sha256').update(fs.readFileSync(f)).digest('hex');
const rel = (f) => path.relative(REPO, f).split(path.sep).join('/');
function load(files) { const ctx = vm.createContext({ console }); for (const f of files) vm.runInContext(read(f), ctx, { filename: f }); return ctx; }
let fails = 0; const ok = (name, cond, msg) => { console.log((cond ? 'PASS ' : 'FAIL ') + name.padEnd(10) + (msg ? ' ' + msg : '')); if (!cond) fails++; };
const note = (msg) => console.log('     ' + msg);

const A = load([RIG, ADD, POSES, CHECKS]), C = A.CharacterIso12, T = C.CLOSING;
const BARE = load([RIG, POSES]), C0 = BARE.CharacterIso12;
const CORE = ['fisher', 'skipper', 'hand', 'deckboss', 'cutter', 'packer', 'nan', 'ginny', 'boy', 'girl'];
const BUILDS = QUICK ? ['packer'] : CORE;
const GATE = C.TOL ? C.TOL.gate_m : 1e-6, sk = C.checkHelpers.skin, maxDelta = C.checkHelpers.maxDelta, PX_M = 1 / C.PX;
const CLIPS = T.clips, SL = T.TUNABLES.slot, r4 = (v) => v.map((x) => +x.toFixed(4)), round = (o) => JSON.parse(JSON.stringify(o, (k, v) => typeof v === 'number' ? +v.toFixed(5) : v));
const fkp = (W, p) => { const R = W.R; return [W.p[0] + R[0] * p[0] + R[1] * p[1] + R[2] * p[2], W.p[1] + R[3] * p[0] + R[4] * p[1] + R[5] * p[2], W.p[2] + R[6] * p[0] + R[7] * p[1] + R[8] * p[2]]; };
const dist = (a, b) => Math.hypot(a[0] - b[0], a[1] - b[1], a[2] - b[2]);

// ---- order --------------------------------------------------------------------------------------------------------
{ let threw = false; try { load([RIG, POSES, ADD]); } catch (e) { threw = /BEFORE/.test(String(e && e.message)); }
  ok('order', threw, 'rig, closing, poses; closing after poses throws'); }

// ---- tables -------------------------------------------------------------------------------------------------------
{
  const names = C.clipNames(), bad = [];
  for (const n of CLIPS) { const a = C.ANIMS[n], c = T.CLIPS[n], f = C0.ANIMS[c.from]; if (names.indexOf(n) < 0 || !a || a.frames !== c.frames || a.ms !== c.ms || !!a.oneShot !== !!c.oneShot || a.settle || C.ANIM_MOUNT[n] !== 'load' ||
    a.frames !== f.frames || a.ms !== f.ms || !!a.oneShot !== !!f.oneShot) bad.push(n); }
  const shipped = C.ANIMS_SHIPPED.split(' '), mine = new Set(CLIPS); let drift = 0;
  for (let i = 0; i < shipped.length; i += 2) { const n = shipped[i], m = /^(\d+)\/(\d+)(!?)(s?)$/.exec(shipped[i + 1]), a = C.ANIMS[n];
    if (!m || !a || a.frames !== +m[1] || a.ms !== +m[2] || !!a.oneShot !== !!m[3] || !!a.settle !== !!m[4]) drift++; }
  const extra = Object.keys(C.ANIMS).filter((n) => shipped.indexOf(n) < 0 || shipped.indexOf(n) % 2), onlyMine = extra.every((n) => mine.has(n)) && extra.length === mine.size;
  ok('tables', bad.length === 0 && drift === 0 && onlyMine, CLIPS.length + ' clips, mount load, timing of rig 12\'s carry clip each is made from; rig 12 entries off the shipped string: ' + drift + '; additions: ' + extra.length + (bad.length ? '; bad: ' + bad.join(' ') : ''));
}

// ---- untouched ----------------------------------------------------------------------------------------------------
{
  let diff = 0, n = 0; const where = [];
  for (const b of BUILDS) for (const name of C0.clipNames()) { n++; if (JSON.stringify(C.clip(name, b)) !== JSON.stringify(C0.clip(name, b))) { diff++; where.push(b + ':' + name); } }
  let px = 0; for (let d = 0; d < 8; d++) { const a = C.render({ build: 'packer', clip: 'idle', frame: 0, dir: d }).rgba, b = C0.render({ build: 'packer', clip: 'idle', frame: 0, dir: d }).rgba;
    for (let i = 0; i < a.length; i++) if (a[i] !== b[i]) { px++; break; } }
  ok('untouched', diff === 0 && px === 0, n + ' clip exports compared (' + BUILDS.length + ' builds), ' + diff + ' differ; idle f0 renders differing: ' + px + (where.length ? ' (' + where.slice(0, 4).join(', ') + ')' : ''));
}

// ---- the stand-in's faces (sheets only) ------------------------------------------------------------------------------
const MAT_STANDIN = { [STANDIN.mat]: { ramp: STANDIN.ramp, gain: 2.4, bias: 1.8, lo: 1, hi: 4, off: 0 } };
function standinFaces(w) { const g = [w.gripL, w.gripR], x0 = g[0][0], x1 = g[1][0], y = (g[0][1] + g[1][1]) / 2, z = (g[0][2] + g[1][2]) / 2;
  const y0 = y - STANDIN.depth / 2, y1 = y + STANDIN.depth / 2, z0 = z - STANDIN.below, z1 = z + STANDIN.above, P = (a, b, c) => [a, b, c];
  const F = [[P(x0, y0, z0), P(x1, y0, z0), P(x1, y0, z1), P(x0, y0, z1)], [P(x0, y1, z0), P(x0, y1, z1), P(x1, y1, z1), P(x1, y1, z0)],
    [P(x0, y0, z0), P(x0, y0, z1), P(x0, y1, z1), P(x0, y1, z0)], [P(x1, y0, z0), P(x1, y1, z0), P(x1, y1, z1), P(x1, y0, z1)],
    [P(x0, y0, z0), P(x0, y1, z0), P(x1, y1, z0), P(x1, y0, z0)], [P(x0, y0, z1), P(x1, y0, z1), P(x1, y1, z1), P(x0, y1, z1)]];
  /* wind each face counter-clockwise seen from outside (against the box's centre) */
  const c = [(x0 + x1) / 2, y, (z0 + z1) / 2];
  return F.map((v) => { let n = [0, 0, 0]; for (let i = 0; i < v.length; i++) { const a = v[i], b = v[(i + 1) % v.length]; n[0] += (a[1] - b[1]) * (a[2] + b[2]); n[1] += (a[2] - b[2]) * (a[0] + b[0]); n[2] += (a[0] - b[0]) * (a[1] + b[1]); }
    const m = v.reduce((s, p) => [s[0] + p[0] / 4, s[1] + p[1] / 4, s[2] + p[2] / 4], [0, 0, 0]); if (n[0] * (m[0] - c[0]) + n[1] * (m[1] - c[1]) + n[2] * (m[2] - c[2]) < 0) v.reverse();
    return { v, mat: STANDIN.mat, b: 0, db: 0, part: 'prop', group: null }; }); }
function paintWith(S, B, P, dir, standin) { const cam = C.camOf({ dir }), faces = C.posed(S, B), nFig = faces.length, mats = Object.assign({}, B.mats, MAT_STANDIN);
  if (standin) for (const f of standinFaces(P.work)) faces.push(f);
  const hq = C.proj(fkp(S.W[B.sk.ix.head], B.D.headMid), cam), snap = [Math.round(hq.sx - 0.5) + 0.5 - hq.sx, Math.round(hq.sy - 0.5) + 0.5 - hq.sy];
  const R = C.paint(faces, cam, mats, { snap }); R.nFig = nFig; return R; }

// ---- per build: every frame of every clip, once ---------------------------------------------------------------------
const CLOTH = { skirt: 1, apron: 1 }, partsOf = (B) => { const p = []; for (const f of B.mesh.faces) for (const v of f.v) p.push(f.part); return p; };
function groundPts(S, B, s) { const W = S.W[B.sk.ix['foot_' + s]], fk = B.D.footK || 1, h = B.D.ankle;
  return [[0, -0.083 * fk, -h], [0, 0.178 * fk, -h]].map((o) => fkp(W, o)); }
const G = { bodies: [], slot: { worst: 0, at: '', stand: 0, rest: 0 }, loops: { worst: 0, at: '', faces: 0, grips: 0 }, ends: { worst: 0, at: '', faces: 0, grips: 0 },
  planted: { worst: 0, at: '', over: 0, gait: 0, gaitPlant: 0 }, reach: { worst: 0, at: '', over: 0, ik: 0, ikAt: '', ikOver: 0, frames: 0 }, travel: { over: 0, rows: [] }, cell: { spare: 99, at: '', out: 0 }, materials: { over: 0, rows: [] }, clear: {} };
const sidecars = {}, slots = {};
for (const b of BUILDS) {
  const B = C.buildOf(b), kk = C.kOf(B.D), travelGate = 0.35 * Math.max(1, kk.a, kk.l, kk.x), parts = partsOf(B), age = B.b.age;
  const bodySlots = KITJS.materialsOf(C, b, SLOTS).slots, baseErr = C.evalClip('idle', 0, B).err || {};
  const side = { build: b, age, bodySlots, clips: {} };
  let worstMove = 0, moveAt = '', fitsAny = false;
  for (const n of CLIPS) {
    const c = T.CLIPS[n], a = C.ANIMS[n];
    if (!T.fits(n, b)) { const why = T.TUNABLES.notFor[c.notFor]; G.bodies.push({ b, n, ok: why.ages.indexOf(age) >= 0, why: c.notFor }); continue; }
    fitsAny = true;
    const fr = [];
    for (let k = 0; k < a.frames; k++) { const u = C.uOf(n, k), S = C.evalClip(n, u, B), P = C.pinsOf(S); fr.push({ S, P, V: sk(B, S.W) }); }
    const speed = fr[0].S.I.meta.speed || 0, gaitOf = c.from === 'twoHandWalk';
    /* the carry walk is rig 12's own gait: its feet must be twoHandWalk's, frame for frame (rig 12's 'contacts' check gates that gait's skate
       against the ground moving at the clip speed, and runs on these clips too in rigChecks below) */
    if (gaitOf) for (let k = 0; k < fr.length; k++) { const Q = C.pinsOf(C.evalClip(c.from, C.uOf(c.from, k), B)), P = fr[k].P;
      const d = Math.max(dist(P.footL, Q.footL), dist(P.footR, Q.footR)); if (d > G.planted.gait) G.planted.gait = d; if (JSON.stringify(fr[k].S.I.plant) !== JSON.stringify(Q.contact)) G.planted.gaitPlant++; }
    for (let k = 0; k < fr.length; k++) { const { S, P, V } = fr[k], w = P.work;
      // reach
      for (const [s, m] of Object.entries(w.miss_m)) { G.reach.frames++; if (m > G.reach.worst) { G.reach.worst = m; G.reach.at = b + ' ' + n + ' f' + k + ' ' + s; } if (m > PX_M) G.reach.over++; }
      for (const [k2, v] of Object.entries(S.err || {})) { const ex = v - (baseErr[k2] || 0); if (ex > G.reach.ik) { G.reach.ik = ex; G.reach.ikAt = b + ' ' + n + ' f' + k + ' ' + k2; } if (ex > IK_SLACK_M) G.reach.ikOver++; }
      // slot
      const off = w.holding ? Math.max(Math.abs(w.span_m - SL.span), Math.abs(w.gripL[2] - w.gripR[2]), Math.abs(w.gripL[1] - w.gripR[1])) : 0;
      if (off > G.slot.worst) { G.slot.worst = off; G.slot.at = b + ' ' + n + ' f' + k; }
      if (!w.holding && (dist(w.gripL, [-SL.span / 2, SL.groundAhead, SL.groundZ]) > 1e-6 || dist(w.gripR, [SL.span / 2, SL.groundAhead, SL.groundZ]) > 1e-6)) G.slot.rest++;
      // planted
      if (k && !gaitOf) { const q = fr[k - 1], tr = w.travel_m || 0, tq = q.P.work.travel_m || 0;
        for (const s of ['L', 'R']) if (S.I.plant[s] && q.S.I.plant[s]) { const g = groundPts(S, B, s), h = groundPts(q.S, B, s);
          g.forEach((p, j) => { const o = h[j]; if (p[2] < GROUND_M && o[2] < GROUND_M) { const d = Math.hypot(p[0] - o[0], (p[1] + tr) - (o[1] + tq)); if (d > G.planted.worst) { G.planted.worst = d; G.planted.at = b + ' ' + n + ' f' + (k - 1) + '-' + k + ' ' + s; } if (d > FOOT_SLIDE_M) G.planted.over++; } }); }
      }
      if (k) { const q = fr[k - 1]; let m = 0; for (let i = 0; i < V.length; i++) if (!CLOTH[parts[i]]) m = Math.max(m, dist(V[i], q.V[i]));
        if (m > worstMove) { worstMove = m; moveAt = n + ' f' + (k - 1) + '-' + k; } } }
    // the body's front within the piece's height band while it is carried, against the piece's near face (how deep a piece may be)
    if (c.from === 'twoHandWalk' || c.from === 'twoHandIdle') for (const f of fr) { const w = f.P.work; G.clear[b] = G.clear[b] || {};
      for (const below of CLEAR_BELOW) { const z0 = w.mid[2] - below, z1 = w.mid[2] + STANDIN.above; let front = -1;
        for (let i = 0; i < f.V.length; i++) { const v = f.V[i]; if (!ARMS.test(parts[i]) && v[2] >= z0 && v[2] <= z1 && Math.abs(v[0] - w.mid[0]) <= SL.span / 2 && v[1] > front) front = v[1]; }
        const gap = w.mid[1] - front, o = G.clear[b][below]; if (!o || gap < o) G.clear[b][below] = gap; } }
    // loops
    const grips = (P) => JSON.stringify([r4(P.work.gripL), r4(P.work.gripR), P.work.holding]);
    if (!c.oneShot) { const S1 = C.evalClip(n, 1, B), P1 = C.pinsOf(S1), d = maxDelta(sk(B, S1.W), fr[0].V);
      if (d > G.loops.worst) { G.loops.worst = d; G.loops.at = b + ' ' + n; } if (JSON.stringify(S1.I.face) !== JSON.stringify(fr[0].S.I.face)) G.loops.faces++;
      if (grips(P1) !== grips(fr[0].P)) G.loops.grips++; }
    // ends
    if (c.oneShot) { const ref = (e) => { const m = /^(\w+) f0/.exec(e), S = C.evalClip(m[1], 0, B); return { V: sk(B, S.W), face: S.I.face, P: C.pinsOf(S), clip: m[1] }; };
      const e0 = ref(c.ends[0]), e1 = ref(c.ends[1]), last = fr[fr.length - 1], d0 = maxDelta(fr[0].V, e0.V), d1 = maxDelta(last.V, e1.V);
      if (d0 > G.ends.worst) { G.ends.worst = d0; G.ends.at = b + ' ' + n + ' f0 vs ' + c.ends[0]; } if (d1 > G.ends.worst) { G.ends.worst = d1; G.ends.at = b + ' ' + n + ' f' + (fr.length - 1) + ' vs ' + c.ends[1]; }
      if (JSON.stringify(fr[0].S.I.face) !== JSON.stringify(e0.face) || JSON.stringify(last.S.I.face) !== JSON.stringify(e1.face)) G.ends.faces++;
      /* the grips across the seam: the same grips and the same hold where the other end is one of these clips; on idle, the piece rests */
      [[fr[0], e0], [last, e1]].forEach(([f, e]) => { const same = T.CLIPS[e.clip] ? grips(f.P) === grips(e.P) : !f.P.work.holding; if (!same) G.ends.grips++; }); }
    // cell
    if (!QUICK || b === 'packer') for (let k = 0; k < fr.length; k++) for (let d = 0; d < 8; d++) { const R = paintWith(fr[k].S, B, fr[k].P, d, false); let x0 = R.W, x1 = -1, y0 = R.H, y1 = -1;
      for (let y = 0; y < R.H; y++) for (let x = 0; x < R.W; x++) { const f = R.face[y * R.W + x]; if (f < 0 || f >= R.nFig) continue; if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
      const spare = Math.min(x0, R.W - 1 - x1, y0, R.H - 1 - y1); if (spare < G.cell.spare) { G.cell.spare = spare; G.cell.at = b + ' ' + n + ' f' + k + ' ' + C.order[d]; } if (spare < 0) G.cell.out++; }
    // the sidecar's clip
    const pins = fr.map((f, k) => { const w = Object.assign({}, f.P.work);
      return round(Object.assign({ frame: k, u: +C.uOf(n, k).toFixed(6) }, w, { handL: r4(f.P.handL), handR: r4(f.P.handR), plant: { L: !!f.S.I.plant.L, R: !!f.S.I.plant.R } })); });
    const contactFrames = { L: [], R: [] }; pins.forEach((f) => { for (const s of ['L', 'R']) if (f.contact && f.contact[s]) contactFrames[s].push(f.frame); });
    side.clips[n] = { anim: n, from: c.from, base: c.base, mount: 'load', loop: !c.oneShot, frames: a.frames, ms: a.ms, seconds: +(a.frames * a.ms / 1000).toFixed(3), speed_mps: speed ? +speed.toFixed(4) : null,
      ends: c.ends || null, handoff: fr[0].S.I.meta.handoff || null, contactFrames, holdingFrames: pins.filter((f) => f.holding).map((f) => f.frame), frames: pins };
  }
  if (fitsAny) {
    const sl = T.slotOf(b), hip = B.D.hipZ;
    if (Math.abs(sl.mid[0]) > 1e-4 || Math.abs(sl.mid[1] - SL.ahead) > 1e-4 || Math.abs(sl.mid[2] - hip) > 1e-4) G.slot.stand++;
    slots[b] = round(Object.assign({ hipZ_m: hip }, sl, { maxDepth_m: CLEAR_BELOW.map((below) => ({ below_m: below, depth_m: Math.max(0, 2 * G.clear[b][below]) })) }));
    if (worstMove > travelGate) G.travel.over++; G.travel.rows.push(b.padEnd(9) + worstMove.toFixed(3) + ' m (gate ' + travelGate.toFixed(3) + ', ' + moveAt + ')');
    if (bodySlots + 1 > SLOTS) G.materials.over++; G.materials.rows.push(b + ' ' + bodySlots + ' + 1');
    sidecars[b] = side;
  }
}
{ const ex = G.bodies.filter((x) => !x.ok), left = G.bodies.filter((x) => x.ok), per = {}; for (const x of left) (per[x.b] = per[x.b] || []).push(x.n);
  ok('bodies', ex.length === 0, BUILDS.length + ' bodies x ' + CLIPS.length + ' clips; left off by age: ' + (Object.keys(per).join(', ') || 'none'));
  for (const k of Object.keys(T.TUNABLES.notFor)) note('notFor ' + k + ': ' + T.TUNABLES.notFor[k].why); }
ok('slot', G.slot.worst <= PX_M && !G.slot.stand && !G.slot.rest, 'held: worst off span / level / square ' + (G.slot.worst * 1000).toFixed(2) + ' mm' + (G.slot.at ? ' (' + G.slot.at + ')' : '') + ', gate one pixel; stands off the slot: ' + G.slot.stand + '; rest grips off: ' + G.slot.rest);
ok('reach', !G.reach.over && !G.reach.ikOver, G.reach.frames + ' palm-frames on the piece; worst palm off its grip ' + (G.reach.worst * 1000).toFixed(2) + ' mm' + (G.reach.at ? ' (' + G.reach.at + ')' : '') + ', gate one pixel ' + (PX_M * 1000).toFixed(1) +
  ' mm; worst limb short beyond idle ' + (G.reach.ik * 1000).toFixed(1) + ' mm' + (G.reach.ikAt ? ' (' + G.reach.ikAt + ')' : '') + ', gate ' + IK_SLACK_M * 1000 + ' mm');
ok('loops', G.loops.worst < GATE && !G.loops.faces && !G.loops.grips, 'worst wrap ' + G.loops.worst.toFixed(7) + ' m' + (G.loops.at ? ' (' + G.loops.at + ')' : '') + ', gate ' + GATE + '; faces off: ' + G.loops.faces + '; grips off: ' + G.loops.grips);
ok('ends', G.ends.worst < GATE && !G.ends.faces && !G.ends.grips, 'worst skinned vertex ' + G.ends.worst.toFixed(7) + ' m' + (G.ends.at ? ' (' + G.ends.at + ')' : '') + ', gate ' + GATE + '; faces off: ' + G.ends.faces + '; grips off at a seam: ' + G.ends.grips);
ok('planted', !G.planted.over && G.planted.gait < GATE && !G.planted.gaitPlant, 'worst planted-foot move ' + (G.planted.worst * 1000).toFixed(2) + ' mm' + (G.planted.at ? ' (' + G.planted.at + ')' : '') + ', gate ' + FOOT_SLIDE_M * 1000 +
  ' mm (the stand, the pick-up, the set-down, the first step with its travel_m); the carry walk\'s feet against rig 12\'s twoHandWalk: worst ' + G.planted.gait.toFixed(7) + ' m, plant flags off: ' + G.planted.gaitPlant);
ok('travel', !G.travel.over, 'largest single-frame move per body, against rig 12\'s travel gate'); G.travel.rows.forEach((r) => note(r));
ok('cell', G.cell.out === 0, 'the figure\'s smallest margin in the 80 x 104 cell: ' + G.cell.spare + ' px (' + G.cell.at + ')' + (QUICK ? '' : ', every body'));
ok('materials', !G.materials.over, 'tone slots, body + the stand-in, limit ' + SLOTS + ': ' + G.materials.rows.join(', '));
note('the deepest piece (centred on the grips) that clears the body in the stand and the walk, by how far it hangs under the grips (' + CLEAR_BELOW.map((x) => x.toFixed(2)).join(' / ') + ' m): ' +
  Object.entries(G.clear).map(([b, c]) => b + ' ' + CLEAR_BELOW.map((x) => Math.max(0, Math.round(2 * c[x] * 1000))).join(' / ') + ' mm').join('; '));

// ---- rig 12's own checks, with the add-on loaded ------------------------------------------------------------------
{
  /* rig 12's 'contacts' poses every clip on every body, these too on the children they are not made for (TUNABLES.notFor), where the
     palms fall short of the slot. On such a body a 'contacts' row that fails only on clips not made for it, with no skate and no sole
     below the ground, is reported here, not failed; 'bodies' above holds that the clips are left off those bodies only by age. */
  const bad = [], notMade = []; let n = 0;
  for (const b of BUILDS) { const rows = C.runChecks(b); n += rows.length;
    for (const r of rows) { if (!r.gate || r.pass || r.id === 'timing') continue;
      if (r.id === 'contacts') { const offs = (r.rows || []).filter((x) => !x.ok), only = offs.length > 0 && offs.every((x) => T.CLIPS[x.label] && !T.fits(x.label, b));
        const sk8 = /clip speed: ([\d.]+) mm/.exec(r.detail || ''), low = /below z = 0 on grounded clips: ([\d.]+) mm/.exec(r.detail || '');
        if (only && sk8 && +sk8[1] <= 2 && low && +low[1] <= 3) { notMade.push(b + ': ' + offs.map((x) => x.label + ' ' + x.value).join(', ')); continue; } }
      bad.push(b + ':' + r.id + ' ' + r.value); } }
  ok('rigChecks', bad.length === 0, BUILDS.length + ' builds, ' + n + ' rows, every gated check but timing' + (bad.length ? '; failing: ' + bad.join(', ') : ' passes'));
  if (notMade.length) note('contacts on bodies the clips are not made for (reported, not gated): ' + notMade.join(' | '));
}

// ---- sidecars ------------------------------------------------------------------------------------------------------
const SIDE = (b) => path.join(GAME, 'characterIsoRig12.' + b + '.closing.gameplay.json'), INDEX = path.join(GAME, 'characterIsoRig12.closing.clips.json');
{
  const head = { schema: 'character-gameplay-addon@1', rig: 'characterIsoRig12.js', revision: C.revision, addOn: 'characterIsoRig12.closing.js', exportSymbol: 'CharacterIso12.CLOSING', version: T.VERSION,
    derivedFromRigSha256: sha(ADD), baseRigSha256: { [rel(RIG)]: sha(RIG), [rel(POSES)]: sha(POSES) }, loadOrder: [rel(RIG), rel(ADD), rel(POSES)], units: 'metres',
    frame: { origin: 'the cell pivot on the ground under the figure', axes: '+x right, +y forward (facing), +z up', scale_px_per_m: C.PX, cell: [C.W, C.H], pivot: [C.pivot.x, C.pivot.y], elev_deg: C.ELEV, dirs: 8, order: C.order, dir0: 'facing +y (N); 45 deg steps clockwise' },
    authoring: 'Written by ' + rel(path.join(KIT, 'tools', 'check.cjs')) + ' --write from the add-on and rig 12 as loaded by the bake. Do not hand-edit: re-generate.' };
  const texts = {};
  if (!QUICK) {
    for (const b of Object.keys(sidecars)) texts[SIDE(b)] = JSON.stringify(Object.assign({}, head, { build: b, age: sidecars[b].age, bodySlots: sidecars[b].bodySlots, slot: slots[b],
      perFrame: 'frames[k]: pins.work on frame k (the rig 12 load layer, grip \'ends\': gripL / gripR the end grips, mid, span_m, up, holding, restL / restR the grips on the ground, want each palm\'s target, miss_m each palm\'s distance from it while on the piece, contact { L, R } null or { on: \'load\', at }, phase, progress; travel_m on the first step), handL / handR the solved palms, plant the feet on the ground',
      clips: sidecars[b].clips })) + '\n';
    const exclusions = {}; for (const n of CLIPS) { const c = T.CLIPS[n]; if (c.notFor) exclusions[n] = { ages: T.TUNABLES.notFor[c.notFor].ages, builds: CORE.filter((b) => !T.fits(n, b)), why: T.TUNABLES.notFor[c.notFor].why }; }
    const clips = {}; for (const n of CLIPS) { const c = T.CLIPS[n]; clips[n] = Object.assign({ loop: !c.oneShot, seconds: +(c.frames * c.ms / 1000).toFixed(3), mount: 'load' }, c, { notFor: c.notFor ? exclusions[n] : null }); }
    texts[INDEX] = JSON.stringify(Object.assign({}, head, {
      slot: { span_m: SL.span, ahead_m: SL.ahead, groundZ_m: SL.groundZ, groundAhead_m: SL.groundAhead, up: SL.up,
        held: 'gripL = mid - [span / 2, 0, 0], gripR = mid + [span / 2, 0, 0]: square to the carrier and level. The middle is at x 0, ahead_m in front of the pivot, at the body\'s hip height (perBody.holdZ_m: the hip joints, D.hipZ) at the stand, and rides with the chest (it bobs in the walk).',
        rest: 'on the ground: restL = [-span / 2, groundAhead_m, groundZ_m], restR = [span / 2, groundAhead_m, groundZ_m], every body',
        piece: 'A piece is made with its two end grips (handles or the ends of a rail) span_m apart and its up along +z; it is drawn with its grips on work.gripL and work.gripR. perBody.maxDepth_m: the deepest piece, centred on the grips, that clears that body in the stand and the walk, by how far the piece hangs below the grips (the thighs swing up into anything that hangs low).',
        perBody: slots },
      bodies: { core: CORE, exclusions }, standin: Object.assign({ note: 'drawn in the proof sheets only, not a prop' }, { depth_m: STANDIN.depth, below_m: STANDIN.below, above_m: STANDIN.above }), clips })) + '\n';
  }
  let off = 0;
  for (const [f, t] of Object.entries(texts)) { if (WRITE) { fs.mkdirSync(path.dirname(f), { recursive: true }); fs.writeFileSync(f, t); } if (!fs.existsSync(f) || read(f) !== t) off++; }
  const kb = Object.values(texts).reduce((s, t) => s + t.length, 0) / 1024;
  ok('sidecar', QUICK || off === 0, QUICK ? '(not with --quick)' : Object.keys(texts).length + ' files in ' + rel(GAME) + ' (' + kb.toFixed(0) + ' KB); off: ' + off);
}

// ---- the proof sheets ----------------------------------------------------------------------------------------------
function pngBytes(img) { return Buffer.from(KITJS.pngBytes(img.W, img.H, zlib.deflateSync(Buffer.from(KITJS.scanlines(img.W, img.H, img.rgba)), { level: 9 }))); }
const mk = (W, H) => { const o = new Uint8Array(W * H * 4); for (let i = 0; i < W * H; i++) { o[i * 4] = SHEET_BG[0]; o[i * 4 + 1] = SHEET_BG[1]; o[i * 4 + 2] = SHEET_BG[2]; o[i * 4 + 3] = 255; } return { W, H, rgba: o }; };
const scale = (img, s) => { const o = mk(img.W * s, img.H * s); for (let y = 0; y < o.H; y++) for (let x = 0; x < o.W; x++) { const a = ((y / s | 0) * img.W + (x / s | 0)) * 4, d = (y * o.W + x) * 4; o.rgba[d] = img.rgba[a]; o.rgba[d + 1] = img.rgba[a + 1]; o.rgba[d + 2] = img.rgba[a + 2]; } return o; };
function cellOf(n, k, b, d, standin) { const B = C.buildOf(b), S = C.evalClip(n, C.uOf(n, k), B), P = C.pinsOf(S); return paintWith(S, B, P, d, standin); }
function sheetOf(rows) { let x0 = C.W, x1 = -1, y0 = C.H, y1 = -1;
  for (const row of rows) for (const R of row) if (R) for (let y = 0; y < R.H; y++) for (let x = 0; x < R.W; x++) if (R.rgba[(y * R.W + x) * 4 + 3]) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
  x0 = Math.max(0, x0 - 2); y0 = Math.max(0, y0 - 2); x1 = Math.min(C.W - 1, x1 + 2); y1 = Math.min(C.H - 1, y1 + 2);
  const cw = x1 - x0 + 1, ch = y1 - y0 + 1, cols = Math.max(...rows.map((r) => r.length)), img = mk(cw * cols, ch * rows.length);
  rows.forEach((row, ri) => row.forEach((R, ci) => { if (!R) return; for (let y = 0; y < ch; y++) for (let x = 0; x < cw; x++) { const a = ((y + y0) * R.W + x + x0) * 4; if (!R.rgba[a + 3]) continue;
    const o = ((ri * ch + y) * img.W + ci * cw + x) * 4; img.rgba[o] = R.rgba[a]; img.rgba[o + 1] = R.rgba[a + 1]; img.rgba[o + 2] = R.rgba[a + 2]; } }));
  return img; }
/* GIF89a, one global palette, LZW (as rig 12's tools/sheets.cjs writes it) */
function gifBytes(frames, delaysCs) { const W = frames[0].W, H = frames[0].H; let shift = 0, pal, idx;
  for (;;) { pal = new Map(); idx = frames.map((f) => { const o = new Uint8Array(W * H); for (let i = 0; i < W * H; i++) { const k = ((f.rgba[i * 4] >> shift) << 16) | ((f.rgba[i * 4 + 1] >> shift) << 8) | (f.rgba[i * 4 + 2] >> shift); let n = pal.get(k); if (n == null) { n = pal.size; pal.set(k, n); } o[i] = n & 255; } return o; }); if (pal.size <= 256) break; shift++; }
  const out = [], w16 = (v) => out.push(v & 255, (v >> 8) & 255), str = (s) => { for (const ch of s) out.push(ch.charCodeAt(0)); };
  str('GIF89a'); w16(W); w16(H); out.push(0xF7, 0, 0); const tab = new Uint8Array(768); for (const [k, n] of pal) { tab[n * 3] = ((k >> 16) & 255) << shift; tab[n * 3 + 1] = ((k >> 8) & 255) << shift; tab[n * 3 + 2] = (k & 255) << shift; } for (const b of tab) out.push(b);
  out.push(0x21, 0xFF, 11); str('NETSCAPE2.0'); out.push(3, 1, 0, 0, 0);
  idx.forEach((px, fi) => { out.push(0x21, 0xF9, 4, 0x04); w16(delaysCs[fi]); out.push(0, 0, 0x2C); w16(0); w16(0); w16(W); w16(H); out.push(0, 8);
    const clear = 256, eoi = 257, data = []; let size = 9, next = 258, cur = 0, bits = 0, dict = new Map();
    const emit = (c) => { cur |= c << bits; bits += size; while (bits >= 8) { data.push(cur & 255); cur >>>= 8; bits -= 8; } };
    emit(clear); let pre = px[0];
    for (let i = 1; i < px.length; i++) { const k = px[i], key = (pre << 8) | k, hit = dict.get(key); if (hit != null) { pre = hit; continue; }
      emit(pre); if (next === 4096) { emit(clear); dict = new Map(); size = 9; next = 258; } else { if (next >= (1 << size)) size++; dict.set(key, next++); } pre = k; }
    emit(pre); emit(eoi); if (bits > 0) data.push(cur & 255);
    for (let i = 0; i < data.length; i += 255) { const n = Math.min(255, data.length - i); out.push(n); for (let j = 0; j < n; j++) out.push(data[i + j]); } out.push(0); });
  out.push(0x3B); return Buffer.from(out); }
if (!QUICK) {
  const SHEETS = {}, put = (name, img) => { SHEETS[path.join(PREV, 'characterIsoRig12.closing.' + name + '.1x.png')] = pngBytes(img); SHEETS[path.join(PREV, 'characterIsoRig12.closing.' + name + '.' + BIG + 'x.png')] = pngBytes(scale(img, BIG)); };
  /* per clip: the storekeeper and the Fisher at every dir, one column per frame, with the stand-in */
  for (const n of CLIPS) { const a = C.ANIMS[n], rows = [];
    for (const b of SHEET_BUILDS) for (let d = 0; d < 8; d++) rows.push([...Array(a.frames).keys()].map((k) => cellOf(n, k, b, d, true)));
    put(n, sheetOf(rows)); }
  /* the storekeeper's strip: the walk loop at every dir without the stand-in (the figure alone, as the bake makes it) */
  { const a = C.ANIMS.displayCarryWalk, rows = []; for (let d = 0; d < 8; d++) rows.push([...Array(a.frames).keys()].map((k) => cellOf('displayCarryWalk', k, STRIP_BUILD, d, false))); put('packer.walk.bare', sheetOf(rows)); }
  /* the storekeeper's sequence: pick up, stand, step off, walk twice round, set down, at one dir, at its own frame times */
  { const seq = [['displayLift', 1], ['displayIdle', 1], ['displayStart', 1], ['displayCarryWalk', 2], ['displaySet', 1]], cells = [], delays = [];
    for (const [n, times] of seq) { const a = C.ANIMS[n]; for (let r = 0; r < times; r++) for (let k = 0; k < a.frames; k++) { cells.push(cellOf(n, k, STRIP_BUILD, STRIP_DIR, true)); delays.push(Math.round(a.ms / 10)); } }
    const box = sheetOf(cells.map((c) => [c])); const fw = box.W, fh = box.H / cells.length;
    const frames = cells.map((c, i) => { const one = mk(fw, fh); one.rgba.set(box.rgba.subarray(i * fw * fh * 4, (i + 1) * fw * fh * 4)); return scale(one, GIF_SCALE); });
    SHEETS[path.join(PREV, 'characterIsoRig12.closing.packer.sequence.gif')] = gifBytes(frames, delays); }
  let off = 0;
  for (const [f, bytes] of Object.entries(SHEETS)) { if (WRITE) { fs.mkdirSync(path.dirname(f), { recursive: true }); fs.writeFileSync(f, bytes); } if (!fs.existsSync(f) || Buffer.compare(fs.readFileSync(f), bytes) !== 0) off++; }
  const mb = Object.values(SHEETS).reduce((s, b) => s + b.length, 0) / 1048576;
  ok('sheet', off === 0, Object.keys(SHEETS).length + ' files in ' + rel(PREV) + ' (' + mb.toFixed(2) + ' MB): per clip rows ' + SHEET_BUILDS.join(', ') + ' x 8 dirs, one column per frame, 1x and ' + BIG + 'x; the storekeeper\'s bare walk; her sequence GIF (' + C.order[STRIP_DIR] + ', ' + GIF_SCALE + 'x); off: ' + off);
}

// ---- the kit's own checksums ---------------------------------------------------------------------------------------
{
  const walk = (d) => fs.existsSync(d) ? fs.readdirSync(d, { withFileTypes: true }).flatMap((e) => e.isDirectory() ? walk(path.join(d, e.name)) : [path.join(d, e.name)]) : [];
  const files = walk(KIT).filter((f) => path.basename(f) !== 'SHA256SUMS.txt').sort();
  const sums = files.map((f) => sha(f) + '  ' + path.relative(KIT, f).split(path.sep).join('/')).join('\n') + '\n', at = path.join(KIT, 'SHA256SUMS.txt');
  if (WRITE && !QUICK) fs.writeFileSync(at, sums);
  ok('sums', QUICK || (fs.existsSync(at) && read(at) === sums), rel(at) + (QUICK ? ' (not with --quick)' : ' (' + files.length + ' files)'));
}
console.log(fails ? fails + ' gate(s) failed' : 'all gates pass' + (QUICK ? ' (the storekeeper only: run without --quick for every core body)' : ''));
process.exit(fails ? 1 : 0);
