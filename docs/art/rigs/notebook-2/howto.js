'use strict';
/* fifteen little drawings, 44 x 34, in the notebook's own colours. Flat steps, no outline. */
module.exports = (PX, N) => {
  const P = N.DAY, G = N.GOLD, S = N.SKIN, W = 44, H = 34;
  const SAND = P.tape, SAND_LO = P.cloth, SAND_HI = P.tab, WET = P.edgeLo, HOLE = P.tabInk, SEA = P.cover[3], SEA2 = P.cover[2], SEA3 = P.cover[1];
  const FOAM = P.pageHi, PALE = P.rule, WOOD = P.stamp, WOOD_LO = P.ribbon, WOOD_DK = P.ribbonLo, STEEL = P.square, STEEL_LO = P.pencilLo, IRON = P.pencil;
  function pad() {
    const img = PX.image(W, H), c = PX.context(img);
    const R = (x, y, w, h, col) => { c.fillStyle = col; c.fillRect(x, y, w, h); };
    const poly = (pts, col) => { for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) { const px = x + 0.5, py = y + 0.5; let on = false;
      for (let i = 0, j = pts.length - 1; i < pts.length; j = i++) { const [a, b] = pts[i], [d, e] = pts[j]; if ((b > py) !== (e > py) && px < (d - a) * (py - b) / (e - b) + a) on = !on; } if (on) R(x, y, 1, 1, col); } };
    const oval = (cx, cy, rx, ry, col) => { for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) if (((x + 0.5 - cx) / rx) ** 2 + ((y + 0.5 - cy) / ry) ** 2 <= 1) R(x, y, 1, 1, col); };
    const line = (x0, y0, x1, y1, t, col) => { const n = Math.max(Math.abs(x1 - x0), Math.abs(y1 - y0), 1); for (let i = 0; i <= n; i++) R(Math.round(x0 + (x1 - x0) * i / n), Math.round(y0 + (y1 - y0) * i / n), t, t, col); };
    const mask = (x, y, rows, cols) => rows.forEach((r, j) => [...r].forEach((k, i) => { if (cols[k]) R(x + i, y + j, 1, 1, cols[k]); }));
    return { img, R, poly, oval, line, mask };
  }
  const flat = (q) => { q.R(0, 0, W, H, SAND); q.R(0, 0, W, 5, SEA); q.R(0, 5, W, 1, FOAM); q.R(0, 6, W, 3, WET); q.R(0, 9, W, 2, SAND_LO);
    for (const [x, y, w] of [[3, 14, 7], [30, 13, 9], [18, 30, 10], [35, 27, 6], [1, 26, 6]]) q.R(x, y, w, 1, SAND_LO); };
  const clam = (q, x, y) => { q.oval(x + 7, y + 5, 7, 5, STEEL); q.poly([[x, y + 5], [x + 14, y + 5], [x + 13, y + 8], [x + 9, y + 10], [x + 5, y + 10], [x + 1, y + 8]], P.edgeLo); q.oval(x + 6, y + 3.2, 3.4, 1.9, FOAM); q.R(x + 14, y + 4, 4, 3, IRON); q.R(x + 17, y + 4, 1, 3, HOLE); };
  /* a sleeve and a hand that comes in from the upper right and closes on (x, y) */
  const hand = (q, x, y) => { q.poly([[x + 11, y - 8], [x + 20, y - 17], [x + 28, y - 9], [x + 18, y - 1]], P.cover[3]); q.poly([[x + 9, y - 7], [x + 12, y - 9], [x + 19, y - 1], [x + 16, y + 1]], P.cover[2]);
    q.poly([[x + 2, y - 3], [x + 9, y - 7], [x + 16, y], [x + 12, y + 4], [x + 5, y + 4]], S[2]); q.poly([[x + 5, y + 2], [x + 14, y + 1], [x + 12, y + 4], [x + 5, y + 4]], S[1]);
    q.R(x - 1, y - 3, 6, 2, S[3]); q.R(x - 2, y - 1, 6, 2, S[2]); q.R(x - 1, y + 1, 5, 2, S[1]); q.R(x, y + 3, 5, 2, S[0]); };
  const pot = (q, x, y, open) => { q.oval(x + 11, y + 8, 11, 8, WOOD_DK); q.R(x, y + 8, 22, 7, WOOD_DK); if (open) { q.oval(x + 11, y + 8, 8, 5.5, SEA3); q.R(x + 3, y + 8, 16, 5, SEA3); }
    for (const c of open ? [0, 20] : [0, 5, 10, 15, 20]) q.R(x + c, y + (c === 0 || c === 20 ? 6 : c === 10 ? 0 : 2), 2, 9, WOOD);
    q.R(x, y + 13, 22, 2, WOOD); q.R(x, y + 15, 22, 1, WOOD_LO); if (open) { q.R(x + 5, y + 1, 12, 1, WOOD); q.R(x + 2, y + 4, 2, 2, WOOD); q.R(x + 18, y + 4, 2, 2, WOOD); } else q.R(x + 1, y + 8, 20, 1, WOOD_LO); };
  const dory = (q, lean, blade, wet) => {
    q.R(0, 0, W, H, SEA); for (const [x, y, w] of [[2, 4, 8], [30, 3, 9], [4, 30, 7], [33, 29, 8]]) q.R(x, y, w, 1, SEA2);
    q.poly([[4, 13], [14, 10], [28, 10], [41, 17], [28, 24], [14, 24], [4, 21]], WOOD_LO); q.poly([[6, 14], [15, 11.5], [27, 11.5], [37, 17], [27, 22.5], [15, 22.5], [6, 20]], P.cloth); q.poly([[8, 15], [15, 13.5], [27, 13.5], [33, 17], [27, 20.5], [15, 20.5], [8, 19]], SAND);
    q.R(12, 12, 2, 10, WOOD); q.R(27, 12, 2, 10, WOOD); q.R(20, 12, 3, 10, WOOD);
    const hx = 17 + lean;                                                      /* he faces the stern, on the left */
    for (const s of [-1, 1]) { const y0 = 17 + s * 2, yG = 17 + s * 7, bx = 20 + blade, by = 17 + s * 16;
      if (wet) { q.oval(bx + 1, by, 5, 2, PALE); q.oval(bx + 1, by, 3, 1.2, FOAM); }
      q.line(hx - 2, y0, 19, yG, 1, P.tab); q.line(19, yG, bx, by, 1, P.tab); q.line(19 + (bx - 19) * 0.55, yG + (by - yG) * 0.55, bx, by, 2, wet ? PALE : FOAM); }
    q.poly([[hx + 1, 13], [hx + 6, 12], [hx + 6, 22], [hx + 1, 21]], WOOD); q.line(hx + 1, 14, hx - 2, 15, 2, S[2]); q.line(hx + 1, 20, hx - 2, 19, 2, S[2]); q.oval(hx + 3, 17, 3, 3, IRON); q.R(hx - 1, 16, 2, 3, S[2]); };
  const sea = (q, a, b) => { q.R(0, 0, W, 9, P.page); q.R(0, 0, W, 4, P.pageHi); q.poly([[26, 9], [31, 6], [38, 5], [44, 6], [44, 9]], P.edgeLo); q.R(0, 9, W, H - 9, a); q.R(0, 9, W, 1, b); };
  const gull = (q, x, y) => q.mask(x, y, ['#...#', '.#.#.', '..#..'], { '#': IRON });
  const boat = (q, x, y) => { q.poly([[x, y], [x + 12, y], [x + 10, y + 4], [x + 2, y + 4]], WOOD); q.R(x, y, 12, 1, P.tab); q.R(x + 5, y - 5, 3, 5, WOOD_DK); q.R(x + 5, y - 7, 2, 2, S[2]); };
  const ART = {
    clam: [
      (q) => { flat(q); for (const [x, y] of [[13, 25], [25, 23]]) { q.oval(x, y, 5, 2.8, SAND_LO); q.oval(x, y - 0.6, 4, 2, SAND_HI); q.oval(x, y, 2.2, 1.3, HOLE); }
        q.R(24, 12, 2, 11, FOAM); q.R(23, 10, 4, 2, FOAM); for (const [x, y] of [[21, 11], [28, 11], [19, 14], [30, 14], [31, 18], [19, 18]]) q.R(x, y, 1, 2, FOAM); q.R(25, 14, 1, 8, PALE); },
      (q) => { flat(q); q.oval(8.5, 25, 2, 1.4, HOLE); q.oval(14.5, 25, 2, 1.4, HOLE); q.oval(28, 26, 8, 5, WET); q.oval(28, 27, 6.6, 3.8, HOLE); q.poly([[32, 30], [36, 23], [40, 21], [44, 26], [44, 31]], SAND_LO); q.poly([[34, 29], [38, 23], [40, 22], [43, 27]], SAND_HI);
        q.line(16, 1, 25, 18, 2, WOOD); q.line(17, 1, 26, 18, 1, WOOD_LO); q.R(13, 0, 8, 2, WOOD_DK); q.poly([[22, 18], [28, 15.5], [31, 22], [30, 27], [26, 26]], STEEL); q.poly([[26, 16.5], [28, 15.5], [31, 22], [30, 27]], STEEL_LO); },
      (q) => { flat(q); q.oval(20, 29, 12, 3.6, SAND_LO); q.oval(19, 28.4, 8, 2.4, SAND_HI); clam(q, 5, 13); q.R(23, 17, 3, 3, IRON); hand(q, 20, 15); },
    ],
    pot: [
      (q) => { q.R(0, 24, W, 10, SAND_LO); q.R(0, 24, W, 1, SAND); q.R(0, 0, W, 24, P.pageHi); q.R(0, 32, W, 2, P.edgeLo); pot(q, 5, 13, true); q.line(16, 14, 16, 19, 1, FOAM); q.poly([[11, 20], [14, 18], [18, 18], [20, 20], [18, 23], [14, 23]], G[2]); q.R(14, 18, 4, 1, G[3]); q.poly([[20, 20], [23, 18], [23, 23]], G[1]); q.R(12, 20, 1, 1, HOLE); hand(q, 18, 11); },
      (q) => { q.R(0, 0, W, H, SEA); for (const [x, y, w] of [[30, 4, 10], [20, 30, 9], [36, 16, 7]]) q.R(x, y, w, 1, SEA2); q.R(0, 0, 13, H, SAND); q.R(4, 0, 1, H, SAND_LO); q.R(9, 0, 4, H, WOOD); q.R(12, 0, 1, H, WOOD_LO);
        q.oval(4, 26, 4, 3, WOOD_DK); q.oval(4, 26, 2.4, 1.6, FOAM); q.oval(4, 26, 1.2, 0.8, WOOD_DK); q.line(7, 24, 14, 19, 1, FOAM); q.line(14, 19, 24, 16, 1, FOAM);
        q.oval(29, 25, 14, 5, PALE); q.oval(29, 24.6, 12, 3.8, FOAM); pot(q, 18, 8, false); q.R(17, 23, 24, 2, FOAM); q.R(16, 24, 26, 2, PALE); },
      (q) => { q.R(0, 0, W, 9, P.pageHi); q.R(0, 9, W, 25, SEA); q.R(0, 9, W, 1, FOAM); q.R(0, 18, W, 16, SEA2); q.R(0, 30, W, 4, SAND_LO); q.R(0, 30, W, 1, SAND); q.line(12, 11, 18, 20, 1, FOAM); q.line(18, 20, 24, 24, 1, FOAM); q.R(8, 4, 8, 7, P.stamp); q.R(8, 7, 8, 2, FOAM); q.R(9, 3, 6, 1, P.stamp); q.R(9, 11, 6, 1, P.ribbon); q.R(11, 0, 2, 3, WOOD_DK); q.R(5, 11, 14, 1, PALE); pot(q, 20, 16, false); },
    ],
    row: [(q) => dory(q, -4, 11, false), (q) => dory(q, -1, 1, true), (q) => { dory(q, 2, -9, false); for (const y of [4, 30]) { q.oval(24, y, 4, 1.6, PALE); q.oval(24, y, 2, 0.8, SEA); } q.R(0, 16, 3, 1, FOAM); q.R(0, 18, 3, 1, FOAM); }],
    wind: [
      (q) => { sea(q, PALE, P.square); q.R(0, 9, W, 25, PALE); for (const [x, y, w] of [[3, 14, 14], [28, 13, 12], [6, 29, 16], [26, 31, 14]]) q.R(x, y, w, 1, P.square); boat(q, 14, 18); q.poly([[16, 23], [24, 23], [22, 26], [18, 26]], P.shadow); q.R(19, 26, 3, 4, P.shadow); },
      (q) => { sea(q, PALE, P.square); q.oval(30, 17, 13, 3.4, SEA); q.oval(31, 17, 10, 2.2, SEA2); q.oval(14, 26, 12, 4.6, SEA); q.oval(15, 26, 9, 3, SEA2); for (const [x, y] of [[7, 25], [12, 27], [18, 25], [22, 27], [25, 16], [31, 18], [36, 16]]) q.R(x, y, 3, 1, PALE); gull(q, 8, 3); },
      (q) => { sea(q, SEA2, SEA); const wave = (y, a, k) => { for (let x = -a; x < W; x += k) { q.poly([[x, y + 5], [x + k * 0.55, y], [x + k * 0.7, y + 1], [x + k, y + 5]], SEA); q.R(x + Math.round(k * 0.34), y + 1, Math.round(k * 0.34), 1, FOAM); q.R(x + Math.round(k * 0.42), y, Math.round(k * 0.24), 1, FOAM); q.R(x + Math.round(k * 0.24), y + 2, Math.round(k * 0.2), 1, FOAM); } q.R(0, y + 5, W, 1, SEA3); };
        wave(10, 4, 11); wave(17, 9, 16); wave(26, 3, 22); q.R(20, 1, 9, 1, P.edgeLo); q.R(14, 3, 11, 1, P.edgeLo); },
    ],
    cook: [
      (q) => { q.R(0, 0, W, H, SEA); q.R(0, 27, W, 1, FOAM); q.poly([[0, 28], [2, 12], [10, 5], [24, 7], [34, 14], [38, 28]], P.edgeLo); q.poly([[2, 13], [10, 5], [24, 7], [30, 11], [16, 12], [6, 17]], P.shadow); q.R(0, 24, 38, 4, WET); q.R(0, 28, W, 2, PALE);
        for (const [x, y] of [[5, 19], [10, 16], [11, 21], [16, 18], [17, 23], [5, 23]]) { q.oval(x + 3, y + 1.6, 3.4, 1.9, SEA3); q.R(x + 1, y, 3, 1, PALE); } hand(q, 22, 18); },
      (q) => { q.R(0, 0, W, H, P.page); q.R(0, 28, W, 6, SAND_LO); q.R(0, 28, W, 1, SAND); q.poly([[10, 31], [13, 23], [16, 27], [20, 21], [24, 27], [28, 22], [32, 31]], P.stamp); q.poly([[14, 31], [17, 27], [20, 25], [24, 29], [27, 27], [29, 31]], G[2]); q.R(8, 31, 27, 2, WOOD_DK); q.R(12, 30, 18, 1, WOOD_LO);
        q.R(10, 12, 23, 12, IRON); q.R(12, 24, 19, 1, IRON); q.R(10, 12, 3, 12, STEEL_LO); q.R(8, 11, 27, 2, STEEL); q.R(6, 14, 3, 2, IRON); q.R(34, 14, 3, 2, IRON); for (const x of [13, 19, 25]) { q.oval(x + 2.5, 10.4, 2.8, 1.8, SEA3); q.R(x + 1, 9, 2, 1, PALE); }
        for (const [x, y] of [[15, 5], [22, 3], [28, 5]]) { q.R(x, y, 2, 3, FOAM); q.R(x + 1, y - 2, 2, 2, FOAM); q.R(x, y - 3, 1, 1, FOAM); } },
      (q) => { q.R(0, 0, W, H, WOOD); for (const y of [8, 17, 26]) q.R(0, y, W, 1, WOOD_LO); q.oval(17, 18, 16, 12, P.shadow); q.oval(17, 17, 16, 12, FOAM); q.oval(17, 17, 12, 8.4, P.page);
        for (const [x, y] of [[8, 11], [17, 15], [9, 20]]) { q.oval(x + 4, y + 1.5, 5, 2.4, SEA3); q.oval(x + 4, y + 4.5, 5, 2.6, SEA2); q.oval(x + 4, y + 4, 3.4, 1.5, PALE); q.oval(x + 4, y + 3.7, 2.2, 1.2, G[2]); }
        q.oval(38.5, 25, 4.6, 2.8, SEA3); q.R(36, 23, 4, 1, PALE); q.R(34, 28, 9, 1, WOOD_DK); },
    ],
  };
  const made = {};
  return { W, H, keys: Object.keys(ART), draw(key, i) { const k = key + i; if (!made[k]) { const q = pad(); ART[key][i](q); made[k] = q.img; } return made[k]; } };
};