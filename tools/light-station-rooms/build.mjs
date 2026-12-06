// The light station's interiors on St Peters: the keepers' house (ground floor and the storey above) and
// the tower's round ground room, plus the furniture those rooms need that the furniture set lacks.
// SOURCE art. Every pixel is written by this script; nothing is painted by hand.
//
//   node tools/light-station-rooms/build.mjs            # write the sheets, rooms.json and the contact sheets
//   node tools/light-station-rooms/build.mjs --check    # re-render; fail if a committed sheet's pixels differ
//   node tools/light-station-rooms/build.mjs --plans    # print the floor plans, 4 characters to the metre
//   node tools/light-station-rooms/build.mjs --cells    # print the plans on the 1 m grid, one character a cell
//
// WHAT IS IN A ROOM SHEET is what BuildingInterior says a room sheet is: the floor and the walls, with what
// hangs on them (clock, barometer, chart, peg rail and oilskins, the mat, the rug). Free-standing furniture
// is separate Y-sorted sprites (Props/, plus the furniture set already in Assets) placed by rooms.json;
// kitchen and bath fixtures are RoomFixturePlan rows. contact/preview_furnished_2x.png draws all of it
// together to check the plan; it is not an asset.
//
// CAMERA, LIGHT AND PALETTE are the interior rig's, copied number for number from
// docs/art/rigs/village-return/houses-kit/Art/interiorIsoRig.js (the rig every Interior_*.png is baked
// from): 32 px = 1 m, orthographic, elevation 40 deg, 45 deg steps, the fixed upper-left key
// LN = (-0.42, 0.72, 0.52), GAIN 3.1, BIAS 2.55, the open-dollhouse cutaway (a wall whose outward face turns more than 0.35 toward the camera is
// dropped), the 1180 x 900 native cell with the floor centre at (590, 560), the union crop and the
// 2048 px packing of InteriorRigBaker / BuildingRigBaker.ChooseGrid.
//
// WHAT IS DIFFERENT, ON PURPOSE (the owner's look rules for this work): every face is quantised to the
// nearest step of its ramp. The rig's ordered (Bayer) dither and its random grime speckle are NOT used,
// so tones are flat and stepped. One pixel of art is one pixel of the sheet (no scaling anywhere).
// The rig's 1 px near-black keyline and its depth-edge darkening (the darker line where a near edge
// overlaps a far one) are NOT drawn either (owner ruling 2026-12-05: no dark outline on anything; shapes
// are separated by tone). Board-wall seams sit half a tone step down (the colour halfway between a
// ramp step and the next darker one), so painted boards do not read as stripes.
//
// FURNITURE drawn from the prop rig's own catalogue (docs/art/rigs/interiorPropRig.js, PropIso.emit) is
// the SAME model the rig would bake: the rig is evaluated verbatim and read only; its faces are painted
// here, through the same camera, without its dither. Nothing under docs/art/rigs/** is modified.
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { encodePng, decodePng } from '../rig-recipes/lib/png.mjs';

const REPO = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../..');
const OUT = 'docs/art/light-station-interiors';
const ARGS = new Set(process.argv.slice(2));

// =====================================================================================================
// 0. The few numbers the brief and the shell decide (change one, re-run, re-import)
// =====================================================================================================
const P = {
  // The keepers' house footprint: lighthouseRig2.js station dwelling (Wd 6.4 x Ln 8.2, chimney on the
  // ridge at +0.22 Ln). House-local metres: origin the floor centre, +x toward the tower (east in rig
  // space), +y north. The entry is on the side wall that faces the tower (+x).
  houseWd: 6.4, houseLn: 8.2, wallT: 0.16,
  // Wall height and storey height are the sage cottage's (Interiors.json: storeyHeightMetres 2.65; the
  // coastal pass stands its plate 0.24 m under that): the same wall height on screen as every cottage.
  plate: 2.41, storey: 2.65,
  doorY: -0.5,            // centre of the entry on the +x wall; 1.0 m wide; tower line is y = -0.9
  chimney: [0, 1.8],      // the exterior stack: x on the ridge, y = +0.22 * Ln
  northGableWindow: false, // owner ruling 2026-12-05: none, as on the exterior (true draws one)
  // The tower's ground room. The brief says round. Inner radius 2.0 m (4 grid cells across); the
  // wall 0.34 m, so the outside is the committed station's rB 2.34 m.
  towerR: 2.0, towerT: 0.34, towerDoorDeg: 270,
};

// =====================================================================================================
// 1. Palette — the rigs' KTC ramps, dark -> light. Copied, not invented.
// =====================================================================================================
const BODY = { // interiorIsoRig.js / interiorPropRig.js BODY
  white: ['#8c928c', '#a6aaa2', '#bfc2b9', '#d5d8cf', '#e7e9e0', '#f3f4ec'],
  cream: ['#8a6f3c', '#a6884b', '#c2a35f', '#d8bd7c', '#e9d59d', '#f5e7c1'],
  red: ['#4a130f', '#671b14', '#88271c', '#a33124', '#bd4230', '#d25a42'],
  sage: ['#3a4636', '#4a5843', '#5c6b52', '#718063', '#889777', '#a1ae90'],
  blue: ['#33454a', '#43585d', '#556d72', '#6a848a', '#849ea3', '#a3b9bd'],
  gold: ['#5e4a12', '#7c6119', '#987a26', '#b39440', '#c8ab5e', '#dbc182'],
  galv: ['#464d51', '#5a6267', '#727c81', '#8c979c', '#a6b1b5', '#c2cccf'],
  steel: ['#565b5f', '#6d7276', '#868b8f', '#a0a5a8', '#bbbfc1', '#d6d9da'],
};
const TRIM = ['#9aa09a', '#b4b8b0', '#ccd0c7', '#e0e2da', '#eef0e8', '#f8f9f2'];
const PLASTER = ['#6f6350', '#877a63', '#a2947a', '#bcae92', '#d3c6a9', '#e7dcc2'];
const WOOD = ['#4f3a24', '#63492d', '#785a39', '#8f7049', '#a6875d', '#bd9f74'];
const FLOORWOOD = ['#563820', '#6c472a', '#855a36', '#9e7247', '#b78c5e', '#cea679'];
const BRICK = ['#3a201a', '#552b20', '#6e3728', '#874634', '#a05743', '#b96b55'];
const DOORDK = ['#100c0f', '#171216', '#20191e', '#2a2127', '#332830'];
const GLASSD = ['#7d9ea6', '#a1c2c6', '#cfe6e8'];
const GLASS_HI = '#dff0f1';
const INK = '#1a1c22';   // near-black for small details only (clock hands, pen, knobs); never an outline
// coastalPass.js (the cottages' stair, partitions and wainscot)
const CP = {
  join: ['#273b36', '#344c44', '#486153', '#617761', '#7b8e73', '#9eaa8b'],
  ivory: ['#575747', '#6e6b55', '#89846a', '#a7a082', '#c3b997', '#dbceaa'],
  oak: ['#30271d', '#463727', '#604b33', '#7a6141', '#927850', '#b2996d'],
  brass: ['#40341e', '#5e4c29', '#7d6837', '#a08a4e', '#bca565', '#d6c48b'],
  iron: ['#19262b', '#26383d', '#3a4d50', '#516566', '#687d79', '#899790'],
  red: ['#422a2c', '#5b3637', '#754547', '#915a59', '#ab7570', '#c28f83'],
  linen: ['#5b5846', '#747059', '#90886c', '#aca286', '#c5b99a', '#ddd0b3'],
  clay: ['#483b2d', '#62503a', '#7e6748', '#9d815c', '#b69a70', '#cbb58d'],
};
// lighthouseRig2.js (the station's own ramps)
const LS = {
  door: ['#1a2c31', '#20343a', '#2c464d', '#3a5c64', '#4a747d', '#5c8f99'],
  flags: ['#4a4a48', '#5c5b57', '#6f6d67', '#838078', '#97938a', '#aba69c'],
  iron: ['#1c2622', '#26332e', '#32423c', '#40534b', '#50655c', '#62786e'],
  brass: ['#4a3514', '#6b4d1c', '#8f6a28', '#b58c3a', '#d4ad55', '#ecd08a'],
  lens: ['#3c5552', '#557571', '#739791', '#98bab2', '#c3dcd4', '#e9f6f1'],
  boards: ['#7c6d52', '#958567', '#ad9d7d', '#c5b595', '#d9cbad', '#e9dec6'],
};
// two-colour lino: three darks of one ramp + three lights of another (the rig's checker ramp shape)
const LINO_KITCHEN = [BODY.sage[1], BODY.sage[2], BODY.sage[3], BODY.cream[3], BODY.cream[4], BODY.cream[5]];
const LINO_BATH = [BODY.blue[1], BODY.blue[2], BODY.blue[3], BODY.white[3], BODY.white[4], BODY.white[5]];

// =====================================================================================================
// 2. Colour, hash, camera — interiorIsoRig.js verbatim
// =====================================================================================================
const DEG = Math.PI / 180, S = 32;
const GAIN = 3.1, BIAS = 2.55;
const LN = (() => { const v = [-0.42, 0.72, 0.52]; const m = Math.hypot(...v); return v.map((c) => c / m); })();
const hex2rgb = (h) => [parseInt(h.slice(1, 3), 16), parseInt(h.slice(3, 5), 16), parseInt(h.slice(5, 7), 16)];
const rgb2hex = (r, g, b) => '#' + [r, g, b].map((n) => Math.max(0, Math.min(255, Math.round(n))).toString(16).padStart(2, '0')).join('');
const mix = (a, b, t) => { const A = hex2rgb(a), B = hex2rgb(b); return rgb2hex(A[0] + (B[0] - A[0]) * t, A[1] + (B[1] - A[1]) * t, A[2] + (B[2] - A[2]) * t); };
const desat = (hex, t) => { const [r, g, b] = hex2rgb(hex); const l = 0.3 * r + 0.59 * g + 0.11 * b; return rgb2hex(r + (l - r) * t, g + (l - g) * t, b + (l - b) * t); };
function hash2(a, b) { let h = (a * 374761393 + b * 668265263) >>> 0; h = (h ^ (h >> 13)) * 1274126177 >>> 0; return ((h ^ (h >> 16)) >>> 0) / 4294967296; }

const ROOM_CANVAS = { W: 1180, H: 900, cx: 590, gy: 560 };   // interiorIsoRig.js
const PROP_CANVAS = { W: 460, H: 460, cx: 230, gy: 330 };    // interiorPropRig.js

function camBasis(dir) {
  const th = dir * Math.PI / 4, e = 40 * DEG;
  return { th, ct: Math.cos(th), stt: Math.sin(th), se: Math.sin(e), ce: Math.cos(e) };
}
function projVert(x, y, z, B, C) {
  const xr = x * B.ct - y * B.stt, yr = x * B.stt + y * B.ct, zr = z;
  return { xr, yr, zr, sx: C.cx + xr * S, sy: C.gy - (yr * B.se + zr * B.ce) * S, d: (yr * B.ce - zr * B.se) };
}
function normal(a, b, c) {
  const ux = b.xr - a.xr, uy = b.yr - a.yr, uz = b.zr - a.zr, vx = c.xr - a.xr, vy = c.yr - a.yr, vz = c.zr - a.zr;
  const nx = uy * vz - uz * vy, ny = uz * vx - ux * vz, nz = ux * vy - uy * vx;
  const m = Math.hypot(nx, ny, nz) || 1; return [nx / m, ny / m, nz / m];
}
const shadeOf = (n, se, ce) => n[0] * LN[0] + (n[1] * se + n[2] * ce) * LN[1] + (-n[1] * ce + n[2] * se) * LN[2];
// the cutaway: keep a wall whose outward normal (nx, ny) is not turned toward the camera
const keepWall = (nx, ny, B) => nx * B.stt + ny * B.ct >= -0.35;

// =====================================================================================================
// 3. The painter: the rig's rasteriser with flat quantisation (no dither), then its post pass without
//    the grime speckle. Returns hex-or-null per pixel.
// =====================================================================================================
function paint(faces, B, MATS, C) {
  const N = C.W * C.H;
  const zbuf = new Float32Array(N).fill(Infinity);
  const rbuf = new Array(N).fill(null), ibuf = new Int16Array(N), bbuf = new Int16Array(N);
  for (const f of faces) {
    const rv = f.v.map(([x, y, z]) => projVert(x, y, z, B, C));
    const n = normal(rv[0], rv[1], rv[2]);
    let sh = shadeOf(n, B.se, B.ce);
    if (sh < 0 && f.b <= -1) sh = shadeOf([-n[0], -n[1], -n[2]], B.se, B.ce) * 0.9;
    const fidx = sh * GAIN + BIAS + f.b;
    const M = MATS[f.mat];
    if (!M) throw new Error(`no material '${f.mat}'`);
    const ramp = M.ramp, tex = f.tex, uv = f.uv;
    for (let t = 1; t + 1 < rv.length; t++) tri(rv[0], rv[t], rv[t + 1], 0, t, t + 1);
    function tri(a, b, c, ia, ib, ic) {
      const minX = Math.max(0, Math.floor(Math.min(a.sx, b.sx, c.sx))), maxX = Math.min(C.W - 1, Math.ceil(Math.max(a.sx, b.sx, c.sx)));
      const minY = Math.max(0, Math.floor(Math.min(a.sy, b.sy, c.sy))), maxY = Math.min(C.H - 1, Math.ceil(Math.max(a.sy, b.sy, c.sy)));
      const area = (b.sx - a.sx) * (c.sy - a.sy) - (c.sx - a.sx) * (b.sy - a.sy);
      if (Math.abs(area) < 1e-6) return;
      const ua = uv ? uv[ia] : null, ub = uv ? uv[ib] : null, uc = uv ? uv[ic] : null;
      for (let y = minY; y <= maxY; y++) for (let x = minX; x <= maxX; x++) {
        const px = x + 0.5, py = y + 0.5;
        const w0 = ((b.sx - px) * (c.sy - py) - (c.sx - px) * (b.sy - py)) / area;
        const w1 = ((c.sx - px) * (a.sy - py) - (a.sx - px) * (c.sy - py)) / area;
        const w2 = 1 - w0 - w1;
        if (w0 < -0.001 || w1 < -0.001 || w2 < -0.001) continue;
        const d = w0 * a.d + w1 * b.d + w2 * c.d, deff = d - f.db, i = y * C.W + x;
        if (deff < zbuf[i]) {
          zbuf[i] = deff;
          // ibuf holds HALF steps: an even value is a ramp step, an odd one the colour halfway between two
          // steps (only a texture's half-step delta, the board-wall seams, makes one)
          const td = (tex && uv) ? tex(w0 * ua[0] + w1 * ub[0] + w2 * uc[0], w0 * ua[1] + w1 * ub[1] + w2 * uc[1]) : 0;
          const top = 2 * (ramp.length - 1);
          rbuf[i] = ramp; ibuf[i] = Math.max(0, Math.min(top, 2 * Math.round(fidx) + Math.round(2 * td)));
          bbuf[i] = Math.max(0, Math.min(top, 2 * Math.round(fidx)));   // the same pixel without its texture
        }
      }
    }
  }
  return { rbuf, ibuf, bbuf };
}
function post({ rbuf, ibuf, bbuf }, C) {
  const { W, H } = C, N = W * H, out = new Array(N).fill(null);
  const colour = (r, h) => ((h & 1) ? halfStep(r, h >> 1) : r[h >> 1]);
  // cracks: a 1 px gap where two faces of the model do not quite meet (the wall-top cap and the wall face,
  // a reveal and its jamb) used to be painted over by the rig's keyline. With no keyline it is a hole, so a
  // clear pixel with paint on both sides (left and right, or above and below) takes the paint below it,
  // else beside it. A gap two pixels or wider is left clear.
  const painted = Uint8Array.from(rbuf, (r) => (r ? 1 : 0));   // decided on the unfilled picture, so it cannot creep
  for (let y = 1; y < H - 1; y++) for (let x = 1; x < W - 1; x++) {
    const i = y * W + x; if (painted[i]) continue;
    const src = (painted[i - W] && painted[i + W]) ? i + W : (painted[i - 1] && painted[i + 1]) ? i + 1 : -1;
    if (src < 0) continue;
    rbuf[i] = rbuf[src]; ibuf[i] = ibuf[src]; bbuf[i] = bbuf[src];
  }
  for (let i = 0; i < N; i++) if (rbuf[i]) out[i] = colour(rbuf[i], ibuf[i]);
  // no dots (owner ruling 2026-12-05): a pixel that a texture (a seam, a joint, mortar) moved off its face's
  // tone, and that has no pixel of the same colour among its eight neighbours, is a lone dot where a thin
  // line breaks up on a steep or turned surface. It goes back to the face's own tone. Lines whose pixels
  // touch, even corner to corner, are kept; details that are geometry (hands, knobs, a pen) are not touched.
  const lone = [];
  for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) {
    const i = y * W + x; if (!rbuf[i] || ibuf[i] === bbuf[i]) continue;
    let same = false;
    for (let dy = -1; dy <= 1 && !same; dy++) for (let dx = -1; dx <= 1; dx++) {
      if (!dx && !dy) continue; const nx = x + dx, ny = y + dy;
      if (nx >= 0 && nx < W && ny >= 0 && ny < H && out[ny * W + nx] === out[i]) { same = true; break; }
    }
    if (!same) lone.push(i);
  }
  for (const i of lone) out[i] = colour(rbuf[i], bbuf[i]);
  // then any lone pixel left: a sliver of a thin face (a baluster top, the edge of a cap or a sill), or a
  // detail drawn smaller than 2 px. It takes the commonest colour of its same-material neighbours, or of
  // all its neighbours if none is the same material. A detail that should show is drawn 2 px or larger.
  for (let pass = 0; pass < 6; pass++) {   // in place, in scan order, until nothing changes (a batch would
  let folded = 0;                           // let two lone neighbours swap colours for ever)
  for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) {
    const i = y * W + x; if (!out[i]) continue;
    const own = new Map(), any = new Map(); let same = false;
    for (let dy = -1; dy <= 1 && !same; dy++) for (let dx = -1; dx <= 1; dx++) {
      if (!dx && !dy) continue; const nx = x + dx, ny = y + dy;
      if (nx < 0 || nx >= W || ny < 0 || ny >= H) continue;
      const j = ny * W + nx; if (!out[j]) continue;
      if (out[j] === out[i]) { same = true; break; }
      any.set(out[j], (any.get(out[j]) || 0) + 1);
      if (rbuf[j] === rbuf[i]) own.set(out[j], (own.get(out[j]) || 0) + 1);
    }
    const tally = own.size ? own : any;
    if (same || !tally.size) continue;
    let best = null, bn = 0; for (const [c, n] of tally) if (n > bn || (n === bn && c < best)) { best = c; bn = n; }
    out[i] = best; folded++;
  }
  if (!folded) break;
  }
  for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) {           // despeckle isolated islands
    const i = y * W + x; if (!out[i]) continue; let n = 0;
    for (const [dx, dy] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) { const nx = x + dx, ny = y + dy; if (nx >= 0 && nx < W && ny >= 0 && ny < H && out[ny * W + nx]) n++; }
    if (n === 0) { out[i] = null; rbuf[i] = null; }
  }
  return out;   // no keyline and no depth-edge darkening (owner ruling 2026-12-05)
}
const HALF = new Map();   // the colour halfway between ramp step k and step k + 1, cached per ramp
function halfStep(ramp, k) {
  let m = HALF.get(ramp); if (!m) { m = []; HALF.set(ramp, m); }
  return m[k] || (m[k] = mix(ramp[k], ramp[k + 1], 0.5));
}

// =====================================================================================================
// 4. Face builders (interiorIsoRig.js's, same winding: a face's normal points at whoever should see it)
// =====================================================================================================
const F = (v, mat, b, db, uv, tex, flat) => ({ v, mat, b: b || 0, db: db || 0, uv: uv || null, tex: tex || null, flat: !!flat });
function wall(out, x0, y0, x1, y1, z0, z1, mat, tex, b) {
  const L = Math.hypot(x1 - x0, y1 - y0);
  out.push(F([[x0, y0, z0], [x1, y1, z0], [x1, y1, z1], [x0, y0, z1]], mat, b || 0, 0, [[0, z0], [L, z0], [L, z1], [0, z1]], tex));
}
function slab(out, pts, z, mat, b, tex, db) {
  out.push(F(pts.map((p) => [p[0], p[1], z]), mat, b || 0, db || 0, tex ? pts.map((p) => [p[0], p[1]]) : null, tex));
}
function boxSolid(out, x0, x1, y0, y1, z0, z1, mat, tex, b, topB) {
  wall(out, x0, y0, x1, y0, z0, z1, mat, tex, b);
  wall(out, x1, y1, x0, y1, z0, z1, mat, tex, b);
  wall(out, x1, y0, x1, y1, z0, z1, mat, tex, b);
  wall(out, x0, y1, x0, y0, z0, z1, mat, tex, b);
  slab(out, [[x0, y0], [x1, y0], [x1, y1], [x0, y1]], z1, mat, (b || 0) + (topB != null ? topB : 0.25));
}
function decalY(out, yv, ny, xs, xe, z0, z1, mat, b, tex, db) {
  const e = 0.02 * ny, uw = xe - xs, uh = z1 - z0;
  const Pq = ny > 0 ? [[xs, yv + e, z0], [xe, yv + e, z0], [xe, yv + e, z1], [xs, yv + e, z1]] : [[xe, yv + e, z0], [xs, yv + e, z0], [xs, yv + e, z1], [xe, yv + e, z1]];
  out.push(F(Pq, mat, b || 0, db != null ? db : 0.05, tex ? [[0, 0], [uw, 0], [uw, uh], [0, uh]] : null, tex || null));
}
function decalX(out, xv, nx, ys, ye, z0, z1, mat, b, tex, db) {
  const e = 0.02 * nx, uw = ye - ys, uh = z1 - z0;
  const Pq = nx > 0 ? [[xv + e, ye, z0], [xv + e, ys, z0], [xv + e, ys, z1], [xv + e, ye, z1]] : [[xv + e, ys, z0], [xv + e, ye, z0], [xv + e, ye, z1], [xv + e, ys, z1]];
  out.push(F(Pq, mat, b || 0, db != null ? db : 0.05, tex ? [[0, 0], [uw, 0], [uw, uh], [0, uh]] : null, tex || null));
}
const putOn = (axis) => (out, plane, nrm, a0, a1, z0, z1, mat, bias, db, tex) => (axis === 'y'
  ? decalY(out, plane, nrm, a0, a1, z0, z1, mat, bias, tex, db) : decalX(out, plane, nrm, a0, a1, z0, z1, mat, bias, tex, db));
const flatTop = (out, x0, x1, y0, y1, z, mat, b, db) => out.push(F([[x0, y0, z], [x1, y0, z], [x1, y1, z], [x0, y1, z]], mat, b || 0, db != null ? db : 0.05));
function polyY(out, yv, ny, pts, mat, bias, db, tex) {
  let a = 0; for (let i = 0; i < pts.length; i++) { const p = pts[i], q = pts[(i + 1) % pts.length]; a += p[0] * q[1] - q[0] * p[1]; }
  const pl = ((a > 0) === (ny > 0)) ? pts : pts.slice().reverse();
  const e = 0.02 * ny;
  out.push(F(pl.map((p) => [p[0], yv + e, p[1]]), mat, bias || 0, db == null ? 0.05 : db, tex ? pl.map((p) => [p[0], p[1]]) : null, tex || null));
}

// ---- textures: integer ramp deltas (interiorIsoRig.js's, the structured ones) ----
function floorTex(kind, c) {
  if (kind === 'checker') {
    c = c || 0.5;
    return (u, v) => { const light = ((Math.floor(u / c) + Math.floor(v / c)) & 1) ? 3 : 0;
      const fu = ((u % c) + c) % c, fv = ((v % c) + c) % c; return light + ((fu < 0.035 || fv < 0.035) ? -1 : 0); };
  }
  if (kind === 'concrete') {           // painted concrete, saw-cut joints on the 1 m grid
    return (u, v) => { const fu = ((u % 1) + 1) % 1, fv = ((v % 1) + 1) % 1; return (fu < 0.03 || fv < 0.03) ? -1 : 0; };
  }
  const PW = kind === 'wideBoard' ? 0.82 : 0.42;   // plank: boards run along +v
  return (u, v) => { const p = Math.floor(u / PW), fu = ((u % PW) + PW) % PW;
    const tone = (hash2(p | 0, 0) < 0.5 ? 0 : 1) - (hash2(p | 0, 3) < 0.3 ? 1 : 0);
    if (fu < 0.035) return -2;
    const butt = (((v % 2.4) + 2.4) % 2.4); if (butt < 0.05 && (Math.floor(v / 2.4) + p) & 1) return -2;
    return tone + (hash2(p * 5 | 0, Math.floor(v / 1.7) | 0) < 0.04 ? -1 : 0); };
}
// wall textures at coastalPass's 0.48 amplitude (it scales every plaster/paper/wood wall texture by 0.48):
// with flat rounding that leaves a seam and no highlight line. The board-wall seams are half a tone step
// (owner ruling 2026-12-05), so painted boards, the beadboard dado and the ceiling boards do not stripe
const boardTex = (bw = 0.24) => (u) => { const f = ((u % bw) + bw) % bw; return f < 0.035 ? -0.5 : 0; };
const beadTex = () => (u) => { const bw = 0.095, f = ((u % bw) + bw) % bw; return f < 0.02 ? -0.5 : 0; };
const brickTex = () => (u, v) => { const c = 0.16, bl = 0.40, row = Math.floor(v / c), off = (row & 1) * 0.5 * bl;
  const fv = ((v % c) + c) % c, su = (((u + off) % bl) + bl) % bl; if (fv < 0.03 || su < 0.035) return -2; if (fv > c - 0.03) return 1; return 0; };
const plankTexU = (pw) => (u) => { const f = ((u % pw) + pw) % pw; return f < 0.03 ? -2 : 0; };

// ---- material table for rooms (the rig's makeMats grime, deterministic: a colour shift, not noise) ----
// The cottages' wall, trim, dado and partition paints are coastalPass's setMat swaps (plaster -> linen,
// trim -> ivory, wood -> join), laid on UNGRIMED, as the pass lays them; the floors and everything the
// interior rig paints itself carry the rig's grime. A furniture shadow is the pass's flat '#343a31'.
function roomMats(weather) {
  const grime = (r) => r.map((c) => mix(desat(c, weather * 0.28), '#4a4034', weather * 0.14));
  const m = (r, g = true) => ({ ramp: g ? grime(r) : r });
  return {
    floorPlank: m(FLOORWOOD), linoKitchen: m(LINO_KITCHEN), linoBath: m(LINO_BATH), concrete: m(LS.flags),
    buff: m(CP.linen, false), join: m(CP.join, false), white: m(BODY.white), blue: m(BODY.blue), cream: m(BODY.cream),
    trim: m(CP.ivory, false), cap: m(CP.linen, false), partition: m(CP.linen, false), partCap: m(CP.ivory, false), ceil: m(CP.linen, false),
    shadow: { ramp: ['#343a31'] }, enamel: m(CP.clay || BODY.cream), pipe: m(CP.iron, false),
    wood: m(WOOD), oak: m(CP.oak, false), runner: m(CP.red, false), rail: m(CP.ivory, false), baluster: m(CP.join, false), brick: m(BRICK),
    door: m(LS.door), doordk: { ramp: DOORDK }, glass: { ramp: GLASSD }, glassHi: { ramp: [GLASS_HI] },
    dark: { ramp: [INK] }, brass: m(CP.brass), dial: m(TRIM), chartSea: m(BODY.blue), chartLand: m(BODY.cream),
    paper: m(TRIM), red: m(BODY.red), oilskin: m(BODY.gold), rubber: m(CP.iron), mat: m(BODY.gold),
    iron: m(LS.iron), tread: m(BODY.galv), steel: m(BODY.steel), lens: m(LS.lens), boards: m(LS.boards),
  };
}

// ---- wall furniture: windows, doors, finish bands (interiorIsoRig.js's shapes) ----
function windowOn(out, axis, plane, nrm, c, z, ww, wh, panesV, rails) {
  const put = putOn(axis), ct = 0.09, topZ = z + wh;
  put(out, plane, nrm, c - ww / 2 - ct - 0.05, c + ww / 2 + ct + 0.05, z - 0.14, z - 0.02, 'trim', 0.9, 0.065);   // sill, in front of the wall (0.05)
  put(out, plane, nrm, c - ww / 2 - ct, c + ww / 2 + ct, z - 0.02, topZ + ct, 'trim', 0.4, 0.06);
  put(out, plane, nrm, c - ww / 2 - ct - 0.04, c + ww / 2 + ct + 0.04, topZ + ct, topZ + ct + 0.08, 'trim', 0.8, 0.065);   // head
  put(out, plane, nrm, c - ww / 2, c + ww / 2, z, topZ, 'glass', 0.0, 0.10);
  put(out, plane, nrm, c - ww / 2 + 0.02, c - ww / 2 + ww * 0.34, z + wh * 0.5, topZ - 0.05, 'glassHi', 0.0, 0.12);
  const mb = 0.055;
  for (let i = 1; i <= panesV; i++) { const cc = c - ww / 2 + ww * (i / (panesV + 1)); put(out, plane, nrm, cc - mb / 2, cc + mb / 2, z, topZ, 'trim', 0.55, 0.13); }
  for (const r of rails) { const rz = z + wh * r; put(out, plane, nrm, c - ww / 2, c + ww / 2, rz - mb / 2, rz + mb / 2, 'trim', 0.55, 0.13); }
}
function plankDoorOn(out, axis, plane, nrm, c, dw, dh) {
  const put = putOn(axis), ct = 0.11, topZ = dh;
  put(out, plane, nrm, c - dw / 2 - ct, c + dw / 2 + ct, 0, topZ + ct, 'trim', 0.5, 0.06);
  put(out, plane, nrm, c - dw / 2 - ct - 0.04, c + dw / 2 + ct + 0.04, topZ + ct, topZ + ct + 0.08, 'trim', 0.8, 0.065);   // head
  put(out, plane, nrm, c - dw / 2, c + dw / 2, 0, topZ, 'door', 0.05, 0.10);
  for (let i = 1; i < 4; i++) { const px = c - dw / 2 + dw * (i / 4); put(out, plane, nrm, px - 0.016, px + 0.016, 0.05, topZ - 0.05, 'door', -1.6, 0.12); }
  put(out, plane, nrm, c - dw / 2 + 0.05, c + dw / 2 - 0.05, 0.28, 0.40, 'door', -1.0, 0.12);       // ledge
  put(out, plane, nrm, c - dw / 2 + 0.05, c + dw / 2 - 0.05, dh - 0.40, dh - 0.28, 'door', -1.0, 0.12);
  put(out, plane, nrm, c + dw / 2 - 0.18, c + dw / 2 - 0.10, dh * 0.48, dh * 0.48 + 0.14, 'brass', 0.9, 0.13); // latch
}
// sc: { up: material, dado: material|null, tex: 'board' }
function finishBands(out, axis, plane, nrm, a0, a1, ceilZ, sc) {
  const put = putOn(axis);
  put(out, plane, nrm, a0, a1, 0, 0.16, 'trim', 0.35, 0.045);                                   // baseboard
  let z0 = 0.16;
  if (sc.dado && ceilZ > 1.6) {
    put(out, plane, nrm, a0, a1, 0.16, 1.0, sc.dado, 0.0, 0.05, beadTex());                      // beadboard dado
    put(out, plane, nrm, a0, a1, 1.0, 1.09, 'trim', 0.7, 0.055);                                 // chair rail
    z0 = 1.09;
  } else if (sc.dado) {                                                                            // a knee wall: dado to the crown
    put(out, plane, nrm, a0, a1, 0.16, ceilZ - 0.1, sc.dado, 0.0, 0.05, beadTex());
    z0 = ceilZ - 0.1;
  }
  const crownZ = ceilZ - 0.1;
  if (crownZ > z0) put(out, plane, nrm, a0, a1, z0, crownZ, sc.up, 0.0, 0.05, boardTex());       // painted boards
  put(out, plane, nrm, a0, a1, Math.max(z0, crownZ), ceilZ, 'trim', 0.6, 0.05);                  // crown
}

// =====================================================================================================
// 5. The keepers' house
// =====================================================================================================
const hw = P.houseWd / 2, hl = P.houseLn / 2, wt = P.wallT;
const X0 = -hw + wt, X1 = hw - wt, Y0 = -hl + wt, Y1 = hl - wt;   // the inside faces: x +-3.04, y +-3.94
const PART_H = 1.15;   // coastalPass TUNING.cutawayHeight: partitions are drawn cut at 1.15 m
const PART_T = 0.12;
const RISER = P.storey / 14, GOING = 0.26;   // coastalPass cottageStair: n = ceil(2.65 / 0.19) = 14

// The ground floor plan, in house-local metres. Every number here is also printed by --plans.
const GROUND = {
  rooms: [
    { id: 'sitting', label: 'sitting room', x: [X0, X1], y: [Y0, -1.0], floor: 'floorPlank', ftex: 'plank', sc: { up: 'buff', dado: 'join' } },
    { id: 'hall', label: 'hall + stair', x: [X0, X1], y: [-1.0, 1.0], floor: 'floorPlank', ftex: 'plank', sc: { up: 'buff', dado: 'join' } },
    { id: 'kitchen', label: 'kitchen', x: [X0, 0.9], y: [1.0, Y1], floor: 'linoKitchen', ftex: 'checker', sc: { up: 'buff', dado: 'join' } },
    { id: 'bath', label: 'bathroom', x: [0.9, X1], y: [1.0, Y1], floor: 'linoBath', ftex: 'checker33', sc: { up: 'white', dado: 'blue' } },
  ],
  // partitions: a line, its extent and its doorway gaps
  partitions: [
    { axis: 'y', at: -1.0, from: X0, to: X1, gaps: [[-1.0, 0.0]] },             // sitting | hall
    { axis: 'y', at: 1.0, from: X0, to: X1, gaps: [[-2.9, -2.0], [2.3, 3.0]] }, // hall + stair | kitchen, bath
    { axis: 'x', at: 0.9, from: 1.0, to: Y1, gaps: [] },                        // kitchen | bath
  ],
  // one straight flight along the hall, rising toward -x (west); its head lands under the ridge side
  stair: { foot: 2.24, head: 2.24 - 14 * GOING, y0: 0.06, y1: 0.94 },
  door: { wall: 'E', at: P.doorY, w: 1.0, h: 2.05 },
  windows: [
    { wall: 'W', at: -1.6 }, { wall: 'W', at: 2.1 }, { wall: 'E', at: 2.1 }, { wall: 'S', at: -1.5 },
  ],
};
const UPPER = {
  knee: 1.05,                                           // fH + wallH - storeyZ = 0.5 + 3.7 - 3.15
  rise: hw * 0.95 * 0.84,                               // the exterior's pitch 0.95; the room rig's 0.84
  well: { x0: GROUND.stair.head, x1: GROUND.stair.head + 12 * GOING, y0: 0.06, y1: 0.94 }, // 2 lowest treads stay covered
  rooms: [
    { id: 'bedSouth', label: 'south bedroom', x: [X0, X1], y: [Y0, -0.9], floor: 'floorPlank', ftex: 'plank', sc: { up: 'buff', dado: 'join' } },
    { id: 'landing', label: 'landing, passage + stairwell', x: [X0, X1], y: [-0.9, 1.0], floor: 'floorPlank', ftex: 'plank', sc: { up: 'buff', dado: 'join' } },
    { id: 'bedNorth', label: 'north bedroom', x: [X0, X1], y: [1.0, Y1], floor: 'floorPlank', ftex: 'plank', sc: { up: 'buff', dado: 'join' } },
  ],
  partitions: [
    { axis: 'y', at: -0.9, from: X0, to: X1, gaps: [[-2.45, -1.55]] }, // south bedroom | passage
    { axis: 'y', at: 1.0, from: X0, to: X1, gaps: [[-2.45, -1.55]] },  // landing + well | north bedroom
  ],
  // a railing round the open sides of the well, as the cottages' upper rooms have (the head end is the stair)
  balustrade: [
    { axis: 'y', at: 0.03, from: -1.4, to: 1.75 },
    { axis: 'x', at: 1.75, from: 0.03, to: 0.94 },
  ],
  windows: [{ wall: 'S', at: 0, sill: 0.65, w: 0.7, h: 0.9 }].concat(P.northGableWindow ? [{ wall: 'N', at: 0, sill: 0.65, w: 0.7, h: 0.9 }] : []),
};
const prof = [[-hw, UPPER.knee], [0, UPPER.knee + UPPER.rise], [hw, UPPER.knee]];
const peakZ = UPPER.knee + UPPER.rise;
function profZ(x) { for (let i = 0; i + 1 < prof.length; i++) { const a = prof[i], b = prof[i + 1]; if (x >= a[0] - 1e-6 && x <= b[0] + 1e-6) return a[1] + (b[1] - a[1]) * ((x - a[0]) / ((b[0] - a[0]) || 1)); } return prof[0][1]; }

const SIDES = [
  { id: 'N', nx: 0, ny: 1, axis: 'y', plane: Y1, nrm: -1, a0: X0, a1: X1, cap: [[-hw, Y1], [hw, Y1], [hw, hl], [-hw, hl]] },
  { id: 'S', nx: 0, ny: -1, axis: 'y', plane: Y0, nrm: 1, a0: X0, a1: X1, cap: [[-hw, -hl], [hw, -hl], [hw, Y0], [-hw, Y0]] },
  { id: 'E', nx: 1, ny: 0, axis: 'x', plane: X1, nrm: -1, a0: Y0, a1: Y1, cap: [[X1, -hl], [hw, -hl], [hw, hl], [X1, hl]] },
  { id: 'W', nx: -1, ny: 0, axis: 'x', plane: X0, nrm: 1, a0: Y0, a1: Y1, cap: [[-hw, -hl], [X0, -hl], [X0, hl], [-hw, hl]] },
];
// the spans of one outside wall that each room owns (so each room keeps its own paint)
function spansOn(side, rooms) {
  const res = [];
  for (const r of rooms) {
    const along = side.axis === 'y' ? r.x : r.y, across = side.axis === 'y' ? r.y : r.x;
    if (Math.abs(across[side.axis === 'y' ? (side.ny > 0 ? 1 : 0) : (side.nx > 0 ? 1 : 0)] - side.plane) > 0.01) continue;
    res.push({ a0: Math.max(side.a0, along[0]), a1: Math.min(side.a1, along[1]), sc: r.sc });
  }
  return res;
}
function floors(out, rooms, hole) {
  for (const r of rooms) {
    const tex = r.ftex === 'checker' ? floorTex('checker', 0.5) : r.ftex === 'checker33' ? floorTex('checker', 0.333) : r.ftex === 'concrete' ? floorTex('concrete') : floorTex('plank');
    const fb = r.ftex.startsWith('checker') ? -3.75 : -2.7;
    // the floor runs under the outside walls, as the rig's does
    const x0 = r.x[0] <= X0 + 1e-6 ? -hw : r.x[0], x1 = r.x[1] >= X1 - 1e-6 ? hw : r.x[1];
    const y0 = r.y[0] <= Y0 + 1e-6 ? -hl : r.y[0], y1 = r.y[1] >= Y1 - 1e-6 ? hl : r.y[1];
    let rects = [[x0, x1, y0, y1]];
    if (hole) rects = rects.flatMap((q) => minus(q, hole));
    for (const [a, b, c, d] of rects) out.push(F([[a, c, 0], [b, c, 0], [b, d, 0], [a, d, 0]], r.floor, fb, 0, [[a + hw, c + hl], [b + hw, c + hl], [b + hw, d + hl], [a + hw, d + hl]], tex));
  }
}
function minus(q, h) {
  const [x0, x1, y0, y1] = q;
  if (h.x1 <= x0 || h.x0 >= x1 || h.y1 <= y0 || h.y0 >= y1) return [q];
  const a = Math.max(x0, h.x0), b = Math.min(x1, h.x1), c = Math.max(y0, h.y0), d = Math.min(y1, h.y1);
  return [[x0, x1, y0, c], [x0, x1, d, y1], [x0, a, c, d], [b, x1, c, d]].filter((r) => r[1] - r[0] > 1e-3 && r[3] - r[2] > 1e-3);
}
function partitions(out, list) {
  for (const p of list) {
    const segs = []; let c = p.from;
    for (const [g0, g1] of p.gaps) { segs.push([c, g0]); c = g1; }
    segs.push([c, p.to]);
    for (const [s0, s1] of segs) {
      if (s1 - s0 < 0.05) continue;
      if (p.axis === 'y') { boxSolid(out, s0, s1, p.at - PART_T / 2, p.at + PART_T / 2, 0, PART_H, 'partition', null, 0, 0.55); boxSolid(out, s0 - 0.012, s1 + 0.012, p.at - PART_T / 2 - 0.012, p.at + PART_T / 2 + 0.012, PART_H, PART_H + 0.03, 'partCap', null, 0.3); }
      else { boxSolid(out, p.at - PART_T / 2, p.at + PART_T / 2, s0, s1, 0, PART_H, 'partition', null, 0, 0.55); boxSolid(out, p.at - PART_T / 2 - 0.012, p.at + PART_T / 2 + 0.012, s0 - 0.012, s1 + 0.012, PART_H, PART_H + 0.03, 'partCap', null, 0.3); }
    }
    for (const [g0, g1] of p.gaps) {   // a threshold board across each doorway
      if (p.axis === 'y') flatTop(out, g0, g1, p.at - 0.05, p.at + 0.05, 0.006, 'oak', 0.4, 0.04);
      else flatTop(out, p.at - 0.05, p.at + 0.05, g0, g1, 0.006, 'oak', 0.4, 0.04);
    }
  }
}
function balustrade(out, list) {
  for (const r of list) {
    const L = r.to - r.from, n = Math.max(2, Math.round(L / 0.12));
    const box = (a0, a1, c0, c1, z0, z1, mat, b) => (r.axis === 'y' ? boxSolid(out, a0, a1, c0, c1, z0, z1, mat, null, b) : boxSolid(out, c0, c1, a0, a1, z0, z1, mat, null, b));
    for (const a of [r.from, r.to]) box(a - 0.045, a + 0.045, r.at - 0.045, r.at + 0.045, 0, 1.0, 'baluster', 0.1);      // newels
    for (let i = 1; i < n; i++) { const a = r.from + L * (i / n); box(a - 0.02, a + 0.02, r.at - 0.02, r.at + 0.02, 0, 0.88, 'baluster', 0.1); }
    box(r.from, r.to, r.at - 0.04, r.at + 0.04, 0.88, 0.94, 'rail', 0.3);                                               // handrail
  }
}
function outsideWalls(out, B, rooms, ceilZ, opts) {
  for (const s of SIDES) {
    if (!keepWall(s.nx, s.ny, B)) continue;
    const gable = s.axis === 'y';
    if (!(opts.openRoof && gable)) slab(out, s.cap, ceilZ, 'cap', 0.55);
    for (const sp of spansOn(s, rooms)) finishBands(out, s.axis, s.plane, s.nrm, sp.a0, sp.a1, ceilZ, sp.sc);
    if (opts.openRoof && gable) gableField(out, s.plane, s.nrm);
    for (const w of opts.windows.filter((q) => q.wall === s.id)) windowOn(out, s.axis, s.plane, s.nrm, w.at, w.sill != null ? w.sill : 1.0, w.w || 0.8, w.h || 1.15, 1, [0.5]);
    if (opts.door && opts.door.wall === s.id) plankDoorOn(out, s.axis, s.plane, s.nrm, opts.door.at, opts.door.w, opts.door.h);
    if (opts.decor) opts.decor(out, s);
  }
}
function gableField(out, yv, ny) {
  const x0 = X0, x1 = X1, k = UPPER.knee;
  const pts = [[x0, k], [x1, k], [x1, profZ(x1)], [0, peakZ], [x0, profZ(x0)]];
  polyY(out, yv, ny, pts, 'buff', 0, 0.05, boardTex());
  for (const [a, c] of [[[x0, profZ(x0)], [0, peakZ]], [[0, peakZ], [x1, profZ(x1)]]])
    polyY(out, yv + 0.012 * ny, ny, [[a[0], a[1] - 0.17], [c[0], c[1] - 0.17], [c[0], c[1]], [a[0], a[1]]], 'trim', 0.5, 0.07, null);
}

// ---- the straight flight, rising toward -x ----
function stairFlight(out, upperView) {
  const s = GROUND.stair;
  for (let i = 0; i < 14; i++) {
    const xb = s.foot - i * GOING, xa = xb - GOING, z = (i + 1) * RISER;
    if (!upperView) {
      boxSolid(out, xa, xb, s.y0, s.y1, 0, z, 'oak', null, 0.05);
      flatTop(out, xa + 0.015, xb - 0.015, s.y0 + 0.17, s.y1 - 0.17, z + 0.004, 'runner', 0.3, 0.05);
      decalX(out, xb, 1, s.y0 + 0.17, s.y1 - 0.17, z - RISER + 0.01, z - 0.01, 'runner', -0.4, null, 0.05);
    } else if (i >= 9) {                                   // from upstairs: the top treads, seen down the well
      const zu = z - P.storey;
      boxSolid(out, xa, xb, s.y0, s.y1, zu - 0.05, zu, 'oak', null, 0.05);
      flatTop(out, xa + 0.015, xb - 0.015, s.y0 + 0.17, s.y1 - 0.17, zu + 0.004, 'runner', 0.3, 0.05);
    }
  }
  if (upperView) return;
  // balustrade on the open (hall, -y) side: two newels, a raking rail, one baluster per tread
  const yb = s.y0 + 0.02;
  boxSolid(out, s.foot - 0.07, s.foot + 0.03, yb - 0.05, yb + 0.05, 0, RISER + 1.0, 'baluster', null, 0.1);
  boxSolid(out, s.foot - 0.09, s.foot + 0.05, yb - 0.07, yb + 0.07, RISER + 1.0, RISER + 1.08, 'rail', null, 0.3);
  boxSolid(out, s.head - 0.05, s.head + 0.05, yb - 0.05, yb + 0.05, 0, P.storey + 0.95, 'baluster', null, 0.1);
  for (let i = 0; i < 14; i++) {
    const xm = s.foot - (i + 0.5) * GOING, z = (i + 1) * RISER;
    boxSolid(out, xm - 0.022, xm + 0.022, yb - 0.022, yb + 0.022, z, z + 0.9 + RISER * 0.5, 'baluster', null, 0.1);
  }
  out.push(F([[s.foot, yb - 0.04, RISER + 0.96], [s.foot, yb + 0.04, RISER + 0.96], [s.head, yb + 0.04, P.storey + 0.92], [s.head, yb - 0.04, P.storey + 0.92]], 'rail', 0.2));
  out.push(F([[s.foot, yb - 0.04, RISER + 0.90], [s.foot, yb - 0.04, RISER + 0.96], [s.head, yb - 0.04, P.storey + 0.92], [s.head, yb - 0.04, P.storey + 0.86]].reverse(), 'rail', -0.2));
}
function chimney(out, z1) {
  const [cxh, cyh] = P.chimney;
  boxSolid(out, cxh - 0.3, cxh + 0.3, cyh - 0.3, cyh + 0.3, 0, z1, 'brick', brickTex(), 0, 0.35);
}

// ---- wall decor that hangs on an outside wall (drawn only while its wall stands) ----
function groundDecor(out, s) {
  if (s.id === 'W') {
    // the station's brass clock and aneroid barometer, a matched pair on one oak board (sitting room)
    decalX(out, X0, 1, -3.45, -2.45, 1.48, 1.98, 'oak', 0.3, null, 0.06);
    for (const [c, mat] of [[-3.2, 'brass'], [-2.7, 'brass']]) {
      decalX(out, X0 + 0.01, 1, c - 0.17, c + 0.17, 1.56, 1.90, mat, 0.6, null, 0.08);
      decalX(out, X0 + 0.015, 1, c - 0.12, c + 0.12, 1.61, 1.85, 'dial', 0.8, null, 0.10);
    }
    decalX(out, X0 + 0.02, 1, -3.21, -3.19, 1.72, 1.83, 'dark', 0, null, 0.12);   // clock hands
    decalX(out, X0 + 0.02, 1, -3.2, -3.12, 1.72, 1.74, 'dark', 0, null, 0.12);
    decalX(out, X0 + 0.02, 1, -2.74, -2.66, 1.74, 1.76, 'red', 0.5, null, 0.12);   // barometer needle
  }
  if (s.id === 'S') {
    // a chart of the island's waters over the desk, and the tide table beside it (sitting room)
    decalY(out, Y0, 1, 0.2, 1.6, 1.22, 2.06, 'paper', 0.6, null, 0.06);
    decalY(out, Y0 + 0.004, 1, 0.28, 1.52, 1.29, 1.99, 'chartSea', 1.4, null, 0.07);
    decalY(out, Y0 + 0.008, 1, 0.28, 0.78, 1.29, 1.62, 'chartLand', 0.6, null, 0.08);
    decalY(out, Y0 + 0.008, 1, 0.98, 1.24, 1.60, 1.84, 'chartLand', 0.6, null, 0.08);
    decalY(out, Y0 + 0.010, 1, 1.30, 1.36, 1.40, 1.46, 'red', 0.8, null, 0.09);    // the light, marked
    decalY(out, Y0, 1, 1.8, 2.22, 1.30, 1.84, 'paper', 0.7, null, 0.06);
    decalY(out, Y0 + 0.006, 1, 1.8, 2.22, 1.74, 1.84, 'red', 0.4, null, 0.07);
    for (let i = 0; i < 5; i++) decalY(out, Y0 + 0.006, 1, 1.86, 2.16, 1.38 + i * 0.07, 1.40 + i * 0.07, 'chartSea', 0, null, 0.07);
  }
  if (s.id === 'E') {
    // oilskins by the door: a peg rail, two coats and a sou'wester, boots under them
    const yA = 0.12, yB = 0.88;
    decalX(out, X1, -1, yA, yB, 1.60, 1.70, 'oak', 0.4, null, 0.06);
    for (const [c0, c1] of [[0.16, 0.48], [0.52, 0.84]]) {
      boxSolid(out, X1 - 0.13, X1 - 0.01, c0, c1, 0.82, 1.62, 'oilskin', null, 0.15, 0.3);
      boxSolid(out, X1 - 0.15, X1 - 0.01, c0 + 0.08, c1 - 0.08, 1.50, 1.66, 'oilskin', null, 0.35, 0.3);   // collar
    }
    boxSolid(out, X1 - 0.20, X1 - 0.02, 0.58, 0.80, 1.70, 1.80, 'oilskin', null, 0.5, 0.3);    // sou'wester
    for (const yy of [0.2, 0.38, 0.58, 0.76]) boxSolid(out, X1 - 0.30, X1 - 0.04, yy - 0.06, yy + 0.06, 0, 0.36, 'rubber', null, 0, 0.2);
  }
  if (s.id === 'N') {
    // the bathroom's medicine cabinet with its mirror
    decalY(out, Y1, -1, 1.97, 2.53, 1.30, 1.84, 'white', 0.6, null, 0.06);
    decalY(out, Y1 - 0.006, -1, 2.03, 2.47, 1.36, 1.78, 'glass', 0.0, null, 0.08);
    decalY(out, Y1 - 0.008, -1, 2.05, 2.19, 1.52, 1.75, 'glassHi', 0, null, 0.09);
  }
}
function upperDecor(out, s) {
  if (s.id === 'S') {   // a framed print of the light in the south bedroom
    decalY(out, Y0, 1, -1.85, -1.35, 1.05, 1.45, 'oak', 0.4, null, 0.06);
    decalY(out, Y0 + 0.004, 1, -1.8, -1.4, 1.10, 1.40, 'chartSea', 1.2, null, 0.07);
    decalY(out, Y0 + 0.008, 1, -1.63, -1.57, 1.14, 1.34, 'paper', 0.8, null, 0.08);
    decalY(out, Y0 + 0.010, 1, -1.64, -1.56, 1.34, 1.37, 'red', 0.6, null, 0.09);
  }
  if (s.id === 'N') {   // a small mirror in the north bedroom
    decalY(out, Y1, -1, 1.4, 1.8, 1.10, 1.55, 'oak', 0.4, null, 0.06);
    decalY(out, Y1 - 0.004, -1, 1.45, 1.75, 1.15, 1.50, 'glass', 0, null, 0.07);
  }
}

function buildHouseGround(B) {
  const out = [];
  floors(out, GROUND.rooms);
  outsideWalls(out, B, GROUND.rooms, P.plate, { openRoof: false, windows: GROUND.windows, door: GROUND.door, decor: groundDecor });
  partitions(out, GROUND.partitions);
  stairFlight(out, false);
  chimney(out, P.plate);
  // the stovepipe's thimble on the kitchen face of the stack
  decalX(out, P.chimney[0] - 0.3, -1, P.chimney[1] - 0.09, P.chimney[1] + 0.09, 1.56, 1.74, 'dark', 0, null, 0.06);
  decalX(out, P.chimney[0] - 0.3 - 0.004, -1, P.chimney[1] - 0.06, P.chimney[1] + 0.06, 1.59, 1.71, 'iron', 0.4, null, 0.07);
  // a coir mat inside the entry, so the door cell reads even when its wall is cut away
  flatTop(out, X1 - 0.75, X1 - 0.08, P.doorY - 0.42, P.doorY + 0.42, 0.008, 'mat', -0.3, 0.05);
  furnish(out, GROUND_FURNITURE);
  if (PREVIEW_FIXTURES) furnish(out, FIXTURE_STANDINS);
  return out;
}
function buildHouseUpper(B) {
  const out = [];
  const w = UPPER.well;
  floors(out, UPPER.rooms, w);
  // the well's sides: the floor's thickness, cased in oak
  boxSolid(out, w.x0 - 0.04, w.x1 + 0.04, w.y0 - 0.04, w.y0, -0.24, 0, 'oak', null, 0.1);
  boxSolid(out, w.x0 - 0.04, w.x1 + 0.04, w.y1, w.y1 + 0.04, -0.24, 0, 'oak', null, 0.1);
  boxSolid(out, w.x1, w.x1 + 0.04, w.y0, w.y1, -0.24, 0, 'oak', null, 0.1);
  // knee walls + gables (the sides list is shared; the gable fields rise to the exterior's roofline)
  outsideWalls(out, B, UPPER.rooms, UPPER.knee, { openRoof: true, windows: UPPER.windows, decor: upperDecor });
  partitions(out, UPPER.partitions);
  balustrade(out, UPPER.balustrade);
  stairFlight(out, true);
  furnish(out, UPPER_FURNITURE);
  chimney(out, profZ(P.chimney[0] + 0.3));
  // the roof's underside, cut back on the camera side exactly as interiorIsoRig.js cuts it
  const keepN = keepWall(0, 1, B), keepS = keepWall(0, -1, B), keepE = keepWall(1, 0, B), keepW = keepWall(-1, 0, B);
  const xLo = keepW ? -hw : 0, xHi = keepE ? hw : 0;
  const inset = (keepE && keepW) ? P.houseLn * 0.42 : 0;
  const yLo = keepS ? -hl : Y0 + inset, yHi = keepN ? hl : Y1 - inset;
  for (let i = 0; i + 1 < prof.length; i++) {
    let [ax, az] = prof[i], [bx, bz] = prof[i + 1];
    if (bx <= xLo + 0.01 || ax >= xHi - 0.01) continue;
    if (ax < xLo) { az = profZ(xLo); ax = xLo; }
    if (bx > xHi) { bz = profZ(xHi); bx = xHi; }
    const L = Math.hypot(bx - ax, bz - az);
    out.push(F([[ax, yLo, az], [bx, yLo, bz], [bx, yHi, bz], [ax, yHi, az]], 'ceil', bz < az ? 0.30 : -0.30, 0, [[0, 0], [L, 0], [L, yHi - yLo], [0, yHi - yLo]], boardTex(0.45)));
  }
  boxSolid(out, -0.06, 0.06, yLo, yHi, peakZ - 0.24, peakZ - 0.03, 'wood', null, 0.1);
  return out;
}

// =====================================================================================================
// 6. The tower's ground room (round)
// =====================================================================================================
const TR = P.towerR, TT = P.towerT, NSEG = 48;
const TOWER_SC = { up: 'white', dado: 'join' };
const SPIRAL = { theta0: 228 * DEG, dir: -1, rIn: 1.15, rOut: TR - 0.02, rWalk: 1.6, n: 13 };
SPIRAL.dth = GOING / SPIRAL.rWalk;
const at = (r, th, z) => [r * Math.cos(th), r * Math.sin(th), z];
function arcFace(out, r, th0, th1, z0, z1, mat, b, tex, db, inward) {
  // one flat facet of the wall's inside face between th0 and th1, normal toward the centre when inward
  const A = at(r, th0, 0), Bv = at(r, th1, 0), L = r * Math.abs(th1 - th0);
  const q = [[A[0], A[1], z0], [Bv[0], Bv[1], z0], [Bv[0], Bv[1], z1], [A[0], A[1], z1]];
  // winding: viewed from the centre the face runs th0 -> th1 left to right when th1 < th0
  const v = inward === false ? q : (th1 < th0 ? q : q.slice().reverse());
  out.push(F(v, mat, b || 0, db || 0, tex ? [[0, z0], [L, z0], [L, z1], [0, z1]] : null, tex || null));
}
function towerWallBands(out, th0, th1, zMin) {
  // th0 > th1 so the face looks inward; the bands are the house's, on a curved wall
  const r = TR, zs = zMin || 0;
  const band = (z0, z1, mat, b, tex, db) => { if (z1 > zs) arcFace(out, r - 0.0, th0, th1, Math.max(z0, zs), z1, mat, b, tex, db); };
  band(0, 0.16, 'iron', 0.2, null, 0.045);          // a dark painted skirting on concrete
  band(0.16, 1.0, TOWER_SC.dado, 0.0, null, 0.05);
  band(1.0, 1.08, 'trim', 0.7, null, 0.055);
  band(1.08, P.plate - 0.1, TOWER_SC.up, 0.0, null, 0.05);
  band(P.plate - 0.1, P.plate, 'trim', 0.6, null, 0.05);
}
function buildTower(B) {
  const out = [];
  // floor: a disc out to the wall's outside face
  const disc = []; for (let i = 0; i < 64; i++) { const a = (i / 64) * Math.PI * 2; disc.push([(TR + TT) * Math.cos(a), (TR + TT) * Math.sin(a)]); }
  out.push(F(disc.map((p) => [p[0], p[1], 0]), 'concrete', -3.1, 0, disc.map((p) => [p[0] + 3, p[1] + 3]), floorTex('concrete')));
  const doorC = P.towerDoorDeg * DEG, doorHalf = 0.5 / TR;
  const dth = 2 * Math.PI / NSEG;
  const kept = [];
  for (let i = 0; i < NSEG; i++) {
    const a0 = i * dth, a1 = (i + 1) * dth, am = (a0 + a1) / 2;
    kept[i] = keepWall(Math.cos(am), Math.sin(am), B);
  }
  for (let i = 0; i < NSEG; i++) {
    if (!kept[i]) continue;
    const a0 = i * dth, a1 = (i + 1) * dth, am = (a0 + a1) / 2;
    const inDoor = Math.abs(Math.atan2(Math.sin(am - doorC), Math.cos(am - doorC))) < doorHalf;
    towerWallBands(out, a1, a0, inDoor ? 2.16 : 0);
    // the cap of the wall's thickness, at the plate
    const c0 = at(TR, a0, 0), c1 = at(TR, a1, 0), o0 = at(TR + TT, a0, 0), o1 = at(TR + TT, a1, 0);
    out.push(F([[c0[0], c0[1], P.plate], [o0[0], o0[1], P.plate], [o1[0], o1[1], P.plate], [c1[0], c1[1], P.plate]].reverse(), 'cap', 0.55));
    // where the cut begins or ends, the wall shows its section
    for (const [edge, nb] of [[a0, (i + NSEG - 1) % NSEG], [a1, (i + 1) % NSEG]]) {
      if (kept[nb]) continue;
      const pIn = at(TR, edge, 0), pOut = at(TR + TT, edge, 0);
      const q = [[pIn[0], pIn[1], 0], [pOut[0], pOut[1], 0], [pOut[0], pOut[1], P.plate], [pIn[0], pIn[1], P.plate]];
      out.push(F(edge === a0 ? q.reverse() : q, 'cap', 0.2));
    }
  }
  // the door: a plank leaf set into the wall's thickness, with reveals and a lintel band above
  const dIdx = Math.floor(((doorC % (2 * Math.PI)) + 2 * Math.PI) % (2 * Math.PI) / dth);
  if (kept[dIdx]) {
    const dA = doorC - doorHalf, dB = doorC + doorHalf, rr = TR + 0.16;
    const pa = at(rr, dA, 0), pb = at(rr, dB, 0);
    const leaf = [[pb[0], pb[1], 0], [pa[0], pa[1], 0], [pa[0], pa[1], 2.05], [pb[0], pb[1], 2.05]];
    out.push(F(leaf, 'door', 0.05, 0.02, [[0, 0], [1, 0], [1, 2.05], [0, 2.05]], plankTexU(0.25)));
    for (const e of [dA, dB]) {
      const i0 = at(TR, e, 0), o0 = at(rr, e, 0);
      const q = [[i0[0], i0[1], 0], [o0[0], o0[1], 0], [o0[0], o0[1], 2.05], [i0[0], i0[1], 2.05]];
      out.push(F(e === dA ? q : q.reverse(), 'white', -0.4));
    }
    arcFace(out, TR, dB, dA, 2.05, 2.16, 'trim', 0.8, null, 0.06);
    const lh = at(rr - 0.01, doorC + doorHalf * 0.55, 0);
    boxSolid(out, lh[0] - 0.03, lh[0] + 0.03, lh[1] - 0.03, lh[1] + 0.03, 0.98, 1.08, 'brass', null, 0.6);
  }
  // a mat inside the door
  { const r0 = TR - 0.62, r1 = TR - 0.06, a = doorC - doorHalf * 0.85, b = doorC + doorHalf * 0.85;
    out.push(F([at(r0, a, 0.008), at(r1, a, 0.008), at(r1, b, 0.008), at(r0, b, 0.008)], 'mat', -0.3, 0.05)); }

  // the spiral: cantilevered iron treads off the wall, an inner stringer, a raking rail on balusters
  const sp = SPIRAL;
  for (let i = 0; i < sp.n; i++) {
    const tA = sp.theta0 + sp.dir * i * sp.dth, tB = sp.theta0 + sp.dir * (i + 1) * sp.dth, z = (i + 1) * RISER;
    const pts = [];
    for (let k = 0; k <= 3; k++) { const t = tA + (tB - tA) * (k / 3); pts.push(at(sp.rOut, t, 0)); }
    pts.push(at(sp.rIn, tB, 0)); pts.push(at(sp.rIn, tA, 0));
    const top = pts.map((p) => [p[0], p[1], z]);
    out.push(F(sp.dir < 0 ? top.slice().reverse() : top, 'tread', -1.4));
    // the nosing: the tread's leading edge face, toward the foot
    const n0 = at(sp.rIn, tA, 0), n1 = at(sp.rOut, tA, 0);
    const nose = [[n0[0], n0[1], z - 0.08], [n1[0], n1[1], z - 0.08], [n1[0], n1[1], z], [n0[0], n0[1], z]];
    out.push(F(sp.dir < 0 ? nose : nose.reverse(), 'iron', 0.1));
    // the inner stringer under the tread's inner edge, facing the room
    arcFace(out, sp.rIn, tA, tB, z - 0.30, z - 0.02, 'iron', 0.0, null, 0.0, sp.dir < 0 ? false : true);
    // a baluster at the inner edge
    const bp = at(sp.rIn + 0.04, (tA + tB) / 2, 0);
    boxSolid(out, bp[0] - 0.02, bp[0] + 0.02, bp[1] - 0.02, bp[1] + 0.02, z, z + 0.9, 'iron', null, 0.1);
  }
  // the rail: a helix of thin strips over the inner edge
  for (let i = 0; i < sp.n; i++) {
    const tA = sp.theta0 + sp.dir * i * sp.dth, tB = sp.theta0 + sp.dir * (i + 1) * sp.dth;
    const zA = (i + 1) * RISER + 0.9, zB = (i + 2) * RISER + 0.9;
    const a0 = at(sp.rIn + 0.0, tA, 0), a1 = at(sp.rIn + 0.08, tA, 0), b0 = at(sp.rIn + 0.0, tB, 0), b1 = at(sp.rIn + 0.08, tB, 0);
    const q = [[a0[0], a0[1], zA], [a1[0], a1[1], zA], [b1[0], b1[1], zB], [b0[0], b0[1], zB]];
    out.push(F(sp.dir < 0 ? q : q.reverse(), 'rail', 0.2));
    arcFace(out, sp.rIn, tA, tB, zA - 0.06, zA, 'iron', 0.0, null, 0.01, sp.dir < 0 ? false : true);
  }
  { const p = at(sp.rIn + 0.04, sp.theta0, 0); boxSolid(out, p[0] - 0.04, p[0] + 0.04, p[1] - 0.04, p[1] + 0.04, 0, RISER + 1.0, 'iron', null, 0.1); }  // newel at the foot
  // the closed hatch: a piece of the ceiling over the stair's head, its lid planked and strapped
  {
    const hA = sp.theta0 + sp.dir * 9.6 * sp.dth, hB = sp.theta0 + sp.dir * 14.6 * sp.dth, r0 = 0.95;
    const steps = 6, ring = [];
    for (let k = 0; k <= steps; k++) ring.push(hA + (hB - hA) * (k / steps));
    const zb = P.plate, zt = P.storey;
    const topPts = ring.map((t) => at(TR, t, zt)).concat(ring.slice().reverse().map((t) => at(r0, t, zt)));
    out.push(F(sp.dir < 0 ? topPts.slice().reverse() : topPts, 'boards', 0.25, 0, topPts.map((p) => [p[0] + 3, p[1] + 3]), (u, v) => (((u * 4) % 1) < 0.12 ? -1 : 0)));
    for (let k = 0; k < steps; k++) arcFace(out, r0, ring[k], ring[k + 1], zb, zt, 'boards', -0.2, null, 0, sp.dir < 0 ? false : true);
    for (const t of [hA, hB]) {
      const pi = at(r0, t, 0), po = at(TR, t, 0);
      const q = [[pi[0], pi[1], zb], [po[0], po[1], zb], [po[0], po[1], zt], [pi[0], pi[1], zt]];
      out.push(F(t === hA ? q : q.reverse(), 'boards', -0.5));
    }
    // the lid over the top treads
    const lA = sp.theta0 + sp.dir * 10.9 * sp.dth, lB = sp.theta0 + sp.dir * 13.4 * sp.dth, lr0 = 1.22, lr1 = 1.92;
    const lid = [at(lr0, lA, zt + 0.012), at(lr1, lA, zt + 0.012), at(lr1, lB, zt + 0.012), at(lr0, lB, zt + 0.012)];
    out.push(F(sp.dir < 0 ? lid.slice().reverse() : lid, 'door', 0.6, 0.06));
    for (const f of [0.3, 0.7]) {   // two strap hinges and the ring
      const tt = lA + (lB - lA) * f, s0 = at(lr0 + 0.04, tt - 0.012, zt + 0.02), s1 = at(lr1 - 0.25, tt - 0.012, zt + 0.02), s2 = at(lr1 - 0.25, tt + 0.012, zt + 0.02), s3 = at(lr0 + 0.04, tt + 0.012, zt + 0.02);
      out.push(F(sp.dir < 0 ? [s3, s2, s1, s0] : [s0, s1, s2, s3], 'iron', 0.3, 0.08));
    }
    const rc = at(lr1 - 0.12, (lA + lB) / 2, 0);
    boxSolid(out, rc[0] - 0.04, rc[0] + 0.04, rc[1] - 0.04, rc[1] + 0.04, zt, zt + 0.03, 'brass', null, 0.6);
  }
  // wall furniture, only while its stretch of wall stands
  const keptAt = (deg) => kept[Math.floor(((((deg * DEG) % (2 * Math.PI)) + 2 * Math.PI) % (2 * Math.PI)) / dth)];
  const onWall = (deg0, deg1, z0, z1, mat, b, inset, db) => arcFace(out, TR - (inset || 0), deg1 * DEG, deg0 * DEG, z0, z1, mat, b, null, db == null ? 0.07 : db);
  if (keptAt(8)) {        // the coat rail: a peg board, two oilskins, a sou'wester, boots below
    onWall(-6, 22, 1.60, 1.70, 'oak', 0.4, 0, 0.06);
    for (const [d0, d1] of [[-4, 6], [8, 18]]) {
      for (let d = d0; d < d1; d += 2.5) onWall(d, Math.min(d1, d + 2.5), 0.84, 1.62, 'oilskin', 0.1, 0.12, 0.06);
      for (let d = d0 + 2; d < d1 - 2; d += 2.5) onWall(d, Math.min(d1 - 2, d + 2.5), 1.50, 1.66, 'oilskin', 0.35, 0.15, 0.06);
    }
    for (const d of [0, 4, 11, 15]) { const p = at(TR - 0.18, d * DEG, 0); boxSolid(out, p[0] - 0.12, p[0] + 0.12, p[1] - 0.06, p[1] + 0.06, 0, 0.36, 'rubber', null, 0, 0.2); }
  }
  if (keptAt(45)) {       // the spares shelf over the bench: a board, lamp bulbs, glass chimneys, a burner
    for (let d = 30; d < 62; d += 2) {
      const a = d * DEG, b = (d + 2) * DEG;
      const p = [at(TR, a, 1.62), at(TR - 0.26, a, 1.62), at(TR - 0.26, b, 1.62), at(TR, b, 1.62)];
      out.push(F(p, 'oak', 0.3));
      arcFace(out, TR - 0.26, b, a, 1.58, 1.62, 'oak', -0.3, null, 0.0, false);
    }
    const item = (deg, r, w, h, mat, b) => { const p = at(TR - r, deg * DEG, 0); boxSolid(out, p[0] - w, p[0] + w, p[1] - w, p[1] + w, 1.62, 1.62 + h, mat, null, b || 0, 0.3); };
    item(34, 0.12, 0.06, 0.16, 'glass', 0.4); item(34, 0.12, 0.03, 0.04, 'brass', 0.4);
    item(40, 0.12, 0.06, 0.16, 'glass', 0.4);
    item(47, 0.12, 0.035, 0.26, 'lens', 0.6); item(52, 0.12, 0.035, 0.26, 'lens', 0.6);
    item(57.5, 0.12, 0.05, 0.08, 'brass', 0.4);
  }
  if (keptAt(90)) {       // the keepers' standing instructions, framed, over the oil
    onWall(83, 97, 1.25, 1.85, 'oak', 0.4, 0, 0.06);
    onWall(84, 96, 1.30, 1.80, 'paper', 0.7, 0.004, 0.07);
    onWall(84, 96, 1.70, 1.76, 'red', 0.5, 0.008, 0.08);
    for (let k = 0; k < 5; k++) onWall(85, 95, 1.36 + k * 0.06, 1.38 + k * 0.06, 'chartSea', 0, 0.008, 0.08);
  }
  if (keptAt(300)) { const p = at(TR - 0.12, 300 * DEG, 0); boxSolid(out, p[0] - 0.08, p[0] + 0.08, p[1] - 0.08, p[1] + 0.08, 0.55, 1.10, 'red', null, 0.2, 0.3); }
  furnish(out, TOWER_FURNITURE);
  return out;
}

// =====================================================================================================
// 7. The furniture: the prop rig's catalogue models where it has them, our own models where it does not
// =====================================================================================================
(0, eval)(fs.readFileSync(path.join(REPO, 'docs/art/rigs/interiorPropRig.js'), 'utf8'));
const PropIso = globalThis.PropIso;
if (!PropIso) throw new Error('interiorPropRig.js did not install PropIso');
const WEATHER = 0.3;        // the standalone prop sheets (the furniture set's sheets bake at 0.2-0.45)
const ROOM_WEATHER = 0.22;  // coastalPass emits a cottage's furniture at weather .22
function propMats(wx = WEATHER) {   // interiorPropRig.js makeMats, for our own models
  const grime = (r) => r.map((c) => mix(desat(c, wx * 0.25), '#403627', wx * 0.12));
  const t = (r) => ({ ramp: grime(r) });
  return {
    wood: t(PropIso.WOODS.oak), top: t(PropIso.WOODS.oak), pine: t(PropIso.WOODS.pine), iron: t(PropIso.IRON), tin: t(PropIso.TIN),
    brass: t(PropIso.BRASS), ceramic: t(PropIso.CERAMIC), steel: t(PropIso.BODY.steel), red: t(PropIso.BODY.red), cream: t(PropIso.BODY.cream),
    sage: t(PropIso.BODY.sage), glass: { ramp: GLASSD }, glassHi: { ramp: [GLASS_HI] }, paper: t(TRIM), ink: t(BODY.blue), dark: { ramp: [INK] },
    lens: t(LS.lens), leather: t(PropIso.BODY.red), dial: t(BODY.cream), amber: t(BODY.gold), enamel: t(CP.clay),
  };
}
function pbox(out, x0, x1, y0, y1, z0, z1, mat, b, tex) {   // the prop rig's box: top bias +0.28
  wall(out, x0, y0, x1, y0, z0, z1, mat, tex, b); wall(out, x1, y1, x0, y1, z0, z1, mat, tex, b);
  wall(out, x1, y0, x1, y1, z0, z1, mat, tex, b); wall(out, x0, y1, x0, y0, z0, z1, mat, tex, b);
  slab(out, [[x0, y0], [x1, y0], [x1, y1], [x0, y1]], z1, mat, (b || 0) + 0.28, tex);
}
function prism(out, cx, cy, r, z0, z1, n, mat, b) {
  const p = []; for (let i = 0; i < n; i++) { const a = (i / n) * Math.PI * 2 + Math.PI / n; p.push([cx + Math.cos(a) * r, cy + Math.sin(a) * r]); }
  for (let i = 0; i < n; i++) { const A = p[i], Bp = p[(i + 1) % n]; wall(out, A[0], A[1], Bp[0], Bp[1], z0, z1, mat, null, b); }
  slab(out, p, z1, mat, (b || 0) + 0.22);
}
function emitted(name, opts, wx = WEATHER) {
  const e = PropIso.emit(name, Object.assign({ weather: wx }, opts), { face: 'N', prefix: 'p_' });
  return { faces: e.faces, mats: e.mats, w: e.w, d: e.d, h: e.h };
}
const PROPS = {
  armchair: {
    label: 'Armchair (sitting room, two placed)', source: "PropIso.emit('armchair', wing) — the prop rig's own model",
    make(wx) { return emitted('armchair', { paint: 'blue', fabric: 'blue', fabric2: 'cream', wood: 'walnut' }, wx); },
  },
  kitchenDresser: {
    label: 'Kitchen dresser (glazed dish hutch)', source: "PropIso.emit('hutch', glazed) — the prop rig's own model",
    make(wx) { return emitted('hutch', { paint: 'cream', wood: 'pine', worktop: 'butcher' }, wx); },
  },
  logDesk: {
    label: "Keepers' desk with the station log", source: "PropIso.emit('writingDesk', pedestal) + the logbook, pen and rolled chart (new)",
    make(wx) {
      const e = emitted('writingDesk', { variant: 0, paint: null, wood: 'oak', fabric: 'sage' }, wx);
      const out = e.faces, mats = Object.assign({}, e.mats, propMats(wx)), top = 0.77;
      pbox(out, -0.30, 0.22, -0.22, 0.12, top, top + 0.03, 'leather', 0.1);          // the ledger's cover
      pbox(out, -0.28, -0.045, -0.20, 0.10, top + 0.03, top + 0.045, 'paper', 0.4);   // left page
      pbox(out, -0.035, 0.20, -0.20, 0.10, top + 0.03, top + 0.045, 'paper', 0.6);    // right page
      flatTop(out, -0.015, 0.175, -0.17, 0.0, top + 0.046, 'ink', 1.6, 0.02);         // the written half of the page: one flat block, no lines
      pbox(out, 0.30, 0.48, -0.16, -0.15, top, top + 0.012, 'dark', 0);               // pen
      pbox(out, -0.55, 0.45, 0.17, 0.25, top, top + 0.07, 'paper', 0.2);              // a rolled chart
      pbox(out, 0.42, 0.54, 0.0, 0.12, top, top + 0.10, 'brass', 0.3);                // inkwell / stamp
      return { faces: out, mats, w: e.w, d: e.d };
    },
  },
  radioTable: {
    label: "The station's radio-telephone on its side table", source: 'new model',
    make(wx) {
      const out = [], m = propMats(wx), top = 0.70, w = 0.31, d = 0.23;
      pbox(out, -w, w, -d, d, top - 0.04, top, 'wood', 0.12, plankTexU(0.2));
      for (const [lx, ly] of [[-w + 0.04, -d + 0.04], [w - 0.04, -d + 0.04], [-w + 0.04, d - 0.04], [w - 0.04, d - 0.04]]) pbox(out, lx - 0.025, lx + 0.025, ly - 0.025, ly + 0.025, 0, top - 0.04, 'wood', 0);
      pbox(out, -w + 0.04, w - 0.04, -d + 0.04, d - 0.04, 0.16, 0.19, 'wood', 0.05);   // shelf
      pbox(out, -0.24, 0.16, -0.14, 0.12, top, top + 0.10, 'iron', 0.1);              // power supply
      pbox(out, -0.22, 0.14, -0.13, 0.11, top + 0.10, top + 0.24, 'steel', 0.1);      // the set
      decalY(out, -0.13, -1, -0.20, -0.04, top + 0.13, top + 0.21, 'dark', 0, null, 0.05);   // speaker
      decalY(out, -0.13, -1, -0.02, 0.12, top + 0.16, top + 0.21, 'amber', 0.6, null, 0.06); // channel window
      decalY(out, -0.13, -1, 0.0, 0.10, top + 0.105, top + 0.15, 'dark', 0, null, 0.06);     // the knob row, one 2 px block
      decalY(out, -0.14, -1, -0.20, -0.17, top + 0.04, top + 0.06, 'red', 0.6, null, 0.06);  // power lamp
      pbox(out, 0.19, 0.27, -0.10, 0.08, top, top + 0.05, 'iron', 0.2);               // the handset in its cradle
      pbox(out, 0.17, 0.29, -0.13, -0.08, top, top + 0.07, 'iron', 0.1);
      pbox(out, 0.17, 0.29, 0.06, 0.11, top, top + 0.07, 'iron', 0.1);
      pbox(out, -0.27, -0.06, 0.13, 0.20, top, top + 0.008, 'paper', 0.5);           // the call log pad
      return { faces: out, mats: m, w: 2 * w, d: 2 * d };
    },
  },
  workBench: {
    label: 'Work bench with lamp spares (tower)', source: 'new model',
    make(wx) {
      const out = [], m = propMats(wx), w = 0.8, d = 0.32, top = 0.86;
      pbox(out, -w, w, -d, d, top - 0.06, top, 'wood', 0.12, plankTexU(0.16));
      for (const [lx, ly] of [[-w + 0.06, -d + 0.06], [w - 0.06, -d + 0.06], [-w + 0.06, d - 0.06], [w - 0.06, d - 0.06]]) pbox(out, lx - 0.04, lx + 0.04, ly - 0.04, ly + 0.04, 0, top - 0.06, 'wood', 0);
      pbox(out, -w + 0.06, w - 0.06, -d + 0.08, d - 0.06, 0.16, 0.20, 'pine', 0.05, plankTexU(0.16));   // the lower shelf
      pbox(out, -w, w, d - 0.04, d, top, top + 0.22, 'wood', 0.0);                    // back board
      pbox(out, 0.18, 0.62, -0.16, 0.18, 0.20, 0.40, 'red', 0.1);                     // a toolbox below
      pbox(out, 0.17, 0.63, -0.17, 0.19, 0.38, 0.41, 'red', 0.3);
      pbox(out, -0.72, -0.52, -d - 0.06, -d + 0.08, top - 0.12, top + 0.10, 'iron', 0.1);   // the vice
      pbox(out, -0.75, -0.49, -d - 0.10, -d - 0.06, top - 0.02, top + 0.10, 'iron', 0.2);
      pbox(out, -0.64, -0.60, -d - 0.22, -d - 0.10, top + 0.02, top + 0.05, 'tin', 0.4);
      // spare lamp parts: a big lamp bulb, a burner, a glass chimney, a spare lens prism, a can of mantles
      prism(out, -0.28, 0.02, 0.08, top, top + 0.05, 8, 'brass', 0.3);
      prism(out, -0.28, 0.02, 0.10, top + 0.05, top + 0.22, 10, 'glass', 0.4);
      prism(out, -0.28, 0.02, 0.06, top + 0.22, top + 0.27, 8, 'glass', 0.6);
      prism(out, -0.02, 0.05, 0.06, top, top + 0.09, 8, 'brass', 0.2);
      prism(out, 0.16, 0.02, 0.045, top, top + 0.26, 8, 'glass', 0.5);
      pbox(out, 0.34, 0.52, -0.06, 0.12, top, top + 0.12, 'lens', 0.5);
      pbox(out, 0.58, 0.70, -0.08, 0.04, top, top + 0.09, 'red', 0.3);
      pbox(out, 0.58, 0.70, -0.08, 0.04, top + 0.09, top + 0.10, 'paper', 0.5);
      pbox(out, -0.10, 0.30, -0.24, -0.20, top, top + 0.012, 'tin', 0.4);             // a spanner
      return { faces: out, mats: m, w: 2 * w, d: 2 * d };
    },
  },
  oilCans: {
    label: 'Oil cans on a drip tray (tower)', source: 'new model',
    make(wx) {
      const out = [], m = propMats(wx);
      pbox(out, -0.40, 0.40, -0.24, 0.24, 0, 0.03, 'tin', 0.1);                       // drip tray
      for (const [cx, cy] of [[-0.22, 0.06], [0.05, 0.06]]) {                        // two square kerosene tins
        pbox(out, cx - 0.12, cx + 0.12, cy - 0.12, cy + 0.12, 0.03, 0.39, 'red', 0.0);
        decalY(out, cy - 0.12, -1, cx - 0.10, cx + 0.10, 0.16, 0.27, 'cream', 0.3, null, 0.05);
        prism(out, cx + 0.06, cy + 0.06, 0.025, 0.39, 0.43, 6, 'brass', 0.3);
        pbox(out, cx - 0.06, cx + 0.02, cy - 0.01, cy + 0.01, 0.39, 0.45, 'tin', 0.3);
      }
      prism(out, 0.27, 0.06, 0.09, 0.03, 0.30, 10, 'brass', 0.1);                     // the feeder can
      prism(out, 0.27, 0.06, 0.05, 0.30, 0.36, 8, 'brass', 0.3);
      out.push(F([[0.33, 0.04, 0.24], [0.33, 0.08, 0.24], [0.45, 0.08, 0.40], [0.45, 0.04, 0.40]], 'brass', 0.5));
      prism(out, 0.18, -0.15, 0.055, 0.03, 0.15, 8, 'tin', 0.1);                      // a pump oiler
      pbox(out, 0.12, 0.14, -0.16, -0.14, 0.15, 0.26, 'tin', 0.3);
      return { faces: out, mats: m, w: 0.8, d: 0.48 };
    },
  },
};

PROPS.oilStove = {
  label: 'Oil space heater (sitting room)', source: 'new model',
  make(wx) {
    // a cabinet oil heater: enamel case on short feet, louvred front, sight glass, flue collar at the back
    const out = [], m = propMats(wx), w = 0.30, d = 0.22, h = 0.78;
    for (const [lx, ly] of [[-w + 0.04, -d + 0.04], [w - 0.04, -d + 0.04], [-w + 0.04, d - 0.04], [w - 0.04, d - 0.04]]) pbox(out, lx - 0.025, lx + 0.025, ly - 0.025, ly + 0.025, 0, 0.06, 'iron', 0);
    pbox(out, -w, w, -d, d, 0.06, h, 'enamel', 0.0);
    pbox(out, -w + 0.03, w - 0.03, -d + 0.03, d - 0.03, h, h + 0.02, 'iron', 0.1);          // the top grille
    for (let k = 0; k < 2; k++) decalY(out, -d, -1, -w + 0.06, w - 0.06, 0.46 + k * 0.16, 0.545 + k * 0.16, 'iron', 0, null, 0.05);   // two louvres, 2 px each
    decalY(out, -d, -1, -0.07, 0.07, 0.17, 0.27, 'amber', 0.6, null, 0.06);                 // sight glass
    decalY(out, -d, -1, 0.14, 0.23, 0.18, 0.27, 'brass', 0.6, null, 0.06);                  // the control knob (2 px)
    prism(out, 0, d - 0.07, 0.06, h + 0.02, 1.25, 8, 'iron', 0.1);                          // flue, to 1.25 m
    return { faces: out, mats: m, w: 2 * w, d: 2 * d, flue: [0, d - 0.07] };
  },
};

// ---- furnishing a room: coastalPass's way (the same catalogue model, a flat shadow under it) ----
// item: { id, model (a PROPS key) | cat (an interiorPropRig catalogue name) + opts, x, y, rot }
//   rot = degrees counter-clockwise; 0 = the piece's front toward -y (PropIso face 'N'), 90 = +x ('E'),
//   180 = +y ('S'), 270 = -x ('W'). Our own models may stand at any angle (the tower's curved wall).
let EXTRA_MATS = {};
let PREVIEW_FIXTURES = false;
// The SHIPPED room sheets are floor + walls + what hangs on them (BuildingInterior: "the room sheet is
// floor and FAR walls only ... the FURNITURE is separate sprites that Y-sort"). Free-standing furniture is
// drawn into the room only for the contact previews; a floor piece (a rug) is part of the floor.
let FURNISHED = false;
const rotXY = (x, y, a) => [x * Math.cos(a) - y * Math.sin(a), x * Math.sin(a) + y * Math.cos(a)];
function furnish(out, list) {
  for (const it of list) {
    if (!FURNISHED && !it.floor) continue;
    const pre = `f_${it.id}_`;
    let made;
    if (it.model) made = PROPS[it.model].make(ROOM_WEATHER);
    else { const e = PropIso.emit(it.cat, Object.assign({ weather: ROOM_WEATHER }, it.opts || {}), { face: 'N', prefix: '' }); made = { faces: e.faces, mats: e.mats, w: e.w, d: e.d }; }
    const a = (it.rot || 0) * DEG;
    for (const [k, v] of Object.entries(made.mats)) EXTRA_MATS[pre + k] = v;
    if (!it.noShadow) {
      const m = 0.07, hw2 = made.w / 2 + m, hd2 = made.d / 2 + m;
      const q = [[-hw2, -hd2], [hw2, -hd2], [hw2, hd2], [-hw2, hd2]].map(([x, y]) => { const r = rotXY(x, y, a); return [r[0] + it.x, r[1] + it.y, 0.007]; });
      out.push(F(q, 'shadow', -1.9, 0.004));
    }
    for (const f of made.faces) {
      // interiorPropRig.js paints a face whose material it does not list with 'body'; so do we
      const mk = made.mats[f.mat] ? f.mat : (made.mats.body ? 'body' : made.mats.p_body ? 'p_body' : f.mat);
      out.push(Object.assign({}, f, { mat: pre + mk, b: f.b || 0, db: f.db || 0,
        v: f.v.map(([x, y, z]) => { const r = rotXY(x, y, a); return [r[0] + it.x, r[1] + it.y, z]; }) }));
    }
    if (it.pipeTo && made.flue) {   // the stovepipe on up to the ceiling (the sheet cuts it at the plate)
      const r = rotXY(made.flue[0], made.flue[1], a);
      prism(out, r[0] + it.x, r[1] + it.y, 0.06, 1.25, it.pipeTo, 8, 'pipe', 0.1);
    }
  }
}
const SET = {   // the furniture set's own options (Interiors.json optionsJs), so a reused piece IS that piece
  bed: { wood: 'walnut', fabric: 'sage', fabric2: 'cream' }, chair: { wood: 'oak' }, table: { wood: 'oak', len: 0.35 },
  dresser: { paint: 'blue', wood: 'pine' }, seaChest: { wood: 'walnut' },
};
const GROUND_FURNITURE = [
  // sitting room: the oil stove against the hall partition, two chairs to it, the desk under the chart
  { id: 'oil_stove', model: 'oilStove', x: 1.15, y: -1.36, rot: 0, pipeTo: 2.3 },
  { id: 'rug', cat: 'rug', opts: { fabric: 'red', fabric2: 'gold', len: 0 }, x: 1.35, y: -2.3, rot: 0, noShadow: true, floor: true },
  { id: 'armchair_w', model: 'armchair', x: 0.30, y: -2.3, rot: 90 },
  { id: 'armchair_e', model: 'armchair', x: 2.42, y: -2.3, rot: 270 },
  { id: 'log_desk', model: 'logDesk', x: 0.90, y: -3.56, rot: 180 },
  { id: 'desk_chair', cat: 'chair', opts: SET.chair, x: 0.90, y: -2.98, rot: 0 },
  { id: 'radio_table', model: 'radioTable', x: 2.30, y: -3.67, rot: 180 },
  // kitchen: the table and two chairs mid-room, the dresser on the west wall past the window
  { id: 'kitchen_table', cat: 'table', opts: SET.table, x: -2.0, y: 2.25, rot: 90 },
  { id: 'kitchen_chair_w', cat: 'chair', opts: SET.chair, x: -2.72, y: 2.25, rot: 90 },
  { id: 'kitchen_chair_e', cat: 'chair', opts: SET.chair, x: -1.28, y: 2.25, rot: 270 },
  { id: 'kitchen_dresser', model: 'kitchenDresser', x: -2.79, y: 3.28, rot: 90 },
];
const UPPER_FURNITURE = [
  { id: 'bed_south', cat: 'bed', opts: SET.bed, x: X0 + 1.025, y: -2.5, rot: 90 },
  { id: 'sea_chest', cat: 'seaChest', opts: SET.seaChest, x: -0.70, y: -2.5, rot: 90 },
  { id: 'dresser_south', cat: 'dresser', opts: SET.dresser, x: X1 - 0.25, y: -2.5, rot: 270 },
  { id: 'bed_north', cat: 'bed', opts: SET.bed, x: X0 + 1.025, y: 2.75, rot: 90 },
  { id: 'dresser_north', cat: 'dresser', opts: SET.dresser, x: X1 - 0.25, y: 2.6, rot: 270 },
];
// The tower's pieces stand square to the curved wall: rot = the wall's bearing - 90 (front to the centre)
const towerAt = (deg, r) => ({ x: r * Math.cos(deg * DEG), y: r * Math.sin(deg * DEG), rot: deg - 90 });
const TOWER_FURNITURE = [
  Object.assign({ id: 'work_bench', model: 'workBench' }, towerAt(45, 1.50)),
  Object.assign({ id: 'oil_cans', model: 'oilCans' }, towerAt(90, 1.70)),
];
// Kitchen and bathroom FIXTURES are separate sprites in this project (RoomFixturePlan rows, north walls
// first), so the room sheet leaves their floor clear. These stand-ins (the prop rig's own range, counter,
// fridge, tub, close-coupled WC and wall-hung basin) are drawn ONLY into contact/preview_fixtures_*.png,
// to check that the planned fixtures fit; they are not in any sheet meant for import.
const FIXTURE_STANDINS = [
  { id: 'fx_range', cat: 'range', opts: {}, x: -0.66, y: 1.80, rot: 270 },
  { id: 'fx_counter', cat: 'counter', opts: { len: 0.63, paint: 'cream', wood: 'pine', worktop: 'slate' }, x: -0.28, y: 3.63, rot: 0 },
  { id: 'fx_fridge', cat: 'fridge', opts: { paint: 'white' }, x: -1.80, y: 3.60, rot: 0 },
  { id: 'fx_tub', cat: 'tub', opts: { variant: 1 }, x: 1.36, y: 3.12, rot: 0 },
  { id: 'fx_basin', cat: 'vanity', opts: { variant: 2 }, x: 2.25, y: 3.73, rot: 0 },
  { id: 'fx_wc', cat: 'toilet', opts: { variant: 1 }, x: 2.68, y: 2.95, rot: 270 },
];

// =====================================================================================================
// 8. Render, crop, pack
// =====================================================================================================
// THE CELL ORDER. The rig's camBasis(dir) turns the camera the other way from the project's cells: the
// interior bake renders cell k through dir (8 - k) % 8 (RigBaker.DirForCell for a counter-clockwise rig), so
// that cell k genuinely depicts +45*k (Interiors.json conventionNote). Cells here are rendered the same way.
// (Until 2026-12-06 this script rendered cell k through dir k: cells 1-3 and 5-7 were swapped, so the keepers'
// house stood half a turn out at the door-east facing. Cells 0 and 4 are the same either way.)
const dirForCell = (cell) => (8 - cell) % 8;
// turn: the room frame is the model frame turned by turn x 45 deg counter-clockwise. Turning the model is
// the same as turning the camera the other way, so cell d is the model seen from direction dirForCell(d) + turn.
function renderFacings(build, C, mats, turn = 0) {
  const frames = [];
  for (let dir = 0; dir < 8; dir++) {
    const B = camBasis((dirForCell(dir) + turn) % 8);
    EXTRA_MATS = {};
    const faces = build(B);
    frames.push(post(paint(faces, B, Object.assign({}, mats, EXTRA_MATS), C), C));
  }
  return frames;
}
function unionCrop(frames, C) {
  let x0 = C.W, y0 = C.H, x1 = -1, y1 = -1;
  for (const f of frames) for (let y = 0; y < C.H; y++) for (let x = 0; x < C.W; x++) if (f[y * C.W + x]) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
  return { x: x0, y: y0, w: x1 - x0 + 1, h: y1 - y0 + 1 };
}
function chooseGrid(cw, ch, cells, cap) {   // BuildingRigBaker.ChooseGrid
  const maxCols = Math.max(1, Math.floor(cap / Math.max(1, cw)));
  for (let c = Math.min(cells, maxCols); c >= 1; c--) { const r = Math.ceil(cells / c); if (r * ch <= cap && c * cw <= cap) return { cols: c, rows: r }; }
  throw new Error(`a ${cw}x${ch} cell cannot hold ${cells} facings under ${cap}`);
}
const RGB = new Map();
function pack(frames, C, crop, cols, rows) {
  const W = cols * crop.w, H = rows * crop.h, rgba = new Uint8Array(W * H * 4);
  frames.forEach((f, i) => {
    const ox = (i % cols) * crop.w, oy = Math.floor(i / cols) * crop.h;
    for (let y = 0; y < crop.h; y++) for (let x = 0; x < crop.w; x++) {
      const c = f[(y + crop.y) * C.W + (x + crop.x)]; if (!c) continue;
      let v = RGB.get(c); if (!v) { v = hex2rgb(c); RGB.set(c, v); }
      const j = ((oy + y) * W + ox + x) * 4; rgba[j] = v[0]; rgba[j + 1] = v[1]; rgba[j + 2] = v[2]; rgba[j + 3] = 255;
    }
  });
  return { rgba, W, H };
}
const r2 = (n) => Math.round(n * 100) / 100;
function anchorsFor(points, C, crop, turn = 0) {   // project model points per facing into cropped-cell px
  const res = {};
  for (const [k, p] of Object.entries(points)) {
    res[k] = { x: [], y: [] };
    for (let dir = 0; dir < 8; dir++) { const v = projVert(p[0], p[1], p[2] || 0, camBasis((dirForCell(dir) + turn) % 8), C); res[k].x.push(r2(v.sx - crop.x)); res[k].y.push(r2(v.sy - crop.y)); }
  }
  return res;
}

// =====================================================================================================
// 9. The plans, on the 1 m grid (cells counted from the floor centre: cell i spans [i, i+1))
// =====================================================================================================
function asciiPlan(kind) {
  const res = 4;   // characters per metre
  const xs = kind === 'tower' ? [-(TR + TT), TR + TT] : [-hw, hw], ys = kind === 'tower' ? [-(TR + TT), TR + TT] : [-hl, hl];
  const lines = [];
  for (let j = Math.ceil(ys[1] * res) - 1; j >= Math.floor(ys[0] * res); j--) {
    let row = '';
    for (let i = Math.floor(xs[0] * res); i < Math.ceil(xs[1] * res); i++) {
      const x = (i + 0.5) / res, y = (j + 0.5) / res;
      row += planChar(kind, x, y);
    }
    const yv = (j + 1) / res;
    lines.push((Number.isInteger(yv) ? String(yv).padStart(3) + ' ' : '    ') + row);
  }
  let axis = '    ';
  for (let i = Math.floor(xs[0] * res); i < Math.ceil(xs[1] * res); i++) { const xv = i / res; axis += Number.isInteger(xv) ? (xv < 0 ? '-' : String(xv)[0]) : ' '; }
  lines.push(axis);
  return lines.join('\n');
}
function planChar(kind, x, y) {
  const inR = (r, px, py) => px >= r[0] && px < r[1] && py >= r[2] && py < r[3];
  if (kind === 'tower') {
    const r = Math.hypot(x, y), th = Math.atan2(y, x);
    if (r > TR + TT) return ' ';
    const doorC = P.towerDoorDeg * DEG, dd = Math.abs(Math.atan2(Math.sin(th - doorC), Math.cos(th - doorC)));
    if (r > TR) return dd < 0.5 / TR ? 'D' : '#';
    const sp = SPIRAL; let rel = (sp.theta0 - th) * -sp.dir; rel = ((rel % (2 * Math.PI)) + 2 * Math.PI) % (2 * Math.PI);
    if (r >= sp.rIn && r <= sp.rOut && rel <= sp.n * sp.dth) { const k = Math.floor(rel / sp.dth); return k >= 10 ? 'H' : (k === 0 ? 'F' : 's'); }
    return Number.isInteger(Math.floor(x * 4) / 4) && Math.abs(x - Math.round(x)) < 0.13 ? ':' : (Math.abs(y - Math.round(y)) < 0.13 ? '.' : ' ');
  }
  const upper = kind === 'upper';
  if (Math.abs(x) > X1 || Math.abs(y) > Y1) {
    if (!upper && x > X1 && Math.abs(y - P.doorY) < 0.5) return 'D';
    for (const w of (upper ? UPPER.windows : GROUND.windows)) {
      if ((w.wall === 'W' && x < X0 || w.wall === 'E' && x > X1) && Math.abs(y - w.at) < 0.4) return 'w';
      if ((w.wall === 'S' && y < Y0 || w.wall === 'N' && y > Y1) && Math.abs(x - w.at) < 0.4) return 'w';
    }
    return '#';
  }
  for (const p of (upper ? UPPER.partitions : GROUND.partitions)) {
    const c = p.axis === 'y' ? y : x, a = p.axis === 'y' ? x : y;
    if (Math.abs(c - p.at) < 0.13 && a >= p.from && a <= p.to) return p.gaps.some(([g0, g1]) => a > g0 && a < g1) ? 'd' : '|';
  }
  if (upper) for (const r of UPPER.balustrade) { const c = r.axis === 'y' ? y : x, al = r.axis === 'y' ? x : y; if (Math.abs(c - r.at) < 0.13 && al >= r.from && al <= r.to) return 'b'; }
  const [cxh, cyh] = P.chimney; if (Math.abs(x - cxh) < 0.3 && Math.abs(y - cyh) < 0.3) return 'C';
  const s = GROUND.stair;
  if (!upper && inR([s.head, s.foot, s.y0, s.y1], x, y)) return x > s.foot - GOING ? 'F' : (x < s.head + GOING ? 'H' : 's');
  if (upper && inR([UPPER.well.x0, UPPER.well.x1, UPPER.well.y0, UPPER.well.y1], x, y)) return x < UPPER.well.x0 + GOING ? 'H' : 'o';
  return Math.abs(x - Math.round(x)) < 0.13 ? ':' : (Math.abs(y - Math.round(y)) < 0.13 ? '.' : ' ');
}

// =====================================================================================================
// 10. Main
// =====================================================================================================
// THE ROOM FRAME. BuildingInterior's doorway is on the room's +Y or -Y wall (_doorOnPlusY, _doorAcrossMetres).
// The keepers' entry is on a long side wall (model +x, toward the tower), so the house's ROOM frame is the
// model turned 90 deg: room +Y = toward the tower (model +x), room +X = model -y (south). The sheet's cell d
// is drawn in that frame, so the door is on +Y as in every cottage, and the room is 8.2 wide x 6.4 long.
// The tower's door is already on its -Y wall: its frame is the model's.
const HOUSE_TURN = 2;
const toRoom = (turn, x, y) => (turn === 2 ? [-y, x] : [x, y]);
const SHEETS = [
  { key: 'keepersHouse', sheet: 'Rooms/Interior_keepersHouse.png', label: "Keepers' house — ground floor", build: buildHouseGround, fw: P.houseLn, fl: P.houseWd, storeyZ: 0, turn: HOUSE_TURN,
    furniture: GROUND_FURNITURE, fixtures: FIXTURE_STANDINS,
    anchors: { floor: [0, 0, 0], door: [X1, P.doorY, 0], stairFoot: [GROUND.stair.foot + 0.52, 0.5, 0], stairHead: [GROUND.stair.head - 0.52, 0.5, P.storey], hearth: [P.chimney[0] - 0.3, P.chimney[1], 0] } },
  { key: 'keepersHouseUpper', sheet: 'Rooms/Interior_keepersHouseUpper.png', label: "Keepers' house — upper storey", build: buildHouseUpper, fw: P.houseLn, fl: P.houseWd, storeyZ: P.storey, turn: HOUSE_TURN,
    furniture: UPPER_FURNITURE,
    anchors: { floor: [0, 0, 0], stairHead: [GROUND.stair.head - 0.52, 0.5, 0], stairFoot: [GROUND.stair.foot + 0.52, 0.5, -P.storey] } },
  { key: 'lightTower', sheet: 'Rooms/Interior_lightTower.png', label: 'Light tower — ground room', build: buildTower, fw: 2 * (TR + TT), fl: 2 * (TR + TT), storeyZ: 0, turn: 0,
    furniture: TOWER_FURNITURE,
    anchors: { floor: [0, 0, 0], door: at(TR, P.towerDoorDeg * DEG, 0), stairFoot: at(SPIRAL.rWalk, SPIRAL.theta0 + 0.45, 0), hatch: at(1.57, SPIRAL.theta0 - 12.1 * SPIRAL.dth, P.storey) } },
];

// ---- the 1 m grid: one character per cell, cells counted from the floor centre (the sprite pivot) ----
// cell (i, j) spans x [i, i+1), y [j, j+1) in room-local metres; +x toward the tower, +y north.
function cellPlan(kind) {
  // a cell shows what covers most of it; a stair, well or stack shows if it covers a quarter of the cell;
  // an outside-wall cell shows D where the doorway crosses it, w for a window. Partitions run on cell
  // edges here, so they are not drawn: their doorways are listed under the plan.
  const xr = kind === 'tower' ? [-3, 2] : [-4, 3], yr = kind === 'tower' ? [-3, 2] : [-5, 4];
  const rooms = kind === 'ground' ? GROUND.rooms : kind === 'upper' ? UPPER.rooms : [];
  const letter = { sitting: 'L', hall: 'h', kitchen: 'K', bath: 'B', bedSouth: 's', landing: 'p', bedNorth: 'n' };
  const lines = [];
  for (let j = yr[1]; j >= yr[0]; j--) {
    let row = '';
    for (let i = xr[0]; i <= xr[1]; i++) {
      const n = {}, add = (k) => { n[k] = (n[k] || 0) + 1; };
      const N = 8;
      for (let a = 0; a < N; a++) for (let b = 0; b < N; b++) {
        const x = i + (a + 0.5) / N, y = j + (b + 0.5) / N, c = planChar(kind, x, y);
        if ('sFHo'.includes(c) && c !== ' ') add(c === 's' ? '=' : c);
        else if (c === 'C' || c === 'D' || c === 'w' || c === '#') add(c);
        else { const r = rooms.find((q) => x >= q.x[0] && x < q.x[1] && y >= q.y[0] && y < q.y[1]);
          if (r) add(letter[r.id]); else if (kind === 'tower' && Math.hypot(x, y) < TR) add('r'); else add(' '); }
      }
      const q = N * N / 4, has = (k) => (n[k] || 0) >= q;
      let ch;
      if (n.D) ch = 'D';
      else if (n.F >= 6) ch = 'F';
      else if (n.H >= 6) ch = 'H';
      else if (has('=') || (n['='] || 0) + (n.F || 0) + (n.H || 0) >= q) ch = '=';
      else if (has('o')) ch = 'o';
      else if (has('C')) ch = 'C';
      else ch = Object.entries(n).filter(([k]) => !'=FHoC'.includes(k)).sort((p1, p2) => p2[1] - p1[1])[0][0];
      if (ch === '#' && n.w) ch = 'w';
      row += ch + ' ';
    }
    lines.push(String(j).padStart(3) + '  ' + row);
  }
  let ax = '    '; for (let i = xr[0]; i <= xr[1]; i++) ax += String(i).padStart(2);
  lines.push(ax);
  return lines.join('\n');
}
if (ARGS.has('--cells')) {
  console.log('GROUND\n' + cellPlan('ground') + '\n\nUPPER\n' + cellPlan('upper') + '\n\nTOWER\n' + cellPlan('tower'));
  process.exit(0);
}
if (ARGS.has('--plans')) {
  console.log('GROUND\n' + asciiPlan('ground') + '\n\nUPPER\n' + asciiPlan('upper') + '\n\nTOWER\n' + asciiPlan('tower'));
  process.exit(0);
}

const outAbs = (rel) => path.join(REPO, OUT, rel);
const written = [], contract = { schema: 'light-station-interiors@1', writtenBy: 'tools/light-station-rooms/build.mjs', ppu: 32, facings: 8,
  note: 'GENERATED. Do not hand-edit: re-run the script. Pivot = the floor centre (rooms) or footprint centre (props), in cropped-cell px from the cell top-left, as Interiors.json. Unity pivot = (pivotX/cellW, (cellH-pivotY)/cellH). Anchors are per facing d0..d7.',
  rooms: [], props: [] };
let failed = 0;
function emit(rel, png, meta) {
  const abs = outAbs(rel);
  if (ARGS.has('--check')) {
    if (!fs.existsSync(abs)) { console.error('missing', rel); failed++; return; }
    const old = decodePng(fs.readFileSync(abs));
    const same = old.width === png.W && old.height === png.H && Buffer.compare(Buffer.from(old.rgba), Buffer.from(png.rgba)) === 0;
    if (!same) { console.error('DIFFERS', rel); failed++; } else console.log('same   ', rel);
    return;
  }
  fs.mkdirSync(path.dirname(abs), { recursive: true });
  fs.writeFileSync(abs, encodePng(png.rgba, png.W, png.H));
  written.push(rel); if (meta) console.log('wrote', rel, meta);
}
const FIXTURE_ROWS = {   // what each stand-in stands for: a RoomFixturePlan kind (its prefab and sprite)
  fx_range: ['Stove', 'Appliance_cookStove (the range)'], fx_fridge: ['Fridge', 'Fixture_fridge'],
  fx_counter: ['KitchenSink + PrepCounter', 'Fixture_kitchenSink at the west half of the run, Fixture_prepCounter at the east half'],
  fx_tub: ['Bath', 'Fixture_bath'], fx_basin: ['BathroomSink', 'Fixture_bathroomSink'], fx_wc: ['Toilet', 'Fixture_toiletModern'],
};
function placementsFor(sh) {
  const sprite = (it) => (it.model ? `InteriorProp_${it.model}.png (new, Props/)` : it.floor ? 'baked into the room sheet (a floor piece)'
    : `InteriorProp_${it.cat}.png (reused: Assets/_Project/Art/Sprites/Interiors/Props/)`);
  const row = (it, extra) => { const [rx, ry] = toRoom(sh.turn, it.x, it.y), rot = (((it.rot || 0) + sh.turn * 45) % 360 + 360) % 360;
    return Object.assign({ id: it.id, sprite: sprite(it), roomX: r2(rx), roomY: r2(ry), frontDeg: rot, turnSteps: rot / 45,
      modelX: r2(it.x), modelY: r2(it.y) }, extra || {}); };
  return { furniture: (sh.furniture || []).map((it) => row(it)),
    fixtures: (sh.fixtures || []).map((it) => row(it, { kind: FIXTURE_ROWS[it.id][0], sprite: FIXTURE_ROWS[it.id][1] })) };
}
const store = {};
for (const sh of SHEETS) {
  const frames = renderFacings(sh.build, ROOM_CANVAS, roomMats(0.3), sh.turn);
  const crop = unionCrop(frames, ROOM_CANVAS), g = chooseGrid(crop.w, crop.h, 8, 2048), png = pack(frames, ROOM_CANVAS, crop, g.cols, g.rows);
  store[sh.key] = { frames, crop, g };
  emit(sh.sheet, png, `${png.W}x${png.H} cell ${crop.w}x${crop.h} ${g.cols}x${g.rows}`);
  const pivX = ROOM_CANVAS.cx - crop.x, pivY = ROOM_CANVAS.gy - crop.y;
  contract.rooms.push({ key: sh.key, label: sh.label, sheet: path.basename(sh.sheet), facings: 8, cols: g.cols, rows: g.rows, cellW: crop.w, cellH: crop.h,
    nativeCellW: ROOM_CANVAS.W, nativeCellH: ROOM_CANVAS.H, cropX: crop.x, cropY: crop.y, pivotX: pivX, pivotY: pivY,
    unityPivotX: Math.round(pivX / crop.w * 1e6) / 1e6, unityPivotY: Math.round((crop.h - pivY) / crop.h * 1e6) / 1e6, sheetW: png.W, sheetH: png.H,
    footprintWidthMetres: r2(sh.fw), footprintLengthMetres: r2(sh.fl), storeyHeightMetres: P.storey,
    liftedByMetres: sh.storeyZ, wallHeightMetres: P.plate, convention: 'CounterClockwise (cell i depicts +45*i, as Interiors.json)',
    roomFrame: sh.turn ? 'room +Y = toward the tower (model +x); room +X = model -y (south). The door is on room +Y.' : 'the model frame; the door is on room -Y',
    door: sh.key === 'keepersHouse' ? { onPlusY: true, acrossMetres: r2(toRoom(sh.turn, X1, P.doorY)[0]), widthMetres: GROUND.door.w, heightMetres: GROUND.door.h }
      : sh.key === 'lightTower' ? { onPlusY: false, acrossMetres: 0, widthMetres: 1.0, heightMetres: 2.05 } : null,
    anchors: anchorsFor(sh.anchors, ROOM_CANVAS, crop, sh.turn),
    placements: placementsFor(sh) });
}
for (const [key, def] of Object.entries(PROPS)) {
  const made = def.make(WEATHER);
  const mats = Object.assign({}, propMats(), made.mats);
  for (const f of made.faces) if (!mats[f.mat]) f.mat = mats.p_body ? 'p_body' : 'wood';   // the prop rig's fallback
  const frames = []; for (let dir = 0; dir < 8; dir++) { const B = camBasis(dirForCell(dir)); frames.push(post(paint(made.faces, B, mats, PROP_CANVAS), PROP_CANVAS)); }
  const crop = unionCrop(frames, PROP_CANVAS), g = chooseGrid(crop.w, crop.h, 8, 2048), png = pack(frames, PROP_CANVAS, crop, g.cols, g.rows);
  store[key] = { frames, crop, g, prop: true };
  emit(`Props/InteriorProp_${key}.png`, png, `${png.W}x${png.H} cell ${crop.w}x${crop.h}`);
  const pivX = PROP_CANVAS.cx - crop.x, pivY = PROP_CANVAS.gy - crop.y;
  contract.props.push({ key, label: def.label, source: def.source, sheet: `InteriorProp_${key}.png`, facings: 8, cols: g.cols, rows: g.rows, cellW: crop.w, cellH: crop.h,
    nativeCellW: PROP_CANVAS.W, nativeCellH: PROP_CANVAS.H, cropX: crop.x, cropY: crop.y, pivotX: pivX, pivotY: pivY,
    unityPivotX: Math.round(pivX / crop.w * 1e6) / 1e6, unityPivotY: Math.round((crop.h - pivY) / crop.h * 1e6) / 1e6, sheetW: png.W, sheetH: png.H,
    propFootprintWidth: r2(made.w), propFootprintDepth: r2(made.d), front: '-Y (faces the camera in cell d0), as interiorPropRig.js' });
}

// ---- contact sheets: 1x everything; 4x the facings the station stands at, beside the sage cottage ----
function canvas(W, H, bg) { const rgba = new Uint8Array(W * H * 4); for (let i = 0; i < W * H; i++) { rgba[i * 4] = bg[0]; rgba[i * 4 + 1] = bg[1]; rgba[i * 4 + 2] = bg[2]; rgba[i * 4 + 3] = 255; } return { rgba, W, H }; }
function blit(dst, src, ox, oy, scale = 1, sx0 = 0, sy0 = 0, sw = src.W, sh = src.H) {
  for (let y = 0; y < sh * scale; y++) for (let x = 0; x < sw * scale; x++) {
    const sx = sx0 + Math.floor(x / scale), sy = sy0 + Math.floor(y / scale), si = (sy * src.W + sx) * 4;
    if (src.rgba[si + 3] === 0) continue;
    const dx = ox + x, dy = oy + y; if (dx < 0 || dy < 0 || dx >= dst.W || dy >= dst.H) continue;
    const di = (dy * dst.W + dx) * 4; dst.rgba[di] = src.rgba[si]; dst.rgba[di + 1] = src.rgba[si + 1]; dst.rgba[di + 2] = src.rgba[si + 2];
  }
}
if (!ARGS.has('--check')) {
  const readSheet = (rel) => { const d = decodePng(fs.readFileSync(path.join(REPO, rel))); return { rgba: d.rgba, W: d.width, H: d.height }; };
  const mine = (rel) => readSheet(path.join(OUT, rel));
  const BG = [60, 66, 72];
  const sageRel = 'Assets/_Project/Art/Sprites/Interiors/Rooms/Interior_sageCottage.png';
  const sage = fs.existsSync(path.join(REPO, sageRel)) && fs.readFileSync(path.join(REPO, sageRel)).readUInt32BE(0) === 0x89504e47 ? readSheet(sageRel) : null;
  const rooms = SHEETS.map((s) => mine(s.sheet)), props = Object.keys(PROPS).map((k) => mine(`Props/InteriorProp_${k}.png`));
  // the rooms as they will look furnished (planned furniture + kitchen/bath fixture stand-ins): previews only
  FURNISHED = true; PREVIEW_FIXTURES = true;
  const furnished = {};
  for (const sh of SHEETS) { const st = store[sh.key]; furnished[sh.key] = pack(renderFacings(sh.build, ROOM_CANVAS, roomMats(0.3), sh.turn), ROOM_CANVAS, st.crop, st.g.cols, st.g.rows); }
  FURNISHED = false; PREVIEW_FIXTURES = false;
  const all = (sage ? [sage] : []).concat(rooms, props);
  const c1 = canvas(Math.max(...all.map((s) => s.W)) + 16, all.reduce((a, s) => a + s.H + 12, 12), BG);
  let y = 8; for (const s of all) { blit(c1, s, 8, y); y += s.H + 12; }
  emit('contact/contact_1x.png', c1, 'contact 1x');
  // 4x: cell d0 and cell d1 of the sage cottage beside each new room, nearest-neighbour
  for (const dir of [0, 1]) {
    const cells = [];
    if (sage) { const sc = { w: 336, h: 277, cols: 6 }; cells.push({ src: sage, x: (dir % sc.cols) * sc.w, y: Math.floor(dir / sc.cols) * sc.h, w: sc.w, h: sc.h }); }
    for (const s of SHEETS) { const st = store[s.key]; cells.push({ src: furnished[s.key], x: (dir % st.g.cols) * st.crop.w, y: Math.floor(dir / st.g.cols) * st.crop.h, w: st.crop.w, h: st.crop.h }); }
    const W = cells.reduce((a, c) => a + c.w * 4 + 16, 16), H = Math.max(...cells.map((c) => c.h)) * 4 + 32;
    const c4 = canvas(W, H, BG); let x = 16;
    for (const c of cells) { blit(c4, c.src, x, 16, 4, c.x, c.y, c.w, c.h); x += c.w * 4 + 16; }
    emit(`contact/compare_4x_d${dir}.png`, c4, `compare 4x d${dir}`);
  }
  {   // every facing of every room, furnished, at 2x: a check of the plan, not an asset
    const list = SHEETS.map((s) => furnished[s.key]);
    const c = canvas(Math.max(...list.map((p) => p.W)) * 2 + 16, list.reduce((a, p) => a + p.H * 2 + 16, 16), BG);
    let yy = 8; for (const p of list) { blit(c, p, 8, yy, 2); yy += p.H * 2 + 16; }
    emit('contact/preview_furnished_2x.png', c, 'preview furnished');
  }
  const pW = Math.max(...props.map((s) => s.W)) * 4 + 32, pH = props.reduce((a, s) => a + s.H * 4 + 16, 16);
  const c4p = canvas(pW, pH, [129, 90, 57]); y = 16; for (const s of props) { blit(c4p, s, 16, y, 4); y += s.H * 4 + 16; }
  emit('contact/props_4x.png', c4p, 'props 4x');
  fs.writeFileSync(outAbs('rooms.json'), JSON.stringify(contract, null, 2) + '\n');
  console.log('wrote rooms.json');
}
if (failed) { console.error(`${failed} sheet(s) differ from this script's output`); process.exit(1); }
