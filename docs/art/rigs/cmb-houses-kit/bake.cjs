'use strict';
/* bake.cjs: Cumberland's houses and lanes (Group E): the village's houses, garages, mailboxes, front fences and walls, cars and street
   lamps, the fork's board, lamps and farm gate, Route 91's houses and hedgerows, the marina's parked cars, and the road, lane and drive
   pieces they all stand on.
     node docs/art/rigs/cmb-houses-kit/bake.cjs [outDir]
   Node 18+, built-ins only. No Unity, no browser. The shore's bake (cmb-shore-kit/bake.cjs), for the houses: reads the four records
   that hold Group E rows (keyscene.cmb_village, keyscene.cmb_route_91, keyscene.cmb_fork, keyscene.cmb_marina_ashore, their Group E rows
   only), draws every row through NmcStores' rasteriser (CoastalPass.light, the fixed 40 degree camera, 32 px = 1 m) under the bake sky
   every Nine Mile Creek sheet uses, the silhouette stepped one tone darker in place of an outline, every scattered single pixel taken out
   (the marina's finish()), the sky's share one flat value a face and the short dashes the sun's map leaves taken out (the resort's
   flatSky and cleanDashes), and writes:
     <outDir>/<Sprite>.png          the piece, cropped, its pivot the record's ground point
     <outDir>/<Sprite>_glow.png     for the houses and the garages: their window glass as it glows after dark, in three flat steps, and
                                    nothing else (the game lights every lamp); the same size and pivot (drawn over the day sprite)
     <outDir>/cmbHouses.today.json  the manifest: script hashes, the records' hashes, every row -> its sprite(s), its place, its sort line,
                                    the kit's pieces no row places yet, every PNG's and sidecar's sha256
     gameplay/<Sprite>.gameplay.json  the sidecar (beside this script): size, foot, colliders, decks, sort line, stations, lights, boards
     pins/*.tsv                     plain tables a test reads without a JSON parser
   Rows that draw the same picture share one sprite. Besides the rows' own pictures it draws the kit the handoff asks for and no row
   places yet (KIT_PIECES): every car in four facings, the fences, the wall, the gate and the hedgerow in both directions, the lamp in every turn, and the road, lane and drive pieces in every turn. A hedgerow row is drawn as one sprite per straight
   run of its line, each mitred to the next and open where they meet (the edge step taken off there, so the runs join without a line).
   The road pieces are flat and tile on a 7 m module: their edge step is taken off whole (the course's unstep) and each surface kept to
   one tone (flatTones), so pieces butt to the pixel both ways.
   A .meta is written once (fresh GUID) and on a re-bake only its rects and pivots change. The default outDir is
   Assets/_Project/Art/Sprites/Cumberland/Houses; with another outDir no meta, sidecar or pin is written. */
const fs = require('fs'), path = require('path'), vm = require('vm'), crypto = require('crypto');
const LK = require('../cmb-marina-kit/lib/lampKinds.cjs'), MB = require('../cmb-marina-kit/bake.cjs'), RB = require('../cmb-resort-kit/bake.cjs'), CB = require('../cmb-course-kit/bake.cjs'), H = require('../nmc-shore-kit/lib/host.cjs'), KS = require('../nmc-shore-kit/lib/keyScene.cjs'), META = require('../cmb-marina-kit/lib/meta.cjs'), DS = require('../cmb-marina-kit/lib/despeckle.cjs');
const KIT = __dirname, RIGS = path.resolve(KIT, '..'), ROOT = path.resolve(RIGS, '../../..');
const ART = 'Assets/_Project/Art/Sprites/Cumberland/Houses', DATA = 'Assets/_Project/Data/KeyScenes/';
const SCENES = ['village', 'route_91', 'fork', 'marina_ashore'].map(s => ({ id: 'keyscene.cmb_' + s, file: DATA + 'KeyScene_cmb_' + s + '.asset' }));
const NMC = ['north-creek/nmcCreekHouses.js', 'south-shore/nmcShoreEstates.js', 'nmc-shore-kit/nmcShorePieces.js', 'main-street/nmcMainStreet.js'];
const SCRIPTS = CB.SCRIPTS.concat(NMC, ['cmb-houses-kit/cmbHousesPieces.js']);
const PPU = MB.PPU, SE = Math.sin(40 * Math.PI / 180), SUN_RES = RB.SUN_RES, GROUP = 'E';
/* the faces whose short dashes and specks are cleaned (the resort's cleanDashes): the roofs, and the thin parts the sun's map dashes the same
   way: the cars' pillars, rub strips and bumpers, the lamp's arms, the gate's bars, the posts, the pickets. Not the road surfaces: a
   dash cleaned there can move a tone across a surface's edge where the piece meets its neighbour; flatTones keeps them one tone instead */
const FACES = /^(roof|car\.(pillar|rubStrip|bumper)|lamp\.arm|gate\.|sign\.post|fence\.)/;
const r3 = (v) => +(+v).toFixed(3), sha = (b) => crypto.createHash('sha256').update(b).digest('hex'), lf = (f) => Buffer.from(fs.readFileSync(f, 'utf8').replace(/\r\n/g, '\n'), 'utf8');
const rectPoly = (e0, e1, n0, n1) => [[r3(e0), r3(n0)], [r3(e1), r3(n0)], [r3(e1), r3(n1)], [r3(e0), r3(n1)]];
const num = (id) => +(/_(\d+)$/.exec(id) || [0, 0])[1];
/* a map vector into a row's frame at facing dir (the frame turned dir x 45 degrees; at facing 4 the frame is the map) */
const frameOf = (dir) => { const th = dir * Math.PI / 4, ct = Math.cos(th), st = Math.sin(th); return (w) => [-(ct * w[0] + st * w[1]), -(-st * w[0] + ct * w[1])]; };

/* which recipe draws which house (CMB_HOUSES): the village's storey-and-a-half houses are the Cape, the gambrel and the centre gable, its
   bungalow the hip bungalow, its two-storey house the hip-roofed two storey; Route 91's bungalow is the L, its storey and a half the Cape
   in cedar shingle. A garage is clad as its house */
const HOUSE_V = { 'structure.cmb_house_1': 1, 'structure.cmb_house_2': 2, 'structure.cmb_house_3': 3, 'structure.cmb_house_4': 4, 'structure.cmb_house_5': 5, 'structure.cmb_route_house_1': 6, 'structure.cmb_route_house_2': 7 };
const garageOf = (id) => HOUSE_V[id.replace('_garage_', '_house_')];
/* the cars: odd rows a sedan, even rows a wagon; each body in two paints, taken in turn (rows 1 and 2 the first, 3 and 4 the second) */
const PAINTS = { sedan: [['carR', 'Red'], ['carS', 'Grey']], wagon: [['carB', 'Blue'], ['carW', 'White']] };
const carOpts = (k) => { const body = k % 2 ? 'sedan' : 'wagon', [paint] = PAINTS[body][Math.floor((k - 1) / 2) % 2]; return { body, paint }; };
const carName = (o) => 'Car_' + (o.body === 'sedan' ? 'Sedan_' : 'Wagon_') + PAINTS[o.body].find(p => p[0] === o.paint)[1];
/* the stone wall stands on level ground at its pivot (NmcShoreEstates' wall reads a ground grid; with none it stands half a metre down,
   as a house's garden does below its floor) */
const LEVEL = { e0: -20, n0: -20, s: 40, w: 2, h: 2, z: [0, 0, 0, 0] }, FENCE = { len: 6 }, WALL = { len: 6, h: 0.85, t: 0.45, g: LEVEL }, GATE = { len: 3, gate: [0.6, 2.4] };
const SURF = { asphalt: 'Asphalt', lane: 'Lane', drive: 'Drive' }, SHAPE = { straight: 'Straight', bend: 'Bend', tee: 'Tee', end: 'End', mouth: 'Mouth', y: 'Y' };
const roadName = (o) => 'Road_' + SURF[o.s] + '_' + SHAPE[o.shape];

/* record piece -> the kind that draws it, its sprite's name, its options; building: a building's sidecar block; layer: 'floor' for a piece
   that lies on the ground and is walked over. hedgeRun is split into its runs (runsOf) */
/* each piece's era (the owner's round 7, 2026-12-05: signs and lamps follow the building's own age and look): the village's and
   Route 91's houses are older island houses (the bungalows, the youngest, are from the 1950s and 60s), so every house and its garage is
   rustic, a warm incandescent lamp by each door; the street lamps are sodium on a pole and the fork's board is a plain painted board, both
   rustic too. Written into the sidecar of every building and every piece with a lamp or a board; the bake stops if a lamp does not fit
   its piece's era. */
const ERA = { cmbHouse: 'rustic', cmbGarage: 'rustic', cmbStreetLamp: 'rustic', cmbForkSign: 'rustic' };
const PIECES = {
  house: { kind: 'cmbHouse', building: true, opts: (r) => ({ v: HOUSE_V[r.id] }), name: (o) => 'House_' + o.v },
  garage: { kind: 'cmbGarage', building: true, opts: (r) => ({ c: garageOf(r.id) }), name: (o) => 'Garage_' + o.c },
  mailbox: { kind: 'mailbox', reuses: 'NmcShorePieces mailbox (nmc-shore-kit/nmcShorePieces.js), as it is', name: () => 'Mailbox' },
  picketFence: { kind: 'picketFence', reuses: 'NmcShorePieces picketFence (nmc-shore-kit/nmcShorePieces.js), as it is', opts: () => FENCE, name: () => 'PicketFence' },
  stoneWall: { kind: 'stoneWall', reuses: 'NmcShoreEstates stoneWall (south-shore/nmcShoreEstates.js), as it is', opts: () => WALL, name: () => 'StoneWall' },
  parkedCar: { kind: 'cmbCar', opts: (r) => carOpts(num(r.id)), name: carName },
  streetLamp: { kind: 'cmbStreetLamp', name: () => 'StreetLamp' },
  roadSign: { kind: 'cmbForkSign', name: () => 'ForkSign' },
  farmGate: { kind: 'cmbFarmGate', opts: (r) => ({ open: /open\b/.test(String(r.options['cmb.name'])) }), name: (o) => 'FarmGate_' + (o.open ? 'Open' : 'Shut'), states: true },
  hedgeRun: { kind: 'cmbHedgerow', runs: true, name: (o) => 'Hedgerow_' + o.row + '_' + o.run },
  roadY: { kind: 'cmbRoad', layer: 'floor', walk: 'on', face: 4, opts: () => ({ s: 'asphalt', shape: 'y' }), name: roadName },
};
/* rows that are a surface laid along the plan's line, not one picture: the pieces they are laid from (the road kit lays them, or the
   placement does), and the piece the row points at in the pins */
const LAID = { road: { s: 'asphalt', note: 'Laid along the plan’s line (plan.json roads) from these pieces: 7 m each, they butt to the pixel both ways' },
  lane: { s: 'lane', note: 'Laid along the plan’s line (plan.json lanes) from these pieces; it meets its road with the asphalt mouth' } };
/* the kit no row places yet, as the handoff lists it */
const KIT_PIECES = [];
for (const body of ['sedan', 'wagon']) for (const [paint] of PAINTS[body]) for (const dir of [0, 2, 4, 6]) KIT_PIECES.push({ piece: 'parkedCar', dir, options: { body, paint } });
for (const dir of [2, 4]) { KIT_PIECES.push({ piece: 'picketFence', dir, options: FENCE }, { piece: 'picketGate', kind: 'picketFence', dir, options: GATE, name: 'PicketGate' }, { piece: 'stoneWall', dir, options: WALL }); }
for (const dir of [4, 6]) for (const open of [true, false]) KIT_PIECES.push({ piece: 'farmGate', dir, options: { open } });
for (const dir of [0, 2, 6]) KIT_PIECES.push({ piece: 'streetLamp', dir, options: {} });   // the lamp in each turn, its arm to the road
for (const dir of [2, 4]) { KIT_PIECES.push({ piece: 'hedgeRun', dir, options: { pts: [[-3, 0], [3, 0]], open0: true, open1: true, seed: 3 }, name: 'Hedgerow_Run' },
  { piece: 'hedgeRun', dir, options: { pts: [[-3, 0], [3, 0]], open0: true, seed: 5 }, name: 'Hedgerow_End' }); }
for (const s of ['asphalt', 'lane', 'drive']) for (const shape of ['straight', 'bend', 'tee', 'end', 'mouth']) { if (shape === 'mouth' && s !== 'asphalt') continue; if (shape === 'tee' && s === 'drive') continue;
  for (const dir of shape === 'straight' ? [2, 4] : [0, 2, 4, 6]) KIT_PIECES.push({ piece: 'road', kind: 'cmbRoad', dir, options: { s, shape }, layer: 'floor', walk: 'on' }); }
const KIT_KIND = { parkedCar: 'cmbCar', picketFence: 'picketFence', stoneWall: 'stoneWall', farmGate: 'cmbFarmGate', streetLamp: 'cmbStreetLamp', hedgeRun: 'cmbHedgerow' };

function load() { const ctx = CB.load(); for (const f of SCRIPTS.slice(CB.SCRIPTS.length)) vm.runInContext(fs.readFileSync(path.join(RIGS, f), 'utf8'), ctx, { filename: f }); return ctx; }

/* a hedgerow row's line, cut into its straight runs: each its own sprite, its pivot the run's middle, its two ends in the row's frame,
   the ends where two runs meet cut on the mitre between them and left open */
function runsOf(r) { const P = r.options['cmb.pts'], fo = frameOf(r.dir), m = P.length - 1, row = 'W' + num(r.id);
  const nrm = (a, b) => { const L = Math.hypot(b[0] - a[0], b[1] - a[1]); return [-(b[1] - a[1]) / L, (b[0] - a[0]) / L]; }, unit = (v) => { const l = Math.hypot(v[0], v[1]); return [v[0] / l, v[1] / l]; };
  const mitre = (i) => { const a = nrm(P[i - 1], P[i]), b = nrm(P[i], P[i + 1]); return fo(unit([a[0] + b[0], a[1] + b[1]])).map(r3); };
  const out = []; for (let i = 0; i < m; i++) { const mid = [(P[i][0] + P[i + 1][0]) / 2, (P[i][1] + P[i + 1][1]) / 2], loc = (p) => fo([p[0] - mid[0], p[1] - mid[1]]).map(r3);
    const o = { pts: [loc(P[i]), loc(P[i + 1])], d: +(r.options['cmb.size'] || [2])[0], seed: num(r.id) * 10 + i + 1, row, run: i + 1 };
    if (i > 0) { o.cut0 = mitre(i); o.open0 = true; } if (i + 1 < m) { o.cut1 = mitre(i + 1); o.open1 = true; }
    out.push({ at: [r3(mid[0]), r3(mid[1])], options: o }); }
  return out; }

// ---- the rows, and the pictures they need --------------------------------------------------------------------------------------------
function plan() {
  const scenes = SCENES.map(s => { const rec = KS.read(path.join(ROOT, s.file)); if (rec.id !== s.id) throw new Error(s.file + ' is ' + rec.id); return { id: s.id, file: s.file, rec, sha256Lf: sha(lf(path.join(ROOT, s.file))) }; });
  const sprites = [], byKey = new Map(), rows = [], laid = [], elsewhere = [];
  const want = (piece, kind, dir, options, base, extra) => { const key = kind + '|' + dir + '|' + JSON.stringify(options); let sp = byKey.get(key);
    if (!sp) { sp = Object.assign({ piece, kind, dir, options, building: false, layer: 'raised', walk: null, reuses: null, base, ids: [], rowDirs: [], scenes: [], first: null }, extra || {}); byKey.set(key, sp); sprites.push(sp); }
    return sp; };
  for (const s of scenes) for (const r of s.rec.rows) { if (String(r.options['cmb.artGroup'] || '') !== GROUP) continue; const P = PIECES[r.piece];
    if (LAID[r.piece]) { laid.push({ row: r, scene: s.id, surface: LAID[r.piece].s, note: LAID[r.piece].note }); continue; }
    if (!P) { elsewhere.push({ id: r.id, scene: s.id, piece: r.piece, drawnBy: r.kit }); continue; }
    const extra = { building: !!P.building, layer: P.layer || 'raised', walk: P.walk || null, reuses: P.reuses || null };
    if (P.runs) { const sps = runsOf(r).map(run => { const sp = want(r.piece, P.kind, r.dir, run.options, P.name(run.options), extra); sp.ids.push(r.id); sp.rowDirs.push(r.dir); sp.first = sp.first || r; sp.at = run.at; if (!sp.scenes.includes(s.id)) sp.scenes.push(s.id); return { sp, at: run.at }; });
      rows.push({ row: r, scene: s.id, sp: sps[0].sp, runs: sps }); continue; }
    const options = P.opts ? P.opts(r) : {}, dir = P.face != null ? P.face : r.dir, sp = want(r.piece, P.kind, dir, options, P.name(options), extra);
    sp.ids.push(r.id); sp.rowDirs.push(r.dir); sp.first = sp.first || r; if (!sp.scenes.includes(s.id)) sp.scenes.push(s.id);
    const row = { row: r, scene: s.id, sp };
    if (P.states) { const other = Object.assign({}, options, { open: !options.open }); row.states = { [options.open ? 'open' : 'shut']: sp, [options.open ? 'shut' : 'open']: want(r.piece, P.kind, dir, other, P.name(other), extra) }; }
    rows.push(row); }
  for (const k of KIT_PIECES) { const P = PIECES[k.piece] || {}, kind = k.kind || KIT_KIND[k.piece] || P.kind, base = k.name || (kind === 'cmbRoad' ? roadName(k.options) : P.name(k.options));
    want(k.piece, kind, k.dir, k.options, base, { layer: k.layer || P.layer || 'raised', walk: k.walk || P.walk || null, reuses: P.reuses || null, building: !!P.building }); }
  for (const sp of sprites) { const same = sprites.filter(q => q.base === sp.base); sp.name = 'CmbHouses_' + sp.base + (same.length > 1 ? '_d' + sp.dir : ''); sp.kit = !sp.ids.length; }
  sprites.sort((a, b) => a.name < b.name ? -1 : a.name > b.name ? 1 : 0);
  for (const L of laid) L.pieces = sprites.filter(sp => sp.kind === 'cmbRoad' && sp.options.s === L.surface && sp.options.shape !== 'y').map(sp => sp.name).concat(L.surface === 'lane' ? sprites.filter(sp => sp.kind === 'cmbRoad' && sp.options.shape === 'mouth').map(sp => sp.name) : []);
  return { scenes, sprites, rows, laid, elsewhere };
}

// ---- one picture -------------------------------------------------------------------------------------------------------------------
/* the edge step taken off where the picture must butt another: the course's unstep, on the silhouette pixels inside `near` (x, y) only */
function unstepNear(pic, near) { const { d, f } = pic, ox = d.px - f.px, oy = d.py - f.py, W = f.w, A = (x, y) => x >= 0 && y >= 0 && x < W && y < f.h && f.day[(y * W + x) * 4 + 3] > 0; let n = 0;
  if (ox !== Math.round(ox) || oy !== Math.round(oy)) throw new Error('unstepNear: the picture was moved off the pixel');
  for (let y = 0; y < f.h; y++) for (let x = 0; x < W; x++) { if (!A(x, y) || (A(x - 1, y) && A(x + 1, y) && A(x, y - 1) && A(x, y + 1)) || !near(x, y)) continue; const a = (y * W + x) * 4, b = ((y + oy) * d.w + x + ox) * 4;
    if (f.day[a] !== d.day[b] || f.day[a + 1] !== d.day[b + 1] || f.day[a + 2] !== d.day[b + 2]) { f.day[a] = d.day[b]; f.day[a + 1] = d.day[b + 1]; f.day[a + 2] = d.day[b + 2]; n++; } }
  if (n) DS.despeckle(f.day, W, f.h); return n; }
/* a flat surface one tone: a colour under one part in a hundred of the picture takes the commonest kept tone round it */
function flatTones(f) { const N = f.w * f.h, key = (i) => f.day[i * 4] << 16 | f.day[i * 4 + 1] << 8 | f.day[i * 4 + 2], count = new Map(); let opq = 0, n = 0;
  for (let i = 0; i < N; i++) if (f.day[i * 4 + 3]) { opq++; const k = key(i); count.set(k, (count.get(k) || 0) + 1); }
  const keep = new Set([...count].filter(([, c]) => c >= opq / 100).map(([k]) => k));
  for (let pass = 0; pass < 8; pass++) { let moved = 0; for (let i = 0; i < N; i++) { if (!f.day[i * 4 + 3] || keep.has(key(i))) continue; const x = i % f.w, votes = new Map();
      for (let dy = -1; dy <= 1; dy++) for (let dx = -1; dx <= 1; dx++) { const X = x + dx, j = i + dy * f.w + dx; if ((dx || dy) && X >= 0 && X < f.w && j >= 0 && j < N && f.day[j * 4 + 3] && keep.has(key(j))) votes.set(key(j), (votes.get(key(j)) || 0) + 1); }
      if (!votes.size) continue; const k = [...votes].sort((a, b) => b[1] - a[1] || a[0] - b[0])[0][0]; f.day[i * 4] = k >> 16 & 255; f.day[i * 4 + 1] = k >> 8 & 255; f.day[i * 4 + 2] = k & 255; moved++; n++; }
    if (!moved) break; }
  return n; }
/* the open ends of a hedgerow run, as the picture's pixels near each end's cut (its face from the ground to the hedge's top) */
function openEnds(ctx, sp, f) { const o = sp.options, G = ctx.CmbHousesPieces.lib.hedgeRun(o), polys = [];
  for (const [t, open] of [[0, o.open0], [1, o.open1]]) { if (!open) continue; const a = G.corner(t, G.hb), b = G.corner(t, -G.hb); polys.push([[a, 0], [b, 0], [b, G.top], [a, G.top]].map(([p, z]) => MB.toPx(f, sp.dir, p[0], p[1], z))); }
  const inPoly = (P, x, y) => { let c = false; for (let i = 0, j = P.length - 1; i < P.length; j = i++) { const [xi, yi] = P[i], [xj, yj] = P[j]; if ((yi > y) !== (yj > y) && x < (xj - xi) * (y - yi) / (yj - yi) + xi) c = !c; } return c; };
  const segD = (P, x, y) => { let m = Infinity; for (let i = 0, j = P.length - 1; i < P.length; j = i++) { const [ax, ay] = P[j], [bx, by] = P[i], vx = bx - ax, vy = by - ay, t = Math.max(0, Math.min(1, ((x - ax) * vx + (y - ay) * vy) / (vx * vx + vy * vy || 1))); m = Math.min(m, Math.hypot(x - ax - vx * t, y - ay - vy * t)); } return m; };
  return (x, y) => polys.some(P => inPoly(P, x + 0.5, y + 0.5) || segD(P, x + 0.5, y + 0.5) <= 1.6); }
function picture(ctx, sp) { ctx.frames = []; const d = MB.draw(ctx, sp), dashes = RB.cleanDashes(d, ctx.frames.find(fr => fr.W === d.w && fr.H === d.h), FACES), f = RB.padToPivot(MB.finish(d)), x = RB.extras(ctx, sp), pic = { d, f, boards: x.boards, fronts: x.fronts };
  f.dashes = dashes;
  if (sp.kind === 'cmbRoad') { CB.unstep(pic); f.toned = flatTones(f); DS.despeckle(f.day, f.w, f.h); }
  else if (sp.kind === 'cmbHedgerow' && (sp.options.open0 || sp.options.open1)) f.unstepped = unstepNear(pic, openEnds(ctx, sp, f));
  return pic; }

// ---- how a walker meets each piece ------------------------------------------------------------------------------------------------------
/* the houses on their walls (every part of the recipe), the garages on theirs, a car on its body, a fence or wall on its run, the gate on
   its bars (open: its posts and its leaf swung back), a lamp or a board on its post(s), a hedgerow on its bank; the road pieces are walked
   over. In the piece's own frame */
function colliders(ctx, sp) { const K = ctx.NmcStores.KINDS[sp.kind], o = sp.options, P = [], add = (pts, what) => P.push({ type: 'polygon', blocks: 'walk', what, pts }), HP = ctx.CmbHousesPieces;
  switch (sp.kind) {
    case 'cmbHouse': { const Hh = HP.CMB_HOUSES[o.v], rec = Hh.rec(Hh); for (const p of rec.parts) add(rectPoly(p.e0, p.e1, p.n0, p.n1), 'the ' + p.id + '’s walls'); break; }
    case 'cmbGarage': add(rectPoly(-2.5, 2.5, -3.5, 3.5), 'the garage’s walls'); break;
    case 'cmbCar': { const hl = (o.body === 'wagon' ? 4.75 : 4.65) / 2; add(rectPoly(-0.88, 0.88, -hl - 0.06, hl + 0.06), 'the car'); break; }
    case 'picketFence': { const hl = (o.len || 8) / 2; if (o.gate) { add(rectPoly(-hl, -hl + o.gate[0], -0.02, 0.13), 'the fence'); add(rectPoly(-hl + o.gate[1], hl, -0.02, 0.13), 'the fence'); add(rectPoly(-hl + o.gate[0], -hl + o.gate[1], -0.1, 0.13), 'the gate, shut (it opens: the station gate)'); }
      else add(rectPoly(-hl, hl, -0.02, 0.13), 'the fence'); break; }
    case 'stoneWall': add(rectPoly(-(o.len || 6) / 2, (o.len || 6) / 2, -(o.t || 0.55) / 2, (o.t || 0.55) / 2), 'the wall'); break;
    case 'mailbox': add(rectPoly(-0.06, 0.06, -0.06, 0.06), 'the post'); break;
    case 'cmbStreetLamp': add(rectPoly(-0.15, 0.15, -0.15, 0.15), 'the pole'); break;
    case 'cmbForkSign': for (const e of [-0.6, 0.6]) add(rectPoly(e - 0.05, e + 0.05, 0, 0.1), 'a post'); break;
    case 'cmbFarmGate': for (const e of [-1.75, 1.75]) add(rectPoly(e - 0.1, e + 0.1, -0.1, 0.1), 'a post'); if (o.open) add(rectPoly(-1.68, -1.58, 0.1, 3.2), 'the gate, swung back'); else add(rectPoly(-1.65, 1.65, -0.05, 0.05), 'the gate, shut'); break;
    case 'cmbHedgerow': { const G = HP.lib.hedgeRun(o); add([G.corner(0, -G.hb), G.corner(1, -G.hb), G.corner(1, G.hb), G.corner(0, G.hb)].map(p => p.map(r3)), 'the hedgerow’s bank'); break; }
    case 'cmbRoad': break;
    default: add(rectPoly(K.foot[0], K.foot[1], K.foot[2], K.foot[3]), K.label.toLowerCase());
  }
  return P; }
/* what a walker stands on above the ground: the houses' porches, at the floor; the garage's slab */
function decks(ctx, sp) { const o = sp.options, D = [], HP = ctx.CmbHousesPieces;
  if (sp.kind === 'cmbHouse') { const Hh = HP.CMB_HOUSES[o.v], rec = Hh.rec(Hh); (rec.porches || []).forEach((p, i) => D.push({ id: 'porch' + (i + 1), floor: r3(HP.FLOOR + (p.z || 0)), side: p.side || 'S', pts: rectPoly(p.e0, p.e1, p.n0, p.n1) })); }
  else if (sp.kind === 'cmbGarage') D.push({ id: 'slab', floor: 0.12, pts: rectPoly(-2.4, 2.4, -3.4, 3.4) });
  return D; }

function sidecar(ctx, sp, pic) {
  const { d, f } = pic, first = sp.first, cols = colliders(ctx, sp), dk = decks(ctx, sp), bb = RB.boundsOf(d.model), K = ctx.NmcStores.KINDS[sp.kind], HP = ctx.CmbHousesPieces;
  const bodyCols = sp.kind === 'cmbHouse' ? cols.filter(c => /body/.test(c.what)) : cols, solid = bodyCols.flatMap(c => c.pts.map(p => p[1])), south = solid.length ? Math.min(...solid) : K.foot[2];
  const toPx = (e, n, z) => MB.toPx(f, sp.dir, e, n, z);
  const lights = d.lamps.map(l => ({ at: [r3(-l.p[0]), r3(-l.p[1]), r3(l.p[2])], px: toPx(-l.p[0], -l.p[1], l.p[2]), ...LK.kindOf(l, 'incandescent'), intensity: r3(l.I), reachM: r3(l.r), when: 'night', castsShadows: true }));
  const stations = d.st.map(s => ({ id: s.id, verb: s.verb, at: (s.at || []).map(r3), stand: (s.stand || []).map(r3), px: s.at ? toPx(s.at[0], s.at[1], s.at[2]) : null }));
  const seen = (face) => (face === 'N' ? -1 : 1) * Math.cos(sp.dir * Math.PI / 4) < 0;
  const boards = pic.boards.map(b => ({ id: b.id, face: b.face || 'S', seen: seen(b.face || 'S'), words: b.words === undefined ? null : b.words, waitingFor: b.waiting === undefined ? null : b.waiting,
    lettering: b.words ? 'painted on the board in this sprite, one art pixel a pixel' : 'none: the board is drawn blank; the names go on as a layer of their own over these corners once the owner gives them',
    cornersM: b.corners.map(c => c.map(r3)), cornersPx: b.corners.map(c => toPx(c[0], c[1], c[2])) }));
  const rowDirs = [...new Set(sp.rowDirs)].sort();
  const side = { schema: 'hidden-harbours/cmb-houses-piece@1', generatedBy: 'cmb-houses-kit/bake.cjs, CmbHousesPieces ' + HP.revision, key: sp.name, piece: sp.piece, kind: sp.kind,
    name: K.label, defType: 'SetPieceDef', scenes: sp.scenes, ids: sp.ids, kitPiece: sp.kit, reuses: sp.reuses,
    units: 'metres, the piece’s own frame: +e east, +n north, +z up from its ground point (the pivot); the show face south, turned to the sprite’s facing',
    sprite: { file: sp.name + '.png', w: f.w, h: f.h, pivotPx: [f.px, f.py], pivotUnity: [+(f.px / f.w).toFixed(6), +((f.h - f.py) / f.h).toFixed(6)], ppu: PPU, dir: sp.dir, glow: f.night ? sp.name + '_glow.png' : null,
      rowFacings: rowDirs, drawnAt: sp.kit ? 'a kit piece: no row places it yet' : rowDirs.some(r => r !== sp.dir) ? 'in the map’s own turn (facing 4): a flat junction, the record’s facing does not turn it' : 'the rows’ own facing' },
    size: d.dims, bounds: bb, foot: [0, 0], footprint: K.foot, layer: sp.layer, walk: sp.walk || (cols.length ? 'solid' : 'open'), mount: first ? first.standsOn || 'ground' : 'ground', colliders: cols, decks: dk,
    sort: { southEdgeM: r3(south), pivotYOffsetUnits: r3(south * SE), note: sp.kind === 'cmbHouse' ? 'YSortSprite.SortPivotYOffset: the foot of the house’s main body’s south wall (porches and steps are in front of it), in the piece’s own frame before its facing. A row with its own SortY in the record overrides this.' : sp.layer === 'floor' ? 'on the floor layer: under everything that stands on it' : 'YSortSprite.SortPivotYOffset: the foot of its southmost solid edge, in the piece’s own frame before its facing. A row with its own SortY in the record overrides this.' },
    stations, options: sp.options, boards, era: LK.eraFor(ERA[sp.kind], sp, lights, boards),
    light: { emitters: [...new Set(d.EM.filter(Boolean).map(n => n.split(':')[0]))], when: lights.length || f.night ? 'dusk to dawn (the game’s lamp rule)' : 'none', lights } };
  if (sp.kind === 'cmbRoad') side.tiling = { moduleM: HP.MODULE, modulePx: [HP.MODULE * PPU, r3(HP.MODULE * PPU * SE)], note: 'Flat, one tone a surface, no edge step: a straight, bend, tee, end or mouth fills its 7 m cell to the pixel, so the pieces butt both ways. The Y is three cells square.', surface: HP.RD[sp.options.s] };
  if (sp.kind === 'cmbHedgerow') side.run = { lengthM: r3(HP.lib.hedgeRun(sp.options).L), openEnds: [sp.options.open0 ? 'start' : null, sp.options.open1 ? 'end' : null].filter(Boolean), note: 'One straight run of the row’s line. An open end is cut on the mitre with the next run and has no end face or edge step: the next run carries on.' };
  if (sp.building) { const wins = new Set(d.EM.filter(n => /^win/.test(n || ''))).size, opt = (k) => first ? first.options['cmb.' + k] || null : null, Hh = sp.kind === 'cmbHouse' ? HP.CMB_HOUSES[sp.options.v] : null;
    side.building = { door: d.door ? { at: [r3(d.door.e), r3(d.door.n), r3(d.door.z)], facing: d.door.facing, px: toPx(d.door.e, d.door.n, d.door.z) } : null, glowingWindows: wins, floor: r3(d.dims && d.dims.floor || 0),
      form: Hh ? Hh.label : 'a one-bay garage, clad as its house', storeys: sp.kind === 'cmbHouse' ? (sp.options.v === 4 ? 2 : [1, 2, 5, 7].includes(sp.options.v) ? 1.5 : 1) : 1,
      kitchen: opt('kitchen'), bathroom: opt('bathroom'), forSale: opt('forSale'), interiorNote: 'Exteriors only in this lane: the interior is not drawn.' }; }
  return side; }

function drawAll(ctx, P, log) { return P.sprites.map(sp => { const pic = picture(ctx, sp); if (log) log(sp, pic.f); return Object.assign({ sp }, pic); }); }

function bake(outDir, opts) { opts = opts || {}; const real = !!opts.real, ctx = load(), P = plan(), t0 = Date.now(), files = {}, sidecars = {}, gdir = path.join(KIT, 'gameplay'), pdir = path.join(KIT, 'pins');
  fs.mkdirSync(outDir, { recursive: true }); if (real) { fs.mkdirSync(gdir, { recursive: true }); fs.mkdirSync(pdir, { recursive: true }); for (const f of fs.readdirSync(gdir)) if (f.endsWith('.gameplay.json')) fs.unlinkSync(path.join(gdir, f)); }
  const put = (name, w, h, rgba, rects) => { const file = path.join(outDir, name + '.png'), bytes = H.png(w, h, rgba); fs.writeFileSync(file, bytes); files[name + '.png'] = { w, h, sha256: sha(bytes) };
    if (real) fs.writeFileSync(file + '.meta', META.sheetMeta(META.readOr(file + '.meta'), rects)); };
  const done = drawAll(ctx, P, (sp, f) => console.log('BAKED ' + sp.name + ' ' + f.w + 'x' + f.h + ' pivot ' + f.px + ',' + f.py + (f.night ? ' +glow (' + f.lit + ' px)' : '') + (sp.kit ? '  kit' : '  x' + sp.ids.length) + (f.dashes ? '  (' + f.dashes + ' dash px)' : '') + (f.toned ? '  (' + f.toned + ' toned)' : '')));
  for (const { sp, d, f, boards, fronts } of done) { const rect = (nm) => [{ name: nm, x: 0, y: 0, w: f.w, h: f.h, pivotX: +(f.px / f.w).toFixed(6), pivotY: +((f.h - f.py) / f.h).toFixed(6) }];
    put(sp.name, f.w, f.h, f.day, rect(sp.name)); if (f.night) put(sp.name + '_glow', f.w, f.h, f.night, rect(sp.name + '_glow'));
    const sc = sidecar(ctx, sp, { d, f, boards, fronts }), text = JSON.stringify(sc, null, 1) + '\n'; sp.lightCount = sc.light.lights.length; sp.boards = sc.boards; sp.sort = sc.sort; sidecars[sp.name + '.gameplay.json'] = sha(Buffer.from(text, 'utf8'));
    if (real) fs.writeFileSync(path.join(gdir, sp.name + '.gameplay.json'), text); sp.f = f; }
  const HP = ctx.CmbHousesPieces;
  const today = { schema: 'hidden-harbours/cmb-houses-today@1',
    note: 'The Group E pieces of keyscene.cmb_village, keyscene.cmb_route_91, keyscene.cmb_fork and keyscene.cmb_marina_ashore as baked: one sprite per distinct picture, each row pointing at its sprite (a hedgerow at its runs, a road or lane at the pieces it is laid from), and the kit’s pieces no row places yet. Written by bake.cjs; do not edit by hand.',
    kit: { folder: 'docs/art/rigs/cmb-houses-kit', scripts: SCRIPTS.map(f => ({ path: f, sha256Lf: sha(lf(path.join(RIGS, f))) })), revisions: { NmcStores: ctx.NmcStores.revision, CmbMarinaPieces: ctx.CmbMarinaPieces.revision, CmbResortPieces: ctx.CmbResortPieces.revision, CmbCoursePieces: ctx.CmbCoursePieces.revision, CmbHousesPieces: HP.revision } },
    bake: { sky: MB.BAKE_SKY, lit: 0, outline: false, edgeStep: MB.EDGE_STEP, sunRes: SUN_RES, skyShare: 'one flat value a face (flatSky)', dashFaces: String(FACES), ppu: PPU, facing: 'each row’s own Dir (the Y in the map’s own turn)', night: '_glow', importSizeCap: 4096,
      roads: 'edge step off (unstep), one tone a surface (flatTones), 7 m module', hedgerows: 'one sprite a straight run; the edge step off at an open end only' },
    scenes: P.scenes.map(s => ({ id: s.id, file: s.file, sha256Lf: s.sha256Lf, placed: s.rec.placed, rows: s.rec.rows.length, groupE: s.rec.rows.filter(r => String(r.options['cmb.artGroup'] || '') === GROUP).length })),
    sprites: P.sprites.map(sp => ({ name: sp.name, piece: sp.piece, kind: sp.kind, dir: sp.dir, file: sp.name + '.png', w: sp.f.w, h: sp.f.h, pivotPx: [sp.f.px, sp.f.py], glow: sp.f.night ? sp.name + '_glow.png' : null, sidecar: 'gameplay/' + sp.name + '.gameplay.json', rows: sp.ids.length, kit: sp.kit, opaque: sp.f.opaque })),
    rows: P.rows.map(({ row, scene, sp, runs, states }) => Object.assign({ id: row.id, scene, sprite: sp.name }, sp.dir !== row.dir ? { drawnAt: sp.dir } : {},
      runs ? { runs: runs.map(q => ({ sprite: q.sp.name, at: q.at, z: row.z })) } : {}, states ? { states: Object.fromEntries(Object.entries(states).map(([k, v]) => [k, v.name])) } : {},
      { at: row.at, z: row.z, dir: row.dir, standsOn: row.standsOn || 'ground', sortY: row.hasSortY ? row.sortY : null })),
    laid: P.laid.map(L => ({ id: L.row.id, scene: L.scene, surface: L.surface, at: L.row.at, z: L.row.z, dir: L.row.dir, sizeM: L.row.options['cmb.size'] || null, source: L.row.options['cmb.source'] || null, pieces: L.pieces, note: L.note })),
    kitPieces: P.sprites.filter(sp => sp.kit).map(sp => sp.name), notBakedHere: P.elsewhere, files, sidecars };
  const tf = path.join(outDir, 'cmbHouses.today.json'); fs.writeFileSync(tf, JSON.stringify(today, null, 1) + '\n');
  if (real) { const sh = (n) => (files[n] || {}).sha256 || '-';
    fs.writeFileSync(path.join(pdir, 'sprites.tsv'), ['sprite\tpiece\tkind\tdir\tw\th\tpivotX\tpivotY\tpngSha256\tglowSha256\tsidecarSha256\tbuilding\tlights\trows\tkit'].concat(P.sprites.map(sp => [sp.name, sp.piece, sp.kind, sp.dir, sp.f.w, sp.f.h, sp.f.px, sp.f.py, sh(sp.name + '.png'), sh(sp.name + '_glow.png'), sidecars[sp.name + '.gameplay.json'], sp.building ? 1 : 0, sp.lightCount, sp.ids.length, sp.kit ? 1 : 0].join('\t'))).join('\n') + '\n');
    fs.writeFileSync(path.join(pdir, 'rows.tsv'), ['id\tsprite\thow'].concat(today.rows.flatMap(r => r.runs ? r.runs.map(q => [r.id, q.sprite, 'run'].join('\t')) : r.states ? Object.entries(r.states).map(([k, v]) => [r.id, v, k === (r.sprite.includes('Open') ? 'open' : 'shut') ? 'row' : 'state:' + k].join('\t')) : [[r.id, r.sprite, 'row'].join('\t')]),
      today.laid.flatMap(L => L.pieces.map(p => [L.id, p, 'laid'].join('\t')))).join('\n') + '\n');
    fs.writeFileSync(path.join(pdir, 'scripts.tsv'), ['path\tsha256Lf'].concat(today.kit.scripts.map(s => s.path + '\t' + s.sha256Lf), P.scenes.map(s => s.file + '\t' + s.sha256Lf)).join('\n') + '\n');
    fs.writeFileSync(tf + '.meta', META.textMeta(META.readOr(tf + '.meta'))); fs.writeFileSync(outDir + '.meta', META.folderMeta(META.readOr(outDir + '.meta')));
    for (const f of fs.readdirSync(outDir)) if (f.endsWith('.png') && !files[f]) { fs.unlinkSync(path.join(outDir, f)); if (fs.existsSync(path.join(outDir, f + '.meta'))) fs.unlinkSync(path.join(outDir, f + '.meta')); console.log('REMOVED ' + f + ' (no row or kit piece draws it)'); } }
  console.log('DONE ' + P.sprites.length + ' sprites (' + P.sprites.filter(s => s.kit).length + ' kit pieces no row places yet) for ' + P.rows.length + ' rows and ' + P.laid.length + ' laid surfaces (' + P.elsewhere.length + ' Group E rows drawn elsewhere) in ' + ((Date.now() - t0) / 1000).toFixed(1) + ' s' + (real ? '' : ' (a scratch out dir: no metas, sidecars or pins)'));
  return today; }

if (require.main === module) { const arg = process.argv[2]; bake(path.resolve(arg || path.join(ROOT, ART)), { real: !arg }); }
module.exports = { ART, SCENES, SCRIPTS, SUN_RES, FACES, PIECES, LAID, KIT_PIECES, HOUSE_V, frameOf, runsOf, load, plan, picture, unstepNear, flatTones, colliders, decks, sidecar, drawAll, bake };
