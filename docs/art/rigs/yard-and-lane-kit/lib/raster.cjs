'use strict';
/* raster.cjs: the kit's own small rasteriser. Plan metres in (e east, n north, z up), pixels out, at the game's camera:
   32 px a metre across, sin 40 x 32 = 20.569 px a metre of ground north, cos 40 x 32 = 24.513 px a metre of height.
   Faces are flat polygons with a flat tone each (or a tone chosen per pixel from the face's own plan point, for laid
   patterns); a depth buffer keeps the nearest face. No light maps, no textures, no anti-aliasing, alpha 0 or 255.

   LEAN. A standing run that goes north and south is seen end on by this camera, so its picture collapses to a pole.
   The yard pieces that stand (hedge, picket fence, gate) are drawn with a small lean: every metre of height also steps
   `lean` pixels west on the screen. That shows the run's EAST face beside its top. An east-west run drawn with the same
   lean is unchanged along its length (each row of its south face just slides west as a whole), so the two directions of
   one family share one projection and meet without a seam. Ground pieces have no height and no lean. */
const PPM = 32, ELEV = 40 * Math.PI / 180, DEPTH = PPM * Math.sin(ELEV), LIFT = PPM * Math.cos(ELEV);

function canvas(lean, z0) {
  const px = new Map();   // key "x,y" -> { d, c:[r,g,b] }
  const L = lean || 0, Z0 = z0 || 0;   // z0: the height that stands straight over the ground point (the lean's hinge)
  const proj = (p) => [PPM * p[0] - L * (p[2] - Z0), -DEPTH * p[1] - LIFT * p[2]];
  const depth = (p) => p[0] * L / PPM - p[1] * LIFT / DEPTH + p[2];      // larger = nearer the camera
  const view = [L / PPM, -LIFT / DEPTH, 1];
  /* a flat polygon (3D points, any winding). col: [r,g,b] or fn(point3) -> [r,g,b] | null (null leaves the pixel). o.bias
     nudges depth so coplanar decals win; o.twoSided draws a back face too. Returns how many pixels it wrote. */
  function face(P, col, o) {
    o = o || {};
    const a = P[0], b = P[1], c = P[2], u = [b[0] - a[0], b[1] - a[1], b[2] - a[2]], v = [c[0] - a[0], c[1] - a[1], c[2] - a[2]];
    let nrm = [u[1] * v[2] - u[2] * v[1], u[2] * v[0] - u[0] * v[2], u[0] * v[1] - u[1] * v[0]];
    // find a non-degenerate triple for the plane
    for (let k = 3; Math.hypot(...nrm) < 1e-12 && k < P.length; k++) { const w = [P[k][0] - a[0], P[k][1] - a[1], P[k][2] - a[2]]; nrm = [u[1] * w[2] - u[2] * w[1], u[2] * w[0] - u[0] * w[2], u[0] * w[1] - u[1] * w[0]]; }
    const S = P.map(proj);
    // screen orientation; a face seen from behind is skipped unless two-sided
    let area = 0; for (let i = 0; i < S.length; i++) { const p = S[i], q = S[(i + 1) % S.length]; area += p[0] * q[1] - q[0] * p[1]; }
    if (Math.abs(area) < 1e-9) return 0;
    const facing = nrm[0] * view[0] + nrm[1] * view[1] + nrm[2] * view[2];
    if (!o.twoSided && o.normal) { const f = o.normal[0] * view[0] + o.normal[1] * view[1] + o.normal[2] * view[2]; if (f <= 1e-9) return 0; }
    void facing;
    // affine maps screen -> plan point on the plane, from three projected vertices
    const s0 = S[0], s1 = S[1], s2 = S[2 < S.length ? 2 : 1];
    let i2 = 2; while (i2 < S.length) { const det = (S[1][0] - s0[0]) * (S[i2][1] - s0[1]) - (S[i2][0] - s0[0]) * (S[1][1] - s0[1]); if (Math.abs(det) > 1e-9) break; i2++; }
    const T = S[i2], Pt = P[i2], det = (s1[0] - s0[0]) * (T[1] - s0[1]) - (T[0] - s0[0]) * (s1[1] - s0[1]);
    void s2;
    const at = (x, y) => { const l1 = ((x - s0[0]) * (T[1] - s0[1]) - (T[0] - s0[0]) * (y - s0[1])) / det, l2 = ((s1[0] - s0[0]) * (y - s0[1]) - (x - s0[0]) * (s1[1] - s0[1])) / det;
      return [a[0] + (b[0] - a[0]) * l1 + (Pt[0] - a[0]) * l2, a[1] + (b[1] - a[1]) * l1 + (Pt[1] - a[1]) * l2, a[2] + (b[2] - a[2]) * l1 + (Pt[2] - a[2]) * l2]; };
    let x0 = Infinity, x1 = -Infinity, y0 = Infinity, y1 = -Infinity; for (const s of S) { x0 = Math.min(x0, s[0]); x1 = Math.max(x1, s[0]); y0 = Math.min(y0, s[1]); y1 = Math.max(y1, s[1]); }
    const sg = area > 0 ? 1 : -1; let n = 0;
    for (let y = Math.floor(y0); y <= Math.ceil(y1); y++) for (let x = Math.floor(x0); x <= Math.ceil(x1); x++) {
      const cx = x + 0.5, cy = y + 0.5; let inside = true;
      for (let i = 0; i < S.length && inside; i++) { const p = S[i], q = S[(i + 1) % S.length]; const cr = (q[0] - p[0]) * (cy - p[1]) - (q[1] - p[1]) * (cx - p[0]); if (cr * sg < -1e-9) inside = false; }
      if (!inside) continue;
      const pt = at(cx, cy), d = depth(pt) + (o.bias || 0), k = x + ',' + y, cur = px.get(k);
      if (cur && cur.d >= d) continue;
      const cc = typeof col === 'function' ? col(pt) : col; if (!cc) continue;
      px.set(k, { d, c: cc }); n++;
    }
    return n;
  }
  /* an axis box: e0..e1, n0..n1, z0..z1. cols { top, s, e, w, n } (a missing one is not drawn). */
  function box(e0, e1, n0, n1, z0, z1, cols, o) {
    o = o || {}; const C = cols;
    if (C.top) face([[e0, n0, z1], [e1, n0, z1], [e1, n1, z1], [e0, n1, z1]], C.top, { ...o, normal: [0, 0, 1] });
    if (C.s) face([[e0, n0, z0], [e1, n0, z0], [e1, n0, z1], [e0, n0, z1]], C.s, { ...o, normal: [0, -1, 0] });
    if (C.e) face([[e1, n0, z0], [e1, n1, z0], [e1, n1, z1], [e1, n0, z1]], C.e, { ...o, normal: [1, 0, 0] });
    if (C.w) face([[e0, n0, z0], [e0, n1, z0], [e0, n1, z1], [e0, n0, z1]], C.w, { ...o, normal: [-1, 0, 0] });
    if (C.n) face([[e0, n1, z0], [e1, n1, z0], [e1, n1, z1], [e0, n1, z1]], C.n, { ...o, normal: [0, 1, 0] });
  }
  /* a ground decal over a plan rectangle at height z (default 0): col(pt) per pixel */
  function ground(e0, e1, n0, n1, col, o) { o = o || {}; const z = o.z || 0; return face([[e0, n0, z], [e1, n0, z], [e1, n1, z], [e0, n1, z]], col, { ...o, normal: [0, 0, 1] }); }
  /* the picture: a fixed frame in pixels relative to the ground point (fx0, fy0 inclusive, fw x fh), or the drawn bounds */
  function picture(frame) {
    let x0, y0, w, h;
    if (frame) { x0 = frame.x0; y0 = frame.y0; w = frame.w; h = frame.h; }
    else { let a = Infinity, b = -Infinity, c = Infinity, d = -Infinity; for (const k of px.keys()) { const [x, y] = k.split(',').map(Number); a = Math.min(a, x); b = Math.max(b, x); c = Math.min(c, y); d = Math.max(d, y); }
      if (a === Infinity) throw new Error('raster: empty picture'); x0 = a; y0 = c; w = b - a + 1; h = d - c + 1; }
    const rgba = new Uint8ClampedArray(w * h * 4);
    for (const [k, v] of px) { const [x, y] = k.split(',').map(Number); if (x < x0 || y < y0 || x >= x0 + w || y >= y0 + h) continue; const i = ((y - y0) * w + (x - x0)) * 4; rgba[i] = v.c[0]; rgba[i + 1] = v.c[1]; rgba[i + 2] = v.c[2]; rgba[i + 3] = 255; }
    return { w, h, rgba, px: -x0, py: -y0 };     // px, py: the ground point inside the picture, in pixels from its top-left corner
  }
  return { face, box, ground, picture, proj, depth, px, lean: L };
}

/* frames for laid ground pieces, so neighbours butt: e and n extents in plan metres about the ground point.
   Across: exactly 32 px a metre. Up the screen: ceil(20.569 x metres) rows, so pieces laid at their true spacing meet
   or overlap by under a pixel, never leave a gap. */
function floorFrame(e0, e1, n0, n1) {
  const x0 = Math.round(PPM * e0), w = Math.round(PPM * (e1 - e0));
  const h = Math.ceil(DEPTH * (n1 - n0) - 1e-6), yc = -DEPTH * (n0 + n1) / 2, y0 = Math.round(yc - h / 2);
  return { x0, y0, w, h };
}
const hex = (s) => [parseInt(s.slice(1, 3), 16), parseInt(s.slice(3, 5), 16), parseInt(s.slice(5, 7), 16)];
/* a deterministic hash in [0, 1) of integers */
function hsh(a, b, c) { let h = (Math.imul(a | 0, 374761393) + Math.imul(b | 0, 668265263) + Math.imul(c | 0, 1274126177)) | 0; h = Math.imul(h ^ (h >>> 13), 1274126177); h ^= h >>> 16; return (h >>> 0) / 4294967296; }
module.exports = { PPM, DEPTH, LIFT, ELEV, canvas, floorFrame, hex, hsh };
