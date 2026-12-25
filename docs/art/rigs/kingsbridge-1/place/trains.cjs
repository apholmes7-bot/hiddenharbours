'use strict';
/* Which train stands where, and when. LONG: length over the couplers in metres, from pieces/trains.cjs. head: metres along the track to the nose of the first car, way 1 along the track (east) or -1 against it (west) */
const LONG = require('../pieces/trains.cjs').over;
const list = [], R = (id, track, way, head, cars, o) => list.push(Object.assign({ id: 'train.kbr_' + id, track, way, head, cars: cars.split(' ') }, o)), X = (x) => x + 48.919;
/* the grain freight, made up and leaving: her engine by the shed, her tail out on the pier */
R('grain_out', 'grain_3', -1, X(66), 'engine_freight tender graincar_a graincar_b boxcar_brown graincar_a boxcar_grey graincar_b caboose', { t: [[9.6, 11.2], [18.4, 21]], day_of: 'work' });
/* what the yard engine has set on the second track, and the cars being emptied in the shed */
R('shed_1', 'grain_1', 1, X(80), 'graincar_b graincar_a boxcar_open'); R('shed_2', 'grain_2', 1, X(70), 'graincar_a graincar_b');
R('pier_2', 'grain_2', 1, X(196), 'boxcar_green flat_rolls boxcar_brown', { dark: true });
module.exports = { list, LONG };
