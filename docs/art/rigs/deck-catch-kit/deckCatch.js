/* DECK CATCH: the lobster, the rock crab and the green crab at their true size on a deck, and the lobster held up in a hand.
   Hand-placed pixels, because at 10 px a lobster is a pixel decision, not a render: every map below is drawn one pixel at a time
   at 32 px to the metre, shown at scale 1, never resampled.

   THE LOOK. Flat stepped tones; no outline. A shape separates from the deck by its own tone and by one step of shade on its
   lower edge (the side away from the high key), never by a dark ring. Each map's rows are tone letters, so the drawing and its
   colours stay apart: a palette swap (live / banded / the player's hand) changes letters into colours, never pixels.

   THE VIEW. 3/4 top-down at the bakes' 40 degree elevation: a length lying north-south is drawn x sin(40) = 0.64, a height
   x cos(40) = 0.77. A flat animal reads nearly as a top view, so the lobster's E-W length is its true 0.32 m (10-11 px) and
   its N-S length about 7 px.

   HEADINGS. Deck catch is drawn screen-upright and never rotated (PotDeckWorkController.LateUpdate keeps every deck prop
   upright; NpcPotDeck makes unrotated children), so a lobster lying at another angle needs its own picture. It gets eight,
   one per 45 degrees, named by the way its head points. E, NE and SE are the mirrors of W, NW and SW; the lighting is from
   above (lit top edge, shaded lower edge), so a mirror keeps it honest. The crabs get four (S, E, N, W).

   COLOURS. Verbatim from the approved rigs; nothing new is invented except the deck tone of the review sheet:
     the live lobster   crustaceanRig2.js LIVE (catch review pass E, the owner's "Olive in pass E"): CARA, CLAW, LEG ramps
     antennae           crustaceanRig2.js P1 RUST shade #a85c22 (live antennae run rust-brown)
     claw bands         crustaceanRig2.js P1 CREAM (pale rubber bands, the banded keeper)
     rock crab          crustaceanRig2.js P1 crab (the deck crab's red-brown the game already shows)
     green crab         GreenCrabDeck.png's own olive-green and its yellow mottle (sampled)
     the hand           docs/art/rigs/character/options.json skin.fair (the player's default build is fair, male)

   Exposes globalThis.DeckCatch = { PAL, PIECES, render(piece, heading) -> { w, h, px, py, rgba, metres } }.
   Plain script, no dependencies: it runs the same in a vm context (the bake) and in a browser. */
(function (root) {
  'use strict';
  const hex = (h) => [parseInt(h.slice(1, 3), 16), parseInt(h.slice(3, 5), 16), parseInt(h.slice(5, 7), 16)];

  // ---- palettes: one tone letter -> one colour ------------------------------------------------------------------------
  const LIVE = {          // crustaceanRig2.js LIVE (pass E), the live lobster
    B: '#5a6430', b: '#454e24', d: '#323a1a', D: '#1f2410',            // CARA hi / mid / sh / dp
    C: '#616d32', c: '#4b5626', k: '#373f1b', K: '#22280f',            // CLAW hi / mid / sh / dp
    l: '#565427', L: '#39371b',                                        // LEG mid / sh
    a: '#a85c22',                                                      // RUST sh: the antennae
    T: '#717b3d',                                                      // CARA top: the lit crest, used sparingly
  };
  const BAND_OFF = { x: LIVE.c, X: LIVE.k };                            // an unbanded claw: the band pixels are claw
  const BAND_ON = { x: '#f0e2c4', X: '#c2a877' };                       // P1 CREAM mid / sh: the bands
  const HAND = { H: '#e0a981', h: '#c98d63', j: '#a8724a' };            // skin.fair steps 5 / 4 / 3
  const ROCK = {          // crustaceanRig2.js P1 crab: the rock crab's red-brown
    B: '#cf7a52', b: '#b25e3e', d: '#8a4530', D: '#5f2c20',
    C: '#cf7a52', c: '#b25e3e', k: '#8a4530',
    l: '#8f4630', L: '#5a281d', T: '#ece0c8',                          // LEG mid / sh; CREAM hi for the claw tips
  };
  const GREEN = {         // GreenCrabDeck.png, sampled: olive-green shell, yellow mottle
    B: '#7d8a3a', b: '#56632a', d: '#3c4720', D: '#283016',
    C: '#7d8a3a', c: '#56632a', k: '#3c4720',
    l: '#4a5424', L: '#323a19', T: '#b3a447',
  };
  const PAL = { LIVE, BAND_OFF, BAND_ON, HAND, ROCK, GREEN };

  // ---- the maps ---------------------------------------------------------------------------------------------------------
  // '.' clear. Lobster: B/b/d/D carapace and tail (lit top / mid / shade / deep), C/c/k/K claws, x/X band places (claw tone
  // when unbanded), l/L legs, a antennae, T the lit crest. Hand: H/h/j in the air, G/g where the hand lies over the shell (shell when the hand is left out). Each map carries its ground point p = [x, y] in pixel
  // edges from the top-left: the middle of the animal's footprint on the deck (for 'held', the grip in the hand).
  const LOBSTER = {
    W: { p: [6, 3], rows: [
      'CCxc........',
      'C.Xkc.TBB..B',
      '....cbbbBBBb',
      'CCxccdddddbd',
      'C.Xk.L.L...d',
    ] },
    NW: { p: [6, 3], rows: [
      '.CCxc......',
      'C.kXcT.....',
      '....cbBB...',
      'CCxc.dbbB..',
      'C.Xk.LddbB.',
      '.......ddbB',
      '.........db',
    ] },
    N: { p: [3, 4], rows: [
      'C....C',
      'CC..CC',
      'kx..xk',
      '.cTBc.',
      '..bd..',
      '..bd..',
      '.BbdB.',
    ] },
    SW: { p: [6, 3], rows: [
      '.........Bb',
      '.......BBbd',
      '.....TBbbd.',
      'CCxccbbdL..',
      'C.Xk.ddL...',
      '.CCxc......',
      '.C.Xk......',
    ] },
    S: { p: [3, 3], rows: [
      '.BbbB.',
      '..bd..',
      '..TB..',
      '.cbdc.',
      'Cx..xC',
      'Ck..kC',
      'k....k',
    ] },
  };

  // The held lobster: gripped across the back by one hand, seen side-on from the camera, the claws hanging, the tail
  // tucked under. L = head to the left, R = its mirror. The grip (the hand's middle) is the pivot, so the picture pins to
  // the character rig's hand anchor; the hand is the player's (skin.fair), three pixels across like the rig's at 32 px/m.
  const HELD = {
    L: { p: [5, 2], rows: [
      '....HH....',
      '...jhhj...',
      '..TBggBB..',
      '.cbbbbbbB.',
      '.cdLdLddbB',
      'Cx......db',
      'CkX.....D.',
      '.kk.......',
    ] },
  };

  // The crabs. Legs splay out from the shell; the claws are at the front. Rock crab: a 0.13 m carapace, 4-5 px across with a
  // scalloped fan; green crab: 0.08 m, 3 px across, a narrower shell.
  const ROCK_CRAB = {
    S: { p: [4, 3], rows: [
      'l.l..l.l',
      '.LBBBBL.',
      'lbbbbbbl',
      '.ldddDl.',
      '.cT..Tc.',
    ] },
    N: { p: [4, 3], rows: [
      '.cC..Cc.',
      '.lBBBBl.',
      'lbbbbbbl',
      '.LdddDL.',
      'L.L..L.L',
    ] },
    W: { p: [3, 3], rows: [
      '.lLl..',
      'cBBbl.',
      'TbbbdL',
      'cddDl.',
      '.lLl..',
    ] },
  };
  const GREEN_CRAB = {
    S: { p: [3, 2], rows: [
      'l...l',
      '.BTB.',
      'lbbdl',
      '.c.c.',
    ] },
    N: { p: [3, 2], rows: [
      '.c.c.',
      'lBTBl',
      '.bbd.',
      'L...L',
    ] },
    W: { p: [2, 2], rows: [
      '.l.l',
      'cBTd',
      'cbdL',
      '.L.L',
    ] },
  };

  // ---- pieces: which maps, which palette, how big in metres ---------------------------------------------------------------
  const H8 = ['N', 'NE', 'E', 'SE', 'S', 'SW', 'W', 'NW'], H4 = ['N', 'E', 'S', 'W'];
  const MIRROR = { E: 'W', NE: 'NW', SE: 'SW' };
  const PIECES = {
    lobster:        { maps: LOBSTER, headings: H8, pal: [LIVE, BAND_OFF], metres: 0.32, what: 'live lobster lying on the deck' },
    lobster_banded: { maps: LOBSTER, headings: H8, pal: [LIVE, BAND_ON], metres: 0.32, what: 'the same lobster with a pale band on each claw (a banded keeper)' },
    lobster_held:        { maps: HELD, headings: ['L', 'R'], pal: [LIVE, BAND_OFF, HAND], metres: 0.32, what: 'live lobster held up in the player’s right hand' },
    lobster_held_banded: { maps: HELD, headings: ['L', 'R'], pal: [LIVE, BAND_ON, HAND], metres: 0.32, what: 'banded lobster held up in the player’s hand' },
    lobster_held_bare:        { maps: HELD, headings: ['L', 'R'], pal: [LIVE, BAND_OFF], noHand: true, metres: 0.32, what: 'the held lobster without the hand, for any carrier’s own hand' },
    lobster_held_bare_banded: { maps: HELD, headings: ['L', 'R'], pal: [LIVE, BAND_ON], noHand: true, metres: 0.32, what: 'the banded held lobster without the hand' },
    rock_crab:  { maps: ROCK_CRAB, headings: H4, pal: [ROCK], metres: 0.13, what: 'rock crab on the deck (carapace 0.13 m)' },
    green_crab: { maps: GREEN_CRAB, headings: H4, pal: [GREEN], metres: 0.08, what: 'green crab on the deck (carapace 0.08 m)' },
  };
  const HELD_MIRROR = { R: 'L' };
  const CRAB_MIRROR = { E: 'W' };

  function mapFor(piece, heading) {
    const P = PIECES[piece]; if (!P) throw new Error('no piece ' + piece);
    if (P.headings.indexOf(heading) < 0) throw new Error(piece + ' has no heading ' + heading);
    const src = P.maps === HELD ? HELD_MIRROR[heading] : (P.headings === H4 ? CRAB_MIRROR[heading] : MIRROR[heading]);
    const m = P.maps[src || heading];
    if (!src) return { rows: m.rows, p: m.p };
    const w = m.rows[0].length;
    return { rows: m.rows.map((r) => r.split('').reverse().join('')), p: [w - m.p[0], m.p[1]] };
  }

  function render(piece, heading) {
    const P = PIECES[piece], m = mapFor(piece, heading), h = m.rows.length, w = m.rows[0].length;
    const pal = Object.assign({}, ...P.pal), rgba = new Uint8Array(w * h * 4);
    for (let y = 0; y < h; y++) {
      if (m.rows[y].length !== w) throw new Error(piece + ' ' + heading + ': row ' + y + ' is ' + m.rows[y].length + ' wide, not ' + w);
      for (let x = 0; x < w; x++) {
        let t = m.rows[y][x]; if (t === '.') continue;
        if (t === 'G' || t === 'g') t = P.noHand ? (t === 'G' ? 'B' : 'b') : (t === 'G' ? 'H' : 'h');   // the hand over the shell
        else if (P.noHand && (t === 'H' || t === 'h' || t === 'j')) continue;                            // the hand in the air
        const c = pal[t]; if (!c) throw new Error(piece + ' ' + heading + ': no colour for "' + t + '"');
        const [r, g, b] = hex(c), o = (y * w + x) * 4; rgba[o] = r; rgba[o + 1] = g; rgba[o + 2] = b; rgba[o + 3] = 255;
      }
    }
    return { w, h, px: m.p[0], py: m.p[1], rgba, metres: P.metres };
  }

  root.DeckCatch = { PAL, PIECES, render, mapFor };
})(typeof globalThis !== 'undefined' ? globalThis : this);
