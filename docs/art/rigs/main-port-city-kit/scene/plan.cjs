'use strict';
/* The two plans. Metres: x east, y south (down the picture); a building is set by its front wall's foot, everything else by its
   ground pivot. `node plan.cjs <key>` prints the plan as JSON for compose.py.
   gate : one block, the shopping block beside two Nine Mile Creek buildings, with a street, the quay and the harbour.
   key  : the waterfront from Spindle Row to the freight apron, two screens wide at the game's scale.
   quay, fish, mole, marina : the working harbour (plan-harbour.cjs).
   port : all of them as one waterfront, 741 by 264 m, cut into mini regions (plan-port.cjs). */
const SKY = { day: { time: 14, cloud: .1, wind: .3 }, dusk: { time: 20.75, cloud: .18, wind: .3 } };
const DROP = 56;                                                     // px: 2.3 m of quay wall above the water (harbour.cjs TIDE, DECK)
const BRICK = [{ role: 'gutter', w: .3, z: -.015 }, { role: 'kerb', w: .16, z: .14 }, { role: 'walk', w: 2.2, z: .125, surf: 'brick' }];
const SLAB = [{ role: 'gutter', w: .3, z: -.015 }, { role: 'kerb', w: .16, z: .14 }, { role: 'walk', w: 1.5, z: .125, surf: 'slab' }];
const street = (id, pts, o) => Object.assign({ id: 'finnigans.' + id, cls: 'town', crosswalk: 'a', pts }, o);
const setts = (id, pts, w, ends) => ({ ends, id: 'finnigans.' + id, cls: 'lane', group: 'setts', surf: 'setts', w, zone: null, crown: 0, ruts: null, pts });
const paving = (id, surf, pts, w, bands, group) => ({ id: 'finnigans.' + id, cls: 'walk', group: group || 'walk', surf, w, ends: 'flat', bands: bands || [], pts });
/* the promenade: two brick borders and a slab middle, a kerb to the quay's own coping */
const promenade = (x0, x1, y, w) => paving('promenade', 'slab', [[x0, y], [x1, y]], w || 2.2, [{ role: 'walk', w: 1.05, z: 0, surf: 'brick' }, { role: 'kerb', w: .25, z: .04 }], 'prom');
const I = (c, x, y, o) => Object.assign({ c, x, y }, o);
const at = (on, c, dx, dy, o) => Object.assign({ c, on, dx, dy }, o);        // on another cell: pixels from that cell's pivot
const row = (y, x, gap, names) => names.map((n) => { const w = W[n] || 9, it = I(n, x + w / 2, y); x += w + gap; return it; });
const W = { canneryLofts: 31, portPost: 8.5, portChandlery: 8.6, brickTerrace: 20.4, rowNavy: 5.4, rowOchre: 5.4, rowRose: 5.4, rowTeal: 5.4, bakerRow: 8, chandlersRow: 9, cornerGrocer: 11, cornerPilot: 10, cornerSavings: 9, cornerTeas: 9.5, customsHouse: 12, doubleShop: 13, dryGoods: 7.5, ferryOffice: 10, harbourPrint: 9, lampWick: 6, library: 15, milliner: 6.5, netLoft: 9, nettleHardware: 8, orielFlats: 8.5, pilotFlats: 11, ropeWarehouse: 13, saltWarehouse: 15, taylorFlats: 7, tideCafe: 6.5 };

/* ------------------------------------------------------------------------------------------------------------------------------ */
const gate = {
  w: 62, land: 49.5, h: 66, drop: DROP, seed: 97, hour: {},
  zone: () => 'grass',
  routes: [
    street('water_street', [[-4, 37.3], [66, 37.3]], { walkSurf: 'brick', bands: BRICK }),
    street('harbour_hill', [[33.2, -4], [33.2, 35.6]], { w: 4.8, stop: true, bands: SLAB }),
    setts('spindle_row', [[-4, 17.4], [66, 17.4]], 4.0), paving('row_walk', 'slab', [[-2, 15.1], [28.6, 15.1]], 1.0), paving('row_walk_e', 'slab', [[37.7, 15.1], [64, 15.1]], 1.0),
    promenade(-4, 66, 45.2), paving('court', 'slab', [[-2, 20.4], [28.6, 20.4]], 1.7), paving('court_e', 'slab', [[37.7, 20.4], [47, 20.4]], 1.7), paving('row_foot', 'slab', [[-2, 31.7], [28.4, 31.7]], .5), paving('row_foot_e', 'slab', [[38, 31.7], [64, 31.7]], .5),
  ],
  sheets: [{ c: 'quay_concrete', x: 9, y: 49.5 }, { c: 'quay_concrete_lamps', x: 27, y: 49.5 }, { c: 'quay_concrete', x: 45, y: 49.5 }, { c: 'quay_concrete_lamps', x: 63, y: 49.5 }],
  items: [
    ...row(14.6, .3, .25, ['orielFlats', 'dryGoods', 'cornerSavings']), ...row(14.6, 38, .3, ['chandlersRow', 'tideCafe', 'taylorFlats']),
    I('latch', 5.4, 31.6), I('kettle', 15.2, 31.6), I('bolt', 24.0, 31.6), I('nmc_post', 42.4, 31.6), I('nmc_chandlery', 51.8, 31.6), I('t_maple_a', 59.2, 30.9),
    // the pavements
    I('s_sandwich', 12.0, 32.9), I('m_produce_bins', 18.6, 32.6), I('p_theresa_sweep', 13.4, 33.3), I('p_rose_listen', 27.0, 33.4), I('p_claudette_talk', 26.1, 33.5), I('p_odile_parcel', 43.6, 33.5), I('p_hector_paper', 38.9, 33.6), I('s_lamp_basket', 9.6, 34.2), I('s_lamp_basket', 28.6, 34.2), I('s_lamp_basket', 47.2, 34.2), I('s_hydrant', 38.3, 34.4), I('s_bikes', 56.7, 33.4), I('p_marguerite_basket', 20.6, 33.7), I('p_junior_crate', 49.4, 33.9), I('p_leo_lean', 8.4, 32.3),
    I('v_stake_truck_w', 14.5, 36.0), I('v_sedan_blue_e', 44.6, 39.0), I('p_nella_walk', 28.3, 36.4), I('p_vey_walk', 28.0, 38.6), I('v_pickup_traps_e', 22.0, 39.0), I('v_suv_silver_s', 32.0, 25.2), I('p_ross_handtruck', 7.6, 34.1),
    // the sett lane behind, and the back courts
    I('v_panel_van_w', 9.6, 18.5), I('p_lionel_barrow', 18.6, 17.6), I('c_barrels', 21.6, 16.0), I('c_crates_stack', 24.4, 16.1), I('s_bins', 14.6, 20.4), I('s_oilskin_line', 52.8, 21.9), I('g_bed_wall', 58.6, 23.4), I('t_apple_small', 57.4, 24.6), I('g_hedge_low_ew', 49.8, 23.0), I('g_hedge_low_ew', 53.7, 23.0),
    I('p_pell_walk', 41.0, 17.0), I('p_hubert_idle', 44.6, 16.1), I('s_planter_round', 47.6, 15.6), I('s_planter_round', 54.0, 15.6), I('s_bikes', 57.6, 16.2), I('v_suv_green_w', 55.4, 18.7), I('p_lucie_play', 26.2, 18.6), I('c_sacks', 5.0, 15.9), I('c_lumber', 39.6, 20.6), I('s_lamp_post', 28.4, 15.6), I('s_lamp_post', 38.2, 15.6),
    // the promenade and the quay
    ...[3.2, 13.8, 24.0, 50.2, 59.6].map((x, k) => I(['t_maple_a', 't_maple_b', 't_oak_young', 't_maple_b', 't_oak_a'][k], x, 43.0)), I('m_stall_produce', 8.4, 44.3), I('m_stall_bread', 18.6, 44.3), I('m_stall_fish', 38.6, 44.6), I('m_stall_flowers', 43.6, 44.6),
    I('p_celeste_look', 9.2, 45.3), I('p_ione_clap', 19.6, 45.4), I('p_gisele_look', 38.0, 45.6), I('p_monger_wait', 40.9, 44.2), I('s_bench', 28.6, 44.6), I('p_bench_alma_hubert', 54.6, 44.6), I('p_eileen_walk', 31.2, 45.9), I('p_elsi_walk', 32.2, 46.1), I('s_lamp_post', 11.0, 46.7), I('s_lamp_post', 48.0, 46.7), I('b_gull_peck_se', 23.4, 46.3), I('b_gull_walk_w', 22.4, 46.8), I('b_gull_stand_e', 45.8, 47.2),
    I('c_traps_stack', 3.4, 47.6), I('c_traps_low', 6.8, 47.8), I('c_rope_coils', 9.6, 48.4), I('c_pallet_totes', 14.6, 47.7), I('c_fish_tubs', 17.4, 47.8), I('p_armand_trap', 11.9, 48.3), I('p_wendell_tally', 16.0, 48.8), I('p_dougie_tote', 20.0, 48.6), I('c_barrels', 53.6, 47.8), I('c_net_pile', 57.4, 48.0), I('p_dan_rod', 34.6, 49.1), I('piece_bollard', 25.4, 49.0), I('piece_bollard', 36.6, 49.0), I('piece_bollard', 5.6, 49.0),
  ],
  water: [
    I('lobster_e', 14.4, 52.0), I('cape_w', 41.5, 57.6, { wake: 1 }), I('dory_sw', 30.6, 53.4), I('punt_e', 55.6, 52.2), I('b_gull_float_e', 25, 60.2), I('b_gull_float_sw', 26.4, 61.0),
  ],
  lines: [{ on: 'lobster_e', at: [190, -64], to: [25.4, 49.0], z: .4, sag: 7 }, { on: 'lobster_e', at: [-182, -54], to: [5.6, 49.0], z: .4, sag: 6 }, { on: 'lobster_e', at: [120, -72], to: [12.4, 49.4], z: .1, sag: 4 }],
  sky: [I('b_gull_glide_sw', 35.4, 47, { z: 5 }), I('b_gull_fly_w', 48.5, 54, { z: 6 }), I('b_gull_fly_se', 21.5, 55, { z: 4 })],
};
module.exports = { SKY, DROP, gate };
try { module.exports.key = require('./plan-key.cjs')({ DROP, BRICK, SLAB, street, setts, paving, promenade, I, at, row, W }); } catch (e) { if (e.code !== 'MODULE_NOT_FOUND') throw e; }
{ const lib = { DROP, BRICK, SLAB, street, setts, paving, promenade, I, at, row, W }; Object.assign(module.exports, require('./plan-harbour.cjs')(lib)); }
module.exports.port = require('./plan-port.cjs')(module.exports, { DROP, BRICK, SLAB, street, setts, paving, promenade, I, W });
module.exports.region = require('./plan-region.cjs')(module.exports.port, { DROP, SLAB, street, setts, paving, I, W });
for (const k of Object.keys(module.exports).filter(k => module.exports[k].land)) if (module.exports[k]) { const p = module.exports[k]; p.sea = (p.h * 32 - p.land * 32 - p.drop) / 32; }
if (require.main === module) process.stdout.write(JSON.stringify(module.exports[process.argv[2]]));
