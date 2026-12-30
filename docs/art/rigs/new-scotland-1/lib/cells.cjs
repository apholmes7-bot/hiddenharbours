'use strict';
/* What every scene piece is turned into, and the passes they share.
   A cell: { name, w, h, px, py, front, day, dusk, glow|null, shadow|null, lamps, rig, version, metres, storeys }.
   (px, py) the ground pivot; front the row of the front wall's foot; day and dusk are the colour pictures at the scene's two hours
   with no lamp light in either; glow is what is lit by itself (window glass, the clock, a lit sign); shadow a mask on the ground;
   lamps the pixels of the mounted fittings, for the game's own lights. */
const fs = require('fs'), path = require('path');
const RIGS = path.resolve(__dirname, '../..');
const D = require(path.join(RIGS, 'nmc-main-street-plaza-kit/lib/draw.cjs')), { png } = require(path.join(RIGS, 'nmc-main-street-plaza-kit/lib/host.cjs'));
const DAY = { time: 14, cloud: .1, wind: .3 }, DUSK = { time: 20.75, cloud: .18, wind: .3 };
/* one tone to a face and course, on the parts named by `re` (all parts when there is none): the mode of what the light pass gave it */
function steady(fr, rgba, re) { const gb = fr.gb, N = fr.W * fr.H, ok = fr.mdl.TAGS.map(t => !re || re.test(t || '')), by = new Map(), at = (i) => gb.fid[i] * 16 + gb.sb[i] + 8;
  for (let i = 0; i < N; i++) { if (!gb.a[i] || !ok[gb.tg[i]]) continue; let q = by.get(at(i)); if (!q) by.set(at(i), q = new Map()); const a = i * 4, c = rgba[a] << 16 | rgba[a + 1] << 8 | rgba[a + 2]; q.set(c, (q.get(c) || 0) + 1); }
  const best = new Map(); for (const [k, q] of by) { let b = 0, n = -1; for (const [c, x] of q) if (x > n) { n = x; b = c; } best.set(k, b); }
  for (let i = 0; i < N; i++) if (gb.a[i] && ok[gb.tg[i]]) { const c = best.get(at(i)), a = i * 4; rgba[a] = c >> 16; rgba[a + 1] = c >> 8 & 255; rgba[a + 2] = c & 255; } }
/* the shadow it throws at the day hour, on the ground plane it stands on, cut to its ink */
function shadowOf(L, fr, sky, z, ax, ay) { const pad = 460, f2 = { W: fr.W + 2 * pad, H: fr.H + 2 * pad, mdl: fr.mdl, C: Object.assign({}, fr.C, { ox: fr.C.ox + pad, oy: fr.C.oy + pad }) }, s = L.castShadow(f2, sky, { z: z || 0 });
  let x0 = 1e9, x1 = -1, y0 = 1e9, y1 = -1; for (let y = 0; y < f2.H; y++) for (let x = 0; x < f2.W; x++) if (s.lv[y * f2.W + x] >= 2) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
  if (x1 < 0) return null; const w = x1 - x0 + 1, h = y1 - y0 + 1, mask = new Uint8Array(w * h); for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) mask[y * w + x] = s.lv[(y + y0) * f2.W + x + x0] >= 2 ? 255 : 0;
  return { w, h, px: Math.round(ax + pad - x0), py: Math.round(ay + pad - y0), mask }; }
/* what glows. Window glass by the warm-glass rule (draw.cjs glassOverlay). A window is one emitter; `state(name, i)` says how it is
   tonight: 'on', 'dim' (one step down) or 'off'. The clock and lit letters keep their own colour, the clock the palest of all. */
const CLOCK = [255, 246, 224], LETTER = [230, 179, 90], G = D.GLASS;
function glowOf(fr, state) { const gb = fr.gb, EM = fr.mdl.EM, N = fr.W * fr.H, keep = Uint16Array.from(gb.em), dim = new Uint8Array(N);
  for (let i = 0; i < N; i++) { const nm = EM[gb.em[i]] || ''; if (!gb.a[i] || !gb.em[i]) continue; if (!/^(win|dim)(:|$)/.test(nm)) { gb.em[i] = 0; continue; } const s = state ? state(nm, i) : 'on'; if (s === 'off') gb.em[i] = 0; else if (s === 'dim') dim[i] = 1; }
  const g = D.glassOverlay(fr).rgba; for (let i = 0; i < N; i++) gb.em[i] = keep[i]; let any = 0;
  for (let i = 0; i < N; i++) { const a = i * 4, nm = gb.a[i] && gb.em[i] ? EM[gb.em[i]] || '' : ''; if (g[a + 3]) { any++; if (dim[i]) { const r = g[a], c = r === G.centre[0] ? G.mid : r === G.mid[0] ? G.edge : G.shade; g[a] = c[0]; g[a + 1] = c[1]; g[a + 2] = c[2]; } }
    const c = nm === 'glow:clock' ? CLOCK : /^glow:cream/.test(nm) && /letter/.test(fr.mdl.TAGS[gb.tg[i]] || '') ? LETTER : nm === 'lampLens' ? [198, 180, 142] : nm === 'glow:bulb' ? [246, 214, 139] : null; if (c) { any++; g[a] = c[0]; g[a + 1] = c[1]; g[a + 2] = c[2]; g[a + 3] = 255; } }
  return any ? g : null; }
function trim(c) { const { w, h } = c; let x0 = w, x1 = -1, y0 = h, y1 = -1; for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) if (c.day[(y * w + x) * 4 + 3]) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
  const W = x1 - x0 + 1, H = y1 - y0 + 1, cut = (b) => { if (!b) return null; const o = new Uint8ClampedArray(W * H * 4); for (let y = 0; y < H; y++) o.set(b.subarray(((y + y0) * w + x0) * 4, ((y + y0) * w + x0 + W) * 4), y * W * 4); return o; };
  return Object.assign(c, { w: W, h: H, px: c.px - x0, py: c.py - y0, front: (c.front == null ? c.py : c.front) - y0, day: cut(c.day), dusk: cut(c.dusk), glow: cut(c.glow), winter: cut(c.winter), lamps: (c.lamps || []).map(l => ({ ...l, x: l.x - x0, y: l.y - y0 })) }); }
function write(out, c) { const f = path.join(out, c.name), at = (n, b) => fs.writeFileSync(f + n + '.png', png(c.w, c.h, b)); at('', c.day); at('-dusk', c.dusk); if (c.glow) at('-glow', c.glow); let sh = null;
  if (c.shadow) { const s = c.shadow, a = new Uint8ClampedArray(s.w * s.h * 4); for (let i = 0; i < s.mask.length; i++) if (s.mask[i]) a[i * 4 + 3] = s.mask[i]; fs.writeFileSync(f + '-shadow.png', png(s.w, s.h, a)); sh = { w: s.w, h: s.h, px: s.px, py: s.py }; }
  if (c.below) { const a = new Uint8ClampedArray(c.w * c.h * 4); for (let i = 0; i < c.below.length; i++) if (c.below[i]) a[i * 4 + 3] = 255; at('-below', a); }
  fs.writeFileSync(f + '.json', JSON.stringify(Object.assign({}, c, { day: undefined, dusk: undefined, winter: undefined, glow: !!c.glow, below: !!c.below, shadow: sh }), null, 1)); }
module.exports = { RIGS, D, png, DAY, DUSK, steady, shadowOf, glowOf, trim, write };
