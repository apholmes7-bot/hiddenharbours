'use strict';
// contact: the pictures to look at.   node tools/contact.cjs [no,no]   (after tools/build.cjs)
//   contact/<no>_<id>_1x.png    every state on a desktop, then blanks, then the full set, then the phone
//   contact/<no>_<id>_4x_a.png  the left half at four times, day over night; _b the right half
//   contact/fleet_day.png, fleet_night.png   every dash beside her hull or her cabin
//   contact/fleet_grey.png      the same without colour: whose dash is it?
const fs = require('fs'), path = require('path'), { encode, hx, P, Canvas, mk, rgb, readCanvas } = require('../lib/px.cjs');
const { disk, specs, ROOT } = require('./build.cjs'), { shower, big, onto } = require('../lib/show.cjs'), C = require('../page/compose.js'), rigs = require('../lib/rigs.cjs');
const b = disk(), s = shower(b), only = process.argv[2] && process.argv[2].split(','), out = path.join(ROOT, 'contact'), SEA = hx('#3d5a68'), GREY = hx('#262b30');
const save = (n, c) => fs.writeFileSync(path.join(out, n), encode(c.w, c.h, c.rgba())), tag = (d) => d.panel ? path.basename(d.panel.sheet, '.png').replace(/_panel(_\w+)?$/, '') : String(d.no).replace('.5', 'b').padStart(d.no % 1 ? 3 : 2, '0') + '_' + d.id.replace('helm_dash.', '');
const SP = {}; for (const q of specs()) SP['helm_dash.' + q.id] = q;
// her hull from astern, or her cabin with its roof off, cut to a tile
function beside(d, W, Ht) {
  const q = SP[d.id], ref = path.join(ROOT, 'reference', tag(d) + '.png'); let c, box;
  if (q.refOnly) { if (!fs.existsSync(ref)) return null; c = readCanvas(ref); box = [0, 0, c.w, c.h]; }
  else if (q.interior) { c = rigs.interior(q.interior[0], q.interior[1]); box = c.box; }
  else { c = rigs.view(q.view); box = c.box; if (q.view.crop) box = q.view.crop; else if (q.view.cut) { const a = rigs.view(Object.assign({}, q.view, { cut: null })); let x0 = 1e9, y0 = 1e9, x1 = 0, y1 = 0; for (let i = 0; i < c.a.length; i++) if (c.a[i] !== a.a[i]) { const x = i % c.w, y = (i / c.w) | 0; x0 = Math.min(x0, x); x1 = Math.max(x1, x); y0 = Math.min(y0, y); y1 = Math.max(y1, y); } if (x1 > x0) box = [x0 - 10, y0 - 8, x1 - x0 + 20, y1 - y0 + 16]; } }
  const k = Math.max(1, Math.min(3, Math.floor(Math.min(W / box[2], Ht / box[3])))), o = new Canvas(W, Ht); o.rect(0, 0, W, Ht, SEA); const t = big(c.crop(box[0], box[1], Math.min(box[2], Math.ceil(W / k)), Math.min(box[3], Math.ceil(Ht / k))), k); o.blit(t, (W - t.w) >> 1, Math.max(0, (Ht - t.h) >> 1)); return o;
}
function phone(d, o, hits) {   // 844 x 390 at three art px to two: 1266 art px across, the strip along the foot
  const c = s.dash(d, Object.assign({ state: 'day', list: 'phone', caps: false }, o)).crop(7, 0, 1266, 144); if (hits) for (const t of touches(d)) { c.rect(t.x - 7, t.y, t.w, 2, P.ECHO[3]); c.rect(t.x - 7, t.y + t.h - 2, t.w, 2, P.ECHO[3]); c.rect(t.x - 7, t.y, 2, t.h, P.ECHO[3]); c.rect(t.x - 9 + t.w, t.y, 2, t.h, P.ECHO[3]); } return c; }
function touches(d, v) { const l = (d.variants && d.variants[v || 0].lists.phone) || d.lists.phone, o = []; if (!l.left) return o; for (const q of C.layout(l)) { if (!q.touch || !q.piece) continue; if (q.piece === 'switches_phone') { for (let i = 0; i < 4; i++) o.push({ name: 'key' + i, x: q.x + (i & 1) * 72, y: (i >> 1) * 72, w: 72, h: 72 }); } else o.push({ name: q.piece, x: q.x, y: 0, w: q.w, h: 144 }); } if (d.wheel) o.push({ name: 'wheel', x: 512, y: 0, w: 256, h: 144 }); return o; }
const key = (q) => q.length + (q.sill ? q.sill.sheet : '') + JSON.stringify(q.lists.now);
function sheet(d) {
  const rows = [], st = d.kind === 'stern' ? d.stern.states : d.kind === 'card' ? d.card.states : d.panel.states, t = tag(d);
  if (d.kind !== 'band') { const im = st.map((q) => s.dash(d, { state: q })), w = im[0].w + 8, h = im[0].h + 8; const items = im.map((c, i) => [c, i * w, 0]); items.push([s.dash(d, { state: 'day', list: 'full' }), im.length * w, 0]); save(t + '_1x.png', onto(SEA, (im.length + 1) * w, h, items)); save(t + '_4x_a.png', big(onto(SEA, im[0].w, im[0].h * 2 + 4, [[im[0], 0, 0], [im[1], 0, im[0].h + 4]]), 4)); return; }
  const vs = d.variants ? d.variants.map((v, i) => i).filter((i) => d.variants.findIndex((q) => key(q) === key(d.variants[i])) === i) : [0];
  for (const q of st) rows.push(s.dash(d, { state: q })); rows.push(s.dash(d, { state: 'day', blanks: true })); rows.push(s.dash(d, { state: 'day', list: 'full' })); for (const v of vs.slice(1)) rows.push(s.dash(d, { state: 'day', variant: v }));
  rows.push(phone(d, {}, false)); rows.push(phone(d, { state: 'night' }, true)); if (d.no <= 4) rows.push(s.dash(d, { state: 'day', list: 'phone', caps: false }).crop(218, 0, 844, 144));
  save(t + '_1x.png', onto(SEA, 1280, rows.length * 150, rows.map((c, i) => [c, (1280 - c.w) >> 1, i * 150])));
  const two = onto(SEA, 1280, 294, [[rows[0], 0, 0], [rows[1], 0, 150]]); save(t + '_4x_a.png', big(two.crop(0, 0, 644, 294), 4)); save(t + '_4x_b.png', big(two.crop(636, 0, 644, 294), 4));
  if (d.no === 3 || d.no === 14) { const w = s.dash(d, { width: 1920, state: 'day' }); save(t + '_wide.png', w); }
}
function fleet(st, name, grey, list) { const ds = b.dashes, W = 300, items = [], Ht = 146; let y = 0; const c = new Canvas(W + 8 + 1280, 10); const im = []; for (const d of ds) { let q = s.dash(d, { state: st, list: list || 'now' }); const h = Math.max(Ht, q.h) + 6, a = tiles[d.id] || (tiles[d.id] = beside(d, W, Ht)); im.push([a, 0, y]); im.push([q, W + 8 + ((1280 - q.w) >> 1), y]); y += h; } let o = onto(GREY, W + 8 + 1280, y, im); if (grey) o = o.map((v) => { const [r, g, bb] = rgb(v), l = Math.round(0.3 * r + 0.59 * g + 0.11 * bb); return mk(l, l, l); }); save(name, o); }
const tiles = {};
module.exports = { touches, beside, tag };
if (require.main === module) { fs.mkdirSync(out, { recursive: true }); for (const d of b.dashes) if (!only || only.includes(String(d.no))) sheet(d); if (!only || process.argv[3]) { fleet('day', 'fleet_day.png'); fleet('night', 'fleet_night.png'); fleet('day', 'fleet_grey.png', true); fleet('day', 'fleet_full.png', false, 'full'); } console.log('contact sheets written'); }
