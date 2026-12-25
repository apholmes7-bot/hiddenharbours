'use strict';
/* The city's year, in the game's own seasons of 28 days (EarlySpring, HighSummer, TheTurn, HardWinter). The lists say part: open, logs, rush or ice; this says when each part is. Proposed: every day here is the owner's to move.
   white: the ground, the roofs and the trees are the winter ones. */
module.exports = { list: [
  { id: 'part.kbr_open_early', part: 'open', from: ['EarlySpring', 1], to: ['EarlySpring', 3], white: true, what: 'the last snow; the pond is still shut and the mill eats what is stacked ashore' },
  { id: 'part.kbr_logs', part: 'logs', from: ['EarlySpring', 4], to: ['EarlySpring', 24], white: false, what: 'the wood comes: rafts from the bay and log cars from inland; the pond is full from shore to boom' },
  { id: 'part.kbr_open', part: 'open', from: ['EarlySpring', 25], to: ['TheTurn', 5], white: false, what: 'the working summer: general freight, paper, market days, the band in the park' },
  { id: 'part.kbr_rush', part: 'rush', from: ['TheTurn', 6], to: ['TheTurn', 26], white: false, what: 'the grain rush: wheat on every track, a ship under the spouts day and night, one at the pier\'s head and others out at the anchorage' },
  { id: 'part.kbr_open_snow', part: 'open', from: ['TheTurn', 27], to: ['HardWinter', 9], white: true, what: 'first snow on the yard, and the rink opens' },
  { id: 'part.kbr_ice', part: 'ice', from: ['HardWinter', 10], to: ['HardWinter', 24], white: true, what: 'skim ice in the basins; a tug breaks the way out every morning; the harbour works, with fewer ships' },
  { id: 'part.kbr_open_late', part: 'open', from: ['HardWinter', 25], to: ['HardWinter', 28], white: true, what: 'the ice goes; the first two ships of the year race for the spouts' }],
  days: [{ id: 'day.kbr_train', every: 'Tuesday and Friday', what: 'the passenger train: in at ten to eleven, away at half past two' }, { id: 'day.kbr_market', every: 'Saturday, seven to one', what: 'farmers in for the day' }, { id: 'day.kbr_sunday', every: 'Sunday', what: 'no work on the piers; four churches; the lookout full of children' }, { id: 'day.kbr_night_freight', every: 'every night, ten to half past four' }] };
