/* THE BIG POT, THE ROOM behind front B, on the same ground point: the bare room (floor, back wall, side walls, the street wall cut at 0.3 m),
   and the outside taken apart into the street wall and the roof, so the game can lift them off one after the other.
   The floor is 5 x 7 squares of one metre: columns 0..4 from the west, rows 0..6 from the street. Drawn by nmc-rooms-1/rooms.js. */
(function (root) {
  'use strict';
  const Y = root.ShopsYouFitOut, R = root.NmcRooms, { FLOORS: F, WALLS: W } = R, z0 = Y.pz(6), S = -3.75, fl = Math.floor;
  const GRID = { e0: -2.35, n0: -3.5, cols: 5, rows: 7, size: 1 }, mid = (c, r) => [GRID.e0 + c + 0.5, GRID.n0 + r + 0.5];
  /* the old kitchen's boards, painted in squares of one metre long ago: the squares the player counts in. Every board keeps its own tone */
  const floor = (e, n) => { const c = fl(e - GRID.e0), r = fl(n - GRID.n0), k = fl(n / 0.25), h = Y.hsh(k, fl((e + 40 + Y.hsh(k, 3, 3) * 2.1) / 2.1), 10); return (c + r) & 1 ? ['syCream', h < 0.35 ? 1 : 2] : ['sySage', h < 0.35 ? 3 : 4]; };
  const wall = W.paint({ trim: 'syCream', low: W.board('sySage', 3, 0.25), up: W.flat('syButter', 4) });
  const DOOR = [Y.pe(55), Y.pe(83)], WIN = [Y.pe(-83), Y.pe(21)];
  function room() { const C = R.shell({ seed: 4, size: [6.3, 7.5], n0: S, backN: 3.75, outline: [[-3.15, S], [3.15, S], [3.15, 3.75], [-3.15, 3.75]], edges: { w: -3.15, e: 3.15 }, trim: 'syCream', rooms: [{ id: 'front', areas: [[-2.95, 2.95, S, 1.7]], floor, wall }, { id: 'scullery', areas: [[-2.95, 2.95, 1.7, 3.55]], floor: F.tiles('sfFloorT', { s: 0.25, lo: 2 }), wall }], street: [{ line: [[-3.15, S], [3.15, S]], mat: 'syShing' }] }, { floor: z0, doors: [[[DOOR[0], S], [DOOR[1], S]]], windows: [[[WIN[0], S], [WIN[1], S]]] });
    const L = Y.L; L.flat(C, -2.95, 2.95, 1.62, 1.78, z0 + 0.004, 'tvBark', { tag: 'threshold' }); // where the old back wall was knocked through
    L.F(C, [[-3.18, S - 0.03, 0], [3.18, S - 0.03, 0], [3.18, S - 0.03, z0], [-3.18, S - 0.03, z0]], 'spStone', { uv: [[-3.18, 0], [3.18, 0], [3.18, z0], [-3.18, z0]], tex: Y.V.TX.stone });
    L.box(C, Y.pe(48), Y.pe(90), S - 0.6, S, 0, Y.pz(4), 'spWood', { topB: 1, topTex: Y.V.TX.deck }); C.at = { door: [Y.pe(69), S, 0], inside: [mid(4, 0)[0], mid(4, 0)[1], z0] }; return C; }
  /* the outside, part by part: 'street' is the wall the player faces with its window, door, lamp and step; 'roof' is all the rest */
  function outside(part, o) { const C = Y.make('bigPotKitchen', o), street = (f) => !f.roof && f.v.every((p) => -p[1] <= S + 0.045); if (part) C.out = C.out.filter((f) => street(f) === (part === 'street')); return C; }
  // ---- what stands where: [piece, e, n, heading, options, z above the floor] ------------------------------------------------------------------------
  const TWO = { mat: 'tvOak', set: null }, CH = { mat: 'tvWalnut', seat: 'tvRush' };
  const two = (id, e, n) => ({ id, kind: 'two', e, n, squares: [2, 1], rows: [['tableTwo', 0, 0, 0, TWO], ['chair', -0.56, 0, 2, CH], ['chair', 0.56, 0, 6, CH]], seats: [[-0.56, 0, 2], [0.56, 0, 6]] });
  const four = (id, e, n, q) => { const t = (a, b) => q ? [-b, a] : [a, b], S4 = [[-0.3, 0.68, 0], [0.3, 0.68, 0], [-0.3, -0.68, 4], [0.3, -0.68, 4]].map(([a, b, h]) => [...t(a, b), (h + (q || 0)) & 7]); return { id, kind: 'four', e, n, squares: [2, 2], rows: [['bpBigTable', 0, 0, q || 0, {}]].concat(S4.map(([a, b, h]) => ['chair', a, b, h, CH])), seats: S4 }; };   // q 0, or 2: a quarter turn
  const TABLES = { window: two('window', -1.35, -3), door: two('door', 0.65, -3), big: four('big', -0.35, -0.5, 2) };
  const FIXED = [
    ['bpBigPot', -1.7, -0.12, 0, {}], ['glassCounter', -0.6, 1.02, 0, { w: 1.5, d: 0.62, h: 1.1, goods: 'cakes' }], ['counter', 1.4, 1.02, 0, { w: 2.5, d: 0.62, mat: 'tvOak' }], ['till', 2.05, 1.0, 0, {}, 0.95],
    ['stepShelf', -2.22, 3.2, 0, { w: 1.4, d: 0.66, goods: 'bread', mat: 'tvOak' }], ['bpChalkBoard', -2.22, 3.55, 0, {}], ['dishSink', 0.02, 3.2, 0, { w: 1.5 }], ['bpBackWindow', -0.05, 3.55, 0, {}], ['stoveRange', 1.95, 3.12, 0, {}], ['bpPipe', 2.45, 3.4, 0, {}, 0.95], ['copperPans', 1.6, 3.55, 0, { w: 1.2 }],
    ['coatPegs', -1.08, 3.55, 0, { w: 0.75, coats: [['coatA', 'sfNavy'], ['hatA', 'sfRed']] }], ['bpDoorBell', 2.95, -3.3, 0, {}], ['doormat', 2.15, -3.2, 0, { w: 0.9, d: 0.5 }],
    ['bpPriceCard', -1.05, 0.9, 0, { edge: 'red' }, 1.1], ['bpPriceCard', -0.6, 0.9, 0, { edge: 'blue' }, 1.1], ['bpPriceCard', -0.15, 0.9, 0, { edge: 'yellow' }, 1.1] ];
  const WRONG = two('door', 1.65, -1);   // the same table put down in the way, for the lesson
  const LAMPS = [[-0.35, -3, 0.75], [-0.35, -0.5, 0.76], [0.5, 1.1, 0.95]];
  const WORK = { serve: [0.75, 1.55, 0], till: [2.05, 1.55, 0], cook: [1.95, 2.3, 4], wash: [0.02, 2.4, 4], pot: [-2.05, 0.55, 0], bread: [-2.0, 2.35, 4], order: [1.6, 0.48, 4], enter: [2.15, -3, 4] };
  /* where a queue stands: first at the counter, then back to the door, then outside on the walk (z 0 there). With the table in the way there is
     no room between table and door for more than one */
  const QUEUE = { right: [[1.6, 0.48, 4], [2.2, -0.35, 4], [2.2, -1.2, 4], [2.2, -2.05, 4], [2.15, -2.95, 4]], wrong: [[1.6, 0.48, 4], [2.15, -2.35, 4], [2.15, -3.1, 4]], outside: [[2.16, -4.75, 4], [2.95, -4.95, 5], [3.7, -5.05, 6], [4.45, -4.95, 6]] };
  Y.BigPot = { QUEUE, GRID, z0, mid, room, outside, TABLES, WRONG, FIXED, LAMPS, WORK, two, four, DOOR };
})(typeof globalThis !== 'undefined' ? globalThis : this);
