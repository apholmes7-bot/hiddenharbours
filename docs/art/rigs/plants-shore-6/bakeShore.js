/* Shore plant rig 6: the bake contract. Load after shorePlantRig6.js, in Node or V8.
   catalog() has the form of ../plants/bakePlants.js: one entry a species, one cell for every stage, season, variant and depth,
   each with its size, pivot, height, page and place. Two things are new, and a reader of the old form needs no change for them:
     - cells that show the same picture give the same place on the page (their heightM may still differ: see SPAN in the rig);
     - `pieces` lists the beds, drapes, lines and stands beside `species`, in the same cell form, each key on its own page.
   `loose` places the floating, washed-up and wrack-line drawings. */
(function (root) {
  'use strict';
  const R = root.ShorePlantRig6; if (!R) throw Error('ShoreBake6: load shorePlantRig6.js first');
  const channels = ['unlit', 'normal', 'light', 'detail'], tide = R.TIDE.slice(), PAGE = 2048, BYTES = 11;
  const still = (o) => Object.assign({ frame: 0, wind: { w: 0, gust: 0, dir: 1 } }, o);
  /* pack by height; the narrowest page that wastes least */
  function pack(pics) {
    const ordered = pics.map((c, i) => ({ c, i })).sort((a, b) => b.c.h - a.c.h || b.c.w - a.c.w || a.i - b.i); let best = null;
    for (let limit = 128; limit <= PAGE; limit += 16) {
      let x = 0, y = 0, row = 0, w = 0, fits = true; const placed = [];
      for (const { c, i } of ordered) { const cw = c.w + 2, ch = c.h + 2; if (cw > limit) { fits = false; break; } if (x + cw > limit) { y += row; x = 0; row = 0; } if (y + ch > PAGE) { fits = false; break; } placed.push({ i, x: x + 1, y: y + 1 }); x += cw; row = Math.max(row, ch); w = Math.max(w, x); }
      if (fits && (!best || w * (y + row) < best.w * best.h)) best = { w, h: y + row, placed };
    }
    if (!best) throw Error('ShoreBake6: more than one ' + PAGE + ' page'); return best;
  }
  function entry(key, stages) {
    const cells = [], pics = [], at = new Map();
    for (const stage of stages) for (const season of R.SEASONS) for (let variant = 0; variant < R.VARIANTS; variant++) for (let t = 0; t < tide.length; t++) {
      const o = still({ stage, season, variant, water: tide[t] }), name = R.pictureOf(key, o); let i = at.get(name);
      if (i == null) { const f = R.frame(key, o); if (!f.v.a.some(x => x)) throw Error('ShoreBake6: empty picture ' + name); i = pics.length; at.set(name, i); pics.push({ w: f.v.w, h: f.v.h, pivot: [f.mdl.pivot.x, f.mdl.pivot.y] }); }
      cells.push({ stage, season, variant, tide: t, heightM: R.cellOf(key, o).metres, pic: i });
    }
    const best = pack(pics); for (const p of best.placed) Object.assign(pics[p.i], { x: p.x, y: p.y });
    for (const c of cells) { const p = pics[c.pic]; delete c.pic; Object.assign(c, { w: p.w, h: p.h, pivot: p.pivot, page: 0, x: p.x, y: p.y }); }
    R.clearCache(); return { cells, pages: [{ w: best.w, h: best.h }], pictures: pics.length };
  }
  function species(key) { const s = R.byKey[key], e = entry(key, R.STAGE_KEYS); return Object.assign({ key, family: 'shore', habitat: s.hab, standingHeightM: s.h / R.PPU, tide }, e, { dormant: [] }); }
  function piece(key) { const P = R.PIECES[key], e = entry(key, ['mature']); return Object.assign({ key, species: P.species, kind: P.kind, metres: P.metres, tide }, e); }
  function looseList() {
    const L = R.LOOSE, out = []; for (const k of Object.keys(L.washed)) for (let v = 0; v < L.washed[k].n; v++) out.push(['washed', k, v]); L.line.forEach((_, i) => out.push(['line', i, 0])); for (let i = 0; i < L.scrap; i++) out.push(['scrap', i, 0]); return out;
  }
  /* the washed-up clumps, the wrack line and its scraps on one page, two looks a year (fresh: spring and summer; worn) */
  function loose() {
    const pics = []; for (const look of ['fresh', 'worn']) for (const [set, name, variant] of looseList()) { const f = R.loose(set, name, { variant, season: look === 'fresh' ? 'summer' : 'winter' }), c = { set, name: String(name), variant, look, w: f.v.w, h: f.v.h, pivot: [f.mdl.pivot.x, f.mdl.pivot.y] }; if (f.from) Object.assign(c, { from: f.from, to: f.to, lenM: R.LOOSE.line[name].len, thickM: R.LOOSE.line[name].thick }); pics.push(c); }
    const best = pack(pics); for (const p of best.placed) Object.assign(pics[p.i], { page: 0, x: p.x, y: p.y }); return { cells: pics, pages: [{ w: best.w, h: best.h }] };
  }
  function catalog(only) {
    const want = (k) => !only || only.includes(k.split('.')[0]);
    return { schema: 1, ppu: R.PPU, rig: 'shorePlantRig6.js', stages: R.STAGE_KEYS, seasons: R.SEASONS, variants: R.VARIANTS, channels, rigSheet: { cols: 4, rows: 4, windFrames: R.LOOP }, bakedWindFrames: 1,
      species: R.SPECIES.filter(s => want(s.key)).map(s => species(s.key)), pieces: Object.keys(R.PIECES).filter(want).map(piece), loose: only ? null : loose() };
  }
  /* one map of one page, RGBA */
  function page(e, channel) {
    if (!channels.includes(channel)) throw Error('ShoreBake6: unknown map ' + channel); const p = e.pages[0], out = new Uint8Array(p.w * p.h * 4), seen = new Set();
    for (const c of e.cells) {
      const at = c.x + ',' + c.y; if (seen.has(at)) continue; seen.add(at);
      const f = c.set ? R.loose(c.set, c.name, { variant: c.variant, season: c.look === 'fresh' ? 'summer' : 'winter' }) : R.frame(e.key, still({ stage: c.stage, season: c.season, variant: c.variant, water: tide[c.tide] })), px = R.view(f, channel);
      if (f.v.w !== c.w || f.v.h !== c.h) throw Error('ShoreBake6: stale cell ' + (e.key || c.set));
      for (let y = 0; y < c.h; y++) out.set(px.subarray(y * c.w * 4, (y + 1) * c.w * 4), ((c.y + y) * p.w + c.x) * 4);
    }
    return out;
  }
  /* a floating sheet in the old kit's own form: one kind, its variants across, its three colour rows down; and its anchors */
  function floatSheet(kind) {
    const K = R.LOOSE.float[kind], [w, h] = K.cell, n = K.size.length, W = w * n, H = h * R.FLOAT_ROWS.length, out = new Uint8Array(W * H * 4), variants = [];
    R.FLOAT_ROWS.forEach((row, r) => { for (let v = 0; v < n; v++) { const f = R.loose('float', kind, { variant: v, row }), px = R.view(f, 'unlit'); for (let y = 0; y < h; y++) out.set(px.subarray(y * w * 4, (y + 1) * w * 4), ((r * h + y) * W + v * w) * 4); if (!r) variants.push(Object.assign({ cell: v, sizeM: K.told[v] }, f.anchors)); } });
    return { w: W, h: H, rgba: out, cellW: w, cellH: h, cols: n, rows: R.FLOAT_ROWS.length, variants };
  }
  const bytes = (e) => e.pages.reduce((a, p) => a + p.w * p.h * BYTES, 0);
  root.ShoreBake6 = { catalog, species, piece, loose, page, floatSheet, bytes, channels, BYTES, PAGE };
})(globalThis);
