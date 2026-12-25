'use strict';
/* kinds.cjs: what the ground is made of, at any place. kindAt(x, y, z) -> [the game's kind, its strength 0-255, the picture's kind, the picture's strength 0-1].
   The game's 24 kinds have no grey stone and no black tide line yet; the picture's kinds do (lib/ground.cjs, grey: and black:). See the intake for what is asked. */
const P = require('./places.cjs'), F = require('./field.cjs'), { vn, lined, clamp, inside } = F, C = P.cove;
const mix = (x, y, a, b, s) => clamp(.5 + 1.25 * (.65 * vn(x / a, y / b, s) + .35 * vn((x + y) / (a * .4), (y - x) / (b * .5), s + 1) - .5), 0, 1);
/* a way bent smooth, a point a metre, so that what is drawn and what is trodden in the snow are the same line */
function bend(p) { const o = [], n = p.length; for (let i = 0; i + 1 < n; i++) { const a = p[Math.max(0, i - 1)], b = p[i], c = p[i + 1], d = p[Math.min(n - 1, i + 2)], L = Math.max(1, Math.round(Math.hypot(c[0] - b[0], c[1] - b[1]))); for (let k = 0; k < L; k++) { const t = k / L, f = q => .5 * (2 * b[q] + (c[q] - a[q]) * t + (2 * a[q] - 5 * b[q] + 4 * c[q] - d[q]) * t * t + (3 * b[q] - a[q] - 3 * c[q] + d[q]) * t * t * t); o.push([+f(0).toFixed(2), +f(1).toFixed(2)]); } } o.push(p[n - 1]); return o; }
const ways = C.paths.map(p => ({ id: p.id, w: p.width, pts: bend(p.pts) })), road = { id: C.road.id, w: 2.2, pts: bend(C.road.pts) }, brook = bend(C.brook.pts), mouth = C.brook.pts[0];
const near = (x, y, p, r) => { let a = 1e9, b = -1e9, c = 1e9, d = -1e9; if (!p.box) { for (const q of p) { a = Math.min(a, q[0]); b = Math.max(b, q[0]); c = Math.min(c, q[1]); d = Math.max(d, q[1]); } Object.defineProperty(p, 'box', { value: [a, b, c, d] }); } const B = p.box; return x > B[0] - r && x < B[1] + r && y > B[2] - r && y < B[3] + r; };
/* where the brook has dropped its sand and gravel: a fan along the shore, not a button */
const fan = (x, y) => Math.hypot((x - mouth[0] - 2) / 15, (y - mouth[1] - 1.5) / 7);
/* the dooryard: what feet and a goat's grandmother left of the heath. Rough grass before the house, thinning to rock */
const yard = (x, y) => Math.min(Math.hypot((x - 1281) / 11, (y + 1807.4) / 5.4), Math.hypot((x - 1304) / 7, (y + 1807.6) / 3.4));
const DEEP = { sand: ['Ripple', 255, '9:silt', .5], mud: ['Silt', 255, '9:silt', .5], shell: ['Shingle', 255, 'grey:shingle', .4], grey: ['Mud', 255, '9:silt', .5], hole: ['Mud', 255, '9:silt', .9], rock: ['Irishmoss', 255, 'grey:shelf', .4], stones: ['Talus', 255, 'grey:talus', .4] };
function rock(x, y) { const n = mix(x, y, 5, 3.4, 171), z = F.height(x, y); return z < -4 ? ['Shelf', 255, 'grey:shelf', .4] : z < .6 + n ? ['Rockweed', 255, 'grey:rockweed', n > .4 ? .85 : .4] : z < 2.5 ? ['Ledge', 255, 'black:ledge', .4 + n * .5] : ['Ledge', 255, 'grey:ledge', .15 + n * .8]; }
function kindAt(x, y, z) {
  if (y > -1500) return z > -6 && Math.hypot(x - P.birdrock.at[0], y - P.birdrock.at[1]) < 60 ? rock(x, y) : DEEP[F.bottom(x, y, z)];
  if (z < -8) return DEEP[F.bottom(x, y, z)];
  const n = vn(x / 2.6, y / 1.7, 71) - .5, n2 = mix(x, y, 6, 4, 73), n3 = mix(x, y, 3, 2.2, 79), pool = x < 1352 && y < -1812, b = near(x, y, brook, 24) ? fan(x, y) + n * .5 : 9;
  if (z < -1.7 + n * .8) return b < 1.4 ? ['Sand', 255, 'grey:sand', .4] : pool || z < -4.5 + n ? ['Silt', 255, 'grey:silt', n2 > .6 ? .8 : .4] : n2 > .78 ? ['Irishmoss', 255, 'grey:irishmoss', .2] : ['Shelf', 255, 'grey:shelf', .4];
  if (b < 1 && z < 3) return z < .75 + n * 1.2 ? ['Sand', 255, 'grey:sand', .4] : z < 1.9 + n * .9 ? ['Shingle', 255, 'grey:shingle', .3 + n3 * .4] : ['Shingle', 255, 'grey:shingle', .95];
  if (z < .35 + n * 1.2) return ['Rockweed', 255, 'grey:rockweed', n2 > .34 ? .85 : .4];
  if (z < 1.25 + n * .8) return ['Rockweed', 255, 'grey:rockweed', .12];
  if (z < 2.35 + n * .55) return ['Ledge', 255, 'black:ledge', .2 + n2 * .8];
  const inC = x > 1250 && x < 1345 && y > -1830, wood = !(inC && inside(x, y, C.clearing));
  if (near(x, y, brook, 3) && lined(x, y, brook) < 1.5 + n) return ['Shingle', 255, 'grey:shingle', .4];
  if (inC) { const g = yard(x, y) + n * .5; if (g < .55) return ['Grass', 128, 'grass', .5]; if (g < 1 && n2 > .3) return ['Grass', 48, 'grass', .15]; }
  if (z < 3 + n * .9) return ['Ledge', 255, 'grey:ledge', .15 + n2 * .8];
  if (!wood) { const t = inside(x, y, C.burnt.poly) ? .12 : 0; if (n3 > .60 + t && z < 4.6) return ['Ledge', 255, 'grey:ledge', .2 + n2 * .6]; return n2 > .5 ? ['Heath', 128, 'heath', .5] : ['Heath', 255, 'heath', .9]; }
  if (n3 > .84 && z < 5) return ['Ledge', 255, 'grey:ledge', .2]; if (z < 3.5 + n * .8) return ['Heath', n2 > .5 ? 128 : 255, 'heath', n2 > .5 ? .5 : .9];
  return n2 > .56 ? ['Woodsfloor', 255, 'woodsfloor', .95] : n2 < .2 ? ['Heath', 255, 'heath', .95] : ['Woodsfloor', 128, 'woodsfloor', .5]; }
module.exports = { kindAt, mix, bend, ways, road, brook, fan, yard, near };
