'use strict';
/* The town's few wheels: two vans, three pickups, one flatbed that comes for the timber, and bicycles. Every one is a kit's own body in a plain paint, no firm's name on a door (lib/life2.cjs, ev_). One vehicle, one place at a time: day is its
   stations, [from, to, x, y, nose]. They keep to the lower street, the square's edge, the quay's own cartway and the yard; the hill, the stairs and the ice have none. Parked, its lamps are out; run: true, somebody sits in it and they burn. */
const list = [], vehicles = [], FAIR = { wx: '!storm' }, WORK = { day_of: 'work', wx: '!storm' }, MARKET = { day_of: 'market', wx: '!storm' };
function V(id, what, kit, body, len, day, o = {}) { vehicles.push(Object.assign({ id: 'vehicle.psa_' + id, what, kit, length: len[0], width: len[1], day: day.map(([from, to, x, y, nose, q = {}]) => ({ from, to, picture: `ev_${q.body || body}${nose ? '_' + nose : ''}`, at: [x, y], nose: nose ? nose.toUpperCase() : undefined, running: q.run })) }, o));
  for (const [a, b, x, y, nose, q = {}] of day) list.push(Object.assign({ c: `ev_${q.body || body}${nose ? '_' + nose : ''}`, x, y, w: 4, t: a < b ? [[a, b]] : [[a, 24], [0, b]], q: q.run ? undefined : { out: true }, vehicle: id }, o)); }
const PICKUP = 'road-fleet-kit-2/pickup, regular_long, ', VAN = 'road-fleet-kit-2/panel, blind, ', P = [5.4, 2.1], VV = [5.5, 2.1], B = [1.8, .6];
V('van_bread', 'the bakery\'s and the store\'s van, one between them', VAN + 'white', 'van', VV, [[4.8, 6.6, -36.2, 77.9, 'e'], [7, 9.2, 20, 72, 'e'], [9.4, 12, -8, 75.8, 'w'], [13, 16.4, -8, 75.8, 'w'], [17, 4.6, -55.4, 88.2, 's']], WORK);
V('van_post', 'the post, over from the packet', VAN + 'blue', 'van_blue', VV, [[8, 9.6, 8.6, 78.1, 'w'], [10, 15.4, 32, 100.2, 'w'], [16, 8, 15.2, 78.2, 'w']], WORK);
V('pickup_foundry', 'the foundry\'s pickup', PICKUP + 'greyShingle', 'pickup', P, [[6.6, 9.4, -121.4, 75.8, 'e'], [10, 12.4, -209, 60.2, 'e'], [13, 17.6, 58, 75.8, 'e'], [18.4, 6, -209, 60.2, 'e']], WORK);
V('pickup_farm', 'a farm\'s pickup, in for the market with its crates', PICKUP + 'blue', 'pickup_boxes', P, [[6.6, 14, -78.9, 89.1, 'w']], MARKET);
V('pickup_yard', 'the yard\'s pickup', PICKUP + 'red', 'pickup_red', P, [[6.4, 18.2, 171, 74.6, 'w'], [19, 23.6, -155.9, 79.7, 'w']], WORK);
V('flatbed', 'a flatbed, in for deals when the tide has brought none', 'road-fleet-kit-2/stake, flat, red', 'flat_empty', [8.4, 2.4], [[7, 11, 30, 71.6, 'e'], [12.6, 16, 66, 74.6, 'e']], WORK);
V('bicycles_square', 'three bicycles at the rail by the stair', 'main-street msProp bikes', 'bikes', [1.8, 2], [[6.6, 19.6, -75, 88.4, '']], Object.assign({ season: '!winter' }, FAIR));
V('bicycle_street', 'a bicycle by the bakery\'s corner', 'main-street msProp bikes', 'bike', B, [[4.9, 19, -39.6, 80.7, '']], Object.assign({ season: '!winter' }, FAIR));
V('bicycles_inn', 'three bicycles by the inn', 'main-street msProp bikes', 'bikes', [1.8, 2], [[10.6, 18.6, -157.6, 80.4, '']], Object.assign({ season: '!winter' }, FAIR));
V('bicycle_quay', 'a bicycle against the salt warehouse', 'main-street msProp bikes', 'bike_red', B, [[6.4, 18.4, 56.8, 80.7, '']], Object.assign({ season: '!winter' }, FAIR));
module.exports = { list, vehicles };
