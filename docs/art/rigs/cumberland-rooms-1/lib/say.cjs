'use strict';
/* say.cjs: short hands for the plans */
const goods = (list) => list.map(([kind, w, e, n, z, f]) => ['rf:goods', { kind, w }, e, n, f || 'S', { z }]);
/* a table with chairs at the sides named: W and E sit at its ends, N and S along it (k a side) */
function sat(table, e, n, sides, chair, dx, dy, k) { const c = chair || ['rf:diningChair', null], o = [[table[0], table[1], e, n, 'S']], f = { W: 'E', E: 'W', N: 'S', S: 'N' }; for (const s of sides) { if (s === 'W' || s === 'E') o.push([c[0], c[1], +(e + (s === 'W' ? -dx : dx)).toFixed(2), n, f[s]]); else for (let i = 0; i < (k || 1); i++) o.push([c[0], c[1], +(e + (i - ((k || 1) - 1) / 2) * 0.62).toFixed(2), +(n + (s === 'N' ? dy : -dy)).toFixed(2), f[s]]); } return o; }
const rect = (id, e0, e1, n0, n1, floor, wall, more) => Object.assign({ id, rect: [e0, e1, n0, n1], floor, wall }, more || {}), ew = (at, from, to, ...doors) => ({ axis: 'ew', at, from, to, doors }), ns = (at, from, to, ...doors) => ({ axis: 'ns', at, from, to, doors });
module.exports = { goods, sat, rect, ew, ns };
