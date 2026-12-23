'use strict';
/* The lie of the land round the capital, 1,280 by 720 m, in the waterfront's own metres: x -220..1060, y -262..458, so nothing already
   drawn moves. Three tidal rivers run to one mouth: the west river comes in over the west edge, winds past Rocky Point's landward end
   and meets the north river under Battery Wood; the east river comes down from the north-east. (The rulings this follows are listed in
   docs/design/main-port-city.md.)
     sd(x, y)     metres in from the nearest shore: + on land, - over water, held at 40
     fall(x, y)   0..1, how much of the full bank stands there; 0 is a graded shore of grass, sand or marsh
     marsh(x, y)  0..1, salt marsh along a graded shore
     lands        the four outlines, bent through their points */
const BOX = [-220, -262, 1060, 458], REACH = 40, G0 = [BOX[0] - 6, BOX[1] - 6], GW = BOX[2] - BOX[0] + 13, GH = BOX[3] - BOX[1] + 13;
const hash = (a, b, s) => { let h = (Math.imul(a | 0, 374761393) + Math.imul(b | 0, 668265263) + Math.imul(s | 0, 1442695041)) | 0; h = Math.imul(h ^ (h >>> 13), 1274126177); return ((h ^ (h >>> 16)) >>> 0 & 0xffff) / 65536; };
const soft = (x, y, s) => { const i = Math.floor(x), j = Math.floor(y), f = (t) => t * t * (3 - 2 * t), u = f(x - i), v = f(y - j); return (hash(i, j, s) * (1 - u) + hash(i + 1, j, s) * u) * (1 - v) + (hash(i, j + 1, s) * (1 - u) + hash(i + 1, j + 1, s) * u) * v; };
const ss = (a, b, v) => { const t = Math.max(0, Math.min(1, (v - a) / (b - a))); return t * t * (3 - 2 * t); };
/* a curve through the points, one step to about 3 m */
const bend = (P) => { const o = []; for (let i = 0; i + 1 < P.length; i++) { const a = P[Math.max(0, i - 1)], b = P[i], c = P[i + 1], d = P[Math.min(P.length - 1, i + 2)], n = Math.max(1, Math.round(Math.hypot(c[0] - b[0], c[1] - b[1]) / 3)); for (let k = 0; k < n; k++) { const t = k / n, q = (m) => .5 * (2 * b[m] + (c[m] - a[m]) * t + (2 * a[m] - 5 * b[m] + 4 * c[m] - d[m]) * t * t + (3 * b[m] - a[m] - 3 * c[m] + d[m]) * t * t * t); o.push([q(0), q(1)]); } } o.push(P[P.length - 1]); return o; };

/* the headland's own shore as the waterfront was drawn with it (plan-port.cjs EAST and SOUTH), kept point for point */
const HEAD = [[751.4, 60], [66, 60], [65, 66.4], [61, 69.5], [55.5, 73], [51, 79], [47.5, 88], [44, 97], [41.5, 108], [40, 120], [39, 134], [38, 150], [38.5, 166], [40, 180], [42.5, 192], [45, 200], [47, 204], [47, 220], [47, 236.8], [45, 240], [40, 243.4], [33, 245.4], [27, 249], [19, 250.6], [10, 253], [-3, 253.6]];
const CITY_W = [[-3, 253.6], [-13, 252], [-21, 243], [-24, 228], [-29, 208], [-34, 186], [-30, 163], [-33, 139], [-26, 116], [-28, 92], [-21, 68], [-24, 45], [-15, 22], [-18, 0], [-14, -30], [-26, -64], [-37, -94], [-41, -122], [-32, -160], [-30, -175], [-32.4, -180.6], [-33, -187], [-32.4, -193.4], [-26, -199], [-14, -222], [-9, -245], [-12, -275]];
const CITY_E = [[922, -275], [912, -250], [886, -212], [861, -172], [842, -130], [829, -92], [823, -70], [827.4, -60.6], [836, -58.8], [845.6, -58], [847.4, -50], [845.6, -42], [836, -41.4], [823, -39.6], [814, -26], [806, -4], [797, 27], [780, 53], [764, 72], [753, 78]];
const WEST = [[-96, -275], [-98, -240], [-109, -206], [-113.4, -196.4], [-110, -192.6], [-109.4, -187], [-110, -181.4], [-115.4, -177], [-124, -166], [-136, -133], [-124, -98], [-113, -62], [-110, -28], [-121, 4], [-131, 20], [-147, 28], [-166, 23], [-186, 11], [-206, 4], [-232, 3]];
const POINT_N = [[-232, 88], [-206, 95], [-182, 110], [-164, 134], [-153, 162], [-148, 192], [-136, 214], [-119, 230], [-102, 244], [-90, 262], [-88, 284], [-78, 306], [-58, 322], [-32, 330], [-4, 329], [20, 319], [36, 304], [55, 300], [84, 312], [122, 327], [172, 340], [226, 351], [280, 362], [326, 375], [358, 389]], POINT_S = [[358, 389], [371, 397], [370, 406], [354, 412], [326, 411], [298, 416], [264, 424], [236, 440], [218, 470]];
const EAST = [[1046, -275], [1034, -240], [1010, -206], [993, -168], [980, -128], [969, -92], [960.6, -70], [954, -60.6], [944, -58.8], [928.6, -58], [926.6, -50], [928.6, -42], [944, -41.4], [951, -38.6], [948.6, -26], [940, -4], [922, 38], [897, 80], [873, 120], [853, 158], [864, 190], [896, 217], [927, 238], [936, 268], [917, 302], [904, 334], [878, 367], [850, 398], [810, 424], [786, 470]];
const lands = {
  city: [...HEAD, ...bend(CITY_W).slice(1), [-12, -290], [922, -290], ...bend(CITY_E), [751.4, 75]],          // drawn in a little behind the quay, whose own end stands at x 753
  west: [[-240, -290], [-96, -290], ...bend(WEST), [-240, 3]],
  point: [...bend(POINT_N), ...bend(POINT_S).slice(1), [218, 480], [-240, 480], [-240, 88]],
  east: [[1080, -290], [1046, -290], ...bend(EAST), [786, 480], [1080, 480]],
};
let grid = null;
function build() {
  grid = new Float32Array(GW * GH).fill(REACH); const inside = new Uint8Array(GW * GH);
  for (const P of Object.values(lands)) for (let i = 0; i < P.length; i++) { const [ax, ay] = P[i], [bx, by] = P[(i + 1) % P.length], vx = bx - ax, vy = by - ay, L = vx * vx + vy * vy || 1e-9;
    const x0 = Math.max(0, Math.floor(Math.min(ax, bx) - REACH - G0[0])), x1 = Math.min(GW - 1, Math.ceil(Math.max(ax, bx) + REACH - G0[0])), y0 = Math.max(0, Math.floor(Math.min(ay, by) - REACH - G0[1])), y1 = Math.min(GH - 1, Math.ceil(Math.max(ay, by) + REACH - G0[1]));
    for (let j = y0; j <= y1; j++) for (let k = x0; k <= x1; k++) { const x = k + G0[0], y = j + G0[1], t = Math.max(0, Math.min(1, ((x - ax) * vx + (y - ay) * vy) / L)), d = Math.hypot(x - ax - t * vx, y - ay - t * vy), q = j * GW + k; if (d < grid[q]) grid[q] = d; } }
  for (const P of Object.values(lands)) for (let j = 0; j < GH; j++) { const y = j + G0[1] + 1e-4, xs = []; for (let i = 0; i < P.length; i++) { const a = P[i], b = P[(i + 1) % P.length]; if ((a[1] <= y) !== (b[1] <= y)) xs.push(a[0] + (y - a[1]) / (b[1] - a[1]) * (b[0] - a[0])); } xs.sort((a, b) => a - b); for (let k = 0; k + 1 < xs.length; k += 2) for (let x = Math.max(0, Math.ceil(xs[k] - G0[0])); x <= Math.min(GW - 1, Math.floor(xs[k + 1] - G0[0])); x++) inside[j * GW + x] = 1; }
  for (let i = 0; i < grid.length; i++) if (!inside[i]) grid[i] = -grid[i];
}
function sd(x, y) { if (!grid) build(); const u = Math.max(0, Math.min(GW - 1.001, x - G0[0])), v = Math.max(0, Math.min(GH - 1.001, y - G0[1])), i = Math.floor(u), j = Math.floor(v), f = u - i, g = v - j, q = j * GW + i; return (grid[q] * (1 - f) + grid[q + 1] * f) * (1 - g) + (grid[q + GW] * (1 - f) + grid[q + GW + 1] * f) * g; }
/* full banks where the shore faces the camera or stands steep; [x0, y0, x1, y1, how far it takes to run out] */
const BANKS = [[-34, 40, 4, 264, 16], [-48, -112, -8, -36, 14], [-232, -8, -138, 48, 16], [262, 392, 400, 470, 22], [745, 34, 806, 100, 16], [858, 176, 940, 262, 14],
  [-122, -198, -104, -176, 9], [-40, -198, -20, -176, 9], [806, -64, 850, -34, 9], [924, -64, 966, -34, 9]];          // the last four are the bridges' ends
/* with less than this of it left a bank is only the edge of a graded shore: no wall is drawn (shore.cjs) */
const STAND = .2;
const fall = (x, y) => { let b = 0; for (const [x0, y0, x1, y1, m] of BANKS) { const d = Math.max(x0 - x, x - x1, y0 - y, y - y1, 0); if (d < m) b = Math.max(b, 1 - ss(0, m, d)); } return b; };
/* where the marsh is: the slack coves, the back of the small bay, the inside of each bend */
const MARSH = [[-122, -10, 26], [-128, -150, 34], [-20, -10, 18], [-150, 176, 38], [-190, 104, 24], [-46, 326, 44], [-86, 282, 16], [8, 322, 22], [846, -140, 24], [874, -196, 24], [900, 78, 26], [858, 150, 22], [932, 262, 20], [1012, -206, 24], [866, 380, 26], [176, 342, 18], [972, -96, 14]];
const marsh = (x, y) => { let b = 0; for (const [cx, cy, r] of MARSH) { const d = Math.hypot(x - cx, y - cy); if (d < r + 14) b = Math.max(b, 1 - ss(r - 6, r + 14, d)); } return b; };
/* the shoreline's own wander: wide on a graded shore, a few pixels on a bank */
const wave = (x, y, f) => (soft(x / 9, y / 8, 81) - .5) * 6 * (1 - f) + (soft(x / 2.4, y / 2, 82) - .5) * 1.6 * (1 - .6 * f);
/* the rivers' beds. Each has one winding channel; beside it the bottom lies a hand's breadth to half a metre under the surface, and shows
   as pale tongues. A few bars dry. The flats give out where the harbour begins. bars(x, y) -> the height of that bottom, falling away in the channel */
const CHANNELS = [
  [[-60, -275], [-46, -236], [-54, -206], [-71, -187], [-84, -160], [-80, -128], [-62, -100], [-62, -66], [-84, -34], [-76, 4], [-52, 40], [-58, 76], [-70, 108], [-62, 146], [-66, 186], [-66, 222], [-58, 262], [-40, 292]],
  [[-240, 48], [-212, 42], [-190, 56], [-164, 70], [-140, 66], [-116, 76], [-92, 98], [-70, 112]],
  [[996, -275], [964, -232], [934, -196], [922, -164], [902, -128], [898, -88], [887, -50], [872, -14], [876, 24], [858, 60], [832, 96], [812, 140], [806, 190]]].map(p => bend(p));
const cut = (() => { let G = null; const S = 4, w = Math.ceil(GW / S) + 1, h = Math.ceil(GH / S) + 1; return (x, y) => { if (!G) { G = new Float32Array(w * h); for (let j = 0; j < h; j++) for (let i = 0; i < w; i++) { let b = 1e9; const X = G0[0] + i * S, Y = G0[1] + j * S; for (const p of CHANNELS) for (const q of p) b = Math.min(b, (q[0] - X) ** 2 + (q[1] - Y) ** 2); G[j * w + i] = Math.sqrt(b); } }
  const u = Math.max(0, Math.min(w - 1.001, (x - G0[0]) / S)), v = Math.max(0, Math.min(h - 1.001, (y - G0[1]) / S)), i = Math.floor(u), j = Math.floor(v), f = u - i, g = v - j, q = j * w + i; return (G[q] * (1 - f) + G[q + 1] * f) * (1 - g) + (G[q + w] * (1 - f) + G[q + w + 1] * f) * g; }; })();
const flats = (x, y) => x < 0 ? ss(236, 196, y) : ss(748, 790, x) * ss(196, 110, y);
const DRY = [[-100, -112, 11, 6], [-47, -142.4, 5.6, 3.4], [-105, 11, 8, 4.6], [-118, 128, 15, 7], [-178, 90, 9, 4], [858, -112, 9, 6], [946, -132, 8, 5], [916, 14, 9, 5.4], [826, 44, 11, 5]];
function bars(x, y) { const w = flats(x, y); if (w <= 0) return -9; const u = x * .8 + y * .5, v = y * .8 - x * .5, d = cut(x, y) + (soft(x / 17, y / 14, 91) - .5) * 15 + (soft(u / 5, v / 4, 92) - .5) * 5 + (soft(v / 1.7, u / 1.4, 95) - .5) * 1.6 + (soft(u / .5, v / .4, 96) - .5) * .5, half = 11.5 + 70 * (1 - w); let bar = -9;
  for (const [a, b, p, q] of DRY) { const r = Math.hypot((x - a) / p, (y - b) / q) + (soft(x / 4, y / 3, 98) - .5) * .5 + (soft(u / 1.3, v / 1, 99) - .5) * .16; if (r < 3) bar = Math.max(bar, .16 - .3 * Math.max(0, r - .55)); }
  if (d < half) return Math.max(-.6, bar) - .5 * (half - d);
  const e = -.6 + .38 * ss(half, half + 13, d) - .2 * soft(u / 15, v / 9, 93) - .1 * soft(u / 5, v / 3.4, 94) + (soft(v / 1.3, u / 1.1, 97) - .5) * .05;
  return Math.max(e, bar); }
/* the two road bridges. Each climbs from the street 84 m either side of its middle, 8 in 100, to a 24 m span with 5.9 m of clear height at the highest spring tide.
   crown(x) -> how many pixels the deck stands above the street, x metres from the middle: 2 px a metre on the slopes, eased at the foot and the crown */
const BRIDGES = [[-71.5, -187], [887, -50]], crown = (x) => { const d = 84 - Math.abs(x); return d <= 0 ? 0 : d < 2 ? .5 * d : d < 4 ? d - 1 : d < 71 ? 2 * d - 5 : d < 75 ? d + 66 : d < 79 ? .5 * d + 103.5 : 143; };
/* the middle of the channel on the row y, looked for between two x */
const fairway = (y, x0, x1) => { let b = 1e9, m = 0; for (let x = x0; x <= x1; x += .5) { const c = cut(x, y); if (c < b) { b = c; m = x; } } return m; };
module.exports = { BRIDGES, crown, fairway, BOX, lands, sd, fall, STAND, marsh, wave, bars, cut, flats, BANKS, MARSH, CHANNELS, DRY, hash, soft, ss, bend };
