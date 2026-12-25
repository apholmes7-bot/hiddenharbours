'use strict';
/* cruise.cjs: the arithmetic of marinas.cjs: which boat fits which berth, how far it is from one place to the next and how long that takes at six knots and at twenty, whether a yacht can swing at her anchor,
   and the four rounds leg by leg. A way is the shortest one with enough water in it (lib/water.cjs); nobody waits for wind or fog here. */
const M = require('../marinas.cjs'), A = require('./water.cjs'), F = require('./frame.cjs'), C = require('../cargo.cjs'), S = require('./soundings.json');
const { PLACES, ROADS, BOATS, TRIP } = M, KEEL = 1;
const berth = (p, b) => PLACES[p].berths.find(q => q.id === b), point = b => b.box ? b.box.at : b.buoy;
/** the boat lies here: 'yes', 'dug' when some digging comes first, or the reason why not */
function fits(p, id, boat) { const b = berth(p, id), s = S[p + '.' + id], q = BOATS[boat], dug = b.dug && q.L <= b.dug[0] && q.draught <= b.dug[1]; if (b.box && b.box.long < q.L) return 'too long'; if (b.dries) return q.L > b.takes[0] ? 'too long' : q.draught <= b.takes[1] ? 'yes' : 'too deep'; if (s.least < q.draught + q.keel - .01) return dug ? 'dug' : 'too deep'; if (q.L > b.takes[0]) return dug ? 'dug' : 'too long'; return q.draught <= b.takes[1] ? 'yes' : dug ? 'dug' : 'too deep'; }
/** what a boat sweeps at anchor: her length and four times the depth at the highest tide */
const swing = (at, L) => L + 4 * (A.depth(...at) + 2 * A.rise(...at));
/** what she sweeps on a mooring whose chain is two metres longer than the highest water */
const onChain = (at, L) => { const lo = Math.max(0, A.depth(...at)), hi = lo + 2 * A.rise(...at); return L + Math.sqrt((hi + 2) ** 2 - lo ** 2); };
const cargo = C.ROUNDS.flatMap(r => Object.values(r.lines).flatMap(l => l.filter(Boolean))), offCargo = at => Math.min(...cargo.map(l => F.project(l, at).off));
/** a road: the water, the room she has and needs, how far the cargo ships pass, the winds she lies sheltered from */
function road(k) { const r = ROADS[k], b = BOATS[r.takes], w = winds(r.at); return { r, b, deep: A.depth(...r.at), has: A.room(...r.at, b.draught + b.keel), wants: r.moored || swing(r.at, b.L), off: offCargo(r.at), ...w }; }
/** the winds: sheltered where less than 800 m of open water lie to windward */
const NEAR = 800; function winds(at) { const f = A.fetch(...at, 6000); return { f, lee: A.WINDS.filter(w => f[w] < NEAR), open: A.WINDS.filter(w => f[w] >= NEAR) }; }
/* ways, kept once found. The new pier at Kingsbridge is in no height picture, so it is shut here */
const PIERS = Object.values(PLACES).flatMap(p => p.berths.map(b => b.pier).filter(Boolean));
const memo = new Map(); function way(a, bs, need, part, half, shut = PIERS) { const k = JSON.stringify([a, bs, need, part, half, shut]); if (!memo.has(k)) memo.set(k, A.ways(a, bs, need, part, half, shut)); return memo.get(k); }
/** from place to place, for a boat to 14 m at half tide or better. A place that dries has a rule of its own */
const ids = Object.keys(PLACES); let net = null;
function table() { if (net) return net; net = {}; const plain = ids.filter(k => !PLACES[k].way), put = (a, b, m) => { (net[a] = net[a] || {})[b] = m; (net[b] = net[b] || {})[a] = m; };
  for (const a of ids) { const p = PLACES[a], w = p.way || TRIP, to = p.way ? ids.filter(b => b !== a) : plain.filter(b => ids.indexOf(b) > ids.indexOf(a)); if (!to.length) continue; way(p.door, to.map(b => PLACES[b].door), w.need, w.part, 2).forEach((q, i) => { if (q && !(net[a] && net[a][to[i]])) put(a, to[i], q.m); }); } return net; }
const min = (m, k) => A.minutes(m, k), next = (a, only) => Object.entries(table()[a]).filter(([b]) => !only || only(b)).sort((p, q) => p[1] - q[1]);
/** where a stop of a round is */
function stop(s, boat) { if (s[0] === 'at') { const [name, what] = s[2].split(': '); return { at: s[1], nights: 0, what, name }; } if (ROADS[s[0]]) return { road: s[0], at: ROADS[s[0]].at, nights: s[1], what: s[2], dark: s[3] === 'night', name: ROADS[s[0]].name }; const b = berth(s[0], s[1]); return { place: s[0], berth: s[1], at: boat && b.via && fits(s[0], s[1], boat) === 'dug' ? b.via : point(b), nights: s[2], what: s[3], name: PLACES[s[0]].name }; }
/** a round, leg by leg: metres and minutes at her own speed. A large yacht goes by the lowest tide, with water under her whole breadth; where a berth must be dug first, she is taken to the place where the digging begins */
function round(r) { const b = BOATS[r.boat], large = M.LARGE.includes(r.boat); return { r, b, trips: r.trips.map(([name, home, stops]) => { const h = stop([...home, 0, ''], r.boat), back = stops[stops.length - 1], ring = back[0] === home[0], L = [h, ...stops.map(s => stop(s, r.boat)), ...(ring ? [] : [h])]; const legs = L.slice(1).map((q, i) => { const own = [L[i], q].map(e => e.place && PLACES[e.place].way).find(Boolean), need = own ? own.need + b.draught - 1.5 : b.draught + KEEL, w = large ? way(L[i].at, [q.at], need, undefined, b.B / 2)[0] : way(L[i].at, [q.at], own ? own.need : need, own ? own.part : 0, 2)[0]; return { from: L[i], to: q, m: w && w.m, line: w && w.line, min: w && min(w.m, b.knots) }; }); return { name, legs, nights: stops.reduce((n, s) => n + stop(s).nights, 0), m: legs.reduce((n, l) => n + l.m, 0), min: legs.reduce((n, l) => n + l.min, 0) }; }) }; }
/* the chart's own short roads from place to place, for the map: each pair once */
const LINKS = [['CUM', 'CTY'], ['CTY', 'HBM'], ['HBM', 'EPT'], ['EPT', 'NSC'], ['EPT', 'SAN'], ['SAN', 'OUT'], ['SAN', 'NSC'], ['CUM', 'KNG'], ['KNG', 'RIV'], ['KNG', 'GTD'], ['CUM', 'RIP'], ['RIP', 'GTD'], ['EPT', 'SSH']];
const link = ([a, b]) => { const w = PLACES[a].way || PLACES[b].way || TRIP, q = way(PLACES[a].door, [PLACES[b].door], w.need, w.part, 2)[0]; return { a, b, m: table()[a][b], line: q.line }; };
module.exports = { LINKS, link, fits, swing, onChain, road, winds, way, table, next, min, stop, round, berth, point, offCargo, S, NEAR, KEEL };
