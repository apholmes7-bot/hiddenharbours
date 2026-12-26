#!/usr/bin/env node
// Each yacht whole, at the game's own size: 32 px to the metre, one pixel for one pixel. By day and by night, on still water.
//   node scenes/wide.mjs            all, into proofs/
//   node scenes/wide.mjs 78         one
import fs from 'node:fs'; import path from 'node:path'; import { KIT } from '../checks/draw.mjs'; import { SHIPS } from '../checks/build.mjs'; import { Stage, rig } from './stage.mjs'; import { pic, has } from './sheets.mjs';
const OUT = path.join(KIT, 'proofs'), pick = process.argv.slice(2); fs.mkdirSync(OUT, { recursive: true });
for (const t of SHIPS) { const n = t[2].replace(/\D/g, ''); if (!has(t[0]) || (pick.length && !pick.includes(n))) continue; const R = rig(t[0], t[1]), v = R.faceList({}).flatMap((f) => f.v), y0 = Math.min(...v.map((p) => p[1])), y1 = Math.max(...v.map((p) => p[1])), low = Math.ceil(Math.max(...v.map((p) => p[0])) * 20.6) + 100, w = Math.ceil((y1 - y0) * 32 / 16) * 16 + 160, h = pic(R, { dir: 6 }).h + 170;
  if (w > 4096 || h > 4096) throw new Error(t[2] + ': ' + w + ' x ' + h); for (const night of [false, true]) { const st = new Stage(w, h, Math.round(80 - y0 * 32), h - low); st.craft(R, { dir: 6, night }); st.sea(); let most = ''; if (night) { st.dusk({}); most = '  most pools in one view: ' + st.most(800, 448).n; } const f = 'whole-' + n + (night ? '-night' : '-day') + '.png'; st.im.png(path.join(OUT, f)); console.log(f, w + ' x ' + h + most); } }
