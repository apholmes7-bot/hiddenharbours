'use strict';
/* lots.cjs: the fourteen lots for sale. Middle and size in map units (x east, y north, 32 px each; 1 m of ground going north is 0.643 of a
   unit); height in metres above the highest tide. The places are chosen and approved; nothing here is guessed. */
const L = (id, region, name, kind, at, size, high) => ({ id: 'lotplace.' + id, region, name, kind, at, size, high });
module.exports.LOTS = [
  L('nine_mile_creek_wharf_road', 'NineMileCreek', 'Wharf Road corner', 'village', [-97, 108], [28, 20], [3.8, 3.8]),
  L('nine_mile_creek_landing_stand', 'NineMileCreek', 'Landing stand', 'shore', [27.3, 46], [8, 12], [3.8, 3.8]),
  L('nine_mile_creek_ox_field', 'NineMileCreek', 'Ox Field', 'field', [-155, -45], [44, 26], [3.8, 3.8]),
  L('nine_mile_creek_stream_house', 'NineMileCreek', 'Stream House lot', 'village', [-102, 129], [20, 16], [2.9, 3.8]),
  L('rice_point_wharf_hill', 'RicePoint', 'Wharf Hill', 'field', [-120, 35], [44, 26], [3.8, 3.8]),
  L('rice_point_farm_gate', 'RicePoint', 'Farm Gate', 'field', [190, -10], [28, 20], [3.8, 3.8]),
  L('rice_point_strand_bank', 'RicePoint', 'Strand Bank', 'shore', [216, -51], [20, 14], [3.2, 3.6]),
  L('cumberland_village_corner', 'Cumberland', 'Village Corner', 'village', [-181, -58], [28, 20], [3.8, 3.8]),
  L('cumberland_back_nine', 'Cumberland', 'Back Nine Field', 'field', [132, 21], [44, 26], [3.8, 3.8]),
  L('cumberland_marina_bank', 'Cumberland', 'Marina Bank', 'shore', [159, -98], [16, 14], [2.0, 3.1]),
  L('finnigans_landing_back_lane', 'FinnigansLanding', 'Back Lane', 'city', [-218, 93.5], [28, 17], [1.0, 1.0]),
  L('finnigans_landing_siding_yard', 'FinnigansLanding', 'Siding Yard', 'city', [168, 187], [44, 26], [1.0, 1.0]),
  L('finnigans_landing_quay_end', 'FinnigansLanding', 'Quay End', 'shore', [341, 46], [14, 24], [1.0, 1.0]),
  L('finnigans_landing_point_landing', 'FinnigansLanding', 'Point Landing', 'shore', [-438, -267], [20, 16], [1.1, 1.2]),
];
module.exports.lot = (k) => module.exports.LOTS.find(l => l.id.endsWith(k));
