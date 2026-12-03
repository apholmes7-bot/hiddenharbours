'use strict';
/* pixel-pass.cjs: the Nine Mile Creek fish plant's night picture, baked after the kit's own light. Node 18+, built-ins only.
   Used by bake.cjs. (The plant's despeckle, the owner's no-dither law, lives in the kit's own render since 1.1.0, so the
   editor's set-piece baker gets it too; bake.cjs runs it over this overlay through NF.despeckle.)

   nightOverlay(NF, key, opts, sky, lampOf)  THE NIGHT PICTURE, with the lamps' shadows. The game darkens a scene at night and
     draws a lit picture over the darkness (StoreFront's night sprites, sorting order 32765 over the overlay's 32760): only
     what glows or is lit by its own lamps, transparent elsewhere. This renders the piece's G-buffer twice under the night sky:
     unlit (the reference) and with every emitter on (windows, roof lights, lamp lenses), and then lights each surface pixel
     from the piece's own lamps (anchors().lights) through the kit's banded lamp term, but ONLY from the lamps that can see
     it: a shadow ray from the pixel's model point to each lamp is tested against every face near that lamp, so a sign
     board shades the wall under it and a hood shades its own bracket. Pixels the lamps cannot reach stay transparent. */

// ---- shadow rays ------------------------------------------------------------------------------------------------------
// Möller-Trumbore on a fan of each face; true when the open segment P->L crosses any triangle
function blocked(P, L, tris) {
  const dx = L[0] - P[0], dy = L[1] - P[1], dz = L[2] - P[2];
  for (let t = 0; t < tris.length; t += 9) {
    const e1x = tris[t + 3] - tris[t], e1y = tris[t + 4] - tris[t + 1], e1z = tris[t + 5] - tris[t + 2], e2x = tris[t + 6] - tris[t], e2y = tris[t + 7] - tris[t + 1], e2z = tris[t + 8] - tris[t + 2];
    const px = dy * e2z - dz * e2y, py = dz * e2x - dx * e2z, pz = dx * e2y - dy * e2x, det = e1x * px + e1y * py + e1z * pz;
    if (det > -1e-9 && det < 1e-9) continue;
    const inv = 1 / det, sx = P[0] - tris[t], sy = P[1] - tris[t + 1], sz = P[2] - tris[t + 2], u = (sx * px + sy * py + sz * pz) * inv; if (u < 0 || u > 1) continue;
    const qx = sy * e1z - sz * e1y, qy = sz * e1x - sx * e1z, qz = sx * e1y - sy * e1x, v = (dx * qx + dy * qy + dz * qz) * inv; if (v < 0 || u + v > 1) continue;
    const s = (e2x * qx + e2y * qy + e2z * qz) * inv; if (s > 1e-4 && s < 0.999) return true;
  }
  return false;
}
// the triangles that can shade a lamp's sphere, minus the lamp's own housing (any face with a corner within 0.3 m of it)
function trisNear(faces, lamp) {
  const out = [], r = lamp.r + 0.2, p = lamp.p;
  for (const f of faces) { const v = f.v; let x0 = 1e9, x1 = -1e9, y0 = 1e9, y1 = -1e9, z0 = 1e9, z1 = -1e9, own = false;
    for (const q of v) { if (q[0] < x0) x0 = q[0]; if (q[0] > x1) x1 = q[0]; if (q[1] < y0) y0 = q[1]; if (q[1] > y1) y1 = q[1]; if (q[2] < z0) z0 = q[2]; if (q[2] > z1) z1 = q[2];
      if (Math.hypot(q[0] - p[0], q[1] - p[1], q[2] - p[2]) < 0.3) own = true; }
    if (own) continue;
    const cx = Math.max(x0, Math.min(p[0], x1)), cy = Math.max(y0, Math.min(p[1], y1)), cz = Math.max(z0, Math.min(p[2], z1)); if (Math.hypot(cx - p[0], cy - p[1], cz - p[2]) > r) continue;
    for (let t = 1; t + 1 < v.length; t++) out.push(v[0][0], v[0][1], v[0][2], v[t][0], v[t][1], v[t][2], v[t + 1][0], v[t + 1][1], v[t + 1][2]); }
  return out;
}

// ---- the night overlay ------------------------------------------------------------------------------------------------
function nightOverlay(NF, key, opts, sky, lampOf) {
  const fr = NF.frame(key, 4, opts), gb = fr.gb, W = fr.W, H = fr.H, N = W * H, faces = fr.mdl.faces;
  const lights = (NF.anchors(key, 4, opts).lights || []).map(l => Object.assign({ id: l.id, kind: l.kind, p: l.at }, lampOf(l)));
  const base = NF.relight(fr, sky, Object.assign({}, opts, { lit: 0, lights: [] })), glow = NF.relight(fr, sky, Object.assign({}, opts, { lit: 1, lights: [] }));
  const out = new Uint8ClampedArray(N * 4), same = (a, b, i) => a[i * 4] === b[i * 4] && a[i * 4 + 1] === b[i * 4 + 1] && a[i * 4 + 2] === b[i * 4 + 2];
  let emitters = 0;
  for (let i = 0; i < N; i++) if (gb.a[i] && gb.em[i] && !same(base, glow, i)) { out.set(glow.subarray(i * 4, i * 4 + 4), i * 4); emitters++; }
  // per pixel, the set of lamps that reach it and can see it
  const near = lights.map(l => trisNear(faces, l)), setOf = new Map(), key2 = new Int32Array(N).fill(-1), sets = [];
  let tested = 0, shaded = 0;
  for (let i = 0; i < N; i++) { if (!gb.a[i] || gb.em[i]) continue;
    const X = gb.X[i], Y = gb.Y[i], Z = gb.Z[i], nx = gb.nx[i], ny = gb.ny[i], nz = gb.nz[i], P = [X + nx * 0.03, Y + ny * 0.03, Z + nz * 0.03]; let mask = 0, reach = 0;
    for (let k = 0; k < lights.length; k++) { const l = lights[k], dx = l.p[0] - X, dy = l.p[1] - Y, dz = l.p[2] - Z, d = Math.hypot(dx, dy, dz); if (d > l.r || (nx * dx + ny * dy + nz * dz) / (d || 1e-3) <= 0.02) continue;
      reach++; tested++; if (blocked(P, l.p, near[k])) { shaded++; continue; } mask |= 1 << k; }
    if (!mask) continue; let s = setOf.get(mask); if (s == null) { s = sets.length; setOf.set(mask, s); sets.push(mask); } key2[i] = s; }
  // a pixel the lamp lifts by less than about one band is left to the dark: on a textured ground those are a grey fringe of
  // single steps under the pool, which read as noise against the game's near-black night
  const lum = (a, i) => 0.299 * a[i * 4] + 0.587 * a[i * 4 + 1] + 0.114 * a[i * 4 + 2], minLift = opts.minLift == null ? 20 : opts.minLift;
  let lampLit = 0;
  for (let s = 0; s < sets.length; s++) { const m = sets[s], L = lights.filter((l, k) => m & (1 << k)), img = NF.relight(fr, sky, Object.assign({}, opts, { lit: 0, lights: L }));
    for (let i = 0; i < N; i++) if (key2[i] === s && lum(img, i) - lum(base, i) >= minLift) { out.set(img.subarray(i * 4, i * 4 + 4), i * 4); lampLit++; } }
  return { w: W, h: H, px: fr.cell.px, py: fr.cell.py, rgba: out, stats: { lamps: lights.length, emitters, lampLit, rayTests: tested, shadowed: shaded, lampSets: sets.length }, lights };
}

// how bright and how far each kind of lamp throws (the overlay's own numbers; the game's SceneLights are LightPresets')
function plantLamp(l) {
  const k = (l.kind || '') + ' ' + (l.id || '');
  if (/gooseneck/.test(k)) return { c: '#ffd890', I: 1.1, r: 2.1 };
  if (/flood/.test(k)) return { c: '#f2f0e0', I: 1.0, r: 4.5 };
  if (/dock/.test(k)) return { c: '#ffd890', I: 0.95, r: 3.2 };
  return { c: '#ffc774', I: 0.9, r: 2.6 };
}

// the night sky the overlay is lit under: the kit's own night, with its moon and sky light scaled by spec.ambient. The game's
// night is a multiply of about 0.02-0.06 over the day picture, near black; the kit's night (auto-exposed for a moonlit
// picture) is several bands brighter, so at full ambient every lamp pool would carry a ring of moonlight that the game's
// darkness around it does not have. At 0.25 a pool's outer band sits on the ramps' bottom steps and the warm light is the lamp's.
function nightSky(WeatherSky, spec) {
  const s = WeatherSky.at(spec), k = spec.ambient == null ? 1 : spec.ambient;
  return Object.assign({}, s, { sunI: s.sunI * k, skyI: s.skyI * k, amb: s.amb * k, wa: s.wa * k });
}

module.exports = { nightOverlay, nightSky, plantLamp, blocked, trisNear };
