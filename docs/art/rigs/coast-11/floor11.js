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
    ledge: ['#6a4334', '#96654c', '#c08a69', '#cf9d7b', '#deb190'], ledge2: ['#603d30', '#875a45', '#b07c5e', '#bf8d6e', '#cf9f7f'], ledge3: ['#705040', '#a0785a', '#cda17a', '#dab08a', '#e6c19d'],
    gap: ['#33291f', '#463930', '#5b4b3f', '#6b594b', '#7d6a5a'],
    rubA: ['#46342b', '#6d4d3b', '#91684f', '#a97e62', '#be9777'], rubB: ['#4a392d', '#785841', '#a07757', '#b68f6d', '#c9a785'], rubC: ['#3f302a', '#614639', '#80594a', '#986f5b', '#af886f'],
    red: ['#42302a', '#6b4535', '#8f5c45', '#a77258', '#bd8c6e'], tan: ['#4a382e', '#765842', '#9b7657', '#b28c6a', '#c6a481'], grey: ['#46403b', '#6c635a', '#8b8176', '#a2978a', '#b6ac9e'],
    shelf: ['#523a30', '#755141', '#977059', '#a67f67', '#b69078'], shelf2: ['#4b352d', '#694a3c', '#87644f', '#95715b', '#a5816a'],
    crackweed: ['#2b2a1c', '#3b3a22', '#4e4d2a', '#626133', '#77763f'], pool: ['#2f4248', '#3d565c', '#4f6c70', '#6c898a', '#94aca8'],
    sand: ['#927652', '#b4976d', '#c9ab80', '#d3b78d', '#dfc69f'], sand2: ['#8c714e', '#ae9168', '#c2a479', '#ccb087', '#d8bf98'],
    wetgrit: ['#4a423b', '#5e544b', '#71665b', '#7e7266', '#8d8073'], wetgrit2: ['#463e38', '#584f47', '#695f55', '#766b60', '#85796d'],
    pebGrey: ['#4d4c49', '#6d6c68', '#8b8983', '#a09e97', '#b5b2aa'], pebBrown: ['#54453a', '#776352', '#97826b', '#ad997f', '#c0ae94'], pebRed: ['#4c342b', '#6e4a3b', '#8e6049', '#a5765c', '#b98d73'], pebPale: ['#6b655c', '#928b7e', '#b3ab9c', '#c6bfb0', '#d6d0c2'],
  };
  Object.assign(R, {
    weedrock: ['#50382e', '#75523f', '#946c55', '#a27b63', '#b28c74'], weedrock2: ['#4a342b', '#6a4a3a', '#86624d', '#94705a', '#a5816a'],
    mud: ['#332c25', '#463d34', '#594e43', '#655a4e', '#73675a'], mud2: ['#302923', '#40372f', '#51473d', '#5d5348', '#6b6054'],
    kelpA: ['#2a2a1f', '#3d3620', '#524722', '#655729', '#7d6a3a'], kelpB: ['#28281f', '#37311e', '#483d20', '#594b25', '#6d5c33'],
    musA: ['#1c2730', '#28303b', '#363b49', '#49536b', '#66738c'], musB: ['#211f24', '#2f2b30', '#3f3a44', '#524f60', '#6f7082'],
    oysA: ['#4a463a', '#69634f', '#858069', '#9d9680', '#b8b097'], oysB: ['#423d2e', '#5c563f', '#746e50', '#8b8365', '#a59c7c'],
    eelA: ['#243b28', '#2f4d2c', '#3e6332', '#4f773a', '#66873f'], eelB: ['#333c25', '#454d29', '#56602d', '#676f35', '#7a7f42'], eelsand: ['#77654d', '#92805f', '#a89471', '#b4a07d', '#c2af8c'], eelsand2: ['#726049', '#8a7859', '#9e8b69', '#aa9775', '#b8a583'],
    mossA: ['#2a1c23', '#3e222d', '#542c3a', '#6a3a46', '#815055'], mossB: ['#2e2220', '#432e28', '#583c33', '#6b4c3e', '#806050'],
  });
  const CLS = { crackweed: 6, pool: 4, weedrock: 3, weedrock2: 3, mud: 4, mud2: 4, kelpA: 6, kelpB: 6, musA: 7, musB: 7, oysA: 7, oysB: 7, eelA: 6, eelB: 6, eelsand: 2, eelsand2: 2, mossA: 6, mossB: 6, ledge: 3, ledge2: 3, ledge3: 3, gap: 3, rubA: 3, rubB: 3, rubC: 3, red: 3, tan: 3, grey: 3, shelf: 3, shelf2: 3, sand: 2, sand2: 2, wetgrit: 3, wetgrit2: 3, pebGrey: 3, pebBrown: 3, pebRed: 3, pebPale: 3 };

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
    /* the plates part along their joints: a crack two or three texels wide, sand lying in one stretch of it and weed in the next,
       and here and there it closes. A shaded edge above, so the crack is a cut and not a painted line */
    if (o.open) for (let y = 0; y < N; y++) for (let x = 0; x < N; x++) {
      const q = at(x, y); let near = 9; for (const [dx, dy, d] of [[1, 0, 1], [0, 1, 1], [-1, 0, 2], [0, -1, 2], [0, -2, 3]]) if (at(x + dx, y + dy) !== q) near = Math.min(near, d);
      const wide = noise(x, y, 34, 26, s + 50), what = noise(x, y, 22, 18, s + 51); if (near > (wide > .56 ? 3 : 2) || wide < o.open) continue;
      const top = at(x, y - 2) !== at(x, y - 1) || at(x, y - 1) !== q; S.put(x, y, what > .54 ? 'sand' : what < .45 ? 'crackweed' : 'gap', what > .54 ? (top && near > 1 ? 1 : 2) : what < .45 ? (hash2(FL(x / 2), FL(y / 2), s + 52) > .6 ? 3 : 2) : 1, -.6);
    }
    /* small pools where the sea was left standing: an uneven rim, never a slab's own outline */
    for (let k = 0; k < (o.pools || 0); k++) { const cx = hash2(k, 1, s + 60) * N, cy = (k + .2 + .6 * hash2(k, 2, s + 60)) * N / o.pools, rx = 13 + 11 * hash2(k, 3, s + 60), ry = rx * (.42 + .16 * hash2(k, 4, s + 60));
      const inPool = (x, y) => { const dx = x - cx, dy = y - cy; return Math.hypot(dx / rx, dy / ry) + (noise(x, y, 13, 9, s + 61, 2) - .5) * 1.5 < 1; };
      for (let y = FL(cy - 24); y < cy + 24; y++) for (let x = FL(cx - 40); x < cx + 40; x++) { if (!inPool(x, y)) { if (inPool(x, y - 1)) S.band(x, y, 3); continue; }
        const edge = !inPool(x, y - 1) || !inPool(x, y - 2), glint = noise(x, y, 18, 4, s + 62, 1) > .66; S.put(x, y, 'pool', edge ? 0 : !inPool(x - 1, y) ? 1 : glint ? 3 : 2, -.8); } }
    /* a few long cracks. Each runs mostly one way in stairs, forks at most once, and stops */
    for (let c = 0; c < o.cracks; c++) {
      let x = FL(hash2(c, 1, s + 40) * N), y = FL(hash2(c, 2, s + 40) * N); const len = 46 + FL(hash2(c, 3, s + 40) * 60), dx = hash2(c, 4, s + 40) < .5 ? 1 : -1, sl = .25 + hash2(c, 5, s + 40) * .5, dy = hash2(c, 6, s + 40) < .75 ? 1 : -1; let e = 0;
      for (let q = 0; q < len; q++) { if (q % 23 > 19) { x += dx; continue; } S.band(x, y, 1); e += sl * (.4 + 1.2 * hash2(FL(q / 7), c, s + 41)); if (e >= 1) { e -= 1; y += dy; S.band(x, y, 1); } x += dx; }
    }
    return m;
  }
  const LEDGE = [{ cols: 4, rows: 5, merge: .30, levels: 2, rise: 2, joint: .7, cracks: 1, open: .46, pools: 0 }, { cols: 4, rows: 6, merge: .30, levels: 3, rise: 2, joint: .8, cracks: 2, open: .42, pools: 0 }, { cols: 5, rows: 7, merge: .28, levels: 4, rise: 2, joint: .85, cracks: 3, open: .38, pools: 2 }];
  const SHELF = [{ cols: 3, rows: 4, merge: .4, levels: 2, rise: 1, joint: .6, cracks: 1, open: .48, pools: 0 }, { cols: 3, rows: 5, merge: .36, levels: 2, rise: 2, joint: .7, cracks: 1, open: .44, pools: 0 }, { cols: 4, rows: 6, merge: .32, levels: 3, rise: 2, joint: .8, cracks: 2, open: .40, pools: 2 }];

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
    const cell = [7.4, 8.4, 10.6][step], n = FL(N / cell), size = [[4, 6], [5, 9], [7, 13]][step];
    for (let j = 0; j < n; j++) for (let i = 0; i < n; i++) { const x = RD((i + .5 * (j % 2) + (hash2(i, j, s) - .5) * .8) * N / n), y = RD((j + (hash2(i, j, s + 2) - .5) * .8) * N / n), d = noise(x, y, 64, 36, s + 4), few = d < [.51, .47, .42][step]; if (few && hash2(i, j, s + 7) < .12) continue;
      /* stones lie everywhere: where the big ones thin out the beds between are small gravel, never a bare floor */
      const ww = few ? 3 + FL(hash2(i, j, s + 5) * 4) : size[0] + FL((size[1] - size[0] + 1) * Math.pow(hash2(i, j, s + 5), 1.3) * clamp((d - .4) * 5, .4, 1)); list.push(pebble(S, x, y, ww, Math.max(3, RD(ww * .66)), names[FL(hash2(i, j, s + 6) * names.length)])); }
    const g = 40; for (let j = 0; j < g; j++) for (let i = 0; i < g; i++) if (hash2(i, j, s + 11) < .5) { const x = RD((i + hash2(i, j, s + 12)) * N / g), y = RD((j + hash2(i, j, s + 13)) * N / g); list.push(pebble(S, x, y, 3, 2, names[FL(hash2(i, j, s + 14) * 5)])); }
    pile(list); return { S, relief: 1.8 };
  }
  function sand(step) {
    const S = sheet(), s = 6500 + step * 47;
    /* damp lies in long low tongues, many and alike: one large patch of its own shape is found again every 8 m */
    const damp = (x, y) => noise(x, y, 64, 9, s + 1, 1) * .8 + noise(x, y, 21, 7, s + 2, 1) * .2;
    for (let y = 0; y < N; y++) for (let x = 0; x < N; x++) { const v = damp(x, y); S.put(x, y, v > [.66, .64, .60][step] ? 'sand2' : 'sand', 2, v * 2); }
    /* a few low ripples: long, two rows, one pale over one a shade down; they lie in families, spread over the tile, and fade at the ends */
    const fam = [3, 6, 12][step], cols = [2, 2, 3][step], rows = Math.ceil(fam / cols);
    for (let f = 0; f < fam; f++) { const x0 = (f % cols + .15 + .7 * hash2(f, 1, s)) * N / cols, y0 = (FL(f / cols) + .1 + .6 * hash2(f, 2, s)) * N / rows, n = 1 + FL(hash2(f, 4, s) * 3); for (let q = 0; q < n; q++) { const len = 18 + FL(hash2(f, q + 5, s) * 34), y1 = y0 + q * 8 + hash2(f, q + 20, s) * 3, xs = x0 + (hash2(f, q + 9, s) - .5) * 26;
      for (let d = 0; d < len; d++) { const y = RD(y1 + Math.sin((d / len + hash2(f, 3, s)) * 4) * 2), x = RD(xs + d); S.put(x, y, 'sand', 3); if (d > 3 && d < len - 3) S.put(x, y + 1, 'sand2', 2); } } }
    return { S, relief: 1.2 };
  }
  /* ----------------------------------------------------------------------------------- weed and shellfish
     Each is CLUMPS with calm ground between, told apart by the shape of one plant or shell and by its colour. */
  const ground = (S, a, b, sx, sy, s) => { for (let y = 0; y < N; y++) for (let x = 0; x < N; x++) { const v = noise(x, y, sx, sy, s); S.put(x, y, v > .5 ? a : b, 2, v * 1.5); } };
  const near = (X, Y, m) => X > -m && X < N + m && Y > -m && Y < N + m;
  /* spots on a jittered grid, kept where a slow field is high: that is what makes clumps and gaps */
  function spots(cx, cy, s, sx, sy, keep, f) { const n = RD(N / cx), m = RD(N / cy); for (let j = 0; j < m; j++) for (let i = 0; i < n; i++) { const x = RD((i + .5 * (j % 2) + (hash2(i, j, s) - .5) * .7) * N / n), y = RD((j + (hash2(i, j, s + 2) - .5) * .7) * N / m), v = noise(x, y, sx, sy, s + 4); if (v > keep) f(x, y, clamp((v - keep) * 6, 0, 1), hash2(i, j, s + 6), s + j * 97 + i * 13); } }
  const thing = (x, y, m, draw) => [x, y, (ox, oy) => { if (near(x + ox, y + oy, m)) draw(x + ox, y + oy); }];
  /* rockweed: long straps that spring from one hold, bend over it and lie downhill, combed one way by the ebb (down and a little
     east, as the standing weed of the shore plant kit lies). The same soft tussock as the grass edge's, in the weed's own tones */
  function drape(S, x, y, ww, hh, name, s) {
    return thing(x, y, 70, (X, Y) => { const x0 = X - (ww >> 1), top = Y - hh, px = new Map(); C.LIP.tussock((a, b, k) => px.set((b + 512) * 4096 + a + 1024, k), x0, top, ww, hh, 4, (a, b) => a === 0 && b === 1 ? 1.15 : hash2(a, b, s));
      for (const c of px.keys()) { const a = c % 4096 - 1024, b = FL(c / 4096) - 512; if (inside(a + 1, b + 2)) S.band(a + 1, b + 2, 1); }
      for (const [c, k] of px) { const a = c % 4096 - 1024, b = FL(c / 4096) - 512; if (inside(a, b)) S.put(a, b, name, k); } });
  }
  function rockweed(step) {
    const S = sheet(), s = 7100 + step * 43, list = []; ground(S, 'weedrock', 'weedrock2', 60, 40, s + 1);
    spots([34, 30, 27][step], [21, 18, 16][step], s, 74, 56, [.53, .40, .22][step], (x, y, v, z, q) => { const ww = RD([18, 26, 30][step] + 24 * z * (.4 + .6 * v)); list.push(drape(S, x, y, ww, RD(ww * (.52 + .16 * hash2(1, 9, q))), hash2(2, 9, q) < .6 ? 'kelpA' : 'kelpB', q)); });
    pile(list); calm(S, 2); return { S, relief: 1.8 };
  }
  /* one mussel: a dark drop, blunt at one end, with one long pale glint; they sit shoulder to shoulder, tipped two ways */
  function mussel(S, x, y, ww, name, s) {
    return thing(x, y, 16, (X, Y) => { const hh = RD(ww * .56) + 1, flip = hash2(1, 1, s) < .5, tip = hash2(2, 1, s) < .5 ? 1 : 0;
      for (let e = -1; e < hh + 1; e++) for (let d = 0; d < ww; d++) { const u = flip ? 1 - (d + .5) / ww : (d + .5) / ww, half = hh / 2 * Math.sqrt(Math.max(0, 1 - Math.pow((u - .42) / (u < .42 ? .44 : .60), 2))), c = hh / 2 + (tip ? (u - .5) * 2 : 0), v = e + .5 - c; const px = X - (ww >> 1) + d, py = Y - hh + e; if (!inside(px, py)) continue; if (Math.abs(v) <= half) S.put(px, py, name, v < -half * .25 ? (u > .22 && u < .62 && v < -half * .3 ? 4 : 3) : v > half * .4 ? 1 : 2, 1.6 - v * .1); else if (v > half && v < half + 1.6 && u > .1 && u < .9) S.put(px, py, 'mud2', 0, 0); } });
  }
  function musselbed(step) {
    const S = sheet(), s = 7400 + step * 43, list = []; ground(S, 'mud', 'mud2', 70, 44, s + 1);
    spots(10, 6.4, s, 66, 48, [.555, .455, .34][step], (x, y, v, z, q) => list.push(mussel(S, x, y, 9 + FL(z * 4), hash2(3, 9, q) < .72 ? 'musA' : 'musB', q)));
    pile(list); return { S, relief: 1.6 };
  }
  /* one oyster: a thick pale shell standing half on edge, its lip broken, a dark side to the right */
  function oyster(S, x, y, ww, name, s) {
    return thing(x, y, 22, (X, Y) => { const hh = RD(ww * (.72 + .3 * hash2(1, 1, s)));
      for (let d = 0; d < ww; d++) { const u = (d + .5) / ww * 2 - 1, top = RD(hh * (1 - .55 * u * u) - (hash2(FL(d / 3), 2, s) < .4 ? 2 : 0)), bot = Math.abs(u) > .7 ? 2 : 0; for (let e = bot; e < top; e++) { const px = X - (ww >> 1) + d, py = Y - e; if (inside(px, py)) S.put(px, py, name, d > ww * .72 ? 1 : e > top - 3 && hash2(4, 1, s) < .5 ? 4 : e > hh * .42 ? 3 : 2, 1.4 + e / hh * 2); } }
      for (let d = 2; d < ww + 1; d++) for (let k = 1; k < 3; k++) if (inside(X - (ww >> 1) + d, Y + k)) S.band(X - (ww >> 1) + d, Y + k, k > 1 ? 1 : 0, 0); });
  }
  function oysterreef(step) {
    const S = sheet(), s = 7700 + step * 43, list = []; ground(S, 'mud', 'mud2', 70, 44, s + 1);
    spots([15, 13, 12][step], [10, 8.6, 8][step], s, 72, 52, [.565, .49, .38][step], (x, y, v, z, q) => list.push(oyster(S, x, y, 9 + FL(z * 7 + v * 3), hash2(3, 9, q) < .62 ? 'oysA' : 'oysB', q)));
    pile(list); return { S, relief: 1.8 };
  }
  /* eelgrass: long flat ribbons from one root, three pixels wide, all bent over the same way by the last of the tide */
  function shoot(S, x, y, n, len, name, s) {
    return thing(x, y, 60, (X, Y) => { for (let d = -n * 2; d < n * 2 + 3; d++) for (let k = 0; k < 2; k++) if (inside(X + d + 2, Y + k)) S.band(X + d + 2, Y + k, 1);
      const order = [...Array(n).keys()].sort((p, q) => hash2(p, 7, s) - hash2(q, 7, s));
      for (const j of order) { const u = n > 1 ? j / (n - 1) * 2 - 1 : 0, L = len * (.62 + .44 * hash2(j, 1, s)) * (1 - .18 * u * u), bend = 7 + u * 7 + 4 * hash2(j, 2, s), b0 = hash2(j, 3, s) < .28 ? 3 : 2; for (let k = 0; k < L; k++) { const t = k / L, px = X + RD(u * n * 1.5 + bend * t * t), py = Y - k, wd = L - k < 3 ? 2 : 3; for (let q = 0; q < wd; q++) if (inside(px + q, py)) S.put(px + q, py, name, q === 2 && j % 3 ? 1 : t < .16 ? 1 : b0, 1 + t * 1.6); } } });
  }
  /* a pixel like none of the eight round it takes the look of the one most of them share */
  function calm(S, times) {
    const t = S.t, key = (i) => t.pal[i] * 8 + t.band[i];
    for (let r = 0; r < times; r++) { const k0 = new Int32Array(N * N); for (let i = 0; i < N * N; i++) k0[i] = key(i);
      for (let y = 0; y < N; y++) for (let x = 0; x < N; x++) { const i = y * N + x, c = new Map(); let same = 0; for (let b = -1; b < 2; b++) for (let a = -1; a < 2; a++) { if (!a && !b) continue; const j = w(y + b) * N + w(x + a), v = k0[j]; if (v === k0[i]) same++; c.set(v, (c.get(v) || 0) + 1); } if (same > 1) continue; let best = k0[i], n = 0; for (const [v, m] of c) if (m > n) { n = m; best = v; } t.pal[i] = best >> 3; t.band[i] = best & 7; } }
  }
  function eelgrass(step) {
    const S = sheet(), s = 8010 + step * 43, list = []; ground(S, 'eelsand', 'eelsand2', 90, 40, s + 1);
    spots([21, 19, 20][step], [17, 15, 16][step], s, 80, 56, [.50, .42, .33][step], (x, y, v, z, q) => list.push(shoot(S, x, y, 4 + FL(z * 2 + v * 1.6), [16, 21, 25][step] + z * 7, hash2(3, 9, q) < .66 ? 'eelA' : 'eelB', q)));
    pile(list); calm(S, 2 + step); return { S, relief: 1.6 };
  }
  /* irish moss: low round cushions with a frilled edge, wine-red, some gone brown */
  function cushion(S, x, y, ww, name, s) {
    return thing(x, y, 30, (X, Y) => { const hh = RD(ww * .60), n = Math.max(3, RD(ww / 5));
      for (let d = 0; d < ww; d++) { const u = (d + .5) / ww * 2 - 1, j = FL(d / ww * n), f = (d / ww * n) % 1, fr = Math.abs(f - .5) < .32 ? 1 : 0, top = RD(hh * Math.sqrt(1 - u * u * .86)) + fr, bot = Math.abs(u) > .8 ? 2 : fr ? -1 : 0;
        for (let e = bot; e < top; e++) { const px = X - (ww >> 1) + d, py = Y - e, v = e / hh; if (!inside(px, py)) continue; let b = u + v * -.5 > .42 ? 1 : v > .62 && u < .45 ? 3 : 2; if (v > .74 && u < .1 && u > -.75 && hash2(j, 4, s) < .6 && fr) b = 4; if (v < .16) b = 1; if (!fr && v < .5) b = Math.min(b, 1); S.put(px, py, name, b, 1 + v * 1.8); }
        if (Math.abs(u) < .9) for (let k = 1; k < 3; k++) if (inside(X - (ww >> 1) + d + 1, Y + k)) S.band(X - (ww >> 1) + d + 1, Y + k, k > 1 ? 1 : 0, 0); } });
  }
  function irishmoss(step) {
    const S = sheet(), s = 8300 + step * 43, list = []; ground(S, 'shelf', 'shelf2', 60, 40, s + 1);
    spots([19, 16, 15][step], [11, 9, 8][step], s, 70, 50, [.52, .43, .28][step], (x, y, v, z, q) => list.push(cushion(S, x, y, 11 + FL(z * 9 + v * 6), hash2(3, 9, q) < .74 ? 'mossA' : 'mossB', q)));
    pile(list); return { S, relief: 1.6 };
  }
  const MAKE = {
    ledge: (step) => { const S = sheet(); paintSlabs(S, Object.assign({ seed: 4100 + step * 71, names: ['ledge', 'ledge2', 'ledge3'], pale: 1 }, LEDGE[step])); return { S, relief: 1.4 }; },
    shelf: (step) => { const S = sheet(); paintSlabs(S, Object.assign({ seed: 4700 + step * 71, names: ['shelf', 'shelf2', 'shelf'], pale: 0 }, SHELF[step])); return { S, relief: 1.2 }; },
    talus, shingle, sand, rockweed, musselbed, oysterreef, eelgrass, irishmoss,
  };
  function floor(key, step) { const f = MAKE[key]; if (!f) throw new Error('coast-11: no ground ' + key); const r = f(step == null ? 1 : step); return { tile: r.S.t, relief: r.relief, key, step }; }
  C.FLOOR = { MAKE, RAMPS: R, SIZE: N }; C.floor = floor;
})(typeof globalThis !== 'undefined' ? globalThis : window);
