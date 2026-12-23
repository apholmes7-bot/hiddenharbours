'use strict';
/* bake.cjs: the resort's pieces (Cumberland, Group B), the ones no kit already draws.
     node docs/art/rigs/cmb-resort-kit/bake.cjs [outDir]
   Node 18+, built-ins only. No Unity, no browser. The marina's shore bake (cmb-marina-kit/bake.cjs), for the resort: reads the resort's
   record (keyscene.cmb_resort), draws every row whose piece cmbResortPieces.js builds, at the row's own facing, through NmcStores'
   rasteriser (CoastalPass.light, the fixed 40 degree camera, 32 px = 1 m) under the bake sky every Nine Mile Creek sheet uses, the
   silhouette stepped one tone darker in place of an outline, every scattered single pixel taken out (the marina's finish()), and writes:
     <outDir>/<Sprite>.png          the piece, cropped, its pivot the record's ground point
     <outDir>/<Sprite>_glow.png     only for a piece with windows: the window and door glass as it glows after dark, in three flat steps,
                                    and nothing else (the game lights every lamp); the same size and pivot (drawn over the day sprite)
     <outDir>/CmbResort_Walk<Type>.png  the boardwalk's modules, one sheet a type, a sprite a facing (straight 4, bend, steps, end 8)
     <outDir>/cmbResort.today.json  the manifest: script hashes, the record's hash, every row -> its sprite (or one per state), its place,
                                    its sort line, each board's and front's corners, the modules, every PNG's and sidecar's sha256
     gameplay/<Sprite>.gameplay.json  the sidecar (beside this script): size, foot, colliders, decks, sort line, stations, lights, boards
     pins/*.tsv                     plain tables a test reads without a JSON parser
   Rows that draw the same picture share one sprite. The name board, the DINING ROOM board and the dining front are drawn on the lodge:
   their rows point at the lodge's sprite. Rows another picture covers (the benches, the flagpole) are listed, not baked.
   The sun's shadow map is asked for at 64 texels a metre (SUN_RES): the pass's default (24) is coarser than the pixel and leaves rows of
   short dashes on the lodge's long roofs. Flat steps only (the owner's word of 2026-12-05): the sky's share of the light is one value
   a face (flatSky), so a dormer throws no fan of soft steps onto the roof beside it, and on a roof face the short dashes and specks the
   sun's map still leaves take their neighbours' tone (cleanDashes). Both are done on the frame the pass hands back, through this bake's
   load(); the shared pass is not changed.
   A .meta is written once (fresh GUID) and on a re-bake only its rects and pivots change. The default outDir is
   Assets/_Project/Art/Sprites/Cumberland/Resort; with another outDir no meta, sidecar or pin is written. */
const fs = require('fs'), path = require('path'), vm = require('vm'), crypto = require('crypto');
const MB = require('../cmb-marina-kit/bake.cjs'), H = require('../nmc-shore-kit/lib/host.cjs'), KS = require('../cmb-finish/records.cjs'), META = require('../cmb-marina-kit/lib/meta.cjs'), LK = require('../cmb-marina-kit/lib/lampKinds.cjs');
const KIT = __dirname, RIGS = path.resolve(KIT, '..'), ROOT = path.resolve(RIGS, '../../..');
const ART = 'Assets/_Project/Art/Sprites/Cumberland/Resort', SCENE = 'keyscene.cmb_resort', RECORD = 'Assets/_Project/Data/KeyScenes/KeyScene_cmb_resort.asset';
const SCRIPTS = ['nmc-set-pieces-kit/lib/weatherSky.js', 'nmc-set-pieces-kit/lib/coastalPass.js', 'plaza-stores/nmcStores.js', 'nmc-shore-kit/lib/shoreLaneLib.js', 'cmb-finish/cmbFinish.js', 'cmb-finish/cmbDetails.js', 'cmb-marina-kit/cmbMarinaPieces.js', 'cmb-resort-kit/cmbResortPieces.js'];
const PPU = MB.PPU, SE = Math.sin(40 * Math.PI / 180), SUN_RES = 64, HALF_RUN = 4.02;
const r3 = (v) => +(+v).toFixed(3), sha = (b) => crypto.createHash('sha256').update(b).digest('hex'), lf = (f) => Buffer.from(fs.readFileSync(f, 'utf8').replace(/\r\n/g, '\n'), 'utf8');
const rectPoly = (e0, e1, n0, n1) => [[r3(e0), r3(n0)], [r3(e1), r3(n0)], [r3(e1), r3(n1)], [r3(e0), r3(n1)]];

/* the marina steps: the plan's path.cmb_marina_steps from the brow of the lodge's lawn to the apron, in the row's frame (its point
   (223, -93), facing 4: east and north as the map's), each point's height above the row's ground (5.01 m) as the game's height source
   reads it (cmb_key_scenes.py ground()): the brow (225, -80) 5.60 m, the bend (222, -92) 5.07 m, the apron (222, -104) 3.40 m */
const STEPS = { pts: [[2, 13], [-1, 1], [-1, -11]], zs: [0.59, 0.06, -1.61] };
/* the fourth lot's cottage is the first design turned east for west and painted (step 1's recommended answer to Q8, which stands) */
const TURNED = new Set(['structure.cmb_resort_cottage_4']);
/* record piece -> the kind that draws it, its sprite's name, its options (or one sprite per state) */
/* each piece's era (the owner's round 7, 2026-12-05: signs and lamps follow the building's own age and look): the lodge is the resort's
   newer main building, and its gate sign and path lamps are new with it, so they are contemporary, with LED lamps; the guest cottages are
   old island summer cottages, rustic, a warm lamp at each door. Written into the sidecar of every building and every piece with a lamp
   or a board; the bake stops if a lamp does not fit its piece's era. */
const ERA = { cmbLodge: 'contemporary', cmbGateSign: 'contemporary', cmbPathLamp: 'contemporary', cmbCottage: 'rustic' };
const PIECES = {
  resortLodge: { kind: 'cmbLodge', name: () => 'Lodge', building: true },
  guestCottage: { kind: 'cmbCottage', building: true, opts: (r) => Object.assign({ design: String(r.options['cmb.design'] || 'a') }, TURNED.has(r.id) ? { turned: 1 } : {}), name: (o) => 'Cottage_' + o.design + (o.turned ? 'Turned' : '') },
  terraceTable: { kind: 'cmbTerraceTable', name: () => 'TerraceTable' },
  umbrella: { kind: 'cmbUmbrella', states: [{ state: 'open' }, { state: 'closed' }], name: (o) => 'Umbrella_' + o.state },
  lounger: { kind: 'cmbLounger', name: () => 'Lounger' }, planter: { kind: 'cmbPlanter', name: () => 'Planter' }, croquetSet: { kind: 'cmbCroquet', name: () => 'Croquet', flat: true },
  pathLamp: { kind: 'cmbPathLamp', name: () => 'PathLamp' }, gateSign: { kind: 'cmbGateSign', name: () => 'GateSign' },
  boardwalk: { kind: 'cmbWalk', flat: true, opts: (r, W) => W.get(r.id), name: (o, r) => 'Walk_' + r.id.slice(-2) },
  bankSteps: { kind: 'cmbBankSteps', flat: true, opts: () => STEPS, name: () => 'BankSteps' },
};
/* rows drawn on the lodge: the row -> the lodge's row, what it is there (a board or a front) and its id */
const ON_HOST = { 'prop.cmb_lodge_name_board': ['structure.cmb_resort_lodge', 'board', 'name'], 'prop.cmb_dining_sign': ['structure.cmb_resort_lodge', 'board', 'dining'],
  'structure.cmb_resort_dining_front': ['structure.cmb_resort_lodge', 'front', 'diningFront'] };
/* the boardwalk's generic modules: the type, its facings (a straight is the same turned half round) */
const MODULES = [{ type: 'straight', dirs: [4, 3, 2, 1] }, { type: 'bend', dirs: [0, 1, 2, 3, 4, 5, 6, 7] }, { type: 'steps', dirs: [0, 1, 2, 3, 4, 5, 6, 7] }, { type: 'end', dirs: [0, 1, 2, 3, 4, 5, 6, 7] }];

/* the sky's share of the light, one flat value a face (the owner's word of 2026-12-05: flat steps only). The pass weighs nine sky
   directions at every pixel, and where a dormer or a gable hides some of them from the roof beside it, the roof takes a fan of soft steps.
   Each face takes the median of its own pixels instead: the steps between faces and the sun's hard shadows stay, the fans go. Done on the
   frame the pass hands back, in this kit's load; the shared pass is not changed */
function flatSky(fr) { const gb = fr.gb, sv = fr.sv, N = fr.W * fr.H, hist = new Map(), mid = new Map();
  for (let i = 0; i < N; i++) if (gb.a[i]) { let h = hist.get(gb.fid[i]); if (!h) hist.set(gb.fid[i], h = new Uint32Array(256)); h[sv[i]]++; }
  for (const [f, h] of hist) { let tot = 0, acc = 0, k = 0; for (const c of h) tot += c; for (; k < 255; k++) { acc += h[k]; if (acc * 2 >= tot) break; } mid.set(f, k); }
  for (let i = 0; i < N; i++) if (gb.a[i]) sv[i] = mid.get(gb.fid[i]); return fr; }
function load() { const ctx = vm.createContext({ console }); for (const f of SCRIPTS) vm.runInContext(fs.readFileSync(path.join(RIGS, f), 'utf8'), ctx, { filename: f });
  const L = ctx.CoastalPass.light, model = L.model, frame = L.frame; L.model = (faces, M, o) => model(faces, M, Object.assign({}, o, { sunRes: SUN_RES }));
  L.frame = (mdl, C, W, H, o) => { const fr = frame(mdl, C, W, H, o); (ctx.frames = ctx.frames || []).push(fr); return fr.sv ? flatSky(fr) : fr; }; return ctx; }
/* short dashes on a roof: where a shadow's edge runs along a row of pixels, the sun's map (finer than the pixel, still a grid) puts some
   pixels of that row in the shadow and leaves their neighbours out: a row of short dashes, loose or hanging off a line (the ridge, a
   course line, the shadow's own edge). On a roof face, a run of up to DASH pixels one pixel tall, its ends in one other tone of its own
   face, takes that tone when the row below and the row above are both that tone, or one of them is and the other is a line of the run's
   own tone running on past both its ends (a bump on a horizontal line; the end of an upright line is not one). A course line is a long
   run and stays; a gap of as many pixels in such a line closes. The dot clean-up (finish) does the single pixels. Done on the frame, where
   each pixel's face is known */
const DASH = 3;
const ROOF = /^roof/;   // the faces cleaned: a kit may pass its own test (the course's bridge rails), the resort's are its roofs
function cleanDashes(d, fr, faces) { let n = 0, k = 0; for (; k < 4; k++) { const m = dashPass(d, fr, faces) + speckPass(d, fr, faces); n += m; if (!m) break; } return n; }   // until nothing changes: a dash over a dash goes in the second pass
/* and the specks the dash rule cannot see, on a roof face: a run one pixel tall of up to GAP pixels, the same tone on its row two pixels
   past both its ends, takes that tone (a gap in a course line, a dash beside one); and a patch of one tone of up to SPECK pixels, no more
   than three wide and two tall (a dot two pixels high), takes the tone most of the face's pixels around it have, when one tone has most */
const SPECK = 4, GAP = 6;
function speckPass(d, fr, faces) { if (!fr || fr.W !== d.w || fr.H !== d.h) return 0; const { gb, mdl } = fr, W = d.w, N = W * d.h, px = d.day, seen = new Uint8Array(N), T = faces || ROOF; let n = 0;
  const roof = (i) => gb.a[i] && T.test(mdl.TAGS[gb.tg[i]]), key = (i) => px[i * 4] << 16 | px[i * 4 + 1] << 8 | px[i * 4 + 2];
  const near = (i) => { const x = i % W; return [x > 0 ? i - 1 : -1, x < W - 1 ? i + 1 : -1, i >= W ? i - W : -1, i + W < N ? i + W : -1]; };
  const paint = (comp, k) => { for (const i of comp) { px[i * 4] = k >> 16 & 255; px[i * 4 + 1] = k >> 8 & 255; px[i * 4 + 2] = k & 255; n++; } };
  for (let i0 = 0; i0 < N; i0++) { if (seen[i0] || !roof(i0)) continue; const f = gb.fid[i0], c = key(i0), comp = [i0], st = [i0]; seen[i0] = 1;
    while (st.length) for (const j of near(st.pop())) if (j >= 0 && !seen[j] && gb.a[j] && gb.fid[j] === f && key(j) === c) { seen[j] = 1; comp.push(j); st.push(j); }
    if (comp.length > GAP) continue; const xs = comp.map(i => i % W), ys = comp.map(i => (i / W) | 0), xa = Math.min(...xs), xb = Math.max(...xs), ya = Math.min(...ys), yb = Math.max(...ys);
    if (ya === yb) { const r = ya * W, at = (x) => x >= 0 && x < W && gb.a[r + x] && gb.fid[r + x] === f ? key(r + x) : -1, L = at(xa - 1);
      if (L >= 0 && L === at(xb + 1) && L === at(xa - 2) && L === at(xb + 2)) { paint(comp, L); continue; } }
    if (comp.length > SPECK || xb - xa > 2 || yb - ya > 1) continue;
    const votes = new Map(), inC = new Set(comp); let tot = 0;
    for (const i of comp) for (const j of near(i)) if (j >= 0 && !inC.has(j) && gb.a[j] && gb.fid[j] === f) { const k = key(j); votes.set(k, (votes.get(k) || 0) + 1); tot++; }
    const ranked = [...votes].sort((a, b) => b[1] - a[1]);
    if (ranked.length && ranked[0][1] * 2 > tot && (ranked.length < 2 || ranked[1][1] < ranked[0][1])) paint(comp, ranked[0][0]); }
  return n; }
function dashPass(d, fr, faces) { if (!fr || fr.W !== d.w || fr.H !== d.h) return 0; const { gb, mdl } = fr, W = d.w, H = d.h, src = Uint8Array.from(d.day), px = d.day, T = faces || ROOF; let n = 0;
  const roof = (i) => gb.a[i] && T.test(mdl.TAGS[gb.tg[i]]), same = (i, j) => src[i * 4] === src[j * 4] && src[i * 4 + 1] === src[j * 4 + 1] && src[i * 4 + 2] === src[j * 4 + 2] && src[i * 4 + 3] === src[j * 4 + 3];
  for (let y = 2; y < H - 2; y++) for (let x = 3; x < W - 3;) { const i = y * W + x; if (!roof(i)) { x++; continue; } let e = x; while (e + 1 < W - 3 && roof(i + e + 1 - x) && gb.fid[i + e + 1 - x] === gb.fid[i] && same(i + e + 1 - x, i)) e++;
    const len = e - x + 1, f = gb.fid[i], ref = i - 1, tone = (j) => gb.a[j] && gb.fid[j] === f && same(j, ref) && !same(j, i), mine = (j) => gb.a[j] && same(j, i);
    const row = (o, test) => { for (let k = 0; k < len; k++) if (!test(i + o + k)) return false; return true; }, line = (o) => row(o, mine) && mine(i + o - 1) && mine(i + o - 2) && mine(i + o + len) && mine(i + o + len + 1);
    if (len <= DASH && tone(i - 1) && tone(i + len)) { const up = row(-W, tone), dn = row(W, tone);
      if ((up && dn) || (dn && line(-W)) || (up && line(W))) for (let k = 0; k < len; k++) { const j = (i + k) * 4; px[j] = src[ref * 4]; px[j + 1] = src[ref * 4 + 1]; px[j + 2] = src[ref * 4 + 2]; n++; } }
    // and a gap of up to DASH pixels in a horizontal line of one tone, the run's own tone above and below it: the line runs on through it
    if (len <= DASH && gb.a[i - 1] && gb.a[i + len] && gb.fid[i - 1] === f && gb.fid[i + len] === f && same(i - 1, i + len) && !same(i - 1, i) && same(i - 2, i - 1) && same(i + len + 1, i - 1)
      && row(-W, mine) && row(W, mine)) for (let k = 0; k < len; k++) { const j = (i + k) * 4; px[j] = src[(i - 1) * 4]; px[j + 1] = src[(i - 1) * 4 + 1]; px[j + 2] = src[(i - 1) * 4 + 2]; n++; }
    x = e + 1; }
  return n; }

/* ---- the boardwalk's lengths: each row runs joint to joint, a joint halfway between two rows' points, the first from its row's start and
   the last to its row's end (the plan's path.cmb_beach_walk, (193, -62) to (126, -126)); each end cut on the bisector with its
   neighbour's run, a step at the open ends. Map metres -> the row's own frame at its facing: (e, n) = -R(-dir 45 degrees) (map - point) */
function frameOf(dir) { const th = dir * Math.PI / 4, ct = Math.cos(th), st = Math.sin(th); return (w) => [-(ct * w[0] + st * w[1]), -(-st * w[0] + ct * w[1])]; }
function walkPlan(rows) { const W = rows.filter(r => r.piece === 'boardwalk').sort((a, b) => a.id < b.id ? -1 : 1), out = new Map(); if (!W.length) return out;
  const run = (r) => { const v = r.options['cmb.run']; return [+v[0], +v[1]]; }, mid = (p, q) => [(p[0] + q[0]) / 2, (p[1] + q[1]) / 2], unit = (v) => { const m = Math.hypot(v[0], v[1]); return [v[0] / m, v[1] / m]; };
  const J = [[W[0].at[0] - HALF_RUN * run(W[0])[0], W[0].at[1] - HALF_RUN * run(W[0])[1]]];
  for (let k = 0; k + 1 < W.length; k++) J.push(mid(W[k].at, W[k + 1].at));
  const last = W[W.length - 1]; J.push([last.at[0] + HALF_RUN * run(last)[0], last.at[1] + HALF_RUN * run(last)[1]]);
  const D = W.map((r, k) => unit([J[k + 1][0] - J[k][0], J[k + 1][1] - J[k][1]]));
  W.forEach((r, k) => { const toF = frameOf(r.dir), rel = (p) => toF([p[0] - r.at[0], p[1] - r.at[1]]).map(r3), dirF = (d) => toF(d).map(v => +v.toFixed(4));
    out.set(r.id, { a: rel(J[k]), b: rel(J[k + 1]), inDir: k > 0 ? dirF(D[k - 1]) : null, outDir: k + 1 < W.length ? dirF(D[k + 1]) : null, end: k === 0 ? 'a' : k === W.length - 1 ? 'b' : '',
      mapA: J[k].map(r3), mapB: J[k + 1].map(r3) }); });
  return out; }

// ---- the rows, and the pictures they need --------------------------------------------------------------------------------------------
function plan() {
  const rec = KS.read(path.join(ROOT, RECORD)); if (rec.id !== SCENE) throw new Error(RECORD + ' is ' + rec.id);
  const scene = { id: SCENE, file: RECORD, rec, sha256Lf: sha(lf(path.join(ROOT, RECORD))) }, W = walkPlan(rec.rows);
  const sprites = [], byKey = new Map(), rows = [], onHost = [], elsewhere = [];
  for (const r of rec.rows) { const P = PIECES[r.piece];
    if (ON_HOST[r.id]) { const [host, what, id] = ON_HOST[r.id]; onHost.push({ row: r, host, what, id }); continue; }
    if (!P) { elsewhere.push({ id: r.id, piece: r.piece, group: String(r.options['cmb.artGroup'] || ''), drawnBy: r.options['cmb.reuse'] ? 'reused: ' + r.options['cmb.reuse'] : r.piece === 'flagpole' ? 'cmb-marina-kit (Group A): CmbMarina_Flagpole' : r.kit }); continue; }
    const base = P.opts ? P.opts(r, W) : {}, states = P.states || [null], mine = {};
    for (const st of states) { const options = Object.assign({}, base, st || {}), clean = Object.assign({}, options); delete clean.mapA; delete clean.mapB;
      const key = P.kind + '|' + r.dir + '|' + JSON.stringify(clean); let sp = byKey.get(key);
      if (!sp) { sp = { piece: r.piece, kind: P.kind, dir: r.dir, options: clean, map: options.mapA ? { a: options.mapA, b: options.mapB } : null, building: !!P.building, flat: !!P.flat, base: P.name(clean, r), ids: [], first: r }; byKey.set(key, sp); sprites.push(sp); }
      sp.ids.push(r.id); mine[st ? st.state : 'day'] = sp; }
    rows.push({ row: r, sps: mine }); }
  for (const sp of sprites) { const same = sprites.filter(q => q.base === sp.base); sp.name = 'CmbResort_' + sp.base + (same.length > 1 ? '_d' + sp.dir : ''); }
  return { scene, sprites, rows, onHost, elsewhere, walk: W };
}

// ---- one picture -------------------------------------------------------------------------------------------------------------------
/* the builder's own published extras (its boards, its fronts) are not kept on the model: build once more to read them */
function extras(ctx, sp) { const NS = ctx.NmcStores, C = { s: NS.resolve(sp.kind, sp.options), out: [], lamps: [], st: [], dir: sp.dir, floor: 0, indoor: null, win: 0 }; NS.B[sp.kind](C); return { boards: C.boards || [], fronts: C.fronts || [] }; }
/* grow the canvas (transparent) until the pivot lies on it: an umbrella stands on its table's top, its ground point below the drawing */
function padToPivot(f) { const l = Math.max(0, -Math.floor(f.px)), t = Math.max(0, -Math.floor(f.py)), r = Math.max(0, Math.ceil(f.px) - f.w + 1), b = Math.max(0, Math.ceil(f.py) - f.h + 1);
  if (!l && !t && !r && !b) return f; const w = f.w + l + r, h = f.h + t + b, grow = (src) => { if (!src) return null; const o = new Uint8Array(w * h * 4); for (let y = 0; y < f.h; y++) o.set(src.subarray(y * f.w * 4, (y + 1) * f.w * 4), ((y + t) * w + l) * 4); return o; };
  return Object.assign({}, f, { w, h, px: f.px + l, py: f.py + t, day: grow(f.day), night: grow(f.night) }); }
function picture(ctx, sp) { ctx.frames = []; const d = MB.draw(ctx, sp), dashes = cleanDashes(d, ctx.frames.find(fr => fr.W === d.w && fr.H === d.h)), f = padToPivot(MB.finish(d)), x = extras(ctx, sp); f.dashes = dashes; return { d, f, boards: x.boards, fronts: x.fronts }; }

/* how a walker meets the piece: buildings on their walls' outline (the lodge's verandah rail open at its steps, the third cottage's deck
   rail open at its steps), furniture on its foot; the walks and steps are decks, walked on, and block nothing */
function colliders(ctx, sp) { const K = ctx.NmcStores.KINDS[sp.kind], o = sp.options, P = [], add = (pts, what) => P.push({ type: 'polygon', blocks: 'walk', what, pts });
  switch (sp.kind) {
    case 'cmbLodge': add(rectPoly(-32.1, 32.1, -8.1, 11.1), 'the lodge'); add(rectPoly(-32.1, -15.9, -11.1, -8.1), 'the dining room and bar');
      add(rectPoly(-15.9, -2.6, -10.95, -10.75), 'the verandah rail'); add(rectPoly(2.6, 32.1, -10.95, -10.75), 'the verandah rail'); add(rectPoly(31.75, 32.1, -10.75, -8.1), 'the verandah rail'); break;
    case 'cmbCottage': if (o.design === 'b') add(rectPoly(-3.25, 3.25, -3.25, 3.45), 'the cottage and its screened porch');
      else if (o.design === 'c') { add(rectPoly(-4.05, 0.6, -0.65, 3.25), 'the cottage'); add(rectPoly(0.6, 4.05, -2.85, 3.25), 'the wing'); add(rectPoly(-4.0, -2.4, -2.8, -2.66), 'the deck rail'); add(rectPoly(-1.4, 0.55, -2.8, -2.66), 'the deck rail'); add(rectPoly(-4.0, -3.86, -2.66, -0.65), 'the deck rail'); }
      else add(rectPoly(-3.85, 3.85, -1.65, 3.25), 'the cottage'); break;
    case 'cmbGateSign': { const hw = ctx.CmbResortPieces.lib.gateHalf(o && o.words); add(rectPoly(-hw, hw, -0.45, 0.35), K.label.toLowerCase()); break; }   // as wide as its words
    case 'cmbUmbrella': break;
    case 'cmbCroquet': add(rectPoly(5.95, 6.65, -3.98, -3.5), 'the mallet stand'); break;
    case 'cmbWalk': case 'cmbBankSteps': break;
    default: add(rectPoly(K.foot[0], K.foot[1], K.foot[2], K.foot[3]), K.label.toLowerCase());
  }
  return P; }
/* what a walker stands on above the ground: the verandah, a cottage's porch or deck, the boardwalk, the steps' treads */
function decks(ctx, sp) { const o = sp.options, RP = ctx.CmbResortPieces.lib, D = [];
  const unit = (v) => { const m = Math.hypot(v[0], v[1]) || 1; return [v[0] / m, v[1] / m]; }, quad = (a, b, w, qi, qo) => { const d = unit([b[0] - a[0], b[1] - a[1]]), [ra, la] = RP.cutCorners(a, d, qi, w), [rb, lb] = RP.cutCorners(b, d, qo, w); return [ra, rb, lb, la].map(p => p.map(r3)); };
  if (sp.kind === 'cmbLodge') { D.push({ id: 'verandah', floor: 0.6, pts: rectPoly(-16, 32, -10.75, -8.1) }, { id: 'verandahSteps', floor: [0, 0.6], pts: rectPoly(-2.6, 2.6, -12.2, -11) }); }
  else if (sp.kind === 'cmbCottage' && o.design === 'b') D.push({ id: 'porch', floor: 0.4, pts: rectPoly(-3.2, 3.2, -3.2, -0.8), note: 'inside the screens: entered by the screen door' });
  else if (sp.kind === 'cmbCottage' && o.design === 'c') D.push({ id: 'deck', floor: 0.35, pts: rectPoly(-4, 0.6, -2.8, -0.6) });
  else if (sp.kind === 'cmbWalk') D.push({ id: 'walk', floor: 0.2, pts: quad(o.a, o.b, 1.8, o.end === 'a' ? null : o.inDir, o.end === 'b' ? null : o.outDir) });
  else if (sp.kind === 'cmbBankSteps') o.pts.slice(1).forEach((b, s) => { const a = o.pts[s], qi = s > 0 ? unit([a[0] - o.pts[s - 1][0], a[1] - o.pts[s - 1][1]]) : null, qo = s + 2 < o.pts.length ? unit([o.pts[s + 2][0] - b[0], o.pts[s + 2][1] - b[1]]) : null;
    D.push({ id: 'flight' + (s + 1), floor: [r3(o.zs[s]), r3(o.zs[s + 1])], pts: quad(a, b, 1.8, qi, qo) }); });
  return D; }

function sidecar(ctx, sp, pic, onHost) {
  const { d, f } = pic, first = sp.first, cols = colliders(ctx, sp), dk = decks(ctx, sp), bb = boundsOf(d.model), K = ctx.NmcStores.KINDS[sp.kind];
  // an umbrella stands in its table: it sorts a hand in front of the table's south edge (-1.05), so its canopy draws over the table
  const solid = cols.flatMap(c => c.pts.map(p => p[1])), south = sp.kind === 'cmbUmbrella' ? -1.1 : solid.length && !sp.flat ? Math.min(...solid) : Math.min(...(dk.length ? dk.flatMap(q => q.pts.map(p => p[1])) : [K.foot[2]]));
  const toPx = (e, n, z) => MB.toPx(f, sp.dir, e, n, z);
  const lights = d.lamps.map(l => ({ at: [r3(-l.p[0]), r3(-l.p[1]), r3(l.p[2])], px: toPx(-l.p[0], -l.p[1], l.p[2]), ...LK.kindOf(l), intensity: r3(l.I), reachM: r3(l.r), when: 'night', castsShadows: true }));
  const stations = d.st.map(s => ({ id: s.id, verb: s.verb, at: (s.at || []).map(r3), stand: (s.stand || []).map(r3), px: s.at ? toPx(s.at[0], s.at[1], s.at[2]) : null }));
  const hosted = (what, id) => onHost.filter(o => o.what === what && o.id === id && sp.ids.includes(o.host)).map(o => o.row.id);
  // a board's face is seen when it faces the camera at the sprite's facing (the gate sign at facing 0 shows its north face)
  const seen = (face) => (face === 'N' ? -1 : 1) * Math.cos(sp.dir * Math.PI / 4) < 0;
  const boards = pic.boards.map(b => ({ id: b.id, rows: hosted('board', b.id), face: b.face || 'S', seen: seen(b.face || 'S'), words: b.words, waitingFor: b.waiting,
    lettering: b.words ? 'painted on the board in this sprite, one art pixel a pixel' : 'none: the board is drawn blank; the name goes on as a layer of its own over these corners once the owner gives it',
    cornersM: b.corners.map(c => c.map(r3)), cornersPx: b.corners.map(c => toPx(c[0], c[1], c[2])) }));
  const fronts = pic.fronts.map(q => ({ id: q.id, rows: hosted('front', q.id), what: q.what, cornersM: q.corners.map(c => c.map(r3)), cornersPx: q.corners.map(c => toPx(c[0], c[1], c[2])) }));
  const side = { schema: 'hidden-harbours/cmb-resort-piece@1', generatedBy: 'cmb-resort-kit/bake.cjs, CmbResortPieces ' + ctx.CmbResortPieces.revision, key: sp.name, piece: sp.piece, kind: sp.kind,
    name: K.label, defType: 'SetPieceDef', scenes: [SCENE], ids: sp.ids,
    units: 'metres, the piece’s own frame: +e east, +n north, +z up from its ground point (the pivot); the show face south, turned to the sprite’s facing',
    sprite: { file: sp.name + '.png', w: f.w, h: f.h, pivotPx: [f.px, f.py], pivotUnity: [+(f.px / f.w).toFixed(6), +((f.h - f.py) / f.h).toFixed(6)], ppu: PPU, dir: sp.dir, glow: f.night ? sp.name + '_glow.png' : null },
    size: d.dims, bounds: bb, foot: [0, 0], footprint: sp.kind === 'cmbGateSign' ? [cols[0].pts[0][0], cols[0].pts[1][0], -0.45, 0.35] : K.foot, layer: sp.flat ? 'ground' : 'raised', walk: sp.flat ? 'deck' : cols.length ? 'solid' : 'open', mount: first.standsOn || 'ground', colliders: cols, decks: dk,
    sort: { southEdgeM: r3(south), pivotYOffsetUnits: r3(south * SE), note: sp.flat ? 'A deck on the ground: it sorts under anything standing on or beside it (layer ground).' : sp.kind === 'cmbUmbrella' ? 'Stands in its table (the same point): sorts just in front of the table so the canopy draws over it.' : 'YSortSprite.SortPivotYOffset: the foot of its southmost solid edge, in the piece’s own frame before its facing. A row with its own SortY in the record overrides this.' },
    stations, options: sp.options, map: sp.map, boards, fronts, era: LK.eraFor(ERA[sp.kind], sp, lights, boards),
    light: { emitters: [...new Set(d.EM.filter(Boolean).map(n => n.split(':')[0]))], when: lights.length || f.night ? 'dusk to dawn (the game’s lamp rule)' : 'none', lights } };
  if (sp.building) { const wins = new Set(d.EM.filter(n => /^win/.test(n || ''))).size; side.building = { door: d.door ? { at: [r3(d.door.e), r3(d.door.n), r3(d.door.z)], facing: d.door.facing, px: toPx(d.door.e, d.door.n, d.door.z) } : null, glowingWindows: wins,
    storeys: first.options['cmb.storeys'] || null, kitchen: first.options['cmb.kitchen'] || null, bathroom: first.options['cmb.bathroom'] || null, design: sp.options.design || null, turned: !!sp.options.turned,
    windows: 'houses: one-over-one sashes, no cross frame; the dining room’s picture windows and glazed doors one pane a leaf', interiorNote: 'Exteriors only in this lane: the interior is not drawn.' }; }
  return side; }
function boundsOf(model) { let b = [1e9, -1e9, 1e9, -1e9, 1e9, -1e9]; for (const f of model.faces) for (const p of f.v) { const e = -p[0], n = -p[1]; if (e < b[0]) b[0] = e; if (e > b[1]) b[1] = e; if (n < b[2]) b[2] = n; if (n > b[3]) b[3] = n; if (p[2] < b[4]) b[4] = p[2]; if (p[2] > b[5]) b[5] = p[2]; }
  return { e: [r3(b[0]), r3(b[1])], n: [r3(b[2]), r3(b[3])], z: [r3(b[4]), r3(b[5])] }; }

function drawAll(ctx, P, log) { return P.sprites.map(sp => { const pic = picture(ctx, sp); if (log) log(sp, pic.f); return Object.assign({ sp }, pic); }); }
/* the modules: each type's facings side by side on one sheet, bottoms level, two clear pixels between, a sprite a facing */
function drawModules(ctx, log) { return MODULES.map(M => { const cells = M.dirs.map(dir => { const sp = { kind: 'cmbWalkModule', dir, options: { type: M.type }, ids: [] }, pic = picture(ctx, sp); return { dir, f: pic.f }; });
  const gap = 2, h = Math.max(...cells.map(c => c.f.h)), w = cells.reduce((s, c) => s + c.f.w, 0) + gap * (cells.length - 1), day = new Uint8Array(w * h * 4); let x = 0;
  const name = 'CmbResort_Walk' + M.type[0].toUpperCase() + M.type.slice(1), frames = [];
  for (const c of cells) { const top = h - c.f.h; for (let y = 0; y < c.f.h; y++) day.set(c.f.day.subarray(y * c.f.w * 4, (y + 1) * c.f.w * 4), ((top + y) * w + x) * 4);
    frames.push({ sprite: name + '_d' + c.dir, dir: c.dir, rect: [x, 0, c.f.w, c.f.h], pivotPx: [c.f.px, c.f.py], pivotUnity: [+(c.f.px / c.f.w).toFixed(6), +((c.f.h - c.f.py) / c.f.h).toFixed(6)] }); x += c.f.w + gap; }
  if (log) log(name, w, h, frames.length); return { type: M.type, name, w, h, day, frames }; }); }

function bake(outDir, opts) { opts = opts || {}; const real = !!opts.real, ctx = load(), P = plan(), t0 = Date.now(), files = {}, sidecars = {}, gdir = path.join(KIT, 'gameplay'), pdir = path.join(KIT, 'pins');
  fs.mkdirSync(outDir, { recursive: true }); if (real) { fs.mkdirSync(gdir, { recursive: true }); fs.mkdirSync(pdir, { recursive: true }); for (const f of fs.readdirSync(gdir)) if (f.endsWith('.gameplay.json')) fs.unlinkSync(path.join(gdir, f)); }
  const put = (name, w, h, rgba, rects) => { const file = path.join(outDir, name + '.png'), bytes = H.png(w, h, rgba); fs.writeFileSync(file, bytes); files[name + '.png'] = { w, h, sha256: sha(bytes) };
    if (real) fs.writeFileSync(file + '.meta', META.sheetMeta(META.readOr(file + '.meta'), rects)); };
  const done = drawAll(ctx, P, (sp, f) => console.log('BAKED ' + sp.name + ' ' + f.w + 'x' + f.h + ' pivot ' + f.px + ',' + f.py + (f.night ? ' +glow (' + f.lit + ' px)' : '') + '  x' + sp.ids.length));
  for (const { sp, d, f, boards, fronts } of done) { const rect = (nm) => [{ name: nm, x: 0, y: 0, w: f.w, h: f.h, pivotX: +(f.px / f.w).toFixed(6), pivotY: +((f.h - f.py) / f.h).toFixed(6) }];
    put(sp.name, f.w, f.h, f.day, rect(sp.name)); if (f.night) put(sp.name + '_glow', f.w, f.h, f.night, rect(sp.name + '_glow'));
    const sc = sidecar(ctx, sp, { d, f, boards, fronts }, P.onHost), text = JSON.stringify(sc, null, 1) + '\n'; sp.lightCount = sc.light.lights.length; sp.boards = sc.boards; sp.fronts = sc.fronts; sidecars[sp.name + '.gameplay.json'] = sha(Buffer.from(text, 'utf8'));
    if (real) fs.writeFileSync(path.join(gdir, sp.name + '.gameplay.json'), text); sp.f = f; }
  const mods = drawModules(ctx, (name, w, h, n) => console.log('BAKED ' + name + ' ' + w + 'x' + h + ' (' + n + ' facings)'));
  for (const m of mods) put(m.name, m.w, m.h, m.day, m.frames.map(fr => ({ name: fr.sprite, x: fr.rect[0], y: m.h - fr.rect[3], w: fr.rect[2], h: fr.rect[3], pivotX: fr.pivotUnity[0], pivotY: fr.pivotUnity[1] })));
  const lodge = P.sprites.find(s => s.kind === 'cmbLodge');
  const today = { schema: 'hidden-harbours/cmb-resort-today@1',
    note: 'The new pieces of keyscene.cmb_resort as baked: one sprite per distinct picture, each row pointing at its sprite (an umbrella at one a state); the lodge’s boards and the dining front at the lodge. Written by bake.cjs; do not edit by hand.',
    kit: { folder: 'docs/art/rigs/cmb-resort-kit', scripts: SCRIPTS.map(f => ({ path: f, sha256Lf: sha(lf(path.join(RIGS, f))) })), revisions: { NmcStores: ctx.NmcStores.revision, CmbMarinaPieces: ctx.CmbMarinaPieces.revision, CmbResortPieces: ctx.CmbResortPieces.revision } },
    bake: { sky: MB.BAKE_SKY, lit: 0, outline: false, edgeStep: MB.EDGE_STEP, sunRes: SUN_RES, skyShare: 'one flat value a face (flatSky)', ppu: PPU, facing: 'each row’s own Dir', night: '_glow', importSizeCap: 4096 },
    scene: { id: SCENE, file: RECORD, sha256Lf: P.scene.sha256Lf, placed: P.scene.rec.placed, rows: P.scene.rec.rows.length },
    sprites: P.sprites.map(sp => ({ name: sp.name, piece: sp.piece, kind: sp.kind, dir: sp.dir, file: sp.name + '.png', w: sp.f.w, h: sp.f.h, pivotPx: [sp.f.px, sp.f.py], glow: sp.f.night ? sp.name + '_glow.png' : null, sidecar: 'gameplay/' + sp.name + '.gameplay.json', rows: sp.ids.length, opaque: sp.f.opaque })),
    rows: P.rows.map(({ row, sps }) => { const day = sps.day || sps.open; return Object.assign({ id: row.id, sprite: day.name }, sps.open ? { byState: { open: sps.open.name, closed: sps.closed.name }, stateNote: String(row.options['cmb.states'] || '') } : {},
      { at: row.at, z: row.z, dir: row.dir, standsOn: row.standsOn || 'ground', sortY: row.hasSortY ? row.sortY : null }, day.map ? { joints: day.map } : {}); }),
    onLodge: P.onHost.map(o => { const list = o.what === 'board' ? (lodge.boards || []) : (lodge.fronts || []), b = list.find(q => q.id === o.id); return { id: o.row.id, drawnOn: o.host, sprite: lodge.name, what: o.what, part: o.id, words: b && b.words !== undefined ? b.words : null, waitingFor: b && b.waitingFor !== undefined ? b.waitingFor : null }; }),
    modules: mods.map(m => ({ type: m.type, file: m.name + '.png', w: m.w, h: m.h, frames: m.frames })),
    notBakedHere: P.elsewhere, files, sidecars };
  const tf = path.join(outDir, 'cmbResort.today.json'); fs.writeFileSync(tf, JSON.stringify(today, null, 1) + '\n');
  if (real) { const sh = (n) => (files[n] || {}).sha256 || '-';
    fs.writeFileSync(path.join(pdir, 'sprites.tsv'), ['sprite\tpiece\tdir\tw\th\tpivotX\tpivotY\tpngSha256\tglowSha256\tsidecarSha256\tbuilding\tlights\trows'].concat(P.sprites.map(sp => [sp.name, sp.piece, sp.dir, sp.f.w, sp.f.h, sp.f.px, sp.f.py, sh(sp.name + '.png'), sh(sp.name + '_glow.png'), sidecars[sp.name + '.gameplay.json'], sp.building ? 1 : 0, sp.lightCount, sp.ids.length].join('\t'))).join('\n') + '\n');
    fs.writeFileSync(path.join(pdir, 'modules.tsv'), ['sheet\tsprite\tdir\tx\ty\tw\th\tpivotX\tpivotY\tpngSha256'].concat(mods.flatMap(m => m.frames.map(fr => [m.name + '.png', fr.sprite, fr.dir, fr.rect[0], m.h - fr.rect[3], fr.rect[2], fr.rect[3], fr.pivotUnity[0], fr.pivotUnity[1], sh(m.name + '.png')].join('\t')))).join('\n') + '\n');
    fs.writeFileSync(path.join(pdir, 'rows.tsv'), ['id\tsprite'].concat(today.rows.map(r => [r.id, r.sprite].join('\t')), today.rows.filter(r => r.byState).map(r => [r.id + '#closed', r.byState.closed].join('\t')), today.onLodge.map(b => [b.id, b.sprite].join('\t'))).join('\n') + '\n');
    fs.writeFileSync(path.join(pdir, 'scripts.tsv'), ['path\tsha256Lf'].concat(today.kit.scripts.map(s => s.path + '\t' + s.sha256Lf), [RECORD + '\t' + P.scene.sha256Lf]).join('\n') + '\n');
    fs.writeFileSync(tf + '.meta', META.textMeta(META.readOr(tf + '.meta'))); fs.writeFileSync(outDir + '.meta', META.folderMeta(META.readOr(outDir + '.meta')));
    for (const f of fs.readdirSync(outDir)) if (f.endsWith('.png') && !files[f]) { fs.unlinkSync(path.join(outDir, f)); if (fs.existsSync(path.join(outDir, f + '.meta'))) fs.unlinkSync(path.join(outDir, f + '.meta')); console.log('REMOVED ' + f + ' (no row draws it)'); } }
  console.log('DONE ' + P.sprites.length + ' sprites and ' + mods.length + ' module sheets for ' + P.rows.length + ' rows and ' + P.onHost.length + ' rows on the lodge (' + P.elsewhere.length + ' rows drawn elsewhere) in ' + ((Date.now() - t0) / 1000).toFixed(1) + ' s' + (real ? '' : ' (a scratch out dir: no metas, sidecars or pins)'));
  return today; }

if (require.main === module) { const arg = process.argv[2]; bake(path.resolve(arg || path.join(ROOT, ART)), { real: !arg }); }
module.exports = { ART, SCENE, RECORD, SCRIPTS, SUN_RES, STEPS, PIECES, ON_HOST, MODULES, load, plan, walkPlan, frameOf, flatSky, cleanDashes, padToPivot, extras, boundsOf, picture, drawAll, drawModules, colliders, decks, sidecar, bake };
