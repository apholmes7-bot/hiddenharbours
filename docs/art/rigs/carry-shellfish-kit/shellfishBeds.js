/* SHELLFISH BEDS: a mussel bed and an oyster bed on bare rock at low water, for the island's south-west ledge (the West
   Ledges reef bench, coast.stp_west_ledges, which bares at a spring low). Each comes full, part picked and bare, in three
   variants per state, as square pieces of ground that sit side by side in any order. Day only: no light.

   THE PIECE. 64 x 40 px: 2.00 m across and 1.94 m deep on the ground (40 px / (32 px/m x sin 40)), seen in the 3/4 view at 40
   degrees, north up. A bed does not turn: it is a patch of ground, so it is drawn once, square to the grid, and laid on the
   grid in steps of 64 px east and 40 px north. The pivot is the middle of its near (south) edge. The piece paints only the
   shellfish, their crevices and the shell litter; where the rock is bare it is transparent, so the bed lies on whatever
   rock the terrain draws there (the contact sheet shows it on wet red sandstone, the island's ledge rock).

   HOW IT IS BUILT. The piece is a grid of 32 x 20 cells of 2 x 2 px, every other column shifted one pixel down (a column
   bond, so clumps do not line up in rows). Every cell is ONE flat tone, so every mark is a patch of four pixels or more:
   no dot and no speck, by construction, even where two pieces of different states meet. A cell is covered when a noise
   value passes the state's threshold; the noise is the same for full, part and bare (so part picked is full with clumps
   taken out, and bare is part with nearly all of it gone). A covered cell takes the lit tone where the cell above is bare
   rock (the clump's top), else the near-side tone where the cell below is bare (its near side), else the mid tone; inside a
   clump some cells are a shell's lit back (the lit tone) or a crevice (the near-side tone). Three tones per bed. A bare
   cell may carry litter, a whole cell of one tone: empty valves, byssus, dead shell. The bottom cell of every odd column
   lies across the seam to the piece below; each of its halves takes the tone of the cell it lies against in its own piece
   (and is left bare if that cell is bare), so even that cell never leaves a patch of two.

   WHY ANY TWO PIECES MEET. The noise is the sum of an edge noise, which repeats exactly every piece (so a piece's left edge
   continues its right edge, and its top its bottom), and a variant noise, blended in from the cells that touch the edge
   (pure edge noise) to the middle (pure variant noise) over 8 px. Every mark depends only on its own cell and the cells
   touching it, and every cell touching an edge is pure edge noise, so the cells across a seam are always what this piece
   assumes they are: two pieces of the same state, any variants, any side, meet with no seam. The middles differ, so a
   row or a field of pieces does not show a repeat; only the outermost two pixels are the same in every piece. Two pieces
   of different states meet with the denser one stopping at the seam (a picked edge): no seam pixels, but a straight
   change of density.

   Exposes globalThis.ShellfishBeds = { W, H, PX, PY, KINDS, STATES, VARIANTS, PAL, groundMetres,
     render(kind, state, variant) -> { w, h, px, py, rgba, native, cover },
     renderLayout(kind, rows) -> { w, h, rgba }   rows = [[{ state, variant }, ...], ...] laid on the grid, north row first. */
(function (root) {
  'use strict';
  const W = 64, H = 40, BW = 32, BH = 20, PX = 32, PY = 40, RAMP_PX = 8;
  const SIN = Math.sin(40 * Math.PI / 180), groundMetres = [W / 32, +(H / (32 * SIN)).toFixed(4)];
  const KINDS = ['mussel', 'oyster'], STATES = ['full', 'part', 'bare'], VARIANTS = ['a', 'b', 'c'];

  const PAL = {
    // blue mussel (shellfishRig.js mussel tones): mid, lit top, near side (dp and glint are kept for the record, unused:
    // the bed is drawn in three tones)
    mussel: { mid: '#293747', hi: '#3d5064', sh: '#1b2430', dp: '#10151a', glint: '#53687c',
      litter: ['#7c8fa0', '#4a3d2c'] },                                      // empty valves (pearly inside), byssus
    // American oyster: grey-brown rough shell, the lit ruffled edge pale (three tones used: mid, hi, sh)
    oyster: { mid: '#827a69', hi: '#a89f8a', sh: '#5d574b', dp: '#3e3a32', glint: '#c9c1ac',
      litter: ['#bdb39c', '#958c78'] },                                      // dead shell, old shell
  };
  // per kind: noise lattice per piece (octaves), thresholds per state, how often an inner clump cell shows a lit back or a crevice,
  // litter per state
  const KIND = {
    mussel: { octaves: [[6, 0.7], [12, 0.3]], T: { full: 0.42, part: 0.53, bare: 0.64 }, glint: 0.08, crevice: 0.10,
      litter: { full: 0, part: 0.015, bare: 0.035 }, seed: 11 },
    oyster: { octaves: [[5, 0.7], [10, 0.3]], T: { full: 0.43, part: 0.54, bare: 0.645 }, glint: 0.20, crevice: 0.12,
      litter: { full: 0, part: 0.02, bare: 0.045 }, seed: 23 },
  };

  const hash = (a, b, c) => {
    let n = (Math.imul(a | 0, 73856093) ^ Math.imul(b | 0, 19349663) ^ Math.imul(c | 0, 83492791)) >>> 0;
    n = Math.imul(n ^ (n >>> 13), 1274126177) >>> 0; n = (n ^ (n >>> 16)) >>> 0;
    return n / 4294967296;
  };
  const mod = (a, m) => ((a % m) + m) % m;
  const smooth = (t) => t * t * (3 - 2 * t);
  // value noise on a lattice of `cells` per piece in both directions (square on the ground), repeating every piece
  function lattice(fx, fy, cells, seed) {
    const gx = fx / BW * cells, gy = fy / BH * cells, ix = Math.floor(gx), iy = Math.floor(gy), tx = smooth(gx - ix), ty = smooth(gy - iy);
    const v = (i, j) => hash(mod(i, cells), mod(j, cells), seed);
    const a = v(ix, iy) + (v(ix + 1, iy) - v(ix, iy)) * tx, b = v(ix, iy + 1) + (v(ix + 1, iy + 1) - v(ix, iy + 1)) * tx;
    return a + (b - a) * ty;
  }
  const noise = (k, fx, fy, seed) => KIND[k].octaves.reduce((s, [cells, amp], o) => s + amp * lattice(fx, fy, cells, seed * 31 + o), 0);

  // cell (bx, by) of one piece: its centre in px (odd columns sit one pixel lower), its blend weight, its noise
  const centre = (bx, by) => [2 * bx + 1, 2 * by + 1 + (bx & 1)];
  function cellOf(k, piece, bx, by) {
    const [cx, cy] = centre(bx, by), d = Math.min(cx, W - cx, cy, H - cy);
    const w = Math.max(0, Math.min(1, (d - 1) / RAMP_PX));
    const fx = bx, fy = by + (bx & 1) * 0.5;
    const vs = KIND[k].seed * 101 + 7 + VARIANTS.indexOf(piece.variant) * 13;
    const n = noise(k, fx, fy, KIND[k].seed) * (1 - w) + (w > 0 ? noise(k, fx, fy, vs) * w : 0);
    return { n, w, seed: w > 0 ? vs : KIND[k].seed, straddle: (bx & 1) === 1 && by === BH - 1 };
  }

  // the layout's cells: a global grid; a cell belongs to the piece its centre falls in. The bottom cell of every odd column
  // straddles the seam to the piece below (its top run is this piece's last row, its bottom run the next piece's first):
  // it is pure edge noise in both pieces, so either owner gives it the same value, and each half is still a run of two.
  // The layout wraps round at its own borders, so one piece drawn alone tiles with itself.
  function renderLayout(k, rows) {
    const R = rows.length, C = rows[0].length, GW = BW * C, GH = BH * R, PW = W * C, PH = H * R;
    const cov = new Uint8Array(GW * GH), info = new Array(GW * GH);
    for (let gy = 0; gy < GH; gy++) for (let gx = 0; gx < GW; gx++) {
      const cx = 2 * gx + 1, cy = mod(2 * gy + 1 + (gx & 1), PH), pc = Math.floor(cx / W), pr = Math.floor(cy / H), piece = rows[pr][pc];
      const bx = gx - pc * BW, by = mod(Math.floor((cy - (gx & 1) - pr * H) / 2), BH);   // the cell in its owner's own grid
      const c = cellOf(k, piece, bx, by);
      c.state = piece.state; c.bx = bx; c.by = by; info[gy * GW + gx] = c;
      cov[gy * GW + gx] = c.n > KIND[k].T[piece.state] ? 1 : 0;
    }
    const at = (gx, gy) => cov[mod(gy, GH) * GW + mod(gx, GW)];
    // the two cells beside a cell in a column bond: an even column meets the odd cells gy-1 and gy, an odd column the even
    // cells gy and gy+1, on each side
    const beside = (gx, gy, dx) => ((gx & 1) ? [[gx + dx, gy], [gx + dx, gy + 1]] : [[gx + dx, gy - 1], [gx + dx, gy]]);
    const P = PAL[k], K = KIND[k], rgba = new Uint8Array(PW * PH * 4);
    const put = (x, y, hex) => { const o = (mod(y, PH) * PW + mod(x, PW)) * 4; rgba[o] = parseInt(hex.slice(1, 3), 16); rgba[o + 1] = parseInt(hex.slice(3, 5), 16); rgba[o + 2] = parseInt(hex.slice(5, 7), 16); rgba[o + 3] = 255; };
    // a covered cell's one tone: the lit top where the cell above is bare rock, else the near side where the cell below is
    // bare, else mid; inside a clump some cells are a shell's lit back (hi) or a crevice (sh). Three tones, a whole cell each.
    const toneAt = (gx, gy) => {
      if (!at(gx, gy)) return null;
      if (!at(gx, gy - 1)) return P.hi;
      if (!at(gx, gy + 1)) return P.sh;
      const c = info[mod(gy, GH) * GW + mod(gx, GW)];
      if (!c.straddle && [...beside(gx, gy, -1), ...beside(gx, gy, 1)].every(([x, y]) => at(x, y))) {
        const r = hash(c.bx, c.by, c.seed * 7 + 1);
        if (r < K.glint) return P.hi; if (r < K.glint + K.crevice) return P.sh;
      }
      return P.mid;
    };
    for (let gy = 0; gy < GH; gy++) for (let gx = 0; gx < GW; gx++) {
      const c = info[gy * GW + gx], x0 = 2 * gx, y0 = 2 * gy + (gx & 1);
      if (at(gx, gy)) {
        if (c.straddle) {
          // the seam cell: each half joins the cell it lies against in its own piece and takes that cell's tone, so neither
          // half is ever a patch of two on its own, whatever piece is drawn beside it
          const up = toneAt(gx, gy - 1), down = toneAt(gx, gy + 1);
          if (up) { put(x0, y0, up); put(x0 + 1, y0, up); }
          if (down) { put(x0, y0 + 1, down); put(x0 + 1, y0 + 1, down); }
        } else {
          const t = toneAt(gx, gy);
          put(x0, y0, t); put(x0 + 1, y0, t); put(x0, y0 + 1, t); put(x0 + 1, y0 + 1, t);
        }
      } else if (!c.straddle) {
        // litter on bare rock: an empty valve or dead shell, a whole cell (four pixels) of one tone
        const r = hash(c.bx, c.by, c.seed * 7 + 2);
        if (r < K.litter[c.state]) { const hex = P.litter[hash(c.by, c.bx, c.seed * 7 + 3) < 0.5 ? 0 : 1]; put(x0, y0, hex); put(x0 + 1, y0, hex); put(x0, y0 + 1, hex); put(x0 + 1, y0 + 1, hex); }
      }
    }
    return { w: PW, h: PH, rgba };
  }
  function render(k, state, variant) {
    if (KINDS.indexOf(k) < 0 || STATES.indexOf(state) < 0 || VARIANTS.indexOf(variant) < 0) throw new Error('no bed ' + k + ' ' + state + ' ' + variant);
    const r = renderLayout(k, [[{ state, variant }]]);
    let cover = 0; for (let i = 0; i < W * H; i++) if (r.rgba[i * 4 + 3]) cover++;
    return { w: W, h: H, px: PX, py: PY, rgba: r.rgba, native: { w: W, h: H, px: PX, py: PY, cropX: 0, cropY: 0 }, cover: cover / (W * H) };
  }

  root.ShellfishBeds = { W, H, PX, PY, KINDS, STATES, VARIANTS, PAL, groundMetres, render, renderLayout };
})(typeof globalThis !== 'undefined' ? globalThis : this);
