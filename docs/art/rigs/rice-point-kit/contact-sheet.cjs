'use strict';
/* contact-sheet.cjs: review sheets for one Rice Point group's pieces (group A unless --group names another), so the look can be judged without Unity.
     node docs/art/rigs/rice-point-kit/contact-sheet.cjs [--group A..E] [outDir]   (default: the group's review folder; group A's names below)
   Node 18+, built-ins only. Draws from the same code path as bake.cjs (nothing is read back from the baked PNGs), and puts an
   existing Nine Mile Creek building (NmcShore_saltbox, read from its committed PNG and night overlay) beside the pieces:
     rpt_harbour_1x.png          every piece at 1x, four bands: day on mid-green, day on mid-grey, night on mid-green, night on
                                 mid-grey (night: the day sprite under a flat dusk tint with its night overlay drawn over it)
     rpt_harbour_4x_<piece>.png  each piece at 4x, nearest neighbour, the same four ways in a 2 x 2 grid. A small piece is shown
                                 whole; a building by the part of its show face that carries the word board and its lamps
     rpt_harbour_4x_nmc_saltbox.png  the Nine Mile Creek house the same way, for the pixel scale
     rpt_harbour_layout_day.png / _night.png  every group A row at its record place, sorted south-last, on mid-grey: the
                                 wharf and the harbour works as they will sit (the other kits' rows are not drawn) */
const fs = require('fs'), path = require('path'), H = require('./lib/host.cjs'), BK = require('./bake.cjs');
const ARGS = require('./lib/groups.cjs').fromArgs(process.argv), G = BK.use(ARGS.G.id), OUT = path.resolve(ARGS.rest[0] || path.join(H.KIT, G.review)), SE = Math.sin(40 * Math.PI / 180), CE = Math.cos(40 * Math.PI / 180), PPU = BK.PPU;
const GREEN = [104, 128, 84], GREY = [128, 128, 128], NIGHT = [0.3, 0.36, 0.5], INK = [24, 26, 30], PAPER = [236, 236, 228];
const NMC = 'Assets/_Project/Art/Sprites/NineMileCreek/Shore/NmcShore_saltbox';

function canvas(w, h, c) { const px = new Uint8Array(w * h * 4); for (let i = 0; i < w * h; i++) { px[i * 4] = c[0]; px[i * 4 + 1] = c[1]; px[i * 4 + 2] = c[2]; px[i * 4 + 3] = 255; } return { w, h, px }; }
function rect(cv, x0, y0, x1, y1, c) { for (let y = Math.max(0, y0 | 0); y < Math.min(cv.h, y1 | 0); y++) for (let x = Math.max(0, x0 | 0); x < Math.min(cv.w, x1 | 0); x++) { const i = (y * cv.w + x) * 4; cv.px[i] = c[0]; cv.px[i + 1] = c[1]; cv.px[i + 2] = c[2]; } }
/* rgba (w x h) at x0, y0, scaled k times (nearest neighbour), optionally only the window [cx, cy, cw, ch], tinted by mul */
function blit(cv, w, h, rgba, x0, y0, mul, k, win) { k = k || 1; const [cx, cy, cw, ch] = win || [0, 0, w, h];
  for (let y = 0; y < ch * k; y++) { const Y = y0 + y; if (Y < 0 || Y >= cv.h) continue; for (let x = 0; x < cw * k; x++) { const X = x0 + x; if (X < 0 || X >= cv.w) continue;
    const a = ((cy + (y / k | 0)) * w + cx + (x / k | 0)) * 4; if (rgba[a + 3] < 128) continue; const b = (Y * cv.w + X) * 4;
    cv.px[b] = mul ? rgba[a] * mul[0] : rgba[a]; cv.px[b + 1] = mul ? rgba[a + 1] * mul[1] : rgba[a + 1]; cv.px[b + 2] = mul ? rgba[a + 2] * mul[2] : rgba[a + 2]; } } }
function text(cv, FONT, str, x, y, c, bg) { str = String(str).toUpperCase(); if (bg) rect(cv, x - 1, y - 1, x + str.length * 6, y + 8, bg);
  for (let k = 0; k < str.length; k++) { const g = FONT[str[k]]; if (!g) continue; for (let r = 0; r < 7; r++) for (let q = 0; q < 5; q++) if ((g[r] >> (4 - q)) & 1) rect(cv, x + k * 6 + q, y + r, x + k * 6 + q + 1, y + r + 1, c); } }
const save = (name, cv) => { const f = path.join(OUT, name); fs.writeFileSync(f, H.png(cv.w, cv.h, cv.px)); console.log('WROTE ' + path.relative(H.ROOT, f) + ' ' + cv.w + 'x' + cv.h); };
/* one picture drawn one of the four ways */
const WAYS = [['day, mid-green', GREEN, false], ['day, mid-grey', GREY, false], ['night, mid-green', GREEN, true], ['night, mid-grey', GREY, true]];
function paint(cv, q, x, y, night, k, win) { blit(cv, q.w, q.h, q.day, x, y, night ? NIGHT : null, k, win); if (night && q.night) blit(cv, q.w, q.h, q.night, x, y, null, k, win); }

/* where the Nine Mile Creek house's 4x crop looks: its lamps, else its door, from its own sidecar */
function nmcLamps() { const s = JSON.parse(fs.readFileSync(path.join(H.RIGS, 'nmc-shore-kit/gameplay/NmcShore_saltbox.gameplay.json'), 'utf8')), l = s.light.lights.map(q => q.px);
  return l.length ? l : s.residence && s.residence.door ? [s.residence.door.px] : []; }
function run() { fs.mkdirSync(OUT, { recursive: true }); const ctx = H.load(G), P = BK.plan(ctx), FONT = ctx.NmcStores.FONT, done = BK.drawAll(ctx, P);
  const rd = (f) => H.unpng(fs.readFileSync(path.join(H.ROOT, f))), nd = rd(NMC + '.png'), nn = rd(NMC + '_night.png');
  const nmc = { name: 'NmcShore_saltbox (existing, Nine Mile Creek)', short: 'nmc_saltbox', w: nd.w, h: nd.h, day: nd.rgba, night: nn.rgba, lamps: nmcLamps() };
  // a run's tiles: the sheets show each run's first tile, and of the approach's south side (every tile its own depth) the deepest
  const deepest = done.filter(q => /_approachSide_/.test(q.sp.name)).reduce((a, q) => !a || q.f.h > a.f.h ? q : a, null);
  const shown = done.filter(q => !q.sp.tile || q === deepest || (!/_approachSide_/.test(q.sp.name) && !/_\d+$/.test(q.sp.name)) || /_1$/.test(q.sp.name) && !/_approachSide_/.test(q.sp.name));
  const pieces = shown.map(({ sp, d, f }) => { const side = BK.sidecar(ctx, sp, d, f, P); return { name: sp.name + '  ' + f.w + 'x' + f.h + ' px' + (sp.tile ? '  (a tile, laid ' + sp.places + 'x)' : ''), short: sp.tile ? sp.name.slice(BK.PREFIX.length).replace(/_\d+$/, '') : sp.piece + (sp.stageKey ? '_' + sp.stageKey : ''), w: f.w, h: f.h, day: f.day, night: f.night, lamps: side.light.lights.map(l => l.px), building: !!side.sign }; });
  const all = [nmc].concat(pieces);
  // ---- 1x: one band per way, every piece bottom-aligned along it -------------------------------------------------------------------------
  const pad = 14, top = 22, tallest = Math.max(...all.map(q => q.h)), band = top + tallest + 20, W = all.reduce((s, q) => s + Math.max(q.w, 60) + pad, pad), cv1 = canvas(W, band * 4, GREY);
  WAYS.forEach(([label, bg, night], b) => { const y0 = b * band; rect(cv1, 0, y0, W, y0 + band, night ? bg.map((v, i) => v * NIGHT[i]) : bg); text(cv1, FONT, label + ' (1x)', 8, y0 + 6, INK, PAPER); let x = pad;
    for (const q of all) { paint(cv1, q, x, y0 + top + tallest - q.h, night, 1); if (b === 0 || b === 2) text(cv1, FONT, q.short, x, y0 + top + tallest + 6, INK, PAPER); x += Math.max(q.w, 60) + pad; } });
  save(G.sheet + '_1x.png', cv1);
  // ---- 4x: each piece four ways --------------------------------------------------------------------------------------------------------------
  for (const q of all) { let win = [0, 0, q.w, q.h];
    if ((q.building || q === nmc) && q.lamps.length) { const xs = q.lamps.map(p => p[0]), ys = q.lamps.map(p => p[1]), cx = (Math.min(...xs) + Math.max(...xs)) / 2, cy = Math.min(...ys) + 40, cw = Math.min(q.w, 230), ch = Math.min(q.h, 150);
      const x0 = Math.max(0, Math.min(q.w - cw, Math.round(cx - cw / 2))), y0 = Math.max(0, Math.min(q.h - ch, Math.round(cy - ch / 2))); win = [x0, y0, cw, ch]; }
    const k = 4, cw = win[2] * k, ch = win[3] * k, g = 10, lab = 16, cv = canvas(cw * 2 + g * 3, (ch + lab) * 2 + g * 3 + 14, PAPER);
    text(cv, FONT, q.name + (win[2] < q.w || win[3] < q.h ? '  (4x: the part with the word board, x ' + win[0] + '..' + (win[0] + win[2]) + ' y ' + win[1] + '..' + (win[1] + win[3]) + ')' : '  (4x, whole)'), g, 6, INK);
    WAYS.forEach(([label, bg, night], i) => { const X = g + (i % 2) * (cw + g), Y = 20 + g + (i >> 1) * (ch + lab + g); rect(cv, X, Y, X + cw, Y + ch, night ? bg.map((v, j) => v * NIGHT[j]) : bg); paint(cv, q, X, Y, night, k, win); text(cv, FONT, label, X, Y + ch + 4, INK); });
    save(G.sheet + '_4x_' + q.short + '.png', cv); }
  // ---- the layout: every group A row (each tile of a run) at its record place: the deck, then the faces, then the rest by sort line ------------
  const bySp = new Map(done.map(q => [q.sp, q])), PL = BK.placements(P).filter(r => G.layout.includes(r.scene)), sides = new Map(done.map(q => [q.sp, BK.sidecar(ctx, q.sp, q.d, q.f, P)])), RANK = { deck: 0, face: 1 };
  let e0 = 1e9, e1 = -1e9, v0 = 1e9, v1 = -1e9; const zb = Math.min(...PL.map(r => r.z));
  const put = PL.map(r => { const q = bySp.get(r.sp), s = sides.get(r.sp), sx = r.at[0] * PPU, sy = -(r.at[1] * SE + (r.z - zb) * CE) * PPU;
    e0 = Math.min(e0, sx - q.f.px); e1 = Math.max(e1, sx - q.f.px + q.f.w); v0 = Math.min(v0, sy - q.f.py); v1 = Math.max(v1, sy - q.f.py + q.f.h);
    return { r, q, sx, sy, rank: RANK[s.layer] != null ? RANK[s.layer] : 2, sort: r.at[1] + (s.mount && s.mount.on === 'mount' ? -3.6 : s.sort.southEdgeM) }; });
  put.sort((a, b) => a.rank - b.rank || b.sort - a.sort); const m = 24, SW = Math.ceil(e1 - e0) + 2 * m, SH = Math.ceil(v1 - v0) + 2 * m, ox = m - e0, oy = m - v0;
  for (const night of [false, true]) { const cv = canvas(SW, SH, night ? GREY.map((v, i) => v * NIGHT[i]) : GREY);
    for (const p of put) paint(cv, p.q.f, Math.round(p.sx + ox) - p.q.f.px, Math.round(p.sy + oy) - p.q.f.py, night, 1);
    text(cv, FONT, G.layout.join(' + ') + ', group ' + G.id + ' rows only' + (G.id === 'A' ? ' (every tile of the deck, faces and fenders)' : '') + ', at their record places (' + (night ? 'night' : 'day') + ', 1x, flat mid-grey ground' + (G.id === 'A' ? ', no water' : '') + ')', 8, 8, INK, PAPER);
    save(G.sheet + '_layout_' + (night ? 'night' : 'day') + '.png', cv); }
}
if (require.main === module) run();
module.exports = { run };
