'use strict';
/* Who lies where. A ship is in one place at a time. berth: one of the plan's; dx: metres east of the berth's middle; at: a place of her own on open water */
const list = [], B = (id, berth, c, L, beam, o) => list.push(Object.assign({ id, berth, c, L, beam }, o));
/* the grain ship: two hatches open under the spouts, the other two shut; her booms are swung up out of the way */
B('grain_ship', 'grain', 'ship:cargo_ship:W:moss-green:hold_1=1:hold_2=1:fill_1=2:fill_2=3:deep=.9:state=working:derrick_1_port=1:derrick_1_star=1:derrick_2_port=1:derrick_2_star=1', 108, 16.4, { dx: 0, what: 'the big grain ship: two days under the spouts' });
B('own_boat', 'own', 'hull:cape_islander:N:sage-green:moored', 12.9, 4.4, { dy: 1, what: 'a visiting boat at the town quay; the berth is yours when you come' }); B('dragger', 'own', 'hull:side_dragger:N:rust-red:moored', 25, 7, { dy: -14, t: [[0, 0]] });
B('tug', 'grain_lay', 'hull:harbour_tug:W:harbour-red:moored', 22, 8, { dx: -20, what: 'the tug that brought the grain ship in, waiting on the lee side' });
/* mooring lines: [bollard x, y, how high its neck is], [metres forward, metres to starboard, metres over the keel] of the ship */
list[0].lines = [[[126, -33.2, .7], [49.5, 4.2, 11.2]], [[126, -33.2, .7], [40, 7.6, 9.6]], [[222, -33.2, .7], [-41, 7.6, 9.4]], [[238, -33.2, .7], [-50, 4.6, 10.6]]];
module.exports = { list };
