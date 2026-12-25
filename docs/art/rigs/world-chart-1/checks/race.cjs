'use strict';
/* race.cjs: does the tide race guard the drowned lands? The best water a boat can keep from South Water to the marked channel, with the Rips
   open and with the Rips forbidden. A way round is only allowed to be a small boat's way.      node checks/race.cjs */
const B = require('../lib/bed.cjs'), F = require('../lib/frame.cjs'), { R, TIDE } = require('../world.cjs'), S = 20, X0 = -3220, Y0 = -2280, W = 135, H = 90, cell = (x, y) => [Math.round((x - X0) / S), Math.round((y - Y0) / S)];
function best(shut) { const z = new Float64Array(W * H).fill(-99), d = (x, y) => TIDE.low - B.world(x, y); for (let j = 0; j < H; j++) for (let i = 0; i < W; i++) { const x = X0 + i * S, y = Y0 + j * S, r = F.where(x, y); if (!r || !['SOW', 'DRL', 'RIP'].includes(r.id) || r.id === shut) continue; z[j * W + i] = d(x, y); }
  const [a, b] = cell(-1900, -1300), [c, e] = cell(-2820, -1600), got = new Float64Array(W * H).fill(-99), open = [[z[b * W + a], a, b]]; got[b * W + a] = z[b * W + a]; while (open.length) { let k = 0; for (let i = 1; i < open.length; i++) if (open[i][0] > open[k][0]) k = i; const [w, i, j] = open.splice(k, 1)[0]; if (i === c && j === e) return w; if (w < got[j * W + i]) continue; for (const [p, q] of [[1, 0], [-1, 0], [0, 1], [0, -1], [1, 1], [1, -1], [-1, 1], [-1, -1]]) { const u = i + p, v = j + q; if (u < 0 || v < 0 || u >= W || v >= H) continue; const n = Math.min(w, z[v * W + u]); if (n > got[v * W + u]) { got[v * W + u] = n; open.push([n, u, v]); } } } return -99; }
/** least water at low tide: through the race, and round it */
const race = () => ({ through: best(null), round: best('RIP') });
module.exports = { race };
if (require.main === module) { const q = race(), ok = q.through > 2.9 && q.round < 2; console.log(`${ok ? 'ok  ' : 'BAD '} least water at low tide: by the race ${q.through.toFixed(1)} m, round it ${q.round.toFixed(1)} m`); process.exitCode = ok ? 0 : 1; }
