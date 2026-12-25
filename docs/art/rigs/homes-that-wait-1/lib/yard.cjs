'use strict';
/* yard.cjs: what stands out on the grass, each a picture of its own with its own foot, shared by every house in the four villages. Drawn by the
   yard kit's own frame and light. */
const P = require('./parts.cjs'), F = require('./families.cjs'), { NS } = P, D = F.D;
const K = {};
/* foot: what a player cannot walk through [e0, e1, n0, n1]; sort: how far south its foot line is */
const def = (name, foot, fn, o) => { K[name] = Object.assign({ foot }, o); const k = 'htw_' + name; NS.B[k] = (C) => { C.blocks = []; fn(C); for (const f of C.out) delete f.id; }; NS.KINDS[k] = { foot }; };
def('cart', [-2.05, 1.0, -0.62, 0.62], C => P.cart(C, 0, 0, {})); def('cart_blue', [-1.0, 2.05, -0.62, 0.62], C => P.cart(C, 0, 0, { flip: true, quilt: 'hwBlue' }));
def('washSmall_begun', [-1.9, 1.9, -0.12, 0.12], C => P.washing(C, -1.8, 1.8, 0, ['hwRed', 'hwSky', 'hwYellow', 'hwGreen'], 3, { kinds: ['small', 'shirt', 'small', 'trousers'] }));
def('washSmall_grown', [-2.5, 2.5, -0.12, 0.12], C => P.washing(C, -2.4, 2.4, 0, ['hwRed', 'hwSky', 'hwYellow', 'hwGreen'], 5, { kinds: ['small', 'dress', 'shirt', 'small', 'trousers', 'small', 'towel'] }));
def('wash_begun', [-1.9, 1.9, -0.12, 0.12], C => P.washing(C, -1.8, 1.8, 0, ['hwRose', 'hwSky', 'hwCream'], 7, { kinds: ['sheet', 'shirt', 'towel'] })); def('wash_grown', [-2.5, 2.5, -0.12, 0.12], C => P.washing(C, -2.4, 2.4, 0, ['hwRose', 'hwSky', 'hwCream', 'hwBlue'], 8, { kinds: ['sheet', 'dress', 'shirt', 'trousers', 'sheet'] }));
def('nets_begun', [-1.3, 1.3, -0.32, 0.36], C => P.netRail(C, 0, 0, 2.4, 'hwTeal', 4)); def('nets_grown', [-2.4, 2.4, -0.32, 0.36], C => { P.netRail(C, -1.1, 0, 2.3, 'hwTeal', 4); P.netRail(C, 1.35, 0.04, 1.9, 'hwOrange', 9); });
/* pots: laid wooden ones in a stack, each with its bow and its funnel's dark mouth */
const pot = (C, e, n, z, m) => { P.box(C, e - 0.42, e + 0.42, n - 0.25, n + 0.25, z, z + 0.07, m, { b: -1 }); P.box(C, e - 0.4, e + 0.4, n - 0.22, n + 0.22, z + 0.07, z + 0.34, 'hwDark'); for (let k = 0; k < 5; k++) P.box(C, e - 0.4 + k * 0.178, e - 0.4 + k * 0.178 + 0.085, n - 0.25, n - 0.22, z + 0.07, z + 0.34, m); P.box(C, e - 0.42, e + 0.42, n - 0.25, n + 0.25, z + 0.34, z + 0.41, m, { topB: 1 }); };
const buoy = (C, e, n, m) => { P.cyl(C, e, n, 0.12, 0.02, 0.36, 8, m, { topB: 1 }); P.cyl(C, e, n, 0.13, 0.14, 0.24, 8, 'hwWhite'); P.stick(C, [e, n, 0.34], [e + 0.03, n, 0.56], 0.05, 'hwNew'); };
def('pots_begun', [-0.95, 1.25, -0.3, 0.3], C => { pot(C, -0.46, 0, 0, 'hwPine'); pot(C, 0.46, 0.02, 0, 'hwNew'); pot(C, 0.02, 0, 0.42, 'hwPine'); buoy(C, 1.08, -0.08, 'hwRed'); });
def('pots_grown', [-1.45, 1.75, -0.3, 0.3], C => { for (const [e, z, m] of [[-0.95, 0, 'hwPine'], [-0.03, 0, 'hwNew'], [0.89, 0, 'hwPine'], [-0.5, 0.42, 'hwNew'], [0.42, 0.42, 'hwPine'], [-0.05, 0.84, 'hwPine']]) pot(C, e, 0, z, m); buoy(C, 1.5, -0.1, 'hwRed'); buoy(C, 1.24, -0.24, 'hwBlue'); });
const barrow = (C) => { P.wheel(C, -0.72, 0, 0.24, 0.24, 0.09, 'spIron', 'spWood'); P.F(C, [[-0.62, -0.28, 0.34], [0.42, -0.34, 0.34], [0.55, -0.38, 0.68], [-0.72, -0.34, 0.68]], 'hwGreen'); P.F(C, [[-0.72, -0.34, 0.68], [0.55, -0.38, 0.68], [0.55, 0.38, 0.68], [-0.72, 0.34, 0.68]], 'hwSoil'); for (const y of [-0.3, 0.26]) { P.stick(C, [0.4, y, 0.4], [1.12, y, 0.6], 0.07, 'spWood'); P.stick(C, [0.4, y, 0.4], [0.46, y, 0], 0.07, 'spWood', { b: -1 }); } };
def('barrow_begun', [-0.95, 1.2, -0.4, 0.4], C => { barrow(C); P.stick(C, [0.1, 0.1, 0.7], [0.34, 0.2, 1.5], 0.06, 'hwNew'); });
def('barrow_grown', [-0.95, 1.2, -0.4, 0.4], C => { barrow(C); [[-0.45, 0, 'hwPoppy'], [-0.08, 0.05, 'hwPink'], [0.27, -0.03, 'hwLilac']].forEach(([e, n, m], i) => P.plant(C, e, n, 0.66, 0.2, 0.4 + (i % 2) * 0.08, 'hwLeaf', m, 3 + i)); });
def('sawhorses_begun', [-1.2, 1.2, -0.42, 0.42], C => P.sawhorses(C, 0, 0, 'hwBlue')); def('sawhorses_grown', [-1.2, 2.5, -0.42, 0.42], C => { P.sawhorses(C, 0, 0, 'hwRed'); P.bench(C, 1.75, 0.05, 'hwNew'); });
def('boat_begun', [-1.75, 1.75, -0.58, 0.58], C => P.boatUp(C, 0, 0, 'hwGreen', 3)); def('boat_grown', [-1.75, 1.75, -0.7, 0.58], C => { P.boatUp(C, 0, 0, 'hwNavy', 3); P.bucket(C, 1.3, -0.62, 0, 'hwCream'); });
def('hives_begun', [-0.8, 0.8, -0.3, 0.3], C => P.hives(C, 0, 0, ['hwCream', 'hwSky'])); def('hives_grown', [-1.2, 1.2, -0.32, 0.32], C => P.hives(C, 0, 0, ['hwCream', 'hwSky', 'hwYellow']));
const hen = (C, e, n, m, f) => { const s = f ? -1 : 1, bx = (u0, u1, n0, n1, z0, z1, mt, o) => P.box(C, Math.min(e + u0 * s, e + u1 * s), Math.max(e + u0 * s, e + u1 * s), n + n0, n + n1, z0, z1, mt, o); bx(-0.17, 0.13, -0.09, 0.09, 0.1, 0.3, m, { topB: 1 }); bx(-0.26, -0.13, -0.05, 0.05, 0.24, 0.42, m); bx(0.09, 0.2, -0.05, 0.05, 0.26, 0.45, m, { topB: 1 }); bx(0.11, 0.18, -0.03, 0.03, 0.45, 0.51, 'hwPoppy'); bx(0.2, 0.26, -0.03, 0.03, 0.34, 0.39, 'hwSun'); bx(-0.03, 0.02, -0.03, 0.02, 0, 0.1, 'hwSun'); };
def('hens_begun', [-0.95, 1.6, -0.75, 0.75], C => { P.piece(C, 'henHouse', {}, -0.1, 0.1, 0); hen(C, 1.25, -0.35, 'hwBrown'); hen(C, 0.72, -0.62, 'hwWhite', 1); }); def('hens_grown', [-0.95, 2.4, -0.85, 0.75], C => { P.piece(C, 'henHouse', {}, -0.1, 0.1, 0); hen(C, 1.3, -0.35, 'hwBrown'); hen(C, 0.7, -0.66, 'hwWhite', 1); hen(C, 1.95, -0.1, 'hwBrown', 1); hen(C, 1.75, -0.66, 'hwWhite'); hen(C, 2.25, -0.5, 'hwOrange', 1); });
/* long grass to stand about on the plot of a house that waits */
for (const [k, w, s] of [['a', 2.2, 3], ['b', 1.5, 11], ['c', 3.0, 23]]) def('longGrass_' + k, null, C => { for (let i = 0; i < w * 6; i++) { const q = P.hsh(i, 1, s), r = P.hsh(i, 2, s); P.tuft(C, (q - 0.5) * w, (r - 0.5) * 0.9, 0.36 + 0.5 * P.hsh(i, 3, s), s + i * 3, { n: 5, dry: r > 0.5 }); } }, { soft: true });
def('sign_empty', [-0.1, 0.1, -0.12, 0.1], C => P.signPost(C, 0, 0, {})); 
const draw = (name, cell) => { const s = D.piece('htw_' + name, {}, cell == null ? 4 : cell); return s; };
module.exports = { K, def, draw, hen, pot, buoy };
