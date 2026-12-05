'use strict';
/* warmGlass.cjs: THE WARM-GLASS RULE for every lit window pane in a night picture. Node 18+, built-ins only.
   The rule is written out in README.md ("The warm-glass rule"); this file is its only implementation. Other bakes call it
   in one line:

     const WG = require('<rigs>/nmc-warm-glass/warmGlass.cjs');
     const glow = WG.glowOf('NmcFishPlant_exterior', nightRender);      // a light pass render: { w, h, rgba, frame | fr }
     const glow = WG.fromPictures('grocery_8f3fde', day, night);         // two pictures { w, h, rgba } of one size
     const glow = WG.fromMask('SetPiece_shed', w, h, mask, keys);        // a pane mask you already have

   Each returns { w, h, rgba, labels, panes, windows, unframed, lamps, strings }: the _glow overlay (warm window glass ONLY,
   alpha 0 or 255, the size of the picture it was given), the panes and windows it painted, and the lamps and string lights
   it found and did NOT paint (a night picture carries glass and nothing else; the game lights each from its record). Nothing here reads a clock or
   Math.random: the same input always gives the same bytes. */

// ---- the ramp: four tones of the light pass's own WARM ramp (coastalPass.js, CoastalPass.light.WARM[1] to [4]), so a pane sits in
// the same warm light as the lamps the game lights. Every pixel this module writes is one of these four hexes: glass only.
const RAMP = {
  shade: '#93602b',   // WARM[1]: a curtain or blind; the edge step of a dim pane (a roof light)
  edge: '#c88b3d',    // WARM[2]: a lit pane's edge step, against its frame
  mid: '#e6b35a',     // WARM[3]: a lit pane's middle step
  centre: '#f6d68b',  // WARM[4]: a lit pane's warm centre
};
const HEXES = [RAMP.shade, RAMP.edge, RAMP.mid, RAMP.centre];
const WARM_FROM = 1;         // RAMP is CoastalPass.light.WARM.slice(WARM_FROM, WARM_FROM + 4)
const rgb = (hex) => [parseInt(hex.slice(1, 3), 16), parseInt(hex.slice(3, 5), 16), parseInt(hex.slice(5, 7), 16)];
const RGB = Object.fromEntries(Object.entries(RAMP).map(([k, v]) => [k, rgb(v)]));
// the three steps of a pane, outermost first: a lit window, and a dim pane (a roof light, which passes the work lights at half)
const STEPS = { 1: ['edge', 'mid', 'centre'], 2: ['shade', 'edge', 'mid'] };
// treatments: h % 16 -> 0..4 curtain, 5..8 blind, 9..15 plain (5/16, 4/16, 7/16)
const TREAT = { curtainBelow: 5, blindBelow: 9, of: 16 };
const BLIND_DEPTH = [1 / 4, 1 / 3, 3 / 5];
const GAP = 2;               // panes whose boxes are at most 2 px apart (a glazing bar) are one window
const MIN_CURTAIN = [4, 5];  // a window at least 4 px wide and 5 px tall can carry a curtain
const MIN_BLIND = [3, 4];    // ... at least 3 wide and 4 tall a blind
const PARTED_W = 16;         // a curtain on a window at least 16 px wide may be parted (both sides)
const PARTED_K = 0.6;        // ... each half of a parted pair is 0.6 of a single drape's width
const UNFRAMED = 0.1;        // a pane more than 1 in 10 of whose surrounding pixels are transparent has no frame: left unlit
const DRAPE_H = 12;          // a window at least 12 px tall and taller than wide hangs a drape gathered at a tie-back; others a straight band
const SPECK_MIN = 3;         // in a pane of at least 3 px, no pixel stands alone in its tone (a pane of 1-2 px is one tone anyway)
const LAMP_TOUCH = 0.01;     // lamp records: emitter faces whose boxes touch (within 1 cm) are one lamp
// string lights: at least STRING_MIN lamps of one emitter and one size, none over STRING_BULB m on a side, evenly spaced at
// most STRING_GAP m apart along one straight line in plan (each within STRING_TOL of the spacing of its place), are one string
const STRING_MIN = 3, STRING_BULB = 0.12, STRING_GAP = 2, STRING_TOL = 0.1;
// a fire (a stove seen through a window) is neither glass nor a lamp: it is not painted and not recorded
const isFire = (f, name) => !!f.fire || /^fire(:|$)/.test(name || '');
// lamp kinds and the colour of the light each casts (hex): data for the game, which casts the light; the art never paints it.
// Mixed as a real town is: sodium on the old waterfront, metal halide where work goes on at night, LED only on something new.
const LAMP_KINDS = {
  sodium: '#ff9a3c',        // high-pressure sodium: orange (older street lamps, wharf and yard floods)
  metal_halide: '#e4ecff',  // metal halide: bright blue-white (the plant, the shipyard, the dealer lot, sports and work floods)
  led: '#eef3ff',           // LED: clean cool white (newer fittings only: the marina, the resort, the fuel stop canopy)
  fluorescent: '#e3f7e6',   // fluorescent: green-white (canopies, work sheds, shop interiors seen through glass)
  incandescent: '#ffbd6e',  // incandescent: warm (porches, cottages, old shops)
  neon: '#ff4a7a',          // neon: its own colour (this is only the fallback when a kit names none)
  marker: '#ffffff',        // navigation and marker lights: red, green or white (by the lens; amber for a road clearance lamp)
};
const MARKER = { red: '#ff3a2a', green: '#2ee05a', white: '#ffffff', amber: '#ffb02a' };
const STRING_COLOURS = ['#ffd08a'];   // a string's bulbs, repeating along it: all warm white unless a bake passes o.stringColours
// the building's era narrows the kinds (round 7): rustic and old buildings keep old light (a warm lamp, or sodium on a pole);
// mid (a 1950s to 1970s diner, tavern or fish plant) sodium or fluorescent, warm lamps, one modest neon word; contemporary any
const ERAS = ['rustic', 'mid', 'contemporary'];
const ERA_KINDS = { rustic: ['incandescent', 'sodium', 'marker'], mid: ['sodium', 'fluorescent', 'incandescent', 'neon', 'marker'],
  contemporary: Object.keys(LAMP_KINDS) };
/* a lamp's kind from what its fitting is (the kit's face tag and emitter name, and its lens material), where it is (lights:
   'work' for a site where work goes on at night, 'new' for a new build) and the building's era ('rustic' | 'mid' |
   'contemporary'). Returns { kind, colour, kindFrom, guessed? }: kindFrom says which rule chose it; guessed is set when no
   rule could tell. It never returns a kind the era refuses (ERA_KINDS): no metal halide or LED for rustic or mid, no neon
   or fluorescent for rustic, sodium on a rustic building only on a pole. With no era it keeps the lights-only rules. */
function lampKind(L, lights, era) {
  const t = String(L.fitting || '').toLowerCase(), m = String(L.material || '').toLowerCase(), e = String(L.emitter || '').toLowerCase(), sfx = e.split(':')[1] || '';
  const at = (kind, why, colour) => ({ kind, colour: colour || LAMP_KINDS[kind], kindFrom: why + (era ? ', ' + era : '') + ' (' + (L.fitting || e || 'no tag') + ')' });
  const onPole = /pole|mast|street/.test(t + ' ' + sfx), work = lights === 'work', fresh = lights === 'new';
  // what the fitting is
  const cls = /neon/.test(t + ' ' + m) ? 'neon' : /clearance|marker|nav\b|nav\.|beacon|anchor/.test(t) ? 'marker' : /fluor|tube|canopy/.test(t) ? 'tube'
    : /bulb|string|festoon/.test(t) ? 'bulb' : /flood|intake|outbound|gable|dock|yard|pack|bay|mast|street|pole/.test(t + ' ' + sfx) ? 'flood'
    : (sfx && sfx !== 'door' && sfx !== 'porch') ? 'pack' : /door|porch|entry|public|staff|service/.test(t + ' ' + sfx) ? 'door' : /sign|name|board/.test(t) ? 'sign' : 'unknown';
  const WHY = { neon: 'a neon fitting', marker: 'a marker light', tube: 'a canopy or tube light', bulb: 'a string-light bulb', flood: 'a flood', pack: 'a wall pack', door: 'a door or porch lamp', sign: 'a lamp over a painted sign', unknown: 'a lamp the kit does not name' };
  let r;
  if (cls === 'marker') { const c = Object.keys(MARKER).find(k => t.includes(k) || m.includes(k)) || 'white'; r = at('marker', 'a marker light, ' + c + ' lens', MARKER[c]); }
  else if (cls === 'neon' && era !== 'rustic') r = at('neon', WHY.neon, L.neonColour);
  else if (cls === 'bulb') r = at('incandescent', WHY.bulb);
  else if (era === 'rustic') r = (cls === 'flood' || cls === 'pack') && onPole ? at('sodium', WHY[cls] + ' on a pole') : at('incandescent', cls === 'neon' ? 'a neon fitting, given a warm lamp instead' : WHY[cls] + ': a warm lamp');
  else if (era === 'mid') r = cls === 'flood' || cls === 'pack' ? at('sodium', WHY[cls]) : cls === 'tube' || (cls === 'door' && work) ? at('fluorescent', WHY[cls] + (cls === 'door' ? ' on a work building' : '')) : at('incandescent', WHY[cls]);
  else if (era === 'contemporary') r = cls === 'flood' || cls === 'pack' ? at(fresh ? 'led' : 'metal_halide', WHY[cls]) : cls === 'tube' ? at(fresh ? 'led' : 'fluorescent', WHY.tube) : at('led', WHY[cls]);
  else { // no era: the lights-only rules of round 6
    const placed = (why) => fresh ? at('led', why + ' on something new') : work ? at('metal_halide', why + ' where work goes on at night') : null;
    r = cls === 'neon' ? at('neon', WHY.neon, L.neonColour) : cls === 'tube' ? placed(WHY.tube) || at('fluorescent', WHY.tube) : cls === 'flood' ? placed(WHY.flood) || at('sodium', 'a flood on the old waterfront')
      : cls === 'pack' ? placed(WHY.pack) || at('sodium', 'a wall pack on the old waterfront') : placed(WHY[cls]) || at('incandescent', WHY[cls]); }
  // the era's refusal, as a last guard: never a kind the era does not allow
  if (era && ERA_KINDS[era] && !ERA_KINDS[era].includes(r.kind)) { const was = r.kind; r = at(era === 'rustic' ? 'incandescent' : was === 'led' ? 'fluorescent' : 'sodium', WHY[cls] + ' (' + was + ' refused for ' + era + ')'); }
  if (era === 'rustic' && r.kind === 'sodium' && !onPole) r = at('incandescent', WHY[cls] + ': sodium only on a pole');
  return cls === 'unknown' ? Object.assign(r, { guessed: true }) : r;
}

// FNV-1a, 32 bit: the deterministic choice per window
function fnv(s) { let x = 0x811c9dc5; for (let i = 0; i < s.length; i++) { x ^= s.charCodeAt(i); x = Math.imul(x, 0x01000193) >>> 0; } return x >>> 0; }

/* step bands of a pane from its depth D (the largest 4-neighbour distance of any pane pixel to the nearest non-pane pixel;
   an edge pixel has d = 1). Returns the step index 0 edge, 1 middle, 2 centre for a pixel at distance d. */
function bandOf(d, D) {
  if (D <= 1) return 1;                    // a pane 1-2 px thick: one flat step, the middle tone
  if (D === 2) return d <= 1 ? 1 : 2;      // 3-4 px thick: two steps, middle edge and warm centre
  const e = Math.max(1, Math.floor(D / 6)), m = Math.max(1, Math.floor(D / 3));
  return d <= e ? 0 : d <= e + m ? 1 : 2;  // 5 px and thicker: three steps, edge, middle, centre
}
/* the band widths for a pane of thickness t px (its thinnest direction), for the README table */
function bandsFor(t) { const D = Math.ceil(t / 2); if (D <= 1) return { steps: 1, edge: 0, mid: t, centre: 0 };
  if (D === 2) return { steps: 2, edge: 0, mid: 1, centre: t - 2 };
  const e = Math.max(1, Math.floor(D / 6)), m = Math.max(1, Math.floor(D / 3)); return { steps: 3, edge: e, mid: m, centre: Math.max(0, t - 2 * (e + m)) }; }

/* the core. mask: Uint8Array w*h, 0 not glass, 1 lit window glass, 2 dim glass (a roof light). o.keys: optional Int32Array
   w*h, a stable identity per glass pixel (the light pass's face id), so one window chooses the same curtain from every
   facing. o.rgba: optional, the picture itself (its alpha finds unframed panes). Nothing but the panes is ever painted. Returns { w, h, rgba, labels, panes, windows, unframed } (labels: each pixel's pane index, -1 elsewhere). */
function paint(id, w, h, mask, o) {
  o = o || {}; const N = w * h, lab = new Int32Array(N).fill(-1); let panes = []; const out = new Uint8Array(N * 4), tone = new Int8Array(N).fill(-1);
  // 1. panes: 4-connected runs of one glass level, labelled in raster order
  const stack = new Int32Array(N);
  for (let s = 0; s < N; s++) { if (!mask[s] || lab[s] >= 0) continue; const lv = mask[s], P = { i: panes.length, level: lv, px: [], x0: w, y0: h, x1: -1, y1: -1, key: Infinity };
    let sp = 0; stack[sp++] = s; lab[s] = P.i;
    while (sp) { const q = stack[--sp], x = q % w, y = (q - x) / w; P.px.push(q); if (x < P.x0) P.x0 = x; if (x > P.x1) P.x1 = x; if (y < P.y0) P.y0 = y; if (y > P.y1) P.y1 = y;
      if (o.keys && o.keys[q] >= 0 && o.keys[q] < P.key) P.key = o.keys[q];
      if (x > 0 && mask[q - 1] === lv && lab[q - 1] < 0) { lab[q - 1] = P.i; stack[sp++] = q - 1; }
      if (x < w - 1 && mask[q + 1] === lv && lab[q + 1] < 0) { lab[q + 1] = P.i; stack[sp++] = q + 1; }
      if (y > 0 && mask[q - w] === lv && lab[q - w] < 0) { lab[q - w] = P.i; stack[sp++] = q - w; }
      if (y < h - 1 && mask[q + w] === lv && lab[q + w] < 0) { lab[q + w] = P.i; stack[sp++] = q + w; } }
    P.px.sort((a, b) => a - b); panes.push(P); }
  // 1b. a pane with no frame: more than UNFRAMED of the pixels around it are transparent in the picture (o.rgba). That is a sheet
  // of glass hanging in the air (a kit defect), not a window in a wall: it is left unlit and reported, never painted
  const unframed = [];
  if (o.rgba) for (const P of panes) { let all = 0, open = 0; const seen = new Set();
    for (const q of P.px) { const x = q % w, y = (q - x) / w; for (const [dx, dy] of [[-1, 0], [1, 0], [0, -1], [0, 1]]) { const X = x + dx, Y = y + dy, j = Y * w + X;
      if (X < 0 || Y < 0 || X >= w || Y >= h) { all++; open++; continue; } if (lab[j] === P.i || seen.has(j)) continue; seen.add(j); all++; if (!o.rgba[j * 4 + 3]) open++; } }
    if (all && open / all > UNFRAMED) { P.unframed = true; unframed.push({ box: [P.x0, P.y0, P.x1, P.y1], px: P.px.length }); for (const q of P.px) lab[q] = -1; } }
  const all = panes; panes = all.filter(P => !P.unframed); panes.forEach((P, k) => { P.i = k; for (const q of P.px) lab[q] = k; });
  // 2. steps: the city-block distance of each pane pixel to the nearest pixel outside its pane, banded by the pane's depth
  for (const P of panes) { const bw = P.x1 - P.x0 + 3, bh = P.y1 - P.y0 + 3, d = new Int32Array(bw * bh), INF = 1 << 29;
    for (const q of P.px) { const x = q % w, y = (q - x) / w; d[(y - P.y0 + 1) * bw + (x - P.x0 + 1)] = INF; }
    for (let y = 1; y < bh - 1; y++) for (let x = 1; x < bw - 1; x++) { const k = y * bw + x; if (d[k]) d[k] = Math.min(d[k], d[k - bw] + 1, d[k - 1] + 1); }
    for (let y = bh - 2; y >= 1; y--) for (let x = bw - 2; x >= 1; x--) { const k = y * bw + x; if (d[k]) d[k] = Math.min(d[k], d[k + bw] + 1, d[k + 1] + 1); }
    let D = 0; for (const q of P.px) { const x = q % w, y = (q - x) / w, v = d[(y - P.y0 + 1) * bw + (x - P.x0 + 1)]; if (v > D) D = v; }
    P.depth = D; P.steps = D <= 1 ? 1 : D === 2 ? 2 : 3;
    for (const q of P.px) { const x = q % w, y = (q - x) / w; tone[q] = bandOf(d[(y - P.y0 + 1) * bw + (x - P.x0 + 1)], D); } }
  // 3. windows: lit panes that share a key, or whose boxes are at most GAP px apart, are one window (union-find, smallest index wins)
  const lit = panes.filter(P => P.level === 1), par = panes.map((_, i) => i), find = (i) => { while (par[i] !== i) i = par[i] = par[par[i]]; return i; };
  const join = (a, b) => { a = find(a); b = find(b); if (a !== b) { if (a < b) par[b] = a; else par[a] = b; } };
  for (let a = 0; a < lit.length; a++) for (let b = a + 1; b < lit.length; b++) { const A = lit[a], B = lit[b];
    const gx = Math.max(0, Math.max(A.x0, B.x0) - Math.min(A.x1, B.x1) - 1), gy = Math.max(0, Math.max(A.y0, B.y0) - Math.min(A.y1, B.y1) - 1);
    if ((A.key !== Infinity && A.key === B.key) || (gx <= GAP && gy <= GAP)) join(A.i, B.i); }
  const W = new Map(); for (const P of lit) { const r = find(P.i); if (!W.has(r)) W.set(r, { panes: [], x0: w, y0: h, x1: -1, y1: -1, key: Infinity }); const V = W.get(r);
    V.panes.push(P); V.x0 = Math.min(V.x0, P.x0); V.y0 = Math.min(V.y0, P.y0); V.x1 = Math.max(V.x1, P.x1); V.y1 = Math.max(V.y1, P.y1); V.key = Math.min(V.key, P.key); }
  const windows = [...W.values()];
  // 4. the curtain or blind on a deterministic subset: FNV-1a of "<id>|<key>", key = the window's face id or else its box corner
  const shade = new Uint8Array(N);
  for (const V of windows) { const ww = V.x1 - V.x0 + 1, wh = V.y1 - V.y0 + 1, key = V.key !== Infinity ? 'f' + V.key : V.x0 + ',' + V.y0, hv = fnv(id + '|' + key), sel = hv % TREAT.of;
    V.hash = hv.toString(16).padStart(8, '0'); V.treat = 'plain';
    const inV = new Set(); for (const P of V.panes) for (const q of P.px) inV.add(q);
    if (sel < TREAT.curtainBelow && ww >= MIN_CURTAIN[0] && wh >= MIN_CURTAIN[1]) {
      const parted = ww >= PARTED_W && ((hv >>> 5) & 1) === 1, side = ((hv >>> 4) & 1) ? 'right' : 'left'; const drape = wh >= DRAPE_H && wh >= ww; V.treat = parted ? 'curtains parted' : 'curtain ' + side;
      for (let y = V.y0; y <= V.y1; y++) { let a = -1, b = -1; for (let x = V.x0; x <= V.x1; x++) if (inV.has(y * w + x)) { if (a < 0) a = x; b = x; } if (a < 0) continue;
        const span = b - a + 1, r = wh > 1 ? (y - V.y0) / (wh - 1) : 0, f = !drape ? 0.25 : r <= 0.6 ? 0.34 - 0.16 * (r / 0.6) : 0.22;
        const cap = parted ? Math.floor(span / 2) - 1 : span - 2; let cw = Math.min(cap, Math.max(1, Math.round(span * (parted ? f * PARTED_K : f)))); if (cw < 1) continue;
        for (let x = a; x <= b; x++) { const q = y * w + x; if (!inV.has(q)) continue; const L = x - a < cw, R = b - x < cw;
          if (parted ? (L || R) : side === 'left' ? L : R) shade[q] = 1; } } }
    else if (sel >= TREAT.curtainBelow && sel < TREAT.blindBelow && ww >= MIN_BLIND[0] && wh >= MIN_BLIND[1]) {
      const frac = BLIND_DEPTH[(hv >>> 6) % 3], dep = Math.max(1, Math.round(wh * frac)); V.treat = 'blind ' + ['1/4', '1/3', '3/5'][(hv >>> 6) % 3];
      for (let x = V.x0; x <= V.x1; x++) { let t = -1; for (let y = V.y0; y <= V.y1; y++) { const q = y * w + x; if (!inV.has(q)) continue; if (t < 0) t = y; if (y - t < dep) shade[q] = 1; } } } }
  // 5. colour, then fold away every speck and every 1 px line. In a pane of at least SPECK_MIN px, a pixel none of whose 4
  // neighbours in its own pane has its tone takes the tone most of them have, among the tones that skip no step against any of
  // them (shade, the curtain, may meet any step); a tie goes to the step nearest its own, then the darker. Where every choice
  // would skip a step the pixel stays: it is the one-pixel band that keeps two steps apart where a slanted wall draws the pane,
  // and the checks require it to touch its own tone corner to corner (a line, not a speck). Raster order, until nothing changes.
  const NAMES = Object.keys(RAMP), col = new Int8Array(N).fill(-1);   // NAMES in step order: 0 shade, 1 edge, 2 mid, 3 centre
  for (const P of panes) for (const q of P.px) col[q] = NAMES.indexOf(shade[q] ? 'shade' : STEPS[P.level][tone[q]]);
  const SH = NAMES.indexOf('shade'), meets = (a, b) => a === SH || b === SH || Math.abs(a - b) <= 1;
  for (let pass = 0, changed = 1; changed && pass < 16; pass++) { changed = 0;
    for (const P of panes) { if (P.px.length < SPECK_MIN) continue;
      for (const q of P.px) { const x = q % w, c = col[q], nb = [];
        for (const j of [x > 0 ? q - 1 : -1, x < w - 1 ? q + 1 : -1, q - w, q + w]) if (j >= 0 && j < N && lab[j] === P.i) nb.push(j);
        if (!nb.length || nb.some(j => col[j] === c)) continue;
        const cnt = new Map(); for (const j of nb) if (nb.every(k => meets(col[j], col[k]))) cnt.set(col[j], (cnt.get(col[j]) || 0) + 1);
        let best = -1, bc = -1; for (const [t, k] of cnt) { const better = k > bc || (k === bc && (Math.abs(t - c) < Math.abs(best - c) || (Math.abs(t - c) === Math.abs(best - c) && t < best))); if (better) { best = t; bc = k; } }
        if (best >= 0) { col[q] = best; changed++; } } } }
  for (const P of panes) { const used = new Set(); for (const q of P.px) { const c = NAMES[col[q]], a = q * 4, v = RGB[c]; out[a] = v[0]; out[a + 1] = v[1]; out[a + 2] = v[2]; out[a + 3] = 255; used.add(c); }
    P.tones = [...used].sort(); }
  return { w, h, rgba: out, labels: lab, panes: panes.map(P => ({ i: P.i, level: P.level, box: [P.x0, P.y0, P.x1, P.y1], px: P.px.length, depth: P.depth, steps: P.steps, tones: P.tones, key: P.key === Infinity ? null : P.key })),
    windows: windows.map(V => ({ box: [V.x0, V.y0, V.x1, V.y1], panes: V.panes.map(P => P.i), key: V.key === Infinity ? null : V.key, hash: V.hash, treat: V.treat })), unframed, lamps: [], strings: [] };
}

/* the lamps of a light-pass frame: every emitter face that is not glass (lens, lantern, sign lamp), grouped into lamps (faces
   whose boxes touch, within LAMP_TOUCH, are one lamp). Never painted. Each: { key, emitter, model: [x, y, z] the lamp's box
   centre in metres in the piece's model frame (the same in every facing), size: [dx, dy, dz] m, atPx: that centre projected
   into this picture with the frame's own camera (sub-pixel, top-left origin), visible: whether any of its pixels shows, px } */
function frameLamps(fr, isLampPx) {
  const faces = fr.mdl.faces, EM = fr.mdl.EM, TAGS = fr.mdl.TAGS || [], MI = fr.mdl.MI || [], MN = Array.isArray(MI) ? MI : Object.keys(MI).sort((p, q) => MI[p] - MI[q]), C = fr.C, gb = fr.gb, L = [], r2 = (v) => Math.round(v * 100) / 100 + 0, r1 = (v) => Math.round(v * 10) / 10 + 0;
  for (let fi = 0; fi < faces.length; fi++) { const f = faces[fi]; if (!f.ei || levelOfEmitter(EM[f.ei]) || isFire(f, EM[f.ei])) continue; const b = [Infinity, Infinity, Infinity, -Infinity, -Infinity, -Infinity];
    for (const p of f.v) for (let k = 0; k < 3; k++) { if (p[k] < b[k]) b[k] = p[k]; if (p[k] > b[k + 3]) b[k + 3] = p[k]; } L.push({ fi, ei: f.ei, b }); }
  const par = L.map((_, i) => i), find = (i) => { while (par[i] !== i) i = par[i] = par[par[i]]; return i; }, T = LAMP_TOUCH;
  const touch = (a, b) => a[0] <= b[3] + T && b[0] <= a[3] + T && a[1] <= b[4] + T && b[1] <= a[4] + T && a[2] <= b[5] + T && b[2] <= a[5] + T;
  for (let i = 0; i < L.length; i++) for (let j = i + 1; j < L.length; j++) if (touch(L[i].b, L[j].b)) { const a = find(i), c = find(j); if (a !== c) par[Math.max(a, c)] = Math.min(a, c); }
  const G = new Map(), ofFace = new Map();
  for (let i = 0; i < L.length; i++) { const r = find(i); if (!G.has(r)) G.set(r, { b: [Infinity, Infinity, Infinity, -Infinity, -Infinity, -Infinity], em: new Map(), tg: new Map(), mt: new Map(), px: 0 }); const g = G.get(r);
    const fc = faces[L[i].fi], tg = TAGS[fc.ti] || '', mt = MN[fc.mi] || ''; g.tg.set(tg, (g.tg.get(tg) || 0) + 1); g.mt.set(mt, (g.mt.get(mt) || 0) + 1);
    for (let k = 0; k < 3; k++) { g.b[k] = Math.min(g.b[k], L[i].b[k]); g.b[k + 3] = Math.max(g.b[k + 3], L[i].b[k + 3]); } g.em.set(EM[L[i].ei], (g.em.get(EM[L[i].ei]) || 0) + 1); ofFace.set(L[i].fi, g); }
  if (isLampPx) for (let i = 0; i < isLampPx.length; i++) if (isLampPx[i]) { const g = ofFace.get(gb.fid[i]); if (g) g.px++; }
  return [...G.values()].map(g => { const m = [0, 1, 2].map(k => (g.b[k] + g.b[k + 3]) / 2), xr = m[0] * C.ct - m[1] * C.st, yr = m[0] * C.st + m[1] * C.ct;
    const model = m.map(r2);
    const top = (M) => [...M.entries()].sort((a, b) => b[1] - a[1] || (a[0] < b[0] ? -1 : 1))[0][0];
    return { key: model.join(','), emitter: top(g.em), fitting: top(g.tg), material: top(g.mt), model, size: [0, 1, 2].map(k => r2(g.b[k + 3] - g.b[k])),
      atPx: [r1(C.ox + xr * C.S), r1(C.oy - (yr * C.se + m[2] * C.ce) * C.S)], visible: g.px > 0, px: g.px }; })
    .sort((a, b) => a.model[0] - b.model[0] || a.model[1] - b.model[1] || a.model[2] - b.model[2]);
}
/* string lights out of a frame's lamps (STRING_*): { lamps: the lamps that are not in a string, strings: [{ key, emitter,
   ends: [[x, y, z], [x, y, z]] in metres (the lower x, then y, first), bulbs, spacing: m in plan, sag: m the middle hangs below
   the straight line between the ends, size, atPx: [[px, py], [px, py]] the ends in this picture, visible: whether any bulb
   shows, px }] }. The ends are the end bulbs' centres; the bulbs hang evenly between them. Where two strings meet at a pole,
   the bulb there is the end of both (the kits hang one bulb from each string there, as two touching boxes). */
function stringsOf(lamps) {
  const n = lamps.length, kind = (L) => L.emitter + '|' + L.size.join(','), bulb = lamps.map(L => Math.max(...L.size) <= STRING_BULB);
  const chains = [], r2 = (v) => Math.round(v * 100) / 100 + 0;
  for (let i = 0; i < n; i++) for (let j = i + 1; j < n; j++) { if (!bulb[i] || !bulb[j] || kind(lamps[i]) !== kind(lamps[j])) continue;
    const a = lamps[i].model, v = [lamps[j].model[0] - a[0], lamps[j].model[1] - a[1]], gap = Math.hypot(v[0], v[1]); if (!gap || gap > STRING_GAP) continue;
    const at = (p) => { for (let k = 0; k < n; k++) if (bulb[k] && kind(lamps[k]) === kind(lamps[i]) && Math.hypot(lamps[k].model[0] - p[0], lamps[k].model[1] - p[1]) <= STRING_TOL * gap) return k; return -1; };
    const m = [i]; for (let k, p = [a[0] + v[0], a[1] + v[1]]; (k = at(p)) >= 0 && !m.includes(k); p = [lamps[k].model[0] + v[0], lamps[k].model[1] + v[1]]) m.push(k);
    for (let k, p = [a[0] - v[0], a[1] - v[1]]; (k = at(p)) >= 0 && !m.includes(k); p = [lamps[k].model[0] - v[0], lamps[k].model[1] - v[1]]) m.unshift(k);
    if (m.length >= STRING_MIN) chains.push(m); }
  // keep each chain once, and only chains that are not part of a longer one (a pair two bulbs apart walks every other bulb)
  const sets = chains.map(m => new Set(m)), keep = [], seen = new Set();
  chains.forEach((m, c) => { const id = [...m].sort((p, q) => p - q).join(','); if (seen.has(id)) return; seen.add(id);
    if (chains.some((o, d) => d !== c && o.length > m.length && m.every(k => sets[d].has(k)))) return; keep.push(m); });
  const used = new Set(), strings = keep.map(m => { const lo = (p, q) => p.model[0] - q.model[0] || p.model[1] - q.model[1];
    if (lo(lamps[m[0]], lamps[m[m.length - 1]]) > 0) m = m.slice().reverse(); m.forEach(k => used.add(k));
    const A = lamps[m[0]], B = lamps[m[m.length - 1]], N = m.length;
    const sag = Math.max(0, ...m.map((k, t) => A.model[2] + (B.model[2] - A.model[2]) * t / (N - 1) - lamps[k].model[2]));
    return { key: A.key + '|' + B.key, emitter: A.emitter, fitting: A.fitting, material: A.material, ends: [A.model, B.model], bulbs: N, spacing: r2(Math.hypot(B.model[0] - A.model[0], B.model[1] - A.model[1]) / (N - 1)),
      sag: r2(sag), size: A.size, atPx: [A.atPx, B.atPx], visible: m.some(k => lamps[k].visible), px: m.reduce((t, k) => t + lamps[k].px, 0) }; })
    .sort((p, q) => p.ends[0][0] - q.ends[0][0] || p.ends[0][1] - q.ends[0][1] || p.ends[1][0] - q.ends[1][0] || p.ends[1][1] - q.ends[1][1]);
  return { lamps: lamps.filter((_, k) => !used.has(k)), strings };
}
/* lamps without a frame (picture mode): 8-connected runs of lit pixels kept out of the panes, by pixel position only (no
   metres, so no string can be told from its bulbs here) */
function lampsOf(w, h, isLamp) {
  const N = w * h, seen = new Uint8Array(N), stack = new Int32Array(N), out = [];
  for (let s = 0; s < N; s++) { if (seen[s] || !isLamp[s]) continue; let sp = 0; stack[sp++] = s; seen[s] = 1;
    const L = { x0: w, y0: h, x1: -1, y1: -1, n: 0, sx: 0, sy: 0 };
    while (sp) { const q = stack[--sp], x = q % w, y = (q - x) / w; L.n++; L.sx += x + 0.5; L.sy += y + 0.5; if (x < L.x0) L.x0 = x; if (x > L.x1) L.x1 = x; if (y < L.y0) L.y0 = y; if (y > L.y1) L.y1 = y;
      for (let dy = -1; dy <= 1; dy++) for (let dx = -1; dx <= 1; dx++) { const X = x + dx, Y = y + dy; if (X < 0 || Y < 0 || X >= w || Y >= h) continue; const j = Y * w + X; if (!seen[j] && isLamp[j]) { seen[j] = 1; stack[sp++] = j; } } }
    const r1 = (v) => Math.round(v * 10) / 10;
    out.push({ key: null, emitter: null, model: null, atPx: [r1(L.sx / L.n), r1(L.sy / L.n)], visible: true, px: L.n, box: [L.x0, L.y0, L.x1, L.y1] }); }
  return out;
}

/* emitter names the light pass gives glass: 'win', 'win:<anything>' (lit window glass), 'rooflight' (dim glass) */
const levelOfEmitter = (name) => !name ? 0 : name === 'rooflight' ? 2 : /^win(:|$)/.test(name) ? 1 : 0;
/* from a CoastalPass light render { w, h, rgba, frame | fr }: the frame's emitter tags name the panes, its face ids key the
   windows; the frame's other emitters (lamp lenses, lanterns, sign lamps, string-light bulbs) are returned as lamp and
   string records, never painted, each with its kind and light colour (lampKind; o.lights: 'work' | 'new' | the old town; o.era: 'rustic' | 'mid' |
   'contemporary', the building's era, which narrows the kinds); a
   fire is neither */
function glowOf(id, R, o) {
  const fr = R.frame || R.fr, gb = fr.gb, EM = fr.mdl.EM, W = R.w, H = R.h, N = W * H, mask = new Uint8Array(N), keys = new Int32Array(N).fill(-1), other = new Uint8Array(N);
  if (fr.W !== W || fr.H !== H) throw new Error('warmGlass: the frame is ' + fr.W + 'x' + fr.H + ', the picture ' + W + 'x' + H);
  const lv = EM.map(levelOfEmitter);
  for (let i = 0; i < N; i++) { if (!gb.a[i] || !R.rgba[i * 4 + 3]) continue; const e = gb.em[i]; if (!e) continue; if (lv[e]) { mask[i] = lv[e]; keys[i] = gb.fid ? gb.fid[i] : -1; } else other[i] = 1; }
  const g = paint(id, W, H, mask, Object.assign({ keys, rgba: R.rgba }, o));
  const S = stringsOf(frameLamps(fr, other)), lights = (o && o.lights) || 'old', era = (o && o.era) || null;
  if (era && !ERAS.includes(era)) throw new Error('warmGlass: era must be one of ' + ERAS.join(', ') + ', not ' + era);
  g.era = era;
  g.lamps = S.lamps.map(L => Object.assign(L, lampKind(L, lights, era)));
  g.strings = S.strings.map(T => { const k = lampKind(T, lights, era); return Object.assign(T, { kind: k.kind, colours: ((o && o.stringColours) || STRING_COLOURS).slice(), kindFrom: k.kindFrom }); });
  return g;
}
/* from a pane mask you already have (e.g. a material's pixels in a rig with no emitters) */
function fromMask(id, w, h, mask, keys, o) { return paint(id, w, h, mask, Object.assign({ keys }, o)); }
/* from two pictures of one size: a pane pixel is opaque in both and lit at night: warm and bright (R >= 170, R >= G >= B,
   R - B >= 60). This cannot tell a lamp lens from a pane: every lit run is painted as a pane. Pass o.isPane(box, px) to keep
   some runs out: they are then returned as lamp records (pixel position only) and never painted. */
function isLit(r, g, b) { return r >= 170 && r >= g && g >= b && r - b >= 60; }
function fromPictures(id, day, night, o) {
  o = o || {}; if (day.w !== night.w || day.h !== night.h) throw new Error('warmGlass: day ' + day.w + 'x' + day.h + ' and night ' + night.w + 'x' + night.h + ' differ');
  const N = day.w * day.h, mask = new Uint8Array(N), d = day.rgba, n = night.rgba;
  for (let i = 0; i < N; i++) { const a = i * 4; if (d[a + 3] === 255 && n[a + 3] === 255 && isLit(n[a], n[a + 1], n[a + 2])) mask[i] = 1; }
  if (o.isPane) { const pre = paint(id, day.w, day.h, mask), other = new Uint8Array(N);
    const drop = new Set(pre.panes.filter(P => !o.isPane(P.box, P.px)).map(P => P.i));
    for (let q = 0; q < N; q++) if (mask[q] && drop.has(pre.labels[q])) { mask[q] = 0; other[q] = 1; }
    const g = paint(id, day.w, day.h, mask, { rgba: n }); g.lamps = lampsOf(day.w, day.h, other); return g; }
  return paint(id, day.w, day.h, mask, { rgba: n });
}
module.exports = { RAMP, HEXES, WARM_FROM, STEPS, TREAT, BLIND_DEPTH, GAP, MIN_CURTAIN, MIN_BLIND, PARTED_W, PARTED_K, DRAPE_H, UNFRAMED, SPECK_MIN, LAMP_TOUCH, LAMP_KINDS, MARKER, STRING_COLOURS, ERAS, ERA_KINDS, lampKind, STRING_MIN, STRING_BULB, STRING_GAP, STRING_TOL, fnv, bandOf, bandsFor, paint, frameLamps, stringsOf, isFire, lampsOf, glowOf, fromMask, fromPictures, isLit, levelOfEmitter };
