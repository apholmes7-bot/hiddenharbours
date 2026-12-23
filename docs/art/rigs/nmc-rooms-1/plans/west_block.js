/* the west block: the bookshop (new and used) and the gift and souvenir shop; the flats' stair at the back, from the lane */
(function (R) { const F = R.FLOORS, W = R.WALLS;
  const books = W.paint({ trim: 'tvWalnut', low: W.panel('tvWalnut', 3), up: W.flat('sfGreen', 1) }), gifts = W.paint({ trim: 'tvWhite', low: W.board('sfNavy', 3), up: W.stripe('sfSkyW', 4, 'tvWhite', 4, 0.375) });
  const plain = W.paint({ trim: 'tvCream', up: W.flat('tvPaper', 4) });
  R.PLANS.west_block = { id: 'west_block', structure: 'structure.nmc_main_street_west_block', size: [13, 12.5], trim: 'tvCream', outline: [[-6.5, 0], [6.5, 0], [6.5, 12.5], [-6.5, 12.5]], edges: { w: -6.5, e: 6.5 },
    street: [{ line: [[-6.5, 0], [0, 0]], mat: 'awnG' }, { line: [[0, 0], [6.5, 0]], mat: 'navy' }],
    rooms: [
      { id: 'books', name: 'The bookshop', shop: 'books', areas: [[-6.3, 0, 0, 8.9], [-6.3, -3.0, 8.9, 12.3]], floor: F.boards('tvOak', { lo: 2, w: 0.34 }), wall: books },
      { id: 'books_back', name: 'The bookshop’s back room', back: true, areas: [[-3.0, -1.3, 8.9, 12.3]], floor: F.boards('tvOak', { lo: 1 }), wall: plain },
      { id: 'gifts', name: 'The gift and souvenir shop', shop: 'gifts', areas: [[0, 6.3, 0, 8.9], [3.0, 6.3, 8.9, 12.3]], floor: F.boardsNS('tvCloth', { lo: 1, w: 0.34 }), wall: gifts },
      { id: 'gifts_back', name: 'The gift shop’s back room', back: true, areas: [[1.3, 3.0, 8.9, 12.3]], floor: F.boards('tvPine', { lo: 1 }), wall: plain },
      { id: 'hall', name: 'The flats’ stair, from the back lane', hall: true, areas: [[-1.3, 1.3, 8.9, 12.3]], floor: F.tiles('sfStone', { lo: 2 }), wall: plain }],
    walls: [{ e: 0, n0: 0.2, n1: 8.9, kind: 'party' }, { n: 8.9, e0: -3.07, e1: 0, of: 'books', doors: [[-2.35, -1.4]] }, { n: 8.9, e0: 0, e1: 3.07, of: 'gifts', doors: [[1.75, 2.75]] },
      { e: -3.0, n0: 8.9, n1: 12.3 }, { e: 3.0, n0: 8.9, n1: 12.3 }, { e: -1.3, n0: 8.9, n1: 12.3, kind: 'party' }, { e: 1.3, n0: 8.9, n1: 12.3, kind: 'party', doors: [[9.05, 9.97]] }, { n: 10.7, e0: -3.0, e1: -1.3, of: 'books_back', doors: [[-2.32, -1.4]] }, { n: 10.7, e0: 1.3, e1: 3.0, of: 'gifts_back', doors: [[1.4, 2.32]] }],
    stairs: [{ e: -1.2, n0: 9.6, n1: 12.3, w: 0.95 }], backDoors: [{ e0: 0.1, e1: 1.0, mat: 'sfGreen' }],
    keepers: [{ room: 'books', at: [-2.55, 8.1], face: 'S' }], customers: { books: [[-1.5, 5.9], [-4.2, 10.4], [-2.35, 2.0]] },
    rows: [
      ['stage', -3.82, 0.5, 'S', { w: 4.6, d: 0.55, mat: 'awnG', show: [['openBookBig', -0.9], ['stackTall', 1.0], ['faceBook', -2.0, ['sfPlum']], ['faceBook', 0.05, ['sfBlue']], ['stackBooks', 1.85, ['sfGreen', 'tvGold']]] }],
      ['doormat', -0.85, 0.75, 'S', { w: 0.95, d: 0.6 }], ['rug', -1.1, 4.3, 'S', { w: 1.1, d: 5.4, mat: 'tvRed' }],
      ['stepShelf', -5.93, 2.9, 'E', { w: 2.2, d: 0.72, mat: 'tvWalnut' }], ['stepShelf', -5.93, 5.6, 'E', { w: 2.2, d: 0.72, mat: 'tvWalnut', seed: 4 }],
      ['island', -3.45, 2.75, 'S', { w: 2.1, d: 0.7, mat: 'tvWalnut' }], ['island', -3.45, 4.8, 'S', { w: 2.1, d: 0.7, mat: 'tvWalnut', seed: 3 }], 
      ['counter', -2.75, 7.35, 'S', { w: 2.0, d: 0.6, mat: 'tvWalnut', topMat: 'tvOak' }], ['till', -3.45, 7.35, 'S', { z: 0.95 }], 
      ['bookWall', -4.68, 11.86, 'S', { w: 3.0, ladder: 0.75 }], ['readingBench', -5.9, 9.7, 'E', { w: 1.3 }], ['globe', -3.4, 9.3, 'S', {}],
      ['deskLamp', -1.98, 7.4, 'S', { z: 0.95 }], ['tavern:floorLamp', -6.0, 11.1, 'S', {}], ['sconce', -2.2, 12.3, 'S', {}],
      ['bookBoxes', -2.65, 10.1, 'S', { k: 1 }], ['appliance:toilet', -2.6, 11.9, 'S'], ['appliance:basin', -1.75, 12.05, 'S']],
  };
})(globalThis.NmcRooms);
