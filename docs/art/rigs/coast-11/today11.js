/* coast-11: the art on main today, made or read the way the game has it, for the audit, the checks' "must fail
   today" half and the before pictures. Reads the asset folder; writes nothing. */
'use strict';
const fs = require('fs'), path = require('path'), vm = require('vm'), PNG = require('./png11.js');
const C = require('./coastRig11.js'), ROOT = path.join(__dirname, '..', '..', '..', '..');
const run = (f) => vm.runInThisContext(fs.readFileSync(path.join(C.RIGS, f), 'utf8'), { filename: f });
const PF = globalThis.PxCliffFace, T = path.join(ROOT, 'Assets/_Project/Art/Terrain');
const lut = (n) => PNG.read(path.join(T, 'CliffPx', n));
const LUT = { red: lut('CliffPx_palette.png'), tan: lut('CliffPx_palette_board_bedded.png') };
LUT.soil = LUT.red;
/* CliffStyle_BoardCoursed.asset, as OptionsJson() writes it */
const COURSED = { course: [8, 14], pale: .15, paleTh: [4, 6], jsp: [56, 120], jgate: .45, step: .12, seg: 96, proud: .1, relief: .8, lip: .35, speck: .05, sunk: .05, stain: .3, tick: .025, part: .2, chip: 24, paleTone: 4, silt: [1, 2], siltTh: [8, 10], siltTone: 2, recess: .35, spall: .22, spallCells: [10, 8], fissure: 8, fissureLen: [28, 88], jag: .3, mottle: .35, mottleCells: [12, 9] };
/* a face on main: {ch, W, H, z}. The kit's own faces are drawn at every second pixel, as the game draws them */
function face(skin, aspect, slope) {
  if (skin === 'tan') {
    if (!globalThis.PxCliffCoursed) run('px-cliff-styles/pxCliffCoursed.js');
    const D = PF.DEF.sandstone, keep = D.paint; D.paint = globalThis.PxCliffCoursed.painter(COURSED);
    try { const b = PF.face('sandstone', aspect, 1, { slope, z: 1 }); return { ch: PF.channels(b, { index: true }), W: 384, H: 288, z: 1 }; } finally { D.paint = keep; }
  }
  const b = PF.face(skin === 'soil' ? 'till' : 'sandstone', aspect, 1, { slope, z: 2 });
  return { ch: PF.channels(b, { index: true }), W: 384, H: 288, z: 2 };
}
const tile = (name) => PNG.read(path.join(T, name + '.png'));
const lip = (name) => PNG.read(path.join(T, 'CliffStyles/TurfLip', name + '.png'));
const rock = (stem) => PNG.read(path.join(ROOT, 'Assets/_Project/Art/Sprites/Shore/RockPx/tex', stem + '.png'));
module.exports = { LUT, COURSED, face, tile, lip, rock, run, ROOT };
