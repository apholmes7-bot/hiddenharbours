'use strict';
/* write-records.cjs: Rice Point's key-scene records, written from the plan beside this script.
     node docs/design/rpt-key-scenes/write-records.cjs [--check]
   Node 18+, built-ins only. No Unity. Reads rpt-key-scenes.json (the plan: every scene and every row), the ground package's
   wharf frame (Data/Terrain/RicePointGround/plan.json) and the committed height raster, and writes for each scene:
     Assets/_Project/Data/KeyScenes/KeyScene_<suffix>.asset      the KeySceneDef record (Force Text YAML), Placed: 0
     ...asset.meta                                               written once (fresh GUID), never rewritten
     Assets/Tests/EditMode/Fixtures/DefIdentityAdditions/<guid>.json (+ .meta)   the record's identity registration
   A row gives its place as region metres (`at`) or in the wharf's own frame (`uv`, the package's wharf.frame: u out from the
   shore east-south-east, v along it north-north-east). Its height Z is read, not typed: a ground row's off the committed
   height raster at its place (bilinear, the way the water reads it), a deck row's off the wharf deck (+3.4 on the head; the
   approach ramps from the yard's +4.0 to +3.4), a mount row's from its host's anchor (given in the plan). With --check nothing
   is written: the script says which file would change and exits 1 if any would. A second run over an unchanged tree changes
   no byte. A run row (row.run: the wharf deck, a crib face, the fenders) is one piece tiled along a line of the wharf frame; its
   record row stands at the run's middle and carries every tile's place, height and bed (rpt.run, rpt.tiles). A row's sign (the words on its board) is the art's and the words lane's: it stays in the plan and the piece's sidecar and is
   never written into a record (a record's boards carry words-table ids, and Rice Point has no table yet). */
const fs = require('fs'), path = require('path'), zlib = require('zlib'), crypto = require('crypto');
const HERE = __dirname, ROOT = path.resolve(HERE, '../../..');
const PLAN = path.join(HERE, 'rpt-key-scenes.json'), GROUND = path.join(ROOT, 'Assets/_Project/Data/Terrain/RicePointGround');
const DATA = path.join(ROOT, 'Assets/_Project/Data/KeyScenes'), IDS = path.join(ROOT, 'Assets/Tests/EditMode/Fixtures/DefIdentityAdditions');
const SCRIPT_GUID = '4c5d4ebc05de4cf6957872faaf3cb719';                      // KeySceneDef.cs.meta
const TYPE = 'HiddenHarbours.World.KeySceneDef', REGION = 'region.rice_point';
const ID_RX = /^[a-z]+\.rpt_[a-z0-9_]+$/, SCENE_RX = /^keyscene\.rpt_[a-z0-9_]+$/;
const KINDS = ['setPiece', 'gull', 'building', 'navMark', 'boat', 'vehicle', 'rock', 'tree', 'plant', 'waterfall', 'wildlife']; // KeySceneDef's kinds + the NMC records' vehicle
const STANDS = ['ground', 'deck', 'mount', 'water'];
const lf = (b) => Buffer.from(b.toString('utf8').replace(/\r\n/g, '\n'), 'utf8');
const sha = (b) => crypto.createHash('sha256').update(b).digest('hex');
const r3 = (v) => Math.round(v * 1000) / 1000;

// ---- the height raster: 16-bit grey PNG, 2 texels a metre, decoded with the seabed's own range ----------------------------------------
function readPng16(file) {
  const buf = fs.readFileSync(file); if (buf.readUInt32BE(0) !== 0x89504e47) throw new Error(file + ': not a PNG (is LFS pulled?)');
  let p = 8, w = 0, h = 0, depth = 0, ctype = 0; const idat = [];
  while (p < buf.length) { const len = buf.readUInt32BE(p), type = buf.toString('ascii', p + 4, p + 8), d = buf.subarray(p + 8, p + 8 + len);
    if (type === 'IHDR') { w = d.readUInt32BE(0); h = d.readUInt32BE(4); depth = d[8]; ctype = d[9]; if (d[12]) throw new Error('interlaced'); }
    else if (type === 'IDAT') idat.push(d); p += 12 + len; }
  if (depth !== 16 || ctype !== 0) throw new Error(file + ': expected 16-bit grey, got depth ' + depth + ' type ' + ctype);
  const raw = zlib.inflateSync(Buffer.concat(idat)), bpp = 2, stride = w * bpp, out = new Uint16Array(w * h); let prev = Buffer.alloc(stride);
  for (let y = 0; y < h; y++) { const f = raw[y * (stride + 1)], line = Buffer.from(raw.subarray(y * (stride + 1) + 1, (y + 1) * (stride + 1)));
    for (let x = 0; x < stride; x++) { const a = x >= bpp ? line[x - bpp] : 0, b = prev[x], c = x >= bpp ? prev[x - bpp] : 0; let v = line[x];
      if (f === 1) v += a; else if (f === 2) v += b; else if (f === 3) v += (a + b) >> 1; else if (f === 4) { const pp = a + b - c, pa = Math.abs(pp - a), pb = Math.abs(pp - b), pc = Math.abs(pp - c); v += pa <= pb && pa <= pc ? a : pb <= pc ? b : c; }
      line[x] = v & 255; }
    for (let x = 0; x < w; x++) out[y * w + x] = line[x * 2] * 256 + line[x * 2 + 1]; prev = line; }
  return { w, h, px: out };
}
function seabed() {
  const asset = fs.readFileSync(path.join(GROUND, 'RicePointSeabed.asset'), 'utf8'), num = (k) => +new RegExp('^  ' + k + ': (-?[\\d.]+)', 'm').exec(asset)[1];
  const size = /_worldSize: \{x: ([\d.]+), y: ([\d.]+)\}/.exec(asset), lo = num('_minElevation'), hi = num('_maxElevation');
  const R = readPng16(path.join(GROUND, 'RicePointSeabed_HeightTex_plan.png')), W = +size[1], Hm = +size[2], per = R.w / W;
  const at = (c, r) => lo + (hi - lo) * R.px[Math.min(R.h - 1, Math.max(0, r)) * R.w + Math.min(R.w - 1, Math.max(0, c))] / 65535;
  return { range: [lo, hi], z: (x, y) => { const fx = (x + W / 2) * per - 0.5, fy = (Hm / 2 - y) * per - 0.5, i = Math.floor(fx), j = Math.floor(fy), u = fx - i, v = fy - j;
    return at(i, j) * (1 - u) * (1 - v) + at(i + 1, j) * u * (1 - v) + at(i, j + 1) * (1 - u) * v + at(i + 1, j + 1) * u * v; } };
}

// ---- YAML scalars as Unity writes them closely enough for Unity to read them back unchanged --------------------------------------------
const PLAIN = /^[A-Za-z0-9_.\/(),+-][A-Za-z0-9_.\/(),+ -]*$/;
function scalar(v) { const s = String(v); if (s === '') return '';
  if (PLAIN.test(s) && !/ $/.test(s) && !/^(true|false|null|yes|no|on|off|~)$/i.test(s) && !/: | #/.test(s)) return s;
  if (/[^\x20-\x7e]/.test(s)) throw new Error('non-ASCII text in a record: ' + JSON.stringify(s));
  return "'" + s.replace(/'/g, "''") + "'"; }
const num = (v) => { const r = r3(v); return Object.is(r, -0) ? '0' : String(r); };
const optValue = (v) => typeof v === 'number' ? num(v) : typeof v === 'string' ? scalar(v) : scalar(JSON.stringify(v));

// ---- the wharf frame and a row's place ---------------------------------------------------------------------------------------------------
function frame() { const p = JSON.parse(fs.readFileSync(path.join(GROUND, 'plan.json'), 'utf8')), f = p.wharf.frame;
  return { root: f.root, u: f.u, v: f.v, deckZ: p.wharf.deck.z, yardZ: p.wharf.yard.z, approach: p.wharf.cribs.find(c => c.id === 'crib.rpt_approach'), id: p.id, levels: p.tide.levels };
}
function place(row, F) {
  if (row.at) return row.at.slice();
  if (row.uv) return [F.root[0] + row.uv[0] * F.u[0] + row.uv[1] * F.v[0], F.root[1] + row.uv[0] * F.u[1] + row.uv[1] * F.v[1]];
  throw new Error(row.id + ': no at and no uv');
}
/* the deck's height at a wharf-frame u: the head (u 20..32) at deckZ, the approach (u -18..20) ramping from the yard's z */
function deckAt(row, F, ground) { if (row.z != null) return row.z; if (!row.uv) return ground; const u = row.uv[0];
  if (u >= 20) return F.deckZ; if (u <= -18) return F.yardZ; return F.yardZ + (F.deckZ - F.yardZ) * (u + 18) / 38; }

/* a run row (row.run): one tiling piece repeated along a line of the wharf frame, the deck, a crib face or the fenders on it.
   run: { along: 'u' | 'v' (the frame axis it runs on; the row's uv gives the other), from, to (that axis), tiles (how many),
   face: 'E' (looks out along +u: the head's face) | 'S' (looks along -v: the head's end, the approach's south side) | none (a deck),
   at: 'centres' (a tile in the middle of each length, the default) | 'joints' (on the joints between, every `every`th: the fenders),
   w (a deck's two sides, across the run, in the piece's own n) }. Each tile's place and deck height are worked out here and
   written into the record (rpt.tiles), so a placer reads them, never works them out again; so is a face's bed at the tile's two ends
   (one bed at a joint): the seabed BED_OFF metres out from the face, in BED_STEP steps, never deeper than BED_UNDER under the spring
   low (what the sea covers at every tide is the tidal face's to hide, so drawing deeper buys nothing) and never above the deck. */
const BED_OFF = 0.75, BED_STEP = 0.2, BED_UNDER = 0.4, r6 = (v) => Math.round(v * 1e6) / 1e6;
function runTiles(row, F, G) { const R = row.run, L = (R.to - R.from) / R.tiles, fixed = R.along === 'u' ? row.uv[1] : row.uv[0], uvAt = (t) => R.along === 'u' ? [t, fixed] : [fixed, t];
  const out = R.face === 'E' ? [1, 0] : R.face === 'S' ? [0, -1] : null, floor = F.levels.spring_low - BED_UNDER, zAt = (t) => deckAt({ uv: uvAt(t) }, F, null);
  const bed = (t) => { const uv = uvAt(t), p = place({ uv: [uv[0] + out[0] * BED_OFF, uv[1] + out[1] * BED_OFF] }, F); return r3(Math.min(zAt(t), Math.max(Math.round(G.z(p[0], p[1]) / BED_STEP) * BED_STEP, floor))); };
  const ts = []; if (R.at === 'joints') { for (let j = R.every || 1; j < R.tiles; j += R.every || 1) ts.push(R.from + j * L); } else for (let k = 0; k < R.tiles; k++) ts.push(R.from + (k + 0.5) * L);
  const tiles = ts.map(t => { const xy = place({ uv: uvAt(t) }, F), T = [r3(xy[0]), r3(xy[1]), r3(zAt(t))]; if (out) { if (R.at === 'joints') T.push(bed(t)); else T.push(bed(t - L / 2), bed(t + L / 2)); } return T; });
  const spec = { along: R.along, from: R.from, to: R.to, tiles: R.tiles, L: r6(L), slope: R.along === 'u' ? r6((zAt(R.to) - zAt(R.from)) / (R.to - R.from)) : 0, face: R.face || null, at: R.at || 'centres', every: R.every || 1,
    bands: [F.levels.neap_high, F.levels.spring_high], tile: out ? (R.at === 'joints' ? 'x, y, z, bed' : 'x, y, z, bed at -L/2, bed at +L/2') : 'x, y, z' };
  if (R.w) spec.w = R.w; return { spec, tiles };
}

// ---- one record ----------------------------------------------------------------------------------------------------------------------
function record(scene, plan, F, G, srcLine) {
  const L = [], put = (s) => L.push(s), name = 'KeyScene_' + scene.id.replace('keyscene.', '');
  put('%YAML 1.1'); put('%TAG !u! tag:unity3d.com,2011:'); put('--- !u!114 &11400000'); put('MonoBehaviour:');
  for (const s of ['m_ObjectHideFlags: 0', 'm_CorrespondingSourceObject: {fileID: 0}', 'm_PrefabInstance: {fileID: 0}', 'm_PrefabAsset: {fileID: 0}', 'm_GameObject: {fileID: 0}', 'm_Enabled: 1', 'm_EditorHideFlags: 0']) put('  ' + s);
  put('  m_Script: {fileID: 11500000, guid: ' + SCRIPT_GUID + ', type: 3}'); put('  m_Name: ' + name); put('  m_EditorClassIdentifier: HiddenHarbours.World::HiddenHarbours.World.KeySceneDef');
  put('  Id: ' + scene.id); put('  DisplayName: ' + scalar(scene.name)); put('  RegionId: ' + REGION); put('  Source: ' + scalar(srcLine + ', scene ' + scene.id)); put('  Placed: 0'); put('  Pieces:');
  for (const row of scene.rows) { const xy = place(row, F), g = G.z(xy[0], xy[1]), stands = row.standsOn || 'ground';
    const z = stands === 'deck' ? deckAt(row, F, g) : stands === 'mount' ? row.anchorZ : stands === 'water' ? 0 : row.z != null ? row.z : g;   // a ground row may give its own height (a pool's rim round water cut below its point)
    if (z == null || !isFinite(z)) throw new Error(row.id + ': no height (a mount row needs anchorZ)');
    const opts = Object.assign({}, row.options || {}); if (row.uv) opts['rpt.uv'] = row.uv; if (row.size) opts['rpt.sizeM'] = row.size; if (row.note) opts['rpt.note'] = row.note;
    if (row.ref) opts['rpt.reference'] = row.ref; opts['rpt.group'] = row.group; opts['rpt.groundZ'] = r3(g);
    if (row.run) { const R = runTiles(row, F, G); opts['rpt.run'] = R.spec; opts['rpt.tiles'] = R.tiles; }
    put('  - Id: ' + row.id); put('    Kind: ' + row.kind); put('    Owner: ' + scalar(row.owner || '')); put('    Kit: ' + scalar(row.kit)); put('    Piece: ' + scalar(row.piece)); put('    State: ' + scalar(row.state || ''));
    put('    At: {x: ' + num(xy[0]) + ', y: ' + num(xy[1]) + '}'); put('    Z: ' + num(z)); put('    StandsOn: ' + stands); put('    MountHost: ' + scalar(row.host || '')); put('    MountAnchor: ' + scalar(row.anchor || ''));
    put('    HasFoot: 0'); put('    Foot: {x: 0, y: 0}'); put('    Dir: ' + (row.dir != null ? row.dir : 4)); put('    HasSortY: 0'); put('    SortY: 0'); put('    Layer: ' + scalar(row.layer || '')); put('    Walk: ' + scalar(row.walk || ''));
    put('    Collider: ' + scalar(row.collider || '')); put('    Variants:'); put('    - today'); put('    WhenTide: ' + scalar(row.whenTide ? JSON.stringify(row.whenTide) : '')); put('    Words: []');
    const keys = Object.keys(opts); if (!keys.length) put('    Options: []'); else { put('    Options:'); for (const k of keys) { put('    - Key: ' + scalar(k)); put('      Value: ' + optValue(opts[k])); } } }
  put('  Lights: []'); put('  RetiredIds: []'); put('  PlacementIds: []'); return L.join('\n') + '\n';
}

// ---- the plan's own rules: every one is a refusal ---------------------------------------------------------------------------------------
function validate(plan, F, G) {
  const seen = new Map(), sceneIds = new Set(), half = [380, 180];
  if (plan.schema !== 'hidden-harbours/rpt-key-scene-plan@1') throw new Error('plan schema is ' + plan.schema);
  for (const s of plan.scenes) { if (!SCENE_RX.test(s.id)) throw new Error('scene id ' + s.id); if (sceneIds.has(s.id)) throw new Error('scene twice: ' + s.id); sceneIds.add(s.id);
    if (!s.box || s.box.length !== 4) throw new Error(s.id + ': box [x0, x1, y0, y1]');
    for (const r of s.rows) { if (!ID_RX.test(r.id)) throw new Error(s.id + ': row id ' + r.id + ' is not type.rpt_snake_case'); if (seen.has(r.id)) throw new Error(r.id + ' in ' + seen.get(r.id) + ' and ' + s.id); seen.set(r.id, s.id);
      if (!KINDS.includes(r.kind)) throw new Error(r.id + ': kind ' + r.kind); if (!STANDS.includes(r.standsOn || 'ground')) throw new Error(r.id + ': standsOn ' + r.standsOn);
      if (!r.kit || !r.piece) throw new Error(r.id + ': kit and piece'); if (!/^[A-E]$|^ref$|^owned$/.test(r.group || '')) throw new Error(r.id + ': group A..E, ref or owned');
      const xy = place(r, F); if (Math.abs(xy[0]) > half[0] || Math.abs(xy[1]) > half[1]) throw new Error(r.id + ' stands outside the region at ' + xy);
      if (r.host && !s.rows.some(q => q.id === r.host) && !plan.scenes.some(q => q.rows.some(x => x.id === r.host))) throw new Error(r.id + ': host ' + r.host + ' is no row');
      if ((r.standsOn === 'mount') !== !!r.host) throw new Error(r.id + ': a mount row names its host, and only a mount row does');
      if (r.run) { const R = r.run; if (!r.uv || !/^[uv]$/.test(R.along) || !(R.to > R.from) || !(R.tiles >= 1 && Number.isInteger(R.tiles)) || (R.face != null && !/^[ES]$/.test(R.face)) || (R.at != null && !/^(centres|joints)$/.test(R.at)))
        throw new Error(r.id + ': a run needs uv, along u or v, from < to, a whole number of tiles, face E or S or none, at centres or joints');
        const c = R.along === 'u' ? r.uv[0] : r.uv[1]; if (Math.abs(c - (R.from + R.to) / 2) > 1e-6) throw new Error(r.id + ': a run row stands at the middle of its run'); } } }
  return seen;
}

function main() {
  const check = process.argv.includes('--check'), planBytes = lf(fs.readFileSync(PLAN)), plan = JSON.parse(planBytes.toString('utf8')), F = frame(), G = seabed();
  validate(plan, F, G); const srcLine = 'docs/design/rpt-key-scenes/rpt-key-scenes.json, ' + planBytes.length + ' bytes, sha256 ' + sha(planBytes);
  let changed = 0; const write = (file, text, once) => { const old = fs.existsSync(file) ? fs.readFileSync(file, 'utf8') : null; if (once && old != null) return old; if (old === text) return text;
    changed++; console.log((check ? 'WOULD WRITE ' : 'WROTE ') + path.relative(ROOT, file)); if (!check) fs.writeFileSync(file, text); return text; };
  const hex = () => crypto.randomBytes(16).toString('hex');
  for (const s of plan.scenes) { const file = path.join(DATA, 'KeyScene_' + s.id.replace('keyscene.', '') + '.asset');
    write(file, record(s, plan, F, G, srcLine));
    const meta = write(file + '.meta', ['fileFormatVersion: 2', 'guid: ' + hex(), 'NativeFormatImporter:', '  externalObjects: {}', '  mainObjectFileID: 11400000', '  userData: ', '  assetBundleName: ', '  assetBundleVariant: ', ''].join('\n'), true);
    const guid = /^guid: ([0-9a-f]{32})$/m.exec(meta || '') ; if (!guid) { if (check) continue; throw new Error(file + '.meta has no guid'); }
    const idf = path.join(IDS, guid[1] + '.json'); write(idf, JSON.stringify({ Type: TYPE, Guid: guid[1], Id: s.id }, null, 2) + '\n');
    write(idf + '.meta', ['fileFormatVersion: 2', 'guid: ' + hex(), 'TextScriptImporter:', '  externalObjects: {}', '  userData: ', '  assetBundleName: ', '  assetBundleVariant: ', ''].join('\n'), true); }
  const rows = plan.scenes.reduce((n, s) => n + s.rows.length, 0);
  console.log((check ? 'CHECKED ' : 'DONE ') + plan.scenes.length + ' scenes, ' + rows + ' rows; ' + changed + (check ? ' file(s) would change' : ' file(s) written'));
  if (check && changed) process.exit(1);
}
if (require.main === module) main();
module.exports = { readPng16, seabed, frame, place, deckAt, scalar, validate };
