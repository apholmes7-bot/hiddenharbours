/* CATCH STORAGE, HELD: a container and its catch as faces, for the meshes the game bakes.  Metres; 0,0,0 is the grip (pail) or the
   ground under the middle (deck tray, open crate); x to the right, y ahead, z up.
     StorageHeld.pail(step, look)        the hand pail, its bail up, at most 250 faces
     StorageHeld.animal(kind, size)      one animal alone: its own outline and colours from at most 20 faces, lying, head to +y
     StorageHeld.lay(container, look, step, max)   the animals of that state as faces, where the sheet's row for dir 0 has them
   A face: v four points (a triangle repeats its last), n its outward side, mat, tone (steps added to the light), twoSided for a thin one.
   Loads after storagePail.js.  Exposes globalThis.StorageHeld. */
(function (root) {
  'use strict';
  const F = root.StorageFaces, A = root.StorageAnimals, X = A.X, CARD = A.CARD, C = root.CatchFill, memo = {};
  const face = (v, mat, tone, two) => { if (v.length === 3) v = [v[0], v[1], v[2], v[2]]; const f = { v, n: F.normal(v), mat, tone: tone || 0 }; if (two) f.twoSided = true; return f; };
  // a closed skin of rings of the same count, wound so that its outside is out
  function out(faces) { let c = [0, 0, 0], n = 0; for (const f of faces) for (const p of f.v) { c = c.map((q, i) => q + p[i]); n++; } c = c.map((q) => q / n); for (const f of faces) { if (f.twoSided) continue; const m = [0, 1, 2].map((i) => (f.v[0][i] + f.v[1][i] + f.v[2][i]) / 3 - c[i]); if (m[0] * f.n[0] + m[1] * f.n[1] + m[2] * f.n[2] < 0) { f.v = f.v[2] === f.v[3] || f.v[2].join() === f.v[3].join() ? [f.v[0], f.v[2], f.v[1], f.v[1]] : f.v.slice().reverse(); f.n = F.normal(f.v); } } return faces; }
  const fishMats = (k) => { const m = X.FISH[k], held = X.heldFaces(k).materials, o = {}; void m; for (const [n, id] of [['back', 'BACK'], ['side', 'SIDE'], ['belly', 'BELLY'], ['tail', 'FIN']]) o[k.toUpperCase() + '_' + id] = held[n].tones; return o; };
  /* a fish: a four-sided body through its own outline at four stations, a two-part tail, its back and belly fins as one thin sheet each */
  function fish(k, z) {
    const f = X.FISH[k], L = A.F.SPECIES[k].len * A.scales(k)[z], K = k.toUpperCase() + '_', st = [0.015, 0.2, 0.45, 0.72, 0.86], flat = k === 'flounder', w = flat ? 0.035 : 0.062 * (f.wf ? 1 : 1), fs = [], y = (u) => L * (0.5 - u);
    const ring = (u) => { const t = f.Top(u) * L, b = f.Bot(u) * L, s = w * L * Math.min(1, (t + b) / L / 0.18) + 0.002; return flat ? [[-t, y(u), 0.006], [0, y(u), 0.006 + s], [b, y(u), 0.006], [0, y(u), 0]] : [[-t, y(u), s], [0, y(u), 2 * s], [b, y(u), s], [0, y(u), 0]]; };
    const r = st.map(ring), mats = flat ? ['BACK', 'BACK', 'BELLY', 'BELLY'] : ['BACK', 'SIDE', 'BELLY', 'SIDE'];
    // x is toward the belly: a fish on its side shows its back at one edge and its belly at the other
    for (let i = 0; i + 1 < r.length; i++) for (let j = 0; j < (i === 3 ? 2 : 3); j++) { const q = (j + 1) % 4; fs.push(face([r[i][j], r[i][q], r[i + 1][q], r[i + 1][j]], K + mats[j], -2)); }
    out(fs); const e = r[4], c = e[1][2] * 0.6, tw = 0.09 * L, ty = y(1.0);
    fs.push(face([[e[0][0], e[0][1], c], [0, y(0.9), c], [0, y(0.95), c], [-tw, ty, c]], K + 'FIN', -2, true), face([[0, y(0.9), c], [e[2][0], e[2][1], c], [tw, ty, c], [0, y(0.95), c]], K + 'FIN', -2, true));
    const top = [0.3, 0.62], bot = [0.5, 0.74], zf = r[2][0][2]; const fin = (a, b, S, G) => face([[S * G(a) * L, y(a), zf], [S * (G(a) + 0.045) * L, y(a + 0.06), zf], [S * (G(b) + 0.03) * L, y(b), zf], [S * G(b) * L, y(b), zf]], K + 'FIN', -2, true);
    fs.push(fin(...top, -1, f.Top), fin(...bot, 1, f.Bot)); return { faces: fs, mats: fishMats(k), len: L };
  }
  const slab = (pts, z0, z1, k, mat, tone) => { const c = pts.reduce((a, p) => [a[0] + p[0] / pts.length, a[1] + p[1] / pts.length], [0, 0]), up = pts.map((p) => [c[0] + (p[0] - c[0]) * k, c[1] + (p[1] - c[1]) * k, z1]), lo = pts.map((p) => [p[0], p[1], z0]), fs = [];
    if (pts.length === 4) fs.push(face(up, mat, tone)); else { fs.push(face([up[0], up[1], up[2], up[3]], mat, tone), face([up[0], up[3], up[4], up[5]], mat, tone)); }
    pts.forEach((p, i) => { const j = (i + 1) % pts.length; fs.push(face([lo[i], lo[j], up[j], up[i]], mat, tone)); }); return out(fs); };
  const claw = (x, y, a, l, w, z, mat) => { const c = Math.cos(a), s = Math.sin(a), P = (u, v, h) => [x + u * c - v * s, y + u * s + v * c, h]; return out([face([P(-w, 0, z), P(w, 0, z), P(w * 0.7, l, z * 0.7), P(-w * 0.4, l, z * 0.7)], mat, -1.8), face([P(-w, 0, 0), P(-w, 0, z), P(-w * 0.4, l, z * 0.7), P(-w * 0.4, l, 0)], mat, -1.6), face([P(w, 0, z), P(w, 0, 0), P(w * 0.7, l, 0), P(w * 0.7, l, z * 0.7)], mat, -1.6)]); };
  function lobster() { const R = CARD.lobster.ramps, m = { LOBSTER: R.shell, LOBSTER_CLAW: R.claw }, q = (x0, y0, x1, y1) => [[-x0, y0], [x0, y0], [x1, y1], [-x1, y1]];
    const fs = slab(q(0.02, 0.085, 0.036, 0.0), 0, 0.055, 0.72, 'LOBSTER', -2).concat(slab(q(0.032, 0.0, 0.024, -0.11), 0, 0.04, 0.75, 'LOBSTER', -2.6), claw(-0.05, 0.07, 0.15, 0.105, 0.024, 0.03, 'LOBSTER_CLAW'), claw(0.05, 0.07, -0.15, 0.105, 0.03, 0.034, 'LOBSTER_CLAW'));
    fs.push(face([[-0.024, -0.11, 0.02], [0.024, -0.11, 0.02], [0.05, -0.16, 0.012], [-0.05, -0.16, 0.012]], 'LOBSTER', -1.4, true)); fs.forEach((f) => { if (f.twoSided && f.n[2] < 0) { f.v.reverse(); f.n = F.normal(f.v); } }); return { faces: fs, mats: m, len: 0.33 }; }
  function crab(k) { const s = k === 'crab' ? 1 : 0.5, R = CARD[k].ramps, U = k.toUpperCase(), m = { [U]: R.shell, [U + '_CLAW']: R.claw }, h = [[-0.05, 0.045], [0.05, 0.045], [0.085, 0.01], [0.045, -0.05], [-0.045, -0.05], [-0.085, 0.01]].map((p) => p.map((c) => c * s));
    const fs = slab(h, 0.012 * s, 0.05 * s, 0.62, U, k === 'crab' ? -2.2 : -1.8).concat(claw(-0.05 * s, 0.05 * s, 0.35, 0.07 * s, 0.02 * s, 0.03 * s, U + '_CLAW'), claw(0.05 * s, 0.05 * s, -0.35, 0.07 * s, 0.022 * s, 0.03 * s, U + '_CLAW'));
    for (const x of [-1, 1]) for (const y of [0.0, -0.03]) fs.push(face([[x * 0.07 * s, (y + 0.012) * s, 0.02 * s], [x * 0.115 * s, (y - 0.005) * s, 0.012 * s], [x * 0.115 * s, (y - 0.02) * s, 0.012 * s], [x * 0.065 * s, (y - 0.012) * s, 0.02 * s]], U, -2.4, true)); return { faces: fs, mats: m, len: 0.2 * s }; }
  function shell(k) { const s = { clam: [0.036, 0.024, 0.024], mussel: [0.034, 0.02, 0.022], oyster: [0.05, 0.036, 0.022], scallop: [0.05, 0.048, 0.02] }[k], q = [[-s[1], -s[0] * 0.7], [s[1], -s[0]], [s[1] * 0.8, s[0]], [-s[1] * 0.8, s[0] * 0.8]]; return { faces: slab(q, 0, s[2], 0.62, k.toUpperCase(), -2), mats: { [k.toUpperCase()]: CARD[k].ramps.shell }, len: s[0] * 2 }; }
  function animal(k, z) { const key = k + (z || 0); return memo[key] || (memo[key] = C.SHELLS[k] ? shell(k) : k === 'lobster' ? lobster() : C.CRUST[k] ? crab(k) : fish(k, z || 0)); }
  const r5 = (c) => +(+c).toFixed(5);
  // low: nothing lies below this height, for an animal rests on the ice and not in it
  function lay(c, look, step, max, low) {
    const laid = C.settle(c, look, 0), n = c.steps.indexOf(step), seen = C.compose(c, laid, step, 0).own, count = new Map(); for (const o of seen) if (o >= 0) count.set(o, (count.get(o) || 0) + 1);
    const mats = {}, faces = []; let used = [...count.keys()].sort((a, b) => count.get(b) - count.get(a) || a - b), sum = 0; const keep = [];
    for (const i of used) { const a = animal(laid[i].k, laid[i].z); if (sum + a.faces.length > max) continue; sum += a.faces.length; keep.push(i); }
    keep.sort((a, b) => a - b); void n;
    for (const i of keep) { const a = laid[i], an = animal(a.k, a.z), m = a.pic.im, zs = Math.max(low || 0, c.surface(a.step)) + (a.up || 0) / 24.5 * 0.5, mx = a.X + m.w / 2, my = a.Y + m.h / 2, h = (C.SHELLS[a.k] || (c.turnCost && !C.CRUST[a.k]) ? (a.h || 0) : a.head) * -Math.PI / 4;
      Object.assign(mats, an.mats); const ch = Math.cos(h), sh = Math.sin(h);
      const x = (mx - c.cx) / 32; let move;
      if (a.pic.stand) { const foot = (c.cy - (a.Y + m.h)) / 32, y = Math.max(-c.half[1], Math.min(c.half[1], (foot - (c.floor || 0) * F.CE) / F.SE)) * 0.6; // head down on the floor, tail up, its back turned to its heading
        move = (p) => { const u = p[0], v = p[2] - 0.02; return [x * 0.75 + u * Math.cos(h) - v * Math.sin(h), y + u * Math.sin(h) + v * Math.cos(h), (c.floor || 0) + 0.005 + an.len / 2 - p[1]]; }; }
      else { const y = Math.max(-c.half[1], Math.min(c.half[1], ((c.cy - my) / 32 - zs * F.CE) / F.SE)); move = (p) => [x + p[0] * ch - p[1] * sh, y + p[0] * sh + p[1] * ch, zs + p[2]]; }
      // (in the tray the fish of the faces lie along it, without the slant a single picture may give them)
      // nothing goes through the wall: under the rim it is drawn in, and what is too long for the mouth lies over the rim
      const keep = c.wall ? (p) => c.wall(p, a.pic.stand) : (p) => p;
      for (const f of an.faces) { const v = f.v.map((p) => keep(move(p)).map(r5)), g = Object.assign({}, f, { v, n: F.normal(v).map(r5), part: 'catch', animal: i }); if (a.s === 'belly') g.mat = g.mat.replace('_SIDE', '_BELLY').replace('_BACK', '_SIDE'); if (!f.twoSided) { const t0 = move([0, 0, 0]), t1 = move(f.n), d = t1.map((q, j) => q - t0[j]); if (d[0] * g.n[0] + d[1] * g.n[1] + d[2] * g.n[2] < 0) { g.v = g.v.slice().reverse(); g.n = F.normal(g.v).map(r5); } } faces.push(g); } }
    return { faces, mats, animals: keep.length, of: count.size };
  }
  function pail(step, look) { const P = root.StoragePail, fs = P.faces({ held: true }), dz = -(P.dims.high + P.dims.bail), got = step === 'empty' ? { faces: [], mats: {}, animals: 0 } : lay(P.container, look, step, 250 - fs.length);
    const all = fs.concat(got.faces.map((f) => Object.assign({}, f, { v: f.v.map((p) => [p[0], p[1], r5(p[2] + dz)]) }))).map((f) => { const o = { v: f.v.map((p) => p.map(r5)), n: f.n.map(r5), mat: f.mat, tone: f.tone, part: f.part }; if (f.twoSided) o.twoSided = true; return o; });
    return { id: 'pail', step, look: look || null, units: 'metres', grip: [0, 0, 0], light: 'tone step = round(light x 3 + 2.7 + tone), 0 to 4', keyline: false, animals: got.animals, materials: Object.assign({}, P.MATS, got.mats), faces: all }; }
  root.StorageHeld = { pail, animal, lay };
})(typeof globalThis !== 'undefined' ? globalThis : this);
