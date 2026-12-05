/* BUOY MARKS: one pot-buoy paint scheme per fisher, so no two fishers' gear reads alike, drawn at the deck-loop kit's buoy size.

   THE MARK. Three coats, top to bottom as the deck-loop buoy wears them (deck-loop-kit/Art/buoyIsoRig.js): the spindle and
   ball top in `top`, the upper half of the egg float in `sec`, the lower half in `pri`. On the water the same mark is the pot
   float's two coats (pot-float-kit/potFloatRig.js, PotFloatPaint): body = pri, band = sec.

   KEPT, NOT REPAINTED. The eight schemes the deck-loop kit registers (and BoatOwnerContentTests holds one owner each) are
   carried over verbatim, but for SideDragger, recoloured by the owner's ruling of 12-05 (it was the player's two colours
   the other way round); so is the player's own default (GameConfig PlayerPotFloatColour / PlayerPotFloatBandColour). Only the
   fishers who have no mark of their own get a new one: Monique Landry at St Peters (whose boat-owner row in the open St Peters
   pot-boat work borrows Leo Arsenault's LobsterBoat scheme, and whose float body there is the player's yellow), Basil Samson
   (St Peters licence #2, no gear yet) and Armand Chiasson (the arrival skipper, whose row borrows Marie Gallant's CapeIslander).
   Every new scheme is checked against all the others and against the player's by check-kit.cjs.

   THE PICTURE. The deck-loop buoy's own cell, 10 x 32 px with the ground point at (5, 30) under the keel, and its own
   silhouette row for row (ball top, spindle, egg float, keel toggle), but in flat stepped tones: each row of the lathed body
   takes a lit step on the left, the coat itself in the middle and a shaded step on the right (the key is upper-left), from the
   rig's own five-step ramp arithmetic (rampOf). No dither, no ring, no outline.

   Exposes globalThis.BuoyMarks = { W, H, PX, PY, SCHEMES, FISHERS, PLAYER, rampOf, render(key) -> { w, h, px, py, rgba } }. */
(function (root) {
  'use strict';
  const W = 10, H = 32, PX = 5, PY = 30;

  // the deck-loop kit's eight registered schemes, verbatim (deck-loop-kit/Art/buoyIsoRig.js SCHEMES)
  const SCHEMES = {
    Dory:          { pri: '#74543a', sec: '#d8c8a0', top: '#b5403a', source: 'deck-loop kit' },
    Punt:          { pri: '#2ba39a', sec: '#eef0ea', top: '#e0b13a', source: 'deck-loop kit' },
    CapeIslander:  { pri: '#7fa08c', sec: '#2a3b52', top: '#eef0ea', source: 'deck-loop kit' },
    LobsterBoat:   { pri: '#b5403a', sec: '#eef0ea', top: '#1d2226', source: 'deck-loop kit' },
    // SideDragger recoloured by the owner's ruling of 12-05: the deck-loop kit's rust / yellow / navy was the player's two colours
    // the other way round. Now blue / cream / black, distinct from every scheme and the player's (the deck-loop kit still holds the old colours)
    SideDragger:   { pri: '#3a6ea5', sec: '#d8c8a0', top: '#1d2226', source: 'deck-loop kit, recoloured (owner ruling 12-05)', was: { pri: '#9c4a3c', sec: '#e0b13a', top: '#2a3b52' } },
    SternTrawler:  { pri: '#4a5a66', sec: '#e0862e', top: '#eef0ea', source: 'deck-loop kit' },
    CoastalPacket: { pri: '#9c2f24', sec: '#4e7d52', top: '#e0d8c4', source: 'deck-loop kit' },
    Tanker:        { pri: '#8a8f94', sec: '#9c2f24', top: '#1d2226', source: 'deck-loop kit' },
    // new: one each for the fishers who had no mark of their own
    StPetersRose:  { pri: '#cf4f7c', sec: '#eef0ea', top: '#5a3d78', source: 'new (this kit)' },   // pink float, white band, purple top
    SamsonLime:    { pri: '#8cbf3f', sec: '#1d2226', top: '#e0862e', source: 'new (this kit)' },   // green-lime float, black band, orange top
    ChiassonPurple: { pri: '#6a4c93', sec: '#eef0ea', top: '#b5403a', source: 'new (this kit)' },  // purple float, white band, red top
    // the player's own default, for the comparison (GameConfig: body yellow, band rust; the stick tip is the band)
    Player:        { pri: '#e0b13a', sec: '#9c4a3c', top: '#9c4a3c', source: 'GameConfig (the player)' },
  };

  // every fisher who works pots (and every owner who holds a mark), where they fish, what holds their mark today, and the mark
  // this kit draws for them. `old` is the scheme key or colours the data holds now; `scheme` is the mark drawn.
  const FISHERS = [
    { id: 'owner.arsenault_leo', name: 'Leo Arsenault', harbour: 'Nine Mile Creek', lobster: true, scheme: 'LobsterBoat',
      old: 'BuoyScheme LobsterBoat; pot-day float body green (0.2, 0.6, 0.35) with the shared navy band' },
    { id: 'owner.doiron_yvette', name: 'Yvette Doiron', harbour: 'Nine Mile Creek', lobster: true, scheme: 'CoastalPacket',
      old: 'BuoyScheme CoastalPacket; pot-day float body red (0.86, 0.2, 0.16) with the shared navy band' },
    { id: 'owner.gallant_marie', name: 'Marie Gallant', harbour: 'Nine Mile Creek', lobster: true, scheme: 'CapeIslander',
      old: 'BuoyScheme CapeIslander; pot-day float body blue (0.2, 0.45, 0.85) with the shared navy band' },
    { id: 'owner.macdonald_ross', name: 'Ross MacDonald', harbour: 'Nine Mile Creek', lobster: true, scheme: 'SternTrawler',
      old: 'BuoyScheme SternTrawler; no pot day yet' },
    { id: 'owner.campbell_hughie', name: 'Hughie Campbell', harbour: 'Nine Mile Creek', lobster: true, scheme: 'SideDragger',
      old: 'BuoyScheme SideDragger (rust / yellow / navy: the player\u2019s colours swapped); no pot day yet' },
    { id: 'owner.landry_monique', name: 'Monique Landry', harbour: 'St Peters', lobster: true, scheme: 'StPetersRose',
      old: 'none on main; the open St Peters pot-boat work gives her BuoyScheme LobsterBoat (Leo Arsenault’s) and a float body (0.95, 0.72, 0.12), the player’s yellow' },
    { id: 'npc.basil_samson', name: 'Basil Samson', harbour: 'St Peters', lobster: true, scheme: 'SamsonLime',
      old: 'none (licence #2 in the licence design; no boat, no gear, no owner row)' },
    { id: 'owner.bernard_celeste', name: 'Celeste Bernard', harbour: 'Nine Mile Creek', lobster: false, scheme: 'Tanker',
      old: 'BuoyScheme Tanker (rock crab, her skiff)' },
    { id: 'owner.boudreau_alma', name: 'Alma Boudreau', harbour: 'Nine Mile Creek', lobster: false, scheme: 'Dory', old: 'BuoyScheme Dory' },
    { id: 'owner.peters_dan', name: 'Dan Peters', harbour: 'Nine Mile Creek', lobster: false, scheme: 'Punt', old: 'BuoyScheme Punt' },
    { id: 'owner.chiasson_armand', name: 'Armand Chiasson', harbour: 'St Peters (the arrival skipper)', lobster: false, scheme: 'ChiassonPurple',
      old: 'BuoyScheme CapeIslander (Marie Gallant’s), on Data/Boats/Skippers/StPetersArrivalSkipper.asset' },
  ];
  const PLAYER = 'Player';

  // the rig's ramp arithmetic (buoyIsoRig.js rampOf): deep, shade, coat, lit, top
  const clamp = (v) => Math.max(0, Math.min(255, Math.round(v)));
  const hx = (n) => clamp(n).toString(16).padStart(2, '0');
  const rgbOf = (h) => [parseInt(h.slice(1, 3), 16), parseInt(h.slice(3, 5), 16), parseInt(h.slice(5, 7), 16)];
  function rampOf(h) { const [r, g, b] = rgbOf(h), f = (m, l) => '#' + hx(r * m + l) + hx(g * m + l) + hx(b * m + l);
    return [f(0.42, -6), f(0.62, -2), h, f(1.14, 10), f(1.30, 26)]; }

  // the deck-loop buoy's silhouette, row by row: [first col, last col, part]
  const ROWS = [];
  const put = (y0, y1, x0, x1, part) => { for (let y = y0; y <= y1; y++) ROWS[y] = [x0, x1, part]; };
  put(0, 0, 4, 5, 'top'); put(1, 1, 3, 6, 'top'); put(2, 2, 4, 5, 'top');        // ball top
  put(3, 12, 4, 5, 'top');                                                     // spindle
  put(13, 13, 3, 6, 'sec'); put(14, 14, 2, 7, 'sec'); put(15, 16, 1, 8, 'sec'); put(17, 21, 0, 9, 'sec');   // egg float, upper coat
  put(22, 24, 1, 8, 'pri'); put(25, 25, 2, 7, 'pri'); put(26, 26, 3, 6, 'pri');  // egg float, lower coat (widest row is the upper coat's)
  put(27, 27, 4, 5, 'keel'); put(28, 30, 3, 6, 'keel');                        // keel toggle
  const KEEL = ['#161b1f', '#222a2f', '#313b41', '#455158', '#5a6a72'];         // buoyIsoRig.js DARK, the toggle's iron

  function render(key) {
    const S = SCHEMES[key]; if (!S) throw new Error('no scheme ' + key);
    const rgba = new Uint8Array(W * H * 4);
    for (let y = 0; y < H; y++) {
      const R = ROWS[y]; if (!R) continue;
      const [x0, x1, part] = R, ramp = part === 'keel' ? KEEL : rampOf(S[part]), cx = (x0 + x1 + 1) / 2, r = (x1 - x0 + 1) / 2;
      for (let x = x0; x <= x1; x++) {
        const q = (x + 0.5 - cx) / r;
        let k = q < -0.45 ? 3 : q > 0.45 ? 1 : 2;                               // lit left, coat, shaded right
        if (part === 'sec' && y === 13) k = 3;                                  // the float's shoulder faces the sky
        if (part === 'pri' && y === 26) k = 1;                                  // its foot faces the deck
        const [cr, cg, cb] = rgbOf(ramp[k]), o = (y * W + x) * 4; rgba[o] = cr; rgba[o + 1] = cg; rgba[o + 2] = cb; rgba[o + 3] = 255;
      }
    }
    return { w: W, h: H, px: PX, py: PY, rgba };
  }
  root.BuoyMarks = { W, H, PX, PY, SCHEMES, FISHERS, PLAYER, rampOf, rgbOf, render };
})(typeof globalThis !== 'undefined' ? globalThis : this);
