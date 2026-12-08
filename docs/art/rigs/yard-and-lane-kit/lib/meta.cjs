'use strict';
/* meta.cjs: the .meta files the bake writes, in the shape of the main street kit's lib/meta.cjs (a sliced single-sprite
   sheet: spriteMode 2, one rect = the whole picture, PPU 32, point filter, no compression, mips off, alignment 9 with the
   pivot at the ground point). Copied here so this kit depends on nothing unmerged.
   Differences from that file: a NEW meta's GUID and sprite ids come from a hash of the asset path (not random), so a bake
   into a clean tree is byte for byte the same each time; a meta that already exists keeps its GUID and sprite ids, and only
   the rect and pivot are rewritten, so references survive a re-bake. */
const fs = require('fs'), crypto = require('crypto');
const sha = (s) => crypto.createHash('sha256').update('yard-and-lane-kit:' + s).digest();
const guidOf = (seed) => sha(seed + ':guid').subarray(0, 16).toString('hex');
const hexOf = (seed, what) => sha(seed + ':' + what).subarray(0, 16).toString('hex');
const int64Of = (seed, what) => { let v = BigInt.asIntN(64, sha(seed + ':' + what).readBigUInt64LE(0)); if (v === 0n) v = 1n; return v.toString(); };
const num = (v) => { const s = (+v).toFixed(8).replace(/0+$/, '').replace(/\.$/, ''); return s === '-0' ? '0' : s; };

function spriteMeta(old, seed, sprite, w, h, pvx, pvy) {
  const guid = old ? old.match(/^guid: ([0-9a-f]{32})/m)[1] : guidOf(seed);
  const spriteID = old ? old.match(/^      spriteID: ([0-9a-f]{32})/m)[1] : hexOf(seed, 'spriteID');
  const internalID = old ? old.match(/^      internalID: (-?\d+)/m)[1] : int64Of(seed, 'internalID');
  const tableID = old ? old.match(/^      213: (-?\d+)/m)[1] : internalID;
  const sheetID = old ? old.match(/^    spriteID: ([0-9a-f]{32})/m)[1] : hexOf(seed, 'sheetID');
  const plat = (target, max, comp) => ['  - serializedVersion: 4', '    buildTarget: ' + target, '    maxTextureSize: ' + max, '    resizeAlgorithm: 0', '    textureFormat: -1',
    '    textureCompression: ' + comp, '    compressionQuality: 50', '    crunchedCompression: 0', '    allowsAlphaSplitting: 0', '    overridden: 0', '    ignorePlatformSupport: 0',
    '    androidETC2FallbackOverride: 0', '    forceMaximumCompressionQuality_BC6H_BC7: 0'];
  const text = ['fileFormatVersion: 2', 'guid: ' + guid, 'TextureImporter:', '  internalIDToNameTable:', '  - first:', '      213: ' + tableID, '    second: ' + sprite,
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
    '        width: ' + w, '        height: ' + h, '      alignment: 9', '      pivot: {x: ' + num(pvx) + ', y: ' + num(pvy) + '}', '      border: {x: 0, y: 0, z: 0, w: 0}', '      customData: ',
    '      outline: []', '      physicsShape: []', '      tessellationDetail: 0', '      bones: []', '      spriteID: ' + spriteID, '      internalID: ' + internalID, '      vertices: []',
    '      indices: ', '      edges: []', '      weights: []', '    outline: []', '    customData: ', '    physicsShape: []', '    bones: []', '    spriteID: ' + sheetID, '    internalID: 0',
    '    vertices: []', '    indices: ', '    edges: []', '    weights: []', '    secondaryTextures: []', '    spriteCustomMetadata:', '      entries: []', '    nameFileIdTable:',
    '      ' + sprite + ': ' + internalID, '  mipmapLimitGroupName: ', '  pSDRemoveMatte: 0', '  userData: ', '  assetBundleName: ', '  assetBundleVariant: ', ''].join('\n');
  return { text, guid, fileID: internalID };
}
const keep = (old, seed) => old ? old.match(/^guid: ([0-9a-f]{32})/m)[1] : guidOf(seed);
const textMeta = (old, seed) => old || ['fileFormatVersion: 2', 'guid: ' + guidOf(seed), 'TextScriptImporter:', '  externalObjects: {}', '  userData: ', '  assetBundleName: ', '  assetBundleVariant: ', ''].join('\n');
const folderMeta = (old, seed) => old || ['fileFormatVersion: 2', 'guid: ' + guidOf(seed), 'folderAsset: yes', 'DefaultImporter:', '  externalObjects: {}', '  userData: ', '  assetBundleName: ', '  assetBundleVariant: ', ''].join('\n');
const assetMeta = (old, seed) => old || ['fileFormatVersion: 2', 'guid: ' + guidOf(seed), 'NativeFormatImporter:', '  externalObjects: {}', '  mainObjectFileID: 11400000', '  userData: ', '  assetBundleName: ', '  assetBundleVariant: ', ''].join('\n');
const guidIn = (meta) => meta.match(/^guid: ([0-9a-f]{32})/m)[1];
const readOr = (f) => fs.existsSync(f) ? fs.readFileSync(f, 'utf8').replace(/\r\n/g, '\n') : null;
module.exports = { spriteMeta, textMeta, folderMeta, assetMeta, guidIn, keep, readOr, num };
