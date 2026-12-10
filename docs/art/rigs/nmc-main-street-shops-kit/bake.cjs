'use strict';
/* Bakes three pictures for keyscene.nmc_main_street, each at its building's own facing (dir 4, the street side to the camera):

     NmcMainStreet_chandlery.png              structure.nmc_chandlery, the shared set piece exactly as its kit models it
     NmcMainStreet_chandlery_room.png         the chandlery's shop floor (nmcMainStreetRooms.js)
     NmcMainStreet_post_office_room.png       the post office's lobby, counter and sorting room (nmcMainStreetRooms.js)

   with a .json sidecar each (size, ground-point pivot, footprint, anchors in metres and in pixels), nmcMainStreetShops.contract.json,
   and a single-sprite .meta each (32 px a metre, point filter, no compression). The light is the set-pieces kit's light pass asked
   for flat tones (no dots). The building is lit by that kit's reference sky; a room is lit by an overcast sky with the pass's
   occlusion and sun maps off, so nothing inside casts a painted shadow.

     node docs/art/rigs/nmc-main-street-shops-kit/bake.cjs            write the pictures, sidecars, contract and metas
     node docs/art/rigs/nmc-main-street-shops-kit/bake.cjs --check    write nothing; exit 1 if anything on disk differs */
const fs = require('fs'), path = require('path'), vm = require('vm'), crypto = require('crypto');
const ROOT = path.resolve(__dirname, '..', '..', '..', '..'), PNG = require(path.join(ROOT, 'tools/flat-tones/png.cjs'));
const KIT = 'docs/art/rigs/nmc-main-street-shops-kit', SET = 'docs/art/rigs/nmc-set-pieces-kit', OUT = 'Assets/_Project/Art/Sprites/NineMileCreek/MainStreetShops';
const CHAIN = [SET + '/lib/weatherSky.js', SET + '/lib/coastalPass.js', SET + '/nmcSetPieces.js', KIT + '/nmcMainStreetRooms.js'];
const PPU = 32, DIR = 4, CAP = 2048;
const SKY_OUT = { time: 14, cloud: 0.1, wind: 0.3 } /* the set-pieces kit's bake sky */, SKY_IN = { time: 14, cloud: 1, wind: 0 } /* overcast: no sun inside */;
const MAPS_OUT = { aoRes: 12, sunRes: 24 } /* the set-pieces kit's model settings */, MAPS_IN = { aoRes: 0, sunRes: 0 };
/* NIGHT (the building only): the wholesale and homes kit's way (nmc-wholesale-homes-kit/bake.cjs): the same frame lit (its
   emitters on, a lamp at the door) and unlit under that kit's night sky, keeping only the pixels that differ, as lit: an overlay
   the same size and pivot as the picture (StoreFrontPiece.NightSprite's convention). The set piece's own rule lights its
   emitters, the shop windows and the door lamp, after dusk; its door lamp shines as that kit's porch lamp does (kitBase.js
   porchLampS: '#ffd59a', I 1.0, r 1.8, from 0.16 m out and 0.22 m below the lens), which is what warms the fascia over it. */
const SKY_NIGHT = { time: 22.5, cloud: 0.1, wind: 0.3 } /* the wholesale and homes kit's night sky */;
const DOOR_LAMP = { c: '#ffd59a', I: 1.0, r: 1.8, fromLens: [0, 0.16, -0.22] } /* kitBase.js porchLampS */;
const WH = require(path.join(ROOT, 'docs/art/rigs/nmc-wholesale-homes-kit/bake.cjs'));   // the town's 5 x 7 sign capitals and its letterer
const PICTURES = [
  { file: 'NmcMainStreet_chandlery', piece: 'chandlery', id: 'structure.nmc_chandlery', kind: 'building', sky: SKY_OUT, maps: MAPS_OUT, ink: ['fascia'], night: true },
  { file: 'NmcMainStreet_chandlery_room', piece: 'chandleryRoom', id: 'structure.nmc_chandlery', kind: 'room', sky: SKY_IN, maps: MAPS_IN },
  { file: 'NmcMainStreet_post_office_room', piece: 'postOfficeRoom', id: 'structure.nmc_main_street_post_office', kind: 'room', sky: SKY_IN, maps: MAPS_IN },
];
const CHECK = process.argv.includes('--check');
function host() { const ctx = vm.createContext({ console }); for (const f of CHAIN) vm.runInContext(fs.readFileSync(path.join(ROOT, f), 'utf8'), ctx, { filename: f }); return ctx; }
const lfSha = (f) => crypto.createHash('sha256').update(fs.readFileSync(path.join(ROOT, f), 'utf8').replace(/\r\n/g, '\n')).digest('hex');
const r2 = (v) => Math.round(v * 100) / 100;

function draw(ctx, P) { const SP = ctx.NmcSetPieces, LT = ctx.CoastalPass.light, b = SP.PIECES[P.piece].build(SP.spec(P.piece, {})), mdl = LT.model(b.faces, b.mats, P.maps), c = SP.cellOf({ b }, DIR);
  const fr = LT.frame(mdl, c.C, c.w, c.h);
  /* the pass reads aoRes 0 as "use the default 12", so asking for no occlusion map still painted dark contact patches on the
     floors. A room with no occlusion sees the whole sky everywhere: its sky visibility is full, every floor one flat tone. */
  if (!P.maps.aoRes) fr.sv = new Uint8Array(c.w * c.h).fill(255);
  const LOOK = { lit: false, outline: false, flatLight: true }, rgba = LT.relight(fr, ctx.WeatherSky.at(P.sky), LOOK);
  const px = (p) => { const q = SP.projRaw(p, c.C); return [r2(c.px + q[0]), r2(c.py + q[1])]; };
  /* WORDS: a board the rig names with words in its own options (the chandlery's fascia: o.text, 'CHANDLERY') is lettered as the
     town's other signs are, in the frame's own fascia colour; a board with no words (the hanging sign) stays blank. */
  const lettered = (b.anchors && b.anchors.words || []).filter(w => w.text && w.corners), lettering = [];
  const ink = (img) => inkOf(fr, img, P.ink || []);
  for (const w of lettered) lettering.push(WH.letter(fr, rgba, w, ink(rgba)));
  let night = null, lights = [];
  if (P.night) {
    const lens = b.faces.filter(f => f.em === 'lamp').flatMap(f => f.v), at = [0, 1, 2].map(k => lens.reduce((s, v) => s + v[k], 0) / lens.length);
    if (!lens.length) throw new Error(P.piece + ': no lamp to light at night');
    const sky = ctx.WeatherSky.at(SKY_NIGHT), lamp = { p: at.map((v, k) => v + DOOR_LAMP.fromLens[k]), c: DOOR_LAMP.c, I: DOOR_LAMP.I, r: DOOR_LAMP.r };
    const n1 = LT.relight(fr, sky, Object.assign({ emit: () => 1, lights: [lamp] }, LOOK)), n0 = LT.relight(fr, sky, LOOK);
    for (const w of lettered) { const k = ink(n0); WH.letter(fr, n1, w, k); WH.letter(fr, n0, w, k); }   // painted letters stay dark under the lamp
    const ov = new Uint8ClampedArray(c.w * c.h * 4); let lit = 0;
    for (let i = 0; i < c.w * c.h; i++) if (n1[i * 4 + 3] && (n1[i * 4] !== n0[i * 4] || n1[i * 4 + 1] !== n0[i * 4 + 1] || n1[i * 4 + 2] !== n0[i * 4 + 2])) {
      ov[i * 4] = n1[i * 4]; ov[i * 4 + 1] = n1[i * 4 + 1]; ov[i * 4 + 2] = n1[i * 4 + 2]; ov[i * 4 + 3] = 255; lit++; }
    night = { rgba: ov, lit }; lights = [{ id: 'lamp.door', m: at.map(r2), atPx: px(at) }]; }
  let x0 = 1e9, x1 = -1e9, y0 = 1e9, y1 = -1e9, z1 = 0; for (const f of b.faces) for (const p of f.v) { x0 = Math.min(x0, p[0]); x1 = Math.max(x1, p[0]); y0 = Math.min(y0, p[1]); y1 = Math.max(y1, p[1]); z1 = Math.max(z1, p[2]); }
  const anchors = {}; for (const [k, v] of Object.entries(b.anchors || {})) if (Array.isArray(v) && v.length === 3 && typeof v[0] === 'number') anchors[k] = { m: v.map(r2), px: px(v) };
  const words = (b.anchors && b.anchors.words || []).map(w => { const l = lettering.find(x => x.id === w.id);
    return l ? { id: w.id, text: l.text, note: 'lettered by the bake in the town’s sign capitals, ink ' + l.ink + ' (the rig’s own words)', cornersPx: w.corners.map(px), boardPx: l.boardPx }
      : { id: w.id, text: '', note: 'blank in the picture: no words for it yet', cornersPx: w.corners ? w.corners.map(px) : null }; });
  return { w: c.w, h: c.h, rgba, night, lights, pivot: [c.px, c.py], bounds: { x: [r2(x0), r2(x1)], y: [r2(y0), r2(y1)], z: [0, r2(z1)] }, anchors, words, footprint: SP.footprint(P.piece)[0], piece: SP.PIECES[P.piece] }; }
const inkOf = WH.inkOf;

// ---- metas: a single sprite, its pivot the ground point -------------------------------------------------------------------------------
const hex = (n) => crypto.randomBytes(n).toString('hex'), int64 = () => crypto.randomBytes(8).readBigInt64LE().toString();
const readOr = (f) => fs.existsSync(f) ? fs.readFileSync(f, 'utf8').replace(/\r\n/g, '\n') : null;
function spriteMeta(old, sprite, w, h, pvx, pvy) {
  const guid = old ? old.match(/^guid: ([0-9a-f]{32})/m)[1] : hex(16), spriteID = old ? old.match(/^      spriteID: ([0-9a-f]{32})/m)[1] : hex(16), internalID = old ? old.match(/^      internalID: (-?\d+)/m)[1] : int64();
  const tableID = internalID, sheetID = old ? old.match(/^    spriteID: ([0-9a-f]{32})/m)[1] : hex(16), num = (v) => (+v).toFixed(8).replace(/0+$/, '').replace(/\.$/, '');
  const plat = (target) => ['  - serializedVersion: 4', '    buildTarget: ' + target, '    maxTextureSize: ' + CAP, '    resizeAlgorithm: 0', '    textureFormat: -1', '    textureCompression: 0', '    compressionQuality: 50', '    crunchedCompression: 0',
    '    allowsAlphaSplitting: 0', '    overridden: 0', '    ignorePlatformSupport: 0', '    androidETC2FallbackOverride: 0', '    forceMaximumCompressionQuality_BC6H_BC7: 0'];
  return ['fileFormatVersion: 2', 'guid: ' + guid, 'TextureImporter:', '  internalIDToNameTable:', '  - first:', '      213: ' + tableID, '    second: ' + sprite, '  externalObjects: {}', '  serializedVersion: 13', '  mipmaps:', '    mipMapMode: 0',
    '    enableMipMap: 0', '    sRGBTexture: 1', '    linearTexture: 0', '    fadeOut: 0', '    borderMipMap: 0', '    mipMapsPreserveCoverage: 0', '    alphaTestReferenceValue: 0.5', '    mipMapFadeDistanceStart: 1', '    mipMapFadeDistanceEnd: 3', '  bumpmap:',
    '    convertToNormalMap: 0', '    externalNormalMap: 0', '    heightScale: 0.25', '    normalMapFilter: 0', '    flipGreenChannel: 0', '  isReadable: 0', '  streamingMipmaps: 0', '  streamingMipmapsPriority: 0', '  vTOnly: 0', '  ignoreMipmapLimit: 0',
    '  grayScaleToAlpha: 0', '  generateCubemap: 6', '  cubemapConvolution: 0', '  seamlessCubemap: 0', '  textureFormat: 1', '  maxTextureSize: ' + CAP, '  textureSettings:', '    serializedVersion: 2', '    filterMode: 0', '    aniso: 1', '    mipBias: 0',
    '    wrapU: 1', '    wrapV: 1', '    wrapW: 1', '  nPOTScale: 0', '  lightmap: 0', '  compressionQuality: 50', '  spriteMode: 2', '  spriteExtrude: 1', '  spriteMeshType: 0', '  alignment: 9', '  spritePivot: {x: 0.5, y: 0.5}', '  spritePixelsToUnits: ' + PPU,
    '  spriteBorder: {x: 0, y: 0, z: 0, w: 0}', '  spriteGenerateFallbackPhysicsShape: 1', '  alphaUsage: 1', '  alphaIsTransparency: 1', '  spriteTessellationDetail: -1', '  textureType: 8', '  textureShape: 1', '  singleChannelComponent: 0', '  flipbookRows: 1',
    '  flipbookColumns: 1', '  maxTextureSizeSet: 0', '  compressionQualitySet: 0', '  textureFormatSet: 0', '  ignorePngGamma: 0', '  applyGammaDecoding: 0', '  swizzle: 50462976', '  cookieLightType: 0', '  platformSettings:',
    ...plat('DefaultTexturePlatform'), ...plat('Standalone'), ...plat('iOS'), '  spriteSheet:', '    serializedVersion: 2', '    sprites:', '    - serializedVersion: 2', '      name: ' + sprite, '      rect:', '        serializedVersion: 2', '        x: 0', '        y: 0',
    '        width: ' + w, '        height: ' + h, '      alignment: 9', '      pivot: {x: ' + num(pvx) + ', y: ' + num(pvy) + '}', '      border: {x: 0, y: 0, z: 0, w: 0}', '      customData: ', '      outline: []', '      physicsShape: []', '      tessellationDetail: 0',
    '      bones: []', '      spriteID: ' + spriteID, '      internalID: ' + internalID, '      vertices: []', '      indices: ', '      edges: []', '      weights: []', '    outline: []', '    customData: ', '    physicsShape: []', '    bones: []', '    spriteID: ' + sheetID,
    '    internalID: 0', '    vertices: []', '    indices: ', '    edges: []', '    weights: []', '    secondaryTextures: []', '    spriteCustomMetadata:', '      entries: []', '    nameFileIdTable:', '      ' + sprite + ': ' + internalID, '  mipmapLimitGroupName: ',
    '  pSDRemoveMatte: 0', '  userData: ', '  assetBundleName: ', '  assetBundleVariant: ', ''].join('\n');
}
const textMeta = (old) => old || ['fileFormatVersion: 2', 'guid: ' + hex(16), 'TextScriptImporter:', '  externalObjects: {}', '  userData: ', '  assetBundleName: ', '  assetBundleVariant: ', ''].join('\n');
const folderMeta = (old) => old || ['fileFormatVersion: 2', 'guid: ' + hex(16), 'folderAsset: yes', 'DefaultImporter:', '  externalObjects: {}', '  userData: ', '  assetBundleName: ', '  assetBundleVariant: ', ''].join('\n');

function build() { const ctx = host(), files = {}, rows = [];
  for (const P of PICTURES) { const d = draw(ctx, P), bytes = PNG.encode(d.w, d.h, d.rgba), upx = d.pivot[0] / d.w, upy = (d.h - d.pivot[1]) / d.h;
    files[P.file + '.png'] = { bytes, meta: (old) => spriteMeta(old, P.file, d.w, d.h, upx, upy) };
    if (d.night) { const nb = PNG.encode(d.w, d.h, d.night.rgba); files[P.file + '_night.png'] = { bytes: nb, meta: (old) => spriteMeta(old, P.file + '_night', d.w, d.h, upx, upy) }; }
    files[P.file + '.json'] = { text: JSON.stringify({ schema: 'hidden-harbours/nmc-main-street-shop@1', generatedBy: KIT + '/bake.cjs', sprite: P.file + '.png', kind: P.kind, building: P.id, scene: 'keyscene.nmc_main_street', piece: P.piece, name: d.piece.name,
      units: 'metres, the building’s own frame: +x right, +y the street side, +z up; the pivot is the middle of the footprint on the ground (a room: on its floor). At dir ' + DIR + ' the street side faces the camera, so +x is to the picture’s left.',
      ppu: PPU, dir: DIR, w: d.w, h: d.h, pivotPx: d.pivot, pivotUnity: [r2(upx * 1e4) / 1e4, r2(upy * 1e4) / 1e4], footprint: d.footprint, bounds: d.bounds, anchors: d.anchors, words: d.words, lights: d.lights, night: d.night ? { sprite: P.file + '_night.png', litPixels: d.night.lit, sky: SKY_NIGHT, note: 'the windows lit and the door lamp on, over the picture from dusk to dawn (the set piece’s lamp rule); same size and pivot' } : null, notes: d.piece.notes || '' }, null, 1) + '\n' };
    rows.push({ file: P.file + '.png', sidecar: P.file + '.json', kind: P.kind, building: P.id, piece: P.piece, dir: DIR, w: d.w, h: d.h, pivotPx: d.pivot, footprintWidthMetres: r2(d.footprint[1][0] - d.footprint[0][0]), footprintDepthMetres: r2(d.footprint[2][1] - d.footprint[1][1]), pngBytes: bytes.length }); }
  files['nmcMainStreetShops.contract.json'] = { text: JSON.stringify({ note: 'GENERATED by ' + KIT + '/bake.cjs. Do not hand-edit: re-bake.', ppu: PPU, dir: DIR, scene: 'keyscene.nmc_main_street', roomsVersion: ctx.NmcMainStreetRooms.VERSION,
    sources: CHAIN.map(f => ({ path: f, sha256Lf: lfSha(f) })), letterer: { path: 'docs/art/rigs/nmc-wholesale-homes-kit/bake.cjs', sha256Lf: lfSha('docs/art/rigs/nmc-wholesale-homes-kit/bake.cjs') }, pictures: rows }, null, 1) + '\n' };
  return files; }
function main() { const files = build(), dir = path.join(ROOT, OUT); let differ = 0;
  if (!CHECK) { fs.mkdirSync(dir, { recursive: true }); fs.writeFileSync(dir + '.meta', folderMeta(readOr(dir + '.meta'))); }
  for (const [name, f] of Object.entries(files)) { const file = path.join(dir, name), now = f.bytes || Buffer.from(f.text, 'utf8'), old = fs.existsSync(file) ? fs.readFileSync(file) : null, same = old && Buffer.compare(old, now) === 0;
    if (CHECK) { if (!same) { differ++; console.log('DIFFERS ' + name); } continue; }
    fs.writeFileSync(file, now); fs.writeFileSync(file + '.meta', f.meta ? f.meta(readOr(file + '.meta')) : textMeta(readOr(file + '.meta'))); console.log((same ? 'same  ' : 'WROTE ') + name + ' ' + now.length + ' bytes'); }
  if (!CHECK) for (const f of fs.readdirSync(dir)) if (!f.endsWith('.meta') && !files[f]) { fs.unlinkSync(path.join(dir, f)); if (fs.existsSync(path.join(dir, f + '.meta'))) fs.unlinkSync(path.join(dir, f + '.meta')); console.log('REMOVED ' + f); }
  console.log(Object.keys(files).length + ' files' + (CHECK ? ', ' + differ + ' differ' : '')); if (CHECK && differ) process.exit(1); }
if (require.main === module) main();
module.exports = { build, OUT, KIT, ROOT, PICTURES };
