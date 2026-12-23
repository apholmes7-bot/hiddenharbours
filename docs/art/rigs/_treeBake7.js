/* Hidden Harbours — TREE BAKE harness, PASS 7.  Beside _treeBake6.js (pass 6's harness, untouched).
     (0,eval)(await readFile('Art/weatherSky.js'));
     (0,eval)(await readFile('Art/treeIsoRig7.js'));   // pass 7 grows its own trees: nothing older is loaded
     (0,eval)(await readFile('Art/_treeBake7.js'));
     await TREE_BAKE7({ writePng, writeText, log });            // Node: raw RGBA buffers
     await TREE_BAKE7({ createCanvas, saveFile, log });          // the in-editor baker's canvas, as _treeBake6.js

   Per species, habit and SHAPE it writes one sheet per channel: one row, a column a drawing, the rest pose (the wind is the
   shader's).  A habit has its own number of drawings (four mature, two yard, two coast; the dead wood one or two), its own
   cell and its own pivot; every shape of a habit shares them.

     <Key>_<habit>_<shape>.png          albedo   local colour of the shape's default state, NO light
     <Key>_<habit>_<shape>_mask.png     R key light · G back rim · B depth · A coverage           (pass 6's order)
     <Key>_<habit>_<shape>_normal.png   view-space normal, R x · G y-up · B toward camera, one value per leaf
     <Key>_<habit>_<shape>_form.png     R mass east · G mass height · B material << 4 | step << 2 | self-shadow · A turn order
     <Key>_<habit>_<shape>_snow.png     the cover x 254 at which the pixel turns to snow (64 · 128 · 200 · 255 never)
     <Key>_litter.png, _mask, _normal, _form, _snow    a leaf-dropping tree's leaves on the ground, one patch, same channels:
                                a leaf lies once its form A is no more than the step's cut; snow hides it, it never whitens
     <Key>_leaf.png                     its leaf in the air: four frames across, a row a peak colour (8 px cells)
     Snow_clump.png                     snow sliding off a bough: four frames (16 px cells)
     <Key>_ramps.png                    the ramp table: a row per state, 4 tones x 6 materials (24 px wide; 28 for a tree with fruit)

   year: 'two' (the default)   a leaf-dropping tree is baked as `full` and `bare`; every step between them is read from the
                               two by the numbers already in the full sheet's form A (see LEAF_STEPS in Trees7.json)
         'four'                `thin` and `fall` as well, for a reader that swaps whole sheets as pass 6's does today
   shapes: [...]               just those
   falls: false                no litter, leaf or snow sheets (they are also left out when habits or shapes are named)

   Also writes Trees7.json: the placement contract, the channel meanings, the leaf steps, the ground footprints of the dead
   wood, and per species the states, shapes, ramps and the season table.

   opts: { dir, species[], habits[], shapes[], year, falls, channels[], createCanvas, saveFile, writePng, writeText, log } */
globalThis.TREE_BAKE7 = async function (o) {
  o = o || {};
  const R = globalThis.TreeRig7;
  if (!R) throw new Error('TREE_BAKE7: load Art/treeIsoRig7.js first');
  const log = o.log || (() => {}), dir = (o.dir || 'Art/Foliage/Trees7/').replace(/\/?$/, '/');
  const species = o.species || R.SPECIES.map(s => s.key), channels = o.channels || ['albedo', 'mask', 'normal', 'form', 'snow'], year = o.year || 'two';
  if (year !== 'two' && year !== 'four') throw new Error('TREE_BAKE7: year is "two" or "four"');
  for (const s of o.shapes || []) if (R.SHAPES.indexOf(s) < 0) throw new Error('TREE_BAKE7: unknown shape "' + s + '"');
  const writePng = o.writePng || (async (path, w, h, rgba) => {
    if (!o.createCanvas || !o.saveFile) throw new Error('TREE_BAKE7: give writePng, or createCanvas + saveFile');
    const c = o.createCanvas(w, h); c.getContext('2d').putImageData(new ImageData(new Uint8ClampedArray(rgba), w, h), 0, 0); await o.saveFile(path, c);
  });
  const writeText = o.writeText || o.saveFile, DEFAULT_STATE = { full: 'summer', thin: 'leafout', fall: 'fall', bare: 'bare' };

  const contract = {
    _note: 'Baked by Art/_treeBake7.js from Art/treeIsoRig7.js. Regenerate rather than hand-edit.',
    pass: R.PASS, ppu: R.PPU, scale: R.SCALE, keyline: R.KEYLINE_DEFAULT,
    camera: { name: 'ADR-0006/0022', view: '3/4 from S', elevDeg: R.ELEV, heightScale: +R.CE.toFixed(4), depthScale: +R.SE.toFixed(4) },
    light: { baked: false, bands: R.BANDS, key: R.REF_KEY.map(v => +v.toFixed(4)), note: 'nothing is lit in the albedo; mask R is the band (0 85 170 255) under the afternoon key, for readers that want a baked key' },
    rules: { minShapePx: R.MIN_SHAPE, note: 'every leaf piece holds a 2 x 2 px block; one normal per leaf; binary alpha; no keyline; a coast drawing is never mirrored' },
    channels: {
      albedo: 'RGBA, binary alpha, no AA, local colour only (the lit tone of the default state ramp)',
      mask: 'R=key light (banded), G=back rim, B=depth (flat per mass), A=coverage',
      normal: 'view-space normal, R=x G=y-up B=toward camera, one value per leaf',
      form: 'R=mass centre east of the trunk, 128 + true m x 8 · G=mass centre height, true m x 8 · B=material << 4 | step << 2 | self-shadow 0-2 (the top bit is never set) · A=turn order 1-254, 0 = wood',
      snow: 'R=G=B = the cover x 254 at which the pixel turns to snow: 64, 128, 200; 255 never',
    },
    materials: R.MAT_KEYS, palette: R.PALETTE, paletteExtension: R.PALETTE_EXTENSION,
    sheet: { rows: 1, colAxis: 'drawing', year }, habits: R.HABITS, states: R.STATES, yearDays: R.YEAR_DAYS, snowWind: R.SNOW_WIND,
    leafSteps: R.LEAF_STEPS.map(l => ({ name: l.name, cut: l.cut, share: l.share, shadow: l.shadow })),
    leafStepRule: 'at a step, a texel whose full-sheet form A is greater than `cut` is drawn from the full sheet (every channel), any other from the bare sheet; `shadow` is the shape whose alpha casts',
    species: {}, trees: {},
  };

  let files = 0; const over = [];
  for (const key of species) {
    const sp = R.byKey[key];
    if (!sp) throw new Error('TREE_BAKE7: unknown species "' + key + '"');
    const mk = R.matKeysOf(key), rampRows = R.rampRows(key), ramps = {}; for (const [row, st, v] of rampRows) {
      const r = R.rampOf(key, st, { variant: v }); ramps[row] = {}; for (const m of mk) if (r[m]) ramps[row][m] = r[m].map(t => R.PALETTE[t]); }
    const shapes = (o.shapes || (year === 'four' ? sp.shapes : sp.shapes.filter(s => s === 'full' || s === 'bare'))).filter(s => sp.shapes.indexOf(s) >= 0);
    contract.species[key] = { name: sp.name, latin: sp.latin, evergreen: !!sp.evergreen, dead: !!sp.dead, habits: sp.habits, states: sp.states, shapes, defaultState: DEFAULT_STATE, ramps, rampRows: rampRows.map(r => r[0]), peakVariants: 1 + (sp.peaks || []).length,
      peakPick: 'variant = floor(frac(u * 4.618) * peakVariants)', year: sp.year, turnDays: sp.turnDays, stagger: sp.stagger, wind: sp.wind };
    if (mk !== R.MAT_KEYS) contract.species[key].materials = mk;
    { const w = mk.length * 4, h = rampRows.length, px = new Uint8ClampedArray(w * h * 4);
      rampRows.forEach(([row], y) => mk.forEach((m, mi) => { const tones = ramps[row][m]; if (!tones) return; tones.forEach((c, b) => { const q = (y * w + mi * 4 + b) * 4; for (let k = 0; k < 3; k++) px[q + k] = parseInt(c.slice(1 + k * 2, 3 + k * 2), 16); px[q + 3] = 255; }); }));
      await writePng(dir + key + '_ramps.png', w, h, px); files++; }
    for (const habit of sp.habits) {
      if (o.habits && o.habits.indexOf(habit) < 0) continue;
      const spec = R.sheetSpec(key, habit), cw = spec.cell[0], ch = spec.cell[1], id = key + '/' + habit;
      if (!spec.fits) over.push(id + ' ' + spec.w + 'x' + spec.h);
      contract.trees[id] = { species: key, habit, drawings: spec.variants, metres: spec.metres, trueMetres: spec.trueMetres, cell: spec.cell, pivot: spec.pivot, trunkAnchor: spec.trunkAnchor, sheet: [spec.w, spec.h], fits2048: spec.fits, shapes };
      if (sp.dead) contract.trees[id].footprints = Array.from({ length: spec.variants }, (_, v) => R.footprintOf(key, { habit, variant: v }));
      for (const shape of shapes) {
        const bufs = {}; for (const c of channels) bufs[c] = new Uint8ClampedArray(spec.w * spec.h * 4);
        for (let v = 0; v < spec.variants; v++) { const fr = R.frame(key, { habit, shape, variant: v });
          for (const c of channels) { const b = R.cellImage(fr, c, { state: sp.states.indexOf(DEFAULT_STATE[shape]) < 0 ? sp.states[0] : DEFAULT_STATE[shape] }).rgba;
            for (let y = 0; y < ch; y++) bufs[c].set(b.subarray(y * cw * 4, (y + 1) * cw * 4), (y * spec.w + v * cw) * 4); } }
        const stem = dir + key + '_' + habit + '_' + shape;
        for (const c of channels) { await writePng(stem + (c === 'albedo' ? '' : '_' + c) + '.png', spec.w, spec.h, bufs[c]); files++; }
        log(stem + '  ' + spec.variants + ' x ' + cw + 'x' + ch + ' cell · pivot ' + spec.pivot.join(',') + ' · ' + spec.metres + ' m');
      }
    }
  }
  if (o.falls !== false && !o.habits && !o.shapes) {   // what falls: the ground patch and the bits in the air
    contract.falls = { rule: 'a leaf lies on the ground once its form A is no more than the cut of the step litterOn(key, day, u) names: the tree\'s own from its first fall day to the end of winter, nothing from spring on; not drawn where the snow byte says it is under snow; lit as foliage in the ramp row `state`; casts nothing',
      leafCell: R.BIT_CELL, snowCell: R.SNOW_CELL, frames: 4, species: {} };
    for (const key of species) { if (!R.LITTER[key]) continue; const fr = R.litter(key), rows = 1 + (R.byKey[key].peaks || []).length, [w, h] = R.BIT_CELL;
      for (const c of channels) { await writePng(dir + key + '_litter' + (c === 'albedo' ? '' : '_' + c) + '.png', fr.w, fr.h, R.channel(fr, c)); files++; }
      const px = new Uint8ClampedArray(w * 4 * h * rows * 4); for (let v = 0; v < rows; v++) for (let f = 0; f < 4; f++) { const b = R.leafBit(key, f, { variant: v }).rgba; for (let y = 0; y < h; y++) px.set(b.subarray(y * w * 4, (y + 1) * w * 4), ((v * h + y) * w * 4 + f * w) * 4); }
      await writePng(dir + key + '_leaf.png', w * 4, h * rows, px); files++;
      contract.falls.species[key] = { cell: [fr.w, fr.h], pivot: fr.pivot, state: fr.state, leafRows: rows }; }
    const [w, h] = R.SNOW_CELL, px = new Uint8ClampedArray(w * 4 * h * 4); for (let f = 0; f < 4; f++) { const b = R.snowBit(f).rgba; for (let y = 0; y < h; y++) px.set(b.subarray(y * w * 4, (y + 1) * w * 4), (y * w * 4 + f * w) * 4); }
    await writePng(dir + 'Snow_clump.png', w * 4, h, px); files++;
  }
  if (writeText) await writeText(dir + 'Trees7.json', JSON.stringify(contract, null, 1));
  log('— ' + files + ' PNGs + Trees7.json → ' + dir);
  if (over.length) log('!! OVER THE 2048 CAP: ' + over.join(', '));
  return { files, over, contract };
};
