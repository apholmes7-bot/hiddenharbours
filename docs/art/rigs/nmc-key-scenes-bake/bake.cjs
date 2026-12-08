'use strict';
/* bake.cjs: the gameplay sprites of Nine Mile Creek key scenes whose pieces the set pieces kit draws.
     node docs/art/rigs/nmc-key-scenes-bake/bake.cjs [outRoot]
   Node 18+, built-ins only. No Unity, no browser. For each scene in SCENES it reads the game's own record
   (Assets/_Project/Data/KeyScenes/KeyScene_nmc_<suffix>.asset), takes every piece whose Kit is NmcSetPieces, and renders
   it through the kit's own rasteriser at the record's facing and options, under the sky every Nine Mile Creek sheet uses
   (14:00, cloud 0.1, wind 0.3), unlit, ringless. It asks the kit for its flat-tone pass ({ flatPass: true }), so the render is the sprite, cropped to its
   pixels. Pieces that share a kit piece, a facing and options share one sprite. It writes, per scene:
     <Folder>/<sprite>.png        one sprite, 32 px = 1 m; its pivot is the piece's ground point (the record's At)
     <Folder>/<sprite>.png.meta   written once, with ids derived from the path; a re-bake changes only rect and pivot
     <Folder>/<Folder>.bake.json  the manifest: every sprite (size, pivot, pixel hash, who uses it), every placement (id, sprite,
                                  where, height, sort line, lights), the kit's gameplay for each sprite, the pinned inputs
   The kit is not copied: its three scripts are hashed into the manifest, and checks/check-bake.cjs holds them to the
   hashes the wharf's own bake pins. The Falls' water is the game's: the cascade is baked as rock only
   (NmcSetPieces.render, never NmcSetPieces.paint), and the bake refuses a sprite that carries a water material. */
const fs = require('fs'), path = require('path'), vm = require('vm'), zlib = require('zlib'), crypto = require('crypto');
const HERE = __dirname, RIGS = path.resolve(HERE, '..'), ROOT = path.resolve(RIGS, '../../..'), KIT = path.join(RIGS, 'nmc-set-pieces-kit');
const SCRIPTS = ['lib/weatherSky.js', 'lib/coastalPass.js', 'nmcSetPieces.js'];
const ART = 'Assets/_Project/Art/Sprites/NineMileCreek/KeyScenes', RECORDS = 'Assets/_Project/Data/KeyScenes';
const SCENES = [{ suffix: 'town_bridge', folder: 'TownBridge' }, { suffix: 'the_falls', folder: 'TheFalls' }];
const SKY = { time: 14, cloud: 0.1, wind: 0.3 }, PPU = 32, KIT_FAMILY = 'NmcSetPieces';
const SCHEMA = 'hidden-harbours/nmc-key-scene-bake@1';
const WATER_MATERIALS = ['foam', 'waterLip'];          // the kit's picture-only water ramps: never in a gameplay sprite
// lamp kind, cast colour and era for every placement that carries lights (the game lights each lamp; nothing is painted lit).
// First match on the placement id wins. A null colour keeps the colour the scene record gives the lamp.
const LAMPS = [
  { match: /^prop\.nmc_street_lamp_/, kind: 'sodium', colour: '#ff9a3c', era: 'mid' },          // Water Street's pole lamps
  { match: /./, kind: 'incandescent', colour: null, era: 'rustic' },                             // cast lanterns on the granite bridge, the boardwalks and the river deck
];
// Pictures held back until the kit draws them to the look rules. The bake writes no sprite and no placement for them; the
// manifest lists them under `held` with the reason and the ids that wait, and the scene step leaves those rows waiting.
// 1.4.0 empties it: the boardwalks lay their boards as long flat planks with a joint every six pixels (no ticks), their
// fascia, kerb and rail read as flat faces, and the river deck's patio bulbs are drawn unlit (the game lights them).
const HELD = {};
// The road to the river bridge on each bank. The bridge's picture is drawn squashed (ADR 0042: a plan metre north is
// sin 40 of a metre up the screen) while the road network lays the road in plan metres, so the drawn deck ends short of
// where the road ends on both banks. An approach is the bridge's own deck carried on from its drawn end to the road's end
// (the network's bridge seat), at the deck's height and width, overlapping the road by OVERLAP_M so no ground shows.
const NETWORK = 'Assets/_Project/Data/Terrain/NineMileCreekRoads/NineMileCreekRoadNetwork.json';
const APPROACHES = [{ scene: 'town_bridge', of: 'structure.nmc_route91_bridge', bridge: 'bridge.nmc_route91_river', piece: 'routeApproach',
  ends: [{ id: 'structure.nmc_route91_approach_south', side: -1 }, { id: 'structure.nmc_route91_approach_north', side: 1 }] }];
const OVERLAP_M = 0.5, LEN_STEP_M = 0.05, MIN_LEN_M = 0.5, SLEW_MIN_M = 0.25;
const KEYLINES = ['#1a1c22', '#101d21'];               // the retired outline colour and the kit's own keyline (ADR 0031)

const sha = (b) => crypto.createHash('sha256').update(b).digest('hex');
const shaLf = (file) => sha(Buffer.from(fs.readFileSync(file, 'utf8').replace(/\r\n/g, '\n')));
function load() {
  const ctx = vm.createContext({ console });
  for (const f of SCRIPTS) vm.runInContext(fs.readFileSync(path.join(KIT, f), 'utf8'), ctx, { filename: f });
  return ctx;
}

// ---- PNG (8-bit RGBA, filter 0 on every row: read() below decodes exactly what write() makes)
const crcT = (() => { const t = new Int32Array(256); for (let n = 0; n < 256; n++) { let c = n; for (let k = 0; k < 8; k++) c = c & 1 ? 0xedb88320 ^ (c >>> 1) : c >>> 1; t[n] = c; } return t; })();
const crc = (b) => { let c = -1; for (let i = 0; i < b.length; i++) c = crcT[(c ^ b[i]) & 255] ^ (c >>> 8); return (c ^ -1) >>> 0; };
const chunk = (type, data) => { const len = Buffer.alloc(4); len.writeUInt32BE(data.length); const td = Buffer.concat([Buffer.from(type), data]), c = Buffer.alloc(4); c.writeUInt32BE(crc(td)); return Buffer.concat([len, td, c]); };
function png(w, h, rgba) { const src = Buffer.from(rgba.buffer, rgba.byteOffset, rgba.byteLength), raw = Buffer.alloc((w * 4 + 1) * h);
  for (let y = 0; y < h; y++) src.copy(raw, y * (w * 4 + 1) + 1, y * w * 4, (y + 1) * w * 4);
  const head = Buffer.alloc(13); head.writeUInt32BE(w); head.writeUInt32BE(h, 4); head[8] = 8; head[9] = 6;
  return Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', head), chunk('IDAT', zlib.deflateSync(raw, { level: 9 })), chunk('IEND', Buffer.alloc(0))]); }
function readPng(buf) { const w = buf.readUInt32BE(16), h = buf.readUInt32BE(20); if (buf[24] !== 8 || buf[25] !== 6) throw new Error('not 8-bit RGBA'); const parts = [];
  for (let p = 8; p < buf.length;) { const len = buf.readUInt32BE(p), type = buf.toString('latin1', p + 4, p + 8); if (type === 'IDAT') parts.push(buf.subarray(p + 8, p + 8 + len)); p += 12 + len; }
  const raw = zlib.inflateSync(Buffer.concat(parts)), rgba = new Uint8Array(w * h * 4);
  for (let y = 0; y < h; y++) { if (raw[y * (w * 4 + 1)] !== 0) throw new Error('row filter is not 0'); raw.copy(rgba, y * w * 4, y * (w * 4 + 1) + 1, (y + 1) * (w * 4 + 1)); }
  return { w, h, rgba }; }

// ---- the record: a KeySceneDef asset, read as text (Unity YAML; only the fields a bake needs)
function scalar(text) { text = text.trim(); if (text.startsWith("'")) return text.slice(1, -1).replace(/''/g, "'"); if (text.startsWith('"')) return JSON.parse(text); return text; }
function jsonOr(text) { try { return JSON.parse(text); } catch (e) { return text; } }
function readRecord(file) {
  const lines = fs.readFileSync(file, 'utf8').replace(/\r\n/g, '\n').split('\n'), rec = { id: null, source: null, placed: null, pieces: [] };
  let cur = null, opt = null, pend = null, inPieces = false;
  const flush = () => { if (pend) { pend.set(scalar(pend.text)); pend = null; } };
  const open = (text, set) => { text = text.trim(); const q = text[0]; if ((q === "'" || q === '"') && !(text.length > 1 && text.endsWith(q) && !(q === "'" && /(^|[^'])('')*'$/.test(text) === false))) pend = { text, set, q }; else set(scalar(text)); };
  for (const line of lines) {
    if (pend) { if (/^\s{5,}\S/.test(line) || line.trim() === '') { pend.text += ' ' + line.trim(); if (line.trim().endsWith(pend.q)) flush(); continue; } flush(); }
    let m;
    if ((m = /^  (Id|Placed|Source): (.*)$/.exec(line)) && !inPieces) { const k = m[1].toLowerCase(); open(m[2], (v) => { rec[k] = v; }); continue; }
    if (/^  Pieces:/.test(line)) { inPieces = true; continue; }
    if (inPieces && /^  [A-Za-z]/.test(line)) { inPieces = false; continue; }
    if (!inPieces) continue;
    if ((m = /^  - Id: (.*)$/.exec(line))) { cur = { id: scalar(m[1]), options: {} }; rec.pieces.push(cur); opt = null; continue; }
    if ((m = /^    - Key: (.*)$/.exec(line))) { opt = scalar(m[1]); continue; }
    if ((m = /^      Value: ?(.*)$/.exec(line)) && opt != null) { const key = opt; open(m[1] === '' ? "''" : m[1], (v) => { cur.options[key] = v; }); continue; }
    if ((m = /^    (Kind|Kit|Piece|Z|Dir|HasSortY|SortY|Layer|Walk|StandsOn): ?(.*)$/.exec(line))) { const k = m[1]; open(m[2] === '' ? "''" : m[2], (v) => { cur[k] = v; }); continue; }
    if ((m = /^    At: \{x: (.*), y: (.*)\}$/.exec(line))) { cur.At = [+m[1], +m[2]]; continue; }
  }
  flush();
  for (const p of rec.pieces) { for (const k of ['Z', 'Dir', 'HasSortY', 'SortY']) p[k] = +p[k]; p.opts = {}; p.record = {};
    for (const [k, v] of Object.entries(p.options)) (k.startsWith('nmc.') ? p.record : p.opts)[k] = jsonOr(v); }
  // Source is a plain scalar Unity folds over indented lines
  const src = /^  Source: ([^\n]*(?:\n    \S[^\n]*)*)/m.exec(lines.join('\n')); if (src) rec.source = src[1].split('\n').map(l => l.trim()).join(' ');
  rec.placed = +rec.placed; return rec;
}

// ---- one sprite: the kit's render, cropped. specks counts the pixels left alone inside an untextured face (a check reads it)
function bakeSprite(ctx, piece, dir, opts) {
  const SP = ctx.NmcSetPieces, sky = ctx.WeatherSky.at(SKY), o = Object.assign({ sky, lit: 0, outline: false, flatPass: true }, opts);
  const r = SP.render(piece, dir, o);
  const mdl = r.frame.mdl, gb = r.frame.gb, water = new Set(WATER_MATERIALS.map(k => mdl.MI[k]).filter(i => i != null));
  for (let i = 0; i < r.w * r.h; i++) if (gb.a[i] && water.has(gb.mi[i])) throw new Error(piece + ': the render carries a water material; the game draws the water');
  const faces = mdl.faces, same = (i, j) => r.rgba[i * 4] === r.rgba[j * 4] && r.rgba[i * 4 + 1] === r.rgba[j * 4 + 1] && r.rgba[i * 4 + 2] === r.rgba[j * 4 + 2]; let specks = 0;
  for (let y = 1; y < r.h - 1; y++) for (let x = 1; x < r.w - 1; x++) { const i = y * r.w + x; if (!r.rgba[i * 4 + 3] || faces[gb.fid[i]].tex) continue;
    if ([i - 1, i + 1, i - r.w, i + r.w].every(j => r.rgba[j * 4 + 3] && gb.fid[j] === gb.fid[i] && !same(i, j))) specks++; }
  let x0 = r.w, y0 = r.h, x1 = -1, y1 = -1;
  for (let y = 0; y < r.h; y++) for (let x = 0; x < r.w; x++) if (r.rgba[(y * r.w + x) * 4 + 3]) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
  if (x1 < 0) throw new Error(piece + ': the render is empty');
  const w = x1 - x0 + 1, h = y1 - y0 + 1, rgba = new Uint8Array(w * h * 4);
  for (let y = 0; y < h; y++) rgba.set(r.rgba.subarray(((y + y0) * r.w + x0) * 4, ((y + y0) * r.w + x0 + w) * 4), y * w * 4);
  return { w, h, px: r.px - x0, py: r.py - y0, rgba, native: { w: r.w, h: r.h, px: r.px, py: r.py }, specks };
}

// ---- metas. Ids come from the asset path, so a fresh clone that re-bakes writes the same file.
const idHex = (key) => crypto.createHash('md5').update('nmc-key-scenes-bake:' + key).digest('hex');
const idInt = (key) => (BigInt('0x' + idHex(key).slice(0, 16)) & 0x7fffffffffffffffn).toString();
const num = (v) => (+v).toFixed(8).replace(/0+$/, '').replace(/\.$/, '');
function spriteMeta(assetPath, sprite, w, h, pvx, pvy) {
  const internalID = idInt(assetPath + '#sprite');
  const plat = (target) => ['  - serializedVersion: 4', '    buildTarget: ' + target, '    maxTextureSize: 4096', '    resizeAlgorithm: 0', '    textureFormat: -1',
    '    textureCompression: 0', '    compressionQuality: 50', '    crunchedCompression: 0', '    allowsAlphaSplitting: 0', '    overridden: 0', '    ignorePlatformSupport: 0',
    '    androidETC2FallbackOverride: 0', '    forceMaximumCompressionQuality_BC6H_BC7: 0'];
  return ['fileFormatVersion: 2', 'guid: ' + idHex(assetPath), 'TextureImporter:', '  internalIDToNameTable:', '  - first:', '      213: ' + internalID, '    second: ' + sprite,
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
const textMeta = (assetPath) => ['fileFormatVersion: 2', 'guid: ' + idHex(assetPath), 'TextScriptImporter:', '  externalObjects: {}', '  userData: ', '  assetBundleName: ', '  assetBundleVariant: ', ''].join('\n');
const folderMeta = (assetPath) => ['fileFormatVersion: 2', 'guid: ' + idHex(assetPath), 'folderAsset: yes', 'DefaultImporter:', '  externalObjects: {}', '  userData: ', '  assetBundleName: ', '  assetBundleVariant: ', ''].join('\n');

// ---- the road floor at a bridge seat: the network route that starts or ends there, its centre x at plan y and its width.
// The approach's painted lines run on into the floor's (its asphalt stays the bridge's, kerb to kerb).
function floorAt(net, seat, y) {
  for (const r of net.routes) for (const [i, j] of [[0, 1], [r.pts.length - 1, r.pts.length - 2]]) {
    const a = r.pts[i], b = r.pts[j]; if (!b || Math.hypot(a[0] - seat[0], a[1] - seat[1]) > 0.2) continue;
    const t = (y - a[1]) / (b[1] - a[1]); return { x: a[0] + (b[0] - a[0]) * t, w: r.w, route: r.id };
  }
  throw new Error(NETWORK + ': no route meets the bridge seat at ' + seat);
}

// ---- the approaches of a scene: where each stands, how long, against the network's road ends. Pure (no render).
function approaches(SP, scene, P) {
  const spec = APPROACHES.find(a => a.scene === scene.suffix); if (!spec) return [];
  const br = P.mine.find(p => p.id === spec.of); if (!br) throw new Error(spec.of + ': the bridge the approaches meet is not baked');
  if (br.Dir % 8 !== 0) throw new Error(spec.of + ': an approach is laid square to the map (rig dir 0); this bridge is turned');
  const net = JSON.parse(fs.readFileSync(path.join(ROOT, NETWORK), 'utf8')), nb = net.bridges.find(b => b.id === spec.bridge);
  if (!nb) throw new Error(NETWORK + ': no ' + spec.bridge);
  const B = SP.basis(0), d = SP.gameplay(br.Piece, br.opts).anchors.deck, road = d.roadway[1] - d.roadway[0], width = d.box[1] - d.box[0];
  return spec.ends.map(e => {
    const seat = [nb.a, nb.b].sort((u, v) => e.side * (v[1] - u[1]))[0];          // the seat on this bank: north is the larger y
    const groundY = br.At[1] + (e.side > 0 ? d.box[3] : d.box[2]) * B.se, edgeY = groundY + d.z * B.ce;
    const need = e.side * ((seat[1] + e.side * OVERLAP_M) - edgeY) / B.se;          // plan metres from the drawn deck end past the road end
    const len = Math.ceil(need / LEN_STEP_M - 1e-9) * LEN_STEP_M;
    if (len < MIN_LEN_M) return { id: e.id, side: e.side, meets: true, seat, edgeY: +edgeY.toFixed(3) };
    const fl = floorAt(net, seat, seat[1] + e.side * OVERLAP_M);                      // the road floor's centre and width where the approach ends
    const opts = { len: +len.toFixed(2), toward: -e.side, width, deck: d.z, road, farShift: Math.abs(fl.x - br.At[0]) < SLEW_MIN_M ? 0 : +(fl.x - br.At[0]).toFixed(2) };   // only the centre line slews (a tapered edge line stair-steps), and not for less than SLEW_MIN_M
    return { id: e.id, side: e.side, meets: false, of: spec.of, bridge: spec.bridge, piece: spec.piece, dir: 0, opts,
      at: [br.At[0], +groundY.toFixed(3)], seat, edgeY: +edgeY.toFixed(3), farY: +(edgeY + e.side * opts.len * B.se).toFixed(3) };
  });
}

// ---- a scene's plan: which sprites, who uses each. Pure (no render), so the check and the sheets share it.
const tail = (id) => id.replace(/^[a-z]+\./, '');
function plan(scene) {
  const recordPath = RECORDS + '/KeyScene_nmc_' + scene.suffix + '.asset', rec = readRecord(path.join(ROOT, recordPath));
  const mine = rec.pieces.filter(p => p.Kit.split(/[ .,(]/)[0] === KIT_FAMILY), groups = new Map();
  for (const p of mine) { const k = p.Piece + '|' + p.Dir + '|' + JSON.stringify(p.opts); if (!groups.has(k)) groups.set(k, []); groups.get(k).push(p); }
  const shared = new Map(), sprites = [];
  for (const g of groups.values()) { let name = tail(g[0].id);
    if (g.length > 1) { const n = (shared.get(g[0].Piece) || 0); shared.set(g[0].Piece, n + 1); name = 'nmc_' + g[0].Piece + '_' + String.fromCharCode(97 + n); }
    sprites.push({ sprite: name, piece: g[0].Piece, dir: g[0].Dir, opts: g[0].opts, usedBy: g }); }
  const held = sprites.filter(s => HELD[s.sprite]), heldIds = new Set(held.flatMap(s => s.usedBy.map(p => p.id)));
  return { scene, recordPath, rec, mine: mine.filter(p => !heldIds.has(p.id)), others: rec.pieces.filter(p => !mine.includes(p)), sprites: sprites.filter(s => !HELD[s.sprite]),
    held: held.map(s => ({ sprite: s.sprite, piece: s.piece, reason: HELD[s.sprite], ids: s.usedBy.map(p => p.id) })) };
}

const lean = (g) => { const a = JSON.parse(JSON.stringify(g.anchors)); delete a.px; for (const w of a.words || []) delete w.cornersPx;
  return { id: g.id, layer: g.layer, walk: g.walk, mount: g.mount, bounds: g.bounds, colliders: g.colliders, anchors: a, light: g.light, notes: g.notes, extra: Object.fromEntries(Object.entries(g).filter(([k]) => ['bridge'].includes(k))) }; };
// the bridge's deck, in the record's frame at its facing: what drives, what walks, what blocks, and how high
function surfaces(SP, s, g) {
  const d = g.anchors.deck; if (!d || !d.box || !d.roadway) return [];
  const at = s.usedBy[0].At, B = SP.basis(s.dir), W = (x, y) => [+(at[0] + x * B.ct - y * B.st).toFixed(3), +(at[1] + x * B.st + y * B.ct).toFixed(3)];
  const strip = (use, x0, x1) => ({ use, heightM: d.z, polygon: [W(x0, d.box[2]), W(x1, d.box[2]), W(x1, d.box[3]), W(x0, d.box[3])] });
  return [strip('drive', d.roadway[0], d.roadway[1]), ...d.sidewalks.map(q => strip('walk', q[0], q[1])),
    strip('block', d.box[0], d.sidewalks[0][0]), strip('block', d.sidewalks[1][1], d.box[1])];
}

function lampOf(p) { const L = p.record['nmc.lights']; if (!L || !L.length) return { lampKind: '', lampColour: '', era: '' };
  const r = LAMPS.find(q => q.match.test(p.id)); return { lampKind: r.kind, lampColour: r.colour || L[0].colour, era: r.era }; }
function bakeScene(ctx, scene, outRoot, log) {
  const SP = ctx.NmcSetPieces, P = plan(scene), folder = ART + '/' + scene.folder, dir = path.join(outRoot, folder);
  fs.mkdirSync(dir, { recursive: true });
  const manifest = { schema: SCHEMA, scene: P.rec.id, record: P.recordPath, recordSource: P.rec.source, recordPlaced: P.rec.placed,
    kit: { folder: 'docs/art/rigs/nmc-set-pieces-kit', global: 'NmcSetPieces', version: SP.VERSION, scripts: SCRIPTS.map(f => ({ path: f, sha256Lf: shaLf(path.join(KIT, f)) })) },
    bake: { sky: SKY, lit: 0, outline: false, ppu: PPU, elevationDeg: 40 },
    folder, held: P.held, sprites: [], placements: [], gameplay: [], approaches: [], otherKits: P.others.map(p => ({ id: p.id, kit: p.Kit, piece: p.Piece })) };
  for (const s of P.sprites) {
    const b = bakeSprite(ctx, s.piece, s.dir, s.opts), file = s.sprite + '.png', asset = folder + '/' + file, g = SP.gameplay(s.piece, s.opts);
    fs.writeFileSync(path.join(dir, file), png(b.w, b.h, b.rgba));
    fs.writeFileSync(path.join(dir, file + '.meta'), spriteMeta(asset, s.sprite, b.w, b.h, b.px / b.w, (b.h - b.py) / b.h));
    manifest.sprites.push({ sprite: s.sprite, file, guid: idHex(asset), spriteFileId: idInt(asset + '#sprite'), piece: s.piece, dir: s.dir, optionsJson: JSON.stringify(s.opts),
      w: b.w, h: b.h, pivotX: b.px, pivotY: b.py, rgbaSha256: sha(Buffer.from(b.rgba)), usedBy: s.usedBy.map(p => p.id) });
    manifest.gameplay.push({ sprite: s.sprite, piece: s.piece, sidecar: 'docs/art/rigs/nmc-set-pieces-kit/gameplay/' + s.piece + '.gameplay.json', ...lean(g), surfaces: surfaces(SP, s, g) });
    for (const p of s.usedBy) manifest.placements.push({ id: p.id, sprite: s.sprite, piece: p.Piece, atX: p.At[0], atY: p.At[1], z: p.Z, dir: p.Dir, hasSortY: p.HasSortY, sortY: p.SortY, layer: p.Layer, standsOn: p.StandsOn,
      walk: p.Walk, lightsJson: p.record['nmc.lights'] ? JSON.stringify(p.record['nmc.lights']) : '', emits: p.record['nmc.emits'] || '', ...lampOf(p) });
    if (log) log(P.rec.id + '  ' + file + '  ' + b.w + 'x' + b.h + '  pivot ' + b.px + ',' + b.py + '  used by ' + s.usedBy.length);
  }
  manifest.placements.sort((a, b) => P.mine.findIndex(p => p.id === a.id) - P.mine.findIndex(p => p.id === b.id));
  // the approaches: a sprite each, placed by their own scene step (22), never by the record (they are not its rows)
  for (const a of approaches(SP, scene, P)) {
    if (a.meets) { manifest.approaches.push({ id: a.id, meets: true, seatX: a.seat[0], seatY: a.seat[1], deckEdgeY: a.edgeY }); continue; }
    const name = tail(a.id), b = bakeSprite(ctx, a.piece, a.dir, a.opts), file = name + '.png', asset = folder + '/' + file;
    fs.writeFileSync(path.join(dir, file), png(b.w, b.h, b.rgba));
    fs.writeFileSync(path.join(dir, file + '.meta'), spriteMeta(asset, name, b.w, b.h, b.px / b.w, (b.h - b.py) / b.h));
    manifest.approaches.push({ id: a.id, meets: false, of: a.of, bridge: a.bridge, sprite: name, file, guid: idHex(asset), spriteFileId: idInt(asset + '#sprite'), piece: a.piece, dir: a.dir,
      optionsJson: JSON.stringify(a.opts), w: b.w, h: b.h, pivotX: b.px, pivotY: b.py, rgbaSha256: sha(Buffer.from(b.rgba)),
      atX: a.at[0], atY: a.at[1], seatX: a.seat[0], seatY: a.seat[1], deckEdgeY: a.edgeY, farEdgeY: a.farY, topY: +(a.at[1] + b.py / PPU).toFixed(4) });
    if (log) log(P.rec.id + '  ' + file + '  ' + b.w + 'x' + b.h + '  approach ' + a.opts.len + ' m');
  }
  const mf = scene.folder + '.bake.json';
  fs.writeFileSync(path.join(dir, mf), JSON.stringify(manifest, null, 1) + '\n');
  fs.writeFileSync(path.join(dir, mf + '.meta'), textMeta(folder + '/' + mf));
  fs.writeFileSync(path.join(outRoot, folder + '.meta'), folderMeta(folder));
  const top = path.join(outRoot, ART + '.meta'); if (!fs.existsSync(top)) fs.writeFileSync(top, folderMeta(ART));
  return manifest;
}

if (require.main === module) {
  const outRoot = path.resolve(process.argv[2] || ROOT), ctx = load(), t0 = Date.now();
  for (const scene of SCENES) { const m = bakeScene(ctx, scene, outRoot, console.log); console.log('WROTE ' + m.folder + ': ' + m.sprites.length + ' sprites for ' + m.placements.length + ' placements'); }
  console.log('DONE in ' + ((Date.now() - t0) / 1000).toFixed(1) + ' s');
}
module.exports = { HELD, APPROACHES, NETWORK, OVERLAP_M, approaches, LAMPS, ROOT, KIT, ART, RECORDS, SCENES, SCRIPTS, SKY, PPU, SCHEMA, KEYLINES, WATER_MATERIALS, load, plan, bakeSprite, bakeScene, readRecord, png, readPng, sha, shaLf, spriteMeta, idHex, idInt };
