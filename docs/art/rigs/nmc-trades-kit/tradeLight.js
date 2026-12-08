/* tradeLight.js: the trades kit's own pass over the shared light (globalThis.NmcTradeLight)

   WHY IT IS HERE AND NOT IN THE SHARED FILE. The speckle in these sprites comes from the shared light pass
   (nmc-set-pieces-kit/lib/coastalPass.js, CoastalPass.light): its sun map is 24 cells a metre and its sky maps 12, against
   32 pixels a metre, so shadow and shading edges step every 1.33 pixels and break into single pixels. That file is pinned:
   three copies must equal the village-return copy byte for byte, dozens of sidecars carry its hash, and an EditMode test
   pins the hash in C#. Changing it means a C# test edit and a re-bake of every kit it feeds, which this kit's brief does
   not allow. So the fix lives here, uses only what CoastalPass.light exports, and changes nothing for any other kit. It is
   written to fold into the shared file as an option once that re-pin is done.

   1.1.0 (2026-12-05): the shared file now has its own flat-light mode (FLAT_LIGHT, asked per frame). The fish plant kit
   does not ask for it, so this pass sets fr.flatLight on every frame it renders; the shared clean-up runs inside relight
   and this kit's clean-up runs after it. The gooseneck rule and the finer maps are still this kit's own.

   1.2.0: a cutaway casts no shadow (TUNE.cutawayShadows off). The walls cut at 1.1 m threw sun and sky shadows across the
   floors, painted bands and scallops the owner's rule forbids; with no casting faces the rooms light in flat tones. The
   exteriors and every prop are unchanged.

   WHAT IT DOES, per render:
   1. Gooseneck lamps cast no sun or sky shadow. Faces tagged *.lamp.arm, *.lamp.shade, *.lamp.lens and *.lamp.plate are
      left out of the shadow maps, so the arms do not streak the sign boards under them. (In the game each lamp is a
      SceneLight; the arm's own shadow there is the game's business.)
   2. Finer shadow maps: the sun map at TUNE.sunRes cells a metre and the sky maps at TUNE.aoRes, so an edge follows the
      geometry instead of the map's cells.
   3. A flat-tone clean-up on the finished picture: within one face, a patch of one tone smaller than TUNE.island pixels
      takes the tone that surrounds it most, and a one-pixel tooth on a tone edge (three of its four same-face neighbours
      one other tone) is filed off. Faces are never merged into each other there, so a thin part drawn one pixel wide stays.
      Last, a lone pixel no neighbour (diagonals included) shares a tone with takes the tone around it, whatever its face.

   Tunables are in TUNE. Node or a browser, no dependencies beyond coastalPass.js and nmcFishPlant.js loaded first. */
(function (root) {
  'use strict';
  const VERSION = '1.2.0';
  const TUNE = { sunRes: 96, aoRes: 32, island: 4, teethPasses: 2, cutawayShadows: false, noCast: /(^|\.)lamp\.(arm|shade|lens|plate)$/ };

  const LT = () => { const c = root.CoastalPass; if (!c || !c.light) throw new Error('NmcTradeLight needs coastalPass.js loaded first'); return c.light; };
  const nrm = (v) => { const L = Math.hypot(v[0], v[1], v[2]) || 1; return [v[0] / L, v[1] / L, v[2] / L]; };   // the shared pass's own
  const sunKey = (L) => L.map(q => Math.round(q * 300)).join(',');                                              // the shared pass's cache key

  // the model's shadow maps, built once from the casting faces only. A cutaway (o.cutaway) casts nothing when
  // TUNE.cutawayShadows is off: the cut walls throw no sun or sky shadow on the floors, so a room reads in flat tones.
  function prime(mdl, quiet) {
    const tag = VERSION + (quiet ? '/quiet' : '');
    if (mdl.tradeLight === tag) return;
    const L = LT(), cast = quiet ? [] : mdl.faces.filter(f => !TUNE.noCast.test(mdl.TAGS[f.ti] || ''));
    mdl.castFaces = cast; mdl.aoRes = TUNE.aoRes; mdl.sunRes = TUNE.sunRes;
    mdl.ao = L.SKYD.map(d => L.occMap(cast, d, mdl.aoRes)); mdl.sun = new Map(); mdl.tradeLight = tag;
  }

  // ---- the clean-up
  function flatten(fr, rgba) {
    const W = fr.W, H = fr.H, N = W * H, fid = fr.gb.fid, a = fr.gb.a, col = new Int32Array(N);
    const read = () => { for (let i = 0; i < N; i++) col[i] = a[i] ? (rgba[i * 4] << 16) | (rgba[i * 4 + 1] << 8) | rgba[i * 4 + 2] : -1; };
    const put = (i, c) => { col[i] = c; rgba[i * 4] = (c >> 16) & 255; rgba[i * 4 + 1] = (c >> 8) & 255; rgba[i * 4 + 2] = c & 255; };
    const nb = (i, k) => { const x = i % W; return k === 0 ? (x > 0 ? i - 1 : -1) : k === 1 ? (x < W - 1 ? i + 1 : -1) : k === 2 ? (i >= W ? i - W : -1) : (i < N - W ? i + W : -1); };
    let changed = 0;
    // islands: one tone, one face, under TUNE.island pixels
    const islands = () => { const lab = new Int32Array(N).fill(-1), q = [], edits = []; let id = 0;
      for (let s = 0; s < N; s++) { if (!a[s] || lab[s] >= 0) continue; const f = fid[s], c = col[s]; q.length = 0; q.push(s); lab[s] = id;
        for (let h = 0; h < q.length; h++) for (let k = 0; k < 4; k++) { const j = nb(q[h], k); if (j >= 0 && lab[j] < 0 && a[j] && fid[j] === f && col[j] === c) { lab[j] = id; q.push(j); } }
        if (q.length < TUNE.island) { const cnt = new Map();
          for (const p of q) for (let k = 0; k < 4; k++) { const j = nb(p, k); if (j >= 0 && a[j] && fid[j] === f && col[j] !== c) cnt.set(col[j], (cnt.get(col[j]) || 0) + 1); }
          let best = -1, bn = 0; for (const [cc, n] of cnt) if (n > bn || (n === bn && cc > best)) { best = cc; bn = n; }
          if (best >= 0) edits.push([q.slice(), best]); }
        id++; }
      for (const [ps, c] of edits) for (const p of ps) put(p, c); return edits.length; };
    // teeth: three of four same-face neighbours share one other tone
    const teeth = () => { const edits = [];
      for (let i = 0; i < N; i++) { if (!a[i]) continue; const f = fid[i], c = col[i]; let o = -2, n = 0, same = 0;
        for (let k = 0; k < 4; k++) { const j = nb(i, k); if (j < 0 || !a[j] || fid[j] !== f) continue; if (col[j] === c) { same++; continue; } if (o === -2 || col[j] === o) { o = col[j]; n++; } }
        if (n >= 3 && same <= 1) edits.push([i, o]); }
      for (const [i, c] of edits) put(i, c); return edits.length; };
    // dots across faces: a pixel no 8-neighbour shares a tone with (a lens, a bolt head, a sliver of a face) takes the tone of
    // most of its 4-neighbours. 8-neighbours, so a thin part drawn on the diagonal keeps its pixels.
    const dots = () => { const edits = [];
      for (let i = 0; i < N; i++) { if (!a[i]) continue; const c = col[i], x = i % W, y = (i / W) | 0; let alone = true;
        for (let dy = -1; dy <= 1 && alone; dy++) for (let dx = -1; dx <= 1; dx++) { if (!dx && !dy) continue; const xx = x + dx, yy = y + dy;
          if (xx >= 0 && yy >= 0 && xx < W && yy < H && col[yy * W + xx] === c) { alone = false; break; } }
        if (!alone) continue; const cnt = new Map();
        for (let k = 0; k < 4; k++) { const j = nb(i, k); if (j >= 0 && a[j]) cnt.set(col[j], (cnt.get(col[j]) || 0) + 1); }
        let best = -1, bn = 0; for (const [cc, n] of cnt) if (n > bn || (n === bn && cc > best)) { best = cc; bn = n; }
        if (bn >= 2) edits.push([i, best]); }
      for (const [i, c] of edits) put(i, c); return edits.length; };
    read();
    for (let pass = 0; pass < 4; pass++) { const n = islands() + (pass < TUNE.teethPasses ? teeth() : 0); changed += n; if (!n) break; }
    changed += dots();
    return changed;
  }

  // ---- NF.render, through the above. Same return shape; r.cleaned counts the pixels' patches the clean-up moved.
  function render(NF, key, dir, o) {
    o = o || {}; const L = LT(), B0 = NF.built(key, o); prime(B0.mdl, !!o.cutaway && !TUNE.cutawayShadows);
    const sky = o.sky || NF.skyOf(o), fr = NF.frame(key, dir, o), mdl = B0.mdl;
    const Lw = sky.sunW || L.REF_SKY.sunW, Ll = nrm(L.toLocal(fr.C, Lw)), k = sunKey(Ll);
    if (!mdl.sun.has(k)) { if (mdl.sun.size > 12) mdl.sun.delete(mdl.sun.keys().next().value); mdl.sun.set(k, L.occMap(mdl.castFaces, Ll, mdl.sunRes)); }
    fr.flatLight = true;   // the shared flat-light mode (coastalPass FLAT_LIGHT), where the shared file has it
    const n0 = mdl.sun.size, rgba = NF.relight(fr, sky, o);
    if (mdl.sun.size !== n0) throw new Error('NmcTradeLight: the shared pass built its own sun map for ' + key + ' (cache key drift)');
    const cleaned = flatten(fr, rgba);
    return { w: fr.W, h: fr.H, px: fr.cell.px, py: fr.cell.py, rgba, frame: fr, cleaned };
  }

  root.NmcTradeLight = { VERSION, TUNE, render, flatten, prime };
})(typeof globalThis !== 'undefined' ? globalThis : this);
