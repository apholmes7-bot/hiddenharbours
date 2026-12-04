/* LOBSTER CRATE: the slatted wooden crate a lobster boat lands her catch in, ~0.9 x 0.6 x 0.35 m, with a slatted lid and rope
   handles on the end boards. Day only: it carries no light, so it has no night picture.

   HOW IT IS DRAWN. Not the light pass: a tiny exact ray caster of boxes, so a face is one flat tone and a slat gap is one clean
   pixel row. Every part (end boards, side slats, floor, lid slats, rope handles, and the lobsters inside) is a box in the
   crate's own metres; a pixel centre casts one ray down the 3/4 camera (elevation 40 degrees, 32 px to the metre) and takes the
   nearest box it meets. The face it meets picks one step of its material's five-step ramp:
     top (faces up)                     step 4
     facing west / south-west (the key) step 3
     facing south (the camera)          step 2
     facing east / north-east           step 1
   and anything inside the crate (the floor, the lobsters, the back of a slat) is one step darker again, two for the floor, so
   the inside reads deep through the gaps without a dark ring anywhere. No texture, no noise, no dither: a last pass (tidy)
   folds any pixel left alone inside one other colour into that colour.

   THE FILL. Empty, half (one layer of lobsters on the floor and a few on top of it) and full (packed to just under the lid);
   the lobsters are the live olive ones (crustaceanRig2.js LIVE) lying at seeded headings, seen through the lid and side gaps.
   The stack is two full crates, the upper one sitting on the lower one's lid.

   FACINGS. The eight set-piece facings, rig dir d turning the crate d x 45 degrees counterclockwise (SetPieceDef.ToWorld), so
   dir 4 shows the long side (the show face, local +y) to the camera.

   Exposes globalThis.LobsterCrate = { DIMS, STATES, render(state, dir) -> { w, h, px, py, rgba }, model(state) }. */
(function (root) {
  'use strict';
  const PPM = 32, ELEV = 40 * Math.PI / 180, SIN = Math.sin(ELEV), COS = Math.cos(ELEV);
  const L = 0.9, Wd = 0.6, Ht = 0.35;                      // outside length (local x), width (local y), height
  const END = 0.03, SLAT_Z = [[0.02, 0.105], [0.16, 0.245], [0.30, 0.33]], SIDE = 0.02, FLOOR = 0.02;
  // the gaps are 0.055-0.06 m: wide enough that a gap is an unbroken pixel row (or an unbroken stair at a diagonal facing)
  // at 32 px to the metre, so no gap breaks into loose pixels
  const LID_Z = [0.33, 0.35], LID_Y = [[-0.30, -0.195], [-0.135, -0.03], [0.03, 0.135], [0.195, 0.30]];
  const DIMS = { length: L, width: Wd, height: Ht, stackHeight: 2 * Ht };

  const RAMP = {
    wood:  ['#463f35', '#635947', '#7f735e', '#9a8e76', '#b2a68b'],   // weathered spruce, grey-brown: apart from the dory's pine
    rope:  ['#6e5a3c', '#8f7a55', '#b39e74', '#cdbb93', '#e3d8b8'],   // hemp (the buoy rig's rope tones)
    shell: ['#1f2410', '#323a1a', '#454e24', '#5a6430', '#717b3d'],   // crustaceanRig2.js LIVE CARA
    claw:  ['#22280f', '#373f1b', '#4b5626', '#616d32', '#78843f'],   // crustaceanRig2.js LIVE CLAW
  };
  const hex = (h) => [parseInt(h.slice(1, 3), 16), parseInt(h.slice(3, 5), 16), parseInt(h.slice(5, 7), 16)];

  function mulberry(seed) { let a = seed >>> 0; return function () { a |= 0; a = (a + 0x6D2B79F5) | 0;
    let t = Math.imul(a ^ (a >>> 15), 1 | a); t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t; return ((t ^ (t >>> 14)) >>> 0) / 4294967296; }; }

  // a box: centre c [x,y,z], half sizes h [x,y,z], yaw (radians, about z, in the crate's frame), material, inside flag
  const box = (x0, x1, y0, y1, z0, z1, mat, inside, yaw) => ({ c: [(x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2], h: [(x1 - x0) / 2, (y1 - y0) / 2, (z1 - z0) / 2], mat, inside: inside || 0, yaw: yaw || 0 });

  function shell(z) {                                       // one crate, its floor at height z
    const B = [];
    for (const s of [-1, 1]) B.push(box(s < 0 ? -L / 2 : L / 2 - END, s < 0 ? -L / 2 + END : L / 2, -Wd / 2, Wd / 2, z, z + Ht - 0.02, 'wood'));   // end boards
    for (const s of [-1, 1]) for (const [z0, z1] of SLAT_Z) B.push(box(-L / 2 + END, L / 2 - END, s < 0 ? -Wd / 2 : Wd / 2 - SIDE, s < 0 ? -Wd / 2 + SIDE : Wd / 2, z + z0, z + z1, 'wood'));
    B.push(box(-L / 2 + END, L / 2 - END, -Wd / 2 + SIDE, Wd / 2 - SIDE, z, z + FLOOR, 'wood', 2));                                         // floor
    for (const [y0, y1] of LID_Y) B.push(box(-L / 2, L / 2, y0, y1, z + LID_Z[0], z + LID_Z[1], 'wood'));                                     // lid slats
    for (const s of [-1, 1]) B.push(box(s < 0 ? -L / 2 - 0.025 : L / 2, s < 0 ? -L / 2 : L / 2 + 0.025, -0.07, 0.07, z + 0.15, z + 0.21, 'rope')); // handles
    return B;
  }
  // one live lobster lying at (x, y) on height z, head along yaw: carapace, tail and two claws (~0.3 m with the claws)
  function lobster(x, y, z, yaw) {
    const c = Math.cos(yaw), s = Math.sin(yaw), at = (u, v) => [x + u * c - v * s, y + u * s + v * c];
    const part = (u, v, hl, hw, hh, mat) => { const [px, py] = at(u, v); return { c: [px, py, z + hh], h: [hl, hw, hh], mat, inside: 1, yaw }; };
    const parts = [part(0.02, 0, 0.08, 0.03, 0.03, 'shell'), part(-0.11, 0, 0.06, 0.025, 0.022, 'shell'),
      part(0.15, 0.045, 0.06, 0.022, 0.02, 'claw'), part(0.15, -0.045, 0.055, 0.018, 0.018, 'claw')];
    // keep every part inside the crate: push the whole animal in by however far its furthest corner pokes out
    let dx = 0, dy = 0; const IX = L / 2 - END - 0.01, IY = Wd / 2 - SIDE - 0.01;
    for (const p of parts) for (const [u, v] of [[1, 1], [1, -1], [-1, 1], [-1, -1]]) {
      const cx = p.c[0] + u * p.h[0] * c - v * p.h[1] * s, cy = p.c[1] + u * p.h[0] * s + v * p.h[1] * c;
      if (cx > IX) dx = Math.min(dx, IX - cx); if (cx < -IX) dx = Math.max(dx, -IX - cx);
      if (cy > IY) dy = Math.min(dy, IY - cy); if (cy < -IY) dy = Math.max(dy, -IY - cy);
    }
    for (const p of parts) { p.c[0] += dx; p.c[1] += dy; }
    return parts;
  }
  function fill(state, z, seed) {
    const out = [], rnd = mulberry(seed);
    const layers = state === 'empty' ? 0 : state === 'half' ? 1.5 : 4;
    for (let k = 0; k < Math.ceil(layers); k++) {
      const n = k + 1 > layers ? 3 : 6, lz = z + FLOOR + k * 0.06;
      for (let i = 0; i < n; i++) {
        const col = i % 3, row = Math.floor(i / 3), jitter = (rnd() - 0.5) * 0.06;
        const x = -0.27 + col * 0.27 + jitter + (k % 2 ? 0.1 : 0), y = (n === 6 ? (row ? 0.12 : -0.12) : (rnd() - 0.5) * 0.2) + (rnd() - 0.5) * 0.04;
        out.push(...lobster(Math.max(-0.3, Math.min(0.3, x)), y, lz, (Math.floor(rnd() * 12) / 12) * Math.PI * 2));
      }
    }
    return out;
  }
  const STATES = ['empty', 'half', 'full', 'stack'];
  function model(state) {
    if (state === 'stack') return [...shell(0), ...fill('full', 0, 11), ...shell(Ht), ...fill('full', Ht, 23)];
    return [...shell(0), ...fill(state, 0, state === 'half' ? 5 : 7)];
  }

  function hit(B, P, D, a) {                                 // nearest box a ray meets: { t, b, n (world normal) }
    let best = null;
    for (const b of B) {
      const r = -(a + b.yaw), cr = Math.cos(r), sr = Math.sin(r);
      // the box centre in the world (the crate turned by a)
      const ca = Math.cos(a), sa = Math.sin(a), wx = b.c[0] * ca - b.c[1] * sa, wy = b.c[0] * sa + b.c[1] * ca;
      const ox = P[0] - wx, oy = P[1] - wy, oz = P[2] - b.c[2];
      const o = [ox * cr - oy * sr, ox * sr + oy * cr, oz], d = [D[0] * cr - D[1] * sr, D[0] * sr + D[1] * cr, D[2]];
      let t0 = -Infinity, t1 = Infinity, ax = -1, sg = 0;
      for (let k = 0; k < 3; k++) {
        if (Math.abs(d[k]) < 1e-12) { if (Math.abs(o[k]) > b.h[k]) { t0 = Infinity; break; } continue; }
        let ta = (-b.h[k] - o[k]) / d[k], tb = (b.h[k] - o[k]) / d[k], s = -1;
        if (ta > tb) { const q = ta; ta = tb; tb = q; s = 1; }
        if (ta > t0) { t0 = ta; ax = k; sg = s; }
        if (tb < t1) t1 = tb;
      }
      if (t0 > t1 || t0 === Infinity || ax < 0) continue;
      if (!best || t0 < best.t - 1e-9) {
        const nl = [0, 0, 0]; nl[ax] = sg;                   // the face's normal in the box frame
        const rb = a + b.yaw, cb = Math.cos(rb), sb = Math.sin(rb);
        best = { t: t0, b, n: [nl[0] * cb - nl[1] * sb, nl[0] * sb + nl[1] * cb, nl[2]] };
      }
    }
    return best;
  }
  function tone(h) {
    let k;
    if (h.n[2] > 0.5) k = 4;
    else { const lit = -h.n[0] * 0.8 - h.n[1] * 0.2; k = lit > 0.45 ? 3 : lit > -0.2 ? 2 : 1; }
    return Math.max(0, k - h.b.inside);
  }

  // a lobster glimpsed through a slat gap as one pixel, or a lone step where a diagonal gap stair breaks, reads as noise: a
  // pixel whose four neighbours are all one other colour takes that colour (repeated until none is left)
  function tidy(px, N) {
    const key = (i) => px[i] << 16 | px[i + 1] << 8 | px[i + 2];
    for (let changed = true; changed;) {
      changed = false;
      for (let v = 1; v < N - 1; v++) for (let u = 1; u < N - 1; u++) {
        const o = (v * N + u) * 4; if (!px[o + 3]) continue;
        const n = [o - 4, o + 4, o - N * 4, o + N * 4];
        if (n.some((i) => !px[i + 3])) continue;
        const c = key(n[0]);
        if (c !== key(o) && n.every((i) => key(i) === c)) { for (let k = 0; k < 3; k++) px[o + k] = px[n[0] + k]; changed = true; }
      }
    }
  }

  function render(state, dir) {
    const B = model(state), a = ((dir % 8) + 8) % 8 * Math.PI / 4, N = 72, ox = 36, oy = 52, D = [0, COS, -SIN];
    const full = new Uint8Array(N * N * 4); let x0 = N, y0 = N, x1 = -1, y1 = -1;
    for (let v = 0; v < N; v++) for (let u = 0; u < N; u++) {
      const X = (u + 0.5 - ox) / PPM, V = (v + 0.5 - oy) / PPM, P = [X, -V * SIN - 5 * COS, -V * COS + 5 * SIN];
      const h = hit(B, P, D, a); if (!h) continue;
      const [r, g, bb] = hex(RAMP[h.b.mat][tone(h)]), o = (v * N + u) * 4; full[o] = r; full[o + 1] = g; full[o + 2] = bb; full[o + 3] = 255;
      if (u < x0) x0 = u; if (u > x1) x1 = u; if (v < y0) y0 = v; if (v > y1) y1 = v;
    }
    if (x0 < 1 || y0 < 1 || x1 > N - 2 || y1 > N - 2) throw new Error('crate ' + state + ' dir ' + dir + ' does not fit its buffer');
    tidy(full, N);
    const w = x1 - x0 + 1, h = y1 - y0 + 1, rgba = new Uint8Array(w * h * 4);
    for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const s = ((y + y0) * N + x + x0) * 4, d = (y * w + x) * 4; for (let k = 0; k < 4; k++) rgba[d + k] = full[s + k]; }
    return { w, h, px: ox - x0, py: oy - y0, rgba, native: { w: N, h: N, px: ox, py: oy, cropX: x0, cropY: y0 } };
  }
  root.LobsterCrate = { DIMS, STATES, RAMP, render, model };
})(typeof globalThis !== 'undefined' ? globalThis : this);
