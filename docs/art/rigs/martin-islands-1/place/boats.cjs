'use strict';
/* Who lies where. The herring boats, lagoon boats, lighters and the eel boat are this folder's own (pieces/boats.cjs); every other boat is a hull of the repository's fleet kits.
   berth: one of the plan's; rank out from the wall (0 lies against it); t: hours she is in; season; tide: 'high' when she can only come on the top half of the tide. Bow east at the wharf: port side to.
   FACTS: length, beam and draught of our own boats in metres, rail: height of her rail over the water, deck: of the boards one stands on. */
const FACTS = { herring: { L: 8.4, beam: 2.5, draught: .8, rail: .72, deck: .22 }, lagoon_boat: { L: 7.2, beam: 2.7, draught: .45, rail: .5, deck: .16 }, lighter: { L: 16, beam: 5.6, draught: 1.6, rail: 1, deck: .8 }, eel_flat: { L: 4, beam: 1.3, draught: .25, rail: .36, deck: .1 } };
const B = (berth, rank, c, o) => Object.assign({ berth: 'berth.mis_' + berth, rank, c }, o), H = (berth, rank, hull, scheme, o) => Object.assign({ berth: 'berth.mis_' + berth, rank, hull, scheme }, o), OPEN = { season: '!winter' }, ALL = [[0, 24]];
module.exports = { FACTS, list: [
  /* the herring run: early spring to midsummer. The boats fish in the dark and land at first light; the rest of the day they lie empty */
  B('herring_1', 0, 'herring_a_e_full', { t: [[5, 8.5]], ...OPEN, id: 'boat_a', what: 'lands first' }), B('herring_1', 0, 'herring_a_e_empty', { t: [[8.5, 21]], ...OPEN, id: 'boat_a' }),
  B('herring_1', 1, 'herring_b_e_full', { t: [[5.5, 9]], ...OPEN, id: 'boat_b', dx: 1.2, what: 'waits outside her' }), B('herring_1', 1, 'herring_b_e_empty', { t: [[9, 20.6]], ...OPEN, id: 'boat_b', dx: 1.2 }),
  B('herring_2', 0, 'herring_c_e_full', { t: [[5.5, 9]], ...OPEN, id: 'boat_c', dx: .3 }), B('herring_2', 0, 'herring_c_e_empty', { t: [[9, 21.2]], ...OPEN, id: 'boat_c', dx: .3 }),
  /* what comes from away */
  H('packet', 0, 'coastal_packet', 'slate-ochre', { t: [[9, 13]], ...OPEN, id: 'packet', tide: 'high', what: 'the coastal packet, twice a week: in and out on the top half of the tide' }),
  B('lighter', 0, 'lighter_e_empty', { t: [[16, 24], [0, 8]], ...OPEN, id: 'lighter' }), B('lighter', 0, 'lighter_e_salt', { t: [[10.5, 16]], season: 'summer', id: 'lighter', what: 'salt out of a ship in the Roads' }), B('lighter', 0, 'lighter_e_lumber', { t: [[10.5, 16]], season: 'spring|early summer|autumn', id: 'lighter', what: 'sawn lumber: there is no tree here to saw' }),
  H('dragger', 0, 'side_dragger', 'moss-green', { t: [[11, 18]], ...OPEN, id: 'dragger', what: 'in for salt, any day of the summer' }),
  H('own', 0, 'cape_islander', 'sage-green', { t: ALL, id: 'own', own: true, what: 'the player\'s boat, whichever it is' }),
  H('small', 0, 'punt', 'cranberry', { t: ALL, ...OPEN, id: 'punt', what: 'the storekeeper\'s punt' }),
  /* the lagoon boat and her sister at the hills' own stages */
  B('west_stage', 0, 'lagoon_boat_e', { t: [[17.5, 24], [0, 9]], ...OPEN, id: 'ferry' }), B('east_stage', 0, 'lagoon_boat_e_loaded', { t: [[12, 13.4]], ...OPEN, id: 'ferry' }), B('east_stage', 0, 'lagoon_boat_w', { t: [[14, 24], [0, 11]], ...OPEN, id: 'sister' })],
  /* boats that lie free. at: chart metres, drawn at the water; swing: they turn with the tide */
  afloat: [{ id: 'eel', c: 'eel_flat_e', at: [-128, 40], t: [[6, 10]], ...OPEN, what: 'eels in the west creek' }, { id: 'roads', hull: 'stern_trawler', scheme: 'harbour-blue', head: 'E', at: [268, -462], t: [[8, 17]], ...OPEN, what: 'a ship from away at anchor in the Roads, when salt comes' }],
  /* boats ashore: hauled up on the beach, dry, their keels on the sand */
  ashore: [{ id: 'up_a', c: 'herring_up_planking', at: [112, 269.2], season: '!winter', what: 'five planks off, five going on' }, { id: 'up_b', c: 'herring_up_a', at: [150.4, 268.6], season: '!winter', what: 'up for her spring paint' }, { id: 'up_w1', c: 'herring_up_winter', at: [111, 268.6], season: 'winter' }, { id: 'up_w2', c: 'herring_up_winter', at: [136.2, 266.6], season: 'winter' }, { id: 'up_w3', c: 'herring_up_winter', at: [151, 270], season: 'winter' }, { id: 'punt', c: 'punt_up', at: [163.6, 279.4] }, { id: 'lagoon_w', c: 'lagoon_boat_covered', at: [-305.4, 33.8], season: 'winter' }, { id: 'lagoon_e', c: 'lagoon_boat_covered', at: [257.6, 141.8], season: 'winter' }] };
