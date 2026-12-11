/* Nine Mile Creek, main street: the walk-in rooms of two buildings of keyscene.nmc_main_street, each drawn for its own building.

     chandleryRoom    structure.nmc_chandlery (the shared set piece, 9 x 7 m, its door in the middle of the street side):
                      the shop floor with its counter, a rod rack and shelves on the back wall, low shelves on the floor,
                      and a door to the back store.
     postOfficeRoom   structure.nmc_main_street_post_office (8.75 x 9.6 m, one storey, its door in the middle of the front):
                      the lobby with its box wall, a writing desk and a bench; the counter with its screen; the sorting room
                      behind with the sorting case, the parcel shelves and the mail sacks.

   Load after nmc-set-pieces-kit (weatherSky, coastalPass, nmcSetPieces). The rooms are added to that kit's piece table in this
   host only, so they are drawn by its camera, its tones and its light, like the buildings they belong to. No file of that kit
   changes. A room is in its building's own frame: +x right, +y the street side (cut away), +z up from the floor; the pivot is
   the middle of the footprint on the floor. One view: the building's own facing (dir 4, the street side to the camera).

   Every part is a box at least 2 px on screen in each direction it shows; no texture is used, so there are no dots.

   Exposes globalThis.NmcMainStreetRooms = { VERSION, ROOMS, DIR }. */
(function (root) {
  const SP = root.NmcSetPieces; if (!SP || !SP.PIECES) throw new Error('nmcMainStreetRooms.js: load nmc-set-pieces-kit/nmcSetPieces.js first');
  // ---- tones: six steps each, dark to light --------------------------------------------------------------------------------------------
  const RAMPS = {
    floorA: ['#4a3524', '#5e4530', '#73573d', '#886a4b', '#9c7d5b', '#b0916d'], floorB: ['#443021', '#573f2c', '#6b5038', '#806245', '#947454', '#a88865'],
    wallIn: ['#6f6857', '#878069', '#9f977c', '#b7ae91', '#cdc4a6', '#e0d8bc'], wallCap: ['#4d4a42', '#625e54', '#787367', '#8e897b', '#a49e8f', '#b9b3a3'],
    oak: ['#3b2a1a', '#4f3924', '#654a2f', '#7b5c3c', '#91704a', '#a6855b'], oakTop: ['#54402a', '#6a5236', '#816544', '#977953', '#ac8d64', '#c0a177'],
    doorIn: ['#2c3a36', '#394a45', '#475b55', '#566d66', '#667f77', '#779189'], brass: ['#5a4513', '#75591a', '#927023', '#ad872f', '#c59e41', '#d8b55a'],
    felt: ['#1c2f27', '#263e33', '#314e41', '#3d5f50', '#4a7160', '#598471'], cane: ['#6b4a16', '#86601f', '#a2772a', '#bb8e39', '#d0a54d', '#e0bb68'],
    graphite: ['#1b1f24', '#262b31', '#32383f', '#40474f', '#4f5760', '#606973'], cork: ['#6d5536', '#866a45', '#9f8056', '#b69669', '#caac7f', '#dcc197'],
    steel: ['#4b5155', '#61686c', '#7a8185', '#94999d', '#adb2b5', '#c4c8ca'], iron: ['#17191c', '#202327', '#2a2e33', '#363b41', '#434950', '#525961'],
    red: ['#4a1d19', '#632821', '#7f352a', '#9a4535', '#b25945', '#c7705a'], yellow: ['#6b5415', '#876b1b', '#a48424', '#be9c31', '#d3b247', '#e3c764'],
    blue: ['#172c45', '#203b5a', '#2b4c71', '#385e89', '#4872a0', '#5c88b6'], green: ['#1d3a26', '#284b32', '#345e40', '#42724f', '#52865f', '#659a72'],
    orange: ['#6e3212', '#8b4118', '#a85221', '#c2662f', '#d67d44', '#e6965f'], white: ['#7d7f7c', '#959793', '#acaeaa', '#c2c4bf', '#d6d7d2', '#e7e8e3'],
    rope: ['#6a5a3c', '#82704c', '#9a865d', '#b19c70', '#c6b185', '#d8c59c'], mat: ['#2b2420', '#39302a', '#483d35', '#584b41', '#695a4e', '#7b6b5d'],
    conc: ['#4f504d', '#63645f', '#787973', '#8d8e87', '#a2a29b', '#b6b6af'], linoA: ['#55605c', '#69746f', '#7d8883', '#919c97', '#a5afaa', '#b8c1bc'],
    linoB: ['#474f4c', '#59625e', '#6c7672', '#808a86', '#949e99', '#a8b1ad'], plaster: ['#74766d', '#8b8d82', '#a2a497', '#b8baac', '#cccdbf', '#deded1'],
    brick: ['#4a2a22', '#5f362b', '#754435', '#8b5341', '#a06450', '#b37762'], canvas: ['#5d5a48', '#747059', '#8b876c', '#a29d80', '#b7b295', '#cac5aa'],
    kraft: ['#5e4a2e', '#765e3a', '#8e7348', '#a58858', '#ba9d6b', '#cdb281'], hole: ['#1d1812', '#28211a', '#342b22', '#41372c', '#4f4336', '#5e5142'],
  };
  const mats = (keys) => { const M = {}; for (const k of keys) M[k] = { ramp: RAMPS[k].slice() }; return M; };
  // the set-pieces kit's face and box, to the letter (its helpers are not exported)
  function F(out, v, mat, b, tag) { out.push({ v, mat, b: b || 0, db: 0, tag: tag || null, em: null }); }
  function box(out, x0, x1, y0, y1, z0, z1, mat, tag, o) { o = o || {}; const top = o.top || mat;
    F(out, [[x0, y0, z0], [x1, y0, z0], [x1, y0, z1], [x0, y0, z1]], mat, -0.15, tag); F(out, [[x1, y1, z0], [x0, y1, z0], [x0, y1, z1], [x1, y1, z1]], o.face || mat, 0.15, tag);
    F(out, [[x1, y0, z0], [x1, y1, z0], [x1, y1, z1], [x1, y0, z1]], mat, 0, tag); F(out, [[x0, y1, z0], [x0, y0, z0], [x0, y0, z1], [x0, y1, z1]], mat, -0.3, tag);
    if (!o.noTop) F(out, [[x0, y0, z1], [x1, y0, z1], [x1, y1, z1], [x0, y1, z1]], top, 0.1, tag); }
  const used = (faces) => mats([...new Set(faces.map(f => f.mat))]);

  // ---- shared room parts ---------------------------------------------------------------------------------------------------------------
  const WALL = { t: 0.15, h: 2.7, cap: 0.06 };   // an inside wall: its thickness, its height (the cut line), the darker cap that shows the cut
  /* the floor in strips across the room (two close tones), the back wall and the two side walls; the street side is cut away */
  function shell(out, hw, hd, floor, strip, wall) { const n = Math.round(2 * hd / strip);
    for (let i = 0; i < n; i++) { const y0 = -hd + 2 * hd * i / n, y1 = -hd + 2 * hd * (i + 1) / n; box(out, -hw, hw, y0, y1, -0.1, 0, floor[i % floor.length], 'floor'); }
    const wl = (x0, x1, y0, y1, tag) => { box(out, x0, x1, y0, y1, 0, WALL.h, wall, tag, { noTop: true }); box(out, x0, x1, y0, y1, WALL.h, WALL.h + WALL.cap, 'wallCap', tag + '.cut'); };
    wl(-hw, hw, -hd, -hd + WALL.t, 'wall.back'); wl(-hw, -hw + WALL.t, -hd + WALL.t, hd, 'wall.west'); wl(hw - WALL.t, hw, -hd + WALL.t, hd, 'wall.east'); }
  /* a wall across the room at y (its street face at y + t) from x0 to x1, with one door opening [d0, d1] and its closed leaf */
  function partition(out, x0, x1, y, wall, d0, d1, leaf, tag) { const y1 = y + WALL.t, DH = 2.05;
    const seg = (a, b, z0, z1) => { if (b - a < 0.02) return; box(out, a, b, y, y1, z0, z1, wall, tag, { noTop: z1 < WALL.h - 0.01 ? false : true }); };
    seg(x0, d0, 0, WALL.h); seg(d1, x1, 0, WALL.h); seg(d0, d1, DH, WALL.h); box(out, x0, x1, y, y1, WALL.h, WALL.h + WALL.cap, 'wallCap', tag + '.cut');
    box(out, d0 + 0.06, d1 - 0.06, y + 0.04, y1 - 0.03, 0, DH - 0.05, leaf, tag + '.door'); box(out, d1 - 0.24, d1 - 0.16, y1 - 0.03, y1 + 0.03, 0.95, 1.05, 'brass', tag + '.knob'); }
  /* a shelf unit facing the street: a carcass, n boards, goods standing on each board (a list of [width, height, tone] per board) */
  function shelves(out, x0, x1, y0, y1, z0, z1, wood, rows, tag) { box(out, x0, x1, y0, y0 + 0.05, z0, z1, wood, tag); box(out, x0, x0 + 0.06, y0, y1, z0, z1, wood, tag); box(out, x1 - 0.06, x1, y0, y1, z0, z1, wood, tag);
    box(out, x0, x1, y0, y1, z1 - 0.06, z1, wood, tag, { top: 'oakTop' }); const n = rows.length;
    rows.forEach((row, r) => { const zb = z0 + (z1 - z0 - 0.06) * r / n; box(out, x0 + 0.06, x1 - 0.06, y0 + 0.05, y1, zb, zb + 0.06, wood, tag, { top: 'oakTop' });
      let x = x0 + 0.14; for (const [w, h, m] of row) { if (x + w > x1 - 0.1) break; box(out, x, x + w, y0 + 0.1, y1 - 0.06, zb + 0.06, zb + 0.06 + h, m, tag + '.goods'); x += w + 0.08; } }); }
  function doormat(out, x, y) { box(out, x - 0.6, x + 0.6, y - 0.35, y + 0.35, 0, 0.03, 'mat', 'doormat'); }

  // ---- the chandlery's shop floor --------------------------------------------------------------------------------------------------------
  const CH = { hw: 4.5, hd: 3.5, back: -1.5 /* the wall between the shop and the back store */, storeDoor: [2.9, 3.8],
    rack: { x0: -3.9, x1: -1.3, rods: 8 }, counter: { x0: -0.5, x1: 2.5, y0: -0.55, y1: 0.05, h: 0.95 } };
  function chandleryRoom() { const out = [], yW = CH.back + WALL.t;
    shell(out, CH.hw, CH.hd, ['floorA', 'floorB'], 0.5, 'wallIn');
    partition(out, -CH.hw + WALL.t, CH.hw - WALL.t, CH.back, 'wallIn', CH.storeDoor[0], CH.storeDoor[1], 'doorIn', 'store');
    // the rod rack: a felt board on the wall, a foot rail and a notched top rail, eight rods standing in it
    const R = CH.rack; box(out, R.x0, R.x1, yW, yW + 0.03, 0.45, 2.4, 'felt', 'rack.board'); box(out, R.x0, R.x1, yW + 0.03, yW + 0.22, 0.45, 0.55, 'oak', 'rack.foot', { top: 'oakTop' }); box(out, R.x0, R.x1, yW + 0.03, yW + 0.16, 1.5, 1.58, 'oak', 'rack.rail', { top: 'oakTop' });
    for (let i = 0; i < R.rods; i++) { const x = R.x0 + 0.2 + (R.x1 - R.x0 - 0.4) * i / (R.rods - 1), top = [2.3, 2.05, 2.25, 1.95, 2.3, 2.1, 2.2, 2.0][i], m = i % 2 ? 'graphite' : 'cane';
      box(out, x - 0.04, x + 0.04, yW + 0.07, yW + 0.14, 0.55, 0.95, 'cork', 'rack.rod.grip'); box(out, x - 0.035, x + 0.035, yW + 0.07, yW + 0.13, 0.95, top, m, 'rack.rod');
      box(out, x + 0.035, x + 0.13, yW + 0.07, yW + 0.15, 1.0, 1.12, i % 3 ? 'steel' : 'brass', 'rack.rod.reel'); }
    // behind the counter: shelves of tackle on the wall
    shelves(out, -0.9, 2.7, yW, yW + 0.32, 1.15, 2.4, 'oak', [
      [[0.3, 0.22, 'red'], [0.3, 0.22, 'yellow'], [0.3, 0.22, 'blue'], [0.45, 0.16, 'white'], [0.3, 0.22, 'green'], [0.3, 0.22, 'orange'], [0.45, 0.16, 'kraft'], [0.3, 0.22, 'red']],
      [[0.5, 0.26, 'rope'], [0.5, 0.26, 'rope'], [0.34, 0.2, 'steel'], [0.34, 0.2, 'steel'], [0.5, 0.26, 'canvas'], [0.4, 0.22, 'blue'], [0.4, 0.22, 'yellow']],
      [[0.36, 0.3, 'orange'], [0.36, 0.3, 'white'], [0.36, 0.3, 'orange'], [0.6, 0.2, 'kraft'], [0.6, 0.2, 'kraft'], [0.36, 0.3, 'green'], [0.36, 0.3, 'red']]], 'wallShelf');
    // the counter and its till
    const K = CH.counter; box(out, K.x0, K.x1, K.y0, K.y1, 0, K.h, 'oak', 'counter'); box(out, K.x0 - 0.06, K.x1 + 0.06, K.y0 - 0.04, K.y1 + 0.08, K.h, K.h + 0.06, 'oakTop', 'counter.top');
    box(out, K.x1 - 0.75, K.x1 - 0.3, K.y0 + 0.1, K.y1 - 0.08, K.h + 0.06, K.h + 0.36, 'iron', 'till', { top: 'steel' }); box(out, K.x0 + 0.25, K.x0 + 0.85, K.y0 + 0.12, K.y1 - 0.1, K.h + 0.06, K.h + 0.2, 'kraft', 'counter.box', { top: 'white' });
    // low shelves out on the floor, facing the door
    shelves(out, -3.7, -1.4, 0.9, 1.35, 0, 1.25, 'oak', [[[0.5, 0.3, 'rope'], [0.5, 0.3, 'rope'], [0.5, 0.3, 'canvas']], [[0.34, 0.26, 'yellow'], [0.34, 0.26, 'orange'], [0.34, 0.26, 'blue'], [0.34, 0.26, 'red'], [0.34, 0.26, 'white']]], 'floorShelf');
    shelves(out, 1.3, 3.6, 1.3, 1.75, 0, 1.25, 'oak', [[[0.6, 0.3, 'kraft'], [0.6, 0.3, 'steel'], [0.5, 0.3, 'green']], [[0.4, 0.26, 'red'], [0.4, 0.26, 'white'], [0.4, 0.26, 'blue'], [0.4, 0.26, 'yellow']]], 'floorShelf');
    // by the west wall: a row of bins of floats; by the east wall: two crates and a coil of rope on a third
    [['orange', -0.6], ['yellow', 0.2], ['red', 1.0]].forEach(([m, y]) => { box(out, -4.3, -3.75, y, y + 0.65, 0, 0.55, 'oak', 'bins'); box(out, -4.24, -3.81, y + 0.06, y + 0.59, 0.55, 0.62, m, 'bins.floats'); });
    box(out, 3.7, 4.3, -0.9, -0.3, 0, 0.5, 'kraft', 'crates', { top: 'oakTop' }); box(out, 3.7, 4.3, -0.2, 0.4, 0, 0.5, 'kraft', 'crates', { top: 'oakTop' }); box(out, 3.78, 4.22, -0.12, 0.32, 0.5, 0.68, 'rope', 'crates.rope');
    doormat(out, 0, CH.hd - 0.5);
    return { faces: out, mats: used(out), anchors: { door: [0, CH.hd, 0], doorInside: [0, CH.hd - 0.9, 0], counter: [(K.x0 + K.x1) / 2, K.y1 + 0.55, 0], keeper: [(K.x0 + K.x1) / 2, (K.y0 + yW) / 2 - 0.05, 0],
      rodRack: [(R.x0 + R.x1) / 2, yW + 0.7, 0], backStoreDoor: [(CH.storeDoor[0] + CH.storeDoor[1]) / 2, yW + 0.5, 0] } }; }

  // ---- the post office ---------------------------------------------------------------------------------------------------------------------
  const PO = { hw: 4.375, hd: 4.8, line: 0.6 /* the counter line across the room */, counter: { x0: -0.9, x1: 2.5, h: 1.05, d: 0.6 }, staffDoor: [3.0, 3.9],
    boxes: { x0: -4.2, x1: -0.9, cols: 10, rows: 5, z0: 0.62 }, wickets: [0.0, 1.7] };
  function postOfficeRoom() { const out = [], hw = PO.hw, hd = PO.hd, L = PO.line, K = PO.counter;
    // the floor: big two-tone tiles
    const T = 0.875; for (let i = 0; i < Math.round(2 * hw / T); i++) for (let j = 0; j < Math.round(2 * hd / T * 1.0); j++) { const x0 = -hw + i * T, y0 = -hd + j * (2 * hd / Math.round(2 * hd / T)); box(out, x0, x0 + T, y0, y0 + 2 * hd / Math.round(2 * hd / T), -0.1, 0, (i + j) % 2 ? 'linoA' : 'linoB', 'floor'); }
    const wl = (x0, x1, y0, y1, tag) => { box(out, x0, x1, y0, y1, 0, WALL.h, 'plaster', tag, { noTop: true }); box(out, x0, x1, y0, y1, WALL.h, WALL.h + WALL.cap, 'brick', tag + '.cut'); };
    wl(-hw, hw, -hd, -hd + WALL.t, 'wall.back'); wl(-hw, -hw + WALL.t, -hd + WALL.t, hd, 'wall.west'); wl(hw - WALL.t, hw, -hd + WALL.t, hd, 'wall.east');
    // the sorting room, against the back wall: the sorting case over its table, the parcel shelves, the mail sacks
    const yB = -hd + WALL.t; box(out, -3.9, 0.3, yB, yB + 0.75, 0, 0.9, 'oak', 'sorting.table', { top: 'oakTop' }); box(out, -3.9, 0.3, yB, yB + 0.4, 0.9, 2.3, 'oak', 'sorting.case', { top: 'oakTop' });
    for (let r = 0; r < 4; r++) for (let c = 0; c < 10; c++) { const x = -3.78 + c * 0.41, z = 1.0 + r * 0.31; box(out, x, x + 0.31, yB + 0.4, yB + 0.41, z, z + 0.22, (r * 3 + c * 5) % 7 < 3 ? 'white' : 'hole', 'sorting.hole', { noTop: true }); }
    shelves(out, 1.0, 4.1, yB, yB + 0.5, 0, 2.2, 'oak', [[[0.7, 0.45, 'kraft'], [0.5, 0.35, 'kraft'], [0.8, 0.5, 'kraft']], [[0.5, 0.4, 'kraft'], [0.9, 0.3, 'white'], [0.6, 0.45, 'kraft']], [[0.8, 0.35, 'kraft'], [0.5, 0.4, 'kraft'], [0.6, 0.3, 'white']]], 'parcels');
    [[-2.9, -2.6], [-2.0, -2.4], [-1.0, -2.7]].forEach(([x, y]) => { box(out, x - 0.32, x + 0.32, y - 0.3, y + 0.3, 0, 0.7, 'canvas', 'sacks'); box(out, x - 0.2, x + 0.2, y - 0.18, y + 0.18, 0.7, 0.82, 'canvas', 'sacks'); });
    box(out, 1.6, 2.9, -2.2, -1.4, 0, 0.78, 'oak', 'sorting.desk', { top: 'oakTop' }); box(out, 1.8, 2.3, -2.0, -1.6, 0.78, 0.84, 'white', 'sorting.desk.paper');
    // the counter line: the box wall (west), the counter and its screen (middle), the wall with the staff door (east)
    const B = PO.boxes; box(out, B.x0 - 0.15, B.x1, L, L + 0.35, 0, 2.3, 'oak', 'boxes.wall', { top: 'oakTop' });
    const cw = (B.x1 - B.x0 - 0.2) / B.cols, ch = 0.27; for (let r = 0; r < B.rows; r++) for (let c = 0; c < B.cols; c++) { const x = B.x0 + 0.1 + c * cw, z = B.z0 + r * ch; box(out, x + 0.035, x + cw - 0.035, L + 0.35, L + 0.37, z + 0.035, z + ch - 0.035, 'brass', 'boxes.door', { noTop: true }); }
    box(out, K.x0, K.x1, L, L + K.d, 0, K.h, 'oak', 'counter'); box(out, K.x0, K.x1 + 0.05, L - 0.05, L + K.d + 0.1, K.h, K.h + 0.06, 'oakTop', 'counter.top');
    for (const x of [K.x0 + 0.05, (K.x0 + K.x1) / 2, K.x1 - 0.05]) box(out, x - 0.05, x + 0.05, L + 0.2, L + 0.3, K.h + 0.06, 2.2, 'oak', 'screen.post'); box(out, K.x0, K.x1, L + 0.18, L + 0.32, 2.2, 2.3, 'oak', 'screen.head', { top: 'oakTop' });
    box(out, 0.55, 0.95, L + 0.12, L + 0.5, K.h + 0.06, K.h + 0.3, 'iron', 'scale', { top: 'steel' });
    partition(out, K.x1 + 0.05, hw - WALL.t, L + 0.1, 'plaster', PO.staffDoor[0], PO.staffDoor[1], 'doorIn', 'staff');
    // the lobby: a writing desk by the east wall, a bench by the west wall, the mat inside the door
    box(out, 2.9, 4.15, 2.3, 2.95, 0, 1.0, 'oak', 'desk', { top: 'oakTop' }); box(out, 3.15, 3.6, 2.42, 2.8, 1.0, 1.05, 'white', 'desk.forms'); box(out, 3.75, 3.95, 2.5, 2.7, 1.0, 1.16, 'iron', 'desk.pens');
    box(out, -4.15, -2.5, 3.2, 3.7, 0.4, 0.48, 'oakTop', 'bench'); for (const x of [-4.05, -2.68]) box(out, x, x + 0.1, 3.25, 3.65, 0, 0.4, 'iron', 'bench.leg');
    doormat(out, 0, hd - 0.5);
    return { faces: out, mats: used(out), anchors: { door: [0, hd, 0], doorInside: [0, hd - 0.9, 0], wicketWest: [PO.wickets[0], L + K.d + 0.6, 0], wicketEast: [PO.wickets[1], L + K.d + 0.6, 0],
      keeper: [(K.x0 + K.x1) / 2, L - 0.6, 0], boxes: [(B.x0 + B.x1) / 2, L + 1.0, 0], staffDoor: [(PO.staffDoor[0] + PO.staffDoor[1]) / 2, L + 0.8, 0], writingDesk: [3.5, 3.5, 0], bench: [-3.3, 4.2, 0] } }; }

  const ROOMS = {
    chandleryRoom: { building: 'structure.nmc_chandlery', name: 'The chandlery: the shop floor', hw: CH.hw, hd: CH.hd, build: chandleryRoom,
      notes: 'The street door is the building’s own, in the middle of the street side. The back store is behind the wall with the door, under the cut line, and is not drawn.' },
    postOfficeRoom: { building: 'structure.nmc_main_street_post_office', name: 'The post office: the lobby, the counter and the sorting room', hw: PO.hw, hd: PO.hd, build: postOfficeRoom,
      notes: 'The street door is the building’s own centre door. The box wall shows fifty doors standing for the record’s two hundred boxes: a door has to be drawn at least 2 px from its neighbour.' },
  };
  for (const [key, R] of Object.entries(ROOMS)) { if (SP.PIECES[key]) throw new Error('nmcMainStreetRooms.js: the set-pieces kit already has a piece called ' + key);
    SP.PIECES[key] = { id: 'room.' + R.building.replace(/^structure\./, ''), name: R.name, defType: 'SetPieceDef', scene: 'keyscene.nmc_main_street', layer: 'ground', walk: 'floor', mount: 'ground',
      footprints: [[[-R.hw, -R.hd], [R.hw, -R.hd], [R.hw, R.hd], [-R.hw, R.hd]]], defaults: {}, build: () => R.build(), notes: R.notes }; }
  root.NmcMainStreetRooms = { VERSION: '1.0', ROOMS, DIR: 4 };
})(typeof globalThis !== 'undefined' ? globalThis : window);
