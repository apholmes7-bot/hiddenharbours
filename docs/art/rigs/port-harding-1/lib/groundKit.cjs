'use strict';
/* The ground kits, loaded once from the repo and never written to: pass 9's tiles and light, coast-11's floor, ground-10's kinds,
   road kit v4 and the village paving. Three files are changed IN MEMORY as they load, each change counted so that a kit that moves on is
   noticed and not silently misread:
     terrainLight6  a hook for the sea (o.sea, o.ramps), and the wet glint on ground with no marks in patches, by place, where it was grain by index
     roadPathRig4   a window onto one network laid in absolute pixels, so any two windows agree to the pixel; two more surfaces, concrete and steps
     villagePaths10 its stones found by absolute pixels too                                                                                      */
const fs = require('fs'), path = require('path'), vm = require('vm'), crypto = require('crypto');
const REPO = process.env.HH_REPO || path.resolve(__dirname, '../../../../..'), RIGS = path.join(REPO, 'docs/art/rigs');
const c = vm.createContext({ console, Math, Date }); c.globalThis = c; c.window = c;
/* a bare name such as Math is slow to look up in a context of its own; handed in as an argument it is not (three times quicker over all) */
const FAST = 'Math,Object,Array,Map,Set,String,Number,JSON,Float32Array,Float64Array,Uint8Array,Uint8ClampedArray,Uint16Array,Uint32Array,Int8Array,Int16Array,Int32Array';
const seal = crypto.createHash('sha1');
const run = (f, edits) => { let s = fs.readFileSync(path.join(RIGS, f), 'utf8'); seal.update(s); for (const [a, b, n = 1] of edits || []) { const k = s.split(a).length - 1; if (k !== n) throw new Error(`groundKit: ${f} has ${k} of what should be there ${n} times: ${a.slice(0, 70)}`); s = s.split(a).join(b); } vm.runInContext(`(function(${FAST}){${s}\n}).call(globalThis,${FAST})`, c, { filename: f }); };

for (const f of ['pixelLanguage', 'pxKit', 'pxKit2', 'weatherSky', 'terrainLight4', 'pxKit8', 'terrainLight5']) run('road-path-kit-v4/lib/' + f + '.js');
run('terrain/pass9/terrainLight6.js', [
  /* Port Harding's silt: hollows fill grey-brown; mud keeps no glitter of its own, its wet shine is drawn (o.dull), in colours given for the hour (o.raw), and it is never let go black (o.least) */
  ["DEEP = '#234b58', SHOAL = '#3a6a6c'", "DEEP = '#6f6a5d', SHOAL = '#878376'"],
  ['let c = cache.get(key); if (c) return c;', 'let c = cache.get(key); if (c) return c; if (o.raw && o.raw[pid]) { cache.set(key, c = o.raw[pid][bi]); return c; }'],
  ['pid = t.pal[i]; bi = G.band0[i] + db;', 'pid = t.pal[i]; bi = G.band0[i] + (o.least ? Math.max(db, o.least(c, pid, lvl)) : db);'],
  ['if (wetT > 0.3 && C.gloss > 0.3) {', 'if (wetT > 0.3 && C.gloss > 0.3 && !(o.dull && o.dull[c])) {'],
  ['if (sheen && !spc) spc = 3;', 'if (sheen && !spc) { if (o.glaze && c === CL.MUD) { if (vn(X / 44 + 1.3 * vn(X / 21, Y / 9, 78), Y / 6.5, 79) > .46) { pid = o.glaze; bi = vn(X / 30, Y / 3, 80) > .62 ? 3 : 2; } } else if (o.glaze === undefined) spc = 3; }'],
  ['hash2(k || i, 3, 17)', '(k ? hash2(k, 3, 17) : vn(X / 9, Y / 3.5, 17))'],
  ['if (sw.back || e < front + 0.035) sheen = 1;', 'if (e < front + 0.045) sheen = 1;'],
  /* the lit tip of a mark, sought within a square metre: two stones that drew the same number are two stones, and a slab wider than a window's margin is no trouble */
  ['q = tipV.get(k); if (!q || v > q[0]) tipV.set(k, [v, i]);', 'tk = (k * 1024 + ((X0 + x >> 5) & 1023)) * 1024 + ((Y0 + y >> 5) & 1023), q = tipV.get(tk); if (!q || v > q[0]) tipV.set(tk, [v, i]);'],
  ['tipOf.get(k)', 'tipOf.get((k * 1024 + ((X >> 5) & 1023)) * 1024 + ((Y >> 5) & 1023))'],
  ['waterRamp(SHOAL, sky)], PS', 'waterRamp(SHOAL, sky)].concat(o.ramps || []), PS'],
  ['let wetT = wet0, isW = c === CL.WATER,', 'let seaW = false, wetT = wet0, isW = c === CL.WATER,'],
  ['isW = true; depth = front - e;', 'isW = true; seaW = true; depth = front - e;'],
  ['if (isW) {\n        // waves:', 'if (seaW && o.sea) { rgb = o.sea(X, Y, li, depth, db, lit, lvl, colour, fq, mixC, i, P0 + 4); }\n      else if (isW) {\n        // waves:'],
]);
c.TerrainLight5 = c.TerrainLight6;   /* six is five with three inputs nobody here sets: one light for floor and faces */
run('road-path-kit-v4/roadPathRig4.js', [
  ['const x = new Float32Array(nS), y = new Float32Array(nS), s = new Float32Array(nS), hw = new Float32Array(nS), tx = new Float32Array(nS), ty = new Float32Array(nS), kap = new Float32Array(nS);', 'const x = new Float64Array(nS), y = new Float64Array(nS), s = new Float64Array(nS), hw = new Float64Array(nS), tx = new Float64Array(nS), ty = new Float64Array(nS), kap = new Float64Array(nS);'],
  /* the window */
  ['function splat(q, g, W, H) {', 'function splat(q, g, W, H, X0, Y0) {'],
  ['x0 = Math.max(0, Math.floor(x0 - reach)); y0 = Math.max(0, Math.floor(y0 - reach)); x1 = Math.min(W - 1, Math.ceil(x1 + reach)); y1 = Math.min(H - 1, Math.ceil(y1 + reach));', 'x0 = Math.max(0, Math.floor(x0 - reach) - X0); y0 = Math.max(0, Math.floor(y0 - reach) - Y0); x1 = Math.min(W - 1, Math.ceil(x1 + reach) - X0); y1 = Math.min(H - 1, Math.ceil(y1 + reach) - Y0);'],
  ['const px = x + 0.5, py = y + 0.5;', 'const px = x + X0 + 0.5, py = y + Y0 + 0.5;'],
  /* only the stretches of a long road that pass the window are looked at, the answer is the same */
  ['const X = sp.x, Y = sp.y;\n', 'const X = sp.x, Y = sp.y, NC = []; for (let c = 0; c < nc - 1; c++) { const u = reach + 13; let a = 1e9, b = 1e9, e = -1e9, h = -1e9; for (let k = cx[c]; k <= cx[c + 1]; k++) { a = Math.min(a, X[k]); b = Math.min(b, Y[k]); e = Math.max(e, X[k]); h = Math.max(h, Y[k]); } if (a - u < X0 + W && e + u > X0 && b - u < Y0 + H && h + u > Y0) NC.push(c); }\n'],
  ['for (let c = 0; c < nc - 1; c++) {\n        const ax = X[cx[c]]', 'for (const c of NC) {\n        const ax = X[cx[c]]'],
  ['function network(routes, o) {\n    o = o || {};\n    const W = o.w | 0, H = o.h | 0, N = W * H, seed = o.seed || 7;', 'function lay(routes, seed) {'],
  ['g.fillet = Math.max(g.fillet, (q.fillet || 0) * PPM); }', `g.fillet = Math.max(g.fillet, (q.fillet || 0) * PPM); }
    for (const q of R) { let a = 1e9, b = 1e9, c = -1e9, d = -1e9; for (let k = 0; k < q.sp.n; k++) { a = Math.min(a, q.sp.x[k]); b = Math.min(b, q.sp.y[k]); c = Math.max(c, q.sp.x[k]); d = Math.max(d, q.sp.y[k]); } q.box = [a - q.reach, b - q.reach, c + q.reach, d + q.reach]; }
    const all = { R, groups, seed, routes: R }; junctions(all); return all;
  }
  function network(all, o) {
    const W = o.w | 0, H = o.h | 0, N = W * H, X0 = o.x0 | 0, Y0 = o.y0 | 0, R = all.R, seed = all.seed;
    const groups = all.groups.map(g => ({ key: g.key, fillet: g.fillet, routes: g.routes.filter(q => q.box[0] < X0 + W && q.box[2] > X0 && q.box[1] < Y0 + H && q.box[3] > Y0) })).filter(g => g.routes.length);`],
  ['for (const q of g.routes) splat(q, g, W, H);', 'for (const q of g.routes) splat(q, g, W, H, X0, Y0);'],
  ['const net = { W, H, N, seed,', 'const net = { X0, Y0, W, H, N, seed,'],
  ['    junctions(net);\n    return net;', '    return net;'],
  ['const { W, H } = net, gi = {};', 'const gi = {}, one = { F1: [0], F2: [0], R1: [0], R2: [0], D: [0], S: [0], TX: [0], TY: [0] }, over = (g, q, x, y) => { for (const r of g.routes) { if (r === q || x < r.box[0] || y < r.box[1] || x > r.box[2] || y > r.box[3]) continue; one.F1[0] = one.F2[0] = -1e9; one.R1[0] = one.R2[0] = -1; splat(r, one, 1, 1, x, y); if (one.F1[0] > 0) return true; } return false; };'],
  ['if (x >= 0 && y >= 0 && x < W && y < H) { const i = y * W + x; c = (g.R1[i] >= 0 && g.R1[i] !== q.k && g.F1[i] > 0) || (g.R2[i] >= 0 && g.R2[i] !== q.k && g.F2[i] > 0); }', 'c = over(g, q, x, y);'],
  ['const r = role[i]; if (!r) continue; const q = net.routes[rid[i]], x = i % W, y = (i / W) | 0;\n      let z = null;', 'const r = role[i]; if (!r) continue; const q = net.routes[rid[i]], x = i % W + net.X0, y = ((i / W) | 0) + net.Y0;\n      let z = null;'],
  ['x = i % W, y = (i / W) | 0, s = S[i], d = D[i]', 'x = i % W + net.X0, y = ((i / W) | 0) + net.Y0, s = S[i], d = D[i]'],
  ['hash2(x, y, 491)', 'hash2(x + net.X0, y + net.Y0, 491)'], ['hash2(x, y, 492)', 'hash2(x + net.X0, y + net.Y0, 492)'],
  ['hash2(x, fy, 481)', 'hash2(x + net.X0, fy, 481)'],
  ['const pal = new Uint8Array(N), band0', 'const pal = new Uint16Array(N), band0'],
  ['ix: (x, y) => clamp(y, 0, H - 1) * W + clamp(x, 0, W - 1),', 'ix: (x, y) => clamp(y - net.Y0, 0, H - 1) * W + clamp(x - net.X0, 0, W - 1),'],
  ['TL.relight(F.G, sky, { only: F.only, out: F.out, lv: F.lv, frame: o.frame | 0 });', 'TL.relight(F.G, sky, { only: F.only, out: F.out, lv: F.lv, frame: o.frame | 0, x0: net.X0, y0: net.Y0, w: net.W, h: net.H });'],
  /* two more surfaces */
  ["'planks', 'deck', 'shoulder'];", "'planks', 'deck', 'shoulder', 'concrete', 'steps'];"],
  ["planks: { label: 'plank walk', foot: 'plank', grip: 0.74 }, deck: { label: 'boardwalk deck', foot: 'plank', grip: 0.76 },", "planks: { label: 'plank walk', foot: 'plank', grip: 0.74 }, deck: { label: 'boardwalk deck', foot: 'plank', grip: 0.76 },\n    concrete: { label: 'poured concrete in bays', foot: 'stone', grip: 0.88 }, steps: { label: 'concrete steps', foot: 'stone', grip: 0.86 },"],
  ["conc3: ['#a8a69b', 0.7, CL.SOIL],", "conc3: ['#a8a69b', 0.7, CL.SOIL], bayA: ['#87847b', 0.6, CL.SOIL], bayB: ['#7e7b73', 0.6, CL.SOIL], bayC: ['#8f8c82', 0.6, CL.SOIL], bayJ: ['#625e57', 0.6, CL.SOIL],"],
  ["case 'gutter': return 1 + hi(Math.floor(s / (3 * M)), k, 303);", "case 'gutter': return 1 + hi(Math.floor(s / (3 * M)), k, 303);\n      case 'concrete': { const row = Math.floor((d + 40.5 * 3.4 * M) / (3.4 * M)); return 1 + hi(Math.floor(s / (4.2 * M)), row + 13 * k, 312); }\n      case 'steps': return 1 + hi(Math.floor(s / (0.42 * M)), k, 313);"],
  ["      } else if (sk === 'kerb') {\n        let pal = hash2(u, 1, 411)", `      } else if (sk === 'concrete') {
        /* bays with a thin joint, one tone to a bay; the weather in it is a few long flat stains, more of them by the joints, never grain */
        const hb = hash2(u, 1, 501), st = 0.55 * vn(x / 58, y / 11, 503) + 0.45 * vn(x / 17, y / 4.5, 504), w2 = vn(x / 90, y / 60, 505), ed = Math.abs(fract(s / (4.2 * PPM)) - 0.5) * 2; let pal = hb < 0.5 ? PA.bayA : hb < 0.8 ? PA.bayB : PA.bayC, band = 2, h = 0, mk = u;
        if (st > 0.79 - 0.10 * wear - 0.10 * ed * ed) band = 1; else if (st < 0.17 + 0.05 * hash2(u, 2, 502)) band = 3;
        if (jt(i)) { pal = PA.bayJ; band = 1; h = -0.4; mk = 0; }
        else if (wear > 0.2 && hash2(u, 4, 506) < wear * 0.35) { const c0 = (hash2(u, 5, 507) - 0.5) * 60, v = d - c0 + 9 * (vn(s / 13, 1.5, u & 1023) - 0.5) + (hash2(u, 6, 507) - 0.5) * 0.7 * (fract(s / (4.2 * PPM)) - 0.5) * 100; if (Math.abs(v % (3.4 * PPM)) < 0.6 && w2 > 0.35) { pal = PA.bayJ; band = 1; h = -0.3; } }
        set(i, pal, band, h, mk);
      } else if (sk === 'steps') {
        const f = fract(s / (0.42 * PPM)) * 0.42 * PPM; let pal = PA.bayC, band = f < 1 ? 4 : f > 0.42 * PPM - 3 ? (f > 0.42 * PPM - 1.6 ? 0 : 1) : 2; if (hash2(u, 1, 508) < 0.3 && band === 2) pal = PA.bayA; set(i, pal, band, 0, u);
      } else if (sk === 'kerb') {
        let pal = hash2(u, 1, 411)`],
  ['root.RoadKit4 = { PPM,', 'root.RoadKit4 = { lay, splat, PPM,'],
]);
run('ground-10/groundRig10.js');
run('ground-10/villagePaths10.js', [
  ['const { hash2, clamp } = P, CL = TL.CL, vn = TL.vn, M = RK.PPM;', 'const { hash2, clamp } = P, CL = TL.CL, vn = TL.vn, M = RK.PPM; let X0 = 0, Y0 = 0;'],
  ["{ W, H, N, role, rid, E, D, S } = net, PA = {};", "{ W, H, N, role, rid, E, D, S } = net, PA = {}; X0 = net.X0; Y0 = net.Y0;"],
  ['if (xi >= 0 && yi >= 0 && xi < W && yi < H) {\n        const i = yi * W + xi,', 'if (xi >= X0 && yi >= Y0 && xi < X0 + W && yi < Y0 + H) {\n        const i = (yi - Y0) * W + xi - X0,'],
  ['if (!q) continue; const x = i % W, y = (i / W) | 0, kind = q.surf,', 'if (!q) continue; const x = i % W + X0, y = ((i / W) | 0) + Y0, kind = q.surf,'],
]);
/* coast-11 whole: its cliff faces, lips, joins, floor and rocks. Its own copies of the pixel kits are these same files */
run('px-cliff-face-kit/bake/pxCliffFaceRig.js'); run('rock-px-kit/bake/pxRockIso2.js');
for (const f of ['stone11', 'block11', 'soil11', 'lip11', 'joins11', 'floor11', 'rocks11']) run('coast-11/' + f + '.js');
c.CoastRig11.LIP_SEASONS = JSON.parse(fs.readFileSync(path.join(RIGS, 'coast-11/LipSeasons.json'), 'utf8')).seasons; c.CoastRig11.RIGS = RIGS; c.CoastRig11.PPM = 32;
c.REPO = REPO; c.RIGS = RIGS; c.SEAL = seal.digest('hex').slice(0, 12);   /* names the exact kits a kept tile was made from */
module.exports = c;
