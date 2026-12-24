'use strict'
// node tools/phone.cjs NAME ...: the phone's own pixels (three to a page pixel), the dash at one art
// pixel to one page pixel beside three art pixels to two, the boats' artist's proposal.
const fs = require('node:fs'), path = require('node:path'), P = require('../lib/px.cjs'), M = require('../lib/make.cjs'), { compose } = require('../lib/compose.cjs')
for (const n of process.argv.slice(2)) { const m = M.make(require('../defs/' + n + '.cjs')), d = m.d, a = compose(m, { speed: m.scale * .5, lamps: ['brake'], vehicle: m.cars[0].id }), out = new P.Cv(2532, 2 * 330 + 12); out.rect(0, 0, 2532, out.h, P.hex('#b1a891')); out.rect(0, 330, 2532, 12, P.hex('#f3f4ec'))
  const lay = (k, y, x0, rows) => { for (let v = 0; v < rows * k; v++) for (let u = 0; u < 2532; u++) { const sx = Math.floor((u - x0) / k), c = a.get(sx, Math.floor(v / k)); if (c >= 0) out.set(u, y + v, c) } }
  lay(3, 330 - 312, d.kind === 'pod' ? (2532 - d.w * 3) >> 1 : -d.phoneX * 3, 104); lay(2, out.h - 288, d.kind === 'pod' ? (2532 - d.w * 2) >> 1 : 0, 144)
  fs.writeFileSync(path.join(__dirname, '../review', `window_${n}_phone_scales.png`), P.png(out)) }
