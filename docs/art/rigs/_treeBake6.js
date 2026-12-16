/* Hidden Harbours — TREE BAKE harness, PASS 6.  Beside _treeBake.js (pass 3's harness, untouched).
     (0,eval)(await readFile('Art/treeIsoRig4.js'));   // pass 6 takes its tree forms from the live rig
     (0,eval)(await readFile('Art/treeMaps4.js'));     // ... and its leaves and their traced shadow from the live rig's maps
     (0,eval)(await readFile('Art/treeIsoRig6.js'));
     (0,eval)(await readFile('Art/_treeBake6.js'));
     await TREE_BAKE6({ writePng, writeText, log });            // Node: raw RGBA buffers
     await TREE_BAKE6({ createCanvas, saveFile, log });          // the in-editor baker's canvas, as _treeBake.js

   Per species, stage and SHAPE (full · thin · fall · bare; an evergreen has full only) it writes one sheet per
   channel. Default layout 'rest': 4 variant columns x 1 row, the rest pose — what the game ships today (the wind
   is the shader's). Layout 'sway': 4 variant columns x 4 sway rows, pass 3's layout, row 0 the rest pose.

     <Key>_<stage>_<shape>.png          albedo   local colour of the shape's default state, NO light
     <Key>_<stage>_<shape>_mask.png     R key light · G back rim · B depth · A coverage           (unchanged order)
     <Key>_<stage>_<shape>_normal.png   view-space normal, R x · G y-up · B toward camera, one value per face
     <Key>_<stage>_<shape>_form.png     NEW  R clump east · G clump height · B material << 4 | self-shadow · A turn order
     <Key>_<stage>_<shape>_snow.png     the cover x 254 at which the pixel turns to snow (64 · 128 · 200 · 255 never)
     <Key>_ramps.png                    NEW  the ramp table: a row per state, 4 tones x 6 materials (24 px wide; 7 and 28 px for a species that bears fruit)
   Optional channels 'wind' and 'phase' (pass 4's encodings, flat per clump) bake on request; pass 6 does not need
   them, the same numbers come out of form R, G, A and mask B.

   Also writes Trees6.json: the placement contract (cell, pivot, true metres, sheet layout, camera and rule
   constants), the channel meanings, and per species the states, shapes, ramps and the season table.

   opts: { dir, species[], stages[], shapes[], channels[], layout, wind, createCanvas, saveFile, writePng, writeText, log } */
globalThis.TREE_BAKE6 = async function (o) {
  o = o || {};
  const R = globalThis.TreeRig6;
  if (!R) throw new Error('TREE_BAKE6: load Art/treeIsoRig6.js first');
  const log = o.log || (() => {}), dir = (o.dir || 'Art/Foliage/Trees6/').replace(/\/?$/, '/');
  const species = o.species || R.SPECIES.map(s => s.key), stages = o.stages || R.STAGE_KEYS;
  const channels = o.channels || ['albedo', 'mask', 'normal', 'form', 'snow'];
  const layout = o.layout || 'rest', rows = layout === 'sway' ? R.SWAY : 1, wind = o.wind == null ? 0.5 : o.wind;
  if (layout !== 'rest' && layout !== 'sway') throw new Error('TREE_BAKE6: layout is "rest" or "sway"');
  const writePng = o.writePng || (async (path, w, h, rgba) => {
    if (!o.createCanvas || !o.saveFile) throw new Error('TREE_BAKE6: give writePng, or createCanvas + saveFile');
    const c = o.createCanvas(w, h); c.getContext('2d').putImageData(new ImageData(new Uint8ClampedArray(rgba), w, h), 0, 0); await o.saveFile(path, c);
  });
  const writeText = o.writeText || o.saveFile;
  const DEFAULT_STATE = { full: 'summer', thin: 'leafout', fall: 'fall', bare: 'bare' };

  const contract = {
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
    sheet: { layout, cols: R.VARIANTS, rows, colAxis: 'variant', rowAxis: 'sway frame', swayWind: layout === 'sway' ? wind : 0 },
    stages: R.STAGES, states: R.STATES, yearDays: R.YEAR_DAYS, snowWind: R.SNOW_WIND,
    species: {}, trees: {},
  };

  let files = 0; const over = [];
  for (const key of species) {
    const sp = R.byKey[key];
    if (!sp) throw new Error('TREE_BAKE6: unknown species "' + key + '"');
    const mk = R.matKeysOf ? R.matKeysOf(key) : R.MAT_KEYS;   // the ramp table's columns: six, a seventh (fruit) for a species that bears
    const rampRows = R.rampRows(key), ramps = {}; for (const [row, st, v] of rampRows) {   // not `rows`: that is the sheet's row count
      const r = R.rampOf(key, st, { variant: v }); ramps[row] = {}; for (const m of mk) if (r[m]) ramps[row][m] = r[m].map(t => R.PALETTE[t]); }
    contract.species[key] = { name: sp.name, latin: sp.latin, form: sp.form, evergreen: sp.evergreen, states: sp.states, shapes: sp.shapes, defaultState: DEFAULT_STATE, ramps, rampRows: rampRows.map(r => r[0]), peakVariants: 1 + (sp.peaks || []).length, peakPick: 'variant = floor(frac(u * 4.618) * peakVariants), u the per-tree number; rows named state/N are variant N', year: sp.year, turnDays: sp.turnDays, staggerDays: sp.stagger };
    if (mk !== R.MAT_KEYS) contract.species[key].materials = mk;   // a species that bears fruit: a seventh ramp column, after the six
    // the ramp table: rows = states (in sp.states order), then each extra peak variant (R.rampRows), columns = material x 4 tones
    { const w = mk.length * 4, h = rampRows.length, px = new Uint8ClampedArray(w * h * 4);
      rampRows.map(r => r[0]).forEach((st, y) => mk.forEach((m, mi) => { const tones = ramps[st][m]; if (!tones) return; tones.forEach((hexc, b) => { const q = (y * w + mi * 4 + b) * 4; px[q] = parseInt(hexc.slice(1, 3), 16); px[q + 1] = parseInt(hexc.slice(3, 5), 16); px[q + 2] = parseInt(hexc.slice(5, 7), 16); px[q + 3] = 255; }); }));
      await writePng(dir + key + '_ramps.png', w, h, px); files++; }
    for (const stage of stages) {
      const size = R.STAGES[stage], spec = R.sheetSpec(key, size), cw = spec.cell[0], ch = spec.cell[1], W = cw * R.VARIANTS, H = ch * rows;
      if (W > 2048 || H > 2048) over.push(key + '/' + stage + ' ' + W + 'x' + H);
      const id = key + '/' + stage;
      contract.trees[id] = { species: key, stage, metres: spec.metres, trueMetres: spec.trueMetres, cell: spec.cell, pivot: spec.pivot, nearFlarePad: spec.pad, windPad: spec.windPad,
        trunkAnchor: +((ch - spec.pivot[1]) / ch).toFixed(4), sheet: [W, H], fitsUnity2048: W <= 2048 && H <= 2048, shapes: [] };
      for (const shape of (o.shapes || sp.shapes)) {
        if (sp.shapes.indexOf(shape) < 0) continue;
        const bufs = {}; for (const c of channels) bufs[c] = new Uint8ClampedArray(W * H * 4);
        for (let v = 0; v < R.VARIANTS; v++) for (let f = 0; f < rows; f++) {
          const fr = R.frame(key, { stage, shape, variant: v, sway: f, wind });
          for (const c of channels) { const b = R.channel(fr, c, { state: DEFAULT_STATE[shape] });
            for (let y = 0; y < ch; y++) bufs[c].set(b.subarray(y * cw * 4, (y + 1) * cw * 4), ((f * ch + y) * W + v * cw) * 4); }
        }
        const stem = dir + key + '_' + stage + '_' + shape;
        for (const c of channels) { await writePng(stem + (c === 'albedo' ? '' : '_' + c) + '.png', W, H, bufs[c]); files++; }
        contract.trees[id].shapes.push(shape);
        log(stem + '  ' + cw + 'x' + ch + ' cell · pivot ' + spec.pivot.join(',') + ' · ' + spec.metres + ' m');
      }
    }
  }
  if (writeText) await writeText(dir + 'Trees6.json', JSON.stringify(contract, null, 1));
  log('— ' + files + ' PNGs + Trees6.json → ' + dir);
  if (over.length) log('!! OVER THE 2048 CAP: ' + over.join(', '));
  return { files, over, contract };
};
