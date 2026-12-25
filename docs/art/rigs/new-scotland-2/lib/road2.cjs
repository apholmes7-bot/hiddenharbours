'use strict';
/* the road kit (road-path-kit-v4) as this city needs it. The kit draws one picture at a time: it numbers its stones by a route's place in the list it is given, and takes its ragged edges from the picture's
   own corner, so two neighbouring pictures do not quite meet. Here the kit's file is read as it is, a few words of it are changed in memory, and nothing is written: every route brings its own number (`num`),
   and ORG is the picture's corner in the pixels of the whole city. A word that is no longer found stops the work. */
const fs = require('fs'), path = require('path'), K = require('./kit2.cjs'), FILE = path.join(__dirname, '../../road-path-kit-v4/roadPathRig4.js');
let s = fs.readFileSync(FILE, 'utf8'); const put = (a, b, n) => { const k = s.split(a).length - 1; if (k !== (n || 1)) throw Error(`the road kit has changed: ${k} times "${a}"`); s = s.split(a).join(b); }, NUM = '(q.num != null ? q.num : q.k)';
put('q.seed = (seed | 0) + k * 131 + 17;', 'q.seed = (seed | 0) + (r.num != null ? r.num : k) * 131 + 17;');
put('vn(s / 90, q.k * 3.1, sd + 5)', `vn(s / 90, ${NUM} * 3.1, sd + 5)`); put('fb(px / 5.5, py / 5.5, sd + 7)', 'fb((px + ORG[0]) / 5.5, (py + ORG[1]) / 5.5, sd + 7)');
put('const M = PPM, k = q.k;', `const M = PPM, k = ${NUM};`); put('hash2(c, q.k, q.seed + 80)', `hash2(c, ${NUM}, q.seed + 80)`); put('hi(c, q.k, 82)', `hi(c, ${NUM}, 82)`); put('(q.k & 255)', `(${NUM} & 255)`);
put('hi(Math.floor(s / 300), q.k, 12)', `hi(Math.floor(s / 300), ${NUM}, 12)`); put('q.k + 13)', `${NUM} + 13)`, 2); put('hi(j, q.k, 14)', `hi(j, ${NUM}, 14)`); put('q.k, q.seed + 61)', `${NUM}, q.seed + 61)`, 2); put('q.k, q.seed + 62)', `${NUM}, q.seed + 62)`);
put('const q = net.routes[rid[i]], x = i % W, y = (i / W) | 0, s = S[i]', 'const q = net.routes[rid[i]], x = i % W + ORG[0], y = ((i / W) | 0) + ORG[1], s = S[i]'); put('hash2(x, y, 491)', 'hash2(x + ORG[0], y + ORG[1], 491)'); put('hash2(x, y, 492)', 'hash2(x + ORG[0], y + ORG[1], 492)'); put('hash2(x, fy, 481)', 'hash2(x + ORG[0], fy, 481)');
put('const x = new Float32Array(nS), y = new Float32Array(nS), s = new Float32Array(nS)', 'const x = new Float64Array(nS), y = new Float64Array(nS), s = new Float64Array(nS)');
/* three wishes a way may bring: `within` [x0, x1, y0, y1] in metres of the region cuts it off square, `prc` is its rank against another carriage, `plain` leaves out the wheel tracks of a gravel yard */
put('if (best > cut) continue;', 'if (best > cut) continue; if (q.within) { const X = (x + ORG[0] + .5) / PPM - 480, Y = 280 - (y + ORG[1] + .5) / PPM, w = q.within; if (X < w[0] || X >= w[1] || Y < w[2] || Y >= w[3]) continue; }');
put('if (st > ws || (st === ws && q.pri > wp)) {', 'const rank = (r, foe) => foe === 1 && r.prc != null ? r.prc : r.pri; if (st > ws || (st === ws && rank(q, wr) > rank(wq, _b.role))) {');
put('if (!sh) for (const tq of', 'if (!sh && !q.plain) for (const tq of');
/* the blur: each place summed by itself, not carried along from the picture's edge */
put('T[o + x] = s * k; s += A[o + Math.min(W - 1, x + r + 1)] - A[o + Math.max(0, x - r)]; }', 's = 0; for (let d = -r; d <= r; d++) s += A[o + clamp(x + d, 0, W - 1)]; T[o + x] = s * k; }');
put('B[y * W + x] = s * k; s += T[Math.min(H - 1, y + r + 1) * W + x] - T[Math.max(0, y - r) * W + x]; }', 's = 0; for (let d = -r; d <= r; d++) s += T[clamp(y + d, 0, H - 1) * W + x]; B[y * W + x] = s * k; }');
/* loose stones: numbers enough for all of them, so that no two far apart share a glint */
put('(hi(x >> 1, y, sd + 44) % 60000)', '(hi(x >> 1, y, sd + 44) % 2147480000)');
put('root.RoadKit4 = { PPM,', 'root.RoadKit4 = { ORG, PPM,'); put("(function (root) {", "(function (root) { const ORG = [0, 0];");
const was = K.RoadKit4; K.run(s, 'roadPathRig4.js, for one city'); module.exports = K.RoadKit4; K.RoadKit4 = was;
