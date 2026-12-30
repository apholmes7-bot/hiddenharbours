#!/usr/bin/env node
/* Copied from rig13/tools/likeness.cjs (see README.md) and changed: the same score is also taken from behind (north and north-east), it takes
   pictures already drawn, so weather clothes can be scored too, and it writes nothing.
   Rig 13 kit: who reads as the same person at 1x. Every pair of data/people.v13.json, and the default player, by rig 12's own score
   (rig12/tools/likeness.cjs): 0.30 silhouette + 0.70 colour in three bands, the mean of the south and south-east views, idle frame 0.
   Beside it a HEAD score: how many of the 24 x 22 pixels round the head differ, as a share, so a changed face or haircut is counted
   where the first score hardly sees it.
     node tools/likeness.cjs          the gate and the worst pairs from ahead and from behind, everybody in their own clothes
     measure(pictures), score(A, B)   pictures: two of { W, H, rgba }, both of one side
     run()                            { pairs, gate }, each pair with its two sides */
'use strict';
const L = require('./load.cjs'), C = L.C;
const GATE = 0.62, W = { sil: 0.30, col: 0.70, bands: [[0.20, 0.3], [0.40, 0.4], [0.40, 0.3]], dE: 30 }, SIDES = { ahead: [4, 3], behind: [0, 1] };
const place = (w) => /^St Peters/.test(w) ? 'St Peters' : /Nine Mile/.test(w) ? 'Nine Mile Creek' : /golf/i.test(w) ? 'Heron View golf' : w;
const lab = (r, g, b) => { const f = (v) => { v /= 255; return v <= 0.04045 ? v / 12.92 : Math.pow((v + 0.055) / 1.055, 2.4); }, R = f(r), G = f(g), B = f(b), g3 = (t) => t > 0.008856 ? Math.cbrt(t) : 7.787 * t + 16 / 116;
  const x = g3((0.4124 * R + 0.3576 * G + 0.1805 * B) / 0.95047), y = g3(0.2126 * R + 0.7152 * G + 0.0722 * B), z = g3((0.0193 * R + 0.1192 * G + 0.9505 * B) / 1.08883); return [116 * y - 16, 500 * (x - y), 200 * (y - z)]; };
function measure(pics) { return pics.map((r) => { const N = r.W * r.H, mask = new Uint8Array(N); let y0 = r.H, y1 = -1;
  for (let i = 0; i < N; i++) if (r.rgba[i * 4 + 3]) { mask[i] = 1; const y = (i / r.W) | 0; if (y < y0) y0 = y; if (y > y1) y1 = y; }
  const h = y1 - y0 + 1, cuts = [y0, y0 + Math.round(h * 0.20), y0 + Math.round(h * 0.60), y1 + 1], bands = [];
  for (let b = 0; b < 3; b++) { let R = 0, G = 0, B = 0, n = 0; for (let y = cuts[b]; y < cuts[b + 1]; y++) for (let x = 0; x < r.W; x++) { const i = y * r.W + x; if (!mask[i]) continue; R += r.rgba[i * 4]; G += r.rgba[i * 4 + 1]; B += r.rgba[i * 4 + 2]; n++; } bands.push(n ? lab(R / n, G / n, B / n) : [0, 0, 0]); }
  return { mask, bands, y0, rgba: r.rgba, W: r.W, H: r.H }; }); }
function score(A, B) { let s = 0, hd = 0; for (let v = 0; v < A.length; v++) { const a = A[v], b = B[v]; let both = 0, any = 0; for (let i = 0; i < a.mask.length; i++) { if (a.mask[i] && b.mask[i]) both++; if (a.mask[i] || b.mask[i]) any++; }
    let col = 0; W.bands.forEach(([, w], k) => { const p = a.bands[k], q = b.bands[k]; col += w * Math.max(0, 1 - Math.hypot(p[0] - q[0], p[1] - q[1], p[2] - q[2]) / W.dE); });
    s += W.sil * (any ? both / any : 0) + W.col * col;
    let n = 0; for (let y = 0; y < 20; y++) for (let x = 28; x < 52; x++) { const i = ((y + a.y0) * a.W + x) * 4, j = ((y + b.y0) * b.W + x) * 4; if (a.rgba[i + 3] !== b.rgba[j + 3] || (a.rgba[i + 3] && (a.rgba[i] !== b.rgba[j] || a.rgba[i + 1] !== b.rgba[j + 1] || a.rgba[i + 2] !== b.rgba[j + 2]))) n++; } hd += n; }
  return { score: s / A.length, head: hd / A.length }; }
const draw = (b, side) => SIDES[side].map((dir) => { const r = C.render({ build: b, clip: 'idle', frame: 0, dir }); return { W: r.W, H: r.H, rgba: r.rgba.slice() }; });
function run() { const rows = L.PEOPLE.map((r) => ({ key: r.key, b: L.dress(r.key) })); rows.push({ key: 'player', b: Object.assign(C.normBuild('fisher', { headSize: 'big' }), { preset: null }) });
  const M = rows.map((r) => ({ ahead: measure(draw(r.b, 'ahead')), behind: measure(draw(r.b, 'behind')) })), pairs = [], r3 = (v) => Math.round(v * 1000) / 1000;
  for (let i = 0; i < rows.length; i++) for (let j = i + 1; j < rows.length; j++) { const f = score(M[i].ahead, M[j].ahead), k = score(M[i].behind, M[j].behind); pairs.push({ a: rows[i].key, b: rows[j].key, ahead: r3(f.score), behind: r3(k.score), worst: r3(Math.max(f.score, k.score)), head_px: Math.round(f.head), ours: L.NEW.includes(rows[i].key) || L.NEW.includes(rows[j].key) }); }
  pairs.sort((x, y) => y.worst - x.worst); return { pairs, gate: pairs.filter((p) => p.ours && p.worst >= GATE), GATE }; }
module.exports = { run, measure, score, lab, SIDES, GATE };
if (require.main === module) { const T = run(), O = T.pairs.filter((p) => p.ours), say = (p) => p.a + '/' + p.b + ' ' + p.ahead + ' ahead ' + p.behind + ' behind'; console.log('gate ' + GATE + ', pairs with one of ours: ' + (T.gate.map(say).join(', ') || 'clear')); console.log('nearest:\n  ' + O.slice(0, 16).map(say).join('\n  ')); }
