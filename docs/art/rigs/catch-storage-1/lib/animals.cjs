'use strict';
/* The animals, and nothing but the animals: every picture here comes out of the two sea life rigs, cut to its own box.
     load() -> { fish(sp, size, state, row), crust(kind, row), shell(kind, lay), F, X, C, SH, CARD, scales }
   A picture is { w, h, rgba, px, py, n, key }: px,py is the rig's own ground point (or grip) measured from the box's corner, n the
   pixels it holds.  size is 0 light, 1 middle, 2 heavy, at the finfish kit's own scales. */
const path = require('path'), RIGS = path.resolve(__dirname, '..', '..');
const shellKit = require(path.join(RIGS, 'sea-life-shell-1/lib/load.cjs'));
const finKit = require(path.join(RIGS, 'sea-life-finfish-1/tools/host.cjs'));
const { scales: fishScales, today } = require(path.join(RIGS, 'sea-life-finfish-1/tools/bake.cjs'));
function crop(rgba, W, H, px, py, key) {
  let x0 = W, y0 = H, x1 = -1, y1 = -1, n = 0;
  for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) if (rgba[(y * W + x) * 4 + 3]) { n++; if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
  if (!n) throw new Error('an empty animal: ' + key);
  const w = x1 - x0 + 1, h = y1 - y0 + 1, o = new Uint8ClampedArray(w * h * 4);
  for (let y = 0; y < h; y++) o.set(rgba.subarray(((y + y0) * W + x0) * 4, ((y + y0) * W + x1 + 1) * 4), y * w * 4);
  return { w, h, rgba: o, px: px - x0, py: py - y0, n, key };
}
let G = null;
function load() {
  if (G) return G;
  const g = shellKit.load(), f = finKit.host(), F = f.FishIso2, X = f.Finfish1, A = today(), memo = new Map(), sc = {};
  const once = (k, make) => { if (!memo.has(k)) memo.set(k, make(k)); return memo.get(k); };
  const scales = (sp) => sc[sp] || (sc[sp] = fishScales(F, A, sp));
  /* `belly`: a fish lying still on its side, turned a little further so that its pale belly faces up.  The rig's own body, colours and
     pixels: only the turn is set, in the rig's own table, and put back. */
  const belly = (sp, size, row) => { const P = F.POSE.roll, was = P[0]; P[0] = { roll: row < 4 ? 1.9 : -1.9 }; try { return X.detail(row, { species: sp, anim: 'roll', frame: 0, waterZ: null, scale: scales(sp)[size] }).rgba; } finally { P[0] = was; } };
  const fish = (sp, size, state, row) => once(`${sp}.${size}.${state}.${row}`, (k) => {
    if (state === 'belly') return crop(belly(sp, size, row), X.CELL.W, X.CELL.H, F.pivot.x, F.pivot.y, k);
    const c = X.detail(row, { species: sp, [X.REST[state] ? 'rest' : 'anim']: state, frame: 0, scale: scales(sp)[size] }).rgba;
    return crop(c, X.CELL.W, X.CELL.H, F.pivot ? F.pivot.x : X.CELL.W / 2, F.pivot ? F.pivot.y : X.CELL.H / 2, k); });
  const C = g.Crustacean2, SH = g.Shellfish2;
  const crust = (kind, row) => once(`${kind}.lay.${row}`, (k) => { const c = C.render(kind, { pose: 'lay', ang: row * Math.PI / 4 }); return crop(c, C.W, C.H, C.pivot.x, C.pivot.y, k); });
  const shell = (kind, lay) => once(`${kind}.${lay}`, (k) => crop(SH.renderItem(kind, lay), 8, 8, 4, 6, k));
  return (G = { fish, crust, shell, F, X, C, SH, CARD: g.SeaLifeColours.CARD, K: g.SeaLifeColours, scales, g, f });
}
module.exports = { load, crop, RIGS };
