'use strict';
/* Bakes the weather face's set pieces at their rows' own options. Node built-ins only; no browser, no editor.
     node docs/art/rigs/nmc-weather-face/checks/bake.cjs
   Writes the today file, one sheet per row, the contract and one gameplay sidecar per row. */
const fs = require('node:fs'), path = require('node:path');
const R = require('./rows.cjs'), png = require('./png.cjs');
const SHEET_PREFIX = 'WeatherFace_';

function frames(SP, sky, row) {
  const out = [];
  for (let cell = 0; cell < R.BAKE.facings; cell++) {
    const rigDir = (R.BAKE.facings - cell) % R.BAKE.facings;
    const r = SP.render(row.piece, rigDir, Object.assign({sky, lit: R.BAKE.lit, outline: R.BAKE.outline}, row.options));
    let x0 = r.px, x1 = r.px, y0 = r.py, y1 = r.py, opaque = 0;
    for (let y = 0; y < r.h; y++) for (let x = 0; x < r.w; x++) {
      const a = r.rgba[(y * r.w + x) * 4 + 3];
      if (!a) continue;
      if (a !== 255) throw new Error(row.id + ': a soft-edged pixel at facing ' + rigDir);
      opaque++; x0 = Math.min(x0, x); x1 = Math.max(x1, x); y0 = Math.min(y0, y); y1 = Math.max(y1, y);
    }
    if (!opaque) throw new Error(row.id + ': empty frame at facing ' + rigDir);
    out.push({render: r, frame: {cell, rigDir, heading: -1, cropX: x0, cropY: y0, pivotX: r.px - x0, pivotY: r.py - y0,
      nativeW: r.w, nativeH: r.h, nativePivotX: r.px, nativePivotY: r.py, opaque}, inkW: x1 - x0 + 1, inkH: y1 - y0 + 1});
  }
  return out;
}
function sheet(row, baked) {
  const n = baked.length, cellW = Math.max(...baked.map(b => b.inkW)), cellH = Math.max(...baked.map(b => b.inkH));
  let cols = 0;
  for (let c = n; c >= 1; c--) if (n % c === 0 && c * cellW <= R.BAKE.importSizeCap && n / c * cellH <= R.BAKE.importSizeCap) { cols = c; break; }
  if (!cols) throw new Error(row.id + ': cells of ' + cellW + 'x' + cellH + ' exceed the import cap');
  const rows = n / cols, w = cols * cellW, h = rows * cellH, rgba = new Uint8Array(w * h * 4);
  baked.forEach(({render: r, frame: f}, i) => {
    const ox = (i % cols) * cellW - f.cropX, oy = Math.floor(i / cols) * cellH - f.cropY;
    for (let y = 0; y < r.h; y++) for (let x = 0; x < r.w; x++) {
      const s = (y * r.w + x) * 4;
      if (!r.rgba[s + 3]) continue;
      const d = ((oy + y) * w + ox + x) * 4;
      rgba[d] = r.rgba[s]; rgba[d + 1] = r.rgba[s + 1]; rgba[d + 2] = r.rgba[s + 2]; rgba[d + 3] = 255;
    }
  });
  return {cellW, cellH, cols, rows, w, h, rgba};
}
function bake() {
  const ctx = R.loadKit(), SP = ctx.NmcSetPieces, sky = ctx.WeatherSky.at(R.BAKE.sky), rows = R.rows();
  const pieces = rows.map(row => ({key: row.piece, id: row.id, kindId: SP.PIECES[row.piece].id, scene: 'keyscene.nmc_weather_face',
    sceneEntry: row.index, rowDir: row.dir, options: row.options, gameplay: SP.gameplay(row.piece, row.options), variants: []}));
  const today = {schema: 'hidden-harbours/nmc-set-pieces-today@1',
    note: 'The weather face rows at their own options, one sheet per row. Gameplay blocks are the kit output, unchanged.',
    kit: {folder: 'docs/art/rigs/nmc-set-pieces-kit', global: 'NmcSetPieces', version: SP.VERSION,
      scripts: R.SCRIPTS.map(file => ({path: file, sha256Lf: R.sha(R.lf(path.join(R.KIT, file)))}))},
    scenes: [{id: 'keyscene.nmc_weather_face', file: R.RECORD}], bake: R.BAKE, leftOut: [], pieces};
  const todayText = JSON.stringify(today, null, 1) + '\n';
  const folder = path.join(R.ROOT, R.SHEETS), sidecars = path.resolve(__dirname, '../gameplay');
  fs.mkdirSync(folder, {recursive: true}); fs.mkdirSync(sidecars, {recursive: true});
  fs.writeFileSync(path.join(R.ROOT, R.TODAY), todayText);
  const contract = {schema: 'hidden-harbours/nmc-set-pieces-contract@1', importSizeCap: R.BAKE.importSizeCap, facings: R.BAKE.facings,
    pieces: [], kitVersion: SP.VERSION, todaySha256Lf: R.sha(Buffer.from(todayText)), skyJson: JSON.stringify(R.BAKE.sky),
    bakedLit: R.BAKE.lit, outline: R.BAKE.outline, pixelsPerMetre: R.PIXELS_PER_METRE, elevationDeg: R.ELEVATION_DEG};
  rows.forEach((row, i) => {
    const baked = frames(SP, sky, row), s = sheet(row, baked), name = SHEET_PREFIX + row.piece;
    fs.writeFileSync(path.join(folder, name + '.png'), png.encode(s.w, s.h, s.rgba));
    contract.pieces.push({key: row.piece, id: row.id, sheet: name, cells: baked.length, headings: 0, cellW: s.cellW, cellH: s.cellH,
      cols: s.cols, rows: s.rows, sheetW: s.w, sheetH: s.h, frames: baked.map(b => b.frame),
      optionsJson: JSON.stringify(row.options), variants: []});
    fs.writeFileSync(path.join(sidecars, row.id + '.gameplay.json'), JSON.stringify(pieces[i].gameplay, null, 1) + '\n');
    console.log(row.id + ' ' + s.w + 'x' + s.h + ' cell ' + s.cellW + 'x' + s.cellH);
  });
  fs.writeFileSync(path.join(R.ROOT, R.CONTRACT), JSON.stringify(contract, null, 1) + '\n');
  console.log('BAKED ' + rows.length + ' sheets');
}
if (require.main === module) bake();
module.exports = {frames, SHEET_PREFIX};
