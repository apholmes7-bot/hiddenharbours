'use strict';
/* painter.cjs: the hand that paints Kingsbridge's buildings, trains and pieces. It is nmc-outskirts-1's painter, read from its own folder and never edited there, with three things added:
     1. more colours of this place: pale poured concrete, buff and cream brick, grey corrugated iron, creosoted timber, wheat, coal, steam;
     2. room for them (that painter counts its colours in one byte; this one in two);
     3. for every pixel, which surface it belongs to, so that a normal and a height can be written beside the picture.
   const A = require('./painter.cjs'); const L = A.piece('auction_hall', 1840, 720, { px: 900, py: 700 });
   Screen: 32 px a metre across, 20.57 px a metre north, 24.51 px a metre up. (px, py) is the foot of the front wall, its middle: north 0, height 0. */
const fs = require('fs'), path = require('path'), Module = require('module'), zlib = require('zlib');
const RIG = path.join(__dirname, '../../nmc-outskirts-1/lib/');
/* colours, dark to light. Each is one worn material of this town. No brick anywhere: what is built is grey stone, lime and board */
const MORE = {
  /* roofs: tin laid new and gone soft silver, and the same metal old */
  tin: ['4f5a61', '626e75', '76838a', '8a979d', '9daaae', 'b0bbbd', 'c2cbcb', 'd6dcd9'],
  tinold: ['4a4f52', '5d6365', '707676', '838886', '969a96', 'a9aca6', 'bcbeb6'],
  /* walls: the grey bedded stone of the hill as it comes, the same cut square, and lime wash over it */
  stone: ['3f4447', '51575a', '64696b', '777c7c', '8a8e8d', '9d9f9c', 'b0b1ab', 'c4c4bb'],
  block: ['43484b', '565b5e', '6a6f70', '7e8382', '929693', 'a6a8a3', 'b9bab3', 'cccbc2'],
  lime: ['85867f', '9d9d94', 'b4b3a8', 'c9c8bb', 'dbd9cc', 'e9e6d9', 'f3f0e5'],
  render: ['8a7a55', 'a3905f', 'bba66f', 'cfba83', 'dfcd9c', 'ebdcb5'],                          // the yellow house's wash
  /* wood: silver boards, tarred boards, decks, new sawn deals, squared timber, bark */
  cedar: ['45484a', '585b5b', '6b6d6a', '7e7f79', '908f86', '9f9d92', 'aeab9e', 'bfbbad'],
  tarred: ['1f2022', '2a2a2b', '353433', '413e3b', '4e4a45', '5d5750'],
  plank: ['4f4840', '665d51', '7c7263', '918676', 'a39887', 'b3a896', 'c3b9a7', 'd1c8b8'],
  wet: ['2e2c2b', '3c3936', '4b4742', '5b564f', '6d675e', '807a70'],
  deal: ['77552e', '966e3d', 'b48a51', 'cba468', 'dcbb82', 'ead0a0', 'f3e1bf'],
  baulk: ['473a2f', '5e4e3f', '756350', '8c7862', 'a28e76', 'b7a48c', 'cab9a3'],
  bark: ['2b2420', '3b322b', '4d4238', '605346', '746656', '897a68'],
  birch: ['4a4a47', '8b8a82', 'b5b3a9', 'd3d0c5', 'e8e5da'],
  weed: ['2b3222', '3a4329', '4b5531', '5f683b', '757c4a'],
  moss: ['2f3a26', '3d4a2f', '4e5d3a', '617147', '768658'],
  /* paint and cloth */
  oil: ['7a5a12', 'a57a14', 'cf9e1c', 'e8bd34', 'f6d766'],
  twine: ['14433a', '1c5c4c', '27775f', '3f9274', '6cb093'],
  oxide: ['431e1a', '5b2821', '74342a', '8e4436', 'a65947', 'bb7560'],
  ochre: ['6b5226', '86692f', 'a3823c', 'bd9b50', 'd2b36c', 'e3ca8d'],
  sage: ['3e4a3f', '51604f', '667761', '7f9078', '9aa991', 'b6c1ab'],
  plum: ['3a2a35', '4e3947', '644b5b', '7c6272', '95808d'],
  duck: ['1f3a40', '2b4d54', '3a636a', '4e7b81', '6b969a', '93b4b5'],                             // the blue of shutters and carts
  bread: ['6b3d1c', '8f5626', 'b47434', 'd09349', 'e4b56f', 'f1d49d'],
  syrup: ['3d1a0c', '5f2a10', '8a4316', 'b5641f', 'd68b35'],
  copper: ['4c2616', '733a1f', '9c5630', 'bf7544', 'd99a66'],
  maple: ['4d1f17', '712a1b', '993a1f', 'bd5226', 'd87632', 'e89f4c'],                            // leaves in October
  ice: ['6f93a6', '8fb0bf', 'b0cad4', 'cde0e5', 'e5f0f1', 'f6fafa'],
  /* Kingsbridge: concrete poured pale and gone soft with weather; buff brick and cream; corrugated iron, blue grey when it is sound and brown where it is not; riveted steel; grain; coal; engines */
  pale: ['6d6c64', '858379', '9d9a8e', 'b3b0a2', 'c6c3b4', 'd6d3c4', 'e3e0d2', 'efede1'],
  buff: ['5f4c33', '7a6342', '947a52', 'ab9064', 'bfa478', 'd1b88e', 'e0cba6'],
  creamb: ['77705c', '918a73', 'aaa38a', 'c0b99f', 'd2ccb3', 'e1dcc6', 'eeead8'],
  iron: ['3c4448', '4d565b', '606a6f', '747e82', '889294', '9ca5a5', 'afb6b4', 'c2c7c3'],
  ironold: ['41342c', '574439', '6e5748', '856b59', '9b816d', 'b09784'],
  steel: ['1f2628', '2c3537', '3b4648', '4c585a', '5f6c6d', '758282', '8e9a98'],
  loco: ['101315', '191d1f', '24292b', '31373a', '42494b', '575f60', '727a79', '939a97'],
  brass: ['5a4116', '80601f', 'a9832d', 'cda747', 'e8cb78'],
  wheat: ['6e5120', '8f6c2a', 'b08a38', 'cba64d', 'dfc06e', 'edd798'],
  coal: ['0e1011', '17191b', '212426', '2e3134', '3f4346', '555a5c'],
  steam: ['a9b4b8', 'c0c9cb', 'd5dbda', 'e6eae7', 'f4f6f2'],
  mesh: ['1d2322', '2a3230', '39423f', '4b5551'],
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
/* a fire people work at. fn paints it, day and night; the day picture keeps what was there before, a cold hearth, and the fire by day goes to a layer of its own, which lies over the day only in its hours */
const burn = (L, fn) => { const d = L.day, was = d.d.slice(), of = d.of.slice(); fn(); L.burnt = L.burnt || new Map(); for (let i = 0; i < was.length; i++) if (d.d[i] !== was[i]) { const q = L.burnt.get(i); L.burnt.set(i, [q ? q[0] : was[i], q ? q[1] : of[i], d.d[i]]); } };
const quench = (L) => { const v = new K.Canvas(L.w, L.h), d = L.day; v.d = new Uint16Array(L.w * L.h); for (const [i, [was, of, hot]] of L.burnt || []) if (d.d[i] && K.RAMP_OF[d.d[i]] === K.RAMP_OF[hot]) { v.d[i] = d.d[i]; d.d[i] = was; d.of[i] = of; } L.burnt = null; v.clean(1, null); return v; };
function cell(L, extra) { L.finish(); const fire = quench(L); return Object.assign({ name: L.name, w: L.w, h: L.h, px: L.px, py: L.py, day: L.day.rgba(), snow: rgbaOf(L.snow), night: rgbaOf(L.night), sign: rgbaOf(L.sign), fest: rgbaOf(L.fest), festNight: rgbaOf(L.festNight), normal: L.normals(), height: L.heights(), floor: L.floor ? rgbaOf(L.floor) : null, lamps: L.lamps, strings: L.strings, doors: L.doors }, L.info || {}, extra || {}, { fire: rgbaOf(fire) }); }
const piece = (name, w, h, o) => new Piece(name, w, h, o);
/* a stage for things that stand on the ground: px, py the middle of the front edge */
function stage(name, w, h, o) { const L = piece(name, w, h, Object.assign({ px: Math.round(w / 2), py: h - 12 }, o)); L.floor = new K.Canvas(w, h); return L; }
module.exports = { K, F, G, T, P, S, PX, GY, UZ, c, rng, Piece, piece, stage, cell, burn, lobe: K.lobe, wander: K.wander, text: K.text, textWidth: K.textWidth, png: K.png, unpng: K.unpng, RAMPS: K.RAMPS };
