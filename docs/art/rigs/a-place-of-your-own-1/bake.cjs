'use strict';
/* bake.cjs: the picture sheets the game can take in, with manifest.json beside them.   node bake.cjs [name part ...]
   Each sheet: eight equal cells, four across and two down, cell k facing 45 k degrees clockwise from north (cell 4 faces the player); a round piece has one cell.
   Every sheet of one piece has the same cell and the same pivot, so one state can take another's place without a jump. Beside each colour sheet:
   _emit.png the night light (one byte: source * 32 + strength 0..31; source 1 a window, 5 a lamp or fire), only where something shines;
   _snow.png the snow byte of the house snow sheets (top two bits the tone, the low six the cover at which the pixel turns white). */
const fs = require('fs'), path = require('path'), K = require('./lib/kit.cjs'), { H } = K, R = require('./lib/room.cjs'); require('./lib/yard.cjs');
const OUT = path.join(__dirname, 'sheets'), P = ['sea', 'red', 'blue', 'yellow'];
const LIST = [
  { piece: 'camper', file: 'Camper', states: [['rundown', { look: 'rundown' }], ['clean', { look: 'clean' }]].concat(P.map(p => ['painted_' + p, { look: 'painted', paint: p }]), P.map(p => ['home_' + p, { look: 'home', paint: p }])) },
  { piece: 'camperRoom', file: 'CamperRoom', inside: true, states: [['musty', { look: 'musty' }], ['swept', { look: 'swept' }], ['warm', { look: 'warm' }], ['warm_lit', { look: 'warm', fire: 1 }]] },
  { piece: 'fishRack', file: 'FishRack', states: ['empty', 'fresh', 'half', 'dry'].map(f => [f, { fill: f }]) },
  { piece: 'workBench', file: 'WorkBench', states: [['', {}]] }, { piece: 'crateBarrel', file: 'CrateBarrel', states: [['', {}]] }, { piece: 'rainBarrel', file: 'RainBarrel', states: [['', {}]] },
  { piece: 'woodPile', file: 'WoodPile', states: [0, 1, 2, 3].map(f => ['fill' + f, { fill: f }]) }, { piece: 'chopBlock', file: 'ChopBlock', states: [['', {}]] },
  { piece: 'pots', file: 'PotStack', states: [['', {}]] }, { piece: 'netRail', file: 'NetRail', states: [['', {}]] },
  { piece: 'bed', file: 'GardenBed', states: [['bare', {}], ['sown', { stage: 'sown' }]].concat(...['potato', 'carrot', 'cabbage'].map(crop => ['s1', 's2', 's3', 'ripe'].map(stage => [crop + '_' + stage, { crop, stage }]))) },
  { piece: 'henHouse', file: 'HenHouse', states: [['', {}], ['eggs', { eggs: 1 }]] }, { piece: 'washing', file: 'WashingLine', states: [['bare', { wash: 0 }], ['hung', {}]] },
  { piece: 'fireRing', file: 'FireRing', states: [['out', {}], ['lit', { fire: 1 }]] }, { piece: 'tableBench', file: 'TableBench', states: [['', {}], ['laid', { laid: 1 }]] },
  { piece: 'pathStones', file: 'PathStones', states: ['a', 'b', 'c'].map((n, look) => [n, { look }]) },
  ...[['fence', 'Fence'], ['fenceCorner', 'FenceCorner'], ['fenceEnd', 'FenceEnd']].map(([piece, file]) => ({ piece, file, states: ['white', 'pine', 'silver'].map((n, wear) => [n, { wear }]) })),
  { piece: 'gate', file: 'Gate', states: ['white', 'pine', 'silver'].flatMap((n, wear) => [[n + '_shut', { wear }], [n + '_open', { wear, open: 1 }]]) },
  { piece: 'lampPost', file: 'LampPost', states: [['', {}]] }, { piece: 'stall', file: 'SellingTable', states: [['bare', {}], ['set', { goods: 1 }]] },
  { piece: 'toolRack', file: 'ToolRack', states: [['', {}]] }, { piece: 'boatTrestle', file: 'BoatTrestle', states: [['empty', {}], ['boat', { boat: 1 }]] },
  { piece: 'flowerTub', file: 'FlowerTub', states: [['', {}]] }, { piece: 'shedSmall', file: 'SmallShed', states: [['shut', {}], ['open', { door: 1 }]] }];
const spr = (q, o, c) => q.inside ? R.room(o, c) : K.sprite(q.piece, o, c);
function sheetOf(q) { const n = K.PIECES[q.piece].one ? 1 : 8, S = q.states.map(([, o]) => Array.from({ length: n }, (_, k) => spr(q, o, n === 1 ? 4 : k))), A = S.flat(), L = Math.max(...A.map(s => s.px)), T = Math.max(...A.map(s => s.py)), w = L + Math.max(...A.map(s => s.w - s.px)), h = T + Math.max(...A.map(s => s.h - s.py)), cols = n === 1 ? 1 : 4, W = w * cols, HH = h * (n / cols), row = { squares: K.PIECES[q.piece].sq, cell: [w, h], pivot: [L, T], pivotUnity: [+(L / w).toFixed(6), +((h - T) / h).toFixed(6)], columns: cols, headings: n, sheet: [W, HH], states: {} }, files = {};
  if (W > 4096 || HH > 4096) throw new Error(q.file + ' is too large'); q.states.forEach(([name], i) => { const c = new Uint8Array(W * HH * 4), e = new Uint8Array(W * HH), sn = new Uint8Array(W * HH); let lit = 0, snow = 0; S[i].forEach((s, k) => { const x0 = (k % cols) * w + L - s.px, y0 = (k / cols | 0) * h + T - s.py; for (let y = 0; y < s.h; y++) for (let x = 0; x < s.w; x++) { const a = y * s.w + x, b = (y0 + y) * W + x0 + x; if (!s.rgba[a * 4 + 3]) continue; for (let z = 0; z < 4; z++) c[b * 4 + z] = s.rgba[a * 4 + z]; if (s.emit && s.emit[a]) { e[b] = s.emit[a]; lit++; } if (s.snow && s.snow[a] && !q.inside) { sn[b] = s.snow[a]; snow++; } } });
    const base = q.file + (name ? '_' + name : ''), st = row.states[name || 'only'] = { colour: base + '.png' }; files[base + '.png'] = H.png(W, HH, c); if (lit) { st.emit = base + '_emit.png'; files[st.emit] = H.grey(W, HH, e); } if (snow) { const b = H.grey(W, HH, sn), t = Object.keys(files).find(k => k.endsWith('_snow.png') && files[k].equals(b)); st.snow = t || base + '_snow.png'; if (!t) files[st.snow] = b; } if (st.emit) { const b = files[st.emit], t = Object.keys(files).find(k => k !== st.emit && k.endsWith('_emit.png') && files[k].equals(b)); if (t) { delete files[st.emit]; st.emit = t; } } });
  // states that shine or gather snow alike share one picture, so memory counts each file once
  row.bytesAllStates = Object.keys(files).reduce((a, n) => a + W * HH * (/_(emit|snow)\.png$/.test(n) ? 1 : 4), 0); row.bytesOneState = W * HH * (4 + (Object.values(row.states)[0].snow ? 1 : 0) + (Object.values(row.states).some(s => s.emit) ? 1 : 0));
  return { row, files }; }
if (require.main === module) { const want = process.argv.slice(2); fs.mkdirSync(OUT, { recursive: true }); const f = path.join(OUT, 'manifest.json'), M = { pixelsPerMetre: 32, cells: 'cell k faces 45 k degrees clockwise from north; four across', pivot: 'pixels from the top left of a cell; the middle of the piece\'s squares, on the ground. bytesOneState and bytesAllStates: held uncompressed', pieces: {} }; if (want.length && fs.existsSync(f)) M.pieces = JSON.parse(fs.readFileSync(f)).pieces;
  for (const q of LIST) { if (want.length && !want.some(w => q.file.startsWith(w))) continue; const { row, files } = sheetOf(q); M.pieces[q.piece] = row; for (const [n, b] of Object.entries(files)) fs.writeFileSync(path.join(OUT, n), b); const S = Object.values(row.states); console.log(q.file, 'cell ' + row.cell.join('x'), 'sheet ' + row.sheet.join('x'), S.length + ' states', (row.bytesAllStates / 1048576).toFixed(2) + ' MB'); }
  fs.writeFileSync(f, JSON.stringify(M, null, 1) + '\n'); }
module.exports = { LIST, sheetOf, spr };
