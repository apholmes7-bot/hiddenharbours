/* SOLID: the small renderer the three carry containers share. Copied from the deck catch kit's deckSolid.js (open as #1686)
   so this kit depends on nothing unmerged; the box, the arch, the lines and the clean-up passes are unchanged, so a box drawn
   here is the same pixels as there. New here: the open tub (an open-topped box with walls, a floor and contents), flat
   shapes drawn on the contents (fillArt), and the no-specks pass (minPatch).

   THE VIEW. 32 px to the metre, the 3/4 view at 40 degrees: a height rises cos 40 to the pixel, a depth into the picture
   recedes sin 40. On the four straight-on facings (rig dir 0, 2, 4, 6) that is exactly the game's view. On the four diagonal
   facings the depth step is snapped to 1/2 (a 2:1 line, the pixel artist's even step) instead of sin 40 = 0.643, so every
   edge running across a diagonal stair-steps in even runs of two pixels; heights are unchanged. The diagonal pictures are
   therefore about a fifth shallower in depth than a true 40 degree view.

   HOW. A solid is a few shapes in the piece's own metres (box; half-round arch with its two end caps; open tub). A pixel
   centre casts one ray into the picture (after the facing's turn: rig dir d turns the piece d x 45 degrees counterclockwise)
   and takes the nearest shape; the piece's tone() turns that hit into one flat step of a five-step ramp. An open tub is met
   on its outside faces, on its rim, or, where the ray drops inside the rim, on the far inside wall it meets first or on the
   contents' top (the floor when empty): faces 'in-x-', 'in-x+', 'in-y-', 'in-y+' (named by the wall's side) and 'fill'.
   The thin things (slat gaps, vents) are NOT geometry: they are lines in the piece's metres, rasterised once per column (or
   row) on the projected line, so a line is exactly one pixel thick and a 2:1 line steps evenly; a line pixel is painted only
   where the ray there meets that same face at that same point (so a hidden line stays hidden) and never on the silhouette's
   edge (so nothing reads as an outline). A last pass folds any pixel left alone inside one other colour into that colour,
   any pixel with no pixel of its own colour touching it (a dot) into its neighbours' colour, and catch seen through a gap is
   never left as a single pixel. A scene may also ask for no specks (minPatch): then any patch of one colour smaller than
   that takes its neighbour's colour (all three containers ask for 4).

   Exposes globalThis.DeckSolid = { PPM, SIN, COS, stepOf, rot, project, planarStep, render(scene, dir) }. */
(function (root) {
  'use strict';
  const PPM = 32, ELEV = 40 * Math.PI / 180, SIN = Math.sin(ELEV), COS = Math.cos(ELEV), EPS = 1e-4;
  const stepOf = (dir) => (dir % 2 ? 0.5 : SIN);
  const rot = (p, a) => { const c = Math.cos(a), s = Math.sin(a); return [p[0] * c - p[1] * s, p[0] * s + p[1] * c, p[2]]; };
  const hexRgb = (h) => [parseInt(h.slice(1, 3), 16), parseInt(h.slice(3, 5), 16), parseInt(h.slice(5, 7), 16)];
  const add = (a, b, t) => [a[0] + b[0] * t, a[1] + b[1] * t, a[2] + b[2] * t];
  const norm = (v) => { const l = Math.hypot(v[0], v[1], v[2]) || 1; return [v[0] / l, v[1] / l, v[2] / l]; };

  // screen offset in px from the pivot (y down) of a point in the piece's metres, at rig dir `dir`
  function project(p, dir) { const w = rot(p, dir * Math.PI / 4); return [w[0] * PPM, -(w[1] * stepOf(dir) + w[2] * COS) * PPM]; }

  // one flat step for a flat face by its world normal: top 4, facing west / south-west (the key) 3, south 2, east 1
  function planarStep(nw) {
    if (nw[2] > 0.5) return 4;
    const lit = -nw[0] * 0.8 - nw[1] * 0.2;
    return lit > 0.45 ? 3 : lit > -0.2 ? 2 : 1;
  }

  function hitBox(s, O, D) {
    let t0 = -Infinity, t1 = Infinity, ax = -1, sg = 0;
    for (let k = 0; k < 3; k++) {
      if (Math.abs(D[k]) < 1e-12) { if (O[k] < s.min[k] || O[k] > s.max[k]) return null; continue; }
      let ta = (s.min[k] - O[k]) / D[k], tb = (s.max[k] - O[k]) / D[k], sgn = -1;
      if (ta > tb) { const q = ta; ta = tb; tb = q; sgn = 1; }
      if (ta > t0) { t0 = ta; ax = k; sg = sgn; }
      if (tb < t1) t1 = tb;
    }
    if (t0 > t1 || ax < 0) return null;
    const n = [0, 0, 0]; n[ax] = sg;
    const face = ax === 2 ? (sg > 0 ? 'top' : 'bottom') : (ax === 0 ? 'x' : 'y') + (sg > 0 ? '+' : '-');
    return { t: t0, n, face };
  }
  // a half-round top along local x: (y/ry)^2 + ((z-z0)/rz)^2 = 1 for z >= z0, x0 <= x <= x1, closed by two flat end caps
  function hitArch(s, O, D) {
    let best = null;
    const Z0 = O[2] - s.z0, A = (D[1] / s.ry) ** 2 + (D[2] / s.rz) ** 2, B = 2 * (O[1] * D[1] / s.ry ** 2 + Z0 * D[2] / s.rz ** 2),
      C = (O[1] / s.ry) ** 2 + (Z0 / s.rz) ** 2 - 1, disc = B * B - 4 * A * C;
    if (A > 0 && disc >= 0) {
      const t = (-B - Math.sqrt(disc)) / (2 * A), P = add(O, D, t);
      if (P[0] >= s.x0 && P[0] <= s.x1 && P[2] >= s.z0) best = { t, n: norm([0, P[1] / s.ry ** 2, (P[2] - s.z0) / s.rz ** 2]), face: 'arch' };
    }
    for (const [x, sg] of [[s.x0, -1], [s.x1, 1]]) {
      if (Math.abs(D[0]) < 1e-12 || D[0] * sg >= 0) continue;          // a cap faces out: only its outside is met
      const t = (x - O[0]) / D[0], P = add(O, D, t);
      if (P[2] >= s.z0 && (P[1] / s.ry) ** 2 + ((P[2] - s.z0) / s.rz) ** 2 <= 1 && (!best || t < best.t)) best = { t, n: [sg, 0, 0], face: sg < 0 ? 'x-' : 'x+' };
    }
    return best;
  }
  // an open tub: the outside of its box, its rim, and inside the rim the far inside wall or the contents' top at s.fillZ
  function hitTub(s, O, D) {
    const h = hitBox(s, O, D);
    if (!h || h.face !== 'top') return h;
    const P = add(O, D, h.t), w = s.wall, ix0 = s.min[0] + w, ix1 = s.max[0] - w, iy0 = s.min[1] + w, iy1 = s.max[1] - w;
    if (P[0] <= ix0 || P[0] >= ix1 || P[1] <= iy0 || P[1] >= iy1) return h;   // the rim
    let best = { t: (s.fillZ - O[2]) / D[2], n: [0, 0, 1], face: 'fill', viaTop: true };
    for (const [k, lo, hi] of [[0, ix0, ix1], [1, iy0, iy1]]) {
      if (Math.abs(D[k]) < 1e-12) continue;
      const far = D[k] > 0 ? hi : lo, t = (far - O[k]) / D[k];
      if (t > h.t && t < best.t) { const n = [0, 0, 0]; n[k] = D[k] > 0 ? -1 : 1; best = { t, n, face: 'in-' + (k ? 'y' : 'x') + (D[k] > 0 ? '+' : '-'), viaTop: true }; }
    }
    return best;
  }
  function cast(shapes, O, D) {
    let best = null;
    for (const s of shapes) {
      const h = s.kind === 'box' ? hitBox(s, O, D) : s.kind === 'tub' ? hitTub(s, O, D) : hitArch(s, O, D);
      if (h && (!best || h.t < best.t - 1e-9)) { h.shape = s; best = h; }
    }
    if (best) best.P = add(O, D, best.t);
    return best;
  }

  // the pixels of one line through local points, in order: one pixel per column (or per row for a steep line), sampled at
  // the pixel centre, so a straight line is one pixel thick and a 2:1 line steps two by two
  function rasterSegment(A, B, dir, ox, oy, out) {
    const a = project(A, dir), b = project(B, dir), xa = ox + a[0], ya = oy + a[1], xb = ox + b[0], yb = oy + b[1];
    const flat = Math.abs(xb - xa) >= Math.abs(yb - ya);
    const [p0, p1, q0, q1] = flat ? [xa, xb, ya, yb] : [ya, yb, xa, xb];
    if (Math.abs(p1 - p0) < 1e-9) return;
    const lo = Math.ceil(Math.min(p0, p1) - 0.5 + EPS), hi = Math.floor(Math.max(p0, p1) - 0.5 - EPS);
    const order = p1 >= p0 ? 1 : -1;
    for (let i = order > 0 ? lo : hi; order > 0 ? i <= hi : i >= lo; i += order) {
      const t = (i + 0.5 - p0) / (p1 - p0), q = Math.floor(q0 + (q1 - q0) * t + EPS);
      const u = flat ? i : q, v = flat ? q : i;
      const last = out[out.length - 1];
      if (!last || last.u !== u || last.v !== v) out.push({ u, v, Q: add(A, [B[0] - A[0], B[1] - A[1], B[2] - A[2]], t) });
    }
  }
  function rasterLine(line, dir, ox, oy) {
    const out = [];
    for (let i = 0; i + 1 < line.pts.length; i++) rasterSegment(line.pts[i], line.pts[i + 1], dir, ox, oy, out);
    if (line.pts.length > 2) {                                   // a curve: drop the corner pixel of every L (one pixel thick)
      for (let i = 1; i + 1 < out.length; i++) {
        const p = out[i - 1], n = out[i + 1];
        if (Math.abs(p.u - n.u) === 1 && Math.abs(p.v - n.v) === 1) { out.splice(i, 1); i--; }
      }
    }
    return out;
  }

  // fold any pixel whose four neighbours are all one other colour into that colour, until none is left
  function tidy(col, N) {
    for (let changed = true; changed;) {
      changed = false;
      for (let v = 1; v < N - 1; v++) for (let u = 1; u < N - 1; u++) {
        const i = v * N + u; if (!col[i]) continue;
        const n = [col[i - 1], col[i + 1], col[i - N], col[i + N]];
        if (n.some((c) => !c)) continue;
        if (n[0] !== col[i] && n.every((c) => c === n[0])) { col[i] = n[0]; changed = true; }
      }
    }
  }

  // look rule 1: no dots. A pixel with no pixel of its own colour among its eight neighbours takes the colour most of its four
  // neighbours have (a one-pixel line, straight or diagonal, is kept: its pixels touch)
  function undot(col, N) {
    for (let changed = true; changed;) {
      changed = false;
      for (let v = 1; v < N - 1; v++) for (let u = 1; u < N - 1; u++) {
        const i = v * N + u, c = col[i]; if (!c) continue;
        const ring = [i - 1, i + 1, i - N, i + N, i - N - 1, i - N + 1, i + N - 1, i + N + 1];
        if (ring.some((j) => col[j] === c)) continue;
        const votes = new Map(); for (const j of ring.slice(0, 4)) if (col[j]) votes.set(col[j], (votes.get(col[j]) || 0) + 1);
        if (!votes.size) continue;
        col[i] = [...votes.entries()].sort((a, b) => b[1] - a[1] || (a[0] < b[0] ? -1 : 1))[0][0]; changed = true;
      }
    }
  }

  /* no specks (new in this kit, only for a scene that asks with minPatch): every patch of one colour is at least minPatch
     pixels (8-connected, so a diagonal one-pixel line is one long patch). A smaller patch takes the colour it shares the
     most edge with (four-neighbour edges, then eight-neighbour, then the lower hex). Each merge removes a patch, so it ends. */
  function patches(col, N) {
    const id = new Int32Array(N * N).fill(-1), list = [];
    for (let s = 0; s < N * N; s++) {
      if (!col[s] || id[s] >= 0) continue;
      const k = list.length, px = [s], c = col[s]; id[s] = k;
      for (let q = 0; q < px.length; q++) {
        const i = px[q], u = i % N;
        for (const j of [i - N - 1, i - N, i - N + 1, i - 1, i + 1, i + N - 1, i + N, i + N + 1]) {
          if (j < 0 || j >= N * N || Math.abs((j % N) - u) > 1 || id[j] >= 0 || col[j] !== c) continue;
          id[j] = k; px.push(j);
        }
      }
      list.push({ c, px });
    }
    return list;
  }
  function unspeck(col, N, min) {
    for (let round = 0; round < 64; round++) {
      const small = patches(col, N).filter((p) => p.px.length < min);
      if (!small.length) return;
      let changed = false;
      for (const p of small) {
        const c = col[p.px[0]]; if (p.px.some((i) => col[i] !== c)) continue;      // already merged this round
        const four = new Map(), eight = new Map();
        for (const i of p.px) {
          const u = i % N;
          [i - 1, i + 1, i - N, i + N, i - N - 1, i - N + 1, i + N - 1, i + N + 1].forEach((j, n) => {
            if (j < 0 || j >= N * N || Math.abs((j % N) - u) > 1) return;
            const d = col[j]; if (!d || d === c || p.px.includes(j)) return;
            if (n < 4) four.set(d, (four.get(d) || 0) + 1);
            eight.set(d, (eight.get(d) || 0) + 1);
          });
        }
        if (!eight.size) continue;                                                    // a free-standing patch keeps its colour
        const to = [...eight.keys()].sort((a, b) => (four.get(b) || 0) - (four.get(a) || 0) || eight.get(b) - eight.get(a) || (a < b ? -1 : 1))[0];
        for (const i of p.px) col[i] = to;
        changed = true;
      }
      if (!changed) return;
    }
  }

  /* scene = { shapes, tone(hit) -> hex, lines: [{ shape, face, pts, paint(hit) -> { c, catch } | null }], N, ox, oy,
               fillArt?(box, dir) -> [{ u, v, c }] with .placed, minPatch? }
     -> { w, h, px, py, rgba, native, stats: { top, side, shapes } }   (shapes: how many whole shapes fillArt placed) */
  function render(scene, dir) {
    const N = scene.N || 96, ox = scene.ox || 48, oy = scene.oy || 66, a = dir * Math.PI / 4, k = stepOf(dir);
    const Dl = rot([0, COS, -k], -a), hits = new Array(N * N).fill(null), col = new Array(N * N).fill(null);
    const catchAt = new Array(N * N).fill(null);                // the gap colour under a pixel of catch seen through a gap
    for (let v = 0; v < N; v++) for (let u = 0; u < N; u++) {
      const U = (u + 0.5 + EPS - ox) / PPM, V = (v + 0.5 + EPS - oy) / PPM;
      const h = cast(scene.shapes, rot([U, -5, (-V + 5 * k) / COS], -a), Dl);
      if (!h) continue;
      h.nw = rot(h.n, a); h.D = Dl; hits[v * N + u] = h; col[v * N + u] = scene.tone(h);
    }
    // contents drawn as flat shapes on the picture (fish, lobsters): the scene's fillArt gets the box round every pixel where
    // the ray meets the contents' top and paints shapes there, so a fish or a lobster keeps its drawn size at every facing
    // (the true view would squash it to a one or two pixel stripe); the rim and the walls in front still hide what they hide
    let shapes = 0;
    if (scene.fillArt) {
      let x0 = N, y0 = N, x1 = -1, y1 = -1;
      for (let i = 0; i < N * N; i++) if (hits[i] && hits[i].face === 'fill') { const u = i % N, v = (i / N) | 0; x0 = Math.min(x0, u); x1 = Math.max(x1, u); y0 = Math.min(y0, v); y1 = Math.max(y1, v); }
      const isFill = (u, v) => u >= 0 && v >= 0 && u < N && v < N && !!hits[v * N + u] && hits[v * N + u].face === 'fill';
      const art = x1 >= 0 ? scene.fillArt({ x0, y0, x1, y1, w: x1 - x0 + 1, h: y1 - y0 + 1, isFill }, dir) : [];
      for (const p of art) { const i = p.v * N + p.u; if (isFill(p.u, p.v)) col[i] = p.c; }
      shapes = art.placed || 0;
    }
    const edge = (i) => [i - 1, i + 1, i - N, i + N].some((j) => !hits[j]);
    for (const line of scene.lines) {
      for (const p of rasterLine(line, dir, ox, oy)) {
        if (p.u < 1 || p.v < 1 || p.u >= N - 1 || p.v >= N - 1) continue;
        const i = p.v * N + p.u, h = hits[i];
        if (!h || h.shape !== line.shape || (line.face && h.face !== line.face) || edge(i)) continue;
        if (Math.hypot(h.P[0] - p.Q[0], h.P[1] - p.Q[1], h.P[2] - p.Q[2]) > (line.tol || 0.06)) continue;
        const r = line.paint(h); if (!r) continue;
        col[i] = r.c; catchAt[i] = r.gap || null;
      }
    }
    // catch seen through a gap is a run of two pixels or more: a lone one goes back to the gap
    for (let i = 0; i < N * N; i++) if (catchAt[i] && ![i - 1, i + 1, i - N, i + N].some((j) => catchAt[j])) { col[i] = catchAt[i]; catchAt[i] = null; }
    // tidy and undot until neither changes anything (for a box one round settles it, as in the deck catch kit)
    for (let round = 0; round < 8; round++) { const before = col.join(); tidy(col, N); undot(col, N); if (col.join() === before) break; }
    if (scene.minPatch) unspeck(col, N, scene.minPatch);
    let x0 = N, y0 = N, x1 = -1, y1 = -1, top = 0, side = 0;
    for (let v = 0; v < N; v++) for (let u = 0; u < N; u++) {
      const i = v * N + u; if (!col[i]) continue;
      if (u < x0) x0 = u; if (u > x1) x1 = u; if (v < y0) y0 = v; if (v > y1) y1 = v;
      if (hits[i].nw[2] > 0.5 || hits[i].viaTop) top++; else side++;   // an open tub's inside is seen through its top
    }
    if (x0 < 1 || y0 < 1 || x1 > N - 2 || y1 > N - 2) throw new Error('solid at dir ' + dir + ' does not fit its buffer');
    const w = x1 - x0 + 1, h = y1 - y0 + 1, rgba = new Uint8Array(w * h * 4);
    for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) {
      const c = col[(y + y0) * N + x + x0]; if (!c) continue;
      const [r, g, b] = hexRgb(c), o = (y * w + x) * 4; rgba[o] = r; rgba[o + 1] = g; rgba[o + 2] = b; rgba[o + 3] = 255;
    }
    return { w, h, px: ox - x0, py: oy - y0, rgba, native: { w: N, h: N, px: ox, py: oy, cropX: x0, cropY: y0 }, stats: { top, side, shapes } };
  }

  root.DeckSolid = { PPM, SIN, COS, stepOf, rot, project, planarStep, render };
})(typeof globalThis !== 'undefined' ? globalThis : this);
