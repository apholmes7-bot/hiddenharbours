'use strict';
/* bake.cjs: re-bakes every picture of the carry and shellfish kit, its meta, the sidecars, the contract, the five set-piece
   rows and their identity fixtures, and sources.json, byte for byte.
     node docs/art/rigs/carry-shellfish-kit/bake.cjs
   Node 18+, built-ins only. Writes:
     Assets/_Project/Art/Sprites/DeckGear/Carry/Carry<Piece>_<State>_<face>.png (+ .meta)     pivot = the ground under the middle
     Assets/_Project/Art/Sprites/Shore/ShellfishBeds/<Kind>Bed_<State>_<Variant>.png (+ .meta) pivot = middle of the near edge
     Assets/_Project/Art/Sprites/DeckGear/Carry/carryShellfishKit.contract.json (+ .meta)      every picture's size, pivot, metres
     Assets/_Project/Data/SetPieces/SetPiece_carryFishTray, _carryClamTote, _carryLobsterCrate, _stpMusselBed, _stpOysterBed
       .asset (+ .meta)
     Assets/Tests/EditMode/Fixtures/DefIdentityAdditions/<guid>.json (+ .meta)   one per new set-piece row
     docs/art/rigs/carry-shellfish-kit/gameplay/<piece>.gameplay.json, sources.json
   A meta that exists keeps its GUID and sprite ids; a new one takes ids derived from its path, so a bake from nothing is
   deterministic too. Files in the kit's own sprite folders that the plan no longer names are removed. */
const fs = require('fs'), path = require('path'), crypto = require('crypto');
const P = require('./lib/plan.cjs'), PNG = require('./lib/png.cjs'), M = require('./lib/meta.cjs');
const ROOT = P.ROOT, abs = (rel) => path.join(ROOT, rel);
const r4 = (v) => Math.round(v * 10000) / 10000;
const SIN = Math.sin(40 * Math.PI / 180), COS = Math.cos(40 * Math.PI / 180);
// build() collects every output here (repo-relative path -> bytes); main() writes them, check-kit.cjs compares them to the disk
let OUT = null;
const write = (rel, data) => { OUT.set(rel, Buffer.isBuffer(data) ? data : Buffer.from(data, 'utf8')); };
const shaText = (f) => crypto.createHash('sha256').update(P.lf(f)).digest('hex');
const SETPIECE_SCRIPT = '01b51978faec4dbb8e54e23107a97ef5';   // SetPieceDef.cs.meta
const CONTRACT = P.CARRY_DIR + '/carryShellfishKit.contract.json';

function folderMetas() {
  for (const dir of P.DIRS) { const f = abs(dir) + '.meta'; M.seedFor(dir); write(dir + '.meta', M.folderMeta(M.readOr(f))); }
}

function bakePictures(plan) {
  const out = new Map();
  for (const pic of plan.pictures) {
    const im = pic.draw(), rel = pic.folder + '/' + pic.name + '.png';
    write(rel, PNG.encode(im.w, im.h, im.rgba));
    M.seedFor(rel);
    const meta = M.spriteMeta(M.readOr(abs(rel) + '.meta'), pic.name, im.w, im.h, im.px / im.w, (im.h - im.py) / im.h);
    write(rel + '.meta', meta);
    out.set(pic.name, { im, rel, sha: PNG.sha(im.rgba), guid: M.guidOf(meta), fileID: M.internalIdOf(meta) });
  }
  return out;
}

// a model point (piece metres) on screen at a rig dir: pixels from the picture's top-left (the solid renderer's projection)
function pointPx(p, dir, im) {
  const a = dir * Math.PI / 4, c = Math.cos(a), s = Math.sin(a), x = p[0] * c - p[1] * s, y = p[0] * s + p[1] * c, k = dir % 2 ? 0.5 : SIN;
  return [r4(im.px + x * P.PPM), r4(im.py - (y * k + p[2] * COS) * P.PPM)];
}

function pictureRow(piece, pic, b) {
  const { im } = b;
  const row = { name: pic.name, file: b.rel.replace('Assets/_Project/Art/Sprites/', ''), state: pic.state, w: im.w, h: im.h, pivotPx: [im.px, im.py],
    pivotUnity: [r4(im.px / im.w), r4((im.h - im.py) / im.h)], metres: [r4(im.w / P.PPM), r4(im.h / P.PPM)], guid: b.guid, fileID: b.fileID };
  if (piece.kind === 'carry') {
    row.dir = pic.dir; row.showFaces = pic.heading;
    row.grips = {};
    for (const g of ['gripL', 'gripR']) { const [x, y] = pointPx(piece.grips[g], pic.dir, im); row.grips[g] = { x, y, m: piece.grips[g] }; }
  } else { row.variant = pic.variant; row.cover = r4(im.cover); }
  return row;
}

// a container's footprint at a rig dir: its rectangle turned dir x 45 degrees counterclockwise
function footprint(dims, dir) {
  const a = dir * Math.PI / 4, c = Math.cos(a), s = Math.sin(a), hx = dims.length / 2, hy = dims.width / 2;
  return [[hx, hy], [-hx, hy], [-hx, -hy], [hx, -hy]].map(([x, y]) => [r4(x * c - y * s), r4(x * s + y * c)]);
}

function carryFacts(piece, state) {
  const w = piece.weight, fill = { empty: 0, part: w.partFill, full: 1 }[state];
  return { handsNeeded: 2, stance: 'tray', emptyKg: w.emptyKg, fullKg: w.fullKg, partFill: w.partFill, fill,
    weightKg: r4(w.emptyKg + (w.fullKg - w.emptyKg) * fill), holds: w.holds, grips: piece.grips,
    gripsAre: 'metres from the pivot (+x along the length, +y the show face, +z up): the middle of each end’s hand hold. gripL and gripR are the carrier’s left and right hand standing at the +y long side, facing the container (toward -y)' };
}
const STANDS = { standsOn: ['ground', 'deck'], onDeck: 'the same picture: nothing under it changes how it looks (no shadow is painted); its pivot goes on the deck point' };

function sidecar(piece, baked) {
  const rows = piece.pictures.map((p) => pictureRow(piece, p, baked.get(p.name)));
  const side = { schema: 'hidden-harbours/carry-shellfish-piece@1', generatedBy: P.KIT_REL + '/bake.cjs', key: piece.key, id: piece.id, name: piece.label,
    what: piece.what, kind: piece.kind, ppu: P.PPM, scale: 1, elevationDeg: 40, anchor: piece.anchor, lights: null, night: 'none: nothing on it carries a light',
    states: piece.states };
  if (piece.kind === 'carry') {
    Object.assign(side, { dims: piece.dims, top: piece.top, sortLine: 'y-sort at the pivot (its ground point)',
      carry: { handsNeeded: 2, stance: 'tray', emptyKg: piece.weight.emptyKg, fullKg: piece.weight.fullKg, partFill: piece.weight.partFill,
        weightKg: Object.fromEntries(piece.states.map((s) => [s, carryFacts(piece, s).weightKg])), holds: piece.weight.holds, grips: piece.grips,
        gripsAre: carryFacts(piece, 'full').gripsAre, perPicture: 'pictures[].grips: the two grips in each picture’s pixels from its top-left, and in metres (m)' },
      ...STANDS,
      view: 'straight-on facings (rig dir 0, 2, 4, 6): the 40 degree view; diagonal facings: depth stepped 2:1 (0.5 px per px) for even steps, heights at cos 40',
      footprint: 'polygon, metres from the pivot, per rig dir (blocks walk)', footprints: [0, 1, 2, 3, 4, 5, 6, 7].map((d) => ({ dir: d, showFaces: P.FACE[d], points: footprint(piece.dims, d) })) });
    if (piece.part === 'lobsterCrate') side.sameAs = 'the deck catch kit’s prop.lobster_crate (#1686, not on main): the same crate, size and wood, redrawn here (open top, live lobster seen from above), so the pictures now differ from #1686; this row is the crate the player lifts, and one picture set can serve both rows later';
  } else {
    Object.assign(side, { variants: piece.variants, groundMetres: piece.groundMetres, tileStepPx: [64, 40], turns: false, layer: 'floor', sortLine: 'floor: drawn under figures',
      sits: 'over the terrain’s own bare rock: transparent where the rock is bare, so it takes the rock the ground draws',
      joins: 'every piece is a ragged patch that stands alone; any two pieces of the same state, any variants, any side, put together are exactly what the field drawing makes (the seam cells are the same in every piece), and no two pieces of any states make a straight edge over 6 px or a speck across the seam',
      drawnFor: 'the island’s south-west ledge: the West Ledges reef bench (coast.stp_west_ledges), bare at a spring low',
      pickingBeds: piece.shell === 'mussel' ? 'pickingbed.st_peters_mussels (its data stands at the bar-head beach today)' : 'pickingbed.st_peters_oysters (its data stands at the bar-head beach today)' });
  }
  side.pictures = rows;
  return side;
}

// ---- the set-piece rows (SetPieceDef), YAML as Unity writes it -----------------------------------------------------------
const q = (s) => '\'' + String(s).replace(/'/g, '\'\'') + '\'';
const asciiJson = (o) => JSON.stringify(o).replace(/[\u007f-￿]/g, (c) => '\\u' + c.charCodeAt(0).toString(16).padStart(4, '0'));
const v3 = (a) => '{x: ' + a[0] + ', y: ' + a[1] + ', z: ' + a[2] + '}', v2 = (a) => '{x: ' + a[0] + ', y: ' + a[1] + '}';
function frameYaml(b, dir, ind, bed) {
  const im = b.im, f = bed ? 'N' : P.FACE[dir];
  return [ind + '- Sprite: {fileID: ' + b.fileID + ', guid: ' + b.guid + ', type: 3}', ind + '  RigDir: ' + dir, ind + '  ShowFaces: ' + f,
    ind + '  BearingDeg: ' + P.BEARING[f], ind + '  CameraSees: ' + (bed ? 'the ground, north up (a bed does not turn)' : P.CAMERA_SEES(f)),
    ind + '  NativeSize: ' + v2([im.native.w, im.native.h]), ind + '  NativePivot: ' + v2([im.native.px, im.native.py]),
    ind + '  Crop: ' + v2([im.native.cropX, im.native.cropY]), ind + '  Pivot: ' + v2([im.px, im.py])];
}
function framesYaml(piece, sel, baked, ind) {
  const L = [];
  if (piece.kind === 'bed') {                      // a bed does not turn: all eight frames are the one picture, drawn at rig dir 0
    const pic = piece.pictures.find((p) => p.state === sel.state && p.variant === sel.variant), b = baked.get(pic.name);
    for (let k = 0; k < 8; k++) L.push(...frameYaml(b, 0, ind, true));
    return L;
  }
  for (let k = 0; k < 8; k++) {
    const dir = (8 - k) % 8, pic = piece.pictures.find((p) => p.state === sel.state && p.dir === dir);
    L.push(...frameYaml(baked.get(pic.name), dir, ind, false));
  }
  return L;
}
function collidersYaml(piece, ind) {
  if (piece.kind === 'bed') return [ind + 'Colliders: []'];
  const pts = footprint(piece.dims, 0);
  return [ind + 'Colliders:', ind + '- Type: polygon', ind + '  Blocks: walk', ind + '  Points:', ...pts.map((p) => ind + '  - ' + v2(p))];
}
function anchorsYaml(piece, ind) {
  if (piece.kind === 'bed') return [ind + 'Anchors: []'];
  const pts = { gripL: piece.grips.gripL, gripR: piece.grips.gripR, top: [0, 0, piece.top] };   // sorted by name
  return [ind + 'Anchors:', ...Object.keys(pts).sort().flatMap((n) => [ind + '- Name: ' + n, ind + '  Position: ' + v3(pts[n].map(r4))])];
}
function selections(piece) {
  if (piece.kind === 'carry') return piece.states.map((s) => ({ state: s, name: 'state=' + s, opts: { state: s } }));
  const out = [];
  for (const s of piece.states) for (const v of piece.variants) out.push({ state: s, variant: v, name: 'state=' + s + ',variant=' + v, opts: { state: s, variant: v } });
  return out;
}
function setPieceAsset(piece, baked, side) {
  const bed = piece.kind === 'bed';
  const bounds = bed ? [[-1, 0, 0], [1, piece.groundMetres[1], 0.05]]
    : [[r4(-piece.dims.length / 2), r4(-piece.dims.width / 2), 0], [r4(piece.dims.length / 2), r4(piece.dims.width / 2), r4(piece.top)]];
  const sels = selections(piece), main = sels[0], cell = [0, 0];
  for (const p of piece.pictures) { const im = baked.get(p.name).im; cell[0] = Math.max(cell[0], im.w); cell[1] = Math.max(cell[1], im.h); }
  // the row carries the gameplay facts only (the full per-picture table is in the sidecar and the contract)
  const gameplay = (sel) => {
    const g = { schema: side.schema, key: piece.key, id: piece.id, state: sel.state };
    if (bed) Object.assign(g, { variant: sel.variant, groundMetres: piece.groundMetres, tileStepPx: [64, 40], turns: false, anchor: piece.anchor, sits: side.sits,
      joins: side.joins, drawnFor: side.drawnFor, pickingBeds: side.pickingBeds, lights: null });
    else Object.assign(g, { dims: piece.dims, top: r4(piece.top), anchor: piece.anchor, footprint: footprint(piece.dims, 0), sortLine: side.sortLine,
      carry: carryFacts(piece, sel.state), ...STANDS, lights: null });
    return asciiJson(g);
  };
  const L = ['%YAML 1.1', '%TAG !u! tag:unity3d.com,2011:', '--- !u!114 &11400000', 'MonoBehaviour:', '  m_ObjectHideFlags: 0', '  m_CorrespondingSourceObject: {fileID: 0}',
    '  m_PrefabInstance: {fileID: 0}', '  m_PrefabAsset: {fileID: 0}', '  m_GameObject: {fileID: 0}', '  m_Enabled: 1', '  m_EditorHideFlags: 0',
    '  m_Script: {fileID: 11500000, guid: ' + SETPIECE_SCRIPT + ', type: 3}', '  m_Name: ' + piece.asset,
    '  m_EditorClassIdentifier: HiddenHarbours.Art::HiddenHarbours.Art.SetPieceDef', '  Id: ' + piece.id, '  DisplayName: ' + q(piece.label),
    '  RigKey: ' + piece.key, '  SceneId: ', '  BakedOptionsJson: ' + q(asciiJson(main.opts)), '  Layer: ' + (bed ? 'floor' : 'raised'), '  Walk: ' + (bed ? 'on' : 'solid'),
    '  Mount: ground', '  BoundsMin: ' + v3(bounds[0]), '  BoundsMax: ' + v3(bounds[1]), '  Frames:', ...framesYaml(piece, main, baked, '  '),
    '  CellSize: ' + v2(cell), '  PixelsPerMetre: 32', '  ElevationDeg: 40', '  BakedLit: 0', ...collidersYaml(piece, '  '),
    ...anchorsYaml(piece, '  '), '  Path: []', '  TideMarks: []', '  Words: []', '  HasLight: 0', '  Light:', '    Emitters: []', '    When: ',
    '  IsAnimated: 0', '  Animated:', '    Part: ', '    Input: ', '    Steps: 0', '    BakedAtDeg: 0', '    RigDir: 0', '    Headings: []',
    '  GameplayJson: ' + q(gameplay(main)), '  State: ' + main.state];
  L.push('  Variants:');
  for (const sel of sels.slice(1)) L.push('  - Name: ' + sel.name, '    BakedOptionsJson: ' + q(asciiJson(sel.opts)), '    GameplayJson: ' + q(gameplay(sel)),
    '    BoundsMin: ' + v3(bounds[0]), '    BoundsMax: ' + v3(bounds[1]), '    Frames:', ...framesYaml(piece, sel, baked, '    '),
    ...anchorsYaml(piece, '    '), ...collidersYaml(piece, '    '));
  L.push('  HasVendor: 0', '  Vendor:', '    Seller: ', '    At: {x: 0, y: 0, z: 0}', '');
  return L.join('\n');
}

function build() {
  OUT = new Map();
  const ctx = P.load(), plan = P.plan(ctx);
  folderMetas();
  const baked = bakePictures(plan), sides = {};
  for (const piece of plan.pieces) {
    sides[piece.key] = sidecar(piece, baked);
    write(P.KIT_REL + '/gameplay/' + piece.key + '.gameplay.json', JSON.stringify(sides[piece.key], null, 2) + '\n');
  }
  const contract = { schema: 'hidden-harbours/carry-shellfish-kit-contract@1', generatedBy: P.KIT_REL + '/bake.cjs', ppu: P.PPM, scale: 1, elevationDeg: 40,
    alpha: 'binary', keyline: false, pivot: 'each picture’s pivot is its ground point (a container: the ground under its middle; a bed: the middle of its near edge)',
    files: 'relative to Assets/_Project/Art/Sprites/', pieces: plan.pieces.map((p) => sides[p.key]) };
  write(CONTRACT, JSON.stringify(contract, null, 2) + '\n'); M.seedFor(CONTRACT); write(CONTRACT + '.meta', M.textMeta(M.readOr(abs(CONTRACT) + '.meta')));

  for (const piece of plan.pieces) {
    const rel = P.SETPIECE_DIR + '/' + piece.asset + '.asset';
    write(rel, setPieceAsset(piece, baked, sides[piece.key]));
    M.seedFor(rel); const meta = M.nativeMeta(M.readOr(abs(rel) + '.meta')); write(rel + '.meta', meta);
    const guid = M.guidOf(meta), fx = P.FIXTURE_DIR + '/' + guid + '.json';
    write(fx, JSON.stringify({ Type: 'HiddenHarbours.Art.SetPieceDef', Guid: guid, Id: piece.id }, null, 2) + '\n');
    M.seedFor(fx); write(fx + '.meta', M.textMeta(M.readOr(abs(fx) + '.meta')));
  }

  const sources = { note: 'sha256 of every script the bake runs (LF text) and of every picture’s raw RGBA pixels. check-kit.cjs holds the bake to these.',
    scripts: [...P.SCRIPTS, 'lib/plan.cjs', 'lib/png.cjs', 'lib/meta.cjs', 'bake.cjs'].map((s) => ({ path: P.KIT_REL + '/' + s, sha256Lf: shaText(path.join(P.KIT, s)) })),
    pictures: Object.fromEntries([...baked.entries()].map(([, b]) => [b.rel, b.sha])) };
  write(P.KIT_REL + '/sources.json', JSON.stringify(sources, null, 2) + '\n');
  const out = OUT; OUT = null;
  return { out, plan, ctx, baked, sources };
}

function main() {
  const { out, plan, baked } = build();
  for (const [rel, data] of out) { fs.mkdirSync(path.dirname(abs(rel)), { recursive: true }); fs.writeFileSync(abs(rel), data); }
  // a file in the kit's own sprite folders that the plan no longer names is stale: remove it
  for (const dir of P.DIRS) for (const f of fs.readdirSync(abs(dir))) {
    if (!out.has(dir + '/' + f)) { fs.unlinkSync(path.join(abs(dir), f)); console.log('REMOVED stale ' + dir + '/' + f); }
  }
  console.log('BAKED ' + baked.size + ' pictures, ' + plan.pieces.length + ' sidecars, 1 contract, ' + plan.pieces.length + ' set-piece rows (' + out.size + ' files)');
}
if (require.main === module) main();
module.exports = { build, footprint, pointPx };
