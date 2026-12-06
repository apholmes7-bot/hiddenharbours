/* PALLET LOADS: the standard 48 x 40 inch wooden pallet main's data calls pallet.gma, bare and with three loads a pallet fork
   carries (shrink-wrapped grocery cartons; propane cylinders in a steel cage; stacked fish totes), each full and half
   loaded, in eight facings, drawn by the kit's solid renderer (solid.js). Day only: nothing here carries a light.

   THE PALLET IS MAIN'S. Every number is pallet.gma's (Data/Vehicles/Pallets/PalletGma.asset) and carrier.pallet_gma's; the
   checks read those assets and fail if they move:
     depth (along the stringers, the way the forks go in)  1.219 m     pocket floor (top of the bottom boards)  0.016 m
     width (the entry face)                                1.016 m     pocket roof (underside of the deck)       0.105 m
     deck surface                                          0.140 m     two-way: forks enter from the two ends only
     tare                                                  20 kg       capacity 1000 kg and 1486 litres (carrier.pallet_gma)
   Built as a GMA stringer pallet: three 38 mm stringers the full depth (so each end has two pockets 451 mm wide and 89 mm
   high), five bottom boards 16 mm thick, a top deck of seven boards 35 mm thick (two 140 mm lead boards, five of 89 mm, the
   gaps between them drawn as one-pixel lines). Main records the pallet as two-way and has no notch data, so the stringers'
   side notches are not drawn: a notch the forks may not use would only mislead.

   THE FORK POCKETS ARE LEFT CLEAR. Every load stands on the deck inside the pallet's footprint and nothing hangs below the
   deck, so each end's two pockets show as two dark openings in every facing that sees an end (all but the two side-on
   facings, rig dir 2 and 6, where the ends are edge-on and only the solid side stringer shows), with the middle stringer
   between them at least a pixel wide (a stringer's side in the first 5 cm of the mouth keeps its wood tone). Inside a pocket, under the
   deck, the wood takes one tone darker than its ramp's darkest step (#2e251c) so the opening reads at every facing; it is
   the inside's own tone, not a shadow.

   AXES AND FACINGS. Piece metres: +x across the pallet (its width), +y along the stringers (its heading, the fork entry
   axis), +z up, from the pivot: the ground under the pallet's middle. Rig dir d turns the pallet d x 45 degrees
   counterclockwise (SetPieceDef.ToWorld), so rig dir 0 heads north and a pallet at heading h degrees (Pallet.HeadingDegrees,
   counterclockwise) shows the picture of rig dir round(h / 45) mod 8.

   TONES. One flat step of a five-step ramp each: faces up step 4; facing west / south-west (the key) step 3; facing south
   (the camera) step 2; facing east / south-east step 1 (solid.js planarStep). Lines are one step darker than their face.

   THE LOADS (each stands on the deck, inside the footprint; real sizes, metres):
     GROCERIES  cartons 0.30 x 0.40 x 0.22, nine to a layer (three across, three along: a block 0.90 x 1.20); full four layers
                (36 cartons, 0.88 m high), half two layers (18). Kraft and white printed cartons; the sides are under stretch
                film (the carton tones mixed toward the film's milky grey-blue; where the film is wound twice, round
                the base and the top, a band mixed further), the top is bare. No shine is painted. Each carton holds about 11.9 kg at main's grocery figures (1 kg and 2.22 litres a unit,
                packaging included), so a carton is 26.4 litres of goods.
     PROPANE    20 lb cylinders (the island's delivery size: islandgood.propane, "20 lb cylinder, about 17 kg full"), 0.305 m
                across and 0.46 m tall, ten to a tier in staggered rows of 3, 2, 3, 2; full two tiers (20 cylinders, the upper
                tier standing on the lower one's collars), half one tier (10). Each top reads as a white disc round
                one flat darker valve guard (the collar, top and side one tone). The cage: 50 mm square steel tube, a post at
                each corner and the middle of each long side, four rails round, 0.92 m above the deck, about 35 kg.
     FISH TOTES the stack-nest fish tote (the carry kit's fish tray, open as #1724: 0.80 x 0.50 x 0.20 m, 3.5 kg empty, 25 kg
                full), two to a layer (a block 0.80 x 1.00), stacked full on their rims; full six layers (12 totes, 1.20 m),
                half three (6). The top layer is open: herring on ice (bait, islandgood.bait), each fish one flat silver
                shape on one flat ice tone. Mostly blue, a few orange.

   Exposes globalThis.PalletLoads = { PALLET, KEYS, PIECES: { bare, groceries, propane, fishTotes } }, each piece
   { STATES, RAMPS, LOAD, render(state, dir) -> { w, h, px, py, rgba, native, stats, hitAt } }. */
(function (root) {
  'use strict';
  const S = root.PalletSolid;
  const r4 = (v) => Math.round(v * 10000) / 10000;
  const lit = (h) => S.planarStep(h.nw);
  const hash = (i, j, k) => {
    let n = Math.imul(i | 0, 0x27d4eb2d) ^ Math.imul(j | 0, 0x165667b1) ^ Math.imul(k | 0, 0x7feb352d);
    n ^= n >>> 15; n = Math.imul(n, 0x85ebca77); n ^= n >>> 13; n = Math.imul(n, 0xc2b2ae3d); n ^= n >>> 16;
    return (n >>> 0) / 4294967296;
  };
  const hex = (c) => '#' + c.map((v) => Math.round(v).toString(16).padStart(2, '0')).join('');
  const rgb = (h) => [parseInt(h.slice(1, 3), 16), parseInt(h.slice(3, 5), 16), parseInt(h.slice(5, 7), 16)];
  const mix = (a, b, t) => hex(rgb(a).map((v, i) => v + (rgb(b)[i] - v) * t));

  // ---- THE PALLET (pallet.gma) -------------------------------------------------------------------------------------------
  const PALLET = { id: 'pallet.gma', carrier: 'carrier.pallet_gma', depth: 1.219, width: 1.016, pocketBottom: 0.016, pocketTop: 0.105, deck: 0.14,
    fourWay: false, tareKg: 20, capacityKg: 1000, capacityLitres: 1486, stringer: 0.038, deckBoard: 0.035 };
  const HX = PALLET.width / 2, HY = PALLET.depth / 2, SW = PALLET.stringer;
  PALLET.pocketWidth = r4((PALLET.width - 3 * SW) / 2);                                  // 0.451
  PALLET.pocketCentresX = [r4(-(SW / 2 + PALLET.pocketWidth / 2)), r4(SW / 2 + PALLET.pocketWidth / 2)];
  const WOOD = ['#4a3b2b', '#6d5841', '#8e7656', '#ac936b', '#c6ad83'];                  // new pine, a little weathered
  const POCKET = '#2e251c';                                                               // the inside of a pocket, under the deck
  // the top deck's seven boards: two 140 mm lead boards and five of 89 mm, gaps equal
  const BOARDS = (() => {
    const w = [0.14, 0.089, 0.089, 0.089, 0.089, 0.089, 0.14], gap = (PALLET.depth - w.reduce((a, b) => a + b, 0)) / 6, gaps = [];
    let y = -HY; for (let i = 0; i < 6; i++) { y += w[i]; gaps.push(r4(y + gap / 2)); y += gap; }
    return { widths: w, gap: r4(gap), gapCentres: gaps };
  })();
  function palletShapes() {
    const sh = [], z0 = PALLET.pocketBottom, z1 = PALLET.pocketTop;
    for (const [ya, yb] of [[-HY, -HY + 0.14], [-0.3145, -0.2255], [-0.0445, 0.0445], [0.2255, 0.3145], [HY - 0.14, HY]])
      sh.push({ kind: 'box', part: 'pallet', min: [-HX, ya, 0], max: [HX, yb, z0] });       // bottom boards
    for (const xc of [-HX + SW / 2, 0, HX - SW / 2]) sh.push({ kind: 'box', part: 'pallet', min: [xc - SW / 2, -HY, z0], max: [xc + SW / 2, HY, z1] });
    const deck = { kind: 'box', part: 'pallet', deck: true, min: [-HX, -HY, z1], max: [HX, HY, PALLET.deck] };
    sh.push(deck);
    return { shapes: sh, deck };
  }
  // under the deck is the inside of a pocket, except a stringer's side in the first 5 cm of the mouth: that is open to the day,
  // and at a diagonal it is what keeps the middle stringer a pixel wide between the two openings
  const MOUTH = 0.05;
  const inside = (h) => { const P = h.P; return Math.abs(P[0]) < HX - 1e-4 && Math.abs(P[1]) < HY - 1e-4 && P[2] < PALLET.pocketTop - 1e-4
    && !((h.face === 'x-' || h.face === 'x+') && Math.abs(P[1]) > HY - MOUTH); };
  function palletTone(h) { return inside(h) ? POCKET : WOOD[lit(h)]; }
  function palletLines(deck) {
    // the six deck gaps, one-pixel lines across the deck; a load standing on the deck hides them where it covers it (a line
    // pixel is only painted where the ray meets the deck's top there)
    const gapPaint = () => ({ c: WOOD[1] });
    return BOARDS.gapCentres.map((y) => ({ shape: deck, face: 'top', pts: [[-HX, y, PALLET.deck], [HX, y, PALLET.deck]], paint: gapPaint }));
  }
  const pocketMouths = () => {
    const out = [];
    for (const [end, y] of [['front', HY], ['back', -HY]]) for (const [side, x] of [['L', PALLET.pocketCentresX[0]], ['R', PALLET.pocketCentresX[1]]])
      out.push({ name: 'pocket' + end[0].toUpperCase() + end.slice(1) + side, end, centre: [x, y, r4((PALLET.pocketBottom + PALLET.pocketTop) / 2)],
        halfWidth: r4(PALLET.pocketWidth / 2), z: [PALLET.pocketBottom, PALLET.pocketTop], normal: [0, Math.sign(y), 0] });
    return out;
  };
  const scene = (shapes, lines, tone) => ({ shapes, lines, tone, N: 128, ox: 64, oy: 100 });
  const partOf = (h) => h.shape.part;

  // ---- BARE ----------------------------------------------------------------------------------------------------------------
  const bare = (() => {
    const STATES = ['bare'];
    const LOAD = { bare: { what: 'nothing: the bare pallet', count: 0, block: null, heightAboveDeck: 0, goodsKg: 0, extraKg: 0, extraNote: null, goods: [], masses: [] } };
    function render(state, dir) {
      const { shapes, deck } = palletShapes();
      return S.render(scene(shapes, palletLines(deck), palletTone), dir);
    }
    return { STATES, RAMPS: { wood: WOOD }, LOAD, render };
  })();

  // ---- GROCERIES -----------------------------------------------------------------------------------------------------------
  const groceries = (() => {
    const STATES = ['full', 'half'], LAYERS = { full: 4, half: 2 };
    const C = { x: 0.30, y: 0.40, z: 0.22 }, NX = 3, NY = 3, BX = NX * C.x / 2, BY = NY * C.y / 2;
    const LITRES = r4(C.x * C.y * C.z * 1000);                       // 26.4 litres a carton
    const KG_PER_UNIT = 1, LITRES_PER_UNIT = 40 / 18;                 // islandgood.groceries: 18 kg and 40 litres a day
    const CARTON_KG = r4(LITRES / LITRES_PER_UNIT * KG_PER_UNIT);     // 11.88
    const FILM = '#dfe7ea', BAND = 0.08;                            // the film is wound twice round the base and the top
    const KRAFT = ['#5a432c', '#7a5c3d', '#96744f', '#b08d63', '#c8a77a'];
    const WHITE = ['#6f7172', '#919496', '#b2b5b6', '#ced1d1', '#e4e6e5'];
    const WRAP = { kraft: KRAFT.map((c) => mix(c, FILM, 0.35)), white: WHITE.map((c) => mix(c, FILM, 0.35)) };
    const WRAP2 = { kraft: KRAFT.map((c) => mix(c, FILM, 0.55)), white: WHITE.map((c) => mix(c, FILM, 0.55)) };
    const fam = (i, j, k) => (hash(i + 11, j + 5, k + 3) < 0.3 ? 'white' : 'kraft');
    const cellOf = (P) => [Math.min(NX - 1, Math.max(0, Math.floor((P[0] + BX) / C.x))), Math.min(NY - 1, Math.max(0, Math.floor((P[1] + BY) / C.y))),
      Math.max(0, Math.floor((P[2] - PALLET.deck) / C.z - 1e-6))];
    const LOAD = {};
    for (const st of STATES) {
      const n = LAYERS[st], count = NX * NY * n, masses = [];
      for (let k = 0; k < n; k++) for (let j = 0; j < NY; j++) for (let i = 0; i < NX; i++)
        masses.push({ kg: CARTON_KG, at: [r4(-BX + (i + 0.5) * C.x), r4(-BY + (j + 0.5) * C.y), r4(PALLET.deck + (k + 0.5) * C.z)] });
      const units = Math.round(count * CARTON_KG);
      LOAD[st] = { what: count + ' cartons of groceries and dry goods under stretch film, ' + n + ' layers of nine', count, unit: 'carton',
        unitSize: [C.x, C.y, C.z], unitKg: CARTON_KG, unitLitres: LITRES, layers: n, block: [r4(2 * BX), r4(2 * BY), r4(n * C.z)], heightAboveDeck: r4(n * C.z),
        goods: [{ good: 'islandgood.groceries', units, unit: 'kg', kgPerUnit: KG_PER_UNIT, litresPerUnit: r4(LITRES_PER_UNIT) }],
        goodsKg: units, extraKg: 0, extraNote: null, masses };
    }
    function render(state, dir) {
      const n = LAYERS[state], top = PALLET.deck + n * C.z;
      const { shapes, deck } = palletShapes();
      const stack = { kind: 'box', part: 'cartons', min: [-BX, -BY, PALLET.deck], max: [BX, BY, top] };
      shapes.push(stack);
      const lines = palletLines(deck);
      const famAt = (P) => { const [i, j, k] = cellOf(P); return fam(i, j, k); };
      const seamTop = (h) => ({ c: (famAt(h.P) === 'white' ? WHITE : KRAFT)[3] });
      const doubled = (P) => P[2] < PALLET.deck + BAND || P[2] > top - BAND;
      const seamSide = (h) => ({ c: (doubled(h.P) ? WRAP2 : WRAP)[famAt(h.P)][Math.max(0, lit(h) - 1)] });
      // the top: the carton joints
      for (let i = 1; i < NX; i++) lines.push({ shape: stack, face: 'top', pts: [[-BX + i * C.x, -BY, top], [-BX + i * C.x, BY, top]], paint: seamTop });
      for (let j = 1; j < NY; j++) lines.push({ shape: stack, face: 'top', pts: [[-BX, -BY + j * C.y, top], [BX, -BY + j * C.y, top]], paint: seamTop });
      // the four sides: the vertical joints and the layer joints, seen through the film
      const sides = [['y-', (t, z) => [-BX + t * 2 * BX, -BY, z], NX, C.x / (2 * BX)], ['y+', (t, z) => [-BX + t * 2 * BX, BY, z], NX, C.x / (2 * BX)],
        ['x-', (t, z) => [-BX, -BY + t * 2 * BY, z], NY, C.y / (2 * BY)], ['x+', (t, z) => [BX, -BY + t * 2 * BY, z], NY, C.y / (2 * BY)]];
      for (const [face, at, cells, step] of sides) {
        for (let c = 1; c < cells; c++) lines.push({ shape: stack, face, pts: [at(c * step, PALLET.deck), at(c * step, top)], paint: seamSide });
        for (let k = 1; k < n; k++) lines.push({ shape: stack, face, pts: [at(0, PALLET.deck + k * C.z), at(1, PALLET.deck + k * C.z)], paint: seamSide });
      }
      const tone = (h) => {
        if (partOf(h) === 'pallet') return palletTone(h);
        const f = famAt(h.P);
        return h.face === 'top' ? (f === 'white' ? WHITE : KRAFT)[4] : (doubled(h.P) ? WRAP2 : WRAP)[f][lit(h)];
      };
      return S.render(scene(shapes, lines, tone), dir);
    }
    return { STATES, RAMPS: { wood: WOOD, kraft: KRAFT, white: WHITE, filmKraft: WRAP.kraft, filmWhite: WRAP.white, filmTwiceKraft: WRAP2.kraft, filmTwiceWhite: WRAP2.white },
      LOAD, render, CARTON: C, FILM: { colour: FILM, once: 0.35, twice: 0.55, band: BAND } };
  })();

  // ---- PROPANE -------------------------------------------------------------------------------------------------------------
  const propane = (() => {
    const STATES = ['full', 'half'], TIERS = { full: 2, half: 1 };
    const CYL = { diameter: 0.305, height: 0.46, propaneKg: 9.07, tareKg: 8 };       // a 20 lb cylinder
    const KG_PER_UNIT = 4.7 / 2.5, LITRES_PER_UNIT = 9 / 2.5;                         // islandgood.propane: 2.5 kg, 4.7 kg gross, 9 L a day
    CYL.grossKg = r4(CYL.propaneKg * KG_PER_UNIT);                                    // 17.05
    const R = CYL.diameter / 2;
    // ten to a tier: rows of 3, 2, 3, 2 along the pallet, each row nested into the last
    const PITCH = r4(Math.sqrt(CYL.diameter ** 2 - R ** 2));                          // 0.2641
    const SPOTS = [];
    for (let row = 0; row < 4; row++) {
      const y = r4((row - 1.5) * PITCH), xs = row % 2 ? [-R, R] : [-CYL.diameter, 0, CYL.diameter];
      for (const x of xs) SPOTS.push([r4(x), y]);
    }
    const TUBE = 0.05, CAGE_H = 2 * CYL.height, CAGE_KG = 35;
    const RAILS = [0.0, 0.29, 0.58, CAGE_H - TUBE];                                   // the rails' bottoms above the deck
    const STEEL = ['#596065', '#7b8287', '#9fa6aa', '#c2c8cb', '#dfe3e5'];           // cylinder paint, white
    const COLLAR = 1;                                                                 // the collar's step of STEEL
    const CAGE = ['#1f2823', '#2c3830', '#3c4c42', '#506457', '#677e6f'];            // painted steel, dark green-grey
    const LOAD = {};
    const cylCom = 0.19;                                                              // a full cylinder's centre of mass above its foot (the liquid sits low)
    for (const st of STATES) {
      const n = TIERS[st], count = SPOTS.length * n, masses = [];
      for (let t = 0; t < n; t++) for (const [x, y] of SPOTS) masses.push({ kg: CYL.grossKg, at: [x, y, r4(PALLET.deck + t * CYL.height + cylCom)] });
      masses.push({ kg: CAGE_KG, at: [0, 0, r4(PALLET.deck + CAGE_H / 2)] });
      const units = r4(count * CYL.propaneKg);
      LOAD[st] = { what: count + ' full 20 lb propane cylinders standing in a steel cage, ' + n + (n > 1 ? ' tiers' : ' tier') + ' of ten', count, unit: '20 lb cylinder',
        unitSize: [CYL.diameter, CYL.diameter, CYL.height], unitKg: CYL.grossKg, unitPropaneKg: CYL.propaneKg, unitTareKg: CYL.tareKg, tiers: n,
        block: [r4(PALLET.width), r4(PALLET.depth), r4(CAGE_H)], cylinders: [r4(2 * (CYL.diameter + R)), r4(3 * PITCH + CYL.diameter), r4(n * CYL.height)],
        heightAboveDeck: r4(CAGE_H), goods: [{ good: 'islandgood.propane', units, unit: 'kg of propane', kgPerUnit: r4(KG_PER_UNIT), litresPerUnit: r4(LITRES_PER_UNIT) }],
        goodsKg: r4(units * KG_PER_UNIT), extraKg: CAGE_KG, extraNote: 'the cage, 50 mm light-gauge square tube, about 35 kg: not a good, and not in the pallet’s tare', masses };
    }
    function cylinderShapes(x, y, z0) {
      return [{ kind: 'cyl', part: 'foot', c: [x, y], r: 0.13, z0, z1: z0 + 0.03 }, { kind: 'cyl', part: 'body', c: [x, y], r: R, z0: z0 + 0.03, z1: z0 + 0.375 },
        { kind: 'cyl', part: 'shoulder', c: [x, y], r: 0.125, z0: z0 + 0.375, z1: z0 + 0.405 }, { kind: 'cyl', part: 'collar', c: [x, y], r: 0.085, z0: z0 + 0.405, z1: z0 + CYL.height }];
    }
    function cageShapes() {
      const sh = [], z0 = PALLET.deck, hx = HX, hy = HY, t = TUBE;
      for (const [x, y] of [[-hx, -hy], [hx - t, -hy], [-hx, hy - t], [hx - t, hy - t], [-hx, -t / 2], [hx - t, -t / 2]])
        sh.push({ kind: 'box', part: 'cage', min: [x, y, z0], max: [x + t, y + t, z0 + CAGE_H] });
      for (const zb of RAILS) {
        const a = z0 + zb, b = a + t;
        sh.push({ kind: 'box', part: 'cage', min: [-hx, -hy, a], max: [hx, -hy + t, b] }, { kind: 'box', part: 'cage', min: [-hx, hy - t, a], max: [hx, hy, b] });
        sh.push({ kind: 'box', part: 'cage', min: [-hx, -hy, a], max: [-hx + t, hy, b] }, { kind: 'box', part: 'cage', min: [hx - t, -hy, a], max: [hx, hy, b] });
      }
      return sh;
    }
    function render(state, dir) {
      const { shapes, deck } = palletShapes();
      for (let t = 0; t < TIERS[state]; t++) for (const [x, y] of SPOTS) shapes.push(...cylinderShapes(x, y, PALLET.deck + t * CYL.height));
      shapes.push(...cageShapes());
      const lines = palletLines(deck);
      const tone = (h) => {
        const p = partOf(h), k = lit(h);
        if (p === 'pallet') return palletTone(h);
        if (p === 'cage') return CAGE[k];
        if (p === 'collar') return STEEL[COLLAR];                    // the valve guard: one flat patch, top and side
        if (p === 'shoulder') return STEEL[4];                       // reads as part of the top
        if (p === 'foot') return STEEL[Math.max(0, k - 1)];
        return STEEL[k];
      };
      return S.render(scene(shapes, lines, tone), dir);
    }
    return { STATES, RAMPS: { wood: WOOD, cylinder: STEEL, cage: CAGE }, LOAD, render, CYL, SPOTS, CAGE: { tube: TUBE, height: CAGE_H, kg: CAGE_KG, rails: RAILS } };
  })();

  // ---- FISH TOTES ----------------------------------------------------------------------------------------------------------
  const fishTotes = (() => {
    const STATES = ['full', 'half'], LAYERS = { full: 6, half: 3 };
    const T = { length: 0.80, width: 0.50, height: 0.20, wall: 0.03, emptyKg: 3.5, fullKg: 25 };   // the carry kit's fish tray
    const FILL_Z = 0.165, LIP_Z = 0.19, HOLE = { halfW: 0.07, z: 0.15, halfH: 0.025 };
    const KG_PER_UNIT = 1, LITRES_PER_UNIT = 12 / 10;                                // islandgood.bait: 10 kg and 12 litres a day
    const BLUE = ['#1f3345', '#2b4861', '#3a5f7d', '#4d7898', '#6992b0'];           // the carry kit's fish tray blue
    const ORANGE = ['#5a2c17', '#7d3d1f', '#a1532a', '#c06d38', '#d78b52'];
    const HERRING = '#7b919c', ICE = '#d3dddd';
    const TY = [-T.width / 2, T.width / 2];                                          // the two totes of a layer, centred on y = -0.25 and +0.25
    const colourOf = (k, j) => ((2 * k + j) % 5 === 2 ? 'orange' : 'blue');          // totes (layer 1, first) and (layer 3, second) are orange
    const LOAD = {};
    for (const st of STATES) {
      const n = LAYERS[st], count = 2 * n, masses = [];
      for (let k = 0; k < n; k++) for (const cy of TY) masses.push({ kg: T.fullKg, at: [0, cy, r4(PALLET.deck + k * T.height + T.height / 2)] });
      const units = count * T.fullKg;
      LOAD[st] = { what: count + ' fish totes full of herring on ice (bait), stacked ' + n + ' high, two to a layer', count, unit: 'fish tote',
        unitSize: [T.length, T.width, T.height], unitKg: T.fullKg, unitEmptyKg: T.emptyKg, layers: n, block: [T.length, 2 * T.width, r4(n * T.height)],
        heightAboveDeck: r4(n * T.height), goods: [{ good: 'islandgood.bait', units, unit: 'kg', kgPerUnit: KG_PER_UNIT, litresPerUnit: r4(LITRES_PER_UNIT) }],
        goodsKg: units, extraKg: 0, extraNote: null, masses };
    }
    // herring in a tote's top layer, in the tote's own plan (x along its length, y across): three rows of two, laid straight
    // along the tote, each fish one flat silver shape (0.32 x 0.09 m, so about two pixels wide at every facing) on one flat
    // ice tone. No back-and-belly split and no tails: at 32 px/m those are one-pixel specks.
    const FISH = { rows: 3, len: 0.32, wide: 0.09 };
    function fishAt(k, j, x, y) {
      const pitch = (T.width - 2 * T.wall) / FISH.rows;
      for (let row = 0; row < FISH.rows; row++) {
        const ry = (row - (FISH.rows - 1) / 2) * pitch;
        for (let f = 0; f < 2; f++) {
          const cx = (f ? 0.18 : -0.18) + (hash(j + 7 * k, row, f) - 0.5) * 0.04, u = (x - cx) / (FISH.len / 2), v = (y - ry) / (FISH.wide / 2);
          if (u * u + v * v <= 1) return HERRING;
        }
      }
      return null;
    }
    function render(state, dir) {
      const n = LAYERS[state], { shapes, deck } = palletShapes(), lines = palletLines(deck);
      const totes = [];
      for (let k = 0; k < n; k++) for (let j = 0; j < 2; j++) {
        const z0 = PALLET.deck + k * T.height, cy = TY[j], topLayer = k === n - 1;
        const s = { kind: topLayer ? 'tub' : 'box', part: 'tote', k, j, cy, z0, min: [-T.length / 2, cy - T.width / 2, z0], max: [T.length / 2, cy + T.width / 2, z0 + T.height],
          wall: T.wall, fillZ: z0 + FILL_Z, ramp: colourOf(k, j) === 'orange' ? ORANGE : BLUE };
        shapes.push(s); totes.push(s);
      }
      const dark = (h) => ({ c: h.shape.ramp[Math.max(0, lit(h) - 1)] });
      for (const s of totes) {
        const y0 = s.cy - T.width / 2, y1 = s.cy + T.width / 2, xa = -T.length / 2, xb = T.length / 2;
        for (const [face, y] of [['y-', y0], ['y+', y1]]) lines.push({ shape: s, face, pts: [[xa + 0.005, y, s.z0 + LIP_Z], [xb - 0.005, y, s.z0 + LIP_Z]], paint: dark });
        for (const [face, x] of [['x-', xa], ['x+', xb]]) lines.push({ shape: s, face, pts: [[x, y0 + 0.005, s.z0 + LIP_Z], [x, y1 - 0.005, s.z0 + LIP_Z]], paint: dark });
      }
      const tone = (h) => {
        if (partOf(h) === 'pallet') return palletTone(h);
        const s = h.shape, k = lit(h), P = h.P;
        if (h.face === 'fill') return fishAt(s.k, s.j, P[0], P[1] - s.cy) || ICE;
        if (h.face.startsWith('in-')) return s.ramp[Math.max(0, k - 1)];
        if ((h.face === 'x-' || h.face === 'x+') && Math.abs(P[1] - s.cy) <= HOLE.halfW && Math.abs(P[2] - s.z0 - HOLE.z) <= HOLE.halfH) return s.ramp[0];
        return s.ramp[k];
      };
      return S.render(scene(shapes, lines, tone), dir);
    }
    return { STATES, RAMPS: { wood: WOOD, blue: BLUE, orange: ORANGE, fish: [HERRING, ICE] }, LOAD, render, TOTE: T };
  })();

  root.PalletLoads = { PALLET, BOARDS, POCKET, WOOD, KEYS: ['bare', 'groceries', 'propane', 'fishTotes'], PIECES: { bare, groceries, propane, fishTotes }, pocketMouths };
})(typeof globalThis !== 'undefined' ? globalThis : this);
