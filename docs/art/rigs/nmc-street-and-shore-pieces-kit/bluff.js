/* NINE MILE CREEK, STREET AND SHORE PIECES: THE BLUFF'S ROCK (kinds on NmcStores' builder). Load after parts.js.
   The south shore's red face (the record's asLaid bluff.nmc_south_shore: the lip at +5.65, the red face to +2.35 over 3.3 m, a talus
   apron below) in the px cliff kit's Sandstone tones. Rough AND vertical: every face is a vertical plane; the rock stands in horizontal
   beds 0.28 to 0.62 m thick, each bed split by vertical joints into blocks with ragged plans, each bed set forward or back of the one
   under it, so the face reads as near-vertical rock broken by ledges (the lit bed tops) and cracks (the joints, open to a recessed
   darker core). The show face is south (the sea), toward the camera at dir 4. No texture, no dither: tones only.
     ssBluffRock   o.k one of A B C D E (the five pieces below). The origin is the toe of the face at the middle of its width, on the
                   ground it stands on: the pivot. The rock runs back (north) from there.
       A  a wide face          4.0 m wide, 0.9 m deep, 3.3 m high, its turf lip on top
       B  a narrow face that overhangs at the top   2.6 x 0.9 x 3.3 m, turf on top
       C  a buttress, a rib standing proud of the face   1.8 x 1.3 x 3.3 m, turf on top
       D  a fallen block at the foot   1.8 x 1.2 x 1.2 m, bare
       E  a low step of the face, a ledge at its top   3.2 x 0.9 x 1.6 m, bare
     ssBluffStairFace  the rock under a lookout deck's stair (NmcShoreEstates.bluffDeck, stairs [{side S, at 0, w 1.2, zFoot -3.75}] at
                   the deck's z 0.12): a spur of the face stepping down under the flight in five ledges, each a bed or two under the
                   stringers, so the stair stands on rock all the way to the beach. In the DECK'S frame: the origin is the deck's own
                   (place it at the deck's At and Z), the lip at the deck's south edge (n -d/2), the foot 3.75 m down and 5.88 m south of
                   the lip. o.d the deck's depth (2), o.drop (3.87) and o.run (5.88) the flight's, o.w the spur's width (2.6). */
(function (root) {
  'use strict';
  const NS = root.NmcStores, SS = root.NmcStreetShore; if (!NS || !SS) throw new Error('bluff.js: load nmcStores.js and parts.js first');
  const { hsh } = NS.lib, { slab } = SS.lib, B = NS.B, K = NS.KINDS;

  /* a bedded rock mass: plan e0..e1, its face at nFront (north of it the rock runs back to nBack), z0..z1.
     o.batter: how far the face steps back over its height (m); o.over: how far the top third leans out (m); o.ledge: the bed jitter */
  function beds(C, e0, e1, nFront, nBack, z0, z1, seed, o) { o = o || {}; let z = z0, k = 0; const H = z1 - z0, tops = [];
    const tmin = o.tmin || 0.26, tmax = o.tmax || 0.85;
    while (z < z1 - 0.04) { let t = tmin + (tmax - tmin) * Math.pow(hsh(seed, k, 1), 1.4), zt = Math.min(z1, z + t); if (z1 - zt < 0.2) zt = z1;
      const h = (z - z0) / Math.max(0.01, H), over = o.over && h > 0.62 ? -o.over * (h - 0.62) / 0.38 : 0;
      const sb = (o.batter || 0) * h + over + (hsh(seed, k, 2) - 0.5) * (o.ledge == null ? 0.34 : o.ledge), nf = nFront + sb, last = zt >= z1 - 1e-9;
      // the recessed core the joints open onto
      slab(C, [e0 + 0.03, e1 - 0.03, nf + 0.16, nBack], z, last && o.ragged !== false ? zt - 0.24 : zt - 0.03, 'ssSandDeep', 'ssSandDeep', seed * 31 + k, { k: 2, jit: 0.03, tag: 'rock.core' });
      // the blocks, split by joints
      let ea = e0 + (hsh(seed, k, 3) - 0.5) * 0.1, j = 0;
      while (ea < e1 - 0.2) { let eb = ea + 0.45 + 1.7 * Math.pow(hsh(seed, k * 17 + j, 4), 1.3); if (e1 - eb < 0.5) eb = e1 + (hsh(seed, k, 5) - 0.5) * 0.1;
        const fj = (hsh(seed, k * 29 + j, 6) - 0.5) * 0.22, zb = last && o.ragged !== false ? zt - 0.2 * hsh(seed, k * 13 + j, 9) : zt;
        slab(C, [ea, eb, nf + fj, nBack], z, zb, 'ssSand', 'ssSandTop', seed * 977 + k * 41 + j, { k: 4, jit: 0.13, tag: 'rock.bed' });
        ea = eb + 0.06 + 0.03 * hsh(seed, k * 7 + j, 8); j++; }
      tops.push({ z: zt, nf }); z = zt; k++; }
    return tops; }
  /* the turf over a lip: a thin ragged mat at z, its front a little out over the rock */
  const turf = (C, e0, e1, nf, nb, z, seed) => slab(C, [e0 - 0.04, e1 + 0.04, nf - 0.07, nb], z, z + 0.1, 'ssTurf', 'ssTurf', seed, { k: 4, jit: 0.06, tag: 'rock.turf' });

  const PIECES = {
    A: { w: 4.0, d: 0.9, h: 3.3, seed: 11, batter: 0.18, turf: true, label: 'A wide face of the bluff' },
    B: { w: 2.6, d: 0.9, h: 3.3, seed: 23, batter: 0.05, over: 0.3, turf: true, label: 'A narrow face of the bluff, overhanging at its top' },
    C: { w: 1.8, d: 1.3, h: 3.3, seed: 37, batter: 0.3, turf: true, rib: true, label: 'A buttress of the bluff' },
    D: { w: 1.8, d: 1.2, h: 1.2, seed: 41, batter: 0.1, turf: false, label: 'A fallen block at the bluff’s foot' },
    E: { w: 3.2, d: 0.9, h: 1.6, seed: 53, batter: 0.12, turf: false, label: 'A low step of the bluff' },
  };
  B.ssBluffRock = function (C) { const o = C.s.o, P = PIECES[o.k || 'A'], hw = P.w / 2;
    if (P.rib) { // a rib: a narrow core proud of the face, two shoulders set back either side
      const t = beds(C, -hw * 0.55, hw * 0.55, 0, P.d, 0, P.h, P.seed, { batter: P.batter, ledge: 0.2 });
      for (const s of [-1, 1]) beds(C, s > 0 ? hw * 0.45 : -hw, s > 0 ? hw : -hw * 0.45, 0.45, P.d, 0, P.h - 0.35, P.seed + (s > 0 ? 5 : 9), { batter: 0.15 });
      if (P.turf) { turf(C, -hw * 0.55, hw * 0.55, t[t.length - 1].nf, P.d, P.h, P.seed + 3); for (const s of [-1, 1]) turf(C, s > 0 ? hw * 0.45 : -hw, s > 0 ? hw : -hw * 0.45, 0.55, P.d, P.h - 0.35, P.seed + 7 + s); }
    } else { const t = beds(C, -hw, hw, 0, P.d, 0, P.h, P.seed, { batter: P.batter, over: P.over });
      if (P.turf) turf(C, -hw, hw, Math.min(...t.slice(-2).map(q => q.nf)), P.d, P.h, P.seed + 3); }
    C.dims = { w: P.w, d: P.d, h: P.h + (P.turf ? 0.1 : 0), floor: 0 }; };
  K.ssBluffRock = { label: 'A piece of the bluff’s rock face', foot: [-2, 2, 0, 1.6] };

  B.ssBluffStairFace = function (C) { const o = C.s.o, d = o.d || 2, drop = o.drop || 3.87, run = o.run || 5.88, w = o.w || 2.6, hw = w / 2, zTop = 0.12, nLip = -d / 2;
    const zBeach = zTop - drop, stairZ = (n) => zTop - drop * ((nLip - n) / run), STEPS = 5;
    // the bank behind the lip, to the deck's edge: a block of the face with its turf
    const t0 = beds(C, -hw, hw, nLip - 0.15, nLip + 0.9, zBeach, 0, 71, { batter: 0, ledge: 0.16, tmin: 0.4, tmax: 0.9, ragged: false }); turf(C, -hw, hw, nLip - 0.18, nLip + 0.9, 0, 72);
    void t0;
    for (let k = 0; k < STEPS; k++) { const nA = nLip - run * (k + 1) / STEPS, nB = nLip - run * k / STEPS + 0.1;  // step k: from its front (south) back under the one above
      const top = Math.min(-0.15, stairZ(nA) - 0.26 - 0.1 * hsh(73, k, 1)); if (top - zBeach < 0.2) continue;
      const wk = hw - 0.08 * k + 0.1 * (hsh(73, k, 2) - 0.5);
      beds(C, -wk, wk, nA + (k === STEPS - 1 ? 0.25 : 0), nB, zBeach, top, 80 + k * 7, { batter: 0.06, ledge: 0.12, tmin: 0.45, tmax: 0.95, ragged: false }); }
    C.dims = { w, d: run + d / 2, h: drop, floor: zBeach, lipN: nLip, footN: nLip - run, zFoot: zBeach }; };
  K.ssBluffStairFace = { label: 'The rock under a lookout deck’s stair', foot: [-1.3, 1.3, -6.88, -0.1] };
  root.NmcStreetShore.BLUFF = PIECES;
})(typeof globalThis !== 'undefined' ? globalThis : this);
