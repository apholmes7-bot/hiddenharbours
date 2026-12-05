'use strict';
/* write-sidecars.cjs: writes gameplay/<key>.gameplay.json for every piece and sources.json. Node 18+, built-ins only.
     node docs/art/rigs/nmc-fish-plant-kit/checks/write-sidecars.cjs
   A sidecar is the kit's own gameplay(key) at the piece's defaults, plus derivedFromRigSha256: the SHA-256 of
   nmcFishPlant.js with LF line endings. The fit-out kit's pieces (nmcFishPlantFitOut.js, drawn through the plant kit) carry
   that and derivedFromFitOutSha256 as well. Re-run it in the same change as any edit to either rig. */
const fs = require('fs'), path = require('path'), vm = require('vm'), crypto = require('crypto');
const KIT = path.resolve(__dirname, '..'), LIBKIT = 'nmc-set-pieces-kit', LIBS = ['lib/weatherSky.js', 'lib/coastalPass.js'], RIG = 'nmcFishPlant.js', FITOUT = 'nmcFishPlantFitOut.js';
const lf = (file) => fs.readFileSync(file, 'utf8').replace(/\r\n/g, '\n');
const shaLf = (file) => crypto.createHash('sha256').update(Buffer.from(lf(file))).digest('hex');
// extra: set pieces kit scripts to load after the light; fitOut: also load the fit-out kit after the rig (it installs itself)
function load(extra, fitOut) { const ctx = vm.createContext({ console });
  for (const f of LIBS) vm.runInContext(fs.readFileSync(path.join(KIT, '..', LIBKIT, f), 'utf8'), ctx, { filename: f });
  for (const f of extra || []) vm.runInContext(fs.readFileSync(path.join(KIT, '..', LIBKIT, f), 'utf8'), ctx, { filename: f });
  vm.runInContext(fs.readFileSync(path.join(KIT, RIG), 'utf8'), ctx, { filename: RIG });
  if (fitOut) vm.runInContext(fs.readFileSync(path.join(KIT, FITOUT), 'utf8'), ctx, { filename: FITOUT }); return ctx; }
const isFitOut = (NF, key) => /^NmcFishPlantFitOut /.test(NF.PIECES[key].kit || '');
function sidecar(NF, key, rigSha, fitSha) { const g = NF.gameplay(key), out = {}, fo = isFitOut(NF, key); if (fo && !fitSha) throw new Error(key + ': a fit-out piece needs the fit-out kit’s hash');
  for (const k of Object.keys(g)) { out[k] = g[k]; if (k === 'generatedBy') { if (fo) out.kit = NF.PIECES[key].kit; out.derivedFromRigSha256 = rigSha; if (fo) out.derivedFromFitOutSha256 = fitSha; } } return out; }
function sources() { return { schema: 'hidden-harbours/nmc-fish-plant-sources@1',
  note: 'This kit carries no copy of the light: it loads the set pieces kit’s, in this order, then its own rig, then the fit-out kit (drawn through the rig; it installs itself). Hashes are SHA-256 over LF line endings.',
  load: LIBS.map(f => ({ file: '../' + LIBKIT + '/' + f, sha256Lf: shaLf(path.join(KIT, '..', LIBKIT, f)) })).concat([{ file: RIG, sha256Lf: shaLf(path.join(KIT, RIG)) }, { file: FITOUT, sha256Lf: shaLf(path.join(KIT, FITOUT)) }]) }; }
if (require.main === module) { const ctx = load(null, true), NF = ctx.NmcFishPlant, keys = NF.KEYS.concat(ctx.NmcFishPlantFitOut.KEYS), rigSha = shaLf(path.join(KIT, RIG)), fitSha = shaLf(path.join(KIT, FITOUT));
  fs.mkdirSync(path.join(KIT, 'gameplay'), { recursive: true });
  for (const key of keys) fs.writeFileSync(path.join(KIT, 'gameplay', key + '.gameplay.json'), JSON.stringify(sidecar(NF, key, rigSha, fitSha), null, 1) + '\n');
  fs.writeFileSync(path.join(KIT, 'sources.json'), JSON.stringify(sources(), null, 1) + '\n');
  console.log('WROTE ' + keys.length + ' sidecars and sources.json at rig ' + rigSha.slice(0, 12) + ', fit-out ' + fitSha.slice(0, 12)); }
module.exports = { KIT, LIBKIT, LIBS, RIG, FITOUT, load, sidecar, sources, shaLf, lf, isFitOut };
