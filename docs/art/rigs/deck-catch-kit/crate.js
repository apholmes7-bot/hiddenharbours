/* LOBSTER CRATE: the slatted wooden crate a lobster boat lands her catch in, 0.9 x 0.6 x 0.35 m, with a slatted lid and rope
   handles on the end boards. Day only: it carries no light, so it has no night picture.

   EVERY FACING SHOWS ITS TOP AND ITS NEAR SIDE (look rule 4). The crate is one solid box drawn by DeckSolid
   (deckSolid.js), so the straight-on facings show the lid as the lightest face above the near side or end, and the
   diagonal facings show the lid above two sides, every edge in even 2:1 steps. Tones, one flat step of the wood ramp each:
     the lid (faces up)                 step 4
     facing west / south-west (the key) step 3
     facing south (the camera)          step 2
     facing east / south-east           step 1
   The wood is a weathered grey-brown one step darker than the first draft, so it stands apart from the dory's scrubbed
   pine deck (#937d60): the near sides are clearly darker than the plank and the lid is greyer.

   THE SLATS are one-pixel gap lines, not geometry: four across the lid (inside a rim board along each long edge) and two
   along each long side (three boards); the end boards are solid with a rope handle. Through a gap you see the inside: the
   gap takes a darker step of the wood, or the lobsters where the ray inside meets the catch.

   THE FILL. Empty, half (a layer on the floor: seen through the lower side gap and deep through the lid) and full (packed
   to just under the lid: seen through every gap); the lobsters are the live olive ones (crustaceanRig2.js LIVE), laid out
   in the crate's plan at fixed places. The stack is two full crates, the upper one on the lower one's lid.

   FACINGS. The eight set-piece facings, rig dir d turning the crate d x 45 degrees counterclockwise (SetPieceDef.ToWorld), so
   dir 4 shows the long side (local +y, the show face) to the camera.

   Exposes globalThis.LobsterCrate = { DIMS, STATES, RAMP, render(state, dir) -> { w, h, px, py, rgba, native, stats } }. */
(function (root) {
  'use strict';
  const S = root.DeckSolid;
  const L = 0.9, Wd = 0.6, Ht = 0.35;
  const DIMS = { length: L, width: Wd, height: Ht, stackHeight: 2 * Ht };
  const LID_GAPS_X = [-0.27, -0.09, 0.09, 0.27], LID_RIM = 0.06;   // four gaps across the lid, inside a rim board each side
  const SIDE_GAPS_Z = [0.12, 0.235], POST = 0.03;                   // two gaps along each long side; corner posts 3 cm
  const HANDLE = { halfW: 0.09, z: 0.25, halfH: 0.04 };             // a rope handle across each end board
  const FILL = { empty: null, half: 0.11, full: 0.30 };             // height of the catch's top over the floor

  const RAMP = {
    wood: ['#322d26', '#463f35', '#635947', '#7f735e', '#9a8e76'],   // weathered spruce, one step darker than the first draft
    rope: ['#6e5a3c', '#8f7a55', '#b39e74', '#cdbb93', '#e3d8b8'],   // hemp (the buoy rig's rope tones)
  };
  // the live lobster's shell and claw (crustaceanRig2.js LIVE, its two lit steps): through the lid and through a side
  const CATCH = { top: { shell: '#717b3d', claw: '#78843f' }, side: { shell: '#5a6430', claw: '#616d32' } };

  // the catch in plan: [x, y, heading] per lobster, the top layer of each fill (seen through the gaps)
  const LAYOUT = {
    half: [[-0.25, -0.12, 0.4], [0.05, 0.13, 3.3], [0.27, -0.08, 1.9], [-0.08, -0.02, 5.6]],
    full: [[-0.3, -0.14, 0.2], [-0.27, 0.12, 2.8], [-0.02, -0.15, 3.6], [0.0, 0.1, 0.9], [0.27, -0.12, 2.2], [0.28, 0.13, 4.9],
      [-0.14, 0.0, 1.5], [0.15, 0.0, 4.4]],
  };
  // which part of a lobster (if any) covers plan point (x, y): body, tail and two claws as ellipses
  function lobsterAt(layout, x, y) {
    for (const [cx, cy, yaw] of layout) {
      const c = Math.cos(yaw), s = Math.sin(yaw), u = (x - cx) * c + (y - cy) * s, v = -(x - cx) * s + (y - cy) * c;
      const inE = (u0, v0, a, b) => ((u - u0) / a) ** 2 + ((v - v0) / b) ** 2 <= 1;
      if (inE(0.13, 0.05, 0.06, 0.028) || inE(0.13, -0.05, 0.055, 0.024)) return 'claw';
      if (inE(0.02, 0, 0.08, 0.036) || inE(-0.12, 0, 0.07, 0.03)) return 'shell';
    }
    return null;
  }

  const STATES = ['empty', 'half', 'full', 'stack'];
  function scene(state) {
    const levels = state === 'stack' ? [['full', 0], ['full', Ht]] : [[state, 0]];
    const shapes = [], lines = [];
    for (const [fill, z0] of levels) {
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
      if (levels.length > 1 && z0 === 0) {                     // the stack: the seam under the upper crate, all the way round
        const zs = Ht - 0.015, seam = (h) => ({ c: RAMP.wood[Math.max(0, S.planarStep(h.nw) - 2)] });
        for (const sy of [-1, 1]) lines.push({ shape: box, face: sy < 0 ? 'y-' : 'y+', pts: [[-L / 2, sy * Wd / 2, zs], [L / 2, sy * Wd / 2, zs]], paint: seam });
        for (const sx of [-1, 1]) lines.push({ shape: box, face: sx < 0 ? 'x-' : 'x+', pts: [[sx * L / 2, -Wd / 2, zs], [sx * L / 2, Wd / 2, zs]], paint: seam });
      }
    }
    const tone = (h) => {
      const k = S.planarStep(h.nw), P = h.P;
      if ((h.face === 'x-' || h.face === 'x+') && Math.abs(P[1]) <= HANDLE.halfW && Math.abs(P[2] - h.shape.z0 - HANDLE.z) <= HANDLE.halfH) return RAMP.rope[Math.min(4, k + 1)];
      return RAMP.wood[k];
    };
    return { shapes, lines, tone, N: 96, ox: 48, oy: 66 };
  }
  function render(state, dir) {
    if (STATES.indexOf(state) < 0) throw new Error('no crate state ' + state);
    return S.render(scene(state), ((dir % 8) + 8) % 8);
  }
  root.LobsterCrate = { DIMS, STATES, RAMP, render };
})(typeof globalThis !== 'undefined' ? globalThis : this);
