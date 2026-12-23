'use strict';
/* THE CREAM SALTBOX. Angus and Theresa Gillis, who dry the fish and keep the hens. Life is in the big back kitchen: the couch by the stove, the
   clock by the stair. A small front room, a salt pantry, a bathroom. */
module.exports = { id: 'cream_saltbox', name: 'the cream saltbox', who: 'Angus and Theresa Gillis, of the drying flakes', only: ['a couch in the kitchen for the nap after dinner', 'boxes of salt fish and a barrel in the pantry', 'the standing clock and the barometer'],
  levels: {
    ground: { rooms: [{ id: 'kitchen', rect: [-3.22, 3.22, -0.4, 4.035], floor: 'paintOx', wall: 'creamBoard' }, { id: 'pantry', rect: [-3.22, -1.1, -1.95, -0.4], floor: 'flag', wall: 'barn' }, { id: 'bathroom', rect: [-3.22, -1.1, -4.035, -1.95], floor: 'tile', wall: 'whiteBoard' }, { id: 'front room', rect: [-1.1, 3.22, -4.035, -0.4], floor: 'dark', wall: 'plum', dado: 'whiteBoard' }],
      parts: [{ axis: 'ew', at: -0.4, from: -3.22, to: 2.28, doors: [[-2.1, 1.0], [0.2, 1.2]] }, { axis: 'ns', at: -1.1, from: -4.035, to: -0.4, doors: [[-2.95, 1.0]] }, { axis: 'ew', at: -1.95, from: -3.22, to: -1.1 }], stair: { dir: 'n', e0: 2.34, e1: 3.24, foot: 0.05, head: 2.85, open: 'w', runner: 'runR', riser: 'cream' },
      items: [
        ['plateDresser', 'pine', 0.42, 3.76, 'S'], ['ap:kitchenSink', null, -1.5, 3.72, 'S'], ['ap:cookStove', null, -0.6, 3.72, 'S'], ['curtainsCafe', 'red', -1.436, 4.035, 'S'], ['curtainsCafe', 'red', 1.436, 4.035, 'S'], ['longClock', 'walnut', 2.1, 3.86, 'S'], ['ap:prepCounter', null, -2.52, 3.72, 'S'], ['barometer', 'walnut', -2.5, 4.035, 'S'],
        ['daybed', 'wool', -2.75, 1.92, 'E'], ['tableRound', 'laid', 0.95, 1.65, 'S'], ['kitchenChair', 'green', 0.17, 1.65, 'E'], ['kitchenChair', 'green', 1.73, 1.65, 'W'], ['oilLamp', 'blue', 0.95, 1.9, 'S', { z: 0.75, id: 'kitchen lamp' }], ['rockingChair', 'walnut', -1.08, 1.02, 'S'], ['rugHooked', 'night', -1.2, 2.2, 'S'],
        ['fishCrates', 'grey', -2.93, -1.2, 'E'], ['barrelRope', 'oak', -1.42, -1.6, 'S'],
        ['ap:bath', null, -2.38, -3.62, 'N'], ['ap:toilet', null, -2.82, -2.48, 'E'], ['ap:basin', null, -1.72, -2.25, 'S'],
        ['settle', 'oak', -0.74, -1.5, 'E'], ['parlourStove', 'iron', 2.92, -2.1, 'W'], ['armchair', 'rust', 1.0, -2.62, 'N'], ['radio', 'walnut', 1.4, -0.66, 'S'], ['rugWoven', 'moss', 1.75, -2.1, 'S'], ['woolBasket', 'mixed', 2.9, -2.85, 'S'], ['clothesHorse', 'work', 2.3, -3.65, 'S'], ['doorMat', 'rope', 0, -3.65, 'S']] },
    upper: { rooms: [{ id: 'landing', rect: [-3.22, 3.22, 2.8, 4.035], floor: 'dark', wall: 'creamBoard' }, { id: 'their room', rect: [-3.22, -0.1, -4.035, 2.8], floor: 'paintOx', wall: 'plum' }, { id: 'spare room', rect: [-0.1, 3.22, -4.035, 2.8], floor: 'dark', wall: 'butterStripe' }],
      parts: [{ axis: 'ew', at: 2.8, from: -3.22, to: 2.28, doors: [[-1.8, 1.0], [0.9, 1.0]] }, { axis: 'ns', at: -0.1, from: -4.035, to: 2.8 }], well: { dir: 'n', e0: 2.34, e1: 3.24, n0: 0.05, n1: 2.85, rails: ['s', 'w'], m: 'wood', rail: 'cream' },
      items: [
        ['pic_codfish', null, 0.1, 4.035, 'S', { z: 0.4 }], ['pic_couple', null, -0.6, 4.035, 'S', { z: 0.32 }],
        ['bedIronDouble', 'wool', -2.12, -3.28, 'E'], ['nightTable', 'walnut', -2.95, -2.25, 'S'], ['oilLamp', 'blue', -2.95, -2.25, 'S', { z: 0.62, id: 'bedside lamp' }], ['chestDrawers', 'walnut', -0.68, 2.48, 'S'], ['wardrobe', 'pine', -2.92, 2.1, 'E'], ['rugBraided', 'moss', -1.4, -1.6, 'S'], ['blanketBox', 'green', -0.42, -0.9, 'W'], ['washstand', 'pine', -0.42, 0.9, 'W'],
        ['bedWoodSingle', 'patch', 2.12, -3.45, 'W'], ['nightTable', 'crate', 0.72, -3.7, 'S'], ['oilLamp', 'red', 0.72, -3.7, 'S', { z: 0.6, id: 'spare room lamp' }], ['flourBin', 'cream', 0.25, -1.9, 'S'], ['clothesHorse', 'work', 2.5, -0.75, 'S']] } },
  lampsAt8: { ground: ['kitchen lamp'], upper: ['bedside lamp'] }, festive: { ground: [['garlandWall', 'fir', 0, 4.03, 'S'], ['windowCandle', 'lit', 1.436, 3.9, 'S', { z: 0.98 }]], upper: [] } };
