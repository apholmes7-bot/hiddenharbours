'use strict';
/* under the red cliff: from every place on the beach the best way off it, to the steps or round an end of the cliff, and the lowest ground on that way.
   When the tide stands over that ground the way is wet, half a metre later it is over wading. pocket = how much higher a place lies than its way out: over half a metre, and somebody stands dry with no way to wade */
const A = require('./paint.cjs'), B = require('./banks.cjs'), X0 = -900, X1 = -540, Y0 = 120, Y1 = 215, S = .5, w = (X1 - X0) / S, h = (Y1 - Y0) / S;
function solve(steps = true, F = A.inner) { const z = new Float32Array(w * h), shut = new Uint8Array(w * h), best = new Float32Array(w * h).fill(-99), H = [];
  for (let j = 0; j < h; j++) for (let i = 0; i < w; i++) z[j * w + i] = F(X0 + i * S, Y0 + j * S);
  for (const W of B.walls()) { if (W.span !== 'west') continue; const c = B.columns(W); for (let k = 0; k < W.n; k += 8) { const x = W.x0 + k / 32; if (steps && Math.abs(x - B.STEPS.x) < B.STEPS.half || W.d[k] < .7) continue; const i = Math.round((x - X0) / S); for (let y = (c.top[k] - c.deep[k]) / 32; y <= c.top[k] / 32; y += .25) shut[Math.round((y - Y0) / S) * w + i] = 1; } }
  const push = (v, q) => { H.push([v, q]); let a = H.length - 1; while (a) { const p = (a - 1) >> 1; if (H[p][0] >= H[a][0]) break; [H[p], H[a]] = [H[a], H[p]]; a = p; } }, pop = () => { const t = H[0], l = H.pop(); if (H.length) { H[0] = l; let a = 0; for (;;) { let m = a, b = 2 * a + 1; if (b < H.length && H[b][0] > H[m][0]) m = b; b++; if (b < H.length && H[b][0] > H[m][0]) m = b; if (m === a) break; [H[m], H[a]] = [H[a], H[m]]; a = m; } } return t; };
  for (let i = 0; i < w; i++) { const q = (h - 1) * w + i; best[q] = z[q]; push(z[q], q); }
  while (H.length) { const [v, q] = pop(); if (v < best[q]) continue; const i = q % w, j = (q / w) | 0; for (const [a, b] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) { const I = i + a, J = j + b; if (I < 0 || J < 0 || I >= w || J >= h) continue; const n = J * w + I; if (shut[n]) continue; const m = Math.min(v, z[n]); if (m > best[n]) { best[n] = m; push(m, n); } } }
  const row = {}; let pocket = 0, at = null, first = 9; for (let q = 0; q < w * h; q++) { if (shut[q] || z[q] > 2.3 || z[q] < .2) continue; const x = X0 + (q % w) * S, y = Y0 + ((q / w) | 0) * S; if (x < -868 || x > -590) continue; const k = Math.round(x / 10) * 10; row[k] = Math.max(row[k] ?? -9, best[q]); if (z[q] - best[q] > pocket) { pocket = z[q] - best[q]; at = [x, y, +z[q].toFixed(2), +best[q].toFixed(2)]; } }
  for (const v of Object.values(row)) first = Math.min(first, v); return { pocket, at, row, first }; }
/* hours by the clock before (or after) high water at which the sea stands at level v, for a tide of this height; null if it never does */
const before = (v, amp, period) => v >= amp ? null : Math.acos(v / amp) / (2 * Math.PI) * period;
module.exports = { solve, before };
