'use strict';
/* check.cjs: the gates, the sidecars and the sheets of the stage and kitchen clips for rig 12. Node 18+, built-ins only.
     node docs/art/rigs/character/rig12-tavern-stage-clips/tools/check.cjs           every gate, on the eight adult and elder core bodies (and that the two children are left off)
     node docs/art/rigs/character/rig12-tavern-stage-clips/tools/check.cjs --quick   the same gates on the Fisher alone, no sheets
     node docs/art/rigs/character/rig12-tavern-stage-clips/tools/check.cjs --write   also rewrite the sidecars, the sheets and SHA256SUMS.txt
   The gates are the tavern clips kit's own (rig12-tavern-clips/tools/check.cjs), with the same tolerances:
     order      loaded without the tavern add-on, or after the poses, the add-on refuses to install
     tables     the 3 clips are in the rig's tables, mount free; nothing else is added beyond the tavern add-on's 38
     untouched  every rig 12 clip AND every tavern clip exports byte for byte the same with and without this add-on, on every body;
                tavernProps.js and the tavern add-on are byte for byte main's (their sha256 is in the sidecars)
     props      the sizes the poses use agree with tavernStageProps.js; no prop has a keyline; every piece drawn is one its clip names
     retone     the lighter whistle and bodhran have tavernProps.js's faces (point for point), sizes and anchors; the whistle's ramp is
                tp_tin moved up one step; the bodhran's skin is lighter than tp_skin on every step and its back shows skin, not varnish
     bodies     every clip poses on every body it is made for; a clip is left off only by age, for the reason given
     loops      frame u = 1 is frame 0 (skinned vertices within rig 12's 1 um gate, the face, every prop); the beat pins are right
     ends       tasteSpoon's first and last frames are stirPot's frame 0 (same gate), with the spoon in the same hand, place and attitude
     plucks     playBass's right hand is on the string on the first frame of beats 1 and 4 and on no other frame; the bass never moves
     planted    a planted foot moves at most 2 mm between frames
     reach      every targeted palm is within a pixel (31 mm) of its target on every frame; no limb is shorter of its target than in idle by more than 2 mm
     travel     the largest single-frame move is within rig 12's travel gate
     cell       the figure stays in the 80 x 104 cell at every direction on every frame, and no prop is cut by the cell's edge
     materials  the body's tone slots plus the props one frame draws stay within 32
     rigChecks  rig 12's own checks pass with both add-ons loaded (timing aside: it compares the clip table with its frozen list)
     sidecar, sheet, sums   the files are what the rig makes now (sheet and sums not with --quick)
   The sheets draw the range's top and the pot as plain blocks under the cooking clips, for the reviewer only: they are furniture
   (tavern-stage-and-kitchen-kit), not part of a clip. */
const vm = require('vm'), fs = require('fs'), path = require('path'), zlib = require('zlib'), crypto = require('crypto');
const KIT = path.resolve(__dirname, '..'), CHAR = path.resolve(KIT, '..'), REPO = path.resolve(CHAR, '../../../..');
const R12 = path.join(CHAR, 'rig12', 'Art'), TKIT = path.join(CHAR, 'rig12-tavern-clips');
const RIG = path.join(R12, 'characterIsoRig12.js'), POSES = path.join(R12, 'characterIsoRig12.poses.js'), CHECKS = path.join(R12, 'characterIsoRig12.checks.js');
const TAV = path.join(TKIT, 'Art', 'characterIsoRig12.tavern.js'), TPROPS = path.join(TKIT, 'Art', 'tavernProps.js');
const STG = path.join(KIT, 'Art', 'characterIsoRig12.tavernStage.js'), PROPS = path.join(KIT, 'Art', 'tavernStageProps.js');
const KITJS = require(path.join(CHAR, 'rig12', 'tools', 'kit.js'));
const GAME = path.join(KIT, 'gameplay'), PREV = path.join(KIT, 'previews');
const WRITE = process.argv.includes('--write'), QUICK = process.argv.includes('--quick');
// the checker's own tolerances and the sheets' layout (the clips' numbers live in the add-on's TUNABLES)
const FOOT_SLIDE_M = 0.002, IK_SLACK_M = 0.002, SLOTS = 32, GROUND_M = 0.0005, SHEET_BG = [128, 128, 128], MAX_SIDE = 4000;
const SHEET_BUILDS = ['fisher', 'nan'], SHEET_DIRS = [4, 3, 5, 1, 7, 0], GIF_BUILD = 'fisher', GIF_SCALE = 3;
/* the facing the game shows each clip from (the band faces the room, south; the keeper faces the range on the north wall), then a three-quarter one */
const STRIP_DIRS = { playBass: [4, 3], stirPot: [0, 1], tasteSpoon: [0, 1] }, STRIP_SCALE = 4, STRIP_COLS = 12;
/* tavernProps.js and the tavern add-on as main has them: this kit must not change a byte of either */
const PINNED = { [TAV]: null, [TPROPS]: null };

const read = (f) => fs.readFileSync(f, 'utf8');
const sha = (f) => crypto.createHash('sha256').update(fs.readFileSync(f)).digest('hex');
const rel = (f) => path.relative(REPO, f).split(path.sep).join('/');
function load(files) { const ctx = vm.createContext({ console }); for (const f of files) vm.runInContext(read(f), ctx, { filename: f }); return ctx; }
let fails = 0; const ok = (name, cond, msg) => { console.log((cond ? 'PASS ' : 'FAIL ') + name.padEnd(10) + (msg ? ' ' + msg : '')); if (!cond) fails++; };
const note = (msg) => console.log('     ' + msg);

const A = load([RIG, TAV, STG, POSES, CHECKS, TPROPS, PROPS]), C = A.CharacterIso12, T = C.TAVERN_STAGE, TP = A.TavernStageProps, TP0 = A.TavernProps;
const REF = load([RIG, TAV, POSES]), C0 = REF.CharacterIso12;
const CORE = ['fisher', 'skipper', 'hand', 'deckboss', 'cutter', 'packer', 'nan', 'ginny', 'boy', 'girl'];
const BUILDS = QUICK ? ['fisher'] : CORE;
const GATE = C.TOL ? C.TOL.gate_m : 1e-6, sk = C.checkHelpers.skin, maxDelta = C.checkHelpers.maxDelta, PX_M = 1 / C.PX;
const CLIPS = T.clips, r4 = (v) => v.map((x) => +x.toFixed(4)), round = (o) => JSON.parse(JSON.stringify(o, (k, v) => typeof v === 'number' ? +v.toFixed(5) : v));
const fkp = (W, p) => { const R = W.R; return [W.p[0] + R[0] * p[0] + R[1] * p[1] + R[2] * p[2], W.p[1] + R[3] * p[0] + R[4] * p[1] + R[5] * p[2], W.p[2] + R[6] * p[0] + R[7] * p[1] + R[8] * p[2]]; };
const lum = (c) => { const v = [1, 3, 5].map((i) => parseInt(c.slice(i, i + 2), 16)); return 0.2126 * v[0] + 0.7152 * v[1] + 0.0722 * v[2]; };

// ---- order --------------------------------------------------------------------------------------------------------
{ const throws = (files, re) => { try { load(files); } catch (e) { return re.test(String(e && e.message)); } return false; };
  ok('order', throws([RIG, STG, POSES], /tavern\.js first/) && throws([RIG, TAV, POSES, STG], /BEFORE/), 'rig, tavern, tavernStage, poses; without the tavern add-on it throws; after the poses it throws'); }

// ---- tables -------------------------------------------------------------------------------------------------------
{
  const names = C.clipNames(), bad = [];
  for (const n of CLIPS) { const a = C.ANIMS[n], c = T.CLIPS[n]; if (names.indexOf(n) < 0 || !a || a.frames !== c.frames || a.ms !== c.ms || !!a.oneShot !== !!c.oneShot || a.settle || C.ANIM_MOUNT[n] !== 'free') bad.push(n); }
  const extra = Object.keys(C.ANIMS).filter((n) => !C0.ANIMS[n]), mine = new Set(CLIPS), onlyMine = extra.every((n) => mine.has(n)) && extra.length === mine.size;
  let drift = 0; for (const n of Object.keys(C0.ANIMS)) if (JSON.stringify(C.ANIMS[n]) !== JSON.stringify(C0.ANIMS[n]) || C.ANIM_MOUNT[n] !== C0.ANIM_MOUNT[n]) drift++;
  ok('tables', bad.length === 0 && drift === 0 && onlyMine && C.TAVERN.clips.length === 38, CLIPS.length + ' clips, mount free; entries of rig 12 and the tavern add-on changed: ' + drift + '; additions: ' + extra.length + '; the tavern add-on still has ' + C.TAVERN.clips.length + (bad.length ? '; bad: ' + bad.join(' ') : ''));
}

// ---- untouched ----------------------------------------------------------------------------------------------------
{
  let diff = 0, n = 0; const where = [];
  for (const b of BUILDS) for (const name of C0.clipNames()) { if (C0.TAVERN.CLIPS[name] && !C0.TAVERN.fits(name, b)) continue; n++; if (JSON.stringify(C.clip(name, b)) !== JSON.stringify(C0.clip(name, b))) { diff++; where.push(b + ':' + name); } }
  let px = 0; for (let d = 0; d < 8; d++) { const a = C.render({ build: 'fisher', clip: 'idle', frame: 0, dir: d }).rgba, b = C0.render({ build: 'fisher', clip: 'idle', frame: 0, dir: d }).rgba;
    for (let i = 0; i < a.length; i++) if (a[i] !== b[i]) { px++; break; } }
  /* the two files this kit stands beside are main's, byte for byte */
  let moved = []; try { const cp = require('child_process'); for (const f of Object.keys(PINNED)) { const blob = cp.execFileSync('git', ['-C', REPO, 'show', 'origin/main:' + rel(f)], { maxBuffer: 1 << 26 }); if (Buffer.compare(blob, fs.readFileSync(f)) !== 0) moved.push(rel(f)); } } catch (e) { moved = null; }
  ok('untouched', diff === 0 && px === 0 && !(moved && moved.length), n + ' clip exports of rig 12 and the tavern add-on compared (' + BUILDS.length + ' builds), ' + diff + ' differ; idle f0 renders differing: ' + px + (where.length ? ' (' + where.slice(0, 4).join(', ') + ')' : '') +
    '; tavern.js and tavernProps.js against origin/main: ' + (moved === null ? 'not compared (no git here)' : moved.length ? 'CHANGED ' + moved.join(', ') : 'the same bytes'));
}

// ---- props --------------------------------------------------------------------------------------------------------
{
  const P = T.TUNABLES.props, an = (v) => TP.held.anchors(v), off = [];
  const pairs = [['bass.pin', P.bass.pin, an('upright_bass').pin], ['bass.pluck', P.bass.pluck, an('upright_bass').pluck], ['bass.top', P.bass.top, an('upright_bass').top[2]], ['spoon.bowl', P.spoon.bowl, an('spoon').bowl[1]]];
  for (const [k, a, b] of pairs) if (JSON.stringify(a) !== JSON.stringify(b)) off.push(k);
  const missing = []; for (const n of CLIPS) for (const v of T.CLIPS[n].props) if (!TP.has(v)) missing.push(n + ':' + v);
  const keyed = TP.ORDER.filter((v) => TP.held.keyline(v) !== false), mats = TP.ORDER.filter((v) => TP.held.faces(v).some((f) => !TP.MATS[f.mat]));
  const flat = TP.ORDER.filter((v) => TP.held.lines(v).lines.length);
  ok('props', !off.length && !missing.length && !keyed.length && !mats.length && !flat.length, TP.ORDER.length + ' pieces (tavernStageProps.js ' + TP.VERSION + '): ' + TP.ORDER.join(', ') + '; sizes off: ' + (off.join(' ') || 'none') +
    '; unknown pieces: ' + (missing.join(' ') || 'none') + '; keylined: ' + (keyed.join(' ') || 'none') + '; drawn lines: ' + (flat.join(' ') || 'none') + '; faces without a material: ' + (mats.join(' ') || 'none'));
}

// ---- retone -------------------------------------------------------------------------------------------------------
{
  const geo = (H, v) => JSON.stringify(H.held.faces(v).map((f) => f.v.map((p) => p.map((x) => +x.toFixed(6))))), bad = [];
  for (const v of ['whistle', 'bodhran']) { if (geo(TP, v) !== geo(TP0, v)) bad.push(v + ' faces'); if (JSON.stringify(TP.held.anchors(v)) !== JSON.stringify(TP0.held.anchors(v))) bad.push(v + ' anchors'); if (JSON.stringify(TP.DIMS[v]) !== JSON.stringify(TP0.DIMS[v])) bad.push(v + ' sizes'); }
  const tin0 = TP0.MATS.tp_tin.ramp, tin = TP.MATS.ts_tin.ramp, up = tin0.slice(1).every((c, i) => c === tin[i]) && lum(tin[4]) > lum(tin0[4]); if (!up) bad.push('ts_tin is not tp_tin one step up');
  const s0 = TP0.MATS.tp_skin.ramp, s1 = TP.MATS.ts_skin.ramp, paler = s1.every((c, i) => lum(c) > lum(s0[i])); if (!paler) bad.push('ts_skin is not paler than tp_skin');
  const back = TP.held.faces('bodhran').filter((f) => f.mat === 'ts_skinin').length, back0 = TP0.held.faces('bodhran').filter((f) => f.mat === 'tp_skin').length;
  if (back !== 1 || back0 !== 1) bad.push('bodhran back');
  ok('retone', !bad.length, 'whistle and bodhran: tavernProps.js\'s faces, sizes and anchors' + (bad.length ? '; off: ' + bad.join(', ') : '') + '; tin ' + tin0[2] + ' to ' + tin[2] + ' (mid tone, luminance ' + lum(tin0[2]).toFixed(0) + ' to ' + lum(tin[2]).toFixed(0) +
    '); skin ' + s0[2] + ' to ' + s1[2] + ' (' + lum(s0[2]).toFixed(0) + ' to ' + lum(s1[2]).toFixed(0) + '), held to its top three tones, and the back shows skin');
}

// ---- per build: every frame of every clip, once ---------------------------------------------------------------------
const CLOTH = { skirt: 1, apron: 1 }, partsOf = (B) => { const p = []; for (const f of B.mesh.faces) for (const v of f.v) p.push(f.part); return p; };
function groundPts(S, B, s) { const W = S.W[B.sk.ix['foot_' + s]], fk = B.D.footK || 1, h = B.D.ankle;
  return [[0, -0.083 * fk, -h], [0, 0.178 * fk, -h]].map((o) => fkp(W, o)); }
/* review-only blocks: the range's top (a slab) and the pot on it (an eight-sided block with its chowder), where the clip takes them to be */
const REVIEW_MATS = { rv_iron: { ramp: ['#34302b', '#3f3a34', '#4b453e', '#59524a', '#696158'], gain: 2.4, bias: 1.8, lo: 1, hi: 4, off: 0 }, rv_enamel: { ramp: ['#b4b6aa', '#cccdc2', '#dfe0d6', '#edeee6', '#f7f8f2'], gain: 2.4, bias: 1.8, lo: 1, hi: 4, off: 0 },
  rv_chowder: { ramp: ['#c8b07a', '#dac694', '#e8d8ae', '#f1e6c6', '#f8f1dc'], gain: 2.4, bias: 1.8, lo: 2, hi: 4, off: 0 } };
function reviewFaces(surface) { const F = [], rg = surface && surface.range; if (!rg) return F; const f = (mat, v) => F.push({ v, mat, b: 0, db: 0, part: 'prop', group: null });
  const x0 = rg.pot.at[0] - 0.37, x1 = rg.pot.at[0] + 0.83 - 0.37 - 0.0, y0 = rg.edge, y1 = rg.edge + 0.6, z0 = rg.topZ - 0.05, z1 = rg.topZ;   // a 0.83 m length of the 1.2 m range's top, so the cell holds it
  f('rv_iron', [[x0, y0, z1], [x1, y0, z1], [x1, y1, z1], [x0, y1, z1]]); f('rv_iron', [[x0, y0, z0], [x1, y0, z0], [x1, y0, z1], [x0, y0, z1]].reverse()); f('rv_iron', [[x0, y1, z0], [x1, y1, z0], [x1, y1, z1], [x0, y1, z1]]);
  f('rv_iron', [[x0, y0, z0], [x0, y1, z0], [x0, y1, z1], [x0, y0, z1]]); f('rv_iron', [[x1, y0, z0], [x1, y1, z0], [x1, y1, z1], [x1, y0, z1]].reverse());
  const n = 8, c = rg.pot.at, r = rg.pot.r, zb = rg.topZ, zt = c[2], ring = (rr, z) => [...Array(n).keys()].map((i) => { const a = (i + 0.5) * 2 * Math.PI / n; return [c[0] + rr * Math.sin(a), c[1] + rr * Math.cos(a), z]; });
  const Ab = ring(r, zb), At = ring(r, zt); for (let i = 0; i < n; i++) { const j = (i + 1) % n; f('rv_enamel', [Ab[i], Ab[j], At[j], At[i]].reverse()); }
  f('rv_enamel', At.slice().reverse()); f('rv_chowder', ring(r - 0.035, zt + 0.001).reverse());
  return F; }
const WIND = (faces, centre) => { for (const f of faces) { let x = 0, y = 0, z = 0; for (let i = 0; i < f.v.length; i++) { const a = f.v[i], c = f.v[(i + 1) % f.v.length]; x += (a[1] - c[1]) * (a[2] + c[2]); y += (a[2] - c[2]) * (a[0] + c[0]); z += (a[0] - c[0]) * (a[1] + c[1]); }
  const m = f.v.reduce((s, p) => [s[0] + p[0] / f.v.length, s[1] + p[1] / f.v.length, s[2] + p[2] / f.v.length], [0, 0, 0]); if (x * (m[0] - centre[0]) + y * (m[1] - centre[1]) + z * (m[2] - centre[2]) < 0) f.v.reverse(); } return faces; };
/* a frame painted with its props; propsFile picks whose pieces are drawn (the tavern kit's own, for the before-and-after of the two lighter pieces) */
function paintWithProps(S, B, P, dir, o) { o = o || {}; const src = o.props || TP, cam = C.camOf({ dir }), faces = C.posed(S, B), nFig = faces.length, mats = Object.assign({}, B.mats, TP0.MATS, TP.MATS, REVIEW_MATS);
  for (const pr of ((P.tavern && P.tavern.props) || [])) for (const f of (src.has(pr.piece) ? src : TP0).placed(pr.piece, pr.R, pr.p)) faces.push(f);
  if (o.review !== false && P.tavern && P.tavern.surface && P.tavern.surface.range) { const rg = P.tavern.surface.range, slab = reviewFaces(P.tavern.surface);
    WIND(slab.slice(0, 5), [rg.pot.at[0], rg.edge + 0.3, rg.topZ - 0.025]); WIND(slab.slice(5), [rg.pot.at[0], rg.pot.at[1], rg.topZ + 0.1]); for (const f of slab) faces.push(f); }
  const hq = C.proj(fkp(S.W[B.sk.ix.head], B.D.headMid), cam), snap = [Math.round(hq.sx - 0.5) + 0.5 - hq.sx, Math.round(hq.sy - 0.5) + 0.5 - hq.sy];
  const R = C.paint(faces, cam, mats, { snap }); R.nFig = nFig; return R; }
const G = { bodies: [], loops: { worst: 0, at: '', faces: 0, props: 0, beat: 0 }, ends: { worst: 0, at: '', faces: 0, props: 0 }, planted: { worst: 0, at: '', over: 0 },
  reach: { worst: 0, at: '', over: 0, ik: 0, ikAt: '', ikOver: 0 }, travel: { over: 0, rows: [] }, cell: { spare: 99, at: '', out: 0, propOut: [] }, materials: { over: 0, rows: [] },
  surface: 0, drawn: [], plucks: { bad: [], moved: 0 } };
const sidecars = {}, BASE_ERR = {}, errOf = (S) => S.err || {};
const propKey = (P, withHeld) => JSON.stringify(P.tavern.props.map((x) => Object.assign({ piece: x.piece, hand: x.hand, p: r4(x.p), R: x.R.map((v) => +v.toFixed(4)) }, withHeld ? { held: x.held } : {})));
for (const b of BUILDS) {
  const B = C.buildOf(b), kk = C.kOf(B.D), travelGate = 0.35 * Math.max(1, kk.a, kk.l, kk.x), parts = partsOf(B), age = B.b.age;
  const bodySlots = KITJS.materialsOf(C, b, SLOTS).slots;
  BASE_ERR[b] = errOf(C.evalClip('idle', 0, B));
  const side = { build: b, age, bodySlots, clips: {} };
  let worstMove = 0, moveAt = '', worstSlots = bodySlots;
  for (const n of CLIPS) {
    const c = T.CLIPS[n], a = C.ANIMS[n];
    if (!T.fits(n, b)) { const why = T.TUNABLES.notFor[c.notFor]; G.bodies.push({ b, n, ok: why.ages.indexOf(age) >= 0, why: c.notFor }); continue; }
    const fr = [];
    for (let k = 0; k < a.frames; k++) { const u = C.uOf(n, k), S = C.evalClip(n, u, B), P = C.pinsOf(S); fr.push({ S, P, V: sk(B, S.W) }); }
    for (let k = 0; k < fr.length; k++) { const { S, P, V } = fr[k], t = P.tavern;
      for (const [s, m] of Object.entries(t.miss_m || {})) { if (m > G.reach.worst) { G.reach.worst = m; G.reach.at = b + ' ' + n + ' f' + k + ' ' + s; } if (m > PX_M) G.reach.over++; }
      for (const [kk2, v] of Object.entries(errOf(S))) { const ex = v - (BASE_ERR[b][kk2] || 0); if (ex > G.reach.ik) { G.reach.ik = ex; G.reach.ikAt = b + ' ' + n + ' f' + k + ' ' + kk2; } if (ex > IK_SLACK_M) G.reach.ikOver++; }
      for (const pr of t.props) if (c.props.indexOf(pr.piece) < 0) G.drawn.push(n + ':' + pr.piece);
      if (JSON.stringify(t.surface || null) !== JSON.stringify(fr[0].P.tavern.surface || null)) G.surface++;
      if (k) { const q = fr[k - 1];
        for (const s of ['L', 'R']) if (S.I.plant[s] && q.S.I.plant[s]) { const g = groundPts(S, B, s), h = groundPts(q.S, B, s);
          g.forEach((p, j) => { const o = h[j]; if (p[2] < GROUND_M && o[2] < GROUND_M) { const d = Math.hypot(p[0] - o[0], p[1] - o[1]); if (d > G.planted.worst) { G.planted.worst = d; G.planted.at = b + ' ' + n + ' f' + (k - 1) + '-' + k + ' ' + s; } if (d > FOOT_SLIDE_M) G.planted.over++; } }); }
        let m = 0; for (let i = 0; i < V.length; i++) if (!CLOTH[parts[i]]) m = Math.max(m, Math.hypot(V[i][0] - q.V[i][0], V[i][1] - q.V[i][1], V[i][2] - q.V[i][2]));
        if (m > worstMove) { worstMove = m; moveAt = n + ' f' + (k - 1) + '-' + k; } } }
    // loops and beats
    if (!c.oneShot) { const S1 = C.evalClip(n, 1, B), P1 = C.pinsOf(S1), d = maxDelta(sk(B, S1.W), fr[0].V);
      if (d > G.loops.worst) { G.loops.worst = d; G.loops.at = b + ' ' + n; } if (JSON.stringify(S1.I.face) !== JSON.stringify(fr[0].S.I.face)) G.loops.faces++;
      if (propKey(P1) !== propKey(fr[0].P)) G.loops.props++; }
    if (c.beats) { const tp = T.TUNABLES.tempo; if (a.frames !== T.BEAT_FRAMES || a.ms !== T.BEAT_MS) G.loops.beat++;
      fr.forEach((f, k) => { const bt = f.P.tavern.beat; if (!bt || bt.beat !== Math.floor(k / tp.framesPerBeat) || Math.abs(bt.phase - (k % tp.framesPerBeat) / tp.framesPerBeat) > 1e-3 || bt.beatsPerLoop !== c.beats) G.loops.beat++; }); }
    // ends: a one-shot's first and last frames are its base clip's frame 0, the pieces with them
    if (c.oneShot) { const ref = (e) => { const m = /^(\w+) f0/.exec(e), S = C.evalClip(m[1], 0, B); return { V: sk(B, S.W), face: S.I.face, P: C.pinsOf(S) }; };
      const e0 = ref(c.ends[0]), e1 = ref(c.ends[1]), last = fr[fr.length - 1], d0 = maxDelta(fr[0].V, e0.V), d1 = maxDelta(last.V, e1.V);
      if (d0 > G.ends.worst) { G.ends.worst = d0; G.ends.at = b + ' ' + n + ' f0 vs ' + c.ends[0]; } if (d1 > G.ends.worst) { G.ends.worst = d1; G.ends.at = b + ' ' + n + ' f' + (fr.length - 1) + ' vs ' + c.ends[1]; }
      if (JSON.stringify(fr[0].S.I.face) !== JSON.stringify(e0.face) || JSON.stringify(last.S.I.face) !== JSON.stringify(e1.face)) G.ends.faces++;
      if (propKey(fr[0].P, true) !== propKey(e0.P, true) || propKey(last.P, true) !== propKey(e1.P, true)) G.ends.props++; }
    // plucks: the right hand on the string on the first frame of the beats the clip names, and only then; the bass still
    if (c.plucksOnBeats) { const tp = T.TUNABLES.tempo, want = c.plucksOnBeats.map((bt) => (bt - 1) * tp.framesPerBeat), got = fr.map((f, k) => f.P.tavern.contact.R ? k : -1).filter((k) => k >= 0);
      if (JSON.stringify(want) !== JSON.stringify(got)) G.plucks.bad.push(b + ' on frames ' + got.join(','));
      for (const f of fr) if (propKey(f.P) !== propKey(fr[0].P)) G.plucks.moved++; }
    // cell and materials
    if (!QUICK || b === 'fisher') for (let k = 0; k < fr.length; k++) { const { S, P } = fr[k];
      const used = new Set(); for (const pr of P.tavern.props) for (const f of TP.held.faces(pr.piece)) used.add(f.mat);
      if (bodySlots + used.size > worstSlots) worstSlots = bodySlots + used.size;
      for (let d = 0; d < 8; d++) { const R = paintWithProps(S, B, P, d, { review: false }); let x0 = R.W, x1 = -1, y0 = R.H, y1 = -1, pOut = false;
        for (let y = 0; y < R.H; y++) for (let x = 0; x < R.W; x++) { const f = R.face[y * R.W + x]; if (f < 0) continue; if (f >= R.nFig) { if (x === 0 || y === 0 || x === R.W - 1 || y === R.H - 1) pOut = true; continue; }
          if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
        const spare = Math.min(x0, R.W - 1 - x1, y0, R.H - 1 - y1); if (spare < G.cell.spare) { G.cell.spare = spare; G.cell.at = b + ' ' + n + ' f' + k + ' ' + C.order[d]; }
        if (spare < 0) G.cell.out++; if (pOut && G.cell.propOut.indexOf(n) < 0) G.cell.propOut.push(n); } }
    // the sidecar's clip
    const tav = fr.map((f, k) => { const t = Object.assign({}, f.P.tavern); delete t.surface;
      return round(Object.assign({ frame: k, u: +C.uOf(n, k).toFixed(6) }, t, { handL: r4(f.P.handL), handR: r4(f.P.handR) })); });
    const contactFrames = { L: [], R: [] }; tav.forEach((f) => { for (const s of ['L', 'R']) if (f.contact && f.contact[s]) contactFrames[s].push(f.frame); });
    side.clips[n] = { anim: n, group: c.group, base: c.base, loop: !c.oneShot, frameCount: a.frames, ms: a.ms, seconds: +(a.frames * a.ms / 1000).toFixed(3), beatsPerLoop: c.beats || null,
      props: c.props, ends: c.ends || null, handoff: fr[0].S.I.meta.handoff || null, surface: round(fr[0].P.tavern.surface || null), contactFrames, frames: tav };
  }
  if (worstMove > travelGate) G.travel.over++; G.travel.rows.push(b.padEnd(9) + worstMove.toFixed(3) + ' m (gate ' + travelGate.toFixed(3) + ', ' + moveAt + ')');
  if (worstSlots > SLOTS) G.materials.over++; G.materials.rows.push(b + ' ' + bodySlots + ' body + props = ' + worstSlots);
  sidecars[b] = side;
}
{ const ex = G.bodies.filter((x) => !x.ok), left = G.bodies.filter((x) => x.ok), per = {}; for (const x of left) (per[x.n] = per[x.n] || []).push(x.b);
  ok('bodies', ex.length === 0, BUILDS.length + ' bodies x ' + CLIPS.length + ' clips; left off by age: ' + (Object.keys(per).map((n) => n + ' (' + per[n].join(', ') + ')').join('; ') || 'none'));
  for (const k of Object.keys(T.TUNABLES.notFor)) note('notFor ' + k + ': ' + T.TUNABLES.notFor[k].why); }
ok('loops', G.loops.worst < GATE && !G.loops.faces && !G.loops.props && !G.loops.beat, 'worst wrap ' + G.loops.worst.toFixed(7) + ' m' + (G.loops.at ? ' (' + G.loops.at + ')' : '') + ', gate ' + GATE + '; faces off: ' + G.loops.faces + '; props off: ' + G.loops.props + '; beat pins off: ' + G.loops.beat);
ok('ends', G.ends.worst < GATE && !G.ends.faces && !G.ends.props, 'worst skinned vertex ' + G.ends.worst.toFixed(7) + ' m' + (G.ends.at ? ' (' + G.ends.at + ')' : '') + ', gate ' + GATE + '; faces off: ' + G.ends.faces + '; spoon off at a seam: ' + G.ends.props);
ok('plucks', !G.plucks.bad.length && !G.plucks.moved, 'playBass: the right hand is on the string on frames 0 and 12 only (beats 1 and 4)' + (G.plucks.bad.length ? '; off: ' + G.plucks.bad.slice(0, 3).join('; ') : '') + '; frames on which the bass moved: ' + G.plucks.moved);
ok('planted', !G.planted.over, 'worst planted-foot move ' + (G.planted.worst * 1000).toFixed(2) + ' mm' + (G.planted.at ? ' (' + G.planted.at + ')' : '') + ', gate ' + FOOT_SLIDE_M * 1000 + ' mm');
ok('reach', !G.reach.over && !G.reach.ikOver && !G.drawn.length && !G.surface, 'worst hand off its target ' + (G.reach.worst * 1000).toFixed(1) + ' mm (' + G.reach.at + '), gate one pixel ' + (PX_M * 1000).toFixed(1) +
  ' mm; worst limb short beyond idle ' + (G.reach.ik * 1000).toFixed(1) + ' mm' + (G.reach.ikAt ? ' (' + G.reach.ikAt + ')' : '') + ', gate ' + IK_SLACK_M * 1000 + ' mm; pieces drawn but not named: ' + G.drawn.length + '; surfaces that move: ' + G.surface);
ok('travel', !G.travel.over, 'largest single-frame move per body, against rig 12\'s travel gate'); G.travel.rows.forEach((r) => note(r));
ok('cell', G.cell.out === 0 && !G.cell.propOut.length, 'the figure\'s smallest margin in the ' + C.W + ' x ' + C.H + ' cell: ' + G.cell.spare + ' px (' + G.cell.at + ')' + (QUICK ? '' : ', every body') + '; props reaching the cell edge: ' + (G.cell.propOut.join(', ') || 'none'));
ok('materials', !G.materials.over, 'tone slots, body + the props one frame draws, limit ' + SLOTS + ': ' + G.materials.rows.join(', '));

// ---- rig 12's own checks, with both add-ons loaded ------------------------------------------------------------------
{ /* the seated tavern clips on a small body are reported by rig 12's contacts row, as its own sitIdle is (the tavern kit's checker passes them by that rule); this add-on has no seated clip, so here a contacts row may fail only on clips that are not this add-on's */
  const bad = []; let n = 0;
  for (const b of BUILDS) { const rows = C.runChecks(b); n += rows.length;
    for (const r of rows) { if (!r.gate || r.pass || r.id === 'timing') continue;
      if (r.id === 'contacts' && (r.rows || []).filter((x) => !x.ok).every((x) => !T.CLIPS[x.label])) continue;
      bad.push(b + ':' + r.id + ' ' + r.value); } }
  ok('rigChecks', bad.length === 0, BUILDS.length + ' builds, ' + n + ' rows, every gated check but timing' + (bad.length ? '; failing: ' + bad.join(', ') : ' passes for this add-on\'s clips')); }

// ---- sidecars ------------------------------------------------------------------------------------------------------
const SIDE = (b) => path.join(GAME, 'characterIsoRig12.' + b + '.tavernStage.gameplay.json'), INDEX = path.join(GAME, 'characterIsoRig12.tavernStage.clips.json');
{
  const head = { schema: 'character-gameplay-addon@1', rig: 'characterIsoRig12.js', revision: C.revision, addOn: 'characterIsoRig12.tavernStage.js', exportSymbol: 'CharacterIso12.TAVERN_STAGE', version: T.VERSION,
    derivedFromRigSha256: sha(STG), propsSha256: sha(PROPS), baseRigSha256: { [rel(RIG)]: sha(RIG), [rel(POSES)]: sha(POSES), [rel(TAV)]: sha(TAV) }, standsBeside: { [rel(TPROPS)]: sha(TPROPS) }, loadOrder: [rel(RIG), rel(TAV), rel(STG), rel(POSES)], units: 'metres',
    frame: { origin: 'the cell pivot on the ground under the figure', axes: '+x right, +y forward (facing), +z up', scale_px_per_m: C.PX, cell: [C.W, C.H], pivot: [C.pivot.x, C.pivot.y], elev_deg: C.ELEV, dirs: 8, order: C.order, dir0: 'facing +y (N); 45 deg steps clockwise' },
    authoring: 'Written by ' + rel(path.join(KIT, 'tools', 'check.cjs')) + ' --write from the add-on, the tavern add-on and rig 12 as loaded here. Do not hand-edit: re-generate.' };
  const texts = {}, made = BUILDS.filter((b) => Object.keys(sidecars[b].clips).length);
  for (const b of made) texts[SIDE(b)] = JSON.stringify(Object.assign({}, head, { build: b, age: sidecars[b].age, bodySlots: sidecars[b].bodySlots,
    perFrame: 'frames[k]: pins.tavern on frame k, in the tavern add-on\'s shape (props: the pieces drawn, { piece, hand, held, p, R } with p the grip point and R its attitude, 3 x 3 row-major, figure frame; the bass is a resting piece, hand null, standing on its endpin; contact: the hands on something; beat, pluck, bowl as the clip has them; miss_m: each targeted palm\'s distance from its target), and handL / handR, the solved palms',
    clips: sidecars[b].clips })) + '\n';
  const exclusions = {}; for (const n of CLIPS) { const c = T.CLIPS[n]; if (c.notFor) exclusions[n] = { ages: T.TUNABLES.notFor[c.notFor].ages, builds: CORE.filter((b) => !T.fits(n, b)), why: T.TUNABLES.notFor[c.notFor].why }; }
  const clips = {}; for (const n of CLIPS) { const c = T.CLIPS[n]; clips[n] = Object.assign({ loop: !c.oneShot, seconds: +(c.frames * c.ms / 1000).toFixed(3) }, c, { notFor: c.notFor ? exclusions[n] : null }); }
  const tp = T.TUNABLES.tempo;
  texts[INDEX] = JSON.stringify(Object.assign({}, head, {
    tempo: Object.assign({}, tp, { beatsPerLoop: T.BEAT_FRAMES / tp.framesPerBeat, frameMs: T.BEAT_MS, loopFrames: T.BEAT_FRAMES, clock: 'The tavern add-on\'s clock: drive playBass (and stirPot, if the kitchen is to keep the band\'s time) from the music: frame = floor((beatsSinceDownbeat mod beatsPerLoop) x framesPerBeat).' }),
    bass: T.TUNABLES.bass, cook: T.TUNABLES.cook, bodies: { core: CORE, exclusions },
    props: { file: rel(PROPS), version: TP.VERSION, pieces: TP.ORDER, dims: TP.DIMS, anchors: Object.fromEntries(TP.ORDER.map((v) => [v, TP.held.anchors(v)])), retoned: TP.RETONED,
      mats: Object.fromEntries(Object.entries(TP.MATS).map(([k, m]) => [k, m.ramp])) },
    clips })) + '\n';
  let off = 0;
  for (const [f, t] of Object.entries(texts)) { if (WRITE) { fs.mkdirSync(path.dirname(f), { recursive: true }); fs.writeFileSync(f, t); } if (!fs.existsSync(f) || read(f) !== t) off++; }
  const kb = Object.values(texts).reduce((s, t) => s + t.length, 0) / 1024;
  ok('sidecar', off === 0, Object.keys(texts).length + ' files in ' + rel(GAME) + ' (' + kb.toFixed(0) + ' KB); off: ' + off);
}

// ---- the proof sheets ----------------------------------------------------------------------------------------------
function pngBytes(img) { if (img.W > MAX_SIDE || img.H > MAX_SIDE) throw new Error('a sheet of ' + img.W + ' x ' + img.H + ' is over ' + MAX_SIDE + ' px on a side'); return Buffer.from(KITJS.pngBytes(img.W, img.H, zlib.deflateSync(Buffer.from(KITJS.scanlines(img.W, img.H, img.rgba)), { level: 9 }))); }
const mk = (W, H) => { const o = new Uint8Array(W * H * 4); for (let i = 0; i < W * H; i++) { o[i * 4] = SHEET_BG[0]; o[i * 4 + 1] = SHEET_BG[1]; o[i * 4 + 2] = SHEET_BG[2]; o[i * 4 + 3] = 255; } return { W, H, rgba: o }; };
const scale = (img, s) => { const o = mk(img.W * s, img.H * s); for (let y = 0; y < o.H; y++) for (let x = 0; x < o.W; x++) { const a = ((y / s | 0) * img.W + (x / s | 0)) * 4, d = (y * o.W + x) * 4; o.rgba[d] = img.rgba[a]; o.rgba[d + 1] = img.rgba[a + 1]; o.rgba[d + 2] = img.rgba[a + 2]; } return o; };
const CELLS = {};
function cellOf(n, k, b, d, o) { const key = [n, k, b, d, o && o.props === TP0 ? 'was' : ''].join(' '); if (CELLS[key]) return CELLS[key]; const B = C.buildOf(b), S = C.evalClip(n, C.uOf(n, k), B), P = C.pinsOf(S); return (CELLS[key] = paintWithProps(S, B, P, d, o)); }
/* a sheet: cells, cropped to the box every cell's pixels share (so the sheets stay small), on the grey ground */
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
const SHEETS = {};
if (!QUICK) {
  const P = (name) => path.join(PREV, 'characterIsoRig12.tavernStage.' + name), frames = (n) => [...Array(C.ANIMS[n].frames).keys()];
  for (const n of CLIPS) {
    /* the proof sheet: the Fisher then Nan, each at S, SE, SW, NE, NW and N; one column a frame */
    const rows = []; for (const b of SHEET_BUILDS) for (const d of SHEET_DIRS) rows.push(T.fits(n, b) ? frames(n).map((k) => cellOf(n, k, b, d)) : []);
    const img = sheetOf(rows); SHEETS[P(n + '.1x.png')] = pngBytes(img); SHEETS[P(n + '.2x.png')] = pngBytes(scale(img, 2));
    /* the frame strip: the Fisher at the facing the game shows the clip from, then a three-quarter one; twelve frames a row, 4x */
    const strip = []; for (const d of STRIP_DIRS[n]) { const all = frames(n).map((k) => cellOf(n, k, GIF_BUILD, d)); for (let i = 0; i < all.length; i += STRIP_COLS) strip.push(all.slice(i, i + STRIP_COLS)); }
    const st = sheetOf(strip); SHEETS[P(n + '.strip.1x.png')] = pngBytes(st); SHEETS[P(n + '.strip.4x.png')] = pngBytes(scale(st, STRIP_SCALE)); }
  /* the two lighter pieces, before and after: the tavern add-on's playWhistle and playBodhran, the Fisher at S, SE, SW and NE, every third frame;
     the upper row of each pair holds tavernProps.js's piece and the lower this kit's */
  { const rows = []; for (const [n, ds] of [['playWhistle', [4, 3, 5, 1]], ['playBodhran', [4, 3, 5, 1]]]) for (const src of [TP0, TP]) rows.push([].concat(...ds.map((d) => [0, 3, 6, 9, 12, 15].map((k) => cellOf(n, k, GIF_BUILD, d, { props: src })))));
    const img = sheetOf(rows); SHEETS[P('lighter-whistle-and-bodhran.1x.png')] = pngBytes(img); SHEETS[P('lighter-whistle-and-bodhran.3x.png')] = pngBytes(scale(img, 3)); }
  /* one animated preview: the three clips side by side, the Fisher at SE (the cooking clips also from behind, N, as the game shows them), each at its own frame time */
  { const shots = [['playBass', 4], ['playBass', 3], ['stirPot', 1], ['stirPot', 0], ['tasteSpoon', 1], ['tasteSpoon', 0]];
    const dur = Math.max(...shots.map(([n]) => C.ANIMS[n].frames * C.ANIMS[n].ms)), cuts = new Set([0]);
    for (const [n] of shots) { const a = C.ANIMS[n]; for (let t = a.ms; t < dur; t += a.ms) if (!a.oneShot || t < a.frames * a.ms) cuts.add(t); }
    const ts = [...cuts].sort((x, y) => x - y), kOf = (n, t) => { const a = C.ANIMS[n], k = Math.floor(t / a.ms + 1e-9); return a.oneShot ? Math.min(k, a.frames - 1) : k % a.frames; };
    const all = shots.map(([n, d]) => frames(n).map((k) => cellOf(n, k, GIF_BUILD, d))), box = sheetOf(all), cw = box.W / Math.max(...all.map((r) => r.length)), ch = box.H / all.length;
    /* every GIF frame is cut from the one sheet of all cells, so the crop is the same on every frame */
    const gifFrames = ts.map((t) => { const o = mk(cw * shots.length, ch); shots.forEach(([n], i) => { const k = kOf(n, t); for (let y = 0; y < ch; y++) for (let x = 0; x < cw; x++) { const a = ((i * ch + y) * box.W + k * cw + x) * 4, d = (y * o.W + i * cw + x) * 4; o.rgba[d] = box.rgba[a]; o.rgba[d + 1] = box.rgba[a + 1]; o.rgba[d + 2] = box.rgba[a + 2]; } }); return scale(o, GIF_SCALE); });
    const delays = ts.map((t, i) => Math.round((i + 1 < ts.length ? ts[i + 1] : dur) / 10) - Math.round(t / 10));
    SHEETS[path.join(PREV, "characterIsoRig12.tavernStage.gif")] = gifBytes(gifFrames, delays); }
  let off = 0;
  for (const [f, bytes] of Object.entries(SHEETS)) { if (WRITE) { fs.mkdirSync(path.dirname(f), { recursive: true }); fs.writeFileSync(f, bytes); } if (!fs.existsSync(f) || Buffer.compare(fs.readFileSync(f), bytes) !== 0) off++; }
  const mb = Object.values(SHEETS).reduce((s, b) => s + b.length, 0) / 1048576;
  ok('sheet', off === 0, Object.keys(SHEETS).length + ' files in ' + rel(PREV) + ' (' + mb.toFixed(1) + ' MB), none over ' + MAX_SIDE + ' px on a side: per clip a proof sheet (rows ' + SHEET_BUILDS.join(', ') + ' x ' + SHEET_DIRS.map((d) => C.order[d]).join(' ') +
    ', one column a frame, 1x and 2x) and a frame strip (' + GIF_BUILD + ', 1x and ' + STRIP_SCALE + 'x); the lighter whistle and bodhran before and after; one GIF; off: ' + off);
}

// ---- the kit's own checksums ---------------------------------------------------------------------------------------
{
  const walk = (d) => fs.existsSync(d) ? fs.readdirSync(d, { withFileTypes: true }).flatMap((e) => e.isDirectory() ? walk(path.join(d, e.name)) : [path.join(d, e.name)]) : [];
  const files = walk(KIT).filter((f) => path.basename(f) !== 'SHA256SUMS.txt').sort();
  const sums = files.map((f) => sha(f) + '  ' + path.relative(KIT, f).split(path.sep).join('/')).join('\n') + '\n', at = path.join(KIT, 'SHA256SUMS.txt');
  if (WRITE && !QUICK) fs.writeFileSync(at, sums);
  ok('sums', QUICK || (fs.existsSync(at) && read(at) === sums), rel(at) + (QUICK ? ' (not with --quick)' : ' (' + files.length + ' files)'));
}
console.log(fails ? fails + ' gate(s) FAILED' : 'all gates pass' + (QUICK ? ' (the Fisher only: run without --quick for every core body)' : ''));
process.exit(fails ? 1 : 0);
