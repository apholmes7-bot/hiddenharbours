'use strict';
/* bake.cjs: the sprites of the three Nine Mile Creek trades kits (the vehicle dealer, the industrial vehicle yard, the gym).
     node docs/art/rigs/nmc-trades-kit/bake.cjs            writes into Assets/ (PNGs, .meta files, sidecars, contracts)
     node docs/art/rigs/nmc-trades-kit/bake.cjs <outDir>   writes the PNGs and JSON into one scratch folder, no metas
   Node 18+, built-ins only. No Unity, no browser. Renders through the fish plant kit's rasteriser and CoastalPass.light, with this
   kit's own pass over it (tradeLight.js: no gooseneck shadows, finer shadow maps, a flat-tone clean-up), under
   the sky every Nine Mile Creek sheet uses (WeatherSky.at({ time: 14, cloud: 0.1, wind: 0.3 })), unlit (o.lit 0): night glow is
   the game's lamp rule plus the SceneLights listed in each sidecar.

   Two layouts, both the project's own:
   - BUILDINGS (the showroom, the steel shed, the gym hall): as nmc-buildings-bake/bake.cjs writes the fish plant and the hall.
     One facing (dir 4). <Name>_exterior.png (roof on), <Name>_cutaway.png (roof off, walls cut at 1.1 m), <Name>.json.
     Each sprite's pivot is the building's centre on the ground.
   - PIECES (everything else): as the set pieces kits' sheets (nmcSetPieces.contract.json, SetPieceSheetSlicer): one sheet per
     piece, eight facings, cell i depicts rig dir (8 - i) % 8, every cell the size of the largest cropped frame, each frame at its
     cell's top-left with its OWN pivot (the piece's ground point), 8 x 1 or 4 x 2 under the 4096 import cap. A ground piece
     (bake.facings [4]) is one cell. The kit's <kit>.contract.json lists every cell's crop and pivot.
   A .meta beside each PNG is written once (fresh GUID and sprite ids) and on a re-bake only its rects and pivots change. */
const fs = require('fs'), path = require('path'), vm = require('vm'), zlib = require('zlib'), crypto = require('crypto');
const HERE = __dirname, RIGS = path.resolve(HERE, '..'), ROOT = path.resolve(RIGS, '../../..');
const SKY = { time: 14, cloud: 0.1, wind: 0.3 }, CAP = 4096;

const KITS = [
  { global: 'NmcVehicleDealer', file: 'nmcVehicleDealer.js', folder: 'Dealer', contract: 'nmcVehicleDealer.contract.json',
    buildings: [{ key: 'vehicleDealer', name: 'NmcVehicleDealer', door: 'door' }],
    pieces: [['dealerLot'], ['dealerPoleSign'], ['dealerLotLight'], ['dealerLotString'], ['dealerSalesDesk'], ['dealerKeyBoard'], ['dealerBrochureRack']] },
  { global: 'NmcIndustrialYard', file: 'nmcIndustrialYard.js', folder: 'IndustrialYard', contract: 'nmcIndustrialYard.contract.json',
    buildings: [{ key: 'industrialShed', name: 'NmcIndustrialShed', door: 'door' }],
    pieces: [['industrialLift'], ['industrialPartsRack'], ['industrialTyreStack'], ['industrialFuelTank'], ['industrialFenceRun'], ['industrialFenceGate']],
    // vehicles are reference pictures and dimensions only (the 12-05 vehicle ruling): never written into Assets/
    references: [['industrialForklift'], ['industrialTractor'], ['industrialLoaderTractor', 'bucket', { tool: 'bucket' }], ['industrialLoaderTractor', 'forks', { tool: 'forks' }]] },
  { global: 'NmcGym', file: 'nmcGym.js', folder: 'Gym', contract: 'nmcGym.contract.json',
    buildings: [{ key: 'gymHall', name: 'NmcGymHall', door: 'door' }],
    pieces: [['gymDumbbellRack'], ['gymBarbell'], ['gymPlateTree'], ['gymBench'], ['gymBenchPress'], ['gymSquatRack'], ['gymRowingMachine'], ['gymExerciseBike'],
      ['gymHeavyBag'], ['gymMats'], ['gymWallMirror'], ['gymLockers'], ['gymShowerStalls'], ['gymTreadmill'], ['gymPullUpBar'], ['gymGripTrainer'], ['gymSkippingRope']] },
];

function load(only) {
  const ctx = vm.createContext({ console });
  const files = ['nmc-set-pieces-kit/lib/weatherSky.js', 'nmc-set-pieces-kit/lib/coastalPass.js', 'nmc-fish-plant-kit/nmcFishPlant.js', 'nmc-trades-kit/tradeParts.js', 'nmc-trades-kit/tradeLight.js'];
  for (const k of KITS) if (!only || only.includes(k.global)) files.push('nmc-trades-kit/' + k.file);
  for (const f of files) vm.runInContext(fs.readFileSync(path.join(RIGS, f), 'utf8'), ctx, { filename: path.basename(f) });
  for (const k of KITS) if (ctx[k.global]) ctx[k.global].install(ctx.NmcFishPlant, ctx.NmcTradeParts);
  return ctx;
}

// ---- PNG (the buildings bake's writer, verbatim)
const crcT = (() => { const t = new Int32Array(256); for (let n = 0; n < 256; n++) { let c = n; for (let k = 0; k < 8; k++) c = c & 1 ? 0xedb88320 ^ (c >>> 1) : c >>> 1; t[n] = c; } return t; })();
const crc = (b) => { let c = -1; for (let i = 0; i < b.length; i++) c = crcT[(c ^ b[i]) & 255] ^ (c >>> 8); return (c ^ -1) >>> 0; };
const chunk = (type, data) => { const len = Buffer.alloc(4); len.writeUInt32BE(data.length); const td = Buffer.concat([Buffer.from(type), data]), c = Buffer.alloc(4); c.writeUInt32BE(crc(td)); return Buffer.concat([len, td, c]); };
function png(w, h, rgba) { const src = Buffer.from(rgba.buffer, rgba.byteOffset, rgba.byteLength), raw = Buffer.alloc((w * 4 + 1) * h);
  for (let y = 0; y < h; y++) src.copy(raw, y * (w * 4 + 1) + 1, y * w * 4, (y + 1) * w * 4);
  const head = Buffer.alloc(13); head.writeUInt32BE(w); head.writeUInt32BE(h, 4); head[8] = 8; head[9] = 6;
  return Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', head), chunk('IDAT', zlib.deflateSync(raw, { level: 9 })), chunk('IEND', Buffer.alloc(0))]); }

// ---- metas: spriteMode 2 (multiple), PPU 32, point filter, no compression, no mips; one sprite per cell, each its own pivot
const hex = (n) => crypto.randomBytes(n).toString('hex');
const int64 = () => crypto.randomBytes(8).readBigInt64LE().toString();
const num = (v) => (+v).toFixed(8).replace(/0+$/, '').replace(/\.$/, '');
function spriteMeta(old, sprites) {
  const keep = {}; let guid = hex(16), sheetID = hex(16);
  if (old) { guid = old.match(/^guid: ([0-9a-f]{32})/m)[1]; const m = old.match(/^    spriteID: ([0-9a-f]{32})/m); if (m) sheetID = m[1];
    const re = /^      name: (\S+)[\s\S]*?^      spriteID: ([0-9a-f]{32})\n^      internalID: (-?\d+)/gm; let r; while ((r = re.exec(old))) keep[r[1]] = { spriteID: r[2], internalID: r[3] }; }
  for (const s of sprites) { const k = keep[s.name] || {}; s.spriteID = k.spriteID || hex(16); s.internalID = k.internalID || int64(); }
  const plat = (target, max) => ['  - serializedVersion: 4', '    buildTarget: ' + target, '    maxTextureSize: ' + max, '    resizeAlgorithm: 0', '    textureFormat: -1',
    '    textureCompression: 0', '    compressionQuality: 50', '    crunchedCompression: 0', '    allowsAlphaSplitting: 0', '    overridden: 0', '    ignorePlatformSupport: 0',
    '    androidETC2FallbackOverride: 0', '    forceMaximumCompressionQuality_BC6H_BC7: 0'];
  const L = ['fileFormatVersion: 2', 'guid: ' + guid, 'TextureImporter:', '  internalIDToNameTable:'];
  for (const s of sprites) L.push('  - first:', '      213: ' + s.internalID, '    second: ' + s.name);
  L.push('  externalObjects: {}', '  serializedVersion: 13', '  mipmaps:', '    mipMapMode: 0', '    enableMipMap: 0', '    sRGBTexture: 1', '    linearTexture: 0', '    fadeOut: 0',
    '    borderMipMap: 0', '    mipMapsPreserveCoverage: 0', '    alphaTestReferenceValue: 0.5', '    mipMapFadeDistanceStart: 1', '    mipMapFadeDistanceEnd: 3', '  bumpmap:',
    '    convertToNormalMap: 0', '    externalNormalMap: 0', '    heightScale: 0.25', '    normalMapFilter: 0', '    flipGreenChannel: 0', '  isReadable: 0', '  streamingMipmaps: 0',
    '  streamingMipmapsPriority: 0', '  vTOnly: 0', '  ignoreMipmapLimit: 0', '  grayScaleToAlpha: 0', '  generateCubemap: 6', '  cubemapConvolution: 0', '  seamlessCubemap: 0',
    '  textureFormat: 1', '  maxTextureSize: 4096', '  textureSettings:', '    serializedVersion: 2', '    filterMode: 0', '    aniso: 1', '    mipBias: 0', '    wrapU: 1', '    wrapV: 1',
    '    wrapW: 1', '  nPOTScale: 0', '  lightmap: 0', '  compressionQuality: 50', '  spriteMode: 2', '  spriteExtrude: 1', '  spriteMeshType: 0', '  alignment: 9',
    '  spritePivot: {x: 0.5, y: 0.5}', '  spritePixelsToUnits: 32', '  spriteBorder: {x: 0, y: 0, z: 0, w: 0}', '  spriteGenerateFallbackPhysicsShape: 1', '  alphaUsage: 1',
    '  alphaIsTransparency: 1', '  spriteTessellationDetail: -1', '  textureType: 8', '  textureShape: 1', '  singleChannelComponent: 0', '  flipbookRows: 1', '  flipbookColumns: 1',
    '  maxTextureSizeSet: 0', '  compressionQualitySet: 0', '  textureFormatSet: 0', '  ignorePngGamma: 0', '  applyGammaDecoding: 0', '  swizzle: 50462976', '  cookieLightType: 0',
    '  platformSettings:', ...plat('DefaultTexturePlatform', 4096), ...plat('Standalone', 4096), ...plat('iOS', 4096), ...plat('Android', 4096),
    '  spriteSheet:', '    serializedVersion: 2', '    sprites:');
  for (const s of sprites) L.push('    - serializedVersion: 2', '      name: ' + s.name, '      rect:', '        serializedVersion: 2', '        x: ' + s.x, '        y: ' + s.y,
    '        width: ' + s.w, '        height: ' + s.h, '      alignment: 9', '      pivot: {x: ' + num(s.pvx) + ', y: ' + num(s.pvy) + '}', '      border: {x: 0, y: 0, z: 0, w: 0}', '      customData: ',
    '      outline: []', '      physicsShape: []', '      tessellationDetail: 0', '      bones: []', '      spriteID: ' + s.spriteID, '      internalID: ' + s.internalID, '      vertices: []',
    '      indices: ', '      edges: []', '      weights: []');
  L.push('    outline: []', '    customData: ', '    physicsShape: []', '    bones: []', '    spriteID: ' + sheetID, '    internalID: 0',
    '    vertices: []', '    indices: ', '    edges: []', '    weights: []', '    secondaryTextures: []', '    spriteCustomMetadata:', '      entries: []', '    nameFileIdTable:');
  for (const s of sprites) L.push('      ' + s.name + ': ' + s.internalID);
  L.push('  mipmapLimitGroupName: ', '  pSDRemoveMatte: 0', '  userData: ', '  assetBundleName: ', '  assetBundleVariant: ', '');
  return L.join('\n');
}
const textMeta = (old) => old || ['fileFormatVersion: 2', 'guid: ' + hex(16), 'TextScriptImporter:', '  externalObjects: {}', '  userData: ', '  assetBundleName: ', '  assetBundleVariant: ', ''].join('\n');
const folderMeta = () => ['fileFormatVersion: 2', 'guid: ' + hex(16), 'folderAsset: yes', 'DefaultImporter:', '  externalObjects: {}', '  userData: ', '  assetBundleName: ', '  assetBundleVariant: ', ''].join('\n');
const readOr = (f) => fs.existsSync(f) ? fs.readFileSync(f, 'utf8').replace(/\r\n/g, '\n') : null;
const r3 = (v) => +(+v).toFixed(3);

// ---- crop a native render to its opaque pixels plus its pivot pixel
function crop(r) { const { w, h, rgba } = r; let x0 = r.px, x1 = r.px, y0 = r.py, y1 = r.py, n = 0;
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) if (rgba[(y * w + x) * 4 + 3]) { n++; if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
  return { x: x0, y: y0, w: x1 - x0 + 1, h: y1 - y0 + 1, opaque: n }; }
function blit(dst, dw, src, sw, sx, sy, w, h, dx, dy) { for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const s = ((sy + y) * sw + sx + x) * 4, d = ((dy + y) * dw + dx + x) * 4; dst[d] = src[s]; dst[d + 1] = src[s + 1]; dst[d + 2] = src[s + 2]; dst[d + 3] = src[s + 3]; } }

function bakePiece(ctx, kit, entry, outDir, metas) {
  const NF = ctx.NmcFishPlant, [key, variant, opts] = entry, P = NF.PIECES[key], sky = ctx.WeatherSky.at(SKY);
  const dirs = Array.isArray(P.bake && P.bake.facings) ? P.bake.facings : [0, 1, 2, 3, 4, 5, 6, 7];
  const cells = dirs.length === 1 ? [{ cell: 0, rigDir: dirs[0] }] : [0, 1, 2, 3, 4, 5, 6, 7].map(i => ({ cell: i, rigDir: (8 - i) % 8 }));
  const frames = cells.map(c => { const r = ctx.NmcTradeLight.render(NF, key, c.rigDir, Object.assign({ sky, lit: 0 }, opts || {})), k = crop(r); return { c, r, k }; });
  const cellW = Math.max(...frames.map(f => f.k.w)), cellH = Math.max(...frames.map(f => f.k.h)), n = frames.length;
  let cols = n, rows = 1; while (cols * cellW > CAP && cols > 1) { cols = Math.ceil(cols / 2); rows = Math.ceil(n / cols); }
  const sheetW = cols * cellW, sheetH = rows * cellH, rgba = new Uint8ClampedArray(sheetW * sheetH * 4), sheet = 'SetPiece_' + key + (variant ? '_' + variant : '');
  const out = { key, id: P.id, variant: variant || null, sheet, cells: n, headings: 0, cellW, cellH, cols, rows, sheetW, sheetH, optionsJson: JSON.stringify(opts || {}), frames: [] }, sprites = [];
  frames.forEach((f, i) => { const col = i % cols, row = Math.floor(i / cols); blit(rgba, sheetW, f.r.rgba, f.r.w, f.k.x, f.k.y, f.k.w, f.k.h, col * cellW, row * cellH);
    const pivotX = f.r.px - f.k.x, pivotY = f.r.py - f.k.y;
    out.frames.push({ cell: i, rigDir: f.c.rigDir, heading: -1, cropX: f.k.x, cropY: f.k.y, pivotX, pivotY, nativeW: f.r.w, nativeH: f.r.h, nativePivotX: f.r.px, nativePivotY: f.r.py, opaque: f.k.opaque });
    sprites.push({ name: sheet + '_' + i, x: col * cellW, y: sheetH - (row + 1) * cellH, w: cellW, h: cellH, pvx: pivotX / cellW, pvy: (cellH - pivotY) / cellH }); });
  if (sheetW > CAP || sheetH > CAP) throw new Error(sheet + ': ' + sheetW + 'x' + sheetH + ' is over the ' + CAP + ' import cap');
  const file = path.join(outDir, sheet + '.png'); fs.writeFileSync(file, png(sheetW, sheetH, rgba));
  if (metas) fs.writeFileSync(file + '.meta', spriteMeta(readOr(file + '.meta'), sprites));
  console.log('WROTE ' + path.relative(ROOT, file) + ' ' + sheetW + 'x' + sheetH + ' (' + cols + 'x' + rows + ' of ' + cellW + 'x' + cellH + ')');
  // a lit sign's GLOW SHEET: the same size, cells, rects and pivots as the day sheet, transparent except the sign's glowing
  // faces in one flat bright colour each (no halo, no falloff: the game adds bloom and the cast light)
  const lit = (NF.anchors(key, cells[0].rigDir, opts || {}).litSigns) || [];
  if (lit.length) {
    const g = new Uint8ClampedArray(sheetW * sheetH * 4), col = new Map();
    for (const L of lit) for (const t of L.faces) col.set(t, L.glowColours[0].match(/[0-9a-f]{2}/gi).map(h => parseInt(h, 16)));
    frames.forEach((f, i) => { const fr = f.r.frame, gb = fr.gb, T = fr.mdl.TAGS, F = fr.mdl.faces, nat = new Uint8ClampedArray(f.r.w * f.r.h * 4);
      for (let j = 0; j < f.r.w * f.r.h; j++) { if (!gb.a[j]) continue; const c = col.get(T[F[gb.fid[j]].ti]); if (!c) continue; nat[j * 4] = c[0]; nat[j * 4 + 1] = c[1]; nat[j * 4 + 2] = c[2]; nat[j * 4 + 3] = 255; }
      blit(g, sheetW, nat, f.r.w, f.k.x, f.k.y, f.k.w, f.k.h, (i % cols) * cellW, Math.floor(i / cols) * cellH); });
    const gname = sheet + '_glow', gfile = path.join(outDir, gname + '.png'); fs.writeFileSync(gfile, png(sheetW, sheetH, g));
    if (metas) fs.writeFileSync(gfile + '.meta', spriteMeta(readOr(gfile + '.meta'), sprites.map(q => Object.assign({}, q, { name: q.name.replace(sheet, gname) }))));
    out.glowSheet = gname; out.litSigns = lit.map(L => Object.assign({ glowSheet: gname }, L));
    console.log('WROTE ' + path.relative(ROOT, gfile) + ' (glow: ' + lit.map(L => L.id).join(', ') + ')');
  }
  return out;
}

// ---- a vehicle REFERENCE: a side, a front and a three-quarter picture (cropped, 1x) and its dimensions file. Not a sprite.
function bakeReference(ctx, kit, entry, picDir, dataDir) {
  const NF = ctx.NmcFishPlant, [key, variant, opts] = entry, P = NF.PIECES[key], R = P.reference, sky = ctx.WeatherSky.at(SKY), name = key + (variant ? '_' + variant : '');
  if (!R) throw new Error(key + ': a reference entry needs a reference block');
  const views = [['side', 2], ['front', 4], ['three-quarter', 3]].map(([v, d]) => { const r = ctx.NmcTradeLight.render(NF, key, d, Object.assign({ sky, lit: 0 }, opts || {})), k = crop(r);
    const img = new Uint8ClampedArray(k.w * k.h * 4); blit(img, k.w, r.rgba, r.w, k.x, k.y, k.w, k.h, 0, 0); return { v, d, w: k.w, h: k.h, img }; });
  const gap = 8, W = views.reduce((a, q) => a + q.w, 0) + gap * 2, H = Math.max(...views.map(q => q.h)), rgba = new Uint8ClampedArray(W * H * 4); let x = 0;
  for (const q of views) { blit(rgba, W, q.img, q.w, 0, 0, q.w, q.h, x, H - q.h); x += q.w + gap; }
  const pic = path.join(picDir, name + '.png'); fs.writeFileSync(pic, png(W, H, rgba));
  const g = NF.gameplay(key, opts), b = g.bounds, r2 = (v) => +v.toFixed(2);
  const data = Object.assign({ schema: 'hidden-harbours/vehicle-reference@1', id: R.id + (variant ? '_' + variant : ''), kit: 'nmc-trades-kit/' + kit.file, source: key, variant: variant || null,
    note: 'reference only: the game\u2019s vehicle is a mesh from the vehicle rigs (the 12-05 vehicle ruling); these are the sizes and looks to build it to',
    lengthM: r2(b.y[1] - b.y[0]), widthM: r2(b.x[1] - b.x[0]), heightM: r2(b.z[1]) }, R, { id: R.id + (variant ? '_' + variant : '') },
    { picture: path.relative(ROOT, pic).split(path.sep).join('/'), views: views.map(q => ({ view: q.v, rigDir: q.d })), parkedFrame: 'metres from the 48 x 36 m yard envelope\u2019s centre, +y toward the road (south)' });
  const df = path.join(dataDir, name + '.vehicle.json'); fs.writeFileSync(df, JSON.stringify(data, null, 1) + '\n');
  console.log('WROTE ' + path.relative(ROOT, pic) + ' and ' + path.relative(ROOT, df));
  return data;
}

function bakeBuilding(ctx, b, outDir, metas) {
  const NF = ctx.NmcFishPlant, sky = ctx.WeatherSky.at(SKY), P = NF.PIECES[b.key], fp = NF.footprint(b.key)[0], SE = Math.sin(40 * Math.PI / 180);
  const ys = fp.map(p => p[1]), depth = Math.max(...ys) - Math.min(...ys), xs = fp.map(p => p[0]), width = Math.max(...xs) - Math.min(...xs);
  const side = { schema: 'nmc-building-art@1', building: b.name, id: P.id, era: b.era, kit: 'nmc-trades-kit/' + b.kitFile + ' ' + b.kitVersion, lightPass: 'nmc-trades-kit/tradeLight.js ' + ctx.NmcTradeLight.VERSION, bakeSky: SKY, ppu: NF.PPU, dir: 4,
    footprintMetres: { acrossScreen: width, deep: depth }, frame: 'local x = -(screen right), local y = toward the camera at dir 4; 1 m of local y draws sin 40 = ' + r3(SE) + ' units down the screen',
    sortPivotYOffsetUnits: r3(-Math.max(...ys) * SE), sortNote: 'YSortSprite.SortPivotYOffset on the Shell: the front wall’s foot, as the greybox shells sort', sprites: {} };
  for (const [kind, opts] of [['exterior', {}], ['cutaway', { cutaway: true }]]) {
    const r = ctx.NmcTradeLight.render(NF, b.key, 4, Object.assign({ sky, lit: 0 }, opts)), name = b.name + '_' + kind, file = path.join(outDir, name + '.png');
    fs.writeFileSync(file, png(r.w, r.h, r.rgba));
    const pvx = r.px / r.w, pvy = (r.h - r.py) / r.h, a = NF.anchors(b.key, 4, opts);
    side.sprites[kind] = { file: name + '.png', sprite: name, w: r.w, h: r.h, pivotPx: [r.px, r.py], pivotUnity: [r3(pvx), r3(pvy)], worldUnits: [r3(r.w / NF.PPU), r3(r.h / NF.PPU)],
      doorPx: a.px && a.px[b.door], words: (a.words || []).map(w => ({ id: w.id, cornersPx: w.cornersPx })),
      lightsPx: (a.lights || []).map(l => ({ id: l.id, atPx: l.atPx, heightM: r3(l.at[2]), castsShadows: l.castsShadows !== false, fitting: l.fitting, kind: l.kind, colour: l.colour })) };
    if (metas) fs.writeFileSync(file + '.meta', spriteMeta(readOr(file + '.meta'), [{ name, x: 0, y: 0, w: r.w, h: r.h, pvx, pvy }]));
    console.log('WROTE ' + path.relative(ROOT, file) + ' ' + r.w + 'x' + r.h + ' pivot ' + r.px + ',' + r.py);
  }
  const ex = P.extra ? P.extra(NF.spec(b.key)) : {}; if (ex.doors) side.doors = ex.doors; if (ex.programme) side.programme = ex.programme;
  const sf = path.join(outDir, b.name + '.json'); fs.writeFileSync(sf, JSON.stringify(side, null, 1) + '\n');
  if (metas) fs.writeFileSync(sf + '.meta', textMeta(readOr(sf + '.meta')));
  return side;
}

function gameplay(ctx, key, opts, era) { const g = ctx.NmcFishPlant.gameplay(key, opts); g.generatedBy = 'nmc-trades-kit via NmcFishPlant ' + ctx.NmcFishPlant.VERSION; if (era) g.era = era; return g; }

if (require.main === module) {
  const scratch = process.argv[2] ? path.resolve(process.argv[2]) : null, metas = !scratch, ctx = load(), t0 = Date.now();
  for (const kit of KITS) {
    const K = ctx[kit.global];
    const bdir = scratch || path.join(ROOT, 'Assets/_Project/Art/Sprites/Buildings/NineMileCreek'), pdir = scratch || path.join(ROOT, 'Assets/_Project/Art/Sprites/NineMileCreek', kit.folder);
    const gdir = scratch ? path.join(scratch, 'gameplay') : path.join(HERE, 'gameplay');
    for (const d of [bdir, pdir, gdir]) fs.mkdirSync(d, { recursive: true });
    if (metas && !fs.existsSync(pdir + '.meta')) fs.writeFileSync(pdir + '.meta', folderMeta());
    for (const b of kit.buildings) { bakeBuilding(ctx, Object.assign({ kitFile: kit.file, kitVersion: K.VERSION, era: K.ERA }, b), bdir, metas);
      fs.writeFileSync(path.join(gdir, b.key + '.gameplay.json'), JSON.stringify(gameplay(ctx, b.key, undefined, K.ERA), null, 1) + '\n'); }
    const contract = { schema: 'hidden-harbours/nmc-trades-contract@1', kit: 'nmc-trades-kit/' + kit.file, kitVersion: K.VERSION, partsVersion: ctx.NmcTradeParts.VERSION, lightPassVersion: ctx.NmcTradeLight.VERSION,
      era: K.ERA, importSizeCap: CAP, facings: 8, pixelsPerMetre: 32, elevationDeg: 40, skyJson: JSON.stringify(SKY), bakedLit: 0, outline: false,
      cellOrder: 'cell i depicts rig dir (8 - i) % 8 (counter-clockwise), as nmcSetPieces.contract.json; a one-cell sheet is rig dir 4',
      pivotNote: 'pivotX/pivotY in cell pixels from the cell’s TOP-left; Unity wants (pivotX/cellW, (cellH - pivotY)/cellH)', pieces: [] };
    for (const e of kit.pieces) { contract.pieces.push(bakePiece(ctx, kit, e, pdir, metas));
      const gk = e[0] + (e[1] ? '_' + e[1] : ''); fs.writeFileSync(path.join(gdir, gk + '.gameplay.json'), JSON.stringify(gameplay(ctx, e[0], e[2], K.ERA), null, 1) + '\n'); }
    if (kit.references) { const vdir = scratch ? path.join(scratch, 'vehicles') : path.join(HERE, 'vehicles'), rdir = scratch ? path.join(scratch, 'vehicles') : path.join(ROOT, 'docs/art/proofs/nmc-trades/vehicles');
      for (const d of [vdir, rdir]) fs.mkdirSync(d, { recursive: true }); for (const e of kit.references) bakeReference(ctx, kit, e, rdir, vdir); }
    const cf = path.join(pdir, kit.contract); fs.writeFileSync(cf, JSON.stringify(contract, null, 1) + '\n');
    if (metas) fs.writeFileSync(cf + '.meta', textMeta(readOr(cf + '.meta')));
  }
  console.log('DONE in ' + ((Date.now() - t0) / 1000).toFixed(1) + ' s' + (metas ? '' : ' (no metas: a scratch out dir)'));
}
module.exports = { load, png, crop, KITS, SKY, bakePiece, bakeBuilding, bakeReference };
