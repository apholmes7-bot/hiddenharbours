'use strict';
/* contact-sheet.cjs: the review sheets of the key scene bake, so the look can be judged without Unity.
     node docs/art/rigs/nmc-key-scenes-bake/contact-sheet.cjs [git ref for "before"] [outDir]
   Node 18+, built-ins only. Per scene it writes, into review/ beside this file:
     <suffix>_before_grey.png, <suffix>_before_ground.png   every kit piece where the record stands it, as the kit drew it at the "before" ref
     <suffix>_after_grey.png,  <suffix>_after_ground.png    the same board from the baked sprites
     <suffix>_detail.png                                    chosen crops at three times size: before on the left, after on the right
   A board is the kit's own picture plane: 32 px = 1 m, a metre north is sin 40 of that up the sheet, a metre of height
   cos 40. Pieces from other kits (the Falls' five rock blocks, the town dory) are not drawn. The boards are review
   pictures only; nothing in the game reads them. */
const fs = require('fs'), path = require('path');
const B = require('./bake.cjs');
const BEFORE = process.argv[2] || '9a0a5d8d', OUT = path.resolve(process.argv[3] || path.join(__dirname, 'review'));   // the kit before its flat-tone pass
const S = B.PPU, SE = Math.sin(40 * Math.PI / 180), CE = Math.cos(40 * Math.PI / 180);
const GREY = [128, 128, 128], GROUND = [104, 122, 78];           // mid-grey; the grass tone the fish plant's review boards use
const MARGIN_M = { west: 22, east: 22, south: 16, north: 26 }, ZOOM = 3, GAP = 12;
// the detail crops: [sprite, x, y, w, h] in the kit render's own pixels
const DETAILS = { town_bridge: [['nmc_route91_bridge', 0, 280, 230, 150], ['nmc_river_wall_04', 0, 0, 265, 146], ['nmc_town_north_spur_02', 0, 0, 160, 150]],
  the_falls: [['nmc_the_falls_water', 0, 0, 227, 150], ['nmc_falls_deck', 0, 30, 253, 150]] };

function canvas(w, h, rgb) { const c = { w, h, d: new Uint8Array(w * h * 4) }; for (let i = 0; i < w * h; i++) { c.d[i * 4] = rgb[0]; c.d[i * 4 + 1] = rgb[1]; c.d[i * 4 + 2] = rgb[2]; c.d[i * 4 + 3] = 255; } return c; }
function blit(c, r, x, y, k) { k = k || 1; x = Math.round(x) - r.px * k; y = Math.round(y) - r.py * k;
  for (let j = 0; j < r.h * k; j++) { const yy = y + j; if (yy < 0 || yy >= c.h) continue; for (let i = 0; i < r.w * k; i++) { const xx = x + i; if (xx < 0 || xx >= c.w) continue;
    const s = (((j / k) | 0) * r.w + ((i / k) | 0)) * 4; if (!r.rgba[s + 3]) continue; const d = (yy * c.w + xx) * 4; c.d[d] = r.rgba[s]; c.d[d + 1] = r.rgba[s + 1]; c.d[d + 2] = r.rgba[s + 2]; } } }
const crop = (r, x, y, w, h) => { w = Math.min(w, r.w - x); h = Math.min(h, r.h - y); const o = { w, h, px: 0, py: 0, rgba: new Uint8Array(w * h * 4) }; for (let j = 0; j < h; j++) o.rgba.set(r.rgba.subarray(((y + j) * r.w + x) * 4, ((y + j) * r.w + x + w) * 4), j * w * 4); return o; };
const save = (name, c) => { fs.mkdirSync(OUT, { recursive: true }); fs.writeFileSync(path.join(OUT, name), B.png(c.w, c.h, c.d)); console.log('WROTE ' + name + '  ' + c.w + 'x' + c.h); };

const { execFileSync } = require('child_process'), vm = require('vm');
const raw = vm.createContext({ console }); for (const f of B.SCRIPTS) vm.runInContext(execFileSync('git', ['show', BEFORE + ':docs/art/rigs/nmc-set-pieces-kit/' + f], { cwd: B.ROOT, maxBuffer: 1 << 26 }).toString('utf8'), raw, { filename: f });
const baked = B.load(), rawSky = raw.WeatherSky.at(B.SKY);
for (const scene of B.SCENES) {
  const P = B.plan(scene), before = new Map(), after = new Map();
  for (const s of P.sprites) { const r = raw.NmcSetPieces.render(s.piece, s.dir, Object.assign({ sky: rawSky, lit: 0, outline: false }, s.opts));
    before.set(s.sprite, { w: r.w, h: r.h, px: r.px, py: r.py, rgba: r.rgba });
    const b = B.bakeSprite(baked, s.piece, s.dir, s.opts), file = B.readPng(fs.readFileSync(path.join(B.ROOT, B.ART, scene.folder, s.sprite + '.png')));
    if (B.sha(Buffer.from(file.rgba)) !== B.sha(Buffer.from(b.rgba))) throw new Error(s.sprite + ': the committed PNG is not this bake; run bake.cjs first');
    after.set(s.sprite, Object.assign(file, { px: b.px, py: b.py, cropX: b.native.px - b.px, cropY: b.native.py - b.py })); }
  const xs = P.mine.map(p => p.At[0]), ys = P.mine.map(p => p.At[1]);
  const X0 = Math.min(...xs) - MARGIN_M.west, X1 = Math.max(...xs) + MARGIN_M.east, Y0 = Math.min(...ys) - MARGIN_M.south, Y1 = Math.max(...ys) + MARGIN_M.north;
  const order = P.sprites.flatMap(s => s.usedBy.map(p => ({ p, sprite: s.sprite }))).sort((a, b) => (b.p.HasSortY ? b.p.SortY : b.p.At[1]) - (a.p.HasSortY ? a.p.SortY : a.p.At[1]));
  for (const [tag, set] of [['before', before], ['after', after]]) for (const [tone, rgb] of [['grey', GREY], ['ground', GROUND]]) {
    const c = canvas(Math.ceil((X1 - X0) * S), Math.ceil((Y1 - Y0) * S * SE), rgb);
    for (const { p, sprite } of order) blit(c, set.get(sprite), (p.At[0] - X0) * S, (Y1 - p.At[1]) * S * SE - p.Z * S * CE);
    save(scene.suffix + '_' + tag + '_' + tone + '.png', c); }
  const rows = DETAILS[scene.suffix] || [], cw = Math.max(...rows.map(d => d[3])) * ZOOM, c = canvas(cw * 2 + GAP * 3, rows.reduce((a, d) => a + d[4] * ZOOM + GAP, GAP), GREY);
  let y = GAP; for (const [sprite, cx, cy, w, h] of rows) { const a = after.get(sprite);
    blit(c, crop(before.get(sprite), cx, cy, w, h), GAP, y, ZOOM);
    const ax = Math.max(0, cx - a.cropX), ay = Math.max(0, cy - a.cropY); blit(c, crop(a, ax, ay, w - (ax - (cx - a.cropX)), h - (ay - (cy - a.cropY))), GAP * 2 + cw + (ax - (cx - a.cropX)) * ZOOM, y + (ay - (cy - a.cropY)) * ZOOM, ZOOM);
    y += h * ZOOM + GAP; }
  save(scene.suffix + '_detail.png', c);
}
