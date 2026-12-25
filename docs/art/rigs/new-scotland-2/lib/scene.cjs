'use strict';
/* node lib/scene.cjs > scene.json   everything that stands, lies, drives or walks in the grown city, in region metres: today's harbour as it is, less the few things that give way, and the new city, set out by hand.
   One list; every picture is a window on it. X = x + 480, Y = 280 - y: north of the seam Y is negative. */
const P1 = require('../../new-scotland-1/ground/places.cjs'), F1 = require('../../new-scotland-1/ground/field.cjs'), OLD = require('../../new-scotland-1/lib/scene.cjs'), P = require('../ground/places2.cjs'), F = require('../ground/field2.cjs'), h2 = F.h2 || F1.h2, items = [], lines = OLD.lines.slice(), KY = .766;
const I = (c, x, y, o) => { items.push(Object.assign({ c, x, y, X: +(x + 480).toFixed(3), Y: +(280 - y).toFixed(3) }, o)); }, put = (l) => { for (const [c, x, y, o] of l) I(c, x, y, o); }, z = (x, y) => F.height(x, y), back = (y) => ({ key: (280 - y) * 32 });
const lined = F.lined || F1.lined, inside = F.inside || F1.inside;
/* ---------------------------------------------------------------- what of today's gives way */
const lotR = P.lots.map(l => l.arc ? [l.at[0] - 38, l.at[0] + 38, l.at[1] - 9, l.at[1] + 24] : [l.at[0] - l.size[0] / 2 - .8, l.at[0] + l.size[0] / 2 + .8, l.at[1] - 2.4, l.at[1] + l.size[1] * .643 + 1.4]), ways = P.roads.map(r => [r.pts, r.width / 2 + 3]).concat(P.lanes.map(r => [r.pts, r.width / 2 + 2.6]), P.paths.map(r => [r.pts, r.width / 2 + .6]), P.stairs.filter(s => s.kind === 'up' && !s.follows).map(r => [r.pts, r.width / 2 + .8]), [[[[196, 100], [196, 402]], 7.4]]);
const terr = P.benches.filter(b => b.foot != null).map(b => [b.wall[0][0] - 1, b.wall[1][0] + 1, b.wall[0][1] - (b.z - b.foot) * KY - 1, b.wall[0][1] + 1.2]), beds = P.lawns.concat(P.allotments, P.gardens).map(l => l.poly);
const taken = (x, y, m) => { m = m || 0; return lotR.some(b => x > b[0] - m && x < b[1] + m && y > b[2] - m && y < b[3] + m) || terr.some(b => x > b[0] && x < b[1] && y > b[2] && y < b[3]) || ways.some(([p, w]) => lined(x, y, p) < w + m) || beds.some(p => inside(x, y, p)) || (x > 156 && x < 314 && y > 104 && y < 142) || (x > 326 && x < 446 && y > -96 && y < -57 && y < -90 + (x - 340) * .234 + 34); };
const LOOSE = /^([ylgbcpqmsv]_|gr_|ns_logs|ns_blocks|boxes|box_|floodmast|yard_)/, STAY = /^(s_lamp|s_power|s_bench|s_notice|ns_mast)/, gone = [];
/* where houses, walls and yards now stand close, the wild spruce of the empty hill goes too; a birch may stay */
const CLEAR = [[202, 334, 183, 258], [204, 334, 258, 284.5], [104, 190, 118, 196]], wild = (i) => /^[yl]_/.test(i.c) && CLEAR.some(([a, b, c, d]) => i.x > a && i.x < b && i.y > c && i.y < d) && !(/^y_birch/.test(i.c) && i.y > 262) && !(/^l_/.test(i.c) && i.y > 258);
for (const i of OLD.items) { if (wild(i)) { gone.push(i); continue; } if (LOOSE.test(i.c) && !(STAY.test(i.c) && i.y > 100 && i.y < 262 && i.x < 156) && taken(i.x, i.y)) { gone.push(i); continue; } if (/^ns_lead/.test(i.c) || i.c === 'ns_mast') { items.push(i); continue; } items.push(i); }
/* ---------------------------------------------------------------- the buildings, each on its front line */
const ROW = /^(back|garden|rope|middle|long|high|church|upper|top)_[a-h]$/, nameOf = (l) => { const n = l.id.slice(8); if (n === 'tea') return 'n2_tea_room'; return 'n2_' + (l.row || (ROW.test(n) && !/^church_(spire|round)/.test(n)) ? 'row_' : '') + n; };
for (const l of P.lots) I(nameOf(l), l.at[0], l.at[1], { lot: l.id, front: 1 });
/* ---------------------------------------------------------------- the terrace walls, by hand: runs between openings, west to east: [from, to, 'pieces']. A piece is its length in metres and what is in it
   (a plain, b buttresses, c blind arches, d a cellar door, e a spout and a bench, f old and new stone with green hanging over, g a store, h weep holes and rings); the last of a run is set from its own end. 3Ga is the landing of a flight that lies against the wall: the railing is open there, and the wall behind the flight is plain */
const WALL = {
  office: [[104, 189.6, '12a 9d 15b 8c 8a 3Ga 9g 12f 10a']], garden: [[104, 189.6, '16f 3Ga 10a 9e 16c 9d 14b 9a']], rope_row: [[202.4, 333, '9a 14f 12b 16a 9d 19c 9a 3Ga 10a 13g 17b']],
  middle_row: [[202.4, 229.1, '15c 12a'], [231.9, 333, '9f 15d 12a 14b 16f 9e 12a 15c']], long_row: [[202.4, 256.1, '12b 9d 18f 15a'], [258.9, 333, '12g 15c 9a 12f 14b 13d']], back_row: [[-54, 16, '11f 7a 3Ga 9g 15c 9d 16a']],
  high: [[-58, 55, '14a 18c 12b 9g 16f 14a 9e 12d 9b'], [59, 137.6, '16a 12f 9d 18c 12a 12b'], [140.4, 189.6, '14f 12a 9g 15b'], [202.4, 284.1, '14a 18c 9d 14b 12f 15a'], [286.9, 334, '12f 9g 14c 13a']],
  crescent: [[101, 137.4, '12a 13f 12a'], [140.6, 178, '12a 14f 12a']], church: [[-54, 1.9, '14a 12f 16c 14b'], [5.1, 55.4, '12a 9d 16f 14a'], [58.6, 100, '14c 12a 16f']], church_e: [[202.4, 231.1, '15b 14a'], [233.9, 334, '14f 9g 18c 12a 9d 16f 12b 11a']],
  upper_row: [[20, 56, '12a 9d 15f'], [59, 95, '12b 14c 10a'], [95, 189.6, '16f 14b 18c 9e 14a 12f 12b', 5.5]], upper_row_e: [[202.4, 258.1, '14a 12b 16f 14c'], [260.9, 300, '12a 9g 19f']], top_row: [[78, 107.6, '14a 16b'], [110.4, 189.6, '12f 18c 9d 14a 12b 15f']], top_row_e: [[202.4, 231.1, '14f 15a'], [233.9, 270, '12b 9g 16a']], lookout: [[142, 189.6, '16a 16c 16a']] };
const TEN = (h) => Math.round(h * 10);
for (const [n, runs] of Object.entries(WALL)) { const b = P.benches.find(q => q.id === 'terrace.nsc_' + n), y = b.wall[0][1]; for (const [x0, x1, list, own] of runs) { const h = own || b.z - b.foot, L = list.split(' ').map(q => [parseInt(q, 10), q.replace(/^\d+/, '')]), sum = L.reduce((a, q) => a + q[0], 0); if (sum < x1 - x0 - .01 || sum > x1 - x0 + 1) throw Error(`the wall of ${n}, ${x0} to ${x1}: ${sum} m of pieces`);
  let x = x0; L.forEach(([len, kind], k) => { const last = k === L.length - 1, a = last ? x1 - len : x; I(`n2_wall_${TEN(h)}_${len}${k ? '' : 'W'}${last ? 'E' : ''}${kind}`, a + len / 2, y - h * KY, { wall: 1, key: (280 - y) * 32 - 2 - (last ? 0 : .5) }); x += len; }); } }
/* flights that lie against a wall */
for (const s of P.stairs) if (s.kind === 'along' && !/upper/.test(s.id)) { const h = s.z[1] - s.z[0]; I(`n2_flight${s.to}_${TEN(h)}`, s.at[0], s.at[1] - h * KY - .1, { key: (280 - s.at[1]) * 32 + 40 }); }
/* closes: two piers and a lamp at the foot */
for (const s of P.stairs) if (s.kind === 'up' && /close|long$/.test(s.id) && s.pts[0][1] < 270) { const w = TEN(s.width); I(`n2_closegate_${w}`, s.pts[0][0], s.pts[0][1] - .1); }
/* the tram street: parapets at its edges where it runs between walls, a rail down each stair walk */
for (const [y0, y1] of [[118, 146], [156.4, 182], [189, 198.6], [204, 210.6], [217, 239], [246, 256]]) for (const x of [189.45, 202.55]) { let n = Math.floor(y1 - y0 - .3), y = y0 + .2; if (n > 26) { I('n2_parapet_14', x, y, { flat: 1 }); y += 14; n = 13; } I(`n2_parapet_${n}`, x, y, { flat: 1 }); }
module.exports = { schema: 'hidden-harbours/new-scotland-2-scene@1', items, lines, gone, I, put, z, back, taken, nameOf, h2, lined, inside, P, P1, F };
{ const n = items.length; require('./sceneStreets.cjs')(module.exports); require('./scenePlaces.cjs')(module.exports); for (let i = n; i < items.length; i++) items[i].hand = 1; }
if (require.main === module) process.stdout.write(JSON.stringify({ schema: module.exports.schema, items, lines }));
