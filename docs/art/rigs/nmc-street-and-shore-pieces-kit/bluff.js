/* NINE MILE CREEK, STREET AND SHORE PIECES: THE BLUFF'S ROCK (kinds on NmcStores' builder). Load after parts.js.
   The south shore's red face (the record's asLaid bluff.nmc_south_shore: the lip at +5.65, the red face to +2.35 over 3.3 m, a talus
   apron below) in the shore rock sheets' sandstone tones (Assets/_Project/Art/Sprites/Shore/RockPx, *_sandstone). Natural fractured
   sandstone, rough AND vertical, never coursed like a wall:
     columns   the face stands in upright columns of varied width (0.3 to 1.2 m), split by vertical cracks of varied width (some shut,
               some open to the dark rock behind, some open to the sky at the top), each column set forward or back of its neighbours
     tops      every column ends at its own height, some with a narrower tooth on top, the columns at the ends lower: the top edge is
               jagged and notched and the sides step down, so no straight edge runs longer than a column
     ledges    a few bedding planes run wavy across the face and break off: a column parts at a bed or runs past it, so the ledges are
               irregular and discontinuous; where the rock above steps back its lit top shows, where it leans out it overhangs
     turf      a thin mat on each column top, overhanging by its own amount (some none); its edge is a light turf tone, so turf and rock
               part by tone alone, with no dark line between
   Every rock face is a vertical plane: the faces are vertical and the tops level, so the face reads as near-vertical rock broken by
   ledges and cracks. The show face is south (the sea), toward the camera at dir 4. No texture, no dither: tones only.
     ssBluffRock   o.k one of A B C D E (the five pieces below). The origin is the toe of the face at the middle of its width, on the
                   ground it stands on: the pivot. The rock runs back (north) from there.
       A  a wide face          4.0 m wide, 0.9 m deep, 3.3 m high, turf on top
       B  a narrow face that overhangs at the top   2.6 x 0.9 x 3.3 m, turf on top
       C  a buttress, a rib standing proud of the face   1.8 x 1.3 x 3.3 m, turf on top
       D  a fallen block at the foot   1.8 x 1.2 x 1.2 m, bare
       E  a low step of the face, a ledge at its top   3.2 x 0.9 x 1.6 m, bare
     ssBluffStairFace  the rock under a lookout deck's stair (NmcShoreEstates.bluffDeck, stairs [{side S, at 0, w 1.2, zFoot -3.75}] at
                   the deck's z 0.12): a spur of the face stepping down under the flight in five ledges, each kept under the stringers,
                   so the stair stands on rock all the way to the beach. In the DECK'S frame: the origin is the deck's own (place it at
                   the deck's At and Z), the lip at the deck's south edge (n -d/2), the foot 3.75 m down and 5.88 m south of the lip.
                   o.d the deck's depth (2), o.drop (3.87) and o.run (5.88) the flight's, o.w the spur's width (2.6). */
(function (root) {
  'use strict';
  const NS = root.NmcStores, SS = root.NmcStreetShore; if (!NS || !SS) throw new Error('bluff.js: load nmcStores.js and parts.js first');
  const { hsh, F } = NS.lib, { slab, convex } = SS.lib, B = NS.B, K = NS.KINDS;
  /* one block of rock: a vertical prism (its faces vertical planes) whose face is fractured to a prow, so it reads as two or three
     planes, one turned to the light and one away, never one flat slab; its top a tilted plane (tilt: metres of rise per metre east), so
     no ledge runs level. plan e0..e1, its face at nf, back to nb, from z0 to z1 at its middle. Returns the top's height at its ends. */
  function block(C, e0, e1, nf, nb, z0, z1, mat, top, seed, tag, tilt) { const w = e1 - e0, mid = (e0 + e1) / 2, tz = (e) => z1 + (tilt || 0) * (e - mid);
    const P = [[e0, nf + (hsh(seed, 1, 1) - 0.3) * 0.12], [e1, nf + (hsh(seed, 1, 2) - 0.3) * 0.12]], np = 1 + (w > 0.75 && hsh(seed, 1, 3) < 0.5 ? 1 : 0);
    for (let k = 0; k < np; k++) { const f = np === 1 ? 0.22 + 0.56 * hsh(seed, 2, k) : (k ? 0.58 + 0.25 * hsh(seed, 2, k) : 0.17 + 0.25 * hsh(seed, 2, k));
      P.push([e0 + w * f, nf - (0.12 + 0.22 * hsh(seed, 3, k)) * Math.min(1, w / 0.6)]); }
    P.push([e1 - 0.02 * hsh(seed, 4, 1), nb], [e0 + 0.02 * hsh(seed, 4, 2), nb]);
    const Hh = convex(P);
    F(C, Hh.map(q => [q[0], q[1], tz(q[0])]), top || mat, { tag: tag + '.top' });
    for (let i = 0; i < Hh.length; i++) { const a = Hh[i], b = Hh[(i + 1) % Hh.length]; F(C, [[a[0], a[1], z0], [b[0], b[1], z0], [b[0], b[1], tz(b[0])], [a[0], a[1], tz(a[0])]], mat, { tag }); }
    return [tz(e0), tz(e1)]; }

  /* a fractured face: plan e0..e1, its toe at nFront (north of it the rock runs back to nBack), from z0 up to at most z0 + H.
     Columns of varied width; each column parts at some of the wavy bedding planes (its own choice, so the ledges break off) and each
     block it parts into may split again by a short vertical joint, so the joints run one, two or all the beds, never a regular course.
     o.batter  how far the face steps back over its height (m)      o.over    how far the top leans out (m)
     o.setback(e)  a column's own set-back by where it stands (the rib's shoulders)      o.cap(e)  the highest a column may stand
     o.taper   how much lower the end columns stand (0..1 of H)     o.teeth   false: no tooth on any top     o.jog  column-to-column jog (m)
     o.topMat  the ramp of the block tops (default ssSandTop)
     Returns the columns: [{ e0, e1, top, lo, nf, tooth }] for the turf (top the highest point of its top, lo the lowest). */
  function cliff(C, e0, e1, nFront, nBack, z0, H, seed, o) { o = o || {};
    const beds = o.beds || Math.max(1, Math.round(H / 0.75)), topMin = o.topMin == null ? 0.8 : o.topMin, taper = o.taper == null ? 0.24 : o.taper, topMat = o.topMat || 'ssSandTop';
    const bedZ = (b, e) => z0 + H * (b / (beds + 1)) + 0.14 * Math.sin(e * 2.3 + seed * 0.7 + b * 2.3) + (hsh(seed, b, 31) - 0.5) * 0.16;
    const cols = [];
    // the rock behind the open cracks, dark, a thin plate at the back and kept low, so the cracks open to the sky at the top
    slab(C, [e0 + 0.06, e1 - 0.06, nBack - 0.12, nBack], z0, z0 + H * (o.coreTop || 0.62), 'ssSandDeep', 'ssSandDeep', seed * 31, { k: 2, jit: 0.03, tag: 'rock.core' });
    let e = e0 + (hsh(seed, 0, 2) - 0.5) * 0.06, i = 0;
    while (e < e1 - 0.12) {
      let eb = e + (o.wMin || 0.34) + (o.wVar || 1.0) * Math.pow(hsh(seed, i, 3), 1.2); if (e1 - eb < 0.32) eb = e1 + (hsh(seed, i, 4) - 0.5) * 0.06;
      const mid = (e + eb) / 2, u = (mid - e0) / (e1 - e0), endDrop = taper * Math.pow(Math.max(0, Math.abs(2 * u - 1) - 0.5) / 0.5, 1.4);
      let top = z0 + H * (1 - endDrop) * (topMin + (1 - topMin) * hsh(seed, i, 5)); if (o.cap) top = Math.min(top, o.cap(mid));
      if (top - z0 < 0.2) { e = eb + 0.05; i++; continue; }
      const set = (o.setback ? o.setback(mid) : 0) + (hsh(seed, i, 6) - 0.5) * (o.jog == null ? 0.26 : o.jog);
      const cuts = [z0]; for (let b = 1; b <= beds; b++) { const zb = bedZ(b, mid) + (hsh(seed, i * 5 + b, 20) - 0.5) * 0.18; if (zb > z0 + 0.22 && zb < top - 0.22 && hsh(seed, i * 7 + b, 7) < (o.breakP || 0.62)) cuts.push(zb); }
      cuts.push(top);
      let acc = 0, nf = nFront, ends = [top, top], last = null;
      for (let c = 0; c + 1 < cuts.length; c++) { const za = c ? cuts[c] - 0.04 : cuts[c], zb = cuts[c + 1], h = (cuts[c] - z0) / H, isTop = c + 2 === cuts.length;
        if (c) { const r = hsh(seed, i * 11 + c, 8); acc += r < 0.68 ? 0.06 + 0.18 * hsh(seed, i * 11 + c, 9) : -(0.04 + 0.1 * hsh(seed, i * 11 + c, 10)); }
        const over = o.over && h > 0.55 ? -o.over * (h - 0.55) / 0.45 : 0, ja = (hsh(seed, i * 13 + c, 11) - 0.5) * 0.16, jb = (hsh(seed, i * 13 + c, 12) - 0.5) * 0.16;
        nf = nFront + set + (o.batter || 0) * h + over + acc;
        const tilt = (hsh(seed, i * 17 + c, 21) - 0.5) * (isTop ? 0.5 : 0.36), a0 = e + ja, a1 = eb + jb, sd = seed * 977 + i * 41 + c;
        // a short joint: this block alone parts in two (its own set-back each side)
        if (a1 - a0 > 0.62 && hsh(seed, i * 19 + c, 22) < 0.4) { const f = a0 + (a1 - a0) * (0.36 + 0.28 * hsh(seed, i * 19 + c, 23)), g = 0.07 + 0.03 * hsh(seed, i * 19 + c, 24), d2 = (hsh(seed, i * 19 + c, 25) - 0.4) * 0.16;
          const ra = block(C, a0, f - g / 2, nf, nBack, za, zb, 'ssSand', topMat, sd, 'rock.col', tilt), rb = block(C, f + g / 2, a1, nf + d2, nBack, za, zb + (hsh(sd, 5, 5) - 0.5) * 0.12, 'ssSand', topMat, sd + 7, 'rock.col', -tilt * 0.6);
          if (isTop) ends = [ra[0], rb[1]]; }
        else { const r = block(C, a0, a1, nf, nBack, za, zb, 'ssSand', topMat, sd, 'rock.col', tilt); if (isTop) ends = r; }
        last = { a0, a1 }; }
      const hi = Math.max(top, ...ends), lo = Math.min(top, ...ends);
      // a narrower tooth on some tops: the notched edge
      if (o.teeth !== false && eb - e > 0.42 && hsh(seed, i, 13) < 0.5) { const tw = (eb - e) * (0.35 + 0.3 * hsh(seed, i, 14)), te = e + (eb - e - tw) * hsh(seed, i, 15), th = 0.14 + 0.3 * hsh(seed, i, 16);
        const nt = nf + 0.06 + 0.14 * hsh(seed, i, 17), r = block(C, te, te + tw, nt, nBack, lo - 0.04, hi + th, 'ssSand', topMat, seed * 577 + i, 'rock.tooth', (hsh(seed, i, 26) - 0.5) * 0.5);
        cols.push({ e0: last.a0, e1: last.a1, top: hi, lo, nf, tooth: { e0: te, e1: te + tw, top: Math.max(...r), lo: Math.min(...r), nf: nt } }); }
      else cols.push({ e0: last.a0, e1: last.a1, top: hi, lo, nf });
      e = eb + (hsh(seed, i, 18) < 0.45 ? 0 : 0.07 + 0.07 * hsh(seed, i, 19)); i++; }   // an open crack is two pixels or more
    return cols; }
  /* the turf: a thin mat on each column top, each overhanging by its own amount (none to 0.1 m), its edge in a light turf tone so turf
     and rock part by tone alone */
  function turf(C, cols, nBack, seed) { cols.forEach((c, i) => { const ov = hsh(seed, i, 1) < 0.3 ? -0.05 : 0.1 * hsh(seed, i, 2), t = 0.06 + 0.06 * hsh(seed, i, 3);
    if (c.tooth) slab(C, [c.e0 - 0.02, c.e1 + 0.02, c.nf - ov, nBack], c.lo - 0.02, c.top + 0.04, 'ssTurfSide', 'ssTurf', seed * 7 + i, { k: 3, jit: 0.05, tag: 'rock.turf' });
    const q = c.tooth || c; slab(C, [q.e0 - 0.03, q.e1 + 0.03, q.nf - ov, nBack], q.lo - 0.02, q.top + t, 'ssTurfSide', 'ssTurf', seed * 13 + i, { k: 3, jit: 0.05, tag: 'rock.turf' }); }); }

  const PIECES = {
    A: { w: 4.0, d: 0.9, h: 3.3, seed: 11, batter: 0.16, turf: true, label: 'A wide face of the bluff' },
    B: { w: 2.6, d: 0.9, h: 3.3, seed: 23, batter: 0.04, over: 0.3, turf: true, label: 'A narrow face of the bluff, overhanging at its top' },
    C: { w: 1.8, d: 1.3, h: 3.3, seed: 37, batter: 0.22, turf: true, rib: true, label: 'A buttress of the bluff' },
    D: { w: 1.8, d: 1.2, h: 1.2, seed: 41, batter: 0.08, turf: false, block: true, label: 'A fallen block at the bluff’s foot' },
    E: { w: 3.2, d: 0.9, h: 1.6, seed: 53, batter: 0.1, turf: false, label: 'A low step of the bluff' },
  };
  B.ssBluffRock = function (C) { const o = C.s.o, P = PIECES[o.k || 'A'], hw = P.w / 2; let cols;
    if (P.rib) cols = cliff(C, -hw, hw, 0, P.d, 0, P.h, P.seed, { batter: P.batter, taper: 0.1, setback: (e) => Math.abs(e) < hw * 0.5 ? 0 : 0.45, cap: (e) => Math.abs(e) < hw * 0.5 ? P.h : P.h - 0.4 });
    else if (P.block) { cols = [];   // a fallen block: a few big fractured pieces lying together, their tops tipped, one chip in front
      block(C, -0.9, 0.3, 0.05, 1.1, 0, 1.0, 'ssSand', 'ssSandTop', P.seed, 'rock.block', 0.22);
      block(C, -0.72, -0.12, 0.28, 1.0, 0.9, 1.16, 'ssSand', 'ssSandTop', P.seed + 1, 'rock.block', -0.16);
      block(C, 0.22, 0.9, 0.3, 1.2, 0, 0.72, 'ssSand', 'ssSandTop', P.seed + 2, 'rock.block', -0.34);
      block(C, -0.45, 0.08, -0.12, 0.3, 0, 0.34, 'ssSand', 'ssSandTop', P.seed + 3, 'rock.block', 0.4);
      block(C, 0.5, 0.86, 0.02, 0.4, 0, 0.22, 'ssSand', 'ssSandTop', P.seed + 4, 'rock.block', -0.3); }
    else cols = cliff(C, -hw, hw, 0, P.d, 0, P.h, P.seed, { batter: P.batter, over: P.over, taper: P.h < 2 ? 0.3 : 0.24 });
    if (P.turf) turf(C, cols, P.d, P.seed + 3);
    C.dims = { w: P.w, d: P.d, h: P.h + (P.turf ? 0.1 : 0), floor: 0 }; };
  K.ssBluffRock = { label: 'A piece of the bluff’s rock face', foot: [-2, 2, 0, 1.6] };

  B.ssBluffStairFace = function (C) { const o = C.s.o, d = o.d || 2, drop = o.drop || 3.87, run = o.run || 5.88, w = o.w || 2.6, hw = w / 2, zTop = 0.12, nLip = -d / 2;
    const zBeach = zTop - drop, stairZ = (n) => zTop - drop * ((nLip - n) / run), STEPS = 5;
    // the bank behind the lip, to the deck's edge, its turf at the deck's ground (z 0)
    const bank = cliff(C, -hw, hw, nLip - 0.15, nLip + 0.9, zBeach, -zBeach, 71, { batter: 0, taper: 0.12, topMin: 0.97, teeth: false, jog: 0.16, cap: () => 0 });
    turf(C, bank, nLip + 0.9, 72);
    for (let k = 0; k < STEPS; k++) { const nA = nLip - run * (k + 1) / STEPS, nB = nLip - run * k / STEPS + 0.1;   // step k: from its front (south) back under the one above
      const top = Math.min(-0.15, stairZ(nA) - 0.26 - 0.1 * hsh(73, k, 1)); if (top - zBeach < 0.2) continue;
      const wk = hw - 0.08 * k + 0.1 * (hsh(73, k, 2) - 0.5);
      cliff(C, -wk, wk, nA + (k === STEPS - 1 ? 0.25 : 0), nB, zBeach, top - zBeach, 80 + k * 7, { batter: 0.05, taper: 0.35, topMin: 0.86, teeth: false, jog: 0.2, cap: () => top, topMat: 'ssSand' }); }
    C.dims = { w, d: run + d / 2, h: drop, floor: zBeach, lipN: nLip, footN: nLip - run, zFoot: zBeach }; };
  K.ssBluffStairFace = { label: 'The rock under a lookout deck’s stair', foot: [-1.3, 1.3, -6.88, -0.1] };
  root.NmcStreetShore.BLUFF = PIECES;
})(typeof globalThis !== 'undefined' ? globalThis : this);
