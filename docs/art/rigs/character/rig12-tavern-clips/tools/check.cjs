#!/usr/bin/env node
/* The tavern add-ons' checker. Loads rig 12 the way the bake does (plain scripts, in order: characterIsoRig12.js, then
   Art/characterIsoRig12.tavern.js, then Art/characterIsoRig12.tavernHold.js (the closed hold, built on the tavern add-on), then
   characterIsoRig12.poses.js), plus Art/tavernProps.js for the hand props, runs the add-ons' gates and rig 12's own checks with both
   loaded, compares the gameplay sidecars and the proof sheets with what the rig makes now, and (with --write) writes them.

     node docs/art/rigs/character/rig12-tavern-clips/tools/check.cjs           every gate, the ten core bodies (a few minutes)
     node docs/art/rigs/character/rig12-tavern-clips/tools/check.cjs --quick   the same gates on the Fisher alone, no sheets
     node docs/art/rigs/character/rig12-tavern-clips/tools/check.cjs --write   also rewrite the sidecars, the sheets and SHA256SUMS.txt

   Gates:
     order      loaded after the pose library, either add-on refuses (throws) instead of half-installing; the hold refuses without
                the tavern add-on.
     tables     every tavern and hold clip is in clipNames() with its CLIPS frames, ms and one-shot flag, mount 'free'; rig 12's own
                table entries are exactly its frozen ANIMS_SHIPPED string; the only additions are the two add-ons' clips.
     untouched  every one of rig 12's own clips exports byte for byte the same with and without the add-ons (clip() JSON), and
                idle f0 renders the same pixels at every dir; every tavern clip exports, and pins every frame, the same with and
                without the hold add-on (the game takes the tavern add-on alone).
     props      TUNABLES.props (the sizes the poses use) agree with tavernProps.js; every piece a clip names exists there; every
                piece a frame draws is one its clip names; no prop is keylined.
     bodies     every clip poses on every core body it is made for; a clip is left off a body only by TUNABLES.notFor (by age).
     loops      a loop's frame at u = 1 is its frame 0 (skinned vertices within rig 12's gate, the face the same, every prop in the
                same place and attitude). The band, dance and clap loops are BEAT_FRAMES x BEAT_MS, and pins.tavern.beat on frame k
                is beat floor(k / framesPerBeat), phase (k mod framesPerBeat) / framesPerBeat.
     ends       a one-shot's frame 0 is its ends[0] clip's frame 0 and its last frame its ends[1] clip's frame 0 (skinned vertices
                within the gate, the face the same): no pop either side. Where an end is a tavern clip (the bar's pick-ups and
                put-downs), the seam frame draws that clip's frame-0 pieces (piece, hand, place, attitude), and the other end, on
                idle, has no piece in hand.
     planted    a foot on the ground on two frames in a row has not moved between them (FOOT_SLIDE_M), the door's root motion
                (pins.tavern.travel_m) taken off.
     reach      every hand with a target (a latch, a prop's grip or anchor, a surface) meets it within one pixel (PX_M) on every
                frame (pins.tavern.miss_m), and no limb is shorter of its target than it is in the clip's base (idle or sitIdle
                f0) by more than IK_SLACK_M.
     travel     the largest single-frame skinned move (cloth apart) is within rig 12's travel gate for the body (0.35 m x its
                largest limb scale).
     cell       the figure stays inside the 80 x 104 cell at every dir on every frame; a prop past the cell edge is reported (the
                game draws props as pieces of their own).
     materials  the body's material slots plus the prop materials one frame draws stay within the 32 tone slots.
     rigChecks  rig 12's characterIsoRig12.checks.js, run with the add-on loaded: every gated check passes but 'timing', which
                compares ANIMS with the frozen string and so must see the extra names ('tables' checks rig 12's own entries).
     pair       the closed hold, as the game draws it (two sprites, each on its own spot): on every frame of every hold loop and of every
                step-in and step-out frame with the hands in hold, the lead's and the follow's joined palms are one place (within a pixel,
                PX_M) for every pair of bodies the clips are made for; the follow's spot is whole pixels from the lead's at the facing each
                hold is made for (the hold add-on's TUNABLES.hold.place); and for the couples the game dances (PAIRS: the core bodies under them) the
                southern sprite drawn over the other is the better order on every frame, measured against one picture of both in one depth
                buffer (the wrong pixels are reported).
     sidecar    gameplay/*.json are what the rig prints now: the tavern add-on's (*.tavern.*) and the hold's (*.tavernHold.*) apart.
     sheet      previews/*.png and previews/*.gif are what the rig draws now (not with --quick); the pair strips (the step-in, the loop and
                the step-out, the two sprites on their spots, 1x and 3x) and a pair GIF for each of PAIRS.
     sums       SHA256SUMS.txt is the kit's files as they are. */
'use strict';
const vm = require('vm'), fs = require('fs'), path = require('path'), zlib = require('zlib'), crypto = require('crypto');
const KIT = path.resolve(__dirname, '..'), CHAR = path.resolve(KIT, '..'), REPO = path.resolve(CHAR, '../../../..');
const R12 = path.join(CHAR, 'rig12', 'Art');
const RIG = path.join(R12, 'characterIsoRig12.js'), POSES = path.join(R12, 'characterIsoRig12.poses.js'), CHECKS = path.join(R12, 'characterIsoRig12.checks.js');
const TAV = path.join(KIT, 'Art', 'characterIsoRig12.tavern.js'), HOLDJS = path.join(KIT, 'Art', 'characterIsoRig12.tavernHold.js'), PROPS = path.join(KIT, 'Art', 'tavernProps.js');
const KITJS = require(path.join(CHAR, 'rig12', 'tools', 'kit.js'));
const GAME = path.join(KIT, 'gameplay'), PREV = path.join(KIT, 'previews');
const WRITE = process.argv.includes('--write'), QUICK = process.argv.includes('--quick');
// the checker's own tolerances and the sheets' layout (the clips' numbers live in the add-on's TUNABLES)
const FOOT_SLIDE_M = 0.002, IK_SLACK_M = 0.002, SLOTS = 32, GROUND_M = 0.0005, SHEET_BG = [128, 128, 128];
const SHEET_BUILDS = ['fisher', 'nan'], SHEET_DIRS = [1, 3, 5, 7], GIF_BUILD = 'fisher', GIF_DIR = 3, GIF_SCALE = 2, BIG = 4;
/* the couples the game dances in hold, as the core bodies under them (Lionel leads Bernadette, Eileen leads Marguerite), and the hold each is shown in */
const PAIRS = [{ lead: 'fisher', follow: 'cutter', side: 'normal' }, { lead: 'nan', follow: 'packer', side: 'mirrored' }], PAIR_SCALE = 3;

const read = (f) => fs.readFileSync(f, 'utf8');
const sha = (f) => crypto.createHash('sha256').update(fs.readFileSync(f)).digest('hex');
const rel = (f) => path.relative(REPO, f).split(path.sep).join('/');
function load(files) { const ctx = vm.createContext({ console }); for (const f of files) vm.runInContext(read(f), ctx, { filename: f }); return ctx; }
let fails = 0; const ok = (name, cond, msg) => { console.log((cond ? 'PASS ' : 'FAIL ') + name.padEnd(10) + (msg ? ' ' + msg : '')); if (!cond) fails++; };
const note = (msg) => console.log('     ' + msg);

const A = load([RIG, TAV, HOLDJS, POSES, CHECKS, PROPS]), C = A.CharacterIso12, T = C.TAVERN, TH = C.TAVERN_HOLD, TP = A.TavernProps;
const BARE = load([RIG, POSES]), C0 = BARE.CharacterIso12, C1 = load([RIG, TAV, POSES]).CharacterIso12;
/* a clip's row, its fit to a body and its reason for leaving one out, from whichever add-on it is in */
const ownerOf = (n) => (T.CLIPS[n] ? T : TH), row = (n) => ownerOf(n).CLIPS[n], fitsOf = (n, b) => ownerOf(n).fits(n, b), notForOf = (n) => ownerOf(n).TUNABLES.notFor[row(n).notFor];
const CORE = ['fisher', 'skipper', 'hand', 'deckboss', 'cutter', 'packer', 'nan', 'ginny', 'boy', 'girl'];
const BUILDS = QUICK ? ['fisher'] : CORE;
const GATE = C.TOL ? C.TOL.gate_m : 1e-6, sk = C.checkHelpers.skin, maxDelta = C.checkHelpers.maxDelta, PX_M = 1 / C.PX;
const CLIPS = T.clips.concat(TH.clips), r4 = (v) => v.map((x) => +x.toFixed(4)), round = (o) => JSON.parse(JSON.stringify(o, (k, v) => typeof v === 'number' ? +v.toFixed(5) : v));
const fkp = (W, p) => { const R = W.R; return [W.p[0] + R[0] * p[0] + R[1] * p[1] + R[2] * p[2], W.p[1] + R[3] * p[0] + R[4] * p[1] + R[5] * p[2], W.p[2] + R[6] * p[0] + R[7] * p[1] + R[8] * p[2]]; };

// ---- order --------------------------------------------------------------------------------------------------------
{ const throws = (files, re) => { try { load(files); } catch (e) { return re.test(String(e && e.message)); } return false; };
  const late = throws([RIG, POSES, TAV], /BEFORE/), lateHold = throws([RIG, TAV, POSES, HOLDJS], /BEFORE/), alone = throws([RIG, HOLDJS, POSES], /tavern\.js/);
  ok('order', late && lateHold && alone, 'rig, tavern, hold, poses; tavern after poses throws: ' + late + '; hold after poses throws: ' + lateHold + '; hold without the tavern throws: ' + alone); }

// ---- tables -------------------------------------------------------------------------------------------------------
{
  const names = C.clipNames(), bad = [];
  for (const n of CLIPS) { const a = C.ANIMS[n], c = row(n); if (names.indexOf(n) < 0 || !a || a.frames !== c.frames || a.ms !== c.ms || !!a.oneShot !== !!c.oneShot || a.settle || C.ANIM_MOUNT[n] !== 'free') bad.push(n); }
  const shipped = C.ANIMS_SHIPPED.split(' '), mine = new Set(CLIPS); let drift = 0;
  for (let i = 0; i < shipped.length; i += 2) { const n = shipped[i], m = /^(\d+)\/(\d+)(!?)(s?)$/.exec(shipped[i + 1]), a = C.ANIMS[n];
    if (!m || !a || a.frames !== +m[1] || a.ms !== +m[2] || !!a.oneShot !== !!m[3] || !!a.settle !== !!m[4]) drift++; }
  const extra = Object.keys(C.ANIMS).filter((n) => shipped.indexOf(n) < 0 || shipped.indexOf(n) % 2), onlyMine = extra.every((n) => mine.has(n)) && extra.length === mine.size;
  ok('tables', bad.length === 0 && drift === 0 && onlyMine, T.clips.length + ' tavern + ' + TH.clips.length + ' hold clips, mount free; rig 12 entries off the shipped string: ' + drift + '; additions: ' + extra.length + (bad.length ? '; bad: ' + bad.join(' ') : ''));
}

// ---- untouched ----------------------------------------------------------------------------------------------------
{
  let diff = 0, n = 0; const where = [];
  for (const b of BUILDS) for (const name of C0.clipNames()) { n++; if (JSON.stringify(C.clip(name, b)) !== JSON.stringify(C0.clip(name, b))) { diff++; where.push(b + ':' + name); } }
  let px = 0; for (let d = 0; d < 8; d++) { const a = C.render({ build: 'fisher', clip: 'idle', frame: 0, dir: d }).rgba, b = C0.render({ build: 'fisher', clip: 'idle', frame: 0, dir: d }).rgba;
    for (let i = 0; i < a.length; i++) if (a[i] !== b[i]) { px++; break; } }
  let tdiff = 0, tn = 0; const pinsOf = (CC, name, b) => { const B = CC.buildOf(b); return JSON.stringify([...Array(CC.ANIMS[name].frames).keys()].map((k) => CC.pinsOf(CC.evalClip(name, CC.uOf(name, k), B)))); };
  for (const b of BUILDS) for (const name of C1.TAVERN.clips) { tn++; if (JSON.stringify(C.clip(name, b)) !== JSON.stringify(C1.clip(name, b)) || pinsOf(C, name, b) !== pinsOf(C1, name, b)) { tdiff++; where.push(b + ':' + name + ' (hold)'); } }
  const sameTables = JSON.stringify(C1.TAVERN.clips) === JSON.stringify(T.clips) && C1.clipNames().every((x) => C.clipNames().indexOf(x) >= 0);
  ok('untouched', diff === 0 && px === 0 && tdiff === 0 && sameTables, n + ' clip exports compared (' + BUILDS.length + ' builds), ' + diff + ' differ; idle f0 renders differing: ' + px +
    '; tavern clips with and without the hold add-on: ' + tn + ' compared, ' + tdiff + ' differ' + (where.length ? ' (' + where.slice(0, 4).join(', ') + ')' : ''));
}

// ---- props --------------------------------------------------------------------------------------------------------
{
  const D = TP.DIMS, P = T.TUNABLES.props, off = [];
  const want = (piece, key) => { if (piece === 'guitar' && key === 'top') return D.guitar.deep[1]; if (piece === 'whistle' && key === 'gripL') return TP.held.anchors('whistle').gripL[1];
    if (piece === 'glass' || piece === 'pint') return D[piece][key]; return D[piece] ? D[piece][key] : undefined; };
  for (const piece of Object.keys(P)) for (const key of Object.keys(P[piece])) if (JSON.stringify(P[piece][key]) !== JSON.stringify(want(piece, key))) off.push(piece + '.' + key);
  const missing = []; for (const n of CLIPS) for (const v of row(n).props) if (!TP.has(v)) missing.push(n + ':' + v);
  const keyed = TP.ORDER.filter((v) => TP.held.keyline(v) !== false), mats = TP.ORDER.filter((v) => TP.held.faces(v).some((f) => !TP.MATS[f.mat]));
  ok('props', !off.length && !missing.length && !keyed.length && !mats.length, TP.ORDER.length + ' pieces (tavernProps.js ' + TP.VERSION + '); sizes off: ' + (off.join(' ') || 'none') +
    '; unknown pieces: ' + (missing.join(' ') || 'none') + '; keylined: ' + (keyed.join(' ') || 'none') + '; faces without a material: ' + (mats.join(' ') || 'none'));
}

// ---- per build: every frame of every clip, once ---------------------------------------------------------------------
const CLOTH = { skirt: 1, apron: 1 }, partsOf = (B) => { const p = []; for (const f of B.mesh.faces) for (const v of f.v) p.push(f.part); return p; };
function groundPts(S, B, s) { const W = S.W[B.sk.ix['foot_' + s]], fk = B.D.footK || 1, h = B.D.ankle;
  return [[0, -0.083 * fk, -h], [0, 0.178 * fk, -h]].map((o) => fkp(W, o)); }
function paintWithProps(S, B, P, dir) { const cam = C.camOf({ dir }), faces = C.posed(S, B), nFig = faces.length, mats = Object.assign({}, B.mats, TP.MATS);
  for (const pr of ((P.tavern && P.tavern.props) || [])) for (const f of TP.placed(pr.piece, pr.R, pr.p)) faces.push(f);
  const hq = C.proj(fkp(S.W[B.sk.ix.head], B.D.headMid), cam), snap = [Math.round(hq.sx - 0.5) + 0.5 - hq.sx, Math.round(hq.sy - 0.5) + 0.5 - hq.sy];
  const R = C.paint(faces, cam, mats, { snap }); R.nFig = nFig; return R; }
const G = { bodies: [], loops: { worst: 0, at: '', faces: 0, props: 0, beat: 0 }, ends: { worst: 0, at: '', faces: 0, props: 0, propsAt: [] }, planted: { worst: 0, at: '', over: 0 },
  reach: { worst: 0, at: '', over: 0, ik: 0, ikAt: '', ikOver: 0 }, travel: { over: 0, rows: [] }, cell: { spare: 99, at: '', out: 0, propOut: [] }, materials: { over: 0, rows: [] },
  surface: 0, drawn: [] };
const sidecars = {}, holdSidecars = {};
const BASE_ERR = {};
const errOf = (S) => S.err || {};
for (const b of BUILDS) {
  const B = C.buildOf(b), kk = C.kOf(B.D), travelGate = 0.35 * Math.max(1, kk.a, kk.l, kk.x), parts = partsOf(B), age = B.b.age;
  const bodySlots = KITJS.materialsOf(C, b, SLOTS).slots;
  for (const base of ['idle', 'sitIdle']) BASE_ERR[b + ':' + base] = errOf(C.evalClip(base, 0, B));
  const side = { build: b, age, bodySlots, clips: {} }, hside = { build: b, age, bodySlots, clips: {} };
  let worstMove = 0, moveAt = '', worstSlots = bodySlots;
  for (const n of CLIPS) {
    const c = row(n), a = C.ANIMS[n];
    if (!fitsOf(n, b)) { const why = notForOf(n); G.bodies.push({ b, n, ok: why.ages.indexOf(age) >= 0, why: c.notFor }); continue; }
    const fr = [], frames = [];
    for (let k = 0; k < a.frames; k++) { const u = C.uOf(n, k), S = C.evalClip(n, u, B), P = C.pinsOf(S); fr.push({ S, P, V: sk(B, S.W) }); }
    // planted, reach, travel, drawn pieces
    const baseErr = BASE_ERR[b + ':' + (c.base === 'seat' ? 'sitIdle' : 'idle')];
    for (let k = 0; k < fr.length; k++) { const { S, P, V } = fr[k], t = P.tavern;
      for (const [s, m] of Object.entries(t.miss_m || {})) { if (m > G.reach.worst) { G.reach.worst = m; G.reach.at = b + ' ' + n + ' f' + k + ' ' + s; } if (m > PX_M) G.reach.over++; }
      for (const [kk2, v] of Object.entries(errOf(S))) { const ex = v - (baseErr[kk2] || 0); if (ex > G.reach.ik) { G.reach.ik = ex; G.reach.ikAt = b + ' ' + n + ' f' + k + ' ' + kk2; } if (ex > IK_SLACK_M) G.reach.ikOver++; }
      for (const pr of t.props) if (c.props.indexOf(pr.piece) < 0) G.drawn.push(n + ':' + pr.piece);
      if (JSON.stringify(t.surface || null) !== JSON.stringify(fr[0].P.tavern.surface || null)) G.surface++;
      if (k) { const q = fr[k - 1], tr = t.travel_m || 0, tq = q.P.tavern.travel_m || 0;
        for (const s of ['L', 'R']) if (S.I.plant[s] && q.S.I.plant[s]) { const g = groundPts(S, B, s), h = groundPts(q.S, B, s);
          g.forEach((p, j) => { const o = h[j]; if (p[2] < GROUND_M && o[2] < GROUND_M) { const d = Math.hypot(p[0] - o[0], (p[1] + tr) - (o[1] + tq)); if (d > G.planted.worst) { G.planted.worst = d; G.planted.at = b + ' ' + n + ' f' + (k - 1) + '-' + k + ' ' + s; } if (d > FOOT_SLIDE_M) G.planted.over++; } }); }
        let m = 0; for (let i = 0; i < V.length; i++) if (!CLOTH[parts[i]]) m = Math.max(m, Math.hypot(V[i][0] - q.V[i][0], V[i][1] - q.V[i][1], V[i][2] - q.V[i][2]));
        if (m > worstMove) { worstMove = m; moveAt = n + ' f' + (k - 1) + '-' + k; } } }
    // loops and beats
    if (!c.oneShot) { const S1 = C.evalClip(n, 1, B), P1 = C.pinsOf(S1), d = maxDelta(sk(B, S1.W), fr[0].V);
      if (d > G.loops.worst) { G.loops.worst = d; G.loops.at = b + ' ' + n; } if (JSON.stringify(S1.I.face) !== JSON.stringify(fr[0].S.I.face)) G.loops.faces++;
      const pp = (P) => JSON.stringify(P.tavern.props.map((x) => ({ piece: x.piece, hand: x.hand, p: r4(x.p), R: x.R.map((v) => +v.toFixed(4)) })));
      if (pp(P1) !== pp(fr[0].P)) G.loops.props++; }
    if (c.beats) { const tp = T.TUNABLES.tempo; if (a.frames !== T.BEAT_FRAMES || a.ms !== T.BEAT_MS) G.loops.beat++;
      fr.forEach((f, k) => { const bt = f.P.tavern.beat; if (!bt || bt.beat !== Math.floor(k / tp.framesPerBeat) || Math.abs(bt.phase - (k % tp.framesPerBeat) / tp.framesPerBeat) > 1e-3 || bt.beatsPerLoop !== c.beats) G.loops.beat++; }); }
    // ends
    if (c.oneShot) { const ref = (e) => { const m = /^(\w+) f0/.exec(e); const S = C.evalClip(m[1], 0, B); return { V: sk(B, S.W), face: S.I.face }; };
      const e0 = ref(c.ends[0]), e1 = ref(c.ends[1]), last = fr[fr.length - 1], d0 = maxDelta(fr[0].V, e0.V), d1 = maxDelta(last.V, e1.V);
      if (d0 > G.ends.worst) { G.ends.worst = d0; G.ends.at = b + ' ' + n + ' f0 vs ' + c.ends[0]; } if (d1 > G.ends.worst) { G.ends.worst = d1; G.ends.at = b + ' ' + n + ' f' + (fr.length - 1) + ' vs ' + c.ends[1]; }
      if (JSON.stringify(fr[0].S.I.face) !== JSON.stringify(e0.face) || JSON.stringify(last.S.I.face) !== JSON.stringify(e1.face)) G.ends.faces++;
      /* the pieces across a seam with a tavern clip: the same pieces in the same hands, places and attitudes; nothing in hand at the idle end */
      const seam = (P) => JSON.stringify(P.tavern.props.map((x) => ({ piece: x.piece, hand: x.hand, held: x.held, p: r4(x.p), R: x.R.map((v) => +v.toFixed(4)) })));
      const clipOf = (e) => /^(\w+) f0/.exec(e)[1], tav = c.ends.map((e) => !!row(clipOf(e)));
      c.ends.forEach((e, i) => { const f = i ? last : fr[0];
        if (tav[i] ? seam(C.pinsOf(C.evalClip(clipOf(e), 0, B))) !== seam(f.P) : tav[1 - i] && f.P.tavern.props.some((x) => x.hand)) { G.ends.props++; G.ends.propsAt.push(b + ' ' + n + ' ' + (i ? 'last' : 'f0')); } }); }
    // cell and materials
    if (!QUICK || b === 'fisher') for (let k = 0; k < fr.length; k++) { const { S, P } = fr[k];
      const used = new Set(); for (const pr of P.tavern.props) for (const f of TP.held.faces(pr.piece)) used.add(f.mat);
      if (bodySlots + used.size > worstSlots) worstSlots = bodySlots + used.size;
      for (let d = 0; d < 8; d++) { const R = paintWithProps(S, B, P, d); let x0 = R.W, x1 = -1, y0 = R.H, y1 = -1, pOut = false;
        for (let y = 0; y < R.H; y++) for (let x = 0; x < R.W; x++) { const f = R.face[y * R.W + x]; if (f < 0) continue; if (f >= R.nFig) { if (x === 0 || y === 0 || x === R.W - 1 || y === R.H - 1) pOut = true; continue; }
          if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
        const spare = Math.min(x0, R.W - 1 - x1, y0, R.H - 1 - y1); if (spare < G.cell.spare) { G.cell.spare = spare; G.cell.at = b + ' ' + n + ' f' + k + ' ' + C.order[d]; }
        if (spare < 0) G.cell.out++; if (pOut && G.cell.propOut.indexOf(n) < 0) G.cell.propOut.push(n); } }
    // the sidecar's clip
    const tav = fr.map((f, k) => { const t = Object.assign({}, f.P.tavern); delete t.surface;
      return round(Object.assign({ frame: k, u: +C.uOf(n, k).toFixed(6) }, t, { handL: r4(f.P.handL), handR: r4(f.P.handR) })); });
    const contactFrames = { L: [], R: [] }; tav.forEach((f) => { for (const s of ['L', 'R']) if (f.contact && f.contact[s]) contactFrames[s].push(f.frame); });
    (T.CLIPS[n] ? side : hside).clips[n] = { anim: n, group: c.group, base: c.base, loop: !c.oneShot, frames: a.frames, ms: a.ms, seconds: +(a.frames * a.ms / 1000).toFixed(3), beatsPerLoop: c.beats || null,
      props: c.props, ends: c.ends || null, handoff: fr[0].S.I.meta.handoff || null, surface: round(fr[0].P.tavern.surface || null), contactFrames, frames: tav };
  }
  if (worstMove > travelGate) G.travel.over++; G.travel.rows.push(b.padEnd(9) + worstMove.toFixed(3) + ' m (gate ' + travelGate.toFixed(3) + ', ' + moveAt + ')');
  if (worstSlots > SLOTS) G.materials.over++; G.materials.rows.push(b + ' ' + bodySlots + ' body + props = ' + worstSlots);
  sidecars[b] = side; holdSidecars[b] = hside;
}
{ const ex = G.bodies.filter((x) => !x.ok), left = G.bodies.filter((x) => x.ok), per = {}; for (const x of left) (per[x.n] = per[x.n] || []).push(x.b);
  ok('bodies', ex.length === 0, BUILDS.length + ' bodies x ' + CLIPS.length + ' clips; left off by age: ' + (Object.keys(per).map((n) => n + ' (' + per[n].join(', ') + ')').join('; ') || 'none'));
  for (const X of [T, TH]) for (const k of Object.keys(X.TUNABLES.notFor)) note('notFor ' + k + ': ' + X.TUNABLES.notFor[k].why); }
ok('loops', G.loops.worst < GATE && !G.loops.faces && !G.loops.props && !G.loops.beat, 'worst wrap ' + G.loops.worst.toFixed(7) + ' m' + (G.loops.at ? ' (' + G.loops.at + ')' : '') + ', gate ' + GATE + '; faces off: ' + G.loops.faces + '; props off: ' + G.loops.props + '; beat pins off: ' + G.loops.beat);
ok('ends', G.ends.worst < GATE && !G.ends.faces && !G.ends.props, 'worst skinned vertex ' + G.ends.worst.toFixed(7) + ' m' + (G.ends.at ? ' (' + G.ends.at + ')' : '') + ', gate ' + GATE + '; faces off: ' + G.ends.faces +
  '; pieces off at a seam with a tavern clip: ' + G.ends.props + (G.ends.propsAt.length ? ' (' + G.ends.propsAt.slice(0, 4).join(', ') + ')' : ''));
ok('planted', !G.planted.over, 'worst planted-foot move ' + (G.planted.worst * 1000).toFixed(2) + ' mm' + (G.planted.at ? ' (' + G.planted.at + ')' : '') + ', gate ' + FOOT_SLIDE_M * 1000 + ' mm');
ok('reach', !G.reach.over && !G.reach.ikOver && !G.drawn.length && !G.surface, 'worst hand off its target ' + (G.reach.worst * 1000).toFixed(1) + ' mm (' + G.reach.at + '), gate one pixel ' + (PX_M * 1000).toFixed(1) +
  ' mm; worst limb short beyond its base ' + (G.reach.ik * 1000).toFixed(1) + ' mm' + (G.reach.ikAt ? ' (' + G.reach.ikAt + ')' : '') + ', gate ' + IK_SLACK_M * 1000 + ' mm; pieces drawn but not named: ' + G.drawn.length + '; surfaces that move: ' + G.surface);
{ const base = BUILDS.map((b) => b + ' ' + ['idle', 'sitIdle'].map((x) => x + ' ' + Object.entries(BASE_ERR[b + ':' + x]).filter(([, v]) => v > 1e-4).map(([k, v]) => k + ' ' + (v * 1000).toFixed(1) + ' mm').join(', ')).filter((s) => / mm/.test(s)).join('; ')).filter((s) => / mm/.test(s));
  if (base.length) note('limbs short in the bases as rig 12 ships them (not this add-on): ' + base.join(' | ')); }
ok('travel', !G.travel.over, 'largest single-frame move per body, against rig 12\'s travel gate'); G.travel.rows.forEach((r) => note(r));
ok('cell', G.cell.out === 0, 'the figure\'s smallest margin in the 80 x 104 cell: ' + G.cell.spare + ' px (' + G.cell.at + ')' + (QUICK ? '' : ', every body') + '; props reaching the cell edge: ' + (G.cell.propOut.join(', ') || 'none'));
ok('materials', !G.materials.over, 'tone slots, body + the props one frame draws, limit ' + SLOTS + ': ' + G.materials.rows.join(', '));

// ---- rig 12's own checks, with the add-on loaded ------------------------------------------------------------------
{
  /* rig 12's 'contacts' reports (does not gate) its seat clips (sitDown, sitIdle, standUp) on a small body: their seat is sized for
     the Fisher, and a child's foot does not reach the floor from it. The seated tavern clips sit on that same seat, so the same rule
     holds for them, and only them: on a small body a 'contacts' row that fails only on seated tavern clips, with no skate and no sole
     below the ground, passes here, and 'reach' above still holds each of those clips to its sitIdle base within IK_SLACK_M. Rig 12's
     checks also pose every added clip on every body, the ones an add-on leaves off that body by age (TUNABLES.notFor: the hold on a
     child) included; a row failing on those is not that body's either. */
  const small = (b) => { const k = C.kOf(C.buildOf(b).D); return Math.min(k.a, k.l) < 0.97; };
  const bad = [], seatRule = []; let n = 0;
  for (const b of BUILDS) { const rows = C.runChecks(b); n += rows.length;
    for (const r of rows) { if (!r.gate || r.pass || r.id === 'timing') continue;
      if (r.id === 'contacts' && small(b)) { const offs = (r.rows || []).filter((x) => !x.ok), seated = offs.length > 0 && offs.every((x) => row(x.label) && (row(x.label).base === 'seat' || !fitsOf(x.label, b)));
        const sk8 = /clip speed: ([\d.]+) mm/.exec(r.detail || ''), low = /below z = 0 on grounded clips: ([\d.]+) mm/.exec(r.detail || '');
        if (seated && sk8 && +sk8[1] <= 2 && low && +low[1] <= 3) { seatRule.push(b + ': ' + offs.map((x) => x.label + ' ' + x.value).join(', ')); continue; } }
      bad.push(b + ':' + r.id + ' ' + r.value); } }
  ok('rigChecks', bad.length === 0, BUILDS.length + ' builds, ' + n + ' rows, every gated check but timing' + (bad.length ? '; failing: ' + bad.join(', ') : ' passes'));
  if (seatRule.length) note('contacts on small bodies, seated tavern clips on sitIdle\'s seat (reported, as rig 12 reports sitIdle there) and clips not made for the body: ' + seatRule.join(' | '));
}

// ---- the closed hold as a pair ---------------------------------------------------------------------------------------
/* one picture of both dancers in one depth buffer, the lead's camera: which dancer owns each pixel (0 none, 1 lead, 2 follow), and each one's own
   pixels alone (the sprite the game draws), in a cell wide enough for both */
const PW = 200, PH = 150, PCX = 100, PCY = 115;
function pairOwners(lc, fc, bl, bf, k, dir, off) { const cam = Object.assign({}, C.camOf({ dir }), { W: PW, H: PH, cx: PCX, cy: PCY }), mats = {}, sets = [];
  for (const [clip, b, f] of [[lc, bl, false], [fc, bf, true]]) { const B = C.buildOf(b), S = C.evalClip(clip, C.uOf(clip, k), B), tag = f ? 'F:' : 'L:';
    for (const m of Object.keys(B.mats)) mats[tag + m] = B.mats[m];
    sets.push(C.posed(S, B).map((x) => Object.assign({}, x, { mat: tag + x.mat, v: f ? x.v.map((p) => [off[0] - p[0], off[1] - p[1], p[2]]) : x.v }))); }
  const one = (fs) => C.paint(fs, cam, mats, {}).face, a = one(sets[0]), b = one(sets[1]), j = one(sets[0].concat(sets[1])), n0 = sets[0].length;
  let lFront = 0, fFront = 0; for (let i = 0; i < PW * PH; i++) if (a[i] >= 0 && b[i] >= 0) { const w = j[i] < n0 ? 1 : 2; if (w !== 1) lFront++; if (w !== 2) fFront++; }
  return { lFront, fFront }; }
const HOLD = TH;
{
  const off = { normal: HOLD.offset_m, mirrored: HOLD.mirroredOffset_m }, bad = [], rows = [];
  let worst = 0, worstAt = '', n = 0;
  for (const side of ['normal', 'mirrored']) { const cl = HOLD.sides[side], J = HOLD.joined[side], o = off[side];
    for (let i = 0; i < cl.length; i += 2) { const lc = cl[i], fc = cl[i + 1];
      for (const bl of BUILDS) for (const bf of BUILDS) { const A = holdSidecars[bl].clips[lc], B = holdSidecars[bf].clips[fc]; if (!A || !B) continue;
        A.frames.forEach((fa, k) => { const fb = B.frames[k]; if (!fa.contact || !fa.contact[J.lead] || !fb.contact || !fb.contact[J.follow]) return; n++;
          const p = fa['hand' + J.lead], q = fb['hand' + J.follow], d = Math.hypot(p[0] - (o[0] - q[0]), p[1] - (o[1] - q[1]), p[2] - q[2]);
          if (d > worst) { worst = d; worstAt = bl + ' ' + lc + ' with ' + bf + ' f' + k; } if (d > PX_M) bad.push(bl + '+' + bf + ' ' + lc + ' f' + k); }); } } }
  const whole = ['normal', 'mirrored'].map((side) => { const m = HOLD.made[side]; return m.px.every((v) => Math.abs(v - Math.round(v)) < 0.01); });
  /* the couples, as the game draws them: the southern sprite over the other, against one picture of both */
  let orderBad = 0;
  for (const pr of PAIRS) { if (BUILDS.indexOf(pr.lead) < 0 || BUILDS.indexOf(pr.follow) < 0) continue; const m = HOLD.made[pr.side], dir = Math.round(m.leadFacing_deg / 45) % 8;
    for (const [lc, fc] of [[0, 1], [2, 3], [4, 5]].map(([x, y]) => [HOLD.sides[pr.side][x], HOLD.sides[pr.side][y]])) { let sum = 0, top = 0; const nf = C.ANIMS[lc].frames;
      for (let k = 0; k < nf; k++) { const w = pairOwners(lc, fc, pr.lead, pr.follow, k, dir, off[pr.side]), mine = m.front === 'follow' ? w.fFront : w.lFront, other = m.front === 'follow' ? w.lFront : w.fFront;
        if (mine > other) orderBad++; sum += mine; top = Math.max(top, mine); }
      rows.push(pr.lead + ' leads ' + pr.follow + ', ' + lc + ' at ' + C.order[dir] + ' (' + m.front + ' in front): wrong pixels a frame ' + (sum / nf).toFixed(1) + ' mean, ' + top + ' worst'); } }
  ok('pair', !bad.length && whole.every(Boolean) && !orderBad, n + ' frame pairs of joined hands, worst ' + (worst * 1000).toFixed(1) + ' mm apart (' + worstAt + '), gate one pixel; the follow\'s spot from the lead\'s: ' +
    ['normal', 'mirrored'].map((s) => s + ' ' + C.order[Math.round(HOLD.made[s].leadFacing_deg / 45) % 8] + ' ' + JSON.stringify(HOLD.made[s].px) + ' px').join(', ') + (whole.every(Boolean) ? ' (whole pixels)' : ' (NOT whole pixels)') +
    '; frames where the southern sprite on top is the worse order: ' + orderBad + (bad.length ? '; apart: ' + bad.slice(0, 4).join(', ') : ''));
  rows.forEach((r) => note(r));
}

// ---- sidecars ------------------------------------------------------------------------------------------------------
const SIDE = (b) => path.join(GAME, 'characterIsoRig12.' + b + '.tavern.gameplay.json'), INDEX = path.join(GAME, 'characterIsoRig12.tavern.clips.json');
const HSIDE = (b) => path.join(GAME, 'characterIsoRig12.' + b + '.tavernHold.gameplay.json'), HINDEX = path.join(GAME, 'characterIsoRig12.tavernHold.clips.json');
{
  const head = { schema: 'character-gameplay-addon@1', rig: 'characterIsoRig12.js', revision: C.revision, addOn: 'characterIsoRig12.tavern.js', exportSymbol: 'CharacterIso12.TAVERN', version: T.VERSION,
    derivedFromRigSha256: sha(TAV), propsSha256: sha(PROPS), baseRigSha256: { [rel(RIG)]: sha(RIG), [rel(POSES)]: sha(POSES) }, loadOrder: [rel(RIG), rel(TAV), rel(POSES)], units: 'metres',
    frame: { origin: 'the cell pivot on the ground under the figure', axes: '+x right, +y forward (facing), +z up', scale_px_per_m: C.PX, cell: [C.W, C.H], pivot: [C.pivot.x, C.pivot.y], elev_deg: C.ELEV, dirs: 8, order: C.order, dir0: 'facing +y (N); 45 deg steps clockwise' },
    authoring: 'Written by ' + rel(path.join(KIT, 'tools', 'check.cjs')) + ' --write from the add-on and rig 12 as loaded by the bake. Do not hand-edit: re-generate.' };
  /* the hold's: its own add-on, built on the tavern's (loaded after it) */
  const hhead = Object.assign({}, head, { addOn: 'characterIsoRig12.tavernHold.js', exportSymbol: 'CharacterIso12.TAVERN_HOLD', version: TH.VERSION, derivedFromRigSha256: sha(HOLDJS),
    loadOrder: [rel(RIG), rel(TAV), rel(HOLDJS), rel(POSES)], authoring: 'Written by ' + rel(path.join(KIT, 'tools', 'check.cjs')) + ' --write from the add-ons and rig 12 as loaded by the bake. Do not hand-edit: re-generate.',
    builtOn: { addOn: 'characterIsoRig12.tavern.js', exportSymbol: 'CharacterIso12.TAVERN', version: T.VERSION, sha256: sha(TAV) } });
  delete hhead.propsSha256;
  const texts = {};
  for (const b of BUILDS) texts[SIDE(b)] = JSON.stringify(Object.assign({}, head, { build: b, age: sidecars[b].age, bodySlots: sidecars[b].bodySlots,
    perFrame: 'frames[k]: pins.tavern on frame k (props: the pieces drawn, { piece, hand, held, p, R } with p the grip point and R its attitude, 3 x 3 row-major, figure frame; contact: the hands on something; door, beat, bellows, tap, feet, partner as the clip has them; miss_m: each targeted palm\'s distance from its target), and handL / handR, the solved palms',
    clips: sidecars[b].clips })) + '\n';
  for (const b of BUILDS) texts[HSIDE(b)] = JSON.stringify(Object.assign({}, hhead, { build: b, age: holdSidecars[b].age, bodySlots: holdSidecars[b].bodySlots,
    perFrame: 'frames[k]: pins.tavern on frame k (contact: the hands on the partner; beat, feet, turn_deg and partner as the clip has them; miss_m: each targeted palm\'s distance from its target), and handL / handR, the solved palms. A body the hold is not made for has no clips.',
    clips: holdSidecars[b].clips })) + '\n';
  const table = (X) => { const exclusions = {}, clips = {};
    for (const n of X.clips) { const c = X.CLIPS[n]; if (c.notFor) exclusions[n] = { ages: X.TUNABLES.notFor[c.notFor].ages, builds: CORE.filter((b) => !X.fits(n, b)), why: X.TUNABLES.notFor[c.notFor].why }; }
    for (const n of X.clips) { const c = X.CLIPS[n]; clips[n] = Object.assign({ loop: !c.oneShot, seconds: +(c.frames * c.ms / 1000).toFixed(3) }, c, { notFor: c.notFor ? exclusions[n] : null }); }
    return { exclusions, clips }; };
  const tempo = Object.assign({}, T.TUNABLES.tempo, { beatsPerLoop: T.BEAT_FRAMES / T.TUNABLES.tempo.framesPerBeat, frameMs: T.BEAT_MS, loopFrames: T.BEAT_FRAMES,
      clock: 'Drive the band, dance and clap loops from the music: frame = floor((beatsSinceDownbeat mod beatsPerLoop) x framesPerBeat). frameMs (' + T.BEAT_MS + ') is the nearest whole millisecond to the beat\'s quarter (' + (60000 / T.TUNABLES.tempo.bpm / T.TUNABLES.tempo.framesPerBeat).toFixed(3) + ' ms); played by ms alone the loop drifts ' + ((60000 / T.TUNABLES.tempo.bpm * 6 - T.BEAT_MS * T.BEAT_FRAMES)).toFixed(1) + ' ms a loop.' });
  const tav = table(T), hold = table(TH);
  texts[INDEX] = JSON.stringify(Object.assign({}, head, {
    tempo,
    room: T.TUNABLES.room, door: T.TUNABLES.door, bar: { customer: T.TUNABLES.barSide, keeper: T.TUNABLES.keeper }, seat: { sitIdleSeatZ: T.TUNABLES.room.sitSeat, liftFor: T.TUNABLES.room.seats.map((z) => ({ seatZ: z, lift_m: +(z - T.TUNABLES.room.sitSeat).toFixed(3), lift_px: Math.round((z - T.TUNABLES.room.sitSeat) * C.PX) })) },
    bodies: { core: CORE, exclusions: tav.exclusions }, props: { file: rel(PROPS), version: TP.VERSION, pieces: TP.ORDER, dims: TP.DIMS, anchors: Object.fromEntries(TP.ORDER.map((v) => [v, TP.held.anchors(v)])) },
    clips: tav.clips })) + '\n';
  texts[HINDEX] = JSON.stringify(Object.assign({}, hhead, {
    tempo,
    hold: { offset_m: HOLD.offset_m, mirroredOffset_m: HOLD.mirroredOffset_m, frame: 'the follow\'s pivot from the lead\'s in the lead\'s own frame (x right, y ahead), metres; the follow faces the other way',
      made: HOLD.made, sides: HOLD.sides, joinedHands: HOLD.joined,
      place: 'the lead on his spot facing leadFacing_deg, the follow on hers facing followFacing_deg; her spot is the lead\'s plus world (x east, y north at the ground\'s depth scale, the units OffsetFromStation is in), which is px on the screen (x right, y down) and ground_m on the floor (east, north). front: the dancer whose sprite draws over the other\'s on every frame (the southern one: a sort by spot does it)',
      timing: 'danceHoldIn*: one bar (' + HOLD.BAR_FRAMES + ' frames at frameMs); start it on loop frame ' + HOLD.BAR_FRAMES + ' (the second bar\'s downbeat) so its frame k plays on loop frame ' + HOLD.BAR_FRAMES + ' + k and the loop takes over on its frame 0 at the next downbeat (the step-in\'s last frame is the loop\'s frame 0). danceHoldOut*: one bar, started on loop frame 0 in place of the loop; it ends on idle f0. Both partners start together.' },
    bodies: { core: CORE, exclusions: hold.exclusions },
    clips: hold.clips })) + '\n';
  let off = 0;
  for (const [f, t] of Object.entries(texts)) { if (WRITE) { fs.mkdirSync(path.dirname(f), { recursive: true }); fs.writeFileSync(f, t); } if (!fs.existsSync(f) || read(f) !== t) off++; }
  const kb = Object.values(texts).reduce((s, t) => s + t.length, 0) / 1024;
  ok('sidecar', off === 0, Object.keys(texts).length + ' files in ' + rel(GAME) + ' (' + kb.toFixed(0) + ' KB); off: ' + off);
}

// ---- the proof sheets ----------------------------------------------------------------------------------------------
function pngBytes(img) { return Buffer.from(KITJS.pngBytes(img.W, img.H, zlib.deflateSync(Buffer.from(KITJS.scanlines(img.W, img.H, img.rgba)), { level: 9 }))); }
const mk = (W, H) => { const o = new Uint8Array(W * H * 4); for (let i = 0; i < W * H; i++) { o[i * 4] = SHEET_BG[0]; o[i * 4 + 1] = SHEET_BG[1]; o[i * 4 + 2] = SHEET_BG[2]; o[i * 4 + 3] = 255; } return { W, H, rgba: o }; };
const scale = (img, s) => { const o = mk(img.W * s, img.H * s); for (let y = 0; y < o.H; y++) for (let x = 0; x < o.W; x++) { const a = ((y / s | 0) * img.W + (x / s | 0)) * 4, d = (y * o.W + x) * 4; o.rgba[d] = img.rgba[a]; o.rgba[d + 1] = img.rgba[a + 1]; o.rgba[d + 2] = img.rgba[a + 2]; } return o; };
function cellOf(n, k, b, d) { const B = C.buildOf(b), S = C.evalClip(n, C.uOf(n, k), B), P = C.pinsOf(S); return paintWithProps(S, B, P, d); }
/* a sheet: cells, cropped to the box every cell's pixels share (so the sheets stay small), on the grey ground */
function boxOf(rows) { let W = 0, H = 0; for (const row of rows) for (const R of row) if (R) { W = Math.max(W, R.W); H = Math.max(H, R.H); }
  let x0 = W, x1 = -1, y0 = H, y1 = -1;
  for (const row of rows) for (const R of row) if (R) for (let y = 0; y < R.H; y++) for (let x = 0; x < R.W; x++) if (R.rgba[(y * R.W + x) * 4 + 3]) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
  return { x0: Math.max(0, x0 - 2), y0: Math.max(0, y0 - 2), x1: Math.min(W - 1, x1 + 2), y1: Math.min(H - 1, y1 + 2) }; }
function sheetOf(rows, box) { const { x0, y0, x1, y1 } = box || boxOf(rows);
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
const SHEETS = {};
if (!QUICK) {
  for (const n of CLIPS) { const a = C.ANIMS[n], rows = [];
    for (const b of SHEET_BUILDS) for (const d of SHEET_DIRS) rows.push(fitsOf(n, b) ? [...Array(a.frames).keys()].map((k) => cellOf(n, k, b, d)) : []);
    const img = sheetOf(rows); SHEETS[path.join(PREV, 'characterIsoRig12.tavern.' + n + '.1x.png')] = pngBytes(img); SHEETS[path.join(PREV, 'characterIsoRig12.tavern.' + n + '.4x.png')] = pngBytes(scale(img, BIG)); }
  for (const [g, names] of Object.entries(T.groups)) {
    /* every clip of the group side by side at its own frame time; a one-shot plays once and holds its last frame; one GIF frame per change */
    const dur = Math.max(...names.map((n) => C.ANIMS[n].frames * C.ANIMS[n].ms)), cuts = new Set([0]);
    for (const n of names) { const a = C.ANIMS[n]; for (let t = a.ms; t < dur; t += a.ms) if (!a.oneShot || t < a.frames * a.ms) cuts.add(t); }
    const ts = [...cuts].sort((x, y) => x - y), cache = {}, kOf = (n, t) => { const a = C.ANIMS[n], k = Math.floor(t / a.ms + 1e-9); return a.oneShot ? Math.min(k, a.frames - 1) : k % a.frames; };
    const cell = (n, k) => cache[n + k] || (cache[n + k] = cellOf(n, k, GIF_BUILD, GIF_DIR));
    const frames = ts.map((t) => scale(sheetOf([names.map((n) => cell(n, kOf(n, t)))]), GIF_SCALE)), delays = ts.map((t, i) => Math.round((i + 1 < ts.length ? ts[i + 1] : dur) / 10) - Math.round(t / 10));
    SHEETS[path.join(PREV, 'characterIsoRig12.tavern.' + g + '.gif')] = gifBytes(frames, delays); }
  /* the closed hold's couples as the game draws them: the two sprites on their spots (the follow's whole pixels from the lead's), the southern one
     over the other; rows the step-in, the loop and the step-out, 1x and PAIR_SCALE x; and a GIF (the step-in, the loop twice, the step-out) */
  for (const pr of PAIRS) { const m = HOLD.made[pr.side], dir = Math.round(m.leadFacing_deg / 45) % 8, fdir = (dir + 4) % 8, dx = Math.round(m.px[0]), dy = Math.round(m.px[1]), cl = HOLD.sides[pr.side];
    const W2 = C.W + Math.abs(dx), H2 = C.H + Math.abs(dy), lx = Math.max(0, -dx), ly = Math.max(0, -dy);
    const two = (lc, fc, k) => { const a = cellOf(lc, k, pr.lead, dir), b = cellOf(fc, k, pr.follow, fdir), img = { W: W2, H: H2, rgba: new Uint8Array(W2 * H2 * 4) };
      const put = (R, x0, y0) => { for (let y = 0; y < R.H; y++) for (let x = 0; x < R.W; x++) { const q = (y * R.W + x) * 4; if (!R.rgba[q + 3]) continue; const d = ((y + y0) * W2 + x + x0) * 4;
        img.rgba[d] = R.rgba[q]; img.rgba[d + 1] = R.rgba[q + 1]; img.rgba[d + 2] = R.rgba[q + 2]; img.rgba[d + 3] = 255; } };
      if (m.front === 'follow') { put(a, lx, ly); put(b, lx + dx, ly + dy); } else { put(b, lx + dx, ly + dy); put(a, lx, ly); } return img; };
    const strip = (i) => [...Array(C.ANIMS[cl[i]].frames).keys()].map((k) => two(cl[i], cl[i + 1], k)), rows = [strip(2), strip(0), strip(4)], box = boxOf(rows);
    const name = 'characterIsoRig12.tavern.pair.' + (pr.side === 'normal' ? 'danceHold' : 'danceHoldMirrored') + '.' + pr.lead + '-' + pr.follow + '.' + C.order[dir], img = sheetOf(rows, box);
    SHEETS[path.join(PREV, name + '.1x.png')] = pngBytes(img); SHEETS[path.join(PREV, name + '.' + PAIR_SCALE + 'x.png')] = pngBytes(scale(img, PAIR_SCALE));
    const seq = rows[0].concat(rows[1], rows[1], rows[2]), ms = C.ANIMS[cl[0]].ms;
    SHEETS[path.join(PREV, name + '.gif')] = gifBytes(seq.map((R) => scale(sheetOf([[R]], box), PAIR_SCALE)), seq.map((_, i) => Math.round((i + 1) * ms / 10) - Math.round(i * ms / 10))); }
  let off = 0;
  for (const [f, bytes] of Object.entries(SHEETS)) { if (WRITE) { fs.mkdirSync(path.dirname(f), { recursive: true }); fs.writeFileSync(f, bytes); } if (!fs.existsSync(f) || Buffer.compare(fs.readFileSync(f), bytes) !== 0) off++; }
  const mb = Object.values(SHEETS).reduce((s, b) => s + b.length, 0) / 1048576;
  ok('sheet', off === 0, Object.keys(SHEETS).length + ' files in ' + rel(PREV) + ' (' + mb.toFixed(1) + ' MB): per clip rows ' + SHEET_BUILDS.join(', ') + ' x ' + SHEET_DIRS.map((d) => C.order[d]).join(' ') +
    ', one column per frame, 1x and ' + BIG + 'x; per group a GIF (' + GIF_BUILD + ' at ' + C.order[GIF_DIR] + ', ' + GIF_SCALE + 'x); per couple in hold a pair strip, 1x and ' + PAIR_SCALE + 'x, and a GIF; off: ' + off);
}

// ---- the kit's own checksums ---------------------------------------------------------------------------------------
{
  const walk = (d) => fs.existsSync(d) ? fs.readdirSync(d, { withFileTypes: true }).flatMap((e) => e.isDirectory() ? walk(path.join(d, e.name)) : [path.join(d, e.name)]) : [];
  const files = walk(KIT).filter((f) => path.basename(f) !== 'SHA256SUMS.txt').sort();
  const sums = files.map((f) => sha(f) + '  ' + path.relative(KIT, f).split(path.sep).join('/')).join('\n') + '\n', at = path.join(KIT, 'SHA256SUMS.txt');
  if (WRITE && !QUICK) fs.writeFileSync(at, sums);
  ok('sums', QUICK || (fs.existsSync(at) && read(at) === sums), rel(at) + (QUICK ? ' (not with --quick)' : ' (' + files.length + ' files)'));
}
console.log(fails ? fails + ' gate(s) failed' : 'all gates pass' + (QUICK ? ' (the Fisher only: run without --quick for every core body)' : ''));
process.exit(fails ? 1 : 0);
