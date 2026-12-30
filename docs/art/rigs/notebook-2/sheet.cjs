'use strict';
/* Pictures for the eye: books side by side on a dark ground, each with its name, once at 1x and once with every pixel four times. */
const K = require('./notebook2.js'), PX = K.PX, GROUND = '#2b3742', PALE = '#d9d3c2';
function crop(B) { const r = PX.bounds(B.img), o = PX.image(r[2], r[3]); PX.put(o, B.img, 0, 0, 1, r); return o; }
function sheet(items, k, maxW) {
  const gap = 10, pics = items.map((q) => ({ name: q[0], img: q[1].leaves ? crop(q[1]) : q[1] })), rows = [[]]; let x = gap;
  for (const p of pics) { const w = Math.max(p.img.w * k, p.name.length * 5 * k); if (x + w + gap > maxW && rows[rows.length - 1].length) { rows.push([]); x = gap; } rows[rows.length - 1].push(Object.assign(p, { x, W: w })); x += w + gap; }
  let y = gap; for (const r of rows) { r.y = y; r.h = Math.max(...r.map((p) => p.img.h * k)); y += r.h + 10 * k + gap; }
  const W = Math.max(...rows.map((r) => { const l = r[r.length - 1]; return l.x + l.W + gap; })), out = PX.image(W, y), c = PX.context(out); c.fillStyle = GROUND; c.fillRect(0, 0, W, y);
  for (const r of rows) for (const p of r) { K.N.text(c, p.name, p.x, r.y, k, PALE); PX.put(out, p.img, p.x, r.y + 10 * k, k); }
  return out;
}
module.exports = { sheet, crop };