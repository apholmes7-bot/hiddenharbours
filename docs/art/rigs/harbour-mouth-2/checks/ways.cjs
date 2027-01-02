'use strict';
/* the ways and what is met on them. node checks/ways.cjs [--prove] */
const Q = require('../src/ways.cjs'), L = require('../src/lines.cjs'), A = require('../src/paint.cjs'), N = require('../src/neighbours.cjs'), { PLACES } = require('../src/places.cjs'), { check, finish } = require('./harness.cjs');
const ways = Object.keys(Q.WAYS), boats = Object.keys(Q.BOATS), list = Q.all();
const dull = l => { for (const w of ways) for (const b of boats) { const r = Q.watch(w, b, 0, l); if (r.gap > 40) return `${w}, ${b}: ${r.gap} s from ${r.at}`; } return ''; };
check('on every way, in every boat, something that stands there all year comes into the window every 40 seconds', () => dull(list), () => dull(list.filter(q => !/keep_boxes/.test(q.id))));
const shoal = lift => { for (const w of ways) { const W = Q.WAYS[w], P = Q.smooth(W.line); for (let s = 0; s < L.lengthOf(P); s += 1) { const p = L.along(P, s), z = A.height(p.x, p.y) + lift; if (z > -2.2) return `${w}: bed ${z.toFixed(2)} at ${p.x.toFixed(0)}, ${p.y.toFixed(0)}`; } for (const leg of [W.before.length ? [...W.before, W.line[0]] : [], W.after.length ? [W.line[W.line.length - 1], ...W.after] : []]) for (let s = 0; leg.length && s < L.lengthOf(leg); s += 1) { const p = L.along(leg, s); if (Math.abs(p.y) <= 219 && Math.abs(p.x) <= 950) continue; const n = N.at(p.x, p.y); if (!n) return `${w}: no ground beyond the edge at ${p.x | 0}, ${p.y | 0}`; if (n.h(p.x, p.y) + lift > -2.2) return `${w}: beyond the edge, bed ${n.h(p.x, p.y).toFixed(2)} at ${p.x | 0}, ${p.y | 0}`; } } return ''; };
check('no way runs dry at the lowest tide, here or in the neighbours’ water', () => shoal(0), () => shoal(1));
const way = p => { for (const q of list) if (q.always && /mark\./.test(q.id)) { const d = L.near(L.SHIP.line, ...p(q.at)).d; if (d < L.SHIP.half && Math.abs(q.at[0]) < 950) return `${q.id} stands ${d.toFixed(0)} m from the middle of the fairway`; } return ''; };
check('no mark stands in the ships’ fairway', () => way(a => a), () => way(a => [a[0], a[1] < -50 ? -100 : a[1]]));
const ferry = half => { for (const q of list) if (q.always) { const d = L.near(L.FERRY.line, ...q.at).d; if (d < half && q.at[0] < 60) return `${q.id} stands ${d.toFixed(1)} m from the ferry’s way`; } return ''; };
check('nothing stands in the ferry’s half circle: her half beam and 6 m more', () => ferry(13.5), () => ferry(40));
const full = P => { const seen = new Set(); for (const p of P) { if (seen.has(p.id)) return p.id + ' twice'; seen.add(p.id); for (const k of ['name', 'kind', 'does', 'when', 'has', 'needs']) if (!p[k]) return `${p.id} says nothing under ${k}`; if (Math.abs(p.at[0]) > 950 || Math.abs(p.at[1]) > 219) return p.id + ' lies outside'; } return ''; };
check('every place says where, what one does, when, what the game has and what is missing', () => full(PLACES), () => full([...PLACES, { ...PLACES[0], id: 'x', needs: '' }]));
finish('ways');
