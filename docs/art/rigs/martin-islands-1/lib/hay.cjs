'use strict';
/* hay.cjs: a mown field in August, drawn into a picture. The hay lies drying in rows that follow the height of the hill, so the field itself draws the hill's roundness; between the rows pale stubble with the green coming back.
     sheet(box)     a flat cell over the box, its pivot at the box's middle; empty where no hay field is
   A stand-in for a state of the ground the game does not have yet: see the intake. The rows are those of ground/kinds.cjs, the same all year. */
const P = require('../ground/places.cjs'), F = require('../ground/field.cjs'), KD = require('../ground/kinds.cjs'), M = 32, { h2, vn } = F, hex = (l) => l.map(s => [0, 2, 4].map(i => parseInt(s.slice(i, i + 2), 16)));
const HAY = hex(['8f7a3c', 'b0964a', 'c9b05c', 'dcc777', 'ead994']), STUB = hex(['7a8148', '8d9253', 'a0a25e', 'b1ae6b']), FIELDS = P.fields.filter(f => f.kind === 'hay');
/* mown and raked, all but the last field of each hill, where the scythe has only come half way */
function sheet([x0, x1, y0, y1]) { const w = Math.round((x1 - x0) * M), h = Math.round((y1 - y0) * M), day = new Uint8ClampedArray(w * h * 4); if (!FIELDS.some(f => f.poly.some(([x, y]) => x > x0 - 60 && x < x1 + 60 && y > y0 - 60 && y < y1 + 60))) return null; let any = false;
  const n = Math.ceil(x1 - x0) + 2, m = Math.ceil(y1 - y0) + 2, z = new Float32Array(n * m); for (let j = 0; j < m; j++) for (let i = 0; i < n; i++) z[j * n + i] = F.height(x0 + i, y0 + j); const up = (x, y) => { const u = x - x0, v = y - y0, i = Math.floor(u), j = Math.floor(v), a = u - i, b = v - j, k = j * n + i; return (z[k] * (1 - a) + z[k + 1] * a) * (1 - b) + (z[k + n] * (1 - a) + z[k + n + 1] * a) * b; };
  const free = P.lots.map(l => [l.at[0] - l.size[0] / 2 - 1.6, l.at[0] + l.size[0] / 2 + 1.6, l.at[1] - 2.4, l.at[1] + l.size[1] * .643 + 1]).concat(P.barracks.map(b => [b.at[0] - 2.8, b.at[0] + 2.8, b.at[1] - .8, b.at[1] + 3.4]));
  /* how far outside a box with well rounded corners: what is raked clean round a barrack is round, and its edge is ragged */ const round = (x, y, a, b, c, d) => { const r = Math.min(b - a, d - c) * .45, u = Math.abs(x - (a + b) / 2) - (b - a) / 2 + r, v = Math.abs(y - (c + d) / 2) - (d - c) / 2 + r; return Math.hypot(Math.max(u, 0), Math.max(v, 0)) + Math.min(Math.max(u, v), 0) - r; }, gr0 = (x, y) => vn(x * 4, y * 7, 589);
  const set = (u, v, c) => { for (let b = 0; b < 2; b++) for (let a = 0; a < 2; a++) { const x = u * 2 + a, y = v * 2 + b; if (x < w && y < h) { const i = (y * w + x) * 4; day[i] = c[0]; day[i + 1] = c[1]; day[i + 2] = c[2]; day[i + 3] = 255; } } };
  for (let v = 0; v < h / 2; v++) for (let u = 0; u < w / 2; u++) { const x = x0 + (u * 2 + 1) / M, y = y1 - (v * 2 + 1) / M, e = (vn(x / 2.4, y / 1.7, 581) - .5) * 1.6 + (vn(x * 1.9, y * 2.6, 582) - .5) * .5, f = FIELDS.find(q => F.near(x, y, q.poly, 1) && F.inside(x + e, y + e, q.poly)); if (!f) continue; if (free.some(([a, b, c, d]) => x > a - 1.5 && x < b + 1.5 && y > c - 1.5 && y < d + 1.5 && round(x, y, a, b, c, d) < (vn(x / 1.3 + 7, y / 1.1, 588) - .5) * 2 + (gr0(x, y) - .5) * .7)) continue;
    if (P.tracks.concat(P.paths).some(r => F.near(x, y, r.pts, 3) && F.lined(x, y, r.pts) < r.width / 2 + .25 + Math.abs(e) * .3)) continue; any = true;
    const hz = up(x, y), s = KD.swath(x, y, hz + (vn(x * 1.4, y * 2, 583) - .5) * .05), r = s < .36 ? Math.abs(s - .18) / .18 : 9, gap = vn((x + y * .6) / 2.3, (y - x * .3) / 1.1, 584) * .72 + vn(x * 1.6 + y, y * 2.4, 590) * .28 > .78;
    /* strands: short strokes along the row, one over the other */ const st = vn(x * 3.1 + hz * 9, y * 9 + hz * 14, 585), gr = vn(x * 7, y * 13, 586);
    if (r < .92 + (st - .5) * .5 && !gap) { const lit = s < .18 ? 1 : 0; set(u, v, HAY[Math.max(0, Math.min(4, (r > .74 ? 1 : 2) + lit + (st > .66 ? 1 : st < .3 ? -1 : 0)))]); }
    else if (r < 1.25 && s > .3 && !gap) set(u, v, STUB[0]); /* the row's own dark foot */
    else { const t = vn(x / 3, y / 2, 587) * .55 + gr * .45; if (t > .3 && t < .37) continue; set(u, v, STUB[t > .66 ? 3 : t > .5 ? 2 : t > .37 ? 1 : 0]); } }
  return any ? { name: 'hay_sheet', w, h, px: w / 2, py: h / 2, day, lamps: [] } : null; }
module.exports = { sheet, FIELDS };
