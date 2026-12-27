'use strict';
/* airmap.cjs: the world plan with the proposed airports and strips on it, and the minutes by air beside the minutes by sea. Made for a phone: 800 dots wide, doubled. Not on the player's chart.
   node airmap.cjs            writes chart/world-by-air.png */
const path = require('path'), { Sheet, textW } = require('./lib/sheet.cjs'), F = require('./lib/frame.cjs'), B = require('./lib/bed.cjs'), L = require('./lib/land.cjs'), S = require('./lib/skies.cjs'), A = require('./air.cjs'), { R, TIDE } = require('./world.cjs');
const K = 13, BOX = { x0: -4430, x1: 5900, y0: -2310, y1: 2975 }, MX = 2, MT = 62;
const dot = (x, y) => [MX + (x - BOX.x0) / K, MT + (BOX.y1 - y) / K];
const INK = '#22303a', LAND = '#e2d3ac', DRAWN = '#d2bf90', SHORE = '#8d7c55', SEA = '#dbe6e6', DEEP = '#c9dadd', AIR = '#a3342c', SHIP = '#5f8c9c', PAGE = '#f4eedd', LIGHT = '#fbf7ea', EDGE = '#a9b5b2', ROOM = '#8fb37a', ICE = '#4d86a8';
/** ground: sea, sand and country, darker where some region holds it; the regions' sides faint */
function ground(P, w, h, high) { high = high || B.world; const z = new Float32Array(w * h), kind = new Uint8Array(w * h); for (let Y = 0; Y < h; Y++) for (let X = 0; X < w; X++) { const x = BOX.x0 + (X + .5) * K, y = BOX.y1 - (Y + .5) * K; z[Y * w + X] = high(x, y); kind[Y * w + X] = z[Y * w + X] > TIDE.high ? (F.where(x, y) ? 3 : 2) : z[Y * w + X] < -12 ? 0 : 1; }
  for (const [Q, a, b] of L.RIVERS) { const m = F.long(Q); for (let d = 0; d <= m; d += 5) { const [x, y] = F.along(Q, d), r = (a + (b - a) * d / m) / 2 / K, X = (x - BOX.x0) / K, Y = (BOX.y1 - y) / K; for (let j = Math.floor(Y - r); j <= Y + r; j++) for (let i = Math.floor(X - r); i <= X + r; i++) if (i >= 0 && j >= 0 && i < w && j < h && Math.hypot(i + .5 - X, j + .5 - Y) <= Math.max(.7, r)) kind[j * w + i] = 1; } }
  for (let Y = 0; Y < h; Y++) for (let X = 0; X < w; X++) { const k = kind[Y * w + X], at = (a, b) => a < 0 || b < 0 || a >= w || b >= h ? k : kind[b * w + a], rim = k > 1 && [[1, 0], [-1, 0], [0, 1], [0, -1]].some(([a, b]) => at(X + a, Y + b) < 2); P.dot(X + MX, Y + MT, rim ? SHORE : k === 3 ? DRAWN : k === 2 ? LAND : k ? SEA : DEEP); } }
const box = r => { const [a, b] = dot(r[0], r[3]).map(Math.round), [c, d] = dot(r[2], r[1]).map(Math.round); return [a, b, c - a + 1, d - b + 1]; };
function disc(P, X, Y, n, c) { P.disc(X, Y, 10, c || LIGHT); P.ring(Math.round(X), Math.round(Y), 10, INK); P.text(n, X, Y - 7, INK, 2, { align: 'c' }); }
/* where a place's number stands, off its runway: dots right and down of the middle */
const OFF = { FIN: [-42, -10], NSN: [18, 22], KNG: [-52, -2], OUT: [34, 2], GTD: [-30, 6], SAN: [0, 18] };
const NAMES = [['HOME', -900, 1080], ['ST PETERS', 760, -350], ['KINGSBRIDGE', -3560, -330], ['PORT HARDING', -3560, -2080], ['NEW', 4760, -330], ['SCOTLAND', 4760, -560], ['MARTIN', 3860, 1330], ['ISLANDS', 3860, 1110], ['HOLLETT\'S', 3160, 2850], ['HARBOUR', 3160, 2640], ['FINNIGAN\'S LANDING', 940, 1660], ['EAST POINT', 2530, -250], ['BURNT POINT SHORE', 1330, -2010], ['PORT ST. AUBIN', -3480, 480]];
function label(P, a, b, t, o) { const s = o.text, w = textW(s, 2), p = A.PLACES[a].at, q = A.PLACES[b].at, [X, Y] = dot(p[0] + (q[0] - p[0]) * t, p[1] + (q[1] - p[1]) * t), x = Math.round(X - w / 2 + (o.dx || 0)), y = Math.round(Y - 8 + (o.dy || 0)); P.fill(x - 4, y - 3, w + 8, 21, LIGHT); P.frame(x - 4, y - 3, w + 8, 21, o.c || AIR); P.text(s, x, y, INK, 2); }
const SHIFT = { 'KNG GTD': { dx: -3, dy: -8 }, 'FIN SAN': { dy: 12 } };
function draw() { const w = 800, mw = Math.round((BOX.x1 - BOX.x0) / K), mh = Math.round((BOX.y1 - BOX.y0) / K), list = Object.entries(A.PLACES), row = 62, h = MT + mh + 58 + list.length * row + 34, P = new Sheet(w, h, PAGE);
  P.text('BY AIR: A PROPOSAL', 12, 10, INK, 3); P.text('Three airports, two strips, and one on the winter ice.', 12, 38, INK, 2);
  ground(P, mw, mh); for (const r of F.list) { const q = box(r.rect); P.frame(...q, EDGE); }
  for (const l of S.chains()) P.way(l.map(p => dot(...p)), SHIP, { dash: [2, 3] });
  for (const [, p] of list) if (p.room || p.more) { const q = box(p.room || p.more); P.fill(...q, ROOM); P.frame(...q, INK); }
  for (const [a, b] of A.FLIGHTS) { const p = dot(...A.PLACES[a].at), q = dot(...A.PLACES[b].at), ice = A.PLACES[a].winter || A.PLACES[b].winter; P.line(...p, ...q, LIGHT, { w: 4 }); P.line(...p, ...q, ice ? ICE : AIR, { w: 2, dash: ice ? [4, 5] : [9, 4] }); }
  for (const [t, x, y] of NAMES) { const [X, Y] = dot(x, y), n = textW(t, 2), c = F.where(x, y) && B.world(x, y) > TIDE.high ? DRAWN : B.world(x, y) > TIDE.high ? LAND : B.world(x, y) < -12 ? DEEP : SEA; P.fill(Math.round(X - n / 2) - 2, Math.round(Y - 8) - 1, n + 4, 18, c); P.text(t, X, Y - 8, INK, 2, { align: 'c' }); }
  /* the runways: their true length and direction, three times their true breadth so that they can be seen */
  for (const [, p] of list) { const k = A.KINDS[p.kind], g = S.ground(p, 0, k.W); P.poly(S.ground(p, 14, k.W + 14).map(q => dot(...q)), LIGHT); P.poly(g.map(q => dot(...q)), p.winter ? ICE : p.kind === 'strip' ? AIR : INK); }
  for (const [a, b, t] of A.FLIGHTS) label(P, a, b, t, { text: `${Math.round(S.fly(a, b))} / ${A.PLACES[b].winter ? 'ice' : Math.round(S.sail(a, b).min)}`, c: A.PLACES[b].winter ? ICE : AIR, ...SHIFT[a + ' ' + b] });
  for (const [k, p] of list) { const [X, Y] = dot(...p.at); disc(P, X + OFF[k][0], Y + OFF[k][1], p.n, p.winter ? '#cfe3ee' : p.kind === 'strip' ? '#efc3b4' : '#f0d58c'); }
  P.frame(0, 0, w, h, INK, 2); P.fill(2, MT - 2, w - 4, 2, INK); P.fill(2, MT + mh, w - 4, 2, INK);
  let y = MT + mh + 12; { const s = '5 / 39', a = textW(s, 2); P.fill(12, y - 3, a + 8, 21, LIGHT); P.frame(12, y - 3, a + 8, 21, AIR); P.text(s, 16, y, INK, 2); P.text('minutes by air / minutes by sea', a + 30, y, INK, 2); const X0 = 660, q = 1000 / K; P.fill(X0, y + 12, q, 4, INK); P.text('1 km', X0 + q / 2, y - 6, INK, 2, { align: 'c' }); } y += 26; P.text('Green: new ground. Dotted: the packet\'s way. Runways drawn wider.', 12, y, INK, 2); y += 26;
  for (const [, p] of list) { const k = A.KINDS[p.kind]; P.fill(2, y - 5, w - 4, 1, EDGE); disc(P, 24, y + 10, p.n, p.winter ? '#cfe3ee' : p.kind === 'strip' ? '#efc3b4' : '#f0d58c'); P.text(p.name.toUpperCase(), 44, y, INK, 2); P.text(`${k.name}, ${p.L || k.L} x ${k.W} m, ${p.floor}`, w - 14, y, p.winter ? ICE : AIR, 2, { align: 'r' }); P.text(p.short, 44, y + 19, INK, 2); P.text('The land: ' + p.landShort, 44, y + 37, '#5a5748', 2); y += row; }
  P.fill(2, y - 5, w - 4, 1, EDGE); P.text('None at St Peters. The airports\' size and the plane\'s speed are our guess.', 12, y + 4, INK, 2); return P; }
module.exports = { draw, K, BOX, MX, MT, dot, ground, box, INK, PAGE, LIGHT, EDGE, SEA, DEEP, LAND, DRAWN };
if (require.main === module) { const P = draw().times(2), f = path.join(__dirname, 'chart', 'world-by-air.png'); P.save(f); console.log(P.w, P.h); }
