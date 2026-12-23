'use strict';
const { P, M } = require('../lib/px.cjs'), m = require('../lib/mat.cjs'), O = require('../lib/open.cjs'), { S, lever, drive, none } = require('../lib/dash.cjs'), { load } = require('../lib/rigs.cjs');
const CAP = { kind: 'Cap', piece: null, w: 16 }, wrap = (l, r) => ({ left: [CAP].concat(l), right: r.concat([CAP]) });
const pal = (f, s, k) => () => { const r = load([f], s), o = {}; for (const id of r.schemeIds) o[id] = r.palette(id).ramps[k]; return o; };
const small = { switches: ['anchor', 'nav', 'bilge', 'horn'] }, sk = { switches: ['anchor', 'nav', 'bilge', 'horn'] };

const consoleSkiff = {
  no: 5, id: 'console_skiff', name: 'Console skiff', open: true, hulls: ['boat.console_skiff'], view: { files: ['consoleIsoRig.js'], sym: 'ConsoleIso', crop: [86, 70, 72, 48] }, wheel: 'wheel_bare',
  tells: 'a plain white box standing on bare boards in the open, a stripe across it, a low screen, one lever on its side', facts: { panes: 1, spokes: 8, lever: 'right' }, damage: 'the box holed and its screen cracked',
  side(c, x, w) { O.hullside(c, x, w, { y: 84, rail: M.OAK, liner: M.GEL, b: 3, rib: 1, sole: M.OILED, soleY: 118 }); },
  panel(c) { O.leg(c, 236, 9, 0, 130, P.GRAPH); O.leg(c, 1092, 9, 0, 130, P.GRAPH); O.box(c, 266, 1056, M.GEL, { y: 9, r: 16, shade: M.OILED });
    c.rect(300, 0, 722, 9, M.GLASS[2]); c.rect(300, 0, 722, 2, M.GLASS[3]); c.as('post', () => { for (const x of [296, 1016]) { c.rect(x, 0, 10, 12, P.CHR[2]); c.rect(x, 0, 3, 12, P.CHR[4]); } }); c.rect(296, 9, 730, 3, P.CHR[2]);
    c.rect(270, 124, 782, 2, M.GEL[2]); m.rail(c, 276, 40, 276, 112, 6); c.rect(272, 36, 9, 8, P.CHR[2]); c.rect(272, 108, 9, 8, P.CHR[2]); },
  lamps: [{ x: 528, y: 14, k: 'hood', ramp: P.GRAPH, rx: 190, ry: 116 }, { x: 760, y: 14, k: 'hood', ramp: P.GRAPH, rx: 190, ry: 116 }],
  broken(c) { m.torn(c, 524, 40, 30, 18, 4, M.GEL[1]); m.crack(c, 960, 126, 1048, 134, 3, M.GEL[0], M.GEL[6]); m.crack(c, 860, 1, 900, 8, 3, M.GLASS[0], M.GLASS[4]); },
  trim(c, T) { c.rect(269, 114, 784, 9, T[2]); c.rect(269, 114, 784, 2, T[3]); c.rect(269, 121, 784, 2, T[1]); }, paints: pal('consoleIsoRig.js', 'ConsoleIso', 'trim'),
  plate(c, w, t) { if (t === 'seat') return; m.plate(c, 8, 30, w - 16, 78, 6, M.GEL, 3, { edge: 2 }); for (const x of [16, w - 17]) for (const y of [38, 99]) m.screw(c, x, y); },
  cap(c, d) { O.hullside(c, 0, 16, { y: 84, rail: M.OAK, liner: M.GEL, b: 3, sole: M.OILED, soleY: 118 }); },
  lists: { now: wrap([S.sw(sk), S.tach()], [S.compw(), S.fuel(), drive('lever_side', 72)]), full: wrap([S.sw(sk), S.tach()], [S.compw(), S.fuel(), drive('lever_side', 72)]), phone: { left: [S.keys({ switches: sk.switches }), S.tach()], right: [S.compw(), S.fuel(), drive('lever_side', 72)] } }, drops: ['tach_bare', 'fuel_bare'],
  note: 'no sounder place: an owned sounder would need one, see the intake',
};

const G = M.GREYG;
const sportLists = (tw) => { const ta = tw ? S.tach2() : S.tach(), lv = tw ? drive('twin_levers_bare', 120) : lever(); return { now: wrap([S.sw(small), S.fuel(), ta], [S.sound(), S.compw(), lv]), full: wrap([S.sw(small), S.fuel(), ta], [S.sound(), S.compw(), S.temp(), lv]), phone: { left: [S.keys({ switches: small.switches }), ta], right: [S.sound(), S.compw(), lv] } }; };
const sport = {
  no: 6, id: 'sport_skiff', name: 'Sport skiff', open: true, view: { files: ['sportSkiffIsoRig.js'], sym: 'SportSkiffIso', crop: [86, 70, 72, 48] }, wheel: 'wheel_sport3',
  tells: 'one smooth grey face, leaning in at the shoulders, chrome legs at each side, a drilled chrome wheel; two levers on the twin', facts: { panes: 1, spokes: 3, spokesFrom: 'the older dash', lever: 'right' }, damage: 'a long crack from the wheel to the shoulder',
  variants: [{ id: 'single', hulls: ['boat.sport_skiff'], panes: 1, lists: sportLists(false) }, { id: 'twin', hulls: ['boat.sport_skiff_twin'], panes: 1, lists: sportLists(true) }],
  side(c, x, w) { O.hullside(c, x, w, { y: 96, rail: M.GEL, rb: 4, liner: M.GEL, b: 4, sole: M.DECKG, soleY: 130 }); },
  panel(c) { m.cushion(c, 20, 74, 92, 24, M.TEAL, 1); m.cushion(c, 1176, 74, 92, 24, M.TEAL, 1); c.as('cheek', () => { m.cushion(c, 20, 74, 92, 24, M.TEAL, 1); m.cushion(c, 1176, 74, 92, 24, M.TEAL, 1); }); O.leg(c, 146, 10, 0, 140); O.leg(c, 1124, 10, 0, 140); O.box(c, 166, 1146, G, { y: 8, slope: 26, b: 4, shade: M.DECKG });
    c.rect(218, 0, 846, 8, M.GLASS[3]); c.rect(218, 0, 846, 2, M.GLASS[4]); c.rect(210, 7, 862, 3, P.CHR[4]);
    // one soft crease under the gauges and the fall of the face below it
    c.poly([[176, 126], [1136, 126], [1142, 144], [170, 144]], G[3]); c.poly([[176, 126], [1136, 126], [1137, 129], [175, 129]], G[5]); c.rect(500, 14, 3, 112, G[3]); c.rect(503, 14, 2, 112, G[6]); c.rect(778, 14, 3, 112, G[3]); c.rect(781, 14, 2, 112, G[6]); },
  lamps: [{ x: 530, y: 13, k: 'strip', w: 36, ramp: P.CHR, rx: 220, ry: 120 }, { x: 752, y: 13, k: 'strip', w: 36, ramp: P.CHR, rx: 220, ry: 120 }],
  broken(c) { m.crack(c, 506, 30, 590, 44, 8, G[0], G[6]); m.torn(c, 742, 34, 26, 14, 3, G[1]); },
  trim(c, T) { c.rect(198, 20, 302, 4, T[2]); c.rect(198, 20, 302, 1, T[3]); c.rect(784, 20, 330, 4, T[2]); c.rect(784, 20, 330, 1, T[3]); }, paints: () => { const r = load(['sportSkiffIsoRig.js'], 'SportSkiffIso'), o = {}; for (const p of r.PAINTS) o[p.id] = p.trim; return o; },
  plate(c, w, t) { if (t === 'seat') return; m.moulded(c, 8, 30, w - 16, 84, 18, G, { base: 5, foot: 0 }); }, cap(c) { O.hullside(c, 0, 16, { y: 96, rail: M.GEL, rb: 4, liner: M.GEL, b: 4, sole: M.DECKG, soleY: 130 }); }, drops: ['fuel_bare', 'temp_oil_bare', 'sounder_bare'],
};

const K2 = M.BLACKG;
const mk2 = {
  no: 7, id: 'sport_skiff_2', name: 'Second sport skiff', open: true, hulls: ['boat.sport_skiff_mk2'], view: { files: ['sportSkiffMk2IsoRig.js'], sym: 'SportSkiffMk2Iso', crop: [84, 62, 76, 48] }, wheel: 'wheel_sport6',
  tells: 'a screen that wraps right round her with glass wings down each side, a black panel in a white shell, a radar pod, a six-spoke wheel', facts: { panes: 1, spokes: 6, lever: 'right' }, damage: 'a wing starred, the panel cracked',
  side(c, x, w) { O.hullside(c, x, w, { y: 92, rail: M.GEL, rb: 4, liner: M.LEATH, b: 3, sole: M.DECKG, soleY: 128 }); },
  panel(c) { O.box(c, 34, 1190, M.GEL, { y: 30, r: 22, shade: M.DECKG }); c.as('cheek', () => { O.glass(c, [[4, 0], [74, 0], [98, 62], [34, 62]]); O.glass(c, [[4, 0], [32, 0], [62, 62], [34, 62]], { b: 3 }); O.glass(c, [[1138, 0], [1222, 0], [1190, 62], [1112, 62]]); O.glass(c, [[1192, 0], [1222, 0], [1190, 62], [1162, 62]], { b: 1 }); });
    c.rect(74, 0, 1064, 9, M.GLASS[2]); c.rect(74, 0, 1064, 2, M.GLASS[4]); c.as('post', () => { for (const x of [70, 640 - 6, 1130]) { c.rect(x, 0, 12, 10, K2[2]); c.rect(x, 0, 3, 10, K2[5]); } });
    m.plate(c, 80, 9, 1058, 122, 12, K2, 2, { edge: 2 }); c.rect(92, 12, 1030, 2, K2[4]); c.poly([[160, 14], [300, 14], [230, 126], [150, 126]], K2[3]); c.poly([[800, 14], [860, 14], [790, 126], [730, 126]], K2[3]);
    c.rect(52, 134, 1112, 10, M.LEATH[3]); c.rect(52, 134, 1112, 2, M.LEATH[5]); for (let x = 66; x < 1150; x += 14) c.rect(x, 139, 8, 1, M.LEATH[1]); },
  lamps: [{ x: 524, y: 13, k: 'strip', w: 30, ramp: K2, rx: 230, ry: 120 }, { x: 758, y: 13, k: 'strip', w: 30, ramp: K2, rx: 240, ry: 120 }], broken(c) { m.crack(c, 20, 6, 80, 56, 5, M.GLASS[0], M.GLASS[4]); m.crack(c, 514, 60, 580, 26, 6, K2[0], K2[5]); m.torn(c, 744, 96, 20, 12, 3, K2[4]); },
  trim(c, T) { c.rect(38, 72, 40, 8, T[2]); c.rect(38, 72, 40, 2, T[3]); c.rect(1142, 72, 44, 8, T[2]); c.rect(1142, 72, 44, 2, T[3]); c.rect(40, 84, 38, 3, T[1]); c.rect(1142, 84, 42, 3, T[1]); }, paints: pal('sportSkiffMk2IsoRig.js', 'SportSkiffMk2Iso', 'stripe'),
  plate(c, w, t) { if (t === 'seat') return; m.plate(c, 8, 26, w - 16, 90, 10, K2, 3, { edge: 2 }); c.rect(18, 30, w - 40, 2, K2[5]); }, cap(c) { this.side(c, 0, 16); },
  lists: { now: wrap([S.fuel(), S.sw(small), S.radar(), S.tach()], [S.plot(), S.compw(), lever({ w: 124 })]), full: wrap([S.fuel(), S.sw(small), S.radar(), S.tach()], [S.plot(), S.sound(), lever({ w: 124 })]), phone: { left: [S.keys({ switches: small.switches }), S.tach()], right: [S.plot(), S.radar(), lever()] } }, drops: ['fuel_bare', 'compass_white_bare', 'sounder_bare', 'radar_bare'],
};

const ribLists = (tw) => { const lv = tw ? drive('levers_chrome2', 88) : drive('lever_side', 88), ta = tw ? S.tach2({ w: 100 }) : S.tach(); return { now: wrap([S.sw(small), ta], [S.fuel(), S.compw(), lv].filter((q, i) => i !== 0 || true)), full: wrap([S.sw(small), ta], [S.fuel(), S.compw(), lv]), phone: { left: [S.keys({ switches: small.switches }), ta], right: [S.fuel(), S.compw(), lv] } }; };
const T0 = M.TUBEO;
const rib = {
  no: 8, id: 'inflatable', name: 'Inflatables', open: true, view: { files: ['zodiacIsoRig.js'], sym: 'ZodiacIso', crop: [92, 70, 88, 48] }, wheel: 'wheel_grip3',
  tells: 'a narrow pod between two great soft tubes, a small fat-gripped wheel, the lever to starboard', facts: { panes: 1, spokes: 3, lever: 'right' }, damage: 'a tube gone soft with a patch lifting, the pod cracked',
  variants: [{ id: 'twin', hulls: ['boat.zodiac_hurricane'], panes: 1, lists: ribLists(true) }, { id: 'single', hulls: ['boat.zodiac_frc'], panes: 1, lists: ribLists(false) }],
  side(c, x, w) { }, panel(c) { c.as('cheek', () => { c.rect(196, 128, 910, 16, M.DECKG[1]); c.rect(196, 128, 910, 2, M.DECKG[0]); }); c.as('cheek', () => { c.poly([[150, 144], [290, 96], [290, 144]], M.DECKG[1]); c.poly([[1194, 144], [1054, 96], [1054, 144]], M.DECKG[1]); }); O.sweep(c, 0, 330, -1, T0); O.sweep(c, 1010, 270, 1, T0, { line: [0.26, 0.55, 0.84] });
    m.moulded(c, 280, 9, 784, 141, 26, M.WORKG, { base: 2, foot: 0 }); c.rect(330, 0, 684, 9, M.GLASS[2]); c.rect(330, 0, 684, 2, M.GLASS[4]); c.rect(318, 8, 708, 4, P.RUBBER[4]); c.as('post', () => { for (const x of [308, 1022]) { c.rect(x, 0, 14, 26, M.ALLOY[2]); c.rect(x, 0, 4, 26, M.ALLOY[4]); c.rect(x + 11, 0, 3, 26, M.ALLOY[1]); } });
    c.rect(296, 126, 752, 3, M.WORKG[0]); c.rect(296, 129, 752, 2, M.WORKG[4]); for (const x of [292, 1048]) { m.bolt(c, x, 60, M.WORKG, 2); m.bolt(c, x, 100, M.WORKG, 2); } },
  lamps: [{ x: 520, y: 13, k: 'strip', w: 26, ramp: P.RUBBER, rx: 180, ry: 116 }, { x: 760, y: 13, k: 'strip', w: 26, ramp: P.RUBBER, rx: 190, ry: 116 }], broken(c) { m.blob(c, 176, 58, 46, 26, T0[1], 5); m.blob(c, 180, 56, 40, 22, T0[5], 6); m.crack(c, 512, 40, 580, 60, 4, M.WORKG[0], M.WORKG[5]); m.torn(c, 748, 30, 20, 12, 8, M.WORKG[4]); },
  trim: null, paints: null, plate(c, w, t) { if (t === 'seat') return; m.plate(c, 8, 28, w - 16, 84, 8, P.RUBBER, 3, { edge: 2 }); for (const x of [17, w - 18]) for (const y of [37, 102]) m.screw(c, x, y); }, cap() { }, drops: ['fuel_bare', 'tach_bare', 'tach_twin_bare'],
  note: 'the rig gives them one livery, so no paint table',
};
module.exports = [consoleSkiff, sport, mk2, rib];
