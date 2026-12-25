'use strict';
/* The cargo pier on the strait side: what stands on it, who works there, its lamps and sounds. It is built last, and it is one part: every row here carries part 'cargo_pier' into the lists, and with all of them left out the port is whole.
   Most days there is no ship. ship: true, only while one lies there; false, only while none does; 'tanker' or 'packet', only while that one does; '!tanker', at any other time. withShip: the picture while a ship lies there.
   built: it stands in the sea on its own legs, or is laid over the deck, and nothing is asked of the ground under it. byTide: the ship rides and the pier does not; the picture for the nearest height of the tide. */
const P = require('../ground/places.cjs'), O = P.pier, PART = 'cargo_pier', D = O.deck, S = P.ships, DP = P.DEPTH, [HX0, HX1, HY0, HY1] = O.head, [TX0, TX1, TY0, TY1] = O.trestle.box, HOOK = require('../pieces/pier.cjs').HOOK, SIDE = HY1 + .4;
const list = [], T = (c, x, y, o = {}) => list.push(Object.assign({ c, x: +x.toFixed(2), y: +y.toFixed(2), part: PART }, o, { q: Object.assign({ z0: D }, o.q) })), B = (c, x, y, key, o) => T(c, x, y, Object.assign({ built: true, q: { key, shadow: false } }, o)), tide = (n) => ({ '-1.6': n + '_low', 0: n + '_mid', 1.6: n + '_high' });
/* what holds it up, from the far side to the near one: piles, then the planks over them (the floors), then the sides of the trestle */
for (let i = 0; i < O.trestle.bents; i++) B(['trestle_bent_dry', 'trestle_bent_shore'][i] || 'trestle_bent', (TX0 + TX1) / 2, TY0 + [10.725, 13.85][i] || TY1 - 1 - (O.trestle.bents - 1 - i) * 2.92, 243 - i * .01); /* the third stands where both its feet are in the water at the lowest tide */
for (const p of O.posts) T(p.face ? 'sea_post_face' : 'sea_post', ...p.at, { mark: p.id, built: true, q: { shadow: false } });
for (const [i, b] of O.bridges.entries()) B(i ? 'foot_bridge_east' : 'foot_bridge_west', b.from, b.y, b.y - .1, { w: b.to - b.from + 1 });
for (let k = 0; k < 3; k++) B('trestle_side', (TX0 + TX1) / 2, TY0 + k * (TY1 - TY0) / 3, 241.6 - k * .01); B('pipes_down_south', TX0 + .85, TY0 + .3, 241.55); B('pipes_down_north', TX0 + .85, TY1 + .25, TY1 + .25);
B('head_rail_west', HX0, HY0 + .05, HY0 + .05, { w: 18 }); B('head_rail_east', TX1, HY0 + .05, HY0 + .05, { w: 18 });
/* on the head */
T('derrick_rest', ...O.derrick.at, { mark: 'building.epw_derrick', built: true, withShip: 'derrick_work', w: 18 }); T('hoist_hut', ...O.hut.at, { mark: 'building.epw_pier_hut' }); T('hose_valves', ...O.valves);
for (const x of [285.3, 303, 310.4, 320.9]) T('bollard_bare', x, 241.1);
T('oil_hoses_mid', ...O.valves, { ship: 'tanker', built: true, byTide: tide('oil_hoses'), q: { shadow: false } }); T('sling_pallet', O.derrick.at[0] + HOOK[0], O.derrick.at[1] + HOOK[1] * DP, { ship: 'packet', built: true, q: { key: 240.2, shadow: false } });
T('ship_gangway_mid', S.tanker.middle - 13, SIDE - 2.3 * DP, { ship: 'tanker', built: true, byTide: tide('ship_gangway'), q: { shadow: false } }); T('ship_gangway_lying', 307.6, 239.9, { ship: '!tanker', built: true }); T('ship_brow_mid', S.packet.middle - 16.8, SIDE + .3 - 4.2 * DP, { ship: 'packet', built: true, byTide: tide('ship_brow'), q: { shadow: false } });
T('drums_three', 298.4, 234.5); T('fire_barrel', 313.4, 236.6, { lit: [[7, 9], [12, 13], [16, 18]], ship: false, wx: '!storm' }); T('hose_reel', 293.6, 233.9); T('s_life_ring', 306.6, 234.2); T('salt_sacks', 312.8, 234.5, { ship: 'packet' }); T('ec_pallet_boxes', 315.2, 234.7, { ship: 'packet' });
/* on the land: two tanks behind the net loft */
for (const t of O.tanks) T('fuel_tank', t.at[0], t.at[1] - t.across / 2 * DP, { mark: t.id, q: { z0: undefined } });
/* birds: the outer posts are theirs */
T('b_ep_corm_dry_s', 250.4, 236.3, { built: true, wx: '!storm', q: { z0: 4.35, key: 236.5 } }); T('b_ep_gull_se', 373.4, 236.3, { built: true, wx: '!storm', q: { z0: 4.35, key: 236.5 } });

/* ---- who works there. [id, job, picture, day, ship] as in people.cjs; and those who come over from the harbour */
const people = [['pier_keeper', 'keeps the pier: the lamps, the ladders and the fire in the drum', 'ep_fire_man', [[7, 9, 312.2, 237.05], [12, 13, 312.2, 237.05], [16, 18, 312.2, 237.05]], { ship: false }],
  ['pier_welder', 'mends the derrick between ships', 'ep_welder_wall', [[9, 12, 295.6, 234.7], [13, 16, 295.6, 234.7]], { ship: false }],
  ['pier_lines', 'takes the ship\'s lines, morning and evening', 'ep_coil', [[6.5, 7.6, 301.8, 240.2], [17.6, 18.5, 301.8, 240.2]], { ship: true }],
  ['pier_boxes_a', 'carries out what the ship brought', 'ep_box_flat_w', [[8, 12, 310.8, 235.3], [13, 16.5, 310.8, 235.3]], { ship: 'packet' }],
  ['pier_boxes_b', 'comes back for the next', 'ep_box_empty_s', [[8, 12, 304.1, 221], [13, 16.5, 304.1, 221]], { ship: 'packet' }]].map(([id, job, picture, day, o]) => [id, job, picture, day, Object.assign({ wx: '!storm', part: PART }, o)]);
const visits = { boy_rod: [13, 15, 311.4, 233.5, { ship: false, part: PART }], wharf_boss: [12.2, 14, 299.4, 240.6, { ship: true, part: PART }] };
const vehicles = [['ev_reefer_e', 307, 237.6, { t: [[8, 11], [13, 16]], ship: 'packet' }], ['v_oil_truck_e', 268, 50.2, { t: [[8.5, 9.5]], ship: false }], ['v_oil_truck_e', 268, 50.2, { t: [[14.5, 15.5]], ship: 'tanker' }]].map(([c, x, y, o]) => [c, x, y, Object.assign({ wx: '!storm', part: PART }, o)]);
const lamps = [['lamp_wharf', 285.3, 234.2, 'pier_head_1'], ['lamp_wharf', 308.4, 233.8, 'pier_head_2'], ['lamp_wharf', 321.2, 234, 'pier_head_3']];
const sounds = [['pier_empty', 'wind in the derrick\'s wires, a hook tapping its boom, water among the piles', [303, 238], 45, { loop: true, louder: 'with the wind', part: PART, ship: false }], ['pier_ship', 'a ship\'s generator, a winch taking up and letting go, the ship leaning on the timber', [[284, 243], [322, 243]], 95, { loop: true, hours: [[6.5, 18.5]], part: PART, ship: true }]];
/* ---- how often. Nothing is saved: it is worked out from the number of the day alone */
const calls = { every: 9, first: 5, hours: [6.5, 18.5], who: ['tanker', 'packet'], rule: 'days are counted from 1. A ship is due on day 5 and on every ninth day after it: the tanker first, then the packet, by turns. In at half past six, out at half past six in the evening. If that day is a storm day nobody comes, and the turn is lost.', shipOn: (day) => day >= 5 && (day - 5) % 9 === 0 ? ['tanker', 'packet'][(day - 5) / 9 % 2] : null };
module.exports = { list, people, visits, vehicles, lamps, sounds, calls, PART };
