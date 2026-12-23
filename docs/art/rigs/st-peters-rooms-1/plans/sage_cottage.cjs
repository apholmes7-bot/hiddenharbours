'use strict';
/* THE SAGE COTTAGE. Junior, alone, no upstairs. One long working room with the stove, his traps and his table in it; off its east side a bunk
   room and a shower room. */
module.exports = { id: 'sage_cottage', name: 'the sage cottage', who: 'Junior, who fishes traps', only: ['his own painted buoys on the wall', 'a trap half built on the floor', 'a bunk like the one aboard'],
  levels: { ground: { rooms: [{ id: 'the big room', rect: [-3.1, 0.95, -3.825, 3.825], floor: 'grey', wall: 'pineBoard' }, { id: 'bunk room', rect: [0.95, 3.1, -0.9, 3.825], floor: 'grey', wall: 'pineLap' }, { id: 'shower room', rect: [0.95, 3.1, -3.825, -0.9], floor: 'slab', wall: 'greenBoard' }],
    parts: [{ axis: 'ns', at: 0.95, from: -3.825, to: 3.825, doors: [[-2.1, 1.25], [0.6, 1.25]] }, { axis: 'ew', at: -0.9, from: 0.95, to: 3.1 }],
    items: [
      ['ap:kitchenSink', null, -1.386, 3.52, 'S'], ['ap:cookStove', null, -0.42, 3.52, 'S'], ['buoyString', 'own', 0.36, 3.825, 'S'], ['netFloats', 'cork', -2.5, 3.825, 'S'], ['icebox', 'oak', 0.52, 3.5, 'S'], ['fishCrates', 'grey', -2.62, 3.5, 'S'], ['curtainsCafe', 'plaid', -1.386, 3.825, 'S'],
      ['tableSquare', 'bare', -2.55, 1.35, 'S'], ['kitchenChair', 'oak', -1.86, 1.35, 'W'], ['kitchenChair', 'oak', -2.55, 2.05, 'S'], ['oilLamp', 'red', -2.6, 1.45, 'S', { z: 0.75, id: 'table lamp' }],
      ['trapHalf', 'lath', -0.75, 0.3, 'S'], ['stool', 'red', -0.75, -0.32, 'S'], ['workBench', 'plain', -2.72, -0.75, 'E'], ['trapStack', 'lath', -2.62, -2.4, 'S'], ['trapStack', 'lath', -2.62, -3.4, 'S'], ['barrelRope', 'oak', -1.8, -3.48, 'S'], ['bootTray', 'one', 0.71, -3.2, 'W'], ['doorMat', 'rope', 0, -3.45, 'S'],
      ['bunk', 'wool', 2.05, 3.36, 'S'], ['coatHooks', 'lone', 2.45, 3.825, 'S'], ['chestDrawers', 'pine', 2.82, 1.4, 'W'], ['tableLamp', 'cream', 2.82, 1.6, 'S', { z: 0.94, id: 'bunk lamp' }], ['blanketBox', 'pine', 2.45, -0.55, 'S'],
      ['ap:shower', null, 2.66, -1.4, 'S'], ['ap:toilet', null, 1.6, -3.42, 'N'], ['ap:basin', null, 2.5, -3.58, 'N']] } },
  lampsAt8: { ground: ['table lamp', 'bunk lamp'] }, festive: { ground: [['windowCandle', 'lit', 1.386, 3.7, 'S', { z: 0.98 }]] } };
