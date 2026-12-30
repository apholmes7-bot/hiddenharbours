'use strict';
/* node card/card.cjs   the card with the two range boards, for the screen while a boat is on the outer leg of the way in: what is seen in a hand glass from the wheel, for the boards themselves are further off than the screen reaches.
   Three layers, 124 x 124, true size, all with the same corner: the view in its brass ring; the back mark, which the game moves sideways by whole pixels; the front mark, which stays. Drawn as seen from the water, not in the game's camera.
   HOW FAR: 1.2 pixels for every metre the boat is east (right) or west (left) of the channel's line, never more than 24. On the line the red runs unbroken from the back board through the front one. Five metres off, the two stripes stand
   a whole stripe apart. At the stakes, nineteen metres off, the boards stand clear of one another. Boards apart to the right: steer left, toward the front one. */
const fs = require('fs'), path = require('path'), A = require('../lib/painter.cjs'), png = require('../lib/png.cjs'), { K, c } = A, N = 124, MID = 61.5, IN = 56, OUT = 62.2, PER = 1.2, FAR = 24;
const rgb = (n, s) => { const v = K.RGB[c(n, s)]; return Array.isArray(v) ? v : typeof v === 'string' ? [1, 3, 5].map(i => parseInt(v.slice(i, i + 2), 16)) : v.length ? [...v].slice(0, 3) : [v >> 16 & 255, v >> 8 & 255, v & 255]; };
class Pic { constructor() { this.w = this.h = N; this.px = Buffer.alloc(N * N * 4); }
  set(x, y, q) { x = Math.round(x); y = Math.round(y); if (x < 0 || y < 0 || x >= N || y >= N) return; const i = (y * N + x) * 4; this.px[i] = q[0]; this.px[i + 1] = q[1]; this.px[i + 2] = q[2]; this.px[i + 3] = 255; }
  rect(x, y, w, h, q) { for (let j = 0; j < h; j++) for (let i = 0; i < w; i++) this.set(x + i, y + j, q); }
  /* a leaning timber, t wide, from (x0, y0) down to (x1, y1) */
  leg(x0, y0, x1, y1, t, f) { for (let y = y0; y <= y1; y++) { const x = Math.round(x0 + (x1 - x0) * (y - y0) / (y1 - y0)); for (let i = 0; i < t; i++) this.set(x + i, y, f(y, i)); } }
  over(b, dx = 0) { for (let y = 0; y < N; y++) for (let x = 0; x < N; x++) { const X = x - dx, i = (y * N + X) * 4; if (X >= 0 && X < N && b.px[i + 3] && Math.hypot(x - MID, y - MID) < IN) this.set(x, y, [b.px[i], b.px[i + 1], b.px[i + 2]]); } return this; }
  copy() { const p = new Pic(); this.px.copy(p.px); return p; } }
const wave = (x, a, b, s) => Math.sin(x / a + s) * b + Math.sin(x / (a * .43) + s * 2.1) * b * .45;
/* ---- the view: hillside, the long wharf, the lagoon, the water before the boat. Quiet, and nowhere red or white behind the boards */
const LOOK = { day: { sky: [[186, 208, 210], [170, 197, 204]], hill: [[132, 150, 98], [112, 134, 88], [90, 114, 82]], foot: [104, 98, 74], sand: [208, 190, 146], deck: [150, 138, 120], face: [98, 88, 78], pile: [74, 66, 60], gap: [52, 52, 54], shoal: [150, 184, 170], mid: [104, 152, 150], sea: [70, 122, 134], deep: [58, 106, 122], chop: [120, 164, 166] },
  winter: { sky: [[198, 206, 210], [184, 196, 204]], hill: [[226, 232, 232], [208, 217, 222], [186, 199, 210]], foot: [150, 148, 144], sand: [216, 220, 220], deck: [222, 228, 230], face: [98, 88, 78], pile: [74, 66, 60], gap: [52, 52, 54], shoal: [150, 172, 172], mid: [110, 142, 150], sea: [76, 112, 128], deep: [62, 98, 116], chop: [128, 158, 166] } };
const dark = (q) => [q[0] * .30, q[1] * .36, q[2] * .52].map(Math.round);
function ring(p) { for (let y = 0; y < N; y++) for (let x = 0; x < N; x++) { const dx = x - MID, dy = y - MID, r = Math.hypot(dx, dy); if (r >= OUT) continue; if (r < IN) continue; const l = (-dx * .7 - dy * .72) / r; /* the light from the upper left: flat steps round the brass */ const s = l > .62 ? 5 : l > .1 ? 4 : l > -.55 ? 3 : 2; p.set(x, y, r < IN + 1.2 ? rgb('char', 1) : r < IN + 2.4 ? rgb('ochre', Math.max(1, 5 - s)) : r > OUT - 1.3 ? rgb('ochre', Math.max(0, s - 2)) : rgb('ochre', s)); } return p; }
function view(o, night) { const p = new Pic(), q = (v) => night ? dark(v) : v, L = LOOK[o];
  for (let y = 0; y < N; y++) for (let x = 0; x < N; x++) { if (Math.hypot(x - MID, y - MID) >= IN) continue; const crown = 14 + Math.pow((x - 48) / 62, 2) * 26 + wave(x, 11, .7, 2), side = x + wave(y, 9, 4, 1) + (y - 40) * .22; let v;
    if (y < crown) v = L.sky[y < 16 + wave(x, 17, 1, 0) ? 1 : 0];
    else if (y < 60) v = y > 54 + wave(x, 8, 1.8, 4) ? L.foot : L.hill[side < 42 ? 0 : side < 84 ? 1 : 2];
    else if (y < 64) v = L.sand; else if (y < 67) v = L.deck;
    else if (y < 77) v = (x + 3) % 10 < 3 ? L.pile : y < 70 ? L.face : L.gap;
    else if (y < 84 + wave(x, 15, 1.4, 1)) v = L.shoal; else if (y < 92 + wave(x, 19, 1.8, 3)) v = L.mid; else if (y < 104 + wave(x, 23, 1.6, 5)) v = L.sea; else v = L.deep;
    p.set(x, y, q(v)); }
  /* a swell or two, long and level */ for (const [x, y, w] of [[22, 97, 13], [84, 96, 16], [40, 108, 11], [70, 111, 18], [96, 88, 9], [14, 88, 10]]) for (let i = 0; i < w; i++) if (Math.hypot(x + i - MID, y - MID) < IN - 1) p.set(x + i, y, q(L.chop));
  /* one house on either hand, out of the boards' way: by them a player knows the hill */ const house = (x, y, wall, roof) => { p.rect(x, y, 10, 7, q(wall)); for (let j = 0; j < 4; j++) p.rect(x - 1 + j, y - 1 - j, 12 - 2 * j, 1, q(o === 'winter' ? [232, 236, 236] : roof)); p.rect(x + 4, y + 3, 2, 4, q([96, 58, 44])); for (const k of [1, 7]) p.rect(x + k, y + 2, 2, 2, night ? rgb('warm', 5) : [66, 84, 92]); };
  house(13, 45, rgb('htur', 4), [86, 88, 90]); house(100, 48, rgb('hyel', 4), [78, 80, 84]); return ring(p); }
/* ---- the marks. x: the middle; the board b wide from y0 to y1, legs from the head down to the foot */
const X0 = 62;
function board(p, y0, y1, dim) { const w = 20, x = X0 - w / 2; for (let y = y0; y < y1; y++) for (let i = 0; i < w; i++) { const j = Math.floor((y - y0) / 4), seam = (y - y0) % 4 === 3 && y < y1 - 1, red = i >= 7 && i < 13; let v = red ? rgb('hred', seam ? 3 : 4) : rgb('hwht', seam ? 3 : i === 0 || y === y0 ? 6 : i > 17 ? 4 : 5); if (!red && j === 2 && i > 13 && !seam) v = rgb('hwht', 6); p.set(x + i, y, dim(v, y - y0)); } }
function mark(back, night) { const p = new Pic(), dim = (v, d) => !night ? v : d < 7 ? [v[0] * .86, v[1] * .74, v[2] * .56].map(Math.round) : d < 14 ? [v[0] * .6, v[1] * .54, v[2] * .5].map(Math.round) : [v[0] * .42, v[1] * .42, v[2] * .5].map(Math.round), low = (v) => night ? dark(v) : v;
  const foot = back ? 98 : 102, head = back ? 22 : 56, s0 = back ? 6 : 6, s1 = back ? 16 : 14, wood = (y, i) => low(y > foot - 7 ? rgb('weed', i ? 1 : 2) : y > foot - 14 ? rgb('wet', i ? 2 : 3) : rgb('cedar', i > 1 ? 2 : i ? 3 : 4));
  p.leg(X0 - 1, head + 4, X0 - 1, foot - 3, 3, (y, i) => low(y > foot - 9 ? rgb('weed', 1) : rgb('cedar', 1))); p.leg(X0 - s0 - 1, head, X0 - s1 - 1, foot, 3, wood); p.leg(X0 + s0 - 2, head, X0 + s1 - 2, foot, 3, wood);
  const beam = back ? [72, 84] : [87]; for (const y of beam) { const w = Math.round(s0 + (s1 - s0) * (y - head) / (foot - head)) + 2; p.rect(X0 - w, y, 2 * w, 2, low(rgb('cedar', 3))); }
  /* the back mark's red runs on down its timber, to meet the front board's */ if (back) p.rect(X0 - 3, 52, 6, 27, low(rgb('hred', 4)));
  if (back) board(p, 26, 52, dim); else board(p, 60, 79, dim);
  /* the lamp under its hood */ const y = back ? 19 : 53; p.rect(X0 - 3, y, 6, 2, low(rgb('char', 4))); p.rect(X0 - 2, y + 2, 4, 4, night ? rgb('warm', 6) : rgb('char', 2)); if (!night) p.rect(X0 - 1, y + 3, 2, 2, rgb('glass', 6)); else { p.rect(X0 - 3, y + 3, 1, 2, rgb('warm', 4)); p.rect(X0 + 2, y + 3, 1, 2, rgb('warm', 4)); } p.rect(X0 - 4, y + 6, 8, 1, night ? rgb('warm', 4) : rgb('char', 3));
  /* where it stands in the water */ if (!night) for (const e of [-s1, s1]) p.rect(X0 + e - 3, foot, 6, 1, LOOK.day.chop); return p; }
function fog() { const p = new Pic(); for (let y = 0; y < N; y++) for (let x = 0; x < N; x++) if (Math.hypot(x - MID, y - MID) < IN) p.set(x, y, y < 70 + wave(x, 21, 2, 1) ? [196, 202, 200] : y < 96 + wave(x, 17, 2, 3) ? [182, 191, 190] : [160, 175, 177]); return ring(p); }
const shift = (east) => Math.max(-FAR, Math.min(FAR, Math.round(east * PER)));
/* the whole card as the player sees it. east: how many metres the boat is right of the line; look: day, winter, night, fog */
const show = (east, look = 'day') => { const L = layers(); if (look === 'fog') return L.view_fog; const m = /night/.test(look) ? 'night' : 'day'; return L['view_' + look].copy().over(L['back_' + m], shift(east)).over(L['front_' + m]); };
let made; const layers = () => made || (made = { view_day: view('day'), view_winter: view('winter'), view_night: view('day', true), view_winter_night: view('winter', true), view_fog: fog(), back_day: mark(true), back_night: mark(true, true), front_day: mark(false), front_night: mark(false, true) });
/* what the game needs to know, in one file */
const facts = () => ({ schema: 'martin-islands/range-card@1', note: 'the card with the two range boards. Lay view, back, front one on the other, corner on corner; move back sideways by the rule; keep what is outside the glass hidden', size: [N, N], glass: { middle: [MID, MID], radius: IN }, where: { screen: 'top, middle', from: { y: [-470, -168] }, line: 'channelX of the bar as it lies now, in lists/placements.json under bar; the first version has bar.mis_a, 40', off: 'more than 60 m from the line' },
  rule: { pixelsPerMetre: PER, most: FAR, how: 'round((boat x - channelX) * pixelsPerMetre), no more than most to either hand; above 0 the back mark goes right', onTheLine: 'the red runs unbroken', oneStripe: 'five metres', boardsClear: 'at the stakes, nineteen metres' }, layers: Object.fromEntries(['day', 'winter', 'night', 'winter_night'].map(k => [k, { view: `view_${k}.png`, back: `back_${/night/.test(k) ? 'night' : 'day'}.png`, front: `front_${/night/.test(k) ? 'night' : 'day'}.png` }]).concat([['fog', { view: 'view_fog.png' }]])), examples: { 'example_in_line.png': 0, 'example_apart_right.png': 12, 'example_apart_left.png': -12, 'example_night.png': 0 } });
const files = () => Object.assign(Object.fromEntries(Object.entries(layers()).map(([k, p]) => [k + '.png', p])), { 'example_in_line.png': show(0), 'example_apart_right.png': show(12), 'example_apart_left.png': show(-12), 'example_night.png': show(0, 'night') });
const coded = (p) => png.rgba(N, N, p.px, { level: 9 });
module.exports = { show, shift, layers, files, facts, coded, N, IN, MID, PER, FAR, X0 };
if (require.main === module) { const l = files(); for (const f in l) fs.writeFileSync(path.join(__dirname, f), coded(l[f])); fs.writeFileSync(path.join(__dirname, 'card.json'), JSON.stringify(facts(), null, 1) + '\n'); console.log(Object.keys(l).length + ' pictures, card.json'); }
