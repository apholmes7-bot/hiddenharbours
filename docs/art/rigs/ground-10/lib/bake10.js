/* Hidden Harbours, ground pass 10: one tile to its four maps and its row, in bakePass9.js's format exactly.

     const B = require('./bake10.js')(globalThis.TerrainLight6);
     B.maps(name, key, step, tile, relief) -> { row, maps: { albedo, normal, light, detail } }   raw RGBA, rows top-down

   The alphas are pass 9's: normal A = pond / pondMax * 255, light A = palette * 8 + band, detail A = the tip bits. The one
   difference is speed: pass 9 asks the relight for its tips eight times over, this finds the same texel in one walk
   (checkGround10.js bakes pass 9 tiles through here and compares them with the checksums the game ships). */
'use strict';
const crypto = require('crypto');
const R = Math.SQRT1_2, TIP_DIRS = [[1, 0], [R, R], [0, 1], [-R, R], [-1, 0], [-R, -R], [0, -1], [R, -R]], PROUD = 0.12, SIZE = 256;
const UNIT = TIP_DIRS.map(([x, y]) => { const l = Math.hypot(x, y); return [x / l, y / l]; });
const sha = (a) => crypto.createHash('sha256').update(Buffer.from(a.buffer, a.byteOffset, a.byteLength)).digest('hex');
const hex = (c) => '#' + c.map(v => v.toString(16).padStart(2, '0')).join('');

module.exports = function (TL) {
  function maps(name, key, step, t, relief) {
    if (t.n !== SIZE || t.m !== SIZE) throw new Error(`${name}: ${t.n}x${t.m}`);
    const G = TL.gbuf(t, { relief }), N = G.N, P = t.pals.length;
    if (P > 16) throw new Error(`${name}: ${P} palettes, the light map's alpha holds 16`);
    for (const pal of t.pals) for (const c of pal) for (const v of c) if (!(Number.isInteger(v) && v >= 0 && v <= 255)) throw new Error(`${name}: a palette colour is not a byte`);
    const albedo = TL.view(G, 'unlit', TL.UNLIT), normal = TL.view(G, 'normal', TL.UNLIT), light = TL.view(G, 'light', TL.UNLIT), detail = TL.view(G, 'detail', TL.UNLIT);
    const tip = UNIT.map(() => new Map());
    for (let y = 0; y < SIZE; y++) for (let x = 0; x < SIZE; x++) {
      const i = y * SIZE + x, k = t.mark[i]; if (!k) continue; if (k > 0xffff) throw new Error(`${name}: mark ${k} does not fit the detail map's two bytes`);
      for (let d = 0; d < 8; d++) { const v = x * UNIT[d][0] + y * UNIT[d][1], q = tip[d].get(k); if (!q || v > q[0]) tip[d].set(k, [v, i]); }
    }
    let h0 = Infinity, h1 = -Infinity, pondMax = 0; for (let i = 0; i < N; i++) { if (G.pond[i] > pondMax) pondMax = G.pond[i]; if (G.H[i] < h0) h0 = G.H[i]; if (G.H[i] > h1) h1 = G.H[i]; }
    const pondScale = Math.max(1e-3, pondMax);
    for (let i = 0; i < N; i++) {
      const k = t.mark[i], pal = t.pal[i], band = G.band0[i]; if (pal >= P || band > 4) throw new Error(`${name}: texel ${i} has palette ${pal}, band ${band}`);
      if (albedo[i * 4 + 3] !== 255) throw new Error(`${name}: the albedo is not opaque`);
      normal[i * 4 + 3] = G.pond[i] / pondScale * 255; light[i * 4 + 3] = pal * 8 + band;
      let bits = 0; if (k && G.proud[i] > PROUD) for (let d = 0; d < 8; d++) { const q = tip[d].get(k); if (q && q[1] === i) bits |= 1 << d; }
      detail[i * 4 + 3] = bits;
    }
    const out = { albedo, normal, light, detail };
    const row = { name, key, step, palettes: [].concat(...t.pals.map(p => p.map(hex))), heightMin: h0, heightMax: h1, heightRange: Math.max(1e-3, h1 - h0), pondMax: pondScale, sha256: {} };
    for (const kind of Object.keys(out)) row.sha256[kind] = sha(out[kind]);
    return { row, maps: out };
  }
  return { maps, sha, hex, TIP_DIRS, PROUD, SIZE };
};
