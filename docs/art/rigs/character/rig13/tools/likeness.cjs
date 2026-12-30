#!/usr/bin/env node
/* Rig 13 kit: who reads as the same person at 1x. Every pair of data/people.v13.json, and the default player, by rig 12's own score
   (rig12/tools/likeness.cjs): 0.30 silhouette + 0.70 colour in three bands, the mean of the south and south-east views, idle frame 0.
   Beside it a HEAD score: how many of the 24 x 22 pixels round the head differ, as a share, so a changed face or haircut is counted
   where the first score hardly sees it.
     node tools/likeness.cjs          the gate, the worst pairs, and data/likeness.v13.json
     require(...).run()               { pairs, gate } */
'use strict';
const fs = require('fs'), path = require('path'), L = require('./load.cjs'), C = L.C;
const GATE = 0.62, W = { sil: 0.30, col: 0.70, bands: [[0.20, 0.3], [0.40, 0.4], [0.40, 0.3]], dE: 30 }, VIEWS = [4, 3];
const place = (w) => /^St Peters/.test(w) ? 'St Peters' : /Nine Mile/.test(w) ? 'Nine Mile Creek' : /golf/i.test(w) ? 'Heron View golf' : w;
const lab = (r, g, b) => { const f = (v) => { v /= 255; return v <= 0.04045 ? v / 12.92 : Math.pow((v + 0.055) / 1.055, 2.4); }, R = f(r), G = f(g), B = f(b), g3 = (t) => t > 0.008856 ? Math.cbrt(t) : 7.787 * t + 16 / 116;
  const x = g3((0.4124 * R + 0.3576 * G + 0.1805 * B) / 0.95047), y = g3(0.2126 * R + 0.7152 * G + 0.0722 * B), z = g3((0.0193 * R + 0.1192 * G + 0.9505 * B) / 1.08883); return [116 * y - 16, 500 * (x - y), 200 * (y - z)]; };
function measure(build) { return VIEWS.map((d) => { const r = C.render({ build, clip: 'idle', frame: 0, dir: d }), N = r.W * r.H, mask = new Uint8Array(N); let y0 = r.H, y1 = -1;
  for (let i = 0; i < N; i++) if (r.rgba[i * 4 + 3]) { mask[i] = 1; const y = (i / r.W) | 0; if (y < y0) y0 = y; if (y > y1) y1 = y; }
  const h = y1 - y0 + 1, cuts = [y0, y0 + Math.round(h * 0.20), y0 + Math.round(h * 0.60), y1 + 1], bands = [];
  for (let b = 0; b < 3; b++) { let R = 0, G = 0, B = 0, n = 0; for (let y = cuts[b]; y < cuts[b + 1]; y++) for (let x = 0; x < r.W; x++) { const i = y * r.W + x; if (!mask[i]) continue; R += r.rgba[i * 4]; G += r.rgba[i * 4 + 1]; B += r.rgba[i * 4 + 2]; n++; } bands.push(n ? lab(R / n, G / n, B / n) : [0, 0, 0]); }
  return { mask, bands, y0, rgba: r.rgba, W: r.W, H: r.H }; }); }
function score(A, B) { let s = 0, hd = 0; for (let v = 0; v < VIEWS.length; v++) { const a = A[v], b = B[v]; let both = 0, any = 0; for (let i = 0; i < a.mask.length; i++) { if (a.mask[i] && b.mask[i]) both++; if (a.mask[i] || b.mask[i]) any++; }
    let col = 0; W.bands.forEach(([, w], k) => { const p = a.bands[k], q = b.bands[k]; col += w * Math.max(0, 1 - Math.hypot(p[0] - q[0], p[1] - q[1], p[2] - q[2]) / W.dE); });
    s += W.sil * (any ? both / any : 0) + W.col * col;
    let n = 0; for (let y = 0; y < 20; y++) for (let x = 28; x < 52; x++) { const i = ((y + a.y0) * a.W + x) * 4, j = ((y + b.y0) * b.W + x) * 4; if (a.rgba[i + 3] !== b.rgba[j + 3] || (a.rgba[i + 3] && (a.rgba[i] !== b.rgba[j] || a.rgba[i + 1] !== b.rgba[j + 1] || a.rgba[i + 2] !== b.rgba[j + 2]))) n++; } hd += n; }
  return { score: s / VIEWS.length, head: hd / VIEWS.length }; }
function run(asked) { const rows = L.PEOPLE.map((r) => { const b = L.dress(r.key); return { key: r.key, name: r.name, place: place(r.where), b: asked && r.ask ? Object.assign(C.normBuild(Object.assign({}, r.build, r.ask.clothes), r.person), { preset: null }) : b }; });
  rows.push({ key: 'player', name: 'The default player', place: '*', b: Object.assign(C.normBuild('fisher', { headSize: 'big' }), { preset: null }) });
  const M = rows.map((r) => measure(r.b)), pairs = [];
  for (let i = 0; i < rows.length; i++) for (let j = i + 1; j < rows.length; j++) { const same = rows[i].place === rows[j].place || rows[i].place === '*' || rows[j].place === '*', s = score(M[i], M[j]);
    pairs.push({ a: rows[i].key, b: rows[j].key, score: Math.round(s.score * 1000) / 1000, head_px: Math.round(s.head), samePlace: same }); }
  pairs.sort((x, y) => (y.samePlace - x.samePlace) || y.score - x.score);
  return { pairs, gate: pairs.filter((p) => p.samePlace && p.score >= GATE), GATE }; }
module.exports = { run, GATE };
if (require.main === module) { const T = run(); console.log('gate ' + GATE + ', people of one place: ' + (T.gate.map((p) => p.a + '/' + p.b + ' ' + p.score + ' (head ' + p.head_px + ' px)').join(', ') || 'clear'));
  console.log('worst: ' + T.pairs.slice(0, 12).map((p) => p.a + '/' + p.b + ' ' + p.score + ' h' + p.head_px).join(', '));
  console.log('likest heads: ' + T.pairs.filter((p) => p.samePlace).sort((a, b) => a.head_px - b.head_px).slice(0, 14).map((p) => p.a + '/' + p.b + ' ' + p.head_px).join(', '));
  { const A = run(true); console.log('with the clothes asked of the director: ' + (A.gate.map((p) => p.a + '/' + p.b + ' ' + p.score).join(', ') || 'clear')); }
  if (!process.argv.includes('--dry')) fs.writeFileSync(path.join(L.KIT, 'data', 'likeness.v13.json'), JSON.stringify({ gate: GATE, note: 'written by tools/likeness.cjs', over: T.gate, worst: T.pairs.slice(0, 40) }, null, 1) + '\n'); }
