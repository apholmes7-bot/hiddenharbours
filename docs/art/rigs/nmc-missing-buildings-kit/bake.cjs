'use strict';
/* bake.cjs: re-bakes everything this folder delivers, byte for byte. Node 18+, built-ins only.
     node docs/art/rigs/nmc-missing-buildings-kit/bake.cjs            write every file
     node docs/art/rigs/nmc-missing-buildings-kit/bake.cjs --check    write nothing; exit 1 if any file would change
   For each piece in pieces.cjs (render: lib/render.cjs, the look pass: lib/look.cjs), into the kit's folder below, or, for a piece
   that replaces a campground picture, into Assets/_Project/Art/Sprites/NineMileCreek/Campground under that picture's own name
   (its .meta, GUID and sprite ids kept; campground/bake.cjs then reads it instead of drawing it):
     Assets/_Project/Art/Sprites/NineMileCreek/MissingBuildings/<file>.png         the piece by day; its pivot is its foot point
     Assets/_Project/Art/Sprites/NineMileCreek/MissingBuildings/<file>_glow.png    window glass only (the lit panes), same size and pivot
     Assets/_Project/Art/Sprites/NineMileCreek/MissingBuildings/<file>_sign.png    a lit sign's tubes alone in full colour, flat, same size and pivot
     the .meta beside each (PPU 32, point filter, no compression, one sprite, alignment 9 at the pivot) and beside the folder;
     NmcMissingBuildings.sprites.json beside them (every picture, its size, pivot and pixels' sha256);
     gameplay/<key>.gameplay.json here (size in metres, foot, footprint blocks, sort line, lights with their kinds and colours, lit signs,
       doors, words, panes);
     Assets/_Project/Data/SetPieces/SetPiece_nmc_<key>.asset (+ .meta) and its identity fixture, for a piece whose row is a SetPieceDef;
     sources.json here (the sha256 of every script loaded and of every picture's pixels).
   A .meta that exists keeps its GUID and sprite ids; a new one gets fresh ones once, and every later bake reads them back. */
const fs = require('fs'), path = require('path');
const H = require('./lib/host.cjs'), M = require('./lib/meta.cjs'), L = require('./lib/look.cjs'), { renderPiece, ctx } = require('./lib/render.cjs'), { P, SPRITES } = require('./pieces.cjs');
const CHECK = process.argv.includes('--check'), ROOT = H.ROOT, KIT = H.KIT, abs = (p) => path.join(ROOT, p), rel = (p) => path.relative(ROOT, p).split(path.sep).join('/');
const SETPIECE_SCRIPT = '01b51978faec4dbb8e54e23107a97ef5', FIXTURES = 'Assets/Tests/EditMode/Fixtures/DefIdentityAdditions', DEFS = 'Assets/_Project/Data/SetPieces';
const r3 = (v) => Math.round(v * 1000) / 1000, SE = L.SE, CE = L.CE, PPU = L.PPU;
const changed = [], written = [];
function out(file, data) { const b = Buffer.isBuffer(data) ? data : Buffer.from(data, 'utf8'); written.push(rel(file));
  if (fs.existsSync(file) && Buffer.compare(fs.readFileSync(file), b) === 0) return; changed.push(rel(file)); if (CHECK) return; fs.mkdirSync(path.dirname(file), { recursive: true }); fs.writeFileSync(file, b); }
const readOr = (f) => M.readOr(f);
/* a JSON string with every non-ASCII character escaped, so the text is the same bytes everywhere */
const asciiJson = (o, sp) => JSON.stringify(o, null, sp).replace(/[\u007f-￿]/g, (c) => '\\u' + c.charCodeAt(0).toString(16).padStart(4, '0'));
const yq = (s) => "'" + String(s).replace(/'/g, "''") + "'";
const v3 = (a) => '{x: ' + r3(a[0]) + ', y: ' + r3(a[1]) + ', z: ' + r3(a[2]) + '}', v2 = (a) => '{x: ' + r3(a[0]) + ', y: ' + r3(a[1]) + '}';

/* a trailer as towable data (round 8 of 12-05): its sizes from the rig's own numbers, the paint as the lit tone (step 3) of each ramp,
   where it stands from its row in the campground record, and whether it moves */
function trailerData(p, R) { const NMB = ctx().NmcMissingBuildings, V = NMB.camperDims(p.opts), CH = NMB.CHASSIS, RA = NMB.RAMPS, t = p.trailer, d = R.model.dims, lit = (m) => RA[m][3];
  return { lengthM: { body: r3(V.L), overall: r3(V.L + V.tongue), note: 'overall = the body and the A-frame tongue to the coupler\u2019s tip; the record names it ' + JSON.stringify(t.recordName) },
    widthM: r3(2 * V.hw), heightM: r3(d.h), hitch: { heightM: CH.hitchZ, tongueM: V.tongue, note: 'the coupler\u2019s middle above level ground; the tongue from the body\u2019s nose to the coupler\u2019s tip' },
    axles: CH.axles, wheelDiameterM: r3(2 * CH.wheelR), bodyStyle: t.bodyStyle, modelEra: t.modelEra,
    paint: { body: lit(NMB.camperSkin(p.opts)), stripe: lit('mbAlu'), windowFrames: lit('mbAlu'), awning: p.opts.awning ? [lit('mbCanvas'), lit('mbCanvasS')] : null, chassis: lit('mbChassis'), tyres: lit('mbTyre'),
      note: 'each the lit tone of its ramp; the stripe is the bright aluminium belt; the window frames are aluminium (at 32 px a metre the panes sit straight in the skin)' },
    stands: { scene: p.scene, pitch: t.pitch, at: t.at, z: t.z, rowDir: t.dir, facing: t.facing, proposed: false, frame: 'region metres: x east, y north; z above mean sea level', source: t.source + ', row ' + p.id },
    moves: t.moves, movesWhy: 'not Ginny\u2019s camper (hers stands on her back lot in St Peters and never moves); a small trailer that may become towable later',
    household: t.household }; }

const lit_ = (m) => m.signs.filter(s => s.neon); // the lit signs, in the model's order (sign_1, sign_2, ...)

function sidecar(p, R, files) {
  const m = R.model, d = m.dims, cv = R.cv, turned = p.dir !== 4, sx = turned ? -1 : 1; // a piece rendered at dir 0 is the plan turned round
  const pt = (q) => [r3(sx * q[0]), r3(sx * q[1]), r3(q[2] || 0)].slice(0, q.length === 2 ? 2 : 3), lit = m.wins.filter(w => w.lit);
  const front = turned ? -d.back : d.front;
  // a point's pixel on the picture: x = pivot + e * 32, y = pivot - (n sin 40 + z cos 40) * 32, in the frame the picture shows
  const pix = (q) => [Math.round(cv.px + sx * q[0] * PPU), Math.round(cv.py - (sx * q[1] * SE + (q[2] || 0) * CE) * PPU)];
  const corners = (w) => [[w.eC - w.w / 2, w.n, w.z0], [w.eC + w.w / 2, w.n, w.z0], [w.eC + w.w / 2, w.n, w.z1], [w.eC - w.w / 2, w.n, w.z1]];
  return {
    schema: 'hidden-harbours/nmc-missing-building@1', generatedBy: 'NmcMissingBuildings ' + ctx().NmcMissingBuildings.revision, key: p.key, id: p.id, name: p.name,
    defType: p.def ? 'SetPieceDef' : null, scene: p.scene,
    record: Object.assign({ rowDir: p.rowDir }, p.row),
    replaces: p.replaces ? Object.assign({ sameSize: true, samePivot: true, sameId: true }, p.replaces) : null,
    rendered: { kind: 'mb_' + p.kind, renderDir: p.dir, options: p.opts, ppu: PPU, elevationDeg: 40, look: 'lib/look.cjs: flatten, unify, courses, letters (lib/fonts.cjs, one art pixel per pixel), warm glass, despeckle, speck' + (p.mesh ? ', mesh tint' : '') },
    sprite: { file: files.day, glow: files.glow, w: cv.w, h: cv.h, sizeM: [r3(cv.w / PPU), r3(cv.h / PPU)], pivotPx: [cv.px, cv.py], pivotUnity: [+(cv.px / cv.w).toFixed(6), +((cv.h - cv.py) / cv.h).toFixed(6)] },
    units: 'metres from the pivot (the foot point: the row’s At on the ground): +x east, +y north, +z up, as the row shows the piece (dir ' + p.rowDir + ')',
    foot: [0, 0],
    sizeM: { w: r3(d.w), d: r3(d.d), h: r3(d.h), floor: r3(d.floor) },
    bounds: { x: [r3(Math.min(sx * m.bounds[0], sx * m.bounds[1])), r3(Math.max(sx * m.bounds[0], sx * m.bounds[1]))], y: [r3(Math.min(sx * m.bounds[2], sx * m.bounds[3])), r3(Math.max(sx * m.bounds[2], sx * m.bounds[3]))], z: [m.bounds[4], m.bounds[5]] },
    blocks: m.blocks.map(b => b.map(pt)),
    sortLine: { y: r3(front), px: Math.round(cv.py - front * SE * PPU), note: 'a figure north of this line (above it on screen) is drawn behind the piece' },
    era: p.era, eraWhy: p.eraWhy, // round 7: the building's era (rustic | mid | contemporary); its signs and lamps follow it
    ...(p.trailer ? { trailer: trailerData(p, R) } : {}),
    lights: m.lamps.map((l, k) => ({ id: 'lamp_' + (k + 1), fixture: l.fixture, kind: l.kind, hex: l.col, at: pt(l.at).slice(0, 2), heightM: r3(l.at[2]), px: pix(l.at),
      over: l.sign != null ? (m.signs[l.sign].blank ? 'the name board (blank)' : m.signs[l.sign].text) : null, aim: l.aim ? pt(l.aim) : null,
      light: { colour: l.col, radiusM: l.r, intensity: l.I }, when: 'dusk to dawn', drawn: 'unlit in the day picture and absent from the _glow: the game lights it here' })),
    litSigns: lit_(m).map((s, k) => { const c = [s.eC, s.n, (s.z0 + s.z1) / 2]; return { id: 'sign_' + (k + 1), text: s.text, kind: s.neon.kind, sprite: files.signs[k],
      colours: [s.neon.tube], unlitColour: s.neon.unlit, castLight: { colour: s.neon.cast, radiusM: s.neon.r, strength: s.neon.I }, when: s.neon.when,
      at: pt(c).slice(0, 2), heightM: r3(c[2]), px: pix(c), tubePixels: s.tubePixels, board: corners(s).map(pt), boardPx: corners(s).map(pix), letterPx: s.px,
      drawn: 'by day the letters are the unlit tube (unlitColour); the _sign picture holds the tubes alone in full colour, flat: show it over the day picture while the sign is lit; the game adds the bloom and casts the light from sign_' + (k + 1) }; }),
    doors: m.st.map(s => ({ id: s.id, verb: s.verb, at: pt(s.at), stand: pt(s.stand) })),
    words: m.signs.map(s => s.blank
      ? { id: s.words, text: null, blank: true, kind: 'a sign board left blank: the name is not decided; the game letters it from the strings table', lamps: s.lamps,
          board: corners(s).map(pt), boardPx: corners(s).map(pix), letterPx: s.px }
      : { ...(s.words ? { id: s.words } : {}), text: s.text, ...(s.neon ? { painted: false, lit: 'sign_' + (lit_(m).indexOf(s) + 1) } : { painted: true }),
          kind: s.neon ? 'neon tube letters on a sign board' : s.relief ? 'relief letters in the wall' : s.onDoor ? 'a plate on the door' : 'a sign board', face: s.face, onePixelPerPixel: true, lamps: s.lamps,
          board: corners(s).map(pt), boardPx: corners(s).map(pix), letterPx: s.px }),
    panes: { lit: lit.length, unlit: m.wins.length - lit.length, curtained: lit.filter(w => w.drape).length, blinds: lit.filter(w => w.blindZ != null).length, cafeCurtains: lit.filter(w => w.cafeZ != null).length },
  }; }

function setPieceAsset(p, R, side, sm) {
  const m = R.model, cv = R.cv, X = (q) => [-q[0], -q[1], q[2] || 0]; // piece metres (+x right, +y the show face) are the plan's (-e, -n)
  const anchors = [['foot', [0, 0, 0]], ['top', [0, (m.bounds[2] + m.bounds[3]) / 2, m.bounds[5]]]];
  m.st.forEach((s, k) => anchors.push([s.id.replace(/^door\./, 'door_').replace(/\W/g, '_') + (m.st.slice(0, k).some(q => q.id === s.id) ? '_' + k : ''), s.at]));
  m.lamps.forEach((l, k) => anchors.push(['lamp_' + (k + 1), l.at])); lit_(m).forEach((s, k) => anchors.push(['sign_' + (k + 1), [s.eC, s.n, (s.z0 + s.z1) / 2]]));
  const words = m.signs.filter(s => s.words).map(s => ['  - Id: ' + s.words, '    BodyId: ', '    Corners:',
    ...[[s.eC - s.w / 2, s.n, s.z0], [s.eC + s.w / 2, s.n, s.z0], [s.eC + s.w / 2, s.n, s.z1], [s.eC - s.w / 2, s.n, s.z1]].map(q => '    - ' + v3(X(q))),
    '    HasPoint: 0', '    Point: {x: 0, y: 0, z: 0}', '    Size: 0', '    Bind: ', '    Format: []']).flat();
  anchors.sort((a, b) => a[0] < b[0] ? -1 : a[0] > b[0] ? 1 : 0);
  const ems = [...new Set([m.lamps.length ? 'lamp' : null, lit_(m).length ? 'sign' : null, m.wins.some(w => w.lit) ? 'win' : null].filter(Boolean))].sort();
  const lines = ['%YAML 1.1', '%TAG !u! tag:unity3d.com,2011:', '--- !u!114 &11400000', 'MonoBehaviour:', '  m_ObjectHideFlags: 0', '  m_CorrespondingSourceObject: {fileID: 0}',
    '  m_PrefabInstance: {fileID: 0}', '  m_PrefabAsset: {fileID: 0}', '  m_GameObject: {fileID: 0}', '  m_Enabled: 1', '  m_EditorHideFlags: 0',
    '  m_Script: {fileID: 11500000, guid: ' + SETPIECE_SCRIPT + ', type: 3}', '  m_Name: SetPiece_nmc_' + p.key, '  m_EditorClassIdentifier: HiddenHarbours.Art::HiddenHarbours.Art.SetPieceDef',
    '  Id: ' + p.id, '  DisplayName: ' + yq(p.name), '  RigKey: ' + p.key, '  SceneId: ' + p.scene, "  BakedOptionsJson: '" + asciiJson(p.opts) + "'", '  Layer: raised', '  Walk: behind', '  Mount: ground',
    '  BoundsMin: ' + v3([-m.bounds[1], -m.bounds[3], m.bounds[4]]), '  BoundsMax: ' + v3([-m.bounds[0], -m.bounds[2], m.bounds[5]]),
    '  Frames:', '  - Sprite: {fileID: ' + sm.internalID + ', guid: ' + sm.guid + ', type: 3}', '    RigDir: 4', '    ShowFaces: S', '    BearingDeg: 180', '    CameraSees: the show face',
    '    NativeSize: ' + v2([cv.w, cv.h]), '    NativePivot: ' + v2([cv.px, cv.py]), '    Crop: {x: 0, y: 0}', '    Pivot: ' + v2([cv.px, cv.py]),
    '  CellSize: ' + v2([cv.w, cv.h]), '  PixelsPerMetre: 32', '  ElevationDeg: 40', '  BakedLit: 0',
    '  Colliders:', ...m.blocks.flatMap(b => ['  - Type: polygon', '    Blocks: walk', '    Points:', ...b.map(q => '    - ' + v2(X(q)))]),
    '  Anchors:', ...anchors.flatMap(([n, q]) => ['  - Name: ' + n, '    Position: ' + v3(X(q))]),
    '  Path: []', '  TideMarks: []', ...(words.length ? ['  Words:', ...words] : ['  Words: []']), '  HasLight: ' + (ems.length ? 1 : 0), '  Light:', '    Emitters:' + (ems.length ? '' : ' []'), ...ems.map(e => '    - ' + e),
    '    When: ' + (ems.length ? yq("dusk to dawn: the _glow picture (window glass only) over the day picture; the game lights each lamp at its anchor (lamp_n) and sidecar entry" +
      (lit_(m).length ? '; a lit sign: its _sign picture over the day picture while it is lit (its sidecar entry says when), its light cast from its anchor (sign_n)' : '')) : ''),
    '  IsAnimated: 0', '  Animated:', '    Part: ', '    Input: ', '    Steps: 0', '    BakedAtDeg: 0', '    RigDir: 0', '    Headings: []',
    "  GameplayJson: '" + asciiJson(side).replace(/'/g, "''") + "'", '  State: ', '  Variants: []', '  HasVendor: 0', '  Vendor:', '    Seller: ', '    At: {x: 0, y: 0, z: 0}', ''];
  return lines.join('\n'); }

function main() {
  const t0 = Date.now(), folder = abs(SPRITES), manifest = [], sources = { schema: 'hidden-harbours/nmc-missing-buildings-sources@1', scripts: {}, pictures: {} };
  out(folder + '.meta', M.folderMeta(readOr(folder + '.meta')));
  for (const f of H.FILES) sources.scripts['docs/art/rigs/' + f] = H.shaText(path.join(H.RIGS, f));
  for (const f of ['pieces.cjs', 'bake.cjs', 'lib/host.cjs', 'lib/look.cjs', 'lib/fonts.cjs', 'lib/render.cjs', 'lib/meta.cjs']) sources.scripts[rel(path.join(KIT, f))] = H.shaText(path.join(KIT, f));
  for (const p of P) {
    const R = renderPiece(p), cv = R.cv, files = { day: p.file + '.png', glow: R.glow.n ? p.file + '_glow.png' : null, signs: R.signGlows.map((g, k) => p.file + '_sign' + (k ? '_' + (k + 1) : '') + '.png') };
    const dir = abs(p.folder);
    // a replacement's pivot is written as the campground bake writes it (six places), so the .meta it takes over keeps its bytes
    const pvx = p.replaces ? +(cv.px / cv.w).toFixed(6) : cv.px / cv.w, pvy = p.replaces ? +((cv.h - cv.py) / cv.h).toFixed(6) : (cv.h - cv.py) / cv.h;
    const dayF = path.join(dir, files.day); out(dayF, H.png(cv.w, cv.h, R.day.rgba));
    const old = readOr(dayF + '.meta'), meta = M.spriteMeta(old, p.file, cv.w, cv.h, pvx, pvy); out(dayF + '.meta', meta);
    if (files.glow) { const gF = path.join(dir, files.glow); out(gF, H.png(cv.w, cv.h, R.glow.rgba)); out(gF + '.meta', M.spriteMeta(readOr(gF + '.meta'), p.file + '_glow', cv.w, cv.h, pvx, pvy)); }
    R.signGlows.forEach((g, k) => { const sF = path.join(dir, files.signs[k]); out(sF, H.png(cv.w, cv.h, g.rgba));
      out(sF + '.meta', M.spriteMeta(readOr(sF + '.meta'), files.signs[k].replace(/\.png$/, ''), cv.w, cv.h, pvx, pvy)); });
    sources.pictures[files.day] = H.shaPixels(R.day.rgba); if (files.glow) sources.pictures[files.glow] = H.shaPixels(R.glow.rgba);
    R.signGlows.forEach((g, k) => { sources.pictures[files.signs[k]] = H.shaPixels(g.rgba); });
    const side = sidecar(p, R, files); out(path.join(KIT, 'gameplay', p.key + '.gameplay.json'), asciiJson(side, 1) + '\n');
    manifest.push({ key: p.key, id: p.id, folder: p.folder, file: files.day, glow: files.glow, w: cv.w, h: cv.h, sizeM: side.sprite.sizeM, pivotPx: side.sprite.pivotPx, pivot: side.sprite.pivotUnity, rowDir: p.rowDir,
      rgbaSha256: sources.pictures[files.day], glowPixels: R.glow.n, glowRgbaSha256: files.glow ? sources.pictures[files.glow] : null,
      signs: R.signGlows.map((g, k) => ({ file: files.signs[k], id: 'sign_' + (k + 1), pixels: g.n, rgbaSha256: sources.pictures[files.signs[k]] })), replaces: side.replaces, setPieceDef: p.def ? 'SetPiece_nmc_' + p.key + '.asset' : null });
    if (p.def) { const g = /^guid: ([0-9a-f]{32})/m.exec(meta)[1], internalID = /^      internalID: (-?\d+)/m.exec(meta)[1];
      const aF = abs(DEFS + '/SetPiece_nmc_' + p.key + '.asset'); out(aF, setPieceAsset(p, R, side, { guid: g, internalID }));
      const am = M.assetMeta(readOr(aF + '.meta')); out(aF + '.meta', am); const ag = /^guid: ([0-9a-f]{32})/m.exec(am)[1];
      const fx = abs(FIXTURES + '/' + ag + '.json'); out(fx, '{\n  "Type": "HiddenHarbours.Art.SetPieceDef",\n  "Guid": "' + ag + '",\n  "Id": "' + p.id + '"\n}\n'); out(fx + '.meta', M.textMeta(readOr(fx + '.meta'))); }
    console.log(p.key.padEnd(15), (cv.w + ' x ' + cv.h).padEnd(10), 'pivot', String(cv.px + ',' + cv.py).padEnd(8), (cv.w / PPU).toFixed(2) + ' x ' + (cv.h / PPU).toFixed(2) + ' m', 'glow', R.glow.n, ...(R.signGlows.length ? ['sign', R.signGlows.map(g => g.n).join('+')] : []));
  }
  const mf = path.join(folder, 'NmcMissingBuildings.sprites.json');
  out(mf, asciiJson({ schema: 'hidden-harbours/nmc-missing-buildings-sprites@1', bake: 'docs/art/rigs/nmc-missing-buildings-kit/bake.cjs', ppu: PPU, elevationDeg: 40,
    note: 'Pivot = the piece’s foot point (the record row’s At on the ground). A _glow picture holds window glass only (the lit panes in warm steps); show it over the day picture from dusk. A _sign picture holds a lit sign\u2019s tubes alone in full colour, flat (no halo, no falloff): show it over the day picture while the sign is lit. Lamps are not painted: each sidecar records them (fixture, kind of light, colour) for the game to light.', sprites: manifest }, 1) + '\n');
  out(mf + '.meta', M.textMeta(readOr(mf + '.meta')));
  out(path.join(KIT, 'sources.json'), asciiJson(sources, 1) + '\n');
  console.log((CHECK ? 'check: ' : 'baked: ') + written.length + ' files, ' + changed.length + (CHECK ? ' would change' : ' changed') + ' (' + ((Date.now() - t0) / 1000).toFixed(1) + ' s)');
  if (CHECK && changed.length) { for (const f of changed) console.log('  differs: ' + f); process.exit(1); }
}
if (require.main === module) main();
module.exports = { sidecar };
