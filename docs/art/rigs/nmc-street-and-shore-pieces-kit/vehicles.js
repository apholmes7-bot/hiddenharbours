/* NINE MILE CREEK, STREET AND SHORE PIECES: PARKED VEHICLES (kinds on NmcStores' builder). Load after parts.js.
   Five bodies, each in two paints, parked: doors shut, no driver, no lamp lit. The nose points south (-n), so dir 4 shows the nose
   to the camera and the kit's dir d shows the nose toward compass d x 45 deg counterclockwise from north: dir 0 N, 2 W, 4 S, 6 E.
   The origin is the vehicle's ground centre (the middle of its four tyre patches): the picture's pivot.
   These are reference pictures and data, not game sprites: the bake writes the pictures to reference/vehicles/ and every body's
   numbers (sizes, wheelbase, wheels, style, era, paints, parked spot) to vehicles.data.json. Length x width x overall height:
     ssPickupCrew  a crew cab pickup, short box             5.30 x 2.00 x 1.90 m
     ssPickupWork  a regular cab pickup, long box, a headache rack and a cross toolbox   5.30 x 2.00 x 1.94 m (roof 1.88, rack 1.94)
     ssVan         a cargo van, glass in the front doors and the rear doors              5.20 x 2.00 x 2.20 m
     ssSedan       a four door sedan                       4.60 x 1.80 x 1.44 m
     ssCrossover   a five door crossover with roof rails   4.60 x 1.84 x 1.70 m (roof 1.64, rails 1.70)
   o.paint names the body ramp (ssRed ssSilver ssWhite ssForest ssNavy ssBlue ssTan ssCopper). Windows read dark by tone (ssGlass):
   no keyline anywhere. */
(function (root) {
  'use strict';
  const NS = root.NmcStores, SS = root.NmcStreetShore; if (!NS || !SS) throw new Error('vehicles.js: load nmcStores.js and parts.js first');
  const { F, box, flat, stick } = NS.lib, { hcyl } = SS.lib, B = NS.B, K = NS.KINDS;
  const lerp = (a, b, t) => a + (b - a) * t;
  /* the wheel arch, in tyre radii: its radius and the height of its crown (under 2, the tyre's top); the bumpers' wrap round the corners
     (m), so a side view shows each bumper as a block, not a pale line end on */
  const ARCH = { r: 1.25, crown: 1.3 }, WRAP = 0.14, PROUD = 0.02;   // PROUD: how far a bumper stands past the body's end (under a pixel, so
                                                                     // its top is no pale strip at the end of a side view)

  /* the bodies. prof: the top line along the centre, nose to tail, [n, z, what the run to the next point is]; belt: the waist the glass
     stands on; tumble: how far the glass leans in by the roof; spans: the upper side from the windscreen back, [n to, glass | paint] */
  const BODY = {
    ssPickupCrew: { L: 5.3, W: 2.0, sill: 0.5, belt: 1.1, tumble: 0.14, R: 0.39, arch: 0.47, axles: [-1.7, 1.76], c: 0.08, bumper: 'ssChrome',
      prof: [[-2.6, 1.0, 'hood'], [-1.32, 1.1, 'ws'], [-0.78, 1.9, 'roof'], [0.5, 1.9, null]], back: 'cab', spans: [[-0.2, 'glass'], [-0.12, 'paint'], [0.42, 'glass'], [0.5, 'paint']],
      bed: { n0: 0.58, n1: 2.6, top: 1.12, floor: 0.78 }, label: 'A crew cab pickup, short box, parked',
      style: 'full-size pickup, crew cab (four doors), short box', era: 'reads as late 1990s to 2000s: square cab, flat hood, chrome bumpers' },
    ssPickupWork: { L: 5.3, W: 2.0, sill: 0.52, belt: 1.1, tumble: 0.14, R: 0.39, arch: 0.47, axles: [-1.7, 1.7], c: 0.08, bumper: 'ssChrome',
      prof: [[-2.6, 1.0, 'hood'], [-1.32, 1.1, 'ws'], [-0.8, 1.88, 'roof'], [-0.22, 1.88, null]], back: 'cab', spans: [[-0.3, 'glass'], [-0.22, 'paint']],
      bed: { n0: -0.14, n1: 2.6, top: 1.12, floor: 0.8, rack: true, toolbox: true }, label: 'A regular cab pickup, long box, rack and toolbox, parked',
      style: 'full-size pickup, regular cab (two doors), long box, headache rack, cross toolbox', era: 'reads as late 1990s to 2000s: square cab, flat hood, chrome bumpers' },
    ssVan: { L: 5.2, W: 2.0, sill: 0.45, belt: 1.15, tumble: 0.12, R: 0.37, arch: 0.45, axles: [-1.6, 1.7], c: 0.12, bumper: 'ssTrim',
      prof: [[-2.56, 1.0, 'hood'], [-1.7, 1.15, 'ws'], [-0.95, 2.2, 'roof'], [2.56, 2.2, null]], back: 'van', spans: [[-0.32, 'glass'], [2.56, 'paint']], rub: [0.74, 0.82],
      label: 'A cargo van, parked', style: 'full-size cargo van, high roof, glass only in the front doors and the rear doors',
      era: 'reads as 2010s: short sloped hood, tall square box' },
    ssSedan: { L: 4.6, W: 1.8, sill: 0.3, belt: 0.95, tumble: 0.16, R: 0.32, arch: 0.38, axles: [-1.42, 1.4], c: 0.16, bumper: 'ssTrim',
      prof: [[-2.28, 0.8, 'hood'], [-0.95, 0.95, 'ws'], [-0.25, 1.44, 'roof'], [0.75, 1.44, 'rw'], [1.4, 0.98, 'deck'], [2.28, 0.95, null]], back: 'deck',
      spans: [[0.12, 'glass'], [0.22, 'paint'], [1.02, 'glass'], [1.4, 'paint']], label: 'A four door sedan, parked',
      style: 'mid-size four door sedan, three-box', era: 'reads as 2000s: raked windscreen, short deck, body-colour roof' },
    ssCrossover: { L: 4.6, W: 1.84, sill: 0.42, belt: 1.05, tumble: 0.13, R: 0.36, arch: 0.43, axles: [-1.38, 1.36], c: 0.15, bumper: 'ssTrim',
      prof: [[-2.28, 0.92, 'hood'], [-1.1, 1.05, 'ws'], [-0.4, 1.64, 'roof'], [1.92, 1.64, 'rw'], [2.22, 1.1, 'deck'], [2.28, 1.08, null]], back: 'deck',
      spans: [[0.0, 'glass'], [0.1, 'paint'], [1.3, 'glass'], [1.42, 'paint'], [1.98, 'glass'], [2.22, 'paint']], rails: true, label: 'A five door crossover, parked',
      style: 'compact five door crossover, roof rails', era: 'reads as 2010s: short hood, tall glasshouse, roof rails' },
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
    if (S.rails) { const nr0 = pr[2][0] + 0.15, nr1 = pr[3][0] - 0.1, er = wAt(roof) - 0.08; for (const s of [-1, 1]) box(C, s * er - 0.03, s * er + 0.03, nr0, nr1, roof, roof + 0.06, 'ssTrim', { tag: 'rails' }); }
    // ---- the wheels, inside the body's sides (the arch is shallower than the tyre, so nothing shows behind it)
    for (const a of S.axles) for (const s of [-1, 1]) {
      const e0 = s > 0 ? hw - 0.28 : -hw + 0.02, e1 = s > 0 ? hw - 0.02 : -hw + 0.28; hcyl(C, e0, e1, a, S.R, S.R, 12, 'ssTyre', { tag: 'wheel', hub: 'ssChrome', outer: s, hubR: 0.55 }); }
    C.dims = { w: S.W, d: S.L, h: S.bed && S.bed.rack ? roof + 0.06 : roof + (S.rails ? 0.06 : 0), floor: 0 };
  }
  for (const k of Object.keys(BODY)) { const S = BODY[k]; B[k] = function (C) { build(C, S); }; K[k] = { label: S.label, foot: [-S.W / 2, S.W / 2, -S.L / 2, S.L / 2] }; }
  root.NmcStreetShore.VEHICLES = BODY;
})(typeof globalThis !== 'undefined' ? globalThis : this);
