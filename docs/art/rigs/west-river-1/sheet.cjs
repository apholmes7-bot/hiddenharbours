#!/usr/bin/env node
'use strict';
/* node sheet.cjs <name> <hour> <tide> [season] [set] [outDir]      a key scene by its name, or a box "x0,x1,y0,y1"; writes proofs/<name>-<tide>-<hour>.png at 32 px a metre */
const fs = require('fs'), path = require('path'), C = require('./lib/compose.cjs'), R = require('./scenes/rows.cjs'), P = require('./lib/png.cjs'), { LAMPS } = require('./lib/lights.cjs');
const [, , name, hour = 'day', tide = '0.9', season = 'summer', set = 'today', out] = process.argv, S = R.SCENES[name], box = S ? S.view || S.box : name.split(',').map(Number), o = { hour, tide: +tide, season, set, lamps: LAMPS }, t = Date.now(), im = C.compose(C.windowOf(box), R.items(o), o), tn = +tide > 2 ? 'high' : +tide < -2 ? 'low' : 'mean', f = path.join(out || path.join(__dirname, 'proofs'), `${S ? name.replace(/_/g, '-') : 'box'}-${tn}-${hour}${season === 'summer' ? '' : '-' + season}${set === 'today' ? '' : '-new-ground'}.png`);
fs.mkdirSync(path.dirname(f), { recursive: true }); fs.writeFileSync(f, P.eight(im.w, im.h, im.rgb, 3, { up: true, level: 7 })); console.log(path.basename(f), im.w, im.h, ((Date.now() - t) / 1000).toFixed(0) + 's');
