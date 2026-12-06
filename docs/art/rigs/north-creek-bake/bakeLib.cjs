'use strict';
/* bakeLib.cjs: what the north creek and campground bakes share. Node 18+, built-ins only.
   load(extra)        one vm context with the sky, the light pass, the stores' builder, the set pieces kit, then each file in extra
   png / readPng      an RGBA PNG out and in (8 bit, colour type 6, any filter)
   spriteMeta         a single-sprite .meta (PPU 32, point, uncompressed); a re-bake keeps the GUID and sprite ids and moves only rect and pivot
   scenePieces(file)  a key scene record's pieces: id, kind, kit, piece, at, z, dir, sortY, the rig options (no nmc.* notes)            */
const fs = require('fs'), path = require('path'), vm = require('vm'), zlib = require('zlib'), crypto = require('crypto');
const RIGS = path.resolve(__dirname, '..'), ROOT = path.resolve(RIGS, '../../..');
const BASE = ['nmc-set-pieces-kit/lib/weatherSky.js', 'nmc-set-pieces-kit/lib/coastalPass.js', 'nmc-set-pieces-kit/nmcSetPieces.js', 'plaza-stores/nmcStores.js'];
const BAKE_SKY = { time: 14, cloud: 0.1, wind: 0.3 }, NIGHT_SKY = { time: 22.5, cloud: 0.05 };
function load(extra) { const ctx = vm.createContext({ console }), files = BASE.concat(extra || []);
  for (const f of files) vm.runInContext(fs.readFileSync(path.join(RIGS, f), 'utf8'), ctx, { filename: f });
  ctx.__files = files; return ctx; }
const sha = (b) => crypto.createHash('sha256').update(b).digest('hex');
const shaLf = (file) => sha(Buffer.from(fs.readFileSync(file, 'utf8').replace(/\r\n/g, '\n')));

const crcT = (() => { const t = new Int32Array(256); for (let n = 0; n < 256; n++) { let c = n; for (let k = 0; k < 8; k++) c = c & 1 ? 0xedb88320 ^ (c >>> 1) : c >>> 1; t[n] = c; } return t; })();
const crc = (b) => { let c = -1; for (let i = 0; i < b.length; i++) c = crcT[(c ^ b[i]) & 255] ^ (c >>> 8); return (c ^ -1) >>> 0; };
const chunk = (type, data) => { const len = Buffer.alloc(4); len.writeUInt32BE(data.length); const td = Buffer.concat([Buffer.from(type), data]), c = Buffer.alloc(4); c.writeUInt32BE(crc(td)); return Buffer.concat([len, td, c]); };
function png(w, h, rgba) { const src = Buffer.from(rgba.buffer, rgba.byteOffset, rgba.byteLength), raw = Buffer.alloc((w * 4 + 1) * h);
  for (let y = 0; y < h; y++) src.copy(raw, y * (w * 4 + 1) + 1, y * w * 4, (y + 1) * w * 4);
  const head = Buffer.alloc(13); head.writeUInt32BE(w); head.writeUInt32BE(h, 4); head[8] = 8; head[9] = 6;
  return Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', head), chunk('IDAT', zlib.deflateSync(raw, { level: 9 })), chunk('IEND', Buffer.alloc(0))]); }
function readPng(buf) { let p = 8, w = 0, h = 0; const idat = [];
  while (p < buf.length) { const len = buf.readUInt32BE(p), type = buf.toString('latin1', p + 4, p + 8), d = buf.subarray(p + 8, p + 8 + len); p += 12 + len;
    if (type === 'IHDR') { w = d.readUInt32BE(0); h = d.readUInt32BE(4); if (d[8] !== 8 || d[9] !== 6) throw new Error('readPng: only 8 bit RGBA'); } else if (type === 'IDAT') idat.push(d); }
  const raw = zlib.inflateSync(Buffer.concat(idat)), out = new Uint8Array(w * h * 4), bpp = 4, st = w * 4;
  for (let y = 0; y < h; y++) { const f = raw[y * (st + 1)], r0 = y * (st + 1) + 1, o0 = y * st;
    for (let x = 0; x < st; x++) { const a = x >= bpp ? out[o0 + x - bpp] : 0, b = y ? out[o0 - st + x] : 0, c = x >= bpp && y ? out[o0 - st + x - bpp] : 0; let v = raw[r0 + x];
      if (f === 1) v += a; else if (f === 2) v += b; else if (f === 3) v += (a + b) >> 1; else if (f === 4) { const q = a + b - c, pa = Math.abs(q - a), pb = Math.abs(q - b), pc = Math.abs(q - c); v += pa <= pb && pa <= pc ? a : pb <= pc ? b : c; }
      out[o0 + x] = v & 255; } }
  return { w, h, rgba: out }; }

const hex = (n) => crypto.randomBytes(n).toString('hex'), int64 = () => crypto.randomBytes(8).readBigInt64LE().toString();
const fnum = (v) => (+v).toFixed(8).replace(/0+$/, '').replace(/\.$/, '');
function spriteMeta(old, sprite, w, h, pvx, pvy) {
  const guid = old ? old.match(/^guid: ([0-9a-f]{32})/m)[1] : hex(16), spriteID = old ? old.match(/^      spriteID: ([0-9a-f]{32})/m)[1] : hex(16);
  const internalID = old ? old.match(/^      internalID: (-?\d+)/m)[1] : int64(), tableID = old ? old.match(/^      213: (-?\d+)/m)[1] : int64(), sheetID = old ? old.match(/^    spriteID: ([0-9a-f]{32})/m)[1] : hex(16);
  const plat = (target, max, comp) => ['  - serializedVersion: 4', '    buildTarget: ' + target, '    maxTextureSize: ' + max, '    resizeAlgorithm: 0', '    textureFormat: -1',
    '    textureCompression: ' + comp, '    compressionQuality: 50', '    crunchedCompression: 0', '    allowsAlphaSplitting: 0', '    overridden: 0', '    ignorePlatformSupport: 0',
    '    androidETC2FallbackOverride: 0', '    forceMaximumCompressionQuality_BC6H_BC7: 0'];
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
    '        width: ' + w, '        height: ' + h, '      alignment: 9', '      pivot: {x: ' + fnum(pvx) + ', y: ' + fnum(pvy) + '}', '      border: {x: 0, y: 0, z: 0, w: 0}', '      customData: ',
    '      outline: []', '      physicsShape: []', '      tessellationDetail: 0', '      bones: []', '      spriteID: ' + spriteID, '      internalID: ' + internalID, '      vertices: []',
    '      indices: ', '      edges: []', '      weights: []', '    outline: []', '    customData: ', '    physicsShape: []', '    bones: []', '    spriteID: ' + sheetID, '    internalID: 0',
    '    vertices: []', '    indices: ', '    edges: []', '    weights: []', '    secondaryTextures: []', '    spriteCustomMetadata:', '      entries: []', '    nameFileIdTable:',
    '      ' + sprite + ': ' + internalID, '  mipmapLimitGroupName: ', '  pSDRemoveMatte: 0', '  userData: ', '  assetBundleName: ', '  assetBundleVariant: ', ''].join('\n');
}
const textMeta = (old) => old || ['fileFormatVersion: 2', 'guid: ' + hex(16), 'TextScriptImporter:', '  externalObjects: {}', '  userData: ', '  assetBundleName: ', '  assetBundleVariant: ', ''].join('\n');
const folderMeta = (old) => old || ['fileFormatVersion: 2', 'guid: ' + hex(16), 'folderAsset: yes', 'DefaultImporter:', '  externalObjects: {}', '  userData: ', '  assetBundleName: ', '  assetBundleVariant: ', ''].join('\n');
const readOr = (f) => fs.existsSync(f) ? fs.readFileSync(f, 'utf8').replace(/\r\n/g, '\n') : null;

/* a key scene record's pieces, read as text (the record is Unity YAML; one piece starts at "  - Id:") */
function scenePieces(file) { const t = fs.readFileSync(file, 'utf8').replace(/\r\n/g, '\n'), parts = t.split('\n  - Id: ').slice(1), out = [];
  const unq = (v) => { v = v.replace(/\n\s+/g, ' ').trim(); if (v.startsWith("'") && v.endsWith("'")) v = v.slice(1, -1).replace(/''/g, "'"); else if (v.startsWith('"') && v.endsWith('"')) v = JSON.parse(v); return v; };
  const val = (v) => { if (v === 'true') return true; if (v === 'false') return false; if (v === 'null' || v === '') return null; if (/^-?\d+(\.\d+)?(e-?\d+)?$/.test(v)) return +v; if (/^[\[{"]/.test(v)) { try { return JSON.parse(v); } catch (e) { return v; } } return v; };
  for (const p of parts) { const end = p.search(/\n  [A-Za-z]/), body = end < 0 ? p : p.slice(0, end), g = (k) => { const m = new RegExp('\\n    ' + k + ': (.*(?:\\n      .*)*)').exec(body); return m ? unq(m[1]) : ''; };
    const at = /\n    At: \{x: (-?[\d.e-]+), y: (-?[\d.e-]+)\}/.exec(body), opts = {}, notes = {};
    for (const m of body.matchAll(/\n    - Key: (.*)\n      Value: ?(.*(?:\n        .*)*)/g)) { const k = m[1].trim(), v = val(unq(m[2])); if (k.startsWith('nmc.')) notes[k] = v; else opts[k] = v; }
    out.push({ id: body.split('\n')[0].trim(), kind: g('Kind'), owner: g('Owner'), kit: g('Kit'), piece: g('Piece'), at: at ? [+at[1], +at[2]] : null, z: +g('Z'), dir: +g('Dir'), sortY: +g('SortY'), hasSortY: g('HasSortY') === '1', standsOn: g('StandsOn'), opts, notes }); }
  return out; }
/* a stable short name for an option set: the same options always bake to the same file */
const optKey = (o) => sha(Buffer.from(JSON.stringify(Object.keys(o).sort().map(k => [k, o[k]])))).slice(0, 8);

module.exports = { RIGS, ROOT, BASE, BAKE_SKY, NIGHT_SKY, load, sha, shaLf, png, readPng, spriteMeta, textMeta, folderMeta, readOr, scenePieces, optKey };

/* ---- review sheets: sprites side by side at 1:1 texels on a flat ground, each over its name ------------------------------------------- */
const hexRgb = (h) => [parseInt(h.slice(1, 3), 16), parseInt(h.slice(3, 5), 16), parseInt(h.slice(5, 7), 16)];
function drawText(img, font, str, x, y, rgb) { str = String(str).toUpperCase(); for (let k = 0; k < str.length; k++) { const g = font[str[k]]; if (!g) continue;
  for (let r = 0; r < 7; r++) for (let c = 0; c < 5; c++) if ((g[r] >> (4 - c)) & 1) { const X = x + k * 6 + c, Y = y + r; if (X < 0 || Y < 0 || X >= img.w || Y >= img.h) continue; const a = (Y * img.w + X) * 4; img.rgba[a] = rgb[0]; img.rgba[a + 1] = rgb[1]; img.rgba[a + 2] = rgb[2]; img.rgba[a + 3] = 255; } } }
function blit(dst, src, x0, y0) { for (let y = 0; y < src.h; y++) for (let x = 0; x < src.w; x++) { const s = (y * src.w + x) * 4, al = src.rgba[s + 3]; if (!al) continue; const X = x0 + x, Y = y0 + y; if (X < 0 || Y < 0 || X >= dst.w || Y >= dst.h) continue;
  const d = (Y * dst.w + X) * 4, t = al / 255; dst.rgba[d] = dst.rgba[d] + (src.rgba[s] - dst.rgba[d]) * t; dst.rgba[d + 1] = dst.rgba[d + 1] + (src.rgba[s + 1] - dst.rgba[d + 1]) * t; dst.rgba[d + 2] = dst.rgba[d + 2] + (src.rgba[s + 2] - dst.rgba[d + 2]) * t; dst.rgba[d + 3] = 255; } }
/* items: [{ label, w, h, rgba }]; rows wrap at maxW; bg '#rrggbb' */
function sheet(items, o) { o = o || {}; const maxW = o.maxW || 1800, pad = 10, lab = 11, bg = hexRgb(o.bg || '#808080'), ink = o.ink ? hexRgb(o.ink) : [20, 20, 20], rows = []; let row = [], x = pad;
  for (const it of items) { const cw = Math.max(it.w, String(it.label || '').length * 6); if (row.length && x + cw + pad > maxW) { rows.push(row); row = []; x = pad; } row.push({ it, x, cw }); x += cw + pad; } if (row.length) rows.push(row);
  const W = Math.max(...rows.map(r => r[r.length - 1].x + r[r.length - 1].cw + pad)), hs = rows.map(r => Math.max(...r.map(q => q.it.h)) + lab + pad), H = hs.reduce((a, b) => a + b, pad) + (o.title ? 14 : 0);
  const img = { w: W, h: H, rgba: new Uint8Array(W * H * 4) }; for (let i = 0; i < W * H; i++) { img.rgba[i * 4] = bg[0]; img.rgba[i * 4 + 1] = bg[1]; img.rgba[i * 4 + 2] = bg[2]; img.rgba[i * 4 + 3] = 255; }
  let y = pad; if (o.title) { drawText(img, o.font, o.title, pad, y, ink); y += 14; }
  rows.forEach((r, k) => { const rh = hs[k] - lab - pad; for (const q of r) { blit(img, q.it, q.x, y + rh - q.it.h); if (o.font && q.it.label) drawText(img, o.font, q.it.label, q.x, y + rh + 3, ink); } y += hs[k]; });
  return img; }
function scaleUp(src, k) { const out = { w: src.w * k, h: src.h * k, rgba: new Uint8Array(src.w * k * src.h * k * 4) }; for (let y = 0; y < out.h; y++) for (let x = 0; x < out.w; x++) { const s = ((y / k | 0) * src.w + (x / k | 0)) * 4, d = (y * out.w + x) * 4; out.rgba[d] = src.rgba[s]; out.rgba[d + 1] = src.rgba[s + 1]; out.rgba[d + 2] = src.rgba[s + 2]; out.rgba[d + 3] = src.rgba[s + 3]; } return out; }
Object.assign(module.exports, { hexRgb, drawText, blit, sheet, scaleUp });
