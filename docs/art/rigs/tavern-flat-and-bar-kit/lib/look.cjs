'use strict';
/* look.cjs: the look pass every furniture picture gets between the light pass and the PNG. Node 18+, no dependencies.
   Adapted from nmc-key-scenes-bake/look.cjs (an open pull request at the time; copied, not required). The shared light reads
   occlusion maps coarser than the 32 px = 1 m grid, so a render can carry single-pixel speckle inside faces that should be one
   flat tone. The owner's rule is flat stepped tones; this removes the speckle and nothing else:
     1. ONE TONE every face takes its own commonest colour, so each face is exactly one flat tone: a pixel-painted run (the
                 chalkboard's words, a painting, the dart board) is one tone, and a top or a front loses the speckle and the stray
                 one-pixel crevice lines the coarse light maps leave along its edges. Faces still differ by material, band and
                 the way they face the light, which is what separates the shapes.
     2. THIN     a face at most TUNING.thinPx wide on screen takes, per pixel, the commonest colour of its own pixels on the same
                 band in a (2 r + 1) window: legs, rails and edges lose their acne.
     3. BLOBS    inside one face, an island of at most TUNING.blobPx pixels wholly surrounded by that face takes the commonest
                 colour round it.
     4. LONE     last, any pixel whose four neighbours are all opaque and all one other colour takes that colour (the check's
                 own definition of noise). Deliberate details are drawn two pixels or more, so this only ever eats speckle and
                 the one-pixel stair steps a diagonal facing makes of a seam.
     5. DOTS     then any pixel that shares its colour with none of its eight neighbours, inside the picture or on its edge (a
                 knob, a bottle cap, a seam step left one pixel big by a diagonal facing, a thin rail broken into alternate
                 tones) takes its neighbours' colour: no single pixel carries texture.
                 4 and 5 run in turn until neither changes a pixel (one can leave the other a pixel to clear).
   LETTERS (settled rule 6, one art pixel per pixel) are spared 4 and 5: a sign's painted letters (faces tagged TUNING.letterTags)
   keep their one-pixel counters, since the hole in a 3 x 5 A, B or R is one pixel by design, not texture.
   No pixel gains a colour its face (or, in 4 and 5, its neighbours) did not already carry in this render. Deterministic. */
const TUNING = { thinPx: 6, thinRadius: 2, blobPx: 4, passes: 3, letterTags: ['px.chalk.board'] };

/* which pixels of a render are a sign's letters (1) */
function letterMask(r) { const N = r.w * r.h, m = new Uint8Array(N), gb = r.fr.gb, faces = r.fr.mdl.faces, tags = r.fr.mdl.TAGS;
  for (let i = 0; i < N; i++) { const f = gb.fid[i]; if (f < 0 || !r.rgba[i * 4 + 3]) continue; const t = tags[faces[f].ti] || ''; if (TUNING.letterTags.some((l) => t === l || t.startsWith(l + '.'))) m[i] = 1; }
  return m; }

function flatten(r) {
  const W = r.w, H = r.h, px = r.rgba, fr = r.fr, gb = fr.gb, faces = fr.mdl.faces, tags = fr.mdl.TAGS, N = W * H;
  const col = new Int32Array(N); for (let i = 0; i < N; i++) col[i] = px[i * 4 + 3] ? (px[i * 4] << 16 | px[i * 4 + 1] << 8 | px[i * 4 + 2]) : -1;
  const put = (i, c) => { col[i] = c; px[i * 4] = c >> 16; px[i * 4 + 1] = (c >> 8) & 255; px[i * 4 + 2] = c & 255; };
  let changed = 0;
  // 1. one tone a face
  const byFace = new Map();
  for (let i = 0; i < N; i++) { if (col[i] < 0) continue; const f = gb.fid[i]; if (f < 0) continue; let m = byFace.get(f); if (!m) byFace.set(f, m = new Map()); m.set(col[i], (m.get(col[i]) || 0) + 1); }
  // a painted run takes the commonest colour of every run of its palette entry (material and band) in the picture, so one
  // colour of a little picture is one tone everywhere, whatever the coarse light maps did to the run's few pixels
  const group = new Map(), gkey = (f) => faces[f].mi + ':' + faces[f].b;
  for (const [f, m] of byFace) { if (!(tags[faces[f].ti] || '').startsWith('px.')) continue; let g = group.get(gkey(f)); if (!g) group.set(gkey(f), g = new Map()); for (const [c, n] of m) g.set(c, (g.get(c) || 0) + n); }
  for (const [f, m] of byFace) { const src = (tags[faces[f].ti] || '').startsWith('px.') ? group.get(gkey(f)) : m; let best = -1, bn = -1; for (const [c, n] of src) if (n > bn || (n === bn && c < best)) { best = c; bn = n; } byFace.set(f, best); }
  for (let i = 0; i < N; i++) { if (col[i] < 0) continue; const f = gb.fid[i]; if (byFace.has(f) && col[i] !== byFace.get(f)) { put(i, byFace.get(f)); changed++; } }
  // 2. thin faces
  const box = new Map();
  for (let i = 0; i < N; i++) { if (col[i] < 0) continue; const f = gb.fid[i], x = i % W, y = (i / W) | 0; let b = box.get(f); if (!b) box.set(f, b = [x, x, y, y]); if (x < b[0]) b[0] = x; if (x > b[1]) b[1] = x; if (y < b[2]) b[2] = y; if (y > b[3]) b[3] = y; }
  const thin = new Set(); for (const [f, b] of box) if (!byFace.has(f) && Math.min(b[1] - b[0], b[3] - b[2]) + 1 <= TUNING.thinPx) thin.add(f);
  if (thin.size) { const src = col.slice(), R = TUNING.thinRadius;
    for (let i = 0; i < N; i++) { const f = gb.fid[i]; if (src[i] < 0 || !thin.has(f)) continue; const x = i % W, y = (i / W) | 0, votes = new Map();
      for (let dy = -R; dy <= R; dy++) for (let dx = -R; dx <= R; dx++) { const xx = x + dx, yy = y + dy; if (xx < 0 || yy < 0 || xx >= W || yy >= H) continue; const j = yy * W + xx; if (src[j] < 0 || gb.fid[j] !== f || gb.sb[j] !== gb.sb[i]) continue; votes.set(src[j], (votes.get(src[j]) || 0) + 1); }
      let best = src[i], bn = votes.get(src[i]) || 0; for (const [c, n] of votes) if (n > bn || (n === bn && c < best)) { best = c; bn = n; }
      if (best !== src[i]) { put(i, best); changed++; } } }
  // 3. blobs inside one face
  const stamp = new Int32Array(N);
  for (let pass = 1; pass <= TUNING.passes; pass++) { let did = 0, mark = 0; stamp.fill(0);
    for (let s = 0; s < N; s++) { if (stamp[s] || col[s] < 0) continue; const fid = gb.fid[s], c = col[s];
      const comp = [s]; stamp[s] = ++mark; let ok = true; const border = new Map();
      for (let q = 0; q < comp.length && ok; q++) { const i = comp[q], x = i % W, y = (i / W) | 0;
        for (const j of [x > 0 ? i - 1 : -1, x < W - 1 ? i + 1 : -1, y > 0 ? i - W : -1, y < H - 1 ? i + W : -1]) {
          if (j < 0 || col[j] < 0 || gb.fid[j] !== fid) { ok = false; break; }
          if (col[j] !== c) { border.set(col[j], (border.get(col[j]) || 0) + 1); continue; }
          if (stamp[j] === mark) continue;
          if (stamp[j] || comp.length >= TUNING.blobPx) { ok = false; break; }
          stamp[j] = mark; comp.push(j); } }
      if (!ok || !border.size) continue;
      let best = -1, bn = 0, tot = 0; for (const [k, n] of border) { tot += n; if (n > bn || (n === bn && k < best)) { best = k; bn = n; } }
      if (bn * 2 < tot) continue;
      for (const i of comp) put(i, best); did += comp.length; }
    changed += did; if (!did) break; }
  const keep = letterMask(r);
  for (let round = 0; round < 6; round++) { const n = despeckle(r, keep) + undot(r, keep); changed += n; if (!n) break; }
  return changed;
}

/* 5. DOTS (settled rule 1: no single pixel as texture): a pixel that shares its colour with none of its eight neighbours, inside
   or on the edge, takes the commonest colour of its opaque four neighbours (none: of its opaque eight; ties: by count among
   the eight, then the lowest value). A pixel with no opaque neighbour at all is a shape, not a dot, and stays. The scan
   writes in place, so of two alternating pixels the second already sees the first's new colour; repeated until none is left. */
function neighbours(W, H, i) { const x = i % W, y = (i / W) | 0, n4 = [], d = [];
  if (x > 0) n4.push(i - 1); if (x < W - 1) n4.push(i + 1); if (y > 0) n4.push(i - W); if (y < H - 1) n4.push(i + W);
  if (x > 0 && y > 0) d.push(i - W - 1); if (x < W - 1 && y > 0) d.push(i - W + 1); if (x > 0 && y < H - 1) d.push(i + W - 1); if (x < W - 1 && y < H - 1) d.push(i + W + 1);
  return [n4, n4.concat(d)]; }
function undot(im, keep) { let total = 0; for (let pass = 0; pass < 6; pass++) { const n = undotPass(im, keep); total += n; if (!n) break; } return total; }
function undotPass(im, keep) {
  const W = im.w, H = im.h, px = im.rgba, N = W * H, col = new Int32Array(N); let n = 0;
  for (let i = 0; i < N; i++) col[i] = px[i * 4 + 3] ? (px[i * 4] << 16 | px[i * 4 + 1] << 8 | px[i * 4 + 2]) : -1;
  for (let i = 0; i < N; i++) { const c = col[i]; if (c < 0 || (keep && keep[i])) continue;
    const [n4, n8] = neighbours(W, H, i); if (n8.some((j) => col[j] === c)) continue;
    const o4 = n4.filter((j) => col[j] >= 0), o8 = n8.filter((j) => col[j] >= 0), pool = o4.length ? o4 : o8; if (!pool.length) continue;
    const v = new Map(), v8 = new Map(); for (const j of pool) v.set(col[j], (v.get(col[j]) || 0) + 1); for (const j of o8) v8.set(col[j], (v8.get(col[j]) || 0) + 1);
    let best = -1, b = -1, b8 = -1; for (const [k, m] of v) { const m8 = v8.get(k) || 0; if (m > b || (m === b && (m8 > b8 || (m8 === b8 && k < best)))) { best = k; b = m; b8 = m8; } }
    col[i] = best; px[i * 4] = best >> 16; px[i * 4 + 1] = (best >> 8) & 255; px[i * 4 + 2] = best & 255; n++; }
  return n;
}
/* how many dots a picture still has (the check's measure): pixels, inside or on the edge, with an opaque neighbour but no
   neighbour of their own colour among their eight, letters (keep) aside */
function dots(im, keep) {
  const W = im.w, H = im.h, px = im.rgba; let n = 0; const same = (a, b) => px[a * 4] === px[b * 4] && px[a * 4 + 1] === px[b * 4 + 1] && px[a * 4 + 2] === px[b * 4 + 2];
  for (let i = 0; i < W * H; i++) { if (!px[i * 4 + 3] || (keep && keep[i])) continue;
    const o8 = neighbours(W, H, i)[1].filter((j) => px[j * 4 + 3]); if (o8.length && !o8.some((j) => same(i, j))) n++; }
  return n;
}

/* 4. a pixel whose four neighbours are opaque and one other colour takes that colour; repeated until none is left */
function despeckle(im, keep) {
  const W = im.w, H = im.h, px = im.rgba; let total = 0;
  for (let pass = 0; pass < 6; pass++) { let n = 0;
    for (let y = 1; y < H - 1; y++) for (let x = 1; x < W - 1; x++) { const i = (y * W + x) * 4; if (!px[i + 3] || (keep && keep[i / 4])) continue;
      const nb = [i - 4, i + 4, i - W * 4, i + W * 4]; if (nb.some(j => !px[j + 3])) continue;
      const a = nb[0]; if (!nb.every(j => px[j] === px[a] && px[j + 1] === px[a + 1] && px[j + 2] === px[a + 2])) continue;
      if (px[i] === px[a] && px[i + 1] === px[a + 1] && px[i + 2] === px[a + 2]) continue;
      px[i] = px[a]; px[i + 1] = px[a + 1]; px[i + 2] = px[a + 2]; n++; }
    total += n; if (!n) break; }
  return total;
}

/* how many lone pixels a picture still has (the check's measure), letters (keep) aside */
function lonePixels(im, keep) {
  const W = im.w, H = im.h, px = im.rgba; let n = 0;
  for (let y = 1; y < H - 1; y++) for (let x = 1; x < W - 1; x++) { const i = (y * W + x) * 4; if (!px[i + 3] || (keep && keep[i / 4])) continue;
    const nb = [i - 4, i + 4, i - W * 4, i + W * 4]; if (nb.some(j => !px[j + 3])) continue; const a = nb[0];
    if (nb.every(j => px[j] === px[a] && px[j + 1] === px[a + 1] && px[j + 2] === px[a + 2]) && !(px[i] === px[a] && px[i + 1] === px[a + 1] && px[i + 2] === px[a + 2])) n++; }
  return n;
}
module.exports = { TUNING, flatten, letterMask, despeckle, undot, dots, lonePixels };
