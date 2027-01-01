'use strict';
/* snow.cjs: where snow lies on a picture and in what order it goes. The game's own form (Resources/HouseSnow, tools/rig-recipes/house-snow.cjs): one grey byte a
   pixel, the low six bits the cover at which the pixel turns white (0 never), the top two its tone. Where a house still shows a face it has in the game's picture, the
   game's own byte is kept, so nothing on the roof jumps from one step to the next; what this kit adds gets its byte by the same law. */
const fs = require('fs'), path = require('path'), F = require('./families.cjs'), D = F.D; const fl = Math.floor;
const sc = (x, y) => { let n = Math.imul(x, 374761393) + Math.imul(y, 668265263); n = Math.imul(n ^ (n >>> 13), 1274126177); return ((n ^ (n >>> 16)) >>> 0) / 4294967296; };
const keep = (x, y) => { const a = fl(x), b = fl(y), u = x - a, v = y - b, m = (l, r, t) => l + t * (r - l); return m(m(sc(a, b), sc(a + 1, b), u), m(sc(a, b + 1), sc(a + 1, b + 1), u), v); };
const todays = new Map(); const today = (key) => { if (!todays.has(key)) { const j = F.job(key), g = j.today ? F.picture(j) : null; todays.set(key, g && g.snow ? Object.assign({}, g, { py: g.py - F.shift(key) }) : null); } return todays.get(key); };
/* a bare stovepipe through the roof smokes too, though nothing is laid over it when the house sleeps */
const pipe = (h) => { const P = h.faces.filter(f => /spIron/.test(f.mat) && Math.abs(f.P.reduce((a, p) => a + p[0], 0) / f.P.length) > 1.2 && Math.min(...f.P.map(p => p[2])) > 6).flatMap(f => f.P); return P.length ? [{ e0: Math.min(...P.map(p => p[0])), e1: Math.max(...P.map(p => p[0])), n0: Math.min(...P.map(p => p[1])), n1: Math.max(...P.map(p => p[1])), z: Math.max(...P.map(p => p[2])) }] : []; };
/* o: the step's picture with own[] (which face each pixel shows), r: its drawing. Somebody who lives there sweeps the way to the door */
function of(o, r, d, hk) { const K = d.g.h.chimneys.length ? d.g.h.chimneys : pipe(d.g.h), s = D.snowOf(r.fr), out = new Uint8Array(o.w * o.h), g = today(hk), r0 = F.draw(hk, null), home = !/boarded|moving/.test(o.step), dr = d.g.h.door, door = home && dr && !dr.hidden ? dr : null, Z = r.fr.gb.Z;
  for (let y = 0; y < o.h; y++) for (let x = 0; x < o.w; x++) { const k = y * o.w + x; if (!o.rgba[k * 4 + 3]) continue; const X = x + r.dx, Y = y + r.dy; if (X < 0 || Y < 0 || X >= r.fr.W || Y >= r.fr.H) continue; const i = Y * r.fr.W + X; let v = r.fr.gb.a[i] ? s[i] : 0;
    if (g && o.own[k] >= 0 && F.faceAt(r0, x - r.px + r0.px, y - r.py + r0.py) === o.own[k]) { const a = x - r.px + g.px, b = y - r.py + g.py; if (a >= 0 && b >= 0 && a < g.w && b < g.h && g.rgba[(b * g.w + a) * 4 + 3]) v = g.snow[b * g.w + a]; }
    /* a stack that smokes keeps itself clear; a cold one is as white as the roof, also where the game's own picture leaves it bare */
    if (K.length) { const e = (x + 0.5 - r.px) / 32, z = r.fr.gb.a[i] ? Z[i] : 0, n = ((r.py - y - 0.5) / 32 - z * 0.766) / 0.6428; for (const c of K) { const far = Math.max(c.e0 - e, e - c.e1, 0), fn = Math.max(c.n0 - n, n - c.n1, 0); if (home ? far < 0.12 && fn < 0.12 && z > c.z - 0.9 : far < 1.3 && fn < 1.6 && z > c.z - 4) { v = home ? 0 : v || s[i]; break; } } }
    if (v && door) { const e = (x + 0.5 - r.px) / 32, z = Z[i], n = ((r.py - y - 0.5) / 32 - z * 0.766) / 0.6428, on = door.facing > 0.3 ? Math.abs(e - door.e) < 0.4 + 0.1 * sc(9, y >> 2) && n < door.n + 0.1 : false; if (on && z < door.z0 + 0.12) v = 0; }
    if (v && home && o.night[k * 4 + 3]) v = 0; out[k] = v; } return out; }
/* flat things on the ground, drawn without a model. late: trodden, so it goes white last */
const flat = (s, late) => { const out = new Uint8Array(s.w * s.h); for (let y = 0; y < s.h; y++) for (let x = 0; x < s.w; x++) if (s.rgba[(y * s.w + x) * 4 + 3]) out[y * s.w + x] = Math.max(1, Math.min(63, Math.round(4 + (late || 0) + 25 * keep(x / 34, y / 16) + 8 * sc(x >> 3, y >> 2) + 4 * sc(x, y)))); return out; };
/* what the game's shader shows at a cover of 0 to 1, for the sheets and scenes */
const WHITE = [[236, 241, 245], [214, 224, 232], [186, 201, 215], [160, 178, 197]], lay = (a, m, cover) => { const o = new Uint8Array(a.rgba); for (let i = 0; i < m.length; i++) { const v = m[i] & 63; if (v && v <= cover * 63 && o[i * 4 + 3]) o.set(WHITE[m[i] >> 6], i * 4); } return { w: a.w, h: a.h, rgba: o }; };
const read = (PNG, f) => { const a = PNG.read(f), m = new Uint8Array(a.w * a.h); for (let i = 0; i < m.length; i++) m[i] = a.rgba[i * 4]; return m; };
module.exports = { of, pipe, flat, lay, read, today };
