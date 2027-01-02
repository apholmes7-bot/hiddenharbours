'use strict';
/* the bus: road-fleet-kit-2's chassis.js, read as it is, with our body where the kit puts its own. render(heading, {door, night, steer}) gives a sprite */
const fs = require('fs'), path = require('path'), vm = require('vm'), K = require('../src/kits.cjs'), L = require('../src/lines.cjs');
const DIR = path.resolve(__dirname, '../../road-fleet-kit-2'), GLOW = "['#7a4a26','#b98a45','#d9a552','#eec273','#f6d68c','#fae4a8']";
const text = () => { let t = fs.readFileSync(path.join(DIR, 'chassis.js'), 'utf8'); const put = (a, b) => { if (!t.includes(a)) throw new Error('chassis.js has changed: ' + a); t = t.replace(a, () => b); }; put('/* MODEL */', fs.readFileSync(path.join(__dirname, 'busBody.js'), 'utf8')); put('const companies={', "const companies={\n  coach:['','teal','cream'],"); put('    wood:[', `    saloon:s.night?${GLOW}:['#1b262b','#243238','#2f4149','#3d545c','#5d7b82','#96b6ba'],\n    wood:[`); put("!['head','amber','tail']", "!['head','amber','tail','saloon']"); put('root.SYMBOL', 'root.EastBankBus'); return t; };
let R = null; const rig = () => { if (R) return R; const c = {}; vm.compileFunction(text(), ['globalThis'])(c); return (R = c.EastBankBus); };
const render = (heading, o = {}) => K.once('bus' + heading + JSON.stringify(o), () => { const r = rig(), cell = Math.round(heading / 45), yaw = -(heading - cell * 45); return K.crop(r.W, r.H, r.render(K.dirOf(cell), Object.assign({ yaw }, o)), r.pivot.x, r.pivot.y); });
/* only what shines by night, to lay over the day's picture under the game's own night: the windows, same foot as render() */
const glow = heading => K.once('busglow' + heading, () => { const set = new Set(GLOW.match(/[0-9a-f]{6}/g).map(h => parseInt(h, 16))), n = render(heading, { night: 1 }), c = Uint8ClampedArray.from(n.d); for (let i = 0; i < c.length; i += 4) if (!set.has(c[i] << 16 | c[i + 1] << 8 | c[i + 2])) c[i + 3] = 0; return K.crop(n.w, n.h, c, n.px, n.py); });
module.exports = { rig, render, glow, text };
