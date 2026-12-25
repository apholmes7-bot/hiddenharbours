'use strict';
/* node scenes/scenes.cjs <n|all> [out.png]    the ten key scenes, 800 x 448: the region as the lists have it at that hour, and what only that moment has (a boat under way, spray, rain, fog) */
const path = require('path'), St = require('../lib/stage.cjs'), P = require('../ground/places.cjs'), W = require('./world.cjs'), C = require('../lib/cells.cjs'), SEA = require('../lib/sea.cjs'), FX = {}, MORE = {};
/* a boat under way, with her wake. dy: a sea under her, whole pixels */
const under = (s, b, dy) => { const f = C.H().facts(b.kind); s.put(SEA.wake({ L: f.L, B: f.beam, heading: b.head, speed: b.speed || .8 }), ...b.at, { flat: true, shadow: false }); s.put(C.get(b.row ? `row:${b.head}:${b.scheme}` : `hull:${b.kind}:${b.head}:${b.scheme}:underway`), ...b.at, { dy: dy || 0 }); };
/* the boats that move in the pictures: they are in no list. The check asks for deep water under each */
const OWN = { kind: 'cape_islander', scheme: 'salt-cod' }, PASSING = { 1: [Object.assign({ head: 'N', at: [61.8, -92.6], speed: .45 }, OWN)], 2: [Object.assign({ head: 'N', at: [62.4, -29.2], speed: .6 }, OWN)], 3: [Object.assign({ head: 'NW', at: [-16.1, 91.7], speed: .4 }, OWN)], 8: [{ kind: 'dory', scheme: 'pine-tar', head: 'E', at: [-106.4, 126.6], speed: .35, row: true }] };
const sail = (n) => (s) => { for (const b of PASSING[n]) under(s, b, n === 2 ? -1 : 0); }; for (const n of [1, 2, 3, 8]) MORE[n] = sail(n);
/* the lamps that stand in a picture, for the wet boards to give back */
const heads = () => P.lamps.map(l => [l.at[0] + .55, l.at[1], 3.2]);
const WX = { storm: (v) => { SEA.shine(v, heads()); SEA.rain(v, { lean: .8, per: 300 }); }, night: (v) => SEA.shine(v, heads()) };
FX[8] = (v) => SEA.fog(v, { steps: [.03, .16, .34, .5], thick: (X, Y) => -.06 + .02 * Math.max(0, -112 - X) + .045 * Math.max(0, 131 - Y) }); FX[9] = WX.storm;
const NOW = { 1: { t: 9, wx: 'day', season: 'spring' }, 2: { t: 9, wx: 'day', season: 'summer' }, 3: { t: 13.6, wx: 'day', season: 'summer' }, 4: { t: 10.4, wx: 'day', season: 'summer' }, 5: { t: 12.6, wx: 'day', season: 'summer' }, 6: { t: 10.6, wx: 'day', season: 'summer', packet: true }, 7: { t: 12, wx: 'day', season: 'autumn' }, 8: { t: 10.8, wx: 'fog', season: 'summer' }, 9: { t: 13, wx: 'storm', season: 'autumn' }, 10: { t: 19.8, wx: 'night', season: 'winter', day: 'saturday' } };
function scene(n, box) { const q = P.scenes[n - 1], now = NOW[n], s = St.open(box || q.box, q.hour, { season: now.season }); W.all(s, now); if (MORE[n]) MORE[n](s, now); return s.finish(FX[n] && ((v) => FX[n](v, s))); }
module.exports = { scene, NOW, MORE, FX, WX, PASSING };
if (require.main === module) { const [, , n, out, ...b] = process.argv; for (const k of n === 'all' ? Object.keys(NOW) : [n]) { const t = Date.now(), r = scene(+k, b.length === 4 ? b.map(Number) : null), f = out && out !== '-' ? out : path.join(__dirname, `scene-${String(k).padStart(2, '0')}-${P.scenes[k - 1].id.slice(13)}.png`); St.save(f, r); console.log(k, r.w, r.h, 'lamps ' + r.lamps, ((Date.now() - t) / 1000).toFixed(1) + ' s', f); } }
