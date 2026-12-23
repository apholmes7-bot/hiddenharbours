#!/usr/bin/env node
// Builds every rig: header + the ship's numbers + the shipyard core (the same text in all) + the ship. Plain Node.
//   node checks/build.mjs            write hull-rigs/*.js
//   node checks/build.mjs --check    write nothing; fail if a rig differs from its sources or two copies of the core differ
import fs from 'node:fs'; import path from 'node:path'; import crypto from 'node:crypto'; import { KIT } from './draw.mjs';
export const SHIPS = [['coastalPacketIsoRig', 'CoastalPacketIso', 'coastal_packet'], ['tankerIsoRig', 'TankerIso', 'tanker'], ['cargoShipIsoRig', 'CargoShipIso', 'cargo_ship'], ['oilProductsShipIsoRig', 'OilProductsShipIso', 'oil_products_ship'], ['islandCoasterIsoRig', 'IslandCoasterIso', 'island_coaster'], ['containerCoasterIsoRig', 'ContainerCoasterIso', 'container_coaster'], ['reeferShipIsoRig', 'ReeferShipIso', 'reefer_ship'], ['fuelCoasterIsoRig', 'FuelCoasterIso', 'fuel_coaster']];
const S = (f) => fs.readFileSync(path.join(KIT, 'src', f), 'utf8').replace(/\r\n/g, '\n');
export const coreText = () => ['core-a.js', 'core-b.js', 'core-c.js', 'core-d.js', 'core-e.js'].map(S).join('');
const A = '  // >>>> shipyard core\n', B = '  // <<<< shipyard core\n';
export function rigText(stem) { const s = S(stem + '.js'), k = s.indexOf('//@@CORE\n'); if (k < 0) throw new Error(stem + ': no //@@CORE'); return s.slice(0, k).replace(/ +$/, '') + A + coreText() + B + s.slice(k + 9); }
if (process.argv[1] && path.basename(process.argv[1]) === 'build.mjs') { const check = process.argv.includes('--check'); let bad = 0; const cores = new Set();
  for (const [stem] of SHIPS) { if (!fs.existsSync(path.join(KIT, 'src', stem + '.js'))) { console.log('--    ' + stem + ' (no source yet)'); continue; } const f = path.join(KIT, 'hull-rigs', stem + '.js'), t = rigText(stem);
    if (check) { const h = fs.existsSync(f) ? fs.readFileSync(f, 'utf8').replace(/\r\n/g, '\n') : ''; const c = h.slice(h.indexOf(A) + A.length, h.indexOf(B)); cores.add(crypto.createHash('sha256').update(c).digest('hex')); const ok = h === t; if (!ok) bad++; console.log((ok ? 'PASS  ' : 'FAIL  ') + stem); } else { fs.writeFileSync(f, t); console.log('wrote ' + stem + '.js  ' + Buffer.byteLength(t) + ' B'); } }
  if (check) { const ok = cores.size <= 1; if (!ok) bad++; console.log((ok ? 'PASS  ' : 'FAIL  ') + 'the core is the same text in every rig (' + [...cores].map((c) => c.slice(0, 12)).join(' ') + ')'); process.exitCode = bad ? 1 : 0; } }
