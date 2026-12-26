'use strict';
/* roads.cjs: the arithmetic of the cargo roads: water under a hull along her road, the tide she waits for, room to pass, room to swing, minutes, metres on one tank. */
const F = require('./frame.cjs'), B = require('./bed.cjs'), { TIDE, DAY_MINUTES } = require('../world.cjs'), C = require('../cargo.cjs');
const low = (x, y) => TIDE.low - B.world(x, y), NEAP = 1.0, CYCLE = 12.42 * DAY_MINUTES / 24;                         // the smallest tides of the month run about a metre each way; one tide is this many minutes of play
/** the least water on a line at low tide over the whole breadth of the hull, step by step */
const heard = new WeakMap();
function sound(line, s) { const k = heard.get(line) || {}; heard.set(line, k); return k[s.id] || (k[s.id] = fathom(line, s)); }
function fathom(line, s) { const m = F.long(line), half = s.B / 2 + 1, o = []; for (let d = 0; d <= m; d += 5) { const p = F.along(line, d), q = F.along(line, Math.min(m, d + 2)), n = Math.hypot(q[0] - p[0], q[1] - p[1]) || 1, u = -(q[1] - p[1]) / n, v = (q[0] - p[0]) / n; let z = 1e9; for (const k of [-half, 0, half]) z = Math.min(z, low(p[0] + u * k, p[1] + v * k)); o.push({ d, p, z, u, v }); } return o; }
const need = s => s.draught + C.KEEL, inBox = (b, p) => p[0] >= b[0] && p[0] <= b[2] && p[1] >= b[1] && p[1] <= b[3];
/** the tide, in metres about mean, a hull needs over water that is z metres deep at the lowest tide */
const tideFor = (s, z) => need(s) - z + TIDE.low;
/** the part of every tide that gives it: on the big tides and on the small */
const share = (t, a) => t <= -a ? 1 : t >= a ? 0 : Math.acos(t / a) / Math.PI;
const longestWait = t => (1 - share(t, TIDE.high)) * CYCLE;
/** every stretch with too little water at the lowest tide, and the gate it belongs to */
function shallows(line, s) { const o = []; for (const q of sound(line, s)) if (q.z < need(s) - 1e-6) { const g = Object.entries(C.GATES).find(([, g]) => g.ships.includes(s.id) && inBox(g.box, q.p)); const id = g ? g[0] : null, k = o.find(e => e.id === id); if (k) { k.m += 5; if (q.z < k.z) { k.z = q.z; k.at = q.p.map(Math.round); } } else o.push({ id, m: 5, z: q.z, at: q.p.map(Math.round) }); } return o; }
/** every stretch where two such hulls cannot pass with half a hull's breadth of water outside and between them; the last hundred metres to a berth are hers alone */
const passing = s => s.B * 3.5;
function narrows(line, s) { const o = []; const all = sound(line, s), end = all[all.length - 1].d; for (const q of all) { if (q.d < 100 || q.d > end - 100) continue; let w = 0; for (const k of [-1, 1]) { let r = 0; while (r < 90 && low(q.p[0] + q.u * k * r, q.p[1] + q.v * k * r) >= Math.min(need(s), q.z) - .02) r += 2; w += r; } if (w < passing(s)) { const g = Object.entries(C.NARROW).find(([, g]) => g.ships.includes(s.id) && inBox(g.box, q.p)), id = g ? g[0] : null, k = o.find(e => e.id === id); if (k) { k.m += 5; k.w = Math.min(k.w, w); } else o.push({ id, m: 5, w, at: q.p.map(Math.round) }); } } return o; }
/** the circle a ship at anchor sweeps: what the game's anchor lets her range, and half her length beyond it */
function circle(r) { const s = C.SHIPS[r.for], z = low(...r.at); return { r: (s.rode ? Math.sqrt(s.rode ** 2 - z ** 2) : s.moored - s.L / 2) + s.L / 2, z }; }
/** the least water inside a circle at low tide */
function inside(at, r) { let z = 1e9; for (let a = 0; a < r; a += 8) { const n = Math.max(1, Math.ceil(a * 6.2832 / 10)); for (let i = 0; i < n; i++) z = Math.min(z, low(at[0] + Math.cos(i / n * 6.2832) * a, at[1] + Math.sin(i / n * 6.2832) * a)); } for (let i = 0; i < 90; i++) z = Math.min(z, low(at[0] + Math.cos(i / 90 * 6.2832) * r, at[1] + Math.sin(i / 90 * 6.2832) * r)); return z; }
/** the ground a ship covers at a berth, as four corners, and the least water in it */
function hull(at, turn, s, out = 0) { const t = turn * Math.PI / 180, c = Math.cos(t), n = Math.sin(t), a = s.L / 2 + out, b = s.B / 2 + out; return [[-a, -b], [a, -b], [a, b], [-a, b]].map(([x, y]) => [at[0] + x * c - y * n, at[1] + x * n + y * c]); }
function under(at, turn, s) { let z = 1e9; const t = turn * Math.PI / 180, c = Math.cos(t), n = Math.sin(t); for (let i = 0; i <= 24; i++) for (let j = 0; j <= 6; j++) { const x = (i / 24 - .5) * s.L, y = (j / 6 - .5) * s.B; z = Math.min(z, low(at[0] + x * c - y * n, at[1] + x * n + y * c)); } return z; }
/** one round for one hull: every leg with its metres, minutes, shallows and what is in the hold; the tides waited for; the metres between fuel and fuel */
function round(r, id) { const s = C.SHIPS[id], legs = r.lines[id].map((L, i) => ({ i, from: r.stops[id][i], to: r.stops[id][i + 1], line: L, m: L ? F.long(L) : 0, min: L ? F.minutes(F.long(L), s.v) : 0, shallow: L ? shallows(L, s) : [], hold: r.cargo.filter(([g, a, b]) => (g === 'fuel') === (id === 'tanker') && rides(r, a, b).some(([p, q]) => p <= i && q > i)) }));
  /* she takes fuel where she lies alongside a port that has it for her */
  const runs = [], fills = p => p.fuel === true || !!p.fuel && p.fuel.includes(id); let run = 0; legs.forEach((l, i) => { run += l.m; if (l.to[1] === 'berth' && fills(C.PORTS[l.to[0]]) || i === legs.length - 1) { runs.push(run); run = 0; } });
  return { s, legs, m: legs.reduce((a, l) => a + l.m, 0), min: legs.reduce((a, l) => a + l.min, 0), runs, waits: legs.flatMap(l => l.shallow.map(q => ({ ...q, leg: l.i, tide: tideFor(s, q.z) }))) }; }
/** where in a round a cargo is aboard: from each call that sends it to the next call that wants it; on a ring it may stay aboard past the city, into the next time round */
function rides(r, a, b) { const o = []; if (r.ring) { const n = r.calls.length - 1, i = r.calls.indexOf(a), j = r.calls.indexOf(b), z = j < i ? (j || n) : j; return i < 0 || j < 0 || i === j ? [] : z > i ? [[i, z]] : [[i, n], [0, j]]; } r.calls.forEach((c, i) => { if (c !== a) return; const j = r.calls.indexOf(b, i + 1); if (j > 0 && !r.calls.slice(i + 1, j).includes(a)) o.push([i, j]); }); return o; }
/** the one line a far port's sheet and the page both carry */
function cargoLine(id) { const p = C.PORTS[id], say = z => z.toFixed(1).replace('.0', '') + ' m', z = water(p), h = z < .2 ? 'dry at low water' : say(z) + ' at low water' + (p.gate ? `, but ${say(sill(p))} in the channel` : ''); return `CARGO: a ${C.KINDS[p.kind]}, ${h}, for ships of ${p.longest} m at most. ${p.big}`; }
/** the least water a port offers her largest hull at the lowest tide */
const water = p => Math.max(0, under(p.at, p.turn, p.for ? C.SHIPS[p.for] : { L: 14, B: 4 }));
/** the least water at low tide on the way in to a berth behind a gate */
const sill = p => Math.min(...C.ROUNDS.flatMap(r => (r.lines[p.for] || []).flatMap(L => L ? shallows(L, C.SHIPS[p.for]).filter(q => q.id === p.gate).map(q => q.z) : [])));
/** a loaded lighter on her way in, from the ship or from the place she waits at: the minutes in every tide at which she may set out and get through, on the big tides and on the small; all of them if no tide is needed */
function setsOut(b) { const s = C.LIGHTER, all = sound(b.line, s), cut = b.rest ? F.project(b.line, b.rest).at : null, part = (a, z) => { const q = all.filter(e => e.d >= a && e.d <= z && e.z < need(s)); if (!q.length) return CYCLE; return Math.min(...[TIDE.high, NEAP].map(A => { let n = 0; for (let k = 0; k < 310; k++) if (q.every(e => A * Math.cos(6.28318 * (k / 310 + F.minutes(e.d - a, s.v) / CYCLE)) >= tideFor(s, e.z))) n++; return n / 310 * CYCLE; })); }; const end = all[all.length - 1].d; return cut === null ? [part(0, end)] : [part(0, cut), part(cut, end)]; }
/** metres and minutes of a chain of roads */
const chain = (L, s) => { const m = L.reduce((a, l) => a + (l ? F.long(l) : 0), 0); return { m, min: F.minutes(m, s.v) }; };
/** what a tide does for a hull over so much water: how many minutes of every tide it is open, on the worst of the month's tides, and the longest wait */
const opens = t => { const s = Math.min(share(t, TIDE.high), share(t, NEAP)); return { open: s * CYCLE, wait: (1 - s) * CYCLE }; };
module.exports = { setsOut, sill, chain, opens, cargoLine, water, low, NEAP, CYCLE, need, sound, tideFor, share, longestWait, shallows, passing, narrows, circle, inside, hull, under, round, rides, inBox };
