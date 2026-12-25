'use strict';
/* node lib/groundRun2.cjs <outDir> <i>/<n> <hours> <x0> <y0> <x1> <y1>   the ground of a window in blocks of 60 x 56 m, counted from (0, 0) so that no block lies across the seam. A block already there is
   kept (FORCE=1 draws it again); a block another process has begun is left to it, so start as many as there are processors. m stands for minus. */
const fs = require('fs'), G = require('./ground2.cjs'), png = require('../../new-scotland-1/lib/png.cjs'), [, , out, part, hours, ...w] = process.argv, [i, n] = part.split('/').map(Number), [x0, y0, x1, y1] = w.map(v => Number(v.replace('m', '-'))); fs.mkdirSync(out + '/lock', { recursive: true });
const all = []; for (let y = Math.floor(y0 / 56) * 56; y < y1; y += 56) for (let x = Math.floor(x0 / 60) * 60; x < x1; x += 60) all.push([x, y, x + 60, y + 56]);
const SHADES = process.env.SHADES ? process.env.SHADES.split(',').map(Number) : null;
for (const b of all.filter((_, k) => k % n === i).concat(all.filter((_, k) => k % n !== i))) { const t = Date.now(), name = G.nameOf(b), need = hours.split(',').filter(h => process.env.FORCE || !fs.existsSync(`${out}/${name}-${h}-0.png`)); if (!need.length) continue;
  const lock = `${out}/lock/${name}-${need.join('')}${process.env.RUN || ''}`; try { fs.mkdirSync(lock); } catch (e) { continue; } let sm = null;
  for (const h of need) { const f = h === 'winter' ? G.block(b, 'winter') : sm || (sm = G.block(b, 'summer')); for (const s of h === 'dusk' ? [0] : SHADES || [3, 0]) { const r = G.light(f, h, s), g = `${out}/${name}-${h}-${s}`; fs.writeFileSync(g + '.tmp', png.rgba(r.w, r.h, r.px, { opaque: 1, level: 1 })); fs.renameSync(g + '.tmp', g + '.png'); } } fs.rmdirSync(lock); console.log(name, need.join('+'), ((Date.now() - t) / 1000).toFixed(0) + 's'); }
