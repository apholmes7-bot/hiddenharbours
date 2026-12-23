/* RICE POINT: THE WRECK (globalThis.RptWreck). The stern trawler on the beach, as she lies today. Load after sternTrawlerIsoRig.js.

   She is the game's own hull (Data/Wrecks/RicePointSternTrawler.asset: boat.stern_trawler at (-120, -124), heading 85, heel -65), and
   she stays that hull: the same offsets, the same 38.0 x 9.0 m, the same frame (+x starboard, +y bow, +z up, metres, origin amidships
   at the keel bottom on the centreline), the same heading. What changes is her faces. Heeled 65 degrees onto her port side with her
   bow to the east, she shows the camera her bottom, her starboard topsides turned to the sky and the starboard side of her house;
   her deck looks away. So the ruin is where it is seen:
     - her plating in cells of about 0.2 m, each plate its own tone: chalked paint, red lead, rust from the rail and in a run under
       every freeing port, weed below, a pale barnacle belt along the old waterline;
     - three holes stove in, frames showing in the dark: the big one amidships at the turn of the bilge, a small one forward, and the
       long one on the low (port) side, which only a walker from the north sees;
     - her glass: broken, boarded or gone, none whole; her rails bent in one stretch and missing in three; her mast carried away to a stump; rigging, rafts, totes and trawl doors gone; the stern ramp silted with sand; the name rubbed out at the bow.

   API: faceList(state) in the form SternTrawlerIso.faceList returns ({ v, mat, b, db, lv, ro, it }, the same order of fields and winding),
   MATS / matsFor() (her materials: the rig's 'wrecked' scheme with no dither, and fourteen of her own), footprint() (where she blocks a
   walker, and the clear ring round her), pose, render({ heading, heel, faces, mats }) (a picture through the fixed camera, 32 px a metre),
   GAIN BIAS LN BAYER passed through. Nothing is random: every choice is a hash of its place. No lamp, no emitter. */
(function (root) {
  'use strict';
  const T = root.SternTrawlerIso; if (!T) throw new Error('rptWreck.js: load sternTrawlerIsoRig.js first');
  const fl = Math.floor, DEG = Math.PI / 180, L = T.loa, HB = 4.5, DECK = T.cockpitZ;
  const hsh = (a, b, s) => { let h = Math.imul(a | 0, 374761393) + Math.imul(b | 0, 668265263) + Math.imul(s | 0, 1274126177) | 0; h ^= h >>> 13; h = Math.imul(h, 1103515245) | 0; h ^= h >>> 16; return (h >>> 0) / 4294967296; };
  const vn = (x, y, s) => { const i = fl(x), j = fl(y), u = x - i, v = y - j, a = u * u * (3 - 2 * u), b = v * v * (3 - 2 * v), l = (p, q, t) => p + (q - p) * t; return l(l(hsh(i, j, s), hsh(i + 1, j, s), a), l(hsh(i, j + 1, s), hsh(i + 1, j + 1, s), a), b); };
  const POSE = { heading: 85, heel: -65, at: [-120, -124] };

  // ---- materials ---------------------------------------------------------------------------------------------------------------------
  const W = T.matsFor('wrecked').MATS, MATS = {}; for (const k in W) MATS[k] = { ramp: W[k].ramp, off: W[k].off || 0, dith: 0 };
  const own = { wPaint: ['#3e4744', '#4d5753', '#5d6863', '#6d7873', '#7e8983', '#909a93'], wPaintB: ['#3b4445', '#4a5455', '#596465', '#697575', '#7a8685', '#8c9796'], wLead: ['#43352e', '#54443b', '#665348', '#786356', '#8b7464', '#9e8674'],
    wRust: ['#38241b', '#4a2f22', '#5e3c2b', '#734a35', '#885a41', '#9c6c50'], wRustD: ['#291b16', '#37241c', '#472e23', '#58392b', '#6a4635', '#7c5542'], wWeed: ['#23271b', '#2f3423', '#3c422d', '#4a5138', '#596144', '#6a7253'], wWeedB: ['#2d2a1b', '#3a3623', '#48432c', '#575136', '#676042', '#787150'],
    wFlat: ['#3a4030', '#444b38', '#4f5641', '#5b634b', '#687057', '#757e63'], wFlatB: ['#46402f', '#514b38', '#5d5642', '#69624c', '#766f57', '#847c63'], wFlatR: ['#4e362a', '#5a4033', '#674b3c', '#755746', '#836351', '#91705d'],
    wBarn: ['#494d44', '#595d53', '#6a6e62', '#7b7f72', '#8d9183', '#9fa395'], wHole: ['#0f1113', '#14171a', '#1a1e21', '#212629', '#292e32', '#32383c'], wPly: ['#5b4d3a', '#6e5e48', '#827058', '#968369', '#aa977c', '#bcaa90'], wSand: ['#6d6350', '#80755f', '#94886f', '#a79b80', '#b9ad92', '#cabfa5'] };
  for (const k in own) MATS[k] = { ramp: own[k], off: 0, dith: 0 }; MATS.hull = { ramp: own.wPaint, off: 0, dith: 0 }; MATS.boot = { ramp: own.wWeed, off: 0, dith: 0 };

  // ---- the shell: cells, each a material ----------------------------------------------------------------------------------------------
  /* girth s from the keel: across the bottom, then up the side; the holes are ellipses in (y, s), ragged */
  const girth = (p) => p[2] < 0.66 && Math.abs(p[0]) < T.loft.station(Math.max(0, Math.min(1, (p[1] + L / 2) / L))).wb - 0.12 ? Math.abs(p[0]) : 4 + p[2];
  const HOLES = [{ side: 1, y: -5.6, s: 5.0, ry: 3.2, rs: 1.15 }, { side: 1, y: 9.6, s: 5.0, ry: 1.15, rs: 0.6 }, { side: -1, y: 1.0, s: 5.6, ry: 5.2, rs: 1.6 }];
  function holeAt(p) { const s = girth(p), side = p[0] < 0 ? -1 : 1; for (const h of HOLES) if (h.side === side) { const d = Math.hypot((p[1] - h.y) / h.ry, (s - h.s) / h.rs) + (hsh(fl(p[1] / 0.3), fl(s / 0.28), 5) - 0.5) * 0.34; if (d < 1) return 2; if (d < 1.22) return 1; } return 0; }
  const PORTS = [-16.4, -13.9, -11.2, -8.8, -6.1, -3.3, -0.9, 1.8, 4.4, 7.0, 9.4];
  const sheer = (y) => T.loft.sheerZ(y);
  /* a cell of the outer shell by its middle (metres) -> [material, tone] */
  function skinAt(p) { const y = p[1], z = p[2], side = p[0] < 0 ? -1 : 1, s = girth(p), n1 = vn(y / 1.7, s / 0.9, 11), n2 = vn(y / 0.8, s / 0.5, 13), h = hsh(fl(y / 0.62), fl(s / 0.5), 17);
    if (s < 4) { const w = vn(y / 2.6, s / 1.2, 15); return w > 0.66 ? ['wFlatR', 0] : [w < 0.4 ? 'wFlatB' : 'wFlat', w < 0.24 ? 0.6 : 0]; }     // the flat of her bottom: weed, big rust patches
    if (z < 1.62) { if (z > 1.0 && n2 + (z - 1.0) * 0.4 > 0.72) return ['wBarn', h < 0.35 ? -0.6 : 0]; if (n1 > 0.72) return ['wRustD', 0.5]; return [n1 < 0.45 ? 'wWeed' : 'wWeedB', h < 0.25 ? -0.6 : 0]; }
    if (z < 2.15 && n2 + (2.15 - z) * 0.5 > 0.62) return [n1 > 0.6 ? 'wWeed' : 'wBarn', 0];
    const top = sheer(Math.max(-18.9, Math.min(18.9, y))) - z; for (const q of PORTS) { const d = Math.abs(y - q - 0.15 * Math.sin(z * 3 + q)), len = 1.1 + 1.7 * hsh(fl(q * 10), side, 19), dn = 3.75 - z; if (dn > -0.2 && dn < len && d < 0.34 - 0.2 * dn / len) return [dn < len * 0.55 ? 'wRustD' : 'wRust', 0]; }
    if (top < 0.35 + 0.35 * n2) return [n2 > 0.55 ? 'wRustD' : 'wRust', h < 0.4 ? -0.5 : 0]; if (n1 > 0.68) return [n1 > 0.75 ? 'wRust' : 'wLead', 0];
    if (y > 13.0 && y < 16.6 && z > 5.1 && z < 5.75) return ['wPaintB', fl((y - 13) / 0.6) % 2 ? 0.7 : 0.2];                              // where the name was: the ghost of its blocks, scraped
    const pl = hsh(fl((y + (fl(z / 1.1) & 1) * 1.2) / 2.4), fl(z / 1.1), 23 + side); return [pl > 0.72 ? 'wPaintB' : 'wPaint', pl < 0.3 ? -0.6 : pl > 0.5 && pl < 0.66 ? 0.6 : 0]; }
  const lerp3 = (a, b, t) => [a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t, a[2] + (b[2] - a[2]) * t], dist = (a, b) => Math.hypot(a[0] - b[0], a[1] - b[1], a[2] - b[2]);
  const normal = (v) => { let x = 0, y = 0, z = 0; for (let i = 0; i < v.length; i++) { const a = v[i], b = v[(i + 1) % v.length]; x += (a[1] - b[1]) * (a[2] + b[2]); y += (a[2] - b[2]) * (a[0] + b[0]); z += (a[0] - b[0]) * (a[1] + b[1]); } const m = Math.hypot(x, y, z) || 1; return [x / m, y / m, z / m]; };
  /* a shell quad as cells of about 0.2 m, neighbours alike joined along its first side; a hole's cells drop in behind the plating with
     its frames standing in them, the plate round it buckled in */
  function shell(f, out) { const v = f.v, w = Math.max(dist(v[0], v[1]), dist(v[3], v[2])), h = Math.max(dist(v[1], v[2]), dist(v[0], v[3])), nu = Math.max(1, Math.round(w / 0.24)), nv = Math.max(1, Math.round(h / 0.2)), N = normal(v), at = (i, j) => lerp3(lerp3(v[0], v[1], i / nu), lerp3(v[3], v[2], i / nu), j / nv);
    for (let j = 0; j < nv; j++) { let run = null; const flush = (i) => { if (!run) return; const q = [at(run.i, j), at(i, j), at(i, j + 1), at(run.i, j + 1)].map(p => [p[0] - N[0] * run.d, p[1] - N[1] * run.d, p[2] - N[2] * run.d]); out.push({ v: q, mat: run.m, b: (f.b || 0) + run.b, db: f.db || 0, lv: f.lv, ro: f.ro, it: f.it }); run = null; };
      for (let i = 0; i < nu; i++) { const c = at(i + 0.5, j + 0.5), k = holeAt(c); let m, b, d = 0; if (k === 2) { const rib = fl((c[1] + 100) / 0.3) % 4 === 0; m = rib ? 'wRustD' : 'wHole'; b = rib ? 0 : -0.4; d = rib ? 0.14 : 0.42; } else if (k === 1) { m = 'wRustD'; b = -0.7; d = 0.1; } else [m, b] = skinAt(c);
        if (!run || run.m !== m || run.b !== b || run.d !== d) { flush(i); run = { i, m, b, d }; } } flush(nu); } }

  // ---- what stands on her ---------------------------------------------------------------------------------------------------------------
  const mid = (f) => { const q = [0, 0, 0]; for (const p of f.v) for (let i = 0; i < 3; i++) q[i] += p[i] / f.v.length; return q; };
  const GAPS = [[-15.5, -12.6], [-1.6, 1.0], [11.6, 13.4]], BENT = [[4.6, 8.4, 0.75], [14.2, 17.8, 0.6]];
  const bend = (p, r) => { const t = (p[1] - r[0]) / (r[1] - r[0]); if (t <= 0 || t >= 1) return p; const k = Math.sin(t * Math.PI) * r[2], sg = p[0] < 0 ? -1 : 1; return [p[0] + sg * k * 0.55, p[1], p[2] - k * 0.6]; };
  /* the mast (level 7, on the wheelhouse top) has carried away: a stump stands, the rest lies on the sand (RptShore wreckMast) */
  const STUMP = 9.95;
  let cached = null;
  function build(state) { const src = T.faceList(state || {}), out = []; let pane = 0;
    for (const f of src) { const c = mid(f), k = f.mat; const keep = (o) => out.push(Object.assign({}, f, o || {}));
      if (k === 'safe' || k === 'net') continue;                                                                                          // rafts, rings, totes, the net: taken off her or washed out
      if ((k === 'hull' || k === 'boot' || k === 'cove') && f.ro === 0 && f.v.length === 4) { shell(f, out); continue; }
      if (f.lv === 5 && f.ro === 4) continue;                                                                                             // the trawl doors, sold
      if (f.lv === 7 && f.ro === 9 && k === 'steel') continue;                                                                             // the stays
      if (f.lv === 7 && Math.max(...f.v.map(p => p[2])) > STUMP) { if (Math.min(...f.v.map(p => p[2])) < STUMP - 0.3 && k === 'buff') keep({ v: f.v.map(p => [p[0], p[1], Math.min(p[2], STUMP + 0.25 * hsh(fl(p[0] * 9), fl(p[1] * 9), 3))]), mat: 'wRustD' }); continue; }
      if (k === 'cream' && f.lv === 0 && c[2] < 4.0) continue;                                                                             // the draught marks, weathered off
      if (k === 'glas') { const q = hsh(pane++, 3, 29), n = normal(f.v), off = (d, t0, t1) => { const [a, b, e, g] = f.v; const P = (u, w) => { const p = lerp3(lerp3(a, b, u), lerp3(g, e, u), w); return [p[0] + n[0] * d, p[1] + n[1] * d, p[2] + n[2] * d]; }; return [P(t0[0], t0[1]), P(t1[0], t0[1]), P(t1[0], t1[1]), P(t0[0], t1[1])]; };
        keep({ mat: 'wHole', b: -0.6 }); if (f.v.length !== 4) continue; if (q < 0.34) for (const [t0, t1, b] of [[[-0.08, 0.04], [1.08, 0.42], 0], [[-0.05, 0.5], [1.04, 0.94], -0.6]]) out.push(Object.assign({}, f, { v: off(0.05, t0, t1), mat: 'wPly', b })); else if (q < 0.6) out.push(Object.assign({}, f, { v: [f.v[0], lerp3(f.v[0], f.v[1], 0.55), lerp3(f.v[0], f.v[2], 0.32), lerp3(f.v[0], f.v[3], 0.6)].map(p => [p[0] + n[0] * 0.02, p[1] + n[1] * 0.02, p[2] + n[2] * 0.02]), mat: 'glas', b: 0.4 })); continue; }
      const rail = k === 'steel' && c[2] > DECK + 0.4 && (f.ro === 6 || f.ro === 8);
      if (rail) { if (GAPS.some(g => c[1] > g[0] && c[1] < g[1])) continue; if (hsh(fl(c[1] / 0.9), f.lv, 31) < 0.14) continue; let v = f.v; for (const r of BENT) v = v.map(p => bend(p, r)); keep({ v, mat: hsh(fl(c[1] / 1.3), 2, 33) < 0.5 ? 'wRust' : 'wRustD' }); continue; }
      if (k === 'cream' && f.v.length === 4 && (f.ro === 1 || f.ro === 8 || f.ro === 2)) { house(f, out); continue; }
      if (k === 'buff') { keep({ mat: hsh(fl(c[1] * 2), fl(c[2] * 2), 37) < 0.35 ? 'wRustD' : 'wRust' }); continue; }
      if (f.lv === 0 && k === 'deck') { keep({ mat: c[1] < -12.6 ? 'wSand' : 'wRust', b: (f.b || 0) - 0.4 }); continue; }
      keep(); }
    // the ramp, silted to its head: a wedge of sand on it
    const rw = T.HOUSE.ramp.halfW - 0.05; out.push({ v: [[-rw, -19, 1.95], [rw, -19, 2.05], [rw, -13.4, DECK + 0.1], [-rw, -13.6, DECK + 0.04]], mat: 'wSand', b: 0, db: 0, lv: 1, ro: 5, it: false });
    return out; }
  /* a house wall in cells: its paint faded in panels, rust under the eaves and sills, bare where it has gone */
  function house(f, out) { const v = f.v, w = Math.max(dist(v[0], v[1]), dist(v[3], v[2])), h = Math.max(dist(v[1], v[2]), dist(v[0], v[3])); if (w < 0.5 || h < 0.35) { out.push(Object.assign({}, f)); return; } const nu = Math.max(1, Math.round(w / 0.32)), nv = Math.max(1, Math.round(h / 0.3)), at = (i, j) => lerp3(lerp3(v[0], v[1], i / nu), lerp3(v[3], v[2], i / nu), j / nv), up = Math.abs(normal(v)[2]) > 0.6;   // a roof has no runs, only patches
    for (let j = 0; j < nv; j++) for (let i = 0; i < nu; i++) { const c = at(i + 0.5, j + 0.5), col = fl((c[1] + 50) / 0.32) + fl((c[0] + 9) / 0.32), dn = (f.lv === 2 ? 6.5 : 8.9) - c[2], run = hsh(col, f.lv, 41), n = vn((c[1] + c[0]) / 1.1, c[2] / 0.8, 43); let m = 'cream', b = n < 0.35 ? -0.5 : 0; if (up) { const q = vn(c[0] / 1.3, c[1] / 1.1, 47); if (q > 0.58) m = q > 0.7 ? 'wRustD' : 'wRust'; } else if (run < 0.4 && dn < 0.3 + run * 4) { m = dn < 0.6 ? 'wRustD' : 'wRust'; b = 0; } else if (n > 0.7) { m = 'wLead'; b = 0; }
      out.push({ v: [at(i, j), at(i + 1, j), at(i + 1, j + 1), at(i, j + 1)], mat: m, b: (f.b || 0) + b, db: f.db || 0, lv: f.lv, ro: f.ro, it: f.it }); } }
  function faceList(state) { if (state) return build(state); return cached || (cached = build()); }

  // ---- a picture of a face list as she lies ------------------------------------------------------------------------------------------------
  const PPU = 32, SE = Math.sin(40 * DEG), CE = Math.cos(40 * DEG), h2r = (h) => [parseInt(h.slice(1, 3), 16), parseInt(h.slice(3, 5), 16), parseInt(h.slice(5, 7), 16)];
  /* hull metres -> [east, north, up] about her origin, at a compass heading and a heel (the rig's own roll) */
  function lay(o) { const a = (o.heel != null ? o.heel : POSE.heel) * DEG, t = (o.heading != null ? o.heading : POSE.heading) * DEG, cr = Math.cos(a), sr = Math.sin(a), st = Math.sin(t), ct = Math.cos(t); return (p) => { const x = p[0] * cr + p[2] * sr, z = -p[0] * sr + p[2] * cr; return [p[1] * st + x * ct, p[1] * ct - x * st, z]; }; }
  /* faces drawn at 32 px a metre through the fixed camera, one flat ramp step a face (GAIN, BIAS and LN are the rig's), a step darker where
     one thing stands off another; o.clipZ drops what lies under a height (a boat afloat) */
  function render(o) { o = o || {}; const fs = o.faces || faceList(), M = o.mats || MATS, at = lay(o), pts = fs.map(f => f.v.map(at)); let x0 = 1e9, x1 = -1e9, y0 = 1e9, y1 = -1e9; const scr = pts.map(v => v.map(([e, n, z]) => { const X = e * PPU, Y = -(n * SE + z * CE) * PPU; if (X < x0) x0 = X; if (X > x1) x1 = X; if (Y < y0) y0 = Y; if (Y > y1) y1 = Y; return [X, Y, n * CE - z * SE, z]; }));
    const px = Math.ceil(-x0) + 3, py = Math.ceil(-y0) + 3, w = Math.ceil(x1) + px + 3, h = Math.ceil(y1) + py + 3, N = w * h, zb = new Float32Array(N).fill(1e9), dep = new Float32Array(N), ci = new Int16Array(N).fill(-1), mi = new Array(N).fill(null), G = T.GAIN, Bi = T.BIAS, LN = T.LN;
    fs.forEach((f, k) => { const P = scr[k], W3 = pts[k], n = normal(W3), sh0 = (q) => q[0] * LN[0] + (q[1] * SE + q[2] * CE) * LN[1] + (-q[1] * CE + q[2] * SE) * LN[2]; let sh = sh0(n); if (-n[1] * CE + n[2] * SE < 0) sh = sh0([-n[0], -n[1], -n[2]]) * 0.9; const m = M[f.mat] || M.deck, idx = Math.max(0, Math.min(m.ramp.length - 1, Math.round(sh * G + Bi + (f.b || 0) - 0.5 + (m.off || 0))));
      for (let t = 1; t + 1 < P.length; t++) { const a = P[0], b = P[t], c = P[t + 1], A = (b[0] - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (b[1] - a[1]); if (Math.abs(A) < 1e-6) continue; const X0 = Math.max(0, fl(Math.min(a[0], b[0], c[0]) + px)), X1 = Math.min(w - 1, Math.ceil(Math.max(a[0], b[0], c[0]) + px)), Y0 = Math.max(0, fl(Math.min(a[1], b[1], c[1]) + py)), Y1 = Math.min(h - 1, Math.ceil(Math.max(a[1], b[1], c[1]) + py));
        for (let y = Y0; y <= Y1; y++) for (let x = X0; x <= X1; x++) { const X = x + 0.5 - px, Y = y + 0.5 - py, w0 = ((b[0] - X) * (c[1] - Y) - (c[0] - X) * (b[1] - Y)) / A, w1 = ((c[0] - X) * (a[1] - Y) - (a[0] - X) * (c[1] - Y)) / A, w2 = 1 - w0 - w1; if (w0 < -0.001 || w1 < -0.001 || w2 < -0.001) continue; if (o.clipZ != null && w0 * a[3] + w1 * b[3] + w2 * c[3] < o.clipZ) continue; const d = w0 * a[2] + w1 * b[2] + w2 * c[2], i = y * w + x; if (d - (f.db || 0) < zb[i]) { zb[i] = d - (f.db || 0); dep[i] = d; ci[i] = idx; mi[i] = f.mat; } } } });
    const rgba = new Uint8Array(N * 4); for (let i = 0; i < N; i++) if (ci[i] >= 0) { let q = ci[i]; if ((i % w > 0 && ci[i - 1] >= 0 && dep[i] - dep[i - 1] > 0.3) || (i % w < w - 1 && ci[i + 1] >= 0 && dep[i] - dep[i + 1] > 0.3) || (i >= w && ci[i - w] >= 0 && dep[i] - dep[i - w] > 0.3) || (i + w < N && ci[i + w] >= 0 && dep[i] - dep[i + w] > 0.3)) q = Math.max(0, q - 1); const m = M[mi[i]] || M.deck, c = h2r(m.ramp[q]); rgba[i * 4] = c[0]; rgba[i * 4 + 1] = c[1]; rgba[i * 4 + 2] = c[2]; rgba[i * 4 + 3] = 255; }
    return { w, h, px, py, rgba, mats: mi }; }

  // ---- where she blocks a walker ---------------------------------------------------------------------------------------------------------
  /* region metres about her own point (-120, -124), counterclockwise from above. solid: the outline of everything of hers under 2.2 m as
     she lies (a head's height), simplified; the game's own box (WreckDef.SolidFraction 0.85 of 38 x 9) lies inside or along it. walk: the
     ring kept clear of every loose piece, so a player can go right round her */
  function footprint() { const at = lay({}), P = []; for (const f of faceList()) for (const p of f.v) { const q = at(p); if (q[2] < 2.2 && q[2] > -0.4) P.push([q[0], q[1]]); } P.sort((a, b) => a[0] - b[0] || a[1] - b[1]); const X = (o, a, b) => (a[0] - o[0]) * (b[1] - o[1]) - (a[1] - o[1]) * (b[0] - o[0]), half = (l) => { const r = []; for (const p of l) { while (r.length > 1 && X(r[r.length - 2], r[r.length - 1], p) <= 0.35) r.pop(); r.push(p); } r.pop(); return r; };
    const hull = half(P).concat(half(P.slice().reverse())).map(p => p.map(v => Math.round(v * 100) / 100)); return { solid: hull, clearRingM: 1.4, at: POSE.at }; }

  root.RptWreck = { revision: '1.0 (Rice Point, second pass)', source: 'sternTrawlerIsoRig.js', faceList, faces: () => faceList(), MATS, matsFor: () => ({ scheme: 'wreck', MATS }), pose: POSE, lay, render, footprint, holes: HOLES, loa: L, beam: 2 * HB, GAIN: T.GAIN, BIAS: T.BIAS, LN: T.LN, BAYER: T.BAYER, LV: T.LV, RO: T.RO };
})(typeof globalThis !== 'undefined' ? globalThis : this);
