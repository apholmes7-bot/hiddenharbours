'use strict';
/* check-kit.cjs: the Cumberland village kit (round 11: the store, the hall, the church, the two farmhouses and the two barns) and its bake.
     node docs/art/rigs/cmb-village-kit/checks/check-kit.cjs
   Node 18+, built-ins only. Draws every picture again from the records and the ground plan and holds it against what is committed (the
   PNGs, the _glow pictures, the sidecars, the manifest, the pin tables, the metas); holds each building to its lot (its footprint inside the
   lot's size and filling it, at the lot's facing, a record row's building at its row's facing too), its door to its way (the stand point on
   or by the plan's drive, lane or walk the lot names), its lamps to the rustic era (incandescent by the doors, sodium over the barns' yards),
   the barns dark by night; and holds the look rules a file can show: no retired keyline colour on a silhouette edge, no half-transparent
   pixel, no dot (the kit's rule and main's), one texel size (32 px a metre, point filtered, uncompressed). One PASS or FAIL line per check,
   then one RESULT line. */
const fs = require('fs'), path = require('path'), H = require('../../nmc-shore-kit/lib/host.cjs'), KS = require('../../nmc-shore-kit/lib/keyScene.cjs');
const BK = require('../bake.cjs'), HB = require('../../cmb-houses-kit/bake.cjs'), MB = require('../../cmb-marina-kit/bake.cjs'), CS = require('../../cmb-marina-kit/contact-sheet.cjs');
const DSP = require('../../cmb-marina-kit/lib/despeckle.cjs'), LK = require('../../cmb-marina-kit/lib/lampKinds.cjs');
const KIT = path.resolve(__dirname, '..'), RIGS = path.resolve(KIT, '..'), ROOT = path.resolve(RIGS, '../../..'), ART = path.join(ROOT, BK.ART);
let n = 0, bad = 0; const row = (ok, id, msg) => { n++; if (!ok) bad++; console.log((ok ? 'PASS' : 'FAIL') + '  ' + id + (msg ? '  ' + msg : '')); };
const tsv = (f) => fs.readFileSync(path.join(KIT, 'pins', f), 'utf8').trim().split('\n').slice(1).map(l => l.split('\t'));
const shaFile = (f) => H.sha(fs.readFileSync(f)), shaLf = (f) => H.sha(H.lf(f)), today = JSON.parse(fs.readFileSync(path.join(ART, 'cmbVillage.today.json'), 'utf8'));
const side = (name) => JSON.parse(fs.readFileSync(path.join(KIT, 'gameplay', name + '.gameplay.json'), 'utf8'));
const plan = JSON.parse(fs.readFileSync(path.join(ROOT, 'Assets/_Project/Data/Terrain/CumberlandGround/plan.json'), 'utf8')), lots = Object.values(plan.lots).filter(Array.isArray).flat();

// 1. sources: the scripts the bake reads, the records it reads rows from and the ground plan are the files on disk
row(today.kit.scripts.every(s => shaLf(path.join(RIGS, s.path)) === s.sha256Lf) && today.kit.scripts.length === BK.SCRIPTS.length, 'scripts', 'the manifest’s ' + today.kit.scripts.length + ' script hashes are the files on disk');
row(today.scenes.length === 2 && today.scenes.every(s => shaLf(path.join(ROOT, s.file)) === s.sha256Lf) && shaLf(path.join(ROOT, today.plan.file)) === today.plan.sha256Lf, 'sources', 'the two KeySceneDef assets (' + today.scenes.map(s => s.id).join(', ') + ') and the ground plan are the ones baked from');

// 2. rows: the store, the hall and the church are rows of their records; the farms are lots of the plan and rows of no record
const recFiles = fs.readdirSync(path.join(ROOT, 'Assets/_Project/Data/KeyScenes')).filter(f => /^KeyScene_cmb_.*\.asset$/.test(f)), recs = recFiles.map(f => KS.read(path.join(ROOT, 'Assets/_Project/Data/KeyScenes', f)));
const rowOf = (id) => recs.flatMap(r => r.rows.filter(q => q.id === id).map(q => Object.assign({ scene: r.id }, q)));
const fromRow = BK.BUILDINGS.filter(b => b.from === 'row'), fromLot = BK.BUILDINGS.filter(b => b.from === 'lot');
row(fromRow.every(b => rowOf(b.id).length === 1 && rowOf(b.id)[0].scene === b.scene) && fromLot.every(b => !rowOf(b.id).length), 'rows', fromRow.length + ' buildings each one row of its record (' + fromRow.map(b => b.id.replace('structure.cmb_', '') + ' in ' + b.scene.replace('keyscene.', '')).join(', ') + '); ' + fromLot.length + ' farm buildings rows of none (' + recFiles.length + ' Cumberland records read)');
row(BK.BUILDINGS.every(b => lots.filter(l => l.building && l.building.id === b.id).length === 1) && new Set(BK.BUILDINGS.map(b => b.id)).size === BK.BUILDINGS.length && BK.BUILDINGS.every(b => /^structure\.cmb_[a-z0-9_]+$/.test(b.id)), 'lots', 'every building is one lot of the plan, its id unique and type.snake_case');
const pinRows = tsv('rows.tsv').map(r => r.join('|')).sort(), wantRows = today.rows.map(r => [r.id, r.sprite, r.from, r.scene || '-', r.lot].join('|')).sort();
row(JSON.stringify(pinRows) === JSON.stringify(wantRows) && today.rows.length === 7, 'pin-rows', 'pins/rows.tsv is the manifest’s seven buildings, each to its sprite, record or lot');

// 3. each picture: drawn again, byte for byte the committed PNG and _glow; its pins, meta and sidecar
const ctx = BK.load(), P = BK.plan(), VP = ctx.CmbVillagePieces, pins = new Map(tsv('sprites.tsv').map(r => [r[0], r])), meta = (f) => fs.readFileSync(f + '.meta', 'utf8');
const done = P.sprites.map(sp => { const pic = HB.picture(ctx, sp); if (VP.CMB_VILLAGE[sp.recipe].dark) { pic.f.night = null; pic.f.lit = 0; } return { sp, d: pic.d, f: pic.f, sc: BK.sidecar(ctx, sp, pic) }; });
const oneTexel = (m) => /spritePixelsToUnits: 32\n/.test(m) && /filterMode: 0\n/.test(m) && /enableMipMap: 0\n/.test(m) && !/textureCompression: [1-9]/.test(m) && !/crunchedCompression: 1/.test(m);
const pivotRe = (x, y) => new RegExp('pivot: \\{x: ' + String(+x).replace('.', '\\.') + ', y: ' + String(+y).replace('.', '\\.') + '\\}');
let pngOk = 0, glowOk = 0, metaOk = 0, sideOk = 0; const why = [];
for (const { sp, f, sc } of done) { const p = pins.get(sp.name) || [], file = path.join(ART, sp.name + '.png'), day = H.png(f.w, f.h, f.day), m = meta(file), sfile = path.join(KIT, 'gameplay', sp.name + '.gameplay.json');
  const g = f.night ? H.sha(H.png(f.w, f.h, f.night)) === p[9] && shaFile(path.join(ART, sp.name + '_glow.png')) === p[9] : p[9] === '-' && !fs.existsSync(path.join(ART, sp.name + '_glow.png'));
  if (H.sha(day) === p[8] && shaFile(file) === p[8] && +p[4] === f.w && +p[5] === f.h && +p[6] === f.px && +p[7] === f.py && p[1] === sp.kind && p[2] === sp.recipe && +p[3] === sp.dir) pngOk++; else why.push(sp.name);
  if (g) glowOk++; else why.push(sp.name + ' (glow)');
  if (oneTexel(m) && pivotRe((f.px / f.w).toFixed(6), ((f.h - f.py) / f.h).toFixed(6)).test(m) && (!f.night || oneTexel(meta(path.join(ART, sp.name + '_glow.png'))))) metaOk++; else why.push(sp.name + ' (meta)');
  if (shaLf(sfile) === p[10] && JSON.stringify(sc, null, 1) + '\n' === H.lf(sfile).toString('utf8') && ['foot', 'colliders', 'decks', 'sort', 'walk', 'layer', 'sprite', 'building', 'lot'].every(k => k in sc)) sideOk++; else why.push(sp.name + ' (sidecar)'); }
row(pins.size === done.length && pngOk === done.length, 'png', pngOk + ' / ' + done.length + ' pictures drawn again are the committed bytes, size, pivot, kind, recipe and facing' + (why.length ? '; not: ' + why.join(', ') : ''));
row(glowOk === done.length, 'glow', glowOk + ' / ' + done.length + ': a _glow picture where a lived-in building has lit glass, none for a barn');
row(metaOk === done.length && /folderAsset: yes/.test(fs.readFileSync(ART + '.meta', 'utf8')), 'meta', metaOk + ' / ' + done.length + ' metas: 32 px a metre, point filtered, no mipmaps, uncompressed, the pivot; the folder has its meta');
row(sideOk === done.length, 'sidecar', sideOk + ' / ' + done.length + ' sidecars drawn again are the committed text, each with its foot, colliders, decks, sort, walk, layer, building and lot');
const pngs = fs.readdirSync(ART).filter(f => f.endsWith('.png')).sort(), want = done.flatMap(q => [q.sp.name + '.png'].concat(q.f.night ? [q.sp.name + '_glow.png'] : [])).sort();
row(JSON.stringify(pngs) === JSON.stringify(want) && pngs.every(f => fs.existsSync(path.join(ART, f + '.meta'))), 'files', pngs.length + ' pictures in the folder, no stray one, each with its meta');
row(pngs.every(f => { const { w, h } = CS.readPng(path.join(ART, f)); return w <= 4096 && h <= 4096; }), 'cap', 'every picture inside the 4096 px import cap');

// 4. facings and lots: each building at its lot's facing (a row's building at its row's too), its walled footprint inside the lot's size and
//    filling it to 2.5 m (the lot is the building's footprint, w x d before facing, the plan's rule)
const FACE = BK.FACE, fit = [];
for (const q of done) { const lot = lots.find(l => l.building && l.building.id === q.sp.id), r = rowOf(q.sp.id)[0], w = q.sc.walled.e[1] - q.sc.walled.e[0], dd = q.sc.walled.n[1] - q.sc.walled.n[0];
  if (q.sp.dir !== FACE[lot.faces] || (r && r.dir !== q.sp.dir)) fit.push(q.sp.name + ' faces ' + q.sp.dir);
  if (w > lot.size[0] + 0.01 || dd > lot.size[1] + 0.01 || w < lot.size[0] - 2.5 || dd < lot.size[1] - 2.5) fit.push(q.sp.name + ' ' + w.toFixed(2) + ' x ' + dd.toFixed(2) + ' on ' + lot.size.join(' x ')); }
row(!fit.length, 'lot-fit', done.map(q => q.sp.name.replace('CmbVillage_', '') + ' ' + (q.sc.walled.e[1] - q.sc.walled.e[0]).toFixed(1) + 'x' + (q.sc.walled.n[1] - q.sc.walled.n[0]).toFixed(1) + '/' + q.sc.lot.size.join('x') + ' d' + q.sp.dir).join(', ') + (fit.length ? '; wrong: ' + fit.join(', ') : ''));
row(done.every(q => JSON.stringify(q.sc.footprint) === JSON.stringify([q.sc.walled.e[0], q.sc.walled.e[1], q.sc.walled.n[0], q.sc.walled.n[1]].map(v => +v.toFixed(2))) || q.sp.kind === 'cmbBarn'), 'footprint', 'each kind’s footprint is its walled extent (the barns share one footprint, the largest)');

// 5. doors: one door, on the show face, its frontDoor station; the stand point on or within a metre of the way its lot names
const rot = { 4: ([e, nn]) => [e, nn], 6: ([e, nn]) => [-nn, e], 2: ([e, nn]) => [nn, -e], 0: ([e, nn]) => [-e, -nn] }, ways = [].concat(plan.roads, plan.lanes, plan.drives, plan.paths);
const segD = (Pt, x, y) => { let m = Infinity; for (let i = 0; i + 1 < Pt.length; i++) { const [ax, ay] = Pt[i], [bx, by] = Pt[i + 1], vx = bx - ax, vy = by - ay, t = Math.max(0, Math.min(1, ((x - ax) * vx + (y - ay) * vy) / (vx * vx + vy * vy || 1))); m = Math.min(m, Math.hypot(x - ax - vx * t, y - ay - vy * t)); } return m; };
const doorBad = [], doorAt = [];
for (const q of done) { const lot = lots.find(l => l.building && l.building.id === q.sp.id), st = q.sc.stations, door = q.sc.building.door;
  if (st.length !== 1 || st[0].id !== 'frontDoor' || st[0].verb !== 'enter' || !door || door.facing !== 'S') { doorBad.push(q.sp.name + ' station'); continue; }
  const s = rot[q.sp.dir](st[0].stand), x = lot.at[0] + s[0], y = lot.at[1] + s[1], dist = Math.min(...(lot.ways || []).map(id => { const l = ways.find(w => w.id === id); return l ? segD(l.pts, x, y) - (l.width || 0) / 2 : Infinity; }));
  doorAt.push(q.sp.name.replace('CmbVillage_', '') + ' ' + Math.max(0, dist).toFixed(1)); if (!(dist <= 1)) doorBad.push(q.sp.name + ' ' + dist.toFixed(2) + ' m off its way'); }
row(!doorBad.length, 'doors', 'every building one door on its show face and its frontDoor station; the stand point to its lot’s way, m: ' + doorAt.join(', ') + (doorBad.length ? '; wrong: ' + doorBad.join(', ') : ''));

// 6. lamps and eras (the owner's round 7): every building rustic; the lamps by the doors incandescent, one sodium yard light over each barn's
//    doors, every kind one the rustic era allows
{ const wrong = []; let inc = 0, hps = 0;
  for (const q of done) { const L = q.sc.light.lights, yard = L.filter(l => l.lampKind === 'high-pressure sodium');
    if (q.sc.era !== 'rustic' || !L.length || L.some(l => !LK.ERAS.rustic.includes(l.lampKind))) wrong.push(q.sp.name + ' era');
    if (q.sp.kind === 'cmbBarn' ? yard.length !== 1 || JSON.stringify(yard[0].at) !== JSON.stringify(VP.YARD[q.sp.options.v]) : yard.length) wrong.push(q.sp.name + ' yard light');
    inc += L.filter(l => l.lampKind === 'incandescent').length; hps += yard.length; }
  row(!wrong.length, 'eras', 'all seven rustic; ' + inc + ' incandescent door lamps, ' + hps + ' sodium yard lights (one a barn)' + (wrong.length ? '; wrong: ' + wrong.join(', ') : '')); }
row(done.every(q => q.sc.light.lights.every(l => l.px && l.px.length === 2 && l.when === 'night')), 'lamp-places', 'every lamp with its place in the picture, lit by night (the game lights it; no lamp is painted)');

// 7. night: a lived-in building's window glass glows; a barn has no night picture and no glowing window
const barns = done.filter(q => q.sp.kind === 'cmbBarn'), lived = done.filter(q => q.sp.kind !== 'cmbBarn');
row(barns.length === 2 && barns.every(q => !q.f.night && q.sc.building.glowingWindows === 0 && !q.sc.light.emitters.includes('win')) && lived.every(q => q.f.night && q.sc.building.glowingWindows > 0), 'night', lived.length + ' lived-in buildings with lit glass by night; the ' + barns.length + ' barns dark');

// 8. the silo: on the north barn only, inside its lot, a collider of its own
{ const bn = done.find(q => q.sp.recipe === 'barn2'), bs = done.find(q => q.sp.recipe === 'barn1'), S = VP.SILO;
  row(bn.sc.colliders.some(c => /silo/.test(c.what)) && !bs.sc.colliders.some(c => /silo/.test(c.what)) && S.e + S.r <= bn.sc.lot.size[0] / 2 && bn.d.model.TAGS.some(t => /^silo\./.test(t)), 'silo', 'the north barn’s stave silo, ' + (S.r * 2) + ' m across and ' + S.h + ' m to its eave, inside the lot, walled for a walker'); }

// 9. the look a file can show: no retired keyline on a silhouette edge, no half-transparent pixel, no dot by the kit's rule (none of its eight
//    neighbours has its colour) nor by main's (unlike its four side neighbours, with none or three or more of its corners like it)
const checker = (px, w, h) => { let k = 0; const same = (a, b) => px[a] === px[b] && px[a + 1] === px[b + 1] && px[a + 2] === px[b + 2] && px[a + 3] === px[b + 3];
  for (let y = 1; y < h - 1; y++) for (let x = 1; x < w - 1; x++) { const i = (y * w + x) * 4; if (!px[i + 3]) continue;
    if ([[-1, 0], [1, 0], [0, -1], [0, 1]].some(([dx, dy]) => same(i, ((y + dy) * w + x + dx) * 4))) continue;
    const c = [[-1, -1], [1, -1], [-1, 1], [1, 1]].filter(([dx, dy]) => same(i, ((y + dy) * w + x + dx) * 4)).length; if (c === 0 || c >= 3) k++; } return k; };
const look = (rgba, w, h) => { let key = 0, soft = 0; const dots = DSP.dots(rgba, w, h), A = (x, y) => x >= 0 && y >= 0 && x < w && y < h && rgba[(y * w + x) * 4 + 3] > 0;
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const i = (y * w + x) * 4, a = rgba[i + 3]; if (a !== 0 && a !== 255) soft++; if (!a || (A(x - 1, y) && A(x + 1, y) && A(x, y - 1) && A(x, y + 1))) continue;
    if (MB.OLD_KEYLINES.some(k => rgba[i] === k[0] && rgba[i + 1] === k[1] && rgba[i + 2] === k[2])) key++; } return { key, soft, dots, main: checker(rgba, w, h) }; };
{ let key = 0, soft = 0, dots = 0, main = 0; for (const f of pngs) { const { w, h, rgba } = CS.readPng(path.join(ART, f)), r = look(rgba, w, h); key += r.key; soft += r.soft; dots += r.dots; main += r.main; }
  row(key === 0 && soft === 0, 'no-outline', pngs.length + ' pictures: ' + key + ' keyline-coloured edge px, ' + soft + ' half-transparent px');
  row(dots === 0, 'no-dots kit', dots + ' scattered single px by the kit’s rule');
  row(main === 0, 'no-dots main', main + ' dots by main’s rule'); }

// 10. the records and the plan are read, never written: the bake names no file under Data but its manifest's sources
row(!/writeFileSync\([^)]*(DATA|PLAN)/.test(fs.readFileSync(path.join(KIT, 'bake.cjs'), 'utf8')), 'records-read-only', 'the bake writes nothing to the records or the ground plan');

console.log('RESULT  ' + (n - bad) + ' / ' + n + ' passed' + (bad ? ', ' + bad + ' FAILED' : ''));
process.exitCode = bad ? 1 : 0;
