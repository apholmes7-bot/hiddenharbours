'use strict';
/* bake.cjs: NINE MILE CREEK, STREET AND SHORE PIECES. Every sprite, meta, data row and manifest this kit delivers, from its scripts.
   Node 18+, built-ins only. Byte for byte: the same scripts always write the same files.
     node docs/art/rigs/nmc-street-and-shore-pieces-kit/bake.cjs [outRoot]        (outRoot defaults to the repository)
   What it writes (paths from the repository root):
     Assets/_Project/Art/Sprites/NineMileCreek/StreetAndShore/{Boats,Bluff}/*.png + .meta                  the sprites
     Assets/_Project/Art/Sprites/NineMileCreek/StreetAndShore/StreetAndShore.bake.json + .meta             the gameplay manifest
     Assets/_Project/Data/SetPieces/SetPiece_nmc_<name>.asset + .meta                                       one SetPieceDef per piece
     Assets/Tests/EditMode/Fixtures/DefIdentityAdditions/<guid>.json + .meta                                each row's identity
     docs/art/rigs/nmc-street-and-shore-pieces-kit/reference/vehicles/*.png                                the vehicle pictures
     docs/art/rigs/nmc-street-and-shore-pieces-kit/vehicles.data.json                                      the vehicle data
     docs/art/rigs/nmc-street-and-shore-pieces-kit/sources.json                                            sha256 of scripts and pixels
   The vehicles are reference only: pictures and data for whoever builds the game's vehicles, with no sprite, meta, row or fixture
   under Assets/. Boats and bluff are game pieces. Every piece (vehicles, boats, bluff) renders through NmcStores (14:00, cloud 0.1, wind 0.3, weather 0), takes the look pass
   (lib/look.cjs) and is cropped to its pixels; a moored boat loses its hull's pixels under the waterline. Nothing here is lit at
   night: no piece has a lamp or a lit pane, so no _glow picture is written. */
const fs = require('fs'), path = require('path');
const H = require('./lib/host.cjs'), LOOK = require('./lib/look.cjs'), M = require('./lib/meta.cjs');
const KITREL = 'docs/art/rigs/nmc-street-and-shore-pieces-kit';
const ART = 'Assets/_Project/Art/Sprites/NineMileCreek/StreetAndShore', DATA = 'Assets/_Project/Data/SetPieces', FIX = 'Assets/Tests/EditMode/Fixtures/DefIdentityAdditions';
const REF = KITREL + '/reference/vehicles', VDATA = KITREL + '/vehicles.data.json';
const SETPIECE_SCRIPT = '01b51978faec4dbb8e54e23107a97ef5', DEF_TYPE = 'HiddenHarbours.Art.SetPieceDef', SCHEMA = 'hidden-harbours/nmc-street-and-shore@1';
const DAY = { time: 14, cloud: 0.1, wind: 0.3 }, NIGHT = { time: 22.5, cloud: 0.05 }, PPU = 32, ELEV = 40;
const SCRIPTS = ['parts.js', 'vehicles.js', 'boats.js', 'bluff.js', 'bake.cjs', 'lib/host.cjs', 'lib/look.cjs', 'lib/meta.cjs'];
// a facing is the compass point the piece's nose, bow or show face points to; the rig dir turns counterclockwise from north (0 N, 2 W, 4 S, 6 E)
const FACE = { n: 0, w: 2, s: 4, e: 6 }, ALL4 = ['n', 'e', 's', 'w'], BEARING = { n: 0, e: 90, s: 180, w: 270 };
const frameOf = (dir) => (8 - dir) % 8;   // SetPieceDef's clockwise frame for a rig dir
// the look pass's tuning per group (lib/look.cjs): vehicles and boats are plain painted faces, so a minor tone inside a face goes
const LOOK_BY_GROUP = { Vehicles: { minor: 0.4 }, Boats: { minor: 0.4 }, Bluff: {} };

// ---- the plan: every piece, its rows and its sprites ---------------------------------------------------------------------------
const PAINT = { ssRed: 'red', ssSilver: 'silver', ssWhite: 'white', ssForest: 'green', ssBlue: 'blue', ssTan: 'tan', ssTeal: 'teal', ssCopper: 'copper' };
const VEH = [['ssPickupCrew', 'pickup_crew', ['ssRed', 'ssSilver']], ['ssPickupWork', 'pickup_work', ['ssWhite', 'ssForest']], ['ssVan', 'van', ['ssWhite', 'ssBlue']],
  ['ssSedan', 'sedan', ['ssTan', 'ssTeal']], ['ssCrossover', 'crossover', ['ssCopper', 'ssSilver']]];
/* where each body parks: the key scene row on main that already parks this kind of vehicle there (another kit's vehicle stands in it
   today; the open scene drafts leave these rows as they are). at: the row's At, ground metres (x east, y north); z: its Z, metres
   above datum; dir: its Dir, the kit's dir (0 N, then counterclockwise: 1 NW, 2 W ... 4 S ... 7 NE). A body with no such row gets a
   spot of its own, marked proposed. checks/check-kit.cjs reads each row back from the key scene. */
const PARKED = {
  ssPickupCrew: { scene: 'keyscene.nmc_north_creek', row: 'vehicle.nmc_waterfront_7_truck', at: [2.8, 207.1], z: 5.27, dir: 4,
    there: "VehicleIso, preset crewCall: lot 7's pickup, backed into the drive" },
  ssPickupWork: { scene: 'keyscene.nmc_south_shore', row: 'vehicle.nmc_south_shore_6_truck', at: [-289, -100.3], z: 6, dir: 4,
    there: "VehicleIso, preset workhorse: the boatbuilder's pickup up the drive" },
  ssVan: { scene: 'keyscene.nmc_main_street', row: 'vehicle.nmc_bakery_van', at: [-195.6, 256.95], z: 6, dir: 4,
    there: "VanIso, preset courier: the bakery's van behind the corner block" },
  ssSedan: { scene: 'keyscene.nmc_main_street', row: 'vehicle.nmc_lot_car_s0', at: [-266.62, 259.25], z: 6, dir: 4,
    there: 'NmcMainStreet msCar: a sedan, parked in the lot' },
  ssCrossover: { scene: 'keyscene.nmc_main_street', row: 'vehicle.nmc_lot_car_s3', at: [-258.37, 259.25], z: 6, dir: 4,
    there: 'NmcMainStreet msCar: a small SUV, parked in the lot' },
};
const COMPASS = ['N', 'NW', 'W', 'SW', 'S', 'SE', 'E', 'NE'], FACING = { 0: 'n', 2: 'w', 4: 's', 6: 'e' };
const KEY = 3;   // the hex given for a ramp: its fourth step of six (dark to light), the colour the model is painted before the light pass
const BOATS = [['ssBuffDory', 'buff_dory'], ['ssPunt', 'plank_skiff'], ['ssAluSkiff', 'alu_skiff'], ['ssWorkSkiff', 'work_skiff']];
// held out of the game: the game already has the dory and the punt as full boat models (DoryIso, PuntIso), so these two stay
// drawable here (BOATS, boats.js) but the bake writes no sprite, meta, row or fixture for them
const HELD = new Set(['buff_dory', 'plank_skiff']);
const HAUL = { keelUp: 'upside down on two trestles', skids: 'upright on two skids', trailer: 'on its trailer', blocks: 'on keel blocks and jack stands' };
function plan(ctx) { const NS = ctx.NmcStores, SS = ctx.NmcStreetShore, P = [];
  for (const [kind, base, paints] of VEH) for (const paint of paints) { const name = 'nmc_parked_' + base + '_' + PAINT[paint];
    P.push({ group: 'Vehicles', name, id: 'prop.' + name, kind, o: { paint }, facings: ALL4, label: SS.VEHICLES[kind].label + ' (' + PAINT[paint] + ')',
      foot: 'the ground under the middle of the body (the plan centre of the four tyres, z 0)', layer: 'raised', walk: 'behind', state: '' }); }
  for (const [kind, base] of BOATS) { if (HELD.has(base)) continue; const Hh = SS.BOATS[kind];
    for (const state of Hh.states) { const name = 'nmc_' + base + '_' + state;
      P.push({ group: 'Boats', name, id: 'prop.' + name, kind, o: { state }, facings: ALL4, state,
        label: Hh.label + (state === 'moored' ? ', moored' : ', hauled out ' + HAUL[Hh.haul]),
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

// ---- the vehicle data: one entry per body, from vehicles.js's own numbers -------------------------------------------------------
function vehicleData(ctx, pics) { const RA = ctx.NmcStores.RAMP, V = ctx.NmcStreetShore.VEHICLES;
  return { schema: SCHEMA + '/vehicles', kit: KITREL,
    status: 'reference only: these bodies are not game sprites (no sprite, SetPieceDef row or identity under Assets/); the pictures and these numbers are for whoever builds the game\u2019s vehicles',
    units: 'metres; colours sRGB hex',
    frame: 'lengthM nose to tail bumper, widthM over the body (mirrors left out), heightM ground to the highest point (rack or rails included), roofM ground to the roof; axlesM from the body\u2019s middle, + toward the tail; wheelDiameterM over the tyre',
    period: 'not ruled: era says what each drawing reads as, so one set stays consistent; the game\u2019s period is the owner\u2019s call',
    paints: 'body, trim and glass: the fourth of each ramp\u2019s six steps (dark to light), the colour the model is painted; rampHex gives all six. trim is the bumpers (chrome on the pickups). The pictures carry the 14:00 light pass on top, so a sunlit roof reads about two steps lighter',
    pictures: 'files in ' + REF + ', named <name>_<facing>.png: ' + PPU + ' px to the metre, ' + ELEV + ' degree camera, 14:00; facing n e s w is the compass point the nose points to; pivotPx is the ground centre',
    parked: 'scene: the key scene id; row: its row id; atM: the row\u2019s At (ground metres, x east, y north); zM: its Z (metres above datum); dir: its Dir (the kit\u2019s, counterclockwise from N); proposed: false when the row is on main',
    vehicles: VEH.map(([kind, base, paints]) => { const S = V[kind], d = ctx.NmcStores.dims(kind, { paint: paints[0] }), P = PARKED[kind];
      return { kind, name: base, label: S.label, style: S.style, era: S.era, lengthM: S.L, widthM: S.W, heightM: r3(d.h), roofM: Math.max(...S.prof.map(q => q[1])),
        wheelbaseM: r3(S.axles[1] - S.axles[0]), axlesM: { front: S.axles[0], rear: S.axles[1] }, wheelDiameterM: r3(2 * S.R),
        paints: paints.map(paint => ({ paint: PAINT[paint], body: RA[paint][KEY], trim: RA[S.bumper][KEY], glass: RA.ssGlass[KEY], ramps: { body: paint, trim: S.bumper, glass: 'ssGlass' },
          rampHex: { body: RA[paint], trim: RA[S.bumper], glass: RA.ssGlass }, pictures: pics['nmc_parked_' + base + '_' + PAINT[paint]] })),
        parked: { scene: P.scene, row: P.row, atM: { x: P.at[0], y: P.at[1] }, zM: P.z, dir: P.dir, compass: COMPASS[P.dir], facing: FACING[P.dir], source: 'the key scene row on main',
          proposed: false, standsThere: P.there } }; }) }; }
// JSON with every array of plain values on one line, and every small flat object too (no string in an array holds a comma, and no
// string holds a bracket or a brace, so neither join can split one)
const tidy = (o) => JSON.stringify(o, null, 1).replace(/\[\s*([^\[\]{}]*?)\s*\]/g, (m, body) => '[' + body.split(/,\s*/).join(', ') + ']')
  .replace(/\{\n([^{}]*?)\n\s*\}/g, (m, body) => { const one = '{ ' + body.split(/,\n\s*/).map(x => x.trim()).join(', ') + ' }'; return one.length <= 150 ? one : m; });

// ---- one light-pass picture -----------------------------------------------------------------------------------------------------
function shot(ctx, p, dir, night) {
  const sky = ctx.WeatherSky.at(night ? NIGHT : DAY), r = ctx.NmcStores.render(p.kind, dir, Object.assign({ sky, weather: 0 }, p.o, night ? { need: 1 } : {}));
  let masked = 0;
  if (p.o.state === 'moored') { const gb = r.fr.gb, TAGS = r.fr.mdl.TAGS;
    for (let i = 0; i < r.w * r.h; i++) if (gb.a[i] && /^out\./.test(TAGS[gb.tg[i]] || '') && gb.Z[i] < 0) { r.rgba[i * 4 + 3] = 0; masked++; } }
  const look = LOOK.flatten(r, LOOK_BY_GROUP[p.group]);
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
  const manifest = { schema: SCHEMA, kit: KITREL, ppu: PPU, elevationDeg: ELEV, sky: DAY, look: { file: KITREL + '/lib/look.cjs', tuning: LOOK.TUNING, byGroup: LOOK_BY_GROUP },
    facings: 'n e s w: the compass point the nose, bow or show face points to; rigDir is the kit’s (counterclockwise from north), setPieceFrame SetPieceDef’s clockwise frame (8 - rigDir) % 8',
    lights: 'none: no piece has a lamp or a lit pane (vehicles parked, lamps off), so no _glow picture',
    vehicles: 'reference only, not game pieces: ' + VDATA + ' and ' + REF, pieces: [] };
  for (const folder of ['', '/Boats', '/Bluff']) put(ART + folder + '.meta', M.folderMeta(guid(ART + folder)));
  const pics = {};
  for (const p of P) {
    if (p.group === 'Vehicles') {   // reference only: the picture in the kit, no meta, no row, no fixture
      for (const f of p.facings) { const s = shot(ctx, p, FACE[f], false), rel = REF + '/' + spriteName(p, f) + '.png', pngBuf = H.png(s.w, s.h, s.rgba);
        put(rel, pngBuf); (pics[p.name] = pics[p.name] || []).push({ facing: f, file: spriteName(p, f) + '.png', w: s.w, h: s.h, pivotPx: [s.px, s.py] });
        sources.outputs.push({ path: rel, rgbaSha256: H.sha(Buffer.from(s.rgba)), fileSha256: H.sha(pngBuf), lookPixels: s.look });
        if (log) log(rel + '  ' + s.w + 'x' + s.h + '  pivot ' + s.px + ',' + s.py + '  look ' + s.look); }
      continue; }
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
  const mrel = ART + '/StreetAndShore.bake.json'; put(mrel, JSON.stringify(manifest, null, 1) + '\n'); put(mrel + '.meta', M.textMeta(guid(mrel)));
  put(VDATA, tidy(vehicleData(ctx, pics)) + '\n');
  put(KITREL + '/sources.json', JSON.stringify(sources, null, 1) + '\n');
  return { files, manifest, plan: P, ctx }; }

function write(outRoot, files) { for (const [rel, buf] of files) { const f = path.join(outRoot, rel); fs.mkdirSync(path.dirname(f), { recursive: true }); fs.writeFileSync(f, buf); } }
if (require.main === module) { const outRoot = path.resolve(process.argv[2] || H.ROOT), t0 = Date.now(), B = bake(outRoot, console.log); write(outRoot, B.files);
  console.log('WROTE ' + B.files.size + ' files (' + B.manifest.pieces.length + ' game pieces, ' + B.plan.filter(p => p.group === 'Vehicles').length + ' reference vehicles) in ' + ((Date.now() - t0) / 1000).toFixed(1) + ' s'); }
module.exports = { KITREL, ART, DATA, FIX, REF, VDATA, DAY, NIGHT, PPU, ELEV, FACE, SCRIPTS, PARKED, VEH, BOATS, HELD, plan, shot, geometry, vehicleData, bake, write, spriteName };
