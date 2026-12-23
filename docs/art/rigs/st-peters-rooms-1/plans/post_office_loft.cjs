'use strict';
/* OVER THE POST OFFICE. The counter's room is drawn already (ShopLevel_postOffice_ground) with a ladder stair in its north-east corner; this is
   the back of the job: the sorting loft, a corner to eat dinner in and a washroom. The roof's line and the back windows are this kit's own. */
module.exports = { id: 'post_office_loft', name: 'over the post office', who: 'Rose, at her work', shop: true, home: false, only: ['parcels waiting for the packet', 'a table for one'],
  shell: { foot: [7, 8.5], door: [1.68, -4.25], storeyRise: 2.6, ceiling: 2.4, upperPlate: 1.4, upperPeak: 3.6, shape: 'gable', ridge: 'north-south', windows: [{ wall: 'n', e: -1.47, n: 4.25, storey: 'upper', z0: 0.6, z1: 1.6 }, { wall: 'n', e: 1.47, n: 4.25, storey: 'upper', z0: 0.6, z1: 1.6 }], assumed: 'the roof’s line and the back windows' },
  levels: { upper: { rooms: [{ id: 'landing', rect: [-3.3, 3.3, 2.75, 4.05], floor: 'grey', wall: 'blueBoard' }, { id: 'sorting loft', rect: [-0.6, 3.3, -4.05, 2.75], floor: 'grey', wall: 'pineLap' }, { id: 'dinner corner', rect: [-3.3, -0.6, -1.2, 2.75], floor: 'grey', wall: 'blueBoard' }, { id: 'washroom', rect: [-3.3, -0.6, -4.05, -1.2], floor: 'tile', wall: 'whiteBoard' }],
    parts: [{ axis: 'ew', at: 2.75, from: -3.3, to: 2.32, doors: [[-1.8, 1.0], [0.6, 1.1]] }, { axis: 'ns', at: -0.6, from: -4.05, to: 2.75, doors: [[-2.5, 1.25]] }, { axis: 'ew', at: -1.2, from: -3.3, to: -0.6 }], well: { dir: 'n', e0: 2.38, e1: 3.3, n0: 0.1, n1: 2.8, rails: ['s', 'w'], rail: 'blue' },
    items: [
      ['calendar', 'boat', 0, 4.05, 'S', { z: 0.75 }], ['wallMap', 'island', 0, 4.05, 'S', { z: -0.35 }], ['trestle', 'bare', 1.7, -1.0, 'S'], ['tableLamp', 'cream', 0.85, -0.9, 'S', { z: 0.76, id: 'sorting lamp' }], ['stool', 'red', 1.7, -1.75, 'S'], ['fishCrates', 'grey', 2.85, -3.7, 'S'], ['fishCrates', 'grey', 1.95, -3.7, 'S'], ['bookPress', 'green', -0.3, 1.9, 'E'], ['blanketBox', 'green', 0.75, -3.7, 'S'],
      ['dropLeaf', 'oak', -2.98, 0.8, 'E'], ['kitchenChair', 'cream', -2.4, 0.8, 'W'], ['ap:cookStove', null, -0.98, 0.9, 'W'], ['kitchenDresserLow', 'blue', -1.95, -0.86, 'N'], ['potPlant', 'bloom', -3.05, 2.5, 'S'],
      ['ap:toilet', null, -2.9, -3.3, 'E'], ['ap:kitchenSink', null, -1.9, -1.58, 'S']] } },
  lampsAt8: { upper: [] }, festive: { upper: [] } };
