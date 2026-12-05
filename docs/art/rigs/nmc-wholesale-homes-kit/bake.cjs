'use strict';
/* bake.cjs: the Nine Mile Creek wholesalers, the three houses for sale, and the shop goods and props that go with them.
     node docs/art/rigs/nmc-wholesale-homes-kit/bake.cjs            -> the source sprites, in sprites/ beside this file
     node docs/art/rigs/nmc-wholesale-homes-kit/bake.cjs <outDir>   -> the same, into a scratch folder
     node docs/art/rigs/nmc-wholesale-homes-kit/bake.cjs --assets   -> the import: into the Assets folders IMPORT-LIST.md
                                                                      names, a .meta beside each (written once, GUIDs kept)
   Node 18+, built-ins only. No Unity, no browser. Everything is drawn through the fish plant kit's own rasteriser and
   light, exactly as nmc-buildings-bake does the fish plant and the community hall, under the bake sky every Nine Mile
   Creek sheet uses (WeatherSky.at({ time: 14, cloud: 0.1, wind: 0.3 })). Colour comes only from the kits' six-step
   ramps: flat stepped tones, no dither, no keyline, one pixel size. Every frame asks the shared light for its flat steps
   (fr.flatLight; CoastalPass.light.FLAT_LIGHT, on main since 12-05), so a shadow is one solid shape; the kit's own clean
   still runs after it, as it still finds pieces to merge, and a last pass leaves no lone pixel in any sprite.

   Per building:
     <Name>_exterior.png    the building, roof on, its wall sign lettered (the shell's sprite)
     <Name>_night.png       the night overlay: same size and pivot as the exterior, holding warm window glass only, in
                            two or three flat steps (StoreFrontPiece.NightSprite's convention: drawn over the building
                            above the night's darkness). Lamps, sign light and light on the ground are not painted:
                            the game lights each lamp, from the lamps the sidecar records
     <Name>_cutaway.png     roof lifted, walls cut at 1.1 m, rooms furnished (the walk-in sprite)
     <Name>.json            the sidecar (schema nmc-building-art@1, as the hall's and the plant's, plus rooms and words)
   Per prop: <Name>.png and a line in props.json. Shop goods are lit as they stand, indoors (CoastalPass's o.indoor:
   the sky's fill, no sun through a roof), which keeps small things free of ragged sun-shadow specks. */
const fs = require('fs'), path = require('path'), vm = require('vm');
const HERE = __dirname, RIGS = path.resolve(HERE, '..'), ROOT = path.resolve(RIGS, '../../..');
const { png, spriteMeta, textMeta, readOr } = require(path.join(RIGS, 'nmc-buildings-bake/bake.cjs'));
const ARGS = process.argv.slice(2), ASSETS = ARGS.includes('--assets'), OUTARG = ARGS.find(a => !a.startsWith('--'));
const SRC = path.join(HERE, 'sprites');
const DEST = {   // where --assets writes each group (IMPORT-LIST.md)
  building: path.join(ROOT, 'Assets/_Project/Art/Sprites/Buildings/NineMileCreek'),
  goods: path.join(ROOT, 'Assets/_Project/Art/Sprites/Buildings/Shops/ShelfGoods'),
  fixture: path.join(ROOT, 'Assets/_Project/Art/Sprites/Buildings/Shops/Fixtures'),
  prop: path.join(ROOT, 'Assets/_Project/Art/Sprites/Buildings/NineMileCreek'),
};

function load() {
  const ctx = vm.createContext({ console });
  for (const f of ['nmc-set-pieces-kit/lib/weatherSky.js', 'nmc-set-pieces-kit/lib/coastalPass.js', 'nmc-set-pieces-kit/nmcSetPieces.js',
    'nmc-fish-plant-kit/nmcFishPlant.js', 'nmc-wholesale-homes-kit/lib/kitBase.js', 'nmc-wholesale-homes-kit/nmcWholesalers.js',
    'nmc-wholesale-homes-kit/nmcShopGoods.js', 'nmc-wholesale-homes-kit/nmcSaleHouses.js'])
    vm.runInContext(fs.readFileSync(path.join(RIGS, f), 'utf8'), ctx, { filename: path.basename(f) });
  const NF = ctx.NmcFishPlant; ctx.NmcWholesalers.install(NF); ctx.NmcShopGoods.install(NF); ctx.NmcSaleHouses.install(NF);
  return ctx;
}

// ---- the 5 x 7 capitals the town's other signs use (plaza-stores/nmcStores.js FONT, the same rows)
const FONT = {}; [['A', '01110 10001 10001 11111 10001 10001 10001'], ['B', '11110 10001 10001 11110 10001 10001 11110'], ['C', '01110 10001 10000 10000 10000 10001 01110'],
  ['D', '11110 10001 10001 10001 10001 10001 11110'], ['E', '11111 10000 10000 11110 10000 10000 11111'], ['F', '11111 10000 10000 11110 10000 10000 10000'],
  ['G', '01110 10001 10000 10111 10001 10001 01111'], ['H', '10001 10001 10001 11111 10001 10001 10001'], ['I', '01110 00100 00100 00100 00100 00100 01110'],
  ['J', '00111 00010 00010 00010 00010 10010 01100'], ['K', '10001 10010 10100 11000 10100 10010 10001'], ['L', '10000 10000 10000 10000 10000 10000 11111'],
  ['M', '10001 11011 10101 10101 10001 10001 10001'], ['N', '10001 11001 10101 10011 10001 10001 10001'], ['O', '01110 10001 10001 10001 10001 10001 01110'],
  ['P', '11110 10001 10001 11110 10000 10000 10000'], ['Q', '01110 10001 10001 10001 10101 10010 01101'], ['R', '11110 10001 10001 11110 10100 10010 10001'],
  ['S', '01111 10000 10000 01110 00001 00001 11110'], ['T', '11111 00100 00100 00100 00100 00100 00100'], ['U', '10001 10001 10001 10001 10001 10001 01110'],
  ['V', '10001 10001 10001 10001 10001 01010 00100'], ['W', '10001 10001 10001 10101 10101 10101 01010'], ['X', '10001 10001 01010 00100 01010 10001 10001'],
  ['Y', '10001 10001 01010 00100 00100 00100 00100'], ['Z', '11111 00001 00010 00100 01000 10000 11111'], ['&', '01100 10010 10100 01000 10101 10010 01101'],
  ["'", '01100 00100 01000 00000 00000 00000 00000'], ['.', '00000 00000 00000 00000 00000 01100 01100'], ['-', '00000 00000 00000 11111 00000 00000 00000'],
  [' ', '00000 00000 00000 00000 00000 00000 00000']].forEach(([c, r]) => { FONT[c] = r.split(' ').map(x => parseInt(x, 2)); });

// the commonest colour among the pixels whose tag starts with one of the prefixes (a colour the render already made)
function inkOf(fr, rgba, prefixes) {
  const T = fr.mdl.TAGS, gb = fr.gb, n = new Map();
  for (let i = 0; i < fr.W * fr.H; i++) { if (!gb.a[i]) continue; const t = T[gb.tg[i]] || ''; if (!prefixes.some(p => t.startsWith(p))) continue;
    const k = (rgba[i * 4] << 16) | (rgba[i * 4 + 1] << 8) | rgba[i * 4 + 2]; n.set(k, (n.get(k) || 0) + 1); }
  let best = 0, bk = 0; for (const [k, c] of n) if (c > best) { best = c; bk = k; } return [(bk >> 16) & 255, (bk >> 8) & 255, bk & 255];
}
// letter a board: 1-px capitals, centred on the pixels tagged with the word's id, painted only on those pixels
function letter(fr, rgba, word, ink) {
  const T = fr.mdl.TAGS, gb = fr.gb, W = fr.W; let x0 = 1e9, x1 = -1, y0 = 1e9, y1 = -1; const on = new Uint8Array(W * fr.H);
  for (let i = 0; i < W * fr.H; i++) if (gb.a[i] && T[gb.tg[i]] === word.id) { on[i] = 1; const x = i % W, y = (i / W) | 0; if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
  if (x1 < 0) throw new Error('no board pixels for ' + word.id);
  const text = String(word.text || '').toUpperCase(), bw = x1 - x0 + 1, bh = y1 - y0 + 1;
  let lines = [text]; if (word.lines === 2 || text.length * 6 - 1 > bw - 4) { const sp = text.split(' '), half = Math.ceil(sp.length / 2); lines = [sp.slice(0, half).join(' '), sp.slice(half).join(' ')]; }
  const th = lines.length * 7 + (lines.length - 1) * 2; if (th > bh) throw new Error(word.id + ': the board is ' + bh + ' px tall, the words need ' + th);
  let painted = 0;
  lines.forEach((ln, li) => { const tw = ln.length * 6 - 1, sx = x0 + Math.floor((bw - tw) / 2), sy = y0 + Math.floor((bh - th) / 2) + li * 9;
    if (tw > bw) throw new Error(word.id + ': "' + ln + '" is ' + tw + ' px, the board ' + bw);
    for (let k = 0; k < ln.length; k++) { const g = FONT[ln[k]]; if (!g) throw new Error('no glyph ' + ln[k]);
      for (let r = 0; r < 7; r++) for (let c = 0; c < 5; c++) if ((g[r] >> (4 - c)) & 1) { const x = sx + k * 6 + c, y = sy + r, i = y * W + x; if (!on[i]) continue;
        rgba[i * 4] = ink[0]; rgba[i * 4 + 1] = ink[1]; rgba[i * 4 + 2] = ink[2]; rgba[i * 4 + 3] = 255; painted++; } } });
  return { id: word.id, text, lines, boardPx: [x0, y0, x1, y1], painted, ink: '#' + ink.map(v => v.toString(16).padStart(2, '0')).join('') };
}

// ---- the frame at a finer occlusion and sun map than the kit's default (aoRes 12, sunRes 24 cells a metre): the
// model is the kit's own, only its shadow lookups are sampled finer, which takes the ragged specks off eaves, small
// props and cast shadows (at 12 and 24 a gutter's occlusion breaks the roof above it into a dotted band; at 32 and 64
// the band still breaks into two- and three-pixel dashes)
const RES = { ao: 96, sun: 128 };
function frameHi(NF, LT, key, o) {
  const f0 = NF.frame(key, 4, o), m = f0.built.mdl;
  if (m.aoRes !== RES.ao || m.sunRes !== RES.sun) { m.aoRes = RES.ao; m.sunRes = RES.sun; m.ao = null; m.sun = new Map(); }
  const fr = LT.frame(m, f0.cell.C, f0.cell.w, f0.cell.h); fr.cell = f0.cell; fr.piece = key; fr.dir = 4; fr.built = f0.built; if (!fr.C) fr.C = f0.cell.C;
  fr.flatLight = true;   // the shared light's flat steps (CoastalPass.light.FLAT_LIGHT, on main since 12-05): a shadow is one solid shape
  return fr;
}

// a lone pixel inside one face whose four neighbours, all of that face, agree on another colour takes theirs: an
// occlusion or shadow speck, never a drawn line (a line pixel always has a neighbour of its own colour)
function despeckle(fr, rgba) {
  const W = fr.W, H = fr.H, fid = fr.gb.fid, a = fr.gb.a, src = new Uint8ClampedArray(rgba); let n = 0;
  const c = (i) => (src[i * 4] << 16) | (src[i * 4 + 1] << 8) | src[i * 4 + 2];
  for (let y = 1; y < H - 1; y++) for (let x = 1; x < W - 1; x++) { const i = y * W + x; if (!a[i]) continue; const f = fid[i], k = [i - 1, i + 1, i - W, i + W];
    if (!k.every(j => a[j] && fid[j] === f)) continue; const v = c(k[0]); if (v === c(i) || !k.every(j => c(j) === v)) continue;
    rgba[i * 4] = src[k[0] * 4]; rgba[i * 4 + 1] = src[k[0] * 4 + 1]; rgba[i * 4 + 2] = src[k[0] * 4 + 2]; n++; }
  return n;
}

// a piece of one to three pixels of one colour lying wholly inside one face (every pixel round it on that same face)
// takes the commonest colour round it: the dashes a light or texture pass leaves on a roof or wall, never a part of the
// model (a part is its own face, so it is not inside another). Repeats until none is left. Returns pixels changed.
const SMALL = 3;
function mergeSmall(fr, rgba) {
  const W = fr.W, H = fr.H, N = W * H, a = fr.gb.a, fid = fr.gb.fid; let changed = 0;
  for (let pass = 0; pass < 6; pass++) {
    const src = new Uint8ClampedArray(rgba), seen = new Uint8Array(N); let n = 0;
    const col = (i) => (src[i * 4] << 16) | (src[i * 4 + 1] << 8) | src[i * 4 + 2];
    for (let s = 0; s < N; s++) {
      if (!a[s] || seen[s] || !src[s * 4 + 3]) continue; const c = col(s), q = [s]; seen[s] = 1;
      for (let h = 0; h < q.length && q.length <= SMALL; h++) { const i = q[h], x = i % W, y = (i / W) | 0;
        for (let dy = -1; dy <= 1; dy++) for (let dx = -1; dx <= 1; dx++) { const X = x + dx, Y = y + dy; if (X < 0 || Y < 0 || X >= W || Y >= H) continue; const j = Y * W + X; if (!seen[j] && a[j] && src[j * 4 + 3] && col(j) === c) { seen[j] = 1; q.push(j); } } }
      if (q.length > SMALL) continue;
      const f = fid[q[0]], inq = new Set(q), tally = new Map(); let inside = true;
      for (const i of q) { const x = i % W, y = (i / W) | 0;
        for (let dy = -1; dy <= 1 && inside; dy++) for (let dx = -1; dx <= 1; dx++) { if (!dx && !dy) continue; const X = x + dx, Y = y + dy;
          if (X < 0 || Y < 0 || X >= W || Y >= H) { inside = false; break; } const j = Y * W + X; if (inq.has(j)) continue;
          if (!a[j] || !src[j * 4 + 3] || fid[j] !== f) { inside = false; break; } tally.set(col(j), (tally.get(col(j)) || 0) + 1); } }
      if (!inside || !tally.size) continue; let bq = 0, bc = -1; for (const [k, v] of tally) if (v > bc) { bc = v; bq = k; }
      for (const i of q) { rgba[i * 4] = (bq >> 16) & 255; rgba[i * 4 + 1] = (bq >> 8) & 255; rgba[i * 4 + 2] = bq & 255; n++; }
    }
    changed += n; if (!n) break;
  }
  return changed;
}
// clean a render: the speck clean, the small pieces inside a face, then no lone pixel anywhere. Each count is the
// pixels that pass left a different colour (a pass may rewrite a pixel more than once on its way there)
function clean(fr, rgba) {
  const moved = (run) => { const was = Uint8ClampedArray.from(rgba); run(); let n = 0;
    for (let i = 0; i < was.length; i += 4) if (was[i] !== rgba[i] || was[i + 1] !== rgba[i + 1] || was[i + 2] !== rgba[i + 2]) n++; return n; };
  return { specks: moved(() => despeckle(fr, rgba)), smallPieces: moved(() => mergeSmall(fr, rgba)), lonePixels: moved(() => undot(fr.W, fr.H, rgba)) };
}

// no lone pixel anywhere (the look rules: flat tones carry no dots of any kind). A pixel none of whose eight neighbours
// shares its colour takes the commonest colour among its opaque neighbours (the one nearest its own lightness on a tie);
// one with no opaque neighbour at all is cleared. Repeats until none is left. Returns how many pixels changed.
function undot(W, H, rgba) {
  const L = (r, g, b) => 0.299 * r + 0.587 * g + 0.114 * b; let total = 0;
  for (let pass = 0; pass < 8; pass++) {
    const src = new Uint8ClampedArray(rgba); let n = 0;
    for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) {
      const i = y * W + x; if (!src[i * 4 + 3]) continue;
      const k = (src[i * 4] << 16) | (src[i * 4 + 1] << 8) | src[i * 4 + 2], tally = new Map(); let same = false;
      for (let dy = -1; dy <= 1 && !same; dy++) for (let dx = -1; dx <= 1; dx++) { if (!dx && !dy) continue; const X = x + dx, Y = y + dy; if (X < 0 || Y < 0 || X >= W || Y >= H) continue;
        const j = Y * W + X; if (!src[j * 4 + 3]) continue; const q = (src[j * 4] << 16) | (src[j * 4 + 1] << 8) | src[j * 4 + 2]; if (q === k) { same = true; break; } tally.set(q, (tally.get(q) || 0) + 1); }
      if (same) continue;
      if (!tally.size) { rgba[i * 4 + 3] = 0; n++; continue; }
      const own = L(src[i * 4], src[i * 4 + 1], src[i * 4 + 2]); let bq = -1, bc = -1, bd = 1e9;
      for (const [q, c] of tally) { const d = Math.abs(L((q >> 16) & 255, (q >> 8) & 255, q & 255) - own); if (c > bc || (c === bc && d < bd)) { bq = q; bc = c; bd = d; } }
      rgba[i * 4] = (bq >> 16) & 255; rgba[i * 4 + 1] = (bq >> 8) & 255; rgba[i * 4 + 2] = bq & 255; n++;
    }
    total += n; if (!n) break;
  }
  return total;
}
// the letters' ink: the darkest colour the render itself made for the material the word record names (a colour of
// this picture's own palette, on at least 6 pixels so it is a real tone of that material, not a stray); else the
// commonest rendered colour of the tags named
function inkFor(fr, rgba, word, tags) {
  if (typeof word.ink !== 'string') return inkOf(fr, rgba, tags || []);
  const gb = fr.gb, MA = fr.MA, n = new Map();
  for (let i = 0; i < fr.W * fr.H; i++) { if (!gb.a[i] || !MA[gb.mi[i]] || MA[gb.mi[i]].key !== word.ink) continue; const k = (rgba[i * 4] << 16) | (rgba[i * 4 + 1] << 8) | rgba[i * 4 + 2]; n.set(k, (n.get(k) || 0) + 1); }
  let best = null, bl = 1e9; for (const [k, c] of n) { if (c < 6) continue; const r = (k >> 16) & 255, g = (k >> 8) & 255, b = k & 255, l = 0.299 * r + 0.587 * g + 0.114 * b; if (l < bl) { bl = l; best = [r, g, b]; } }
  if (!best) throw new Error(word.id + ': the render has no ' + word.ink + ' to take the ink from');
  return best;
}
// contrast of two colours (relative luminance ratio, 1..21), recorded with the lettering
function contrast(a, b) {
  const lin = (v) => { v /= 255; return v <= 0.03928 ? v / 12.92 : Math.pow((v + 0.055) / 1.055, 2.4); };
  const Y = (c) => 0.2126 * lin(c[0]) + 0.7152 * lin(c[1]) + 0.0722 * lin(c[2]); const p = Y(a), q = Y(b);
  return +((Math.max(p, q) + 0.05) / (Math.min(p, q) + 0.05)).toFixed(1);
}

// ---- the night picture: warm window glass only. The panes are the pixels of the light pass's own window emitter
// ('win') as the exterior frame draws them; glazing bars, frames and lamp lenses are not glass and stay out. Each pane is
// painted in two or three flat steps of the light pass's warm ramp (CoastalPass.light.WARM), by the warm-glass rule the
// other Nine Mile Creek night pictures follow (the night-windows draft): d = a pixel's city-block distance to the nearest
// pixel outside its pane, D = the largest d in the pane; D = 1: one step (mid); D = 2: mid at the edge, centre inside;
// D >= 3: edge for d <= max(1, floor(D/6)), mid for the next max(1, floor(D/3)), centre for the rest. No curtains, no
// lamp lenses: the look rules keep everything but warm glass out of the night picture. A pane of one pixel, or one more
// than a tenth of whose surround is transparent (glass hanging in the air), is left unlit.
function warmGlass(fr, WARM) {
  const W = fr.W, H = fr.H, gb = fr.gb, EM = fr.mdl.EM, N = W * H, pane = new Uint8Array(N), lab = new Int32Array(N).fill(-1), out = new Uint8ClampedArray(N * 4);
  for (let i = 0; i < N; i++) if (gb.a[i] && gb.em[i] && String(EM[gb.em[i]] || '').startsWith('win')) pane[i] = 1;
  const panes = []; let lit = 0; const steps = { edge: 0, mid: 0, centre: 0 };
  for (let s = 0; s < N; s++) { if (!pane[s] || lab[s] >= 0) continue;
    const px = [s]; lab[s] = panes.length;
    for (let h = 0; h < px.length; h++) { const i = px[h], x = i % W; for (const j of [x > 0 ? i - 1 : -1, x < W - 1 ? i + 1 : -1, i - W, i + W]) if (j >= 0 && j < N && pane[j] && lab[j] < 0) { lab[j] = panes.length; px.push(j); } }
    panes.push(px); }
  const dist = new Int32Array(N);
  panes.forEach((px, id) => {
    let surround = 0, open = 0; const q = [];
    for (const i of px) { const x = i % W, y = (i / W) | 0; let edge = false;
      for (const [X, Y] of [[x - 1, y], [x + 1, y], [x, y - 1], [x, y + 1]]) { const j = Y * W + X, inside = X >= 0 && Y >= 0 && X < W && Y < H && lab[j] === id;
        if (!inside) { edge = true; surround++; if (!(X >= 0 && Y >= 0 && X < W && Y < H) || !gb.a[j]) open++; } }
      dist[i] = edge ? 1 : 0; if (edge) q.push(i); }
    if (px.length < 2 || open > surround / 10) { for (const i of px) pane[i] = 0; return; }
    for (let h = 0; h < q.length; h++) { const i = q[h], x = i % W; for (const j of [x > 0 ? i - 1 : -1, x < W - 1 ? i + 1 : -1, i - W, i + W]) if (j >= 0 && j < N && lab[j] === id && !dist[j]) { dist[j] = dist[i] + 1; q.push(j); } }
    let D = 0; for (const i of px) if (dist[i] > D) D = dist[i];
    const e = Math.max(1, Math.floor(D / 6)), m = Math.max(1, Math.floor(D / 3));
    for (const i of px) { const d = dist[i]; let k;
      if (D === 1) k = 'mid'; else if (D === 2) k = d === 1 ? 'mid' : 'centre'; else k = d <= e ? 'edge' : d <= e + m ? 'mid' : 'centre';
      const c = WARM[k === 'edge' ? 2 : k === 'mid' ? 3 : 4]; out[i * 4] = c[0]; out[i * 4 + 1] = c[1]; out[i * 4 + 2] = c[2]; out[i * 4 + 3] = 255; steps[k]++; lit++; }
  });
  // a pane pixel whose four neighbours are all one other pane colour takes it (a one-pixel centre becomes mid)
  const src = new Uint8ClampedArray(out);
  for (let i = 0; i < N; i++) { if (!src[i * 4 + 3]) continue; const x = i % W; const nb = [x > 0 ? i - 1 : -1, x < W - 1 ? i + 1 : -1, i - W, i + W];
    if (nb.some(j => j < 0 || j >= N || !src[j * 4 + 3])) continue; const v = (j) => (src[j * 4] << 16) | (src[j * 4 + 1] << 8) | src[j * 4 + 2];
    if (nb.every(j => v(j) === v(nb[0])) && v(nb[0]) !== v(i)) { out[i * 4] = src[nb[0] * 4]; out[i * 4 + 1] = src[nb[0] * 4 + 1]; out[i * 4 + 2] = src[nb[0] * 4 + 2]; } }
  return { rgba: out, lit, panes: panes.filter((px) => pane[px[0]]).length, steps };
}

// the light kinds a lamp may carry (answers rounds 5 and 6, 12-05)
const LAMP_KINDS = ['high-pressure sodium', 'metal halide', 'LED', 'fluorescent', 'incandescent', 'neon', 'navigation'];

// ---- what is baked
const SE = Math.sin(40 * Math.PI / 180);
const BUILDINGS = [
  { name: 'NmcBoatGearWholesaler', key: 'boatGearWholesaler', seller: 'seller.nmc_boat_gear_wholesaler', shell: 'NmcBuildingShells.BoatGearWholesaler (step 22)', centre: [-148.4, 235.9], widthEW: 12, depthNS: 9,
    era: 'rustic', eraNote: 'an old board-and-batten waterfront shed: a painted board under warm incandescent goosenecks',
    door: { wall: 'S', world: [-148.4, 235.9 - 4.5] } },
  { name: 'NmcFishingGearWholesaler', key: 'fishingGearWholesaler', seller: 'seller.nmc_fishing_gear_wholesaler', shell: 'NmcBuildingShells.FishingGearWholesaler (step 23)', centre: [-301, 125], widthEW: 18, depthNS: 14,
    era: 'rustic', eraNote: 'an old corrugated-iron gable warehouse by the lumber yard: a painted board under warm incandescent goosenecks',
    door: { wall: 'S', world: [-301 + 2, 125 - 7] } },
  { name: 'NmcHouse_ShoreLaneSaltbox', key: 'saleHouseSaltbox', home: 'home.nmc_shore_lane_saltbox', structure: 'structure.nmc_shore_lane_6', centre: null, widthEW: 7.2, depthNS: 10, door: { wall: 'S (deck); N (lane)' },
    era: 'rustic', eraNote: 'an old shingled fisherman\u2019s saltbox: one warm porch lamp by the deck door' },
  { name: 'NmcHouse_CentreGable', key: 'saleHouseGable', home: null, structure: 'structure.nmc_sale_house_centre_gable', centre: null, widthEW: 9, depthNS: 7, door: { wall: 'S' },
    era: 'rustic', eraNote: 'an older storey-and-a-half clapboard house: warm porch lamps at the front and back doors' },
  { name: 'NmcHouse_HipBungalow', key: 'saleHouseBungalow', home: null, structure: 'structure.nmc_sale_house_bungalow', centre: null, widthEW: 11.5, depthNS: 7.5, door: { wall: 'S' },
    era: 'mid', eraNote: 'a 1950s-60s hip-roof bungalow with a TV aerial: a house, so no sign; its porch lamp is incandescent, as a house of that age has' },
];
// [sprite name, piece, options, group, light ('indoor' | 'day'), lettering ink tags]
const PROPS = [
  ['NmcShop_TradeCounterBoatGear', 'shop_tradeCounter', { len: 2.6 }, 'fixture', 'indoor'],
  ['NmcShop_TradeCounterFishingGear', 'shop_tradeCounter', { len: 4.5, scale: true }, 'fixture', 'indoor'],
  ['NmcShop_DemoCaseLoranSounder', 'shop_demoCase', {}, 'fixture', 'indoor'],
  ['NmcShelf_Electronics', 'shop_electronicsShelf', { stocked: true }, 'goods', 'indoor'],
  ['NmcShelf_ElectronicsEmpty', 'shop_electronicsShelf', { stocked: false }, 'goods', 'indoor'],
  ['NmcShop_AntennaCableReels', 'shop_antennaReels', {}, 'fixture', 'indoor'],
  ['NmcShop_RopeCoils', 'shop_ropeCoils', {}, 'goods', 'indoor'],
  ['NmcShelf_Twine', 'shop_twineShelf', { stocked: true }, 'goods', 'indoor'],
  ['NmcShelf_TwineEmpty', 'shop_twineShelf', { stocked: false }, 'goods', 'indoor'],
  ['NmcShop_PotStack', 'shop_potStack', {}, 'goods', 'indoor'],
  ['NmcShop_FloatBins', 'shop_floatBins', {}, 'goods', 'indoor'],
  ['NmcShop_NetBales', 'shop_netBales', {}, 'goods', 'indoor'],
  ['NmcShop_OilskinRack', 'shop_oilskinRack', {}, 'goods', 'indoor'],
  ['NmcProp_ForSaleSign', 'forSaleSign', {}, 'prop', 'day', ['sign.band']],
  ['NmcProp_MovingBoxes', 'movingBoxes', {}, 'prop', 'day'],
];

function bakeAll(outFor, metas) {
  const ctx = load(), NF = ctx.NmcFishPlant, LT = typeof ctx.CoastalPass.light === 'function' ? ctx.CoastalPass.light() : ctx.CoastalPass.light;
  const DAY = { time: 14, cloud: 0.1, wind: 0.3 }, NIGHT = { time: 22.5, cloud: 0.1, wind: 0.3 };
  const sky = ctx.WeatherSky.at(DAY), night = ctx.WeatherSky.at(NIGHT), r3 = (v) => +v.toFixed(3);
  const INDOOR = [-99, 99, -99, 99, 0, 1];   // CoastalPass o.indoor: [x0, x1, y0, y1, sun factor, sky factor]
  const kitV = 'nmc-wholesale-homes-kit (base ' + ctx.NmcWHBase.VERSION + ', wholesalers ' + ctx.NmcWholesalers.VERSION + ', shop goods ' + ctx.NmcShopGoods.VERSION + ', houses ' + ctx.NmcSaleHouses.VERSION + ') through nmc-fish-plant-kit ' + NF.VERSION;
  const write = (dir, name, w, h, rgba, pvx, pvy) => { fs.mkdirSync(dir, { recursive: true }); const f = path.join(dir, name + '.png'); fs.writeFileSync(f, png(w, h, rgba));
    if (metas) fs.writeFileSync(f + '.meta', spriteMeta(readOr(f + '.meta'), name, w, h, pvx, pvy)); return f; };
  const report = [];

  for (const b of BUILDINGS) {
    const dir = outFor('building'), opts = {}, A = NF.anchors(b.key, 4, opts);
    const side = { schema: 'nmc-building-art@1', building: b.name, kit: kitV, piece: b.key, id: NF.PIECES[b.key].id, bakeSky: DAY, nightSky: NIGHT, shadowMaps: { aoRes: RES.ao, sunRes: RES.sun }, ppu: NF.PPU, dir: 4,
      centreWorld: b.centre, footprintMetres: { eastWest: b.widthEW, northSouth: b.depthNS }, seller: b.seller || null, home: b.home || null, structure: b.structure || null, shell: b.shell || null,
      frame: 'local x = -(world east offset), local y = -(world north offset); 1 m north draws sin 40 = ' + r3(SE) + ' units up the screen',
      sortPivotYOffsetUnits: r3(-b.depthNS / 2 * SE), sortNote: 'YSortSprite.SortPivotYOffset on the Shell: the front (south) wall’s foot, as the greybox shell sorts', sprites: {}, lettering: [] };
    // DAY: the exterior, cleaned, its board lettered in the darkest colour the render made for the word's ink material
    const fr = frameHi(NF, LT, b.key, Object.assign({ sky }, opts)), day = LT.relight(fr, sky, { lights: [], emit: () => 0 }); side.cleaned = { exterior: clean(fr, day) };
    for (const w of A.words || []) { const ink = inkFor(fr, day, w), board = inkOf(fr, day, [w.id]);
      side.lettering.push(Object.assign({ sprite: 'exterior' }, letter(fr, day, w, ink), { litSign: false, litBy: (A.lights || []).filter(l => /gooseneck/.test(l.fixture || '')).map(l => l.id), inkMaterial: w.ink || null, board: '#' + board.map(v => v.toString(16).padStart(2, '0')).join(''), contrast: contrast(ink, board) })); }
    const pvx = fr.cell.px / fr.W, pvy = (fr.H - fr.cell.py) / fr.H, spr = (kind, w, h, extra) => Object.assign({ file: b.name + '_' + kind + '.png', sprite: b.name + '_' + kind, w, h }, extra || {});
    const pivot = { pivotPx: [fr.cell.px, fr.cell.py], pivotUnity: [r3(pvx), r3(pvy)], worldUnits: [r3(fr.W / NF.PPU), r3(fr.H / NF.PPU)] };
    write(dir, b.name + '_exterior', fr.W, fr.H, day, pvx, pvy);
    side.sprites.exterior = spr('exterior', fr.W, fr.H, Object.assign({}, pivot, { doorPx: A.px.door || null, words: (A.words || []).map(w => ({ id: w.id, cornersPx: w.cornersPx })), lightsPx: (A.lights || []).map(l => ({ id: l.id, atPx: l.atPx })) }));
    // NIGHT: warm window glass only (warmGlass above); the lamps are recorded for the game to light, not painted
    const glow = warmGlass(fr, LT.WARM); undot(fr.W, fr.H, glow.rgba);
    write(dir, b.name + '_night', fr.W, fr.H, glow.rgba, pvx, pvy);
    side.sprites.night = spr('night', fr.W, fr.H, Object.assign({}, pivot, { litPixels: glow.lit, panes: glow.panes, steps: glow.steps,
      warmRamp: ['edge', 'mid', 'centre'].map((k, j) => ({ step: k, hex: '#' + LT.WARM[j + 2].map(v => Math.round(v).toString(16).padStart(2, '0')).join('') })),
      note: 'warm window glass only, in two or three flat steps: over the exterior from sunset to sunrise while the place is open or lived in. No lamp, sign light or light pool is painted: the game lights each lamp in lamps[]' }));
    // the building's era (round 7): rustic, mid or contemporary, decided from its own age and look; the signs and lamps follow it
    if (!['rustic', 'mid', 'contemporary'].includes(b.era)) throw new Error(b.name + ': no era');
    side.era = b.era; side.eraNote = b.eraNote;
    // no lit signs here (round 5): the wholesalers' boards are painted, lit from outside by their goosenecks, so they get no
    // glow sprite; signs: [] says so to the import
    side.litSigns = [];
    // the lamps, for the game to light: where each hangs (local metres, the sprite's px, world for the shells) and the light the
    // bake used to check them (colour, strength, reach, the point it shines from)
    side.lamps = (A.lights || []).map((l, k) => { const L = (A.lamps || [])[k] || null, at = l.at.map(r3);
      if (L && Math.abs(L.p[0] - l.at[0]) > 1e-6) throw new Error(b.name + ': lamp ' + l.id + ' and its light do not line up');
      if (!LAMP_KINDS.includes(l.kind) || !/^#[0-9a-f]{6}$/i.test(l.colour || '')) throw new Error(b.name + ': lamp ' + l.id + ' needs a light kind (' + LAMP_KINDS.join(', ') + ') and a hex colour');
      return Object.assign({ id: l.id, kind: l.kind, colour: l.colour, fixture: l.fixture || null, localMetres: at, px: l.atPx ? l.atPx.map(v => +v.toFixed(1)) : null },
        b.centre ? { world: [r3(b.centre[0] - at[0]), r3(b.centre[1] - at[1])], heightMetres: at[2] } : {},
        L ? { light: { from: L.p.map(r3), colour: L.c, intensity: L.I, radiusMetres: L.r } } : {}); });
    // round 7: a rustic building keeps old light (incandescent, or sodium on a pole) and no lit sign
    if (b.era === 'rustic' && (side.litSigns.length || side.lamps.some(l => !['incandescent', 'high-pressure sodium'].includes(l.kind))))
      throw new Error(b.name + ': a rustic building may carry only a painted board and incandescent or sodium lamps');
    // CUTAWAY: the walk-in, lit as a room (the sky's fill through the windows, no sun through a roof that is not there)
    if (b.key.startsWith('saleHouse')) {   // the bare walk-in: floors, cut walls, the stair; no furniture (for the project's own fixture sprites)
      const fb = frameHi(NF, LT, b.key, { sky, cutaway: true, furnished: false }), bare = LT.relight(fb, sky, { lights: [], emit: () => 0, indoor: INDOOR }); side.cleaned.cutawayBare = clean(fb, bare);
      const bpx = fb.cell.px / fb.W, bpy = (fb.H - fb.cell.py) / fb.H; write(dir, b.name + '_cutawayBare', fb.W, fb.H, bare, bpx, bpy);
      side.sprites.cutawayBare = spr('cutawayBare', fb.W, fb.H, { pivotPx: [fb.cell.px, fb.cell.py], pivotUnity: [r3(bpx), r3(bpy)], note: 'floors and cut walls only: use it instead of the cutaway when the rooms are furnished with fixture sprites (RoomFixturePlan)' });
    }
    const fc = frameHi(NF, LT, b.key, { sky, cutaway: true }), cut = LT.relight(fc, sky, { lights: [], emit: () => 0, indoor: INDOOR }); side.cleaned.cutaway = clean(fc, cut);
    const cpx = fc.cell.px / fc.W, cpy = (fc.H - fc.cell.py) / fc.H, Ac = NF.anchors(b.key, 4, { cutaway: true });
    write(dir, b.name + '_cutaway', fc.W, fc.H, cut, cpx, cpy);
    side.sprites.cutaway = spr('cutaway', fc.W, fc.H, { pivotPx: [fc.cell.px, fc.cell.py], pivotUnity: [r3(cpx), r3(cpy)], worldUnits: [r3(fc.W / NF.PPU), r3(fc.H / NF.PPU)], doorPx: Ac.px.door || null });
    if (A.rooms) side.rooms = A.rooms;
    side.door = Object.assign({}, b.door, b.door.world ? { world: b.door.world.map(r3), note: 'the doorway in the south wall; the shell’s DoorWorld (NmcBuildingShells) stands just inside it, in line' } : { note: 'placed by the key scene: the door anchor is local, see anchors' });
    side.anchors = { door: A.door || null, threshold: A.threshold || null, laneDoor: A.laneDoor || null, backDoor: A.backDoor || null, loading: A.loading || null, note: A.note || '' };
    const sf = path.join(dir, b.name + '.json'); fs.writeFileSync(sf, JSON.stringify(side, null, 1) + '\n'); if (metas) fs.writeFileSync(sf + '.meta', textMeta(readOr(sf + '.meta')));
    report.push(b.name + ': exterior ' + fr.W + 'x' + fr.H + ', night ' + glow.lit + ' px of glass in ' + glow.panes + ' panes, ' + side.lamps.length + ' lamps recorded, cutaway ' + fc.W + 'x' + fc.H
      + (side.lettering.length ? ', sign contrast ' + side.lettering.map(l => l.contrast).join('/') : ''));
  }

  const props = { schema: 'nmc-prop-art@1', kit: kitV, bakeSky: DAY, shadowMaps: { aoRes: RES.ao, sunRes: RES.sun }, ppu: NF.PPU, dir: 4, pivot: 'the ground centre of the piece (shopFixtures.contract.json: a bottom-centre pivot sinks a piece under the 3/4 camera)', light: { indoor: 'CoastalPass o.indoor [x0,x1,y0,y1,0,1]: sky fill, no sun', day: 'the bake sky as the buildings' }, sprites: [] };
  for (const [name, key, o, group, light, inkTags] of PROPS) {
    const fr = frameHi(NF, LT, key, Object.assign({ sky }, o)), rgba = LT.relight(fr, sky, { lights: [], emit: () => 0, indoor: light === 'indoor' ? INDOOR : null }), A = NF.anchors(key, 4, o), cleaned = clean(fr, rgba);
    const lettering = []; if (inkTags) for (const w of A.words || []) { const ink = inkFor(fr, rgba, w, inkTags), board = inkOf(fr, rgba, [w.id]);
      lettering.push(Object.assign(letter(fr, rgba, w, ink), { inkMaterial: typeof w.ink === 'string' ? w.ink : null, board: '#' + board.map(v => v.toString(16).padStart(2, '0')).join(''), contrast: contrast(ink, board) })); }
    const pvx = fr.cell.px / fr.W, pvy = (fr.H - fr.cell.py) / fr.H; write(outFor(group), name, fr.W, fr.H, rgba, pvx, pvy);
    const P = NF.PIECES[key], fp = NF.footprint(key, o)[0];
    props.sprites.push({ file: name + '.png', sprite: name, group, piece: key, id: P.id, options: o, light, w: fr.W, h: fr.H, pivotPx: [fr.cell.px, fr.cell.py], pivotUnity: [r3(pvx), r3(pvy)],
      footprintMetres: [r3(fp[1][0] - fp[0][0]), r3(fp[2][1] - fp[1][1])], cleaned, lettering, note: P.notes });
    report.push(name + ': ' + fr.W + 'x' + fr.H + (lettering.length ? ' lettered "' + lettering.map(l => l.lines.join(' / ')).join(';') + '"' : ''));
  }
  const pf = path.join(outFor('prop'), 'NmcWholesaleHomesProps.json'); fs.writeFileSync(pf, JSON.stringify(props, null, 1) + '\n'); if (metas) fs.writeFileSync(pf + '.meta', textMeta(readOr(pf + '.meta')));
  return report;
}

if (require.main === module) {
  const t0 = Date.now(), outFor = ASSETS ? (g) => DEST[g] : (() => { const d = path.resolve(OUTARG || SRC); return () => d; })();
  for (const line of bakeAll(outFor, ASSETS)) console.log(line);
  console.log('DONE in ' + ((Date.now() - t0) / 1000).toFixed(1) + ' s' + (ASSETS ? ' (into Assets, with metas)' : ' (source sprites, no metas)'));
}
module.exports = { load, bakeAll, BUILDINGS, PROPS, FONT, letter, undot, mergeSmall, warmGlass };
