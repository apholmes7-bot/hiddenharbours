'use strict';
/* stages.cjs: the six stages laid out: floor, planks to the walk, the rail along the head, and the gear of each crew. The sheds stand on their lots (buildings/stages.cjs, stage_1 to stage_6).
   Fish is put away from nine to half past twelve, spring to autumn. On the packet's day five of the six crews stop at twenty to ten. Before and after that the boards are washed, the tubs turned over and only the heavy things left out.
   Free on every head: the two places at the table, the place at the gap in the rail, and a way from the walk down the east side to the ladder.
   x and y below are metres from the stage's own middle: its shed's front is at y 0, the edge of the head at y -2.6. */
const P = require('../ground/places.cjs'), { STAGE, BROW } = require('../buildings/stages.cjs'), Z = 3.3, list = [], r2 = (v) => +v.toFixed(3);
const HOME = Object.fromEntries(P.stages.map(s => [s.id.slice(10), [s.head[0], r2(s.head[1] + 2.6)]]));
const WORK = { t: [[9, 12.5]], season: '!winter', wx: '!storm' }, AFTER = { t: [[0, 9], [12.5, 24]], season: '!winter' }, GALE = { t: [[9, 12.5]], season: '!winter', wx: 'storm' }, WINTER = { season: 'winter' }, OPEN = { season: '!winter' };
/* what each crew keeps where: [piece, x, y, when] */
const GEAR = {
  /* the old crew: a bit of everything, nothing far from the hand */
  1: [['liver_butt', 2.42, 1.6, OPEN], ['line_tubs', -3.15, -.45, OPEN], ['killick', -3.3, -1.75, OPEN], ['water_tub', -3.1, -1.05, WORK], ['fish_prong', -1.95, -.14, WORK], ['tubs_washed', -.2, -.5, AFTER], ['tubs_washed', -.2, -.5, WINTER]],
  /* the biggest crew: salt tub by the door, a barrow loading for the flake */
  2: [['liver_butt', 2.42, 1.6, OPEN], ['water_tub', -3.3, -1.45, WORK], ['salt_tub', -3.2, -.42, WORK], ['hand_barrow_full', 1.5, -2.16, WORK], ['hand_barrow', 1.5, -2.16, AFTER], ['tubs_washed', -3.1, -.5, AFTER], ['tubs_washed', -3.1, -.5, WINTER], ['killick', -.1, -.55, AFTER]],
  /* the tidy one: every tub in a row */
  3: [['water_tub', -3.25, -.5, WORK], ['rope_coil', -3.35, -1.72, OPEN], ['tubs_washed', -3.2, -.4, AFTER], ['tubs_washed', -3.2, -.4, WINTER], ['liver_butt', 2.42, .9, OPEN]],
  /* salt: the pile at the corner of the lean-to, the salter's tub by the side door */
  4: [['salt_pile', -2.95, -1.0, OPEN], ['salt_tub', 2.42, 3.3, { t: [[9, 14]], season: '!winter', wx: '!storm' }], ['tubs_washed', 2.3, 1.2, AFTER], ['tubs_washed', 2.3, 1.2, WINTER], ['water_tub', 2.3, .75, WORK], ['fish_prong', -3.75, -2.2, WORK]],
  /* trawl lines and an extra killick */
  5: [['line_tubs', -3.2, -1.35, OPEN], ['water_tub', 2.3, .7, WORK], ['fish_prong', -1.32, -.12, WORK], ['killick', -.2, -1.3, AFTER], ['tubs_washed', -3.2, -.5, AFTER], ['tubs_washed', -3.2, -.5, WINTER], ['liver_butt', 2.42, 2.0, OPEN]],
  /* the corner: room beside the narrow shed for a rail of oilskins and the barrow */
  6: [['oilskins_rail', 2.1, 1.75, OPEN], ['hand_barrow', -2.6, -.75, AFTER], ['hand_barrow_full', -2.6, -.95, WORK], ['water_tub', 1.75, .55, WORK], ['tubs_washed', 1.7, .7, AFTER], ['tubs_washed', 1.7, .7, WINTER], ['rope_coil', -3.35, -1.72, OPEN]] };
/* the header's tub: behind the table where the way to the ladder runs in front of it, in front of it elsewhere */
const HEADS = { 1: [2.08, .1], 2: [2.08, .3], 3: [1.35, -2.02], 4: [2.08, .08], 5: [1.7, -2.02], 6: [1.2, -2.04] };
for (const n of [1, 2, 3, 4, 5, 6]) { const [X, Y] = HOME[n], put = (c, x, y, w = {}, q) => list.push(Object.assign({ c, x: r2(X + x), y: r2(Y + y), z: Z }, w, q ? { q } : {}));
  /* in winter not a `floor`: snow on the rock under the poles is not snow on the boards, and the trodden way would show the cliff through it */ const deck = { deck: true, z0: Z, key: r2(Y + 4.2 + .02), shadow: false };
  put('stage_deck_' + n, 0, -2.6, OPEN, Object.assign({ floor: true }, deck)); put('stage_deck_' + n, 0, -2.6, WINTER, deck);
  /* the corner stage's planks leave from behind its shed, straight to the stair; the others go up from the open side */ put('stage_brow_' + n, n === 6 ? -2.1 : 2.75, 4.2, {}, { deck: true, key: r2(Y + 4.2 + BROW[n].long + .01), shadow: false });
  put('stage_rail_' + n, 0, -2.6, {}, { key: r2(Y - 2.6), shadow: false });
  for (const [c, x, y, w] of [['split_table_busy', 2, -1.3, WORK], ['split_table', 2, -1.3, AFTER], ['split_table', 2, -1.3, WINTER], ['fish_heap', -.36, -1.45, WORK], ['header_tub', ...HEADS[n], WORK], ...GEAR[n]]) { /* on the packet's day all but the third crew are done by twenty to ten, and down at the wharf */ const early = n !== 3 && w.t === WORK.t && w.wx === '!storm'; put(c, x, y, early ? Object.assign({}, w, { when: '!packet' }) : w); if (early) put(c, x, y, Object.assign({}, w, { t: [[9, 9.6]], when: 'packet' })); if (n !== 3 && w === AFTER) put(c, x, y, Object.assign({}, WORK, { t: [[9.6, 12.5]], when: 'packet' })); /* in a gale the forenoon is as bare as the evening */ if (w === AFTER) put(c, x, y, GALE); } }
/* the child who cuts out tongues, on the rock behind the second stage */
list.push({ c: 'tongue_box', x: r2(HOME[2][0] + 3.98), y: r2(HOME[2][1] + 4.42), z: 3.4, t: [[9.5, 11.5]], season: 'summer', wx: '!storm' });
module.exports = { list, HOME, STAGE };
