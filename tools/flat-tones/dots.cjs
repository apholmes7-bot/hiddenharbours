'use strict';
/* Counts the marks the 12-05 ruling forbids on a sheet: an opaque pixel unlike all eight neighbours (iso8) and a 2x2
   checker cell (two colours on the diagonals). node tools/flat-tones/dots.cjs a.png [b.png ...] */
const fs = require('fs'), PNG = require('./png.cjs');
function count(file) {
  const im = PNG.decode(fs.readFileSync(file)), W = im.w, H = im.h, p = im.rgba;
  const op = (x, y) => x >= 0 && y >= 0 && x < W && y < H && p[(y * W + x) * 4 + 3] >= 128;
  const eq = (a, b) => p[a] === p[b] && p[a + 1] === p[b + 1] && p[a + 2] === p[b + 2];
  let iso = 0, chk = 0, opaque = 0;
  for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) {
    if (!op(x, y)) continue; opaque++; const i = (y * W + x) * 4; let alone = true, any = false;
    for (let dy = -1; dy <= 1 && alone; dy++) for (let dx = -1; dx <= 1; dx++) {
      if (!dx && !dy) continue; if (!op(x + dx, y + dy)) continue; any = true;
      if (eq(i, ((y + dy) * W + x + dx) * 4)) { alone = false; break; }
    }
    if (alone && any) iso++;
    if (op(x + 1, y) && op(x, y + 1) && op(x + 1, y + 1)) {
      const a = i, b = (y * W + x + 1) * 4, c = ((y + 1) * W + x) * 4, d = ((y + 1) * W + x + 1) * 4;
      if (eq(a, d) && eq(b, c) && !eq(a, b)) chk++;
    }
  }
  return { iso, chk, opaque };
}
for (const f of process.argv.slice(2)) { const r = count(f); console.log(`${f.split(/[\\/]/).pop()}\tiso8 ${r.iso}\tchk ${r.chk}\topaque ${r.opaque}`); }
module.exports = { count };
