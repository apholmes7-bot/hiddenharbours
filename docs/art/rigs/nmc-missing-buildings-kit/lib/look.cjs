'use strict';
/* look.cjs: the look pass between NmcStores' render and the PNG, for this folder's pieces. Node 18+, built-ins only.
   The light pass (coastalPass.js) and the builder (nmcStores.js) are pinned and load unmodified; everything here works on a
   render's pixels and its g-buffer (fr.gb: the face, the world point and the normal under each pixel), so no silhouette moves
   and no pixel takes a colour from outside its own face, except where a step below says so:
     flatten   the light pass reads occlusion maps coarser than the 32 px = 1 m grid, so a face carries single-pixel speckle.
               Inside one face: a 3 x 3 vote over the face's own pixels on the same step, twice; then any island of at most
               BLOB pixels wholly inside one face takes the commonest colour round it; then a face of at most two pixels
               (a sliver the raster left) takes the colour round it, unless it is a lamp lens. (After #1672's look.cjs.)
     open      inside one face, each tone keeps only the parts a disc of OPEN px fits in (and what that disc sweeps); the rest
               takes the commonest such tone near it. The light pass's occlusion leaves ragged blotches and thin streaks on walls
               and roofs; this leaves flat shapes with clean edges, none narrower than the disc. A face too narrow for the disc
               is left as it is.
     unify     listed faces (the trailers' skin facets) take one tone each, and facets of one ring around the body take one
               tone together, so the lofted skin steps in clean bands and not in a patchwork the shadow map left.
     courses   joints, courses, battens and roofing seams laid on whole pixels by face tag: a pixel is a joint where a world
               coordinate (z, e or n) crosses a multiple of the spacing between it and the pixel above it (or to its left),
               on the same face. The joint is the face's own colour one flat step darker (or lighter). Nothing aliases.
     letters   sign words painted on the board's front face only, at exact pixels, in a face drawn at its own size (fonts.cjs),
               one art pixel per pixel; a board whose name is not decided stays blank and only its corners are kept.
     warmGlass every lit pane: a warm centre stepping to a darker warm edge against its frame and bars in three flat steps, the
               edge and middle steps widening with the pane (GLASS) so a big pane shows all three, and the pane's curtain, blind or
               cafe curtain as a flat darker warm shape. It marks the glass it paints (r.glass).
     meshTint  the tennis fence's chain-link: where a mesh face is in front, the court under it (a second render without the
               mesh) tinted toward pale galvanised steel by a fixed amount. Flat in, flat out.
     speck     the last pass on every picture: any island of at most SPECK pixels of one colour (eight-way), on any face, takes the
               commonest colour round it, so no dot is left on a roof, wall, stone or silhouette edge (sign words, lamp lenses
               and the thin parts keepSliver names aside).
     glow      window glass only: the warm glass of the lit panes, kept where it differs from the same night with the lights off.
               No lamp, lens, sign lighting or light pool is painted; the sidecar records each lamp for the game to light.
     fit       the picture onto its canvas: a replacement's exact size and pivot, or the ink plus the pivot and a margin.
   Deterministic: the same render gives the same bytes. */
const SE = Math.sin(40 * Math.PI / 180), CE = Math.cos(40 * Math.PI / 180), PPU = 32;
const h2r = (h) => [parseInt(h.slice(1, 3), 16), parseInt(h.slice(3, 5), 16), parseInt(h.slice(5, 7), 16)];
const pack = (r, g, b) => (r << 16) | (g << 8) | b;
const TUNING = { blob: 5, votePasses: 2, sliver: 2, keepSliver: /^lamp\.lens|^goose|^lantern|^fence\.|^light\.|^net\.|^stair\.|^chassis|^jack|^awning\.(pole|arm|rail)/ };
/* every lit pane's tones (flat): the warm-glass rule */
const WARM = { core: '#ffd98e', mid: '#f3b862', edge: '#c88640', drape: '#99582c', blind: '#dd9a50', rail: '#84502a', cafe: '#b8723a', rod: '#6c4222' };
/* the warm-glass steps by the pane's half-width R (its deepest pixel from frame or bar): the edge step is max(1, floor(R / edgeDiv))
   pixels wide, the middle step max(1, floor(R / midDiv)); the centre is the rest. A pane of R >= 3 shows all three steps. */
const GLASS = { edgeDiv: 4, midDiv: 3 };
/* the last despeckle: islands of at most this many pixels (eight-way) go */
const SPECK = 3;
/* the in-face opening's disc radius in pixels: tone shapes narrower than 2 OPEN + 1 px go */
const OPEN = 3;

const colOf = (px, i) => px[i * 4 + 3] ? pack(px[i * 4], px[i * 4 + 1], px[i * 4 + 2]) : -1;
const put = (px, i, c) => { px[i * 4] = c >> 16; px[i * 4 + 1] = (c >> 8) & 255; px[i * 4 + 2] = c & 255; px[i * 4 + 3] = 255; };
const tagAt = (fr, i) => fr.mdl.TAGS[fr.gb.tg[i]] || '';

/** Remove in-face speckle. r = { w, h, rgba, fr }. Returns the number of pixels changed. */
function flatten(r) {
  const W = r.w, H = r.h, px = r.rgba, gb = r.fr.gb, N = W * H; let changed = 0;
  for (let pass = 0; pass < TUNING.votePasses; pass++) { const src = new Int32Array(N); for (let i = 0; i < N; i++) src[i] = colOf(px, i);
    for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) { const i = y * W + x; if (src[i] < 0) continue; const f = gb.fid[i], sb = gb.sb[i], votes = new Map();
      for (let dy = -1; dy <= 1; dy++) for (let dx = -1; dx <= 1; dx++) { const X = x + dx, Y = y + dy; if (X < 0 || Y < 0 || X >= W || Y >= H) continue; const j = Y * W + X;
        if (src[j] < 0 || gb.fid[j] !== f || gb.sb[j] !== sb) continue; votes.set(src[j], (votes.get(src[j]) || 0) + 1); }
      let best = src[i], bn = votes.get(src[i]) || 0; for (const [c, n] of votes) if (n > bn) { best = c; bn = n; }
      if (best !== src[i]) { put(px, i, best); changed++; } } }
  changed += blobs(r, (i, j) => gb.fid[i] === gb.fid[j], TUNING.blob);
  // slivers: a face of at most two pixels on screen takes the commonest colour round it
  const count = new Map(); for (let i = 0; i < N; i++) if (px[i * 4 + 3]) count.set(gb.fid[i], (count.get(gb.fid[i]) || 0) + 1);
  for (let i = 0; i < N; i++) { if (!px[i * 4 + 3] || count.get(gb.fid[i]) > TUNING.sliver || TUNING.keepSliver.test(tagAt(r.fr, i))) continue; const x = i % W, y = (i / W) | 0, votes = new Map();
    for (const j of [x > 0 ? i - 1 : -1, x < W - 1 ? i + 1 : -1, y > 0 ? i - W : -1, y < H - 1 ? i + W : -1]) { if (j < 0 || !px[j * 4 + 3] || gb.fid[j] === gb.fid[i]) continue; const c = colOf(px, j); votes.set(c, (votes.get(c) || 0) + 1); }
    let best = -1, bn = 0; for (const [c, n] of votes) if (n > bn) { best = c; bn = n; } if (bn >= 3 && best !== colOf(px, i)) { put(px, i, best); changed++; } }
  return changed; }
/** Inside each face: tone shapes too narrow for a disc of OPEN px take the commonest nearby tone the disc fits in. */
function open(r) {
  const W = r.w, H = r.h, px = r.rgba, gb = r.fr.gb, N = W * H, R = OPEN, disc = [];
  for (let dy = -R; dy <= R; dy++) for (let dx = -R; dx <= R; dx++) if (dx * dx + dy * dy <= R * R + 1) disc.push([dx, dy]);
  const src = new Int32Array(N); for (let i = 0; i < N; i++) src[i] = colOf(px, i);
  const skip = new Uint8Array(N); for (let i = 0; i < N; i++) if (src[i] >= 0 && TUNING.keepSliver.test(tagAt(r.fr, i))) skip[i] = 1;
  const core = new Uint8Array(N);
  for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) { const i = y * W + x; if (src[i] < 0 || skip[i]) continue; let ok = true;
    for (const [dx, dy] of disc) { const X = x + dx, Y = y + dy; if (X < 0 || Y < 0 || X >= W || Y >= H) { ok = false; break; } const j = Y * W + X; if (gb.fid[j] !== gb.fid[i] || src[j] !== src[i]) { ok = false; break; } }
    if (ok) core[i] = 1; }
  // a face with no core pixel at all is too narrow for the disc: leave it
  const hasCore = new Set(); for (let i = 0; i < N; i++) if (core[i]) hasCore.add(gb.fid[i]);
  let n = 0; for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) { const i = y * W + x; if (src[i] < 0 || skip[i] || !hasCore.has(gb.fid[i])) continue;
    let covered = false; const votes = new Map();
    for (const [dx, dy] of disc) { const X = x + dx, Y = y + dy; if (X < 0 || Y < 0 || X >= W || Y >= H) continue; const j = Y * W + X; if (!core[j] || gb.fid[j] !== gb.fid[i]) continue;
      if (src[j] === src[i]) { covered = true; break; } votes.set(src[j], (votes.get(src[j]) || 0) + 1); }
    if (covered) continue;
    if (!votes.size) for (let dy = -2 * R; dy <= 2 * R; dy++) for (let dx = -2 * R; dx <= 2 * R; dx++) { const X = x + dx, Y = y + dy; if (X < 0 || Y < 0 || X >= W || Y >= H) continue; const j = Y * W + X;
      if (core[j] && gb.fid[j] === gb.fid[i]) votes.set(src[j], (votes.get(src[j]) || 0) + 1); }
    let best = -1, bn = 0; for (const [c, v] of votes) if (v > bn || (v === bn && c < best)) { best = c; bn = v; } if (best < 0) continue;
    put(px, i, best); n++; }
  return n; }
/* islands of at most cap pixels of one colour, wholly inside one region (same(i, j)), take the commonest colour round them */
function blobs(r, same, cap) {
  const W = r.w, H = r.h, px = r.rgba, N = W * H, stamp = new Int32Array(N); let changed = 0, mark = 0;
  for (let s = 0; s < N; s++) { if (stamp[s] || !px[s * 4 + 3]) continue; const c = colOf(px, s), comp = [s]; stamp[s] = ++mark; let ok = true; const border = new Map();
    for (let q = 0; q < comp.length && ok; q++) { const i = comp[q], x = i % W, y = (i / W) | 0;
      for (const j of [x > 0 ? i - 1 : -1, x < W - 1 ? i + 1 : -1, y > 0 ? i - W : -1, y < H - 1 ? i + W : -1]) {
        if (j < 0 || !px[j * 4 + 3] || !same(s, j)) { ok = false; break; } const cj = colOf(px, j);
        if (cj !== c) { border.set(cj, (border.get(cj) || 0) + 1); continue; } if (stamp[j] === mark) continue;
        if (stamp[j] || comp.length >= cap) { ok = false; break; } stamp[j] = mark; comp.push(j); } }
    if (!ok || !border.size) continue; let best = -1, bn = 0, tot = 0; for (const [k, n] of border) { tot += n; if (n > bn || (n === bn && k < best)) { best = k; bn = n; } }
    if (bn * 2 < tot) continue; for (const i of comp) put(px, i, best); changed += comp.length; }
  return changed; }

/** Faces whose tag matches re take their commonest colour; faces of one group (the tag's text after ':') share one. */
function unify(r, re) {
  const N = r.w * r.h, px = r.rgba, gb = r.fr.gb, byFace = new Map(), byGroup = new Map();
  for (let i = 0; i < N; i++) { if (!px[i * 4 + 3]) continue; const t = tagAt(r.fr, i); if (!re.test(t)) continue; const g = t.includes(':') ? t : 'f' + gb.fid[i], c = colOf(px, i);
    let m = byGroup.get(g); if (!m) byGroup.set(g, m = new Map()); m.set(c, (m.get(c) || 0) + 1); }
  const pick = new Map(); for (const [g, m] of byGroup) { let best = -1, bn = 0; for (const [c, n] of m) if (n > bn || (n === bn && c < best)) { best = c; bn = n; } pick.set(g, best); }
  let changed = 0; for (let i = 0; i < N; i++) { if (!px[i * 4 + 3]) continue; const t = tagAt(r.fr, i); if (!re.test(t)) continue; const c = pick.get(t.includes(':') ? t : 'f' + gb.fid[i]);
    if (c !== colOf(px, i)) { put(px, i, c); changed++; } } return changed; }

/** Courses by tag. rules: [{ tag: RegExp, q: 'z'|'e'|'n', sp: metres, dir: 'up'|'left', k: factor, walls: bool (vertical faces only),
    roofs: bool (sloped faces only), ph: phase in metres }]. Returns pixels changed. */
function courses(r, rules) {
  const W = r.w, H = r.h, px = r.rgba, gb = r.fr.gb, src = new Int32Array(W * H); for (let i = 0; i < W * H; i++) src[i] = colOf(px, i); let changed = 0;
  const Q = { z: (i) => gb.Z[i], e: (i) => -gb.X[i], n: (i) => -gb.Y[i] };
  for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) { const i = y * W + x; if (src[i] < 0) continue; const t = tagAt(r.fr, i), nz = Math.abs(gb.nz[i]);
    for (const R of rules) { if (!R.tag.test(t)) continue; if (R.walls && nz > 0.3) continue; if (R.roofs && (nz < 0.3 || nz > 0.97)) continue;
      const q = Q[R.q], ph = R.ph || 0, cell = (k) => Math.floor((q(k) + ph) / R.sp);
      const js = R.dir === 'left' ? [x > 0 ? i - 1 : -1] : R.dir === 'both' ? [y > 0 ? i - W : -1, x > 0 ? i - 1 : -1] : [y > 0 ? i - W : -1];
      if (!js.some(j => j >= 0 && src[j] >= 0 && gb.fid[j] === gb.fid[i] && cell(j) !== cell(i))) break;
      const c = src[i], k = R.k; put(px, i, pack(Math.min(255, Math.round((c >> 16) * k)), Math.min(255, Math.round(((c >> 8) & 255) * k)), Math.min(255, Math.round((c & 255) * k)))); changed++; break; } }
  return changed; }
/** A pixel whose four neighbours are all one other colour takes that colour (twice), except inside the boxes listed (sign letters). */
function despeckle(r, keep) {
  const W = r.w, H = r.h, px = r.rgba; let n = 0; const inKeep = (x, y) => keep.some(b => x >= b[0] && y >= b[1] && x < b[0] + b[2] && y < b[1] + b[3]);
  for (let pass = 0; pass < 2; pass++) { const src = new Int32Array(W * H); for (let i = 0; i < W * H; i++) src[i] = colOf(px, i); let did = 0;
    for (let y = 1; y < H - 1; y++) for (let x = 1; x < W - 1; x++) { const i = y * W + x, c = src[i]; if (c < 0) continue; const a = src[i - 1];
      if (a < 0 || a === c || src[i + 1] !== a || src[i - W] !== a || src[i + W] !== a || inKeep(x, y)) continue; put(px, i, a); did++; }
    n += did; if (!did) break; }
  return n; }
/* the spacing that puts a course every n screen pixels: on a south wall (by z) and along e */
const rowsEvery = (n) => n / (CE * PPU), colsEvery = (n) => n / PPU;

/** Sign words: signs from the model (C.signs, each naming its face), faces = fonts.faces(FONT), mode 'day' | 'off' | 'lit'; dayRef =
    the day picture (for 'off'/'lit'). Sets s.px = [x, y, w, h], the letters' box (a blank board: the board's own box). A neon sign
    (s.neon) is lit in its tube colour whatever lamps it has; by day its tube pixels are kept in s.tube for signGlow. */
function letters(r, signs, faces, mode, dayRef) {
  const W = r.w, H = r.h, px = r.rgba, gb = r.fr.gb; let n = 0;
  for (const s of signs) { const cx = r.px + s.eC * PPU, zc = (s.z0 + s.z1) / 2, cy = r.py - (s.n * SE + zc * CE) * PPU;
    if (s.blank) { const x0 = Math.round(cx - s.w * PPU / 2), y1 = Math.round(r.py - (s.n * SE + s.z0 * CE) * PPU), y0 = Math.round(r.py - (s.n * SE + s.z1 * CE) * PPU);
      s.px = [x0, y0, Math.round(s.w * PPU), y1 - y0]; continue; }
    const f = faces[s.face]; if (!f) throw new Error('letters: no face ' + s.face);
    const gl = [...s.text].map(ch => { const g = ch === ' ' ? [] : f.glyph(ch); if (!g) throw new Error('letters: the ' + s.face + ' face has no ' + JSON.stringify(ch)); return g; });
    const wOf = (g) => g.length ? g[0].length : 3, tw = gl.reduce((t, g) => t + wOf(g), 0) + f.gap * (gl.length - 1);
    const x0 = Math.round(cx - tw / 2), y0 = Math.round(cy - f.h / 2), ink = h2r(s.ink), inkLit = s.neon ? h2r(s.neon.tube) : s.inkLit && s.lamps ? h2r(s.inkLit) : null; s.px = [x0, y0, tw, f.h];
    if (mode === 'day' && s.neon) s.tube = [];
    let gx = x0; for (const g of gl) { for (let rr = 0; rr < g.length; rr++) for (let cc = 0; cc < g[rr].length; cc++) { if (g[rr][cc] !== '#') continue;
        const X = gx + cc, Y = y0 + rr; if (X < 0 || Y < 0 || X >= W || Y >= H) continue; const i = Y * W + X;
        if (!px[i * 4 + 3] || tagAt(r.fr, i) !== s.tag || Math.abs(gb.nz[i]) > 0.3) continue; let c = ink;
        if (mode !== 'day') { if (mode === 'lit' && inkLit) c = inkLit; else { const d = dayRef.rgba, a = i * 4; c = [0, 1, 2].map(q => Math.round(ink[q] * Math.min(1.2, px[a + q] / Math.max(1, d[a + q])))); } }
        put(px, i, pack(c[0], c[1], c[2])); if (mode === 'day' && s.neon) s.tube.push(i); n++; }
      gx += wOf(g) + f.gap; } }
  return n; }

/** The warm-glass rule on every lit pane of a night render. wins: C.wins ({ em, lit, blindZ, cafeZ, drape }). */
function warmGlass(r, wins) {
  const W = r.w, H = r.h, px = r.rgba, gb = r.fr.gb, EM = r.fr.mdl.EM, N = W * H, T = {}; for (const k in WARM) T[k] = pack(...h2r(WARM[k]));
  const byEm = new Map(); for (const w of wins) if (w.lit) byEm.set(w.em, w);
  const grp = new Int32Array(N).fill(-1); for (let i = 0; i < N; i++) { if (!px[i * 4 + 3]) continue; const nm = EM[gb.em[i]]; if (nm && byEm.has(nm)) grp[i] = gb.em[i]; }
  // chebyshev distance to the nearest pixel outside the pane group, by two sweeps
  const D = new Int32Array(N); for (let i = 0; i < N; i++) D[i] = grp[i] < 0 ? 0 : 1 << 20;
  for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) { const i = y * W + x; if (!D[i]) continue; let m = D[i];
    for (const [dx, dy] of [[-1, 0], [-1, -1], [0, -1], [1, -1]]) { const X = x + dx, Y = y + dy, v = X < 0 || Y < 0 || X >= W ? 0 : (grp[Y * W + X] === grp[i] ? D[Y * W + X] : 0); if (v + 1 < m) m = v + 1; } D[i] = m; }
  for (let y = H - 1; y >= 0; y--) for (let x = W - 1; x >= 0; x--) { const i = y * W + x; if (!D[i]) continue; let m = D[i];
    for (const [dx, dy] of [[1, 0], [1, 1], [0, 1], [-1, 1]]) { const X = x + dx, Y = y + dy, v = X < 0 || X >= W || Y >= H ? 0 : (grp[Y * W + X] === grp[i] ? D[Y * W + X] : 0); if (v + 1 < m) m = v + 1; } D[i] = m; }
  const deep = new Map(); for (let i = 0; i < N; i++) if (grp[i] >= 0 && D[i] > (deep.get(grp[i]) || 0)) deep.set(grp[i], D[i]);
  const kind = new Uint8Array(N); // 0 glass, 1 drape, 2 blind, 3 cafe
  for (let i = 0; i < N; i++) { if (grp[i] < 0) continue; const w = byEm.get(EM[grp[i]]), e = -gb.X[i], z = gb.Z[i];
    if (w.drape && e >= Math.min(w.drape[0], w.drape[1]) && e <= Math.max(w.drape[0], w.drape[1])) kind[i] = 1; else if (w.blindZ != null && z >= w.blindZ) kind[i] = 2; else if (w.cafeZ != null && z < w.cafeZ) kind[i] = 3; }
  const glass = new Uint8Array(N); let n = 0; for (let i = 0; i < N; i++) { if (grp[i] < 0) continue; const k = kind[i], x = i % W, y = (i / W) | 0; let c;
    if (k === 1) c = T.drape;
    else if (k === 2) { const b = y < H - 1 ? i + W : -1; c = b >= 0 && grp[b] === grp[i] && kind[b] !== 2 ? T.rail : T.blind; }
    else if (k === 3) { const a = y > 0 ? i - W : -1; c = a >= 0 && grp[a] === grp[i] && kind[a] !== 3 ? T.rod : T.cafe; }
    else { const R = deep.get(grp[i]), ew = Math.max(1, Math.floor(R / GLASS.edgeDiv)), mw = Math.max(1, Math.floor(R / GLASS.midDiv)); c = D[i] <= ew ? T.edge : D[i] <= ew + mw ? T.mid : T.core; }
    put(px, i, c); glass[i] = 1; n++; }
  r.glass = glass; return n; }

/** The picture under (same canvas, rendered without the mesh), tinted toward col by t where a face tagged tag is in front. */
function meshTint(r, under, tag, col, t) {
  const N = r.w * r.h, px = r.rgba, u = under.rgba, C = h2r(col); let n = 0; if (under.w !== r.w || under.h !== r.h || under.px !== r.px || under.py !== r.py) throw new Error('meshTint: the under picture is not on the same canvas');
  // the mesh casts no shadow worth drawing: every pixel is the court's, and where a mesh face is in front, the court's tinted
  for (let i = 0; i < N; i++) { const b = i * 4; if (!u[b + 3]) { px[b] = px[b + 1] = px[b + 2] = px[b + 3] = 0; continue; }
    if (!px[b + 3] || tagAt(r.fr, i) !== tag) { put(px, i, pack(u[b], u[b + 1], u[b + 2])); continue; }
    put(px, i, pack(...[0, 1, 2].map(k => Math.round(u[b + k] + (C[k] - u[b + k]) * t)))); n++; } return n; }

/** The glow picture: the lit night where it differs from the unlit night, transparent elsewhere. */
/** Window glass only: pixels warmGlass painted (lit.glass) that are still a warm-glass tone and differ from the lights-off night. */
function glow(lit, off) { const N = lit.w * lit.h, o = new Uint8Array(N * 4), warm = new Set(Object.values(WARM).map(h => pack(...h2r(h)))); let n = 0;
  for (let i = 0; i < N; i++) { const a = i * 4; if (!lit.rgba[a + 3] || !lit.glass || !lit.glass[i] || !warm.has(pack(lit.rgba[a], lit.rgba[a + 1], lit.rgba[a + 2]))) continue;
    if (lit.rgba[a] === off.rgba[a] && lit.rgba[a + 1] === off.rgba[a + 1] && lit.rgba[a + 2] === off.rgba[a + 2]) continue;
    o[a] = lit.rgba[a]; o[a + 1] = lit.rgba[a + 1]; o[a + 2] = lit.rgba[a + 2]; o[a + 3] = 255; n++; } return { w: lit.w, h: lit.h, px: lit.px, py: lit.py, rgba: o, n }; }

/** A lit sign's own picture (round 5 of 12-05): the day picture's canvas, transparent but for the sign's tube pixels, each in the
    tube's full colour, flat: no halo, no falloff, no light on the wall (the game adds the bloom and casts the light). The tube pixels
    are the ones letters() laid by day; each must still hold the unlit tube colour after the despeckle, or this throws. */
function signGlow(day, s) { const N = day.w * day.h, o = new Uint8Array(N * 4), unlit = pack(...h2r(s.neon.unlit)), [r, g, b] = h2r(s.neon.tube);
  for (const i of s.tube) { if (colOf(day.rgba, i) !== unlit) throw new Error('signGlow: the tube of ' + JSON.stringify(s.text) + ' lost a pixel by day at ' + (i % day.w) + ',' + ((i / day.w) | 0));
    const a = i * 4; o[a] = r; o[a + 1] = g; o[a + 2] = b; o[a + 3] = 255; }
  return { w: day.w, h: day.h, px: day.px, py: day.py, rgba: o, n: s.tube.length }; }

/** The last despeckle, across faces: islands of at most SPECK pixels of one colour (eight-way) take the commonest opaque colour round
    them (the silhouette never moves). keep = boxes left alone (sign words); a pixel on a keepSliver tag or in the warm glass stays. */
function speck(r, keep) {
  const W = r.w, H = r.h, px = r.rgba, N = W * H, warm = new Set(Object.values(WARM).map(h => pack(...h2r(h)))); let n = 0;
  const inKeep = (x, y) => keep.some(b => x >= b[0] && y >= b[1] && x < b[0] + b[2] && y < b[1] + b[3]);
  const nb = (i) => { const x = i % W, y = (i / W) | 0, o = []; for (let dy = -1; dy <= 1; dy++) for (let dx = -1; dx <= 1; dx++) { if (!dx && !dy) continue; const X = x + dx, Y = y + dy; if (X >= 0 && Y >= 0 && X < W && Y < H) o.push(Y * W + X); } return o; };
  // repeated until nothing changes (an island that took its colour from a neighbour that itself went can be left alone)
  for (let pass = 0, did = 1; did && pass < 6; pass++) { const seen = new Uint8Array(N); did = 0;
  for (let s0 = 0; s0 < N; s0++) { if (seen[s0] || !px[s0 * 4 + 3]) continue; const c = colOf(px, s0), comp = [s0]; seen[s0] = 1;
    for (let q = 0; q < comp.length; q++) for (const j of nb(comp[q])) { if (seen[j] || colOf(px, j) !== c) continue; seen[j] = 1; comp.push(j); }
    if (comp.length > SPECK || warm.has(c)) continue;
    if (comp.some(i => inKeep(i % W, (i / W) | 0) || TUNING.keepSliver.test(tagAt(r.fr, i)))) continue;
    const votes = new Map(); for (const i of comp) for (const j of nb(i)) { const cj = colOf(px, j); if (cj < 0 || cj === c) continue; votes.set(cj, (votes.get(cj) || 0) + 1); }
    let best = -1, bn = 0; for (const [k, v] of votes) if (v > bn || (v === bn && k < best)) { best = k; bn = v; } if (best < 0) continue;
    for (const i of comp) put(px, i, best); n += comp.length; did++; } }
  return n; }

/** The ink box of a picture { x0, y0, x1, y1 } (inclusive). */
function ink(im) { let x0 = 1e9, y0 = 1e9, x1 = -1, y1 = -1; for (let y = 0; y < im.h; y++) for (let x = 0; x < im.w; x++) if (im.rgba[(y * im.w + x) * 4 + 3]) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; } return { x0, y0, x1, y1 }; }
/** A canvas for a picture: target { w, h, px, py } (a replacement's), or null (the ink box plus the pivot plus margin m). The same
    canvas for every picture of one piece: pass the box from the first. Throws if an inked pixel would fall off a fixed canvas. */
function canvasFor(im, target, m) { if (target) return target; const k = ink(im), x0 = Math.min(k.x0, im.px) - m, y0 = Math.min(k.y0, im.py) - m, x1 = Math.max(k.x1, im.px) + m, y1 = Math.max(k.y1, im.py) + m;
  return { w: x1 - x0 + 1, h: y1 - y0 + 1, px: im.px - x0, py: im.py - y0 }; }
function fit(im, cv, name) { const o = new Uint8Array(cv.w * cv.h * 4), dx = cv.px - im.px, dy = cv.py - im.py; let lost = 0;
  for (let y = 0; y < im.h; y++) for (let x = 0; x < im.w; x++) { const a = (y * im.w + x) * 4; if (!im.rgba[a + 3]) continue; const X = x + dx, Y = y + dy;
    if (X < 0 || Y < 0 || X >= cv.w || Y >= cv.h) { lost++; continue; } const b = (Y * cv.w + X) * 4; o[b] = im.rgba[a]; o[b + 1] = im.rgba[a + 1]; o[b + 2] = im.rgba[a + 2]; o[b + 3] = 255; }
  if (lost) throw new Error((name || 'fit') + ': ' + lost + ' inked pixels fall off the ' + cv.w + ' x ' + cv.h + ' canvas'); return { w: cv.w, h: cv.h, px: cv.px, py: cv.py, rgba: o }; }

// ---- the look rules, measured (check-kit.cjs asserts them on every picture) --------------------------------------------------------------
const KEYLINES = ['#1a1c22', '#101d21'].map(h => pack(...h2r(h)));
function measure(im) { const W = im.w, H = im.h, p = im.rgba, N = W * H, c = new Int32Array(N); let alpha = 0, key = 0, lone = 0, checker = 0, ring = 0, ringDark = 0; const pal = new Set();
  for (let i = 0; i < N; i++) { const a = p[i * 4 + 3]; if (a !== 0 && a !== 255) alpha++; c[i] = a ? pack(p[i * 4], p[i * 4 + 1], p[i * 4 + 2]) : -1; if (a) pal.add(c[i]); }
  const lum = (v) => 0.299 * (v >> 16) + 0.587 * ((v >> 8) & 255) + 0.114 * (v & 255);
  for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) { const i = y * W + x; if (c[i] < 0) continue;
    const nb = [x > 0 ? c[i - 1] : -1, x < W - 1 ? c[i + 1] : -1, y > 0 ? c[i - W] : -1, y < H - 1 ? c[i + W] : -1];
    if (nb.some(v => v < 0)) { if (KEYLINES.includes(c[i])) key++; ring++;
      // the pixel one step inward (away from the transparent side): a keyline ring is darker than what it rings, all the way round
      const dx = (nb[0] < 0 ? 1 : 0) - (nb[1] < 0 ? 1 : 0), dy = (nb[2] < 0 ? 1 : 0) - (nb[3] < 0 ? 1 : 0), X = x + dx, Y = y + dy;
      if ((dx || dy) && X >= 0 && Y >= 0 && X < W && Y < H && c[Y * W + X] >= 0 && lum(c[Y * W + X]) - lum(c[i]) > 40) ringDark++; }
    else if (nb[0] === nb[1] && nb[1] === nb[2] && nb[2] === nb[3] && nb[0] !== c[i]) lone++;
    if (x >= 1 && y >= 1 && x < W - 1 && y < H - 1) { const a = c[i], b = c[i + 1];
      if (a !== b && b >= 0 && c[i - 1] === b && c[i - W] === b && c[i + W] === b && c[i - W - 1] === a && c[i - W + 1] === a && c[i + W - 1] === a && c[i + W + 1] === a) checker++; } }
  return { alpha, keyline: key, lone, checker, ring, ringDark, ringDarkShare: ring ? ringDark / ring : 0, palette: pal.size }; }

module.exports = { TUNING, WARM, SE, CE, PPU, h2r, flatten, open, OPEN, blobs, unify, courses, rowsEvery, colsEvery, letters, warmGlass, despeckle, meshTint, glow, signGlow, speck, GLASS, SPECK, ink, canvasFor, fit, measure };
