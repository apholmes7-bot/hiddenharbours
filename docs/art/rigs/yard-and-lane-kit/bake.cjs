'use strict';
/* bake.cjs: re-bakes the yard and lane kit byte for byte (Node 18+, built-ins only).
   Writes, from lib/catalogue.cjs:
     Assets/_Project/Art/Sprites/Yard/YardAndLane/YardLane_<piece>.png + .meta     every picture (spriteMode 2, PPU 32, pivot = ground point)
     Assets/_Project/Art/Sprites/Yard/YardAndLane/YardAndLane.contract.json + .meta  the kit's manifest: every sprite, its size and pivot
     Assets/_Project/Data/PropPieces/YardAndLane/*.asset + .meta                    the PropPieceDef rows and the PropPieceKitDef
     Assets/Tests/EditMode/Fixtures/DefIdentityAdditions/<guid>.json + .meta        one identity fixture per new Def
     docs/art/rigs/yard-and-lane-kit/gameplay/<piece>.gameplay.json                  per piece: size, pivot, footprint, sort line, lights
     docs/art/rigs/yard-and-lane-kit/sources.json                                    sha256 of every script loaded and every picture's pixels
   A meta that exists keeps its GUID and sprite ids. No night pictures: no piece has a window or a lamp.
   Run from the repository root:  node docs/art/rigs/yard-and-lane-kit/bake.cjs */
const fs = require('fs'), path = require('path'), crypto = require('crypto');
const KIT = __dirname, ROOT = path.resolve(KIT, '../../../..');
const { rows, RUNS, SPRITE_DIR, DATA_DIR } = require('./lib/catalogue.cjs');
const { finish } = require('./lib/finish.cjs'), PNG = require('./lib/png.cjs'), R = require('./lib/raster.cjs');
const M = require('./lib/meta.cjs');
const FIXTURES = 'Assets/Tests/EditMode/Fixtures/DefIdentityAdditions';
const PROP_DEF = { type: 'HiddenHarbours.World.PropPieceDef', script: '0f54899a1b1f36945962af0d3e6db371' };
const KIT_DEF = { type: 'HiddenHarbours.World.PropPieceKitDef', script: '54e56c3f6b269794eaf22c63100c0be7' };
const KIT_ID = 'proppiecekit.yard_and_lane', KIT_NAME = 'yardAndLane';
const SQ = R.DEPTH / R.PPM;                  // world metres a plan metre north (ADR 0042: the cell is 1 m east, 1.556 m north)
const r4 = (v) => Math.round(v * 1e4) / 1e4;

const abs = (rel) => path.join(ROOT, rel);
const written = [];
function put(rel, data) { fs.mkdirSync(path.dirname(abs(rel)), { recursive: true }); fs.writeFileSync(abs(rel), data); written.push(rel); }
const putText = (rel, text) => put(rel, text.replace(/\r\n/g, '\n'));

/* ---- footprints, plan metres from the ground point: [e0, n0, e1, n1] ---- */
function footprint(r) {
  const n = r.name, d = (r.size.n < r.size.e ? r.size.n : r.size.e);
  if (r.layer === 'floor') return { walk: 'floor', blocks: [] };
  if (/^picketGate/.test(n)) return { walk: 'open (a gate: a walker passes when it stands open)', blocks: [] };
  if (n === 'picketEW') return { walk: 'solid along the run', blocks: [[-0.5, -0.075, 0.5, 0.075]] };
  if (n === 'picketNS') return { walk: 'solid along the run', blocks: [[-0.075, -0.5, 0.075, 0.5]] };
  if (n === 'picketPostBayEW') return { walk: 'solid along the run', blocks: [[-0.5, -0.075, 0.5, 0.075]] };
  if (n === 'picketPostBayNS') return { walk: 'solid along the run', blocks: [[-0.075, -0.5, 0.075, 0.5]] };
  if (n === 'picketPost') return { walk: 'solid', blocks: [[-0.07, -0.07, 0.07, 0.07]] };
  if (/^hedge(Low)?EW$/.test(n)) return { walk: 'solid along the run', blocks: [[-0.5, -r.size.n / 2, 0.5, r.size.n / 2]] };
  if (/^hedge(Low)?NS$/.test(n)) return { walk: 'solid along the run', blocks: [[-r.size.e / 2, -0.5, r.size.e / 2, 0.5]] };
  // a corner's ground point is half a metre up its north-south arm: the block is the corner square and that arm's metre
  if (/^hedge(Low)?Corner/.test(n)) { const h = r.size.e / 2, north = n.slice(-2, -1) === 'N';
    return { walk: 'solid', blocks: [north ? [-h, -0.5 - h, h, 0.5] : [-h, -0.5, h, 0.5 + h]] }; }
  if (/^hedge(Low)?End/.test(n)) return { walk: 'solid (the run it ends carries the block)', blocks: [] };
  if (/^mailboxes/.test(n)) return { walk: 'solid at the two posts', blocks: [[-0.06, -0.86, 0.06, -0.74], [-0.06, 0.74, 0.06, 0.86]] };
  if (/^mailbox/.test(n)) return { walk: 'solid at the post', blocks: [[-0.06, -0.06, 0.06, 0.06]] };
  throw new Error('no footprint for ' + n + ' ' + d);
}

/* ---- pictures ---- */
const pics = new Map(), spriteRefs = new Map();
fs.mkdirSync(abs(SPRITE_DIR), { recursive: true });
for (const r of rows) {
  const p = finish(r.draw());
  const file = 'YardLane_' + r.name, rel = r.sprite;
  PNG.write(abs(rel), p.w, p.h, p.rgba); written.push(rel);
  const pvx = p.px / p.w, pvy = 1 - p.py / p.h;
  const m = M.spriteMeta(M.readOr(abs(rel + '.meta')), rel, file, p.w, p.h, pvx, pvy);
  putText(rel + '.meta', m.text);
  pics.set(r.name, { w: p.w, h: p.h, px: p.px, py: p.py, pvx, pvy, sha: crypto.createHash('sha256').update(Buffer.from(p.rgba.buffer, p.rgba.byteOffset, p.rgba.byteLength)).digest('hex') });
  spriteRefs.set(r.name, `{fileID: ${m.fileID}, guid: ${m.guid}, type: 3}`);
}

/* ---- folder metas ---- */
for (const dir of [SPRITE_DIR, 'Assets/_Project/Data/PropPieces', DATA_DIR]) putText(dir + '.meta', M.folderMeta(M.readOr(abs(dir + '.meta')), dir));

/* ---- Defs ---- */
const defs = [];   // { id, rel, guid, kind }
function defAsset(rel, lines, def) {
  const meta = M.assetMeta(M.readOr(abs(rel + '.meta')), rel); putText(rel + '.meta', meta);
  const name = path.basename(rel, '.asset');
  putText(rel, ['%YAML 1.1', '%TAG !u! tag:unity3d.com,2011:', '--- !u!114 &11400000', 'MonoBehaviour:', '  m_ObjectHideFlags: 0', '  m_CorrespondingSourceObject: {fileID: 0}',
    '  m_PrefabInstance: {fileID: 0}', '  m_PrefabAsset: {fileID: 0}', '  m_GameObject: {fileID: 0}', '  m_Enabled: 1', '  m_EditorHideFlags: 0',
    `  m_Script: {fileID: 11500000, guid: ${def.script}, type: 3}`, '  m_Name: ' + name, '  m_EditorClassIdentifier: HiddenHarbours.World::' + def.type, ...lines, ''].join('\n'));
  return M.guidIn(meta);
}
const colliderLines = (blocks) => blocks.length ? ['  Colliders:', ...blocks.flatMap(([e0, n0, e1, n1]) => ['  - Points:',
  `    - {x: ${r4(e0)}, y: ${r4(n0 * SQ)}}`, `    - {x: ${r4(e1)}, y: ${r4(n0 * SQ)}}`, `    - {x: ${r4(e1)}, y: ${r4(n1 * SQ)}}`, `    - {x: ${r4(e0)}, y: ${r4(n1 * SQ)}}`])] : ['  Colliders: []'];
function propDef(rel, id, display, layer, sprites, step, plan, height, runBlock, blocks, shadow) {
  const guid = defAsset(rel, ['  Id: ' + id, '  DisplayName: ' + display, '  Layer: ' + layer, '  Sprites:', ...sprites.map(s => '  - ' + s),
    '  DirectionStepDegrees: ' + step, '  PlanLengthMetres: ' + plan, '  HeightMetres: ' + height, '  RunColliderThicknessMetres: ' + runBlock, ...colliderLines(blocks), '  CastsShadow: ' + (shadow ? 1 : 0)], PROP_DEF);
  defs.push({ id, rel, guid, type: PROP_DEF.type }); return guid;
}
const defOf = new Map();   // run key or piece name -> guid
for (const run of RUNS) {
  const rel = `${DATA_DIR}/PropPiece_YardLane_${run.key}.asset`;
  defOf.set(run.key, propDef(rel, run.id, run.display, run.layer, [spriteRefs.get(run.ew), spriteRefs.get(run.ns)], 90, run.plan, run.height || 0, run.block || 0, [], false));
  for (const n of [run.ew, run.ns]) rows.find(r => r.name === n).def = { id: run.id, rel };
}
for (const r of rows.filter(r => !r.runDef)) {
  const rel = `${DATA_DIR}/PropPiece_YardLane_${r.name}.asset`;
  defOf.set(r.name, propDef(rel, r.id, r.display, r.layer, [spriteRefs.get(r.name)], 0, 0, r.size.h, 0, footprint(r).blocks, !!r.shadow));
  r.def = { id: r.id, rel };
}
/* the kit: the runs (picket with its posts and gate, the floor runs with a crossing at a turn), then every single piece */
const ref = (g) => g ? `{fileID: 11400000, guid: ${g}, type: 2}` : '{fileID: 0}';
const entry = (piece, o) => ['  - Piece: ' + piece, '    Main: ' + ref(o.main), '    Alternate: ' + ref(o.alt), '    AlternateEvery: ' + (o.alt ? o.every : 0), '    Corner: ' + ref(o.corner), '    End: ' + ref(o.end),
  '    Gate: ' + ref(o.gate), '    Bend: ' + ref(o.bend), '    CornerTurnDegrees: ' + (o.turn || 20), '    GateGapMaxMetres: 1.6', '    GateSwingDegrees: ' + (o.swing || 70)];
const kitLines = ['  Id: ' + KIT_ID, '  Kit: ' + KIT_NAME, '  Pieces:',
  // a post every second bay along the run (the post bay), and a post at every corner, end and either side of a gate
  ...entry('picket', { main: defOf.get('picket'), alt: defOf.get('picketPostBay'), every: 2, corner: defOf.get('picketPost'), end: defOf.get('picketPost'), gate: defOf.get('picketGate'), swing: 90 }),
  ...entry('flagPath', { main: defOf.get('flagPath'), bend: defOf.get('flagPathCross') }),
  ...entry('lane', { main: defOf.get('lane'), bend: defOf.get('laneCross') }),
  ...entry('hedge', { main: defOf.get('hedge') }), ...entry('hedgeLow', { main: defOf.get('hedgeLow') }),
  ...rows.filter(r => !r.runDef).flatMap(r => entry(r.name, { main: defOf.get(r.name) })),
  '  Dressings: []', '  BakedRuns: []', '  BakeStripMaxMetres: 12'];
const kitRel = `${DATA_DIR}/PropPieceKit_yard_and_lane.asset`;
defs.push({ id: KIT_ID, rel: kitRel, guid: defAsset(kitRel, kitLines, KIT_DEF), type: KIT_DEF.type });

/* ---- identity fixtures ---- */
for (const d of defs) {
  const rel = `${FIXTURES}/${d.guid}.json`;
  putText(rel, JSON.stringify({ Type: d.type, Guid: d.guid, Id: d.id }, null, 2) + '\n');
  putText(rel + '.meta', M.textMeta(M.readOr(abs(rel + '.meta')), rel));
}

/* ---- gameplay sidecars and the contract ---- */
const sortLine = (r) => r.layer === 'floor' ? 'none: a floor piece lies under every figure and is walked on'
  : 'the ground line through the pivot: a figure north of it is drawn behind, south of it in front';
const sidecar = (r) => { const p = pics.get(r.name), f = footprint(r);
  return { schema: 'hidden-harbours/yard-and-lane-piece@1', piece: r.name, def: r.def.id, defAsset: r.def.rel, run: r.run || null,
    display: r.display, family: r.fam.toLowerCase(), layer: r.layer, ppu: 32,
    sprite: { file: path.basename(r.sprite), w: p.w, h: p.h, pivotPx: [p.px, p.py], pivotUnity: [+M.num(p.pvx), +M.num(p.pvy)] },
    sizeMetres: { east: r.size.e, north: r.size.n, up: r.size.h }, anchor: r.anchor, note: r.note || null, opens: r.arms || null,
    units: 'plan metres from the ground point: +e east, +n north (a north metre is ' + r4(SQ) + ' world units, ADR 0042)',
    walk: f.walk, footprint: f.blocks.map(([e0, n0, e1, n1]) => ({ e0, n0, e1, n1 })), sortLine: sortLine(r), castsShadow: !!r.shadow, lights: [], night: 'none (no window or lamp)' }; };
for (const r of rows) putText(`docs/art/rigs/yard-and-lane-kit/gameplay/${r.name}.gameplay.json`, JSON.stringify(sidecar(r), null, 1) + '\n');
const contractRel = `${SPRITE_DIR}/YardAndLane.contract.json`;
putText(contractRel, JSON.stringify({ schema: 'hidden-harbours/yard-and-lane-contract@1', kit: KIT_NAME, kitDef: KIT_ID, ppu: 32, view: '3/4 top-down, 40 degrees: 32 px a metre east, ' + r4(R.DEPTH) + ' px a metre north, ' + r4(R.LIFT) + ' px a metre up',
  lean: 'north-south standing pieces lean their top west 10 px a metre of height (hinged at the ground for hedges, at 0.5 m for fences) so their east face and top show; east-west pieces, posts and post boxes stand upright',
  pieces: rows.map(r => { const p = pics.get(r.name); return { piece: r.name, file: path.basename(r.sprite), def: r.def.id, layer: r.layer, w: p.w, h: p.h, pivotPx: [p.px, p.py], sizeMetres: [r.size.e, r.size.n, r.size.h] }; }) }, null, 1) + '\n');
putText(contractRel + '.meta', M.textMeta(M.readOr(abs(contractRel + '.meta')), contractRel));

/* ---- sources ---- */
const scripts = ['bake.cjs', 'yardLanePieces.cjs', 'lib/catalogue.cjs', 'lib/raster.cjs', 'lib/finish.cjs', 'lib/png.cjs', 'lib/meta.cjs'].map(f => ({
  path: 'docs/art/rigs/yard-and-lane-kit/' + f, sha256Lf: crypto.createHash('sha256').update(fs.readFileSync(path.join(KIT, f), 'utf8').replace(/\r\n/g, '\n')).digest('hex') }));
putText('docs/art/rigs/yard-and-lane-kit/sources.json', JSON.stringify({ schema: 'hidden-harbours/yard-and-lane-sources@1',
  note: 'Every file the bake loads, at LF, and every picture it wrote (sha256 of the RGBA pixels). checks/check-kit.cjs holds the bake to these.',
  scripts, pictures: rows.map(r => { const p = pics.get(r.name); return { path: r.sprite, w: p.w, h: p.h, sha256Rgba: p.sha }; }) }, null, 1) + '\n');

console.log(`baked ${rows.length} pictures, ${defs.length} Defs (${RUNS.length} runs, ${defs.length - RUNS.length - 1} single pieces, 1 kit), ${written.length} files`);
