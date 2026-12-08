/* LOBSTER POT: the traditional Maritime wooden lath pot, the half-round bow-top the game's pot already is
   (potRig.js "wood", Assets/_Project/Art/Fishing/PotWood.png), 0.9 x 0.55 x 0.40 m: an oak sill frame, oak bows, grey
   weathered laths running the length over the bows, and lath ends with a netted entrance in each. Eight facings, two states:
   empty, and with catch (two live lobsters on the floor, seen through the lath gaps). Day only: no light, no night picture.

   EVERY FACING SHOWS ITS TOP AND ITS NEAR SIDE (look rule 4). Drawn by DeckSolid (deckSolid.js) as a sill box and a
   half-round arch with two flat end caps. Each lath is a flat board: it takes ONE step of the lath ramp, from the normal at
   its middle (key light upper left, toward the camera), so tones change only at a lath gap:
     crown and the lit slope   step 4      the slope toward the camera   step 3
     the near side             step 2      the shaded slope / east end   step 1
   The ends and the sill are flat faces: top 4, west / south-west 3, south 2, east 1.

   THE THIN THINGS are one-pixel lines, not geometry: five lath gaps along the arch, two each side of the entrance on each
   end, and three oak bows across the arch (painted over the laths, one oak step at the lath's own step). Through a gap you
   see the inside: a dark step of the lath ramp, or a lobster where the ray inside meets one on the floor.

   SIZE AND PIVOT. 32 px to the metre, the pivot at the ground under the middle of the pot (the deck-loop TrapIso convention,
   and the point PotDeckWorkController places the pot at, PotWorldPos). Long side on: 29 x 17 px.

   FACINGS. Rig dir d turns the pot d x 45 degrees counterclockwise; dir 4 shows the long side (local +y, the show face) to
   the camera, the facing of the front-on pot in the game today.

   Exposes globalThis.LobsterPot = { DIMS, STATES, RAMP, render(state, dir) -> { w, h, px, py, rgba, native, stats } }. */
(function (root) {
  'use strict';
  const S = root.DeckSolid;
  const L = 0.9, Wd = 0.55, Ht = 0.40, SILL = 0.05;
  const DIMS = { length: L, width: Wd, height: Ht };
  const RY = Wd / 2, RZ = Ht - SILL, Z0 = SILL;
  const GAPS_DEG = [-60, -30, 0, 30, 60];                         // lath gaps round the arch (0 = the crown)
  const BOWS_X = [-0.3, 0, 0.3];                                   // oak bows across the arch
  const END_GAPS_Y = [-0.17, -0.07, 0.07, 0.17];                   // lath gaps up each end
  const ENTRANCE = { z: 0.2, ry: 0.08, rz: 0.07 };                 // the netted entrance in each end

  const RAMP = {
    lath: ['#34332e', '#4a4943', '#64625a', '#7f7c71', '#9a968a'],   // grey weathered spruce laths: cool, apart from the warm deck
    oak:  ['#2f251b', '#46382a', '#5f4b37', '#7a6146', '#937656'],   // oak bows and sill (potRig.js frame family, flat steps)
    net:  '#2b271e',                                                  // tarred net in the entrance (potRig.js ntSh)
  };
  const CATCH = { shell: '#717b3d', claw: '#78843f' };              // the live lobster lit from above (crustaceanRig2.js LIVE)
  // [x, y, heading] of the two lobsters on the floor, lying along the pot where the lowest lath gaps look down onto the floor
  // (y about -0.08 from one long side, +0.08 from the other), so each long view shows one of them as a run along a gap
  const LAYOUT = [[-0.16, -0.08, 0.15], [0.17, 0.09, 3.0]];

  function lobsterAt(x, y) {
    for (const [cx, cy, yaw] of LAYOUT) {
      const c = Math.cos(yaw), s = Math.sin(yaw), u = (x - cx) * c + (y - cy) * s, v = -(x - cx) * s + (y - cy) * c;
      const inE = (u0, v0, a, b) => ((u - u0) / a) ** 2 + ((v - v0) / b) ** 2 <= 1;
      if (inE(0.13, 0.05, 0.06, 0.028) || inE(0.13, -0.05, 0.055, 0.024)) return 'claw';
      if (inE(0.02, 0, 0.08, 0.036) || inE(-0.12, 0, 0.07, 0.03)) return 'shell';
    }
    return null;
  }
  const deg = Math.PI / 180;
  const archPoint = (x, phi) => [x, RY * Math.sin(phi), Z0 + RZ * Math.cos(phi)];
  const EDGES = [-90, ...GAPS_DEG, 90];
  // which lath (index) a point on the arch lies on
  function lathIndex(P) {
    const phi = Math.atan2(P[1] / RY, (P[2] - Z0) / RZ) / deg;
    for (let i = 0; i + 1 < EDGES.length; i++) if (phi <= EDGES[i + 1] || i + 2 === EDGES.length) return i;
  }
  // how squarely a point of the arch at angle phi faces the camera (1 = straight at it, 0 = edge on, below 0 = away)
  function facing(phi, dir) {
    const n = S.rot([0, Math.sin(phi) / RY, Math.cos(phi) / RZ], dir * Math.PI / 4), l = Math.hypot(n[0], n[1], n[2]), k = S.stepOf(dir);
    return (-n[1] * S.COS + n[2] * k) / (l * Math.hypot(S.COS, k));
  }
  const GLANCE = 0.3;   // a lath gap seen this edge-on (or less) is not drawn: the laths either side read as one
  // the step of every lath at a facing: each by its middle normal (key upper left, toward the camera): crown and lit slope 4,
  // toward the camera 3, near side 2, shaded 1; then a lath whose gap toward the camera is not drawn takes the step of the
  // lath across that gap, so a glancing lath is never a one-pixel sliver of another tone on the silhouette
  function lathSteps(dir) {
    const n = EDGES.length - 1, steps = [], face = [];
    for (let i = 0; i < n; i++) {
      const mid = (EDGES[i] + EDGES[i + 1]) / 2 * deg, w = S.rot([0, Math.sin(mid) / RY, Math.cos(mid) / RZ], dir * Math.PI / 4), l = Math.hypot(w[0], w[1], w[2]);
      const d = (-0.45 * w[0] - 0.2 * w[1] + 0.87 * w[2]) / (l * Math.hypot(0.45, 0.2, 0.87));
      steps.push(d > 0.82 ? 4 : d > 0.6 ? 3 : d > 0.15 ? 2 : 1); face.push(facing(mid, dir));
    }
    const drawn = GAPS_DEG.map((g) => facing(g * deg, dir) >= GLANCE);   // gap j sits between lath j and lath j + 1
    const best = face.indexOf(Math.max(...face));
    for (let i = best + 1; i < n; i++) if (!drawn[i - 1]) steps[i] = steps[i - 1];
    for (let i = best - 1; i >= 0; i--) if (!drawn[i]) steps[i] = steps[i + 1];
    return { steps, drawn };
  }

  const STATES = ['empty', 'catch'];
  function scene(state, dir) {
    const sill = { kind: 'box', min: [-L / 2, -RY, 0], max: [L / 2, RY, SILL] };
    const arch = { kind: 'arch', x0: -L / 2, x1: L / 2, ry: RY, rz: RZ, z0: Z0 };
    const LS = lathSteps(dir), stepAt = (h) => (h.face === 'arch' ? LS.steps[lathIndex(h.P)] : S.planarStep(h.nw));
    const gapPaint = (h) => {
      const k = stepAt(h), gap = RAMP.lath[k >= 4 ? 1 : Math.max(0, k - 2)];
      if (state !== 'catch') return { c: gap };
      const zTop = SILL + 0.04, t = (zTop - h.P[2]) / h.D[2];
      if (t <= 0) return { c: gap };
      const fx = h.P[0] + h.D[0] * t, fy = h.P[1] + h.D[1] * t;
      if (Math.abs(fx) > L / 2 - 0.03 || Math.abs(fy) > RY - 0.03) return { c: gap };
      const part = lobsterAt(fx, fy);
      return part ? { c: CATCH[part], gap } : { c: gap };
    };
    const lines = [];
    GAPS_DEG.forEach((g, j) => LS.drawn[j] &&
      lines.push({ shape: arch, face: 'arch', pts: [archPoint(-L / 2 + 0.02, g * deg), archPoint(L / 2 - 0.02, g * deg)], paint: gapPaint }));
    for (const sx of [-1, 1]) for (const y of END_GAPS_Y) {
      const zt = Z0 + RZ * Math.sqrt(1 - (y / RY) ** 2) - 0.02;
      lines.push({ shape: arch, face: sx < 0 ? 'x-' : 'x+', pts: [[sx * L / 2, y, Z0 + 0.01], [sx * L / 2, y, zt]], paint: gapPaint });
    }
    for (const x of BOWS_X) {
      const pts = []; for (let a = -88; a <= 88; a += 2) pts.push(archPoint(x, a * deg));
      lines.push({ shape: arch, face: 'arch', pts, paint: (h) => ({ c: RAMP.oak[stepAt(h)] }) });
    }
    const tone = (h) => {
      if (h.shape === sill) return RAMP.oak[Math.max(1, S.planarStep(h.nw) - 1)];
      if (h.face !== 'arch' && ((h.P[1] / ENTRANCE.ry) ** 2 + ((h.P[2] - ENTRANCE.z) / ENTRANCE.rz) ** 2 <= 1)) return RAMP.net;
      return RAMP.lath[stepAt(h)];
    };
    return { shapes: [sill, arch], lines, tone, N: 96, ox: 48, oy: 66 };
  }
  function render(state, dir) {
    if (STATES.indexOf(state) < 0) throw new Error('no pot state ' + state);
    const d = ((dir % 8) + 8) % 8;
    return S.render(scene(state, d), d);
  }
  root.LobsterPot = { DIMS, STATES, RAMP, render };
})(typeof globalThis !== 'undefined' ? globalThis : this);
