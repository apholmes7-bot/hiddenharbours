/* Hidden Harbours: COAST RIG 11, the loader. One global, CoastRig11, for the cliffs and the shore:

     stone11.js   the rock faces (red-brown and tan) and the soil face: painters for PxCliffFace.DEF
     lip11.js     the four strips of long grass and soil that hang over the clifftop
     joins11.js   standing pieces that cover a corner, a gully, a run's end, a slump, a rockfall
     floor11.js   the rock floor and the beach, in terrain pass 9's tile format
     rocks11.js   the ten placed rock forms, redrawn on their own shapes
     banks11.js   low ground to high ground: banks from 2 to 9.5 m, a path's steps, a brook's ledges

   It EDITS NO KIT. In Node, require() this file: it runs the kits it stands on from their own folders,
   then the parts. In any other script host, run the kit files first (KITS below, in that order), then the
   parts, then this file; every part registers itself on CoastRig11.

   One thing happens to a kit at load, and it is on purpose: PxCliffFace.channels is wrapped (stone11.js,
   "finish"). A face painted by this rig carries a plan of its own (which tier each block is, which way each
   plane looks); the wrapper lays that plan on the face and then calls the kit's own channels(). A face
   painted by anyone else passes through untouched, byte for byte (checks11.js proves it). That is what lets
   the game's existing recipe (swap the painter, face(), channels(), swap back) work with no change.

   Same seed, same coast: no clock, no Math.random, no packages. */
(function (root) {
  'use strict';
  const C = root.CoastRig11 = root.CoastRig11 || {};
  C.version = 11;
  C.PPM = 32;
  C.KITS = ['px-cliff-face-kit/bake/pixelLanguage.js', 'px-cliff-face-kit/bake/pxCliffFaceRig.js',
    'rock-px-kit/bake/pxKit.js', 'rock-px-kit/bake/pxKit2.js', 'rock-px-kit/bake/pxRockIso2.js',
    'terrain/pass9/lib/weatherSky.js', 'terrain/pass9/lib/terrainLight4.js', 'terrain/pass9/lib/pxKit8.js',
    'terrain/pass9/terrainLight5.js', 'terrain/pass9/terrainLight6.js'];
  C.PARTS = ['stone11.js', 'block11.js', 'soil11.js', 'lip11.js', 'joins11.js', 'floor11.js', 'rocks11.js', 'banks11.js'];

  if (typeof module === 'object' && module.exports) {
    const fs = require('fs'), path = require('path'), vm = require('vm');
    const run = (f) => vm.runInThisContext(fs.readFileSync(f, 'utf8'), { filename: f });
    const RIGS = path.join(__dirname, '..');
    if (!root.PxLang) for (const f of C.KITS) run(path.join(RIGS, f));
    for (const f of C.PARTS) if (fs.existsSync(path.join(__dirname, f))) run(path.join(__dirname, f));
    C.LIP_SEASONS = JSON.parse(fs.readFileSync(path.join(__dirname, 'LipSeasons.json'), 'utf8')).seasons;
    C.RIGS = RIGS;
    module.exports = C;
  }
})(typeof globalThis !== 'undefined' ? globalThis : window);
