'use strict';
/* bake.cjs: Cumberland's bar float, its bar and its stage, drawn by the wharf rig pass 2 and the marina kit's venue parts.
     node docs/art/rigs/cmb-bar-float-kit/bake.cjs [outDir]
   Node 18+, built-ins only. No Unity, no browser. The module is cmbBarFloat.js (the marina kit's venue family set out at
   Cumberland's plan); everything else is the marina kit's water-side bake (cmb-marina-kit/bakeWater.cjs): the same scripts,
   the same bake sky, flat tones, no outline, 8 facings at 32 px a metre, scattered single pixels cleaned, cells packed into
   sheets under the 4096 import cap.

   One picture a facing is drawn, then cut by the rig's own part buffer into three parts, one for each of the plan's rows:
   the deck (dock.cmb_bar_float: the pontoon, the tables, the dance floor, the festoon strings, the rails), the bar
   (structure.cmb_float_bar: the pavilion, the counter, the back bar, the stools) and the stage (structure.cmb_float_stage:
   the stage, its treads, the truss, its lights and the band's kit). The three never share a pixel and together are the
   whole picture, so they sort apart (a figure can stand behind the bar or on the stage) and still meet exactly. All three
   share one pivot: the float's centre on the mean waterline, its deck `freeboard` above it.

   Night. Nothing on the float is window glass, so there is no _glow picture: the lamps (the bar's pendants, the stage's
   cans, the festoon strings) are the game's to light, each published with its place, kind and colour (the owner's rules
   of 2026-12-05 and rounds 5 to 7). The marina is new, so every lamp is LED and the float's era is contemporary.

   Writes (the default outDir is Assets/_Project/Art/Sprites/Cumberland/BarFloat; with another outDir no meta is written):
     CmbWater_barFloat_<part>_<page>.png . cmbBarFloat.today.json (parts, frames, rects, pivots, sha256, rows, lamps,
     stations) . pins/sheets.tsv                                                                                          */
const fs = require('fs'), path = require('path'), vm = require('vm'), crypto = require('crypto');
const MK = path.resolve(__dirname, '..', 'cmb-marina-kit');
const BW = require(path.join(MK, 'bakeWater.cjs')), META = require(path.join(MK, 'lib/meta.cjs')), DS = require(path.join(MK, 'lib/despeckle.cjs')), LK = require(path.join(MK, 'lib/lampKinds.cjs'));
const host = require('../nmc-shore-kit/lib/host.cjs'), KS = require('../nmc-shore-kit/lib/keyScene.cjs');
const KIT = __dirname, RIGS = path.resolve(KIT, '..'), ROOT = path.resolve(RIGS, '../../..');
const ART = 'Assets/_Project/Art/Sprites/Cumberland/BarFloat', RECORD = 'Assets/_Project/Data/KeyScenes/KeyScene_cmb_marina.asset', SCRIPT = 'cmb-bar-float-kit/cmbBarFloat.js';
const BAKE_SKY = { time: 14, cloud: 0.1, wind: 0.3 }, PPU = 32, FACINGS = 8, TIDE_RANGE = 4.4, BED = -6.0, ERA = 'contemporary', LAMP_KIND = 'LED';
const PARTS = [
  { key: 'barFloat_deck', layer: 'deck', row: 'dock.cmb_bar_float', label: 'the bar float’s deck: a 10 × 18 m concrete pontoon, six tables of four, the dance floor, festoon strings on six poles, rails, two guide piles at its shore end' },
  { key: 'barFloat_bar', layer: 'bar', row: 'structure.cmb_float_bar', label: 'the bar, 8 × 4 m across the float’s north end: a pavilion over a counter (0.95) and work shelf (0.80), a back bar, six stools, three pendants' },
  { key: 'barFloat_stage', layer: 'stage', row: 'structure.cmb_float_stage', label: 'the stage, 7 × 4.5 m across the float’s south end, 0.45 m up three treads, facing north: a lit truss with six cans, a banner on the rear beam, speakers, monitors, the mic, the keys and a conga' },
];
const r3 = (v) => Math.round(v * 1000) / 1000, sha = (b) => crypto.createHash('sha256').update(b).digest('hex');
const lf = (f) => Buffer.from(fs.readFileSync(f, 'utf8').replace(/\r\n/g, '\n'), 'utf8');

function load() { const ctx = BW.load(); vm.runInContext(fs.readFileSync(path.join(RIGS, SCRIPT), 'utf8'), ctx, { filename: SCRIPT }); return ctx; }
function define(ctx) { const K = ctx.WharfRig2Kit, G = ctx.WharfGeo2, o = JSON.parse(JSON.stringify(G.PRESETS.cmbBarFloat)); delete o.family;
  Object.assign(o, { tideRange: TIDE_RANGE, bed: BED }); const m = { id: 'barFloat', key: 'cmbBarFloat', grp: 1, rot: 0, at: [0, 0], o };
  K.define('cmb_bar_float', { label: 'Cumberland bar float', tideRange: TIDE_RANGE, bed: () => BED, layout: () => ({ mods: [m], gangs: [], lines: [] }) });
  return { modelKey: 'harbour:cmb_bar_float', o, s: G.resolve('cmbBarFloat', Object.assign({}, o)) }; }

/* which part each pixel belongs to, by the rig's part buffer; then no part keeps a pixel whose like-coloured neighbours all went
   to another part (it would be a dot in its own picture): it follows them. The whole picture is cleaned first, so each pixel has one. */
function layersOf(ctx, fr, day) { const N = fr.w * fr.h, W = fr.w, L = new Int8Array(N).fill(-1), P = fr.mdl.PARTS, BY = {};
  for (const [k, list] of Object.entries(ctx.CmbBarFloat.LAYERS)) for (const p of list) BY[p] = k === 'bar' ? 1 : 2;
  for (let i = 0; i < N; i++) if (day[i * 4 + 3]) L[i] = fr.gb.a[i] ? (BY[P[fr.gb.part[i]]] || 0) : 0;
  const same = (i, j) => day[i * 4] === day[j * 4] && day[i * 4 + 1] === day[j * 4 + 1] && day[i * 4 + 2] === day[j * 4 + 2] && day[j * 4 + 3];
  for (let pass = 0; pass < 8; pass++) { let moved = 0;
    for (let i = 0; i < N; i++) { if (L[i] < 0) continue; const x = i % W, y = (i / W) | 0; let own = false, other = -1;
      for (let dy = -1; dy <= 1 && !own; dy++) for (let dx = -1; dx <= 1; dx++) { if (!dx && !dy) continue; const X = x + dx, Y = y + dy; if (X < 0 || Y < 0 || X >= W || Y >= fr.h) continue;
        const j = Y * W + X; if (L[j] < 0 || !same(i, j)) continue; if (L[j] === L[i]) { own = true; break; } if (other < 0) other = L[j]; }
      if (!own && other >= 0) { L[i] = other; moved++; } }
    if (!moved) break; }
  return L; }

/* the kit's despeckle (the owner's rule: no scattered single pixel), then main's flat-light rule for the dots it can leave: a pixel
   unlike its four side neighbours with no like corner, or inside a checker field (three or four like corners), takes the commonest
   side neighbour (the wharf rig's FLAT_TONES rule, run again after the despeckle); the two in turn until neither moves a pixel */
function checker(px, W, H) { const N = W * H, c = new Int32Array(N); let moved = 0;
  for (let i = 0; i < N; i++) c[i] = px[i * 4 + 3] ? ((px[i * 4] << 16) | (px[i * 4 + 1] << 8) | px[i * 4 + 2]) + 1 : 0;
  for (let y = 1; y < H - 1; y++) for (let x = 1; x < W - 1; x++) { const i = y * W + x, v = c[i]; if (!v) continue; const n4 = [c[i - W], c[i + W], c[i - 1], c[i + 1]];
    if (n4.some(q => !q) || n4.some(q => q === v)) continue; const corners = [c[i - W - 1], c[i - W + 1], c[i + W - 1], c[i + W + 1]].filter(q => q === v).length;
    if (corners !== 0 && corners < 3) continue; let best = n4[0], bn = 0; for (const q of n4) { const n = n4.filter(t => t === q).length; if (n > bn) { bn = n; best = q; } }
    c[i] = best; const b = best - 1; px[i * 4] = b >> 16 & 255; px[i * 4 + 1] = b >> 8 & 255; px[i * 4 + 2] = b & 255; moved++; }
  return moved; }
function clean(px, W, H) { for (let k = 0; k < 6; k++) { const a = DS.despeckle(px, W, H), b = checker(px, W, H); if (!a && !b) return; } }

function frames(ctx, modelKey) { const W = ctx.WharfRig2, sky = ctx.WeatherSky.at(BAKE_SKY), cells = [[], [], []], views = [];
  for (let frame = 0; frame < FACINGS; frame++) { const dir = (FACINGS - frame) % FACINGS, fr = W.frame(modelKey, { dir, ppu: PPU, tide: 0, shelter: 0, wind: { w: 0, gust: 0, dir: 1 } });
    const day = Buffer.from(W.view(fr, 'lit', sky, { outline: false })), N = fr.w * fr.h;
    clean(day, fr.w, fr.h);   // no scattered single pixels and no checker dots, on the whole picture before it is cut
    const L = layersOf(ctx, fr, day), ce = fr.C && fr.C.ce != null ? fr.C.ce : ctx.WharfRig2.CE;
    for (let k = 0; k < 3; k++) { const px = Buffer.alloc(N * 4); let x0 = fr.w, y0 = fr.h, x1 = -1, y1 = -1;
      for (let i = 0; i < N; i++) if (L[i] === k) { day.copy(px, i * 4, i * 4, i * 4 + 4); const x = i % fr.w, y = (i / fr.w) | 0; if (x < x0) x0 = x; if (y < y0) y0 = y; if (x > x1) x1 = x; if (y > y1) y1 = y; }
      if (x1 < 0) throw new Error(PARTS[k].key + ' draws nothing at dir ' + dir);
      cells[k].push({ frame, dir, w: fr.w, h: fr.h, px: fr.px, py: fr.py, ce, x0, y0, x1, y1, day: px, night: null, glowPx: 0 }); }
    const M = fr.mdl.modules[0], proj = (p) => { const q = W.proj(p, fr.C); return [r3(fr.px + q[0]), r3(fr.py + q[1])]; };
    views.push({ frame, dir, s: M.s, P: M.P, proj });
    W.clearCache(); }
  return { cells, views }; }

function rowsOf() { const rec = KS.read(path.join(ROOT, RECORD)); return PARTS.map(p => { const r = rec.rows.find(q => q.id === p.row); if (!r) throw new Error(p.row + ' is not a row of ' + RECORD);
  return { id: r.id, piece: r.piece, kit: r.kit, at: r.at, z: r.z, dir: r.dir, part: p.key }; }); }

function bake(outDir, opts) { opts = opts || {}; const real = !!opts.real, t0 = Date.now(), ctx = load(), d = define(ctx), files = {}, parts = [];
  fs.mkdirSync(outDir, { recursive: true });
  const { cells, views } = frames(ctx, d.modelKey), v0 = views[0], s = v0.s, BF = s._barFloat, hx = s.L / 2, hy = s.W / 2;
  for (let k = 0; k < 3; k++) { const part = PARTS[k], P = BW.pack(part.key, cells[k], 0);
    for (const sh of P.sheets) { const bytes = host.png(sh.width, sh.height, new Uint8Array(sh.day.buffer, sh.day.byteOffset, sh.day.byteLength)), file = sh.file.replace(/^CmbWater_/, 'CmbWater_');
      fs.writeFileSync(path.join(outDir, file), bytes); files[file] = { sha256: sha(bytes), bytes: bytes.length };
      if (real) { const sprites = P.frames.filter(f => f.file === file).map(f => ({ name: f.sprite, x: f.rect[0], y: f.rect[1], w: f.rect[2], h: f.rect[3], pivotX: r3(f.pivot[0] / f.rect[2]), pivotY: r3(1 - f.pivot[1] / f.rect[3]) }));
        const mf = path.join(outDir, file) + '.meta'; fs.writeFileSync(mf, META.sheetMeta(META.readOr(mf), sprites)); } }
    parts.push({ key: part.key, layer: part.layer, row: part.row, label: part.label, cellSize: P.cellSize, frames: P.frames,
      sheets: P.sheets.map(sh => ({ file: sh.file, width: sh.width, height: sh.height, sha256: files[sh.file].sha256 })) });
    console.log('BAKED ' + part.key + ' ' + P.sheets.length + ' page(s) cell ' + P.cellSize.join('x')); }
  // the lamps, each with its kind (LED: the marina is new), its place in the float's frame and its pixel in each facing
  const layerOfLamp = (l) => l.part === 'bar' ? 'bar' : l.part === 'stage' ? 'stage' : 'deck';
  const lamps = (s._lamps || []).map((l, i) => Object.assign({ id: 'lamp' + i, fitting: l.kind, part: 'barFloat_' + layerOfLamp(l), at: [l.x, l.y, l.z] },
    LK.kindOf({ kind: LAMP_KIND, c: l.c }), l.cyc ? { cycle: l.cyc, phase: l.ph } : {}, { intensity: l.i, reachM: l.r, when: 'night', painted: false, castsShadows: true,
      px: views.map(v => v.proj([l.x, l.y, l.z])) }));
  const era = LK.eraOf(ERA, lamps, 'the bar float');
  const STATION_PART = { barStool: 'bar', barWork: 'bar', barFront: 'bar', micStand: 'stage', keysStand: 'stage', conga: 'stage', dineTable: 'deck', danceSpot: 'deck' };
  const FIX = ctx.MarinaGeo.FIX, VF = ctx.WharfVerbs2.FIX || {};
  const stations = (s._mfix || []).map(r => { const K2 = FIX[r.kind] || VF[r.kind] || {}; return { id: r.id, kind: r.kind, part: 'barFloat_' + (STATION_PART[r.kind] || 'deck'), verbs: K2.verbs || [], at: [r.x, r.y, r.z], rot: r.rot,
    role: r.meta && r.meta.role || null, ...(r.meta && r.meta.seats ? { seats: r.meta.seats, seatZ: r.meta.seatZ } : {}), px: views.map(v => v.proj([r.x, r.y, r.z])) }; });
  const rows = rowsOf(), fl = rows[0];
  const today = { schema: 'hidden-harbours/cmb-bar-float@1', defType: 'SetPieceDef', facings: FACINGS, pixelsPerMetre: PPU, importSizeCap: 4096,
    note: 'Cumberland’s bar float with its bar and stage (round 11): the marina kit’s venue family at Cumberland’s plan, drawn by the wharf rig pass 2, cut into three parts by the rig’s part buffer. Written by bake.cjs; do not edit by hand.',
    sources: BW.SCRIPTS.concat([SCRIPT]).map(f => ({ file: f, sha256Lf: sha(lf(path.join(RIGS, f))) })).concat([{ file: 'cmb-bar-float-kit/bake.cjs', sha256Lf: sha(lf(__filename)) }]),
    bake: { sky: BAKE_SKY, outline: false, flatTones: 'the wharf rig’s own (main’s flat light)', glow: 'none: nothing on the float is window glass; its lamps are lit by the game', frameToDir: 'dir = (8 - frame) % 8' },
    module: { family: 'cmbBarFloat', preset: 'cmbBarFloat', hull: s.hull, lengthM: r3(s.L), widthM: r3(s.W), freeboard: s.freeboard, tideRange: TIDE_RANGE, bedZ: BED, floating: true,
      frame: 'metres from the float’s centre on the mean waterline: +x across the float (its east pier side), +y along it (its outer end), +z up. At the row’s facing (4) +x points west and +y south.',
      walkPolygon: [[-hx, -hy], [hx, -hy], [hx, hy], [-hx, hy]].map(p => p.map(r3)), layout: BF },
    pivot: 'every part: the float’s centre on the mean waterline (z 0); its deck is freeboard above it, riding the tide; place all three parts at the float row’s point',
    era, parts, rows: rows.map(r => Object.assign({}, r, { drawnAt: fl.at, offsetM: [r3(r.at[0] - fl.at[0]), r3(r.at[1] - fl.at[1])] })),
    lamps, stations, cleats: (v0.P && v0.P.cleats || []).map(c => ({ at: [c.x, c.y, c.z], side: c.side })), files };
  const tf = path.join(outDir, 'cmbBarFloat.today.json'); fs.writeFileSync(tf, JSON.stringify(today, null, 1) + '\n');
  if (real) { fs.writeFileSync(tf + '.meta', META.textMeta(META.readOr(tf + '.meta'))); fs.writeFileSync(outDir + '.meta', META.folderMeta(META.readOr(outDir + '.meta')));
    const pins = ['sheet\tpart\trow\tw\th\tpngSha256\tsprites'];
    for (const p of parts) for (const sh of p.sheets) pins.push([sh.file, p.key, p.row, sh.width, sh.height, sh.sha256, p.frames.filter(q => q.file === sh.file).map(q => q.sprite).join(',')].join('\t'));
    fs.mkdirSync(path.join(KIT, 'pins'), { recursive: true }); fs.writeFileSync(path.join(KIT, 'pins', 'sheets.tsv'), pins.join('\n') + '\n');
    for (const f of fs.readdirSync(outDir)) if (f.endsWith('.png') && !files[f]) { fs.unlinkSync(path.join(outDir, f)); if (fs.existsSync(path.join(outDir, f + '.meta'))) fs.unlinkSync(path.join(outDir, f + '.meta')); console.log('REMOVED ' + f); } }
  console.log('DONE ' + parts.length + ' parts, ' + Object.keys(files).length + ' sheets, ' + lamps.length + ' lamps, ' + stations.length + ' stations in ' + ((Date.now() - t0) / 1000).toFixed(1) + ' s' + (real ? '' : ' (a scratch out dir: no metas)'));
  return today; }

if (require.main === module) { const arg = process.argv[2]; bake(path.resolve(arg || path.join(ROOT, ART)), { real: !arg }); }
module.exports = { ART, PARTS, SCRIPT, load, define, checker, clean, layersOf, frames, bake, rowsOf, PPU, ERA };
