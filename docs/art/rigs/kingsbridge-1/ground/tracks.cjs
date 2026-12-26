'use strict';
/* tracks.cjs: rails as a train would have to run them. A track is a start, a heading and a list of runs: ['s', metres] straight, ['a', radius, degrees] an arc (plus turns left, against the clock).
   Everything is in map metres, as the game measures the ground. lay() gives a point every half metre with its heading; the rails, the ballast, the check and the little train in the game all read these points. */
const D = Math.PI / 180, r3 = (v) => Math.round(v * 1000) / 1000;
function lay(start, head, ops, step = .5) { let [x, y] = start, h = head, s = 0; const pts = [[x, y, h, 0]], push = () => pts.push([r3(x), r3(y), r3(h), r3(s)]); let minR = Infinity;
  for (const o of ops) { if (o[0] === 's') { const n = Math.max(1, Math.round(o[1] / step)), d = o[1] / n; for (let i = 0; i < n; i++) { x += Math.cos(h * D) * d; y += Math.sin(h * D) * d; s += d; push(); } }
    else { const [, R, a] = o, L = R * Math.abs(a) * D, n = Math.max(1, Math.round(L / step)), da = a / n; if (Math.abs(a) > .01) minR = Math.min(minR, R); for (let i = 0; i < n; i++) { const c = 2 * R * Math.sin(Math.abs(da) * D / 2), m = h + da / 2; x += Math.cos(m * D) * c; y += Math.sin(m * D) * c; h += da; s += R * Math.abs(da) * D; push(); } } }
  return { pts, minR, length: r3(s), end: [r3(x), r3(y)], head: r3(h) }; }
/* two arcs that carry a track sideways by dy and leave it as it was; the angle comes from the radius */
const bend = (dy, R) => { const a = Math.acos(1 - Math.abs(dy) / (2 * R)) / D, k = Math.sign(dy); return [['a', R, k * a], ['a', R, -k * a]]; };
const bendLength = (dy, R) => 2 * R * Math.sin(Math.acos(1 - Math.abs(dy) / (2 * R)));
module.exports = { lay, bend, bendLength };
