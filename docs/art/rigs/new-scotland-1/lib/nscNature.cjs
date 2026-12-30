'use strict';
/* Grey rocks: coast-11's ten forms in granite.  gr_<form>_<a..d>_<dry|wet|awash>[m mirrored] */
const RE = /^gr_([a-z]+)_([abcd])_(dry|wet|awash)(m?)$/; let C = null;
const dusk = (d) => { const o = new Uint8ClampedArray(d.length); for (let i = 0; i < d.length; i += 4) if (d[i + 3]) { o[i] = d[i] * .4417 + 27.94; o[i + 1] = d[i + 1] * .4431 + 27.77; o[i + 2] = d[i + 2] * .4368 + 40.89; o[i + 3] = 255; } return o; };
const make = (n) => { C = C || require('../../coast-11/coastRig11.js'); const m = RE.exec(n), b = C.rock(m[1], { variant: 'abcd'.indexOf(m[2]), stone: 'granite', tide: m[3], mirror: !!m[4] }), day = Uint8ClampedArray.from(b.albedo); for (let i = 3; i < day.length; i += 4) day[i] = day[i] > 127 ? 255 : 0; for (let i = 0; i < day.length; i += 4) if (!day[i + 3]) day[i] = day[i + 1] = day[i + 2] = 0;
  /* winter: the lit tops carry snow */ const win = Uint8ClampedArray.from(day); if (m[3] === 'dry') for (let i = 0; i < win.length; i += 4) if (win[i + 3] && win[i] > 148) { win[i] = 222; win[i + 1] = 230; win[i + 2] = 236; }
  return { name: n, w: b.w, h: b.h, px: Math.round(b.pivot[0]), py: Math.round(b.pivot[1]), day, dusk: dusk(day), winter: win, glow: null, lamps: [], shadow: null, metres: [+(b.w / 32).toFixed(1), +(b.w / 32).toFixed(1), +(b.h / 32).toFixed(1)], rig: 'coast-11/rocks11.js, granite', version: 11 }; };
module.exports = { list: () => Object.assign([], { includes: (n) => RE.test(n) }), make };
