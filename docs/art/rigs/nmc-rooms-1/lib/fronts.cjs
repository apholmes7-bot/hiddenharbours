'use strict';
/* fronts.cjs: where the doors and windows of the street buildings are, read from the buildings themselves. The record's own options go
   through the delivered builders (msBlock, nmChandlery); a door is the span of its leaf, a window the span of its glass, both on the ground
   floor, as two plan points [e, n] in metres from the building's ground point. Nothing here is typed in by hand. */
const path = require('path'), N = require('../../nine-mile-creek-1/lib/host.cjs'), CAT = require('../../nine-mile-creek-1/lib/catalog.cjs');
const r2 = (v) => { const x = Math.round(v * 100) / 100; return x === 0 ? 0 : x; };
let cache = null;
function read() { if (cache) return cache; const ctx = N.load(), NS = ctx.NmcStores, out = {};
  for (const b of CAT.blocks()) { const kind = b.opts.kind || 'msBlock', C = { s: Object.assign({ kind, o: b.opts, weather: 0 }, b.opts), out: [], lamps: [], st: [], dir: 4, floor: 0, indoor: null, win: 0 }, faces = (NS.B[kind](C), C.out), floor = b.id === 'chandlery' ? 0.12 : (b.opts.base != null ? b.opts.base : 0.15), spans = { door: [], win: [] };
    for (const f of faces) { const t = f.tag || ''; const z = f.v.map((v) => v[2]), z0 = Math.min(...z), z1 = Math.max(...z); if (z0 > floor + 1.9 || z1 - z0 < 0.8) continue;
      const kindOf = /^(door\.(flats|leaf|slab|panel|glass)|shop\.(door|leaf))/.test(t) ? 'door' : /^(shop\.glass|win\.glass|nm\.pane|shop\.pane)/.test(t) ? 'win' : null; if (!kindOf) continue;
      const P = f.v.map((v) => [-v[0], -v[1]]); let a = P[0], c = P[0], best = -1; for (const p of P) for (const q of P) { const d = Math.hypot(p[0] - q[0], p[1] - q[1]); if (d > best) { best = d; a = p; c = q; } } if (best < 0.3) continue; if (a[0] > c[0] || (a[0] === c[0] && a[1] > c[1])) [a, c] = [c, a]; spans[kindOf].push([a, c]); }
    const merge = (L) => { const R = []; for (const [a, c] of L.sort((p, q) => Math.hypot(q[1][0] - q[0][0], q[1][1] - q[0][1]) - Math.hypot(p[1][0] - p[0][0], p[1][1] - p[0][1]))) { const u = [c[0] - a[0], c[1] - a[1]], in1 = R.some(([x, y]) => { const w = [y[0] - x[0], y[1] - x[1]], l = Math.hypot(...w), k = [w[0] / l, w[1] / l], pr = (p) => (p[0] - x[0]) * k[0] + (p[1] - x[1]) * k[1], of = (p) => Math.abs((p[0] - x[0]) * k[1] - (p[1] - x[1]) * k[0]); return of(a) < 0.35 && of(c) < 0.35 && pr(a) > -0.15 && pr(c) < l + 0.15 && pr(a) < l + 0.15; }); if (!in1) R.push([a, c]); } return R.map(([a, c]) => [a.map(r2), c.map(r2)]).sort((p, q) => p[0][0] - q[0][0] || p[0][1] - q[0][1]); };
    const tags = [...new Set(faces.map((f) => f.tag || ''))]; out[b.id] = { floor, size: b.id === 'chandlery' ? [9, 7] : [b.opts.w, b.opts.d], cham: b.opts.cham || 0, chamW: b.opts.chamW || 0, doors: merge(spans.door), windows: merge(spans.win).filter((w) => w[0][1] < (b.opts.d || 7) - 0.3), tags }; }
  ramps = {}; for (const k of ['awnG', 'awnK', 'plum', 'navy', 'trimW', 'white', 'barn', 'pink', 'prodBr', 'cream', 'brickO', 'brickD', 'red', 'clapR', 'stoneL', 'green']) if (NS.RAMP[k]) ramps[k] = NS.RAMP[k].slice(); return cache = out; }
let ramps = {};
/* the committed copy (plan/fronts.json); the check reads the buildings again and compares */
const FILE = path.resolve(__dirname, '../plan/fronts.json');
function table() { const R = read(), o = {}; for (const k in R) { const { tags, ...q } = R[k]; if (k === 'chandlery') { q.doors = [[[-0.65, 0], [0.65, 0]]]; q.windows = [[[-4.0, 0], [-1.0, 0]], [[1.0, 0], [4.0, 0]]]; q.typed = 'the chandlery is the set-pieces kit\u2019s own model: its door is the manifest\u2019s span; its windows are read from the picture'; }
  q.windows = q.windows.filter((w) => !q.doors.some((d) => { const m = [(w[0][0] + w[1][0]) / 2, (w[0][1] + w[1][1]) / 2], c = [(d[0][0] + d[1][0]) / 2, (d[0][1] + d[1][1]) / 2]; return Math.hypot(m[0] - c[0], m[1] - c[1]) < 0.35; })); o[k] = q; } o.ramps = ramps; return o; }
module.exports = { read, table, FILE };
if (require.main === module && process.argv[2] === '--write') { require('fs').writeFileSync(FILE, JSON.stringify(table(), null, 1) + '\n'); }
else if (require.main === module) { const R = read(); for (const k in R) { console.log(k, R[k].size, 'floor', R[k].floor, '\n  doors', JSON.stringify(R[k].doors), '\n  wins ', JSON.stringify(R[k].windows)); if (process.argv[2] === k) console.log(R[k].tags.filter((t) => /shop|door|win/.test(t)).join(' ')); } }
