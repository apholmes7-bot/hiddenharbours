/* roomPlan.js: one house box's floor plan, for the shared cottage pass to draw, in the rig's own frame (metres,
   origin the floor centre, +y toward the front door, +x to the left as you come in). Runs inside the bake's vm,
   beside the rig chain, so every object it hands the rigs is made in their realm.

   NmcRoomPlan.build(box, b) -> the plan object CoastalPass's cottage pass reads (its cottagePlan schema):
     blockers  the partitions, as thin boxes, with the doorway gaps left open (no door leaf, as main's cottages)
     props     every piece of furniture: { id, name (a PropIso entry), face, x, y, z, options, rect, height }
     stair     CoastalPass.cottageStair(b), moved to the plan's stair foot (houses with an upper storey only)
     floors    one floor band per room: [y0, y1, palette, x0, x1] (tile in kitchens and bathrooms, oak elsewhere)
     carpets   the cottage pass's own flat carpets (a "rug" in the plan), in a CoastalPass palette colour
   plus what the bake records: routes (doorways kept clear), warnings (a piece set where it could not fit).

   Furniture is set the way cottagePlan sets it: a piece backs onto the wall the plan names, at a fraction along it,
   and if that slot is taken it walks along the wall to the nearest free one; it never covers a doorway, the stair,
   or another piece. "turn" lays a long piece (a tub) along its wall. "free" stands it at a point; "chairs" sets
   two or four chairs round a table. PropIso's own rule for face: the world direction the front points, N=-y. */
(function (root) {
  const FACE = { '-y': 'S', '+y': 'N', '-x': 'E', '+x': 'W' }, TURN = { '-y': 'E', '+y': 'W', '-x': 'S', '+x': 'N' };
  const GAP = 0.04, PART = 0.06, SEAT = 0.22;
  const hit = (a, r, g) => a.x0 < r.x1 + (g || 0) && a.x1 > r.x0 - (g || 0) && a.y0 < r.y1 + (g || 0) && a.y1 > r.y0 - (g || 0);
  function shift(o, dx, dy) {
    if (Array.isArray(o)) return o.map(v => shift(v, dx, dy));
    if (!o || typeof o !== 'object') return o;
    const r = {};
    for (const k of Object.keys(o)) { const v = o[k];
      r[k] = typeof v === 'number' && /^x(0|1)?$/.test(k) ? v + dx : typeof v === 'number' && /^y(0|1)?$/.test(k) ? v + dy : shift(v, dx, dy); }
    return r;
  }
  function build(box, b) {
    const P = root.PropIso, CP = root.CoastalPass, hw = b.Wd / 2, hl = b.Ln / 2, wt = b.wt || 0.16;
    const X0 = -hw + wt, X1 = hw - wt, Y0 = -hl + wt, Y1 = hl - wt;
    const blockers = [], props = [], routes = [], warnings = [], floors = [], carpets = [];
    // partitions: one thin box per run between doorways, clipped to the inside of the outer walls
    for (const p of box.partitions || []) {
      const alongX = p.y != null && Array.isArray(p.x), at = alongX ? p.y : p.x, span = alongX ? p.x : p.y;
      const lo = Math.max(span[0], alongX ? X0 : Y0), hi = Math.min(span[1], alongX ? X1 : Y1);
      const gaps = (p.gaps || []).slice().sort((a, c) => a[0] - c[0]);
      let s = lo;
      for (const g of gaps.concat([[hi, hi]])) {
        const e = Math.min(g[0], hi);
        if (e - s > 0.05) blockers.push(alongX ? { kind: 'partition', x0: s, x1: e, y0: at - PART, y1: at + PART } : { kind: 'partition', x0: at - PART, x1: at + PART, y0: s, y1: e });
        s = Math.max(s, g[1]);
        if (g[0] < hi) routes.push(alongX ? { why: 'doorway', x0: g[0], x1: g[1], y0: at - 0.8, y1: at + 0.8 } : { why: 'doorway', x0: at - 0.8, x1: at + 0.8, y0: g[0], y1: g[1] });
      }
    }
    // the outside door, wherever the rig put it
    const dW = b.doorWall || 'N', dA = b.doorAt || 0;
    if (box.door !== false) routes.push(Object.assign({ why: 'front door' },
      dW === 'N' ? { x0: dA - 0.5, x1: dA + 0.5, y0: hl - 1.4, y1: hl } : dW === 'S' ? { x0: dA - 0.5, x1: dA + 0.5, y0: -hl, y1: -hl + 1.4 } :
      dW === 'E' ? { x0: hw - 1.4, x1: hw, y0: dA - 0.5, y1: dA + 0.5 } : { x0: -hw, x1: -hw + 1.4, y0: dA - 0.5, y1: dA + 0.5 }));
    // the stair: the shared cottage stair, moved so its foot stands where the plan says
    let stair = null;
    if (box.stair && CP.cottageStair) { const s0 = CP.cottageStair(b);
      if (s0) { stair = shift(s0, box.stair.x0 - s0.x0, box.stair.y1 - s0.y1);
        blockers.push({ kind: 'stair', x0: stair.x0 - 0.08, x1: stair.x1 + 0.08, y0: stair.y0, y1: stair.y1 }); routes.push(Object.assign({ why: 'stair foot' }, stair.bottomLanding)); } }
    // floors: one band per room, inside the outer walls
    for (const r of box.rooms) floors.push([Math.max(r.y[0], -hl), Math.min(r.y[1], hl), r.floor || 'oak', Math.max(r.x[0], -hw), Math.min(r.x[1], hw)]);
    const roomOf = id => box.rooms.find(r => r.id === id);
    const inner = r => { const on = (v, e) => Math.abs(v - e) < 0.01;
      return { x0: r.x[0] + (on(r.x[0], -hw) ? wt : PART) + 0.03, x1: r.x[1] - (on(r.x[1], hw) ? wt : PART) - 0.03,
               y0: r.y[0] + (on(r.y[0], -hl) ? wt : PART) + 0.03, y1: r.y[1] - (on(r.y[1], hl) ? wt : PART) - 0.03 }; };
    const size = (name, opts, face) => { const fp = P.footprint(name, opts), rot = face === 'E' || face === 'W'; return { ex: rot ? fp.d : fp.w, ey: rot ? fp.w : fp.d, h: P.height(name, opts) }; };
    const ok = (rect, R) => rect.x0 >= R.x0 - 1e-6 && rect.x1 <= R.x1 + 1e-6 && rect.y0 >= R.y0 - 1e-6 && rect.y1 <= R.y1 + 1e-6 &&
      !props.some(q => !q.underfoot && hit(q.rect, rect, GAP)) && !routes.some(q => hit(q, rect)) && !blockers.some(q => q.kind === 'stair' && hit(q, rect, GAP));
    const put = (f, name, face, x, y, opts, room) => { const s = size(name, opts, face), rect = { x0: x - s.ex / 2, x1: x + s.ex / 2, y0: y - s.ey / 2, y1: y + s.ey / 2 };
      const p = { id: f, name, face, x, y, z: b.fZ || 0, options: opts, verb: '', rect, height: s.h, room }; props.push(p); return p; };
    for (const f of box.furniture || []) {
      const R0 = roomOf(f.room); if (!R0) { warnings.push(f.id + ': no room ' + f.room); continue; }
      const R = inner(R0), opts = f.options || {};
      if (f.free) {
        const face = f.face || 'S', s = size(f.prop, opts, face), x = f.free[0], y = f.free[1];
        const rect = { x0: x - s.ex / 2, x1: x + s.ex / 2, y0: y - s.ey / 2, y1: y + s.ey / 2 };
        if (f.prop !== 'rug' && !ok(rect, R)) warnings.push(f.id + ': its free spot is not clear');
        if (f.prop === 'rug' && (rect.x0 < R.x0 || rect.x1 > R.x1 || rect.y0 < R.y0 || rect.y1 > R.y1)) warnings.push(f.id + ': the rug runs under a wall');
        if (f.prop === 'rug') { carpets.push({ id: f.id, room: f.room, col: opts.colour || 'red', x0: rect.x0, x1: rect.x1, y0: rect.y0, y1: rect.y1 }); continue; }   // the cottage pass's own flat carpet, as main's cottages lay it (PropIso's rug weaves a one-pixel checker)
        const t = put(f.id, f.prop, face, x, y, opts, f.room);
        if (f.chairs) { const sx = s.ex / 2, sy = s.ey / 2, pine = { wood: opts.wood || 'pine' };
          const seats = f.chairs === 4 ? [[-0.35, -1], [0.35, -1], [-0.35, 1], [0.35, 1]] : [[0, -1], [0, 1]];
          for (let k = 0; k < seats.length; k++) { const [ox, side] = seats[k];
            put(f.id + '_chair' + (k + 1), 'chair', side < 0 ? 'S' : 'N', x + ox * sx * 1.6, y + side * (sy + SEAT), pine, f.room); } }
        continue;
      }
      const face = f.turn ? TURN[f.wall] : FACE[f.wall], s = size(f.prop, opts, face), along = f.wall === '-x' || f.wall === '+x';
      const lo = along ? R.y0 + s.ey / 2 : R.x0 + s.ex / 2, hi = along ? R.y1 - s.ey / 2 : R.x1 - s.ex / 2;
      const fixed = f.wall === '-x' ? R.x0 + s.ex / 2 : f.wall === '+x' ? R.x1 - s.ex / 2 : f.wall === '-y' ? R.y0 + s.ey / 2 : R.y1 - s.ey / 2;
      let done = false;
      if (hi >= lo) { const want = lo + (hi - lo) * (f.at != null ? f.at : 0.5);
        for (let k = 0; k <= 2 * Math.ceil((hi - lo) / 0.05) + 2 && !done; k++) {
          const v = want + (k % 2 ? 1 : -1) * Math.ceil(k / 2) * 0.05; if (v < lo - 1e-6 || v > hi + 1e-6) continue;
          const x = along ? fixed : v, y = along ? v : fixed, rect = { x0: x - s.ex / 2, x1: x + s.ex / 2, y0: y - s.ey / 2, y1: y + s.ey / 2 };
          if (ok(rect, R)) { put(f.id, f.prop, face, x, y, opts, f.room); done = true; } } }
      if (!done) warnings.push(f.id + ': no clear slot on its wall');
    }
    const plan = { blockers, props, stair, floors, carpets, routes, warnings, zones: {}, rejected: [] };
    root.NmcRoomPlan.last = plan;
    return plan;
  }
  root.NmcRoomPlan = { build, last: null, FACE, TURN };
})(globalThis);
