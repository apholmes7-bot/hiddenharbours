'use strict';
/* old-street houses and back-court sheds: creekHouse options (main floor z 0, ground z -0.5; e east, n north, metres) */
exports.ramps = (c, street) => { const Rm = c.NmcStores.RAMP, more = street.NmcStores.RAMP; for (const k in more) if (!Rm[k]) Rm[k] = more[k]; const B = c.NmcStores.B, build = B.creekHouse;
  /* corner boards stop under the roof, however steep it is */
  B.creekHouse = (C) => { const o = C.s.o, r = build(C); for (const f of C.out) if (f.tag === 'wall.corner') f.v = f.v.map(p => { for (const P of o.parts) if (Math.abs(p[2] - P.H) < 1e-6) return [p[0], p[1], p[2] - .1 - .22 * ((P.roof && P.roof.p) || 0)]; return p; }); return r; }; };
const F = { mat: 'stoneW', tex: 'fieldstone' }, gab = (p, mat, o) => Object.assign({ t: 'gable', r: 'e', p, ov: .32, mat: mat || 'roofA', fascia: 'trimW' }, o || {});
const box = (id, w, d, H, roof, side, o) => Object.assign({ id, e0: -w / 2, e1: w / 2, n0: -d / 2, n1: d / 2, H, roof, side, trim: 'trimW' }, o || {});
const chim = (e, n, z1, w) => ({ e0: e - (w || .8) / 2, e1: e + (w || .8) / 2, n0: n - .35, n1: n + .35, z0: 2.6, z1, mat: 'brick', tex: 'brick', flue: true });
const stoop = (e, n, w) => ({ top: [e, n, -.02], dir: [0, -1], w: w || 1.5, mat: 'stoneL', tex: null });
const cl = (mat) => ({ mat, tex: 'clap' }), sh = (mat) => ({ mat, tex: 'shingle' });
exports.list = [
  { name: 'saltboxGrey', storeys: [2.7, 2.6], opts: { seed: 1, found: F, door: 'barn', lites: [2, 3], trim: 'trimW',
    parts: [box('body', 8, 7, 5.3, gab(.85, 'roofA'), sh('shingleH'), { S: { g: 'w w D w w', u: 'w w w w w' }, E: { g: 'w w', u: 'w' }, W: { g: 'w w', u: 'w' } }), { id: 'lean', e0: -4, e1: 4, n0: 3.5, n1: 6.2, H: 2.9, roof: { t: 'shed', hi: 'S', p: .85, ov: .3, mat: 'roofA', fascia: 'trimW' }, side: sh('shingleH'), trim: 'trimW', skip: ['S'], E: { g: 'w' }, W: { g: 'w' } }], steps: [stoop(0, -3.5)], chimneys: [chim(0, .1, 9.2, 1.1)] } },
  { name: 'capeYellow', storeys: [2.8, 2.2], opts: { seed: 2, found: F, door: 'navy', shutters: 'awnG', lites: [2, 3], boxes: 'trimW',
    parts: [box('body', 9.5, 7, 2.9, gab(.95, 'roofB'), cl('clapY'), { S: { g: 'w w D w w' }, E: { g: 'w w', a: 'w' }, W: { g: 'w w', a: 'w' } })], dormers: [{ part: 'body', t: 'gable', e: -2.4, n: .55, w: 1.5, h: 1.3, p: .9 }, { part: 'body', t: 'gable', e: 2.4, n: .55, w: 1.5, h: 1.3, p: .9 }], steps: [stoop(0, -3.5)], chimneys: [chim(-1.4, .4, 7.1)] } },
  { name: 'foursquareSage', storeys: [2.8, 2.8], opts: { seed: 3, found: F, door: 'plum', lites: [2, 1],
    parts: [box('body', 8.5, 8.5, 5.6, { t: 'hip', p: .62, ov: .5, mat: 'roofG', fascia: 'trimW' }, cl('clapG'), { S: { g: 'W:1.9 D:4.25 W:6.6', u: 'w:1.6 w:4.25 w:6.9' }, E: { g: 'w w', u: 'w w' }, W: { g: 'w w', u: 'w w' } })],
    porches: [{ side: 'S', e0: -4.1, e1: 4.1, n0: -6.3, n1: -4.25, z: -.1, roof: { t: 'shed', z0: 2.4, z1: 3.3, mat: 'roofG', fascia: 'trimW' }, cols: { n: 4, t: 'sq', mat: 'trimW' }, rail: 'wood', steps: [{ at: 0, w: 1.6 }], floor: 'wood' }], dormers: [{ part: 'body', t: 'gable', e: 0, n: 1.0, w: 2.2, h: 1.2, p: .6, win: 'W' }], chimneys: [chim(2.4, 1.2, 9.2)] } },
  { name: 'gableFrontBlue', storeys: [2.8, 2.7], opts: { seed: 4, found: F, door: 'cream', lites: [2, 2],
    parts: [box('body', 6.5, 9.5, 5.5, gab(.95, 'roofA', { r: 'n' }), cl('clapB'), { S: { g: 'D:1.5 W:4.4', u: 'w:1.6 w:4.9', a: 'w' }, E: { g: 'w w w', u: 'w w w' }, W: { g: 'w w w', u: 'w w w' } })],
    porches: [{ side: 'S', e0: -3.2, e1: 3.2, n0: -6.7, n1: -4.75, z: -.1, roof: { t: 'shed', z0: 2.45, z1: 3.0, mat: 'roofA', fascia: 'trimW' }, cols: { n: 3, t: 'round', mat: 'trimW' }, rail: 'wood', steps: [{ at: -1.75, w: 1.4 }], floor: 'wood' }], chimneys: [chim(1.2, 1.6, 9.4)] } },
  { name: 'gambrelRed', storeys: [2.8, 2.5], opts: { seed: 5, evenRoof: 1, found: F, door: 'trimW', lites: [2, 3],
    parts: [box('body', 8.5, 7.5, 2.9, { t: 'gambrel', r: 'e', p: 1.45, bk: 1.55, pu: .5, ov: .3, mat: 'roofA', fascia: 'trimW' }, cl('clapR'), { S: { g: 'w w D w w' }, E: { g: 'w w', a: 'w' }, W: { g: 'w w', a: 'w' } })], dormers: [{ part: 'body', t: 'shed', e: 0, n: .4, w: 5.4, h: 1.5, p: .22, win: 'w w w' }], steps: [stoop(0, -3.5 - .25)], chimneys: [chim(3.2, 0, 8.2)] } },
  { name: 'centreGableWhite', storeys: [2.8, 2.6], opts: { seed: 6, found: F, door: 'awnG', shutters: 'awnK', lites: [2, 2],
    parts: [box('body', 9.5, 7, 5.4, gab(.72, 'roofA'), cl('clapW'), { S: { g: 'w:1.65 w:7.85', u: 'w:1.65 w:7.85' }, E: { g: 'w w', u: 'w w' }, W: { g: 'w w', u: 'w w' } }), { id: 'peak', e0: -1.5, e1: 1.5, n0: -3.62, n1: 0, H: 5.4, roof: gab(1.05, 'roofA', { r: 'n' }), side: cl('clapW'), trim: 'trimW', skip: ['N'], S: { g: 'D', u: 'w' } }], steps: [stoop(0, -3.62)], chimneys: [chim(-4.1, .1, 9.0), chim(4.1, .1, 9.0)] } },
  { name: 'cottageShingle', storeys: [2.6], opts: { seed: 7, found: F, door: 'clapT', lites: [2, 3], boxes: 'trimW',
    parts: [box('body', 6.5, 5.5, 2.65, gab(.9, 'roofB'), sh('shingleG'), { S: { g: 'w D w' }, E: { g: 'w' }, W: { g: 'w' } })], steps: [stoop(0, -2.75)], chimneys: [chim(2.2, .1, 6.0)] } },
  { name: 'captainsPlum', storeys: [2.9, 2.8], opts: { seed: 8, found: F, door: 'cream', lites: [2, 2],
    parts: [box('body', 6.5, 8, 5.7, { t: 'hip', p: .7, ov: .4, mat: 'roofA', fascia: 'trimW' }, cl('clapPlum'), { S: { g: 'D:1.4 T:3.5 T:5.2', u: 'w:1.4 w:3.5 w:5.2' }, E: { g: 'w w', u: 'w w' }, W: { g: 'w w', u: 'w w' } }), { id: 'cupola', e0: -1.1, e1: 1.1, n0: -1.1, n1: 1.1, z0: 6.35, H: 8.95, roof: { t: 'hip', p: .6, ov: .3, mat: 'roofA', fascia: 'trimW' }, side: cl('trimW'), trim: 'trimW', S: { g: 'v v' }, E: { g: 'v v' }, W: { g: 'v v' } }],
    porches: [{ side: 'S', e0: -3.05, e1: -.7, n0: -5.3, n1: -4, z: -.1, roof: { t: 'shed', z0: 2.5, z1: 2.95, mat: 'roofA', fascia: 'trimW' }, cols: { n: 2, t: 'sq', mat: 'trimW' }, steps: [{ at: -1.87, w: 1.4 }], floor: 'wood' }], chimneys: [chim(2.5, 1.7, 9.4)] } },
  { name: 'ellChalk', storeys: [2.7, 2.6], opts: { seed: 9, found: F, door: 'barn', lites: [2, 2],
    parts: [box('body', 9, 6.5, 5.3, gab(.75, 'roofB'), cl('chalk'), { S: { g: '. . w w', u: '. . w w' }, E: { g: 'w w', u: 'w w' }, W: { g: 'w', u: 'w' } }), { id: 'ell', e0: -4.5, e1: -.3, n0: -6, n1: 0, H: 5.3, roof: gab(.95, 'roofB', { r: 'n' }), side: cl('chalk'), trim: 'trimW', skip: ['N'], S: { g: 'W', u: 'w w' }, E: { g: 'w:1.4' } }],
    porches: [{ side: 'S', e0: -.3, e1: 4.4, n0: -5.1, n1: -3.25, z: -.1, roof: { t: 'shed', z0: 2.4, z1: 2.95, mat: 'roofB', fascia: 'trimW' }, cols: { n: 3, t: 'sq', mat: 'trimW' }, rail: 'wood', steps: [{ at: .6, w: 1.3 }], floor: 'wood' }], chimneys: [chim(3.6, .1, 8.6)] } },
  /* back courts */
  { name: 'carriageShed', storeys: [2.6], opts: { seed: 21, found: F, gdoor: { mat: 'barn', tex: 'carriage', lites: false, trim: 'trimW' }, parts: [box('garage', 6.2, 6.5, 2.7, gab(.85, 'roofA', { r: 'n' }), sh('shingleH'), { S: { g: 'g:3.1' }, E: { g: 'w w' }, W: { g: 'w w' } })] } },
  { name: 'barnRed', storeys: [2.9, 2.4], opts: { seed: 22, found: F, gdoor: { mat: 'trimW', tex: 'carriage', lites: false, trim: 'trimW' }, parts: [box('barn', 7, 8, 3.2, gab(1.0, 'roofA', { r: 'n' }), { mat: 'barn', tex: 'vboard' }, { S: { g: 'g:3.5', a: 'w' }, E: { g: 'w w' }, W: { g: 'w w' } })] } },
  { name: 'leanShed', storeys: [2.3], opts: { seed: 23, found: F, door: 'navy', parts: [box('shed', 4, 3, 2.35, { t: 'shed', hi: 'N', p: .4, ov: .3, mat: 'roofB', fascia: 'trimW' }, { mat: 'cedarN', tex: 'vboard' }, { S: { g: 'D:1 v:2.8' }, E: { g: 'v' } })] } },
  { name: 'doubleGarage', storeys: [2.6], opts: { seed: 24, found: F, gdoor: { mat: 'awnG', tex: 'carriage', lites: false, trim: 'trimW' }, parts: [box('garage', 7.2, 6, 2.7, gab(.7, 'roofB'), cl('clapW'), { S: { g: 'g:1.95 g:5.25' }, E: { g: 'w' }, W: { g: 'w' } })] } },
];
