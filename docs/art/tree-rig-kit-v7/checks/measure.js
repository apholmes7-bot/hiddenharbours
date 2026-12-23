// The rulers, pass 7 — one set of measurements that reads a frame of EITHER rig (TreeRig6 or TreeRig7), so the audit of
// pass 6 and the checks of pass 7 are the same numbers. Node 18+, no packages. Every function takes a rig frame.
'use strict';
const isC = (fr, i) => fr.part[i] >= 0 && fr.parts[fr.part[i]].kind === 'clump';
const isW = (fr, i) => fr.part[i] >= 0 && fr.parts[fr.part[i]].kind !== 'clump';

// the drawn box of the whole tree, px, and its foot row
function box(fr, pred) {
  const W = fr.w; let x0 = W, x1 = -1, y0 = fr.h, y1 = -1, n = 0;
  for (let i = 0; i < W * fr.h; i++) { if (!(pred ? pred(fr, i) : fr.part[i] >= 0)) continue; n++; const x = i % W, y = (i / W) | 0; if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
  return { x0, x1, y0, y1, n, w: x1 - x0 + 1, h: y1 - y0 + 1 };
}
// OUTLINE: shared pixels over all pixels of two drawings laid foot on foot (intersection over union), 1 = identical
function shared(a, b) {
  let both = 0, any = 0; const x0 = -Math.max(a.pivot[0], b.pivot[0]), x1 = Math.max(a.w - a.pivot[0], b.w - b.pivot[0]), y0 = -Math.max(a.pivot[1], b.pivot[1]), y1 = Math.max(a.h - a.pivot[1], b.h - b.pivot[1]);
  const at = (f, x, y) => { x += f.pivot[0]; y += f.pivot[1]; return x >= 0 && y >= 0 && x < f.w && y < f.h && f.part[y * f.w + x] >= 0; };
  for (let y = y0; y < y1; y++) for (let x = x0; x < x1; x++) { const p = at(a, x, y), q = at(b, x, y); if (p && q) both++; if (p || q) any++; }
  return any ? both / any : 0;
}
// TRUNK: the share of the tree's height (foot row to top row) that is bare under the crown: from the pivot row up to the
// lowest row where leaves hold CROWN_ROW of the crown's own width (a stray leaf or a dead twig is not the crown)
const CROWN_ROW = 0.12;
function bareTrunk(fr) {
  const b = box(fr), c = box(fr, isC), W = fr.w; if (!c.n) return 1;
  let y = c.y1; for (; y > c.y0; y--) { let n = 0; for (let x = 0; x < W; x++) if (isC(fr, y * W + x)) n++; if (n >= CROWN_ROW * c.w) break; }
  return Math.max(0, fr.pivot[1] - y) / (fr.pivot[1] - b.y0);
}
// LEAN: how far the crown's middle (its leaf pixels' mean column) stands from the foot, over the crown's width; + is right
function lean(fr) { const c = box(fr, isC); if (!c.n) return 0; let s = 0; for (let i = 0; i < fr.w * fr.h; i++) if (isC(fr, i)) s += i % fr.w; return (s / c.n - fr.pivot[0]) / c.w; }
// FOOT: the wood's width over the bottom rows against the trunk's own width 14 px above the pivot row, the bottom edge's
// longest level run, and whether leaves hide the trunk there
function foot(fr) {
  const W = fr.w, px = fr.pivot[0], py = fr.pivot[1];
  const run = (y) => { let best = null; for (let x = 0; x < W;) { if (!isW(fr, y * W + x)) { x++; continue; } let e = x; while (e + 1 < W && isW(fr, y * W + e + 1)) e++; const d = px < x ? x - px : px > e ? px - e : 0; if (!best || d < best.d) best = { a: x, b: e, d }; x = e + 1; } return best; };
  const up = run(py - 14); let a = 1e9, b = -1, hidden = false;
  for (let y = py - 14; y < fr.h; y++) for (let x = px - 2; x <= px + 2; x++) if (isC(fr, y * W + x)) hidden = true;
  if (!up || up.d > 6) return { trunk: 0, foot: 0, ratio: 0, level: 1, hidden: true };
  for (let y = py - 5; y < fr.h; y++) { const r = run(y); if (r && r.d <= 6) { a = Math.min(a, r.a); b = Math.max(b, r.b); } }
  // the bottom edge: for each column of the foot its lowest wood row; the longest run of columns on one row
  let best = 0, cur = 0, last = -1; for (let x = a; x <= b; x++) { let y = Math.min(fr.h - 1, py + 40); while (y > py - 14 && !isW(fr, y * W + x)) y--; if (y === last) cur++; else { cur = 1; last = y; } if (cur > best) best = cur; }
  return { trunk: up.b - up.a + 1, foot: b - a + 1, ratio: (b - a + 1) / (up.b - up.a + 1), level: best / (b - a + 1), hidden };
}
// MASSES: the drawn footprint of each leaf mass on its own (its ellipsoids, seen from the camera), px
function masses(R, fr) {
  return fr.T.clumps.filter(C => !C.heart).map(C => { const S = new Set(), CE = R.CE, SE = R.SE;
    for (const e of [{ o: [0, 0, 0], r: C.r }, ...C.lobes]) { const cx = C.c[0] + e.o[0], cy = -(C.c[2] + e.o[2]) * CE + (C.c[1] + e.o[1]) * SE, rx = e.r[0], ry = Math.hypot(e.r[2] * CE, e.r[1] * SE);
      for (let y = Math.floor(cy - ry); y <= cy + ry; y++) for (let x = Math.floor(cx - rx); x <= cx + rx; x++) if (((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2 <= 1) S.add(x * 4096 + y); }
    return S.size; }).sort((a, b) => b - a);
}
// LIGHT: the share of leaf pixels in each of the four bands under a sky
function bands(R, fr, sky) { const B = R.light(fr, sky, {}).band, n = [0, 0, 0, 0]; let t = 0; for (let i = 0; i < B.length; i++) if (isC(fr, i)) { n[B[i]]++; t++; } return n.map(v => v / Math.max(1, t)); }
// LEAF: the mean drawn size of a leaf, px, and that over the crown's own drawn width (so a small tree wants small leaves)
function leafSize(fr) { const m = new Map(); for (let i = 0; i < fr.w * fr.h; i++) if (isC(fr, i) && fr.leaf[i] >= 0) m.set(fr.leaf[i], (m.get(fr.leaf[i]) || 0) + 1); let s = 0; for (const v of m.values()) s += v; const px = s / Math.max(1, m.size); return { px, side: Math.sqrt(px), share: Math.sqrt(px) / box(fr, isC).w }; }
// SKY: the share of the crown's hull (row by row, between its outermost leaves) that is open
function open(fr) { const W = fr.w; let hole = 0, all = 0; for (let y = 0; y < fr.h; y++) { let l = -1, r = -1; for (let x = 0; x < W; x++) if (isC(fr, y * W + x)) { if (l < 0) l = x; r = x; } if (l < 0) continue; for (let x = l; x <= r; x++) { all++; if (fr.part[y * W + x] < 0) hole++; } } return all ? hole / all : 0; }
// bare wood under full snow: of the upper edge of every sloping or level limb 3 px thick or more, the share that is white,
// and the longest white stretch without a break, px
function snowLine(R, fr) {
  const W = fr.w, N = W * fr.h, P = fr.parts, wood = (i) => i >= 0 && i < N && fr.part[i] >= 0 && P[fr.part[i]].kind === 'limb'; let edge = 0, white = 0, longest = 0;
  for (let i = W; i < N; i++) { if (!wood(i) || fr.mat[i] !== R.MAT.BARK || P[fr.part[i]].level < 1 || fr.part[i - W] >= 0) continue; const c = fr.chain[i]; let h = 1; while (wood(i + h * W) && fr.chain[i + h * W] === c) h++;
    const l = P[fr.part[i]].limb, ax = l.b[0] - l.a[0], ay = -(l.b[2] - l.a[2]) * R.CE + (l.b[1] - l.a[1]) * R.SE, hz = Math.abs(ax) / (Math.hypot(ax, ay) || 1); if (hz < 0.4 || h * hz < 3) continue;
    edge++; if (fr.snow[i] <= 200) white++; }
  const by = new Map(); for (let x = 0; x < W; x++) for (let y = 1; y < fr.h; y++) { const i = y * W + x; if (wood(i) && fr.part[i - W] < 0 && fr.mat[i] === R.MAT.BARK && P[fr.part[i]].level >= 1 && fr.snow[i] <= 200) { const c = fr.chain[i], b = by.get(c); by.set(c, b && b[0] === x - 1 ? [x, b[1] + 1] : b && b[0] === x ? b : [x, 1]); longest = Math.max(longest, by.get(c)[1]); } }
  return { edge, share: edge ? white / edge : 0, longest };
}
// SOUTH OF A PATH: a person (16 x 46 px, as the villagers are drawn) walks east to west on a path d metres north of the
// trunk foot. How long a stretch of the path, m, hides half of them or more behind the tree
const PERSON = [16, 46];
function hidden(R, fr, d) {
  const W = fr.w, [pw, ph] = PERSON, foot = fr.pivot[1] - Math.round(d * R.PPU * R.SE), col = new Int32Array(W); let n = 0, c = 0;
  for (let y = Math.max(0, foot - ph); y < Math.min(foot, fr.h); y++) for (let x = 0; x < W; x++) if (fr.part[y * W + x] >= 0) col[x]++;
  for (let x = -pw; x < W; x++) { c += (col[x + pw - 1] || 0) - (col[x - 1] || 0); if (c * 2 >= pw * ph) n++; }   // a window as wide as the person slides along the path
  return n / R.PPU;
}
// how far north of the foot a path may run and nobody on it be hidden for longer than SOUTH_M; 0: not even beside it
const SOUTH_M = 0.75, SOUTH_STEP = 0.25;
function southOf(R, fr) { let d = 0; for (let q = 0.75; q <= 6; q += SOUTH_STEP) { if (hidden(R, fr, q) > SOUTH_M) break; d = q; } return d; }
// the tree's pixels that pass `on`, in pieces (a corner joins)
function pieces(fr, on) { const W = fr.w, N = W * fr.h, seen = new Uint8Array(N), out = []; for (let i = 0; i < N; i++) { if (seen[i] || fr.part[i] < 0 || !on(i)) continue; const p = [i]; seen[i] = 1; for (let n = 0; n < p.length; n++) { const j = p[n], x = j % W; for (let dy = -1; dy <= 1; dy++) for (let dx = -1; dx <= 1; dx++) { const k = j + dy * W + dx; if (x + dx < 0 || x + dx >= W || k < 0 || k >= N || seen[k] || fr.part[k] < 0 || !on(k)) continue; seen[k] = 1; p.push(k); } } out.push(p.length); } return out; }
module.exports = { snowLine, pieces, hidden, southOf, PERSON, SOUTH_M, isC, isW, box, shared, bareTrunk, lean, foot, masses, bands, leafSize, open };
