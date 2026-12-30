'use strict';
/* painter.cjs: the hand that paints Port Harding's buildings and pieces. It came from East Point's folder; its base is nmc-outskirts-1's painter, read from its own folder and never edited there, with three things added:
     1. more colours of this place: silver shingle, grey barn boards, tarred boards, field stone, salt planks, tide-stained timber, brown mud, marsh hay, oilskin, twine. No red earth, no red stone;
     2. room for them (that painter counts its colours in one byte; this one in two);
     3. for every pixel, which surface it belongs to, so that a normal and a height can be written beside the picture.
   const A = require('./painter.cjs'); const L = A.piece('auction_hall', 1840, 720, { px: 900, py: 700 });
   Screen: 32 px a metre across, 20.57 px a metre north, 24.51 px a metre up. (px, py) is the foot of the front wall, its middle: north 0, height 0. */
const fs = require('fs'), path = require('path'), Module = require('module'), zlib = require('zlib');
const RIG = path.join(__dirname, '../../nmc-outskirts-1/lib/');
/* colours, dark to light. Each is one worn material of this shore */
const MORE = {
  cedar: ['45484a', '585b5b', '6b6d6a', '7e7f79', '908f86', '9f9d92', 'aeab9e', 'bfbbad'],      // shingle gone silver
  tarred: ['1f2022', '2a2a2b', '353433', '413e3b', '4e4a45', '5d5750'],                          // boards tarred against the wet
  plank: ['4f4840', '665d51', '7c7263', '918676', 'a39887', 'b3a896', 'c3b9a7', 'd1c8b8'],        // decks bleached by salt
  wet: ['2e2c2b', '3c3936', '4b4742', '5b564f', '6d675e', '807a70'],                              // the same planks wet
  stone: ['3d3f3d', '50524e', '64655f', '787870', '8c8b81', 'a09e92', 'b4b1a4', 'c8c5b8'], // grey field stone, laid
  block: ['474641', '5a5851', '6d6a61', '817d72', '959084', 'a9a497', 'bdb8ab', 'd0cbbf'], // squared stone, warmer and salted
  pile: ['2c2620', '3b332a', '4c4236', '5f5344', '736553', '897a66'], // timber that stands in the tide, brown
  weed: ['2b3222', '3a4329', '4b5531', '5f683b', '757c4a'],
  oil: ['7a5a12', 'a57a14', 'cf9e1c', 'e8bd34', 'f6d766'],                                         // oilskin
  twine: ['14433a', '1c5c4c', '27775f', '3f9274', '6cb093'],                                       // green net
  orange: ['7a3312', 'a64616', 'cf5d1f', 'e87a35', 'f49d5e'],                                      // orange net and floats
  brine: ['1d3f45', '28535a', '356a70', '48848a', '6aa0a3', '94bdbd'],                             // the harbour's own door colour, faded blue green
  oxide: ['431e1a', '5b2821', '74342a', '8e4436', 'a65947', 'bb7560'],                             // red oxide: the yard, bottoms, doors
  ochre: ['6b5226', '86692f', 'a3823c', 'bd9b50', 'd2b36c', 'e3ca8d'],                             // dory buff
  sage: ['3e4a3f', '51604f', '667761', '7f9078', '9aa991', 'b6c1ab'],
  plum: ['3a2a35', '4e3947', '644b5b', '7c6272', '95808d'],
  ice: ['6f93a6', '8fb0bf', 'b0cad4', 'cde0e5', 'e5f0f1', 'f6fafa'],
  board: ['43423f', '565450', '6a6761', '7e7a72', '928d83', 'a69f93', 'b9b2a5', 'ccc5b8'], // barn boards never painted, warm grey
  slime: ['1d1f1a', '292c22', '363a2b', '454a34', '565c40', '696f4e'], // black-green growth just under the high mark
  mud: ['2f281d', '3f3526', '5a4c37', '75654c', '90806a', 'ab9d86', 'bdb8a9'], // brown mud, wet at the bottom of the ramp
  hay: ['5f4f24', '7d6a33', '9a8543', 'b49e55', 'cbb76d', 'ddcd8b'], // salt hay and marsh grass, cut
  straw: ['6b5d3b', '8a7a50', 'a79667', 'c1b183', 'd8caa1', 'ebe1c2'], // stubble, staves, new baskets
  sea: ['4a544e', '5a645d', '656f67', '707a71', '7d867c', '8f968a'], // the harbour's own water over three metres and more, for water that is part of a piece
  slate: ['2f3a42', '3e4c55', '4f5f69', '64757e', '7d8d94', '9aa7ab'], // a blue-grey paint, this port's own trim
  bottle: ['15261f', '1f362b', '2b483a', '3a5c4a', '4f7460', '6e907c'], // bottle green paint, doors
  butter: ['7a6838', '98834a', 'b79f60', 'd0ba7c', 'e2d19c', 'f0e5c0'], // buttermilk paint, faded
  moss: ['33391f', '454c28', '596133', '6f7742', '878e57'], // moss on old shingles
  apple: ['4a1a16', '6d2620', '8f352a', 'ac4c36', 'c56e48', 'd8986a'], // apples only; never a wall
  withy: ['3a2d20', '503f2c', '68533a', '826a4b', '9c8461', 'b69f7c'], // cut brush and stakes
  mesh: ['1d2322', '2a3230', '39423f', '4b5551'],                                                  // tarred twine
};
const cache = {};
function load(name) { if (cache[name]) return cache[name].exports; const file = RIG + name + '.cjs', m = cache[name] = { exports: {} }; let src = fs.readFileSync(file, 'utf8');
  if (name === 'core') { const swap = (a, b) => { if (src.split(a).length !== 2) throw Error('the painter has changed under us: ' + a.slice(0, 60)); src = src.replace(a, () => b); };
    swap('this.d = new Uint8Array(w * h);', 'this.d = new Uint16Array(w * h);'); swap("  // light, for the night pictures only", '  ' + Object.entries(MORE).map(([k, v]) => `${k}: ${JSON.stringify(v)}`).join(',\n  ') + ",\n  // light, for the night pictures only");
    swap('this.d[i] = v; for (const o of this.over)', 'this.d[i] = v; if (this.of) this.of[i] = this.on; for (const o of this.over)'); }
  const req = (q) => q.startsWith('./') ? load(q.slice(2).replace('.cjs', '')) : Module.createRequire(file)(q);
  new Function('module', 'exports', 'require', '__dirname', '__filename', src)(m, m.exports, req, RIG, file); return m.exports; }
const K = load('core'), F0 = load('finish'), G0 = load('glass'), T0 = load('trim'), PR = load('props'), { PX, GY, UZ, c, rng } = K, S = G0.S;

/* ---- surfaces: a flat face with a direction (e, n, u: east, north, up) through a point. Solved for a pixel, it gives that pixel's height */
const unit = ([e, n, u]) => { const l = Math.hypot(e, n, u); return [e / l, n / l, u / l]; };
class Piece extends K.Layers {
  /* the kits' painters put a thing's cast shade on the roof below it. The game casts its own, so here none is painted */
  shadow() { return this; }
  constructor(name, w, h, o) { super(w, h); this.name = name; this.px = o.px; this.py = o.py; this.faces = [null]; this.day.of = new Uint16Array(w * h); this.day.on = 0; this.lamps = []; this.strings = []; this.doors = []; this.front(0); }
  add(n, at) { const q = unit(n); if (!(q[2] - q[1] * UZ / GY > .02)) throw Error(this.name + ': a face turned away from the player'); const key = q.map(v => v.toFixed(3)).join() + '|' + at.map(v => v.toFixed(2)).join(); const f = this.faces.findIndex(b => b && b.key === key); if (f > 0) return f; this.faces.push({ n: q, at, key }); return this.faces.length - 1; }
  /* what is painted next lies on: an upright wall `north` metres behind the front; a floor or flat roof at a height; a slope rising from its eave */
  front(north = 0) { this.day.on = this.add([0, -1, 0], [0, north, 0]); return this; }
  flat(z) { this.day.on = this.add([0, 0, 1], [0, 0, z]); return this; }
  slope(north, z, rise) { this.day.on = this.add([0, -rise, 1], [0, north, z]); return this; }          // facing south, rise metres up per metre north (negative: the far slope)
  side(x, z, rise) { this.day.on = this.add([-rise, 0, 1], [x, 0, z]); return this; }                    // facing west when rise is positive (climbing east), east when negative
  face(n, at) { this.day.on = this.add(n, at); return this; }
  hold2(fn) { const was = this.day.on; fn(); this.day.on = was; return this; }
  /* metres to pixels: x east of the pivot, north of the front, height */
  at(x, north = 0, z = 0) { return [Math.round(this.px + x * PX), Math.round(this.py - north * GY - z * UZ)]; }
  heightAt(x, y) { const f = this.faces[this.day.of[y * this.w + x]]; if (!f) return 0; const [e, n, u] = f.n, [X0, N0, Z0] = f.at, q = this.py - y - .5, X = (x + .5 - this.px) / PX; return (u * Z0 + n * N0 - n * q / GY - e * (X - X0)) / (u - n * UZ / GY); }
  normals() { const o = Buffer.alloc(this.w * this.h * 4), s = GY / PX, k = UZ / PX; for (let i = 0; i < this.day.d.length; i++) { const a = i * 4; if (!this.day.d[i]) { o[a] = 128; o[a + 1] = 128; o[a + 2] = 255; o[a + 3] = 0; continue; } const f = this.faces[this.day.of[i]] || this.faces[1], [e, n, u] = f.n; o[a] = Math.round((e * .5 + .5) * 255); o[a + 1] = Math.round(((n * s + u * k) * .5 + .5) * 255); o[a + 2] = Math.round(((-n * k + u * s) * .5 + .5) * 255); o[a + 3] = 255; } return o; }
  heights() { const o = Buffer.alloc(this.w * this.h * 4); for (let y = 0; y < this.h; y++) for (let x = 0; x < this.w; x++) { const i = y * this.w + x; if (!this.day.d[i]) continue; const v = Math.max(0, Math.min(65535, Math.round((this.heightAt(x, y) + 10) * 1000))); o[i * 4] = v >> 8; o[i * 4 + 1] = v & 255; o[i * 4 + 3] = 255; } return o; }
  lamp(id, px, o) { this.lamps.push(Object.assign({ id, px: px.map(Math.round), type: 'incandescent', heightM: 3 }, o)); return this; } }

/* things that stand up from what is under them take an upright face at their foot, so a flue on a roof is not lit like the roof */
const UPRIGHT = (x, y, L) => { const X = Math.max(0, Math.min(L.w - 1, Math.round(x))), Y = Math.max(0, Math.min(L.h - 1, Math.round(y))), z = L.day.d[Y * L.w + X] ? L.heightAt(X, Y) : 0; return (L.py - y - z * UZ) / GY; };
const stand = (fn, ix = 1, iy = 2) => (...a) => { const L = a[0]; if (!(L instanceof Piece)) return fn(...a); const was = L.day.on, n = UPRIGHT(a[ix], a[iy], L); L.day.on = L.add([0, -1, 0], [0, n, 0]); const r = fn(...a); L.day.on = was; return r; };
const F = Object.assign({}, F0), T = Object.assign({}, T0), G = Object.assign({}, G0), P = {};
for (const k of ['curb', 'fanUnit', 'stack', 'ridgeVent', 'hatch', 'pipe']) F[k] = stand(F0[k]); { const g = F0.gooseneck; F.gooseneck = (L, x, y, ...o) => { const p = g(L, x, y, ...o); L.night.rect(p[0] - 4, p[1] - 1, 8, 2, c('warm', 6)); return p; }; } T.bollard = stand(T0.bollard); T.notice = (L, x, y, w, h, ...o) => { T0.notice(L, x, y, w, h, ...o); L.night.rect(x, y, w, h, 0); };   // paper does not shine
 for (const k of Object.keys(PR.P)) P[k] = k === 'shade' ? PR.P[k] : stand(PR.P[k]);

/* ---- out: a cell the scenes read, and the files the game side takes */
const rgbaOf = (cv) => cv.ink() ? cv.rgba() : null;
function cell(L, extra) { L.finish(); return Object.assign({ name: L.name, w: L.w, h: L.h, px: L.px, py: L.py, day: L.day.rgba(), snow: rgbaOf(L.snow), night: rgbaOf(L.night), sign: rgbaOf(L.sign), fest: rgbaOf(L.fest), festNight: rgbaOf(L.festNight), normal: L.normals(), height: L.heights(), floor: L.floor ? rgbaOf(L.floor) : null, lamps: L.lamps, strings: L.strings, doors: L.doors }, L.info || {}, extra || {}); }
const piece = (name, w, h, o) => new Piece(name, w, h, o);
/* a stage for things that stand on the ground: px, py the middle of the front edge */
function stage(name, w, h, o) { const L = piece(name, w, h, Object.assign({ px: Math.round(w / 2), py: h - 12 }, o)); L.floor = new K.Canvas(w, h); return L; }
module.exports = { K, F, G, T, P, S, PX, GY, UZ, c, rng, Piece, piece, stage, cell, lobe: K.lobe, wander: K.wander, text: K.text, textWidth: K.textWidth, png: K.png, unpng: K.unpng, RAMPS: K.RAMPS };
