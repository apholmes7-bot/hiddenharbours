'use strict';
/* bakeWater.cjs: Cumberland marina's water side, re-baked from the wharf rig pass 2 and the marina kit at Cumberland's sizes.
     node docs/art/rigs/cmb-marina-kit/bakeWater.cjs [outDir]
   Node 18+, built-ins only. No Unity, no browser. Nothing here is new drawing: every module is the wharf rig's own family (quay,
   pier, float, finger, gangway, slipway, riprap) or a marina kit fixture (marinaRig.js), the same scripts Nine Mile Creek's water
   side was baked from (nmc-marina-kit/checks/bake-water-side.cjs), drawn the same way: 8 facings each, 32 px a metre, the bake sky
   (WeatherSky.at({ time: 14, cloud: 0.1, wind: 0.3 })), no outline, cropped cells packed into sheets under the 4096 import cap.

   What Cumberland's ground asks for (docs/design/cmb-key-scenes/README.md §2): the apron at +3.4 behind a steel bulkhead whose foot
   is the basin bed at -6.0; floats riding 0.5 m over the tide (tide range 4.4, so -1.7 to +2.7); a 16 m gangway from the apron
   down to them; the breakwater's crest at +3.6; the jetty's crest falling from +3.4 to +3.0; the launch ramp from +3.2 to -2.4.
   Heights are world heights (0 = mean water); each part's pivot is its module origin on the deck (fixed parts) or on the mean
   waterline (floats; the deck is `freeboard` above it), or the hinge at the top (gangway poses), as Nine Mile Creek's.

   Tiles. A float, finger, quay, pier, mound or ramp tile ends in a join where it meets the next tile, so a run of them reads as one
   piece; the 8 facings turn a run any way the plan's docks go. Fixtures. A pedestal, lamp, gate, dock box, pump-out or the waste
   station is the marina kit's fixture, drawn on a carrier float and cut out of it by the rig's own per-pixel part buffer.
   Night. A part with window glass also gets <file>_glow.png: those pixels only, as they glow after dark, the same size and cells as
   its day sheet. Lamps, bulbs and lanterns are not painted into it (the owner's rule of 2026-12-05): the game lights each lamp, and
   each lamp's place is in the manifest. A fixture with a lamp says which part of it is the lamp, and its kind and colour
   (`lamp`: the marina's fittings are new, so LED, after the owner's rulings of 2026-12-05), and its era, contemporary (round 7).

   Writes (the default outDir is Assets/_Project/Art/Sprites/Cumberland/MarinaWater; with another outDir no meta is written):
     CmbWater_<part>_<page>.png (+ _glow) . cmbMarinaWater.today.json (every part, frame, rect, pivot, sha256 and its rows)  */
const fs = require('fs'), path = require('path'), vm = require('vm'), crypto = require('crypto');
const META = require('./lib/meta.cjs'), host = require('../nmc-shore-kit/lib/host.cjs'), KS = require('../cmb-finish/records.cjs');
const DS = require('./lib/despeckle.cjs'), LK = require('./lib/lampKinds.cjs');
const KIT = __dirname, RIGS = path.resolve(KIT, '..'), ROOT = path.resolve(RIGS, '../../..');
const ART = 'Assets/_Project/Art/Sprites/Cumberland/MarinaWater', DATA = 'Assets/_Project/Data/KeyScenes';
const SCENES = ['keyscene.cmb_marina', 'keyscene.cmb_marina_ashore'];
const SCRIPTS = ['nmc-set-pieces-kit/lib/weatherSky.js', 'nmc-set-pieces-kit/lib/coastalPass.js', 'nmc-shipyard-kit/wharfRig2.geo.js', 'nmc-shipyard-kit/wharfRig2.fam.js',
  'nmc-shipyard-kit/wharfRig2.verbs.js', 'nmc-shipyard-kit/wharfRig2.js', 'nmc-shipyard-kit/wharfRig2.kit.js', 'nmc-marina-kit/marinaRig.js', 'nmc-marina-kit/marinaBoats.js',
  'nmc-marina-kit/marinaKit.js', 'nmc-marina-kit/marinaGangway.js'];
const BAKE_SKY = { time: 14, cloud: 0.1, wind: 0.3 }, PPU = 32, CAP = 4096, FACINGS = 8;
const TIDE_RANGE = 4.4, APRON = 3.4, BED = -6.0, FREEBOARD = 0.5, CREST = 3.6, GANGWAY = 16, GANG_W = 1.24, STEPS = 9;
const r3 = (v) => Math.round(v * 1000) / 1000, clone = (o) => JSON.parse(JSON.stringify(o));
const sha = (b) => crypto.createHash('sha256').update(b).digest('hex'), lf = (f) => Buffer.from(fs.readFileSync(f, 'utf8').replace(/\r\n/g, '\n'), 'utf8');

/* ---- the parts ----------------------------------------------------------------------------------------------------------------
   key, what it is, the record pieces it draws, the module (wharf rig family or preset and its options), the world height of its
   deck (fixed) and the bed under it. Sizes are the records' (cmb.size) where the rig's own limits allow; where not, said. */
const FLOAT = { hull: 'composite', freeboard: FREEBOARD, tideRange: TIDE_RANGE, bed: BED, fixtures: [] };
const PARTS = [
  { key: 'float_walk', label: 'a walkway float, a 10 m tile of the T-head and the east pier (composite hull, 3.0 m wide)', pieces: ['walkwayFloat'],
    mod: { key: 'float', o: Object.assign({}, FLOAT, { bays: 3, bayLen: 3.34, width: 3.0, faces: ['water', 'shore'], ends: { nx: 'join', px: 'join' }, marina: { conduits: ['shore'], items: [] } }) } },
  { key: 'float_walk_end', label: 'a walkway float’s end tile, 10 m, its outer end closed', pieces: ['walkwayFloat'],
    mod: { key: 'float', o: Object.assign({}, FLOAT, { bays: 3, bayLen: 3.34, width: 3.0, faces: ['water', 'shore'], ends: { nx: 'join', px: 'free' }, marina: { conduits: ['shore'], items: [] } }) } },
  { key: 'finger_12', label: 'a finger float, 12 m by 1.0 m, its root joined to the walkway, a pile at its tip', pieces: ['fingerFloat'],
    mod: { key: 'finger', o: Object.assign({}, FLOAT, { bays: 4, bayLen: 3.0, width: 1.0, freeboard: 0.45, ends: { nx: 'join', px: 'free' } }) } },
  { key: 'finger_8', label: 'a finger float, 8 m by 1.0 m (the east pier’s)', pieces: ['fingerFloat'],
    mod: { key: 'finger', o: Object.assign({}, FLOAT, { bays: 3, bayLen: 2.67, width: 1.0, freeboard: 0.45, ends: { nx: 'join', px: 'free' } }) } },
  { key: 'pier_fixed', label: 'the main pier’s fixed run, 15.5 m by 3 m, timber on cross-braced timber piles to the basin bed', pieces: ['fixedPier'], deck: APRON,
    mod: { key: 'pier', o: { bays: 5, bayLen: 3.1, width: 3.0, curb: 'wood', rail: 'none', tideRange: TIDE_RANGE, ends: { nx: 'join', px: 'free' }, fixtures: [] } } },
  { key: 'bulkhead_8', label: 'the bulkhead, an 8 m run: driven steel sheet piling from the bed at -6.0 to a timber curb at +3.4', pieces: ['bulkheadFace'], deck: APRON,
    mod: { key: 'quay', o: { face: 'steelSheet', bays: 2, bayLen: 4.0, width: 4, curb: 'wood', tideRange: TIDE_RANGE, ends: { nx: 'join', px: 'join' }, fixtures: [] } } },
  { key: 'bulkhead_4', label: 'the bulkhead’s return, a 4 m run of the same, drawn at its facing', pieces: ['bulkheadReturn'], deck: APRON,
    mod: { key: 'quay', o: { face: 'steelSheet', bays: 1, bayLen: 4.0, width: 4, curb: 'wood', tideRange: TIDE_RANGE, ends: { nx: 'join', px: 'join' }, fixtures: [] } } },
  { key: 'breakwater_8', label: 'the breakwater, an 8 m run of granite armour stone, crest +3.6, its toe on the bed', pieces: ['rubbleMound'], deck: CREST, scene: 'breakwater',
    mod: { key: 'breakwater', o: { bays: 2, bayLen: 4.0, width: 8, tideRange: TIDE_RANGE, variant: 1, ends: { nx: 'join', px: 'join' }, fixtures: [] } } },
  { key: 'breakwater_head', label: 'the breakwater’s head, an 8 m closed end of the same stone', pieces: ['rubbleHead'], deck: CREST,
    mod: { key: 'breakwater', o: { bays: 2, bayLen: 4.0, width: 8, tideRange: TIDE_RANGE, variant: 2, ends: { nx: 'join', px: 'free' }, fixtures: [] } } },
  { key: 'jetty_rubble_8', label: 'the jetty’s rubble, an 8 m run of the same stone, 6 m wide at its foot, crest +3.2', pieces: ['rubbleMound'], deck: 3.2, scene: 'jetty',
    mod: { key: 'breakwater', o: { bays: 2, bayLen: 4.0, width: 6, tideRange: TIDE_RANGE, variant: 3, ends: { nx: 'join', px: 'join' }, fixtures: [] } } },
  { key: 'jetty_deck_8', label: 'the jetty’s deck, an 8 m by 2.4 m timber run on short piles in the stone, a pipe rail on its basin side', pieces: ['jettyDeck'], deck: 3.3, bed: 2.4,
    mod: { key: 'lowPier', o: { bays: 2, bayLen: 4.0, width: 2.4, rail: 'pipe', railSides: ['water'], tideRange: TIDE_RANGE, ends: { nx: 'join', px: 'join' }, fixtures: [] } } },
  { key: 'ramp_run', label: 'the launch ramp, a 14.7 m tile of ribbed concrete 5 m wide falling 1.87 m (1 in 7.9); three make the 44 m ramp', pieces: ['launchRamp'], deck: 3.2, bed: -2.6,
    mod: { key: 'slipway', o: { run: 14.67, width: 5.0, toeZ: 3.2 - 1.87, tideRange: TIDE_RANGE, slipRails: false, fixtures: [] } } },
];
/* the marina kit's fixtures, each on a carrier float and cut out of it by part */
const FIXTURES = [
  { key: 'pedestal', label: 'a power and water pedestal: two 32 A outlets, two taps, a light dome', pieces: ['utilityPedestal'], item: { kind: 'pedestal2', id: 'pedestal0' }, lamp: { what: 'the light dome on its head', kind: 'LED' } },
  { key: 'dock_light', label: 'a bollard light on the float’s edge', pieces: [], item: { kind: 'dockLight' }, lamp: { what: 'the lens under its cap', kind: 'LED' } },
  { key: 'lamp_post', label: 'a marina lamp: a 4 m post, its lantern lit dusk to dawn (the records ask 3.5 m; the kit’s post is 4 m)', pieces: ['marinaLamp'], item: { kind: 'lampPost' }, lamp: { what: 'the lantern at the post’s head', kind: 'LED' } },
  { key: 'dock_box', label: 'a dock box: a white locker with a lid', pieces: ['dockBox'], item: { kind: 'dockBox' } },
  { key: 'gate', label: 'the security gate at a gangway’s head: card reader, self-closing leaf, fence panels, wings', pieces: ['gangwayGate'], item: { kind: 'gate', id: 'gate' }, lamp: { what: 'the lamp on the gate post’s head', kind: 'LED' } },
  { key: 'pump_out', label: 'the sewage pump-out', pieces: ['pumpOut'], item: { kind: 'pumpOut' } },
  { key: 'waste', label: 'the waste station: a bin screen, general and recycling bins, a bottle bank', pieces: ['binScreen'],
    items: [{ kind: 'binScreen', x: 0, y: 0.9, rot: 0, w: 4.8 }, { kind: 'binGeneral', x: -1.8, y: -0.25, rot: 0 }, { kind: 'binGeneral', x: -1.1, y: -0.25, rot: 0 },
      { kind: 'binRecycle', x: -0.4, y: -0.25, rot: 0 }, { kind: 'bottleBank', x: 0.6, y: -0.25, rot: 0 }] },
  { key: 'oil_tank', label: 'the bunded waste-oil tank', pieces: ['oilTank'], item: { kind: 'oilTank' } },
];

/* the sea face of Cumberland's bulkhead as the tide leaves it, laid over the rig's own steel sheet: a wet line where high water stops, the pale growth in
   patches rather than grain, weed reaching up from below, and rust under every other bolt of the wale. No size, height or fitting is changed */
function seaWall(G) { const was = G.FAMILIES.quay.build; G.FAMILIES.quay.build = (out, s, T) => { was(out, s, T); if (s.face !== 'steelSheet') return; const hx = s.L / 2, hy = s.W / 2, base = s.age > 0.45 ? 'rust' : 'steel', top = s.deckZ, h = (i, j) => G.hash2(i * 17 + 5, j * 29 + 3);
    const patch = (k) => (u, v) => { const j = Math.floor(v / 0.17), r = h(Math.floor(u / 0.38 + h(j, k) * 3), j + k); return r < 0.3 ? -1 : r > 0.9 ? 1 : 0; }, put = (a, b, z0, z1, m, t, tex, db) => { if (z1 - z0 > 0.03) G.decalY(out, hy, 1, a, b, z0, z1, m, t, tex, db); };
    G.at('face', 0, 0); const n = Math.round(s.L / 0.5), w = s.L / n;
    put(-hx, hx, T.barnBot, T.barnTop, base + 'B', 0.2, patch(11), 0.02); put(-hx, hx, T.weedBot, T.weedTop, base + 'G', -0.32, patch(23), 0.03);
    for (let i = 0; i < n; i++) { const a = -hx + i * w, b = a + w, q = h(i >> 1, 1), p = h(i, 2); put(a, b, T.barnTop - 0.08 - 0.12 * Math.round(q * 2), T.barnTop + 0.1, base + 'S', -1.2, null, 0.03); if (p > 0.45) put(a, b, T.weedTop, T.weedTop + 0.14 + 0.16 * Math.round(p * 2), base + 'G', -0.5, null, 0.035); }
    const k = Math.max(2, Math.round(s.L / 1.9)), z = top - 0.84; for (let i = 0; i < k; i += 2) { const x = -hx + s.L * (i + 0.5) / k, l = 0.7 + 0.5 * h(i, 7); put(x - 0.1, x + 0.1, z - l, z, 'rust', -0.1, null, 0.05); } }; }
function load() { const ctx = vm.createContext({ console }); for (const f of SCRIPTS) vm.runInContext(fs.readFileSync(path.join(RIGS, f), 'utf8'), ctx, { filename: f }); seaWall(ctx.WharfGeo2); return ctx; }

/* ---- one part's model --------------------------------------------------------------------------------------------------------- */
function define(ctx, part) { const K = ctx.WharfRig2Kit, G = ctx.WharfGeo2, m = { id: part.key, key: part.mod.key, grp: 1, rot: 0, at: [0, 0], o: clone(part.mod.o) };
  const s0 = G.resolve(m.key, m.o), floating = !!s0.floating, deck = floating ? 0 : part.deck;
  if (!floating) m.o.deckZ = deck; const bed = part.bed != null ? part.bed : BED, modelKey = 'cmb_' + part.key;
  K.define(modelKey, { label: 'Cumberland marina ' + part.key, tideRange: TIDE_RANGE, bed: () => bed, layout: () => ({ mods: [m], gangs: [], lines: [] }) });
  const s = G.resolve(m.key, Object.assign({}, m.o, { bed })); return { modelKey: 'harbour:' + modelKey, m, s, floating, deck, bed }; }
function defineFixture(ctx, fx) { const K = ctx.WharfRig2Kit, items = fx.items ? clone(fx.items) : [Object.assign({ x: 0, y: 0, rot: 0 }, fx.item)];
  const mk = (its) => ({ id: 'carrier', key: 'float', grp: 1, rot: 0, at: [0, 0], o: Object.assign({}, FLOAT, { bays: 2, bayLen: 3.0, width: 4.0, faces: [], ends: { nx: 'join', px: 'join' }, guidePiles: false, chain: false, swimLadder: false, fittings: { cleat: 0 }, marina: { conduits: [], items: its } }) });
  K.define('cmb_fx_' + fx.key, { label: 'Cumberland fixture ' + fx.key, tideRange: TIDE_RANGE, bed: () => BED, layout: () => ({ mods: [mk(items)], gangs: [], lines: [] }) });
  K.define('cmb_fx_bare', { label: 'Cumberland fixture carrier', tideRange: TIDE_RANGE, bed: () => BED, layout: () => ({ mods: [mk([])], gangs: [], lines: [] }) });
  return { modelKey: 'harbour:cmb_fx_' + fx.key, bare: 'harbour:cmb_fx_bare' }; }
function defineGangway(ctx, step) { const K = ctx.WharfRig2Kit, drop = r3((APRON - (TIDE_RANGE / 2 + FREEBOARD)) + ((TIDE_RANGE) * step / (STEPS - 1)));
  const g = { id: 'gangway', hinge: [0, 0, 0], u: [1, 0], L: GANGWAY, W: GANG_W, floatGrp: null, landZ: () => -drop }, modelKey = 'cmb_gangway_s' + step;
  K.define(modelKey, { label: 'Cumberland gangway', tideRange: TIDE_RANGE, bed: () => -10, layout: () => ({ mods: [], gangs: [g], lines: [] }) });
  return { modelKey: 'harbour:' + modelKey, drop, tide: r3(TIDE_RANGE / 2 - TIDE_RANGE * step / (STEPS - 1)) }; }

/* ---- the frames ----------------------------------------------------------------------------------------------------------------- */
/* the window glass among the glowing materials (MarinaGeo.EMI: of lamp, bulb and win, only win; the game lights the lamps): which pixels, and their colour after dark in three flat steps of
   the kit's own glow colour, the step chosen by how light the pixel is by day (the rig itself draws no night glow) */
function glowOf(ctx, fr, day) { const keys = fr.mdl.matKeys || [], EMI = ctx.MarinaGeo.EMI, N = fr.w * fr.h, out = Buffer.alloc(N * 4); let n = 0;
  for (let i = 0; i < N; i++) { if (!fr.gb.a[i] || !day[i * 4 + 3]) continue; const k = String(keys[fr.gb.mi[i]] || '').replace(/[:@|].*$/, ''), e = k === 'win' ? EMI[k] : null; if (!e) continue;
    const hex = e.c || (e.cyc ? e.cyc[e.ph || 0] : '#ffd185'), c = [1, 3, 5].map(j => parseInt(hex.slice(j, j + 2), 16)), L = (day[i * 4] * 0.3 + day[i * 4 + 1] * 0.59 + day[i * 4 + 2] * 0.11) / 255;
    const k3 = L < 0.42 ? 0.7 : L < 0.62 ? 0.85 : 1; out[i * 4] = Math.round(c[0] * k3); out[i * 4 + 1] = Math.round(c[1] * k3); out[i * 4 + 2] = Math.round(c[2] * k3); out[i * 4 + 3] = 255; n++; }
  return { px: out, n }; }
function frames(ctx, modelKey, keep) { const W = ctx.WharfRig2, sky = ctx.WeatherSky.at(BAKE_SKY), out = [];
  for (let frame = 0; frame < FACINGS; frame++) { const dir = (FACINGS - frame) % FACINGS, o = { dir, ppu: PPU, tide: 0, shelter: 0, wind: { w: 0, gust: 0, dir: 1 } }, fr = W.frame(modelKey, o);
    const day = Buffer.from(W.view(fr, 'lit', sky, { outline: false })), N = fr.w * fr.h, mask = keep ? keep(fr) : null;
    if (mask) for (let i = 0; i < N; i++) if (!mask[i]) day[i * 4 + 3] = 0;
    DS.despeckle(day, fr.w, fr.h);   // no scattered single pixels (the owner's rule 1), after the cut so a cut edge leaves none either
    const G = glowOf(ctx, fr, day), nightPx = G.px, anyGlow = G.n;
    let x0 = fr.w, y0 = fr.h, x1 = -1, y1 = -1; for (let y = 0; y < fr.h; y++) for (let x = 0; x < fr.w; x++) if (day[(y * fr.w + x) * 4 + 3]) { if (x < x0) x0 = x; if (y < y0) y0 = y; if (x > x1) x1 = x; if (y > y1) y1 = y; }
    if (x1 < 0) throw new Error(modelKey + ' draws nothing at dir ' + dir);
    const C = fr.C || {}, ce = C.ce != null ? C.ce : Math.cos(40 * Math.PI / 180);
    out.push({ frame, dir, w: fr.w, h: fr.h, px: fr.px, py: fr.py, ce, x0, y0, x1, y1, day, night: anyGlow ? nightPx : null, glowPx: anyGlow });
    W.clearCache(); }
  return out; }
/* the pixels a fixture adds to its carrier, by part */
function fixtureKeep(ctx, f) { const W = ctx.WharfRig2, bare = new Set(); for (let frame = 0; frame < 1; frame++) { const fr = W.frame(f.bare, { dir: 4, ppu: PPU, tide: 0, shelter: 0 }); for (const p of fr.mdl.PARTS) bare.add(p); W.clearCache(); }
  return (fr) => { const N = fr.w * fr.h, k = new Uint8Array(N), P = fr.mdl.PARTS; for (let i = 0; i < N; i++) if (fr.gb.a[i] && !bare.has(P[fr.gb.part[i]])) k[i] = 1; return k; }; }

/* pack a part's 8 cells into sheets under the cap, as Nine Mile Creek's water side does */
function pack(name, cells, pivotZ) { let cw = 0, ch = 0; const ext = [];
  for (const c of cells) { const pyz = c.py - pivotZ * c.ce * PPU, x0 = Math.min(c.x0, c.px), y0 = Math.min(c.y0, Math.floor(pyz)), x1 = Math.max(c.x1, c.px), y1 = Math.max(c.y1, Math.ceil(pyz)); ext.push({ x0, y0, x1, y1, pyz }); cw = Math.max(cw, x1 - x0 + 1); ch = Math.max(ch, y1 - y0 + 1); }
  const maxCols = Math.floor(CAP / cw), maxRows = Math.floor(CAP / ch); if (!maxCols || !maxRows) throw new Error(name + ' cannot fit the ' + CAP + ' cap');
  const per = Math.min(FACINGS, maxCols * maxRows), sheets = [], frm = [];
  for (let start = 0, page = 0; start < cells.length; start += per, page++) { const fs8 = cells.slice(start, start + per), cols = Math.min(maxCols, fs8.length), rows = Math.ceil(fs8.length / cols), w = cols * cw, h = rows * ch;
    const day = Buffer.alloc(w * h * 4), night = Buffer.alloc(w * h * 4), file = 'CmbWater_' + name + '_' + page; let lit = 0;
    fs8.forEach((c, j) => { const e = ext[start + j], left = (j % cols) * cw, top = Math.floor(j / cols) * ch;
      // the cell's own pixels only: where the pivot lies outside the drawing the cell reaches past the frame's edge, and a whole-row copy
      // there would carry pixels over from the next row
      for (let y = Math.max(0, e.y0); y <= Math.min(c.h - 1, e.y1); y++) { const xa = Math.max(0, e.x0), xb = Math.min(c.w - 1, e.x1); if (xb < xa) continue; const i = (y * c.w + xa) * 4, k = ((top + y - e.y0) * w + left + xa - e.x0) * 4;
        c.day.copy(day, k, i, i + (xb - xa + 1) * 4); if (c.night) c.night.copy(night, k, i, i + (xb - xa + 1) * 4); }
      if (c.night) lit += c.glowPx;
      frm.push({ frame: c.frame, dir: c.dir, file: file + '.png', sprite: file + '_f' + c.frame, rect: [left, h - top - ch, cw, ch], native: [c.w, c.h], nativePivot: [c.px, c.py], crop: [e.x0, e.y0],
        pivot: [c.px - e.x0, r3(e.pyz - e.y0)], glow: !!c.night }); });
    sheets.push({ file: file + '.png', width: w, height: h, day, night: lit ? night : null, glowFile: lit ? file + '_glow.png' : null, glowPx: lit }); }
  return { cellSize: [cw, ch], sheets, frames: frm }; }

/* ---- the rows each part draws, from the two records ------------------------------------------------------------------------------ */
function rowsOf() { const out = []; for (const id of SCENES) { const file = DATA + '/KeyScene_' + id.replace('keyscene.', '') + '.asset', rec = KS.read(path.join(ROOT, file));
  for (const r of rec.rows) out.push({ id: r.id, scene: id, piece: r.piece, at: r.at, z: r.z, dir: r.dir, kit: r.kit, options: r.options }); } return out; }
function partFor(row) { const by = (k) => PARTS.find(p => p.key === k) || FIXTURES.find(p => p.key === k);
  switch (row.piece) {
    case 'walkwayFloat': return [by('float_walk'), by('float_walk_end')];
    case 'fingerFloat': return [/east_finger/.test(row.id) ? by('finger_8') : by('finger_12')];
    case 'rubbleMound': return [/jetty/.test(row.id) ? by('jetty_rubble_8') : by('breakwater_8')];
    case 'gangway': return [{ key: 'gangway_16' }];
    default: { const p = PARTS.find(q => q.pieces.includes(row.piece)) || FIXTURES.find(q => q.pieces.includes(row.piece)); return p ? [p] : []; } } }

function bake(outDir, opts) { opts = opts || {}; const real = !!opts.real, ctx = load(), t0 = Date.now(), files = {}, parts = [];
  fs.mkdirSync(outDir, { recursive: true });
  const put = (sheet, frm) => { const write = (file, rgba) => { const bytes = host.png(sheet.width, sheet.height, new Uint8Array(rgba.buffer, rgba.byteOffset, rgba.byteLength)); fs.writeFileSync(path.join(outDir, file), bytes); files[file] = { w: sheet.width, h: sheet.height, sha256: sha(bytes) };
      if (real) { const sprites = frm.filter(f => f.file === sheet.file).map(f => ({ name: (file.endsWith('_glow.png') ? f.sprite + '_glow' : f.sprite), x: f.rect[0], y: f.rect[1], w: f.rect[2], h: f.rect[3], pivotX: r3(f.pivot[0] / f.rect[2]), pivotY: +((f.rect[3] - f.pivot[1]) / f.rect[3]).toFixed(6) }));
        const mf = path.join(outDir, file) + '.meta'; fs.writeFileSync(mf, META.sheetMeta(META.readOr(mf), sprites)); } };
    write(sheet.file, sheet.day); if (sheet.night) write(sheet.glowFile, sheet.night); };
  const record = (key, label, info, cells, pivotZ) => { const P = pack(key, cells, pivotZ); for (const sh of P.sheets) put(sh, P.frames);
    const p = Object.assign({ key, label }, info, { cellSize: P.cellSize, frames: P.frames, sheets: P.sheets.map(s => ({ file: s.file, width: s.width, height: s.height, sha256: files[s.file].sha256, glow: s.glowFile, glowSha256: s.glowFile ? files[s.glowFile].sha256 : null })) });
    parts.push(p); console.log('BAKED ' + key + ' ' + P.sheets.length + ' page(s) cell ' + P.cellSize.join('x') + (P.sheets.some(s => s.night) ? ' +glow' : '')); return p; };
  for (const part of PARTS) { const d = define(ctx, part), cells = frames(ctx, d.modelKey), s = d.s, hx = s.L / 2, hy = s.W / 2;
    record(part.key, part.label, { pieces: part.pieces, module: { family: s.family, preset: part.mod.key, options: part.mod.o }, floating: d.floating, elevation: d.floating ? 0 : d.deck,
      freeboard: d.floating ? s.freeboard : 0, bedZ: d.bed, lengthM: r3(s.L), widthM: r3(s.W), ends: s.ends, walkPolygon: [[-hx, -hy], [hx, -hy], [hx, hy], [-hx, hy]].map(p => p.map(r3)),
      pivot: d.floating ? 'the module origin on the mean waterline (z 0); its deck is freeboard above it' : 'the module origin at world z 0, the mean waterline, under its deck; the deck itself is at elevation' }, cells, 0); }
  for (const fx of FIXTURES) { const d = defineFixture(ctx, fx), keep = fixtureKeep(ctx, d), cells = frames(ctx, d.modelKey, keep);
    record(fx.key, fx.label, { pieces: fx.pieces, fixture: fx.item ? fx.item.kind : fx.items.map(i => i.kind), source: 'nmc-marina-kit/marinaRig.js (MarinaGeo.BUILD)', standsOn: 'a deck or the apron (its pivot is its foot)',
      pivot: 'the fixture’s foot on the deck it stands on', ...(fx.lamp ? { lamp: Object.assign({ what: fx.lamp.what }, LK.kindOf({ kind: fx.lamp.kind, p: fx.key, c: null }), { when: 'night', painted: false, era: LK.eraOf('contemporary', [LK.kindOf({ kind: fx.lamp.kind, p: fx.key, c: null })], fx.key) }) } : {}) }, cells, FREEBOARD); }
  { const cells = []; const poses = [];
    for (let step = 0; step < STEPS; step++) { const g = defineGangway(ctx, step), c = frames(ctx, g.modelKey); poses.push({ step, drop: g.drop, tide: g.tide, landZ: r3(APRON - g.drop) }); for (const q of c) { q.frame = step * FACINGS + q.frame; cells.push(q); } }
    // one part per tide step, as Nine Mile Creek's gangway poses
    for (let step = 0; step < STEPS; step++) record('gangway_16_s' + step, 'the 16 m gangway, tide step ' + step + ' of 0 (high water) to 8 (low water)', { pieces: ['gangway'], gangway: Object.assign({ length: GANGWAY, width: GANG_W, hinge: APRON }, poses[step]), elevation: APRON,
      pivot: 'the hinge at the gangway’s top, on the apron edge (world z +3.4)' }, cells.filter(c => Math.floor(c.frame / FACINGS) === step).map(c => Object.assign({}, c, { frame: c.frame % FACINGS })), 0); }
  // the rows: each record row of the two scenes this bake draws
  const rows = rowsOf().map(r => { const ps = partFor(r); if (!ps.length) return null; return { id: r.id, scene: r.scene, piece: r.piece, parts: ps.map(p => p.key === 'gangway_16' ? 'gangway_16_s0..s8' : p.key), at: r.at, z: r.z, dir: r.dir }; }).filter(Boolean);
  const today = { schema: 'hidden-harbours/cmb-marina-water@1', defType: 'SetPieceDef', facings: FACINGS, pixelsPerMetre: PPU, importSizeCap: CAP,
    note: 'Cumberland marina’s water side, re-baked from the wharf rig pass 2 and the marina kit (the scripts Nine Mile Creek’s water side was baked from) at Cumberland’s sizes. Written by bakeWater.cjs; do not edit by hand.',
    sources: SCRIPTS.map(f => ({ file: f, sha256Lf: sha(lf(path.join(RIGS, f))) })).concat([{ file: 'cmb-marina-kit/bakeWater.cjs', sha256Lf: sha(lf(__filename)) }]),
    world: { tideRange: TIDE_RANGE, apronZ: APRON, bedZ: BED, freeboard: FREEBOARD, breakwaterCrest: CREST, gangway: { length: GANGWAY, width: GANG_W, steps: STEPS, order: '0 high water to 8 low water' } },
    bake: { sky: BAKE_SKY, outline: false, glow: 'window glass only (MarinaGeo.EMI win) as lit at night, the same cells; lamps and bulbs are lit by the game, not painted', frameToDir: 'dir = (8 - frame) % 8' },
    parts, rows, notBakedHere: rowsOf().filter(r => /MarinaGeo/.test(r.kit) && !partFor(r).length).map(r => ({ id: r.id, piece: r.piece, why: 'waits for Q9 (the bar float)' })), files };
  const tf = path.join(outDir, 'cmbMarinaWater.today.json'); fs.writeFileSync(tf, JSON.stringify(today, null, 1) + '\n');
  if (real) { fs.writeFileSync(tf + '.meta', META.textMeta(META.readOr(tf + '.meta'))); fs.writeFileSync(outDir + '.meta', META.folderMeta(META.readOr(outDir + '.meta')));
    const parent = path.dirname(outDir); fs.writeFileSync(parent + '.meta', META.folderMeta(META.readOr(parent + '.meta')));
    // the pins a test reads without a JSON reader: each sheet, its part, size, hashes and the sprites cut from it
    const pins = ['sheet\tpart\tw\th\tpngSha256\tglowSha256\tsprites'];
    for (const p of parts) for (const sh of p.sheets) { const g = files[sh.file.replace(/\.png$/, '_glow.png')];
      pins.push([sh.file, p.key, sh.width, sh.height, files[sh.file].sha256, g ? g.sha256 : '-', p.frames.filter(q => q.file === sh.file).map(q => q.sprite).join(',')].join('\t')); }
    fs.mkdirSync(path.join(__dirname, 'pins'), { recursive: true }); fs.writeFileSync(path.join(__dirname, 'pins', 'water.tsv'), pins.join('\n') + '\n');
    for (const f of fs.readdirSync(outDir)) if (f.endsWith('.png') && !files[f]) { fs.unlinkSync(path.join(outDir, f)); if (fs.existsSync(path.join(outDir, f + '.meta'))) fs.unlinkSync(path.join(outDir, f + '.meta')); console.log('REMOVED ' + f); } }
  console.log('DONE ' + parts.length + ' parts, ' + Object.keys(files).length + ' sheets, ' + rows.length + ' rows in ' + ((Date.now() - t0) / 1000).toFixed(1) + ' s' + (real ? '' : ' (a scratch out dir: no metas)'));
  return today; }

if (require.main === module) { const arg = process.argv[2]; bake(path.resolve(arg || path.join(ROOT, ART)), { real: !arg }); }
module.exports = { ART, PARTS, FIXTURES, SCRIPTS, load, define, frames, pack, bake, partFor, PPU, APRON, FREEBOARD };
