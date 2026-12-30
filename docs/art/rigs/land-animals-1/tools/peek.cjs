'use strict';
/* A quick look:  node tools/peek.cjs <animal> <anim[:frame],...|all> <scale> <out.png> [light|snow|night]   rows = headings, columns = frames; 'wide' turns that round */
const { A, L } = require('./load.cjs'), [, , who, what, k, out, bg] = process.argv, R = who === 'hareW' ? globalThis.SnowshoeHareWinterIso : A[who];

const cols = []; for (const w of (what === 'all' ? R.AORDER : what.split(','))) { const [a, f] = w.split(':'); if (f != null) cols.push([a, +f]); else for (let i = 0; i < R.ANIMS[a].n; i++) cols.push([a, i]); }
const Y0 = Math.round(R.H * 0.2), CH = Math.round(R.H * 0.72), X0 = Math.round(R.W * 0.14), CW = Math.round(R.W * 0.74), trans = process.argv.includes('wide');
const im = L.img((trans ? 8 : cols.length) * CW, (trans ? cols.length : 8) * CH, { snow: [226, 232, 238], night: [40, 48, 60], sea: [58, 96, 104] }[bg] || [122, 140, 82]);
for (let d = 0; d < 8; d++) cols.forEach(([a, f], c) => { const src = R.render(d, { anim: a, frame: f }), cell = L.img(CW, CH); for (let y = 0; y < CH; y++) for (let x = 0; x < CW; x++) for (let k = 0; k < 4; k++) cell.rgba[(y * CW + x) * 4 + k] = src[((y + Y0) * R.W + x + X0) * 4 + k]; L.blit(im, cell, (trans ? d : c) * CW, (trans ? c : d) * CH); });
L.save(out, +k > 1 ? L.up(im, +k) : im);
