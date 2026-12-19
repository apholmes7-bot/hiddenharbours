'use strict';
/* bake.cjs: re-bakes every picture and sidecar of the stage and kitchen kit, byte for byte. Node 18+, built-ins only.
     node docs/art/rigs/tavern-stage-and-kitchen-kit/bake.cjs
   Writes, per piece <key> (TavernStageKitchen.list()), INSIDE THIS KIT ONLY:
     sheets/SetPiece_tavern_<key>.png          eight facings on one row of equal cells, the furniture kit's sheet layout
                                               (frame k shows rig dir (8 - k) % 8), each frame with its own pivot in the sidecar
     gameplay/tavern_<key>.gameplay.json       size, footprint, bounds, anchor, sort rule, colliders, points, facings, cells:
                                               the furniture kit's sidecar, field for field (schema tavern-furniture-piece@1)
   and once: sheets/TavernStageKitchen.json (the manifest) and sources.json (sha256 of every script loaded and every picture).
   Unlike the furniture kit's bake, this one writes nothing under Assets/: no sprite, meta, SetPieceDef or identity fixture.
   Bringing the sheets into the game (the import, the Defs, standing the pieces) is the game side's step.
   build() returns everything without writing; checks/check-kit.cjs compares it with the files on disk. */
const fs = require('fs'), path = require('path');
const H = require('./lib/host.cjs'), D = H.D;
const ROOT = H.ROOT, KIT_REL = 'docs/art/rigs/tavern-stage-and-kitchen-kit', SHEETS = KIT_REL + '/sheets', GAME = KIT_REL + '/gameplay';
const r3 = (v) => { const x = Math.round(v * 1000) / 1000; return x === 0 ? 0 : x; };
const toPiece = (p) => [r3(-p[0]), r3(-p[1]), r3(p[2])];   // plan (e, n, z) to the SetPieceDef piece frame
const SCRIPTS = H.FILES.concat(H.BORROWED).map((f) => 'docs/art/rigs/' + f).concat(['lib/host.cjs', 'bake.cjs'].map((f) => KIT_REL + '/' + f));

function anchorOf(P, hz) {
  if (P.mount === 'wall') return { kind: 'hanging point', z: hz, note: `The pivot is the hook on the wall, ${hz} m above the floor point at the wall's foot (the design height ${P.hang} m, snapped to a whole pixel). The wall plane is the piece's back.` };
  if (P.mount === 'table') return { kind: 'base on a top', z: 0, note: 'The pivot is the base\'s contact point. Set it on the range\'s pot or kettle point (or any worktop point).' };
  return { kind: 'floor contact', z: 0, note: 'The pivot is the floor centre of the footprint.' };
}
function sortOf(P) {
  if (P.mount === 'wall') return { layer: 'raised', rule: 'with the wall it hangs on: behind every figure in the room, over the wall\'s own tiles' };
  if (P.mount === 'table') return { layer: 'raised', rule: 'just after the furniture it stands on (that piece\'s sort line, nudged forward)' };
  if (P.walk === 'on') return { layer: 'raised', rule: 'under every figure and every piece that stands on it, over the floor: it is walked on. A figure on it is drawn standOn metres up (the standOn point\'s z).', standOnZ: P.pts.standOn[2] };
  return { layer: 'raised', rule: 'y-sorted with figures on its front edge, the footprint\'s show-face side', frontY: r3(-P.foot[2]) };
}

function build() {
  const ctx = H.load(), V = H.view(ctx), K = ctx.TavernStageKitchen, out = new Map(), pictures = new Map(), pieces = [], drawn = {};
  const put = (rel, data) => out.set(rel, typeof data === 'string' ? Buffer.from(data, 'utf8') : data);
  for (const key of K.list()) {
    const p = D.piece(V, key), P = p.P, stem = 'SetPiece_tavern_' + key; drawn[key] = p;
    if (p.W > 2048 || p.H > 2048) throw new Error(key + ': sheet over the 2048 import cap');
    const sheetRel = `${SHEETS}/${stem}.png`;
    put(sheetRel, H.png(p.W, p.H, p.day)); pictures.set(sheetRel, { w: p.W, h: p.H, rgba: p.day, letters: p.letters, key });
    let mn = [1e9, 1e9, 1e9], mx = [-1e9, -1e9, -1e9];
    for (const f of p.mdl.faces) for (const v of f.v) for (let i = 0; i < 3; i++) { if (v[i] < mn[i]) mn[i] = v[i]; if (v[i] > mx[i]) mx[i] = v[i]; }
    mn = mn.map(r3); mx = mx.map(r3);
    const f4 = P.foot, foot = [[r3(-f4[0]), r3(-f4[2])], [r3(-f4[1]), r3(-f4[2])], [r3(-f4[1]), r3(-f4[3])], [r3(-f4[0]), r3(-f4[3])]];
    const colliders = P.walk === 'solid' ? [{ type: 'polygon', blocks: 'walk', pts: foot }] : P.walk === 'on' ? [{ type: 'polygon', blocks: 'nothing: a raised floor, walked on at standOn height', pts: foot }] : [];
    const points = {}; for (const [nm, at] of Object.entries(P.pts || {})) points[nm] = toPiece(at);
    if (P.mount === 'wall') points.hang = [0, 0, p.hangZ];
    const names = Object.keys(points).sort(), w = r3(f4[1] - f4[0]), d = r3(f4[3] - f4[2]);
    const sidecar = {
      schema: 'hidden-harbours/tavern-furniture-piece@1', generatedBy: 'TavernStageKitchen ' + K.VERSION, key, id: P.id, name: P.name, defType: 'SetPieceDef', scene: '',
      group: P.group, units: 'metres. Plan: e east, n north, z up, the show face south at dir 4. Piece frame (bounds, colliders, points): (-e, -n, z), +x right, +y the show face, +z up.',
      size: { w, d, h: P.h, px: { w: Math.round(w * 32), d: Math.round(d * 32) }, note: 'A piece is its metres x 32 pixels across at dir 4 (32 px/m, scale 1).' },
      foot: { e: [f4[0], f4[1]], n: [f4[2], f4[3]] }, bounds: { x: [mn[0], mx[0]], y: [mn[1], mx[1]], z: [mn[2], mx[2]] },
      layer: P.layer, walk: P.walk, mount: P.mount, wall: P.wall, hang: P.mount === 'wall' ? P.hang : null, hangZ: P.mount === 'wall' ? p.hangZ : null,
      anchor: anchorOf(P, p.hangZ), sort: sortOf(P), colliders, points: Object.fromEntries(names.map((nm) => [nm, points[nm]])),
      view: { elevationDeg: D.ELEV, camera: 'NmcStores camBasis at ELEV 40, the camera of the Nine Mile Creek street buildings: a top shows depth x sin 40 x 32 px, a front height x cos 40 x 32 px' },
      light: null,
      facings: p.frames.map((f) => ({ dir: f.dir, showFaces: f.showFaces, bearingDeg: f.bearingDeg, cameraSees: f.cameraSees })),
      cells: p.frames.map((f) => ({ dir: f.dir, w: f.native[0], h: f.native[1], pivot: f.nativePivot })),
      sheet: { file: `sheets/${stem}.png`, cell: [p.cellW, p.cellH], frames: p.frames.map((f) => ({ frame: f.frame, dir: f.dir, pivot: f.pivot, crop: f.crop })) },
      notes: P.notes };
    put(`${GAME}/tavern_${key}.gameplay.json`, JSON.stringify(sidecar, null, 2) + '\n');
    pieces.push({ key, id: P.id, name: P.name, group: P.group, mount: P.mount, wall: P.wall, walk: P.walk, sheet: `${stem}.png`, cell: [p.cellW, p.cellH], pivots: p.frames.map((f) => f.pivot),
      size: { w, d, h: P.h }, frontPx: [p.frames[4].native[0], p.frames[4].native[1]], points: Object.fromEntries(names.map((nm) => [nm, points[nm]])) });
  }
  put(`${SHEETS}/TavernStageKitchen.json`, JSON.stringify({ schema: 'hidden-harbours/tavern-furniture-manifest@1', generatedBy: 'TavernStageKitchen ' + K.VERSION, pxPerMetre: 32, elevationDeg: D.ELEV,
    frames: 'one row of 8 equal cells a sheet; frame k shows rig dir (8 - k) % 8; pivots are per frame, pixels from the cell\'s top-left', pieces }, null, 2) + '\n');
  const src = { schema: 'hidden-harbours/kit-sources@1', scripts: Object.fromEntries(SCRIPTS.map((f) => [f, H.shaText(path.join(ROOT, f))])),
    pictures: Object.fromEntries([...pictures].map(([rel, im]) => [rel, D.sha(im.rgba)])) };
  put(`${KIT_REL}/sources.json`, JSON.stringify(src, null, 2) + '\n');
  return { ctx, V, K, out, pictures, drawn, pieces };
}
module.exports = { build, KIT_REL, SHEETS, GAME, SCRIPTS };
if (require.main === module) { const { out } = build(); let wrote = 0;
  for (const [rel, buf] of out) { const at = path.join(ROOT, rel); if (fs.existsSync(at) && fs.readFileSync(at).equals(buf)) continue; fs.mkdirSync(path.dirname(at), { recursive: true }); fs.writeFileSync(at, buf); wrote++; }
  console.log(`${out.size} files, ${wrote} written`); }
