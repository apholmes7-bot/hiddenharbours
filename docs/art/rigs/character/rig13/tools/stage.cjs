/* Rig 13 kit: a stage. Several people and things in one picture, each person drawn exactly as the game would draw them (own cell, own heading,
   whole-pixel place) and put together by depth, so who is in front is the depth's answer and not a guess.
     draw({ people:[{ build, clip, frame, at:[x,y,z], heading, opts, look }], props:[{ name, opts, at, R }], view, W, H, ox, oy, ground, marks })
   Scene metres: x east, y north, z up; heading in degrees clockwise from north; view turns the whole scene (0 = north up the picture). */
'use strict';
const { C, KIT, run } = require('./load.cjs'), D = require('./draw.cjs'), path = require('path'), fs = require('fs');
const LP = path.join(KIT, 'Art', 'lifeProps.js'); if (!globalThis.LifeProps && fs.existsSync(LP)) run(LP);
const P0 = { x: 40, y: 90 }, S = 32, SE = Math.sin(40 * Math.PI / 180), CE = Math.cos(40 * Math.PI / 180);
const place = (p, view) => { const a = view * Math.PI / 180, x = p[0] * Math.cos(a) + p[1] * Math.sin(a), y = -p[0] * Math.sin(a) + p[1] * Math.cos(a); return { sx: x * S, sy: -(y * SE + p[2] * CE) * S, d: y * CE - p[2] * SE }; };
function draw(o) { const W = o.W || 96, H = o.H || 96, ox = o.ox == null ? W >> 1 : o.ox, oy = o.oy == null ? H - 12 : o.oy, view = o.view || 0, img = D.mk(W, H, D.hex(D.GROUND[o.ground || 'wharf'][0])), z = new Float32Array(W * H).fill(Infinity), who = new Int16Array(W * H).fill(-1);
  const px = (x, y, c) => { const d = (y * W + x) * 4; img.rgba[d] = c[0]; img.rgba[d + 1] = c[1]; img.rgba[d + 2] = c[2]; };
  if (o.marks !== false) { const c = D.hex(D.GROUND[o.ground || 'wharf'][1]), step = o.step || 0.25, n = 24; for (let i = -n; i <= n; i++) for (let j = -n; j <= n; j++) { const q = place([i * step, j * step, 0], view), X = Math.round(ox + q.sx), Y = Math.round(oy + q.sy); if (X >= 0 && Y >= 0 && X < W && Y < H) { px(X, Y, c); if (!(i % 4) && !(j % 4)) for (const [a, b] of [[1, 0], [-1, 0], [0, 1]]) if (X + a >= 0 && X + a < W && Y + b < H) px(X + a, Y + b, c); } } }
  const lay = (r, x0, y0, d0, id) => { for (let y = 0; y < r.H; y++) for (let x = 0; x < r.W; x++) { const i = y * r.W + x; if (!r.rgba[i * 4 + 3]) continue; const X = x0 + x, Y = y0 + y; if (X < 0 || Y < 0 || X >= W || Y >= H) continue; const k = Y * W + X, d = r.dep[i] + d0; if (d >= z[k]) continue; z[k] = d; who[k] = id; px(X, Y, [r.rgba[i * 4], r.rgba[i * 4 + 1], r.rgba[i * 4 + 2]]); } };
  (o.people || []).forEach((p, n) => { const r = C.render({ build: p.build, clip: p.clip, frame: p.frame || 0, u: p.u, yaw: view + (p.heading || 0), opts: p.opts, look: p.look }), q = place(p.at || [0, 0, 0], view); lay(r, Math.round(ox + q.sx) - P0.x, Math.round(oy + q.sy) - P0.y, q.d, n); });
  if (o.props && o.props.length) { const cam = C.camOf({ yaw: view }); cam.W = W; cam.H = H; cam.cx = ox; cam.cy = oy; o.props.forEach((p, n) => { const b = globalThis.LifeProps.build(p.name, p.opts), R = p.R || [1, 0, 0, 0, 1, 0, 0, 0, 1], at = p.at || [0, 0, 0];
    const F = b.faces.map((f) => Object.assign({}, f, { v: f.v.map((v) => [0, 1, 2].map((i) => R[i * 3] * v[0] + R[i * 3 + 1] * v[1] + R[i * 3 + 2] * v[2] + at[i])) })); lay(C.paint(F, cam, b.mats, {}), 0, 0, -(p.nudge || 0), 100 + n); }); }
  img.who = who; return img; }
/* a strip: one row per view, one column per frame of scene(frame, view) -> draw options */
function strip(rows, sc, bg) { const cw = rows[0][0].W, ch = rows[0][0].H, g = D.mk(Math.max(...rows.map((r) => r.length)) * (cw + 2) - 2, rows.length * (ch + 2) - 2, bg || [40, 44, 46]); rows.forEach((r, j) => r.forEach((c, i) => D.blit(g, c, i * (cw + 2), j * (ch + 2)))); return D.scale(g, sc || 1); }
/* a figure-frame point of an actor in the scene */
const toScene = (a, p) => { const h = (a.heading || 0) * Math.PI / 180, at = a.at || [0, 0, 0]; return [p[0] * Math.cos(h) + p[1] * Math.sin(h) + at[0], -p[0] * Math.sin(h) + p[1] * Math.cos(h) + at[1], p[2] + at[2]]; };
const rotTo = (a, R) => { const h = (a.heading || 0) * Math.PI / 180, c = Math.cos(h), s = Math.sin(h), H = [c, s, 0, -s, c, 0, 0, 0, 1], o = []; R = Array.isArray(R[0]) ? [].concat(...R) : R; for (let i = 0; i < 3; i++) for (let j = 0; j < 3; j++) o.push(H[i * 3] * R[j] + H[i * 3 + 1] * R[3 + j] + H[i * 3 + 2] * R[6 + j]); return o; };
module.exports = { draw, strip, place, toScene, rotTo, D, C };
