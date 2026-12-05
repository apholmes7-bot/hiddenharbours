'use strict';
/* draw.cjs: one variant to pixels and to its gameplay facts. Shared by the bake, the checks and the review sheets. */
const crypto = require('crypto');
const { DAY, NIGHT } = require('./plan.cjs');
const SE40 = Math.sin(40 * Math.PI / 180), r3 = (v) => Math.round(v * 1000) / 1000;
const sha = (a) => crypto.createHash('sha256').update(Buffer.from(a.buffer, a.byteOffset, a.byteLength)).digest('hex');
/* The night picture's colours: the light pass's own warm ramp, as the warm-glass rule names them (edge, mid, centre). A dim pane
   (a roof light, a back room) is the same bands one step darker. */
const GLASS = { edge: [0xc8, 0x8b, 0x3d], mid: [0xe6, 0xb3, 0x5a], centre: [0xf6, 0xd6, 0x8b], shade: [0x93, 0x60, 0x2b] };
const isGlass = (name) => /^(win|dim)(:|$)/.test(name || ''), isDim = (name) => /^dim(:|$)/.test(name || '');
/* a pixel that is lettering: a channel letter or a face that carries a word. The dot pass leaves these alone. */
function wordMask(fr) { const gb = fr.gb, m = fr.mdl, N = fr.W * fr.H, out = new Uint8Array(N), tagIs = m.TAGS.map(t => /^(sign\.letter|show\.sign)/.test(t || ''));
  for (let i = 0; i < N; i++) { if (!gb.a[i]) continue; const f = m.faces[gb.fid[i]]; if (tagIs[gb.tg[i]] || (f && f.tex && f.tex.isText)) out[i] = 1; } return out; }
/* Flat tones, held after the light pass has run. Two things leave dots on a picture and neither is a texture: the light pass's
   tone bands break up where a face's light sits on a band's threshold (stone copings, shadow edges), and a part thinner than a
   pixel rasterises as scattered pixels. So, until nothing changes:
     a. a solid pixel with no pixel of its own colour on any of its eight sides takes the commonest colour of the solid pixels on
        its four sides (with none, it is cleared);
     b. a fragment of one colour, FRAG pixels or fewer, or one pixel thick and HAIR or fewer long, that lies in a surface (the same
        material and the same part) takes the commonest colour of that surface round it. On a face with no texture, where any
        fragment is the light pass's and none is drawn, the limit is PLAIN. A fragment that is its own part (a knob,
        a hinge) has no such neighbour and stays.
   Lettering is left as drawn. Returns how many pixels changed. */
const FRAG = 5, HAIR = 8, PLAIN = 14, PASSES = 8;
function flatten(im, keep, fr, held) { const { w, h, rgba } = im, N = w * h, gb = fr ? fr.gb : null; let total = 0;
  const col = (i) => rgba[i * 4 + 3] ? (rgba[i * 4] << 16 | rgba[i * 4 + 1] << 8 | rgba[i * 4 + 2]) : -1, surf = (i) => gb.mi[i] * 65536 + gb.tg[i];
  const put = (i, c) => { const a = i * 4; if (c < 0) { rgba[a] = rgba[a + 1] = rgba[a + 2] = rgba[a + 3] = 0; } else { rgba[a] = c >> 16; rgba[a + 1] = (c >> 8) & 255; rgba[a + 2] = c & 255; } };
  const N4 = [[0, 1], [-1, 0], [1, 0], [0, -1]];
  for (let pass = 0; pass < PASSES; pass++) { const fix = [];
    for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const i = y * w + x, c = col(i); if (c < 0 || (keep && keep[i])) continue; let alone = true;
      for (let dy = -1; dy <= 1 && alone; dy++) for (let dx = -1; dx <= 1; dx++) { if (!dx && !dy) continue; const X = x + dx, Y = y + dy; if (X < 0 || Y < 0 || X >= w || Y >= h) continue; if (col(Y * w + X) === c) { alone = false; break; } }
      if (!alone) continue; const votes = new Map(); let best = -1, bn = 0;
      for (const [dx, dy] of N4) { const X = x + dx, Y = y + dy; if (X < 0 || Y < 0 || X >= w || Y >= h) continue; const q = col(Y * w + X); if (q < 0) continue; const n = (votes.get(q) || 0) + 1; votes.set(q, n); if (n > bn) { bn = n; best = q; } }
      fix.push([i, best]); }
    for (const [i, c] of fix) put(i, c);
    let merged = 0;
    if (gb) { const seen = new Uint8Array(N);
      for (let s0 = 0; s0 < N; s0++) { if (seen[s0]) continue; const c = col(s0); if (c < 0 || (keep && keep[s0]) || (held && held[s0])) { seen[s0] = 1; continue; }
        const comp = [s0], sf = surf(s0), face = fr.mdl.faces[gb.fid[s0]], lim = face && face.tex ? FRAG : PLAIN; seen[s0] = 1; let x0 = w, x1 = -1, y0 = h, y1 = -1, big = false;
        for (let q = 0; q < comp.length; q++) { const i = comp[q], x = i % w, y = (i / w) | 0; if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y;
          for (const [dx, dy] of N4) { const X = x + dx, Y = y + dy; if (X < 0 || Y < 0 || X >= w || Y >= h) continue; const j = Y * w + X; if (seen[j] || col(j) !== c || (keep && keep[j])) continue; seen[j] = 1; comp.push(j); }
          if (comp.length > PLAIN) big = true; }
        if (big) continue; const thin = Math.min(x1 - x0, y1 - y0) === 0; if (comp.length > (thin ? Math.max(HAIR, lim) : lim)) continue;
        const inComp = new Set(comp), votes = new Map(); let best = -1, bn = 0;
        for (const i of comp) { const x = i % w, y = (i / w) | 0; for (const [dx, dy] of N4) { const X = x + dx, Y = y + dy; if (X < 0 || Y < 0 || X >= w || Y >= h) continue; const j = Y * w + X; if (inComp.has(j)) continue; const q = col(j); if (q < 0 || surf(j) !== sf) continue; const n = (votes.get(q) || 0) + 1; votes.set(q, n); if (n > bn) { bn = n; best = q; } } }
        if (best < 0) continue; for (const i of comp) put(i, best); merged += comp.length; } }
    total += fix.length + merged; if (!fix.length && !merged) break; }
  return total; }
/* The night picture: warm window glass and nothing else. Every lit pane of the frame, in two or three flat steps by its distance
   from the pane's own edge (1 to 2 px thick: mid; 3 to 4: mid and centre; 5 and up: edge, mid, centre). No lamp, no sign light,
   no pool on the ground: the game lights each lamp from the sidecar's list. The same size and pivot as the day picture. */
function glassOverlay(fr) { const gb = fr.gb, EM = fr.mdl.EM, W = fr.W, H = fr.H, N = W * H, on = new Uint8Array(N), dim = new Uint8Array(N), dist = new Uint16Array(N), out = new Uint8ClampedArray(N * 4);
  for (let i = 0; i < N; i++) if (gb.a[i] && gb.em[i] && isGlass(EM[gb.em[i]])) { on[i] = 1; dim[i] = isDim(EM[gb.em[i]]) ? 1 : 0; }
  const at = (x, y) => x >= 0 && y >= 0 && x < W && y < H && on[y * W + x];
  let ring = []; for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) { const i = y * W + x; if (on[i] && !(at(x - 1, y) && at(x + 1, y) && at(x, y - 1) && at(x, y + 1))) { dist[i] = 1; ring.push(i); } }
  for (let d = 2; ring.length; d++) { const next = []; for (const i of ring) { const x = i % W, y = (i / W) | 0; for (const [dx, dy] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) { const X = x + dx, Y = y + dy; if (!at(X, Y)) continue; const j = Y * W + X; if (!dist[j]) { dist[j] = d; next.push(j); } } } ring = next; }
  const comp = new Int32Array(N).fill(-1), deep = []; let panes = 0;
  for (let s = 0; s < N; s++) { if (!on[s] || comp[s] >= 0) continue; const id = panes++, stack = [s]; let mx = 0; comp[s] = id;
    while (stack.length) { const i = stack.pop(), x = i % W, y = (i / W) | 0; if (dist[i] > mx) mx = dist[i]; for (const [dx, dy] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) { const X = x + dx, Y = y + dy; if (!at(X, Y)) continue; const j = Y * W + X; if (comp[j] < 0) { comp[j] = id; stack.push(j); } } } deep.push(mx); }
  const steps = [GLASS.shade, GLASS.edge, GLASS.mid, GLASS.centre];
  for (let i = 0; i < N; i++) { if (!on[i]) continue; const D = deep[comp[i]], d = dist[i]; let k;
    if (D <= 1) k = 2; else if (D === 2) k = d === 1 ? 2 : 3; else { const e = Math.max(1, Math.floor(D / 6)), m = Math.max(1, Math.floor(D / 3)); k = d <= e ? 1 : d <= e + m ? 2 : 3; }
    const c = steps[k - dim[i]], a = i * 4; out[a] = c[0]; out[a + 1] = c[1]; out[a + 2] = c[2]; out[a + 3] = 255; }
  return { rgba: out, panes }; }
/* o.opts: another option set; o.raw: the picture as the rig draws it, before the dot pass; o.night: the warm-glass picture */
function render(ctx, v, o) { o = o || {}; const sky = ctx.WeatherSky.at(DAY), opts = Object.assign({ sky }, o.opts || v.opts);
  if (v.route !== 'stores') throw new Error(v.name + ': this bake draws only the stores builder’s kinds');
  const R = ctx.NmcStores.render(v.kind, v.dir, opts), im = { w: R.w, h: R.h, px: R.px, py: R.py, rgba: R.rgba };
  if (o.night) { const g = glassOverlay(R.fr); im.rgba = g.rgba; im.panes = g.panes; return im; }
  if (o.raw) { im.dots = 0; return im; } const keep = wordMask(R.fr); im.dots = flatten(im, keep, R.fr); im.trim = oneTone(im, keep, R.fr);
  /* the two passes feed each other (a face made one tone can leave a dot beside it), so they run until both hold; once a face is one tone the fragment rule leaves it alone */
  for (let k = 0; k < 6 && (dots(im, keep) || trimTones(im, keep, R.fr) > 1); k++) { oneTone(im, keep, R.fr); im.dots += flatten(im, keep, R.fr, trimMask(im, keep, R.fr)); }
  im.dotsLeft = dots(im, keep); im.trimTones = trimTones(im, keep, R.fr); return im; }
/* Trim holds one tone per face (ruled 12-05, round 2). A coping, a sill, an awning and the plain stone and painted bands of a front
   (courses, lintels, cornice caps, fascias, canopies, plinths, sign panels, blank boards) have no texture, so every second tone on one of their faces is the light pass's
   mottling. Each such face takes the tone most of it already has. Returns { faces, pixels } changed. */
const TRIM = /(coping|sill|lintel|course|plaque|cornice\.cap|shop\.cornice|shop\.fascia|^awning$|valance|show\.band|show\.canopy|show\.panel|dock\.canopy|pierCap|show\.barge|wall\.plinth|^words\.)/;
/* the pixels of trim faces: solid, not lettering, not lit glass, and touching another pixel of their own face (a pixel cut off
   from its face is a dot, and the dot rule has it) */
function trimMask(im, keep, fr) { const gb = fr.gb, m = fr.mdl, w = im.w, h = im.h, N = w * h, rgba = im.rgba, isTrim = m.TAGS.map(t => TRIM.test(t || '')), out = new Uint8Array(N);
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const i = y * w + x; if (!gb.a[i] || !rgba[i * 4 + 3] || (keep && keep[i]) || !isTrim[gb.tg[i]] || gb.em[i]) continue; const f = m.faces[gb.fid[i]]; if (!f || (f.tex && !f.tex.plain)) continue;
    let joined = false; for (let dy = -1; dy <= 1 && !joined; dy++) for (let dx = -1; dx <= 1; dx++) { if (!dx && !dy) continue; const X = x + dx, Y = y + dy; if (X < 0 || Y < 0 || X >= w || Y >= h) continue; const j = Y * w + X; if (gb.a[j] && gb.fid[j] === gb.fid[i]) { joined = true; break; } }
    if (joined) out[i] = 1; } return out; }
function oneTone(im, keep, fr) { const gb = fr.gb, N = im.w * im.h, rgba = im.rgba, T = trimMask(im, keep, fr), by = new Map();
  for (let i = 0; i < N; i++) { if (!T[i]) continue;
    let q = by.get(gb.fid[i]); if (!q) by.set(gb.fid[i], q = { px: [], n: new Map() }); const c = rgba[i * 4] << 16 | rgba[i * 4 + 1] << 8 | rgba[i * 4 + 2]; q.px.push(i); q.n.set(c, (q.n.get(c) || 0) + 1); }
  let faces = 0, pixels = 0;
  for (const q of by.values()) { if (q.n.size < 2) continue; let best = 0, bn = 0; for (const [c, n] of q.n) if (n > bn) { bn = n; best = c; } faces++;
    for (const i of q.px) { const a = i * 4, c = rgba[a] << 16 | rgba[a + 1] << 8 | rgba[a + 2]; if (c === best) continue; rgba[a] = best >> 16; rgba[a + 1] = (best >> 8) & 255; rgba[a + 2] = best & 255; pixels++; } }
  return { faces, pixels }; }
/* how many tones each trim face carries at most, for the check: 1 when the rule holds */
function trimTones(im, keep, fr) { const gb = fr.gb, N = im.w * im.h, rgba = im.rgba, T = trimMask(im, keep, fr), by = new Map(); let worst = 0;
  for (let i = 0; i < N; i++) { if (!T[i]) continue;
    let q = by.get(gb.fid[i]); if (!q) by.set(gb.fid[i], q = new Set()); q.add(rgba[i * 4] << 16 | rgba[i * 4 + 1] << 8 | rgba[i * 4 + 2]); if (q.size > worst) worst = q.size; }
  return worst; }
/* how many solid pixels, lettering aside, have no pixel of their own colour on any of their eight sides */
function dots(im, keep) { const { w, h, rgba } = im, col = (i) => rgba[i * 4 + 3] ? (rgba[i * 4] << 16 | rgba[i * 4 + 1] << 8 | rgba[i * 4 + 2]) : -1; let n = 0;
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const i = y * w + x, c = col(i); if (c < 0 || (keep && keep[i])) continue; let alone = true;
    for (let dy = -1; dy <= 1 && alone; dy++) for (let dx = -1; dx <= 1; dx++) { if (!dx && !dy) continue; const X = x + dx, Y = y + dy; if (X < 0 || Y < 0 || X >= w || Y >= h) continue; if (col(Y * w + X) === c) { alone = false; break; } }
    if (alone) n++; } return n; }
/* plan metres (e east, n north at the model's own dir 4) to the world offset of the piece as its row faces it */
function turn(dir) { const f = (dir - 4) * Math.PI / 4, c = Math.cos(f), s = Math.sin(f); return (e, n) => [r3(e * c - n * s), r3(e * s + n * c)]; }
const rect = (e0, e1, n0, n1) => [[e0, n0], [e1, n0], [e1, n1], [e0, n1]];
/* the footprint boxes a piece blocks, in plan metres, from the model's own dims (not walk-tested: see the README) */
function blocks(v, C) { const d = C.dims || {}, o = v.opts, w = d.w || 1, dd = d.d || 1, p = v.piece;
  if (p === 'msBlock') return [rect(-w / 2, w / 2, 0, dd)];
  if (p === 'grocery' || p === 'lumber') { const b = [rect(-w / 2, w / 2, -dd / 2, dd / 2)]; if (d.wing) b.push(rect(d.wing.e0, d.wing.e1, d.wing.n0, d.wing.n1)); return b; }
  if (p === 'lumberShed') { const lane = d.lane || 7; return [rect(-w / 2, -lane / 2, -dd / 2, dd / 2), rect(lane / 2, w / 2, -dd / 2, dd / 2)]; }
  if (p === 'fence' || p === 'picketFence') { const L = o.len || w, g = o.gate ? (p === 'fence' ? o.gate : [o.gate[0] - L / 2, o.gate[1] - L / 2]) : null;
    return g ? [rect(-L / 2, g[0], -0.1, 0.1), rect(g[1], L / 2, -0.1, 0.1)] : [rect(-L / 2, L / 2, -0.1, 0.1)]; }
  if (p === 'msPatio') return [rect(-w / 2, w / 2, -dd / 2, -dd / 2 + 0.1), rect(-w / 2, -w / 2 + 0.1, -dd / 2, dd / 2), rect(w / 2 - 0.1, w / 2, -dd / 2, dd / 2)];
  if (p === 'msCar') { const L = o.body === 'suv' ? 4.6 : o.body === 'sedan' ? 4.75 : 4.15; return [rect(-0.95, 0.95, -L / 2, L / 2)]; }
  if (p === 'msBandstand' || p === 'msFountain') { const r = (o.r || (p === 'msFountain' ? 1.8 : 2.7)) + 0.2; return [rect(-r, r, -r, r)]; }
  if (p === 'msProp' && o.k === 'grate') return [];
  return [rect(-w / 2, w / 2, -dd / 2, dd / 2)]; }
/* the model behind a stores-route variant: its dims, stations, lamps and emitters */
function model(ctx, v) { const NS = ctx.NmcStores, C = { s: NS.resolve(v.kind, v.opts), out: [], lamps: [], st: [], dir: v.dir, floor: 0, indoor: null, win: 0 }; NS.B[v.kind](C); return C; }
function facts(ctx, v, im) { const T = turn(v.dir), S = 32;
  const toPx = (x, y, z) => [Math.round(im.px + x * S), Math.round(im.py - (y * SE40 + (z || 0) * Math.cos(40 * Math.PI / 180)) * S)];
  const C = model(ctx, v), polys = blocks(v, C).map(q => q.map(([e, n]) => T(e, n))), ys = polys.flat().map(p => p[1]), south = ys.length ? Math.min(...ys) : 0, h = (C.dims && C.dims.h) || 0;
  const ems = new Set(C.out.map(f => f.em).filter(Boolean)), wins = [...ems].filter(e => /^(win|dim)(:|$)/.test(e)).length;
  return { from: 'the model’s dims, turned to the row’s facing', height: r3(h), walk: !polys.length ? 'walkable' : h > 0.5 ? 'solid' : 'low',
    colliders: polys.map(pts => ({ type: 'polygon', blocks: 'walk', pts })),
    sort: { southEdgeMetres: r3(south), pivotToSouthEdgePx: Math.round(-south * SE40 * S), note: 'the piece sorts on its south edge: SortY = the row’s y + southEdgeMetres' },
    stations: C.st.map(q => { const a = T(q.at[0], q.at[1]), s = q.stand ? T(q.stand[0], q.stand[1]) : null; return { id: q.id, verb: q.verb, at: a, stand: s, atPx: toPx(a[0], a[1], q.at[2] || 0) }; }),
    lights: C.lamps.map(l => { const a = T(-l.p[0], -l.p[1]); return { at: a, z: r3(l.p[2]), colour: l.c, strength: l.I, radiusMetres: l.r, atPx: toPx(a[0], a[1], l.p[2]) }; }),
    windows: wins, emitters: [...new Set([...ems].map(e => e.split(':')[0]))].sort(), lit: C.lamps.length > 0 || ems.size > 0,
    words: [...new Set(C.out.map(f => f.tag).filter(t => t && t.startsWith('words.')))].map(t => ({ id: t.slice(6), board: 'blank: no ruled wording' })) }; }
/* true where an opaque pixel touches a clear one or the picture's edge */
function edgePixels(im, each) { const { w, h, rgba } = im; for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const i = (y * w + x) * 4; if (rgba[i + 3] === 0) continue;
  if (x === 0 || y === 0 || x === w - 1 || y === h - 1 || !rgba[i - 1] || !rgba[i + 7] || !rgba[i - w * 4 + 3] || !rgba[i + w * 4 + 3]) each(rgba[i], rgba[i + 1], rgba[i + 2], x, y); } }
function ink(im) { let x0 = im.w, x1 = -1, y0 = im.h, y1 = -1, n = 0, part = 0; for (let y = 0; y < im.h; y++) for (let x = 0; x < im.w; x++) { const a = im.rgba[(y * im.w + x) * 4 + 3]; if (!a) continue; n++; if (a !== 255) part++; if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
  return { n, part, x0, x1, y0, y1 }; }
module.exports = { render, facts, model, turn, sha, edgePixels, ink, dots, oneTone, trimTones, flatten, wordMask, glassOverlay, GLASS, SE40, r3 };
