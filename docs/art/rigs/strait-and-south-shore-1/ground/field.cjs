'use strict';
/* field.cjs: how deep it is, what lies on the bottom, and how thick the fog stands, anywhere in the four regions. One function each, read by
   the ground files, the pictures, the lists and the checks. The open floor is the world chart's own sum (from-chart/), so that it meets every
   neighbour the chart has met; what is added here is the rock, the wreck's bank, the waiting ground, the cans' foul ground, the way into the cove, and the cove. */
const P = require('./places.cjs'), B = require('../from-chart/lib/bed.cjs');
const clamp = (v, a, b) => v < a ? a : v > b ? b : v, lerp = (a, b, t) => a + (b - a) * t, sm = (a, b, v) => { v = clamp((v - a) / (b - a), 0, 1); return v * v * (3 - 2 * v); };
const h2 = (a, b, s) => { let h = Math.imul(a | 0, 374761393) + Math.imul(b | 0, 668265263) + Math.imul(s | 0, 1274126177) | 0; h ^= h >>> 13; h = Math.imul(h, 1103515245) | 0; h ^= h >>> 16; return (h >>> 0) / 4294967296; };
const vn = (x, y, s) => { const X = Math.floor(x), Y = Math.floor(y), a = x - X, b = y - Y, u = a * a * (3 - 2 * a), v = b * b * (3 - 2 * b); return lerp(lerp(h2(X, Y, s), h2(X + 1, Y, s), u), lerp(h2(X, Y + 1, s), h2(X + 1, Y + 1, s), u), v); };
const segd = (x, y, a, b) => { const vx = b[0] - a[0], vy = b[1] - a[1], t = clamp(((x - a[0]) * vx + (y - a[1]) * vy) / (vx * vx + vy * vy || 1), 0, 1); return Math.hypot(x - a[0] - t * vx, y - a[1] - t * vy); };
const lined = (x, y, p) => { let d = 1e9; for (let i = 1; i < p.length; i++) d = Math.min(d, segd(x, y, p[i - 1], p[i])); return d; };
const inside = (x, y, p) => { let c = false; for (let i = 0, j = p.length - 1; i < p.length; j = i++) if ((p[i][1] > y) !== (p[j][1] > y) && x < (p[j][0] - p[i][0]) * (y - p[i][1]) / (p[j][1] - p[i][1]) + p[i][0]) c = !c; return c; };
const sdf = (x, y, p) => { let d = 1e9; for (let i = 0, j = p.length - 1; i < p.length; j = i++) d = Math.min(d, segd(x, y, p[i], p[j])); return inside(x, y, p) ? -d : d; };   // below 0 inside
const prof = (t, d) => { for (let i = 1; i < t.length; i++) if (d <= t[i][0]) return lerp(t[i - 1][1], t[i][1], (d - t[i - 1][0]) / (t[i][0] - t[i - 1][0])); return t[t.length - 1][1]; };
const lineX = (l, y) => { for (let i = 1; i < l.length; i++) if (y >= l[i][1]) return lerp(l[i - 1][0], l[i][0], clamp((y - l[i - 1][1]) / (l[i][1] - l[i - 1][1]), 0, 1)); return l[l.length - 1][0]; };   // the x of a north-to-south line at y
const zline = (x, y, pts, z) => { let bd = 1e9, bz = 0; for (let i = 1; i < pts.length; i++) { const a = pts[i - 1], b = pts[i], vx = b[0] - a[0], vy = b[1] - a[1], L2 = vx * vx + vy * vy, t = clamp(((x - a[0]) * vx + (y - a[1]) * vy) / L2, 0, 1), d = Math.hypot(x - a[0] - t * vx, y - a[1] - t * vy); if (d < bd) { bd = d; bz = Array.isArray(z) ? lerp(z[i - 1], z[i], t) : z; } } return [bd, bz]; };

/* ------------------------------------------------------------ the open water */
const blob = (x, y, c, a, b, s) => Math.hypot((x - c[0]) / a, (y - c[1]) / b) * (.9 + vn(x / 11, y / 11, s) * .2);
function sea(x, y) { let z = B.bed(x, y);
  { const q = blob(x, y, P.birdrock.at, P.birdrock.size[0] / 2, P.birdrock.size[1] / 2, 31); if (q < 5) z = Math.max(z, prof([[0, 11], [.8, 9], [1, 1], [1.12, -4], [1.7, -13], [3, -27], [5, -60]], q)); }
  { const q = blob(x, y, P.wreck.at, 34, 24, 33); if (q < 2) z = lerp(-21, z, sm(.7, 2, q)); }
  { const A = P.anchorage, q = Math.hypot(x - A.at[0], y - A.at[1]) / A.radius; if (q < 1.25) z = lerp(A.bed + (vn(x / 40, y / 40, 35) - .5) * 1.2, z, sm(.85, 1.25, q)); }
  return z; }

/* ------------------------------------------------------------ Burnt Point Shore close to */
const C = P.cove, W = C.window, LAND = C.shore.concat([[1590, -2100], [1100, -2100]]);
const shoreD = (x, y) => { const d0 = sdf(x, y, LAND), w = (vn(x / 6.5, y / 6.5, 41) - .5) * 3 + (vn(x / 2.3, y / 2.3, 43) - .5) * 1.1, near = Math.min(Math.hypot(x - C.slip.head[0], (y + 1815) * .8), 99); return d0 + w * sm(3, 9, near) * sm(60, 30, Math.abs(d0)); };   // + over water, - inside the land
/* how much of this close drawing counts here: all of it in the middle of the window, none at its rim */
const share = (x, y) => sm(0, 26, Math.min(x - W[0], W[2] - x, W[3] - y));
function land(x, y, din) { const top = 5.2 + 3.4 * sm(12, 90, din) + (vn(x / 17, y / 14, 47) - .5) * 1.8 + (vn(x / 5, y / 4.4, 49) - .5) * .7; let z = Math.min(top, prof([[0, 2.2], [1.2, 2.6], [3, 3.05], [7, 3.7], [14, 4.9], [30, 6.4], [999, 60]], din));
  const tongue = sm(1262, 1272, x) * sm(-1829, -1822, y); if (tongue > 0) z = lerp(z, Math.min(z, 3.7 + (vn(x / 4, y / 3.4, 51) - .5) * .5 + (vn(x / 9, y / 8, 52) - .3) * .8 * sm(1300, 1312, x)), tongue);
  { const [d, bz] = zline(x, y, C.brook.pts, C.brook.z); if (d < 9) z = Math.min(z, bz - .35 + Math.max(0, d - C.brook.width / 2) * .62); }
  { const [d] = zline(x, y, C.road.pts, 0); if (d < 4) z = lerp(Math.min(z, 4.4 + .02 * Math.max(0, 1290 - x)), z, sm(1.4, 4, d)); }
  for (const l of [C.house, C.shed, C.privy]) { const w = l.size[0] / 2 + .6, dn = l.size[1] * P.DEPTH, q = Math.hypot(Math.max(0, Math.abs(x - l.at[0]) - w), Math.max(0, l.at[1] - .9 - y, y - l.at[1] - dn - .6)); if (q < 4) z = lerp(l.z, z, sm(0, 4, q)); }
  return z; }
function water(x, y, d) { let z = prof([[0, 2.2], [1.1, 1.2], [2.6, -.2], [5, -1.7], [10, -3], [22, -4.2], [60, -6.6], [130, -9.5], [300, -15]], d) + (vn(x / 9, y / 8, 53) - .5) * 1.1 * sm(1, 8, d) + (vn(x / 3, y / 2.6, 54) - .5) * .5 * sm(.5, 3, d);
  /* inside the hook the bottom is mud and gravel, and the brook has laid a small bar of stones at its mouth */
  if (x < 1350 && y < -1812) z = Math.max(z, prof([[0, 2.2], [2, 1], [5, -.6], [9, -2.6], [14, -3.9], [40, -4.4]], d) + (vn(x / 6, y / 6, 55) - .5) * .35);
  { const q = Math.hypot((x - 1324) / 2.3, (y + 1850) * 1.05) + (vn(x / 5.5, y / 4, 57) - .5) * 4.4; if (q < 12) z = Math.max(z, prof([[0, 1.7], [3.4, .8], [6.4, -.7], [12, -4.6]], q) + (vn(x / 2.4, y / 2.2, 56) - .5) * .3); }
  { const q = Math.hypot((x - 1346) * .8, y + 1800); if (q < 9) z = Math.max(z, prof([[0, .4], [3, -.6], [6, -2.6], [9, -6]], q)); }   // the ledge the perch stands on
  return z; }
const dug = (x, y, z) => { const w = lined(x, y, C.way.pts); if (w < 40) { const c = C.way.bed + Math.max(0, w - C.way.half) / C.way.side + (vn(x / 12, y / 12, 58) - .5) * .2; z = Math.min(z, c + 9 * sm(-2.2, -.9, c)); } return z; };   // it cuts the sea floor only, never the rock that dries
const slipZ = (x, y, z) => { const S = C.slip, w = Math.abs(x - S.head[0]); if (w > S.width / 2 + 2.2 || y > S.head[1] + 1 || y < S.foot[1] - 3) return z; const t = clamp((S.head[1] - y) / (S.head[1] - S.foot[1]), 0, 1), s = lerp(S.top, S.low, t) - .22; return w <= S.width / 2 + .3 && y >= S.foot[1] ? s : lerp(s, z, sm(S.width / 2 + .3, S.width / 2 + 2.2, w) || (y < S.foot[1] ? sm(0, 3, S.foot[1] - y) : 0)); };

/* the long shore on both sides of the cove: the chart's own even slope, pushed in and out by gullies and ribs of rock; none of it at the seams */
function shore(x, y) { const k = sm(-1600, -1680, y) * sm(384, 430, x) * sm(2276, 2230, x); if (k <= 0) return B.bed(x, y); const z = B.bed(x, y + k * ((vn(x / 21, y / 34, 201) - .5) * 19 + (vn(x / 7, y / 9, 202) - .5) * 7)), w = k * sm(-6, -2.4, z) * sm(3.7, 2.7, z); return z + w * ((vn(x / 11 + y / 40, y / 6.5, 204) - .5) * 1.1 + (vn(x / 3.1, y / 2.5, 205) - .5) * .4); }

/** the height of the ground or the sea floor at a place, metres about mean sea */
function height(x, y) { let z = y < -1500 ? null : sea(x, y);
  if (z === null) { const far = shore(x, y), s = share(x, y); if (s <= 0) z = far; else { const d = shoreD(x, y), near = d < 0 ? land(x, y, -d) : water(x, y, d); z = lerp(far, near, s); } z = slipZ(x, y, z); }
  return y < -1480 ? dug(x, y, z) : z; }

/* ------------------------------------------------------------ what lies on the bottom, in the words a skipper uses who arms the lead with tallow */
P.bottoms = { sand: ['rippled sand', [206, 186, 142]], mud: ['blue mud', [104, 120, 136]], shell: ['gravel and old shell', [168, 158, 150]], grey: ['soft grey mud', [128, 130, 126]], hole: ['the cold hole: black ooze', [66, 74, 84]], rock: ['rock and kelp', [112, 98, 74]], stones: ['stones', [150, 146, 138]] };
function bottom(x, y, z) { if (z == null) z = height(x, y); const n = (vn(x / 90, y / 90, 61) - .5) * 2, m = (vn(x / 26, y / 26, 62) - .5) * 2; if (Math.hypot(x - P.birdrock.at[0], y - P.birdrock.at[1]) < 46 + m * 9) return 'rock';
  if (Math.hypot(x - 2700, (y + 1030) * 1.3) < 150 + n * 30) return 'hole'; if (y < -1480) return z > -5 + m ? 'rock' : z > -9 + n * 2 ? 'stones' : 'grey';
  if (x < 3320 && y < -460) return 'grey'; if (y < 60 && x < 3340 && x > 2860 && z > -14) return 'rock';
  if (y > 60 || x < 3520 && y > -100) { if (z > -7.5 && x > 2820 && y < 110) return 'rock'; return x + n * 90 - (y - 200) * .25 > 3010 ? 'mud' : 'sand'; } return 'shell'; }

/* ------------------------------------------------------------ the fog on Bell Bank, 0 clear to 1 thick, by place and hour. It is worked out, never kept */
const hourly = h => { const T = P.fog.hours; for (let i = 1; i < T.length; i++) if (h <= T[i][0]) return lerp(T[i - 1][1], T[i][1], (h - T[i - 1][0]) / (T[i][0] - T[i - 1][0])); return T[0][1]; };
function fog(x, y, hour) { const h = hourly(hour == null ? 7 : hour), F = P.fog, east = lineX(F.face, clamp(y, -1500, -440)) - x + (vn(x / 37, y / 37, 71) - .5) * 46, west = x - lineX(F.back, clamp(y, -1500, -440)), north = -470 - y + (vn(x / 41, y / 41, 72) - .5) * 40, south = y + 1960; let v = Math.min(sm(0, F.thickOver, east), sm(0, 160, west + 20), sm(0, F.thickOver, north));
  if (y < -1480) v = Math.max(sm(-1640, -1500, y) * sm(700, 1500, x), .34 * sm(0, 60, south)); return clamp(v * h * (.86 + vn(x / 60, y / 60, 73) * .28), 0, 1); }
/** the region a place lies in */
const region = (x, y) => Object.keys(P.regions).find(k => { const r = P.regions[k].rect; return x >= r[0] && x < r[2] && y >= r[1] && y < r[3]; });
/** height anywhere, a neighbour's own where it stands */
const world = (x, y) => region(x, y) ? height(x, y) : B.world(x, y);
const long = p => { let s = 0; for (let i = 1; i < p.length; i++) s += Math.hypot(p[i][0] - p[i - 1][0], p[i][1] - p[i - 1][1]); return s; };
const along = (p, d) => { for (let i = 1; i < p.length; i++) { const L = Math.hypot(p[i][0] - p[i - 1][0], p[i][1] - p[i - 1][1]); if (d <= L || i === p.length - 1) { const t = d / L, u = [(p[i][0] - p[i - 1][0]) / L, (p[i][1] - p[i - 1][1]) / L]; return [p[i - 1][0] + (p[i][0] - p[i - 1][0]) * t, p[i - 1][1] + (p[i][1] - p[i - 1][1]) * t, u[0], u[1]]; } d -= L; } };
const project = (p, q) => { let best = null, s = 0; for (let i = 1; i < p.length; i++) { const a = p[i - 1], vx = p[i][0] - a[0], vy = p[i][1] - a[1], L = Math.hypot(vx, vy), t = clamp(((q[0] - a[0]) * vx + (q[1] - a[1]) * vy) / (L * L), 0, 1), dx = q[0] - a[0] - vx * t, dy = q[1] - a[1] - vy * t, off = Math.hypot(dx, dy); if (!best || off < best.off) best = { off, at: s + t * L, side: vx * dy - vy * dx > 0 ? 'left' : 'right' }; s += L; } return best; };
module.exports = { height, world, bottom, fog, hourly, region, shoreD, sea, share, long, along, project, lined, sdf, inside, vn, h2, sm, lerp, clamp, prof, lineX, segd, chart: B };
