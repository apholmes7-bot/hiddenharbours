'use strict';
/* Who lies where. A boat of the fleet kits is hull:kind and a colour; the river's own boats are pieces of this folder. Every one is one ship: she is never in two places at once. berth: one of the plan's; rank: out from the
   wall (0 lies against it). t: hours she is in. storm: true, in all that day; false, away. part 'open': only while the river is; 'ice|sap': laid up until the ice goes out. All lie bow to the west, against the current. */
const B = (berth, rank, c, o) => Object.assign({ berth: 'berth.psa_' + berth, rank, c }, o), OPEN = { part: 'open' };
module.exports = { list: [
  B('first', 0, 'hull:coastal_packet:W:moss-green:moored', { L: 60, beam: 10.4, dx: -4.5, t: [[6, 12]], storm: true, day_of: 'work', ...OPEN, what: 'the coastal packet: in by six, away at noon, never on a Sunday. Her fore hatch lies under the crane\'s hook; the other holds she works with her own boom. From noon the berth is free for a cargo boat of the player\'s' }),
  B('timber', 0, 'coaster_river_deals', { L: 18, beam: 5.6, dx: 4, t: [[0, 24]], storm: true, ...OPEN, what: 'the town\'s own coaster, taking deals for the outports' }), B('second', 0, 'coaster_river', { L: 18, beam: 5.6, dx: -8, t: [[0, 6.4], [13, 24]], storm: true, ...OPEN, what: 'her sister, in light; goes across for salt' }),
  B('timber', 0, 'coaster_river_winter', { L: 18, beam: 5.6, dx: 4, t: [[0, 24]], storm: true, part: 'ice|sap', what: 'laid up and housed over until the ice goes' }),
  B('float', 0, 'hull:dory:W:squall-grey:moored', { L: 4.5, beam: 1.5, dx: -3.4, t: [[0, 24]], storm: true, ...OPEN, what: 'the priest\'s, who fishes' }), B('float', 0, 'hull:work_skiff:W:bay-green:moored', { L: 5.5, beam: 2, dx: 2.6, t: [[0, 5], [10, 24]], storm: true, ...OPEN, what: 'a farmer\'s, an outboard on her stern, over for bread' }),
  B('pilot', 0, 'pilot_cutter', { L: 9.5, beam: 3, t: [[0, 5.5], [8, 24]], storm: true, part: '!sap', what: 'the pilots\' boat; out to every ship that asks' }), B('foundry', 0, 'hull:work_skiff:W:oyster-grey:moored', { L: 5.5, beam: 2, dx: 6, t: [[0, 24]], storm: true, ...OPEN, what: 'the foundry\'s skiff' })],
  /* afloat or hauled out, not at a berth */
  loose: [{ c: 'scow_cross', at: [108, 44.4], part: 'open', t: [[0, 6.5], [7.4, 9.6], [10.6, 13], [14, 16.4], [17.4, 24]], storm: true, what: 'the crossing scow at the foot of the ramp, between two trips' }] };
