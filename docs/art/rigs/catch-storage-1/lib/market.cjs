'use strict';
/* market.cjs: the fish market's ice, the three lobster tanks and the three gutting tables.  Each piece is drawn by the shop fittings kit
   (loaded, never edited) with its stamps left out; then the rigs' own animals are laid on it, pixel for pixel.  Outside the ice, the
   water and the table's top nothing differs from today but where a stamp stood.
   PIECES[name] = { picture(bare), animals: [{ k, x, y, pic }], where(i) } */
const path = require('path'), I = require('./img.cjs'), { load } = require('./load.cjs'), FH = require('../../shop-fittings-1/lib/host.cjs'), D = require('../../shop-fittings-1/lib/draw.cjs');
const KEYS = { sf_iceBed_5a129_S: ['iceBed', 'S', { w: 3.6, d: 1.1 }], sf_lobsterTank_W: ['lobsterTank', 'W', {}], sf_lobsterTank_48a8b_S: ['lobsterTank', 'S', { w: 2.4, of: 'reception', big: true }], sf_lobsterTank_7759a_S: ['lobsterTank', 'S', { w: 1, of: 'restaurant', big: true }],
  sf_gutTable_96a03_S: ['gutTable', 'S', { w: 1.7 }], sf_gutTable_b011f_S: ['gutTable', 'S', { w: 1.4, seed: 2 }], sf_gutTable_e257f_S: ['gutTable', 'S', { w: 1.5 }] };
let ctx = null; const memo = new Map(), today = (n) => I.read(path.join(FH.KIT, 'pictures', n + '.png'));
// the piece without its stamps, in today's own frame; region(i) marks the ice, the water, the sand and the table's top
function bare(name) {
  if (memo.has(name)) return memo.get(name); ctx = ctx || FH.load(); const [key, face, o] = KEYS[name], full = D.draw(ctx, [{ C: ctx.ShopFittings.make(key, Object.assign({ face }, o)), face }]), im = D.trim(full), old = today(name); if (Buffer.compare(Buffer.from(im.rgba), Buffer.from(old.rgba))) throw new Error(name + ': the fittings kit no longer draws today\'s picture');
  const x0 = full.px - im.px, y0 = full.py - im.py, box = [-full.px, -full.py, full.w - full.px, full.h - full.py], C = ctx.ShopFittings.make(key, Object.assign({ face }, o)); C.stamps = [];
  const b = D.draw(ctx, [{ C, face }], { box }), tag = I.make(old.w, old.h), at = new Array(old.w * old.h).fill(null), pic = I.sub(b, x0, y0, old.w, old.h);
  for (let y = 0; y < old.h; y++) for (let x = 0; x < old.w; x++) { const X = x + x0, Y = y + y0; if (X < 0 || Y < 0 || X >= b.w || Y >= b.h) continue; const w = b.who[Y * b.w + X]; at[y * old.w + x] = w < 0 ? null : C.out[w].tag || null; } void tag;
  const r = { pic, at, w: old.w, h: old.h, px: old.w && im.px, py: im.py }; memo.set(name, r); return r;
}
const REGION = { iceBed: ['ice'], lobsterTank: ['water', 'sand'], gutTable: ['top', 'board'] };
function animals(name) {
  const { A } = load(), b = bare(name), key = KEYS[name][0], out = [], add = (k, pic, x, y) => out.push({ k, pic, x, y }), wet = (row) => { const im = A.crust('lobster', row), C = A.C, r = C.render('lobster', { pose: 'lay', ang: row * Math.PI / 4, water: true }), o = new Uint8ClampedArray(im.w * im.h * 4); for (let y = 0; y < im.h; y++) for (let x = 0; x < im.w; x++) { const s = ((C.pivot.y - im.py + y) * C.W + C.pivot.x - im.px + x) * 4; if (r[s + 3]) o.set([r[s], r[s + 1], r[s + 2], 255], (y * im.w + x) * 4); } return Object.assign({}, im, { rgba: o, wet: true, key: im.key + '.wet' }); };
  const F = (sp, z, row) => A.fish(sp, z, 'deck', row);
  if (key === 'iceBed') {                                          // heads to the left, back row first
    const row = (list, y) => list.forEach(([sp, z, x, dir]) => { const p = F(sp, z, dir == null ? 6 : dir); add(sp, p, x, y - Math.floor(p.h / 2)); });
    row([['cod', 1, 5], ['haddock', 1, 38], ['cod', 1, 63], ['haddock', 1, 95]], 9);
    row([['flounder', 1, 4], ['mackerel', 1, 23], ['flounder', 1, 41], ['mackerel', 1, 60], ['flounder', 1, 78], ['mackerel', 1, 97]], 18);
    for (const [x, y] of [[4, 24], [5, 27], [4, 30], [6, 33]]) add('herring', F('herring', 1, 6), x, y); for (const [x, y] of [[16, 25], [17, 28], [16, 31]]) add('herring', F('herring', 1, 6), x, y);
    const heap = (k, x0, y0) => { const w = k === 'oyster' ? 3 : 2, g = []; [[2, 9], [0, 11], [1, 11], [3, 9]].forEach(([a, b], j) => { for (let x = a; x <= b; x += w) g.push([x, j * 2]); }); g.forEach(([x, y], i) => add(k, A.shell(k, [0, 1, 3, 2][(i * 3 + (i >> 2)) % 4]), x0 + x, y0 + y)); };
    heap('mussel', 30, 25); heap('oyster', 45, 25);
    add('crab', A.crust('crab', 4), 62, 26); add('crab', A.crust('crab', 0), 72, 27); add('lobster', A.crust('lobster', 6), 84, 25); add('lobster', A.crust('lobster', 5), 98, 25);
  } else if (key === 'lobsterTank') { const T = { sf_lobsterTank_48a8b_S: [[2, 5, 19], [6, 21, 20], [1, 39, 18], [6, 57, 19]], sf_lobsterTank_7759a_S: [[2, 4, 20], [5, 17, 19]], sf_lobsterTank_W: [[0, 12, 6], [3, 13, 16]] }[name]; for (const [r, x, y] of T) add('lobster', wet(r), x, y); }
  else { const p = F('cod', 0, 6), h = F('haddock', 0, 6), at = { sf_gutTable_96a03_S: [9, 5, 34, 3], sf_gutTable_b011f_S: [4, 5, 28, 3], sf_gutTable_e257f_S: [6, 5, 31, 3] }[name]; add('cod', p, at[0], at[1]); add('haddock', h, at[2], at[3]); }
  return out;
}
function picture(name, isBare) { const b = bare(name), o = { w: b.w, h: b.h, rgba: new Uint8ClampedArray(b.pic.rgba), own: new Int16Array(b.w * b.h).fill(-1) }; if (!isBare) animals(name).forEach((a, n) => { for (let y = 0; y < a.pic.h; y++) for (let x = 0; x < a.pic.w; x++) { const s = (y * a.pic.w + x) * 4, i = (a.y + y) * b.w + a.x + x; if (!a.pic.rgba[s + 3]) continue; o.rgba.set(a.pic.rgba.subarray(s, s + 4), i * 4); o.own[i] = n; } }); return o; }
const inside = (name, i) => REGION[KEYS[name][0]].includes(bare(name).at[i]);
function plan() { const T = 'docs/art/rigs/shop-fittings-1/pictures/', row = (n, isBare) => ({ group: 'market', file: n + (isBare ? '_bare' : '') + '.png', replaces: !isBare, target: isBare ? undefined : T + n + '.png', cell: [bare(n).w, bare(n).h], pivot: [bare(n).px, bare(n).py], layout: 'one picture, as today', look: KEYS[n][0], step: isBare ? 'swept bare' : 'full', make: () => picture(n, isBare) }); return Object.keys(KEYS).map((n) => row(n)).concat([row('sf_iceBed_5a129_S', true)]); }
module.exports = { KEYS, bare, animals, picture, inside, plan, today };
