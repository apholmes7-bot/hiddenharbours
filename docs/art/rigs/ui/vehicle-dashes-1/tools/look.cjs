'use strict'
// node tools/look.cjs OUT.png SCALE name[:state[:steer[:speed]]] ... : a quick picture, not part of the bake.
const fs = require('node:fs'), P = require('../lib/px.cjs'), { make } = require('../lib/make.cjs'), { compose } = require('../lib/compose.cjs')
const [out, n, ...list] = process.argv.slice(2), made = {}
const rows = list.map(a => { const [name, st = 'day', steer = 0, sp = .6] = a.split(':'); const m = made[name] ??= make(require('../defs/' + name + '.cjs')); return compose(m, { state: st, steer: +steer, speed: sp * m.scale, lamps: st === 'night' ? 'all' : ['brake'], values: { hour: .3, distance: .4, 'fork.height': .4, 'fork.load': .5, 'track.left': .5, 'track.right': .7, 'trailer.swing': .6 } }) })
const W = Math.max(...rows.map(r => r.w)), c = new P.Cv(W, rows.length * 152); c.rect(0, 0, W, c.h, P.hex('#6f8a5e'))
rows.forEach((r, i) => c.blit(r, 0, i * 152 + 8)); fs.writeFileSync(out, P.png(c, +n))
