'use strict';
/* node lib/stages.cjs <outDir>   the slip through the year, one scene file for each stage: the keel in winter, ribs in spring, half her plates in summer, paint in autumn, launch day; and she herself afloat at the fitting-out berth.
   STAGES() gives the same to lib/lists.cjs, which writes down what each stage takes away and sets down */
const fs = require('fs'), S = require('./scene.cjs'), K = require('./keyscenes.cjs');
const own = /^(n2_(plate_hung|staging_a|shores|p_painter|leaves))/, swap = (to, no) => S.items.filter(i => !(no && no.test(i.c))).map(i => i.c === 'n2_ship_2' ? Object.assign({}, i, { c: to }) : i);
const STAGES = () => ({ keel: { when: 'winter', items: swap('n2_slip_keel', own) }, spring: { when: 'spring', items: swap('n2_ship_1') }, summer: { when: 'summer', items: S.items }, autumn: { when: 'autumn', items: K.build('01-slip-autumn').items },
  launch: { when: 'one day in autumn, on the big tide', items: K.build('02-launch-day').items.filter(i => !(i.y < -60 && /^n2_(staging|shores|plate_hung|forge|p_riveters|p_platers|rivet|yard_trolley|steel)/.test(i.c))) },
  afloat: { when: 'after the launch, until she sails: at the fitting-out berth, and the keel of the next one on the slip', items: swap('n2_slip_keel', /^(container_w$|n2_(plate_hung|staging_a|shores))/).concat([{ c: 'n2_ship_afloat', x: 250, y: -10.4, X: 730, Y: 290.4 }]) } });
module.exports = { STAGES };
if (require.main === module) { const out = process.argv[2]; fs.mkdirSync(out, { recursive: true }); for (const [n, q] of Object.entries(STAGES())) fs.writeFileSync(`${out}/${n}.json`, JSON.stringify({ items: q.items, lines: S.lines })); }
