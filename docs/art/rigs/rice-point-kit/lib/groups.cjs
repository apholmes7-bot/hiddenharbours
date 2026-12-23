'use strict';
/* groups.cjs: the Rice Point kit's five groups, one library and one draft pull request each. A group's library is drawn on
   RptHarbour's parts (roof, pane, door, word board, walls), so every group after A loads rptHarbour.js too. Group A's paths
   are the ones it was first baked to and stay so. */
const ART = 'Assets/_Project/Art/Sprites/RicePoint/';
const GROUPS = {
  A: { id: 'A', lib: 'RptHarbour', script: 'rice-point-kit/rptHarbour.js', what: 'the wharf and the harbour works', art: ART + 'Harbour', manifest: 'rptHarbour.today.json', schema: 'hidden-harbours/rpt-harbour-today@1', prefix: 'RptHarbour_', pins: 'pins', review: 'review', sheet: 'rpt_harbour', layout: ['keyscene.rpt_wharf', 'keyscene.rpt_harbour_works'], rows: 64 },
  B: { id: 'B', lib: 'RptLanding', script: 'rice-point-kit/rptLanding.js', what: 'the fish landing', art: ART + 'Landing', manifest: 'rptLanding.today.json', schema: 'hidden-harbours/rpt-landing-today@1', prefix: 'RptLanding_', pins: 'pins/landing', review: 'review/landing', sheet: 'rpt_landing', layout: ['keyscene.rpt_fish_landing'], rows: 2 },
  C: { id: 'C', lib: 'RptShore', script: 'rice-point-kit/rptShore.js', what: 'the shore by the wreck', art: ART + 'Shore', manifest: 'rptShore.today.json', schema: 'hidden-harbours/rpt-shore-today@1', prefix: 'RptShore_', pins: 'pins/shore', review: 'review/shore', sheet: 'rpt_shore', layout: ['keyscene.rpt_beached_trawler'], rows: 11 },
  D: { id: 'D', lib: 'RptRoad', script: 'rice-point-kit/rptRoad.js', what: 'the road in and its houses', art: ART + 'Road', manifest: 'rptRoad.today.json', schema: 'hidden-harbours/rpt-road-today@1', prefix: 'RptRoad_', pins: 'pins/road', review: 'review/road', sheet: 'rpt_road', layout: ['keyscene.rpt_road_in'], rows: 17 },
  E: { id: 'E', lib: 'RptPoint', script: 'rice-point-kit/rptPoint.js', what: 'the point', art: ART + 'Point', manifest: 'rptPoint.today.json', schema: 'hidden-harbours/rpt-point-today@1', prefix: 'RptPoint_', pins: 'pins/point', review: 'review/point', sheet: 'rpt_point', layout: ['keyscene.rpt_point_ledges'], rows: 9 },
};
const BASE = ['nmc-set-pieces-kit/lib/weatherSky.js', 'nmc-set-pieces-kit/lib/coastalPass.js', 'plaza-stores/nmcStores.js', 'rice-point-kit/lib/rptFinish.js'];
/* the scripts a group's bake loads, in order */
const scripts = (G) => BASE.concat([GROUPS.A.script, 'rice-point-kit/rptGear.js'], G.id === 'A' ? [] : [G.script]).concat(G.id === 'D' || G.id === 'E' ? ['rice-point-kit/rptYards.js'] : []);
/* the group named on the command line (--group X), else A; the rest of the arguments */
function fromArgs(argv) { const a = argv.slice(2), i = a.indexOf('--group'); let id = 'A'; if (i >= 0) { id = String(a[i + 1] || '').toUpperCase(); a.splice(i, 2); }
  if (!GROUPS[id]) throw new Error('no group ' + id + ' (A to E)'); return { G: GROUPS[id], rest: a }; }
module.exports = { GROUPS, BASE, scripts, fromArgs };
