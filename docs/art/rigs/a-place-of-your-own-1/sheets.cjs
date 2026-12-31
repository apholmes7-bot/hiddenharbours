'use strict';
/* sheets.cjs: draws the numbered sheets into review/.   node sheets.cjs [01 ...] */
const fs = require('fs'), path = require('path'), K = require('./lib/kit.cjs'), S = require('./lib/scene.cjs'), L = require('./lib/lot.cjs'), { SC } = S, OUT = path.join(__dirname, 'review');
const SHEETS = { '01-the-lot-over-time': () => { const z = 2, bar = 76, W = L.VIEW.w * 32 * z, PH = L.VIEW.h * 32 * z, sh = SC.sheet(W, 4 * (PH + bar), '#26302f'); L.MOMENTS.forEach((m, i) => { const v = L.draw(m), y = i * (PH + bar); SC.text(sh, (i + 1) + '  ' + m.title, 24, y + 18, '#f0e6c8', 8); SC.blit(sh, S.up(v, z), 0, y + bar); }); return sh; } };
if (require.main === module) { const want = process.argv.slice(2); fs.mkdirSync(OUT, { recursive: true }); for (const [n, f] of Object.entries(SHEETS)) if (!want.length || want.some(w => n.startsWith(w))) { const s = f(); if (s.w > 1600 || s.h > 4096) throw new Error(n + ' is too large'); fs.writeFileSync(path.join(OUT, n + '.png'), K.H.png(s.w, s.h, s.rgba)); console.log(n, s.w + 'x' + s.h); } }
module.exports = { SHEETS };
