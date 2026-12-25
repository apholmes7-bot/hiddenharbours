'use strict';
/* node lib/stages.cjs <outDir>   the slip through the year, one scene file for each stage: the keel in winter, ribs in spring, half her plates in summer, paint in autumn, launch day; and she herself afloat at the fitting-out berth */
const fs = require('fs'), S = require('./scene.cjs'), K = require('./keyscenes.cjs'), out = process.argv[2]; fs.mkdirSync(out, { recursive: true });
const own = /^(n2_(plate_hung|staging_a|shores|p_painter|leaves))/, swap = (to, no) => S.items.filter(i => !(no && no.test(i.c))).map(i => i.c === 'n2_ship_2' ? Object.assign({}, i, { c: to }) : i);
const L = { keel: swap('n2_slip_keel', own), spring: swap('n2_ship_1'), summer: S.items, autumn: K.build('01-slip-autumn').items, launch: K.build('02-launch-day').items.filter(i => !(i.y < -60 && /^n2_(staging|shores|plate_hung|forge|p_riveters|p_platers|rivet|yard_trolley|steel)/.test(i.c))) };
L.afloat = S.items.filter(i => i.c !== 'container_w').concat([{ c: 'n2_ship_afloat', x: 250, y: -10.4, X: 730, Y: 290.4 }]);
for (const [n, items] of Object.entries(L)) fs.writeFileSync(`${out}/${n}.json`, JSON.stringify({ items, lines: S.lines }));
