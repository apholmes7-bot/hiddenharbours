/* the corner every small shop has at its back: the flat's stair (from the back lane), a washroom and a store, behind one door from the shop */
(function (R) { const W = R.WALLS;
  R.plain = W.paint({ trim: 'tvCream', up: W.flat('tvPaper', 4) });
  /* o: side 'E' | 'W' (which outer wall), e0 the wall to the shop, e1 the outer wall's inside, n0 the wall to the shop, n1 the back wall's inside; of the shop; stair false for a shop with no flat */
  R.service = function (o) { const s = o.side === 'E' ? 1 : -1, a = o.e0, b = o.e1, X = (d) => a + s * d, pair = (p, q) => [Math.min(X(p), X(q)), Math.max(X(p), X(q))], wcN = o.n1 - (o.wc || 1.95), st = o.stair !== false;
    const walls = [{ n: o.n0, e0: Math.min(a, b), e1: Math.max(a, b), of: o.of, doors: [pair(o.d0 || 0.95, (o.d0 || 0.95) + 0.95)] }, { e: a, n0: o.n0 - 0.07, n1: o.n1 }, { n: wcN, e0: pair(0.07, 1.17)[0], e1: pair(0.07, 1.17)[1], of: o.id, doors: [pair(0.13, 1.05)] }, { e: X(1.17), n0: wcN - 0.07, n1: o.n1 }];
    const e1 = pair(0, Math.abs(b - a)), stairs = st ? [{ e: s > 0 ? b - 1.0 : b + 0.05, n0: o.sn || o.n1 - 2.45, n1: o.n1, w: 0.95, rail: s > 0 ? 'W' : 'E', runner: o.runner }] : [], back = pair(1.36, 1.36 + 0.68);
    return { walls, stairs, backDoors: st ? [{ e0: back[0], e1: back[1], mat: o.door }] : [], rows: [['appliance:toilet', X(0.62), o.n1 - 0.4, 'S'], ...(o.rows || []).map(([k, d, n, f, q]) => [k, X(d), o.n0 + n, f, q])], room: { id: o.id, name: o.name, back: true, areas: [[e1[0], e1[1], o.n0, o.n1]], floor: o.floor || R.FLOORS.boards('tvPine', { lo: 1 }), wall: R.plain } }; };
})(globalThis.NmcRooms);
