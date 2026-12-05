'use strict';
/* check-kit.cjs: the Cumberland resort kit (Group B) and its bake. Node 18+, built-ins only.
     node docs/art/rigs/cmb-resort-kit/checks/check-kit.cjs
   Draws every resort picture and module sheet again from the resort's key scene record and holds it against what is committed (the
   PNGs, the _glow pictures, the sidecars, the manifest, the pin tables, the metas); holds the boardwalk's lengths to meet joint to joint;
   and holds the look rules a file can show: no retired keyline colour on a silhouette edge, no half-transparent pixel, no scattered
   single pixel, one texel size (32 px a metre, point filtered, uncompressed), boards in plain working words or blank and waiting for a
   name. One PASS or FAIL line per check, then one RESULT line. */
const fs = require('fs'), path = require('path'), H = require('../../nmc-shore-kit/lib/host.cjs'), KS = require('../../nmc-shore-kit/lib/keyScene.cjs');
const BK = require('../bake.cjs'), MB = require('../../cmb-marina-kit/bake.cjs'), CS = require('../../cmb-marina-kit/contact-sheet.cjs'), DSP = require('../../cmb-marina-kit/lib/despeckle.cjs');
const KIT = path.resolve(__dirname, '..'), RIGS = path.resolve(KIT, '..'), ROOT = path.resolve(RIGS, '../../..'), ART = path.join(ROOT, BK.ART);
let n = 0, bad = 0; const row = (ok, id, msg) => { n++; if (!ok) bad++; console.log((ok ? 'PASS' : 'FAIL') + '  ' + id + (msg ? '  ' + msg : '')); };
const tsv = (f) => fs.readFileSync(path.join(KIT, 'pins', f), 'utf8').trim().split('\n').slice(1).map(l => l.split('\t'));
const shaFile = (f) => H.sha(fs.readFileSync(f)), shaLf = (f) => H.sha(H.lf(f)), today = JSON.parse(fs.readFileSync(path.join(ART, 'cmbResort.today.json'), 'utf8'));
const side = (name) => JSON.parse(fs.readFileSync(path.join(KIT, 'gameplay', name + '.gameplay.json'), 'utf8'));
const WORDS = new Set(['DINING ROOM', 'THE CUMBERLAND INN']);   // plain working words, and the resort's name as the owner gave it (2026-12-05)

// 1. sources: the scripts the bake reads and the record are the files on disk
row(today.kit.scripts.every(s => shaLf(path.join(RIGS, s.path)) === s.sha256Lf) && today.kit.scripts.length === BK.SCRIPTS.length, 'scripts', 'the manifest’s ' + today.kit.scripts.length + ' script hashes are the files on disk');
row(shaLf(path.join(ROOT, today.scene.file)) === today.scene.sha256Lf && today.scene.placed === false, 'record', 'the KeySceneDef asset is the one baked from, and it is not placed');

// 2. rows: every row of the record is on a resort sprite, drawn on the lodge, or named as reused or another kit's
const rec = KS.read(path.join(ROOT, BK.RECORD)), recRows = rec.rows.map(q => q.id), mfRows = today.rows.map(r => r.id).concat(today.onLodge.map(r => r.id), today.notBakedHere.map(r => r.id));
row(JSON.stringify(recRows.slice().sort()) === JSON.stringify(mfRows.slice().sort()), 'rows', recRows.length + ' record rows: ' + today.rows.length + ' on a resort sprite, ' + today.onLodge.length + ' drawn on the lodge, ' + today.notBakedHere.length + ' drawn elsewhere');
row(new Set(recRows).size === recRows.length && recRows.every(id => /^[a-z]+\.cmb_[a-z0-9_]+$/.test(id)), 'ids', 'every row id is unique and type.snake_case');
const reusedOk = today.notBakedHere.every(r => { const m = /^reused: (.+)$/.exec(r.drawnBy), k = /CmbMarina_(\w+)$/.exec(r.drawnBy);
  return m ? fs.existsSync(path.join(ROOT, 'Assets/_Project', m[1])) : k ? fs.existsSync(path.join(ROOT, MB.ART, 'CmbMarina_' + k[1] + '.png')) : false; });
row(reusedOk, 'elsewhere', 'each row drawn elsewhere names a picture that exists (' + today.notBakedHere.map(r => r.id.replace(/^\w+\.cmb_/, '') + ': ' + r.drawnBy.replace(/^.*\//, '')).join(', ') + ')');
const pinRows = tsv('rows.tsv').map(r => r[0] + '>' + r[1]).sort(), wantRows = today.rows.map(r => r.id + '>' + r.sprite).concat(today.rows.filter(r => r.byState).map(r => r.id + '#closed>' + r.byState.closed), today.onLodge.map(r => r.id + '>' + r.sprite)).sort();
row(JSON.stringify(pinRows) === JSON.stringify(wantRows), 'pin-rows', 'pins/rows.tsv is the manifest’s rows, each to its sprite (an umbrella to its open and its closed sprite)');

// 3. each picture: drawn again, byte for byte the committed PNG and _glow; its pins, meta and sidecar
const ctx = BK.load(), P = BK.plan(), done = BK.drawAll(ctx, P), pins = new Map(tsv('sprites.tsv').map(r => [r[0], r]));
row(pins.size === done.length && done.every(q => pins.has(q.sp.name)), 'pin-sprites', done.length + ' sprites, each in pins/sprites.tsv');
const meta = (f) => fs.readFileSync(f + '.meta', 'utf8');
const oneTexel = (m) => /spritePixelsToUnits: 32\n/.test(m) && /filterMode: 0\n/.test(m) && /enableMipMap: 0\n/.test(m) && !/textureCompression: [1-9]/.test(m) && !/crunchedCompression: 1/.test(m);
const pivotRe = (x, y) => new RegExp('pivot: \\{x: ' + String(+x).replace('.', '\\.') + ', y: ' + String(+y).replace('.', '\\.') + '\\}');
for (const { sp, f } of done) { const p = pins.get(sp.name) || [], file = path.join(ART, sp.name + '.png'), day = H.png(f.w, f.h, f.day), m = meta(file);
  const glowOk = f.night ? H.sha(H.png(f.w, f.h, f.night)) === p[8] && shaFile(path.join(ART, sp.name + '_glow.png')) === p[8] : p[8] === '-' && !fs.existsSync(path.join(ART, sp.name + '_glow.png'));
  const sfile = path.join(KIT, 'gameplay', sp.name + '.gameplay.json'), sc = JSON.parse(fs.readFileSync(sfile, 'utf8'));
  row(H.sha(day) === p[7] && shaFile(file) === p[7] && +p[3] === f.w && +p[4] === f.h && +p[5] === f.px && +p[6] === f.py, 'png ' + sp.name, f.w + 'x' + f.h + ', pivot ' + f.px + ',' + f.py + ': drawn again, the committed bytes');
  row(glowOk, 'glow ' + sp.name, f.night ? 'its _glow picture, ' + f.lit + ' lit px, the same size' : 'nothing lit, no _glow picture');
  row(oneTexel(m) && pivotRe((f.px / f.w).toFixed(6), ((f.h - f.py) / f.h).toFixed(6)).test(m) && (!f.night || oneTexel(meta(path.join(ART, sp.name + '_glow.png')))), 'meta ' + sp.name, '32 px a metre, point filtered, no mipmaps, uncompressed, the pivot');
  row(shaLf(sfile) === p[9] && ['foot', 'colliders', 'decks', 'sort', 'walk', 'layer', 'sprite'].every(k => k in sc), 'sidecar ' + sp.name, 'as pinned; foot, colliders, decks, sort, walk, layer');
  if (sp.building) row(p[10] === '1' && f.night && sc.building && sc.building.door && sc.building.glowingWindows > 0, 'building ' + sp.name, 'a door, ' + (sc.building ? sc.building.glowingWindows : 0) + ' glowing windows, a night picture'); }

// 4. the modules: drawn again, the committed sheets; each facing a named sprite in the meta, its pivot as pinned
const mods = BK.drawModules(ctx), mp = tsv('modules.tsv');
for (const md of mods) { const file = path.join(ART, md.name + '.png'), m = meta(file), rows = mp.filter(r => r[0] === md.name + '.png'), want = BK.MODULES.find(q => q.type === md.type).dirs;
  const ok = H.sha(H.png(md.w, md.h, md.day)) === shaFile(file) && rows.every(r => r[9] === shaFile(file)) && rows.length === want.length && md.frames.every((fr, i) => +rows[i][2] === fr.dir && m.includes('      name: ' + fr.sprite + '\n') && pivotRe(fr.pivotUnity[0], fr.pivotUnity[1]).test(m))
    && oneTexel(m) && /spriteMode: 2\n/.test(m) && md.w <= 4096 && md.h <= 4096;
  row(ok, 'module ' + md.name, md.frames.length + ' facings (' + want.join(' ') + '), ' + md.w + 'x' + md.h + ': drawn again, the committed bytes, a sprite a facing'); }

// 5. the boards and the front: on the lodge (and the gate sign), plain working words or the resort's name
const boards = done.flatMap(q => (side(q.sp.name).boards || []).map(b => Object.assign({ sprite: q.sp.name }, b)));
row(boards.length === 4 && boards.every(b => (b.words && WORDS.has(b.words) && !b.waitingFor) || (!b.words && b.waitingFor)) && boards.every(b => b.cornersPx && b.cornersPx.length === 4), 'board-words', boards.map(b => b.sprite.replace('CmbResort_', '') + ' ' + (b.words || '[blank: ' + b.waitingFor + ']')).join(' | '));
const lodge = side('CmbResort_Lodge');
row(today.onLodge.every(o => (o.what === 'board' ? lodge.boards : lodge.fronts).some(q => q.id === o.part && q.rows.includes(o.id))), 'on-lodge', today.onLodge.map(o => o.id.replace(/^\w+\.cmb_/, '') + ' as the lodge’s ' + o.part).join(', '));
const gate = side('CmbResort_GateSign');
row(gate.boards.length === 2 && gate.boards.every(b => b.words === 'THE CUMBERLAND INN' && !b.waitingFor) && gate.boards.filter(b => b.seen).length === 1 && gate.light.lights.length === 4 && gate.size.w === 3.49, 'gate-sign', 'THE CUMBERLAND / INN on both faces, the back read from the north, the face seen at its facing marked, a gooseneck pair a face, the sign 3.49 m wide to fit its words');

// 6. the boardwalk: twelve lengths, joint to joint from the plan's (193, -62) to (126, -126); each length's deck ends where the next begins
const walks = done.filter(q => q.sp.kind === 'cmbWalk').map(q => q.sp).sort((a, b) => a.name < b.name ? -1 : 1), toMap = (sp) => { const th = sp.dir * Math.PI / 4, ct = Math.cos(th), st = Math.sin(th); return (p) => [-(ct * p[0] - st * p[1]), -(st * p[0] + ct * p[1])]; };
const near = (a, b, t) => Math.hypot(a[0] - b[0], a[1] - b[1]) <= t; let gap = 0;
for (let k = 0; k + 1 < walks.length; k++) { const A = walks[k], B = walks[k + 1], at = (sp) => rec.rows.find(r => r.id === sp.ids[0]).at, dA = side(A.name).decks[0].pts, dB = side(B.name).decks[0].pts;
  const m = (sp, p) => { const q = toMap(sp)(p), o = at(sp); return [q[0] + o[0], q[1] + o[1]]; };
  gap = Math.max(gap, Math.hypot(...[0, 1].map(i => m(A, dA[1])[i] - m(B, dB[0])[i])), Math.hypot(...[0, 1].map(i => m(A, dA[2])[i] - m(B, dB[3])[i]))); }
row(walks.length === 12 && near(walks[0].map.a, [193, -62], 0.05) && near(walks[11].map.b, [126, -126], 0.05) && walks.every((w, k) => k === 0 || near(walks[k - 1].map.b, w.map.a, 1e-6)) && gap < 0.02,
  'walk-joints', walks.length + ' lengths from ' + walks[0].map.a + ' to ' + walks[11].map.b + '; the widest gap between one deck’s end and the next’s start ' + gap.toFixed(4) + ' m');
row(walks[0].options.end === 'a' && walks[11].options.end === 'b' && walks.slice(1, 11).every(w => !w.options.end), 'walk-ends', 'a step down at the walk’s two open ends, none between');

// 7. the look a file can show: no retired keyline on a silhouette edge, no half-transparent pixel, no scattered single pixel (a dot: none of its
//    eight neighbours has its colour; the owner's rule 1 of 2026-12-05), in every picture, the module sheets per sprite
const look = (rgba, w, h) => { let key = 0, soft = 0; const dots = DSP.dots(rgba, w, h), A = (x, y) => x >= 0 && y >= 0 && x < w && y < h && rgba[(y * w + x) * 4 + 3] > 0;
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const i = (y * w + x) * 4, a = rgba[i + 3]; if (a !== 0 && a !== 255) soft++; if (!a || (A(x - 1, y) && A(x + 1, y) && A(x, y - 1) && A(x, y + 1))) continue;
    if (MB.OLD_KEYLINES.some(k => rgba[i] === k[0] && rgba[i + 1] === k[1] && rgba[i + 2] === k[2])) key++; } return { key, soft, dots }; };
{ let key = 0, soft = 0, dots = 0, count = 0; for (const f of fs.readdirSync(ART).filter(f => f.endsWith('.png'))) { const { w, h, rgba } = CS.readPng(path.join(ART, f)), r = look(rgba, w, h); key += r.key; soft += r.soft; dots += r.dots; count++; }
  row(key === 0 && soft === 0 && dots === 0, 'look Resort', count + ' pictures: ' + key + ' keyline-coloured edge px, ' + soft + ' half-transparent px, ' + dots + ' scattered single px'); }
row(done.filter(q => !q.sp.building).every(q => !q.f.night), 'night-glass-only', 'only the buildings have night pictures: lamps, lanterns and the gate sign are lit by the game, from their sidecars’ lights');

// 8. Group B as the handoff lists it: each piece has a picture
const names = new Set(done.map(q => q.sp.name).concat(mods.map(m => m.name)));
const LIST = [['the main lodge', ['CmbResort_Lodge']], ['three guest cabins that differ', ['CmbResort_Cottage_a', 'CmbResort_Cottage_b', 'CmbResort_Cottage_c']], ['the fourth cabin, turned and repainted', ['CmbResort_Cottage_aTurned']],
  ['tables', ['CmbResort_TerraceTable']], ['umbrellas open and closed', ['CmbResort_Umbrella_open', 'CmbResort_Umbrella_closed']], ['loungers', ['CmbResort_Lounger']], ['lawn pieces', ['CmbResort_Croquet']], ['planters', ['CmbResort_Planter']],
  ['a boardwalk in pieces that tile both ways', ['CmbResort_WalkStraight', 'CmbResort_WalkBend', 'CmbResort_WalkSteps', 'CmbResort_WalkEnd']], ['resort path lamps', ['CmbResort_PathLamp']], ['the steps to the marina', ['CmbResort_BankSteps']], ['the gate sign', ['CmbResort_GateSign']]];
const missing = LIST.filter(([, ks]) => !ks.every(k => names.has(k))).map(([l]) => l);
const front = lodge.fronts.some(q => q.id === 'diningFront') && lodge.boards.some(b => b.words === 'DINING ROOM'), nights = done.filter(q => q.sp.building).every(q => q.f.night);
row(!missing.length && front && nights, 'group-b', LIST.length + ' items of the handoff’s Group B list each have their pictures; the dining room and bar front is drawn on the lodge; every building has its night picture' + (missing.length ? '; missing: ' + missing.join(', ') : ''));

// 9. lamp kinds (the owner's rulings of 2026-12-05, rounds 5 to 7): every lamp names its kind and that kind's colour, and follows its
//    building's era. The cottages are rustic: their porch and door lamps are incandescent. The lodge, its gate sign and the path lamps are
//    contemporary: every lamp on them is LED, the lodge's door lanterns and verandah lights included.
{ const LKc = require('../../cmb-marina-kit/lib/lampKinds.cjs'), byKind = {}; let ok = true;
  for (const q of done) for (const l of ((side(q.sp.name).light || {}).lights || [])) { ok = ok && LKc.KINDS[l.lampKind] === l.colour; (byKind[l.lampKind] = byKind[l.lampKind] || new Set()).add(q.sp.name.replace('CmbResort_', '')); }
  const names = Object.keys(byKind).sort();
  ok = ok && names.join() === 'LED,incandescent' && byKind.LED.has('PathLamp') && byKind.LED.has('GateSign') && byKind.LED.has('Lodge') && [...byKind.incandescent].every(n => /^Cottage_/.test(n)) && byKind.incandescent.has('Cottage_b');
  row(ok, 'lamp-kinds', names.map(k => k + ' (' + LKc.KINDS[k] + '): ' + [...byKind[k]].join(', ')).join('; ')); }
// eras (round 7): every building, and every piece with a lamp or a board, records its era: the lodge, the gate sign and the path lamps
// contemporary, the cottages rustic; no other sidecar names one
{ const want = (q) => /^cmbCottage$/.test(q.sp.kind) ? 'rustic' : 'contemporary', wrong = [], got = {};
  for (const q of done) { const sc = side(q.sp.name), needs = q.sp.building || ((sc.light || {}).lights || []).length || (sc.boards || []).length;
    if (needs ? sc.era !== want(q) : sc.era !== undefined) wrong.push(q.sp.name); else if (needs) (got[sc.era] = got[sc.era] || []).push(q.sp.name.replace('CmbResort_', '')); }
  row(!wrong.length && got.rustic && got.contemporary, 'eras', Object.keys(got).sort().map(k => k + ': ' + got[k].join(', ')).join('; ') + (wrong.length ? '; wrong: ' + wrong.join(', ') : '')); }
console.log('RESULT  ' + (n - bad) + ' / ' + n + ' passed' + (bad ? ', ' + bad + ' FAILED' : ''));
process.exitCode = bad ? 1 : 0;
