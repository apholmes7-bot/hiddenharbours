'use strict';
/* held.cjs: shovel and hatchet for the hand, in rig 13's own colours (YardProps.MATS). held(name, tool) takes the clip's `pins.tool` and gives faces in the figure's metres:
   the same call as held() in a-place-of-your-own-1/bake-work.cjs, so it takes its place there. The shovel has the measures and parts of the game's shovelIsoRig.js. */
const cross = (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]], sub = (a, b) => a.map((x, i) => x - b[i]), dot = (a, b) => a.reduce((s, x, i) => s + x * b[i], 0);
/* a solid between two four-cornered ends, faces turned outward */
function solid(mat, A, B) { const mid = [0, 1, 2].map((i) => [...A, ...B].reduce((s, p) => s + p[i], 0) / 8); return [A, B, ...[0, 1, 2, 3].map((i) => [A[i], A[(i + 1) % 4], B[(i + 1) % 4], B[i]])].map((v) => ({ v: dot(cross(sub(v[1], v[0]), sub(v[2], v[0])), sub(v[0], mid)) < 0 ? v.slice().reverse() : v, mat, b: 0, db: 0, part: 'prop', group: null })); }
/* roll: the hatchet is turned a little in the fist, or from the front its head would be a line one pixel wide */
/* along the tool y (from the grip to the working end), x to its side, z: the way a hatchet's edge looks, and the shovel's back */
const PARTS = { shovel: { up: 0.375, down: 0.665 }, hatchet: { butt: 0.10, len: 0.34, head: 0.285, edge: 0.155, roll: 0.6 } };
function bar(q, mat, y0, y1, w0, d0, w1, d1, x, z) { const e = (y, w, d) => [[-1, -1], [1, -1], [1, 1], [-1, 1]].map(([i, j]) => q((x || 0) + i * w / 2, y, (z || 0) + j * d / 2)); return solid(mat, e(y0, w0, d0), e(y1, w1 == null ? w0 : w1, d1 == null ? d0 : d1)); }
function held(name, t) { const p = t.pitch * Math.PI / 180, y = t.yaw * Math.PI / 180, go = [Math.sin(y) * Math.cos(p), Math.cos(y) * Math.cos(p), Math.sin(p)], side = [Math.cos(y), -Math.sin(y), 0], d0 = cross(go, side), a = name === 'hatchet' ? PARTS.hatchet.roll : 0, s0 = side.slice(), dn = d0.map((x, i) => x * Math.cos(a) + s0[i] * Math.sin(a)); side.forEach((x, i) => { side[i] = x * Math.cos(a) - d0[i] * Math.sin(a); }); const q = (a, b, c) => t.grip.map((g, i) => g + side[i] * a + go[i] * b + dn[i] * c);
  if (name === 'hatchet') { const h = PARTS.hatchet, a = h.head - 0.035, b = h.head + 0.035, cheek = (z, ya, yb, w) => [[-w, ya], [w, ya], [w, yb], [-w, yb]].map(([i, j]) => q(i, j, z));
    return [].concat(bar(q, 'yp_new', -h.butt, h.len, 0.036, 0.046), solid('yp_iron', cheek(-0.045, a, b, 0.024), cheek(0.05, a, b, 0.024)), solid('yp_steel', cheek(0.05, a - 0.005, b + 0.005, 0.02), cheek(h.edge, a - 0.06, b + 0.04, 0.008))); }
  // from the upper hand to the blade's tip is the clip's own length; the grip's bow sits in that hand
  const back = t.grip2 ? Math.hypot(...sub(t.grip2, t.grip)) : PARTS.shovel.up - 0.08, end = t.len - back;
  return [].concat(bar(q, 'yp_new', -back + 0.03, end - 0.27, 0.042, 0.042), bar(q, 'yp_iron', -back - 0.085, -back - 0.05, 0.15, 0.035), bar(q, 'yp_iron', -back - 0.06, -back + 0.04, 0.03, 0.03, 0.03, 0.03, -0.06), bar(q, 'yp_iron', -back - 0.06, -back + 0.04, 0.03, 0.03, 0.03, 0.03, 0.06), bar(q, 'yp_iron', -back + 0.03, -back + 0.06, 0.13, 0.04, 0.05, 0.045),
    bar(q, 'yp_iron', end - 0.31, end - 0.23, 0.05, 0.05, 0.07, 0.04), bar(q, 'yp_tin', end - 0.25, end - 0.07, 0.17, 0.025, 0.20, 0.03), bar(q, 'yp_steel', end - 0.07, end, 0.20, 0.03, 0.10, 0.015)); }
module.exports = { held, PARTS };
