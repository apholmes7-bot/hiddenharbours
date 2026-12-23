/* COAST RIG 11, part 6: LOW GROUND TO HIGH GROUND. Standing pieces for the lower end of a cliff and for a bank, and the steps
   of a path that climbs one.

     b = CoastRig11.bank('Bank4', {skin: 'red' | 'tan' | 'soil', variant: 0..3, mirror, tide, season})
     -> {w, h, pivot: [x, y], top, half, albedo, unlit, mask, normal}        four RGBA maps, as joins11.js gives

   ONE RULE: the drop is drawn at the walls' own scale, 24.5 pixels a metre, with the foot on the floor. Bank2 is a 2 m drop and
   Bank65 a 6.5 m one. Take the height nearest the real drop, set the foot point on the floor, and let the brow fall where it falls.

   Variants. A and B stand in a bank that faces the screen: their ends are plain and lie over each other. C and D stand where the bank
   turns away: one side is open. It turns to the light and carries a rim of long grass that runs back up the screen. Mirrored, the
   open side is on the right and in shade. A mirrored A or B is another shape. So a bank that runs up the screen is a flight of C and D,
   each nearer one standing out past the last, and a cliff's end is the same flight in falling heights.

   The stone is not redrawn here. A piece is cut out of the wall's own face (or the soil's), rows counted from the brow, so
   its beds run on into the wall beside it. Only its sides, its grass and its foot are new. */
(function (root) {
  'use strict';
  const C = root.CoastRig11 = root.CoastRig11 || {}, P = root.PxLang, T = C.STONE, B = C.BLOCK, J = C.JOINS;
  if (!T || !B || !J || !C.LIP) throw new Error('banks11.js: load stone11.js, block11.js, soil11.js, lip11.js and joins11.js first');
  const { hash2, clamp } = P, FL = Math.floor, RD = Math.round, PXM = .766 * 32;
  const TOP = 62, UNDER = 16, W = 132, BACK = 44, hx = (h) => parseInt(h.slice(1), 16);
  /* w: width at the brow. open: the left side stands free. rim: rows of grass rim up its open side */
  const SHAPE = [{ w: 112 }, { w: 84 }, { w: 78, open: 1, rim: 16 }, { w: 54, open: 1, rim: 40 }];
  const FORMS = {};
  [2, 3, 4, 5, 6.5, 8, 9.5].forEach((m, i) => { const px = RD(m * PXM); FORMS['Bank' + String(m).replace('.', '')] = { metres: m, px, cell: [W, TOP + px + UNDER], seed: 3001 + i * 97, role: 'bank', skins: m > 7 ? ['red', 'tan'] : ['red', 'tan', 'soil'] }; });
  [2, 3, 4, 5].forEach((m, i) => { const px = RD(m * PXM); FORMS['Steps' + m] = { metres: m, px, cell: [W, TOP + px + UNDER], seed: 3701 + i * 89, role: 'path steps', steps: 1, skins: ['soil'] }; });
  [2, 3, 4, 5].forEach((m, i) => { const px = RD(m * PXM); FORMS['Brook' + m] = { metres: m, px, cell: [W, TOP + px + UNDER], seed: 3911 + i * 83, role: 'brook steps', steps: 2, skins: ['red', 'tan'] }; });

  /* the two that show a drop facing AWAY from the screen. Edge: the brow seen from behind, foot point on the brow itself. Rise: a path that climbs toward you,
     foot point at its near, high end; it is as long as the ground it crosses, not as tall as the drop */
  [2, 4].forEach((m, i) => { FORMS['Edge' + m] = { metres: m, px: BACK, cell: [W, TOP + BACK + UNDER], seed: 4201 + i * 79, role: 'edge from behind', steps: 3, back: 1, skins: ['soil'] }; });
  [2, 3, 4].forEach((m, i) => { const px = RD(m * 36); FORMS['Rise' + m] = { metres: m, px, cell: [W, TOP + px + UNDER], seed: 4457 + i * 73, role: 'path steps from behind', steps: 4, back: 1, skins: ['soil'] }; });

  /* the wall's own face, kept: colour row and band, and the way each texel looks */
  const faces = {}, faceOf = (skin, a) => { const k = skin + a; if (!faces[k]) { const ch = C.face(skin, a, 'wall').ch; faces[k] = { i: ch._index, n: ch._normal }; } return faces[k]; };
  /* an edge that breaks sideways again and again: runs of 7 to 26 rows, each at least two pixels off the last, never one ruled line */
  function breaks(seed, amp, m) { const e = new Int8Array(m); let y = 0, k = 0, was = 0; while (y < m) { const l = 7 + FL(hash2(k, 1, seed) * 20); let v = RD((hash2(k, 2, seed) - .5) * amp); if (Math.abs(v - was) < 2) v = was + (was > 0 ? -2 : 2); was = v; for (let q = 0; q < l && y < m; q++) e[y++] = v; k++; } return e; }

  /* long grass along an edge that runs up the screen, seen from above: a ragged roll, and here and there a lock that falls out over the
     drop. e(y): the edge, out: which way the drop lies (-1 left, 1 right), G: five colours */
  function fringe(rgb, e, y0, y1, out, G, s) {
    const lit = out < 0, len = y1 - y0, put = (y, d, k) => rgb(e(y) + out * d, y, G[k]);        /* d: pixels out over the drop, below 0 on the turf */
    for (let y = y0; y < y1; y++) { const f = clamp((y - y0) / 10, .25, 1), a = RD((3 + hash2(FL((y - y0) / 7), 1, s) * 4) * f), b = RD((hash2(FL((y - y0) / 5), 2, s) * 3) * f), v = hash2(FL((y - y0) / 11), 3, s); for (let d = -a; d <= b; d++) put(y, d, d === b ? (lit ? 2 : 0) : d > b - 3 ? (lit && v < .5 ? 3 : 1) : 2); }
    for (let y = y0 + 6 + FL(hash2(1, 4, s) * 8), i = 0; y < y1 - 4; i++) { const h = 7 + FL(hash2(i, 5, s) * 7), r = 4 + FL(hash2(i, 6, s) * 4), w = 3 + FL(hash2(i, 7, s) * 2); for (let k = 0; k < h; k++) { const u = k / (h - 1), c = RD(r * Math.sqrt(u)), wd = Math.max(2, RD(w * (1.1 - .5 * u))); for (let q = 0; q < wd; q++) put(y + k, c - q + 1, k < 3 ? (lit ? 4 : 3) : u > .75 ? 1 : q === 0 ? (lit ? 3 : 1) : 2); } y += h + 4 + FL(hash2(i, 8, s) * 14); }
  }

  function paint(im, F, o) {
    const S = SHAPE[o.variant], s = o.seed, H = F.px, m = o.mirror, X = (x) => m ? W - 1 - x : x, r = (a, b) => hash2(a, b, s), soilSkin = o.skin === 'soil';
    const x0 = (W - S.w) >> 1, x1 = x0 + S.w, eL = breaks(s + 1, 9, H), eR = breaks(s + 2, 9, H), eT = breaks(s + 3, 7, H), f = faceOf(o.skin, S.open ? (m ? 'SE' : 'SW') : 'S'), at0 = FL(r(1, 1) * 384);
    const crest = (x) => RD((hash2(FL(x / 9), 5, s) - .5) * 3), toe = (x) => H + RD((hash2(FL(x / 7), 6, s) - .6) * 4) - (x < x0 + 4 || x > x1 - 5 ? 2 : 0);
    const A = (y) => x0 + eL[y] - (S.open ? RD(5 * y / H) : 0), Z = (y) => x1 + eR[y], side = (y) => S.open ? clamp(5 + RD(H / 26), 7, 11) + RD(eT[y] * .8) : 0;
    /* 1 the face, and its open side: the same stone a step lighter where it turns to the light, two darker where it turns away */
    for (let y = 0; y < H + 3; y++) { const v = Math.min(y, H - 1); for (let x = A(v); x < Z(v); x++) { if (y < crest(x) || y >= toe(x)) continue;
      const q = (y * 384 + ((at0 + (m ? -x : x)) % 384 + 384) % 384) * 4, row = f.i[q], fam = row < 6 ? 0 : row < 12 ? 6 : -1, sd = x < A(v) + side(v); let tr = fam < 0 ? 0 : row - fam - 3, bs = row - tr - 3, bd = f.i[q + 1], nx = f.n[q] / 127.5 - 1, ny = 1 - f.n[q + 1] / 127.5; const nz = Math.max(.3, f.n[q + 2] / 127.5 - 1); nx /= nz; ny /= nz;
      if (sd && m) { if (fam < 0) bd = Math.max(0, bd - 1); else tr -= 2; nx = .5; ny = .05; } else if (sd) { if (fam < 0) bd = Math.min(4, bd + 1); else tr += 1; nx = -.35; ny = -.06; }
      im.set(X(x), TOP + y, bs, tr, bd, nx, ny, .5, sd ? 1 : 3); } }
    /* 2 the soil under the turf, as the wall's grass edge has it: thinner on a low bank, with a broken foot and a shade under it */
    const G = C.LIP_SEASONS ? C.LIP_SEASONS[o.season].grass : C.LIP.SUMMER, grass = G.map(hx), soil = C.LIP.SOIL.map(hx), stone = C.LIP.STONE.map(hx), deep = clamp(H * .27, 13, 34), n = im.n;
    const rgb = (x, y, c, up) => { const u = X(x); if (!im.inb(u, y)) return; im.set(u, y, 6, 0, 2, up ? -.05 : -.02, up ? -.34 : 0, .55, up ? 6 : 4); im.rgb[y * n + u] = c; };
    const on = (x, y) => im.inb(X(x), y) && im.a[y * n + X(x)], dark = (x, y, k) => { const i = y * n + X(x); if (!on(x, y)) return; if (im.rgb[i] >= 0) im.rgb[i] = soil[0]; else { im.f.tr[i] = clamp(im.f.tr[i] - k, -3, 2); im.f.bd[i] = Math.max(1, im.f.bd[i] - 1); im.f.nx[i] = .1; im.f.ny[i] = .2; } };
    const wide = P.fbmP, ap = (x) => RD(deep * (.62 + .7 * wide(x / 132, .5, 2, 1, s + 9, 2)) + (hash2(FL(x / 11), 8, s) - .5) * 9 + (hash2(FL(x / 5), 9, s) - .5) * 4);
    for (let x = x0 - 8; x < x1 + 6; x++) { const d = Math.max(7, ap(x)); for (let k = 0; k < d; k++) if (on(x, TOP + k)) { const v = wide((x + 40) / 132, k / 60, 4, 3, s + 11, 2); rgb(x, TOP + k, soil[k > d - 3 ? 1 : k > d * .3 && v > .56 ? 3 : k < d * .3 && v < .44 ? 1 : 2]); } dark(x, TOP + d, 2); dark(x, TOP + d + 1, 2); dark(x, TOP + d + 2, 1); }
    /* the open side's soil is lit or shaded with it */
    if (S.open) for (let y = 0; y < H; y++) for (let x = A(y); x < A(y) + side(y); x++) { const i = (TOP + y) * n + X(x), c = im.rgb[i]; const k = soil.indexOf(c); if (on(x, TOP + y) && k > 0) im.rgb[i] = soil[clamp(k + (m ? -1 : 1), 0, 4)]; }
    for (let q = 0; q < (H > 90 ? 3 : 2); q++) { const w = 5 + FL(r(q, 21) * 6), h = 4 + FL(r(q, 22) * 3), sx = x0 + 12 + FL(r(q, 23) * (S.w - 30)), sy = TOP + 8 + FL(r(q, 24) * Math.max(3, deep - 14)); for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { if (Math.min(x, w - 1 - x) + Math.min(y, h - 1 - y) < 1) continue; const u = m ? w - 1 - x : x; if (on(sx + x, sy + y)) rgb(sx + x, sy + y, stone[y < h * .4 && u < w * .8 ? 2 : y > h - 2 || u > w * .8 ? 0 : 1]); } }
    /* 3 the turf: a roll of sod along the brow, then two to four heavy clumps, back to front */
    const sod = (x) => 2 + FL(hash2(FL(x / 9), 12, s) * 4), up = (x) => 1 + FL(hash2(FL(x / 7), 13, s) * 3);
    for (let x = A(0) - 1; x < Z(0) + 1; x++) { const d = sod(x), u = up(x); for (let k = -u; k < d; k++) rgb(x, TOP + k, grass[k === -u ? 3 : k > d - 3 ? 1 : 2], k < 1); for (let k = 0; k < 4; k++) dark(x, TOP + d + k, k < 2 ? 2 : 1); }
    const clump = (cx, y, w, h, rise, q) => { const px = new Map(), a = RD(cx - w / 2); C.LIP.tussock((x, Y, k) => px.set(Y * 512 + x + 128, k), a, y, w, h, rise, (i, j) => hash2(q * 31 + i, j, s + 64));
      const low = new Map(); for (const c of px.keys()) { const x = c % 512 - 128, Y = FL(c / 512); low.set(x, Math.max(low.has(x) ? low.get(x) : -99, Y)); }
      for (const [x, Y] of low) for (let k = Math.max(y + 2, Y - 3); k < Y + 3; k++) { const i = k * n + X(x + (m ? -2 : 2)); if (on(x + (m ? -2 : 2), k) && !grass.includes(im.rgb[i])) dark(x + (m ? -2 : 2), k, 1); }
      for (const [c, k] of px) { const x = c % 512 - 128, Y = FL(c / 512); rgb(m ? 2 * a + w - x : x, Y, grass[k], Y < y); } };
    const hang = clamp(H * .24, 11, 34), cl = []; let cx = x0 + 4 + r(1, 30) * 10, q = 0; while (cx < x1 - 12) { const big = r(q, 31) < .42, w = RD(big ? 32 + r(q, 32) * 22 : 15 + r(q, 32) * 12), ww = Math.min(w, x1 + 3 - cx); if (ww > 11) cl.push([cx + ww / 2, ww, RD(hang * (big ? .75 + .45 * r(q, 33) : .4 + .4 * r(q, 33))), 3 + FL(r(q, 34) * 4), q]); cx += ww + 5 + Math.pow(r(q, 35), 1.4) * 34; q++; }
    /* the rim: the same long grass along the side that runs back up the screen */
    if (S.open) fringe((x, y, c) => rgb(x, TOP + y, c, 1), (y) => A(0) + 1 + RD((hash2(FL((y + 200) / 9), 41, s) - .5) * 3), -S.rim, 3, -1, m ? [grass[0], grass[1], grass[1], grass[2], grass[3]] : grass, s + 42);
    cl.sort((a, b) => a[2] - b[2]).forEach(c => clump(c[0], TOP, c[1], c[2], c[3], c[4]));
    /* 4 the foot: dark where it stands on the floor, and what came down lying against it */
    for (let x = 1; x < W - 1; x++) { let y = im.m - 1; while (y > TOP && !im.a[y * n + x]) y--; if (y <= TOP) continue; for (let k = 0; k < 2; k++) { const i = (y - k) * n + x; if (im.rgb[i] < 0) { im.f.bd[i] = k ? 1 : 0; im.f.nx[i] = .1; im.f.ny[i] = .2; im.f.cv[i] = .3; } } }
    const peb = (x, y, p) => im.set(x, y, 18, 0, p === B.TOP ? 3 : p === B.FRONT ? 2 : 1, p === B.SIDE ? .28 : -.05, p === B.TOP ? -.5 : 0, .6, 4), lump = (x, foot, w, h, z) => { if (!soilSkin) return im.boulder(X(x), foot, w, h, z); im.foot(X(x) - (w >> 1) + 1, w - 1, foot); B.boulder(peb, X(x), foot, w, h, z); };
    const N = soilSkin ? 4 : 3, spread = S.w - 16; for (let i = 0; i < N; i++) { const big = !soilSkin && (S.open ? i === 0 : r(i, 51) < .4), w = big ? 17 + FL(r(i, 52) * 11) : 7 + FL(r(i, 52) * 7), x = S.open && i < 2 ? x0 + 2 + i * 14 + r(i, 53) * 8 : x0 + 8 + (i + r(i, 53)) * spread / N; lump(clamp(RD(x), 16, W - 17), TOP + H + 3 + FL(r(i, 54) * 6), w, RD(w * .66), s + 80 + i); }
  }

  /* a worn path that climbs the bank in steps. Each step is a tread of trodden earth and a riser of set stones, and the cheeks of the
     cut keep the bank's own soil: the left one in shade, the right one lit. It lies on the ground: people walk on it */
  const PATH = ['#54483b', '#775f47', '#8d6c4d', '#a07a56', '#b18a63'].map(hx);
  function climb(im, F, o) {
    const s = o.seed, H = F.px, n = im.n, w0 = o.variant < 2 ? 62 : 84, N = Math.max(3, RD(H / 15)), rgb = (x, y, c, nx, ny) => { if (!im.inb(x, y)) return; im.set(x, y, 6, 0, 2, nx, ny, .55, 2); im.rgb[y * n + x] = c; }, soil = C.LIP.SOIL.map(hx), stone = C.LIP.STONE.map(hx), r = (a, b) => hash2(a, b, s);
    const eL = breaks(s + 1, 7, H + 30), eR = breaks(s + 2, 7, H + 30), G = (C.LIP_SEASONS ? C.LIP_SEASONS[o.season].grass : C.LIP.SUMMER).map(hx), at = (y, k) => W / 2 + (k ? 1 : -1) * (w0 / 2 + 3 * y / H) + (k ? eR : eL)[clamp(RD(y) + 8, 0, H + 29)] * .6;
    if (F.steps === 2) {                                                      /* a brook's way down: ledges of broken stone, back to front. The water is the game's */
      for (let y = -4; y < H; y++) for (let x = RD(at(y, 0)); x < at(y, 1); x++) im.set(x, TOP + y, 0, -2, 1, .05, .1, .3, 0);
      const M = Math.max(2, RD(H / 27)), cut = [0]; for (let i = 1; i < M; i++) cut.push(RD((i + (r(i, 11) - .5) * .5) * H / M)); cut.push(H);
      for (let i = 0; i < M; i++) {                                           /* one ledge: a lit top that tips and breaks, and a front of two to four rough planes in different tones */
        const y0 = cut[i], y1 = cut[i + 1], a = RD(at(y0, 0)) - 2, z = RD(at(y0, 1)) + 2, tone = im.tier(s + i * 7), tip = (r(i, 12) - .5) * 9; let x = a, q = 0;
        while (x < z) { let w = 14 + FL(r(i * 9 + q, 13) * 22); if (z - x - w < 12) w = z - x; const out = FL(r(i * 9 + q, 14) * 7), t0 = clamp(tone + FL(r(i * 9 + q, 15) * 3) - 1, -3, 1), top = 5 + FL(r(i * 9 + q, 16) * 6), back = r(i * 9 + q, 17) < .3 ? 1 : 0, e = breaks(s + i * 50 + q, 5, 90);
          for (let X2 = 0; X2 < w + 2; X2++) { const yt = y0 + RD(tip * ((x + X2 - a) / (z - a) - .5)) + RD((hash2(FL((x + X2) / 6), i, s + 3) - .5) * 3); for (let y = yt; y < y1 + 5 + out - back * 3 && y < H; y++) { const d = X2 + e[clamp(y - yt, 0, 89)] * (X2 < 3 || X2 > w - 4 ? 1 : 0), k = y - yt, edge = X2 > w - 4; im.set(x + (d < 0 ? 0 : d), TOP + y, 0, k < top ? t0 + 1 : t0 - (edge ? 1 : 0) - back, k < top ? (k < 2 ? 4 : 3) : k === top || k === top + 1 ? 1 : 2, edge ? .3 : -.03, k < top ? -.5 : .05, .5, k < top ? 5 : 2); } }
          x += w; q++; } }
      for (let i = 0; i < 3 + M; i++) { const y = RD(H * (.2 + .8 * (i + r(i, 21)) / (3 + M))), k = r(i, 22) < .5 ? 0 : 1, w = 11 + FL(r(i, 23) * 12); im.boulder(RD(at(y, k) + (k ? -1 : 1) * r(i, 24) * 9), TOP + Math.min(H + 4, y + 6), w, RD(w * .66), s + 60 + i); }
    } else {
    for (let y = -10; y < H + 8; y++) { const a = RD(at(y, 0)), z = RD(at(y, 1)); for (let x = a; x < z; x++) { const e = Math.min(x - a, z - 1 - x); if ((y < -5 || y > H + 3) && e < 5 + hash2(FL(x / 4), 3, s) * 6) continue; rgb(x, TOP + y, PATH[3], 0, -.05); } }
    for (let i = 0; i < N; i++) {                                             /* from the top down: tread, then what holds it: a few set stones, bare earth between */
      const y0 = RD((i + 1) * H / N) - 5 + RD((r(i, 9) - .5) * 4), a = RD(at(y0, 0)), z = RD(at(y0, 1)), tip = (r(i, 10) - .5) * 5, y1 = (x) => y0 + RD(tip * ((x - a) / (z - a) - .5)) + RD((hash2(FL(x / 8), i, s + 4) - .5) * 3);
      for (let x = a - 1; x < z + 1; x++) for (let k = -1; k < 6; k++) rgb(x, TOP + y1(x) + k, PATH[k < 1 ? 4 : k < 4 ? 1 : k < 5 ? 0 : 2], 0, k < 1 ? -.4 : .1);
      for (let x = a + FL(r(i, 11) * 14), q = 0; x < z - 6; q++) { const w = Math.min(z - x + 1, 10 + FL(hash2(q, i, s + 5) * 15)), h = 6 + FL(hash2(q, i, s + 6) * 3), t1 = y1(x + (w >> 1)) - 2; if (w > 7) for (let X2 = 0; X2 < w; X2++) for (let k = 0; k < h; k++) { if (Math.min(X2, w - 1 - X2) + Math.min(k, h - 1 - k) < 2) continue; rgb(x + X2, TOP + t1 + k, stone[k < h * .45 ? (X2 > w * .85 ? 1 : 2) : X2 > w * .75 || k > h - 2 ? 0 : 1], 0, k < h * .45 ? -.4 : .1); } x += w + 1 + FL(Math.pow(hash2(q, i, s + 7), 1.5) * 26); }
    }
    }
    for (let y = 0; y < H + 2; y++) for (const k of [0, 1]) { const e = RD(at(y, k)), v = clamp(1 - y / H, 0, 1), t = RD(5 + 7 * Math.min(1, v * 2.2)) + RD((hash2(FL(y / 6), k, s + 8) - .5) * 3); for (let q = 0; q < t; q++) { const x = k ? e - 2 + q : e + 1 - q; rgb(x, TOP + y, soil[k ? (q < 2 ? 1 : q > t - 4 ? 4 : 3) : q < 3 ? 0 : 1], k ? -.4 : .4, 0); } }
    /* grass comes over the cheeks at the top and again in a clump or two, with bare soil between: a roll all the way down reads as a post */
    for (const k of [0, 1]) { const g = k ? G : [G[0], G[1], G[2], G[3], G[4]].map((c, i, a) => a[Math.min(4, i + (i < 4 && i ? 1 : 0))]), run = (a, b, q) => fringe((x, y, c) => rgb(x, TOP + y, c, -.05, -.34), (y) => RD(at(clamp(y, 0, H), k)) + (k ? 6 : -6), RD(a), RD(b), k ? -1 : 1, g, s + 90 + k + q * 7);
      run(-7, 6 + H * (.1 + .1 * r(k, 31)), 0); for (let i = 1; i < 2 + H / 60; i++) { const y = H * (.18 + .3 * i + .16 * r(k * 5 + i, 32)); if (y < H * .85) run(y, y + 9 + 9 * r(k * 5 + i, 33), i); } }
  }

  /* THE EDGE FROM BEHIND. Nothing of the face can be seen, so what tells the drop is what the edge hides: the hollow past it is dark bare earth, the heads of
     the bushes that grow at the foot come up out of it and are cut off by the turf, and long grass stands up along the brow against them. BACK rows below the
     edge belong to an open side, which runs back down the screen */
  function edge(im, F, o) {
    const S = SHAPE[o.variant], s = o.seed, m = o.mirror, n = im.n, X = (x) => m ? W - 1 - x : x, r = (a, b) => hash2(a, b, s), G = (C.LIP_SEASONS ? C.LIP_SEASONS[o.season].grass : C.LIP.SUMMER).map(hx), soil = C.LIP.SOIL.map(hx), stone = C.LIP.STONE.map(hx), high = F.metres > 3;
    const x0 = (W - S.w) >> 1, x1 = x0 + S.w, E = TOP, rgb = (x, y, c, up) => { const u = X(x); if (!im.inb(u, y)) return; im.set(u, y, 6, 0, 2, 0, up ? -.34 : .1, .55, up ? 6 : 2); im.rgb[y * n + u] = c; };
    const lip = (x) => RD((hash2(FL((x + 3) / 17), 4, s) - .5) * 6 + (hash2(FL(x / 7), 5, s) - .5) * 3), hollow = (x) => (high ? 19 : 12) + FL(hash2(FL(x / 13), 6, s) * 7) + FL(hash2(FL(x / 5), 7, s) * 3) - (x < x0 + 5 || x > x1 - 6 ? 4 : 0);
    const side = S.open ? S.rim : 0, a = x0 - 1, z = x1 + 1;
    for (let x = a; x < z; x++) for (let k = hollow(x); k > -3; k--) rgb(x, E + lip(x) - k, soil[k > hollow(x) - 3 ? 1 : 0]);
    if (side) for (let y = 0; y < side; y++) { const w = 6 + FL(hash2(FL(y / 9), 8, s) * 4); for (let k = -2; k < w; k++) rgb(x0 - k, E + y, soil[k > w - 3 ? 1 : 0]); }
    /* bush heads, back to front: round, leafy, dark, with a paler crown */
    const D = [G[0], G[0], G[1], G[1], G[2]], N = high ? 2 : 3; for (let i = 0; i < N; i++) { const w = 17 + FL(r(i, 11) * 17), h = RD(w * (.5 + .12 * r(i, 12))), up = (high ? 8 : 13) + FL(r(i, 13) * 8), cx = x0 + 10 + (i + .15 + .7 * r(i, 14)) * (S.w - 20) / N, yb = E - up;
      for (let y = -h; y < up + 2; y++) for (let x = -w; x <= w; x++) { const u = x / (w * .5), v = y < 0 ? y / h : 0, j = (hash2(FL((x + 60) / 3), FL((y + 60) / 3), s + 20 + i) - .5) * .5; if (u * u + v * v + j > 1) continue; const px = RD(cx) + x, k = u * .5 + (y + h) / (h + 8) + (hash2(FL((x + 60) / 4), FL((y + 60) / 3), s + 30 + i) - .5) * .5; if (px < x0 - 2 || px > x1 + 1 || yb + RD(h * .3) + y > E + lip(px)) continue; rgb(px, yb + RD(h * .3) + y, D[k < .22 ? 4 : k < .6 ? 3 : k < .95 ? 1 : 0], k < .4); } }
    /* the turf: a thick pale roll along the brow that runs out into the lawn, and tall tufts standing on it */
    for (let x = a; x < z; x++) { const y = E + lip(x), u = 3 + FL(hash2(FL(x / 6), 12, s) * 3), d = 4 + FL(hash2(FL(x / 8), 13, s) * 5) + FL(hash2(FL(x / 3), 14, s) * 2); for (let k = -u; k < d; k++) rgb(x, y + k, G[k === -u ? 4 : k < 0 ? 3 : 2], 1); }
    if (side) fringe((x, y, c) => rgb(x, E + y, c, 1), (y) => x0 + RD((hash2(FL((y + 200) / 9), 41, s) - .5) * 3), -2, side, -1, m ? [G[0], G[1], G[2], G[2], G[3]] : G, s + 42);
    for (let x = x0 + 2 + r(1, 15) * 8, i = 0; x < x1 - 3; i++) { const big = r(i, 16) < .4, b = big ? 5 + FL(r(i, 17) * 4) : 2 + FL(r(i, 17) * 3); for (let k = 0; k < b; k++) { const h = (big ? 11 : 6) + FL(hash2(i * 9 + k, 18, s) * (big ? 8 : 5)) - Math.abs(k - b / 2) * 1.5, lean = (k - (b - 1) / 2) * .28 + .08, bx = x + k * 2; for (let q = -3; q < h; q++) { const px = RD(bx + lean * q); if (px < x0 - 3 || px > x1 + 2) continue; rgb(px, E + lip(RD(x)) - 2 - q, G[q > h - 4 ? 4 : q > h * .4 ? 3 : (k & 1) ? 1 : 2], 1); if (q < h * .6) rgb(px + 1, E + lip(RD(x)) - 2 - q, G[(k & 1) ? 2 : 1], 1); } } x += b * 2 + 5 + r(i, 19) * (big ? 22 : 14); }
    if (r(3, 21) < .6) { const w = 11 + FL(r(3, 22) * 8), h = 7 + FL(r(3, 23) * 3), sx = x0 + 14 + FL(r(3, 24) * (S.w - 40)); for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) if (Math.min(x, w - 1 - x) + Math.min(y, h - 1 - y) > 1) rgb(sx + x, E - 4 + y, stone[y < h * .45 ? 2 : x > w * .8 || y > h - 3 ? 0 : 1], y < h * .45); }
  }
  /* A PATH THAT CLIMBS TOWARD YOU. Of each step you see only the tread, and past its far edge the dark of the drop to the next one down. The lane is sunk: turf
     stands along both sides of it, and it is darker and narrower the lower it lies */
  function rise(im, F, o) {
    const s = o.seed, H = F.px, n = im.n, w0 = o.variant < 2 ? 46 : 62, N = Math.max(4, RD(H / 13)), r = (a, b) => hash2(a, b, s), rgb = (x, y, c, up) => { if (!im.inb(x, y)) return; im.set(x, y, 6, 0, 2, 0, up ? -.3 : .1, .55, 2); im.rgb[y * n + x] = c; }, soil = C.LIP.SOIL.map(hx), stone = C.LIP.STONE.map(hx), G = (C.LIP_SEASONS ? C.LIP_SEASONS[o.season].grass : C.LIP.SUMMER).map(hx);
    const e = [breaks(s + 1, 7, H + 30), breaks(s + 2, 7, H + 30)], at = (y, k) => RD(W / 2 + (k ? 1 : -1) * (w0 / 2 + 7 * y / H) + e[k][clamp(RD(y) + 8, 0, H + 29)] * .6);
    /* treads, far to near: 0 is the low end */
    for (let i = 0; i < N; i++) { const ya = RD(i * H / N) + RD((r(i, 9) - .5) * 4), low = i / (N - 1), tip = (r(i, 10) - .5) * 5, t = low < .3 ? 1 : low < .65 ? 2 : 3, far = (x) => ya + RD(tip * (x - W / 2) / w0) + RD((hash2(FL(x / 8), i, s + 4) - .5) * 3);
      for (let x = at(ya, 0) - 2; x < at(ya, 1) + 2; x++) { const y0 = far(x); for (let y = y0 - 5; y < H + 6; y++) rgb(x, TOP + y, y < y0 ? PATH[0] : PATH[y < y0 + 2 ? Math.min(4, t + 1) : t], y >= y0); }
      for (let x = at(ya, 0) + FL(r(i, 11) * 12), q = 0; x < at(ya, 1) - 6; q++) { const w = Math.min(at(ya, 1) - x + 1, 9 + FL(hash2(q, i, s + 5) * 13)), h = 5, y0 = far(x + (w >> 1)) - 1; if (w > 7) for (let a = 0; a < w; a++) for (let k = 0; k < h; k++) if (Math.min(a, w - 1 - a) + Math.min(k, h - 1 - k) > 0) rgb(x + a, TOP + y0 + k, stone[k < 3 ? (low < .3 ? 1 : 2) : 1], 1); x += w + 1 + FL(Math.pow(hash2(q, i, s + 7), 1.5) * 24); } }
    for (const k of [0, 1]) { for (let y = -3; y < H + 2; y++) { const x = at(clamp(y, 0, H), k), d = RD(5 * (1 - y / H)) + 2; for (let q = 0; q < d + 4; q++) rgb(k ? x + 1 - d + q : x + d - 1 - q, TOP + y, soil[q < d ? 0 : 1]); } fringe((x, y, c) => rgb(x, TOP + y, c, 1), (y) => at(clamp(y, 0, H), k) + (k ? 2 : -2), -4, H + 4, k ? -1 : 1, k ? G : [G[0], G[1], G[2], G[3], G[4]], s + 90 + k); }
  }

  let last = {};
  function bank(form, o) {
    const F = FORMS[form]; if (!F) throw new Error('coast-11: no bank piece ' + form);
    o = Object.assign({ variant: 0, tide: 'dry', mirror: false, season: 'summer', skin: F.steps ? 'soil' : 'red' }, o || {}); if (!T.SKINS[o.skin]) throw new Error('coast-11: no skin ' + o.skin);
    o.mirror = !!o.mirror; o.seed = F.seed + o.variant * 389 + (o.mirror ? 53 : 0) + T.SKINS[o.skin].seed;
    const [w, h] = F.cell, key = [form, o.skin, o.variant, o.mirror, o.season].join(), foot = TOP + (F.steps === 3 ? 0 : F.px);
    if (last.key !== key) { const im = J.image(J.blank(w, h, o), o); [paint, climb, climb, edge, rise][F.steps || 0](im, F, o); last = { key, im }; }
    const S = SHAPE[o.variant]; return Object.assign({ form, w, h, pivot: [w / 2, foot], top: TOP, half: F.steps && F.steps !== 3 ? (o.variant < 2 ? 31 : 42) : S.w / 2, skin: o.skin }, J.maps(last.im, o, foot));
  }
  /* ------------------------------------------------------------------------------------------------ where they stand
     The one way to lay these pieces, as data: given the edge of the high ground, give back a list of pieces with their foot points.

       bankLine({x0, x1, brow(x), floor(x, y), skin(x), high: 6, cuts: [{x, half, brook}], joinLeft, joinRight, openLeft, openRight, seed})
       -> {pieces: [{form, skin, variant, mirror, x, y, ground, join}], brow: [[x, y] ...], foot: [[x, y] ...]}        metres, y up the screen

     brow(x) is the front-most edge of the high ground in that column, floor(x, y) the ground's height there (under `sea` it counts as `sea`: the
     foot stands in the water). high is the height of the ground on top, a number or high(x).
     drop(x): the height of the face, where a long slope below it would make the measured drop too tall. The edge is never cut back: where it runs up the screen more steeply than `steep`, the pieces stand out in front of it. lengths: the runs' lengths
     in pixels, in turn, for a small point that should come down in more and smaller steps.
     joinLeft, joinRight: a wall goes on from that end, drawn so many metres high; the pieces grow to that height over the last `blend`
     metres. openLeft, openRight: the high ground ends there. A cut is a path, or with brook: true a brook;
     front: true keeps it level with the bank beside it where the ground's own edge is notched there. A drop under `least`, or one
     that falls less than `gentle` metres in a metre, gets no piece: that is a slope, and a way up.
     In the answer `brow` is where the grass must now reach and `foot` where the drop ends; between them nobody walks. A piece with
     ground: true lies on the ground, under people. One with join: true is a piece of joins11.js */
  function bankLine(o) {
    o = Object.assign({ high: 6, sea: -1, least: 1.5, gentle: .6, steep: 1.7, blend: 7, seed: 5, cuts: [], skin: () => 'red' }, o);
    const X0 = RD(o.x0 * 32), N = RD(o.x1 * 32) - X0, b = new Float32Array(N), cutAt = (i) => o.cuts.find(c => Math.abs((X0 + i) / 32 - c.x) < c.half), h01 = (k, c) => hash2(k, c, o.seed), kind = (n) => Object.keys(FORMS).filter(k => (FORMS[k].steps || 0) === n);
    for (let i = 0; i < N; i++) { const y = o.brow((X0 + i + .5) / 32); b[i] = y == null ? -1e6 : -y * 32; } const own = b.slice();
    for (let i = 1; i < N; i++) b[i] = Math.max(b[i], b[i - 1] - o.steep); for (let i = N - 2; i >= 0; i--) b[i] = Math.max(b[i], b[i + 1] - o.steep);
    /* runs, each a length its pieces can fill: narrow where the edge climbs the screen, wide where it lies across. A cut is a run of its own */
    const runs = []; for (let i = 0, q = 0; i < N; q++) { const c = cutAt(i); let l = 1; if (c) while (i + l < N && cutAt(i + l) === c) l++; else { const sl = Math.abs(b[Math.min(N - 1, i + 40)] - b[i]) / 40, z = h01(q, 1); l = o.lengths ? o.lengths[q % o.lengths.length] : sl > .95 ? 46 : sl > .40 ? (z < .5 ? 46 : 68) : 88 + FL(z * 60); for (let k = 1; k < l + 46 && i + k <= N; k++) if (i + k === N || cutAt(i + k)) { l = k; break; } }
      runs.push({ i, l, c, b: (c && c.front ? Math.max(b[Math.max(0, i - 40)], b[Math.min(N - 1, i + l + 40)]) : (c && b[i + (l >> 1)] - own[i + (l >> 1)] < 48 ? own : b)[i + (l >> 1)]) + (c ? 0 : (h01(q, 2) - .5) * 6) }); i += l; }
    const at = (x, y) => Math.max(o.sea, o.floor(x, y)), ease = (u) => { u = clamp(u, 0, 1); return u * u * (3 - 2 * u); };
    for (const r of runs) { const x = r.x = (X0 + r.i + r.l / 2) / 32, y = -r.b / 32; let lo = at(x, y), run = 0; for (let k = 1; k <= 12; k++) { const v = Math.min(...[-1.2, 0, 1.2].map(u => at(x + u * Math.min(1, k / 4), y - k * .5))); if (v < lo - .07) { lo = v; run = k * .5; } else break; } r.d = (typeof o.high === 'function' ? o.high(x) : o.high) - lo; r.run = run; }
    if (o.drop) for (const r of runs) r.d = o.drop(r.x); else { const d = runs.map(r => r.d); for (let t = 0; t < 2; t++) { const c = d.slice(); c.forEach((_, k) => { const a = c.slice(Math.max(0, k - 2), k + 3); d[k] = a.reduce((p, q) => p + q, 0) / a.length; }); } runs.forEach((r, k) => { r.d = d[k]; }); }
    for (const r of runs) r.on = r.d >= o.least && (r.d > 4 || r.d >= r.run * o.gentle); runs.forEach((r, k) => { const L = runs[k - 1], R = runs[k + 1]; if (!r.on && r.l < 80 && L && R && L.on && R.on) r.on = true; if (!r.c && r.l < 24) r.on = false; });      /* a slope too narrow to be a way up is bank */
    let last = null; for (const r of runs) {
      r.skin = r.c && !r.c.brook ? 'soil' : o.skin(r.x); if (r.c && r.c.brook && r.skin === 'soil') r.skin = 'red'; let tall = r.d + .3 * 32 / PXM;
      for (const [j, e] of [[o.joinLeft, o.x0], [o.joinRight, o.x1]]) if (j) tall += (j - tall) * ease(1 - Math.abs(r.x - e) / o.blend);
      const ds = (f) => Math.abs(FORMS[f].metres - tall); r.form = kind(r.c ? (r.c.brook ? 2 : 1) : 0).filter(f => FORMS[f].skins.includes(r.skin)).reduce((p, q) => ds(q) < ds(p) ? q : p);
      r.y = RD(r.b + tall * PXM); if (last != null && Math.abs(r.y - last) < 9 && Math.abs(last - FORMS[r.form].px - r.b) < 18) r.y = last; last = r.y; r.top = r.y - FORMS[r.form].px;          /* the foot holds a level, then steps */
    }
    const was = ['', ''], pieces = [], put = (r, variant, m, x, dy) => pieces.push({ form: r.form, skin: r.skin, variant, mirror: !!m, x: (X0 + x) / 32, y: -(r.y + dy) / 32, top: typeof o.high === 'function' ? o.high(r.x) : o.high, ground: !!r.c });
    runs.forEach((r, k) => { if (!r.on) return; const L = runs[k - 1], R = runs[k + 1], z = h01(k, 7); if (r.c) return put(r, (r.l > 74 ? 2 : 0) + (z < .5), false, r.i + r.l / 2, 0);
      const open = (n, end) => n ? !n.on || !!n.c || r.top - n.top > 13 : !!end, l = open(L, o.openLeft), g = open(R, o.openRight), near = (n) => n && n.on && n.top - r.top > 13; let p = r.i - (L && L.c ? 2 : 6), q = r.i + r.l + (R && R.c ? 2 : near(R) ? 4 : 6); const p0 = p, q0 = q;
      const w = (v) => SHAPE[v].w, side = (n, m) => { const by = n && n.on && !n.c ? r.top - n.top : 0; const s = q0 - p0, c = s >= w(2) - 3, d = !c || s >= w(1); let v = !c || d && (by >= 36 || l && g && s < 2 * w(2) - 20) ? 3 : 2; if (was[m] === r.form + v && c && d && !(l && g)) v = 5 - v; was[m] = r.form + v; m ? put(r, v, true, q - w(v) / 2, 2) : put(r, v, false, p + w(v) / 2, 2); m ? q -= w(v) - 8 : p += w(v) - 8; };
      if (l) side(L, 0); if (g) side(R, 1); if (q - p < 10 && (l || g)) return;
      /* what is left is plain bank. It may run on behind a neighbour of the same level, never past one that stands nearer */
      const lo = l || near(L) ? p0 : -1e9, hi = g || near(R) ? q0 : 1e9; for (let h = z < .5, n = 0; q - p > 8 && n < 4; n++, h = !h) { const v = q - p > w(1) - 6 && Math.min(hi, 1e6) - Math.max(lo, -1e6) >= w(0) ? 0 : 1; if (hi - lo < w(1)) break; const c = q - p <= w(v) ? clamp((p + q) / 2, lo + w(v) / 2, hi - w(v) / 2) : p + w(v) / 2; put(r, v, h, c, n); p = c + w(v) / 2 - 8; } });
    /* where one stone or soil gives way to another, what fell lies over the change */
    runs.forEach((r, k) => { const n = runs[k + 1]; if (!n || !r.on || !n.on || r.c || n.c || r.skin === n.skin) return; const rock = r.skin === 'soil' ? n.skin : r.skin; pieces.push({ form: Math.max(r.d, n.d) > 3.4 ? 'Rockfall4' : 'Rockfall2', join: true, skin: rock, variant: (rock === 'tan' ? 2 : 0) + (h01(k, 9) < .5 ? 1 : 0), mirror: h01(k, 10) < .5, x: (X0 + n.i) / 32, y: -(Math.max(r.y, n.y) + 12) / 32, ground: false }); });
    const line = (f) => { const v = []; for (const r of runs) if (r.on) { const y = -f(r) / 32; v.push([(X0 + r.i) / 32, y], [(X0 + r.i + r.l) / 32, y]); } return v; };
    pieces.sort((p, q) => q.y - p.y || p.x - q.x); return { pieces, brow: line(r => r.top), foot: line(r => r.y), runs };
  }
  /* the same for a brow that faces away: edgeLine({x0, x1, edge(x), drop(x), high, lengths, rises: [{x, half, y, form}], openLeft, openRight, seed}). A piece's far neighbour
     stands behind it, so the side that is open is the one toward the nearer neighbour. rises: where a path comes up, y its near, high end */
  function edgeLine(o) {
    o = Object.assign({ high: 6, seed: 5, rises: [], least: 1.2 }, o); const X0 = RD(o.x0 * 32), N = RD(o.x1 * 32) - X0, h01 = (k, c) => hash2(k, c, o.seed), cutAt = (i) => o.rises.find(c => Math.abs((X0 + i) / 32 - c.x) < c.half), line = Float32Array.from({ length: N + 1 }, (_, i) => -o.edge((X0 + i + .5) / 32) * 32), b = (i) => line[clamp(RD(i), 0, N)], runs = [], pieces = [];
    for (let i = 1; i <= N; i++) line[i] = Math.max(line[i], line[i - 1] - 1); for (let i = N - 1; i >= 0; i--) line[i] = Math.max(line[i], line[i + 1] - 1);      /* where it runs up the screen the pieces stay on the high ground */
    for (let i = 0, q = 0; i < N; q++) { const c = cutAt(i); let l = 1; if (c) while (i + l < N && cutAt(i + l) === c) l++; else { const sl = Math.abs(b(i + 40) - b(i)) / 40; l = o.lengths ? o.lengths[q % o.lengths.length] : sl > .9 ? 44 : sl > .35 ? 52 + FL(h01(q, 1) * 24) : 84 + FL(h01(q, 1) * 60); for (let k = 1; k < l + 40 && i + k <= N; k++) if (i + k === N || cutAt(i + k)) { l = k; break; } }
      const x = (X0 + i + l / 2) / 32, d = o.drop(x); runs.push({ i, l, c, x, d, y: c ? -c.y * 32 : RD(b(i + l / 2) + (h01(q, 2) - .5) * 5), on: !!c || d >= o.least, form: d > 3 ? 'Edge4' : 'Edge2', skin: 'soil' }); i += l; }
    const put = (r, form, variant, m, x) => pieces.push({ form, skin: 'soil', variant, mirror: !!m, x: (X0 + x) / 32, y: -r.y / 32, top: typeof o.high === 'function' ? o.high(r.x) : o.high, ground: !!r.c }), w = (v) => SHAPE[v].w;
    runs.forEach((r, k) => { if (!r.on) return; const z = h01(k, 7); if (r.c) return put(r, r.c.form, (r.l > 62 ? 2 : 0) + (z < .5), false, r.i + r.l / 2); const L = runs[k - 1], R = runs[k + 1], by = (n, end) => n ? (n.c || !n.on ? 0 : n.y - r.y) : end ? 40 : 0, l = by(L, o.openLeft), g = by(R, o.openRight); let p = r.i - 4, q = r.i + r.l + 4;
      const side = (d, m) => { const v = d > 24 || q - p < w(2) - 6 ? 3 : 2; put(r, r.form, v, m, m ? q - w(v) / 2 : p + w(v) / 2); m ? q -= w(v) - 8 : p += w(v) - 8; }; if (l > 7) side(l, 0); if (g > 7 && q - p > 24) side(g, 1);
      for (let n = 0, h = z < .5; q - p > 14 && n < 4; n++, h = !h) { const v = q - p > w(1) - 4 ? (q - p > w(0) - 14 ? 0 : 1) : 1, c = q - p <= w(v) ? (p + q) / 2 : p + w(v) / 2; put(r, r.form, v, h, c); p = c + w(v) / 2 - 8; } });
    pieces.sort((p, q) => q.y - p.y || p.x - q.x); const on = runs.filter(r => r.on && !r.c); return { pieces, brow: on.flatMap(r => [[(X0 + r.i) / 32, -r.y / 32], [(X0 + r.i + r.l) / 32, -r.y / 32]]), runs };
  }
  C.BANKS = { FORMS, SHAPE, PXM, TOP }; C.bank = bank; C.bankLine = bankLine; C.edgeLine = edgeLine;
})(typeof globalThis !== 'undefined' ? globalThis : window);
