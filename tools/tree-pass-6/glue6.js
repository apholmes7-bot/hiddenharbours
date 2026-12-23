/* Tree rig pass 6: the bake glue the editor's script host runs (TreePass6Baker), one species at a time.

   The rig's own harness, docs/art/rigs/_treeBake6.js (TREE_BAKE6), is async: it awaits its writers. The editor's
   host evaluates synchronously and reads buffers back one expression at a time, so this glue does the harness's
   work with no await, keeps each sheet in memory until the host takes it, and builds the same Trees6.json.
   tools/tree-pass-6/glue-check.mjs holds it to the harness: every buffer byte and the contract text equal.

   Load after weatherSky.js, treeIsoRig4.js, treeMaps4.js and treeIsoRig6.js. Then:
     TREE_GLUE6.begin('Assets/_Project/Art/Foliage/Trees6/')
     TREE_GLUE6.species('RedMaple', ['mature'])   -> JSON [{ path, w, h }] of the sheets now held
     TREE_GLUE6.take(path)                        -> that sheet's RGBA (top row first), and lets it go
     TREE_GLUE6.json()                            -> Trees6.json, as the harness writes it */
globalThis.TREE_GLUE6 = (function () {
  const VERSION = 1;
  const CHANNELS = ['albedo', 'mask', 'normal', 'form', 'snow'];
  const DEFAULT_STATE = { full: 'summer', thin: 'leafout', fall: 'fall', bare: 'bare' };
  const LAYOUT = 'rest', ROWS = 1, WIND = 0.5;
  let contract = null, dir = '', held = {};

  function rig() {
    const R = globalThis.TreeRig6;
    if (!R) throw new Error('TREE_GLUE6: load treeIsoRig6.js first');
    return R;
  }

  function begin(outDir) {
    const R = rig();
    dir = String(outDir || 'Art/Foliage/Trees6/').replace(/\/?$/, '/');
    held = {};
    contract = {
      _note: 'Baked by Art/_treeBake6.js from Art/treeIsoRig6.js. Regenerate rather than hand-edit.',
      pass: R.PASS, ppu: R.PPU, scale: R.SCALE, keyline: R.KEYLINE_DEFAULT,
      camera: { name: 'ADR-0006/0022', view: '3/4 from S', elevDeg: R.ELEV, heightScale: +R.CE.toFixed(4), depthScale: +R.SE.toFixed(4) },
      light: { baked: false, bands: R.BANDS, key: R.REF_KEY.map(v => +v.toFixed(4)), note: 'nothing is lit in the albedo; mask R is the band (0 85 170 255) under the afternoon key, for readers that want a baked key' },
      rules: { minShapePx: R.MIN_SHAPE, note: 'no foliage shape smaller than 3 x 3 px; one normal per clump face; binary alpha; no keyline' },
      channels: {
        albedo: 'RGBA, binary alpha, no AA, local colour only (the lit tone of the default state ramp)',
        mask: 'R=key light (banded), G=back rim, B=depth (flat per clump), A=coverage',
        normal: 'view-space normal, R=x G=y-up B=toward camera, one value per clump face',
        form: 'R=clump centre east of the trunk, 128 + true m x 8 · G=clump centre height, true m x 8 · B=material << 4 | self-shadow 0-2 · A=turn order 1-254, 0 = wood',
        snow: 'R=G=B = the cover x 254 at which the pixel turns to snow: 64, 128, 200; 255 never',
      },
      materials: R.MAT_KEYS, palette: R.PALETTE, paletteExtension: R.PALETTE_EXTENSION,
      sheet: { layout: LAYOUT, cols: R.VARIANTS, rows: ROWS, colAxis: 'variant', rowAxis: 'sway frame', swayWind: 0 },
      stages: R.STAGES, states: R.STATES, yearDays: R.YEAR_DAYS, snowWind: R.SNOW_WIND,
      species: {}, trees: {},
    };
    return VERSION;
  }

  function species(key, stages) {
    const R = rig();
    if (!contract) throw new Error('TREE_GLUE6: begin() first');
    const sp = R.byKey[key];
    if (!sp) throw new Error('TREE_GLUE6: unknown species "' + key + '"');
    const mk = R.matKeysOf ? R.matKeysOf(key) : R.MAT_KEYS;   // the ramp table's columns: six, a seventh (fruit) for a species that bears
    const out = [];
    const put = (path, w, h, rgba) => { held[path] = rgba; out.push({ path, w, h }); };
    const rampRows = R.rampRows(key), ramps = {};
    for (const [row, st, v] of rampRows) {
      const r = R.rampOf(key, st, { variant: v }); ramps[row] = {};
      for (const m of mk) if (r[m]) ramps[row][m] = r[m].map(t => R.PALETTE[t]);
    }
    contract.species[key] = { name: sp.name, latin: sp.latin, form: sp.form, evergreen: sp.evergreen, states: sp.states, shapes: sp.shapes, defaultState: DEFAULT_STATE, ramps, rampRows: rampRows.map(r => r[0]), peakVariants: 1 + (sp.peaks || []).length, peakPick: 'variant = floor(frac(u * 4.618) * peakVariants), u the per-tree number; rows named state/N are variant N', year: sp.year, turnDays: sp.turnDays, staggerDays: sp.stagger };
    if (mk !== R.MAT_KEYS) contract.species[key].materials = mk;   // a species that bears fruit: a seventh ramp column, after the six
    {
      const w = mk.length * 4, h = rampRows.length, px = new Uint8ClampedArray(w * h * 4);
      rampRows.map(r => r[0]).forEach((st, y) => mk.forEach((m, mi) => {
        const tones = ramps[st][m]; if (!tones) return;
        tones.forEach((hexc, b) => { const q = (y * w + mi * 4 + b) * 4; px[q] = parseInt(hexc.slice(1, 3), 16); px[q + 1] = parseInt(hexc.slice(3, 5), 16); px[q + 2] = parseInt(hexc.slice(5, 7), 16); px[q + 3] = 255; });
      }));
      put(dir + key + '_ramps.png', w, h, px);
    }
    for (const stage of (stages || R.STAGE_KEYS)) {
      const size = R.STAGES[stage];
      if (typeof size !== 'number') throw new Error('TREE_GLUE6: unknown stage "' + stage + '"');
      const spec = R.sheetSpec(key, size), cw = spec.cell[0], ch = spec.cell[1], W = cw * R.VARIANTS, H = ch * ROWS;
      const id = key + '/' + stage;
      contract.trees[id] = { species: key, stage, metres: spec.metres, trueMetres: spec.trueMetres, cell: spec.cell, pivot: spec.pivot, nearFlarePad: spec.pad, windPad: spec.windPad,
        trunkAnchor: +((ch - spec.pivot[1]) / ch).toFixed(4), sheet: [W, H], fitsUnity2048: W <= 2048 && H <= 2048, shapes: [] };
      for (const shape of sp.shapes) {
        const bufs = {}; for (const c of CHANNELS) bufs[c] = new Uint8ClampedArray(W * H * 4);
        for (let v = 0; v < R.VARIANTS; v++) {
          const fr = R.frame(key, { stage, shape, variant: v, sway: 0, wind: WIND });
          for (const c of CHANNELS) {
            const b = R.channel(fr, c, { state: DEFAULT_STATE[shape] });
            for (let y = 0; y < ch; y++) bufs[c].set(b.subarray(y * cw * 4, (y + 1) * cw * 4), (y * W + v * cw) * 4);
          }
        }
        const stem = dir + key + '_' + stage + '_' + shape;
        for (const c of CHANNELS) put(stem + (c === 'albedo' ? '' : '_' + c) + '.png', W, H, bufs[c]);
        contract.trees[id].shapes.push(shape);
      }
    }
    if (R.clearCache) R.clearCache();
    return JSON.stringify(out);
  }

  function take(path) {
    const b = held[path];
    if (!b) throw new Error('TREE_GLUE6: no sheet held at "' + path + '"');
    delete held[path];
    return b;
  }

  function json() {
    if (!contract) throw new Error('TREE_GLUE6: begin() first');
    return JSON.stringify(contract, null, 1);
  }

  return { VERSION, CHANNELS, begin, species, take, json, held: () => Object.keys(held).length };
})();
