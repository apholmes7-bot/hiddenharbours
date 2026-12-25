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
/* ---- the joined waterfront (plan-port.cjs) is too wide for one floor or one sea, so both are drawn in blocks: P.floors and P.waters, each
   [x0, y0, x1, y1] in metres. Everything that varies is read at its place in the whole picture, never at its place in the block, and each
   block is drawn with a margin that is cut off again, so two blocks meet as if they had been drawn together. */
const REL = 2.4, PAD = 24, mod = (a, n) => ((a % n) + n) % n; let G10;
const material = (() => { const mem = new Map(); return (key, step, v) => { const id = [key, step, v].join(); if (mem.has(id)) return mem.get(id); if (!G10) { L('ground-10/groundRig10.js'); G10 = c.GroundRig10; } const b = G10.build(key, step, { variant: v });
  const o = { id: mem.size + 1, t: b.tile, relief: b.relief, pals: b.roles.map(r => G10.ramp(r, 'summer').map(PxLang.h2r)), cls: b.roles.map(r => G10.ROLES[r][0]) }; mem.set(id, o); return o; }; })();
/* the road kit's net of the routes that come near a block, or null when `none` and there are none */
function roads(P, box, OX, OY, W, H, none) {
  const near = P.routes.filter(r => { const w = (r.w || 6) / 2 + 6, xs = r.pts.map(p => p[0]), ys = r.pts.map(p => p[1]); return Math.min(...xs) - w < box[2] && Math.max(...xs) + w > box[0] && Math.min(...ys) - w < box[3] && Math.max(...ys) + w > box[1]; });
  return none && !near.length ? null : R4.network(near.map((r) => ({ ...r, pts: r.pts.map((p) => p.map((v, i) => i === 0 ? v * M - OX : i === 1 ? v * M - OY : v)) })), { w: W, h: H, seed: P.seed });
}
/* ground pass 10 under road kit v4. P.ground(x, y) -> [kind, 0 to 1]: what grows there and how full */
function floorBlock(P, box) {
  const OX = Math.round(box[0] * M) - PAD, OY = Math.round(box[1] * M) - PAD, W = Math.round(box[2] * M) + PAD - OX, H = Math.round(box[3] * M) + PAD - OY, N = W * H, t = new PxLang.Tile(W, H), cls = [], base = new Map(), S = 256, vn = TL6.vn;
  const net = roads(P, box, OX, OY, W, H);
  t.mark = new Uint32Array(N); t.live = [];
  const rag = (x, y) => (vn(x / 9, y / 7, 43) - .5) * 1.3 + (vn(x / 3.2, y / 2.6, 53) - .5) * .9;
  for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) {
    const X = x + OX, Y = y + OY, r = rag(X, Y), [key, v] = P.ground((X + r * 14) / M, (Y + r * 10) / M), f = v + r * .16, step = f < .28 ? 0 : f < .75 ? 1 : 2, tx = Math.floor(X / S), ty = Math.floor(Y / S), s = material(key, step, key === 'grass' ? Math.floor(PxLang.hash2(tx, ty, 77) * 3) : 0);
    let b = base.get(s); if (b == null) { b = t.pals.length; base.set(s, b); s.pals.forEach((p, k) => { t.pals.push(p); cls.push(s.cls[k]); t.live.push(0); }); }
    const i = y * W + x, j = mod(Y, S) * S + mod(X, S), k = s.t.mark[j]; t.pal[i] = b + s.t.pal[j]; t.band[i] = s.t.band[j]; t.h[i] = s.t.h[j] * s.relief / REL; t.mark[i] = k ? ((s.id * 64 + mod(ty, 8) * 8 + mod(tx, 8)) * 65536 + k) >>> 0 : 0;
  }
  R4.paint(t, net);
  for (let i = 0; i < N; i++) { const p = t.pal[i]; if (p === net.PA.conc3) t.pal[i] = net.PA.conc; if ((p === net.PA.conc || p === net.PA.conc2 || p === net.PA.conc3) && t.band[i] > 2) t.band[i] = 2; }
  const G = TL6.gbuf(t, { relief: REL, cls: cls.concat(t.pals.slice(cls.length).map(() => null)), wrap: false });
  R4.patchG(G, net); R4.faces(net, t, G);
  return { W, H, net, G };
}
/* the water of one block. TerrainLight6 reads its waves at the absolute place (x0, y0) and the bed through G.ix, which is turned back to the block */
function seaBlock(P, box) {
  const OX = Math.round(box[0] * M) - PAD, OY = Math.round(box[1] * M) - PAD, W = Math.round(box[2] * M) + PAD - OX, H = Math.round(box[3] * M) + PAD - OY, N = W * H, t = new PxLang.Tile(W, H), S = 256, src = PxKit.build('mud', 1, { N: S }).tile, elev = new Float32Array(N).fill(-6), fetch = new Float32Array(N);
  for (const p of src.pals) t.pals.push(p);
  for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) { const i = y * W + x, j = mod(y + OY, S) * S + mod(x + OX, S); t.pal[i] = src.pal[j]; t.band[i] = src.band[j]; t.h[i] = src.h[j]; t.mark[i] = src.mark[j]; fetch[i] = P.fetch((x + OX) / M, (y + OY) / M); }
  const G = TL6.gbuf(t, { relief: 1.2, wrap: false, elev, far: () => 0, fetch }), ix = G.ix; G.ix = (x, y) => ix(x - OX, y - OY);
  return (sky, shade) => ({ w: W, h: H, rgba: TL6.relight(G, sky, { frame: P.frame || 0, tide: 0, tideHigh: 0.35, x0: OX, y0: OY, w: W, h: H, lv: shade ? new Uint8Array(N).fill(shade) : null }) });
}
const lightBlock = (f, sky, shade) => { const lv = shade ? new Uint8Array(f.W * f.H).fill(shade) : null, o = { frame: 0, lv }, lit = TL6.relight(f.G, sky, o); R4.weather(f.G, f.net, sky, lit, o); const out = R4.composite(f.net, lit, R4.relightFaces(f.net, sky, o)); return { w: f.W, h: f.H, rgba: out.rgba || out }; };
const inner = ({ w, h, rgba }) => { const W = w - 2 * PAD, H = h - 2 * PAD, o = new Uint8ClampedArray(W * H * 4); for (let y = 0; y < H; y++) o.set(rgba.subarray(((y + PAD) * w + PAD) * 4, ((y + PAD) * w + PAD + W) * 4), y * W * 4); return { w: W, h: H, rgba: o }; };
/* node ground.cjs <plan> <outDir> block <i>  : the i-th block, floors first and then waters, at both hours
   node ground.cjs <plan> <outDir> floor <i>/<n>  : the i-th of n strips, lit for each hour and cast-shade level the scene needs
   node ground.cjs <plan> <outDir> sea <day|dusk> [k]                                                                          */
if (require.main === module) {
  const [, , key, out, part, which, k] = process.argv, P = plans[key], t0 = Date.now(), save = (n, r, x0, x1) => { let { w, h, rgba } = r; if (x1 != null) { const W = x1 - x0, o = new Uint8ClampedArray(W * h * 4); for (let y = 0; y < h; y++) o.set(rgba.subarray((y * w + x0) * 4, (y * w + x1) * 4), y * W * 4); w = W; rgba = o; } fs.writeFileSync(path.join(out, n + '.png'), png(w, h, rgba)); };
  fs.mkdirSync(out, { recursive: true });
  if (part === 'block') { const i = +which, land = i < P.floors.length, k2 = land ? i : i - P.floors.length, tag = land ? 'floor' : 'sea', f = land ? floorBlock(P, P.floors[k2]) : seaBlock(P, P.waters[k2]);
    for (const [hour, shades] of [['day', [0, 3]], ['dusk', [0]]]) for (const s of shades) { const r = inner(land ? lightBlock(f, WeatherSky.at(plans.SKY[hour]), s) : f(WeatherSky.at(plans.SKY[hour]), s)); save(`${tag}-${hour}-${s}-${k2}`, r); } }
  else if (part === 'sea') { for (const s of which === 'day' ? [0, 3] : [0]) save(`sea${+k ? k : ''}-${which}-${s}`, sea(P, WeatherSky.at(plans.SKY[which]), s, +k || 0)); }
  else { const [i, n] = which.split('/').map(Number), cut = (k) => P.strips && P.strips.length === n + 1 ? P.strips[k] : Math.round(P.w * k / n), x0 = cut(i), x1 = cut(i + 1), a = Math.max(0, x0 - 2), b = Math.min(P.w, x1 + 2), f = floor(P, a, b), l = (x0 - a) * M, r = l + (x1 - x0) * M;
    for (const [hour, shades] of [['day', [0, 3]], ['dusk', [0]]]) for (const s of shades) save(`floor-${hour}-${s}-${i}`, lightFloor(f, WeatherSky.at(plans.SKY[hour]), s), l, r); }
  console.log(part, which, ((Date.now() - t0) / 1000).toFixed(1) + 's');
}
module.exports = { floor, lightFloor, sea, floorBlock, seaBlock, lightBlock, kit: c, material, roads, PAD, REL };
