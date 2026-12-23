/* Land plant rig 6, the bake contract.  Load after landPlantRig6.js, in Node or V8.  globalThis.LandPlantBake6

   catalog()                 the same shape as rig 5.1's catalog.json: every species has its cells {stage, season, variant, tide,
                             w, h, pivot, heightM, page, x, y} and its pages {w, h}.  Two things are new:
                               · a group piece is an entry of its own ("Lupin.drift", main: "Lupin", stage "mature" only);
                               · a cell is cut to its opaque pixels and its pivot (the game bends the picture itself, so the
                                 room rig 5.1 kept for wind frames is not baked).
                             Bayberry and SweetFern still list all five depths; the five cells of a look share one rectangle.
   page(species, i, channel) one page of one map (unlit · normal · light · detail), RGBA bytes
   A look with nothing standing (six herbs, as winter seedlings) is listed under "dormant", exactly as before.          */
(function (root) {
  'use strict';
  const R = root.LandPlantRig6; if (!R) throw Error('LandPlantBake6: load landPlantRig6.js first');
  const channels = ['unlit', 'normal', 'light', 'detail'], TIDE = [-0.85, 0, 0.5, 1, 2], MAX = 2048, CALM = { w: 0, gust: 0, dir: 1 };
  const frame = (key, o) => R.frame(key, Object.assign({ frame: 0, wind: CALM }, o));
  /* the part of a frame that is baked: its opaque pixels and its pivot */
  function cut(f) {
    const v = f.v, p = f.mdl.pivot; let x0 = p.x, x1 = p.x, y0 = p.y, y1 = p.y, any = false;
    for (let i = 0; i < v.a.length; i++) if (v.a[i]) { const x = i % v.w, y = (i / v.w) | 0; any = true; if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
    return any ? { x: x0, y: y0, w: x1 - x0 + 1, h: y1 - y0 + 1 } : null;
  }
  /* pack rectangles on one page: tallest first, each at the lowest place it fits (a skyline).  The page width is the one that
     wastes least */
  function pack(rects, W) {
    const sky = new Int32Array(W), at = []; let H = 0;
    for (const r of rects) {
      const w = r.w + 1, h = r.h + 1; if (w > W) return null; let bx = -1, by = 1e9;
      for (let x = 0; x + w <= W;) { let y = 0, last = x; for (let q = x; q < x + w; q++) if (sky[q] >= y) { y = sky[q]; last = q; } if (y < by) { by = y; bx = x; } let nx = x + 1; if (y > 0) { nx = last + 1; while (nx < W && sky[nx] === sky[last]) nx++; nx = Math.min(nx, Math.max(last + 1, x + 1)); } x = Math.max(x + 1, nx); }
      if (by + h > MAX) return null; for (let q = bx; q < bx + w; q++) sky[q] = by + h; at.push({ i: r.i, x: bx, y: by }); H = Math.max(H, by + h);
    }
    return { w: W, h: H, at };
  }
  function entry(key, sp, g) {
    const cells = [], looks = [], dormant = [], stages = g ? ['mature'] : R.STAGE_KEYS, shore = !g && sp.fam === 'shore', tides = shore ? TIDE : [];
    for (const stage of stages) for (const season of R.SEASONS) for (let variant = 0; variant < R.VARIANTS; variant++) {
      const f = frame(key, { stage, season, variant }), c = cut(f);
      if (!c) { for (let t = 0; t < (tides.length || 1); t++) dormant.push({ stage, season, variant, tide: t, state: 'DORMANT' }); continue; }
      const ids = []; for (let t = 0; t < (tides.length || 1); t++) { ids.push(cells.length); cells.push({ stage, season, variant, tide: t, w: c.w, h: c.h, pivot: [f.mdl.pivot.x - c.x, f.mdl.pivot.y - c.y], heightM: f.mdl.hmax / R.PPU }); }
      looks.push({ w: c.w, h: c.h, i: looks.length, ids });
    }
    const order = looks.slice().sort((a, b) => b.h - a.h || b.w - a.w || a.i - b.i), area = looks.reduce((s, l) => s + (l.w + 1) * (l.h + 1), 0), mid = Math.sqrt(area); let best = null;
    for (let W = Math.max(64, Math.ceil(mid * 0.6 / 16) * 16); W <= Math.min(MAX, mid * 1.9 + 64); W += 16) { const p = pack(order, W); if (p && (!best || p.w * p.h < best.w * best.h)) best = p; }
    if (!best) throw Error('LandPlantBake6: ' + key + ' does not fit one page');
    for (const p of best.at) for (const id of looks[p.i].ids) Object.assign(cells[id], { page: 0, x: p.x, y: p.y });
    R.clearCache(); const out = { key, family: sp.fam, habitat: sp.hab, standingHeightM: sp.h / R.PPU, tide: tides, cells, pages: [{ w: best.w, h: best.h }], dormant };
    if (g) { out.main = g.main; out.widthM = g.w; out.depthM = g.d; } if (sp.added && !g) out.added = true; return out;
  }
  const keys = () => R.SPECIES.map(s => s.key).concat(R.GROUPS.map(g => g.key));
  const speciesOf = (key) => entry(key, R.groupByKey[key] ? R.byKey[R.groupByKey[key].main] : R.byKey[key], R.groupByKey[key]);
  const head = (sha) => ({ schema: 1, ppu: R.PPU, rigSha256: sha || '', stages: R.STAGE_KEYS, seasons: R.SEASONS, variants: R.VARIANTS, channels, bakedWindFrames: 1 });
  const catalog = (sha) => Object.assign(head(sha), { species: keys().map(speciesOf) });
  function page(sp, index, channel) {
    const p = sp.pages[index], out = new Uint8Array(p.w * p.h * 4); if (!channels.includes(channel)) throw Error('LandPlantBake6: unknown channel ' + channel);
    for (const c of sp.cells) {
      if (c.page !== index || c.tide !== 0) continue; const f = frame(sp.key, { stage: c.stage, season: c.season, variant: c.variant }), k = cut(f), px = R.view(f, channel);
      if (!k || k.w !== c.w || k.h !== c.h || f.mdl.pivot.x - k.x !== c.pivot[0] || f.mdl.pivot.y - k.y !== c.pivot[1]) throw Error('LandPlantBake6: stale cell ' + sp.key);
      for (let y = 0; y < c.h; y++) out.set(px.subarray(((k.y + y) * f.v.w + k.x) * 4, ((k.y + y) * f.v.w + k.x + c.w) * 4), ((c.y + y) * p.w + c.x) * 4);
    }
    return out;
  }
  root.LandPlantBake6 = { catalog, head, keys, speciesOf, page, frame, cut, channels, TIDE };
})(typeof globalThis !== 'undefined' ? globalThis : window);
