/* Hidden Harbours: PEOPLE FROM PARTS, the engine.
   A look (plain fields, see fresh()) becomes a figure on rig 13's own skeleton: rig 13 builds the body, the head and the clothes from the body numbers,
   and the hooks (characterParts.widen.js) let each piece be chosen by itself. The pieces are in characterParts.hair.js, .face.js and .clothes.js, put on one table by characterParts.tables.js; this file has no lists.
   CharacterParts.make(look) gives { b, D, sk, mesh, mats } as the rig's buildOf does, so CharacterIso13.render({ build: make(look), clip, frame, dir }) draws it.
   Every face carries `slot`: the piece it belongs to. */
(function (root) {
  'use strict';
  const C = root.CharacterIso13, W = C.workings, T = root.CharacterPartsTables, lin = (x, t) => { if (x <= t[0][0]) return t[0][1]; for (let i = 0; i + 1 < t.length; i++) if (x <= t[i + 1][0]) return t[i][1] + (t[i + 1][1] - t[i][1]) * (x - t[i][0]) / (t[i + 1][0] - t[i][0]); return t[t.length - 1][1]; };
  const mean = (v) => { const c = [0, 0, 0]; for (const p of v) for (let i = 0; i < 3; i++) c[i] += p[i] / v.length; return c; };

  /* ---------------- hair: three pieces on one shell ----------------
     A piece is taken out of one of the rig's cuts (`cut`), or drawn here (`draw`), or both. The rig draws a cut as a shell round the skull and
     loose locks. rec() plays a cut on a tape: the shell's rows give each piece its own thickness (front, sides, back), and every lock goes to the piece
     it belongs to. So one shell carries all three pieces, and there is no seam where they meet. */
  function rec(cut, H) {
    const t = { mass: null, bits: [] }, put = (kind, c, args) => t.bits.push({ kind, c, args });
    const H2 = Object.assign({}, H, { mass: (rows, low, tone, yMax, lid) => { t.mass = { rows, low, tone, yMax, lid }; }, onCrown: (...a) => put('onCrown', [(a[0] + a[1]) / 2, 9, 9], a), solid: (...a) => put('solid', mean([].concat(...a[0])), a), frus: (...a) => put('frus', mean(a[0].concat(a[1])), a),
      lock: (...a) => put('lock', mean([a[0].slice(0, 3), a[1].slice(0, 3)]), a), lockX: (...a) => put('lockX', mean([a[0].slice(0, 3), a[1].slice(0, 3)]), a), lockY: (...a) => put('lockY', mean([a[0].slice(0, 3), a[1].slice(0, 3)]), a), curl: (...a) => put('curl', a[0], a), put: (...a) => put('put', [0, 9, 9], a) });
    W.HAIR13[cut](H2); return t; }
  function zoneOf(cut, bit, H) { const own = T.HAIR_ZONE[cut]; const [x, y, z] = bit.c, ax = Math.abs(x), hw = H.hwAt(1.35), zc = 1.31 + (z - H.D.eyeZ) / H.D.zs;
    if (own) { const r = own(ax / hw, y, zc, bit); if (r) return r; } if (y > 8) return 'front'; if (y > 0.02 && zc > 1.36) return 'front'; if (zc > 1.52) return y > -0.05 ? 'front' : 'back'; if (ax > 0.7 * hw && y > -0.13) return 'sides'; return 'back'; }
  function hair(H) {
    const P = H.b.parts, F = H.F, hood = H.hood, Z = { front: T.HAIR_FRONT[P.hairFront], sides: T.HAIR_SIDES[P.hairSides], back: T.HAIR_BACK[P.hairBack] }, tapes = {}, from = F.length;
    const tape = (cut) => cut ? tapes[cut] || (tapes[cut] = rec(cut, H)) : { mass: null, bits: [] };
    const mark = (n, slot) => { for (let i = n; i < F.length; i++) if (!F[i].slot) F[i].slot = slot; };
    /* the shell */
    const at = { front: 2, sides: 1, back: 3 }, sideOf = (k) => k <= 2 ? 'front' : k === 3 || k === 7 ? 'sides' : 'back', M = {};
    for (const z of ['front', 'sides', 'back']) { const p = Z[z], m = p.shell ? p.shell(H) : tape(p.cut).mass; M[z] = m && !(p.noShell) ? m : null; }
    const live = Object.values(M).filter(Boolean);
    if (live.length) { const zs = [...new Set([].concat(...live.map((m) => m.rows.map((r) => r[0]))))].sort((a, b) => a - b), off = (z, m, i) => m ? lin(z, m.rows.map((r) => [r[0], r[i]])) : 0;
      const ring = (z) => { const zc = Math.min(z, 1.522), w = off(z, M.sides, 1), f = off(z, M.front, 2), k = off(z, M.back, 3); return H.oct(0, 0, H.hz(z), H.hwAt(zc) + w, H.fAt(zc) + f, H.kAt(zc) + k, H.cAt(zc) + (w + f) * 0.25); };
      const R = zs.map(ring);
      for (let i = 0; i + 1 < R.length; i++) for (let k = 0; k < 8; k++) { const zn = sideOf(k), m = M[zn]; if (!m) continue; const lo = m.low[k], top = m.rows[m.rows.length - 1][0]; if (lo == null || zs[i + 1] <= lo + 1e-6 || zs[i] >= top - 1e-6) continue; const k2 = (k + 1) % 8, n0 = F.length; let q = [R[i][k], R[i][k2], R[i + 1][k2], R[i + 1][k]];
        if (zs[i] < lo - 1e-6) { const p = H.cutPoly(q, 2, H.hz(lo)).filter((P2) => H.cen(P2)[2] > H.hz(lo)); if (!p.length) continue; q = p[0]; }
        const mid = (zs[i] + zs[i + 1]) / 2; if (zn === 'sides' && m.yMax) { const y = m.yMax(mid), p = H.cutPoly(q, 1, y).filter((P2) => H.cen(P2)[1] < y); if (!p.length) continue; q = p[0]; }
        let own = 0; while (own + 2 < m.rows.length && mid > m.rows[own + 1][0]) own++; H.solidFace(q, m.tone(own, k)); mark(n0, 'hair_' + zn); }
      if (!H.HAT && M.front) { const n0 = F.length; H.solidFace(R[R.length - 1], M.front.lid == null ? 3 : M.front.lid); mark(n0, 'hair_front'); } }
    /* the locks */
    for (const z of ['front', 'sides', 'back']) { const p = Z[z]; if (hood && z !== 'front' && !p.withHood) continue; const n0 = F.length;
      if (p.cut && !p.noLocks) for (const bit of tape(p.cut).bits) if (zoneOf(p.cut, bit, H) === z) H[bit.kind](...bit.args);
      if (p.draw && !(hood && !p.withHood)) p.draw(H); mark(n0, 'hair_' + z); }
    /* the second colour: faces are cut on level planes, so a tip or a streak has a straight edge and a flat tone */
    const S = T.HAIR_SECOND[P.hairSecond]; if (S && S.cuts) { const zones = S.zones, list = F.splice(from), low = Math.min(...list.filter((f) => f.slot === 'hair_back' || f.slot === 'hair_sides').map((f) => Math.min(...f.v.map((p) => p[2]))), 9);
      for (const f of list) { if (zones.indexOf(f.slot) < 0) { F.push(f); continue; } let parts = [f.v]; for (const [ax, v] of S.cuts(H, low)) parts = [].concat(...parts.map((q) => H.cutPoly(q, ax, v)));
        for (const q of parts) { const same = parts.length === 1 && q.length === f.v.length, g = Object.assign({}, f, { v: q, bone: same ? f.bone : q.map(() => f.bone[0]) }); if (S.inside(H.cen(q), H, low)) g.mat = g.mat.replace('hair', 'hair2'); F.push(g); } } }
    const w = T.HAIRWEAR[P.hairWear]; if (w && w.draw && !H.HAT) { const n0 = F.length; w.draw(H); mark(n0, 'hairwear'); }
  }
  /* where the scalp takes the hair's colour, by zone: the front piece says how low the brow line is, the back piece where the nape ends, the sides what stands before and over the ear */
  function hairline(b, q) { const P = b.parts, f = T.HAIR_FRONT[P.hairFront], s = T.HAIR_SIDES[P.hairSides], k = T.HAIR_BACK[P.hairBack], L = (p) => p.line || W.HAIRLINES[p.cut] || {}, lf = L(f), lb = L(k), bare = !!f.bare;
    const HL = { zones: true, mat: 'hair', F: bare ? 9 : lf.F || 1.452, C: bare ? 9 : lf.C || 1.42, top: !bare, T: s.bare ? 9 : W.HAIR_T, E: s.bare ? 9 : q.EA, N: k.bare ? 9 : lb.N || 1.25, hi: f.bare === 'crown' ? 1.44 : 9, earFront: C.EAR.front, earBack: C.EAR.back, templeY: null, mf: f.scalp || 'hair', ms: s.scalp || 'hair', mb: k.scalp || 'hair' };
    if (f.temple) { HL.templeY = q.fEdge(q.fz(1.47)) - f.temple; } return HL; }
  function hairBound(HL, side, y) { HL.mat = side === 'back' ? HL.mb : side === 'side' ? HL.ms : HL.mf; if (side === 'top') return HL.top ? -Infinity : Infinity; if (side === 'front') return HL.F; if (side === 'corner') return HL.C; if (side === 'back') return HL.N; if (HL.templeY != null && y > HL.templeY) return Infinity; return y > HL.earFront ? HL.T : y >= HL.earBack ? HL.E : HL.N; }
  const inHair = (HL, side, y, zc) => zc >= hairBound(HL, side, y) && (side === 'top' || side === 'front' || side === 'corner' || zc <= HL.hi);

  /* ---------------- clothes: top, outer layer and bottom become the one garment the rig draws ---------------- */
  function garment(L) {
    const t = T.TOPS[L.top], full = !!t.whole, bt = full ? {} : T.BOTTOMS[L.bottom], o = T.OUTERS[full && t.noOuter ? 'none' : L.outer], g = Object.assign({}, t.gm), B = bt.gm || {}, O = o.gm;
    const back = (g.back || []).slice(), torso = g.band;
    if (!full) { for (const k of ['skirt', 'shorts', 'cropped', 'bib', 'brass', 'belt', 'bootMat', 'legMat']) if (B[k] != null) g[k] = B[k]; if (B.back) back.push(...B.back); if (g.skirt) { g.legMat = 'hose'; } g.boot = B.boot || 0.15;
      if (bt.band) { const inner = torso; g.band = (i, k) => { const m = bt.band(i, k); return m || inner(i, k); }; } }
    if (O) { if (O.sleeve) for (const k of ['sleeve', 'sleeveMat', 'cuffMat', 'hemMat']) g[k] = O[k]; if (O.collar) { g.collar = O.collar; g.collarMat = O.collarMat; }
      for (const k of ['jacket', 'hem', 'lapel', 'buttons', 'placket', 'vest', 'pfd', 'apron', 'shawl', 'pockets', 'tie']) if (O[k] != null) g[k] = O[k];
      if (O.covers) { g.stripes = false; g.pocket = false; g.bib = null; g.brass = false; g.hoodBack = O.hoodBack || false; g.band = O.band; g.belt = !!O.belt; back.length = 0; g.outerCovers = true; } if (O.back) back.push(...O.back); }
    g.back = back; g.outer = o; g.topPart = t; g.bottomPart = bt; g.seatMat = 'over'; g.legMat = g.legMat || 'over';
    if (full && !g.outerCovers) { const band0 = g.band; g.band = (i, k) => legs(band0(i, k)); for (const k of ['sleeveMat', 'cuffMat', 'hemMat', 'collarMat']) g[k] = legs(g[k]); g.back = back.map((r) => r.map(legs)); } return g; }

  /* whose face is it: the rig draws every garment in 'over'; here a bottom (or a top that is the bottom too) is in 'legs' and only the outer layer stays in 'over', so each layer keeps its own colour */
  const legs = (m) => typeof m === 'string' ? m.replace(/^over/, 'legs') : m, LOW = /^(skirt|bib|strap|pelvis|thigh_|shin_)/;
  const slotOfBody = (f, g) => { const p = f.part, m = f.mat, low = g.topPart.whole ? 'top' : 'bottom'; if (/^(boot|foot)_/.test(p)) return /^skin/.test(m) ? 'body' : /^legs/.test(m) ? low : 'footwear'; if (/^(skin|stub)/.test(m)) return p.startsWith('hand') ? 'hands' : 'body'; if (/^(legs|hose)/.test(m)) return low; if (/^over/.test(m)) return 'outer';
    if (/^knit/.test(m)) return /^(fore|hand)_/.test(p) ? 'hands' : 'neckwear'; if (/^apron/.test(m)) { const O = g.outer.gm; return !O || !g.outer.trim ? 'top' : /^(upper|fore|hand)_/.test(p) ? (O.sleeve ? 'outer' : 'top') : /^(torso|pelvis)/.test(p) ? (O.covers ? 'outer' : 'top') : p === 'collar' ? (O.collar ? 'outer' : 'top') : 'outer'; } if (/^(belt|brass)/.test(m)) return /^(bib|strap|belt|torso)/.test(p) ? low : 'outer'; return 'top'; };

  /* ---------------- the hooks ---------------- */
  const HOOK = { hair, hairline, hairBound, inHair, hats: T.HATS_DRAWN, hatRows: T.HAT_ROWS,
    nose: (b) => T.NOSES[b.parts.nose].gm, brows: (b) => { const r = T.BROWS[b.parts.brows], wide = b.parts.eyeSpacing === 'wide'; return (wide && b.eyeHeight === 'low' && r.wideLow) || (wide && r.wide) || r.cells; },
    mouth: (b, X) => T.MOUTHS[b.parts.mouth].draw(X, b),
    body: (X) => { const g = X.GM, n0 = X.F.length; if (g.topPart.draw && !(g.outer.gm && g.outer.gm.covers)) { g.topPart.draw(X); for (let i = n0; i < X.F.length; i++) X.F[i].slot = 'top'; } let n = X.F.length; if (g.bottomPart.draw) { g.bottomPart.draw(X); for (; n < X.F.length; n++) X.F[n].slot = 'bottom'; }
      n = X.F.length; if (g.outer.draw) { g.outer.draw(X); for (; n < X.F.length; n++) X.F[n].slot = 'outer'; } n = X.F.length; const w = T.NECKWEAR[X.b.parts.neckwear]; if (w.draw) { w.draw(X); for (; n < X.F.length; n++) X.F[n].slot = 'neckwear'; } },
    arm: (X) => { const g = X.GM, sl = g.outer.gm && g.outer.gm.sleeve ? g.outer : g.topPart; let n = X.F.length; if (sl.arm) { sl.arm(X); for (; n < X.F.length; n++) X.F[n].slot = sl === g.outer ? 'outer' : 'top'; } n = X.F.length; const h = T.HANDS[X.b.parts.hands]; if (h.arm) { h.arm(X); for (; n < X.F.length; n++) X.F[n].slot = 'hands'; } },
    leg: (X) => { const g = X.GM; let n = X.F.length; if (g.bottomPart.leg) { g.bottomPart.leg(X); for (; n < X.F.length; n++) X.F[n].slot = /^over/.test(X.F[n].mat) ? 'outer' : 'bottom'; } /* a long coat's foot is drawn with the leg */ n = X.F.length; const f = T.FOOTWEAR[X.b.parts.footwear]; if (f.leg) { f.leg(X); for (; n < X.F.length; n++) X.F[n].slot = 'footwear'; } },
    face: (X) => { const P = X.b.parts, tag = (n, m, slot) => { for (; n < X.F.length; n++) X.F[n].slot = slot; for (; m < X.FG.length; m++) X.FG[m].slot = slot; }; for (const k of P.details) { const n = X.F.length, m = X.FG.length; T.DETAILS[k].draw(kitFace(X)); tag(n, m, 'details'); } const n = X.F.length, m = X.FG.length; const g = T.GLASSES[P.glasses], had = new Set(X.FG); if (g.draw) { g.draw(kitFace(X)); for (let i = n; i < X.F.length; i++) X.F[i].slot = 'glasses'; for (const f of X.FG) if (!had.has(f) && !/^(eyes|brows|mouth)/.test(f.group || '')) f.slot = 'glasses'; } } };
  /* dot(mat, g, c, row, o): one pixel of the face seen from every heading that can see it. g the side (+1 the figure's right), c the column out from the nose, row down from the eye row.
     o.eye: it moves with the eye steppers. o.at: which headings (f front, n the near diagonal, a the far diagonal, s profile). o.db: how far forward it stands. */
  function kitFace(X) { const dot = (mat, g, c, row, o) => { o = o || {}; const at = o.at || 'fnas', sp = o.eye ? X.ESP : 0, dr = o.eye ? X.EH : 0, db = o.db || 0.0195, R = X.ROLES;
      if (g === 0) { if (at.indexOf('f') >= 0) X.markAt(null, mat, 'front', 180, 0, row + dr, 0, db, o.oh); if (at.indexOf('n') >= 0) { X.markAt(null, mat, 'diag', 135, -X.diagS, row + dr + X.diagUp * (o.eye ? 1 : 0), 0, db, o.oh); X.markAt(null, mat, 'diag', 225, X.diagS, row + dr + X.diagUp * (o.eye ? 1 : 0), 0, db, o.oh); } return; }
      const up = o.eye ? X.diagUp : 0; if (at.indexOf('f') >= 0) X.markAt(null, mat, 'front', 180, R.front.dx(g, c + sp), row + dr, g, db, o.oh); if (at.indexOf('n') >= 0) X.markAt(null, mat, 'diag', R.diag.yaw(g), R.diag.dx(g, c, X.diagS), row + dr + up, g, db, o.oh);
      if (at.indexOf('a') >= 0 && c <= 1) X.markAt(null, mat, 'far', R.far.yaw(g), R.far.dx(g, c, X.diagS), row + dr + up, g, db, o.oh); if (at.indexOf('s') >= 0) X.markAt(null, mat, 'side', R.side.yaw(g), R.side.dx(g, c, X.sideS), row + dr + X.sideDy, g, db, o.oh); };
    return Object.assign({ dot }, X); }

  /* ---------------- a look, made whole ---------------- */
  const SLOTS = T.SLOTS, DEF = T.PLAIN;
  function fresh(look) { const L = Object.assign({}, DEF, look || {}); L.details = [...new Set(L.details || [])].sort(); for (const k of L.details) if (!T.DETAILS[k]) throw new Error('no details called ' + k);
    for (const k of Object.keys(L)) if (!(k in DEF)) throw new Error('a look has no field called ' + k);
    for (const f of T.CLOTH_FIELDS) L[f] = T.sameCloth(f, L[f]) || L[f]; /* one cloth, one name */
    for (const [field] of T.FIELDS) if (field !== 'details' && T.optionsOf(field, true).indexOf(L[field]) < 0) throw new Error('no ' + field + ' called ' + L[field]);
    if (!C.FRAMES[L.sex][L.frame]) L.frame = T.FRAME_PAIR[L.frame] || 'average'; return L; }
  const _made = {};
  function make(look) { const L = fresh(look), key = 'p:' + JSON.stringify(L, Object.keys(L).sort()); if (_made[key]) return _made[key];
    const ks = Object.keys(_made); if (ks.length > 80) for (const k of ks) { delete _made[k]; delete W.cache[k]; }
    const ES = T.EYES[L.eyeShape], hat = L.hat, person = { headSize: L.headSize, stance: L.stance, footwear: T.FOOTWEAR[L.footwear].rig || 'auto', eyeHeight: L.eyeHeight === 'high' && hat !== 'none' && (T.HEADS[L.head].lowBrow || T.HATS[hat].lowBrim) ? 'mid' : L.eyeHeight, eyeSpacing: L.eyeSpacing, mouthHeight: L.mouthHeight }; /* on the shortest head any hat comes down to where high eyes would be, and a hat with a low brim does on every head */
    const own = (f, d) => T.clothRamp(f, L[f]) ? d : L[f];
    const n = C.normBuild({ label: 'From parts', sex: L.sex, frame: L.frame, shape: C.SEX[L.sex].shape, age: L.age, height: L.height, weight: L.weight, head: L.head, skin: L.skin, hair: L.hairCol, hairStyle: 'crop', beard: L.beard, eyes: L.eyeCol, eyeShape: L.eyeShape, garment: 'tee', bottom: 'trousers', outfit: own('outerCol', 'navy'), shirt: own('topCol', 'white'), hat, hatCol: own('hatCol', 'navy'), apronCol: own('trimCol', 'canvas') }, person);
    if (n.hat !== hat || n.head !== L.head || n.eyeShape !== L.eyeShape) throw new Error('the rig did not take ' + [hat, L.head, L.eyeShape]);
    n.parts = L; n.gm = garment(L); const D = C.dimsOf(n), sk = W.skeletonOf(D), mesh = W.meshOf(n, D, sk), mats = W.makeMats(n), g = n.gm;
    /* own ramps: the bottom, the second hair colour, knitwear, what is worn in the hair, the shoes */
    const M5 = (ramp, off) => ({ ramp, gain: W.T5.gain, bias: W.T5.bias, lo: W.T5.lo, hi: W.T5.hi, off: off || 0 }), three = (k, ramp) => { mats[k] = M5(ramp); mats[k + 'D'] = M5(ramp, -1); mats[k + 'L'] = M5(ramp, 1); }, fixed = (c) => ({ ramp: [c], fixed: true }), P = C.palettes, mix = W.mixHex, skin = P.SKINS[L.skin];
    for (const [f, m] of [['topCol', 'shirt'], ['outerCol', 'over'], ['hatCol', 'hat'], ['trimCol', 'apron']]) { const r = T.clothRamp(f, L[f]); if (r) { for (const s of ['', 'D', 'L']) if (mats[m + s]) mats[m + s] = M5(r, s === 'D' ? -1 : s === 'L' ? 1 : 0); if (m === 'shirt') mats.collar = M5(r); } }
    three('legs', T.clothRamp('bottomCol', L.bottomCol) || P.OUTFITS[L.bottomCol]); three('hair2', P.HAIRS[L.hairCol2]); three('knit', T.clothRamp('knitCol', L.knitCol) || T.KNITS[L.knitCol]); three('wear', T.clothRamp('wearCol', L.wearCol) || T.KNITS[L.wearCol]); if (T.FOOTWEAR[L.footwear].ramp && !g.bottomPart.hides) { /* waders bring their own boots, soles and all */ const r = T.FOOTWEAR[L.footwear].ramp; mats.boot = M5(r.up); mats.bootL = M5(r.up, 1); mats.sole = M5(r.sole); }
    const lum = (c) => { const v = W.hex2(c); return 0.299 * v[0] + 0.587 * v[1] + 0.114 * v[2]; };
    mats.frame = fixed(T.FRAMES[L.glassesCol]); mats.lens = fixed('#1b2126'); mats.glint = fixed(mix(skin[5], '#dfe9ea', 0.5)); mats.blush = fixed(mix(skin[3], '#cf4f3f', 0.34)); mats.freckle = fixed(mix(skin[3], skin[1], 0.62)); mats.mole = fixed(mix(skin[0], '#1c1210', 0.45)); mats.line = fixed(skin[2]); mats.scar = fixed(mix(skin[5], '#ffffff', 0.12)); mats.lips = fixed(mix(skin[2], T.LIPS[L.lipCol], L.lipCol === 'own' ? 0 : 0.7));
    /* the coloured part of an eye shows where it is darker than the skin it stands in; a light eye on a dark face was turned down before (it glows) */
    const ic = mix(P.EYES[L.eyeCol], W.INK[0], 0.18), lit = lum(ic) < lum(skin[3]) - 26; mats.iris = fixed(lit ? ic : W.INK[0]);
    /* every other eye takes the colour in its lower pixel (or, when it has only one, a hint of it), as deep as it must be to stay well darker than the skin */
    const deep = (most, by) => { let k = most, c; do { c = mix(W.INK[0], P.EYES[L.eyeCol], k); k -= 0.06; } while (k > 0 && lum(c) > lum(skin[3]) - by); return c; }; mats.eye = fixed(deep(0.66, 52)); mats.eye1 = fixed(deep(0.34, 60)); mats.pane = fixed(mix(skin[4], '#dfe9ea', lum(skin[3]) > 130 ? 0.5 : 0.26)); mats.browsoft = fixed(mix(P.HAIRS[L.hairCol][1], skin[2], 0.30));
    const faces = mesh.faces, whole = g.topPart.whole && !g.outerCovers;
    for (const f of faces) { if (!f.slot && (LOW.test(f.part) || (whole && f.part !== 'shawl'))) f.mat = legs(f.mat); if (!f.slot) { const p = f.part; f.slot = f.group ? f.group.split('.')[0] : p === 'nose' ? 'nose' : p === 'hat' || p === 'hood' ? 'hat' : p === 'beard' ? 'beard' : p === 'hair' ? 'hair_back' : p === 'face' ? 'beard' : p === 'head' || p === 'ear' ? (/^hat/.test(f.mat) ? 'hat' : /^(hair|buzz)/.test(f.mat) ? 'scalp' : /^(stub|beard|hairD)/.test(f.mat) ? (L.beard === 'none' ? 'scalp' : 'beard') : 'head') : slotOfBody(f, g); } }
    /* the colour goes in the lowest row of the dark of an eye: 'eye' under a dark pixel, 'eye1' where that row is all there is */
    const eyes = faces.filter((f) => f.pt && f.mat === 'ink' && /^eyes/.test(f.group || '')).map((f) => { const a = [f.v[1][0] - f.v[0][0], f.v[1][1] - f.v[0][1]], l = Math.hypot(...a), c = mean(f.v); return { f, id: [f.group, f.side, f.az.toFixed(3), (a[0] / l).toFixed(2), (a[1] / l).toFixed(2)].join(), z: c[2], x: (c[0] * a[0] + c[1] * a[1]) / l }; });
    for (const e of eyes) { const one = eyes.filter((q) => q.id === e.id); if (e.z < Math.min(...one.map((q) => q.z)) + 0.015) e.f.mat = one.some((q) => q !== e && Math.abs(q.x - e.x) < 0.012 && q.z > e.z + 0.015) ? 'eye' : 'eye1'; }
    const h = T.HANDS[L.hands]; if (h.mat) for (const f of faces) if (f.part.startsWith('hand_')) { f.mat = h.mat; f.slot = 'hands'; }
    return (_made[key] = W.cache[key] = { key, b: n, D, sk, mesh, mats, gm: g, look: L }); }

  W.hook(HOOK);
  root.CharacterParts = { version: 1, fresh, make, tables: T, SLOTS, render: (look, o) => C.render(Object.assign({}, o, { build: look.mesh ? look : make(look) })), clear: () => { for (const k in _made) { delete W.cache[k]; delete _made[k]; } }, hook: HOOK, garment, rec, zoneOf };
})(typeof globalThis !== 'undefined' ? globalThis : window);
