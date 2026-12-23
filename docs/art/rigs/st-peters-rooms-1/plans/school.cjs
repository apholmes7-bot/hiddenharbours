'use strict';
/* THE SCHOOL. One schoolroom facing the blackboard on the north wall, and a cloak lobby by the door with the closet at its end. */
module.exports = { id: 'school', name: 'the school', who: 'Eileen Doiron and four pupils', sash: 'six', home: false, only: ['the blackboard between two windows', 'double desks in two rows', 'globe, map and rolled maps'],
  levels: { ground: { rooms: [{ id: 'schoolroom', rect: [-2.98, 2.98, -2.1, 3.615], floor: 'pale', wall: 'mint', dado: 'sageBoard' }, { id: 'cloak lobby', rect: [-1.35, 2.98, -3.615, -2.1], floor: 'flag', wall: 'mint', dado: 'sageBoard' }, { id: 'closet', rect: [-2.98, -1.35, -3.615, -2.1], floor: 'tile', wall: 'whiteBoard' }],
    parts: [{ axis: 'ew', at: -2.1, from: -2.98, to: 2.98, doors: [[0, 1.2]] }, { axis: 'ns', at: -1.35, from: -3.615, to: -2.1, doors: [[-2.95, 1.25]] }],
    items: [
      ['blackboard', 'sums', 0, 3.615, 'S'], ['teacherDesk', 'oak', 0, 2.05, 'S'], ['kitchenChair', 'oak', 0, 2.78, 'S'], ['globe', 'blue', 1.1, 2.2, 'S'], ['bookPress', 'green', -2.42, 3.42, 'S'], ['bookPress', 'green', 2.42, 3.42, 'S'], ['mapRack', 'oak', 1.66, 2.25, 'S'],
      ['pupilDesk', 'oak', -1.25, 0.14, 'S'], ['pupilDesk', 'two', 1.25, 0.14, 'S'], ['pupilDesk', 'two', -1.25, -1.22, 'S'], ['pupilDesk', 'oak', 1.25, -1.22, 'S'], ['parlourStove', 'iron', 2.66, 1.95, 'W'], ['tv:woodBox', null, 2.6, 2.72, 'W'], ['potPlant', 'bloom', -2.74, -1.78, 'S'],
      ['bootTray', 'small', 1.35, -2.4, 'S'], ['bootTray', 'small', 2.4, -2.4, 'S'], ['bench', 'pine', 1.9, -3.4, 'N'], ['doorMat', 'rope', 0, -3.2, 'S'],
      ['ap:toilet', null, -2.6, -3.1, 'E'], ['ap:basin', null, -2.15, -2.4, 'S']] } },
  lampsAt8: { ground: [] }, festive: { ground: [['festiveTree', 'dressed', -2.5, 1.9, 'S'], ['bunting', 'flags', 0, 3.61, 'S', { z: 0 }]] } };
