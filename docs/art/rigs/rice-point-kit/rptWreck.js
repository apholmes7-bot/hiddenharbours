/* RICE POINT: THE WRECK (globalThis.RptWreck). The stern trawler on the beach, as she lies today. Load after sternTrawlerIsoRig.js.

   She is the game's own hull (Data/Wrecks/RicePointSternTrawler.asset: boat.stern_trawler at (-120, -124), heading 85, heel -65), and
   she stays that hull: the same offsets, the same 38.0 x 9.0 m, the same frame (+x starboard, +y bow, +z up, metres, origin amidships
   at the keel bottom on the centreline), the same heading. What changes is her faces. Heeled 65 degrees onto her port side with her
   bow to the east, she shows the camera her bottom, her starboard topsides turned to the sky and the starboard side of her house;
   her deck looks away. So the ruin is where it is seen:
     - the weather has one story. She lay for years afloat and upright at her last berth, and rusted there: rain and wash came over the
       rail, out of the freeing ports, off the plate seams and the anchor's pocket, and ran down her side in narrow streaks that taper.
       Nothing rusts in the middle of a plate. Her topsides are one faded paint in two close tones; her bottom one old red, darker low
       down, its plate seams showing, weed along one level the whole length of her and barnacles under it;
     - three holes stove in, frames showing in the dark: the big one amidships at the turn of the bilge, a small one forward, and the
       long one on the low (port) side, which only a walker from the north sees;
     - her glass: broken, boarded or gone, none whole; her rails bent in one stretch and missing in three; her mast carried away to a stump; rigging, rafts, totes and trawl doors gone; the stern ramp silted with sand; the name rubbed out at the bow.

   API: faceList(state) in the form SternTrawlerIso.faceList returns ({ v, mat, b, db, lv, ro, it }, the same order of fields and winding),
   MATS / matsFor() (her materials: the rig's 'wrecked' scheme with no dither, and nine of her own), footprint() (where she blocks a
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
  const own = { wPaint: ['#48514f', '#56605d', '#65706c', '#74807b', '#84908b', '#949f9a'],                                                       // her one topside paint, chalked grey-green
    wRust: ['#38241b', '#4a2f22', '#5e3c2b', '#734a35', '#885a41', '#9c6c50'], wRustD: ['#291b16', '#37241c', '#472e23', '#58392b', '#6a4635', '#7c5542'],
    wRed: ['#3a2320', '#4a2c27', '#5a3630', '#6a4139', '#7a4d44', '#8a5a50'], wRedD: ['#33201e', '#3f2824', '#4b302b', '#583933', '#65433b', '#724e45'],     // the old red of her bottom, and the same low down
    wSeam: ['#261917', '#30201d', '#3b2824', '#46302b', '#513933', '#5c423b'], wWeed: ['#2c3022', '#383d2a', '#454b34', '#525940', '#60674c', '#6f7659'], wBarn: ['#5b5a50', '#6b6a5e', '#7b7a6d', '#8b8a7c', '#9b9a8b', '#abaa9a'],
    wHole: ['#0f1113', '#14171a', '#1a1e21', '#212629', '#292e32', '#32383c'], wPly: ['#5b4d3a', '#6e5e48', '#827058', '#968369', '#aa977c', '#bcaa90'], wSand: ['#756a53', '#867a61', '#978a70', '#a7997e', '#b6a88d', '#c4b79c'] };
  for (const k in own) MATS[k] = { ramp: own[k], off: 0, dith: 0 }; MATS.hull = { ramp: own.wPaint, off: 0, dith: 0 }; MATS.boot = { ramp: own.wRed, off: 0, dith: 0 };

  // ---- the shell: cells, each a material ----------------------------------------------------------------------------------------------
  /* girth s from the keel: across the bottom, then up the side; the holes are ellipses in (y, s), ragged */
  const girth = (p) => p[2] < 0.66 && Math.abs(p[0]) < T.loft.station(Math.max(0, Math.min(1, (p[1] + L / 2) / L))).wb - 0.12 ? Math.abs(p[0]) : 4 + p[2];
  const HOLES = [{ side: 1, y: -5.6, s: 5.35, ry: 3.2, rs: 1.0 }, { side: 1, y: 9.6, s: 5.3, ry: 1.15, rs: 0.55 }, { side: -1, y: 1.0, s: 5.6, ry: 5.2, rs: 1.6 }];
  function holeAt(p) { const s = girth(p), side = p[0] < 0 ? -1 : 1; for (const h of HOLES) if (h.side === side) { const d = Math.hypot((p[1] - h.y) / h.ry, (s - h.s) / h.rs) + (hsh(fl(p[1] / 0.48), fl(s / 0.34), 5) - 0.5) * 0.3; if (d < 1 && s > 4.42) return 2; if (d < 1.2 && s > 4.2) return 1; } return 0; }
  const PORTS = [-16.4, -13.9, -11.2, -8.8, -6.1, -3.3, -0.9, 1.4], PLATE = 2.4, SEAM_Z = 3.05, POCKET = { y: 17.1, z: 5.0 };
  const sheer = (y) => T.loft.sheerZ(Math.max(-18.9, Math.min(18.9, y)));
  /* where rust runs from: [y, z, length, width at the top]. The rail weeps every metre or so, a freeing port always, a seam now and then */
  const RUNS = []; for (const q of PORTS) for (const k of [0, 1]) RUNS.push([q - 0.22 + k * 0.4 + 0.1 * hsh(fl(q * 10), k, 3), 3.72, 0.9 + 1.25 * hsh(fl(q * 10), k, 5), 0.3 - 0.1 * k]); for (let k = 0; k < 36; k++) { const y = -18.6 + k * 1.06 + 0.7 * hsh(k, 1, 7); RUNS.push([y, sheer(y), 0.35 + 1.5 * hsh(k, 2, 7) ** 2, 0.14 + 0.16 * hsh(k, 3, 7)]); }
  for (let k = 0; k < 16; k++) if (hsh(k, 4, 7) < 0.55) RUNS.push([-18.9 + k * PLATE, SEAM_Z, 0.4 + 0.7 * hsh(k, 5, 7), 0.15]); RUNS.push([POCKET.y - 0.1, POCKET.z, 2.5, 0.42], [POCKET.y + 0.32, POCKET.z - 0.1, 1.5, 0.22], [13.6, 5.2, 0.9, 0.14]);
  /* a run's depth at (y, z): 0 outside it, else how far down it (0..1); it narrows all the way and never ends square */
  const runAt = (list, y, z) => { let best = 0; for (const [ry, rz, len, w] of list) { const t = (rz - z) / len; if (t > -0.02 && t < 1 && Math.abs(y - ry) < w / 2 * Math.pow(1 - Math.max(0, t), 0.7) + 0.02) best = Math.max(best, 1 - Math.max(0, t) * 0.999); } return best; };
  const WEED = 1.5;
  /* a cell of the outer shell by its middle (metres) -> [material, tone] */
  function skinAt(p) { const y = p[1], z = p[2], s = girth(p), my = (y + 100) % PLATE, plate = hsh(fl((y + 100) / PLATE), s < 4 ? 9 : z < 1.85 ? 5 : z < SEAM_Z ? 1 : 2, p[0] < 0 ? 24 : 25);
    if (z < 1.85) { const low = s < 4; if (my < 0.12 || (low && Math.abs(s - 2) < 0.1)) return ['wSeam', low ? 0.6 : 0.4]; if (!low && z > WEED - 0.16 - 0.14 * hsh(fl(y / 0.36), 3, 13) && z < WEED + 0.1) return ['wWeed', hsh(fl(y / 0.72), 4, 13) < 0.4 ? -0.4 : 0.2];
      if (!low && z < WEED - 0.2 && z > WEED - 0.95 && vn(y / 0.9, z / 0.35, 13) > 0.66 + (WEED - 0.2 - z) * 0.2) return ['wBarn', 0]; return low ? ['wRedD', plate < 0.4 ? 0.7 : 0.3] : ['wRed', plate < 0.4 ? -0.4 : 0]; }
    const r = runAt(RUNS, y, z); if (r > 0) return [r > 0.62 ? 'wRustD' : 'wRust', 0]; if (sheer(y) - z < 0.2) return ['wRustD', 0]; if (y > 13.0 && y < 16.4 && z > 5.15 && z < 5.7) return ['wPaint', fl((y - 13) / 0.6) % 2 ? 0.7 : 0.4];   // where the name was: the ghost of its blocks, scraped
    if (my < 0.12 || Math.abs(z - SEAM_Z) < 0.06) return ['wPaint', -0.8]; return ['wPaint', plate < 0.36 ? -0.35 : 0]; }
  const lerp3 = (a, b, t) => [a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t, a[2] + (b[2] - a[2]) * t], dist = (a, b) => Math.hypot(a[0] - b[0], a[1] - b[1], a[2] - b[2]);
  const normal = (v) => { let x = 0, y = 0, z = 0; for (let i = 0; i < v.length; i++) { const a = v[i], b = v[(i + 1) % v.length]; x += (a[1] - b[1]) * (a[2] + b[2]); y += (a[2] - b[2]) * (a[0] + b[0]); z += (a[0] - b[0]) * (a[1] + b[1]); } const m = Math.hypot(x, y, z) || 1; return [x / m, y / m, z / m]; };
  /* a quad as cells w0 by h0, cells alike joined into the biggest rectangles: at(cell middle) -> [material, tone, how far behind the plating] */
  function cells(f, out, w0, h0, at) { const v = f.v, w = Math.max(dist(v[0], v[1]), dist(v[3], v[2])), h = Math.max(dist(v[1], v[2]), dist(v[0], v[3])), nu = Math.max(1, Math.round(w / w0)), nv = Math.max(1, Math.round(h / h0)), N = normal(v), P = (i, j) => lerp3(lerp3(v[0], v[1], i / nu), lerp3(v[3], v[2], i / nu), j / nv), g = [], K = (c) => c.join('|');
    for (let j = 0; j < nv; j++) for (let i = 0; i < nu; i++) { const c = at(P(i + 0.5, j + 0.5)); if (c.length < 3) c.push(0); g.push(c); } const done = new Uint8Array(nu * nv);
    for (let j = 0; j < nv; j++) for (let i = 0; i < nu; i++) { if (done[j * nu + i]) continue; const k = K(g[j * nu + i]); let a = i + 1; while (a < nu && !done[j * nu + a] && K(g[j * nu + a]) === k) a++; let b = j + 1; grow: for (; b < nv; b++) for (let q = i; q < a; q++) if (done[b * nu + q] || K(g[b * nu + q]) !== k) break grow; for (let y = j; y < b; y++) for (let x = i; x < a; x++) done[y * nu + x] = 1;
      const [m, t, d] = g[j * nu + i]; out.push({ v: [P(i, j), P(a, j), P(a, b), P(i, b)].map(p => [p[0] - N[0] * d, p[1] - N[1] * d, p[2] - N[2] * d]), mat: m, b: (f.b || 0) + t, db: f.db || 0, lv: f.lv, ro: f.ro, it: f.it }); } }
  /* the shell: a hole's cells drop in behind the plating with its frames standing in them, the plate round it buckled in and rusted. The first
     side of a shell quad runs along her or up her, so the narrow side of a cell is always the one along her */
  function shell(f, out) { const along = Math.abs(f.v[1][1] - f.v[0][1]) > Math.abs(f.v[2][1] - f.v[1][1]); cells(Object.assign({}, f, { b: 0 }), out, along ? 0.12 : 0.17, along ? 0.17 : 0.12, (c) => { const k = holeAt(c); if (k === 2) { const rib = fl((c[1] + 100) / 0.3) % 4 === 0; return [rib ? 'wRustD' : 'wHole', rib ? 0 : -0.4, rib ? 0.14 : 0.42]; } if (k === 1) return ['wRustD', -0.4, 0]; return skinAt(c); }); }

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
      if (k === 'blk' && f.lv === 0) { keep({ mat: 'wHole' }); continue; }
      if (f.lv === 0 && k === 'deck') { keep({ mat: c[1] < -12.6 ? 'wSand' : 'wRust', b: (f.b || 0) - 0.4 }); continue; }
      keep(); }
    // the ramp, silted to its head: a wedge of sand on it
    const rw = T.HOUSE.ramp.halfW - 0.05; out.push({ v: [[-rw, -19, 1.95], [rw, -19, 2.05], [rw, -13.4, DECK + 0.1], [-rw, -13.6, DECK + 0.04]], mat: 'wSand', b: 0, db: 0, lv: 1, ro: 5, it: false });
    return out; }
  /* a house wall: one faded cream in two tones, rust run down in narrow streaks from the eaves and from each window's sill */
  const HRUNS = { 2: [], 3: [] }; for (const lv of [2, 3]) { const z = lv === 2 ? 6.5 : 8.9; for (let k = 0; k < 13; k++) HRUNS[lv].push([1.3 + k * 0.68 + 0.4 * hsh(k, lv, 51), z, 0.3 + 1.1 * hsh(k, lv, 52) ** 2, 0.13 + 0.1 * hsh(k, lv, 53)]); } for (const [a, b] of T.HOUSE.decks.bridge.sideGlass.runs) for (const y of [a + 0.06, b - 0.1]) HRUNS[3].push([y, 7.42, 0.35 + 0.4 * hsh(fl(y * 9), 1, 54), 0.15]);
  function house(f, out) { const v = f.v, w = Math.max(dist(v[0], v[1]), dist(v[3], v[2])), h = Math.max(dist(v[1], v[2]), dist(v[0], v[3])); if (w < 0.5 || h < 0.35) { out.push(Object.assign({}, f)); return; } const n = normal(v), up = Math.abs(n[2]) > 0.6, side = Math.abs(n[0]) > 0.6, steep = Math.abs(v[1][2] - v[0][2]) > Math.abs(v[2][2] - v[1][2]);
    cells(f, out, steep ? 0.17 : 0.13, steep ? 0.13 : 0.17, (c) => { if (up) { const q = vn(c[0] / 1.5, c[1] / 1.3, 47); return q > 0.66 ? ['wRust', 0] : ['cream', q < 0.3 ? -0.4 : 0]; } const r = runAt(HRUNS[f.lv === 2 ? 2 : 3], side ? c[1] : c[0] + 5, c[2]); return r > 0 ? [r > 0.6 ? 'wRustD' : 'wRust', 0] : ['cream', hsh(fl((side ? c[1] : c[0] + 20) / 1.6), f.lv, 43) < 0.35 ? -0.4 : 0]; }); }
  function faceList(state) { if (state) return build(state); return cached || (cached = build()); }

  // ---- a picture of a face list as she lies ------------------------------------------------------------------------------------------------
  const PPU = 32, SE = Math.sin(40 * DEG), CE = Math.cos(40 * DEG), h2r = (h) => [parseInt(h.slice(1, 3), 16), parseInt(h.slice(3, 5), 16), parseInt(h.slice(5, 7), 16)];
  /* hull metres -> [east, north, up] about her origin, at a compass heading and a heel (the rig's own roll) */
  function lay(o) { const a = (o.heel != null ? o.heel : POSE.heel) * DEG, t = (o.heading != null ? o.heading : POSE.heading) * DEG, cr = Math.cos(a), sr = Math.sin(a), st = Math.sin(t), ct = Math.cos(t); return (p) => { const x = p[0] * cr + p[2] * sr, z = -p[0] * sr + p[2] * cr; return [p[1] * st + x * ct, p[1] * ct - x * st, z]; }; }
  /* faces drawn at 32 px a metre through the fixed camera, one flat ramp step a face (GAIN, BIAS and LN are the rig's), a step darker where
     one thing stands off another; o.clipZ drops what lies under a height (a boat afloat); o.snow (0..1) lays a cover of snow on what looks up */
  function render(o) { o = o || {}; const fs = o.faces || faceList(), M = o.mats || MATS, at = lay(o), pts = fs.map(f => f.v.map(at)); let x0 = 1e9, x1 = -1e9, y0 = 1e9, y1 = -1e9; const scr = pts.map(v => v.map(([e, n, z]) => { const X = e * PPU, Y = -(n * SE + z * CE) * PPU; if (X < x0) x0 = X; if (X > x1) x1 = X; if (Y < y0) y0 = Y; if (Y > y1) y1 = Y; return [X, Y, n * CE - z * SE, z]; }));
    const px = Math.ceil(-x0) + 3, py = Math.ceil(-y0) + 3, w = Math.ceil(x1) + px + 3, h = Math.ceil(y1) + py + 3, N = w * h, zb = new Float32Array(N).fill(1e9), dep = new Float32Array(N), ci = new Int16Array(N).fill(-1), mi = new Array(N).fill(null), G = T.GAIN, Bi = T.BIAS, LN = T.LN;
    fs.forEach((f, k) => { const P = scr[k], W3 = pts[k], n = normal(W3), sh0 = (q) => q[0] * LN[0] + (q[1] * SE + q[2] * CE) * LN[1] + (-q[1] * CE + q[2] * SE) * LN[2]; let sh = sh0(n); if (-n[1] * CE + n[2] * SE < 0) sh = sh0([-n[0], -n[1], -n[2]]) * 0.9; const up = Math.abs(n[2]) * (n[2] * SE - n[1] * CE < 0 ? -Math.sign(n[2]) : Math.sign(n[2])); const m = M[f.mat] || M.deck, idx = Math.max(0, Math.min(m.ramp.length - 1, Math.round(sh * G + Bi + (f.b || 0) - 0.5 + (m.off || 0))));
      for (let t = 1; t + 1 < P.length; t++) { const a = P[0], b = P[t], c = P[t + 1], A = (b[0] - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (b[1] - a[1]); if (Math.abs(A) < 1e-6) continue; const X0 = Math.max(0, fl(Math.min(a[0], b[0], c[0]) + px)), X1 = Math.min(w - 1, Math.ceil(Math.max(a[0], b[0], c[0]) + px)), Y0 = Math.max(0, fl(Math.min(a[1], b[1], c[1]) + py)), Y1 = Math.min(h - 1, Math.ceil(Math.max(a[1], b[1], c[1]) + py));
        for (let y = Y0; y <= Y1; y++) for (let x = X0; x <= X1; x++) { const X = x + 0.5 - px, Y = y + 0.5 - py, w0 = ((b[0] - X) * (c[1] - Y) - (c[0] - X) * (b[1] - Y)) / A, w1 = ((c[0] - X) * (a[1] - Y) - (a[0] - X) * (c[1] - Y)) / A, w2 = 1 - w0 - w1; if (w0 < -0.001 || w1 < -0.001 || w2 < -0.001) continue; if (o.clipZ != null && w0 * a[3] + w1 * b[3] + w2 * c[3] < o.clipZ) continue; const d = w0 * a[2] + w1 * b[2] + w2 * c[2], i = y * w + x; if (d - (f.db || 0) < zb[i]) { zb[i] = d - (f.db || 0); dep[i] = d; ci[i] = idx; mi[i] = f.mat; if (o.snow && up > 0.35 && f.mat !== 'wHole') { const e = w0 * W3[0][0] + w1 * W3[t][0] + w2 * W3[t + 1][0]; if (0.62 * vn(e / 2.1, (y - py) / 26, 61) + 0.38 * vn(e / 0.8, (y - py) / 10, 62) < o.snow * (0.5 + 0.6 * up)) { mi[i] = 'snow'; ci[i] = up > 0.8 ? 1 : 0; } } } } } });
    const rgba = new Uint8Array(N * 4); for (let i = 0; i < N; i++) if (ci[i] >= 0) { let q = ci[i]; if ((i % w > 0 && ci[i - 1] >= 0 && dep[i] - dep[i - 1] > 0.3) || (i % w < w - 1 && ci[i + 1] >= 0 && dep[i] - dep[i + 1] > 0.3) || (i >= w && ci[i - w] >= 0 && dep[i] - dep[i - w] > 0.3) || (i + w < N && ci[i + w] >= 0 && dep[i] - dep[i + w] > 0.3)) q = Math.max(0, q - 1); const c = mi[i] === 'snow' ? (q ? [206, 219, 224] : [178, 196, 205]) : h2r((M[mi[i]] || M.deck).ramp[q]); rgba[i * 4] = c[0]; rgba[i * 4 + 1] = c[1]; rgba[i * 4 + 2] = c[2]; rgba[i * 4 + 3] = 255; }
    // a speck of one colour, under six pixels, takes the colour most of its edge touches
    const at4 = (i) => rgba[i * 4 + 3] ? rgba[i * 4] << 16 | rgba[i * 4 + 1] << 8 | rgba[i * 4 + 2] : -1, seen = new Uint8Array(N); for (let s = 0; s < N; s++) { const c = at4(s); if (seen[s] || c < 0) continue; const l = [s], ring = new Map(); seen[s] = 1; for (let k = 0; k < l.length; k++) { const i = l[k], x = i % w; for (const j of [x ? i - 1 : -1, x < w - 1 ? i + 1 : -1, i - w, i + w]) { if (j < 0 || j >= N) continue; const q = at4(j); if (q === c) { if (!seen[j]) { seen[j] = 1; l.push(j); } } else if (q >= 0) ring.set(q, (ring.get(q) || 0) + 1); } } if (l.length < 6 && ring.size) { const q = [...ring].sort((a, b) => b[1] - a[1] || a[0] - b[0])[0][0]; for (const i of l) { rgba[i * 4] = q >> 16; rgba[i * 4 + 1] = q >> 8 & 255; rgba[i * 4 + 2] = q & 255; } } }
    return { w, h, px, py, rgba, mats: mi }; }

  // ---- where she blocks a walker ---------------------------------------------------------------------------------------------------------
  /* region metres about her own point (-120, -124), counterclockwise from above. solid: the outline of everything of hers under 2.2 m as
     she lies (a head's height), simplified; the game's own box (WreckDef.SolidFraction 0.85 of 38 x 9) lies inside or along it. walk: the
     ring kept clear of every loose piece, so a player can go right round her */
  function footprint() { const at = lay({}), P = []; for (const f of faceList()) for (const p of f.v) { const q = at(p); if (q[2] < 2.2 && q[2] > -0.4) P.push([q[0], q[1]]); } P.sort((a, b) => a[0] - b[0] || a[1] - b[1]); const X = (o, a, b) => (a[0] - o[0]) * (b[1] - o[1]) - (a[1] - o[1]) * (b[0] - o[0]), half = (l) => { const r = []; for (const p of l) { while (r.length > 1 && X(r[r.length - 2], r[r.length - 1], p) <= 0.35) r.pop(); r.push(p); } r.pop(); return r; };
    const hull = half(P).concat(half(P.slice().reverse())).map(p => p.map(v => Math.round(v * 100) / 100)); return { solid: hull, clearRingM: 1.4, at: POSE.at }; }

  root.RptWreck = { revision: '1.0 (Rice Point, second pass)', source: 'sternTrawlerIsoRig.js', faceList, faces: () => faceList(), MATS, matsFor: () => ({ scheme: 'wreck', MATS }), pose: POSE, lay, render, footprint, holes: HOLES, loa: L, beam: 2 * HB, GAIN: T.GAIN, BIAS: T.BIAS, LN: T.LN, BAYER: T.BAYER, LV: T.LV, RO: T.RO };
})(typeof globalThis !== 'undefined' ? globalThis : this);
