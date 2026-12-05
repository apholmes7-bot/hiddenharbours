'use strict';
/* check-bake.cjs: the north creek's committed bake against its rigs, its record and the look rules.
     node docs/art/rigs/north-creek-bake/checks/check-bake.cjs */
const { CFG } = require('../bake.cjs'), { check } = require('../sceneCheck.cjs');
const MIN_HOUSE_GLOW = 40;       // lit window glass in pixels: the garage, the smallest, has 48
const r = check(Object.assign({}, CFG, { ownFiles: ['shoreLaneLib.js', 'nmcCreekProps.js', 'nmcCreekHouses.js'],
  extraChecks: ({ row, committed, R }) => { const houses = committed.sprites.filter(s => s.piece === 'creekHouse');
    row(houses.length === 8 && houses.every(s => s.glow && s.glowPixels >= MIN_HOUSE_GLOW), 'residence.windows_glow', houses.length + ' house pictures, each with a glow sprite of ' + Math.min(...houses.map(s => s.glowPixels)) + ' px or more');
    const doors = R.gameplay.creekHouse.filter(v => v.anchors && v.anchors.door); row(doors.length === 8, 'residence.doors', doors.length + ' buildings with a door anchor from the record’s entry');
    const lamp = committed.sprites.filter(s => s.piece === 'lampPost'); row(lamp.length > 0 && lamp.every(s => !s.glow && s.lamps.length === 1), 'lights.lamp_post', 'the yard lamp post is a recorded lamp, not paint'); } }));
process.exit(r.bad ? 1 : 0);
