'use strict';
/* repo.cjs: reads, from the repository's own data, who is dressed how today and what the character creator offers. Read-only.
   Every fact the audit reports comes from a committed file named here, never from memory:
     NPCs            Assets/_Project/Data/NPCs/*.asset            (NpcDef: Id, DisplayName, Kind, Build -> CharacterBuildDef)
     builds          Assets/_Project/Data/Characters/Builds/*.asset (CharacterBuildDef: Preset + colour keys over it)
     skippers        Assets/_Project/Data/Boats/Owners/*.asset and Data/Boats/Skippers/*.asset (BoatOwnerDef: Skipper -> CharacterVisualDef, no colour keys)
     visuals         Assets/_Project/Data/Characters/*.asset      (CharacterVisualDef: visual.<preset>_iso)
     the creator     Assets/_Project/Resources/CharacterBuilder10.asset (the bodies), CharacterContract10.asset (colour
                     fields and options, cast-only values), Resources/CharacterWardrobe.asset + Data/Characters/Outfits
                     (the starter outfits)
     cast outfits    Assets/_Project/Code/Tools/Editor/RigBaking/CharacterOutfits.cs (Basil's outfit A over the skipper) */
const fs = require('fs'), path = require('path');
const { REPO } = require('./rig.cjs');

const rd = (rel) => fs.readFileSync(path.join(REPO, rel), 'utf8');
const exists = (rel) => fs.existsSync(path.join(REPO, rel));
const list = (rel, ext) => fs.readdirSync(path.join(REPO, rel)).filter((f) => f.endsWith(ext)).sort().map((f) => rel + '/' + f);
const guidOf = (rel) => { const m = /^guid: ([0-9a-f]{32})$/m.exec(rd(rel + '.meta')); if (!m) throw new Error('no guid in ' + rel + '.meta'); return m[1]; };
function field(text, name) { const m = new RegExp('^  ' + name + ':[ ]?(.*)$', 'm').exec(text); return m ? m[1].trim() : null; }
function refGuid(text, name) { const v = field(text, name); if (!v) return null; const m = /guid: ([0-9a-f]{32})/.exec(v); return m ? m[1] : null; }

const COLOUR_FIELDS = [['Skin', 'skin'], ['Hair', 'hair'], ['Outfit', 'outfit'], ['Shirt', 'shirt'], ['HatCol', 'hatCol'], ['ApronCol', 'apronCol'], ['Eyes', 'eyes']];

function visuals() {
  const byGuid = {};
  for (const rel of list('Assets/_Project/Data/Characters', '.asset')) {
    const t = rd(rel); if (!/CharacterVisualDef/.test(field(t, 'm_EditorClassIdentifier') || '')) continue;
    const id = field(t, 'Id'), m = /^visual\.(.+)_iso$/.exec(id || '');
    byGuid[guidOf(rel)] = { path: rel, id, preset: m ? m[1] : null };
  }
  return byGuid;
}
function builds() {
  const byGuid = {};
  for (const rel of list('Assets/_Project/Data/Characters/Builds', '.asset')) {
    const t = rd(rel), colours = {};
    for (const [f, ax] of COLOUR_FIELDS) { const v = field(t, f); if (v) colours[ax] = v; }
    byGuid[guidOf(rel)] = { path: rel, guid: guidOf(rel), id: field(t, 'Id'), preset: field(t, 'Preset'), visual: refGuid(t, 'Visual'), colours };
  }
  return byGuid;
}
function npcs() {
  return list('Assets/_Project/Data/NPCs', '.asset').map((rel) => { const t = rd(rel);
    return { path: rel, asset: path.basename(rel, '.asset'), id: field(t, 'Id'), name: field(t, 'DisplayName'), kind: +field(t, 'Kind'), build: refGuid(t, 'Build') }; });
}
function owners() {
  /* Data/Boats/Skippers holds the island's own boats (the arrival skipper, Monique's boat): skippers like the rest */
  return list('Assets/_Project/Data/Boats/Owners', '.asset').concat(list('Assets/_Project/Data/Boats/Skippers', '.asset')).map((rel) => { const t = rd(rel);
    return { path: rel, asset: path.basename(rel, '.asset'), id: field(t, 'Id'), name: field(t, 'DisplayName'), skipper: refGuid(t, 'Skipper'), prosperity: +field(t, 'Prosperity') }; });
}

/* The rig contract the builder reads: its fields (kind, options, cast-only values) and the ten core presets' values. */
function contract() {
  const lines = rd('Assets/_Project/Data/Characters/CharacterContract10.asset').split('\n');
  const fields = [], presets = {}; let i = lines.indexOf('  Fields:') + 1;
  while (i < lines.length && lines[i] !== '  Presets:') {
    const m = /^  - Name: (.+)$/.exec(lines[i]);
    if (m) { const f = { name: m[1], kind: 0, options: [], castOnly: [] }; fields.push(f); i++;
      while (i < lines.length && !/^  - /.test(lines[i]) && lines[i] !== '  Presets:') {
        const k = /^    Kind: (\d)/.exec(lines[i]); if (k) f.kind = +k[1];
        const L = /^    (Options|CastOnly):(.*)$/.exec(lines[i]);
        if (L) { const into = L[1] === 'Options' ? f.options : f.castOnly; i++; while (/^    - /.test(lines[i])) { into.push(lines[i].slice(6).trim()); i++; } continue; }
        i++; }
      continue; }
    i++; }
  i = lines.indexOf('  Presets:') + 1;
  while (i < lines.length && lines[i] !== '  NpcPresets:') {
    const m = /^  - Key: (.+)$/.exec(lines[i]);
    if (m) { const vals = []; i += 2; while (/^    - /.test(lines[i])) { vals.push(lines[i].slice(6).trim()); i++; }
      presets[m[1]] = Object.fromEntries(fields.map((f, n) => [f.name, vals[n]])); continue; }
    i++; }
  return { fields, presets };
}

/* What the character creator offers the player: every body in the shipped builder that is not cast-only, with every colour
   option of every colour field (the creator's colour rows walk the contract's options; CharacterCreatorModel.ColourOptions),
   plus the wardrobe's starter outfits. */
function creator(allBuilds) {
  const K = contract(), t = rd('Assets/_Project/Resources/CharacterBuilder10.asset');
  const guids = []; let on = false;
  for (const line of t.split('\n')) { if (line === '  Builds:') { on = true; continue; } if (on) { const m = /^  - \{fileID: 11400000, guid: ([0-9a-f]{32})/.exec(line); if (m) guids.push(m[1]); else on = false; } }
  const bodies = [], refused = [];
  for (const g of guids) { const b = allBuilds[g]; const vals = K.presets[b.preset];
    const cast = K.fields.find((f) => f.castOnly.indexOf(vals[f.name]) >= 0);
    (cast ? refused : bodies).push({ id: b.id, preset: b.preset, castOnly: cast ? cast.name + ' ' + vals[cast.name] : null }); }
  const colourFields = K.fields.filter((f) => f.kind === 1).map((f) => ({ name: f.name, options: f.options.filter((o) => f.castOnly.indexOf(o) < 0) }));
  const w = rd('Assets/_Project/Resources/CharacterWardrobe.asset'), starters = [];
  const outfitByGuid = {}; for (const rel of list('Assets/_Project/Data/Characters/Outfits', '.asset')) { const o = rd(rel); outfitByGuid[guidOf(rel)] = { id: field(o, 'Id'), label: field(o, 'Label'), outfit: field(o, 'Outfit'), shirt: field(o, 'Shirt') }; }
  on = false; for (const line of w.split('\n')) { if (line === '  Outfits:') { on = true; continue; } if (on) { const m = /guid: ([0-9a-f]{32})/.exec(line); if (m && /^  - /.test(line)) starters.push(outfitByGuid[m[1]]); else on = false; } }
  return { bodies, refused, colourFields, starters, wardrobeBody: 'fisher' };
}

/* The cast outfits the editor bakes (CharacterOutfits.All): key, base preset and changes, parsed from the C# table. */
function castOutfits() {
  /* line comments are stripped first: a comment between two entries (Hubert's) would otherwise run one entry into the next */
  const src = rd('Assets/_Project/Code/Tools/Editor/RigBaking/CharacterOutfits.cs').replace(/\/\/[^\n]*/g, ''), out = {};
  const re = /new Outfit\(CharacterRigKit\.Rig10,\s*"([a-z0-9_]+)",\s*"[^"]*",\s*"([a-z0-9_]+)",\s*"[^"]*",\s*"[^"]*",([\s\S]*?)\)\s*,?\s*(?=new Outfit\(|\};)/g;
  let m; while ((m = re.exec(src))) { const changes = {}; const pr = /\("([a-zA-Z]+)",\s*"([a-z0-9_]+)"\)/g; let p; while ((p = pr.exec(m[3]))) changes[p[1]] = p[2]; out[m[1]] = { base: m[2], changes }; }
  return out;
}

/* CharacterBuildsBuilder.Presets and its CastMapping: the bodies a build may name, and the NPCs whose Build that builder owns. */
function buildsBuilder() {
  const src = rd('Assets/_Project/Code/App/Editor/CharacterBuildsBuilder.cs');
  const pBlock = /Presets =\s*\{([\s\S]*?)\};/.exec(src)[1], pairs = [...pBlock.matchAll(/\("([a-z0-9_]+)", "([A-Za-z]+)"\)/g)];
  const presets = pairs.map((x) => x[1]), stems = Object.fromEntries(pairs.map((x) => [x[1], x[2]]));
  const cBlock = /CastMapping =\s*\{([\s\S]*?)\n\s*\};/.exec(src)[1], mapped = [...cBlock.matchAll(/\("([A-Za-z]+)", "([a-z0-9_]+)",/g)].map((x) => ({ npcAsset: x[1], preset: x[2] }));
  return { presets, stems, mapped };
}

/* The ramp keys the game can resolve today, per axis (CharacterRamps10: Axes[].Ramps[].Key). */
function rampKeys() {
  const out = {}; let axis = null;
  for (const line of rd('Assets/_Project/Data/Characters/CharacterRamps10.asset').split('\n')) {
    const a = /^  - Axis: (\S+)/.exec(line); if (a) { axis = a[1]; out[axis] = new Set(); continue; }
    const k = /^      Key: (\S+)/.exec(line); if (k && axis) out[axis].add(k[1]);
  }
  return out;
}

module.exports = { REPO, rd, exists, list, guidOf, field, refGuid, COLOUR_FIELDS, visuals, builds, npcs, owners, contract, creator, castOutfits, buildsBuilder, rampKeys };
