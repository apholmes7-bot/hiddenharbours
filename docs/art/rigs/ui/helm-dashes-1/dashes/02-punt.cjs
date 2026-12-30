'use strict';
const { P, M } = require('../lib/px.cjs'), { boards, splinter, screw } = require('../lib/mat.cjs'), { load } = require('../lib/rigs.cjs');
function stern(c, up) { const W = up ? M.VARN : M.OILED, O = up ? M.VARN : M.OAK, wall = up ? M.GEL : M.CREAMH, b = up ? 4 : 3;
  c.as('cheek', () => { // painted sides, one broad strake each, a rubbing piece
    c.poly([[0, 10], [40, 14], [40, 96], [0, 96]], wall[b - 1]); c.poly([[0, 10], [40, 14], [40, 18], [0, 14]], wall[b + 1]); c.poly([[384, 10], [344, 14], [344, 96], [384, 96]], wall[b - 2]); c.poly([[384, 10], [344, 14], [344, 18], [384, 14]], wall[b]); for (const y of [44, 72]) { c.rect(0, y, 40, 2, wall[b - 2]); c.rect(344, y, 40, 2, wall[b - 3]); }
    c.poly([[0, 2], [44, 6], [44, 14], [0, 11]], O[4]); c.poly([[0, 2], [44, 6], [44, 8], [0, 4]], O[6]); c.poly([[384, 2], [340, 6], [340, 14], [384, 11]], O[3]); c.poly([[384, 2], [340, 6], [340, 8], [384, 4]], O[5]); });
  c.as('housing', () => { c.rect(40, 12, 304, 84, wall[b]); c.rect(40, 12, 304, 3, wall[b - 2]); c.rect(40, 84, 304, 12, wall[b - 1]);
    // the wide square transom: its cap in one length, a motor board of its own
    c.rect(34, 4, 316, 13, O[3]); c.rect(34, 4, 316, 3, O[5]); c.rect(34, 15, 316, 2, O[1]);
    boards(c, 138, 17, 108, 62, W, { ph: 15, base: 3, seed: 5, vary: up ? 0 : 1, grain: 1.4 }); c.rect(138, 77, 108, 3, W[1]); c.rect(136, 17, 2, 62, W[5]); c.rect(246, 17, 2, 62, W[1]);
    for (const x of [146, 236]) for (const y of [24, 70]) screw(c, x, y, up ? P.BRASS.concat(P.BRASS[4]) : P.STEEL);
    // quarter knees, square and stout
    for (const s of [0, 1]) { const m = (x, w) => (s ? 384 - x - w : x); c.rect(m(40, 34), 17, 34, 16, O[s ? 2 : 3]); c.rect(m(40, 18), 33, 18, 22, O[s ? 2 : 3]); c.rect(m(40, 34), 17, 34, 2, O[4]); c.rect(m(40, 18), 53, 18, 2, O[1]); }
    // the stern bench, front edge toward the skipper
    boards(c, 40, 86, 304, 10, up ? M.VARN : M.OILED, { ph: 10, base: 4, seed: 8, vary: 0 });
    if (up) { c.rect(84, 26, 38, 6, P.CHR[2]); c.rect(84, 26, 38, 2, P.CHR[4]); c.rect(84, 32, 5, 8, P.CHR[2]); c.rect(117, 32, 5, 8, P.CHR[1]); c.rrect(266, 28, 40, 26, 4, M.OILED[1]); c.rrect(266, 28, 38, 24, 4, M.VARN[3]); c.rect(270, 30, 30, 2, M.VARN[5]); }
    else { c.rect(270, 34, 44, 20, M.PLANK[4]); c.rect(270, 34, 44, 2, M.PLANK[6]); c.rect(270, 52, 44, 2, M.PLANK[1]); for (const [x, y] of [[274, 38], [307, 38], [274, 47], [307, 47]]) c.rect(x, y, 3, 3, M.PLANK[1]); }
  });
}
module.exports = {
  no: 2, id: 'punt', name: 'Punt', kind: 'stern', open: true, hulls: ['boat.punt', 'boat.punt_upgraded'], tiller: 'punt_tiller', pivot: [192, 218],
  view: { files: ['puntIsoRig.js'], sym: 'PuntIso' }, tells: 'a wide square painted transom with its own motor board, square knees and a bench; the upgraded one varnished, with a chrome handle',
  facts: { panes: 0, spokes: 0, lever: 'tiller' }, stern(c) { stern(c, false); },
  broken(c) { splinter(c, 148, 48, 88, 4, M.OILED); c.rect(300, 60, 30, 14, M.CREAMH[1]); c.rect(303, 62, 24, 10, M.OILED[1]); },
  trim(c, T) { for (const [x, w] of [[40, 96], [248, 96]]) { c.rect(x, 60, w, 10, T[2]); c.rect(x, 60, w, 2, T[3]); c.rect(x, 68, w, 2, T[1]); } },
  paints() { const r = load(['puntIsoRig.js'], 'PuntIso'), o = {}; for (const id of r.schemeIds) o[id] = r.palette(id).ramps.trim; return o; },
  lists: { now: { pieces: [] }, full: { pieces: [{ kind: 'new:PortableTank', piece: 'portable_tank_bare', at: [4, 112] }] }, phone: { pieces: [] } }, drops: ['portable_tank_bare'], damage: 'the motor board split, paint knocked off a quarter',
  second: { id: 'punt_upgraded', no: 2.5, name: 'Punt, upgraded', hulls: ['boat.punt_upgraded'], stern(c) { stern(c, true); }, tells: 'the same transom, varnished and trued, a chrome handle and a cleat pad' },
};
