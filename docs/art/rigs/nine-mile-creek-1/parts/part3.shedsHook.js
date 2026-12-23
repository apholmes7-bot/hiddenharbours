/* PART 3, THE SHEDS. Loaded between the wharf building kit's two files: it wraps WharfBuildingGeo2.assemble, so a build that carries o.nm (an
   owner's finish) gets its walls and roof re-dressed on the kit's own faces, and what the owner has added. A build without o.nm is the kit's own.
   Neither kit file is edited. Everything added is in plan metres about the shed's middle: e to the picture's right, n away, the front at n = -hl. */
(function (root) {
  'use strict';
  const G = root.WharfBuildingGeo2, NS = root.NmcStores, SL = root.NmcShoreLane, { F, box, stick, cyl, md, hsh } = NS.lib, { buoy } = SL.lib, fl = Math.floor;
  /* walls. Every repair is whole boards, whole laps or whole courses: rep = [a, b, z0, z1, step] in metres along the wall */
  const inRep = (rep, i, z) => { for (const [a, b, z0, z1, t] of rep || []) if (i >= a && i < b && z >= z0 && z < z1) return t; return 0; };
  const WALL = {
    batten: (rep) => (u, v) => { const i = fl(u / 0.5), j = md(u, 0.5); if (j < 0.07) return 1; if (j < 0.14) return -1; return inRep(rep, i, v); },
    shingle: (rep) => (u, v) => { const c = 0.3, row = fl(v / c); if (md(v, c) < 0.06) return -1; const uu = u + (row & 1) * 0.25; if (md(uu, 0.5) < 0.05 && md(v, c) < 0.14) return -1; return inRep(rep, fl(uu / 0.5), fl(v / c) * c + 0.01); },
    clap: (rep) => (u, v) => { const c = 0.26; if (md(v, c) < 0.06) return -1; return inRep(rep, u, fl(v / c) * c + 0.01); },
    tar: (rep) => (u, v) => { const j = md(u, 0.94); if (j < 0.1) return 1; if (md(v + (fl(u / 0.94) & 1) * 0.0, 1.15) < 0.05) return -1; return inRep(rep, fl(u / 0.94), v); },
    board: (rep) => (u, v) => { const i = fl(u / 0.31); if (md(u, 0.31) < 0.05) return -1; const r = inRep(rep, i, v); return r || (hsh(i, 5, 17) < 0.3 ? -1 : 0); },
    corr: (rep) => (u, v) => { const r = inRep(rep, fl(u / 0.8), v); if (md(v, 1.7) < 0.05) return -1; return md(u, 0.2) < 0.07 ? -1 : r; },
  };
  /* each owner's finish. body, front, roof, door, trim: ramps by name (NmcStores.RAMP or G.BODY); wall: [kind, repairs]; add: what the owner built or hung */
  const FIN = {
    leo: { body: 'blueS', wall: ['batten', [[2, 4, 3.4, 9, 1]]], roof: ['nmRoofSlate', 'nmShingleE'], trim: 'trimW', door: 'trimW', add: ['stair', 'buoysR', 'loftLight'] },
    marie: { body: 'barn', wall: ['board', [[2, 5, 0, 1.4, 1]]], roof: ['nmTar', 'nmShingleC'], trim: 'trimW', door: 'trimW', add: ['buoysL', 'bench'], side: 'shingle' },
    yvette: { body: 'shingleG', wall: ['shingle', [[6, 9, 2.6, 4.1, 1]]], roof: ['nmRoofCedar', 'nmShingleB'], trim: 'teal', door: 'teal', add: ['net', 'oilskins'] },
    ross: { body: 'butter', wall: ['clap', [[0.4, 1.0, 0.6, 1.5, -1]]], roof: ['nmRoofGreen', 'nmSeam'], trim: 'awnG', door: 'awnG', add: ['leanE', 'buoysL'] },
    hughie: { body: 'nmTar', wall: ['tar', [[3, 4, 2.6, 3.8, 1], [0, 1, 0.4, 1.55, 1]]], roof: ['rust', 'nmCorr'], trim: 'shingle', door: 'shingle', add: ['trapsR'] },
    celeste: { body: 'clapT', wall: ['clap', [[2.9, 3.8, 0.5, 1.3, 1]]], roof: ['nmRoofBrown', 'nmShingleA'], trim: 'cream', door: 'prodO', add: ['buoysL', 'flowers'] },
    alma: { body: 'trimW', side: 'shingle', wall: ['board', [[1, 3, 0.4, 1.3, -1]]], roof: ['nmRoofRed', 'nmShingleD'], trim: 'navy', door: 'navy', add: ['net'] },
    dan: { body: 'shingle', wall: ['board', [[0, 2, 0.4, 2.2, 1]]], roof: ['nmRoofMoss', 'nmShingleB'], trim: 'shingleG', door: 'prodY', add: ['oilskins'], tarp: true },
    bait: { body: 'galv', wall: ['corr', [[1, 2, 0.4, 2.1, -1]]], roof: ['steel', 'nmSeam'], trim: 'trimW', door: 'blueS', add: ['barrels', 'doorCrack'] },
    trapstore: { body: 'clapG', wall: ['batten', [[10, 13, 0.45, 2.0, -1]]], roof: ['nmRoofBrown', 'nmShingleC'], trim: 'cream', door: 'cream', add: ['leanW', 'trapsR', 'lowLight'] },
  };
  /* the owners' own buoy colours: the scheme each boat owner's record names (Assets/_Project/Data/Boats/Owners/*.asset, BuoyScheme), its three
     colours from the buoy rig itself. checks/check.cjs reads the records again and compares. */
  const SCHEME = { leo: 'LobsterBoat', marie: 'CapeIslander', yvette: 'CoastalPacket', ross: 'SternTrawler', hughie: 'SideDragger', celeste: 'Tanker', alma: 'Dory', dan: 'Punt' };
  { const h2 = (h) => [1, 3, 5].map(i => parseInt(h.slice(i, i + 2), 16)), at = (h, t) => '#' + h2(h).map(v => Math.max(0, Math.min(255, Math.round(t < 0 ? v * (1 + t) : v + (255 - v) * t))).toString(16).padStart(2, '0')).join(''); for (const k in SCHEME) { const s = root.BuoyIso.SCHEMES[SCHEME[k]]; FIN[k].buoys = ['pri', 'sec', 'top'].map(p => { const n = 'nmBuoy_' + SCHEME[k] + '_' + p; NS.RAMP[n] = [-0.55, -0.38, -0.2, 0, 0.12, 0.26].map(t => at(s[p], t)); return n; }); } }
  const NAMES = new Set(); const T = (m) => { NAMES.add(m); return 't_' + m; };
  const own = G.assemble, ownMats = G.mats;
  for (const k in NS.RAMP) G.RAMP['t_' + k] = NS.RAMP[k];
  NS.lib.TEX.nmCorr = (u, v) => (md(v, 1.9) < 0.07 ? -1 : md(u, 0.4) < 0.1 ? -1 : (fl(u / 1.2) === 3 && v > 1.9 && v < 3.8 ? 1 : 0)); NS.lib.TEX.nmCorr.nm = 'corr';
  const trap = (C, e, n, z, m) => root.NineMileCreek1.trapModel(C, e, n, z, m);
  const q0 = (C) => C.hl;
  const ADD = {
    // an outside stair up the east wall to the net loft's own door
    stair(C, q) { const e0 = q.hw + 0.12, e1 = e0 + 0.95, k = 11, n0 = -q.hl + 0.5, zt = q.eave - 0.9, dn = 0.36; for (let i = 0; i < k; i++) { const z = (i + 1) * zt / k; box(C, e0, e1, n0 + i * dn, n0 + (i + 1) * dn + 0.04, z - 0.08, z, 'nmCanvas', { tag: 'nm.stair', topB: 1 }); box(C, e0, e1, n0 + (i + 1) * dn, n0 + (i + 1) * dn + 0.03, z - 0.08, z + zt / k - 0.05, 'nmCanvas', { tag: 'nm.stair', b: -1 }); }
      const nE = n0 + k * dn; box(C, e0, e1 + 0.15, nE, nE + 1.3, zt - 0.1, zt, 'nmCanvas', { tag: 'nm.stair', topB: 1 }); for (const n of [nE, nE + 1.25]) stick(C, [e1 + 0.05, n, 0], [e1 + 0.05, n, zt + 0.95], 0.1, 'trimW', { tag: 'nm.stairPost' }); stick(C, [e1 + 0.05, n0, 0], [e1 + 0.05, n0, 0.95], 0.1, 'trimW', { tag: 'nm.stairPost' }); stick(C, [e1 + 0.05, n0, 0.95], [e1 + 0.05, nE, zt + 0.95], 0.08, 'trimW', { tag: 'nm.stairRail' }); stick(C, [e1 + 0.05, nE, zt + 0.95], [e1 + 0.05, nE + 1.25, zt + 0.95], 0.08, 'trimW', { tag: 'nm.stairRail' }); stick(C, [e1, n0, 0.02], [e1, nE, zt - 0.05], 0.14, 'nmCanvas', { tag: 'nm.stair', b: -1 }); },
    // a lean-to on one side: a shed roof, a boarded front, its own low door
    leanE(C, q) { ADD.lean(C, q, 1); }, leanW(C, q) { ADD.lean(C, q, -1); },
    lean(C, q, s) { const w = 1.35, a = q.hw + 0.02, n0 = -q.hl + 1.1, n1 = q.hl - 1.2, zi = q.fz + 2.35, zo = 1.75, E = (x) => s * (a + x), lo = Math.min(E(0), E(w)), hi = Math.max(E(0), E(w)); F(C, [[lo, n0, 0], [hi, n0, 0], [hi, n0, s > 0 ? zo : zi], [lo, n0, s > 0 ? zi : zo]], 'shingle', { tag: 'nm.lean', tex: WALL.board([[1, 2, 0, 3, -1]]), uv: [[0, 0], [w, 0], [w, s > 0 ? zo : zi], [0, s > 0 ? zi : zo]] });
      box(C, Math.min(E(w - 0.05), E(w)), Math.max(E(w - 0.05), E(w)), n0, n1, 0, zo, 'shingle', { tag: 'nm.lean' }); const r = (x, n, z) => [E(x), n, z]; const P = [r(-0.05, n0 - 0.25, zi + 0.08), r(w + 0.22, n0 - 0.25, zo - 0.02), r(w + 0.22, n1, zo - 0.02), r(-0.05, n1, zi + 0.08)]; F(C, s > 0 ? P : P.slice().reverse(), 'nmRoofCedar', { tag: 'nm.leanRoof', tex: root.NineMileCreek1 ? NS.lib.TEX.nmShingle0 : null, uv: s > 0 ? [[0, 1.6], [0, 0], [n1 - n0, 0], [n1 - n0, 1.6]] : [[n1 - n0, 1.6], [n1 - n0, 0], [0, 0], [0, 1.6]] });
      stick(C, r(-0.05, n0 - 0.26, zi), r(w + 0.22, n0 - 0.26, zo - 0.1), 0.1, 'trimW', { tag: 'nm.leanTrim' }); const d0 = E(0.3), d1 = E(1.05); box(C, Math.min(d0, d1), Math.max(d0, d1), n0 - 0.04, n0, 0.05, 1.62, q.door, { tag: 'nm.leanDoor', tex: NS.lib.TEX.nmPlankV }); },
    buoysL(C, q) { ADD.wallBuoys(C, q, -1); }, buoysR(C, q) { ADD.wallBuoys(C, q, 1); },
    wallBuoys(C, q, s) { const gap = q.hw - q.dw / 2 - 0.25, n = -q.hl - 0.14, cols = Math.max(2, Math.min(4, fl(gap / 0.3))); for (const z of [q.fz + 2.35, q.fz + 1.55]) { const eA = s * (q.dw / 2 + 0.3), eB = s * (q.hw - 0.12); stick(C, [eA, n + 0.08, z + 0.32], [eB, n + 0.08, z + 0.32], 0.07, 'wood', { tag: 'nm.pegRail' }); for (let i = 0; i < cols; i++) { const e = eA + (eB - eA) * (i + 0.5) / cols; cyl(C, e, n, 0.115, z - 0.34, z + 0.02, 7, q.buoys[0], { tag: 'nm.buoy' }); cyl(C, e, n, 0.115, z - 0.2, z - 0.08, 7, q.buoys[1], { tag: 'nm.buoyBand' }); cyl(C, e, n, 0.09, z + 0.02, z + 0.12, 7, q.buoys[2], { tag: 'nm.buoy', top: q.buoys[2] }); } } },
    bench(C, q) { const e = q.hw - 1.05, n = -q.hl - 0.45; box(C, e - 0.75, e + 0.75, n - 0.18, n + 0.18, 0.42, 0.5, 'cedarN', { tag: 'nm.bench', topB: 1 }); for (const d of [-0.6, 0.6]) box(C, e + d - 0.06, e + d + 0.06, n - 0.15, n + 0.15, 0, 0.42, 'cedarN', { tag: 'nm.bench' }); },
    net(C, q) { const s = q.dw / 2 + 0.2, a = s, b = q.hw - 0.08, n = -q.hl - 0.1, z = q.fz + 2.3; if (b - a < 0.4) return; F(C, [[a, n - 0.12, z - 1.75], [b, n - 0.16, z - 1.55], [b, n, z], [a, n, z]], 'nmTarpG', { tag: 'nm.net', tex: NET, uv: [[0, 0], [b - a, 0.2], [b - a, 1.75], [0, 1.75]] }); stick(C, [a - 0.08, n, z], [b + 0.06, n, z], 0.09, 'cedarN', { tag: 'nm.netPole' }); for (let e = a + 0.12; e < b; e += 0.3) box(C, e - 0.05, e + 0.05, n - 0.08, n, z - 0.07, z + 0.06, 'prodO', { tag: 'nm.netFloat' }); },
    oilskins(C, q) { const a = -q.hw + 0.05, n = -q.hl - 0.05, b = a - 1.55, z = 2.0; stick(C, [b, n - 0.1, 0], [b, n - 0.1, z + 0.15], 0.1, 'shingleG', { tag: 'nm.linePost' }); stick(C, [b, n - 0.1, z], [a, n, z + 0.05], 0.035, 'wood', { tag: 'nm.line' }); coat(C, b + 0.42, n - 0.06, z - 0.02, 'nmOil'); coat(C, b + 1.12, n - 0.04, z, 'prodO'); },
    trapsR(C, q) { const e = q.hw - 0.45, n = -q.hl - 0.5; trap(C, e, n, 0, 'nmWireY'); trap(C, e - 0.06, n + 0.02, 0.36, 'nmWireG'); trap(C, e + 0.05, n, 0.72, 'nmWireY'); },
    /* the three big barns' lights, one kind each: a loft window, a crack between the doors, a low window by the lean-to */
    pane(C, e, z, w, h) { const n = -q0(C) - 0.02; box(C, e - w / 2 - 0.09, e + w / 2 + 0.09, n - 0.05, n, z - 0.09, z + h + 0.09, 'trimW', { tag: 'nm.barnSash' }); F(C, [[e - w / 2, n - 0.06, z], [e + w / 2, n - 0.06, z], [e + w / 2, n - 0.06, z + h], [e - w / 2, n - 0.06, z + h]], 'glass', { tag: 'nm.barnGlass' }); box(C, e - 0.035, e + 0.035, n - 0.09, n - 0.06, z, z + h, 'trimW', { tag: 'nm.barnSash' }); box(C, e - w / 2, e + w / 2, n - 0.09, n - 0.06, z + h / 2 - 0.035, z + h / 2 + 0.035, 'trimW', { tag: 'nm.barnSash' }); },
    loftLight(C, q) { C.hl = q.hl; ADD.pane(C, -2.45, 3.95, 0.85, 1.05); }, lowLight(C, q) { C.hl = q.hl; ADD.pane(C, -2.65, 1.45, 0.95, 0.85); },
    doorCrack(C, q) { const n = -q.hl - 0.09; F(C, [[-0.05, n, q.fz + 0.05], [0.05, n, q.fz + 0.05], [0.05, n, q.fz + q.dh - 0.1], [-0.05, n, q.fz + q.dh - 0.1]], 'dark', { tag: 'nm.barnCrack' }); F(C, [[-q.dw / 2 + 0.15, n, q.fz + 0.0], [q.dw / 2 - 0.15, n, q.fz + 0.0], [q.dw / 2 - 0.15, n, q.fz + 0.08], [-q.dw / 2 + 0.15, n, q.fz + 0.08]], 'dark', { tag: 'nm.barnCrack' }); },
    barrels(C, q) { for (const [e, n, m] of [[q.hw - 0.4, -q.hl - 0.45, 'blue'], [q.hw - 1.05, -q.hl - 0.5, 'blue'], [q.hw - 0.75, -q.hl - 0.95, 'galv']]) { cyl(C, e, n, 0.29, 0, 0.88, 10, m, { tag: 'nm.barrel', top: m, topB: 1 }); cyl(C, e, n, 0.31, 0.56, 0.64, 10, m, { tag: 'nm.barrelHoop', b: -1 }); } },
    flowers(C, q) { const e = q.hw - 0.4, n = -q.hl - 0.42; box(C, e - 0.3, e + 0.3, n - 0.2, n + 0.2, 0, 0.32, 'nmConc', { tag: 'nm.tub', top: 'soil' }); cyl(C, e, n, 0.24, 0.3, 0.6, 8, 'leaf', { tag: 'nm.greens', top: 'red' }); },
  };
  const NET = (u, v) => (md(u + v, 0.25) < 0.06 || md(u - v, 0.25) < 0.06) ? 1 : 0;
  function coat(C, e, n, z, m) { F(C, [[e - 0.2, n, z - 0.85], [e + 0.2, n, z - 0.85], [e + 0.15, n, z - 0.02], [e - 0.15, n, z - 0.02]], m, { tag: 'nm.coat' }); F(C, [[e - 0.34, n - 0.01, z - 0.62], [e - 0.22, n - 0.01, z - 0.66], [e - 0.1, n - 0.01, z - 0.08], [e - 0.18, n - 0.01, z - 0.04]], m, { tag: 'nm.coat', b: -1 }); F(C, [[e + 0.22, n - 0.01, z - 0.66], [e + 0.34, n - 0.01, z - 0.62], [e + 0.18, n - 0.01, z - 0.04], [e + 0.1, n - 0.01, z - 0.08]], m, { tag: 'nm.coat', b: -1 }); box(C, e - 0.09, e + 0.09, n - 0.02, n + 0.02, z - 0.04, z + 0.1, m, { tag: 'nm.coat', b: 1 }); }
  G.assemble = function (o, dir, lc) { const C = own(o, dir, lc); if (!o || !o.nm || C.s.cut) return C; const f = FIN[o.nm], s = C.s; if (!f) throw new Error('no finish ' + o.nm);
    const wt = WALL[f.wall[0]](f.wall[1]), st = WALL[f.side || f.wall[0]]([]), rt = NS.lib.TEX[f.roof[1]], RF = T(f.roof[0]);
    /* the kit's own identical heap of traps by the door, its buoys on the corner post and its patches go */
    C.out = C.out.filter(q => !/^(yard\.traps|show\.buoys)/.test(q.tag || ''));
    for (const q of C.out) { const t = q.tag || ''; if (/^(show\.front|wall\.(side|back))$/.test(t) && (q.mat === 'body' || q.mat === 'bare')) { const fr = t === 'show.front'; q.mat = T(fr || !f.side ? f.body : 'shingle'); q.tex = fr || !f.side ? wt : st; }
      else if (t === 'roof') { q.mat = RF; q.tex = rt; } else if (t === 'roof.ridge' || t === 'show.cupola' && q.mat === 'roof' || t === 'show.hood' && q.mat === 'roof') { q.mat = RF; q.tex = null; }
      else if (q.mat === 'trim') { q.mat = T(f.trim); } else if (q.mat === 'door' || t === 'door.main' && q.mat === 'body') { q.mat = T(f.door); }
      if (t === 'door.main' && q.mat === 't_' + f.trim && f.door !== f.trim) q.mat = T(f.trim); }
    const L = { out: [], lamps: [], st: [] }, q = { hw: s.hw, hl: s.hl, dw: s.dw, dh: s.dh, fz: s.fH, eave: s.eaveZ, ridge: s.ridgeZ, buoys: f.buoys || ['trimW', 'red', 'yel'], door: f.door }; for (const a of f.add || []) ADD[a](L, q);
    for (const x of L.out) { x.mat = T(x.mat); C.out.push(x); } return C; };
  root.NmSheds = { SCHEME, FIN, WALL, coat, NET };
})(typeof globalThis !== 'undefined' ? globalThis : this);
