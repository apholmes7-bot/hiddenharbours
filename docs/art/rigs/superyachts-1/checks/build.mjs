#!/usr/bin/env node
// Builds every rig: header + the boat's numbers + the yard's core (the same text in all) + the boat. Plain Node.
//   node checks/build.mjs [stem ..]   write rigs/*.js
//   node checks/build.mjs --check     write nothing; fail if a rig differs from its sources or two copies of a core differ
import fs from 'node:fs'; import path from 'node:path'; import crypto from 'node:crypto'; import { KIT } from './draw.mjs';
// [stem, global, id]: the three yachts; the craft they carry; the aircraft
export const SHIPS = [['superyacht58IsoRig', 'Superyacht58Iso', 'superyacht_58'], ['superyacht78IsoRig', 'Superyacht78Iso', 'superyacht_78'], ['superyacht104IsoRig', 'Superyacht104Iso', 'superyacht_104']];
export const TENDERS = [['tenderTwinIsoRig', 'TenderTwinIso', 'tender_twin_70'], ['tenderLaunchIsoRig', 'TenderLaunchIso', 'tender_launch_88'], ['tenderLandingIsoRig', 'TenderLandingIso', 'tender_landing_11'], ['tenderSaloonIsoRig', 'TenderSaloonIso', 'tender_saloon_96'], ['sailDinghyIsoRig', 'SailDinghyIso', 'sail_dinghy_42']];
export const AIRCRAFT = [['heliLightIsoRig', 'HeliLightIso', 'heli_light'], ['heliShroudIsoRig', 'HeliShroudIso', 'heli_shroud'], ['heliTwinIsoRig', 'HeliTwinIso', 'heli_twin']];
const S = (f) => fs.readFileSync(path.join(KIT, 'src', f), 'utf8').replace(/\r\n/g, '\n');
export const CORES = { YARD: ['solids.js', 'hull.js', 'fittings.js', 'decks.js', 'paint.js', 'rooms.js', 'data.js'], BOAT: ['solids.js', 'hull.js', 'fittings.js', 'decks.js', 'paint.js', 'craft.js'], AIR: ['solids.js', 'air.js', 'fittings.js', 'paint.js', 'craft.js'] };
export const coreText = (k) => CORES[k].filter((f) => fs.existsSync(path.join(KIT, 'src', f))).map(S).join('');
export const stems = () => fs.readdirSync(path.join(KIT, 'src')).filter((f) => /Rig\.js$/.test(f)).map((f) => f.slice(0, -3)).sort();
export function rigText(stem) { const s = S(stem + '.js'), m = /^ *\/\/@@(YARD|BOAT|AIR)\n/m.exec(s); if (!m) return { text: s, core: null }; const A = '  // >>>> ' + m[1].toLowerCase() + ' core\n', B = '  // <<<< ' + m[1].toLowerCase() + ' core\n', c = coreText(m[1]); return { text: s.slice(0, m.index) + A + c + B + s.slice(m.index + m[0].length), core: m[1], sum: crypto.createHash('sha256').update(c).digest('hex') }; }
if (process.argv[1] && path.basename(process.argv[1]) === 'build.mjs') { const check = process.argv.includes('--check'), pick = process.argv.slice(2).filter((a) => !a.startsWith('--')); let bad = 0;
  for (const stem of stems()) { if (pick.length && !pick.includes(stem)) continue; const f = path.join(KIT, 'rigs', stem + '.js'), t = rigText(stem).text;
    if (check) { const h = fs.existsSync(f) ? fs.readFileSync(f, 'utf8').replace(/\r\n/g, '\n') : ''; const ok = h === t; if (!ok) bad++; console.log((ok ? 'PASS  ' : 'FAIL  ') + stem); } else { fs.mkdirSync(path.dirname(f), { recursive: true }); fs.writeFileSync(f, t); console.log('wrote ' + stem + '.js  ' + Buffer.byteLength(t) + ' B'); } }
  if (check) process.exitCode = bad ? 1 : 0; }
