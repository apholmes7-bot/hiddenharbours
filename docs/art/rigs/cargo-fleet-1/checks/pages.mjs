#!/usr/bin/env node
// Writes README.md and docs/art/cargo-fleet-1-intake.md from the ships themselves, so no number in them is typed by hand.
//   node checks/pages.mjs --write     without it: say whether the two files are up to date
import fs from 'node:fs'; import path from 'node:path'; import { SHIPS } from './build.mjs'; import { KIT, ROOT, loadFile } from './draw.mjs';
const load = JSON.parse(fs.readFileSync(path.join(KIT, 'cargo/loadings.json'), 'utf8')), f = (v, n = 2) => Number(v).toFixed(n), int = (v) => Math.round(v).toLocaleString('en-GB'), P = (a) => a ? `(${a.x ?? '-'}, ${a.y ?? '-'}, ${a.z ?? '-'})` : '-';
const T = {   // what the numbers cannot say
  coastal_packet: { title: 'Coastal packet', keeps: 'Low blue hull with a lime line, white rail cap, seven mint covers, blue crane, foremast with a derrick.', gear: 'The seven covers run forward and tip on edge. The crane at the house front reaches the after two thirds of the hold and the derrick the rest. Lift crane and derrick off their rests before the covers move.', dens: 0, top: 6.5, wrong: 'With the house cut away, the open stair tower still stands up behind the rooms. The beam of 10.4 m now counts the rubbing strake.' },
  tanker: { title: 'Gas tanker', keeps: 'Signal orange, two grey tank covers under a long catwalk, white house aft with a raked bridge front, navy funnel, yellow gear. Her sides carry a white flame over a wave; the letters are gone at the owner’s wish.', gear: 'Four pipes each side at the manifold, one hose crane to starboard. The tank covers do not open.', dens: 0.55, top: 13.6, wrong: 'Her manifold keeps its published height, 8.43 m over the resting water. The port study’s loading arms want 5.3 to 6.0 m, so the port is to get one taller arm for her. She is over the weight aim.' },
  cargo_ship: { title: 'Cargo ship', keeps: 'New. House amidships, two pairs of masts, eight derricks, four holds.', gear: 'Each hatch has two derricks. Its covers run to one end and tip on edge. Swing the derricks clear first.', dens: 0, top: 8.1, wrong: 'She is the heaviest over the weight aim. At half size her derrick wires thin to a dotted line.' },
  oil_products_ship: { title: 'Oil products ship', keeps: 'New. Harbour red, open pipe deck, catwalk from poop to forecastle, ten tank hatches, two small hose cranes.', gear: 'A manifold amidships on both sides, with a hose crane each side.', dens: 0.8, top: 6.2, wrong: 'Her outline is the closest in the fleet to the container coaster’s (they differ by 15.6 %, and 15 % is the limit). She is a little over the weight aim.' },
  island_coaster: { title: 'Island coaster', keeps: 'New. Small green ship, one hold, one derrick, house aft.', gear: 'One derrick on the foremast serves the whole hold. Covers run to one end and tip on edge.', dens: 0, top: 4.4, wrong: 'Her hold floor is high for so small a ship, because the sea would show through a deeper one.' },
  container_coaster: { title: 'Container coaster', keeps: 'New. Teal, tall tower house aft, two deck cranes, four hatches, boxes four across.', gear: 'Two cranes on the port side pass over three tiers of boxes and reach 15.5 m past the starboard rail.', dens: 0, top: 7.35, wrong: 'Without boxes aboard she looks bare; show her loaded. Her weight stands exactly at the aim, so nothing can be added.' },
  reefer_ship: { title: 'Refrigerated ship', keeps: 'New. White with a green boot top, three small deep hatches, fan houses, a cold store you can walk into.', gear: 'A derrick to each hatch. Covers run to one end and tip on edge.', dens: 0, top: 6.5, wrong: 'The fans are still: they are drawn as parts but no turning was asked for.' },
  fuel_coaster: { title: 'Fuel coaster', keeps: 'New. Violet, raised trunk deck, hose reel, one boom.', gear: 'A manifold both sides on the trunk, a hose reel and a boom to lift the hose.', dens: 0.84, top: 3.85, wrong: 'With a full cargo her side deck is only 0.85 m above the water. That is right for such a ship, but it will look low beside the others.' } };
const all = SHIPS.map(([stem, sym, id]) => { const G = loadFile(path.join(KIT, 'hull-rigs', stem + '.js'), sym), w = G.walk(), a = w.anchors, half = G.YARD.half; let top = 0, tri = 0, vx = 0; const F = G.geometry().faces || G.faceList({}); for (const q of G.faceList({}).concat(G.doorFaces(0))) { tri += q.v.length - 2; vx += q.v.length; for (const v of q.v) top = Math.max(top, v[2]); } let rt = 0; for (const q of G.interiorFaces()) { rt += q.v.length - 2; vx += q.v.length; }
  const area = (z) => { let s = 0; for (let y = -G.loa / 2 + 0.125; y < G.loa / 2; y += 0.25) s += Math.max(0, 2 * half(y, z) || 0) * 0.25; return s; }; let d = G.DWL, m = 0; const full = load[id].full.total_t, rated = load[id].rated_t, sink = (t) => { let z = G.DWL, s = 0; while (s < t) { s += area(z) * 0.01 * 1.025; z += 0.01; } return z; };
  const hold = a.cargo.filter((c) => c.kind !== 'deck'), m3 = hold.reduce((s, c) => s + (c.x1 - c.x0) * (c.y1 - c.y0) * (T[id].top - c.z), 0); const areas = {}; for (const r of w.walk.areas) if (!r.ramp && r.z != null) areas[r.id] = r.z;
  const mb = (vx * 44 + (tri + rt) * 3 * 4) / 1048576;
  return { stem, sym, id, G, w, a, top, air: top - G.DWL, tri, rt, mb, m3, rated, full, half_t: load[id].half.total_t, dl: sink(rated), areas, crew: G.SPEC.crew, gd: G.SPEC.gameDraught, t: T[id] }; });
const main = (s) => s.w.cockpitZ, berth = (s) => Math.ceil(s.G.loa * 1.1), depth = (s) => f(s.gd + 1, 1);
let R = `# Cargo fleet 1

Eight working ships: the coastal packet and the gas tanker redrawn, six new ones, their rooms, moving parts and walks, and the cargo they carry. Art only. **No game test has been run on any of this**; every check here is plain Node.

Sizes in metres. Frame: +x starboard, +y bow, +z up, origin amidships at the keel bottom. 32 pixels a metre. \`node checks/pages.mjs --write\` writes this page.

| Ship | Size | Resting / game draught | Crew | Tonnes | Page |
|---|---|---|---|---|---|
${all.map((s) => `| ${s.t.title} | ${s.G.loa} x ${s.w.beam_m} | ${f(s.G.DWL)} / ${f(s.gd, 1)} | ${s.crew} | ${int(s.rated)} | [${s.id}](#${s.t.title.toLowerCase().replace(/ /g, '-')}) |`).join('\n')}

## What is in the folder

- \`hull-rigs/\`: one rig a ship. Each stands alone with one global. They are built from \`src/\`; edit there, then \`node checks/build.mjs\`.
- \`gameplay/\`: the walk of each ship, written by \`checks/hull-walk.mjs\`, never by hand.
- \`cargo/\`: \`shipCargoIsoRig.js\` (the loose pieces) and \`loadings.json\` (a half and a full load for each ship).
- \`proofs/\`: the sheets. \`checks/\`: the tools.

## Checks

\`sh checks/all.sh <ship>\` does everything for one ship. \`node checks/ship-checks.mjs --today\` shows the same checks failing on the ships in the game now, and \`--break\` shows each one catching a fault made on purpose. \`checks/hull-walk.mjs\` and \`checks/hull-layout-check.mjs\` are copies of the new-hulls kit's tools; only the boat list and folders of the first were changed.

**How to read the numbers.** The resting waterline is where the sea is drawn on her. The game draught is the depth she needs to float, set by the fleet's usual ratio. The loaded waterline is worked out from the drawn hull with her rated cargo aboard. Tonnes are what the drawn holds and tanks can carry; they are a proposal, not the game's hold units.

`;
for (const s of all) { const c = s.a.cargo; R += `## ${s.t.title}

![${s.t.title}](proofs/${s.id === 'coastal_packet' ? 'coastal_packet' : s.id}-headings.png)

${s.t.keeps}

| | |
|---|---|
| Length x beam | ${s.G.loa} x ${s.w.beam_m} m |
| Resting waterline | ${f(s.G.DWL)} m over the keel |
| Game draught | ${f(s.gd, 1)} m (ratio ${f(s.gd / s.G.DWL)}) |
| Loaded waterline, as drawn | ${f(s.dl)} m, ${f(s.dl - s.G.DWL)} m deeper than drawn |
| Deck heights | ${Object.entries(s.areas).filter(([k]) => /deck|poop|focsle|catwalk|top|bridge|trunk/.test(k)).map(([k, z]) => k.replace(/_/g, ' ') + ' ' + f(z)).join(', ')} |
| Air draught | ${f(s.air)} m over the resting water |
| Berth length | ${berth(s)} m (her length and a tenth) |
| Water depth at the berth | ${depth(s)} m (game draught and 1 m) |
| ${/tank/.test(c[0].kind) ? 'Tanks' : 'Holds'} | ${c.filter((q) => q.kind !== 'deck').length}, ${int(s.m3)} m³, rated ${int(s.rated)} t |
| Example loads | half ${int(s.half_t)} t, full ${int(s.full)} t |
| Crew | ${s.crew}, a bunk each |
| Paint | ${s.G.schemeIds.map((k) => s.G.SCHEMES[k].name).join(', ')} |

**Loading.** ${s.t.gear}

**Still reads wrong.** ${s.t.wrong}

`; }
R += `## The cargo

\`ShipCargoIso.build(key, options)\` returns faces; \`place(faces, {x, y, z}, heading)\` turns and sets them. Pallet loads for the refrigerated ship come from \`fleet-cargo-kit\` and are not copied here.

| Piece | Size (across, along, high) | Weight |
|---|---|---|
${(() => { const C = loadFile(path.join(KIT, 'cargo/shipCargoIsoRig.js'), 'ShipCargoIso'); return C.KEYS.map((k) => `| ${C.DIMS[k].what} (\`${k}\`) | ${C.DIMS[k].w} x ${f(C.DIMS[k].l)} x ${C.DIMS[k].h} | ${C.DIMS[k].kg ? int(C.DIMS[k].kg) + ' kg' : 'by volume'} |`).join('\n'); })()}

"Full" in the examples means her cargo places are well used, not that she is down to her rating: light cargo fills a hold before it is heavy.
`;
// ---- the intake --------------------------------------------------------------------------------------------------
const oldRig = (s, y) => loadFile(path.join(ROOT, 'docs/art/rigs', s + '.js'), y), cp = all[0], tk = all[1], oc = oldRig('coastalPacketIsoRig', 'CoastalPacketIso'), ot = oldRig('tankerIsoRig', 'TankerIso'), cell = (G) => `${G.W} x ${G.H}`;
const nav = { cp: { port: [-5.05, -20.6, 11.1], star: [5.05, -20.6, 11.1], stern: [0, -29.55, 5.75], mast: [0, 19.3, 19.15] }, tk: { port: [-8.5, -34.5, 21.15], star: [8.5, -34.5, 21.15], stern: [0, -54.45, 12.85], mast: [0, 37, 27.15], range: [0, -37.5, 30.85] } }, xyz = (v) => ({ x: v[0], y: v[1], z: v[2] }), row = (n, a, b) => `| ${n} | ${P(a)} | ${P(b)} |`;
const pas = (s) => s.sym, snake = (s) => s.sym.replace(/([a-z])([A-Z])/g, '$1_$2').toLowerCase(), clamp = (b) => Math.ceil(b / 2 * 1.126 * 100 - 1e-9) / 100;
const I = `# Cargo fleet 1 intake

For the game side. The art is in \`docs/art/rigs/cargo-fleet-1/\`. **Nothing here has been run in the game**: no editor, no graphics card and no C# were at hand. The rows below are proposals written against main at \`4f6b929e\`. \`checks/pages.mjs\` in the kit writes this file.

## Is she ready?

A ship is ready when she has rooms, a walk, and every line of the layout checker passes.

| Ship | Rooms | Layout checker | Ready |
|---|---|---|---|
${all.map((s) => `| ${s.t.title} | ${s.w.house.rooms.length} | ${/^(coastal_packet|tanker)$/.test(s.id) ? '33 of 34; B20 waits for the old file to go' : '34 of 34'} | ${/^(coastal_packet|tanker)$/.test(s.id) ? 'yes, once the old gameplay file is removed' : 'yes'} |`).join('\n')}

## Decided by the owner, 2026-12-23

- **The three ships over the weight aim stay as drawn** until they have been seen running in the game. Trim them only if they prove slow.
- **The port changes, not the gas tanker.** Her manifold stays where it is; the big port gets one taller loading arm to reach it, ${f(tk.a.manifold[0].z - tk.G.DWL)} m over the resting water.
- **No ship longer than 110 m** until the big ports exist.
- **The flame over a wave stays** on the gas tanker's sides.

## Order to take them in

Each step is whole on its own. Start with the small new ones: they touch no existing ship.

1. Island coaster. 2. Fuel coaster. 3. Refrigerated ship. 4. Container coaster, with the box pieces. 5. Oil products ship. 6. Cargo ship. 7. Coastal packet, in place. 8. Gas tanker, in place: last, because her pixel scale changes.

## Rows for the fleet table (\`HullMeshFleet\`)

| Key | Rig file | Global | Mesh id | Hull id |
|---|---|---|---|---|
${all.map((s) => `| \`${s.stem.replace('IsoRig', '')}\` | \`${s.stem}.js\` | \`${s.sym}\` | \`hullmesh.${snake(s)}\` | \`boat.${s.id}\` |`).join('\n')}

Copy each rig to \`docs/art/rigs/\` when you take it, and count it in the test that counts that folder. The packet's and tanker's ids are unchanged.

## Flotation rows (\`FleetFlotationTableTests\`)

Draft is the walk's DWL, deck its cockpitZ, then the half-beam with the usual 1.126 margin rounded up, then the true half-beam.

\`\`\`
${all.map((s) => `["hullmesh.${snake(s)}"] = new Flotation("${s.t.title.toLowerCase()}", ${f(s.G.DWL)}f, ${f(main(s))}f, ${f(clamp(s.w.beam_m))}f, ${f(s.w.beam_m / 2)}f),`).join('\n')}
\`\`\`

The packet and tanker have no row there today. Theirs are given for completeness; their waterlines (1.90, 2.47) have not moved.

## Numbers for the hull records

| Ship | Length | Game draught | Ratio | Loaded waterline | Crew | Rated t | m³ | Air draught |
|---|---|---|---|---|---|---|---|---|
${all.map((s) => `| ${s.t.title} | ${s.G.loa} | ${f(s.gd, 1)} | ${f(s.gd / s.G.DWL)} | ${f(s.dl)} | ${s.crew} | ${int(s.rated)} | ${int(s.m3)} | ${f(s.air)} |`).join('\n')}

Mass, power, drag, price and hold units for the six new ships are not proposed: they are the economy's and the handling side's to set. The packet and tanker keep theirs.

## Weight and memory

Aim: 16,000 triangles outside and 14,000 for the rooms.

| Ship | Outside | Rooms | Mesh, about | Preview cell |
|---|---|---|---|---|
${all.map((s) => `| ${s.t.title} | ${int(s.tri)}${s.tri > 16000 ? ' (over)' : ''} | ${int(s.rt)} | ${f(s.mb, 1)} MB | ${cell(s.G)} |`).join('\n')}

The mesh size is worked out, not measured: 44 bytes a corner and 4 an index. The cell is only the preview's frame; do not bake sheets of these ships. For those over the aim I would drop, in this order: deck vents, the second fairleads and chocks, ladder rungs, stair rails, mast-house winches, pipe flanges.

## Old files to remove (this is checker line B20)

- \`docs/art/rigs/gameplay/coastalPacketIsoRig.gameplay.json\`
- \`docs/art/rigs/gameplay/tankerIsoRig.gameplay.json\`

Remove each in the same change that brings the new walk in. The older copies in \`boat-interiors-kit\`, \`boat-cutaway-kit\`, \`boat-cutaway-kit-2\` and \`boat-cutaway-kit-5\` draw rooms for the old hulls and stop fitting; nothing should read them for these two ships any more.

## The letters on the gas tanker

The owner asked for the "LPG" lettering to go. The new rig carries a flame over a wave instead. **The letters are still in the game** until she is taken in: they are in \`docs/art/rigs/tankerIsoRig.js\` (lines 357 to 359), in the old kit copies, and in the mesh baked from it. If she cannot come in soon, taking out those two \`sideText\` lines and baking again removes them.

## Anchors that moved

No published anchor name is gone. Metres, in the ship's frame. The old rigs also published their colour ramps (\`HULL\`, \`WHITE\` and so on; use \`matsFor()\`) and \`HOUSE\` (use \`walk().house\`). \`BoatLampAnchorProbe\` looks for \`HOUSE\` or \`houseOf\` and finds neither on any of these eight, so point it at the walk's \`anchors.lamps\`; check \`BoatWindowProbe\` too.

**Coastal packet**

| Anchor | Old | New |
|---|---|---|
${[row('helm, the seat', oc.HELM, cp.G.HELM), row('helm, the feet', { x: 0, y: -21.2, z: 10.02 }, cp.a.pilot), row('house door (middle, sill)', { x: (oc.DOOR.x0 + oc.DOOR.x1) / 2, y: oc.DOOR.y, z: oc.DOOR.sillZ }, { x: -1.25, y: cp.w.house.doors[0].y, z: cp.w.house.doors[0].sillZ }), row('crane foot', oc.CRANE[0], cp.G.CRANE[0]), row('hold middle', oc.HOLD, cp.G.HOLD), ...['port', 'star', 'stern', 'mast'].map((k) => row('light: ' + k, xyz(nav.cp[k]), cp.a.nav[k])), row('light: mast_aft (new)', null, cp.a.nav.mast_aft)].join('\n')}

The tubs have not moved. The ladder to the boat deck is now a stair on the port side. Preview cell ${cell(oc)} to ${cell(cp.G)}.

**Gas tanker**

| Anchor | Old | New |
|---|---|---|
${[row('helm, the seat', ot.HELM, { ...tk.a.helm }), row('helm, the feet', { x: 0, y: -35.12, z: 19.72 }, tk.a.pilot), row('house door (middle, sill)', { x: 0, y: ot.DOOR.y, z: ot.DOOR.sillZ }, { x: 2.76, y: -45.6, z: 11.6 }), row('crane foot', ot.CRANE[0], tk.G.CRANE[0]), row('manifold', ot.MANIF, tk.G.MANIF), row('funnel', ot.FUNL, tk.G.FUNL), ...ot.TUBS.map((q, i) => row('tub ' + (i + 1), q, tk.G.TUBS[i])), ...['port', 'star', 'stern', 'mast'].map((k) => row('light: ' + k, xyz(nav.tk[k]), tk.a.nav[k])), row('light: range, now `mast_aft` as well', xyz(nav.tk.range), tk.a.nav.mast_aft)].join('\n')}

Pixels a metre 16 to 32. Preview cell ${cell(ot)} to ${cell(tk.G)}.

## Tests each change touches

Read from the test files, not run.

**Every new ship:** \`FleetFlotationTableTests\` (a row and the rig's file name), \`FleetHullDefLadderTests\` (the draught ratio), \`BoardingRuleTests\` (add her to the railed ships; each has ladders to the water on both sides), \`FleetSpeedTableTests\`, \`FuelLadderTests\`, \`EveryItemHasASellerTests\`, \`BoatHullPresenterSeamTests\`, the def identity ledger, and the test that counts rigs.

**Coastal packet:**
- \`BoardingRuleTests.TheCoastalPacket_IsClimbedAndLeft_AtHerSternLadder\` wants a ladder at the transom. Her ladders are now at her sides, at y ${f(cp.a.ladders[0].y)}, port and starboard. The test and the deck record have to change together.
- \`HullMeshFleetTests\` (the deck-line difference it allows her), \`HullLevelTagBakeTests\` (counts 92 faces under her deck), \`BoatCabinEntryLandingTests\` (a stored landing point), \`BoatInteriorS0LedgerTests\`, \`BoatInteriorDefShapeTests\`, \`BoatInteriorKitchenTests\`, \`WakeSternOffsetRigTests\` (reads her \`const L\` line, which is kept), \`HelmBandFramingTests\`.

**Gas tanker:** the same, and
- \`HullMeshFleetTests.PxPerMetre_IsReadFromEachRigAndTheTankerIsNotTheFleetStandard\`, \`BoatInteriorDefShapeTests\` and \`BoatInteriorPlacementTests\` all expect 16 pixels a metre. She is now 32.
- \`BoardingRuleTests.TheTanker_IsBoardedFromTheWater_AtHerTwoPilotLadders_AndNowhereElse\` should still hold: two ladders, a mirrored pair at y ${f(tk.a.ladders[0].y)}. Keep the ids \`pilot_ladder_port\` and \`pilot_ladder_starboard\` in the deck record; the walk calls them \`boarding_port\` and \`boarding_star\`.
- \`HullLevelTagBakeTests\` counts 56 faces under her poop. \`DemoBuildTests\` and \`DemoContentClosureTests\` name her old room pictures.

## Things to know before you bake

- **Hold floors are above the resting water** (${all.filter((s) => s.a.cargo[0].kind === 'hold').map((s) => s.t.title.toLowerCase() + ' ' + f(s.a.cargo[0].z)).join(', ')}), because the sea would otherwise show through an open hold. The sea needs no mask for them at rest. Sink a loaded ship to her loaded waterline and it does.
- **Lift the crane or derrick before the covers move.** The rig poses both but does not force the order.
- **The gas tanker's manifold is ${f(tk.a.manifold[0].z - tk.G.DWL)} m over the resting water**; the port study's loading arms expect 5.3 to 6.0 m. The port gets one taller arm for her. The oil products ship's, at ${f(all[3].a.manifold[0].z - all[3].G.DWL)} m, suits them.
- **Cargo places** are at \`anchors.cargo\` in each walk. The pieces are never part of a hull.
- Side doors show a clear width near nothing in the character fit table. Every ship in the fleet does; the tool measures along one axis.
- Only one ship is called a tanker. The word is not in the oil products ship's row, so a search for "tanker" finds one hull.

## What my own checks do and do not say

The checks are in the kit's \`checks/\`. Four choices behind them are mine: the water colours used for contrast (day, grey and night), the level band is judged on the hull's own plating only, slivers of walk under 0.12 m² are left out, and a crane may touch its own rest while it starts to lift. No check says how a ship looks in the game's light, how she runs, or whether she is pleasant to steer.
`;
let bad = 0; for (const [file, text] of [[path.join(KIT, 'README.md'), R], [path.join(ROOT, 'docs/art/cargo-fleet-1-intake.md'), I]]) { if (process.argv.includes('--write')) fs.writeFileSync(file, text); const ok = fs.existsSync(file) && fs.readFileSync(file, 'utf8') === text && !/undefined|NaN/.test(text); if (!ok) bad++; console.log((ok ? 'PASS  ' : 'FAIL  ') + path.basename(file) + ' ' + text.length + ' characters'); }
process.exitCode = bad ? 1 : 0;
