/* COAST RIG 11, part 4: THE FLOOR AND THE BEACH, in the pass 9 format.

     b = CoastRig11.floor('ledge', step)      step 0 (_Lo), 1, 2 (_Hi)
     -> {tile, relief, key, step}             the same two things PxKit8.build gives, so TerrainLight6.gbuf
                                              and bakePass9's four maps are made from it with no change

   A floor lies down. It is lit from above, so it is paler, greyer and quieter than the wall: one tone to a slab, a
   step between slabs that shows a low front in shade, and long empty places. What stands on it (fallen blocks,
   weed, shells) is drawn as things with a lit side and a shaded side, in clumps, with calm ground between.
   Everything wraps at 256. Slots are palettes of five bands (at most 16 to a tile, as the light needs). */
(function (root) {
  'use strict';
  const C = root.CoastRig11 = root.CoastRig11 || {}, P = root.PxLang, K8 = root.PxKit8, B = C.BLOCK;
  if (!K8 || !B) throw new Error('floor11.js: load pxKit8.js and block11.js first');
  const { hash2, fbmP, clamp } = P, FL = Math.floor, RD = Math.round, N = 256;
  const w = (v) => ((v % N) + N) % N;
  /* bands dark to light; the class is the pass 9 light's (rock, sand, soil, weed, shell, mud) */
  const R = {
    ledge: ['#5f5047', '#84705f', '#a68f7b', '#b6a08b', '#c6b29c'], ledge2: ['#5a4d46', '#7c6b5e', '#9b8776', '#aa9684', '#bba896'], ledge3: ['#64564c', '#8b7867', '#afa08e', '#bcae9c', '#cabdab'],
    gap: ['#33291f', '#463930', '#5b4b3f', '#6b594b', '#7d6a5a'],
    rubA: ['#46342b', '#6d4d3b', '#91684f', '#a97e62', '#be9777'], rubB: ['#4a392d', '#785841', '#a07757', '#b68f6d', '#c9a785'], rubC: ['#3f302a', '#614639', '#80594a', '#986f5b', '#af886f'],
    red: ['#42302a', '#6b4535', '#8f5c45', '#a77258', '#bd8c6e'], tan: ['#4a382e', '#765842', '#9b7657', '#b28c6a', '#c6a481'], grey: ['#46403b', '#6c635a', '#8b8176', '#a2978a', '#b6ac9e'],
    shelf: ['#4d4a45', '#69655d', '#7f7a70', '#8b867b', '#9a958a'], shelf2: ['#494742', '#636058', '#767268', '#838075', '#929085'],
    sand: ['#927652', '#b4976d', '#c9ab80', '#d3b78d', '#dfc69f'], sand2: ['#8c714e', '#ae9168', '#c2a479', '#ccb087', '#d8bf98'],
    wetgrit: ['#4a423b', '#5e544b', '#71665b', '#7e7266', '#8d8073'], wetgrit2: ['#463e38', '#584f47', '#695f55', '#766b60', '#85796d'],
    pebGrey: ['#4d4c49', '#6d6c68', '#8b8983', '#a09e97', '#b5b2aa'], pebBrown: ['#54453a', '#776352', '#97826b', '#ad997f', '#c0ae94'], pebRed: ['#4c342b', '#6e4a3b', '#8e6049', '#a5765c', '#b98d73'], pebPale: ['#6b655c', '#928b7e', '#b3ab9c', '#c6bfb0', '#d6d0c2'],
  };
  const CLS = { ledge: 3, ledge2: 3, ledge3: 3, gap: 3, rubA: 3, rubB: 3, rubC: 3, red: 3, tan: 3, grey: 3, shelf: 3, shelf2: 3, sand: 2, sand2: 2, wetgrit: 3, wetgrit2: 3, pebGrey: 3, pebBrown: 3, pebRed: 3, pebPale: 3 };

  function sheet() {
    const t = new P.Tile(N, N), slot = {}; t.a.fill(1); t.mark.fill(0);
    const p = (name) => slot[name] == null ? (slot[name] = K8.ramp(t, R[name], CLS[name])) : slot[name];
    return { t, p, put(x, y, name, band, h) { const i = w(y) * N + w(x); t.pal[i] = p(name); t.band[i] = clamp(band, 0, 4); if (h != null) t.h[i] = h; },
      band(x, y, b, h) { const i = w(y) * N + w(x); t.band[i] = clamp(b, 0, 4); if (h != null) t.h[i] = h; }, at: (x, y) => w(y) * N + w(x) };
  }
  const noise = (x, y, sx, sy, s, o) => fbmP(w(x) / N, w(y) / N, RD(N / sx), RD(N / sy), s, o || 2);

  /* ---------------------------------------------------------------------------------- slabs: ledge and shelf
     A wrapped cell map of a few big flat stones, read through a stepped shift so every edge is a pixel stair. Each
     stone lies at a level. Where a higher stone ends, its low front shows below it (shade), and its upper edge
     catches a thin broken light. Two stones at one level share a joint only here and there. */
  function slabs(o) {
    const s = o.seed, id = new Int16Array(N * N), seeds = [], cols = o.cols, rows = o.rows;
    for (let j = 0; j < rows; j++) for (let i = 0; i < cols; i++) seeds.push([(i + .5 * (j % 2) + (hash2(i, j, s) - .5) * .62) * N / cols, (j + .5 + (hash2(i, j, s + 1) - .5) * .5) * N / rows]);
    const own = seeds.map((_, i) => i); for (let i = 0; i < seeds.length; i++) if (hash2(i, 3, s) < o.merge) own[i] = own[(i + 1) % cols + FL(i / cols) * cols];   /* some slabs are two cells long */
    const ax = N / cols, ay = N / rows;
    for (let y = 0; y < N; y++) for (let x = 0; x < N; x++) {
      const gx = FL(x / 2) * 2, gy = FL(y / 2) * 2, X = x + RD((noise(gx, gy, 26, 26, s + 7) - .5) * 26 + (noise(gx, gy, 9, 9, s + 9, 1) - .5) * 7), Y = y + RD((noise(gx, gy, 26, 26, s + 8) - .5) * 22 + (noise(gx, gy, 9, 9, s + 10, 1) - .5) * 5);
      let b = 1e9, w0 = 0; for (let q = 0; q < seeds.length; q++) { let dx = ((X - seeds[q][0]) % N + N * 1.5) % N - N / 2, dy = ((Y - seeds[q][1]) % N + N * 1.5) % N - N / 2; const d = Math.max(Math.abs(dx) / ax, Math.abs(dy) / ay) + .35 * Math.hypot(dx / ax, dy / ay); if (d < b) { b = d; w0 = q; } }
      id[y * N + x] = own[w0];
    }
    const at = (x, y) => id[w(y) * N + w(x)], lvl = (q) => FL(hash2(q, 4, s) * o.levels);
    return { id, at, lvl, s };
  }
  function paintSlabs(S, o) {
    const m = slabs(o), { at, lvl, s } = m, nm = o.names;
    for (let y = 0; y < N; y++) for (let x = 0; x < N; x++) {
      const q = at(x, y), L = lvl(q), tone = hash2(q, 6, s), worn = noise(x, y, 70, 44, s + 20) > .60;
      let name = tone < .2 ? nm[1] : tone > .78 && o.pale ? nm[2] : nm[0], bd = 2, h = L * 1.1;
      if (worn && name !== nm[1]) name = name === nm[2] ? nm[0] : nm[1];                       /* a worn hollow, one step down */
      const front = 2 + o.rise, run = hash2(FL(x / 13), q, s + 30);
      for (let k = 1; k <= front; k++) { const u = at(x, y - k), d = lvl(u) - L; if (u !== q && d > 0 && k <= 1 + d * o.rise * .5 + (run > .7 ? 1 : 0)) { bd = d > 1 && k <= d * .8 ? 0 : 1; h = L * 1.1 - .4; break; } }
      if (bd === 2) for (let k = 1; k <= 2; k++) { const u = at(x - k, y), d = lvl(u) - L; if (u !== q && d > 0 && k <= d) { bd = 1; break; } }
      if (bd === 2) { const u = at(x, y - 1), l = at(x - 1, y), g = hash2(FL((x + y) / 17), q, s + 31);
        if ((u !== q && lvl(u) < L || l !== q && lvl(l) < L) && g < .62) { bd = 3; }
        else if ((u !== q && lvl(u) === L || l !== q && lvl(l) === L) && g < o.joint) { bd = 1; h -= .5; } }
      S.put(x, y, name, bd, h);
    }
    /* a few long cracks. Each runs mostly one way in stairs, forks at most once, and stops */
    for (let c = 0; c < o.cracks; c++) {
      let x = FL(hash2(c, 1, s + 40) * N), y = FL(hash2(c, 2, s + 40) * N); const len = 46 + FL(hash2(c, 3, s + 40) * 60), dx = hash2(c, 4, s + 40) < .5 ? 1 : -1, sl = .25 + hash2(c, 5, s + 40) * .5, dy = hash2(c, 6, s + 40) < .75 ? 1 : -1; let e = 0;
      for (let q = 0; q < len; q++) { if (q % 23 > 19) { x += dx; continue; } S.band(x, y, 1); e += sl * (.4 + 1.2 * hash2(FL(q / 7), c, s + 41)); if (e >= 1) { e -= 1; y += dy; S.band(x, y, 1); } x += dx; }
    }
    return m;
  }
  const LEDGE = [{ cols: 3, rows: 4, merge: .34, levels: 2, rise: 2, joint: .34, cracks: 2 }, { cols: 3, rows: 5, merge: .34, levels: 3, rise: 2, joint: .40, cracks: 3 }, { cols: 4, rows: 6, merge: .30, levels: 4, rise: 2, joint: .5, cracks: 5 }];
  const SHELF = [{ cols: 2, rows: 3, merge: .4, levels: 2, rise: 1, joint: .30, cracks: 1 }, { cols: 2, rows: 4, merge: .4, levels: 2, rise: 2, joint: .34, cracks: 2 }, { cols: 3, rows: 5, merge: .34, levels: 3, rise: 2, joint: .4, cracks: 3 }];

  /* ------------------------------------------------------------------------------------------ loose things
     list: [x, foot y, draw(ox, oy)]; every thing is drawn in its nine wrapped places, all of them in order of
     their foot, so what crosses an edge of the tile is hidden the same way on both sides */
  function pile(list) {
    const all = []; for (const q of list) for (const oy of [-N, 0, N]) for (const ox of [-N, 0, N]) all.push([q[1] + oy, q[0] + ox, q[2], ox, oy]);
    all.sort((a, b) => a[0] - b[0] || a[1] - b[1]); for (const a of all) a[2](a[3], a[4]);
  }
  const open = (S, h) => (x, y, f) => { if (x < 0 || y < 0 || x >= N || y >= N) return; f(x, y); };
  const inside = (x, y) => x >= 0 && y >= 0 && x < N && y < N;

  function block(S, x, y, ww, hh, name, s, lift) {
    return [x, y, (ox, oy) => {
      const X = x + ox, Y = y + oy; if (X < -60 || X > N + 60 || Y < -10 || Y > N + 60) return;
      /* its own shade on what lies behind and beside it */
      for (let d = 0; d < ww; d++) for (let e = 0; e < 3; e++) { const px = X - (ww >> 1) + 3 + d + e, py = Y - 1 + e; if (inside(px, py)) S.put(px, py, 'gap', e === 2 ? 1 : 0, 0); }
      for (let e = 0; e < hh * .62; e++) for (let d = 0; d < 3; d++) { const px = X + (ww >> 1) + d - 1, py = Y - e; if (inside(px, py)) S.put(px, py, 'gap', d === 2 ? 1 : 0, 0); }
      B.boulder((px, py, pl) => { if (!inside(px, py)) return; const v = (Y - py) / hh; S.put(px, py, name, pl === B.TOP ? 3 : pl === B.FRONT ? 2 : pl === B.SIDE ? 1 : pl === B.CRACK ? 0 : 1, pl === B.TOP ? 3 + v * 1.5 + lift : pl === B.SIDE ? 1 + lift : 1.6 + v * 1.6 + lift); }, X, Y, ww, hh, s);
    }];
  }
  function talus(step) {
    const S = sheet(), s = 5200 + step * 61, list = [], big = [6, 8, 11][step], mid = [30, 40, 46][step], small = [120, 130, 120][step], got = [];
    for (let y = 0; y < N; y++) for (let x = 0; x < N; x++) S.put(x, y, 'gap', noise(x, y, 30, 18, s + 3) > .5 ? 2 : 1, 0);
    const names = ['rubA', 'rubB', 'rubA', 'rubC', 'rubB', 'rubA', 'rubC', 'grey'];
    const drop = (count, lo, hi, room, a) => { for (let q = 0, tries = 0; q < count && tries < count * 40; tries++) { const x = FL(hash2(tries, a, s) * N), y = FL(hash2(tries, a + 1, s) * N), ww = lo + FL(hash2(tries, a + 2, s) * (hi - lo)), hh = RD(ww * (.52 + .26 * hash2(tries, a + 3, s)));
      if (got.some(g => { const dx = Math.abs(((x - g[0]) % N + N * 1.5) % N - N / 2), dy = Math.abs(((y - g[1]) % N + N * 1.5) % N - N / 2); return dx < (ww + g[2]) * room && dy < (hh + g[3]) * room * .9; })) continue;
      got.push([x, y, ww, hh]); list.push(block(S, x, y, ww, hh, names[FL(hash2(tries, a + 4, s) * names.length)], s + a * 100 + tries, 0)); q++; } };
    drop(big, 40, 62, .40, 10); drop(mid, 22, 38, .33, 20); drop(small, 11, 20, .31, 30);
    pile(list); return { S, relief: 1.6 };
  }
  function pebble(S, x, y, ww, hh, name) {
    return [x, y, (ox, oy) => { const X = x + ox, Y = y + oy; if (X < -12 || X > N + 12 || Y < -4 || Y > N + 12) return;
      for (let e = 0; e < hh; e++) { const u = (e + .5) / hh * 2 - 1, half = Math.max(1, RD(ww / 2 * Math.sqrt(1 - u * u * .82))); for (let d = -half; d < half; d++) { const px = X + d, py = Y - hh + e + 1; if (inside(px, py)) S.put(px, py, name, e < hh * .36 && d < half * .5 ? 3 : e > hh - 2 || d >= half - 1 && ww > 5 ? 1 : 2, 1.2 - Math.abs(u) * .7); } }
      const half = RD(ww * .32); for (let d = -half + 1; d <= half + 1; d++) if (inside(X + d, Y + 1)) S.band(X + d, Y + 1, 0, 0); }];
  }
  function shingle(step) {
    const S = sheet(), s = 6100 + step * 53, list = [], names = ['pebGrey', 'pebBrown', 'pebGrey', 'pebBrown', 'pebRed', 'pebPale'];
    for (let y = 0; y < N; y++) for (let x = 0; x < N; x++) S.put(x, y, noise(x, y, 44, 26, s + 1) > .5 ? 'wetgrit' : 'wetgrit2', 2, 0);
    const cell = [9, 10, 12][step], n = FL(N / cell), size = [[4, 6], [5, 9], [7, 13]][step];
    for (let j = 0; j < n; j++) for (let i = 0; i < n; i++) { const x = RD((i + .5 * (j % 2) + (hash2(i, j, s) - .5) * .8) * N / n), y = RD((j + (hash2(i, j, s + 2) - .5) * .8) * N / n), d = noise(x, y, 64, 36, s + 4); if (d < [.52, .46, .42][step]) continue;
      const ww = size[0] + FL((size[1] - size[0] + 1) * Math.pow(hash2(i, j, s + 5), 1.3) * clamp((d - .4) * 5, .4, 1)); list.push(pebble(S, x, y, ww, Math.max(3, RD(ww * .66)), names[FL(hash2(i, j, s + 6) * names.length)])); }
    pile(list); return { S, relief: 1.8 };
  }
  function sand(step) {
    const S = sheet(), s = 6500 + step * 47;
    for (let y = 0; y < N; y++) for (let x = 0; x < N; x++) S.put(x, y, noise(x, y, 90, 34, s + 1) > [.60, .55, .5][step] ? 'sand2' : 'sand', 2, noise(x, y, 90, 34, s + 1) * 2);
    /* a few low ripples: long, two rows, one pale over one a shade down; they lie in families and fade at the ends */
    for (let f = 0; f < [2, 5, 11][step]; f++) { const x0 = hash2(f, 1, s) * N, y0 = hash2(f, 2, s) * N; for (let q = 0; q < 3; q++) { const len = 22 + FL(hash2(f, q + 5, s) * 40), y1 = y0 + q * 9, xs = x0 + (hash2(f, q + 9, s) - .5) * 20;
      for (let d = 0; d < len; d++) { const y = RD(y1 + Math.sin((d / len + hash2(f, 3, s)) * 4) * 2), x = RD(xs + d); S.put(x, y, 'sand', 3); if (d > 3 && d < len - 3) S.put(x, y + 1, 'sand2', 2); } } }
    return { S, relief: 1.2 };
  }
  const MAKE = {
    ledge: (step) => { const S = sheet(); paintSlabs(S, Object.assign({ seed: 4100 + step * 71, names: ['ledge', 'ledge2', 'ledge3'], pale: 1 }, LEDGE[step])); return { S, relief: 1.4 }; },
    shelf: (step) => { const S = sheet(); paintSlabs(S, Object.assign({ seed: 4700 + step * 71, names: ['shelf', 'shelf2', 'shelf'], pale: 0 }, SHELF[step])); return { S, relief: 1.2 }; },
    talus, shingle, sand,
  };
  function floor(key, step) { const f = MAKE[key]; if (!f) throw new Error('coast-11: no ground ' + key); const r = f(step == null ? 1 : step); return { tile: r.S.t, relief: r.relief, key, step }; }
  C.FLOOR = { MAKE, RAMPS: R, SIZE: N }; C.floor = floor;
})(typeof globalThis !== 'undefined' ? globalThis : window);
