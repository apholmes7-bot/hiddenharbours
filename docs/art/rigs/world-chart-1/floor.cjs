'use strict';
/* floor.cjs: the floor of every new region as a small sixteen-bit picture, half a dot to the metre, all on one range so that two
   pictures can be laid side by side. node floor.cjs [ID ...] writes ground/<ID>.png and ground/floor.json. A plan, not a finished ground. */
const fs = require('fs'), path = require('path'), { grey16 } = require('./lib/sheet.cjs'), F = require('./lib/frame.cjs'), K = require('./lib/known.cjs'), B = require('./lib/bed.cjs');
const PPM = .5, RANGE = [-200, 20], DIR = path.join(__dirname, 'ground'), code = z => Math.max(0, Math.min(65535, Math.round((z - RANGE[0]) / (RANGE[1] - RANGE[0]) * 65535)));
const mine = () => F.list.filter(r => !K.has(r.id) && r.state !== 'other');
function bake(r) { const w = F.w(r) * PPM, h = F.h(r) * PPM, v = new Uint16Array(w * h); let lo = 1e9, hi = -1e9; for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const z = B.bed(r.rect[0] + (x + .5) / PPM, r.rect[3] - (y + .5) / PPM); v[y * w + x] = code(z); lo = Math.min(lo, z); hi = Math.max(hi, z); } fs.writeFileSync(path.join(DIR, r.id + '.png'), grey16(w, h, v)); return { id: r.id, name: r.name, rect: r.rect, texels: [w, h], lowest: +lo.toFixed(1), highest: +hi.toFixed(1) }; }
module.exports = { PPM, RANGE, DIR, mine };
if (require.main === module) { fs.mkdirSync(DIR, { recursive: true }); const only = process.argv.slice(2), rows = mine().filter(r => !only.length || only.includes(r.id)).map(bake); if (!only.length) fs.writeFileSync(path.join(DIR, 'floor.json'), JSON.stringify({ what: 'planned heights in metres about mean sea; row 0 is the north edge, a dot stands at its middle', perMetre: PPM, range: RANGE, regions: rows }, null, 1) + '\n'); console.log(rows.map(r => `${r.id} ${r.texels.join('x')} ${r.lowest}..${r.highest}`).join('\n')); }
