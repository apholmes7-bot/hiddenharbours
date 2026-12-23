// Shared by the pass 7 sheets: loads both rigs, draws a tree on its ground with its shadow, and composes a scene of
// trees, a house and people at one scale (32 px a metre; trees at 0.6 of true height, as the game draws them).
// Node 18+, no packages.
'use strict';
const fs = require('fs'), path = require('path'), vm = require('vm'), L = require('./lib.js');
const KIT = path.resolve(__dirname, '..'), RIGS = path.resolve(KIT, '..', 'rigs');
const load = (f) => vm.runInThisContext(fs.readFileSync(path.join(RIGS, f), 'utf8'), { filename: f });
load('weatherSky.js'); load('treeIsoRig7.js');
let r6 = null; const rig6 = () => { if (!r6) { for (const f of ['treeIsoRig4.js', 'treeMaps4.js', 'treeIsoRig6.js']) load(f); r6 = globalThis.TreeRig6; } return r6; };
const R = globalThis.TreeRig7, WS = globalThis.WeatherSky;
const GROUND = [86, 122, 72], SNOWG = [207, 221, 225];
const SKIES = { dawn: WS.at({ time: 5.9 }), noon: WS.at({ time: 11.5 }), afternoon: WS.at({ time: 14 }), sunset: WS.at({ time: 19.2 }), storm: WS.at({ time: 14, cloud: 1, rain: 0.8 }), overcast: WS.at({ time: 13, cloud: 1 }), night: WS.at({ time: 22.75 }) };
const lit = (sky, c) => { const m = R.lightColours(sky)[2]; return c.map((v, i) => Math.min(255, Math.round(v * m[i]))); };
const shade = (g) => g.map((c, i) => Math.round(c * [0.50, 0.56, 0.66][i]));
const frameOf = (rig, key, o) => rig.PASS === 6 ? rig.frame(key, Object.assign({ stage: 'mature' }, o)) : o.step && !['full', 'none'].includes(o.step) ? rig.twoPicture(key, o) : rig.frame(key, o);
// what casts: at a leaf step of the two-picture year, the full or the bare picture (the rig's LEAF_STEPS say which)
const casterOf = (rig, key, o, fr) => o.step && !['full', 'none'].includes(o.step) ? rig.frame(key, { habit: o.habit, variant: o.variant, shape: rig.leafStep(o.step).shadow }) : fr;
// the tree's shadow on flat ground, px that are already shaded stay as they are
function shadow(im, rig, fr, sky, fx, fy, mask, over) {
  const c = rig.castShadow(fr, sky.sunI < 0.15 ? { sunW: [0, 0, -1] } : sky);
  for (let y = 0; y < c.h; y++) for (let x = 0; x < c.w; x++) { if (!c.a[y * c.w + x]) continue; const X = fx + c.x0 + x, Y = fy + c.y0 + y; if (X < 0 || Y < 0 || X >= im.w || Y >= im.h) continue; const k = Y * im.w + X; if (mask[k]) continue; mask[k] = 1; const d = k * 4; const s = shade([im.rgba[d], im.rgba[d + 1], im.rgba[d + 2]]); im.rgba[d] = s[0]; im.rgba[d + 1] = s[1]; im.rgba[d + 2] = s[2]; }
}
const boxOf = (fr) => { let x0 = fr.w, x1 = -1, y0 = fr.h, y1 = -1; for (let i = 0; i < fr.w * fr.h; i++) if (fr.part[i] >= 0) { const x = i % fr.w, y = (i / fr.w) | 0; if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; } return { x0, x1, y0, y1 }; };
// the leaves on the ground under a tree at its leaf step, in the row the tree wears late in autumn; none under a full crown
const fallen = (im, it, sky, x, y) => { if (!it.litter || (it.rig || R) !== R || !R.LITTER[it.key]) return; const fr = R.litterAt(it.key, { step: it.step || 'full', snow: it.snow }); L.blit(im, { w: fr.w, h: fr.h, rgba: R.light(fr, sky, { state: fr.state, u: it.u }) }, x - fr.pivot[0], y - fr.pivot[1]); };
// one tree on its own patch of ground: item = { rig, key, habit, variant, state, snow, u }
function plate(it, sky, o) {
  o = o || {}; const rig = it.rig || R, fr = frameOf(rig, it.key, it), b = boxOf(fr), pad = o.pad == null ? 14 : o.pad, up = o.h ? o.h - 18 : fr.pivot[1] - b.y0 + 8, g = lit(sky, it.snow ? SNOWG : GROUND);
  const lx = Math.max(pad, (o.half || 0) - (0)), left = o.half || (fr.pivot[0] - b.x0 + pad), right = o.half || (b.x1 - fr.pivot[0] + pad), im = L.img(left + right, up + (o.below || 18), g), mask = new Uint8Array(im.w * im.h);
  fallen(im, it, sky, left, up); shadow(im, rig, fr, sky, left, up, mask); L.blit(im, { w: fr.w, h: fr.h, rgba: rig.light(fr, sky, { state: it.state, snow: it.snow || 0, u: it.u, lamps: it.lamps }) }, left - fr.pivot[0], up - fr.pivot[1]); return im;
}
// HOUSE and PEOPLE, drawn by their own rigs in their own afternoon light, then graded by the sky's middle band
let H = null, C = null;
const house = (dir, o) => { if (!H) { load('houseIsoRig.js'); H = globalThis.HouseIso; } return { w: H.W, h: H.H, rgba: H.render(dir, o), px: H.pivot.x, py: H.pivot.y }; };
const person = (key, dir, clip, frame) => { if (!C) { load('character/rig12/Art/characterIsoRig12.js'); load('character/rig12/Art/characterIsoRig12.poses.js'); C = globalThis.CharacterIso12; } const r = C.render({ build: key, dir, clip: clip || 'idle', frame: frame || 0 }); return { w: C.W, h: C.H, rgba: r.rgba, px: 40, py: 90 }; };
const NIGHTK = (sky) => { const m = R.lightColours(sky)[2]; return m; };
// SCENE: { w, h, ground(x, y) -> rgb, items: [{ x, y, tree | sprite }] } sorted by y, all shadows first
function scene(o, sky) {
  const im = L.img(o.w, o.h, [0, 0, 0]); for (let y = 0; y < o.h; y++) for (let x = 0; x < o.w; x++) { const c = lit(sky, o.ground(x, y)), d = (y * o.w + x) * 4; im.rgba[d] = c[0]; im.rgba[d + 1] = c[1]; im.rgba[d + 2] = c[2]; im.rgba[d + 3] = 255; }
  const items = o.items.slice().sort((a, b) => a.y - b.y || a.x - b.x), mask = new Uint8Array(o.w * o.h);
  for (const it of items) if (it.tree) fallen(im, it.tree, sky, it.x, it.y);
  for (const it of items) if (it.tree) { it.fr = frameOf(it.tree.rig || R, it.tree.key, it.tree); shadow(im, it.tree.rig || R, casterOf(it.tree.rig || R, it.tree.key, it.tree, it.fr), sky, it.x, it.y, mask); }
  for (const it of items) if (it.box && sky.sunI > 0.15) { const sh = R.shearOf(sky) || [0, 0], hh = it.box.h; for (let q = 0; q <= hh; q++) for (let k = 0; k <= it.box.n; k++) { const t = k / it.box.n, X = Math.round(it.x + it.box.x0 + (it.box.x1 - it.box.x0) * t + q * sh[0]), Y = Math.round(it.y + it.box.y0 + (it.box.y1 - it.box.y0) * t + q * sh[1]); if (X < 0 || Y < 0 || X >= o.w || Y >= o.h) continue; const i = Y * o.w + X; if (mask[i]) continue; mask[i] = 1; const d = i * 4, s = shade([im.rgba[d], im.rgba[d + 1], im.rgba[d + 2]]); for (let c = 0; c < 3; c++) im.rgba[d + c] = s[c]; } }
  for (const it of items) {
    if (it.tree) { const rig = it.tree.rig || R; L.blit(im, { w: it.fr.w, h: it.fr.h, rgba: rig.light(it.fr, sky, { state: it.tree.state, snow: it.tree.snow || 0, u: it.tree.u }) }, it.x - it.fr.pivot[0], it.y - it.fr.pivot[1]); }
    else { const s = it.sprite, m = NIGHTK(sky), g = new Uint8ClampedArray(s.rgba.length); for (let i = 0; i < g.length; i += 4) { g[i] = s.rgba[i] * m[0]; g[i + 1] = s.rgba[i + 1] * m[1]; g[i + 2] = s.rgba[i + 2] * m[2]; g[i + 3] = s.rgba[i + 3]; } L.blit(im, { w: s.w, h: s.h, rgba: g }, it.x - s.px, it.y - s.py); }
  }
  return im;
}
module.exports = { L, R, WS, KIT, RIGS, rig6, GROUND, SNOWG, SKIES, lit, shade, frameOf, shadow, plate, house, person, scene, boxOf };
