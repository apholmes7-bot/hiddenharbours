'use strict';
/* survey.cjs: writes SURVEY.md, Part 1: every building of both places, what was measured on it and what it gets. Measures from data/shells.json; the rest is said here. */
const fs = require('fs'), path = require('path'), H = require('../lib/host.cjs'), P = require('../lib/plan.cjs'), A = require('../lib/all.cjs');
const SAY = { CmbHouses_House_1: ['1.5', 'the neat one; a gardener', 'home'], CmbHouses_House_2: ['1.5', 'the sociable one; children; a sunroom', 'home'], CmbHouses_House_3: ['1', 'a retired couple; hearth on the west wall', 'home'], CmbHouses_House_4: ['2', 'summer people; for sale; only the kitchen lit', 'home for sale'], CmbHouses_House_5: ['1.5', 'the widow’s', 'home'], CmbHouses_House_6: ['1', 'the one he is painting; for sale', 'home for sale'], CmbHouses_House_7: ['1.5', 'the oldest; walls as house 1', 'home, house 1’s plan'], CmbVillage_Store: ['2', 'store and gas bar, deli counter, washroom', 'shop, stock room over'], CmbVillage_Hall: ['1', 'hall kitchen, two washrooms, stage at the east end', 'hall'], CmbVillage_Church: ['1', 'coloured glass, a bell, one washroom', 'church'], CmbVillage_Farmhouse_South: ['2', 'farm household', 'home'], CmbVillage_Farmhouse_North: ['2', 'farm household; kitchen wing', 'home'], CmbVillage_Barn_South: ['2 levels', 'low cow house, hay door', 'barn'], CmbVillage_Barn_North: ['2 levels', 'silo, hay door', 'barn'], CmbResort_Lodge: ['3', 'the inn: a bath in every room, commercial kitchen', 'inn, two floors shown'], CmbResort_Cottage_a: ['1 + loft', 'kitchenette, bathroom with a shower', 'guest cottage'], CmbResort_Cottage_aTurned: ['1 + loft', 'as cottage 1, mirrored', 'guest cottage, the mirror'], CmbResort_Cottage_b: ['1', 'screened porch', 'guest cottage'], CmbResort_Cottage_c: ['1', 'deck, picture window', 'guest cottage'], CmbMarina_Office: ['1', 'harbourmaster, chandlery counter, washrooms, showers', 'office and shop'], CmbMarina_Washrooms: ['1', 'men, women, showers', 'washrooms'], CmbMarina_BoatShed: ['1', 'a hull on props seen through the open doors; workshop', 'boat shed'], CmbCourse_Clubhouse: ['1', 'pro shop, two frosted locker lights, club room, grill kitchen', 'clubhouse'], CmbCourse_CartShed: ['1', 'eight carts', 'shed'], CmbShore_Canteen: ['1', 'a fryer and a grill behind the hatch', 'canteen'], CmbShore_ChangeHut_1: ['1', 'two cubicles, one toilet', 'change hut'], CmbShore_ChangeHut_2: ['1', 'two cubicles; the shower outside', 'change hut'],
  RptHarbour_harbourOffice: ['1 + loft', 'HARBOUR OFFICE', 'office, loft over'], RptHarbour_iceHouse: ['bin + machine room', 'ICE; a chute port in the east wall', 'ice house'], RptHarbour_netLoft: ['2', 'NET LOFT; hoist beam, a net half hauled up', 'net loft'], RptHarbour_gearStore: ['1', 'GEAR STORE; stovepipe', 'gear store'], RptHarbour_weighShed: ['1', 'WEIGH SCALE; scale window, tote hatch', 'weigh shed'], RptLanding_timeClockShed: ['1', 'stovepipe', 'one standing place'], RptRoad_strandHouse: ['1.5', 'glassed porch, dormers', 'home'], RptRoad_coveHouse: ['1', 'picture window, woodstove', 'home'], RptRoad_brookHouse: ['1.5', 'open net lean-to on the east side', 'home'], RptRoad_marshCottage: ['1 + loft', 'one room across the front', 'home'], RptRoad_wharfHouse: ['2 + attic', 'boarded today', 'one plan, two sets'], RptRoad_wharfHouse_bunkhouse: ['2 + attic', 'crew bunkhouse, second stovepipe', 'the same plan'], RptPoint_pointHouse: ['1.5', 'centre bay; for sale', 'home for sale'] };
for (let i = 1; i <= 7; i++) SAY['CmbHouses_Garage_' + i] = ['1', i === 6 ? 'boat shed, buoys' : 'its household’s', 'garage, one shell and seven fillings'];
const L = Object.entries(H.shells).filter(q => SAY[q[0]]), row = ([k, s]) => { const w = SAY[k], O = P.openings({ shell: k }), done = A.all.find(b => b.shell === k), num = (v) => +v.toFixed(2); return '| `' + k + '` | ' + (s.record || []).join(', ').replace(/structure\./g, '') + ' | ' + (s.foot[0] == null ? 'open shed' : num(s.foot[1] - s.foot[0]) + ' x ' + num(s.foot[3] - s.foot[2])) + ' | ' + s.floor + ' | ' + s.facing + ' | ' + w[0] + ' | ' + O.doors.filter(d => d.z0 < 0.6).map(d => d.wall + ' ' + d.c + ' (' + d.w + ')').join('; ') + ' | ' + O.windows.filter(q => q.wall === 'N').map(q => q.c + (q.z0 > 2.6 ? ' up' : '')).join('; ') + ' | ' + O.flues.filter(f => /chimney$|stovepipe$|hood/.test(f.kind)).map(f => f.kind.replace('roofx.', '') + ' ' + f.e + ', ' + f.n).join('; ') + ' | ' + w[1] + ' | ' + w[2] + (done ? ', drawn' : '') + ' |'; };
const head = '| outside | record | walls, m | floor | faces | floors | doors on the screen: wall, place (width) | windows on the wall at the back of the screen | flues | what it promises | what it gets |\n|---|---|---|---|---|---|---|---|---|---|---|\n';
fs.writeFileSync(path.join(H.KIT, 'SURVEY.md'), `# Every building, measured

Written by \`tools/survey.cjs\` from \`data/shells.json\`, which \`tools/read-shells.cjs\` reads out of the outsides' own builders: every pane, leaf, chimney and
pipe is gathered from the faces they draw. Places are metres **on the screen** from the building's ground point (right and up), as it stands: N is the wall at the back
of the screen. The records' own frame is in the shell file.

## Cumberland

${head}${L.filter(q => q[0].startsWith('Cmb')).map(row).join('\n')}

## Rice Point

${head}${L.filter(q => q[0].startsWith('Rpt')).map(row).join('\n')}

Not rooms: the fuel locker (its doors do not open to anybody), the truck dock (an open platform), the beached trawler, and the floating bar, whose deck is
already walked on and only gets loose pieces.

## Shared plans

- **Houses 1 and 7** have the same walls and stand a quarter turn apart: one arrangement of rooms, two pictures, other people. **Cottages 1 and 4** mirror one another.
- **Seven garages**, one shell. **Two change huts**, one shell. The wharf house has one plan and two sets of furniture.

## Where the sources disagree

Nothing outside was changed. The picture decides where a door is; the sidecar decides sizes.

| building | one says | the other says | used |
|---|---|---|---|
| house 3 | sidecar: front door at e 6.6, past the wall's end at 6 | the picture: e 0.6, under the little gable | 0.6 |
| canteen, both change huts | records: facing 6 until the director settled it, now 4 | pictures and sidecars: drawn at 4 | 4 |
| cove and point houses | words: bathroom window on the east | drawn bathroom vent on the west (e -3.0, -3.4) | the words; the vents are listed, not moved |
| brook house | words: bathroom at the north end | drawn vent at n -1 | the words |
| boat shed | sidecar: two doors | the picture: a second man door at e 8.9 | both are kept |
| cottage 2 | sidecar: a screen door at e 0 | its faces carry no door tag | the sidecar's |
| several houses, store, church, south farmhouse | sidecar: the back step at the mirrored e | the drawn back door | the drawn door |
| Rice Point's north walls | words only | nothing drawn or measured | windows and back doors placed from the words, marked \`chosen\` |
`); console.log(L.length, 'buildings');
