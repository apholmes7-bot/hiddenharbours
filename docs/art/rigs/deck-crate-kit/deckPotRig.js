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
   0.60 m and 0.48 m to the crown of its bows, the long end of that range, so at 32 px/m it is about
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
   faces(wet), mats(wet), origin(), footprint() } plus the turntable's constants for the mesh bake. */
(function (root) {
  const K = root.IsoSolid;
  const S = 32, FACINGS = 8;
  const W = 48, H = 44, cx = 24, cy = 32;

  // Metres. l along x, w across y, h to the crown of the bows; base = the sill under the floor.
  const DIMS = { l: 1.12, w: 0.60, h: 0.48, base: 0.07, bow: 0.032, lath: 0.046, lathThick: 0.014, inset: 0.035 };
  // A stack: the next pot sits on the bows of the one below (the kit's wooden step, scaled to this pot).
  const STACK = { step_m: 0.44 };

  // Bleached oak in the sun, the same oak turned away from it, the tarred sill, the net and the dark inside.
  const RAMPS = {
    LIT:  ['#a8916b', '#bba47c', '#cbb58d', '#d9c59e', '#e6d6b2'],
    MID:  ['#6b5640', '#7a644b', '#8a7256', '#998061', '#a88e6c'],
    SIDE: ['#2c2118', '#36291d', '#413123', '#4c3a29', '#574330'],
    HEAD: ['#5a4a33', '#6a583e', '#7a6649', '#8a7454', '#9a825f'],
    SILL: ['#120d08', '#18110b', '#1f160e', '#271c12', '#2f2217'],
    NET:  ['#0e0d0b', '#13110e', '#181611', '#1e1b15', '#24211a'],
    VOID: ['#06090a', '#080c0d', '#0a0f10', '#0c1213', '#0f1617'],
    WEED: ['#1a2311', '#26301a', '#39471d', '#5c6e2c', '#8a9a45'],
  };
  // Where each kind of face lands on its ramp before the key light moves it (the ramp keeps it in value).
  const TONE = { LIT: -1.6, MID: -1.6, HEAD: -1.4, SIDE: -1.4, SILL: -1.4, NET: -1.2, VOID: -1.2, WEED: -0.8 };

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
    const hx = d.l / 2, hy = d.w / 2, base = d.base, ry = hy - d.bow, rz = d.h - base - d.bow;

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
  const origin = () => [0, 0, 0];
  const footprint = () => [DIMS.l, DIMS.w];
  const MATS = mats(false);

  root.DeckPot = { W, H, cx, cy, PX_PER_M: S, FACINGS, DIMS, RAMPS, STACK, render, sheet,
    MATS, mats, faces, origin, footprint, pivot: { x: cx, y: cy }, PX: S,
    GAIN: K.GAIN, BIAS: K.BIAS, LN: K.LN, BAYER: K.BAYER, defaultElev: K.DEFAULT_ELEV, KEY: '#101a19' };
})(typeof globalThis !== 'undefined' ? globalThis : window);
