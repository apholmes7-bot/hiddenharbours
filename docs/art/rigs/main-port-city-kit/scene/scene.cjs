'use strict';
/* Every cell a plan asks for, drawn from its rig: node scene.cjs <plan> <cellDir> <i>/<n>  (the i-th share of n, so that n can run at once)
   node scene.cjs list <plan>  prints which module and rig each piece comes from. */
const fs = require('fs'), plans = require('./plan.cjs'), { write } = require('./cells.cjs');
const MODS = ['front', 'town', 'harbour', 'port', 'life', 'regionTown', 'regionBridge', 'regionCountry', 'regionRiver'].map(n => { let m; return { n, get: () => m || (m = require('./' + n + '.cjs')) }; });
const names = (P) => [...new Set([...P.sheets, ...P.items, ...P.water, ...P.sky].flatMap(i => i.eve ? [i.c, i.eve] : [i.c]))].sort();
const home = (n) => { const m = MODS.find(m => m.get().list().includes(n)); if (!m) throw new Error('no rig draws ' + n); return m; };
/* the shade levels as the compositor reads them: 255 full, 160 what comes through leaves or a rail */
function shade(c) { const s = c.shadow; if (!s) return c; const tree = /^[ty]_/.test(c.name), top = s.mask.reduce((a, b) => Math.max(a, b), 0); s.mask = s.mask.map(v => !v ? 0 : tree || (top === 3 && v < 2) ? 160 : 255); return c; }
if (require.main === module) { const [, , a, b, c] = process.argv;
  if (a === 'list') for (const n of names(plans[b])) console.log(n + '\t' + home(n).n);
  else { fs.mkdirSync(b, { recursive: true }); const [i, n] = c.split('/').map(Number), all = names(plans[a]).map(q => [q, home(q).n]).sort((p, q) => p[1] < q[1] ? -1 : p[1] > q[1] ? 1 : 0).filter((_, k) => k % n === i); const t = Date.now(); let k = 0;
    for (const [q, m] of all) { if (fs.existsSync(`${b}/${q}.json`) && !process.env.FORCE) continue; write(b, shade(home(q).get().make(q))); k++; } console.log(`cells ${c}: ${k} drawn, ${all.length - k} kept, ${((Date.now() - t) / 1000).toFixed(0)}s`); } }
module.exports = { names, home };
