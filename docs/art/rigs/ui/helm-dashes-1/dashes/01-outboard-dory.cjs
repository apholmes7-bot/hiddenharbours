'use strict';
const { P, M } = require('../lib/px.cjs'), { boards, rail, splinter, blob } = require('../lib/mat.cjs'), { load } = require('../lib/rigs.cjs');
const X = (y) => 74 - Math.round((y - 8) * 0.24);          // her tombstone transom: narrow, flaring up and out
module.exports = {
  no: 1, id: 'outboard_dory', name: 'Outboard dory', kind: 'stern', open: true, hulls: ['boat.dory_outboard'], tiller: 'dory_tiller', pivot: [192, 216],
  view: { files: ['doryIsoRig.js'], sym: 'DoryIso' },
  tells: 'bare weathered planks, a narrow tombstone transom, an oak cap worn pale; nothing else',
  facts: { panes: 0, spokes: 0, lever: 'tiller' },
  stern(c) { const W = M.PLANK, O = M.OAK;
    // the sides running in to the transom, plank over plank
    c.as('cheek', () => { c.poly([[6, 26], [110, 14], [110, 96], [34, 96]], W[2]); c.poly([[378, 26], [274, 14], [274, 96], [350, 96]], W[1]); for (let i = 0; i < 4; i++) { const y = 30 + i * 18; c.poly([[4 + i * 7, y], [X(y) + 34, y - 4], [X(y) + 34, y + 14], [10 + i * 7, y + 18]], W[2 + (i & 1)]); c.poly([[4 + i * 7, y], [X(y) + 34, y - 4], [X(y) + 34, y - 2], [4 + i * 7, y + 2]], W[4]); c.poly([[380 - i * 7, y], [350 - X(y), y - 4], [350 - X(y), y + 14], [374 - i * 7, y + 18]], W[1 + (i & 1)]); c.poly([[380 - i * 7, y], [350 - X(y), y - 4], [350 - X(y), y - 2], [380 - i * 7, y + 2]], W[3]); }
      c.poly([[0, 22], [84, 12], [84, 20], [2, 32]], O[4]); c.poly([[0, 22], [84, 12], [84, 14], [0, 24]], O[6]); c.poly([[384, 22], [300, 12], [300, 20], [382, 32]], O[3]); c.poly([[384, 22], [300, 12], [300, 14], [384, 24]], O[5]); });
    c.as('housing', () => {
      const poly = [[78, 12], [306, 12], [288, 96], [96, 96]]; c.poly(poly, W[3]);
      for (let k = 0; k < 4; k++) { const y = 14 + k * 21, a = 78 + Math.round((y - 12) * 0.215), w = 384 - 2 * a; boards(c, a, y, w, 21, W, { ph: 21, base: 3 + (k === 1 ? 1 : 0), seed: 11 + k, vary: 0, grain: 1.1 }); }
      // the oak cap, worn pale where a hand rests, notched for the clamp
      c.poly([[70, 6], [314, 6], [309, 17], [75, 17]], O[3]); c.poly([[70, 6], [314, 6], [313, 9], [71, 9]], O[5]); c.rect(77, 15, 230, 2, O[1]); c.rect(110, 6, 50, 3, O[6]); c.rect(170, 17, 44, 8, W[1]);
      // the clamp's pads bitten into the wood; two knees
      c.rect(172, 25, 40, 34, W[2]); c.rect(172, 25, 40, 2, W[0]); c.rect(174, 57, 36, 2, W[4]);
      for (const s of [0, 1]) { const m = (x) => (s ? 384 - x : x); c.poly([[m(84), 17], [m(114), 17], [m(98), 62], [m(95), 62]], O[s ? 1 : 2]); c.poly([[m(84), 17], [m(90), 17], [m(97), 60], [m(95), 62]], O[s ? 0 : 4]); }
      for (const x of [122, 146, 238, 262]) for (const y of [30, 72]) c.rect(x, y, 3, 3, W[1]);
    });
    c.as('cheek', () => { c.rect(92, 88, 200, 8, W[1]); c.rect(92, 88, 200, 2, W[0]); });
  },
  broken(c) { splinter(c, 226, 40, 56, 9, M.PLANK); c.rect(120, 6, 12, 9, M.PLANK[0]); c.rect(132, 9, 4, 6, M.OAK[1]); },
  trim(c, T) { c.poly([[92, 82], [292, 82], [291, 88], [93, 88]], T[1]); c.poly([[92, 82], [292, 82], [292, 84], [92, 84]], T[3]); },
  paints() { const r = load(['doryIsoRig.js'], 'DoryIso'), o = {}; for (const p of r.PAINTS) o[p.id] = p.paint; return o; },
  lists: { now: { pieces: [] }, full: { pieces: [{ kind: 'new:PortableTank', piece: 'portable_tank_bare', at: [4, 112] }] }, phone: { pieces: [] } }, drops: ['portable_tank_bare'],
  damage: 'a split plank and a bite out of the cap',
};
