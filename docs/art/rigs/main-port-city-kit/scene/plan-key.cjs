'use strict';
/* The key scene, west to east: Spindle Row's shops, the hotel over the park basin, the main street up to the civic square, the chapel
   and its close, the Exchange, the freight lane, the freight apron. South to north: harbour, quay, promenade, Water Street, the front
   row, Upper Street, the second row and the square, a sett lane, the third row. */
module.exports = ({ DROP, BRICK, SLAB, street, setts, paving, promenade, I, at, row }) => {
  const FRONT = 48, UPPER = 29.5, BACK = 13.5, EDGE = 66.4;
  const quay = (c, x) => ({ c, x, y: EDGE });
  return {
    w: 143, land: EDGE, h: 84, drop: DROP, seed: 97, strips: [0, 33, 58, 84, 107, 126, 143],
    zone: () => 'grass',
    routes: [
      street('water_street', [[-4, 53.7], [111, 53.7]], { ends: 'flat', walkSurf: 'brick', bands: BRICK }),
      street('spindle_hill', [[32.55, -4], [32.55, 52]], { w: 4.8, stop: true, bands: SLAB }),
      street('landing_street', [[66.35, 36.4], [66.35, 52]], { w: 4.8, stop: true, walkSurf: 'brick', bands: SLAB.map(b => b.role === 'walk' ? { ...b, surf: 'brick' } : b) }),
      street('upper_street', [[-4, 34.2], [147, 34.2]], { w: 5.2, bands: SLAB }),
      setts('chapel_lane', [[89.4, 35], [89.4, 53]], 2.8), setts('freight_lane', [[113, 35], [113, 60]], 2.8), setts('back_lane', [[-4, 16.3], [147, 16.3]], 3.4),
      setts('apron', [[110.9, 56], [147, 56]], 17, 'flat'), { ...setts('apron_gate', [[110.9, 56], [115, 56]], 17, 'flat'), group: 'gate', pri: 7 },
      paving('back_walk', 'slab', [[-2, 13.9], [28, 13.9]], 1.0), paving('back_walk_e', 'slab', [[37, 13.9], [146, 13.9]], 1.0),
      promenade(-4, 111, 61.6), paving('landing', 'slab', [[33.4, 65.2], [66.6, 65.2]], 2.4), 
      paving('forecourt_hotel', 'slab', [[37.2, 47.2], [62, 47.2]], 2.2), paving('forecourt_exchange', 'slab', [[91, 47.2], [111.6, 47.2]], 2.2), paving('forecourt_chapel', 'slab', [[73.6, 47.2], [83.6, 47.2]], 2.2),
      paving('foot_w', 'slab', [[-2, 48.1], [28, 48.1]], .5), paving('foot_u', 'slab', [[-2, 29.6], [28, 29.6]], .5), paving('foot_u2', 'slab', [[37, 29.6], [56.6, 29.6]], .5), paving('foot_u3', 'slab', [[92, 29.6], [146, 29.6]], .5),
      // the square: a brick way on the street's own axis, a slab way across, brick round the bandstand and the fountain
      paving('square_axis', 'brick', [[66.35, 17.6], [66.35, 30.4]], 3.4, [], 'sq'), paving('square_way', 'slab', [[56.6, 23.4], [92, 23.4]], 2.2, [], 'sq2'),
      paving('square_stand', 'brick', [[61.8, 23.4], [70.9, 23.4]], 8.4, [], 'sq'), paving('fountain_court', 'brick', [[85.8, 23.4], [91.6, 23.4]], 5.6, [], 'sq'),
    ],
    sheets: [quay('quay_concrete', 7), quay('quay_concrete_lamps', 25), quay('wall_granite_norail', 38), quay('wall_granite', 46), quay('wall_granite_norail', 54), quay('wall_granite', 62),
      quay('quay_block', 73.5), quay('quay_block_plain', 88.5), quay('quay_concrete_plain', 105), quay('quay_concrete_lamps', 123), quay('quay_concrete_plain', 141), quay('landing_steps', 37.2)],
    items: [
      // trees over the roofs at the back
      ...[[1.6, 'maple_a'], [6.0, 'oak_a'], [10.6, 'birch_a'], [15.4, 'maple_b'], [19.6, 'spruce'], [38.6, 'maple_b'], [43.0, 'oak_young'], [55.2, 'maple_a'], [88.6, 'birch_a'], [107.8, 'maple_a']].map(([x, k]) => I('t_' + k, x, 3.0)),
      // the third row, and the square's north side
      ...row(BACK, .2, .2, ['brickTerrace', 'taylorFlats']), ...row(BACK, 37.2, 0, ['rowNavy', 'rowOchre', 'rowRose', 'rowTeal']), I('library', 66.35, BACK - .4), ...row(BACK, 74.4, .3, ['pilotFlats', 'dryGoods', 'doubleShop', 'bakerRow', 'harbourPrint', 'chandlersRow', 'rowOchre', 'rowNavy']),
      // the second row, on Upper Street: the port's own post office and chandlery
      I('portPost', 4.45, UPPER), I('portChandlery', 13.2, UPPER), I('cornerGrocer', 23.0, UPPER), I('cornerPilot', 42.2, UPPER), I('customsHouse', 50.8, UPPER), I('ropeWarehouse', 99.2, UPPER), I('lampWick', 109, UPPER), I('saltWarehouse', 123.4, UPPER), I('netLoft', 135.6, UPPER), I('t_maple_a', 141.2, 28.4),
      // the front row
      I('latch', 5.2, FRONT), I('kettle', 15.0, FRONT), I('bolt', 23.8, FRONT), I('hotel', 49.6, 46), I('chapel', 78.6, 46), I('exchange', 101.4, 46, { eve: 'exchange_eve' }), I('shed', 129.4, 47),
      // back gardens and the lane
      I('t_apple', 15.4, 20.6), I('leanShed', 11.6, 19.9), I('s_oilskin_line', 7.2, 18.9), I('g_hedge_low_ew', 18.6, 18.6), I('p_by_boy', 24.6, 17.0), I('p_lionel_barrow', 40.4, 16.4), I('s_bins', 29.0, 14.4), I('v_pickup_red_w', 80.6, 16.9), I('p_by_elder', 90.0, 16.8), I('p_hubert_idle', 89.4, 43.6), I('c_barrels', 109.6, 15.0), I('s_bikes', 78.4, 15.0), I('t_maple_a', 88.6, 20.2),
      // the square
      I('s_bandstand', 66.35, 24.6), I('s_fountain', 88.6, 24.0), I('t_oak_a', 59.2, 21.4), I('t_maple_b', 58.6, 28.4), I('t_maple_a', 73.4, 21.0), I('t_oak_young', 73.0, 28.8), I('t_maple_b', 91.6, 20.8), I('s_flagpole', 62.0, 19.4), I('s_bench', 61.2, 24.3), I('p_bench_eileen', 71.4, 24.3), I('p_mara_fiddle', 66.0, 26.4), I('p_ione_clap', 63.9, 27.2), I('p_lucie_play', 68.4, 27.0), I('p_basil_talk', 61.6, 26.8), I('p_rose_listen', 62.6, 26.8), I('g_bed_rose', 63.2, 20.2), I('g_bed_perennial', 69.6, 20.2), I('b_gull_stand_sw', 86.4, 25.6), I('p_sam_rod', 94.2, 66.1), 
      // Upper Street
      I('v_suv_blue_e', 7.4, 35.6), I('v_suv_green_w', 20.6, 32.9), I('v_van_champagne_n', 67.6, 39.4), I('v_panel_van_w', 91.6, 32.9), I('v_moving_truck_e', 118.6, 35.5), I('p_by_dress', 29.8, 31.2), I('p_marie_mop', 9.0, 30.4), I('p_orrin_mug', 19.4, 30.3), I('s_lamp_acorn', 28.0, 31.3), I('s_lamp_acorn', 37.2, 31.3), I('s_lamp_acorn', 62.0, 31.0), I('s_lamp_acorn', 70.8, 31.0), I('s_lamp_acorn', 87.4, 31.0), I('s_lamp_acorn', 112.0, 31.0), I('s_lamp_acorn', 1.2, 31.0), I('s_power_pole_tx', 115.0, 30.8), I('s_power_pole', 130.6, 30.8), I('t_maple_young', 90.6, 30.4),
      // Spindle Hill, Landing Street, Chapel Lane
      I('v_service_s', 31.3, 43.4), I('v_sedan_silver_n', 33.8, 38.6), I('p_by_peacoat', 29.4, 41.6), I('p_by_girl', 35.7, 43.8), I('v_suv_silver_s', 31.3, 21.6), I('v_pickup_work_s', 31.3, 6.0), I('p_by_coveralls', 36.0, 24.2), I('v_sedan_maroon_s', 65.1, 43.2), I('p_by_porter', 62.9, 40.4), I('p_by_visitor', 69.9, 44.4), I('p_by_visitor_two', 70.6, 44.0), I('s_planter_square', 62.6, 37.6), I('s_planter_square', 62.6, 43.2), I('s_planter_square', 70.1, 40.2), I('s_planter_square', 70.1, 46.2), I('s_post_box', 36.1, 47.0), I('g_hedge_tall_ns', 87.2, 44.0), I('t_cedar_a', 87.0, 38.6), I('t_cedar_small', 71.6, 47.0), I('t_cedar_small', 86.2, 47.0), I('s_notice_board', 72.6, 48.2), I('c_sacks', 113.6, 43.0), I('p_ross_handtruck', 113.0, 46.0),
      // the front pavement
      I('p_leo_lean', 8.2, 48.7), I('s_sandwich', 12.0, 49.3), I('m_produce_bins', 18.4, 49.0), I('p_theresa_sweep', 13.2, 49.7), I('p_marguerite_basket', 20.4, 50.0), I('p_by_baker', 16.6, 48.9), I('p_claudette_talk', 26.0, 49.9), I('p_fernand_laugh', 27.0, 49.8), I('s_lamp_basket', 9.4, 50.6), I('s_lamp_basket', 19.6, 50.6), I('s_lamp_basket', 28.2, 50.6), I('s_hydrant', 37.4, 50.8), I('s_lamp_basket', 41.0, 50.6), I('s_lamp_basket', 58.2, 50.6), I('s_lamp_basket', 74.0, 50.6), I('s_lamp_basket', 85.0, 50.6), I('s_lamp_basket', 95.4, 50.6), I('s_lamp_basket', 107.4, 50.6), I('s_cafe_navy', 39.6, 48.6), I('s_cafe_plain', 43.2, 48.7), I('s_cafe_navy', 56.2, 48.6), I('s_cafe_navy', 59.8, 48.6), I('p_odile_parcel', 53.6, 49.4), I('p_tobin_wave', 51.2, 49.6), I('p_by_pair_a', 76.6, 49.5), I('p_by_pair_b', 77.6, 49.6), I('s_bench', 82.6, 49.2), I('p_wendell_tally', 104.8, 49.5), I('p_by_suit', 98.4, 50.0), I('p_by_cardigan', 90.0, 49.8), I('s_news_boxes', 93.2, 49.4), I('s_bikes', 109.4, 49.4), I('b_gull_perch_nw', 97.6, 49.8),
      // Water Street
      I('v_stake_truck_w', 14.4, 52.6), I('v_sedan_blue_e', 6.9, 55.4), I('v_pickup_traps_e', 17.0, 55.5), I('v_fish_reefer_w', 45.6, 52.6), I('v_van_teal_e', 55.4, 55.4), I('v_oil_truck_e', 76.0, 55.5), I('v_parcel_truck_n', 33.8, 29.0), I('v_fish_reefer_e', 97.6, 55.5), I('v_sedan_cream_w', 88.0, 52.6), I('p_junior_crate', 27.9, 53.0), I('p_by_sundress', 27.6, 55.9),
      // the promenade: trees, the market, benches
      ...[[2.6, 'a'], [12.8, 'b'], [22.6, 'a'], [33.0, 'b'], [42.4, 'a'], [61.2, 'b'], [71.4, 'a'], [81.2, 'b'], [91.4, 'a'], [101.6, 'b']].map(([x, k]) => I('t_maple_' + k, x, 60.1)), I('t_oak_young', 109.4, 60.3), I('t_oak_young', 52.0, 60.1),
      I('m_stall_produce', 6.6, 61.6), I('m_stall_bread', 10.4, 61.6), I('m_stall_wares', 17.4, 61.6), I('m_stall_fish', 27.0, 61.7), I('m_stall_flowers', 85.4, 61.6), I('m_stall_produce2', 95.4, 61.6), I('p_celeste_look', 7.4, 62.6), I('p_gisele_look', 26.4, 62.7), I('p_monger_wait', 29.2, 61.4), I('p_bernadette_pail', 13.6, 62.6), I('p_yvette_trap', 21.8, 63.0), I('s_bunting', 13.9, 60.9), I('s_string_lights', 90.4, 60.9), I('m_ice_chest', 23.9, 61.6), I('p_by_captain', 96.6, 62.7), I('p_hector_paper', 82.6, 62.4), I('p_by_hoodie', 35.0, 62.8),
      I('p_bench_alma_hubert', 47.0, 61.6), I('s_bench', 57.0, 61.6), I('s_kiosk', 38.0, 61.4), I('s_planter_bench', 74.4, 61.6), I('g_bed_hydrangea', 43.8, 61.4), I('g_bed_hydrangea', 60.0, 61.4), I('p_eileen_walk', 55.2, 63.0), I('p_elsi_walk', 56.2, 63.2), I('p_vey_walk', 70.4, 63.1), I('p_nella_walk', 99.6, 63.0), I('p_dan_rod', 76.4, 66.0), I('s_life_ring', 49.0, 65.6), I('s_bus_shelter', 77.4, 61.0), I('s_anchor', 65.0, 63.0),
      ...[4.4, 15.4, 36.0, 44.6, 59.6, 68.6, 79.0, 93.0, 103.6].map(x => I('s_lamp_post', x, 63.9)), I('b_gull_walk_w', 35.0, 63.2), I('b_gull_peck_se', 31.6, 63.4), I('b_gull_stand_e', 63.4, 65.2),
      // the fishing quay
      I('c_traps_stack', 2.6, 64.8), I('c_traps_low', 6.4, 64.9), I('c_buoy_rack', 10.4, 64.7), I('c_net_frame', 20.6, 64.6), I('c_rope_coils', 13.6, 65.5), I('c_fish_tubs', 17.0, 65.0), I('c_pallet_totes', 24.6, 64.8), I('c_net_pile', 30.6, 65.2), I('p_armand_trap', 8.6, 65.7), I('p_dougie_tote', 18.8, 65.8), I('p_alban_fish', 28.8, 62.9), I('p_angus_cart', 26.8, 65.6), I('piece_bollard', 3.4, 66.0), I('piece_bollard', 15.0, 66.0), I('piece_bollard', 31.6, 66.0),
      // the working quay below the Exchange
      I('piece_bollard', 68.0, 66.0), I('piece_bollard', 79.6, 66.0), I('piece_bollard', 98.4, 66.0), I('c_crates_stack', 82.6, 65.0), I('c_lumber', 86.4, 65.2), I('c_barrels', 95.4, 65.0), I('c_pallets_pair', 101.0, 65.0), I('p_monique_setdown', 103.6, 65.4), I('c_sacks', 106.6, 65.2),
      // the freight apron
      I('crane', 130.0, 61.0, { key: 69.6 }), I('v_flatbed_e', 121.4, 52.2), I('v_forklift_pallet_e', 118.2, 56.8), I('v_forklift_s', 138.6, 56.8), I('c_pallet_cartons', 127.4, 50.4), I('c_plant_totes', 124.2, 57.6), I('c_pallets_pair', 138.6, 62.0), I('c_pallet_totes', 135.0, 63.6), I('c_pallets_empty', 113.6, 63.4), I('c_hand_truck', 114.8, 50.0), I('p_by_mate', 127.0, 64.0), I('c_crates_few', 139.8, 50.6), I('c_barrels', 114.4, 60.0), I('piece_bollard', 109.6, 66.0), I('piece_bollard', 131.6, 66.0), I('s_bollards', 112.2, 60.4),
    ].filter(i => i.y > 0),
    water: [
      I('dragger_e', 16.6, 69.9), I('cape_w', 24.5, 78.4, { wake: 1.1 }), I('marina_float', 52.4, EDGE), at('marina_float', 'sloop_n', -274, 330), at('marina_float', 'skiff_n', -91, 300), at('marina_float', 'cruiser_n', 91, 322), at('marina_float', 'tender_n', 274, 300), at('marina_float', 'p_by_deckhand', -190, 196), at('marina_float', 'p_pell_walk', 120, 200),
      at('cape_w', 'p_paul_boathook', 96, -26), at('dragger_e', 'p_rene_haul', 48, -22), I('dory_sw', 36.6, 73.2), I('lobster_w', 71.4, 68.9), I('tug_e', 89.6, 70.4), I('barge_e_loaded', 120.0, 69.2), I('punt_e', 105.4, 68.2), at('barge_e_loaded', 'p_by_docker', -96, 6), I('punt_nw', 69.0, 77.2), I('sloop_sail_nw', 135.4, 78.8, { wake: .5 }), I('tender_e', 103.0, 78.4, { wake: .8 }), I('b_gull_float_e', 41.0, 81.2), I('b_gull_float_sw', 42.2, 81.8), I('b_cormorant_float', 116.0, 80.2), I('b_gull_float_e', 9.6, 76.0),
    ],
    lines: [{ on: 'dragger_e', at: [384, -96], to: [31.6, 66.0], z: .4, sag: 5 }, { on: 'dragger_e', at: [-392, -70], to: [3.4, 66.0], z: .4, sag: 6 }, { on: 'lobster_w', at: [-186, -64], to: [68.0, 66.0], z: .4, sag: 4 }, { on: 'lobster_w', at: [184, -54], to: [79.6, 66.0], z: .4, sag: 5 }, { on: 'tug_e', at: [-330, -84], to: [79.6, 66.0], z: .4, sag: 5 }, { on: 'tug_e', at: [350, -100], to: [98.4, 66.0], z: .4, sag: 4 }, { on: 'barge_e_loaded', at: [-256, -66], to: [109.6, 66.0], z: .4, sag: 4 }, { on: 'barge_e_loaded', at: [262, -66], to: [131.6, 66.0], z: .4, sag: 8 },
      ...[-38, 38].flatMap(d => [{ on: 's_power_pole_tx', at: [d, -211], to: [130.6 + d / 32, 30.8], z: 8.6, sag: 14, wire: true }, { on: 's_power_pole', at: [d, -211], to: [146.2 + d / 32, 30.8], z: 8.6, sag: 14, wire: true }])],
    sky: [I('b_gull_glide_sw', 34, 70, { z: 5 }), I('b_gull_fly_w', 61, 72, { z: 5 }), I('b_gull_fly_se', 20, 74, { z: 6 }), I('b_gull_fly_e', 104, 75, { z: 5 }), I('b_gull_glide_ne', 124, 79, { z: 4 }), I('b_gull_land', 29.6, 66.4, { z: 1.6 })],
  };
};
