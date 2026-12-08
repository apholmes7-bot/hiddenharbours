'use strict';
/* meta.cjs: the Unity .meta files this kit's bake writes. Node 18+, built-ins only.
   Every GUID comes from the asset's path (md5 of 'nmc-street-and-shore-bake:' + path), so a fresh clone that re-bakes writes the same
   bytes. A meta that already exists keeps its GUID: guidFor() reads it back first, so a GUID is never regenerated. The sprite meta is
   the key scenes bake's (#1672) importer block: one sprite whose rect is the whole picture, 32 px to the metre, point filter, no
   compression, no mips, a custom pivot (alignment 9) at the piece's foot point. */
const fs = require('fs'), path = require('path'), crypto = require('crypto');
const SALT = 'nmc-street-and-shore-bake:', PPU = 32;
const idHex = (key) => crypto.createHash('md5').update(SALT + key).digest('hex');
const idInt = (key) => (BigInt('0x' + idHex(key).slice(0, 16)) & 0x7fffffffffffffffn).toString();
const num = (v) => (+v).toFixed(8).replace(/0+$/, '').replace(/\.$/, '');
/* the asset's GUID: the one in its meta when there is one (root: the repository folder the asset path is under), else the path's own */
function guidFor(root, assetPath) { const f = path.join(root, assetPath + '.meta');
  if (fs.existsSync(f)) { const m = /^guid: ([0-9a-f]{32})\s*$/m.exec(fs.readFileSync(f, 'utf8')); if (m) return m[1]; }
  return idHex(assetPath); }
/* pvx, pvy: the pivot as fractions of the picture, from its bottom left (Unity's) */
function spriteMeta(guid, assetPath, sprite, w, h, pvx, pvy) {
  const internalID = idInt(assetPath + '#sprite');
  const plat = (target) => ['  - serializedVersion: 4', '    buildTarget: ' + target, '    maxTextureSize: 4096', '    resizeAlgorithm: 0', '    textureFormat: -1',
    '    textureCompression: 0', '    compressionQuality: 50', '    crunchedCompression: 0', '    allowsAlphaSplitting: 0', '    overridden: 0', '    ignorePlatformSupport: 0',
    '    androidETC2FallbackOverride: 0', '    forceMaximumCompressionQuality_BC6H_BC7: 0'];
  return ['fileFormatVersion: 2', 'guid: ' + guid, 'TextureImporter:', '  internalIDToNameTable:', '  - first:', '      213: ' + internalID, '    second: ' + sprite,
    '  externalObjects: {}', '  serializedVersion: 13', '  mipmaps:', '    mipMapMode: 0', '    enableMipMap: 0', '    sRGBTexture: 1', '    linearTexture: 0', '    fadeOut: 0',
    '    borderMipMap: 0', '    mipMapsPreserveCoverage: 0', '    alphaTestReferenceValue: 0.5', '    mipMapFadeDistanceStart: 1', '    mipMapFadeDistanceEnd: 3', '  bumpmap:',
    '    convertToNormalMap: 0', '    externalNormalMap: 0', '    heightScale: 0.25', '    normalMapFilter: 0', '    flipGreenChannel: 0', '  isReadable: 0', '  streamingMipmaps: 0',
    '  streamingMipmapsPriority: 0', '  vTOnly: 0', '  ignoreMipmapLimit: 0', '  grayScaleToAlpha: 0', '  generateCubemap: 6', '  cubemapConvolution: 0', '  seamlessCubemap: 0',
    '  textureFormat: 1', '  maxTextureSize: 2048', '  textureSettings:', '    serializedVersion: 2', '    filterMode: 0', '    aniso: 1', '    mipBias: 0', '    wrapU: 1', '    wrapV: 1',
    '    wrapW: 1', '  nPOTScale: 0', '  lightmap: 0', '  compressionQuality: 50', '  spriteMode: 2', '  spriteExtrude: 1', '  spriteMeshType: 0', '  alignment: 9',
    '  spritePivot: {x: 0.5, y: 0.5}', '  spritePixelsToUnits: ' + PPU, '  spriteBorder: {x: 0, y: 0, z: 0, w: 0}', '  spriteGenerateFallbackPhysicsShape: 1', '  alphaUsage: 1',
    '  alphaIsTransparency: 1', '  spriteTessellationDetail: -1', '  textureType: 8', '  textureShape: 1', '  singleChannelComponent: 0', '  flipbookRows: 1', '  flipbookColumns: 1',
    '  maxTextureSizeSet: 0', '  compressionQualitySet: 0', '  textureFormatSet: 0', '  ignorePngGamma: 0', '  applyGammaDecoding: 0', '  swizzle: 50462976', '  cookieLightType: 0',
    '  platformSettings:', ...plat('DefaultTexturePlatform'), ...plat('Standalone'), ...plat('iOS'),
    '  spriteSheet:', '    serializedVersion: 2', '    sprites:', '    - serializedVersion: 2', '      name: ' + sprite, '      rect:', '        serializedVersion: 2', '        x: 0', '        y: 0',
    '        width: ' + w, '        height: ' + h, '      alignment: 9', '      pivot: {x: ' + num(pvx) + ', y: ' + num(pvy) + '}', '      border: {x: 0, y: 0, z: 0, w: 0}', '      customData: ',
    '      outline: []', '      physicsShape: []', '      tessellationDetail: 0', '      bones: []', '      spriteID: ' + idHex(assetPath + '#spriteID'), '      internalID: ' + internalID, '      vertices: []',
    '      indices: ', '      edges: []', '      weights: []', '    outline: []', '    customData: ', '    physicsShape: []', '    bones: []', '    spriteID: ' + idHex(assetPath + '#sheetID'), '    internalID: 0',
    '    vertices: []', '    indices: ', '    edges: []', '    weights: []', '    secondaryTextures: []', '    spriteCustomMetadata:', '      entries: []', '    nameFileIdTable:',
    '      ' + sprite + ': ' + internalID, '  mipmapLimitGroupName: ', '  pSDRemoveMatte: 0', '  userData: ', '  assetBundleName: ', '  assetBundleVariant: ', ''].join('\n');
}
const textMeta = (guid) => ['fileFormatVersion: 2', 'guid: ' + guid, 'TextScriptImporter:', '  externalObjects: {}', '  userData: ', '  assetBundleName: ', '  assetBundleVariant: ', ''].join('\n');
const folderMeta = (guid) => ['fileFormatVersion: 2', 'guid: ' + guid, 'folderAsset: yes', 'DefaultImporter:', '  externalObjects: {}', '  userData: ', '  assetBundleName: ', '  assetBundleVariant: ', ''].join('\n');
const assetMeta = (guid, note) => ['fileFormatVersion: 2', 'guid: ' + guid, 'NativeFormatImporter:', '  externalObjects: {}', '  mainObjectFileID: 11400000', '  userData: ' + (note || ''), '  assetBundleName:', '  assetBundleVariant:', ''].join('\n');
module.exports = { SALT, PPU, idHex, idInt, num, guidFor, spriteMeta, textMeta, folderMeta, assetMeta };
