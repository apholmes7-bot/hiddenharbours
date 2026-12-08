/* CARRY CONTAINERS: the three things the player lifts with both hands. Each stands on the ground or on a deck, empty, part
   full or full, in the eight set-piece facings, drawn by the kit's solid renderer (solid.js). Day only: nothing here carries a
   light, so there is no night picture.

   THE SAME PICTURE ON THE GROUND AND ON A DECK. Nothing under a container changes how it looks: no shadow is painted (no
   painted light) and its base is the same flat foot either way. So each state is ONE picture whose pivot is the ground
   under the middle of the container; on a deck that same pivot goes on the deck point. Both uses are recorded in data.

   EVERY FACING SHOWS ITS TOP AND ITS NEAR SIDE (look rule 4). Tones, one flat step of a five-step ramp each:
     the rim or the lid (faces up)        step 4
     facing west / south-west (the key)   step 3
     facing south (the camera)            step 2
     facing east / south-east             step 1
   An open container's inside walls are one step darker than the same facing outside (the inside is in its own shade).

   THE PIECES (real working sizes, metres: length along x, width along y, height):
     FISH TRAY      0.80 x 0.50 x 0.20  moulded plastic stacking fish box, faded blue, a hand hole in each end, a rib round
                                       the sides. Fill: whole groundfish (cod and haddock) laid on their sides, ice between.
     CLAM TOTE      0.56 x 0.38 x 0.28  vented plastic harvest tote, green, inside about 0.51 x 0.33 x 0.26 = 44 litres (a
                                       heaped bushel), a hand hole in each end, five vent slots on each long side. Fill:
                                       soft-shell clams, seen over the rim and through the vents (a vent shows clams
                                       when the fill is over its middle).
     LOBSTER CRATE  0.90 x 0.60 x 0.35  the slatted wooden lobster crate with rope handles: the deck catch kit's crate (#1686),
                                       the same size, wood and drawing, copied verbatim, so the pictures are the same.

   THE GRIPS. Two per container, in metres from the pivot (+x along the length, +y the show face, +z up): the middle of each
   end's hand hole or rope handle. gripL and gripR are the carrier's left and right hand when they stand at the +y long
   side and face the container (toward -y): left hand at +x, right hand at -x.

   FACINGS. Rig dir d turns the container d x 45 degrees counterclockwise (SetPieceDef.ToWorld), so dir 4 shows the long side
   (local +y, the show face) to the camera.

   Exposes globalThis.CarryContainers = { KEYS, STATES, PIECES: { fishTray, clamTote, lobsterCrate } } where each piece is
   { DIMS, GRIPS, WEIGHT, RAMP, render(state, dir) -> { w, h, px, py, rgba, native, stats } }. */
(function (root) {
  'use strict';
  const S = root.DeckSolid;
  const STATES = ['empty', 'part', 'full'];
  const lit = (h) => S.planarStep(h.nw);
  const insideFace = (f) => f.startsWith('in-');
  const MIN_PATCH = 4;                                              // no patch of one colour under 4 px (fish tray, clam tote)

  // ---- FISH TRAY -----------------------------------------------------------------------------------------------------------
  const fishTray = (() => {
    const L = 0.80, Wd = 0.50, Ht = 0.20, WALL = 0.03, FLOOR = 0.02;
    const DIMS = { length: L, width: Wd, height: Ht, wall: WALL, floor: FLOOR };
    const FILLZ = { empty: FLOOR, part: FLOOR + 0.07, full: Ht - 0.035 };
    const HOLE = { halfW: 0.07, z: 0.15, halfH: 0.025 };           // the hand hole in each end
    const RIB_Z = 0.08;                                             // the moulded rib round the long sides
    const RAMP = { plastic: ['#1f3345', '#2b4861', '#3a5f7d', '#4d7898', '#6992b0'] };
    const FISH = { cod: { back: '#5d5c40', belly: '#bdb795' }, haddock: { back: '#454c50', belly: '#b7bcbb' } };
    const ICE = '#c5d3d4';
    // the top layer of each fill in plan: [x, y, heading (0 = head toward +x), length, kind, back side (+1 or -1 across)]
    const LAYOUT = {
      part: [[-0.12, -0.15, 0.08, 0.40, 'cod', 1], [0.16, -0.06, Math.PI - 0.1, 0.40, 'haddock', -1], [-0.14, 0.05, -0.05, 0.38, 'cod', 1],
        [0.15, 0.15, Math.PI + 0.06, 0.36, 'cod', -1]],
      full: [[-0.16, -0.17, 0.05, 0.40, 'cod', 1], [0.21, -0.165, Math.PI + 0.08, 0.34, 'haddock', -1],
        [0.12, -0.06, Math.PI - 0.06, 0.42, 'cod', -1], [-0.25, -0.055, 0.1, 0.26, 'haddock', 1],
        [-0.10, 0.055, -0.08, 0.40, 'haddock', 1], [0.24, 0.06, Math.PI, 0.30, 'cod', -1],
        [0.10, 0.17, Math.PI + 0.1, 0.42, 'cod', -1], [-0.25, 0.165, 0.05, 0.26, 'cod', 1]],
    };
    function fishAt(lay, x, y) {
      for (let i = lay.length - 1; i >= 0; i--) {                   // the later fish lies on top
        const [cx, cy, yaw, len, kind, backSide] = lay[i];
        const c = Math.cos(yaw), s = Math.sin(yaw), u = (x - cx) * c + (y - cy) * s, v = -(x - cx) * s + (y - cy) * c;
        const a = len * 0.42, b = 0.06;
        const inBody = (u / a) ** 2 + (v / b) ** 2 <= 1;
        const tu = -u - a, inTail = tu >= -0.01 && tu <= len * 0.14 && Math.abs(v) <= 0.012 + tu * 0.55;
        if (inBody || inTail) return FISH[kind][v * backSide >= 0 ? 'back' : 'belly'];
      }
      return null;
    }
    function scene(state) {
      const tub = { kind: 'tub', min: [-L / 2, -Wd / 2, 0], max: [L / 2, Wd / 2, Ht], wall: WALL, fillZ: FILLZ[state] };
      const lines = [];
      const rib = (h) => ({ c: RAMP.plastic[Math.max(0, lit(h) - 1)] });
      for (const sy of [-1, 1]) lines.push({ shape: tub, face: sy < 0 ? 'y-' : 'y+', pts: [[-L / 2 + 0.03, sy * Wd / 2, RIB_Z], [L / 2 - 0.03, sy * Wd / 2, RIB_Z]], paint: rib });
      const tone = (h) => {
        const k = lit(h), P = h.P;
        if (h.face === 'fill') {
          if (state === 'empty') return RAMP.plastic[2];
          return fishAt(LAYOUT[state], P[0], P[1]) || ICE;
        }
        if (insideFace(h.face)) return RAMP.plastic[Math.max(0, k - 1)];
        if ((h.face === 'x-' || h.face === 'x+') && Math.abs(P[1]) <= HOLE.halfW && Math.abs(P[2] - HOLE.z) <= HOLE.halfH) return RAMP.plastic[0];
        return RAMP.plastic[k];
      };
      return { shapes: [tub], lines, tone, N: 96, ox: 48, oy: 66, minPatch: MIN_PATCH };
    }
    const GRIPS = { gripL: [L / 2, 0, HOLE.z], gripR: [-L / 2, 0, HOLE.z] };
    const WEIGHT = { emptyKg: 3.5, fullKg: 25, partFill: 0.5, holds: 'about 21.5 kg of whole groundfish and ice' };
    return { DIMS, GRIPS, WEIGHT, RAMP, FILLZ, render: (state, dir) => S.render(scene(state), ((dir % 8) + 8) % 8) };
  })();

  // ---- CLAM TOTE -----------------------------------------------------------------------------------------------------------
  const clamTote = (() => {
    const L = 0.56, Wd = 0.38, Ht = 0.28, WALL = 0.025, FLOOR = 0.02;
    const DIMS = { length: L, width: Wd, height: Ht, wall: WALL, floor: FLOOR, insideLitres: 44 };
    const FILLZ = { empty: FLOOR, part: FLOOR + 0.12, full: Ht - 0.035 };
    const HOLE = { halfW: 0.06, z: 0.215, halfH: 0.02 };
    const VENTS_X = [-0.2, -0.1, 0, 0.1, 0.2], VENT_Z = [0.05, 0.20];   // a slot four pixels tall
    const RAMP = { plastic: ['#203024', '#2c4231', '#3b5841', '#4e7155', '#678c6c'] };
    const CLAM = { shell: '#c9b083', light: '#e7d8b0', gap: '#8a6a48', side: '#9c7f57' };   // shellfishRig.js clam tones
    // soft-shell clams in plan: a staggered grid of shells, each an ellipse at its own turn in one flat tone (pale or
    // shell), 0.10 x 0.075 m so it is a patch of four pixels or more at every facing; the gap tone between
    const hash = (i, j) => { let n = (i * 73856093) ^ (j * 19349663); n = (n ^ (n >>> 13)) * 1274126177; return ((n ^ (n >>> 16)) >>> 0) / 4294967296; };
    function clamAt(x, y) {
      const sy = 0.085, sx = 0.11, j = Math.round(y / sy), off = (j & 1) ? sx / 2 : 0, i = Math.round((x - off) / sx);
      for (const [di, dj] of [[0, 0], [1, 0], [-1, 0], [0, 1], [0, -1]]) {
        const ii = i + di, jj = j + dj, cx = ii * sx + ((jj & 1) ? sx / 2 : 0), cy = jj * sy, a = hash(ii, jj) * Math.PI;
        const c = Math.cos(a), s = Math.sin(a), u = (x - cx) * c + (y - cy) * s, v = -(x - cx) * s + (y - cy) * c;
        if ((u / 0.05) ** 2 + (v / 0.0375) ** 2 <= 1) return hash(jj, ii) < 0.45 ? CLAM.light : CLAM.shell;
      }
      return CLAM.gap;
    }
    function scene(state) {
      const tub = { kind: 'tub', min: [-L / 2, -Wd / 2, 0], max: [L / 2, Wd / 2, Ht], wall: WALL, fillZ: FILLZ[state] };
      const lines = [];
      // a vent is one colour: the clams' side where the fill is over its middle, else the dark slot (half and half would be specks)
      const vent = () => (FILLZ[state] > (VENT_Z[0] + VENT_Z[1]) / 2 ? { c: CLAM.side } : { c: RAMP.plastic[0] });
      for (const sy of [-1, 1]) for (const x of VENTS_X)
        lines.push({ shape: tub, face: sy < 0 ? 'y-' : 'y+', pts: [[x, sy * Wd / 2, VENT_Z[0]], [x, sy * Wd / 2, VENT_Z[1]]], paint: vent });
      const tone = (h) => {
        const k = lit(h), P = h.P;
        if (h.face === 'fill') return state === 'empty' ? RAMP.plastic[2] : clamAt(P[0], P[1]);
        if (insideFace(h.face)) return RAMP.plastic[Math.max(0, k - 1)];
        if ((h.face === 'x-' || h.face === 'x+') && Math.abs(P[1]) <= HOLE.halfW && Math.abs(P[2] - HOLE.z) <= HOLE.halfH) return RAMP.plastic[0];
        return RAMP.plastic[k];
      };
      return { shapes: [tub], lines, tone, N: 96, ox: 48, oy: 66, minPatch: MIN_PATCH };
    }
    const GRIPS = { gripL: [L / 2, 0, HOLE.z], gripR: [-L / 2, 0, HOLE.z] };
    const WEIGHT = { emptyKg: 2, fullKg: 29, partFill: 0.5, holds: 'about 27 kg of soft-shell clams, a heaped bushel' };
    return { DIMS, GRIPS, WEIGHT, RAMP, FILLZ, render: (state, dir) => S.render(scene(state), ((dir % 8) + 8) % 8) };
  })();

  // ---- LOBSTER CRATE: the deck catch kit's crate (#1686, crate.js), verbatim but for the state names --------------------------
  const lobsterCrate = (() => {
    const L = 0.9, Wd = 0.6, Ht = 0.35;
    const DIMS = { length: L, width: Wd, height: Ht };
    const LID_GAPS_X = [-0.27, -0.09, 0.09, 0.27], LID_RIM = 0.06;   // four gaps across the lid, inside a rim board each side
    const SIDE_GAPS_Z = [0.12, 0.235], POST = 0.03;                   // two gaps along each long side; corner posts 3 cm
    const HANDLE = { halfW: 0.09, z: 0.25, halfH: 0.04 };             // a rope handle across each end board
    const FILL = { empty: null, half: 0.11, full: 0.30 };             // height of the catch's top over the floor
    const RAMP = {
      wood: ['#322d26', '#463f35', '#635947', '#7f735e', '#9a8e76'],   // weathered spruce (the deck catch kit's crate)
      rope: ['#6e5a3c', '#8f7a55', '#b39e74', '#cdbb93', '#e3d8b8'],   // hemp
    };
    // the live lobster's shell and claw (crustaceanRig2.js LIVE, its two lit steps): through the lid and through a side
    const CATCH = { top: { shell: '#717b3d', claw: '#78843f' }, side: { shell: '#5a6430', claw: '#616d32' } };
    const LAYOUT = {
      half: [[-0.25, -0.12, 0.4], [0.05, 0.13, 3.3], [0.27, -0.08, 1.9], [-0.08, -0.02, 5.6]],
      full: [[-0.3, -0.14, 0.2], [-0.27, 0.12, 2.8], [-0.02, -0.15, 3.6], [0.0, 0.1, 0.9], [0.27, -0.12, 2.2], [0.28, 0.13, 4.9],
        [-0.14, 0.0, 1.5], [0.15, 0.0, 4.4]],
    };
    function lobsterAt(layout, x, y) {
      for (const [cx, cy, yaw] of layout) {
        const c = Math.cos(yaw), s = Math.sin(yaw), u = (x - cx) * c + (y - cy) * s, v = -(x - cx) * s + (y - cy) * c;
        const inE = (u0, v0, a, b) => ((u - u0) / a) ** 2 + ((v - v0) / b) ** 2 <= 1;
        if (inE(0.13, 0.05, 0.06, 0.028) || inE(0.13, -0.05, 0.055, 0.024)) return 'claw';
        if (inE(0.02, 0, 0.08, 0.036) || inE(-0.12, 0, 0.07, 0.03)) return 'shell';
      }
      return null;
    }
    const AS = { empty: 'empty', part: 'half', full: 'full' };   // this kit's state names -> the crate's own
    function scene(fill) {
      const shapes = [], lines = [], z0 = 0;
      const box = { kind: 'box', min: [-L / 2, -Wd / 2, z0], max: [L / 2, Wd / 2, z0 + Ht], z0, fill };
      shapes.push(box);
      const gapPaint = (h) => {
        const k = S.planarStep(h.nw), gap = RAMP.wood[k === 4 ? 1 : Math.max(0, k - 2)];
        const lvl = FILL[box.fill]; if (lvl == null) return { c: gap };
        const zf = box.z0 + 0.02 + lvl, P = h.P, D = h.D, lay = LAYOUT[box.fill];
        if (P[2] <= zf + 0.005) {                                                    // a side gap below the catch's top
          const q = [P[0] + D[0] * 0.03, P[1] + D[1] * 0.03], part = lobsterAt(lay, q[0], q[1]);
          return part ? { c: CATCH.side[part], gap } : { c: gap };
        }
        const t = (zf - P[2]) / D[2], fx = P[0] + D[0] * t, fy = P[1] + D[1] * t;   // down through the gap to the catch
        if (Math.abs(fx) > L / 2 - 0.04 || Math.abs(fy) > Wd / 2 - 0.03) return { c: gap };
        const part = lobsterAt(lay, fx, fy);
        return part ? { c: CATCH[h.face === 'top' ? 'top' : 'side'][part], gap } : { c: gap };
      };
      for (const x of LID_GAPS_X) lines.push({ shape: box, face: 'top', pts: [[x, -Wd / 2 + LID_RIM, z0 + Ht], [x, Wd / 2 - LID_RIM, z0 + Ht]], paint: gapPaint });
      for (const sy of [-1, 1]) for (const z of SIDE_GAPS_Z)
        lines.push({ shape: box, face: sy < 0 ? 'y-' : 'y+', pts: [[-L / 2 + POST, sy * Wd / 2, z0 + z], [L / 2 - POST, sy * Wd / 2, z0 + z]], paint: gapPaint });
      const tone = (h) => {
        const k = S.planarStep(h.nw), P = h.P;
        if ((h.face === 'x-' || h.face === 'x+') && Math.abs(P[1]) <= HANDLE.halfW && Math.abs(P[2] - h.shape.z0 - HANDLE.z) <= HANDLE.halfH) return RAMP.rope[Math.min(4, k + 1)];
        return RAMP.wood[k];
      };
      return { shapes, lines, tone, N: 96, ox: 48, oy: 66 };
    }
    const GRIPS = { gripL: [L / 2, 0, HANDLE.z], gripR: [-L / 2, 0, HANDLE.z] };
    const WEIGHT = { emptyKg: 9, fullKg: 45, partFill: 0.5, holds: 'about 36 kg of live lobster' };
    return { DIMS, GRIPS, WEIGHT, RAMP, render: (state, dir) => S.render(scene(AS[state]), ((dir % 8) + 8) % 8) };
  })();

  root.CarryContainers = { KEYS: ['fishTray', 'clamTote', 'lobsterCrate'], STATES, PIECES: { fishTray, clamTote, lobsterCrate } };
})(typeof globalThis !== 'undefined' ? globalThis : this);
