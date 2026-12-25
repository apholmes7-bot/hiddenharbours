'use strict';
/* TEN KEY SCENES in the game's own window, 25 x 14 m. node lib/keyscenes.cjs <outDir> writes one scene file for each, and list.txt: id, hour, window, weather. Each is the city's own scene with what belongs to that hour or season
   changed by name: `swap` puts one cell for another, `out` takes things away inside the window, `add` sets things down. at = the window's middle in the region's metres. */
const fs = require('fs'), S = require('./scene.cjs'), P = S.P, back = S.back;
const SLIP = P.slip.at, W = 25, H = 14;
const people = /^(n2_p_|[pq]_)/, washing = /^n2_wash_/;
const SCENES = {
  '01-slip-autumn': { title: 'The slip in autumn', at: [404, -65], hour: 'day', swap: { n2_ship_2: 'n2_ship_3' }, add: [['n2_leaves', 398, -82.2], ['n2_p_painter', 410, -76.8]] },
  '02-launch-day': { title: 'Launch day', at: [431, -56], hour: 'day', swap: { n2_ship_2: 'n2_ship_4' }, out: /^(n2_(staging|shores|plate|steel|forge|p_|rivet|yard_|rail_)|q_|floodmast)/, add: [['n2_launch_stand', 442.4, -58.4], ['n2_p_bottle', 442, -58.2], ['n2_p_crowd_a', 424, -66.8], ['n2_p_crowd_b', 429.6, -65.4], ['n2_p_crowd_c', 435.4, -64.2], ['n2_p_band', 441, -63.4], ['n2_drag_chain', 420, -70]] },
  '03-warehouses-rain': { title: 'The warehouse row in rain', at: [236, 110.6], hour: 'dusk', env: { RAIN: 1, WET: 107.8 }, out: /^(q_|n2_goods_handcart)/, add: [['n2_puddle_a', 233.4, 104.2, { flat: 1 }], ['n2_puddle_b', 241, 105.4, { flat: 1 }], ['n2_p_rain_a', 230.6, 105.4], ['n2_p_rain_b', 238.4, 104.8], ['n2_p_rain_c', 245.6, 104.6]] },
  '04-time-ball': { title: 'Noon, and the time ball', at: [180, 160.4], hour: 'day', swap: { n2_time_ball: 'n2_time_ball_half' }, out: /^(q_|v_)/, add: [['n2_p_captains', 176.4, 153.6], ['n2_p_noon_a', 182.6, 154.2], ['n2_p_noon_b', 170.4, 154.4], ['n2_p_keeper', 188.6, 156.2]] },
  '05-trams-pass': { title: 'The two cars pass at Halfway', at: [190, 261.4], hour: 'dusk', add: [['n2_p_wave', 187, 256.8], ['n2_p_tea_a', 180, 256.4]] },
  '06-washing-out': { title: 'Washing out behind Long Row', at: [226, 272.6], hour: 'day', add: [['n2_p_wash', 223, 278.8], ['n2_wash_a', 231.4, 280], ['n2_wash_c', 217.4, 270.6], ['n2_cat_sit_g', 227, 270.4], ['n2_p_gardener_b', 235, 273.6]] },
  '07-market-saturday': { title: 'The market hall on Saturday', at: [131, 113.6], hour: 'day', out: /^(q_|v_)/, add: [['m_stall_fish', 122, 109.4], ['m_stall_bread', 126.4, 109.2], ['m_stall_flowers', 137.4, 109.3], ['m_stall_wares', 141.6, 109.2], ['n2_p_stall_fish', 122, 110], ['n2_p_stall_bread', 126.4, 109.9], ['n2_p_stall_wool', 141.6, 109.9], ['n2_p_buyers_a', 124, 107.4], ['n2_p_buyers_b', 131.6, 108], ['n2_p_buyers_c', 138.4, 107.2], ['n2_goods_barrels_b', 133.6, 111.6]] },
  '08-late-window': { title: 'One window lit late', at: [135, 160.8], hour: 'dusk', swap: { n2_ship_office_a: 'n2_ship_office_a_late' }, dark: 1, out: /^(q_|n2_p_|v_)/, add: [['n2_cat_walk_t', 139.4, 154.4], ['n2_p_lampman', 127.4, 153.2]] },
  '09-stairs-in-ice': { title: 'The Long Stair in ice', at: [58, 280.6], hour: 'winter', out: /^(q_|n2_(p_|wash|tree_street_x|pots|bench))/, add: [['n2_p_ice_sand_w', 57.4, 268], ['n2_p_ice_walk_w', 56.6, 277.4], ['n2_p_shovel_w', 64, 288.4], ['n2_p_sled_w', 48, 273], ['n2_snow_heap', 61.8, 288]] },
  '10-ferry-from-the-top': { title: 'The ferry, seen from the look-out', at: [160, 405], hour: 'dusk', look: 1, add: [] },
  '11-quarry': { title: 'The quarry', at: [404, 328], hour: 'day', add: [] } };
/* ice on the treads of a stair, and icicles under the copings in the window */
function ice(add) { const y0 = 256, y1 = 286.4; for (let y = y0 + .3, k = 0; y < y1; y += .62, k++) if (k % 3 !== 1) add.push([k % 2 ? 'n2_ice_step_a' : 'n2_ice_step_b', 56.6 + (k % 4) * .28, +y.toFixed(2), { flat: 1 }]); return add; }
function build(id) { const q = SCENES[id], [cx, cy] = q.at, x0 = cx - W / 2, x1 = cx + W / 2, y0 = cy - H / 2, y1 = cy + H / 2, inW = (i) => i.x > x0 - 4 && i.x < x1 + 4 && i.y > y0 - 9 && i.y < y1 + 1; if (/ice/.test(id)) ice(q.add);
  const items = S.items.filter(i => !(q.out && inW(i) && q.out.test(i.c))).map(i => q.swap && q.swap[i.c] ? Object.assign({}, i, { c: q.swap[i.c] }) : i).map(i => q.dark && i.lot && !/late/.test(i.c) ? Object.assign({}, i, { out: 1 }) : i);
  for (const [c, x, y, o] of q.add) items.push(Object.assign({ c, x, y, X: +(x + 480).toFixed(3), Y: +(280 - y).toFixed(3), hand: 1 }, o)); const X0 = Math.round((x0 + 480) * 32) / 32, Y0 = Math.round((280 - y1) * 32) / 32;
  return { id, title: q.title, hour: q.hour, env: q.env || {}, box: [X0, Y0, X0 + W, Y0 + H], items, lines: S.lines }; }
module.exports = { SCENES, build };
if (require.main === module) { const out = process.argv[2], only = process.argv.slice(3); fs.mkdirSync(out, { recursive: true }); const L = []; for (const id of Object.keys(SCENES)) { if (only.length && !only.some(o => id.startsWith(o))) continue; const s = build(id); fs.writeFileSync(`${out}/${id}.json`, JSON.stringify({ items: s.items, lines: s.lines })); L.push([id, s.hour, s.box.map(v => String(v).replace('-', 'm')).join(' '), Object.entries(s.env).map(([a, b]) => a + '=' + b).join(' ')].join('\t')); } console.log(L.join('\n')); }
