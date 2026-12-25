'use strict';
/* node scenes/scenes.cjs <n|all> [out.png] [x0 x1 y0 y1]    the key scenes, 800 x 448: the region as the lists have it at that hour, and what only that moment has (a boat under way, fog, fresh snow) */
const path = require('path'), St = require('../lib/stage.cjs'), P = require('../ground/places.cjs'), W = require('./world.cjs'), C = require('../lib/cells.cjs'), SEA = require('../lib/sea.cjs'), FX = {}, MORE = {};
/* a boat under way, with her wake */
const under = (s, b) => { const f = W.facts(b); s.put(SEA.wake({ L: f.L, B: f.beam, heading: b.head, speed: b.speed || .8 }), ...b.at, { flat: true, shadow: false }); s.put(C.get(b.c || `hull:${b.hull}:${b.head}:${b.scheme}:underway`), ...b.at); if (b.hand) s.put(C.get(b.hand[0]), b.at[0], b.at[1] - b.hand[1] * .643 + f.deck * .766, { key: b.at[1] - .02, lift: f.deck, shadow: false }); };
/* the boats that move in the pictures: they are in no list. The check asks for deep water under each */
const PASSING = { 1: [{ hull: 'lobster_inshore', scheme: 'harbour', head: 'NW', at: [20.4, -96.2], speed: .5 }], 2: [{ c: 'herring_b_s_run', head: 'S', at: [25.4, -313.4], speed: .6, hand: ['mi_boat_steer_s', -2.9] }] };
for (const n of [1, 2]) MORE[n] = (s) => { for (const b of PASSING[n]) under(s, b); };
const NOW = { 1: { t: 10, wx: 'day', season: 'summer' }, 2: { t: 11, wx: 'day', season: 'summer' }, 3: { t: 9.5, wx: 'day', season: 'spring' }, 4: { t: 6, wx: 'dawn', season: 'spring' }, 5: { t: 19.2, wx: 'dusk', season: 'summer' }, 6: { t: 14.8, wx: 'day', season: 'summer' }, 7: { t: 13, wx: 'day', season: 'summer' }, 8: { t: 9.4, wx: 'day', season: 'autumn' }, 9: { t: 8.4, wx: 'fog', season: 'autumn' }, 10: { t: 8.6, wx: 'day', season: 'winter' } };
FX[9] = (v) => SEA.fog(v, { steps: [.05, .26, .5, .7], thick: (X, Y) => -.02 + .034 * (Y - 31) });
function scene(n, box) { const q = P.scenes[n - 1], now = NOW[n], s = St.open(box || q.box, q.hour, { season: now.season, tide: q.tide }); W.all(s, now); if (MORE[n]) MORE[n](s, now); return s.finish(FX[n] && ((v) => FX[n](v, s))); }
module.exports = { scene, NOW, MORE, FX, PASSING };
if (require.main === module) { const [, , n, out, ...b] = process.argv; for (const k of n === 'all' ? Object.keys(NOW) : [n]) { const t = Date.now(), r = scene(+k, b.length === 4 ? b.map(Number) : null), f = out || path.join(__dirname, `scene-${String(k).padStart(2, '0')}-${P.scenes[k - 1].id.slice(13)}.png`); St.save(f, r); console.log(k, r.w, r.h, 'lamps ' + r.lamps, ((Date.now() - t) / 1000).toFixed(1) + ' s', f); } }
