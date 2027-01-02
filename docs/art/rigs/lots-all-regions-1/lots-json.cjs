'use strict';
/* lots-json.cjs: writes lots.json, one entry a lot, for the game side.   node lots-json.cjs */
const fs = require('fs'), path = require('path'), { LOTS } = require('./lib/lots.cjs'), NS = 0.6428;
const OFFICE = { NineMileCreek: 'Nine Mile Creek harbour office', RicePoint: 'Rice Point wharf office', Cumberland: 'Cumberland village hall', FinnigansLanding: 'the city harbour office' }, LOOK = { NineMileCreek: 'wharf', RicePoint: 'farm', Cumberland: 'village', FinnigansLanding: 'city' };
/* id: [sign words, good for, side of the road, which road, the sign's place from the middle (east, north)] */
const T = {
  nine_mile_creek_wharf_road: ['Corner lot. Everybody passes here sooner or later.', 'shop, cafe or small works', 'south', 'Wharf Road; Stream Lane on the west', [-7.2, -11.0]],
  nine_mile_creek_landing_stand: ['Small lot, first on the road. Pier allowed.', 'a stall', 'west', 'the bar road; the shore path on the east', [0.4, -7.1]],
  nine_mile_creek_ox_field: ['Big, flat and dry. Room for a works and its yard.', 'a works with its yard', 'west', 'Route 91', [-15.5, -14.1]],
  nine_mile_creek_stream_house: ['House lot at the quiet end of the lane.', 'a home with a workshop', 'west', 'Stream Lane', [-12.0, -4.4]],
  rice_point_wharf_hill: ['Above the wharf. Boats below, room on top.', 'cutting and freezing works', 'south', 'the back shore lane', [-4.2, -14.3]],
  rice_point_farm_gate: ['Good ground by the farm road.', 'farm shop or root cellar', 'south', 'the main road', [4.0, -11.1]],
  rice_point_strand_bank: ['Small house lot. Mostly sky.', 'a small house', 'north', 'the main road', [12.2, 3.6]],
  cumberland_village_corner: ['Middle of the village. Hall next door.', 'store, bakery or tearoom', 'west', 'the main road; Rocky Point Road on the south east', [-7.6, -11.2]],
  cumberland_back_nine: ['Large lot on the Point road. Mind the golf balls.', 'works or boat shed', 'south', 'Rocky Point Road', [12.0, -14.2]],
  cumberland_marina_bank: ['Little lot, long view over the boats.', 'guest cabin, ice cream or rod hire', 'west', 'the beach walk; the ramp track on the south east', [-10.2, -4.2]],
  finnigans_landing_back_lane: ['City lot, a lane on both sides.', 'a shop in front, deliveries behind', 'south', 'the lane in front; another lane behind', [-4.4, -9.6]],
  finnigans_landing_siding_yard: ['Works lot by the railway.', 'a large works', 'west', 'the lane to the racetrack', [-23.7, 5.0]],
  finnigans_landing_quay_end: ['Last lot on the quay. Deep water.', 'fish hall or boat business', 'west', 'the works yard', [-8.9, 2.0]],
  finnigans_landing_point_landing: ['By the scow road. The city does the lights.', 'tea hut, bunk house or a quiet home', 'south', 'the point road', [-3.0, -9.2]] };
/* length as the list gives it, in map units; a drive that runs north and south covers more squares than that, because depth is drawn shorter */
const DRIVE = { nine_mile_creek_ox_field: [8, 'west'], rice_point_wharf_hill: [7, 'south'], cumberland_back_nine: [7, 'south'], finnigans_landing_siding_yard: [13, 'west'] };
const PIER = { nine_mile_creek_landing_stand: { metres: 12, from: [34, 47], runs: 'east', seaFloorAtEnd: -2.8, parts: ['pierStair', 'dockOne', 'dockBay', 'dockEnd'] }, finnigans_landing_quay_end: { metres: 13, from: [338.5, 23.6], runs: 'south', seaFloorAtEnd: -9.7, parts: ['dockRoot', 'dockBayDeep', 'dockOne', 'dockOne', 'dockEndDeep'], path: { comesWith: 'the pier', from: [338.5, 34], to: [338.5, 23.6], metres: 16, wide: 3, parts: ['driveStraight', 'driveStraight', 'driveStraight', 'driveStraight', 'driveStraight', 'driveShort'] } } };
const BANK = { nine_mile_creek_stream_house: { kind: 'timber', along: 'the north east corner', up: 1 }, cumberland_marina_bank: { kind: 'stone', along: 'the south side and the south half of the east and west sides', up: 1 } }, CITY = ['finnigans_landing_siding_yard', 'finnigans_landing_quay_end'];
const SHORE = ['nine_mile_creek_landing_stand', 'rice_point_strand_bank', 'cumberland_marina_bank', 'finnigans_landing_quay_end', 'finnigans_landing_point_landing'];
function build() { return { what: 'The fourteen lots for sale. Middle and size in map units (x east, y north); squares are 1 m of ground, and 1 m going north is 0.6428 of a map unit. Heights in metres above the highest tide, which is 2.2 m above mean water.', lots: LOTS.map(l => { const k = l.id.slice(9), [words, goodFor, side, road, at] = T[k], d = DRIVE[k], o = { id: l.id, region: l.region, name: l.name, middle: l.at, sizeOnMap: l.size, squares: [l.size[0], Math.round(l.size[1] / NS)], height: l.high, road: { side, which: road }, drive: d ? { lengthOnMap: d[0], side: d[1], squaresLong: d[1] === 'south' ? Math.round(d[0] / NS) : d[0], wide: 3 } : null, pier: PIER[k] || null, bank: BANK[k] || null, look: LOOK[l.region], sign: { piece: 'sign_' + LOOK[l.region], office: OFFICE[l.region], words, at: [+(l.at[0] + at[0]).toFixed(1), +(l.at[1] + at[1]).toFixed(1)], states: CITY.includes(k) ? ['waiting', 'sale', 'sold'] : ['sale', 'sold'] }, goodFor, opens: CITY.includes(k) ? 'when the player\'s own boats may enter the city' : 'from the first visit' };
  if (k === 'finnigans_landing_point_landing') o.view = 'at night, when the player stands at the shore, the view pulls back until the lights of the city show';
  if (SHORE.includes(k)) o.lookAgain = 'when the new shoreline of the region is in'; if (k === 'nine_mile_creek_landing_stand') o.changed = 'the list gave middle 26, 46 and 10 x 12; that lay up to 1.4 m over the ditch and shoulder of the bar road'; return o; }) }; }
const text = () => { const d = build(); return '{ "what": ' + JSON.stringify(d.what) + ',\n "lots": [\n' + d.lots.map(l => '  ' + JSON.stringify(l)).join(',\n') + '\n ] }\n'; };
module.exports = { build, text }; if (require.main === module) fs.writeFileSync(path.join(__dirname, 'lots.json'), text());
