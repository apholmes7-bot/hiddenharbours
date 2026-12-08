'use strict';
/* look.cjs: the look pass every light-pass picture of this kit takes between the render and the PNG (after the key scenes bake's
   look.cjs, nmc-key-scenes-bake, #1672). Node 18+, no dependencies.
   CoastalPass.light reads occlusion maps coarser than the 32 px = 1 m grid, so a render carries single-pixel speckle and dotted runs
   along the edges of faces that should be one flat tone. The owner's rule is flat stepped tones. This kit's faces carry no texture
   (each is one material on one plane), so the pass may be firmer than #1672's and still never invent a tone:
     1. MODE    every pixel takes the commonest colour of its own face's pixels in a (2 r + 1) square round it (TUNING.radius). A cast
                shadow, larger than the window, keeps its shape; speckle and dotted edges go.
     1b NARROW  a piece of a face at most TUNING.narrow pixels across (its box, either way: a rail, a tailgate's top, a pillar) takes its
                own commonest colour all over: the mode window is too small a jury there, and its votes come out as bands.
     1c MINOR   (when TUNING.minor is set: the vehicles and boats) in a larger piece of a face, a tone covering less than that share of
                the piece takes the piece's commonest colour: the soft occlusion the light pass lays along a body's foot or a hull's
                floor otherwise comes out as a lumpy band. A cast shadow covering a good share of the face keeps its shape.
     2. BLOBS   an island of at most TUNING.blobPx pixels wholly inside one face takes the commonest colour round it.
     3. LONE    a pixel whose four neighbours are one other colour and lie in its own face takes that colour.
     4. STEPS   inside one face, a 2 x 2 checker takes its top-left colour on its top right, and a run of four pixels in a line, each a
                different colour from the last (a one-pixel stepped band: a gradient or a dither), takes its first colour on its second;
                the lone rule again with them, until none is left (at most 8 rounds). Steps 4 and 5 take turns until both are done.
     5. THIN    no one-pixel line or speck: the owner's rule 1, a shape is two pixels or larger, so no one-pixel line, edge, rim or
                speck (a pale lit edge, a bumper or lamp seen end on, a crack one pixel wide). Such a pixel takes the colour of a
                neighbour across it: the one in its own face, else the one whose own run that way is longer (the larger shape), else the
                darker. A pixel with clear on both sides that way keeps its colour: a one-pixel limb of the silhouette is the geometry's
                to fix, and the checks count them (slivers()).
   The silhouette and every colour are the render's: steps 1 to 4 give no pixel a colour its own face did not already carry, and step 5
   only moves a boundary by a pixel. Deterministic: the same render gives the same bytes. */
const TUNING = { radius: 3, narrow: 4, minor: 0, blobPx: 4, passes: 3, thinRounds: 40 };

/* faces on one plane in one material are one surface (a body side built in slices round its wheel arches): the pass works per
   surface, so a slice two pixels wide votes with the whole side. Returns a per-pixel surface index (-1 where clear). */
function surfaces(fr) { const faces = fr.mdl.faces, key = new Map(), sid = new Int32Array(faces.length);
  for (let f = 0; f < faces.length; f++) { const v = faces[f].v; let n = [0, 0, 0];
    for (let k = 0; k < v.length; k++) { const a = v[k], b = v[(k + 1) % v.length]; n[0] += (a[1] - b[1]) * (a[2] + b[2]); n[1] += (a[2] - b[2]) * (a[0] + b[0]); n[2] += (a[0] - b[0]) * (a[1] + b[1]); }
    const m = Math.hypot(n[0], n[1], n[2]) || 1; n = n.map(q => q / m); if (n[2] < -1e-6 || (Math.abs(n[2]) <= 1e-6 && (n[1] < -1e-6 || (Math.abs(n[1]) <= 1e-6 && n[0] < 0)))) n = n.map(q => -q);
    const d = n[0] * v[0][0] + n[1] * v[0][1] + n[2] * v[0][2], k = faces[f].mi + '|' + n.map(q => Math.round(q * 200)).join(',') + '|' + Math.round(d * 100);
    if (!key.has(k)) key.set(k, key.size); sid[f] = key.get(k); }
  const g = fr.gb.fid, out = new Int32Array(g.length); for (let i = 0; i < g.length; i++) out[i] = g[i] < 0 ? -1 : sid[g[i]]; return out; }

/** Flatten a render { w, h, rgba, fr } in place (fr: the CoastalPass frame, fr.gb.fid the face under each pixel). Returns pixels changed. */
function flatten(r, tuning) {
  const T = Object.assign({}, TUNING, tuning || {}), W = r.w, H = r.h, px = r.rgba, fid = surfaces(r.fr), N = W * H;
  const col = new Int32Array(N); for (let i = 0; i < N; i++) col[i] = px[i * 4 + 3] ? (px[i * 4] << 16 | px[i * 4 + 1] << 8 | px[i * 4 + 2]) : -1;
  const put = (i, c) => { col[i] = c; px[i * 4] = c >> 16; px[i * 4 + 1] = (c >> 8) & 255; px[i * 4 + 2] = c & 255; };
  let changed = 0;
  // 1. mode within the face
  if (T.radius > 0) { const src = col.slice(), R = T.radius;
    for (let i = 0; i < N; i++) { if (src[i] < 0) continue; const f = fid[i], x = i % W, y = (i / W) | 0, votes = new Map();
      for (let dy = -R; dy <= R; dy++) { const yy = y + dy; if (yy < 0 || yy >= H) continue; for (let dx = -R; dx <= R; dx++) { const xx = x + dx; if (xx < 0 || xx >= W) continue; const j = yy * W + xx;
        if (src[j] < 0 || fid[j] !== f) continue; votes.set(src[j], (votes.get(src[j]) || 0) + 1); } }
      let best = src[i], bn = votes.get(src[i]) || 0; for (const [c, n] of votes) if (n > bn) { best = c; bn = n; }
      if (best !== src[i]) { put(i, best); changed++; } } }
  // 1b. narrow pieces of a face: one colour each
  const stamp = new Int32Array(N);
  if (T.narrow > 0 || T.minor > 0) { let mark = 0;
    for (let s0 = 0; s0 < N; s0++) { if (stamp[s0] || col[s0] < 0) continue; const f = fid[s0], comp = [s0]; stamp[s0] = ++mark; let x0 = W, x1 = -1, y0 = H, y1 = -1;
      for (let q = 0; q < comp.length; q++) { const i = comp[q], x = i % W, y = (i / W) | 0; if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y;
        for (const j of [x > 0 ? i - 1 : -1, x < W - 1 ? i + 1 : -1, y > 0 ? i - W : -1, y < H - 1 ? i + W : -1]) if (j >= 0 && !stamp[j] && col[j] >= 0 && fid[j] === f) { stamp[j] = mark; comp.push(j); } }
      const narrow = Math.min(x1 - x0, y1 - y0) + 1 <= T.narrow; if (!narrow && !(T.minor > 0)) continue;
      const votes = new Map(); for (const i of comp) votes.set(col[i], (votes.get(col[i]) || 0) + 1);
      let best = -1, bn = 0; for (const [c, n] of votes) if (n > bn || (n === bn && c < best)) { best = c; bn = n; }
      for (const i of comp) if (col[i] !== best && (narrow || votes.get(col[i]) < T.minor * comp.length)) { put(i, best); changed++; } } }
  // 2. islands wholly inside one face
  for (let pass = 1; pass <= T.passes; pass++) { let did = 0, mark = 0; stamp.fill(0);
    for (let s = 0; s < N; s++) { if (stamp[s] || col[s] < 0) continue; const f = fid[s], c = col[s], comp = [s]; stamp[s] = ++mark; let ok = true; const border = new Map();
      for (let q = 0; q < comp.length && ok; q++) { const i = comp[q], x = i % W, y = (i / W) | 0;
        for (const j of [x > 0 ? i - 1 : -1, x < W - 1 ? i + 1 : -1, y > 0 ? i - W : -1, y < H - 1 ? i + W : -1]) {
          if (j < 0 || col[j] < 0 || fid[j] !== f) { ok = false; break; }
          if (col[j] !== c) { border.set(col[j], (border.get(col[j]) || 0) + 1); continue; }
          if (stamp[j] === mark) continue; if (stamp[j] || comp.length >= T.blobPx) { ok = false; break; } stamp[j] = mark; comp.push(j); } }
      if (!ok || !border.size) continue;
      let best = -1, bn = 0; for (const [k, n] of border) if (n > bn || (n === bn && k < best)) { best = k; bn = n; }
      for (const i of comp) put(i, best); did += comp.length; }
    changed += did; if (!did) break; }
  // 3. lone pixels in their own face
  for (let pass = 0; pass < 2; pass++) { let did = 0;
    for (let y = 1; y < H - 1; y++) for (let x = 1; x < W - 1; x++) { const i = y * W + x; if (col[i] < 0) continue; const n4 = [i - 1, i + 1, i - W, i + W];
      if (n4.every(j => col[j] >= 0 && fid[j] === fid[i] && col[j] === col[n4[0]] && col[j] !== col[i])) { put(i, col[n4[0]]); did++; } }
    changed += did; if (!did) break; }
  // 4. checkers and one-pixel stepped bands inside one face
  const same = (a, b) => col[a] >= 0 && col[b] >= 0 && fid[a] === fid[b];
  const steps = () => { let all = 0; for (let pass = 0; pass < 8; pass++) { let did = 0;
    for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) { const i = y * W + x; if (col[i] < 0) continue;
      if (x > 0 && y > 0 && x < W - 1 && y < H - 1) { const n4 = [i - 1, i + 1, i - W, i + W];
        if (n4.every(j => same(i, j) && col[j] === col[n4[0]] && col[j] !== col[i])) { put(i, col[n4[0]]); did++; continue; } }
      if (x < W - 1 && y < H - 1) { const b = i + 1, c = i + W, d = i + W + 1;
        if (same(i, b) && same(i, c) && same(i, d) && col[i] === col[d] && col[b] === col[c] && col[i] !== col[b]) { put(b, col[i]); did++; } }
      for (const st of [1, W]) { if ((st === 1 && x + 3 >= W) || (st === W && y + 3 >= H)) continue; const q = [i, i + st, i + 2 * st, i + 3 * st];
        if (!q.every(j => same(i, j))) continue; const cs = q.map(j => col[j]);
        if (cs[0] !== cs[1] && cs[1] !== cs[2] && cs[2] !== cs[3] && new Set(cs).size === 4) { put(q[1], cs[0]); did++; } } }
    all += did; if (!did) break; } return all; };
  // 5. no one-pixel run, across or down
  const at = (x, y) => (x < 0 || y < 0 || x >= W || y >= H) ? -1 : col[y * W + x];
  const run = (x, y, dx, dy) => { const c = at(x, y); let n = 1; for (let k = 1; k < 40 && at(x + k * dx, y + k * dy) === c; k++) n++; for (let k = 1; k < 40 && at(x - k * dx, y - k * dy) === c; k++) n++; return n; };
  const lum = (c) => 0.299 * (c >> 16) + 0.587 * ((c >> 8) & 255) + 0.114 * (c & 255);
  // a pixel is thin across (or down) when its colour differs from both neighbours that way, not both clear. It is part of a one-pixel
  // line when it is thin both ways (a speck, a diagonal hairline) or when a neighbour along it is the same colour and thin the same way;
  // the lone thin pixel at the tip of a wider shape, or at a step of a slanting edge, is the shape's own corner and stays. Each round
  // finds every line pixel, then gives each the colour of a neighbour across that is no line pixel itself (in its own face first, then
  // the longer run, then the darker), all at once; if none can move so, they go one by one in reading order.
  const across = (x, y) => { const c = at(x, y), d = []; if (c < 0) return d;
    for (const [dx, dy] of [[1, 0], [0, 1]]) { const a = at(x - dx, y - dy), b = at(x + dx, y + dy); if (a !== c && b !== c && !(a < 0 && b < 0)) d.push([dx, dy]); } return d; };
  const thinDirs = (x, y) => { const d = across(x, y); if (d.length !== 1) return d; const [dx, dy] = d[0], c = at(x, y);
    for (const [ex, ey] of [[x - dy, y - dx], [x + dy, y + dx]]) if (at(ex, ey) === c && across(ex, ey).some(q => q[0] === dx && q[1] === dy)) return d;
    return []; };
  const pick = (x, y, dirs, isThin) => { const i = y * W + x; let best = -1, bs = -Infinity;
    for (const [dx, dy] of dirs) for (const [qx, qy] of [[x - dx, y - dy], [x + dx, y + dy]]) { const q = at(qx, qy); if (q < 0) continue; const j = qy * W + qx; if (isThin && isThin[j]) continue;
      const sc = (fid[j] === fid[i] ? 1e6 : 0) + run(qx, qy, dx, dy) * 1e3 - lum(q); if (sc > bs) { bs = sc; best = q; } }
    return best; };
  const thinAll = () => { let all = 0; for (let pass = 0; pass < T.thinRounds; pass++) { const list = [], isThin = new Uint8Array(N);
    for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) { const d = thinDirs(x, y); if (d.length) { list.push([x, y, d]); isThin[y * W + x] = 1; } }
    if (!list.length) break;
    const moves = []; for (const [x, y, d] of list) { const q = pick(x, y, d, isThin); if (q >= 0) moves.push([y * W + x, q]); }
    if (moves.length) { for (const [i, q] of moves) put(i, q); all += moves.length; continue; }
    for (const [x, y] of list) { const d = thinDirs(x, y); if (!d.length) continue; const q = pick(x, y, d, null); if (q >= 0) { put(y * W + x, q); all++; } } } return all; };
  // steps 4 and 5 in turn until neither has anything left to do (a moved boundary can leave a band; a band's fix can leave a line)
  for (let k = 0; k < 4; k++) { const a4 = steps(), a5 = thinAll(); changed += a4 + a5; if (!a5) break; }
  return changed;
}
/** One-pixel lines in a picture { w, h, rgba }, as THIN finds them (clear counts as a colour). inside: at least one neighbour across is
    opaque (THIN removes these); limb: both neighbours across are clear (a one-pixel limb of the silhouette, two pixels long or more). */
function slivers(im) { const W = im.w, H = im.h, a = im.rgba, at = (x, y) => (x < 0 || y < 0 || x >= W || y >= H || !a[(y * W + x) * 4 + 3]) ? -1 : (a[(y * W + x) * 4] << 16 | a[(y * W + x) * 4 + 1] << 8 | a[(y * W + x) * 4 + 2]);
  const across = (x, y, open) => { const c = at(x, y), d = []; if (c < 0) return d;
    for (const [dx, dy] of [[1, 0], [0, 1]]) { const p = at(x - dx, y - dy), q = at(x + dx, y + dy); if (p !== c && q !== c && (open ? p < 0 && q < 0 : !(p < 0 && q < 0))) d.push([dx, dy]); } return d; };
  const line = (x, y, open) => { const d = across(x, y, open); if (!d.length) return false; if (d.length > 1) return true; const [dx, dy] = d[0], c = at(x, y);
    return [[x - dy, y - dx], [x + dy, y + dx]].some(([ex, ey]) => at(ex, ey) === c && across(ex, ey, open).some(q => q[0] === dx && q[1] === dy)); };
  let inside = 0, limb = 0;
  for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) { if (line(x, y, false)) inside++; else if (line(x, y, true)) limb++; }
  return { inside, limb }; }
module.exports = { TUNING, flatten, surfaces, slivers };
