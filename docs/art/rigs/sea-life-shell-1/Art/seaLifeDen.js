/* SEA LIFE, THE DEN STONE: one small stone with a dark mouth to the south, in two pictures.  The back piece (the floor of the
   mouth and the two sides) is drawn behind the lobster, the front piece (the roof) over it, so that by day only its claws,
   its head and its feelers show.  64 x 64, the pivot (32,40) on the lobster's own point.  Grey like the newest shore stones, cooled for the water.
   Exposes globalThis.SeaLifeDen. */
(function (root) {
  'use strict';
  const K = root.SeaLifeColours, D = root.PixelDraw, STONE = ['#1c2222', '#303736', '#474c48', '#5f6259', '#787668'], DARK = '#12181a', W = 64;
  // a stone as big flat faces: each a polygon (pixels from the pivot) and its tone; later faces lie over earlier ones
  const FRONT = [[[[-13, 0], [-15, -4], [-12, -11], [-6, -16], [4, -17], [11, -13], [15, -6], [14, 0], [8, -1], [3, 0], [-4, -1], [-9, 0]], 2], [[[-12, -11], [-6, -16], [4, -17], [8, -14.5], [1, -11], [-7, -9]], 4], [[[8, -14.5], [11, -13], [15, -6], [10, -6], [1, -11]], 3], [[[-15, -4], [-12, -11], [-7, -9], [-9, -3], [-13, -1]], 3], [[[10, -6], [15, -6], [14, 0], [9, 0]], 1], [[[-13, -1], [-9, -3], [-4, -3], [3, -2], [9, -3], [14, -2], [14, 0], [8, -1], [3, 0], [-4, -1], [-9, 0], [-13, 0]], 1]];
  const BACK = [[[[-13, -4], [-6, -4], [-6, 3], [-9, 4], [-13, 2]], 2], [[[-9, -4], [-6, -4], [-6, 3], [-8, 3.5]], 1], [[[6, -4], [14, -4], [14, 1], [11, 4], [7, 3]], 1], [[[-7, -6], [7, -6], [7, 1], [4, 2], [-4, 2], [-7, 1]], -1]];
  function draw(L, water) { const c = new Array(W * W).fill(null), col = (h) => (water === false ? h : K.inWater(h)); for (const [p, t] of L) for (let y = 0; y < W; y++) for (let x = 0; x < W; x++) { const X = x + 0.5 - 32, Y = y + 0.5 - 40; let r = false;
      for (let i = 0, j = p.length - 1; i < p.length; j = i++) if ((p[i][1] > Y) !== (p[j][1] > Y) && X < (p[j][0] - p[i][0]) * (Y - p[i][1]) / (p[j][1] - p[i][1]) + p[i][0]) r = !r; if (r) c[y * W + x] = col(t < 0 ? DARK : STONE[t]); }
    D.tidy(c, W, W); const o = new Uint8ClampedArray(W * W * 4); c.forEach((h, i) => { if (h) o.set([...K.rgb(h), 255], i * 4); }); return o; }
  root.SeaLifeDen = { front: () => draw(FRONT), back: () => draw(BACK) };
})(typeof globalThis !== 'undefined' ? globalThis : this);
