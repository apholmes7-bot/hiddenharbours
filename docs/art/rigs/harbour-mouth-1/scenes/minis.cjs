'use strict';
/* the mini regions at full size, cut from one world so they join. node scenes/minis.cjs <name|list> [outDir]
   name: <place>-<day|dusk>[-winter|-december] */
const path = require('path'), P = require('../lib/png.cjs'), W = require('./world.cjs'), OUT = process.argv[3] || path.join(__dirname, '../proofs');
const BOX = { 'terminal-west': [-52, 96, 76, 210], 'terminal-east': [76, 96, 204, 210] };
const MORE = {}; try { Object.assign(BOX, require('./places.cjs').BOX); Object.assign(MORE, require('./places.cjs').MORE); } catch (e) { if (e.code !== 'MODULE_NOT_FOUND') throw e; }
const LIST = ['terminal-west-day', 'terminal-east-day', 'terminal-west-dusk', 'terminal-east-dusk'];
if (process.argv[2] === 'list') { console.log(LIST.concat(Object.keys(MORE).flatMap(k => [k + '-day', k + '-dusk'])).join('\n')); return; }
const parts = process.argv[2].split('-'), season = /winter|december/.test(parts[parts.length - 1]) ? parts.pop() : undefined, light = parts.pop(), place = parts.join('-');
const o = Object.assign({ light, season }, MORE[place] ? MORE[place](light, season) : {}), im = W.lay(BOX[place], o); console.log(process.argv[2], im.w, im.h, P.write(path.join(OUT, `mini-${process.argv[2]}.png`), im));
