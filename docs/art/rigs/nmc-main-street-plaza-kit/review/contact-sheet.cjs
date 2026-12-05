'use strict';
/* contact-sheet.cjs: the review sheets, so the look can be judged without Unity.
     node docs/art/rigs/nmc-main-street-plaza-kit/review/contact-sheet.cjs [outDir]
   Per scene it writes three PNGs (default: this folder), each drawing every picture of the scene twice, on mid-grey above and
   on the scene's ground tone below, at 1 texel = 1 pixel:
     <scene>-after.png    what the bake writes
     <scene>-before.png   the same models before the 12-05 look rules were applied: the small font grown to 2, 3 and 5 px texels,
                          the dotted textures, and no flat-tone pass
     <scene>-night.png    a preview only: each day picture darkened, with its night picture (warm glass) and its glow picture (lit signs) over it.
                          The game does the darkening and lights each lamp; neither is baked.
   Node 18+, built-ins only. */
const fs = require('fs'), path = require('path');
const H = require('../lib/host.cjs'), P = require('../lib/plan.cjs'), D = require('../lib/draw.cjs');
/* the preview's darkening of a day pixel at night (the game's own night tint is not this kit's to set) */
const DARK = [0.3, 0.34, 0.45];
const OUT = path.resolve(process.argv[2] || __dirname), GREY = [128, 128, 128], GROUND = { nmcMainStreet: [154, 149, 138], nmcPlaza: [86, 87, 90] }, NIGHTBG = [[40, 44, 52], [24, 27, 33]], W = 2000, GAP = 10, LABEL = 10;
function sheet(ctx, cells, tones) { const FONT = ctx.NmcStores.FONT, pos = []; let x = GAP, y = GAP, rowH = 0;
  for (const c of cells) { const cw = Math.max(c.w, c.label.length * 6), chh = c.h + LABEL; if (x + cw + GAP > W) { x = GAP; y += rowH + GAP; rowH = 0; } pos.push([x, y]); x += cw + GAP; rowH = Math.max(rowH, chh); }
  const half = y + rowH + GAP, Hh = half * tones.length, buf = new Uint8Array(W * Hh * 4);
  tones.forEach((t, k) => { for (let i = W * half * k; i < W * half * (k + 1); i++) { buf[i * 4] = t[0]; buf[i * 4 + 1] = t[1]; buf[i * 4 + 2] = t[2]; buf[i * 4 + 3] = 255; } });
  const dot = (X, Y, c) => { if (X < 0 || Y < 0 || X >= W || Y >= Hh) return; const d = (Y * W + X) * 4; buf[d] = c[0]; buf[d + 1] = c[1]; buf[d + 2] = c[2]; };
  tones.forEach((t, k) => cells.forEach((c, i) => { const [px, py] = pos[i], oy = py + half * k, lum = t[0] + t[1] + t[2] > 300 ? [30, 30, 30] : [215, 215, 215];
    if (c.rgba) { for (let yy = 0; yy < c.h; yy++) for (let xx = 0; xx < c.w; xx++) { const s = (yy * c.w + xx) * 4; if (c.rgba[s + 3]) dot(px + xx, oy + yy, [c.rgba[s], c.rgba[s + 1], c.rgba[s + 2]]); } }
    else { for (let xx = 0; xx < c.w; xx += 2) { dot(px + xx, oy, lum); dot(px + xx, oy + c.h - 1, lum); } for (let yy = 0; yy < c.h; yy += 2) { dot(px, oy + yy, lum); dot(px + c.w - 1, oy + yy, lum); } }
    [...c.label.toUpperCase()].forEach((ch, n) => { const g = FONT[ch] || FONT['-']; for (let r = 0; r < 7; r++) for (let q = 0; q < 5; q++) if ((g[r] >> (4 - q)) & 1) dot(px + n * 6 + q, oy + c.h + 2 + r, lum); }); }));
  return { w: W, h: Hh, rgba: buf }; }
function main() { fs.mkdirSync(OUT, { recursive: true }); const ctx = H.load(), old = H.load(['nmc-main-street-plaza-kit/lib/lookRules.js']), pl = P.plan(ctx), cache = new Map();
  const draw = (v, o, key) => { const k = v.name + key; if (!cache.has(k)) cache.set(k, D.render(o.old ? old : ctx, v, o)); return cache.get(k); };
  for (const sc of pl.scenes) { const vs = [...pl.variants.values()].filter(v => v.scenes.has(sc.key)), after = [], before = [], night = [];
    for (const v of vs) { const a = draw(v, {}, 'a'), label = v.name.replace(/_/g, '-'); after.push(Object.assign({ label }, a));
      before.push(Object.assign({ label }, draw(v, { old: true, raw: true }, 'b')));
      const gl = draw(v, { glow: true }, 'g'), wins = D.facts(ctx, v, a).windows > 0;
      if (wins || gl.signs.length) { const g = wins ? draw(v, { night: true }, 'n') : { rgba: new Uint8Array(a.rgba.length) }, rgba = new Uint8ClampedArray(a.rgba.length);
        for (let i = 0; i < rgba.length; i += 4) { if (!a.rgba[i + 3]) continue; rgba[i + 3] = 255; if (gl.rgba[i + 3]) { rgba[i] = gl.rgba[i]; rgba[i + 1] = gl.rgba[i + 1]; rgba[i + 2] = gl.rgba[i + 2]; } else if (g.rgba[i + 3]) { rgba[i] = g.rgba[i]; rgba[i + 1] = g.rgba[i + 1]; rgba[i + 2] = g.rgba[i + 2]; } else { rgba[i] = a.rgba[i] * DARK[0]; rgba[i + 1] = a.rgba[i + 1] * DARK[1]; rgba[i + 2] = a.rgba[i + 2] * DARK[2]; } }
        night.push({ label, w: a.w, h: a.h, rgba }); } }
    for (const [name, cells, tones] of [['after', after, [GREY, GROUND[sc.key]]], ['before', before, [GREY, GROUND[sc.key]]], ['night', night, NIGHTBG]]) { const s = sheet(ctx, cells, tones), f = path.join(OUT, sc.key + '-' + name + '.png');
      fs.writeFileSync(f, H.png(s.w, s.h, s.rgba)); console.log('WROTE ' + path.basename(f) + ' ' + s.w + 'x' + s.h + ' (' + cells.length + ' pictures)'); } } }
if (require.main === module) main();
