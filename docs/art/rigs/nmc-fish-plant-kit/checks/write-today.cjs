'use strict';
/* write-today.cjs: the options the fish plant's set pieces are baked at, for the editor's set-piece baker. Node 18+, built-ins only.
     node docs/art/rigs/nmc-fish-plant-kit/checks/write-today.cjs
   Writes Assets/_Project/Art/Sprites/NineMileCreek/FishPlant/nmcFishPlant.today.json (and its .meta and the folder's .meta
   when they are missing), on the model of the set pieces kit's checks/write-today.cjs. The set pieces kit reads its options
   from a delivered key scene; the plant has no scene drop, so the options here are sized to the greybox blocks the shell
   places (NmcBuildingShells.FishPlant), and each piece's gameplay block is the kit's own output at those options, unchanged.
   No sheet is baked here: the sheets, the contract and the sprite metas are the editor's to write (the shared set-piece
   route: SetPieceKit, SetPieceSheetSlicer, SetPieceDefBuilder), once a C# kit entry names this folder. Left out: the plant
   building itself (bake.cjs bakes it as one sprite, with its cutaway). */
const fs = require('fs'), path = require('path'), crypto = require('crypto');
const W = require('./write-sidecars.cjs'), B = require('../../nmc-buildings-bake/bake.cjs');
const KIT = W.KIT, ROOT = path.resolve(KIT, '../../../..');
const SCRIPTS = W.LIBS.map(f => '../' + W.LIBKIT + '/' + f).concat([W.RIG, W.FITOUT]);
const FOLDER = 'Assets/_Project/Art/Sprites/NineMileCreek/FishPlant', TARGET = path.join(ROOT, FOLDER, 'nmcFishPlant.today.json');
const IMPORT_SIZE_CAP = 4096, FACINGS = 8, SKY = { time: 14, cloud: 0.1, wind: 0.3 };
const assert = (ok, message) => { if (!ok) throw new Error(message); };
const equal = (a, b) => JSON.stringify(a) === JSON.stringify(b);

// [key, options over the piece's defaults, why, variants (each one option changed, or a state)]
const TODAY = [
  ['plantDock', {}, 'the east apron: three bays, the intake bays with their dock levellers', []],
  ['plantGate', {}, 'the court gate, open by day', [{ open: false }]],
  ['courtBollard', {}, 'the court’s bollards', []],
  ['courtKerb', {}, 'the court’s kerb run', []],
  ['plantCondenser', {}, 'the roof and yard condensers', []],
  ['toteStack', {}, 'tubs and boxes by the intake', []],
  ['yardLight', {}, 'the court’s yard lights (the shell still dresses the set pieces kit’s lampPole; this is the plant’s own)', []],
  ['plantGutTable', { len: 3.0 }, 'the GradingTable block (6 x 1.2 m): two tables', []],
  ['plantFilletTable', {}, 'the FilletTableA and B blocks (12 x 1.2 m each): a run of tables', []],
  ['plantCanLine', { len: 4.0 }, 'the CanningConveyor block (12 x 1 m): three runs end to end', [{ cans: false }]],
  ['plantCanSeamer', {}, 'the Filler block (3 x 2.5 m)', []],
  ['plantRetort', { n: 2 }, 'the Retort block (3 x 2.5 m): two vessels at 1.45 m', []],
  ['plantCases', { tiers: 4 }, 'the DispatchPallets block (8 x 2 m), and dry store', []],
  ['plantCanStack', { tiers: 3 }, 'by the retorts, cooling', []],
  ['plantIceBin', {}, 'by the intake scale and the fillet line', []],
  ['plantScale', {}, 'the IntakeScale block (2 x 2 m)', []],
  ['plantTrenchDrain', {}, 'the wet floor under the fillet line and the intake', []],
  ['plantFloorDrain', {}, 'the wet floor: grading, fillet, canning, the staff wash', []],
  ['plantTimeClock', {}, 'by the staff door, on the staff row’s wall', []],
  ['plantLockers', { n: 6, bench: false }, 'the staff entrance and wash room (the shell names “no staff lockers yet: no art exists”)', []],
  ['plantLunchTable', {}, 'the staff room', [{ dressed: false }]],
  // fit-out 1.1.0 (round 11): the shell blocks 1.0.0 left greybox
  ['plantRail', { len: 2.5 }, 'the DeliveryEdgeRail (10 m) and ReturnsRail (7.85 m) blocks: runs end to end', []],
  ['plantOfficeCounter', { len: 3 }, 'the OfficeCounter block (3 x 0.7 m), facing the reception', [{ dressed: false }]],
  ['plantReceptionBench', {}, 'the ReceptionBench block (2 x 0.5 m)', []],
  ['plantPackingTable', { len: 4 }, 'the PackingTableA and B blocks (4 x 1.5 m each)', [{ dressed: false }]],
  ['plantColdStoreDoor', {}, 'the ColdStoreDoorA and B blocks, cut at the cutaway height', [{ open: true }, { cut: 0 }]],
  ['plantDryRack', { bays: 3 }, 'the DryStoreRacks block (12 x 1.5 m): two side by side', [{ stocked: false }]],
  ['plantWashStalls', {}, 'the staff wash, round the toilet (the shell names “no stall partition yet: no art exists”)', [{ door: 'open' }]],
];
const LEFT_OUT = [
  { key: 'fishPlant', why: 'the building: nmc-buildings-bake/bake.cjs bakes it as one dir-4 sprite with its cutaway (NmcFishPlant_*.png in Buildings/NineMileCreek)' },
];

function writeToday() {
  const ctx = W.load(null, true), NF = ctx.NmcFishPlant, FO = ctx.NmcFishPlantFitOut;
  assert(NF.VERSION === '1.1.0' && FO.VERSION === '1.1.0', 'kit version changed: ' + NF.VERSION + ' / ' + FO.VERSION);
  const all = NF.KEYS.concat(FO.KEYS);
  assert(equal(TODAY.map(t => t[0]).concat(LEFT_OUT.map(l => l.key)).sort(), all.slice().sort()), 'every piece is either baked or left out with a reason');
  const sky = ctx.WeatherSky.at(SKY);
  const pieces = TODAY.map(([key, over, why, vars]) => {
    const P = NF.PIECES[key], options = Object.assign({}, P.defaults || {}, over), gameplay = NF.gameplay(key, options);
    // the render the editor's baker will make must land on the cell the gameplay block names, at every facing
    const check = (opts, g) => { for (let d = 0; d < FACINGS; d++) { const r = NF.render(key, d, Object.assign({ sky, lit: 0, outline: false }, opts)), c = g.cells[d];
      assert(c.dir === d && r.w === c.w && r.h === c.h && r.px === c.pivot[0] && r.py === c.pivot[1], key + ' dir ' + d + ': render ' + [r.w, r.h, r.px, r.py] + ' is not cell ' + [c.w, c.h, c.pivot]);   // the baker's cellOk
      assert(r.w <= 2048 && r.h <= 2048, key + ' dir ' + d + ': cell over the 2048 frame cap'); } };
    check(options, gameplay);
    const variants = vars.map(v => {
      const vo = Object.assign({}, options, v), other = NF.gameplay(key, vo), state = other.anchors.state, changed = Object.keys(v).filter(k => !equal(options[k], vo[k]));
      assert(state || changed.length === 1, key + ': a stateless variant differs in more than one option');
      assert(equal(Object.keys(gameplay.anchors), Object.keys(other.anchors)), key + ': variant anchor names changed');
      for (const f of ['layer', 'walk', 'mount', 'light']) assert(equal(gameplay[f], other[f]), key + ': shared field differs: ' + f);
      check(vo, other);
      return { name: state || changed[0] + '=' + vo[changed[0]], sceneEntry: null, options: vo, gameplay: other };
    });
    return { key, id: P.id, scene: null, sceneEntry: null, why, options, gameplay, variants };
  });
  const ids = pieces.map(p => p.id); assert(new Set(ids).size === ids.length, 'duplicate id');
  const today = { schema: 'hidden-harbours/nmc-fish-plant-today@1',
    note: 'The Nine Mile Creek fish plant’s set pieces (the court and dock pieces of NmcFishPlant 1.1.0 and the interior working pieces of NmcFishPlantFitOut 1.0.0) at the options sized to the shell’s greybox blocks. There is no key-scene drop for the plant, so scenes is empty and each piece says what it stands for. Gameplay blocks are the kit output, unchanged. Lit 0, no keyline, eight facings; every piece renders despeckled (the kit’s pixelPass).',
    kit: { folder: 'docs/art/rigs/nmc-fish-plant-kit', global: 'NmcFishPlant', version: NF.VERSION, fitOut: { global: 'NmcFishPlantFitOut', version: FO.VERSION, installs: 'itself, when loaded after nmcFishPlant.js' },
      scripts: SCRIPTS.map(file => ({ path: file, sha256Lf: W.shaLf(path.join(KIT, file)) })) },
    scenes: [], bake: { sky: SKY, lit: 0, outline: false, facings: FACINGS, importSizeCap: IMPORT_SIZE_CAP }, leftOut: LEFT_OUT, pieces };
  fs.mkdirSync(path.dirname(TARGET), { recursive: true });
  fs.writeFileSync(TARGET, JSON.stringify(today, null, 1) + '\n');
  if (!fs.existsSync(TARGET + '.meta')) fs.writeFileSync(TARGET + '.meta', B.textMeta(null));
  const folderMeta = path.join(ROOT, FOLDER + '.meta');
  if (!fs.existsSync(folderMeta)) fs.writeFileSync(folderMeta, ['fileFormatVersion: 2', 'guid: ' + crypto.randomBytes(16).toString('hex'), 'folderAsset: yes', 'DefaultImporter:',
    '  externalObjects: {}', '  userData: ', '  assetBundleName: ', '  assetBundleVariant: ', ''].join('\n'));
  return today;
}
if (require.main === module) { const t = writeToday(); console.log('WROTE today: ' + t.pieces.length + ' pieces, ' + t.pieces.reduce((n, p) => n + p.variants.length, 0) + ' variants, ' + t.leftOut.length + ' left out'); }
module.exports = { writeToday, TODAY, LEFT_OUT, SCRIPTS, FOLDER };
