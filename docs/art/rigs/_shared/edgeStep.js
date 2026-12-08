/* EDGE STEP: the one rule that replaces the dark keyline ring (owner ruling 2026-12-03, "remove outlines
   from everything", on top of ADR 0031's keyline retirement).

   A rig used to flood every empty pixel 4-adjacent to the silhouette with one flat near-black KEY. Now the
   ring keeps its positions (the footprint, crop, pivot and sheet size do not move) but each ring pixel takes
   the fill tone beside it ONE STEP DARKER, picked from the piece's own palette: flat stepped tones, no AA,
   no new colours, one pixel wide.

     neighbour  the most common body colour within NEIGHBOUR_RADIUS of the ring pixel (ties: the darker,
                then the lower hex), so a dithered face gives one flat edge tone, not a checker
     one step   the palette colour darker than that neighbour that sits nearest, in RGB, to the neighbour
                scaled by STEP_SHADE (so the hue stays the face's own); none darker = the neighbour itself
     pale       while the edge is still lighter than PALE_EDGE_MAX (Rec.601 luma, 0..1) take another step,
                so a white fridge or bath holds its edge on a pale wall and on a wood floor alike

   Every rig calls this; nothing re-implements it. Loaded first in the bake host (RigCatalog key "edgeStep",
   a prerequisite of each rig that uses it), and require()-able from node bake scripts:
     const EdgeStep = require('.../docs/art/rigs/_shared/edgeStep.js');
     cols = EdgeStep.stepColours(cols, W, H, isEdge);          // hex strings or null, isEdge(i) -> bool
     EdgeStep.stepRGBA(rgba, W, H, edgeMask);                  // in place; edgeMask Uint8Array, 1 = ring
   Installs globalThis.HHEdgeStep. Pure, deterministic, no randomness, no globals read. */
(function (root) {
  'use strict';

  /** The one step: the edge aims at the neighbouring fill scaled by this, then snaps to the palette. */
  const STEP_SHADE = 0.80;
  /** A pale piece keeps stepping down its own palette until its edge is no lighter than this luma. */
  const PALE_EDGE_MAX = 0.60;
  /** How far (Chebyshev, px) the neighbour vote reaches: 2 spans a 4x4 ordered-dither tile's pair. */
  const NEIGHBOUR_RADIUS = 2;
  /** Luma weights, the same Rec.601 triple the rigs' own desat() uses. */
  const LUMA = [0.3, 0.59, 0.11];

  function hexToRgb(h) { return [parseInt(h.slice(1, 3), 16), parseInt(h.slice(3, 5), 16), parseInt(h.slice(5, 7), 16)]; }
  function rgbToHex(r, g, b) { const x = (n) => n.toString(16).padStart(2, '0'); return '#' + x(r) + x(g) + x(b); }
  function lumaRgb(c) { return (LUMA[0] * c[0] + LUMA[1] * c[1] + LUMA[2] * c[2]) / 255; }
  function luma(hex) { return lumaRgb(hexToRgb(hex)); }

  // the palette colour one step darker than `hex`; `pal` is [{hex, rgb, l}] sorted by hex
  function oneStep(hex, pal) {
    const c = hexToRgb(hex), lc = lumaRgb(c);
    const t = [c[0] * STEP_SHADE, c[1] * STEP_SHADE, c[2] * STEP_SHADE];
    let best = null, bestD = Infinity;
    for (const p of pal) {
      if (!(p.l < lc - 1e-9)) continue;
      const d = (p.rgb[0] - t[0]) ** 2 + (p.rgb[1] - t[1]) ** 2 + (p.rgb[2] - t[2]) ** 2;
      if (d < bestD - 1e-9) { best = p.hex; bestD = d; }
    }
    return best || hex;
  }

  /** The edge tone for a fill colour: one step, then more while it is still pale. */
  function edgeFor(hex, pal) {
    let e = oneStep(hex, pal), guard = 0;
    while (luma(e) > PALE_EDGE_MAX && guard++ < 64) {
      const n = oneStep(e, pal);
      if (n === e) break;
      e = n;
    }
    return e;
  }

  function buildPalette(seen) {
    return Array.from(seen).sort().map((h) => { const rgb = hexToRgb(h); return { hex: h, rgb, l: lumaRgb(rgb) }; });
  }

  /**
   * cols: array of '#rrggbb' or null, W*H. isEdge(i): true for a ring pixel (its current colour is ignored).
   * Returns a NEW array: body pixels unchanged, ring pixels stepped, everything else as given.
   */
  function stepColours(cols, W, H, isEdge) {
    const N = W * H, edge = new Uint8Array(N), seen = new Set();
    for (let i = 0; i < N; i++) {
      if (isEdge(i)) edge[i] = 1;
      else if (cols[i]) seen.add(cols[i]);
    }
    const pal = buildPalette(seen), memo = new Map(), out = cols.slice(), R = NEIGHBOUR_RADIUS;
    for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) {
      const i = y * W + x; if (!edge[i]) continue;
      const votes = new Map();
      for (let dy = -R; dy <= R; dy++) for (let dx = -R; dx <= R; dx++) {
        const nx = x + dx, ny = y + dy; if (nx < 0 || ny < 0 || nx >= W || ny >= H) continue;
        const j = ny * W + nx; if (edge[j] || !cols[j]) continue;
        votes.set(cols[j], (votes.get(cols[j]) || 0) + 1);
      }
      let pick = null, pickN = -1, pickL = 0;
      for (const [h, n] of votes) {
        const l = luma(h);
        if (n > pickN || (n === pickN && (l < pickL - 1e-12 || (Math.abs(l - pickL) <= 1e-12 && h < pick)))) { pick = h; pickN = n; pickL = l; }
      }
      if (!pick) { out[i] = null; continue; }   // a ring pixel with no body in reach: nothing to step from
      let e = memo.get(pick); if (e === undefined) { e = edgeFor(pick, pal); memo.set(pick, e); }
      out[i] = e;
    }
    return out;
  }

  /** The same on an RGBA byte buffer (alpha 0 = empty), in place. edgeMask[i] = 1 marks a ring pixel. */
  function stepRGBA(rgba, W, H, edgeMask) {
    const N = W * H, cols = new Array(N);
    for (let i = 0; i < N; i++) cols[i] = rgba[i * 4 + 3] ? rgbToHex(rgba[i * 4], rgba[i * 4 + 1], rgba[i * 4 + 2]) : null;
    const out = stepColours(cols, W, H, (i) => edgeMask[i] === 1);
    for (let i = 0; i < N; i++) {
      if (edgeMask[i] !== 1) continue;
      const h = out[i];
      if (!h) { rgba[i * 4] = rgba[i * 4 + 1] = rgba[i * 4 + 2] = rgba[i * 4 + 3] = 0; continue; }
      const c = hexToRgb(h); rgba[i * 4] = c[0]; rgba[i * 4 + 1] = c[1]; rgba[i * 4 + 2] = c[2]; rgba[i * 4 + 3] = 255;
    }
    return rgba;
  }

  const api = { version: 1, STEP_SHADE, PALE_EDGE_MAX, NEIGHBOUR_RADIUS, LUMA, luma, edgeFor, stepColours, stepRGBA };
  root.HHEdgeStep = api;
  if (typeof module !== 'undefined' && module.exports) module.exports = api;
})(typeof globalThis !== 'undefined' ? globalThis : this);
