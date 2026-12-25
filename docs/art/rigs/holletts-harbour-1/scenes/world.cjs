'use strict';
/* world.cjs: lays the region into a scene from the plan and the placement lists (place/*.cjs), the same numbers the lists for the game are made of.
     const W = require('./world.cjs'); W.all(s, { t: 11, season: 'summer', wx: 'day' })   s: a stage of lib/stage.cjs
   Heights: the ground is not lifted on the screen, so a wall's face hangs below its lip, and a boat beside a deck lies (deck - tide) x 0.766 m further down the map than her place on the chart. */
const fs = require('fs'), path = require('path'), P = require('../ground/places.cjs'), C = require('../lib/cells.cjs'), UP = .766, HERE = path.join(__dirname, '../place/');
const near = (s, x, y, w = 30, up = 32, down = 8) => { const [a, b, c, d] = s.box; return x > a - w && x < b + w && y > c - up && y < d + down; };
const H32 = (s) => { let h = 2166136261; for (const c of s) h = Math.imul(h ^ c.charCodeAt(0), 16777619); return h >>> 0; };
/* is a thing of a list there now? t: hours in pairs, over midnight allowed; season and wx: 'a|b' or '!a|b'; when: 'packet' only on the packet's day */
const is = (rule, v) => { const no = rule[0] === '!', k = (no ? rule.slice(1) : rule).split('|'); return k.includes(v) !== no; };
const on = (o, now) => { if (o.wx && !is(o.wx, now.wx)) return false; if (o.season && !is(o.season, now.season)) return false; if (o.when && !is(o.when, now.packet ? 'packet' : 'plain')) return false; return !o.t || o.t.some(([a, b]) => a <= b ? now.t >= a && now.t < b : now.t >= a || now.t < b); };
/* rock faces: hung from the lines ground/cliffs.cjs found. What is under the sea is not drawn; between the tides they are wet and weeded */
const CL = JSON.parse(fs.readFileSync(path.join(__dirname, '../ground/cliffs.json'))).cliffs, FC = new Map();
function cliffs(s) { for (const q of CL) { const p = q.points, a = p[0][0], b = p[p.length - 1][0]; if (b < s.box[0] - 1 || a > s.box[1] + 1 || !p.some((v, i) => v[1] > s.box[2] - 1 && v[1] - (q.lip[i] - q.foot[i]) * UP < s.box[3] + 1)) continue; const id = q.id + s.season + s.tide; let c = FC.get(id); if (!c) { const at = (x, k) => { const t = Math.max(0, Math.min(p.length - 1.001, (x - a) * 4)), i = Math.floor(t); return q[k][i] + (q[k][i + 1] - q[k][i]) * (t - i); }, foot = q.foot.reduce((u, v) => u + v, 0) / q.foot.length, sea = foot < s.tide; c = require('../lib/faces.cjs').along(p, (x) => Math.max(.1, at(x, 'lip') - Math.max(at(x, 'foot'), s.tide - .2)), { kind: 'dark', lip: Math.max(...q.lip) > 6.4 && H32(q.id) % 3 ? 'TurfLip_Edge' : false, season: s.season === 'winter' ? 'winter' : s.season, seed: +q.id.slice(10), tide: sea ? Math.max(0, 2.2 - (s.tide - .2)) : 0, weed: sea }); FC.set(id, c); }
  s.put(c, c.at ? c.at[0] : a, c.at ? c.at[1] : p[0][1], { flat: true, shadow: false }); } }
/* the buildings: a piece called after its lot. A stage's deck comes first, then its shed */
function buildings(s, now) { for (const l of P.lots) { const n = l.id.slice(8); if (!C.has(n) || !near(s, l.at[0], l.at[1], l.size[0] / 2 + 8, 34, 10)) continue; s.put(C.get(n), l.at[0], l.at[1], { z0: l.z }); } }
const lists = () => fs.readdirSync(HERE).filter(f => f.endsWith('.cjs')).sort();
/* everything of the placement lists. ep_ people have winter clothes under ew_ */
function things(s, now, warn) { for (const f of lists()) { let L; try { L = require(HERE + f); } catch (e) { if (!process.env.LOOSE) throw e; warn.add(f + ': ' + e.message.slice(0, 80)); continue; } if (L.lay) { L.lay(s, now, { on, near, C, P, UP }); continue; } for (const o of L.list || []) { if (!on(o, now) || !near(s, o.x, o.y, o.w || 9, 22, 6)) continue; let name = o.c; if (now.season === 'winter' && /^ep_/.test(name)) name = 'ew_' + name.slice(3); let c; try { c = C.get(name); } catch (e) { if (!process.env.LOOSE) throw e; warn.add(name + ': ' + e.message.slice(0, 60)); continue; } s.put(c, o.x, o.y, Object.assign({}, o.q, { out: o.lit === false || o.out || now.t >= 8 && now.t < 16 && now.wx === 'day' })); } } }
function all(s, now) { const warn = new Set(); cliffs(s); things(s, now, warn); buildings(s, now); for (const w of warn) console.log('  missing ' + w); }
module.exports = { all, cliffs, buildings, things, on, near, H32, CL };
