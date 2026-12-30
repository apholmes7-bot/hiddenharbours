/* coast-11: the game's own relight, in Node, for the sheets and the checks. A port of CliffPxRelight in
   HiddenHarboursCliffFace.shader (index + normal + mask + colour table), plus a flat grade for the hour. It is
   for LOOKING; the game's shader is the truth, and the live extras (wet foot, weed, tide marks) are not here. */
'use strict';
const nrm = (v) => { const L = Math.hypot(...v); return v.map(q => q / L); };
/* a sun is given in the face's own frame: x along, y DOWN the face, z out of it, as the kit's key is */
const HOURS = {
  key: { sun: nrm([-.55, -.66, .52]), grade: [1, 1, 1] },
  noon: { sun: nrm([-.55, -.66, .52]), grade: [1, 1, 1] },
  sunset: { sun: nrm([-.86, -.22, .46]), grade: [1.04, .80, .62] },
  night: { sun: null, grade: [.42, .50, .72] },
};
const clamp = (v, a, b) => v < a ? a : v > b ? b : v;
/* lut: {w: 8, h: 32, d}; o: {hour, slope (degrees), z: read every z-th texel} -> image */
function drawFace(ch, W, H, lut, o) {
  o = o || {}; const hr = HOURS[o.hour || 'key'], z = o.z || 1, w = W / z, h = H / z, out = { w, h, d: new Uint8ClampedArray(w * h * 4) };
  const th = (90 - (o.slope || 90)) * Math.PI / 180, ct = Math.cos(th), st = Math.sin(th), K = nrm([-.55, -.66, .52]);
  const tip = (v) => [v[0], v[1] * ct + v[2] * st, -v[1] * st + v[2] * ct], KEY = tip(K), S = hr.sun ? tip(hr.sun) : null;
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) {
    const i = (y * z * W + x * z) * 4, j = (y * w + x) * 4;
    let row = ch._index[i], band = ch._index[i + 1]; const rock = ch._index[i + 2] > 127;
    const nx = ch._normal[i] / 127.5 - 1, ny = -(ch._normal[i + 1] / 127.5 - 1), nz = ch._normal[i + 2] / 127.5 - 1;
    const bk = nx * KEY[0] + ny * KEY[1] + nz * KEY[2], ndl = S ? nx * S[0] + ny * S[1] + nz * S[2] : 0;
    if (ndl > .74) band++; else if (ndl < .40) band--;
    if (rock) {
      const sh = bk > .02 ? clamp((1 - clamp(ch._mask[i] / 255 / bk, 0, 1)) / .78, 0, 1) : 0, base = row - row % 6;
      row = base + clamp(row % 6 - (S ? (sh > .85 ? 2 : sh > .45 ? 1 : 0) : 0), 0, 5);
    }
    band = clamp(band, 0, 4);
    const p = (row * lut.w + band) * 4;
    for (let c = 0; c < 3; c++) out.d[j + c] = lut.d[p + c] * hr.grade[c];
    out.d[j + 3] = 255;
  }
  return out;
}
/* the colours the index names, with no light on them */
function drawIndex(ch, W, H, lut, z) {
  z = z || 1; const w = W / z, h = H / z, out = { w, h, d: new Uint8ClampedArray(w * h * 4) };
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) {
    const i = (y * z * W + x * z) * 4, j = (y * w + x) * 4, p = (ch._index[i] * lut.w + ch._index[i + 1]) * 4;
    out.d[j] = lut.d[p]; out.d[j + 1] = lut.d[p + 1]; out.d[j + 2] = lut.d[p + 2]; out.d[j + 3] = 255;
  }
  return out;
}
const grade = (im, hour) => { const g = HOURS[hour].grade, d = new Uint8ClampedArray(im.d); for (let i = 0; i < d.length; i += 4) for (let c = 0; c < 3; c++) d[i + c] = im.d[i + c] * g[c]; return { w: im.w, h: im.h, d }; };
module.exports = { HOURS, drawFace, drawIndex, grade, nrm };
