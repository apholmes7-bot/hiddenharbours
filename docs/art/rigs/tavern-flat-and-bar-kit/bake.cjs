'use strict';
/* bake.cjs: re-bakes every tavern furniture picture, meta, sidecar, Def and manifest, byte for byte. Node 18+, built-ins only.
     node docs/art/rigs/tavern-flat-and-bar-kit/bake.cjs
   Writes, per piece <key> (TavernFurniture.list()):
     Assets/_Project/Art/Sprites/Interiors/Props/Tavern/SetPiece_tavern_<key>.png (+ .meta)   eight facings, one row of cells
     Assets/_Project/Data/SetPieces/SetPiece_tavern_<key>.asset (+ .meta)                       the SetPieceDef row, id prop.tavern_<snake>
     Assets/Tests/EditMode/Fixtures/DefIdentityAdditions/<guid>.json (+ .meta)                  its identity fixture
     docs/art/rigs/tavern-flat-and-bar-kit/gameplay/tavern_<key>.gameplay.json                  size, anchor, footprint, sort, light point
   Lamps are drawn unlit and lit by the game (the settled night rule): no _glow sheet; each lamp's light point (piece metres,
   height, and its pixel in every frame) goes into its sidecar, its Def (the 'light' point) and the manifest.
   and once: the Tavern folder meta, the manifest Tavern.json (+ .meta) and this kit's sources.json.
   build() returns everything without writing; checks/check-kit.cjs compares it with the files on disk. */
const fs = require('fs'), path = require('path');
const H = require('./lib/host.cjs'), D = require('./lib/draw.cjs'), U = require('./lib/unity.cjs');
const ROOT = H.ROOT, KIT_REL = 'docs/art/rigs/tavern-flat-and-bar-kit';
const SPR = 'Assets/_Project/Art/Sprites/Interiors/Props/Tavern', DEFS = 'Assets/_Project/Data/SetPieces', FIX = 'Assets/Tests/EditMode/Fixtures/DefIdentityAdditions';
const DEF_TYPE = 'HiddenHarbours.Art.SetPieceDef';
const r3 = (v) => { const x = Math.round(v * 1000) / 1000; return x === 0 ? 0 : x; };
const toPiece = (p) => [r3(-p[0]), r3(-p[1]), r3(p[2])];   // plan (e, n, z) to the SetPieceDef piece frame
const SCRIPTS = H.FILES.map((f) => 'docs/art/rigs/' + f).concat(['lib/host.cjs', 'lib/look.cjs', 'lib/draw.cjs', 'lib/unity.cjs', 'bake.cjs'].map((f) => KIT_REL + '/' + f));

function anchorOf(P, hz) {
  if (P.mount === 'wall') return { kind: 'hanging point', z: hz, note: `The pivot is the hook on the wall, ${hz} m above the floor point at the wall's foot (the design height ${P.hang} m, snapped to a whole pixel). The wall plane is the piece's back.` };
  if (P.mount === 'table') return { kind: 'base on a tabletop', z: 0, note: 'The pivot is the base\'s contact point. Set it on a table, desk or shelf top (the furniture\'s tabletop/desktop/worktop point).' };
  if (P.layer === 'floor') return { kind: 'floor centre', z: 0, note: 'The pivot is the centre of the rug on the floor.' };
  return { kind: 'floor contact', z: 0, note: 'The pivot is the floor centre of the footprint.' };
}
function sortOf(P) {
  if (P.layer === 'floor') return { layer: 'floor', rule: 'under every figure and every raised piece (floor layer)' };
  if (P.mount === 'wall') return { layer: 'raised', rule: 'with the wall it hangs on: behind every figure in the room, over the wall\'s own tiles' };
  if (P.mount === 'table') return { layer: 'raised', rule: 'just after the furniture it stands on (that piece\'s sort line, nudged forward)' };
  return { layer: 'raised', rule: 'y-sorted with figures on its front edge, the footprint\'s show-face side', frontY: r3(-P.foot[2]) };
}

function build() {
  const ctx = H.load(), TF = ctx.TavernFurniture, out = new Map(), pictures = new Map(), pieces = [];
  const put = (rel, data) => out.set(rel, typeof data === 'string' ? Buffer.from(data, 'utf8') : data);
  put(SPR + '.meta', U.folderMeta(U.guidFor(ROOT, SPR)));
  const gpFolder = KIT_REL + '/gameplay';
  for (const key of TF.list()) {
    const p = D.piece(ctx, key), P = p.P, stem = 'SetPiece_tavern_' + key;
    if (p.W > 2048 || p.H > 2048) throw new Error(key + ': sheet over the 2048 import cap');
    // pictures and their metas
    const sheetRel = `${SPR}/${stem}.png`, sheetGuid = U.guidFor(ROOT, sheetRel), sheetIds = (U.readMeta(ROOT, sheetRel) || {}).ids;
    const sprites = p.frames.map((f) => { const name = `${stem}_${f.frame}`; return { name, id: U.internalId(sheetIds, name), pivot: f.pivot }; });
    put(sheetRel, H.png(p.W, p.H, p.day)); pictures.set(sheetRel, { w: p.W, h: p.H, rgba: p.day, letters: p.letters, key, kind: 'day' });
    put(sheetRel + '.meta', U.textureMeta(sheetGuid, p.cellW, p.cellH, sprites));
    // the model's extent, colliders, points, lights (piece frame)
    let mn = [1e9, 1e9, 1e9], mx = [-1e9, -1e9, -1e9];
    for (const f of p.mdl.faces) for (const v of f.v) for (let i = 0; i < 3; i++) { if (v[i] < mn[i]) mn[i] = v[i]; if (v[i] > mx[i]) mx[i] = v[i]; }
    mn = mn.map(r3); mx = mx.map(r3);
    const f4 = P.foot, colliders = P.walk === 'solid' ? [{ type: 'polygon', blocks: 'walk', pts: [[r3(-f4[0]), r3(-f4[2])], [r3(-f4[1]), r3(-f4[2])], [r3(-f4[1]), r3(-f4[3])], [r3(-f4[0]), r3(-f4[3])]] }] : [];
    const points = {}; for (const [nm, at] of Object.entries(P.pts || {})) points[nm] = toPiece(at);
    if (P.mount === 'wall') points.hang = [0, 0, p.hangZ];
    const lights = p.lights;
    if (lights.length) points.light = lights[0].at;
    const names = Object.keys(points).sort(), anchors = names.map((nm) => ({ name: nm, at: points[nm] }));
    const w = r3(f4[1] - f4[0]), d = r3(f4[3] - f4[2]);
    const id = P.id, sidecar = {
      schema: 'hidden-harbours/tavern-furniture-piece@1', generatedBy: 'TavernFurniture ' + TF.VERSION, key, id, name: P.name, defType: 'SetPieceDef', scene: '',
      group: P.group, units: 'metres. Plan: e east, n north, z up, the show face south at dir 4. Piece frame (bounds, colliders, points): (-e, -n, z), +x right, +y the show face, +z up.',
      size: { w, d, h: P.h, px: { w: Math.round(w * 32), d: Math.round(d * 32) }, note: 'A piece is its metres x 32 pixels across at dir 4 (32 px/m, scale 1).' },
      foot: { e: [f4[0], f4[1]], n: [f4[2], f4[3]] }, bounds: { x: [mn[0], mx[0]], y: [mn[1], mx[1]], z: [mn[2], mx[2]] },
      layer: P.layer, walk: P.walk, mount: P.mount, wall: P.wall, hang: P.mount === 'wall' ? P.hang : null, hangZ: P.mount === 'wall' ? p.hangZ : null,
      anchor: anchorOf(P, p.hangZ), sort: sortOf(P), colliders, points: Object.fromEntries(anchors.map((a) => [a.name, a.at])),
      view: { elevationDeg: D.ELEV, camera: 'NmcStores camBasis at ELEV 40, the camera of the Nine Mile Creek street buildings: a top shows depth x sin 40 x 32 px, a front height x cos 40 x 32 px' },
      light: lights.length ? { by: 'the game', when: 'switched on', note: 'The lamp is drawn unlit and the game lights it at this point; nothing lit is painted into any picture. kind is the lamp\'s kind (Round 6) and era the era it follows (Round 7); colour, intensity and radius are suggestions, set locally.',
        points: lights.map((l) => ({ name: 'light', kind: P.lightKind, era: TF.ERA, at: l.at, height: l.at[2], colour: l.colour, intensity: l.intensity, radius: l.radius,
          pixels: p.frames.map((f) => ({ frame: f.frame, dir: f.dir, px: f.light.px, pixel: f.light.pixel })) })),
        pixelNote: 'px: the light point in the frame\'s cell, pixels from the cell\'s top-left (the pivot plus SetPieceDef.ScreenOffsetPx); pixel: the pixel it falls in' } : null,
      facings: p.frames.map((f) => ({ dir: f.dir, showFaces: f.showFaces, bearingDeg: f.bearingDeg, cameraSees: f.cameraSees })),
      cells: p.frames.map((f) => ({ dir: f.dir, w: f.native[0], h: f.native[1], pivot: f.nativePivot })),
      sheet: { file: `${stem}.png`, cell: [p.cellW, p.cellH], frames: p.frames.map((f) => ({ frame: f.frame, dir: f.dir, pivot: f.pivot, crop: f.crop })) },
      notes: P.notes };
    put(`${gpFolder}/tavern_${key}.gameplay.json`, JSON.stringify(sidecar, null, 2) + '\n');
    // the Def and its identity fixture
    const defRel = `${DEFS}/${stem}.asset`, defGuid = U.guidFor(ROOT, defRel);
    const frames = p.frames.map((f, k) => ({ spriteId: sprites[k].id, guid: sheetGuid, dir: f.dir, showFaces: f.showFaces, bearingDeg: f.bearingDeg, cameraSees: f.cameraSees, native: f.native, nativePivot: f.nativePivot, crop: f.crop, pivot: f.pivot }));
    put(defRel, U.setPieceAsset({ name: stem, id, displayName: P.name, rigKey: key, sceneId: '', layer: P.layer, walk: P.walk, mount: P.mount, boundsMin: mn, boundsMax: mx,
      frames, cell: [p.cellW, p.cellH], colliders, anchors, light: lights.length ? { emitters: ['light'], when: 'switched on' } : null, gameplayJson: JSON.stringify(sidecar) }));
    put(defRel + '.meta', U.nativeMeta(defGuid));
    const fixRel = `${FIX}/${defGuid}.json`;
    put(fixRel, JSON.stringify({ Type: DEF_TYPE, Guid: defGuid, Id: id }, null, 2) + '\n');
    put(fixRel + '.meta', U.fixtureMeta(U.guidFor(ROOT, fixRel)));
    pieces.push({ key, id, name: P.name, group: P.group, w, d, h: P.h, mount: P.mount, wall: P.wall, layer: P.layer, walk: P.walk, hang: P.hang || null, hangZ: P.mount === 'wall' ? p.hangZ : null,
      sheet: `${stem}.png`, light: lights.length ? { kind: P.lightKind, era: TF.ERA, colour: lights[0].colour, at: lights[0].at, pixels: p.frames.map((f) => f.light.pixel) } : null, cell: [p.cellW, p.cellH], pivots: p.frames.map((f) => f.pivot), anchorKind: sidecar.anchor.kind, def: defRel, guid: defGuid, p });
  }
  const manifest = { schema: 'hidden-harbours/tavern-furniture-sheets@1', generatedBy: 'TavernFurniture ' + TF.VERSION, kit: KIT_REL, pixelsPerMetre: 32, elevationDeg: 40, facings: 8,
    frameOrder: 'frame k shows rig dir (8 - k) % 8 (clockwise); each frame keeps its own pivot', lamps: 'drawn unlit; the game lights each lamp at its light point (piece metres; pixels per frame from the cell top-left), with its kind and a suggested colour',
    pieces: pieces.map((q) => ({ key: q.key, id: q.id, sheet: q.sheet, light: q.light, cell: q.cell, pivots: q.pivots, size: { w: q.w, d: q.d, h: q.h }, mount: q.mount, wall: q.wall, hangZ: q.hangZ, anchor: q.anchorKind })) };
  put(`${SPR}/Tavern.json`, JSON.stringify(manifest, null, 2) + '\n');
  put(`${SPR}/Tavern.json.meta`, U.textMeta(U.guidFor(ROOT, `${SPR}/Tavern.json`)));
  const sources = { schema: 'hidden-harbours/tavern-furniture-sources@1', generatedBy: 'TavernFurniture ' + TF.VERSION, note: 'sha256 of every script the bake loads (LF line ends) and of every picture\'s RGBA pixels',
    scripts: SCRIPTS.map((f) => ({ file: f, sha256: H.shaText(path.join(ROOT, f)) })),
    pictures: [...pictures].map(([rel, im]) => ({ file: rel, w: im.w, h: im.h, sha256: D.sha(im.rgba) })) };
  put(`${KIT_REL}/sources.json`, JSON.stringify(sources, null, 2) + '\n');
  return { out, pictures, pieces, ctx };
}

if (require.main === module) {
  const t0 = Date.now(), { out, pieces } = build(); let wrote = 0, same = 0;
  for (const [rel, buf] of out) { const file = path.join(ROOT, rel); fs.mkdirSync(path.dirname(file), { recursive: true });
    if (fs.existsSync(file) && Buffer.compare(fs.readFileSync(file), buf) === 0) { same++; continue; } fs.writeFileSync(file, buf); wrote++; }
  // the sprite folder and the gameplay folder are the bake's own: a file of its naming that it no longer writes goes
  let removed = 0;
  for (const dir of [SPR, KIT_REL + '/gameplay']) for (const f of fs.readdirSync(path.join(ROOT, dir))) { const rel = dir + '/' + f;
    if (!out.has(rel) && /^(SetPiece_tavern_|tavern_)/.test(f)) { fs.unlinkSync(path.join(ROOT, rel)); removed++; console.log('removed ' + rel); } }
  for (const q of pieces) console.log(`${q.key.padEnd(18)} ${q.id.padEnd(32)} ${String(q.w).padStart(6)} x ${String(q.d).padEnd(6)} h ${String(q.h).padEnd(5)} ${q.mount.padEnd(6)} cell ${q.cell.join('x')}${q.light ? '  light ' + q.light.at.join(',') : ''}`);
  console.log(`bake: ${out.size} files, ${wrote} written, ${same} unchanged, ${removed} removed, ${Date.now() - t0} ms`);
}
module.exports = { build, SPR, DEFS, FIX, KIT_REL, ROOT, SCRIPTS };
