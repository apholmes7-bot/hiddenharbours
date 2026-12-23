/* SEA LIFE, THE BEDS: a mussel bed and an oyster bed in which single shells can be seen.
   Loads after carry-shellfish-kit/shellfishBeds.js and keeps its cover, pixel for pixel: the same ragged patches, the same
   edges, so any two pieces of any state still join as they did.  What it draws inside is new: whole shells laid back to front,
   a mussel about 3 x 2 pixels, an oyster 4 x 3, each with a dark gap round it.  No shell is ever cut by a piece's edge.
     SeaLifeBeds.render(kind, state, variant) -> { w, h, rgba, shells }.   Exposes globalThis.SeaLifeBeds. */
(function (root) {
  'use strict';
  const B = root.ShellfishBeds, K = root.SeaLifeColours, D = root.PixelDraw, W = 64, H = 40;
  const SHELLS = { mussel: [['333', '111'], ['.33', '111'], ['333', '11.'], ['31', '31', '31'], ['33.', '.11'], ['.33', '11.']], oyster: [['.333', '3333', '222.'], ['333.', '3333', '.222'], ['.33', '333', '222', '.22'], ['33.', '333', '222', '22.']] };
  const GAP = { mussel: ['#191a1e', '#24262c'], oyster: ['#3a3029', '#463a30'] }, SCUFF = { mussel: '#4d4138', oyster: '#5a4a3c' };
  const hash = (a, b, c) => { let n = (Math.imul(a, 73856093) ^ Math.imul(b, 19349663) ^ Math.imul(c, 83492791)) >>> 0; n = Math.imul(n ^ (n >>> 13), 1274126177) >>> 0; return ((n ^ (n >>> 16)) >>> 0) / 4294967296; };
  const hexOf = (a, i) => K.hex([a[i * 4], a[i * 4 + 1], a[i * 4 + 2]]);
  function render(kind, state, variant) {
    const cover = B.render(kind, state, variant).rgba, R = K.CARD[kind].ramps.shell, P = B.PAL[kind], seed = 97 * B.KINDS.indexOf(kind) + 31 * B.VARIANTS.indexOf(variant) + 7, c = new Array(W * H).fill(null), free = new Uint8Array(W * H);
    for (let i = 0; i < W * H; i++) { if (!cover[i * 4 + 3]) continue; const scuff = state === 'bare' && hexOf(cover, i) === P.scuff; c[i] = scuff ? SCUFF[kind] : GAP[kind][0]; free[i] = scuff ? 0 : 1; }
    const tone = (ch, k) => R[Math.max(0, +ch - (k < 0.3 ? 1 : 0))], cand = []; let shells = 0;
    for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) if (free[y * W + x]) cand.push([x, y]);
    // a shell goes down where every one of its pixels and the gap round it are free: first in a scattered order, then wherever one still fits
    const used = new Uint8Array(W * H), order = cand.map(([x, y]) => [x, y, Math.floor(y / 3) + hash(x, y, seed) * 1.6 + x * 0.004]).sort((a, b) => a[2] - b[2]);
    const lay = (x, y, s, k) => { const px = []; s.forEach((r, j) => r.split('').forEach((ch, i) => { if (ch !== '.') px.push([x + i, y + j, ch]); }));
      for (const [a, b] of px) { if (a < 0 || b < 0 || a >= W || b >= H || !free[b * W + a] || used[b * W + a]) return; for (const [u, v] of [[1, 0], [-1, 0], [0, 1], [0, -1], [1, 1], [-1, 1], [1, -1], [-1, -1]]) { const X = a + u, Y = b + v; if (X >= 0 && Y >= 0 && X < W && Y < H && used[Y * W + X]) return; } }
      for (const [a, b, ch] of px) { used[b * W + a] = 1; c[b * W + a] = tone(ch, k); } shells++; };
    const S = SHELLS[kind];
    for (const [x, y] of order) lay(x, y, S[Math.floor(hash(x, y, seed + 3) * S.length)], hash(x, y, seed + 5));
    for (const [x, y] of order) for (const s of S) lay(x, y, s, hash(x, y, seed + 5));
    return { w: W, h: H, rgba: paint(D.tidy(c, W, H)), shells };
  }
  function paint(c) { const o = new Uint8ClampedArray(W * H * 4); c.forEach((h, i) => { if (!h) return; const q = K.rgb(h); o.set([q[0], q[1], q[2], 255], i * 4); }); return o; }
  function sheets() { const cap = (s) => s[0].toUpperCase() + s.slice(1), out = []; for (const k of B.KINDS) for (const s of B.STATES) for (const v of B.VARIANTS) out.push({ file: `${cap(k)}Bed_${cap(s)}_${cap(v)}.png`, w: W, h: H, rows: 1, cols: 1, make: () => render(k, s, v) }); return out; }
  root.SeaLifeBeds = { render, sheets };
})(typeof globalThis !== 'undefined' ? globalThis : this);
