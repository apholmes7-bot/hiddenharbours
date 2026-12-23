'use strict';
/* THE TEACHER'S CAPE. Eileen Doiron, alone. Two rooms side by side, the stair up the study's west wall; upstairs a low landing with books
   along it, her bedroom and the washroom. */
module.exports = { id: 'teachers_cape', name: 'the teacher’s cape', who: 'Eileen Doiron, who teaches', sash: 'six', only: ['the globe she brings home', 'exercise books on every flat thing', 'a wall of books on the landing'],
  levels: {
    ground: { rooms: [{ id: 'study', rect: [-3.3, 0.85, -2.8, 2.8], floor: 'pale', wall: 'mint', dado: 'whiteBoard' }, { id: 'kitchen', rect: [0.85, 3.3, -2.8, 2.8], floor: 'linoGreen', wall: 'butter', dado: 'whiteBoard' }],
      parts: [{ axis: 'ns', at: 0.85, from: -2.8, to: 2.8, doors: [[-0.95, 1.25]] }], stair: { dir: 'n', e0: -3.3, e1: -2.4, foot: -1.45, head: 1.4, open: 'e', runner: 'runG' },
      items: [
        ['bookcase', 'white', -1.18, 2.62, 'S'], ['tv:writingDesk', null, 0.0, 2.45, 'S'], ['kitchenChair', 'cream', 0.0, 1.85, 'N'], ['tableLamp', 'cream', -0.36, 2.55, 'S', { z: 0.78, id: 'desk lamp' }], ['curtains', 'sage', 0, 2.8, 'S'], ['curtains', 'sage', -2.333, 2.8, 'S'],
        ['rugWoven', 'blue', -0.95, 0.35, 'S'], ['armchair', 'moss', -1.75, 0.6, 'E'], ['floorLamp', 'green', -1.85, 1.35, 'S', { id: 'reading lamp' }], ['sideTable', 'walnut', -1.8, -0.1, 'S'], ['vaseFlowers', 'white', -1.8, -0.1, 'S', { z: 0.58 }], ['globe', 'blue', 0.5, 0.9, 'S'], ['bookShelfLow', 'pine', 0.62, 0.25, 'W'], ['potPlant', 'green', 0.62, 1.55, 'S'], ['umbrellaCrock', 'blue', -0.76, -2.6, 'S'], ['doorMat', 'rope', 0, -2.4, 'S'],
        ['ap:kitchenSink', null, 2.333, 2.5, 'S'], ['curtainsCafe', 'butter', 2.333, 2.8, 'S'], ['ap:cookStove', null, 1.35, 2.48, 'S'], ['ap:fridge', null, 2.95, 0.4, 'W'], ['dropLeaf', 'green', 2.98, 1.36, 'W'], ['kitchenChair', 'cream', 2.45, 1.3, 'E'], ['oilLamp', 'blue', 3.0, 1.55, 'S', { z: 0.74, id: 'kitchen lamp' }], ['flourBin', 'cream', 3.0, -0.6, 'S'], ['ap:prepCounter', null, 2.95, -1.95, 'W']] },
    upper: { rooms: [{ id: 'landing', rect: [-3.3, 3.3, 1.2, 2.8], floor: 'pale', wall: 'mint' }, { id: 'bedroom', rect: [-3.3, 0.95, -2.8, 1.2], floor: 'pale', wall: 'skyStripe' }, { id: 'washroom', rect: [0.95, 3.3, -2.8, 1.2], floor: 'tileMint', wall: 'whiteBoard' }],
      parts: [{ axis: 'ew', at: 1.3, from: -2.32, to: 3.3, doors: [[-1.35, 1.0], [2.05, 1.0]] }, { axis: 'ns', at: 0.95, from: -2.8, to: 1.3 }], well: { dir: 'n', e0: -3.3, e1: -2.4, n0: -1.45, n1: 1.4, rails: ['s', 'e'] },
      items: [
        ['bookShelfLow', 'pine', -1.55, 2.62, 'S'], ['bookShelfLow', 'blue', -0.6, 2.62, 'S'], ['bookShelfLow', 'pine', 0.35, 2.62, 'S'], ['potPlant', 'bloom', 3.05, 2.55, 'S'], ['hallRunner', 'green', 0.4, 1.98, 'W'],
        ['bedIronSingle', 'star', -1.35, -2.3, 'W'], ['nightTable', 'white', -0.08, -2.5, 'S'], ['oilLamp', 'blue', -0.08, -2.5, 'S', { z: 0.62, id: 'bedside lamp' }], ['rugHooked', 'boat', -1.1, -0.9, 'S'], ['chestDrawers', 'cream', 0.05, 0.95, 'S'], ['rockingChair', 'white', 0.35, -0.3, 'W'], ['blanketBox', 'green', 0.64, -1.75, 'W'],
        ['ap:shower', null, 2.75, -2.3, 'W'], ['ap:toilet', null, 1.38, 0.2, 'E'], ['ap:basin', null, 3.06, -0.5, 'W']] } },
  lampsAt8: { ground: ['reading lamp', 'desk lamp'], upper: [] }, festive: { ground: [['windowCandle', 'lit', 0, 2.62, 'S', { z: 0.98 }], ['garlandWall', 'fir', -1.35, 2.79, 'S']], upper: [] } };
