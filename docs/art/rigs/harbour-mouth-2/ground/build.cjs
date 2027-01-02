'use strict';
/* The region's ground from one source (src/lines.cjs): node ground/build.cjs [outDir]
   Writes the height sheet, the still-water sheet, six splat sheets, plan.json, surface-rules.json and seams.json.
   Heights are metres about mean sea level; a texel's middle is x = -950 + (col + .5)/2, y = 219 - (row + .5)/2. */
const fs = require('fs'), path = require('path'), P = require('../lib/png.cjs'), L = require('../src/lines.cjs'), LD = require('../src/land.cjs');
const { clamp, ss, lerp, soft, hash, near, inside, woodAt } = L, OUT = process.argv[2] || __dirname, CW = 3800, CH = 876, LO = -13, RG = 25, N = CW * CH;
const NB = require('../src/neighbours.cjs'), city = NB.of('city'), cmb = NB.of('cumberland'), creek = NB.of('creek'), stp = NB.of('stpeters');
const xOf = c => -950 + (c + .5) / 2, yOf = r => 219 - (r + .5) / 2;

/* ---- signed metres to the shoreline, + on land, out to 90 m */
const REACH = 90, sd = new Float32Array(N).fill(REACH), land = new Uint8Array(N);
for (const S of [L.POINT, [...L.BANK]]) for (let i = 0; i + 1 < S.length; i++) {
  const [ax, ay] = S[i], [bx, by] = S[i + 1], vx = bx - ax, vy = by - ay, l2 = vx * vx + vy * vy || 1e-9, c0 = Math.max(0, Math.floor((Math.min(ax, bx) - REACH + 950) * 2)), c1 = Math.min(CW - 1, Math.ceil((Math.max(ax, bx) + REACH + 950) * 2)), r0 = Math.max(0, Math.floor((219 - Math.max(ay, by) - REACH) * 2)), r1 = Math.min(CH - 1, Math.ceil((219 - Math.min(ay, by) + REACH) * 2));
  for (let r = r0; r <= r1; r++) { const y = yOf(r); for (let c = c0; c <= c1; c++) { const x = xOf(c), t = clamp(((x - ax) * vx + (y - ay) * vy) / l2, 0, 1), dx = x - ax - t * vx, dy = y - ay - t * vy, d = Math.sqrt(dx * dx + dy * dy), q = r * CW + c; if (d < sd[q]) sd[q] = d; } } }
for (const poly of Object.values(L.LAND)) for (let r = 0; r < CH; r++) { const y = yOf(r) + 1e-5, xs = []; for (let i = 0, j = poly.length - 1; i < poly.length; j = i++) if ((poly[i][1] > y) !== (poly[j][1] > y)) xs.push(poly[i][0] + (y - poly[i][1]) * (poly[j][0] - poly[i][0]) / (poly[j][1] - poly[i][1])); xs.sort((a, b) => a - b); for (let k = 0; k + 1 < xs.length; k += 2) for (let c = Math.max(0, Math.ceil((xs[k] + 950) * 2 - .5)); c <= Math.min(CW - 1, Math.floor((xs[k + 1] + 950) * 2 - .5)); c++) land[r * CW + c] = 1; }
for (let q = 0; q < N; q++) if (!land[q]) sd[q] = -sd[q];

/* ---- the forms. How far the sea floor takes to fall away changes along the shore: short off a point, long in a cove */
const prof = [[0, 0], [8, -.7], [20, -1.8], [34, -3.3], [48, -4.7], [58, -5.6], [65, -6], [90, -6.6]], under = d => { for (let i = 1; i < prof.length; i++) if (d <= prof[i][0]) return lerp(prof[i - 1][1], prof[i][1], (d - prof[i - 1][0]) / (prof[i][0] - prof[i - 1][0])); return -6.6; };
const bump = (x, at, r) => Math.exp(-(((x - at) / r) ** 2)), sum = (x, T) => { let v = 0; for (const [at, r, k] of T) v += k * bump(x, at, r); return v; };
/* how full the red cliff stands: nothing at both ends, two low saddles, the landing's cove between */
const cliffAt = x => clamp(ss(-886, -842, x) * (1 - ss(-612, -562, x)) * (1 - .14 * bump(x, -779, 11) - .12 * bump(x, -634, 9)), 0, 1), bay = (x, y) => Math.exp(-(((x - 536) / 52) ** 2 + ((y - 66) / 34) ** 2));
const top = (x) => x < 0 ? lerp(6, 3.2, ss(-930, -520, x)) : 0;
/* the crest stands over the plateau behind it and falls back to it by 50 m inland, so no seam feels it */
const crest = (x, y, d) => 1.8 * cliffAt(x) * (.75 + .5 * soft(x / 22, 5, 15)) * (1 - ss(20, 50, d)) * (1 - ss(203, 216, y));
/* the low earth banks of the east shore: where they stand, and how high over their beach at the most. Each runs out to nothing */
const BLUFFS = [[120, 15, 1.7], [167, 17, 1.6], [257, 16, 1.9], [418, 11, 1.3], [551, 12, 1.5], [598, 12, 1.9], [680, 11, 1.8], [761, 17, 2.5], [804, 12, 1.7]];
for (const B of BLUFFS) B.push(Math.min(...L.BANK.filter(p => Math.abs(p[0] - B[0]) < 4).map(p => p[1])));          // the point's own tip, so its sides run out up the coves
/* beaches: wide in the coves (+), a strip under the points (-) */
const WEST = [[-914, 14, 4], [-878, 13, -3], [-820, 15, -3], [-785, 11, 3], [-715, 18, 5], [-664, 14, -3], [-641, 9, 2], [-612, 14, -3], [-573, 14, 5], [-533, 10, 3]], EAST = [[120, 11, -2], [140, 7, 1.5], [167, 13, -2], [211, 17, 5], [256, 12, -2], [532, 16, 4], [604, 12, -2], [652, 15, 6], [680, 10, -2], [728, 18, 6], [762, 12, -2], [787, 7, 2], [806, 10, -1], [846, 12, 4]];
/* the beach itself: a slope with a low ridge the last high water threw up, and hollows along it */
const beachAt = (t, hi, x, y) => hi * t ** 1.05 + .22 * bump(t, .74, .13) * (.5 + soft(x / 9, y / 7, 16)) - .12 * bump(t, .9, .08);
/* the ground at the foot of the red cliff lies highest at the steps and where the cliff runs out, so the tide takes the far ends of the beach first and leaves the way to the steps till last */
const footZ = x => 1.38 + .32 * bump(x, -700, 34) + .1 * ss(-815, -868, x) + .1 * ss(-628, -586, x);
/* facing: 1 where the shore looks at you, 0 where it runs steeply down the picture. There no wall stands: a soft bank of earth and grass goes down */
const facing = q => { const r = (q / CW) | 0, c = q % CW, k = 7; if (r < k || r >= CH - k || c < k || c >= CW - k) return 1; const gx = sd[q + k] - sd[q - k], gy = sd[q - k * CW] - sd[q + k * CW]; return ss(.66, .82, gy / (Math.hypot(gx, gy) || 1)); };
function ashore(x, y, d, f) {
  const edge = ss(0, 26, 219 - y) * ss(-950, -915, x);
  if (x < 0) { const c = Math.max(cliffAt(x) * f, .82 * ss(.6, .85, cliffAt(x))), foot = Math.max(5, 9.5 + sum(x, WEST) + (soft(x / 11, 3, 11) - .5) * 4.5), w = lerp(10 + 22 * soft(x / 37, 9, 17), 1.1, ss(0, .55, c)), bz = lerp(1.7, footZ(x), c), T = top(x) + crest(x, y, d) + (soft(x / 60, y / 50, 12) - .5) * .5 * ss(20, 60, d) + (soft(x / 19, y / 15, 18) - .5) * .35 * ss(14, 34, d) * edge; /* where the cliff dies away a grass slope climbs to the foot of it, higher and higher, and the brow falls back with it, until there is no wall left */
    if (c > 0) { const H1 = lerp(T, bz, ss(0, .8, c)), run = (H1 - bz) * 2.7 + .01 + Math.max(0, .766 * (T - H1) - 1) * ss(0, .8, c); return d < foot ? beachAt(d / foot, bz, x, y) : lerp(lerp(bz, T, ss(foot, foot + w, d)), d < foot + run ? lerp(bz, H1, (d - foot) / run) : lerp(H1, T, ss(foot + run, foot + run + 1.1, d)), ss(0, .3, c)); }
    return d < foot ? beachAt(d / foot, bz, x, y) : lerp(bz, T, ss(foot, foot + w, d)); }
  const b = ss(L.BEACH[0] - 26, L.BEACH[0] + 14, x) * (1 - ss(L.BEACH[1] - 14, L.BEACH[1] + 26, x)) * ss(90, 60, y), cove = y < 112 && x > 462 && x < 500 ? 0 : sum(x, EAST), foot = lerp(Math.max(4, 7 + cove + (soft(x / 9, y / 9, 11) - .5) * 4), 18 + (soft(x / 13, 2, 19) - .5) * 7, b), hookD = near([...L.HOOK, L.HOOK[0]], x, y).d * (inside(L.HOOK, x, y) ? 1 : -1), hk = x > 380 && x < 570 && y < 80 ? ss(-9, 9, hookD + (soft(x / 7, y / 6, 21) - .5) * 5) : 0;
  /* the hook: a low dune ridge on its weather side, blow-outs through it, a flat lee */
  const spit = hk ? Math.min(2.75, .16 * d * (.72 + .6 * soft(x / 15, y / 13, 20))) + (soft(x / 6.5, y / 5, 14) - .5) * .7 * ss(3, 9, d) : 0; if (hk === 1) return spit;
  let bl = 0; if (b < 1) for (const [at, r, k, tip] of BLUFFS) { const e = Math.hypot(x - at, Math.max(0, y - d * .7 - tip - 2) * 1.15) / r; if (e < 1.5) bl = Math.max(bl, k * (1 - ss(.55, 1.45, e + (soft(x / 5, 4, 23) - .5) * .25))); } bl *= (1 - b) * (1 - hk) * f; if (y < 112 && x > 458 && x < 500) bl = 0;
  const T = 2.3 + Math.min(2, d * .016) + (soft(x / 46, y / 40, 13) - .5) * .5 * ss(16, 50, d) + (soft(x / 17, y / 14, 24) - .5) * .4 * ss(12, 30, d) * edge, up = bl * (1 - ss(12, 38, d)), cov = ss(.35, 1.1, bl) * Math.max(0, .766 * (T + up - 1.45) - .9), w = lerp(lerp(6 + 9 * soft(x / 26, y / 26, 17), 12, b), 1, ss(.35, 1.1, bl));
  const z = d < foot ? beachAt(d / foot, 1.45, x, y) : lerp(1.45, T + up, ss(foot + cov, foot + cov + w, d)); return hk ? lerp(z, spit, hk) : z; }
const lineDist = (S, reach) => { const o = new Float32Array(N).fill(1e3); for (let i = 0; i + 1 < S.length; i++) { const [ax, ay] = S[i], [bx, by] = S[i + 1], vx = bx - ax, vy = by - ay, l2 = vx * vx + vy * vy || 1e-9, c0 = Math.max(0, Math.floor((Math.min(ax, bx) - reach + 950) * 2)), c1 = Math.min(CW - 1, Math.ceil((Math.max(ax, bx) + reach + 950) * 2)), r0 = Math.max(0, Math.floor((219 - Math.max(ay, by) - reach) * 2)), r1 = Math.min(CH - 1, Math.ceil((219 - Math.min(ay, by) + reach) * 2)); for (let r = r0; r <= r1; r++) { const y = yOf(r); for (let c = c0; c <= c1; c++) { const x = xOf(c), t = clamp(((x - ax) * vx + (y - ay) * vy) / l2, 0, 1), d = Math.hypot(x - ax - t * vx, y - ay - t * vy), q = r * CW + c; if (d < o[q]) o[q] = d; } } } return o; };
const dShip = lineDist(L.SHIP.beyond, 86), dFerry = lineDist([...L.FERRY.line, [1010, -100]], 76), dRoad = lineDist(L.ROAD.line, 16), dLane = lineDist(L.LANE.line, 12);
/* a line's own height every metre or so: the ground under it, smoothed, for the road to lie on */
const h = new Float32Array(N), sw = new Float32Array(N), ledgeR = (x, y) => { const e = L.LEDGE, u = (x - e.x) * .97 + (y - e.y) * .24, v = (y - e.y) * .97 - (x - e.x) * .24; return Math.hypot(u / e.a, v / e.b) + (soft(x / 7, y / 6, 21) - .5) * .28 * ss(0, .4, Math.hypot(u / e.a, v / e.b)); };
const yardIn = (x, y) => { let m = 1e9; const Y = L.YARD; for (let i = 0, j = Y.length - 1; i < Y.length; j = i++) { const n = near([Y[j], Y[i]], x, y); if (n.d < m) m = n.d; } return inside(Y, x, y) ? m : -m; };
/* two slopes that run into each other without a crease */
const smin = (p, q, k) => { const e = Math.max(k - Math.abs(p - q), 0) / k; return Math.min(p, q) - e * e * k / 4; }, smax = (p, q, k) => -smin(-p, -q, k);
/* a dug side wanders as mud does and slumps here and there; it never narrows the way it serves */
const wander = (x, y, d) => d <= 0 ? 0 : Math.max(0, d + (soft(x / 41, y / 23, 61) - .38) * 30 * ss(0, 12, d) + (soft(x / 7, y / 6, 62) - .42) * 5 * ss(0, 4, d));
/* the brook: how far off its middle, how far along */
const brook = (x, y) => { if (x < 596 || x > 796 || y < 92) return null; const n = near(L.BROOK.line, x, y); return n.d < 46 ? n : null; }, BL = L.lengthOf(L.BROOK.line), SEA_AT = near(L.BROOK.line, 655, 143).s, wide = s => s < SEA_AT ? lerp(L.BROOK.half[0], L.BROOK.half[1], s / SEA_AT) : lerp(L.BROOK.half[1], L.BROOK.half[2], ss(SEA_AT - 4, BL - 6, s)), fall = [[0, 3.1], [30, 2.95], [55, 2.8], [72, 2.62], [88, 2.5], [SEA_AT - 15, 2.3], [SEA_AT - 12.5, 1.55], [SEA_AT - 4, .8], [SEA_AT + 3, 0], [BL, -1.9]], level = s => { for (let i = 1; i < fall.length; i++) if (s <= fall[i][0]) return lerp(fall[i - 1][1], fall[i][1], (s - fall[i - 1][0]) / (fall[i][0] - fall[i - 1][0])); return fall[fall.length - 1][1]; };
const stillLevel = new Float32Array(N);
for (let r = 0; r < CH; r++) { const y = yOf(r); for (let c = 0; c < CW; c++) { const x = xOf(c), q = r * CW + c, quiet = ss(0, 24, 219 - y) * (1 - ss(-926, -950, x)); let z, d = sd[q]; if (d > -85 && d < 60 && quiet > 0 && !(x > 30 && x < 74 && y > 96 && y < 168)) d += quiet * ((soft(x / 8.5, y / 7, 25) - .5) * 3.2 + (soft(x / 2.7, y / 2.3, 26) - .5) * 1.1) * ss(75, 40, Math.abs(d)); sw[q] = d;
  const flat = lerp(-6, -4, ss(-138, -219, y)) + ((soft(x / 70, y / 46, 31) - .5) * .9 + (soft(x / 24, y / 15, 34) - .5) * .5) * ss(-215, -170, y);
  if (d > 0) z = ashore(x, y, d, facing(q)); else {
    const far = .62 + .95 * soft(x / 48, y / 48, 27) * quiet + .48 * (1 - quiet), bar = .55 * Math.max(0, Math.sin((-d + 7 * soft(x / 31, y / 31, 28)) / 5.2)) * ss(5, 12, -d) * (1 - ss(28, 46, -d)) * (x > 270 && x < 560 && y < 64 || x > 630 && x < 740 ? 1 : .25);
    z = smax(flat, under(-d / far) + bar + (soft(x / 16, y / 13, 32) - .5) * .6 * ss(4, 26, -d), .8); { const b = ss(.13, .82, bay(x, y) + (soft(x / 15, y / 11, 35) - .5) * .3); if (b > 0) z = lerp(z, Math.min(z, -4.75), b); }
    for (const f of L.FISH) { const e = Math.hypot((x - f.at[0]) / f.r[0], (y - f.at[1]) / f.r[1]) + (soft(x / 15, y / 12, 36) - .5) * .5; if (e < 1.8) z = lerp(z, f.bed + (soft(x / 9, y / 8, 33) - .5) * .5, 1 - ss(.55, 1.7, e)); }
    const e = ledgeR(x, y); if (e < 2.6) z = Math.max(z, e < 1 ? -1.6 - 1.5 * e ** 1.6 - .55 * soft(x / 3.2, y / 2.6, 22) * ss(.05, .3, e) : -3.1 - (e - 1) * 4.4); }
  /* rock that stands in the shallows off the points */
  if (d < 3) for (const [a, b, u, v, t] of L.REEFS) { if (Math.abs(x - a) > u * 2.2 || Math.abs(y - b) > v * 2.6) continue; const e = Math.hypot((x - a) / u, (y - b) / v) + (soft(x / 5, y / 4, 37) - .5) * .7 + (soft(x / 1.9, y / 1.6, 38) - .5) * .3; if (e < 2) z = Math.max(z, t - 2.2 * e * e + .2); }
  /* the brook's own cut, its shelving banks, and where it comes out two low bars of what it carried */
  const B = brook(x, y); if (B) { const w = wide(B.s), lv = level(B.s), e = B.d - w + (soft(x / 3, y / 2.6, 39) - .5) * .9, open = ss(SEA_AT - 14, SEA_AT - 2, B.s), side = lv + .1 + Math.max(0, e) * lerp(.3 + .5 * soft(x / 8, y / 7, 40), .2, open); if (e > 0) { if (side < z) z = smin(z, side, .5); } else z = Math.min(z, lv - .32 * (1 - ss(-w, 0, e)) - .06); if (e <= 0 && B.s < SEA_AT - 2) stillLevel[q] = lv; }
  if (x > 636 && x < 676 && y > 116 && y < 141) for (const [a, b, u, v, t] of [[643.5, 131, 7, 3.2, -.15], [662.5, 128.5, 8, 3.4, -.25], [650, 121.5, 5, 2.2, -.75]]) { const e = Math.hypot((x - a) / u, (y - b) / v) + (soft(x / 4, y / 3, 41) - .5) * .5; if (e < 2) z = Math.max(z, t - .55 * e * e); }
  
  /* the yard is graded to the quay's +3.4; the road and the lane lie on their own even beds */
  if (x > 40 && x < 190 && y > 88) { const e = yardIn(x, y); if (e > 0) z = 3.4; else { const run = 8 + 13 * soft(x / 14, y / 12, 42); if (e > -run && d > 0) z = lerp(3.4, z, ss(0, run, -e)); } }
  /* dug ways last: they win over everything but the quay */
  if (dShip[q] < 86) z = smin(z, L.SHIP.bed - .1 + wander(x, y, dShip[q] - L.SHIP.half - 1) / (L.SHIP.side - 1.2), 1.1), z = Math.max(z, L.SHIP.bed - .1);
  if (dFerry[q] < 76 && d <= 2) z = smin(z, L.FERRY.bed - .1 + wander(x, y, dFerry[q] - L.FERRY.half - 1) / (L.FERRY.side - 1.2), 1.1), z = Math.max(z, L.FERRY.bed - .1);
  if (x < 60 && x > -110 && y > 60) { const [a, b, u, v] = L.BERTH.pocket, e = Math.hypot(Math.max(a - x, x - u, 0), Math.max(b - y, y - v, 0)); if (d <= 0) z = Math.min(z, L.FERRY.bed - .1 + Math.max(0, e - .5) / L.BERTH.side); }
  if (x > 59 && x < 190 && y > 88 && yardIn(x, y) > 0) z = 3.4; // the quay is level to its very edge: no dug way bites into it
  h[q] = z; } }
/* the road and lane: level across, on a bed smoothed along their length */
for (const [S, dd, w] of [[L.ROAD.line, dRoad, 3.4], [L.LANE.line, dLane, 2.4]]) { const raw = []; const len = L.lengthOf(S); for (let s = 0; s <= len; s += 2) { const p = L.along(S, s), c = clamp(Math.round((p.x + 950) * 2 - .5), 0, CW - 1), r = clamp(Math.round((219 - p.y) * 2 - .5), 0, CH - 1); raw.push(h[r * CW + c]); } const sm = raw.map((_, i) => { let a = 0, n = 0; for (let k = -9; k <= 9; k++) if (raw[i + k] !== undefined) { a += raw[i + k]; n++; } return Math.max(2.55, a / n); /* never under the highest tide */ });
  for (let r = 0; r < CH; r++) for (let c = 0; c < CW; c++) { const q = r * CW + c; if (dd[q] < w + 6) { const n = near(S, xOf(c), yOf(r)), z = sm[Math.min(sm.length - 1, Math.round(n.s / 2))]; if (sd[q] > 0) h[q] = lerp(z, h[q], ss(w, w + 6, dd[q])); } } }
/* the cutting for the steps up the red cliff: from the foot of the face to its brow, as far up the screen as the face is tall */
const brow = { x: -700, y: 0, z: 0 }; for (let r = CH - 1; r >= 0; r--) { const y = yOf(r), z = h[r * CW + 500]; if (y > 160 && z > top(-700) + .6) { brow.y = y; brow.z = z; break; } } L.LANDING.brow = brow;
for (let r = 0; r < CH; r++) for (let c = 490; c < 511; c++) { const x = xOf(c), y = yOf(r), t = clamp((y - (brow.y - (brow.z - 1.7) * .766)) / ((brow.z - 1.7) * .766), 0, 1); if (Math.abs(x + 700) < 1.05 && t > 0 && y < brow.y + 1) { const q = r * CW + c; h[q] = lerp(1.7, brow.z, t); } }
/* the seams. The neighbours stand in the game, so each gives its own last row or column and this region follows it, eased out over 45 m inland of the edge (18 m on the south).
   North: the city. West: Cumberland and Nine Mile Creek. South: St Peters' and the East Water's -4, which wins the south-west corner */
const ease = (q0, step, n, d0, run) => { for (let k = 0; k < n; k++) h[q0 + k * step] += d0 * (1 - ss(0, run, k)); };
const north = () => { let last = 0; for (let c = 0; c < CW; c++) { if (c < city.w) last = city.z(c, city.hgt - 1) - h[c]; ease(c, CW, 90, c < city.w ? last : last * (1 - ss(0, 90, c - city.w)), 88); } };
const west = () => { for (let r = 0; r < CH; r++) { const y = yOf(r); if (y > -209) ease(r * CW, 1, 100, (y > 1 ? cmb : creek).h(-950.25, y) - h[r * CW], 90); } };
const south = () => { for (let c = 0; c < CW; c++) { const x = xOf(c); ease((CH - 1) * CW + c, -CW, 40, (x < -190 ? stp.h(x, -219.25) : -4) - h[(CH - 1) * CW + c], 36); } };
north(); west(); south(); west(); north();
for (let r = CH - 20; r < CH; r++) ease(r * CW, 1, 100, lerp(-4, -6, ss(-218.75, -209, yOf(r))) - h[r * CW], 90);

/* ---- the ground kinds, one a texel, in the splat order (TerrainSplatSurface.cs) */
const KIND = NB.KIND, K = Object.fromEntries(KIND.map((k, i) => [k, i]));
const kind = new Uint8Array(N), wob = (x, y, s) => (soft(x / 7, y / 6, s) - .5) * 1.0 + (soft(x / 2.1, y / 1.8, s + 1) - .5) * .5;
const TM = require('../src/terminal.cjs'), nearYard = (x, y, r) => { if (r <= 0) return false; for (let a = 0; a < 8; a++) if (TM.surface(x - 60 + r * Math.cos(a * Math.PI / 4), y - 130 + r * Math.sin(a * Math.PI / 4))) return true; return !!TM.surface(x - 60, y - 130); };
/* two layers of noise laid across each other, so no patch keeps the grid's lines */
const blot = (x, y, sz, s) => { const u = x * .81 + y * .58, v = y * .81 - x * .58; return .6 * soft(u / sz, v / sz, s) + .4 * soft((v * 1.7 + 9) / sz, (u * 1.9) / sz, s + 40); };
const nearHouse = (x, y) => L.HOUSES.some((o, i) => { const u = Math.abs(x - o.at[0]) / 12.5, v = Math.abs(y - o.at[1] + 1) / 10.5; return (u ** 3 + v ** 3) ** (1 / 3) + .28 * wob(x, y, 61 + i) + .22 * (soft(x / 5, y / 4, 64) - .5) < 1; });
/* how much a place is a point (+1) or a cove (-1) */
const point = x => x < 0 ? clamp(-sum(x, WEST) / 3, -1, 1) : clamp(-sum(x, EAST) / 2, -1, 1), stony = x => Math.max(0, ...L.BOULDERS.map(([a, b]) => ss(a - 9, a + 5, x) * (1 - ss(b - 5, b + 9, x))));
const reefAt = (x, y) => { let m = 9; for (const [a, b, u, v] of L.REEFS) { if (Math.abs(x - a) > u * 2 || Math.abs(y - b) > v * 2.4) continue; m = Math.min(m, Math.hypot((x - a) / u, (y - b) / v)); } return m; };
/* a neighbour's own ground carried a few metres over the line, in tongues, so no colour stops at an edge */
const over = (x, y) => { const t = -3 + 26 * (.62 * blot(x, y, 14, 71) + .38 * blot(x, y, 4, 72)) ** 1.15, sh = (soft(x / 6, y / 5, 74) - .5) * 7;
  if (x < 330 + 9 * (blot(x, y, 6, 73) - .5) && 219 - y < t) return [city.kind(clamp(x + sh, -949, 329), 219.3), 1]; if (x + 950 < t) return [(y > 1 ? cmb : creek).kind(-950.3, clamp(y + sh, y > 1 ? 1.3 : -218, y > 1 ? 218 : .7)), 1]; if (x < -184 && y + 219 < t * 1.5) return [stp.kind(clamp(x + sh, -949, -191), -219.3), 1]; return null; };
/* at the foot of a bank: high ground within three metres behind it */
const under2 = (q, z) => h[Math.max(0, q - 6 * CW)] - z > .9 || h[Math.max(0, q - 4 * CW)] - z > .9;
const wetKind = new Set(['ripple', 'shelf', 'silt', 'foreshore', 'rockweed', 'mud', 'eelgrass', 'musselbed', 'irishmoss', 'ledge', 'shingle', 'sand']), dryKind = new Set(['grass', 'lawn', 'marram', 'sand', 'heath', 'woodsfloor', 'dirt', 'shingle', 'talus', 'marsh']);
for (let r = 0; r < CH; r++) { const y = yOf(r); for (let c = 0; c < CW; c++) { const x = xOf(c), q = r * CW + c, z = h[q], d = sw[q], w = wob(x, y, 41), west = x < 0; let k;
  const gx = h[q + (c < CW - 1 ? 1 : 0)] - h[q - (c ? 1 : 0)], gy = h[q - (r ? CW : 0)] - h[q + (r < CH - 1 ? CW : 0)], steep = Math.hypot(gx, gy), A = blot(x, y, 5.5, 46), C = blot(x, y, 11, 47), xs = x + 44 * (blot(x, y, 26, 48) - .5) + 9 * w, pt = Math.max(-1, point(west && xs > 0 ? -1 : !west && xs < 0 ? 1 : xs) - ss(-12, -50, d) * .55), e = ledgeR(x, y), rf = d < 4 ? reefAt(x, y) + .3 * w : 9, rocks = Math.max(pt, stony(xs) * .9 * (1 - ss(-14, -46, d)));
  const beach = x > L.BEACH[0] - 14 + 9 * w && x < L.BEACH[1] + 14 + 9 * w && y < 100, hook = !west && x > 385 && x < 570 && y < 80 && near([...L.HOOK, L.HOOK[0]], x, y).d * (inside(L.HOOK, x, y) ? 1 : -1) + 9 * (A - .5) > -1, B = brook(x, y), bw = B ? B.d - wide(B.s) + .6 * w + (B.s > SEA_AT - 16 ? 4.5 * (A - .5) + 3 * (C - .5) : 0) : 99, under1 = Math.max(h[Math.max(c, q - 3 * CW)], h[q - (c > 2 ? 3 : 0)], h[q + (c < CW - 3 ? 3 : 0)]) - z, mouth = !west && Math.hypot(x - 655, (y - 130) * 1.3) < 24 + 6 * w;
  if (e < 1.25 + .2 * w && z > -4.6) k = z > -2.5 + .5 * w ? (blot(x, y, 2.4, 42) > .56 ? 'ledge' : 'rockweed') : blot(x, y, 4, 43) > .56 ? 'irishmoss' : blot(x, y, 3, 45) > .5 ? 'ledge' : 'rockweed';
  else if (rf < 1.25 && z < .7) k = blot(x, y, 2.6, 42) + .12 * (z < -2) > .54 ? (z < -1.9 ? 'irishmoss' : 'ledge') : 'rockweed';
  else if (d <= 0 && z < -2.1 + .5 * w) { k = 'silt'; const f = L.FISH.find(f => Math.hypot((x - f.at[0]) / f.r[0], (y - f.at[1]) / f.r[1]) + .5 * (C - .5) < 1 + .3 * w);
    if (f) k = f.kind === 'eelgrass' ? (A < .38 ? 'sand' : 'eelgrass') : f.kind === 'shingle' ? (A < .3 ? 'silt' : A > .72 ? 'sand' : 'shingle') : f.kind === 'musselbed' ? (A < .36 ? 'shingle' : 'musselbed') : f.kind;
    else if (Math.min(dShip[q] - 35, dFerry[q] - 25) + 22 * (blot(x, y, 24, 50) - .5) + 7 * (C - .5) < 2) k = 'mud';
    else if (bay(x, y) > .38 + .1 * w) k = C > .66 ? 'eelgrass' : C < .36 ? 'silt' : 'mud';
    else if (d > -58 + 34 * (C - .5)) { const deep = z < -4.4; k = rocks > .25 ? (A > .6 ? 'irishmoss' : deep ? 'shelf' : A < .33 ? 'shingle' : 'shelf') : !west && C > .6 && !deep ? 'eelgrass' : west ? (A > .62 ? 'sand' : C > .55 ? 'shingle' : 'shelf') : A > .68 ? 'silt' : 'ripple'; } }
  else if (z < 0 && d < 30) k = mouth ? (bw < .4 ? (A > .4 ? 'shingle' : 'silt') : C > .62 ? 'silt' : 'ripple') : rocks > .2 ? (A > .5 ? 'rockweed' : C > .52 ? 'ledge' : west ? 'shelf' : 'shingle') : west ? (A > .63 ? 'rockweed' : C > .5 ? 'foreshore' : A < .36 ? 'shingle' : 'ripple') : beach || hook ? 'ripple' : x > 455 && x < 560 && y > 40 ? (A > .7 ? 'eelgrass' : C > .5 ? 'ripple' : 'foreshore') : A > .7 ? 'rockweed' : C > .5 ? 'ripple' : 'foreshore';
  else if (B && bw < .3 && B.s < SEA_AT + 2) k = 'shingle';
  else if (B && B.s < SEA_AT - 14 && bw < 2.6 + 7 * C) k = A > .58 && bw < 3.5 ? 'sedge' : C > .6 ? 'grass' : 'marsh';
  else if (d < 34 && z < (west && cliffAt(x) > .5 ? footZ(x) + .4 : 1.45 + .3 * w + (!west && under2(q, z) ? .35 : 0))) { const t = z + .5 * (A - .5) + .3 * w; k = rocks > .3 ? (t > .9 ? 'talus' : 'shingle') : west ? (t > 1.15 ? (C > .5 ? 'talus' : 'shingle') : C > .46 ? 'sand' : 'shingle') : beach || hook || mouth ? 'sand' : t > .75 ? (C > .7 ? 'shingle' : 'sand') : C > .52 ? 'shingle' : 'sand'; }
  else if (steep > .75 && under1 > .95 && d < 40 && !hook && !B) k = west && cliffAt(x) > .3 ? 'ledge' : 'dirt';
  else if (hook) k = z > 1.25 + .5 * w + .5 * (A - .5) ? (C > .7 && z > 2 ? 'grass' : 'marram') : 'sand';
  else if (beach && d < 16 + 7 * w + 9 * (A - .5) + 11 * ss(L.BEACH[0] - 14, L.BEACH[0] + 34, x) * (1 - ss(L.BEACH[1] - 34, L.BEACH[1] + 14, x))) k = 'marram';
  else if (!west && z < 2.35 + .5 * w && d < 11 + 10 * (C - .35)) k = A > .46 ? 'marram' : 'grass';
  else if (nearHouse(x, y)) k = 'lawn';
  else if (!west && x < 210 && y > 100 && nearYard(x, y, .5 + 1.5 * (A - .2) + .5 * w)) k = 'dirt';
  else if (west && cliffAt(x) > .2 && d < 30 + 20 * (C - .5) && blot(x, y, 17, 49) > .57) k = 'heath';
  else if (west && y > 196 + 14 * C && blot(x, y, 20, 49) > .52) k = 'lawn';
  else if (west && blot(x, y, 24, 51) > .68) k = 'heath';
  else if (L.FIELDS.some(f => inside(f.poly, x + 1.5 * w, y + 1.5 * w))) k = 'grass';
  else k = woodAt(x, y) > .42 + .3 * (A - .5) ? 'woodsfloor' : !west && blot(x, y, 15, 52) > .72 ? 'heath' : 'grass';
  { const t = LD.onPath(x, y) + .5 * (A - .5) + .25 * w; if (t < 0 && z > 2 && /grass|lawn|heath|woodsfloor|marram/.test(k)) k = t < -.35 || A > .45 ? 'dirt' : k; }
  const n = over(x, y); if (n && (z > .2 ? dryKind : wetKind).has(n[0]) && !(x > 190 && x < 226 && y > 205)) k = n[0];
  /* the Hen is bare rock to its top */ if ((k === 'sand' || k === 'silt') && Math.abs(x + 800) < 14 && Math.abs(y - 11) < 10) k = 'shelf';
  kind[q] = K[k]; } }

/* ---- the files */
const file = (n, b) => { fs.mkdirSync(OUT, { recursive: true }); fs.writeFileSync(path.join(OUT, n), b); return { fileBytes: b.length, fileSha256: P.sha(b) }; };
const code = new Uint16Array(N); let lo = 99, hi = -99; for (let q = 0; q < N; q++) { code[q] = clamp(Math.round((h[q] - LO) / RG * 65535), 0, 65535); const z = LO + RG * code[q] / 65535; if (z < lo) lo = z; if (z > hi) hi = z; }
/* fresh water stands only where its surface is over the ground and over the highest tide's reach */
const still = new Uint16Array(N); let wet = 0; for (let q = 0; q < N; q++) if (stillLevel[q] && stillLevel[q] > h[q] + .02) { still[q] = Math.round((stillLevel[q] - LO) / RG * 65535); wet++; }
const H16 = P.encode16({ w: CW, h: CH, c: code }), S16 = P.encode16({ w: CW, h: CH, c: still }), tex = {};
tex.height = { file: 'ground/HarbourMouthSeabed_HeightTex_plan.png', format: `16-bit grey PNG (IHDR, one IDAT, IEND), ${CW} x ${CH}, codes big-endian, filter 0, deflate 9`, decode: 'height = -13 + 25 x code / 65535', ...file('HarbourMouthSeabed_HeightTex_plan.png', H16.png), pixelsSha256: H16.pixels };
tex.still = { file: 'ground/HarbourMouthSeabed_StillTex_plan.png', format: tex.height.format, decode: 'code 0 = no still water; else the fresh water’s level = -13 + 25 x code / 65535: the brook', ...file('HarbourMouthSeabed_StillTex_plan.png', S16.png), pixelsSha256: S16.pixels };
'ABCDEF'.split('').forEach((s, n) => { const d = new Uint8Array(N * 4); for (let q = 0; q < N; q++) { const k = kind[q] - n * 4; if (k >= 0 && k < 4) d[q * 4 + k] = 255; } const e = P.encodeRaw8({ w: CW, h: CH, d }), nm = `HarbourMouthSplat${s}.png`; tex['splat' + s] = { file: 'ground/' + nm, format: `8-bit RGBA PNG, ${CW} x ${CH}, filter 0`, decode: 'channels r g b a = ' + [0, 1, 2, 3].map(i => KIND[n * 4 + i] || 'empty').join(', '), ...file(nm, e.png), pixelsSha256: e.pixels }; });
const at = (x, y) => { const c = clamp((x + 950) * 2 - .5, 0, CW - 1.001), r = clamp((219 - y) * 2 - .5, 0, CH - 1.001), i = Math.floor(c), j = Math.floor(r), f = c - i, g = r - j, v = (a, b) => LO + RG * code[Math.min(CH - 1, b) * CW + Math.min(CW - 1, a)] / 65535; return lerp(lerp(v(i, j), v(i + 1, j), f), lerp(v(i, j + 1), v(i + 1, j + 1), f), g); };
const counts = {}; for (let q = 0; q < N; q++) counts[KIND[kind[q]]] = (counts[KIND[kind[q]]] || 0) + 1;
const stats = { texels: N, heightRange: [+lo.toFixed(3), +hi.toFixed(3)], stillTexels: wet, dryM2: Object.fromEntries([['spring_low', -2.2], ['mean', 0], ['spring_high', 2.2]].map(([k, t]) => { let n = 0; for (let q = 0; q < N; q++) if (LO + RG * code[q] / 65535 > t) n++; return [k, n / 4]; })), kindsM2: Object.fromEntries(Object.entries(counts).map(([k, v]) => [k, v / 4])), rule: 'dry: above the tide’s level' };
require('./plan-doc.cjs')({ L, tex, stats, at, file, code, CW, CH, LO, RG, xOf, yOf, sd, NB, SEA_AT, brow });
console.log(JSON.stringify(stats));
