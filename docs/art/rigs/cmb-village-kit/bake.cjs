'use strict';
/* bake.cjs: Cumberland's own village buildings and its two farms (round 11, the key-scene plan's question 13), one sprite each.
     node docs/art/rigs/cmb-village-kit/bake.cjs [outDir]
   Node 18+, built-ins only. No Unity, no browser. The pieces are cmbVillagePieces.js (Nine Mile Creek's house builder given Cumberland's
   recipes, through the houses kit's own call); each is drawn by the houses kit's picture step (cmb-houses-kit/bake.cjs: the marina kit's
   draw on NmcStores' rasteriser and main's flat light, the resort's dash cleanup, the pivot padding), at its row's facing, 32 px a metre,
   no outline, with a night picture of its window glass only (a barn has none: it is not lived in; lamps are the game's to light; each lamp's place is in the sidecar).

   Which rows. The store, the hall and the church are rows of the records (structure.cmb_store in keyscene.cmb_fork, structure.cmb_hall and
   structure.cmb_church in keyscene.cmb_village), drawn at their rows' facings. The two farmhouses and the two barns are lots of the ground
   plan (plan.json lots.farms) with no row in the records yet: each is drawn at its lot's facing (faces N 0, W 2, S 4, E 6, as the records
   count them) and its sidecar names the plan's structure and lot ids. No record is changed.

   Writes (the default outDir is Assets/_Project/Art/Sprites/Cumberland/Village; with another outDir no meta, sidecar or pin is written):
     CmbVillage_<name>.png (+ _glow) . cmbVillage.today.json . gameplay/<name>.gameplay.json . pins/sprites.tsv, rows.tsv, scripts.tsv */
const fs = require('fs'), path = require('path'), vm = require('vm'), crypto = require('crypto');
const HB = require('../cmb-houses-kit/bake.cjs'), MB = require('../cmb-marina-kit/bake.cjs'), RB = require('../cmb-resort-kit/bake.cjs'), LK = require('../cmb-marina-kit/lib/lampKinds.cjs');
const META = require('../cmb-marina-kit/lib/meta.cjs'), H = require('../nmc-shore-kit/lib/host.cjs'), KS = require('../nmc-shore-kit/lib/keyScene.cjs');
const KIT = __dirname, RIGS = path.resolve(KIT, '..'), ROOT = path.resolve(RIGS, '../../..');
const ART = 'Assets/_Project/Art/Sprites/Cumberland/Village', DATA = 'Assets/_Project/Data/KeyScenes/', PLAN = 'Assets/_Project/Data/Terrain/CumberlandGround/plan.json';
const SCRIPTS = HB.SCRIPTS.concat(['cmb-village-kit/cmbVillagePieces.js']), PPU = MB.PPU, SE = Math.sin(40 * Math.PI / 180), ERA = 'rustic';
const FACE = { N: 0, W: 2, S: 4, E: 6 };
const r3 = (v) => +(+v).toFixed(3), sha = (b) => crypto.createHash('sha256').update(b).digest('hex'), lf = (f) => Buffer.from(fs.readFileSync(f, 'utf8').replace(/\r\n/g, '\n'), 'utf8');
const rectPoly = (e0, e1, n0, n1) => [[r3(e0), r3(n0)], [r3(e1), r3(n0)], [r3(e1), r3(n1)], [r3(e0), r3(n1)]];

/* the seven buildings: the structure's id, where it comes from (a record row, or a plan lot), the kind and recipe that draws it */
const BUILDINGS = [
  { id: 'structure.cmb_store', from: 'row', scene: 'keyscene.cmb_fork', kind: 'cmbStore', recipe: 'store', options: {}, name: 'Store' },
  { id: 'structure.cmb_hall', from: 'row', scene: 'keyscene.cmb_village', kind: 'cmbHall', recipe: 'hall', options: {}, name: 'Hall' },
  { id: 'structure.cmb_church', from: 'row', scene: 'keyscene.cmb_village', kind: 'cmbChurch', recipe: 'church', options: {}, name: 'Church' },
  { id: 'structure.cmb_south_farmhouse', from: 'lot', kind: 'cmbFarmhouse', recipe: 'farmhouse1', options: { v: 1 }, name: 'Farmhouse_South' },
  { id: 'structure.cmb_north_farmhouse', from: 'lot', kind: 'cmbFarmhouse', recipe: 'farmhouse2', options: { v: 2 }, name: 'Farmhouse_North' },
  { id: 'structure.cmb_south_farm_barn', from: 'lot', kind: 'cmbBarn', recipe: 'barn1', options: { v: 1 }, name: 'Barn_South' },
  { id: 'structure.cmb_north_farm_barn', from: 'lot', kind: 'cmbBarn', recipe: 'barn2', options: { v: 2 }, name: 'Barn_North' },
];

function load() { const ctx = HB.load(); for (const f of SCRIPTS.slice(HB.SCRIPTS.length)) vm.runInContext(fs.readFileSync(path.join(RIGS, f), 'utf8'), ctx, { filename: f }); return ctx; }

function plan() { const ground = JSON.parse(fs.readFileSync(path.join(ROOT, PLAN), 'utf8')), lots = Object.values(ground.lots).flat(), recs = {}, scenes = [];
  const rec = (id) => { if (!recs[id]) { const file = DATA + 'KeyScene_' + id.replace('keyscene.', '') + '.asset', r = KS.read(path.join(ROOT, file)); recs[id] = r; scenes.push({ id, file, sha256Lf: sha(lf(path.join(ROOT, file))) }); } return recs[id]; };
  const sprites = BUILDINGS.map(b => { const lot = lots.find(l => l.building && l.building.id === b.id); if (!lot) throw new Error(b.id + ' is not a building of ' + PLAN);
    let row = null; if (b.from === 'row') { row = rec(b.scene).rows.find(r => r.id === b.id); if (!row) throw new Error(b.id + ' is not a row of ' + b.scene); }
    const dir = row ? row.dir : FACE[lot.faces]; if (dir !== FACE[lot.faces]) throw new Error(b.id + ': the row faces ' + dir + ', its lot ' + lot.faces);
    return Object.assign({}, b, { piece: b.kind, dir, ids: [b.id], rowDirs: [dir], scenes: row ? [b.scene] : [], first: row, building: true, layer: 'raised', lot: { id: lot.id, at: lot.at, z: lot.z, size: lot.size, faces: lot.faces, kind: lot.building.kind },
      at: row ? row.at : lot.at, z: row ? row.z : lot.z, name: 'CmbVillage_' + b.name }); });
  return { scenes, sprites, planSha256Lf: sha(lf(path.join(ROOT, PLAN))) }; }

/* how a walker meets each building: its walls, part by part, and the silo; what it stands on above the ground: the porches. In the
   piece's own frame */
function colliders(ctx, sp) { const VP = ctx.CmbVillagePieces, rec = VP.CMB_VILLAGE[sp.recipe].rec(), P = [];
  for (const p of rec.parts) if (!p.z0) P.push({ type: 'polygon', blocks: 'walk', what: 'the ' + p.id + '’s walls', pts: rectPoly(p.e0, p.e1, p.n0, p.n1) });
  if (sp.recipe === 'barn2') { const S = VP.SILO, k = 16; P.push({ type: 'polygon', blocks: 'walk', what: 'the silo', pts: Array.from({ length: k }, (_, i) => { const a = (i + 0.5) / k * 2 * Math.PI; return [r3(S.e + Math.cos(a) * S.r), r3(S.n + Math.sin(a) * S.r)]; }) }); }
  return P; }
function decks(ctx, sp) { const VP = ctx.CmbVillagePieces, rec = VP.CMB_VILLAGE[sp.recipe].rec();
  return (rec.porches || []).map((p, i) => ({ id: 'porch' + (i + 1), floor: r3(VP.FLOOR + (p.z || 0)), side: p.side || 'S', pts: rectPoly(p.e0, p.e1, p.n0, p.n1) })); }
/* the walled footprint (parts and porches) and the silo, in the piece's frame, for the lot check */
function extent(ctx, sp) { const VP = ctx.CmbVillagePieces, rec = VP.CMB_VILLAGE[sp.recipe].rec(), boxes = rec.parts.map(p => [p.e0, p.e1, p.n0, p.n1]).concat((rec.porches || []).map(p => [p.e0, p.e1, p.n0, p.n1]));
  if (sp.recipe === 'barn2') { const S = VP.SILO; boxes.push([S.e - S.r, S.e + S.r, S.n - S.r, S.n + S.r]); }
  return { e: [Math.min(...boxes.map(b => b[0])), Math.max(...boxes.map(b => b[1]))], n: [Math.min(...boxes.map(b => b[2])), Math.max(...boxes.map(b => b[3]))] }; }

function sidecar(ctx, sp, pic) { const { d, f } = pic, VP = ctx.CmbVillagePieces, R = VP.CMB_VILLAGE[sp.recipe], K = ctx.NmcStores.KINDS[sp.kind], cols = colliders(ctx, sp), dk = decks(ctx, sp), bb = RB.boundsOf(d.model);
  const toPx = (e, n, z) => MB.toPx(f, sp.dir, e, n, z), body = cols.filter(c => !/silo/.test(c.what)), south = Math.min(...body.flatMap(c => c.pts.map(p => p[1])));
  const lights = d.lamps.map(l => ({ at: [r3(-l.p[0]), r3(-l.p[1]), r3(l.p[2])], px: toPx(-l.p[0], -l.p[1], l.p[2]), ...LK.kindOf(l, 'incandescent'), intensity: r3(l.I), reachM: r3(l.r), when: 'night', castsShadows: true }));
  const stations = d.st.map(s => ({ id: s.id, verb: s.verb, at: (s.at || []).map(r3), stand: (s.stand || []).map(r3), px: s.at ? toPx(s.at[0], s.at[1], s.at[2]) : null }));
  const wins = R.dark ? 0 : new Set(d.EM.filter(n => /^win/.test(n || ''))).size, X = extent(ctx, sp);
  return { schema: 'hidden-harbours/cmb-village-piece@1', generatedBy: 'cmb-village-kit/bake.cjs, CmbVillagePieces ' + VP.revision, key: sp.name, piece: sp.piece, kind: sp.kind, name: R.label, defType: 'SetPieceDef',
    scenes: sp.scenes, ids: sp.ids, record: sp.first ? 'a row of ' + sp.scenes[0] : 'none yet: a lot of the ground plan (' + sp.lot.id + '), no key-scene row', lot: sp.lot,
    units: 'metres, the piece’s own frame: +e east, +n north, +z up from its ground point (the pivot); the show face south, turned to the sprite’s facing',
    sprite: { file: sp.name + '.png', w: f.w, h: f.h, pivotPx: [f.px, f.py], pivotUnity: [+(f.px / f.w).toFixed(6), +((f.h - f.py) / f.h).toFixed(6)], ppu: PPU, dir: sp.dir, glow: f.night ? sp.name + '_glow.png' : null, drawnAt: sp.first ? 'the row’s own facing' : 'the lot’s facing' },
    size: d.dims, bounds: bb, foot: [0, 0], footprint: K.foot, walled: { e: X.e.map(r3), n: X.n.map(r3) }, layer: sp.layer, walk: 'solid', mount: 'ground', colliders: cols, decks: dk,
    sort: { southEdgeM: r3(south), pivotYOffsetUnits: r3(south * SE), note: 'YSortSprite.SortPivotYOffset: the foot of the building’s south wall (porches and steps are in front of it), in the piece’s own frame before its facing. A row with its own SortY in the record overrides this.' },
    stations, options: sp.options, boards: [], era: LK.eraFor(ERA, sp, lights, []),
    light: { emitters: [...new Set(d.EM.filter(Boolean).map(n => n.split(':')[0]))].filter(e => !(R.dark && e === 'win')), dark: R.dark ? 'a barn: no night picture, its windows stay unlit' : undefined, when: lights.length || f.night ? 'dusk to dawn (the game’s lamp rule)' : 'none', lights },
    building: { door: d.door ? { at: [r3(d.door.e), r3(d.door.n), r3(d.door.z)], facing: d.door.facing, px: toPx(d.door.e, d.door.n, d.door.z) } : null, glowingWindows: wins, floor: r3(d.dims && d.dims.floor || 0),
      form: R.label, storeys: R.storeys, names: 'none: the plan gives it no name, so it has no name board', interiorNote: 'Exteriors only in this lane: the interior is not drawn.' } }; }

function bake(outDir, opts) { opts = opts || {}; const real = !!opts.real, ctx = load(), P = plan(), t0 = Date.now(), files = {}, sidecars = {}, gdir = path.join(KIT, 'gameplay'), pdir = path.join(KIT, 'pins');
  fs.mkdirSync(outDir, { recursive: true }); if (real) { fs.mkdirSync(gdir, { recursive: true }); fs.mkdirSync(pdir, { recursive: true }); for (const f of fs.readdirSync(gdir)) if (f.endsWith('.gameplay.json')) fs.unlinkSync(path.join(gdir, f)); }
  const put = (name, w, h, rgba, rects) => { const file = path.join(outDir, name + '.png'), bytes = H.png(w, h, rgba); fs.writeFileSync(file, bytes); files[name + '.png'] = { w, h, sha256: sha(bytes) };
    if (real) fs.writeFileSync(file + '.meta', META.sheetMeta(META.readOr(file + '.meta'), rects)); };
  for (const sp of P.sprites) { const pic = HB.picture(ctx, sp), { f } = pic; if (ctx.CmbVillagePieces.CMB_VILLAGE[sp.recipe].dark) { f.night = null; f.lit = 0; } const rect = (nm) => [{ name: nm, x: 0, y: 0, w: f.w, h: f.h, pivotX: +(f.px / f.w).toFixed(6), pivotY: +((f.h - f.py) / f.h).toFixed(6) }];
    put(sp.name, f.w, f.h, f.day, rect(sp.name)); if (f.night) put(sp.name + '_glow', f.w, f.h, f.night, rect(sp.name + '_glow'));
    const sc = sidecar(ctx, sp, pic), text = JSON.stringify(sc, null, 1) + '\n'; sp.f = f; sp.lightCount = sc.light.lights.length; sidecars[sp.name + '.gameplay.json'] = sha(Buffer.from(text, 'utf8'));
    if (real) fs.writeFileSync(path.join(gdir, sp.name + '.gameplay.json'), text);
    console.log('BAKED ' + sp.name + ' ' + f.w + 'x' + f.h + ' pivot ' + f.px + ',' + f.py + ' dir ' + sp.dir + (f.night ? ' +glow (' + f.lit + ' px)' : '') + ' lights ' + sp.lightCount + (f.dashes ? '  (' + f.dashes + ' dash px)' : '')); }
  const VP = ctx.CmbVillagePieces;
  const today = { schema: 'hidden-harbours/cmb-village-today@1',
    note: 'Cumberland’s own village buildings and its two farms (round 11), one sprite each: the store, the hall and the church at their record rows’ facings, the farmhouses and barns at their plan lots’ facings (no record row yet). Written by bake.cjs; do not edit by hand.',
    kit: { folder: 'docs/art/rigs/cmb-village-kit', scripts: SCRIPTS.map(f => ({ path: f, sha256Lf: sha(lf(path.join(RIGS, f))) })), revisions: { NmcStores: ctx.NmcStores.revision, CmbHousesPieces: ctx.CmbHousesPieces.revision, CmbVillagePieces: VP.revision } },
    bake: { sky: MB.BAKE_SKY, lit: 0, outline: false, edgeStep: MB.EDGE_STEP, picture: 'cmb-houses-kit/bake.cjs picture()', ppu: PPU, night: '_glow: window glass only', importSizeCap: 4096, era: ERA },
    plan: { file: PLAN, sha256Lf: P.planSha256Lf }, scenes: P.scenes,
    sprites: P.sprites.map(sp => ({ name: sp.name, kind: sp.kind, recipe: sp.recipe, dir: sp.dir, file: sp.name + '.png', w: sp.f.w, h: sp.f.h, pivotPx: [sp.f.px, sp.f.py], glow: sp.f.night ? sp.name + '_glow.png' : null, sidecar: 'gameplay/' + sp.name + '.gameplay.json', lights: sp.lightCount })),
    rows: P.sprites.map(sp => ({ id: sp.id, from: sp.from, scene: sp.scenes[0] || null, lot: sp.lot.id, sprite: sp.name, at: sp.at, z: sp.z, dir: sp.dir })), files, sidecars };
  const tf = path.join(outDir, 'cmbVillage.today.json'); fs.writeFileSync(tf, JSON.stringify(today, null, 1) + '\n');
  if (real) { const sh = (n) => (files[n] || {}).sha256 || '-';
    fs.writeFileSync(path.join(pdir, 'sprites.tsv'), ['sprite\tkind\trecipe\tdir\tw\th\tpivotX\tpivotY\tpngSha256\tglowSha256\tsidecarSha256\tlights\tfrom'].concat(P.sprites.map(sp => [sp.name, sp.kind, sp.recipe, sp.dir, sp.f.w, sp.f.h, sp.f.px, sp.f.py, sh(sp.name + '.png'), sh(sp.name + '_glow.png'), sidecars[sp.name + '.gameplay.json'], sp.lightCount, sp.from].join('\t'))).join('\n') + '\n');
    fs.writeFileSync(path.join(pdir, 'rows.tsv'), ['id\tsprite\tfrom\tscene\tlot'].concat(today.rows.map(r => [r.id, r.sprite, r.from, r.scene || '-', r.lot].join('\t'))).join('\n') + '\n');
    fs.writeFileSync(path.join(pdir, 'scripts.tsv'), ['path\tsha256Lf'].concat(today.kit.scripts.map(s => s.path + '\t' + s.sha256Lf), P.scenes.map(s => s.file + '\t' + s.sha256Lf), [PLAN + '\t' + P.planSha256Lf]).join('\n') + '\n');
    fs.writeFileSync(tf + '.meta', META.textMeta(META.readOr(tf + '.meta'))); fs.writeFileSync(outDir + '.meta', META.folderMeta(META.readOr(outDir + '.meta')));
    for (const f of fs.readdirSync(outDir)) if (f.endsWith('.png') && !files[f]) { fs.unlinkSync(path.join(outDir, f)); if (fs.existsSync(path.join(outDir, f + '.meta'))) fs.unlinkSync(path.join(outDir, f + '.meta')); console.log('REMOVED ' + f); } }
  console.log('DONE ' + P.sprites.length + ' sprites in ' + ((Date.now() - t0) / 1000).toFixed(1) + ' s' + (real ? '' : ' (a scratch out dir: no metas, sidecars or pins)'));
  return today; }

if (require.main === module) { const arg = process.argv[2]; bake(path.resolve(arg || path.join(ROOT, ART)), { real: !arg }); }
module.exports = { ART, SCRIPTS, BUILDINGS, FACE, ERA, load, plan, colliders, decks, extent, sidecar, bake };
