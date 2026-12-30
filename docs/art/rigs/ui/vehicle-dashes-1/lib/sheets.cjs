'use strict'
// The pictures that show dashes side by side: the contact sheets and the three windows.
const fs = require('node:fs'), path = require('node:path'), P = require('./px.cjs'), { Cv } = P
module.exports = (ROOT, D, all) => {
  const read = f => P.unpng(fs.readFileSync(path.join(ROOT, f))), save = (f, c, n = 1) => fs.writeFileSync(path.join(ROOT, 'review', f), P.png(c, n))
  const dash = (d, row) => read(`review/${d.id.split('.')[1]}_states_1x.png`).cut(8, 8 + row * 152, d.size[0], 144)
  const cars = Object.fromEntries(all.map(n => [n, require('../defs/' + n + '.cjs').vehicles.at(-1)]))
  for (const night of [false, true]) {
    const H = 208, W = 1280 + 340, c = new Cv(W, D.length * H); c.rect(0, 0, W, c.h, P.hex(night ? '#2f6079' : '#b1a891'))
    D.forEach((d, i) => { const n = d.id.split('.')[1], s = read(`page/vehicles/${cars[n]}${night ? '_night' : ''}.png`), w = s.w / 8, v = s.cut(3 * w, 0, w, s.h)
      c.rect(0, i * H, W, 1, P.hex(night ? '#1e3a4c' : '#978e79')); c.blit(v, 170 - (w >> 1), i * H + ((H - s.h) >> 1)); c.blit(dash(d, night ? 2 : 0), 330, i * H + 34) })
    save(`contact_${night ? 'night' : 'day'}_1x.png`, c)
  }
  // the panels that only some of a dash's vehicles carry, by day and with every lamp lit at night
  { const rows = []; for (const d of D) for (const s of d.stack.filter(s => s.vehicles)) { const f = JSON.parse(fs.readFileSync(path.join(ROOT, 'pieces', s.piece.split('.')[1] + '.json'))); rows.push(f) }
    const c = new Cv(420, rows.length * 66 + 8); c.rect(0, 0, c.w, c.h, P.hex('#b1a891'))
    rows.forEach((f, i) => { const b = read(f.body.sheet), l = read(f.parts[0].sheet); [0, 1].forEach(st => { const x = 8 + st * 206, y = 8 + i * 66; c.blit(b, x, y, st * f.size[0], 0, ...f.size); if (st) for (const q of f.parts[0].lamps) c.blit(l, x + q.at[0], y + q.at[1], q.frame * 21, 0, 21, 17) }) })
    save('panels_1x.png', c); save('panels_4x.png', c, 4) }
  // Which machine is it, with the colour taken away?
  { const g = v => { const y = Math.round(.299 * (v >> 16) + .587 * (v >> 8 & 255) + .114 * (v & 255)); return y << 16 | y << 8 | y }, cols = 3, W = 656, c = new Cv(cols * W, Math.ceil(D.length / cols) * 160); c.rect(0, 0, c.w, c.h, 0x9a9a9a)
    D.forEach((d, i) => { const s = dash(d, 0).cut(0, 0, Math.min(640, d.size[0]), 144); for (let k = 0; k < s.p.length; k++) if (s.p[k] >= 0) s.p[k] = g(s.p[k]); c.blit(s, (i % cols) * W + 8, Math.floor(i / cols) * 160 + 8) }); save('grey_driver_half_1x.png', c) }
}
