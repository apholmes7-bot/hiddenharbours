'use strict';
/* bake.cjs: the kit end to end, in order, from outfits.json and the live rig.
     node docs/art/rigs/villager-outfits-kit/bake.cjs
   1. data.cjs                  the CharacterBuildDef assets, their identity fixtures, the NpcDef.Build rewires
   2. audit.cjs                 docs/art/villager-outfit-audit.md, review/audit.json, owed/CharacterOutfits.entries.cs.txt
   3. review/contact-sheet.cjs  review/contact-sheet.png, review/before-after.png
   4. sources.json              the sha256 of every input (rig files, outfits.json, the kit's code) and every output, so a
                                reader can tell whether the committed outputs came from the committed inputs
   Then run checks/check-outfits.cjs. Built-ins only (Node 18+); no network, no Unity. */
const fs = require('fs'), path = require('path'), { spawnSync } = require('child_process');
const RIG = require('./lib/rig.cjs');

const KIT = __dirname, rel = (abs) => path.relative(RIG.REPO, abs).split(path.sep).join('/');
function run(script) {
  const r = spawnSync(process.execPath, [path.join(KIT, script)], { encoding: 'utf8' });
  process.stdout.write(r.stdout.split('\n').filter((l) => l && !/^WROTE /.test(l)).map((l) => '  ' + l + '\n').join(''));
  if (r.status !== 0) { process.stderr.write(r.stderr); throw new Error(script + ' failed'); }
}
console.log('bake: data'); run('data.cjs');
console.log('bake: audit'); run('audit.cjs');
console.log('bake: contact sheet'); run('review/contact-sheet.cjs');

const walk = (dir) => fs.readdirSync(dir, { withFileTypes: true }).flatMap((e) => e.isDirectory() ? walk(path.join(dir, e.name)) : [path.join(dir, e.name)]);
const sha = (abs) => RIG.sha256(fs.readFileSync(abs));
const inputs = RIG.RIG_FILES.map((r) => path.join(RIG.REPO, r)).concat(walk(KIT).filter((f) => /\.(cjs|json)$/.test(f) && !/review[\\/]audit\.json$|sources\.json$/.test(f))).sort();
const { plan } = require('./data.cjs');
const outputs = [path.join(RIG.REPO, 'docs/art/villager-outfit-audit.md'), path.join(KIT, 'review/audit.json'), path.join(KIT, 'owed/CharacterOutfits.entries.cs.txt'),
  path.join(KIT, 'review/contact-sheet.png'), path.join(KIT, 'review/before-after.png')].concat(plan().files.map((f) => path.join(RIG.REPO, f.rel))).sort();
const doc = { schema: 'villager-outfits-sources@1', rig: { files: RIG.RIG_FILES, sha256: RIG.LIVE_RIG_SHA256 },
  inputs: Object.fromEntries(inputs.map((f) => [rel(f), sha(f)])), outputs: Object.fromEntries(outputs.map((f) => [rel(f), sha(f)])) };
fs.writeFileSync(path.join(KIT, 'sources.json'), JSON.stringify(doc, null, 2) + '\n');
console.log('bake: sources.json (' + inputs.length + ' inputs, ' + outputs.length + ' outputs)');
