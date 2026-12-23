'use strict';
/* meta.cjs: Unity .meta files for the Cumberland marina's pictures, written the way the Nine Mile Creek bakes write them
   (nmc-shore-kit/bake.cjs spriteMeta; NineMileCreek/WaterSide's sheets): a sprite at 32 px a metre, point filtered, no
   compression, no mipmaps. One sprite per file, or a sheet of named sprites, each with its own rect and pivot.
   A .meta is written once with fresh ids; on a re-bake its GUID and every sprite's ids are kept and only rects and pivots
   change. Node built-ins only. */
const fs = require('fs'), crypto = require('crypto');
const PPU = 32;
const hex = (n) => crypto.randomBytes(n).toString('hex'), int64 = () => crypto.randomBytes(8).readBigInt64LE().toString();
const readOr = (f) => fs.existsSync(f) ? fs.readFileSync(f, 'utf8').replace(/\r\n/g, '\n') : null;
const num = (v) => (+v).toFixed(8).replace(/0+$/, '').replace(/\.$/, '');

/* the ids a sprite already has in an old meta: its spriteID, internalID and table id */
function oldIds(old, name) {
  if (!old) return null; const lines = old.split('\n'), at = lines.findIndex(l => l === '      name: ' + name); if (at < 0) return null;
  let spriteID = null, internalID = null;
  for (let i = at; i < lines.length && i < at + 40; i++) { const m = /^      spriteID: ([0-9a-f]{32})$/.exec(lines[i]), n = /^      internalID: (-?\d+)$/.exec(lines[i]); if (m && !spriteID) spriteID = m[1]; if (n && !internalID) internalID = n[1]; if (spriteID && internalID) break; }
  return spriteID && internalID ? { spriteID, internalID } : null;
}
/* sprites: [{ name, x, y, w, h, pivotX, pivotY }] with x, y from the bottom-left (Unity's rect) and the pivot normalised in the rect */
function sheetMeta(old, sprites) {
  const guid = old ? old.match(/^guid: ([0-9a-f]{32})/m)[1] : hex(16), sheetID = old && /^    spriteID: ([0-9a-f]{32})/m.test(old) ? old.match(/^    spriteID: ([0-9a-f]{32})/m)[1] : hex(16);
  const ids = sprites.map(s => oldIds(old, s.name) || { spriteID: hex(16), internalID: int64() });
  const plat = (target) => ['  - serializedVersion: 4', '    buildTarget: ' + target, '    maxTextureSize: 4096', '    resizeAlgorithm: 0', '    textureFormat: -1', '    textureCompression: 0', '    compressionQuality: 50', '    crunchedCompression: 0',
    '    allowsAlphaSplitting: 0', '    overridden: 0', '    ignorePlatformSupport: 0', '    androidETC2FallbackOverride: 0', '    forceMaximumCompressionQuality_BC6H_BC7: 0'];
  const table = sprites.flatMap((s, i) => ['  - first:', '      213: ' + ids[i].internalID, '    second: ' + s.name]);
  const list = sprites.flatMap((s, i) => ['    - serializedVersion: 2', '      name: ' + s.name, '      rect:', '        serializedVersion: 2', '        x: ' + s.x, '        y: ' + s.y, '        width: ' + s.w, '        height: ' + s.h,
    '      alignment: 9', '      pivot: {x: ' + num(s.pivotX) + ', y: ' + num(s.pivotY) + '}', '      border: {x: 0, y: 0, z: 0, w: 0}', '      customData: ', '      outline: []', '      physicsShape: []', '      tessellationDetail: 0',
    '      bones: []', '      spriteID: ' + ids[i].spriteID, '      internalID: ' + ids[i].internalID, '      vertices: []', '      indices: ', '      edges: []', '      weights: []']);
  return ['fileFormatVersion: 2', 'guid: ' + guid, 'TextureImporter:', '  internalIDToNameTable:', ...table, '  externalObjects: {}', '  serializedVersion: 13', '  mipmaps:', '    mipMapMode: 0',
    '    enableMipMap: 0', '    sRGBTexture: 1', '    linearTexture: 0', '    fadeOut: 0', '    borderMipMap: 0', '    mipMapsPreserveCoverage: 0', '    alphaTestReferenceValue: 0.5', '    mipMapFadeDistanceStart: 1', '    mipMapFadeDistanceEnd: 3', '  bumpmap:',
    '    convertToNormalMap: 0', '    externalNormalMap: 0', '    heightScale: 0.25', '    normalMapFilter: 0', '    flipGreenChannel: 0', '  isReadable: 0', '  streamingMipmaps: 0', '  streamingMipmapsPriority: 0', '  vTOnly: 0', '  ignoreMipmapLimit: 0',
    '  grayScaleToAlpha: 0', '  generateCubemap: 6', '  cubemapConvolution: 0', '  seamlessCubemap: 0', '  textureFormat: 1', '  maxTextureSize: 4096', '  textureSettings:', '    serializedVersion: 2', '    filterMode: 0', '    aniso: 1', '    mipBias: 0',
    '    wrapU: 1', '    wrapV: 1', '    wrapW: 1', '  nPOTScale: 0', '  lightmap: 0', '  compressionQuality: 50', '  spriteMode: 2', '  spriteExtrude: 1', '  spriteMeshType: 0', '  alignment: 9', '  spritePivot: {x: 0.5, y: 0.5}', '  spritePixelsToUnits: ' + PPU,
    '  spriteBorder: {x: 0, y: 0, z: 0, w: 0}', '  spriteGenerateFallbackPhysicsShape: 1', '  alphaUsage: 1', '  alphaIsTransparency: 1', '  spriteTessellationDetail: -1', '  textureType: 8', '  textureShape: 1', '  singleChannelComponent: 0', '  flipbookRows: 1',
    '  flipbookColumns: 1', '  maxTextureSizeSet: 0', '  compressionQualitySet: 0', '  textureFormatSet: 0', '  ignorePngGamma: 0', '  applyGammaDecoding: 0', '  swizzle: 50462976', '  cookieLightType: 0', '  platformSettings:',
    ...plat('DefaultTexturePlatform'), ...plat('Standalone'), ...plat('iOS'), ...plat('Android'), '  spriteSheet:', '    serializedVersion: 2', '    sprites:', ...list, '    outline: []', '    customData: ', '    physicsShape: []', '    bones: []', '    spriteID: ' + sheetID,
    '    internalID: 0', '    vertices: []', '    indices: ', '    edges: []', '    weights: []', '    secondaryTextures: []', '    spriteCustomMetadata:', '      entries: []', '    nameFileIdTable:', ...sprites.map((s, i) => '      ' + s.name + ': ' + ids[i].internalID), '  mipmapLimitGroupName: ',
    '  pSDRemoveMatte: 0', '  userData: ', '  assetBundleName: ', '  assetBundleVariant: ', ''].join('\n');
}
const textMeta = (old) => old || ['fileFormatVersion: 2', 'guid: ' + hex(16), 'TextScriptImporter:', '  externalObjects: {}', '  userData: ', '  assetBundleName: ', '  assetBundleVariant: ', ''].join('\n');
const folderMeta = (old) => old || ['fileFormatVersion: 2', 'guid: ' + hex(16), 'folderAsset: yes', 'DefaultImporter:', '  externalObjects: {}', '  userData: ', '  assetBundleName: ', '  assetBundleVariant: ', ''].join('\n');
module.exports = { PPU, readOr, sheetMeta, textMeta, folderMeta };
