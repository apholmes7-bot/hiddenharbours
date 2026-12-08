'use strict';
/* look.cjs: measures a picture against the flat-tone rule. A "single" is a solid pixel with no neighbour of its own colour on
   any of its four sides: a dot. Texture has to be carried by shapes two pixels or larger, so a finished picture has none
   except where a model part is itself one pixel thick. */
function singles(im) { const { w, h, rgba } = im, at = [];
  const same = (i, j) => rgba[j + 3] && rgba[i] === rgba[j] && rgba[i + 1] === rgba[j + 1] && rgba[i + 2] === rgba[j + 2];
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const i = (y * w + x) * 4; if (!rgba[i + 3]) continue;
    if ((x > 0 && same(i, i - 4)) || (x < w - 1 && same(i, i + 4)) || (y > 0 && same(i, i - w * 4)) || (y < h - 1 && same(i, i + w * 4))) continue;
    at.push([x, y]); }
  return at; }
/* dots inside a field: a single whose four neighbours are all solid and all one other colour (the speckle a noise texture leaves) */
function specks(im) { const { w, h, rgba } = im; return singles(im).filter(([x, y]) => { if (x < 1 || y < 1 || x > w - 2 || y > h - 2) return false;
  const n = [(y * w + x - 1) * 4, (y * w + x + 1) * 4, ((y - 1) * w + x) * 4, ((y + 1) * w + x) * 4]; if (n.some(j => !rgba[j + 3])) return false;
  return n.every(j => rgba[j] === rgba[n[0]] && rgba[j + 1] === rgba[n[0] + 1] && rgba[j + 2] === rgba[n[0] + 2]); }); }
module.exports = { singles, specks };
