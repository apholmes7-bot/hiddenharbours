'use strict';
/* look.cjs: the look pass a key scene sprite gets between the kit's render and the PNG. Node 18+, no dependencies.
   The set pieces kit is the art director's source and is pinned byte for byte, so nothing here edits it. The kit's light
   reads two occlusion maps that are coarser than the 32 px = 1 m art grid (12 and 24 texels a metre), and a long thin
   face leaks a false occluder along its diagonal, so a render carries single-pixel speckle inside faces that should be
   one flat tone. The owner's rule is flat stepped tones, so the bake removes that speckle and nothing else:
     1. COURSES   a texture finer than the pixel grid aliases into stipple. A piece may swap it, by face tag, for courses
                  that land on whole pixels (TUNING.courses). The geometry, the material and the light are the kit's.
     2. THIN      a face at most TUNING.thinPx wide on screen, or one a piece lists by tag (TUNING.smooth), takes, per
                  pixel, the commonest colour of its own pixels on the same texture step in a (2 r + 1) window: paint lines,
                  kerbs and the walks under a railing lose their acne; shadows keep their shape and courses their joints.
     3. BLOBS     inside one untextured face, an island of at most TUNING.blobPx pixels wholly surrounded by that face
                  takes the commonest colour round it. Inside a textured face only a single pixel is taken, and only when
                  at least TUNING.texturedAgree of its four neighbours agree and sit on its own texture step, so a joint
                  or a board gap one pixel wide is never mistaken for speckle.
   The silhouette, every boundary between two faces, and every colour are the kit's: no pixel gains a colour its own face
   did not already carry in this render. Deterministic; the same render gives the same bytes. */
const SE = Math.sin(40 * Math.PI / 180), PPU = 32;
const frac = (x) => ((x % 1) + 1) % 1;
// a course every `px` screen pixels along the face's long (v) axis, the joint one pixel wide and one ramp step darker
const coursesEvery = (px) => { const c = px / (PPU * SE); return (u, v) => frac(v / c) < 1 / px ? -1 : 0; };
const TUNING = {
  thinPx: 6, thinRadius: 2, smoothRadius: 3, blobPx: 4, texturedAgree: 3, passes: 3,
  // piece key -> [face tag, texture]: the Route 91 bridge's brick sidewalks and granite parapets, seen from above
  courses: { routeBridge: [['deck.sidewalk', coursesEvery(10)], ['deck.parapet', coursesEvery(19)]] },
  // piece key -> face tags that take the window vote whatever their width: the faces a fine railing shadows
  smooth: { routeBridge: ['deck.sidewalk', 'deck.parapet', 'deck.kerb'] },
};

/** Swap the listed face textures on a built model (NmcSetPieces.built(key, o)). Idempotent. */
function applyCourses(built) {
  const list = TUNING.courses[built.key]; if (!list || built.coursesApplied) return 0;
  let n = 0; const tags = built.mdl.TAGS;
  for (const f of built.mdl.faces) for (const [tag, tex] of list) if (tags[f.ti] === tag && f.tex) { f.tex = tex; n++; }
  built.coursesApplied = true; return n;
}

/** Remove in-face speckle from a kit render { w, h, rgba, frame }. Returns how many pixels changed. */
function flatten(r) {
  const W = r.w, H = r.h, px = r.rgba, gb = r.frame.gb, faces = r.frame.mdl.faces, N = W * H;
  const col = new Int32Array(N); for (let i = 0; i < N; i++) col[i] = px[i * 4 + 3] ? (px[i * 4] << 16 | px[i * 4 + 1] << 8 | px[i * 4 + 2]) : -1;
  const put = (i, c) => { col[i] = c; px[i * 4] = c >> 16; px[i * 4 + 1] = (c >> 8) & 255; px[i * 4 + 2] = c & 255; };
  let changed = 0;
  // 2. thin faces: the screen box of every face, then a mode filter over the face's own pixels
  const box = new Map();
  for (let i = 0; i < N; i++) { if (col[i] < 0) continue; const f = gb.fid[i], x = i % W, y = (i / W) | 0; let b = box.get(f); if (!b) box.set(f, b = [x, x, y, y]); if (x < b[0]) b[0] = x; if (x > b[1]) b[1] = x; if (y < b[2]) b[2] = y; if (y > b[3]) b[3] = y; }
  const tags = r.frame.mdl.TAGS, listed = TUNING.smooth[r.frame.piece] || [], thin = new Map();
  for (const [f, b] of box) { if (listed.includes(tags[faces[f].ti])) thin.set(f, TUNING.smoothRadius); else if (!faces[f].tex && Math.min(b[1] - b[0], b[3] - b[2]) + 1 <= TUNING.thinPx) thin.set(f, TUNING.thinRadius); }
  if (thin.size) { const src = col.slice();
    for (let i = 0; i < N; i++) { const f = gb.fid[i]; if (src[i] < 0 || !thin.has(f)) continue; const R = thin.get(f), x = i % W, y = (i / W) | 0, votes = new Map();
      for (let dy = -R; dy <= R; dy++) for (let dx = -R; dx <= R; dx++) { const xx = x + dx, yy = y + dy; if (xx < 0 || yy < 0 || xx >= W || yy >= H) continue; const j = yy * W + xx; if (src[j] < 0 || gb.fid[j] !== f || gb.sb[j] !== gb.sb[i]) continue; votes.set(src[j], (votes.get(src[j]) || 0) + 1); }
      let best = src[i], bn = votes.get(src[i]) || 0; for (const [c, n] of votes) if (n > bn) { best = c; bn = n; }
      if (best !== src[i]) { put(i, best); changed++; } } }
  // 3. blobs inside one face
  const stamp = new Int32Array(N);
  for (let pass = 1; pass <= TUNING.passes; pass++) { let did = 0, mark = 0; stamp.fill(0);
    for (let s = 0; s < N; s++) { if (stamp[s] || col[s] < 0) continue; const fid = gb.fid[s], c = col[s], textured = !!faces[fid].tex, cap = textured ? 1 : TUNING.blobPx;
      const comp = [s]; stamp[s] = ++mark; let ok = true; const border = new Map();
      for (let q = 0; q < comp.length && ok; q++) { const i = comp[q], x = i % W, y = (i / W) | 0;
        for (const j of [x > 0 ? i - 1 : -1, x < W - 1 ? i + 1 : -1, y > 0 ? i - W : -1, y < H - 1 ? i + W : -1]) {
          if (j < 0 || col[j] < 0 || gb.fid[j] !== fid) { ok = false; break; }
          if (col[j] !== c) { if (!textured || gb.sb[j] === gb.sb[i]) border.set(col[j], (border.get(col[j]) || 0) + 1); continue; }
          if (stamp[j] === mark) continue;
          if (stamp[j] || comp.length >= cap) { ok = false; break; }
          stamp[j] = mark; comp.push(j); } }
      if (!ok || !border.size) continue;
      let best = -1, bn = 0, tot = 0; for (const [k, n] of border) { tot += n; if (n > bn || (n === bn && k < best)) { best = k; bn = n; } }
      if (textured ? bn < TUNING.texturedAgree : bn * 2 < tot) continue;
      for (const i of comp) put(i, best); did += comp.length; }
    changed += did; if (!did) break; }
  return changed;
}

/** How many pixels still sit alone inside an untextured face (all four neighbours the same face, none its colour). */
function specks(r) {
  const W = r.w, H = r.h, px = r.rgba, gb = r.frame.gb, faces = r.frame.mdl.faces; let n = 0;
  const same = (i, j) => px[i * 4] === px[j * 4] && px[i * 4 + 1] === px[j * 4 + 1] && px[i * 4 + 2] === px[j * 4 + 2];
  for (let y = 1; y < H - 1; y++) for (let x = 1; x < W - 1; x++) { const i = y * W + x; if (!px[i * 4 + 3] || faces[gb.fid[i]].tex) continue;
    if ([i - 1, i + 1, i - W, i + W].every(j => px[j * 4 + 3] && gb.fid[j] === gb.fid[i] && !same(i, j))) n++; }
  return n;
}
module.exports = { TUNING, applyCourses, flatten, specks, coursesEvery };
