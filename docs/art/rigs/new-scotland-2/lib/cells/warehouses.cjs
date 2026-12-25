'use strict';
/* THE WAREHOUSE ROW, its iron bridges and the goods before it: the list of cells. The drawing is in ../pieces/warehouses.js. */
const { piece } = require('../build.cjs'), WARES = [1, 2, 3, 4, 5, 6, 7], FL = { 1: [4.1, 2.9, 2.9, 2.8], 2: [4.1, 3.45, 3.45], 3: [4.2, 3.1, 3.15, 3.15], 4: [4.75, 2.75, 2.7, 2.7, 2.6], 5: [4.5, 3, 3, 2.9], 6: [4.3, 2.8, 2.85, 2.8, 2.65], 7: [4.35, 2.85, 2.8] };
const GOODS = ['barrels_a', 'barrels_b', 'bales', 'timber', 'sacks_barrow', 'crates_wood', 'chain', 'handcart'], NAMES = [...WARES.map(i => 'n2_ware_' + i), 'n2_bridge_4_82', 'n2_bridge_4_114', 'n2_bridge_ropewalk', ...GOODS.map(g => 'n2_goods_' + g)];
/* what a pane does at dusk was settled where it was drawn: win, dim or off */
const glass = (nm) => /^off/.test(nm) ? 'off' : /^dim/.test(nm) ? 'dim' : 'on';
/* no snow on what stands inside, on the cat, the gull or a lamp's shade */
const BARE = /roof\.glass|^(gull|cat|lamp\.(shade|lens|cord)|loft\.floor|arch\.|goods\.(pipe|coil|(sack|ear|bale|cord|barrel|plank)[IJK0-4]))/;
const rig = 'new-scotland-2/lib/pieces/warehouses.js', BR = /^n2_bridge_4_(\d+)$/, RW = /^n2_bridge_ropewalk(?:_(\d+))?$/;
/* evening light without a cast shade: what has one colour by day and looks one way has one colour at dusk, the commonest of its pixels. Without this a wall cut up by its windows falls into strips */
function even(c) { const N = c.w * c.h, by = new Map(), g = c.maps.normal, key = (a) => (c.day[a] << 16 | c.day[a + 1] << 8 | c.day[a + 2]) * 4096 + ((g[a] >> 4) << 8 | (g[a + 1] >> 4) << 4 | g[a + 2] >> 4); for (let i = 0; i < N; i++) { const a = i * 4; if (!c.day[a + 3]) continue; const k = key(a), v = c.dusk[a] << 16 | c.dusk[a + 1] << 8 | c.dusk[a + 2]; let m = by.get(k); if (!m) by.set(k, m = new Map()); m.set(v, (m.get(v) || 0) + 1); }
  const to = new Map(); for (const [k, m] of by) { let best = 0, n = -1; for (const [v, q] of m) if (q > n || q === n && v < best) { n = q; best = v; } to.set(k, best); } for (let i = 0; i < N; i++) { const a = i * 4; if (!c.day[a + 3]) continue; const v = to.get(key(a)); c.dusk[a] = v >> 16; c.dusk[a + 1] = v >> 8 & 255; c.dusk[a + 2] = v & 255; } return c; }
const make = (name) => even(draw(name));
function draw(name) { let m; if ((m = /^n2_ware_([1-7])$/.exec(name))) return piece(name, name, {}, { rig, storeys: FL[m[1]], glass, lampKind: 'wall lamp', keepBare: BARE }); if ((m = BR.exec(name))) return piece(name, 'n2_bridge_4', { h: +m[1] / 10 }, { rig, glass }); if ((m = RW.exec(name))) return piece(name, 'n2_bridge_ropewalk', { h: m[1] ? +m[1] / 10 : 5 }, { rig, glass, lampKind: 'bridge lamp' }); if ((m = /^n2_goods_(\w+)$/.exec(name)) && GOODS.includes(m[1])) return piece(name, 'n2_goods', { what: m[1] }, { rig, glass }); throw Error('no cell ' + name); }
module.exports = { list: () => NAMES, make, match: (n) => NAMES.includes(n) || BR.test(n) || RW.test(n) };
