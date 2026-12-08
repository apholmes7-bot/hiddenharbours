'use strict';
/* bake.cjs: re-bakes every picture of the deck-catch kit, its meta, the sidecars, the contract, the set-piece row and
   their identity fixtures, and sources.json, byte for byte.
     node docs/art/rigs/deck-catch-kit/bake.cjs
   Node 18+, built-ins only. Writes:
     Assets/_Project/Art/Sprites/DeckGear/DeckCatch/<Name>.png (+ .meta)   lobsters and crabs; pivot = the ground point
     the pixels (only) of main's sheets the kit replaces, plan.cjs REPLACE: Fishing/LobsterDeck, RockCrabDeck, GreenCrabDeck,
       Storage/CatchItem2_lobster, CatchItem2_crab, Crust2Held_lobster, PotWood, PotWoodWet (their .meta is never written)
     Assets/_Project/Art/Sprites/DeckGear/Buoys/Marks/BuoyMark_<Scheme>.png (+ .meta)
     Assets/_Project/Art/Sprites/DeckGear/LobsterPot/LobsterPot_<Empty|Catch>_<face>.png (+ .meta)
     Assets/_Project/Art/Sprites/DeckGear/DeckCatch/deckCatchKit.contract.json (+ .meta)   every picture's size, pivot, metres
     Assets/_Project/Data/SetPieces/SetPiece_lobsterPot.asset (+ .meta)   (the crate and its stack are held: plan.cjs HOLD)
     Assets/Tests/EditMode/Fixtures/DefIdentityAdditions/<guid>.json (+ .meta)   one per new set-piece row
     docs/art/rigs/deck-catch-kit/gameplay/<piece>.gameplay.json, sources.json
   A meta that exists keeps its GUID and sprite ids; a new one takes ids derived from its path, so a bake from nothing is
   deterministic too. Files in the kit's own sprite folders that the plan no longer names are removed. */
const fs = require('fs'), path = require('path'), crypto = require('crypto');
const P = require('./lib/plan.cjs'), PNG = require('./lib/png.cjs'), M = require('./lib/meta.cjs');
const ROOT = P.ROOT, abs = (rel) => path.join(ROOT, rel);
const r4 = (v) => Math.round(v * 10000) / 10000;
// build() collects every output here (repo-relative path -> bytes); main() writes them, check-kit.cjs compares them to the disk
let OUT = null;
const write = (rel, data) => { OUT.set(rel, Buffer.isBuffer(data) ? data : Buffer.from(data, 'utf8')); };
const shaText = (f) => crypto.createHash('sha256').update(P.lf(f)).digest('hex');
const SETPIECE_SCRIPT = '01b51978faec4dbb8e54e23107a97ef5';   // SetPieceDef.cs.meta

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

// main's sheets this kit replaces (plan.cjs REPLACE): the pixels only, at main's path and size; the .meta is never written
function bakeReplacements(baked) {
  const out = new Map();
  for (const r of P.REPLACE) {
    const rgba = new Uint8Array(r.w * r.h * 4);
    for (const c of r.cells) {
      const b = baked.get(c.pic); if (!b) throw new Error('REPLACE ' + r.path + ': no picture ' + c.pic);
      const im = b.im, ox = c.x + c.px - (c.anchor === 'foot' ? Math.round(im.w / 2) : im.px), oy = c.y + c.py - (c.anchor === 'foot' ? im.h : im.py);
      if (ox < c.x || oy < c.y || ox + im.w > c.x + c.w || oy + im.h > c.y + c.h) throw new Error('REPLACE ' + r.path + ': ' + c.pic + ' does not fit its cell');
      for (let y = 0; y < im.h; y++) for (let x = 0; x < im.w; x++) {
        const s = (y * im.w + x) * 4; if (!im.rgba[s + 3]) continue;
        rgba.set(im.rgba.subarray(s, s + 4), ((oy + y) * r.w + ox + x) * 4);
      }
    }
    write(r.path, PNG.encode(r.w, r.h, rgba));
    out.set(r.path, PNG.sha(rgba));
  }
  return out;
}

function pictureRow(pic, b) {
  const { im } = b;
  return { name: pic.name, file: b.rel.replace('Assets/_Project/Art/Sprites/', ''), heading: pic.heading, state: pic.state, dir: pic.dir, scheme: pic.scheme,
    w: im.w, h: im.h, pivotPx: [im.px, im.py], pivotUnity: [r4(im.px / im.w), r4((im.h - im.py) / im.h)],
    metres: [r4(im.w / P.PPM), r4(im.h / P.PPM)], guid: b.guid, fileID: b.fileID };
}

// the crate's footprint at a rig dir: its 0.9 x 0.6 m rectangle turned dir x 45 degrees counterclockwise
function footprint(dims, dir) {
  const a = dir * Math.PI / 4, c = Math.cos(a), s = Math.sin(a), hx = dims.length / 2, hy = dims.width / 2;
  return [[hx, hy], [-hx, hy], [-hx, -hy], [hx, -hy]].map(([x, y]) => [r4(x * c - y * s), r4(x * s + y * c)]);
}

function sidecar(piece, baked, ctx) {
  const rows = piece.pictures.map((p) => pictureRow(p, baked.get(p.name)));
  const side = { schema: 'hidden-harbours/deck-catch-piece@1', generatedBy: 'deck-catch-kit bake.cjs', key: piece.key, name: piece.label, what: piece.what,
    kind: piece.kind, ppu: P.PPM, scale: 1, elevationDeg: 40, anchor: piece.anchor, lights: null, night: 'none: nothing on it carries a light',
    sortLine: piece.kind === 'held' ? 'the carrier’s: draw it with the hand that holds it' : 'y-sort at the pivot (its ground point)',
    pictures: rows };
  if (piece.bodyMetres) side.bodyMetres = piece.bodyMetres;
  if (piece.kind === 'deck') side.footprint = 'none: deck catch does not block';
  if (piece.kind === 'setpiece') {
    side.id = piece.id; side.dims = piece.dims; side.top = piece.top; side.states = piece.states;
    if (piece.replaces) side.replaces = piece.replaces;
    side.view = 'straight-on facings (rig dir 0, 2, 4, 6): the 40 degree view; diagonal facings: depth stepped 2:1 (0.5 px per px) for even steps, heights at cos 40';
    side.footprint = 'polygon, metres from the pivot, per rig dir (blocks walk)'; side.footprints = [0, 1, 2, 3, 4, 5, 6, 7].map((d) => ({ dir: d, showFaces: P.FACE[d], points: footprint(piece.dims, d) }));
  }
  if (piece.kind === 'buoy') {
    const BM = ctx.BuoyMarks;
    side.schemes = BM.SCHEMES; side.fishers = BM.FISHERS; side.player = BM.PLAYER;
    side.coats = 'deck-loop buoy: top = spindle and ball, sec = upper float, pri = lower float; pot float on the water: body = pri, band = sec';
  }
  return side;
}

// ---- the set-piece rows (SetPieceDef), YAML as Unity writes it -----------------------------------------------------------
const q = (s) => '\'' + String(s).replace(/'/g, '\'\'') + '\'';
const asciiJson = (o) => JSON.stringify(o).replace(/[\u007f-￿]/g, (c) => '\\u' + c.charCodeAt(0).toString(16).padStart(4, '0'));
const v3 = (a) => '{x: ' + a[0] + ', y: ' + a[1] + ', z: ' + a[2] + '}', v2 = (a) => '{x: ' + a[0] + ', y: ' + a[1] + '}';
function framesYaml(piece, state, baked, ind) {
  const L = [];
  for (let k = 0; k < 8; k++) {
    const dir = (8 - k) % 8, pic = piece.pictures.find((p) => p.state === state && p.dir === dir), b = baked.get(pic.name), im = b.im, f = P.FACE[dir];
    L.push(ind + '- Sprite: {fileID: ' + b.fileID + ', guid: ' + b.guid + ', type: 3}', ind + '  RigDir: ' + dir, ind + '  ShowFaces: ' + f,
      ind + '  BearingDeg: ' + P.BEARING[f], ind + '  CameraSees: ' + P.CAMERA_SEES(f),
      ind + '  NativeSize: ' + v2([im.native.w, im.native.h]), ind + '  NativePivot: ' + v2([im.native.px, im.native.py]),
      ind + '  Crop: ' + v2([im.native.cropX, im.native.cropY]), ind + '  Pivot: ' + v2([im.px, im.py]));
  }
  return L;
}
function collidersYaml(piece, ind) {
  const pts = footprint(piece.dims, 0);
  return [ind + '- Type: polygon', ind + '  Blocks: walk', ind + '  Points:', ...pts.map((p) => ind + '  - ' + v2(p))];
}
function setPieceAsset(piece, baked, ctx, sidecarObj) {
  const D = piece.dims, top = piece.top;
  const bounds = [[r4(-D.length / 2), r4(-D.width / 2), 0], [r4(D.length / 2), r4(D.width / 2), r4(top)]];
  const main = piece.states[0], cell = [0, 0];
  for (const p of piece.pictures) { const im = baked.get(p.name).im; cell[0] = Math.max(cell[0], im.w); cell[1] = Math.max(cell[1], im.h); }
  // the row carries the gameplay facts only (the full per-picture table is in the sidecar and the contract)
  const gameplay = (state) => asciiJson({ schema: sidecarObj.schema, key: piece.key, id: piece.id, state, dims: D, top: r4(top), anchor: piece.anchor,
    footprint: footprint(D, 0), sortLine: sidecarObj.sortLine, lights: null });
  const L = ['%YAML 1.1', '%TAG !u! tag:unity3d.com,2011:', '--- !u!114 &11400000', 'MonoBehaviour:', '  m_ObjectHideFlags: 0', '  m_CorrespondingSourceObject: {fileID: 0}',
    '  m_PrefabInstance: {fileID: 0}', '  m_PrefabAsset: {fileID: 0}', '  m_GameObject: {fileID: 0}', '  m_Enabled: 1', '  m_EditorHideFlags: 0',
    '  m_Script: {fileID: 11500000, guid: ' + SETPIECE_SCRIPT + ', type: 3}', '  m_Name: ' + piece.asset,
    '  m_EditorClassIdentifier: HiddenHarbours.Art::HiddenHarbours.Art.SetPieceDef', '  Id: ' + piece.id, '  DisplayName: ' + q(piece.label),
    '  RigKey: ' + piece.key, '  SceneId: ', '  BakedOptionsJson: ' + q(asciiJson({ state: main })), '  Layer: raised', '  Walk: solid', '  Mount: ground',
    '  BoundsMin: ' + v3(bounds[0]), '  BoundsMax: ' + v3(bounds[1]), '  Frames:', ...framesYaml(piece, main, baked, '  '),
    '  CellSize: ' + v2(cell), '  PixelsPerMetre: 32', '  ElevationDeg: 40', '  BakedLit: 0', '  Colliders:', ...collidersYaml(piece, '  '),
    '  Anchors:', '  - Name: top', '    Position: ' + v3([0, 0, top]), '  Path: []', '  TideMarks: []', '  Words: []', '  HasLight: 0', '  Light:', '    Emitters: []', '    When: ',
    '  IsAnimated: 0', '  Animated:', '    Part: ', '    Input: ', '    Steps: 0', '    BakedAtDeg: 0', '    RigDir: 0', '    Headings: []',
    '  GameplayJson: ' + q(gameplay(main)), '  State: ' + main];
  const variants = piece.states.slice(1);
  if (!variants.length) L.push('  Variants: []');
  else {
    L.push('  Variants:');
    for (const st of variants) L.push('  - Name: state=' + st, '    BakedOptionsJson: ' + q(asciiJson({ state: st })), '    GameplayJson: ' + q(gameplay(st)),
      '    BoundsMin: ' + v3(bounds[0]), '    BoundsMax: ' + v3(bounds[1]), '    Frames:', ...framesYaml(piece, st, baked, '    '),
      '    Anchors:', '    - Name: top', '      Position: ' + v3([0, 0, top]), '    Colliders:', ...collidersYaml(piece, '    '));
  }
  L.push('  HasVendor: 0', '  Vendor:', '    Seller: ', '    At: {x: 0, y: 0, z: 0}', '');
  return L.join('\n');
}

function build() {
  OUT = new Map();
  const ctx = P.load(), plan = P.plan(ctx);
  folderMetas();
  const baked = bakePictures(plan), replaced = bakeReplacements(baked), sides = {};
  for (const piece of plan.pieces) {
    sides[piece.key] = sidecar(piece, baked, ctx);
    write('docs/art/rigs/deck-catch-kit/gameplay/' + piece.key + '.gameplay.json', JSON.stringify(sides[piece.key], null, 2) + '\n');
  }
  const contract = { schema: 'hidden-harbours/deck-catch-kit-contract@1', generatedBy: 'docs/art/rigs/deck-catch-kit/bake.cjs', ppu: P.PPM, scale: 1, elevationDeg: 40,
    alpha: 'binary', keyline: false, pivot: 'each picture’s pivot is its ground point (deck catch: the middle of its footprint; held: the grip; crate and pot: the ground under the middle; buoy: under the keel)',
    files: 'relative to Assets/_Project/Art/Sprites/', pieces: plan.pieces.map((p) => sides[p.key]) };
  const cRel = P.CATCH_DIR + '/deckCatchKit.contract.json';
  write(cRel, JSON.stringify(contract, null, 2) + '\n'); M.seedFor(cRel); write(cRel + '.meta', M.textMeta(M.readOr(abs(cRel) + '.meta')));

  for (const piece of plan.pieces.filter((p) => p.kind === 'setpiece')) {
    const rel = P.SETPIECE_DIR + '/' + piece.asset + '.asset';
    write(rel, setPieceAsset(piece, baked, ctx, sides[piece.key]));
    M.seedFor(rel); const meta = M.nativeMeta(M.readOr(abs(rel) + '.meta')); write(rel + '.meta', meta);
    const guid = M.guidOf(meta), fx = P.FIXTURE_DIR + '/' + guid + '.json';
    write(fx, JSON.stringify({ Type: 'HiddenHarbours.Art.SetPieceDef', Guid: guid, Id: piece.id }, null, 2) + '\n');
    M.seedFor(fx); write(fx + '.meta', M.textMeta(M.readOr(abs(fx) + '.meta')));
  }

  const sources = { note: 'sha256 of every script the bake runs (LF text) and of every picture’s raw RGBA pixels. check-kit.cjs holds the bake to these.',
    scripts: [...P.SCRIPTS, 'lib/plan.cjs', 'lib/png.cjs', 'lib/meta.cjs', 'bake.cjs'].map((s) => ({ path: 'docs/art/rigs/deck-catch-kit/' + s, sha256Lf: shaText(path.join(P.KIT, s)) })),
    pictures: Object.fromEntries([...baked.entries()].map(([n, b]) => [b.rel, b.sha])),
    replaces: Object.fromEntries([...replaced.entries()]) };
  write('docs/art/rigs/deck-catch-kit/sources.json', JSON.stringify(sources, null, 2) + '\n');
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
  console.log('REPLACED the pixels of ' + P.REPLACE.length + ' sheets of main (metas untouched); held, not written: ' + Object.keys(P.HOLD).join(', '));
  console.log('BAKED ' + baked.size + ' pictures, ' + plan.pieces.length + ' sidecars, 1 contract, ' + plan.pieces.filter((p) => p.kind === 'setpiece').length + ' set-piece rows (' + out.size + ' files)');
}
if (require.main === module) main();
module.exports = { build, footprint };
