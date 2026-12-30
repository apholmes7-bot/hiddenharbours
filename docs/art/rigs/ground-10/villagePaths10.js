/* Hidden Harbours, ground pass 10: two more pavings for the village, laid through road kit v4 (../road-path-kit-v4).

     cobble    rounded beach stones a hand to a foot across, set tight, grey with some red
     flag      irregular flagstones, half a metre to a metre, grey and red, as they came off the shore

   A route asks for one by its `surf`, on the kit's own classes, and everything else about the route is the kit's: the curve,
   the width at each point, the round union where two meet, who gives way to whom, the snow.

     net = RoadKit4.network([{id, cls: 'walk', surf: 'flag', pts: [[x, y, wMetres] ...], sills: [2.5], fray: [0, 1.2]}, ...], {w, h, seed})
     RoadKit4.paint(tile, net);  VillagePaths10.paint(tile, net, {season})        the kit skips a surface it does not know; this one lays it

   sills   metres along the route where a row of long stones lies across it: a gate, a change of kind
   fray    metres over which the paving comes apart at its [start, end], so it can run out into earth

   A stone is laid whole or not at all. The stones lie in scene texels, not along the curve, so none is bent on a corner or cut where
   two walks join; the curve says how worn each is and how much of the edge the grass has taken. No outline, no speckle: a stone is
   one flat tone, or two where feet have polished it. Its joints are soil in the middle of the way and grass towards the sides. */
(function (root) {
  'use strict';
  const P = root.PxLang, K8 = root.PxKit8, TL = root.TerrainLight6, RK = root.RoadKit4, G10 = root.GroundRig10;
  if (!P || !K8 || !TL || !RK || !G10) throw new Error('villagePaths10: the pass 9 kit, groundRig10 and roadPathRig4 must load first');
  const { hash2, clamp } = P, CL = TL.CL, vn = TL.vn, M = RK.PPM;
  const sm = (a, b, x) => { const t = clamp((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t); };

  /* local stone, held near summer grass in brightness: grey shore stone, and the island's red sandstone */
  const PALS = {
    vpGreyA: ['#6c6a62', .4, CL.ROCK], vpGreyB: ['#76736a', .4, CL.ROCK], vpGreyC: ['#63625c', .4, CL.ROCK],
    vpRedA: ['#725649', .4, CL.ROCK], vpRedB: ['#7d5f50', .4, CL.ROCK], vpJoint: ['#594838', .6, CL.SOIL], vpTrod: ['#625648', .5, CL.SOIL],
  };
  const KINDS = {
    cobble: { label: 'rounded beach cobble', foot: 'stone', grip: .74, pitch: 8.8, jit: .55, red: .13, gap: .9, dome: .55, round: 1 },
    flag: { label: 'irregular flagstone', foot: 'stone', grip: .82, pitch: 15.5, jit: .85, red: .24, gap: 1.1, dome: .12, round: 0 },
  };
  const SEED = 910;

  function paint(t, net, o) {
    o = o || {}; const season = o.season || 'summer', { W, H, N, role, rid, E, D, S } = net, PA = {};
    if (!net.routes.some(q => KINDS[q.surf])) return net;
    for (const k in PALS) PA[k] = K8.pal(t, PALS[k][0], PALS[k][1], PALS[k][2]);
    const grass = (r) => K8.ramp(t, G10.ramp(r, season), CL.VEG), GA = grass('turfA'), GB = grass('turfB'), GC = grass('turfC');
    const surf = (i) => { const q = role[i] === 1 && rid[i] >= 0 ? net.routes[rid[i]] : null; return q && KINDS[q.surf] ? q : null; };
    const U = net.U || (net.U = new Int32Array(N));

    /* one stone of a kind: where it lies, how big, what colour, and whether it is there at all */
    const stones = {};
    function stone(kind, gx, gy) {
      const id = kind + gx + ',' + gy; let s = stones[id]; if (s !== undefined) return s;
      const K = KINDS[kind], sd = SEED + (kind === 'flag' ? 50 : 0), h = (k) => hash2(gx, gy, sd + k), p = K.pitch;
      const x = (gx + .5 + (gy & 1 ? .5 : 0) + (h(1) - .5) * K.jit) * p, y = (gy + .5 + (h(2) - .5) * K.jit) * p * (K.round ? .84 : .8), xi = Math.floor(x), yi = Math.floor(y);
      s = { x, y, wt: (h(3) - .5) * p * (K.round ? .22 : .5), sq: K.round ? .9 + h(4) * .5 : 1, tilt: (h(5) - .5) * 1.2, id: 1 + ((gx * 73856093 ^ gy * 19349663 ^ sd) & 0x3fffffff), on: false, h };
      if (xi >= 0 && yi >= 0 && xi < W && yi < H) {
        const i = yi * W + xi, q = surf(i);
        if (q && q.surf === kind) {
          /* laid if the whole of it fits inside the way; towards a frayed end fewer are left */
          const need = p * .4, len = q.sp.len / M, at = S[i] / M, fr = q.fray || [0, 0];
          const drift = vn(x / 17, y / 13, SEED + 24); let keep = E[i] - need - (h(6) - .5) * p * .3 > 0 ? 1 : 0; if (K.round && E[i] < q.hwc * .45) keep *= sm(.3, .55, drift + E[i] / q.hwc);
          if (fr[0]) keep *= sm(0, fr[0], at + .15); if (fr[1]) keep *= sm(0, fr[1], len - at + .15);
          s.on = keep >= 1 || h(7) * .5 + drift * .5 < keep; s.worn = Math.abs(D[i]) / q.hwc + (vn(x / 9, y / 9, SEED + 23) - .5) * .5 < .42;
          const c = h(8), red = c < K.red; s.pal = red ? (h(9) < .5 ? PA.vpRedA : PA.vpRedB) : h(9) < .45 ? PA.vpGreyA : h(9) < .78 ? PA.vpGreyB : PA.vpGreyC;
        }
      }
      return (stones[id] = s);
    }
    const put = (i, pal, band, h, mk) => { t.pal[i] = pal; t.band[i] = clamp(band, 0, 4); t.h[i] = h + (net.zr[i] + net.zg[i]) * RK.HU; t.mark[i] = mk; if (t.lock) t.lock[i] = 1; };
    /* a joint: earth, or the grass that has come up in it. Grass comes in tufts a few texels wide, never as single texels */
    const joint = (i, x, y, side) => {
      const f = vn(x / 7, y / 5, SEED + 20) * .65 + vn(x / 3.2, y / 2.6, SEED + 21) * .35, g = f + side * .75 > .82;
      if (g) put(i, f > .62 ? GB : f < .36 ? GC : GA, 2, .22, 0); else put(i, side < .5 ? PA.vpTrod : PA.vpJoint, 2, -.22, 0);
    };

    /* the ground beside the way, near enough for a stone laid at its edge to reach over: the stone goes on, whole */
    const near = new Int16Array(N).fill(-1), R = 9;
    for (let i = 0; i < N; i++) { const q = surf(i); if (!q || E[i] > 3) continue; const x = i % W, y = (i / W) | 0; for (let v = Math.max(0, y - R); v <= Math.min(H - 1, y + R); v++) for (let u = Math.max(0, x - R); u <= Math.min(W - 1, x + R); u++) if (!role[v * W + u]) near[v * W + u] = q.k; }
    for (let i = 0; i < N; i++) {
      const own = surf(i), q = own || (near[i] >= 0 ? net.routes[near[i]] : null); if (!q) continue; const x = i % W, y = (i / W) | 0, kind = q.surf, K = KINDS[kind], p = K.pitch, side = own ? clamp(1 - E[i] / q.hwc, 0, 1) : 1, d = own ? Math.abs(D[i]) / q.hwc : 1;
      /* a sill: long stones laid across, a hand and a half deep */
      const at = S[i] / M, sl = !own ? -1 : (q.sills || []).findIndex(v => Math.abs(at - v) < .125);
      if (sl >= 0 && E[i] > .5) {
        const L = .46 * M, v = (D[i] + 4096) / L + hash2(sl, q.k, SEED + 30) * .7, j = Math.floor(v), off = Math.abs(at - q.sills[sl]) * M, e = Math.min(v - j, 1 - v + j) * L;
        if (e < .75 || off > 3.4) put(i, PA.vpJoint, 2, -.2, 0); else { const id = 1 + ((j * 7919 + sl * 131 + q.k * 17) & 0xffff), h = hash2(j, sl, SEED + 31); U[i] = id; put(i, h < .3 ? PA.vpRedA : h < .7 ? PA.vpGreyB : PA.vpGreyA, 2, .3, id); }
        continue;
      }
      const py = p * (K.round ? .84 : .8), gy = Math.floor(y / py); let a = null, b = null, fa = 1e9, fb = 1e9;
      for (let v = gy - 2; v <= gy + 2; v++) { const gx = Math.floor(x / p - (v & 1 ? .5 : 0)); for (let u = gx - 2; u <= gx + 2; u++) {
        const s = stone(kind, u, v), dx = x + .5 - s.x, dy = y + .5 - s.y, f = Math.hypot(dx + dy * s.tilt * (K.round ? .3 : .25), dy * s.sq) - s.wt; if (f < fa) { fb = fa; b = a; fa = f; a = s; } else if (f < fb) { fb = f; b = s; }
      } }
      if (!own && (!a.on || fb - fa < K.gap + (K.round ? .7 : 1.7) || (K.round && fa > p * .44))) continue;
      if (!a.on) { if (side > .5 || (q.fray && (q.fray[0] || q.fray[1]))) continue; joint(i, x, y, side); continue; }      // no stone: the ground it was laid on
      const gone = vn(x / 11, y / 9, SEED + 22), gap = K.gap + side * side * (K.round ? .7 : 1.7) + (gone - .5) * (K.round ? .3 : 1.5), worn = K.round ? a.worn : d + (vn(x / 9, y / 9, SEED + 23) - .5) * .5 < .42;
      if (fb - fa < gap || (K.round && fa > p * (.44 + .1 * (1 - side)))) { if (b && !b.on && side > .6 && fb - fa < gap * .6) continue; joint(i, x, y, side); continue; }
      const r = clamp(fa / (p * .5), 0, 1), dome = K.dome * (worn ? .45 : 1) * (1 - r * r);
      U[i] = a.id; put(i, a.pal, worn ? 3 : 2, .3 + dome, a.id);
    }
    /* no texel stands alone: one that matches none of its four neighbours takes after the one beside it */
    for (let y = 1; y < H - 1; y++) for (let x = 1; x < W - 1; x++) {
      const i = y * W + x; if (!surf(i) || !surf(i - W) || !surf(i + W)) continue; const like = (j) => t.pal[j] === t.pal[i] && t.band[j] === t.band[i]; if (like(i - 1) || like(i + 1) || like(i - W) || like(i + W)) continue;
      const j = t.pal[i - 1] === t.pal[i + 1] ? i - 1 : i - W; t.pal[i] = t.pal[j]; t.band[i] = t.band[j]; t.h[i] = t.h[j]; t.mark[i] = t.mark[j];
    }
    return net;
  }
  root.VillagePaths10 = { KINDS, PALS, paint };
})(typeof globalThis !== 'undefined' ? globalThis : this);
