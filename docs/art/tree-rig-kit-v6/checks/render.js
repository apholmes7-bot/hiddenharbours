#!/usr/bin/env node
// Tree kit proof sheets, pass 6 — Node 18+, no packages. Run from anywhere:
//   node checks/render.js              every proof sheet → proofs/<name>.png and proofs/<name>-4x.png
//   node checks/render.js light        just those (light · seasons · shadow · hillside · channels · stages)
//   node checks/render.js audit        the pass 4 audit sheets → audit/ (the live rig, drawn by its own code)
//   node checks/render.js bark         bark before | after, 3x, noon and sunset (reads the before rig from git)
// Every lit pixel is drawn by TreeRig6.light(), the reference lighter, from the baked channels' values.
'use strict';
const fs = require('fs'), path = require('path'), L = require('./lib.js');
const KIT = path.resolve(__dirname, '..'), RIGS = path.resolve(KIT, '..', 'rigs');
for (const f of ['weatherSky.js', 'treeIsoRig4.js', 'treeMaps4.js', 'treeIsoRig6.js']) (0, eval)(fs.readFileSync(path.join(RIGS, f), 'utf8'));
const R = globalThis.TreeRig6, WS = globalThis.WeatherSky;
const GROUND = [86, 122, 72], SNOWG = [207, 221, 225], DARK = [40, 40, 48];
// a 4x copy for every sheet small enough to be worth one (a ten-species sheet at 4x is tens of thousands of px)
const BIG_MAX = 2400;
const out = (name, im, big) => { L.save(path.join(KIT, name + '.png'), im); const f4 = path.join(KIT, name + '-4x.png');
  if (big !== false && im.w <= BIG_MAX && im.h <= BIG_MAX) L.save(f4, L.up(im, 4)); else if (fs.existsSync(f4)) fs.unlinkSync(f4); console.log(name, im.w + 'x' + im.h); };
const SKIES = {
  dawn: WS.at({ time: 5.9 }), noon: WS.at({ time: 11.5 }), afternoon: WS.at({ time: 14 }), sunset: WS.at({ time: 19.2 }),
  storm: WS.at({ time: 14, cloud: 1, rain: 0.8 }), overcast: WS.at({ time: 13, cloud: 1 }), night: WS.at({ time: 22.75 }),
};
const groundOf = (sky, base) => { const m = R.lightColours(sky)[2]; return (base || GROUND).map((c, i) => Math.min(255, Math.round(c * m[i]))); };
const shadeOf = (g, sky) => g.map((c, i) => Math.round(c * [0.50, 0.56, 0.66][i]));
// one tree on its own patch of ground, lit, with its shadow (the engine's way: the silhouette sheared from the foot)
function plate(key, o, sky, lo) {
  lo = lo || {}; const fr = R.frame(key, o), g = groundOf(sky, lo.ground), padX = lo.padX == null ? 30 : lo.padX, padB = lo.padB == null ? 26 : lo.padB;
  const im = L.img(fr.w + 2 * padX, fr.h + padB, g), ox = padX, oy = 0;
  if (lo.shadow !== false) drawShadow(im, fr, sky, ox + fr.pivot[0], oy + fr.pivot[1], shadeOf(g, sky));
  if (lo.lamp) drawLamp(im, ox + fr.pivot[0] + lo.lamp.east * R.PPU, oy + fr.pivot[1] + lo.lamp.south * R.PPU * R.SE, g);
  L.blit(im, { w: fr.w, h: fr.h, rgba: R.light(fr, sky, Object.assign({}, lo.light, lo.lamp ? { lamps: [lo.lamp] } : null)) }, ox, oy);
  return im;
}
function albedoPlate(key, sky) {   // the unlit colour sheet on the same ground, no shadow
  const fr = R.frame(key, { stage: 'mature', variant: 0, state: 'summer' }), g = groundOf(sky, GROUND), im = L.img(fr.w + 60, fr.h + 26, g);
  L.blit(im, { w: fr.w, h: fr.h, rgba: R.channel(fr, 'albedo') }, 30, 0); return im;
}
function drawShadow(im, fr, sky, fx, fy, tone) {
  const dim = sky.sunI < 0.15, c = R.castShadow(fr, dim ? { sunW: [0, 0, -1] } : sky);
  for (let y = 0; y < c.h; y++) for (let x = 0; x < c.w; x++) { if (!c.a[y * c.w + x]) continue; const X = fx + c.x0 + x, Y = fy + c.y0 + y; if (X < 0 || Y < 0 || X >= im.w || Y >= im.h) continue; const d = (Y * im.w + X) * 4; im.rgba[d] = tone[0]; im.rgba[d + 1] = tone[1]; im.rgba[d + 2] = tone[2]; }
}
function drawLamp(im, x, y, g) {   // a post, a lit head, and a flat two-step pool on the ground
  x = Math.round(x); y = Math.round(y);
  for (const [rx, k] of [[70, 1.35], [38, 1.8]]) for (let dy = -Math.round(rx * R.SE); dy <= Math.round(rx * R.SE); dy++) for (let dx = -rx; dx <= rx; dx++) { if (dx * dx / (rx * rx) + dy * dy / (rx * rx * R.SE * R.SE) > 1) continue; const X = x + dx, Y = y + dy; if (X < 0 || Y < 0 || X >= im.w || Y >= im.h) continue; const d = (Y * im.w + X) * 4; im.rgba[d] = Math.min(255, g[0] * k * 1.25); im.rgba[d + 1] = Math.min(255, g[1] * k * 1.05); im.rgba[d + 2] = Math.min(255, g[2] * k * 0.8); }
  for (let h = 0; h < 78; h++) for (let dx = -1; dx <= 0; dx++) { const X = x + dx, Y = y - h; if (X < 0 || Y < 0 || X >= im.w || Y >= im.h) continue; const d = (Y * im.w + X) * 4; im.rgba[d] = 36; im.rgba[d + 1] = 30; im.rgba[d + 2] = 28; }
  for (let dy = -84; dy <= -78; dy++) for (let dx = -3; dx <= 2; dx++) { const X = x + dx, Y = y + dy; if (X < 0 || Y < 0 || X >= im.w || Y >= im.h) continue; const d = (Y * im.w + X) * 4; im.rgba[d] = 255; im.rgba[d + 1] = 214; im.rgba[d + 2] = 141; }
}
const BARK_BEFORE = '0cf19795';   // the commit the bark sheet's "before" column is drawn from (the loud grain)
const LAMP = { east: 2, south: 0.4, up: 2.5, range: 7, colour: '#ffb964', intensity: 1.15 };
const KEYS3 = ['RedSpruce', 'RedMaple', 'Tamarack'], KEYS = R.SPECIES.map(s => s.key);
const FOREST = KEYS.filter(k => !R.byKey[k].form4);   // the hillsides are woods: pass 4's ten (the dooryard apple stays in the dooryard)
const STATE_SHEETS = ['bare', 'leafout', 'blossom', 'summer', 'fruit', 'peak', 'fall', 'snow'];   // the states the stages and variants sheets are drawn in

const SHEETS = {
  // each species under dawn, noon, sunset, overcast storm, moonlit night, and night with one warm lamp 2 m east (head
  // 2.5 m up); a tree that sheds its leaves also bare under that lamp, so its trunk and twigs in reach show lit
  light() {
    const rows = KEYS.map(k => { const o = { stage: 'mature', variant: 0, state: 'summer' };
      const cells = ['dawn', 'noon', 'sunset', 'storm', 'night'].map(n => plate(k, o, SKIES[n], { padX: 44 }));
      cells.push(plate(k, o, SKIES.night, { padX: 44, lamp: LAMP }));
      if (!R.byKey[k].evergreen) cells.push(plate(k, Object.assign({}, o, { state: 'bare' }), SKIES.night, { padX: 44, lamp: LAMP, light: { state: 'bare' } }));
      return L.row(cells, DARK, 2); });
    out('proofs/light', L.stack(rows, DARK));
  },
  // one tree living through a year: every state, the turn half way, and snow
  seasons() {
    const strip = (k, list) => L.row(list.map(([o, lo]) => plate(k, Object.assign({ stage: 'mature', variant: 0 }, o), SKIES.afternoon, Object.assign({ padX: 6, padB: 14 }, lo))), DARK, 2);
    const T = (from, to, turn) => [{ state: from }, { light: { state: from, from, to, turn } }];
    const PV = (k) => (R.byKey[k].peaks || []).map((_, v) => [{ state: 'peak' }, { light: { u: { variant: v + 1 } } }]);   // the other peak colours a tree may take
    out('proofs/seasons', L.stack([
      strip('RedMaple', [[{ state: 'bare' }], [{ state: 'bud' }], T('bud', 'leafout', 0.5), [{ state: 'leafout' }], [{ state: 'summer' }], T('summer', 'peak', 0.35), T('summer', 'peak', 0.7), [{ state: 'peak' }], ...PV('RedMaple'), [{ state: 'fall' }], [{ state: 'bare' }, { light: { snow: 0.6 }, ground: SNOWG }]]),
      strip('Tamarack', [[{ state: 'bare' }], [{ state: 'leafout' }], [{ state: 'summer' }], T('summer', 'peak', 0.35), T('summer', 'peak', 0.7), [{ state: 'peak' }], [{ state: 'fall' }], [{ state: 'bare' }, { light: { snow: 0.6 }, ground: SNOWG }]]),
      strip('RedSpruce', [[{ state: 'summer' }], T('summer', 'flush', 0.5), [{ state: 'flush' }], [{ state: 'summer' }, { light: { snow: 0.26 }, ground: SNOWG }], [{ state: 'summer' }, { light: { snow: 0.55 }, ground: SNOWG }], [{ state: 'summer' }, { light: { snow: 0.9 }, ground: SNOWG }]]),
    ].concat(KEYS.filter(k => KEYS3.indexOf(k) < 0).map(k => {   // the seven added later: each state of the year in order, the turn half way, then snow
      const Y = R.byKey[k].year, list = [];
      Y.forEach(([st], i) => { const nx = Y[i + 1]; list.push([{ state: st }]); if (st === 'peak') list.push(...PV(k)); if (nx && nx[0] !== st && R.STATES[nx[0]].shape === R.STATES[st].shape) list.push(T(st, nx[0], 0.5)); });
      list.push([{ state: R.byKey[k].evergreen ? 'summer' : 'bare' }, { light: { snow: 0.6 }, ground: SNOWG }]);
      if (R.byKey[k].winterLeaves) list.push([{ state: 'bare', stage: 'pole' }, { light: { snow: 0.6 }, ground: SNOWG }]);   // a pole oak holds a few leaves all winter
      return strip(k, list); })), DARK));
  },
  // the ground shadow at high, mid and low sun; every species, full and bare
  shadow() {
    const suns = [WS.at({ time: 11.5 }), WS.at({ time: 16.5 }), WS.at({ time: 18.6 })];
    const rows = KEYS.flatMap(k => R.byKey[k].evergreen ? [[k, 'summer']] : [[k, 'summer'], [k, 'bare']]).map(([k, st]) =>
      L.row(suns.map(s => plate(k, { stage: 'mature', variant: 0, state: st }, s, { padX: 230, padB: 60 })), DARK, 2));
    out('proofs/shadow', L.stack(rows, DARK));
  },
  // forty mixed trees on plain mid-green, four times
  hillside() {
    const rng = (() => { let a = 20261207; return () => { a |= 0; a = a + 0x6D2B79F5 | 0; let t = Math.imul(a ^ a >>> 15, 1 | a); t = t + Math.imul(t ^ t >>> 7, 61 | t) ^ t; return ((t ^ t >>> 14) >>> 0) / 4294967296; }; })();
    const W = 1600, H = 900, trees = [];
    for (let i = 0; i < 40; i++) { const gx = i % 8, gy = (i / 8) | 0, r = rng();
      trees.push({ key: FOREST[(rng() * FOREST.length) | 0], stage: r < 0.55 ? 'mature' : r < 0.8 ? 'pole' : r < 0.93 ? 'young' : 'sapling', variant: (rng() * 4) | 0, u: rng(),
        x: Math.round(100 + gx * 200 + (rng() - 0.5) * 130), y: Math.round(300 + gy * 140 + (rng() - 0.5) * 90) }); }
    trees.sort((a, b) => a.y - b.y);
    const near = trees.filter(t => t.stage === 'mature' && t.key === 'RedSpruce' && t.x > 300 && t.x < 1200 && t.y > 450)[0] || trees[20];
    const lampAt = { x: near.x + 2 * R.PPU, y: near.y + 10 };
    const scene = (name, sky, day, opt) => {
      opt = opt || {}; const g = groundOf(sky, opt.ground), im = L.img(W, H, g), sh = shadeOf(g, sky), frames = [];
      for (const t of trees) { const s = R.seasonAt(t.key, day, t.u); frames.push({ t, s, fr: R.frame(t.key, { stage: t.stage, variant: t.variant, shape: s.shape, snow: opt.snow }) }); }
      for (const f of frames) drawShadow(im, f.fr, sky, f.t.x, f.t.y, sh);
      if (opt.lamp) drawLamp(im, lampAt.x, lampAt.y, g);
      for (const f of frames) {
        const lamps = opt.lamp ? [Object.assign({}, LAMP, { east: (lampAt.x - f.t.x) / R.PPU, south: (lampAt.y - f.t.y) / R.SE / R.PPU })] : null;
        L.blit(im, { w: f.fr.w, h: f.fr.h, rgba: R.light(f.fr, sky, { state: s_(f.s), from: f.s.from, to: f.s.to, turn: f.s.turn, snow: opt.snow, lamps, u: f.t.u }) }, f.t.x - f.fr.pivot[0], f.t.y - f.fr.pivot[1]);
      }
      out('proofs/hillside-' + name, im, false);
    };
    const s_ = (s) => s.state;
    scene('1-midsummer-noon', SKIES.noon, 42);
    scene('2-peak-colour-sunset', SKIES.sunset, 68);
    scene('3-bare-overcast', SKIES.overcast, 92);
    scene('4-snow-night-lamp', SKIES.night, 100, { snow: 0.8, lamp: true });
    scene('5-snow-night-lamp-on-snow', SKIES.night, 100, { snow: 0.8, lamp: true, ground: SNOWG });
    scene('6-the-turn-day-by-day-58', SKIES.afternoon, 58); scene('6-the-turn-day-by-day-62', SKIES.afternoon, 62); scene('6-the-turn-day-by-day-66', SKIES.afternoon, 66);
  },
  // the baked channels beside the lit result
  channels() {
    const rows = KEYS.map(k => { const fr = R.frame(k, { stage: 'mature', variant: 0, shape: 'full' });
      const ims = ['albedo', 'mask', 'normal', 'form', 'snow'].map(c => { const b = R.channel(fr, c); if (c === 'form') for (let i = 0; i < b.length; i += 4) if (b[i + 3]) { b[i + 2] = b[i + 3]; b[i + 3] = 255; } else if (b[i + 2]) b[i + 3] = 255; return { w: fr.w, h: fr.h, rgba: b }; });
      ims.push({ w: fr.w, h: fr.h, rgba: R.light(fr, R.REF_SKY) });
      return L.row(ims, DARK, 4); });
    out('proofs/channels', L.stack(rows, DARK));
  },
  // every stage and every variant in each state of the year: one sheet a state (STATE_SHEETS), a row a species that has
  // that state, afternoon sky, no cast shadow. "snow" is a deciduous tree bare and an evergreen in summer under
  // SNOW_SHEET cover, on snow ground. stages-<state>: sapling young pole mature (variant 1). variants-<state>: mature,
  // variants 0 1 2 3. Then the SWAY sheet: each species' four sway frames (wind 0.8) in summer | bare | snowed, so the
  // bare tree moves less (STATES.bare.wind) and the snowed one least (SNOW_WIND at that cover); an evergreen has no bare.
  // No 4x copies of the per-state sheets: twelve of them would weigh more than the rest of the proofs together.
  stages() {
    const SNOW_SHEET = 0.8, P = { padX: 4, padB: 8, shadow: false };
    const pick = (k, name) => name === 'snow' ? { state: R.byKey[k].evergreen ? 'summer' : 'bare', snow: SNOW_SHEET } : { state: name };
    const lo = (o) => o.snow ? Object.assign({}, P, { light: { snow: o.snow }, ground: SNOWG }) : P;
    for (const name of STATE_SHEETS) {
      const ks = KEYS.filter(k => name === 'snow' || R.byKey[k].states.includes(name)), bg = groundOf(SKIES.afternoon, name === 'snow' ? SNOWG : GROUND);
      out('proofs/stages-' + name, L.stack(ks.map(k => { const o = pick(k, name); return L.row(R.STAGE_KEYS.map(st => plate(k, Object.assign({ stage: st, variant: 1 }, o), SKIES.afternoon, lo(o))), bg, 0); }), DARK), false);
      out('proofs/variants-' + name, L.stack(ks.map(k => { const o = pick(k, name); return L.row([0, 1, 2, 3].map(vv => plate(k, Object.assign({ stage: 'mature', variant: vv }, o), SKIES.afternoon, lo(o))), bg, 0); }), DARK), false);
    }
    const sw = KEYS.map(k => { const grp = (o) => L.row([0, 1, 2, 3].map(f => plate(k, Object.assign({ stage: 'mature', variant: 0, sway: f, wind: 0.8 }, o), SKIES.afternoon, lo(o))), groundOf(SKIES.afternoon, o.snow ? SNOWG : GROUND), 0);
      const su = grp({ state: 'summer' }), ba = R.byKey[k].evergreen ? L.img(su.w, su.h, DARK) : grp({ state: 'bare' });
      return L.row([su, ba, grp(pick(k, 'snow'))], DARK, 6); });
    out('proofs/sway', L.stack(sw, DARK));
  },
  // side by side, one species a row: pass 4 under the preview sky | pass 6 colour sheet (unlit, as baked) | pass 6 under the same sky
  compare(keys, name) {   // pass 4 under the preview sky | pass 6's colour sheet (what is baked: no light in it) | pass 6 under the same sky   // like for like: one sky, one ground, one shadow rule
    const R4 = globalThis.TreeRig4, M4 = globalThis.TreeMaps4, sky = WS.at({ time: 15 }), lo = { ground: GROUND }, g = groundOf(sky, GROUND);
    const rows = (keys || KEYS3).map(k => { const f4 = M4.rest(k, { stage: 'mature', season: 'summer', variant: 0 }), V = f4.v, pv = f4.mdl.pivot, a = L.img(V.w + 60, V.h + 26, g);
      const part = new Int16Array(V.w * V.h).fill(-1); for (let i = 0; i < part.length; i++) if (V.a[i]) part[i] = 0;
      drawShadow(a, { w: V.w, h: V.h, pivot: [pv.x, pv.y], part, parts: [{ kind: 'limb' }], T: { trunkR: f4.mdl.g.trunkR } }, sky, 30 + pv.x, pv.y, shadeOf(g, sky));
      L.blit(a, { w: V.w, h: V.h, rgba: new Uint8ClampedArray(R4.relight(f4, sky)) }, 30, 0);
      return L.row([a, albedoPlate(k, sky), plate(k, { stage: 'mature', variant: 0, state: 'summer' }, sky, lo)], DARK, 6); });
    out('proofs/' + (name || 'compare'), L.stack(rows, DARK));
  },
  // the same sheet for the seven species added after the first three (one row each, conifers then broadleaves)
  compare7() { SHEETS.compare(['BlackSpruce', 'BalsamFir', 'WhitePine', 'WhiteCedar', 'WhiteBirch', 'RedOak', 'TremblingAspen'], 'compare-7'); },
  // BARK, before and after the quiet grain: each species' lower trunk (and the oak's limb bases), mature variant 0,
  // 3x, at noon and at sunset. "Before" is this rig as it stood at BARK_BEFORE (read from git, so the sheet needs the
  // repository); each row: before noon | after noon | before sunset | after sunset. Deciduous trees bare, so limbs show.
  bark() {
    const src = require('child_process').execSync('git show ' + BARK_BEFORE + ':docs/art/rigs/treeIsoRig6.js', { cwd: KIT, maxBuffer: 1 << 26 }).toString();
    (0, eval)(src.replace(/root\.TreeRig6 = /, 'root.TreeRig6Before = ')); const RB = globalThis.TreeRig6Before;
    const CW = 96, CH = 128, crop = (rig, key, sky) => { const sp = rig.byKey[key], st = sp.evergreen ? 'summer' : 'bare', fr = rig.frame(key, { stage: 'mature', variant: 0, state: st });
      const g = groundOf(sky, GROUND), im = L.img(CW, CH, g), l = rig.light(fr, sky, { state: st }), x0 = fr.pivot[0] - CW / 2, y0 = fr.pivot[1] + 4 - CH;
      for (let y = 0; y < CH; y++) for (let x = 0; x < CW; x++) { const X = x + x0, Y = y + y0; if (X < 0 || Y < 0 || X >= fr.w || Y >= fr.h || fr.part[Y * fr.w + X] < 0) continue; const s = (Y * fr.w + X) * 4, d = (y * CW + x) * 4; im.rgba[d] = l[s]; im.rgba[d + 1] = l[s + 1]; im.rgba[d + 2] = l[s + 2]; }
      return L.up(im, 3); };
    const rows = FOREST.map(k => L.row([crop(RB, k, SKIES.noon), crop(R, k, SKIES.noon), crop(RB, k, SKIES.sunset), crop(R, k, SKIES.sunset)], DARK, 6));
    out('proofs/bark-before-after', L.stack(rows, DARK), false);
  },
  // THE LIVE PASS (4), drawn by its own code, for the audit
  audit() {
    for (const f of ['treeIsoRig4.js', 'treeMaps4.js']) (0, eval)(fs.readFileSync(path.join(RIGS, f), 'utf8'));
    const R4 = globalThis.TreeRig4, M4 = globalThis.TreeMaps4, I = (fr, b) => ({ w: fr.v.w, h: fr.v.h, rgba: new Uint8ClampedArray(b) });
    const rest = (k, stage, season, v) => M4.rest(k, { stage, season, variant: v || 0 });
    out('audit/pass4-species-stages-summer', L.stack(R4.SPECIES.map(sp => L.row(R4.STAGE_KEYS.map(st => { const fr = rest(sp.key, st, 'summer'); return I(fr, R4.relight(fr, R4.REF_SKY)); }), GROUND, 6)), GROUND), false);
    const seas = []; for (const k of FOREST) { for (const s of R4.SEASONS) { const fr = rest(k, 'mature', s); seas.push(I(fr, R4.relight(fr, R4.REF_SKY))); } const fr = rest(k, 'mature', 'winter'); seas.push(I(fr, R4.relight(fr, Object.assign({}, R4.REF_SKY, { snow: 0.8 })))); }
    out('audit/pass4-seasons', L.row(seas, GROUND, 6), false);
    const ch = []; for (const k of ['RedSpruce', 'RedMaple']) { const fr = rest(k, 'mature', 'summer'); for (const c of ['unlit', 'lit', 'normal', 'light', 'snow']) ch.push(I(fr, M4.view(fr, c, R4.REF_SKY))); }
    out('audit/pass4-channels', L.row(ch, DARK, 6), false);
    const fr = rest('RedMaple', 'mature', 'summer'), crop = L.img(120, 90, GROUND); L.blit(crop, I(fr, R4.relight(fr, R4.REF_SKY)), -70, -40);
    out('audit/pass4-maple-crown', crop);
    const crop2 = L.img(120, 90, DARK); L.blit(crop2, I(fr, M4.view(fr, 'normal', R4.REF_SKY)), -70, -40); out('audit/pass4-maple-crown-normal', crop2);
  },
};
const args = process.argv.slice(2), names = args.length ? args : Object.keys(SHEETS).filter(n => n !== 'audit');
for (const n of names) { if (!SHEETS[n]) { console.error('no sheet "' + n + '": ' + Object.keys(SHEETS).join(' ')); process.exitCode = 1; continue; } SHEETS[n](); }
