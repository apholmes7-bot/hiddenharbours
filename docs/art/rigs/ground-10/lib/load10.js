/* Hidden Harbours, ground pass 10: load the pass 9 kit (read only, from ../terrain/pass9) and this folder's rigs.

     const L = require('./lib/load10.js');  L.kit(['groundRig10.js'])   -> { 'file': sha256 }

   The kit's files are IIFEs that register on globalThis, in the order pass9/README.md gives. Nothing here edits them. */
'use strict';
const fs = require('fs'), path = require('path'), vm = require('vm'), crypto = require('crypto');

const HERE = path.join(__dirname, '..'), RIGS = path.join(HERE, '..'), PASS9 = path.join(RIGS, 'terrain', 'pass9');
const KIT = ['lib/pixelLanguage.js', 'lib/pxKit.js', 'lib/pxKit2.js', 'lib/weatherSky.js', 'lib/terrainLight4.js', 'lib/pxKit8.js', 'terrainLight5.js', 'terrainLight6.js'];
const done = {};
function run(file, name) {
  if (done[file]) return done[file];
  const src = fs.readFileSync(file);
  vm.runInThisContext(src.toString('utf8'), { filename: file });
  return (done[file] = { name, sha: crypto.createHash('sha256').update(src).digest('hex') });
}
function kit(own) {
  const out = {};
  for (const f of KIT) { const r = run(path.join(PASS9, f), f); out[r.name] = r.sha; }
  for (const f of own || []) { const r = run(path.join(HERE, f), f); out[r.name] = r.sha; }
  return out;
}
/* any other rig in docs/art/rigs, for scale figures and the road kit */
const rig = (rel) => run(path.join(RIGS, rel), rel).sha;

module.exports = { HERE, RIGS, PASS9, KIT, kit, rig };
