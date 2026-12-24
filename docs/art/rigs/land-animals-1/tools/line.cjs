'use strict';
/* node tools/line.cjs <scale> <out> [bg] : every animal's first frame, all headings, one row each */
const { A, L } = require('./load.cjs'), [, , k, out, bg, black] = process.argv, K = Object.keys(A), im = L.img(8 * 50, K.length * 44, { snow: [226, 232, 238], night: [40, 48, 60] }[bg] || [122, 140, 82]);
K.forEach((w, r) => { const R = A[w]; for (let d = 0; d < 8; d++) { const px = R.render(d, { anim: 'stand', frame: 0 }); if (black) for (let i = 0; i < px.length; i += 4) px[i] = px[i + 1] = px[i + 2] = 10; const cell = L.img(50, 44); for (let y = 0; y < 44; y++) for (let x = 0; x < 50; x++) { const X = x + R.pivot.x - 25, Y = y + R.pivot.y - 32; if (X < 0 || Y < 0 || X >= R.W || Y >= R.H) continue; for (let c = 0; c < 4; c++) cell.rgba[(y * 50 + x) * 4 + c] = px[(Y * R.W + X) * 4 + c]; } L.blit(im, cell, d * 50, r * 44); } });
L.save(out, L.up(im, +k));
