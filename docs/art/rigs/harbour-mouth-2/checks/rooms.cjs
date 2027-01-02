'use strict';
/* the insides, by the rooms kit's own strict checker, and the baked files against the plans. node checks/rooms.cjs [--prove] */
const fs = require('fs'), path = require('path'), R = require('../rooms/plans.cjs'), { building } = require('../../cumberland-rooms-1/checks/check.cjs'), { bake } = require('../rooms/bake.cjs'), { check, finish } = require('./harness.cjs');
const ok = b => { const r = building(b); return r.bad.length ? r.bad.join('; ') : ''; };
/* spoiled: a wardrobe stood in the middle of the widest doorway's way in */
const spoil = b => { const l = b.levels.ground, c = { ...b, levels: { ...b.levels, ground: { ...l, items: l.items.concat(l.items.slice(0, 1).map(i => [...i.slice(0, 2), i[2] + .1, i[3] - .1, ...i.slice(4, 5)])) } } }; return c; };
for (const b of R.all) check(`${b.name}: doors, walks, windows, flues and furniture as the kit asks`, () => ok(b), () => ok(spoil(b)));
const files = f => { for (const [k, v] of Object.entries(f)) { const p = path.join(__dirname, '../rooms', k); if (!fs.existsSync(p)) return k + ' is missing'; if (!fs.readFileSync(p).equals(v)) return k + ' differs from its plan'; } return ''; };
check('the room pictures and plan files are what the plans bake to', () => files(bake()), () => files({ ...bake(), 'plan/waiting_room.plan.json': Buffer.from('{}') }));
finish('rooms');
