// The Dory & Lantern, St Peters' tavern, as the building the owner decided on: a bar room, a back room (the snug), a
// kitchen wing behind, the keeper's flat above, and an exterior shell that is the same building from outside. Baked
// from the shop kit's own rigs in node's V8, the engine the editor's bakers use (ADR 0021). No Unity.
//
//   node docs/art/dory-and-lantern/bake_dory_and_lantern.mjs            # write every sheet into ./out
//   node docs/art/dory-and-lantern/bake_dory_and_lantern.mjs --prove    # first re-bake every committed shop sheet
//
// WHAT IS BAKED (the shop kit's three sheets per building, as ShopBakeMenu writes them)
//   Shopfront_doryAndLantern.png (+ .json)     the exterior shell: shopfrontRig.js, BuildingRigBaker's path
//   ShopLevel_doryAndLantern_ground.png        bar room, snug (the back room) and kitchen wing: shopBuildingRig.js,
//                                              ShopLevelBaker's path
//   ShopLevel_doryAndLantern_upper.png         the keeper's flat over the main block, its stair well over the bar
//                                              room's stair: the same rig and path
//   doryAndLantern.contract.json               the three entries in shops.contract.json's own shape, to merge
//
// THE BUILD. The kit's tavern trade (ShopBuilding.PLANS.tavern, ShopInterior.TYPES.tavern) at the kit's own tavern
// preset size (Shopfront.PRESETS.theAnchorInn: size 0.48, weather 0.38): an 8 x 10.5 m two-storey main block with a
// 5 x 8 m single-storey kitchen wing. The shell's options are that preset with the St Peters changes listed in SHELL
// below; the levels take no options but trade, level and size, exactly as ShopLevelBaker asks for them, so the shell
// and its levels resolve the same footprint (the kit's registration contract).
//
// WHERE THIS DEPARTS FROM THE EDITOR'S BAKERS. Nothing in how a sheet is rendered, cropped, packed or pivoted. Three
// things only:
//   1. The shell's options are a literal (SHELL.optionsJs), not a preset key: BuildingBakeRequest.FromPreset takes a
//      preset, and the kit has no St Peters tavern preset. Adding one line to Shopfront.PRESETS (README, "Import")
//      makes the editor bake this same sheet.
//   2. The keeper's flat is split in two (UPPER_SPLIT): a sitting room and kitchen over the bar room, and a bedroom
//      over the snug, behind a partition with a door. The kit's tavern plan has one open room upstairs. The split is
//      one asserted text substitution of the tavern's upper plan line in shopBuildingRig.js; nothing else in the rig
//      changes, and the ground level is checked to bake byte for byte as the rig as committed bakes it.
//   3. The shell's host also carries shopBuilding. Shopfront takes its rear wing from ShopBuilding.wingOf when that is
//      loaded; the editor's shell bake loads shopfront and its prerequisites only, so its shells have no wing (main's
//      restaurant shell among them, though its ground level has a kitchen wing). Loaded, the shell grows the wing the
//      ground level stands in; the bake checks the two are the same numbers.
//
// --prove re-bakes every shell and ground level in shops.contract.json with the rigs exactly as committed and refuses
// to write anything unless every byte matches. It needs the LFS objects of those sheets in the working tree
// (git lfs pull --include="Assets/_Project/Art/Sprites/Buildings/Shops/*.png").
import fs from 'node:fs';
import path from 'node:path';
import vm from 'node:vm';
import { fileURLToPath } from 'node:url';

const REPO = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../../..');
const OUT = path.join(REPO, 'docs/art/dory-and-lantern/out');
const SHOPS = 'Assets/_Project/Art/Sprites/Buildings/Shops';
const { decodePng, encodePng } = await import(path.join(REPO, 'tools/rig-recipes/lib/png.mjs'));

const FACINGS = 8;              // ShopKit.Facings
const PADDING = 1;              // BuildingRigBaker.Padding / ShopLevelBaker.Padding
const CAP = 4096;               // ShopKit.ImportSizeCap

// ---- the rigs, as RigCatalog lists them (RigCatalog.ShopKit.cs, .CoastalHeritage.cs, .InteriorKit.cs, ...) -----------
const VR = 'docs/art/rigs/village-return';
const RIGS = {
  shopInterior:      { file: `${VR}/shop-building-kit/shopInteriorRig.js`, global: 'ShopInterior', pre: [] },
  buildingLifecycle: { file: 'docs/art/rigs/building-lifecycle-kit/buildingLifecycleRig.js', global: 'BuildingLifecycle', pre: [] },
  interiorProp:      { file: 'docs/art/rigs/interiorPropRig.js', global: 'PropIso', pre: [] },
  coastalPass:       { file: `${VR}/houses-kit/Art/coastalPass.js`, global: 'CoastalPass', pre: ['interiorProp'] },
  shopfront:         { file: `${VR}/shop-building-kit/shopfrontRig.js`, global: 'Shopfront', pre: ['buildingLifecycle', 'shopInterior', 'coastalPass'] },
  shopBuilding:      { file: 'docs/art/rigs/shop-building-kit/shopBuildingRig.js', global: 'ShopBuilding', pre: ['shopInterior', 'shopfront'] },
};
const read = (rel) => fs.readFileSync(path.join(REPO, rel), 'utf8');

/** A fresh script host (one per bake, as the editor's `using IRigScriptHost host`), the rig and its prerequisites
 *  installed depth-first in the catalogue's order (RigCatalog.InstallModule). `subs` = asserted substitutions per rig. */
function host(key, subs = {}) {
  const ctx = vm.createContext({});
  const install = (k) => {
    const e = RIGS[k];
    for (const p of e.pre) if (!vm.runInContext(`typeof ${RIGS[p].global}==='object'&&${RIGS[p].global}!==null`, ctx)) install(p);
    vm.runInContext(subs[k] ? substituted(e.file, subs[k]) : read(e.file), ctx, { filename: e.file });
    if (!vm.runInContext(`typeof ${e.global}==='object'&&${e.global}!==null`, ctx)) throw new Error(`${e.file} ran but did not install ${e.global}`);
  };
  install(key);
  return ctx;
}

/** A rig source with asserted text substitutions: each one must occur exactly once, or nothing is baked. */
function substituted(rel, subs) {
  let src = read(rel);
  for (const [from, to, why] of subs) {
    const n = src.split(from).length - 1;
    if (n !== 1) throw new Error(`${rel}: expected ${JSON.stringify(from.slice(0, 70))} exactly once (${why}), found ${n}; re-derive the substitution`);
    src = src.replace(from, () => to);
  }
  return src;
}

// ---- the build ----------------------------------------------------------------------------------------------------
export const BUILD = { key: 'doryAndLantern', label: 'The Dory & Lantern', trade: 'tavern', size: 0.48, levels: ['ground', 'upper'] };

// The shell: the kit's tavern preset (theAnchorInn: tavern, size 0.48, weather 0.38) with four St Peters changes.
//   body 'greyShingle', roof 'asphaltBrown'  the weathered cedar-shingle grey and brown roof of the village's old houses (the
//                                      preset's red body is the kit's mainland inn)
//   bracket:false                      no blank hanging shield: the name board sits ON the wall above the door, under
//                                      its own gooseneck lamps (the owner's sign rule), and is its own sprite
//   patio:false                        no tables and umbrellas on the walk: an island public house in a North Atlantic
//                                      climate; the outside bench is a separate piece (1663)
// Everything else, including the footprint, the kitchen wing and the second storey, is the kit's tavern as it stands.
export const SHELL = {
  optionsJs: "Object.assign({},Shopfront.PRESETS['theAnchorInn'],{body:'greyShingle',roof:'asphaltBrown',bracket:false,patio:false})",
  preset: 'theAnchorInn',
  presetLine: "doryAndLantern:{ type:'tavern', size:0.48, weather:0.38, body:'greyShingle', roof:'asphaltBrown', bracket:false, patio:false },",
};

// The keeper's flat: one asserted substitution of the tavern's plan line. Ground rooms are untouched; the upper level
// becomes a sitting room and kitchen ('flat', over the bar room, where the stair arrives) and a bedroom over the snug.
// The kit already pairs the two kinds (DOORS 'bedroom|flat': a slab door) and finishes each (KINDS.bedroom, .flat).
const TAVERN_UPPER_KIT = "upper:[ {id:'flat',kind:'flat',x:0,y:4,w:6,h:6} ],\n      stair:{ room:'barroom', side:'E', along:0.22 } },";
const TAVERN_UPPER_SPLIT = "upper:[ {id:'flat',kind:'flat',x:0,y:6,w:6,h:4}, {id:'bedroom',kind:'bedroom',x:0,y:4,w:6,h:2} ],\n      stair:{ room:'barroom', side:'E', along:0.22 } },";
export const UPPER_SPLIT = [[TAVERN_UPPER_KIT, TAVERN_UPPER_SPLIT, "the keeper's flat: sitting room and kitchen over the bar room, bedroom over the snug"]];

// ---- shared bake machinery (BuildingRigBaker / ShopLevelBaker, transcribed) ----------------------------------------
// RigBaker.DirForCell for a counter-clockwise rig (every rig here is declared and measured CounterClockwise).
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

function pack(cells, W, crop, grid) {
  const pw = grid.cols * crop.cw, ph = grid.rows * crop.ch, out = Buffer.alloc(pw * ph * 4);
  cells.forEach((c, k) => {
    const ox = (k % grid.cols) * crop.cw, oy = Math.floor(k / grid.cols) * crop.ch;
    for (let y = 0; y < crop.ch; y++)
      c.copy(out, ((oy + y) * pw + ox) * 4, ((crop.y0 + y) * W + crop.x0) * 4, ((crop.y0 + y) * W + crop.x0 + crop.cw) * 4);
  });
  return { data: out, w: pw, h: ph };
}

/** The door's turn about the pivot over the eight dirs, as a signed loop area: negative = counter-clockwise on screen,
 *  the sense RigCatalog declares for both rigs. The bake refuses on the other sign, as the editor's bakers do. */
function assertCounterClockwise(label, anchorsAt, pivot) {
  let area = 0;
  for (let d = 0; d < FACINGS; d++) {
    const a = anchorsAt(d).door, b = anchorsAt((d + 1) % FACINGS).door;
    area += (a.x - pivot.x) * (b.y - pivot.y) - (b.x - pivot.x) * (a.y - pivot.y);
  }
  if (!(area < 0)) throw new Error(`${label}: the door turns ${area > 0 ? 'clockwise' : 'nowhere'} (loop ${area.toFixed(0)} px²); the catalogue declares CounterClockwise`);
  return area;
}

/** The shell: BuildingRigBaker.RenderCells + pack for a shopfront build, in a host carrying the shopfront and its
 *  prerequisites only (the editor's shell bake does not load shopBuilding). */
export function bakeShell(optionsJs, { wing = false } = {}) {
  const ctx = host(wing ? 'shopBuilding' : 'shopfront'), SF = ctx.Shopfront;
  if (wing && !(SF.dims(vm.runInContext('(' + optionsJs + ')', ctx)).wing)) throw new Error('shell: shopBuilding is loaded but the shell resolved no wing');
  const opts = vm.runInContext('(' + optionsJs + ')', ctx);
  const loop = assertCounterClockwise('shell', (d) => SF.anchors(d, opts), SF.pivot);
  const cells = [];
  for (let k = 0; k < FACINGS; k++) {
    const px = bytesOf(SF.render(dirForCell(k), opts));
    if (px.length !== SF.W * SF.H * 4) throw new Error(`shell cell ${k} came back ${px.length} bytes`);
    cells.push(px);
  }
  const crop = unionCrop(cells, SF.W, SF.H), grid = chooseGrid(crop.cw, crop.ch, FACINGS, CAP);
  const sheet = pack(cells, SF.W, crop, grid);
  const dims = SF.dims(opts);
  const anchors = [];
  for (let k = 0; k < FACINGS; k++) anchors.push(SF.anchors(dirForCell(k), opts));
  return { kind: 'shell', ctx, SF, opts, optionsJs, crop, grid, sheet, loop, dims, anchors, cells,
    nativeW: SF.W, nativeH: SF.H, pivotX: SF.pivot.x - crop.x0, pivotY: SF.pivot.y - crop.y0 };
}

/** A level: ShopLevelBaker.Bake, transcribed. Options are trade, level and size only (ShopLevelBaker.OptionsLiteral). */
export function bakeLevel(trade, level, size, subs = {}) {
  const ctx = host('shopBuilding', subs), SB = ctx.ShopBuilding;
  const optionsJs = `{type:'${trade}',level:'${level}',size:${size}}`;
  const opts = vm.runInContext('(' + optionsJs + ')', ctx);
  const sh = SB.sheet(opts), W = sh.W | 0, H = sh.H | 0, pivX = sh.cx, pivY = sh.gy;
  if (W <= 0 || H <= 0) throw new Error(`${trade}/${level}: the rig reported a ${W}x${H} cell`);
  if (SB.DIRS !== FACINGS) throw new Error(`the rig carries DIRS=${SB.DIRS}`);
  for (let d = 1; d < FACINGS; d++) {
    const p = SB.anchors(d, opts).pivot;
    if (Math.abs(p.x - pivX) > 1e-9 || Math.abs(p.y - pivY) > 1e-9) throw new Error(`${trade}/${level}: the pivot moves between facings`);
  }
  const loop = assertCounterClockwise(`${trade}/${level}`, (d) => SB.anchors(d, opts), { x: pivX, y: pivY });
  const cells = [];
  for (let k = 0; k < FACINGS; k++) {
    const px = bytesOf(SB.render(dirForCell(k), opts).rgba);
    if (px.length !== W * H * 4) throw new Error(`${trade}/${level} cell ${k}: ${px.length} bytes, expected ${W * H * 4}`);
    cells.push(px);
  }
  const crop = unionCrop(cells, W, H), grid = chooseGrid(crop.cw, crop.ch, FACINGS, CAP);
  const sheet = pack(cells, W, crop, grid);
  if (sheet.w > CAP || sheet.h > CAP) throw new Error(`${trade}/${level} packs to ${sheet.w}x${sheet.h}, past ${CAP}`);
  const dims = SB.dims(opts);
  const anchors = [];
  for (let k = 0; k < FACINGS; k++) anchors.push(SB.anchors(dirForCell(k), opts));
  return { kind: 'level', ctx, SB, opts, optionsJs, trade, level, size, crop, grid, sheet, loop, dims, anchors, cells,
    nativeW: W, nativeH: H, pivotX: pivX - crop.x0, pivotY: pivY - crop.y0 };
}

// ---- PNG and the proof --------------------------------------------------------------------------------------------
function loadSheet(rel) {
  const buf = fs.readFileSync(path.join(REPO, rel));
  if (buf.length < 200 && buf.toString('utf8').startsWith('version https://git-lfs')) throw new Error(`${rel} is an LFS pointer; git lfs pull --include="${rel}"`);
  return decodePng(buf);
}

function compare(label, sheet, rel) {
  const ref = loadSheet(rel);
  if (ref.width !== sheet.w || ref.height !== sheet.h) { console.log(`  ${label}: ${sheet.w}x${sheet.h} baked, ${ref.width}x${ref.height} committed`); return 1; }
  let diff = 0;
  for (let i = 0; i < sheet.w * sheet.h * 4; i++) if (sheet.data[i] !== ref.rgba[i]) diff++;
  console.log(`  ${label}: ${diff === 0 ? 'identical' : diff + ' bytes differ'} (${sheet.w}x${sheet.h})`);
  return diff;
}

export async function prove() {
  console.log('proof: re-bake every committed shop shell and level from the rigs as committed');
  const c = JSON.parse(read(`${SHOPS}/shops.contract.json`));
  let bad = 0;
  for (const s of c.shells) bad += compare(`shell ${s.key}`, bakeShell(s.optionsJs).sheet, `${SHOPS}/${s.sheet}`);
  for (const l of c.levels) {
    const r = bakeLevel(l.trade, l.level, l.size);
    if (r.optionsJs.replace(/size:[\d.]+/, '') !== l.optionsJs.replace(/size:[\d.]+/, '')) throw new Error(`${l.key}: options ${r.optionsJs} vs ${l.optionsJs}`);
    bad += compare(`level ${l.key}/${l.level}`, r.sheet, `${SHOPS}/${l.sheet}`);
  }
  if (bad) { console.error('proof FAILED: nothing written'); process.exit(1); }
  return c;
}

// ---- checks on the art -------------------------------------------------------------------------------------------
/** Texels with no same-colour neighbour in any of eight directions inside their cell (main's "no dots" measure), and
 *  texels whose only same-colour neighbours are diagonal (stepped lines, allowed). */
export function dots(sheet, cw, ch) {
  const { data, w, h } = sheet; let lone = 0, step = 0;
  const same = (a, b) => data[a] === data[b] && data[a + 1] === data[b + 1] && data[a + 2] === data[b + 2] && data[b + 3] === 255;
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) {
    const i = (y * w + x) * 4; if (data[i + 3] !== 255) continue;
    const cx = x % cw, cy = y % ch; let orth = false, diag = false;
    for (let dy = -1; dy <= 1; dy++) for (let dx = -1; dx <= 1; dx++) {
      if (!dx && !dy) continue; const nx = cx + dx, ny = cy + dy;
      if (nx < 0 || ny < 0 || nx >= cw || ny >= ch) continue;
      if (same(i, ((y + dy) * w + x + dx) * 4)) { if (dx && dy) diag = true; else orth = true; }
    }
    if (!orth && !diag) lone++; else if (!orth) step++;
  }
  return { lone, step };
}

/** Distinct opaque colours of a sheet. */
function colours(sheet) {
  const set = new Set(), d = sheet.data;
  for (let i = 0; i < d.length; i += 4) if (d[i + 3]) set.add((d[i] << 16) | (d[i + 1] << 8) | d[i + 2]);
  return set.size;
}

// ---- the name board and its lamps on the new front -----------------------------------------------------------------
// The board (THE DORY & LANTERN, 113 x 13 px, drawn in 1663 as TavernFront_Sign.png) goes ON the street wall, centred
// over the door, its bottom BOARD_Z over grade: four rows clear of the door's head trim (door head fH + 2.24 = 2.74 m) and of the bay's glass head
// (2.80 m), with the two gooseneck lamps over its ends and the upper sash sills (storeyZ + 1.0 = 4.94 m) well above.
const BOARD_Z = 3.15, BOARD_W = 113, BOARD_H = 13;
const LAMP_DX = 1.71875, LAMP_DY = 0.375;     // 1663's lamp offsets from the board's bottom centre, metres
const r4 = (v) => Math.round(v * 1e4) / 1e4;
const rect4 = (q) => (q ? Object.fromEntries(Object.entries(q).map(([k, v]) => [k, r4(v)])) : null);
export function boardPlacement(shell, cell) {
  const SF = shell.SF, b = SF.dims(shell.opts), dir = dirForCell(cell);
  const doorX = -b.Wd * 0.24;                  // the rig's narrow storefront: door at -0.24 Wd (shopfrontRig storefront())
  const p = SF.project(dir, [doorX, b.Ln / 2 + 0.02, BOARD_Z]);
  const q = SF.project(dir, [doorX - 1.766, b.Ln / 2 + 0.02, BOARD_Z]), q2 = SF.project(dir, [doorX + 1.766, b.Ln / 2 + 0.02, BOARD_Z]);
  return {
    cell, dir, faceOn: Math.abs(q.y - q2.y) < 0.5,
    boardPx: { x: r4(p.x - shell.crop.x0), y: r4(p.y - shell.crop.y0) },
    offset: [r4((p.x - SF.pivot.x) / 32), r4((SF.pivot.y - p.y) / 32)],
    lampLeft: [r4((p.x - SF.pivot.x) / 32 - LAMP_DX), r4((SF.pivot.y - p.y) / 32 + LAMP_DY)],
    lampRight: [r4((p.x - SF.pivot.x) / 32 + LAMP_DX), r4((SF.pivot.y - p.y) / 32 + LAMP_DY)],
  };
}

// ---- pieces the level sheets leave to the game -------------------------------------------------------------------------
// The kit has no bed, and a bed is a working piece in this game (sleep is the save: World/InteriorBed.cs), so it must be
// a separate sprite either way. Main already has one, and a dresser; both go in the keeper's bedroom on the free floor
// the kit's own bedroom slots leave (larder on the west wall at x -3.5, bench on the back wall at x 0, crates at
// (2, -2.7), rug in the middle; footprints from ShopInterior's item table). Metres from the footprint centre, +Y toward the street; the bedroom is x -3.84..3.84,
// y -5.09..-1.82. The bar room and snug pieces of 1688 and 1663 are listed by name: where they go is the room layout's.
export const TO_PLACE = [
  { piece: 'InteriorProp_bed.png (main, Sprites/Interiors/Props, Interiors.json "bed")', level: 'upper', room: 'bedroom', x: -1.9, y: -4.065,
    footprint: [1.5, 2.05], note: 'double bed, head against the back (-Y) wall, between the larder (x -3.84..-3.29, the kit\'s 1.0 x 0.55 m foot) and the bench (x -0.8..0.8, 1.6 x 0.4 m): 0.64 m and 0.35 m clear; the keeper\'s bed, and the player\'s once the flat is theirs: wire it as an InteriorBed' },
  { piece: 'InteriorProp_dresser.png (main, Interiors.json "dresser")', level: 'upper', room: 'bedroom', x: 1.9, y: -4.8, note: 'back against the back wall, east of the bench, clear of the crates in front of it' },
  { piece: 'prop.tavern_* from draft 1688 (dartboard, clock, chalkboard, pub tables and stools, high-tops, booth)', level: 'ground', room: 'barroom / snug',
    note: 'the evening furniture (Lantern Night: darts, cards, a story told): on the bar room\'s free floor and walls and in the snug, clear of bakedIn' },
  { piece: 'InteriorProp_barStool.png, InteriorProp_roundTable.png from draft 1663', level: 'ground', room: 'barroom', note: 'bar-height stools along the counter, where the kit draws low stools; round tables on the free floor' },
  { piece: "draft 1688's flat pieces (wardrobe, bookshelf, desk, coat stand, wood box, pictures, lamps)", level: 'upper', room: 'flat / bedroom', note: 'the keeper\'s own things: the flat is lived in' },
];

// ---- writing ---------------------------------------------------------------------------------------------------------
const f32 = (v) => Math.fround(v);
function entry(r, file, pngBytes) {
  const shell = r.kind === 'shell';
  const e = {
    key: BUILD.key, label: BUILD.label, level: shell ? '' : r.level, trade: BUILD.trade, preset: SHELL.preset, size: f32(BUILD.size),
    rig: shell ? 'shopfront' : 'shopBuilding', rigScript: shell ? RIGS.shopfront.file : RIGS.shopBuilding.file,
    rigGlobal: shell ? 'Shopfront' : 'ShopBuilding', sheet: file, optionsJs: r.optionsJs, facings: FACINGS,
    cols: r.grid.cols, rows: r.grid.rows, cellW: r.crop.cw, cellH: r.crop.ch, nativeCellW: r.nativeW, nativeCellH: r.nativeH,
    cropX: r.crop.x0, cropY: r.crop.y0, pivotX: f32(r.pivotX), pivotY: f32(r.pivotY),
    unityPivotX: f32(f32(r.pivotX) / r.crop.cw), unityPivotY: f32((r.crop.ch - f32(r.pivotY)) / r.crop.ch),
    sheetW: r.sheet.w, sheetH: r.sheet.h,
    footprintWidthMetres: f32(r.dims.Wd), footprintLengthMetres: f32(r.dims.Ln), levelZ: f32(shell ? 0 : r.dims.levelZ),
    convention: 'CounterClockwise',
    doorX: r.anchors.map((a) => f32(a.door.x - r.crop.x0)), doorY: r.anchors.map((a) => f32(a.door.y - r.crop.y0)),
    backDoorX: shell ? [] : r.anchors.map((a) => (a.backDoor ? f32(a.backDoor.x - r.crop.x0) : 'NaN')),
    backDoorY: shell ? [] : r.anchors.map((a) => (a.backDoor ? f32(a.backDoor.y - r.crop.y0) : 'NaN')),
    pngBytes, runtimeBytesRgba32: r.sheet.w * r.sheet.h * 4,
    cropSaving: f32(1 - (r.sheet.w * r.sheet.h) / (shell ? r.grid.cols * r.nativeW * r.grid.rows * r.nativeH : r.nativeW * r.nativeH * FACINGS)),
  };
  return e;
}

function writePng(name, s) {
  const buf = encodePng(s.data, s.w, s.h);
  fs.writeFileSync(path.join(OUT, name), buf);
  return buf.length;
}

async function main() {
  if (process.argv.includes('--prove')) await prove();
  fs.mkdirSync(OUT, { recursive: true });
  const report = {};

  console.log('the shell (shopfront rig; shopBuilding loaded so the shell grows the plan\'s kitchen wing)');
  const sh = bakeShell(SHELL.optionsJs, { wing: true });
  const SF = sh.SF, b = SF.dims(sh.opts);
  for (const [k, list] of [['body', Object.keys(SF.BODY)], ['roof', SF.ROOFS]]) if (!list.includes(sh.opts[k])) throw new Error(`shell: ${k} '${sh.opts[k]}' is not a rig key`);
  const shellFile = `Shopfront_${BUILD.key}.png`, shellBytes = writePng(shellFile, sh.sheet), shellDots = dots(sh.sheet, sh.crop.cw, sh.crop.ch);
  console.log(`  ${shellFile} ${sh.sheet.w}x${sh.sheet.h}, cell ${sh.crop.cw}x${sh.crop.ch}, ${sh.grid.cols}x${sh.grid.rows}, pivot (${sh.pivotX},${sh.pivotY}), ` +
    `${b.Wd} x ${b.Ln} m, eave ${b.wallH} m, ridge ${b.ridgeZ} m, wing ${b.wing.width} x ${b.wing.depth} m; ${shellDots.lone} lone texels, ${shellDots.step} on stepped lines, ${colours(sh.sheet)} colours`);

  console.log('the levels (shopBuilding rig, ShopLevelBaker options)');
  const ground = bakeLevel(BUILD.trade, 'ground', BUILD.size);
  const groundSplit = bakeLevel(BUILD.trade, 'ground', BUILD.size, { shopBuilding: UPPER_SPLIT });
  if (Buffer.compare(ground.sheet.data, groundSplit.sheet.data) !== 0) throw new Error('the upper split changed the ground level');
  const upper = bakeLevel(BUILD.trade, 'upper', BUILD.size, { shopBuilding: UPPER_SPLIT });
  const upperKit = bakeLevel(BUILD.trade, 'upper', BUILD.size);
  const levels = [ground, upper], levelFiles = [], levelBytes = [], levelDots = [];
  for (const r of levels) {
    const file = `ShopLevel_${BUILD.key}_${r.level}.png`; levelFiles.push(file); levelBytes.push(writePng(file, r.sheet));
    const d = dots(r.sheet, r.crop.cw, r.crop.ch); levelDots.push(d);
    console.log(`  ${file} ${r.sheet.w}x${r.sheet.h}, cell ${r.crop.cw}x${r.crop.ch}, ${r.grid.cols}x${r.grid.rows}, pivot (${r.pivotX},${r.pivotY}), ` +
      `levelZ ${r.dims.levelZ}; rooms ${r.dims.rooms.map((m) => `${m.id} ${m.cells[0] / 2}x${m.cells[1] / 2} m`).join(', ')}; ${d.lone} lone texels, ${d.step} on stepped lines, ${colours(r.sheet)} colours`);
  }
  const ukd = dots(upperKit.sheet, upperKit.crop.cw, upperKit.crop.ch);
  console.log(`  (the kit's own one-room flat, not written: ${upperKit.sheet.w}x${upperKit.sheet.h}, ${ukd.lone} lone texels)`);

  // the registration the kit promises: the shell and its levels stand on one footprint, one pivot
  for (const r of levels) if (r.dims.Wd !== b.Wd || r.dims.Ln !== b.Ln) throw new Error(`${r.level}: ${r.dims.Wd}x${r.dims.Ln} m under a ${b.Wd}x${b.Ln} m shell`);
  if (JSON.stringify(ground.dims.wing) !== JSON.stringify(b.wing)) throw new Error('the shell\'s wing is not the plan\'s');
  if (Math.abs(upper.dims.levelZ - b.storeyZ) > 1e-9) throw new Error(`upper levelZ ${upper.dims.levelZ} vs shell storeyZ ${b.storeyZ}`);

  const contract = {
    note: 'The Dory & Lantern\'s three entries in shops.contract.json\'s own shape (ShopKit.Entry), to merge into "shells" and "levels" when the build joins ShopKit.ShopSet. Written by docs/art/dory-and-lantern/bake_dory_and_lantern.mjs, not by ShopBakeMenu; pngBytes are this script\'s PNG encoder\'s, not Unity\'s. NaN in backDoor = the plan has no back door at that level.',
    ppu: 32, facings: FACINGS, importSizeCap: CAP,
    shells: [entry(sh, shellFile, shellBytes)],
    levels: levels.map((r, i) => entry(r, levelFiles[i], levelBytes[i])),
  };
  fs.writeFileSync(path.join(OUT, `${BUILD.key}.contract.json`), JSON.stringify(contract, null, 2).replace(/"NaN"/g, 'NaN') + '\n');

  // the shell's own sidecar, in Shopfront_<key>.json's shape, plus what this build adds
  const place = boardPlacement(sh, 4);
  if (!place.faceOn) throw new Error('cell 4 is not the face-on street view');
  const side = {
    sheet: shellFile, rig: 'shopfront', build: BUILD.key, facings: FACINGS, cols: sh.grid.cols, rows: sh.grid.rows, cellW: sh.crop.cw, cellH: sh.crop.ch,
    pivotNote: "cell px from the cell's TOP-LEFT; Unity wants (x/cellW, (cellH-y)/cellH)", pivotX: sh.pivotX, pivotY: sh.pivotY,
    nativeCellW: sh.nativeW, nativeCellH: sh.nativeH, cropX: sh.crop.x0, cropY: sh.crop.y0, convention: 'CounterClockwise',
    conventionNote: 'the catalogue\'s declared convention, checked at bake time from the door\'s turn about the pivot; cell i depicts +45*i',
    footprintWd: b.Wd, footprintLn: b.Ln, stackKey: 'stacks',
    anchors: sh.anchors.map((a, k) => ({ cell: k, door: { x: r4(a.door.x - sh.crop.x0), y: r4(a.door.y - sh.crop.y0) },
      ridge: { x: r4(a.ridge.x - sh.crop.x0), y: r4(a.ridge.y - sh.crop.y0) },
      stacks: a.stacks.map((s) => ({ x: r4(s.x - sh.crop.x0), y: r4(s.y - sh.crop.y0) })),
      serviceDoor: a.wing ? { x: r4(a.wing.serviceDoor.x - sh.crop.x0), y: r4(a.wing.serviceDoor.y - sh.crop.y0) } : null })),
    optionsJs: SHELL.optionsJs,
    massing: { eaveMetres: b.wallH, ridgeMetres: b.ridgeZ, shopFloorMetres: b.fH, upperFloorMetres: b.storeyZ, roof: `${b.shape}, pitch ${b.pitch}`,
      wing: b.wing, note: 'two storeys over an 8 x 10.5 m footprint (the bar room and snug below, the keeper\'s flat above), a single-storey kitchen wing behind under its own lower gable; the wing comes from ShopBuilding.wingOf, the plan\'s own numbers, so the ground level stands inside this shell' },
    nightNote: 'no night channel: the shop kit\'s light-channel helper reads a rig\'s lights(), which shopfrontRig does not publish, and no committed shop shell carries one. The game lights the board\'s two lamps from the data below.',
    era: 'rustic', eraNote: 'an old St Peters building: a painted board lit by two warm lamps; no neon, backlit box, LED or metal halide (round 7)',
    board: { sprite: 'TavernFront_Sign.png (docs/art/st-peters-tavern/out, draft 1663)', w: BOARD_W, h: BOARD_H, text: 'THE DORY & LANTERN', pivot: 'bottom centre (0.5, 0)',
      bottomMetresOverGrade: BOARD_Z, centredOver: 'the door', cell: place.cell, boardPx: place.boardPx, offset: place.offset,
      note: 'StoreFrontDef offsets in metres from the building\'s ground point (the shell\'s pivot), for cell 4, the face-on street view the village shows. The board is drawn face-on, so the diagonal cells (3, 5) need a board drawn for them if the building is ever placed at one.' },
    lamps: [
      { piece: 'front.sign_lamp_left', sprite: 'StoreFront_LampLeft.png (Sprites/Buildings/Shops/StoreFront)', offset: place.lampLeft, kind: 'incandescent', type: 'gooseneck shop lamp', colour: '#ffd694', litBy: 'dusk to closing' },
      { piece: 'front.sign_lamp_right', sprite: 'StoreFront_LampRight.png (Sprites/Buildings/Shops/StoreFront)', offset: place.lampRight, kind: 'incandescent', type: 'gooseneck shop lamp', colour: '#ffd694', litBy: 'dusk to closing' },
    ],
    litSigns: [], stringLights: [],
    flatTonesNote: 'the shop rigs draw flat stepped tones (main d92b2fa9); nothing is merged after them. loneTexels = texels with no same-colour neighbour in eight directions; stepTexels = those whose only same-colour neighbours are diagonal',
    loneTexels: shellDots.lone, stepTexels: shellDots.step,
  };
  fs.writeFileSync(path.join(OUT, `Shopfront_${BUILD.key}.json`), JSON.stringify(side, null, 2) + '\n');
  console.log(`  Shopfront_${BUILD.key}.json  board at cell 4 offset (${place.offset}), lamps (${place.lampLeft}) (${place.lampRight})`);

  const levelSide = {
    note: 'Per level: what is on it and how it meets the other. Cell px from the cell TOP-LEFT. Rooms in metres (0.5 m cells).',
    levels: levels.map((r, i) => ({ sheet: levelFiles[i], level: r.level, optionsJs: r.optionsJs, levelZ: r.dims.levelZ,
      rooms: r.dims.rooms.map((m) => ({ id: m.id, kind: m.kind, label: m.label, block: m.block, metres: [m.cells[0] / 2, m.cells[1] / 2], ceilZ: m.ceilZ })),
      clear: Object.fromEntries(r.dims.rooms.map((m) => [m.id, m.clear])),
      stairAnchor: (({ rise, well, clear }) => ({ rise, well: rect4(well), clear: rect4(clear) }))(r.anchors[0].stair || {}),
      bakedIn: r.anchors[0].fixtures.map((f) => ({ k: f.k, room: f.room, x: r4(f.x), y: r4(f.y), rot: f.rot, builtin: f.builtin })),
      loneTexels: levelDots[i].lone, stepTexels: levelDots[i].step })),
    bakedInNote: 'bakedIn = the furniture the kit draws into the level sheet (its own slot layout for each room kind), x/y metres from the footprint centre, +Y toward the street door. The game cannot move or use these; anything the player uses is a separate piece placed over the sheet (toPlace).',
    toPlace: TO_PLACE,
    upperSplit: { substitution: UPPER_SPLIT.map(([from, to, why]) => ({ from, to, why })),
      note: 'shopBuildingRig.js as committed draws one open room upstairs. The bake applies this one substitution to the tavern\'s plan line; the ground level bakes byte for byte the same with and without it (checked every run).' },
  };
  fs.writeFileSync(path.join(OUT, `ShopLevels_${BUILD.key}.json`), JSON.stringify(levelSide, null, 2) + '\n');
  console.log(`  ShopLevels_${BUILD.key}.json  ${BUILD.key}.contract.json`);
  return { sh, ground, upper, upperKit, place };
}

const isMain = process.argv[1] && path.resolve(process.argv[1]) === fileURLToPath(import.meta.url);
if (isMain) { if (process.argv.includes('--prove-only')) await prove(); else await main(); }
