'use strict';
/* The page pictures of the land animals and the birds, drawn from the same rigs the game's own sheets come from: side on (the
   eagle from below, as he sees it), nose left, solid, 3 pixels clear. pictures() gives them by name; build.cjs writes them. */
const PX = require('./raster.cjs'), { bird, beast } = require('./large.cjs');
const WEST = 6, CLEAR = 3;
/* rig, the frame, what of the pose is changed for the page, and the pixels to a metre of each size, largest first; the last is the icon */
const OF = {
  RedFox: { make: beast, rig: ['redFoxIsoRig.js', 'RedFoxIso'], frame: ['walk', 0], px: [120, 76, 48] },
  SnowshoeHare: { make: beast, rig: ['snowshoeHareIsoRig.js', 'SnowshoeHareIso'], frame: ['stand', 0], px: [200, 98, 58] },
  GreatBlueHeron: { make: bird, rig: ['heronIsoRig.js', 'HeronIso'], frame: ['stalk', 0], pose: { hdy: 0.43, hdz: 0.29, pitch: 0.20 }, px: [84, 40, 27] },
  AmericanCrow: { make: bird, rig: ['crowIsoRig.js', 'CrowIso'], frame: ['stand', 0], px: [240, 180, 110, 70] },
  CommonEider: { make: bird, rig: ['eiderIsoRig.js', 'EiderIso'], frame: ['float', 0], pose: { hdy: 0.135 }, px: [215, 150, 90] },
  BaldEagle: { make: bird, rig: ['eagleIsoRig.js', 'EagleIso'], frame: ['glide', 0], elev: -40, px: [104, 72], low: { frame: ['fly', 0], elev: -20, px: [62, 35] } },
  HerringGull: { make: bird, rig: ['seagullIsoRig.js', 'SeagullIso'], frame: ['stand', 0], px: [200, 145, 100, 62] },
};
const NAMES = { 2: ['', '_small'], 3: ['', '_middle', '_small'], 4: ['', '_middle', '_low', '_small'] };

function draw(e, px) {
  const A = e.make(e.rig[0], e.rig[1], px); let [anim, frame] = e.frame;
  if (e.pose) { A.R.POSE.page = [Object.assign({}, A.R.POSE[anim][frame], e.pose)]; anim = 'page'; frame = 0; }
  const im = A.draw(WEST, Object.assign({ anim, frame }, e.elev != null ? { elev: e.elev } : {}));
  shut(im); if (im.eye && px >= 90) for (const [dx, dy] of [[1, 0], [0, 1], [1, 1]]) copy(im, im.eye[0], im.eye[1], im.eye[0] + dx, im.eye[1] + dy);
  const b = PX.bounds(im), out = PX.image(b[2] + 2 * CLEAR, b[3] + 2 * CLEAR); PX.put(out, im, CLEAR, CLEAR, 1, b); return out;
}
const copy = (im, x, y, X, Y) => { for (let c = 0; c < 4; c++) im.d[(Y * im.w + X) * 4 + c] = im.d[(y * im.w + x) * 4 + c]; };
/* where two sheets of the build meet with one clear row between them, the row takes the colour under it; every pixel is solid */
function shut(im) { const on = (x, y) => im.d[(y * im.w + x) * 4 + 3] > 0, at = [];
  for (let y = 1; y < im.h - 1; y++) for (let x = 1; x < im.w - 1; x++) if (!on(x, y) && on(x, y - 1) && on(x, y + 1)) at.push([x, y]);
  for (const [x, y] of at) copy(im, x, y + 1, x, y); for (let i = 3; i < im.d.length; i += 4) if (im.d[i]) im.d[i] = 255; }

function pictures() { const out = {}; for (const stem in OF) { const e = OF[stem], all = e.px.map((px) => draw(e, px)).concat(e.low ? e.low.px.map((px) => draw(Object.assign({}, e, e.low), px)) : []);
  all.forEach((im, i) => { out[stem + '_plate' + NAMES[all.length][i] + '.png'] = im; }); } return out; }
const files = (stem) => { const e = OF[stem], n = e.px.length + (e.low ? e.low.px.length : 0); return NAMES[n].map((s) => stem + '_plate' + s + '.png'); };
module.exports = { pictures, files };
