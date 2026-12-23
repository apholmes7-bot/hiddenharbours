/* Hidden Harbours: PEOPLE FROM PARTS: the hats.
   Six of them are new; the others are rig 13's own, and those named in HATS_DRAWN are drawn here instead. X in a hat's function is what the rig hands it (characterParts.widen.js, `hats`). */
(function (root) {
  'use strict';
  const C = root.CharacterIso13, S = root.CharacterPartsPieces = root.CharacterPartsPieces || {}, BOTH = [-1, 1];
  /* ============================ HATS ============================ */
  /* what becomes of the hair under each hat is the field `hair`: it is cut on the hat's lower edge, and what hangs under the edge is pressed in to the head and shows */
  const LEFT = 'The crown is pressed flat inside; what hangs below the edge shows.';
  const HATS = {}; for (const k of C.OPTIONS.hat) HATS[k] = { label: { none: 'Nothing', watchcap: 'Watch cap', souwester: "Sou'wester", ballcap: 'Ball cap', kerchief: 'Kerchief', flatcap: 'Flat cap', hood: 'Hood', tophat: 'Top hat', bowler: 'Bowler', captain: "Captain's cap", sunhat: 'Sun hat', bucket: 'Bucket hat', beret: 'Beret' }[k], size: 'yes', hair: k === 'none' ? 'All of the hair shows.' : k === 'hood' ? 'The hair is hidden under it, all but the fringe and what hangs in front.' : k === 'kerchief' ? 'The crown is pressed flat inside; what hangs below the edge is tied close to the head and ends at the shoulder blades.' : LEFT };
  Object.assign(HATS, { bobble: { label: 'Bobble hat', size: 'yes', hair: LEFT }, earflaps: { label: 'Winter cap with flaps', size: 'yes', hair: 'The crown is pressed flat inside and the flaps lie over the ears; long hair shows below and behind them.' },
    boater: { label: 'Straw boater', size: 'yes', hair: LEFT }, headscarf: { label: 'Scarf tied at the nape', size: 'yes', hair: 'The hair is tied in under the cloth; what is long hangs out below the knot.' }, headwrap: { label: 'Wrapped cloth', size: 'yes', hair: 'The hair is wound up inside the cloth; what is long hangs out below it.' }, felt: { label: 'Felt hat', size: 'yes', hair: LEFT } });
  /* the rig's own row of each new hat: the head's height its lower edge sits at, front, side and back, and how far it stands off the head */
  const ROWS = { bobble: { F: 1.480, S: 1.39, B: 1.35, e: 0.028 }, earflaps: { F: 1.474, S: 1.340, B: 1.268, e: 0.028 }, boater: { F: 1.496, S: 1.496, B: 1.496, e: 0.022 }, headscarf: { F: 1.474, S: 1.372, B: 1.300, e: 0.022 }, headwrap: { F: 1.470, S: 1.385, B: 1.345, e: 0.030 }, felt: { F: 1.492, S: 1.492, B: 1.492, e: 0.022 } };
  for (const [k, r] of Object.entries(ROWS)) { C.HATS[k] = r; if (C.OPTIONS.hat.indexOf(k) < 0) C.OPTIONS.hat.push(k); }
  /* and for a person from parts one of the rig's own sits higher in front: its edge took the top pixel of the eyes from a diagonal */
  const HAT_ROWS = { souwester: { F: 1.480, S: 1.42, B: 1.38, e: 0.024 } };
  const upTo = (X, z, d) => X.lowZ.map((v) => Math.max(z, v + (d || 0.012)));
  /* a round ball of cloth: rings of [height, share] */
  function pom(X, x, y, z, r, mat) { const { oct, put, same, HD } = X, R = [[-0.75, 0.62], [-0.2, 1], [0.45, 0.96], [0.90, 0.62]].map(([h, s]) => oct(x, y, z + r * h, r * s, r * s, r * s, r * s * 0.58)); for (let i = 0; i < 3; i++) for (let k = 0; k < 8; k++) { const j = (k + 1) % 8; put([R[i][k], R[i][j], R[i + 1][j], R[i + 1][k]], same(4, HD), mat, 'hat', { inside: [x, y, z] }); } put(R[3], same(8, HD), mat, 'hat', { inside: [x, y, z] }); }
  /* a flat piece of cloth between two rings [x, y, z, half-width, half-depth]. It hangs, so hair may show between it and the face */
  function flap(X, a, c, mat, edge) { const { put, same, HD, cen } = X, n = X.F.length, R = (p) => [[p[0] - p[3], p[1] - p[4], p[2]], [p[0] + p[3], p[1] - p[4], p[2]], [p[0] + p[3], p[1] + p[4], p[2]], [p[0] - p[3], p[1] + p[4], p[2]]], A = R(a), B = R(c), m = cen(A.concat(B)); for (let k = 0; k < 4; k++) { const j = (k + 1) % 4; put([A[k], A[j], B[j], B[k]], same(4, HD), k === 2 && edge || mat, 'hat', { inside: m }); } put(B, same(4, HD), mat, 'hat', { inside: m }); put(A, same(4, HD), mat, 'hat', { inside: m }); for (let i = n; i < X.F.length; i++) X.F[i].hangs = true; }
  /* the faces drawn since n, taken t tones down, so a turn-up, a knot or a bobble stands out from the crown whatever way it is turned */
  const down = (X, n, t) => { for (let i = n; i < X.F.length; i++) X.F[i].b = (X.F[i].b || 0) - t; };
  /* the faces drawn since n, all in tone m, whatever way they are turned */
  const flat = (X, n, m) => { for (let i = n; i < X.F.length; i++) Object.assign(X.F[i], { sn: [0, 0, 1], b: m - 4 }); };
  /* one row of the picture, as a height on the head; and the height that lies so many rows above the eyes, which is as low as the front of a hat may come (h rows when the eyes stand high) */
  const rowOf = (D) => 1 / (C.PX * D.kH * Math.cos(C.ELEV * Math.PI / 180)), over = ({ b, D }, r, h) => D.eyeZ + (b.eyeHeight === 'high' ? h : r) * rowOf(D);
  const HATS_DRAWN = {
    /* one piece of cloth from the crown to the shoulders, open round the face: its edge is a light roll, the brow under it lies in shade, a seam runs down the back */
    hood(X) { const { b, D, F, put, same, HD, NK, CH, cen, oct, hz, hwAt, fAt, zm, ringT, nw } = X, k = D.kH, px = 1 / (C.PX * k), row = rowOf(D), W8 = [0, 1, 2, 3, 4, 5, 6, 7], back = [3, 4, 5, 6, 7], front = [0, 1, 2];
      const q = (v, sk, mat, m, db, part) => { put(v, sk, mat, part || 'hat', { inside: [0, 0, cen(v)[2] - 0.010], db: db || 0 }); Object.assign(F[F.length - 1], { sn: [0, 0, 1], b: m - 4 }); };
      const wall = (P, Q, sides, a, c, mat, m, part) => { for (const i of sides) { const j = (i + 1) % 8; q([P[j], Q[j], Q[i], P[i]], [a, c, c, a], mat, m, 0, part); } }, cut = (R) => R.map((p) => [p[0], Math.min(p[1], yR), p[2]]), un = (R) => R.map((p) => [p[0] / k, p[1] / k, D.headZ + (p[2] - D.headZ) / k]); /* un: a ring of the neck or the shoulders, in the head's own metres */
      /* the coat's own hood is up, so none lies on its back; the ears are inside */
      for (let i = F.length; i--;) if (F[i].part === 'ear' || (F[i].part === 'collar' && !/^knit/.test(F[i].mat) && cen(F[i].v)[1] < 0.050 * nw)) F.splice(i, 1);
        else if (F[i].part === 'hair' && cen(F[i].v)[2] < D.eyeZ) F[i].db -= 0.030; /* a plait that only grazes the cloth stays inside; one that hangs in front shows */
      const w = Math.max(hwAt(1.26), hwAt(1.32), hwAt(1.40)) + 0.052, yR = D.HR[2][2] - 1.5 * px, zt = hz(1.522), zf = D.eyeZ + 3.0 * row, zh = hz(1.475);
      const T0 = oct(0, -0.016, zt + 0.082, w * 0.36, 0.046, 0.066, 0.036), T1 = oct(0, -0.010, zt + 0.050, w * 0.70, 0.100, 0.130, 0.070), T2 = oct(0, 0, zh, w, 0.168, 0.196, 0.104).map((p, i) => i < 4 ? [p[0], p[1], zf] : p), E = T2.map((p, i) => p.map((c, j) => c * 0.58 + T1[i][j] * 0.42)), A = oct(0, 0, hz(1.21), w, 0.176, 0.200, 0.080);
      const S = ringT(1.075, 0.014), bw = Math.max(w * k * 1.08, 0.144 * nw), sw = Math.max(bw + 0.030, S[0][0] * 1.06), sk = Math.max(-S[5][1], 0.205 * k + 0.010), B = un(oct(0, -0.004, zm(1.104), bw, 0.076 * nw, 0.206 * k, 0.060)), B1 = un(oct(0, -0.004, zm(1.118), bw - 0.004, 0.072 * nw, 0.206 * k - 0.004, 0.060)), S1 = un(oct(0, 0, zm(1.070), sw, 0.080 * nw, sk, 0.070));
      /* the brow in shade. It counts as the head, so an eye that stands high is drawn on it */
      const sh = (z, d) => oct(0, 0, D.eyeZ + z * row, hwAt(1.38) + 0.006, fAt(1.31 + Math.min(z, 1.85) * row / D.zs) + 0.006, 0.1, 0.066).map((p, i) => i === 0 || i === 3 ? [p[0], p[1], p[2] - d * row] : p); wall(sh(b.eyeHeight === 'high' ? 2.4 : 1.45, 0.7), sh(3.3, 0), front, HD, HD, 'hatD', 2, 'head');
      q(T0, same(8, HD), 'hat', 4); wall(T1, T0, W8, HD, HD, 'hat', 4); wall(T2, T1, back, HD, HD, 'hat', 3); wall(E, T1, front, HD, HD, 'hat', 3); wall(T2, E, front, HD, HD, 'hatL', 3);
      wall(cut(T2), cut(A), back, HD, HD, 'hat', 3); wall(cut(A), B, back, HD, NK, 'hat', 3); wall(S1, B1, W8, CH, NK, 'hat', 2);
      /* the roll beside the face: a strip on the side and one that faces forward, drawn in under the chin */
      for (const g of BOTH) { const y = yR + 0.003, x = w + 0.003, za = hz(1.21), zc = zf + 0.040, xi = (z) => hwAt(z) - 0.012, fold = (v, sk) => q(v.map((p) => [g * p[0], p[1], p[2]]), sk, 'hatL', 3, 0.004);
        fold([[xi(1.40), y, zc], [xi(1.26), y, za], [x, y, za], [x, y, zc]], same(4, HD)); fold([[x, y, zc], [x, y, za], [x, y - 0.050, za], [x, y - 0.050, zc]], same(4, HD));
        fold([[xi(1.26), y, za], [0.050, B[1][1], B[1][2]], [B[1][0], B[1][1], B[1][2]], [B[0][0], B[0][1], B[0][2]], [x, y, za]], [HD, NK, NK, NK, HD]); }
      /* the seam */
      const sx = 0.030, line = (y0, z0, y1, z1, c) => q([[-sx, y0, z0], [-sx, y1, z1], [sx, y1, z1], [sx, y0, z0]], [HD, c, c, HD], 'hat', 2, 0.012); line(-0.196, zh, -0.200, hz(1.21), HD); line(-0.200, hz(1.21), B[5][1], B[5][2], NK);
    },
    /* oiled cloth: a soft round crown and a brim that is short in front and hangs long over the neck. The fold between them is one unbroken line all round: the rig's was thinner than a pixel and broke up into dots, like eyes in the back of the head */
    souwester(X) { const { ringV, lowZ, wall, dome, put, same, cen, HD, e, F } = X, foot = ringV(lowZ, e), fold = ringV(lowZ.map((z, i) => z + (i < 4 ? 0.036 : 0.062)), e), out = [0.034, 0.022, 0.022, 0.034, 0.080, 0.100, 0.100, 0.080], down = [-0.004, 0.004, 0.004, -0.004, 0.026, 0.040, 0.040, 0.026]; let n = F.length; wall(foot, fold, 'hat'); flat(X, n, 2); dome(fold, [[1.50, 0.004, 1.02], [1.522, 0.016, 0.95]], 'hat');
      const edge = foot.map((p, i) => { const l = Math.hypot(p[0], p[1]); return [p[0] * (1 + out[i] / l), p[1] * (1 + out[i] / l), p[2] - down[i]]; }); n = F.length; for (let k = 0; k < 8; k++) { const j = (k + 1) % 8, q = [foot[k], foot[j], edge[j], edge[k]], m = cen(q); for (let i = 0; i < 4; i++) put([q[i], q[(i + 1) % 4], m], same(3, HD), 'hatL', 'hat', { inside: [m[0], m[1], m[2] - 0.2] }); } flat(X, n, 3); },
    /* a ship's cap: a black band, a crown that stands out over it and rises to the front, a gold badge, a short black peak */
    captain(X) { const { D, O8, wall, lid, put, same, HD, z0, P, F } = X, row = rowOf(D), z = Math.max(z0, over(X, 2.6, 3.6) + 2.2 * (D.kH / 0.65 - 1) * row), y = P.f, rise = (R, a) => R.map((p) => [p[0], p[1], p[2] + a * (p[1] + P.k) / (P.f + P.k)]);
      const A = O8(z + 1.05 * row, 0), W = rise(O8(z + 1.9 * row, 0.044, -0.004, 0.016, 0.016), 1.6 * row), T = rise(O8(z + 2.4 * row, 0.014, -0.036, -0.016, 0.026), 1.6 * row); let n = F.length; wall(O8(z, 0), A, 'cap'); flat(X, n, 1);
      n = F.length; wall(A, W, 'hat'); flat(X, n, 3); n = F.length; wall(W, T, 'hat'); lid(T, 'hat'); flat(X, n, 4);
      n = F.length; const front = (v, mat, db) => put(v, same(v.length, HD), mat, 'hat', { inside: [0, 0, z - 0.2], db }); front([[-0.118, -0.004], [0.118, -0.004], [0.100, 0.024], [0.050, 0.048], [-0.050, 0.048], [-0.100, 0.024]].map(([x, d]) => [x, y + d, z - d * 0.3]), 'cap', 0.004); flat(X, n, 3);
      n = F.length; front([[-0.085, y + 0.006, z + 0.1 * row], [0.085, y + 0.006, z + 0.1 * row], [0.006, y + 0.006, z + 2.5 * row], [-0.006, y + 0.006, z + 2.5 * row]], 'brass', 0.014); flat(X, n, 4); },
    /* a silk hat: a tall straight crown narrower than the head, a light band round its foot, a narrow brim */
    tophat(X) { const { D, HAT, O8, wall, lid, brim, z0, F } = X, row = rowOf(D), z = Math.max(z0, over(X, 2.6, 3.6) + 2.2 * (D.kH / 0.65 - 1) * row), at = (h) => O8(z + h, -0.050, -0.030, -0.040, -0.004), A = at(0), B = at(1.35 * row), T = at(HAT.h + 1.2 * row);
      for (const f of F) if ((f.part === 'hair' || f.part === 'head') && f.v.some((p) => p[2] > z - 0.012)) { f.v = f.v.map((p) => p[2] > z - 0.012 ? [p[0] * 0.66, p[1] * 0.74, p[2]] : p); if (f.part === 'head') f.b = (f.b || 0) - 1.6; } /* the head goes up into the narrow crown; the brow is in the shade of the brim */
      let n = F.length; wall(A, B, 'apron'); flat(X, n, 3); n = F.length; wall(B, T, 'hat'); flat(X, n, 2); n = F.length; lid(T, 'hat'); flat(X, n, 4);
      n = F.length; brim(at(0.004), O8(z + 0.004, 0.044, 0.038, 0.036, 0.034), 'hat'); flat(X, n, 4); },
    /* a knitted cap with a deep turn-up and a bobble */
    bobble(X) { const { ringV, lowZ, wall, dome, e, hz, F } = X, c1 = upTo(X, 1.470, 0.060), A = ringV(lowZ, e + 0.014), B = ringV(c1, e + 0.014); wall(A, B, 'hatL'); const n = F.length, D = ringV(c1.map((z) => z + 0.004), e); wall(B, D, 'hatD'); dome(D, [[1.50, 0.026, 1.06], [1.522, 0.044, 0.96]], 'hat'); down(X, n, 1.6); pom(X, 0, -0.020, hz(1.522) + 0.126, 0.096, 'hatL'); },
    /* flaps down over the ears, the front turned up; the fleece inside is in the trim colour */
    earflaps(X) { const { ringV, lowZ, wall, dome, crown, lid, oct, kAt, e, hz, hwAt, fAt, F } = X, A = ringV(upTo(X, 1.462), e); wall(ringV(lowZ, e), A, 'hat'); dome(A, [[1.50, 0.012, 1.02], [1.522, 0.034, 0.86]], 'hat');
      const n = F.length, w = hwAt(1.522), T = oct(0, -0.006, hz(1.522) + 0.070, w * 0.82, 0.070, kAt(1.522) * 0.64, 0.034); wall(crown(1.522, 0.034, 0.86), T, 'hat'); lid(T, 'hat'); flat(X, n, 4); /* a last small round on top, so it is no box */
      for (const q of F) if (q.part === 'hair' && q.v.every((p) => p[1] < 0.045 && p[1] > -0.060 && Math.abs(p[0]) > 0.050) && Math.max(...q.v.map((p) => p[2])) > hz(1.25)) q.v = q.v.map((p) => [p[0] * 0.78, p[1], p[2]]); /* the flaps press in the lock behind the ear */
      const f = fAt(1.45) + e; X.put([[-0.118, f + 0.010, hz(1.476)], [0.118, f + 0.010, hz(1.476)], [0.118, f + 0.022, hz(1.520)], [-0.118, f + 0.022, hz(1.520)]], X.same(4, X.HD), 'apron', 'hat', { inside: [0, 0, hz(1.40)], db: 0.010 }); for (const g of BOTH) { const x = hwAt(1.36) + e; flap(X, [g * (x + 0.004), -0.030, hz(1.428), 0.032, 0.098], [g * (x + 0.018), -0.018, hz(1.270), 0.030, 0.092], 'hatD', 'apron'); flap(X, [g * (x + 0.018), -0.018, hz(1.272), 0.030, 0.092], [g * (x + 0.008), -0.002, hz(1.160), 0.028, 0.050], 'hatD', 'apron'); } for (const q of F) if (q.part === 'hat' && q.mat === 'apron') Object.assign(q, { sn: [0, 0, 1], b: 0 }); },
    /* a soft sun hat: a round crown, an unbroken ribbon, a wide brim a tone lighter that dips in front. It sits a little higher than the rig's, whose ribbon showed at two corners only, like a pair of eyes */
    sunhat(X) { const { O8, wall, dome, brim, F } = X, z0 = X.z0 + 0.012, A = O8(z0 + 0.070, -0.004), n = F.length; wall(O8(z0, 0), A, 'hatD'); flat(X, n, 3); dome(A, [[1.50, 0.002, 1.0], [1.522, 0.014, 0.92]], 'hat'); brim(O8(z0 + 0.004, 0), O8(z0 + 0.010, 0.084, 0.036, 0.078, 0.034), 'hatL'); },
    /* stiff straw: a flat crown, a dark ribbon, a level brim */
    boater(X) { const { O8, wall, lid, brim, z0, F } = X, b = O8(z0 + 0.082, 0.000), t = O8(z0 + 0.128, -0.004); wall(O8(z0, 0.000), b, 'cap'); const n = F.length; wall(b, t, 'hatD'); down(X, n, 0.5); lid(t, 'hatL'); const n1 = F.length; brim(O8(z0 + 0.004, 0), O8(z0 + 0.010, 0.100, 0.060, 0.090, 0.030), 'hat'); down(X, n1, 0.6); },
    /* a square of cloth over the crown, knotted low behind with long ends */
    headscarf(X) { const { ringV, lowZ, wall, dome, e, hz, kAt, F } = X; for (const f of F) if (f.part === 'head') f.v = f.v.map((p) => p[2] > hz(1.37) && p[1] < 0 ? [p[0] * 0.93, p[1] * 0.90, p[2]] : p); /* the back of the skull stays inside the low back of the scarf */
      const B = ringV(lowZ.map((z) => z + 0.046), e + 0.006), A = ringV([1.480, 1.530, 1.530, 1.480, 1.420, 1.390, 1.390, 1.420], e); wall(ringV(lowZ, e + 0.006), B, 'hatL'); const n = F.length; wall(B, A, 'hat'); dome(A, [[1.50, 0.006, 0.90], [1.522, 0.034, 0.60]], 'hat'); down(X, n, 1);
      const y = -(kAt(1.30) + e + 0.020), z = hz(1.300); flap(X, [0, y, z - 0.036, 0.050, 0.030], [0, y, z + 0.036, 0.044, 0.026], 'hatD'); for (const g of BOTH) flap(X, [g * 0.028, y - 0.004, z - 0.016, 0.032, 0.016], [g * 0.104, y - 0.034, z - 0.270 + g * 0.030, 0.044, 0.014], 'hatL'); },
    /* a long cloth wound high round the head, its folds on the slant, tied in a small knot at one side */
    headwrap(X) { const { lowZ, ringV, e, hz, hwAt, fAt, kAt, oct, put, same, HD, F } = X, zb = over(X, 2.3, 3.5), z0 = Math.max(hz(1.452), zb), H = hz(1.522) + 0.150 - hz(1.452), W = hwAt(1.45) + e + 0.014, FR = fAt(1.45) + e, K = kAt(1.45) + e + 0.010;
      const at = (h) => { const s = h < 0.4 ? 1 + 0.05 * h / 0.4 : 1.05 - 0.42 * ((h - 0.4) / 0.6) ** 2, w = W * s, f = FR * s, k = K * s; return oct(0, -0.030 * h, z0 + H * h, w, f, k, 0.57 * Math.min(w, (f + k) / 2)); };
      /* a ring that climbs from one side of the head to the other, so the folds lie on the slant */
      const slant = (h, s) => [0, 1, 2, 3, 4, 5, 6, 7].map((i) => at(Math.min(1, Math.max(0, h + s * at(0)[i][0] / W)))[i]);
      const wind = (R, Q, mat, m) => { const n = F.length; for (let i = 0; i < 8; i++) { const j = (i + 1) % 8, v = [R[i], R[j], Q[j], Q[i]]; if (Math.hypot(...R[i].map((c, a) => c - Q[i][a])) + Math.hypot(...R[j].map((c, a) => c - Q[j][a])) > 0.002) put(v, same(4, HD), mat, 'hat', { inside: [0, 0, hz(1.42)], db: 0.004 }); } flat(X, n, m); };
      const L = ringV(lowZ, e).map((p) => p[1] > 0 ? [p[0], p[1], Math.max(p[2], zb - 0.4 * (FR - p[1]))] : p), a = slant(0.12, 0.12), a1 = slant(0.34, 0.12), c = slant(0.62, 0.16), c1 = slant(0.80, 0.16), T = at(1);
      wind(L, a, 'hat', 3); wind(a, a1, 'hat', 2); wind(a1, c, 'hat', 3); wind(c, c1, 'hat', 2); wind(c1, T, 'hat', 4); let n = F.length; put(T, same(8, HD), 'hat', 'hat', { inside: [0, 0, hz(1.42)] }); flat(X, n, 4);
      /* the knot sits low on one side, a short end hanging from it */
      const [x, y] = at(0.3)[3], z = z0 + H * 0.30; n = F.length; flap(X, [x * 0.99, y * 0.92, z, 0.026, 0.030], [x * 1.04, y * 0.60, z - 0.170, 0.026, 0.036], 'hat'); flat(X, n, 3); n = F.length; flap(X, [x * 0.90, y * 0.96, z + 0.040, 0.046, 0.040], [x * 0.94, y * 0.96, z - 0.040, 0.050, 0.046], 'hatL'); flat(X, n, 4); },
    /* soft felt: a tall crown pinched in at the front, a dark band, a wide brim */
    felt(X) { const { O8, wall, put, same, HD, z0, brim, F } = X, n = F.length, b = O8(z0 + 0.060, -0.002), t = O8(z0 + 0.200, -0.040, -0.030, -0.034, 0.004); wall(O8(z0, 0), b, 'cap'); wall(b, t, 'hat'); const m = t.map((p) => [p[0] * 0.40, p[1] * 0.84, p[2] - 0.030]); down(X, n, 0.8); wall(t, m, 'hatL'); put(m, same(8, HD), 'hatD', 'hat', { inside: [0, 0, z0], db: 0.004 }); brim(O8(z0 + 0.004, 0), O8(z0 + 0.010, 0.100, 0.056, 0.086, 0.034), 'hatL'); } };

  HATS.bucket.lowBrim = true;
  Object.assign(S, { HATS, HATS_DRAWN, HAT_ROWS });
})(typeof globalThis !== 'undefined' ? globalThis : window);
