'use strict';
/* bake.cjs: the room pictures for the three Nine Mile Creek houses for sale, drawn the way main's cottage rooms are.

     node docs/art/rigs/nmc-sale-house-rooms/bake.cjs           -> sprites/ beside this file: one sheet per box, one sidecar per house
     node docs/art/rigs/nmc-sale-house-rooms/bake.cjs <outDir>  -> the same, into a scratch folder

   Node 18+, built-ins only. The rooms are main's own room rig, run headless exactly as the editor's Bake Interiors runs
   it: the chain interiorPropRig -> the houses kit's coastalPass -> buildingLifecycleRig -> houseIsoRig -> interiorIsoRig,
   InteriorIso.render(dir, options) for the eight facings, cell i = render((8 - i) % 8), each cell cropped to the union of
   the eight renders plus one pixel, the pivot the floor centre. Flat tones are the rig's own (FLAT_TONES): no dither,
   no dots, no keyline. The furniture is main's furniture (PropIso, the one catalogue every room is furnished from); this
   kit adds none.

   What this kit adds is each house's floor plan (plans/*.json: the footprint, the rooms, the partitions with their
   doorways, the stair, and which piece stands against which wall). The shared cottage pass draws one fixed plan for
   every cottage, so the bake hands it this house's plan instead. It does that at load time, in memory, with three
   small text replacements in the houses kit's coastalPass.js (PATCHES below): each is checked to match exactly once,
   and without a plan the pass runs exactly as before. No shared file is changed on disk. */
const fs = require('fs'), path = require('path'), vm = require('vm');
const HERE = __dirname, ROOT = path.resolve(HERE, '..', '..', '..', '..');
const PNG = require(path.join(ROOT, 'tools/flat-tones/png.cjs'));
const OUT = process.argv[2] ? path.resolve(process.argv[2]) : path.join(HERE, 'sprites');
const CP_FILE = 'docs/art/rigs/village-return/houses-kit/Art/coastalPass.js';
const CHAIN = ['docs/art/rigs/interiorPropRig.js', CP_FILE, 'docs/art/rigs/building-lifecycle-kit/buildingLifecycleRig.js',
  'docs/art/rigs/village-return/houses-kit/Art/houseIsoRig.js', 'docs/art/rigs/village-return/houses-kit/Art/interiorIsoRig.js'];
const PATCHES = [
  ['plan=cottagePlan(b),out=[];', 'plan=(opts&&opts.nmcPlan)?opts.nmcPlan(b):cottagePlan(b),out=[];', 'the house\'s own plan, when one is given'],
  ["const bands=b.storey==='upper'?", "const bands=(opts&&opts.nmcPlan&&plan.floors)||(b.storey==='upper'?", 'its floors, one band per room'],
  ["[[-hl,0,'tile'],[0,hl,'oak']];", "[[-hl,0,'tile'],[0,hl,'oak']]);", '(closing the bracket the line above opens)'],
  ['for(const [ya,yb,pal]of bands)for(const r of minus({x0:-hw,x1:hw,y0:ya,y1:yb},', 'for(const [ya,yb,pal,xa,xb]of bands)for(const r of minus({x0:xa!=null?xa:-hw,x1:xb!=null?xb:hw,y0:ya,y1:yb},', 'a band may stop short of the side walls'],
  ["carpet(out,.45,hw-.4,hl-2.75,hl-1.85,.013,'red','floor');", "if(!(opts&&opts.nmcPlan))carpet(out,.45,hw-.4,hl-2.75,hl-1.85,.013,'red','floor');else for(const c of plan.carpets||[])carpet(out,c.x0,c.x1,c.y0,c.y1,.013,c.col,'floor');", 'its carpets where the plan lays them (the fixed front-room carpet only in the fixed plan)'],
];
const KIND = { range: 'Stove', stove: 'Stove', wetSink: 'KitchenSink', sink: 'KitchenSink', counter: 'PrepCounter', fridge: 'Fridge', icebox: 'Fridge',
  tub: 'Bath', shower: 'Shower', toilet: 'Toilet', washstand: 'BathroomSink', vanity: 'BathroomSink' };
const WALL = { '-x': 'Right', '+x': 'Left', '-y': 'Back', '+y': 'Front' };
const r3 = v => Math.round(v * 1000) / 1000;

function host() {
  const ctx = { console }; ctx.globalThis = ctx; vm.createContext(ctx);
  for (const f of CHAIN) {
    let src = fs.readFileSync(path.join(ROOT, f), 'utf8');
    if (f === CP_FILE) for (const [a, b, why] of PATCHES) { const n = src.split(a).length - 1; if (n !== 1) throw new Error(`patch "${why}" matches ${n} times in ${f}`); src = src.replace(a, b); }
    vm.runInContext(src, ctx, { filename: f });
  }
  vm.runInContext(fs.readFileSync(path.join(HERE, 'lib/roomPlan.js'), 'utf8'), ctx, { filename: 'roomPlan.js' });
  vm.runInContext('globalThis.__NMC={boxes:[]};', ctx);
  return ctx;
}

// the box's rig options: its own type (the plan's footprint, exactly), the plan, one storey's worth of dials
function optionsJs(ctx, box, i) {
  const base = box.rig.type || 'cottage', tk = 'nmc_' + box.key;
  vm.runInContext(`InteriorIso.TYPES[${JSON.stringify(tk)}]=Object.assign({},InteriorIso.TYPES[${JSON.stringify(base)}],{Wd:[${box.footprint.Wd},0],Ln:[${box.footprint.Ln},0]});`, ctx);
  const o = Object.assign({ type: tk, storey: 'ground', size: 0, hearth: false, beams: false, dividers: 0, stairs: 'none', coastalStoreys: box.storeys || 1 },
    box.rig, { type: tk });
  if (box.doorWall === '+x') o.shell = { shape: 'gable', porch: 'none' };   // the shell's entrance rule puts a porchless gable's door on +X
  return `Object.assign(${JSON.stringify(o)},{nmcPlan:b=>NmcRoomPlan.build(__NMC.boxes[${i}],b)})`;
}

// no lone pixel (the 12-05 ruling: no dots of any kind): an opaque pixel none of whose eight opaque neighbours shares its
// colour takes the commonest colour among them, a few passes until none is left. Coverage never moves.
function undot(img, W, H) {
  let total = 0;
  for (let pass = 0; pass < 6; pass++) { const src = Uint8ClampedArray.from(img); let n = 0;
    for (let y = 1; y < H - 1; y++) for (let x = 1; x < W - 1; x++) { const i = (y * W + x) * 4; if (!src[i + 3]) continue;
      const c = (src[i] << 16) | (src[i + 1] << 8) | src[i + 2], tally = new Map(); let alone = true, any = false;
      for (let dy = -1; dy <= 1 && alone; dy++) for (let dx = -1; dx <= 1; dx++) { if (!dx && !dy) continue; const j = ((y + dy) * W + x + dx) * 4; if (!src[j + 3]) continue; any = true;
        const q = (src[j] << 16) | (src[j + 1] << 8) | src[j + 2]; if (q === c) { alone = false; break; } tally.set(q, (tally.get(q) || 0) + 1); }
      if (!alone || !any) continue; let bq = 0, bn = -1; for (const [q, k] of tally) if (k > bn) { bn = k; bq = q; }
      img[i] = bq >> 16 & 255; img[i + 1] = bq >> 8 & 255; img[i + 2] = bq & 255; n++; }
    total += n; if (!n) break; }
  return total;
}

function bakeBox(ctx, box, i) {
  vm.runInContext(`__NMC.boxes[${i}]=${JSON.stringify(box)};`, ctx);
  const oj = optionsJs(ctx, box, i), W = ctx.InteriorIso.W, H = ctx.InteriorIso.H, imgs = [], lone = [];
  let x0 = W, y0 = H, x1 = -1, y1 = -1;
  for (let c = 0; c < 8; c++) {
    const dir = (8 - c) % 8, img = Uint8ClampedArray.from(vm.runInContext(`InteriorIso.render(${dir},${oj})`, ctx)); lone.push(undot(img, W, H)); imgs.push(img);
    for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) if (img[(y * W + x) * 4 + 3]) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
  }
  const cropX = Math.max(0, x0 - 1), cropY = Math.max(0, y0 - 1), cellW = Math.min(W, x1 + 2) - cropX, cellH = Math.min(H, y1 + 2) - cropY;
  const cols = Math.max(1, Math.min(8, Math.floor(2048 / cellW))), rows = Math.ceil(8 / cols), sw = cols * cellW, sh = rows * cellH, rgba = new Uint8ClampedArray(sw * sh * 4);
  const cells = [], pv = ctx.InteriorIso.pivot || { x: 590, y: 560 };
  const plan = JSON.parse(vm.runInContext('JSON.stringify(NmcRoomPlan.last)', ctx));
  const r0 = JSON.parse(vm.runInContext(`JSON.stringify(InteriorIso.dims(${oj}))`, ctx));
  for (let c = 0; c < 8; c++) {
    const col = c % cols, row = (c / cols) | 0, img = imgs[c], dir = (8 - c) % 8;
    for (let y = 0; y < cellH; y++) { const s = ((cropY + y) * W + cropX) * 4, d = ((row * cellH + y) * sw + col * cellW) * 4; rgba.set(img.subarray(s, s + cellW * 4), d); }
    const a = JSON.parse(vm.runInContext(`JSON.stringify(InteriorIso.anchors(${dir},${oj}))`, ctx));
    const pj = (p) => { const v = JSON.parse(vm.runInContext(`JSON.stringify(InteriorIso.project(${dir},${JSON.stringify(p)}))`, ctx)); return [v.x != null ? v.x : v[0], v.y != null ? v.y : v[1]]; };
    const o0 = pj([0, 0, 0]), oo = pj([box.offset[0], box.offset[1], 0]), hw = r0.Wd / 2, hl = r0.Ln / 2;
    const dm = box.doorWall === '+x' ? [hw, 0, 0] : [0, hl, 0], dp = pj(dm);   // the outside doorway's threshold, from the plan (the rig's anchor assumes the +Y door)
    const roomsPx = {};   // each room's floor, up to the partition cut (1.15 m), as a box in cell px: hit areas, review crops
    for (const q of box.rooms) { const pts = []; for (const x of q.x) for (const y of q.y) for (const z of [0, 1.15]) pts.push(pj([x, y, z]));
      roomsPx[q.id] = [r3(Math.min(...pts.map(v => v[0])) - cropX), r3(Math.min(...pts.map(v => v[1])) - cropY), r3(Math.max(...pts.map(v => v[0])) - cropX), r3(Math.max(...pts.map(v => v[1])) - cropY)]; }
    cells.push({ cell: c, dir, roomsPx, rect: [col * cellW, row * cellH, cellW, cellH], doorPx: [r3(dp[0] - cropX), r3(dp[1] - cropY)], rigDoorAnchorPx: a.door && box.doorWall !== '+x' ? [r3(a.door.x - cropX), r3(a.door.y - cropY)] : null,
      floorPx: a.floor ? [r3(a.floor.x - cropX), r3(a.floor.y - cropY)] : null, offsetPx: [r3(oo[0] - o0[0]), r3(oo[1] - o0[1])] });
  }
  return { lone, rgba, sw, sh, cols, rows, cellW, cellH, cropX, cropY, pivot: [pv.x - cropX, pv.y - cropY], cells, plan, dims: JSON.parse(vm.runInContext(`JSON.stringify(InteriorIso.dims(${oj}))`, ctx)) };
}

function main() {
  const t0 = Date.now(), ctx = host(); fs.mkdirSync(OUT, { recursive: true });
  const P = ctx.PropIso, plans = fs.readdirSync(path.join(HERE, 'plans')).filter(f => f.endsWith('.json')).sort();
  let n = 0;
  for (const pf of plans) {
    const house = JSON.parse(fs.readFileSync(path.join(HERE, 'plans', pf), 'utf8')), side = {
      schema: 'nmc-sale-house-room-art@1', id: house.id, structure: house.structure, home: house.home, name: house.name, era: house.era, plan: 'plans/' + pf,
      rig: { chain: CHAIN, loadTimePatches: PATCHES.map(p => p[2]), facings: 8, ppu: 32, cellOrder: 'cell i shows dir (8 - i) % 8, as InteriorRigBaker packs it', crop: 'the union of the eight renders plus 1 px' },
      pivotNote: 'pivotPx is the FLOOR CENTRE in cropped-cell px from the cell top-left; Unity pivot = (pivotX / cellW, (cellH - pivotY) / cellH), as Interiors.json', boxes: [] };
    for (const box of house.boxes) {
      const i = n++, r = bakeBox(ctx, box, i), name = 'Interior_' + box.key.replace(/^nmc/, 'nmc');
      fs.writeFileSync(path.join(OUT, name + '.png'), PNG.encode(r.sw, r.sh, r.rgba));
      const props = r.plan.props.map(p => ({ id: p.id, prop: p.name, era: (P.PROPS[p.name] || {}).era || 'any', room: p.room, x: r3(p.x), y: r3(p.y), face: p.face,
        size: [r3(p.rect.x1 - p.rect.x0), r3(p.rect.y1 - p.rect.y0), r3(p.height)], options: p.options }));
      const stations = [];
      for (const f of box.furniture || []) { const p = r.plan.props.find(q => q.id === f.id); if (!p || !KIND[p.name]) continue;
        stations.push({ kind: KIND[p.name], prop: p.name, room: p.room, at: [r3(p.x), r3(p.y)], wall: f.wall ? WALL[f.wall] : null, footprint: [r3(p.rect.x1 - p.rect.x0), r3(p.rect.y1 - p.rect.y0)] }); }
      side.boxes.push({ key: box.key, label: box.label, sheet: name + '.png', w: r.sw, h: r.sh, cols: r.cols, rows: r.rows, cellW: r.cellW, cellH: r.cellH, cropX: r.cropX, cropY: r.cropY,
        pivotPx: r.pivot, pivotUnity: [r3(r.pivot[0] / r.cellW), r3((r.cellH - r.pivot[1]) / r.cellH)], footprintMetres: box.footprint, dims: r.dims, offsetMetres: box.offset,
        offsetNote: box.offset[0] || box.offset[1] ? 'this box stands at offsetMetres from the house frame\'s origin; per cell, offsetPx is where its pivot falls from the first box\'s pivot' : undefined,
        doorMetres: box.doorWall === '+x' ? [r3(r.dims.Wd / 2), 0] : [0, r3(r.dims.Ln / 2)], cells: r.cells, rooms: box.rooms.map(q => ({ id: q.id, kind: q.kind, name: q.name, need: q.need || null, x: q.x, y: q.y, floor: q.floor })),
        partitions: r.plan.blockers.filter(q => q.kind === 'partition').map(q => [r3(q.x0), r3(q.x1), r3(q.y0), r3(q.y1)]), doorways: r.plan.routes.map(q => Object.assign({}, q, { x0: r3(q.x0), x1: r3(q.x1), y0: r3(q.y0), y1: r3(q.y1) })),
        stair: r.plan.stair ? { x0: r3(r.plan.stair.x0), x1: r3(r.plan.stair.x1), y0: r3(r.plan.stair.y0), y1: r3(r.plan.stair.y1), steps: r.plan.stair.steps, ascending: r.plan.stair.ascending } : null,
        furniture: props, carpets: (r.plan.carpets || []).map(c => ({ id: c.id, room: c.room, colour: c.col, x: [r3(c.x0), r3(c.x1)], y: [r3(c.y0), r3(c.y1)], drawnBy: 'CoastalPass cottage carpet' })), stations, warnings: r.plan.warnings, lonePixelsCleared: r.lone });
      console.log(`${name}: ${r.sw}x${r.sh} (${r.cols}x${r.rows} of ${r.cellW}x${r.cellH}), ${props.length} pieces${r.plan.warnings.length ? ', WARN ' + r.plan.warnings.join('; ') : ''}`);
    }
    const need = ['kitchen', 'bathroom', 'bedroom', 'main room'], have = new Set(side.boxes.flatMap(b => b.rooms.map(q => q.need)).filter(Boolean));
    side.required = need.map(k => ({ room: k, present: have.has(k) }));
    if (need.some(k => !have.has(k))) throw new Error(house.id + ' lacks ' + need.filter(k => !have.has(k)).join(', '));
    side.furnitureAdded = [];
    fs.writeFileSync(path.join(OUT, path.basename(pf, '.json').replace(/(^|_)([a-z])/g, (m, a, c) => c.toUpperCase()).replace(/^/, 'NmcRooms_') + '.json'), JSON.stringify(side, null, 1) + '\n');
  }
  console.log(`DONE in ${((Date.now() - t0) / 1000).toFixed(1)} s`);
}
if (require.main === module) main();
module.exports = { host, bakeBox, PATCHES, CHAIN };
