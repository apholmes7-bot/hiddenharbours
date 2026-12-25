'use strict';
/* painter.cjs: the hand that paints this place's buildings and pieces, as it painted East Point's. It is nmc-outskirts-1's painter, read from its own folder and never edited there, with three things added:
     1. more colours of this place: silver shingle, tarred boards, red sandstone, salt planks, sheet pile, oilskin, twine;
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
  stone: ['562f27', '6b4034', '815244', '946553', 'a67965', 'b78d78', 'c8a28c', 'd6b7a2'],                  // red sandstone, cut
  block: ['553931', '6b493d', '825b4a', '966c58', 'a87f69', 'b9947d', 'c9aa94', 'd6bfab'],                  // breakwater blocks, salted and bleached
  pile: ['3b2723', '52332b', '6c4334', '86563f', '9b6a4e', 'ad8062'],                             // sheet pile between the tides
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
  mesh: ['1d2322', '2a3230', '39423f', '4b5551'],                                                  // tarred twine
  /* Hollett's Harbour: what is left in the tin after the boat is painted, and what grows, floats and stands here. Six steps, dark to light */
  hox: ['4a1a16', '63251e', '7d3127', '963d31', 'aa4d3e', 'bb6150'],                               // oxide red
  hmu: ['6e4d16', '8b651f', 'a87d29', 'c19437', 'd3a94d', 'dfbc6b'],                               // mustard
  hta: ['1f3a3d', '2a4d50', '376164', '467678', '5a8a8b', '719d9c'],                               // tarn: sea green
  hle: ['23391f', '30492a', '3f5b37', '4f6e46', '62825a', '789670'],                               // leek: leaf green
  hcr: ['8d8468', 'a79d7e', 'bfb595', 'd2c9aa', 'e0d8bc', 'ebe5cf'],                               // cream
  hpl: ['33202c', '44293a', '57364a', '6b455b', '80566d', '956b81'],                               // plum
  longer: ['4b463e', '5f594e', '746d60', '898173', '9c9484', 'aea696'],                            // poles and boughs, weathered
  bark: ['4d2f22', '63402f', '79513d', '8e634c', 'a0765e', 'b18a72'],                              // fir with its bark on; barked sails
  cod: ['8f8973', 'a59e86', 'bab39a', 'ccc6ad', 'dbd6c0', 'e8e4d2'],                               // split fish
  berg: ['8fb4c6', 'a9c9d6', 'c2dbe3', 'd8e9ed', 'e9f3f4', 'f7fbfa'],                              // ice above water
  bergfoot: ['3f8ba0', '4f9db0', '66b0c0', '7fc0cc', '98cfd7', 'b2dde1'],                          // ice under water, and its cracks
  dark: ['17161a', '221f24', '2e2a2f', '3d383b', '4f494a', '655e5c', '7e7671'],                    // this place's stone
  weedrock: ['1f1b1c', '2b2524', '3a322c', '4a4036', '5a4e41', '6b5e4f'],                          // the same between the tides
  moss: ['3c3a22', '4d4a2b', '605c35', '757042', '8b8552', 'a09a66'], crow: ['1f2a20', '2a372a', '374635', '465741', '58694f'],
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
/* a piece that comes ready made, as pixels and not as paint (pieces/rock.cjs), passes through */
function cell(L, extra) { if (L.ready) return Object.assign({}, L.ready, extra || {}); L.finish(); return Object.assign({ name: L.name, w: L.w, h: L.h, px: L.px, py: L.py, day: L.day.rgba(), snow: rgbaOf(L.snow), night: rgbaOf(L.night), sign: rgbaOf(L.sign), fest: rgbaOf(L.fest), festNight: rgbaOf(L.festNight), normal: L.normals(), height: L.heights(), floor: L.floor ? rgbaOf(L.floor) : null, lamps: L.lamps, strings: L.strings, doors: L.doors }, L.info || {}, extra || {}); }
const piece = (name, w, h, o) => new Piece(name, w, h, o);
/* a stage for things that stand on the ground: px, py the middle of the front edge */
function stage(name, w, h, o) { const L = piece(name, w, h, Object.assign({ px: Math.round(w / 2), py: h - 12 }, o)); L.floor = new K.Canvas(w, h); return L; }
module.exports = { K, F, G, T, P, S, PX, GY, UZ, c, rng, Piece, piece, stage, cell, lobe: K.lobe, wander: K.wander, text: K.text, textWidth: K.textWidth, png: K.png, unpng: K.unpng, RAMPS: K.RAMPS };
