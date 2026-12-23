#!/usr/bin/env node
// Tree rig pass 6: the light golden file, written by the rig's own reference lighter (TreeRig6.light()), for
// TreePass6DrawTests to hold HiddenHarbours.Art.TreeSteppedLightMath (and so Include/TreeSteppedLight.hlsl) to.
// No Unity.
//
//   node tools/tree-pass-6/light-golden.mjs           write Assets/Tests/EditMode/Fixtures/TreePass6LightGolden.txt
//   node tools/tree-pass-6/light-golden.mjs --check   write nothing; exit 1 if the file would differ
//
// Each mature tree (variant 0) in each shape is lit under six skies and, under two of them, at 0.8 snow cover. A
// fixed stride picks foliage and twig pixels; each line carries the pixel's sheet bytes as the game reads them
// (normal, form, snow), its float normal, and the rig's answer: the band before the tone step (light().base),
// and, for a leaf not under snow, the final band (light().band). Bark is left out: the rig's neighbourhood
// passes (one band at a time, the sun side) change it, and the per-pixel lighter does not have them.
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const ROOT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..', '..');
const RIGS = path.join(ROOT, 'docs/art/rigs');
const OUT = 'Assets/Tests/EditMode/Fixtures/TreePass6LightGolden.txt';
const PER_FRAME = 24;
const PER_FRUIT = 8;
const check = process.argv.includes('--check');

for (const f of ['weatherSky.js', 'treeIsoRig4.js', 'treeMaps4.js', 'treeIsoRig6.js'])
  (0, eval)(fs.readFileSync(path.join(RIGS, f), 'utf8'));
const R = globalThis.TreeRig6;

// sun direction: compass azimuth (degrees from north, clockwise) and elevation, as TreeRig6.dirOf takes them
const sky = (name, az, el, sunI, skyI, snow) => { const w = R.dirOf(az, el); return { name, sunW: w, sunV: R.toView(w), sunI, skyI, snow }; };
const SKIES = [
  sky('afternoon', 290, 55, 1, 0.6, true),
  sky('noon', 180, 62, 1, 0.65, false),
  sky('dawn', 95, 9, 0.55, 0.35, false),
  sky('sunset', 262, 6, 0.6, 0.3, false),
  sky('overcast', 200, 40, 0.15, 0.55, false),
  sky('night', 200, 30, 0, 0.18, true),
];
const f6 = (v) => (Math.abs(v) < 5e-7 ? 0 : v).toFixed(6);
const L = ['# Tree rig pass 6: TreeRig6.light() bands for sampled pixels. Written by tools/tree-pass-6/light-golden.mjs',
  '# from docs/art/rigs/treeIsoRig6.js; regenerate, do not hand-edit. Normals and light directions are view space, y UP.',
  '# sky <name> <lx> <ly> <lz> <sunI> <skyI>',
  '# species <Key> <paleBark 0|1>',
  '# px <Key> <shape> <sky> <snow> <nR> <nG> <nB> <nA> <fR> <fG> <fB> <fA> <snowByte> <nx> <ny> <nz> <base> <band or -1>'];
for (const s of SKIES) L.push(['sky', s.name, f6(s.sunV[0]), f6(-s.sunV[1]), f6(s.sunV[2]), s.sunI, s.skyI].join(' '));
for (const sp of R.SPECIES.slice().sort((a, b) => a.key < b.key ? -1 : 1)) {
  const key = sp.key;
  L.push(['species', key, sp.paleBark ? 1 : 0].join(' '));
  for (const shape of sp.shapes) {
    const fr = R.frame(key, { stage: 'mature', shape, variant: 0, sway: 0 });
    const normal = R.channel(fr, 'normal'), form = R.channel(fr, 'form');
    const cand = [], fruit = [];
    for (let i = 0; i < fr.w * fr.h; i++) {
      if (fr.part[i] < 0) continue;
      const mat = fr.mat[i];
      if (mat === R.MAT.FOL_A || mat === R.MAT.FOL_B || mat === R.MAT.TWIG) cand.push(i);
      else if (mat === R.MAT.FRUIT) fruit.push(i);
    }
    const stride = Math.max(1, Math.floor(cand.length / PER_FRAME));
    const picks = []; for (let k = 0; k < cand.length && picks.length < PER_FRAME; k += stride) picks.push(cand[k]);
    // the apple's fruit, lit as the leaf mass it hangs in: a few of its pixels too (no other species has one)
    const fStride = Math.max(1, Math.floor(fruit.length / PER_FRUIT));
    for (let k = 0, n = 0; k < fruit.length && n < PER_FRUIT; k += fStride, n++) picks.push(fruit[k]);
    for (const s of SKIES) for (const snow of (s.snow ? [0, 0.8] : [0])) {
      const out = R.light(fr, s, { snow });
      for (const i of picks) {
        const q = i * 4, fol = fr.mat[i] !== R.MAT.TWIG;
        const snowed = snow > 0 && fr.snow[i] <= Math.round(snow * 254);
        L.push(['px', key, shape, s.name, snow, normal[q], normal[q + 1], normal[q + 2], normal[q + 3],
          form[q], form[q + 1], form[q + 2], form[q + 3], fr.snow[i],
          f6(fr.nv[i * 3]), f6(-fr.nv[i * 3 + 1]), f6(fr.nv[i * 3 + 2]),
          out.base[i], fol && !snowed ? out.band[i] : -1].join(' '));
      }
    }
    if (R.clearCache) R.clearCache();
  }
}
const text = L.join('\n') + '\n';
const prev = fs.existsSync(path.join(ROOT, OUT)) ? fs.readFileSync(path.join(ROOT, OUT), 'utf8').replace(/\r\n/g, '\n') : null;
if (check) {
  if (prev !== text) { console.error('light golden DRIFT: ' + OUT); process.exit(1); }
  console.log('light golden: no drift (' + (L.length - 5 - SKIES.length) + ' rows)');
} else if (prev !== text) {
  fs.writeFileSync(path.join(ROOT, OUT), text);
  console.log('wrote ' + OUT + ' (' + L.length + ' lines)');
} else console.log('light golden unchanged');
