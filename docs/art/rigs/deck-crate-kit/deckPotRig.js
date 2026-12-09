/* DECK POT RIG. The wooden bow-top lobster pot as it stands on a working deck, on a rail or on a wharf:
   the pot her skipper lands beside the hauler, the pot a stack is built of. Drawn on the fleet turntable
   (deck-loop-kit/Art/isoSolid.js): three-quarter view, elevation 40, 45 degree steps clockwise,
   32 px = 1 m, no AA, binary alpha, RINGLESS (ADR 0031).

   Authored by the art-pipeline lane as a NEW rig on the shared turntable; it edits no existing rig. The
   deck-loop kit's trapIsoRig.js keeps drawing the trap pictures (sheets, stacks, the soak marker); this rig
   is the pot made to read at game zoom as a MESH on a hull that turns continuously.

   WHY A SECOND POT AND NOT THE KIT'S. The kit's wooden pot is built true to the timber: nine 26 mm laths,
   19 mm bows, a 12 mm netting head. At 32 px/m every one of those is under one pixel, so on a mesh hull
   the laths merge into one brown lump and the bow-top's half-round reads as a box (measured on the
   2026-12-08 plates: about 30 x 20 px of one tone, the same value as the deck under it). Here every
   member is at least two pixels across and the gaps are at least as wide, so the eye counts them.

   TRUE SIZE, NOT MADE BIG. A traditional wooden lobster pot is 0.9 to 1.2 m long. This one is 1.12 m by
   0.60 m and 0.51 m to the top of its crown lath, the long end of that range, so at 32 px/m it is about
   36 x 19 px in plan and 36 x 27 px drawn at elevation 40. Drawing it larger than that would make it
   a different size from the man beside it.

   VALUE, NOT HUE, CARRIES THE FORM. The deck it stands on is a mid value at noon and the same mid value
   tinted orange at sunset, so a mid-brown pot vanishes into it as the light warms (the tint is a multiply:
   it keeps value ratios and takes hue away). Every surface that faces the sky is drawn from a LIGHT
   bleached-oak ramp and every surface that faces sideways from a DARK one, whatever step the key light
   picks inside each ramp, and the inside of the pot is near black. The pot is then lighter than the deck
   on top and darker on its flanks under any tint.

   FLAT STEPPED TONES. Each face lands exactly on a ramp step for the facing being drawn (snap(), below),
   so it is ONE flat colour and the turntable's dither never fires. No outline is drawn.

   THE MODEL FRAME is the kit's: x along the pot's length, y across it, z up; origin on the ground under
   its centre, so the engine stands it on the deck, rail or wharf point it is placed at.

   Exposes globalThis.DeckPot = { W, H, cx, cy, FACINGS, DIMS, RAMPS, STACK, render(dir, opts), sheet(opts),
   faces(wet), rigFaces(), lodFaces(), mats(wet), origin(), footprint() } plus the turntable's constants for
   the mesh bake. rigFaces() is the rope coil and buoy a stack's top pot wears; lodFaces() one tier of the far
   stack block. All three share mats(), so a stack merges them into one mesh. */
(function (root) {
  const K = root.IsoSolid;
  const S = 32, FACINGS = 8;
  const W = 48, H = 44, cx = 24, cy = 32;

  // Metres. l along x, w across y, h to the TOP of the crown lath (the pot's highest point and the face the
  // pot above stands on); base = the sill under the floor.
  const DIMS = { l: 1.12, w: 0.60, h: 0.51, base: 0.07, bow: 0.032, lath: 0.046, lathThick: 0.014, inset: 0.035 };
  // A STACK, DEFINED BY ITS CONTACTS. The pot above stands with its floor (z = base) on the crown lath of the
  // one below (z = h), its two runners straddling the arch; so the step is exactly h - base, and the arch is
  // sized from h below (the crown lath's top lands on h to the millimetre). Nothing floats and nothing sinks
  // into the pot underneath. contact: the plane each pot touches, in its own frame.
  const STACK = { step_m: +(DIMS.h - DIMS.base).toFixed(3), contact: { bottom: 0, floor: DIMS.base, top: DIMS.h } };

  // Bleached oak in the sun, the same oak turned away from it, the tarred sill, the net and the dark inside.
  const RAMPS = {
    LIT:  ['#a8916b', '#bba47c', '#cbb58d', '#d9c59e', '#e6d6b2'],
    MID:  ['#6b5640', '#7a644b', '#8a7256', '#998061', '#a88e6c'],
    SIDE: ['#2c2118', '#36291d', '#413123', '#4c3a29', '#574330'],
    HEAD: ['#5a4a33', '#6a583e', '#7a6649', '#8a7454', '#9a825f'],
    SILL: ['#120d08', '#18110b', '#1f160e', '#271c12', '#2f2217'],
    // The net and the inside sit a step above black, so a stack's middle tiers keep their laths apart instead of
    // merging into one dark band.
    NET:  ['#1a1814', '#211e19', '#28251e', '#302c24', '#38332a'],
    VOID: ['#0f1415', '#141a1b', '#1a2122', '#20282a', '#273032'],
    WEED: ['#1a2311', '#26301a', '#39471d', '#5c6e2c', '#8a9a45'],
    // The top pot of a rigged stack: its warp coiled on the crown and its buoy laid on the coil. Yellow
    // polypropylene and a red-orange buoy, both lighter or more saturated than the oak, so the top of a
    // stack reads as "ready to set" under any tint.
    ROPE: ['#5e4f18', '#7d6a22', '#9c852c', '#b89f3a', '#d1b84f'],
    BUOY: ['#5a160c', '#7a2010', '#9c2c16', '#bd3d1f', '#d9552c'],
  };
  // Where each kind of face lands on its ramp before the key light moves it (the ramp keeps it in value).
  const TONE = { LIT: -1.6, MID: -1.6, HEAD: -1.4, SIDE: -1.4, SILL: -1.4, NET: -1.2, VOID: -1.2, WEED: -0.8,
                 ROPE: -1.2, BUOY: -1.0 };

  const push = (F, a) => { for (const f of a) F.push(f); };
  const sub = (a, b) => [a[0] - b[0], a[1] - b[1], a[2] - b[2]];
  const cross = (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]];
  const dot = (a, b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2];
  const unit = (a) => { const m = Math.hypot(a[0], a[1], a[2]) || 1; return [a[0] / m, a[1] / m, a[2] / m]; };
  const normalOf = (v) => unit(cross(sub(v[1], v[0]), sub(v[2], v[0])));

  // A face wound so its normal points along `out` (the turntable's box/bar winding: outward faces).
  function face(v, out, mat, b) {
    const n = normalOf(v);
    return { v: dot(n, out) >= 0 ? v : v.slice().reverse(), mat, b: b || 0, db: 0, tag: null };
  }

  // The bow profile: a half ellipse across the pot, y = cos(a) * ry, z = base + sin(a) * rz, a in 0..pi.
  function profile(ry, rz, base, a) { return [Math.cos(a) * ry, base + Math.sin(a) * rz]; }
  function profileNormal(ry, rz, a) { return unit([0, Math.cos(a) * rz, Math.sin(a) * ry]); }

  // A box of half extents (hx, hu, hv) along x, the profile tangent t and m = x cross t, centred at c.
  function boxOnProfile(c, t, hx, hu, hv, mat) {
    const m = cross([1, 0, 0], t);
    return K.box([0, 0, 0], [hx, hu, hv], mat, 0, 0,
      (p) => [c[0] + p[0], c[1] + p[1] * t[1] + p[2] * m[1], c[2] + p[1] * t[2] + p[2] * m[2]]);
  }

  // THE ARCH READS FROM TONE ALONE. A mesh's facet light barely separates a lath at the crown from one at
  // the shoulder, so around the arc the oak is stepped by where it sits: the crown light, the shoulders mid,
  // the lower sides dark. The end bows take the same steps, so the D of each end is drawn as a light arch
  // over a dark netted head, the half-round's silhouette in a single glance.
  function oakAt(a) { const up = Math.sin(a); return up > 0.86 ? 'LIT' : (up > 0.5 ? 'MID' : 'SIDE'); }
  function oak(faces, a) { const m = oakAt(a); return faces.map((f) => Object.assign({}, f, { mat: m, b: TONE[m] })); }

  function pot(wet) {
    const d = DIMS, F = [];
    // rz puts the crown lath's top exactly on h: bow centreline at rz + bow/2, its outer face at rz + 1.5 bow,
    // the lath on it 2 x lathThick thick (see the laths below).
    const hx = d.l / 2, hy = d.w / 2, base = d.base, ry = hy - d.bow, rz = d.h - base - 1.5 * d.bow - 2 * d.lathThick;

    // Sills: two tarred runners under the floor, what a stacked pot lands on.
    for (const sy of [-1, 1]) push(F, K.box([0, sy * (hy - 0.05), base / 2], [hx, 0.05, base / 2], 'SILL'));

    // The dark inside: a closed half-round core inset under the laths, so every gap shows black, not deck.
    const iy = ry - d.inset, iz = rz - d.inset, ix = hx - 0.05, N = 12;
    for (let i = 0; i < N; i++) {
      const a0 = (i / N) * Math.PI, a1 = ((i + 1) / N) * Math.PI;
      const [y0, z0] = profile(iy, iz, base, a0), [y1, z1] = profile(iy, iz, base, a1);
      const out = profileNormal(iy, iz, (a0 + a1) / 2);
      F.push(face([[-ix, y0, z0], [ix, y0, z0], [ix, y1, z1], [-ix, y1, z1]], out, 'VOID', TONE.VOID));
    }
    F.push(face([[-ix, -iy, base], [ix, -iy, base], [ix, iy, base], [-ix, iy, base]], [0, 0, -1], 'VOID', TONE.VOID));

    // The ends: netting panels closing the half round, drawn as fans from the floor's middle.
    for (const sx of [-1, 1]) {
      const x = sx * (hx - 0.03);
      for (let i = 0; i < N; i++) {
        const a0 = (i / N) * Math.PI, a1 = ((i + 1) / N) * Math.PI;
        const [y0, z0] = profile(ry, rz, base, a0), [y1, z1] = profile(ry, rz, base, a1);
        F.push(face([[x, 0, base], [x, y0, z0], [x, y1, z1]], [sx, 0, 0], 'NET', TONE.NET));
      }
    }

    // The netted head in each end: a dark round opening (the funnel's mouth) in a rope ring, low in the D
    // where the lobster walks in.
    for (const sx of [-1, 1]) {
      const x = sx * (hx - 0.03 + 0.006), cz = base + 0.16, r = 0.10, NR = 14;
      for (let i = 0; i < NR; i++) {
        const a0 = (i / NR) * 2 * Math.PI, a1 = ((i + 1) / NR) * 2 * Math.PI;
        const f = face([[x, 0, cz], [x, Math.cos(a0) * r, cz + Math.sin(a0) * r], [x, Math.cos(a1) * r, cz + Math.sin(a1) * r]],
                       [sx, 0, 0], 'VOID', TONE.VOID);
        f.db = 0.01; F.push(f);
        const p0 = [x + sx * 0.008, Math.cos(a0) * (r + 0.02), cz + Math.sin(a0) * (r + 0.02)];
        const p1 = [x + sx * 0.008, Math.cos(a1) * (r + 0.02), cz + Math.sin(a1) * (r + 0.02)];
        push(F, K.bar(p0, p1, 0.02, 'HEAD', TONE.HEAD, 0.012));
      }
    }

    // Three oak bows: one at each end, one amidships. Two pixels square.
    const NB = 18;   // enough segments that the top outline is visibly curved
    for (const x of [-hx + d.bow, 0, hx - d.bow]) {
      for (let i = 0; i < NB; i++) {
        const a0 = (i / NB) * Math.PI, a1 = ((i + 1) / NB) * Math.PI;
        const [y0, z0] = profile(ry + d.bow * 0.5, rz + d.bow * 0.5, base, a0);
        const [y1, z1] = profile(ry + d.bow * 0.5, rz + d.bow * 0.5, base, a1);
        const t = unit([0, y1 - y0, z1 - z0]);
        const len = Math.hypot(y1 - y0, z1 - z0) / 2 + d.bow * 0.35;   // a hair long, so the joints close
        push(F, oak(boxOnProfile([x, (y0 + y1) / 2, (z0 + z1) / 2], t, d.bow, len, d.bow, 'OAK'), (a0 + a1) / 2));
      }
    }

    // Seven laths over the bows, end to end: each about three pixels wide with a two-pixel gap between, so
    // the eye counts them (the kit's nine 26 mm laths are under a pixel and merge).
    for (const s of [0.06, 0.207, 0.353, 0.5, 0.647, 0.793, 0.94]) {
      const a = s * Math.PI;
      const ro = 1.5 * d.bow + d.lathThick;   // laid ON the bows, clear of them
      const [y, z] = profile(ry + ro, rz + ro, base, a);
      const t = unit([0, -Math.sin(a) * (ry + ro), Math.cos(a) * (rz + ro)]);
      push(F, oak(boxOnProfile([0, y, z], t, hx, d.lath, d.lathThick, 'OAK'), a));
    }

    // Wet off the sea floor: weed caught on the laths, two pixels a strand.
    if (wet) {
      for (const [x, s] of [[-0.30, 0.30], [0.18, 0.62], [0.42, 0.40]]) {
        const a = s * Math.PI, ro = d.bow + 2 * d.lathThick;
        const [y, z] = profile(ry + ro, rz + ro, base, a);
        push(F, K.box([x, y, z], [0.05, 0.035, 0.012], 'WEED', TONE.WEED));
        push(F, K.box([x + 0.04, y + (y < 0 ? -0.03 : 0.03), z - 0.07], [0.03, 0.02, 0.05], 'WEED', TONE.WEED));
      }
    }

    // Oak that faces the sky is drawn bleached and lit, oak that faces sideways dark, whatever the key light
    // does inside each ramp: value carries the form under any tint.
    return F.map((f) => {
      if (f.mat !== 'OAK') return f;
      const up = normalOf(f.v)[2] > 0.5;
      return Object.assign({}, f, { mat: up ? 'LIT' : 'SIDE', b: (f.b || 0) + (up ? TONE.LIT : TONE.SIDE) });
    });
  }

  // THE RIGGED TOP. The pot a stack is topped with carries its own warp coiled on the crown and its buoy laid
  // on the coil, the way a stack stands on a setting day. In the pot's frame, resting on z = h, so the mesh
  // bake can bolt it onto whichever pot ends up on top. Every member is at least two pixels across.
  function rigging() {
    const d = DIMS, F = [], top = d.h;
    // The coil: two flat turns, a band of rope 2.5 px wide, on the crown aft of the middle.
    const NC = 12;
    for (const [r, z] of [[0.15, top + 0.025], [0.11, top + 0.06]]) {
      for (let i = 0; i < NC; i++) {
        const a0 = (i / NC) * 2 * Math.PI, a1 = ((i + 1) / NC) * 2 * Math.PI;
        const p0 = [-0.22 + Math.cos(a0) * r, Math.sin(a0) * r, z], p1 = [-0.22 + Math.cos(a1) * r, Math.sin(a1) * r, z];
        push(F, K.bar(p0, p1, [0.04, 0.025], 'ROPE', TONE.ROPE, 0));
      }
    }
    // The buoy: a ten-sided foam body on its stick, laid along the pot beside the coil.
    const NS = 10, bx0 = 0.16, bx1 = 0.46, br = 0.08, bz = top + br;
    for (let i = 0; i < NS; i++) {
      const a0 = (i / NS) * 2 * Math.PI, a1 = ((i + 1) / NS) * 2 * Math.PI;
      const y0 = Math.cos(a0) * br, z0 = bz + Math.sin(a0) * br, y1 = Math.cos(a1) * br, z1 = bz + Math.sin(a1) * br;
      const am = (a0 + a1) / 2;
      F.push(face([[bx0, y0, z0], [bx1, y0, z0], [bx1, y1, z1], [bx0, y1, z1]], [0, Math.cos(am), Math.sin(am)], 'BUOY', TONE.BUOY));
      F.push(face([[bx0, 0, bz], [bx0, y0, z0], [bx0, y1, z1]], [-1, 0, 0], 'BUOY', TONE.BUOY));
      F.push(face([[bx1, 0, bz], [bx1, y0, z0], [bx1, y1, z1]], [1, 0, 0], 'BUOY', TONE.BUOY));
    }
    push(F, K.bar([0.0, 0, bz], [0.60, 0, bz], 0.022, 'SILL', TONE.SILL, 0));
    return F;
  }

  // THE FAR STACK. One tier of a stack as a low pot: the same half-round, from the runners to the crown at h,
  // in six facets around the arc. The flanks are mid oak and the crown the darker oak the key light lifts to the
  // same tone, so a far stack never splits into a pale top tier over dark ones; a dark gap at every joint; each
  // end is the D, a dark netted head inside a broad oak bow, so a stack seen round-ends-out reads
  // as traps. The mesh bake repeats it one step apart (the tier above stands on this crown, as the near pot
  // does) and drops what a neighbour or the tier above hides. About a twentieth of a pot's faces.
  function lodTier() {
    // The block is as wide as the pot really is: its lowest laths stand proud of the runners, so the plan is
    // measured off the built pot rather than read off DIMS.
    let hx = 0, hy = 0;
    for (const f of built(false)) for (const v of f.v) { hx = Math.max(hx, Math.abs(v[0])); hy = Math.max(hy, Math.abs(v[1])); }
    const d = DIMS, F = [], b = d.base, rz = d.h - b, N = 6, gap = 0.16;   // gap: the share of a facet's arc
    const quad = (v, out, mat) => F.push(face(v, out, mat, TONE[mat]));
    const at = (a) => profile(hy, rz, b, a);
    // Runners: the dark sill under the whole plan, sides and ends.
    for (const sy of [-1, 1]) quad([[-hx, sy * hy, 0], [hx, sy * hy, 0], [hx, sy * hy, b], [-hx, sy * hy, b]], [0, sy, 0], 'SILL');
    for (const sx of [-1, 1]) quad([[sx * hx, -hy, 0], [sx * hx, hy, 0], [sx * hx, hy, b], [sx * hx, -hy, b]], [sx, 0, 0], 'SILL');
    // The arc: a lath per facet, a dark gap over every joint.
    const strip = (a0, a1, mat) => {
      const [y0, z0] = at(a0), [y1, z1] = at(a1);
      quad([[-hx, y0, z0], [hx, y0, z0], [hx, y1, z1], [-hx, y1, z1]], profileNormal(hy, rz, (a0 + a1) / 2), mat);
    };
    const da = Math.PI / N, g = 0.5 * gap * da;
    for (let i = 0; i < N; i++) {
      const a0 = i * da, a1 = (i + 1) * da;
      // The crown facets face the sky and the key light lifts them a long way: they take the darker oak so the
      // top tier lands on the flanks' tone instead of standing out pale over the tiers below.
      strip(i === 0 ? a0 : a0 + g, i === N - 1 ? a1 : a1 - g, i === 2 || i === 3 ? 'SIDE' : 'MID');
      if (i < N - 1) strip(a1 - g, a1 + g, 'VOID');
    }
    // The ends: the D. A dark netted head, and over it the end bow as a lit arch two pixels deep.
    const bow = 0.16;
    for (const sx of [-1, 1]) {
      const x = sx * hx;
      for (let i = 0; i < N; i++) {
        const [y0, z0] = at(i * da), [y1, z1] = at((i + 1) * da);
        F.push(face([[x, 0, b], [x, y0, z0], [x, y1, z1]], [sx, 0, 0], 'NET', TONE.NET));
        const [u0, w0] = profile(hy - bow, rz - bow, b, i * da), [u1, w1] = profile(hy - bow, rz - bow, b, (i + 1) * da);
        const xo = x + sx * 0.004, m = 'MID';
        F.push(face([[xo, u0, w0], [xo, y0, z0], [xo, y1, z1], [xo, u1, w1]], [sx, 0, 0], m, TONE[m]));
      }
    }
    return F;
  }

  // The rotated normal and key-light tone of a face at a facing, exactly as the turntable's paint() computes
  // them, so a bias can land the face on a ramp step.
  function toneOf(f, B) {
    const p = f.v.map(([x, y, z]) => K.proj(x, y, z, B, cx, cy));
    const ux = p[1].xr - p[0].xr, uy = p[1].yr - p[0].yr, uz = p[1].zr - p[0].zr;
    const vx = p[2].xr - p[0].xr, vy = p[2].yr - p[0].yr, vz = p[2].zr - p[0].zr;
    let nx = uy * vz - uz * vy, ny = uz * vx - ux * vz, nz = ux * vy - uy * vx;
    const m = Math.hypot(nx, ny, nz) || 1; nx /= m; ny /= m; nz /= m;
    const LN = K.LN;
    const shade = nx * LN[0] + (ny * B.se + nz * B.ce) * LN[1] + (-ny * B.ce + nz * B.se) * LN[2];
    return shade * K.GAIN + K.BIAS + (f.b || 0);
  }

  function snap(F, dir, elev) {
    const B = K.camBasis({ dir, elev });
    return F.map((f) => { const t = toneOf(f, B); return Object.assign({}, f, { b: (f.b || 0) + (Math.round(t) - t) }); });
  }

  function mats(wet) {
    const off = wet ? -1 : 0;
    return {
      LIT: { ramp: RAMPS.LIT, off }, SIDE: { ramp: RAMPS.SIDE, off }, SILL: { ramp: RAMPS.SILL, off: 0 },
      MID: { ramp: RAMPS.MID, off }, HEAD: { ramp: RAMPS.HEAD, off: 0 }, NET: { ramp: RAMPS.NET, off: 0 }, VOID: { ramp: RAMPS.VOID, off: 0 }, WEED: { ramp: RAMPS.WEED, off: 0 },
      // Appended, never inserted: a material's index is its place in this table, and every deck pot mesh (the
      // pot, its rigging, the far block) is baked against the same order so a stack merges them into one mesh.
      ROPE: { ramp: RAMPS.ROPE, off }, BUOY: { ramp: RAMPS.BUOY, off: 0 },
    };
  }

  const cache = {};
  const built = (wet) => cache[wet ? 1 : 0] || (cache[wet ? 1 : 0] = pot(!!wet));

  function render(dir, opts) {
    opts = opts || {};
    const d = ((dir || 0) % FACINGS + FACINGS) % FACINGS;
    const keyline = opts.keyline != null ? opts.keyline : (opts.outline != null ? opts.outline : undefined);
    return K.paint(snap(built(opts.wet), d, opts.elev), { W, H, cx, cy, dir: d, elev: opts.elev, keyline, MATS: mats(opts.wet) });
  }

  function sheet(opts) {
    const SW = W * FACINGS, out = new Uint8ClampedArray(SW * H * 4);
    for (let k = 0; k < FACINGS; k++) {
      const c = render(k, opts);
      for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) {
        const i = (y * W + x) * 4, j = (y * SW + k * W + x) * 4;
        out[j] = c[i]; out[j + 1] = c[i + 1]; out[j + 2] = c[i + 2]; out[j + 3] = c[i + 3];
      }
    }
    return out;
  }

  // THE MESH CONTRACT (as deckCrateRig.js): faces in the model frame, this rig's material table, the
  // turntable's shading constants, read straight off this global by the mesh bake.
  const faces = (wet) => built(wet).map((f) => Object.assign({}, f));
  const rigFaces = () => rigging().map((f) => Object.assign({}, f));
  const lodFaces = () => lodTier().map((f) => Object.assign({}, f));
  const origin = () => [0, 0, 0];
  const footprint = () => [DIMS.l, DIMS.w];
  const MATS = mats(false);

  root.DeckPot = { W, H, cx, cy, PX_PER_M: S, FACINGS, DIMS, RAMPS, STACK, render, sheet,
    MATS, mats, faces, rigFaces, lodFaces, origin, footprint, pivot: { x: cx, y: cy }, PX: S,
    GAIN: K.GAIN, BIAS: K.BIAS, LN: K.LN, BAYER: K.BAYER, defaultElev: K.DEFAULT_ELEV, KEY: '#101a19' };
})(typeof globalThis !== 'undefined' ? globalThis : window);
