'use strict';
/* data.cjs: writes the outfits as the game holds appearance, one CharacterBuildDef per character, byte for byte.
     node docs/art/rigs/villager-outfits-kit/data.cjs [--check]
   For every row of outfits.json with status 'changed' or 'new':
     Assets/_Project/Data/Characters/VillagerBuilds/<Name>Build.asset (+ .meta)   id char_build.<key>
       Preset + Visual = the character's BODY (a preset the editor has baked, so the build draws today), and the colour keys
       of the outfit (every garment axis the outfit shows, plus hair where the outfit changes it). The garment/hat half of the
       outfit is a bake the editor still owes (owed/CharacterOutfits.entries.cs.txt); after it, Preset and Visual move to the
       outfit's own key and visual ON THIS SAME ASSET, so the id and GUID never change.
     Assets/Tests/EditMode/Fixtures/DefIdentityAdditions/<guid>.json (+ .meta)       the identity addition
   and, for an NPC whose Build no builder owns (not in CharacterBuildsBuilder.CastMapping), points NpcDef.Build at it.
   Why a folder of its own: HeronViewCatalogTests pins Data/Characters/Builds at exactly 19 build assets, and the existing
   tests may not be edited. These builds are not creator bodies, so they also must never enter the creator's catalog, which
   CharacterBuilderContractBaker fills from Data/Characters/Builds only.
   GUIDs are md5 of a fixed string per key, so a re-run writes the same files. --check writes nothing and fails on a diff. */
const fs = require('fs'), path = require('path');
const REPO = require('./lib/repo.cjs'), CAST = require('./lib/cast.cjs'), IDS = require('./lib/ids.cjs');

const { FOLDER, FIXTURES, FOLDER_GUID } = IDS;
const BUILD_SCRIPT_GUID = 'e6a652dbff57d2749b43a55f83348ddb';   /* CharacterBuildDef.cs */
const BUILD_FIELDS = [['Skin', 'skin'], ['Hair', 'hair'], ['Outfit', 'outfit'], ['Shirt', 'shirt'], ['HatCol', 'hatCol'], ['ApronCol', 'apronCol'], ['Eyes', 'eyes']];

function buildYaml(name, id, preset, visualGuid, colours) {
  const L = ['%YAML 1.1', '%TAG !u! tag:unity3d.com,2011:', '--- !u!114 &11400000', 'MonoBehaviour:', '  m_ObjectHideFlags: 0',
    '  m_CorrespondingSourceObject: {fileID: 0}', '  m_PrefabInstance: {fileID: 0}', '  m_PrefabAsset: {fileID: 0}', '  m_GameObject: {fileID: 0}',
    '  m_Enabled: 1', '  m_EditorHideFlags: 0', '  m_Script: {fileID: 11500000, guid: ' + BUILD_SCRIPT_GUID + ', type: 3}', '  m_Name: ' + name,
    '  m_EditorClassIdentifier: HiddenHarbours.Core::HiddenHarbours.Core.CharacterBuildDef', '  Id: ' + id, '  PlayerDisplayName: ',
    '  Preset: ' + preset, '  Visual: {fileID: 11400000, guid: ' + visualGuid + ', type: 2}'];
  for (const [f, ax] of BUILD_FIELDS) L.push('  ' + f + ': ' + (colours[ax] || ''));
  return L.join('\n') + '\n';
}
const assetMeta = (guid) => 'fileFormatVersion: 2\nguid: ' + guid + '\nNativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 11400000\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n';
const folderMeta = (guid) => 'fileFormatVersion: 2\nguid: ' + guid + '\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n';
const fixtureJson = (guid, id) => '{\n  "Type": "HiddenHarbours.Core.CharacterBuildDef",\n  "Guid": "' + guid + '",\n  "Id": "' + id + '"\n}\n';
const fixtureMeta = (guid) => 'fileFormatVersion: 2\nguid: ' + guid + '\nTextScriptImporter:\n  externalObjects: {}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n';

/* The plan: every file this step owns, with its exact bytes. */
function plan(S) {
  S = S || CAST.load();
  const visualOfPreset = {}; for (const [g, v] of Object.entries(S.visuals)) if (v.preset) visualOfPreset[v.preset] = g;
  const mapped = new Map(S.bb.mapped.map((m) => [m.npcAsset, m.preset])), ramps = REPO.rampKeys(), outfits = REPO.castOutfits();
  const skippers = [];
  const files = [{ rel: FOLDER + '.meta', text: folderMeta(FOLDER_GUID) }], rows = [], rewires = [];
  for (const p of S.people) {
    if (p.status !== 'changed' && p.status !== 'new') continue;
    if (S.bb.presets.indexOf(p.base) < 0) throw new Error(p.key + ': base "' + p.base + '" is not a preset the editor bakes');
    /* once the editor has baked the outfit (CharacterOutfits carries the key and its visual def exists), the build wears it:
       Preset and Visual move to the outfit on this same asset; until then it wears the body */
    const baked = !!(outfits[p.key] && visualOfPreset[p.key]), preset = baked ? p.key : p.base;
    const vg = visualOfPreset[preset]; if (!vg) throw new Error(p.key + ': no visual for "' + preset + '"');
    const colours = {}, pending = []; for (const ax of p.after.axes) colours[ax] = p.after.build[ax];
    if (p.outfit.hair) colours.hair = p.outfit.hair;
    /* a cast-only ramp the game's CharacterRamps10 does not carry yet is left off the asset (a key that resolves to no ramp
       would fail content validation) and owed: it is written once the ramp ships */
    for (const [ax, key] of Object.entries(colours)) if (!(ramps[ax] && ramps[ax].has(key))) { pending.push(ax + ' ' + key); delete colours[ax]; }
    const name = IDS.pascal(p.key) + 'Build', id = IDS.buildId(p.key), guid = IDS.buildGuid(p.key), rel = IDS.buildAsset(p.key);
    files.push({ rel, text: buildYaml(name, id, preset, vg, colours) }, { rel: rel + '.meta', text: assetMeta(guid) },
      { rel: FIXTURES + '/' + guid + '.json', text: fixtureJson(guid, id) }, { rel: FIXTURES + '/' + guid + '.json.meta', text: fixtureMeta(IDS.fixtureMetaGuid(p.key)) });
    const row = { key: p.key, name: p.name, id, guid, asset: rel, preset, baked, colours, pending, wired: null, owed: [] };
    if (!baked) row.owed.push('not baked: the build wears its body (' + p.base + ') until CharacterOutfits carries the outfit and the editor bakes it');
    if (pending.length) row.owed.push('cast-only ramp not in CharacterRamps10 yet (' + pending.join(', ') + '): write it on this build once the rig, CharacterRamps10 and the contract\'s CastOnly carry it');
    if (p.now && p.now.kind === 'npc') {
      if (mapped.has(p.now.npc.asset)) {
        if (mapped.get(p.now.npc.asset) === p.key) row.wired = p.now.npc.path + ' (by CharacterBuildsBuilder.CastMapping)';
        else row.owed.push('CharacterBuildsBuilder.CastMapping owns ' + p.now.npc.asset + '.Build: map it to this build');
      } else { rewires.push({ npc: p.now.npc, guid }); row.wired = p.now.npc.path; }
    } else if (p.now && p.now.kind === 'owner') {
      /* a skipper on deck is drawn from BoatOwnerDef.Skipper, a visual: pointed at the outfit's once it is baked */
      if (baked) { skippers.push({ owner: p.now.owner, guid: vg }); row.wired = p.now.owner.path; }
      else row.owed.push(p.now.owner.asset + '.Skipper is a CharacterVisualDef: point it at this outfit\'s visual after the bake');
    }
    else row.owed.push('no NpcDef yet: add the NPC row with Build = ' + id);
    /* an NPC who also skippers a boat (source.boat names its BoatOwnerDef): on deck she is drawn from that boat's Skipper,
       a visual, so it is pointed at her outfit's visual too once it is baked */
    if (p.source && p.source.boat) {
      const o = REPO.owners().find((x) => x.asset === p.source.boat); if (!o) throw new Error('data.cjs: no boat owner asset ' + p.source.boat);
      if (baked) { skippers.push({ owner: o, guid: vg }); row.boat = o.path; }
      else row.owed.push(o.asset + '.Skipper is a CharacterVisualDef: point it at this outfit\'s visual after the bake');
    }
    rows.push(row);
  }
  for (const r of rewires) {
    const text = REPO.rd(r.npc.path), next = text.replace(/^  Build: \{fileID: 11400000, guid: [0-9a-f]{32}, type: 2\}$/m, '  Build: {fileID: 11400000, guid: ' + r.guid + ', type: 2}');
    if (next === text && !text.includes(r.guid)) throw new Error('data.cjs: could not rewire ' + r.npc.path);
    files.push({ rel: r.npc.path, text: next });
  }
  for (const s of skippers) {
    const text = REPO.rd(s.owner.path), next = text.replace(/^  Skipper: \{fileID: 11400000, guid: [0-9a-f]{32}, type: 2\}$/m, '  Skipper: {fileID: 11400000, guid: ' + s.guid + ', type: 2}');
    if (next === text && !text.includes(s.guid)) throw new Error('data.cjs: could not point ' + s.owner.path + ' at its outfit');
    files.push({ rel: s.owner.path, text: next });
  }
  return { files, rows };
}

function main() {
  const check = process.argv.includes('--check'), { files, rows } = plan(); let diff = 0;
  for (const f of files) {
    const abs = path.join(REPO.REPO, f.rel), cur = fs.existsSync(abs) ? fs.readFileSync(abs, 'utf8') : null;
    if (cur === f.text) continue;
    diff++; if (check) { console.log('DIFF ' + f.rel); continue; }
    fs.mkdirSync(path.dirname(abs), { recursive: true }); fs.writeFileSync(abs, f.text); console.log('WROTE ' + f.rel);
  }
  console.log((check ? 'CHECKED ' : 'DATA ') + rows.length + ' builds, ' + rows.filter((r) => r.wired).length + ' NpcDef.Build rewired, ' + files.length + ' files, ' + diff + (check ? ' differ' : ' written'));
  if (check && diff) process.exitCode = 1;
}
if (require.main === module) main();
module.exports = { plan };
