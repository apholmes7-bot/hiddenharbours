'use strict'
// The dashes, in the order they were asked for.
module.exports = ['utility_quad', 'trike_200', 'enduro_250', 'compact_tractor', 'forklift', 'otter_8x8', 'banks_pickup', 'dually_3500', 'modern_350', 'modern_2500', 'modern_3500',
  'sedan_4door', 'suv_4door', 'family_van', 'hightop_van', 'cabover_box', 'conv_box', 'aero_semi', 'classic_semi', 'wharf_service', 'creek_panel', 'creek_highroof', 'strait_cube', 'medium_truck', 'banks_tractor']
  .filter(n => require('node:fs').existsSync(__dirname + '/' + n + '.cjs'))
