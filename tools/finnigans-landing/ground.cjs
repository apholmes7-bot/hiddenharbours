'use strict';
/* The main port city's ground, from the drawn plan (docs/art/rigs/main-port-city-kit/scene).
     node tools/finnigans-landing/ground.cjs [outDir] [previewDir]
   Writes the height sheet, the still-water sheet, six splat sheets, plan.json and surface-rules.json, and fails if a seam, a
   dredged depth or a boat's berth is wrong. Shapes stay in the kit; this file only turns them into metres of height.
   The kit's chart runs x -220..1060 east, y -262..458 SOUTH. The region's own metres are centred, y NORTH:
     x = chart x - 420,  y = 98 - chart y. A texel's middle is chart x = -220 + (col + .5)/2, chart y = -262 + (row + .5)/2. */
const fs = require('fs'), path = require('path'), ROOT = path.resolve(__dirname, '../..'), KIT = path.join(ROOT, 'docs/art/rigs/main-port-city-kit/scene');
const P = require(path.join(ROOT, 'docs/art/rigs/harbour-mouth-1/lib/png.cjs')), L = require(path.join(KIT, 'regionLand.cjs')), plan = require(path.join(KIT, 'plan.cjs')).region;
const { ss, soft, sd, BRIDGES } = L, clamp = (v, a, b) => Math.max(a, Math.min(b, v)), lerp = (a, b, t) => a + (b - a) * t;
const OUT = process.argv[2] || path.join(ROOT, 'Assets/_Project/Data/Terrain/FinnigansLandingGround'), PRE = process.argv[3];
const W = 2560, H = 1440, N = W * H, LO = -13, RG = 25, xOf = c => -220 + (c + .5) / 2, yOf = r => -262 + (r + .5) / 2;
/* the kit draws its water .9 m over mean sea level and its street 2.3 m over that */
const DRAWN = .9, STREET = 3.2, LOW = -2.2, HIGH = 2.2;

/* ---- dug water, by least depth at the lowest tide: [bed, x0, y0, x1, y1] and swept lines [bed, half width, points] */
const D25 = LOW - 2.6, D55 = LOW - 5.6, D8 = LOW - 8.1, TURN = { at: [592, 213], r: 110 };
const POCKETS = [[D25, 66, 66.4, 138, 132], [D55, 138, 66.4, 272, 142], [D55, 50, 150, 268, 203], [D55, 272, 66.4, 519, 130], [D8, 519, 80.4, 758, 140], [D8, 44, 237, 500, 276], [D55, 224, 140, 520, 240]];
const WAYS = [[D8, 37, [[450, 470], [450, 440], [463, 412], [482, 380], [497, 350], [520, 312], [552, 268], TURN.at]], [D8, 40, [[236, 256], [420, 254], [520, 236]]], [D55, 13, [[806, 190], [770, 200], [700, 200]]]];
const lineDist = (S, x, y) => { let b = 1e9; for (let i = 0; i + 1 < S.length; i++) { const [ax, ay] = S[i], vx = S[i + 1][0] - ax, vy = S[i + 1][1] - ay, t = clamp(((x - ax) * vx + (y - ay) * vy) / (vx * vx + vy * vy || 1), 0, 1); b = Math.min(b, Math.hypot(x - ax - t * vx, y - ay - t * vy)); } return b; };
const SIDE = 2.5, dug = (x, y) => { let z = 9; for (const [b, x0, y0, x1, y1] of POCKETS) z = Math.min(z, b + Math.max(0, wander(x, y, Math.hypot(Math.max(x0 - x, x - x1, 0), Math.max(y0 - y, y - y1, 0)))) / SIDE);
  if (x > 200 && y > 60) for (const [b, w, S] of WAYS) z = Math.min(z, b + Math.max(0, lineDist(S, x, y) - w) / SIDE);
  return Math.min(z, D8 + Math.max(0, Math.hypot(x - TURN.at[0], y - TURN.at[1]) - TURN.r - 1) / SIDE); };
/* the rivers' channels keep 2 m at the lowest tide, and every boat the plan draws on the flats has her own dug berth with a gut out to the nearest
   deep water: at low tide the flats dry round her and she still floats */
const CROSSING = { x: 28, point: 303.5, city: 256, dock: 9 };
const RIVER = LOW - 2.1, GUTS = [{ bed: LOW - 1.5, half: 5, line: [[28, CROSSING.point + 1], [28, CROSSING.city - 1]], box: [0, 230, 56, 330] }];
/* a dug side wanders as mud does, runs into its neighbour without a crease, and never narrows the way it serves */
const smin = (p, q, k) => { const h = Math.max(k - Math.abs(p - q), 0) / k; return Math.min(p, q) - h * h * k / 4; }, wander = (x, y, d) => d <= 0 ? 0 : d + (soft(x / 9, y / 8, 61) - .35) * 9 * ss(0, 5, d) + (soft(x / 3.1, y / 2.7, 62) - .4) * 2.4 * ss(0, 2, d);
const spanHalf = (x, y) => { let w = 6; for (const [bx, by] of BRIDGES) if (Math.abs(x - bx) < 60) w = Math.max(w, 6 + 8 * (1 - ss(14, 44, Math.abs(y - by)))); return w; };
const channel = (x, y) => RIVER + Math.max(0, wander(x, y, L.cut(x, y) - spanHalf(x, y))) / SIDE;
const river = (x, y) => { let z = channel(x, y); for (const g of GUTS) { if (x < g.box[0] || y < g.box[1] || x > g.box[2] || y > g.box[3]) continue; const d = lineDist(g.line, x, y) - g.half; if (d > 34) continue; z = smin(z, g.bed + Math.max(0, wander(x, y, d) + (soft(x / 21, y / 17, 65) - .72) * 17 * ss(0, 7, d)) / 3.8 + Math.max(0, 5 + sd(x, y)) * .8 * ss(0, 2, d), 1.6); } return z; };
/* the crossing's two landings: a low headland under each dock's inner end, and firm ground under its path all the way to the high ground, over the highest tide.
   The shoulders run out gently to the sides and steeply to the front, where the boat lies */
const LANDINGS = [{ front: 1, line: [[CROSSING.x, CROSSING.point + CROSSING.dock - .6], [20, 321.5], [8, 330], [-8, 334.5], [-24, 336], [-34.6, 333.8]] }, { front: -1, line: [[CROSSING.x, CROSSING.city - CROSSING.dock + .6], [29.5, 238], [32.5, 229], [35, 223.4]] }];
const landing = (x, y) => { let z = -99; for (const { front, line } of LANDINGS) { const ahead = Math.max(0, front * (line[0][1] - y)), d = lineDist(line, x, ahead ? line[0][1] : y); if (d > 26) continue;
  z = Math.max(z, 2.95 - Math.max(0, Math.hypot(d, ahead * 2.7) - 1.8 - (soft(x / 6, y / 5, 63) - .5) * 2.4) * .42); } return z; };
const rise = (z, l) => l < -90 ? z : -smin(-z, -l, 1.4);
/* the walled ground: the quays and the mole stand straight up out of the water */
const walled = (x, y) => plan.lands.some(([a, b, c, d]) => x >= a && x < c && y >= b && y < d);

/* ---- one texel: its kind and height, by the kit's own rules (groundRegion.cjs terrain), its drawn water set at .9 m */
const T = { k: '', v: 0, z: 0 }, put = (k, v, e) => { T.k = k; T.v = v; T.z = e + DRAWN; };
function terrain(x, y) {
  const d = sd(x, y); if (walled(x, y)) { const g = plan.ground(x, y); return put(g[0], g[1], STREET - DRAWN); }
  if (d < -30) { const e = Math.max(-6.9, L.bars(x, y)); return e > -.3 ? put('ripple', .4, e) : put('mud', .5, e); }
  const roll = (soft(x / 46, y / 40, 13) - .5) * .5 * ss(16, 40, d);
  if (d > 24) { const g = plan.ground(x, y); return put(g[0], g[1], 2.3 + (y > 66 || x < -40 || x > 850 ? roll : 0)); }
  const f = L.fall(x, y), m = L.marsh(x, y) * (1 - f), w0 = L.wave(x, y, f); let n = 0, fr = 0;
  if (f || m) { const u = x + (soft(x / 6, y / 5, 86) - .5) * 9 + (soft(x / 1.9, y / 1.6, 88) - .5) * 3.4, v = y + (soft(x / 5, y / 6, 87) - .5) * 9 + (soft(x / 1.7, y / 1.8, 90) - .5) * 3.4; fr = L.fall(u, v); n = m && L.marsh(u, v) * (1 - fr); }
  if (f > L.STAND ? d > 0 : d + w0 > 0) {
    const D = Math.max(0, d + w0), g = plan.ground(x, y); if (f > .35 || (fr > .1 && (f > 0 || D > 3))) return put(g[0], g[1], 2.3);
    const wm = (3 + 13 * m) * ss(.08, .6, n) * (.75 + .5 * soft(x / 6, y / 5, 89)); if (D < wm && g[0] !== 'lawn' && g[0] !== 'sand') return put('marsh', .08 + .9 * D / wm, .37 + .8 * D / wm);
    return D < 1.6 ? put('grass', .2, .4 + D * .4) : put(g[0], g[1], 1.04 + Math.min(1.26, (D - 1.6) * .12)); }
  const south = f > 0 ? Math.max(0, sd(x, y - .5) - sd(x, y + .5)) : 0, q = Math.max(.01, -(d + w0)) / plan.apron(x, y), w = 2.8 + 3.6 * soft(x / 13, y / 11, 83) + 4.5 * m + f * plan.bankAt(x, y) * .766 * south, k = q - w;
  let e = k < -.15 ? .36 - .3 * q / (w - .15) : k < .15 ? -.4 * k : k < 5 ? -.06 - .74 * (k - .15) / 4.85 : Math.max(-6.9, -.8 - .7 * (k - 5)); if (e < .16) { const b = L.bars(x, y); if (b > e && (b > 0 || e < -.1)) { e = b; if (e > -.3) return put('ripple', .4, e); } }
  return e < -.3 ? put('mud', .5, e) : q < w * .4 * ss(.3, .9, n) ? put('marsh', .12, e) : put(n > .15 && q > w * (1 - .55 * ss(.15, .85, n)) ? 'ripple' : 'foreshore', .5, e); }

/* every boat of the plan floats where she is drawn at the lowest tide: draughts are the plan's where it gives them, else a guess on the deep side */
const DRAFT = [[/^(skiff|punt|dory|dinghy|canoe|tender|oysterskiff|leasescow)/, .5], [/^(cruiser|lobster|cape|convertible|musselboat|lifeboat|landing)/, 1.4], [/^sloop88/, 4.6], [/^sloop/, 1.8], [/^(tug|scalloper|seiner|dragger|schooner|carrier|barge)/, 3.2], [/^trawler/, 4.8], [/^(exp120|my84|skybridge)/, 2.4], [/^yacht/, 3.6], [/^packet/, 5], [/^tanker/, 6.5], [/^liner/, 6]], AFLOAT = /_(n|s|e|w|ne|nw|se|sw)(_loaded)?$/;
const place = {}, boats = []; for (const i of plan.water) { const on = i.on && place[i.on], x = on ? on.x + i.dx / 32 : i.x, y = on ? on.y + i.dy / 32 : i.y; if (i.id) place[i.id] = { x, y }; const f = DRAFT.find(d => d[0].test(i.c)); if (f && AFLOAT.test(i.c)) boats.push({ c: i.c, x, y, draft: f[1] }); }
/* the drawn flats lie awash at mean water and dry near the lowest tide only */
const flats = (x, y, z) => { const s = -sd(x, y); if (s <= 1) return z; const t = ss(1, 11, s) * (1 - ss(0, .5, L.bars(x, y))); return lerp(z, Math.min(z - 1.3, -1.45 + (soft(x / 26, y / 21, 64) - .5) * .8 + Math.max(-9, Math.min(0, z + .9)) * .8), t); };
const natural = (x, y) => { terrain(x, y); return flats(x, y, T.z); }, water = (x, y) => sd(x, y) < -1 && !walled(x, y);
for (const b of boats) { const bed = LOW - b.draft - .4, deep = (x, y) => Math.min(natural(x, y), dug(x, y), channel(x, y)) <= bed; if (deep(b.x, b.y)) continue;
  let to = null; for (let d = 2; d < 90 && !to; d += 2) for (let k = 0; k < 24 && !to; k++) { const u = Math.cos(k * Math.PI / 12), v = Math.sin(k * Math.PI / 12); if (!deep(b.x + d * u, b.y + d * v)) continue; let clear = true; for (let e = 0; e <= d; e += 1) if (!water(b.x + e * u, b.y + e * v)) { clear = false; break; } if (clear) to = [b.x + d * u, b.y + d * v]; }
  if (!to) throw new Error('no deep water near ' + [b.c, b.x, b.y].join(' '));
  const m = 40, s = b.draft < 1 ? 2 : 5; GUTS.push({ bed, half: b.draft < 1 ? 2.5 : 4, line: [[b.x - s, b.y], [b.x + s, b.y], to], box: [Math.min(b.x - s, to[0]) - m, Math.min(b.y, to[1]) - m, Math.max(b.x + s, to[0]) + m, Math.max(b.y, to[1]) + m] }); }

const KIND = ['grass', 'marram', 'sand', 'shingle', 'ripple', 'shelf', 'silt', 'dirt', 'marsh', 'sedge', 'foreshore', 'talus', 'ledge', 'rockweed', 'musselbed', 'oysterreef', 'eelgrass', 'irishmoss', 'lawn', 'mud', 'path', 'woodsfloor', 'heath', 'tilled'], K = Object.fromEntries(KIND.map((k, i) => [k, i]));
const h = new Float32Array(N), kind = new Uint8Array(N);
for (let r = 0; r < H; r++) { const y = yOf(r); for (let c = 0; c < W; c++) { const x = xOf(c), q = r * W + c; terrain(x, y); let z = T.z, k = T.k; if (K[k] === undefined) throw new Error('no such ground: ' + k);
  if (!walled(x, y)) { if (sd(x, y) <= 0) z = Math.min(flats(x, y, z), dug(x, y), river(x, y)); const l = landing(x, y); if (l > z && l > 2.3) k = 'grass'; z = rise(z, l); }
  h[q] = z; kind[q] = K[k]; } }

/* ---- the seams. West: Cumberland stands at 6 m along y 116..458 of the chart; the ground rises to it as
   a long uneven slope with a grassed bank that wanders and gives out, and eases to a plain grade where the Point road climbs it. South: the Harbour Mouth's own
   north row, texel for texel, eased out over 45 m */
const south = require(path.join(ROOT, 'docs/art/rigs/harbour-mouth-1/ground/seams.json')).rows.find(s => s.id === 'seam.hbm_city').heights.map(p => p[1]);
if (south.length !== W) throw new Error('the south row is ' + south.length);
for (let r = 0; r < H; r++) { const t = ss(97, 113, yOf(r)); if (!t) continue; const d = (6 - h[r * W]) * t; const y = yOf(r), road = 1 - ss(9, 26, Math.abs(y - 377.6)), foot = (55 + 70 * soft(y / 31, 3.7, 71)) * (1 - road) + 70 * road;   /* metres: where the slope runs out */
  const at = 9 + 34 * soft(y / 23, 9.1, 72), bank = .5 * ss(.3, .55, soft(y / 37, 5.3, 73)) * (1 - road);   /* where the bank stands, and its share of the rise */
  for (let c = 0; c < 256; c++) { const m = c / 2, x = xOf(c); if (sd(x, y) > 0) h[r * W + c] += d * ((1 - bank) * (1 - ss(0, foot, m)) + bank * (1 - ss(at, at + 4.5, m))) * ss(0, 16, sd(x, y)); } }
for (let c = 0; c < W; c++) { const d = south[c] - h[(H - 1) * W + c]; for (let k = 0; k < 90; k++) h[(H - 1 - k) * W + c] += d * (1 - ss(0, 88, k)); }
/* the ways win over the easing, but for the last texels, which are the neighbour's */
for (let r = 0; r < H - 6; r++) for (let c = 0; c < W; c++) { const q = r * W + c, x = xOf(c), y = yOf(r); if (h[q] < 0 && !walled(x, y) && sd(x, y) <= 0) h[q] = rise(Math.min(h[q], dug(x, y), river(x, y)), landing(x, y)); }
/* what lies on the bottom, from its final height: silt in the deep, mud on the flats, weed on the quiet shelves */
for (let r = 0; r < H; r++) for (let c = 0; c < W; c++) { const q = r * W + c, x = xOf(c), y = yOf(r), z = h[q]; if (z < LOW - .3 && kind[q] === K.mud) { const deep = z < -5.2 + (soft(x / 9, y / 8, 41) - .5) * 1.2, weed = z > -5 && x > 0 && soft(x / 14, y / 11, 42) > .58; kind[q] = weed ? K.eelgrass : deep ? K.silt : K.mud; } }

/* where a buoy floats at the lowest tide */
const marksAt = (list) => list.filter(([x, y]) => at(x + 420, 98 - y) < LOW - 1.5);

/* ---- the checks */
const at = (x, y) => h[clamp(Math.floor((y + 262) * 2), 0, H - 1) * W + clamp(Math.floor((x + 220) * 2), 0, W - 1)], bad = [], say = (ok, s) => { if (!ok) bad.push(s); };
for (let r = 760; r < H; r++) say(Math.abs(h[r * W] - 6) < .11, `west seam ${yOf(r)}: ${h[r * W].toFixed(2)}`);
for (let c = 0; c < W; c++) say(Math.abs(h[(H - 1) * W + c] - south[c]) < .02, `south seam ${xOf(c)}`);
for (let a = 0; a < 360; a += 2) for (let e = 0; e < TURN.r; e += 2) say(at(TURN.at[0] + e * Math.cos(a * Math.PI / 180), TURN.at[1] + e * Math.sin(a * Math.PI / 180)) <= LOW - 8, `turning circle ${a}/${e}`);
for (let y = 214; y < 458; y++) { const S = WAYS[0][2]; for (let i = 0; i + 1 < S.length; i++) if ((S[i][1] - y) * (S[i + 1][1] - y) <= 0) { const x = lerp(S[i][0], S[i + 1][0], (y - S[i][1]) / (S[i + 1][1] - S[i][1])); for (let e = -35; e <= 35; e++) say(at(x + e, y) <= LOW - 8 + (y > 450 ? .15 : .02), `entrance ${y} ${e}: ${at(x + e, y).toFixed(2)}`); break; } }
for (const [b, , s, e] of [['bridge', 0, ...BRIDGES[0]], ['bridge', 0, ...BRIDGES[1]]]) for (let v = -11; v <= 11; v++) for (let u = -22; u <= 18; u += 2) if (!u || Math.abs(v) < 3) say(at(s + v, e - u) < LOW - 1.5, `${b} ${s} across ${v} north ${u}: ${at(s + v, e - u).toFixed(2)}`);
for (const [k, ys] of [['point', [CROSSING.point + CROSSING.dock - .5, CROSSING.point + CROSSING.dock + 3]], ['city', [CROSSING.city - CROSSING.dock - 12, CROSSING.city - CROSSING.dock + .5]]]) for (let y = ys[0]; y <= ys[1]; y += .5) say(at(CROSSING.x, y) > HIGH + .3, `landing ${k} ${y}: ${at(CROSSING.x, y).toFixed(2)}`);
const dry = boats.filter(b => LOW - at(b.x, b.y) < b.draft); for (const b of dry) say(false, 'aground at the lowest tide: ' + [b.c, b.x.toFixed(1), b.y.toFixed(1), (LOW - at(b.x, b.y)).toFixed(2), b.draft].join(' '));
let lo = 99, hi = -99; for (const z of h) { if (!(z > LO && z < LO + RG)) { say(false, 'a height off the sheet: ' + z); break; } if (z < lo) lo = z; if (z > hi) hi = z; }
console.log(`heights ${lo.toFixed(2)}..${hi.toFixed(2)}; ${boats.length} boats, ${GUTS.length} in berths dug in the flats, ${dry.length} aground at ${LOW}`);
if (bad.length) { console.error(bad.length + ' FAILED\n  ' + bad.slice(0, 20).join('\n  ')); process.exitCode = 1; }

/* ---- the files */
fs.mkdirSync(OUT, { recursive: true }); const file = (n, b) => { fs.writeFileSync(path.join(OUT, n), b); return { file: n, fileBytes: b.length, fileSha256: P.sha(b) }; };
const code = new Uint16Array(N); for (let q = 0; q < N; q++) code[q] = clamp(Math.round((h[q] - LO) / RG * 65535), 0, 65535);
const textures = {}, H16 = P.encode16({ w: W, h: H, c: code }), S16 = P.encode16({ w: W, h: H, c: new Uint16Array(N) }), NAME = 'FinnigansLanding';
textures.height = { ...file(NAME + 'Seabed_HeightTex_plan.png', H16.png), pixelsSha256: H16.pixels, decode: 'height = -13 + 25 x code / 65535' };
textures.still = { ...file(NAME + 'Seabed_StillTex_plan.png', S16.png), pixelsSha256: S16.pixels, decode: 'code 0 = no still water; this region has none' };
'ABCDEF'.split('').forEach((s, n) => { const d = new Uint8Array(N * 4); for (let q = 0; q < N; q++) { const k = kind[q] - n * 4; if (k >= 0 && k < 4) d[q * 4 + k] = 255; } const e = P.encodeRaw8({ w: W, h: H, d }); textures['splat' + s] = { ...file(`${NAME}Splat${s}.png`, e.png), pixelsSha256: e.pixels, channels: KIND.slice(n * 4, n * 4 + 4) }; });
const doc = { schema: 'hidden-harbours/finnigans-ground-plan@1', id: 'terrain_plan.finnigans_landing', source: 'tools/finnigans-landing/ground.cjs', region: { id: 'region.finnigans_landing', name: "Finnigan's Landing", centre: [0, 0], size: [1280, 720], perMetre: 2, texels: [W, H], range: [LO, LO + RG] }, tide: { mean: 0, amplitude: 2.2 }, street: STREET,
  dug: { note: 'water left at the lowest tide, metres; places in the region\'s own metres', small_marina: 2.5, great_marina: 5.5, park_basin: 5.5, fish_quay: 5.5, long_quay: 8, mole_south: 8, mole_north: 5.5, entrance: { depth: 8, width: 70 }, turning_circle: { depth: 8, centre: [TURN.at[0] - 420, 98 - TURN.at[1]], diameter: 220 } }, bridges: BRIDGES.map(([x, y], i) => ({ id: 'bridge.finnigans_' + ['river', 'east_river'][i], at: [x - 420, 98 - y] })),
  crossing: { note: 'the scow from the Point to the city: each dock\'s seaward end, and which way it runs out', point: { at: [CROSSING.x - 420, 98 - CROSSING.point], dir: 'n' }, city: { at: [CROSSING.x - 420, 98 - CROSSING.city], dir: 's' }, dock: { length: CROSSING.dock, width: 1.5, elevation: STREET } },
  truck: { note: 'one pickup on the north verge by the river bridge, facing it', at: [-380, 292.4], heading: 90 },
  works: { note: 'Route 91 stops at a road works barrier short of the west edge', at: [-627, 292.6], across: 5.4, pieces: { trestle: [[.25, -2.1], [-.3, -.75], [.15, .7], [-.15, 2.05]], cone: [[1.5, -2.5], [2.6, -1.3], [2.3, 1.2], [1.2, 2.55]], sign: [[1.6, 5.4]], gravel: [[-2.4, -1.5]] } },
  marks: { note: 'a line of north cardinal buoys inside the open south edge, and east cardinals on the west arm: the good water is this side of them', north: marksAt([...Array(24)].map((_, i) => [-190 + i * 26, -343])), east: marksAt([[-626, 49], [-626, 60]]) },
  walls: plan.sheets.filter(s => /^(quay_|wall_granite)/.test(s.c)).map(s => ({ cell: s.c, at: [+(s.x - 420).toFixed(2), +(98 - s.y).toFixed(2)] })),
  berths: boats.map(b => [+(b.x - 420).toFixed(2), +(98 - b.y).toFixed(2), b.draft]),
  quays: [[[66, 66.4], [519, 66.4], [519, 80.4], [753, 80.4]], [[44, 203], [224, 203], [224, 237], [44, 237]]].map(l => l.map(([x, y]) => [+(x - 420).toFixed(2), +(98 - y).toFixed(2)])), textures };
fs.writeFileSync(path.join(OUT, 'plan.json'), JSON.stringify(doc, null, 1) + '\n');
fs.writeFileSync(path.join(OUT, 'surface-rules.json'), JSON.stringify({ schema: 'hidden-harbours/finnigans-surface-rules@1', order: 'TerrainSplatSurface.cs: splat A r g b a, then B .. F', kinds: KIND, note: 'one kind a texel at full weight; streets and walks are the road floor, not paint' }, null, 1) + '\n');
if (PRE) { const C = { grass: [98, 128, 70], marram: [150, 150, 90], sand: [205, 185, 135], ripple: [150, 130, 105], silt: [70, 82, 84], marsh: [120, 140, 70], foreshore: [165, 120, 90], eelgrass: [40, 90, 70], lawn: [120, 155, 80], mud: [110, 92, 78], woodsfloor: [70, 88, 52], tilled: [125, 88, 60] };
  for (const [n, t] of [['low', LOW], ['high', HIGH]]) { const w = 1280, d = new Uint8Array(w * 720 * 4); for (let r = 0; r < 720; r++) for (let c = 0; c < w; c++) { const q = r * 2 * W + c * 2, i = (r * w + c) * 4; let p = (C[KIND[kind[q]]] || [255, 0, 255]).slice(); const e = t - h[q]; if (e > 0) { const a = Math.min(.92, .35 + e * .09); p = p.map((v, j) => lerp(v, [30, 62, 92][j], a)); } const s = clamp((h[q] - h[Math.max(0, q - 1 - W)]) * 22, -30, 30); for (let j = 0; j < 3; j++) d[i + j] = clamp(p[j] + s, 0, 255); d[i + 3] = 255; } fs.writeFileSync(path.join(PRE, `ground-${n}.png`), P.encode({ w, h: 720, d })); } }
