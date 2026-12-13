'use strict';
/* bake.cjs: the golf course's pieces (Cumberland, Group C), the ones no kit already draws.
     node docs/art/rigs/cmb-course-kit/bake.cjs [outDir]
   Node 18+, built-ins only. No Unity, no browser. The resort's bake (cmb-resort-kit/bake.cjs), for the course: reads the clubhouse's
   and the course's records (keyscene.cmb_clubhouse, keyscene.cmb_course), draws every row whose piece cmbCoursePieces.js builds (and the
   club's gate sign with the resort's builder) through NmcStores' rasteriser (CoastalPass.light, the fixed 40 degree camera, 32 px = 1 m)
   under the bake sky every Nine Mile Creek sheet uses, the silhouette stepped one tone darker in place of an outline, every scattered
   single pixel taken out (the marina's finish()), the sky's share one flat value a face and the short dashes the sun's map leaves taken
   out (the resort's flatSky and cleanDashes, here on the roofs and the bridge and deck rails too), and writes:
     <outDir>/<Sprite>.png          the piece, cropped, its pivot the record's ground point
     <outDir>/<Sprite>_glow.png     only for the clubhouse: its window and door glass as it glows after dark, in three flat steps, and
                                    nothing else (the game lights every lamp); the same size and pivot (drawn over the day sprite)
     <outDir>/CmbCourse_BunkerLip_r<r>.png  a bunker's turf lip in eight pieces, one sheet a bowl radius, a sprite a piece, each piece's
                                    pivot the bowl's centre (the record's point): the eight laid at one point make the ring
     <outDir>/cmbCourse.today.json  the manifest: script hashes, the records' hashes, every row -> its sprite, its place, its sort line,
                                    each board's corners, the bunker sheets, every PNG's and sidecar's sha256
     gameplay/<Sprite>.gameplay.json  the sidecar (beside this script): size, foot, colliders, decks, sort line, stations, lights, boards
     pins/*.tsv                     plain tables a test reads without a JSON parser
   Rows that draw the same picture share one sprite. The club's name board and the PRO SHOP board are drawn on the clubhouse: their rows
   point at its sprite. The golf carts are drawn at all four facings, whether a row stands at a facing or not. A tee's markers are the
   same pair turned half round, so facing 0 shares facing 4's picture and 6 shares 2's. A hole's board and a hole's flag are drawn facing
   the camera (facing 4) whatever the row's facing, so their words read; the row keeps its own facing.
   A .meta is written once (fresh GUID) and on a re-bake only its rects and pivots change. The default outDir is
   Assets/_Project/Art/Sprites/Cumberland/Course; with another outDir no meta, sidecar or pin is written. */
const fs = require('fs'), path = require('path'), vm = require('vm'), crypto = require('crypto');
const MB = require('../cmb-marina-kit/bake.cjs'), RB = require('../cmb-resort-kit/bake.cjs'), H = require('../nmc-shore-kit/lib/host.cjs'), KS = require('../nmc-shore-kit/lib/keyScene.cjs'), META = require('../cmb-marina-kit/lib/meta.cjs'), DS = require('../cmb-marina-kit/lib/despeckle.cjs'), LK = require('../cmb-marina-kit/lib/lampKinds.cjs');
const KIT = __dirname, RIGS = path.resolve(KIT, '..'), ROOT = path.resolve(RIGS, '../../..');
const ART = 'Assets/_Project/Art/Sprites/Cumberland/Course', DATA = 'Assets/_Project/Data/KeyScenes/';
const SCENES = [{ id: 'keyscene.cmb_clubhouse', file: DATA + 'KeyScene_cmb_clubhouse.asset' }, { id: 'keyscene.cmb_course', file: DATA + 'KeyScene_cmb_course.asset' }];
const SCRIPTS = RB.SCRIPTS.concat(['cmb-course-kit/cmbCoursePieces.js']);
const PPU = MB.PPU, SE = Math.sin(40 * Math.PI / 180), SUN_RES = RB.SUN_RES;
/* the faces whose short dashes and specks are cleaned (the resort's cleanDashes): the roofs, and the thin timber the sun's map dashes the
   same way, the bridges' rails, posts, stringers and curbs and the deck's rail (shoreLaneLib's rail) */
const FACES = /^(roof|bridge\.(rail|post|stringer|curb|cap)|rail\.(top|bottom|post))/;
const r3 = (v) => +(+v).toFixed(3), sha = (b) => crypto.createHash('sha256').update(b).digest('hex'), lf = (f) => Buffer.from(fs.readFileSync(f, 'utf8').replace(/\r\n/g, '\n'), 'utf8');
const rectPoly = (e0, e1, n0, n1) => [[r3(e0), r3(n0)], [r3(e1), r3(n0)], [r3(e1), r3(n1)], [r3(e0), r3(n1)]];
const num = (r, key, re) => { const m = re.exec(String(r.options[key] || '')); if (!m) throw new Error(r.id + ': ' + key + ' does not match ' + re); return m; };

/* the cart path's bridge carries a wheel curb */
const CART = new Set(['structure.cmb_cart_bridge']);
/* record piece -> the kind that draws it, its sprite's name, its options; face: the one facing it is drawn at; fold: facings that share
   another's picture; dirs: facings drawn whether a row stands at them or not; lip: a bunker's lip, a sheet of eight pieces a radius */
/* each piece's era (the owner's round 7, 2026-12-05: signs and lamps follow the building's own age and look): the links and its
   clubhouse are new, built with the resort, so the clubhouse, its gate sign, the drive lamps and the hole boards are contemporary, and
   every lamp on them is LED. Written into the sidecar of every building and every piece with a lamp or a board; the bake stops if a lamp
   does not fit its piece's era. */
const ERA = { cmbClubhouse: 'contemporary', cmbGateSign: 'contemporary', cmbDriveLamp: 'contemporary', cmbHoleSign: 'contemporary' };
const PIECES = {
  clubhouse: { kind: 'cmbClubhouse', name: () => 'Clubhouse', building: true },
  gateSign: { kind: 'cmbGateSign', opts: () => ({ words: 'CUMBERLAND|LINKS' }), name: () => 'GateSign', label: 'The club’s gate sign', reuse: 'cmb-resort-kit (Group B): B.cmbGateSign, the resort’s gate sign, lettered CUMBERLAND / LINKS on both faces' },
  cartShed: { kind: 'cmbCartShed', name: () => 'CartShed' },
  golfCart: { kind: 'cmbGolfCart', name: () => 'GolfCart', dirs: [0, 2, 4, 6] },
  bagRack: { kind: 'cmbBagRack', name: () => 'BagRack' },
  teeMarkers: { kind: 'cmbTeeMarkers', name: () => 'TeeMarkers', fold: { 0: 4, 6: 2 } },
  ballWasher: { kind: 'cmbBallWasher', name: () => 'BallWasher' },
  bench: { kind: 'cmbBench', name: () => 'Bench' },
  holeSign: { kind: 'cmbHoleSign', face: 4, opts: (r) => { const m = num(r, 'cmb.lettering', /^HOLE (\d+)\s+PAR (\d+)$/); return { n: +m[1], par: +m[2] }; }, name: (o) => 'HoleSign_' + o.n },
  greenFlag: { kind: 'cmbGreenFlag', face: 4, opts: (r) => ({ n: +num(r, 'cmb.cloth', /numbered (\d+)$/)[1] }), name: (o) => 'GreenFlag_' + o.n },
  pathLamp: { kind: 'cmbDriveLamp', name: () => 'DriveLamp' },
  footbridge: { kind: 'cmbFootbridge', walk: 'deck', opts: (r) => Object.assign({ w: +r.options['cmb.size'][0], L: +r.options['cmb.size'][1] }, CART.has(r.id) ? { cart: 1 } : {}), name: (o) => 'Footbridge' + (o.cart ? '_cart' : '') },
  bunkerEdge: { kind: 'cmbBunkerLip', lip: true, opts: (r) => ({ r: +r.options['cmb.size'][0] / 2 }) },
};
/* rows drawn on the clubhouse: the row -> the clubhouse's row, what it is there and its id */
const ON_HOST = { 'prop.cmb_club_name_board': ['structure.cmb_clubhouse', 'board', 'name'], 'prop.cmb_pro_shop_sign': ['structure.cmb_clubhouse', 'board', 'proShop'] };
const OCTANTS = [0, 1, 2, 3, 4, 5, 6, 7];

function load() { const ctx = RB.load(); vm.runInContext(fs.readFileSync(path.join(RIGS, SCRIPTS[SCRIPTS.length - 1]), 'utf8'), ctx, { filename: SCRIPTS[SCRIPTS.length - 1] }); return ctx; }

// ---- the rows, and the pictures they need --------------------------------------------------------------------------------------------
function plan() {
  const scenes = SCENES.map(s => { const rec = KS.read(path.join(ROOT, s.file)); if (rec.id !== s.id) throw new Error(s.file + ' is ' + rec.id); return { id: s.id, file: s.file, rec, sha256Lf: sha(lf(path.join(ROOT, s.file))) }; });
  const sprites = [], byKey = new Map(), rows = [], onHost = [], elsewhere = [], lips = new Map();
  const want = (P, r, dir, options) => { const key = P.kind + '|' + dir + '|' + JSON.stringify(options); let sp = byKey.get(key);
    if (!sp) { sp = { piece: r.piece, kind: P.kind, dir, options, building: !!P.building, flat: false, walk: P.walk || null, label: P.label || null, reuse: P.reuse || null, base: P.name(options, r), ids: [], rowDirs: [], scenes: [], first: r }; byKey.set(key, sp); sprites.push(sp); }
    return sp; };
  for (const s of scenes) for (const r of s.rec.rows) { const P = PIECES[r.piece];
    if (ON_HOST[r.id]) { const [host, what, id] = ON_HOST[r.id]; onHost.push({ row: r, scene: s.id, host, what, id }); continue; }
    if (!P) { elsewhere.push({ id: r.id, scene: s.id, piece: r.piece, group: String(r.options['cmb.artGroup'] || ''), drawnBy: r.options['cmb.reuse'] ? 'reused: ' + r.options['cmb.reuse'] : r.kit }); continue; }
    const options = P.opts ? P.opts(r) : {};
    if (P.lip) { let L = lips.get(options.r); if (!L) lips.set(options.r, L = { r: options.r, name: 'CmbCourse_BunkerLip_r' + options.r, ids: [] }); L.ids.push(r.id); rows.push({ row: r, scene: s.id, lip: L }); continue; }
    const dir = P.face != null ? P.face : P.fold && P.fold[r.dir] != null ? P.fold[r.dir] : r.dir, sp = want(P, r, dir, options);
    sp.ids.push(r.id); sp.rowDirs.push(r.dir); if (!sp.scenes.includes(s.id)) sp.scenes.push(s.id); rows.push({ row: r, scene: s.id, sp }); }
  for (const P of Object.values(PIECES)) if (P.dirs) { const first = sprites.find(q => q.kind === P.kind); if (!first) continue;
    for (const d of P.dirs) { const sp = want(P, first.first, d, first.options); if (!sp.scenes.length) { sp.scenes = first.scenes.slice(); sp.spare = true; } } }
  for (const sp of sprites) { const same = sprites.filter(q => q.base === sp.base); sp.name = 'CmbCourse_' + sp.base + (same.length > 1 ? '_d' + sp.dir : ''); }
  sprites.sort((a, b) => a.name < b.name ? -1 : a.name > b.name ? 1 : 0);
  return { scenes, sprites, rows, onHost, elsewhere, lips: [...lips.values()].sort((a, b) => a.r - b.r) };
}

// ---- one picture -------------------------------------------------------------------------------------------------------------------
function picture(ctx, sp) { ctx.frames = []; const d = MB.draw(ctx, sp), dashes = RB.cleanDashes(d, ctx.frames.find(fr => fr.W === d.w && fr.H === d.h), FACES), f = RB.padToPivot(MB.finish(d)), x = RB.extras(ctx, sp); f.dashes = dashes; return { d, f, boards: x.boards, fronts: x.fronts }; }

/* how a walker meets the piece: the clubhouse on its walls, its porch posts and its deck's rail (open at the deck's steps), the shed on its
   back, its ends and its posts (open along the front for the carts), the bridges on their rails; the tee markers and the flag stand in
   the walker's way no more than a tuft of grass; the rest on their foot */
function colliders(ctx, sp) { const K = ctx.NmcStores.KINDS[sp.kind], o = sp.options, P = [], add = (pts, what) => P.push({ type: 'polygon', blocks: 'walk', what, pts });
  switch (sp.kind) {
    case 'cmbClubhouse': add(rectPoly(-17.1, 9.1, -9.1, 7.1), 'the clubhouse'); for (const e of [-2.75, 2.75]) add(rectPoly(e - 0.11, e + 0.11, -10.51, -10.29), 'a porch post');
      add(rectPoly(9.1, 16, -6, -5.8), 'the deck rail'); add(rectPoly(9.1, 16, 5.8, 6), 'the deck rail'); add(rectPoly(15.8, 16, -5.8, -1.2), 'the deck rail'); add(rectPoly(15.8, 16, 1.2, 5.8), 'the deck rail'); break;
    case 'cmbCartShed': add(rectPoly(-6.1, 6.1, 2.9, 3.1), 'the shed’s back'); add(rectPoly(-6.1, -5.9, -3.1, 3.1), 'the shed’s west end'); add(rectPoly(5.9, 6.1, -3.1, 3.1), 'the shed’s east end');
      for (const e of [-3, 0, 3]) add(rectPoly(e - 0.08, e + 0.08, -3, -2.84), 'a post'); break;
    case 'cmbFootbridge': { const hw = (o.w || 1.6) / 2, hp = (o.L || 7) / 2 - 0.6; for (const sg of [-1, 1]) add(rectPoly(sg * (hw + 0.04) - 0.06, sg * (hw + 0.04) + 0.06, -hp - 0.06, hp + 0.06), 'the rail'); break; }
    case 'cmbTeeMarkers': case 'cmbGreenFlag': break;
    case 'cmbGateSign': { const hw = ctx.CmbResortPieces.lib.gateHalf(o && o.words); add(rectPoly(-hw, hw, -0.45, 0.35), (sp.label || K.label).toLowerCase()); break; }   // as wide as its words
    default: add(rectPoly(K.foot[0], K.foot[1], K.foot[2], K.foot[3]), (sp.label || K.label).toLowerCase());
  }
  return P; }
/* what a walker stands on above the ground: the clubhouse's porch, the pro shop's landing and the deck, with their steps; the shed's floor;
   a bridge's deck and its two ramps */
function decks(ctx, sp) { const o = sp.options, D = [];
  if (sp.kind === 'cmbClubhouse') D.push({ id: 'porch', floor: 0.5, pts: rectPoly(-3.2, 3.2, -10.7, -9) }, { id: 'porchStep', floor: [0, 0.5], pts: rectPoly(-1.2, 1.2, -11.05, -10.7) },
    { id: 'shopLanding', floor: 0.5, pts: rectPoly(-11.2, -8.8, -9.8, -9) }, { id: 'shopStep', floor: [0, 0.5], pts: rectPoly(-10.6, -9.4, -10.1, -9.8) },
    { id: 'deck', floor: 0.5, pts: rectPoly(9, 16, -6, 6) }, { id: 'deckSteps', floor: [0, 0.5], pts: rectPoly(16, 17.05, -1.2, 1.2) });
  else if (sp.kind === 'cmbCartShed') D.push({ id: 'floor', floor: 0.1, pts: rectPoly(-6, 6, -3, 3) });
  else if (sp.kind === 'cmbFootbridge') { const hw = (o.w || 1.6) / 2, hl = (o.L || 7) / 2, hp = hl - 0.6;
    D.push({ id: 'deck', floor: 0.35, pts: rectPoly(-hw, hw, -hp, hp) }, { id: 'rampSouth', floor: [0.04, 0.35], pts: rectPoly(-hw, hw, -hl, -hp) }, { id: 'rampNorth', floor: [0.35, 0.04], pts: rectPoly(-hw, hw, hp, hl) }); }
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
  const side = { schema: 'hidden-harbours/cmb-course-piece@1', generatedBy: 'cmb-course-kit/bake.cjs, CmbCoursePieces ' + ctx.CmbCoursePieces.revision, key: sp.name, piece: sp.piece, kind: sp.kind,
    name: sp.label || K.label, defType: 'SetPieceDef', scenes: sp.scenes, ids: sp.ids, reuses: sp.reuse,
    units: 'metres, the piece’s own frame: +e east, +n north, +z up from its ground point (the pivot); the show face south, turned to the sprite’s facing',
    sprite: { file: sp.name + '.png', w: f.w, h: f.h, pivotPx: [f.px, f.py], pivotUnity: [+(f.px / f.w).toFixed(6), +((f.h - f.py) / f.h).toFixed(6)], ppu: PPU, dir: sp.dir, glow: f.night ? sp.name + '_glow.png' : null,
      rowFacings: rowDirs, drawnAt: sp.spare ? 'a facing no row stands at yet (the carts are drawn at all four)' : rowDirs.length && rowDirs.some(r => r !== sp.dir) ? (PIECES[sp.piece].face != null ? 'facing the camera whatever the row’s facing, so its words read' : 'the same picture as the rows’ facing: the piece is the same turned half round') : 'the rows’ own facing' },
    size: d.dims, bounds: bb, foot: [0, 0], footprint: sp.kind === 'cmbGateSign' ? [cols[0].pts[0][0], cols[0].pts[1][0], -0.45, 0.35] : K.foot, layer: 'raised', walk: sp.walk || (cols.length ? 'solid' : 'open'), mount: first.standsOn || 'ground', colliders: cols, decks: dk,
    sort: { southEdgeM: r3(south), pivotYOffsetUnits: r3(south * SE), note: 'YSortSprite.SortPivotYOffset: the foot of its southmost solid edge, in the piece’s own frame before its facing. A row with its own SortY in the record overrides this.' },
    stations, options: sp.options, boards, era: LK.eraFor(ERA[sp.kind], sp, lights, boards),
    light: { emitters: [...new Set(d.EM.filter(Boolean).map(n => n.split(':')[0]))], when: lights.length || f.night ? 'dusk to dawn (the game’s lamp rule)' : 'none', lights } };
  if (sp.building) { const wins = new Set(d.EM.filter(n => /^win/.test(n || ''))).size; side.building = { door: d.door ? { at: [r3(d.door.e), r3(d.door.n), r3(d.door.z)], facing: d.door.facing, px: toPx(d.door.e, d.door.n, d.door.z) } : null, glowingWindows: wins,
    storeys: 1, kitchen: first.options['cmb.kitchen'] || null, bathroom: first.options['cmb.bathroom'] || null, holds: first.options['cmb.holds'] || null,
    windows: 'the shop window, the club room’s picture windows and the glazed doors one pane a leaf; the locker rooms’ high lights frosted', interiorNote: 'Exteriors only in this lane: the interior is not drawn.' }; }
  return side; }

function drawAll(ctx, P, log) { return P.sprites.map(sp => { const pic = picture(ctx, sp); if (log) log(sp, pic.f); return Object.assign({ sp }, pic); }); }
/* a bunker's lip in eight pieces cut from one picture of the whole ring (drawn and finished whole, so its silhouette steps only on the
   ring's own edges and the pieces meet without a seam). Each pixel goes to the piece its ground angle from the bowl's centre falls in; a
   pixel the cut would leave alone (no neighbour of its colour in its own piece) goes over to the piece beside it that has one. Each
   piece cropped to its pixels, its canvas grown to hold the bowl's centre, its pivot. The lip lies on the lawn and falls into it: its
   silhouette keeps its own tone, not the step one darker every standing piece takes (that would ring the bowl with a dark line) */
function unstep(pic) { const { d, f } = pic, ox = d.px - f.px, oy = d.py - f.py, W = f.w, A = (x, y) => x >= 0 && y >= 0 && x < W && y < f.h && f.day[(y * W + x) * 4 + 3] > 0; let n = 0;
  if (ox !== Math.round(ox) || oy !== Math.round(oy)) throw new Error('unstep: the picture was moved off the pixel');
  for (let y = 0; y < f.h; y++) for (let x = 0; x < W; x++) { if (!A(x, y) || (A(x - 1, y) && A(x + 1, y) && A(x, y - 1) && A(x, y + 1))) continue; const a = (y * W + x) * 4, b = ((y + oy) * d.w + x + ox) * 4;
    if (f.day[a] !== d.day[b] || f.day[a + 1] !== d.day[b + 1] || f.day[a + 2] !== d.day[b + 2]) { f.day[a] = d.day[b]; f.day[a + 1] = d.day[b + 1]; f.day[a + 2] = d.day[b + 2]; n++; } }
  if (n) DS.despeckle(f.day, W, f.h); return f; }   // and the dots its own tones leave go, as finish() takes them out
function cutLip(f) { const W = f.w, N = W * f.h, of = new Int8Array(N).fill(-1), key = (i) => f.day[i * 4] << 16 | f.day[i * 4 + 1] << 8 | f.day[i * 4 + 2];
  for (let i = 0; i < N; i++) if (f.day[i * 4 + 3]) { const e = (i % W + 0.5 - f.px) / PPU, n = -(((i / W) | 0) + 0.5 - f.py) / (SE * PPU); let a = Math.atan2(n, e); if (a < 0) a += 2 * Math.PI; of[i] = Math.min(7, Math.floor(a / (Math.PI / 4))); }
  const near = (i) => { const x = i % W, out = []; for (let dy = -1; dy <= 1; dy++) for (let dx = -1; dx <= 1; dx++) { if (!dx && !dy) continue; const X = x + dx, j = i + dy * W + dx; if (X >= 0 && X < W && j >= 0 && j < N && of[j] >= 0) out.push(j); } return out; };
  for (let pass = 0, moved = 1; moved && pass < 8; pass++) { moved = 0; for (let i = 0; i < N; i++) { if (of[i] < 0) continue; const nb = near(i).filter(j => key(j) === key(i)); if (!nb.length || nb.some(j => of[j] === of[i])) continue; of[i] = of[nb[0]]; moved++; } }
  return OCTANTS.map(oct => { let x0 = W, x1 = -1, y0 = f.h, y1 = -1; for (let i = 0; i < N; i++) if (of[i] === oct) { const x = i % W, y = (i / W) | 0; if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
    const w = x1 - x0 + 1, h = y1 - y0 + 1, day = new Uint8Array(w * h * 4); for (let y = y0; y <= y1; y++) for (let x = x0; x <= x1; x++) { const i = y * W + x; if (of[i] === oct) day.set(f.day.subarray(i * 4, i * 4 + 4), ((y - y0) * w + x - x0) * 4); }
    return { oct, f: RB.padToPivot({ w, h, px: f.px - x0, py: f.py - y0, day, night: null }) }; }); }
function drawLips(ctx, P, log) { return P.lips.map(L => { const cells = cutLip(unstep(picture(ctx, { kind: 'cmbBunkerLip', dir: 4, options: { r: L.r }, ids: [] })));
  const gap = 2, h = Math.max(...cells.map(c => c.f.h)), w = cells.reduce((s, c) => s + c.f.w, 0) + gap * (cells.length - 1), day = new Uint8Array(w * h * 4), frames = []; let x = 0;
  for (const c of cells) { const top = h - c.f.h; for (let y = 0; y < c.f.h; y++) day.set(c.f.day.subarray(y * c.f.w * 4, (y + 1) * c.f.w * 4), ((top + y) * w + x) * 4);
    frames.push({ sprite: L.name + '_o' + c.oct, oct: c.oct, rect: [x, 0, c.f.w, c.f.h], pivotPx: [c.f.px, c.f.py], pivotUnity: [+(c.f.px / c.f.w).toFixed(6), +((c.f.h - c.f.py) / c.f.h).toFixed(6)] }); x += c.f.w + gap; }
  if (log) log(L.name, w, h, frames.length); return { r: L.r, name: L.name, ids: L.ids, w, h, day, frames }; }); }

function bake(outDir, opts) { opts = opts || {}; const real = !!opts.real, ctx = load(), P = plan(), t0 = Date.now(), files = {}, sidecars = {}, gdir = path.join(KIT, 'gameplay'), pdir = path.join(KIT, 'pins');
  fs.mkdirSync(outDir, { recursive: true }); if (real) { fs.mkdirSync(gdir, { recursive: true }); fs.mkdirSync(pdir, { recursive: true }); for (const f of fs.readdirSync(gdir)) if (f.endsWith('.gameplay.json')) fs.unlinkSync(path.join(gdir, f)); }
  const put = (name, w, h, rgba, rects) => { const file = path.join(outDir, name + '.png'), bytes = H.png(w, h, rgba); fs.writeFileSync(file, bytes); files[name + '.png'] = { w, h, sha256: sha(bytes) };
    if (real) fs.writeFileSync(file + '.meta', META.sheetMeta(META.readOr(file + '.meta'), rects)); };
  const done = drawAll(ctx, P, (sp, f) => console.log('BAKED ' + sp.name + ' ' + f.w + 'x' + f.h + ' pivot ' + f.px + ',' + f.py + (f.night ? ' +glow (' + f.lit + ' px)' : '') + '  x' + sp.ids.length + (f.dashes ? '  (' + f.dashes + ' dash px)' : '')));
  for (const { sp, d, f, boards, fronts } of done) { const rect = (nm) => [{ name: nm, x: 0, y: 0, w: f.w, h: f.h, pivotX: +(f.px / f.w).toFixed(6), pivotY: +((f.h - f.py) / f.h).toFixed(6) }];
    put(sp.name, f.w, f.h, f.day, rect(sp.name)); if (f.night) put(sp.name + '_glow', f.w, f.h, f.night, rect(sp.name + '_glow'));
    const sc = sidecar(ctx, sp, { d, f, boards, fronts }, P.onHost), text = JSON.stringify(sc, null, 1) + '\n'; sp.lightCount = sc.light.lights.length; sp.boards = sc.boards; sidecars[sp.name + '.gameplay.json'] = sha(Buffer.from(text, 'utf8'));
    if (real) fs.writeFileSync(path.join(gdir, sp.name + '.gameplay.json'), text); sp.f = f; }
  const lips = drawLips(ctx, P, (name, w, h, n) => console.log('BAKED ' + name + ' ' + w + 'x' + h + ' (' + n + ' pieces)'));
  for (const m of lips) put(m.name, m.w, m.h, m.day, m.frames.map(fr => ({ name: fr.sprite, x: fr.rect[0], y: m.h - fr.rect[3], w: fr.rect[2], h: fr.rect[3], pivotX: fr.pivotUnity[0], pivotY: fr.pivotUnity[1] })));
  const club = P.sprites.find(s => s.kind === 'cmbClubhouse');
  const today = { schema: 'hidden-harbours/cmb-course-today@1',
    note: 'The new pieces of keyscene.cmb_clubhouse and keyscene.cmb_course as baked: one sprite per distinct picture, each row pointing at its sprite; the club’s two boards at the clubhouse; each bunker at its radius’s sheet of eight lip pieces. Written by bake.cjs; do not edit by hand.',
    kit: { folder: 'docs/art/rigs/cmb-course-kit', scripts: SCRIPTS.map(f => ({ path: f, sha256Lf: sha(lf(path.join(RIGS, f))) })), revisions: { NmcStores: ctx.NmcStores.revision, CmbMarinaPieces: ctx.CmbMarinaPieces.revision, CmbResortPieces: ctx.CmbResortPieces.revision, CmbCoursePieces: ctx.CmbCoursePieces.revision } },
    bake: { sky: MB.BAKE_SKY, lit: 0, outline: false, edgeStep: MB.EDGE_STEP, sunRes: SUN_RES, skyShare: 'one flat value a face (flatSky)', dashFaces: String(FACES), ppu: PPU, facing: 'each row’s own Dir (but see sprites[].drawnAt)', night: '_glow', importSizeCap: 4096 },
    scenes: P.scenes.map(s => ({ id: s.id, file: s.file, sha256Lf: s.sha256Lf, placed: s.rec.placed, rows: s.rec.rows.length })),
    sprites: P.sprites.map(sp => ({ name: sp.name, piece: sp.piece, kind: sp.kind, dir: sp.dir, file: sp.name + '.png', w: sp.f.w, h: sp.f.h, pivotPx: [sp.f.px, sp.f.py], glow: sp.f.night ? sp.name + '_glow.png' : null, sidecar: 'gameplay/' + sp.name + '.gameplay.json', rows: sp.ids.length, spare: !!sp.spare, opaque: sp.f.opaque })),
    rows: P.rows.map(({ row, scene, sp, lip }) => Object.assign({ id: row.id, scene, sprite: sp ? sp.name : lip.name }, sp && sp.dir !== row.dir ? { drawnAt: sp.dir } : {}, lip ? { pieces: lip.name + '_o0 .. _o7, each laid at the row’s point (the bowl’s centre)', radiusM: lip.r, layer: 'ground' } : {},
      { at: row.at, z: row.z, dir: row.dir, standsOn: row.standsOn || 'ground', sortY: row.hasSortY ? row.sortY : null })),
    onClubhouse: P.onHost.map(o => { const b = (club.boards || []).find(q => q.id === o.id); return { id: o.row.id, scene: o.scene, drawnOn: o.host, sprite: club.name, what: o.what, part: o.id, words: b ? b.words : null, waitingFor: b ? b.waitingFor : null }; }),
    bunkerLips: lips.map(m => ({ radiusM: m.r, file: m.name + '.png', w: m.w, h: m.h, rows: m.ids, layer: 'ground', walk: 'open: a lip 0.3 m high over the painted sand, walked over', frames: m.frames })),
    notBakedHere: P.elsewhere, files, sidecars };
  const tf = path.join(outDir, 'cmbCourse.today.json'); fs.writeFileSync(tf, JSON.stringify(today, null, 1) + '\n');
  if (real) { const sh = (n) => (files[n] || {}).sha256 || '-';
    fs.writeFileSync(path.join(pdir, 'sprites.tsv'), ['sprite\tpiece\tdir\tw\th\tpivotX\tpivotY\tpngSha256\tglowSha256\tsidecarSha256\tbuilding\tlights\trows'].concat(P.sprites.map(sp => [sp.name, sp.piece, sp.dir, sp.f.w, sp.f.h, sp.f.px, sp.f.py, sh(sp.name + '.png'), sh(sp.name + '_glow.png'), sidecars[sp.name + '.gameplay.json'], sp.building ? 1 : 0, sp.lightCount, sp.ids.length].join('\t'))).join('\n') + '\n');
    fs.writeFileSync(path.join(pdir, 'lips.tsv'), ['sheet\tsprite\toct\tx\ty\tw\th\tpivotX\tpivotY\tpngSha256'].concat(lips.flatMap(m => m.frames.map(fr => [m.name + '.png', fr.sprite, fr.oct, fr.rect[0], m.h - fr.rect[3], fr.rect[2], fr.rect[3], fr.pivotUnity[0], fr.pivotUnity[1], sh(m.name + '.png')].join('\t')))).join('\n') + '\n');
    fs.writeFileSync(path.join(pdir, 'rows.tsv'), ['id\tsprite'].concat(today.rows.map(r => [r.id, r.sprite].join('\t')), today.onClubhouse.map(b => [b.id, b.sprite].join('\t'))).join('\n') + '\n');
    fs.writeFileSync(path.join(pdir, 'scripts.tsv'), ['path\tsha256Lf'].concat(today.kit.scripts.map(s => s.path + '\t' + s.sha256Lf), P.scenes.map(s => s.file + '\t' + s.sha256Lf)).join('\n') + '\n');
    fs.writeFileSync(tf + '.meta', META.textMeta(META.readOr(tf + '.meta'))); fs.writeFileSync(outDir + '.meta', META.folderMeta(META.readOr(outDir + '.meta')));
    for (const f of fs.readdirSync(outDir)) if (f.endsWith('.png') && !files[f]) { fs.unlinkSync(path.join(outDir, f)); if (fs.existsSync(path.join(outDir, f + '.meta'))) fs.unlinkSync(path.join(outDir, f + '.meta')); console.log('REMOVED ' + f + ' (no row draws it)'); } }
  console.log('DONE ' + P.sprites.length + ' sprites and ' + lips.length + ' bunker sheets for ' + P.rows.length + ' rows and ' + P.onHost.length + ' rows on the clubhouse (' + P.elsewhere.length + ' rows drawn elsewhere) in ' + ((Date.now() - t0) / 1000).toFixed(1) + ' s' + (real ? '' : ' (a scratch out dir: no metas, sidecars or pins)'));
  return today; }

if (require.main === module) { const arg = process.argv[2]; bake(path.resolve(arg || path.join(ROOT, ART)), { real: !arg }); }
module.exports = { ART, SCENES, SCRIPTS, SUN_RES, FACES, PIECES, ON_HOST, OCTANTS, load, plan, picture, drawAll, unstep, cutLip, drawLips, colliders, decks, sidecar, bake };
