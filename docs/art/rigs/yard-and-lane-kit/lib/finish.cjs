'use strict';
/* finish.cjs: a drawn piece -> the picture that ships. A raised piece's picture is grown (transparent) until its ground
   point lies inside it, so the importer's pivot is always within the sprite; laid ground pieces keep their fixed frames. */
function finish(pic) {
  const x0 = Math.min(0, pic.px), y0 = Math.min(0, pic.py), x1 = Math.max(pic.w, pic.px + 1), y1 = Math.max(pic.h, pic.py + 1);
  if (x0 === 0 && y0 === 0 && x1 === pic.w && y1 === pic.h) return pic;
  const w = x1 - x0, h = y1 - y0, rgba = new Uint8ClampedArray(w * h * 4);
  for (let y = 0; y < pic.h; y++) for (let x = 0; x < pic.w; x++) for (let c = 0; c < 4; c++) rgba[((y - y0) * w + (x - x0)) * 4 + c] = pic.rgba[(y * pic.w + x) * 4 + c];
  return { w, h, rgba, px: pic.px - x0, py: pic.py - y0 };
}
/* a tiny 3 x 5 capital font for review sheets only (never in a shipped picture) */
const GLYPH = { A: '010101111101101', B: '110101110101110', C: '011100100100011', D: '110101101101110', E: '111100110100111', F: '111100110100100', G: '011100101101011',
  H: '101101111101101', I: '111010010010111', J: '001001001101010', K: '101101110101101', L: '100100100100111', M: '101111111101101', N: '110101101101101', O: '010101101101010',
  P: '110101110100100', Q: '010101101110011', R: '110101110101101', S: '011100010001110', T: '111010010010010', U: '101101101101111', V: '101101101101010', W: '101101111111101',
  X: '101101010101101', Y: '101101010010010', Z: '111001010100111', '0': '111101101101111', '1': '010110010010111', '2': '110001010100111', '3': '110001010001110', '4': '101101111001001',
  '5': '111100110001110', '6': '011100111101111', '7': '111001010010010', '8': '111101111101111', '9': '111101111001110', ' ': '000000000000000', '-': '000000111000000', '.': '000000000000010',
  'X2': '', ':': '000010000010000', '/': '001001010100100', '(': '010100100100010', ')': '010001001001010', ',': '000000000010100' };
function text(img, W, x, y, s, col, scale) { scale = scale || 1; let cx = x;
  for (const ch of s.toUpperCase()) { const g = GLYPH[ch] || GLYPH[' ']; for (let r = 0; r < 5; r++) for (let c = 0; c < 3; c++) if (g[r * 3 + c] === '1')
      for (let a = 0; a < scale; a++) for (let b = 0; b < scale; b++) { const px = cx + c * scale + b, py = y + r * scale + a, i = (py * W + px) * 4; if (px < 0 || py < 0 || px >= W || i + 3 >= img.length) continue; img[i] = col[0]; img[i + 1] = col[1]; img[i + 2] = col[2]; img[i + 3] = 255; }
    cx += 4 * scale; } return cx; }
module.exports = { finish, text };
