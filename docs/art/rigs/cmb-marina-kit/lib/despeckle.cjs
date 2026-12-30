'use strict';
/* despeckle.cjs: no scattered single pixels (the owner's look rule 1 of 2026-12-05: flat tones, no dots of any kind).
   A dot is an opaque pixel none of whose eight neighbours has its colour: a lighting band flickering on a face (the shared pass's sky
   occlusion), a texture line finer than a pixel breaking up, a glint one pixel big. Each dot takes the colour most of its opaque neighbours
   have (the first such colour on a tie, in reading order), until none is left (at most four passes); a lone pixel with no opaque
   neighbour at all is cleared. Otherwise alpha is never changed. A line one
   pixel wide is not a dot (its pixels touch along it), so letters, seams and stepped silhouettes stay as drawn.
   despeckle(rgba, w, h[, keep]) -> pixels changed. keep(i) may exempt pixel i. */
function despeckle(px, w, h, keep) { let total = 0;
  for (let pass = 0; pass < 4; pass++) { const src = px; let changed = 0;   // in place, in reading order: two dots side by side cannot swap colours and stay dots
    for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const i = y * w + x, a = i * 4; if (!src[a + 3] || (keep && keep(i))) continue;
      let same = false; const seen = [], cnt = [];
      for (let dy = -1; dy <= 1 && !same; dy++) for (let dx = -1; dx <= 1; dx++) { if (!dx && !dy) continue; const X = x + dx, Y = y + dy; if (X < 0 || Y < 0 || X >= w || Y >= h) continue; const b = (Y * w + X) * 4; if (!src[b + 3]) continue;
        if (src[b] === src[a] && src[b + 1] === src[a + 1] && src[b + 2] === src[a + 2]) { same = true; break; }
        const k = (src[b] << 16) | (src[b + 1] << 8) | src[b + 2], j = seen.indexOf(k); if (j < 0) { seen.push(k); cnt.push(1); } else cnt[j]++; }
      // a lone pixel with nothing opaque about it (a wire broken by the sampling) goes
      if (same) continue; if (!seen.length) { px[a + 3] = 0; changed++; continue; } let best = 0; for (let j = 1; j < seen.length; j++) if (cnt[j] > cnt[best]) best = j;
      px[a] = seen[best] >> 16; px[a + 1] = (seen[best] >> 8) & 255; px[a + 2] = seen[best] & 255; changed++; }
    total += changed; if (!changed) break; }
  return total; }
/* the dots left in a picture (for the checks) */
function dots(px, w, h) { let n = 0; for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const a = (y * w + x) * 4; if (!px[a + 3]) continue; let same = false;
  for (let dy = -1; dy <= 1 && !same; dy++) for (let dx = -1; dx <= 1; dx++) { if (!dx && !dy) continue; const X = x + dx, Y = y + dy; if (X < 0 || Y < 0 || X >= w || Y >= h) continue; const b = (Y * w + X) * 4;
    if (px[b + 3] && px[b] === px[a] && px[b + 1] === px[a + 1] && px[b + 2] === px[a + 2]) { same = true; break; } }
  if (!same) n++; } return n; }
module.exports = { despeckle, dots };
