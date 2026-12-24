'use strict'
// Pieces every dash can use. The two pedals are for the phone only.
const P = require('../lib/px.cjs'), H = require('../lib/parts.cjs'), W = 60, HT = 104
// Three frames: up, half, down. The pad drops and shortens as it goes away from the foot.
function pedal(c, i, tall) {
  c.cls('switch'); const y = tall ? 8 + i * 5 : 30 + i * 5, h = tall ? 78 - i * 7 : 46 - i * 5, x = tall ? 13 : 4, w = tall ? 34 : 52
  H.tube(c, [[30, 0], [30, y + 14]], 9, 'iron', 0)
  c.form(P.poly([[x + 3, y], [x + w - 3, y], [x + w, y + h], [x, y + h]]), 'rubber', 3, { t: [[2, 2]], b: 3, l: 2, r: 2 })
  const n = tall ? 5 : 3; for (let k = 0; k < n; k++) { const q = P.rd(y + 8 + k * (h - 14) / (n - .4)); c.rect(x + 7, q, w - 14, 4, c.m('rubber', 1)); c.rect(x + 7, q + 4, w - 14, 1, c.m('rubber', 5)) }
}
module.exports = { size: [W, HT], pedal }
