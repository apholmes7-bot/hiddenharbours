'use strict';
const { P, M } = require('../lib/px.cjs'), m = require('../lib/mat.cjs'), { S, lever, gap, none } = require('../lib/dash.cjs'), { load } = require('../lib/rigs.cjs');
const RIG = ['lobsterBoatVariantsIsoRig.js', 'LobsterBoatVariantsIso'], G = M.GEL;
// the console's ends in each of her three lengths
const LEN = { short: [146, 1220], middle: [44, 1236], long: [0, 1280] };
const SHAPES = { northumberland: 'a', fundy: 'b', newfoundland: 'c' };       // the rig's three house shapes
const list = (sz) => ({
  now: { left: [S.sw(sw), S.tach(D), S.sound()].concat(sz === 'short' ? [] : [S.radar()]), right: [S.comp(D), S.plot(), S.fuel(D), lever()] },
  full: sz === 'short' ? { left: [S.sw(sw), S.tach(D), S.sound()], right: [S.comp(D), S.plot(), S.haul({ seat: 1 }), lever()] } : { left: [S.sw(sw), S.tach(D), S.sound(), S.radar()], right: [S.comp(D), S.plot(), S.haul({ seat: 1 }), lever()] },
  phone: { left: [S.keys({ switches: ['anchor', 'nav', 'deck', 'bilge'] }), S.tach(D), S.sound()], right: [S.comp(D), S.plot(), lever()] },
});
const D = { seat: 1 }, sw = { switches: ['anchor', 'spot', 'nav', 'inst', 'deck', 'cabin', 'bilge', 'horn'] };
const cap = (l) => { for (const k of ['now', 'full']) { l[k].left.unshift({ kind: 'Cap', piece: null, w: 16 }); l[k].right.push({ kind: 'Cap', piece: null, w: 16 }); } return l; };
function variants() {
  const L = load([RIG[0]], RIG[1]), out = [], len = { inshore: 'short', standard: 'middle', offshore: 'long' };
  const canon = load(['lobsterBoatIsoRig.js'], 'LobsterBoatIso').HOUSE; let pn = null; const find = (o, d) => { if (!o || typeof o !== 'object' || d > 5 || pn) return; if (Array.isArray(o.panes)) { pn = o.panes; return; } for (const k of Object.keys(o)) find(o[k], d + 1); }; find(load(['lobsterBoatIsoRig.js'], 'LobsterBoatIso').geometry ? load(['lobsterBoatIsoRig.js'], 'LobsterBoatIso').geometry() : canon, 0); if (!pn) find(canon, 0); if (!pn) pn = [[-0.98, -0.48], [-0.32, 0.32], [0.48, 0.98]];
  out.push({ id: 'first_boat', hulls: ['boat.lobster_boat'], len: 'middle', panes: pn.length, front: pn, shape: 'a', sillKey: 'middle_first', lists: cap(list('middle')) });
  for (const z of L.SIZES) for (const r of L.REGIONS) { const w = L.windowPlan(L.resolve({ size: z.id, region: r.id })).front.panes; out.push({ id: z.id + '_' + SHAPES[r.id], hulls: L.STYLES.map((y) => 'boat.lobster_' + z.id + '_' + y.id + '_' + r.id), len: len[z.id], panes: w.length, front: w, shape: SHAPES[r.id], sillKey: len[z.id] + '_' + SHAPES[r.id] + w.length, lists: cap(list(len[z.id])) }); }
  return out;
}
module.exports = {
  no: 3, id: 'lobster', name: 'Lobster boats', view: { files: [RIG[0]], sym: RIG[1] }, interior: ['lobster', {}],
  hulls: null, wheel: 'wheel_steel3', tells: 'a moulded white console with the gauges sunk in dark squares, dark rockers, a stainless wheel, a plotter',
  facts: { panes: '2 or 3, by hull', spokes: 3, spokesFrom: 'the older dash', lever: 'right' }, variants: variants(), damage: 'the shell cracked by the wheel, the cove band lifted',
  side(c, x, w) { const W = M.CREAMH; c.as('cheek', () => { c.rect(x, 8, w, 136, W[3]); c.rect(x, 8, w, 3, W[1]); c.rect(x, 92, w, 4, W[5]); c.rect(x, 96, w, 2, W[1]); c.rect(x, 98, w, 46, M.DECKG[3]); c.rect(x, 98, w, 4, M.DECKG[1]); c.rect(x + 31, 11, 2, 81, W[2]); c.rect(x + 33, 11, 2, 81, W[4]); }); c.rect(x, 0, w, 8, G[4]); },
  sill(c, v) { // each house shape stands its glass on its own sill: a thin stainless frame, a heavy square one, a tall rounded one
    const s = v.len === 'short' ? 560 : v.len === 'middle' ? 520 : 540, sh = v.shape, posts = m.postsOf(v.front, 0, s, { min: sh === 'b' ? 44 : sh === 'c' ? 34 : 22, end: sh === 'b' ? 46 : 30, lean: sh === 'a' ? 4 : 0 });
    m.sill(c, 0, 1280, sh === 'b' ? M.CREAMH : G, 4, posts, { pr: sh === 'b' ? M.CREAMH : G, pb: sh === 'c' ? 4 : 5 }); if (sh === 'c') for (const [x, w] of posts) { c.rect(x + 6, 0, w - 12, 5, G[2]); c.rect(x + 6, 0, 2, 5, G[1]); } if (sh === 'a') for (const [x, w] of posts) c.rect(x + 5, 0, 2, 5, P.CHR[3]); },
  panel(c, v) { const [a, b] = LEN[v.len], w = b - a, full = v.len === 'long';
    this.sill(c, v);
    if (!full) { c.as('cheek', () => { // the house side beyond her: an oilskin hook and a coil, a locker top to starboard
      if (a > 100) { c.rect(26, 26, 84, 5, M.JOIN[3]); c.rect(26, 26, 84, 1, M.JOIN[5]); for (const x of [40, 72, 100]) { c.rect(x, 31, 3, 6, P.BRASS[3]); } c.poly([[30, 37], [56, 37], [62, 92], [24, 92]], M.OCHRE[4]); c.poly([[30, 37], [38, 37], [34, 92], [24, 92]], M.OCHRE[5]); c.poly([[50, 37], [56, 37], [62, 92], [54, 92]], M.OCHRE[2]); c.poly([[64, 37], [82, 37], [86, 78], [62, 78]], M.OCHRE[3]); } }); }
    c.as('none', () => { m.moulded(c, a - (full ? 12 : 0), 8, w + (full ? 24 : 0), 142, full ? 2 : 14, G, { base: 4, foot: 0 });
      // the brow: a soft step over the gauges, the cove band under it, the fall of the face, a grab rail along the foot
      c.rect(a + 10, 18, w - 20, 2, G[2]); c.rect(a + 10, 20, w - 20, 2, G[3]); c.rect(a + 4, 126, w - 8, 18, G[3]); c.rect(a + 4, 126, w - 8, 2, G[2]); m.rail(c, a + 26, 137, b - 26, 137, 5); for (const x of [a + 40, 500, 780, b - 40]) { c.rect(x - 4, 132, 9, 10, P.CHR[2]); c.rect(x - 4, 132, 9, 3, P.CHR[4]); } });
    if (v.len === 'long') { c.as('cheek', () => { c.rect(0, 22, 40, 104, M.BLACKG[2]); c.rect(0, 22, 40, 3, M.BLACKG[0]); c.rect(37, 22, 3, 104, G[5]); for (let y = 34; y < 120; y += 12) { c.rect(8, y, 22, 3, M.BLACKG[0]); c.rect(8, y + 3, 22, 2, M.BLACKG[4]); } c.rect(1240, 22, 40, 104, G[3]); c.rect(1240, 22, 3, 104, G[1]); c.rrect(1250, 40, 22, 60, 4, G[1]); c.rrect(1252, 42, 20, 58, 4, G[2]); }); }
  },
  lamps(v) { return [{ x: 530, y: 10, k: 'strip', w: 34, ramp: P.CHR, rx: 250, ry: 126 }, { x: 750, y: 10, k: 'strip', w: 34, ramp: P.CHR, rx: 250, ry: 126 }]; },
  broken(c, v) { m.crack(c, 500, 24, 596, 40, 6, G[0], G[6]); m.crack(c, 784, 124, 700, 110, 3, G[0], G[6]); m.torn(c, 738, 30, 22, 14, 5, G[1]); },
  trim(c, T, v) { const [a, b] = LEN[v.len]; c.rect(a + 12, 13, b - a - 26, 3, T[2]); c.rect(a + 12, 13, b - a - 26, 1, T[3]); c.rect(a + 30, 128, b - a - 60, 2, T[1]); },
  paints() { const L = load([RIG[0]], RIG[1]), o = {}; for (const p of L.PAINTS) o[p.id] = L.paintRamps(p.id).stripe; return o; },
  plate(c, w, t) { if (t === 'seat') { m.well(c, 3, 21, w - 6, 104, 10, M.BLACKG, 1); c.rect(12, 23, w - 24, 2, M.BLACKG[0]); m.screw(c, 11, 29); m.screw(c, w - 12, 29); m.screw(c, 11, 117); m.screw(c, w - 12, 117); } else { m.plate(c, 6, 24, w - 12, 98, 9, G, 4, { edge: 3 }); m.screw(c, 15, 33); m.screw(c, w - 16, 33); m.screw(c, 15, 113); m.screw(c, w - 16, 113); } },
  plateBroken(c, w) { m.crack(c, 14, 50, w - 14, 88, 2, G[0], G[6]); },
  cap(c, d) { c.rect(0, 8, 16, 136, M.CREAMH[4]); c.rect(d < 0 ? 12 : 0, 8, 4, 136, M.CREAMH[2]); c.rect(d < 0 ? 0 : 13, 8, 3, 136, M.CREAMH[5]); c.rect(0, 0, 16, 8, G[3]); c.rect(0, 0, 16, 2, G[5]); },
  drops: ['fuel_bare', 'radar_bare', 'hauler_bare'],
};
