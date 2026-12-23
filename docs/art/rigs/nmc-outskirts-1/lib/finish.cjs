'use strict';
/* finish.cjs: one finish for big roofs and walls, used by every building here.
   A region is { x0, y0, x1, y1, pts? } in picture pixels (pts: its outline, when it is not a plain rectangle).
   Roofs:   seam(L, reg, o)  ribbed(L, reg, o)  membrane(L, reg, o)  shingle(L, reg, o)
   Age:     stain(L, x, y, w, len, key)  patch(L, x, y, w, h, o)
   Gear:    fanUnit  curb  stack  ridgeVent  skylight  hatch  pipe
   Walls:   boards  blocks  sheet  (and gutter, downpipe)
   Winter:  snowOn(L, reg, o) before the gear is drawn; the gear then sheds its own cap.
   The light comes from the upper left, as in every Nine Mile Creek sheet: shadows fall right and a little down. */
const K = require('./core.cjs'), { c, rng, wander } = K;

const outline = (r) => r.pts || [[r.x0, r.y0], [r.x1, r.y0], [r.x1, r.y1], [r.x0, r.y1]];
const within = (L, reg, fn) => { const old = L.day.clip, m = L.mask(t => t.poly(outline(reg), 1)); if (old) for (let i = 0; i < m.length; i++) m[i] &= old[i]; L.clip(m); fn(); L.clip(old); };

/* wear on a sloped roof follows its sheets. A streak starts at the ridge or a lap and runs DOWN the slope, a whole sheet wide, each sheet to
   its own length: straight sides on the seams, a square foot, one step of tone. It never lies on a place named in o.clear (a roof window). */
const hits = (o, x, y, w, h) => (o.clear || []).some(q => x < q[0] + q[2] && x + w > q[0] && y < q[1] + q[3] && y + h > q[1]);
function streaks(L, reg, o, R, p, starts) { const on = c(o.ramp, o.step), W = reg.x1 - reg.x0, H = reg.y1 - reg.y0, first = o.first || 0; for (let i = R.i(0, 3), k = 0; first + (i + 1) * p < W; k++) { const n = R.i(1, 3), y = reg.y0 + starts[R.i(0, starts.length - 1)], room = reg.y1 - y, len = room * R.r(0.3, 0.85), d = k % 5 === 3 ? 1 : -1;
    for (let q = 0; q < n; q++) { const x = reg.x0 + first + (i + q) * p, h = Math.round(len * (q % 2 ? R.r(0.45, 0.8) : 1)); if (x + p > reg.x1 || hits(o, x, y, p, h)) continue; for (let b = 0; b < h; b++) for (let a = 0; a < p; a++) { const X = x + a, Y = y + b, z = Y * L.w + X; if (L.day.get(X, Y) === on && !(L.day.clip && !L.day.clip[z])) L.day.d[z] = K.stepBy(on, d); } } i += n + R.i(3, 9); } }
/* the foot of a slope stays wet longest: a darker band, square at every seam */
function eave(L, reg, o, R, p) { for (let x = reg.x0 + (o.first || 0) - p; x < reg.x1; x += p) { const h = R.i(3, Math.max(4, Math.min(13, (reg.y1 - reg.y0) * 0.12))); L.day.shadeRect(Math.max(x, reg.x0), reg.y1 - h, Math.min(p, reg.x1 - x), h, -1); } }

/* standing seam and ribbed sheet. ramp, step: the metal. pitch: px between seams. laps: rows of sheets down the slope. */
function seam(L, reg, o) { const R = rng(o.key), d = L.day, p = o.pitch || 13, ramp = o.ramp, s = o.step, H = reg.y1 - reg.y0;
  within(L, reg, () => { d.rect(reg.x0, reg.y0, reg.x1 - reg.x0, H, c(ramp, s)); const sheetW = o.rib ? p * 3 : p; if (!L.grid || !o.side) L.grid = { x0: reg.x0 + (o.first || 0), p };
    // single sheets of another age: never the whole slope, never two alike beside each other
    const laps = [reg.y0]; for (let k = 1; k <= (o.laps || 1); k++) laps.push(reg.y0 + Math.round(H * k / ((o.laps || 1) + 1) + R.r(-5, 5))); laps.push(reg.y1); streaks(L, reg, o, R, sheetW, laps.slice(0, -1).map(y => y - reg.y0));
    for (let k = 0, x = reg.x0 + R.i(3, 9) * p; x < reg.x1 - p * 3; k++) { const w = R.i(1, 2), j = R.i(0, laps.length - 2); if (!hits(o, x, laps[j], w * p, laps[j + 1] - laps[j])) d.shadeRect(x, laps[j], w * p, laps[j + 1] - laps[j], k % 2 ? -1 : 1); x += (w + R.i(9, 21)) * p; }
    eave(L, reg, o, R, sheetW);
    for (let j = 1; j < laps.length - 1; j++) for (let x = reg.x0; x < reg.x1;) { const w = R.i(2, 6) * p, dy = R.i(0, 1) * 2; d.shadeRect(x, laps[j] + dy, w, 1, -2); if (R.ok(0.3)) rustRun(L, x + R.i(0, w - 9), laps[j] + dy + 1, R.i(4, 9), R.i(5, 15), R); x += w; }
    for (let x = reg.x0 + (o.first || 0); x < reg.x1; x += p) { d.shadeRect(x, reg.y0, 1, H, o.rib ? -1 : -2); d.shadeRect(x + 1, reg.y0, o.rib ? 2 : 1, H, 1); }
  }); return laps0(reg, o); }
const laps0 = (reg, o) => ({ reg, pitch: o.pitch || 13 });
const ribbed = (L, reg, o) => seam(L, reg, Object.assign({ rib: true, pitch: 9 }, o));
function rustRun(L, x, y, w, len, R) { const n = Math.max(1, Math.round(w / 4)); for (let k = 0; k < n; k++) { const a = Math.round(k * w / n), b = Math.round((k + 1) * w / n), h = Math.max(3, Math.round(len * R.r(0.45, 1))); L.day.rect(x + a, y, b - a, h, c('rust', 4)); L.day.rect(x + a, y, b - a, Math.ceil(h * 0.45), c('rust', 3)); } }

/* flat roof: membrane sheets with gravel drifted against the low side, seams far apart, a drain where the water went */
function membrane(L, reg, o) { const R = rng(o.key), d = L.day, H = reg.y1 - reg.y0, W = reg.x1 - reg.x0;
  within(L, reg, () => { d.rect(reg.x0, reg.y0, W, H, c(o.ramp || 'tar', o.step));     const e = wander(W, 5, H * 0.24, 4, R, 3.4), f = wander(W, 2, H * 0.12, 4, R, 2.4); for (let x = 0; x < W; x++) { for (let y = 0; y < e[x]; y++) d.set(reg.x0 + x, reg.y1 - 1 - y, c(o.gravel || 'grav', o.gstep == null ? 2 : o.gstep)); for (let y = 0; y < Math.min(f[x], e[x] - 3); y++) d.set(reg.x0 + x, reg.y1 - 1 - y, c(o.gravel || 'grav', (o.gstep == null ? 2 : o.gstep) - 1)); }
    { const rows = [reg.y0], on = c(o.ramp || 'tar', o.step); for (let y = reg.y0 + R.i(14, 26); y < reg.y1; y += R.i(36, 46)) rows.push(y); rows.push(reg.y1); let run = 0;
      for (let k = 0; k + 1 < rows.length; k++) { if (k) d.shadeRect(reg.x0, rows[k], W, 1, -1); let a = reg.x0; for (let x = reg.x0 + R.i(30, 150); a < reg.x1; x += R.i(90, 170)) { const b = x > reg.x1 - 20 ? reg.x1 : x; run++; const t = run % 5 === 1 ? -1 : run % 5 === 4 ? 1 : 0; if (t) for (let y = rows[k] + 1; y < rows[k + 1]; y++) for (let i = a; i < b; i++) if (d.get(i, y) === on) d.set(i, y, K.stepBy(on, t)); if (b < reg.x1) d.shadeRect(b, rows[k] + 1, 1, rows[k + 1] - rows[k] - 1, -1); a = b; if (b === reg.x1) break; } } }
  }); }

/* wooden or felt shingles seen down a slope: courses, broken by patches a shingle or two long */
function shingle(L, reg, o) { const R = rng(o.key), d = L.day, q = o.course || 7, H = reg.y1 - reg.y0;
  within(L, reg, () => { d.rect(reg.x0, reg.y0, reg.x1 - reg.x0, H, c(o.ramp, o.step)); streaks(L, reg, o, R, 14, [0, 0, Math.round(H * 0.3 / q) * q]);
    for (let y = reg.y0, k = 0; y < reg.y1; y += q, k++) { d.shadeRect(reg.x0, y + q - 1, reg.x1 - reg.x0, 1, -1);
      for (let x = reg.x0 - R.i(0, 40); x < reg.x1;) { const w = R.i(8, 20); if (R.ok(o.mix == null ? 0.16 : o.mix)) { const v = R.ok(0.6) ? -1 : 1; d.shadeRect(x, y, w, q - 1, v); } x += w + R.i(6, 44); } }
    eave(L, reg, o, R, 14); }); }

/* a run below something that drips. iron: rust; otherwise only a darker wet track */
function stain(L, x, y, w, len, key, iron) { const R = rng('stain' + key), n = Math.max(1, Math.round(w / 5)); L.flush(() => { for (let k = 0; k < n; k++) { const a = Math.round(k * w / n), b = Math.round((k + 1) * w / n), h = Math.round(len * R.r(0.5, 1)), f = iron ? Math.round(h * 0.45) : 0; if (f) { L.day.rect(x + a, y, b - a, f, c('rust', 3)); L.day.rect(x + a, y, b - a, 3, c('rust', 2)); } L.day.shadeRect(x + a, y + f, b - a, h - f, -1); } }); }
/* the long wet track below a vent: whole sheets, from the thing down the slope */
function track(L, x, y, w, len, key) { const g = L.grid; if (!g) return; const R = rng('track' + key), a = Math.floor((x - g.x0) / g.p), b = Math.max(a + 1, Math.floor((x + w - g.x0) / g.p)); L.flush(() => { for (let k = a; k < b; k++) L.day.shadeRect(g.x0 + k * g.p + 2, y, g.p - 2, Math.round(len * R.r(0.55, 1)), -1); }); }
/* a mended place: a newer sheet screwed over the old, its lower edge in shadow */
function patch(L, x, y, w, h, o) { L.flush(() => { L.day.rect(x, y, w, h, c(o.ramp, o.step)); L.day.rect(x, y, w, 1, c(o.ramp, o.step + 1)); L.day.rect(x, y + h - 1, w, 1, c(o.ramp, o.step - 2)); L.day.shadeRect(x + 1, y + h, w, 2, -1); if (o.screws !== false) for (let i = x + 4; i < x + w - 4; i += 12) { L.day.rect(i, y + 3, 2, 2, c(o.ramp, o.step - 2)); } }); }

// ---- gear. Each: a shadow on the roof, the thing, its snow cap, and a run below it.
/* a box standing on a roof: x, y its lower left on the picture; w across, up its height, back its depth (as drawn) */
function curb(L, x, y, w, up, back, ramp, step, o = {}) { const d = L.day, sh = Math.round(up * 0.9); L.shadow([[x + w, y - up - back + 6], [x + w + sh, y - back + 4], [x + w + sh, y + 3], [x + 4, y + 3], [x + 4, y], [x + w, y]], -2);
  d.rect(x, y - up, w, up, c(ramp, step - 2)); d.rect(x, y - up - back, w, back, c(ramp, step)); d.rect(x, y - up - back, w, 1, c(ramp, step + 1)); d.rect(x, y - up, w, 1, c(ramp, step + 1)); d.rect(x + w - 1, y - up, 1, up, c(ramp, step - 3)); d.rect(x, y - 2, w, 2, c(ramp, step - 3));
  if (!o.small) lee(L, x, y, w, up);
  if (o.louvre) for (let j = y - up + 4; j < y - 3; j += 3) d.rect(x + 3, j, w - 6, 1, c(ramp, step - 4));
  if (o.snow !== false) cap(L, x, y - up - back, w, back, o.hot); }
/* snow lying on a flat top of w x back px; it stands two pixels proud at the front */
/* snow the wind left behind something on a roof: banked bright against its near side, a long pale tail down the slope below it */
function lee(L, x, y, w, h) { const s = L.snow; for (let k = 0; k < 3; k++) s.shadeRect(x - 4 * (k + 1), y - h + k * Math.round(h / 4), 4, h - k * Math.round(h / 4) + 2, 1); const p = L.grid ? L.grid.p : 9, x0 = L.grid ? L.grid.x0 + Math.ceil((x - L.grid.x0) / p) * p : x, n = Math.max(1, Math.floor((x + w - x0) / p)), R = rng('lee' + x + ',' + y); for (let k = 0; k < n; k++) { const t = 1 - Math.abs((k + 0.5) / n * 2 - 1); s.shadeRect(x0 + k * p, y + 3, p, Math.round(14 + 58 * t + R.r(0, 16)), -1); } }
function cap(L, x, y, w, back, hot) { const R = rng('cap' + x + ',' + y + ',' + w), s = L.snow; if (w < 4) return; if (hot) return;
  s.rect(x, y - 1, w, back + 1, c('snow', 4)); const e = wander(w, 1, 3, 3, R); for (let i = 0; i < w; i++) for (let j = 0; j < e[i]; j++) s.set(x + i, y + back + j, c('snow', j === e[i] - 1 ? 2 : 3)); if (w > 14 && back > 6) s.rect(x + 2, y, Math.round(w * 0.55), Math.round(back * 0.45), c('snow', 5)); }
function fanUnit(L, x, y, w, up, back, o = {}) { const d = L.day; curb(L, x, y, w, up, back, 'galv', 5, { louvre: true }); const n = Math.max(1, Math.round(w / 62)), r = Math.min(back * 0.62, w / n * 0.38); const s = L.snow;
  for (let k = 0; k < n; k++) { const cx = x + w * (k + 0.5) / n, cy = y - up - back / 2, ry = Math.min(back / 2 - 2, r * 0.68); d.ell(cx, cy, r, ry, c('galv', 1)); d.ell(cx, cy + 1, r - 2, ry - 2, c('ink', 3)); d.rect(cx - r + 3, cy, r * 2 - 6, 2, c('galv', 0)); d.rect(cx - 1, cy - ry + 3, 2, ry * 2 - 5, c('galv', 0)); d.ell(cx, cy + 0.5, 4, 3, c('galv', 4)); } if (o.pipe) { d.rect(x - 13, y - 7, 13, 3, c('rust', 3)); d.rect(x - 13, y - 4, 13, 1, c('rust', 1)); L.shadow([[x - 13, y - 3], [x, y - 3], [x, y], [x - 13, y]], -1); } stain(L, x + Math.round(w * 0.3), y + 2, 9, 20, 'fan' + x, true); }
/* a round stack with a rain cap */
function stack(L, x, y, r, up, o = {}) { const d = L.day, m = o.ramp || 'galv', s = o.step || 4; track(L, x - r, y + 3, r * 2, 70, 'st' + x); lee(L, x - r, y, r * 2, Math.min(up, 20)); const sx = Math.round(up * 0.55), sy = Math.round(up * 0.2); L.shadow([[x + 1, y - r], [x + 1 + sx, y - r + sy], [x + 1 + sx + r * 1.6, y - r + sy + 3], [x + 1 + sx + r, y + sy + 3], [x + 1 + sx - 2, y + sy + 2], [x, y + 2]], -2);
  d.ell(x, y - 1, r + 2, r * 0.6 + 1, c(m, s - 2)); d.rect(x - r, y - up, r, up, c(m, s)); d.rect(x, y - up, r, up, c(m, s - 2)); d.rect(x - r, y - up * 0.55, r * 2, 2, c('rust', 2)); if (!o.open) { d.ell(x, y - up - 1, r + 2, r * 0.6 + 1, c(m, s - 2)); d.ell(x, y - up - 3, r + 2, r * 0.6 + 1, c(m, s + 1)); if (!o.hot) { L.snow.ell(x, y - up - 4, r + 1, r * 0.6, c('snow', 5)); } } else d.ell(x, y - up, r, r * 0.6, c('ink', 1)); stain(L, x - 4, y + Math.round(r * 0.66), 8, o.run || 26, 'st' + x + y, o.iron !== false); }
function ridgeVent(L, x, y, w) { curb(L, x, y, w, 11, 15, 'galv', 5, { louvre: true, hot: false }); track(L, x + 4, y + 2, w - 8, 118, 'rv' + x); stain(L, x + 7, y, w - 14, 34, 'rv' + x, true); }
/* a roof window: flat panes between their own bars. Clean by day, for no stain crosses it; lit, three even tones, the low end the brightest */
function skylight(L, x, y, w, h, o = {}) { const d = L.day, n = Math.max(2, Math.round(h / 38)); d.rect(x, y, w, h, c('cream', 2)); if (o.lit) L.night.rect(x + 2, y + 2, w - 4, h - 4, c('warm', 2)); for (let k = 0; k < n; k++) { const a = Math.round(y + h * k / n), b = Math.round(y + h * (k + 1) / n), t = Math.min(2, Math.floor(k * 3 / n + (n < 3 ? 1 : 0))); if (o.lit) L.night.rect(x + 2, a + 1, w - 4, b - a - 2, c('warm', 2 + t)); }
  const bar = (X, Y, W, H, s) => { d.rect(X, Y, W, H, c('galv', s)); }; for (let k = 1; k < n; k++) bar(x, Math.round(y + h * k / n) - 1, w, 2, 3); for (let i = x + 13; i < x + w - 5; i += 13) bar(i, y, 1, h, 3); bar(x, y, w, 2, 6); bar(x, y + h - 2, w, 2, 2); bar(x, y, 2, h, 4); bar(x + w - 2, y, 2, h, 2); }
function hatch(L, x, y, w = 26) { curb(L, x, y, w, 5, 16, 'galv', 4); L.day.rect(x + w / 2 - 4, y - 16, 8, 2, c('galv', 1)); }
function pipe(L, x, y, up) { L.shadow([[x + 2, y - 2], [x + 2 + up * 0.7, y + up * 0.18], [x + up * 0.7, y + up * 0.18 + 2], [x, y + 1]], -2); L.day.rect(x - 3, y - 2, 8, 3, c('char', 3)); L.day.rect(x, y - up, 2, up, c('ink', 3)); L.day.rect(x - 1, y - up - 1, 4, 2, c('ink', 4)); }

// ---- walls
/* lapped boards or shingles: courses every q px, quiet, with weather toward the foot */
function boards(L, x, y, w, h, ramp, step, o = {}) { const R = rng(o.key || ramp + x + y), d = L.day, q = o.course || 6; d.rect(x, y, w, h, c(ramp, step));
  for (let k = 0; k < Math.max(1, w / 150); k++) { const n = R.i(1, 3), bw = R.i(26, 70), bx = x + R.i(0, Math.max(0, w - bw)), by = y + R.i(1, Math.max(1, Math.floor(h / q) - n - 1)) * q; for (let m = 0; m < n; m++) d.shadeRect(bx + (m % 2) * 13, by + m * q, Math.min(bw, x + w - bx - (m % 2) * 13), q, k % 3 === 2 ? 1 : -1); }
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
    const p = o.pitch || (L.grid && !o.flat ? L.grid.p : 14), on = c('snow', 4), lay = (x, y, w, h, t) => { for (let b = Math.round(y); b < y + h; b++) for (let a = Math.round(x); a < x + w; a++) if (s.get(a, b) === on) s.set(a, b, K.stepBy(on, t)); };
    if (o.flat) { for (let k = 0, x = x0 + 4; x < reg.x1 - 20; k++) { const w = R.i(60, 170), h = R.i(5, Math.max(6, Math.min(15, H * 0.12))); lay(x, reg.y0, w, h + 3, k % 2 ? -1 : 1); lay(x, reg.y1 - h, w, h, k % 2 ? 1 : -1); x += w; } if (H > 60) for (let k = 0; k < Math.max(1, W * H / 34000); k++) { const w = R.i(90, 210), y = reg.y0 + H * R.r(0.2, 0.75), x = x0 + R.r(0, Math.max(1, W - w)); lay(x, y, w, 4, k % 2 ? 1 : -1); lay(x + 14, y + 4, w * 0.7, 4, k % 2 ? 1 : -1); } }
    else for (let i = R.i(1, 4), k = 0; (i + 2) * p < W; k++) { const n = R.i(1, 2), h = H * R.r(0.35, 0.8), y = k % 3 ? reg.y1 - h : reg.y0; for (let q = 0; q < n; q++) lay(x0 + (o.first || 0) + (i + q) * p, y + (q ? h * 0.2 : 0), p, h * (q ? 0.7 : 1), k % 4 === 1 ? 1 : -1); i += n + R.i(3, 8); }
    if (o.pitch) for (let x = x0 + (o.first || 0); x < reg.x1; x += o.pitch) { let y = reg.y0; while (y < reg.y1) { const L1 = R.i(14, 50); if (R.ok(0.3)) s.shadeRect(x, y, 2, L1, -1); y += L1; } } }); }
/* snow and ice along an eave line: a lip, and icicles in uneven bunches */
function eaveSnow(L, x, y, w, o = {}) { const R = rng('eave' + x + y), s = L.snow, e = wander(w, 1, 4, 5, R); for (let i = 0; i < w; i++) for (let j = -2; j < e[i]; j++) s.set(x + i, y + j, c('snow', j === e[i] - 1 ? 2 : 4)); for (let i = R.i(6, 30); i < w - 6; i += R.ok(0.5) ? R.i(5, 9) : R.i(24, 70)) { const h = R.i(4, o.ice || 10); s.rect(x + i, y + e[i], 2, h, c('snow', 3)); s.rect(x + i, y + e[i], 1, h, c('snow', 5)); } }
function sill(L, x, y, w) { const R = rng('sill' + x), e = wander(w, 2, 4, 4, R); for (let i = 0; i < w; i++) for (let j = 0; j < e[i]; j++) L.snow.set(x + i, y - 1 - j + 1, c('snow', j ? 4 : 3)); }

/* snow lying on a slab or a step: no ruled side. in: the side (l, r or both) that was cleared, broken deepest */
function lying(L, x, y, w, h, cleared) { x = Math.round(x); w = Math.round(w); const R = rng('ly' + x + ',' + y), s = L.snow, deep = Math.min(15, Math.max(3, Math.round(w * 0.34))), out = Math.min(4, Math.max(1, Math.floor(w * 0.16))), side = (k) => wander(h, 0, cleared.includes(k) ? deep : out, 3, R), a = side('l'), b = side('r'), t = wander(w, 0, Math.min(4, Math.max(2, h * 0.14)), 4, R).map((q, i) => q + Math.round(1 + Math.sin(i / 7 + w))), f = wander(w, 0, Math.min(6, Math.max(2, h * 0.2)), 4, R).map((q, i) => q + Math.round(1 + Math.sin(i / 7 + w)));
  const on = (i, j) => i >= 0 && j >= 0 && i < w && j < h && i >= a[j] && i < w - b[j] && j >= t[i] && j < h - f[i]; for (let j = 0; j < h; j++) for (let i = 0; i < w; i++) if (on(i, j)) s.set(x + i, y + j, c('snow', !on(i, j + 1) || !on(i, j + 2) ? 2 : (cleared.includes('r') && !on(i + 2, j)) || (cleared.includes('l') && !on(i - 2, j)) ? 3 : 4)); }

/* a gooseneck over a board: arm, shade, and the lamp's point for the sidecar */
function gooseneck(L, x, y, out = 11, ramp = 'ink') { const d = L.day; d.rect(x, y - 5, 2, 7, c(ramp, 3)); d.rect(x, y - 6, 2, 1, c(ramp, 4)); d.rect(x - 3, y + 2, 8, 2, c(ramp, 3)); d.rect(x - 5, y + 4, 12, 3, c(ramp, 2)); d.rect(x - 5, y + 4, 4, 1, c(ramp, 4)); d.rect(x - 3, y + 7, 8, 1, c('cream', 4)); L.snow.rect(x - 4, y + 2, 9, 2, c('snow', 4)); L.keepLamp = (L.keepLamp || 0) + 1; return [x + 1, y + 8]; }

/* the wet square round a roof drain: the sheet it sits in, in two square steps */
function sump(L, x, y, w, h, ramp) { L.flush(() => { L.day.shadeRect(x - w / 2, y - h / 2, w, h, -1); L.day.rect(x - 8, y - 4, 16, 8, c(ramp, 1)); L.day.rect(x - 5, y - 2, 10, 4, c('ink', 3)); }); }

module.exports = { lying, sump, track, streaks,
  outline, within, seam, ribbed, membrane, shingle, stain, patch, rustRun, curb, cap, fanUnit, stack, ridgeVent, skylight, hatch, pipe, boards, blocks, sheet, gutter, downpipe, snowOn, eaveSnow, sill, gooseneck };

/* a slope that runs to the side, seen from the gable end. The finish is laid flat on a sheet of its own (its long way along the
   ridge) and carried over pixel by pixel, so every finish above serves here too.
   s: { ridge: x, eave: x, top: [y at the ridge, y at the eave], long: length along the ridge in px, dim: steps darker (the far-from-sun side) } */
function side(L, s, lay) { const w = Math.abs(s.eave - s.ridge), t = new K.Layers(s.long, w); lay(t, { x0: 0, y0: 0, x1: s.long, y1: w }); const dir = Math.sign(s.eave - s.ridge); for (let u = 0; u < w; u++) { const x = s.ridge + dir * u - (dir < 0 ? 1 : 0), y0 = Math.round(s.top[0] + (s.top[1] - s.top[0]) * u / w); for (let v = 0; v < s.long; v++) { const q = t.day.d[u * s.long + v]; if (q) L.day.set(x, y0 + v, s.dim ? K.stepBy(q, -s.dim) : q); const n = t.snow.d[u * s.long + v]; if (n) L.snow.set(x, y0 + v, s.dim ? K.stepBy(n, -s.dim) : n); } } }
module.exports.side = side;
