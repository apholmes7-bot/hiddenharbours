'use strict';
/* Part 1: all five as black shapes at 1x, eight headings, whole and as much as the water leaves showing. */
const L = require('./lib.cjs'); for (const n of ['cetaceanKit', 'greySealRig', 'harbourPorpoiseRig', 'pilotWhaleRig', 'minkeWhaleRig', 'humpbackWhaleRig']) require(L.ROOT + '/rig/' + n + '.js');
const G = globalThis, rows = [[G.GreySealIso, 'rest', 0, 'swim', 0, 60, 78], [G.HarbourPorpoiseIso, 'travel', 0, 'roll', 4, 60, 58], [G.PilotWhaleIso, 'travel', 0, 'roll', 5, 170, 160], [G.MinkeWhaleIso, 'travel', 0, 'roll', 6, 270, 250], [G.HumpbackWhaleIso, 'travel', 0, 'tail_up', 4, 440, 400]];
const W = 8 * 230, black = (im) => { for (let i = 0; i < im.w * im.h; i++) if (im.rgba[i * 4 + 3]) im.rgba.set([12, 14, 16, 255], i * 4); return im; };
const im = L.canvas(8 * 450, 1900, '#b9c3c2'); let y = 10;
const dory = L.read(L.REPO + '/Assets/_Project/Art/Boats/DoryIso.png'), gull = L.read(L.REPO + '/Assets/_Project/Art/Sprites/Creatures/Seagull.png');
for (let d = 0; d < 8; d++) L.blit(im, black({ w: 160, h: 156, rgba: crop(dory, d * 160, 0, 160, 156) }), d * 450 + 10, y);
for (let d = 0; d < 8; d++) { L.blit(im, black({ w: 64, h: 64, rgba: crop(gull, 19 * 64, d * 64, 64, 64) }), d * 450 + 190, y + 60); const f = L.canvas(20, 60); L.figure(f, 10, 55); L.blit(im, black(f), d * 450 + 270, y + 50); }
y += 170;
function crop(s, x, y0, w, h) { const o = new Uint8ClampedArray(w * h * 4); for (let j = 0; j < h; j++) for (let i = 0; i < w * 4; i++) o[j * w * 4 + i] = s.rgba[((y0 + j) * s.w + x) * 4 + i]; return o; }
for (const [R, a, f, b, g, w, h] of rows) { for (const [an, fr, cut] of [[a, f, null], [b, g, 0]]) { const hh = cut === 0 ? Math.round(h * 0.62) : h; for (let d = 0; d < 8; d++) { const p = R.render(d, { anim: an, frame: fr }); if (cut === 0) for (let i = 0; i < p.w * p.h; i++) if (p.z[i] <= 0) p.rgba[i * 4 + 3] = 0;
      let x0 = 1e9, x1 = -1, y0 = 1e9, y1 = -1; for (let i = 0; i < p.w * p.h; i++) if (p.rgba[i * 4 + 3]) { const X = i % p.w, Y = (i / p.w) | 0; x0 = Math.min(x0, X); x1 = Math.max(x1, X); y0 = Math.min(y0, Y); y1 = Math.max(y1, Y); }
      L.blit(im, black(p), d * 450 + 225 - ((x0 + x1) >> 1), y + (hh >> 1) - ((y0 + y1) >> 1)); } y += hh; } }
const out = L.canvas(im.w, y + 10, '#b9c3c2'); L.blit(out, im, 0, 0); void W;
L.write(L.ROOT + '/previews/1-outlines-1x.png', out); console.log('outlines', out.w, out.h);
