// The St Peters tavern: its exterior sheet (with the night-window channels) and its new interior pieces, baked
// from the project's own rigs in node's V8, the engine the in-editor bakers use (ADR 0021). No Unity.
//
//   node docs/art/st-peters-tavern/bake_tavern.mjs            # write every sheet into docs/art/st-peters-tavern/out
//   node docs/art/st-peters-tavern/bake_tavern.mjs --prove    # first re-bake committed sheets and byte-compare them
//
// WHAT IS BAKED
//   Village_stPetersTavern.png (+ _mask, _normal, _emit, .json)
//       The house rig (village-return houses-kit houseIsoRig.js), eight facings, cropped, packed and pivoted the way
//       BuildingRigBaker does it, with the L2 light channels BuildingLightChannels packs: _emit is the lit-window
//       overlay the village's night uses. The house rig draws through CoastalPass.light, which never dithers.
//   InteriorProp_<piece>.png
//       The interior prop rig (interiorPropRig.js), eight facings in one row, as InteriorRigBaker does it: bar counter,
//       back shelf, stool, round table. Every piece already exists in the rig's catalogue; none has been baked before.
//   TavernFront_Bench.png (+ .json)
//       The outside bench is NOT a new model: it is the wharf's bench (Sprites/Wharf/Decor/bench.png, wharfDecorRig.js
//       'bench'), re-baked from its committed recipe at the recipe's own crop, cell and pivot, flat (see below).
//
// FLAT TONES (12-05 ruling). The house rig and the prop rig now draw flat by default (FLAT_TEX / FLAT_LIGHT and
// FLAT_TONES; {flat:false} is the pre-ruling picture), so the shell and the props are baked by the rigs verbatim. The
// rug keeps its committed bake (keepCommitted): the flat rig draws its weave as a one-pixel checker. The wharf decor
// rig has no flat switch yet, so the bench still takes the one departure from the bakers: its 4x4 ordered (Bayer)
// dither threshold held at one half (a single, asserted text substitution of the BAYER table), so each texel takes
// the nearer ramp step.
// --prove re-bakes, with the rigs exactly as committed, the general store (albedo and all three light channels), the
// committed table prop and the committed wharf bench, and refuses to write anything unless every byte matches. It needs the LFS objects of
// those sheets in the working tree (git lfs pull --include=<them>).
import fs from 'node:fs';
import path from 'node:path';
import zlib from 'node:zlib';
import { fileURLToPath, pathToFileURL } from 'node:url';

const REPO = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../../..');
const OUT = path.join(REPO, 'docs/art/st-peters-tavern/out');
const { decodePng, encodePng } = await import(pathToFileURL(path.join(REPO, 'tools/rig-recipes/lib/png.mjs')).href);

const VR = 'docs/art/rigs/village-return/houses-kit/Art';
const PROP_RIG = 'docs/art/rigs/interiorPropRig.js';
const FACINGS = 8;
const PADDING = 1;              // BuildingRigBaker.Padding
const BUILDING_CAP = 2048;      // VillageBuildingKit.ImportSizeCap
const PROP_CAP = 2048;          // InteriorKit's import cap for a prop sheet

// ---- the tavern -------------------------------------------------------------------------------------------------
// A weathered cedar-shingle public house, two storeys: the barroom and its backroom below, the keeper's flat above
// (owner 2026-12-03, round 5: "the tavern should be larger with a backroom ... an apartment above it"). size 1.2
// gives a 12.04 m front and 8.88 m depth (the round-4 house was size 0.6, 9.52 x 7.44 m) and a 6.0 m wall, tall
// enough that upperWindows:true puts a row of upper windows over the ground row; the name board and its gooseneck
// lamps hang in the band of shingle between the door hood and the upper sills. A brown cedar roof mended in three
// places, a red door, a chimney and a galvanised stovepipe for the stove inside.
export const TAVERN = {
  key: 'stPetersTavern',
  label: 'St Peters tavern',
  optionsJs: "{era:'plain',shape:'gable',siding:'shingle',body:'greyShingle',roof:'asphaltBrown',size:1.2," +
    "windows:'twoOverTwo',winDensity:0.75,attic:'gable',porch:'none',upperWindows:true,dormers:0,chimneys:1," +
    "shutters:'none',doorPaint:'red',stovepipe:true,roofPatches:3,weather:0.6,entrySteps:'planked'}",
};

// The new interior pieces, all from the prop rig's own catalogue. Wood and wear chosen to sit with the committed
// table and chair (oak, weather 0.3) while reading as a public room's harder-used furniture.
export const PIECES = [
  { key: 'barCounter', prop: 'counter',    optionsJs: "{paint:null,wood:'walnut',worktop:'butcher',len:0.6,weather:0.45}",
    note: 'the bar: the counter run in bare walnut with a butcher-block top (paint:null leaves the wood showing)' },
  { key: 'backShelf',  prop: 'shelf',      optionsJs: "{wood:'walnut',len:0.7,weather:0.45}",
    note: 'the open shelf run that stands behind the bar' },
  { key: 'stool',      prop: 'stool',      optionsJs: "{wood:'oak',weather:0.4}", note: 'a bar stool' },
  { key: 'roundTable', prop: 'roundTable', optionsJs: "{wood:'oak',weather:0.4}", note: 'a round pedestal table for the room' },
  // Round 5: the backroom's stores and the flat's sitting corner. Hard-used pine and oak in the backroom.
  { key: 'keg',        prop: 'barrel',     optionsJs: "{wood:'oak',weather:0.55}", note: 'a hooped keg, stacked in the backroom' },
  { key: 'crate',      prop: 'crate',      optionsJs: "{wood:'pine',weather:0.6}", note: 'a slatted crate of stores' },
  { key: 'workbench',  prop: 'table',      optionsJs: "{wood:'pine',len:0.25,weather:0.7}", note: 'the maintenance bench: a plain pine table run against the backroom wall' },
  { key: 'toolShelf',  prop: 'shelf',      optionsJs: "{wood:'pine',len:0.3,weather:0.65}", note: 'an open shelf of tools and spares over the bench' },
  { key: 'armchair',   prop: 'armchair',   optionsJs: "{paint:'red',fabric:'blue',fabric2:'cream',wood:'walnut',weather:0.3}", note: "the keeper's armchair in the flat" },
  { key: 'rug',        prop: 'rug',        optionsJs: "{fabric:'red',fabric2:'gold',len:0.2,weather:0.3}", note: 'a bordered rug for the sitting corner',
    // The rig's flat look draws the rug's weave as a one-pixel checker (a dot field), so the rug keeps its committed
    // pre-ruling flat bake (plain field) until the rig's weave learns two-pixel marks.
    keepCommitted: true },
];

// ---- loading the rigs -------------------------------------------------------------------------------------------
const read = (rel) => fs.readFileSync(path.join(REPO, rel), 'utf8');

// The prop rig no longer draws a keyline round a piece: it steps the silhouette ring to the fill beside it, one step
// darker, through the shared edge-step helper (RigCatalog's "edgeStep" prerequisite of the prop rig). It reads the
// helper when it paints, so the helper is installed once, here, before any rig runs.
const EDGE_STEP = 'docs/art/rigs/_shared/edgeStep.js';
(0, eval)(read(EDGE_STEP));
if (!globalThis.HHEdgeStep) throw new Error(`${EDGE_STEP} ran but did not install globalThis.HHEdgeStep`);
const BAYER_SRC = 'const BAYER = [[0,8,2,10],[12,4,14,6],[3,11,1,9],[15,7,13,5]].map(r=>r.map(v=>(v+0.5)/16));';
const BAYER_FLAT = 'const BAYER = [[0.5,0.5,0.5,0.5],[0.5,0.5,0.5,0.5],[0.5,0.5,0.5,0.5],[0.5,0.5,0.5,0.5]];';

/** The props' source with the dither threshold held at one half. Refuses unless the table occurs exactly once. */
function flatPropSource() {
  return flatSource(PROP_RIG);
}

const BENCH_RECIPE = 'Assets/_Project/Art/Sprites/Wharf/Decor/bench.recipe.json';

/** A rig source with its dither threshold held at one half. Refuses unless the table occurs exactly once. */
function flatSource(rel) {
  const src = read(rel);
  const n = src.split(BAYER_SRC).length - 1;
  if (n !== 1) throw new Error(`${rel}: expected the BAYER table exactly once, found ${n}; re-derive the flat substitution`);
  return src.replace(BAYER_SRC, BAYER_FLAT);
}

/** The wharf bench re-assembled from its committed recipe (rig, facings, crop, cell, pivot all from the recipe), by
 *  the rig verbatim or flat. Mirrors tools/rig-recipes/lib/recipe.mjs render(), which the proof uses as the check. */
async function bakeBench(flat) {
  const recipe = JSON.parse(read(BENCH_RECIPE));
  const { expand } = await import(pathToFileURL(path.join(REPO, 'tools/rig-recipes/lib/recipe.mjs')).href);
  const saved = globalThis[recipe.rig.global];
  delete globalThis[recipe.rig.global];
  (0, eval)(flat ? flatSource(recipe.rig.source) : read(recipe.rig.source));
  const g = globalThis[recipe.rig.global];
  if (saved) globalThis[recipe.rig.global] = saved; else delete globalThis[recipe.rig.global];
  const p = recipe.pack;
  const data = Buffer.alloc(p.sheetW * p.sheetH * 4);
  let outside = 0;
  for (const cell of expand(recipe)) {
    const src = g[recipe.call.fn].apply(g, cell.args);
    for (let y = 0; y < p.nativeH; y++) for (let x = 0; x < p.nativeW; x++) {
      const s = (y * p.nativeW + x) * 4;
      if (!src[s + 3]) continue;
      const cx = x - p.cropX, cy = y - p.cropY;
      if (cx < 0 || cy < 0 || cx >= p.cellW || cy >= p.cellH) { outside++; continue; }
      const d = ((cell.row * p.cellH + cy) * p.sheetW + cell.col * p.cellW + cx) * 4;
      data[d] = src[s]; data[d + 1] = src[s + 1]; data[d + 2] = src[s + 2]; data[d + 3] = src[s + 3];
    }
  }
  if (outside) throw new Error(`bench: ${outside} opaque texels fall outside the recipe's crop`);
  return { recipe, sheet: { w: p.sheetW, h: p.sheetH, data } };
}

/** Installs the house rig and its prerequisites in RigCatalog's order: buildingLifecycle, interiorProp (CoastalPass
 *  needs it), coastalPass, house. The house is evaluated verbatim. */
export function installHouse() {
  if (globalThis.HouseIso) return globalThis.HouseIso;
  for (const f of ['docs/art/rigs/building-lifecycle-kit/buildingLifecycleRig.js', PROP_RIG, `${VR}/coastalPass.js`, `${VR}/houseIsoRig.js`])
    (0, eval)(read(f));
  if (!globalThis.HouseIso) throw new Error('houseIsoRig.js ran but did not install globalThis.HouseIso');
  return globalThis.HouseIso;
}

/** A PropIso of its own, verbatim or flat, without disturbing the global one the house's CoastalPass uses. */
function loadPropIso(flat) {
  const saved = globalThis.PropIso;
  delete globalThis.PropIso;
  (0, eval)(flat ? flatPropSource() : read(PROP_RIG));
  const P = globalThis.PropIso;
  if (saved) globalThis.PropIso = saved; else delete globalThis.PropIso;
  if (!P) throw new Error(`${PROP_RIG} ran but did not install globalThis.PropIso`);
  return P;
}

// ---- shared bake machinery (BuildingRigBaker / InteriorRigBaker, transcribed) --------------------------------------
// RigBaker.DirForCell for a counter-clockwise rig: cell k emits dir (N-k)%N, so cell i genuinely depicts +45*i.
export const dirForCell = (k) => (FACINGS - k) % FACINGS;
const bytesOf = (a) => Buffer.from(a.buffer, a.byteOffset, a.length);

function unionCrop(cells, W, H) {
  let x0 = W, y0 = H, x1 = -1, y1 = -1;
  for (const c of cells) for (let y = 0; y < H; y++) for (let x = 0; x < W; x++)
    if (c[(y * W + x) * 4 + 3]) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
  if (x1 < x0) throw new Error('every facing rendered fully transparent');
  x0 = Math.max(0, x0 - PADDING); y0 = Math.max(0, y0 - PADDING);
  x1 = Math.min(W - 1, x1 + PADDING); y1 = Math.min(H - 1, y1 + PADDING);
  return { x0, y0, cw: x1 - x0 + 1, ch: y1 - y0 + 1 };
}

function chooseGrid(cw, ch, cells, maxDim) {
  const cap = Math.min(maxDim, 4096), maxCols = Math.max(1, Math.floor(cap / Math.max(1, cw)));
  for (let c = Math.min(cells, maxCols); c >= 1; c--) {
    const r = Math.ceil(cells / c);
    if (r * ch <= cap && c * cw <= cap) return { cols: c, rows: r };
  }
  throw new Error(`a ${cw}x${ch} cell cannot hold ${cells} facings under ${cap}`);
}

/** Packs per-facing buffers of `bpp` bytes a texel into one sheet at the crop. */
function pack(cells, W, crop, grid, bpp) {
  const pw = grid.cols * crop.cw, ph = grid.rows * crop.ch, out = Buffer.alloc(pw * ph * bpp);
  cells.forEach((c, k) => {
    const ox = (k % grid.cols) * crop.cw, oy = Math.floor(k / grid.cols) * crop.ch;
    for (let y = 0; y < crop.ch; y++)
      c.copy(out, ((oy + y) * pw + ox) * bpp, ((crop.y0 + y) * W + crop.x0) * bpp, ((crop.y0 + y) * W + crop.x0 + crop.cw) * bpp);
  });
  return { data: out, w: pw, h: ph };
}

// ---- the L2 light channels (BuildingLightFrame + BuildingLightChannels + SpriteLightMath, transcribed) ----------------
// The JS helper is read out of BuildingLightFrame.cs itself rather than copied, so it cannot drift from the baker's.
function installLightFrame() {
  if (globalThis.__hhBuildingLightFrame) return;
  const cs = read('Assets/_Project/Code/Tools/Editor/RigBaking/BuildingLightFrame.cs');
  const m = /const string HelperJs = @"([\s\S]*?)";\s*\n/.exec(cs);
  if (!m) throw new Error('BuildingLightFrame.cs: no HelperJs verbatim string');
  (0, eval)(m[1].replace(/""/g, '"'));
  if (!globalThis.__hhBuildingLightFrame) throw new Error('the light frame helper did not install');
}

const KEY_EXP = 1.35, RIM_EXP = 1.15, FRES_EXP = 1.7, THICK_FROM = 4.0, THICK_TO = 5.2, EDGE_FROM = 3.6, EDGE_TO = 0.8;
const THICK_R = 6, CH_O = 3, CH_D = 4, CAMERA_ELEVATION_DEG = 40;
const norm3 = (x, y, z) => { let l = Math.hypot(x, y, z); if (l === 0) l = 1; return [x / l, y / l, z / l]; };
const KEY_DIR = norm3(-0.55, 0.66, 0.52);
const [RIM_X, RIM_Y] = (() => { const r = norm3(0.48, -0.28, -0.83); let l = Math.hypot(r[0], r[1]); if (l === 0) l = 1; return [r[0] / l, -r[1] / l]; })();
const srgbToLinear = (v) => { const c = v / 255; return c <= 0.04045 ? c / 12.92 : Math.pow((c + 0.055) / 1.055, 2.4); };
const lum = (r, g, b) => 0.2126 * srgbToLinear(r) + 0.7152 * srgbToLinear(g) + 0.0722 * srgbToLinear(b);
const WARM_TOP_LUM = lum(0xff, 0xf0, 0xc2);
const clamp01 = (v) => (v < 0 ? 0 : v > 1 ? 1 : v);
const smooth = (e0, e1, x) => { const t = clamp01((x - e0) / (e1 - e0)); return t * t * (3 - 2 * t); };
const jsRound = (x) => { const f = Math.floor(x); return x - f >= 0.5 ? f + 1 : f; };
const maskByte = (v) => Math.min(255, Math.max(0, jsRound(v * 255)));
/** .NET Math.Round(v, MidpointRounding.ToEven): what Uint8ClampedArray does too. */
const roundEven = (v) => { const f = Math.floor(v), d = v - f; if (d > 0.5) return f + 1; if (d < 0.5) return f; return f % 2 === 0 ? f : f + 1; };
const clampedByte = (v) => (Number.isNaN(v) || v <= 0 ? 0 : v >= 255 ? 255 : roundEven(v));
const normalByte = (n) => clampedByte((n * 0.5 + 0.5) * 255);
function encodeEmit(level, source) {
  const lf = Math.fround(Math.fround(clamp01(Math.fround(level))) * 31);
  const l = Math.min(31, Math.max(0, roundEven(lf)));     // Mathf.RoundToInt: banker's rounding
  if (l === 0) return 0;
  return Math.min(7, Math.max(0, source)) * 32 + l;
}

function distanceField(a, w, h) {
  const BIG = 1e6, d = new Float64Array(w * h);
  for (let i = 0; i < d.length; i++) d[i] = a[i] ? BIG : 0;
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) {
    const i = y * w + x; if (d[i] === 0) continue; let v = d[i];
    if (y > 0) { v = Math.min(v, d[i - w] + CH_O); if (x > 0) v = Math.min(v, d[i - w - 1] + CH_D); if (x < w - 1) v = Math.min(v, d[i - w + 1] + CH_D); }
    if (x > 0) v = Math.min(v, d[i - 1] + CH_O); d[i] = v;
  }
  for (let y = h - 1; y >= 0; y--) for (let x = w - 1; x >= 0; x--) {
    const i = y * w + x; if (d[i] === 0) continue; let v = d[i];
    if (y < h - 1) { v = Math.min(v, d[i + w] + CH_O); if (x > 0) v = Math.min(v, d[i + w - 1] + CH_D); if (x < w - 1) v = Math.min(v, d[i + w + 1] + CH_D); }
    if (x < w - 1) v = Math.min(v, d[i + 1] + CH_O); d[i] = v;
  }
  const f = new Float32Array(w * h);
  for (let i = 0; i < d.length; i++) f[i] = d[i] / CH_O;
  return f;
}

function thickness(field, w, h) {
  const tmp = new Float32Array(w * h), th = new Float32Array(w * h);
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) {
    let m = 0; for (let k = -THICK_R; k <= THICK_R; k++) { const j = x + k; if (j < 0 || j >= w) continue; const v = field[y * w + j]; if (v > m) m = v; }
    tmp[y * w + x] = m;
  }
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) {
    let m = 0; for (let k = -THICK_R; k <= THICK_R; k++) { const j = y + k; if (j < 0 || j >= h) continue; const v = tmp[j * w + x]; if (v > m) m = v; }
    th[y * w + x] = m;
  }
  return th;
}

/** One facing's mask (RGBA), normal (RGBA) and emitter byte (R8), on the albedo's own pixels. */
export function lightChannels(H, dir, optsJs, albedo) {
  installLightFrame();
  const LF = globalThis.__hhBuildingLightFrame;
  const info = JSON.parse(LF.take(H, dir, (0, eval)('(' + optsJs + ')')));
  const w = info.W, h = info.H, n = w * h;
  if (w !== H.W || h !== H.H) throw new Error('the light frame is not on the albedo grid');
  const e = CAMERA_ELEVATION_DEG * Math.PI / 180;
  if (Math.abs(info.se - Math.sin(e)) > 1e-9 || Math.abs(info.ce - Math.cos(e)) > 1e-9) throw new Error('light frame taken at the wrong elevation');
  if (Math.abs(info.need - 1) > 1e-9) throw new Error(`lamp need ${info.need} at NIGHT_SKY, expected 1`);
  if (info.miss > 0) throw new Error(`the rig's night glow is not the emitter law: ${info.miss} of ${info.lit} texels differ`);
  const f32 = (b) => new Float32Array(b.buffer.slice(b.byteOffset, b.byteOffset + b.byteLength));
  const a = LF.a(), nx = f32(LF.nx()), ny = f32(LF.ny()), nz = f32(LF.nz()), dep = f32(LF.d()), glow = LF.glow(), src = LF.src();
  LF.clear();
  for (let i = 0; i < n; i++) if ((albedo[i * 4 + 3] !== 0) !== (a[i] !== 0)) throw new Error('the light frame covers different pixels from the albedo');
  const field = distanceField(a, w, h), th = thickness(field, w, h);
  let zmin = Infinity, zmax = -Infinity;
  for (let i = 0; i < n; i++) { if (!a[i]) continue; const z = -dep[i] * info.S; if (z < zmin) zmin = z; if (z > zmax) zmax = z; }
  const zr = Math.max(1, zmax - zmin);
  const mask = Buffer.alloc(n * 4), normal = Buffer.alloc(n * 4), emit = Buffer.alloc(n);
  let glowTexels = 0;
  for (let i = 0; i < n; i++) {
    if (!a[i]) continue;
    const o = i * 4, xr = nx[i] * info.ct - ny[i] * info.st, yr = nx[i] * info.st + ny[i] * info.ct;
    const vx = xr, vy = yr * info.se + nz[i] * info.ce, vz = -yr * info.ce + nz[i] * info.se;
    const key = Math.pow(Math.max(0, vx * KEY_DIR[0] + vy * KEY_DIR[1] + vz * KEY_DIR[2]), KEY_EXP);
    let nl = Math.hypot(vx, vy); if (nl === 0) nl = 1;
    const back = Math.max(0, (vx * RIM_X + vy * RIM_Y) / nl), fres = Math.pow(1 - clamp01(vz), FRES_EXP);
    const rim = Math.pow(back, RIM_EXP) * fres * smooth(THICK_FROM, THICK_TO, th[i]) * smooth(EDGE_FROM, EDGE_TO, field[i]);
    mask[o] = maskByte(key); mask[o + 1] = maskByte(rim);
    mask[o + 2] = maskByte((-dep[i] * info.S - zmin) / zr); mask[o + 3] = albedo[o + 3];
    normal[o] = normalByte(vx); normal[o + 1] = normalByte(vy); normal[o + 2] = normalByte(vz); normal[o + 3] = 255;
    if (glow[o + 3] === 0) continue;
    const level = Math.min(1, Math.max(0, lum(glow[o], glow[o + 1], glow[o + 2]) / WARM_TOP_LUM));
    emit[i] = encodeEmit(level, src[i]);
    if (emit[i]) glowTexels++;
  }
  return { mask, normal, emit, glowTexels };
}

// ---- the building bake --------------------------------------------------------------------------------------------
const num = (v) => { const r = Math.round(v * 1e4) / 1e4; return Object.is(r, -0) ? '0' : String(r); };

export function bakeBuilding(spec, { channels = true } = {}) {
  const H = installHouse(), opts = (0, eval)('(' + spec.optionsJs + ')');
  const cells = [], light = [];
  let glowTexels = 0;
  for (let k = 0; k < FACINGS; k++) {
    const d = dirForCell(k), px = bytesOf(H.render(d, opts));
    if (px.length !== H.W * H.H * 4) throw new Error(`facing ${k} came back ${px.length} bytes`);
    cells.push(px);
    if (channels) { const c = lightChannels(H, d, spec.optionsJs, px); light.push(c); glowTexels += c.glowTexels; }
  }
  const crop = unionCrop(cells, H.W, H.H), grid = chooseGrid(crop.cw, crop.ch, FACINGS, BUILDING_CAP);
  const sheet = pack(cells, H.W, crop, grid, 4);
  const res = { spec, H, opts, crop, grid, sheet, pivotX: H.pivot.x - crop.x0, pivotY: H.pivot.y - crop.y0, glowTexels };
  if (channels) {
    res.mask = pack(light.map((c) => c.mask), H.W, crop, grid, 4);
    res.normal = pack(light.map((c) => c.normal), H.W, crop, grid, 4);
    res.emit = pack(light.map((c) => c.emit), H.W, crop, grid, 1);
  }
  return res;
}

/** The per-building sidecar, in BuildingRigBaker.WriteSidecar's shape. */
function buildingSidecar(r, sheetName) {
  const { H, opts, crop } = r, a2 = H.anchors(2, opts);
  const stackKey = Array.isArray(H.anchors(0, opts).stacks) ? 'stacks' : 'chimneys';
  const L = [];
  L.push('{', `  "sheet": "${sheetName}",`, '  "rig": "house",', `  "build": "${r.spec.key}",`, `  "facings": ${FACINGS},`,
    `  "cols": ${r.grid.cols},`, `  "rows": ${r.grid.rows},`, `  "cellW": ${crop.cw},`, `  "cellH": ${crop.ch},`,
    '  "pivotNote": "cell px from the cell\'s TOP-LEFT; Unity wants (x/cellW, (cellH-y)/cellH)",',
    `  "pivotX": ${num(r.pivotX)},`, `  "pivotY": ${num(r.pivotY)},`, `  "nativeCellW": ${H.W},`, `  "nativeCellH": ${H.H},`,
    `  "cropX": ${crop.x0},`, `  "cropY": ${crop.y0},`, '  "convention": "CounterClockwise",',
    '  "conventionNote": "the catalog\'s declared convention for the house rig (measured CounterClockwise on every committed house); cell i depicts +45*i",',
    `  "footprintWd": ${num(a2.Wd)},`, `  "footprintLn": ${num(a2.Ln)},`, `  "stackKey": "${stackKey}",`, '  "anchors": [');
  for (let k = 0; k < FACINGS; k++) {
    const a = H.anchors(dirForCell(k), opts);
    const st = (a[stackKey] || []).map((s) => `{"x": ${num(s.x - crop.x0)}, "y": ${num(s.y - crop.y0)}}`).join(', ');
    const extra = a.stovepipe ? `, "stovepipe": {"x": ${num(a.stovepipe.x - crop.x0)}, "y": ${num(a.stovepipe.y - crop.y0)}}` : '';
    L.push(`    { "cell": ${k}, "door": {"x": ${num(a.door.x - crop.x0)}, "y": ${num(a.door.y - crop.y0)}}, ` +
      `"ridge": {"x": ${num(a.ridge.x - crop.x0)}, "y": ${num(a.ridge.y - crop.y0)}}, "${stackKey}": [${st}]${extra} }` + (k === FACINGS - 1 ? '' : ','));
  }
  L.push('  ],', `  "optionsJs": ${JSON.stringify(r.spec.optionsJs)},`, `  "emitTexels": ${r.glowTexels}`, '}');
  return L.join('\n') + '\n';
}

// ---- the prop bake ------------------------------------------------------------------------------------------------
export function bakeProp(P, prop, optionsJs) {
  const opts = (0, eval)('(' + optionsJs + ')');
  if (!P.PROPS[prop]) throw new Error(`the prop rig has no '${prop}'`);
  const cells = [];
  for (let k = 0; k < FACINGS; k++) cells.push(bytesOf(P.render(prop, dirForCell(k), opts)));
  const crop = unionCrop(cells, P.W, P.H), grid = chooseGrid(crop.cw, crop.ch, FACINGS, PROP_CAP);
  return { crop, grid, sheet: pack(cells, P.W, crop, grid, 4), pivotX: P.pivot.x - crop.x0, pivotY: P.pivot.y - crop.y0,
    foot: P.footprint(prop, opts), height: P.height(prop, opts) };
}

// ---- PNG writing --------------------------------------------------------------------------------------------------
function crcTable() { const t = new Uint32Array(256); for (let n = 0; n < 256; n++) { let c = n; for (let k = 0; k < 8; k++) c = c & 1 ? 0xedb88320 ^ (c >>> 1) : c >>> 1; t[n] = c >>> 0; } return t; }
const CRC = crcTable();
const crc32 = (b) => { let c = 0xffffffff; for (const x of b) c = CRC[(c ^ x) & 0xff] ^ (c >>> 8); return (c ^ 0xffffffff) >>> 0; };
function chunk(type, data) { const len = Buffer.alloc(4); len.writeUInt32BE(data.length); const td = Buffer.concat([Buffer.from(type, 'ascii'), data]); const c = Buffer.alloc(4); c.writeUInt32BE(crc32(td)); return Buffer.concat([len, td, c]); }
/** An 8-bit greyscale PNG, the shape the editor writes an R8 channel sheet in. */
export function encodeGrey(data, w, h) {
  const raw = Buffer.alloc((w + 1) * h);
  for (let y = 0; y < h; y++) data.copy(raw, y * (w + 1) + 1, y * w, (y + 1) * w);
  const ihdr = Buffer.alloc(13); ihdr.writeUInt32BE(w, 0); ihdr.writeUInt32BE(h, 4); ihdr[8] = 8; ihdr[9] = 0;
  return Buffer.concat([Buffer.from([0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a]), chunk('IHDR', ihdr), chunk('IDAT', zlib.deflateSync(raw, { level: 9 })), chunk('IEND', Buffer.alloc(0))]);
}
const writeRgba = (name, s) => { fs.writeFileSync(path.join(OUT, name), encodePng(s.data, s.w, s.h)); console.log(`  ${name}  ${s.w}x${s.h}`); };
const writeGrey = (name, s) => { fs.writeFileSync(path.join(OUT, name), encodeGrey(s.data, s.w, s.h)); console.log(`  ${name}  ${s.w}x${s.h} (R8)`); };

// ---- the proof ----------------------------------------------------------------------------------------------------
function compare(label, sheet, rel, bpp) {
  const abs = path.join(REPO, rel);
  const buf = fs.readFileSync(abs);
  if (buf.length < 200 && buf.toString('utf8').startsWith('version https://git-lfs')) throw new Error(`${rel} is an LFS pointer; git lfs pull --include="${rel}"`);
  const ref = decodePng(buf);
  if (ref.width !== sheet.w || ref.height !== sheet.h) throw new Error(`${label}: ${sheet.w}x${sheet.h} baked, ${ref.width}x${ref.height} committed`);
  let diff = 0;
  for (let i = 0; i < sheet.w * sheet.h; i++) for (let c = 0; c < bpp; c++) if (sheet.data[i * bpp + c] !== ref.rgba[i * 4 + c]) diff++;
  console.log(`  ${label}: ${diff === 0 ? 'identical' : diff + ' bytes differ'} (${sheet.w}x${sheet.h})`);
  return diff;
}

async function prove() {
  console.log('proof: re-bake committed sheets from the rigs as committed');
  const bj = JSON.parse(read('Assets/_Project/Art/Sprites/Buildings/Village/Buildings.json'));
  const store = bj.buildings.find((b) => b.key === 'generalStore');
  const r = bakeBuilding({ key: 'generalStore', optionsJs: store.optionsJs });
  const V = 'Assets/_Project/Art/Sprites/Buildings/Village/Village_generalStore';
  let bad = compare('general store albedo', r.sheet, `${V}.png`, 4) + compare('general store mask', r.mask, `${V}_mask.png`, 4) +
    compare('general store normal', r.normal, `${V}_normal.png`, 4) + compare('general store emit', r.emit, `${V}_emit.png`, 1);
  const ij = JSON.parse(read('Assets/_Project/Art/Sprites/Interiors/Interiors.json').replace(/\bNaN\b/g, 'null'));   // Unity's JSON writes bare NaN
  const t = ij.props.find((p) => p.key === 'table');
  const tb = bakeProp(loadPropIso(false), 'table', t.optionsJs);
  bad += compare('table prop', tb.sheet, 'Assets/_Project/Art/Sprites/Interiors/Props/InteriorProp_table.png', 4);
  const bench = await bakeBench(false);
  bad += compare('wharf bench', bench.sheet, 'Assets/_Project/Art/Sprites/Wharf/Decor/bench.png', 4);
  if (bad) { console.error('proof FAILED: nothing written'); process.exit(1); }
}

// ---- main -----------------------------------------------------------------------------------------------------------
const isMain = process.argv[1] && path.resolve(process.argv[1]) === fileURLToPath(import.meta.url);
if (isMain) {
  if (process.argv.includes('--prove')) await prove();
  fs.mkdirSync(OUT, { recursive: true });
  console.log('tavern exterior');
  const r = bakeBuilding(TAVERN);
  const base = `Village_${TAVERN.key}`;
  writeRgba(`${base}.png`, r.sheet); writeRgba(`${base}_mask.png`, r.mask); writeRgba(`${base}_normal.png`, r.normal); writeGrey(`${base}_emit.png`, r.emit);
  fs.writeFileSync(path.join(OUT, `${base}.json`), buildingSidecar(r, `${base}.png`));
  console.log(`  ${base}.json  cell ${r.crop.cw}x${r.crop.ch}, grid ${r.grid.cols}x${r.grid.rows}, pivot (${r.pivotX},${r.pivotY}), ${r.glowTexels} glowing texels`);
  console.log('interior pieces (prop rig, its own flat tones)');
  const P = loadPropIso(false), side = { note: 'Baked by docs/art/st-peters-tavern/bake_tavern.mjs from docs/art/rigs/interiorPropRig.js; cell px from the cell TOP-LEFT; Unity wants (pivotX/cellW, (cellH-pivotY)/cellH)', ppu: 32, facings: FACINGS, props: [] };
  for (const pc of PIECES) {
    if (pc.keepCommitted) {
      const keep = JSON.parse(fs.readFileSync(path.join(OUT, 'InteriorProps_tavern.json'), 'utf8')).props.find((q) => q.key === pc.key);
      if (!keep) throw new Error(`: keepCommitted but no committed entry`);
      side.props.push(keep); console.log(`  InteriorProp_${pc.key}.png  kept as committed`); continue;
    }
    const b = bakeProp(P, pc.prop, pc.optionsJs), v = bakeProp(P, pc.prop, `Object.assign(${pc.optionsJs},{flat:false})`);
    let changed = 0; for (let i = 0; i < b.sheet.data.length; i += 4) if (b.sheet.data.compare(v.sheet.data, i, i + 4, i, i + 4) !== 0) changed++;
    writeRgba(`InteriorProp_${pc.key}.png`, b.sheet);
    console.log(`    ${changed} texels differ from the rig's pre-ruling {flat:false} render`);
    side.props.push({ key: pc.key, rig: 'interiorProp', rigScript: PROP_RIG, rigGlobal: 'PropIso', prop: pc.prop, optionsJs: pc.optionsJs, sheet: `InteriorProp_${pc.key}.png`,
      cols: b.grid.cols, rows: b.grid.rows, cellW: b.crop.cw, cellH: b.crop.ch, nativeCellW: P.W, nativeCellH: P.H, cropX: b.crop.x0, cropY: b.crop.y0,
      pivotX: b.pivotX, pivotY: b.pivotY, footprintW: +b.foot.w.toFixed(3), footprintD: +b.foot.d.toFixed(3), height: +b.height.toFixed(3), ditheredTexelsFlattened: changed, note: pc.note });
  }
  fs.writeFileSync(path.join(OUT, 'InteriorProps_tavern.json'), JSON.stringify(side, null, 2) + '\n');
  console.log('  InteriorProps_tavern.json');
  console.log('outside bench (the wharf bench, re-baked flat from its recipe)');
  const fb = await bakeBench(true), vb = await bakeBench(false);
  let bc = 0, ba = 0;
  for (let i = 0; i < fb.sheet.data.length; i += 4) {
    if (fb.sheet.data.compare(vb.sheet.data, i, i + 4, i, i + 4) !== 0) bc++;
    if (fb.sheet.data[i + 3] !== vb.sheet.data[i + 3]) ba++;
  }
  if (ba) throw new Error(`bench: flattening changed ${ba} alpha texels; it may only change colour`);
  writeRgba('TavernFront_Bench.png', fb.sheet);
  console.log(`    ${bc} texels differ from the committed, dithered bench; alpha identical`);
  const p = fb.recipe.pack;
  fs.writeFileSync(path.join(OUT, 'TavernFront_Bench.json'), JSON.stringify({
    note: 'The wharf bench (Sprites/Wharf/Decor/bench.png) re-baked from its committed recipe with the dither threshold held at one half; same rig, facings, crop, cell and pivot. Cell px from the cell TOP-LEFT; Unity wants (pivotX/cellW, (cellH-pivotY)/cellH).',
    sourceRecipe: BENCH_RECIPE, rig: fb.recipe.rig.source, rigSha256: fb.recipe.rig.sha256, piece: fb.recipe.call.args[0], opts: fb.recipe.call.opts,
    facingDirs: fb.recipe.grid.axes[0].values, columns: fb.recipe.grid.columns, rows: fb.recipe.grid.rows, ppu: 32,
    cellW: p.cellW, cellH: p.cellH, pivotX: p.pivotX, pivotY: p.pivotY, sheetW: p.sheetW, sheetH: p.sheetH,
    ditheredTexelsFlattened: bc }, null, 2) + '\n');
  console.log('  TavernFront_Bench.json');
}
