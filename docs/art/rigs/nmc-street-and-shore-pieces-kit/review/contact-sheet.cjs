'use strict';
/* contact-sheet.cjs: every piece of this kit at 1 px = 1 px, on mid-green (left panel) and mid-grey (right panel), by day and by night.
   Node 18+, built-ins only.   node docs/art/rigs/nmc-street-and-shore-pieces-kit/review/contact-sheet.cjs
   Writes review/contact-sheet.png: the day sheet on top, the night sheet under it (a dark rule between). Each sheet's rows, top to bottom:
     1-10   the vehicles (pickup crew red, silver; pickup work white, green; van white, blue; sedan tan, teal; crossover copper, silver),
            each facing N, E, S, W left to right
     11-19  the boats (town dory hauled; buff dory moored, hauled; plank skiff moored, hauled; aluminium skiff moored, hauled; work skiff
            moored, hauled), each facing N, E, S, W
     20     the bluff: rocks A B C D E and the stair face
     21-24  the Falls: water frames 0 to 7, two to a row, each laid over the rock
   Day is the bake's sky (14:00); night is 22:30, cloud 0.05, need 1 (the pieces' own night render: nothing is lit). The Falls' water has
   no night picture of its own (it takes the scene's night lighting): its night row darkens the day water by the rock's own night to
   day ratio and shows the wet rock as the night rock, wet, as a preview only. The sheets are previews: the sprites are the bake's. */
const fs = require('fs'), path = require('path');
const KIT = path.resolve(__dirname, '..'), H = require(KIT + '/lib/host.cjs'), LOOK = require(KIT + '/lib/look.cjs'), BK = require(KIT + '/bake.cjs'), FA = require(KIT + '/falls.cjs');
const BG = { green: [111, 138, 90], grey: [128, 128, 128] }, GAP = 8, PAD = 12;
function sheet(ctx, night, falls) {
  const P = BK.plan(ctx), rows = [];
  for (const p of P.filter(q => q.group !== 'Bluff')) rows.push(p.facings.map(f => BK.shot(ctx, p, BK.FACE[f], night)));
  rows.push(P.filter(q => q.group === 'Bluff').map(p => BK.shot(ctx, p, BK.FACE[p.facings[0]], night)));
  // the Falls: each frame over the rock (night: the rock's night render and the water scaled by the rock's night to day ratio)
  const R = falls.rock, sp = ctx.NmcSetPieces, sky = ctx.WeatherSky.at(night ? BK.NIGHT : BK.DAY);
  const rr = sp.render(R.piece.piece, R.dir, Object.assign({ sky, lit: 0, outline: false }, night ? { need: 1 } : {}, R.opts)), rf = { w: rr.w, h: rr.h, rgba: new Uint8ClampedArray(rr.rgba), fr: rr.frame }; LOOK.flatten(rf);
  let sd = [0, 0, 0], sn = [0, 0, 0]; for (let i = 0; i < rr.w * rr.h; i++) if (rf.rgba[i * 4 + 3]) for (let k = 0; k < 3; k++) { sn[k] += rf.rgba[i * 4 + k]; sd[k] += R.flat.rgba[i * 4 + k]; }
  const tones = new Set(Object.values(FA.TONES).map(c => c[0] << 16 | c[1] << 8 | c[2]));
  const lum = (night ? (sn[0] + sn[1] + sn[2]) / (sd[0] + sd[1] + sd[2]) : 1), ratio = [lum, lum, lum], frs = [];
  for (const fr of falls.frames) { const W = falls.w, Hh = falls.h, o = new Uint8Array(W * Hh * 4);
    for (let y = 0; y < Hh; y++) for (let x = 0; x < W; x++) { const i = y * W + x, rx = x - falls.rockAt[0] + R.crop.x0, ry = y - falls.rockAt[1] + R.crop.y0;
      const onRock = rx >= 0 && ry >= 0 && rx < rr.w && ry < rr.h && rf.rgba[(ry * rr.w + rx) * 4 + 3], isTone = tones.has(fr[i * 4] << 16 | fr[i * 4 + 1] << 8 | fr[i * 4 + 2]);
      if (fr[i * 4 + 3] && !isTone && onRock && night) { const c = FA.WET([rf.rgba[(ry * rr.w + rx) * 4], rf.rgba[(ry * rr.w + rx) * 4 + 1], rf.rgba[(ry * rr.w + rx) * 4 + 2]]); o[i * 4] = c[0]; o[i * 4 + 1] = c[1]; o[i * 4 + 2] = c[2]; o[i * 4 + 3] = 255; }   // wet rock: the night rock, wet
      else if (fr[i * 4 + 3]) { for (let k = 0; k < 3; k++) o[i * 4 + k] = Math.round(fr[i * 4 + k] * ratio[k]); o[i * 4 + 3] = 255; }
      else if (rx >= 0 && ry >= 0 && rx < rr.w && ry < rr.h && rf.rgba[(ry * rr.w + rx) * 4 + 3]) o.set(rf.rgba.subarray((ry * rr.w + rx) * 4, (ry * rr.w + rx) * 4 + 4), i * 4); }
    frs.push({ w: W, h: Hh, rgba: o }); }
  for (let k = 0; k < frs.length; k += 2) rows.push(frs.slice(k, k + 2));
  const rowW = rows.map(r => r.reduce((a, s) => a + s.w, 0) + GAP * (r.length - 1)), rowH = rows.map(r => Math.max(...r.map(s => s.h)));
  const pw = Math.max(...rowW) + 2 * PAD, ph = rowH.reduce((a, b) => a + b, 0) + GAP * (rows.length - 1) + 2 * PAD, W = 2 * pw, Hh = ph, out = new Uint8Array(W * Hh * 4);
  ['green', 'grey'].forEach((bg, b) => { const c = BG[bg];
    for (let y = 0; y < Hh; y++) for (let x = 0; x < pw; x++) { const i = (y * W + x + b * pw) * 4; out[i] = c[0]; out[i + 1] = c[1]; out[i + 2] = c[2]; out[i + 3] = 255; }
    let y0 = PAD; rows.forEach((r, n) => { let x0 = b * pw + PAD;
      for (const s of r) { const oy = y0 + rowH[n] - s.h;
        for (let y = 0; y < s.h; y++) for (let x = 0; x < s.w; x++) { const si = (y * s.w + x) * 4; if (!s.rgba[si + 3]) continue; out.set(s.rgba.subarray(si, si + 4), ((oy + y) * W + x0 + x) * 4); }
        x0 += s.w + GAP; }
      y0 += rowH[n] + GAP; }); });
  return { w: W, h: Hh, rgba: out }; }
if (require.main === module) { const ctx = H.load(), falls = FA.frames(ctx), d = sheet(ctx, false, falls), n = sheet(ctx, true, falls), RULE = 6, W = Math.max(d.w, n.w), Hh = d.h + RULE + n.h, o = new Uint8Array(W * Hh * 4);
  for (let i = 0; i < W * Hh; i++) { o[i * 4] = 40; o[i * 4 + 1] = 40; o[i * 4 + 2] = 44; o[i * 4 + 3] = 255; }
  [[d, 0], [n, d.h + RULE]].forEach(([s, y0]) => { for (let y = 0; y < s.h; y++) o.set(s.rgba.subarray(y * s.w * 4, (y + 1) * s.w * 4), ((y + y0) * W) * 4); });
  const f = path.join(__dirname, 'contact-sheet.png'); fs.writeFileSync(f, H.png(W, Hh, o)); console.log('WROTE ' + f + '  ' + W + 'x' + Hh); }
module.exports = { sheet };
