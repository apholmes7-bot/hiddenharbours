'use strict';
/* page.cjs: grounds, figures and small lettering for the review sheets.  Nothing here is part of a delivered picture. */
const path = require('path'), I = require('./img.cjs'), ROOT = path.resolve(__dirname, '../../../../..'), ART = path.join(ROOT, 'Assets/_Project/Art');
const P = require('../../nmc-rooms-1/lib/people.cjs');
const G = 'A25755 B65656 C34443 D65556 E74647 F74644 G34553 H55755 I72227 J11152 K55655 L44447 M57755 N65555 O25552 P65644 Q25563 R65655 S34216 T72222 U55557 V55522 W55775 X55255 Y55222 Z71247 034553 126227 261247 361216 455711 574616 634652 771222 825252 925316 /11244 -00700 .00002 ,00024 +02720'.split(' ').reduce((m, s) => (m[s[0]] = s.slice(1), m), {});
G['0'] = '75557'; G['1'] = '26227'; G['2'] = '71747'; G['3'] = '71717'; G['4'] = '55711'; G['5'] = '74717'; G['6'] = '74757'; G['7'] = '71122'; G['8'] = '75757'; G['9'] = '75717'; G.O = '75557';
function text(im, s, x, y, k, c) { k = k || 1; c = I.hex(c || '#1b1b1b'); [...s.toUpperCase()].forEach((ch, n) => { const g = G[ch]; if (!g) return; for (let j = 0; j < 5; j++) for (let i = 0; i < 3; i++) if ((+g[j] >> (2 - i)) & 1) for (let a = 0; a < k; a++) for (let b = 0; b < k; b++) { const X = x + (n * 4 + i) * k + a, Y = y + j * k + b; if (X >= 0 && Y >= 0 && X < im.w && Y < im.h) im.rgba.set([c[0], c[1], c[2], 255], (Y * im.w + X) * 4); } }); return im; }
const tile = (f) => { const t = I.read(path.join(ART, 'Terrain', f)); return (w, h) => { const o = I.make(w, h); for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) o.rgba.set(t.rgba.subarray(((y % t.h) * t.w + x % t.w) * 4, ((y % t.h) * t.w + x % t.w) * 4 + 3), (y * w + x) * 4), o.rgba[(y * w + x) * 4 + 3] = 255; return o; }; };
const sand = tile('Silt.png'), mud = tile('Mud.png');
function planks(w, h, wet) { const c = (wet ? ['#4b4238', '#54493d', '#5a4f42', '#3a332b'] : ['#8d7f69', '#978871', '#a0917a', '#6d614f']).map(I.hex), o = I.make(w, h); for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const b = Math.floor(y / 5), j = (x + b * 37) % 90 === 0 || y % 5 === 4; o.rgba.set([...(j ? c[3] : c[(b * 7 + Math.floor((x + b * 37) / 90)) % 3]), 255], (y * w + x) * 4); } return o; }
const tint = (im, m) => { for (let i = 0; i < im.rgba.length; i += 4) for (let k = 0; k < 3; k++) im.rgba[i + k] = Math.round(im.rgba[i + k] * m[k]); return im; };
const NIGHT = [0.30, 0.38, 0.58];
const beside = (ims, gap, bg) => { const w = Math.max(...ims.map((i) => i.w)), h = ims.reduce((a, i) => a + i.h + gap, -gap), o = I.make(w, h, bg || '#d9d4c8'); let y = 0; for (const i of ims) { I.over(o, i, 0, y); y += i.h + gap; } return o; };
// put a picture with its own ground point at x,y
const at = (dst, im, x, y) => I.over(dst, im, x - im.px, y - im.py);
module.exports = Object.assign({ text, sand, mud, planks, tint, NIGHT, beside, at, ROOT, ART, figure: P.figure }, { I });
