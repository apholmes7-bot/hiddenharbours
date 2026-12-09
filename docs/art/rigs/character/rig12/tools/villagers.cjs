#!/usr/bin/env node
/* Hidden Harbours — character kit 12.0: tools/villagers.cjs. The named villagers in the outfits they will wear.
     node tools/villagers.cjs [--ref <git ref>] [--gates]
   Outfits are READ from docs/art/rigs/villager-outfits-kit/outfits.json: from disk when that kit is in the checkout, else from the
   git ref given (default origin/main). Nothing of that kit is copied or edited.
   BEFORE is rig 10.3 with each outfit. AFTER is rig 12 with the same outfit and data/villagers.proposal.json laid over it.
   Writes renders/villagers/ and renders/villagers/report.json (the commit the outfits were read at, the silhouette count, every
   outfit that fights a head or a stance). --gates also runs rig 12's checks on every villager as proposed (about six minutes). */
'use strict';
const fs = require('fs'), path = require('path'), vm = require('vm'), zlib = require('zlib'), cp = require('child_process');
const ROOT = path.resolve(__dirname, '..'), abs = (p) => path.join(ROOT, p), argv = process.argv.slice(2), GATES = argv.includes('--gates');
const REF = argv.includes('--ref') ? argv[argv.indexOf('--ref') + 1] : 'origin/main', REL = 'docs/art/rigs/villager-outfits-kit/outfits.json';
const onDisk = path.resolve(ROOT, '../../villager-outfits-kit/outfits.json'); let OUT, source;
if (fs.existsSync(onDisk)) { OUT = JSON.parse(fs.readFileSync(onDisk, 'utf8')); source = { from: 'disk', path: REL }; }
else { OUT = JSON.parse(cp.execFileSync('git', ['show', REF + ':' + REL], { cwd: ROOT, maxBuffer: 1 << 26 }).toString('utf8')); source = { from: 'git', ref: REF, commit: cp.execFileSync('git', ['rev-parse', REF], { cwd: ROOT }).toString().trim(), path: REL }; }
const load = (dir, n, extra) => { for (const s of ['.js', '.poses.js'].concat(extra || [])) vm.runInThisContext(fs.readFileSync(path.join(dir, 'Art/characterIsoRig' + n + s), 'utf8'), { filename: 'characterIsoRig' + n + s }); return globalThis['CharacterIso' + n]; };
const A = load(path.resolve(ROOT, '../rig10'), 10), C = load(ROOT, 12, GATES ? ['.checks.js'] : []), K = require('./kit.js');
const PROP = JSON.parse(fs.readFileSync(abs('data/villagers.proposal.json'), 'utf8')), FID = JSON.parse(fs.readFileSync(abs('data/people.proposal.json'), 'utf8')).fidgets;
/* the cast-only ramps, added to the in-memory rigs only, as the outfits kit does */
const TABLE = { outfit: 'OUTFITS', shirt: 'SHIRTS', hatCol: 'HATCOLS', apronCol: 'APRONS' };
for (const R of [A, C]) for (const r of OUT.castRamps || []) { R.palettes[TABLE[r.axis]][r.key] = r.ramp.slice(); if (R.OPTIONS[r.axis].indexOf(r.key) < 0) R.OPTIONS[r.axis].push(r.key); }
const PEOPLE = OUT.characters.map((d) => { let base = d.base, outfit = d.outfit; if (outfit === 'current') { const own = PROP[d.key + 'Body']; if (own) { base = own.base; outfit = own.outfit; } else outfit = {}; } return { key: d.key, name: d.name, role: d.role, status: d.status, base, outfit }; });
const problems = [];
for (const p of PEOPLE) if (!PROP.people[p.key]) problems.push('no proposal row for ' + p.key); for (const k of Object.keys(PROP.people)) if (!PEOPLE.find((p) => p.key === k)) problems.push('proposal row ' + k + ' is not a villager in outfits.json');
const before = (p) => A.normBuild(Object.assign({}, A.BUILDS[p.base], p.outfit, { label: p.name }));
const BODY = ['shape', 'age', 'height', 'weight', 'sex', 'frame'];
/* 12.4: clothes decided by the owner that main's row does not hold yet (Orrin's ochre cap), and the colours they need. In memory only. */
for (const [axis, ramps] of Object.entries(PROP.castRampsToAdd || {})) for (const [key, ramp] of Object.entries(ramps)) { C.palettes[TABLE[axis]][key] = ramp.slice(); if (C.OPTIONS[axis].indexOf(key) < 0) C.OPTIONS[axis].push(key); }
/* 12.4: with the clothes proposed by the likeness check (data `likeness.changes`, tools/likeness.cjs) laid over them */
const LIKE = (PROP.likeness || {}).changes || {}, DECIDED = Object.assign({}, PROP.outfitDecisions || {}); for (const [k, c] of Object.entries(LIKE)) if (c.clothes) DECIDED[k] = Object.assign({}, DECIDED[k] || {}, c.clothes);
const after = (p) => { const q = PROP.people[p.key] || {}, o = Object.assign({}, C.BUILDS[p.base], p.outfit, DECIDED[p.key] || {}, { label: p.name });
  if (q.body) { if (q.body.core !== p.base || C.CAST10.indexOf(q.body.core) < 0) problems.push(p.key + ': body.core "' + q.body.core + '" is not the core body the outfits table gives (' + p.base + ')'); for (const f of BODY) { if (q.body[f] == null) problems.push(p.key + ': body.' + f + ' missing'); o[f] = q.body[f]; } } if (q.head) o.head = q.head; return C.normBuild(o, { headSize: q.headSize, stance: q.stance }); };
const plain = (p) => C.normBuild(Object.assign({}, C.BUILDS[p.base], p.outfit, DECIDED[p.key] || {}, { label: p.name }));
const CAPS = ['watchcap', 'ballcap', 'flatcap', 'captain', 'souwester', 'bucket', 'beret'];
for (const p of PEOPLE) { const q = PROP.people[p.key], b = after(p); if (!q) continue;
  for (const [f, v] of [['head', q.head], ['headSize', q.headSize], ['stance', q.stance]]) if (v != null && b[f] !== v) problems.push(p.key + ': ' + f + ' "' + v + '" is not an option');
  for (const f of q.fidgets) { if (!C.ANIMS[f] || !FID[f]) problems.push(p.key + ': ' + f + ' is not a fidget'); if (f === 'idleCap' && CAPS.indexOf(b.hat) < 0) problems.push(p.key + ': idleCap and no cap (' + b.hat + ')');
    if (f === 'idleBounce' && b.age !== 'child') problems.push(p.key + ': bounces, not a child'); if (f === 'idleStretch' && b.age === 'child') problems.push(p.key + ': a child stretches');
    if ((f === 'idleHips' || f === 'idlePockets') && (b.stance === 'folded' || b.stance === 'hips')) problems.push(p.key + ': ' + f + ' with busy hands'); } }
/* ---- pixels ---- */
const GREY = [128, 128, 128], WHITE = [255, 255, 255], T = { cw: 40, ch: 72, ox: 20, oy: 24 };
const mk = (W, H, bg) => { const o = new Uint8Array(W * H * 4); for (let i = 0; i < W * H; i++) { o[i * 4] = bg[0]; o[i * 4 + 1] = bg[1]; o[i * 4 + 2] = bg[2]; o[i * 4 + 3] = 255; } return { W, H, rgba: o }; };
function put(dst, R, r, dx, dy, o) { for (let y = 0; y < o.ch; y++) for (let x = 0; x < o.cw; x++) { const a = ((y + o.oy) * R.W + x + o.ox) * 4; if (!r.rgba[a + 3]) continue; const X = dx + x, Y = dy + y; if (X < 0 || Y < 0 || X >= dst.W || Y >= dst.H) continue; const d = (Y * dst.W + X) * 4;
  if (o.sil) dst.rgba[d] = dst.rgba[d + 1] = dst.rgba[d + 2] = 0; else { dst.rgba[d] = r.rgba[a]; dst.rgba[d + 1] = r.rgba[a + 1]; dst.rgba[d + 2] = r.rgba[a + 2]; } } }
const scale = (img, s) => { const o = mk(img.W * s, img.H * s, GREY); for (let y = 0; y < o.H; y++) for (let x = 0; x < o.W; x++) { const a = ((y / s | 0) * img.W + (x / s | 0)) * 4, d = (y * o.W + x) * 4; o.rgba[d] = img.rgba[a]; o.rgba[d + 1] = img.rgba[a + 1]; o.rgba[d + 2] = img.rgba[a + 2]; } return o; };
function grid(rows, o) { o = o || {}; const cols = Math.max(...rows.map((r) => r.length)), img = mk(T.cw * cols, T.ch * rows.length, o.bg || GREY);
  rows.forEach((row, ri) => row.forEach((c, ci) => { if (c) put(img, c[0], c[0].render(c[1]), ci * T.cw, ri * T.ch, Object.assign({ sil: o.sil }, T)); })); return img; }
const written = [], png = (img, file) => { fs.mkdirSync(path.dirname(abs(file)), { recursive: true }); fs.writeFileSync(abs(file), K.pngBytes(img.W, img.H, zlib.deflateSync(Buffer.from(K.scanlines(img.W, img.H, img.rgba)), { level: 9 }))); written.push(file); };
const both = (img, stem, s) => { png(img, stem + '.1x.png'); png(scale(img, s || 4), stem + '.' + (s || 4) + 'x.png'); };
const cell = (R, b, d, clip, f) => [R, { build: b, clip: clip || 'idle', frame: f || 0, dir: d }], eight = (R, b) => [0, 1, 2, 3, 4, 5, 6, 7].map((d) => cell(R, b, d));
const report = { schema: 'hidden-harbours/character-villagers-proof@1', outfitsReadFrom: source, villagers: PEOPLE.length, order: PEOPLE.map((p) => p.key), sheets: {} };
/* 1. everyone at 8 headings: before (left 8) beside after (right 8), ten people a sheet */
for (let i = 0, n = 1; i < PEOPLE.length; i += 10, n++) both(grid(PEOPLE.slice(i, i + 10).map((p) => eight(A, before(p)).concat(eight(C, after(p))))), 'renders/villagers/idle8.before-after.' + n, 3);
report.sheets['idle8.before-after.N'] = 'ten villagers a sheet in outfits.json order; left 8 columns rig 10.3 in the outfit at N NE E SE S SW W NW, right 8 rig 12.4 as proposed';
/* 2. silhouettes at SE, and the count */
const rows19 = (R, of) => [0, 19].map((i) => PEOPLE.slice(i, i + 19).map((p) => cell(R, of(p), 3)));
both(grid(rows19(A, before), { sil: true, bg: WHITE }), 'renders/villagers/silhouettes.before'); both(grid(rows19(C, after), { sil: true, bg: WHITE }), 'renders/villagers/silhouettes.after');
both(grid(rows19(A, before).concat(rows19(C, after))), 'renders/villagers/cast.before-after', 3);
report.sheets['silhouettes.before|after'] = 'the villagers in outfits.json order, nineteen a row, idle f0 at SE, black on white'; report.sheets['cast.before-after'] = 'the same order in colour: two rows rig 10.3, two rows rig 12.4 as proposed';
const ALIKE = 0.80, mask = (R, b) => { const r = R.render({ build: b, clip: 'idle', frame: 0, dir: 3 }), m = new Uint8Array(R.W * R.H); let n = 0; for (let i = 0; i < m.length; i++) if (r.rgba[i * 4 + 3]) { m[i] = 1; n++; } return { m, n }; };
const count = (R, of) => { const M = PEOPLE.map((p) => mask(R, of(p))), near = PEOPLE.map(() => ({ iou: 0, to: null })), pairs = [];
  for (let i = 0; i < M.length; i++) for (let j = i + 1; j < M.length; j++) { let s = 0; for (let k = 0; k < M[i].m.length; k++) if (M[i].m[k] && M[j].m[k]) s++; const iou = s / (M[i].n + M[j].n - s); if (iou > ALIKE) pairs.push([PEOPLE[i].key, PEOPLE[j].key, +iou.toFixed(3)]);
    if (iou > near[i].iou) near[i] = { iou, to: PEOPLE[j].key }; if (iou > near[j].iou) near[j] = { iou, to: PEOPLE[i].key }; }
  pairs.sort((a, b) => b[2] - a[2]); return { alikePairs: pairs.length, standAlone: near.filter((n) => n.iou <= ALIKE).length, of: M.length, pairs }; };
report.silhouettes = { measure: 'idle f0 at SE, pivot on pivot; shared = pixels in both / pixels in either; alike when shared > ' + ALIKE, before: count(A, before), after: count(C, after) };
/* 3. what fights: eyes drawn at the five facings that show a face, the neck's pixels at S, and pairs still alike in outline AND dressed in near colours */
const facePx = (R, b, d) => { const r = R.render({ build: b, clip: 'idle', frame: 0, dir: d }); let eyes = 0, skin = 0; for (let i = 0; i < R.W * R.H; i++) { if (!r.rgba[i * 4 + 3]) continue; const m = r.mats[r.mat[i]]; if (m === 'ink' || m === 'ink2' || m === 'white') eyes++;
  if ((m === 'skin' || m === 'skinD' || m === 'skinL' || m === 'stub') && (i / R.W | 0) < faceRow(R, b)) skin++; } return { eyes, skin }; };
/* the screen row of the shoulders in idle: skin above it is the face and the neck */
const faceRow = (R, b) => { const D = R.buildOf(b).D; return Math.round(R.pivot.y - (D.shZ - 0.03) * R.PX * Math.cos(R.ELEV * Math.PI / 180)); };
const NAMES = ['E', 'SE', 'S', 'SW', 'W'], fights = [];
for (const p of PEOPLE) { const b = after(p), e = [2, 3, 4, 5, 6].map((d) => facePx(C, b, d)), want = [1, 2, 2, 2, 1], lost = NAMES.filter((n, i) => e[i].eyes < want[i]);
  const bare = Object.assign({}, b, { hat: 'none', preset: null }), open = Object.assign({}, b, { hat: 'none', garment: 'tee', beard: 'none', preset: null }), s0 = facePx(C, bare, 4).skin, s1 = facePx(C, b, 4).skin, s2 = facePx(C, open, 4).skin;
  const row = { key: p.key, hat: b.hat, garment: b.garment, beard: b.beard, eyes: Object.fromEntries(NAMES.map((n, i) => [n, e[i].eyes])), faceAndNeckSkinPxAtS: s1, withoutTheHat: s0, bareheadedInATee: s2 };
  if (lost.length) fights.push(Object.assign({ fight: 'eyes missing at ' + lost.join(', ') }, row));
  if (s0 - s1 >= 6) fights.push(Object.assign({ fight: 'the hat covers ' + (s0 - s1) + ' px of the face at S' }, row));
  if (s2 - s0 >= 8) fights.push(Object.assign({ fight: 'the collar or beard covers ' + (s2 - s0) + ' px of the neck and jaw at S' }, row));
  if (s1 < 12) fights.push(Object.assign({ fight: 'only ' + s1 + ' px of face and neck skin show at S' }, row));
  (report.faces = report.faces || {})[p.key] = row; }
report.materials = K.materialsReport(C, PEOPLE.map((p) => [p.key, after(p)]));
{ const per = {}; let total = 0; for (const p of PEOPLE) { per[p.key] = K.specksList(C, after(p)); total += per[p.key].total; }
  /* 12.4: what the local team changes on main's outfits table when person data is split out (this kit does not edit that table) */
  { const TRAITS = ['hair', 'hairStyle', 'beard', 'skin', 'eyes', 'eyeShape', 'head', 'shape', 'age', 'height', 'weight', 'sex', 'frame'], list = [];
    for (const [k, d] of Object.entries(DECIDED)) for (const [f, v] of Object.entries(d)) { const row = OUT.characters.find((c) => c.key === k); if (!row) continue; list.push({ key: k, kind: 'clothes', change: 'set outfit.' + f + ' to "' + v + '" (the row says "' + (row && row.outfit && row.outfit[f]) + '")', why: LIKE[k] && LIKE[k].clothes && LIKE[k].clothes[f] === v ? 'likeness: ' + LIKE[k].why : 'owner decision' }); }
    for (const [k, d] of Object.entries(LIKE)) if (d.signature) { const row = OUT.characters.find((c) => c.key === k); list.push({ key: k, kind: 'signature', change: 'set signature to "' + d.signature + '" (the row says "' + (row && row.signature) + '")', why: 'likeness: ' + d.why }); }
    for (const [axis, ramps] of Object.entries(PROP.castRampsToAdd || {})) for (const [key, ramp] of Object.entries(ramps)) list.push({ key: 'castRamps', change: 'add ' + axis + ' "' + key + '"', ramp, why: 'the colour the decision above needs; cast only, not offered to the creator' });
    for (const c of OUT.characters) if (c.outfit && typeof c.outfit === 'object') for (const f of TRAITS) if (c.outfit[f] != null) list.push({ key: c.key, kind: 'person data', change: 'move ' + f + ' "' + c.outfit[f] + '" to the person row', why: 'a person trait on a clothes row' });
    report.importList = list;
    /* 12.4: rig 12's deck boss, wharf girl, ferry captain, diver and swimmer presets wear the jet hair ramp where 10.3's wore black. The black ramp is unchanged: hair "black" gives 10.3's black exactly */
    report.blackHair = { note: 'villagers whose rig 12 build has hair "jet" from their base preset. To keep rig 10.3\'s black exactly, set hair "black" on the person row: the black ramp is the same five colours as in rig 10.3.', jetFromBase: PEOPLE.filter((p) => after(p).hair === 'jet').map((p) => ({ key: p.key, base: p.base })) }; }
  report.specks = { cleanUp: 'DELETED in 12.4; these are the lone lit pixels still in the picture after the mesh fixes (LONE); the view rule LONE_TONE is off, as in the game', counted: 'idle frame 0 at 8 headings per villager as proposed, cell pixels [x, y] per heading', total, per }; }
/* the cap-and-beard faces, like for like: the same outfit on rig 10.3 (left) and on rig 12.4 as proposed (right), E SE S SW W */
{ const CB = ['orrin_vale', 'basil', 'hector_bernard', 'paul_landry', 'leo_arsenault', 'hubert'].map((k) => PEOPLE.find((p) => p.key === k)).filter(Boolean);
  both(grid(CB.map((p) => [2, 3, 4, 5, 6].map((d) => cell(A, before(p), d)).concat([2, 3, 4, 5, 6].map((d) => cell(C, after(p), d))))), 'renders/villagers/faces.cap-beard.before-after');
  report.sheets['faces.cap-beard.before-after'] = 'rows ' + CB.map((p) => p.key).join(', ') + ' (the skipper body); left five columns rig 10.3 in the outfit the table gives, right five rig 12.4 as proposed, at E SE S SW W'; }
const bodyOf = (k) => (PROP.people[k] && PROP.people[k].body) ? JSON.stringify(BODY.map((f) => PROP.people[k].body[f])) : PEOPLE.find((p) => p.key === k).base;
report.fights = fights; report.stillAlike = report.silhouettes.after.pairs.map(([a, b, s]) => { const x = after(PEOPLE.find((p) => p.key === a)), y = after(PEOPLE.find((p) => p.key === b)); return { a, b, shared: s, sameHat: x.hat === y.hat, sameGarment: x.garment === y.garment, sameStance: x.stance === y.stance, sameBody: bodyOf(a) === bodyOf(b) }; });
/* 4. a wharf line-up of eight villagers */
const LINE = [['basil', 3, 'idleSky', 9], ['alma_boudreau', 4, 'idleStretch', 8], ['sam_landry', 5, 'idleBounce', 4], ['rene_chiasson', 4, 'idle', 2], ['aunt_ginny', 3, 'idleHips', 7], ['hector_bernard', 5, 'idleCap', 8], ['lucie_landry', 4, 'idleLook', 5], ['hubert', 3, 'idle', 0]].map(([k, d, c, f]) => [PEOPLE.find((p) => p.key === k), d, c, f]);
const lineup = (cells) => { const img = mk(36 * 8 + 24, 84, GREY); cells.forEach((c, i) => put(img, c[0], c[0].render(c[1]), 12 + i * 36 - 22, 4 - 20, { cw: 80, ch: 104, ox: 0, oy: 0 })); return img; };
both(lineup(LINE.map(([p, d]) => cell(A, before(p), d))), 'renders/villagers/lineup.before'); both(lineup(LINE.map(([p, d, c, f]) => cell(C, after(p), d, c, f))), 'renders/villagers/lineup.after');
report.sheets['lineup.before|after'] = LINE.map(([p, d, c, f]) => p.key + ' ' + c + ' f' + f);
/* 5. the gates on every villager as proposed */
if (GATES) { let gated = 0, pass = 0; const fails = []; for (const p of PEOPLE) { const rows = C.runChecks(after(p)).filter((r) => r.gate); gated += rows.length; for (const r of rows) if (r.pass) pass++; else { const B0 = C.buildOf(plain(p)), ck = C.CHECKS.find((c) => c.id === r.id), it = ck.run(B0); let x = it.next(); while (!x.done) x = it.next();
      fails.push({ key: p.key, check: r.id, value: r.value, outfitAloneAlsoFails: !x.value.pass, detail: String(r.detail).slice(0, 400) }); } }
  report.gates = { gated, pass, note: 'outfitAloneAlsoFails: the same check fails on rig 12 with the outfit and no proposal (head size regular, stance plain, the body\'s own head), so the outfit and the body cause it, not the proposal', fails };
  for (const f of fails) (f.outfitAloneAlsoFails ? console.log('outfit alone: ' + f.key + ' · ' + f.check + ' (' + f.value + ')') : problems.push('gate: ' + f.key + ' · ' + f.check + ' (' + f.value + ')')); console.log('gates: ' + pass + ' / ' + gated + ' on ' + PEOPLE.length + ' villagers as proposed'); }
else if (fs.existsSync(abs('renders/villagers/report.json'))) { const old = JSON.parse(fs.readFileSync(abs('renders/villagers/report.json'), 'utf8')); if (old.gates) report.gates = Object.assign({ note: 'from the last --gates run' }, old.gates); }
fs.writeFileSync(abs('renders/villagers/report.json'), JSON.stringify(report, null, 1)); written.push('renders/villagers/report.json');
console.log('outfits read from ' + (source.commit || 'disk') + '; ' + PEOPLE.length + ' villagers; silhouettes: before ' + report.silhouettes.before.standAlone + ' stand alone, ' + report.silhouettes.before.alikePairs + ' alike pairs; after ' + report.silhouettes.after.standAlone + ', ' + report.silhouettes.after.alikePairs + '; fights ' + fights.length);
for (const p of problems) console.log('PROBLEM: ' + p); console.log((problems.length ? 'RESULT: FAIL' : 'RESULT: PASS') + ' — ' + written.length + ' files written'); process.exitCode = problems.length ? 1 : 0;
