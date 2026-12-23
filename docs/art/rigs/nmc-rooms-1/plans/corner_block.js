/* the corner block: the bakery and its cafe corner, the clothing boutique, the ice cream and fudge shop, the chocolates; the flats' stair at the back */
(function (R) { const F = R.FLOORS, W = R.WALLS, cr = 'tvCream';
  const bake = W.paint({ trim: 'sfCream', low: W.tile('sfMint', 3), up: W.flat('sfCream', 3) }), bakeH = W.paint({ trim: 'sfCream', low: W.tile('sfTile', 3), up: W.tile('sfTile', 4) });
  const cloth = W.paint({ trim: 'tvWhite', low: W.panel('sfTaupe', 3), up: W.flat('sfTaupe', 4) }), ice = W.paint({ trim: 'tvWhite', low: W.stripe('sfPink', 3, 'tvWhite', 4, 0.25), up: W.flat('sfPink', 4) }), choc = W.paint({ trim: 'tvGilt', low: W.panel('sfChoc', 3), up: W.damask('tvLeather', 2) });
  const plain = W.paint({ trim: 'tvCream', up: W.flat('tvPaper', 4) });
  R.PLANS.corner_block = { id: 'corner_block', structure: 'structure.nmc_main_street_corner_block', size: [11.4, 13.5], trim: 'tvCream', outline: [[-5.7, 0], [3.3, 0], [5.7, 2.4], [5.7, 13.5], [-5.7, 13.5]], edges: { w: -5.7, e: 5.7, en: 12.6 },
    street: [{ line: [[-5.7, 0], [-1.3, 0]], mat: 'awnK' }, { line: [[-1.3, 0], [3.3, 0]], mat: 'awnG' }, { line: [[3.3, 0], [5.7, 2.4]], mat: 'awnG' }, { line: [[5.7, 2.4], [5.7, 7.7]], mat: 'trimW' }, { line: [[5.7, 7.7], [5.7, 12.6]], mat: 'prodBr' }],
    rooms: [
      { id: 'bakery', name: 'The bakery and its café corner', shop: 'bakery', areas: [[-1.3, 2.0, 0, 8.4], [2.0, 5.7, 0, 2.62]], floor: F.checker('sfCream', 'sfFloorT', { s: 0.5, a: 3, b: 3 }), wall: bake },
      { id: 'bakehouse', name: 'The bakehouse', back: true, areas: [[-1.3, 2.0, 8.4, 9.3], [-2.5, 2.0, 9.3, 13.3]], floor: F.tiles('sfFloorT', { s: 0.375, lo: 1 }), wall: bakeH },
      { id: 'clothing', name: 'The clothing boutique', shop: 'clothing', areas: [[-5.5, -1.3, 0, 6.6]], floor: F.parquet('tvTan', { lo: 2 }), wall: cloth },
      { id: 'clothing_back', name: 'The sewing room', back: true, areas: [[-5.5, -1.3, 6.6, 9.3]], floor: F.boards('tvPine', { lo: 1 }), wall: cloth },
      { id: 'hall', name: 'The flats’ stair, from the back lane', hall: true, areas: [[-5.5, -2.5, 9.3, 13.3]], floor: F.tiles('sfStone', { lo: 2 }), wall: plain },
      { id: 'icecream', name: 'The ice cream and fudge shop', shop: 'icecream', areas: [[2.0, 5.7, 2.62, 7.7]], floor: F.checker('tvWhite', 'sfPink', { s: 0.5, a: 4, b: 3 }), wall: ice },
      { id: 'chocolates', name: 'The chocolates and candy', shop: 'chocolates', areas: [[2.0, 5.7, 7.7, 13.3]], floor: F.boardsNS('sfChoc', { lo: 3, w: 0.3 }), wall: choc }],
    walls: [{ e: -1.3, n0: 0.2, n1: 9.3, kind: 'party' }, { e: 2.0, n0: 2.62, n1: 13.3, kind: 'party' }, { n: 2.62, e0: 2.0, e1: 5.5, of: 'bakery' }, { n: 7.7, e0: 2.0, e1: 5.5, of: 'icecream' }, { n: 8.4, e0: -1.3, e1: 2.0, of: 'bakery', doors: [[0.9, 1.9]] }, { n: 6.6, e0: -5.5, e1: -1.3, of: 'clothing', doors: [[-2.5, -1.5]] },
      { n: 9.3, e0: -5.5, e1: -1.3, of: 'clothing_back', doors: [[-3.6, -2.65]] }, { e: -2.5, n0: 9.3, n1: 13.3, doors: [[9.9, 10.85]] }, { n: 11.7, e0: -3.6, e1: -2.5, of: 'hall', doors: [[-3.5, -2.6]] }, { e: -3.6, n0: 11.7, n1: 13.3 }],
    stairs: [{ e: -5.45, n0: 10.4, n1: 13.3, w: 0.95 }], backDoors: [{ e0: -4.35, e1: -3.7, mat: 'sfNavy' }],
    keepers: [{ room: 'bakery', at: [0.35, 6.45], face: 'S' }], customers: { bakery: [[0.6, 4.65], [0.9, 1.3], [2.35, 1.3]] },
    rows: [
      ['stage', 1.55, 0.48, 'S', { w: 2.8, d: 0.5, mat: 'awnG', topMat: 'tvOak', show: [['loaf', -1.05, null, 0.16], ['loaf', -0.6, null, 0.16], ['loaf', -1.05, null, -0.12], ['loaf', -0.6, null, -0.12], ['basketBread', 0], ['cakeWhite', 0.6], ['cakePink', 1.05]] }], ['doormat', -0.6, 0.75, 'S', { w: 0.95, d: 0.6 }],
      ['glassCounter', 0.97, 5.5, 'S', { w: 1.9, d: 0.7, mat: 'awnG', goods: 'cakes', id: 'counter' }], ['till', 0.98, 5.6, 'S', { z: 1.2 }],
      ['wallShelf', -0.25, 8.15, 'S', { w: 1.7, d: 0.34, h: 1.75, mat: 'tvOak', goods: 'bread' }], ['coffeeMachine', 1.52, 5.6, 'S', { z: 1.2 }],
      ['tableTwo', -0.55, 3.55, 'S', { w: 0.62, cloth: null }], ['chair', -0.55, 4.15, 'S', {}], ['chair', -0.55, 2.95, 'N', {}], ['tableTwo', 2.65, 2.15, 'S', { w: 0.62 }], ['chair', 2.15, 2.2, 'E', {}], ['chair', 3.15, 2.2, 'W', {}],
      ['oven', -0.95, 12.65, 'S', { w: 2.5, d: 1.3, of: 'bakery' }], ['peels', 0.75, 13.3, 'S', {}], ['trayRack', 1.5, 12.9, 'S', {}], ['doughTable', -0.45, 10.35, 'S', { w: 1.6, d: 0.8 }], ['sacks', -1.85, 10.95, 'S', {}],
      ['appliance:kitchenSink', 1.6, 10.6, 'W'], ['appliance:toilet', -3.05, 12.9, 'S'], ['sconce', 0.62, 13.3, 'S', {}]],
  };
})(globalThis.NmcRooms);
