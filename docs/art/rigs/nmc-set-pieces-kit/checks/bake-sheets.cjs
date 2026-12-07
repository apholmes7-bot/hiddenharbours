'use strict';
/* bake-sheets.cjs — the kit's sheets, baked with node. Node 18+, built-ins only.
     node docs/art/rigs/nmc-set-pieces-kit/checks/bake-sheets.cjs           write every output below
     node docs/art/rigs/nmc-set-pieces-kit/checks/bake-sheets.cjs --check   write nothing; one PASS or FAIL line per file
   It draws through the same three scripts, the same sky and the same cell rule the editor's baker uses, so a sheet
   written here is pixel for pixel the sheet the editor writes.

   THE WHARF (keyscene.nmc_wharf), the six pieces of nmcSetPieces.today.json:
     the today file (script hashes and gameplay blocks; scene options kept), the six sheets, the contract, and in each
     existing sheet .meta and SetPieceDef only the numbers a changed drawing moves (cell boxes, pivots, word corners,
     the gameplay block). GUIDs, sprite ids and every other line stay as they are.
   THE LANDING (keyscene.nmc_landing), its four set pieces at the kit's defaults:
     nmcLanding.today.json, four sheets, nmcLanding.contract.json, a .meta for each new file (written once, never
     rewritten), and a SetPieceDef with frames for the three pieces the landing owns. The bench keeps its frameless
     record (another scene owns it); its sheet is baked here ready for it.                                             */
const fs = require('fs'), path = require('path'), vm = require('vm'), crypto = require('crypto');
const PNG = require('./png.cjs');
const KIT = path.resolve(__dirname, '..'), ROOT = path.resolve(KIT, '../../../..');
const SCRIPTS = ['lib/weatherSky.js', 'lib/coastalPass.js', 'nmcSetPieces.js'];
const FACINGS = 8, CAP = 4096, SKY = { time: 14, cloud: 0.1, wind: 0.3 };
const ART = 'Assets/_Project/Art/Sprites/NineMileCreek', DEFS = 'Assets/_Project/Data/SetPieces';
const LEDGER = 'Assets/Tests/EditMode/Fixtures/DefIdentityAdditions';
const WHARF = { folder: ART + '/SetPieces', today: 'nmcSetPieces.today.json', contract: 'nmcSetPieces.contract.json', sheet: k => 'SetPiece_' + k, def: k => DEFS + '/SetPiece_' + k + '.asset' };
const LANDING = { folder: ART + '/Landing', today: 'nmcLanding.today.json', contract: 'nmcLanding.contract.json', sheet: k => 'SetPiece_nmc_' + k, def: k => DEFS + '/SetPiece_nmc_' + k + '.asset',
  scene: 'keyscene.nmc_landing', record: 'Assets/_Project/Data/KeyScenes/KeyScene_nmc_landing.asset',
  keys: ['crossingBoard', 'barStake', 'lifeRingPost', 'bench'], owned: ['crossingBoard', 'barStake', 'lifeRingPost'] };
const TODAY_SCHEMA = 'hidden-harbours/nmc-set-pieces-today@1', CONTRACT_SCHEMA = 'hidden-harbours/nmc-set-pieces-contract@1';

const abs = p => path.join(ROOT, p), lf = s => s.replace(/\r\n/g, '\n');
const sha = b => crypto.createHash('sha256').update(b).digest('hex');
const ctx = vm.createContext({ console });
for (const f of SCRIPTS) vm.runInContext(fs.readFileSync(path.join(KIT, f), 'utf8'), ctx, { filename: f });
const SP = ctx.NmcSetPieces, WS = ctx.WeatherSky, sky = WS.at(SKY);
const scriptHashes = () => SCRIPTS.map(f => ({ path: f, sha256Lf: sha(Buffer.from(lf(fs.readFileSync(path.join(KIT, f), 'utf8')))) }));
const same = (a, b) => JSON.stringify(a) === JSON.stringify(b);
// a float as Unity writes it: the shortest decimal that reads back to the same 32-bit value
function f32(v) { const t = Math.fround(v); if (Object.is(t, -0) || t === 0) return '0'; for (let p = 1; p <= 9; p++) { const s = String(parseFloat(t.toPrecision(p))); if (Math.fround(parseFloat(s)) === t) return s; } return String(t); }
const ascii = s => s.replace(/[\u0080-￿]/g, c => '\\u' + c.charCodeAt(0).toString(16).padStart(4, '0'));

// ---- outputs: collected, then written or compared ----------------------------------------------------------------------
const CHECK = process.argv.includes('--check');
let rows = 0, bad = 0;
const row = (ok, id, msg) => { rows++; if (!ok) bad++; console.log((ok ? 'PASS' : 'FAIL') + '  ' + id + (msg ? '  ' + msg : '')); };
function text(file, want, once) {
  const have = fs.existsSync(abs(file)) ? fs.readFileSync(abs(file), 'utf8') : null;
  if (CHECK) return row(once ? have !== null : have === want, file, once ? 'present (written once, never rewritten)' : 'is the kit’s output, byte for byte');
  if (once && have !== null) return;
  if (have !== want) { fs.mkdirSync(path.dirname(abs(file)), { recursive: true }); fs.writeFileSync(abs(file), want); console.log('WROTE  ' + file); }
}
function image(file, rgba, w, h) {
  let equal = false;
  if (fs.existsSync(abs(file))) { const d = PNG.decode(fs.readFileSync(abs(file))); equal = d.w === w && d.h === h && Buffer.compare(Buffer.from(d.rgba), Buffer.from(rgba)) === 0; }
  if (CHECK) return row(equal, file, w + 'x' + h + ', every pixel the kit’s');
  if (!equal) { fs.mkdirSync(path.dirname(abs(file)), { recursive: true }); fs.writeFileSync(abs(file), PNG.encode(rgba, w, h)); console.log('WROTE  ' + file + '  ' + w + 'x' + h); }
}

// ---- one sheet, by the editor baker's rule: each cell is its ink seeded at its pivot; the grid is the widest that fits -------
const SIGN_EMITTER = 'neon';   // the emitter name a rig gives a lit sign's tubes
function bakeSheet(piece, sheetName, lit, outline) {
  const variants = [piece, ...piece.variants], cells = []; let cellW = 0, cellH = 0;
  for (const V of variants) for (let frame = 0; frame < FACINGS; frame++) {
    const dir = (FACINGS - frame) % FACINGS, r = SP.render(piece.key, dir, Object.assign({ sky, lit, outline }, V.options)), c = V.gameplay.cells[dir];
    if (c.dir !== dir || c.w !== r.w || c.h !== r.h || c.pivot[0] !== r.px || c.pivot[1] !== r.py) throw new Error(piece.key + ' dir ' + dir + ': the render is not the cell its gameplay block names');
    let x0 = r.w, y0 = r.h, x1 = -1, y1 = -1, opaque = 0;
    for (let y = 0; y < r.h; y++) for (let x = 0; x < r.w; x++) { const a = r.rgba[(y * r.w + x) * 4 + 3]; if (a) { if (x < x0) x0 = x; if (y < y0) y0 = y; if (x > x1) x1 = x; if (y > y1) y1 = y; } if (a === 255) opaque++; }
    if (x1 < 0) throw new Error(piece.key + ' dir ' + dir + ' draws nothing');
    x0 = Math.min(x0, r.px); y0 = Math.min(y0, r.py); x1 = Math.max(x1, r.px); y1 = Math.max(y1, r.py);
    cellW = Math.max(cellW, x1 - x0 + 1); cellH = Math.max(cellH, y1 - y0 + 1); cells.push({ r, dir, x0, y0, opaque });
  }
  let cols = 0, rowsN = 0;
  for (let c = cells.length; c >= 1; c--) if (cells.length % c === 0 && c * cellW <= CAP && (cells.length / c) * cellH <= CAP) { cols = c; rowsN = cells.length / c; break; }
  if (!cols) throw new Error(piece.key + ': no grid under the ' + CAP + ' px cap');
  const w = cols * cellW, h = rowsN * cellH, rgba = new Uint8Array(w * h * 4), frames = [];
  // a lit sign's glow picture: the same sheet, clear but for the sign's own emitter, in its flat bright colour (no halo)
  const sign = ((piece.gameplay.anchors || {}).signs || [])[0], glow = sign ? new Uint8Array(w * h * 4) : null, hex = sign ? parseInt(sign.colours[0].slice(1), 16) : 0;
  cells.forEach((c, i) => {
    const ox = (i % cols) * cellW, oy = Math.floor(i / cols) * cellH;
    for (let y = 0; y < cellH; y++) { const sy = c.y0 + y; if (sy >= c.r.h) continue;
      for (let x = 0; x < cellW; x++) { const sx = c.x0 + x; if (sx >= c.r.w) continue; const s = (sy * c.r.w + sx) * 4, d = ((oy + y) * w + ox + x) * 4; rgba[d] = c.r.rgba[s]; rgba[d + 1] = c.r.rgba[s + 1]; rgba[d + 2] = c.r.rgba[s + 2]; rgba[d + 3] = c.r.rgba[s + 3]; } }
    if (glow) { const fr = c.r.frame, want = fr.mdl.EI[SIGN_EMITTER]; if (want) for (let y = 0; y < cellH; y++) { const sy = c.y0 + y; if (sy >= c.r.h) continue;
        for (let x = 0; x < cellW; x++) { const sx = c.x0 + x; if (sx >= c.r.w) continue; const s = sy * c.r.w + sx; if (!fr.gb.a[s] || fr.gb.em[s] !== want) continue;
          const d = ((oy + y) * w + ox + x) * 4; glow[d] = hex >> 16; glow[d + 1] = (hex >> 8) & 255; glow[d + 2] = hex & 255; glow[d + 3] = 255; } } }
    frames.push({ cell: i, rigDir: c.dir, heading: -1, cropX: c.x0, cropY: c.y0, pivotX: c.r.px - c.x0, pivotY: c.r.py - c.y0, nativeW: c.r.w, nativeH: c.r.h, nativePivotX: c.r.px, nativePivotY: c.r.py, opaque: c.opaque });
  });
  return { rgba, w, h, glow, sign, entry: { key: piece.key, id: piece.id, sheet: sheetName, cells: cells.length, headings: 0, cellW, cellH, cols, rows: rowsN, sheetW: w, sheetH: h, frames,
    optionsJson: JSON.stringify(piece.gameplay.options), variants: piece.variants.map(v => v.name) } };
}
// the contract, laid out the way the editor's JSON writer lays it out
function contractText(pieces, todayText, lit, outline) {
  const B = SP.basis(0), c = { schema: CONTRACT_SCHEMA, importSizeCap: CAP, facings: FACINGS, pieces, kitVersion: SP.VERSION, todaySha256Lf: sha(Buffer.from(lf(todayText))),
    skyJson: JSON.stringify(SKY), bakedLit: '@f' + lit, outline, pixelsPerMetre: '@f' + SP.PPU, elevationDeg: '@f' + Math.round(Math.atan2(B.se, B.ce) * 180 / Math.PI * 1e6) / 1e6 };
  return JSON.stringify(c, null, 4).replace(/"@f(-?[\d.]+)"/g, (m, n) => n.includes('.') ? n : n + '.0') + '\n';
}

// ---- reading and correcting an existing .meta and SetPieceDef: numbers only ----------------------------------------------
function metaSprites(metaText) {
  const out = []; const re = /    - serializedVersion: 2\n      name: (\S+)\n      rect:\n        serializedVersion: 2\n        x: (\d+)\n        y: (\d+)\n        width: (\d+)\n        height: (\d+)\n      alignment: 9\n      pivot: \{x: ([^,]+), y: ([^}]+)\}/g;
  for (let m; (m = re.exec(metaText));) out.push({ name: m[1], x: +m[2], y: +m[3], w: +m[4], h: +m[5], px: m[6], py: m[7], at: m.index, len: m[0].length });
  return out;
}
const spriteBlock = (name, e, f) => { const col = f.cell % e.cols, r = Math.floor(f.cell / e.cols);
  return '    - serializedVersion: 2\n      name: ' + name + '\n      rect:\n        serializedVersion: 2\n        x: ' + col * e.cellW + '\n        y: ' + (e.sheetH - (r + 1) * e.cellH) + '\n        width: ' + e.cellW + '\n        height: ' + e.cellH +
    '\n      alignment: 9\n      pivot: {x: ' + f32(f.pivotX / e.cellW) + ', y: ' + f32(1 - f.pivotY / e.cellH) + '}'; };
function syncMeta(file, e) {
  let t = lf(fs.readFileSync(abs(file), 'utf8')); const have = metaSprites(t);
  if (have.length !== e.cells) throw new Error(file + ': ' + have.length + ' sprites for ' + e.cells + ' cells; slice it in the editor');
  for (let i = have.length - 1; i >= 0; i--) { const want = spriteBlock(e.sheet + '_' + i, e, e.frames[i]); if (have[i].name !== e.sheet + '_' + i) throw new Error(file + ': sprite order');
    t = t.slice(0, have[i].at) + want + t.slice(have[i].at + have[i].len); }
  text(file, t);
}
// a YAML double-quoted scalar on one or more folded lines, as Unity writes long strings
function yamlRead(s) { s = s.trim(); if (s[0] === "'") return s.slice(1, -1).replace(/''/g, "'"); if (s[0] !== '"') return s;
  let out = ''; const lines = s.slice(1, -1).split('\n').map((l, i) => i ? l.replace(/^ +/, '') : l);
  lines.forEach((l, i) => { const glued = /(^|[^\\])(\\\\)*\\$/.test(l); if (glued) l = l.slice(0, -1); if (l.startsWith('\\ ')) l = l.slice(1); out += l + (i === lines.length - 1 || glued ? '' : ' '); });
  return JSON.parse('"' + out.replace(/\\(x([0-9A-Fa-f]{2})|[\s\S])/g, (m, c, hex) => hex ? '\\u00' + hex : m) + '"'); }
const yamlWrite = s => '"' + ascii(JSON.stringify(s).slice(1, -1)) + '"';
const frameLines = (f, facing, sprite) => '  - Sprite: ' + sprite + '\n    RigDir: ' + f.rigDir + '\n    ShowFaces: ' + facing.showFaces + '\n    BearingDeg: ' + facing.bearingDeg + '\n    CameraSees: ' + facing.cameraSees +
  '\n    NativeSize: {x: ' + f.nativeW + ', y: ' + f.nativeH + '}\n    NativePivot: {x: ' + f.nativePivotX + ', y: ' + f.nativePivotY + '}\n    Crop: {x: ' + f.cropX + ', y: ' + f.cropY + '}\n    Pivot: {x: ' + f.pivotX + ', y: ' + f.pivotY + '}\n';
const v3 = p => '{x: ' + f32(p[0]) + ', y: ' + f32(p[1]) + ', z: ' + f32(p[2]) + '}';
function syncDef(file, piece, e) {
  let t = lf(fs.readFileSync(abs(file), 'utf8'));
  // frames: the sprite references stay; the numbers follow the contract
  const fm = /^  Frames:\n((?:  - Sprite: .*\n(?:    .*\n)+)+)/m.exec(t); if (!fm) throw new Error(file + ': no frames');
  const sprites = fm[1].match(/^  - Sprite: .*$/gm).map(l => l.slice('  - Sprite: '.length)); if (sprites.length !== FACINGS) throw new Error(file + ': frames');
  t = t.replace(fm[0], '  Frames:\n' + e.frames.slice(0, FACINGS).map((f, i) => frameLines(f, piece.gameplay.facings[f.rigDir], sprites[i])).join(''));
  t = t.replace(/^  CellSize: .*$/m, '  CellSize: {x: ' + e.cellW + ', y: ' + e.cellH + '}');
  const b = piece.gameplay.bounds;
  t = t.replace(/^  BoundsMin: .*$/m, '  BoundsMin: ' + v3([b.x[0], b.y[0], b.z[0]])).replace(/^  BoundsMax: .*$/m, '  BoundsMax: ' + v3([b.x[1], b.y[1], b.z[1]]));
  for (const w of piece.gameplay.anchors.words || []) if (w.corners) {
    const re = new RegExp('(  - Id: ' + w.id.replace(/\./g, '\\.') + '\\n    BodyId: .*\\n    Corners:\\n)(?:    - \\{.*\\}\\n){4}'); if (!re.test(t)) throw new Error(file + ': words ' + w.id);
    t = t.replace(re, (m, head) => head + w.corners.map(c => '    - ' + v3(c) + '\n').join(''));
  }
  const gm = /^  GameplayJson: ([\s\S]*?)\n(?=  State:)/m.exec(t); if (!gm) throw new Error(file + ': no gameplay block');
  if (yamlRead(gm[1]) !== JSON.stringify(piece.gameplay)) t = t.replace(gm[0], '  GameplayJson: ' + yamlWrite(JSON.stringify(piece.gameplay)) + '\n');
  text(file, t);
}

// ---- new files for the landing: metas written once, a record per owned piece -------------------------------------------
const guid = seed => sha('hidden-harbours/nmc-landing/' + seed).slice(0, 32);
const id64 = seed => Buffer.from(sha(seed).slice(0, 16), 'hex').readBigInt64BE().toString();
const TEXT_META = g => 'fileFormatVersion: 2\nguid: ' + g + '\nTextScriptImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n';
function sheetMeta(e, file) {
  // the import settings are the wharf sheets', read from one of them; the sprite table is this sheet's own
  const model = lf(fs.readFileSync(abs(WHARF.folder + '/SetPiece_landingPad.png.meta'), 'utf8'));
  const head = /^  externalObjects: \{\}[\s\S]*?  spriteSheet:\n    serializedVersion: 2\n    sprites:\n/m.exec(model)[0], tail = /\n    outline: \[\][\s\S]*?    nameFileIdTable:\n/.exec(model)[0], foot = /  mipmapLimitGroupName:[\s\S]*$/.exec(model)[0];
  const names = e.frames.map(f => e.sheet + '_' + f.cell), ids = names.map(id64), size = Math.max(2048, 2 ** Math.ceil(Math.log2(Math.max(e.sheetW, e.sheetH))));
  return 'fileFormatVersion: 2\nguid: ' + guid(file) + '\nTextureImporter:\n  internalIDToNameTable:\n' + names.map((n, i) => '  - first:\n      213: ' + ids[i] + '\n    second: ' + n + '\n').join('') +
    head.replace(/maxTextureSize: \d+/g, 'maxTextureSize: ' + size) +
    e.frames.map((f, i) => spriteBlock(names[i], e, f) + '\n      border: {x: 0, y: 0, z: 0, w: 0}\n      customData: \n      outline: []\n      physicsShape: []\n      tessellationDetail: -1\n      bones: []\n      spriteID: ' +
      sha('sprite/' + names[i]).slice(0, 32) + '\n      internalID: ' + ids[i] + '\n      vertices: []\n      indices: \n      edges: []\n      weights: []\n').join('') +
    tail.replace(/^\n/, '') + names.map((n, i) => '      ' + n + ': ' + ids[i] + '\n').join('') + foot;
}
function landingDef(piece, e, sheetGuid) {
  const g = JSON.parse(fs.readFileSync(path.join(KIT, 'gameplay', piece.key + '.gameplay.json'), 'utf8')), b = g.bounds, q = s => "'" + String(s).replace(/'/g, "''") + "'";
  const points = Object.entries(g.anchors).filter(([, v]) => Array.isArray(v) && v.length === 3 && v.every(n => typeof n === 'number')), words = g.anchors.words || [];
  const list = (name, items) => items.length ? '  ' + name + ':\n' + items.join('') : '  ' + name + ': []\n';
  return '%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!114 &11400000\nMonoBehaviour:\n  m_ObjectHideFlags: 0\n  m_CorrespondingSourceObject: {fileID: 0}\n  m_PrefabInstance: {fileID: 0}\n  m_PrefabAsset: {fileID: 0}\n' +
    '  m_GameObject: {fileID: 0}\n  m_Enabled: 1\n  m_EditorHideFlags: 0\n  m_Script: {fileID: 11500000, guid: 01b51978faec4dbb8e54e23107a97ef5, type: 3}\n  m_Name: SetPiece_nmc_' + piece.key +
    '\n  m_EditorClassIdentifier: HiddenHarbours.Art::HiddenHarbours.Art.SetPieceDef\n  Id: ' + g.id + '\n  DisplayName: ' + q(g.name) + '\n  RigKey: ' + piece.key + '\n  SceneId: ' + g.scene + "\n  BakedOptionsJson: '" + JSON.stringify(piece.options) +
    "'\n  Layer: " + g.layer + '\n  Walk: ' + g.walk + '\n  Mount: ' + g.mount + '\n  BoundsMin: ' + v3([b.x[0], b.y[0], b.z[0]]) + '\n  BoundsMax: ' + v3([b.x[1], b.y[1], b.z[1]]) + '\n  Frames:\n' +
    e.frames.map(f => frameLines(f, g.facings[f.rigDir], '{fileID: ' + id64(e.sheet + '_' + f.cell) + ', guid: ' + sheetGuid + ', type: 3}')).join('') +
    '  CellSize: {x: ' + e.cellW + ', y: ' + e.cellH + '}\n  PixelsPerMetre: ' + SP.PPU + '\n  ElevationDeg: 40\n  BakedLit: 0\n' +
    list('Colliders', g.colliders.map(c => '  - Type: ' + c.type + '\n    Blocks: ' + c.blocks + '\n    Points:\n' + c.pts.map(p => '    - {x: ' + f32(p[0]) + ', y: ' + f32(p[1]) + '}\n').join(''))) +
    list('Anchors', points.map(([n, p]) => '  - Name: ' + n + '\n    Position: ' + v3(p) + '\n')) + '  Path: []\n  TideMarks: []\n' +
    list('Words', words.map(w => '  - Id: ' + w.id + "\n    BodyId: ''\n" + (w.corners ? '    Corners:\n' + w.corners.map(c => '    - ' + v3(c) + '\n').join('') : '    Corners: []\n') +
      '    HasPoint: 0\n    Point: {x: 0, y: 0, z: 0}\n    Size: 0\n    Bind: ' + q(w.bind || '') + '\n    Format: []\n')) +
    "  HasLight: 0\n  Light:\n    Emitters: []\n    When: ''\n  IsAnimated: 0\n  GameplayJson: " + q(ascii(JSON.stringify(g))) + "\n  State: ''\n  Variants: []\n  HasVendor: 0\n";
}

// =========================================================================================================================
function wharf() {
  const old = JSON.parse(fs.readFileSync(abs(WHARF.folder + '/' + WHARF.today), 'utf8'));
  // the scene's options are the record; the gameplay blocks and script hashes are the kit as it stands
  const today = Object.assign({}, old, { kit: Object.assign({}, old.kit, { version: SP.VERSION, scripts: scriptHashes() }),
    pieces: old.pieces.map(p => Object.assign({}, p, { gameplay: SP.gameplay(p.key, p.options), variants: p.variants.map(v => Object.assign({}, v, { gameplay: SP.gameplay(p.key, v.options) })) })) });
  const todayText = JSON.stringify(today, null, 1) + '\n'; text(WHARF.folder + '/' + WHARF.today, todayText);
  const entries = [];
  for (const p of today.pieces) { const s = bakeSheet(p, WHARF.sheet(p.key), today.bake.lit, today.bake.outline); entries.push(s.entry);
    image(WHARF.folder + '/' + s.entry.sheet + '.png', s.rgba, s.w, s.h); syncMeta(WHARF.folder + '/' + s.entry.sheet + '.png.meta', s.entry); syncDef(WHARF.def(p.key), p, s.entry);
    if (s.glow) { let lit = 0; for (let i = 3; i < s.glow.length; i += 4) if (s.glow[i]) lit++; if (!lit) throw new Error(p.key + ': the lit sign draws nothing');
      const g = WHARF.folder + '/' + s.sign.glowSprite; image(g + '.png', s.glow, s.w, s.h);
      // its import file is the day sheet's, under its own id and names, so every rect and pivot is the day sprite's
      const day = lf(fs.readFileSync(abs(WHARF.folder + '/' + s.entry.sheet + '.png.meta'), 'utf8')), dayGuid = /^guid: ([0-9a-f]{32})$/m.exec(day)[1];
      text(g + '.png.meta', day.replace(dayGuid, crypto.createHash('sha256').update('guid:' + s.sign.glowSprite).digest('hex').slice(0, 32)).split(s.entry.sheet + '_').join(s.sign.glowSprite + '_')); } }
  text(WHARF.folder + '/' + WHARF.contract, contractText(entries, todayText, today.bake.lit, today.bake.outline));
}
function landing() {
  const record = lf(fs.readFileSync(abs(LANDING.record), 'utf8'));
  for (const key of LANDING.keys) if (!new RegExp('\\n    Piece: ' + key + '\\n').test(record)) throw new Error(LANDING.record + ' places no ' + key);
  const pieces = LANDING.keys.map(key => ({ key, id: SP.PIECES[key].id, scene: LANDING.scene, options: {}, gameplay: SP.gameplay(key, {}), variants: [] }));
  const today = { schema: TODAY_SCHEMA, note: 'The landing’s four set pieces at the kit’s defaults: the record places every one of them with no options. Gameplay blocks are the kit output, unchanged.',
    kit: { folder: 'docs/art/rigs/nmc-set-pieces-kit', global: 'NmcSetPieces', version: SP.VERSION, scripts: scriptHashes() }, scenes: [{ id: LANDING.scene, record: LANDING.record }],
    bake: { sky: SKY, lit: 0, outline: false, facings: FACINGS, importSizeCap: CAP }, leftOut: [], pieces };
  const todayText = JSON.stringify(today, null, 1) + '\n', F = LANDING.folder;
  text(F + '.meta', 'fileFormatVersion: 2\nguid: ' + guid(F) + '\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n', true);
  text(F + '/' + LANDING.today, todayText); text(F + '/' + LANDING.today + '.meta', TEXT_META(guid(F + '/' + LANDING.today)), true);
  const entries = [];
  for (const p of pieces) { const s = bakeSheet(p, LANDING.sheet(p.key), 0, false), file = F + '/' + s.entry.sheet + '.png'; entries.push(s.entry);
    image(file, s.rgba, s.w, s.h);
    if (fs.existsSync(abs(file + '.meta'))) syncMeta(file + '.meta', s.entry); else text(file + '.meta', sheetMeta(s.entry, file));
    if (!LANDING.owned.includes(p.key)) continue;
    const def = LANDING.def(p.key), dg = guid(def);
    text(def, landingDef(p, s.entry, guid(file)));
    text(def + '.meta', 'fileFormatVersion: 2\nguid: ' + dg + '\nNativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 11400000\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n', true);
    text(LEDGER + '/' + dg + '.json', '{\n  "Type": "HiddenHarbours.Art.SetPieceDef",\n  "Guid": "' + dg + '",\n  "Id": "' + p.id + '"\n}\n');
    text(LEDGER + '/' + dg + '.json.meta', TEXT_META(guid(LEDGER + '/' + dg)), true);
  }
  text(F + '/' + LANDING.contract, contractText(entries, todayText, 0, false)); text(F + '/' + LANDING.contract + '.meta', TEXT_META(guid(F + '/' + LANDING.contract)), true);
}
if (require.main === module) {
  wharf(); landing();
  if (CHECK) { console.log(bad ? 'RESULT: FAIL - ' + bad + ' of ' + rows + ' checks failed' : 'RESULT: PASS - all ' + rows + ' checks pass'); process.exitCode = bad ? 1 : 0; }
}
module.exports = { bakeSheet, SP, WS, WHARF, LANDING, ROOT, KIT, f32 };
