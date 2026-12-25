'use strict';
/* skies.cjs: the arithmetic of flying: a runway as four corners, the minutes of a flight, and the packet's shortest way by sea between the same two places along the roads that cargo.cjs has proved. */
const F = require('./frame.cjs'), A = require('../air.cjs'), C = require('../cargo.cjs');
const axis = p => { const h = p.heading * Math.PI / 180; return [Math.sin(h), Math.cos(h)]; };
/** a runway's ground, or the ground it needs clear about it, as four corners */
function ground(p, ends = 0, sides = 0) { const k = A.KINDS[p.kind], [u, v] = axis(p), a = (p.L || k.L) / 2 + ends, b = k.W / 2 + sides; return [[-a, -b], [a, -b], [a, b], [-a, b]].map(([s, t]) => [p.at[0] + s * u + t * v, p.at[1] + s * v - t * u]); }
/** every place on that ground, so many metres apart */
function each(p, ends, sides, step, f) { const k = A.KINDS[p.kind], [u, v] = axis(p), a = (p.L || k.L) / 2 + ends, b = k.W / 2 + sides; for (let s = -a; s <= a; s += step) for (let t = -b; t <= b; t += step) f(p.at[0] + s * u + t * v, p.at[1] + s * v - t * u, s, t); }
const far = (a, b) => Math.hypot(A.PLACES[a].at[0] - A.PLACES[b].at[0], A.PLACES[a].at[1] - A.PLACES[b].at[1]);
const fly = (a, b) => far(a, b) / A.PLANE.v / 60 + A.PLANE.extra;
/* the packet's roads as one net: every bend a knot, and a knot too wherever another road's bend lies on the line, or within a dozen metres of it: that is the same road */
const ship = C.SHIPS.packet, LINES = C.ROUNDS.flatMap(r => (r.lines.packet || []).filter(Boolean)), id = p => p.map(q => q.toFixed(1)).join();
/* where two roads cross there is a knot as well: a ship may turn from one into the other */
function cross(a, b, c, d) { const u = [b[0] - a[0], b[1] - a[1]], v = [d[0] - c[0], d[1] - c[1]], n = u[0] * v[1] - u[1] * v[0]; if (Math.abs(n) < 1e-9) return null; const s = ((c[0] - a[0]) * v[1] - (c[1] - a[1]) * v[0]) / n, t = ((c[0] - a[0]) * u[1] - (c[1] - a[1]) * u[0]) / n; return s >= 0 && s <= 1 && t >= 0 && t <= 1 ? [a[0] + u[0] * s, a[1] + u[1] * s] : null; }
function crossings() { const g = LINES.flatMap(L => L.slice(1).map((p, i) => [L[i], p])), o = []; for (let i = 0; i < g.length; i++) for (let j = i + 1; j < g.length; j++) { const p = cross(...g[i], ...g[j]); if (p) o.push(p); } return o; }
let net = null;
function roads() { if (net) return net; net = new Map(); const all = [...new Map(LINES.flat().concat(crossings()).map(p => [id(p), p])).values()], knot = p => { const k = id(p); if (!net.has(k)) net.set(k, new Map()); return k; }, tie = (a, b) => { const i = knot(a), j = knot(b), d = Math.hypot(a[0] - b[0], a[1] - b[1]); if (i !== j) { net.get(i).set(j, d); net.get(j).set(i, d); } };
  for (const L of LINES) for (let i = 0; i + 1 < L.length; i++) { const on = all.map(p => ({ p, ...F.project([L[i], L[i + 1]], p) })).filter(q => q.off < 12).sort((a, b) => a.at - b.at); let c = L[i]; for (const q of on.concat([{ p: L[i + 1] }])) { tie(c, q.p); c = q.p; } } return net; }
/** the same net as separate lines, every stretch once: for a map, where roads that share their water must not be drawn over each other */
function chains() { const N = roads(), at = k => k.split(',').map(Number), seen = new Set(), o = [], key = (a, b) => [a, b].sort().join('|'), walk = (a, b) => { const P = [a]; for (;;) { if (seen.has(key(a, b))) break; seen.add(key(a, b)); P.push(b); const on = N.get(b).size === 2 ? [...N.get(b).keys()].find(k => k !== a) : null; if (!on) break; a = b; b = on; } if (P.length > 1) o.push(P.map(at)); }; for (const [k, m] of N) if (m.size !== 2) for (const j of m.keys()) walk(k, j); for (const [k, m] of N) for (const j of m.keys()) walk(k, j); return o; }
/* where the packet stops at a port: off Port Harding she lies outside, and a lighter goes in */
const STOP = {}; for (const r of C.ROUNDS) (r.lines.packet || []).forEach((L, i) => { if (!L) return; for (const [s, p] of [[r.stops.packet[i], L[0]], [r.stops.packet[i + 1], L[L.length - 1]]]) (STOP[s[0]] = STOP[s[0]] || new Map()).set(id(p), p); });
const PORT = { FIN: 'CTY', NSN: 'NSC' }, port = k => PORT[k] || k;
function way(a, b) { const N = roads(), d = new Map([...STOP[port(a)].keys()].map(k => [k, 0])), done = new Set(), end = STOP[port(b)]; for (;;) { let k = null, m = Infinity; for (const [i, v] of d) if (!done.has(i) && v < m) { m = v; k = i; } if (k === null) return null; if (end.has(k)) return m; done.add(k); for (const [j, l] of N.get(k)) if (!d.has(j) || d.get(j) > m + l) d.set(j, m + l); } }
/** metres from the ship at anchor to the wharf, where she cannot go in herself */
const boat = k => { const p = C.PORTS[port(k)], l = p.kind === 'lighters' || k === 'GTD' ? C.LIGHTERS.find(q => q.to === port(k) && q.from === 'pilot') : null; return l ? F.long(l.line) : 0; };
/** minutes by sea in the packet, and in the lighter at the end of it; no tide waited for */
function sail(a, b) { const m = way(a, b), l = boat(a) + boat(b); return { m: m + l, ship: m / ship.v / 60, boat: l / C.LIGHTER.v / 60, min: m / ship.v / 60 + l / C.LIGHTER.v / 60 }; }
module.exports = { ground, each, far, fly, sail, way, cross, chains, LINES, STOP, port };
