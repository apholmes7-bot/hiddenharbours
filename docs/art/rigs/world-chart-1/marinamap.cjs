'use strict';
/* marinamap.cjs: the world plan with the marinas, the guest moorings and the large yachts' anchorages on it, and under it the four rounds of a season. Made for a phone: 800 dots wide, doubled. Not on the player's chart.
   node marinamap.cjs         writes chart/world-of-marinas.png */
const path = require('path'), { Sheet, textW } = require('./lib/sheet.cjs'), F = require('./lib/frame.cjs'), A = require('./airmap.cjs'), M = require('./marinas.cjs'), Q = require('./lib/cruise.cjs'), H = require('./lib/water.cjs'), { TIDE } = require('./world.cjs');
const { K, BOX, MX, MT, dot, ground, box, INK, PAGE, LIGHT, EDGE, SEA, DEEP, LAND, DRAWN } = A, GOLD = '#f0c651', GREEN = '#9cc77f', BLUE = '#a9cfe6', ROAD = '#a3342c', WAY = '#47707f', GREY = '#5a5748';
const COL = p => p.kind === 'quay' ? GOLD : p.kind === 'small' ? GREEN : BLUE, list = Object.entries(M.PLACES), rooms = Object.entries(M.ROADS);
/* where a number or a letter stands, off its place: dots right and down. The city, Cumberland and the bight lie close together */
const OFF = { CTY: [6, -20], CUM: [-14, -14], HBM: [2, -17], EPT: [18, 3], NSC: [15, 10], KNG: [-19, 1], SAN: [16, 0], OUT: [17, -2], RIV: [-16, -8], RIP: [-14, 6], GTD: [-18, 0], SSH: [18, -3] };
const TAG = { home: [21, 8], bowl: [15, 3], bay: [-4, 15], gov: [17, 5], cove: [-13, 5], timber: [17, 5], hay: [15, -3], bar: [-18, 0], gap: [14, 10], head: [-12, 10] };
const NAMES = [['ST PETERS', 700, -300], ['KINGSBRIDGE', -3640, -920], ['PORT HARDING', -3420, -2130], ['NEW', 4990, -600], ['SCOTLAND', 4990, -820], ['MARTIN ISLANDS', 2830, 2480], ['HOLLETT\'S', 5000, 2850], ['HARBOUR', 5000, 2640], ['FINNIGAN\'S LANDING', 900, 1330], ['EAST POINT', 2380, -560], ['PORT ST. AUBIN', -3480, 420], ['CUMBERLAND', -800, 560], ['TIMBER BAY', -2550, -650], ['BURNT POINT SHORE', 1330, -2100]];
/* the minutes on a way: where along it, and how far off */
const AT = { 'CUM CTY': [.5, 0, 0, 1], 'CTY HBM': [.55, 0, 17], 'HBM EPT': [.6, -34, -2], 'EPT NSC': [.5, 0, 0], 'EPT SAN': [.55, 0, 0], 'SAN OUT': [.5, 22, 4], 'SAN NSC': [.55, 0, 0], 'CUM KNG': [.55, 0, 0], 'KNG RIV': [.5, -34, 0], 'KNG GTD': [.6, 0, 0], 'CUM RIP': [.62, 0, 0], 'RIP GTD': [.55, 0, 0], 'EPT SSH': [.8, 0, 0] };
function tag(P, X, Y, s, c) { const w = textW(s, 2); P.fill(X - w / 2 - 4, Y - 11, w + 8, 21, c); P.frame(Math.round(X - w / 2) - 4, Math.round(Y) - 11, Math.round(w) + 8, 21, INK); P.text(s, X, Y - 8, INK, 2, { align: 'c' }); }
function disc(P, X, Y, n, c) { P.disc(X, Y, 11, c); P.ring(Math.round(X), Math.round(Y), 11, INK); P.text(n, X, Y - 7, INK, 2, { align: 'c' }); }
/* the four rounds, each on a small plan of its own */
/* the ground is each artist's own where one has drawn it, so that every ring lies on the water that was measured */
const high = (x, y) => H.height(x, y);
const HOME = { x0: -260, x1: 3740, y0: -1000, y1: 1000 }, SMALL = 388, HUE = { weekend: '#a3342c', couple: '#8a4a86', charter: '#a3342c', yacht: '#8a4a86' }, WORLD = { x0: -4100, x1: 5500, y0: -2260, y1: 2540 };
const SAY = { weekend: ['THE WEEKEND SAILOR', 'four short trips'], couple: ['THE RETIRED COUPLE', 'one slow round'], charter: ['THE CHARTER BOAT', 'the same week, four times'], yacht: ['THE LARGE YACHT', 'one long round'] };
function mini(P, X, Y, r) { const near = r.id === 'weekend' || r.id === 'charter', b = near ? HOME : WORLD, k = (b.x1 - b.x0) / SMALL, h = Math.round((b.y1 - b.y0) / k), at = p => [X + (p[0] - b.x0) / k, Y + (b.y1 - p[1]) / k], q = Q.round(r), seen = new Set();
  for (let j = 0; j < h; j++) for (let i = 0; i < SMALL; i++) { const x = b.x0 + (i + .5) * k, y = b.y1 - (j + .5) * k, z = high(x, y); P.dot(X + i, Y + j, z > TIDE.high ? DRAWN : z > -12 ? SEA : DEEP); }
  for (const t of q.trips) for (const l of t.legs) { const L = l.line.map(at); P.way(L, LIGHT, { w: 5 }); P.way(L, HUE[r.id], { w: 3 }); }
  for (const t of q.trips) for (const l of t.legs) for (const e of [l.from, l.to]) { const id = e.place || e.road || e.name; if (seen.has(id)) continue; seen.add(id); const [x, y] = at(e.at); if (e.place) disc(P, x, y, M.PLACES[e.place].n, COL(M.PLACES[e.place])); else if (e.road) tag(P, x, y, M.ROADS[e.road].n, LIGHT); else { P.disc(x, y, 5, HUE[r.id]); P.disc(x, y, 2, LIGHT); } }
  P.frame(X, Y, SMALL, h, INK); return h; }
function draw() { const w = 800, mw = Math.round((BOX.x1 - BOX.x0) / K), mh = Math.round((BOX.y1 - BOX.y0) / K), row = 43, hs = Math.round(SMALL / 2), h = MT + mh + 74 + list.length * row + 34 + rooms.length * 22 + 40 + 2 * (hs + 54) + 8, P = new Sheet(w, h, PAGE);
  P.text('MARINAS: A PROPOSAL', 12, 10, INK, 3); P.text('Where people cruise, and where large yachts can lie.', 12, 38, INK, 2);
  ground(P, mw, mh, high); for (const r of F.list) { const q = box(r.rect); P.frame(...q, EDGE); }
  const links = Q.LINKS.map(Q.link); for (const l of links) { const m = F.long(l.line), n = Math.round(m / K / 9); for (let i = 0; i < n; i++) P.line(...dot(...F.along(l.line, m * i / n)), ...dot(...F.along(l.line, m * (i + .55) / n)), WAY, { w: 2 }); }
  for (const [t, x, y] of NAMES) { const [X, Y] = dot(x, y), n = textW(t, 2), c = high(x, y) > TIDE.high ? (F.where(x, y) ? DRAWN : LAND) : high(x, y) < -12 ? DEEP : SEA; P.fill(Math.round(X - n / 2) - 2, Math.round(Y - 8) - 1, n + 4, 18, c); P.text(t, X, Y - 8, INK, 2, { align: 'c' }); }
  for (const [k, r] of rooms) { const [X, Y] = dot(...r.at), n = Math.max(4, Math.round((r.moored || Q.swing(r.at, M.BOATS[r.takes].L)) / K)); P.ring(Math.round(X), Math.round(Y), n, ROAD); P.ring(Math.round(X), Math.round(Y), n - 1, ROAD); P.disc(X, Y, 1, ROAD); }
  for (const l of links) { const [t, dx, dy] = AT[l.a + ' ' + l.b], m = F.long(l.line), [X, Y] = dot(...F.along(l.line, m * t)), s = `${Math.round(Q.min(l.m, M.TRIP.slow))} / ${Math.max(1, Math.round(Q.min(l.m, M.TRIP.fast)))}`, n = textW(s, 2), x = Math.round(X - n / 2 + dx), y = Math.round(Y - 8 + dy); P.fill(x - 4, y - 3, n + 8, 21, LIGHT); P.frame(x - 4, y - 3, n + 8, 21, WAY); P.text(s, x, y, INK, 2); }
  for (const [k, r] of rooms) { const [X, Y] = dot(...r.at); tag(P, X + TAG[k][0], Y + TAG[k][1], r.n, LIGHT); }
  for (const [k, p] of list) { const [X, Y] = dot(...p.at); P.disc(X, Y, 3, INK); disc(P, X + OFF[k][0], Y + OFF[k][1], p.n, COL(p)); }
  P.frame(0, 0, w, h, INK, 2); P.fill(2, MT - 2, w - 4, 2, INK); P.fill(2, MT + mh, w - 4, 2, INK);
  let y = MT + mh + 14; { let x = 12; for (const [c, s] of [[GOLD, 'yacht quay and marina'], [GREEN, 'small marina'], [BLUE, 'guest moorings only']]) { P.disc(x + 8, y + 7, 8, c); P.ring(x + 8, y + 7, 8, INK); P.text(s, x + 24, y, INK, 2); x += 24 + textW(s, 2) + 26; } } y += 26;
  { const s = '19 / 6', a = textW(s, 2); P.fill(12, y - 3, a + 8, 21, LIGHT); P.frame(12, y - 3, a + 8, 21, WAY); P.text(s, 16, y, INK, 2); P.text('minutes at 6 knots / at 20 knots', a + 30, y, INK, 2); const X0 = 660, q = 1000 / K; P.fill(X0, y + 12, q, 4, INK); P.text('1 km', X0 + q / 2, y - 6, INK, 2, { align: 'c' }); } y += 34;
  for (const [, p] of list) { P.fill(2, y - 5, w - 4, 1, EDGE); disc(P, 24, y + 15, p.n, COL(p)); P.text(p.name.toUpperCase(), 44, y, INK, 2); P.text(p.short, 44, y + 19, GREY, 2); y += row; }
  P.fill(2, y - 5, w - 4, 2, INK); y += 6; P.text('Red rings: at anchor. The ring is the room the boat swings in.', 12, y, INK, 2); y += 28;
  for (const [, r] of rooms) { const b = M.BOATS[r.takes]; tag(P, 24, y + 7, r.n, LIGHT); P.text(r.name[0].toUpperCase() + r.name.slice(1), 44, y, INK, 2); P.text(b.L < 13 ? 'small boats' : `to ${Math.round(b.L)} m`, w - 14, y, ROAD, 2, { align: 'r' }); y += 22; }
  P.fill(2, y + 1, w - 4, 2, INK); y += 12; P.text('FOUR ROUNDS OVER A SEASON', 12, y, INK, 2); y += 28;
  M.ROUNDS.forEach((r, i) => { const X = i % 2 ? w - 8 - SMALL : 8, Y = y + (i >> 1) * (hs + 54); mini(P, X, Y, r); P.text(SAY[r.id][0], X + 2, Y + hs + 6, INK, 2); P.text(SAY[r.id][1], X + 2, Y + hs + 25, GREY, 2); }); return P; }
module.exports = { draw };
if (require.main === module) { const P = draw().times(2), f = path.join(__dirname, 'chart', 'world-of-marinas.png'); P.save(f); console.log(P.w, P.h); }
