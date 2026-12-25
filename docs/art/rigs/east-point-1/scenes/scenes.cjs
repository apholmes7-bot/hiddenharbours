'use strict';
/* node scenes/scenes.cjs <n|all> [out.png]    the key scenes, 800 x 448: the region as the lists have it at that hour, and what only that moment has (a boat under way, spray, rain, fog) */
const path = require('path'), St = require('../lib/stage.cjs'), P = require('../ground/places.cjs'), W = require('./world.cjs'), C = require('../lib/cells.cjs'), SEA = require('../lib/sea.cjs'), FX = {}, MORE = {};
/* a boat under way, with her wake. dy: a sea under her, whole pixels */
const under = (s, kind, scheme, head, x, y, o = {}) => { const f = C.H().facts(kind); s.put(SEA.wake({ L: f.L, B: f.beam, heading: head, speed: o.speed || .8 }), x, y, { flat: true, shadow: false }); s.put(C.get(`hull:${kind}:${head}:${scheme}:${o.state || 'underway'}`), x, y, { dy: o.dy || 0 }); };
/* the boats that move in the pictures: they are in no list. ends: where from and to in the frame; the check asks for deep water under each */
const PASSING = { 1: [{ kind: 'lobster_inshore', scheme: 'pearl', head: 'S', at: [-251.7, 110.6], speed: .5 }], 2: [{ kind: 'lobster_inshore', scheme: 'ochre', head: 'E', at: [-227.4, -27.6], speed: .7 }] };
const sail = (s, n, dy) => { for (const b of PASSING[n]) under(s, b.kind, b.scheme, b.head, ...b.at, { speed: b.speed, dy }); };
MORE[1] = (s) => { sail(s, 1); s.put(C.get('b_ep_gull_e'), -240.6, 109, { lift: 2, dy: -50, shadow: false }); s.put(C.get('b_ep_corm_dry_s'), -240.9, 109.4); };
FX[1] = (v) => { SEA.fog(v, { steps: [.06, .22, .38, .5], thick: (X, Y) => .1 + .006 * (Y - 104) + (X < -243 ? .015 * (-243 - X) : 0) }); SEA.loom(v, [P.light.at[0], P.light.at[1] + 1.2, 17.2], { bearing: 262, width: .1 }); };
MORE[2] = (s) => { sail(s, 2); for (const [x, y] of [[-245.4, -30.6], [-245.8, -35.4], [-244.6, -26.2]]) s.put(C.get('foam_line'), x, y, { flat: true, shadow: false }); s.put(C.get('b_ep_flock_fly'), -239.4, -23.4, { shadow: false }); };
/* the lamps that stand on the wharf, for the wet planks to give back */
const heads = (v) => { const L = []; for (const l of require('../place/lamps.cjs').list) { if (!/^lamp_wharf/.test(l.c)) continue; const c = C.get(l.c); for (const q of c.lamps) L.push([l.x + (q.px[0] - c.px) / 32, l.y, q.heightM]); } return L; };
/* by weather, for any box: rain and wet planks */
const WX = { storm: (v) => { SEA.shine(v, heads(v)); SEA.rain(v, {}); }, night: (v, s) => { if (!s || !s.winter) SEA.shine(v, heads(v)); } }; FX[8] = WX.storm; FX[9] = WX.night;
const NOW = { 1: { t: 5.8, wx: 'fog', season: 'summer' }, 2: { t: 10, wx: 'day', season: 'summer' }, 3: { t: 5, wx: 'dawn', season: 'summer' }, 4: { t: 15.5, wx: 'day', season: 'summer' }, 5: { t: 13.5, wx: 'day', season: 'summer' }, 6: { t: 14.5, wx: 'day', season: 'summer' }, 7: { t: 15, wx: 'day', season: 'summer' }, 8: { t: 13, wx: 'storm', season: 'autumn' }, 9: { t: 21.5, wx: 'night', season: 'summer' }, 10: { t: 8.5, wx: 'day', season: 'winter' } };
function scene(n, box) { const q = P.scenes[n - 1], now = NOW[n], s = St.open(box || q.box, q.hour, { season: now.season }); W.all(s, now); if (MORE[n]) MORE[n](s, now); return s.finish(FX[n] && ((v) => FX[n](v, s))); }
module.exports = { scene, NOW, MORE, FX, WX, PASSING };
if (require.main === module) { const [, , n, out, ...b] = process.argv; for (const k of n === 'all' ? Object.keys(NOW) : [n]) { const t = Date.now(), r = scene(+k, b.length === 4 ? b.map(Number) : null), f = out || path.join(__dirname, `scene-${String(k).padStart(2, '0')}-${P.scenes[k - 1].id.slice(13)}.png`); St.save(f, r); console.log(k, r.w, r.h, 'lamps ' + r.lamps, ((Date.now() - t) / 1000).toFixed(1) + ' s', f); } }
