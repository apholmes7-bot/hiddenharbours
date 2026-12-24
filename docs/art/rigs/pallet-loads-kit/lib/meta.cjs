'use strict';
/* meta.cjs: the .meta beside a baked sprite, beside a text sidecar and beside a new folder. Copied from the carry and
   shellfish kit (open as #1724; it came from the deck catch kit, #1686, and the main street and plaza kit, #1674) so this
   kit depends on nothing unmerged. The seed is this kit's own, so its GUIDs never meet those kits'. A NEW meta's GUID and
   sprite ids are derived from its asset path (sha256), not drawn at random, so a bake from nothing
   writes the same bytes twice. A meta that exists keeps its GUID and sprite ids; only the rect and the pivot are rewritten,
   so references survive a re-bake. Sprite: spriteMode 2, one rect = the whole picture, PPU 32, point filter, no compression,
   mips off, alignment 9 with the pivot at the piece's ground point. */
const fs = require('fs'), crypto = require('crypto');
let SEED = 'pallet-loads-kit';
const seedFor = (key) => { SEED = 'pallet-loads-kit:' + key; };
const h = (tag) => crypto.createHash('sha256').update(SEED + '#' + tag).digest();
const hex = (n, tag) => h(tag || 'guid').toString('hex').slice(0, n * 2);
const int64 = (tag) => h(tag).readBigInt64LE(0).toString();
function spriteMeta(old, sprite, w, h, pvx, pvy) {
  const guid = old ? old.match(/^guid: ([0-9a-f]{32})/m)[1] : hex(16, 'guid');
  const spriteID = old ? old.match(/^      spriteID: ([0-9a-f]{32})/m)[1] : hex(16, 'spriteID');
  const internalID = old ? old.match(/^      internalID: (-?\d+)/m)[1] : int64('internalID');
  const tableID = old ? old.match(/^      213: (-?\d+)/m)[1] : int64('tableID');
  const sheetID = old ? old.match(/^    spriteID: ([0-9a-f]{32})/m)[1] : hex(16, 'sheetID');
  const plat = (target, max, comp) => ['  - serializedVersion: 4', '    buildTarget: ' + target, '    maxTextureSize: ' + max, '    resizeAlgorithm: 0', '    textureFormat: -1',
    '    textureCompression: ' + comp, '    compressionQuality: 50', '    crunchedCompression: 0', '    allowsAlphaSplitting: 0', '    overridden: 0', '    ignorePlatformSupport: 0',
    '    androidETC2FallbackOverride: 0', '    forceMaximumCompressionQuality_BC6H_BC7: 0'];
  const px = (+pvx).toFixed(8).replace(/0+$/, '').replace(/\.$/, ''), py = (+pvy).toFixed(8).replace(/0+$/, '').replace(/\.$/, '');
  return ['fileFormatVersion: 2', 'guid: ' + guid, 'TextureImporter:', '  internalIDToNameTable:', '  - first:', '      213: ' + tableID, '    second: ' + sprite,
    '  externalObjects: {}', '  serializedVersion: 13', '  mipmaps:', '    mipMapMode: 0', '    enableMipMap: 0', '    sRGBTexture: 1', '    linearTexture: 0', '    fadeOut: 0',
    '    borderMipMap: 0', '    mipMapsPreserveCoverage: 0', '    alphaTestReferenceValue: 0.5', '    mipMapFadeDistanceStart: 1', '    mipMapFadeDistanceEnd: 3', '  bumpmap:',
    '    convertToNormalMap: 0', '    externalNormalMap: 0', '    heightScale: 0.25', '    normalMapFilter: 0', '    flipGreenChannel: 0', '  isReadable: 0', '  streamingMipmaps: 0',
    '  streamingMipmapsPriority: 0', '  vTOnly: 0', '  ignoreMipmapLimit: 0', '  grayScaleToAlpha: 0', '  generateCubemap: 6', '  cubemapConvolution: 0', '  seamlessCubemap: 0',
    '  textureFormat: 1', '  maxTextureSize: 2048', '  textureSettings:', '    serializedVersion: 2', '    filterMode: 0', '    aniso: 1', '    mipBias: 0', '    wrapU: 1', '    wrapV: 1',
    '    wrapW: 1', '  nPOTScale: 0', '  lightmap: 0', '  compressionQuality: 50', '  spriteMode: 2', '  spriteExtrude: 1', '  spriteMeshType: 0', '  alignment: 9',
    '  spritePivot: {x: 0.5, y: 0.5}', '  spritePixelsToUnits: 32', '  spriteBorder: {x: 0, y: 0, z: 0, w: 0}', '  spriteGenerateFallbackPhysicsShape: 1', '  alphaUsage: 1',
    '  alphaIsTransparency: 1', '  spriteTessellationDetail: -1', '  textureType: 8', '  textureShape: 1', '  singleChannelComponent: 0', '  flipbookRows: 1', '  flipbookColumns: 1',
    '  maxTextureSizeSet: 0', '  compressionQualitySet: 0', '  textureFormatSet: 0', '  ignorePngGamma: 0', '  applyGammaDecoding: 0', '  swizzle: 50462976', '  cookieLightType: 0',
    '  platformSettings:', ...plat('DefaultTexturePlatform', 4096, 0), ...plat('Standalone', 4096, 0), ...plat('iOS', 4096, 0),
    '  spriteSheet:', '    serializedVersion: 2', '    sprites:', '    - serializedVersion: 2', '      name: ' + sprite, '      rect:', '        serializedVersion: 2', '        x: 0', '        y: 0',
    '        width: ' + w, '        height: ' + h, '      alignment: 9', '      pivot: {x: ' + px + ', y: ' + py + '}', '      border: {x: 0, y: 0, z: 0, w: 0}', '      customData: ',
    '      outline: []', '      physicsShape: []', '      tessellationDetail: 0', '      bones: []', '      spriteID: ' + spriteID, '      internalID: ' + internalID, '      vertices: []',
    '      indices: ', '      edges: []', '      weights: []', '    outline: []', '    customData: ', '    physicsShape: []', '    bones: []', '    spriteID: ' + sheetID, '    internalID: 0',
    '    vertices: []', '    indices: ', '    edges: []', '    weights: []', '    secondaryTextures: []', '    spriteCustomMetadata:', '      entries: []', '    nameFileIdTable:',
    '      ' + sprite + ': ' + internalID, '  mipmapLimitGroupName: ', '  pSDRemoveMatte: 0', '  userData: ', '  assetBundleName: ', '  assetBundleVariant: ', ''].join('\n');
}
const textMeta = (old) => old || ['fileFormatVersion: 2', 'guid: ' + hex(16, 'guid'), 'TextScriptImporter:', '  externalObjects: {}', '  userData: ', '  assetBundleName: ', '  assetBundleVariant: ', ''].join('\n');
const readOr = (f) => fs.existsSync(f) ? fs.readFileSync(f, 'utf8').replace(/\r\n/g, '\n') : null;
const folderMeta = (old) => old || ['fileFormatVersion: 2', 'guid: ' + hex(16, 'guid'), 'folderAsset: yes', 'DefaultImporter:', '  externalObjects: {}', '  userData: ', '  assetBundleName: ', '  assetBundleVariant: ', ''].join('\n');
const nativeMeta = (old) => old || ['fileFormatVersion: 2', 'guid: ' + hex(16, 'guid'), 'NativeFormatImporter:', '  externalObjects: {}', '  mainObjectFileID: 11400000', '  userData: ', '  assetBundleName: ', '  assetBundleVariant: ', ''].join('\n');
const guidOf = (meta) => meta.match(/^guid: ([0-9a-f]{32})/m)[1];
const internalIdOf = (meta) => meta.match(/^      internalID: (-?\d+)/m)[1];
module.exports = { seedFor, spriteMeta, textMeta, folderMeta, nativeMeta, guidOf, internalIdOf, readOr };
