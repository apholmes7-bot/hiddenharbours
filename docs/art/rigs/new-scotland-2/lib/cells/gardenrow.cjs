'use strict';
/* THE GARDEN'S CORNER: three houses between the hill garden and the tram's street, with the terraces' own row maker. The last one turns the corner with a round bay under a slate cone, so that whoever climbs beside the cars walks toward it. */
const T = require('./terraces.cjs');
const ROW = { seed: 71, note: 'three houses at the garden\'s corner, a round bay toward the tram', houses: [
  { w: 7.5, stone: 'harlG', fl: [.17, 3.2, 2.8, 2.3], ridge: 11.9, heads: 'frame', quoins: 1, trim: 'granL', skew: ['W'],
    rows: [[], [3.9, 6.1], [1.35, 3.9, 6.1], [1.35, { x: 5, k: 'pair' }]], look: { 2: { box: ['timR', 'white'] } }, door: { x: 1.35, paint: 'timM', head: 'porch', porch: 'trimW', lit: 1, step: [['milk', 'E']] },
    roof: { mat: 'slateP' }, chimneys: [{ x: .8, w: 1.2, mat: 'granW', pots: 3 }], dormers: [{ kind: 'shed', x: 3.8, w: 3, mat: 'trimW', lights: 3 }], pipe: { x: 7.2 }, life: [{ what: 'bench', x: 5, mat: 'timN' }] },
  { w: 8, stone: 'granW', fl: [1.0, 3.3, 2.9, 2.2], ridge: 12.8, pit: 1.25, rail: {}, heads: 'round', skew: ['W'], course: [2], eave: 'blocks',
    rows: [[5.6], [4.6, 6.6], [1.6, 4.6, { x: 6.6, cat: 'awnK' }], [1.6, 4.6, 6.6]], look: { 2: { head: 'flat' }, 3: { head: 'flat' }, 1: { curtain: 'rose' } }, door: { x: 1.6, paint: 'timN', fan: 'round', lit: 1, steps: 'cheeks', pots: 'yel' },
    gable: { x: 5.6, w: 4.4, top: 12.3, win: { w: .94 } }, roof: { mat: 'slateG' }, chimneys: [{ x: .9, w: 1.6, pots: 5 }], skylights: [{ x: 2.2, n: 1.5 }] },
  { w: 8.5, stone: 'granP', fl: [1.1, 3.35, 2.9, 2.3], ridge: 12.4, pit: 1.25, rail: {}, heads: 'key', skew: ['W', 'E'], quoins: 'E',
    rows: [[], [], [1.6, 3.5], [1.6, 3.5]], door: { x: 1.6, paint: 'timT', leaf: 'pair', w: 1.25, head: 'ped', lit: 1, lamp: 'E', stepW: 1.9 },
    bays: [{ x: 6.2, w: 3.7, d: .95, kind: 'stone', mat: 'granS', from: 0, to: 3, roof: 'spire', peak: 13.8, look: { 2: { ship: 'timR' } } }], roof: { mat: 'slateG', band: 'slateP' }, dormers: [{ kind: 'canted', x: 2.6, w: 1.2, mat: 'timT' }], chimneys: [{ x: .9, w: 1.5, pots: 4, turn: 1 }] }] };
module.exports = { list: () => ['n2_row_garden_a'], make: (n) => T.rowOf(n, ROW), ROW };
