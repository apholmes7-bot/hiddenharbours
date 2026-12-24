'use strict';
const { P, M } = require('../lib/px.cjs'), m = require('../lib/mat.cjs'), { S, lever, none } = require('../lib/dash.cjs'), { load } = require('../lib/rigs.cjs');
const K = P.CORK, F = M.MAHOG, PANES = [[-1.04, -0.50], [-0.34, 0.34], [0.50, 1.04]], CAP = { kind: 'Cap', piece: null, w: 16 };
const br = { piece: 'breakers_red', switches: ['anchor', 'deck', 'spot', 'bilge', 'wipe', 'nav', 'cabin', 'inst'] };
module.exports = {
  no: 4, id: 'cape', name: 'Cape boat', view: { files: ['capeIslanderIsoRig.js'], sym: 'CapeIslanderIso' }, interior: ['cape', {}], hulls: ['boat.cape_islander'], wheel: 'wheel_knob3',
  tells: 'a cork board in a dark wood frame, red breakers, a worn steel wheel with a wooden knob, the lever hard by it, a patch where something was taken out', panes: PANES,
  facts: { panes: 3, spokes: 3, spokesFrom: 'the older dash', lever: 'right' }, damage: 'cork torn away, the bottom rail split',
  side(c, x, w) { const W = M.CREAMH; c.rect(x, 0, w, 8, W[3]); c.as('cheek', () => { for (let i = 0; i < 4; i++) { const u = x + i * 16; c.rect(u, 8, 16, 136, W[3]); c.rect(u, 8, 2, 136, W[1]); c.rect(u + 2, 8, 2, 136, W[4]); } c.rect(x, 8, w, 4, W[0]); c.rect(x, 116, w, 28, F[2]); c.rect(x, 116, w, 3, F[4]); c.rect(x, 119, w, 2, F[1]); }); },
  panel(c) {
    const posts = m.postsOf(PANES, 0, 540, { min: 30, end: 40, lean: 12 }); m.sill(c, 0, 1280, M.CREAMH, 3, posts, { pr: F, pb: 3, gasket: P.RUBBER });
    c.as('cheek', () => { // to port a shelf with a mug and a tide book; to starboard the locker's door
      c.rect(0, 58, 60, 7, F[3]); c.rect(0, 58, 60, 2, F[5]); c.rect(0, 65, 60, 2, F[1]); m.mug(c, 18, 43, P.TANK); c.rect(40, 40, 10, 18, M.NAVY[2]); c.rect(40, 40, 3, 18, M.NAVY[4]); c.rect(1218, 12, 62, 104, F[3]); m.door(c, 1224, 16, 56, 98, F, 3, { m: 9, pull: 'l' }); });
    // the frame: a stout rail and stiles, mitred, worn bright where hands go
    const x0 = 62, x1 = 1216, w = x1 - x0; c.rect(x0, 8, w, 136, F[2]);
    m.boards(c, x0, 8, w, 16, F, { ph: 16, base: 3, seed: 31, vary: 0, grain: 1.3 }); m.boards(c, x0, 128, w, 16, F, { ph: 16, base: 3, seed: 33, vary: 0, grain: 1.3 });
    m.boards(c, x0, 8, 18, 136, F, { v: 1, ph: 18, base: 3, seed: 35, vary: 0 }); m.boards(c, x1 - 18, 8, 18, 136, F, { v: 1, ph: 18, base: 2, seed: 36, vary: 0 });
    for (const [a, b] of [[420, 96], [700, 60], [930, 70]]) { c.rect(a, 130, b, 3, F[5]); c.rect(a + 12, 133, b - 24, 2, F[4]); }
    // the cork: sheets butted together, sun-faded round the gauges, darker where damp got in
    const a = x0 + 18, b = x1 - 18; c.rect(a, 24, b - a, 104, K[3]); c.rect(a, 24, b - a, 4, K[1]); c.rect(a, 28, 3, 100, K[1]); c.rect(a, 125, b - a, 3, K[4]);
    const r = require('../lib/px.cjs').lcg(404); for (let x = a + 3, i = 0; x < b; x += 164, i++) { c.clip(x, 28, Math.min(164, b - x), 97, () => { c.rect(x, 28, 164, 97, K[i % 3 === 1 ? 2 : 3]); for (let k = 0; k < 11; k++) m.blob(c, x + Math.floor(r() * 150), 30 + Math.floor(r() * 88), 7 + Math.floor(r() * 9), 4 + Math.floor(r() * 2) * 2, K[(i % 3 === 1 ? 2 : 3) + (r() < 0.5 ? 1 : -1)], k * 77 + i); }); c.rect(x + 162, 28, 2, 97, K[1]); }
    m.blob(c, 1040, 100, 90, 25, K[1], 12); m.blob(c, 1050, 106, 66, 19, K[0], 13);
    // the patch: newer ply over an old hole; a brass plate rubbed blank
    c.rect(706, 32, 48, 26, M.PLANK[4]); c.rect(706, 32, 48, 2, M.PLANK[6]); c.rect(706, 56, 48, 2, M.PLANK[1]); for (const [x, y] of [[711, 36], [746, 36], [711, 50], [746, 50]]) c.rect(x, y, 3, 3, M.PLANK[1]);
    c.rrect(598, 11, 84, 11, 5, P.BRASS[1]); c.rrect(598, 11, 82, 9, 4, P.BRASS[3]); c.rect(606, 12, 60, 2, P.BRASS[4]);
  },
  lamps: [{ x: 528, y: 12, k: 'hood', ramp: P.BRASS, rx: 250, ry: 122 }, { x: 776, y: 12, k: 'hood', ramp: P.BRASS, rx: 200, ry: 118 }],
  broken(c) { m.torn(c, 520, 36, 44, 20, 14, K[5], K[0]); m.splinter(c, 640, 134, 88, 3, F); m.crack(c, 1190, 40, 1170, 120, 7, K[0], K[5]); },
  trim(c, T) { c.rect(82, 20, 1114, 3, T[2]); c.rect(82, 20, 1114, 1, T[3]); c.rect(1230, 60, 44, 8, T[1]); },
  paints() { const r = load(['capeIslanderIsoRig.js'], 'CapeIslanderIso'), o = {}; for (const id of r.schemeIds) o[id] = r.palette(id).ramps.hull; return o; },
  plate(c, w, t) { if (t === 'seat') { c.rrect(3, 22, w - 6, 104, 4, F[1]); c.rrect(3, 22, w - 8, 102, 4, F[4]); c.rrect(6, 25, w - 13, 97, 3, F[3]); c.rect(9, 28, w - 19, 91, F[2]); m.screw(c, 11, 30, P.BRASS.concat(P.BRASS[4])); m.screw(c, w - 13, 30, P.BRASS.concat(P.BRASS[4])); m.screw(c, 11, 116, P.BRASS.concat(P.BRASS[4])); m.screw(c, w - 13, 116, P.BRASS.concat(P.BRASS[4])); }
    else { m.boards(c, 5, 30, w - 10, 88, M.PLANK, { ph: 22, base: 3, seed: w, vary: 1 }); c.rect(5, 30, 2, 88, M.PLANK[5]); c.rect(w - 7, 30, 2, 88, M.PLANK[1]); for (const x of [12, w - 15]) for (const y of [36, 108]) { c.rect(x, y, 4, 4, M.PLANK[0]); c.rect(x, y + 3, 4, 1, M.PLANK[5]); } c.disc(w >> 1, 74, 9, M.PLANK, { bowl: true, lo: 0, hi: 0.5 }); } },
  plateBroken(c, w) { m.splinter(c, 10, 70, w - 24, w, M.PLANK); },
  cap(c, d) { c.rect(0, 0, 16, 144, F[2]); c.rect(d < 0 ? 0 : 12, 0, 4, 144, F[d < 0 ? 4 : 1]); c.rect(d < 0 ? 13 : 0, 0, 3, 144, F[d < 0 ? 1 : 4]); },
  wheel: 'wheel_knob3',
  lists: {
    now: { left: [CAP, S.sound(), S.fuel({ seat: 1 }), S.tach({ seat: 1 }), S.comp({ seat: 1 })], right: [lever(), S.radar(), none(S.plot()), S.sw(br), CAP] },
    full: { left: [CAP, S.sound(), S.fuel({ seat: 1 }), S.tach({ seat: 1 }), S.comp({ seat: 1 })], right: [lever(), S.haul({ seat: 1 }), S.loran(), S.sw(br), CAP] },
    phone: { left: [S.sound(), S.tach({ seat: 1 }), S.comp({ seat: 1 })], right: [lever(), S.radar(), S.keys({ switches: ['anchor', 'deck', 'spot', 'bilge'] })] },
  }, drops: ['loran_bare', 'fuel_bare', 'hauler_bare'],
};
