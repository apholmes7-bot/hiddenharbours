/* coast-11: the shore as most of it is, 24 x 16 m: a low bank, 2 to 3 m high, whose corner comes toward the camera.
     bank(which, hour)     which 'today' | 'new' -> image 768 x 512
   Soil at the left, then red-brown rock, then tan round the corner. The floor is a rock ledge with a knee-high step down to the beach.
   The weed that lies on the ledge and hangs over its step is the shore plant kit's (rig 6), called as it is and never copied here:
   from ../plants-shore-6, or from the file named by PLANTS6 while that kit is on its own branch. Without it the scene has no weed. */
'use strict';
const path = require('path'), fs = require('fs'), vm = require('vm');
const PNG = require('./png11.js'), C = require('./coastRig11.js'), L = require('./light11.js'), { wallOf, tileOf, lipOf, step, villager, W, H } = require('./scene11.js');
const { hash2, clamp } = globalThis.PxLang, FL = Math.floor, RD = Math.round, NOSE = 404, SOIL = 168;
const plants = () => { const f = process.env.PLANTS6 || path.join(C.RIGS, 'plants-shore-6/shorePlantRig6.js'); if (!globalThis.ShorePlantRig6 && fs.existsSync(f)) vm.runInThisContext(fs.readFileSync(f, 'utf8'), { filename: 'shorePlantRig6.js' }); return globalThis.ShorePlantRig6; };
/* the brow comes down the picture to the corner and goes back up, in runs of whole pixels; the bank is highest at the corner */
const runs = (f, s) => { const b = new Int16Array(W); let x = 0, q = 0; while (x < W) { const l = 12 + FL(hash2(q, 1, s) * 20), y = RD(f(x + l / 2) + (hash2(q, 2, s) - .5) * 4); for (let i = 0; i < l && x < W; i++) b[x++] = y; q++; } return b; };
const ss = (a, b, x) => { const t = clamp((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t); };
const BROW = runs((x) => x < NOSE ? 96 + 112 * ss(60, NOSE - 30, x) : 208 - 104 * ss(NOSE + 40, W - 40, x), 171), TALL = runs((x) => 70 + 28 * Math.exp(-Math.pow((x - NOSE) / 150, 2)), 173);
const foot = (x) => BROW[x] + TALL[x], STEP = 17, LIP = (x) => foot(x) + RD(80 * ss(236, 400, x) + 52 * ss(480, 700, x)) + step(x, 181, 13, 6, 7), ledge = (x) => LIP(x) > foot(x) + 7;
const SEA = (x) => 452 - RD(16 * Math.sin(x / 140)) + step(x, 183, 11, 5, 6);
function bank(which, hour) {
  const im = PNG.image(W, H, '#000000'), mem = {}, memo = (k, f) => mem[k] || (mem[k] = f());
  const px = (x, y, s, sx, sy) => { const i = (sy * s.w + sx) * 4, a = s.d[i + 3] / 255; if (!a) return; const j = (y * W + x) * 4; for (let c = 0; c < 3; c++) im.d[j + c] = s.d[i + c] * a + im.d[j + c] * (1 - a); };
  const G = (s) => memo(s, () => { const t = L.grade(tileOf(which, s), hour); for (let i = 3; i < t.d.length; i += 4) t.d[i] = 255; return t; }), sea = L.HOURS[hour].grade.map((g, i) => [70, 112, 126][i] * g);
  const lip = L.grade(lipOf(which), hour), put = (s, X, Y) => { for (let y = 0; y < s.h; y++) for (let x = 0; x < s.w; x++) if (X + x >= 0 && Y + y >= 0 && X + x < W && Y + y < H) px(X + x, Y + y, s, x, y); }, dim = (x, y, f) => { const j = (y * W + x) * 4; for (let c = 0; c < 3; c++) im.d[j + c] *= f; };
  for (let x = 0; x < W; x++) { const b = BROW[x], f = foot(x), asp = x < NOSE - 60 ? 'SW' : x < NOSE + 50 ? 'S' : 'SE', skin = x < SOIL ? 'soil' : x < NOSE ? 'red' : 'tan', lp = ledge(x) ? LIP(x) : 1e4;
    for (let y = 0; y < H; y++) {
      if (y >= SEA(x)) { const j = (y * W + x) * 4; for (let c = 0; c < 3; c++) im.d[j + c] = sea[c]; continue; }
      if (y < b) { px(x, y, G('Grass'), x % 256, y % 256); continue; }
      if (y < f) { const w = wallOf(which, skin, asp, hour); px(x, y, w, x % w.w, (y - b) % w.h); continue; }
      if (y >= lp && y < lp + STEP) { const w = wallOf(which, 'red', 'S', hour); px(x, y, w, x % w.w, (191 + y - lp) % w.h); continue; }
      const mat = y >= lp || !ledge(x) ? 'Sand' : y < f + 9 + step(x, 185, 12, 5, 12) + RD(8 * Math.sin(x / 47)) ? 'Talus' : 'Ledge'; px(x, y, G(mat), x % 256, y % 256);
    }
    for (let k = 0; k < 3; k++) { if (f + k < H) dim(x, f + k, k < 2 ? .55 : .75); if (lp + STEP + k < SEA(x)) dim(x, lp + STEP + k, k < 2 ? .55 : .75); } }
  const piece = (form, variant, x, Y) => { const b = C.join(form, { variant }); put(L.grade({ w: b.w, h: b.h, d: hour === 'night' ? b.unlit : b.albedo }, hour), x - b.pivot[0], Y - b.pivot[1]); };
  if (which === 'new') { piece('Rockfall2', 0, SOIL + 6, foot(SOIL) + 20); piece('Buttress3', 1, NOSE, foot(NOSE) + 21); piece('Rockfall4', 3, 640, foot(640) + 24); }
  const K = globalThis.PxRockIso2, rk = (f, variant, x, y, tide, stone) => { const q = { variant, tide: tide || 'dry', stone: stone || 'sandstone' }; let b = which === 'new' ? C.rock(f, q) : null; if (!b) { const k = K.build(f, q); b = { w: k.w, h: k.h, pivot: [k.w / 2, k.baseY], albedo: Uint8ClampedArray.from(K.albedo(k)), unlit: Uint8ClampedArray.from(K.unlit(k)) }; } put(L.grade({ w: b.w, h: b.h, d: hour === 'night' ? b.unlit : b.albedo }, hour), RD(x - b.pivot[0]), y - b.pivot[1]); };
  rk('block', 2, 96, foot(96) + 40); rk('cobbles', 1, 214, foot(214) + 46); rk('erratic', 2, 548, foot(548) + 40, 'dry', 'granite'); rk('slab', 1, 330, 436, 'wet'); rk('knuckle', 2, 676, 440, 'wet'); rk('skerry', 0, 120, 470, 'awash');
  const R = which === 'new' && plants(); if (R) { const pl = (k, variant, x, y) => { const f = R.frame(k, { variant, season: 'summer', water: -0.85 }), v = R.view(f, 'unlit'), d = Uint8ClampedArray.from(v.rgba || v.d || v); put(L.grade({ w: f.v.w, h: f.v.h, d }, hour), RD(x - f.mdl.pivot.x), RD(y - f.mdl.pivot.y)); };
    pl('KnottedWrack.bed2', 1, 604, LIP(604) - 16); pl('KnottedWrack.bed3', 0, 486, LIP(486) - 20); pl('IrishMoss.bed2', 1, 716, LIP(716) - 20); for (const [k, v, x] of [['2', 1, 416], ['3', 2, 500], ['2', 3, 590], ['3', 1, 668]]) pl('KnottedWrack.drape' + k, v, x, LIP(x)); }
  for (let x = 0; x < W; x++) for (let y = 0; y < lip.h; y++) { const Y = BROW[x] - 10 + y; if (Y < foot(x) + 1) px(x, Y, lip, (x + 300) % 2048, y); }
  put(L.grade(villager(3), hour), 236 - 40, 398 - 90);
  return im;
}
module.exports = { bank };
