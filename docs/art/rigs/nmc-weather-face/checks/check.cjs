'use strict';
/* Checks the committed weather face bake against the kit and the key scene record. Node built-ins only.
     node docs/art/rigs/nmc-weather-face/checks/check.cjs */
const assert = require('node:assert/strict'), fs = require('node:fs'), path = require('node:path');
const R = require('./rows.cjs'), png = require('./png.cjs'), {frames, SHEET_PREFIX} = require('./bake.cjs');
const RETIRED_OUTLINE = [0x1a, 0x1c, 0x22];
const todayText = R.lf(path.join(R.ROOT, R.TODAY)), today = JSON.parse(todayText);
const contract = JSON.parse(fs.readFileSync(path.join(R.ROOT, R.CONTRACT), 'utf8'));
const ctx = R.loadKit(), SP = ctx.NmcSetPieces, sky = ctx.WeatherSky.at(today.bake.sky), rows = R.rows();

assert.equal(today.kit.version, SP.VERSION);
today.kit.scripts.forEach((s, i) => { assert.equal(s.path, R.SCRIPTS[i]); assert.equal(s.sha256Lf, R.sha(R.lf(path.join(R.KIT, s.path))), s.path + ' changed since the bake'); });
assert.equal(contract.todaySha256Lf, R.sha(todayText));
assert.deepEqual(today.bake, R.BAKE);
assert.deepEqual(today.pieces.map(p => p.id), rows.map(r => r.id), 'the today file lists the record rows, in order');
assert.deepEqual(contract.pieces.map(p => p.id), rows.map(r => r.id));
console.log('PASS: today and contract name the record\'s ' + rows.length + ' set-piece rows; kit scripts and today hash match');

let edge = 0, cells = 0;
rows.forEach((row, i) => {
  const t = today.pieces[i], c = contract.pieces[i];
  assert.equal(t.key, row.piece); assert.equal(c.key, row.piece); assert.equal(c.sheet, SHEET_PREFIX + row.piece);
  assert.deepEqual(t.options, row.options); assert.equal(c.optionsJson, JSON.stringify(row.options));
  assert.equal(t.kindId, SP.PIECES[row.piece].id);
  assert.deepEqual(t.gameplay, JSON.parse(JSON.stringify(SP.gameplay(row.piece, row.options))), row.id + ' gameplay');
  const sidecar = JSON.parse(fs.readFileSync(path.resolve(__dirname, '../gameplay', row.id + '.gameplay.json'), 'utf8'));
  assert.deepEqual(sidecar, t.gameplay, row.id + ' sidecar');
  const image = png.decode(fs.readFileSync(path.join(R.ROOT, R.SHEETS, c.sheet + '.png')));
  assert.equal(image.w, c.sheetW); assert.equal(image.h, c.sheetH);
  assert.equal(c.sheetW, c.cols * c.cellW); assert.equal(c.sheetH, c.rows * c.cellH);
  assert.ok(c.sheetW <= R.BAKE.importSizeCap && c.sheetH <= R.BAKE.importSizeCap);
  const baked = frames(SP, sky, row);
  assert.deepEqual(c.frames, baked.map(b => b.frame), row.id + ' frames');
  assert.ok(c.frames.some(f => f.rigDir === row.dir), row.id + ': the row\'s facing is on the sheet');
  const seen = new Uint8Array(image.w * image.h);
  baked.forEach(({render: r, frame: f}) => {
    const cx = (f.cell % c.cols) * c.cellW, cy = Math.floor(f.cell / c.cols) * c.cellH;
    assert.ok(f.pivotX >= 0 && f.pivotX < c.cellW && f.pivotY >= 0 && f.pivotY < c.cellH, row.id + ' pivot inside its cell');
    const alpha = (x, y) => x < 0 || y < 0 || x >= r.w || y >= r.h ? 0 : r.rgba[(y * r.w + x) * 4 + 3];
    for (let y = 0; y < r.h; y++) for (let x = 0; x < r.w; x++) {
      if (!alpha(x, y)) continue;
      const dx = cx + x - f.cropX, dy = cy + y - f.cropY, s = (y * r.w + x) * 4, d = (dy * image.w + dx) * 4;
      assert.ok(dx >= cx && dx < cx + c.cellW && dy >= cy && dy < cy + c.cellH, row.id + ' ink inside its cell');
      for (let k = 0; k < 4; k++) assert.equal(image.rgba[d + k], k === 3 ? 255 : r.rgba[s + k], row.id + ' pixel');
      seen[dy * image.w + dx] = 1;
      if (alpha(x - 1, y) && alpha(x + 1, y) && alpha(x, y - 1) && alpha(x, y + 1)) continue;
      edge++;
      assert.ok(!RETIRED_OUTLINE.every((v, k) => r.rgba[s + k] === v), row.id + ': the retired outline colour on a silhouette edge');
    }
    cells++;
  });
  for (let p = 0; p < seen.length; p++) {
    assert.ok(image.rgba[p * 4 + 3] === 0 || image.rgba[p * 4 + 3] === 255, row.id + ': soft alpha on the sheet');
    assert.equal(image.rgba[p * 4 + 3] !== 0, seen[p] === 1, row.id + ': ink on the sheet the kit did not draw');
  }
});
console.log('PASS: ' + cells + ' cells match the kit\'s own render pixel for pixel; hard alpha; ' + edge +
  ' silhouette pixels, none the retired outline colour; pivots and ink inside their cells; sidecars match');
