/* SHELLFISH BEDS: a mussel bed and an oyster bed on bare rock at low water, for the island's south-west ledge (the West
   Ledges reef bench, coast.stp_west_ledges, which bares at a spring low). Each comes full, part picked and bare, in three
   variants per state, as pieces of ground that stand alone or sit side by side in any order. Day only: no light.

   THE PIECE. 64 x 40 px: 2.00 m across and 1.94 m deep on the ground (40 px / (32 px/m x sin 40)), seen in the 3/4 view at 40
   degrees, north up. A bed does not turn: it is a patch of ground, so it is drawn once, square to the grid, and laid on the
   grid in steps of 64 px east and 40 px north. The pivot is the middle of its near (south) edge. The piece paints only the
   bed; where the rock is bare it is transparent, so the bed lies on whatever rock the terrain draws there.

   A PATCH THAT STANDS ALONE. A bed is often placed by itself, so every piece is a ragged patch, not a block: its edge is
   uneven, it thins out toward the piece's edge (an edge falloff on the cover threshold), closed gaps of bare rock show
   through inside it (full keeps two at least, part one), no straight run of its outline is longer than 6 px (3 px where it
   touches the piece's top or bottom, so two pieces one above the other never make one over 6), there is no line one cell
   thick, and the 3 x 3 px corners are always bare. The colours lean to the ledge it lies on: a mussel bed is slate shell and
   dark weed-brown byssus, an oyster bed pale shell on dark rock.

   HOW IT IS BUILT. The piece is a grid of 32 x 20 cells of 2 x 2 px, every other column shifted one pixel down (a column
   bond, so clumps do not line up in rows and no top edge runs more than 2 px straight). Every cell is ONE flat tone, so
   every mark is a patch of four pixels or more: no dot and no speck, by construction. A cell is covered when a noise value
   passes the state's threshold plus the edge falloff; the noise is the same for full and part (so part picked is full with
   clumps taken out). The piece is then cleaned up on its own (pieceCover): one-cell holes filled, lines one cell thick
   taken off, small clumps dropped (full under 6 cells, part under 10), each long straight run broken by a cell added
   against its middle (full; bare adds scuff) or taken out of it (part, so part stays inside full), and a closed gap opened
   where too few are left. A covered cell is the near-side tone where the cell below is bare (one step darker than the mass,
   so it reads as the clump's near side and not as an outline), else the mass tone (a mussel bed: slate shell or weed-brown
   byssus by a second noise; an oyster bed: dark rock between the shells). The light tone (a mussel's lit back; an oyster's
   pale shell) is only ever laid as whole groups of 2 x 2 cells, so every light patch holds a 3 x 3 px square: no lone
   light cell. The bottom cell of every odd column lies across the seam to the piece below; each of its halves takes the
   tone of the cell it lies against in its own piece (and is left bare if that cell is bare), so even that cell never
   leaves a patch of two.

   BARE. A picked-out bed is a few larger scuffed patches where the bed was (a byssus or shell-scar stain on the rock), with
   broken shell clumps on some of them: the densest cores of the bed, each clump 2 x 2 cells or more (slate with lit backs
   for mussels, pale shell for oysters). Nothing is scattered: a scuff patch under 12 cells is dropped, and a shell cell in
   no clump of 2 x 2 cells is scuff. A bare bed's falloff keeps it off the piece's edge.

   WHY ANY TWO PIECES MEET. The noise is the sum of an edge noise, which repeats exactly every piece (so a piece's left edge
   continues its right edge, and its top its bottom), and a variant noise, blended in from the cells that touch the edge
   (pure edge noise) to the middle (pure variant noise) over 8 px. The falloff, the bare corners and the breaks in a long
   edge run depend only on a cell's place in its piece and on the edge noise, so they are the same in every piece of a
   state. In a field every cell takes its cover from its own piece cleaned up alone, and the only cells read across a seam
   are the seam cell and, for the near side, the cover of the cell below before the clean-up; both are pure edge noise and
   never changed, so they are what this piece assumes they are: two pieces of the same state, any variants, any side, put
   together are exactly what the field drawing makes. Where they meet both thin out, so a seam is a ragged lane of bare
   rock with clumps running across it, never a straight line. The middles differ, so a row of pieces shows no repeat. Two
   pieces of different states meet with no dots and no specks.

   Exposes globalThis.ShellfishBeds = { W, H, PX, PY, KINDS, STATES, VARIANTS, PAL, LIGHT, groundMetres,
     render(kind, state, variant) -> { w, h, px, py, rgba, native, cover },
     renderLayout(kind, rows) -> { w, h, rgba }   rows = [[{ state, variant }, ...], ...] laid on the grid, north row first. */
(function (root) {
  'use strict';
  const W = 64, H = 40, BW = 32, BH = 20, PX = 32, PY = 40, RAMP_PX = 8;
  const SIN = Math.sin(40 * Math.PI / 180), groundMetres = [W / 32, +(H / (32 * SIN)).toFixed(4)];
  const KINDS = ['mussel', 'oyster'], STATES = ['full', 'part', 'bare'], VARIANTS = ['a', 'b', 'c'];

  /* the tones, toward the ledge rock (the terrain's ledge is red-brown, #8a4f36 lit to #4d3228 in its joints):
       near   the near (south) side of a clump, one step darker than the mass
       mass   mussel: weed-brown byssus between the shells; oyster: the dark rock between the shells
       shell  mussel: slate shell (mid); oyster: pale shell (light, laid in 2 x 2 cell groups only)
       light  mussel: a lit back of slate shell (laid in 2 x 2 cell groups only)
       scuff  bare: the stain where the bed was scraped off the rock (litter, not shellfish) */
  const PAL = {
    mussel: { near: '#382d23', mass: '#4a3a2b', shell: '#465058', light: '#6b767d', scuff: '#674a3a', litter: ['#674a3a'] },
    oyster: { near: '#392d25', mass: '#4a3a30', shell: '#b2a78f', light: '#b2a78f', scuff: '#614b3c', litter: ['#614b3c'] },
  };
  const LIGHT = { mussel: [PAL.mussel.light], oyster: [PAL.oyster.shell] };   // the tones only ever laid in 2 x 2 cell groups
  /* per kind: noise lattice per piece (octaves); per state the cover threshold, the edge falloff (raise at the edge cells,
     over how many px) and how often a 2 x 2 cell group turns light; for bare the scuff threshold and the smallest patch */
  const KIND = {
    mussel: { octaves: [[6, 0.7], [12, 0.3]], seed: 11, slate: 0.5, rough: 0.12,
      full: { T: 0.37, fall: 0.22, fallPx: 8, group: 0.035 }, part: { T: 0.47, fall: 0.22, fallPx: 8, group: 0.035 },
      bare: { T: 0.62, fall: 0.45, fallPx: 12, group: 0.5, scuff: 0.47, minScuff: 12 } },
    oyster: { octaves: [[5, 0.7], [10, 0.3]], seed: 23, slate: 0, rough: 0.12,
      full: { T: 0.38, fall: 0.22, fallPx: 8, group: 0.06 }, part: { T: 0.48, fall: 0.22, fallPx: 8, group: 0.06 },
      bare: { T: 0.63, fall: 0.45, fallPx: 12, group: 0.5, scuff: 0.49, minScuff: 12 } },
  };
  const MIN_CLUMP = { full: 6, part: 10 };              // the smallest clump kept, in cells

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

  // cell (bx, by) of one piece: its centre in px (odd columns sit one pixel lower), its distance to the piece's edge, its
  // blend weight, its noise and its second noise (mussel: slate or byssus)
  const centre = (bx, by) => [2 * bx + 1, 2 * by + 1 + (bx & 1)];
  const isStraddle = (bx, by) => (bx & 1) === 1 && by === BH - 1;
  function cellOf(k, variant, bx, by) {
    const [cx, cy] = centre(bx, by), d = Math.min(cx, W - cx, cy, H - cy);
    const w = Math.max(0, Math.min(1, (d - 1) / RAMP_PX));
    const fx = bx, fy = by + (bx & 1) * 0.5, K = KIND[k];
    const vs = K.seed * 101 + 7 + VARIANTS.indexOf(variant) * 13;
    const blend = (s0, s1) => noise(k, fx, fy, s0) * (1 - w) + (w > 0 ? noise(k, fx, fy, s1) * w : 0);
    // a little roughness per cell (the same blend), so a clump's side never runs straight for long
    const rough = K.rough * ((hash(bx, by, K.seed * 3 + 9) - 0.5) * (1 - w) + (hash(bx, by, vs * 3 + 9) - 0.5) * w);
    return { n: blend(K.seed, vs) + rough, n2: blend(K.seed + 5, vs + 5), d, vs };
  }
  // the edge falloff: how much the cover threshold rises at distance d px from the piece's edge
  const falloff = (P, d) => P.fall * Math.pow(Math.max(0, 1 - (d - 1) / P.fallPx), 1.5);
  const covers = (k, st, c) => c.n > KIND[k][st].T + falloff(KIND[k][st], c.d);

  /* the cells forced bare in every piece of a state: the cells on the 3 x 3 px corners, and along each edge every cell that
     would make a run of the outline longer than 6 px (three cells). These read only edge cells, which are pure edge noise
     and the same in every piece, so the forcing is too. */
  const FORCED = {};
  function forcedBare(k, st) {
    const key = k + ':' + st; if (FORCED[key]) return FORCED[key];
    const out = new Set(), K2 = (bx, by) => bx + ',' + by;
    for (let bx = 0; bx < BW; bx++) for (let by = 0; by < BH; by++) {
      const x0 = 2 * bx, y0 = 2 * by + (bx & 1);
      const inCorner = [[x0, y0], [x0 + 1, y0], [x0, y0 + 1], [x0 + 1, y0 + 1]].some(([x, y]) => { const yy = mod(y, H); return (x < 3 || x > W - 4) && (yy < 3 || yy > H - 4); });
      if (inCorner) out.add(K2(bx, by));
    }
    const cov = (bx, by) => !out.has(K2(bx, by)) && covers(k, st, cellOf(k, 'a', bx, by));
    // walk an edge's cells round (it continues into the next piece) and break every run of covered cells at three
    const breakRuns = (cellsOf) => {
      const seq = cellsOf.map(([bx, by]) => cov(bx, by)), n = seq.length;
      let start = seq.indexOf(false); if (start < 0) { out.add(K2(...cellsOf[0])); start = 0; }
      for (let s = 1, run = 0; s <= n; s++) {
        const i = (start + s) % n; if (!cov(...cellsOf[i])) { run = 0; continue; }
        if (++run > 3) { out.add(K2(...cellsOf[i])); run = 0; }
      }
    };
    const cols = [...Array(BW).keys()], rows = [...Array(BH).keys()];
    breakRuns(cols.map((bx) => (bx & 1 ? [bx, BH - 1] : [bx, 0])));        // the top edge: an odd column shows its straddle's lower half
    breakRuns(cols.map((bx) => [bx, BH - 1]));                             // the bottom edge
    breakRuns(rows.map((by) => [0, by]));                                  // the left edge
    breakRuns(rows.map((by) => [BW - 1, by]));                             // the right edge
    return (FORCED[key] = out);
  }

  /* ONE PIECE'S COVER, worked out on the piece alone (its own 32 x 20 cells, rock all round it), so it is the same alone and
     in a field: { raw, cov, scuff } per cell (index by * 32 + bx).
       raw    covered by the noise, the falloff and the forced bare cells; pure edge noise on the edge cells
       cov    the shellfish after the clean-up; part is never more than full and bare's shell never more than part (the
              state swaps in place)
       scuff  bare only: the scuff patches
     The clean-up: a one-cell hole inside a clump is filled (a gap of rock is two cells or more); a cell with no cell above
     or below it, or none beside it, is taken off (no line one cell thick); a clump under MIN_CLUMP cells (bare: a scuff
     patch with its shell under minScuff cells) is dropped, so nothing is scattered; where the outline runs straight for
     more than 6 px (3 px where it touches the piece's top or bottom), full and bare add a cell against the middle of it
     (a shell or a scuff standing out; it was bare rock along the whole run, so it never starts another long run) and part
     takes a cell out of it (a picked notch, so part stays inside full); and where full has fewer than two closed gaps, or
     part fewer than one, a gap is opened. A seam cell (the straddle) is never changed, and no cell is added on the piece's
     edge or on a corner. */
  const COVER = new Map();
  function pieceCover(k, st, variant) {
    const key = k + ':' + st + ':' + variant; if (COVER.has(key)) return COVER.get(key);
    const K = KIND[k], forced = forcedBare(k, st), NC = BW * BH, L = (bx, by) => by * BW + bx;
    const raw = new Uint8Array(NC), scuff = new Uint8Array(NC);
    for (let by = 0; by < BH; by++) for (let bx = 0; bx < BW; bx++) {
      const c = cellOf(k, variant, bx, by), f = forced.has(bx + ',' + by);
      raw[L(bx, by)] = !f && covers(k, st, c) ? 1 : 0;
      if (st === 'bare') scuff[L(bx, by)] = !f && c.n > K.bare.scuff + falloff(K.bare, c.d) ? 1 : 0;
    }
    const cov = raw.slice(), within = (bx, by) => bx >= 0 && by >= 0 && bx < BW && by < BH;
    const inner = (bx, by) => bx >= 1 && by >= 1 && bx <= BW - 2 && by <= BH - 2 && !isStraddle(bx, by);
    // the cells whose pixels touch a cell's (8-connected) inside the piece: above, below, and two in each column beside it
    const touching = (bx, by) => {
      const s = bx & 1 ? [0, 1] : [-1, 0];
      return [[bx, by - 1], [bx, by + 1], [bx - 1, by + s[0]], [bx - 1, by + s[1]], [bx + 1, by + s[0]], [bx + 1, by + s[1]]]
        .filter(([x, y]) => within(x, y) && !isStraddle(x, y));
    };
    const on = (i) => cov[i] || scuff[i];
    for (let by = 1; by < BH - 1; by++) for (let bx = 1; bx < BW - 1; bx++) {
      const i = L(bx, by); if (on(i) || !inner(bx, by)) continue;
      const t = touching(bx, by); if (t.length === 6 && t.every(([x, y]) => raw[L(x, y)])) cov[i] = 1;
    }
    const under = st === 'part' ? pieceCover(k, 'full', variant).cov : st === 'bare' ? pieceCover(k, 'part', variant).cov : null;
    if (under) for (let i = 0; i < NC; i++) cov[i] &= under[i];
    const dropSmall = () => {
      const seen = new Uint8Array(NC), min = st === 'bare' ? K.bare.minScuff : MIN_CLUMP[st]; let changed = false;
      for (let s = 0; s < NC; s++) {
        const sx = s % BW, sy = (s / BW) | 0; if (seen[s] || !on(s) || isStraddle(sx, sy)) continue;
        const list = [s]; seen[s] = 1;
        for (let q = 0; q < list.length; q++) for (const [x, y] of touching(list[q] % BW, (list[q] / BW) | 0)) {
          const j = L(x, y); if (!seen[j] && on(j)) { seen[j] = 1; list.push(j); }
        }
        if (list.length < min) for (const j of list) { cov[j] = 0; scuff[j] = 0; changed = true; }
      }
      return changed;
    };
    // no line one cell thick: a cell stays only with a cell above or below it and one beside it in the piece (a cell added
    // to break a straight run is left alone)
    const added = new Uint8Array(NC);
    const thin = () => {
      let changed = false;
      for (let pass = 0; pass < 6; pass++) {
        let any = false;
        for (let by = 0; by < BH; by++) for (let bx = 0; bx < BW; bx++) {
          const i = L(bx, by); if (!on(i) || isStraddle(bx, by) || added[i]) continue;
          const t = touching(bx, by), upDown = t.some(([x, y]) => x === bx && on(L(x, y))), side = t.some(([x, y]) => x !== bx && on(L(x, y)));
          if (!upDown || !side) { cov[i] = 0; scuff[i] = 0; any = changed = true; }
        }
        if (!any) break;
      }
      return changed;
    };
    thin(); dropSmall();
    // the piece's pixels: is (x, y) drawn? (a seam cell's half shows where the cell it lies against does)
    const drawn = (x, y) => {
      if (x < 0 || y < 0 || x >= W || y >= H) return false;
      const bx = x >> 1, odd = bx & 1, yy = y - odd;
      if (yy < 0) return !!(on(L(bx, BH - 1)) && on(L(bx, 0)));
      const by = yy >> 1;
      if (odd && by === BH - 1) return !!(on(L(bx, BH - 1)) && on(L(bx, BH - 2)));
      return !!on(L(bx, by));
    };
    // a cell with a pixel in one of the four 3 x 3 px corner blocks (kept rock, so a piece never shows a filled corner)
    const nearCorner = (bx, by) => {
      const x0 = 2 * bx, y0 = 2 * by + (bx & 1);
      return (x0 <= 2 || x0 + 1 >= W - 3) && (y0 <= 2 || y0 + 1 >= H - 3);
    };
    const cellUnder = (x, y) => { const bx = x >> 1, yy = y - (bx & 1); return yy < 0 ? -1 : [bx, yy >> 1]; };
    // one straight run along the outline mended (over 6 px; over 3 px where it touches the piece's top or bottom, so the
    // runs of two pieces one above the other never meet in one over 6); false when none is left that can be mended
    const mendRun = (vertical, dx, dy, a, b, run) => {
      for (const mode of st === 'part' ? ['cut'] : ['add', 'cut']) for (let t = 0; t < run; t++) {   // the middle first, then outward
        const m = b - 1 - (run >> 1) + (t & 1 ? (t + 1) >> 1 : -(t >> 1));
        if (m < b - run || m > b - 1) continue;
        const px = vertical ? a : m, py = vertical ? m : a;
        const cu = mode === 'cut' ? cellUnder(px, py) : cellUnder(px + dx, py + dy);
        if (cu === -1 || !within(cu[0], cu[1]) || !inner(cu[0], cu[1])) continue;
        const i = L(cu[0], cu[1]);
        if (mode === 'cut') { if (!on(i)) continue; cov[i] = 0; scuff[i] = 0; } else { if (on(i) || nearCorner(cu[0], cu[1])) continue; if (st === 'bare') scuff[i] = 1; else cov[i] = 1; added[i] = 1; }
        return true;
      }
      return false;
    };
    const mendOne = () => {
      for (const [dx, dy] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) {
        const vertical = dx !== 0, A = vertical ? W : H, Bn = vertical ? H : W;
        for (let a = 0; a < A; a++) for (let b = 0, run = 0; b <= Bn; b++) {
          const x = vertical ? a : b, y = vertical ? b : a;
          if (b < Bn && drawn(x, y) && !drawn(x + dx, y + dy)) { run++; continue; }
          const limit = vertical && (b - run === 0 || b === Bn) ? 3 : 6;
          if (run > limit && mendRun(vertical, dx, dy, a, b, run)) return true;
          run = 0;
        }
      }
      return false;
    };
    for (let guard = 0; guard < 400; guard++) { const m = mendOne(), t = thin(), d = dropSmall(); if (!m && !t && !d) break; }
    // bare: the shell left is broken clumps of 2 x 2 cells or more; a shell cell in no such clump is scuff (the outline
    // does not change)
    if (st === 'bare') {
      const grp = new Uint8Array(NC);
      for (let by = 0; by < BH - 1; by++) for (let bx = 0; bx < BW - 1; bx++) {
        const cs = [[bx, by], [bx + 1, by], [bx, by + 1], [bx + 1, by + 1]];
        if (cs.every(([x, y]) => cov[L(x, y)] && !isStraddle(x, y))) for (const [x, y] of cs) grp[L(x, y)] = 1;
      }
      for (let i = 0; i < NC; i++) if (cov[i] && !grp[i] && !isStraddle(i % BW, (i / BW) | 0)) { cov[i] = 0; scuff[i] = 1; }
    }
    // gaps of bare rock inside the outline: full keeps two closed gaps at least, part one. Where the noise left too few, a
    // gap two cells tall (2 x 4 px) is opened where both cells and every cell round them are shellfish, or failing that one
    // cell (2 x 2 px) closed in on all six sides; the candidate is picked by the piece's hash, so the bake is the same
    const holeCount = () => {
      const seen = new Uint8Array(W * H); let n = 0;
      for (let s = 0; s < W * H; s++) {
        if (seen[s] || drawn(s % W, (s / W) | 0)) continue;
        const q = [s]; seen[s] = 1; let border = false;
        for (let j = 0; j < q.length; j++) {
          const x = q[j] % W, y = (q[j] / W) | 0; if (x === 0 || y === 0 || x === W - 1 || y === H - 1) border = true;
          for (const [ax, ay] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) {
            const X = x + ax, Y = y + ay; if (X < 0 || Y < 0 || X >= W || Y >= H) continue;
            const o = Y * W + X; if (!seen[o] && !drawn(X, Y)) { seen[o] = 1; q.push(o); }
          }
        }
        if (!border && q.length >= 4) n++;
      }
      return n;
    };
    const want = st === 'full' ? 2 : st === 'part' ? 1 : 0, vs = cellOf(k, variant, 0, 0).vs;
    const closedIn = (cells) => {
      if (!cells.every(([x, y]) => inner(x, y) && cov[L(x, y)] && touching(x, y).length === 6)) return false;
      const mine = new Set(cells.map(([x, y]) => x + ',' + y));
      for (const [x, y] of cells) for (const [tx, ty] of touching(x, y)) if (!mine.has(tx + ',' + ty) && (!inner(tx, ty) || !cov[L(tx, ty)])) return false;
      return true;
    };
    for (let tries = 0; tries < 6 && holeCount() < want; tries++) {
      let best = null;
      for (const size of [2, 1]) {
        for (let by = 2; by < BH - 2 - size; by++) for (let bx = 2; bx < BW - 2; bx++) {
          const cells = size === 2 ? [[bx, by], [bx, by + 1]] : [[bx, by]];
          if (!closedIn(cells)) continue;
          const h = hash(bx, by, vs * 13 + 5);
          if (!best || h < best.h) best = { h, cells };
        }
        if (best) break;
      }
      if (!best) break;
      for (const [x, y] of best.cells) cov[L(x, y)] = 0;
    }
    const out = { raw, cov, scuff };
    COVER.set(key, out);
    return out;
  }

  // the layout's cells: a global grid; a cell belongs to the piece its centre falls in, and takes its cover from that piece
  // worked out alone (pieceCover). The bottom cell of every odd column straddles the seam to the piece below (its top run
  // is this piece's last row, its bottom run the next piece's first): it is pure edge noise in both pieces and never
  // changed by the clean-up, so either owner gives it the same cover, and each half is still a run of two. The layout
  // wraps round at its own borders, so one piece drawn alone tiles with itself.
  function renderLayout(k, rows) {
    const R = rows.length, C = rows[0].length, GW = BW * C, GH = BH * R, PW = W * C, PH = H * R, K = KIND[k], P = PAL[k];
    const cov = new Uint8Array(GW * GH), raw = new Uint8Array(GW * GH), scuff = new Uint8Array(GW * GH), light = new Uint8Array(GW * GH), info = new Array(GW * GH);
    const G = (gx, gy) => mod(gy, GH) * GW + mod(gx, GW);
    for (let gy = 0; gy < GH; gy++) for (let gx = 0; gx < GW; gx++) {
      const cx = 2 * gx + 1, cy = mod(2 * gy + 1 + (gx & 1), PH), pc = Math.floor(cx / W), pr = Math.floor(cy / H), piece = rows[pr][pc];
      const bx = gx - pc * BW, by = mod(Math.floor((cy - (gx & 1) - pr * H) / 2), BH);   // the cell in its owner's own grid
      const c = cellOf(k, piece.variant, bx, by), pcv = pieceCover(k, piece.state, piece.variant), li = by * BW + bx, i = gy * GW + gx;
      Object.assign(c, { st: piece.state, bx, by, pr, pc, straddle: isStraddle(bx, by) });
      info[i] = c; cov[i] = pcv.cov[li]; raw[i] = pcv.raw[li]; scuff[i] = pcv.scuff[li];
    }
    const at = (gx, gy) => cov[G(gx, gy)];
    // the cell below, for the near side: across the seam (from the piece's bottom row) the cover before the clean-up, which
    // is pure edge noise there, so a piece reads the same cell alone and in a field
    const below = (gx, gy) => (info[G(gx, gy)].by === BH - 1 ? raw : cov)[G(gx, gy + 1)];
    // the light groups: 2 x 2 cells, all covered, none on the clump's near side, inside the piece (never on its edge cells);
    // a group anchored at (ax, ay) turns light when its hash passes the state's rate. Every light patch is a union of groups.
    for (let gy = 0; gy < GH; gy++) for (let gx = 0; gx < GW; gx++) {
      const c = info[gy * GW + gx];
      if (c.bx < 1 || c.bx > BW - 3 || c.by < 1 || c.by > BH - 3 || c.straddle) continue;
      const cellsOfGroup = [[gx, gy], [gx + 1, gy], [gx, gy + 1], [gx + 1, gy + 1]];
      if (!cellsOfGroup.every(([x, y]) => at(x, y) && info[G(x, y)].pr === c.pr && info[G(x, y)].pc === c.pc)) continue;
      if (c.st !== 'bare' && (!at(gx, gy + 2) || !at(gx + 1, gy + 2))) continue;
      if (hash(c.bx, c.by, c.vs * 7 + 1) >= K[c.st].group) continue;
      for (const [x, y] of cellsOfGroup) light[G(x, y)] = 1;
    }
    const put = (rgba, x, y, hex) => { const o = (mod(y, PH) * PW + mod(x, PW)) * 4; rgba[o] = parseInt(hex.slice(1, 3), 16); rgba[o + 1] = parseInt(hex.slice(3, 5), 16); rgba[o + 2] = parseInt(hex.slice(5, 7), 16); rgba[o + 3] = 255; };
    // a covered cell's one tone: light in a light group, else the near side where the cell below is bare, else the mass
    // (a mussel bed: slate shell or weed-brown byssus by the second noise). A bare cell in a scuff patch is the scuff tone.
    const toneAt = (gx, gy) => {
      const i = G(gx, gy), c = info[i];
      if (!cov[i]) return scuff[i] ? P.scuff : null;
      if (light[i]) return LIGHT[k][0];
      if (c.st === 'bare') return K.slate ? P.shell : LIGHT[k][0];
      if (!below(gx, gy)) return P.near;
      return K.slate && c.n2 > K.slate ? P.shell : P.mass;
    };
    const rgba = new Uint8Array(PW * PH * 4);
    for (let gy = 0; gy < GH; gy++) for (let gx = 0; gx < GW; gx++) {
      const c = info[gy * GW + gx], x0 = 2 * gx, y0 = 2 * gy + (gx & 1);
      if (c.straddle) {
        // the seam cell: each half joins the cell it lies against in its own piece and takes that cell's tone, so neither
        // half is ever a patch of two on its own, whatever piece is drawn beside it
        if (!cov[gy * GW + gx] && !scuff[gy * GW + gx]) continue;
        const up = toneAt(gx, gy - 1), down = toneAt(gx, gy + 1);
        if (up) { put(rgba, x0, y0, up); put(rgba, x0 + 1, y0, up); }
        if (down) { put(rgba, x0, y0 + 1, down); put(rgba, x0 + 1, y0 + 1, down); }
        continue;
      }
      const t = toneAt(gx, gy); if (!t) continue;
      put(rgba, x0, y0, t); put(rgba, x0 + 1, y0, t); put(rgba, x0, y0 + 1, t); put(rgba, x0 + 1, y0 + 1, t);
    }
    return { w: PW, h: PH, rgba };
  }
  function render(k, state, variant) {
    if (KINDS.indexOf(k) < 0 || STATES.indexOf(state) < 0 || VARIANTS.indexOf(variant) < 0) throw new Error('no bed ' + k + ' ' + state + ' ' + variant);
    const r = renderLayout(k, [[{ state, variant }]]);
    let cover = 0; for (let i = 0; i < W * H; i++) if (r.rgba[i * 4 + 3]) cover++;
    return { w: W, h: H, px: PX, py: PY, rgba: r.rgba, native: { w: W, h: H, px: PX, py: PY, cropX: 0, cropY: 0 }, cover: cover / (W * H) };
  }

  root.ShellfishBeds = { W, H, PX, PY, KINDS, STATES, VARIANTS, PAL, LIGHT, groundMetres, render, renderLayout };
})(typeof globalThis !== 'undefined' ? globalThis : this);
