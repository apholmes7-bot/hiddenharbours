// Export the same metre corridors as the artist's plan into the EditMode fixture.
const fs = require('fs');
const kit = '../../docs/art/rigs/nine-mile-creek-1/';
const ctx = require(kit+'lib/host.cjs').load();
const ways = require(kit+'lib/ways.cjs');
const {street, wharf} = ways.zones(ctx);
const zones = street.concat(wharf).map(({id,box,circle}) =>
    circle ? {id, centre:circle.at, radius:circle.r} : {id,box});
zones.push({id:'door.boat_gear', box:[-149.3,-147.5,231.5,233.15]});
const plan = 'docs/art/rigs/nine-mile-creek-1/plan/';
fs.writeFileSync(plan+'clearance.json','{"zones":[\n'+zones.map(q=>JSON.stringify(q)).join(',\n')+'\n]}\n');
