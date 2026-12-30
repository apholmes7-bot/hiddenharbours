'use strict';
/* bake.cjs: re-bakes every picture of the pallet loads kit, its meta, the sidecars, the contract, the four set-piece rows and
   their identity fixtures, and sources.json, byte for byte.
     node docs/art/rigs/pallet-loads-kit/bake.cjs
   Node 18+, built-ins only. Writes:
     Assets/_Project/Art/Sprites/Wharf/Pallets/PalletGma<Load>[_<Full|Half>]_<facing>.png (+ .meta)   pivot = the ground under the
                                                                                                   middle of the pallet
     Assets/_Project/Art/Sprites/Wharf/Pallets/palletLoadsKit.contract.json (+ .meta)   every picture's size, pivot, metres, pockets
     Assets/_Project/Data/SetPieces/SetPiece_palletGmaBare, _palletGmaGroceries, _palletGmaPropane, _palletGmaFishTotes .asset (+ .meta)
     Assets/Tests/EditMode/Fixtures/DefIdentityAdditions/<guid>.json (+ .meta)   one per new set-piece row
     docs/art/rigs/pallet-loads-kit/gameplay/<piece>.gameplay.json, sources.json
   A meta that exists keeps its GUID and sprite ids; a new one takes ids derived from its path, so a bake from nothing is
   deterministic too. Files in the kit's own sprite folder that the plan no longer names are removed. */
const fs = require('fs'), path = require('path'), crypto = require('crypto');
const P = require('./lib/plan.cjs'), PNG = require('./lib/png.cjs'), M = require('./lib/meta.cjs');
const ROOT = P.ROOT, abs = (rel) => path.join(ROOT, rel);
const r4 = (v) => Math.round(v * 10000) / 10000, r2 = (v) => Math.round(v * 100) / 100;
const SIN = Math.sin(40 * Math.PI / 180), COS = Math.cos(40 * Math.PI / 180);
// build() collects every output here (repo-relative path -> bytes); main() writes them, check-kit.cjs compares them to the disk
let OUT = null;
const write = (rel, data) => { OUT.set(rel, Buffer.isBuffer(data) ? data : Buffer.from(data, 'utf8')); };
const shaText = (f) => crypto.createHash('sha256').update(P.lf(f)).digest('hex');
const SETPIECE_SCRIPT = '01b51978faec4dbb8e54e23107a97ef5';   // SetPieceDef.cs.meta
const CONTRACT = P.SPRITE_DIR + '/palletLoadsKit.contract.json';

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

// a model point (piece metres) on screen at a rig dir: pixels from the picture's top-left (SetPieceDef.AnchorPixel)
function pointPx(p, dir, im) {
  const a = dir * Math.PI / 4, c = Math.cos(a), s = Math.sin(a), x = p[0] * c - p[1] * s, y = p[0] * s + p[1] * c;
  return [r4(im.px + x * P.PPM), r4(im.py - (y * SIN + p[2] * COS) * P.PPM)];
}

// ---- the load facts ------------------------------------------------------------------------------------------------------
function ratedKgAt(lift, loadCentre) {
  const F = P.FORKS, cf = loadCentre > F.ratedLoadCentre ? F.ratedLoadCentre / loadCentre : 1;
  const t = Math.min(1, Math.max(0, (lift - F.minLift) / (F.maxLift - F.minLift)));
  return F.ratedKg * cf * (1 + (F.ratedFractionAtMaxLift - 1) * t);
}
// what main's forks make of a gross mass with the pallet pushed fully on (its near edge at the fork heel)
function liftable(PAL, grossKg) {
  const F = P.FORKS, lc = PAL.depth / 2, pickup = ratedKgAt(PAL.pocketTop, lc), cf = Math.min(1, F.ratedLoadCentre / lc);
  let maxLift;
  if (grossKg > pickup) maxLift = null;
  else if (grossKg <= ratedKgAt(F.maxLift, lc)) maxLift = F.maxLift;
  else maxLift = F.minLift + (F.maxLift - F.minLift) * (1 - grossKg / (F.ratedKg * cf)) / (1 - F.ratedFractionAtMaxLift);
  return { by: F.implement, rating: F.carrier + ' ' + F.ratedKg + ' kg at a ' + F.ratedLoadCentre + ' m load centre, falling to ' + F.ratedFractionAtMaxLift +
      ' of that at full lift (' + F.maxLift + ' m)', loadCentreM: r4(lc), ratedAtPickupKg: r2(pickup), ratedAtTravelKg: r2(ratedKgAt(F.travelHeight, lc)),
    ratedAtFullLiftKg: r2(ratedKgAt(F.maxLift, lc)), canPickUp: grossKg <= pickup, maxLiftM: maxLift == null ? null : r4(maxLift),
    note: 'the fork code reads the load centre from the pallet’s middle (Pallet.Position), the forks fully in: half the pallet’s depth' };
}
function facts(PL, piece, state) {
  const PAL = PL.PALLET, L = piece.load[state];
  const goodsKg = r4(L.goods.reduce((a, g) => a + g.units * g.kgPerUnit, 0)), litres = r4(L.goods.reduce((a, g) => a + g.units * g.litresPerUnit, 0));
  const grossKg = r4(PAL.tareKg + goodsKg + L.extraKg), codeKg = r4(PAL.tareKg + goodsKg);
  const masses = [{ kg: PAL.tareKg, at: [0, 0, r4(PAL.deck / 2)] }, ...L.masses];
  const m = masses.reduce((a, q) => a + q.kg, 0), com = [0, 1, 2].map((k) => r4(masses.reduce((a, q) => a + q.kg * q.at[k], 0) / m));
  const top = r4(PAL.deck + L.heightAboveDeck);
  return { state, what: L.what, count: L.count, unit: L.unit || null, unitSize: L.unitSize || null, unitKg: L.unitKg == null ? null : L.unitKg,
    sizeM: L.block ? L.block : null, heightAboveDeckM: L.heightAboveDeck, overallHeightM: top,
    goods: L.goods, goodsKg, goodsLitres: litres, extraKg: L.extraKg, extraNote: L.extraNote, tareKg: PAL.tareKg, grossKg,
    forkCodeGrossKg: codeKg, forkCodeNote: L.extraKg ? 'Pallet.GrossMassKg reads tare + goods = ' + codeKg + ' kg; ' + L.extraKg + ' kg (' + L.extraNote + ') is not counted' : 'Pallet.GrossMassKg reads tare + goods: the same ' + codeKg + ' kg',
    fitsPallet: { kg: goodsKg <= PAL.capacityKg, litres: litres <= PAL.capacityLitres, capacity: PAL.carrier + ' ' + PAL.capacityKg + ' kg and ' + PAL.capacityLitres + ' litres of goods' },
    centreOfMassM: com, centreOfMassIs: 'the whole load with its pallet, metres from the pivot (+x across, +y along the stringers, +z up)',
    liftable: liftable(PAL, grossKg) };
}

function pictureRow(PL, piece, pic, b) {
  const { im } = b, PAL = PL.PALLET;
  const row = { name: pic.name, file: b.rel.replace('Assets/_Project/Art/Sprites/', ''), state: pic.state, dir: pic.dir, heads: pic.heading,
    cameraSees: P.CAMERA_SEES(pic.dir), w: im.w, h: im.h, pivotPx: [im.px, im.py], pivotUnity: [r4(im.px / im.w), r4((im.h - im.py) / im.h)],
    metres: [r4(im.w / P.PPM), r4(im.h / P.PPM)], guid: b.guid, fileID: b.fileID };
  const seen = P.ENDS_SEEN(pic.dir);
  row.pockets = {};
  for (const m of PL.pocketMouths()) { const [x, y] = pointPx(m.centre, pic.dir, im); row.pockets[m.name] = { x, y, seen: seen.includes(m.end) }; }
  const [dx, dy] = pointPx([0, 0, PAL.deck], pic.dir, im), top = PAL.deck + piece.load[pic.state].heightAboveDeck, [tx, ty] = pointPx([0, 0, top], pic.dir, im);
  row.deckTopPx = [dx, dy]; row.loadTopPx = [tx, ty];
  return row;
}

function footprint(PAL, dir) {
  const a = dir * Math.PI / 4, c = Math.cos(a), s = Math.sin(a), hx = PAL.width / 2, hy = PAL.depth / 2;
  return [[hx, hy], [-hx, hy], [-hx, -hy], [hx, -hy]].map(([x, y]) => [r4(x * c - y * s), r4(x * s + y * c)]);
}
function palletFacts(PL) {
  const PAL = PL.PALLET;
  return { id: PAL.id, carrier: PAL.carrier, depthM: PAL.depth, widthM: PAL.width, pocketBottomM: PAL.pocketBottom, pocketTopM: PAL.pocketTop, deckHeightM: PAL.deck,
    fourWay: PAL.fourWay, tareKg: PAL.tareKg, capacityKg: PAL.capacityKg, capacityLitres: PAL.capacityLitres,
    depthIs: 'along the stringers, the way the forks go in (the pallet’s own +y, its heading)', widthIs: 'across, the entry face (+x)',
    pockets: { perEnd: 2, widthM: PAL.pocketWidth, heightM: r4(PAL.pocketTop - PAL.pocketBottom), centresX: PAL.pocketCentresX, openFrom: 'the two 40 inch ends (two-way)' },
    built: { stringers: '3, 38 mm wide, the full depth', bottomBoards: '5, 16 mm thick', deckBoards: '7, 35 mm thick: two 140 mm lead boards, five of 89 mm',
      deckGapM: PL.BOARDS.gap, sideNotches: 'not drawn: main records the pallet as two-way and has no notch data' } };
}
function anchorsOf(PL, piece, state) {
  const PAL = PL.PALLET, f = facts(PL, piece, state), out = { centreOfMass: f.centreOfMassM, deckTop: [0, 0, PAL.deck], loadTop: [0, 0, f.overallHeightM] };
  for (const m of PL.pocketMouths()) out[m.name] = m.centre;
  return out;
}
const VIEW = 'the true 40 degree view at all eight facings (the diagonals too), as main’s vehicle rigs and its wharf pallet draw it';

function sidecar(PL, piece, baked) {
  const PAL = PL.PALLET;
  return { schema: 'hidden-harbours/pallet-load@1', generatedBy: P.KIT_REL + '/bake.cjs', key: piece.key, id: piece.id, name: piece.label, what: piece.what,
    ppu: P.PPM, scale: 1, elevationDeg: 40, view: VIEW, anchor: piece.anchor, lights: null, night: 'none: nothing on it carries a light',
    facings: 'rig dir d heads the pallet (+y) d x 45 degrees counterclockwise from north: a Pallet at HeadingDegrees h shows rig dir round(h / 45) mod 8',
    pallet: palletFacts(PL), pocketsClear: 'every load stands on the deck inside the footprint; nothing hangs below the deck, so each end’s two pockets show as two dark openings wherever that end faces the camera',
    states: piece.states, loads: Object.fromEntries(piece.states.map((s) => [s, facts(PL, piece, s)])),
    anchors: Object.fromEntries(piece.states.map((s) => [s, anchorsOf(PL, piece, s)])),
    anchorsAre: 'metres from the pivot: pocket<End><Side> = the middle of a pocket’s mouth (front = the +y end, L = -x); deckTop, loadTop, centreOfMass',
    sortLine: 'y-sort at the pivot (its ground point); on forks, the machine sorts the load',
    footprint: 'polygon, metres from the pivot, per rig dir (blocks walk while it stands on the ground)',
    footprints: [0, 1, 2, 3, 4, 5, 6, 7].map((d) => ({ dir: d, heads: P.FACE[d], points: footprint(PAL, d) })),
    pictures: piece.pictures.map((p) => pictureRow(PL, piece, p, baked.get(p.name))) };
}

// ---- the set-piece rows (SetPieceDef), YAML as Unity writes it -----------------------------------------------------------
const q = (s) => '\'' + String(s).replace(/'/g, '\'\'') + '\'';
const asciiJson = (o) => JSON.stringify(o).replace(/[\u007f-￿]/g, (c) => '\\u' + c.charCodeAt(0).toString(16).padStart(4, '0'));
const v3 = (a) => '{x: ' + a[0] + ', y: ' + a[1] + ', z: ' + a[2] + '}', v2 = (a) => '{x: ' + a[0] + ', y: ' + a[1] + '}';
function frameYaml(b, dir, ind) {
  const im = b.im, f = P.FACE[dir];
  return [ind + '- Sprite: {fileID: ' + b.fileID + ', guid: ' + b.guid + ', type: 3}', ind + '  RigDir: ' + dir, ind + '  ShowFaces: ' + f,
    ind + '  BearingDeg: ' + P.BEARING[f], ind + '  CameraSees: ' + P.CAMERA_SEES(dir),
    ind + '  NativeSize: ' + v2([im.native.w, im.native.h]), ind + '  NativePivot: ' + v2([im.native.px, im.native.py]),
    ind + '  Crop: ' + v2([im.native.cropX, im.native.cropY]), ind + '  Pivot: ' + v2([im.px, im.py])];
}
function framesYaml(piece, state, baked, ind) {
  const L = [];
  for (let k = 0; k < 8; k++) {
    const dir = (8 - k) % 8, pic = piece.pictures.find((p) => p.state === state && p.dir === dir);
    L.push(...frameYaml(baked.get(pic.name), dir, ind));
  }
  return L;
}
function collidersYaml(PL, ind) {
  return [ind + 'Colliders:', ind + '- Type: polygon', ind + '  Blocks: walk', ind + '  Points:', ...footprint(PL.PALLET, 0).map((p) => ind + '  - ' + v2(p))];
}
function anchorsYaml(PL, piece, state, ind) {
  const pts = anchorsOf(PL, piece, state);
  return [ind + 'Anchors:', ...Object.keys(pts).sort().flatMap((n) => [ind + '- Name: ' + n, ind + '  Position: ' + v3(pts[n].map(r4))])];
}
function setPieceAsset(PL, piece, baked) {
  const PAL = PL.PALLET, cell = [0, 0];
  for (const p of piece.pictures) { const im = baked.get(p.name).im; cell[0] = Math.max(cell[0], im.w); cell[1] = Math.max(cell[1], im.h); }
  const bounds = (state) => [[r4(-PAL.width / 2), r4(-PAL.depth / 2), 0], [r4(PAL.width / 2), r4(PAL.depth / 2), facts(PL, piece, state).overallHeightM]];
  // the row carries the gameplay facts only (the per-picture table is in the sidecar and the contract)
  const gameplay = (state) => {
    const f = facts(PL, piece, state);
    return asciiJson({ schema: 'hidden-harbours/pallet-load@1', key: piece.key, id: piece.id, state, pallet: PAL.id, goods: f.goods.map((g) => ({ good: g.good, units: g.units })),
      load: { what: f.what, count: f.count, unit: f.unit, unitSize: f.unitSize, unitKg: f.unitKg, sizeM: f.sizeM, heightAboveDeckM: f.heightAboveDeckM,
        overallHeightM: f.overallHeightM, goodsKg: f.goodsKg, goodsLitres: f.goodsLitres, extraKg: f.extraKg, extraNote: f.extraNote },
      tareKg: f.tareKg, grossKg: f.grossKg, forkCodeGrossKg: f.forkCodeGrossKg, centreOfMassM: f.centreOfMassM,
      liftable: { by: f.liftable.by, canPickUp: f.liftable.canPickUp, ratedAtPickupKg: f.liftable.ratedAtPickupKg, maxLiftM: f.liftable.maxLiftM },
      pocketsClear: true, fourWay: PAL.fourWay, anchor: piece.anchor, footprint: footprint(PAL, 0), view: VIEW, lights: null });
  };
  const main = piece.states[0];
  const L = ['%YAML 1.1', '%TAG !u! tag:unity3d.com,2011:', '--- !u!114 &11400000', 'MonoBehaviour:', '  m_ObjectHideFlags: 0', '  m_CorrespondingSourceObject: {fileID: 0}',
    '  m_PrefabInstance: {fileID: 0}', '  m_PrefabAsset: {fileID: 0}', '  m_GameObject: {fileID: 0}', '  m_Enabled: 1', '  m_EditorHideFlags: 0',
    '  m_Script: {fileID: 11500000, guid: ' + SETPIECE_SCRIPT + ', type: 3}', '  m_Name: ' + piece.asset,
    '  m_EditorClassIdentifier: HiddenHarbours.Art::HiddenHarbours.Art.SetPieceDef', '  Id: ' + piece.id, '  DisplayName: ' + q(piece.label),
    '  RigKey: ' + piece.key, '  SceneId: ', '  BakedOptionsJson: ' + q(asciiJson({ state: main })), '  Layer: raised', '  Walk: solid',
    '  Mount: ground', '  BoundsMin: ' + v3(bounds(main)[0]), '  BoundsMax: ' + v3(bounds(main)[1]), '  Frames:', ...framesYaml(piece, main, baked, '  '),
    '  CellSize: ' + v2(cell), '  PixelsPerMetre: 32', '  ElevationDeg: 40', '  BakedLit: 0', ...collidersYaml(PL, '  '),
    ...anchorsYaml(PL, piece, main, '  '), '  Path: []', '  TideMarks: []', '  Words: []', '  HasLight: 0', '  Light:', '    Emitters: []', '    When: ',
    '  IsAnimated: 0', '  Animated:', '    Part: ', '    Input: ', '    Steps: 0', '    BakedAtDeg: 0', '    RigDir: 0', '    Headings: []',
    '  GameplayJson: ' + q(gameplay(main)), '  State: ' + main];
  const rest = piece.states.slice(1);
  if (!rest.length) L.push('  Variants: []');
  else {
    L.push('  Variants:');
    for (const st of rest) L.push('  - Name: state=' + st, '    BakedOptionsJson: ' + q(asciiJson({ state: st })), '    GameplayJson: ' + q(gameplay(st)),
      '    BoundsMin: ' + v3(bounds(st)[0]), '    BoundsMax: ' + v3(bounds(st)[1]), '    Frames:', ...framesYaml(piece, st, baked, '    '),
      ...anchorsYaml(PL, piece, st, '    '), ...collidersYaml(PL, '    '));
  }
  L.push('  HasVendor: 0', '  Vendor:', '    Seller: ', '    At: {x: 0, y: 0, z: 0}', '');
  return L.join('\n');
}

function build() {
  OUT = new Map();
  const ctx = P.load(), plan = P.plan(ctx), PL = ctx.PalletLoads;
  folderMetas();
  const baked = bakePictures(plan), sides = {};
  for (const piece of plan.pieces) {
    sides[piece.key] = sidecar(PL, piece, baked);
    write(P.KIT_REL + '/gameplay/' + piece.key + '.gameplay.json', JSON.stringify(sides[piece.key], null, 2) + '\n');
  }
  const contract = { schema: 'hidden-harbours/pallet-loads-kit-contract@1', generatedBy: P.KIT_REL + '/bake.cjs', ppu: P.PPM, scale: 1, elevationDeg: 40, view: VIEW,
    alpha: 'binary', keyline: false, pivot: 'each picture’s pivot is the ground under the middle of the pallet', files: 'relative to Assets/_Project/Art/Sprites/',
    pieces: plan.pieces.map((p) => sides[p.key]) };
  write(CONTRACT, JSON.stringify(contract, null, 2) + '\n'); M.seedFor(CONTRACT); write(CONTRACT + '.meta', M.textMeta(M.readOr(abs(CONTRACT) + '.meta')));

  for (const piece of plan.pieces) {
    const rel = P.SETPIECE_DIR + '/' + piece.asset + '.asset';
    write(rel, setPieceAsset(PL, piece, baked));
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
  // a file in the kit's own sprite folder that the plan no longer names is stale: remove it
  for (const dir of P.DIRS) for (const f of fs.readdirSync(abs(dir))) {
    if (!out.has(dir + '/' + f)) { fs.unlinkSync(path.join(abs(dir), f)); console.log('REMOVED stale ' + dir + '/' + f); }
  }
  console.log('BAKED ' + baked.size + ' pictures, ' + plan.pieces.length + ' sidecars, 1 contract, ' + plan.pieces.length + ' set-piece rows (' + out.size + ' files)');
}
if (require.main === module) main();
module.exports = { build, footprint, pointPx, facts, ratedKgAt };
