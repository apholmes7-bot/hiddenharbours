/* the corner block: the bakery and its cafe corner, the clothing boutique, the ice cream and fudge shop, the chocolates; the flats' stair at the back */
(function (R) { const F = R.FLOORS, W = R.WALLS;
  const bake = W.paint({ trim: 'sfCream', low: W.tile('sfMint', 3), up: W.flat('sfCream', 3) }), bakeH = W.paint({ trim: 'sfCream', low: W.tile('sfTile', 3), up: W.tile('sfTile', 4) });
  const cloth = W.paint({ trim: 'tvWhite', low: W.panel('sfTaupe', 3), up: W.flat('sfPlum', 4) }), ice = W.paint({ trim: 'tvWhite', low: W.stripe('sfPink', 3, 'tvWhite', 4, 0.25), up: W.flat('sfPink', 4) }), choc = W.paint({ trim: 'tvGilt', low: W.panel('sfChoc', 3), up: W.damask('tvLeather', 2) });
  R.PLANS.corner_block = { id: 'corner_block', structure: 'structure.nmc_main_street_corner_block', size: [11.4, 13.5], trim: 'tvCream', outline: [[-5.7, 0], [3.3, 0], [5.7, 2.4], [5.7, 13.5], [-5.7, 13.5]], edges: { w: -5.7, e: 5.7, en: 12.6 },
    street: [{ line: [[-5.7, 0], [-1.3, 0]], mat: 'awnK' }, { line: [[-1.3, 0], [3.3, 0]], mat: 'awnG' }, { line: [[3.3, 0], [5.7, 2.4]], mat: 'awnG' }, { line: [[5.7, 2.4], [5.7, 7.7]], mat: 'trimW' }, { line: [[5.7, 7.7], [5.7, 12.6]], mat: 'prodBr' }],
    rooms: [
      { id: 'bakery', name: 'The bakery and its café corner', shop: 'bakery', areas: [[-1.3, 2.0, 0, 8.4], [2.0, 5.7, 0, 2.62]], floor: F.checker('sfCream', 'sfFloorT', { s: 0.5, a: 3, b: 3 }), wall: bake },
      { id: 'bakehouse', name: 'The bakehouse', back: true, areas: [[-1.3, 2.0, 8.4, 13.3]], floor: F.tiles('sfFloorT', { s: 0.375, lo: 1 }), wall: bakeH },
      { id: 'clothing', name: 'The clothing boutique', shop: 'clothing', areas: [[-5.5, -1.3, 0, 5.4], [-5.5, -3.5, 5.4, 13.3]], floor: F.parquet('tvTan', { lo: 2 }), wall: cloth },
      { id: 'clothing_back', name: 'The sewing room', back: true, areas: [[-3.5, -1.3, 5.4, 7.95]], floor: F.boards('tvPine', { lo: 1 }), wall: cloth },
      { id: 'hall', name: 'The flats’ stair and the shops’ washroom', hall: true, areas: [[-3.5, -1.3, 7.95, 13.3]], floor: F.tiles('sfStone', { lo: 2 }), wall: R.plain },
      { id: 'icecream', name: 'The ice cream and fudge shop', shop: 'icecream', areas: [[2.0, 5.7, 2.62, 7.7]], floor: F.checker('tvWhite', 'sfPink', { s: 0.5, a: 4, b: 3 }), wall: ice },
      { id: 'icecream_back', name: 'The ice cream shop’s cold store', back: true, areas: [[2.0, 3.6, 5.75, 7.7]], floor: F.tiles('sfTile', { lo: 2 }), wall: ice },
      { id: 'chocolates', name: 'The chocolates and candy', shop: 'chocolates', areas: [[2.0, 5.7, 7.7, 13.3]], floor: F.boardsNS('sfChoc', { lo: 3, w: 0.3 }), wall: choc },
      { id: 'chocolates_back', name: 'The chocolatier’s store', back: true, areas: [[2.0, 3.75, 7.7, 9.05]], floor: F.tiles('sfTaupe', { lo: 1 }), wall: choc }],
    walls: [{ e: -1.3, n0: 0.2, n1: 13.3, kind: 'party', doors: [[9.65, 10.6]] }, { e: 2.0, n0: 2.62, n1: 13.3, kind: 'party' }, { n: 2.62, e0: 2.0, e1: 5.5, of: 'bakery' }, { n: 7.7, e0: 2.0, e1: 5.5, of: 'icecream' }, { n: 8.4, e0: -1.23, e1: 1.93, of: 'bakery', doors: [[0.9, 1.88]] },
      { n: 5.4, e0: -3.5, e1: -1.37, of: 'clothing' }, { e: -3.5, n0: 5.33, n1: 13.3, doors: [[6.9, 7.85]] }, { n: 7.95, e0: -3.43, e1: -1.37, of: 'clothing_back', doors: [[-2.3, -1.38]] }, { e: -2.36, n0: 8.02, n1: 9.55, doors: [[8.1, 9.05]] }, { n: 9.55, e0: -3.43, e1: -2.29, of: 'hall', doors: [] },
      { n: 5.75, e0: 2.07, e1: 3.6, of: 'icecream', doors: [[2.6, 3.53]] }, { e: 3.6, n0: 5.68, n1: 7.63, doors: [[5.85, 6.8]] }, { n: 9.05, e0: 2.07, e1: 3.75, of: 'chocolates_back', doors: [[2.1, 3.02]] }, { e: 3.75, n0: 7.77, n1: 9.12 }],
    stairs: [{ e: -3.4, n0: 10.55, n1: 13.3, w: 0.95 }], backDoors: [{ e0: -2.28, e1: -1.55, mat: 'sfNavy' }],
    keepers: [{ room: 'bakery', at: [0.35, 6.45], face: 'S' }, { room: 'clothing', at: [-2.1, 4.65], face: 'S' }, { room: 'icecream', at: [4.6, 6.65], face: 'S' }, { room: 'chocolates', at: [2.6, 10.3], face: 'E' }],
    customers: { bakery: [[0.6, 4.65], [0.9, 1.3], [1.1, 3.4]], clothing: [[-2.7, 3.0], [-4.8, 4.6], [-4.5, 11.6]], icecream: [[4.2, 4.7], [3.4, 4.3]], chocolates: [[4.5, 10.3], [4.5, 12.3]] },
    rows: [
      ['stage', 1.55, 0.48, 'S', { w: 2.8, d: 0.5, mat: 'awnG', topMat: 'tvOak', show: [['loafBig', -1.05, null, 0.18], ['loafBig', -0.45, null, 0.18], ['loafBig', -1.05, null, -0.16], ['loafBig', -0.45, null, -0.16], ['basketBread', 0.2], ['cakeBig', 0.9]] }], ['doormat', -0.6, 0.75, 'S', { w: 0.95, d: 0.6 }],
      ['glassCounter', 0.97, 5.5, 'S', { w: 1.9, d: 0.7, mat: 'awnG', goods: 'cakes', id: 'counter' }], ['till', 0.98, 5.6, 'S', { z: 1.2 }], ['coffeeMachine', 1.52, 5.6, 'S', { z: 1.2 }],
      ['wallShelf', -0.35, 8.15, 'S', { w: 1.7, d: 0.34, h: 1.75, mat: 'tvOak', goods: 'bread' }],
      ['tableTwo', -0.55, 3.55, 'S', { w: 0.62, cloth: null }], ['chair', -0.55, 4.15, 'S', {}], ['chair', -0.55, 2.95, 'N', {}], ['tableTwo', 2.65, 2.15, 'S', { w: 0.62 }], ['chair', 2.15, 2.2, 'E', {}], ['chair', 3.15, 2.2, 'W', {}],
      ['oven', -0.02, 12.65, 'S', { w: 2.3, d: 1.3, of: 'bakery' }], ['trayRack', 1.52, 13.0, 'S', { w: 0.78, d: 0.55 }], ['stepShelf', 1.7, 3.95, 'W', { w: 1.3, d: 0.45, h: 0.95, mat: 'tvPine', goods: 'bread' }], ['doughTable', -0.2, 10.75, 'S', { w: 1.5, d: 0.8 }], ['sacks', -0.72, 9.0, 'S', {}], ['appliance:kitchenSink', 1.6, 11.6, 'W'],
      // the boutique
      ['stage', -2.92, 0.5, 'S', { w: 2.6, d: 0.55, mat: 'awnK', topMat: 'sfTaupe', show: [] }], ['dressForm', -3.75, 0.55, 'S', { z: 0.5, wear: 'dress', mat: 'sfRed' }], ['dressForm', -2.92, 0.55, 'S', { z: 0.5, wear: 'jacket', mat: 'sfNavy' }], ['dressForm', -2.1, 0.55, 'S', { z: 0.5, wear: 'smock', mat: 'sfYel' }], ['rug', -4.5, 8.6, 'S', { w: 1.0, d: 5.6, mat: 'sfPlum', edge: 'tvCream' }],
      ['tripleMirror', -4.5, 13.05, 'S', { }], ['clothesRail', -5.2, 3.5, 'E', { w: 2.0 }], ['clothesRail', -5.2, 7.3, 'E', { w: 2.2, seed: 3 }], ['counter', -2.3, 3.95, 'S', { w: 1.7, d: 0.55, mat: 'sfTaupe', topMat: 'tvWhite', goods: 'folded' }], ['tavern:tableLampBrass', -1.65, 4.05, 'S', { z: 0.95 }], ['home:potPlant', -1.65, 1.3, 'S', {}], ['home:hallChair', -3.75, 9.2, 'W', {}],
      ['cuttingTable', -2.05, 6.15, 'S', { w: 1.3, d: 0.7 }], ['appliance:toilet', -2.93, 9.1, 'S'],
      // the ice cream shop
      ['dipCounter', 4.6, 5.75, 'S', { w: 1.75, d: 0.75 }], ['till', 4.0, 5.95, 'S', { z: 0.95 }], ['giantCone', 2.5, 4.98, 'S', {}], ['stepShelf', 2.4, 3.75, 'E', { w: 1.6, d: 0.6, h: 1.05, mat: 'tvWhite', goods: 'fudge' }], ['doormat', 5.0, 3.25, 'E', { w: 0.95, d: 0.6, mat: 'sfPlum' }], ['appliance:chestFreezer', 2.75, 7.3, 'S'],
      // the chocolates
      ['chocKettle', 2.95, 12.75, 'S', {}], ['wallShelf', 4.62, 13.12, 'S', { w: 1.5, d: 0.34, h: 2.0, mat: 'sfChoc', goods: 'sweets' }], ['counter', 3.4, 10.3, 'E', { w: 1.8, d: 0.6, mat: 'sfChoc', topMat: 'sfTile', goods: 'chocolates' }], ['stage', 5.2, 9.55, 'E', { w: 3.0, d: 0.5, mat: 'prodBr', topMat: 'tvGilt', goods: 'chocolates' }], ['copperPans', 2.9, 13.3, 'S', { w: 1.6 }], ['doormat', 5.0, 11.75, 'E', { w: 0.95, d: 0.6, mat: 'sfRed' }], ['sacks', 3.15, 8.35, 'S', { k: 1 }]],
  };
})(globalThis.NmcRooms);
