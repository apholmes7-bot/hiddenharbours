'use strict';
/* The newest rig of an animal, loaded with more pixels to the metre than the game's 32, for a page of the book. Nothing of
   its build, its coat or its light is changed: only the scale, the size of the cell and the width of a drawn line. */
const fs = require('fs'), path = require('path'), vm = require('vm');
const RIGS = path.join(__dirname, '..', '..');
const swap = (src, from, to, name) => { const n = src.split(from).length - 1; if (n !== 1) throw new Error(name + ': "' + from + '" is there ' + n + ' times'); return src.replace(from, () => to); };
const run = (files) => { const box = { Math, Map, Set, Array, Object, Uint8Array, Uint8ClampedArray, Int8Array, Int16Array, Int32Array, Float32Array, Number, Infinity, JSON, console }; box.globalThis = box; vm.createContext(box); for (const [name, src] of files) vm.runInContext(src, box, { filename: name }); return box; };

function bird(file, global, px) {
  const name = 'birds-2/' + file, k = px / 32, W = Math.ceil(3 * px), H = Math.ceil(2.4 * px), T = Math.max(1, Math.round(k * 0.9)), LEG = Math.max(1, Math.ceil(k * 0.5));
  let s = fs.readFileSync(path.join(RIGS, name), 'utf8').replace(/\r\n/g, '\n');
  s = swap(s, 'const S = 32,', 'const S = ' + px + ',', name);
  s = swap(s, 'const W = SP.cell[0], H = SP.cell[1], cx = W/2, cy = SP.pivotY;', 'const W = ' + W + ', H = ' + H + ', cx = W/2, cy = ' + Math.round(1.8 * px) + ';', name);
  s = swap(s, 'for (let t=0;t<=n;t++){ const u=t/n, x=Math.round(ax+(bx-ax)*u), y=Math.round(ay+(by-ay)*u);',
    'const T=/leg/.test(l.part)?' + LEG + ':' + T + ', back=(T-1)>>1; for (let t=0;t<=n;t++) for (let q=0;q<T*T;q++){ const u=t/n, x=Math.round(ax+(bx-ax)*u)+q%T-back, y=Math.round(ay+(by-ay)*u)+((q/T)|0)-back;', name);
  const R = run([[name, s]])[global];
  return { R, W, H, draw(dir, o) { o = Object.assign({ elev: 0, waterZ: null }, o); const rgba = R.render(dir, o), eye = (R.layers().seen.eye || [])[0]; return { w: W, h: H, d: new Uint8Array(rgba), eye }; } };
}

function beast(file, global, px) {
  const dir = 'land-animals-1/', W = Math.ceil(2.4 * px), H = Math.ceil(1.8 * px);
  let p = fs.readFileSync(path.join(RIGS, dir + 'animalPainter.js'), 'utf8').replace(/\r\n/g, '\n'), a = fs.readFileSync(path.join(RIGS, dir + file), 'utf8').replace(/\r\n/g, '\n');
  p = swap(p, 'const S = 32, ELEV = 40 * Math.PI / 180', 'const S = ' + px + ', ELEV = 0', dir + 'animalPainter.js');
  const cell = /W: \d+, H: \d+, pivot: \[\d+, \d+\]/g; if ((a.match(cell) || []).length !== 1) throw new Error(file + ': no cell');
  a = a.replace(cell, 'W: ' + W + ', H: ' + H + ', pivot: [' + (W >> 1) + ', ' + Math.round(1.3 * px) + ']');
  const R = run([['painter', p], ['quadruped', fs.readFileSync(path.join(RIGS, dir + 'quadruped.js'), 'utf8')], [file, a]])[global];
  return { R, W, H, draw(d, o) { const rgba = R.render(d, o); return { w: W, h: H, d: new Uint8Array(rgba), eye: (rgba.eyes || [])[0] }; } };
}
module.exports = { bird, beast };
