'use strict';
/* The proofs, drawn from source.   node checks/render.js <part> [<part> ...]      parts: audit gate lane laneyear ground10 planted year groups new young
   Every sheet is at 1x; "-4x" is the same sheet with every pixel four times as big. */
const path = require('path'), S = require('./scene.js'), { L, R, P, T, C, SKY, plant, tree, man, scene, laneScene, groundPx } = S, OUT = path.join(__dirname, '..', 'proofs');
const SEASONS = R.SEASONS, WOODY = R.SPECIES.filter(s => s.habit === 'woody' && !s.added).map(s => s.key), REST = R.SPECIES.filter(s => s.habit !== 'woody' && !s.added).map(s => s.key), OLD36 = WOODY.concat(REST);
const save = (n, im, big) => { L.save(path.join(OUT, n + '.png'), im); if (big) L.save(path.join(OUT, n + '-4x.png'), L.up(im, 4)); console.log(n, im.w + 'x' + im.h); };
/* a shelf of things standing on the game's ground, wrapped to a width; each thing: {w, up, item(x, y)} */
function shelf(things, o) {
  const max = o.max || 480, rows = [[]]; let x = 6; for (const t of things) { if (x + t.w + 6 > max && rows[rows.length - 1].length) { rows.push([]); x = 6; } rows[rows.length - 1].push(Object.assign({ x }, t)); x += t.w + (o.gap || 6); }
  const items = []; let y = 0; for (const r of rows) { y += Math.max(...r.map(t => t.up)) + 10; for (const t of r) items.push(...[].concat(t.item(t.x, y))); y += 8; }
  return scene({ w: max, h: y, sky: o.sky || 'afternoon', season: o.season || 'summer', mat: () => ['grass', 1], items });
}
const box = (rig, key, o) => { const f = rig.frame(key, o), v = f.v; let a = 1e9, b = -1, t = 1e9, u = -1; for (let i = 0; i < v.a.length; i++) if (v.a[i]) { const x = i % v.w, y = (i / v.w) | 0; a = Math.min(a, x); b = Math.max(b, x); t = Math.min(t, y); u = Math.max(u, y); } const p = f.mdl.pivot; return b < 0 ? null : { l: p.x - a, r: b - p.x, up: p.y - t, dn: u - p.y }; };
const P1 = (rig, key, season, variant, stage) => { const o = { season, variant: variant || 0, stage: stage || 'mature' }, b = box(rig, key, o) || { l: 2, r: 2, up: 4 }; return { w: b.l + b.r + 1, up: b.up + Math.max(0, b.dn - 6), item: (x, y) => plant(rig, key, x + b.l, y, o, season === 'winter' ? 0.3 : 0) }; };
const MAN = () => ({ w: 16, up: 52, item: (x, y) => man(x + 8, y, 4) }), TR = (k, season) => ({ w: 104, up: 150, item: (x, y) => tree(k, x + 52, y, season, 0) });
const PARTS = {
  audit() { for (const s of SEASONS) save('1-audit-' + s, shelf([TR('WhiteBirch', s), TR('RedSpruce', s), MAN(), ...OLD36.map(k => P1(P, k, s, 0))], { season: s, max: 620 }), s === 'summer' || s === 'winter'); },
  gate() {
    const old = { SpeckledAlder: 2, WildRose: 2, LowbushBlueberry: 2, Lupin: 2, MeadowGrass: 2, Timothy: 1 }, nw = [['SpeckledAlder', 1], ['SpeckledAlder.thicket', 1], ['WildRose', 1], ['WildRose.thicket', 1], ['LowbushBlueberry.mat', 1], ['Lupin', 2], ['Lupin.drift', 1], ['MeadowGrass.short', 1], ['MeadowGrass.middle', 1], ['Timothy.tall', 1]];
    const pair = (season, sky) => L.stack([shelf([MAN(), ...Object.keys(old).flatMap(k => Array.from({ length: old[k] }, (_, v) => P1(P, k, season, v)))], { season, sky, max: 640 }), L.img(640, 3, [240, 240, 236]), shelf([MAN(), ...nw.map(([k, v]) => P1(R, k, season, v))], { season, sky, max: 640 })]);
    for (const s of ['summer', 'autumn', 'winter']) save('2-gate-' + s + '-noon', pair(s, 'noon'), true); save('2-gate-summer-sunset', pair('summer', 'sunset')); save('2-gate-summer-night', pair('summer', 'night')); save('2-gate-autumn-night', pair('autumn', 'night')); save('2-gate-winter-sunset', pair('winter', 'sunset')); save('2-gate-autumn-sunset', pair('autumn', 'sunset')); save('2-gate-winter-night', pair('winter', 'night'));
  },
  lane() { for (const [n, w, s, k] of [['old-summer-noon', 'old', 'summer', 'noon'], ['new-summer-noon', 'new', 'summer', 'noon']]) save('3-lane-' + n, laneScene(w, s, k)); },
  ground10() { if (!S.has10) throw new Error('ground pass 10 is not here; set GROUND10 to its groundRig10.js'); const g = 6, im = L.img(640, 400 * 3 + g * 2); ['summer', 'autumn', 'winter'].forEach((s, i) => L.blit(im, laneScene('new', s, 'noon', 10), 0, i * (400 + g))); save('3-lane-new-ground', im); },
  planted() { const M = require('./meadow.js'), g = 6, one = (season) => scene({ w: 640, h: 288, sky: 'noon', season, mat: () => [S.has10 ? 'grass10' : 'grass', 1], items: M.sites(0, 0, 20, 9).map(s => plant(R, s.key, s.x * 32, (9 - s.y) * 32, { season, variant: s.variant, stage: 'mature' }, season === 'winter' ? 0.35 : 0, s.tone)).concat(man(400, 162, 4)) }), im = L.img(640, 288 * 3 + g * 2); ['summer', 'autumn', 'winter'].forEach((s, i) => L.blit(im, one(s), 0, i * (288 + g))); save('10-meadow-as-planted', im); },
  laneyear() { for (const s of ['spring', 'autumn', 'winter']) save('3-lane-new-' + s + '-noon', laneScene('new', s, 'noon')); for (const k of ['sunset', 'night']) save('3-lane-new-summer-' + k, laneScene('new', 'summer', k)); },
  year() { for (const s of SEASONS) { save('4-shrubs-' + s, shelf([MAN(), ...WOODY.flatMap(k => [P1(R, k, s, 0), P1(R, k, s, 2)])], { season: s, max: 620 }), s === 'summer'); save('5-flowers-grasses-' + s, shelf([MAN(), ...REST.flatMap(k => [P1(R, k, s, 0), P1(R, k, s, 1), P1(R, k, s, 2)])], { season: s, max: 480 }), s === 'summer'); } },
  groups() { for (const s of SEASONS) save('6-groups-' + s, shelf([MAN(), ...R.GROUPS.flatMap(g => [P1(R, g.key, s, 0), P1(R, g.key, s, 1)])], { season: s, max: 760 }), false); },
  new() { const N = ['Bracken', 'Bunchberry', 'BogCranberry'], G = ['Bracken.bed', 'Bunchberry.carpet', 'BogCranberry.mat']; save('8-new-year', L.stack(SEASONS.map(s => shelf([MAN(), ...N.flatMap((k, i) => [P1(R, k, s, 0, 'young'), P1(R, k, s, 0), P1(R, k, s, 1), P1(R, G[i], s, 0), P1(R, G[i], s, 1)])], { season: s, max: 480 }))), true); },
  young() { save('7-young-summer', shelf(OLD36.flatMap(k => [P1(R, k, 'summer', 0, 'seedling'), P1(R, k, 'summer', 0, 'young')]), { max: 560 })); },
};
if (require.main === module) for (const p of process.argv.slice(2)) PARTS[p]();
module.exports = { shelf, P1, MAN, TR, box };
