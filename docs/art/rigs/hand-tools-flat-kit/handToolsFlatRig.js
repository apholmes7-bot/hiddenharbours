/* HAND TOOLS, LAID FLAT. The clam shovel, the three fishing rods, the clam bucket (empty, and with
   clams) and the 20 L gas can, each lying on a deck or on the ground at the eight compass bearings.
   Drawn on the fleet turntable (deck-loop-kit/Art/isoSolid.js): three-quarter view, elevation 40,
   45 degree steps clockwise, 32 px = 1 m, no AA, binary alpha, RINGLESS (ADR 0031).

   A NEW rig on the shared turntable; it edits no existing rig. Every size and colour is taken from
   the rig that draws the same tool in the hand or standing up, so a dropped tool is the tool the
   player was holding:
     clam shovel   shovelIsoRig.js   SPEC lenUp 0.375 + lenDn 0.665, shaft r 0.022, D-grip, blade
     rods          rodIsoRig.js      TIERS cane 0.95 / coast 1.25 / deep 1.55 m, butt cap, grip, reel
     clam bucket   bucketRig.js      tier 1 steel pail: rB 0.115, rT 0.150, h 0.28, bail 0.13, wood grip
     gas can       fuel-storage-kit/fuelRig.js  jerry s20: 0.348 x 0.168 x 0.470 m, gas grade ramps
   Clams take the soft-shell clam ramp of catch-pass-2-kit/Art/shellfishRig2.js.

   LYING FLAT. The shovel lies blade face up on its shaft and D-grip. A rod lies on its side, the reel
   flat on the ground beside the seat. The bucket lies on its side, its bail standing as a hoop round
   the body with the grip across the top; with clams, a heap shows in the mouth and a few have rolled out. The can
   lies on one broad face, handles and spout at one end. (Standing up, the bucket and the can are
   already drawn: Bucket_pail_*.png and jerry_s20_gas.png.)

   FLAT STEPPED TONES. Each face takes one tone from the fixed upper-left key, rounded to the
   NEAREST ramp step at the facing being drawn, so the ordered dither never fires. Thin parts the
   faces cannot hold (the rod blank, the shovel shaft, the bail wire) are plotted as unbroken lines
   of one tone per stretch: 2 px for the shaft, the grip roller and the inner blank, 1 px for the
   outer blank and the bail. No outline, no rim ring, no depth-edge darkening, no painted highlight
   or shadow. A last pass gives any pixel unlike all eight neighbours the tone around it and breaks
   up 2x2 checkers, so no dots survive.

   THE PIVOT IS THE MIDDLE: the ground (z = 0) under the middle of the tool. For the shovel and the
   rods that is half way between the two ends. For the bucket and the can it is the middle of the
   body (bail, spilled clams, handles and spout left out), so the empty and the full bucket share a
   pivot. Each model is built around that point, and the point is the centre of its cell.

   Eight facings: dir 0..7 = compass bearing 0, 45, .. 315 of the WORKING END (blade, rod tip,
   bucket mouth, can handles), clockwise from north = up the screen.

   Exposes globalThis.HandToolsFlat = { PX_PER_M, FACINGS, ENTITIES, render(id, dir), sheet(id) }. */
(function (root) {
  const K = root.IsoSolid;
  const S = K.S, FACINGS = 8;

  // ---- ramps (dark to light), copied from the rigs named above --------------------------------
  const R = {
    WOOD:  ['#33271b', '#473627', '#5e4630', '#6b4f35', '#8a6a48'],
    GRAPH: ['#101317', '#1d2127', '#2b323a', '#3d454e', '#525c63'],
    STEEL: ['#3a4148', '#565f66', '#7a858c', '#9fabb1', '#c3ced2'],
    NAVY:  ['#0e1526', '#172644', '#223764', '#2f4c88', '#4166ac'],
    CORK:  ['#6b4a2c', '#8c6a45', '#a98352', '#c2a06b', '#d8c290'],
    RUST:  ['#4a100e', '#7c1a15', '#a8241b', '#cf3626', '#e2573c'],
    TEAL:  ['#0d3f3c', '#14554e', '#1c7367', '#2ba39a', '#49b8aa'],
    CLAM:  ['#8a6a48', '#9c7f57', '#c9b083', '#e7d8b0', '#f3ead0'],
    GAS:   ['#4a1410', '#701f18', '#932f22', '#b04a36', '#c9704f'],   // fuelRig FUELS.gas.code
    GASW:  ['#2a0c09', '#40140e', '#5c2015', '#7c3020', '#9c4630'],   // FUELS.gas.deep: the wall with fuel behind
  };

  // ---- small geometry helpers -----------------------------------------------------------------
  const push = (F, a) => { for (const f of a) F.push(f); };
  const xfFaces = (fs, xf) => fs.map((f) => Object.assign({}, f, { v: f.v.map(xf) }));
  const inward = (fs) => fs.map((f) => Object.assign({}, f, { v: f.v.slice().reverse() }));
  // a bar with its cross-section squared to the ground: top face up, two sides, bottom, ends
  function flatBar(p0, p1, hw, hh, mat, b, db) {
    const dx = p1[0] - p0[0], dy = p1[1] - p0[1], L = Math.hypot(dx, dy) || 1;
    const ux = dx / L, uy = dy / L, nx = -uy, ny = ux;   // n = horizontal, across
    const P = (s, a, z) => [p0[0] + ux * s + nx * a, p0[1] + uy * s + ny * a, z];
    const z0 = (p0[2] + p1[2]) / 2 - hh, z1 = z0 + 2 * hh;
    const q = (v, bb) => ({ v, mat, b: (b || 0) + (bb || 0), db: db || 0 });
    return [
      q([P(0, -hw, z1), P(L, -hw, z1), P(L, hw, z1), P(0, hw, z1)]),                 // top
      q([P(0, hw, z0), P(L, hw, z0), P(L, -hw, z0), P(0, -hw, z0)]),                 // bottom
      q([P(0, hw, z1), P(L, hw, z1), P(L, hw, z0), P(0, hw, z0)]),                   // side +n
      q([P(L, -hw, z1), P(0, -hw, z1), P(0, -hw, z0), P(L, -hw, z0)]),               // side -n
      q([P(L, hw, z1), P(L, -hw, z1), P(L, -hw, z0), P(L, hw, z0)]),                 // far end
      q([P(0, -hw, z1), P(0, hw, z1), P(0, hw, z0), P(0, -hw, z0)]),                 // near end
    ];
  }

  // ======================= THE CLAM SHOVEL ======================================================
  // shovelIsoRig.js measures from the grip: the D-grip crossbar is at s = -0.375 (r 0.014), the
  // blade tip at s = +0.665. Middle = (-0.389 + 0.665) / 2 = 0.138, so model y = s - 0.138.
  const SHOVEL = { lenUp: 0.375, lenDn: 0.665, shaftRad: 0.022, crossR: 0.014 };
  SHOVEL.mid = (-(SHOVEL.lenUp + SHOVEL.crossR) + SHOVEL.lenDn) / 2;
  function shovel() {
    const F = [], L = [], m = SHOVEL.mid, ax = SHOVEL.shaftRad;   // the shaft axis rests 22 mm up
    const y = (s) => s - m;
    // D-grip, lying flat: crossbar + two cheeks (graphite)
    push(F, flatBar([-0.054, y(-0.375), ax], [0.054, y(-0.375), ax], 0.016, 0.014, 'fitt', -2.0));
    for (const sx of [-1, 1]) push(F, flatBar([sx * 0.038, y(-0.372), ax], [sx * 0.038, y(-0.300), ax], 0.016, 0.012, 'fitt', -2.0));
    // ferrule collar (blade socket)
    push(F, flatBar([0, y(0.33), ax], [0, y(0.445), ax], 0.027, 0.027, 'fitt', -1.8));
    // blade: tapered plate, face up, lying on the ground
    const s0 = 0.42, s1 = 0.665, w0 = 0.088, w1 = 0.048, z0 = 0.001, z1 = 0.019;
    const plate = (sa, sb, wa, wb, mat, b) => {
      const A = [-wa, y(sa)], B = [wa, y(sa)], C = [wb, y(sb)], D = [-wb, y(sb)];
      const up = (p) => [p[0], p[1], z1], dn = (p) => [p[0], p[1], z0];
      return [
        { v: [up(A), up(B), up(C), up(D)], mat, b, db: 0 },
        { v: [dn(D), dn(C), dn(B), dn(A)], mat, b, db: 0 },
        { v: [up(B), dn(B), dn(C), up(C)], mat, b, db: 0 },
        { v: [up(D), dn(D), dn(A), up(A)], mat, b, db: 0 },
        { v: [up(C), dn(C), dn(D), up(D)], mat, b, db: 0 },
        { v: [up(A), dn(A), dn(B), up(B)], mat, b, db: 0 },
      ];
    };
    const sE = 0.623, wE = w0 + (w1 - w0) * (sE - s0) / (s1 - s0);
    push(F, plate(s0, sE, w0, wE, 'blade', -1.3));
    push(F, plate(sE, s1, wE, w1, 'edge', -1.6));    // the worn steel edge, the last 4 cm
    // the ash shaft: an unbroken 2 px pole from the D-grip cheeks to the collar
    L.push({ pts: [[0, y(-0.300), ax], [0, y(0.335), ax]], ramp: 'WOOD', idx: () => 4, width: 2 });
    return {
      F, L, cell: { W: 48, H: 40 },
      sizeM: { length: +(SHOVEL.lenUp + SHOVEL.crossR + SHOVEL.lenDn).toFixed(3), width: 2 * w0, height: 2 * ax },
      mats: { fitt: { ramp: 'GRAPH' }, blade: { ramp: 'GRAPH', off: 1 }, edge: { ramp: 'STEEL' } },
    };
  }

  // ======================= THE RODS =============================================================
  // rodIsoRig.js measures from the grip centre: butt cap to s = -0.171, grip -0.125..0.15, reel seat
  // 0.15..0.21, blank 0.16..len. Middle = (len - 0.171) / 2.
  const RODS = {
    cane:  { len: 0.95, gripRad: 0.036, blank: 'WOOD',  blankIdx: 3, grip: 'WOOD', gripOff: -1, reel: null,    wrap: null,   thick: 0.40 },
    coast: { len: 1.25, gripRad: 0.048, blank: 'NAVY',  blankIdx: 3, grip: 'CORK', gripOff: 0,  reel: 'RUST',  wrap: null,   thick: 0.45 },
    deep:  { len: 1.55, gripRad: 0.052, blank: 'GRAPH', blankIdx: 3, grip: 'CORK', gripOff: 0,  reel: 'STEEL', wrap: 'TEAL', thick: 0.60 },
  };
  function rod(tier) {
    const t = RODS[tier], F = [], L = [];
    const mid = (t.len - 0.171) / 2, y = (s) => s - mid, gz = t.gripRad;
    push(F, flatBar([0, y(-0.171), gz], [0, y(-0.129), gz], 0.021, 0.021, 'blk', -1.0));          // butt cap
    push(F, flatBar([0, y(-0.125), gz], [0, y(0.150), gz], t.gripRad, t.gripRad, 'grip', -1.2));  // grip
    if (t.reel) {
      push(F, flatBar([0, y(0.150), gz], [0, y(0.210), gz], t.gripRad * 0.72, t.gripRad * 0.72, 'blk', -1.0));   // reel seat
      // the baitcaster, rolled onto its side: flat on the ground beside the seat
      push(F, flatBar([0.058, y(0.150), 0.032], [0.058, y(0.220), 0.032], 0.038, 0.032, 'reel', -1.1));
    }
    // the blank: 2 px from the seat out to `thick` of its length, 1 px to the tip, sagging to the deck
    const s0 = 0.16, z0 = gz * 0.7, z1 = 0.004;
    const at = (f) => [0, y(s0 + (t.len - s0) * f), z0 + (z1 - z0) * f];
    const idxOf = (f) => {
      if (t.wrap && f > 0.06 && f < 0.16) return { ramp: t.wrap, i: 3 };
      return { ramp: t.blank, i: f < 0.30 ? t.blankIdx - 1 : (f > 0.86 ? t.blankIdx + 1 : t.blankIdx) };
    };
    L.push({ pts: [at(0), at(t.thick)], f0: 0, f1: t.thick, style: idxOf, width: 2 });
    L.push({ pts: [at(t.thick), at(1)], f0: t.thick, f1: 1, style: idxOf, width: 1 });
    return {
      F, L, cell: { W: 64, H: 48 },
      sizeM: { length: +(t.len + 0.171).toFixed(3), width: +(2 * t.gripRad + (t.reel ? 0.058 + 0.038 - t.gripRad : 0)).toFixed(3), height: +(2 * t.gripRad).toFixed(3) },
      mats: { grip: { ramp: t.grip, off: t.gripOff }, blk: { ramp: 'GRAPH', off: -1 }, reel: { ramp: t.reel || 'STEEL' } },
    };
  }

  // ======================= THE CLAM BUCKET, ON ITS SIDE =========================================
  // bucketRig.js tier 1: base radius 0.115, rim radius 0.150, height 0.28, bail 0.13 over the rim.
  // On its side the taper tilts the axis up toward the mouth by atan((rT - rB) / h), so the lowest
  // line of the wall lies on the ground. Built in the pail's own frame (base centre at the origin,
  // axis +z) and moved by PAIL_XF, which also centres the body on the pivot.
  const PAIL = { rB: 0.115, rT: 0.150, h: 0.28, bail: 0.13 };
  const tilt = Math.atan((PAIL.rT - PAIL.rB) / PAIL.h), ct = Math.cos(tilt), st = Math.sin(tilt);
  const PAIL_XF = (p) => {            // pail (x, y, z) -> world: z -> +y (the mouth), y -> down
    const Y = p[2], Z = -p[1];
    return [p[0], Y * ct - Z * st - (PAIL.h / 2) * ct, Y * st + Z * ct + PAIL.rB * ct];
  };
  // where the clams lie, in pail metres / world metres. Hand-placed, so every bake is the same.
  const CLAMS_IN = [[-0.075, 0.235], [0.010, 0.245], [0.085, 0.230], [-0.030, 0.165], [0.055, 0.175]];
  const CLAMS_OUT = [[-0.075, 0.215, 0.5], [0.070, 0.225, -0.4], [0.000, 0.300, 0.0], [-0.135, 0.290, 1.2]];
  function clam(F, cxw, cyw, z, ang, b) {
    // a soft-shell clam of a good size: about 8 cm by 5 cm, 3 cm high, lying on a valve
    const c = Math.cos(ang || 0), s = Math.sin(ang || 0), hl = 0.040, hw = 0.026;
    push(F, xfFaces(K.box([0, 0, z + 0.015], [hl, hw, 0.015], 'clam', -1.0, 0.01),
      (p) => [cxw + p[0] * c - p[1] * s, cyw + p[0] * s + p[1] * c, p[2]]));
  }
  function bucket(full) {
    const F = [], L = [], P = PAIL, seg = 12;
    const rOf = (z) => P.rB + (P.rT - P.rB) * (z / P.h);
    const T = (fs) => xfFaces(fs, PAIL_XF);
    // the wall, the rolled rim, the base
    push(F, T(K.tube(0, 0, 0, P.h - 0.03, P.rB, rOf(P.h - 0.03), seg, 'steel', { b: -1.0, caps: 'bottom', capB: -1.6, phase: Math.PI / seg })));
    push(F, T(K.tube(0, 0, P.h - 0.03, P.h, rOf(P.h - 0.03) + 0.006, P.rT + 0.006, seg, 'steel', { b: 0.5, phase: Math.PI / seg })));
    // the inside: the wall seen through the mouth, and the inner face of the base
    const rIn = P.rT - 0.010;
    push(F, T(inward(K.tube(0, 0, 0.02, P.h, P.rB - 0.010, rIn, seg, 'inner', { b: -4.4, caps: 'bottom', capB: -4.0, phase: Math.PI / seg }))));
    // the rim's lip, an annulus at the mouth
    for (let k = 0; k < seg; k++) {
      const a0 = (k / seg) * 2 * Math.PI + Math.PI / seg, a1 = ((k + 1) / seg) * 2 * Math.PI + Math.PI / seg;
      const o = (a, r) => [Math.cos(a) * r, Math.sin(a) * r, P.h];
      F.push({ v: [o(a0, P.rT + 0.006), o(a1, P.rT + 0.006), o(a1, rIn), o(a0, rIn)].map(PAIL_XF), mat: 'steel', b: 0.6, db: 0.004 });
    }
    // the bail ears
    for (const sx of [-1, 1]) push(F, T(K.box([sx * (P.rT + 0.010), 0, P.h - 0.032], [0.012, 0.020, 0.022], 'steel', 0.1, 0.01)));
    // the bail: a tipped pail's bail swings up until it lies against the wall, so it stands as a hoop
    // round the body at the ears (its crown clears the wall by a few mm) with the grip roller lying
    // across the top. (Fallen forward instead, it hugs the rim and reads as an outline of the mouth.)
    const ear = PAIL_XF([0, 0, P.h - 0.032]), R = P.rT + 0.012, rise = P.bail + 0.028, arc = [];
    for (let i = 0; i <= 24; i++) {
      const th = Math.PI * i / 24;
      arc.push([R * Math.cos(th), ear[1], ear[2] + rise * Math.sin(th)]);
    }
    L.push({ pts: arc, ramp: 'STEEL', idx: () => 1, width: 1 });
    const gz = ear[2] + rise + 0.012;
    L.push({ pts: [[-0.045, ear[1], gz], [0.045, ear[1], gz]], ramp: 'WOOD', idx: () => 4, width: 2, db: 0.01 });
    if (full) {
      // the heap inside lies along the lower wall (pail y = +r is the down side)
      for (const [x, z] of CLAMS_IN) {
        const r = rOf(z) - 0.030, yb = Math.sqrt(Math.max(0, r * r - x * x));
        const w = PAIL_XF([x, yb - 0.020, z]);
        clam(F, w[0], w[1], w[2] - 0.006, x * 4, 0);
      }
      const mouth = PAIL_XF([0, P.rT, P.h]);   // the lip, where it touches the ground
      for (const [x, dy, ang] of CLAMS_OUT) clam(F, x, mouth[1] + dy - 0.17, 0, ang, 0);
    }
    return {
      F, L, cell: { W: 32, H: 32 },
      sizeM: { length: P.h, width: +(2 * P.rT).toFixed(3), height: +(2 * P.rT).toFixed(3) },
      mats: { steel: { ramp: 'STEEL' }, inner: { ramp: 'STEEL' }, clam: { ramp: 'CLAM' } },
    };
  }

  // ======================= THE 20 L GAS CAN, ON ITS FACE ========================================
  // fuelRig.js geoJerry, s20: w 0.348 (x), d 0.168 (y, thickness), h 0.470 (z, up to the handles).
  // Lying on a broad face: can z -> world +y (the handle end leads), can y -> world down, middle of
  // the body on the pivot. Drawn full (the wall with fuel behind, as the standing can at fill 1).
  const CAN = { w: 0.348, d: 0.168, h: 0.470 };
  const CAN_XF = (p) => [p[0], p[2] - CAN.h / 2, -p[1] + CAN.d / 2];
  function gasCan() {
    const F = [], hw = CAN.w / 2, hd = CAN.d / 2, H = CAN.h, capT = H - 0.030;
    const T = (fs) => xfFaces(fs, CAN_XF);
    const bar = (a, b, r, mat, bb, db) => K.bar(CAN_XF(a), CAN_XF(b), r, mat, bb, db);
    push(F, T(K.box([0, 0, 0.012], [hw * 0.94, hd * 0.90, 0.012], 'wall', -1.0, 0)));                       // rolled foot
    push(F, T(K.box([0, 0, (0.022 + capT) / 2], [hw, hd, (capT - 0.022) / 2], 'wall', -0.8, 0)));            // the body
    push(F, T(K.box([0, 0, (capT + H) / 2], [hw * 0.90, hd * 0.86, (H - capT) / 2], 'code', -0.9, 0)));      // chamfered top
    push(F, T(K.box([0, -hd - 0.004, H * 0.86], [hw * 0.92, 0.006, 0.016], 'code', -0.9, 0.01)));            // shoulder rib, upper face
    const hr = 0.020, hz = H + hr + 0.006;                                                                   // three handles
    for (const sx of [-1, 0, 1]) {
      const x = sx * hw * 0.56;
      push(F, bar([x, -hd * 0.72, hz], [x, hd * 0.72, hz], [hr, hr], 'code', -0.7, 0.01));
      for (const sy of [-1, 1]) push(F, bar([x, sy * hd * 0.72, hz], [x, sy * hd * 0.86, H - 0.010], [hr, hr], 'code', -0.9, 0.01));
    }
    const spx = hw * 0.58;                                                                                   // spout + cap
    push(F, bar([spx, 0, H - 0.006], [spx + 0.030, hd * 0.30, H + 0.052], [0.028, 0.028], 'wall', -0.6, 0.02));
    push(F, T(K.box([spx + 0.036, hd * 0.34, H + 0.062], [0.032, 0.030, 0.016], 'code', -0.2, 0.03)));
    return {
      F, L: [], cell: { W: 32, H: 32 },
      sizeM: { length: H, width: CAN.w, height: CAN.d },
      mats: { wall: { ramp: 'GASW' }, code: { ramp: 'GAS' } },
    };
  }

  // ---- the catalogue: one entity per sheet ------------------------------------------------------
  const ENTITIES = {
    'laidtool.clam_shovel':        { item: 'tool.shovel',            file: 'LaidTool_clam_shovel',  end: 'blade',   build: () => shovel() },
    'laidtool.rod_cane':           { item: 'tool.rod',               file: 'LaidTool_rod_cane',     end: 'rod tip', build: () => rod('cane') },
    'laidtool.rod_coast':          { item: 'tool.rod_coast',         file: 'LaidTool_rod_coast',    end: 'rod tip', build: () => rod('coast') },
    'laidtool.rod_deep':           { item: 'tool.rod_deep',          file: 'LaidTool_rod_deep',     end: 'rod tip', build: () => rod('deep') },
    'laidtool.clam_bucket_empty':  { item: 'gear.bucket',            file: 'LaidTool_clam_bucket_empty', end: 'mouth', build: () => bucket(false) },
    'laidtool.clam_bucket_clams':  { item: 'gear.bucket',            file: 'LaidTool_clam_bucket_clams', end: 'mouth', build: () => bucket(true) },
    'laidtool.gas_can_20':         { item: 'fuelstore.gas_jerry_s20', file: 'LaidTool_gas_can_20',  end: 'handles', build: () => gasCan() },
  };

  // ---- the raster: the turntable's projector, one flat tone per face, plotted lines ------------
  const LN = K.LN;
  const shadeOf = (n, B) => n[0] * LN[0] + (n[1] * B.se + n[2] * B.ce) * LN[1] + (-n[1] * B.ce + n[2] * B.se) * LN[2];
  function normalOf(a, b, c) {
    const ux = b.xr - a.xr, uy = b.yr - a.yr, uz = b.zr - a.zr, vx = c.xr - a.xr, vy = c.yr - a.yr, vz = c.zr - a.zr;
    let nx = uy * vz - uz * vy, ny = uz * vx - ux * vz, nz = ux * vy - uy * vx;
    const m = Math.hypot(nx, ny, nz) || 1; return [nx / m, ny / m, nz / m];
  }
  const step = (ramp, i) => ramp[Math.max(0, Math.min(ramp.length - 1, i))];

  function paint(model, dir) {
    const { W, H } = model.cell, cx = W / 2, cy = H / 2;
    const B = K.camBasis({ dir });
    const zbuf = new Float32Array(W * H).fill(Infinity), col = new Array(W * H).fill(null);
    const set = (x, y, d, c) => {
      if (x < 0 || y < 0 || x >= W || y >= H || !c) return;
      const i = y * W + x; if (d < zbuf[i]) { zbuf[i] = d; col[i] = c; }
    };
    for (const f of model.F) {
      const rv = f.v.map(([x, y, z]) => K.proj(x, y, z, B, cx, cy));
      const n = normalOf(rv[0], rv[1], rv[2]);
      const M = model.mats[f.mat], ramp = R[M.ramp];
      const c = step(ramp, Math.round(shadeOf(n, B) * K.GAIN + K.BIAS + (f.b || 0)) + (M.off || 0));
      for (let t = 1; t + 1 < rv.length; t++) tri(rv[0], rv[t], rv[t + 1], c, f.db || 0);
    }
    function tri(a, b, c, colr, db) {
      const area = (b.sx - a.sx) * (c.sy - a.sy) - (c.sx - a.sx) * (b.sy - a.sy);
      if (Math.abs(area) < 1e-6) return;
      const x0 = Math.max(0, Math.floor(Math.min(a.sx, b.sx, c.sx))), x1 = Math.min(W - 1, Math.ceil(Math.max(a.sx, b.sx, c.sx)));
      const y0 = Math.max(0, Math.floor(Math.min(a.sy, b.sy, c.sy))), y1 = Math.min(H - 1, Math.ceil(Math.max(a.sy, b.sy, c.sy)));
      for (let y = y0; y <= y1; y++) for (let x = x0; x <= x1; x++) {
        const px = x + 0.5, py = y + 0.5;
        const w0 = ((b.sx - px) * (c.sy - py) - (c.sx - px) * (b.sy - py)) / area;
        const w1 = ((c.sx - px) * (a.sy - py) - (a.sx - px) * (c.sy - py)) / area;
        const w2 = 1 - w0 - w1;
        if (w0 < -0.001 || w1 < -0.001 || w2 < -0.001) continue;
        set(x, y, w0 * a.d + w1 * b.d + w2 * c.d - db, colr);
      }
    }
    // plotted lines: one tone per stretch, 1 or 2 px, depth-tested against the faces
    for (const ln of model.L) {
      const pts = ln.pts.map(([x, y, z]) => K.proj(x, y, z, B, cx, cy));
      let len = 0; for (let k = 1; k < pts.length; k++) len += Math.hypot(pts[k].sx - pts[k - 1].sx, pts[k].sy - pts[k - 1].sy);
      const N = Math.max(2, Math.ceil(len * 3)), seglen = []; let acc = 0;
      for (let k = 1; k < pts.length; k++) { acc += Math.hypot(pts[k].sx - pts[k - 1].sx, pts[k].sy - pts[k - 1].sy); seglen.push(acc); }
      for (let i = 0; i <= N; i++) {
        const want = len * i / N; let k = 0; while (k < seglen.length - 1 && seglen[k] < want) k++;
        const a = pts[k], b = pts[k + 1], s0 = k ? seglen[k - 1] : 0, u = (seglen[k] - s0) > 1e-9 ? (want - s0) / (seglen[k] - s0) : 0;
        const sx = a.sx + (b.sx - a.sx) * u, sy = a.sy + (b.sy - a.sy) * u, d = a.d + (b.d - a.d) * u - 0.03 - (ln.db || 0);
        let c;
        if (ln.style) { const f = ln.f0 + (ln.f1 - ln.f0) * (i / N), st = ln.style(f); c = step(R[st.ramp], st.i); }
        else c = step(R[ln.ramp], ln.idx(i / N));
        const x = Math.floor(sx), y = Math.floor(sy);
        set(x, y, d, c);
        if (ln.width === 2) {
          if (Math.abs(b.sx - a.sx) >= Math.abs(b.sy - a.sy)) set(x, y + 1, d, c); else set(x + 1, y, d, c);
        }
      }
    }
    clean(col, W, H);
    return col;
  }

  // No dots: a pixel unlike all eight of its opaque neighbours takes the tone most of its four
  // edge neighbours share; a 2x2 checker gives its minority pair the majority tone around it.
  function clean(col, W, H) {
    const at = (x, y) => (x < 0 || y < 0 || x >= W || y >= H) ? null : col[y * W + x];
    for (let pass = 0; pass < 6; pass++) {
      let changed = 0;
      for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) {
        const c = at(x, y); if (!c) continue;
        let alone = true, any = false;
        for (let dy = -1; dy <= 1 && alone; dy++) for (let dx = -1; dx <= 1; dx++) {
          if (!dx && !dy) continue; const n = at(x + dx, y + dy); if (!n) continue; any = true;
          if (n === c) { alone = false; break; }
        }
        if (!alone || !any) continue;
        const tally = new Map();
        for (const [dx, dy] of [[0, -1], [0, 1], [-1, 0], [1, 0], [-1, -1], [1, -1], [-1, 1], [1, 1]]) {
          const n = at(x + dx, y + dy); if (n) tally.set(n, (tally.get(n) || 0) + (dx && dy ? 1 : 2));
        }
        let best = null, bn = -1; for (const [k, v] of tally) if (v > bn) { bn = v; best = k; }
        col[y * W + x] = best; changed++;
      }
      for (let y = 0; y + 1 < H; y++) for (let x = 0; x + 1 < W; x++) {
        const a = at(x, y), b = at(x + 1, y), c = at(x, y + 1), d = at(x + 1, y + 1);
        if (!a || !b || !c || !d || a !== d || b !== c || a === b) continue;
        let na = 0, nb = 0;
        for (let dy = -1; dy <= 2; dy++) for (let dx = -1; dx <= 2; dx++) { const n = at(x + dx, y + dy); if (n === a) na++; else if (n === b) nb++; }
        if (na >= nb) { col[y * W + x + 1] = a; col[(y + 1) * W + x] = a; } else { col[y * W + x] = b; col[(y + 1) * W + x + 1] = b; }
        changed++;
      }
      if (!changed) break;
    }
  }

  function toRGBA(col, W, H) {
    const out = new Uint8ClampedArray(W * H * 4);
    for (let i = 0; i < W * H; i++) {
      const c = col[i]; if (!c) continue;
      const [r, g, b] = K.hex2rgb(c); out[i * 4] = r; out[i * 4 + 1] = g; out[i * 4 + 2] = b; out[i * 4 + 3] = 255;
    }
    return out;
  }

  const _models = {};
  const modelOf = (id) => _models[id] || (_models[id] = ENTITIES[id].build());

  /** One facing of one entity: RGBA, cell W x H, the pivot at (W/2, H/2). */
  function render(id, dir) {
    const m = modelOf(id), d = ((dir || 0) % FACINGS + FACINGS) % FACINGS;
    return toRGBA(paint(m, d), m.cell.W, m.cell.H);
  }
  /** The sheet: one row, dir 0..7 left to right. RGBA, (W*8) x H. */
  function sheet(id) {
    const m = modelOf(id), W = m.cell.W, H = m.cell.H, SW = W * FACINGS, out = new Uint8ClampedArray(SW * H * 4);
    for (let k = 0; k < FACINGS; k++) {
      const c = render(id, k);
      for (let y = 0; y < H; y++) out.set(c.subarray(y * W * 4, (y + 1) * W * 4), (y * SW + k * W) * 4);
    }
    return { W: SW, H, rgba: out };
  }
  /** What the sidecar records: cell, pivot, true size. */
  function describe(id) {
    const m = modelOf(id), e = ENTITIES[id];
    return { id, item: e.item, file: e.file, end: e.end, cell: m.cell, pivot: { x: m.cell.W / 2, y: m.cell.H / 2 }, sizeM: m.sizeM };
  }

  root.HandToolsFlat = { PX_PER_M: S, FACINGS, ENTITIES, RAMPS: R, render, sheet, describe };
})(typeof globalThis !== 'undefined' ? globalThis : window);
