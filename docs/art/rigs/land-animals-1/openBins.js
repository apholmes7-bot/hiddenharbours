/* Hidden Harbours: the two bins a raccoon can open, each with one lid tipped off.
   They are the shipped sprites, repainted only where the lid was: Town/msProp_913a53.png (the pair) and FuelStop/SetPiece_bin.png
   (the view of rig dir 4, the camera looking north), read at commit e8646a78.  Same size, same pivot metres, so the game can swap them. */
(function (root) {
  const T = root.AnimalProps, rgb = (h) => [1, 3, 5].map(i => parseInt(h.slice(i, i + 2), 16));
  const board = (w, h, px, py) => { const im = { w, h, pivot: { x: px, y: py }, rgba: new Uint8ClampedArray(w * h * 4) }; im.put = (x, y, c) => { x = Math.floor(x); y = Math.floor(y); if (x < 0 || y < 0 || x >= w || y >= h) return; const i = (y * w + x) * 4, q = rgb(c); im.rgba[i] = q[0]; im.rgba[i + 1] = q[1]; im.rgba[i + 2] = q[2]; im.rgba[i + 3] = 255; };
    im.rect = (x0, y0, x1, y1, c) => { for (let y = y0; y <= y1; y++) for (let x = x0; x <= x1; x++) im.put(x, y, c); }; im.disc = (cx, cy, rx, ry, c, y0, y1) => { for (let y = Math.floor(cy - ry); y <= cy + ry; y++) for (let x = Math.floor(cx - rx); x <= cx + rx; x++) { const a = (x + 0.5 - cx) / rx, b = (y + 0.5 - cy) / ry; if (a * a + b * b <= 1 && (y0 == null || y >= y0) && (y1 == null || y <= y1)) im.put(x, y, c); } };
    im.poly = (P, c) => { for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { let n = 0; for (let i = 0, j = P.length - 1; i < P.length; j = i++) { const [ax, ay] = P[i], [bx, by] = P[j]; if (ay > y + 0.5 !== by > y + 0.5 && x + 0.5 < (bx - ax) * (y + 0.5 - ay) / (by - ay) + ax) n = !n; } if (n) im.put(x, y, c); } }; return im; };
  const LID = '#4c5355', EDGE = '#343b3e', WHITE = '#e8edf0', SHADE = '#b1bdca';
  T.PIX = {
    /* green bin open, its lid leaning on its west side; the blue one shut, for the raccoon to sit on */
    binPairOpen(snow) {
      const im = board(57, 50, 31, 37), X = 6, G = '#274b37', GD = '#1f3c2f', B = '#324f6b', BD = '#274057';
      im.rect(X + 7, 18, X + 22, 37, G); for (const x of [9, 13, 17, 21]) im.rect(X + x, 19, X + x, 37, GD);          // the shipped body, slats and all
      im.rect(X + 27, 18, X + 42, 37, B); im.rect(X + 26, 18, X + 42, 18, B); for (const x of [29, 33, 37, 41]) im.rect(X + x, 19, X + x, 37, BD);
      im.rect(X + 26, 6, X + 42, 17, LID); if (snow) { im.rect(X + 26, 6, X + 42, 15, WHITE); im.rect(X + 26, 14, X + 42, 15, SHADE); }
      im.rect(X + 7, 8, X + 22, 18, snow ? WHITE : '#3a6a50'); im.rect(X + 9, 10, X + 20, 13, '#1b3327'); im.rect(X + 9, 14, X + 20, 16, '#101d16');  // the rim, the far wall inside, the dark
      im.poly([[X - 1, 40], [X + 7, 23], [X + 7, 12], [X - 1, 29]], LID); im.poly([[X - 1, 40], [X + 7, 23], [X + 7, 21], [X - 1, 38]], EDGE); if (snow) im.rect(X + 4, 15, X + 6, 19, WHITE); return im; },
    /* the round bin open, its lid on the ground before it */
    binOpen(snow) {
      const im = board(36, 44, 23, 30), cx = 23, L = '#567261', M = '#3c574a';
      im.rect(cx - 8, 7, cx + 7, 30, M); im.rect(cx - 8, 7, cx - 6, 30, L); im.disc(cx, 30, 8, 5, M, 30); im.disc(cx, 30, 8, 5, L, 30, 32); im.rect(cx - 5, 30, cx + 7, 32, M); for (const [x, y] of [[-8, 32], [7, 32]]) im.rgba[((y * im.w) + cx + x) * 4 + 3] = 0;
      im.disc(cx, 7.5, 8.5, 5.5, snow ? WHITE : '#6a8875'); im.disc(cx, 7.5, 6.6, 4, '#263a31'); im.disc(cx, 8.8, 6, 2.9, '#121c17');
      im.disc(10, 35.4, 9.3, 6, EDGE); im.disc(10, 33.6, 9.3, 6, LID); if (snow) im.disc(10, 33.2, 7.6, 4.6, WHITE); return im; },
  };
  const old = T.draw; T.draw = (n, o) => T.PIX[n] ? T.PIX[n](o && o.snow) : old(n, o); T.names = () => Object.keys(T.PIECES).concat(Object.keys(T.PIX));
  T.INFO = { binPairOpen: { replaces: 'Town/msProp_913a53.png', perch: { x: 0.12, y: 0, height: 1.02, heading: 6, on: 'the shut blue lid' } }, binOpen: { replaces: 'FuelStop/SetPiece_bin.png, frame RigDir 4', perch: { x: 0.18, y: 0, height: 0.92, heading: 6, on: 'the east rim' } }, beaverLodge: { across: 4.0, door: { x: 0.4, y: -3.4, note: 'under the water; nothing of it is drawn' } }, foxDen: { mouth: { x: 0, y: -0.3, heading: 4 } } };
})(globalThis);
