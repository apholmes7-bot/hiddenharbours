/* CATCH FILL: one builder for every container.  Container, look, step and seed in; a list of animals with place, heading and size out.
     CatchFill.list(container, look, step, seed)      the plan, in the container's own metres, the same for every facing
     CatchFill.settle(container, look, dir, seed)     the plan laid down in pixels for one facing, all steps at once
     CatchFill.compose(container, laid, step, dir)    the picture, and which animal owns each pixel
   Nothing here draws an animal: every one is a picture of the two sea life rigs (StorageAnimals), pixel for pixel, cut only by a rim
   or a neighbour.  A fuller step is the step before with more on top, so what is in never moves.

   A container is { id, W, H, steps: [names], radius or half: [x, y] in metres, view(dir): { rgba, part }, surface(step): metres,
   mid(dir), ... }; part 'in' is where the catch may show, 'lip' the rim.  See storagePail.js, storageHod.js, storageCarry.js, storageDeck.js.

   An animal: { k: kind, s: 'deck' | 'belly' | 'tail' | 'lay' | 0 to 3 (a shell's lay), z: size 0 to 2, h: heading in eighths clockwise from
   north, x, y: metres from the middle, up: pixels above the surface }.   Exposes globalThis.CatchFill. */
(function (root) {
  'use strict';
  const A = root.StorageAnimals, F = root.StorageFaces, SHELLS = { clam: 1, mussel: 1, oyster: 1, scallop: 1 }, CRUST = { lobster: 1, crab: 1, greencrab: 1 }, LOOSE = { clam: 1, mussel: 1, oyster: 1, scallop: 1, greencrab: 1 };
  const mod = (a, n) => ((a % n) + n) % n;
  function random(seed) { let t = seed >>> 0; return () => { t = (t + 0x6D2B79F5) >>> 0; let r = Math.imul(t ^ (t >>> 15), 1 | t); r = (r + Math.imul(r ^ (r >>> 7), 61 | r)) ^ r; return ((r ^ (r >>> 14)) >>> 0) / 4294967296; }; }
  const partsMemo = new Map();
  // the rig's own picture for an animal lying at world heading h; out(i) says whether pixel i may pass the rim: a tail, a claw, a feeler
  function picture(a, h) {
    if (SHELLS[a.k]) return { im: A.shell(a.k, a.s), ax: null };
    if (CRUST[a.k]) { const im = A.crust(a.k, h), key = a.k + h; if (!partsMemo.has(key)) { const C = A.C, p = C.paintParts(a.k, { pose: 'lay', ang: h * Math.PI / 4 }).parts, o = []; for (let y = 0; y < im.h; y++) for (let x = 0; x < im.w; x++) o.push(p[(C.pivot.y - im.py + y) * C.W + C.pivot.x - im.px + x]); partsMemo.set(key, o); }
      const p = partsMemo.get(key); return { im, claw: (i) => /^claw/.test(p[i] || ''), out: (i) => /^(claw|arm|feeler|tail|leg)/.test(p[i] || '') }; }
    const im = A.fish(a.k, a.z || 0, a.s, h); if (a.s === 'tail') return { im, out: () => true, stand: true };
    // a lying fish: its tail third may hang over the end
    const len = Math.max(im.w, im.h), v = [[0, -1], [1, -1], [1, 0], [1, 1], [0, 1], [-1, 1], [-1, 0], [-1, -1]][h];
    return { im, out: (i) => { const x = i % im.w - (im.w - 1) / 2, y = Math.floor(i / im.w) - (im.h - 1) / 2; return -(x * v[0] + y * v[1]) / Math.hypot(v[0], v[1]) > len * 0.12; } };
  }
  function list(c, look, step, seed) { const plan = root.CatchLooks.plan(c, look, seed), n = c.steps.indexOf(step); if (n < 0) return []; return plan.filter((a) => a.step <= n); }

  /* the places a pixel of catch may take: 1 inside the mouth, 2 past the rim (tails and claws; at brim the mound), 0 never */
  function allowed(c, dir) { const v = c.view(dir), key = '_allow' + dir; if (c[key]) return c[key]; const n = c.W * c.H, o = new Uint8Array(n), top = new Array(c.W).fill(1e9), bot = new Array(c.W).fill(-1);
    for (let y = 0; y < c.H; y++) for (let x = 0; x < c.W; x++) if (v.part[y * c.W + x] === 'in') { o[y * c.W + x] = 1; top[x] = Math.min(top[x], y); bot[x] = Math.max(bot[x], y); }
    const xs = top.map((t, x) => (t < 1e9 ? x : -1)).filter((x) => x >= 0), x0 = xs[0], x1 = xs[xs.length - 1], at = (x) => Math.max(x0, Math.min(x1, x));
    for (let y = 0; y < c.H; y++) for (let x = 0; x < c.W; x++) { const i = y * c.W + x; if (o[i]) continue; const t = top[at(x)], b = bot[at(x)], line = x < x0 || x > x1 ? (t + b) / 2 : t; if (y < line && !(c.keep && c.keep(v.part[i]))) o[i] = 2; }
    return (c[key] = o); }

  const key = (a) => (a.stand ? a.near + a.step * 0.001 : a.layer);
  function compose(c, laid, step, dir) {
    const n = c.steps.indexOf(step), W = c.W, own = new Int16Array(W * c.H).fill(-1), v = c.view(dir), rgba = new Uint8ClampedArray(v.rgba), ok = allowed(c, dir);
    if (c.bed && n >= 0) c.bed(rgba, v, dir, n, laid);
    laid.map((a, i) => [a, i]).filter(([a]) => a.step <= n).sort((p, q) => p[0].order - q[0].order || p[1] - q[1]).forEach(([a, i]) => stamp(a, i, own, rgba, W, c.H, ok));
    return { w: W, h: c.H, rgba, own, view: v };
  }
  function stamp(a, i, own, rgba, W, H, ok) { const m = a.pic.im; for (let y = 0; y < m.h; y++) for (let x = 0; x < m.w; x++) { const p = y * m.w + x; if (!m.rgba[p * 4 + 3]) continue; const X = a.X + x, Y = a.Y + y; if (X < 0 || Y < 0 || X >= W || Y >= H) continue; const k = Y * W + X; if (!ok[k]) continue; own[k] = i; if (rgba) rgba.set(m.rgba.subarray(p * 4, p * 4 + 4), k * 4); } }
  // the smallest patch left of any animal: small shells count with their own kind, for they are clumps
  function fragments(own, laid, W, H) { const seen = new Uint8Array(W * H), bad = []; const id = (i) => (own[i] < 0 ? null : SHELLS[laid[own[i]].k] ? laid[own[i]].k : own[i]);
    for (let s = 0; s < W * H; s++) { if (seen[s] || own[s] < 0) continue; const q = [s], me = id(s); seen[s] = 1; for (let h = 0; h < q.length; h++) { const x = q[h] % W, y = (q[h] - x) / W; for (let dy = -1; dy <= 1; dy++) for (let dx = -1; dx <= 1; dx++) { const X = x + dx, Y = y + dy; if (X < 0 || Y < 0 || X >= W || Y >= H) continue; const j = Y * W + X; if (!seen[j] && own[j] >= 0 && id(j) === me) { seen[j] = 1; q.push(j); } } }
      if (q.length < 4) bad.push(q); } return bad; }
  // the same question near one animal only, and stopping at the first crumb
  function crumb(own, laid, W, H, b) { const id = (i) => (own[i] < 0 ? null : SHELLS[laid[own[i]].k] ? laid[own[i]].k : own[i]);
    for (let y = b[1]; y <= b[3]; y++) for (let x = b[0]; x <= b[2]; x++) { const s = y * W + x; if (own[s] < 0) continue; const me = id(s), q = [s]; for (let h = 0; h < q.length && q.length < 4; h++) { const X0 = q[h] % W, Y0 = (q[h] - X0) / W; for (let dy = -1; dy <= 1; dy++) for (let dx = -1; dx <= 1; dx++) { const X = X0 + dx, Y = Y0 + dy, j = Y * W + X; if (X < 0 || Y < 0 || X >= W || Y >= H || own[j] < 0 || q.indexOf(j) >= 0 || id(j) !== me) continue; q.push(j); } }
      if (q.length < 4) return true; } return false; }
  // a claw or a tail over the rim still hangs on its body: every part outside is joined to a part in the mouth
  function floats(a, ok, W) { const m = a.pic.im, on = (i) => m.rgba[i * 4 + 3] && ok[(a.Y + Math.floor(i / m.w)) * W + a.X + i % m.w], kind = (i) => ok[(a.Y + Math.floor(i / m.w)) * W + a.X + i % m.w], n = m.w * m.h, seen = new Uint8Array(n), q = []; for (let i = 0; i < n; i++) if (on(i) && kind(i) === 1) { seen[i] = 1; q.push(i); }
    for (let h = 0; h < q.length; h++) { const x = q[h] % m.w, y = (q[h] - x) / m.w; for (let dy = -1; dy <= 1; dy++) for (let dx = -1; dx <= 1; dx++) { const X = x + dx, Y = y + dy, j = Y * m.w + X; if (X < 0 || Y < 0 || X >= m.w || Y >= m.h || seen[j] || !on(j)) continue; seen[j] = 1; q.push(j); } }
    for (let i = 0; i < n; i++) if (on(i) && !seen[i]) return true; return false; }
  const NUDGE = []; for (let y = -3; y <= 3; y++) for (let x = -3; x <= 3; x++) NUDGE.push([x, y, Math.hypot(x, y)]); NUDGE.sort((a, b) => a[2] - b[2] || a[1] - b[1] || a[0] - b[0]);

  // the seed kept for this look and facing in catchSeeds.js: one for all facings, or eight
  const seedOf = (c, look, dir) => { const t = (root.CatchSeeds[c.seeds || c.id] || {})[look]; return Array.isArray(t) ? t[dir] : t || 0; };
  // a standing fish is told by its fluke: side views first; the flounder by its pale belly
  const pic_ = (a) => (a.pic.stand ? (a.k === 'flounder' ? [0, 0, 1, 3, 4, 3, 2, 1] : [3, 1, 0, 1, 3, 1, 0, 1])[a.head] : 0);
  function settle(c, look, dir, seed) {
    if (seed == null) seed = seedOf(c, look, dir);
    const plan = list(c, look, c.steps[c.steps.length - 1], seed), W = c.W, H = c.H, ok = allowed(c, dir), B = F.cam(dir, c.stepOf ? c.stepOf(dir) : 0), laid = [], brim = c.brim == null ? c.steps.length - 1 : c.brim, notes = [];
    let under = null, first = 0, gone = 0;
    for (const p of plan) {
      under = new Uint8Array(W * H); for (const q of laid) for (let y = 0; y < q.pic.im.h; y++) for (let x = 0; x < q.pic.im.w; x++) if (q.pic.im.rgba[(y * q.pic.im.w + x) * 4 + 3]) under[(q.Y + y) * W + q.X + x] = 1;
      const cover = (i) => under[i], ground = new Int16Array(W * H).fill(-1); laid.map((q, i) => [q, i]).sort((p, q) => p[0].order - q[0].order || p[1] - q[1]).forEach(([q, i]) => stamp(q, i, ground, null, W, H, ok));
      const last = laid.reduce((t, q) => Math.max(t, q.order), -1e9);
      // `screen`: a place and a heading as the picture shows them, the same in every facing (a round pail has no front)
      const lx = p.screen ? p.x * B.c + p.y * B.s : p.x, ly = p.screen ? -p.x * B.s + p.y * B.c : p.y, hd = p.screen ? p.h || 0 : (p.h || 0) - dir;
      const at = F.project([lx, ly, c.surface(p.step)], B, c.cx, c.cy), near = -(lx * B.s + ly * B.c); let best = null;
      const heads = SHELLS[p.k] ? [0] : p.turn || [0];
      for (const t of heads) { if (c.turnCost && t && dir % 2 && mod(hd + t, 8) % 4 === 0) continue;   // in an angled tray a fish turned to stand straight up the picture looks as if it stood
        const pic = picture(p, mod(hd + t, 8)), m = pic.im;
        const X0 = pic.stand ? at[0] - m.w / 2 : at[0] - m.w / 2, Y0 = pic.stand ? F.project([lx, ly, c.floor || 0], B, c.cx, c.cy)[1] - m.h + (p.up ? -p.up : 0) + 1 : at[1] - m.h / 2 - (p.up || 0);
        for (const [dx, dy, d] of NUDGE) { if (d > (p.loose == null ? c.loose || 2 : p.loose)) continue;
          const a = Object.assign({}, p, { pic, X: Math.round(X0) + dx, Y: Math.round(Y0) + dy, order: p.back ? -5000 + near : pic.stand ? near * 100 : LOOSE[p.k] ? p.step * 1000 + laid.length : p.step * 40 - 20 + near * 10, head: mod(hd + t, 8) }), s = judge(a);
          if (s != null && (!best || s + d * 1.0 + Math.abs(t) * (c.turnCost || 1.5) < best.s)) best = { a, s: s + d * 1.0 + Math.abs(t) * (c.turnCost || 1.5) }; } }
      if (best) { laid.push(best.a); if (p.step === 1) gone += best.a.hid || 0; if (!p.step) { const o = new Int16Array(W * H).fill(-1); laid.map((q, i) => [q, i]).sort((p, q) => p[0].order - q[0].order || p[1] - q[1]).forEach(([q, i]) => stamp(q, i, o, null, W, H, ok)); first = o.reduce((n, v) => n + (v >= 0 ? 1 : 0), 0); } } else notes.push(p.k + ' of step ' + c.steps[p.step] + ' found no place');
      function judge(a) {
        const m = a.pic.im; let inn = 0, past = 0, cut = 0, wrong = 0; const zone = c.zone && c.zone(a.step, dir, !!LOOSE[a.k]);
        for (let y = 0; y < m.h; y++) for (let x = 0; x < m.w; x++) { const i = y * m.w + x; if (!m.rgba[i * 4 + 3]) continue; const X = a.X + x, Y = a.Y + y; if (X < 0 || Y < 0 || X >= W || Y >= H) return null; const k = ok[Y * W + X]; if (k === 1) inn++; else if (k === 2) { past++; if (!(a.pic.out && a.pic.out(i)) && a.step < brim) wrong++; } else cut++; if (k && zone && !a.over && !(a.pic.out && a.pic.out(i)) && !zone(X, Y)) wrong++; }
        if (past && inn && !SHELLS[a.k] && floats(a, ok, W)) return null;
        if (wrong || inn + past < Math.min(4, m.n)) return null; if (a.step >= brim && c.mound && !a.pic.stand && !a.over && a.Y < c.mound(dir)) return null;
        if (SHELLS[a.k] && cut && a.step < brim && cut > m.n / 2) return null;
        // the top of the mound is held up from below: no shell stands alone in the air
        if (LOOSE[a.k] && a.step >= brim) { for (let x = 0; x < m.w; x++) { let b = -1; for (let y = 0; y < m.h; y++) if (m.rgba[(y * m.w + x) * 4 + 3]) b = y; if (b < 0) continue; const j = (a.Y + b + 1) * W + a.X + x; if (ok[j] === 2 && !under[j]) return null; } }
        // the older ones as they lie now, then this one in its place among them; only what is near it can have changed
        const all = laid.concat([a]), me = all.length - 1; let own, touch = 0, seen = 0, lost = 0;
        if (last <= a.order) { own = ground.slice(); stamp(a, me, own, null, W, H, ok); }
        else { own = new Int16Array(W * H).fill(-1); all.map((q, i) => [q, i]).sort((p, q) => p[0].order - q[0].order || p[1] - q[1]).forEach(([q, i]) => stamp(q, i, own, null, W, H, ok)); }
        const box = [Math.max(0, a.X - 1), Math.max(0, a.Y - 1), Math.min(W - 1, a.X + m.w), Math.min(H - 1, a.Y + m.h)]; if (crumb(own, all, W, H, box)) return null;
        for (let y = box[1]; y <= box[3]; y++) for (let x = box[0]; x <= box[2]; x++) { const i = y * W + x; if (own[i] !== me) continue; seen++; for (const j of [i - 1, i + 1, i - W, i + W]) if (own[j] >= 0 && own[j] !== me && all[own[j]].k === a.k && !SHELLS[a.k]) touch++; }
        if (seen < Math.min(4, m.n)) return null;
        // what went in first stays in sight: at half more than half of it, later as much as can be
        if (a.step) { let hid = 0; for (let i = 0; i < W * H; i++) if (ground[i] >= 0 && own[i] !== ground[i] && !laid[ground[i]].step) hid++; if (a.step === 1 && gone + hid > first * 0.42) return null; lost += hid * (a.step === 1 ? 0.5 : 0.2); a.hid = hid; }
        if (a.k === 'clam' && c.airy) { let t = 0, r = 0; for (let y = box[1]; y <= box[3]; y++) for (let x = box[0]; x <= box[2]; x++) { const i = y * W + x; if (own[i] !== me) continue; for (const j of [i - 1, i + 1, i - W, i + W]) { if (own[j] >= 0 && own[j] !== me) t++; else if (own[j] < 0 && c.view(dir).part[j] === 'lip') r++; } } if (t > 4) return null; lost += t * 0.3 + r * 0.35; }
        if (LOOSE[a.k]) { let fresh = 0; for (let i = 0; i < W * H; i++) if (own[i] === me && !cover(i)) fresh++; if (a.step < brim && fresh < 2) return null; } if (c.score) lost = c.score(a, own, me);
        return (m.n - seen) * (SHELLS[a.k] ? 1.2 : 0.25) + touch * (c.apart || 0.12) + lost + (pic_(a) || 0);
      }
    }
    laid.notes = notes; return laid;
  }
  const catchPixels = (r) => { let n = 0; for (let i = 0; i < r.own.length; i++) if (r.own[i] >= 0) n++; return n; };
  root.CatchFill = { list, settle, seedOf, compose, allowed, fragments, floats, catchPixels, random, picture, SHELLS, CRUST };
})(typeof globalThis !== 'undefined' ? globalThis : this);
