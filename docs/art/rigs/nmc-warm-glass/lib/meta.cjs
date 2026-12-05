'use strict';
/* meta.cjs: the .meta beside a baked _glow picture. Node 18+, built-ins only.
   The importer block is the one nmc-buildings-bake/bake.cjs and the main street kit's lib/meta.cjs write (TextureImporter,
   spriteMode 2, PPU 32, point filter, no compression, no mipmaps, alignment 9 pivots), extended to several sprite rects for
   the 8-facing sheets. Rules:
   - a meta that already exists keeps its GUID and every sprite's spriteID / internalID (only rects, pivots and names are
     rewritten), so a re-bake never breaks a reference;
   - a NEW meta takes its GUID and ids from a hash of the picture's repository path, so a fresh bake writes the same bytes;
   - a day picture's .meta is only ever READ (for its sprite rects and pivots), never written. */
const fs = require('fs'), crypto = require('crypto');
const h = (seed, n) => crypto.createHash('sha256').update('nmc-warm-glass|' + seed).digest('hex').slice(0, n);
const i64 = (seed) => BigInt.asIntN(64, BigInt('0x' + h(seed, 16))).toString();
const readOr = (f) => fs.existsSync(f) ? fs.readFileSync(f, 'utf8').replace(/\r\n/g, '\n') : null;
const num = (v) => { const s = (+v).toFixed(8).replace(/0+$/, '').replace(/\.$/, ''); return s === '-0' ? '0' : s; };

/* the sprites of an existing sheet meta, in file order: { name, x, y, w, h, px, py } (Unity rects: y from the bottom) */
function sheetSprites(metaText) {
  const sec = metaText.split('\n  spriteSheet:\n')[1]; if (!sec) throw new Error('meta: no spriteSheet block');
  const out = [], re = /\n    - serializedVersion: 2\n      name: (.+)\n      rect:\n        serializedVersion: 2\n        x: (-?[\d.]+)\n        y: (-?[\d.]+)\n        width: ([\d.]+)\n        height: ([\d.]+)\n      alignment: (\d+)\n      pivot: \{x: (-?[\d.e-]+), y: (-?[\d.e-]+)\}/g;
  let m; while ((m = re.exec(sec))) out.push({ name: m[1], x: +m[2], y: +m[3], w: +m[4], h: +m[5], alignment: +m[6], px: +m[7], py: +m[8] });
  return out;
}
/* old ids by sprite name, from a meta this kit wrote earlier */
function oldIds(old) {
  const ids = {}; if (!old) return ids;
  const re = /\n      name: (.+)\n[\s\S]*?\n      spriteID: ([0-9a-f]{32})\n      internalID: (-?\d+)\n/g; let m;
  while ((m = re.exec(old))) ids[m[1]] = { spriteID: m[2], internalID: m[3] };
  return ids;
}
/* sprites: [{ name, x, y, w, h, px, py }] (px, py = Unity's normalized pivot); seed = the picture's repository path */
function sheetMeta(old, seed, sprites) {
  const guid = old ? old.match(/^guid: ([0-9a-f]{32})/m)[1] : h(seed + '|guid', 32);
  const sheetID = old && old.match(/^    spriteID: ([0-9a-f]{32})/m) ? old.match(/^    spriteID: ([0-9a-f]{32})/m)[1] : h(seed + '|sheet', 32);
  const was = oldIds(old), ids = sprites.map(s => was[s.name] || { spriteID: h(seed + '|sprite|' + s.name, 32), internalID: i64(seed + '|internal|' + s.name) });
  const plat = (target) => ['  - serializedVersion: 4', '    buildTarget: ' + target, '    maxTextureSize: 4096', '    resizeAlgorithm: 0', '    textureFormat: -1',
    '    textureCompression: 0', '    compressionQuality: 50', '    crunchedCompression: 0', '    allowsAlphaSplitting: 0', '    overridden: 0', '    ignorePlatformSupport: 0',
    '    androidETC2FallbackOverride: 0', '    forceMaximumCompressionQuality_BC6H_BC7: 0'];
  const table = sprites.flatMap((s, k) => ['  - first:', '      213: ' + ids[k].internalID, '    second: ' + s.name]);
  const rects = sprites.flatMap((s, k) => ['    - serializedVersion: 2', '      name: ' + s.name, '      rect:', '        serializedVersion: 2', '        x: ' + s.x, '        y: ' + s.y,
    '        width: ' + s.w, '        height: ' + s.h, '      alignment: 9', '      pivot: {x: ' + num(s.px) + ', y: ' + num(s.py) + '}', '      border: {x: 0, y: 0, z: 0, w: 0}', '      customData: ',
    '      outline: []', '      physicsShape: []', '      tessellationDetail: 0', '      bones: []', '      spriteID: ' + ids[k].spriteID, '      internalID: ' + ids[k].internalID, '      vertices: []',
    '      indices: ', '      edges: []', '      weights: []']);
  return ['fileFormatVersion: 2', 'guid: ' + guid, 'TextureImporter:', '  internalIDToNameTable:', ...table,
    '  externalObjects: {}', '  serializedVersion: 13', '  mipmaps:', '    mipMapMode: 0', '    enableMipMap: 0', '    sRGBTexture: 1', '    linearTexture: 0', '    fadeOut: 0',
    '    borderMipMap: 0', '    mipMapsPreserveCoverage: 0', '    alphaTestReferenceValue: 0.5', '    mipMapFadeDistanceStart: 1', '    mipMapFadeDistanceEnd: 3', '  bumpmap:',
    '    convertToNormalMap: 0', '    externalNormalMap: 0', '    heightScale: 0.25', '    normalMapFilter: 0', '    flipGreenChannel: 0', '  isReadable: 0', '  streamingMipmaps: 0',
    '  streamingMipmapsPriority: 0', '  vTOnly: 0', '  ignoreMipmapLimit: 0', '  grayScaleToAlpha: 0', '  generateCubemap: 6', '  cubemapConvolution: 0', '  seamlessCubemap: 0',
    '  textureFormat: 1', '  maxTextureSize: 4096', '  textureSettings:', '    serializedVersion: 2', '    filterMode: 0', '    aniso: 1', '    mipBias: 0', '    wrapU: 1', '    wrapV: 1',
    '    wrapW: 1', '  nPOTScale: 0', '  lightmap: 0', '  compressionQuality: 50', '  spriteMode: 2', '  spriteExtrude: 1', '  spriteMeshType: 0', '  alignment: 9',
    '  spritePivot: {x: 0.5, y: 0.5}', '  spritePixelsToUnits: 32', '  spriteBorder: {x: 0, y: 0, z: 0, w: 0}', '  spriteGenerateFallbackPhysicsShape: 1', '  alphaUsage: 1',
    '  alphaIsTransparency: 1', '  spriteTessellationDetail: -1', '  textureType: 8', '  textureShape: 1', '  singleChannelComponent: 0', '  flipbookRows: 1', '  flipbookColumns: 1',
    '  maxTextureSizeSet: 0', '  compressionQualitySet: 0', '  textureFormatSet: 0', '  ignorePngGamma: 0', '  applyGammaDecoding: 0', '  swizzle: 50462976', '  cookieLightType: 0',
    '  platformSettings:', ...plat('DefaultTexturePlatform'), ...plat('Standalone'), ...plat('iOS'),
    '  spriteSheet:', '    serializedVersion: 2', '    sprites:', ...rects, '    outline: []', '    customData: ', '    physicsShape: []', '    bones: []', '    spriteID: ' + sheetID, '    internalID: 0',
    '    vertices: []', '    indices: ', '    edges: []', '    weights: []', '    secondaryTextures: []', '    spriteCustomMetadata:', '      entries: []', '    nameFileIdTable:',
    ...sprites.map((s, k) => '      ' + s.name + ': ' + ids[k].internalID), '  mipmapLimitGroupName: ', '  pSDRemoveMatte: 0', '  userData: ', '  assetBundleName: ', '  assetBundleVariant: ', ''].join('\n');
}
const textMeta = (old, seed) => old || ['fileFormatVersion: 2', 'guid: ' + h(seed + '|guid', 32), 'TextScriptImporter:', '  externalObjects: {}', '  userData: ', '  assetBundleName: ', '  assetBundleVariant: ', ''].join('\n');
module.exports = { sheetMeta, sheetSprites, textMeta, readOr };
