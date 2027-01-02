/* Rig 13 carpenter add-on: the tool apron, its tools, and the hair put up in a knot under a band. Load it after the poses (and the weather file, if used).
   It adds one garment ('toolapron') and a few cloth colours to the tables and changes nobody who does not wear them.
   C.CARPENTER.fit(build) hands back a bound figure with the pockets, hammer, pencil and hair sewn on; pass it to render() as the build. */
(function (R) {
  'use strict';
  const P = R.palettes, TABLE = { garment: R.GARMENTS, apronCol: P.APRONS, shirt: P.SHIRTS, hair: P.HAIRS, outfit: P.OUTFITS };
  const add = (field, name, value) => { if (TABLE[field][name]) return; TABLE[field][name] = value; if (R.OPTIONS[field].indexOf(name) < 0) R.OPTIONS[field].push(name); };
  add('garment', 'toolapron', { label: 'Tool apron', short: 'Apron', back: [['cross', 'apronD', 'apron'], ['tie', 'apronD', 'apron']], top: true, sleeve: 'rolled', collar: 'open', boot: 0.15, belt: true, apron: true,
    band: (i) => i === 0 ? 'belt' : 'shirt', wear: { shirt: 'Shirt', trim: 'Apron' } });
  add('apronCol', 'leather', ['#3b2214', '#583521', '#7a4c2d', '#9a663d', '#b98352']);
  add('shirt', 'sage', ['#38442f', '#4b5a3e', '#61724f', '#7a8b63', '#94a47b', '#b0bd98']);
  const WOOD = ['#5a3d22', '#7c5730', '#a0743f', '#c39655', '#dfb878'], IRON = ['#1f262b', '#39434a', '#56636b', '#7d8b93', '#aab6bb'], LEAD = ['#8a5a10', '#b0741a', '#c98a22', '#dca233', '#e8bb52'];

  const sub = (a, b) => a.map((v, i) => v - b[i]), dot = (a, b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2], cross = (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]];
  const unit = (a) => { const l = Math.hypot(...a) || 1; return a.map((v) => v / l); }, mid = (v) => v.reduce((m, p) => m.map((q, i) => q + p[i] / v.length), [0, 0, 0]);
  const area = (v) => { let n = [0, 0, 0]; for (let i = 0; i < v.length; i++) { const c = cross(v[i], v[(i + 1) % v.length]); n = n.map((q, j) => q + c[j]); } return n; };

  /* what is sewn on: lists of faces, each with its bone weights */
  function sewing(B) {
    const out = [], ix = B.sk.ix, on = (n, w) => [[ix[n], w == null ? 1 : w]];
    const face = (v, inside, sk, mat, o) => { v = v.map((p) => p.slice()); let s = v.map((p) => typeof sk === 'function' ? sk(p) : sk); if (dot(area(v), sub(mid(v), inside)) < 0) { v.reverse(); s.reverse(); }
      out.push(Object.assign({ v, mat, b: 0, db: 0, part: 'tool', group: null, minT: 0, side: 0, pt: 0, az: null, sn: null, oh: 0, bone: s.map((q) => q.map((w) => w.slice())) }, o || {})); };
    /* a bar between two points */
    const bar = (a, b, w, t, sk, mat, o) => { const d = unit(sub(b, a)), h = Math.abs(d[2]) > 0.9 ? [1, 0, 0] : [0, 0, 1], x = unit(cross(d, h)), y = cross(d, x), c = [a, b].map((p) => [[-1, -1], [1, -1], [1, 1], [-1, 1]].map(([i, j]) => p.map((v, k) => v + x[k] * i * w / 2 + y[k] * j * t / 2))), m = mid(c[0].concat(c[1]));
      face(c[0], m, sk, mat, o); face(c[1], m, sk, mat, o); for (let i = 0; i < 4; i++) face([c[0][i], c[0][(i + 1) % 4], c[1][(i + 1) % 4], c[1][i]], m, sk, mat, o); };
    /* a round lump: four rings of eight */
    const lump = (c, r, sk, mat, o) => { const q = [-1, -0.55, 0.1, 0.7, 1], ring = q.map((z) => { const s = Math.sqrt(Math.max(0, 1 - z * z)); return Array.from({ length: 8 }, (_, i) => { const a = (i + 0.5) * Math.PI / 4; return [c[0] + Math.cos(a) * s * r[0], c[1] + Math.sin(a) * s * r[1], c[2] + z * r[2]]; }); });
      for (let i = 0; i < 4; i++) for (let k = 0; k < 8; k++) { const k2 = (k + 1) % 8, v = i === 0 ? [ring[0][0], ring[1][k2], ring[1][k]] : i === 3 ? [ring[3][k], ring[3][k2], ring[4][0]] : [ring[i][k], ring[i][k2], ring[i + 1][k2], ring[i + 1][k]]; face(v, c, sk, mat, Object.assign({ b: i === 0 ? -1 : 0 }, o)); } };
    return { out, on, face, bar, lump }; }

  function apron(B, S, o) {
    const D = B.D, F = B.mesh.faces.filter((f) => f.part === 'apron' && f.mat === 'apron'), skirt = F.find((f) => { const z = f.v.map((p) => p[2]); return Math.max(...z) - Math.min(...z) > 0.25 * D.legK || Math.max(...z) - Math.min(...z) > 0.24; }) || F[2];
    const zs = skirt.v.map((p) => p[2]), z0 = Math.min(...zs), z1 = Math.max(...zs), at = (z, side) => { const t = (z - z0) / (z1 - z0), a = skirt.v.filter((p) => p[2] < (z0 + z1) / 2 && p[0] * side > 0)[0], b = skirt.v.filter((p) => p[2] > (z0 + z1) / 2 && p[0] * side > 0)[0]; return a.map((v, i) => v + (b[i] - v) * t); };
    const PL = S.on('pelvis'), H = z1 - z0, inside = [0, 0, (z0 + z1) / 2], patch = (u0, u1, t0, t1, e, mat, b) => { const p = (u, t) => { const l = at(z0 + H * t, -1), r = at(z0 + H * t, 1); return [l[0] + (r[0] - l[0]) * u, l[1] + e, l[2]]; }; S.face([p(u0, t0), p(u1, t0), p(u1, t1), p(u0, t1)], inside, PL, mat, { part: 'apron', db: 0.026, b: b || 0 }); };
    /* two deep pockets with a dark mouth, the seam between them */
    patch(0.02, 0.98, 0.76, 0.86, 0.006, 'apronD', -1); patch(0.45, 0.55, 0.42, 0.78, 0.006, 'apronD', 0); patch(0.02, 0.98, 0.36, 0.43, 0.006, 'apronD', 0);
    if (o.nails) patch(0.36, 0.52, 0.80, 0.95, 0.010, 'toolIron', 1);
    if (o.rule) patch(0.10, 0.24, 0.78, 1.04, 0.010, 'toolWood', 1);
    /* the loop on the apron and the hammer in it: head up over the pocket, handle down the thigh */
    const g = o.side, hip = B.mesh.faces.filter((f) => f.part === 'pelvis').reduce((m, f) => Math.max(m, ...f.v.map((p) => Math.abs(p[0]))), 0), zt = z1 - 0.005, on = (t, e, dx) => { const q = at(z0 + H * t, g); return [q[0] * 0.84 + (dx || 0), q[1] + e, q[2]]; };
    S.bar(on(0.34, 0.022), on(1.04, 0.022), 0.031, 0.024, PL, 'toolWood', { db: 0.03, b: 1 }); S.bar(on(1.08, 0.026, -0.052), on(1.08, 0.026, 0.052), 0.046, 0.036, PL, 'toolIron', { db: 0.032, b: 1 }); S.bar(on(0.86, 0.03, -0.034), on(0.86, 0.03, 0.034), 0.034, 0.02, PL, 'apronD', { db: 0.034 });
    /* a seam across the bib */
    const bib = F.filter((f) => f !== skirt).sort((a, b) => Math.max(...b.v.map((p) => p[2])) - Math.max(...a.v.map((p) => p[2])))[0], top = Math.max(...bib.v.map((p) => p[2])), fy = Math.max(...bib.v.filter((p) => p[2] > top - 0.01).map((p) => p[1]));
    S.face([[-0.05, fy + 0.008, top - 0.085], [0.05, fy + 0.008, top - 0.085], [0.05, fy + 0.008, top - 0.06], [-0.05, fy + 0.008, top - 0.06]], [0, 0, top], S.on('chest'), 'apronD', { part: 'apron', db: 0.024 }); }

  /* the head's own frame: x and y in head widths, z in the rig's unscaled heights (1.31 is the eyes) */
  function headFrame(B) { const D = B.D, k = D.kH, h = D.headZ; return (x, y, z) => [x * k, y * k, h + (D.eyeZ + (z - 1.31) * D.zs - h) * k]; }
  const HAIR = {
    /* curls held up off the face by a rolled band, a heap of them on top */
    heap(B, S) { const f = headFrame(B), k = B.D.kH, H = S.on('head'), L = (x, y, z, r, b) => S.lump(f(x, y, z), r.map((v) => v * k), H, 'hair', { part: 'hair', b: b || 0 });
      for (const [x, y, z, r, b] of [[0, -0.045, 1.660, [0.098, 0.092, 0.088], 0], [-0.065, -0.02, 1.690, [0.058, 0.06, 0.052], 1], [0.070, -0.05, 1.650, [0.056, 0.06, 0.056], -1], [0.015, 0.0, 1.735, [0.060, 0.055, 0.040], 1], [-0.01, -0.10, 1.625, [0.07, 0.05, 0.065], -1]]) L(x, y, z, r, b);
      const ring = (z, w, fr, bk) => [[1, 0.45], [0.55, 1], [-0.55, 1], [-1, 0.45], [-1, -0.45], [-0.55, -1], [0.55, -1], [1, -0.45]].map(([a, c]) => f(a * w, c > 0 ? c * fr : c * bk, z + (c > 0 ? 0.0 : -0.045))), a = ring(1.462, 0.150, 0.150, 0.150), b = ring(1.520, 0.146, 0.144, 0.146), m = f(0, 0, 1.47);
      for (let i = 0; i < 8; i++) { const j = (i + 1) % 8; S.face([a[i], a[j], b[j], b[i]], m, H, 'hat', { part: 'hat', db: 0.02, b: 1 }); }
      for (const g of [-1, 1]) S.bar(f(-0.045, 0.150, 1.510), f(-0.045 + g * 0.050, 0.150, 1.570), 0.036 * k, 0.03 * k, H, 'hat', { part: 'hat', b: g > 0 ? 0 : 1, db: 0.03 }); } };
  function pencil(B, S, g) { const f = headFrame(B), k = B.D.kH, hw = B.mesh.faces.filter((q) => q.part === 'hair' || q.part === 'head').reduce((m, q) => Math.max(m, ...q.v.filter((p) => Math.abs(p[2] - f(0, 0, 1.36)[2]) < 0.03).map((p) => Math.abs(p[0]))), 0.14 * k);
    S.bar([g * (hw + 0.012), 0.10 * k, f(0, 0, 1.345)[2]], [g * (hw + 0.012), -0.10 * k, f(0, 0, 1.415)[2]], 0.026, 0.026, S.on('head'), 'toolLead', { db: 0.02, b: 0 }); }

  function fit(build, wear) { const B = R.buildOf(build), w = wear || {}; if (B.tools) return B; if (B.b.garment !== 'toolapron') throw Error('the tool apron goes on the toolapron garment'); B.tools = true;
    const ramp = (r) => Object.assign({}, B.mats.apron, { ramp: r, off: 0 }); B.mats = Object.assign({}, B.mats, { toolWood: ramp(WOOD), toolIron: ramp(IRON), toolLead: ramp(LEAD) });
    const S = sewing(B); if (w.bare) { const top = headFrame(B)(0, 0, 1.532)[2]; for (const f of B.mesh.faces) if (f.part === 'hair' && Math.max(...f.v.map((p) => p[2])) > top) f.gone = true; }   /* the style's own knot comes off; the new one goes on */
    apron(B, S, Object.assign({ side: 1 }, w)); if (w.hair) HAIR[w.hair](B, S); if (w.pencil) pencil(B, S, w.pencil);
    const M = B.mesh, G = Object.values(M.groups), start = Math.min(...G.map((g) => g[0])), body = M.faces.slice(0, start).filter((f) => !f.gone).concat(S.out), move = body.length - start; M.faces = body.concat(M.faces.slice(start)); for (const g of G) g[0] += move; return B; }
  R.CARPENTER = { VERSION: '1.0.0', fit, HAIR };
})(typeof CharacterIso13 !== 'undefined' ? CharacterIso13 : window.CharacterIso13);
