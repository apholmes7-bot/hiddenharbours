/* Hidden Harbours: one four-legged body, posed.  A species gives its measures (BODY) and coats (MATS); a pose gives where the
   shoulders, hips and paws are.  Legs are solved from joint to paw, so a planted paw stands exactly where the gait puts it. */
(function (root) {
  const P = root.AnimalPainter, cone = P.cone, X = [1, 0, 0];
  const add = (a, b) => [a[0] + b[0], a[1] + b[1], a[2] + b[2]], sub = (a, b) => [a[0] - b[0], a[1] - b[1], a[2] - b[2]], mul = (a, k) => [a[0] * k, a[1] * k, a[2] * k], len = (a) => Math.hypot(...a), unit = (a) => mul(a, 1 / (len(a) || 1)), lerp = (a, b, t) => a + (b - a) * t, mix = (a, b, t) => [lerp(a[0], b[0], t), lerp(a[1], b[1], t), lerp(a[2], b[2], t)];
  const dirOf = (yaw, el) => [Math.sin(yaw) * Math.cos(el), Math.cos(yaw) * Math.cos(el), Math.sin(el)];   // yaw + = to its right
  const cross = (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]];

  /* two bones from a to b (lengths p, q), the joint pushed toward `bend`; returns [joint, end reached] */
  function ik(a, b, p, q, bend) {
    let v = sub(b, a), d = len(v); const max = (p + q) * 0.998, min = Math.abs(p - q) * 1.02 + 1e-4; let e = b;
    if (d > max) { e = add(a, mul(v, max / d)); d = max; } else if (d < min) { e = add(a, mul(unit(d > 1e-6 ? v : [0, 0, -1]), min)); d = min; }
    const u = unit(sub(e, a)), k = (p * p - q * q + d * d) / (2 * d), h = Math.sqrt(Math.max(0, p * p - k * k)); let w = sub(bend, mul(u, bend[0] * u[0] + bend[1] * u[1] + bend[2] * u[2])); w = unit(w);
    return [add(add(a, mul(u, k)), mul(w, h)), e];
  }
  const LEGS = ['FL', 'FR', 'HL', 'HR'];

  /* pose: { sh:[x,y,z], hip:[x,y,z], arch, neck:[pitch, yaw, length], head:[pitch, yaw, tilt], jaw, ear:[left, right] (0 up .. 1 flat back),
     earYaw:[l, r], tail:{ el:[root, tip], yaw:[root, tip], k }, feet:{ FL:[x,y,z] ... }, toe:{ FL: pitch }, hock:{ HL: angle }, tuck:{ FL:true }, dy, lie } */
  function build(D, r) {
    const b = D.BODY, Q = [], eyes = [], feet = {}, m = D.matOf, A = {}, back = D.back || 0, dy = r.dy || 0;
    const sh = r.SH ? r.SH.slice() : add([0, b.sh[0], b.sh[1]], r.sh || [0, 0, 0]), hip = r.HIP ? r.HIP.slice() : add([0, b.hip[0], b.hip[1]], r.hip || [0, 0, 0]); sh[1] += dy; hip[1] += dy;
    const mid = add(mix(sh, hip, 0.5), [r.bend || 0, 0, (r.arch != null ? r.arch : b.arch || 0)]), w = b.wide || 0.9, sq = { squash: [X, w] }, sf = { squash: [X, b.wideF || w] };
    const spineDir = unit(sub(sh, hip));
    // trunk: chest, waist, haunch
    Q.push(cone(sh, mid, b.chest, b.waist, m.trunk, Object.assign({ part: 'trunk' }, sf)), cone(mid, hip, b.waist, b.haunch, m.trunk, Object.assign({ part: 'trunk' }, sq)));
    if (b.breast) Q.push(cone(add(sh, mul(spineDir, b.breast[0])), sh, b.breast[1], b.chest * 0.9, m.breast || m.trunk, sf));
    if (b.rump) Q.push(cone(hip, sub(hip, mul(spineDir, b.rump[0])), b.haunch * 0.96, b.rump[1], m.rump || m.trunk, sq));
    // neck and head
    const nk = r.neck || [0.7, 0, 1], nd = dirOf(nk[1] || 0, nk[0]), n0 = add(sh, add(mul(spineDir, b.neckAt[0]), [0, 0, b.neckAt[1]])), n1 = add(n0, mul(nd, b.neck * (nk[2] != null ? nk[2] : 1)));
    Q.push(cone(n0, n1, b.neckR[0], b.neckR[1], m.neck, { part: 'neck' }));
    const hd = r.head || [0, 0, 0], hy = (nk[1] || 0) + (hd[1] || 0), f = dirOf(hy, hd[0]), side = [Math.cos(hy), -Math.sin(hy), 0], up0 = cross(side, f), tl = hd[2] || 0, up = add(mul(up0, Math.cos(tl)), mul(side, Math.sin(tl))), sd = add(mul(side, Math.cos(tl)), mul(up0, -Math.sin(tl)));
    const H = (x, y, z) => add(add(add(n1, mul(sd, x)), mul(f, y)), mul(up, z)), hR = b.headR, hm = (fn) => (h) => { const d = sub(h.p, n1); return fn({ x: d[0] * sd[0] + d[1] * sd[1] + d[2] * sd[2], y: d[0] * f[0] + d[1] * f[1] + d[2] * f[2], z: d[0] * up[0] + d[1] * up[1] + d[2] * up[2], n: h.n, t: h.t }); };
    const headFrom = Q.length; Q.push(cone(H(0, 0, 0), H(0, hR * b.skull[0], 0), hR, hR * b.skull[1], hm(m.head), { squash: [sd, b.headW || 1.08] }));
    Q.push(cone(H(0, hR * 0.6, -hR * b.muz[3]), H(0, b.muz[0], -hR * b.muz[3] - 0.006), b.muz[1], b.muz[2], hm(m.muzzle || m.head), { db: 0.004 }));
    if (r.jaw) Q.push(cone(H(0, hR * 0.5, -hR * b.muz[3] - 0.014), H(0, b.muz[0] * 0.90, -hR * b.muz[3] - 0.012 - r.jaw), b.muz[1] * 0.6, b.muz[2] * 0.7, m.jaw || 'cream'));
    const nose = H(0, b.muz[0] + b.muz[2] * 0.55, -hR * b.muz[3] + b.muz[2] * 0.35); Q.push(cone(nose, nose, b.nose, b.nose, 'dark', { db: 0.02 }));
    if (b.cheek) for (const s of [-1, 1]) Q.push(cone(H(s * b.cheek[0], b.cheek[1], b.cheek[2]), H(s * b.cheek[0] * 0.6, b.cheek[1] + 0.03, b.cheek[2] - 0.01), b.cheek[3], b.cheek[3] * 0.7, hm(m.cheek || m.head)));
    const er = r.ear || [0, 0], ey = r.earYaw || [0, 0], E = b.ear;
    [-1, 1].forEach((s, i) => { const bk = er[i] * 1.75 + E.back, sp = (E.out + (er[i] > 0.5 ? 0.1 : 0)) * s, ya = ey[i], d0 = [Math.sin(sp), -Math.sin(bk) * Math.cos(sp), Math.cos(bk) * Math.cos(sp)];
      const e0 = H(s * E.at[0], E.at[1], E.at[2]), d = add(add(mul(sd, d0[0]), mul(f, d0[1])), mul(up, d0[2])), e1 = add(e0, mul(d, E.len)), face = unit(add(mul(f, Math.cos(ya)), mul(sd, Math.sin(ya)))), wd = unit(cross(d, face)), fc = unit(cross(wd, d));
      const ep = E.mid ? add(e0, mul(d, E.len * E.mid)) : null, em = (h) => m.ear({ t: ep ? (dot(sub(h.p, e0), d) / E.len) : h.t, front: er[i] < 0.3 && dot(h.n, fc) * Math.sign(dot(fc, f) || 1) > 0.15, s });
      const o = { squash: [fc, E.thin], db: 0.006, thin: 1, fix: E.fix ? E.fix[er[i] > 0.3 ? 1 : 0] : null };
      if (ep) { Q.push(cone(e0, ep, E.r[0], E.r[1], em, o), cone(ep, e1, E.r[1], E.r[2], em, o)); } else Q.push(cone(e0, e1, E.r[0], E.r[1], em, o));
      A[s < 0 ? 'earL' : 'earR'] = e1; });
    if (!r.shut) for (const s of [-1, 1]) eyes.push({ p: H(s * b.eye[0], b.eye[1], b.eye[2]), n: unit(add(mul(sd, s * b.eye[3]), add(mul(f, b.eye[4]), mul(up, 0.35)))), c: D.EYE });
    /* a head drawn by hand (D.HEAD): the solids give way to it */
    let stamp = null; if (D.HEAD && !r.solidHead) { stamp = { p: H(0, hR * 0.30, 0), yaw: hy, el: hd[0], r: hR, shut: !!r.shut }; for (let i = headFrom; i < Q.length; i++) Q[i].head = 1; }
    A.head = n1; A.nose = nose; A.mouth = H(0, b.muz[0] * 0.95, -hR * b.muz[3] - 0.012);
    // legs
    const F = r.feet || {}, rest = b.rest;
    for (const l of LEGS) {
      const fore = l[0] === 'F', s = l[1] === 'L' ? -1 : 1, g = fore ? b.fore : b.hind; if (r.tuck && r.tuck[l]) continue;
      const j = fore ? add(sh, add(mul(spineDir, g.at[0]), [s * g.at[1], 0, g.at[2]])) : add(hip, add(mul(spineDir, g.at[0]), [s * g.at[1], 0, g.at[2]]));
      const t = F[l] || [s * rest[l[0]][0], rest[l[0]][1], 0], paw = [t[0], t[1], t[2] + g.pawR], mt = fore ? m.fore : m.hind, tag = { leg: l, thin: 1 };
      let toe = (r.toe && r.toe[l]) || 0, top, end;
      if (fore) { const k = ik(j, paw, g.up, g.lo, [0, -1, 0.1]); end = k[1]; Q.push(cone(j, k[0], g.r[0], g.r[1], mt(0), tag), cone(k[0], end, g.r[1], g.r[2], mt(1), tag)); }
      else { let ha = r.hock && r.hock[l] != null ? r.hock[l] : (g.hockA + (paw[1] - j[1]) * -g.hockK); ha = Math.max(0.02, Math.min(2.2, ha)); const hk = add(paw, [0, -Math.cos(ha) * g.meta, Math.sin(ha) * g.meta]), k = ik(j, hk, g.up, g.lo, [0, 1, 0.1]); end = add(k[1], sub(paw, hk));
        Q.push(cone(j, k[0], g.r[0], g.r[1], mt(0), tag), cone(k[0], k[1], g.r[1], g.r[2], mt(1), tag), cone(k[1], end, g.r[2], g.r[3], mt(2), tag)); }
      const pd = [0, Math.cos(toe), Math.sin(toe)], pl = g.paw; Q.push(cone(end, add(end, mul(pd, pl)), g.pawR, g.pawR * 0.9, mt(3), tag)); feet[l] = [end[0], end[1], end[2] - g.pawR];
    }
    // tail: a bending chain
    if (b.tail) { const t = r.tail || {}, el = t.el || b.tail.el, yw = t.yaw || [0, 0], n = b.tail.r.length - 1, L = b.tail.len * (t.k || 1); let p = sub(add(hip, [0, 0, b.tail.at[1]]), mul(spineDir, b.tail.at[0])), acc = 0; A.tail0 = p;
      for (let i = 0; i < n; i++) { const u = n > 1 ? i / (n - 1) : 0, e = lerp(el[0], el[1], u), y = lerp(yw[0], yw[1], u), d = [Math.sin(y) * Math.cos(e), -Math.cos(y) * Math.cos(e), Math.sin(e)], q = add(p, mul(d, L / n)), fl = b.tail.flat ? unit(cross(d, cross([0, 0, 1], d))) : null, i0 = i;
        const floor = b.tail.r[i + 1] * (fl ? b.tail.flat : 1) * 0.8; if (q[2] < floor && !r.wet) q[2] = floor; Q.push(cone(p, q, b.tail.r[i], b.tail.r[i + 1], (h) => m.tail((i0 + h.t) / n, h), Object.assign({ part: 'tail' }, fl ? { squash: [fl, b.tail.flat] } : {}))); p = q; }
      A.tail = p; }
    return { Q, eyes, feet, A, stamp };
  }
  const dot = (a, b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2];

  /* one paw's path in a loop.  u: its phase 0..1, planted for u < duty; the ground goes back by exactly `stride` a loop */
  function step(u, duty, stride, lift, over) {
    u = P.mod(u, 1); const span = stride * duty; if (u < duty) return { y: span / 2 - u * stride, z: 0, down: true, toe: 0 };
    const v = (u - duty) / (1 - duty), e = v * v * (3 - 2 * v); return { y: -span / 2 + span * e - (over || 0) * Math.sin(2 * Math.PI * v), z: lift * Math.sin(Math.PI * Math.min(1, v * 1.02)), down: false, toe: -0.9 * Math.sin(Math.PI * v) * (1 - v) };
  }
  /* a gait: per leg a phase offset; returns the feet of frame i of n */
  function gait(D, i, n, g) {
    const feet = {}, toe = {}, down = {}, R = D.BODY.rest; for (const l of LEGS) { const s = step(i / n + g.at[l] + 1e-9, l[0] === 'F' && g.dutyF ? g.dutyF : g.duty, g.stride, g.lift, g.over); feet[l] = [(l[1] === 'L' ? -1 : 1) * R[l[0]][0] * (g.narrow || 1), R[l[0]][1] + s.y + (l[0] === 'F' ? g.fwdF || 0 : g.fwdH || 0), s.z]; toe[l] = s.toe; down[l] = s.down; } return { feet, toe, down };
  }

  /* a whole loop: `more(phase, i)` adds the body's own motion to each frame.  g.v m/s, ms a frame */
  function cycle(D, n, ms, g, more) {
    g = Object.assign({ stride: g.v * n * ms / 1000 }, g); const out = []; for (let i = 0; i < n; i++) out.push(Object.assign(gait(D, i, n, g), more ? more(i / n * 2 * Math.PI, i) : {})); return out;
  }
  /* shoulders and hips of a body at (y, z) pitched by a (nose up +), half length k */
  const air = (y, z, a, k) => ({ SH: [0, y + Math.cos(a) * k, z + Math.sin(a) * k], HIP: [0, y - Math.cos(a) * k, z - Math.sin(a) * k] });

  /* the export every animal shares; D: { W,H,pivot,BODY,MATS,matOf,EYE,ANIMS,AORDER,MOTION,POSE,TRANSITIONS } */
  function animal(D) {
    const M = { W: D.W, H: D.H, pivot: D.pivot, mats: D.MATS, edge: D.EDGE };
    const poseOf = (o) => { const a = D.POSE[o.anim] ? o.anim : D.AORDER[0]; return D.POSE[a][P.mod(o.frame || 0, D.POSE[a].length)]; };
    const model = (o) => { const p = poseOf(o || {}); const q = build(D, p); if (D.extra) D.extra(q, p); if (p.yaw || p.lift) turn(q, p); return Object.assign(q, { pose: p }); };
    function turn(q, p) { const c = Math.cos(p.yaw || 0), s = Math.sin(p.yaw || 0), f = (v) => [v[0] * c + v[1] * s, -v[0] * s + v[1] * c, v[2] + (p.lift || 0)]; for (const g of q.Q) { const mt = g.mat, i = (v) => [v[0] * c - v[1] * s, v[0] * s + v[1] * c, v[2] - (p.lift || 0)]; g.a = f(g.a); g.b = f(g.b); if (g.squash) { const u = g.squash[0]; g.squash = [[u[0] * c + u[1] * s, -u[0] * s + u[1] * c, u[2]], g.squash[1]]; } if (typeof mt === 'function') g.mat = (h) => { const n = h.n; return mt({ t: h.t, p: i(h.p), n: [n[0] * c - n[1] * s, n[0] * s + n[1] * c, n[2]] }); }; } for (const e of q.eyes) { e.p = f(e.p); const n = e.n; e.n = [n[0] * c + n[1] * s, -n[0] * s + n[1] * c, n[2]]; } for (const k in q.A) q.A[k] = f(q.A[k]); if (q.stamp) { q.stamp.p = f(q.stamp.p); q.stamp.yaw += p.yaw || 0; } for (const k in q.feet) q.feet[k] = f(q.feet[k]); }
    function render(dir, o) {
      o = o || {}; const q = model(o), B = P.basis(dir), body = P.toView([0, 0, 0.2], B)[2];
      for (const g of q.Q) if (g.leg) { const s = g.leg[1] === 'L' ? -1 : 1, d = P.toView([s, g.leg[0] === 'F' ? 0.55 : -0.55, 0], B)[2]; if (d > 0.25) g.tone -= 1; }   // the far legs, one step down
      const wz = o.waterZ !== undefined ? o.waterZ : (q.pose.waterZ !== undefined ? q.pose.waterZ : null); const st = q.stamp && headPx(q.stamp, dir); return P.paint(M, st ? q.Q.filter(g => !g.head) : q.Q, st ? [] : q.eyes, dir, { waterZ: wz, stamps: st ? [st] : [] });
    }
    /* D.HEAD: { key: letter -> [material, step], views: { 0..7: rows of letters }, at: { view: [column, row] of the head's middle } }.  The view is
       the way the head faces, 0 north and clockwise as the headings are; a view that is not given keeps the solids; `bib` rows at the foot of a view are the chest
       under the chin and go when the head is down.  A nod slides the
       columns of a head seen from the side, a pixel at a time. */
    function headPx(h, dir) {
      const V = P.mod(Math.round(dir + h.yaw / (Math.PI / 4)), 8); let rows = D.HEAD.views[V]; if (!rows || h.el > (D.HEAD.up || 0.8)) return null; const bib = (D.HEAD.bib || {})[V]; if (bib && h.el < -0.4) rows = rows.slice(0, -bib); const [ax, ay] = D.HEAD.at[V], fx = [0, 1, 1, 1, 0, -1, -1, -1][V], el0 = h.el - (D.HEAD.el || 0), el = el0 > 0 ? el0 * 0.45 : el0, px = [];
      rows.forEach((row, y) => [...row].forEach((c, x) => { if (c === '.' || c === ' ') return; const k = D.HEAD.key[c], dx = x - ax; px.push([dx, y - ay - (fx ? Math.round(Math.sin(el) * dx * fx * 0.8) : 0), k[0], k[1], 0]); })); return { p: h.p, r: h.r, px };
    }
    const sheetOrder = () => { const o = []; for (const a of D.AORDER) for (let f = 0; f < D.ANIMS[a].n; f++) o.push({ anim: a, f }); return o; };
    const anchors = (dir, o) => { const q = model(o || {}), B = P.basis(dir), out = {}; for (const [k, v] of Object.entries(Object.assign({}, q.A, q.feet))) { const w = P.toView(v, B); out[k] = { dx: Math.round(w[0] * 32), dy: Math.round(-w[1] * 32), z: +v[2].toFixed(3) }; } return out; };
    return Object.assign({}, D, { pivot: { x: D.pivot[0], y: D.pivot[1] }, defaultElev: 40, render, model, anchors, sheetOrder, dirOf: (h) => P.mod(Math.round(h / (Math.PI / 4)), 8) });
  }
  root.Quadruped = { build, gait, cycle, air, step, ik, animal, LEGS, add, sub, mul, lerp, mix };
})(globalThis);
