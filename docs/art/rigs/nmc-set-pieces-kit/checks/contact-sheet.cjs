'use strict';
/* contact-sheet.cjs — a review sheet per key scene, so the look can be judged without the editor. Node 18+, built-ins and git.
     node docs/art/rigs/nmc-set-pieces-kit/checks/contact-sheet.cjs [git ref for "before", default origin/main]
   Writes, into the kit's review folder, for the wharf and for the landing:
     <scene>-set-pieces.png   four bands, top to bottom: BEFORE on mid-grey, BEFORE on the ground tone, AFTER on mid-grey,
                              AFTER on the ground tone. Each band is the scene's set pieces by day at the facing the scene
                              places them, then the lit ones by night. BEFORE is this kit at the git ref; AFTER is the kit
                              as it stands. Twice size, whole pixels.
     <scene>-neighbours.png   the scene's pieces from the other kits, read from the shipped sheets (their south-facing
                              cell), on mid-grey above the ground tone. Not changed here; shown so the scene reads whole.   */
const fs = require('fs'), path = require('path'), vm = require('vm'), cp = require('child_process');
const PNG = require('./png.cjs');
const KIT = path.resolve(__dirname, '..'), ROOT = path.resolve(KIT, '../../../..'), OUT = path.join(KIT, 'review');
const GREY = [128, 128, 128], NIGHT = [30, 36, 48], SCALE = 2, GAP = 12;
const GROUND = { wharf: [142, 134, 112], landing: [150, 142, 120] };   // the apron's gravel; the landing's shingle
const libs = ['lib/weatherSky.js', 'lib/coastalPass.js'].map(f => fs.readFileSync(path.join(KIT, f), 'utf8'));
function kit(source) { const c = vm.createContext({ console }); for (const l of libs) vm.runInContext(l, c); vm.runInContext(source, c); return c; }
const ref = process.argv[2] || 'origin/main';
const AFTER = kit(fs.readFileSync(path.join(KIT, 'nmcSetPieces.js'), 'utf8'));
const BEFORE = kit(cp.execFileSync('git', ['show', ref + ':docs/art/rigs/nmc-set-pieces-kit/nmcSetPieces.js'], { cwd: ROOT, maxBuffer: 1 << 26 }).toString('utf8'));
const today = JSON.parse(fs.readFileSync(path.join(ROOT, 'Assets/_Project/Art/Sprites/NineMileCreek/SetPieces/nmcSetPieces.today.json'), 'utf8'));
const opt = key => { const p = today.pieces.find(q => q.key === key); return p ? p.options : {}; };
// [piece, facing in the scene, shown by night too]
const SCENES = {
  wharf: { set: [['officeTrailer', 4, true], ['fishMarket', 4, true], ['restaurant', 0, true], ['wharfCrane', 4], ['harbourLight', 4, true], ['landingPad', 4]],
    neighbours: ['Buildings/NineMileCreek/NmcWharf_cold_store', 'Buildings/NineMileCreek/NmcWharf_shed_leo', 'Buildings/NineMileCreek/NmcWharf_shed_marie', 'Buildings/NineMileCreek/NmcWharf_shed_yvette',
      'Buildings/NineMileCreek/NmcWharf_shed_ross', 'Buildings/NineMileCreek/NmcWharf_bait_shed', 'Buildings/NineMileCreek/NmcWharf_trap_store',
      'NineMileCreek/FuelStop/SetPiece_dumpster', 'NineMileCreek/FuelStop/SetPiece_picnic', 'NineMileCreek/FuelStop/SetPiece_iceBox', 'NineMileCreek/FuelStop/SetPiece_bin', 'NineMileCreek/FuelStop/SetPiece_lampPole',
      'Wharf/Decor/trapStack', 'Wharf/Decor/buoyRack', 'Wharf/Decor/bushelBaskets', 'Wharf/Decor/iceChest', 'Wharf/Decor/netPile', 'Wharf/Decor/noticeBoard', 'Wharf/Decor/ringStation', 'Wharf/Decor/toteStack', 'Wharf/Decor/wheelbarrow'] },
  landing: { set: [['crossingBoard', 3], ['crossingBoard', 4], ['lifeRingPost', 3], ['lifeRingPost', 4], ['bench', 4], ['barStake', 0]], neighbours: [] },
};
const crop = r => { let x0 = r.w, y0 = r.h, x1 = -1, y1 = -1; for (let y = 0; y < r.h; y++) for (let x = 0; x < r.w; x++) if (r.rgba[(y * r.w + x) * 4 + 3]) { x0 = Math.min(x0, x); y0 = Math.min(y0, y); x1 = Math.max(x1, x); y1 = Math.max(y1, y); }
  return { src: r, x0, y0, w: x1 - x0 + 1, h: y1 - y0 + 1 }; };
function band(C, set) { const day = C.WeatherSky.at(today.bake.sky), night = C.WeatherSky.at({ time: 22.5, cloud: 0.05 }), SP = C.NmcSetPieces;
  return set.map(([k, d]) => ({ c: crop(SP.render(k, d, Object.assign({ sky: day, lit: 0 }, opt(k)))) }))
    .concat(set.filter(s => s[2]).map(([k, d]) => ({ c: crop(SP.render(k, d, Object.assign({ sky: night, lit: 1 }, opt(k)))), night: true }))); }
function sheet(bands) {   // bands: [{items:[{c,night}], back:[r,g,b]}]
  const widths = bands.map(b => b.items.reduce((a, i) => a + i.c.w * SCALE + GAP, GAP)), heights = bands.map(b => Math.max(...b.items.map(i => i.c.h)) * SCALE + 2 * GAP);
  const W = Math.max(...widths), H = heights.reduce((a, b) => a + b, 0), img = new Uint8Array(W * H * 4); let oy = 0;
  bands.forEach((b, n) => { let ox = GAP;
    for (let y = oy; y < oy + heights[n]; y++) for (let x = 0; x < W; x++) { const d = (y * W + x) * 4; img[d] = b.back[0]; img[d + 1] = b.back[1]; img[d + 2] = b.back[2]; img[d + 3] = 255; }
    for (const it of b.items) { const c = it.c, w = c.w * SCALE, h = c.h * SCALE, top = oy + heights[n] - GAP - h;
      if (it.night) for (let y = oy; y < oy + heights[n]; y++) for (let x = ox - GAP / 2; x < ox + w + GAP / 2; x++) { const d = (y * W + x) * 4; img[d] = NIGHT[0]; img[d + 1] = NIGHT[1]; img[d + 2] = NIGHT[2]; }
      for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const s = ((c.y0 + (y / SCALE | 0)) * c.src.w + c.x0 + (x / SCALE | 0)) * 4; if (!c.src.rgba[s + 3]) continue; const d = ((top + y) * W + ox + x) * 4; img[d] = c.src.rgba[s]; img[d + 1] = c.src.rgba[s + 1]; img[d + 2] = c.src.rgba[s + 2]; }
      ox += w + GAP; }
    oy += heights[n]; });
  return { img, W, H };
}
function shipped(name) {   // the south-facing cell of a shipped sheet
  const file = path.join(ROOT, 'Assets/_Project/Art/Sprites', name), d = PNG.decode(fs.readFileSync(file + '.png'));
  let cols = 8, rows = 1; if (fs.existsSync(file + '.json')) { const j = JSON.parse(fs.readFileSync(file + '.json', 'utf8')); if (j.cols) { cols = j.cols; rows = j.rows; } }
  if (d.w % cols) { cols = 1; } const cw = d.w / cols, ch = d.h / rows, cell = cols === 1 ? 0 : 4, cx = (cell % cols) * cw, cy = Math.floor(cell / cols) * ch, r = { w: cw, h: ch, rgba: new Uint8Array(cw * ch * 4) };
  for (let y = 0; y < ch; y++) r.rgba.set(d.rgba.subarray(((cy + y) * d.w + cx) * 4, ((cy + y) * d.w + cx + cw) * 4), y * cw * 4);
  return { c: crop(r) };
}
fs.mkdirSync(OUT, { recursive: true });
for (const [name, S] of Object.entries(SCENES)) {
  const b = band(BEFORE, S.set), a = band(AFTER, S.set), g = GROUND[name];
  const s = sheet([{ items: b, back: GREY }, { items: b, back: g }, { items: a, back: GREY }, { items: a, back: g }]);
  fs.writeFileSync(path.join(OUT, name + '-set-pieces.png'), PNG.encode(s.img, s.W, s.H)); console.log('WROTE review/' + name + '-set-pieces.png ' + s.W + 'x' + s.H);
  if (S.neighbours.length) { const items = S.neighbours.map(shipped), n = sheet([{ items, back: GREY }, { items, back: g }]);
    fs.writeFileSync(path.join(OUT, name + '-neighbours.png'), PNG.encode(n.img, n.W, n.H)); console.log('WROTE review/' + name + '-neighbours.png ' + n.W + 'x' + n.H); }
}
