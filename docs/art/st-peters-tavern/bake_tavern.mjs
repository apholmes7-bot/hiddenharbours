// The St Peters tavern: its exterior sheet (with the night-window channels) and its new interior pieces, baked
// from the project's own rigs in node's V8, the engine the in-editor bakers use (ADR 0021). No Unity.
//
//   node docs/art/st-peters-tavern/bake_tavern.mjs            # write every sheet into docs/art/st-peters-tavern/out
//   node docs/art/st-peters-tavern/bake_tavern.mjs --prove    # first re-bake committed sheets and byte-compare them
//
// WHAT IS BAKED
//   Village_stPetersTavern.png (+ _mask, _normal, _emit, .json)
//       The house rig (village-return houses-kit houseIsoRig.js), eight facings, cropped, packed and pivoted the way
//       BuildingRigBaker does it, with the L2 light channels BuildingLightChannels packs: _emit is the night picture,
//       window glass only. The house rig draws through CoastalPass.light, which never dithers.
//   InteriorProp_<piece>.png
//       The interior prop rig (interiorPropRig.js), eight facings in one row, as InteriorRigBaker does it: bar counter,
//       back shelf, low stool, round table (catalogue entries never baked before) and a new bar stool.
//   TavernFront_Bench.png (+ .json)
//       The outside bench is NOT a new model: it is the wharf's bench (Sprites/Wharf/Decor/bench.png, wharfDecorRig.js
//       'bench'), re-baked from its committed recipe at the recipe's own crop, cell and pivot, clean (see below).
//
// WHERE THIS DEPARTS FROM THE EDITOR'S BAKERS. Since main d92b2fa9 the shared house rig, its coastal pass and the
// interior prop rig draw flat stepped tones themselves (no dither, no speckle, no near-black keyline), so the exterior
// and the props are baked from those rigs exactly as committed, and match the village's re-baked neighbours. What is
// still done here, and only here (no rig file is changed):
//   1. The bar stool is injected into the prop rig's catalogue by asserted text substitution (PROP_CLEAN: each must
//      occur exactly once). Every catalogue prop is checked to bake byte for byte as the rig as committed bakes it.
//   2. The bench comes from the wharf decor rig, which is not yet on flat tones: it keeps its asserted substitutions
//      (BENCH_CLEAN: no dither, no depth-edge line, no speckle) and a merge of same-colour shapes under MIN_SHAPE
//      texels (mergeSmallShapes); alpha never changes. Its sheet is unchanged since it was first committed.
//   3. The tavern's _emit leaves out the lantern post's lamp (emit source 5): the night picture carries window glass
//      only, and the game lights each lamp. The sidecar records the lamp's place per cell. The editor's building kit
//      still bakes that lamp into the emit, so the tavern is not re-baked there.
//
// --prove re-bakes, with the rigs exactly as committed, the general store (albedo and all three light channels), the
// committed table prop and the committed wharf bench, and refuses to write anything unless every byte matches. It needs the LFS objects of
// those sheets in the working tree (git lfs pull --include=<them>).
import fs from 'node:fs';
import path from 'node:path';
import zlib from 'node:zlib';
import { fileURLToPath } from 'node:url';

const REPO = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../../..');
const OUT = path.join(REPO, 'docs/art/st-peters-tavern/out');
const { decodePng, encodePng } = await import(path.join(REPO, 'tools/rig-recipes/lib/png.mjs'));

const VR = 'docs/art/rigs/village-return/houses-kit/Art';
const PROP_RIG = 'docs/art/rigs/interiorPropRig.js';
const FACINGS = 8;
const PADDING = 1;              // BuildingRigBaker.Padding
const BUILDING_CAP = 2048;      // VillageBuildingKit.ImportSizeCap
const PROP_CAP = 2048;          // InteriorKit's import cap for a prop sheet

// ---- the tavern -------------------------------------------------------------------------------------------------
// A weathered cedar-shingle public house: one tall storey (upperWindows:false leaves a plain band of wall above the
// ground-floor windows, which is where the name board goes, above the door hood), a brown cedar roof mended in three
// places, a red door, a chimney and a galvanised stovepipe for the stove inside. size 0.6 is what gives the wall
// band its 25 rows over the hood at the door: the board (13 rows, built like LeBlanc's) and the gooseneck lamps over
// its ends (11 rows) fit with a row to spare. Smaller sizes leave 15 (0.4) or 23 (0.55) rows.
export const TAVERN = {
  key: 'stPetersTavern',
  label: 'St Peters tavern',
  optionsJs: "{era:'plain',shape:'gable',siding:'shingle',body:'greyShingle',roof:'asphaltBrown',size:0.6," +
    "windows:'twoOverTwo',winDensity:0.75,attic:'gable',porch:'none',upperWindows:false,dormers:0,chimneys:1," +
    "shutters:'none',doorPaint:'red',stovepipe:true,roofPatches:3,weather:0.6}",
};

// The new interior pieces, all from the prop rig's own catalogue. Wood and wear chosen to sit with the committed
// table and chair (oak, weather 0.3) while reading as a public room's harder-used furniture.
export const PIECES = [
  { key: 'barCounter', prop: 'counter',    optionsJs: "{paint:null,wood:'walnut',worktop:'butcher',len:0.6,weather:0.45}",
    note: 'the bar: the counter run in bare walnut with a butcher-block top (paint:null leaves the wood showing)' },
  { key: 'backShelf',  prop: 'shelf',      optionsJs: "{wood:'walnut',len:0.7,weather:0.45}",
    note: 'the open shelf run that stands behind the bar' },
  { key: 'stool',      prop: 'stool',      optionsJs: "{wood:'oak',weather:0.4}", note: 'the rig\'s own low stool (0.47 m seat), for the tables' },
  { key: 'roundTable', prop: 'roundTable', optionsJs: "{wood:'oak',weather:0.4}", note: 'a round pedestal table for the room' },
  { key: 'barStool',   prop: 'barStool',   optionsJs: "{wood:'oak',weather:0.4}",
    note: 'a bar-height stool (0.76 m seat) for the counter: a new piece, built in this bake (see BAR_STOOL_FN)' },
];

// ---- loading the rigs -------------------------------------------------------------------------------------------
const read = (rel) => fs.readFileSync(path.join(REPO, rel), 'utf8');
const BAYER_SRC = 'const BAYER = [[0,8,2,10],[12,4,14,6],[3,11,1,9],[15,7,13,5]].map(r=>r.map(v=>(v+0.5)/16));';
const BAYER_FLAT = 'const BAYER = [[0.5,0.5,0.5,0.5],[0.5,0.5,0.5,0.5],[0.5,0.5,0.5,0.5],[0.5,0.5,0.5,0.5]];';

const BENCH_RECIPE = 'Assets/_Project/Art/Sprites/Wharf/Decor/bench.recipe.json';

// The owner's look rules (12-05) ask for no dither, no dark outline and no single-pixel speckle on anything. The
// classic painters in the prop and wharf rigs add all three in their post pass, so the clean bake drops each with one
// asserted text substitution; nothing else in either rig changes, and the rig files themselves are not edited.
const DEPTH_EDGE = 'out[far]=rbuf[far][Math.max(0,ibuf[far]-2)];';
const FLAT = [BAYER_SRC, BAYER_FLAT, 'flat tones: each texel takes the nearer ramp step, never a dither of the two'];
const NO_EDGE_LINE = [DEPTH_EDGE, '', 'no dark line: the far side of a depth step keeps its own tone instead of going two steps darker'];

// A bar-height stool is a new piece: the rig's own stool (0.47 m seat) is left exactly as it is. The new one is built
// from the rig's own primitives and materials: four straight legs, a square of rungs, a round seat at 0.76 m.
const BAR_STOOL_ENTRY = "build:pStool },\n    barStool:   { label:'Bar stool',    cat:'seating', era:'any',    foot:[0.38,0.38], variants:['square'], def:{wood:'oak'}, build:pBarStool },";
const BAR_STOOL_FN = '  function pBarStool(out,s){ const r=0.19, seat=0.76, lt=0.035, sp=0.13, rl=0.24, rh=0.30, rt=0.02;\n' +
  "    for(const x of [-sp,sp]) for(const y of [-sp,sp]) leg(out, x,y, lt, 0,seat-0.05, 'wood',0);\n" +
  "    box(out,-sp,sp, -sp-rt,-sp+rt, rl,rh, 'wood',-0.1); box(out,-sp,sp, sp-rt,sp+rt, rl,rh, 'wood',-0.1);\n" +
  "    box(out,-sp-rt,-sp+rt, -sp,sp, rl,rh, 'wood',-0.1); box(out,sp-rt,sp+rt, -sp,sp, rl,rh, 'wood',-0.1);\n" +
  "    prism(out,0,0,r, seat-0.06,seat, 12,'wood',0.12);\n  }\n  function pBench(out,s){";

const PROP_CLEAN = [
  ['build:pStool },', BAR_STOOL_ENTRY, 'catalogue entry for the new bar stool'],
  ['  function pBench(out,s){', BAR_STOOL_FN, 'the new bar stool builder'],
];
const BENCH_CLEAN = [
  FLAT, NO_EDGE_LINE,
  ['rnd()<s.weather*0.06', 'false', 'no weathering speckle'],
];   // the wharf rig's keyline is already off by default (ADR 0031)

/** A rig source with asserted text substitutions: each one must occur exactly once, or nothing is baked. */
function substituted(rel, subs) {
  let src = read(rel);
  for (const [from, to, why] of subs) {
    const n = src.split(from).length - 1;
    if (n !== 1) throw new Error(`${rel}: expected ${JSON.stringify(from.slice(0, 60))} exactly once (${why}), found ${n}; re-derive the substitution`);
    src = src.replace(from, () => to);
  }
  return src;
}

/** The wharf bench re-assembled from its committed recipe (rig, facings, crop, cell, pivot all from the recipe), by
 *  the rig verbatim or clean. Mirrors tools/rig-recipes/lib/recipe.mjs render(), which the proof uses as the check. */
async function bakeBench(clean) {
  const recipe = JSON.parse(read(BENCH_RECIPE));
  const { expand } = await import(path.join(REPO, 'tools/rig-recipes/lib/recipe.mjs'));
  const saved = globalThis[recipe.rig.global];
  delete globalThis[recipe.rig.global];
  (0, eval)(clean ? substituted(recipe.rig.source, BENCH_CLEAN) : read(recipe.rig.source));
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
function installHouse() {
  if (globalThis.HouseIso) return globalThis.HouseIso;
  for (const f of ['docs/art/rigs/building-lifecycle-kit/buildingLifecycleRig.js', PROP_RIG, `${VR}/coastalPass.js`, `${VR}/houseIsoRig.js`])
    (0, eval)(read(f));
  if (!globalThis.HouseIso) throw new Error('houseIsoRig.js ran but did not install globalThis.HouseIso');
  return globalThis.HouseIso;
}

/** A PropIso of its own, verbatim or clean, without disturbing the global one the house's CoastalPass uses. */
export function loadPropIso(clean) {
  const saved = globalThis.PropIso;
  delete globalThis.PropIso;
  (0, eval)(clean ? substituted(PROP_RIG, PROP_CLEAN) : read(PROP_RIG));
  const P = globalThis.PropIso;
  if (saved) globalThis.PropIso = saved; else delete globalThis.PropIso;
  if (!P) throw new Error(`${PROP_RIG} ran but did not install globalThis.PropIso`);
  return P;
}

// ---- shared bake machinery (BuildingRigBaker / InteriorRigBaker, transcribed) --------------------------------------
// RigBaker.DirForCell for a counter-clockwise rig: cell k emits dir (N-k)%N, so cell i genuinely depicts +45*i.
const dirForCell = (k) => (FACINGS - k) % FACINGS;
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
// BuildingLightFrame's SOURCE map: kitchen 1, parlour 2, upper 3, hall 4, porch 5. Source 5 is the lantern post's lamp.
// The owner's rule (12-05): the night picture carries warm window glass only; the game lights each lamp itself. So
// the tavern's emit drops source 5 and the sidecar records where the lamp is in each cell instead.
const LAMP_SOURCE = 5;
// Rounds 5 to 7 (12-05): every lamp carries its kind and colour in the data, the art never paints the light, and
// signs and lamps follow the building's era (the tavern is rustic). The lantern post's lamp is a hung oil-flame
// lantern, recorded as the general store's doorstep lantern is
// (Data/Regions/StPetersVillage/light.st_peters.doorstep_lantern_general_store.asset): the HungLantern preset, whose
// colour is LightPresets' 1800 K flame, #ff7e00, with the same reach.
const ERA = 'rustic';
const LANTERN_LIGHT = {
  kind: 'flame', type: 'hung oil lantern on the post by the door', colour: '#ff7e00', preset: 'HungLantern', reachMetres: 3.4,
  litBy: 'dusk to closing', note: "as the general store's doorstep lantern (LightPostDef light.st_peters.doorstep_lantern_general_store)",
};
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
function lightChannels(H, dir, optsJs, albedo, dropLamps) {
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
  const lamp = { n: 0, x: 0, y: 0, x0: Infinity, y0: Infinity, x1: -Infinity, y1: -Infinity };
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
    if (dropLamps && src[i] === LAMP_SOURCE) {
      const x = i % w, y = (i / w) | 0;
      lamp.n++; lamp.x += x + 0.5; lamp.y += y + 0.5;
      lamp.x0 = Math.min(lamp.x0, x); lamp.y0 = Math.min(lamp.y0, y); lamp.x1 = Math.max(lamp.x1, x); lamp.y1 = Math.max(lamp.y1, y);
      continue;
    }
    const level = Math.min(1, Math.max(0, lum(glow[o], glow[o + 1], glow[o + 2]) / WARM_TOP_LUM));
    emit[i] = encodeEmit(level, src[i]);
    if (emit[i]) glowTexels++;
  }
  return { mask, normal, emit, glowTexels, lamp: lamp.n ? { ...lamp, x: lamp.x / lamp.n, y: lamp.y / lamp.n } : null };
}

/** Opaque texels with no 4-neighbour of exactly the same colour in the same cell: the "dots" the look rules forbid. */
export function singlePixels(sheet, cw, ch) {
  const { data, w, h } = sheet; let n = 0;
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) {
    const i = (y * w + x) * 4; if (!data[i + 3]) continue;
    let same = false;
    for (const [dx, dy] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) {
      const nx = x + dx, ny = y + dy;
      if (nx < 0 || ny < 0 || nx >= w || ny >= h || Math.floor(nx / cw) !== Math.floor(x / cw) || Math.floor(ny / ch) !== Math.floor(y / ch)) continue;
      const j = (ny * w + nx) * 4;
      if (data[j + 3] && data[j] === data[i] && data[j + 1] === data[i + 1] && data[j + 2] === data[i + 2]) { same = true; break; }
    }
    if (!same) n++;
  }
  return n;
}

// The look rules allow no dots: texture is carried by flat shapes two pixels or larger, never single pixels. What the
// substitutions above cannot reach (a facet's tone step landing on one texel; the house rig's shingle courses, which
// break into single and paired texels where a roof slope is foreshortened) is merged here, after the rig, on the sheet.
/** Opaque texels with no same-colour neighbour in any of the eight directions, within their cell: a lone dot. The
 *  village's re-baked flat-tone sheets keep a handful (5 to 7 a building); a stepped diagonal line is not a dot. */
export function loneTexels(sheet, cw, ch) {
  const { data, w, h } = sheet; let n = 0;
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) {
    const i = (y * w + x) * 4; if (!data[i + 3]) continue; let same = false;
    for (let dy = -1; dy <= 1 && !same; dy++) for (let dx = -1; dx <= 1; dx++) {
      if (!dx && !dy) continue; const nx = x + dx, ny = y + dy;
      if (nx < 0 || ny < 0 || nx >= w || ny >= h || Math.floor(nx / cw) !== Math.floor(x / cw) || Math.floor(ny / ch) !== Math.floor(y / ch)) continue;
      const j = (ny * w + nx) * 4;
      if (data[j + 3] && data[j] === data[i] && data[j + 1] === data[i + 1] && data[j + 2] === data[i + 2]) { same = true; break; }
    }
    if (!same) n++;
  }
  return n;
}

export const MIN_SHAPE = 3;   // a same-colour shape smaller than this many texels is merged into its neighbours

/** Merges every 4-connected same-colour shape smaller than `minSize` texels into the colour it borders most (ties: the
 *  darker), repeating until none is left. Shapes are cut at cell edges. Alpha is never touched, and a shape with no
 *  opaque neighbour of another colour is left as it is. Returns how many texels it re-toned and in how many passes. */
export function mergeSmallShapes(sheet, cw, ch, minSize = MIN_SHAPE) {
  const { data, w, h } = sheet, N = w * h; let changed = 0, passes = 0;
  const key = (p) => (data[p * 4] << 16) | (data[p * 4 + 1] << 8) | data[p * 4 + 2];
  const cellOf = (p) => Math.floor((p % w) / cw) + 100000 * Math.floor(((p / w) | 0) / ch);
  const around = (p) => { const x = p % w, y = (p / w) | 0; return [x + 1 < w ? p + 1 : -1, x > 0 ? p - 1 : -1, y + 1 < h ? p + w : -1, y > 0 ? p - w : -1]; };
  for (;;) {
    if (++passes > 64) throw new Error('mergeSmallShapes did not settle in 64 passes');
    const lab = new Uint8Array(N), stack = []; let any = false;
    for (let s = 0; s < N; s++) {
      if (lab[s] || !data[s * 4 + 3]) continue;
      const k = key(s), c = cellOf(s), comp = []; stack.push(s); lab[s] = 1;
      while (stack.length) {
        const p = stack.pop(); comp.push(p);
        for (const q of around(p)) { if (q < 0 || lab[q] || !data[q * 4 + 3] || key(q) !== k || cellOf(q) !== c) continue; lab[q] = 1; stack.push(q); }
      }
      if (comp.length >= minSize) continue;
      const votes = new Map();
      for (const p of comp) for (const q of around(p)) {
        if (q < 0 || !data[q * 4 + 3] || cellOf(q) !== c) continue;
        const kq = key(q); if (kq === k) continue;
        const v = votes.get(kq) || { n: 0, q }; v.n++; votes.set(kq, v);
      }
      if (!votes.size) continue;
      let best = null;
      for (const v of votes.values()) {
        const l = lum(data[v.q * 4], data[v.q * 4 + 1], data[v.q * 4 + 2]);
        if (!best || v.n > best.n || (v.n === best.n && l < best.l)) best = { ...v, l };
      }
      for (const p of comp) { data[p * 4] = data[best.q * 4]; data[p * 4 + 1] = data[best.q * 4 + 1]; data[p * 4 + 2] = data[best.q * 4 + 2]; changed++; }
      any = true;
    }
    if (!any) return { changed, passes };
  }
}

// ---- the building bake --------------------------------------------------------------------------------------------
const num = (v) => { const r = Math.round(v * 1e4) / 1e4; return Object.is(r, -0) ? '0' : String(r); };

export function bakeBuilding(spec, { channels = true, dropLamps = false } = {}) {
  const H = installHouse(), opts = (0, eval)('(' + spec.optionsJs + ')');
  const cells = [], light = [];
  let glowTexels = 0;
  for (let k = 0; k < FACINGS; k++) {
    const d = dirForCell(k), px = bytesOf(H.render(d, opts));
    if (px.length !== H.W * H.H * 4) throw new Error(`facing ${k} came back ${px.length} bytes`);
    cells.push(px);
    if (channels) { const c = lightChannels(H, d, spec.optionsJs, px, dropLamps); light.push(c); glowTexels += c.glowTexels; }
  }
  const crop = unionCrop(cells, H.W, H.H), grid = chooseGrid(crop.cw, crop.ch, FACINGS, BUILDING_CAP);
  const sheet = pack(cells, H.W, crop, grid, 4);
  const res = { spec, H, opts, crop, grid, sheet, pivotX: H.pivot.x - crop.x0, pivotY: H.pivot.y - crop.y0, glowTexels };
  if (channels) {
    res.mask = pack(light.map((c) => c.mask), H.W, crop, grid, 4);
    res.normal = pack(light.map((c) => c.normal), H.W, crop, grid, 4);
    res.emit = pack(light.map((c) => c.emit), H.W, crop, grid, 1);
    res.lamps = light.map((c) => c.lamp && { x: c.lamp.x - crop.x0, y: c.lamp.y - crop.y0, x0: c.lamp.x0 - crop.x0, y0: c.lamp.y0 - crop.y0,
      x1: c.lamp.x1 - crop.x0, y1: c.lamp.y1 - crop.y0, texels: c.lamp.n });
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
    const lp = r.lamps && r.lamps[k];
    const lamp = lp ? `, "lamp": {"x": ${num(lp.x)}, "y": ${num(lp.y)}, "box": [${lp.x0}, ${lp.y0}, ${lp.x1}, ${lp.y1}]}` : '';
    L.push(`    { "cell": ${k}, "door": {"x": ${num(a.door.x - crop.x0)}, "y": ${num(a.door.y - crop.y0)}}, ` +
      `"ridge": {"x": ${num(a.ridge.x - crop.x0)}, "y": ${num(a.ridge.y - crop.y0)}}, "${stackKey}": [${st}]${extra}${lamp} }` + (k === FACINGS - 1 ? '' : ','));
  }
  L.push('  ],', `  "optionsJs": ${JSON.stringify(r.spec.optionsJs)},`, `  "emitTexels": ${r.glowTexels},`);
  if (r.lamps) {
    const n = r.lamps.reduce((t, l) => t + (l ? l.texels : 0), 0);
    L.push(`  "lampNote": "the lantern post's lamp (emit source 5) is NOT in _emit: the game lights it. lamp = the centre of its glass in cell px from the cell's TOP-LEFT, box = its texel bounds",`,
      `  "lampTexelsLeftOut": ${n},`, `  "era": "${ERA}",`, `  "lampLight": ${JSON.stringify(LANTERN_LIGHT)},`);
  }
  L.push(`  "flatTonesNote": "the house rig and its coastal pass draw flat stepped tones (main d92b2fa9); the albedo is the rig's own, nothing is merged after it. loneTexels = texels with no same-colour neighbour in eight directions; stepTexels = those whose only same-colour neighbours are diagonal (stepped lines)",`,
    `  "loneTexels": ${r.lone},`, `  "stepTexels": ${r.rigSingle - r.lone}`, '}');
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
function encodeGrey(data, w, h) {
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
  const r = bakeBuilding(TAVERN, { dropLamps: true });
  r.rigSingle = singlePixels(r.sheet, r.crop.cw, r.crop.ch);
  r.lone = loneTexels(r.sheet, r.crop.cw, r.crop.ch);
  const base = `Village_${TAVERN.key}`;
  writeRgba(`${base}.png`, r.sheet); writeRgba(`${base}_mask.png`, r.mask); writeRgba(`${base}_normal.png`, r.normal); writeGrey(`${base}_emit.png`, r.emit);
  fs.writeFileSync(path.join(OUT, `${base}.json`), buildingSidecar(r, `${base}.png`));
  console.log(`  ${base}.json  cell ${r.crop.cw}x${r.crop.ch}, grid ${r.grid.cols}x${r.grid.rows}, pivot (${r.pivotX},${r.pivotY}), ${r.glowTexels} glowing texels, ` +
    `lamp left out of the emit in ${r.lamps.filter(Boolean).length} cells`);
  console.log(`    the rig's own flat tones, nothing merged: ${r.lone} lone texels, ${r.rigSingle - r.lone} on stepped diagonals`);
  console.log('interior pieces (prop rig as committed, flat tones; the bar stool injected)');
  const P = loadPropIso(true), V = loadPropIso(false);
  const side = { note: 'Baked by docs/art/st-peters-tavern/bake_tavern.mjs from docs/art/rigs/interiorPropRig.js as committed (flat stepped tones, main d92b2fa9), the bar stool injected as listed in "added"; cell px from the cell TOP-LEFT; Unity wants (pivotX/cellW, (cellH-pivotY)/cellH)',
    ppu: 32, facings: FACINGS, added: PROP_CLEAN.map((c) => c[2]), props: [] };
  for (const pc of PIECES) {
    const b = bakeProp(P, pc.prop, pc.optionsJs);
    const single = singlePixels(b.sheet, b.crop.cw, b.crop.ch), lone = loneTexels(b.sheet, b.crop.cw, b.crop.ch);
    writeRgba(`InteriorProp_${pc.key}.png`, b.sheet);
    const entry = { key: pc.key, rig: 'interiorProp', rigScript: PROP_RIG, rigGlobal: 'PropIso', prop: pc.prop, newInThisBake: !V.PROPS[pc.prop], optionsJs: pc.optionsJs,
      sheet: `InteriorProp_${pc.key}.png`, cols: b.grid.cols, rows: b.grid.rows, cellW: b.crop.cw, cellH: b.crop.ch, nativeCellW: P.W, nativeCellH: P.H,
      cropX: b.crop.x0, cropY: b.crop.y0, pivotX: b.pivotX, pivotY: b.pivotY, footprintW: +b.foot.w.toFixed(3), footprintD: +b.foot.d.toFixed(3),
      height: +b.height.toFixed(3), loneTexels: lone, stepTexels: single - lone, note: pc.note };
    if (V.PROPS[pc.prop]) {   // a catalogue prop must bake exactly as the rig as committed bakes it
      const v = bakeProp(V, pc.prop, pc.optionsJs);
      if (v.sheet.w !== b.sheet.w || v.sheet.h !== b.sheet.h || Buffer.compare(v.sheet.data, b.sheet.data) !== 0)
        throw new Error(`${pc.key}: injecting the bar stool changed how the rig bakes it`);
      console.log(`    identical to the rig as committed; ${lone} lone texels, ${single - lone} on stepped diagonals`);
    } else console.log(`    new piece (built in this bake from the rig's primitives); ${lone} lone texels, ${single - lone} on stepped diagonals`);
    side.props.push(entry);
  }
  fs.writeFileSync(path.join(OUT, 'InteriorProps_tavern.json'), JSON.stringify(side, null, 2) + '\n');
  console.log('  InteriorProps_tavern.json');
  console.log('outside bench (the wharf bench, re-baked clean from its recipe)');
  const fb = await bakeBench(true), vb = await bakeBench(false);
  let bc = 0, ba = 0;
  for (let i = 0; i < fb.sheet.data.length; i += 4) {
    if (fb.sheet.data.compare(vb.sheet.data, i, i + 4, i, i + 4) !== 0) bc++;
    if (fb.sheet.data[i + 3] !== vb.sheet.data[i + 3]) ba++;
  }
  if (ba) throw new Error(`bench: the clean bake changed ${ba} alpha texels; it may only change colour`);
  const p = fb.recipe.pack;
  const bm = mergeSmallShapes(fb.sheet, p.cellW, p.cellH);
  const bs = singlePixels(fb.sheet, p.cellW, p.cellH);
  if (bs) throw new Error(`bench: ${bs} single-pixel texels; the look rules allow none`);
  writeRgba('TavernFront_Bench.png', fb.sheet);
  console.log(`    ${bc} texels re-toned by the substitutions against the committed bench; alpha identical; ${bm.changed} merged (shapes under ${MIN_SHAPE} px)`);
  fs.writeFileSync(path.join(OUT, 'TavernFront_Bench.json'), JSON.stringify({
    note: 'The wharf bench (Sprites/Wharf/Decor/bench.png) re-baked from its committed recipe with the substitutions listed in "clean"; same rig, facings, crop, cell and pivot, same silhouette. Cell px from the cell TOP-LEFT; Unity wants (pivotX/cellW, (cellH-pivotY)/cellH).',
    sourceRecipe: BENCH_RECIPE, rig: fb.recipe.rig.source, rigSha256: fb.recipe.rig.sha256, piece: fb.recipe.call.args[0], opts: fb.recipe.call.opts,
    clean: BENCH_CLEAN.map((c) => c[2]).concat(`same-colour shapes under ${MIN_SHAPE} texels merged into their neighbours`), facingDirs: fb.recipe.grid.axes[0].values, columns: fb.recipe.grid.columns, rows: fb.recipe.grid.rows, ppu: 32,
    cellW: p.cellW, cellH: p.cellH, pivotX: p.pivotX, pivotY: p.pivotY, sheetW: p.sheetW, sheetH: p.sheetH,
    texelsRetoned: bc, smallShapeTexelsMerged: bm.changed, singlePixelTexels: 0 }, null, 2) + '\n');
  console.log('  TavernFront_Bench.json');
}
