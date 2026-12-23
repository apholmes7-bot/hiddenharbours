'use strict';
/* townExt.cjs: extensions of NmcMainStreet.msBlock (main-street/nmcMainStreet.js), after main-port-city-kit/frontages.cjs fitRoofs().
   A block with o.town set is built by the delivered msBlock; then its roof can be replaced (side, hip, mansard, sidegam) and parts the
   street builder lacks are added with its own primitives (pots, tank, bulkhead, dormers, oriels, a fire stair, a portico).
   No other kit is changed: this wraps the builder inside one vm host. */
function ramps(R) {
  const alias = { clapW: 'trimW', clapCream: 'cream', clapButter: 'butter', clapMint: 'mintB', clapSky: 'skyB', clapPink: 'pinkB', clapBarn: 'barn', clapNavy: 'blueS', clapTerra: 'terra',
    shingleC: 'cedarN', shingleW: 'shingle', shingleS: 'sage2', clapPlum: 'plum', clapTeal: 'clapT' };
  for (const k in alias) if (!R[k] && R[alias[k]]) R[k] = R[alias[k]];
  R.slateB = ['#23282e', '#2d333a', '#383f47', '#444c55', '#525a63', '#626b74']; R.roofBr = ['#33261d', '#433328', '#544234', '#665242', '#786352', '#8b7564'];
  R.roofGn = ['#1f3029', '#283d34', '#334b40', '#3f5a4d', '#4d6b5c', '#5e7d6d']; R.roofRd = ['#43201a', '#552a22', '#68362c', '#7b4438', '#8d5447', '#9f6658'];
  return R; }
module.exports = install; install.ramps = ramps;
function install(host) {
  const ns = host.NmcStores, SL = host.NmcShoreLane.lib, build = ns.B.msBlock, R = ns.RAMP;
  const { F, box, plate, flat, stick, cyl, fbox, lamp, letters, textW, TEX, md, hsh } = ns.lib, { wallX, roofQ, rail } = SL;
  // painted clapboards and shingles: the kits' own ramps under names msBlock reads as boards
  ramps(R);
  /* every wall and roof pattern repeats each 4 m (128 px), so that one swatch serves every building of its material (parts.cjs) */
  const repeat = (f) => (u, v, ...r) => f(((u % 4) + 4) % 4, v, ...r);
  for (const k of ['brick', 'stoneC', 'clap', 'shingle']) if (TEX[k]) TEX[k] = repeat(TEX[k]);
  const shingles = repeat((u, v) => { const row = Math.floor(v / .25), cu = u + (row % 2) * .22; if (md(v, .25) < .0625) return -1; const t = hsh(Math.floor(cu / .44), row, 19); return t < .16 ? 1 : 0; });
  const slates = repeat((u, v) => { const row = Math.floor(v / .25), cu = u + (row % 2) * .19; if (md(v, .25) < .0625) return -1; const t = hsh(Math.floor(cu / .375), row, 23); return t < .13 ? 1 : t > .9 ? -1 : 0; });
  const rtexOf = (t) => t === 'slate' ? slates : t === 'seam' ? TEX.seamRoof || TEX.seam : shingles;
  const P2 = (a, b, s) => a + (b - a) * s;

  function sashWin(C, M, h, z, dress, sash, em) { const T = (u0, u1, z0, z1, a, b, m) => fbox(C, M, u0, u1, z0, z1, a, b, m || sash, { tag: 'win.sash' });
    const g = (pts, m) => F(C, pts, m, { tag: 'win.glass', em });
    g([M(h.u0, h.z0, z), M(h.u1, h.z0, z), M(h.u1, h.z1, z), M(h.u0, h.z1, z)], 'glass'); g([M(h.u0 + .07, h.z1 - .42, z + .005), M(h.u0 + .28, h.z1 - .42, z + .005), M(h.u0 + .1, h.z1 - .14, z + .005)], 'glassHi');
    const um = (h.u0 + h.u1) / 2, zm = (h.z0 + h.z1) / 2; T(h.u0, h.u0 + .06, h.z0, h.z1, z, z + .05); T(h.u1 - .06, h.u1, h.z0, h.z1, z, z + .05); T(h.u0, h.u1, zm - .035, zm + .035, z, z + .06); if (h.u1 - h.u0 > .7) T(um - .02, um + .02, h.z0, h.z1, z, z + .04);
    if (dress) { T(h.u0 - .1, h.u1 + .1, h.z0 - .1, h.z0, -.02, .08, dress); T(h.u0 - .09, h.u0, h.z0, h.z1, -.02, .035, dress); T(h.u1, h.u1 + .09, h.z0, h.z1, -.02, .035, dress); T(h.u0 - .12, h.u1 + .12, h.z1, h.z1 + .13, -.02, .05, dress); } }

  /* a dormer on a south slope: zAt(n) the slope's height, nAt(z) its inverse, d { e, w, n, h, t gable|shed|flat|arch, mat, tex, win w|W } */
  function dormer(C, d, S) { const hw = (d.w || 1.4) / 2, n = d.n, zf = S.zAt(n) - .04, ze = zf + (d.h || 1.45), t = d.t || 'gable', zr = t === 'gable' ? ze + hw * (d.p || .8) : ze, m = d.mat || S.clad, tx = TEX[d.tex || S.ctex], tr = S.trim;
    const outline = t === 'gable' ? [[0, zf], [2 * hw, zf], [2 * hw, ze], [hw, zr], [0, ze]] : [[0, zf], [2 * hw, zf], [2 * hw, ze], [0, ze]];
    const wn = d.win === 'W' ? 2 : d.win === 'WW' ? 3 : 1, ww = wn === 1 ? Math.min(.82, 2 * hw - .42) : .7, gap = .12, tot = wn * ww + (wn - 1) * gap, hol = [];
    for (let i = 0; i < wn; i++) { const u0 = hw - tot / 2 + i * (ww + gap); hol.push({ u0, u1: u0 + ww, z0: zf + .28, z1: ze - .12 }); }
    const Wd = wallX(C, { a: [d.e - hw, n], b: [d.e + hw, n], out: [0, -1], outline, holes: hol, mat: m, tex: tx, inMat: 'plaster', revMat: tr, t: .12, tag: 'dormer.face' });
    for (const h of hol) sashWin(C, Wd.M, h, -.05, null, tr, 'win:' + C.win++);
    for (const e of [d.e - hw, d.e + hw]) box(C, e - .06, e + .06, n - .03, n + .04, zf, ze, tr, { tag: 'dormer.trim' });
    box(C, d.e - hw - .06, d.e + hw + .06, n - .05, n + .03, zf - .02, zf + .12, tr, { tag: 'dormer.sill' });
    const nE = S.nAt(ze), nR = S.nAt(zr);
    for (const sg of [-1, 1]) { const e = d.e + sg * hw, p = [[e, n, zf], [e, nE, ze], [e, n, ze]]; F(C, sg > 0 ? p : [p[1], p[0], p[2]], m, { tag: 'dormer.cheek' }); }
    const ov = .13, nf = n - .16, rm = d.roof || S.roof, rt = rtexOf(S.rtex);
    if (t === 'gable') { const de = hw + ov, zl = ze - ov * .8; roofQ(C, [d.e + de, nf, zl], [d.e + de, S.nAt(zl), zl], [d.e, nR, zr], [d.e, nf, zr], rm, { tex: rt }); roofQ(C, [d.e - de, S.nAt(zl), zl], [d.e - de, nf, zl], [d.e, nf, zr], [d.e, nR, zr], rm, { tex: rt });
      for (const sg of [-1, 1]) stick(C, [d.e + sg * de, nf - .01, zl - .02], [d.e, nf - .01, zr - .02], .12, tr, { tag: 'dormer.rake' }); }
    else { const rise = t === 'shed' ? .3 : .04, zb = ze + (S.nAt(ze) - n) * rise, nb = S.nAt(zb + .2); roofQ(C, [d.e - hw - ov, nf, ze], [d.e + hw + ov, nf, ze], [d.e + hw + ov, nb, zb + .1], [d.e - hw - ov, nb, zb + .1], rm, { tex: t === 'shed' ? rt : null });
      box(C, d.e - hw - ov, d.e + hw + ov, nf - .02, nf + .06, ze - .16, ze + .03, tr, { tag: 'dormer.fascia' }); } }

  function chimney(C, e, n, zb, zt, o) { o = o || {}; const a = (o.w || .72) / 2, b = (o.d || .56) / 2, m = o.mat || 'brick', cap = o.cap || 'stoneL'; box(C, e - a, e + a, n - b, n + b, zb, zt, m, { tag: 'roof.chimney', tex: m.startsWith('stone') ? TEX.stoneC : TEX.brick });
    box(C, e - a - .07, e + a + .07, n - b - .07, n + b + .07, zt, zt + .14, cap, { tag: 'roof.chimneyCap' }); const np = o.pots == null ? 2 : o.pots; for (let i = 0; i < np; i++) { const x = e + (i - (np - 1) / 2) * .34; box(C, x - .1, x + .1, n - .1, n + .1, zt + .14, zt + .46, 'terra', { tag: 'roof.pot' }); } }
  function skylight(C, S, d) { const hw = (d.w || .9) / 2, L = d.l || 1.0, a = S.zAt(d.n) + .06, b = S.zAt(d.n + L) + .06; F(C, [[d.e - hw - .07, d.n - .07, a - .02], [d.e + hw + .07, d.n - .07, a - .02], [d.e + hw + .07, d.n + L + .07, b + .02], [d.e - hw - .07, d.n + L + .07, b + .02]], 'frame', { tag: 'roof.skylight' });
    F(C, [[d.e - hw, d.n, a + .05], [d.e + hw, d.n, a + .05], [d.e + hw, d.n + L, b + .05], [d.e - hw, d.n + L, b + .05]], 'glass', { tag: 'roof.skylight', em: 'sky:' + C.win++ }); }

  /* a hipped slope: its courses run level whatever the outline (uv: along the eave, up the slope) */
  function slope(C, pts, m, tex, tag) { const a = pts[0], b = pts[1], ew = Math.abs(b[0] - a[0]) > Math.abs(b[1] - a[1]), t = pts[2], hz = Math.abs(t[2] - a[2]), hr = ew ? Math.abs(t[1] - a[1]) : Math.abs(t[0] - a[0]), k = Math.hypot(hz, hr) / (hz || 1); F(C, pts, m, { tag: tag || 'roof.plane', tex: tex || null, uv: pts.map(p => [ew ? p[0] : p[1], (p[2] - a[2]) * k]) }); }

  /* pitched roofs over an attached block, z the wall head */
  function roof(C, o, z, brick, cfg) { const T = o.top, hw = o.w / 2, d = o.d, ov = T.ov != null ? T.ov : .28, l = -hw - (T.side != null ? T.side : .1), r = -l, N0 = -ov, N1 = d + ov, rm = T.roof || 'roofA', rt = rtexOf(T.rtex), tr = cfg.dress, cl = o.clad;
    const fas = (za, m) => { box(C, l, r, N0 - .05, N0 + .08, za - .2, za + .02, m || tr, { tag: 'roof.fascia' }); };
    if (T.t === 'side') { const rN = d * (T.r || .5), zR = z + T.rise, sl = T.rise / rN, zE = z - ov * sl, S = { zAt: (n) => z + n * sl, nAt: (h) => (h - z) / sl, clad: T.dmat || cl, ctex: /^shingle/.test(T.dmat || cl) ? 'shingle' : 'clap', trim: tr, roof: rm, rtex: T.rtex };
      if (/^brick|^stone/.test(S.clad)) S.clad = 'clapW';
      roofQ(C, [l, N0, zE], [r, N0, zE], [r, rN, zR], [l, rN, zR], rm, { tex: rt }); const sb = T.rise / (d - rN), zB = z - ov * sb; roofQ(C, [r, N1, zB], [l, N1, zB], [l, rN, zR], [r, rN, zR], rm, { tex: rt });
      for (const e of [-hw, hw]) F(C, [[e, 0, z], [e, d, z], [e, rN, zR - .03]], cl, { tag: 'roof.end' });
      for (const e of [l, r]) { stick(C, [e, N0, zE - .05], [e, rN, zR - .05], .13, tr, { tag: 'roof.rake' }); stick(C, [e, N1, zB - .05], [e, rN, zR - .05], .13, tr, { tag: 'roof.rake' }); }
      stick(C, [l, rN, zR + .03], [r, rN, zR + .03], .14, rm, { tag: 'roof.ridge' }); fas(zE);
      for (const q of T.dorm || []) dormer(C, Object.assign({ n: .55 }, q), S); for (const q of T.sky || []) skylight(C, S, q);
      if (T.xgable) { const g = T.xgable, gw = g.w / 2, zt = z + gw * (g.p || .85), e = g.e || 0, nM = S.nAt(zt); const hol = [{ u0: gw - .4, u1: gw + .4, z0: z + .25, z1: z + Math.min(1.7, gw * (g.p || .85) - .75) }];
        const Wg = wallX(C, { a: [e - gw, -.02], b: [e + gw, -.02], out: [0, -1], outline: [[0, z - .3], [2 * gw, z - .3], [2 * gw, z], [gw, zt], [0, z]], holes: hol, mat: cl, tex: cfg.ctex, inMat: 'plaster', revMat: tr, t: .15, tag: 'roof.xgable' }); sashWin(C, Wg.M, hol[0], -.08, tr, 'trimW', 'win:' + C.win++);
        const de = gw + .22, zl = z - .22 * (g.p || .85), nl = S.nAt(zl), nf = -.02 - .25; roofQ(C, [e + de, nf, zl], [e + de, Math.max(nl, -.2), zl], [e, nM, zt], [e, nf, zt], rm, { tex: rt }); roofQ(C, [e - de, Math.max(nl, -.2), zl], [e - de, nf, zl], [e, nf, zt], [e, nM, zt], rm, { tex: rt });
        for (const sg of [-1, 1]) stick(C, [e + sg * de, nf - .02, zl - .03], [e, nf - .02, zt - .03], .16, tr, { tag: 'roof.rake' }); }
      return { zR, S }; }
    if (T.t === 'hip') { const p = T.rise / Math.min(d / 2, hw), rn = d / 2, zR = z + T.rise, zE = z - ov * p, L = -hw - ov, Rr = hw + ov, ins = Math.min(hw - .3, d / 2) * (T.ins || 1), a = [-hw + ins, rn, zR], b = [hw - ins, rn, zR];
      slope(C, [[L, N0, zE], [Rr, N0, zE], b, a], rm, rt); slope(C, [[Rr, N1, zE], [L, N1, zE], a, b], rm, rt); slope(C, [[Rr, N0, zE], [Rr, N1, zE], b], rm, rt); slope(C, [[L, N1, zE], [L, N0, zE], a], rm, rt);
      stick(C, a, b, .15, rm, { tag: 'roof.ridge' }); for (const [q, c] of [[[L, N0, zE], a], [[Rr, N0, zE], b], [[L, N1, zE], a], [[Rr, N1, zE], b]]) stick(C, [q[0], q[1], q[2] + .05], [c[0], c[1], c[2] + .05], .15, rm, { tag: 'roof.hip' });
      box(C, L, Rr, N0 - .05, N0 + .1, zE - .22, zE + .02, tr, { tag: 'roof.fascia' });
      const sl = T.rise / rn, S = { zAt: (n) => z + n * p * (d / 2 > hw ? 1 : 1), nAt: (h) => (h - z) / (T.rise / rn), clad: T.dmat || 'clapW', ctex: 'clap', trim: tr, roof: rm, rtex: T.rtex }; S.zAt = (n) => z + n * sl;
      for (const q of T.dorm || []) dormer(C, Object.assign({ n: .7 }, q), S); for (const q of T.sky || []) skylight(C, S, q); return { zR, S }; }
    if (T.t === 'mansard') { const zm = z + (T.h || 2.35), bk = T.bk || 1.05, sl = (zm - z) / (bk + .1), S = { zAt: (n) => z + (n + .1) * sl, nAt: (h) => (h - z) / sl - .1, clad: T.dmat || 'clapW', ctex: 'clap', trim: tr, roof: rm, rtex: T.rtex }, up = T.upper || 'roofT';
      const lo = [-hw - .1, hw + .1], hi = [-hw + bk, hw - bk], nb = d - bk;
      slope(C, [[lo[0], -.1, z], [lo[1], -.1, z], [hi[1], bk, zm], [hi[0], bk, zm]], rm, rt); slope(C, [[lo[1], -.1, z], [lo[1], d + .1, z], [hi[1], nb, zm], [hi[1], bk, zm]], rm, rt); slope(C, [[lo[0], d + .1, z], [lo[0], -.1, z], [hi[0], bk, zm], [hi[0], nb, zm]], rm, rt); slope(C, [[lo[1], d + .1, z], [lo[0], d + .1, z], [hi[0], nb, zm], [hi[1], nb, zm]], rm, rt);
      F(C, [[hi[0], bk, zm], [hi[1], bk, zm], [hi[1], nb, zm], [hi[0], nb, zm]], up, { tag: 'roof.membrane' }); const zR = zm;
      for (const [p0, p1] of [[[hi[0], bk], [hi[1], bk]], [[hi[1], bk], [hi[1], nb]], [[hi[1], nb], [hi[0], nb]], [[hi[0], nb], [hi[0], bk]]]) stick(C, [p0[0], p0[1], zm + .03], [p1[0], p1[1], zm + .03], .2, tr, { tag: 'roof.coping' });
      for (const [p0, p1] of [[[lo[0], -.1, z], [hi[0], bk, zm]], [[lo[1], -.1, z], [hi[1], bk, zm]]]) stick(C, p0, p1, .13, rm, { tag: 'roof.hip' });
      const M = (u, zz, off) => [-hw + u, -off, zz]; crown(C, M, 0, o.w, z, tr); for (const w of T.dorm || []) dormer(C, Object.assign({ n: .06, h: 1.6 }, w), S); return { zR, zm, S }; }
    if (T.t === 'sidegam') { const n1 = T.bk || 1.35, z1 = z + (T.h || 2.1), rN = d / 2, zR = z1 + (T.rise || 1.5), s1 = (z1 - z) / n1, zE = z - ov * .9, S = { zAt: (n) => z + n * s1, nAt: (h) => h <= z1 ? (h - z) / s1 : n1 + (h - z1) * (rN - n1) / (zR - z1), clad: T.dmat || cl, ctex: /^shingle/.test(T.dmat || cl) ? 'shingle' : 'clap', trim: tr, roof: rm, rtex: T.rtex };
      roofQ(C, [l, N0, zE], [r, N0, zE], [r, n1, z1], [l, n1, z1], rm, { tex: rt }); roofQ(C, [l, n1, z1], [r, n1, z1], [r, rN, zR], [l, rN, zR], rm, { tex: rt }); roofQ(C, [r, N1, zE], [l, N1, zE], [l, d - n1, z1], [r, d - n1, z1], rm, { tex: rt }); roofQ(C, [r, d - n1, z1], [l, d - n1, z1], [l, rN, zR], [r, rN, zR], rm, { tex: rt });
      for (const e of [-hw, hw]) F(C, [[e, 0, z], [e, d, z], [e, d - n1, z1], [e, rN, zR - .03], [e, n1, z1]], cl, { tag: 'roof.end' });
      for (const e of [l, r]) { stick(C, [e, N0, zE - .05], [e, n1, z1 - .05], .13, tr, { tag: 'roof.rake' }); stick(C, [e, n1, z1 - .05], [e, rN, zR - .05], .13, tr, { tag: 'roof.rake' }); } stick(C, [l, rN, zR + .03], [r, rN, zR + .03], .14, rm, { tag: 'roof.ridge' }); fas(zE);
      for (const q of T.dorm || []) dormer(C, Object.assign({ n: .35, t: 'shed' }, q), S); return { zR, S }; }
    throw Error('roof ' + T.t); }
  // msBlock's own bracket cornice, at a wall head
  function crown(C, M, u0, u1, z, ds) { fbox(C, M, u0, u1, z - .72, z - .26, 0, .06, ds, { tag: 'cornice.frieze' }); for (let u = u0 + .3; u <= u1 - .25; u += .85) fbox(C, M, u - .07, u + .07, z - .62, z - .12, 0, .34, ds, { tag: 'cornice.bracket' }); fbox(C, M, u0 - .12, u1 + .12, z - .12, z + .06, 0, .44, ds, { tag: 'cornice.crown' }); }

  /* a splayed bay window over the shopfront: o.oriels [{ e, w, k0, k1, clad, d }] storeys k0..k1 */
  function oriel(C, o, q, Z, cfg) { const w = q.w || 2.3, d = q.d || .62, s = q.s || .52, e = q.e, k0 = q.k0 != null ? q.k0 : 1, k1 = q.k1 || k0, zb = Z[k0] + (q.lift != null ? q.lift : .3), zt = Z[k1 + 1] - (q.top != null ? q.top : .55), cl = q.clad || (cfg.brick ? 'clapW' : o.clad), tr = q.trim || 'trimW', tx = TEX[/^shingle/.test(cl) ? 'shingle' : /^clap/.test(cl) ? 'clap' : 'panel'];
    const pts = [[e - w / 2, 0], [e - w / 2 + s, -d], [e + w / 2 - s, -d], [e + w / 2, 0]], f = q.clad || cl;
    for (let i = 0; i < 3; i++) { const a = pts[i], b = pts[i + 1], L = Math.hypot(b[0] - a[0], b[1] - a[1]), out = [(b[1] - a[1]) / L, -(b[0] - a[0]) / L], hol = [], n = i === 1 ? (L > 1.9 ? 2 : 1) : 1;
      for (let k = k0; k <= k1; k++) for (let j = 0; j < n; j++) { const c = L * (j + .5) / n, ww = i === 1 ? Math.min(.95, L / n - .24) : Math.min(.56, L - .2); hol.push({ u0: c - ww / 2, u1: c + ww / 2, z0: Z[k] + .8, z1: Math.min(Z[k + 1] - .75, Z[k] + 2.55, zt - .3), k }); }
      const Wf = wallX(C, { a, b, out, outline: [[0, zb], [L, zb], [L, zt], [0, zt]], holes: hol, mat: f, tex: tx, inMat: 'plaster', revMat: tr, t: .1, tag: 'oriel.wall' }); for (const h of hol) sashWin(C, Wf.M, h, -.05, null, tr, 'win:' + (h.k * 100 + 50 + Math.round((e + o.w) * 3)));
      fbox(C, Wf.M, -.03, L + .03, zb - .02, zb + .16, 0, .06, tr, { tag: 'oriel.sill' }); fbox(C, Wf.M, -.03, L + .03, zt - .2, zt + .04, 0, .12, tr, { tag: 'oriel.cornice' }); for (let k = k0 + 1; k <= k1; k++) fbox(C, Wf.M, 0, L, Z[k] - .1, Z[k] + .12, 0, .04, tr, { tag: 'oriel.band' });
      for (const u of [0, L]) fbox(C, Wf.M, u - .05, u + .05, zb, zt, -.02, .04, tr, { tag: 'oriel.post' }); }
    const zr = zt + (q.rise || .5), rm = q.roof || (o.top && o.top.roof) || 'roofA', x = .16; const P = [[pts[0][0] - x, .02, zt], [pts[1][0] - x * .4, -d - x, zt], [pts[2][0] + x * .4, -d - x, zt], [pts[3][0] + x, .02, zt]], a = [e - w / 2 + s, .02, zr], b = [e + w / 2 - s, .02, zr];
    F(C, [P[1], P[2], b, a], rm, { tag: 'oriel.roof' }); F(C, [P[0], P[1], a], rm, { tag: 'oriel.roof' }); F(C, [P[2], P[3], b], rm, { tag: 'oriel.roof' });
    F(C, [[pts[1][0], -d, zb], [pts[0][0], 0, zb - .05], [pts[3][0], 0, zb - .05], [pts[2][0], -d, zb]], tr, { tag: 'oriel.soffit', b: -1 }); for (const c of [pts[1][0] + .1, pts[2][0] - .1]) { stick(C, [c, -d + .06, zb - .02], [c, -.02, zb - .5], .1, tr, { tag: 'oriel.bracket' }); } }

  /* an iron fire stair on the front: a landing a storey from 1 up, a flight between: o.fire { e0, e1, d, hand } */
  function fireStair(C, q, Z) { const { e0, e1 } = q, d = q.d || 1.05, m = 'iron', nk = Z.length - 2; for (let k = 1; k <= nk; k++) { const z = Z[k] + .45; box(C, e0, e1, -d, -.02, z - .07, z, m, { tag: 'fire.landing', b: 1 });
      for (const n of [-d, -.03]) { if (n < -.5) { stick(C, [e0, n, z + .95], [e1, n, z + .95], .05, m, { tag: 'fire.rail' }); stick(C, [e0, n, z + .5], [e1, n, z + .5], .035, m, { tag: 'fire.rail' }); const np = Math.max(2, Math.round((e1 - e0) / .5)); for (let i = 0; i <= np; i++) { const e = P2(e0, e1, i / np); stick(C, [e, n, z], [e, n, z + .95], .04, m, { tag: 'fire.post' }); } } }
      for (const e of [e0, e1]) stick(C, [e, -d, z + .95], [e, 0, z + .95], .045, m, { tag: 'fire.rail' }); for (const e of [e0 + .2, e1 - .2]) stick(C, [e, -d + .05, z - .06], [e, -.02, z - .75], .06, m, { tag: 'fire.brace' });
      if (k < nk) { const zt = Z[k + 1] + .45, L = q.hand === 'L', a = L ? e1 - .35 : e0 + .35, b = L ? e0 + .75 : e1 - .75, nn = -d * .5; for (const dn of [-.24, .24]) stick(C, [a, nn + dn, z], [b, nn + dn, zt], .07, m, { tag: 'fire.stringer' }); const nt = Math.round((zt - z) / .24); for (let i = 1; i < nt; i++) { const e = P2(a, b, i / nt), zz = P2(z, zt, i / nt); box(C, e - .11, e + .11, nn - .24, nn + .24, zz - .02, zz + .02, m, { tag: 'fire.tread', b: 1 }); } } }
    const e = q.hand === 'L' ? e0 + .4 : e1 - .4, zl = Z[1] + .4; if (q.ladder !== false) { for (const x of [-.2, .2]) stick(C, [e + x, -d - .02, zl - 1.5], [e + x, -d - .02, zl], .05, m, { tag: 'fire.ladder' }); for (let z = zl - 1.4; z < zl; z += .3) stick(C, [e - .2, -d - .02, z], [e + .2, -d - .02, z], .035, m, { tag: 'fire.ladder' }); } }

  /* a stone or timber portico: steps, columns, an entablature carrying the words and a pediment: o.portico { w, d, h, n, mat, word, ink, roof, e } */
  function portico(C, q, z0) { const w = q.w, d = q.d || 2, h = q.h || 3.6, m = q.mat || 'stoneL', e = q.e || 0, a = e - w / 2, b = e + w / 2, n = q.n || 4, fz = z0 + (q.rise || .3), zt = fz + h;
    box(C, a - .15, b + .15, -d - .1, 0, -.15, fz, q.base || 'stoneL', { tag: 'porch.base' }); const ns2 = q.steps || 3; for (let i = 1; i <= ns2; i++) box(C, a + .2 - i * .06, b - .2 + i * .06, -d - .1 - i * .3, -d - .1 - (i - 1) * .3, -.15, fz - i * fz / (ns2 + .6), q.base || 'stoneL', { tag: 'porch.step', b: i % 2 ? 0 : 1 });
    for (let i = 0; i < n; i++) { const x = P2(a + .3, b - .3, i / (n - 1)); box(C, x - .26, x + .26, -d + .02, -d + .54, fz, fz + .16, m, { tag: 'porch.base' }); cyl(C, x, -d + .28, .19, fz + .16, zt - .2, 10, m, { tag: 'porch.column' }); box(C, x - .27, x + .27, -d + .01, -d + .55, zt - .2, zt, m, { tag: 'porch.capital' }); }
    box(C, a, b, -d, 0, zt, zt + .66, m, { tag: 'porch.entablature' }); box(C, a - .12, b + .12, -d - .14, 0, zt + .66, zt + .8, m, { tag: 'cornice.cap' }); const zp = zt + .8, hp = q.ped || w * .2, rm = q.roof || 'roofA';
    F(C, [[a, -d, zp], [b, -d, zp], [e, -d, zp + hp]], m, { tag: 'porch.pediment', b: -1 }); roofQ(C, [b + .2, -d - .18, zp - .05], [b + .2, 0, zp - .05], [e, 0, zp + hp + .06], [e, -d - .18, zp + hp + .06], rm, { tex: null }); roofQ(C, [a - .2, 0, zp - .05], [a - .2, -d - .18, zp - .05], [e, -d - .18, zp + hp + .06], [e, 0, zp + hp + .06], rm, { tex: null });
    for (const sg of [-1, 1]) stick(C, [e + sg * (w / 2 + .18), -d - .16, zp - .02], [e, -d - .16, zp + hp + .02], .16, m, { tag: 'porch.rake' });
    if (q.word) letters(C, q.word, e, -d, zt + (textW(q.word, 2) <= w - .4 ? .03 : .2), textW(q.word, 2) <= w - .4 ? 2 : 1, q.ink || 'navy', { d: .03 }); lamp(C, e, -d / 2, zt - .3, '#ffd39a', .5, 4); }

  /* door and shop heads brought to the port's 2.33 m leaf: the city shops' own fit (frontages.cjs), the valance words moved whole */
  function fitOpenings(C) { const floor = .15, head = 3.3, drop = (h) => h <= 0 || h >= head ? 0 : h < 2.62 ? .29 * h / 2.62 : .29 * (head - h) / (head - 2.62);
    for (const f of C.out) { if (f.keep) continue; if (f.tag === 'sign.letter') { const c = f.v.reduce((s, p) => s + p[2], 0) / f.v.length, k = c - floor < head ? drop(f.z0ref != null ? f.z0ref : 2.3) : 0; f.v = f.v.map(([x, y, z]) => [x, y, z - k]); continue; } f.v = f.v.map(([x, y, z]) => [x, y, z - drop(z - floor)]); } }

  ns.B.msBlock = function (C) { const o = C.s.o; if (!o.town) return build(C);
    const T = o.top || { t: 'flat' }, own = /^(side|hip|mansard|sidegam)$/.test(T.t), cl = o.clad || 'brick', brick = !/^clap|^shingle/.test(cl), cfg = { brick, clad: cl, ctex: TEX[o.tex || (brick ? 'brick' : /^shingle/.test(cl) ? 'shingle' : 'clap')], dress: o.dress || (brick ? 'stoneL' : 'trimW') };
    let S2 = C; if (own) { const o2 = Object.assign({}, o, { top: { t: 'gable', rise: .02, ov: .3, roof: 'roofA' }, roof: {} }); S2 = Object.assign(Object.create(null), C, { s: Object.assign({}, C.s, { o: o2 }) }); }
    build(S2); if (own) { C.out = S2.out.filter(f => !/^(roof\.|gable\.barge|ms\.wall\.N)/.test(f.tag || '')); const Hw = o.fl.reduce((a, b) => a + b); for (const f of C.out) if (/^face\.pier/.test(f.tag || '')) f.v = f.v.map(p => [p[0], p[1], Math.min(p[2], Hw - .3)]); for (const f of C.out) if (/^face\.(frieze|cornerboard)/.test(f.tag || '')) f.v = f.v.map(p => [p[0], p[1], p[2] > Hw - .4 ? p[2] - .16 : p[2]]); C.win = S2.win; C.dims = S2.dims; C.door = S2.door; }
    const Z = [0]; for (const h of o.fl) Z.push(Z[Z.length - 1] + h); const H = Z[Z.length - 1]; if ((o.bays || []).some(b => b.s)) { fitOpenings(C); let u = -o.w / 2 + (o.chamW || 0); for (const b of o.bays) { const c = u + b.w / 2; u += b.w; if (!b.s || !b.s.lamps) continue; const sc = textW(b.s.word, 2) <= b.w - .5 ? 2 : 1, x = Math.min(b.w / 2 - .22, textW(b.s.word, sc) / 2 + .32), hd = 3.45;
      for (const e of [c - x, c + x]) { stick(C, [e, -.02, hd + 1.02], [e, -.5, hd + 1.1], .035, 'iron', { tag: 'shop.goose' }); stick(C, [e, -.5, hd + 1.1], [e, -.56, hd + 1.0], .035, 'iron', { tag: 'shop.goose' }); cyl(C, e, -.56, .1, hd + .86, hd + 1.0, 6, 'iron', { tag: 'shop.goose', top: 'iron' }); lamp(C, e, -.56, hd + .84, '#ffd9a0', .5, 3.0); } } }
    if (!own && (o.top.t === 'gable' || o.top.t === 'false')) for (const f of C.out) if (/^(ms\.wall\.N|wall\.inside)/.test(f.tag || '')) f.v = f.v.map(p => p[2] > H + .02 ? [p[0], p[1], Math.max(H, p[2] - .16)] : p);
    let top = null, zc = H; if (own) { top = roof(C, o, H, brick, cfg); zc = top.zR; C.dims = Object.assign({}, C.dims, { h: top.zR }); }
    for (const q of o.chim || []) { const [e, n, x] = q, y = x || {}, zb = own ? Math.min(top.S.zAt(Math.max(0, Math.min(n, o.d - n))), zc) - .7 : H - .4, zt = (own ? zc : T.t === 'gable' || T.t === 'false' ? H + (T.rise || 2) : H + (T.par || 1)) + (y.up != null ? y.up : .9); chimney(C, e, n, zb, zt, Object.assign({ mat: brick && /^brick/.test(cl) ? cl : 'brick' }, y)); C.dims.h = Math.max(C.dims.h, zt + .5); }
    if (o.tank) { const [e, n] = o.tank, z = H + 1.5; for (const [a, b] of [[-.7, -.7], [.7, -.7], [-.7, .7], [.7, .7]]) stick(C, [e + a, n + b, H], [e + a * .8, n + b * .8, z], .12, 'iron', { tag: 'roof.tankLeg' }); box(C, e - .95, e + .95, n - .95, n + .95, z, z + .1, 'wood', { tag: 'roof.tankDeck' }); cyl(C, e, n, .9, z + .1, z + 1.9, 14, 'cedarN', { tag: 'roof.tank', top: 'roofA' }); for (const h of [.4, 1.0, 1.6]) cyl(C, e, n, .92, z + h, z + h + .06, 14, 'iron', { tag: 'roof.tankHoop', noTop: true }); cyl(C, e, n, .5, z + 1.9, z + 2.15, 12, 'roofA', { tag: 'roof.tankLid' }); C.dims.h = Math.max(C.dims.h, z + 2.2); }
    if (o.bulk) { const [e, n, w = 2.2, d = 2.4, m = 'clapG'] = o.bulk; box(C, e - w / 2, e + w / 2, n - d / 2, n + d / 2, H, H + 2.3, m, { tag: 'roof.bulkhead', tex: TEX.clap }); box(C, e - w / 2 - .12, e + w / 2 + .12, n - d / 2 - .15, n + d / 2 + .12, H + 2.3, H + 2.42, 'roofT', { tag: 'roof.bulkheadLid' }); plate(C, e - .45, e + .45, n - d / 2 - .02, H + .05, H + 1.95, 'navy', { tag: 'roof.bulkheadDoor' }); for (const x of [-.52, .52]) box(C, e + x - .05, e + x + .05, n - d / 2 - .05, n - d / 2, H, H + 2.0, 'trimW', { tag: 'roof.bulkheadTrim' }); C.dims.h = Math.max(C.dims.h, H + 2.4); }
    if (o.line) { const [e0, e1, n] = o.line; for (const e of [e0, e1]) { stick(C, [e, n, H], [e, n, H + 1.7], .09, 'wood', { tag: 'roof.linePost' }); stick(C, [e, n - .5, H + 1.65], [e, n + .5, H + 1.65], .07, 'wood', { tag: 'roof.linePost' }); } stick(C, [e0, n, H + 1.62], [e1, n, H + 1.62], .032, 'trimW', { tag: 'roof.line' }); const ms = ['trimW', 'blueS', 'cream', 'barn', 'trimW', 'mintB']; let e = e0 + .35, i = 0; while (e < e1 - .7) { const w = [.8, .45, .6, .5][i % 4], h = [.95, .7, .8, .6][i % 4]; box(C, e, e + w, n - .02, n + .02, H + 1.6 - h, H + 1.6, ms[(i + (o.seed || 0)) % 6], { tag: 'roof.wash' }); e += w + .16; i++; } }
    if (o.flatDoors) { const fs = C.out.filter(f => f.tag === 'door.flats'), x = (f) => f.v.reduce((a, p) => a + p[0], 0) / f.v.length, east = 1; fs.sort((a, b) => (x(a) - x(b)) * east).forEach((f, i) => { f.mat = o.flatDoors[i % o.flatDoors.length]; }); }
    /* the wall's own windows behind a bay window go: only the bay's show */
    for (const q of o.oriels || []) { const k0 = q.k0 != null ? q.k0 : 1, k1 = q.k1 || k0, a = q.e - (q.w || 2.3) / 2 - .1, b = q.e + (q.w || 2.3) / 2 + .1; C.out = C.out.filter(f => { if (!/^(win\.|face\.(sill|hood|head|lintel|cap|arch)|ms\.(sill|hood|head|lintel))/.test(f.tag || '')) return true; const m = [0, 1, 2].map(k => f.v.reduce((s, p) => s + p[k], 0) / f.v.length); return !(-m[0] > a && -m[0] < b && -m[1] > -.4 && -m[1] < .4 && m[2] > Z[k0] - .1 && m[2] < Z[k1 + 1] + .05); }); }
    for (const q of o.oriels || []) oriel(C, o, q, Z, cfg); if (o.fire) fireStair(C, o.fire, Z); if (o.portico) portico(C, o.portico, o.base != null ? o.base : .15);
    if (o.hoist) { const [e, zz] = o.hoist; stick(C, [e, .2, zz], [e, -1.3, zz], .16, 'wood', { tag: 'hoist.beam' }); stick(C, [e, -1.15, zz], [e, -1.15, zz - 1.0], .035, 'iron', { tag: 'hoist.rope' }); box(C, e - .1, e + .1, -1.25, -1.05, zz - 1.25, zz - 1.0, 'iron', { tag: 'hoist.hook' }); }
    for (const q of o.loft || []) { const [e, z0, w, h, m = 'awnG'] = q, tr = cfg.dress; box(C, e - w / 2, e + w / 2, -.07, .02, z0, z0 + h, m, { tag: 'loft.door', s: { mat: m, tex: TEX.vboard } }); plate(C, e - .03, e + .03, -.075, z0, z0 + h, 'dark', { tag: 'loft.meet' }); for (const [a, b, c, d2] of [[e - w / 2 - .12, e - w / 2, z0, z0 + h], [e + w / 2, e + w / 2 + .12, z0, z0 + h], [e - w / 2 - .2, e + w / 2 + .2, z0 + h, z0 + h + .2], [e - w / 2 - .15, e + w / 2 + .15, z0 - .12, z0]]) box(C, a, b, -.1, .02, c, d2, tr, { tag: 'loft.casing' }); }
    for (const q of o.board || []) { const { e = 0, z, w, word, mat = 'cream', ink = 'navy', sc = 1, h = sc === 2 ? .62 : .42 } = q; box(C, e - w / 2, e + w / 2, -.07, 0, z, z + h, mat, { tag: 'sign.board' }); letters(C, word, e, -.07, z + (h - (sc === 2 ? 14 : 7) / (32 * .766)) / 2, sc, ink, { d: .02 }); }
  };
  return { shingles, slates };
};
