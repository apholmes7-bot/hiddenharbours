'use strict';
/* review/pictures.png: the three baked pictures at game size and at 4x, on a mid grey. No rendering: it reads the baked files.
     node docs/art/rigs/nmc-main-street-shops-kit/review/contact-sheet.cjs */
const fs = require('fs'), path = require('path');
const ROOT = path.resolve(__dirname, '..', '..', '..', '..', '..'), PNG = require(path.join(ROOT, 'tools/flat-tones/png.cjs'));
const DIR = path.join(ROOT, 'Assets/_Project/Art/Sprites/NineMileCreek/MainStreetShops'), C = JSON.parse(fs.readFileSync(path.join(DIR, 'nmcMainStreetShops.contract.json'), 'utf8'));
const BG = [128, 128, 128], GAP = 12, ZOOM = 4;
const ims = C.pictures.map(p => PNG.decode(fs.readFileSync(path.join(DIR, p.file))));
const W = Math.max(ims.reduce((a, m) => a + m.w + GAP, GAP), ...ims.map(m => m.w * ZOOM + 2 * GAP)), H = GAP + Math.max(...ims.map(m => m.h)) + ims.reduce((a, m) => a + m.h * ZOOM + GAP, GAP);
const o = new Uint8ClampedArray(W * H * 4); for (let i = 0; i < W * H; i++) o.set([BG[0], BG[1], BG[2], 255], i * 4);
const paste = (m, ox, oy, z) => { for (let y = 0; y < m.h * z; y++) for (let x = 0; x < m.w * z; x++) { const s = (((y / z) | 0) * m.w + ((x / z) | 0)) * 4; if (m.rgba[s + 3] < 128) continue; const d = ((oy + y) * W + ox + x) * 4; o[d] = m.rgba[s]; o[d + 1] = m.rgba[s + 1]; o[d + 2] = m.rgba[s + 2]; } };
let x = GAP; for (const m of ims) { paste(m, x, GAP, 1); x += m.w + GAP; }
let y = 2 * GAP + Math.max(...ims.map(m => m.h)); for (const m of ims) { paste(m, GAP, y, ZOOM); y += m.h * ZOOM + GAP; }
fs.writeFileSync(path.join(__dirname, 'pictures.png'), PNG.encode(W, H, o)); console.log('WROTE pictures.png ' + W + 'x' + H);
