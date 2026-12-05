'use strict';
/* bake.cjs: the north beach's pieces and the marina point's rock (Cumberland, Group D), the ones no kit already draws.
     node docs/art/rigs/cmb-shore-kit/bake.cjs [outDir]
   Node 18+, built-ins only. No Unity, no browser. The course's bake (cmb-course-kit/bake.cjs), for the shore: reads the north beach's
   record (keyscene.cmb_north_beach) and the marina's (keyscene.cmb_marina, its point's ledges and bank only), draws every row whose piece
   cmbShorePieces.js builds through NmcStores' rasteriser (CoastalPass.light, the fixed 40 degree camera, 32 px = 1 m) under the bake sky
   every Nine Mile Creek sheet uses, the silhouette stepped one tone darker in place of an outline, every scattered single pixel taken out
   (the marina's finish()), the sky's share one flat value a face and the short dashes the sun's map leaves taken out (the resort's
   flatSky and cleanDashes, here on the roofs and the thin timber and steel too), and writes:
     <outDir>/<Sprite>.png          the piece, cropped, its pivot the record's ground point
     <outDir>/<Sprite>_glow.png     for the canteen and the change huts: their window glass as it glows after dark, in three flat steps,
                                    and nothing else (the game lights every lamp); the same size and pivot (drawn over the day sprite)
     <outDir>/cmbShore.today.json   the manifest: script hashes, the records' hashes, every row -> its sprite, its place, its sort line,
                                    each board's corners, every PNG's and sidecar's sha256
     gameplay/<Sprite>.gameplay.json  the sidecar (beside this script): size, foot, colliders, decks, sort line, stations, lights, boards
     pins/*.tsv                     plain tables a test reads without a JSON parser
   Rows that draw the same picture share one sprite. The CANTEEN board is drawn on the canteen: its row points at the canteen's sprite.
   The canteen and the change huts face east to the beach in the record (facing 6); this camera never shows an east wall, so they are
   drawn facing the camera (facing 4), each square on its record footprint, their hatch, board and doors in sight; the rows keep facing 6.
   The beach stairs are laid on the bank's own profile (STAIRS). The umbrellas and the towels come in two colourways, odd rows A, even B.
   Each float of the swimming line carries the rope to the next float north; the northmost carries none.
   A .meta is written once (fresh GUID) and on a re-bake only its rects and pivots change. The default outDir is
   Assets/_Project/Art/Sprites/Cumberland/Shore; with another outDir no meta, sidecar or pin is written. */
const fs = require('fs'), path = require('path'), vm = require('vm'), crypto = require('crypto');
const LK = require('../cmb-marina-kit/lib/lampKinds.cjs'), MB = require('../cmb-marina-kit/bake.cjs'), RB = require('../cmb-resort-kit/bake.cjs'), CB = require('../cmb-course-kit/bake.cjs'), H = require('../nmc-shore-kit/lib/host.cjs'), KS = require('../nmc-shore-kit/lib/keyScene.cjs'), META = require('../cmb-marina-kit/lib/meta.cjs');
const KIT = __dirname, RIGS = path.resolve(KIT, '..'), ROOT = path.resolve(RIGS, '../../..');
const ART = 'Assets/_Project/Art/Sprites/Cumberland/Shore', DATA = 'Assets/_Project/Data/KeyScenes/';
const SCENES = [{ id: 'keyscene.cmb_north_beach', file: DATA + 'KeyScene_cmb_north_beach.asset' }, { id: 'keyscene.cmb_marina', file: DATA + 'KeyScene_cmb_marina.asset' }];
const SCRIPTS = CB.SCRIPTS.concat(['cmb-shore-kit/cmbShorePieces.js']);
const PPU = MB.PPU, SE = Math.sin(40 * Math.PI / 180), SUN_RES = RB.SUN_RES;
/* the faces whose short dashes and specks are cleaned (the resort's cleanDashes): the roofs, and the thin timber and steel the sun's map
   dashes the same way: the stairs' rails, posts and stringers, the snow fence, the lifeguard chair's frame */
const FACES = /^(roof|stair\.(rail|post|stringer)|fence\.|chair\.(leg|brace|rung|arm|backPost))/;
const r3 = (v) => +(+v).toFixed(3), sha = (b) => crypto.createHash('sha256').update(b).digest('hex'), lf = (f) => Buffer.from(fs.readFileSync(f, 'utf8').replace(/\r\n/g, '\n'), 'utf8');
const rectPoly = (e0, e1, n0, n1) => [[r3(e0), r3(n0)], [r3(e1), r3(n0)], [r3(e1), r3(n1)], [r3(e0), r3(n1)]];
const num = (id) => +(/_(\d+)$/.exec(id) || [0, 0])[1];
/* a map vector into a row's frame at facing dir (the frame turned dir x 45 degrees; at facing 4 the frame is the map) */
const frameOf = (dir) => { const th = dir * Math.PI / 4, ct = Math.cos(th), st = Math.sin(th); return (w) => [-(ct * w[0] + st * w[1]), -(-st * w[0] + ct * w[1])]; };

/* the stairs down the bank: the ground under their line, sampled each metre from the plan's height texture (as the record's own z were,
   cmb_key_scenes.py ground(): Assets/_Project/Data/Terrain/CumberlandGround/CumberlandSeabed_HeightTex_plan.png), and the run laid on it:
   a boardwalk where the bank top falls gently, a flight, a landing where the bank steepens, a flight to the sand. Map x along the row's
   line (y -246); the z of each end read off the profile */
const STAIRS = { 'structure.cmb_beach_stairs': { along: 'x', ground: [[41, 6.0], [42, 5.91], [43, 5.76], [44, 5.56], [45, 5.3], [46, 5.01], [47, 4.67], [48, 4.3], [49, 3.92], [50, 3.52]],
  plan: [['walk', 41, 43.5], ['flight', 43.5, 45.9, 4], ['landing', 45.9, 46.7], ['flight', 46.7, 50, 8]] } };
const gAt = (G, x) => { for (let i = 0; i + 1 < G.length; i++) { const [xa, za] = G[i], [xb, zb] = G[i + 1]; if (x >= xa && x <= xb) return za + (zb - za) * (x - xa) / (xb - xa); } throw new Error('the stairs\' profile does not reach x ' + x); };
function stairsOpts(r) { const S = STAIRS[r.id]; if (!S) throw new Error(r.id + ': no profile in STAIRS'); const fo = frameOf(r.dir), n = (x) => r3(fo([x - r.at[0], 0])[1]), z = (x) => r3(gAt(S.ground, x) - r.z);
  let land = null; const segs = S.plan.map(([kind, a, b, risers]) => { if (kind === 'landing') { land = z(a); return [kind, n(a), n(b), land, land]; } const z0 = land != null && kind === 'flight' ? land : z(a); land = null; return kind === 'flight' ? [kind, n(a), n(b), z0, z(b), risers] : [kind, n(a), n(b), z0, z(b)]; });
  return { w: +r.options['cmb.size'][0], segs, ground: S.ground.map(([x, zz]) => [n(x), r3(zz - r.z)]) }; }

/* each building's era (the owner's round 7, 2026-12-05: signs and lamps follow the building's own age and look): the canteen is an
   old seasonal shack and the change huts are as old, so they are rustic: a painted board, lit by warm incandescent goosenecks. Written
   into the sidecar of every building and every piece with a lamp or a board; the bake stops if a lamp does not fit its piece's era. */
const ERA = { cmbCanteen: 'rustic', cmbChangeHut: 'rustic' };
/* record piece -> the kind that draws it, its sprite's name, its options; face: the one facing it is drawn at; building: a building's
   sidecar block; layer: 'floor' for a piece that lies on the ground and is walked over */
const PIECES = {
  canteen: { kind: 'cmbCanteen', face: 4, name: () => 'Canteen', building: true },
  changeHut: { kind: 'cmbChangeHut', face: 4, building: true, opts: (r) => ({ v: /toilet/.test(String(r.options['cmb.name'])) ? 1 : 2 }), name: (o) => 'ChangeHut_' + o.v },
  beachStairs: { kind: 'cmbBeachStairs', walk: 'stairs', opts: stairsOpts, name: () => 'BeachStairs' },
  lifeguardChair: { kind: 'cmbLifeguardChair', name: () => 'LifeguardChair' },
  beachUmbrella: { kind: 'cmbBeachUmbrella', opts: (r) => ({ c: num(r.id) % 2 ? 'A' : 'B' }), name: (o) => 'BeachUmbrella_' + o.c },
  beachTowel: { kind: 'cmbBeachTowel', layer: 'floor', walk: 'on', opts: (r) => ({ c: num(r.id) % 2 ? 'A' : 'B' }), name: (o) => 'BeachTowel_' + o.c },
  duneFence: { kind: 'cmbDuneFence', name: () => 'DuneFence' },
  swimBuoy: { kind: 'cmbSwimBuoy', walk: 'none: in the water', opts: (r, rows) => { const next = rows.filter(q => q.piece === 'swimBuoy' && Math.abs(q.at[0] - r.at[0]) < 0.5 && q.at[1] > r.at[1] + 0.5).sort((a, b) => a.at[1] - b.at[1])[0];
    return next ? { rope: 1, L: r3(next.at[1] - r.at[1]) } : { rope: 0 }; }, name: (o) => 'SwimBuoy' + (o.rope ? '' : '_end') },
  ledge: { kind: 'cmbLedge', opts: (r) => ({ v: (num(r.id) - 1) % 3 }), name: (o) => 'Ledge_' + o.v },
  bankFace: { kind: 'cmbBankFace', opts: (r) => { const s = r.options['cmb.size']; return { L: +s[0], d: +s[1], h: +s[2], seed: num(r.id) }; }, name: (o) => 'BankFace_' + o.seed },
};
/* rows drawn on the canteen: the row -> the canteen's row, what it is there and its id */
const ON_HOST = { 'prop.cmb_canteen_sign': ['structure.cmb_beach_canteen', 'board', 'canteen'] };

function load() { const ctx = CB.load(); vm.runInContext(fs.readFileSync(path.join(RIGS, SCRIPTS[SCRIPTS.length - 1]), 'utf8'), ctx, { filename: SCRIPTS[SCRIPTS.length - 1] }); return ctx; }

// ---- the rows, and the pictures they need --------------------------------------------------------------------------------------------
function plan() {
  const scenes = SCENES.map(s => { const rec = KS.read(path.join(ROOT, s.file)); if (rec.id !== s.id) throw new Error(s.file + ' is ' + rec.id); return { id: s.id, file: s.file, rec, sha256Lf: sha(lf(path.join(ROOT, s.file))) }; });
  const sprites = [], byKey = new Map(), rows = [], onHost = [], elsewhere = [];
  const want = (P, r, dir, options) => { const key = P.kind + '|' + dir + '|' + JSON.stringify(options); let sp = byKey.get(key);
    if (!sp) { sp = { piece: r.piece, kind: P.kind, dir, options, building: !!P.building, layer: P.layer || 'raised', walk: P.walk || null, base: P.name(options, r), ids: [], rowDirs: [], scenes: [], first: r }; byKey.set(key, sp); sprites.push(sp); }
    return sp; };
  for (const s of scenes) for (const r of s.rec.rows) { const P = PIECES[r.piece], group = String(r.options['cmb.artGroup'] || '');
    if (ON_HOST[r.id]) { const [host, what, id] = ON_HOST[r.id]; onHost.push({ row: r, scene: s.id, host, what, id }); continue; }
    if (!P) { if (group === 'D') elsewhere.push({ id: r.id, scene: s.id, piece: r.piece, group, drawnBy: r.options['cmb.reuse'] ? 'reused: ' + r.options['cmb.reuse'] : r.kit }); continue; }
    const options = P.opts ? P.opts(r, s.rec.rows) : {}, dir = P.face != null ? P.face : r.dir, sp = want(P, r, dir, options);
    sp.ids.push(r.id); sp.rowDirs.push(r.dir); if (!sp.scenes.includes(s.id)) sp.scenes.push(s.id); rows.push({ row: r, scene: s.id, sp }); }
  for (const sp of sprites) { const same = sprites.filter(q => q.base === sp.base); sp.name = 'CmbShore_' + sp.base + (same.length > 1 ? '_d' + sp.dir : ''); }
  sprites.sort((a, b) => a.name < b.name ? -1 : a.name > b.name ? 1 : 0);
  return { scenes, sprites, rows, onHost, elsewhere };
}

// ---- one picture -------------------------------------------------------------------------------------------------------------------
function picture(ctx, sp) { ctx.frames = []; const d = MB.draw(ctx, sp), dashes = RB.cleanDashes(d, ctx.frames.find(fr => fr.W === d.w && fr.H === d.h), FACES), f = RB.padToPivot(MB.finish(d)), x = RB.extras(ctx, sp); f.dashes = dashes; return { d, f, boards: x.boards, fronts: x.fronts }; }

/* how a walker meets the piece: the buildings on their walls, the stairs on their rails (open at the head and the foot), a ledge on its
   lowest beds' outlines, the bank on its face's foot; a towel is walked over and a float is in the water; the rest on their foot */
function colliders(ctx, sp) { const K = ctx.NmcStores.KINDS[sp.kind], o = sp.options, P = [], add = (pts, what) => P.push({ type: 'polygon', blocks: 'walk', what, pts });
  switch (sp.kind) {
    case 'cmbBeachStairs': { const hw = (o.w || 1.4) / 2, ns = o.segs.flatMap(s => [s[1], s[2]]), n0 = Math.min(...ns), n1 = Math.max(...ns); for (const sg of [-1, 1]) add(rectPoly(sg * (hw + 0.06) - 0.05, sg * (hw + 0.06) + 0.05, n0, n1), 'the rail'); break; }
    case 'cmbLedge': { const SP = ctx.CmbShorePieces; SP.LEDGES[o.v].forEach(([e, n, a, b, k, j, rot, z0], i) => { if (z0 === 0) add(SP.lib.outline(e, n, a, b, k, j, rot, 17 * o.v + i).map(p => [r3(p[0]), r3(p[1])]), 'the ledge'); }); break; }
    case 'cmbBankFace': add(rectPoly(-(o.L || 20) / 2, (o.L || 20) / 2, -0.45, o.d || 1), 'the bank’s face'); break;
    case 'cmbBeachTowel': case 'cmbSwimBuoy': break;
    default: add(rectPoly(K.foot[0], K.foot[1], K.foot[2], K.foot[3]), K.label.toLowerCase());
  }
  return P; }
/* what a walker stands on above the ground: the canteen's pad, the shower's duckboard, the stairs' walk, flights and landing */
function decks(ctx, sp) { const o = sp.options, D = [];
  if (sp.kind === 'cmbCanteen') D.push({ id: 'pad', floor: 0.03, pts: rectPoly(-2.6, 2.6, -3.0, -2.05) });
  else if (sp.kind === 'cmbChangeHut' && o.v === 2) D.push({ id: 'duckboard', floor: 0.07, pts: rectPoly(0.9, 1.85, -2.45, -1.65) });
  else if (sp.kind === 'cmbBeachStairs') { const hw = (o.w || 1.4) / 2; o.segs.forEach(([kind, n0, n1, z0, z1], i) => D.push({ id: kind + (i + 1), floor: kind === 'landing' ? z0 : [z0, z1], stairs: kind === 'flight', pts: rectPoly(-hw, hw, n1, n0) })); }
  return D; }

function sidecar(ctx, sp, pic, onHost) {
  const { d, f } = pic, first = sp.first, cols = colliders(ctx, sp), dk = decks(ctx, sp), bb = RB.boundsOf(d.model), K = ctx.NmcStores.KINDS[sp.kind];
  const solid = cols.flatMap(c => c.pts.map(p => p[1])), south = solid.length ? Math.min(...solid) : K.foot[2];
  const toPx = (e, n, z) => MB.toPx(f, sp.dir, e, n, z);
  const lights = d.lamps.map(l => ({ at: [r3(-l.p[0]), r3(-l.p[1]), r3(l.p[2])], px: toPx(-l.p[0], -l.p[1], l.p[2]), ...LK.kindOf(l), intensity: r3(l.I), reachM: r3(l.r), when: 'night', castsShadows: true }));
  const stations = d.st.map(s => ({ id: s.id, verb: s.verb, at: (s.at || []).map(r3), stand: (s.stand || []).map(r3), px: s.at ? toPx(s.at[0], s.at[1], s.at[2]) : null }));
  const hosted = (what, id) => onHost.filter(o => o.what === what && o.id === id && sp.ids.includes(o.host)).map(o => o.row.id);
  const seen = (face) => (face === 'N' ? -1 : 1) * Math.cos(sp.dir * Math.PI / 4) < 0;
  const boards = pic.boards.map(b => ({ id: b.id, rows: hosted('board', b.id), face: b.face || 'S', seen: seen(b.face || 'S'), words: b.words === undefined ? null : b.words, waitingFor: b.waiting === undefined ? null : b.waiting,
    lettering: b.words ? 'painted on the board in this sprite, one art pixel a pixel' : 'none: the board is drawn blank; the name goes on as a layer of its own over these corners once the owner gives it',
    cornersM: b.corners.map(c => c.map(r3)), cornersPx: b.corners.map(c => toPx(c[0], c[1], c[2])) }));
  const rowDirs = [...new Set(sp.rowDirs)].sort();
  const side = { schema: 'hidden-harbours/cmb-shore-piece@1', generatedBy: 'cmb-shore-kit/bake.cjs, CmbShorePieces ' + ctx.CmbShorePieces.revision, key: sp.name, piece: sp.piece, kind: sp.kind,
    name: K.label, defType: 'SetPieceDef', scenes: sp.scenes, ids: sp.ids, reuses: null,
    units: 'metres, the piece’s own frame: +e east, +n north, +z up from its ground point (the pivot); the show face south, turned to the sprite’s facing',
    sprite: { file: sp.name + '.png', w: f.w, h: f.h, pivotPx: [f.px, f.py], pivotUnity: [+(f.px / f.w).toFixed(6), +((f.h - f.py) / f.h).toFixed(6)], ppu: PPU, dir: sp.dir, glow: f.night ? sp.name + '_glow.png' : null,
      rowFacings: rowDirs, drawnAt: rowDirs.length && rowDirs.some(r => r !== sp.dir) ? 'facing the camera, not the rows’ facing: this camera never shows an east wall, and the front (the hatch, the board, the doors) would stand edge on; square on the record’s footprint' : 'the rows’ own facing' },
    size: d.dims, bounds: bb, foot: [0, 0], footprint: K.foot, layer: sp.layer, walk: sp.walk || (cols.length ? 'solid' : 'open'), mount: first.standsOn || 'ground', colliders: cols, decks: dk,
    sort: { southEdgeM: r3(south), pivotYOffsetUnits: r3(south * SE), note: 'YSortSprite.SortPivotYOffset: the foot of its southmost solid edge, in the piece’s own frame before its facing. A row with its own SortY in the record overrides this.' },
    stations, options: sp.options, boards, era: LK.eraFor(ERA[sp.kind], sp, lights, boards),
    light: { emitters: [...new Set(d.EM.filter(Boolean).map(n => n.split(':')[0]))], when: lights.length || f.night ? 'dusk to dawn (the game’s lamp rule)' : 'none', lights } };
  if (sp.kind === 'cmbBeachStairs') side.ground = { profile: sp.options.ground, note: 'the bank under the stairs’ line, sampled each metre from the plan’s height texture, in the piece’s frame (n, z): the posts and piles stop on it' };
  if (sp.building) { const wins = new Set(d.EM.filter(n => /^win/.test(n || ''))).size; side.building = { door: d.door ? { at: [r3(d.door.e), r3(d.door.n), r3(d.door.z)], facing: d.door.facing, px: toPx(d.door.e, d.door.n, d.door.z) } : null, glowingWindows: wins,
    storeys: 1, kitchen: first.options['cmb.kitchen'] || null, bathroom: first.options['cmb.bathroom'] || null, holds: first.options['cmb.holds'] || null,
    windows: sp.kind === 'cmbCanteen' ? 'the hatch’s sliding window, two panes; a window in the west end (edge on to the camera)' : 'a frosted light over each door',
    interiorNote: 'Exteriors only in this lane: the interior is not drawn.' }; }
  return side; }

function drawAll(ctx, P, log) { return P.sprites.map(sp => { const pic = picture(ctx, sp); if (log) log(sp, pic.f); return Object.assign({ sp }, pic); }); }

function bake(outDir, opts) { opts = opts || {}; const real = !!opts.real, ctx = load(), P = plan(), t0 = Date.now(), files = {}, sidecars = {}, gdir = path.join(KIT, 'gameplay'), pdir = path.join(KIT, 'pins');
  fs.mkdirSync(outDir, { recursive: true }); if (real) { fs.mkdirSync(gdir, { recursive: true }); fs.mkdirSync(pdir, { recursive: true }); for (const f of fs.readdirSync(gdir)) if (f.endsWith('.gameplay.json')) fs.unlinkSync(path.join(gdir, f)); }
  const put = (name, w, h, rgba, rects) => { const file = path.join(outDir, name + '.png'), bytes = H.png(w, h, rgba); fs.writeFileSync(file, bytes); files[name + '.png'] = { w, h, sha256: sha(bytes) };
    if (real) fs.writeFileSync(file + '.meta', META.sheetMeta(META.readOr(file + '.meta'), rects)); };
  const done = drawAll(ctx, P, (sp, f) => console.log('BAKED ' + sp.name + ' ' + f.w + 'x' + f.h + ' pivot ' + f.px + ',' + f.py + (f.night ? ' +glow (' + f.lit + ' px)' : '') + '  x' + sp.ids.length + (f.dashes ? '  (' + f.dashes + ' dash px)' : '')));
  for (const { sp, d, f, boards, fronts } of done) { const rect = (nm) => [{ name: nm, x: 0, y: 0, w: f.w, h: f.h, pivotX: +(f.px / f.w).toFixed(6), pivotY: +((f.h - f.py) / f.h).toFixed(6) }];
    put(sp.name, f.w, f.h, f.day, rect(sp.name)); if (f.night) put(sp.name + '_glow', f.w, f.h, f.night, rect(sp.name + '_glow'));
    const sc = sidecar(ctx, sp, { d, f, boards, fronts }, P.onHost), text = JSON.stringify(sc, null, 1) + '\n'; sp.lightCount = sc.light.lights.length; sp.boards = sc.boards; sidecars[sp.name + '.gameplay.json'] = sha(Buffer.from(text, 'utf8'));
    if (real) fs.writeFileSync(path.join(gdir, sp.name + '.gameplay.json'), text); sp.f = f; }
  const canteen = P.sprites.find(s => s.kind === 'cmbCanteen');
  const today = { schema: 'hidden-harbours/cmb-shore-today@1',
    note: 'The new pieces of keyscene.cmb_north_beach and of keyscene.cmb_marina’s point as baked: one sprite per distinct picture, each row pointing at its sprite; the CANTEEN board at the canteen. Written by bake.cjs; do not edit by hand.',
    kit: { folder: 'docs/art/rigs/cmb-shore-kit', scripts: SCRIPTS.map(f => ({ path: f, sha256Lf: sha(lf(path.join(RIGS, f))) })), revisions: { NmcStores: ctx.NmcStores.revision, CmbMarinaPieces: ctx.CmbMarinaPieces.revision, CmbResortPieces: ctx.CmbResortPieces.revision, CmbCoursePieces: ctx.CmbCoursePieces.revision, CmbShorePieces: ctx.CmbShorePieces.revision } },
    bake: { sky: MB.BAKE_SKY, lit: 0, outline: false, edgeStep: MB.EDGE_STEP, sunRes: SUN_RES, skyShare: 'one flat value a face (flatSky)', dashFaces: String(FACES), ppu: PPU, facing: 'each row’s own Dir (but see sprites[].drawnAt)', night: '_glow', importSizeCap: 4096 },
    scenes: P.scenes.map(s => ({ id: s.id, file: s.file, sha256Lf: s.sha256Lf, placed: s.rec.placed, rows: s.rec.rows.length })),
    sprites: P.sprites.map(sp => ({ name: sp.name, piece: sp.piece, kind: sp.kind, dir: sp.dir, file: sp.name + '.png', w: sp.f.w, h: sp.f.h, pivotPx: [sp.f.px, sp.f.py], glow: sp.f.night ? sp.name + '_glow.png' : null, sidecar: 'gameplay/' + sp.name + '.gameplay.json', rows: sp.ids.length, opaque: sp.f.opaque })),
    rows: P.rows.map(({ row, scene, sp }) => Object.assign({ id: row.id, scene, sprite: sp.name }, sp.dir !== row.dir ? { drawnAt: sp.dir } : {},
      { at: row.at, z: row.z, dir: row.dir, standsOn: row.standsOn || 'ground', sortY: row.hasSortY ? row.sortY : null })),
    onCanteen: P.onHost.map(o => { const b = (canteen.boards || []).find(q => q.id === o.id); return { id: o.row.id, scene: o.scene, drawnOn: o.host, sprite: canteen.name, what: o.what, part: o.id, words: b ? b.words : null, waitingFor: b ? b.waitingFor : null }; }),
    notBakedHere: P.elsewhere, files, sidecars };
  const tf = path.join(outDir, 'cmbShore.today.json'); fs.writeFileSync(tf, JSON.stringify(today, null, 1) + '\n');
  if (real) { const sh = (n) => (files[n] || {}).sha256 || '-';
    fs.writeFileSync(path.join(pdir, 'sprites.tsv'), ['sprite\tpiece\tdir\tw\th\tpivotX\tpivotY\tpngSha256\tglowSha256\tsidecarSha256\tbuilding\tlights\trows'].concat(P.sprites.map(sp => [sp.name, sp.piece, sp.dir, sp.f.w, sp.f.h, sp.f.px, sp.f.py, sh(sp.name + '.png'), sh(sp.name + '_glow.png'), sidecars[sp.name + '.gameplay.json'], sp.building ? 1 : 0, sp.lightCount, sp.ids.length].join('\t'))).join('\n') + '\n');
    fs.writeFileSync(path.join(pdir, 'rows.tsv'), ['id\tsprite'].concat(today.rows.map(r => [r.id, r.sprite].join('\t')), today.onCanteen.map(b => [b.id, b.sprite].join('\t'))).join('\n') + '\n');
    fs.writeFileSync(path.join(pdir, 'scripts.tsv'), ['path\tsha256Lf'].concat(today.kit.scripts.map(s => s.path + '\t' + s.sha256Lf), P.scenes.map(s => s.file + '\t' + s.sha256Lf)).join('\n') + '\n');
    fs.writeFileSync(tf + '.meta', META.textMeta(META.readOr(tf + '.meta'))); fs.writeFileSync(outDir + '.meta', META.folderMeta(META.readOr(outDir + '.meta')));
    for (const f of fs.readdirSync(outDir)) if (f.endsWith('.png') && !files[f]) { fs.unlinkSync(path.join(outDir, f)); if (fs.existsSync(path.join(outDir, f + '.meta'))) fs.unlinkSync(path.join(outDir, f + '.meta')); console.log('REMOVED ' + f + ' (no row draws it)'); } }
  console.log('DONE ' + P.sprites.length + ' sprites for ' + P.rows.length + ' rows and ' + P.onHost.length + ' row on the canteen (' + P.elsewhere.length + ' Group D rows drawn elsewhere) in ' + ((Date.now() - t0) / 1000).toFixed(1) + ' s' + (real ? '' : ' (a scratch out dir: no metas, sidecars or pins)'));
  return today; }

if (require.main === module) { const arg = process.argv[2]; bake(path.resolve(arg || path.join(ROOT, ART)), { real: !arg }); }
module.exports = { ART, SCENES, SCRIPTS, SUN_RES, FACES, PIECES, ON_HOST, STAIRS, frameOf, stairsOpts, load, plan, picture, drawAll, colliders, decks, sidecar, bake };
