'use strict';
/* The whole waterfront, laid as one plan: Battery Wood and the Passenger Mole, the marinas, the first key scene, the Fish Quay, the Long
   Quay and the turning basin. The five scenes stand in it as they were drawn; this file says where, joins their streets, their quays and
   their trees, and fills the ground between them. Metres, x east from the headland's west edge, y south from the back lane's gardens.
   Too wide for one picture at the game's scale, so it is cut into the mini regions named in `regions`, which join to the pixel. */
module.exports = (plans, { DROP, BRICK, SLAB, street, setts, paving, promenade, I, W }) => {
  const { key, fish, quay, mole, marina } = plans, many = (n, f) => [...Array(n)].map((_, i) => f(i));
  const X = { marina: 64, key: 268, fish: 411, quay: 545, end: 741 }, MOLE = [44, 168], EDGE = 66.4, EDGE_E = 80.4, STEP = 519, STREET = 34.2, ROW2 = 29.5, ROW3 = 13.5, H = 264;
  const hash = (a, b, s) => { let h = (Math.imul(a | 0, 374761393) + Math.imul(b | 0, 668265263) + Math.imul(s | 0, 1442695041)) | 0; h = Math.imul(h ^ (h >>> 13), 1274126177); return ((h ^ (h >>> 16)) >>> 0 & 0xffff) / 65536; };

  const soft = (x, y, s) => { const i = Math.floor(x), j = Math.floor(y), f = (t) => t * t * (3 - 2 * t), u = f(x - i), v = f(y - j); return (hash(i, j, s) * (1 - u) + hash(i + 1, j, s) * u) * (1 - v) + (hash(i, j + 1, s) * (1 - u) + hash(i + 1, j + 1, s) * u) * v; };

  /* ---- the headland: its shore, its road, its boardwalk */
  const EAST = [[66, 60], [65, 66.4], [61, 69.5], [55.5, 73], [51, 79], [47.5, 88], [44, 97], [41.5, 108], [40, 120], [39, 134], [38, 150], [38.5, 166], [40, 180], [42.5, 192], [45, 200], [47, 204]];
  const shoreX = (y) => { if (y <= EAST[0][1]) return EAST[0][0]; for (let i = 0; i + 1 < EAST.length; i++) if (y <= EAST[i + 1][1]) return EAST[i][0] + (EAST[i + 1][0] - EAST[i][0]) * (y - EAST[i][1]) / (EAST[i + 1][1] - EAST[i][1]); return 47; };
  const SOUTH = [[47, 236.8], [45, 240], [40, 243.4], [33, 245.4], [27, 249], [19, 250.6], [10, 253], [-3, 253.6]], shoreY = (x) => { for (let i = 0; i + 1 < SOUTH.length; i++) if (x >= SOUTH[i + 1][0]) return SOUTH[i + 1][1] + (SOUTH[i][1] - SOUTH[i + 1][1]) * (x - SOUTH[i + 1][0]) / (SOUTH[i][0] - SOUTH[i + 1][0]); return 253; };
  const ROAD = [[96, 225.2], [70, 225.2], [52, 225.2], [42, 225], [32, 221.4], [24.5, 212], [21, 198], [19, 180], [18, 160], [18, 140], [18.4, 118], [19, 98], [20, 78], [22, 62], [27, 47], [36, 37.4], [46, 34.6], [56, STREET], [66, STREET], [160, STREET], [400, STREET], [560, STREET], [X.end + 6, STREET]];
  const BOARDS = [[68, 61.6], [62, 62.6], [56, 67], [50, 72.6], [45.6, 81], [42.6, 91], [39.6, 101], [37.6, 112], [36.2, 124], [35.2, 138], [34.4, 152], [34.8, 166], [36.4, 180], [38.8, 191], [41, 199], [42.6, 205.1], [48, 205.1]];
  const off = (pts, x, y) => { let b = 1e9; for (let i = 0; i + 1 < pts.length; i++) { const [x0, y0] = pts[i], [x1, y1] = pts[i + 1], t = Math.max(0, Math.min(1, ((x - x0) * (x1 - x0) + (y - y0) * (y1 - y0)) / ((x1 - x0) ** 2 + (y1 - y0) ** 2))); b = Math.min(b, Math.hypot(x - x0 - t * (x1 - x0), y - y0 - t * (y1 - y0))); } return b; };

  /* ---- a scene's pieces, moved. `dy(i, kind)` gives the move south, or null to leave the piece out; the people and the trees come from the newer rigs */
  const PROM = ['y_ash_a', 'y_redmaple_st_b', 'y_ash_b', 'y_birch_st_a', 'y_ash_a', 'y_sugarmaple_st_a', 'y_ash_b', 'y_birch_st_b'];
  const TREES = { t_maple_a: 'y_redmaple_st_a', t_maple_b: 'y_sugarmaple_st_b', t_maple_young: 'y_ash_a', t_oak_a: 'y_oak_st_b', t_oak_young: 'y_ash_b', t_birch_a: 'y_birch_st_a', t_birch_young: 'y_birch_st_b', t_cedar_a: 'y_cedar_a', t_cedar_small: 'y_cedar_st_b', t_spruce: 'y_spruce_a', t_apple: 'y_apple_a', t_apple_small: 'y_apple_b' };
  const out = { sheets: [], items: [], water: [], sky: [], lines: [] };
  const NUDGE = { 'fish:coldstore': [-3, 0], 'quay:portcontrol': [1.5, 0], 'fish:seiner_e': [-3, 0], 'fish:lifeboat_e': [-7, 2],
    'fish:tallcrane_b': [4.8, -1.4], 'fish:boxes_c': [4.8, -2.4] };          // where two scenes met too closely, and the four cranes on one track
  const SWAP = { 'fish:netLoft': 'nettleHardware', 'marina:cornerGrocer': 'cornerTeas' };          // the same shop front never twice on one screen
  const newer = (j) => { if (/^p_/.test(j.c)) j.c = 'q_' + j.c.slice(2); else if (/^t_/.test(j.c)) j.c = j.y > 58 && j.y < 62.5 ? PROM[Math.round(j.x / 10) % 8] : TREES[j.c]; return j; };
  const put = (k, ...L) => out[k].push(...L.map(newer));
  const take = (p, tag, dx, dy) => { const gone = new Set(); for (const k of ['sheets', 'items', 'water', 'sky']) for (const i of p[k]) { const j = Object.assign({}, i, { id: tag + ':' + (i.id || i.c) }); if (i.on) { if (gone.has(i.on)) continue; j.on = tag + ':' + i.on; } else { const d = dy(i, k); if (d == null) { gone.add(i.id || i.c); continue; } j.x += dx; j.y += d; if (j.key != null) j.key += d; if (SWAP[j.id]) j.c = SWAP[j.id]; const n = NUDGE[j.id]; if (n) { j.x += n[0]; j.y += n[1]; } } put(k, j); }
    for (const l of p.lines) out.lines.push(Object.assign({}, l, { on: tag + ':' + l.on, to: [l.to[0] + dx, l.to[1] + dy({ y: l.to[1], x: l.to[0], line: 1 }, 'lines')] })); };
  const lay = (y, x, seq) => { const L = []; for (const n of seq) if (typeof n === 'number') x += n; else { const w = W[n] || 9; L.push(I(n, x + w / 2, y)); x += w + .3; } return L; };
  const road = (p, id) => p.routes.find(r => r.id === 'finnigans.' + id), moved = (r, dx, dy, o) => Object.assign({}, r, { pts: r.pts.map(q => [q[0] + dx, q[1] + dy]) }, o);

  /* ---- THE MARINAS : the road drawn in to the main street's line, the walk to the first scene's promenade */
  const yard = (i) => i.x > 103.5 && i.x < 140.5;
  take(marina, 'marina', X.marina, (i, k) => k === 'items' && i.y === 8.8 ? null : k === 'items' && i.y < 7.5 ? (i.x < 109 ? null : 20.7) : k === 'water' || k === 'sheets' || k === 'sky' || k === 'lines' ? 24.4 : i.y < 19 ? 19 : i.y < 36 || yard(i) || i.y > 40.4 ? (i.c === 'bakerRow' ? null : 24.4) : 23.4);
  put('items', ...lay(ROW2, X.marina + .2, ['rowTeal', 'rowNavy', 'rowRose', 'rowOchre', 'cornerTeas', 'orielFlats', 'pilotFlats', 'taylorFlats', 'milliner', 'lampWick', 'brickTerrace']), ...lay(ROW2, X.marina + 120, ['rowOchre', 'rowRose', 'rowTeal', 'rowNavy', 5, 'doubleShop', 'cornerPilot', 4, 'pilotFlats', 'orielFlats']), ...lay(ROW3, 243, ['nettleHardware', 1.4, 'dryGoods']));
  /* ---- THE FIRST KEY SCENE : as it stands */
  take(key, 'key', X.key, () => 0);
  for (const l of out.lines) if (l.on === 'key:s_power_pole') l.to = [429 + (l.to[0] > X.key + 146.2 ? 1 : -1) * 38 / 32, 31.2];
  /* ---- THE FISH QUAY */
  take(fish, 'fish', X.fish, (i, k) => (k === 'items' && i.y === 10.2) || (k === 'sheets' && i.y === 62) ? null : k === 'items' && i.y < 21 ? 18 : 18.4);
  { const D = { v_forklift_pallet_w: [4.6, 2.2], q_by_docker: [3.4, 0], c_barrels: [2.6, 0], c_pallets_pair: [2.8, 0] }; for (const i of out.items) if (i.x > 530 && i.y > 66 && D[i.c]) { i.x += D[i.c][0]; i.y += D[i.c][1]; } }          // clear of the crane, which stands wholly on the stepped quay
  put('items', ...lay(ROW2, 417.9, ['pilotFlats', 'cornerGrocer', 'cornerPilot', 'rowTeal', 'rowOchre', 'rowNavy', 5, 'ropeWarehouse', 'harbourPrint', 'chandlersRow', 'nettleHardware', 'doubleShop', 4.5, 'cornerSavings']), ...lay(ROW3, 419, ['taylorFlats', 'rowRose', 2.4, 'dryGoods']));
  /* ---- THE LONG QUAY */
  take(quay, 'quay', X.quay, (i, k) => (k === 'items' && i.y === 11.4) || k === 'sheets' ? null : k === 'items' && i.y < 24 ? 16.6 : k === 'items' && i.y < 26.6 ? 17.8 : 18.4);
  put('items', ...lay(ROW2, 555.8, ['saltWarehouse', 'netLoft', 'doubleShop', 'harbourPrint', 5, 'brickTerrace', 'pilotFlats', 'dryGoods', 'canneryLofts', 5, 'lampWick', 'chandlersRow', 'cornerGrocer', 'taylorFlats', 'rowNavy', 'rowOchre', 'rowTeal']), ...lay(ROW3, 557, ['ropeWarehouse', 3, 'cornerPilot']));
  put('sheets', ...many(13, k => ({ c: ['quay_concrete', 'quay_concrete_lamps', 'quay_concrete_plain'][k % 3], x: STEP + 9 + 18 * k, y: EDGE_E })));
  /* one track under all four cranes. It lies among the sheets, so their shade falls on it, and what stood on the rails stands clear of them */
  put('sheets', I('crane_rail', X.quay + 30.9, 70.25)); { const mast = out.items.find(i => i.id === 'quay:floodmast' && i.y === 67.8); mast.y = 65.8; for (const i of out.items) if (/^(c_|q_by_docker)/.test(i.c) && i.x > 520 && i.x < 632 && i.y > 75.2 && i.y < 76.6) i.y = 75.2; }
  /* ---- THE PASSENGER MOLE */
  take(mole, 'mole', MOLE[0], () => MOLE[1]);

  /* ---- small mends to the scenes now that they are one: the one piece nearest a place is moved, swapped for another, or left out */
  const mend = (k, c, x, y, o) => { const L = out[k].filter(i => i.c === c && Math.hypot(i.x - x, i.y - y) < 1.5); if (L.length !== 1) throw new Error('mend ' + c + ' at ' + [x, y] + ': ' + L.length); Object.assign(L[0], o); };
  mend('items', 'rowNavy', 410.1, 13.5, { x: 264.4 });                                   // it stood in Cooper Street
  mend('items', 'leanShed', 279.6, 19.9, { skip: 1 }); mend('items', 's_bikes', 346.4, 15, { x: 343.4 });
  mend('items', 'v_reefer_trailer_w', 485, 33, { c: 'v_pickup_red_w' }); mend('items', 'v_box_trailer_e', 615, 35.9, { c: 'v_fish_reefer_e' }); mend('items', 'v_reefer_trailer_w', 658, 32.9, { c: 'v_panel_van_w' });          // no trailer stands in the road without its truck
  mend('water', 'lobster_n', 501.2, 73.2, { id: 'fish:lobster_2' }); mend('water', 'capeb_n', 506.2, 73.2, { id: 'fish:capeb_2' });
  for (const [id, ax, ay, x, sag] of [['capeb_n', -8, -200, 3, 3], ['lobster_n', -8, -181, 8.6, 3], ['carrier_n', -6, -196, 66, 4], ['lobster_2', -8, -181, 88, 4], ['capeb_2', -8, -200, 95, 3]]) out.lines.push({ on: 'fish:' + id, at: [ax, ay], to: [X.fish + x, 47.5 + 18.4], z: .4, sag });
  /* ---- the streets, as one net */
  const lane = (id, x, y) => street(id, [[x, y], [x, 30]], { w: 4.8, stop: true, bands: SLAB });          // each begins in the old streets, off this picture (plan-region.cjs)
  const routes = [
    street('main_street', ROAD.slice().reverse(), { w: 5.2, bands: SLAB, ends: 'flat' }), setts('back_lane', [[60, 16.3], [X.end + 6, 16.3]], 3.4),
    lane('boatyard_hill', 166.6, -187), lane('cooper_street', 413.2, -94), lane('cold_store_hill', 550.6, -58),
    street('water_street', [[262.9, 37], [262.9, 40], [262.9, 44], [262.9, 48], [263.9, 51.4], [267.4, 53.4], [271.4, 53.7], [276, 53.7], [320, 53.7], [379, 53.7]], { ends: 'flat', walkSurf: 'brick', bands: BRICK }),
    promenade(62, 379, 61.6), paving('landing', 'slab', [[64, 65.2], [334.6, 65.2]], 2.4),
    { id: 'finnigans.boardwalk', cls: 'boardwalk', w: 1.9, pts: [...BOARDS.slice(1, -1), [44, 205.1]] },
    Object.assign(moved(road(key, 'spindle_hill'), X.key, 0, {}), { pts: [[X.key + 32.55, -94], [X.key + 32.55, 52]] }),
    ...['landing_street', 'chapel_lane', 'freight_lane', 'apron_gate', 'back_walk', 'forecourt_hotel', 'forecourt_exchange', 'forecourt_chapel', 'foot_w', 'foot_u', 'foot_u2', 'foot_u3', 'square_axis', 'square_way', 'square_stand', 'fountain_court'].map(n => moved(road(key, n), X.key, 0)),
    paving('back_walk_e', 'slab', [[305, 13.9], [407.5, 13.9]], 1.0), paving('back_walk_f', 'slab', [[418.6, 13.9], [441, 13.9]], 1.0), paving('back_walk_q', 'slab', [[556, 13.9], [584, 13.9]], 1.0), paving('back_walk_m', 'slab', [[242, 13.9], [266, 13.9]], 1.0),
    setts('apron', [[X.key + 110.9, 56], [X.fish + .4, 56]], 17, 'flat'),
    paving('boat_yard', 'slab', [[168, 59], [204, 59]], 14.6, [], 'yard'), paving('club_way', 'brick', [[122, 37], [122, 48.4]], 2.4, [], 'sq'), setts('yard_gate', [[166.6, 35], [166.6, 58]], 3.4, 'flat'), paving('mole_end', 'slab', [[223.2, 203], [223.2, 237]], 1.6, [], 'end'), setts('car_park', [[145.6, 49], [165, 49]], 9, 'flat'),
    paving('shop_foot', 'slab', [[62, 57.8], [102, 57.8]], 1.8), paving('office_foot', 'slab', [[142, 58], [162, 58]], 1.4), paving('hotel_foot', 'slab', [[210, 57.6], [258, 57.6]], 2.0),
    setts('works_yard', [[X.fish, 52.9], [X.end + 12, 52.9]], 28.8, 'flat'), paving('crane_way', 'slab', [[STEP - .4, 73.8], [X.end + 12, 73.8]], 13.4, [], 'prom2'),
    setts('gate_f', [[509, 35], [509, 44]], 4.2, 'flat'), ...[52.6, 93, 170.4].map((x, k) => setts('gate_' + k, [[X.quay + x, 35], [X.quay + x, 46]], 4.2, 'flat')),
    paving('net_ground', 'shell', [[441, 8.4], [543, 8.4]], 12.4, [], 'net'), setts('trailer_yard', [[592, 7], [X.end + 12.4, 7]], 15.4, 'flat'), setts('trailer_gate', [[640, 10], [640, 17]], 5, 'flat'),
    ...['forecourt', 'mole_gate', 'mole_yard', 'mole_apron', 'garden_w'].map(n => moved(road(mole, n), ...MOLE)), paving('yacht_walk', 'slab', [[44, 205.1], [222.4, 205.1]], 2.2, [{ role: 'walk', w: .9, z: 0, surf: 'brick' }, { role: 'kerb', w: .25, z: .04 }], 'prom'), paving('mole_foot', 'slab', [[45, 219.9], [80.4, 219.9]], 2.4), paving('apron_lip', 'slab', [[40, 229.9], [95, 229.9]], .8, [], 'corners'),
    // the step of a shop whose door stands across its corner
    ...[[95.6, 28.75, 3.6], [81.2, 55.95, 3], [226, 28.75, 3.4], [306.6, 28.75, 3.2], [440.4, 28.75, 4.6], [531.2, 28.75, 3.2], [709.6, 28.75, 3.2], [295.4, 28.75, 3.2], [255.35, 55.95, 3], [574.2, 12.75, 3.2], [72.8, 218.2, 3]].map(([x, y, w], k) => paving('corner_' + k, 'slab', [[x - w / 2, y], [x + w / 2, y]], 2.2, [], 'corners')), paving('wood_glade', 'slab', [[21, 128], [35, 128]], 1.2, [], 'glade'),
  ];
  routes.find(r => /mole_yard/.test(r.id)).pts[1][0] = 222.4; routes.find(r => /mole_apron/.test(r.id)).pts[1][0] = 222.4;

  /* ---- the poles go on carrying their wires along the works. Each stands where two fronts meet or in a gap, never before a door or a sign */
  { const XS = [429, 450.6, 470.2, 486.1, 504.7, 528.4, 543, 555.3, 580.3, 605.4, 628.5, 647.9, 663.3, 681.4, 699.6, 718.3, 737]; let n = 0;
    for (const i of out.items) if (i.c === 's_power_pole' && !/^key/.test(i.id)) { i.x = XS[n]; i.id = 'pole' + n++; } if (n !== XS.length) throw new Error('the poles and their places do not agree: ' + n);
    XS.slice(1).forEach((x, k) => { for (const d of [-38, 38]) out.lines.push({ on: 'pole' + k, at: [d, -211], to: [x + d / 32, 31.2], z: 8.6, sag: 14, wire: true }); }); }

  /* ---- BATTERY WOOD : tall trees inside, wind-bent ones at the edge, the low things where the light gets in */
  const wood = [], WOODS = ['y_spruce_wood_', 'y_pine_wood_', 'y_maple_wood_', 'y_birch_wood_', 'y_oak_wood_', 'y_spruce_wood_', 'y_maple_wood_'], GLADE = [28.6, 126, 9.5];
  for (let q = 0, y = 2; y < 250; y += 3.3, q++) for (let x = -1 + (q % 2) * 2; x < 66; x += 4.1) {
    const px = x + (hash(q, x, 1) - .5) * 2.6, py = y + (hash(q, x, 2) - .5) * 2.0, r = off(ROAD, px, py), b = off(BOARDS, px, py), e = Math.min(py < 60 ? 99 : shoreX(py) - px, shoreY(px) - py), g = Math.hypot(px - GLADE[0], (py - GLADE[1]) * 1.1), v = 'abcd'[Math.floor(hash(q, x, 3) * 4)], k = hash(q, x, 4);
    if (py > 26 && py < 53 && px > 22) continue;                                                       // the street through the trees is kept in sight
    if ((px > 60 && py < 27) || (px > 54.5 && py > 13.6 && py < 21)) continue; if (px > 24 && py > 218) continue; if (r < 5.2 || b < 2.6 || e < 2.4 || g < GLADE[2]) continue;
    if (e < 7) { if (k < .34) wood.push(I(['y_wspruce_coast_', 'y_fir_coast_', 'y_bspruce_coast_', 'y_birch_coast_'][Math.floor(hash(q, x, 5) * 4)] + 'ab'[v < 'c' ? 0 : 1], px, py)); else if (k < .72) wood.push(I(['l_bayberry_', 'l_rose_', 'l_juniper_', 'l_rose_'][Math.floor(hash(q, x, 5) * 4)] + 'ab'[v < 'c' ? 0 : 1], px, py)); continue; }
    if (k < .74) wood.push(I(WOODS[Math.floor(hash(Math.floor(x / 9), Math.floor(y / 11), 6) * 5 + hash(q, x, 7) * 2.99) % 7] + v, px, py)); else if (k < .9) wood.push(I(['l_fern_', 'l_bracken_', 'l_fern_', 'l_alder_'][Math.floor(hash(q, x, 8) * 4)] + 'ab'[v < 'c' ? 0 : 1], px, py));
  }
  for (let k = 0; k < 70; k++) { const y = 70 + k * 2.55, x = shoreX(y) - 1.6 - hash(k, 1, 9) * 1.2; if (y < 201 && off(BOARDS, x, y) > 1.9 && hash(k, 2, 9) < .62) wood.push(I(['l_grass_a', 'l_meadow_b', 'l_daisy_a', 'l_lupin_a', 'l_grass_c', 'l_meadow_c', 'l_lupin_c'][k % 7], x, y)); }
  put('items', ...wood,
    // the gate of the wood, on the main street
    I('s_notice_board', 47, 40.4), I('s_bikes', 51.6, 40.2), I('s_bench', 40.6, 42.4), I('s_drinking_fountain', 55.6, 40.6), I('y_oak_a', 33.6, 53.6), I('y_sugarmaple_b', 44.4, 55.4), I('y_birch_a', 55.4, 57), I('l_lupin_b', 36.6, 46), I('l_daisy_b', 50, 47.6), I('l_meadow_a', 57, 45.8), I('l_rose_c', 61, 52), I('l_grass_b', 43.6, 48.4), I('p_by_pair_a', 49.2, 42.2), I('p_by_boy', 53.2, 43.4), I('p_lucie_play', 54.4, 43.8), I('v_suv_blue_e', 47, 35.8), I('v_van_teal_e', 24.6, 55.4, { skip: 1 }), ...[30.6, 44, 57].map((x, k) => I('s_lamp_acorn', x, [38.6, 30.6, 31.0][k])),
    // the road through it, the glade, the boardwalk
    I('v_suv_silver_s', 16.8, 110), I('v_van_champagne_n', 20.9, 84), I('v_sedan_silver_n', 20.6, 176), I('v_pickup_work_s', 17.2, 150), ...[[23.4, 74], [14.6, 100], [22.2, 134], [14.2, 164], [24.4, 194]].map(([x, y]) => I('s_lamp_acorn', x, y)),
    I('s_picnic_table', 25.4, 124), I('s_picnic_table', 31.6, 131), I('p_bench_alma_hubert', 30.4, 122.2), I('p_by_girl', 27.4, 126.6), I('p_by_elder', 25, 129), I('p_tobin_wave', 28.4, 130.2), I('p_by_pair_b', 32.2, 126.4), I('l_daisy_a', 34, 121.4), I('l_daisy_b', 23.4, 119.6), I('s_bins', 33.8, 130),
    I('p_eileen_walk', 58.4, 65.6), I('p_elsi_walk', 47.4, 77.6), I('p_vey_walk', 41.4, 95.4), I('p_by_hoodie', 37.6, 113), I('p_by_suit', 35.4, 140), I('p_by_dress', 34.4, 141), I('p_nella_walk', 34.8, 163), I('p_by_visitor', 38.2, 188.4), I('p_by_visitor_two', 37.4, 187.6), I('s_bench', 41, 104), I('s_bench', 37, 147), I('s_bench', 37.4, 171), I('s_life_ring', 42.4, 98.4), ...[[59.6, 62.8], [46.6, 82.4], [40.4, 103], [37, 122], [35.6, 145.6], [36.4, 174], [41.2, 194]].map(([x, y]) => I('s_lamp_post', x, y)),
    // the fishing stand, looking down on the liner
    I('s_bench', 36, 233.4), I('p_bench_eileen', 30, 234.6), I('p_dan_rod', 34.4, 244.2), I('p_sam_rod', 28.2, 248.2), I('p_by_captain', 38.6, 236), I('p_alban_fish', 31.6, 244), I('c_baskets', 33, 244.4), I('s_lamp_post', 33, 229.8), I('s_picnic_table', 24.6, 238), I('l_rose_a', 41.4, 238.6), I('l_bayberry_a', 44.8, 240.2), I('l_rose_b', 62.4, 64.6), I('l_grass_a', 61.2, 65.6), I('l_alder_a', 58.6, 17.4), I('l_alder_b', 57.8, 15.6), I('l_bayberry_b', 20.6, 246), I('l_juniper_a', 14.6, 249.4), I('l_meadow_a', 37.6, 240.8), I('l_lupin_b', 27.4, 241.8), I('l_grass_a', 30.6, 239.6), I('l_daisy_a', 22.4, 242), I('y_wspruce_coast_a', 18, 247), I('y_fir_coast_b', 10.6, 248.6), I('y_birch_coast_a', 5, 249.6), I('l_juniper_b', 7.6, 251), I('l_rose_c', 38.4, 232.6), I('y_ash_b', 44, 215.6), I('y_ash_a', 38, 214.4), I('s_bus_shelter', 44.6, 231));
  out.items = out.items.filter(i => !i.skip);

  /* ---- BEHIND THE ROWS : what the sett lane backs on. Wood, then gardens, then the freight yard */
  const back = [];
  for (let k = 0, x = 67; x < 141; x += 4.6, k++) { const w = x < 128; back.push(I(w ? WOODS[(k * 3) % 7] + 'abcd'[k % 4] : ['y_redmaple_a', 'y_birch_a', 'y_apple_a', 'y_sugarmaple_b', 'y_ash_a'][k % 5], x + (hash(k, 1, 21) - .5) * 2, 4.4 + hash(k, 2, 21) * 4)); if (w) back.push(I(WOODS[(k * 5 + 2) % 7] + 'abcd'[(k + 2) % 4], x + 2 + (hash(k, 3, 21) - .5) * 2, 10.4 + hash(k, 4, 21) * 3)); else if (k % 2) x += 4; }
  /* gardens: two staggered rows of trees, a hedge on the lane, and something of the house's own in each */
  const garden = (x0, x1, s) => { const T1 = ['y_apple_a', 'y_redmaple_b', 'y_birch_b', 'y_ash_b', 'y_oak_b', 'y_apple_b', 'y_spruce_b', 'y_sugarmaple_a', 'y_ash_a', 'y_cedar_a'];
    for (let k = 0, x = x0 + 2; x < x1 - 3; k++) { const w = 7.4 + hash(k, s, 31) * 2; back.push(I(T1[(k * 7 + s) % 10], x + 1.4 + hash(k, s, 32) * 2, 3.4 + hash(k, s, 33) * 2.4), I(['y_apple_b', 'y_ash_a', 'y_cedar_st_a', 'y_apple_a', 'y_birch_st_b'][(k * 3 + s) % 5], x + w * .55, 8.8 + hash(k, s, 35) * 2.4), I('g_hedge_low_ew', x + 2, 14.2), I('g_hedge_low_ew', x + 5.4, 14.2));
      const e = Math.floor(hash(k, s, 34) * 7); back.push([I('s_oilskin_line', x + 2.4, 12), I('g_bed_wall', x + 2.4, 12.8), I('l_lupin_b', x + 2.6, 12.4), I('g_bed_perennial', x + 2.4, 12), I('s_picnic_table', x + 2.8, 11.6), I('g_bed_rose', x + 2.6, 12.6), I('l_daisy_b', x + 3, 12.2)][e]); x += w; } };
  garden(142, 161, 6); garden(173, 240, 1);
  /* the net ground behind the Fish Quay: traps stacked for the season, nets on their frames, hulls ashore */
  for (let k = 0; k < 9; k++) back.push(I('c_traps_stack', 445 + k * 4.1 + hash(k, 1, 51) * 1.6, 3.8 + hash(k, 2, 51) * 1.4), I(k % 3 === 1 ? 'c_wire_traps' : 'c_traps_stack', 446 + k * 4.1 + hash(k, 3, 51) * 1.6, 6.8 + hash(k, 4, 51) * 1.6), ...(k % 2 ? [] : [I('c_traps_low', 447 + k * 4.1 + hash(k, 5, 51), 9.8)])); for (let k = 0; k < 6; k++) back.push(I('c_net_frame', 447 + k * 5, 13), I(['c_buoy_rack', 'c_net_pile', 'c_traps_low', 'c_rope_coils', 'c_net_pile', 'c_buoy_rack'][k], 449.4 + k * 5, 13.4));
  back.push(I('yard_hardA_2', 491, 9.4), I('yard_hardB_2', 500, 7.6), I('yard_hardC_1', 510, 10.4), I('yard_hardA_0', 520, 8.4), I('c_lumber', 505.4, 12.8), I('c_net_pile', 486, 13), I('c_net_pile', 496, 13.4), I('c_barrels', 515.6, 13), I('c_buoy_rack', 525.4, 12.8), I('c_traps_stack', 530, 6.2), I('c_traps_stack', 534.2, 6.2), I('c_traps_stack', 532, 9.4), I('c_wire_traps', 536.4, 9.6), I('c_net_frame', 531, 13), I('v_pickup_traps_e', 482, 11.4), I('v_stake_truck_w', 538.8, 12.8), I('p_armand_trap', 478.6, 10.6), I('p_yvette_trap', 476, 13.4), I('p_bernadette_pail', 494.6, 12.4), I('p_rene_haul', 505, 10), I('y_apple_a', 484, 4.2), I('y_ash_b', 541.6, 5.6), I('y_birch_b', 527, 4.4), I('y_redmaple_st_a', 442.6, 11.6));
  put('items', ...back, I('y_redmaple_a', 185, 28), I('y_apple_a', 212.4, 27.4), I('y_ash_a', 235, 27.6), I('y_birch_st_a', 238.4, 26.6), I('y_ash_b', 480.4, 27.6), I('y_ash_a', 539.6, 27.8), I('y_ash_b', 607.6, 27.8), I('y_birch_st_b', 692.6, 27.4), I('y_redmaple_st_a', 160.4, 27.6), I('y_ash_a', 266.8, 27.8), I('y_cedar_st_b', 554.6, 27.6),
    // the lane and the side streets
    ...[['v_pickup_red_w', 96, 16.6], ['v_sedan_blue_e', 138, 17.6], ['v_suv_green_w', 205, 16.6], ['v_panel_van_w', 263, 16.7], ['v_sedan_cream_w', 452, 16.6], ['v_van_teal_e', 498, 17.6], ['v_stake_truck_w', 604, 16.7], ['v_moving_truck_e', 668, 17.6], ['v_suv_silver_s', 165.4, 9], ['v_sedan_silver_n', 167.9, 24], ['v_sedan_maroon_s', 412, 8.6], ['v_van_champagne_n', 414.5, 22], ['v_pickup_work_s', 549.4, 7], ['v_parcel_truck_n', 551.8, 23]].map(q => I(...q)),
    I('p_lionel_barrow', 118, 17), I('p_by_boy', 220, 17.4), I('p_by_elder', 224, 16.6), I('p_by_coveralls', 470, 16.8), I('p_by_girl', 520, 17.2), I('p_by_baker', 171, 21), I('p_by_peacoat', 417.4, 12), I('p_by_porter', 546.6, 14.6), I('s_bins', 150, 14.6), I('s_bins', 246, 14.4), I('s_bikes', 434, 14.8), I('c_barrels', 580, 14.8),
    // the freight yard behind the Long Quay
    I('boxes_b', 600, 9.6), I('boxes_c', 622, 9.4), I('boxes_a', 652, 8.4), I('v_box_trailer_e', 606, 13), I('v_reefer_trailer_w', 628, 13.2), I('v_box_trailer_e', 660, 12.8), I('boxes_d', 672, 7.4), I('v_reefer_trailer_w', 684, 12.6), I('v_flatbed_e', 700, 8), I('c_lumber', 711, 8.6), I('c_lumber', 711, 11), I('boxes_c', 726, 9.6), I('v_forklift_pallet_e', 644.6, 12), I('v_forklift_s', 716, 11.6), I('c_pallets_pair', 692, 7), I('c_pallet_cartons', 694.6, 7.2), I('p_by_mate', 648, 13), I('p_by_docker', 706, 11.6), I('p_by_coveralls', 636, 9.8), I('v_flatbed_e', 734, 13.2), I('floodmast', 616, 5), I('floodmast', 664, 5), I('floodmast', 718, 5));

  /* ---- the new street corners */
  put('items', I('s_lamp_acorn', 257.8, 40.6), I('s_lamp_basket', 268, 50.4, { skip: 1 }), I('s_post_box', 257.6, 46.4), I('v_sedan_maroon_s', 261.6, 44), I('p_by_cardigan', 267.4, 43.6), I('p_by_visitor', 257.9, 50), ...[[162.6, 26.6], [409.6, 22.4], [546.6, 26.6]].map(([x, y]) => I('s_lamp_acorn', x, y)));
  out.items = out.items.filter(i => !i.skip);

  /* ---- THE WATER BETWEEN : the cove off the wood, the fairway, the turning basin */
  const wk = (w) => ({ wake: w });
  put('water',
    ...[[53, 95, 'sloop_e'], [60, 112, 'cruiser_w'], [50, 126, 'dory_n'], [58, 141, 'sloop_w'], [49, 158, 'skiff_e']].flatMap(([x, y, c]) => [I(c, x, y, { id: 'cove' + y }), I('n_mooring', x + (/_e$/.test(c) ? 7.6 : -7.6), y + .6)]), I('punt_nw', 57, 80.4), I('p_x', 0, -99, { skip: 1 }),
    // rocks at the headland's foot
    ...[[63.4, 70.4, 'block_a'], [59, 73.6, 'knuckle_b'], [53.6, 78.6, 'erratic_a'], [49.6, 88, 'knuckle_a'], [46.4, 97, 'skerry_b'], [43.6, 108.6, 'block_c'], [42, 117, 'cobbles_a'], [41.4, 131, 'knuckle_c'], [40, 146, 'block_b'], [40.4, 163, 'skerry_a'], [41.4, 176, 'erratic_b'], [44, 190, 'knuckle_a'], [42.6, 243, 'block_a'], [38.6, 245, 'knuckle_c'], [34.6, 247.4, 'skerry_c'], [30, 248.8, 'erratic_a'], [25, 251, 'knuckle_b'], [21, 252, 'block_c'], [16, 253, 'slab_a'], [11.6, 254.6, 'knuckle_a'], [6.4, 255, 'block_b'], [1.6, 256, 'skerry_b'], [18.4, 256.6, 'skerry_a'], [47.4, 246.6, 'skerry_c']].map(([x, y, c]) => I('r_' + c, x, y)),
    // off the first scene and the works
    I('schooner_w', 330, 166), I('cruiser_w', 296, 104, wk(.8)), I('sloop_sail_nw', 352, 112, wk(.5)), I('lobster_w', 392, 100, wk(1)), I('tender_e', 276, 126, wk(.9)), I('dory_sw', 372, 90), I('skiff_e', 318, 95), I('dinghy_sail_w', 402, 128), I('cape_e', 438, 122, wk(1)), I('scalloper_w', 505, 126, wk(1)), I('dory_n', 480, 118), I('lifeboat_w', 560, 124, wk(1)), I('carrier_e', 640, 126, wk(1)), I('lobster_e', 704, 120, wk(1)), I('punt_e', 596, 112),
    // a packet comes in to the turning basin with a tug at each end
    I('packet_e', 486, 186, wk(1.5)), I('tug_e', 538, 194, { wake: 1.2, id: 'tug_ahead' }), I('tug_nw', 452, 206, wk(1)),
    I('trawler_w', 628, 172, wk(1.4)), I('dragger_e', 664, 214, wk(1.1)), I('seiner_w', 574, 228, wk(1.2)), I('landing_w', 706, 178, wk(1)), I('cape_nw', 700, 240, wk(1)), I('lobster_se', 618, 246, wk(1)),
    I('n_stbdlit', 594, 258), I('n_stbd', 330, 236), I('n_stbd', 606, 196), I('n_stbd', 668, 152), I('n_port', 486, 118), I('n_portlit', 390, 188), I('n_port', 300, 198), I('n_special', 366, 208), I('n_special', 404, 240),
    // the yacht club's afternoon race, round the special marks
    ...[[262, 222], [281, 214], [297, 226], [318, 218], [349, 214], [366, 232], [306, 246], [342, 250]].map(([x, y], k) => I(k % 3 === 1 ? 'sloop_sail_nw' : 'dinghy_sail_w', x, y, k % 3 === 1 ? wk(.5) : {})), I('tender_w', 384, 220, wk(.7)), I('cruiser_e', 276, 256, wk(.9)),
    I('exp120_e', 262, 152), I('sloop88_w', 300, 186), I('my84_e', 246, 188), I('tender_w', 226, 158, wk(.8)), I('dinghy_e', 206, 150), I('dory_sw', 128, 158), I('cruiser_e', 120, 146, wk(.8)), I('sloop_w', 176, 158), I('skiff_e', 88, 152),
    ...[[232, 140], [233.4, 140.6], [410, 184], [412, 184.8], [528, 146], [686, 150], [688, 150.6], [360, 144], [456, 246], [724, 214]].map(([x, y], k) => I(k % 2 ? 'b_gull_float_sw' : 'b_gull_float_e', x, y)), I('b_cormorant_float', 350, 190), I('b_cormorant_float', 580, 190), I('b_cormorant_float', 66, 126));
  out.water = out.water.filter(i => !i.skip);
  out.lines.push({ on: 'tug_ahead', at: [-60, -70], to: [517.4, 184.6], z: 0, sag: 5 });
  put('sky', ...[['fly_w', 636, 168, 6], ['glide_sw', 646, 172, 7], ['fly_se', 654, 166, 5], ['glide_ne', 642, 178, 5], ['fly_e', 480, 174, 8], ['glide_sw', 398, 150, 6], ['fly_w', 330, 146, 6], ['glide_ne', 240, 210, 5], ['fly_se', 60, 150, 5], ['fly_e', 30, 250, 5], ['glide_sw', 700, 206, 6], ['fly_w', 540, 214, 6]].map(([a, x, y, z]) => I('b_gull_' + a, x, y, { z })));
  for (const w of [out.items, out.water]) for (const i of w) if (i.id == null) i.id = i.c + '@' + i.x + ',' + i.y;

  /* ---- the ground, the sea's roughness, and the blocks they are drawn in */
  const ss = (a, b, v) => { const t = Math.max(0, Math.min(1, (v - a) / (b - a))); return t * t * (3 - 2 * t); };
  const P = Object.assign(out, {
    w: X.end, h: H, land: H - DROP / 32, drop: DROP, seed: 97, routes, lands: [[0, 0, X.end, EDGE], [STEP, EDGE - 1, X.end, EDGE_E], [MOLE[0], 203, 224, 237]],
    shore: { box: [0, 60, 68, H], poly: [[-3, 58], ...EAST, [47, 220], ...SOUTH] },
    ground: (x, y) => {
      if (y > 200 && x > 44) return ['lawn', .8];
      const lawn = ['lawn', y < 15 ? .15 + .7 * soft(x / 7, y / 6, 43) : .6]; if (x > 150 || (x > 63 && y > 34)) return lawn;
      const e = y < 60 || x > 62 ? 99 : Math.min(shoreX(y) - x, shoreY(x) - y); if (e < 5) return ['grass', .55 + .4 * soft(x / 5, y / 4, 41)];
      /* the wood stops on a wandering line: metres in from the nearest open ground, with long grass along the edge */
      const u = x + (soft(x / 9, y / 8, 61) - .5) * 13 + (soft(x / 3, y / 2.6, 62) - .5) * 4, v = y + (soft(x / 8, y / 9, 63) - .5) * 11 + (soft(x / 2.8, y / 3, 64) - .5) * 4;
      const off = (x0, y0, x1, y1) => Math.hypot(Math.max(x0 - u, 0, u - x1), Math.max(y0 - v, 0, v - y1));
      const m = Math.min(off(64, 18, 999, 60), off(126, -9, 999, 60), off(142, -99, 999, 60), off(26, 28, 70, 51), off(26, 221, 99, 300), Math.hypot(u - GLADE[0], (v - GLADE[1]) * 1.1) - GLADE[2]);
      return m <= 0 ? lawn : m < 2.4 ? ['grass', .3 + .5 * soft(x / 4, y / 3, 44)] : ['woodsfloor', .1 + .9 * soft(x / 6, y / 5, 42)]; },
    fetch: (x, y) => .14 + .72 * Math.max(ss(230, 430, x) * ss(76, 150, y), ss(236, 262, y) * .8),
    floors: [...[0, 74, 148, 222, 296, 370, 444].map((x, k, a) => [x, 0, a[k + 1] || STEP, 67]), ...[STEP, 593, 667].map((x, k, a) => [x, 0, a[k + 1] || X.end, 81]), [0, 67, 68, 131], [0, 131, 50, 195], [0, 195, 50, 256], [50, 202, 108, 238], [108, 202, 166, 238], [166, 202, 225, 238]],
    waters: [...[36, 124, 212, 300, 388, 476].map((x, k, a) => [x, 66, a[k + 1] || STEP, 134]), ...[STEP, 593, 667].map((x, k, a) => [x, 80, a[k + 1] || X.end, 134]), ...[36, 124, 212, 300, 388, 476, 564, 652].map((x, k, a) => [x, 134, a[k + 1] || X.end, 203]), [0, 236, 111, H], [111, 236, 222, H], ...[222, 300, 388, 476, 564, 652].map((x, k, a) => [x, 203, a[k + 1] || X.end, H])],
    dark: [.705, .763, .801],
    /* the mini regions. They tile the whole picture; every cut runs over open ground or water where it can */
    regions: { 'battery-wood': [0, 0, 64, 136], marinas: [64, 0, 268, 136], landing: [268, 0, 411, 136], 'fish-quay': [411, 0, 512, 136], 'long-quay': [512, 0, X.end, 136], 'passenger-mole': [0, 136, 240, H], fairway: [240, 136, 440, H], 'turning-basin': [440, 136, X.end, H] },
  });
  return P;
};
