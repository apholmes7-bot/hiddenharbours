'use strict';
/* race.cjs: does the tide race guard Cobb's Flats? The best water a boat can keep from South Water to the marked channel, with the narrows south of
   Keating's Island open, and with a line drawn across them. A way round is only allowed to be a small boat's way.      node checks/race.cjs */
const B = require('../lib/bed.cjs'), F = require('../lib/frame.cjs'), { TIDE } = require('../world.cjs'), S = 10, X0 = -3220, Y0 = -2280, W = 270, H = 180, cell = (x, y) => [Math.round((x - X0) / S), Math.round((y - Y0) / S)];
/* the line across the race: from the island's south shore to the far side */
const SHUT = { x0: -1770, x1: -1740, y0: -2280, y1: -1770 };
let Z = null; const depths = () => { if (Z) return Z; Z = new Float64Array(W * H).fill(-99); for (let j = 0; j < H; j++) for (let i = 0; i < W; i++) { const x = X0 + i * S, y = Y0 + j * S, r = F.where(x, y); if (r && ['SOW', 'DRL', 'RIP'].includes(r.id)) Z[j * W + i] = TIDE.low - B.world(x, y); } return Z; };
/** the widest way: always go on from the deepest place reached so far; a heap keeps it quick */
function best(shut) { const z = depths().slice(); if (shut) for (let j = 0; j < H; j++) for (let i = 0; i < W; i++) { const x = X0 + i * S, y = Y0 + j * S; if (x >= SHUT.x0 && x <= SHUT.x1 && y >= SHUT.y0 && y <= SHUT.y1) z[j * W + i] = -99; }
  const [a, b] = cell(-1900, -1300), [c, e] = cell(-2820, -1600), got = new Float64Array(W * H).fill(-99), Q = [], s = b * W + a, end = e * W + c, up = q => { let k = Q.push(q) - 1; while (k) { const p = (k - 1) >> 1; if (Q[p][0] >= Q[k][0]) break; [Q[p], Q[k]] = [Q[k], Q[p]]; k = p; } }, pop = () => { const t = Q[0], l = Q.pop(); if (Q.length) { Q[0] = l; let k = 0; for (;;) { let m = k; for (const n of [2 * k + 1, 2 * k + 2]) if (n < Q.length && Q[n][0] > Q[m][0]) m = n; if (m === k) break; [Q[m], Q[k]] = [Q[k], Q[m]]; k = m; } } return t; };
  got[s] = z[s]; up([z[s], s]); while (Q.length) { const [w, n] = pop(); if (n === end) return w; if (w < got[n]) continue; const i = n % W, j = (n / W) | 0; for (const [p, q] of [[1, 0], [-1, 0], [0, 1], [0, -1], [1, 1], [1, -1], [-1, 1], [-1, -1]]) { const u = i + p, v = j + q; if (u < 0 || v < 0 || u >= W || v >= H) continue; const k = v * W + u, m = Math.min(w, z[k]); if (m > got[k]) { got[k] = m; up([m, k]); } } } return -99; }
/** least water at low tide: through the race, and round it */
const race = () => ({ through: best(false), round: best(true) });
module.exports = { race };
if (require.main === module) { const q = race(), ok = q.through > 2.9 && q.round < 2; console.log(`${ok ? 'ok  ' : 'BAD '} least water at low tide: by the race ${q.through.toFixed(1)} m, round it ${q.round.toFixed(1)} m`); process.exitCode = ok ? 0 : 1; }
