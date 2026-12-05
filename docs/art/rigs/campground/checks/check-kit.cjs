'use strict';
/* check-kit.cjs: the campground's committed bake against its rigs, its record and the look rules.
     node docs/art/rigs/campground/checks/check-kit.cjs */
const { CFG } = require('../bake.cjs'), { check } = require('../../north-creek-bake/sceneCheck.cjs');
const HOMES = ['boxCamper', 'fifthWheel', 'popup'];
const r = check(Object.assign({}, CFG, { ownFiles: ['nmcCampKit.js'],
  extraChecks: ({ row, committed, R, ctx }) => { const homes = committed.sprites.filter(s => HOMES.includes(s.piece));
    row(homes.length > 0 && homes.every(s => s.glow), 'residence.windows_glow', homes.length + ' camper pictures, each with a glow sprite');
    row(HOMES.every(k => R.gameplay[k].every(v => v.anchors && v.anchors.door)), 'residence.doors', 'every camper has a door anchor');
    row(JSON.stringify(ctx.NmcCampKit.kinds.slice().sort()) === JSON.stringify(['boxCamper', 'cabinTent', 'campChairs', 'cooler', 'dome', 'fifthWheel', 'poolArea', 'popup', 'ridgeTent', 'tarp', 'tennisCourt', 'tentPad']), 'kit.kinds', 'the twelve kinds the record names'); } }));
process.exit(r.bad ? 1 : 0);
