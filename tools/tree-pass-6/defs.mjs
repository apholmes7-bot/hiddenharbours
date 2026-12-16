#!/usr/bin/env node
// Tree rig pass 6: the species Defs and the season golden file, written from the rig's own outputs. No Unity.
//
//   node tools/tree-pass-6/defs.mjs            write Data/Trees6/<Key>.asset, the identity additions and the golden
//                                              file (a .meta is written only where none exists; its guid is kept)
//   node tools/tree-pass-6/defs.mjs --check    write nothing; exit 1 naming every file that differs from what it
//                                              would write (line endings ignored)
//
// Sources, read verbatim: docs/art/rigs/gameplay/trees/treeIsoRig6.<Key>.gameplay.json (the Defs) and the rig
// itself, docs/art/rigs/treeIsoRig6.js with the three files it reads (the golden: TreeRig6.seasonAt / peakOf).
import fs from 'node:fs';
import path from 'node:path';
import crypto from 'node:crypto';
import { fileURLToPath } from 'node:url';

const ROOT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..', '..');
const RIGS = path.join(ROOT, 'docs/art/rigs');
const SIDECARS = path.join(RIGS, 'gameplay/trees');
const DEF_SCRIPT_META = 'Assets/_Project/Code/Art/TreeSpeciesDef.cs.meta';
const DEF_TYPE = 'HiddenHarbours.Art.TreeSpeciesDef';
const DATA = 'Assets/_Project/Data/Trees6';
const ADDITIONS = 'Assets/Tests/EditMode/Fixtures/DefIdentityAdditions';
const GOLDEN = 'Assets/Tests/EditMode/Fixtures/TreePass6SeasonGolden.txt';
const STAGE_ORDER = ['sapling', 'young', 'pole', 'mature'];
const GOLDEN_U = [0, 0.25, 0.5, 0.75, 1];
const PEAK_U_STEPS = 100;

const check = process.argv.includes('--check');
const drift = [];
const read = (rel) => fs.existsSync(path.join(ROOT, rel)) ? fs.readFileSync(path.join(ROOT, rel), 'utf8') : null;
const lf = (s) => s == null ? null : s.replace(/\r\n/g, '\n');
function put(rel, text) {
  if (lf(read(rel)) === text) return;
  if (check) { drift.push(rel); return; }
  fs.mkdirSync(path.dirname(path.join(ROOT, rel)), { recursive: true });
  fs.writeFileSync(path.join(ROOT, rel), text);
  console.log('wrote ' + rel);
}
const newGuid = () => crypto.randomBytes(16).toString('hex');
const guidOf = (rel) => { const m = (read(rel) || '').match(/^guid: ([0-9a-f]{32})\s*$/m); return m ? m[1] : null; };
// A meta is created once and then left alone: its guid is the asset's identity.
function meta(rel, body) {
  const existing = guidOf(rel + '.meta');
  if (existing) return existing;
  if (check) { drift.push(rel + '.meta (missing)'); return '0'.repeat(32); }
  const g = newGuid();
  put(rel + '.meta', 'fileFormatVersion: 2\nguid: ' + g + '\n' + body);
  return g;
}
const FOLDER_META = 'folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n';
const ASSET_META = 'NativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 11400000\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n';
const TEXT_META = 'TextScriptImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n';

const snake = (key) => key.replace(/([a-z0-9])([A-Z])/g, '$1_$2').toLowerCase();
const num = (v) => { if (typeof v !== 'number' || !isFinite(v)) throw new Error('not a number: ' + v); return String(v); };
const str = (v) => { const s = String(v); return /^[A-Za-z0-9][A-Za-z0-9 ._/()-]*$/.test(s) && !/ $/.test(s) ? s : "'" + s.replace(/'/g, "''") + "'"; };
const bool = (v) => (v ? '1' : '0');

function speciesYaml(scriptGuid, j) {
  const key = j.species, S = j.SPECIES, Y = j.YEAR;
  const L = [];
  L.push('%YAML 1.1', '%TAG !u! tag:unity3d.com,2011:', '--- !u!114 &11400000', 'MonoBehaviour:',
    '  m_ObjectHideFlags: 0', '  m_CorrespondingSourceObject: {fileID: 0}', '  m_PrefabInstance: {fileID: 0}',
    '  m_PrefabAsset: {fileID: 0}', '  m_GameObject: {fileID: 0}', '  m_Enabled: 1', '  m_EditorHideFlags: 0',
    '  m_Script: {fileID: 11500000, guid: ' + scriptGuid + ', type: 3}', '  m_Name: ' + key,
    '  m_EditorClassIdentifier: HiddenHarbours.Art::' + DEF_TYPE,
    '  Id: tree.' + snake(key), '  SpeciesKey: ' + key, '  DisplayName: ' + str(S.name), '  Latin: ' + str(S.latin),
    '  Form: ' + str(S.form), '  Evergreen: ' + bool(S.evergreen), '  TrueHeightM: ' + num(S.true_height_m),
    '  TrueCrownM: ' + num(S.true_crown_m), '  TrueDbhM: ' + num(S.true_dbh_m), '  Variants: ' + num(S.variants));
  L.push('  Shapes:'); for (const s of j.SHAPES) L.push('  - ' + str(s));
  L.push('  RampRows:'); for (const r of Object.keys(j.RAMPS.by_state)) L.push('  - ' + str(r));
  L.push('  Stages:');
  const stageKeys = Object.keys(j.STAGES);
  if (stageKeys.join() !== STAGE_ORDER.join()) throw new Error(key + ': stages are ' + stageKeys.join());
  for (const sk of stageKeys) {
    const st = j.STAGES[sk], sp = st.SPRITE;
    L.push('  - Stage: ' + sk, '    Size: ' + num(st.size), '    SceneHeightM: ' + num(st.scene_height_m),
      '    TrueHeightM: ' + num(st.true_height_m), '    CellW: ' + num(sp.cell_px[0]), '    CellH: ' + num(sp.cell_px[1]),
      '    PivotX: ' + num(sp.pivot_px[0]), '    PivotY: ' + num(sp.pivot_px[1]), '    PadBelowPx: ' + num(sp.pad_below_px),
      '    WindPadPx: ' + num(sp.wind_pad_px), '    TrunkAnchor: ' + num(sp.trunk_anchor),
      '    RestSheetW: ' + num(sp.rest_sheet_px[0]), '    RestSheetH: ' + num(sp.rest_sheet_px[1]),
      '    TrunkRadiusM: ' + num(st.TRUNK.r_m), '    TrunkFootRadiusM: ' + num(st.TRUNK.foot_r_m), '    Canopy:');
    for (const shape of j.SHAPES) {
      const c = st.CANOPY[shape];
      if (!c) throw new Error(key + '/' + sk + ': no canopy for ' + shape);
      L.push('    - Shape: ' + shape, '      Foliage: ' + bool(c.foliage), '      PlanWestM: ' + num(c.plan_rect_m[0]),
        '      PlanEastM: ' + num(c.plan_rect_m[1]), '      PlanNorthM: ' + num(c.plan_rect_m[2]),
        '      PlanSouthM: ' + num(c.plan_rect_m[3]), '      BaseM: ' + num(c.base_m), '      TopM: ' + num(c.top_m),
        '      WalkUnder: ' + bool(c.walk_under));
    }
  }
  L.push('  States:');
  for (const [state, row] of Object.entries(j.STATES))
    L.push('  - State: ' + state, '    Shape: ' + row.shape, '    WindShare: ' + num(row.wind_share));
  L.push('  Year:');
  for (const row of Y.table) L.push('  - State: ' + row.state, '    FirstDay: ' + num(row.first_day));
  L.push('  YearDays: ' + num(Y.year_days), '  TurnDays: ' + num(Y.turn_days), '  StaggerDays: ' + num(Y.stagger_days),
    '  PeakVariants: ' + num(j.RAMPS.peak_variants), '  PeakPickMultiplier: ' + num(peakMultiplier(j.RAMPS.peak_pick)),
    '  SnowWindShare: ' + num(j.WIND.snow_share),
    '  PaleBark: ' + bool(!!R.byKey[key].paleBark), '  Broadleaf: ' + bool(broadleaf(R.byKey[key])), '  RigSha256: ' + j.derivedFromRigSha256);
  // a species with more ramp columns than the six (the apple's seventh, fruit) lists them; the six are the default
  const mats = j.RAMPS.materials;
  if (mats.join() !== R.MAT_KEYS.join()) { L.push('  RampMaterials:'); for (const m of mats) L.push('  - ' + str(m)); }
  return L.join('\n') + '\n';
}
// A broadleaf (owner ruling 12-08: a night lamp may reach a mature broadleaf crown one step) is a species that drops
// its leaves and is not a larch: the tamarack sheds needles from spur tufts, not a leaf crown.
function broadleaf(sp) { return !sp.evergreen && sp.form !== 'larch'; }
// The multiplier is stated in words in the sidecar ("variant = floor(frac(u · 4.618) · peak_variants)"): read it.
function peakMultiplier(text) {
  const m = String(text).match(/frac\(u\s*[·*x]\s*([0-9.]+)\)/);
  if (!m) throw new Error('peak_pick names no multiplier: ' + text);
  return +m[1];
}

// ---- the rig (the pale-bark flag of the Defs, the golden) ----
for (const f of ['weatherSky.js', 'treeIsoRig4.js', 'treeMaps4.js', 'treeIsoRig6.js'])
  (0, eval)(fs.readFileSync(path.join(RIGS, f), 'utf8'));
const R = globalThis.TreeRig6;

// ---- the Defs ----
const scriptGuid = guidOf(DEF_SCRIPT_META);
if (!scriptGuid) throw new Error(DEF_SCRIPT_META + ' has no guid');
const files = fs.readdirSync(SIDECARS).filter(f => /^treeIsoRig6\.[A-Za-z]+\.gameplay\.json$/.test(f)).sort();
if (files.length !== R.SPECIES.length) throw new Error('expected ' + R.SPECIES.length + ' pass 6 sidecars (one per rig species), found ' + files.length);
meta(DATA, FOLDER_META);
const keys = [];
for (const f of files) {
  const j = JSON.parse(fs.readFileSync(path.join(SIDECARS, f), 'utf8'));
  if (j.schema !== 'hidden-harbours/tree-gameplay@1') throw new Error(f + ': schema ' + j.schema);
  const rel = DATA + '/' + j.species + '.asset';
  put(rel, speciesYaml(scriptGuid, j));
  const guid = meta(rel, ASSET_META);
  const add = ADDITIONS + '/' + guid + '.json';
  put(add, JSON.stringify({ Type: DEF_TYPE, Guid: guid, Id: 'tree.' + snake(j.species) }, null, 2) + '\n');
  meta(add, TEXT_META);
  keys.push(j.species);
}
const typeFile = ADDITIONS + '/' + DEF_TYPE + '.type.json';
put(typeFile, JSON.stringify({ Type: DEF_TYPE }, null, 2) + '\n');
meta(typeFile, TEXT_META);

// ---- the golden: the rig's own season function ----
const G = ['# Tree rig pass 6: TreeRig6.seasonAt and TreeRig6.peakOf, as the rig answers them. Written by',
  '# tools/tree-pass-6/defs.mjs from docs/art/rigs/treeIsoRig6.js; regenerate, do not hand-edit.',
  '# season <Key> <day> <u> <state> <shape> <to> <turn> <wind>   (turn to 4 places, as the rig rounds it)',
  '# peak <Key> <u> <variant>'];
for (const key of keys.slice().sort()) {
  for (const u of GOLDEN_U)
    for (let day = 0; day < R.YEAR_DAYS; day++) {
      const s = R.seasonAt(key, day, u);
      G.push(['season', key, day, u, s.state, s.shape, s.to, s.turn, s.wind].join(' '));
    }
  for (let i = 0; i <= PEAK_U_STEPS; i++) { const u = i / PEAK_U_STEPS; G.push(['peak', key, u, R.peakOf(key, u)].join(' ')); }
}
put(GOLDEN, G.join('\n') + '\n');
meta(GOLDEN, TEXT_META);

if (check) {
  if (drift.length) { console.error('tree pass 6 Defs DRIFT:\n  ' + drift.join('\n  ')); process.exit(1); }
  console.log('tree pass 6 Defs: ' + keys.length + ' species, golden ' + (G.length - 4) + ' rows, no drift');
}
