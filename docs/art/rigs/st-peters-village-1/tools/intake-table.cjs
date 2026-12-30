'use strict';
/* intake-table.cjs: prints the size table of the intake document from a bake's manifest.   node tools/intake-table.cjs <bake folder> */
const m = JSON.parse(require('fs').readFileSync(require('path').join(process.argv[2], 'manifest.json'), 'utf8')), f = (v) => v.map(x => +x.toFixed(2)).join(' to ');
const foot = (q) => Array.isArray(q.footprintMetres) ? q.footprintMetres.filter(z => !z.walk).filter(z => /house|wing/.test(z.id)).map(z => z.id + ' e ' + f(z.e) + ', n ' + f(z.n)).join('; ') : q.footprintMetres ? 'e ' + f(q.footprintMetres.e) + ', n ' + f(q.footprintMetres.n) : 'none';
const p = (l) => l && l.length ? l.map(a => '(' + a.metres.join(', ') + ')').join(' ') : '-';
console.log('| sheet | cell | foot point | blocks walking (m) | door | smoke | lanterns | MB |\n|---|---|---|---|---|---|---|---:|');
for (const q of m.sheets.filter(q => q.building)) console.log('| `' + q.name + '` | ' + q.cellW + ' x ' + q.cellH + ' | ' + q.pivot.join(', ') + ' | ' + foot(q) + ' | ' + p(q.anchors.doors) + ' | ' + p(q.anchors.smoke) + ' | ' + p(q.anchors.lamps) + ' | ' + (q.gpuBytes / 1048576).toFixed(1) + ' |');
console.log('\n| sheet | cell | facings | foot point | blocks walking (m) |\n|---|---|---:|---|---|'); for (const q of m.sheets.filter(q => !q.building)) console.log('| `' + q.name + '` | ' + q.cellW + ' x ' + q.cellH + ' | ' + q.facings + ' | ' + q.pivot.join(', ') + ' | ' + foot(q) + ' |');
