'use strict';
/* sheets.cjs: the review sheets of one baked key scene, so the look can be judged without the game. Node 18+, built-ins only.
   Into <kit>/review/:  <scene>_after_grey.png, _after_ground.png   every committed sprite at 1:1, on mid-grey and on a grass tone
                        <scene>_before_grey.png, _before_ground.png the same cells as the default branch had them: the rig's
                                                                    picture where the rig could draw before, an empty frame
                                                                    (no sprite) where it could not
                        <scene>_night_ground.png                    each lit piece as it looks at night, lights on, and its glow sprite */
const fs = require('fs'), path = require('path');
const L = require('./bakeLib.cjs'), SB = require('./sceneBake.cjs');
const GREY = '#808080', GROUND = '#5f7a45', NIGHT_GROUND = '#1d2a26';
function frameOnly(w, h) { const rgba = new Uint8Array(w * h * 4), put = (x, y) => { const i = (y * w + x) * 4; rgba[i] = 200; rgba[i + 1] = 60; rgba[i + 2] = 60; rgba[i + 3] = 255; };
  for (let x = 0; x < w; x++) { if ((x >> 2) & 1) { put(x, 0); put(x, h - 1); } } for (let y = 0; y < h; y++) { if ((y >> 2) & 1) { put(0, y); put(w - 1, y); } } return rgba; }
/* cfg.before(sprite) -> 'rig' when the default branch's rig files could already draw this piece (it was only never baked) */
function sheets(cfg, o) { o = o || {}; const R = SB.bake(cfg, { write: false, quiet: true }), font = R.ctx.NmcStores.FONT, dir = cfg.review, name = cfg.scene.replace('keyscene.', '');
  fs.mkdirSync(dir, { recursive: true }); const order = R.sprites.slice().sort((a, b) => a.piece < b.piece ? -1 : a.piece > b.piece ? 1 : b.h - a.h);
  const after = order.map(s => ({ label: s.piece + ' x' + s.ids.length, w: s.w, h: s.h, rgba: s.px.c.rgba }));
  const before = order.map(s => cfg.before(s) === 'rig' ? { label: s.piece + ' rig only', w: s.w, h: s.h, rgba: s.px.c.rgba } : { label: s.piece + ' none', w: s.w, h: s.h, rgba: frameOnly(s.w, s.h) });
  const night = order.filter(s => s.glow).flatMap(s => [{ label: s.piece + ' night', w: s.w, h: s.h, rgba: s.px.night }, { label: 'its glow', w: s.w, h: s.h, rgba: s.px.glow }]);
  const out = []; const put = (tag, items, bg, ink, title) => { if (!items.length) return; const im = L.sheet(items, { bg, ink, font, maxW: cfg.sheetW || 2000, title }), f = path.join(dir, name + '_' + tag + '.png'); fs.writeFileSync(f, L.png(im.w, im.h, im.rgba)); out.push(f + ' ' + im.w + 'x' + im.h); };
  put('after_grey', after, GREY, '#141414', cfg.scene + ' after: every baked sprite, 1 to 1'); put('after_ground', after, GROUND, '#141414', cfg.scene + ' after, on grass');
  put('before_grey', before, GREY, '#141414', cfg.scene + ' before: rig only = drawable but never baked, none = no sprite and no rig'); put('before_ground', before, GROUND, '#141414', cfg.scene + ' before, on grass');
  put('night_ground', night, NIGHT_GROUND, '#c8c8c8', cfg.scene + ' at night: lights on, then the glow sprite alone');
  if (!o.quiet) for (const f of out) console.log('WROTE ' + path.relative(L.ROOT, f)); return out; }
module.exports = { sheets, GREY, GROUND };
