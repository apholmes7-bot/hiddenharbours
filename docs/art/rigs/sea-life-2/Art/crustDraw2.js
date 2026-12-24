/* THE PICTURES of the lobster and the crabs: solids to pixels, then legs and feelers behind them, then the pass that leaves no pixel alone.
     CrustDraw2.cell({ kind, size, hen, pose, frame, dir, zoom, w, h, cx, cy, water }) -> { rgba, parts, c }
   zoom 2 is the marked double size for the deck; it is drawn at that size, never a stretched picture.  Exposes globalThis.CrustDraw2. */
(function (root) {
  'use strict';
  const D = root.PixelDraw, S = root.SolidParts, K = root.SeaLifeColours, L = root.Lobster2, C = root.Crab2;
  const EGGS = ['#17100f', '#241816', '#38241f', '#523428', '#523428'], LAY = [1, 3, 5, 6];
  const ramp = (kind, part) => { const r = K.CARD[kind].ramps; return part === 'eggs' ? EGGS : part.startsWith('claw') || part === 'arm' ? r.claw : part === 'leg' ? r.leg : part === 'feeler' ? r.feeler : part === 'patch' ? Array(5).fill(K.CARD[kind].marks.patch) : r.shell; };
  function solid(o) { return o.kind === 'lobster' ? L.build(o.size, o.pose, o.frame, o) : C.build(o.kind, o.size, o.pose, o.frame, o); }
  function finish(o, c, parts, w, h) { D.tidy(c, w, h); const out = new Uint8ClampedArray(w * h * 4); for (let i = 0; i < w * h; i++) if (c[i]) { out.set(K.rgb(o.water ? K.inWater(c[i]) : c[i]), i * 4); out[i * 4 + 3] = o.water ? K.WATER.alpha : 255; } else parts[i] = null; return { rgba: out, parts, c, w, h }; }
  function placed(o) { const T = root.Placed2, d = T.H8[((o.dir % 8) + 8) % 8], m = o.kind === 'lobster' ? T.lobster(o.size, o.pose, o.frame, d, o.hen) : T.crab(o.kind, o.size, o.pose, o.frame, d), c = new Array(o.w * o.h).fill(null), parts = new Array(o.w * o.h).fill(null);
    for (const [k, v] of m) { const [x, y] = k.split(',').map(Number), X = o.cx + x, Y = o.cy + y; if (X < 0 || Y < 0 || X >= o.w || Y >= o.h) throw new Error(`${o.kind} ${o.size} ${o.pose}: outside its cell`); c[Y * o.w + X] = ramp(o.kind, v.part)[Math.min(4, v.t + (o.kind !== 'crab' && (v.part === 'shell' || v.part === 'tail' || v.part === 'fan') ? 1 : 0))]; parts[Y * o.w + X] = v.part; }
    return finish(o, c, parts, o.w, o.h); }
  function cell(o) {
    let { pose, frame, dir } = o; if (pose === 'lay') { dir = LAY[frame % 4]; frame = 0; }
    const w = o.w || 64, h = o.h || 64, cx = o.cx == null ? 32 : o.cx, cy = o.cy == null ? 40 : o.cy, zoom = o.zoom || 1; if (zoom === 1 && pose !== 'held') return placed(Object.assign({}, o, { pose: o.pose, frame, dir, w, h, cx, cy }));
    const b = solid(Object.assign({}, o, { frame })), sub = (p) => p;
    // the middle of the animal on the middle of a pixel, so that a shell of three pixels is three pixels
    const sx = dir % 4 === 0 ? (o.kind === 'lobster' ? (b.px * 0.57 < 2.45 && b.px * 0.57 > 1.45 ? 0 : 0.5) : 0) : 0.25; let X = cx + sx, Y = cy + 0.25;
    if (pose === 'held') { const g = D.project(b.grip, D.camera(dir), 0, 0, zoom); X = cx - g[0]; Y = cy - g[1]; }
    const px = S.paint(b.F, { w, h, cx: X, cy: Y, dir, zoom, cover: o.cover || (b.px < 4 ? 0.36 : 0.42) }), c = new Array(w * h).fill(null), parts = new Array(w * h).fill(null), cam = D.camera(dir), at = (p) => D.project(p, cam, X, Y, zoom);
    const put = (x, y, v, part) => { if (x < 0 || y < 0 || x >= w || y >= h || px[y * w + x] || c[y * w + x]) return; c[y * w + x] = v; parts[y * w + x] = part; };
    const all = b.px * (o.kind === 'lobster' ? 0.42 : 0.62) >= 2.4, R = ramp(o.kind, 'leg');
    for (const l of b.legs) { if (!all && ((l.slot + (l.side > 0 ? 0 : 1) + (['walk', 'crawl', 'sidle'].includes(pose) ? frame : 0)) & 1)) continue; const q = []; D.line([at(l.a), at(l.k), at(l.f)], (x, y) => q.push([x, y])); D.thin(q).forEach(([x, y]) => put(x, y, R[all ? 2 : 1], 'leg')); }
    if (o.kind === 'lobster' && (pose !== 'held' || o.size >= 105)) for (const f of b.feelers) { const q = []; D.line(f.map(at), (x, y) => q.push([x, y])); D.thin(q).filter(([x, y]) => !px[y * w + x]).slice(0, pose === 'held' ? 3 : 14).forEach(([x, y]) => put(x, y, ramp(o.kind, 'feeler')[2], 'feeler')); }
    for (let i = 0; i < w * h; i++) if (px[i]) { const p = px[i]; c[i] = ramp(o.kind, p.part)[p.part === 'eggs' ? (p.tone > 3 ? 2 : 1) : Math.max(1, Math.min(o.kind === 'lobster' || p.part.startsWith('claw') ? 4 : 3, Math.round(p.tone + (o.kind === 'lobster' ? (p.part.startsWith('claw') ? -0.2 : 0.25) : p.part.startsWith('claw') ? 1 : 0))))]; parts[i] = p.part; }
    // in the hand, at true size, the eggs are never lost: where too few pixels came through, the free ones under and beside the tail, farthest from the claws, are eggs
    if (o.hen && pose === 'held' && zoom === 1 && dir !== 4) { const xy = (i) => [i % w, Math.floor(i / w)], cl = [], cand = new Set(); parts.forEach((p, i) => { if (/^claw/.test(p || '')) cl.push(xy(i)); }); const m = [0, 1].map((q) => cl.reduce((a, p) => a + p[q], 0) / (cl.length || 1)), body = (p) => p === 'shell' || p === 'tail' || p === 'fan'; let n = parts.filter((p) => p === 'eggs').length;
      parts.forEach((p, i) => { if (dir ? body(p) || p === 'eggs' : p === 'tail') for (const j of dir ? [i + w, i - 1, i + 1] : [i - 1, i + 1]) if (!parts[j] || parts[j] === 'leg') cand.add(j); }); const far = (i) => { const [x, y] = xy(i); return Math.hypot(x - m[0], y - m[1]) + (parts[i - w] ? 0.6 : 0); };
      for (const i of [...cand].sort((a, b) => far(b) - far(a) || a - b)) { if (n >= 4) break; if (dir && n && ![i - 1, i + 1, i - w, i + w].some((j) => parts[j] === 'eggs')) continue; c[i] = EGGS[1]; parts[i] = 'eggs'; n++; } }
    // on the deck the smaller hens keep one more row of eggs, so that the dark mass is plain from the side
    if (o.hen && zoom === 2 && dir % 4 === 2 && o.size < 140) { const add = []; for (let i = 0; i < w * (h - 1); i++) if (parts[i] === 'eggs' && (!parts[i + w] || parts[i + w] === 'leg')) add.push(i + w); for (const i of add) { c[i] = EGGS[1]; parts[i] = 'eggs'; } }
    return finish(o, c, parts, w, h);
  }
  root.CrustDraw2 = { cell, EGGS, LAY, solid };
})(typeof globalThis !== 'undefined' ? globalThis : this);
