'use strict';
/* Where the region's vehicles stand.   node checks.cjs <cellsDir>      (after build.sh <workDir> region cells: <workDir>/cells)
   1. Traffic keeps to the right: on a street, a road, a country lane or a bridge every vehicle stands on the right of the middle line, as she heads.
      A vehicle is on a road if any of her ground is. At a crossing she goes by the road that runs her way. Yards, car parks and forecourts have no sides,
      nor have the one-track back lanes, and a vehicle square across the only road she is on is turning or parking. Those are counted only.
   2. No vehicle stands on brick: not on a street's brick walk, a bridge's, the promenade's brick strips, nor the brick of the square. A walk stops where a side street comes out, kerb and all.
   Prints what it finds and ends with 1 if anything is wrong. It reads the plan, not the picture; the middle lines are the road kit's own curves. */
const fs = require('fs'), path = require('path'), vm = require('vm'), P = require('./plan.cjs').region, { BRIDGES } = require('./regionLand.cjs'), dir = process.argv[2];
if (!dir) { console.error('usage: node checks.cjs <cellsDir>'); process.exit(2); }
const kit = vm.createContext({ console, Math, Date }); kit.globalThis = kit; kit.window = kit;
for (const f of ['pixelLanguage', 'pxKit', 'pxKit2', 'weatherSky', 'terrainLight4', 'pxKit8', 'terrainLight5'].map(n => 'lib/' + n).concat('roadPathRig4')) vm.runInContext(fs.readFileSync(path.join(__dirname, '../../road-path-kit-v4', f + '.js'), 'utf8'), kit);
/* a point wherever the curve has turned by a hundredth of a radian since the last: straight streets stay two points long */
const curve = (pts) => { const c = kit.RoadKit4.spline(pts.map(p => [p[0] * 32, p[1] * 32]), 1), o = [[c.x[0] / 32, c.y[0] / 32]]; let l = 0; for (let k = 1; k < c.n - 1; k++) if (Math.abs(c.tx[k] * c.ty[l] - c.ty[k] * c.tx[l]) > .01) { o.push([c.x[k] / 32, c.y[k] / 32]); l = k; } o.push(pts[pts.length - 1]); return o; };
const HEAD = { n: [0, -1], s: [0, 1], e: [1, 0], w: [-1, 0] }, WIDE = { route: 5.8, paved: 5.6, street: 5, town: 5.6, lane: 2.6, walk: 2, boardwalk: 1.9 }, wide = (r) => r.w || WIDE[r.cls], size = {}, ONE_TRACK = /back_lane|chapel_lane|freight_lane/;
/* points over her ground as drawn, where depth is foreshortened to .64 */
const ground = (i) => { const [w, l] = (size[i.c] = size[i.c] || JSON.parse(fs.readFileSync(path.join(dir, i.c + '.json'))).metres), up = /_[ns]$/.test(i.c), a = up ? w / 2 : l / 2, b = up ? l * .32 : w * .32, o = []; for (let u = -1; u <= 1; u += .25) for (let v = -1; v <= 1; v += .25) o.push([i.x + u * a, i.y + v * b]); return o; };
/* the nearest place on a line: how far, which way, and whether the point lies out past its end */
const near = (r, x, y) => { let b = null; const L = r.line, m = L.length - 2; for (let k = 0; k <= m; k++) { const [ax, ay] = L[k], [bx, by] = L[k + 1], vx = bx - ax, vy = by - ay, q = Math.hypot(vx, vy) || 1e-9, s = ((x - ax) * vx + (y - ay) * vy) / (q * q), t = Math.max(0, Math.min(1, s)), dx = x - ax - t * vx, dy = y - ay - t * vy, d = Math.hypot(dx, dy); if (!b || d < b.d) b = { r, d, dx, dy, u: [vx / q, vy / q], over: k === 0 && s < 0 ? -s * q : k === m && s > 1 ? (s - 1) * q : 0 }; } b.past = b.over > .05; return b; };
const far = (r, i) => { const b = r.box = r.box || r.line.reduce((q, [x, y]) => [Math.min(q[0], x), Math.min(q[1], y), Math.max(q[2], x), Math.max(q[3], y)], [1e9, 1e9, -1e9, -1e9]); return i.x < b[0] - 24 || i.x > b[2] + 24 || i.y < b[1] - 24 || i.y > b[3] + 24; };
const spans = BRIDGES.map(([x, y], k) => ({ id: ['north', 'east'][k] + '_bridge', cls: 'town', w: 5.8, line: [[x - 84, y], [x + 84, y]] })), all = P.routes.map(r => ({ ...r, id: r.id.replace('finnigans.', ''), line: curve(r.pts) }));
const roads = all.filter(r => ['route', 'paved', 'street', 'town'].includes(r.cls) || (r.cls === 'lane' && r.surf === 'gravel') || ONE_TRACK.test(r.id)).concat(spans);
const cars = P.items.filter(i => /^v_/.test(i.c)), say = (i, r, t) => `${i.c} at ${i.x.toFixed(1)}, ${i.y.toFixed(1)} on ${r.id}: ${t}`, wrong = [], n = { right: 0, across: 0, 'one track': 0, 'yards and parking': 0 }, touch = (r, pts) => pts.some(p => { const q = near(r, ...p); return !q.past && q.d < wide(r) / 2 - .1; });
for (const i of cars) {
  const h = HEAD[i.c.slice(-1)], on = roads.filter(r => !far(r, i) && touch(r, ground(i))).map(r => near(r, i.x, i.y)), along = on.filter(q => Math.abs(h[0] * q.u[0] + h[1] * q.u[1]) >= .6).sort((p, q) => p.d - wide(p.r) / 2 - q.d + wide(q.r) / 2), b = along.find(q => !ONE_TRACK.test(q.r.id)) || along[0];
  if (!on.length) { n['yards and parking']++; continue; } if (!b) { n.across++; continue; } if (ONE_TRACK.test(b.r.id)) { n['one track']++; continue; }
  const off = b.dx * -h[1] + b.dy * h[0]; if (off > .3) n.right++; else wrong.push(say(i, b.r, off < -.3 ? 'on the left' : 'on the middle line'));       // y grows to the south, so the right of (1, 0) is (0, 1)
}
/* every strip of brick: its route, and how far from the middle line it begins and ends */
const brick = spans.map(r => [r, 2.9, 4.6]);
for (const r of all) { if (r.surf === 'brick') brick.push([r, 0, wide(r) / 2]); let o = wide(r) / 2; for (const b of r.bands || []) { if (b.role === 'walk' && (b.surf === 'brick' || (!b.surf && r.walkSurf === 'brick'))) brick.push([r, o, o + b.w]); o += b.w; } }
for (const i of cars) for (const [r, from, to] of brick) { if (far(r, i)) continue; let hit = 0; for (const p of ground(i)) { const q = near(r, ...p); if (!q.past && q.d > from + .05 && q.d < to - .05 && !roads.some(o => { if (o.id === r.id || far(o, i)) return false; const e = near(o, ...p); return e.over < 4 && Math.sqrt(Math.max(0, e.d ** 2 - e.over ** 2)) < wide(o) / 2 + .46; })) hit++; } if (hit > 1) wrong.push(say(i, r, 'on its brick')); }
console.log(cars.length + ' vehicles:', Object.entries(n).map(([k, v]) => v + ' ' + k).join(', ')); for (const w of wrong) console.log('WRONG', w); console.log(wrong.length ? wrong.length + ' wrong' : 'all keep to the right, none on brick'); process.exit(wrong.length ? 1 : 0);
