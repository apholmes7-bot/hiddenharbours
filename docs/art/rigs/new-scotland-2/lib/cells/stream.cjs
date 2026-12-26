'use strict';
/* the brook from the quarry, where it shows itself: the granite mouth of its culvert below High Street, its fall over the small cliff, and the ripples on it. Painted pixel by pixel in flat steps; each pixel knows its height and what it faces.
   Pivot: the middle of the foot; the ripples: their middle, flat on the water. */
const { maps, DUSK } = require('./quays.cjs'), KH = 24.5134, SE = Math.sin(40 * Math.PI / 180), CE = Math.cos(40 * Math.PI / 180), UPF = [0, CE, SE], SOUTH = [0, SE, -CE].map((v, i) => i === 2 ? CE : v);
const h3 = (a, b, c) => { let q = Math.imul(a | 0, 374761393) + Math.imul(b | 0, 668265263) + Math.imul(c | 0, 1274126177) | 0; q = Math.imul(q ^ q >>> 13, 1103515245); q ^= q >>> 16; return (q >>> 0) / 4294967296; };
function piece(name, w, h, px, py, paint, more) { const N = w * h * 4, day = new Uint8ClampedArray(N), dusk = new Uint8ClampedArray(N), winter = new Uint8ClampedArray(N), face = new Array(w * h);
  const put = (x, y, c, snow, n, z) => { if (x < 0 || y < 0 || x >= w || y >= h) return; const i = (y * w + x) * 4, d = DUSK(c), s = snow || c; for (let k = 0; k < 3; k++) { day[i + k] = c[k]; dusk[i + k] = d[k]; winter[i + k] = s[k]; } day[i + 3] = dusk[i + 3] = winter[i + 3] = 255; face[y * w + x] = [n || SOUTH, z == null ? Math.max(0, (py - y) / KH) : z]; };
  paint(put); return Object.assign({ name, w, h, px, py, front: py, day, dusk, winter, glow: null, shadow: null, maps: maps(w, h, day, (x, y) => face[y * w + x]), lamps: [], storeys: [], rig: 'new-scotland-2/lib/cells/stream.cjs', version: '1' }, more); }
/* a round-headed mouth in a low wall: courses of cut granite, a ring of long stones with a key, a coping, wings that step down; moss where the damp climbs */
const G = [[64, 71, 77], [92, 99, 104], [114, 121, 124], [131, 137, 139], [150, 155, 155], [170, 174, 171]], MOSS = [[58, 78, 52], [76, 98, 60]], SNOW = [[226, 234, 239], [208, 219, 228]];
function culvert(name) { const w = 148, h = 62, c = 74, foot = 60, R = 27, spring = 28; return piece(name, w, h, c, foot, (put) => {
  const topAt = (x) => { const d = Math.abs(x - c + .5); return d < 46 ? 0 : d < 58 ? 12 : d < 68 ? 26 : 38; };
  for (let x = 0; x < w; x++) for (let y = topAt(x); y <= foot; y++) { const t = topAt(x), d = Math.abs(x - c + .5), v = y - t; if (v < 5) { put(x, y, v < 4 ? G[h3((x + 7) / 23, t, 3) > .5 ? 5 : 4] : G[2], v < 4 ? SNOW[0] : G[2], v < 4 ? UPF : SOUTH); continue; } if (v === 5) { put(x, y, G[0]); continue; }
    const u = foot - y, a = Math.hypot(d, Math.max(0, u - spring)), open = d < R && (u <= spring ? true : a < R);
    if (open) { const deep = u <= spring ? R - d : R - a; put(x, y, u < 6 ? (h3(x / 9, y / 2, 5) > .62 ? [96, 140, 140] : [52, 84, 88]) : deep < 4 && x < c ? [46, 52, 58] : [26, 31, 37], null, SOUTH, u < 6 ? 0 : undefined); continue; }
    const ring = u <= spring ? d < R + 9 : a < R + 9;
    if (ring) { const k = u <= spring ? Math.floor(u / 9.4) : 3 + Math.floor(Math.atan2(u - spring, x - c) / Math.PI * 9), key = u > spring && d < 5, joint = u <= spring ? u % 9.4 < 1 : false; put(x, y, key ? G[5] : joint ? G[1] : G[[3, 4, 3, 4, 4, 3, 4][(k + 7) % 7]]); continue; }
    const row = Math.floor(u / 9), off = row % 2 * 11, bx = Math.floor((x + off) / 23), joint = u % 9 === 0 || (x + off) % 23 === 0, damp = u < 12 && h3(bx, row, 9) > .45; put(x, y, damp && u % 9 > 4 ? MOSS[u % 9 > 6 ? 1 : 0] : joint ? G[1] : G[[2, 3, 2, 3, 4][Math.floor(h3(bx, row, 7) * 5)]]); }
}, { metres: [4.6, 1, 2.4] }); }
/* the fall: strands of water that let the rock show between them, white where they strike */
const WTR = [[78, 118, 122], [112, 152, 156], [152, 186, 188], [190, 214, 214], [226, 238, 236]], ICE = [[150, 178, 194], [176, 200, 212], [200, 217, 225], [220, 232, 238], [238, 244, 247]];
function fall(name) { const w = 104, h = 122, c = 50, foot = 110, S = []; for (let x = -31, k = 0; x < 31; k++) { const l = 2 + Math.floor(h3(k, 2, 21) * 5); S.push([x, l, h3(k, 1, 21)]); x += l; } return piece(name, w, h, c, foot, (put) => {
  for (const [x0, l, r] of S) for (let i = 0; i < l; i++) { const x = c + x0 + i, m = x0 + l / 2, e = Math.abs(m) / 32, y0 = 1 + Math.round(e * e * 6), y1 = foot - Math.round(e * 6), parts = m > -9 && m < 5; for (let y = y0; y <= y1; y++) { const u = (y - y0) / (y1 - y0), sway = Math.round(Math.sin(u * 2.2 + r) * 2 * u); if (y - y0 > 5 && (parts && u > .34 + r * .12 && u < .62 + r * .16 || e > .6 && u > .1 + r * .3 && u < .45 + r * .5 || r > .82 && u > .22)) continue;
      const white = r > .55 && u > .16 + (1 - r) * .7, k = u < .06 ? 0 : white ? (u > .8 ? 4 : 3) : u > .86 ? 3 : r < .3 ? 0 : u > .45 + r * .3 ? 2 : 1; put(x + sway, y, WTR[k], ICE[k], SOUTH); } }
  /* a rock the water parts round, and the white where it strikes */
  for (let y = foot - 8; y < h; y++) for (let x = 2; x < w - 2; x++) { const q = Math.hypot((x - c) / 44, (y - foot + 1) / 10), n = h3(x / 6, y / 2, 23), b = Math.abs((x - c) / 44); if (q > .74 + n * .24) continue; put(x, y, WTR[q < .34 + n * .3 ? 4 : n > .55 ? 3 : b > .7 ? 1 : 2], ICE[q < .6 ? 4 : 3], UPF, 0); }
}, { metres: [2, .6, 4.2] }); }
const riffle = (seed) => (name) => piece(name, 60, 26, 30, 13, (put) => { for (let k = 0; k < 7; k++) { const y = 2 + k * 3 + Math.floor(h3(k, seed, 31) * 2), x = 6 + Math.floor(h3(k, seed, 32) * 32), l = 7 + Math.floor(h3(k, seed, 33) * 13); for (let i = 0; i < l; i++) for (let j = 0; j < (i > 2 && i < l - 3 ? 2 : 1); j++) put(x + i, y + j, WTR[k % 3 === 0 ? 3 : 2], ICE[k % 3 === 0 ? 4 : 3], UPF, 0); } }, { metres: [1.9, 1.2, 0] });
const LIST = { n2_culvert: culvert, n2_fall: fall, n2_riffle_a: riffle(1), n2_riffle_b: riffle(4), n2_riffle_c: riffle(9) };
module.exports = { list: () => Object.keys(LIST), make: (n) => LIST[n](n) };
