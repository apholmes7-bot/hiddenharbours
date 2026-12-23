'use strict';
/* One stretch of land about 20 m wide under one sky: the terrain kit's own ground, this kit's plants or rig 5.1's on the same
   spots, a pass 6 birch and a rig 12 villager.  Everything is drawn from source; nothing is read from the game. */
const fs = require('fs'), path = require('path'), L = require('./lib.js');
const ROOT = path.join(__dirname, '..', '..', '..', '..', '..'), run = (f) => (0, eval)(fs.readFileSync(path.join(ROOT, f), 'utf8'));
const RIGS = 'docs/art/rigs/', TD = RIGS + 'terrain/pass9/';
for (const f of ['treeIsoRig4.js', 'treeMaps4.js', 'treeIsoRig6.js', 'plants/plantIsoRig5.js', 'character/rig12/Art/characterIsoRig12.js', 'character/rig12/Art/characterIsoRig12.poses.js']) run(RIGS + f);
for (const f of ['lib/pixelLanguage.js', 'lib/pxKit.js', 'lib/pxKit2.js', 'lib/weatherSky.js', 'lib/terrainLight4.js', 'lib/pxKit8.js', 'terrainLight5.js', 'terrainLight6.js']) run(TD + f);
run(RIGS + 'weatherSky.js'); run(RIGS + 'plants-land-6/landPlantRig6.js');
const R = LandPlantRig6, P = PlantRig5, T = TreeRig6, C = CharacterIso12, WS = WeatherSky, TL = TerrainLight6;
const SKY = { noon: WS.at({ time: 11.5 }), afternoon: WS.at({ time: 14 }), sunset: WS.at({ time: 19.2 }), night: WS.at({ time: 22.75 }) };
const rng = (a) => () => { a = (a + 0x6D2B79F5) | 0; let t = Math.imul(a ^ a >>> 15, 1 | a); t = t + Math.imul(t ^ t >>> 7, 61 | t) ^ t; return ((t ^ t >>> 14) >>> 0) / 4294967296; };

// ---- the ground: the terrain kit's tiles, tinted for autumn, white in winter ----------------------------------
const GB = {}, LIT = {};
const tile = (key, step, id) => LIT[key + step + id] || (LIT[key + step + id] = TL.relight(GB[key + step] || (GB[key + step] = (() => { const b = PxKit8.build(key, step, { pass: 8 }); return TL.gbuf(b.tile, { relief: b.relief }); })()), SKY[id]));
function groundPx(key, step, id, season, x, y) {
  const g = tile(key, step, id), i = ((y & 255) * 256 + (x & 255)) * 4, c = [g[i], g[i + 1], g[i + 2]], bare = key === 'dirt' || key === 'path', l = 0.3 * c[0] + 0.59 * c[1] + 0.11 * c[2], s = SKY[id];
  if (season === 'autumn' && !bare) return [l * 1.10 + 6, l, l * 0.60]; if (season !== 'winter') return c;
  const m = Math.min(1, 0.30 + 0.52 * s.sunI + 0.30 * s.skyI) * (bare ? 0.92 : 1); return [(214 + l * 0.16) * m, (224 + l * 0.14) * m, (232 + l * 0.12) * m + 8 * (1 - m)];
}
function scene(o) {
  const im = L.img(o.w, o.h), sh = new Uint8Array(o.w * o.h), sky = SKY[o.sky];
  for (let y = 0; y < o.h; y++) for (let x = 0; x < o.w; x++) { const [k, st] = o.mat(x, y), c = groundPx(k, st, o.sky, o.season, x, y), d = (y * o.w + x) * 4; im.rgba[d] = c[0]; im.rgba[d + 1] = c[1]; im.rgba[d + 2] = c[2]; im.rgba[d + 3] = 255; }
  const mark = (X, Y, v) => { if (X >= 0 && Y >= 0 && X < o.w && Y < o.h && v > sh[Y * o.w + X]) sh[Y * o.w + X] = v; };
  for (const it of o.items) if (it.shadow) it.shadow(mark, sky);
  for (let i = 0; i < sh.length; i++) if (sh[i]) { const f = [1, 0.90, 0.78, 0.64][sh[i]], k = 1 - (1 - f) * (sh[i] === 1 ? 1 : Math.min(1, 0.4 + sky.sunI)); im.rgba[i * 4] *= k * 0.98; im.rgba[i * 4 + 1] *= k; im.rgba[i * 4 + 2] *= Math.min(1, k * 1.05); }
  for (const it of o.items.slice().sort((a, b) => a.y - b.y)) it.draw(im, sky); return im;
}
const plant = (rig, key, x, y, o, snow) => ({ y,
  draw(im, sky) { const f = rig.frame(key, o); L.blit(im, { w: f.v.w, h: f.v.h, rgba: rig.relight(f, snow ? Object.assign({}, sky, { snow }) : sky) }, Math.round(x) - f.mdl.pivot.x, Math.round(y) - f.mdl.pivot.y); },
  shadow(mark, sky) { const f = rig.frame(key, o), c = rig.castShadow(f, sky), X0 = Math.round(x) - f.mdl.pivot.x + c.x0, Y0 = Math.round(y) - f.mdl.pivot.y + c.y0; for (let j = 0; j < c.h; j++) for (let i = 0; i < c.w; i++) if (c.lv[j * c.w + i]) mark(X0 + i, Y0 + j, c.lv[j * c.w + i]); } });
const TREE_STATE = { spring: 'leafout', summer: 'summer', autumn: 'peak', winter: 'bare' };
const tree = (key, x, y, season, variant) => { const fr = () => T.frame(key, { stage: 'mature', variant: variant || 0, state: T.byKey[key].evergreen ? 'summer' : TREE_STATE[season] }); return { y, draw(im, sky) { const f = fr(); L.blit(im, { w: f.w, h: f.h, rgba: T.light(f, sky, season === 'winter' ? { snow: 0.4 } : {}) }, x - f.pivot[0], y - f.pivot[1]); }, shadow(mark, sky) { const c = T.castShadow(fr(), sky.sunI < 0.15 ? { sunW: [0, 0, -1] } : sky); for (let j = 0; j < c.h; j++) for (let i = 0; i < c.w; i++) if (c.a[j * c.w + i]) mark(x + c.x0 + i, y + c.y0 + j, season === 'winter' ? 1 : 2); } }; };
const man = (x, y, dir) => ({ y, draw(im, sky) { const r = C.render({ build: 'fisher', clip: 'idle', frame: 0, dir, sky }); L.blit(im, { w: C.W, h: C.H, rgba: r.rgba }, x - 40, y - 90); } });

// ---- the lane edge ------------------------------------------------------------------------------------------------
const W = 640, H = 400, lane = (x) => 318 + Math.sin(x / 90) * 7 + Math.sin(x / 37 + 1) * 3 + (x - 320) * 0.03, half = (x) => 21 + Math.sin(x / 29) * 2.5 + Math.sin(x / 11 + 2) * 1.2, pathX = (y) => 432 + Math.sin(y / 34) * 16;
const onLane = (x, y, m) => Math.abs(y - lane(x)) < half(x) + (m || 0), onPath = (x, y, m) => y < lane(x) && Math.abs(x - pathX(y)) < 7 + (m || 0) + Math.sin(y / 9) * 1.2, isGrass = (k) => /^(MeadowGrass|Timothy)\./.test(k);
function spots() {
  const r = rng(41), S = [], G = (g, x, y, v) => S.push({ g, x, y, v }), verge = (x) => lane(x) - half(x);
  G('SpeckledAlder.thicket', 92, 150, 1); G('SpeckledAlder.thicket', 205, 132, 2); G('SpeckledAlder.thicket', 20, 205, 0); G('RedOsierDogwood.thicket', 160, 196, 1); G('Raspberry.thicket', 300, 140, 2); G('WildRose.thicket', 588, 262, 1); G('WildRose.thicket', 628, 280, 0);
  [[60, 1], [132, 3], [205, 2], [262, 1], [330, 0]].forEach(([x, v], i) => G('Lupin.drift', x, verge(x) - 6 - (i % 2) * 9, v)); G('Lupin.drift', 498, verge(498) - 5, 2); G('OxeyeDaisy.drift', 560, verge(560) - 10, 1); G('Goldenrod.drift', 380, 206, 3);
  for (let y = 70; y < H + 14; y += 8) for (let x = -20 + r() * 46; x < W + 20; x += 34 + r() * 16) {
    const X = x + (r() - 0.5) * 10, Y = y + (r() - 0.5) * 5; if (onLane(X, Y - 6, 3) || onLane(X - 20, Y - 6, 2) || onLane(X + 20, Y - 6, 2) || onPath(X, Y - 5, 30)) continue;
    const near = S.some(q => !isGrass(q.g) && Math.abs(q.x - X) < R.groupByKey[q.g].w[q.v] * 16 + 14 && Y > q.y - 6 && Y < q.y + 20), d = near ? 10 : Math.min(Math.abs(Y - lane(X)) - half(X), 99) + (Math.sin(X / 70 + 1) * 12 + Math.sin(Y / 31 + X / 120) * 10) * 0.6, q = r();
    G(d < 30 ? (q < 0.3 ? 'MeadowGrass.shortflowers' : 'MeadowGrass.short') : d < 72 ? (q < 0.22 ? 'MeadowGrass.middleflowers' : 'MeadowGrass.middle') : 'Timothy.tall', X, Y, Math.floor(r() * 4));
  }
  return S;
}
/* rig 5.1 on the same spots: a group spot gets that species' singles at the game's spacing, a grass spot now and then a tuft
   (most tufts were taken out of the game) */
function laneScene(which, season, sky) {
  const r = rng(7), snow = season === 'winter' ? 0.35 : 0, items = [tree('WhiteBirch', 520, 196, season, 1), man(300, Math.round(lane(300) + 4), 4), man(Math.round(pathX(236)), 236, 0)];
  for (const s of spots()) {
    if (which === 'new') { items.push(plant(R, s.g, s.x, s.y, { season, variant: s.v }, snow)); continue; }
    const main = s.g.split('.')[0], w = R.groupByKey[s.g].w[s.v] * 32, one = (x, y, v) => items.push(plant(P, main, x, y, { season, stage: 'mature', variant: v % 4 }, snow));
    if (isGrass(s.g)) { if (r() < 0.13) one(s.x, s.y, s.v); continue; } const n = Math.max(2, Math.round(w / P.byKey[main].w / 1.25)); for (let j = 0; j < n; j++) one(s.x + ((j + 0.5) / n - 0.5) * w + (r() - 0.5) * 6, s.y - r() * 14, s.v + j);
  }
  return scene({ w: W, h: H, sky, season, mat: (x, y) => onLane(x, y) ? ['dirt', 1] : onPath(x, y) ? ['path', 1] : ['grass', 1], items });
}
module.exports = { L, R, P, T, C, SKY, rng, scene, plant, tree, man, laneScene, groundPx, ROOT };
