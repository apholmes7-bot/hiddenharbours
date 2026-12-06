/* CARRY CONTAINERS: the three things the player lifts with both hands. Each stands on the ground or on a deck, empty, part
   full or full, in the eight set-piece facings, drawn by the kit's solid renderer (solid.js). Day only: nothing here carries a
   light, so there is no night picture.

   THE SAME PICTURE ON THE GROUND AND ON A DECK. Nothing under a container changes how it looks: no shadow is painted (no
   painted light) and its base is the same flat foot either way. So each state is ONE picture whose pivot is the ground
   under the middle of the container; on a deck that same pivot goes on the deck point. Both uses are recorded in data.

   EVERY FACING SHOWS ITS TOP AND ITS NEAR SIDE (look rule 4). Tones, one flat step of a five-step ramp each:
     the rim (faces up)                   step 4
     facing west / south-west (the key)   step 3
     facing south (the camera)            step 2, but on the four straight facings the near wall is step 1: one darker flat
                                          tone with nothing drawn on it (no rib, vent, board gap or handle), so the wall
                                          reads apart from the top
     facing east / south-east             step 1
   All three are open. Seen through the top: on the four straight facings the far inside wall is step 2, a step lighter than
   the near wall, and the empty floor step 3, so the rim, the inside and the contents read together as the top; on the
   diagonal facings an inside wall is one step darker than the same facing outside. On the straight facings the near wall's
   top row is the near rim (step 4): the top face shows on all four sides.

   CONTENTS ARE DRAWN SHAPES. The fish in the tray and the lobsters in the crate are flat shapes drawn to the picture
   (solid.js fillArt), placed whole inside the opening where the ray meets the contents' top: the true view would squash a
   fish or a lobster to a stripe one or two pixels deep. Four or five whole fish in the full tray (heads and tails, a dark back
   and a pale belly each, on ice), two or three on ice in the part tray; the lobsters a dark red mass with a few bold shapes
   (a back, the claws) on it. The clams stay in plan (they are larger than a pixel either way).

   THE PIECES (real working sizes, metres: length along x, width along y, height):
     FISH TRAY      0.80 x 0.50 x 0.20  moulded plastic stacking fish box, faded blue, a hand hole in each end, a rib round
                                       the sides. Fill: whole groundfish (cod and haddock) laid on their sides, ice between.
     CLAM TOTE      0.56 x 0.38 x 0.28  vented plastic harvest tote, green, inside about 0.51 x 0.33 x 0.26 = 44 litres (a
                                       heaped bushel), a hand hole in each end, five vent slots on each long side. Fill:
                                       soft-shell clams, seen over the rim and through the vents (a vent shows clams
                                       when the fill is over its middle).
     LOBSTER CRATE  0.90 x 0.60 x 0.35  the slatted wooden lobster crate with rope handles, weathered spruce, open at the top
                                       (no lid): live lobster seen from above over the rim. The same size and wood as the
                                       deck catch kit's crate (#1686), redrawn here, so the pictures now differ from it.

   THE GRIPS. Two per container, in metres from the pivot (+x along the length, +y the show face, +z up): the middle of each
   end's hand hole or rope handle. gripL and gripR are the carrier's left and right hand when they stand at the +y long
   side and face the container (toward -y): left hand at +x, right hand at -x.

   FACINGS. Rig dir d turns the container d x 45 degrees counterclockwise (SetPieceDef.ToWorld), so dir 4 shows the long side
   (local +y, the show face) to the camera.

   Exposes globalThis.CarryContainers = { KEYS, STATES, SHAPES, PIECES: { fishTray, clamTote, lobsterCrate } } where each piece
   is { DIMS, GRIPS, WEIGHT, RAMP, render(state, dir) -> { w, h, px, py, rgba, native, stats } }. */
(function (root) {
  'use strict';
  const S = root.DeckSolid;
  const STATES = ['empty', 'part', 'full'];
  const insideFace = (f) => f.startsWith('in-');
  const MIN_PATCH = 4;                                              // no patch of one colour under 4 px, in every container
  const ROW_Z = 1 / (S.PPM * S.COS);                                // one pixel row of a wall, in metres of height

  // one flat step for a face: outside walls and the rim by their normal, the straight facings' near wall one step darker;
  // inside walls (seen through the top) a step darker than outside on the diagonals, as the outside on the straight facings
  function stepOf(h, dir, top) {
    const k = S.planarStep(h.nw), straight = dir % 2 === 0;
    if (insideFace(h.face)) return straight ? k : Math.max(0, k - 1);
    if (straight && k === 2) return h.P[2] > top - ROW_Z ? 4 : 1;   // the near wall, its top row the near rim
    return k;
  }
  // the near wall of a straight facing: one flat tone, so no rib, vent, board gap, hand hole or handle is drawn on it
  const nearWall = (h, dir, top) => dir % 2 === 0 && !insideFace(h.face) && stepOf(h, dir, top) === 1;

  /* SHAPES drawn to the picture: rows of letters, head (or claws) to the right; '.' leaves the contents' own tone. Every
     letter run is a patch of four pixels or more. Fish: B the back, L the belly. Lobster: B the back, C the claws. */
  const SHAPES = {
    fishLarge: ['B...BBBBB...', 'BB.BBBBBBBB.', '.BBBBBBBBBBB', 'BB.LLLLLLLL.', 'B...LLLLL...'],
    fishSmall: ['B..BBBBB..', '.BBBBBBBBB', '.BLLLLLLL.', 'B..LLLL...'],
    fishTiny: ['B.BBBBB.', '.BBBBBBB', 'B.LLLLL.'],
    lobsterLarge: ['........CC.', '.......CCCC', 'B..BBBB....', 'BBBBBBBB...', 'B..BBBB....', '.......CCCC', '........CC.'],
    lobsterSmall: ['......CC', 'B.BBB.CC', 'BBBBBB..', 'B.BBB.CC', '......CC'],
    lobsterTiny: ['B.BBB.CC', 'BBBBBB.C', 'B.BBB.CC'],
  };
  // a shape's pixels, mirrored (head to the left) and turned a quarter (rot 1: head up, rot 3: head down)
  function cells(rows, flip, rot) {
    let px = [], w = rows[0].length, h = rows.length;
    rows.forEach((r, y) => [...r].forEach((ch, x) => { if (ch !== '.') px.push([flip ? w - 1 - x : x, y, ch]); }));
    if (rot === 1) { px = px.map(([x, y, ch]) => [y, w - 1 - x, ch]); [w, h] = [h, w]; }
    if (rot === 3) { px = px.map(([x, y, ch]) => [h - 1 - y, x, ch]); [w, h] = [h, w]; }
    return { w, h, px };
  }
  /* place whole shapes inside the opening: each in turn, as the first of its shapes and turns that fits, at the first spot,
     scanning rows from the top (left to right and right to left by turns, the other way round on a mirrored facing), where
     every pixel of it lies on the contents and on no shape placed before it, and beside no pixel of another shape in the
     same colour (apart: 'colour', so two shapes never run into one patch) or in any colour (apart: 'any', the contents' own
     tone showing round each). Returns the pixels, and the count of shapes placed in .placed */
  function placeShapes(box, list, mirror, apart) {
    const used = new Map(), K = (u, v) => v * 4096 + u;
    const clash = (u, v, c) => {
      for (let b = -1; b <= 1; b++) for (let a = -1; a <= 1; a++) { const o = used.get(K(u + a, v + b)); if (o && (apart === 'any' || o === c)) return true; }
      return false;
    };
    // every spot where each shape lies whole on the contents, in the order it is tried
    const spots = list.map((it, idx) => {
      const back = mirror !== (idx % 2 === 1), out = [];
      for (const shape of it.shapes) for (const rot of it.rots || [0]) {
        const sh = cells(SHAPES[shape], it.flip, rot);
        for (let y = box.y0; y + sh.h - 1 <= box.y1; y++) for (let n = 0; n <= box.w - sh.w; n++) {
          const x = back ? box.x1 - sh.w + 1 - n : box.x0 + n;
          if (sh.px.every(([u, v]) => box.isFill(x + u, y + v))) out.push(sh.px.map(([u, v, ch]) => [x + u, y + v, it.tones[ch]]));
        }
      }
      return out;
    });
    const fits = (px) => px.every(([u, v, c]) => !used.has(K(u, v)) && !clash(u, v, c));
    const put = (px, on) => { for (const [u, v, c] of px) if (on) used.set(K(u, v), c); else used.delete(K(u, v)); };
    // the most shapes that fit, in the list's order (a shape that cannot fit is left out): a short depth-first search, the
    // first spots first, so the result is the same every bake
    let best = [], tries = 0;
    const walk = (i, chosen) => {
      if (chosen.length > best.length) best = chosen.slice();
      if (i >= list.length || chosen.length + (list.length - i) <= best.length || best.length === list.length || tries > 4000) return;
      for (const px of spots[i]) {
        if (!fits(px)) continue;
        tries++; put(px, true); chosen.push(px); walk(i + 1, chosen); chosen.pop(); put(px, false);
        if (best.length === list.length || tries > 4000) return;
      }
      walk(i + 1, chosen);
    };
    walk(0, []);
    const out = best.flat().map(([u, v, c]) => ({ u, v, c }));
    out.placed = best.length;
    return out;
  }

  // ---- FISH TRAY -----------------------------------------------------------------------------------------------------------
  const fishTray = (() => {
    const L = 0.80, Wd = 0.50, Ht = 0.20, WALL = 0.03, FLOOR = 0.02;
    const DIMS = { length: L, width: Wd, height: Ht, wall: WALL, floor: FLOOR };
    const FILLZ = { empty: FLOOR, part: FLOOR + 0.07, full: Ht - 0.035 };
    const HOLE = { halfW: 0.07, z: 0.15, halfH: 0.025 };           // the hand hole in each end
    const RIB_Z = 0.08;                                             // the moulded rib round the long sides
    const RAMP = { plastic: ['#1f3345', '#2b4861', '#3a5f7d', '#4d7898', '#6992b0'] };
    // cod and haddock: a dark back and a pale belly each, on ice a step darker than the bellies so the fish stand out
    const FISH = { cod: { B: '#5d5c40', L: '#d2caa6' }, haddock: { B: '#454c50', L: '#c9cfcd' } };
    const ICE = '#93a9ad';
    /* the fish in the order they are laid, each the first of its shapes that still fits whole, by the opening's shape: the
       long side (dir 0, 4) is wide and shallow, the end (dir 2, 6) narrow and deep, a diagonal a diamond. Full: four to six
       fish; part: two or three */
    const LG = ['fishLarge', 'fishSmall', 'fishTiny'], SM = ['fishSmall', 'fishTiny'], S1 = ['fishSmall'];
    const KINDS = [['cod', false], ['haddock', true], ['haddock', true], ['cod', false], ['cod', true], ['haddock', false]];
    const LAY = {
      long: { part: [LG, SM, SM], full: [LG, LG, SM, SM, SM, SM] },
      end: { part: [S1, S1], full: [S1, S1, S1, SM] },
      diag: { part: [SM, SM], full: [SM, SM, SM, SM, SM] },
    };
    function scene(state, dir) {
      const tub = { kind: 'tub', min: [-L / 2, -Wd / 2, 0], max: [L / 2, Wd / 2, Ht], wall: WALL, fillZ: FILLZ[state] };
      const lines = [];
      const rib = (h) => (nearWall(h, dir, Ht) ? null : { c: RAMP.plastic[Math.max(0, stepOf(h, dir, Ht) - 1)] });
      for (const sy of [-1, 1]) lines.push({ shape: tub, face: sy < 0 ? 'y-' : 'y+', pts: [[-L / 2 + 0.03, sy * Wd / 2, RIB_Z], [L / 2 - 0.03, sy * Wd / 2, RIB_Z]], paint: rib });
      const tone = (h) => {
        const k = stepOf(h, dir, Ht), P = h.P;
        if (h.face === 'fill') return state === 'empty' ? RAMP.plastic[3] : ICE;
        if (insideFace(h.face)) return RAMP.plastic[k];
        if ((h.face === 'x-' || h.face === 'x+') && k !== 4 && !nearWall(h, dir, Ht) && Math.abs(P[1]) <= HOLE.halfW && Math.abs(P[2] - HOLE.z) <= HOLE.halfH) return RAMP.plastic[0];
        return RAMP.plastic[k];
      };
      // the fish lie across the picture at every facing (a fish on its side reads best in profile), apart by colour
      const lay = LAY[dir % 2 ? 'diag' : dir % 4 ? 'end' : 'long'][state];
      const fillArt = state === 'empty' ? null : (box) => placeShapes(box, lay.map((shapes, i) =>
        ({ shapes, flip: dir >= 4 ? !KINDS[i][1] : KINDS[i][1], tones: FISH[KINDS[i][0]] })), dir >= 4, 'colour');
      return { shapes: [tub], lines, tone, fillArt, N: 96, ox: 48, oy: 66, minPatch: MIN_PATCH };
    }
    const GRIPS = { gripL: [L / 2, 0, HOLE.z], gripR: [-L / 2, 0, HOLE.z] };
    const WEIGHT = { emptyKg: 3.5, fullKg: 25, partFill: 0.5, holds: 'about 21.5 kg of whole groundfish and ice' };
    return { DIMS, GRIPS, WEIGHT, RAMP, FILLZ, render: (state, dir) => { const d = ((dir % 8) + 8) % 8; return S.render(scene(state, d), d); } };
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
    function scene(state, dir) {
      const tub = { kind: 'tub', min: [-L / 2, -Wd / 2, 0], max: [L / 2, Wd / 2, Ht], wall: WALL, fillZ: FILLZ[state] };
      const lines = [];
      // a vent is one colour: the clams' side where the fill is over its middle, else the dark slot (half and half would be specks)
      const vent = (h) => (nearWall(h, dir, Ht) ? null : FILLZ[state] > (VENT_Z[0] + VENT_Z[1]) / 2 ? { c: CLAM.side } : { c: RAMP.plastic[0] });
      for (const sy of [-1, 1]) for (const x of VENTS_X)
        lines.push({ shape: tub, face: sy < 0 ? 'y-' : 'y+', pts: [[x, sy * Wd / 2, VENT_Z[0]], [x, sy * Wd / 2, VENT_Z[1]]], paint: vent });
      const tone = (h) => {
        const k = stepOf(h, dir, Ht), P = h.P;
        if (h.face === 'fill') return state === 'empty' ? RAMP.plastic[3] : clamAt(P[0], P[1]);
        if (insideFace(h.face)) return RAMP.plastic[k];
        if ((h.face === 'x-' || h.face === 'x+') && k !== 4 && !nearWall(h, dir, Ht) && Math.abs(P[1]) <= HOLE.halfW && Math.abs(P[2] - HOLE.z) <= HOLE.halfH) return RAMP.plastic[0];
        return RAMP.plastic[k];
      };
      return { shapes: [tub], lines, tone, N: 96, ox: 48, oy: 66, minPatch: MIN_PATCH };
    }
    const GRIPS = { gripL: [L / 2, 0, HOLE.z], gripR: [-L / 2, 0, HOLE.z] };
    const WEIGHT = { emptyKg: 2, fullKg: 29, partFill: 0.5, holds: 'about 27 kg of soft-shell clams, a heaped bushel' };
    return { DIMS, GRIPS, WEIGHT, RAMP, FILLZ, render: (state, dir) => { const d = ((dir % 8) + 8) % 8; return S.render(scene(state, d), d); } };
  })();

  // ---- LOBSTER CRATE: open at the top, the live lobster a dark red mass seen from above ----------------------------------------
  const lobsterCrate = (() => {
    const L = 0.9, Wd = 0.6, Ht = 0.35, WALL = 0.045, FLOOR = 0.02;   // spruce boards and corner posts, 4.5 cm with the rim
    const DIMS = { length: L, width: Wd, height: Ht, wall: WALL, floor: FLOOR };
    const SIDE_GAPS_Z = [0.12, 0.235], POST = 0.03;                   // two gaps along each long side between three boards
    const HANDLE = { halfW: 0.09, z: 0.25, halfH: 0.04 };             // a rope handle across each end board
    const FILLZ = { empty: FLOOR, part: FLOOR + 0.11, full: FLOOR + 0.30 };   // the top of the catch
    const RAMP = {
      wood: ['#322d26', '#463f35', '#635947', '#7f735e', '#9a8e76'],   // weathered spruce
      rope: ['#6e5a3c', '#8f7a55', '#b39e74', '#cdbb93', '#e3d8b8'],   // hemp
    };
    // live lobster seen from above: the dark red mass, and on it a few bold shapes, a back and its claws
    const LOBSTER = { mass: '#4a1e19', B: '#7e3424', C: '#a64a2c' };
    const BIG = ['lobsterLarge', 'lobsterSmall'], SMALL = ['lobsterSmall', 'lobsterTiny'];
    const LAY = {
      part: [[SMALL, false], [SMALL, true]],
      full: [[BIG, false], [BIG, true], [SMALL, false]],
    };
    function scene(state, dir) {
      const tub = { kind: 'tub', min: [-L / 2, -Wd / 2, 0], max: [L / 2, Wd / 2, Ht], wall: WALL, fillZ: FILLZ[state] };
      const lines = [];
      // the gaps between the side boards: one darker step than the wall they cut, never a view of the catch
      const gap = (h) => (nearWall(h, dir, Ht) ? null : { c: RAMP.wood[Math.max(0, stepOf(h, dir, Ht) - 1)] });
      for (const sy of [-1, 1]) for (const z of SIDE_GAPS_Z)
        lines.push({ shape: tub, face: sy < 0 ? 'y-' : 'y+', pts: [[-L / 2 + POST, sy * Wd / 2, z], [L / 2 - POST, sy * Wd / 2, z]], paint: gap });
      const tone = (h) => {
        const k = stepOf(h, dir, Ht), P = h.P;
        if (h.face === 'fill') return state === 'empty' ? RAMP.wood[3] : LOBSTER.mass;
        if (insideFace(h.face)) return RAMP.wood[k];
        if ((h.face === 'x-' || h.face === 'x+') && k !== 4 && !nearWall(h, dir, Ht) && Math.abs(P[1]) <= HANDLE.halfW && Math.abs(P[2] - HANDLE.z) <= HANDLE.halfH) return RAMP.rope[Math.min(4, k + 1)];
        return RAMP.wood[k];
      };
      const rots = (flip) => (dir % 4 === 2 ? (flip ? [3, 0] : [1, 0]) : [0, flip ? 3 : 1]);
      const fillArt = state === 'empty' ? null : (box) => placeShapes(box, LAY[state].map(([shapes, flip]) =>
        ({ shapes, flip: dir >= 4 ? !flip : flip, rots: rots(flip), tones: LOBSTER })), dir >= 4, 'any');
      return { shapes: [tub], lines, tone, fillArt, N: 96, ox: 48, oy: 66, minPatch: MIN_PATCH };
    }
    const GRIPS = { gripL: [L / 2, 0, HANDLE.z], gripR: [-L / 2, 0, HANDLE.z] };
    const WEIGHT = { emptyKg: 9, fullKg: 45, partFill: 0.5, holds: 'about 36 kg of live lobster' };
    return { DIMS, GRIPS, WEIGHT, RAMP, FILLZ, render: (state, dir) => { const d = ((dir % 8) + 8) % 8; return S.render(scene(state, d), d); } };
  })();

  root.CarryContainers = { KEYS: ['fishTray', 'clamTote', 'lobsterCrate'], STATES, SHAPES, PIECES: { fishTray, clamTote, lobsterCrate } };
})(typeof globalThis !== 'undefined' ? globalThis : this);
