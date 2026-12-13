/* NINE MILE CREEK, WORK VEHICLES (REFERENCE): A 1990s MINIVAN AND A 1990s SPORT UTILITY (kinds on NmcStores' builder). Load after parts.js.
   Two bodies, each in two paints, parked: doors shut, no driver, no lamp lit. The nose points south (-n), so dir 4 shows the nose to the
   camera and the kit's dir d shows the nose toward compass d x 45 deg counterclockwise from north: dir 0 N, 2 W, 4 S, 6 E. The origin
   is the body's middle on the ground (half way from nose to tail, on the centreline): the picture's pivot. The body builder is the street and shore
   kit's (the parked vehicle reference), copied here with one more back: 'gate', a liftgate with its glass raked to the tail.
   These are reference pictures and data, not game sprites: the bake writes the pictures to reference/vehicles/ and every body's numbers
   to vehicles.data.json. Length x width x overall height:
     wvMinivan   a 1990s family minivan: sliding side door (right side), rear liftgate     4.75 x 1.92 x 1.72 m
     wvSportUte  a 1990s boxy four door sport utility, roof rails                          4.60 x 1.78 x 1.78 m (roof 1.72, rails 1.78)
   Windows read dark by tone (ssGlass): no keyline anywhere. */
(function (root) {
  'use strict';
  const NS = root.NmcStores, WV = root.NmcWorkVehicles; if (!NS || !WV) throw new Error('vehicles.js: load nmcStores.js and parts.js first');
  const { F, box, flat } = NS.lib, { hcyl } = WV.lib, B = NS.B, K = NS.KINDS;
  const lerp = (a, b, t) => a + (b - a) * t;
  /* the wheel arch, in tyre radii: its radius and the height of its crown (under 2, the tyre's top); the bumpers' wrap round the corners
     (m), so a side view shows each bumper as a block, not a pale line end on; PROUD: how far a bumper stands past the body's end */
  const ARCH = { r: 1.25, crown: 1.3 }, WRAP = 0.14, PROUD = 0.02;

  /* the bodies. prof: the top line along the centre, nose to tail, [n, z, what the run to the next point is]; belt: the waist the glass
     stands on; tumble: how far the glass leans in by the roof; spans: the upper side from the windscreen back, [n to, glass | paint];
     track: the sliding door's track [n0, n1]. Real sizes: a 1990s short-wheelbase minivan (about 4.7 m on a 2.9 m wheelbase, 215/65R15
     tyres) and a 1990s mid-size four door sport utility (about 4.6 m on a 2.7 m wheelbase, 235/75R15 tyres) */
  const BODY = {
    wvMinivan: { L: 4.75, W: 1.92, sill: 0.34, belt: 1.0, tumble: 0.12, R: 0.33, arch: 0.4, axles: [-1.42, 1.46], c: 0.14, bumper: 'ssTrim',
      prof: [[-2.375, 0.92, 'hood'], [-1.6, 1.02, 'ws'], [-0.7, 1.72, 'roof'], [2.12, 1.72, 'rw'], [2.375, 1.06, null]], back: 'gate',
      spans: [[-0.12, 'glass'], [0.02, 'paint'], [0.92, 'glass'], [1.08, 'paint'], [1.98, 'glass'], [2.375, 'paint']], track: [1.08, 1.98],
      label: 'A 1990s family minivan, parked',
      style: 'family minivan, three rows: two front doors, a sliding side door on the right, a rear liftgate',
      era: '1990s: a long raked windscreen running into a short sloped hood, one-box profile, grey bumpers' },
    wvSportUte: { L: 4.6, W: 1.78, sill: 0.48, belt: 1.06, tumble: 0.08, R: 0.37, arch: 0.45, axles: [-1.38, 1.34], c: 0.06, bumper: 'ssTrim',
      prof: [[-2.3, 0.98, 'hood'], [-1.25, 1.06, 'ws'], [-0.62, 1.72, 'roof'], [2.2, 1.72, 'rw'], [2.3, 1.14, null]], back: 'gate',
      spans: [[-0.02, 'glass'], [0.1, 'paint'], [0.98, 'glass'], [1.12, 'paint'], [1.92, 'glass'], [2.3, 'paint']], rails: true,
      label: 'A 1990s four door sport utility, parked',
      style: 'mid-size four door sport utility, boxy, roof rails, an upright liftgate',
      era: '1990s: square body, upright glass, flat hood, high ground clearance, grey bumpers and roof rails' },
  };

  function build(C, S) {
    const o = C.s.o, p = o.paint || 'ssSilver', hw = S.W / 2, c = S.c, pr = S.prof, n0 = pr[0][0], belt = S.belt, roof = Math.max(...pr.map(q => q[1]));
    const nEnd = S.bed ? S.bed.n1 : pr[pr.length - 1][0], frontEnd = pr[pr.length - 1][0];
    // the top line at n (front section only), and its width at z (the glass leans in above the belt)
    const topZ = (n) => { for (let i = 0; i + 1 < pr.length; i++) if (n <= pr[i + 1][0] + 1e-9) return lerp(pr[i][1], pr[i + 1][1], (n - pr[i][0]) / ((pr[i + 1][0] - pr[i][0]) || 1)); return pr[pr.length - 1][1]; };
    const wAt = (z) => z <= belt + 1e-6 ? hw - 0.03 : hw - 0.03 - S.tumble * (z - belt) / Math.max(0.01, roof - belt);
    // the bottom of the side at n: the sill, or a shallow arch whose crown stays below the tyre's top, so the body hides the upper part
    // of every wheel (the owner's rule 3: a side view shows the roof and the near side, the wheels partly hidden by the body)
    const ra = S.R * ARCH.r, zArc = S.R * ARCH.crown - ra;
    const botZ = (n) => { let z = S.sill; for (const a of S.axles) { const d = Math.abs(n - a); if (d < ra) z = Math.max(z, zArc + Math.sqrt(ra * ra - d * d)); } return z; };
    // ---- the lower body: two sides in slices (the arches cut into them), the chamfered nose and tail, the hood and deck on top
    const sideRun = (na, nb, top, mat, tag) => { const N = Math.max(2, Math.ceil((nb - na) / 0.06));
      for (let i = 0; i < N; i++) { const a = lerp(na, nb, i / N), b = lerp(na, nb, (i + 1) / N), za = botZ(a), zb = botZ(b), ta = top(a), tb = top(b); if (ta - za < 0.01 && tb - zb < 0.01) continue;
        for (const s of [-1, 1]) F(C, [[s * hw, a, za], [s * hw, b, zb], [s * hw, b, Math.max(zb, tb)], [s * hw, a, Math.max(za, ta)]], mat, { tag }); } };
    const lowTop = (n) => Math.min(belt, topZ(n));
    sideRun(n0 + c, frontEnd - (S.back === 'cab' ? 0 : c), lowTop, p, 'body.side');
    // the nose: its face, its two chamfers, the hood over them
    const zf = topZ(n0), zc = topZ(n0 + c);
    F(C, [[-hw + c, n0, S.sill], [hw - c, n0, S.sill], [hw - c, n0, zf], [-hw + c, n0, zf]], p, { tag: 'body.nose' });
    for (const s of [-1, 1]) F(C, [[s * (hw - c), n0, S.sill], [s * hw, n0 + c, S.sill], [s * hw, n0 + c, zc], [s * (hw - c), n0, zf]], p, { tag: 'body.nose' });
    const nW = pr[1][0], zW = pr[1][1];
    F(C, [[-hw + c, n0, zf], [hw - c, n0, zf], [hw, n0 + c, zc], [hw, nW, zW], [-hw, nW, zW], [-hw, n0 + c, zc]], p, { tag: 'body.hood' });
    // the waist under the glass, full width (only its shoulders show)
    const gEnd = S.back === 'deck' ? pr[pr.length - 2][0] : frontEnd;
    flat(C, -hw, hw, nW, gEnd, belt, p, { tag: 'body.waist' });
    // ---- the glasshouse: windscreen, roof, rear glass, the sides in spans of glass and paint, the pillars
    for (let i = 1; i + 1 < pr.length; i++) { const [na, za, what] = pr[i], [nb, zb] = pr[i + 1]; if (what === 'deck' || what === 'hood') continue;
      const wa = wAt(za), wb = wAt(zb), mat = what === 'roof' ? p : 'ssGlass';
      F(C, [[-wa, na, za], [wa, na, za], [wb, nb, zb], [-wb, nb, zb]], mat, { tag: 'glass.' + what }); }
    // the top line between na and nb as points, for one span of the upper side
    const upper = (na, nb) => { const pts = [[na, belt], [nb, belt]]; const tl = [[nb, topZ(nb)]]; for (let i = pr.length - 1; i >= 0; i--) if (pr[i][0] > na + 1e-6 && pr[i][0] < nb - 1e-6) tl.push([pr[i][0], pr[i][1]]); tl.push([na, topZ(na)]);
      return pts.concat(tl).filter(q => q[1] >= belt - 1e-6); };
    let na = nW;
    for (const [nb, kind] of S.spans) { const pts = upper(na, nb); if (pts.length >= 3) for (const s of [-1, 1]) F(C, pts.map(q => [s * wAt(q[1]), q[0], Math.max(belt, q[1])]), kind === 'glass' ? 'ssGlass' : p, { tag: 'side.' + kind }); na = nb; }
    // the A pillar along the windscreen's edge, a hair proud of the glass
    { const nR = pr[2][0], zR = pr[2][1]; for (const s of [-1, 1]) { const e0 = s * (wAt(belt) + 0.006), e1 = s * (wAt(zR) + 0.006);
      F(C, [[e0, nW, belt], [e0, nW + 0.1, belt], [e1, nR + 0.07, zR], [e1, nR - 0.02, zR]], p, { tag: 'side.pillar' }); } }
    // ---- the back
    if (S.back === 'deck') { const nD = pr[pr.length - 2][0], zD = pr[pr.length - 2][1], nB = pr[pr.length - 1][0], zB = pr[pr.length - 1][1], zb2 = topZ(nB - c);
      // deck lid from the rear glass to the tail, chamfered at its corners; the tail face; its chamfers
      F(C, [[-hw, nD, zD], [hw, nD, zD], [hw, nB - c, zb2], [hw - c, nB, zB], [-hw + c, nB, zB], [-hw, nB - c, zb2]], p, { tag: 'body.deck' });
      F(C, [[-hw + c, nB, S.sill], [hw - c, nB, S.sill], [hw - c, nB, zB], [-hw + c, nB, zB]], p, { tag: 'body.tail' });
      for (const s of [-1, 1]) F(C, [[s * (hw - c), nB, S.sill], [s * hw, nB - c, S.sill], [s * hw, nB - c, zb2], [s * (hw - c), nB, zB]], p, { tag: 'body.tail' });
      for (const s of [-1, 1]) box(C, s * (hw - c - 0.28) - 0.16, s * (hw - c - 0.28) + 0.16, nB - 0.01, nB + 0.012, zB - 0.22, zB - 0.06, 'ssTail', { tag: 'lamp.tail' });
      box(C, -0.22, 0.22, nB - 0.01, nB + 0.014, S.sill + 0.16, S.sill + 0.3, 'ssPlate', { tag: 'plate' });
    } else if (S.back === 'gate') { const nB = frontEnd, zB = pr[pr.length - 1][1], zb2 = Math.min(topZ(nB - c), belt);   // the corner stops at the waist: above it the side leans in
      F(C, [[-hw + c, nB, S.sill], [hw - c, nB, S.sill], [hw - c, nB, zB], [-hw + c, nB, zB]], p, { tag: 'body.tail' });
      for (const s of [-1, 1]) F(C, [[s * (hw - c), nB, S.sill], [s * hw, nB - c, S.sill], [s * hw, nB - c, zb2], [s * (hw - c), nB, zB]], p, { tag: 'body.tail' });
      for (const s of [-1, 1]) box(C, s * (hw - c - 0.08) - 0.08, s * (hw - c - 0.08) + 0.08, nB - 0.01, nB + 0.012, zB - 0.5, zB - 0.06, 'ssTail', { tag: 'lamp.tail' });
      box(C, -0.22, 0.22, nB - 0.01, nB + 0.014, S.sill + 0.2, S.sill + 0.34, 'ssPlate', { tag: 'plate' });
    } else if (S.back === 'van') { const nB = frontEnd, zB = roof;
      F(C, [[-hw + c, nB, S.sill], [hw - c, nB, S.sill], [hw - c, nB, zB - 0.02], [-hw + c, nB, zB - 0.02]], p, { tag: 'body.tail' });
      for (const s of [-1, 1]) F(C, [[s * (hw - c), nB, S.sill], [s * hw, nB - c, S.sill], [s * hw, nB - c, zB], [s * (hw - c), nB, zB - 0.02]], p, { tag: 'body.tail' });
      for (const s of [-1, 1]) box(C, s * 0.5 - 0.4, s * 0.5 + 0.34, nB - 0.01, nB + 0.006, 1.42, 1.98, 'ssGlass', { tag: 'glass.rear' });
      for (const s of [-1, 1]) box(C, s * (hw - c - 0.06) - 0.06, s * (hw - c - 0.06) + 0.06, nB - 0.01, nB + 0.012, 0.8, 1.35, 'ssTail', { tag: 'lamp.tail' });
      box(C, -0.22, 0.22, nB - 0.01, nB + 0.014, S.sill + 0.12, S.sill + 0.26, 'ssPlate', { tag: 'plate' });
    } else { // the pickup's cab back: paint round its rear window
      const nB = frontEnd; F(C, [[-hw, nB, S.sill], [hw, nB, S.sill], [hw, nB, belt], [-hw, nB, belt]], p, { tag: 'cab.back' });
      const wr = wAt(roof); F(C, [[-wAt(belt), nB, belt], [wAt(belt), nB, belt], [wr, nB, roof], [-wr, nB, roof]], p, { tag: 'cab.back' });
      box(C, -wr + 0.12, wr - 0.12, nB, nB + 0.006, belt + 0.1, roof - 0.1, 'ssGlass', { tag: 'glass.rear' }); }
    // ---- the pickup's box
    if (S.bed) { const b = S.bed, t = 0.07, tail = b.n1;
      const bedTop = () => b.top; sideRun(b.n0, tail, bedTop, p, 'bed.side');
      for (const s of [-1, 1]) { flat(C, s > 0 ? hw - t : -hw, s > 0 ? hw : -hw + t, b.n0, tail, b.top, p, { tag: 'bed.rail' });
        F(C, [[s * (hw - t), b.n0, b.floor], [s * (hw - t), tail - t, b.floor], [s * (hw - t), tail - t, b.top], [s * (hw - t), b.n0, b.top]], 'ssLiner', { tag: 'bed.inside' }); }
      flat(C, -hw + t, hw - t, b.n0 + t, tail - t, b.floor, 'ssLiner', { tag: 'bed.floor' });
      box(C, -hw + 0.005, hw - 0.005, b.n0, b.n0 + t, S.sill + 0.1, b.top, p, { tag: 'bed.front', s: { mat: 'ssLiner' }, nf: { mat: 'ssLiner' } });
      F(C, [[-hw, b.n0 + t, b.floor], [hw, b.n0 + t, b.floor], [hw, b.n0 + t, b.top], [-hw, b.n0 + t, b.top]], 'ssLiner', { tag: 'bed.front' });
      box(C, -hw + 0.005, hw - 0.005, tail - t, tail, S.sill, b.top, p, { tag: 'bed.gate', s: { mat: 'ssLiner' } });
      for (const a of [S.axles[1]]) for (const s of [-1, 1]) box(C, s > 0 ? hw - t - 0.26 : -hw + t, s > 0 ? hw - t : -hw + t + 0.26, a - 0.46, a + 0.46, b.floor, b.floor + 0.24, 'ssLiner', { tag: 'bed.hump' });
      for (const s of [-1, 1]) box(C, s * (hw - 0.07) - 0.06, s * (hw - 0.07) + 0.06, tail - 0.005, tail + 0.012, b.top - 0.36, b.top - 0.06, 'ssTail', { tag: 'lamp.tail' });
      box(C, -0.22, 0.22, tail - 0.005, tail + 0.014, S.sill + 0.16, S.sill + 0.3, 'ssPlate', { tag: 'plate' });
      if (b.toolbox) box(C, -hw + 0.01, hw - 0.01, b.n0 + t, b.n0 + 0.55, b.top - 0.02, b.top + 0.3, 'ssChrome', { tag: 'bed.toolbox' });
      if (b.rack) { const nr = b.n0 + 0.04, zt = roof + 0.06; for (const s of [-1, 1]) box(C, s * (hw - 0.05) - 0.04, s * (hw - 0.05) + 0.04, nr - 0.04, nr + 0.04, b.top, zt, 'ssTrim', { tag: 'rack.post' });
        box(C, -hw + 0.05, hw - 0.05, nr - 0.04, nr + 0.04, zt - 0.08, zt, 'ssTrim', { tag: 'rack.bar' }); box(C, -hw + 0.09, hw - 0.09, nr - 0.012, nr + 0.012, b.top + 0.32, zt - 0.08, 'ssGalv', { tag: 'rack.screen' }); } }
    // ---- trim: the bumpers, the grille, the lamps, the mirrors, a rub strip, roof rails
    const nb0 = n0 - PROUD, zb0 = S.sill - 0.1, zb1 = S.sill + 0.2;
    box(C, -hw - 0.01, hw + 0.01, nb0, n0 + WRAP, zb0, zb1, S.bumper, { tag: 'bumper' });
    box(C, -hw - 0.01, hw + 0.01, nEnd - WRAP, nEnd + PROUD, zb0, zb1, S.bumper, { tag: 'bumper' });
    const gz0 = zb1 + 0.04, gz1 = zf - 0.06; if (gz1 - gz0 > 0.08) box(C, -hw + c + 0.3, hw - c - 0.3, n0 - 0.012, n0 + 0.005, gz0, gz1, 'ssTrim', { tag: 'grille' });
    for (const s of [-1, 1]) box(C, s * (hw - c - 0.15) - 0.15, s * (hw - c - 0.15) + 0.15, n0 - 0.014, n0 + 0.005, Math.max(gz0, zf - 0.22), zf - 0.05, 'ssLamp', { tag: 'lamp.head' });
    box(C, -0.22, 0.22, nb0 - 0.012, nb0 + 0.004, zb0 + 0.06, zb0 + 0.2, 'ssPlate', { tag: 'plate' });
    for (const s of [-1, 1]) box(C, s * (hw + 0.04) - 0.06, s * (hw + 0.04) + 0.06, nW + 0.1, nW + 0.2, belt + 0.02, belt + 0.18, S.bumper === 'ssChrome' ? 'ssTrim' : p, { tag: 'mirror' });
    if (S.rub) for (const s of [-1, 1]) F(C, [[s * (hw + 0.008), n0 + c, S.rub[0]], [s * (hw + 0.008), nEnd - c, S.rub[0]], [s * (hw + 0.008), nEnd - c, S.rub[1]], [s * (hw + 0.008), n0 + c, S.rub[1]]], 'ssTrim', { tag: 'rub' });
    if (S.track) F(C, [[-(hw + 0.008), S.track[0], belt - 0.19], [-(hw + 0.008), S.track[1], belt - 0.19], [-(hw + 0.008), S.track[1], belt - 0.1], [-(hw + 0.008), S.track[0], belt - 0.1]], 'ssTrim', { tag: 'track' });
    if (S.rails) { const nr0 = pr[2][0] + 0.15, nr1 = pr[3][0] - 0.1, er = wAt(roof) - 0.08; for (const s of [-1, 1]) box(C, s * er - 0.03, s * er + 0.03, nr0, nr1, roof, roof + 0.06, 'ssTrim', { tag: 'rails' }); }
    // ---- the wheels, inside the body's sides (the arch is shallower than the tyre, so nothing shows behind it)
    for (const a of S.axles) for (const s of [-1, 1]) {
      const e0 = s > 0 ? hw - 0.28 : -hw + 0.02, e1 = s > 0 ? hw - 0.02 : -hw + 0.28; hcyl(C, e0, e1, a, S.R, S.R, 12, 'ssTyre', { tag: 'wheel', hub: 'ssChrome', outer: s, hubR: 0.55 }); }
    C.dims = { w: S.W, d: S.L, h: S.bed && S.bed.rack ? roof + 0.06 : roof + (S.rails ? 0.06 : 0), floor: 0 };
  }

  for (const k of Object.keys(BODY)) { const S = BODY[k]; B[k] = function (C) { build(C, S); }; K[k] = { label: S.label, foot: [-S.W / 2, S.W / 2, -S.L / 2, S.L / 2] }; }
  root.NmcWorkVehicles.VEHICLES = BODY;
})(typeof globalThis !== 'undefined' ? globalThis : this);
