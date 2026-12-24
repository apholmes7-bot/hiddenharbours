'use strict';
/* Every page with its made-up records, for the pictures and for the check. */
const fs = require('fs'), path = require('path'), K = require('./notebook2.js');
const D = JSON.parse(fs.readFileSync(path.join(__dirname, 'data', 'samples.json'), 'utf8'));
const SIZES = [[16, 6], [17, 12], [26, 13], [26, 17], [31, 20], [40, 22]];       /* smallest, desktop, phone, 2560 x 1440, the closest view, largest */
const PHONE = [26, 13], isPhone = (C, L) => C === PHONE[0] && L === PHONE[1];
const taken = K.BOOK.animals.filter((a) => a.chapter !== 'seen'), seen = K.BOOK.animals.filter((a) => a.chapter === 'seen');
const GATE = ['fish.atlantic_cod', 'fish.soft_shell_clam', 'wildlife.grey_seal'];
const MAX = { 'fish.atlantic_cod': 12, 'fish.winter_flounder': 2, 'fish.haddock': 6, 'fish.mackerel': 1.5, 'fish.pollock': 9, 'fish.striped_bass': 25, 'fish.atlantic_herring': 0.5, 'fish.rainbow_smelt': 0.1, 'fish.atlantic_tomcod': 0.3, 'fish.cunner': 0.6, 'fish.soft_shell_clam': 0.2, 'fish.northern_quahog': 0.3, 'fish.atlantic_surf_clam': 0.5, 'fish.blue_mussel': 0.05, 'fish.american_oyster': 0.15, 'fish.sea_scallop': 0.3, 'fish.lobster': 4, 'fish.rock_crab': 0.4, 'fish.green_crab': 0.1 };
const worst = (a) => Object.assign({}, D.worst, { kg: MAX[a.id] });
const COUNTS = [999, 12, 3, 48, 7];
const entries = (list) => list.map((a, i) => ({ id: a.id, count: COUNTS[i % 5] }));
const photos = (n) => Array.from({ length: n }, (_, i) => D.photos[i % D.photos.length]);
const o = (C, L, more) => Object.assign({ touch: isPhone(C, L) }, more);
const P = {
  gate: (C, L) => K.single(C, L) ? [K.animalPage(GATE.slice(0, 2), GATE.slice(0, 2).map((i) => D.caught[i]), C, L, o(C, L)), K.animalPage([GATE[2], 'wildlife.harbour_porpoise'], [D.caught[GATE[2]], { pictures: 1, day: 9, clock: '05:50', place: 'St Peters' }], C, L, o(C, L))] : GATE.map((id) => K.animalPage(id, D.caught[id], C, L, o(C, L))),
  today: (C, L) => K.single(C, L) ? [K.animalPage(GATE.slice(0, 2), GATE.slice(0, 2).map((i) => ({ count: D.caught[i].count, kg: D.caught[i].kg })), C, L, o(C, L))] : GATE.slice(0, 2).map((i) => K.animalPage(i, { count: D.caught[i].count, kg: D.caught[i].kg }, C, L, o(C, L))),   /* what is saved today: no day, no place */
  animals: (C, L) => { const out = []; for (const g of [taken, seen]) for (let i = 0; i < g.length; i += K.single(C, L) ? 2 : 1) { const two = K.single(C, L) ? g.slice(i, i + 2) : [g[i]]; out.push(K.animalPage(two.map((a) => a.id), two.map(worst), C, L, o(C, L, { pageNo: 98 }))); } return out; },
  index: (C, L) => K.indexPages(entries(taken), C, L, o(C, L)),
  seen: (C, L) => K.indexPages(entries(seen), C, L, o(C, L)),
  unmet: (C, L) => [K.unmetPage(C, L, o(C, L))],
  tide: (C, L) => K.tidePages(D.tide, C, L, o(C, L)),
  tideWorst: (C, L) => K.tidePages(Object.assign({}, D.tide, { day: 999, hour: 23.9 }), C, L, o(C, L)),
  albumLarge: (C, L) => K.albumPages(photos(2), 'large', C, L, o(C, L)),
  albumSmall: (C, L) => K.albumPages(photos(8), 'small', C, L, o(C, L)),
  forty: (C, L) => K.albumPages(photos(40), 'small', C, L, o(C, L)),
  howto: (C, L) => K.howtoPages(K.HOWTO.map((h) => h.key), C, L, o(C, L)),
  nothing: (C, L) => [K.indexPages([], C, L, o(C, L))[0], K.albumPages([], 'small', C, L, o(C, L))[0]],
  map: (C, L) => [K.mapPage(C, L, o(C, L))],
};
const tabs = (C, L) => ['fold', 'top', 'both'].flatMap((s) => ['TASKS', 'CATCH', 'NOTES'].map((t) => K.animalPage(GATE[0], D.caught[GATE[0]], C, L, o(C, L, { tabStyle: s, tab: t }))));
module.exports = { K, D, P, SIZES, PHONE, isPhone, tabs, GATE };