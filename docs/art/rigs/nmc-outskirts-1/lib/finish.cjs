'use strict';
/* finish.cjs: one finish for big roofs and walls, used by every building here.
   A region is { x0, y0, x1, y1, pts? } in picture pixels (pts: its outline, when it is not a plain rectangle).
   Roofs:   seam(L, reg, o)  ribbed(L, reg, o)  membrane(L, reg, o)  shingle(L, reg, o)
   Age:     stain(L, x, y, w, len, key)  patch(L, x, y, w, h, o)
   Gear:    fanUnit  curb  stack  ridgeVent  skylight  hatch  pipe
   Walls:   boards  blocks  sheet  (and gutter, downpipe)
   Winter:  snowOn(L, reg, o) before the gear is drawn; the gear then sheds its own cap.
   The light comes from the upper left, as in every Nine Mile Creek sheet: shadows fall right and a little down. */
const K = require('./core.cjs'), { c, rng, lobe, wander } = K;

const outline = (r) => r.pts || [[r.x0, r.y0], [r.x1, r.y0], [r.x1, r.y1], [r.x0, r.y1]];
const within = (L, reg, fn) => { const old = L.day.clip, m = L.mask(t => t.poly(outline(reg), 1)); if (old) for (let i = 0; i < m.length; i++) m[i] &= old[i]; L.clip(m); fn(); L.clip(old); };

/* large washes of one step, wide apart: what weather does to a roof. They run down the slope and cross the seams. */
function washes(L, reg, o, R) { const on = c(o.ramp || 'tar', o.step), W = reg.x1 - reg.x0, H = reg.y1 - reg.y0, n = Math.max(2, Math.round(W * H / ((o.per || 21000) * 1.3)));
  for (let k = 0; k < n; k++) { const cx = reg.x0 + W * ((k + R.r(0.1, 0.9)) / n), cy = reg.y0 + H * R.r(0.08, 0.92), rx = Math.min(W * 0.3, R.r(44, 130)), ry = Math.min(H * 0.3, R.r(16, 40)); L.day.wash(lobe(cx, cy, rx, ry, R, 0.3), on, k % 4 === 2 ? 1 : -1); } }
/* the foot of a slope stays wet longest: a darker band with a slow edge */
function eave(L, reg, o, R) { const e = wander(reg.x1 - reg.x0, 3, Math.min(15, (reg.y1 - reg.y0) * 0.16), 7, R); for (let x = 0; x < e.length; x++) for (let y = 0; y < e[x]; y++) L.day.shadeAt(reg.x0 + x, reg.y1 - 1 - y, -1); }

/* standing seam and ribbed sheet. ramp, step: the metal. pitch: px between seams. laps: rows of sheets down the slope. */
function seam(L, reg, o) { const R = rng(o.key), d = L.day, p = o.pitch || 13, ramp = o.ramp, s = o.step, H = reg.y1 - reg.y0;
  within(L, reg, () => { d.rect(reg.x0, reg.y0, reg.x1 - reg.x0, H, c(ramp, s)); washes(L, reg, o, R);
    // single sheets of another age: never the whole slope, never two alike beside each other
    const laps = [reg.y0]; for (let k = 1; k <= (o.laps || 1); k++) laps.push(reg.y0 + Math.round(H * k / ((o.laps || 1) + 1) + R.r(-5, 5))); laps.push(reg.y1);
    for (let k = 0, x = reg.x0 + R.i(3, 9) * p; x < reg.x1 - p * 3; k++) { const w = R.i(1, 4), j = R.i(0, laps.length - 2); d.shadeRect(x, laps[j], w * p, laps[j + 1] - laps[j], R.ok(0.55) ? -1 : 1); x += (w + R.i(7, 17)) * p; }
    eave(L, reg, o, R);
    for (let j = 1; j < laps.length - 1; j++) for (let x = reg.x0; x < reg.x1;) { const w = R.i(2, 6) * p, dy = R.i(0, 1) * 2; d.shadeRect(x, laps[j] + dy, w, 1, -2); if (R.ok(0.3)) rustRun(L, x + R.i(0, w - 9), laps[j] + dy + 1, R.i(4, 9), R.i(5, 15), R); x += w; }
    for (let x = reg.x0 + (o.first || 0); x < reg.x1; x += p) { d.shadeRect(x, reg.y0, 1, H, o.rib ? -1 : -2); d.shadeRect(x + 1, reg.y0, o.rib ? 2 : 1, H, 1); }
  }); return laps0(reg, o); }
const laps0 = (reg, o) => ({ reg, pitch: o.pitch || 13 });
const ribbed = (L, reg, o) => seam(L, reg, Object.assign({ rib: true, pitch: 9 }, o));
function rustRun(L, x, y, w, len, R) { const e = wander(w, len * 0.35, len, 2, R); for (let i = 0; i < w; i++) for (let j = 0; j < e[i]; j++) L.day.set(x + i, y + j, c('rust', j < e[i] * 0.45 ? 3 : 4)); }

/* flat roof: membrane sheets with gravel drifted against the low side, seams far apart, a drain where the water went */
function membrane(L, reg, o) { const R = rng(o.key), d = L.day, H = reg.y1 - reg.y0, W = reg.x1 - reg.x0;
  within(L, reg, () => { d.rect(reg.x0, reg.y0, W, H, c(o.ramp || 'tar', o.step)); washes(L, reg, Object.assign({ per: 15000 }, o), R);
    const e = wander(W, 5, H * 0.24, 4, R, 3.4), f = wander(W, 2, H * 0.12, 4, R, 2.4); for (let x = 0; x < W; x++) { for (let y = 0; y < e[x]; y++) d.set(reg.x0 + x, reg.y1 - 1 - y, c(o.gravel || 'grav', o.gstep == null ? 2 : o.gstep)); for (let y = 0; y < Math.min(f[x], e[x] - 3); y++) d.set(reg.x0 + x, reg.y1 - 1 - y, c(o.gravel || 'grav', (o.gstep == null ? 2 : o.gstep) - 1)); }
    { const rows = [reg.y0]; for (let y = reg.y0 + R.i(14, 26); y < reg.y1; y += R.i(36, 46)) rows.push(y); rows.push(reg.y1);
      for (let k = 0; k + 1 < rows.length; k++) { if (k) d.shadeRect(reg.x0, rows[k], W, 1, -1); for (let x = reg.x0 + R.i(30, 150); x < reg.x1 - 20; x += R.i(110, 190)) d.shadeRect(x, rows[k] + 1, 1, rows[k + 1] - rows[k] - 1, -1); } }
  }); }

/* wooden or felt shingles seen down a slope: courses, broken by patches a shingle or two long */
function shingle(L, reg, o) { const R = rng(o.key), d = L.day, q = o.course || 7, H = reg.y1 - reg.y0;
  within(L, reg, () => { d.rect(reg.x0, reg.y0, reg.x1 - reg.x0, H, c(o.ramp, o.step)); washes(L, reg, o, R);
    for (let y = reg.y0, k = 0; y < reg.y1; y += q, k++) { d.shadeRect(reg.x0, y + q - 1, reg.x1 - reg.x0, 1, -1);
      for (let x = reg.x0 - R.i(0, 40); x < reg.x1;) { const w = R.i(8, 20); if (R.ok(o.mix == null ? 0.16 : o.mix)) { const v = R.ok(0.6) ? -1 : 1; d.shadeRect(x, y, w, q - 1, v); } x += w + R.i(6, 44); } }
    eave(L, reg, o, R); }); }

/* a run below something that drips. iron: rust; otherwise only a darker wet track */
function stain(L, x, y, w, len, key, iron) { const R = rng('stain' + key), e = wander(w, len * 0.4, len, 2, R); L.flush(() => { for (let i = 0; i < w; i++) for (let j = 0; j < e[i]; j++) { if (iron && j < e[i] * 0.5 && i > 0 && i < w - 1) L.day.set(x + i, y + j, c('rust', j < 4 ? 2 : 3)); else L.day.shadeAt(x + i, y + j, -1); } }); }
/* a mended place: a newer sheet screwed over the old, its lower edge in shadow */
function patch(L, x, y, w, h, o) { L.flush(() => { L.day.rect(x, y, w, h, c(o.ramp, o.step)); L.day.rect(x, y, w, 1, c(o.ramp, o.step + 1)); L.day.rect(x, y + h - 1, w, 1, c(o.ramp, o.step - 2)); L.day.shadeRect(x + 1, y + h, w, 2, -1); if (o.screws !== false) for (let i = x + 4; i < x + w - 4; i += 12) { L.day.rect(i, y + 3, 2, 2, c(o.ramp, o.step - 2)); } }); }

// ---- gear. Each: a shadow on the roof, the thing, its snow cap, and a run below it.
/* a box standing on a roof: x, y its lower left on the picture; w across, up its height, back its depth (as drawn) */
function curb(L, x, y, w, up, back, ramp, step, o = {}) { const d = L.day, sh = Math.round(up * 0.9); L.shadow([[x + w, y - up - back + 6], [x + w + sh, y - back + 4], [x + w + sh, y + 3], [x + 4, y + 3], [x + 4, y], [x + w, y]], -2);
  d.rect(x, y - up, w, up, c(ramp, step - 2)); d.rect(x, y - up - back, w, back, c(ramp, step)); d.rect(x, y - up - back, w, 1, c(ramp, step + 1)); d.rect(x, y - up, w, 1, c(ramp, step + 1)); d.rect(x + w - 1, y - up, 1, up, c(ramp, step - 3)); d.rect(x, y - 2, w, 2, c(ramp, step - 3));
  if (o.louvre) for (let j = y - up + 4; j < y - 3; j += 3) d.rect(x + 3, j, w - 6, 1, c(ramp, step - 4));
  if (o.snow !== false) cap(L, x, y - up - back, w, back, o.hot); }
/* snow lying on a flat top of w x back px; it stands two pixels proud at the front */
function cap(L, x, y, w, back, hot) { const R = rng('cap' + x + ',' + y + ',' + w), s = L.snow; if (w < 4) return; if (hot) return;
  s.rect(x, y - 1, w, back + 1, c('snow', 4)); const e = wander(w, 1, 3, 3, R); for (let i = 0; i < w; i++) for (let j = 0; j < e[i]; j++) s.set(x + i, y + back + j, c('snow', j === e[i] - 1 ? 2 : 3)); if (w > 14 && back > 6) s.rect(x + 2, y, Math.round(w * 0.55), Math.round(back * 0.45), c('snow', 5)); }
function fanUnit(L, x, y, w, up, back, o = {}) { const d = L.day; curb(L, x, y, w, up, back, 'galv', 5, { louvre: true }); const n = Math.max(1, Math.round(w / 62)), r = Math.min(back * 0.62, w / n * 0.38); const s = L.snow;
  for (let k = 0; k < n; k++) { const cx = x + w * (k + 0.5) / n, cy = y - up - back / 2, ry = Math.min(back / 2 - 2, r * 0.68); d.ell(cx, cy, r, ry, c('galv', 1)); d.ell(cx, cy + 1, r - 2, ry - 2, c('ink', 3)); d.rect(cx - r + 3, cy, r * 2 - 6, 2, c('galv', 0)); d.rect(cx - 1, cy - ry + 3, 2, ry * 2 - 5, c('galv', 0)); d.ell(cx, cy + 0.5, 4, 3, c('galv', 4)); } if (o.pipe) { d.rect(x - 13, y - 7, 13, 3, c('rust', 3)); d.rect(x - 13, y - 4, 13, 1, c('rust', 1)); L.shadow([[x - 13, y - 3], [x, y - 3], [x, y], [x - 13, y]], -1); } stain(L, x + Math.round(w * 0.3), y + 2, 9, 20, 'fan' + x, true); }
/* a round stack with a rain cap */
function stack(L, x, y, r, up, o = {}) { const d = L.day, m = o.ramp || 'galv', s = o.step || 4; const sx = Math.round(up * 0.55), sy = Math.round(up * 0.2); L.shadow([[x + 1, y - r], [x + 1 + sx, y - r + sy], [x + 1 + sx + r * 1.6, y - r + sy + 3], [x + 1 + sx + r, y + sy + 3], [x + 1 + sx - 2, y + sy + 2], [x, y + 2]], -2);
  d.ell(x, y - 1, r + 2, r * 0.6 + 1, c(m, s - 2)); d.rect(x - r, y - up, r, up, c(m, s)); d.rect(x, y - up, r, up, c(m, s - 2)); d.rect(x - r, y - up * 0.55, r * 2, 2, c('rust', 2)); if (!o.open) { d.ell(x, y - up - 1, r + 2, r * 0.6 + 1, c(m, s - 2)); d.ell(x, y - up - 3, r + 2, r * 0.6 + 1, c(m, s + 1)); if (!o.hot) { L.snow.ell(x, y - up - 4, r + 1, r * 0.6, c('snow', 5)); } } else d.ell(x, y - up, r, r * 0.6, c('ink', 1)); stain(L, x - 4, y + Math.round(r * 0.66), 8, o.run || 26, 'st' + x + y, o.iron !== false); }
function ridgeVent(L, x, y, w) { curb(L, x, y, w, 11, 15, 'galv', 5, { louvre: true, hot: false }); stain(L, x + 7, y, w - 14, 34, 'rv' + x, true); }
/* a see-through sheet let into the roof: by day pale and dull, in the dark a dim lamp-warm strip */
function skylight(L, x, y, w, h, o = {}) { const R = rng('sky' + x + y), d = L.day; d.rect(x, y, w, h, c('cream', 2)); d.shade(lobe(x + w / 2, y + h * R.r(0.55, 0.8), w * 0.7, h * 0.26, R), -1); d.rect(x, y, w, 1, c('galv', 6)); d.rect(x, y + h - 1, w, 1, c('galv', 2)); d.rect(x, y, 1, h, c('galv', 3)); d.rect(x + w - 1, y, 1, h, c('galv', 2)); for (let i = x + 12; i < x + w - 4; i += 13) d.shadeRect(i, y + 1, 1, h - 2, -1);
  if (o.lit) { const n = L.night; n.rect(x + 1, y + 1, w - 2, h - 2, c('warm', 2)); n.poly(lobe(x + w / 2, y + h * 0.45, w * 0.34, h * 0.3, R, 0.15), c('warm', 3)); for (let i = x + 12; i < x + w - 4; i += 13) n.rect(i, y + 1, 1, h - 2, c('warm', 1)); } }
function hatch(L, x, y, w = 26) { curb(L, x, y, w, 5, 16, 'galv', 4); L.day.rect(x + w / 2 - 4, y - 16, 8, 2, c('galv', 1)); }
function pipe(L, x, y, up) { L.shadow([[x + 2, y - 2], [x + 2 + up * 0.7, y + up * 0.18], [x + up * 0.7, y + up * 0.18 + 2], [x, y + 1]], -2); L.day.rect(x - 3, y - 2, 8, 3, c('char', 3)); L.day.rect(x, y - up, 2, up, c('ink', 3)); L.day.rect(x - 1, y - up - 1, 4, 2, c('ink', 4)); }

// ---- walls
/* lapped boards or shingles: courses every q px, quiet, with weather toward the foot */
function boards(L, x, y, w, h, ramp, step, o = {}) { const R = rng(o.key || ramp + x + y), d = L.day, q = o.course || 6; d.rect(x, y, w, h, c(ramp, step));
  for (let k = 0; k < Math.max(1, w / 260); k++) d.shade(lobe(x + R.r(0, w), y + R.r(0.2, 0.9) * h, R.r(24, 70), R.r(8, 20), R), R.ok(0.7) ? -1 : 1).clip;
  for (let j = y + q - 1; j < y + h; j += q) { d.shadeRect(x, j, w, 1, -1); if (o.shingled) for (let i = x + R.i(0, 20); i < x + w - 2; i += R.i(9, 30)) d.shadeRect(i, j - q + 1, 1, q - 1, -1); }
  const e = wander(w, 2, o.damp || 8, 6, R); for (let i = 0; i < w; i++) for (let j = 0; j < e[i]; j++) d.shadeAt(x + i, y + h - 1 - j, -1); d.shadeRect(x, y, w, o.under == null ? 5 : o.under, -2); }
function blocks(L, x, y, w, h, ramp, step, o = {}) { const R = rng(o.key || ramp + x), d = L.day, bw = o.bw || 13, bh = o.bh || 7; d.rect(x, y, w, h, c(ramp, step)); for (let j = y, k = 0; j < y + h; j += bh, k++) { d.shadeRect(x, j + bh - 1, w, 1, -1); for (let i = x - (k % 2 ? bw / 2 | 0 : 0); i < x + w; i += bw) { if (i > x) d.shadeRect(i, j, 1, bh - 1, -1); if (R.ok(0.07)) d.shadeRect(Math.max(x, i + 1), j, Math.min(bw - 1, x + w - i - 1), bh - 1, R.ok(0.6) ? -1 : 1); } }
  const e = wander(w, 0, o.damp || 5, 6, R); for (let i = 0; i < w; i++) for (let j = 0; j < e[i]; j++) d.shadeAt(x + i, y + h - 1 - j, -1); if (o.under) d.shadeRect(x, y, w, o.under, -2); }
function sheet(L, x, y, w, h, ramp, step, o = {}) { const R = rng(o.key || ramp + x), d = L.day, p = o.pitch || 8; d.rect(x, y, w, h, c(ramp, step)); for (let i = x + p - 1; i < x + w; i += p) { d.shadeRect(i, y, 1, h, -1); d.shadeRect(i + 1, y, 1, h, 1); }
  const e = wander(w, 3, o.damp || 12, 6, R); for (let i = 0; i < w; i++) for (let j = 0; j < e[i]; j++) d.shadeAt(x + i, y + h - 1 - j, -1); d.shadeRect(x, y, w, o.under == null ? 6 : o.under, -2); }
function gutter(L, x, y, w, ramp = 'galv', step = 5) { const d = L.day; d.rect(x, y, w, 4, c(ramp, step)); d.rect(x, y, w, 1, c(ramp, step + 1)); d.rect(x, y + 3, w, 1, c(ramp, step - 3)); d.rect(x, y + 4, w, 2, 0 || d.get(x + 2, y + 4) ? K.stepBy(d.get(x + 2, y + 4), -2) : c(ramp, step - 4)); }
function downpipe(L, x, y, h, ramp = 'galv', step = 4) { const d = L.day; d.shadeRect(x + 4, y, 2, h, -1); d.rect(x, y, 2, h, c(ramp, step)); d.rect(x + 2, y, 2, h, c(ramp, step - 2)); for (let j = y + 12; j < y + h - 6; j += 26) d.rect(x - 1, j, 6, 2, c(ramp, step - 1)); d.rect(x - 2, y + h - 3, 4, 3, c(ramp, step - 1)); }

// ---- snow over a roof. It lies thick in the middle, thins at the edges so the roof shows, and has slid at the foot.
function snowOn(L, reg, o = {}) { const R = rng('snow' + (o.key || reg.x0)), s = L.snow, x0 = reg.x0, W = reg.x1 - x0, H = reg.y1 - reg.y0, m = o.edge || 7;
  const t = wander(W, 1, m * 0.8, 6, R), b = wander(W, 1, m, 5, R), lf = wander(H, 1, m, 6, R), rt = wander(H, 1, m, 6, R);
  const slid = []; for (let x = R.i(40, 150); x < W - 60 && !o.flat; x += R.i(170, 330)) slid.push([x, x + R.i(36, 96), R.i(12, Math.max(14, Math.min(44, H * 0.3)))]);
  within(L, reg, () => { for (let x = 0; x < W; x++) { let foot = b[x]; for (const q of slid) if (x >= q[0] && x < q[1]) { const u = Math.min(x - q[0], q[1] - x) >> 2; foot = Math.max(foot, q[2] - Math.max(0, 5 - u) * 2 + (((x >> 3) * 7) % 5) - 2); } const top = reg.y0 + t[x], bot = reg.y1 - foot; for (let y = top; y < bot; y++) { const j = y - reg.y0; if (x < lf[j] || x >= W - rt[j]) continue; s.set(x0 + x, y, c('snow', y >= bot - 3 ? 2 : 4)); } }
    const n = Math.max(2, Math.round(W * H / 15000)); for (let k = 0; k < n; k++) s.shade(lobe(x0 + W * (k + R()) / n, reg.y0 + H * R.r(0.1, 0.9), R.r(26, 80), R.r(9, 30), R, 0.3), R.ok(0.55) ? 1 : -1);
    if (o.pitch) for (let x = x0 + (o.first || 0); x < reg.x1; x += o.pitch) { let y = reg.y0; while (y < reg.y1) { const L1 = R.i(14, 50); if (R.ok(0.3)) s.shadeRect(x, y, 2, L1, -1); y += L1; } } }); }
/* snow and ice along an eave line: a lip, and icicles in uneven bunches */
function eaveSnow(L, x, y, w, o = {}) { const R = rng('eave' + x + y), s = L.snow, e = wander(w, 1, 4, 5, R); for (let i = 0; i < w; i++) for (let j = -2; j < e[i]; j++) s.set(x + i, y + j, c('snow', j === e[i] - 1 ? 2 : 4)); for (let i = R.i(6, 30); i < w - 6; i += R.ok(0.5) ? R.i(5, 9) : R.i(24, 70)) { const h = R.i(4, o.ice || 10); s.rect(x + i, y + e[i], 2, h, c('snow', 3)); s.rect(x + i, y + e[i], 1, h, c('snow', 5)); } }
function sill(L, x, y, w) { const R = rng('sill' + x), e = wander(w, 2, 4, 4, R); for (let i = 0; i < w; i++) for (let j = 0; j < e[i]; j++) L.snow.set(x + i, y - 1 - j + 1, c('snow', j ? 4 : 3)); }

/* a gooseneck over a board: arm, shade, and the lamp's point for the sidecar */
function gooseneck(L, x, y, out = 11, ramp = 'ink') { const d = L.day; d.rect(x, y - 5, 2, 7, c(ramp, 3)); d.rect(x, y - 6, 2, 1, c(ramp, 4)); d.rect(x - 3, y + 2, 8, 2, c(ramp, 3)); d.rect(x - 5, y + 4, 12, 3, c(ramp, 2)); d.rect(x - 5, y + 4, 4, 1, c(ramp, 4)); d.rect(x - 3, y + 7, 8, 1, c('cream', 4)); L.snow.rect(x - 4, y + 2, 9, 2, c('snow', 4)); L.keepLamp = (L.keepLamp || 0) + 1; return [x + 1, y + 8]; }

module.exports = { outline, within, seam, ribbed, membrane, shingle, washes, stain, patch, rustRun, curb, cap, fanUnit, stack, ridgeVent, skylight, hatch, pipe, boards, blocks, sheet, gutter, downpipe, snowOn, eaveSnow, sill, gooseneck };

/* a slope that runs to the side, seen from the gable end. The finish is laid flat on a sheet of its own (its long way along the
   ridge) and carried over pixel by pixel, so every finish above serves here too.
   s: { ridge: x, eave: x, top: [y at the ridge, y at the eave], long: length along the ridge in px, dim: steps darker (the far-from-sun side) } */
function side(L, s, lay) { const w = Math.abs(s.eave - s.ridge), t = new K.Layers(s.long, w); lay(t, { x0: 0, y0: 0, x1: s.long, y1: w }); const dir = Math.sign(s.eave - s.ridge); for (let u = 0; u < w; u++) { const x = s.ridge + dir * u - (dir < 0 ? 1 : 0), y0 = Math.round(s.top[0] + (s.top[1] - s.top[0]) * u / w); for (let v = 0; v < s.long; v++) { const q = t.day.d[u * s.long + v]; if (q) L.day.set(x, y0 + v, s.dim ? K.stepBy(q, -s.dim) : q); const n = t.snow.d[u * s.long + v]; if (n) L.snow.set(x, y0 + v, s.dim ? K.stepBy(n, -s.dim) : n); } } }
module.exports.side = side;
