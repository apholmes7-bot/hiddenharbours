'use strict';
/* Bakes the five Nine Mile Creek main street shop fronts and their ground floor rooms into the shop kit's file layout:

     Shopfront_<key>.png          eight facings in a grid, cell i = the building turned 45 degrees * i (the shop kit's order)
     Shopfront_<key>.json         the shell's sidecar: cell size, crop, ground-centre pivot, door / ridge / stack anchors per cell
     ShopLevel_<key>_ground.png   the ground floor room, eight facings, registered under the shell
     nmcMainStreetShops.contract.json   one entry per sheet, the same fields as the shop kit's shops.contract.json entries

   The pictures come from the shop kit's own rigs (shopfrontRig, shopBuildingRig) with the presets in nmcMainStreetShops.js, by the
   same calls the editor's shop bake makes, so the editor bake of the same presets gives the same pictures.

     node docs/art/rigs/nmc-main-street-shops-kit/bake.cjs            write the sheets, sidecars, contract and metas
     node docs/art/rigs/nmc-main-street-shops-kit/bake.cjs --check    write nothing; exit 1 if anything on disk differs */
const fs = require('fs'), path = require('path'), vm = require('vm'), crypto = require('crypto');
const ROOT = path.resolve(__dirname, '..', '..', '..', '..'), PNG = require(path.join(ROOT, 'tools/flat-tones/png.cjs'));
const KIT = 'docs/art/rigs/nmc-main-street-shops-kit', OUT = 'Assets/_Project/Art/Sprites/NineMileCreek/MainStreetShops';
const CHAIN = ['docs/art/rigs/village-return/shop-building-kit/shopInteriorRig.js', 'docs/art/rigs/building-lifecycle-kit/buildingLifecycleRig.js',
  'docs/art/rigs/interiorPropRig.js', 'docs/art/rigs/village-return/houses-kit/Art/coastalPass.js',
  'docs/art/rigs/village-return/shop-building-kit/shopfrontRig.js', 'docs/art/rigs/shop-building-kit/shopBuildingRig.js', KIT + '/nmcMainStreetShops.js'];
const PPU = 32, FACINGS = 8, CAP = 4096 /* the shop kit's import cap */, PAD = 1 /* the shop kit's margin round the union of the eight facings */;
const CHECK = process.argv.includes('--check');

function host() { const ctx = { console }; ctx.globalThis = ctx; vm.createContext(ctx);
  for (const f of CHAIN) vm.runInContext(fs.readFileSync(path.join(ROOT, f), 'utf8'), ctx, { filename: f }); return ctx; }
const lfSha = (f) => crypto.createHash('sha256').update(fs.readFileSync(path.join(ROOT, f), 'utf8').replace(/\r\n/g, '\n')).digest('hex');
const dirOf = (cell) => (FACINGS - cell) % FACINGS;   // the shop kit's cell order: cell i shows the building turned +45 degrees * i

/* the eight facings cropped to one cell: the union of their pixels plus PAD, kept symmetric about the pivot's x */
function sheet(frames, W, H, px, py) {
  let x0 = W, y0 = H, x1 = -1, y1 = -1;
  for (const im of frames) for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) if (im[(y * W + x) * 4 + 3]) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
  const half = Math.max(px - x0, x1 + 1 - px) + PAD, cropX = Math.round(px - half), cellW = 2 * half, cropY = y0 - PAD, cellH = y1 - y0 + 1 + 2 * PAD;
  const cols = Math.min(FACINGS, Math.floor(CAP / cellW)), rows = Math.ceil(FACINGS / cols), sw = cols * cellW, sh = rows * cellH, rgba = new Uint8ClampedArray(sw * sh * 4);
  frames.forEach((im, cell) => { const col = cell % cols, row = (cell / cols) | 0;
    for (let y = 0; y < cellH; y++) { const s = ((cropY + y) * W + cropX) * 4, d = ((row * cellH + y) * sw + col * cellW) * 4; rgba.set(im.subarray(s, s + cellW * 4), d); } });
  return { cols, rows, cellW, cellH, cropX, cropY, pivotX: px - cropX, pivotY: py - cropY, sw, sh, rgba, nativeW: W, nativeH: H };
}
const f32 = (v) => Math.fround(v), r4 = (v) => Math.round(v * 1e4) / 1e4;
function entry(key, label, level, P, rig, rigScript, rigGlobal, file, optionsJs, S, dims, levelZ, door, back, bytes) {
  return { key, label, level, trade: P.type, preset: key, size: P.size, rig, rigScript, rigGlobal, sheet: file, optionsJs, facings: FACINGS, cols: S.cols, rows: S.rows, cellW: S.cellW, cellH: S.cellH,
    nativeCellW: S.nativeW, nativeCellH: S.nativeH, cropX: S.cropX, cropY: S.cropY, pivotX: S.pivotX, pivotY: S.pivotY, unityPivotX: f32(S.pivotX / S.cellW), unityPivotY: f32((S.cellH - S.pivotY) / S.cellH),
    sheetW: S.sw, sheetH: S.sh, footprintWidthMetres: dims.Wd, footprintLengthMetres: dims.Ln, levelZ, convention: 'CounterClockwise',
    doorX: door.map(p => f32(p.x)), doorY: door.map(p => f32(p.y)), backDoorX: back.map(p => f32(p.x)), backDoorY: back.map(p => f32(p.y)),
    pngBytes: bytes, runtimeBytesRgba32: S.sw * S.sh * 4, cropSaving: f32(1 - (S.cellW * S.cellH) / (S.nativeW * S.nativeH)) };
}

// ---- metas: one sliced sheet (sprites <stem>_d0.._d7, ground-centre pivot), PPU 32, point, no compression ------------------------------
const hex = (n) => crypto.randomBytes(n).toString('hex'), int64 = () => crypto.randomBytes(8).readBigInt64LE().toString();
const readOr = (f) => fs.existsSync(f) ? fs.readFileSync(f, 'utf8').replace(/\r\n/g, '\n') : null;
function sheetMeta(old, stem, S, upx, upy) {
  const all = (re) => old ? [...old.matchAll(re)].map(m => m[1]) : [], guid = old ? old.match(/^guid: ([0-9a-f]{32})/m)[1] : hex(16);
  const sid = all(/^      spriteID: ([0-9a-f]{32})/mg), iid = all(/^      internalID: (-?\d+)/mg), sheetID = old ? old.match(/^    spriteID: ([0-9a-f]{32})/m)[1] : hex(16), num = (v) => (+v).toFixed(8).replace(/0+$/, '').replace(/\.$/, '');
  const names = [...Array(FACINGS).keys()].map(i => stem + '_d' + i), ids = names.map((_, i) => iid[i] || int64()), sids = names.map((_, i) => sid[i] || hex(16));
  const plat = (target) => ['  - serializedVersion: 4', '    buildTarget: ' + target, '    maxTextureSize: ' + CAP, '    resizeAlgorithm: 0', '    textureFormat: -1', '    textureCompression: 0', '    compressionQuality: 50', '    crunchedCompression: 0',
    '    allowsAlphaSplitting: 0', '    overridden: 0', '    ignorePlatformSupport: 0', '    androidETC2FallbackOverride: 0', '    forceMaximumCompressionQuality_BC6H_BC7: 0'];
  const sprite = (n, i) => { const col = i % S.cols, row = (i / S.cols) | 0; return ['    - serializedVersion: 2', '      name: ' + n, '      rect:', '        serializedVersion: 2', '        x: ' + col * S.cellW, '        y: ' + (S.sh - (row + 1) * S.cellH),
    '        width: ' + S.cellW, '        height: ' + S.cellH, '      alignment: 9', '      pivot: {x: ' + num(upx) + ', y: ' + num(upy) + '}', '      border: {x: 0, y: 0, z: 0, w: 0}', '      customData: ', '      outline: []', '      physicsShape: []', '      tessellationDetail: 0',
    '      bones: []', '      spriteID: ' + sids[i], '      internalID: ' + ids[i], '      vertices: []', '      indices: ', '      edges: []', '      weights: []']; };
  return ['fileFormatVersion: 2', 'guid: ' + guid, 'TextureImporter:', '  internalIDToNameTable:', ...names.flatMap((n, i) => ['  - first:', '      213: ' + ids[i], '    second: ' + n]), '  externalObjects: {}', '  serializedVersion: 13', '  mipmaps:', '    mipMapMode: 0',
    '    enableMipMap: 0', '    sRGBTexture: 1', '    linearTexture: 0', '    fadeOut: 0', '    borderMipMap: 0', '    mipMapsPreserveCoverage: 0', '    alphaTestReferenceValue: 0.5', '    mipMapFadeDistanceStart: 1', '    mipMapFadeDistanceEnd: 3', '  bumpmap:',
    '    convertToNormalMap: 0', '    externalNormalMap: 0', '    heightScale: 0.25', '    normalMapFilter: 0', '    flipGreenChannel: 0', '  isReadable: 0', '  streamingMipmaps: 0', '  streamingMipmapsPriority: 0', '  vTOnly: 0', '  ignoreMipmapLimit: 0',
    '  grayScaleToAlpha: 0', '  generateCubemap: 6', '  cubemapConvolution: 0', '  seamlessCubemap: 0', '  textureFormat: 1', '  maxTextureSize: ' + CAP, '  textureSettings:', '    serializedVersion: 2', '    filterMode: 0', '    aniso: 1', '    mipBias: 0',
    '    wrapU: 1', '    wrapV: 1', '    wrapW: 1', '  nPOTScale: 0', '  lightmap: 0', '  compressionQuality: 50', '  spriteMode: 2', '  spriteExtrude: 1', '  spriteMeshType: 0', '  alignment: 9', '  spritePivot: {x: 0.5, y: 0.5}', '  spritePixelsToUnits: ' + PPU,
    '  spriteBorder: {x: 0, y: 0, z: 0, w: 0}', '  spriteGenerateFallbackPhysicsShape: 1', '  alphaUsage: 1', '  alphaIsTransparency: 1', '  spriteTessellationDetail: -1', '  textureType: 8', '  textureShape: 1', '  singleChannelComponent: 0', '  flipbookRows: 1',
    '  flipbookColumns: 1', '  maxTextureSizeSet: 0', '  compressionQualitySet: 0', '  textureFormatSet: 0', '  ignorePngGamma: 0', '  applyGammaDecoding: 0', '  swizzle: 50462976', '  cookieLightType: 0', '  platformSettings:',
    ...plat('DefaultTexturePlatform'), ...plat('Standalone'), ...plat('iOS'), '  spriteSheet:', '    serializedVersion: 2', '    sprites:', ...names.flatMap(sprite), '    outline: []', '    customData: ', '    physicsShape: []', '    bones: []', '    spriteID: ' + sheetID,
    '    internalID: 0', '    vertices: []', '    indices: ', '    edges: []', '    weights: []', '    secondaryTextures: []', '    spriteCustomMetadata:', '      entries: []', '    nameFileIdTable:', ...names.map((n, i) => '      ' + n + ': ' + ids[i]), '  mipmapLimitGroupName: ',
    '  pSDRemoveMatte: 0', '  userData: ', '  assetBundleName: ', '  assetBundleVariant: ', ''].join('\n');
}
const textMeta = (old) => old || ['fileFormatVersion: 2', 'guid: ' + hex(16), 'TextScriptImporter:', '  externalObjects: {}', '  userData: ', '  assetBundleName: ', '  assetBundleVariant: ', ''].join('\n');
const folderMeta = (old) => old || ['fileFormatVersion: 2', 'guid: ' + hex(16), 'folderAsset: yes', 'DefaultImporter:', '  externalObjects: {}', '  userData: ', '  assetBundleName: ', '  assetBundleVariant: ', ''].join('\n');

function build() {
  const ctx = host(), SF = ctx.Shopfront, N = ctx.NmcMainStreetShops, files = {}, shells = [], levels = [], run = (js) => vm.runInContext(js, ctx);
  for (const key of N.ORDER) { const P = N.PRESETS[key], label = N.LABELS[key];
    { const optionsJs = `Object.assign({},Shopfront.PRESETS['${key}'])`, frames = [], anchors = [];
      for (let cell = 0; cell < FACINGS; cell++) { frames.push(run(`Shopfront.render(${dirOf(cell)},${optionsJs})`)); anchors.push(run(`Shopfront.anchors(${dirOf(cell)},${optionsJs})`)); }
      const S = sheet(frames, SF.W, SF.H, SF.pivot.x, SF.pivot.y), dims = run(`Shopfront.dims(${optionsJs})`), file = `Shopfront_${key}.png`, bytes = PNG.encode(S.sw, S.sh, S.rgba), rel = (p) => ({ x: r4(p.x - S.cropX), y: r4(p.y - S.cropY) });
      files[file] = { bytes, meta: (old) => sheetMeta(old, `Shopfront_${key}`, S, S.pivotX / S.cellW, (S.cellH - S.pivotY) / S.cellH) };
      files[`Shopfront_${key}.json`] = { text: JSON.stringify({ sheet: file, rig: 'shopfront', build: key, facings: FACINGS, cols: S.cols, rows: S.rows, cellW: S.cellW, cellH: S.cellH,
        pivotNote: "cell px from the cell's TOP-LEFT; Unity wants (x/cellW, (cellH-y)/cellH)", pivotX: S.pivotX, pivotY: S.pivotY, nativeCellW: S.nativeW, nativeCellH: S.nativeH, cropX: S.cropX, cropY: S.cropY,
        convention: 'CounterClockwise', conventionNote: 'cell i depicts the building turned +45*i degrees, the shop kit\'s order', footprintWd: dims.Wd, footprintLn: dims.Ln, wallH: dims.wallH, floorH: dims.fH, upperFloorZ: r4(dims.storeyZ), ridgeZ: r4(dims.ridgeZ), stackKey: 'stacks',
        anchors: anchors.map((a, cell) => ({ cell, door: rel(a.door), sign: a.sign ? rel(a.sign) : null, ridge: rel(a.ridge), stacks: (a.stacks || []).map(rel) })) }, null, 2) + '\n' };
      shells.push(entry(key, label, '', P, 'shopfront', CHAIN[4], 'Shopfront', file, optionsJs, S, dims, 0, anchors.map(a => rel(a.door)), [], bytes.length)); }
    { const optionsJs = `{type:'${P.type}',level:'ground',size:${P.size}}`, rs = []; for (let cell = 0; cell < FACINGS; cell++) rs.push(run(`ShopBuilding.render(${dirOf(cell)},${optionsJs})`));
      const S = sheet(rs.map(r => r.rgba), rs[0].W, rs[0].H, rs[0].pivot.x, rs[0].pivot.y), dims = run(`ShopBuilding.dims(${optionsJs})`), file = `ShopLevel_${key}_ground.png`, bytes = PNG.encode(S.sw, S.sh, S.rgba);
      // the street door and the back door: the middle of each gable on the floor, as the shop kit records them for a level
      const se = Math.sin(SF.defaultElev * Math.PI / 180), half = dims.Ln / 2 * PPU, gable = (sgn) => [...Array(FACINGS).keys()].map(cell => { const th = cell * Math.PI / 4; return { x: S.pivotX + sgn * half * Math.sin(th), y: S.pivotY - sgn * half * Math.cos(th) * se }; });
      files[file] = { bytes, meta: (old) => sheetMeta(old, `ShopLevel_${key}_ground`, S, S.pivotX / S.cellW, (S.cellH - S.pivotY) / S.cellH) };
      levels.push(entry(key, label, 'ground', P, 'shopBuilding', CHAIN[5], 'ShopBuilding', file, optionsJs, S, dims, dims.levelZ, gable(1), gable(-1), bytes.length)); }
  }
  files['nmcMainStreetShops.contract.json'] = { text: JSON.stringify({ note: 'GENERATED by docs/art/rigs/nmc-main-street-shops-kit/bake.cjs. Do not hand-edit: re-bake. The entries carry the same fields as the shop kit\'s shops.contract.json so they can be read by the same code.',
    writtenBy: 'nmc-main-street-shops-kit/bake.cjs', ppu: PPU, facings: FACINGS, shellFacingOffset: 0, importSizeCap: CAP, kitVersion: N.VERSION, street: N.ORDER,
    sources: CHAIN.map(f => ({ path: f, sha256Lf: lfSha(f) })), shells, levels }, null, 4) + '\n' };
  return files;
}
function main() {
  const files = build(), dir = path.join(ROOT, OUT); let differ = 0;
  if (!CHECK) { fs.mkdirSync(dir, { recursive: true }); fs.writeFileSync(dir + '.meta', folderMeta(readOr(dir + '.meta'))); }
  for (const [name, f] of Object.entries(files)) { const file = path.join(dir, name), now = f.bytes || Buffer.from(f.text, 'utf8'), old = fs.existsSync(file) ? fs.readFileSync(file) : null, same = old && Buffer.compare(old, now) === 0;
    if (CHECK) { if (!same) { differ++; console.log('DIFFERS ' + name); } continue; }
    fs.writeFileSync(file, now); fs.writeFileSync(file + '.meta', f.meta ? f.meta(readOr(file + '.meta')) : textMeta(readOr(file + '.meta'))); console.log((same ? 'same  ' : 'WROTE ') + name + ' ' + now.length + ' bytes'); }
  console.log(Object.keys(files).length + ' files' + (CHECK ? ', ' + differ + ' differ' : ''));
  if (CHECK && differ) process.exit(1);
}
if (require.main === module) main();
module.exports = { build, host, CHAIN, OUT, KIT, ROOT, FACINGS, dirOf };
