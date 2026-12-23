/* NINE MILE CREEK, THE ROOMS, PASS 1 (globalThis.NmcRooms): the shell of an inside, drawn on its building's own footprint.
   Metres from the building's ground point: +e east (picture right), +n north (away from the street), z up. Drawn through the shop
   fittings' camera (shop-fittings-1/lib/draw.cjs), so a room stands exactly where its front stood.
   THE CUT. The back wall and the outer side walls stand 2.7 m, so the camera sees the whole back wall. The street wall is cut at 0.3 m:
   its doors are gaps with a stone sill, its windows a glass line. Walls across the room are cut at 0.9 m, so nobody disappears behind one.
   Nothing loose is painted in. No light is painted in.
   Load after ShopFittings. */
(function (root) {
  'use strict';
  const SF = root.ShopFittings, L = SF.L, { box, plate } = L, hsh = SF.hsh, fl = Math.floor;
  const H = { full: 2.7, low: 0.9, front: 0.3, cap: 0.05 }, T = { out: 0.2, party: 0.14, low: 0.14 };
  const pick = (h, steps) => { let k = 0, t = 0; for (const [s, w] of steps) { t += w; k = s; if (h < t) return s; } return k; };
  // ---- floors: fn(e, n) -> [ramp, step]. Every board, tile and flag takes its own tone from its own place, so nothing repeats ---------------
  const FLOORS = {
    boards: (m, o) => { o = Object.assign({ w: 0.3, len: 2.6, lo: 2, s: 1 }, o); return (e, n) => { const r = fl(n / o.w), off = hsh(r, o.s, 3) * o.len, c = fl((e + 40 + off) / o.len), h = hsh(r, c, 7 + o.s); return [m, o.lo + pick(h, [[1, 0.5], [0, 0.34], [2, 0.16]])]; }; },
    boardsNS: (m, o) => { const f = FLOORS.boards(m, o); return (e, n) => f(n, e); },
    checker: (a, b, o) => { o = Object.assign({ s: 0.5, a: 4, b: 3 }, o); return (e, n) => { const i = fl((e + 40) / o.s), j = fl((n + 40) / o.s), w = hsh(i, j, 5) < 0.22 ? -1 : 0; return (i + j) % 2 ? [a, o.a + w] : [b, o.b + w]; }; },
    tiles: (m, o) => { o = Object.assign({ s: 0.375, lo: 3 }, o); return (e, n) => { const i = fl((e + 40) / o.s), j = fl((n + 40) / o.s); return [m, o.lo + pick(hsh(i, j, 9), [[0, 0.6], [1, 0.25], [-1, 0.15]])]; }; },
    parquet: (m, o) => { o = Object.assign({ s: 0.5, lo: 2 }, o); return (e, n) => { const i = fl((e + 40) / o.s), j = fl((n + 40) / o.s), u = (e + 40) / o.s - i, v = (n + 40) / o.s - j, k = fl(((i + j) % 2 ? u : v) * 4); return [m, o.lo + (((i + j) % 2) ? 1 : 0) + (hsh(i * 4 + k, j, 13) < 0.3 ? -1 : 0) + (k % 2 ? 0 : (hsh(i, j * 4 + k, 4) < 0.25 ? 1 : 0))]; }; },
    flags: (m, o) => { o = Object.assign({ r: 0.55, lo: 2 }, o); return (e, n) => { const j = fl((n + 40) / o.r), off = hsh(j, 2, 6); let x = (e + 40) / 0.9 + off, c = fl(x); const cut = 0.3 + 0.4 * hsh(c, j, 15), left = x - c < cut; const v = (n + 40) / o.r - j; if (v < 0.1) return [m, o.lo - 1]; return [m, o.lo + pick(hsh(c * 2 + (left ? 0 : 1), j, 17), [[0, 0.4], [1, 0.4], [2, 0.2]])]; }; },
    brick: (m, o) => { o = Object.assign({ lo: 2 }, o); return (e, n) => { const j = fl((n + 40) / 0.2), i = fl((e + 40) / 0.4 + (j % 2) * 0.5); return [m, o.lo + pick(hsh(i, j, 19), [[1, 0.5], [0, 0.3], [2, 0.2]])]; }; },
    slab: (m, o) => { o = Object.assign({ s: 1.8, lo: 3 }, o); return (e, n) => { const i = fl((e + 40) / o.s + 0.37 * (fl((n + 40) / o.s) % 3)), j = fl((n + 40) / o.s); return [m, o.lo + (hsh(i, j, 23) < 0.4 ? -1 : 0)]; }; },
    plain: (m, s) => () => [m, s == null ? 3 : s],
  };
  // ---- walls: fn(e, z) -> [ramp, step], skirting, a lower part to 0.95 m, a rail, and paint or paper above ------------------------------------
  const WALLS = {
    paint: (o) => (e, z) => { const t = o.trim || 'tvCream'; if (z < 0.17) return [t, 2]; if (z > 2.58) return [t, 3]; if (o.low && z < 0.95) return o.low(e, z); if (o.low && z < 1.04) return [t, 3]; return o.up(e, z); },
  };
  const board = (m, s, w) => (e) => { const i = fl((e + 40) / (w || 0.25)); return [m, s + (hsh(i, 3, 31) < 0.34 ? -1 : 0)]; };
  const flat = (m, s) => () => [m, s];
  const stripe = (a, sa, b, sb, w) => (e) => fl((e + 40) / (w || 0.25)) % 2 ? [a, sa] : [b, sb];
  const tileW = (m, s) => (e, z) => { const j = fl(z / 0.17), i = fl((e + 40) / 0.34 + (j % 2) * 0.5); return [m, s + pick(hsh(i, j, 41), [[0, 0.62], [1, 0.22], [-1, 0.16]])]; };
  const brickW = (m, s) => (e, z) => { const j = fl(z / 0.125), i = fl((e + 40) / 0.375 + (j % 2) * 0.5); return [m, s + pick(hsh(i, j, 43), [[0, 0.5], [1, 0.28], [-1, 0.22]])]; };
  const panel = (m, s) => (e, z) => { const u = ((e + 40) % 0.75), v = z; if (u < 0.09 || u > 0.66 || v < 0.27 || v > 0.86) return [m, s]; return [m, s - 1]; };
  const damask = (m, s) => (e, z) => { const i = fl((e + 40) / 0.5), j = fl(z / 0.42), u = ((e + 40) / 0.5 - i) * 2 - 1, v = (z / 0.42 - j) * 2 - 1; return [m, s + ((i + j) % 2 && Math.abs(u) + Math.abs(v) < 0.62 ? 1 : 0)]; };
  Object.assign(WALLS, { board, flat, stripe, tile: tileW, brick: brickW, panel, damask });
  // ---- the shell --------------------------------------------------------------------------------------------------------------------------------------
  const shoelace = (P) => P.reduce((a, p, i) => { const q = P[(i + 1) % P.length]; return a + p[0] * q[1] - q[0] * p[1]; }, 0) / 2;
  /* a wall between two plan points, t metres thick to its left (the inside), z0..z1; its cap in another tone */
  function wall(C, a, b, t, z1, mat, cap, tag, o) { o = o || {}; const d = Math.hypot(b[0] - a[0], b[1] - a[1]); if (d < 0.02) return; const nx = -(b[1] - a[1]) / d * t, ny = (b[0] - a[0]) / d * t, Q = [a, b, [b[0] + nx, b[1] + ny], [a[0] + nx, a[1] + ny]], z0 = o.z0 || 0;
    for (let i = 0; i < 4; i++) { const p = Q[i], q = Q[(i + 1) % 4]; L.F(C, [[p[0], p[1], z0], [q[0], q[1], z0], [q[0], q[1], z1], [p[0], p[1], z1]], mat, { tag, b: o.b || 0 }); } L.F(C, Q.map((p) => [p[0], p[1], z1]), cap || mat, { tag: tag + '.cut', b: o.capB || 0 }); }
  /* spec: see plans/*.js. Builds the bare room of one building */
  function shell(spec, front) { const C = SF.bag(spec.seed || 1), D = spec.backN != null ? spec.backN : (spec.n0 || 0) + spec.size[1], zF = front.floor, trim = spec.trim || 'tvCream', tall = spec.tall || H.full;
    const lift = (fn) => { const k = C.out.length; fn(); for (let i = k; i < C.out.length; i++) C.out[i].v = C.out[i].v.map((p) => [p[0], p[1], p[2] + zF]); };
    lift(() => {
      const poly = spec.outline; const pe = poly.map((p) => p[0]), pn = poly.map((p) => p[1]), inside = (e, n) => { let c = false; for (let i = 0, j = poly.length - 1; i < poly.length; j = i++) if ((poly[i][1] > n) !== (poly[j][1] > n) && e < (poly[j][0] - poly[i][0]) * (n - poly[i][1]) / (poly[j][1] - poly[i][1]) + poly[i][0]) c = !c; return c; };
      L.flat(C, Math.min(...pe), Math.max(...pe), Math.min(...pn), Math.max(...pn), -0.001, 'sfStone', { tag: 'ground' }).paint = (e, n) => { if (!inside(e, n)) return null; for (const R of spec.rooms) for (const q of R.areas) if (e >= q[0] - 1e-9 && e <= q[1] && n >= q[2] - 1e-9 && n <= q[3]) return R.floor(e, n); return [spec.gapFloor || 'sfTaupe', 1]; };
      // the ground step under the street wall
      // the back wall, room by room
      const back = D - T.out; for (const R of spec.rooms) for (const q of R.areas) if (q[3] > back - 0.3) L.F(C, [[q[0], back, 0], [q[1], back, 0], [q[1], back, tall], [q[0], back, tall]], 'tvCream', { tag: 'wall.back' }).paint = (e, n, z) => R.wall(e, z);
      const E = spec.edges; L.F(C, [[E.w, back, tall], [E.e, back, tall], [E.e, D, tall], [E.w, D, tall]], trim, { tag: 'wall.back.cut' });
      for (const [e0, n0] of [[E.w, E.wn != null ? E.wn : spec.n0 || 0], [E.e - T.out, E.en != null ? E.en : spec.n0 || 0]]) if (n0 < D - 0.01) { box(C, e0, e0 + T.out, n0, D, 0, tall, trim, { tag: 'wall.side' }); }   // en, wn: where the full side wall starts (a street side before it is cut low)
      // the street wall, cut low: solid pieces, windows as a glass line, doors as gaps with a sill
      for (const s of spec.street) { const [a, b] = s.line, len = Math.hypot(b[0] - a[0], b[1] - a[1]), u = [(b[0] - a[0]) / len, (b[1] - a[1]) / len], at = (t) => [a[0] + u[0] * t, a[1] + u[1] * t], pr = (p) => (p[0] - a[0]) * u[0] + (p[1] - a[1]) * u[1], off = (p) => Math.abs((p[0] - a[0]) * u[1] - (p[1] - a[1]) * u[0]);
        const on = (L2) => L2.filter((q) => off(q[0]) < 0.42 && off(q[1]) < 0.42 && pr(q[0]) > -0.1 && pr(q[1]) < len + 0.1).map((q) => [pr(q[0]), pr(q[1])].sort((x, y) => x - y)), doors = on(front.doors).filter(([p, q]) => q - p > 0.5), wins = on(front.windows).filter(([p, q]) => q - p > 0.3); s.found = { doors, wins };
        let t = 0; for (const [p, q] of doors.concat([[len, len]])) { wall(C, at(t), at(p), T.out, H.front, s.mat, s.mat, 'wall.street', { capB: 0 }); t = q; }
        for (const [p, q] of doors) { const x = at(p), y = at(q), nx = -u[1] * T.out, ny = u[0] * T.out; L.F(C, [[x[0], x[1], 0.002], [y[0], y[1], 0.002], [y[0] + nx, y[1] + ny, 0.002], [x[0] + nx, x[1] + ny, 0.002]], 'sfStone', { tag: 'sill', b: 0 }); }
        for (const [p, q] of wins) { const x = at(p), y = at(q), k0 = 0.06, k1 = 0.14, nx = -u[1], ny = u[0]; L.F(C, [[x[0] + nx * k0, x[1] + ny * k0, H.front + 0.002], [y[0] + nx * k0, y[1] + ny * k0, H.front + 0.002], [y[0] + nx * k1, y[1] + ny * k1, H.front + 0.002], [x[0] + nx * k1, x[1] + ny * k1, H.front + 0.002]], 'sfGlass', { tag: 'glassline', b: 0 }); } }
      // walls inside: ns party walls stand full, everything else is cut low
      for (const w of spec.walls || []) { const full = w.kind === 'party', z1 = full ? tall : w.h || H.low, t = w.t || (full ? T.party : T.low); const segs = (a, b, ds) => { const o = []; let s = a; for (const [p, q] of (ds || []).slice().sort((x, y) => x[0] - y[0])) { o.push([s, p]); s = q; } o.push([s, b]); return o.filter(([p, q]) => q - p > 0.01); };
        if (w.e != null) for (const [a, b] of segs(w.n0, w.n1, w.doors)) box(C, w.e - t / 2, w.e + t / 2, a, b, 0, z1, trim, { tag: 'wall.in' });
        else for (const [a, b] of segs(w.e0, w.e1, w.doors)) { box(C, a, b, w.n - t / 2, w.n + t / 2, 0, z1, trim, { tag: 'wall.in' }); const R = spec.rooms.find((r) => r.id === w.of); if (R) L.F(C, [[a, w.n - t / 2 - 0.002, 0], [b, w.n - t / 2 - 0.002, 0], [b, w.n - t / 2 - 0.002, z1], [a, w.n - t / 2 - 0.002, z1]], trim, { tag: 'wall.in.face' }).paint = (e, n, z) => R.wall(e, Math.min(z, 0.93)); }
        for (const [p, q] of w.doors || []) if (w.e != null) L.flat(C, w.e - t / 2, w.e + t / 2, p, q, 0.003, 'tvBark', { tag: 'sill' }); else L.flat(C, p, q, w.n - t / 2, w.n + t / 2, 0.003, 'tvBark', { tag: 'sill' }); }
      for (const w of front.backWindows || []) backWindow(C, w[0], w[1], back, spec.pane); for (const s of spec.stairs || []) stair(C, s); for (const d of spec.backDoors || []) backDoor(C, d, back);
    });
    return C; }
  /* a flight going up to the north along a side wall: 13 rises; the top treads go behind the cut */
  function stair(C, s) { const w = s.w || 0.95, k = 13, run = (s.n1 - s.n0) / k, rise = H.full / k; for (let i = 0; i < k; i++) { box(C, s.e, s.e + w, s.n0 + i * run, s.n0 + (i + 1) * run, 0, rise * (i + 1), 'tvOak', { tag: 'stair', topB: i % 2 ? 0 : -1, b: 0 }); }
    for (let i = 0; i < k; i++) L.flat(C, s.e + 0.2, s.e + w - 0.2, s.n0 + i * run, s.n0 + (i + 1) * run, rise * (i + 1) + 0.003, s.runner || 'sfRed', { tag: 'stair.runner', b: -1 });
    const e = s.rail === 'W' ? s.e + 0.03 : s.e + w - 0.03; L.stick(C, [e, s.n0 + 0.05, 1.0], [e, s.n0 + (s.n1 - s.n0) * 0.62, 2.62], 0.07, 'tvWalnut', { tag: 'stair.rail' }); box(C, e - 0.05, e + 0.05, s.n0, s.n0 + 0.1, 0, 1.12, 'tvWalnut', { tag: 'stair.newel' }); }
  /* a window in the back wall, seen from inside: sash, two panes over two, a sill. The glass is plain day glass; the game darkens it */
  function backWindow(C, a, b, n, m) { box(C, a - 0.09, b + 0.09, n - 0.04, n, 0.98, 2.22, m || 'tvCream', { tag: 'bwin.case', b: 1 }); const c = (a + b) / 2; for (const [p, q] of [[a + 0.02, c - 0.035], [c + 0.035, b - 0.02]]) for (const [z0, z1] of [[1.08, 1.58], [1.65, 2.13]]) plate(C, p, q, n - 0.045, z0, z1, 'sfSkyW', { tag: 'bwin.glass', b: z0 > 1.6 ? 2 : 1 }); box(C, a - 0.12, b + 0.12, n - 0.12, n, 0.92, 0.98, m || 'tvCream', { tag: 'bwin.sill', b: 1 }); }
  function backDoor(C, d, n) { const m = d.mat || 'sfGreen'; box(C, d.e0 - 0.09, d.e1 + 0.09, n - 0.05, n, 0, 2.14, 'tvCream', { tag: 'bdoor.case', b: 1 }); plate(C, d.e0, d.e1, n - 0.055, 0.02, 2.05, m, { tag: 'bdoor' }); for (const [a, b] of [[0.2, 0.95], [1.1, 1.85]]) plate(C, d.e0 + 0.12, d.e1 - 0.12, n - 0.06, a, b, b > 1.5 ? 'sfGlass' : m, { tag: 'bdoor.panel', b: b > 1.5 ? 0 : -1 }); plate(C, d.e1 - 0.1, d.e1 - 0.03, n - 0.062, 0.98, 1.07, 'tvBrass', { tag: 'bdoor.knob', b: 2 }); }
  root.NmcRooms = { VERSION: '1.0.0', H, T, FLOORS, WALLS, shell, shoelace, PLANS: {} };
})(typeof globalThis !== 'undefined' ? globalThis : this);
