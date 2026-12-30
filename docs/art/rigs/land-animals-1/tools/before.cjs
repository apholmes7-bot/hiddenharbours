'use strict';
/* How the animals looked before the second pass (main at 2560410f), as data: a few states of each, so that the proofs can lay old beside new
   and run.js --prove can show that each new check catches the old drawing.  checks/before.json was recorded once; nothing writes it again.
   before() -> { fox, silver, hare, hareW, raccoon, beaver, coyote: { W, H, pivot, AORDER, ANIMS, render }, props: { name: { w, h, pivot, rgba } } } */
const fs = require('fs'), path = require('path'), zlib = require('zlib'), F = path.join(__dirname, '..', 'checks', 'before.json');
const unpack = (s) => new Uint8ClampedArray(zlib.inflateSync(Buffer.from(s, 'base64')));
function before() {
  const J = JSON.parse(fs.readFileSync(F, 'utf8')), out = { props: {} };
  for (const [k, a] of Object.entries(J.animals)) { const D = unpack(a.px), size = a.W * a.H * 4, at = {}; let n = 0; const AN = {}; for (const [s, c] of a.states) { at[s] = n; n += c * 8; AN[s] = { n: c }; }
    out[k] = { W: a.W, H: a.H, pivot: a.pivot, AORDER: a.states.map(s => s[0]), ANIMS: AN, render: (d, o) => { const i = at[o.anim] + (o.frame || 0) * 8 + d, p = D.slice(i * size, (i + 1) * size); p.eyes = []; p.back = -1; return p; } }; }
  for (const [n, p] of Object.entries(J.props)) out.props[n] = { w: p.w, h: p.h, pivot: p.pivot, rgba: unpack(p.px) };
  return out;
}
module.exports = { before };
