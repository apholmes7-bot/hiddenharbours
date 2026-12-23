'use strict';
/* One stretch of land about 20 m wide under one sky: the terrain kit's own ground, this kit's plants or rig 5.1's on the same
   spots, a pass 6 birch and a rig 12 villager.  Everything is drawn from source; nothing is read from the game. */
const fs = require('fs'), path = require('path'), L = require('../tools/img.cjs');
const ROOT = path.join(__dirname, '..', '..', '..', '..', '..'), run = (f) => (0, eval)(fs.readFileSync(path.join(ROOT, f), 'utf8'));
const RIGS = 'docs/art/rigs/', TD = RIGS + 'terrain/pass9/';
for (const f of ['treeIsoRig4.js', 'treeMaps4.js', 'treeIsoRig6.js', 'plants/plantIsoRig5.js', 'character/rig12/Art/characterIsoRig12.js', 'character/rig12/Art/characterIsoRig12.poses.js']) run(RIGS + f);
for (const f of ['lib/pixelLanguage.js', 'lib/pxKit.js', 'lib/pxKit2.js', 'lib/weatherSky.js', 'lib/terrainLight4.js', 'lib/pxKit8.js', 'terrainLight5.js', 'terrainLight6.js']) run(TD + f);
/* the ground of pass 10 comes from its own kit; it is read, never copied here.  Until that kit is in the repository beside this one,
   name its file:   GROUND10=/path/to/groundRig10.js node checks/render.js ground10 */
const G10F = process.env.GROUND10 || path.join(ROOT, RIGS, 'ground-10', 'groundRig10.js'), has10 = fs.existsSync(G10F); if (has10) (0, eval)(fs.readFileSync(G10F, 'utf8'));
run(RIGS + 'weatherSky.js'); run(RIGS + 'plants-land-6/landPlantRig6.js');
const R = LandPlantRig6, P = PlantRig5, T = TreeRig6, C = CharacterIso12, WS = WeatherSky, TL = TerrainLight6;
const SKY = { noon: WS.at({ time: 11.5 }), afternoon: WS.at({ time: 14 }), sunset: WS.at({ time: 19.2 }), night: WS.at({ time: 22.75 }) };
const rng = (a) => () => { a = (a + 0x6D2B79F5) | 0; let t = Math.imul(a ^ a >>> 15, 1 | a); t = t + Math.imul(t ^ t >>> 7, 61 | t) ^ t; return ((t ^ t >>> 14) >>> 0) / 4294967296; };

// ---- the ground: the terrain kit's tiles, tinted for autumn, white in winter ----------------------------------
const GB = {}, LIT = {};
const tile = (key, step, id) => LIT[key + step + id] || (LIT[key + step + id] = TL.relight(GB[key + step] || (GB[key + step] = (() => { const b = PxKit8.build(key, step, { pass: 8 }); return TL.gbuf(b.tile, { relief: b.relief }); })()), SKY[id]));
const tile10 = (step, v, season, id) => { const q = ['g10', step, v, season, id].join(); return LIT[q] || (LIT[q] = (() => { const G = globalThis.GroundRig10, b = G.build('grass', step, { variant: v }); b.tile.pals = b.roles.map(r => G.ramp(r, season).map(PxLang.h2r)); return TL.relight(TL.gbuf(b.tile, { relief: b.relief, cls: b.roles.map(r => G.ROLES[r][0]) }), SKY[id]); })()); };
/* one pixel of the ground.  A key 'grass10' is the wild grass of ground pass 10, in its own colours for the season */
function groundPx(key, step, id, season, x, y) {
  if (key === 'grass10') { const g = tile10(step, ((x >> 8) + 2 * (y >> 8)) % 3, season, id), i = ((y & 255) * 256 + (x & 255)) * 4; if (season !== 'winter') return [g[i], g[i + 1], g[i + 2]]; return snowed(0.3 * g[i] + 0.59 * g[i + 1] + 0.11 * g[i + 2], false, id); }
  const g = tile(key, step, id), i = ((y & 255) * 256 + (x & 255)) * 4, c = [g[i], g[i + 1], g[i + 2]], bare = key === 'dirt' || key === 'path', l = 0.3 * c[0] + 0.59 * c[1] + 0.11 * c[2];
  if (season === 'autumn' && !bare) return [l * 1.10 + 6, l, l * 0.60]; return season === 'winter' ? snowed(l, bare, id) : c;
}
function snowed(l, bare, id) { const s = SKY[id], m = Math.min(1, 0.30 + 0.52 * s.sunI + 0.30 * s.skyI) * (bare ? 0.92 : 1); return [(214 + l * 0.16) * m, (224 + l * 0.14) * m, (232 + l * 0.12) * m + 8 * (1 - m)]; }
function scene(o) {
  const im = L.img(o.w, o.h), sh = new Uint8Array(o.w * o.h), sky = SKY[o.sky];
  for (let y = 0; y < o.h; y++) for (let x = 0; x < o.w; x++) { const [k, st] = o.mat(x, y), c = groundPx(k, st, o.sky, o.season, x, y), d = (y * o.w + x) * 4; im.rgba[d] = c[0]; im.rgba[d + 1] = c[1]; im.rgba[d + 2] = c[2]; im.rgba[d + 3] = 255; }
  const mark = (X, Y, v) => { if (X >= 0 && Y >= 0 && X < o.w && Y < o.h && v > sh[Y * o.w + X]) sh[Y * o.w + X] = v; };
  for (const it of o.items) if (it.shadow) it.shadow(mark, sky);
  for (let i = 0; i < sh.length; i++) if (sh[i]) { const f = [1, 0.90, 0.78, 0.64][sh[i]], k = 1 - (1 - f) * (sh[i] === 1 ? 1 : Math.min(1, 0.4 + sky.sunI)); im.rgba[i * 4] *= k * 0.98; im.rgba[i * 4 + 1] *= k; im.rgba[i * 4 + 2] *= Math.min(1, k * 1.05); }
  for (const it of o.items.slice().sort((a, b) => a.y - b.y)) it.draw(im, sky); return im;
}
/* the game's own tone drift (PlantClump_StPeters.asset: ToneSteps, patches of 11 m), so that a field is not one flat tint */
const TONE = [[1.09, 1.05, 0.88], [1.04, 1.02, 0.95], [1, 1, 1], [0.94, 0.97, 0.95], [0.86, 0.92, 0.92]];
const nz = (x, y, s) => { const h = (i, j) => { let n = Math.imul(i * 374761393 + j * 668265263 + s * 1274126177, 1103515245); n ^= n >>> 15; n = Math.imul(n, 2246822519); return ((n ^ n >>> 13) >>> 0) / 4294967296; }, i = Math.floor(x), j = Math.floor(y), e = (t) => t * t * (3 - 2 * t), u = e(x - i), v = e(y - j); return (h(i, j) * (1 - u) + h(i + 1, j) * u) * (1 - v) + (h(i, j + 1) * (1 - u) + h(i + 1, j + 1) * u) * v; };
const toneAt = (x, y) => TONE[Math.max(0, Math.min(4, Math.floor((nz(x / 190 + 7, y / 122 + 3, 5) * 1.2 - 0.10) * 5)))];
const plant = (rig, key, x, y, o, snow, tone) => ({ y,
  draw(im, sky) { const f = rig.frame(key, o); const px = rig.relight(f, snow ? Object.assign({}, sky, { snow }) : sky); if (tone) for (let i = 0; i < px.length; i += 4) { px[i] *= tone[0]; px[i + 1] *= tone[1]; px[i + 2] *= tone[2]; } L.blit(im, { w: f.v.w, h: f.v.h, rgba: px }, Math.round(x) - f.mdl.pivot.x, Math.round(y) - f.mdl.pivot.y); },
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
  /* the field: its far side is a ragged line with grass running out beyond it; heights drift in patches some metres wide,
     and beside the lane and the path only the lowest grass stands, thinned toward the bare ground */
  const back = (x) => 84 + (nz(x / 62, 3, 11) - 0.5) * 52 + (nz(x / 23, 9, 12) - 0.5) * 16, low = (x, y) => nz(x / 88 + 20, y / 50 + 4, 13), put = (g, x, y) => G(g, x, y, Math.floor(r() * 4));
  for (let y = 40; y < H + 14; y += 7.5) for (let x = -20 + r() * 46; x < W + 20; x += 33 + r() * 15) {
    const X = x + (r() - 0.5) * 10, Y = y + (r() - 0.5) * 5, q = r(); if (onLane(X, Y - 4, 4) || onLane(X - 20, Y - 4, 3) || onLane(X + 20, Y - 4, 3) || onPath(X, Y - 5, 26)) continue;
    const far = Y - back(X); if (far < -24) continue; if (far < 8) { if (q < 0.42 + (far + 24) * 0.013) put('MeadowGrass.edgeback', X, Y); continue; }
    const pd = Y < lane(X) - half(X) ? X - pathX(Y - 6) : 999; if (Math.abs(pd) < 44) { if (q < 0.7) put(pd > 0 ? 'MeadowGrass.edgeleft' : 'MeadowGrass.edgeright', X, Y); continue; }
    const ld = Math.min(Math.abs(Y - lane(X)) - half(X), 99), near = S.some(q => !isGrass(q.g) && Math.abs(q.x - X) < R.groupByKey[q.g].w[q.v] * 16 + 14 && Y > q.y - 6 && Y < q.y + 20), up = near ? 0 : Math.min(ld / 90, far / 44, Math.abs(pd) / 90) * 0.62 + (low(X, Y) - 0.5) * 1.5 + 0.12;
    put(up < 0.36 ? (q < 0.3 ? 'MeadowGrass.shortflowers' : 'MeadowGrass.short') : up < 0.66 ? (q < 0.22 ? 'MeadowGrass.middleflowers' : 'MeadowGrass.middle') : 'Timothy.tall', X, Y);
  }
  for (let x = -10; x < W; x += 46 + r() * 40) if (!onPath(x, verge(x) - 2, 24)) put('MeadowGrass.edgefront', x, verge(x) + 5);
  return S;
}
/* rig 5.1 on the same spots: a group spot gets that species' singles at the game's spacing, a grass spot now and then a tuft
   (most tufts were taken out of the game) */
function laneScene(which, season, sky, ground, extra) {
  const r = rng(7), snow = season === 'winter' ? 0.35 : 0, items = [tree('WhiteBirch', 520, 196, season, 1), man(300, Math.round(lane(300) + 4), 4), man(Math.round(pathX(236)), 236, 0), man(588, 168, 4), ...(extra || [])];
  for (const s of spots()) {
    if (which === 'new') { items.push(plant(R, s.g, s.x, s.y, { season, variant: s.v }, snow, toneAt(s.x, s.y))); continue; }
    const main = s.g.split('.')[0], w = R.groupByKey[s.g].w[s.v] * 32, one = (x, y, v) => items.push(plant(P, main, x, y, { season, stage: 'mature', variant: v % 4 }, snow, toneAt(x, y)));
    if (isGrass(s.g)) { if (r() < 0.13) one(s.x, s.y, s.v); continue; } const n = Math.max(2, Math.round(w / P.byKey[main].w / 1.25)); for (let j = 0; j < n; j++) one(s.x + ((j + 0.5) / n - 0.5) * w + (r() - 0.5) * 6, s.y - r() * 14, s.v + j);
  }
  return scene({ w: W, h: H, sky, season, mat: (x, y) => onLane(x, y) ? ['dirt', 1] : onPath(x, y) ? ['path', 1] : ground === 10 ? ['grass10', onLane(x, y, 7) || onPath(x, y, 9) ? 0 : nz(x / 70 + 3, y / 46 + 8, 21) < 0.36 ? 2 : 1] : ['grass', 1], items });
}
/* land-animals-1: an animal's cell in the scene.  The tint is a stand-in for the game's day light: strength from sun and sky, colour
   from the key light.  The dark patch under it stands in for the shadow the game casts; no sheet carries one. */
const hex = (h) => [1, 3, 5].map(i => parseInt(h.slice(i, i + 2), 16) / 255);
function tint(sky) { const m = Math.min(1.04, 0.30 + 0.52 * sky.sunI + 0.30 * sky.skyI), k = hex(sky.kc), a = hex(sky.ac), w = sky.ka * 0.75, u = sky.sunI < 0.4 ? 0.45 : 0.12; return [0, 1, 2].map(i => m * (1 - w + w * k[i]) * (1 - u + u * (0.45 + a[i]))); }
const beast = (rig, dir, o, x, y, r) => ({ y, draw(im, sky) { const px = o.px || rig.render(dir, o), t = tint(sky), q = new Uint8ClampedArray(px); for (let i = 0; i < q.length; i += 4) for (let c = 0; c < 3; c++) q[i + c] *= t[c]; const W0 = rig.W, H0 = rig.H; for (let j = 0; j < H0; j++) for (let i = 0; i < W0; i++) { const s = (j * W0 + i) * 4, X = x - rig.pivot.x + i, Y = y - rig.pivot.y + j; if (!q[s + 3] || X < 0 || Y < 0 || X >= im.w || Y >= im.h) continue; const d = (Y * im.w + X) * 4, a2 = q[s + 3] / 255; for (let c = 0; c < 3; c++) im.rgba[d + c] = q[s + c] * a2 + im.rgba[d + c] * (1 - a2); } },
  shadow(mark, sky) { if (o.wet || r === 0) return; const L0 = r || 9, th = dir * Math.PI / 4; for (let j = -L0; j <= L0; j++) for (let i = -L0 - 2; i <= L0 + 2; i++) { const a = i * Math.sin(th) - j / 0.643 * Math.cos(th), b = i * Math.cos(th) + j / 0.643 * Math.sin(th); if (a * a / (L0 * L0) + b * b / 9 <= 1) mark(x + i + 1, y + j, 2); } } });
module.exports = { beast, tint, has10, toneAt, nz, L, R, P, T, C, SKY, rng, scene, plant, tree, man, laneScene, groundPx, ROOT };
