'use strict';
/* Bakes the laid-flat hand tools from handToolsFlatRig.js (on deck-loop-kit/Art/isoSolid.js):
     sheets/<file>.png    one row of eight cells, dir 0..7 = bearing 0, 45, .. 315 of the working end
     sheets/<file>.json   the sidecar: id, the item it shows, cell, pivot (the middle), true size
     contact/*.png        the sheets on a deck and on the ground beside the standing fisher, 1x and 4x,
                          and a 4x copy with each cell's pivot marked
   Same input, same bytes: nothing here is random.

     node docs/art/rigs/hand-tools-flat-kit/bake.cjs           write everything
     node docs/art/rigs/hand-tools-flat-kit/bake.cjs --check   write nothing; exit 1 if a sheet differs */
const fs = require('fs'), path = require('path'), vm = require('vm');
const KIT = __dirname, ROOT = path.resolve(KIT, '..', '..', '..', '..');
const PNG = require(path.join(ROOT, 'tools', 'flat-tones', 'png.cjs'));
const CHECK = process.argv.includes('--check');
const FISHER = path.join(ROOT, 'Assets/_Project/Art/Characters/Iso/Fisher_idle.png');   // 64 x 92 cells, pivot (32, 82)

function host() {
  const ctx = { console }; ctx.globalThis = ctx; vm.createContext(ctx);
  for (const f of ['../deck-loop-kit/Art/isoSolid.js', 'handToolsFlatRig.js'])
    vm.runInContext(fs.readFileSync(path.join(KIT, f), 'utf8'), ctx, { filename: f });
  return ctx.HandToolsFlat;
}

const BEARINGS = [0, 45, 90, 135, 180, 225, 270, 315];
function sidecar(T, id) {
  const d = T.describe(id), W = d.cell.W, H = d.cell.H;
  return {
    id, forItem: d.item, sheet: d.file + '.png', pixelsPerUnit: T.PX_PER_M,
    cell: { w: W, h: H }, facings: T.FACINGS,
    facingOrder: `left to right, dir 0..7 = compass bearing ${BEARINGS.join(', ')} of the ${d.end}, clockwise from north (up the screen)`,
    pivotPx: { x: d.pivot.x, y: d.pivot.y, from: 'the top-left corner of each cell' },
    pivotUnity: { x: d.pivot.x / W, y: (H - d.pivot.y) / H },
    pivotIs: 'the ground under the middle of the ' + (d.end === 'mouth' || d.end === 'handles' ? 'body' : 'tool'),
    lies: 'on the deck sole or the ground (z = 0); Y-sort by the pivot',
    sizeM: d.sizeM,
    source: 'docs/art/rigs/hand-tools-flat-kit/handToolsFlatRig.js',
  };
}

// ---- a tiny RGBA canvas for the contact sheets --------------------------------------------------
function canvas(W, H, rgb) {
  const px = new Uint8ClampedArray(W * H * 4);
  for (let i = 0; i < W * H; i++) { px[i * 4] = rgb[0]; px[i * 4 + 1] = rgb[1]; px[i * 4 + 2] = rgb[2]; px[i * 4 + 3] = 255; }
  return { W, H, px };
}
function fill(cv, x0, y0, w, h, rgb) {
  for (let y = Math.max(0, y0); y < Math.min(cv.H, y0 + h); y++) for (let x = Math.max(0, x0); x < Math.min(cv.W, x0 + w); x++) {
    const i = (y * cv.W + x) * 4; cv.px[i] = rgb[0]; cv.px[i + 1] = rgb[1]; cv.px[i + 2] = rgb[2]; cv.px[i + 3] = 255;
  }
}
function blit(cv, src, sw, sx, sy, w, h, dx, dy) {   // binary alpha over
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) {
    const s = ((sy + y) * sw + sx + x) * 4; if (src[s + 3] < 128) continue;
    const X = dx + x, Y = dy + y; if (X < 0 || Y < 0 || X >= cv.W || Y >= cv.H) continue;
    const d = (Y * cv.W + X) * 4; cv.px[d] = src[s]; cv.px[d + 1] = src[s + 1]; cv.px[d + 2] = src[s + 2]; cv.px[d + 3] = 255;
  }
}
function scale(cv, k) {
  const out = canvas(cv.W * k, cv.H * k, [0, 0, 0]);
  for (let y = 0; y < out.H; y++) for (let x = 0; x < out.W; x++) {
    const s = (((y / k) | 0) * cv.W + ((x / k) | 0)) * 4, d = (y * out.W + x) * 4;
    out.px[d] = cv.px[s]; out.px[d + 1] = cv.px[s + 1]; out.px[d + 2] = cv.px[s + 2]; out.px[d + 3] = 255;
  }
  return out;
}
const hex = (h) => [parseInt(h.slice(1, 3), 16), parseInt(h.slice(3, 5), 16), parseInt(h.slice(5, 7), 16)];
// backdrops for review only, never shipped: weathered deck planks (0.19 m) and dry clam-flat sand
const DECK = { plank: hex('#94865f'), seam: hex('#80734f') }, SAND = { base: hex('#a99572') };   // capeIslanderIsoRig WOOD sole steps

function panel(T, ids, sheets, ground, fisher) {
  const GAP = 4, LEFT = 72, rows = ids.map((id) => sheets[id]);
  const W = LEFT + Math.max(...rows.map((s) => s.W + GAP * 7)) + GAP, H = rows.reduce((a, s) => a + s.H + 6, 6);
  const cv = canvas(W, H, ground ? SAND.base : DECK.plank);
  if (!ground) for (let y = 0; y < H; y += 6) fill(cv, 0, y + 5, W, 1, DECK.seam);
  if (fisher) blit(cv, fisher.rgba, fisher.w, 0, 4 * 92, 64, 92, 4, 6);   // facing the camera (dir 4, frame 0)
  const pivots = []; let y = 6;
  for (let r = 0; r < ids.length; r++) {
    const s = rows[r], cw = s.W / T.FACINGS;
    for (let k = 0; k < T.FACINGS; k++) {
      const x = LEFT + k * (cw + GAP);
      blit(cv, s.rgba, s.W, k * cw, 0, cw, s.H, x, y);
      pivots.push([x + cw / 2, y + s.H / 2, x, y, cw, s.H]);
    }
    y += s.H + 6;
  }
  return { cv, pivots };
}
function markPivots(cv4, pivots) {   // 4x: the cell's frame in a faint line, its pivot as a cross
  const mark = hex('#ff2bd6'), frame = hex('#3cc8ff');
  for (const [px, py, x, y, w, h] of pivots) {
    for (let i = 0; i < w * 4; i++) { fill(cv4, x * 4 + i, y * 4, 1, 1, frame); fill(cv4, x * 4 + i, (y + h) * 4 - 1, 1, 1, frame); }
    for (let i = 0; i < h * 4; i++) { fill(cv4, x * 4, y * 4 + i, 1, 1, frame); fill(cv4, (x + w) * 4 - 1, y * 4 + i, 1, 1, frame); }
    fill(cv4, px * 4 - 6, py * 4 - 1, 12, 2, mark); fill(cv4, px * 4 - 1, py * 4 - 6, 2, 12, mark);
  }
}

function main() {
  const T = host(), ids = Object.keys(T.ENTITIES);
  const sheetDir = path.join(KIT, 'sheets'), contactDir = path.join(KIT, 'contact');
  if (!CHECK) { fs.mkdirSync(sheetDir, { recursive: true }); fs.mkdirSync(contactDir, { recursive: true }); }
  const sheets = {}; let differ = 0;
  for (const id of ids) {
    const s = T.sheet(id), file = T.ENTITIES[id].file, png = path.join(sheetDir, file + '.png');
    sheets[id] = s;
    const side = JSON.stringify(sidecar(T, id), null, 2) + '\n';
    if (CHECK) {
      const old = fs.existsSync(png) ? PNG.decode(fs.readFileSync(png)) : null;
      const same = old && old.w === s.W && old.h === s.H && Buffer.compare(Buffer.from(old.rgba), Buffer.from(s.rgba)) === 0;
      const sideSame = fs.existsSync(png.replace(/\.png$/, '.json')) && fs.readFileSync(png.replace(/\.png$/, '.json'), 'utf8') === side;
      if (!same || !sideSame) { console.log(`DIFFERS ${file}${same ? ' (sidecar)' : ''}`); differ++; }
      continue;
    }
    fs.writeFileSync(png, PNG.encode(s.W, s.H, s.rgba));
    fs.writeFileSync(png.replace(/\.png$/, '.json'), side);
    console.log(`wrote sheets/${file}.png  ${s.W}x${s.H}`);
  }
  if (CHECK) { console.log(differ ? `${differ} differ` : 'all sheets match'); process.exit(differ ? 1 : 0); }

  let fisher = null;
  try { const b = fs.readFileSync(FISHER); if (b[0] === 0x89) fisher = PNG.decode(b); } catch (e) { /* not pulled from LFS */ }
  if (!fisher) console.log('note: Fisher_idle.png is not pulled from LFS; the contact sheets go without the fisher');
  const deck = panel(T, ids, sheets, false, fisher), ground = panel(T, ids, sheets, true, fisher);
  const both = canvas(deck.cv.W + ground.cv.W, Math.max(deck.cv.H, ground.cv.H), [0, 0, 0]);
  blit(both, deck.cv.px, deck.cv.W, 0, 0, deck.cv.W, deck.cv.H, 0, 0);
  blit(both, ground.cv.px, ground.cv.W, 0, 0, ground.cv.W, ground.cv.H, deck.cv.W, 0);
  const out = (name, cv) => { fs.writeFileSync(path.join(contactDir, name), PNG.encode(cv.W, cv.H, cv.px)); console.log(`wrote contact/${name}  ${cv.W}x${cv.H}`); };
  out('laid_tools_1x.png', both);
  out('laid_tools_deck_4x.png', scale(deck.cv, 4));
  out('laid_tools_ground_4x.png', scale(ground.cv, 4));
  const piv = scale(deck.cv, 4); markPivots(piv, deck.pivots); out('laid_tools_pivots_4x.png', piv);
}
main();
