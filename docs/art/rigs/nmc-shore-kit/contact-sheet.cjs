'use strict';
/* contact-sheet.cjs: review sheets for the two shore key scenes, so the look can be judged without Unity.
     node docs/art/rigs/nmc-shore-kit/contact-sheet.cjs [outDir]          (default: review/ beside this script)
   Node 18+, built-ins only. Draws from the same code path as bake.cjs (nothing is read back from the baked PNGs), per scene:
     <scene>_before.png        what the game had for these rows before this bake: no sprite at all. Each row's record footprint
                               as a flat grey box, at the record's place, on mid-grey. (The rows were never baked or placed.)
     <scene>_pieces_grey.png   every distinct sprite of the scene, labelled, on mid-grey (#808080)
     <scene>_pieces_ground.png the same on a ground tone (lawn green over the top rows, beach sand under the beach pieces)
     <scene>_scene_ground.png  every row at its record position, sorted south-last, on the ground tone: the scene as it will sit
     <scene>_scene_night.png   the same, darkened, with each lit piece's night overlay on (windows, lanterns, the fire)
   The ground here is two flat tones, not the game's painted terrain: the dune and bluff are not drawn. */
const fs = require('fs'), path = require('path'), H = require('./lib/host.cjs'), BK = require('./bake.cjs');
const OUT = path.resolve(process.argv[2] || path.join(H.KIT, 'review')), SE = Math.sin(40 * Math.PI / 180), CE = Math.cos(40 * Math.PI / 180), PPU = BK.PPU;
const GREY = [128, 128, 128], LAWN = [104, 128, 84], SAND = [201, 188, 150], BOX = [96, 96, 96], BOXTOP = [150, 150, 150], INK = [24, 26, 30], PAPER = [236, 236, 228];
const BEACH = new Set(['beachSet', 'driftLogs', 'fireRing', 'canoe', 'sandFence', 'beachStairs']);

function canvas(w, h, c) { const px = new Uint8Array(w * h * 4); for (let i = 0; i < w * h; i++) { px[i * 4] = c[0]; px[i * 4 + 1] = c[1]; px[i * 4 + 2] = c[2]; px[i * 4 + 3] = 255; } return { w, h, px }; }
function rect(cv, x0, y0, x1, y1, c) { for (let y = Math.max(0, y0 | 0); y < Math.min(cv.h, y1 | 0); y++) for (let x = Math.max(0, x0 | 0); x < Math.min(cv.w, x1 | 0); x++) { const i = (y * cv.w + x) * 4; cv.px[i] = c[0]; cv.px[i + 1] = c[1]; cv.px[i + 2] = c[2]; } }
function blit(cv, w, h, rgba, x0, y0, mul) { for (let y = 0; y < h; y++) { const Y = y0 + y; if (Y < 0 || Y >= cv.h) continue; for (let x = 0; x < w; x++) { const X = x0 + x; if (X < 0 || X >= cv.w) continue; const a = (y * w + x) * 4; if (rgba[a + 3] < 128) continue; const b = (Y * cv.w + X) * 4;
  cv.px[b] = mul ? rgba[a] * mul[0] : rgba[a]; cv.px[b + 1] = mul ? rgba[a + 1] * mul[1] : rgba[a + 1]; cv.px[b + 2] = mul ? rgba[a + 2] * mul[2] : rgba[a + 2]; } } }
function text(cv, FONT, str, x, y, c, bg) { str = String(str).toUpperCase(); if (bg) rect(cv, x - 1, y - 1, x + str.length * 6, y + 8, bg);
  for (let k = 0; k < str.length; k++) { const g = FONT[str[k]]; if (!g) continue; for (let r = 0; r < 7; r++) for (let q = 0; q < 5; q++) if ((g[r] >> (4 - q)) & 1) rect(cv, x + k * 6 + q, y + r, x + k * 6 + q + 1, y + r + 1, c); } }
const save = (name, cv) => { const f = path.join(OUT, name); fs.writeFileSync(f, H.png(cv.w, cv.h, cv.px)); console.log('WROTE ' + path.relative(H.ROOT, f) + ' ' + cv.w + 'x' + cv.h); };

function run() { fs.mkdirSync(OUT, { recursive: true }); const ctx = H.load(), P = BK.plan(), FONT = ctx.NmcStores.FONT, done = BK.drawAll(ctx, P), bySp = new Map(done.map(q => [q.sp, q]));
  for (const s of P.scenes) { const tag = s.id.replace('keyscene.', ''), rows = P.rows.filter(r => r.scene === s.id), sprites = done.filter(q => q.sp.scenes.includes(s.id));
    // ---- the pieces, labelled ------------------------------------------------------------------------------------------------------
    const order = sprites.slice().sort((a, b) => b.f.h - a.f.h), W = 1680, pad = 10, cells = []; let x = pad, y = pad, rh = 0;
    for (const q of order) { const cw = Math.max(q.f.w, (q.sp.name.length - 8) * 6 + 2); if (x + cw + pad > W && x > pad) { x = pad; y += rh + 14 + pad; rh = 0; } cells.push({ q, x, y }); x += cw + pad; rh = Math.max(rh, q.f.h); }
    const Ht = y + rh + 14 + pad;
    for (const [suffix, tone] of [['pieces_grey', null], ['pieces_ground', 'ground']]) { const cv = canvas(W, Ht, tone ? LAWN : GREY);
      for (const c of cells) { if (tone && BEACH.has(c.q.sp.piece)) rect(cv, c.x - 4, c.y - 4, c.x + c.q.f.w + 4, c.y + c.q.f.h + 4, SAND); blit(cv, c.q.f.w, c.q.f.h, c.q.f.day, c.x, c.y); text(cv, FONT, c.q.sp.name.replace('NmcShore_', ''), c.x, c.y + c.q.f.h + 4, INK, PAPER); }
      save(tag + '_' + suffix + '.png', cv); }
    // ---- the scene: each row at its record place -----------------------------------------------------------------------------------------
    let e0 = 1e9, e1 = -1e9, v0 = 1e9, v1 = -1e9; const zb = Math.min(...rows.map(r => r.row.z)), put = rows.map(r => { const q = bySp.get(r.sp), sx = r.row.at[0] * PPU, sy = -(r.row.at[1] * SE + (r.row.z - zb) * CE) * PPU;
      e0 = Math.min(e0, sx - q.f.px); e1 = Math.max(e1, sx - q.f.px + q.f.w); v0 = Math.min(v0, sy - q.f.py); v1 = Math.max(v1, sy - q.f.py + q.f.h); return { r, q, sx, sy, sort: r.row.hasSortY ? r.row.sortY : r.row.at[1] }; });
    put.sort((a, b) => (b.q.sp.piece === 'estatePool') - (a.q.sp.piece === 'estatePool') || b.sort - a.sort); const m = 24, SW = Math.ceil(e1 - e0) + 2 * m, SH = Math.ceil(v1 - v0) + 2 * m, ox = m - e0, oy = m - v0;
    const beachY = Math.max(...put.filter(p => BEACH.has(p.q.sp.piece) && p.q.sp.piece !== 'beachStairs' && p.q.sp.piece !== 'canoe').map(p => p.sy - p.q.f.py)) ;
    const ground = (cv, k) => { const sandTop = Math.round(Math.min(...put.filter(p => p.q.sp.piece === 'sandFence' || p.q.sp.piece === 'driftLogs' || p.q.sp.piece === 'beachSet').map(p => p.sy - 40)) + oy); rect(cv, 0, sandTop, cv.w, cv.h, SAND.map(v => v * k)); };
    const before = canvas(SW, SH, GREY); for (const p of put) { const fp = p.r.row.options['nmc.footprint'] || (ctx.NmcStores.KINDS[p.q.sp.piece] || {}).foot || [-0.5, 0.5, -0.5, 0.5], dm = p.r.row.options['nmc.dims'] || p.q.d.dims || { h: 1 }, hh = Math.min(dm.h || 1, 3) * CE * PPU;
      const X0 = p.sx + fp[0] * PPU + ox, X1 = p.sx + fp[1] * PPU + ox, Y0 = p.sy - fp[3] * SE * PPU + oy, Y1 = p.sy - fp[2] * SE * PPU + oy; rect(before, X0, Y0 - hh, X1, Y1 - hh, BOXTOP); rect(before, X0, Y1 - hh, X1, Y1, BOX); }
    text(before, FONT, s.id + ' before: ' + rows.length + ' rows, none baked, none placed; the record footprints only', 8, 8, INK, PAPER); save(tag + '_before.png', before);
    const day = canvas(SW, SH, LAWN); ground(day, 1); for (const p of put) blit(day, p.q.f.w, p.q.f.h, p.q.f.day, Math.round(p.sx + ox) - p.q.f.px, Math.round(p.sy + oy) - p.q.f.py);
    text(day, FONT, s.id + ' after: ' + rows.length + ' rows on ' + sprites.length + ' sprites (flat ground tones, not the painted terrain)', 8, 8, INK, PAPER); save(tag + '_scene_ground.png', day);
    const NIGHT = [0.3, 0.36, 0.5], night = canvas(SW, SH, LAWN.map((v, i) => v * NIGHT[i])); ground(night, 0.36);
    for (const p of put) { const X = Math.round(p.sx + ox) - p.q.f.px, Y = Math.round(p.sy + oy) - p.q.f.py; blit(night, p.q.f.w, p.q.f.h, p.q.f.day, X, Y, NIGHT); if (p.q.f.night) blit(night, p.q.f.w, p.q.f.h, p.q.f.night, X, Y); }
    text(night, FONT, s.id + ' night: the day sprites under a flat dusk tint, each night overlay drawn over them', 8, 8, INK, PAPER); save(tag + '_scene_night.png', night); void beachY; }
}
if (require.main === module) run();
module.exports = { run };
