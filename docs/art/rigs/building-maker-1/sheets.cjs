'use strict';
/* sheets.cjs: the review sheets.   node docs/art/rigs/building-maker-1/sheets.cjs [number ...]
   Beside the new buildings stand houses, people and grass the game has today, read from Assets/ (git lfs pull first). */
const fs = require('fs'), path = require('path'), vm = require('vm'), B = require('./buildingMaker.js'), P = require('./lib/png.cjs');
const RIGS = path.resolve(__dirname, '..'), ART = path.resolve(RIGS, '../../../Assets/_Project/Art'), W = 1600, L = JSON.parse(fs.readFileSync(path.join(__dirname, 'data/twelve.json'), 'utf8'));
const box = {}; box.globalThis = box; vm.createContext(box); vm.runInContext(fs.readFileSync(path.join(RIGS, 'plaza-stores/nmcStores.js'), 'utf8'), box); const FONT = box.NmcStores.lib.FONT;   // the kits' own letters
const page = (h) => { const g = P.read(path.join(ART, 'Terrain/Grass_v3.png')), o = new Uint8Array(W * h * 4); for (let y = 0; y < h; y++) for (let x = 0; x < W; x++) { const i = ((y % g.h) * g.w + x % g.w) * 4; o.set(g.rgba.subarray(i, i + 3), (y * W + x) * 4); o[(y * W + x) * 4 + 3] = 255; } return { w: W, h, o }; };
const fill = (S, x, y, w, h, c) => { for (let Y = Math.max(0, y); Y < Math.min(S.h, y + h); Y++) for (let X = Math.max(0, x); X < Math.min(S.w, x + w); X++) S.o.set([...c, 255], (Y * S.w + X) * 4); };
const put = (S, d, x, y, sx, sy, sw, sh) => { sx = sx || 0; sy = sy || 0; for (let j = 0; j < (sh || d.h); j++) for (let i = 0; i < (sw || d.w); i++) { const a = ((sy + j) * d.w + sx + i) * 4, X = x + i, Y = y + j; if (d.rgba[a + 3] > 127 && X >= 0 && Y >= 0 && X < S.w && Y < S.h) { S.o.set(d.rgba.subarray(a, a + 3), (Y * S.w + X) * 4); } } };
const width = (t, k) => (t.length * 6 - 1) * k;
function words(S, t, xc, y, k, c, plain) { t = t.toUpperCase(); const x0 = Math.round(xc - width(t, k) / 2), dot = (dx, dy, col) => { for (let q = 0; q < t.length; q++) { const g = FONT[t[q]]; if (!g) throw new Error('no letter ' + t[q]); for (let r = 0; r < 7; r++) for (let i = 0; i < 5; i++) if ((g[r] >> (4 - i)) & 1) fill(S, x0 + (q * 6 + i) * k + dx, y + r * k + dy, k, k, col); } }; if (!plain) for (const [a, b] of [[-k, 0], [k, 0], [0, -k], [0, k], [-k, k], [k, k], [-k, -k], [k, -k]]) dot(a, b, [22, 30, 27]); dot(0, 0, c || [245, 240, 224]); }
const head = (S, t) => { fill(S, 0, 0, W, 76, [35, 48, 45]); words(S, t, W / 2, 20, 5, null, true); };
const save = (S, n) => { const f = path.join(__dirname, 'review', n + '.png'); fs.writeFileSync(f, P.encode(S.w, S.h, S.o)); console.log(n, S.w + 'x' + S.h, Math.round(fs.statSync(f).size / 1024) + ' KB'); };
const person = (S, who, x, y) => { const d = P.read(path.join(ART, 'Characters/Iso', who + '_idle.png')); put(S, d, x - 32, y - 82, 0, 4 * 92, 64, 92); };
const house = (f, px, py) => Object.assign(P.read(path.join(ART, 'Sprites', f)), { px, py });

/* rows of three, each picture standing on its row's line */
function rows(S, list, y, gap) { for (let r = 0; r < list.length; r++) { const row = list[r], tall = Math.max(...row.map(q => q.d.h)), sum = row.reduce((a, q) => a + q.d.w, 0), sp = (W - sum) / (row.length + 1); let x = sp; for (const q of row) { q.x = Math.round(x); q.y = y + tall - q.d.h; put(S, q.d, q.x, q.y); words(S, q.name, Math.max(width(q.name, 5) / 2 + 12, Math.min(W - width(q.name, 5) / 2 - 12, q.x + q.d.w / 2)), y + tall + 16, 5, q.today ? [243, 205, 112] : null); x += q.d.w + sp; } y += tall + 16 + 35 + gap; } return y; }
const heightOf = (list, gap) => list.reduce((a, row) => a + Math.max(...row.map(q => q.d.h)) + 51 + gap, 0);

const SHEETS = {
  1: () => { const n = Object.fromEntries(L.map(q => [q.name, { name: q.name, d: B.draw(q.list, 4) }])), t = (name, f) => ({ name, d: house(f), today: true });
    const list = [['Shed', 'Fish stand', 'Cottage', 'Saltbox'], ['Corner cafe', 'Shop, flat above', 'Tall house'], [t('Today', 'Cumberland/Houses/CmbHouses_House_1.png'), t('Today', 'Cumberland/Houses/CmbHouses_House_4.png'), t('Today', 'StPeters/HallSquare/Village_nursesEll_d4.png')], ['Plant, goods door', 'Market, U shape'], ['Net loft', 'Boat shop', 'Boarding house']].map(r => r.map(q => typeof q === 'string' ? n[q] : q));
    const S = page(100 + heightOf(list, 44)); head(S, 'Twelve buildings from twelve lists'); rows(S, list, 100, 44);
    const by = (q, who, dx, dy) => person(S, who, q.x + dx, q.y + q.d.h + (dy || 0)); by(n['Cottage'], 'nan/Nan', 40, -2); by(n['Shop, flat above'], 'skipper/Skipper', 40, -2); by(list[2][0], 'packer/Packer', 40, -8); by(n['Plant, goods door'], 'deckboss/DeckBoss', 345, -2); by(n['Boat shop'], 'hand/Hand', 85, 2); save(S, '01-twelve-buildings'); },
  2: () => { const q = L.find(z => z.name === 'Corner cafe'), names = { 4: 'South', 5: 'South-east', 6: 'East', 7: 'North-east', 0: 'North', 1: 'North-west', 2: 'West', 3: 'South-west' }, ds = [4, 5, 6, 7, 0, 1, 2, 3].map(d => ({ name: names[d], d: B.draw(q.list, d) })), list = [ds.slice(0, 3), ds.slice(3, 6), ds.slice(6)], S = page(100 + heightOf(list, 40)); head(S, 'One list, its front turned eight ways'); rows(S, list, 100, 40); save(S, '02-eight-headings'); },
};
const want = process.argv.slice(2); for (const k of want.length ? want : Object.keys(SHEETS)) SHEETS[k]();
