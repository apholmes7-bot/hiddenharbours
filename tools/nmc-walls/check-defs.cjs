// NMC walls: does a derive-walls run reproduce the committed Defs to the bit? Reads the run's walls.json and compares
// each Def's text hash with the committed asset; lists every committed Def the run does not write, and the reverse.
//
//   node tools/nmc-walls/check-defs.cjs --out <the run's out dir>
// Exits 0 only when every Def matches and none is missing on either side.
'use strict';
const fs = require('fs'), path = require('path'), crypto = require('crypto');
const ROOT = path.resolve(__dirname, '../..');
const FOLDER = 'Assets/_Project/Data/Terrain/NineMileCreekWalls';
const arg = (k, d) => { const i = process.argv.indexOf(k); return i < 0 ? d : process.argv[i + 1]; };
const OUT = path.resolve(ROOT, arg('--out', 'artifacts/nmc-h3'));
const run = JSON.parse(fs.readFileSync(path.join(OUT, 'walls.json'), 'utf8'));
const sha = (b) => crypto.createHash('sha256').update(b).digest('hex');
const committed = new Set(fs.readdirSync(path.join(ROOT, FOLDER)).filter(n => n.endsWith('.asset')).map(n => `${FOLDER}/${n}`));
let same = 0;
const differ = [], missing = [];
for (const d of run.defs) {
  if (!committed.has(d.file)) { missing.push(d.file); continue; }
  committed.delete(d.file);
  if (sha(fs.readFileSync(path.join(ROOT, d.file))) === d.assetSha256) same++; else differ.push(d.id);
}
console.log(`${same} of ${run.defs.length} Defs match to the bit; ${differ.length} differ${differ.length ? ': ' + differ.join(' ') : ''}; ` +
  `${missing.length} not committed${missing.length ? ': ' + missing.join(' ') : ''}; ${committed.size} committed but not written${committed.size ? ': ' + [...committed].join(' ') : ''}`);
process.exit(differ.length || missing.length || committed.size ? 1 : 0);
