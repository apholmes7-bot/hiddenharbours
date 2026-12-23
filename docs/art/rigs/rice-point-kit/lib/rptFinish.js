/* RICE POINT: THE FINISH (globalThis.RptFinish). Roofs, walls, windows and small wear for every Rice Point library: more tin, tar and
   salt than paint. Load after plaza-stores/nmcStores.js and before rice-point-kit/rptHarbour.js.

   Written for this kit because the shared module (docs/art/rigs/cmb-finish/) did not exist yet when this was drawn. It keeps the same
   kinds, so a copy of that module can take its place: roofs cedar | asphalt | seam | tin | tar; walls clap | shingle | batten | board |
   vboard in three ages (0 kept, 1 worn, 2 bare); windows with a frame shadow, a sash, and a curtain, net, blind, sack, board or nothing.

   How a surface gets more than one material. CoastalPass gives a face one ramp and a texture may only step it (-3 to +1). A finish here is
   a function (u, v) -> [step, material or null]; it goes to the builder as an ordinary texture, and skin(fr) (called by bake.cjs, right
   after the frame is rasterised and before it is lit) gives each pixel the material its shingle, sheet or board asks for. u runs along
   the face, v up it, metres. Nothing is random: every choice is a hash of the cell and a seed.

   How a window differs by day and by night. Its glass, cloth and lamp faces carry a night step (tex.nb); nightOn(fr) puts it in place of
   the day's before the night picture is lit, and gives the day's back.

   Flat shapes only: courses, sheets, boards and patches of two pixels or more. No dots, no dither, no joint lines thinner than two pixels. */
(function (root) {
  'use strict';
  const NS = root.NmcStores; if (!NS) throw new Error('rptFinish.js: load plaza-stores/nmcStores.js first');
  const { md, hsh, F, box, fbox, stick, cyl } = NS.lib, fl = Math.floor;

  Object.assign(NS.RAMP, {
    rfCedar: ['#45403a', '#565049', '#686158', '#7b7369', '#8e867a', '#a1988b'],      // cedar, weathered silver
    rfCedarW: ['#453a31', '#574a3f', '#6a5b4e', '#7d6d5e', '#90806f', '#a39280'],     // cedar still brown
    rfCedarN: ['#6b4c2c', '#825f39', '#997248', '#af8759', '#c29b6c', '#d3af82'],     // cedar put on last summer
    rfAsph: ['#26282b', '#303336', '#3b3e42', '#474a4e', '#53575b', '#606468'],       // asphalt shingle, near black
    rfAsphW: ['#2b2a2a', '#363434', '#42403f', '#4e4c4a', '#5a5856', '#676562'],      // the same, its grit gone brown
    rfAsphG: ['#252a2b', '#2f3536', '#3a4142', '#464e4e', '#525b5a', '#5f6867'],      // the same, greened
    rfTin: ['#535b5c', '#657071', '#788485', '#8b9798', '#9eaaab', '#b1bcbc'],        // galvanised, dulled
    rfTinN: ['#606a6d', '#737e81', '#879295', '#9aa5a7', '#adb7b8', '#c0c8c8'],       // a new sheet
    rfTinR: ['#45291f', '#583629', '#6d4534', '#815540', '#94674f', '#a67a60'],       // rust
    rfTinO: ['#524b46', '#645b55', '#776d65', '#8a7f76', '#9d9187', '#afa399'],       // rust coming through zinc
    rfRed: ['#4a2320', '#5f2f2a', '#743c35', '#884a41', '#9a5a50', '#ab6c60'],        // red roof paint gone chalky
    rfTar: ['#1d1e20', '#26272a', '#303134', '#3b3c3f', '#46474a', '#525356'],        // tarred felt
    rfMoss: ['#2f3428', '#3b4132', '#484f3d', '#555d48', '#636b54', '#717961'],
    rfBare: ['#4f4a43', '#625c53', '#756e64', '#888075', '#9b9386', '#ada598'],       // a board with its paint gone
    rfNew: ['#6d5636', '#846a45', '#9b7f55', '#b19466', '#c4a879', '#d5bb8d'],        // a new board
    rfStain: ['#4a3d30', '#5d4d3d', '#705e4b', '#83705a', '#96826a', '#a8947c'],      // a damp or rusty stain
    rfPaneD: ['#141d22', '#1b272d', '#243239', '#2f4048', '#3f535c', '#587079'],      // window glass, the dark room behind it
    rfPaneS: ['#5b7079', '#6d838b', '#80969d', '#95aab0', '#aabdc1', '#c0cfd1'],      // the sky in the glass; salt on it
    rfCloth: ['#6f6a5c', '#8a8472', '#a39c88', '#bab29d', '#cec6b1', '#dfd8c5'],      // curtain cloth, cream
    rfClothB: ['#3c4c5c', '#4c5f71', '#5e7386', '#72889a', '#879cad', '#9db0be'],     // faded blue
    rfClothR: ['#5c3029', '#733f36', '#8a5045', '#9f6356', '#b27869', '#c28e7f'],     // faded red
    rfSack: ['#4d4232', '#61543f', '#75674e', '#897a5e', '#9c8d70', '#ae9f83'],
  });
  const make = (fn) => { const t = (u, v) => fn(u, v)[0]; t.skin = (u, v) => fn(u, v)[1]; return t; };
  const inBox = (p, u, v) => u >= p.u0 && u < p.u1 && v >= p.v0 && v < p.v1;
  const steps3 = (h, lo, hi) => h < lo ? -1 : h > hi ? 1 : 0;

  // ---- roofs: u along the ridge, v up the slope from the eave -------------------------------------------------------------------------------
  /* shingles of uneven width in courses c metres high; the butt's shadow is the foot of each course, one step under the shingle's own tone.
     o: seed, c, butt (the shadow's width; a roof whose ridge runs north is seen edge-on along it and needs a wider rib or butt), mats [common, second, third], share [second's, third's], patches [{u0,u1,v0,v1,mat}] (whole shingles by their middle),
     gone [{...}] (shingles missing: the dark felt), moss (0..1, thicker toward the eave) */
  function shingles(o) { const s = o.seed || 1, c = o.c || 0.24, w = o.w || 0.64, bt = o.butt || 0.066, M = o.mats, sh = o.share || [0.25, 0.08];
    return make((u, v) => { const r = fl(v / c), uo = u + hsh(r, s, 11) * w, k = fl(uo / w), cut = (0.36 + 0.28 * hsh(k, r, s + 2)) * w, side = md(uo, w) < cut ? 0 : 1, id = k * 2 + side;
      const mu = k * w - hsh(r, s, 11) * w + (side ? (cut + w) / 2 : cut / 2), mv = (r + 0.5) * c, h = hsh(id, r, s + 3), g = hsh(id, r, s + 5); let mat = g < sh[1] ? M[2] : g < sh[0] + sh[1] ? M[1] : M[0], t = steps3(h, 0.24, 0.74);
      for (const p of o.patches || []) if (inBox(p, mu, mv)) { mat = p.mat; t = p.flat != null ? p.flat : steps3(h, 0.3, 0.75); }
      if (o.moss) { const q = hsh(fl(mu / 1.1), fl(mv / 0.72), s + 7), d = Math.max(0, 1 - mv / (o.mossTop || 2.4)); if (q < o.moss * d) { mat = 'rfMoss'; t = steps3(h, 0.45, 0.85); } }
      for (const p of o.gone || []) if (inBox(p, mu, mv) && hsh(id, r, s + 9) < (p.p || 1)) return [-2, 'rfTar'];
      return [md(v, c) < bt ? t - 1 : t, mat]; }); }
  /* corrugated tin in lapped sheets w x len: each sheet its own tone, a two-pixel flute, rust running down from the nail line of each lap
     and along the eave, whole sheets gone, and new ones (o.patches) */
  function tin(o) { const s = o.seed || 1, w = o.w || 0.88, len = o.len || 2.2, fw = w / 4, rb = o.rib || 0.064, rust = o.rust != null ? o.rust : 0.4, base = o.mat || 'rfTin';
    return make((u, v) => { const k = fl(u / w), r = fl(v / len), f = fl(u / fw), h = hsh(k, r, s + 3), up = len - md(v, len), rib = md(u, fw) < rb ? -1 : 0; let mat = base, t = steps3(h, 0.33, 0.68);
      if (hsh(k, r, s + 5) < rust * 0.2) { mat = 'rfTinR'; t = steps3(hsh(f, r, s + 6), 0.4, 0.8); }
      else if (hsh(k, r, s + 8) < rust * 0.3) mat = 'rfTinO';
      for (const p of o.patches || []) if (inBox(p, (k + 0.5) * w, (r + 0.5) * len)) { mat = p.mat || 'rfTinN'; t = steps3(h, 0.4, 0.75); return [md(v, len) < 0.07 ? t - 1 : t + rib, mat]; }
      const run = hsh(f, r, s + 11) < rust * 0.75 ? 0.25 + hsh(f, r, s + 13) * len * 0.75 : 0; if (up < run) { mat = up < run * 0.6 ? 'rfTinR' : 'rfTinO'; t = Math.min(t, 0); }
      if (v < 0.12 + 0.3 * hsh(f, 1, s + 17) * rust * 2) mat = 'rfTinR';
      return [md(v, len) < 0.07 ? t - 1 : t + rib, mat]; }); }
  /* standing seam: pans w wide, each its own tone, a light and a dark line at each seam; the paint chalked off in long patches */
  function seam(o) { const s = o.seed || 1, w = o.w || 0.5, mat = o.mat || 'rfRed', rb = o.rib || 0.064, worn = o.worn != null ? o.worn : 0.25;
    return make((u, v) => { const k = fl(u / w), m = md(u, w), h = hsh(k, 1, s + 3), j = fl((v + hsh(k, 2, s) * 1.4) / 1.4), t = steps3(h, 0.35, 0.7);
      if (m < rb) return [1, mat]; if (m < 2 * rb) return [-2, mat];
      return [t, hsh(k, j, s + 5) < worn ? (hsh(k, j, s + 6) < 0.5 ? 'rfTinO' : 'rfTin') : mat]; }); }
  /* tarred felt in strips c high laid along the eave, their laps, and the black patches put on since */
  function tar(o) { const s = o.seed || 1, c = o.c || 0.8;
    return make((u, v) => { const r = fl(v / c), k = fl((u + hsh(r, s, 1) * 3) / 2.6), h = hsh(k, r, s + 3); for (const p of o.patches || []) if (inBox(p, u, v)) return [p.t != null ? p.t : -2, p.mat || 'rfTar'];
      return [md(v, c) < 0.075 ? -2 : steps3(h, 0.35, 0.68), h > 0.45 && h < 0.6 ? 'rfAsphW' : (o.mat || 'rfAsph')]; }); }
  const ROOF = {
    cedar: (o) => shingles(Object.assign({ mats: ['rfCedar', 'rfCedarW', 'rfBare'], share: [0.2, 0.06], c: 0.24 }, o)),
    asphalt: (o) => shingles(Object.assign({ mats: ['rfAsph', 'rfAsphW', 'rfAsphG'], share: [0.3, 0.14], c: 0.3, w: 0.8 }, o)),
    tin, seam, tar };

  // ---- walls: u along the wall, v up it from the ground ------------------------------------------------------------------------------------
  /* o: mat (its paint), age 0 kept | 1 worn | 2 bare, seed, foot (the splash zone's height: damp and green), runs [{u, z, len, w}] (a stain
     running down from z, narrowing all the way; drips() makes a set), patches [{u0,u1,v0,v1,mat}] */
  const wallWear = (o, s, id, r, u, v, t, mat) => { const a = o.age || 0, low = Math.max(0, 1 - v / 1.5);
    if (hsh(id, r, s + 21) < [0.015, 0.1, 0.3][a] + low * [0.03, 0.14, 0.26][a]) { mat = 'rfBare'; t = steps3(hsh(id, r, s + 23), 0.4, 0.8); }
    for (const p of o.patches || []) if (inBox(p, u, v)) { mat = p.mat || 'rfNew'; t = steps3(hsh(id, r, s + 25), 0.35, 0.7); }
    for (const q of o.runs || []) { const d = q.z - v; if (d > 0 && d < q.len && Math.abs(u - q.u) < Math.max(0.035, (q.w || 0.13) / 2 * Math.pow(1 - d / q.len, 0.65))) { mat = q.mat || 'rfStain'; t = d < q.len * 0.4 ? -1 : 0; } }
    if (v < (o.foot != null ? o.foot : 0.5) && hsh(fl(u / 0.45), 3, s + 27) < 0.35 + 0.2 * a) t -= 1; return [t, mat]; };
  /* streaks under a sill, a beam or a gutter's end: n of them between u0 and u1 from z down, one or two boards wide, each its own length up to len */
  const drips = (u0, u1, z, n, len, seed, mat) => Array.from({ length: n }, (_, i) => ({ u: u0 + (u1 - u0) * (i + 0.2 + 0.6 * hsh(i, seed, 61)) / n, z, len: len * (0.3 + 0.7 * hsh(i, seed, 62)), w: 0.11 + 0.1 * hsh(i, seed, 63), mat }));
  const WALL = {
    clap: (o) => { const s = o.seed || 1, c = o.c || 0.2; return make((u, v) => { const r = fl(v / c), L = 2.7, uo = u + hsh(r, s, 31) * L, k = fl(uo / L), h = hsh(k, r, s + 33); const q = wallWear(o, s, k * 3 + (md(uo, L) < L * (0.3 + 0.4 * hsh(k, r, s + 34)) ? 0 : 1), r, u, v, steps3(h, 0.16, 0.8), null); if (md(v, c) < 0.083) q[0] -= 1; return q; }); },
    shingle: (o) => { const s = o.seed || 1, c = o.c || 0.24, w = 0.68, M = o.mats || [o.mat, o.mat2 || 'rfCedarW']; return make((u, v) => { const r = fl(v / c), uo = u + hsh(r, s, 11) * w, k = fl(uo / w), cut = (0.36 + 0.28 * hsh(k, r, s + 2)) * w, id = k * 2 + (md(uo, w) < cut ? 0 : 1), h = hsh(id, r, s + 3);
      const q = wallWear(o, s, id, r, u, v, steps3(h, 0.22, 0.76), hsh(id, r, s + 4) < (o.share != null ? o.share : 0.2) ? M[1] : null); if (md(v, c) < 0.083) q[0] -= 1; return q; }); },
    batten: (o) => { const s = o.seed || 1, w = o.w || 0.42; return make((u, v) => { const k = fl(u / w), m = md(u, w), h = hsh(k, 2, s + 3), z = fl((v + hsh(k, 5, s) * 1.1) / 1.1), q = wallWear(o, s, k, z, u, v, steps3(h, 0.3, 0.76), null); if (m < 0.064) q[0] += 1; else if (m < 0.128) q[0] -= 1; return q; }); },
    vboard: (o) => { const s = o.seed || 1, w = o.w || 0.2; return make((u, v) => { const k = fl(u / w), h = hsh(k, 2, s + 3), z = fl((v + hsh(k, 5, s) * 1.6) / 1.6); return wallWear(o, s, k, z, u, v, steps3(h, 0.26, 0.74), null); }); },
  };
  /* planks lying flat or standing: w wide, len long, told apart by tone; a few in o.mat2 */
  const planks = (o) => { const s = o.seed || 1, w = o.w || 0.16, len = o.len || 1.8; return make((u, v) => { const k = fl(u / w), z = fl((v + hsh(k, 7, s) * len) / len), h = hsh(k, z, s + 3); return [steps3(h, 0.3, 0.7), hsh(k, z, s + 5) < (o.share != null ? o.share : 0.18) ? (o.mat2 || 'rfBare') : null]; }); };

  // ---- the hook the bake calls ---------------------------------------------------------------------------------------------------------------
  /* a pixel's (u, v) on its face, from where it is on the model: the face's uv is affine, so three of its corners give it */
  function uvAt(f) { const v = f.v, q = f.uv; for (let a = 1; a + 1 < v.length; a++) { const O = v[0], A = v[a].map((x, i) => x - O[i]), Bq = v[a + 1].map((x, i) => x - O[i]), d = (p, r) => p[0] * r[0] + p[1] * r[1] + p[2] * r[2], aa = d(A, A), ab = d(A, Bq), bb = d(Bq, Bq), D = aa * bb - ab * ab; if (D < 1e-9) continue;
      return (x, y, z) => { const p = [x - O[0], y - O[1], z - O[2]], pa = d(p, A), pb = d(p, Bq), s = (pa * bb - pb * ab) / D, t = (pb * aa - pa * ab) / D; return [q[0][0] + (q[a][0] - q[0][0]) * s + (q[a + 1][0] - q[0][0]) * t, q[0][1] + (q[a][1] - q[0][1]) * s + (q[a + 1][1] - q[0][1]) * t]; }; } return null; }
  function skin(fr) { const g = fr.gb, m = fr.mdl, of = new Map(); for (let i = 0; i < g.a.length; i++) { if (!g.a[i]) continue; const k = g.fid[i], f = m.faces[k]; if (!f || !f.tex || !f.tex.skin || !f.uv) continue;
      let at = of.get(k); if (at === undefined) { at = uvAt(f); of.set(k, at); } if (!at) continue; const q = at(g.X[i], g.Y[i], g.Z[i]), n = f.tex.skin(q[0], q[1]); if (!n) continue; if (m.MI[n] == null) throw new Error('rptFinish: no ramp ' + n); g.mi[i] = m.MI[n]; } fr.flatLight = true; return fr; }
  function nightOn(fr) { const g = fr.gb, m = fr.mdl, was = g.sb.slice(); for (let i = 0; i < g.a.length; i++) if (g.a[i] && g.em[i]) { const f = m.faces[g.fid[i]]; if (f && f.tex && f.tex.nb != null) g.sb[i] = f.tex.nb; } return () => g.sb.set(was); }
  const nb = (n) => { const t = () => 0; t.nb = n; return t; };

  // ---- windows -------------------------------------------------------------------------------------------------------------------------------
  /* a window in a wall made by wall() (Wf), u0..u1, z0..z1. o: frame (its paint), sash (a meeting rail: a house's window; the works' marine
     windows have none), dress curtain | net | blind | sack | board | bare | things, cloth (a ramp), room lit | dim | low | dark (how it is by
     night; dark gives no light), pull (a blind's drop, 0..1), salt (salt in the lower corner), seed, cracked. Never a cross. */
  function win(C, Wf, u0, u1, z0, z1, o) { o = o || {}; const M = Wf.M, w = u1 - u0, h = z1 - z0, room = o.room || 'lit', em = room === 'dark' ? undefined : 'win:' + (C.win++), fr = o.frame || 'rptTrim', tag = 'win.glass', D = -0.09;
    const N = { lit: [0, 1, -1, -1], dim: [-2, -1, -2, -3], low: [-2, 0, -3, -3], dark: [0, 0, 0, 0] }[room]; let lay = 0;           // night steps: the room, the lamp, the cloth, the head
    const q = (a, b, c, d, mat, b0, n, tg) => { const off = D + 0.003 * (++lay); F(C, [M(a, c, off), M(b, c, off), M(b, d, off), M(a, d, off)], mat, { tag: tg || tag, em, b: b0, tex: nb(n), uv: [[a, c], [b, c], [b, d], [a, d]] }); };
    const quad = (P, mat, b0, n) => { const off = D + 0.003 * (++lay); F(C, P.map(([a, c]) => M(a, c, off)), mat, { tag, em, b: b0, tex: nb(n), uv: P }); };
    const px = 1 / 32, pz = 1 / 24.5, sash = o.sash !== false, zm = z0 + h * 0.5;
    q(u0, u1, z0, z1, 'rfPaneD', 0, N[0]);                                                                                                // the room
    q(u0 + w * 0.3, u1 - w * 0.22, z0 + h * 0.1, z0 + h * 0.62, 'rfPaneD', 0, N[1]);                                                       // where the lamp stands, after dark
    if (w > 0.5) quad([[u0 + w * 0.5, z0 + h * 0.52], [u0 + w * 0.74, z0 + h * 0.52], [u0 + w * 0.98, z1 - 4 * pz], [u0 + w * 0.74, z1 - 4 * pz]], 'rfPaneS', o.bright ? 0 : -2, N[0]);   // the sky in the upper light
    const cl = o.cloth || 'rfCloth', dress = o.dress || 'curtain';
    if (dress === 'curtain') for (const k of [0, 1]) { const cw = w * (0.2 + 0.07 * hsh(k, o.seed || 1, 41)), a = k ? u1 - cw : u0, b = k ? u1 : u0 + cw; q(a, b, z0, z1, cl, 0, N[2], 'win.cloth'); q(k ? a : b - 2 * px, k ? a + 2 * px : b, z0, z1, cl, -2, N[2], 'win.cloth'); }
    if (dress === 'net') { q(u0, u1, z0, zm - pz, cl, 0, N[2], 'win.cloth'); for (let a = u0 + 5 * px; a < u1 - 3 * px; a += 7 * px) q(a, a + 2 * px, z0, zm - pz, cl, -1, N[2], 'win.cloth'); }
    if (dress === 'blind') { const zb = z1 - h * (o.pull != null ? o.pull : 0.45); q(u0, u1, zb, z1, cl, 0, N[2], 'win.cloth'); q(u0, u1, zb, zb + 2 * pz, cl, -2, N[3], 'win.cloth'); }
    if (dress === 'sack') { q(u0, u0 + w * 0.62, z0 + h * 0.18, z1, 'rfSack', 0, N[2], 'win.cloth'); q(u0 + w * 0.4, u1, z0 + h * 0.42, z1, 'rfSack', -1, N[2], 'win.cloth'); }
    if (dress === 'things') { let a = u0 + 2 * px; const s = o.seed || 1; for (let k = 0; a < u1 - 5 * px; k++) { const cw = (4 + fl(hsh(k, s, 43) * 4)) * px, ch = (4 + fl(hsh(k, s, 44) * 7)) * pz; q(a, Math.min(u1, a + cw), z0, z0 + ch, ['rptOchre', 'rptGreen', 'rfCloth', 'rfSack'][fl(hsh(k, s, 45) * 4)], -1, N[3], 'win.things'); a += cw + (2 + fl(hsh(k, s, 46) * 4)) * px; } }
    if (o.salt) quad([[u0, z0], [u0 + w * 0.55, z0], [u0 + w * 0.22, z0 + h * 0.3], [u0, z0 + h * 0.42]], 'rfPaneS', -1, N[2]);
    if (o.plants) { let a = u0 + px; const s = o.seed || 1; for (let k = 0; a < u1 - 4 * px; k++) { const cw = (4 + fl(hsh(k, s, 47) * 3)) * px, ch = (5 + fl(hsh(k, s, 48) * 7)) * pz; q(a, Math.min(u1, a + cw), z0 + 3 * pz, z0 + 3 * pz + ch, 'leaf', fl(hsh(k, s, 49) * 2), N[2], 'win.plants'); a += cw + 2 * px; } q(u0, u1, z0, z0 + 3 * pz, 'rptOchre', 0, N[3], 'win.plants'); }
    if (o.cracked) { quad([[u0 + w * 0.12, z0 + h * 0.1], [u0 + w * 0.62, z0 + h * 0.3], [u0 + w * 0.42, z0 + h * 0.72], [u0 + w * 0.2, z0 + h * 0.6]], 'rfPaneD', -2, -3); }
    q(u0, u1, z1 - 3 * pz, z1, 'rfPaneD', -2, N[3]); q(u0, u0 + 2 * px, z0, z1 - 3 * pz, 'rfPaneD', -2, N[3]);                             // the frame's shadow on the glass: head and west jamb
    const fw = o.fw || 0.08, d0 = -0.03, d1 = 0.05; if (sash) fbox(C, M, u0, u1, zm - pz, zm + pz, d0 - 0.03, 0.0, fr, { tag: 'win.sash' });
    if (o.mull) for (const k of [].concat(o.mull)) fbox(C, M, u0 + w * k - px * 1.5, u0 + w * k + px * 1.5, z0, z1, d0 - 0.03, 0.02, fr, { tag: 'win.sash' });
    frame(C, M, u0, u1, z0, z1, fr, fw, o); return em; }
  function frame(C, M, u0, u1, z0, z1, fr, fw, o) { const d0 = -0.03, d1 = 0.05; fbox(C, M, u0 - fw, u1 + fw, z1, z1 + fw + 0.02, d0, d1, fr, { tag: 'win.frame', b: 1 }); fbox(C, M, u0 - fw, u0, z0, z1, d0, d1, fr, { tag: 'win.frame' });
    fbox(C, M, u1, u1 + fw, z0, z1, d0, d1, fr, { tag: 'win.frame' }); fbox(C, M, u0 - fw - 0.05, u1 + fw + 0.05, z0 - 0.09, z0, d0, d1 + 0.07, fr, { tag: 'win.sill', b: 1 });
    if (!o || !o.noDrip) F(C, [M(u0 - fw, z0 - 0.18, 0.012), M(u1 + fw, z0 - 0.18, 0.012), M(u1 + fw, z0 - 0.09, 0.012), M(u0 - fw, z0 - 0.09, 0.012)], 'rfStain', { tag: 'win.drip', b: -1 }); }
  /* a boarded window: the dark behind, planks of three ages across it, each a little off level; o.loose hangs one by a single nail */
  function boarded(C, Wf, u0, u1, z0, z1, o) { o = o || {}; const M = Wf.M, s = o.seed || 1, h = z1 - z0, n = Math.max(2, Math.round(h / 0.3)), bh = h / n, mats = ['rptBoardG', 'rfBare', 'rfCedarW', 'rfBare'];
    F(C, [M(u0, z0, -0.09), M(u1, z0, -0.09), M(u1, z1, -0.09), M(u0, z1, -0.09)], 'rfPaneD', { tag: 'win.dark', b: -1 }); if (o.cracked) F(C, [M(u0 + 0.1, z0 + h * 0.5, -0.085), M(u1 - 0.3, z0 + h * 0.62, -0.085), M(u1 - 0.12, z1 - 0.1, -0.085), M(u0 + 0.25, z1 - 0.05, -0.085)], 'rfPaneS', { tag: 'win.dark', b: -2 });
    frame(C, M, u0, u1, z0, z1, o.frame || 'rptTrim', 0.08, o);
    for (let i = 0; i < n; i++) { if (o.skip === i) continue; const loose = o.loose === i, a = z0 + i * bh + 0.01, l = 0.065 * (1 + fl(hsh(i, s, 3) * 4)), r = 0.065 * (1 + fl(hsh(i, s, 5) * 4)), tilt = loose ? 0.62 : (hsh(i, s, 6) - 0.5) * 0.1, th = bh - 0.09;
      const ua = u0 - l, ub = u1 + r, za = a + (loose ? 0.25 : -tilt / 2), zb = za - (loose ? tilt : -tilt), m = mats[fl(hsh(i, s, 7) * 4)], b = fl(hsh(i, s, 8) * 3) - 1;
      F(C, [M(ua, za, 0.075), M(ub, zb, 0.075), M(ub, zb + th, 0.075), M(ua, za + th, 0.075)], m, { tag: 'win.board', b }); F(C, [M(ua, za + th, 0.075), M(ub, zb + th, 0.075), M(ub, zb + th, 0.05), M(ua, za + th, 0.05)], m, { tag: 'win.board', b: 1 }); } }

  // ---- things a roof carries: each is tagged roofx.<name>, so a slope's breaks can be named -----------------------------------------------------
  /* a ridge ventilator: a drum on a base with a cowl */
  function ventilator(C, e, n, z, o) { o = o || {}; const r = o.r || 0.28, h = o.h || 0.7, m = o.mat || 'rfTin'; box(C, e - r - 0.08, e + r + 0.08, n - r - 0.08, n + r + 0.08, z - 0.5, z + 0.12, m, { tag: 'roofx.ventilator', top: m });
    cyl(C, e, n, r, z + 0.12, z + h, 10, m, { tag: 'roofx.ventilator', b: -1, top: 'rfTinR' }); cyl(C, e, n, r + 0.12, z + h, z + h + 0.12, 10, 'rfTinO', { tag: 'roofx.ventilator', top: 'rfTin', topB: 1 }); }
  /* a stovepipe with a cap, a brick chimney with a pot, a lead at its foot */
  function pipe(C, e, n, z0, z1) { cyl(C, e, n, 0.1, z0 - 0.2, z1, 8, 'rfTinR', { tag: 'roofx.stovepipe', top: 'rptIron' }); box(C, e - 0.17, e + 0.17, n - 0.17, n + 0.17, z1, z1 + 0.09, 'rptIron', { tag: 'roofx.stovepipe', top: 'rfTinO' }); }
  const BRICK = make((u, v) => { const r = fl(v / 0.17), k = fl((u + (r & 1) * 0.16) / 0.32), h = hsh(k, r, 91); return [md(v, 0.17) < 0.045 ? -1 : steps3(h, 0.28, 0.75), h > 0.4 && h < 0.52 ? 'rfTar' : null]; });
  function chimney(C, e0, e1, n0, n1, z0, z1, o) { o = o || {}; const m = o.mat || 'rptOchre'; box(C, e0, e1, n0, n1, z0, z1 - 0.18, m, { tag: 'roofx.chimney', tex: BRICK, noTop: true }); box(C, e0 - 0.08, e1 + 0.08, n0 - 0.08, n1 + 0.08, z1 - 0.18, z1 - 0.06, m, { tag: 'roofx.chimney', b: 1, top: 'rptConc' });
    const ec = (e0 + e1) / 2, nc = (n0 + n1) / 2; cyl(C, ec, nc, Math.min(e1 - e0, n1 - n0) * 0.3, z1 - 0.06, z1 + 0.2, 8, o.pot || 'rfTinO', { tag: 'roofx.chimney', top: 'rfTar', topB: -2 }); }
  /* a plank ladder lying up a slope: from (e, n0, z0) to (e, n1, z1) for a roof along e; w wide */
  function roofLadder(C, a, b, across, o) { o = o || {}; const w = 0.24, m = o.mat || 'rfBare', n = Math.round(Math.hypot(b[0] - a[0], b[1] - a[1], b[2] - a[2]) / 0.4), at = (t, s) => [a[0] + (b[0] - a[0]) * t + across[0] * s, a[1] + (b[1] - a[1]) * t + across[1] * s, a[2] + (b[2] - a[2]) * t];
    for (const s of [-w, w]) stick(C, at(0, s), at(1, s), 0.075, m, { tag: 'roofx.ladder' }); for (let i = 0; i < n; i++) stick(C, at((i + 0.5) / n, -w), at((i + 0.5) / n, w), 0.07, m, { tag: 'roofx.ladder', b: -1 }); }
  /* a gutter along a south eave, a little out of true, and its downpipe */
  function gutter(C, e0, e1, n, z, o) { o = o || {}; const sag = o.sag || 0.0, m = o.mat || 'rfTin', em = (e0 + e1) / 2; for (const [a, b, za, zb] of [[e0, em, z, z - sag], [em, e1, z - sag, z]]) { F(C, [[a, n - 0.12, za - 0.1], [b, n - 0.12, zb - 0.1], [b, n - 0.12, zb], [a, n - 0.12, za]], m, { tag: 'wall.gutter', b: 0 }); F(C, [[a, n - 0.12, za], [b, n - 0.12, zb], [b, n, zb], [a, n, za]], 'rfTar', { tag: 'wall.gutter', b: -1 }); }
    if (o.pipe != null) box(C, o.pipe - 0.05, o.pipe + 0.05, (o.wall != null ? o.wall : n + 0.2) - 0.1, o.wall != null ? o.wall : n + 0.2, 0.15, z - sag - 0.12, m, { tag: 'wall.downpipe' }); }

  root.RptFinish = { revision: '1.0 (Rice Point, second pass)', make, ROOF, WALL, drips, planks, BRICK, skin, nightOn, nb, win, boarded, frame, ventilator, pipe, chimney, roofLadder, gutter };
})(typeof globalThis !== 'undefined' ? globalThis : this);
