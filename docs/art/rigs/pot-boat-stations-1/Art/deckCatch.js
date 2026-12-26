/* THE CATCH ON DECK AND IN THE HAND, AT TRUE SIZE.  The lobster and the crabs are sea-life-2's own measured solids (loaded, never edited); this
   file adds what the deck asks for and they do not have: a lobster lying with its CLAWS OUT, one held up by the back with the claws hanging
   wide, and the rubber BANDS.
     size     the back shell in millimetres, as a gauge reads it.  Lobster 62, 83 (the least to keep), 105, 140; rock crab 70, 102 (the least), 130
     poses    out   lying flat, claws stretched ahead and apart     tuck  lying, claws drawn in     held  up by the back, claws hanging
   A lobster's claws grow faster than its shell, so the big one has far the longest reach: 140 mm of shell is 0.70 m from the tail fan to the
   tips of the claws, 83 mm is 0.31 m.
     DeckCatch.build(kind, size, pose, { bands: 0..2, frame, hen }) -> { F, legs, feelers, grip }     metres, +y ahead, z up, the deck at 0
     DeckCatch.draw(same, dir, { W, H, cx, cy }) -> { W, H, rgba, dep, part }     dir: which of the eight headings its head points, clockwise from N
     DeckCatch.reach(kind, size, pose)     its length and breadth in metres      DeckCatch.mesh(...)  the same as faces with their materials
   Runs in the room of sea-life-2's own files, after them.  Exposes globalThis.DeckCatch. */
(function (root) {
  'use strict';
  const D = root.PixelDraw, P = root.SolidParts, R = root.CrustBodies, L = root.Lobster2, C2 = root.Crab2, CARD = root.SeaLifeColours.CARD, rgb = root.SeaLifeColours.rgb;
  const POSES = ['out', 'tuck', 'held'], BAND = ['#7c1a15', '#a8241b', '#cf3626', '#e2573c', '#ee7a55'], EGGS = root.CrustDraw2.EGGS;
  /* the claws by size, in shell lengths: crusher and cutter (length, half width, half height), how far the elbow stands ahead and out */
  const CLAWS = { 62: { cr: [1.05, 0.30, 0.25], cu: [1.12, 0.20, 0.18], e: [0.44, 1.02] }, 83: { cr: [1.10, 0.31, 0.26], cu: [1.18, 0.20, 0.19], e: [0.46, 1.08] }, 105: { cr: [1.24, 0.34, 0.28], cu: [1.34, 0.22, 0.20], e: [0.50, 1.20] }, 140: { cr: [1.70, 0.42, 0.32], cu: [1.84, 0.29, 0.24], e: [0.60, 1.70] } };
  function claw(F, s, c, at, yaw, pitch, gape, xf, part, band) { const M = R.chain(R.rotX(pitch), R.rotZ(-s * yaw), R.mv(...at), xf), [l, w, h] = c;
    P.dome(F, [[-w * 0.45, 0], [w * 0.45, 0], [w, l * 0.24], [w * 0.98, l * 0.46], [w * 0.62, l * 0.60], [-w * 0.62, l * 0.60], [-w * 0.98, l * 0.46], [-w, l * 0.24]], -h, h, M, part, { w: 1.35, in: 0.5 });
    P.dome(F, [[s * w * 0.02, l * 0.52], [s * w * 0.98, l * 0.46], [s * w * 0.86, l * 0.80], [s * w * 0.38, l], [s * w * 0.20, l * 0.86]], -h * 0.7, h * 0.7, M, part, { w: 1.35, in: 0.5 });
    const T = R.chain(R.mv(s * w * 0.55, -l * 0.52, 0), R.rotZ(s * gape), R.mv(-s * w * 0.55, l * 0.52, 0), M);
    P.dome(F, [[-s * w * 0.10, l * 0.52], [-s * w * 0.95, l * 0.46], [-s * w * 0.88, l * 0.72], [-s * w * 0.42, l * 0.92], [-s * w * 0.26, l * 0.78]], -h * 0.6, h * 0.6, T, part, { w: 1.35, in: 0.5, off: -0.5 });
    /* the band sits round both fingers, just past the thumb's joint */
    if (band) P.dome(F, [[-w * 1.06, l * 0.60], [w * 1.06, l * 0.60], [w * 0.98, l * 0.80], [-w * 0.98, l * 0.80]], -h * 0.9, h * 0.95, M, 'band', { w: 3, in: 0.9 }); }
  function lobster(size, pose, o) {
    const b = L.build(size, pose === 'held' ? 'held' : 'rest', o.frame || 0, { hen: o.hen }), C = size / 1000, held = pose === 'held', q = CLAWS[size] || CLAWS[83], n = o.bands || 0, B = held ? null : (p) => [p[0] * C, (p[1] - 0.25) * C, p[2] * C];
    if (pose === 'tuck' && !n) return b;
    const F = b.F.filter((f) => !/^(claw|arm)/.test(f.part)), xf = B || ((p) => [p[0] * C, (p[1] - 0.25) * C, p[2] * C]);
    for (const s of [-1, 1]) { const c = s > 0 ? q.cr : q.cu, banded = n > (s > 0 ? 0 : 1); let e, y, p, g;
      if (held) { e = [s * (q.e[0] + 0.10), q.e[1] * 0.80, 0.06]; y = 0.34; p = o.frame ? -0.95 : -0.72; g = banded ? 0 : 0.30; } else if (pose === 'tuck') { e = [s * 0.46, 0.92, 0.16]; y = -0.10; p = 0; g = 0; } else { e = [s * q.e[0], q.e[1], 0.24]; y = 0.16; p = -0.04; g = banded ? 0 : 0.16; }
      const a0 = [s * 0.18, 0.62, 0.24], mid = [s * (q.e[0] + 0.06), 0.62 + (e[1] - 0.62) * 0.45, (a0[2] + e[2]) / 2 + 0.04]; P.bar(F, xf(a0), xf(mid), 0.085 * C, 0.10 * C, 'arm', { off: -0.6 }); P.bar(F, xf(mid), xf(e), 0.10 * C, 0.12 * C, 'arm', { off: -0.6 }); claw(F, s, c, e, y, p, g, xf, s > 0 ? 'claw+' : 'claw-', banded); }
    return Object.assign({}, b, { F }); }
  function crab(kind, size, pose, o) { return C2.build(kind, size, pose === 'held' ? 'held' : pose === 'tuck' ? 'rest' : 'walk', 0, {}); }
  const build = (kind, size, pose, o) => { if (!POSES.includes(pose)) throw new Error('no pose ' + pose); return kind === 'lobster' ? lobster(size, pose, o || {}) : crab(kind, size, pose, o || {}); };
  const reach = (kind, size, pose, o) => { const b = build(kind, size, pose, o), box = [Infinity, -Infinity, Infinity, -Infinity, Infinity, -Infinity]; for (const f of b.F) for (const v of f.v) for (let k = 0; k < 3; k++) { box[k * 2] = Math.min(box[k * 2], v[k]); box[k * 2 + 1] = Math.max(box[k * 2 + 1], v[k]); } const r = (v) => +v.toFixed(3); return { long: r(box[3] - box[2]), wide: r(box[1] - box[0]), high: r(box[5] - box[4]), fore: r(box[3]), aft: r(box[2]) }; };
  const ramp = (kind, part) => { const r = CARD[kind].ramps; return part === 'band' ? BAND : part === 'eggs' ? EGGS : part.startsWith('claw') || part === 'arm' ? r.claw : part === 'leg' ? r.leg : part === 'feeler' ? r.feeler : part === 'patch' ? Array(5).fill(CARD[kind].marks.patch) : r.shell; };
  /* on the deck an animal is wet and lit from above: its shell is read a tone lighter than under water, so olive on an olive deck still shows */
  const LIFT = { lobster: 0.9, crab: 0.2, greencrab: 0.6 };
  function draw(kind, size, pose, dir, o) { o = o || {};
    const b = build(kind, size, pose, o), W = o.W || 48, H = o.H || 48, cx = (o.cx == null ? W / 2 : o.cx), cy = (o.cy == null ? H / 2 + 2 : o.cy), cam = D.camera(dir), held = pose === 'held'; let X = cx, Y = cy; if (held) { const g = D.project(b.grip, cam, 0, 0); X = cx - g[0]; Y = cy - g[1]; }
    const px = P.paint(b.F, { w: W, h: H, cx: X, cy: Y, dir, cover: b.px < 4 ? 0.34 : 0.42 }), c = new Array(W * H).fill(null), part = new Array(W * H).fill(null), at = (p) => D.project(p, cam, X, Y);
    const put = (x, y, v, p) => { if (x < 0 || y < 0 || x >= W || y >= H || px[y * W + x] || c[y * W + x]) return; c[y * W + x] = v; part[y * W + x] = p; }, all = b.px * (kind === 'lobster' ? 0.42 : 0.62) >= 2.4, LG = ramp(kind, 'leg');
    for (const l of b.legs) { if (!all && ((l.slot + (l.side > 0 ? 0 : 1)) & 1)) continue; const q = []; D.line([at(l.a), at(l.k), at(l.f)], (x, y) => q.push([x, y])); D.thin(q).forEach(([x, y]) => put(x, y, LG[all ? 1 : 0], 'leg')); }
    if (kind === 'lobster' && size >= 83) for (const f of b.feelers) { const q = []; D.line(f.map(at), (x, y) => q.push([x, y])); D.thin(q).filter(([x, y]) => !px[y * W + x]).slice(0, held ? 3 : size >= 140 ? 12 : 5).forEach(([x, y]) => put(x, y, ramp(kind, 'feeler')[3], 'feeler')); }
    const lift = LIFT[kind] || 0; for (let i = 0; i < W * H; i++) if (px[i]) { const p = px[i], isClaw = p.part.startsWith('claw'); part[i] = p.part; c[i] = ramp(kind, p.part)[p.part === 'eggs' ? (p.tone > 3 ? 2 : 1) : p.part === 'band' ? (p.tone > 2.6 ? 3 : 2) : Math.max(1, Math.min(4, Math.round(p.tone + (kind === 'lobster' ? (isClaw ? 0.1 : -0.2) + lift - 0.4 : isClaw ? 1 : lift))))]; }
    const keep = new Set(); part.forEach((p, i) => { if (p === 'band') keep.add(i); }); D.tidy(c, W, H, keep);
    /* a hen's eggs are never lost: where fewer than three pixels of them came through, the free ones beside and under the tail, farthest from the claws, are eggs */
    if (o.hen && kind === 'lobster') { const xy = (i) => [i % W, i / W | 0], cl = []; part.forEach((p, i) => { if (/^claw/.test(p || '')) cl.push(xy(i)); }); const mx = cl.reduce((q, p) => q + p[0], 0) / (cl.length || 1), my = cl.reduce((q, p) => q + p[1], 0) / (cl.length || 1);
      let n = part.filter((p, i) => c[i] && p === 'eggs').length; const cand = new Set(), from = (names) => part.forEach((p, i) => { if (c[i] && names.includes(p)) for (const j of [i + W, i - 1, i + 1]) if (!c[j] || part[j] === 'leg') cand.add(j); }); from(['tail', 'eggs']); if (cand.size < 3) from(['shell', 'fan']);
      const far = (i) => { const [x, y] = xy(i); return Math.hypot(x - mx, y - my); }; for (const i of [...cand].sort((p, q) => far(q) - far(p) || p - q)) { if (n >= 3) break; c[i] = EGGS[1]; part[i] = 'eggs'; n++; } }
    /* every pixel's depth, taken as if the animal were a flat thing lying at half its height (held: a flat card at the grip) */
    const rgba = new Uint8ClampedArray(W * H * 4), dep = new Float32Array(W * H).fill(Infinity), mid = Math.min(0.06, size / 1000 * 0.35); for (let i = 0; i < W * H; i++) if (c[i]) { rgba.set(rgb(c[i]), i * 4); rgba[i * 4 + 3] = 255; const y = ((i / W | 0) + 0.5 - Y) / 32, yr = (-y - mid * cam.ce) / cam.se; dep[i] = held ? 0 : yr * cam.ce - mid * cam.se; } else part[i] = null;
    return { W, H, rgba, dep, part, col: c, cx, cy }; }
  const MESH = (kind) => ({ SHELL: ramp(kind, 'shell'), CLAW: ramp(kind, 'claw+'), LEG: ramp(kind, 'leg'), FEEL: ramp(kind, 'feeler'), BAND, EGGS, PATCH: kind === 'greencrab' ? ramp(kind, 'patch') : undefined });
  const matOf = (p) => p === 'band' ? 'BAND' : p === 'eggs' ? 'EGGS' : p === 'patch' ? 'PATCH' : /^(claw|arm)/.test(p) ? 'CLAW' : 'SHELL';
  /* the same animal as faces.  held: moved so that the grip is at 0, as sea-life-2's own hand meshes are */
  function mesh(kind, size, pose, o) { const b = build(kind, size, pose, o), g = pose === 'held' ? b.grip : [0, 0, 0], m = (p) => p.map((v, k) => +(v - g[k]).toFixed(5)), M = MESH(kind), used = new Set(['LEG']), faces = b.F.map((f) => { const mat = matOf(f.part); used.add(mat); return { v: f.v.map(m), n: R.normal(f.v).map((v) => +v.toFixed(4)), mat, off: f.off, edge: 0.03, part: f.part }; }); if (b.feelers.length) used.add('FEEL'); const mats = {}; for (const k of Object.keys(M)) if (used.has(k)) mats[k] = M[k];
    return { kind, size, pose, bands: (o && o.bands) || 0, grip: pose === 'held' ? [0, 0, 0] : null, ground: pose === 'held' ? null : [0, 0, 0], units: 'metres; +y ahead, +x its right, z up', mats, eyes: b.eyes.map(m), eye: '#0e100c', gain: 3, bias: 2.7, legs: b.legs.map((l) => ({ a: m(l.a), k: m(l.k), f: m(l.f) })), feelers: b.feelers.map((f) => f.map(m)), faces }; }
  root.DeckCatch = { POSES, CLAWS, BAND, build, reach, draw, mesh, LIFT, SIZES: { lobster: [62, 83, 105, 140], crab: [70, 102, 130], greencrab: [45, 80] } };
})(typeof globalThis !== 'undefined' ? globalThis : this);
