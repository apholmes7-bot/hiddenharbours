'use strict';
/* THE HARBOUR GABLE. Dougie MacNeil and René Chiasson, two cannery hands. One wide room with everything in it, the bathroom boxed into its
   south-west corner, the stair up the east wall. Upstairs a room each, and you can tell which is whose. */
module.exports = { id: 'harbour_gable', name: 'the harbour gable', who: 'Dougie MacNeil and René Chiasson, cannery hands', only: ['a card table with a hand laid out', 'the dart board between the windows', 'René’s fiddle on its nail'],
  levels: {
    ground: { rooms: [{ id: 'the big room', rect: [-3.93, 3.93, -3.16, 3.16], floor: 'wide', wall: 'tealBoard' }, { id: 'bathroom', rect: [-3.93, -1.9, -3.16, -1.0], floor: 'slab', wall: 'whiteBoard' }],
      parts: [{ axis: 'ns', at: -1.9, from: -3.16, to: -1.0, doors: [[-1.85, 1.0]] }, { axis: 'ew', at: -1.0, from: -3.93, to: -1.9 }], stair: { dir: 'n', e0: 3.05, e1: 3.95, foot: -1.15, head: 1.7, open: 'w', riser: 'teal' },
      items: [
        ['ap:kitchenSink', null, -2.753, 2.85, 'S'], ['curtainsCafe', 'butter', -2.753, 3.16, 'S'], ['ap:cookStove', null, -1.75, 2.85, 'S'], ['ap:fridge', null, -0.95, 2.81, 'S'], ['curtainsCafe', 'butter', 0, 3.16, 'S'], ['tv:dartboard', null, 1.38, 3.16, 'S', { z: -0.02 }], ['calendar', 'boat', -1.22, 3.16, 'S', { z: 0.42 }], ['coatHooks', 'oilskins', 3.4, 3.16, 'S'],
        ['trestle', 'bare', -2.55, 0.8, 'S'], ['bench', 'grey', -2.55, 1.4, 'S'], ['bench', 'grey', -2.55, 0.2, 'S'], ['mugRow', 'two', -1.75, 3.16, 'S', { z: 0.62 }],
        ['cardTable', 'baize', 0.9, 0.55, 'S'], ['kitchenChair', 'oak', 0.9, 1.22, 'S'], ['kitchenChair', 'red', 0.22, 0.55, 'E'], ['stool', 'pine', 1.55, 0.55, 'S'], ['stool', 'pine', 0.9, -0.12, 'S'], ['hangingLamp', 'green', 0.9, 0.55, 'S', { z: 0.72, id: 'card table lamp' }],
        ['sofaMended', 'green', 2.0, -2.55, 'N'], ['parlourStove', 'iron', 2.7, 1.75, 'W'], ['bootTray', 'two', -1.15, -2.93, 'S'], ['fishCrates', 'grey', 2.62, 2.85, 'S'], ['doorMat', 'rope', 0, -2.8, 'S'],
        ['ap:shower', null, -3.45, -2.68, 'N'], ['ap:toilet', null, -2.6, -2.78, 'N'], ['ap:basin', null, -3.68, -1.65, 'E']] },
    upper: { rooms: [{ id: 'landing', rect: [-3.93, 3.93, 1.65, 3.16], floor: 'wide', wall: 'tealBoard' }, { id: 'Dougie’s room', rect: [-3.93, -0.45, -3.16, 1.65], floor: 'wide', wall: 'pineLap' }, { id: 'René’s room', rect: [-0.45, 3.93, -3.16, 1.65], floor: 'paintGrey', wall: 'sageBoard' }],
      parts: [{ axis: 'ew', at: 1.65, from: -3.93, to: 2.98, doors: [[-1.7, 1.0], [1.0, 1.0]] }, { axis: 'ns', at: -0.45, from: -3.16, to: 1.65 }], well: { dir: 'n', e0: 3.05, e1: 3.95, n0: -1.15, n1: 1.7, rails: ['s', 'w'] },
      items: [
        ['fiddle', 'amber', 1.0, 3.16, 'S', { z: -0.42 }], ['oars', 'blue', -1.6, 3.16, 'S', { z: -0.55 }], ['fishCrates', 'grey', -3.5, 2.86, 'S'],
        ['bunk', 'navy', -2.86, -2.7, 'S'], ['fishCrates', 'grey', -1.42, -2.85, 'S'], ['oilLamp', 'red', -1.42, -2.85, 'S', { z: 0.72, id: 'Dougie’s lamp' }], ['blanketBox', 'red', -3.65, -0.9, 'E'], ['clothesHorse', 'work', -0.95, -0.9, 'E'], ['bootTray', 'one', -3.4, 1.36, 'S'],
        ['bedIronSingle', 'grey', 1.0, -2.65, 'W'], ['nightTable', 'white', 2.4, -2.9, 'S'], ['oilLamp', 'blue', 2.4, -2.9, 'S', { z: 0.62, id: 'René’s lamp' }], ['chestDrawers', 'blue', 2.2, 1.34, 'S'], ['rugWoven', 'blue', 1.2, -1.1, 'S'], ['bookShelfLow', 'pine', -0.2, -1.0, 'E'], ['rockingChair', 'green', 3.4, -2.2, 'W']] } },
  lampsAt8: { ground: ['card table lamp'], upper: [] }, festive: { ground: [['stockings', 'one', -0.55, 3.15, 'S', { z: 0.5 }], ['windowCandle', 'lit', 0, 3.0, 'S', { z: 0.98 }]], upper: [] } };
