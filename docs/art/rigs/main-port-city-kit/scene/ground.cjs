'use strict';
/* The city's ground, in the game's own plan metres (32 px to the metre both ways, ADR 0042).
   Base: the pass-9 terrain materials, repeated every 8 m as the game repeats them. Streets, kerbs, walks, brick, setts and
   slabs: road kit v4, painted into that floor. Sea: TerrainLight6's water over a dredged bed. One WeatherSky lights it all.
   Shaded copies let the compositor lay each building's own cast shadow without relighting the floor. */
const fs = require('fs'), path = require('path'), vm = require('vm');
const RIGS = path.resolve(__dirname, '../..');
const { png } = require(path.join(RIGS, 'nmc-buildings-bake/bake.cjs'));
const plans = require('./plan.cjs');
const c = vm.createContext({ console, Math, Date }); c.globalThis = c; c.window = c;
const L = (f) => vm.runInContext(fs.readFileSync(path.join(RIGS, f), 'utf8'), c, { filename: f });
for (const f of ['pixelLanguage', 'pxKit', 'pxKit2', 'weatherSky', 'terrainLight4', 'pxKit8', 'terrainLight5']) L('road-path-kit-v4/lib/' + f + '.js');
L('terrain/pass9/terrainLight6.js'); L('road-path-kit-v4/roadPathRig4.js');
const { PxLang, PxKit, TerrainLight5: TL5, TerrainLight6: TL6, RoadKit4: R4, WeatherSky } = c, M = 32;

function floor(P, a, b) {
  /* a..b: the strip of the plan to build, in metres, or all of it. The road kit measures its joints along each route, so a strip
     cut out of a longer plan lays the same stones */
  a = a || 0; b = b == null ? P.w : b; const OX = Math.round(a * M), top = P.floorTop || 0, OY = Math.round(top * M);   // floorTop: where the first land starts, when the picture opens on water
  const W = Math.round((b - a) * M), H = Math.round(P.land * M) - OY, N = W * H, seed = P.seed || 97;
  const net = R4.network(P.routes.map((r) => ({ ...r, pts: r.pts.map((p) => p.map((v, i) => i === 0 ? v * M - OX : i === 1 ? v * M - OY : v)) })), { w: W, h: H, seed });
  const keys = ['grass', 'dirt', 'path'], zi = Object.fromEntries(keys.map((k, i) => [k, i])), zone = new Uint8Array(N);
  for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) zone[y * W + x] = zi[P.zone((x + OX) / M, (y + OY) / M)];
  R4.zones(net, zone, zi);
  const t = new PxLang.Tile(W, H), S = 256;
  keys.forEach((k, zk) => {
    const src = PxKit.build(k, P.step && P.step[k] != null ? P.step[k] : 1, { N: S }).tile, off = t.pals.length;
    for (const p of src.pals) t.pals.push(p);
    for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) { const i = y * W + x; if (zone[i] !== zk) continue;
      const j = ((y + OY) % S) * S + (((x + OX) % S + S) % S); t.pal[i] = src.pal[j] + off; t.band[i] = src.band[j]; t.h[i] = src.h[j]; t.mark[i] = src.mark[j]; }
  });
  R4.paint(t, net);
  /* the odd slab the road kit lays a tone up reads as a lit patch at dusk, which this scene must not have: hold slabs to their two lower tones */
  for (let i = 0; i < N; i++) { const p = t.pal[i]; if (p === net.PA.conc3) t.pal[i] = net.PA.conc; if ((p === net.PA.conc || p === net.PA.conc2 || p === net.PA.conc3) && t.band[i] > 2) t.band[i] = 2; }
  const G = TL5.gbuf(t, { relief: 1.2 * PxKit.DETAIL, wrap: false, far: () => 0 });
  R4.patchG(G, net); R4.faces(net, t, G);
  return { W, H, net, G };
}
function lightFloor(f, sky, shade) {
  const lv = shade ? new Uint8Array(f.W * f.H).fill(shade) : null, o = { frame: 0, lv };
  const lit = TL5.relight(f.G, sky, o); R4.weather(f.G, f.net, sky, lit, o);
  const out = R4.composite(f.net, lit, R4.relightFaces(f.net, sky, o));
  return { w: f.W, h: f.H, rgba: out.rgba || out };
}
/* the sea: the wharf stage's recipe, a silt bed under the tide with TerrainLight6's waves on it */
function sea(P, sky, shade, k) {
  const y0 = P.seas ? P.seas[k || 0][0] : 0, W = P.w * M, H = P.seas ? Math.round((P.seas[k || 0][1] - y0) * M) : Math.round(P.sea * M), N = W * H, t = new PxLang.Tile(W, H), S = 256, src = PxKit.build('mud', 1, { N: S }).tile;
  for (const p of src.pals) t.pals.push(p);
  for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) { const i = y * W + x, j = (y % S) * S + (x % S); t.pal[i] = src.pal[j]; t.band[i] = src.band[j]; t.h[i] = src.h[j]; t.mark[i] = src.mark[j]; }
  const elev = new Float32Array(N).fill(-6), fetch = new Float32Array(N);
  for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) fetch[y * W + x] = P.fetch ? P.fetch(x / M, y0 + y / M) : Math.min(1, 0.3 + y / M / 14);
  const G = TL6.gbuf(t, { relief: 1.2, wrap: false, elev, far: () => 0, fetch });
  const rgba = TL6.relight(G, sky, { frame: P.frame || 0, tide: 0, tideHigh: 0.35, lv: shade ? new Uint8Array(N).fill(shade) : null });
  return { w: W, h: H, rgba };
}
/* node ground.cjs <plan> <outDir> floor <i>/<n>  : the i-th of n strips, lit for each hour and cast-shade level the scene needs
   node ground.cjs <plan> <outDir> sea <day|dusk> [k]                                                                          */
if (require.main === module) {
  const [, , key, out, part, which, k] = process.argv, P = plans[key], t0 = Date.now(), save = (n, r, x0, x1) => { let { w, h, rgba } = r; if (x1 != null) { const W = x1 - x0, o = new Uint8ClampedArray(W * h * 4); for (let y = 0; y < h; y++) o.set(rgba.subarray((y * w + x0) * 4, (y * w + x1) * 4), y * W * 4); w = W; rgba = o; } fs.writeFileSync(path.join(out, n + '.png'), png(w, h, rgba)); };
  fs.mkdirSync(out, { recursive: true });
  if (part === 'sea') { for (const s of which === 'day' ? [0, 3] : [0]) save(`sea${+k ? k : ''}-${which}-${s}`, sea(P, WeatherSky.at(plans.SKY[which]), s, +k || 0)); }
  else { const [i, n] = which.split('/').map(Number), cut = (k) => P.strips && P.strips.length === n + 1 ? P.strips[k] : Math.round(P.w * k / n), x0 = cut(i), x1 = cut(i + 1), a = Math.max(0, x0 - 2), b = Math.min(P.w, x1 + 2), f = floor(P, a, b), l = (x0 - a) * M, r = l + (x1 - x0) * M;
    for (const [hour, shades] of [['day', [0, 2, 3]], ['dusk', [0]]]) for (const s of shades) save(`floor-${hour}-${s}-${i}`, lightFloor(f, WeatherSky.at(plans.SKY[hour]), s), l, r); }
  console.log(part, which, ((Date.now() - t0) / 1000).toFixed(1) + 's');
}
module.exports = { floor, lightFloor, sea };
