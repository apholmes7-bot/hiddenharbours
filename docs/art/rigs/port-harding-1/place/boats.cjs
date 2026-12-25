'use strict';
/* Every boat that lies in Port Harding on an ordinary day. Berths by name; rank: 0 at the wall, 1 outside her; x: amidships. at: on a mooring out on the flats, where she sits when the water goes.
   w: the water she is there for (boats that go out come and leave on the flood). A boat's look on the mud is her own, only leaned a little. */
const list = [], B = (id, berth, hull, scheme, o = {}) => list.push(Object.assign({ id: 'boat.phg_' + id, berth, hull, scheme, rank: 0, head: 'E' }, o)), M = (id, hull, scheme, x, y, head, o = {}) => list.push(Object.assign({ id: 'boat.phg_' + id, at: [x, y], hull, scheme, head, lines: false }, o));
B('own', 'wharf_1', 'lobster_standard', 'spruce', { x: -46.4, bottom: 'own', what: 'yours, beside the ladder at the west end of the long wharf' });
B('guest', 'stage', 'lobster_standard', 'gelcoat', { x: -83, dy: -.7, bottom: 'own', what: 'another visitor, waiting for the water' });
B('middle', 'wharf_2', 'cape_islander', 'mackerel', { x: -26.4, roll: -3, what: 'the oldest working boat here' });
B('inshore', 'wharf_2', 'lobster_inshore', 'oxblood', { x: -13.3, roll: 2, bottom: 'own', what: 'a small inshore boat, in on the flood with bait and fish' });
B('coaster', 'tide', 'island_coaster', 'moss-green', { x: 31, what: 'the cargo boat on her round: in on one tide, out on the next but one' });
B('grid', 'grid', 'cape_islander', 'banks-white', { x: 77, bottom: 'half', what: 'on the yard\'s timbers for one tide, or as many as it takes', storm: false, winter: false });
B('hay', 'creek', 'hay_boat', '', { x: -122, what: 'hay for the islands', season: 'summer|autumn' });
B('small_a', 'small', 'skiff', 'bottle-green', { x: -106.8, dy: -.3, winter: false }); B('small_b', 'small', 'punt', 'squall-grey', { x: -100.6, dy: -.4, winter: false });
M('moored_a', 'lobster_standard', 'ochre', -30, 26, 'E', { roll: 4, winter: false }); M('moored_b', 'lobster_inshore', 'buff', -4, 32, 'E', { roll: -5, winter: false }); M('moored_c', 'cape_islander', 'salt-cod', 20, 24, 'W', { roll: 3, winter: false }); M('west', 'lobster_offshore', 'fog', -52, 34, 'W', { roll: 5, what: 'fishes outside; sits here two tides in three' }); M('moored_e', 'skiff', 'dory-buff', -74, 36, 'E', { winter: false });
/* waits, with all that belongs to the weir, for a reader's answer */ M('weir', 'weir_boat', '', 118, 34, 'E', { waiting: true, winter: false, what: 'the weir boat, on her own mooring between the hard and the weir' });
M('ship', 'coastal_packet', 'gulf-blue-tired', 306, -22, 'E', { what: 'too deep for the tide berth: lies in the Hole between two buoys and sends her cargo up in the scow', season: '!winter', t: [[0, 24]] });
module.exports = { list };
