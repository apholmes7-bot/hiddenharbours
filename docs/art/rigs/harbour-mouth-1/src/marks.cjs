'use strict';
/* Every mark of the region. Coming in from sea: red-and-green by the coast's own rule as the kit draws it, cans to port, nuns to starboard. */
const L = require('./lines.cjs'), { RAD } = L, S = L.SHIP.line, len = L.lengthOf(S), M = [], OFF = 38;
/* stations along the fairway, closer in the bend, where the outer side runs longer; the last stands short of the city's own pair */
const straight = 867 + Math.hypot(278, 101), st = []; for (let i = 0; i <= 11; i++) st.push(10 + (straight - 10 - 20) * i / 11); for (const f of [.24, .47, .70, .93]) st.push(straight + (len - straight) * f);
const lit = new Set([0, 4, 8, 11]);
st.forEach((s, i) => { const p = L.along(S, Math.min(len - .5, s)), a = p.brg * RAD, n = i + 1, big = lit.has(i); for (const [sd, sg] of [['port', -1], ['stbd', 1]]) { const x = p.x + sg * OFF * Math.cos(a), y = p.y - sg * OFF * Math.sin(a); if (y > 214) return; M.push({ id: `mark.hbm_${sd === 'port' ? 'can' : 'nun'}_${n}`, kind: big ? (sd === 'port' ? 'PortLit' : 'StbdLit') : sd === 'port' ? 'PortCan' : 'StbdNun', size: big ? 2.4 : 1.8, at: [+x.toFixed(1), +y.toFixed(1)], side: sd, s: +s.toFixed(1), way: 'ship', winter: big ? null : 'Spar' }); } });
M.push({ id: 'mark.hbm_bell', kind: 'Bell', size: 2.4, at: [-359, 61], way: 'ship', side: 'port', winter: null, what: 'the lit bell where the two legs would cross: the turn, in fog' });
M.push({ id: 'mark.hbm_ledge', kind: 'Isolated', size: 1.8, at: [-450, -62], way: 'small', winter: 'Spar', what: 'the ledge: isolated danger, moored off its south side, in the line from St Peters to the light' });
const w = L.SMALL.line, wl = L.lengthOf(w); let k = 0; for (let s = 20; s < wl - 10; s += 66) { const p = L.along(w, s), a = p.brg * RAD, sg = k % 2 ? 1 : -1; k++; M.push({ id: 'mark.hbm_spar_' + k, kind: 'Spar', size: 1.2, at: [+(p.x + sg * 13 * Math.cos(a)).toFixed(1), +(p.y - sg * 13 * Math.sin(a)).toFixed(1)], side: sg < 0 ? 'port' : 'stbd', s, way: 'small', winter: 'Spar' }); }
L.BIGHT.moorings.forEach((at, i) => M.push({ id: 'mark.hbm_mooring_' + (i + 1), kind: 'Mooring', size: 1.2, at, way: 'bight', winter: null }));
const F = L.RANGE; M.push({ id: 'mark.hbm_range_front', kind: 'RangeFront', at: F.front, way: 'ship', top: 7.5, lamp: 'white' }, { id: 'mark.hbm_range_rear', kind: 'RangeRear', at: F.rear, way: 'ship', top: 12.5, lamp: 'white' });
/* the ferry's loop leaves the fairway through the row of nuns: a mark that would stand in her way moves along the row until she has 7 m clear of her side */
for (const m of M) if (m.s != null && m.way === 'ship') { const [x, y] = m.at; for (let k = 0; k < 60 && L.near(L.FERRY.line, m.at[0], m.at[1]).d < 14.5 && m.at[0] < 60; k++) { const sg = k % 2 ? 1 : -1, q = L.along(S, m.s + sg * (k >> 1)), a = q.brg * RAD, f = m.side === 'port' ? -1 : 1; m.at = [+(q.x + f * OFF * Math.cos(a)).toFixed(1), +(q.y - f * OFF * Math.sin(a)).toFixed(1)]; } }
const CITY = [{ kind: 'PortCan', at: [-328, 231] }, { kind: 'PortCan', at: [-310, 267] }, { kind: 'StbdNun', at: [-232, 227] }, { kind: 'StbdNun', at: [-210, 263] }], LIGHT = [-388, 282.5];
module.exports = { MARKS: M, CITY, LIGHT, OFF };
