'use strict';
// wheels: her wheel, solved per pixel at every angle under the fixed light. The strip shows the top half,
// hub on the bottom edge. Three spokes repeat every 120 degrees (32 frames of 3.75), four every 90 (24),
// six every 60 (16); the king spoke's mark is 96 stamps, one full turn.
const { P, M, Canvas, rs, snap, step, NIGHT } = require('./px.cjs');
const L = (() => { const v = [-0.50, -0.60, 0.62], m = Math.hypot(...v); return v.map((q) => q / m); })();
const cyl = (q, ax, ay) => { const nz = Math.sqrt(Math.max(0, 1 - q * q)); return Math.max(0, Math.min(1, 0.14 + 0.86 * Math.max(0, ax * q * L[0] + ay * q * L[1] + nz * L[2]))); };
const STEP = 3.75, KINGS = 96;
// R rim radius to the middle of the tube, t half its thickness, sp half a spoke's width at hub and rim
const WHEELS = {
  steel3: { what: 'stainless three-spoke, black hub', n: 3, R: 98, t: 8, rim: P.CHR, spoke: P.CHR, sp: [7, 5], hub: 27, hubRamp: M.BLACKG, cap: P.CHR, king: 'cord' },
  knob3: { what: 'the same wheel, worn, with a wooden knob on the king spoke', n: 3, R: 98, t: 8, rim: [P.CHR[1], P.STEEL[2], P.STEEL[3], P.CHR[3], P.CHR[4]], spoke: P.STEEL, sp: [7, 5], hub: 25, hubRamp: P.STEEL, cap: P.BRASS, king: 'knob' },
  brown3: { what: 'small brown three-spoke of the working wheelhouses', n: 3, R: 80, t: 9, rim: M.JOIN, spoke: P.STEEL, sp: [6, 4], hub: 22, hubRamp: P.GRAPH, cap: M.ALLOY, king: 'cord' },
  sport3: { what: 'chrome sport wheel, three drilled spokes', n: 3, R: 94, t: 7, rim: P.CHR, spoke: M.ALLOY, sp: [15, 8], hub: 21, hubRamp: M.ALLOY, cap: P.RUBBER, king: 'cord', drilled: 1 },
  sport6: { what: 'six slim spokes in a dark rim', n: 6, R: 96, t: 8, rim: P.RUBBER, spoke: P.CHR, sp: [5, 4], hub: 23, hubRamp: P.CHR, cap: M.BLACKG, king: 'cord' },
  yacht3: { what: 'yacht wheel: varnished rim, three polished spokes', n: 3, R: 88, t: 8, rim: M.VARN, spoke: P.CHR, sp: [8, 6], hub: 24, hubRamp: P.CHR, cap: M.VARN, king: 'band' },
  grip3: { what: "the inflatables' small wheel: thick soft grip", n: 3, R: 70, t: 11, rim: P.RUBBER, spoke: M.ALLOY, sp: [9, 7], hub: 19, hubRamp: M.ALLOY, cap: P.RUBBER, king: 'cord' },
  ring6: { what: 'thin sailing ring, six thin spokes, leather cover', n: 6, R: 118, t: 4, rim: M.LEATH, spoke: P.CHR, sp: [3, 2], hub: 16, hubRamp: P.CHR, cap: P.CHR, king: 'cord' },
  schooner8: { what: "the schooner's: oak felloes, eight turned spokes and handles, brass hub", n: 8, R: 88, t: 11, rim: M.OAK, spoke: M.OAK, sp: [6, 5], hub: 25, hubRamp: P.BRASS, cap: P.BRASS, king: 'turk', knobs: 24, turned: 1 },
  ship3: { what: "the ships': a dark rim on three broad flat spokes, a brass band", n: 3, R: 86, t: 10, rim: M.BLACKG, spoke: M.ALLOY, sp: [12, 8], hub: 26, hubRamp: M.ALLOY, cap: M.BLACKG, king: 'band' },
  wood4: { what: 'a wooden rim on four brass spokes', n: 4, R: 92, t: 9, rim: M.VARN, spoke: P.BRASS, sp: [6, 5], hub: 22, hubRamp: P.BRASS, cap: M.VARN, king: 'cord' },
  cord3: { what: 'a steel wheel served all round in white line', n: 3, R: 97, t: 10, rim: M.ROPE, spoke: P.STEEL, sp: [7, 6], hub: 24, hubRamp: P.STEEL, cap: P.CHR, king: 'band' },
  iron4: { what: 'an old galvanised wheel, four flat spokes', n: 4, R: 90, t: 7, rim: M.STEELG, spoke: M.STEELG, sp: [9, 7], hub: 24, hubRamp: M.STEELG, cap: M.RUSTP, king: 'cord' },
  wood6: { what: 'a small oiled wheel with six spokes and handles', n: 6, R: 78, t: 9, rim: M.OILED, spoke: M.OILED, sp: [6, 5], hub: 21, hubRamp: P.BRASS, cap: M.OILED, king: 'turk', knobs: 20, turned: 1 },
  white3: { what: 'a white-dipped rim on three alloy spokes', n: 3, R: 90, t: 8, rim: P.WHT, spoke: M.ALLOY, sp: [11, 7], hub: 23, hubRamp: M.ALLOY, cap: P.WHT, king: 'cord' },
};
const split = (w) => !w.knobs;      // a plain rim looks the same at every angle: it stands in the body, only the spokes turn
function reach(w) { return w.R + w.t + (w.knobs || 0) + 2; }
function cellOf(w) { const r = reach(w); return { w: 2 * r + 1, h: r, ox: 128 - r, oy: 144 - r }; }
function paint(w, deg, king, only) {
  const r = reach(w), W = 2 * r + 1, H = r, c = new Canvas(W, H), a0 = deg * Math.PI / 180, n = w.n;
  for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) {
    const dx = x - r, dy = y - r + 0.5, d = Math.hypot(dx, dy); if (d > r + 1) continue; const ux = dx / (d || 1), uy = dy / (d || 1);
    let col = null; let best = 1e9, bi = 0;
    for (let i = 0; i < n; i++) { const a = a0 + i * 2 * Math.PI / n, sx = Math.sin(a), sy = -Math.cos(a), al = dx * sx + dy * sy, ac = dx * -sy + dy * sx; if (al > 0 && Math.abs(ac) < Math.abs(best)) { best = ac; bi = i; w._al = al; w._ax = -sy; w._ay = sx; } }
    const al = w._al, ax = w._ax, ay = w._ay, isK = bi === 0;
    if (best < 1e8 && d < w.R && al > w.hub - 3) { const u = Math.max(0, (al - w.hub) / (w.R - w.hub)); let hw = w.sp[0] + (w.sp[1] - w.sp[0]) * u; if (w.turned) hw = 3.6 + 2.6 * Math.max(0, Math.sin(u * Math.PI * 3)); if (Math.abs(best) <= hw) { col = step(w.spoke, cyl(best / (hw + 0.6), ax, ay)); if (w.drilled) { const gap = (w.R - w.hub) / 4; for (let k = 0; k < 3; k++) { const m = w.hub + gap * (k + 0.75), rr = 5 - k; const q = Math.hypot(al - m, best); if (q <= rr) col = null; else if (q <= rr + 1.6) col = step(w.spoke, 0.3); } } } }
    if (w.knobs && best < 1e8 && al > w.R + w.t - 2 && al <= w.R + w.t + w.knobs) { const u = (al - w.R - w.t) / w.knobs, hw = 2.8 + 4.2 * Math.sin(Math.min(1, u * 1.08) * Math.PI * 0.86); if (Math.abs(best) <= hw) col = step(w.spoke, cyl(best / (hw + 0.6), ax, ay)); }
    if (Math.abs(d - w.R) <= w.t) { const q = (d - w.R) / (w.t + 0.4); col = step(w.rim, cyl(q, ux, uy)); if (w.n === 8 && Math.abs(q) < 0.16) col = step(w.rim, 0.36); if (w.what && w.rim === M.LEATH && Math.abs(d - w.R) < 1) col = col; }
    if (d <= w.hub) { const q = d / (w.hub + 0.6), t = cyl(q, ux, uy); col = step(w.hubRamp, t); if (d <= w.hub * 0.52) col = step(w.cap, cyl(d / (w.hub * 0.56), ux, uy)); else if (d <= w.hub * 0.52 + 2) col = step(w.hubRamp, 0.25); }
    if (only === 'spokes' && d > w.R - w.t - 0.5) col = null; if (only === 'rim' && Math.abs(d - w.R) > w.t) col = null;
    if (king) { col = null; if (isK && best < 1e8) {
      if (w.king === 'knob') { const q = Math.hypot(al - w.R + 1, best); if (q <= 12) col = step(M.KNOBW, cyl(q / 12.6, (dx - Math.sin(a0) * (w.R - 1)) / (q || 1), (dy + Math.cos(a0) * (w.R - 1)) / (q || 1))); }
      else if (Math.abs(d - w.R) <= w.t + 1 && al > 0) { const half = w.king === 'turk' ? 9 : w.king === 'cord' ? 7 : 5, ramp = w.king === 'band' ? P.BRASS : M.ROPE; if (Math.abs(best) <= half) { col = step(ramp, cyl((d - w.R) / (w.t + 1.4), ux, uy)); if (w.king !== 'band' && ((Math.floor((best + half) / 3)) & 1)) col = step(ramp, cyl((d - w.R) / (w.t + 1.4), ux, uy) - 0.22); } } } }
    if (col != null) c.a[y * W + x] = col;
  }
  c.clean(); c.k.fill(4); return c;
}
// the sheets of one wheel: spokes (a day block, then a night block) and the king's stamps
function sheets(id) {
  const w = WHEELS[id], full = cellOf(w), sp = split(w), cut = sp ? 2 * w.t + 1 : 0, cell = sp ? { w: full.w - 2 * cut, h: full.h - cut, ox: full.ox + cut, oy: full.oy + cut } : full, nf = Math.round(360 / w.n / (w.n === 8 ? 1.875 : STEP)), st = 360 / w.n / nf, turn = Math.round(360 / st), cols = Math.min(nf, Math.floor(2048 / cell.w)), lines = Math.ceil(nf / cols);
  const S = new Canvas(cols * cell.w, lines * 2 * cell.h), K = 34, kc = Math.floor(2048 / K), kl = Math.ceil(turn / kc), KS = new Canvas(kc * K, kl * 2 * K), each = [];
  for (let i = 0; i < nf; i++) { const f = sp ? paint(w, i * st, false, 'spokes').crop(cut, cut, cell.w, cell.h) : paint(w, i * st), x = (i % cols) * cell.w, y = Math.floor(i / cols) * cell.h; S.blit(f, x, y); S.blit(f.map((q) => NIGHT.get(q)), x, y + lines * cell.h); }
  for (let j = 0; j < turn; j++) { const f = paint(w, j * st, true), a = j * st * Math.PI / 180, r = full.h, cx = rs(r + Math.sin(a) * w.R) - (K >> 1), cy = rs(r - Math.cos(a) * w.R) - (K >> 1), g = f.crop(cx, cy, K, K), x = (j % kc) * K, y = Math.floor(j / kc) * K; KS.blit(g, x, y); KS.blit(g.map((q) => NIGHT.get(q)), x, y + kl * K); each.push([cx + full.ox, cy + full.oy]); }
  return { w, cell, full, rim: sp ? paint(w, 0, false, 'rim') : null, nf, turn, st, cols, lines, S, K, kc, kl, KS, each };
}
module.exports = { WHEELS, sheets, paint, cellOf, cyl };
