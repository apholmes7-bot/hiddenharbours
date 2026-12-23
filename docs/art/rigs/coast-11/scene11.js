/* coast-11: one small headland, 24 x 16 m, drawn twice from the same plan: with the art on main, and with this rig.
     scene(which, hour, opts)     which 'today' | 'new' · hour 'noon' | 'sunset' | 'night' -> image 768 x 512
   It is a picture for judging, not the game. The wall is bent the way the game bends it (each run of columns moves up
   or down by whole pixels, nothing is slanted), lit by light11.js. The live extras (cast shadow, wet foot, weed, tide
   marks, foam) are in neither half. The sea is one flat colour. */
'use strict';
const path = require('path'), fs = require('fs'), vm = require('vm');
const PNG = require('./png11.js'), C = require('./coastRig11.js'), T = require('./today11.js'), L = require('./light11.js');
const { hash2, fbmP, clamp } = globalThis.PxLang, FL = Math.floor, RD = Math.round;
C.LUT = T.LUT;
const W = 768, H = 512, BEND = 372, END = 596, SKIN = 176, WALL = 288;
/* the brow, column by column: level, then climbing north-east in runs of 12 to 30 pixels */
const BROW = (() => { const b = new Int16Array(W); let y = 104, x = 0, q = 0; while (x < W) { const len = 14 + FL(hash2(q, 1, 71) * 20), mid = x + len / 2, t = 104 - Math.max(0, mid - BEND) * .40; y = RD(t); if (x < BEND) y += RD((hash2(q, 2, 71) - .5) * 4); for (let i = 0; i < len && x < W; i++) b[x++] = y; q++; } return b; })();
const step = (x, s, a, b, amp) => RD((hash2(FL(x / a), 1, s) - .5) * amp + (hash2(FL(x / b), 2, s) - .5) * amp * .5);
const LINE = { sea: (x) => 474 - RD(18 * Math.sin(x / 150 + .6)) + step(x, 81, 11, 5, 6), sand: (x) => 446 - RD(clamp((330 - x) / 330, 0, 1) * 46) + RD(12 * Math.sin(x / 90)) + step(x, 82, 9, 4, 8), talus: (x) => (x < BEND ? 26 : 34) + RD(14 * Math.sin(x / 61 + 1)) + step(x, 83, 12, 5, 10) };
/* the land's fall beyond the wall's end */
const FALL = (x) => BROW[END] + 10 + RD(Math.pow(clamp((x - END) / (W - END - 16), 0, 1), .85) * 284) + step(x, 84, 10, 5, 8);

const cache = {}, memo = (k, f) => cache[k] || (cache[k] = f());
const wallOf = (which, skin, asp, hour) => memo([which, skin, asp, hour].join(), () => { if (which === 'new') { const f = memo('f' + skin + asp, () => C.face(skin, asp, 'wall')); return L.drawFace(f.ch, 384, 288, T.LUT[skin], { hour }); } const f = memo('t' + skin + asp, () => T.face(skin, asp, 'wall')); return L.drawFace(f.ch, f.W, f.H, T.LUT[skin], { hour, z: f.z }); });
const tileOf = (which, name) => memo(which + name, () => { if (which === 'today' || !C.floor || !C.FLOOR.MAKE[name.toLowerCase()]) return T.tile(name); const b = C.floor(name.toLowerCase(), 1), TL = globalThis.TerrainLight6, v = TL.view(TL.gbuf(b.tile, { relief: b.relief }), 'unlit', TL.UNLIT); return { w: 256, h: 256, d: Uint8ClampedArray.from(v) }; });
const lipOf = (which) => memo('lip' + which, () => { if (which === 'today') return T.lip('TurfLip'); const s = C.lip('TurfLip', 'summer'); return { w: s.W, h: s.H, d: s.rgba }; });

function villager(dir) {
  return memo('v' + dir, () => {
    const D = path.join(C.RIGS, 'character/rig12/Art'); if (!globalThis.CharacterIso12) for (const s of ['.js', '.poses.js']) vm.runInThisContext(fs.readFileSync(path.join(D, 'characterIsoRig12' + s), 'utf8'), { filename: s });
    const R = globalThis.CharacterIso12, r = R.render({ build: R.normBuild(R.BUILDS.fisher), clip: 'idle', frame: 0, dir }); return { w: R.W, h: R.H, d: r.rgba };
  });
}
function scene(which, hour, o) {
  o = Object.assign({ joins: which === 'new', villager: true, shore: false }, o || {});   /* shore: weed, mussels and rocks as well, in both halves */
  const im = PNG.image(W, H, '#000000'), px = (x, y, s, sx, sy) => { const i = (sy * s.w + sx) * 4, a = s.d[i + 3] / 255; if (!a) return; const j = (y * W + x) * 4; for (let c = 0; c < 3; c++) im.d[j + c] = s.d[i + c] * a + im.d[j + c] * (1 - a); };
  const m = (v, n) => ((v % n) + n) % n, G = (s) => memo(which + hour + s, () => { const t = L.grade(tileOf(which, s), hour); for (let i = 3; i < t.d.length; i += 4) t.d[i] = 255; return t; });
  const lip = memo('L' + which + hour, () => L.grade(lipOf(which), hour)), sea = L.HOURS[hour].grade.map((g, i) => [70, 112, 126][i] * g);
  for (let x = 0; x < W; x++) {
    const b = BROW[x], foot = x < END ? b + WALL : FALL(x);
    for (let y = 0; y < H; y++) {
      if (y >= LINE.sea(x)) { const j = (y * W + x) * 4; for (let c = 0; c < 3; c++) im.d[j + c] = sea[c]; continue; }
      if (y < (x < END ? b : foot)) { px(x, y, G('Grass'), x % 256, y % 256); continue; }
      if (x < END && y < foot) { const v = y - b, asp = x < BEND ? 'S' : 'SE';
        /* the game mixes two skins by blocks of 12 x 6 over six metres; this rig's faces change under a join piece */
        const half = o.joins ? 0 : 96, t = clamp((x - (SKIN - half)) / Math.max(1, half * 2), 0, 1), tan = half ? hash2(FL(x / 12), FL(v / 6), 91) < t : x >= SKIN;
        const f = wallOf(which, tan ? 'tan' : 'red', asp, hour); px(x, y, f, x % f.w, v % f.h); continue; }
      const weed = o.shore && x > 470 + step(x, 86, 9, 4, 8) && y > LINE.sea(x) - 34 - RD(12 * Math.sin(x / 47)) + step(x, 87, 10, 5, 9), mus = weed && x < 566 + step(y, 88, 7, 3, 14);
      const mat = mus ? 'Musselbed' : weed ? 'Rockweed' : y > LINE.sand(x) ? 'Sand' : y < foot + LINE.talus(x) && x < END + 60 ? 'Talus' : 'Ledge';
      px(x, y, G(mat), x % 256, y % 256);
    }
    if (x < END) for (let k = 0; k < 3; k++) { const j = ((foot + k) * W + x) * 4; for (let c = 0; c < 3; c++) im.d[j + c] *= k < 2 ? .55 : .75; }   /* where wall meets floor */
  }
  /* what stands before the wall, back to front */
  const put = (s, X, Y, flat) => { for (let y = 0; y < s.h; y++) for (let x = 0; x < s.w; x++) { const dx = X + x, dy = Y + y; if (dx >= 0 && dy >= 0 && dx < W && dy < H) px(dx, dy, s, x, y); } };
  const piece = (form, variant, x, out) => { const b = memo('j' + form + variant, () => C.join(form, { variant })), t = L.grade({ w: b.w, h: b.h, d: hour === 'night' ? b.unlit : b.albedo }, hour); put(t, x - b.pivot[0], BROW[clamp(x, 0, END - 1)] + WALL + out - b.pivot[1]); };
  if (o.joins && C.join) { piece('Gully9', 0, SKIN, 22); piece('Buttress9', 3, BEND, C.join('Buttress9', { variant: 3 }).pivot[1] - WALL); piece('RunEnd', 2, END + 66, 16); }
  if (o.shore) {
    if (o.joins) { piece('Slump', 1, 70, 24); piece('Rockfall4', 3, 486, 26); }
    const K = globalThis.PxRockIso2, rk = (f, variant, x, y, tide, stone) => { const q = { variant, tide: tide || 'dry', stone: stone || 'sandstone' }, b = memo('r' + which + f + JSON.stringify(q), () => { if (which === 'new') return C.rock(f, q); const k = K.build(f, q); return { w: k.w, h: k.h, pivot: [k.w / 2, k.baseY], albedo: Uint8ClampedArray.from(K.albedo(k)), unlit: Uint8ClampedArray.from(K.unlit(k)) }; }); put(L.grade({ w: b.w, h: b.h, d: hour === 'night' ? b.unlit : b.albedo }, hour), RD(x - b.pivot[0]), y - b.pivot[1]); };
    rk('scree', 3, 566, 384); rk('erratic', 1, 640, 398, 'dry', 'granite'); rk('cobbles', 3, 210, 444); rk('block', 3, 696, 436, 'wet'); rk('knuckle', 0, 610, 462, 'wet'); rk('block', 1, 52, 440); rk('cloven', 3, 736, 476, 'wet'); rk('skerry', 1, 440, 494, 'awash'); rk('erratic', 3, 150, 452, 'dry', 'granite');
  }
  for (let x = 0; x < END + (o.joins ? 24 : 0); x++) for (let y = 0; y < lip.h; y++) { const Y = BROW[Math.min(x, END - 1)] - 10 + y; if (Y >= 0) px(x, Y, lip, x % 2048, y); }
  if (o.villager) { const v = L.grade(villager(3), hour); put(v, 300 - 40, 442 - 90); }
  return im;
}
module.exports = { scene, W, H, BROW, LINE, villager, SKIN, BEND, END, wallOf, tileOf, lipOf, step, memo };
