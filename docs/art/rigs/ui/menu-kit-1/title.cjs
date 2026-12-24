'use strict';
/* title.cjs: the painted harbour behind the title. paint(hour) gives four pictures, back to front, each 1296 x 736 at 32 px a metre:
     0 sea    the water and the sky it holds (solid)       1 far   the other side of the harbour
     2 point  the light, the sheds, the landing, the dory  3 near  the workboat at the landing, birds, rain
   They may slide up to DRIFT px against each other: each is painted past its edges by that much, and what stands in one never needs the next. */
const P = require('./lib/px.cjs'), W = require('./lib/world.cjs');
const CW = 1296, CH = 736, DRIFT = 8, SAFE = { x: 393, y: 134, w: 640, h: 360 }, HOURS = ['dawn', 'dusk', 'rain'], NAMES = ['sea', 'far', 'point', 'near'];
const clamp = (v, a, b) => v < a ? a : v > b ? b : v, sm = (a, b, x) => { const t = clamp((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t); };
/* water tones, dark to light: ten flat steps */
const SEA = { dawn: ['#131d2d', '#172539', '#1d2f47', '#283b55', '#3d4862', '#61566c', '#8b6674', '#b57c79', '#d99a80', '#f1c193'],
  dusk: ['#14131f', '#1b182a', '#261c33', '#38203a', '#54263c', '#7a2e3b', '#a53c39', '#cc5738', '#e8803f', '#f8b562'],
  rain: ['#17222a', '#1b2a33', '#20323c', '#273c46', '#304751', '#3b535c', '#486169', '#586f76', '#6a7f84', '#7f9294'] };
const ROCK = { dawn: ['#2a2c3d', '#3b3c50', '#535064', '#756876', '#9c8284'], dusk: ['#241a22', '#3a2529', '#563531', '#7a4a3a', '#a06544'], rain: ['#283036', '#38434a', '#4b575c', '#606c70', '#76817f'] };
/* the outline of the point: water where it is false */
const SHORE = [[694, 446], [686, 410], [700, 372], [728, 338], [742, 300], [770, 268], [806, 240], [850, 196], [930, 160], [1010, 132], [1110, 112], [1200, 96], [1320, 84], [1320, 470], [860, 470], [820, 456], [760, 462], [718, 458]];
const inside = (Q, x, y) => { let k = false; for (let i = 0, j = Q.length - 1; i < Q.length; j = i++) if ((Q[i][1] > y) !== (Q[j][1] > y) && x < (Q[j][0] - Q[i][0]) * (y - Q[i][1]) / (Q[j][1] - Q[i][1]) + Q[i][0]) k = !k; return k; };
const edge = (Q, x, y) => { let b = 1e9; for (let i = 0, j = Q.length - 1; i < Q.length; j = i++) { const ax = Q[j][0], ay = Q[j][1], dx = Q[i][0] - ax, dy = Q[i][1] - ay, t = clamp(((x - ax) * dx + (y - ay) * dy) / (dx * dx + dy * dy), 0, 1), e = Math.hypot(x - ax - t * dx, (y - ay - t * dy) * 1.35); if (e < b) b = e; } return b; };
/* the tone of the sea at a point, 0..9.99 before it is cut to a step */
function seaAt(x, y, hour) { const right = sm(470, 800, x), up = 1 - sm(40, 620, y), path = Math.exp(-(((x - 736 - (y - 200) * 0.06) / (64 + y * 0.08)) ** 2));
  let v = hour === 'rain' ? 1.4 + 3.4 * right * (0.35 + 0.65 * up) : 1.1 + right * (1.2 + 5.2 * up) + path * (2.4 + 1.2 * up) * right;
  const a = P.vn(x / 58, y / 7.5, 11), b = P.vn(x / 23, y / 3.6, 12), c = P.vn(x / 150, y / 34, 13); v += (a - 0.5) * 2.1 + (b - 0.5) * 1.5 + (c - 0.5) * 1.6; return v; }
function sea(hour) { const o = P.mk(CW, CH), T = SEA[hour]; for (let y = 0; y < CH; y++) for (let x = 0; x < CW; x++) P.set(o, x, y, T[clamp(Math.floor(seaAt(x, y, hour)), 0, 9)]);
  if (hour === 'rain') for (let n = 0; n < 420; n++) { const x = Math.floor(P.hsh(n, 1, 71) * CW), y = Math.floor(P.hsh(n, 2, 71) * CH), r = 2 + Math.floor(P.hsh(n, 3, 71) * 5), t = T[clamp(Math.floor(seaAt(x, y, hour)) + 1, 0, 9)]; for (let i = -r; i <= r; i++) { const h = P.rnd(Math.sqrt(r * r - i * i) * 0.5); P.set(o, x + i, y + h, t); if (Math.abs(i) > r - 2 || P.hsh(n, i, 72) > 0.4) P.set(o, x + i, y - h, t); } }
  return o; }
/* what stands over still water, seen again in it: turned over at the water line, broken into slats, thinner the farther down */
function mirror(o, s, X, Y, line, k, reach) { const d = s.d || s.rgba; for (let j = 0; j < reach; j++) { const src = line - j - (Y - s.py); if (src < 0) break; if (src >= s.h) continue; const y = line + j, w = P.vn(3, y / 2.6, 21) - 0.5, dx = P.rnd(w * (2 + j * 0.045)), far = j / reach;
  for (let i = 0; i < s.w; i++) { const q = (src * s.w + i) * 4; if (d[q + 3] < 128) continue; const x = X - s.px + i + dx, gap = P.vn(x / 26, y / 2.4, 23); if (gap < 0.12 + far * 0.62) continue; P.set(o, x, y, [d[q] * 0.72, d[q + 1] * 0.74, d[q + 2] * 0.82], k * (far < 0.35 ? 1 : far < 0.7 ? 0.75 : 0.5)); } } }
const put = (o, s, x, y) => P.blit(o, s, x - s.px, y - s.py);
function shade(o, x, y, rx, ry, a) { for (let j = -ry; j <= ry; j++) for (let i = -rx; i <= rx; i++) if ((i / rx) ** 2 + (j / ry) ** 2 <= 1) { const g = P.get(o, x + i, y + j); if (g[3]) P.set(o, x + i, y + j, [g[0] * a, g[1] * a, g[2] * a]); } }

function far(hour) { const o = P.mk(CW, CH), g = W.ground('Grass', hour), R = ROCK[hour], base = (x) => 34 + (P.vn(x / 90, 1, 31) - 0.5) * 22 + (P.vn(x / 17, 2, 31) - 0.5) * 6 - 16 * sm(700, 1296, x);
  for (let x = 0; x < CW; x++) { const b = P.rnd(base(x)); for (let y = 0; y < b; y++) P.set(o, x, y, g(x, y)); for (let y = b; y < b + 9; y++) P.set(o, x, y, R[clamp(3 - Math.floor((y - b) / 2.6) + (P.hsh(x >> 3, y >> 2, 33) > 0.6 ? 1 : 0), 0, 4)]); for (let y = b + 9; y < b + 34; y++) if (P.vn(x / 24, y / 2.4, 35) > (y - b - 9) / 25) P.set(o, x, y, R[0], 0.6); }
  const list = []; for (let n = 0; n < 40; n++) { const x = Math.floor(n * 33 + P.hsh(n, 1, 37) * 26), key = P.hsh(n, 2, 37) < 0.75 ? 'BlackSpruce' : 'BalsamFir'; list.push([key, n % 3, x, P.rnd(base(x)) - 3 - Math.floor(P.hsh(n, 3, 37) * 14)]); }
  for (const [key, v, x, y] of list.sort((a, b) => a[3] - b[3])) put(o, W.tree(key, { variant: v, stage: 'young' }, hour), x, y); return o; }

function point(hour) { const o = P.mk(CW, CH), g = W.ground('Grass', hour), path = W.ground('Path', hour), R = ROCK[hour], lamp = hour !== 'dawn';
  const L = W.light({ size: 0.15, daymark: 'stripeRed', plinth: 'none' }, hour), red = W.shed('redShed', { weather: 0.55 }, hour), grey = W.shed('netShed', { weather: 0.7 }, hour);
  const home = W.house({ era: 'colonial', shape: 'gable', siding: 'clapboard', body: 'cream', roof: 'asphaltBrown', size: 0.2, windows: 'twoOverTwo', winDensity: 0.6, attic: 'gable', porch: 'none', dormers: 0, chimneys: 1, bay: false, weather: 0.3 }, hour);
  const deck = W.gear('StPeters/SetPieces/stpLandingDeckExtension', hour), DX = 860, DY = 396, boat = W.dory(6, hour), LP = [775, 408], RP = [946, 386], GP = [1112, 380], HP = [1266, 268];
  // seen in the water, farthest first
  mirror(o, L, LP[0], LP[1], 446, 0.62, 270); mirror(o, red, RP[0], RP[1], 520, 0.4, 210); mirror(o, grey, GP[0], GP[1], 520, 0.4, 210);
  // the ground: grass, a worn way, and a skirt of rock down to the water
  for (let y = 60; y < CH; y++) for (let x = 660; x < CW; x++) { if (!inside(SHORE, x, y)) continue; const e = edge(SHORE, x, y) + (P.vn(x / 15, y / 11, 41) - 0.5) * 7; if (e < 2.5) { P.set(o, x, y, R[0]); continue; }
    if (e < 17) { let b1 = 1e9, b2 = 1e9, id = 0, cy0 = 0; const gx = Math.floor(x / 13), gy = Math.floor(y / 8); for (let j = -1; j <= 1; j++) for (let i = -1; i <= 1; i++) { const cx = gx + i, cy = gy + j, px = (cx + 0.2 + P.hsh(cx, cy, 43) * 0.6) * 13, py = (cy + 0.2 + P.hsh(cx, cy, 44) * 0.6) * 8, q = Math.hypot(x - px, (y - py) * 1.5); if (q < b1) { b2 = b1; b1 = q; id = P.hsh(cx, cy, 45); cy0 = py; } else if (q < b2) b2 = q; }
      let k = 1 + Math.floor(id * 2) + (y < cy0 - 1 ? 1 : 0); if (b2 - b1 < 1.6) k = 0; if (e < 6) k = Math.max(0, k - 1); P.set(o, x, y, R[clamp(k, 0, 4)]); continue; }
    const way = Math.abs(y - (404 + (P.vn(x / 40, 3, 47) - 0.5) * 10 - 0.03 * (x - 800))) + (P.vn(x / 9, y / 6, 48) - 0.5) * 7; P.set(o, x, y, way < 13 && x > 800 ? path(x, y) : g(x, y)); }
  // a bright line where the water meets the rock
  for (let y = 60; y < 480; y++) for (let x = 660; x < CW; x++) if (!inside(SHORE, x, y) && inside(SHORE, x, y - 2) && P.vn(x / 11, y, 49) > 0.42) P.set(o, x, y, SEA[hour][hour === 'rain' ? 8 : 7]);
  const things = [], add = (s, x, y, q) => things.push(Object.assign({ s, x, y }, q)); const T = ['BlackSpruce', 'BalsamFir', 'RedSpruce'];
  [[1010, 176, 0], [1064, 158, 1], [1132, 150, 0], [1190, 140, 2], [1262, 132, 1], [1086, 196, 1], [1160, 186, 0], [1290, 176, 0]].forEach(([x, y, k], i) => add(W.tree(T[k], { variant: i % 3, stage: 'young' }, hour), x, y));
  add(home, HP[0], HP[1], { sh: [60, 14] }); add(L, LP[0], LP[1], { sh: [52, 12] }); add(red, RP[0], RP[1]); add(grey, GP[0], GP[1]);
  const TU = ['MeadowMidA', 'MeadowMidB', 'MeadowShortA', 'HeadlandA', 'HeadlandB']; for (let n = 0; n < 150; n++) { const x = 720 + Math.floor(P.hsh(n, 1, 51) * 570), y = 130 + Math.floor(P.hsh(n, 2, 51) * 290); if (!inside(SHORE, x, y) || edge(SHORE, x, y) < 24 || (Math.abs(y - 404) < 26 && x > 790) || (Math.abs(x - 775) < 60 && y > 384) || (Math.abs(x - HP[0]) < 110 && y > 200 && y < HP[1] + 74)) continue; add(W.gear('Grass/GrassTuft_' + TU[Math.floor(P.hsh(n, 3, 51) * 5)], hour), x, y); }
  add(W.gear('Wharf/Decor/netReel', hour), 1034, 372); add(W.gear('Wharf/Decor/woodStack', hour), 858, 372); add(W.gear('Wharf/Decor/oilskinLine', hour), 1196, 392);
  things.sort((a, b) => a.y - b.y); for (const t of things) { if (t.sh) shade(o, t.x + 14, t.y - 2, t.sh[0], t.sh[1], 0.78); put(o, t.s, t.x, t.y); }
  // the landing: its deck, and its piles as far as the water
  const D0 = P.crop({ w: deck.w, h: deck.h, d: deck.d }, 0, 0, deck.w, 206); for (let y = 0; y < 60; y++) for (let x = DX - 6; x < CW; x++) { const Y = DY + 186 + y; if (P.vn(x / 30, Y / 2.6, 55) > 0.16 + y / 62) P.set(o, x, Y, R[0], 0.62); }
  P.blit(o, D0, DX, DY); for (let x = DX; x < CW; x += 1) if (P.get(o, x, DY + 205)[3] === 255 && P.vn(x / 5, 9, 57) > 0.3) P.set(o, x, DY + 206, SEA[hour][hour === 'rain' ? 8 : 6]);
  // the dory at her painter
  mirror(o, boat, 796, 480, 496, 0.6, 46); put(o, boat, 796, 480); rope(o, 864, 474, 948, 492, 9);
  const on = []; const wood = (rel, x, y) => on.push([W.gear(rel, hour), x, y]); wood('StPeters/LandingProps/SetPiece_landingTraps', 1010, 440); wood('Wharf/Decor/trapStack', 1046, 446); wood('Wharf/Decor/trapSingle', 1030, 470); wood('Wharf/Decor/netPile', 1090, 500); wood('Wharf/Decor/floatBags', 1010, 496); wood('Wharf/Decor/baitBarrel', 976, 438); wood('Wharf/Decor/lanternPost', 884, 432); wood('Wharf/Decor/ropeCoil', 900, 486); wood('Wharf/Decor/toteStack', 1092, 442); wood('Wharf/Decor/capstan', 948, 502); wood('Wharf/Decor/weighScale', 1150, 452); wood('Wharf/Decor/toteSingle', 1122, 470); wood('Wharf/Decor/buoyRack', 1220, 448); wood('Wharf/Decor/handTruck', 1186, 470);
  on.push([W.person('dougie_macneil', 'idle', 5, hour, 0, { garment: 'oilskins', outfit: 'oil', hat: 'souwester', hatCol: 'oil' }), 924, 452]); on.sort((a, b) => a[2] - b[2]); for (const [s, x, y] of on) { shade(o, x, y - 1, Math.min(14, s.w >> 2), 4, 0.8); put(o, s, x, y); }
  if (lamp) glow(o, 884, 374, 17, hour); glow(o, LP[0], LP[1] - 176, hour === 'dawn' ? 34 : 58, hour); return o; }
/* a slack line between two points */
function rope(o, x0, y0, x1, y1, sag) { const n = Math.abs(x1 - x0); for (let i = 0; i <= n; i++) { const t = i / n, y = P.rnd(y0 + (y1 - y0) * t + Math.sin(Math.PI * t) * sag); P.set(o, x0 + i, y, '#8f7a5c'); P.set(o, x0 + i, y + 1, '#3f3430'); } }
/* lamplight in three flat steps */
function glow(o, x, y, r, hour) { const c = hour === 'rain' ? [255, 226, 168] : [255, 205, 128]; for (const [k, a] of [[1, 0.10], [0.66, 0.12], [0.34, 0.16]]) { const q = P.rnd(r * k); for (let j = -q; j <= q; j++) for (let i = -q; i <= q; i++) if (i * i + j * j <= q * q) P.set(o, x + i, y + j, c, a); } }

function near(hour) { const o = P.mk(CW, CH), b = W.workboat(2, hour), X = 1080, Y = 648; for (let j = 0; j < 40; j++) for (let x = X - 215; x < X + 215; x++) { const y = Y + 22 + j; if (P.vn(x / 30, y / 2.6, 61) > 0.2 + j / 44) P.set(o, x, y, ROCK[hour][0], 0.6); }
  mirror(o, b, X, Y, Y + 52, 0.5, 44); put(o, b, X, Y); const buoy = (n, x, y) => { const s = W.gear('DeckGear/Buoys/' + n, hour); put(o, s, x, y); };
  const G = hour === 'rain' ? [['glide', 0, 6, 876, 176]] : [['glide', 0, 6, 876, 176], ['fly', 2, 7, 928, 118], ['fly', 5, 6, 846, 96], ['glide', 1, 5, 664, 556]]; for (const [c, f, d, x, y] of G) put(o, W.gull(c, f, d, hour), x, y);
  put(o, W.gull('stand', 0, 6, hour), 872, 414); if (hour === 'rain') for (let n = 0; n < 900; n++) { const x = Math.floor(P.hsh(n, 5, 73) * (CW + 60)), y = Math.floor(P.hsh(n, 6, 73) * CH), l = 7 + Math.floor(P.hsh(n, 7, 73) * 11); for (let i = 0; i < l; i++) P.set(o, x - (i >> 2), y + i, '#a9bcc2', P.hsh(n, 8, 73) > 0.5 ? 0.34 : 0.2); }
  return o; }
const memo = new Map(); function paint(hour) { if (!memo.has(hour)) memo.set(hour, [sea(hour), far(hour), point(hour), near(hour)]); return memo.get(hour); }
/* where a screen's window falls on the picture: the smallest whole scale that covers the screen, the safe middle held in the middle */
function windowFor(w, h) { let k = 1; while (w / k > CW - 2 * DRIFT || h / k > CH - 2 * DRIFT) k++; const vw = Math.ceil(w / k), vh = Math.ceil(h / k); return { scale: k, w: vw, h: vh, x: clamp(P.rnd(SAFE.x + SAFE.w / 2 - vw / 2), DRIFT, CW - DRIFT - vw), y: clamp(P.rnd(SAFE.y + SAFE.h / 2 - vh / 2), DRIFT, CH - DRIFT - vh) }; }
function view(layers, w, h, off) { const q = windowFor(w, h), o = P.mk(w, h); layers.forEach((l, i) => { const [dx, dy] = off ? off[i] : [0, 0]; P.blit(o, P.crop(l, q.x + dx, q.y + dy, q.w, q.h), 0, 0, q.scale); }); return o; }
module.exports = { CW, CH, DRIFT, SAFE, HOURS, NAMES, SEA, paint, windowFor, view };