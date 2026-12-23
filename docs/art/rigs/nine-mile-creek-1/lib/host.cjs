'use strict';
/* host.cjs: one vm context holding every kit this folder draws from (loaded, never edited) and this folder's own rig files.
   Node 18+, built-ins only. */
const fs = require('fs'), path = require('path'), vm = require('vm');
const HERE = path.resolve(__dirname, '..'), RIGS = path.resolve(HERE, '..'), ROOT = path.resolve(RIGS, '../../..');
const PLAZA = require('../../nmc-main-street-plaza-kit/lib/host.cjs');
const HOOK = 'nine-mile-creek-1/parts/part3.shedsHook.js';   // this folder's: it has to stand between the wharf kit's two files
const FIRST = 'nine-mile-creek-1/nineMileCreek1.js';
/* the kits, in load order: the plaza kit's own list first, then the wharf buildings, the wharf decor, the trees and the figures */
const KITS = PLAZA.FILES.concat([FIRST, 'deck-loop-kit/Art/isoSolid.js', 'deck-loop-kit/Art/buoyIsoRig.js', 'wharf-building-kit-v2/wharfBuildingRig2.geo.js', HOOK, 'wharf-building-kit-v2/wharfBuildingRig2.js', 'iso-rig-pack/wharf-decor-iso/wharfDecorRig.js',
  'treeIsoRig4.js', 'treeMaps4.js', 'treeIsoRig6.js']);
const BOATS = ['capeIslanderIsoRig.js'];
const FIGURES = ['character/rig12/Art/characterIsoRig12.js', 'character/rig12/Art/characterIsoRig12.poses.js'];
const OWN = ['parts/part1.shopfronts.js', 'parts/part2.street.js', 'parts/part3.wharf.js', 'parts/part4.winter.js'];
function load(o) { o = o || {}; const ctx = vm.createContext({ console });
  const run = (base, f) => { const p = path.join(base, f); if (!fs.existsSync(p)) { if (base === HERE) return; throw new Error('missing ' + p); } vm.runInContext(PLAZA.lf(p), ctx, { filename: f }); };
  for (const f of KITS) if (o.own !== false || !f.startsWith('nine-mile-creek-1/')) run(RIGS, f); if (o.figures) for (const f of FIGURES.concat(BOATS)) run(RIGS, f); if (o.own !== false) for (const f of OWN) run(HERE, f);
  return ctx; }
module.exports = { HERE, RIGS, ROOT, KITS, FIGURES, OWN, load, png: PLAZA.png, unpng: PLAZA.unpng, lf: PLAZA.lf, shaText: PLAZA.shaText };
