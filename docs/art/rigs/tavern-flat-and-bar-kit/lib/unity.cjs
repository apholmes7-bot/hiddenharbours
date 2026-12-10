'use strict';
/* unity.cjs: the Unity text the bake writes, in the shapes the repo already uses. Node 18+, built-ins only.
   - texture metas: the SetPiece sheet shape (NineMileCreek/FuelStop/SetPiece_bench.png.meta): spriteMode 2, one rect per
     facing named <stem>_<k>, alignment 9 with that frame's own pivot, PPU 32, point filter, no mips, and textureCompression 0
     on every platform (the shared brief's rule: flat tones must not go through a lossy block format);
   - folder metas (DefaultImporter), text metas (TextScriptImporter), the Def asset meta (NativeFormatImporter);
   - the SetPieceDef asset (Assets/_Project/Code/Art/SetPieceDef.cs), field for field in the order Unity writes them.
   A meta that is already on disk keeps its guid and its sprites' internal ids: the bake reads them back and writes them again.
   A new one takes a guid derived from its path (md5), so a clean re-bake writes the same bytes. */
const fs = require('fs'), path = require('path'), crypto = require('crypto');
const SETPIECE_SCRIPT = '01b51978faec4dbb8e54e23107a97ef5';   // Assets/_Project/Code/Art/SetPieceDef.cs.meta
const md5 = (s) => crypto.createHash('md5').update(s, 'utf8').digest('hex');

/* the guid a path's meta holds, or a fresh one derived from the path */
function readMeta(ROOT, rel) {
  const file = path.join(ROOT, rel + '.meta'); if (!fs.existsSync(file)) return null;
  const t = fs.readFileSync(file, 'utf8'), g = /^guid: ([0-9a-f]{32})$/m.exec(t), ids = {};
  const tbl = /nameFileIdTable:\n((?:      .+\n)*)/.exec(t);
  if (tbl) for (const line of tbl[1].split('\n')) { const m = /^      (\S+): (-?\d+)$/.exec(line); if (m) ids[m[1]] = m[2]; }
  return { guid: g ? g[1] : null, ids };
}
const guidFor = (ROOT, rel) => { const m = readMeta(ROOT, rel); return m && m.guid ? m.guid : md5('tavern-flat-and-bar-kit:' + rel); };
/* a sprite's internal id: the existing one, else a nonzero int32 from its name */
function internalId(existing, name) {
  if (existing && existing[name] != null) return String(existing[name]);
  const v = crypto.createHash('sha256').update('sprite:' + name, 'utf8').digest().readInt32LE(0); return String(v === 0 ? 1 : v);
}

/* a float the way Unity writes one: the shortest text that reads back as the same float32 */
function fl(v) { const f = Math.fround(+v); if (f === 0) return '0';
  for (let p = 1; p <= 9; p++) { const s = f.toPrecision(p); if (Math.fround(+s) === f) return String(+s); } return String(f); }
/* a YAML scalar for a string field: plain where Unity's reader cannot mistake it, single-quoted otherwise */
function ys(s) { s = String(s == null ? '' : s); if (s === '') return '';
  const risky = /^(?:[-+]?[\d.]|~|null|true|false|yes|no|on|off|y|n)$/i.test(s) || /^[-+]?\d/.test(s) || /^[\s'"{}[\],&*!|>%@`#?:-]/.test(s) || /[:#]\s|\s$|: |'|"|\n/.test(s) || /[{}[\]]/.test(s);
  return risky ? "'" + s.replace(/'/g, "''") + "'" : s; }
const v2 = (a) => `{x: ${fl(a[0])}, y: ${fl(a[1])}}`, v3 = (a) => `{x: ${fl(a[0])}, y: ${fl(a[1])}, z: ${fl(a[2])}}`;

function folderMeta(guid) {
  return `fileFormatVersion: 2\nguid: ${guid}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n`;
}
function textMeta(guid) {
  return `fileFormatVersion: 2\nguid: ${guid}\nTextScriptImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n`;
}
/* the identity fixture's meta: the shape the existing DefIdentityAdditions metas have (no trailing spaces) */
function fixtureMeta(guid) {
  return `fileFormatVersion: 2\nguid: ${guid}\nTextScriptImporter:\n  externalObjects: {}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n`;
}
function nativeMeta(guid) {
  return `fileFormatVersion: 2\nguid: ${guid}\nNativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 11400000\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n`;
}
function platform(target, max) {
  return `  - serializedVersion: 4\n    buildTarget: ${target}\n    maxTextureSize: ${max}\n    resizeAlgorithm: 0\n    textureFormat: -1\n    textureCompression: 0\n    compressionQuality: 50\n    crunchedCompression: 0\n    allowsAlphaSplitting: 0\n    overridden: 0\n    ignorePlatformSupport: 0\n    androidETC2FallbackOverride: 0\n    forceMaximumCompressionQuality_BC6H_BC7: 0\n`;
}
/* a sheet of equal cells in one row; sprites [{ name, id, pivot:[px from the cell's top-left] }] */
function textureMeta(guid, cellW, cellH, sprites) {
  let s = `fileFormatVersion: 2\nguid: ${guid}\nTextureImporter:\n  internalIDToNameTable: []\n  externalObjects: {}\n  serializedVersion: 13\n  mipmaps:\n    mipMapMode: 0\n    enableMipMap: 0\n    sRGBTexture: 1\n    linearTexture: 0\n    fadeOut: 0\n    borderMipMap: 0\n    mipMapsPreserveCoverage: 0\n    alphaTestReferenceValue: 0.5\n    mipMapFadeDistanceStart: 1\n    mipMapFadeDistanceEnd: 3\n  bumpmap:\n    convertToNormalMap: 0\n    externalNormalMap: 0\n    heightScale: 0.25\n    normalMapFilter: 0\n    flipGreenChannel: 0\n  isReadable: 0\n  streamingMipmaps: 0\n  streamingMipmapsPriority: 0\n  vTOnly: 0\n  ignoreMipmapLimit: 0\n  grayScaleToAlpha: 0\n  generateCubemap: 6\n  cubemapConvolution: 0\n  seamlessCubemap: 0\n  textureFormat: 1\n  maxTextureSize: 2048\n  textureSettings:\n    serializedVersion: 2\n    filterMode: 0\n    aniso: 1\n    mipBias: 0\n    wrapU: 1\n    wrapV: 1\n    wrapW: 1\n  nPOTScale: 0\n  lightmap: 0\n  compressionQuality: 50\n  spriteMode: 2\n  spriteExtrude: 1\n  spriteMeshType: 0\n  alignment: 0\n  spritePivot: {x: 0.5, y: 0.5}\n  spritePixelsToUnits: 32\n  spriteBorder: {x: 0, y: 0, z: 0, w: 0}\n  spriteGenerateFallbackPhysicsShape: 1\n  alphaUsage: 1\n  alphaIsTransparency: 1\n  spriteTessellationDetail: -1\n  textureType: 8\n  textureShape: 1\n  singleChannelComponent: 0\n  flipbookRows: 1\n  flipbookColumns: 1\n  maxTextureSizeSet: 0\n  compressionQualitySet: 0\n  textureFormatSet: 0\n  ignorePngGamma: 0\n  applyGammaDecoding: 0\n  swizzle: 50462976\n  cookieLightType: 0\n  platformSettings:\n`;
  s += platform('DefaultTexturePlatform', 4096) + platform('Standalone', 2048) + platform('iOS', 2048);
  s += `  spriteSheet:\n    serializedVersion: 2\n    sprites:\n`;
  sprites.forEach((sp, k) => {
    s += `    - serializedVersion: 2\n      name: ${sp.name}\n      rect:\n        serializedVersion: 2\n        x: ${k * cellW}\n        y: 0\n        width: ${cellW}\n        height: ${cellH}\n      alignment: 9\n      pivot: {x: ${fl(sp.pivot[0] / cellW)}, y: ${fl((cellH - sp.pivot[1]) / cellH)}}\n      border: {x: 0, y: 0, z: 0, w: 0}\n      customData: \n      outline: []\n      physicsShape: []\n      tessellationDetail: 0\n      bones: []\n      spriteID: ${md5('spriteID:' + sp.name)}\n      internalID: ${sp.id}\n      vertices: []\n      indices: \n      edges: []\n      weights: []\n`; });
  s += `    outline: []\n    customData: \n    physicsShape: []\n    bones: []\n    spriteID: ${md5('sheet:' + guid)}\n    internalID: 0\n    vertices: []\n    indices: \n    edges: []\n    weights: []\n    secondaryTextures: []\n    spriteCustomMetadata:\n      entries: []\n    nameFileIdTable:\n`;
  for (const sp of sprites) s += `      ${sp.name}: ${sp.id}\n`;
  s += `  mipmapLimitGroupName: \n  pSDRemoveMatte: 0\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n`;
  return s;
}

/* the SetPieceDef asset. d: { name, id, displayName, rigKey, sceneId, layer, walk, mount, boundsMin, boundsMax, frames[], cell,
   colliders[{type, blocks, pts}], anchors[{name, at}], light {emitters[], when} | null, gameplayJson } */
function setPieceAsset(d) {
  let s = `%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!114 &11400000\nMonoBehaviour:\n  m_ObjectHideFlags: 0\n  m_CorrespondingSourceObject: {fileID: 0}\n  m_PrefabInstance: {fileID: 0}\n  m_PrefabAsset: {fileID: 0}\n  m_GameObject: {fileID: 0}\n  m_Enabled: 1\n  m_EditorHideFlags: 0\n  m_Script: {fileID: 11500000, guid: ${SETPIECE_SCRIPT}, type: 3}\n  m_Name: ${d.name}\n  m_EditorClassIdentifier: HiddenHarbours.Art::HiddenHarbours.Art.SetPieceDef\n`;
  s += `  Id: ${ys(d.id)}\n  DisplayName: ${ys(d.displayName)}\n  RigKey: ${ys(d.rigKey)}\n  SceneId: ${ys(d.sceneId)}\n  BakedOptionsJson: '{}'\n  Layer: ${ys(d.layer)}\n  Walk: ${ys(d.walk)}\n  Mount: ${ys(d.mount)}\n  BoundsMin: ${v3(d.boundsMin)}\n  BoundsMax: ${v3(d.boundsMax)}\n  Frames:\n`;
  for (const f of d.frames) s += `  - Sprite: {fileID: ${f.spriteId}, guid: ${f.guid}, type: 3}\n    RigDir: ${f.dir}\n    ShowFaces: ${ys(f.showFaces)}\n    BearingDeg: ${fl(f.bearingDeg)}\n    CameraSees: ${ys(f.cameraSees)}\n    NativeSize: ${v2(f.native)}\n    NativePivot: ${v2(f.nativePivot)}\n    Crop: ${v2(f.crop)}\n    Pivot: ${v2(f.pivot)}\n`;
  s += `  CellSize: ${v2(d.cell)}\n  PixelsPerMetre: 32\n  ElevationDeg: 40\n  BakedLit: 0\n`;
  if (!d.colliders.length) s += `  Colliders: []\n`;
  else { s += `  Colliders:\n`; for (const c of d.colliders) { s += `  - Type: ${ys(c.type)}\n    Blocks: ${ys(c.blocks)}\n    Points:\n`; for (const p of c.pts) s += `    - ${v2(p)}\n`; } }
  if (!d.anchors.length) s += `  Anchors: []\n`;
  else { s += `  Anchors:\n`; for (const a of d.anchors) s += `  - Name: ${ys(a.name)}\n    Position: ${v3(a.at)}\n`; }
  s += `  Path: []\n  TideMarks: []\n  Words: []\n  HasLight: ${d.light ? 1 : 0}\n  Light:\n`;
  if (d.light) { s += `    Emitters:\n`; for (const e of d.light.emitters) s += `    - ${ys(e)}\n`; s += `    When: ${ys(d.light.when)}\n`; }
  else s += `    Emitters: []\n    When: \n`;
  s += `  IsAnimated: 0\n  Animated:\n    Part: \n    Input: \n    Steps: 0\n    BakedAtDeg: 0\n    RigDir: 0\n    Headings: []\n`;
  s += `  GameplayJson: '${d.gameplayJson.replace(/'/g, "''")}'\n  State: \n  Variants: []\n  HasVendor: 0\n  Vendor:\n    Seller: \n    At: {x: 0, y: 0, z: 0}\n`;
  return s;
}
module.exports = { SETPIECE_SCRIPT, md5, readMeta, guidFor, internalId, fl, ys, folderMeta, textMeta, fixtureMeta, nativeMeta, textureMeta, setPieceAsset };
