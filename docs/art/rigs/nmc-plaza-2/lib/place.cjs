'use strict';
/* place.cjs: the plan turned into what the scene renderer lays down. */
const fs = require('fs'), path = require('path'), S = require('./scene.cjs'), P = require('../plan.cjs'), GD = require('../ground.cjs'), GR = require('../groups.cjs'), HERE = path.resolve(__dirname, '..');
const memo = new Map(), once = (k, f) => { if (!memo.has(k)) memo.set(k, f()); return memo.get(k); };
const ground = (k) => once('d' + k, () => GD.draw(k).L.finish().day), group = (k) => once('g' + k, () => { const q = GR.draw(k); q.L.finish(); return q; });
const building = (k) => once('b' + k, () => { const f = path.join(HERE, 'buildings', k + '.cjs'); if (!fs.existsSync(f)) return null; const b = require(f), L = b.draw(); L.finish(); return { b, L }; });
const TODAYS = [];
/* win: only what can show in it is drawn */
function world(win, o = {}) { const inn = (x, y, m = 9) => x > win.x0 - m && x < win.x0 + win.w + m && y > win.y0 - m && y < win.y0 + win.h + m, w = !!o.winter, r = { mode: o.mode, winter: w, fest: o.fest, people: o.people, boxes: o.boxes, ground: [], things: [], lamps: [] };
  for (const k of [0, 1, 2, 3]) for (const [key, x, y] of P.ground) if (GD.PIECES[key].lay === k && inn(x, y, 26)) r.ground.push([ground(key), x, y]);
  if (w && P.winter) for (const [key, x, y] of P.winter) if (inn(x, y, 14)) { if (GD.PIECES[key].blocks) { const q = GD.draw(key); q.L.finish(); r.things.push({ L: q.L, px: q.px, x, y }); } else r.ground.push([ground(key), x, y]); }
  for (let t of P.things) { if (!inn(t.x, t.y, 12)) continue; const g = GR.GROUPS[t.k]; if (w ? (g.summer || t.out) : g.winter) continue; if (g.fest && !o.fest) continue; if (o.closed && t.k === 'cartNest') t = Object.assign({}, t, { k: 'cartsChained' }); const q = group(t.k); r.things.push({ L: q.L, px: q.px, x: t.x, y: t.y }); for (const [dx, h] of g.lamps || []) r.lamps.push({ x: t.x + dx * 1.6, y: t.y - 1.2, colour: '#eaf4ff', reach: 8.6, strength: 0.62 }); }
  for (const [k, spec, x, y] of P.FLORA) if (inn(x, y, 14)) r.things.push(S.thing(S.tree(k, spec, w), x, y, { sh: spec.stage === 'young' ? 16 : 24 })); for (const [k, x, y] of P.SHRUBS) if (inn(x, y, 6)) r.things.push(S.thing(S.plant(k, {}, w), x, y, { sh: 14 }));
  for (const k of ['grocery', 'hardware', 'pylon', 'canopy', 'shed', 'gatehouse']) { const q = building(k); if (!q) { if (k === 'hardware') TODAYS.push(k); continue; } const b = q.b, [X, Y] = b.at; if (!inn(X, Y, 34)) continue; r.things.push({ L: q.L, px: b.pivot, x: X, y: Y, sort: Y + b.sort }); for (const l of q.L.lamps || []) r.lamps.push({ x: X + l.atM[0], y: Y + l.atM[1] * 0.766 - 0.4 * l.heightM, colour: l.colour, reach: l.reachM, strength: l.strength }); }
  return r; }
const see = (win, o) => S.scene(win, world(win, o));
module.exports = { world, see, ground, group, building };
