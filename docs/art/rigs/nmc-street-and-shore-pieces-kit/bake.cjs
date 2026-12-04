'use strict';
/* bake.cjs: NINE MILE CREEK, STREET AND SHORE PIECES. Every sprite, meta, data row and manifest this kit delivers, from its scripts.
   Node 18+, built-ins only. Byte for byte: the same scripts always write the same files.
     node docs/art/rigs/nmc-street-and-shore-pieces-kit/bake.cjs [outRoot]        (outRoot defaults to the repository)
   What it writes (paths from the repository root):
     Assets/_Project/Art/Sprites/NineMileCreek/StreetAndShore/{Vehicles,Boats,Bluff,Falls}/*.png + .meta   the sprites
     Assets/_Project/Art/Sprites/NineMileCreek/StreetAndShore/StreetAndShore.bake.json + .meta             the gameplay manifest
     Assets/_Project/Data/SetPieces/SetPiece_nmc_<name>.asset + .meta                                       one SetPieceDef per piece
     Assets/Tests/EditMode/Fixtures/DefIdentityAdditions/<guid>.json + .meta                                each row's identity
     docs/art/rigs/nmc-street-and-shore-pieces-kit/sources.json                                            sha256 of scripts and pixels
   The light-pass pieces (vehicles, boats, bluff) render through NmcStores (14:00, cloud 0.1, wind 0.3, weather 0), take the look pass
   (lib/look.cjs) and are cropped to their pixels; a moored boat loses its hull's pixels under the waterline. The Falls' water is
   painted by falls.cjs. Nothing here is lit at night: no piece has a lamp or a lit pane, so no _glow picture is written. */
const fs = require('fs'), path = require('path');
const H = require('./lib/host.cjs'), LOOK = require('./lib/look.cjs'), M = require('./lib/meta.cjs'), FA = require('./falls.cjs');
const KITREL = 'docs/art/rigs/nmc-street-and-shore-pieces-kit';
const ART = 'Assets/_Project/Art/Sprites/NineMileCreek/StreetAndShore', DATA = 'Assets/_Project/Data/SetPieces', FIX = 'Assets/Tests/EditMode/Fixtures/DefIdentityAdditions';
const SETPIECE_SCRIPT = '01b51978faec4dbb8e54e23107a97ef5', DEF_TYPE = 'HiddenHarbours.Art.SetPieceDef', SCHEMA = 'hidden-harbours/nmc-street-and-shore@1';
const DAY = { time: 14, cloud: 0.1, wind: 0.3 }, NIGHT = { time: 22.5, cloud: 0.05 }, PPU = 32, ELEV = 40;
const SCRIPTS = ['parts.js', 'vehicles.js', 'boats.js', 'bluff.js', 'falls.cjs', 'bake.cjs', 'lib/host.cjs', 'lib/look.cjs', 'lib/meta.cjs', 'lib/keySceneRecord.cjs'];
// a facing is the compass point the piece's nose, bow or show face points to; the rig dir turns counterclockwise from north (0 N, 2 W, 4 S, 6 E)
const FACE = { n: 0, w: 2, s: 4, e: 6 }, ALL4 = ['n', 'e', 's', 'w'], BEARING = { n: 0, e: 90, s: 180, w: 270 };
const frameOf = (dir) => (8 - dir) % 8;   // SetPieceDef's clockwise frame for a rig dir

// ---- the plan: every piece, its rows and its sprites ---------------------------------------------------------------------------
const PAINT = { ssRed: 'red', ssSilver: 'silver', ssWhite: 'white', ssForest: 'green', ssBlue: 'blue', ssTan: 'tan', ssTeal: 'teal', ssCopper: 'copper' };
const VEH = [['ssPickupCrew', 'pickup_crew', ['ssRed', 'ssSilver']], ['ssPickupWork', 'pickup_work', ['ssWhite', 'ssForest']], ['ssVan', 'van', ['ssWhite', 'ssBlue']],
  ['ssSedan', 'sedan', ['ssTan', 'ssTeal']], ['ssCrossover', 'crossover', ['ssCopper', 'ssSilver']]];
const BOATS = [['ssTownDoryHauled', 'town_dory'], ['ssBuffDory', 'buff_dory'], ['ssPunt', 'plank_skiff'], ['ssAluSkiff', 'alu_skiff'], ['ssWorkSkiff', 'work_skiff']];
const HAUL = { keelUp: 'upside down on two trestles', skids: 'upright on two skids', trailer: 'on its trailer', blocks: 'on keel blocks and jack stands' };
function plan(ctx) { const NS = ctx.NmcStores, SS = ctx.NmcStreetShore, P = [];
  for (const [kind, base, paints] of VEH) for (const paint of paints) { const name = 'nmc_parked_' + base + '_' + PAINT[paint];
    P.push({ group: 'Vehicles', name, id: 'prop.' + name, kind, o: { paint }, facings: ALL4, label: SS.VEHICLES[kind].label + ' (' + PAINT[paint] + ')',
      foot: 'the ground under the middle of the body (the plan centre of the four tyres, z 0)', layer: 'raised', walk: 'behind', state: '' }); }
  for (const [kind, base] of BOATS) { const Hh = SS.BOATS[kind];
    for (const state of Hh.states) { const name = 'nmc_' + base + '_' + state;
      P.push({ group: 'Boats', name, id: 'prop.' + name, kind, o: { state }, facings: ALL4, state,
        label: kind === 'ssTownDoryHauled' ? Hh.label + ' on two trestles' : Hh.label + (state === 'moored' ? ', moored' : ', hauled out ' + HAUL[Hh.haul]),
        foot: state === 'moored' ? 'the middle of the hull on the waterline (the water surface, z 0); the hull under it is left out' : 'the ground under the middle of the hull (z 0)',
        layer: 'raised', walk: 'behind' }); } }
  for (const k of Object.keys(SS.BLUFF)) { const name = 'nmc_bluff_rock_' + k.toLowerCase();
    P.push({ group: 'Bluff', name, id: 'structure.' + name, kind: 'ssBluffRock', o: { k }, facings: ['s'], label: SS.BLUFF[k].label, state: '',
      foot: 'the toe of the face, at the middle of its width, on the ground it stands on', layer: 'raised', walk: 'behind' }); }
  P.push({ group: 'Bluff', name: 'nmc_bluff_stair_face', id: 'structure.nmc_bluff_stair_face', kind: 'ssBluffStairFace', o: {}, facings: ['s'], state: '',
    label: NS.KINDS.ssBluffStairFace.label, foot: 'the lookout deck’s own origin (place it at the deck’s At and Z); the rock runs down and south from the deck’s south edge',
    layer: 'raised', walk: 'behind' });
  return P; }
const spriteName = (p, f) => p.facings.length > 1 ? p.name + '_' + f : p.name;

// ---- one light-pass picture -----------------------------------------------------------------------------------------------------
function shot(ctx, p, dir, night) {
  const sky = ctx.WeatherSky.at(night ? NIGHT : DAY), r = ctx.NmcStores.render(p.kind, dir, Object.assign({ sky, weather: 0 }, p.o, night ? { need: 1 } : {}));
  let masked = 0;
  if (p.o.state === 'moored') { const gb = r.fr.gb, TAGS = r.fr.mdl.TAGS;
    for (let i = 0; i < r.w * r.h; i++) if (gb.a[i] && /^out\./.test(TAGS[gb.tg[i]] || '') && gb.Z[i] < 0) { r.rgba[i * 4 + 3] = 0; masked++; } }
  const look = LOOK.flatten(r);
  let x0 = r.w, y0 = r.h, x1 = -1, y1 = -1;
  for (let y = 0; y < r.h; y++) for (let x = 0; x < r.w; x++) if (r.rgba[(y * r.w + x) * 4 + 3]) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
  if (x1 < 0) throw new Error(p.name + ' dir ' + dir + ': empty render');
  const w = x1 - x0 + 1, h = y1 - y0 + 1, rgba = new Uint8Array(w * h * 4), fid = new Int32Array(w * h), sid = LOOK.surfaces(r.fr);
  for (let y = 0; y < h; y++) { rgba.set(r.rgba.subarray(((y + y0) * r.w + x0) * 4, ((y + y0) * r.w + x0 + w) * 4), y * w * 4);
    for (let x = 0; x < w; x++) { const i = (y + y0) * r.w + x + x0; fid[y * w + x] = rgba[(y * w + x) * 4 + 3] ? sid[i] : -1; } }
  return { w, h, px: r.px - x0, py: r.py - y0, rgba, surf: fid, masked, look }; }

// ---- data rows --------------------------------------------------------------------------------------------------------------------
const q = (s) => "'" + String(s).replace(/'/g, "''") + "'";
const ascii = (s) => s.replace(/[\u0080-￿]/g, (c) => '\\u' + c.charCodeAt(0).toString(16).padStart(4, '0'));
const r3 = (v) => Math.round(v * 1000) / 1000, v3 = (a) => '{x: ' + r3(a[0]) + ', y: ' + r3(a[1]) + ', z: ' + r3(a[2]) + '}';
function defAsset(p, g, assetName) {
  const anchors = Object.keys(g.anchorsM).sort().flatMap(k => ['  - Name: ' + k, '    Position: ' + v3(g.anchorsM[k])]);
  return ['%YAML 1.1', '%TAG !u! tag:unity3d.com,2011:', '--- !u!114 &11400000', 'MonoBehaviour:', '  m_ObjectHideFlags: 0', '  m_CorrespondingSourceObject: {fileID: 0}',
    '  m_PrefabInstance: {fileID: 0}', '  m_PrefabAsset: {fileID: 0}', '  m_GameObject: {fileID: 0}', '  m_Enabled: 1', '  m_EditorHideFlags: 0',
    '  m_Script: {fileID: 11500000, guid: ' + SETPIECE_SCRIPT + ', type: 3}', '  m_Name: ' + assetName, '  m_EditorClassIdentifier: HiddenHarbours.Art::HiddenHarbours.Art.SetPieceDef',
    '  Id: ' + p.id, '  DisplayName: ' + q(p.label.replace(/\u2019/g, "'")), '  RigKey: ' + p.kind, "  SceneId: ''", '  BakedOptionsJson: ' + q(JSON.stringify(p.o)), '  Layer: ' + p.layer, '  Walk: ' + p.walk,
    '  Mount: ground', '  BoundsMin: ' + v3(g.boundsM.min), '  BoundsMax: ' + v3(g.boundsM.max), '  Frames: []', '  CellSize: {x: 0, y: 0}', '  PixelsPerMetre: ' + PPU,
    '  ElevationDeg: ' + ELEV, '  BakedLit: 0', '  Colliders: []', '  Anchors:', ...anchors, '  Path: []', '  TideMarks: []', '  Words: []', '  HasLight: 0', '  Light:',
    '    Emitters: []', "    When: ''", '  IsAnimated: 0', '  GameplayJson: ' + q(ascii(JSON.stringify(g))), '  State: ' + q(p.state || ''), '  Variants: []', '  HasVendor: 0', ''].join('\n'); }

// the piece's model extent in SetPieceDef's frame (+x east across the show face, +y toward the show face (south), +z up), and its plan footprint
function geometry(ctx, p) { const d = ctx.NmcStores.dims(p.kind, p.o), K = ctx.NmcStores.KINDS[p.kind];
  if (p.group === 'Vehicles' || p.group === 'Boats') {   // the nose or bow at -n (south) with the piece facing south; a trailer's tongue runs 1.05 m past the bow
    const hw = r3(d.w / 2), tr = p.group === 'Boats' && p.o.state === 'hauled' && ctx.NmcStreetShore.BOATS[p.kind].haul === 'trailer' ? 1.05 : 0, hl = (d.d - tr) / 2, n0 = r3(-hl - tr), n1 = r3(hl);
    return { dims: d, sizeM: { w: r3(d.w), l: r3(d.d), h: r3(d.h) }, boundsM: { min: [-hw, -n1, 0], max: [hw, -n0, r3(d.h)] }, footprintM: [-hw, hw, n0, n1], anchorsM: { foot: [0, 0, 0] },
      sortM: [0, 0] }; }
  if (p.kind === 'ssBluffRock') { const B = ctx.NmcStreetShore.BLUFF[p.o.k];
    return { dims: d, sizeM: { w: B.w, d: B.d, h: r3(d.h) }, boundsM: { min: [-B.w / 2, -B.d, 0], max: [B.w / 2, 0, r3(d.h)] }, footprintM: [-B.w / 2, B.w / 2, 0, B.d], anchorsM: { foot: [0, 0, 0] },
      sortM: [0, 0] }; }
  // the stair face: the deck's frame
  return { dims: d, sizeM: { w: d.w, run: r3(-(d.footN - d.lipN)), drop: d.h }, boundsM: { min: [-d.w / 2, -(d.lipN + 0.9), r3(d.zFoot)], max: [d.w / 2, r3(-d.footN), 0.1] },
    footprintM: [-d.w / 2, d.w / 2, r3(d.footN), r3(d.lipN + 0.9)], anchorsM: { deck: [0, 0, 0], foot: [0, r3(-d.footN), r3(d.zFoot)], lip: [0, r3(-d.lipN), 0] },
    sortM: [0, r3(d.footN)], deck: 'NmcShoreEstates.bluffDeck at its record dims: d 2, stairs [{side S, at 0, w 1.2, zFoot -3.75}], z 0.12; the flight drops 3.87 m over 5.88 m' }; }

// ---- the bake ---------------------------------------------------------------------------------------------------------------------
function bake(outRoot, log) {
  outRoot = path.resolve(outRoot || H.ROOT); const ctx = H.load(), P = plan(ctx), files = new Map(), put = (rel, data) => files.set(rel, Buffer.isBuffer(data) ? data : Buffer.from(data, 'utf8'));
  const guid = (rel) => M.guidFor(outRoot, rel), sources = { schema: SCHEMA + '/sources', scripts: [], delivered: H.FILES.slice(0, 4).map(f => ({ path: 'docs/art/rigs/' + f, sha256Lf: H.shaText(path.join(H.RIGS, f)) })), outputs: [] };
  for (const f of SCRIPTS) sources.scripts.push({ path: KITREL + '/' + f, sha256Lf: H.shaText(path.join(H.KIT, f)) });
  const manifest = { schema: SCHEMA, kit: KITREL, ppu: PPU, elevationDeg: ELEV, sky: DAY, look: { file: KITREL + '/lib/look.cjs', tuning: LOOK.TUNING },
    facings: 'n e s w: the compass point the nose, bow or show face points to; rigDir is the kit’s (counterclockwise from north), setPieceFrame SetPieceDef’s clockwise frame (8 - rigDir) % 8',
    lights: 'none: no piece has a lamp or a lit pane (vehicles parked, lamps off), so no _glow picture', pieces: [], falls: null };
  for (const folder of ['', '/Vehicles', '/Boats', '/Bluff', '/Falls']) put(ART + folder + '.meta', M.folderMeta(guid(ART + folder)));
  for (const p of P) {
    const g = geometry(ctx, p), entry = { id: p.id, name: p.label, kind: p.kind, options: p.o, group: p.group, state: p.state || undefined, sizeM: g.sizeM, foot: p.foot,
      footprintM: g.footprintM, footprintFrame: 'plan metres [e0, e1, n0, n1] (e east, n north) with the piece facing south; turn it with the facing', sortPointM: g.sortM,
      boundsM: g.boundsM, anchorsM: g.anchorsM, lights: [], deck: g.deck, sprites: [] };
    for (const f of p.facings) { const dir = FACE[f], s = shot(ctx, p, dir, false), sprite = spriteName(p, f), rel = ART + '/' + p.group + '/' + sprite + '.png', pngBuf = H.png(s.w, s.h, s.rgba);
      put(rel, pngBuf); put(rel + '.meta', M.spriteMeta(guid(rel), rel, sprite, s.w, s.h, s.px / s.w, (s.h - s.py) / s.h));
      entry.sprites.push({ facing: f, bearingDeg: BEARING[f], rigDir: dir, setPieceFrame: frameOf(dir), sprite: rel, guid: guid(rel), w: s.w, h: s.h, pivotPx: [s.px, s.py] });
      sources.outputs.push({ path: rel, rgbaSha256: H.sha(Buffer.from(s.rgba)), fileSha256: H.sha(pngBuf), lookPixels: s.look, maskedUnderWater: s.masked || undefined });
      if (log) log(rel + '  ' + s.w + 'x' + s.h + '  pivot ' + s.px + ',' + s.py + '  look ' + s.look + (s.masked ? '  masked ' + s.masked : '')); }
    manifest.pieces.push(entry);
    // the row and its identity
    const assetName = 'SetPiece_' + p.name, arel = DATA + '/' + assetName + '.asset', ag = guid(arel), gj = Object.assign({ schema: SCHEMA + '/piece', defType: 'SetPieceDef' }, entry);
    put(arel, defAsset(p, Object.assign({}, gj, { anchorsM: g.anchorsM, boundsM: g.boundsM }), assetName));
    put(arel + '.meta', M.assetMeta(ag, 'Street and shore pieces metadata row; sprites in StreetAndShore.bake.json, frames not wired'));
    const frel = FIX + '/' + ag + '.json'; put(frel, JSON.stringify({ Type: DEF_TYPE, Guid: ag, Id: p.id }, null, 2) + '\n'); put(frel + '.meta', M.textMeta(guid(frel)));
  }
  // the Falls' water
  const A = FA.frames(ctx), FR = A.rock;
  manifest.falls = { id: FA.ID, row: DATA + '/SetPiece_nmc_cascade.asset (the existing row; these frames are its water)', record: FA.RECORD, rockRender: { piece: FR.piece.piece, dir: FR.dir, options: FR.opts },
    rockSprite: { w: FR.crop.w, h: FR.crop.h, pivotPx: [FR.crop.px, FR.crop.py], note: 'the key scenes bake’s crop of the same render (#1672): its pixel bbox' },
    frame: { w: A.w, h: A.h, pivotPx: [A.px, A.py], rockTopLeftInFrame: A.rockAt, note: 'lay a frame over the rock at the same ground point (the cascade’s origin): the rock sprite’s top left falls at rockTopLeftInFrame' },
    frames: FA.FRAMES, loop: true, suggestedFps: 8, tones: FA.TONES, night: 'none: the frames are day colours and take the scene’s night lighting like every day sprite', sprites: [] };
  A.frames.forEach((rgba, n) => { const sprite = 'nmc_the_falls_water_f' + n, rel = ART + '/Falls/' + sprite + '.png', pngBuf = H.png(A.w, A.h, rgba);
    put(rel, pngBuf); put(rel + '.meta', M.spriteMeta(guid(rel), rel, sprite, A.w, A.h, A.px / A.w, (A.h - A.py) / A.h));
    manifest.falls.sprites.push({ frame: n, sprite: rel, guid: guid(rel) }); sources.outputs.push({ path: rel, rgbaSha256: H.sha(Buffer.from(rgba)), fileSha256: H.sha(pngBuf) });
    if (log) log(rel + '  ' + A.w + 'x' + A.h + '  pivot ' + A.px + ',' + A.py); });
  const mrel = ART + '/StreetAndShore.bake.json'; put(mrel, JSON.stringify(manifest, null, 1) + '\n'); put(mrel + '.meta', M.textMeta(guid(mrel)));
  put(KITREL + '/sources.json', JSON.stringify(sources, null, 1) + '\n');
  return { files, manifest, plan: P, ctx, falls: A }; }

function write(outRoot, files) { for (const [rel, buf] of files) { const f = path.join(outRoot, rel); fs.mkdirSync(path.dirname(f), { recursive: true }); fs.writeFileSync(f, buf); } }
if (require.main === module) { const outRoot = path.resolve(process.argv[2] || H.ROOT), t0 = Date.now(), B = bake(outRoot, console.log); write(outRoot, B.files);
  console.log('WROTE ' + B.files.size + ' files (' + B.manifest.pieces.length + ' pieces, ' + B.manifest.falls.frames + ' water frames) in ' + ((Date.now() - t0) / 1000).toFixed(1) + ' s'); }
module.exports = { KITREL, ART, DATA, FIX, DAY, NIGHT, PPU, FACE, SCRIPTS, plan, shot, geometry, bake, write, spriteName };
