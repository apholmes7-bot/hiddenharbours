'use strict';
/* bake.cjs: the new pieces of Cumberland's marina (Group A), the ones no kit already draws.
     node docs/art/rigs/cmb-marina-kit/bake.cjs [outDir]
   Node 18+, built-ins only. No Unity, no browser. The Nine Mile Creek shore kit's bake (nmc-shore-kit/bake.cjs), for Cumberland: reads the
   two marina records (keyscene.cmb_marina, keyscene.cmb_marina_ashore), draws every row whose piece cmbMarinaPieces.js builds, at the
   row's own facing, through NmcStores' rasteriser (CoastalPass.light, the fixed 40 degree camera, 32 px = 1 m) under the bake sky every
   Nine Mile Creek sheet uses (WeatherSky.at({ time: 14, cloud: 0.1, wind: 0.3 })), the silhouette stepped one tone darker in place of an
   outline, and writes:
     <outDir>/<Sprite>.png         the piece, cropped, its pivot the record's ground point
     <outDir>/<Sprite>_glow.png    only for a piece with windows: the window and door glass as it glows after dark, in three flat
                                   steps, and nothing else (no lamps, no lit signs: the game lights each lamp); the same size and
                                   pivot (drawn over the day sprite)
     <outDir>/cmbMarina.today.json the manifest: script hashes, each record's hash, every row -> its sprite, its place, its sort line,
                                   each board's corners (the boards waiting for a name), every PNG's and sidecar's sha256
     gameplay/<Sprite>.gameplay.json  the sidecar (beside this script): size, foot, colliders, walk, sort line, stations, lights, boards
     pins/*.tsv                    plain tables a test reads without a JSON parser
   Rows that draw the same picture share one sprite. A sign board row is drawn on its building: it points at the building's sprite and
   names its board. Rows the water side draws (bakeWater.cjs) and rows another lane draws are listed, not baked.
   A .meta is written once (fresh GUID) and on a re-bake only its rect and pivot change. The default outDir is
   Assets/_Project/Art/Sprites/Cumberland/Marina; with another outDir no meta, sidecar or pin is written. */
const fs = require('fs'), path = require('path'), vm = require('vm'), crypto = require('crypto');
const H = require('../nmc-shore-kit/lib/host.cjs'), KS = require('../cmb-finish/records.cjs'), META = require('./lib/meta.cjs'), LK = require('./lib/lampKinds.cjs'), WATER = require('./bakeWater.cjs'), DS = require('./lib/despeckle.cjs');
const KIT = __dirname, RIGS = path.resolve(KIT, '..'), ROOT = path.resolve(RIGS, '../../..');
const ART = 'Assets/_Project/Art/Sprites/Cumberland/Marina', DATA = 'Assets/_Project/Data/KeyScenes';
const SCENES = ['keyscene.cmb_marina', 'keyscene.cmb_marina_ashore'], recordPath = (id) => DATA + '/KeyScene_' + id.replace('keyscene.', '') + '.asset';
const SCRIPTS = ['nmc-set-pieces-kit/lib/weatherSky.js', 'nmc-set-pieces-kit/lib/coastalPass.js', 'plaza-stores/nmcStores.js', 'nmc-shore-kit/lib/shoreLaneLib.js', 'cmb-finish/cmbFinish.js', 'cmb-finish/cmbDetails.js', 'cmb-marina-kit/cmbMarinaPieces.js'];
const BAKE_SKY = { time: 14, cloud: 0.1, wind: 0.3 }, PPU = 32, SE = Math.sin(40 * Math.PI / 180), CE = Math.cos(40 * Math.PI / 180);
const EDGE_STEP = 0.86, OLD_KEYLINES = [[0x1a, 0x1c, 0x22], [0x10, 0x1d, 0x21]];
const r3 = (v) => +(+v).toFixed(3), sha = (b) => crypto.createHash('sha256').update(b).digest('hex'), lf = (f) => Buffer.from(fs.readFileSync(f, 'utf8').replace(/\r\n/g, '\n'), 'utf8');
/* record piece -> the kind that draws it, its options, how a walker meets it, its layer */
const PIECES = {
  marinaOffice: { kind: 'cmbOffice', name: 'Office', building: true }, washroomBlock: { kind: 'cmbWashrooms', name: 'Washrooms', building: true },
  boatShed: { kind: 'cmbBoatShed', name: 'BoatShed', building: true }, fuelLocker: { kind: 'cmbFuelLocker', name: 'FuelLocker', building: true },
  fuelPump: { kind: 'cmbFuelPump', name: 'FuelPump', opts: (r) => ({ fuel: /diesel/.test(r.id) ? 'diesel' : 'gas' }) }, dockCart: { kind: 'cmbDockCart', name: 'DockCart' },
  postSign: { kind: 'cmbPostSign', name: 'PostSign', opts: (r) => ({ words: String(r.options['cmb.lettering'] || 'NO WAKE') }) },
  boatCradle: { kind: 'cmbCradle', name: 'Cradle' }, jackStands: { kind: 'cmbJackStands', name: 'JackStands' },
  travelLift: { kind: 'cmbTravelLift', name: 'TravelLift' }, flagpole: { kind: 'cmbFlagpole', name: 'Flagpole' },
};
/* a sign board row -> the building row it is drawn on and the board's id there */
const BOARDS = { 'prop.cmb_fuel_sign': ['structure.cmb_fuel_locker', 'fuel'], 'prop.cmb_marina_name_board': ['structure.cmb_marina_office', 'name'], 'prop.cmb_office_sign': ['structure.cmb_marina_office', 'office'],
  'prop.cmb_chandlery_sign': ['structure.cmb_marina_office', 'chandlery'], 'prop.cmb_washrooms_sign': ['structure.cmb_marina_washrooms', 'washrooms'], 'prop.cmb_shed_sign': ['structure.cmb_marina_shed', 'boatShed'] };

/* the sun's shadow map at 64 texels a metre, twice the pixel. The pass's default (24) is coarser than the 32 px metre, and on a long roof or
   wall its lookups flicker in and out of the surface's own shadow: rows of short dashes (shadow acne). The finer map is asked for here, in
   this kit's load, and the shared pass is not changed */
const SUN_RES = 64;
/* the marina is new (the owner's round 7): every building, sign and lamp here is contemporary, so its lamps are LED */
const ERA = 'contemporary';
function load() { const ctx = vm.createContext({ console }); for (const f of SCRIPTS) vm.runInContext(fs.readFileSync(path.join(RIGS, f), 'utf8'), ctx, { filename: f });
  const L = ctx.CoastalPass.light, model = L.model; L.model = (faces, M, o) => model(faces, M, Object.assign({}, o, { sunRes: SUN_RES })); return ctx; }

/* who draws a row this bake does not: the water bake (its own parts), the bar float's question, an existing picture the record reuses, or
   another kit as the record says */
function drawnBy(r) { const parts = WATER.partFor({ id: r.id, piece: r.piece }).map(p => p.key === 'gangway_16' ? 'gangway_16_s0..s8' : p.key);
  if (parts.length) return 'bakeWater.cjs: ' + parts.join(', ');
  if (/MarinaGeo/.test(r.kit)) return 'nobody yet: waits for Q9 (the bar float)';
  return r.options['cmb.reuse'] ? 'reused: ' + r.options['cmb.reuse'] : r.kit; }
// ---- the rows, and the pictures they need --------------------------------------------------------------------------------------------
function plan() {
  const scenes = SCENES.map(id => { const file = recordPath(id), rec = KS.read(path.join(ROOT, file)); if (rec.id !== id) throw new Error(file + ' is ' + rec.id); return { id, file, rec, sha256Lf: sha(lf(path.join(ROOT, file))) }; });
  const sprites = [], byKey = new Map(), rows = [], onHost = [], elsewhere = [];
  for (const s of scenes) for (const r of s.rec.rows) { const P = PIECES[r.piece];
    if (BOARDS[r.id]) { onHost.push({ row: r, scene: s.id, host: BOARDS[r.id][0], board: BOARDS[r.id][1] }); continue; }
    if (!P) { elsewhere.push({ id: r.id, scene: s.id, piece: r.piece, group: String(r.options['cmb.artGroup'] || ''), drawnBy: drawnBy(r) }); continue; }
    const options = P.opts ? P.opts(r) : {}, key = P.kind + '|' + r.dir + '|' + JSON.stringify(options); let sp = byKey.get(key);
    if (!sp) { sp = { piece: r.piece, kind: P.kind, dir: r.dir, options, building: !!P.building, base: P.name + (options.fuel ? '_' + options.fuel : ''), ids: [], scenes: [], first: r }; byKey.set(key, sp); sprites.push(sp); }
    sp.ids.push(r.id); if (!sp.scenes.includes(s.id)) sp.scenes.push(s.id); rows.push({ row: r, scene: s.id, sp }); }
  for (const sp of sprites) { const same = sprites.filter(q => q.base === sp.base); sp.name = 'CmbMarina_' + sp.base + (same.length > 1 ? '_d' + sp.dir : ''); }
  return { scenes, sprites, rows, onHost, elsewhere };
}

// ---- one picture -----------------------------------------------------------------------------------------------------------------------
function draw(ctx, sp) { const NS = ctx.NmcStores, CPL = ctx.CoastalPass.light, sky = ctx.WeatherSky.at(BAKE_SKY);
  // flat stepped tones (the owner's ruling of 2026-12-05, as main's buildings draw since #1713): the shared pass lights the frame flat when it
  // asks, so a shadow is a solid shape with a stepped edge, sky light is even across a face, and dots, checker fields and specks join their
  // surround. The signs keep the plain light (keepSigns): the cleanup would take a letter's one-pixel strokes for specks
  const fr = NS.frame(sp.kind, sp.dir, sp.options), m = fr.mdl, plain = NS.relight(fr, sky, { lit: 0 }); fr.flatLight = true;
  const day = NS.relight(fr, sky, { lit: 0 }), night = NS.relight(fr, CPL.NIGHT_SKY, { need: 1 }); keepSigns(fr, m, day, plain);
  // lit after dark: the window and door glass, and nothing else (the owner's rule of 2026-12-05). Lamps, bulbs, displays and the signs under
  // their goosenecks are not painted into the night picture: the game lights each lamp, from the lights the sidecar lists
  const N = fr.W * fr.H, lit = new Uint8Array(N);
  for (let i = 0; i < N; i++) if (fr.gb.a[i] && /^win/.test(m.EM[fr.gb.em[i]] || '')) lit[i] = 1;
  paneSteps(fr, m, day, night, ctx.CmbFinish.night(fr, m, night));   // a finished window is lit by its room (cmb-finish); any other in three steps
  const C = assembleInfo(ctx, sp);
  return { w: fr.W, h: fr.H, px: fr.C.ox, py: fr.C.oy, a: fr.gb.a, day, night, lit, EM: m.EM, lamps: m.lamps || [], model: m, st: m.st || [], dims: m.dims || null, door: m.door || null, boards: C.boards || [] }; }
/* the signs keep the plain light: where a shadow edge splits a letter, the flat cleanup takes the letter's one-pixel strokes for specks and
   joins them to the board. So every pixel of a board, its border and trim, and every letter (on a board or painted on a wall) is copied
   back from the same frame lit without the cleanup: the lettering stays one art pixel per letter pixel, as drawn before */
const SIGN_TAGS = /^(sign\.(board|border|trim)|[a-z]+\.letter)$/;
function keepSigns(fr, m, day, plain) { const N = fr.W * fr.H, keep = m.TAGS.map(t => SIGN_TAGS.test(String(t)));
  for (let i = 0; i < N; i++) if (fr.gb.a[i] && keep[m.faces[fr.gb.fid[i]].ti]) for (let c = 0; c < 4; c++) day[i * 4 + c] = plain[i * 4 + c]; }
/* lit panes in three flat steps: the rig lights a pane as one flat warm tone; here its lower third steps one tone down (the room's floor
   falls away from the lamp) and its glint (the day picture's highlight) one tone up, so each pane reads as warm glass, not a flat card */
function paneSteps(fr, m, day, night, done) { const W = fr.W, N = W * fr.H, span = new Map();
  for (let i = 0; i < N; i++) { if (!fr.gb.a[i]) continue; const nm = m.EM[fr.gb.em[i]] || ''; if (!/^win/.test(nm)) continue; const y = (i / W) | 0, s = span.get(nm) || [1e9, -1e9]; s[0] = Math.min(s[0], y); s[1] = Math.max(s[1], y); span.set(nm, s); }
  for (let i = 0; i < N; i++) { if (!fr.gb.a[i]) continue; const nm = m.EM[fr.gb.em[i]] || ''; if (!/^win/.test(nm)) continue; if (done && done[i]) continue; const y = (i / W) | 0, s = span.get(nm), a = i * 4;
    const k = m.MA[fr.gb.mi[i]].key === 'glassHi' ? 1.12 : (y > s[0] + (s[1] - s[0]) * 0.66 ? 0.84 : 1);   // the glint, then the lower third (a frosted pane is light by day: go by material, not by tone)
    if (k !== 1) for (let c = 0; c < 3; c++) night[a + c] = Math.min(255, Math.round(night[a + c] * k)); } }
/* the builder's own published extras (its boards) are not kept on the model: build once more to read them */
function assembleInfo(ctx, sp) { const NS = ctx.NmcStores, s = NS.resolve(sp.kind, sp.options), C = { s, out: [], lamps: [], st: [], dir: sp.dir, floor: 0, indoor: null, win: 0 }; NS.B[sp.kind](C); return C; }
/* crop to the drawn pixels, step the silhouette, cut the night overlay (nmc-shore-kit/bake.cjs finish()), then take out every scattered
   single pixel (lib/despeckle.cjs) */
function finish(d) {
  const { w, h } = d, al = d.a, on = (i) => al[i] || d.lit[i]; let x0 = w, x1 = -1, y0 = h, y1 = -1; for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) if (on(y * w + x)) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
  if (x1 < 0) throw new Error('nothing drawn'); x0 = Math.max(0, x0 - 1); y0 = Math.max(0, y0 - 1); x1 = Math.min(w - 1, x1 + 1); y1 = Math.min(h - 1, y1 + 1);
  const W = x1 - x0 + 1, Hh = y1 - y0 + 1, day = new Uint8Array(W * Hh * 4), night = new Uint8Array(W * Hh * 4), A = (x, y) => x >= 0 && y >= 0 && x < w && y < h && al[y * w + x] === 1; let lit = 0, opaque = 0, stepped = 0;
  for (let y = y0; y <= y1; y++) for (let x = x0; x <= x1; x++) { const i = y * w + x, a = i * 4, b = ((y - y0) * W + (x - x0)) * 4;
    if (d.lit[i]) { night[b] = d.night[a]; night[b + 1] = d.night[a + 1]; night[b + 2] = d.night[a + 2]; night[b + 3] = 255; lit++; } if (!al[i]) continue; opaque++;
    const open = (dx, dy) => !A(x + dx, y + dy) && A(x - dx, y - dy) && A(x - 2 * dx, y - 2 * dy), k = open(1, 0) || open(-1, 0) || open(0, 1) || open(0, -1) ? EDGE_STEP : 1; if (k !== 1) stepped++;
    day[b] = Math.round(d.day[a] * k); day[b + 1] = Math.round(d.day[a + 1] * k); day[b + 2] = Math.round(d.day[a + 2] * k); day[b + 3] = 255; }
  // no scattered single pixels (the owner's rule 1): each dot takes its neighbours' colour, in the day picture and among the lit glass
  const specks = DS.despeckle(day, W, Hh) + (lit ? DS.despeckle(night, W, Hh) : 0);
  return { w: W, h: Hh, px: d.px - x0, py: d.py - y0, day, night: lit ? night : null, lit, opaque, stepped, specks };
}
const rectPoly = (e0, e1, n0, n1) => [[r3(e0), r3(n0)], [r3(e1), r3(n0)], [r3(e1), r3(n1)], [r3(e0), r3(n1)]];
/* plan metres in the piece's own frame -> its sprite's pixels from the top-left, at the sprite's facing */
function toPx(f, dir, e, n, z) { const th = dir * Math.PI / 4, ct = Math.cos(th), st = Math.sin(th), p0 = -e, p1 = -n, xr = p0 * ct - p1 * st, yr = p0 * st + p1 * ct;
  return [r3(f.px + xr * PPU), r3(f.py - (yr * SE + (z || 0) * CE) * PPU)]; }
function bounds(model) { let b = [1e9, -1e9, 1e9, -1e9, 1e9, -1e9]; for (const f of model.faces) for (const p of f.v) { const e = -p[0], n = -p[1]; if (e < b[0]) b[0] = e; if (e > b[1]) b[1] = e; if (n < b[2]) b[2] = n; if (n > b[3]) b[3] = n; if (p[2] < b[4]) b[4] = p[2]; if (p[2] > b[5]) b[5] = p[2]; }
  return { e: [r3(b[0]), r3(b[1])], n: [r3(b[2]), r3(b[3])], z: [r3(b[4]), r3(b[5])] }; }
/* how a walker meets the piece: buildings and cabinets are solid on their walls' outline; the cart, the cradle and the stands on their foot */
function colliders(ctx, sp) { const K = ctx.NmcStores.KINDS[sp.kind], P = [], add = (pts) => P.push({ type: 'polygon', blocks: 'walk', pts });
  if (sp.kind === 'cmbOffice') { add(rectPoly(-7.05, 7.05, -2.95, 4.55)); add(rectPoly(-7.05, -6.95, -4.5, -2.95)); add(rectPoly(6.95, 7.05, -4.5, -2.95)); }
  else if (sp.kind === 'cmbBoatShed') add(rectPoly(-12.1, 12.1, -7.05, 7.05));
  else if (sp.kind === 'cmbWashrooms') add(rectPoly(-3.05, 3.05, -2.55, 2.55));
  else if (sp.kind === 'cmbFuelLocker') { add(rectPoly(-1.15, 1.15, -0.65, 0.65)); add(rectPoly(1.15, 1.6, -0.5, 0.0)); }
  else if (sp.kind === 'cmbPostSign') { add(rectPoly(-0.55, -0.45, 0.02, 0.1)); add(rectPoly(0.45, 0.55, 0.02, 0.1)); }
  else add(rectPoly(K.foot[0], K.foot[1], K.foot[2], K.foot[3]));
  return P; }

function sidecar(ctx, sp, d, f, onHost) {
  const first = sp.first, cols = colliders(ctx, sp), bb = bounds(d.model), south = Math.min(...cols.flatMap(c => c.pts.map(p => p[1]))), K = ctx.NmcStores.KINDS[sp.kind];
  const lights = d.lamps.map(l => ({ at: [r3(-l.p[0]), r3(-l.p[1]), r3(l.p[2])], px: toPx(f, sp.dir, -l.p[0], -l.p[1], l.p[2]), ...LK.kindOf(l), intensity: r3(l.I), reachM: r3(l.r), when: 'night', castsShadows: true }));
  const stations = d.st.map(s => ({ id: s.id, verb: s.verb, at: (s.at || []).map(r3), stand: (s.stand || []).map(r3), px: s.at ? toPx(f, sp.dir, s.at[0], s.at[1], s.at[2]) : null }));
  const boards = d.boards.map(b => { const rows = onHost.filter(o => o.board === b.id && sp.ids.includes(o.host)).map(o => o.row.id);
    return { id: b.id, rows, words: b.words, waitingFor: b.waiting, lettering: b.words ? 'painted on the board in this sprite' : 'none: the board is drawn blank; the name goes on as a layer of its own over these corners once the owner gives it',
      cornersM: b.corners.map(c => c.map(r3)), cornersPx: b.corners.map(c => toPx(f, sp.dir, c[0], c[1], c[2])) }; });
  const side = { schema: 'hidden-harbours/cmb-marina-piece@1', generatedBy: 'cmb-marina-kit/bake.cjs, CmbMarinaPieces ' + ctx.CmbMarinaPieces.revision, key: sp.name, piece: sp.piece, kind: sp.kind,
    name: K.label, defType: 'SetPieceDef', scenes: sp.scenes, ids: sp.ids,
    units: 'metres, the piece’s own frame: +e east, +n north, +z up from its ground point (the pivot); the show face south, turned to the sprite’s facing',
    sprite: { file: sp.name + '.png', w: f.w, h: f.h, pivotPx: [f.px, f.py], pivotUnity: [+(f.px / f.w).toFixed(6), +((f.h - f.py) / f.h).toFixed(6)], ppu: PPU, dir: sp.dir, glow: f.night ? sp.name + '_glow.png' : null },
    size: d.dims, bounds: bb, foot: [0, 0], footprint: K.foot, layer: 'raised', walk: 'solid', mount: first.standsOn || 'ground', colliders: cols,
    sort: { southEdgeM: r3(south), pivotYOffsetUnits: r3(south * SE), note: 'YSortSprite.SortPivotYOffset: the foot of its southmost solid edge, in the piece’s own frame before its facing. A row with its own SortY in the record overrides this.' },
    stations, options: sp.options, boards, era: LK.eraFor(ERA, sp, lights, boards),
    light: { emitters: [...new Set(d.EM.filter(Boolean).map(n => n.split(':')[0]))], when: lights.length || f.night ? 'dusk to dawn (the game’s lamp rule)' : 'none', lights } };
  if (sp.building) { const wins = new Set(d.EM.filter(n => /^win/.test(n || ''))).size; side.building = { door: d.door ? { at: [r3(d.door.e), r3(d.door.n), r3(d.door.z)], facing: d.door.facing, px: toPx(f, sp.dir, d.door.e, d.door.n, d.door.z) } : null, glowingWindows: wins,
    interior: first.options['cmb.holds'] || null, kitchen: first.options['cmb.kitchen'] || null, bathroom: first.options['cmb.bathroom'] || null, windows: first.options['cmb.windows'] || 'marine: no cross frames',
    interiorNote: 'Exteriors only in this lane: the interior is not drawn.' }; }
  return side; }

function drawAll(ctx, P, log) { return P.sprites.map(sp => { const d = draw(ctx, sp), f = finish(d); if (log) log(sp, f); return { sp, d, f }; }); }

function bake(outDir, opts) { opts = opts || {}; const real = !!opts.real, ctx = load(), P = plan(), t0 = Date.now(), files = {}, sidecars = {}, gdir = path.join(KIT, 'gameplay'), pdir = path.join(KIT, 'pins');
  fs.mkdirSync(outDir, { recursive: true }); if (real) { fs.mkdirSync(gdir, { recursive: true }); fs.mkdirSync(pdir, { recursive: true }); for (const f of fs.readdirSync(gdir)) if (f.endsWith('.gameplay.json')) fs.unlinkSync(path.join(gdir, f)); }
  const put = (name, w, h, rgba, pvx, pvy) => { const file = path.join(outDir, name + '.png'), bytes = H.png(w, h, rgba); fs.writeFileSync(file, bytes); files[name + '.png'] = { w, h, sha256: sha(bytes) };
    if (real) fs.writeFileSync(file + '.meta', META.sheetMeta(META.readOr(file + '.meta'), [{ name, x: 0, y: 0, w, h, pivotX: pvx, pivotY: pvy }])); };
  const done = drawAll(ctx, P, (sp, f) => console.log('BAKED ' + sp.name + ' ' + f.w + 'x' + f.h + ' pivot ' + f.px + ',' + f.py + (f.night ? ' +glow (' + f.lit + ' px)' : '') + '  x' + sp.ids.length));
  for (const { sp, d, f } of done) { const pvx = +(f.px / f.w).toFixed(6), pvy = +((f.h - f.py) / f.h).toFixed(6); put(sp.name, f.w, f.h, f.day, pvx, pvy); if (f.night) put(sp.name + '_glow', f.w, f.h, f.night, pvx, pvy);
    const sc = sidecar(ctx, sp, d, f, P.onHost), text = JSON.stringify(sc, null, 1) + '\n'; sp.lightCount = sc.light.lights.length; sp.boards = sc.boards; sidecars[sp.name + '.gameplay.json'] = sha(Buffer.from(text, 'utf8'));
    if (real) fs.writeFileSync(path.join(gdir, sp.name + '.gameplay.json'), text); sp.f = f; }
  const spriteOfRow = (id) => (P.rows.find(r => r.row.id === id) || {}).sp;
  const today = { schema: 'hidden-harbours/cmb-marina-today@1',
    note: 'The new pieces of keyscene.cmb_marina and keyscene.cmb_marina_ashore as baked: one sprite per distinct picture, each row pointing at its sprite; each sign board row at the building it is drawn on. Written by bake.cjs; do not edit by hand.',
    kit: { folder: 'docs/art/rigs/cmb-marina-kit', scripts: SCRIPTS.map(f => ({ path: f, sha256Lf: sha(lf(path.join(RIGS, f))) })), revisions: { NmcStores: ctx.NmcStores.revision, CmbMarinaPieces: ctx.CmbMarinaPieces.revision }, shoreLaneLibrary: 'the stand-in (nmc-shore-kit/lib/shoreLaneLib.js), as Nine Mile Creek’s shore pieces' },
    bake: { sky: BAKE_SKY, lit: 0, outline: false, edgeStep: EDGE_STEP, sunRes: SUN_RES, ppu: PPU, facing: 'each row’s own Dir', night: '_glow', importSizeCap: 4096 },
    scenes: P.scenes.map(s => ({ id: s.id, file: s.file, sha256Lf: s.sha256Lf, placed: s.rec.placed, rows: s.rec.rows.length })),
    sprites: P.sprites.map(sp => ({ name: sp.name, piece: sp.piece, kind: sp.kind, dir: sp.dir, file: sp.name + '.png', w: sp.f.w, h: sp.f.h, pivotPx: [sp.f.px, sp.f.py], glow: sp.f.night ? sp.name + '_glow.png' : null, sidecar: 'gameplay/' + sp.name + '.gameplay.json', rows: sp.ids.length, opaque: sp.f.opaque })),
    rows: P.rows.map(({ row, scene, sp }) => ({ id: row.id, scene, sprite: sp.name, at: row.at, z: row.z, dir: row.dir, standsOn: row.standsOn || 'ground', sortY: row.hasSortY ? row.sortY : null })),
    boardsOnBuildings: P.onHost.map(o => { const sp = spriteOfRow(o.host), b = sp && (sp.boards || []).find(q => q.id === o.board); return { id: o.row.id, scene: o.scene, drawnOn: o.host, sprite: sp ? sp.name : null, board: o.board, words: b ? b.words : null, waitingFor: b ? b.waitingFor : null }; }),
    notBakedHere: P.elsewhere, files, sidecars };
  const tf = path.join(outDir, 'cmbMarina.today.json'); fs.writeFileSync(tf, JSON.stringify(today, null, 1) + '\n');
  if (real) { const sh = (n) => (files[n] || {}).sha256 || '-';
    fs.writeFileSync(path.join(pdir, 'sprites.tsv'), ['sprite\tpiece\tdir\tw\th\tpivotX\tpivotY\tpngSha256\tglowSha256\tsidecarSha256\tbuilding\tlights\trows'].concat(P.sprites.map(sp => [sp.name, sp.piece, sp.dir, sp.f.w, sp.f.h, sp.f.px, sp.f.py, sh(sp.name + '.png'), sh(sp.name + '_glow.png'), sidecars[sp.name + '.gameplay.json'], sp.building ? 1 : 0, sp.lightCount, sp.ids.length].join('\t'))).join('\n') + '\n');
    fs.writeFileSync(path.join(pdir, 'rows.tsv'), ['id\tscene\tsprite'].concat(P.rows.map(({ row, scene, sp }) => [row.id, scene, sp.name].join('\t')), today.boardsOnBuildings.map(b => [b.id, b.scene, b.sprite].join('\t'))).join('\n') + '\n');
    fs.writeFileSync(path.join(pdir, 'scripts.tsv'), ['path\tsha256Lf'].concat(today.kit.scripts.map(s => s.path + '\t' + s.sha256Lf), P.scenes.map(s => s.file + '\t' + s.sha256Lf)).join('\n') + '\n');
    fs.writeFileSync(tf + '.meta', META.textMeta(META.readOr(tf + '.meta'))); fs.writeFileSync(outDir + '.meta', META.folderMeta(META.readOr(outDir + '.meta')));
    const parent = path.dirname(outDir); fs.writeFileSync(parent + '.meta', META.folderMeta(META.readOr(parent + '.meta')));
    for (const f of fs.readdirSync(outDir)) if (f.endsWith('.png') && !files[f]) { fs.unlinkSync(path.join(outDir, f)); if (fs.existsSync(path.join(outDir, f + '.meta'))) fs.unlinkSync(path.join(outDir, f + '.meta')); console.log('REMOVED ' + f + ' (no row draws it)'); } }
  console.log('DONE ' + P.sprites.length + ' sprites for ' + P.rows.length + ' rows and ' + P.onHost.length + ' boards on buildings (' + P.elsewhere.length + ' rows drawn elsewhere) in ' + ((Date.now() - t0) / 1000).toFixed(1) + ' s' + (real ? '' : ' (a scratch out dir: no metas, sidecars or pins)'));
  return today; }

if (require.main === module) { const arg = process.argv[2]; bake(path.resolve(arg || path.join(ROOT, ART)), { real: !arg }); }
module.exports = { SIGN_TAGS, keepSigns, ART, SCENES, BAKE_SKY, SUN_RES, PPU, EDGE_STEP, OLD_KEYLINES, PIECES, BOARDS, load, plan, draw, finish, drawAll, sidecar, bake, toPx };
