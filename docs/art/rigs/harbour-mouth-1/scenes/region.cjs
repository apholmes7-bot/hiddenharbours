'use strict';
/* the whole region at one tenth, 3.2 px a metre, in two halves that join at x 0. node scenes/region.cjs west|east [outDir] */
const path = require('path'), P = require('../lib/png.cjs'), W = require('./world.cjs'), B = require('./boats.cjs'), L = require('../src/lines.cjs');
const half = process.argv[2] || 'west', OUT = process.argv[3] || path.join(__dirname, '../proofs'), box = half === 'west' ? [-950, -219, 0, 219] : [0, -219, 950, 219];
const more = m => { const put = (s, x, y) => { if (x > box[0] - 70 && x < box[2] + 70) m.put(s, x, y); }; put(B.ship('cargo_ship', 270), 640, -86); put(B.small('lobster', 270), 318, -128); put(B.small('cape', 90), -700, 20); put(B.small('lobster', 90), -520, -120); put(B.small('cape', 270), 180, -190); put(B.small('lobster', 270), 540, 64); put(B.ship('dory', 45), -574, 30); put(B.ship('dory', 90), 226, 22); put(B.ship('coastal_packet', 0), -277, 150);
  put(B.ship('dory', 180), -712, 150); };
const im = W.lay(box, { ppm: 3.2, more }); console.log(half, im.w, im.h, P.write(path.join(OUT, `region-${half}.png`), im));
