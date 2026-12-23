/* BOAT LAMP FITTING RIG. The bodies a boat's lights are bolted into: the searchlight on its
   pedestal, the port and starboard sidelight boxes with their screens, and the all-round lantern
   that serves as masthead, stern, anchor and range light. Drawn on the fleet turntable
   (deck-loop-kit/Art/isoSolid.js): three-quarter view, elevation 40, 45 degree steps, 32 px = 1 m,
   no AA, binary alpha, RINGLESS (ADR 0031).

   A NEW rig on the shared turntable; it edits no hull rig. Every hull wears these through the
   lamp table in her hull data: one fitting per lamp, bolted at the lamp's own point, so the light
   starts at the fitting's lens on every boat by one convention.

   THE ORIGIN IS THE LENS CENTRE (model 0,0,0). A fitting is placed with its origin on the lamp
   point the hull data declares, and that point is where the glow is drawn and where the beam
   starts. Everything below the lens (bracket, post) hangs DOWN from it to the surface it stands
   on; foot(kind) says how far down the post reaches, so a test can prove the post meets the hull.
   +y is toward the bow (the searchlight's lens faces it), +x is starboard, z is up.

   FLAT STEPPED TONES, like the deck crate: one ramp per material, no dither (the hull data flags
   flat tones), no outline. TRUE SIZE at 32 px/m: a searchlight drum is ~6 px across, a sidelight
   box ~3 px, a lantern ~4 px.

   THE FLUSH SIDELIGHTS (flushPort, flushStar): no post. A low housing whose flat back is bolted on the
   structure the hull's data names (hull side, rail or mast, bridge side), lens outboard. back(kind) is how
   far the back stands inboard of the lens centre; the bake measures the surface and turns the fitting onto it.

   Exposes globalThis.BoatLamp = { W, H, cx, cy, FACINGS, KINDS, RAMPS, MATS, mats(), faces(kind),
   origin(), foot(kind), postHalf(kind), back(kind), backHalfLength(kind), backHalfHeight(kind),
   render(kind, dir, opts), pivot, PX, GAIN, BIAS, LN, BAYER, defaultElev, KEY }. */
(function (root) {
  const K = root.IsoSolid;
  const S = 32, FACINGS = 8;

  // One cell for every fitting and facing, pivot (the lens) in the upper middle.
  const W = 24, H = 28, cx = 12, cy = 12;

  const KINDS = ['searchlight', 'sidelightPort', 'sidelightStar', 'lantern', 'postUnit', 'flushPort', 'flushStar', 'deckLight', 'poleFlood'];

  // One material table for every fitting, so a hull's fittings merge into one mesh with one ramp table.
  const RAMPS = {
    BODY:   ['#14181c', '#1c2228', '#252c33', '#2f373f', '#3a434c'],   // painted housing
    METAL:  ['#3d4448', '#50585d', '#646d72', '#7a8388', '#90999e'],   // stainless bracket and post
    LENS:   ['#8a8170', '#a89d86', '#c4b89c', '#ddd2b4', '#f0e8cf'],   // clear glass, warm
    RED:    ['#4a0d0b', '#6a1410', '#8c1d16', '#b0281e', '#d23a2a'],   // port lens
    GREEN:  ['#0b3a1a', '#105226', '#176b33', '#1f8742', '#2aa352'],   // starboard lens
    SCREEN: ['#0c0e10', '#121518', '#191d21', '#20252a', '#282e34'],   // sidelight screen board
  };
  const TONE = { BODY: -1.4, METAL: -1.0, LENS: -0.6, RED: -0.8, GREEN: -0.8, SCREEN: -1.6 };

  // Metres. Every number is a fitting's own size, measured from its lens centre.
  const DIMS = {
    searchlight: { drum: [0.085, 0.10, 0.075], lens: [0.07, 0.004, 0.06], arm: [0.015, 0.03, 0.06], armX: 0.10,
                   armZ: -0.03, post: 0.03, postTop: -0.075, foot: 0.165 },
    sidelight:   { box: [0.035, 0.055, 0.045], lens: [0.003, 0.045, 0.035], screen: [0.006, 0.09, 0.06],
                   screenY: -0.02, post: 0.015, postTop: -0.045, foot: 0.135 },
    lantern:     { glass: [0.055, 0.055, 0.06], cap: [0.065, 0.065, 0.012], base: [0.06, 0.06, 0.012],
                   post: 0.016, postTop: -0.084, foot: 0.18 },
    // THE FLUSH SIDELIGHT: a low-profile housing bolted straight onto the structure it names (the hull's
    // outer side near the bow, the outer side of a roof rail or mast, a bridge wing's side). No post. The
    // lens is the outboard face; the housing's flat back is back(kind) metres inboard of the lens centre and is
    // what touches the structure. The bake turns +x (outboard, starboard) onto the surface's own normal.
    flush:       { lens: [0.004, 0.05, 0.032], housing: [0.018, 0.065, 0.042] },
    // THE DECK LIGHT: a flat flood screwed to the underside of the wheelhouse roof's after edge, lens facing
    // straight down onto the working deck. Its flat top is back('deckLight') metres above the lens centre.
    deckLight:   { lens: [0.07, 0.035, 0.004], housing: [0.08, 0.045, 0.026] },
    // THE POLE FLOOD: a flood head on its own pole, for a working boat with no roof to hang a deck light under.
    // Its origin is the HEAD's centre, over the pole; the lens is the head's AFTER face (it lights her working deck
    // aft of the pole). The head sits on a yoke and a short stub whose foot is foot('poleFlood') below the origin,
    // and the bake carries that stub on down to her deck as the pole (the unit post at postHalf('poleFlood'), so no pole length is typed here).
    poleFlood:   { lens: [0.05, 0.004, 0.034], head: [0.06, 0.034, 0.044], yoke: [0.012, 0.012, 0.014],
                   post: 0.022, postTop: -0.072, foot: 0.12 },
  };

  const push = (F, a) => { for (const f of a) F.push(f); };
  const post = (F, d) => {
    const top = d.postTop, bot = -d.foot;
    push(F, K.box([0, 0, (top + bot) / 2], [d.post, d.post, (top - bot) / 2], 'METAL', TONE.METAL));
  };

  function searchlight() {
    const F = [], d = DIMS.searchlight;
    push(F, K.box([0, 0, 0], d.drum, 'BODY', TONE.BODY));
    push(F, K.box([0, d.drum[1] + d.lens[1], 0], d.lens, 'LENS', TONE.LENS, 0.02));
    for (const s of [-1, 1]) push(F, K.box([s * d.armX, 0, d.armZ], d.arm, 'METAL', TONE.METAL));
    post(F, d);
    return F;
  }

  // side = -1 port (lens to port, screen inboard), +1 starboard.
  function sidelight(side) {
    const F = [], d = DIMS.sidelight;
    push(F, K.box([0, 0, 0], d.box, 'BODY', TONE.BODY));
    push(F, K.box([side * (d.box[0] + d.lens[0]), 0, 0], d.lens, side < 0 ? 'RED' : 'GREEN',
                  side < 0 ? TONE.RED : TONE.GREEN, 0.02));
    push(F, K.box([-side * (d.box[0] + d.screen[0]), d.screenY, 0], d.screen, 'SCREEN', TONE.SCREEN));
    post(F, d);
    return F;
  }

  // side = -1 port (lens faces -x), +1 starboard (lens faces +x). Origin = lens centre.
  function flush(side) {
    const F = [], d = DIMS.flush;
    push(F, K.box([0, 0, 0], d.lens, side < 0 ? 'RED' : 'GREEN', side < 0 ? TONE.RED : TONE.GREEN, 0.02));
    push(F, K.box([-side * (d.lens[0] + d.housing[0]), 0, 0], d.housing, 'BODY', TONE.BODY));
    return F;
  }

  function deckLight() {
    const F = [], d = DIMS.deckLight;
    push(F, K.box([0, 0, 0], d.lens, 'LENS', TONE.LENS, 0.02));
    push(F, K.box([0, 0, d.lens[2] + d.housing[2]], d.housing, 'BODY', TONE.BODY));
    return F;
  }

  function poleFlood() {
    const F = [], d = DIMS.poleFlood;
    push(F, K.box([0, 0, 0], d.head, 'BODY', TONE.BODY));
    push(F, K.box([0, -(d.head[1] + d.lens[1]), 0], d.lens, 'LENS', TONE.LENS, 0.02));
    push(F, K.box([0, 0, -(d.head[2] + d.yoke[2])], d.yoke, 'METAL', TONE.METAL));
    post(F, d);
    return F;
  }

  function lantern() {
    const F = [], d = DIMS.lantern;
    push(F, K.box([0, 0, 0], d.glass, 'LENS', TONE.LENS));
    push(F, K.box([0, 0, d.glass[2] + d.cap[2]], d.cap, 'BODY', TONE.BODY));
    push(F, K.box([0, 0, -(d.glass[2] + d.base[2])], d.base, 'BODY', TONE.BODY));
    post(F, d);
    return F;
  }

  // THE POST EXTENSION. Where a lamp stands above open air (a searchlight over an arch's light bar, a
  // sidelight on a bridge wing), its post is carried on down to the hull. One unit post, 1 m x 1 m x
  // 1 m with its top at 0, is scaled per lamp to the fitting's own post width and the measured drop,
  // so every extension is this same METAL bar and no length is typed anywhere.
  function postUnit() {
    const F = [];
    push(F, K.box([0, 0, -0.5], [1, 1, 0.5], 'METAL', TONE.METAL));
    return F;
  }

  function build(kind) {
    switch (kind) {
      case 'postUnit':      return postUnit();
      case 'searchlight':   return searchlight();
      case 'sidelightPort': return sidelight(-1);
      case 'sidelightStar': return sidelight(1);
      case 'lantern':       return lantern();
      case 'flushPort':     return flush(-1);
      case 'flushStar':     return flush(1);
      case 'deckLight':     return deckLight();
      case 'poleFlood':     return poleFlood();
      default: throw new Error('BoatLamp: unknown fitting ' + kind);
    }
  }

  const cache = {};
  const faces = (kind) => (cache[kind] || (cache[kind] = build(kind))).map((f) => Object.assign({}, f));
  const origin = () => [0, 0, 0];
  const isFlush = (kind) => kind === 'flushPort' || kind === 'flushStar' || kind === 'deckLight';
  const postDims = (kind) => kind === 'searchlight' ? DIMS.searchlight : kind === 'lantern' ? DIMS.lantern
                           : kind === 'poleFlood' ? DIMS.poleFlood : DIMS.sidelight;
  const postHalf = (kind) => isFlush(kind) ? 0 : postDims(kind).post;
  const foot = (kind) => isFlush(kind) ? 0 : postDims(kind).foot;
  // How far the flush housing's flat back stands inboard of its lens centre (0 for a fitting on a post).
  const back = (kind) => kind === 'deckLight' ? DIMS.deckLight.housing[2] * 2 + DIMS.deckLight.lens[2]
                       : isFlush(kind) ? DIMS.flush.housing[0] * 2 + DIMS.flush.lens[0] : 0;
  // Half the flush housing's length (along the bow) and height: the patch of structure it must sit on.
  // (The deck light's back is level: its half-length runs along the bow, its "height" across her beam.)
  const backHalfLength = (kind) => kind === 'deckLight' ? DIMS.deckLight.housing[1] : isFlush(kind) ? DIMS.flush.housing[1] : 0;
  const backHalfHeight = (kind) => kind === 'deckLight' ? DIMS.deckLight.housing[0] : isFlush(kind) ? DIMS.flush.housing[2] : 0;

  const matsOf = () => { const M = {}; for (const k in RAMPS) M[k] = { ramp: RAMPS[k], off: 0 }; return M; };
  const MATS = matsOf();
  const mats = () => matsOf();

  function render(kind, dir, opts) {
    opts = opts || {};
    const d = ((dir || 0) % FACINGS + FACINGS) % FACINGS;
    return K.paint(faces(kind), { W, H, cx, cy, dir: d, elev: opts.elev, keyline: opts.keyline, MATS: matsOf() });
  }

  root.BoatLamp = { W, H, cx, cy, PX_PER_M: S, FACINGS, KINDS, DIMS, RAMPS, MATS, mats, faces, origin, foot, postHalf,
    back, backHalfLength, backHalfHeight,
    render, pivot: { x: cx, y: cy }, PX: S,
    GAIN: K.GAIN, BIAS: K.BIAS, LN: K.LN, BAYER: K.BAYER, defaultElev: K.DEFAULT_ELEV, KEY: '#101a19' };
})(typeof globalThis !== 'undefined' ? globalThis : window);
