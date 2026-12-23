/* Hidden Harbours, ground pass 10: the checks on the village paving. Bytes only; the game has not been run.

     node docs/art/rigs/ground-10/checkPaths10.js

   Measured on the strips of lib/paths10.js in their own colours, no light on them. OURS (cobble and flagstone) must pass; the road
   kit's own five are measured by the same rule and printed, since the brief asks which are ready; a spoilt copy must fail. */
'use strict';
const X = require('./lib/paths10.js'); X.kit();
const V = globalThis.VillagePaths10, RK = globalThis.RoadKit4, W = X.W, H = X.STRIP_H, NEAR = 25, LONE = 7;
let bad = 0, ran = 0; const must = (ok, s) => { ran++; if (!ok) bad++; console.log((ok ? '  ok    ' : '  FAIL  ') + s); };
function measure(f) {
  const a = f.rgba, key = (i) => a[i * 4] << 16 | a[i * 4 + 1] << 8 | a[i * 4 + 2], out = {};
  for (let k = -1; k < X.STRIPS.length; k++) out[k < 0 ? 'grass' : X.STRIPS[k][0]] = { n: 0, l: 0, lone: 0 };
  for (let y = 1; y < H - 1; y++) for (let x = 1; x < W - 1; x++) { const i = y * W + x, o = out[f.kind[i] < 0 ? 'grass' : X.STRIPS[f.kind[i]][0]], v = key(i); o.n++; o.l += .3 * a[i * 4] + .59 * a[i * 4 + 1] + .11 * a[i * 4 + 2]; if (key(i - 1) !== v && key(i + 1) !== v && key(i - W) !== v && key(i + W) !== v) o.lone++; }
  for (const k in out) { const o = out[k]; o.l /= o.n; o.lone *= 100 / o.n; } return out;
}
const fails = (m, k) => [m[k].lone > LONE && `speckle ${m[k].lone.toFixed(1)} %`, Math.abs(m[k].l - m.grass.l) > NEAR && `${(m[k].l - m.grass.l).toFixed(0)} from the grass in brightness`].filter(Boolean);
const f = X.flat(), m = measure(f);
console.log(`  brightness out of 255 (summer middle grass ${m.grass.l.toFixed(0)}), and texels that match no neighbour (${LONE} % allowed)`);
for (const [k, n] of X.STRIPS) console.log(`  ${n.padEnd(17)}${m[k].l.toFixed(0).padStart(4)}${m[k].lone.toFixed(1).padStart(7)} %   ${V.KINDS[k] ? 'ours' : 'road kit v4'}${fails(m, k).length ? ': ' + fails(m, k).join(', ') : ''}`);
for (const k in V.KINDS) must(!fails(m, k).length, `${k}: no speckle, and within ${NEAR} of the grass${fails(m, k).length ? ': ' + fails(m, k) : ''}`);
must(['shell', 'gravel'].every(k => fails(m, k).length), 'the same rule turns away the kit\'s shell and gravel');
/* spoilt: the pale stone of the earlier test, then dots thrown over the paving */
{ const was = Object.assign({}, V.PALS); for (const k in V.PALS) if (/Grey|Red/.test(k)) V.PALS[k] = ['#b7b1a3', .4, V.PALS[k][2]]; const q = fails(measure(X.flat()), 'flag'); Object.assign(V.PALS, was); must(q.length, 'fails when broken: pale flagstone (' + q + ')'); }
{ const g = { rgba: Uint8ClampedArray.from(f.rgba), kind: f.kind }; for (let i = 0; i < g.kind.length; i += 5) if (g.kind[i] >= 0) g.rgba[i * 4] ^= 64; must(fails(measure(g), 'cobble').length, 'fails when broken: dots on the cobble'); }
/* every season has its own grass in the joints, and the same seed gives the same paving */
{ const h = (a) => require('crypto').createHash('sha256').update(a).digest('hex'), two = h(X.flat().rgba) === h(f.rgba), y = new Set(['spring', 'summer', 'autumn', 'winter'].map(s => h(X.flat(s).rgba))); must(two, 'laid twice, the same bytes'); must(y.size === 4, 'four seasons, four pictures'); }
/* a network without our two surfaces is left as the kit painted it */
{ const P = globalThis.PxLang, t = new P.Tile(64, 64); t.pals.push(['#111111', '#222222', '#333333', '#444444', '#555555'].map(P.h2r)); const net = RK.network([{ id: 'a', cls: 'walk', surf: 'shell', pts: [[-8, 32], [72, 32]] }], { w: 64, h: 64, seed: 3 }); RK.paint(t, net, {}); const was = Buffer.from(t.pal).toString('hex'), n = t.pals.length; V.paint(t, net, {}); must(Buffer.from(t.pal).toString('hex') === was && t.pals.length === n, 'a path with none of our stone is not touched'); }
console.log(`${ran - bad} of ${ran} paving checks hold${bad ? ', ' + bad + ' DO NOT' : ''}. The game has not been run.`); process.exit(bad ? 1 : 0);
