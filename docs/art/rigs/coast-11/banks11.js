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
  const TOP = 62, UNDER = 16, W = 132, hx = (h) => parseInt(h.slice(1), 16);
  /* w: width at the brow. open: the left side stands free. rim: rows of grass rim up its open side */
  const SHAPE = [{ w: 112 }, { w: 84 }, { w: 78, open: 1, rim: 14 }, { w: 54, open: 1, rim: 26 }];
  const FORMS = {};
  [2, 3, 4, 5, 6.5, 8, 9.5].forEach((m, i) => { const px = RD(m * PXM); FORMS['Bank' + String(m).replace('.', '')] = { metres: m, px, cell: [W, TOP + px + UNDER], seed: 3001 + i * 97, role: 'bank', skins: m > 7 ? ['red', 'tan'] : ['red', 'tan', 'soil'] }; });
  [2, 3, 4, 5].forEach((m, i) => { const px = RD(m * PXM); FORMS['Steps' + m] = { metres: m, px, cell: [W, TOP + px + UNDER], seed: 3701 + i * 89, role: 'path steps', steps: 1, skins: ['soil'] }; });
  [2, 3, 4, 5].forEach((m, i) => { const px = RD(m * PXM); FORMS['Brook' + m] = { metres: m, px, cell: [W, TOP + px + UNDER], seed: 3911 + i * 83, role: 'brook steps', steps: 2, skins: ['red', 'tan'] }; });

  /* a path that climbs toward you, up through the lip of a drop that faces away (lip11.js, TurfLip_Away). Foot point at its near, high end; it is as long as
     the ground it crosses, not as tall as the drop */
  [2, 3, 4].forEach((m, i) => { const px = RD(m * 36); FORMS['Rise' + m] = { metres: m, px, cell: [W, TOP + px + UNDER], seed: 4457 + i * 73, role: 'path steps from behind', steps: 3, back: 1, skins: m > 3 ? ['soil', 'red'] : ['soil'] }; });

  /* a slip: a road that goes down to the water across the screen, from left to right (mirrored, right to left), with logs sunk in it to haul boats over. Foot point under its middle */
  FORMS.Slip4 = { metres: 4, px: 54, cell: [W, TOP + 54 + UNDER], seed: 4733, role: 'slip', steps: 4, back: 1, skins: ['soil'] };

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

  /* A LOW BANK OF EARTH, drawn for its own height (the wall's soil tile is 9 m of calm: a 3 m piece of it is a blank panel). Three bands, broken like stairs:
     SHADE under the overhang, the BARE EARTH, and the SKIRT of what came down, which leans out at the foot and takes the light. In the bare earth the crust hangs over in
     one to three places and the earth under it has crumbled out. At both ends of a piece every band comes back to one height and one tone, so neighbours join without a seam.
     Returns the tone per pixel: [row's tier, step, looks x, looks y] */
  const EARTH = [[-1, 1, .06, .30], [-1, 2, .16, .06], [-1, 3, .04, 0], [0, 2, -.02, -.02], [0, 3, -.24, -.02], [0, 4, -.08, -.46]];
  function earth(H, x0, x1, s, over) {
    const v = new Uint8Array(W * (H + 4)).fill(3), J = (x, len, c) => hash2(FL(x / len), c, s), put = (x, y, t) => { if (x > x0 + 6 && x < x1 - 7 && y >= 0 && y < H + 4) v[y * W + x] = t; }, w1 = x1 - x0 - 20;
    const e = (x) => { const u = clamp(Math.min(x - x0 - 4, x1 - 5 - x) / 13, 0, 1); return u * u * (3 - 2 * u); }, shade = (x) => RD(H * .30 + e(x) * ((P.fbmP(x / 150, .3, 3, 1, s + 21, 2) - .5) * H * .36 + (J(x, 11, 1) - .5) * 9 + (J(x, 4, 2) - .5) * 3));
    for (let x = 0; x < W; x++) for (let y = 0, k = Math.max(shade(x), over(x) + 4); y < H + 4; y++) if (y < k) v[y * W + x] = 2; else if (y > H - 4 - FL(e(x) * 3 * J(x, 6, 3))) v[y * W + x] = 4;
    /* the crust: one long lip, on a higher bank two or three, each below and beside the last. Its top takes the light, the earth under it has crumbled out */
    const n = H < 84 ? 1 : H < 130 ? 2 : 3, from = H * .40, to = H * .74; let side = J(0, 1, 5) < .5 ? 0 : 1;
    for (let q = 0; q < n; q++, side ^= 1) { const w = RD(w1 * (.52 + .26 * J(q, 1, 6))), a = RD(x0 + 10 + (side ? w1 - w : 0)), y = RD(from + (to - from) * (n === 1 ? .2 + .3 * J(q, 1, 7) : (q + .5) / n)), slope = (J(q, 1, 8) - .5) * w * .13; let bend = 0;
      for (let d = 0; d < w; d++) { if (d % 9 === 0) bend = RD((J(d, 9, 9 + q) - .5) * 8); const u = (d + .5) / w * 2 - 1, k = Math.pow(1 - u * u, .55), Y = y + RD(slope * u) + bend + (J(d, 4, 19 + q) < .3 ? 1 : 0), th = RD(k * (3 + H / 60 + 2.4 * J(d, 9, 29 + q))), fall = RD(k * (H * .07 + H * .10 * J(d, 7, 39 + q) + 3 * J(d, 3, 49 + q))), crown = J(d, 13, 59 + q) < .76 ? RD(k * (2 + 3 * J(d, 9, 69 + q))) : 0, X = a + d;
        if (th < 2) continue; for (let i = 1; i <= crown; i++) put(X, Y - i, i < 3 && J(d, 13, 79 + q) < .6 ? 5 : 4); for (let i = 0; i < th; i++) put(X, Y + i, i < th * .5 && th > 4 ? 0 : 1); for (let i = th; i < th + fall; i++) put(X, Y + i, 2); } }
    /* the skirt: heaps of what came down, steep on the left and long on the right, one before the other: lit, then the bank's own tone, then a flank in shade */
    const m = Math.max(1, RD(w1 / 42)), heap = []; for (let q = 0; q < m; q++) heap.push([x0 + 12 + (q + .2 + .6 * J(q, 1, 81)) * w1 / m, H * (.16 + .17 * J(q, 1, 82)), 12 + 8 * J(q, 1, 83) + H * .05, 20 + 15 * J(q, 1, 84) + H * .10, q]); heap.sort((a, b) => b[1] - a[1]);
    for (const [c, h, l, r, q] of heap) for (let x = RD(c - l); x < c + r; x++) { const u = x < c ? (c - x) / l : (x - c) / r, top = RD(H - h * Math.pow(Math.max(0, 1 - Math.pow(u, 1.5)), .8) + (J(x, 5, 91 + q) - .5) * 4), z = (x - c) / r; for (let y = top; y < H + 4; y++) { const f = (y - top) / Math.max(1, H - top), cut = .10 + .34 * f + (J(y, 5, 95 + q) - .5) * .16; put(x, y, z < cut - .30 - .22 * J(x, 7, 99) && f < .72 ? 5 : z < cut ? 4 : z < cut + .34 ? 3 : 2); } }
    return v;
  }

  function paint(im, F, o) {
    const S = SHAPE[o.variant], s = o.seed, H = F.px, m = o.mirror, X = (x) => m ? W - 1 - x : x, r = (a, b) => hash2(a, b, s), soilSkin = o.skin === 'soil';
    const x0 = (W - S.w) >> 1, x1 = x0 + S.w, eL = breaks(s + 1, 9, H), eR = breaks(s + 2, 9, H), eT = breaks(s + 3, 7, H), f = faceOf(o.skin, S.open ? (m ? 'SE' : 'SW') : 'S'), at0 = FL(r(1, 1) * 384);
    const crest = (x) => RD((hash2(FL(x / 9), 5, s) - .5) * 3), toe = (x) => H + RD((hash2(FL(x / 7), 6, s) - .6) * 4) - (x < x0 + 4 || x > x1 - 5 ? 2 : 0);
    const A = (y) => x0 + eL[y] - (S.open ? RD(5 * y / H) : 0), Z = (y) => x1 + eR[y], side = (y) => S.open ? clamp(5 + RD(H / 26), 7, 11) + RD(eT[y] * .8) : 0;
    const wide = P.fbmP, deep = clamp(H * .27, 13, 34), ap = (x) => RD(deep * (.62 + .7 * wide(x / 132, .5, 2, 1, s + 9, 2)) + (hash2(FL(x / 11), 8, s) - .5) * 9 + (hash2(FL(x / 5), 9, s) - .5) * 4), own = soilSkin && earth(H, x0, x1, s, ap);
    /* 1 the face, and its open side: the same stone a step lighter where it turns to the light, two darker where it turns away */
    for (let y = 0; y < H + 3; y++) { const v = Math.min(y, H - 1); for (let x = A(v); x < Z(v); x++) { if (y < crest(x) || y >= toe(x)) continue;
      const q = (y * 384 + ((at0 + (m ? -x : x)) % 384 + 384) % 384) * 4, row = f.i[q]; let fam = row < 6 ? 0 : row < 12 ? 6 : -1; const sd = x < A(v) + side(v); let tr = fam < 0 ? 0 : row - fam - 3, bs = row - tr - 3, bd = f.i[q + 1], nx = f.n[q] / 127.5 - 1, ny = 1 - f.n[q + 1] / 127.5; const nz = Math.max(.3, f.n[q + 2] / 127.5 - 1); nx /= nz; ny /= nz;
      if (own) { const t = EARTH[own[v * W + clamp(x, 0, W - 1)]]; fam = 6; bs = 6; tr = t[0]; bd = t[1]; nx = t[2]; ny = t[3]; if (sd) { im.set(X(x), TOP + y, 6, m ? -1 : 0, m ? 2 : 3, m ? .5 : -.35, 0, .5, 1); continue; } }
      if (sd && m) { if (fam < 0) bd = Math.max(0, bd - 1); else tr -= 2; nx = .5; ny = .05; } else if (sd) { if (fam < 0) bd = Math.min(4, bd + 1); else tr += 1; nx = -.35; ny = -.06; }
      im.set(X(x), TOP + y, bs, tr, bd, nx, ny, .5, sd ? 1 : 3); } }
    /* 2 the soil under the turf, as the wall's grass edge has it: thinner on a low bank, with a broken foot and a shade under it */
    const G = C.LIP_SEASONS ? C.LIP_SEASONS[o.season].grass : C.LIP.SUMMER, grass = G.map(hx), soil = C.LIP.SOIL.map(hx), stone = C.LIP.STONE.map(hx), n = im.n;
    const rgb = (x, y, c, up) => { const u = X(x); if (!im.inb(u, y)) return; im.set(u, y, 6, 0, 2, up ? -.05 : -.02, up ? -.34 : 0, .55, up ? 6 : 4); im.rgb[y * n + u] = c; };
    const on = (x, y) => im.inb(X(x), y) && im.a[y * n + X(x)], dark = (x, y, k) => { const i = y * n + X(x); if (!on(x, y)) return; if (im.rgb[i] >= 0) im.rgb[i] = soil[0]; else { im.f.tr[i] = clamp(im.f.tr[i] - k, -3, 2); im.f.bd[i] = Math.max(1, im.f.bd[i] - 1); im.f.nx[i] = .1; im.f.ny[i] = .2; } };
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
    if (S.open) { const G5 = m ? [grass[0], grass[1], grass[1], grass[2], grass[3]] : grass, run = (a, b, q) => fringe((x, y, c) => rgb(x, TOP + y, c, 1), (y) => A(0) + 1 + RD((hash2(FL((y + 200) / 9), 41, s) - .5) * 3) + q, a, b, -1, G5, s + 42 + q * 5);
      run(-11, RD(clamp(H * .3, 12, 30)), 0); }      /* one lock over the corner: never a post, and nothing that stands apart from the brow */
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
      for (let y = 3; y < H; y++) for (let x = RD(at(y, 0)); x < at(y, 1); x++) im.set(x, TOP + y, 0, -2, 1, .05, .1, .3, 0);
      const M = Math.max(2, RD(H / 27)), cut = [0]; for (let i = 1; i < M; i++) cut.push(RD((i + (r(i, 11) - .5) * .5) * H / M)); cut.push(H);
      for (let i = 0; i < M; i++) {                                           /* one ledge: a lit top that tips and breaks, and a front of two to four rough planes in different tones */
        const y0 = cut[i], y1 = cut[i + 1], a = RD(at(y0, 0)) - 2, z = RD(at(y0, 1)) + 2, tone = im.tier(s + i * 7), tip = (r(i, 12) - .5) * 9; let x = a, q = 0;
        while (x < z) { let w = 14 + FL(r(i * 9 + q, 13) * 22); if (z - x - w < 12) w = z - x; const out = FL(r(i * 9 + q, 14) * 7), t0 = clamp(tone + FL(r(i * 9 + q, 15) * 3) - 1, -3, 1), top = 5 + FL(r(i * 9 + q, 16) * 6), back = r(i * 9 + q, 17) < .3 ? 1 : 0, e = breaks(s + i * 50 + q, 5, 90);
          for (let X2 = 0; X2 < w + 2; X2++) { const yt = y0 + RD(tip * ((x + X2 - a) / (z - a) - .5)) + RD((hash2(FL((x + X2) / 6), i, s + 3) - .5) * 3); for (let y = yt; y < y1 + 5 + out - back * 3 && y < H; y++) { const d = X2 + e[clamp(y - yt, 0, 89)] * (X2 < 3 || X2 > w - 4 ? 1 : 0), k = y - yt, edge = X2 > w - 4; im.set(x + (d < 0 ? 0 : d), TOP + y, 0, k < top ? t0 + 1 : t0 - (edge ? 1 : 0) - back, k < top ? (k < 2 ? 4 : 3) : k === top || k === top + 1 ? 1 : 2, edge ? .3 : -.03, k < top ? -.5 : .05, .5, k < top ? 5 : 2); } }
          x += w; q++; } }
      for (let i = 0; i < 3 + M; i++) { const y = RD(H * (.2 + .8 * (i + r(i, 21)) / (3 + M))), k = r(i, 22) < .5 ? 0 : 1, w = 11 + FL(r(i, 23) * 12); im.boulder(RD(at(y, k) + (k ? -1 : 1) * r(i, 24) * 9), TOP + Math.min(H + 4, y + 6), w, RD(w * .66), s + 60 + i); }
      /* what the brook brought down lies over both lower corners: beside a higher bank the cut's dark cheek would stand there alone, like a post */
      for (const k of [0, 1]) for (let i = 0; i < 4; i++) { const w = [24, 19, 15, 12][i] + FL(r(k * 5 + i, 25) * 6); im.boulder(RD(at(H, k)) + (k ? 1 : -1) * RD([3, 9, -9, 2][i] + r(k * 5 + i, 26) * 5), TOP + H + [-9, 2, 4, 9][i], w, RD(w * .7), s + 90 + k * 7 + i); }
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

  /* A PATH THAT GOES DOWN AWAY FROM YOU. From this side no upright shows and no dark: the path simply passes over the edge of the lawn, with a log across it there
     and one or two more past it, each with a narrow shade on its far side. Past them it is the same trodden earth, a tone deeper, and it runs out ragged into the low ground */
  const LEE = ['#4f4232', '#64533d', '#7a6349', '#8a6c4d', '#97744f'].map(hx);
  function rise(im, F, o) {
    const s = o.seed, H = F.px, n = im.n, w0 = o.variant < 2 ? 46 : 62, r = (a, b) => hash2(a, b, s), rgb = (x, y, c, up) => { if (!im.inb(x, y)) return; im.set(x, y, 6, 0, 2, 0, up ? -.3 : .1, .55, 2); im.rgb[y * n + x] = c; }, wood = ['#4a3c2c', '#5a4937', '#7d6a50', '#9c8768'].map(hx), G = (C.LIP_SEASONS ? C.LIP_SEASONS[o.season].grass : C.LIP.SUMMER).map(hx);
    const B0 = H - 46, foot = Math.max(5, B0 - 54), wob = [breaks(s + 1, 6, H + 30), breaks(s + 2, 6, H + 30)], out = (y) => clamp((B0 - y) / (B0 - foot), 0, 1);      /* 0 at the brow, 1 where it runs out */
    const at = (y, k) => RD(W / 2 + (k ? 1 : -1) * (w0 / 2 - 4 * out(y))) + RD(wob[k][clamp(RD(y) + 8, 0, H + 29)] * .7), wig = (x, i, m) => RD((hash2(FL(x / 9), i, s + 4) - .5) * m), logs = [B0 - 1, B0 - 16, B0 - 32].filter(y => y > foot + 7);
    for (let y = foot - 4; y < B0 + 3; y++) for (let x = at(y, 0); x <= at(y, 1); x++) { if (y < foot + wig(x, 9, 9)) continue; const i = logs.filter(l => y < l + wig(x, 1, 2)).length; rgb(x, TOP + y, LEE[[4, 2, 3, 4][i]], 1); }
    for (const [i, l] of logs.entries()) { const a = at(l, 0) - (i ? -FL(r(i, 5) * 6) : 2), b = at(l, 1) + (i ? -FL(r(i, 6) * 6) : 2); for (let x = a; x <= b; x++) { const y = l + RD((x - a) / (b - a) * (r(i, 7) - .5) * 4), end = x < a + 2 || x > b - 2; for (let k = 0; k < 3; k++) rgb(x, TOP + y + k, wood[end ? 1 : k ? 2 : 3], 1); for (let k = 1; k < (i ? 3 : 5); k++) if (x > a && x < b) rgb(x, TOP + y - k, LEE[k < 3 ? 0 : 1], 1); } }
    /* the lawn's end of it: trodden earth to the brow, palest where it bends over */
    for (let x = at(B0, 0) - 1; x <= at(B0, 1) + 1; x++) for (let y = B0 + 2; y < B0 + 23 + RD((hash2(FL(x / 7), 2, s + 3) - .5) * 9); y++) rgb(x, TOP + y, PATH[y < B0 + 4 ? 4 : 3], 1);
    /* the turf bends over beside it as it does along the lip, with the same grass standing on it */
    for (const k of [0, 1]) for (let q = 0; q < 2; q++) { const m = 3 + FL(r(k * 9 + q, 41) * 3), tall = 9 + r(k * 9 + q, 42) * 8, x = k ? at(B0, 1) + 2 + q * 5 : at(B0, 0) - m * 2 - 1 - q * 5, y = B0 + 5 - q; for (let i = 0; i < m; i++) { const c = i / (m - 1) * 2 - 1, h = RD(tall * (1 - .42 * c * c) * (.72 + .5 * hash2(i, k * 9 + q, s + 33))), lean = c * .34; for (let v = 0; v < h; v++) { const X = x + i * 2 + RD(lean * v); rgb(X, TOP + y - v, G[v > h - 4 ? 4 : v > h * .4 ? 3 : 2], 1); if (v < h * .72) rgb(X + 1, TOP + y - v, G[v > h * .4 ? 2 : 1], 1); } } }
  }

  /* THE SAME WAY DOWN CUT IN ROCK, for a high cliff: a narrow flight that somebody cut with a pick. Every step is worn hollow and a little out of line; its far edge hides the next one,
     so between two steps there is only a thin shade. The cut has broken walls of the same rock, and it runs further out than the path of earth */
  const HEWN = { wall: ['#42302a', '#6b4535', '#8f5c45', '#a77258'].map(hx), step: [['#7f5a46', '#96654c', '#b98566'], ['#8a6049', '#a5735a', '#c7936f'], ['#96694f', '#b27d60', '#d2a07a']].map(l => l.map(hx)) };
  function hewn(im, F, o) {
    const s = o.seed, H = F.px, n = im.n, r = (a, b) => hash2(a, b, s), rgb = (x, y, c, u) => { if (!im.inb(x, y)) return; im.set(x, y, 6, 0, 2, 0, u, .55, 2); im.rgb[y * n + x] = c; }, G = (C.LIP_SEASONS ? C.LIP_SEASONS[o.season].grass : C.LIP.SUMMER).map(hx);
    const B0 = H - 46, end = B0 - 86, cut = [B0]; for (let i = 0; cut[i] > end + 6; i++) cut.push(cut[i] - 8 - FL(r(i, 1) * 5));
    const M = cut.length - 1, mid = (i) => W / 2 + RD(Math.sin(i * .7 + r(0, 2) * 6) * 3 + (r(i, 3) - .5) * 3), half = (i) => 21 - RD(i * .6) + RD((r(i, 4) - .5) * 4), wig = (x, i) => RD((hash2(FL(x / 8), i, s + 4) - .5) * 2.6);
    /* the walls of the cut first: broken blocks, wide at the brow and gone at the foot, the left one in shade and the right one in the light */
    for (let i = 0; i < M; i++) for (const k of [-1, 1]) { const w = RD((7 - i * .55) * (.6 + .8 * r(i, k + 11))), x0 = mid(i) + k * half(i); for (let y = cut[i + 1] - 1; y <= cut[i]; y++) for (let d = 0; d < w; d++) rgb(x0 + k * d, TOP + y, HEWN.wall[y === cut[i + 1] - 1 || d === 0 ? 0 : d < w * .5 ? (k > 0 ? 2 : 1) : (k > 0 ? 3 : 2)], .1); }
    for (let i = M - 1; i >= 0; i--) { const a = mid(i) - half(i), b = mid(i) + half(i), P3 = HEWN.step[Math.min(2, FL(i / M * 3.2))];
      for (let x = a; x <= b; x++) { const far = cut[i + 1] + wig(x, i + 1), near = cut[i] + (i ? wig(x, i) : 0), worn = Math.abs(x - mid(i)) < half(i) * .5; for (let y = far; y < near; y++) rgb(x, TOP + y, P3[y < far + 2 ? 2 : worn && y < near - 2 ? 2 : 1], .3); if (i < M - 1) for (let y = 1; y < 3 + (hash2(FL(x / 6), i, s + 8) > .6 ? 1 : 0); y++) rgb(x, TOP + far - y, HEWN.wall[y < 2 ? 0 : 1], .1); }
      if (r(i, 6) < .45) { const x = RD(a + 5 + r(i, 7) * (b - a - 14)); for (let d = 0; d < 6; d++) rgb(x + d, TOP + cut[i + 1] + 4 + (d > 2 ? 1 : 0), P3[0], .1); } }
    /* the lawn's end of it: bare rock worn through the turf, ragged, with the grass of the lip on both sides */
    const a0 = mid(0) - half(0), b0 = mid(0) + half(0); for (let x = a0 + 2; x <= b0 - 2; x++) { const u = Math.min(x - a0, b0 - x), l = Math.min(20, 5 + u * 1.3) + RD((hash2(FL(x / 6), 2, s + 3) - .5) * 7); for (let y = B0; y < B0 + l; y++) rgb(x, TOP + y, y > B0 + l - 4 ? PATH[3] : HEWN.step[1][y < B0 + 3 ? 2 : 1], .3); }
    for (const k of [0, 1]) for (let q = 0; q < 3; q++) { const m = 3 + FL(r(k * 9 + q, 41) * 3), tall = 9 + r(k * 9 + q, 42) * 8, x = k ? b0 - 1 + q * 6 : a0 - m * 2 + 1 - q * 6, y = B0 + 6 - q; for (let i = 0; i < m; i++) { const c = i / (m - 1) * 2 - 1, h = RD(tall * (1 - .42 * c * c) * (.72 + .5 * hash2(i, k * 9 + q, s + 33))), lean = c * .34; for (let v = 0; v < h; v++) { const X = x + i * 2 + RD(lean * v); rgb(X, TOP + y - v, G[v > h - 4 ? 4 : v > h * .4 ? 3 : 2], 1); if (v < h * .72) rgb(X + 1, TOP + y - v, G[v > h * .4 ? 2 : 1], 1); } } }
  }

  /* A ROAD THAT GOES DOWN ACROSS THE SCREEN, to the right: the stair above turned a quarter round. It goes over a pale crest into the shade of the bank and comes out paler, step
     by step, toward the water. A boat is hauled over the logs, one along the far edge of each step */
  function slip(im, F, o) {
    const s = o.seed, H = F.px, n = im.n, X = (x) => o.mirror ? W - 1 - x : x, r = (a, b) => hash2(a, b, s), rgb = (x, y, c, nx) => { x = X(x); if (!im.inb(x, y)) return; im.set(x, y, 6, 0, 2, (o.mirror ? -1 : 1) * (nx || 0), -.05, .55, 2); im.rgb[y * n + x] = c; }, soil = C.LIP.SOIL.map(hx), wood = ['#33291f', '#5a4937', '#7d6a50', '#9c8768'].map(hx), G = (C.LIP_SEASONS ? C.LIP_SEASONS[o.season].grass : C.LIP.SUMMER).map(hx);
    const TONE = [LEE[0], LEE[1], LEE[2], LEE[3], LEE[4], PATH[3]], B0 = 16, foot = W - 7, wob = [breaks(s + 1, 5, W + 40), breaks(s + 2, 5, W + 40)], out = (x) => clamp((x - B0) / (foot - B0), 0, 1), at = (x, k) => (k ? H - 2 - RD(3 * out(x)) : 2 + RD(3 * out(x))) + RD(wob[k][clamp(RD(x) + 8, 0, W + 39)] * .5), wig = (y, i) => RD((hash2(FL(y / 8), i, s + 4) - .5) * 3);
    const cut = [B0 + 11]; for (let d = 15; cut[cut.length - 1] + d < foot - 8; d *= 1.04) cut.push(RD(cut[cut.length - 1] + d)); cut.push(foot); const M = cut.length - 1;
    for (let x = B0 - 2; x < cut[0] + 3; x++) for (let y = at(x, 0); y <= at(x, 1); y++) rgb(x, TOP + y, TONE[0]);
    const shade = [], logs = []; for (let i = 0; i < M; i++) { const t = clamp(1 + FL((i + .6) / M * 5.2), 1, 5), last = i === M - 1; for (let x = cut[i] - 3; x <= cut[i + 1] + 4; x++) for (let y = at(x, 0); y <= at(x, 1); y++) { const e = cut[i + 1] + (last ? RD((hash2(FL(y / 7), i, s + 4) - .5) * 8) : wig(y, i)), from = cut[i] + (i ? wig(y, i - 1) : 0); if (x >= from && x < e) rgb(x, TOP + y, TONE[t], .1); } if (!last) logs.push([i, t]); }
    for (const [i, t] of logs) { const a = at(cut[i + 1], 0) - 2 + FL(r(i, 5) * 5), z = at(cut[i + 1], 1) + 2 - FL(r(i, 6) * 5); for (let y = a; y <= z; y++) { const x = cut[i + 1] + wig(y, i), e = y < a + 2 || y > z - 2; for (let k = 0; k < 3; k++) rgb(x - 3 + k, TOP + y, wood[e ? 1 : k ? (t > 2 ? 2 : 1) : (t > 2 ? 3 : 2)], -.2); for (let k = 0; k < 2; k++) shade.push([x + k, y, TONE[Math.max(0, t - 1)]]); } } for (const [x, y, c] of shade) rgb(x, TOP + y, c, .2);
    const crest = (y) => B0 + RD((hash2(FL(y / 9), 1, s + 3) - .5) * 3); for (let y = at(0, 0) - 1; y <= at(0, 1) + 1; y++) { const c = crest(y); for (let x = c + 1; x > 1 + RD(hash2(FL(y / 7), 2, s + 3) * 5); x--) rgb(x, TOP + y, PATH[x > c - 2 ? 4 : 3], -.1); }
    for (const k of [0, 1]) { const d = k ? 1 : -1, end = B0 + 46; for (let x = B0 - 8; x < end; x++) { const e = at(x, k) + d, w = 5 + RD(hash2(FL(x / 9), k, s + 21) * 3) - (x > end - 8 ? RD((x - end + 8) * .6) : 0); for (let a = 0; a < w; a++) rgb(x, TOP + e + d * a, G[a < 2 ? 4 : 3], 0); }
      for (let x = B0 - 4, q = 0; x < end - 10; q++) { const m = 3 + FL(r(k * 9 + q, 41) * 4), tall = 7 + r(k * 9 + q, 42) * 7, y = k ? at(x, 1) + 5 : at(x, 0) + 1; for (let i = 0; i < m; i++) { const c = i / (m - 1) * 2 - 1, h = RD(tall * (1 - .42 * c * c) * (.72 + .5 * hash2(i, q, s + 33))); for (let v = 0; v < h; v++) { const u = x + i * 2 + RD(c * .34 * v); rgb(u, TOP + y - v, G[v > h - 4 ? 4 : v > h * .4 ? 3 : 2], 0); if (v < h * .72) rgb(u + 1, TOP + y - v, G[v > h * .4 ? 2 : 1], 0); } } x += 13 + FL(r(k * 9 + q, 43) * 14); } }
  }

  let last = {};
  function bank(form, o) {
    const F = FORMS[form]; if (!F) throw new Error('coast-11: no bank piece ' + form);
    o = Object.assign({ variant: 0, tide: 'dry', mirror: false, season: 'summer', skin: F.steps ? 'soil' : 'red' }, o || {}); if (!T.SKINS[o.skin]) throw new Error('coast-11: no skin ' + o.skin);
    o.mirror = !!o.mirror; o.seed = F.seed + o.variant * 389 + (o.mirror ? 53 : 0) + T.SKINS[o.skin].seed;
    const [w, h] = F.cell, key = [form, o.skin, o.variant, o.mirror, o.season].join(), foot = TOP + F.px;
    if (last.key !== key) { const im = J.image(J.blank(w, h, o), o); (F.steps === 3 && o.skin === 'red' ? hewn : [paint, climb, climb, rise, slip][F.steps || 0])(im, F, o); last = { key, im }; }
    const S = SHAPE[o.variant]; return Object.assign({ form, w, h, pivot: [w / 2, foot], top: TOP, half: F.steps ? (o.variant < 2 ? 31 : 42) : S.w / 2, skin: o.skin }, J.maps(last.im, o, foot));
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
    for (const r of runs) { const x = r.x = (X0 + r.i + r.l / 2) / 32, y = -r.b / 32; let lo = at(x, y), run = 0; for (let k = 1; k <= 12; k++) { const v = Math.min(...[-1.2, 0, 1.2].map(u => at(x + u * Math.min(1, k / 4), y - k * .5))); if (v < lo - .17) { lo = v; run = k * .5; } else break; } r.d = (typeof o.high === 'function' ? o.high(x) : o.high) - lo; r.run = run; }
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
  C.BANKS = { FORMS, SHAPE, PXM, TOP }; C.bank = bank; C.bankLine = bankLine;
})(typeof globalThis !== 'undefined' ? globalThis : window);
