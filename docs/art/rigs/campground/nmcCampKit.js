/* NINE MILE CREEK, KEY SCENES: THE CAMPGROUND (campground/nmcCampKit.js): Loop A's trailers, the brook loop's tents, the pool and the
   court (globalThis.NmcCampKit). The campground record names this file and it was not in the repository; it is written here from the
   record's own rows (each row's options, its name, the way it faces, its door lamp and its reach box). Twelve kinds on NmcStores'
   builder: load plaza-stores/nmcStores.js first. Plan metres (e east, n north, z up), the origin on the piece's centre on the ground,
   drawn through the fixed camera (orthographic, 40 deg, looking north, 32 px = 1 m) on CoastalPass.light and relit from any
   WeatherSky.at() sky. No dither, no keyline: an edge is the next face one tone down.
   A trailer stands with its hitch east and its door, door lamp and awning south; the record turns the west row round (dir 0).
     boxCamper   { body classic|short|long|vnose, paint avocado|teal|burgundy|sky|butter|mint, mat (the awning's cloth) }
     fifthWheel  { paint charcoal|gold, mat }          popup      { canvas, stripe burg|tealS }
     cabinTent   { fly, wall }                         dome       { fly, size family }          ridgeTent { canvas }
     tarp        { fly } a dining fly on six poles     tentPad    { w, d, g [SW, SE, NE, NW ground below the pad's top] }
     campChairs  { n, r, a0, mats } n folding chairs on a ring of radius r about the fire, the first at a0, each facing in
     cooler      { m }                                 poolArea . tennisCourt
   Cloth, by name: canvasT tan . canvasB blue . canvasG green . flyR red . flyO orange . flyY yellow . flyGr grey . flyP purple.
   NmcCampKit.gameplay(kind, o) is each piece's foot, collider, sort line, lights and anchors, from the same dimensions the model draws. */
(function (root) {
  'use strict';
  const NS = root.NmcStores; if (!NS) throw new Error('nmcCampKit.js: load nmcStores.js first');
  const { md, hsh, TEX, F, box, flat, stick, cyl, fbox, lamp } = NS.lib, B = NS.B, K = NS.KINDS, fl = Math.floor, PI = Math.PI;
  const WARM = '#ffcf86', COURT = '#f6f0dc', POOLC = '#8fe0ff', DOORC = '#ffc774';      // incandescent, the court's warm-white incandescent floods, the pool's old sealed lamp as it shows through the water, incandescent
  const PATIO = { colours: ['#ff5a4d', '#ffd24a', '#59c96b', '#4d9bff'], spacing: 0.45, drop: 0.12 };      // the pool house's string of coloured bulbs: its repeating colours, metres a bulb, how far under the eave it hangs

  // ---- ramps, dark to light; a name already in the table is left as it is -------------------------------------------------------------------
  const GRAVEL = { cell: 0.19, dark: 0.2 };      // a tent pad's gravel: patch size in metres, the share of darker patches
  const RAMPS = {
    canvasT: ['#6b5a3e', '#84704e', '#9d8760', '#b49e75', '#c8b48c', '#d9c8a4'], canvasB: ['#1f3550', '#294566', '#35577d', '#446a93', '#567ea8', '#6c93bb'],
    canvasG: ['#27402b', '#335237', '#406445', '#4f7754', '#608a65', '#749d78'], flyR: ['#5c1a17', '#78221d', '#942c25', '#ae3a30', '#c44d40', '#d66657'],
    flyO: ['#7a3a12', '#984a17', '#b55c1e', '#cd712b', '#df8940', '#eca35d'], flyY: ['#7c6514', '#987d1a', '#b39523', '#caac33', '#dcc14e', '#ead572'],
    flyGr: ['#4f5557', '#63696b', '#787e80', '#8d9395', '#a2a7a8', '#b6bbbb'], flyP: ['#3b2552', '#4c3069', '#5e3d80', '#724d96', '#8760aa', '#9d78bc'],
    campCream: ['#857c66', '#9f957d', '#b7ad94', '#cdc3aa', '#dfd6be', '#ece5d0'], campWhite: ['#868b8c', '#a0a5a5', '#b9bdbc', '#cfd2d0', '#e0e3df', '#eeefea'],
    campAvocado: ['#343c18', '#444e20', '#556129', '#677534', '#7a8942', '#8f9d54'], campTeal: ['#103c40', '#174f54', '#1f6369', '#2a787e', '#398e93', '#4ea4a8'],
    campBurg: ['#3e1119', '#531722', '#691f2c', '#7f2937', '#943645', '#a84756'], campSky: ['#3d5f7c', '#4d7494', '#5f89aa', '#739ebd', '#8ab2cd', '#a4c5db'],
    campButter: ['#857338', '#a08b46', '#b9a256', '#ceb869', '#dfcb81', '#ecdc9d'], campMint: ['#4a7461', '#5b8a74', '#6e9f87', '#83b39a', '#9bc5ae', '#b5d6c3'],
    campChar: ['#1f2225', '#292d31', '#34393e', '#40464c', '#4d545b', '#5b636b'], campGold: ['#6d4f12', '#886418', '#a37a20', '#bb902c', '#cfa640', '#dfbc5c'],
    campNavy: ['#141d30', '#1b2740', '#233352', '#2d4065', '#394f79', '#48608d'], campBrown: ['#3a2a1d', '#4b3726', '#5d4530', '#6f543b', '#826447', '#957555'],
    campAlu: ['#5c6266', '#70777b', '#858c90', '#9aa1a4', '#afb5b7', '#c3c8c9'], campTyre: ['#1c1d1f', '#232527', '#2b2d30', '#343639', '#3d4043', '#484b4e'],
    campIn: ['#2a2622', '#35302b', '#413b35', '#4d4740', '#5a534b', '#676057'], campMesh: ['#55584f', '#696c62', '#7d8075', '#919488', '#a5a79b', '#b8baae'],
    campGravel: ['#5d5a52', '#716e65', '#858279', '#99968c', '#aca9a0', '#bebbb2'], campTimber: ['#3f3323', '#51422e', '#64523a', '#776347', '#8a7555', '#9d8864'],
    poolW: ['#1b6f86', '#23869d', '#2e9db3', '#3db3c6', '#55c6d5', '#74d6e1'], poolDeep: ['#134f6d', '#196383', '#207898', '#2a8dab', '#37a1bc', '#4ab4ca'],
    poolTile: ['#3d6f86', '#4c849b', '#5d99af', '#71adc1', '#89c0d0', '#a4d1dd'], poolCope: ['#8b887c', '#a3a094', '#bab7ab', '#cfccc0', '#e0ddd2', '#eeebe2'],
    poolDeck: ['#77756c', '#8c8a80', '#a19f95', '#b5b3a9', '#c8c6bc', '#d9d7ce'], courtB: ['#234a70', '#2c5c88', '#376f9f', '#4582b4', '#5796c6', '#6daad5'],
    courtG: ['#234f36', '#2c6143', '#377451', '#448760', '#539a71', '#66ad84'], courtBlack: ['#17191b', '#1e2123', '#26292c', '#2f3336', '#393d41', '#44494d'], courtFence: ['#5d686b', '#6b7679', '#7a8588', '#8a9497', '#9aa3a6', '#aab2b5'],
    campRoofG: ['#22352e', '#2b443a', '#365347', '#426355', '#4f7464', '#5d8574'], campClap: ['#868a85', '#9fa39d', '#b8bcb5', '#ced1ca', '#dfe1da', '#edeee8'],
  };
  for (const k in RAMPS) if (!NS.RAMP[k]) NS.RAMP[k] = RAMPS[k];
  const TEXS = {
    campSide: (u, v) => md(v, 0.19) < 0.03 ? -1 : 0,                                              // a trailer's ribbed skin
    campAwn: (u) => md(u, 0.56) < 0.28 ? 0 : 1,                                                   // an awning's broad stripes
    campSeam: (u, v) => md(u, 0.9) < 0.035 ? -1 : 0,                                              // a tent's sewn panels
    campClap: (u, v) => md(v, 0.15) < 0.03 ? -1 : 0,
    campShingle: (u, v) => { const r = fl(v / 0.2), uo = u + (r & 1) * 0.16; if (md(v, 0.2) < 0.035) return -1; const h = hsh(fl(uo / 0.32), r, 301); return h > 0.86 ? 1 : h < 0.2 ? -1 : 0; },
    campGravel: (u, v) => hsh(fl(u / GRAVEL.cell), fl(v / GRAVEL.cell), 302) < GRAVEL.dark ? -1 : 0,      // two tones, in patches of a cell (6 x 4 px) or more
    campDeck: (u, v) => (md(u, 1.5) < 0.03 || md(v, 1.5) < 0.03) ? -1 : 0,                        // a broom-finished slab's joints
    campTile: (u, v) => (md(u, 0.3) < 0.035 || md(v, 0.3) < 0.035) ? 1 : 0,
    campPicket: (u, v) => md(u, 0.19) < 0.075 ? -2 : 0,                                           // pickets with the light between them
    campPlank: (u, v) => md(v, 0.2) < 0.03 ? -1 : 0,
  };
  for (const k in TEXS) if (!TEX[k]) TEX[k] = TEXS[k];
  const mat = (m, d) => NS.RAMP[m] ? m : d;

  // ---- builders ---------------------------------------------------------------------------------------------------------------------------
  // a face of a box (e0, e1, n0, n1): M(u, z, off) with u running so that the face winds outward
  const face = (k, Q) => k === 'S' ? (u, z, off) => [u, Q.n0 - off, z] : k === 'N' ? (u, z, off) => [-u, Q.n1 + off, z] : k === 'E' ? (u, z, off) => [Q.e1 + off, u, z] : (u, z, off) => [Q.e0 - off, -u, z];
  // a cloth or a thin sheet: its top and, a hair under it, its shaded underside
  function sheet(C, pts, m, o) { o = o || {}; F(C, pts, m, { tag: o.tag, tex: o.tex || null, uv: o.uv || null, b: o.b || 0, em: o.em });
    if (!o.noUnder) F(C, pts.slice().reverse().map(p => [p[0], p[1], p[2] - 0.03]), o.under || m, { tag: o.tag, b: -2 }); }
  // a prism on any plan polygon (wound anticlockwise from above), z0 to z1
  function prism(C, P, z0, z1, m, o) { o = o || {}; for (let i = 0; i < P.length; i++) { const a = P[i], b = P[(i + 1) % P.length]; F(C, [[a[0], a[1], z0], [b[0], b[1], z0], [b[0], b[1], z1], [a[0], a[1], z1]], m, { tag: o.tag, b: o.b || 0, em: o.em }); }
    if (!o.noTop) F(C, P.map(p => [p[0], p[1], z1]), o.top || m, { tag: o.tag, b: o.topB != null ? o.topB : (o.b || 0), em: o.em }); }
  // a wheel on an east-west axle line: a tyre and its hub, its outer face at n looking along sgn (-1 south, 1 north)
  function wheel(C, e, n, sgn, r, w) { const k = 10, ring = (rr, nn) => { const Q = []; for (let i = 0; i < k; i++) { const a = (i + 0.5) / k * 2 * PI; Q.push([e + Math.cos(a) * rr * sgn * -1, nn, r + Math.sin(a) * rr]); } return Q; };
    const A = ring(r, n), Bq = ring(r, n - sgn * w); F(C, A, 'campTyre', { tag: 'wheel.tyre' }); for (let i = 0; i < k; i++) { const j = (i + 1) % k; F(C, [A[j], A[i], Bq[i], Bq[j]], 'campTyre', { tag: 'wheel.tread', b: -1 }); }
    F(C, ring(r * 0.52, n + sgn * 0.012), 'campAlu', { tag: 'wheel.hub', b: 1 }); }
  // a window on a face: glass that lights after dark, a bright corner, an aluminium frame
  function win(C, M, u0, u1, z0, z1, fm) { const em = 'win:' + (C.win++); fm = fm || 'campAlu';
    F(C, [M(u0, z0, 0.02), M(u1, z0, 0.02), M(u1, z1, 0.02), M(u0, z1, 0.02)], 'glass', { tag: 'win.glass', em });
    if (z1 - z0 > 0.4 && u1 - u0 > 0.5) F(C, [M(u0 + 0.06, z1 - 0.3, 0.025), M(u0 + 0.3, z1 - 0.3, 0.025), M(u0 + 0.1, z1 - 0.07, 0.025)], 'glassHi', { tag: 'win.glass', em });
    for (const [a, b, c, d] of [[u0 - 0.05, u0, z0 - 0.05, z1 + 0.05], [u1, u1 + 0.05, z0 - 0.05, z1 + 0.05], [u0, u1, z1, z1 + 0.05], [u0, u1, z0 - 0.05, z0]]) fbox(C, M, a, b, c, d, 0, 0.035, fm, { tag: 'win.frame' }); }
  // a porch lamp on a face: a small shade on the wall and the light it throws on the step
  function porchLamp(C, M, u, z, reach) { fbox(C, M, u - 0.08, u + 0.08, z - 0.05, z + 0.09, 0, 0.1, 'campAlu', { tag: 'lamp.shade' });
    F(C, [M(u - 0.06, z - 0.04, 0.105), M(u + 0.06, z - 0.04, 0.105), M(u + 0.06, z + 0.05, 0.105), M(u - 0.06, z + 0.05, 0.105)], 'glassHi', { tag: 'lamp.glass', em: 'win:lamp' });
    const p = M(u, z, reach); lamp(C, p[0], p[1], p[2], WARM, 0.55, 3.2); return p; }
  // an awning off a south wall: the cloth from its roller down to the front bar, a valance, two arms back to the wall's foot
  function awning(C, e0, e1, n, z, out, drop, m, zFoot) { const nf = n - out, zf = z - drop;
    sheet(C, [[e0, nf, zf], [e1, nf, zf], [e1, n, z], [e0, n, z]], m, { tag: 'awning.cloth', tex: TEX.campAwn, uv: [[e0, 0], [e1, 0], [e1, out], [e0, out]] });
    F(C, [[e0, nf, zf - 0.18], [e1, nf, zf - 0.18], [e1, nf, zf], [e0, nf, zf]], m, { tag: 'awning.valance', tex: TEX.campAwn, uv: [[e0, 0], [e1, 0], [e1, 0.18], [e0, 0.18]], b: -1 });
    stick(C, [e0, n - 0.02, z + 0.03], [e1, n - 0.02, z + 0.03], 0.09, 'campAlu', { tag: 'awning.roller' });
    for (const e of [e0 + 0.04, e1 - 0.04]) { stick(C, [e, nf + 0.02, zf - 0.02], [e, n - 0.02, zFoot], 0.045, 'campAlu', { tag: 'awning.arm' }); stick(C, [e, nf + 0.02, zf - 0.02], [e, n - 0.02, z - 0.1], 0.04, 'campAlu', { tag: 'awning.arm' }); } }
  // the A-frame east of a body: two rails to the coupler, a jack with its foot, two gas bottles
  function tongue(C, e, hw, z, len, bottles) { for (const s of [-1, 1]) stick(C, [e - 0.1, s * hw * 0.55, z], [e + len, 0, z], 0.08, 'campChar', { tag: 'hitch.rail' });
    box(C, e + len - 0.06, e + len + 0.14, -0.07, 0.07, z - 0.05, z + 0.07, 'campAlu', { tag: 'hitch.coupler' }); cyl(C, e + len - 0.3, 0, 0.035, 0.04, z + 0.5, 6, 'campAlu', { tag: 'hitch.jack' }); box(C, e + len - 0.42, e + len - 0.18, -0.12, 0.12, 0, 0.04, 'campTimber', { tag: 'hitch.block' });
    if (bottles) for (const s of [-1, 1]) cyl(C, e + 0.32, s * 0.19, 0.16, z + 0.04, z + 0.56, 8, 'campWhite', { tag: 'hitch.bottle' }); }
  // a door on a south face with a small light in it, a grab rail, a lamp over it and a folding step under it
  function camperDoor(C, Q, eD, z0, h, m, zLamp, steps) { const M = face('S', Q), w = 0.66;
    fbox(C, M, eD - w / 2, eD + w / 2, z0, z0 + h, 0, 0.03, m, { tag: 'door.leaf' }); for (const [a, b, c, d] of [[eD - w / 2 - 0.04, eD - w / 2, z0, z0 + h + 0.04], [eD + w / 2, eD + w / 2 + 0.04, z0, z0 + h + 0.04], [eD - w / 2, eD + w / 2, z0 + h, z0 + h + 0.04]]) fbox(C, M, a, b, c, d, 0, 0.045, 'campAlu', { tag: 'door.frame' });
    win(C, (u, z, off) => M(u, z, off + 0.03), eD - 0.17, eD + 0.17, z0 + h - 0.72, z0 + h - 0.22); fbox(C, M, eD + w / 2 - 0.12, eD + w / 2 - 0.07, z0 + 0.8, z0 + 0.95, 0.03, 0.07, 'campAlu', { tag: 'door.handle' });
    fbox(C, M, eD + w / 2 + 0.12, eD + w / 2 + 0.16, z0 + 0.5, z0 + 1.3, 0.02, 0.07, 'campAlu', { tag: 'door.grab' });
    for (let k = 0; k < steps; k++) { const zs = z0 - (k + 1) * (z0 / (steps + 1)); box(C, eD - 0.34, eD + 0.34, Q.n0 - 0.26 * (k + 1), Q.n0 - 0.26 * k, zs - 0.04, zs, 'campAlu', { tag: 'door.step', topB: 1 }); }
    return porchLamp(C, M, eD, zLamp, 0.47); }

  // ---- the trailers' paint: the body, the band below the belt, the stripe on the belt ---------------------------------------------------------
  const PAINT = { avocado: ['campCream', 'campAvocado', 'campGold'], teal: ['campWhite', 'campTeal', 'campNavy'], burgundy: ['campWhite', 'campBurg', 'campGold'], sky: ['campWhite', 'campSky', 'campNavy'],
    butter: ['campCream', 'campButter', 'campBrown'], mint: ['campWhite', 'campMint', 'campTeal'], charcoal: ['campWhite', 'campChar', 'campAlu'], gold: ['campCream', 'campGold', 'campBrown'] };
  const BODY = { classic: { L: 8.2, axles: 2 }, short: { L: 6.2, axles: 1 }, long: { L: 9.4, axles: 2 }, vnose: { L: 7.0, axles: 1, nose: 0.85 } };
  // ---- dimensions: one table, read by the models and by gameplay ------------------------------------------------------------------------------
  const DIM = {
    boxCamper: (o) => { const b = BODY[o.body] || BODY.classic, hw = 1.2; return { L: b.L, hw, axles: b.axles, nose: b.nose || 0, zf: 0.55, zt: 3.0, eD: 1 - b.L / 4, zLamp: 2.6, tongue: 1.25 }; },
    fifthWheel: () => ({ L: 10.4, hw: 1.25, e0: -5.2, eNeck: 2.7, e1: 5.2, zf: 0.62, zNeck: 1.72, zt: 3.35, eD: 1.95, zLamp: 2.9 }),
    popup: () => ({ L: 3.6, hw: 1.0, bunk: 1.35, zf: 0.45, zBox: 1.12, zt: 2.3, eD: 0.17, zLamp: 1.9, tongue: 1.1 }),
    cabinTent: () => ({ hw: 1.8, hd: 1.5, wall: 1.65, peak: 2.3, porch: 0.95 }),
    dome: (o) => o.size === 'family' ? { r: 1.5, h: 1.8 } : { r: 1.05, h: 1.25 },
    ridgeTent: () => ({ hw: 1.2, hd: 1.5, wall: 0.3, peak: 1.8 }),
    tarp: () => ({ hw: 1.8, hd: 1.8, eave: 1.95, ridge: 2.5 }),
    tentPad: (o) => ({ hw: (+o.w || 4) / 2, hd: (+o.d || 4) / 2, t: 0.14, g: Array.isArray(o.g) && o.g.length === 4 ? o.g.map(Number) : [-0.08, -0.08, -0.08, -0.08] }),
    campChairs: (o) => { const n = Math.max(1, Math.min(6, Math.round(+o.n || 2))), r = +o.r || 1.4, a0 = +o.a0 || 0, step = 0.95, seats = []; for (let k = 0; k < n; k++) { const a = a0 + k * step; seats.push({ a, e: Math.cos(a) * r, n: Math.sin(a) * r }); } return { n, r, a0, step, seats, half: 0.3 }; },
    cooler: () => ({ hw: 0.36, hd: 0.21, h: 0.4 }),
    poolArea: () => ({ e0: -9, e1: 9, n0: -6.4, n1: 8.4, deck: 0.12, pool: { e0: -4.9, e1: 4.9, n0: -4.6, n1: 1.4 }, wade: { e: -7.0, n: 0.9, r: 1.55 }, house: { e0: -5.5, e1: 5.5, n0: 3.8, n1: 8.4, H: 2.6, p: 0.5 }, doors: [-3.6, 3.6], fence: 1.2, gate: { n0: -2.0, n1: -0.9 } }),
    tennisCourt: () => ({ hw: 8.25, hd: 16, cw: 5.485, cl: 11.885, sw: 4.115, sl: 6.4, fence: 3, gate: { n0: -0.6, n1: 0.6 }, poles: [[-1, -1], [1, -1], [-1, 1], [1, 1]].map(s => ({ e: s[0] * 8.0, n: s[1] * 7.5, head: s[0] * 6.9, pool: s[0] * 4.95 })), zLight: 6.6 }),
  };

  // ---- a box camper: a ribbed body two tones over its belt, the door and the awning south, the hitch east -----------------------------------
  B.boxCamper = (C) => { const o = C.s.o, D = DIM.boxCamper(o), [bm, pm, sm] = PAINT[o.paint] || PAINT.avocado, am = mat(o.mat, 'canvasT'), { L, hw, zf, zt } = D, e0 = -L / 2, e1 = L / 2, zb = zf + 0.72, Q = { e0, e1, n0: -hw, n1: hw };
    const noE = D.nose ? { noE: true } : {};
    box(C, e0, e1, -hw, hw, zf, zb, pm, Object.assign({ tag: 'camper.band', tex: TEX.campSide, noTop: true, bot: true }, noE)); box(C, e0, e1, -hw, hw, zb, zb + 0.12, sm, Object.assign({ tag: 'camper.stripe', noTop: true }, noE));
    box(C, e0, e1, -hw, hw, zb + 0.12, zt, bm, Object.assign({ tag: 'camper.body', tex: TEX.campSide, noTop: true }, noE)); box(C, e0 + 0.06, e1 - 0.06, -hw + 0.06, hw - 0.06, zt, zt + 0.07, 'campWhite', { tag: 'camper.roof', topB: 1 }); flat(C, e0, e1, -hw, hw, zt, 'campWhite', { tag: 'camper.roof' });
    if (D.nose) { const en = e1 + D.nose; for (const [z0, z1, m] of [[zf, zb, pm], [zb, zb + 0.12, sm], [zb + 0.12, zt, bm]]) { F(C, [[e1, -hw, z0], [en, 0, z0], [en, 0, z1], [e1, -hw, z1]], m, { tag: 'camper.nose' }); F(C, [[en, 0, z0], [e1, hw, z0], [e1, hw, z1], [en, 0, z1]], m, { tag: 'camper.nose' }); }
      F(C, [[e1, -hw, zt], [en, 0, zt], [e1, hw, zt]], 'campWhite', { tag: 'camper.roof' }); }
    box(C, -0.75, 0.05, -0.38, 0.38, zt + 0.07, zt + 0.33, 'campWhite', { tag: 'camper.air', b: -1 }); box(C, e0 + 1.1, e0 + 1.5, -0.2, 0.2, zt + 0.07, zt + 0.17, 'campAlu', { tag: 'camper.vent' });
    const S = face('S', Q), N = face('N', Q), E = face('E', Q), W = face('W', Q), zw0 = zb + 0.3, zw1 = zt - 0.42;
    win(C, S, e0 + 0.5, e0 + 1.7, zw0, zw1); if (L > 7.5) win(C, S, D.eD - 2.3, D.eD - 1.3, zw0, zw1); win(C, S, D.eD + 0.75, Math.min(e1 - 0.45, D.eD + 1.95), zw0, zw1);
    win(C, N, -e1 + 0.6, -e1 + 1.9, zw0, zw1); win(C, N, -0.6, 0.6, zw0 + 0.25, zw1); win(C, N, -e0 - 1.7, -e0 - 0.6, zw0, zw1); win(C, W, -0.7, 0.7, zw0, zw1); if (!D.nose) win(C, E, -0.8, 0.8, zw0, zw1);
    fbox(C, N, -e0 - 2.6, -e0 - 2.0, zf + 0.1, zf + 0.6, 0, 0.02, 'campAlu', { tag: 'camper.hatch' }); fbox(C, S, e1 - 1.0, e1 - 0.4, zf + 0.1, zf + 0.6, 0, 0.02, 'campAlu', { tag: 'camper.hatch' });
    camperDoor(C, Q, D.eD, zf, 1.9, bm, D.zLamp, 2); awning(C, e0 + 0.3, D.eD - 0.55, -hw, zt - 0.2, 1.9, 0.45, am, zf + 0.25);
    const ax = D.axles === 2 ? [-1.0, -0.2] : [-0.6]; for (const a of ax) for (const s of [-1, 1]) wheel(C, a - 0.1, s * (hw - 0.02), s, 0.36, 0.24);
    for (const a of ax) for (const s of [-1, 1]) box(C, a - 0.56, a + 0.36, s > 0 ? hw : -hw - 0.04, s > 0 ? hw + 0.04 : -hw, 0.72, 0.8, pm, { tag: 'camper.fender', b: -1 });
    box(C, e0 - 0.12, e0, -hw + 0.1, hw - 0.1, zf - 0.02, zf + 0.1, 'campAlu', { tag: 'camper.bumper' }); for (const e of [e0 + 0.35, e1 - 0.35]) for (const n of [-hw + 0.15, hw - 0.15]) cyl(C, e, n, 0.035, 0, zf, 6, 'campAlu', { tag: 'camper.jack', noTop: true });
    tongue(C, e1 + D.nose, hw, zf - 0.06, D.tongue, true); };

  // ---- a fifth-wheel: a long tall body, its nose raised over the truck's bed on a pin and two legs, a slide-out on its road side --------------
  B.fifthWheel = (C) => { const o = C.s.o, D = DIM.fifthWheel(o), [bm, pm, sm] = PAINT[o.paint] || PAINT.charcoal, am = mat(o.mat, 'canvasB'), { hw, e0, e1, eNeck, zf, zNeck, zt } = D, zb = zf + 0.85, Q = { e0, e1: eNeck, n0: -hw, n1: hw }, QN = { e0: eNeck, e1, n0: -hw, n1: hw };
    box(C, e0, eNeck, -hw, hw, zf, zb, pm, { tag: 'camper.band', tex: TEX.campSide, noTop: true, bot: true }); box(C, e0, e1, -hw, hw, zNeck, zNeck + 0.12, sm, { tag: 'camper.stripe', noTop: true, bot: true });
    box(C, e0, eNeck, -hw, hw, zb, zNeck, bm, { tag: 'camper.body', tex: TEX.campSide, noTop: true }); box(C, e0, e1 - 0.5, -hw, hw, zNeck + 0.12, zt, bm, { tag: 'camper.body', tex: TEX.campSide, noTop: true, noE: true });
    // the cap: the nose slopes back to the roof
    const ec = e1 - 0.5, zc = zNeck + 0.75; F(C, [[ec, -hw, zNeck + 0.12], [e1, -hw, zNeck + 0.12], [e1, -hw, zc], [ec, -hw, zt]], pm, { tag: 'camper.cap' }); F(C, [[e1, hw, zNeck + 0.12], [ec, hw, zNeck + 0.12], [ec, hw, zt], [e1, hw, zc]], pm, { tag: 'camper.cap' });
    F(C, [[e1, -hw, zNeck + 0.12], [e1, hw, zNeck + 0.12], [e1, hw, zc], [e1, -hw, zc]], pm, { tag: 'camper.cap' }); F(C, [[e1, -hw, zc], [e1, hw, zc], [ec, hw, zt], [ec, -hw, zt]], pm, { tag: 'camper.cap', b: 1 });
    flat(C, e0, ec, -hw, hw, zt, 'campWhite', { tag: 'camper.roof' }); box(C, e0 + 0.06, ec - 0.06, -hw + 0.06, hw - 0.06, zt, zt + 0.07, 'campWhite', { tag: 'camper.roof', topB: 1 });
    for (const e of [-2.4, 1.0]) box(C, e - 0.4, e + 0.4, -0.38, 0.38, zt + 0.07, zt + 0.33, 'campWhite', { tag: 'camper.air', b: -1 });
    box(C, eNeck + 0.9, eNeck + 1.3, -0.2, 0.2, zNeck - 0.35, zNeck, 'campChar', { tag: 'hitch.pin' }); for (const s of [-1, 1]) { cyl(C, eNeck - 0.25, s * (hw - 0.2), 0.05, 0.04, zf, 6, 'campAlu', { tag: 'hitch.leg', noTop: true }); box(C, eNeck - 0.4, eNeck - 0.1, s * (hw - 0.2) - 0.15, s * (hw - 0.2) + 0.15, 0, 0.04, 'campTimber', { tag: 'hitch.block' }); }
    const S = face('S', Q), N = face('N', Q), W = face('W', Q), SN = face('S', QN), NN = face('N', QN), zw0 = zb + 0.3, zw1 = zt - 0.5;
    win(C, S, e0 + 0.6, e0 + 2.2, zw0, zw1); win(C, S, -1.9, -0.5, zw0, zw1); win(C, S, 0.1, 1.2, zw0 + 0.3, zw1); win(C, SN, eNeck + 0.5, eNeck + 1.6, zNeck + 0.55, zt - 0.45); win(C, NN, -ec + 0.3, -eNeck - 0.5, zNeck + 0.55, zt - 0.45); win(C, W, -0.8, 0.8, zw0, zw1);
    // the slide-out on the north side: a room pushed out, its own window
    const so = { e0: -3.4, e1: 0.2, n0: hw, n1: hw + 0.55 }; box(C, so.e0, so.e1, so.n0, so.n1, zb + 0.05, zt - 0.3, bm, { tag: 'camper.slide', tex: TEX.campSide, noS: true, bot: true, topB: 1 }); win(C, face('N', so), -so.e1 + 0.5, -so.e0 - 0.5, zw0, zw1 - 0.1);
    win(C, N, -eNeck + 0.4, -eNeck + 1.3, zw0, zw1); win(C, N, -e0 - 1.4, -e0 - 0.5, zw0 + 0.3, zw1);
    camperDoor(C, Q, D.eD, zf, 1.95, bm, D.zLamp, 3); awning(C, D.eD - 3.9, D.eD - 0.6, -hw, zt - 0.22, 2.1, 0.5, am, zf + 0.3);
    for (const a of [-3.0, -2.15]) for (const s of [-1, 1]) wheel(C, a, s * (hw - 0.02), s, 0.38, 0.25);
    for (const s of [-1, 1]) box(C, -3.5, -1.65, s > 0 ? hw : -hw - 0.04, s > 0 ? hw + 0.04 : -hw, 0.76, 0.84, pm, { tag: 'camper.fender', b: -1 });
    box(C, e0 - 0.12, e0, -hw + 0.1, hw - 0.1, zf - 0.02, zf + 0.1, 'campAlu', { tag: 'camper.bumper' }); for (const n of [-hw + 0.15, hw - 0.15]) cyl(C, e0 + 0.35, n, 0.035, 0, zf, 6, 'campAlu', { tag: 'camper.jack', noTop: true }); };

  // ---- a pop-up tent trailer: a low box, a hard roof raised on four posts, canvas walls, a canvas bunk out each end --------------------------
  B.popup = (C) => { const o = C.s.o, D = DIM.popup(o), cm = mat(o.canvas, 'canvasT'), sm = o.stripe === 'tealS' ? 'campTeal' : 'campBurg', { L, hw, bunk, zf, zBox, zt } = D, e0 = -L / 2, e1 = L / 2, Q = { e0, e1, n0: -hw, n1: hw };
    box(C, e0, e1, -hw, hw, zf, zBox - 0.2, 'campCream', { tag: 'camper.body', tex: TEX.campSide, noTop: true, bot: true }); box(C, e0, e1, -hw, hw, zBox - 0.2, zBox - 0.08, sm, { tag: 'camper.stripe', noTop: true }); box(C, e0, e1, -hw, hw, zBox - 0.08, zBox, 'campCream', { tag: 'camper.body', topB: 1 });
    const iw = hw - 0.06, QC = { e0: e0 + 0.06, e1: e1 - 0.06, n0: -iw, n1: iw }; box(C, QC.e0, QC.e1, -iw, iw, zBox, zt - 0.14, cm, { tag: 'tent.wall', tex: TEX.campSeam, noTop: true });
    box(C, e0 - 0.04, e1 + 0.04, -hw - 0.04, hw + 0.04, zt - 0.14, zt, 'campWhite', { tag: 'camper.roof', topB: 1, bot: true }); box(C, -0.3, 0.3, -0.3, 0.3, zt, zt + 0.08, 'campAlu', { tag: 'camper.vent' });
    // the bunks: a bed slid out on two struts, the canvas over it falling from the roof to its end
    for (const s of [-1, 1]) { const a = s * (L / 2), b = s * (L / 2 + bunk), zb = zBox + 0.05, ze = zb + 0.72, zr = zt - 0.14, lo = Math.min(a, b), hi = Math.max(a, b);
      box(C, lo, hi, -iw, iw, zb - 0.08, zb, 'campAlu', { tag: 'bunk.bed', bot: true }); for (const n of [-iw + 0.1, iw - 0.1]) stick(C, [b - s * 0.1, n, zb - 0.08], [a, n, zf + 0.1], 0.04, 'campAlu', { tag: 'bunk.strut' });
      const P = (n) => [[a, n, zb], [b, n, zb], [b, n, ze], [a, n, zr]]; F(C, s > 0 ? P(-iw) : P(-iw).reverse().map((p, i, A) => A[A.length - 1 - i]).reverse(), cm, { tag: 'tent.bunk', tex: TEX.campSeam, uv: P(-iw).map(p => [p[0], p[2]]) });
      const Sf = s > 0 ? P(-iw) : [[b, -iw, zb], [a, -iw, zb], [a, -iw, zr], [b, -iw, ze]], Nf = s > 0 ? [[b, iw, zb], [a, iw, zb], [a, iw, zr], [b, iw, ze]] : [[a, iw, zb], [b, iw, zb], [b, iw, ze], [a, iw, zr]];
      F(C, Sf, cm, { tag: 'tent.bunk' }); F(C, Nf, cm, { tag: 'tent.bunk' }); const top = [[a, -iw, zr], [b, -iw, ze], [b, iw, ze], [a, iw, zr]]; F(C, s > 0 ? top : top.slice().reverse(), cm, { tag: 'tent.bunk', b: 1 });
      const end = [[b, -iw, zb], [b, iw, zb], [b, iw, ze], [b, -iw, ze]]; F(C, s > 0 ? end : end.slice().reverse(), cm, { tag: 'tent.bunk', tex: TEX.campSeam, uv: [[-iw, zb], [iw, zb], [iw, ze], [-iw, ze]] });
      const em = 'win:' + (C.win++), ms = [[lo + 0.25, -iw - 0.012, zb + 0.14], [hi - 0.25, -iw - 0.012, zb + 0.14], [hi - 0.25, -iw - 0.012, zb + 0.5], [lo + 0.25, -iw - 0.012, zb + 0.5]]; F(C, ms, 'campMesh', { tag: 'win.mesh', em }); F(C, ms.map(p => [p[0], -p[1], p[2]]).reverse(), 'campMesh', { tag: 'win.mesh', em }); }
    const S = face('S', QC), N = face('N', QC); for (const [a, b] of [[e0 + 0.3, D.eD - 0.6], [D.eD + 0.6, e1 - 0.3]]) { const em = 'win:' + (C.win++); F(C, [S(a, zBox + 0.22, 0.012), S(b, zBox + 0.22, 0.012), S(b, zt - 0.34, 0.012), S(a, zt - 0.34, 0.012)], 'campMesh', { tag: 'win.mesh', em }); }
    { const em = 'win:' + (C.win++); F(C, [N(e0 + 0.4, zBox + 0.22, 0.012), N(e1 - 0.4, zBox + 0.22, 0.012), N(e1 - 0.4, zt - 0.34, 0.012), N(e0 + 0.4, zt - 0.34, 0.012)], 'campMesh', { tag: 'win.mesh', em }); }
    // the door: a low panel in the box and a canvas half over it; the lamp on the roof's edge
    const M = face('S', Q); fbox(C, M, D.eD - 0.3, D.eD + 0.3, zf, zBox, 0, 0.03, 'campWhite', { tag: 'door.leaf' }); fbox(C, (u, z, off) => S(u, z, off), D.eD - 0.3, D.eD + 0.3, zBox, zt - 0.2, 0, 0.02, cm, { tag: 'door.leaf', b: -1 });
    box(C, D.eD - 0.32, D.eD + 0.32, -hw - 0.28, -hw, zf - 0.24, zf - 0.2, 'campAlu', { tag: 'door.step', topB: 1 }); porchLamp(C, (u, z, off) => [u, -hw - 0.04 - off, z], D.eD, D.zLamp + 0.24, 0.43);
    awning(C, e0 + 0.1, D.eD - 0.45, -hw - 0.04, zt - 0.04, 1.5, 0.35, cm, zf + 0.2);
    for (const s of [-1, 1]) wheel(C, -0.1, s * (hw + 0.2), s, 0.3, 0.2); for (const s of [-1, 1]) box(C, -0.5, 0.3, s > 0 ? hw : -hw - 0.24, s > 0 ? hw + 0.24 : -hw, 0.62, 0.68, 'campCream', { tag: 'camper.fender', b: -1 });
    for (const e of [e0 + 0.2, e1 - 0.2]) for (const n of [-hw + 0.12, hw - 0.12]) cyl(C, e, n, 0.03, 0, zf, 6, 'campAlu', { tag: 'camper.jack', noTop: true });
    tongue(C, e1, hw, zf - 0.04, bunk + D.tongue, false); };

  // ---- a family cabin tent: upright walls, a fly hipped over them, a porch fly on two poles over the zipped door ------------------------------
  B.cabinTent = (C) => { const o = C.s.o, D = DIM.cabinTent(o), fm = mat(o.fly, 'flyR'), wm = mat(o.wall, 'canvasT'), { hw, hd, wall, peak, porch } = D, Q = { e0: -hw, e1: hw, n0: -hd, n1: hd };
    box(C, -hw, hw, -hd, hd, 0, wall, wm, { tag: 'tent.wall', tex: TEX.campSeam, noTop: true }); const ov = 0.14, r = hw - hd * 0.75, zE = wall - 0.04;
    const A = [-r, 0, peak], Bq = [r, 0, peak], c = [[-hw - ov, -hd - ov, zE], [hw + ov, -hd - ov, zE], [hw + ov, hd + ov, zE], [-hw - ov, hd + ov, zE]];
    F(C, [c[0], c[1], Bq, A], fm, { tag: 'tent.fly', tex: TEX.campSeam, uv: [[-hw, 0], [hw, 0], [r, 2], [-r, 2]] }); F(C, [c[2], c[3], A, Bq], fm, { tag: 'tent.fly' }); F(C, [c[1], c[2], Bq], fm, { tag: 'tent.fly' }); F(C, [c[3], c[0], A], fm, { tag: 'tent.fly' });
    const S = face('S', Q), E = face('E', Q), W = face('W', Q), N = face('N', Q);
    // the door: a zipped panel with a mesh light in it that glows when the lantern is on inside
    fbox(C, S, -0.5, 0.5, 0.06, wall - 0.2, 0, 0.015, wm, { tag: 'tent.door', b: -1 }); { const em = 'win:' + (C.win++); F(C, [S(-0.34, 0.75, 0.02), S(0.34, 0.75, 0.02), S(0.34, wall - 0.34, 0.02), S(-0.34, wall - 0.34, 0.02)], 'campMesh', { tag: 'tent.mesh', em }); }
    for (const [M, a, b] of [[S, -hw + 0.3, -0.85], [S, 0.85, hw - 0.3], [E, -0.7, 0.7], [W, -0.7, 0.7], [N, -0.8, 0.8]]) { const em = 'win:' + (C.win++); F(C, [M(a, 0.8, 0.012), M(b, 0.8, 0.012), M(b, wall - 0.3, 0.012), M(a, wall - 0.3, 0.012)], 'campMesh', { tag: 'tent.mesh', em }); }
    const np = -hd - porch, zp = wall - 0.25; sheet(C, [[-1.1, np, zp], [1.1, np, zp], [1.1, -hd - ov, zE + 0.05], [-1.1, -hd - ov, zE + 0.05]], fm, { tag: 'tent.porch', b: -1, tex: TEX.campSeam, uv: [[-1.1, 0], [1.1, 0], [1.1, porch], [-1.1, porch]] });
    for (const e of [-1.06, 1.06]) { cyl(C, e, np + 0.04, 0.025, 0, zp, 6, 'campAlu', { tag: 'tent.pole', noTop: true }); stick(C, [e, np + 0.04, zp], [e * 1.5, np - 0.7, 0.02], 0.03, 'cord', { tag: 'tent.guy' }); }
    for (const [e, n] of [[-hw - ov, -hd - ov], [hw + ov, -hd - ov], [hw + ov, hd + ov], [-hw - ov, hd + ov]]) stick(C, [e, n, zE], [e * 1.28, n * 1.3, 0.02], 0.03, 'cord', { tag: 'tent.guy' }); };

  // ---- a dome tent: a fly in eight gores over two crossed poles, the door a zipped arc on its south side ---------------------------------------
  B.dome = (C) => { const o = C.s.o, D = DIM.dome(o), fm = mat(o.fly, 'flyO'), { r, h } = D, k = 12, T = [0, 0.34, 0.64, 0.86], ring = (t) => { const rr = r * Math.cos(t * PI / 2), z = h * Math.sin(t * PI / 2), Q = []; for (let i = 0; i < k; i++) { const a = (i + 0.5) / k * 2 * PI; Q.push([Math.cos(a) * rr, Math.sin(a) * rr, z]); } return Q; };
    const R = T.map(ring); for (let j = 0; j + 1 < R.length; j++) for (let i = 0; i < k; i++) { const i2 = (i + 1) % k; F(C, [R[j][i], R[j][i2], R[j + 1][i2], R[j + 1][i]], fm, { tag: 'tent.fly', b: (i % 3 === 0 ? -1 : 0) }); }
    F(C, R[R.length - 1], fm, { tag: 'tent.fly', b: 1 }); box(C, -0.07, 0.07, -0.07, 0.07, h * Math.sin(0.86 * PI / 2) - 0.01, h * Math.sin(0.86 * PI / 2) + 0.05, 'campChar', { tag: 'tent.cap' });
    // the door, on the two gores that face south: the inner tent's mesh showing where the fly is zipped back
    const out = (p, d) => { const m = Math.hypot(p[0], p[1]) || 1; return [p[0] + p[0] / m * d, p[1] + p[1] / m * d, p[2] + d * 0.5]; }, mix = (a, b, t) => [a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t, a[2] + (b[2] - a[2]) * t], iS = Math.round(k * 0.75 - 0.5), em = 'win:' + (C.win++);
    for (const [i, t0, t1] of [[(iS + k - 1) % k, 0.45, 1], [iS, 0, 0.55]]) { const i2 = (i + 1) % k, a0 = mix(R[0][i], R[0][i2], t0), a1 = mix(R[0][i], R[0][i2], t1), b0 = mix(R[1][i], R[1][i2], t0), b1 = mix(R[1][i], R[1][i2], t1), c0 = mix(R[2][i], R[2][i2], t0 * 0.6 + 0.2), c1 = mix(R[2][i], R[2][i2], t1 * 0.6 + 0.2);
      F(C, [a0, a1, b1, b0].map(p => out(p, 0.02)), 'campMesh', { tag: 'tent.mesh', em }); F(C, [b0, b1, c1, c0].map(p => out(p, 0.02)), 'campMesh', { tag: 'tent.mesh', em }); }
    for (let i = 1; i < k; i += 3) { const p = R[0][i]; stick(C, [R[1][i][0], R[1][i][1], R[1][i][2]], [p[0] * 1.45, p[1] * 1.45, 0.02], 0.03, 'cord', { tag: 'tent.guy' }); } };

  // ---- a canvas ridge tent: two slopes off a ridge pole, low walls, the door end south with its flaps tied back ---------------------------------
  B.ridgeTent = (C) => { const o = C.s.o, D = DIM.ridgeTent(o), cm = mat(o.canvas, 'canvasT'), { hw, hd, wall, peak } = D;
    box(C, -hw, hw, -hd, hd, 0, wall, cm, { tag: 'tent.wall', noTop: true, noS: true });
    F(C, [[hw, -hd, wall], [hw, hd, wall], [0, hd, peak], [0, -hd, peak]], cm, { tag: 'tent.slope', tex: TEX.campSeam, uv: [[-hd, 0], [hd, 0], [hd, 1.9], [-hd, 1.9]] }); F(C, [[-hw, hd, wall], [-hw, -hd, wall], [0, -hd, peak], [0, hd, peak]], cm, { tag: 'tent.slope', tex: TEX.campSeam, uv: [[-hd, 0], [hd, 0], [hd, 1.9], [-hd, 1.9]] });
    F(C, [[hw, hd, 0], [-hw, hd, 0], [-hw, hd, wall], [0, hd, peak], [hw, hd, wall]], cm, { tag: 'tent.end' });
    // the door end: the dark of the tent between two flaps, the lantern's glow in it after dark
    const em = 'win:' + (C.win++); F(C, [[-hw, -hd, 0], [hw, -hd, 0], [hw, -hd, wall], [0, -hd, peak], [-hw, -hd, wall]], 'campIn', { tag: 'tent.inside', em });
    for (const s of [-1, 1]) { const P = [[s * hw, -hd - 0.012, 0], [s * 0.42, -hd - 0.012, 0], [s * 0.1, -hd - 0.012, peak - 0.2], [0, -hd - 0.012, peak], [s * hw, -hd - 0.012, wall]]; F(C, s > 0 ? P.slice().reverse() : P, cm, { tag: 'tent.flap', b: -1 }); }
    for (const n of [-hd - 0.02, hd + 0.02]) cyl(C, 0, n, 0.03, 0, peak + 0.1, 6, 'wood', { tag: 'tent.pole' }); stick(C, [0, -hd - 0.05, peak + 0.02], [0, hd + 0.05, peak + 0.02], 0.045, 'wood', { tag: 'tent.ridge' });
    for (const n of [-hd, 0, hd]) for (const s of [-1, 1]) stick(C, [s * hw, n, wall], [s * (hw + 0.6), n, 0.02], 0.03, 'cord', { tag: 'tent.guy' }); for (const s of [-1, 1]) stick(C, [0, s * (hd + 0.02), peak + 0.08], [0, s * (hd + 1.2), 0.02], 0.03, 'cord', { tag: 'tent.guy' }); };

  // ---- a dining fly: a tarp over a ridge line on two tall poles and four corner poles, guyed out ---------------------------------------------
  B.tarp = (C) => { const o = C.s.o, D = DIM.tarp(o), fm = mat(o.fly, 'canvasB'), { hw, hd, eave, ridge } = D;
    sheet(C, [[-hw, -hd, eave], [hw, -hd, eave], [hw, 0, ridge], [-hw, 0, ridge]], fm, { tag: 'tarp.cloth', b: -1, tex: TEX.campSeam, uv: [[-hw, 0], [hw, 0], [hw, hd], [-hw, hd]] }); sheet(C, [[hw, hd, eave], [-hw, hd, eave], [-hw, 0, ridge], [hw, 0, ridge]], fm, { tag: 'tarp.cloth', tex: TEX.campSeam, uv: [[-hw, 0], [hw, 0], [hw, hd], [-hw, hd]] });
    for (const e of [-hw, hw]) { cyl(C, e, 0, 0.03, 0, ridge + 0.08, 6, 'campAlu', { tag: 'tarp.pole' }); stick(C, [e, 0, ridge], [e * 1.55, 0, 0.02], 0.03, 'cord', { tag: 'tarp.guy' }); for (const n of [-hd, hd]) { cyl(C, e, n, 0.025, 0, eave + 0.06, 6, 'campAlu', { tag: 'tarp.pole' }); stick(C, [e, n, eave], [e * 1.4, n * 1.4, 0.02], 0.03, 'cord', { tag: 'tarp.guy' }); } } };

  // ---- a tent pad: a level frame of timbers filled with gravel; where the ground falls away the timbers stand down to it ----------------------
  B.tentPad = (C) => { const D = DIM.tentPad(C.s.o), { hw, hd, t, g } = D, c = [[-hw, -hd, g[0]], [hw, -hd, g[1]], [hw, hd, g[2]], [-hw, hd, g[3]]];
    flat(C, -hw + t, hw - t, -hd + t, hd - t, -0.03, 'campGravel', { tag: 'pad.gravel', tex: TEX.campGravel });
    for (const [a, b, c2, d] of [[-hw, hw, -hd, -hd + t], [-hw, hw, hd - t, hd], [-hw, -hw + t, -hd + t, hd - t], [hw - t, hw, -hd + t, hd - t]]) flat(C, a, b, c2, d, 0, 'campTimber', { tag: 'pad.timber', b: 1 });
    for (let i = 0; i < 4; i++) { const a = c[i], b = c[(i + 1) % 4]; F(C, [[a[0], a[1], a[2] - 0.05], [b[0], b[1], b[2] - 0.05], [b[0], b[1], 0], [a[0], a[1], 0]], 'campTimber', { tag: 'pad.timber', tex: TEX.campPlank, uv: [[0, a[2]], [i % 2 ? 2 * hd : 2 * hw, b[2]], [i % 2 ? 2 * hd : 2 * hw, 0], [0, 0]] }); }
    for (const [e, n] of [[-hw + t / 2, -hd + t / 2], [hw - t / 2, -hd + t / 2], [hw - t / 2, hd - t / 2], [-hw + t / 2, hd - t / 2]]) box(C, e - 0.03, e + 0.03, n - 0.03, n + 0.03, 0, 0.012, 'campAlu', { tag: 'pad.spike' }); };

  // ---- folding camp chairs round the fire: a cloth seat and back slung in a crossed frame, each turned to face the ring's centre ------------
  B.campChairs = (C) => { const o = C.s.o, D = DIM.campChairs(o), mats = Array.isArray(o.mats) && o.mats.length ? o.mats : ['canvasB'];
    D.seats.forEach((s, k) => { const m = mat(mats[k % mats.length], 'canvasB'), f = [-Math.cos(s.a), -Math.sin(s.a)], X = [f[1], -f[0]], W = (x, y) => [s.e + X[0] * x + f[0] * y, s.n + X[1] * x + f[1] * y], R = (x0, x1, y0, y1) => [W(x0, y0), W(x1, y0), W(x1, y1), W(x0, y1)], h = D.half;
      for (const [x, y] of [[-h, -h], [h - 0.04, -h], [-h, h - 0.04], [h - 0.04, h - 0.04]]) prism(C, R(x, x + 0.04, y, y + 0.04), 0, 0.44, 'campAlu', { tag: 'chair.leg', noTop: true });
      prism(C, R(-h + 0.02, h - 0.02, -h + 0.04, h), 0.4, 0.45, m, { tag: 'chair.seat', topB: 1 }); prism(C, R(-h + 0.02, h - 0.02, -h - 0.06, -h + 0.02), 0.45, 0.92, m, { tag: 'chair.back' });
      for (const x of [-h - 0.03, h - 0.05]) prism(C, R(x, x + 0.08, -h, h - 0.02), 0.62, 0.66, m, { tag: 'chair.arm', b: -1 }); }); };

  // ---- a cooler: a coloured chest, a white lid, a handle at each end ---------------------------------------------------------------------------
  B.cooler = (C) => { const D = DIM.cooler(C.s.o), m = mat(C.s.o.m, 'flyR'), { hw, hd, h } = D; box(C, -hw, hw, -hd, hd, 0, h - 0.09, m, { tag: 'cooler.body', noTop: true }); box(C, -hw - 0.015, hw + 0.015, -hd - 0.015, hd + 0.015, h - 0.09, h, 'campWhite', { tag: 'cooler.lid', topB: 1, bot: true });
    for (const s of [-1, 1]) box(C, s > 0 ? hw : -hw - 0.04, s > 0 ? hw + 0.04 : -hw, -0.1, 0.1, h - 0.2, h - 0.15, 'campWhite', { tag: 'cooler.handle' }); };

  // ---- a picket fence a -> b (axis-aligned): rails, posts and a pale of pickets with the light between them -----------------------------------
  function picket(C, a, b, z, h) { const ew = Math.abs(a[1] - b[1]) < 1e-6, L = ew ? Math.abs(b[0] - a[0]) : Math.abs(b[1] - a[1]); if (L < 0.05) return; const lo = ew ? Math.min(a[0], b[0]) : Math.min(a[1], b[1]), n = Math.max(1, Math.round(L / 2.4));
    for (let k = 0; k <= n; k++) { const s = lo + L * k / n, e = ew ? s : a[0], nn = ew ? a[1] : s; box(C, e - 0.05, e + 0.05, nn - 0.05, nn + 0.05, z, z + h + 0.1, 'campClap', { tag: 'fence.post' }); }
    if (ew) box(C, lo, lo + L, a[1] - 0.02, a[1] + 0.02, z + 0.12, z + h, 'campClap', { tag: 'fence.pickets', s: { tex: TEX.campPicket }, nf: { tex: TEX.campPicket }, noE: true, noW: true });
    else box(C, a[0] - 0.02, a[0] + 0.02, lo, lo + L, z + 0.12, z + h, 'campClap', { tag: 'fence.pickets', ef: { tex: TEX.campPicket }, wf: { tex: TEX.campPicket }, noS: true, noN: true }); }
  // a lounger: a white frame, a cloth bed, its back raised (its head north)
  function lounger(C, e, n, z, m) { box(C, e - 0.32, e + 0.32, n - 0.95, n + 0.45, z + 0.26, z + 0.32, m, { tag: 'lounger.bed', topB: 1, bot: true }); F(C, [[e - 0.32, n + 0.45, z + 0.32], [e + 0.32, n + 0.45, z + 0.32], [e + 0.32, n + 0.95, z + 0.7], [e - 0.32, n + 0.95, z + 0.7]], m, { tag: 'lounger.back', b: 1 });
    F(C, [[e + 0.32, n + 0.45, z + 0.26], [e - 0.32, n + 0.45, z + 0.26], [e - 0.32, n + 0.95, z + 0.64], [e + 0.32, n + 0.95, z + 0.64]], m, { tag: 'lounger.back', b: -2 }); for (const [x, y] of [[-0.3, -0.9], [0.24, -0.9], [-0.3, 0.4], [0.24, 0.4]]) box(C, e + x, e + x + 0.06, n + y, n + y + 0.06, z, z + 0.26, 'campWhite', { tag: 'lounger.leg', noTop: true }); }

  // ---- the pool: a slab deck in a picket fence, the pool let into it (shallow west, deep east), a wading pool under a sail, the pool house north --
  B.poolArea = (C) => { const D = DIM.poolArea(C.s.o), { e0, e1, n0, deck, pool: P, wade: Wd, house: H, fence } = D, zw = deck - 0.15, nH = H.n0, dk = (a, b, c, d) => box(C, a, b, c, d, 0, deck, 'poolDeck', { tag: 'pool.deck', topTex: TEX.campDeck });
    dk(e0, e1, n0, P.n0 - 0.3); dk(e0, e1, P.n1 + 0.3, nH); dk(e0, P.e0 - 0.3, P.n0 - 0.3, P.n1 + 0.3); dk(P.e1 + 0.3, e1, P.n0 - 0.3, P.n1 + 0.3);
    // the coping, the tiled wall under it and the water: three depths, west to east
    for (const [a, b, c, d] of [[P.e0 - 0.3, P.e1 + 0.3, P.n0 - 0.3, P.n0], [P.e0 - 0.3, P.e1 + 0.3, P.n1, P.n1 + 0.3], [P.e0 - 0.3, P.e0, P.n0, P.n1], [P.e1, P.e1 + 0.3, P.n0, P.n1]]) box(C, a, b, c, d, 0, deck + 0.02, 'poolCope', { tag: 'pool.coping', topB: 1 });
    F(C, [[P.e0, P.n1, zw], [P.e1, P.n1, zw], [P.e1, P.n1, deck], [P.e0, P.n1, deck]], 'poolTile', { tag: 'pool.wall', tex: TEX.campTile, uv: [[P.e0, 0], [P.e1, 0], [P.e1, 0.15], [P.e0, 0.15]] });
    F(C, [[P.e0, P.n0, zw], [P.e0, P.n1, zw], [P.e0, P.n1, deck], [P.e0, P.n0, deck]], 'poolTile', { tag: 'pool.wall' }); F(C, [[P.e1, P.n1, zw], [P.e1, P.n0, zw], [P.e1, P.n0, deck], [P.e1, P.n1, deck]], 'poolTile', { tag: 'pool.wall' });
    const eA = P.e0 + (P.e1 - P.e0) * 0.36, eB = P.e0 + (P.e1 - P.e0) * 0.62; flat(C, P.e0, eA, P.n0, P.n1, zw, 'poolW', { tag: 'pool.water', b: 1 }); flat(C, eA, eB, P.n0, P.n1, zw, 'poolW', { tag: 'pool.water' }); flat(C, eB, P.e1, P.n0, P.n1, zw, 'poolDeep', { tag: 'pool.water' });
    for (let k = 0; k < 3; k++) flat(C, P.e0, P.e0 + 0.35 * (3 - k), P.n1 - 1.7, P.n1, zw + 0.004 * (k + 1), 'poolTile', { tag: 'pool.steps', b: 1 + (k > 1 ? 1 : 0) });   // the steps in at the shallow corner
    for (const n of [P.n0 + 2, P.n0 + 4]) flat(C, eA, P.e1, n - 0.06, n + 0.06, zw + 0.004, 'poolTile', { tag: 'pool.lane', b: -1 });                                      // the lane lines on the floor
    for (const n of [-1.6 - 0.28, -1.6 + 0.28]) { stick(C, [P.e1 - 0.1, n, zw], [P.e1 - 0.1, n, deck + 0.85], 0.05, 'steel', { tag: 'pool.ladder' }); stick(C, [P.e1 - 0.1, n, deck + 0.85], [P.e1 + 0.45, n, deck + 0.85], 0.05, 'steel', { tag: 'pool.ladder' }); stick(C, [P.e1 + 0.45, n, deck + 0.85], [P.e1 + 0.45, n, deck], 0.05, 'steel', { tag: 'pool.ladder' }); }
    lamp(C, 0, -1.6, 0.3, POOLC, 0.55, 6.5);
    // the wading pool: a ring of coping, a hand of water, a sail on three posts over it
    cyl(C, Wd.e, Wd.n, Wd.r + 0.28, deck, deck + 0.06, 16, 'poolCope', { tag: 'wade.coping', topB: 1 }); cyl(C, Wd.e, Wd.n, Wd.r, deck + 0.06, deck + 0.064, 16, 'poolW', { tag: 'wade.water', topB: 1, noSides: true });
    const sp = [[Wd.e - 1.9, Wd.n - 1.5, deck + 2.9], [Wd.e + 2.3, Wd.n - 1.2, deck + 2.3], [Wd.e - 0.6, Wd.n + 2.4, deck + 2.5]]; for (const p of sp) cyl(C, p[0], p[1], 0.05, deck, p[2] + 0.1, 6, 'campWhite', { tag: 'wade.post' });
    sheet(C, sp, 'flyY', { tag: 'wade.sail' });
    // the fence, with the gate in its east side; the house closes the north
    const z = deck; picket(C, [e0 + 0.1, n0 + 0.1], [e1 - 0.1, n0 + 0.1], z, fence); picket(C, [e0 + 0.1, n0 + 0.1], [e0 + 0.1, nH], z, fence); picket(C, [e1 - 0.1, n0 + 0.1], [e1 - 0.1, D.gate.n0], z, fence); picket(C, [e1 - 0.1, D.gate.n1], [e1 - 0.1, nH], z, fence);
    picket(C, [e0 + 0.1, nH], [H.e0, nH], z, fence); picket(C, [H.e1, nH], [e1 - 0.1, nH], z, fence); box(C, e1 - 0.1, e1 + 0.9, D.gate.n1 - 0.03, D.gate.n1 + 0.03, z + 0.12, z + fence, 'campClap', { tag: 'fence.gate', s: { tex: TEX.campPicket }, nf: { tex: TEX.campPicket } });
    // the deck's furniture: two loungers at each end of the pool, a guard's chair, a ring on the fence
    [[-7.7, 'canvasB'], [-6.3, 'flyY'], [6.3, 'canvasB'], [7.7, 'flyY']].forEach(([e, m]) => lounger(C, e, P.n0 + 0.1, deck, m));
    const ge = 2.4, gn = P.n1 + 1.0; for (const [x, y] of [[-0.3, -0.3], [0.24, -0.3], [-0.3, 0.24], [0.24, 0.24]]) box(C, ge + x, ge + x + 0.06, gn + y, gn + y + 0.06, deck, deck + 1.5, 'campWhite', { tag: 'guard.leg', noTop: true });
    box(C, ge - 0.34, ge + 0.34, gn - 0.34, gn + 0.34, deck + 1.5, deck + 1.56, 'campWhite', { tag: 'guard.seat', topB: 1, bot: true }); box(C, ge - 0.34, ge + 0.34, gn + 0.28, gn + 0.34, deck + 1.56, deck + 2.1, 'campWhite', { tag: 'guard.back' });
    box(C, e0 + 0.14, e0 + 0.2, -0.3, 0.3, deck + 0.45, deck + 1.05, 'flyO', { tag: 'pool.ring' }); box(C, e0 + 0.14, e0 + 0.21, -0.12, 0.12, deck + 0.63, deck + 0.87, 'campClap', { tag: 'pool.ring' });
    // the pool house: clapboard under a green shingled gable, a door each side with its lamp and its word plate, the sign board between under a gooseneck
    const zt = deck + H.H, hd = (H.n1 - H.n0) / 2, nc = (H.n0 + H.n1) / 2, zr = zt + H.p * hd, ov = 0.35; box(C, H.e0, H.e1, H.n0, H.n1, 0, zt, 'campClap', { tag: 'house.wall', tex: TEX.campClap, noTop: true });
    F(C, [[H.e1, H.n0, zt], [H.e1, H.n1, zt], [H.e1, nc, zr]], 'campClap', { tag: 'house.gable' }); F(C, [[H.e0, H.n1, zt], [H.e0, H.n0, zt], [H.e0, nc, zr]], 'campClap', { tag: 'house.gable' });
    const zE = zt - ov * H.p, uv = [[H.e0, 0], [H.e1, 0], [H.e1, 2.9], [H.e0, 2.9]]; sheet(C, [[H.e0 - ov, H.n0 - ov, zE], [H.e1 + ov, H.n0 - ov, zE], [H.e1 + ov, nc, zr], [H.e0 - ov, nc, zr]], 'campRoofG', { tag: 'roof.plane', tex: TEX.campShingle, uv, under: 'campClap' });
    sheet(C, [[H.e1 + ov, H.n1 + ov, zE], [H.e0 - ov, H.n1 + ov, zE], [H.e0 - ov, nc, zr], [H.e1 + ov, nc, zr]], 'campRoofG', { tag: 'roof.plane', tex: TEX.campShingle, uv, under: 'campClap' }); stick(C, [H.e0 - ov, nc, zr + 0.03], [H.e1 + ov, nc, zr + 0.03], 0.14, 'campRoofG', { tag: 'roof.ridge' });
    stick(C, [H.e0 - ov, H.n0 - ov, zE - 0.06], [H.e1 + ov, H.n0 - ov, zE - 0.06], 0.12, 'campWhite', { tag: 'roof.fascia' });
    const S = face('S', H); for (const e of D.doors) { fbox(C, S, e - 0.48, e + 0.48, deck, deck + 2.05, 0, 0.04, 'campTeal', { tag: 'door.leaf' }); for (const [a, b, c, d] of [[e - 0.56, e - 0.48, deck, deck + 2.13], [e + 0.48, e + 0.56, deck, deck + 2.13], [e - 0.56, e + 0.56, deck + 2.05, deck + 2.13]]) fbox(C, S, a, b, c, d, 0, 0.06, 'campWhite', { tag: 'door.trim' });
      fbox(C, S, e + 0.3, e + 0.36, deck + 0.95, deck + 1.07, 0.04, 0.08, 'steel', { tag: 'door.handle' }); fbox(C, S, e - 0.28, e + 0.28, deck + 1.5, deck + 1.78, 0.04, 0.055, 'campWhite', { tag: 'words.plate', b: 1 });
      fbox(C, S, e - 0.09, e + 0.09, deck + 2.3, deck + 2.5, 0, 0.12, 'campChar', { tag: 'lamp.shade' }); F(C, [S(e - 0.07, deck + 2.3, 0.125), S(e + 0.07, deck + 2.3, 0.125), S(e + 0.07, deck + 2.42, 0.125), S(e - 0.07, deck + 2.42, 0.125)], 'glassHi', { tag: 'lamp.glass', em: 'win:lamp' }); lamp(C, e, 3.7, 2.5, DOORC, 0.5, 3.5); }
    for (const e of [-1.5, 1.5]) win(C, S, e - 0.45, e + 0.45, deck + 1.75, deck + 2.2, 'campWhite');
    fbox(C, S, -1.3, 1.3, deck + 0.9, deck + 1.5, 0, 0.05, 'campWhite', { tag: 'words.board', b: 1 }); for (const [a, b, c, d] of [[-1.36, 1.36, deck + 1.5, deck + 1.56], [-1.36, 1.36, deck + 0.84, deck + 0.9], [-1.36, -1.3, deck + 0.9, deck + 1.5], [1.3, 1.36, deck + 0.9, deck + 1.5]]) fbox(C, S, a, b, c, d, 0, 0.07, 'campTeal', { tag: 'words.frame' });
    // the gooseneck over the sign: an arm out of the wall, a shade turned down on the board
    stick(C, [0, H.n0, deck + 1.72], [0, H.n0 - 0.34, deck + 1.82], 0.035, 'campChar', { tag: 'sign.gooseneck' }); stick(C, [0, H.n0 - 0.34, deck + 1.82], [0, H.n0 - 0.36, deck + 1.68], 0.035, 'campChar', { tag: 'sign.gooseneck' }); box(C, -0.13, 0.13, H.n0 - 0.47, H.n0 - 0.25, deck + 1.62, deck + 1.7, 'campChar', { tag: 'sign.shade', bot: true }); lamp(C, 0, H.n0 - 0.36, deck + 1.6, WARM, 0.6, 2.2);
    const N = face('N', H); fbox(C, N, -0.48, 0.48, 0, 2.05, 0, 0.04, 'campTeal', { tag: 'door.leaf' }); for (const u of [-3.4, 3.4]) win(C, N, u - 0.45, u + 0.45, 1.75, 2.2, 'campWhite');
    stick(C, [H.e1 + 0.5, nH + 0.1, deck], [H.e1 + 0.5, nH + 0.1, deck + 2.1], 0.06, 'steel', { tag: 'pool.shower' }); stick(C, [H.e1 + 0.5, nH + 0.1, deck + 2.1], [H.e1 + 0.5, nH - 0.25, deck + 2.05], 0.05, 'steel', { tag: 'pool.shower' }); };

  // ---- the tennis court: a blue court in a green surround, its lines, its net, a mid-grey chain-link fence on posts and four lights ---------------
  B.tennisCourt = (C) => { const D = DIM.tennisCourt(C.s.o), { hw, hd, cw, cl, sw, sl, fence } = D, ln = 0.06, zl = 0.035;
    box(C, -hw, hw, -hd, hd, -0.1, 0, 'courtG', { tag: 'court.surround' }); flat(C, -cw, cw, -cl, cl, 0.018, 'courtB', { tag: 'court.court' });
    const line = (a, b, c, d) => flat(C, a, b, c, d, zl, 'white', { tag: 'court.line', b: 2 });
    for (const n of [-cl, cl - ln]) line(-cw, cw, n, n + ln); for (const e of [-cw, cw - ln, -sw, sw - ln]) line(e, e + ln, -cl, cl); for (const n of [-sl, sl - ln]) line(-sw, sw, n, n + ln); line(-ln / 2, ln / 2, -sl, sl); for (const n of [-cl, cl - 0.2]) line(-ln / 2, ln / 2, n, n + 0.2);
    // the net: two posts, the white band, the cord of the mesh
    const ne = cw + 0.914; for (const e of [-ne, ne]) cyl(C, e, 0, 0.05, 0, 1.1, 6, 'courtBlack', { tag: 'net.post' }); stick(C, [-ne, 0, 1.04], [ne, 0, 1.04], 0.07, 'white', { tag: 'net.band' });
    for (const z of [0.2, 0.42, 0.64, 0.86]) stick(C, [-ne, 0, z], [ne, 0, z], 0.03, 'courtBlack', { tag: 'net.mesh' }); for (let e = -ne + 0.9; e < ne - 0.3; e += 0.9) stick(C, [e, 0, 0.08], [e, 0, 1.0], 0.03, 'courtBlack', { tag: 'net.mesh' }); stick(C, [0, 0, 0.02], [0, 0, 0.98], 0.05, 'white', { tag: 'net.strap' });
    // the fence: posts every three metres, a top, a middle and a bottom rail; the gate stands open in the east side
    const run = (a, b) => { const ew = Math.abs(a[1] - b[1]) < 1e-6, L = Math.hypot(b[0] - a[0], b[1] - a[1]), n = Math.max(1, Math.round(L / 3)); for (let k = 0; k <= n; k++) { const e = a[0] + (b[0] - a[0]) * k / n, nn = a[1] + (b[1] - a[1]) * k / n; cyl(C, e, nn, 0.04, 0, fence + 0.05, 6, 'courtFence', { tag: 'fence.post' }); }
      for (const z of [0.08, fence / 2, fence]) stick(C, [a[0], a[1], z], [b[0], b[1], z], 0.045, 'courtFence', { tag: 'fence.rail' }); };
    run([-hw, -hd], [hw, -hd]); run([hw, hd], [-hw, hd]); run([-hw, hd], [-hw, -hd]); run([hw, -hd], [hw, D.gate.n0]); run([hw, D.gate.n1], [hw, hd]);
    for (const z of [0.08, 1.0, 2.0]) stick(C, [hw, D.gate.n1, z], [hw + 1.15, D.gate.n1 + 0.3, z], 0.045, 'courtFence', { tag: 'fence.gate' }); cyl(C, hw + 1.15, D.gate.n1 + 0.3, 0.04, 0, 2.05, 6, 'courtFence', { tag: 'fence.gate' }); stick(C, [hw, D.gate.n0, 2.0], [hw, D.gate.n1, 2.0], 0.045, 'courtFence', { tag: 'fence.gate' });
    // the lights: a pole inside the fence, an arm over the court, a head turned down
    for (const p of D.poles) { const s = Math.sign(p.e), z = D.zLight; cyl(C, p.e, p.n, 0.07, 0, z + 0.3, 8, 'campAlu', { tag: 'light.pole' }); stick(C, [p.e, p.n, z + 0.25], [p.head, p.n, z + 0.25], 0.06, 'campAlu', { tag: 'light.arm' });
      box(C, Math.min(p.head, p.head - s * 0.5), Math.max(p.head, p.head - s * 0.5), p.n - 0.3, p.n + 0.3, z + 0.06, z + 0.22, 'campChar', { tag: 'light.head', bot: true }); F(C, [[p.head - s * 0.25 - 0.2, p.n - 0.31, z + 0.07], [p.head - s * 0.25 + 0.2, p.n - 0.31, z + 0.07], [p.head - s * 0.25 + 0.2, p.n - 0.31, z + 0.19], [p.head - s * 0.25 - 0.2, p.n - 0.31, z + 0.19]], 'glassHi', { tag: 'light.lens', em: 'win:lamp' });
      lamp(C, p.pool, p.n, z, COURT, 0.7, 9); } };

  // ---- the kinds' labels and feet ---------------------------------------------------------------------------------------------------------------
  const r2 = (v) => Math.round(v * 100) / 100, bx = (a) => a.map(r2);
  function gameplay(kind, o) { o = o || {}; if (!DIM[kind]) return null; const D = DIM[kind](o), light = (at, colour, reachM, intensity, lampKind) => ({ at: bx(at), kind: lampKind || 'incandescent', colour, reachM, intensity, when: 'dusk', castsShadows: true }); let g;
    if (kind === 'boxCamper') { const body = [-D.L / 2, D.L / 2 + D.nose, -D.hw, D.hw]; g = { foot: [-D.L / 2 - 0.12, D.L / 2 + D.nose + D.tongue + 0.14, -D.hw - 2.3, D.hw], walk: 'solid', collider: { shape: 'box', box: bx(body) }, sortN: -D.hw, lights: [light([D.eD, -D.hw - 0.47, D.zLamp], WARM, 3.2, 0.55)], anchors: { door: [D.eD, -D.hw, D.zf], hitch: [D.L / 2 + D.nose + D.tongue, 0, D.zf - 0.06] } }; }
    else if (kind === 'fifthWheel') g = { foot: [D.e0 - 0.12, D.e1, -D.hw - 2.5, D.hw + 0.55], walk: 'solid', collider: { shape: 'box', box: bx([D.e0, D.e1, -D.hw, D.hw + 0.55]) }, sortN: -D.hw, lights: [light([D.eD, -D.hw - 0.47, D.zLamp], WARM, 3.2, 0.55)], anchors: { door: [D.eD, -D.hw, D.zf], hitch: [D.eNeck + 1.1, 0, D.zNeck - 0.35] } };
    else if (kind === 'popup') { const x = D.L / 2 + D.bunk; g = { foot: [-x, x + D.tongue + 0.14, -D.hw - 1.94, D.hw + 0.2], walk: 'solid', collider: { shape: 'box', box: bx([-x, x, -D.hw, D.hw]) }, sortN: -D.hw, lights: [light([D.eD, -D.hw - 0.47, D.zLamp], WARM, 3.2, 0.55)], anchors: { door: [D.eD, -D.hw, D.zf], hitch: [x + D.tongue, 0, D.zf - 0.04] } }; }
    else if (kind === 'cabinTent') g = { foot: [-D.hw - 0.4, D.hw + 0.4, -D.hd - D.porch - 0.7, D.hd + 0.4], walk: 'solid', collider: { shape: 'box', box: bx([-D.hw, D.hw, -D.hd, D.hd]) }, sortN: -D.hd, lights: [], anchors: { door: [0, -D.hd, 0] } };
    else if (kind === 'dome') g = { foot: [-D.r * 1.45, D.r * 1.45, -D.r * 1.45, D.r * 1.45], walk: 'solid', collider: { shape: 'box', box: bx([-D.r * 0.85, D.r * 0.85, -D.r * 0.85, D.r * 0.85]) }, sortN: -D.r * 0.85, lights: [], anchors: { door: [0, -D.r, 0] } };
    else if (kind === 'ridgeTent') g = { foot: [-D.hw - 0.6, D.hw + 0.6, -D.hd - 1.2, D.hd + 1.2], walk: 'solid', collider: { shape: 'box', box: bx([-D.hw, D.hw, -D.hd, D.hd]) }, sortN: -D.hd, lights: [], anchors: { door: [0, -D.hd, 0] } };
    else if (kind === 'tarp') g = { foot: [-D.hw * 1.55, D.hw * 1.55, -D.hd * 1.4, D.hd * 1.4], walk: 'over', collider: null, sortN: -D.hd, lights: [], anchors: { shelter: [0, 0, 0] }, solids: [[-D.hw, -D.hd], [D.hw, -D.hd], [D.hw, D.hd], [-D.hw, D.hd], [-D.hw, 0], [D.hw, 0]].map(p => bx([p[0] - 0.05, p[0] + 0.05, p[1] - 0.05, p[1] + 0.05])) };
    else if (kind === 'tentPad') g = { foot: [-D.hw, D.hw, -D.hd, D.hd], walk: 'over', collider: null, sortN: D.hd, lights: [], anchors: { tent: [0, 0, 0] }, ground: { order: 'SW, SE, NE, NW', below: D.g } };
    else if (kind === 'campChairs') { const es = D.seats.map(s => s.e), ns = D.seats.map(s => s.n), h = D.half + 0.1; g = { foot: [Math.min(...es) - h, Math.max(...es) + h, Math.min(...ns) - h, Math.max(...ns) + h], walk: 'none', collider: null, sortN: Math.min(...ns) - D.half, lights: [], anchors: { seats: D.seats.map(s => ({ at: bx([s.e, s.n, 0.45]), faces: r2(s.a + PI) })) }, solids: D.seats.map(s => bx([s.e - D.half, s.e + D.half, s.n - D.half, s.n + D.half])) }; }
    else if (kind === 'cooler') g = { foot: [-D.hw - 0.04, D.hw + 0.04, -D.hd, D.hd], walk: 'solid', collider: { shape: 'box', box: bx([-D.hw, D.hw, -D.hd, D.hd]) }, sortN: -D.hd, lights: [], anchors: { lid: [0, 0, D.h] } };
    else if (kind === 'poolArea') { const H = D.house, P = D.pool, f = 0.1; g = { foot: [D.e0, D.e1 + 0.9, D.n0, D.n1 + 0.35], walk: 'over', collider: { shape: 'box', box: bx([H.e0, H.e1, H.n0, H.n1]) }, sortN: H.n0,
      lights: [light([0, -1.6, 0.3], POOLC, 6.5, 0.55, 'incandescent'), light([D.doors[0], 3.7, 2.5], DOORC, 3.5, 0.5), light([D.doors[1], 3.7, 2.5], DOORC, 3.5, 0.5), light([0, H.n0 - 0.36, D.deck + 1.6], WARM, 2.2, 0.6)],
      strings: [{ id: 'patio', from: bx([H.e0, H.n0 - H.p, D.deck + H.H - PATIO.drop]), to: bx([H.e1, H.n0 - H.p, D.deck + H.H - PATIO.drop]), bulbs: Math.round((H.e1 - H.e0) / PATIO.spacing) + 1, colours: PATIO.colours, kind: 'incandescent', when: 'dusk', drawnBy: 'the game; no bulb or light is painted' }],
      anchors: { door: [D.doors[0], H.n0, D.deck], doors: D.doors.map((e, i) => ({ words: i ? 'words.nmc_pool_men' : 'words.nmc_pool_women', at: bx([e, H.n0, D.deck]), plate: bx([e, H.n0 - 0.055, D.deck + 1.64]) })), sign: { words: 'words.nmc_pool_sign', at: bx([0, H.n0 - 0.05, D.deck + 1.2]), sizeM: [2.6, 0.6], lamp: 'gooseneck' }, gate: bx([D.e1 - f, (D.gate.n0 + D.gate.n1) / 2, D.deck]), ladder: bx([P.e1, -1.6, D.deck]) },
      water: [{ shape: 'box', box: bx([P.e0, P.e1, P.n0, P.n1]), surface: r2(D.deck - 0.15) }, { shape: 'disc', at: [D.wade.e, D.wade.n], r: D.wade.r, surface: r2(D.deck + 0.06) }],
      solids: [[D.e0, D.e1, D.n0 + f - 0.05, D.n0 + f + 0.05], [D.e0 + f - 0.05, D.e0 + f + 0.05, D.n0, H.n0], [D.e1 - f - 0.05, D.e1 - f + 0.05, D.n0, D.gate.n0], [D.e1 - f - 0.05, D.e1 - f + 0.05, D.gate.n1, H.n0], [D.e0, H.e0, H.n0 - 0.05, H.n0 + 0.05], [H.e1, D.e1, H.n0 - 0.05, H.n0 + 0.05]].map(bx) }; }
    else if (kind === 'tennisCourt') g = { foot: [-D.hw, D.hw + 1.2, -D.hd, D.hd], walk: 'over', collider: null, sortN: D.hd, lights: D.poles.map(p => light([p.pool, p.n, D.zLight], COURT, 9, 0.7, 'incandescent')), anchors: { gate: bx([D.hw, 0, 0]), net: [0, 0, 1.04], poles: D.poles.map(p => bx([p.e, p.n, 0])) },
      solids: [[-D.hw, D.hw, -D.hd - 0.05, -D.hd + 0.05], [-D.hw, D.hw, D.hd - 0.05, D.hd + 0.05], [-D.hw - 0.05, -D.hw + 0.05, -D.hd, D.hd], [D.hw - 0.05, D.hw + 0.05, -D.hd, D.gate.n0], [D.hw - 0.05, D.hw + 0.05, D.gate.n1, D.hd], [-D.cw - 0.96, D.cw + 0.96, -0.05, 0.05]].concat(D.poles.map(p => [p.e - 0.07, p.e + 0.07, p.n - 0.07, p.n + 0.07])).map(bx) };
    g.foot = bx(g.foot); g.sortN = r2(g.sortN); for (const k in g.anchors) if (Array.isArray(g.anchors[k]) && typeof g.anchors[k][0] === 'number') g.anchors[k] = bx(g.anchors[k]); return g; }
  const LABEL = { boxCamper: 'A box camper', fifthWheel: 'A fifth-wheel', popup: 'A pop-up tent trailer', cabinTent: 'A family cabin tent', dome: 'A dome tent', ridgeTent: 'A canvas ridge tent', tarp: 'A dining fly', tentPad: 'A tent pad', campChairs: 'Camp chairs round the fire', cooler: 'A cooler', poolArea: 'The pool and its pool house', tennisCourt: 'The tennis court' };
  const kinds = Object.keys(LABEL); for (const k of kinds) K[k] = { label: LABEL[k], foot: gameplay(k, {}).foot };
  root.NmcCampKit = { revision: '1.0 (the campground, written from the record’s rows)', kinds, PAINT: Object.keys(PAINT), BODY: Object.keys(BODY), CLOTH: ['canvasT', 'canvasB', 'canvasG', 'flyR', 'flyO', 'flyY', 'flyGr', 'flyP'], dims: (kind, o) => DIM[kind] ? DIM[kind](o || {}) : null, gameplay };
})(typeof globalThis !== 'undefined' ? globalThis : this);
