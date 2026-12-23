/* coast-11: the review sheets, at 1x, today beside new.     node sheets11.js [name ...]     no name: all of them, side by side
   Pictures go to review/. They are for judging; the bake (bakeCoast11.js) is what the game would import. */
'use strict';
const path = require('path'), fs = require('fs'), cp = require('child_process');
const PNG = require('./png11.js'), C = require('./coastRig11.js'), T = require('./today11.js'), L = require('./light11.js'), OUT = path.join(__dirname, 'review');
C.LUT = T.LUT;
const TL = globalThis.TerrainLight6, BG = '#23272b', SKY = '#8d9a96', { hash2, clamp } = globalThis.PxLang, FL = Math.floor;
const DIRS = ['W', 'SW', 'S', 'SE', 'E'], SL = [['wall', 90], ['steep', 76], ['ramp', 62]];
const wall = (which, skin, a, s, deg) => { const f = which === 'new' ? Object.assign(C.face(skin, a, s || 'wall'), { W: 384, H: 288, z: 1 }) : T.face(skin, a, s || 'wall'); return L.drawFace(f.ch, 384, 288, T.LUT[skin], { z: f.z, slope: deg || 90 }); };
const tile = (which, n, step) => { if (which === 'today' || !C.FLOOR.MAKE[n.toLowerCase()]) return T.tile(n + ['_Lo', '', '_Hi'][step]); const b = C.floor(n.toLowerCase(), step), d = Uint8ClampedArray.from(TL.view(TL.gbuf(b.tile, { relief: b.relief }), 'unlit', TL.UNLIT)); for (let i = 3; i < d.length; i += 4) d[i] = 255; return { w: 256, h: 256, d }; };
const opaque = (im) => { const d = new Uint8ClampedArray(im.d); for (let i = 3; i < d.length; i += 4) d[i] = 255; return { w: im.w, h: im.h, d }; };
const lip = (which, n, season) => { if (which === 'today') return T.lip(n); const s = C.lip(n, season || 'summer'); return { w: s.W, h: s.H, d: s.rgba }; };
const fill = (S, im, x, y, w, h) => { for (let Y = 0; Y < h; Y += im.h) for (let X = 0; X < w; X += im.w) PNG.blit(S, im, x + X, y + Y, { w: Math.min(im.w, w - X), h: Math.min(im.h, h - Y) }); };
const save = (n, S) => { fs.mkdirSync(OUT, { recursive: true }); PNG.write(path.join(OUT, n + '.png'), S); console.log(n + '.png ' + S.w + 'x' + S.h); };
const piece = (S, form, o, x, footY) => { const b = C.join(form, o); PNG.blit(S, { w: b.w, h: b.h, d: b.albedo }, x - b.pivot[0], footY - b.pivot[1]); return b; };

const SHEETS = {
  scene() { const { scene, W, H } = require('./scene11.js'), S = PNG.image(W * 2 + 12, (H + 24) * 3, BG); ['noon', 'sunset', 'night'].forEach((h, r) => ['today', 'new'].forEach((w, c) => { const x = c * (W + 12), y = r * (H + 24); PNG.text(S, `${w} - ${h}`, x + 4, y + 6, '#e8e2d2', 2); PNG.blit(S, scene(w, h), x, y + 24); })); save('gate-scene', S); },
  shore() { const { scene, W, H } = require('./scene11.js'), S = PNG.image(W * 2 + 12, (H + 24) * 2, BG); ['noon', 'sunset'].forEach((h, r) => ['today', 'new'].forEach((w, c) => { const x = c * (W + 12), y = r * (H + 24); PNG.text(S, `${w} - ${h}, with weed, shellfish and rocks`, x + 4, y + 6, '#e8e2d2', 2); PNG.blit(S, scene(w, h, { shore: true }), x, y + 24); })); save('shore-scene', S); },
  faces() {
    /* a 24 m run of each skin, and one that changes skin half way: today by the game's six metre block blend, new behind a gully */
    const S = PNG.image(768 * 2 + 12, 3 * 340 + 330, BG);
    ['today', 'new'].forEach((w, c) => { const x0 = c * 780, R = wall(w, 'red', 'S'), N = wall(w, 'tan', 'S'), Z = wall(w, 'soil', 'S');
      [['red-brown', R], ['tan', N]].forEach(([n, im], r) => { PNG.text(S, `${w} - ${n}, 24 m of S`, x0 + 4, r * 312 + 6); fill(S, im, x0, r * 312 + 24, 768, 288); });
      PNG.text(S, w === 'new' ? 'new - skin change behind a gully' : 'today - skin change, block blend', x0 + 4, 630); fill(S, R, x0, 648, 768, 288);
      for (let y = 0; y < 288; y++) for (let x = 0; x < 768; x++) { const t = w === 'new' ? (x >= 384 ? 1 : 0) : clamp((x - 288) / 192, 0, 1); if (hash2(FL(x / 12), FL(y / 6), 91) < t) PNG.blit(S, N, x0 + x, 648 + y, { sx: x % N.w, sy: y % N.h, w: 1, h: 1 }); }
      if (w === 'new') piece(S, 'Gully9', { variant: 0 }, x0 + 384, 648 + 288 + 22);
      PNG.text(S, `${w} - soil, 24 m of S`, x0 + 4, 966); fill(S, Z, x0, 984, 768, 288); });
    save('faces-24m', S);
  },
  directions() { for (const skin of ['red', 'tan', 'soil']) { const S = PNG.image(5 * 384, 3 * 306, BG); SL.forEach(([s, deg], r) => DIRS.forEach((a, c) => { PNG.text(S, `${a} ${s}`, c * 384 + 4, r * 306 + 4); PNG.blit(S, wall('new', skin, a, s, deg), c * 384, r * 306 + 18); })); save('faces-' + skin + '-all', S); } },
  lips() {
    const names = Object.keys(C.LIP.STRIPS), hs = [118, 150, 60, 118], S = PNG.image(768 * 2 + 12, hs.reduce((a, b) => a + b + 26, 0), BG), G = opaque(T.tile('Grass')); let y = 0;
    names.forEach((n, i) => { ['today', 'new'].forEach((w, c) => { const x0 = c * 780, im = lip(w, n), W = wall(w, 'red', 'S'); PNG.text(S, `${w} - ${n}`, x0 + 4, y + 4); fill(S, G, x0, y + 20, 768, 22); fill(S, PNG.crop(W, 0, 0, W.w, Math.min(W.h, hs[i] - 20)), x0, y + 38, 768, hs[i] - 20); PNG.blit(S, im, x0, y + 28, { w: 768, h: Math.min(im.h, hs[i] - 12) }); }); y += hs[i] + 26; });
    save('grass-edge', S);
    const Q = PNG.image(768, 4 * 132, BG); ['spring', 'summer', 'autumn', 'winter'].forEach((s, i) => { fill(Q, wall('new', 'red', 'S'), 0, i * 132 + 30, 768, 100); PNG.text(Q, s, 4, i * 132 + 2); PNG.blit(Q, lip('new', 'TurfLip', s), 0, i * 132 + 20, { w: 768 }); }); save('grass-edge-seasons', Q);
  },
  /* the lip of a drop whose face is hidden: in the four seasons, at three depths and of bare rock, along a slope, round a point, and up the screen on both sides of high ground */
  hidden() {
    const W = 1536, S = PNG.image(W, 7 * 176 + 2 * 250 + 2 * 420, BG), G = opaque(tile('new', 'Grass', 1)), low = opaque(tile('new', 'Shingle', 1)), rock = opaque(tile('new', 'Ledge', 1)); let y = 0;
    const dot = (X, Y, s, i) => { const a = s.rgba[i + 3] / 255; if (!a || X < 0 || Y < 0 || X >= S.w || Y >= S.h) return; const j = (Y * S.w + X) * 4; for (let c = 0; c < 3; c++) S.d[j + c] = s.rgba[i + c] * a + S.d[j + c] * (1 - a); };
    const strip = (y0, h, at, s, foot, top) => { fill(S, foot, 0, y0, W, h); for (let X = 0; X < W; X++) { const r = at(X); fill(S, PNG.crop(top || G, X % G.w, 0, 1, G.h), X, y0 + r, 1, h - r); for (let v = 0; v < s.H; v++) { const Y = r + s.line - v; if (Y >= 0 && Y < h) dot(X, y0 + Y, s, (v * s.W + X) * 4); } } };
    for (const s of ['spring', 'summer', 'autumn', 'winter']) { PNG.text(S, `TurfLip_Away - ${s}`, 4, y + 4); strip(y + 18, 154, () => 124, C.lip('TurfLip_Away', s), low); y += 176; }
    for (const [n, w, top] of [['TurfLip_AwayLow', 'under 3 m'], ['TurfLip_AwayHigh', 'over 7 m'], ['RockLip_Away', 'a rock shelf', rock]]) { PNG.text(S, `${n} - ${w}`, 4, y + 4); strip(y + 18, 154, () => 124, C.lip(n, 'summer'), low, top); y += 176; }
    for (const [n, f] of [['along a slope', X => 220 - Math.round(X * .11)], ['round a point', X => Math.round(110 + 100 * Math.pow(Math.abs(X - 700) / 836, 2.2))]]) { PNG.text(S, `TurfLip_Away - ${n}`, 4, y + 4); strip(y + 18, 230, f, C.lip('TurfLip_Away', 'summer'), G); y += 250; }
    const sides = (list) => { fill(S, low, 0, y + 18, W, 396); for (const [n, a, b, top] of list) { const s = C.lip(n, 'summer'), g = top || G; for (let Y = 0; Y < 396; Y++) { const l = a(Y), r = b(Y); fill(S, PNG.crop(g, 0, Y % g.h, g.w, 1), l, y + 18 + Y, r - l, 1); for (let v = 0; v < s.H; v++) { const i = (v * s.W + 395 - Y) * 4, o = v - s.line; dot(l - o - 1, y + 18 + Y, s, i); dot(r + o, y + 18 + Y, s, i); } } } y += 420; };
    PNG.text(S, 'TurfLip_Side - the drop on the left, on the right, and along two steep edges', 4, y + 4); sides([['TurfLip_Side', () => 130, () => 560], ['TurfLip_Side', Y => 1000 - Math.round(Y * .35), Y => 1230 + Math.round(Y * .45)]]);
    PNG.text(S, 'TurfLip_SideLow, TurfLip_SideHigh, RockLip_Side', 4, y + 4); sides([['TurfLip_SideLow', () => 110, () => 400], ['TurfLip_SideHigh', () => 640, () => 900], ['RockLip_Side', () => 1140, () => 1420, rock]]);
    save('lip-hidden-drop', S);
  },
  floor() {
    const N = ['Ledge', 'Talus', 'Shelf', 'Shingle', 'Sand', 'Rockweed', 'Musselbed', 'Oysterreef', 'Eelgrass', 'Irishmoss'].filter(n => C.FLOOR.MAKE[n.toLowerCase()]), S = PNG.image(6 * 262, N.length * 280, BG);
    N.forEach((n, r) => ['today', 'new'].forEach((w, c) => [0, 1, 2].forEach(k => { const x = (c * 3 + k) * 262; PNG.text(S, `${w} ${n}${['_Lo', '', '_Hi'][k]}`, x + 4, r * 280 + 4); PNG.blit(S, opaque(tile(w, n, k)), x, r * 280 + 18); }))); save('ground-tiles', S);
  },
  joins(only) {
    /* every piece before a real join: a red face runs into a tan one, or S into SE. Left, the bare join; then A, B, C, D and one mirrored */
    const F = Object.entries(C.JOINS.FORMS).filter(([n]) => !only || only.includes(n)), hs = F.map(([, f]) => Math.max(f.role === 'rockfall' ? 170 : 120, f.cell[1]) + 34), S = PNG.image(6 * 260, hs.reduce((a, b) => a + b + 10, 0), BG), A = wall('new', 'red', 'S'), B = wall('new', 'tan', 'SE'), G = opaque(tile('new', 'Ledge', 1)), M = opaque(tile('new', 'Sand', 1)), GR = opaque(T.tile('Grass')); let y0 = 0;
    F.forEach(([n, f], r) => { const h = hs[r], top = f.height * 32, foot = y0 + h - 44;
      for (let c = 0; c < 6; c++) { const x0 = c * 260, w = 252; fill(S, GR, x0, y0 + 16, w, h - 16); fill(S, c % 2 ? M : G, x0, foot, w, y0 + h - foot);
        const r0 = Math.min(288, foot - y0 - 16), src = f.brow ? 0 : 288 - r0; if (f.end) { PNG.blit(S, B, x0, foot - r0, { sx: 200, sy: src, w: 60, h: r0 }); } else { PNG.blit(S, A, x0, foot - r0, { sx: 384 - w / 2, sy: src, w: w / 2, h: r0 }); PNG.blit(S, B, x0 + w / 2, foot - r0, { sx: 0, sy: src, w: w / 2, h: r0 }); }
        PNG.text(S, c ? `${n} ${'ABCDA'[c - 1]}${c === 5 ? ' mirrored' : ''}` : 'bare join', x0 + 4, y0 + 3);
        if (c) { const b = C.join(n, { variant: (c - 1) % 4, mirror: c === 5 }), at = f.end ? (c === 5 ? 0 : 60 + 66) : w / 2; if (f.end && c === 5) { fill(S, GR, x0, y0 + 16, w, foot - y0 - 16); PNG.blit(S, A, x0 + 192, foot - r0, { sx: 0, sy: src, w: 60, h: r0 }); piece(S, n, { variant: 0, mirror: true }, x0 + 192 - 66, foot + (b.pivot[1] - Math.round(top))); } else piece(S, n, { variant: (c - 1) % 4, mirror: c === 5 }, x0 + at, foot + (f.role === 'rockfall' ? 24 : Math.min(40, b.pivot[1] - Math.round(top)))); } }
      y0 += h + 10; });
    save('join-pieces', S);
  },
  bank() {
    const { bank } = require('./bank11.js'), S = PNG.image(1548, 3 * 536, BG);
    ['noon', 'sunset', 'night'].forEach((h, r) => ['today', 'new'].forEach((w, c) => { PNG.text(S, `${w} - ${h}, a low bank, 2 to 3 m`, c * 780 + 4, r * 536 + 6); PNG.blit(S, bank(w, h), c * 780, r * 536 + 24); })); save('bank-scene', S);
  },
  banks() {
    /* every size on the beach, A to D and mirrored: red-brown and soil side by side, then the taller ones, then what lies on the ground */
    const F = C.BANKS.FORMS, rows = [], S0 = ['Bank2', 'Bank3', 'Bank4', 'Bank5', 'Bank65'], add = (f, a, b) => rows.push([f, a, b]); S0.forEach(f => add(f, 'red', 'soil')); ['Bank8', 'Bank95'].forEach(f => add(f, 'red', 'tan')); [2, 3, 4, 5].forEach(m => rows.push([['Steps' + m, 'soil'], ['Brook' + m, 'red']])); rows.push([['Rise2', 'soil'], ['Rise3', 'soil']], [['Rise4', 'soil'], ['Slip4', 'soil']]);
    const h = (r) => Math.max(...(Array.isArray(r[0]) ? r.map(q => F[q[0]].cell[1]) : [F[r[0]].cell[1]])) - 30, S = PNG.image(8 * 118 * 2 + 12, rows.reduce((v, r) => v + h(r) + 22, 0), BG), G = opaque(tile('new', 'Sand', 1)), low = opaque(tile('new', 'Mud', 1)), lawn = opaque(tile('new', 'Grass', 1)); let y = 0;
    for (const r of rows) { const two = Array.isArray(r[0]) ? r : [[r[0], r[1]], [r[0], r[2]]]; two.forEach(([f, skin, season], c) => { const x0 = c * (8 * 118 + 12); PNG.text(S, `${f} ${skin}, ${F[f].metres} m${F[f].role === 'slip' ? ' across the screen' : F[f].back ? ' facing away' : ''}${season ? ', ' + season : ''} - ${F[f].role === 'slip' ? 'A B' : 'A B C D'}, then mirrored`, x0 + 4, y + 5); fill(S, F[f].back && F[f].role !== 'slip' ? low : G, x0, y + 20, 8 * 118, h(r)); if (F[f].back && F[f].role !== 'slip') { const k = 62; fill(S, lawn, x0, y + 20 + k, 8 * 118, h(r) - k); } const wide = F[f].role === 'slip'; for (let v = 0; v < 8; v += wide ? 2 : 1) { const q = wide ? v / 2 : v, b = C.bank(f, { skin, variant: wide ? q % 2 : q % 4, mirror: v > 3, season: season || 'summer' }); PNG.blit(S, { w: b.w, h: b.h, d: b.albedo }, x0 + v * 118 + (wide ? 52 : -7), y + 20 - 28); } }); y += h(r) + 22; }
    save('bank-pieces', S);
  },
  places() { cp.execFileSync(process.execPath, [path.join(__dirname, 'places11.js')], { stdio: 'inherit' }); },
  rocks() {
    const F = C.ROCKS.FORMS, K = globalThis.PxRockIso2, hs = F.map(f => K.build(f, {}).h + 4), S = PNG.image(1560, hs.reduce((a, b) => a + 2 * b + 14, 0), '#a68f7b'); let y = 0;
    F.forEach((f, i) => { PNG.text(S, `${f}  -  today: sandstone, granite`, 4, y + 2, '#23272b'); PNG.text(S, `new: dry A to D, A mirrored, wet, awash, barnacled, weeded`, 700, y + 2, '#23272b'); y += 14;
      for (const stone of C.ROCKS.STONES) { let x = 0; for (let v = 0; v < 4; v++) { const b = K.build(f, { variant: v, stone }); PNG.blit(S, { w: b.w, h: b.h, d: Uint8ClampedArray.from(K.albedo(b)) }, x, y); x += b.w + 2; }
        x = 620; for (const o of [{ variant: 0 }, { variant: 1 }, { variant: 2 }, { variant: 3 }, { variant: 0, mirror: true }, { variant: 3, tide: 'wet' }, { variant: 3, tide: 'awash' }, { variant: 3, dress: 1 }, { variant: 3, dress: 2, tide: 'wet' }]) { const b = C.rock(f, Object.assign({ stone }, o)); if (x + b.w <= 1560) PNG.blit(S, { w: b.w, h: b.h, d: b.albedo }, x, y); x += b.w + 2; } y += hs[i]; } });
    save('rocks', S);
  },
};
module.exports = { SHEETS };
if (require.main === module) { const a = process.argv.slice(2); if (a.length === 1) { const [n, x] = a[0].split(':'); SHEETS[n](x && x.split(',')); } else { const q = (a.length ? a : Object.keys(SHEETS)).slice(), one = () => { const n = q.shift(); if (!n) return; return new Promise(r => { const c = cp.spawn(process.execPath, [__filename, n], { stdio: 'inherit' }); c.on('close', r); }).then(one); }; for (let i = 0; i < Math.max(2, require('os').cpus().length); i++) one(); } }
