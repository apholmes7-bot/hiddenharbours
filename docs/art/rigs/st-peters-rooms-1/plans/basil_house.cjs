'use strict';
/* BASIL'S GAMBREL. Basil Samson mends boats and nets, and lives round the edge of the work. The east half of the ground floor is his shop, with
   this winter's skiff on the stocks; stove, sink and chair keep to the west, the stair up the west wall. He sleeps in the loft beside the nets. */
module.exports = { id: 'basil_house', name: 'Basil’s gambrel', who: 'Basil Samson, net man and boat builder', only: ['a skiff on the stocks indoors', 'the net frame by the window', 'a full tool board over a bench'],
  levels: {
    ground: { rooms: [{ id: 'the house side', rects: [[-3.22, 0.4, -4.035, 4.035], [0.4, 1.2, -4.035, -1.9]], floor: 'wide', wall: 'woodLap' }, { id: 'the shop', rect: [0.4, 3.22, -1.9, 4.035], floor: 'greyE', wall: 'barn' }, { id: 'washroom', rect: [1.2, 3.22, -4.035, -1.9], floor: 'slab', wall: 'whiteBoard' }],
      parts: [{ axis: 'ns', at: 0.4, from: -1.9, to: 4.035, doors: [[-1.1, 1.2]] }, { axis: 'ew', at: -1.9, from: 0.4, to: 3.22 }, { axis: 'ns', at: 1.2, from: -4.035, to: -1.9, doors: [[-2.75, 1.25]] }], stair: { dir: 'n', e0: -3.24, e1: -2.34, foot: 0.05, head: 2.85, open: 'e', riser: 'dark' },
      items: [
        ['ap:kitchenSink', null, -1.436, 3.72, 'S'], ['ap:cookStove', null, -0.35, 3.72, 'S'], ['mugRow', 'two', -0.42, 4.035, 'S', { z: 0.62 }], ['dropLeaf', 'oak', 0.02, 2.0, 'W'], ['kitchenChair', 'green', -0.55, 2.0, 'E'], ['oilLamp', 'red', 0.0, 2.2, 'S', { z: 0.74, id: 'table lamp' }],
        ['boatRibs', 'ribs', 2.35, 0.75, 'S'], ['workBench', 'boat', 1.78, 3.68, 'S'], ['toolBoard', 'full', 2.55, 4.035, 'S'], ['barrelRope', 'oak', 2.92, 3.7, 'S'], ['stool', 'pine', 0.72, 3.7, 'S'], ['oilLamp', 'red', 2.4, 3.8, 'S', { z: 0.88, id: 'bench lamp' }],
        ['netFrame', 'green', -1.75, -1.6, 'S'], ['stool', 'pine', -0.9, -2.15, 'S'], ['rockingChair', 'walnut', -2.5, -3.3, 'E'], ['parlourStove', 'iron', -2.92, -2.1, 'E'], ['doorMat', 'rope', 0, -3.65, 'S'],
        ['ap:shower', null, 2.77, -3.61, 'N'], ['ap:toilet', null, 1.85, -3.62, 'N'], ['ap:basin', null, 2.98, -2.4, 'W']] },
    upper: { rooms: [{ id: 'landing', rect: [-3.22, 3.22, 2.8, 4.035], floor: 'grey', wall: 'woodLap' }, { id: 'his bed', rect: [-3.22, 0.5, -4.035, 2.8], floor: 'grey', wall: 'pineLap' }, { id: 'the net loft', rect: [0.5, 3.22, -4.035, 2.8], floor: 'grey', wall: 'barn' }],
      parts: [{ axis: 'ew', at: 2.8, from: -2.28, to: 3.22, doors: [[-0.9, 1.0], [1.7, 1.2]] }, { axis: 'ns', at: 0.5, from: -4.035, to: 2.8 }], well: { dir: 'n', e0: -3.24, e1: -2.34, n0: 0.05, n1: 2.85, rails: ['s', 'e'], rail: 'wood' },
      items: [
        ['oars', 'red', 0, 4.035, 'S', { z: 0.0 }], ['netFloats', 'green', -2.3, 4.035, 'S', { z: -0.1 }], ['buoyString', 'blue', 2.35, 4.035, 'S', { z: 0.05 }],
        ['bedWoodSingle', 'grey', -2.1, -3.45, 'E'], ['nightTable', 'crate', -0.65, -3.75, 'S'], ['oilLamp', 'blue', -0.65, -3.75, 'S', { z: 0.6, id: 'bed lamp' }], ['chestDrawers', 'walnut', -2.92, -1.3, 'E'], ['blanketBox', 'pine', 0.18, -1.5, 'W'], ['rugHooked', 'boat', -1.4, -2.1, 'S'], ['armchair', 'rust', -0.35, 1.6, 'S'],
        ['trapStack', 'lath', 2.77, 2.42, 'S'], ['netFrame', 'twine', 2.35, -1.2, 'S'], ['barrelRope', 'oak', 2.9, 0.4, 'S'], ['fishCrates', 'grey', 2.75, -3.7, 'S'], ['trapHalf', 'lath', 1.2, -3.6, 'S']] } },
  lampsAt8: { ground: ['bench lamp', 'table lamp'], upper: [] }, festive: { ground: [['windowCandle', 'lit', -1.436, 3.9, 'S', { z: 0.98 }]], upper: [['garlandRail', 'fir', -2.31, 1.4, 'S', { z: 0.86 }]] } };
