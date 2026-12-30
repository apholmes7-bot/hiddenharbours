'use strict';
/* host.cjs: one vm context with the renderer, the tavern kit's furniture (for its ramps; and its pieces, which rooms may stand) and this
   kit's parts; the appliance kit in a context of its own. PNG and look pass are the tavern kit's own modules. Node 18+, built-ins only. */
const fs = require('fs'), path = require('path'), vm = require('vm');
const KIT = path.resolve(__dirname, '..'), RIGS = path.resolve(KIT, '..'), ROOT = path.resolve(RIGS, '../../..');
const TH = require('../../tavern-flat-and-bar-kit/lib/host.cjs'), look = require('../../tavern-flat-and-bar-kit/lib/look.cjs');
const PARTS = ['homeFurniture.js', 'parts/living.js', 'parts/house.js', 'parts/work.js'].map(f => 'home-furniture-1/' + f);
let _c = null, _a = null;
function ctx() { if (_c) return _c; const c = TH.load(); for (const f of PARTS) vm.runInContext(TH.lf(path.join(RIGS, f)), c, { filename: f }); return (_c = c); }
function appliances() { if (_a) return _a; const c = vm.createContext({ console }); vm.runInContext(TH.lf(path.join(RIGS, 'appliance-kit/applianceIsoRig.js')), c, { filename: 'applianceIsoRig.js' }); return (_a = c.ApplianceIso); }
module.exports = { KIT, RIGS, ROOT, PARTS, ctx, appliances, look, png: TH.png, unpng: TH.unpng, shaText: TH.shaText, shaBytes: TH.shaBytes, lf: TH.lf, FILES: TH.FILES };
