'use strict';
/* What stands about the working buildings and on the head, laid out: the yard and its slip, the keeper's things, the marks, the stakes along the paths. The buildings themselves are laid from the plan.
   x, y: map metres of the pivot. A thing drawn with depth is d true metres deep, d x .643 on the map. */
const P = require('../ground/places.cjs'), Y = require('../buildings/yard.cjs').hand, S = require('../buildings/light.cjs').hand.SPANS, list = [], DEEP = .643, R2 = (v) => Math.round(v * 100) / 100, WARM = 'spring|summer|autumn';
const put = (c, x, y, o = {}) => list.push(Object.assign({ c, x: R2(x), y: R2(y) }, o)), mark = (id) => P.marks.find(m => m.id === id);
/* ---- the slip: laid on the plan's middle line, its heights true, so the tide finds its own edge on it */
const s = P.slip, zAt = (x) => s.head.z - (x - s.head.x) * Y.FALL;
put('slip_rails', s.head.x - Y.SLIP.head, s.y - s.half, { w: 17, q: { flat: true, z0: R2(zAt(s.head.x - Y.SLIP.head)) } });
{ const keel = (Y.CR.n0 + Y.CR.n1) / 2 * DEEP; put('haul_rope', s.cradle - 10.5, s.y - .1, { w: 8, q: { flat: true } }); /* what holds a hull is in two pieces: one behind her, one before; their rows are the runners' own */ put('cradle_back', s.cradle, s.y - keel, { q: { key: s.y + .5, z0: R2(zAt(s.cradle)) } }); put('cradle_front', s.cradle, s.y - keel, { q: { key: s.y - keel, z0: R2(zAt(s.cradle)) } }); }
put('slip_winch', s.winch[0], s.winch[1] - 1.75 * DEEP);
/* ---- the yard: what is dry stands west, what is in work stands before the doors and east; the way from the doors to the slip is always open */
put('shavings', -171.2, 113.4, { q: { flat: true }, season: WARM }); put('plank_horses', -164, 112.3); put('grindstone', -177, 113.9);
put('tar_kettle', -180.6, 111.8, { season: WARM }); put('crooks', -185, 108.6); put('timber_logs', -185.8, 112.2); put('timber_stack_a', -181.3, 117); put('timber_stack_b', -163.6, 120); put('steam_box', -161.9, 117.4); put('old_frame', -157.6, 127.2);
/* ---- boat gear: the oars get their paint before the ice is gone */
put('oar_horses', -28.8, 178, { season: 'spring', wx: '!storm' });
/* ---- the head: the light's and the keeper's */
{ const run = (from, k, n) => { let [x, y] = from; for (let i = 0; i < n; i++) { put('head_rail_' + k + (i & 1 ? 'b' : 'a'), x, y, { w: 5 }); x += S[k][0]; y += S[k][1]; } return [x, y]; }; let at = [14, -9.9]; at = run(at, 'w', 4); at = run(at, 'm', 3); at = run(at, 'e', 1); put('head_rail_post', at[0], at[1]); /* the way out to the light goes through here */ at = [45.6, -10.3]; at = run(at, 'n', 4); at = run(at, 'c', 1); at = run(at, 'k', 2); put('head_rail_post', at[0], at[1]); }
put('signal_mast', 10.6, -8.2, { wx: '!storm', w: 4 }); put('signal_mast_storm', 10.6, -8.2, { wx: 'storm', w: 4 }); put('oil_box', 37, -4.4);
put('keeper_line_wash', 20.6, -3.5, { season: WARM, wx: '!storm', t: [[8, 17]] }); put('keeper_line', 20.6, -3.5, { season: WARM, wx: '!storm', t: [[17, 24], [0, 8]] }); put('keeper_line', 20.6, -3.5, { season: WARM, wx: 'storm' }); put('keeper_line', 20.6, -3.5, { season: 'winter' });
/* limewashed stones down the seaward side of the last of the path, a stride and a half apart */
{ const p = P.paths.find(q => q.id === 'path.hol_light'), q = p.pts.slice(-4), off = p.width / 2 + .45; let acc = 12.4, k = 0; for (let i = 0; i + 1 < q.length; i++) { const [a, b] = [q[i], q[i + 1]], l = Math.hypot(b[0] - a[0], b[1] - a[1]), u = [(b[0] - a[0]) / l, (b[1] - a[1]) / l]; for (; acc < l - (i === q.length - 2 ? 4.6 : 0); acc += 1.75, k++) put('lime_stone_' + 'abcab'[k % 5], a[0] + u[0] * acc + u[1] * off, a[1] + u[1] * acc - u[0] * off); acc -= l; } }
/* ---- the marks */
{ const w = mark('mark.hol_white'); put('mark_white', w.at[0], w.at[1], { q: { lift: w.z, shadow: false } }); const m = mark('mark.hol_mouth'); put('mark_white', m.at[0], m.at[1], { q: { lift: m.z, shadow: false } }); const k = mark('mark.hol_cairn'); put('cairn', k.at[0], k.at[1] - .82 * .9 * DEEP); }
/* the water over the hidden rock: a curl or two on a fair day, all of it white in a gale */
{ const [x, y] = P.shoals.find(q => q.id === 'rock.hol_hidden_rock').at, q = { flat: true, shadow: false }; put('hidden_rock_fair', x, y, { wx: '!storm', w: 5, q }); put('hidden_rock_gale', x, y, { wx: 'storm', w: 8, q }); }
put('bench_lookout', P.lookout.at[0] - 2.5, P.lookout.at[1] + .3); put('cairn_small', P.lookout.at[0] + 2.4, P.lookout.at[1] + .5);
/* ---- a stake about every fourteen metres where the path has no other mark: red for the light, white for the lookout, yellow for the hill. In snow you see one from the next */
const STAKES = { red: [[-165, 123.2], [-179.8, 125.4], [-188.5, 114.5], [-196.1, 103], [-188.1, 92.6], [-176.2, 84.9], [-162.4, 83], [-148.7, 79.4], [-134.5, 80.8], [-121, 76.4], [-106.8, 76.1], [-93.5, 71], [-80, 67.8], [-68.3, 59.6], [-55.5, 53.8], [-46.9, 42.5], [-35, 34.7], [-26.8, 23.1], [-15.1, 15.2], [-5.8, 4.4], [6.6, -1.4]],
  white: [[89.1, 180.7], [101.4, 176.6], [110.5, 165.7], [107.3, 151.5], [104.5, 138], [94.1, 129.1], [83.6, 119.5], [69.4, 116.8], [56.9, 109.9], [42.8, 108.6], [29.2, 105.8], [128.7, 167.4], [142.1, 168.2], [154.3, 160.9], [166.1, 154.1], [172.7, 141.5], [182.1, 130.8], [183.4, 116.7], [189.3, 104], [193, 90.3], [201.1, 78.6], [197.1, 64.3], [197.7, 50.1], [190.9, 37.7], [187.2, 24]],
  yellow: [[8.1, 208.5], [-6.1, 209.8], [-19.8, 206], [-33.5, 203.8], [-74.1, 194.3], [-87.3, 189.7], [-100.9, 186], [-114.3, 182.2], [-122.8, 171.6], [-131.6, 162], [-144.2, 156.1], [-158.2, 155.9], [-62, 205.1], [-62.8, 219.3], [-84.4, 230.9], [-98.2, 230.5], [-112.4, 230.6], [-125.9, 226.1], [-179.3, 210.4], [-192.6, 205.9], [-206.8, 204.8], [-220.8, 207.2], [-234.8, 204.8], [-248.8, 207.2], [-260.7, 198.8], [-274, 194.1], [-285.2, 185.3], [-296.7, 177.7], [-172.7, 159.1], [-180.8, 170.1], [-183.6, 182.1], [-172, 190.3], [-164.6, 202.5], [36.1, 230.4], [49.6, 226.1], [63.8, 225.9], [77, 220.7], [91.1, 218.9]] };
for (const [k, l] of Object.entries(STAKES)) l.forEach(([x, y], i) => put('stake_' + k + (i & 1 ? '_b' : '_a'), x, y, { w: 1 }));
module.exports = { list };
