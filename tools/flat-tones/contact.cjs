'use strict';
/* A contact sheet of before | after rows at 1x. node tools/flat-tones/contact.cjs out.png cols spec.json
   spec.json: [[before.png, after.png, x, y, w, h], ...]; rows are laid out `cols` pairs wide. */
const fs = require('fs'), PNG = require('./png.cjs');
const unwrap = v => (v && !Array.isArray(v) && Array.isArray(v.value)) ? v.value : v;   // Windows PowerShell's ConvertTo-Json wraps arrays
const [out, colsArg, specFile] = process.argv.slice(2), cols = +colsArg, spec = unwrap(JSON.parse(fs.readFileSync(specFile, 'utf8'))).map(unwrap);
const gap = 6, pairW = Math.max(...spec.map(s => s[4])) * 2 + gap, rowH = Math.max(...spec.map(s => s[5]));
const rows = Math.ceil(spec.length / cols), OW = cols * pairW + (cols - 1) * gap * 3, OH = rows * rowH + (rows - 1) * gap * 3;
const o = new Uint8ClampedArray(OW * OH * 4).fill(255), cache = new Map();
const load = f => { if (!cache.has(f)) cache.set(f, PNG.decode(fs.readFileSync(f))); return cache.get(f); };
spec.forEach(([a, b, x0, y0, w, h], n) => {
  const ox = (n % cols) * (pairW + gap * 3), oy = ((n / cols) | 0) * (rowH + gap * 3);
  [a, b].forEach((f, k) => {
    const im = load(f), bx = ox + k * (w + gap);
    for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) {
      const i = ((y0 + y) * im.w + x0 + x) * 4; let c = [im.rgba[i], im.rgba[i + 1], im.rgba[i + 2], im.rgba[i + 3]];
      if (c[3] < 128) c = ((x >> 2) + (y >> 2)) & 1 ? [58, 60, 68] : [70, 72, 80];
      const j = ((oy + y) * OW + bx + x) * 4; o[j] = c[0]; o[j + 1] = c[1]; o[j + 2] = c[2]; o[j + 3] = 255;
    }
  });
});
fs.writeFileSync(out, PNG.encode(OW, OH, o));
